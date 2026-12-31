// File: ModuleHost/ModuleHostKernel.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.ModuleHost.Abstractions;
using Fdp.ModuleHost.Providers;
using Fdp.ModuleHost.Scheduling;
using Fdp.ModuleHost.Resilience;
using System.Runtime.CompilerServices;
using System.Threading;
using Fdp.ModuleHost.Time;

[assembly: InternalsVisibleTo("ModuleHost.Tests")]
[assembly: InternalsVisibleTo("ModuleHost.Tests")]

namespace Fdp.ModuleHost
{
    public struct ModuleStats
    {
        public string ModuleName;
        public int ExecutionCount;
        public CircuitState CircuitState;
        public int FailureCount;
    }

    public struct ModuleDiagnostics
    {
        public string ModuleName;
        public string ModuleTypeName;
        public RunMode RunMode;
        public DataStrategy DataStrategy;
        public int TargetFrequencyHz;
        public ModuleLifecycleState LifecycleState;
        public CircuitState CircuitState;
        public int ExecutionCount;
        public int FailureCount;
    }

    /// <summary>
    /// Central orchestrator for module execution.
    /// Manages module registration, provider assignment, and execution pipeline.
    /// </summary>
    public sealed class ModuleHostKernel : IDisposable
    {
        /// <summary>⭐ CE-4456 N-2 — a diagnostic probe run at every node frame's start over the live world (the world as the last frame left it).
        /// Null unless an instrument registers itself (an opt-in switch); process-wide.</summary>
        public static Action<EntityRepository>? FrameStartProbe;

        private EntityRepository _liveWorld;   // ⭐ POC 2 (CE-4439): not readonly — RetargetLiveWorld moves the kernel onto World S
        private readonly EventAccumulator _eventAccumulator;
        private readonly List<ModuleEntry> _modules = new();
        private SnapshotPool? _snapshotPool;
        
        // ═══════════════════════════════════════════════════════════
        // RCU (Read-Copy-Update) Hot-Plugging Infrastructure
        // ═══════════════════════════════════════════════════════════
        
        /// <summary>
        /// The currently-active immutable execution topology.
        /// Read by the main thread every frame. Written atomically via Volatile.Write
        /// during SystemPhase.BeforeSync. Zero allocations on the hot path.
        /// </summary>
        private KernelExecutionTopology _activeTopology = null!;

        /// <summary>
        /// Pending topology swap queued by a background compilation task.
        /// Written by the background thread (Volatile.Write); consumed and cleared
        /// by the main thread at the next BeforeSync boundary. Protected by
        /// <see cref="_topologyChangeSemaphore"/> to allow at most one pending operation.
        /// </summary>
        private PendingTopologyOperation? _pendingOperation;

        /// <summary>
        /// Modules that have been removed via RCU swap but still have in-flight tasks.
        /// The main thread's harvest loop natively drains these entries — no disconnected
        /// background monitors. Only accessed on the main thread; no locking required.
        /// </summary>
        private readonly List<ModuleEntry> _drainingModules = new();
        private readonly List<Task> _tasksToWait = new();   // ⭐ POC 4 J-2 — the frame-synced runs this frame waits on

        /// <summary>
        /// Serializes topology compilation tasks so at most one background compile
        /// is in-flight at a time. Released only after the atomic swap is confirmed
        /// by the main thread, ensuring each caller gets a consistent baseline topology.
        /// </summary>
        private readonly SemaphoreSlim _topologyChangeSemaphore = new(1, 1);

        /// <summary>
        /// Static global systems registered before Initialize(). Stored separately so
        /// they can be re-inserted into every newly-compiled SystemScheduler during
        /// dynamic topology rebuilds without losing system instance state.
        /// </summary>
        private readonly List<IEcsModuleSystem> _registeredGlobalSystems = new();

        // ═══════════════════════════════════════════════════════════
        // Scheduling (legacy accessor — maintained for test/profiling access)
        // ═══════════════════════════════════════════════════════════
        private bool _initialized = false;
        
        private uint _currentFrame = 0;
        
        // Time Control
        private ITimeController? _timeController;
        private float _initialTimeScale = 1.0f;
        private volatile bool _globalTimePushSuspended;

        // ⭐ CE-3292 (R-3035; DESIGN_Time_Architecture.md §17) — stepped mode is deterministic: per-frame facts the scheduler reads.
        private bool   _steppedFrame;      // the clock is Deterministic (stepping) this frame
        private bool   _advancingFrame;    // sim time moves this frame (dt > 0) — a step, not a paused frame
        private double _frameSimTime;
        private double _lastFrameSimTime = double.NegativeInfinity;
        private int    _timelineEpoch;     // + 1 whenever sim time goes back (a load, a preview Stop) or the clock snaps
        private object? _stepReadersFor;         // ⭐ CE-3293 — the topology whose step-only systems' readers are registered
        private ITimeController? _epochClock;   // ⭐ CE-3293 — whose TimelineEpoch _clockEpochSeen is
        private long   _clockEpochSeen;
        private volatile bool _resumeSlotsOnSnap;   // ⭐ CE-3316 — the next clock snap is a checkpoint restore
        private FdpEventBus? _unconsumedOnSnap;     // ⭐ CE-3316 — the checkpoint's unconsumed events, published at that snap

        /// <summary>
        /// ⭐ <c>CE-3316</c> (restore design §1l) — the next snap of the clock puts back a CHECKPOINT: every slow module counts as having run
        /// the restored time's slot (the checkpoint was written at a frame with no slot run in flight — <see cref="SlotRunInFlight"/>), so
        /// the restored run dispatches on the same steps the straight one did. ⛔ A load or a dry-run exit does not call it: those worlds
        /// had run nothing at the time they return to, and every module runs on the first step (<see cref="long.MinValue"/>).
        /// </summary>
        public void ResumeSlotsAfterRestore() => _resumeSlotsOnSnap = true;

        /// <summary>
        /// ⭐ <c>CE-3316</c> (restore design §1l, D2) — <see cref="ResumeSlotsAfterRestore"/>, and the checkpoint's UNCONSUMED events
        /// (<paramref name="unconsumed"/>'s current buffers): published into the live bus's pending buffers at the snap, AFTER the event
        /// history restarts — so that frame's swap and capture hand them to every reader once, as the straight run's next frame did.
        /// </summary>
        public void ResumeAfterRestore(FdpEventBus unconsumed) => ResumeAfterRestore(unconsumed, slotsRan: true);

        /// <summary>
        /// ⭐ <c>CE-3565</c> (restore design §1n) — <see cref="ResumeAfterRestore(FdpEventBus)"/> for EVERY restore: <paramref name="unconsumed"/> is published at
        /// the next snap whatever the restore was; <paramref name="slotsRan"/> says whether each slow module counts as having run the restored slot (a checkpoint
        /// mid-run) or runs on the first step (a dry run's start — Play put back exactly as after a load).
        /// </summary>
        public void ResumeAfterRestore(FdpEventBus unconsumed, bool slotsRan) => ResumeAfterRestore(unconsumed, slotsRan, owed: null);

        /// <summary>
        /// ⭐ <c>CE-3565</c> (restore design §1n) — and <paramref name="owed"/>: what the history's readers were still owed at the restored moment (a dry run's,
        /// taken at Play), put back into the history AFTER its restart — at the snap, whichever comes first (📐 measured: a dry run's clock snap can be
        /// applied a frame AFTER its world restore, and that snap's restart wiped what the restore had put back).
        /// </summary>
        public void ResumeAfterRestore(FdpEventBus unconsumed, bool slotsRan, EventAccumulator.OwedEvents? owed)
        {
            // ⭐⭐ CE-3565 — the restored world is a NEW TIMELINE now, whatever the clock does: a background run dispatched before the restore read
            //   the abandoned world, so its result is discarded at harvest (CE-3292's rule), never played into the restored one. 🔴 Measured on the
            //   brain/muscle split: SimHost's EQS run, in flight across the restore (the clock snap had come first), landed its SensorEvalState on
            //   the restored sensors during the paused frames — the second Play's sensors started where the first Play's had got to.
            System.Threading.Interlocked.Increment(ref _timelineEpoch);
            // ⭐ CE-3565 — this restore's snap already happened and no step ran since (a dry run: the master snaps at the exit's accept): deliver now
            if (_snappedNoStepSince)
            {
                _liveWorld.Bus.PublishCurrentOf(unconsumed);
                if (owed != null) _eventAccumulator.RestoreOwed(owed);
                return;
            }
            _unconsumedOnSnap = unconsumed;
            _owedOnSnap = owed;
            _resumeSlotsOnSnap = slotsRan;
        }

        private EventAccumulator.OwedEvents? _owedOnSnap;   // ⭐ CE-3565 — the history's owed events, put back at the next snap
        private volatile bool _snappedNoStepSince;   // ⭐ CE-3565 — a clock snap happened and no advancing frame has run since

        /// <summary>
        /// ⭐ <c>CE-3316</c> — in stepped mode, a slot-paced background run (a slow asynchronous module) is in flight: dispatched on a snapshot
        /// of an earlier frame, to be applied at the next step. A checkpoint written now could not be continued exactly (nothing in it is that
        /// run's input), so a checkpoint waits for a frame where this is false. False in continuous play (nothing there repeats, R-3035) and
        /// for a module run every step (it can never be idle).
        /// </summary>
        public bool SlotRunInFlight
        {
            get
            {
                if (!_steppedFrame) return false;
                var topology = _initialized ? _activeTopology : null;
                if (topology == null) return false;
                foreach (var entry in topology.Modules)   // a stepped run's task stays until the next step harvests it
                    if (entry.CurrentTask != null && entry.Module.Policy.Mode == RunMode.Asynchronous && SlotOf(entry) != long.MinValue)
                        return true;
                return false;
            }
        }
        
        // Public Accessor for GlobalTime
        public GlobalTime CurrentTime { get; private set; }

        public ModuleHostKernel(EntityRepository liveWorld, EventAccumulator eventAccumulator)
        {
            _modeSlot = Fdp.Core.Jobs.SimulationModeSelector.Register();   // ⭐ R-4218 — this kernel's vote on the process's simulation mode
            _liveWorld = liveWorld ?? throw new ArgumentNullException(nameof(liveWorld));
            _eventAccumulator = eventAccumulator ?? throw new ArgumentNullException(nameof(eventAccumulator));
            // ⭐⭐ CE-3293 (R-3036 rule 5) — the live world's step windows read this history
            _liveWorld.AttachEventHistory(_eventAccumulator);
        }

        /// <summary>
        /// Sets the time controller implementation.
        /// Must be called before Initialize().
        /// </summary>
        public void SetTimeController(ITimeController controller)
        {
             if (_initialized)
                throw new InvalidOperationException("Cannot set time controller after initialization");
             _timeController = controller ?? throw new ArgumentNullException(nameof(controller));
             // Apply any pending timescale
             _timeController.SetTimeScale(_initialTimeScale);
        }

        /// <summary>
        /// Prevents <see cref="UpdateInternal"/> from overwriting the ECS world's
        /// simulation time while replay is active (the playback system owns time during replay).
        /// </summary>
        public void SuspendGlobalTimePush() => _globalTimePushSuspended = true;

        /// <summary>Resumes normal simulation-time propagation after replay ends.</summary>
        public void ResumeGlobalTimePush() => _globalTimePushSuspended = false;

        /// <summary>
        /// Is the kernel currently pushing the <c>GlobalTime</c> singleton into the world?
        ///
        /// <para>Suspend/Resume were already public; only the READ was missing, which is why anything
        /// wanting to know had to infer it. While this is false the world's clock is frozen at its
        /// last value and may still carry a non-zero delta — so a reader that trusts the singleton
        /// will believe time is advancing while replay preparation holds the world still. Anything
        /// deciding "is the simulation running" must consult this BEFORE the clock.</para>
        /// </summary>
        public bool IsPublishingGlobalTime => !_globalTimePushSuspended;
        
        /// <summary>
        /// Phases that are actually executed for global systems by the kernel's Update loop.
        /// SystemPhase.Simulation is only executed for module systems on background threads.
        /// </summary>
        private static readonly HashSet<SystemPhase> _validGlobalPhases = new()
        {
            SystemPhase.PreFrame,
            SystemPhase.Input,
            SystemPhase.BeforeSync,
            SystemPhase.PostSimulation,
            SystemPhase.Export
        };
        
        /// <summary>
        /// Register a global system (runs on main thread).
        /// </summary>
        public void RegisterGlobalSystem<T>(T system) where T : IEcsModuleSystem
        {
            if (_initialized)
                throw new InvalidOperationException("Cannot register systems after Initialize() called");
            
            // Validate that the system's phase will actually be executed for global systems.
            // SystemPhase.Simulation is only run for module systems (background threads),
            // so a global system marked with it would silently never execute.
            // Use system.GetType() (not typeof(T)) to get the concrete type even when
            // called polymorphically, e.g. RegisterGlobalSystem<IEcsModuleSystem>(concreteInstance).
            var concreteType = system.GetType();
            var phaseAttr = (UpdateInPhaseAttribute?)Attribute.GetCustomAttribute(
                concreteType, typeof(UpdateInPhaseAttribute), inherit: true);
            
            if (phaseAttr != null && !_validGlobalPhases.Contains(phaseAttr.Phase))
            {
                throw new InvalidOperationException(
                    $"System '{concreteType.Name}' is marked with [UpdateInPhase(SystemPhase.{phaseAttr.Phase})] " +
                    $"but is being registered as a global system. " +
                    $"The kernel only executes phases [{string.Join(", ", _validGlobalPhases)}] for global systems. " +
                    $"SystemPhase.Simulation is reserved for module systems running on background threads. " +
                    $"Use SystemPhase.PostSimulation instead, or register this system within a module.");
            }
            
            // Track the system for topology rebuilds (dynamic hot-plugging)
            _registeredGlobalSystems.Add(system);
        }
        
        /// <summary>
        /// Sets the simulation time scale.
        /// </summary>
        public void SetTimeScale(float scale)
        {
            if (_timeController != null)
            {
                _timeController.SetTimeScale(scale);
            }
            else
            {
                _initialTimeScale = scale;
            }
        }
        
        /// <summary>
        /// Access to the active system scheduler for profiling/debugging.
        /// After <see cref="Initialize"/> this always reflects the live execution topology,
        /// including any dynamically installed modules.
        /// </summary>
        /// <summary>⭐ Node Features F-13 — the gate every <c>[NodeFeature]</c> system is checked against; set before <c>Initialize</c>.</summary>
        public IFeatureGate? FeatureGate { get; set; }

        public SystemScheduler SystemScheduler => _initialized ? _activeTopology.Scheduler
            : throw new InvalidOperationException("Kernel not yet initialized. Call Initialize() first.");

        /// <summary>
        /// Returns a read-only snapshot of the <see cref="IEcsModule.Name"/> values for
        /// all modules currently registered on this kernel.  Includes modules in any
        /// lifecycle state (Ready / Draining).
        ///
        /// <para>Intended for diagnostics and test assertions only.
        /// Do not use this API on the hot path.</para>
        /// </summary>
        public IReadOnlyList<string> GetRegisteredModuleNames()
            => _modules.Select(m => m.Module.Name).ToList().AsReadOnly();

        /// <summary>
        /// Returns a read-only snapshot of the concrete <see cref="Type.Name"/> values for
        /// all modules currently registered on this kernel.
        ///
        /// <para>Intended for diagnostics and test assertions only.
        /// Do not use this API on the hot path.</para>
        /// </summary>
        public IReadOnlyList<string> GetRegisteredModuleTypeNames()
            => _modules.Select(m => m.Module.GetType().Name).ToList().AsReadOnly();

        /// <summary>
        /// Initialize kernel: build execution orders, validate dependencies.
        /// Must be called after all modules/systems registered, before Update().
        /// </summary>
        /// <summary>
        /// ⭐ EXPERIMENT — POC 2 of the threaded editor (CE-4439, <c>HROT_THREADED_KERNEL=2</c>; 📄 DESIGN_Threaded_Simulation_Presentation.md §12 / §14):
        /// the kernel ticks <paramref name="world"/> from now on (World S; the presentation keeps the world it was built on). Every module's automatic
        /// provider is re-made over the new world (the old ones read the old world). ⚠ Systems that CAPTURED the old world at construction still use it —
        /// <see cref="Fdp.Core.WorldGuard"/> lists them. Call it between frames, on the thread that runs <see cref="Update"/>.
        /// </summary>
        public void RetargetLiveWorld(EntityRepository world)
        {
            if (ReferenceEquals(world, _liveWorld)) return;
            _liveWorld = world ?? throw new ArgumentNullException(nameof(world));
            _liveWorld.AttachEventHistory(_eventAccumulator);
            foreach (var entry in _modules) if (!entry.HasManualProvider) entry.Provider = null!;
            foreach (var entry in _modules) if (entry.Provider == null) AssignProviderForDynamicInstall(_modules, entry);
        }

        /// <summary>The world the kernel ticks (POC 2: S while threaded).</summary>
        public EntityRepository LiveWorld => _liveWorld;

        public void Initialize()
        {
            if (_initialized)
                throw new InvalidOperationException("Already initialized");
            
            // Create global pool
            _snapshotPool = new SnapshotPool(_schemaSetup, warmupCount: 10);
            
            // Validate Time Controller
            if (_timeController == null)
            {
                throw new InvalidOperationException("TimeController not set. Use SetTimeController() to inject an implementation (e.g. from FDP.Toolkit.Time).");
            }
            
            // 1. Validate policies and ensure schemas are registered for all startup modules
            foreach (var entry in _modules)
            {
                try
                {
                    entry.Module.Policy.Validate();
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        $"Module '{entry.Module.Name}' has invalid execution policy: {ex.Message}", ex);
                }
                
                EnsureComponentsRegistered(entry.Module);
            }
            
            // 2. Assign providers using the unified allocation logic
            foreach (var entry in _modules)
            {
                if (entry.Provider == null)
                {
                    AssignProviderForDynamicInstall(_modules, entry);
                }
                entry.LifecycleState = ModuleLifecycleState.Ready;
            }
            
            // Build the initial execution topology:
            // Registers all module systems into a fresh SystemScheduler,
            // captures system instances for reuse on future topology rebuilds,
            // and performs the topological sort.
            _activeTopology = BuildTopology(_modules);
            
            // Throws CircularDependencyException if cycles detected
            
            _initialized = true;
        }

        private BitMask512 CalculateUnionMask(List<ModuleEntry> modules)
        {
            var unionMask = new BitMask512();
            
            foreach (var entry in modules)
            {
                unionMask.BitwiseOr(entry.ComponentMask);
            }
            
            return unionMask;
        }

        /// <summary>
        /// Ensures that any component types declared by <paramref name="module"/> via
        /// <see cref="IEcsModule.GetRequiredComponents"/> are registered on the live
        /// <see cref="EntityRepository"/> before provider allocation occurs.
        ///
        /// <para>
        /// Safe to call from background threads. Uses the same reflection-based generic
        /// invocation pattern found in <c>EntityRepository.SyncFrom</c>.
        /// Silently skips types this world already registered (⭐ CE-3205 — this world, not the process).
        /// </para>
        /// </summary>
        private void EnsureComponentsRegistered(IEcsModule module)
        {
            var requiredComponents = module.GetRequiredComponents();
            if (requiredComponents == null) return;

            foreach (var type in requiredComponents)
            {
                // ⭐ CE-3205 — registered in THIS world, not merely known to the process-wide registry: another world in the same
                //   process (--mode all, a test host) may have registered the type while this one never did.
                if (_liveWorld.TryGetTable(type, out _))
                    continue;

                // Register the component on the live EntityRepository via reflection.
                // Once registered here, EntityRepository.SyncFrom auto-propagates it
                // to any internal snapshot repos on their next sync cycle.
                try
                {
                    var method = typeof(EntityRepository)
                        .GetMethod(nameof(EntityRepository.RegisterComponent))!
                        .MakeGenericMethod(type);
                    method.Invoke(_liveWorld, new object[] { null! });

                    FdpLog<ModuleHostKernel>.Info(
                        "[ModuleHost] Registered novel component '{0}' for module '{1}'.",
                        type.Name, module.Name);
                }
                catch (Exception ex)
                {
                    FdpLog<ModuleHostKernel>.Warn(
                        "[ModuleHost] Could not register component '{0}' for module '{1}': {2}",
                        type.Name, module.Name, ex.Message);
                }
            }
        }

        private BitMask512 GetComponentMask(IEcsModule module)
        {
            var requiredComponents = module.GetRequiredComponents();
            
            // Default: sync all components (conservative)
            if (requiredComponents == null || !requiredComponents.Any())
            {
                return CreateFullMask();
            }
            
            // Optimized: sync only required components
            var mask = new BitMask512();
            foreach (var componentType in requiredComponents)
            {
                int typeId = ComponentTypeRegistry.GetId(componentType);
                if (typeId >= 0 && typeId < FdpConfig.MAX_COMPONENT_TYPES)
                {
                    mask.SetBit(typeId);
                }
                else
                {
                    // Log warning: Component type not registered
                    FdpLog<ModuleHostKernel>.Warn(
                        "Warning: Module '{0}' requires unregistered component: {1}",
                        module.Name,
                        componentType.Name);
                }
            }
            
            return mask;
        }
        
        private BitMask512 CreateFullMask()
        {
            var mask = new BitMask512();
            for (int i = 0; i < FdpConfig.MAX_COMPONENT_TYPES; i++)
            {
                mask.SetBit(i);
            }
            return mask;
        }

        /// <summary>
        /// Registers a module with optional provider override.
        /// If provider is null, default will be assigned during Initialize().
        ///
        /// <para><b>Ownership contract:</b>
        /// The kernel does <b>not</b> take ownership of registered modules.
        /// Modules that implement <see cref="IDisposable"/> are <b>not</b> disposed when
        /// <see cref="Dispose"/> is called on this kernel — only snapshot providers are
        /// disposed automatically.  Callers must dispose modules themselves, either via
        /// a <c>using</c> block declared outside the kernel's <c>using</c> scope (LIFO
        /// ensures the kernel is disposed before the module is flushed), or via
        /// <c>IScenario.OnShutdown</c> / a similar teardown hook.
        /// </para>
        /// </summary>
        public void RegisterModule(IEcsModule module, ISnapshotProvider? provider = null)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            
            if (_initialized)
                throw new InvalidOperationException(
                    "Cannot register modules after initialization. " +
                    "For runtime hot-plugging use InstallModuleAsync (single) or InstallModulesAsync (batch).");
            
            var policy = module.Policy;
            
            // Validate locally to ensure defaults (like FailureThreshold) are set.
            // We suppress exceptions here because specific validation errors (like Mode mismatches)
            // should be handled during Initialize() phase or AutoAssignProviders(), 
            // consistent with previous behavior.
            try { policy.Validate(); } catch { }

            var entry = new ModuleEntry
            {
                Module = module,
                TickPolicy = TickModes.OfModule(module.GetType()),   // CE-3293 (R-3036): no default
                Provider = provider!, 
                HasManualProvider = provider != null,
                FramesSinceLastRun = 0,
                
                // Initialize resilience components from locally validated Policy
                MaxExpectedRuntimeMs = policy.MaxExpectedRuntimeMs,
                FailureThreshold = policy.FailureThreshold,
                CircuitResetTimeoutMs = policy.CircuitResetTimeoutMs,
                
                CircuitBreaker = NewBreaker(module,
                    failureThreshold: policy.FailureThreshold,
                    resetTimeoutMs: policy.CircuitResetTimeoutMs
                )
            };
            
            _modules.Add(entry);
        }
        
        /// <summary>
        /// Main update loop.
        /// Drives the TimeController to advance simulation time, then executes the frame.
        /// </summary>
        public void Update()
        {
            if (!_initialized)
                throw new InvalidOperationException("Must call Initialize() before Update()");
            
            // 1. Advance Time via Controller
            GlobalTime globalTime = _timeController!.Update();
            CurrentTime = globalTime;
            
            // 2. Execute Frame with calculated delta
            UpdateInternal(globalTime.DeltaTime, globalTime);
        }

        /// <summary>
        /// Legacy/Manual update loop.
        /// Allows driving the kernel with an external delta time.
        /// Note: TimeController will still be updated but its delta might be ignored or conflicted 
        /// if using master mode with manual dt.
        /// Use Update() (no args) for standard TimeController-driven execution.
        /// </summary>
        [Obsolete("Use Update() utilizing SteppingTimeController instead. This legacy overload will cause deterministic desync.", false)]
        public void Update(float deltaTime)
        {
            // Create a synthetic GlobalTime if called manually
            var time = new GlobalTime
            {
                 DeltaTime = deltaTime,
                 TotalTime = _liveWorld.SimulationTime + deltaTime, // Approx
                 FrameNumber = (long)_currentFrame + 1,
                 TimeScale = 1.0f
            };
            
            // Note: If we use this legacy path, we might desync the _timeController state.
            // Ideally we should push this dt to controller?
            // But controller usually measures wall clock.
            // We'll proceed with internal update logic.
            
            UpdateInternal(deltaTime, time);
        }
        
        private void UpdateInternal(float deltaTime, GlobalTime globalTime)
        {
            long whole = KernelFrameTimings.Start();   // ⭐ CE-4433
            using var traceFrame = Fdp.Core.AccessTrace.Scope("kernel:frame (outside systems)", Fdp.Core.TraceContext.Tick);   // ⭐ A-1 — the node frame's own steps (swap, time push, dispatch); each system pushes its own scope
            if (Fdp.Core.EntityCensus.On) { Fdp.Core.EntityCensus.NextFrame(); Fdp.Core.EntityCensus.ResetThread(); }   // ⭐ N-1
            if (LastTickProbe.On) LastTickProbe.BeforeFrame(_liveWorld);   // ⭐ N-5 — the last-tick view's cost (HROT_LASTTICK_TYPES)
            FrameStartProbe?.Invoke(_liveWorld);   // ⭐ CE-4456 N-2 — a diagnostic probe that sees the world as the last frame left it (null unless one registered)
            try { UpdateInternalCore(deltaTime, globalTime); }
            finally
            {
                KernelFrameTimings.Stop("(kernel Update, whole)", whole);
                if (Fdp.Core.ManagedMutationCheck.On) Fdp.Core.ManagedMutationCheck.EndFrame();
                if (Fdp.Core.StampTrace.On) Fdp.Core.StampTrace.EndFrame();   // ⭐ CE-4445 M-4   // ⭐ CE-4445 M-2 — the frame's managed reads vs their baseline
            }
            if (Fdp.Core.Diagnostics.ContentVersioning.On) Fdp.Core.Diagnostics.ContentVersioning.EndFrame(_liveWorld);   // ⭐ D-5 — before the sample
            if (Fdp.Core.Diagnostics.TableWriteStats.On) Fdp.Core.Diagnostics.TableWriteStats.EndFrame(_liveWorld);   // ⭐ M-1 — the write instrument
        }

        private void UpdateInternalCore(float deltaTime, GlobalTime globalTime)
        {
            if (!_initialized)
                throw new InvalidOperationException("Must call Initialize() before Update()");
            
            // Read the active topology ONCE for this frame.
            // The RCU swap below may update _activeTopology, at which point we also update
            // this local reference so the rest of the frame uses the new topology.
            var topology = Volatile.Read(ref _activeTopology);

            // 1. ADVANCE TIME
            _liveWorld.Tick(); // Increment version
            if (!_globalTimePushSuspended)
            {
                _liveWorld.SetSimulationTime((float)globalTime.TotalTime); // Update repository time
                _liveWorld.SetSingletonUnmanaged(globalTime); // Update GlobalTime singleton for components
            }
            CurrentTime = globalTime;
            _currentFrame = (uint)globalTime.FrameNumber;
            
            // ⭐⭐ CE-3292 (R-3035) — STEPPED MODE IS DETERMINISTIC (DESIGN_Time_Architecture.md §17). How many frames are drawn between
            //   two steps is the wall clock's; nothing a step computes may depend on it. ⇒ in stepped mode a slow or asynchronous module
            //   is dispatched only on a step (on a sim-time slot), and a background job is applied only at the next step, after waiting
            //   for it. Live (continuous) play keeps its frame-counted, CPU-easing cadence.
            _steppedFrame   = _timeController?.GetMode() == TimeMode.Deterministic;
            // ⭐ R-4218 (CE-4481) — the simulation mode from what is running: this clock stepped (stepping, Run-to, filming, the regression)
            //   ⇒ Deterministic; continuous play ⇒ Throughput — one value for the process (every kernel votes; any Deterministic vote or pin wins)
            Fdp.Core.Jobs.SimulationModeSelector.Vote(_modeSlot, _steppedFrame);
            _advancingFrame = deltaTime > 0f;
            _frameSimTime   = globalTime.TotalTime;
            // ⭐ CE-3293 (R-3036 rule 7) — the explicit discontinuity is the clock's SnapAndPause (TimelineEpoch); sim time going
            //   back stays as the backstop (a slave sees only the master's snapped time). Decided BEFORE this frame's capture, so
            //   the event history forgets the old timeline and keeps this frame's events (a load publishes as it lands).
            bool clockSnapped = false;
            if (_timeController != null)
            {
                long clockEpoch = _timeController.TimelineEpoch;
                if (!ReferenceEquals(_epochClock, _timeController)) { _epochClock = _timeController; _clockEpochSeen = clockEpoch; }
                else if (clockEpoch != _clockEpochSeen) { _clockEpochSeen = clockEpoch; clockSnapped = true; }
            }
            if (clockSnapped || _frameSimTime < _lastFrameSimTime - 1e-9)
            {
                // a load or a preview Stop snapped the clock back: a new timeline. Nothing of the old one may land in it.
                _timelineEpoch++;
                _eventAccumulator.Restart();
                // ⭐ CE-3316 — a checkpoint put back: each slow module has run the slot it stands in (a load / dry-run exit: none has)
                bool resumed = _resumeSlotsOnSnap;
                _resumeSlotsOnSnap = false;
                // ⭐ CE-3565 — a restore's held events, whatever the restore (a dry run's too: the events the load left for the first step)
                if (_unconsumedOnSnap is { } unconsumed) _liveWorld.Bus.PublishCurrentOf(unconsumed);   // before this frame's swap
                _unconsumedOnSnap = null;
                if (_owedOnSnap is { } owedNow) _eventAccumulator.RestoreOwed(owedNow);   // ⭐ CE-3565 — after the restart above
                _owedOnSnap = null;
                _snappedNoStepSince = true;
                foreach (var entry in topology.Modules)
                {
                    entry.LastRunSlot          = resumed ? SlotOf(entry) : long.MinValue;
                    entry.AccumulatedDeltaTime = 0f;
                    entry.FramesSinceLastRun   = 0;
                }
            }
            _lastFrameSimTime = _frameSimTime;
            if (_advancingFrame && !clockSnapped) _snappedNoStepSince = false;   // ⭐ CE-3565 — a step ran: a later restore waits for its own snap

            // ⭐⭐ CE-15050 (DESIGN_Time_Architecture.md §17.x2) — a step waits for its background jobs BEFORE its first phase, not only at the
            //   harvest: a job may leave its result outside its command buffer (SUMO's cars: a queue the Input phase pumps), and Input
            //   must not read a job still running. What the command buffer holds is still applied at the harvest below.
            if (_steppedFrame && _advancingFrame)
                foreach (var entry in topology.Modules)
                    if (entry.CurrentTask is { } running && entry.Module.Policy.Mode == RunMode.Asynchronous) WaitForRun(running);

            // ═══════════ PHASE: PreFrame ═══════════
            // Runs before Input, and after the GlobalTime singleton above — so a system here sees
            // this frame's delta and a world nothing has mutated yet. That is what the staged-write
            // drain needs: apply the designer's edit, then let Input run against the edited state.
            long kt = KernelFrameTimings.Start(), kb = KernelFrameTimings.StartBytes();   // ⭐ CE-4433 — the kernel's frame by part (HROT_FRAME_STATS)
            topology.Scheduler.ExecutePhase(SystemPhase.PreFrame, _liveWorld, deltaTime);
            KernelFrameTimings.Stop("phase PreFrame", kt, kb);

            // ═══════════ PHASE: Input ═══════════
            kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
            topology.Scheduler.ExecutePhase(SystemPhase.Input, _liveWorld, deltaTime);
            KernelFrameTimings.Stop("phase Input", kt, kb);
            
            // ═══════════════════════════════════════════════════════════
            // RCU TOPOLOGY SWAP — O(1) atomic pointer swap
            // Applied immediately before BeforeSync so the new module begins
            // participating in BeforeSync systems and dispatch this same frame.
            // ═══════════════════════════════════════════════════════════
            var pendingOp = Volatile.Read(ref _pendingOperation);
            if (pendingOp != null)
            {
                // Clear the pending slot before signalling — prevents a race where
                // TrySetResult triggers a continuation that itself calls Install/Uninstall
                // before we have fully transitioned to the new topology.
                Volatile.Write(ref _pendingOperation, null);
                topology = pendingOp.NewTopology;
                Volatile.Write(ref _activeTopology, topology);

                // If this was an uninstall, move the old entry/entries to the draining queue.
                // The main thread's harvest loop manages them from here — no disconnected workers.
                if (pendingOp.DrainEntries != null)
                    _drainingModules.AddRange(pendingOp.DrainEntries);

                // Signal the awaiting Install/Uninstall Task — the swap is complete.
                pendingOp.SwapCompletion.TrySetResult();
            }

            // ⭐ CE-3293 S5 — every step-only system holds its step window from the timeline's start, registered before it first
            //   runs (a new or swapped topology). The PreFrame/Input phases above ran on the previous topology's readers.
            if (!ReferenceEquals(_stepReadersFor, topology))
            {
                _stepReadersFor = topology;
                var direct = new List<IEcsModuleSystem>();
                foreach (var entry in topology.Modules)
                    if (entry.Module.Policy.Strategy == DataStrategy.Direct && entry.SimulationSystems != null)
                        direct.AddRange(entry.SimulationSystems);
                topology.Scheduler.RegisterStepReaders(_eventAccumulator, direct);
            }

            // ═══════════ PHASE: BeforeSync ═══════════
            kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
            topology.Scheduler.ExecutePhase(SystemPhase.BeforeSync, _liveWorld, deltaTime);
            KernelFrameTimings.Stop("phase BeforeSync", kt, kb);

            // FLUSH LIVE WORLD BUFFERS
            kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
            if (_liveWorld._perThreadCommandBuffer != null)
            {
                foreach (var cmdBuffer in _liveWorld._perThreadCommandBuffer.Values)
                {
                    if (cmdBuffer.HasCommands)
                    {
                        cmdBuffer.Playback(_liveWorld);
                    }
                }
            }
            
            KernelFrameTimings.Stop("live command buffers playback", kt, kb);

            // 3. EVENT SWAP (Critical: Make Input events visible)
            kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
            _liveWorld.Bus.SwapBuffers();
            KernelFrameTimings.Stop("event bus swap", kt, kb);

            // 4. SYNC & CAPTURE
            // Capture event history
            // Use GlobalVersion to align with SnapshotProvider logic which tracks GlobalVersion
            kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
            _eventAccumulator.CaptureFrame(_liveWorld.Bus, _liveWorld.GlobalVersion);
            KernelFrameTimings.Stop("event history capture", kt, kb);

            // Update Sync-Point Providers
            foreach (var entry in topology.Modules)
            {
                // Only update provider if it exists (Direct strategy has null)
                if (entry.Provider == null) continue;
                kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
                entry.Provider.Update();
                if (kt != 0) KernelFrameTimings.Stop(entry.TimingSyncPoint ??= "sync point " + entry.Module.Name + " (" + entry.Provider.GetType().Name + ")", kt, kb);
            }
            
            // ═══════════ HARVEST PHASE (active modules) ═══════════
            foreach (var entry in topology.Modules)
            {
                if (entry.CurrentTask == null) continue;
                if (_steppedFrame && entry.Module.Policy.Mode == RunMode.Asynchronous)
                {
                    // ⭐ CE-3292 — held over paused frames, applied at the step: the step it lands on cannot depend on the pause.
                    if (!_advancingFrame) continue;
                    WaitForRun(entry.CurrentTask);
                }
                // Harvest completed async tasks
                if (entry.CurrentTask.IsCompleted)
                {
                    kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
                    HarvestEntry(entry);
                    if (kt != 0) KernelFrameTimings.Stop(entry.TimingHarvest ??= "harvest " + entry.Module.Name, kt, kb);
                }
            }

            // ═══════════ HARVEST PHASE (draining modules — native draining) ═══════════
            // Modules that have been removed via RCU swap continue to be harvested here
            // until their in-flight task finishes and their leased view is released.
            // Only then is final disposal dispatched to a background worker.
            for (int i = _drainingModules.Count - 1; i >= 0; i--)
            {
                var drainingEntry = _drainingModules[i];

                bool taskDone = (drainingEntry.CurrentTask == null
                             || drainingEntry.CurrentTask.IsCompleted)
                             && ReleaseFinishedZombie(drainingEntry);   // CE-3066 — never dispose under a running zombie

                if (taskDone)
                {
                    if (drainingEntry.CurrentTask != null)
                        HarvestEntry(drainingEntry); // release leased view, playback commands

                    drainingEntry.LifecycleState = ModuleLifecycleState.Disposed;
                    _drainingModules.RemoveAt(i);

                    // Capture for closure — dispatch final dispose off the hot path
                    var entryToDispose = drainingEntry;
                    _ = Task.Run(() =>
                    {
                        try
                        {
                            if (entryToDispose.Module is IDisposable disposableModule)
                                disposableModule.Dispose();
                            // Dispose provider only if it is exclusive to this module
                            // (shared providers keep serving other modules)
                            if (entryToDispose.HasExclusiveProvider &&
                                entryToDispose.Provider is IDisposable disposableProvider)
                            {
                                disposableProvider.Dispose();
                            }
                        }
                        catch (Exception ex)
                        {
                            FdpLog<ModuleHostKernel>.Warn(
                                "[ModuleHost] Exception during background disposal of '{0}': {1}",
                                entryToDispose.Module.Name, ex.Message);
                        }
                        finally
                        {
                            // Signal UninstallModuleAsync awaiter — teardown is complete
                            entryToDispose.DrainCompletionSource?.TrySetResult();
                        }
                    });
                }
            }
            
            // ⭐⭐ N-10 (CE-4472; R-4214 ④) — the LAST-TICK view, taken SERIALLY before the Simulation phase dispatches: it holds this tick's ingress,
            //   ghosts, UI jobs and the previous phase's merged commands; every per-entity job of the phase reads another entity's declared type
            //   from it. ⛔ Nothing declared ⇒ nothing taken (zero cost: the default today).
            if (Fdp.Core.ParallelReadCheck.HasDeclarations) _liveWorld.CaptureLastTick();

            // ═══════════ DISPATCH PHASE ═══════════
            var tasksToWait = _tasksToWait; tasksToWait.Clear();   // ⭐ POC 4 J-2 — a field reused every frame (⛔ was a new List per frame, R-2084)
            
            foreach (var entry in topology.Modules)
            {
                // Always accumulate time (logic time)
                entry.AccumulatedDeltaTime += deltaTime;
                
                // If still running, let it continue (accumulating time for next run)
                if (entry.CurrentTask != null)
                {
                    continue;
                }

                // ⭐⭐ CE-3293 S5 (R-3036 rule 2; §10 F5, F11) — a step-only module is not dispatched on a frame that does not advance,
                //   in every mode (time scale 0 included). A module on a SNAPSHOT has one mode — its own — so its whole dispatch is
                //   gated here and its next flush carries the pause's events. A DIRECT (live-world) module keeps running its
                //   simulation systems, each gated by its OWN mode; only its Tick follows the module's. A held frame is not a frame
                //   since the last run.
                bool moduleHeld = Fdp.Core.FdpConfig.TickModeGate && !_advancingFrame
                                  && entry.TickPolicy == TickPolicy.WhenTimeAdvances;
                bool directModule = entry.Module.Policy.Strategy == DataStrategy.Direct;
                if (moduleHeld && !directModule) continue;

                // ⭐ CE-3066 — never a second run beside an abandoned one: they share the module's state. ⚠ A run that is
                //   DUE but blocked by the zombie counts as a failure, so a module that hangs for good still opens its
                //   circuit (it used to, by timing out over and over) instead of reading as one old timeout.
                if (!ReleaseFinishedZombie(entry))
                {
                    if (ShouldRunThisFrame(entry))
                    {
                        entry.CircuitBreaker?.RecordFailure("StillRunning");
                        entry.FramesSinceLastRun = 0;   // once per scheduling period, like the timed-out run it replaces
                    }
                    else entry.FramesSinceLastRun++;
                    continue;
                }
                
                // If idle, check frequency
                bool shouldRun = ShouldRunThisFrame(entry);
                
                if (shouldRun)
                {
                    ISimulationView view;
                    
                    if (entry.Module.Policy.Strategy == DataStrategy.Direct)
                    {
                        // Direct access to live world (Synchronous only)
                        view = _liveWorld;
                    }
                    else
                    {
                        if (entry.Provider == null)
                        {
                            // Should theoretically not happen if Validate() worked, but safe guard
                             continue;
                        }
                        // Capture the provider reference once before calling AcquireView.
                        // A background topology-upgrade task may concurrently mutate entry.Provider
                        // (e.g. when promoting a SoD convoy to a wider SharedSnapshotProvider).
                        // By capturing here we guarantee that LeasedProvider always matches the
                        // provider that actually created the view, regardless of any concurrent write.
                        var acquireProvider = entry.Provider;
                        kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
                        view = acquireProvider.AcquireView();
                        if (kt != 0) KernelFrameTimings.Stop(entry.TimingAcquire ??= "acquire view " + entry.Module.Name, kt, kb);
                        entry.LeasedProvider = acquireProvider;
                    }
                    
                    entry.LeasedView = view;
                    entry.LastView   = view; // Keep for reference if needed
                    
                    // Consume accumulated time for this tick
                    float moduleDelta = entry.AccumulatedDeltaTime;
                    entry.AccumulatedDeltaTime = 0f;
                    
                    // Dispatch execution
                    if (entry.Module.Policy.Mode == RunMode.Synchronous)
                    {
                        // Synchronous run (main thread)
                        kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
                        try
                        {
                            // Auto-execute and profile the module's simulation systems
                            if (entry.SimulationSystems != null)
                            {
                                foreach (var sys in entry.SimulationSystems)
                                    topology.Scheduler.ExecuteSystem(sys, view, moduleDelta, _advancingFrame, moduleGoverns: !directModule);
                            }
                            using (Fdp.Core.AccessTrace.Scope(entry.Module, "module: ", Fdp.Core.TraceContext.Tick))   // ⭐ A-1
                            if (!moduleHeld) entry.Module.Tick(view, moduleDelta);
                            System.Threading.Interlocked.Increment(ref entry.ExecutionCount);
                            
                            // Playback commands immediately for sync modules
                            PlaybackCommands(entry);
                        }
                        catch (Exception ex)
                        {
                            ReportModuleFault(entry, ex, "Sync");
                        }
                        
                        // Release view — use LeasedProvider (captured at acquire time) so the
                        // view is always returned to the provider that created it, even if
                        // entry.Provider was remapped by a concurrent topology upgrade.
                        if (entry.Module.Policy.Strategy != DataStrategy.Direct)
                        {
                            entry.LeasedProvider?.ReleaseView(view);
                        }
                        entry.LeasedView     = null;
                        entry.LeasedProvider = null;
                        entry.CurrentTask = null; // No task
                        if (kt != 0) KernelFrameTimings.Stop(entry.TimingRun ??= "run " + entry.Module.Name + " (synchronous: systems + Tick + playback)", kt, kb);
                    }
                    else
                    {
                        // Safe Execution (Async/FrameSynced)
                        kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
                        entry.CurrentTask = ExecuteModuleSafe(entry, view, moduleDelta, topology, deterministic: _steppedFrame);
                        if (kt != 0) KernelFrameTimings.Stop("dispatch background runs", kt, kb);
                    }
                    
                    entry.FramesSinceLastRun = 0;
                    entry.LastDispatchTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
                    entry.LastRunSlot   = SlotOf(entry);   // ⭐ CE-3292 — the sim-time slot this run covers
                    entry.DispatchEpoch = _timelineEpoch;
                    entry.LastRunTick = _liveWorld.GlobalVersion > 0 ? _liveWorld.GlobalVersion - 1 : 0; 
                    
                    // Check Policy: If FrameSynced, we must wait
                    if (entry.Module.Policy.Mode == RunMode.FrameSynced)
                    {
                        if (entry.CurrentTask != null)
                             tasksToWait.Add(entry.CurrentTask);
                    }
                }
                else
                {
                    entry.FramesSinceLastRun++;
                }
            }
            
            // ═══════════ SYNC WAIT (Fast Modules) ═══════════
            if (tasksToWait.Count > 0)
            {
                kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
                // ⭐ POC 4 J-2 — WaitAll without the array per frame: every run is waited for, then the faults (a fail-fast report) are thrown together
                List<Exception>? waitFaults = null;
                for (int w = 0; w < tasksToWait.Count; w++)
                {
                    try { tasksToWait[w].Wait(); }
                    catch (AggregateException ex) { (waitFaults ??= new List<Exception>()).AddRange(ex.InnerExceptions); }
                }
                if (waitFaults != null) throw new AggregateException(waitFaults);
                KernelFrameTimings.Stop("frame-synced wait", kt, kb);
                
                // Harvest immediately
                foreach (var entry in topology.Modules)
                {
                    if (entry.CurrentTask != null && entry.Module.Policy.Mode == RunMode.FrameSynced)
                    {
                        HarvestEntry(entry);
                    }
                }
            }
            
            // ═══════════ PHASE: PostSimulation ═══════════
            kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
            topology.Scheduler.ExecutePhase(SystemPhase.PostSimulation, _liveWorld, deltaTime);
            KernelFrameTimings.Stop("phase PostSimulation", kt, kb);

            // ═══════════ PHASE: Export ═══════════
            kt = KernelFrameTimings.Start(); kb = KernelFrameTimings.StartBytes();
            topology.Scheduler.ExecutePhase(SystemPhase.Export, _liveWorld, deltaTime);
            KernelFrameTimings.Stop("phase Export", kt, kb);
            
            _currentFrame++;
        }

        /// <summary>
        /// ⭐ CE-3032 — a breaker that SAYS when it opens and closes. 🔴 An open circuit skips the module for
        /// <c>resetTimeoutMs</c> (10 s for a background module) and nothing reported it: perception went dark with
        /// only per-tick timeout lines to show. One line per transition — never per skipped tick.
        /// </summary>
        private static ModuleCircuitBreaker NewBreaker(IEcsModule module, int failureThreshold, int resetTimeoutMs)
        {
            var breaker = new ModuleCircuitBreaker(failureThreshold, resetTimeoutMs);
            string name = module.Name;
            breaker.StateChanged = (from, to, why) =>
            {
                if (to == CircuitState.Open)
                    Console.Error.WriteLine(
                        $"[ModuleHost][CIRCUIT-OPEN] Module '{name}' is SKIPPED for {resetTimeoutMs} ms " +
                        $"after {(from == CircuitState.HalfOpen ? "a failed recovery attempt" : $"{failureThreshold} consecutive failures")} " +
                        $"(last: {why}).");
                else if (to == CircuitState.Closed)
                    Console.Error.WriteLine($"[ModuleHost][CIRCUIT-CLOSED] Module '{name}' recovered and runs again.");
            };
            return breaker;
        }

        /// <summary>
        /// Safely executes a module with timeout and exception handling.
        /// Integrates with circuit breaker for resilience.
        /// </summary>
        /// <param name="deterministic">⭐ F-3 (CE-4503) — the run was dispatched on a STEPPED frame: it is waited for to its end, never abandoned
        /// on the wall-clock timeout — a step's result may not depend on how fast the machine is (the stepped harvest already waits,
        /// <see cref="WaitForRun"/>; the timeout used to discard the output underneath it). Continuous play keeps the hang guard.</param>
        private async Task ExecuteModuleSafe(ModuleEntry entry, ISimulationView view, float dt, KernelExecutionTopology topology, bool deterministic = false)
        {
            // 1. Check Circuit Breaker
            if (entry.CircuitBreaker != null && !entry.CircuitBreaker.CanRun())
            {
                // Circuit is open - skip execution
                // We must release the view!
                // NOTE: If we return here, HarvestEntry won't be called because CurrentTask terminates early?
                // Actually if ExecuteModuleSafe returns Task, and we await it.
                // But if we return here 'early', the task completes.
                // HarvestEntry checks 'IsCompleted'.
                // AND HarvestEntry releases view.
                // So returning here is Safe IF we ensure HarvestEntry runs.
                // HarvestEntry runs in Update() loop.
                return;
            }
            
            // 2. Determine Timeout
            int timeout = entry.MaxExpectedRuntimeMs;
            if (timeout <= 0)
            {
                timeout = 1000; // Default safety timeout
            }
            
            // 3. Create Cancellation Token (for cooperative cancellation)
            using var cts = new CancellationTokenSource(timeout);
            
            // 4. Run Module with Timeout Race
            // We return Exception? to avoid throwing on thread pool which might crash test runner
            // ⭐ CE-11076 — the run's own budget (half the timeout) live; none on a stepped frame (R-3035: never the wall clock)
            double runBudgetMs = deterministic ? 0 : timeout * ModuleRunContext.BudgetShare;
            int runEpoch = _timelineEpoch;
            var tickTask = Task.Run<Exception?>(() =>
            {
                using var runContext = ModuleRunContext.Enter(runBudgetMs, runEpoch);
                try
                {
                    // Auto-execute and profile the module's simulation systems
                    if (entry.SimulationSystems != null)
                    {
                        foreach (var sys in entry.SimulationSystems)
                            topology.Scheduler.ExecuteSystem(sys, view, dt, advancing: dt > 0f,
                                // ⭐ CE-3293 (§10 F5) — on a snapshot the module's mode, applied at its dispatch, is the only one
                                moduleGoverns: entry.Module.Policy.Strategy != DataStrategy.Direct);
                    }
                    using (Fdp.Core.AccessTrace.Scope(entry.Module, "module(background): ", Fdp.Core.TraceContext.Tick))   // ⭐ A-1
                        entry.Module.Tick(view, dt);
                    System.Threading.Interlocked.Increment(ref entry.ExecutionCount);
                    return null; // Success
                }
                catch (Exception ex)
                {
                    return ex; // Return exception as result
                }
            }, cts.Token);
            
            // ⭐⭐ F-3 (CE-4503) — 📌 measured: a stepped 1 000-man run at 8 threads logged "NavigationSolver timed out after 100ms. Task
            //   abandoned" and its world differed from the 1-thread run's — the output a step depends on was thrown away by the wall clock.
            //   ⇒ a stepped run is awaited whole; an overrun is reported once per module, never a failure for the circuit breaker.
            long started = deterministic ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            var completedTask = deterministic
                ? await Task.WhenAny(tickTask).ConfigureAwait(false)
                : await Task.WhenAny(tickTask, Task.Delay(timeout)).ConfigureAwait(false); // ⭐ CE-4158 — never post back to the caller's context: WaitForRun blocks on this task
            if (deterministic && !entry.SteppedOverrunReported
                && System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds > timeout)
            {
                entry.SteppedOverrunReported = true;
                Console.Error.WriteLine(FormattableString.Invariant(
                    $"[ModuleHost][STEPPED] Module '{entry.Module.Name}' ran past its {timeout} ms budget on a stepped frame: waited for it (a step never discards a run; reported once)."));
            }
            
            // 5. Check Result
            if (completedTask == tickTask)
            {
                // Module completed within timeout
                Exception? result = null;
                try
                {
                    result = await tickTask.ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // Cancelled
                    entry.CircuitBreaker?.RecordFailure("Cancelled");
                    Console.Error.WriteLine($"[ModuleHost][CANCELLED] Module '{entry.Module.Name}' was cancelled.");
                    return;
                }
                catch (Exception ex)
                {
                    // Should be caught inside, but just in case
                    result = ex;
                }
                
                if (result == null)
                {
                    // Success - record in circuit breaker
                    entry.CircuitBreaker?.RecordSuccess();
                }
                else
                {
                    // Exception occurred. Routed through the shared handler so the async path gets the
                    // same fail-fast switch and the same de-duplication the sync path now has — three
                    // near-identical stderr writes per fault was the async half of CE-189.
                    ReportModuleFault(entry, result, "Async");
                }
            }
            else
            {
                // TIMEOUT
                entry.CircuitBreaker?.RecordFailure("Timeout");
                
                Console.Error.WriteLine(
                    $"[ModuleHost][TIMEOUT] Module '{entry.Module.Name}' timed out after {timeout}ms. " +
                    $"Task abandoned (may continue running in background as zombie).");
                
 // ⭐ CE-3066 — remember it: HarvestEntry parks the view with it, and the module is not re-run until it ends.
                entry.ZombieTask = tickTask;

                // Prevent unobserved task exception if the zombie task eventually faults
                _ = tickTask.ContinueWith(t => 
                {
                     if (t.IsFaulted) { var _ = t.Exception; } 
                }, TaskContinuationOptions.OnlyOnFaulted);
            }
        }

        private void HarvestEntry(ModuleEntry entry)
        {
            // ⭐ CE-3066 — the run timed out and is STILL executing: do not play back the buffers it is writing, and do not
            //   release the view it is reading. Park both with the zombie; ReleaseFinishedZombie ends them.
            //   🔴 Measured before: the view went back to the pool under the running zombie (AccessViolation in
            //   EntityIndex.IsAlive from VisionBroadphase.Rebuild) and the next run started beside it on shared module state
            //   (NullReferenceException in ColliderIndex.Build, every frame).
            if (entry.ZombieTask != null && entry.ZombieView == null && !entry.ZombieTask.IsCompleted)
            {
                entry.ZombieView     = entry.LeasedView;
                entry.ZombieProvider = entry.LeasedProvider;
                entry.LeasedView     = null;
                entry.LeasedProvider = null;
                entry.CurrentTask    = null;
                return;
            }

            // 1. Playback commands — ⭐ CE-3292: unless the run belongs to an older timeline (dispatched before a load or a Stop
            //    snapped the clock back): its answers are about a world that no longer exists, so they are discarded.
            if (entry.DispatchEpoch == _timelineEpoch) PlaybackCommands(entry);
            else if (entry.LeasedView is EntityRepository staleRepo && staleRepo._perThreadCommandBuffer != null)
                foreach (var cmdBuffer in staleRepo._perThreadCommandBuffer.Values)
                    cmdBuffer.Clear();
            
            // 2. Release view — always use the provider that issued the view (LeasedProvider),
            //    NOT entry.Provider. The two can diverge when AssignProviderForDynamicInstall
            //    reroutes a convoy to a new SharedSnapshotProvider while an async task is
            //    still in-flight holding a view from the old provider.
            if (entry.LeasedView != null)
            {
                entry.LeasedProvider?.ReleaseView(entry.LeasedView);
                entry.LeasedView     = null;
                entry.LeasedProvider = null;
            }
            
            // 3. Handle faults
            if (entry.CurrentTask?.IsFaulted == true)
            {
                Console.Error.WriteLine($"Module {entry.Module.Name} failed: {entry.CurrentTask.Exception}");
            }
            
            // 4. Cleanup
            entry.CurrentTask = null;
            if (entry.ZombieTask != null && entry.ZombieView == null) entry.ZombieTask = null;   // it finished inside the harvest
        }

        /// <summary>
        /// ⭐ CE-3066 — once an abandoned run has really ended: DISCARD what it wrote (its answers are for a snapshot several
        /// frames old, and it was declared failed) and give its view back to the provider that issued it. Returns true when
        /// the module may run again.
        /// </summary>
        private static bool ReleaseFinishedZombie(ModuleEntry entry)
        {
            if (entry.ZombieTask == null) return true;
            if (!entry.ZombieTask.IsCompleted) return false;

            if (entry.ZombieView is EntityRepository repo && repo._perThreadCommandBuffer != null)
                foreach (var cmdBuffer in repo._perThreadCommandBuffer.Values)
                    cmdBuffer.Clear();
            if (entry.ZombieView != null) entry.ZombieProvider?.ReleaseView(entry.ZombieView);

            Console.Error.WriteLine(
                $"[ModuleHost][TIMEOUT] Module '{entry.Module.Name}': the abandoned run has ended; its output was discarded.");
            entry.ZombieTask     = null;
            entry.ZombieView     = null;
            entry.ZombieProvider = null;
            return true;
        }

        /// <summary>
        /// The one place a per-module fault is handled: fail fast if configured, otherwise record it
        /// against the module's circuit breaker and report it <b>once per distinct signature</b>.
        /// </summary>
        /// <remarks>
        /// <para><b>Three things this fixes (<c>CE-189</c>).</b></para>
        ///
        /// <para>① <b>Fail-fast.</b> With <see cref="FdpConfig.FailFastOnModuleException"/> (or
        /// <c>FDP_FAIL_FAST=1</c>) the exception is rethrown with its original stack, so a debug run dies
        /// at the first fault instead of limping on. The catch exists to keep one bad module from taking
        /// down a distributed simulation — right in production, wrong while debugging.</para>
        ///
        /// <para>② <b>The synchronous path never recorded a failure.</b> It printed to stderr and did
        /// nothing else — no <c>RecordFailure</c>, so the circuit never opened and
        /// <c>GetExecutionStats</c> showed a healthy module. That contradicted this component's own
        /// design (<c>docs/projects/FDP/Core/Fdp.ModuleHost.md</c> §5: <i>"After FailureThreshold
        /// consecutive failures the circuit opens and the module is skipped"</i>), which the async path
        /// implements and this one did not.</para>
        ///
        /// <para>③ <b>Volume is a form of hiding.</b> <c>StatelessGizmoSystem</c> threw on every frame of
        /// every editor run and printed a full stack each time — 8 000 to 16 000 lines per run — and it
        /// read as background noise for an entire working session (<c>CE-188</c>). Repeats are now a
        /// counter, and a periodic reminder carries the running total.</para>
        /// </remarks>
        private void ReportModuleFault(ModuleEntry entry, Exception ex, string path)
        {
            if (FdpConfig.FailFastOnModuleException)
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex).Throw();

            entry.CircuitBreaker?.RecordFailure(ex.GetType().Name);
            System.Threading.Interlocked.Increment(ref entry.TotalFaults);

            // Signature = type + top frame. Two different bugs in one module stay distinguishable;
            // the same bug on frame 2 and frame 20 000 does not print twice.
            string signature = ex.GetType().FullName + "|" + (ex.StackTrace?.Split('\n')[0]?.Trim() ?? "");

            if (entry.LastFaultSignature != signature)
            {
                entry.LastFaultSignature = signature;
                System.Threading.Interlocked.Exchange(ref entry.LastFaultRepeats, 0);

                Console.Error.WriteLine(
                    $"[ModuleHost] {path} module '{entry.Module.Name}' FAULT (frame {_currentFrame}, " +
                    $"{entry.TotalFaults} total for this module). FDP_FAIL_FAST=0 keeps the node alive instead.{Environment.NewLine}{ex}");
                return;
            }

            int repeats = System.Threading.Interlocked.Increment(ref entry.LastFaultRepeats);

            // Powers of ten: 10th, 100th, 1000th … so a persistent fault stays visible without
            // drowning everything else in the log.
            if (repeats >= 10 && IsPowerOfTen(repeats))
                Console.Error.WriteLine(
                    $"[ModuleHost] {path} module '{entry.Module.Name}' has now faulted {repeats:N0} times " +
                    $"with the same {ex.GetType().Name} (frame {_currentFrame}). FDP_FAIL_FAST=0 keeps the node alive.");
        }

        private static bool IsPowerOfTen(int n)
        {
            while (n >= 10 && n % 10 == 0) n /= 10;
            return n == 1;
        }

        private void PlaybackCommands(ModuleEntry entry)
        {
            if (entry.LeasedView is EntityRepository repo)
            {
                if (repo._perThreadCommandBuffer != null)
                {
                    foreach (var cmdBuffer in repo._perThreadCommandBuffer.Values)
                    {
                        if (cmdBuffer.HasCommands)
                        {
                            FdpLog<ModuleHostKernel>.Trace(
                                "[Playback] Playing commands for {0}",
                                entry.Module.Name);
                            cmdBuffer.Playback(_liveWorld);
                        }
                        else 
                        {
                            //Console.WriteLine($"[Playback] No commands for {entry.Module.Name}");
                        }
                    }
                }
            }
        }
        
        public List<ModuleStats> GetExecutionStats()
        {
            var stats = new List<ModuleStats>();
            // Use the active topology so stats reflect the live module set,
            // including any dynamically installed/uninstalled modules.
            var topology = _initialized ? _activeTopology : null;
            var source = topology != null ? (IEnumerable<ModuleEntry>)topology.Modules : _modules;
            foreach (var entry in source)
            {
                stats.Add(new ModuleStats
                {
                    ModuleName = entry.Module.Name,
                    ExecutionCount = entry.ExecutionCount,
                    CircuitState = entry.CircuitBreaker?.State ?? CircuitState.Closed,
                    FailureCount = entry.CircuitBreaker?.FailureCount ?? 0
                });
                
                entry.ExecutionCount = 0;
            }
            return stats;
        }

        /// <summary>
        /// Returns a diagnostics snapshot for all currently active modules.
        /// This method does not reset counters.
        /// </summary>
        public IReadOnlyList<ModuleDiagnostics> GetModuleDiagnostics()
        {
            var diagnostics = new List<ModuleDiagnostics>();
            var topology = _initialized ? _activeTopology : null;
            var source = topology != null ? (IEnumerable<ModuleEntry>)topology.Modules : _modules;

            foreach (var entry in source)
            {
                var policy = entry.Module.Policy;
                var targetHz = policy.TargetFrequencyHz == 0 ? 60 : policy.TargetFrequencyHz;

                diagnostics.Add(new ModuleDiagnostics
                {
                    ModuleName = entry.Module.Name,
                    ModuleTypeName = entry.Module.GetType().Name,
                    RunMode = policy.Mode,
                    DataStrategy = policy.Strategy,
                    TargetFrequencyHz = targetHz,
                    LifecycleState = entry.LifecycleState,
                    CircuitState = entry.CircuitBreaker?.State ?? CircuitState.Closed,
                    ExecutionCount = entry.ExecutionCount,
                    FailureCount = entry.CircuitBreaker?.FailureCount ?? 0
                });
            }

            return diagnostics.AsReadOnly();
        }

        /// <summary>
        /// Recursively searches registered global systems and active modules
        /// to determine which module owns a specific system instance.
        /// </summary>
        public string GetModuleNameForSystem(IEcsModuleSystem targetSystem)
        {
            if (SearchSystemList(_registeredGlobalSystems, targetSystem))
                return "Global";

            var topology = _initialized ? _activeTopology : null;
            if (topology != null)
            {
                foreach (var entry in topology.Modules)
                {
                    if (entry.RegisteredSystems != null && SearchSystemList(entry.RegisteredSystems, targetSystem))
                        return entry.Module.Name;
                    if (entry.ManualSystems != null && SearchSystemList(entry.ManualSystems, targetSystem))
                        return entry.Module.Name;
                }
            }

            return "Unknown";
        }

        private static bool SearchSystemList(IEnumerable<IEcsModuleSystem> list, IEcsModuleSystem target)
        {
            foreach (var system in list)
            {
                if (system == target)
                    return true;

                if (system is ISystemGroup group && SearchSystemList(group.GetSystems(), target))
                    return true;
            }

            return false;
        }
        
        /// <summary>⭐ CE-3427 C-1 — live play: a slow module's cadence is wall clock from its last dispatch (true) or <c>60/Hz</c>
        /// rendered frames from its harvest (false). Taken from <see cref="FdpConfig.SlowModulesByWallClock"/> at construction.</summary>
        public bool SlowModulesByWallClock { get; set; } = FdpConfig.SlowModulesByWallClock;

        private bool ShouldRunThisFrame(ModuleEntry entry)
        {
            var policy = entry.Module.Policy;

            // ⭐ CE-3292 (R-3035) — stepped mode: a slow or asynchronous module runs only on a step, and a slow one only when the step
            //   enters a new sim-time slot. ⛔ Not on a paused frame: the number of those is the wall clock's.
            bool steppedRule = _steppedFrame && IsSlowOrAsync(policy);
            if (steppedRule && !_advancingFrame) return false;
            
            // 1. Reactive Check (Batch-02)
            bool triggered = false;
            
            if (entry.Module.WatchEvents != null && entry.Module.WatchEvents.Count > 0)
            {
                foreach (var evt in entry.Module.WatchEvents)
                {
                    if (_liveWorld.Bus.HasEvent(evt))
                    {
                        triggered = true;
                        break;
                    }
                }
            }
            
            if (!triggered && entry.Module.WatchComponents != null && entry.Module.WatchComponents.Count > 0)
            {
                foreach (var comp in entry.Module.WatchComponents)
                {
                     if (_liveWorld.HasComponentChanged(comp, entry.LastRunTick))
                     {
                         triggered = true;
                         break;
                     }
                }
            }
            
            if (triggered) return true;
            
            // 2. Periodic Check
            int targetHz = policy.TargetFrequencyHz;
            if (targetHz <= 0) targetHz = 60; // 0 means every frame
            
            if (targetHz >= 60) return true;

            // ⭐ CE-3292 — a slot of 1/targetHz s of SIM time, anchored at t = 0: the same steps run it in every run of a timeline.
            if (steppedRule) return SlotOf(entry) != entry.LastRunSlot;
            
            // ⭐ CE-3427 C-1 — the user's intent (2026-10-21, DESIGN_Time_Architecture §17): "the 10Hz and such were meant to be
            //   wall clock to ease the CPU". Measured frame-counted: a 120 ms EQS run then waited 230 ms more (2.9 runs/s, not 10).
            if (SlowModulesByWallClock)
                return System.Diagnostics.Stopwatch.GetElapsedTime(entry.LastDispatchTimestamp).TotalSeconds >= 1.0 / targetHz;

            int framesToSkip = 60 / targetHz;
            if (framesToSkip < 1) framesToSkip = 1;
            
            return (entry.FramesSinceLastRun + 1) >= framesToSkip;
        }
        
        /// <summary>⭐ CE-3292 — slow (below 60 Hz) or asynchronous: the modules whose timing stepped mode pins to sim time.</summary>
        private static bool IsSlowOrAsync(ExecutionPolicy policy)
            => policy.Mode == RunMode.Asynchronous || policy.TargetFrequencyHz is > 0 and < 60;

        /// <summary>⭐ CE-3292 — which 1/Hz-second slot of sim time this frame is in (<see cref="long.MinValue"/> for a 60 Hz+ module).</summary>
        private long SlotOf(ModuleEntry entry)
        {
            int hz = entry.Module.Policy.TargetFrequencyHz;
            if (hz <= 0 || hz >= 60) return long.MinValue;
            return (long)Math.Floor(_frameSimTime * hz + 1e-6);
        }

        /// <summary>⭐ CE-3292 — waits for a background run to its end: a run dispatched on a stepped frame has no timeout (F-3, CE-4503), any other
        /// is bounded by its own (<c>ExecuteModuleSafe</c> always completes).</summary>
        private static void WaitForRun(Task task)
        {
            try { task.Wait(); }
            catch (AggregateException) { /* a faulted run is reported by HarvestEntry */ }
        }

        private Action<EntityRepository>? _schemaSetup;

        /// <summary>
        /// Sets the schema setup action used to initialize registered component types
        /// on internal repositories (e.g. snapshots for SoD or replicas for GDB).
        /// </summary>
        public void SetSchemaSetup(Action<EntityRepository> setup)
        {
            _schemaSetup = setup;
        }
        
        /// <summary>
        /// Swap the time controller at runtime (e.g., pause/unpause in distributed systems).
        /// Transfers state from old to new controller.
        /// </summary>
        public void SwapTimeController(ITimeController newController)
        {
            if (newController == null)
                throw new ArgumentNullException(nameof(newController));
            
            if (!_initialized)
                throw new InvalidOperationException("Cannot swap controller before Initialize()");
            
            // Get current state from old controller
            var currentState = _timeController!.GetCurrentState();
            float currentScale = _timeController!.GetTimeScale();
            
            // Seed new controller with current state
            newController.SeedState(currentState);
            newController.SetTimeScale(currentScale);
            
            // Dispose old controller
            _timeController?.Dispose();
            
            // Install new controller
            _timeController = newController;
            
            // Update CurrentTime property
            CurrentTime = currentState;
            
            FdpLog<ModuleHostKernel>.Info(
                "[TimeController] Swapped to {0}, TotalTime={1:F3}s, Frame={2}",
                newController.GetType().Name,
                currentState.TotalTime,
                currentState.FrameNumber);
        }
        
        /// <summary>
        /// Get current time controller (for inspection/debugging).
        /// </summary>
        public ITimeController GetTimeController()
        {
            if (_timeController == null)
                throw new InvalidOperationException("Time controller not initialized yet");
            
            return _timeController;
        }

        /// <summary>
        /// Manually advance a single frame (Stepped/Paused mode).
        /// </summary>
        public void StepFrame(float deltaTime)
        {
            if (!_initialized) throw new InvalidOperationException("Not initialized");
            
            GlobalTime time;
            
            // Support different stepping controllers
            if (_timeController is ISteppableTimeController steppable)
            {
                time = steppable.Step(deltaTime);
            }
            else
            {
                 throw new InvalidOperationException($"Current controller {_timeController?.GetType().Name} does not support manual stepping.");
            }
            
            CurrentTime = time;
            UpdateInternal(time.DeltaTime, time);
        }
        


        /// <summary>
        /// Releases all kernel resources, waits for in-flight module tasks (up to 2 s),
        /// and disposes snapshot providers.
        ///
        /// <para><b>Module disposal:</b>
        /// Registered <see cref="IEcsModule"/> instances that implement <see cref="IDisposable"/>
        /// are <b>not</b> disposed here (see <see cref="RegisterModule"/> for the ownership contract).
        /// Only snapshot providers are disposed automatically.  Modules removed via
        /// <see cref="UninstallModuleAsync"/> are an exception — they are disposed on the
        /// background drain thread when their in-flight tasks complete.
        /// </para>
        /// </summary>
        private readonly int _modeSlot;

        public void Dispose()
        {
            Fdp.Core.Jobs.SimulationModeSelector.Unregister(_modeSlot);
            // Collect all in-flight tasks: active + draining modules
            var allModules = _initialized
                ? _activeTopology.Modules.Concat(_drainingModules)
                : _modules.AsEnumerable();

            // ⭐ CE-3077 — a timed-out run parked as a ZOMBIE (CE-3066) is in flight too: the park nulls CurrentTask, so
            //   this wait used to skip it and the providers below freed the snapshot it was still reading
            //   (AccessViolation in EntityIndex.IsAlive from VisionBroadphase.Rebuild, at editor teardown).
            var pendingTasks = allModules
                .SelectMany(m => new[] { m.CurrentTask, m.ZombieTask })
                .Where(t => t != null && !t.IsCompleted)
                .Select(t => t!)
                .ToArray();
            
            if (pendingTasks.Length > 0)
            {
                try 
                {
                    Task.WaitAll(pendingTasks, 2000); // Wait up to 2s
                }
                catch (AggregateException) { /* Ignore faults */ }
                catch (TimeoutException) { /* Proceed anyway */ }
            }

            // Dispose providers — deduplicate to avoid double-dispose on shared providers
            var disposedProviders = new HashSet<object>(ReferenceEqualityComparer.Instance);
            // ⭐ CE-3077 — a zombie STILL running after the wait keeps its provider (and the snapshot it reads) alive: leaking
            //   one provider at teardown is safe, freeing native memory under a running reader is a process crash.
            foreach (var entry in allModules)
            {
                if (entry.ZombieTask is { IsCompleted: false })
                {
                    if (entry.Provider != null)       disposedProviders.Add(entry.Provider);
                    if (entry.ZombieProvider != null) disposedProviders.Add(entry.ZombieProvider);
                    Console.Error.WriteLine(
                        $"[ModuleHost][TIMEOUT] Module '{entry.Module.Name}': the abandoned run is still executing at shutdown; " +
                        "its snapshot provider is left undisposed rather than freed under it.");
                }
            }
            foreach (var entry in allModules)
            {
                if (entry.Provider is IDisposable disposable && disposedProviders.Add(entry.Provider))
                {
                    disposable.Dispose();
                }
            }
            
            _timeController?.Dispose();
            // QA-006: the snapshot pool this kernel built in Initialize() owns TEN EntityRepository
            // instances (warmupCount: 10). Disposing the providers above does not reach them, so until
            // this line every kernel teardown leaked ten worlds' worth of native chunk tables.
            _snapshotPool?.Dispose();
            _topologyChangeSemaphore.Dispose();
            _modules.Clear();
            _drainingModules.Clear();
        }
        
        // ═══════════════════════════════════════════════════════════════════════════════
        // Dynamic Module Hot-Plugging: Public API
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Asynchronously installs a module into the live kernel without interrupting the
        /// 60Hz main loop. Returns a <see cref="Task"/> that completes once the module is
        /// fully live — its systems are executing, its memory is allocated, and the next
        /// frame will tick it.
        /// 
        /// <para>
        /// The heavy work (provider allocation, dependency graph compilation) is performed
        /// entirely on a background thread. The main thread only performs an O(1) atomic
        /// pointer swap during the next <see cref="SystemPhase.BeforeSync"/> phase.
        /// </para>
        ///
        /// <para>
        /// Concurrent calls are serialized: each caller waits until the previous topology
        /// change has been committed before starting its own background compilation.
        /// </para>
        /// </summary>
        /// <param name="module">The module to install. Must not already be installed.</param>
        /// <exception cref="ArgumentNullException"><paramref name="module"/> is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Kernel not initialized, or <paramref name="module"/> is already installed.
        /// </exception>
        public async Task InstallModuleAsync(IEcsModule module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            if (!_initialized)
                throw new InvalidOperationException(
                    "Cannot dynamically install modules before Initialize() is called.");

            await _topologyChangeSemaphore.WaitAsync().ConfigureAwait(false);
            try
            {
                // Guard against double-install
                var currentTopology = Volatile.Read(ref _activeTopology);
                if (currentTopology.Modules.Any(e => e.Module == module))
                    throw new InvalidOperationException(
                        $"Module '{module.Name}' is already installed in this kernel.");

                var policy = module.Policy;
                var newEntry = new ModuleEntry
                {
                    Module = module,
                    TickPolicy = TickModes.OfModule(module.GetType()),   // CE-3293 (R-3036): no default
                    Provider = null!,
                    FramesSinceLastRun = 0,
                    MaxExpectedRuntimeMs = policy.MaxExpectedRuntimeMs > 0 ? policy.MaxExpectedRuntimeMs : 1000,
                    FailureThreshold = policy.FailureThreshold > 0 ? policy.FailureThreshold : 3,
                    CircuitResetTimeoutMs = policy.CircuitResetTimeoutMs > 0 ? policy.CircuitResetTimeoutMs : 5000,
                    CircuitBreaker = NewBreaker(module,
                        failureThreshold: policy.FailureThreshold > 0 ? policy.FailureThreshold : 3,
                        resetTimeoutMs: policy.CircuitResetTimeoutMs > 0 ? policy.CircuitResetTimeoutMs : 5000),
                    LifecycleState = ModuleLifecycleState.Loading
                };

                // Compile the new topology on a background thread — no stalls on the 60Hz loop.
                var newTopology = await Task.Run(() =>
                {
                    // Take a consistent snapshot of the current modules as our baseline.
                    var baseline = Volatile.Read(ref _activeTopology);
                    var newModuleList = new List<ModuleEntry>(baseline.Modules) { newEntry };

                    // Task 2 – ECS Schema Upgrade: register novel component types before
                    // provider allocation so GetComponentMask sees valid type IDs.
                    EnsureComponentsRegistered(module);

                    // Provision memory/providers for the new module.
                    // This is the heavy work: mask calculation, pool allocation, etc.
                    AssignProviderForDynamicInstall(newModuleList, newEntry);

                    newEntry.LifecycleState = ModuleLifecycleState.Ready;

                    return BuildTopology(newModuleList);
                }).ConfigureAwait(false);

                // Queue the swap for the main thread to apply at the next BeforeSync boundary.
                var swapTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                Volatile.Write(ref _pendingOperation,
                    new PendingTopologyOperation(newTopology, swapTcs, drainEntries: null));

                // Await the main thread's confirmation that the swap has happened.
                // Once this returns the module is live.
                await swapTcs.Task.ConfigureAwait(false);

                FdpLog<ModuleHostKernel>.Info(
                    "[ModuleHost] Module '{0}' installed and live.", module.Name);
            }
            finally
            {
                _topologyChangeSemaphore.Release();
            }
        }

        /// <summary>
        /// Asynchronously uninstalls a module from the live kernel. Returns a <see cref="Task"/>
        /// that completes only after the module has been fully drained:
        /// <list type="bullet">
        ///   <item>Its entry has been atomically removed from the execution topology.</item>
        ///   <item>All in-flight background tasks have finished execution.</item>
        ///   <item>All leased views have been returned to their providers.</item>
        ///   <item>Exclusive providers and unmanaged memory pools have been disposed.</item>
        /// </list>
        ///
        /// <para>
        /// The main thread's harvest loop manages draining natively — no disconnected
        /// background monitors that could race with <see cref="EntityRepository"/> access.
        /// </para>
        /// </summary>
        /// <param name="module">The module to uninstall. Must currently be installed.</param>
        /// <exception cref="ArgumentNullException"><paramref name="module"/> is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Kernel not initialized, or <paramref name="module"/> is not currently installed.
        /// </exception>
        public async Task UninstallModuleAsync(IEcsModule module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            if (!_initialized)
                throw new InvalidOperationException(
                    "Cannot dynamically uninstall modules before Initialize() is called.");

            await _topologyChangeSemaphore.WaitAsync().ConfigureAwait(false);
            try
            {
                var currentTopology = Volatile.Read(ref _activeTopology);
                var targetEntry = currentTopology.Modules.FirstOrDefault(e => e.Module == module);
                if (targetEntry == null)
                    throw new InvalidOperationException(
                        $"Module '{module.Name}' is not currently installed in this kernel.");

                // Mark as draining and set up the drain completion source.
                targetEntry.LifecycleState = ModuleLifecycleState.Draining;
                var drainTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                targetEntry.DrainCompletionSource = drainTcs;

                // Build new topology without the module on a background thread.
                var newTopology = await Task.Run(() =>
                {
                    var current = Volatile.Read(ref _activeTopology);
                    var newModuleList = current.Modules
                        .Where(e => e != targetEntry)
                        .ToList();
                    return BuildTopology(newModuleList);
                }).ConfigureAwait(false);

                // Queue the swap — and pass the entry so UpdateInternal adds it to _drainingModules.
                var swapTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                Volatile.Write(ref _pendingOperation,
                    new PendingTopologyOperation(newTopology, swapTcs, drainEntries: new[] { targetEntry }));

                // Wait for the swap (module is now unhooked from dispatching — new ticks stop).
                await swapTcs.Task.ConfigureAwait(false);

                FdpLog<ModuleHostKernel>.Info(
                    "[ModuleHost] Module '{0}' unhooked from topology. Draining...", module.Name);

                // Wait for the native harvest loop to fully drain and dispose the module.
                // This Task completes only when HarvestEntry has released the leased view
                // and the background disposal worker has finished.
                await drainTcs.Task.ConfigureAwait(false);

                FdpLog<ModuleHostKernel>.Info(
                    "[ModuleHost] Module '{0}' fully drained and disposed.", module.Name);
            }
            finally
            {
                _topologyChangeSemaphore.Release();
            }
        }

        // ===============================================================================
        // Dynamic Module Hot-Plugging: Batch Public API
        // ===============================================================================

        /// <summary>
        /// Asynchronously installs multiple modules into the live kernel as a single atomic
        /// operation. All requested modules are compiled into one new
        /// <see cref="KernelExecutionTopology"/> on a background thread; the 60&nbsp;Hz main
        /// loop is only paused for an O(1) pointer swap at the next
        /// <see cref="SystemPhase.BeforeSync"/> boundary, at which point every module in the
        /// batch becomes live simultaneously — no torn states.
        /// </summary>
        /// <param name="modules">The modules to install. None may already be installed.</param>
        /// <exception cref="ArgumentNullException"><paramref name="modules"/> or any element is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Kernel not initialized, or any module in the list is already installed.
        /// </exception>
        public async Task InstallModulesAsync(IReadOnlyList<IEcsModule> modules)
        {
            if (modules == null) throw new ArgumentNullException(nameof(modules));
            if (modules.Count == 0) return;
            if (!_initialized)
                throw new InvalidOperationException(
                    "Cannot dynamically install modules before Initialize() is called.");

            await _topologyChangeSemaphore.WaitAsync().ConfigureAwait(false);
            try
            {
                var currentTopology = Volatile.Read(ref _activeTopology);

                // Validate: no nulls, no double-installs
                foreach (var m in modules)
                {
                    if (m == null) throw new ArgumentNullException(nameof(modules),
                        "Module list must not contain null entries.");
                    if (currentTopology.Modules.Any(e => e.Module == m))
                        throw new InvalidOperationException(
                            $"Module '{m.Name}' is already installed in this kernel.");
                }

                // Create all new entries upfront with Loading state.
                var newEntries = new List<ModuleEntry>(modules.Count);
                foreach (var m in modules)
                {
                    var policy = m.Policy;
                    newEntries.Add(new ModuleEntry
                    {
                        Module = m,
                        TickPolicy = TickModes.OfModule(m.GetType()),   // CE-3293 (R-3036): no default
                        Provider = null!,
                        FramesSinceLastRun = 0,
                        MaxExpectedRuntimeMs  = policy.MaxExpectedRuntimeMs  > 0 ? policy.MaxExpectedRuntimeMs  : 1000,
                        FailureThreshold      = policy.FailureThreshold      > 0 ? policy.FailureThreshold      : 3,
                        CircuitResetTimeoutMs = policy.CircuitResetTimeoutMs > 0 ? policy.CircuitResetTimeoutMs : 5000,
                        CircuitBreaker = NewBreaker(m,
                            failureThreshold:    policy.FailureThreshold      > 0 ? policy.FailureThreshold      : 3,
                            resetTimeoutMs:      policy.CircuitResetTimeoutMs > 0 ? policy.CircuitResetTimeoutMs : 5000),
                        LifecycleState = ModuleLifecycleState.Loading
                    });
                }

                // Compile a single new topology with ALL new entries — background thread.
                var newTopology = await Task.Run(() =>
                {
                    var baseline = Volatile.Read(ref _activeTopology);
                    var newModuleList = new List<ModuleEntry>(baseline.Modules);
                    newModuleList.AddRange(newEntries);

                    // Schema upgrade for all new modules before provider assignment.
                    foreach (var entry in newEntries)
                        EnsureComponentsRegistered(entry.Module);

                    // Assign providers sequentially so that each successive module sees the
                    // providers already assigned to earlier modules in the batch (convoy detection).
                    foreach (var entry in newEntries)
                        AssignProviderForDynamicInstall(newModuleList, entry);

                    foreach (var entry in newEntries)
                        entry.LifecycleState = ModuleLifecycleState.Ready;

                    return BuildTopology(newModuleList);
                }).ConfigureAwait(false);

                // Single atomic swap activates every new module in the same frame.
                var swapTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                Volatile.Write(ref _pendingOperation,
                    new PendingTopologyOperation(newTopology, swapTcs, drainEntries: null));

                await swapTcs.Task.ConfigureAwait(false);

                FdpLog<ModuleHostKernel>.Info(
                    "[ModuleHost] Batch-installed {0} module(s) atomically.", modules.Count);
            }
            finally
            {
                _topologyChangeSemaphore.Release();
            }
        }

        /// <summary>
        /// Asynchronously uninstalls multiple modules from the live kernel as a single atomic
        /// operation. All specified modules are removed from the topology in one background
        /// compilation pass and the pointer swap deactivates them all in the same frame.
        /// Returns only after every removed module has been fully drained and disposed.
        /// </summary>
        /// <param name="modules">The modules to uninstall. All must currently be installed.</param>
        /// <exception cref="ArgumentNullException"><paramref name="modules"/> or any element is null.</exception>
        /// <exception cref="InvalidOperationException">
        /// Kernel not initialized, or any module in the list is not currently installed.
        /// </exception>
        public async Task UninstallModulesAsync(IReadOnlyList<IEcsModule> modules)
        {
            if (modules == null) throw new ArgumentNullException(nameof(modules));
            if (modules.Count == 0) return;
            if (!_initialized)
                throw new InvalidOperationException(
                    "Cannot dynamically uninstall modules before Initialize() is called.");

            await _topologyChangeSemaphore.WaitAsync().ConfigureAwait(false);
            try
            {
                var currentTopology = Volatile.Read(ref _activeTopology);

                // Resolve entries and set up drain TCS for each module.
                var targetEntries = new List<ModuleEntry>(modules.Count);
                var drainTcsList  = new List<TaskCompletionSource>(modules.Count);

                foreach (var m in modules)
                {
                    if (m == null) throw new ArgumentNullException(nameof(modules),
                        "Module list must not contain null entries.");
                    var entry = currentTopology.Modules.FirstOrDefault(e => e.Module == m);
                    if (entry == null)
                        throw new InvalidOperationException(
                            $"Module '{m.Name}' is not currently installed in this kernel.");

                    entry.LifecycleState = ModuleLifecycleState.Draining;
                    var drainTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    entry.DrainCompletionSource = drainTcs;

                    targetEntries.Add(entry);
                    drainTcsList.Add(drainTcs);
                }

                // Build topology without the removed modules.
                var newTopology = await Task.Run(() =>
                {
                    var current = Volatile.Read(ref _activeTopology);
                    var newModuleList = current.Modules
                        .Where(e => !targetEntries.Contains(e))
                        .ToList();
                    return BuildTopology(newModuleList);
                }).ConfigureAwait(false);

                // Single atomic swap removes all modules simultaneously.
                var swapTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                Volatile.Write(ref _pendingOperation,
                    new PendingTopologyOperation(newTopology, swapTcs, drainEntries: targetEntries));

                await swapTcs.Task.ConfigureAwait(false);

                FdpLog<ModuleHostKernel>.Info(
                    "[ModuleHost] Batch-unhooked {0} module(s). Draining...", modules.Count);

                // Wait until every removed module has been fully harvested and disposed.
                await Task.WhenAll(drainTcsList.Select(t => t.Task)).ConfigureAwait(false);

                FdpLog<ModuleHostKernel>.Info(
                    "[ModuleHost] Batch-uninstall of {0} module(s) complete.", modules.Count);
            }
            finally
            {
                _topologyChangeSemaphore.Release();
            }
        }

        /// <summary>
        /// Returns whether the specified module is currently installed and active in the kernel.
        /// </summary>
        public bool IsModuleInstalled(IEcsModule module)
        {
            if (!_initialized) return false;
            return _activeTopology.Modules.Any(e => e.Module == module);
        }

        /// <summary>
        /// Returns the <see cref="ModuleLifecycleState"/> of the specified module,
        /// or <c>null</c> if the module is not known to the kernel in any state.
        /// </summary>
        public ModuleLifecycleState? GetModuleLifecycleState(IEcsModule module)
        {
            if (!_initialized) return null;

            // Check active topology
            var active = _activeTopology.Modules.FirstOrDefault(e => e.Module == module);
            if (active != null) return active.LifecycleState;

            // Check draining
            var draining = _drainingModules.FirstOrDefault(e => e.Module == module);
            if (draining != null) return draining.LifecycleState;

            return null;
        }

        // ═══════════════════════════════════════════════════════════════════════════════
        // Dynamic Module Hot-Plugging: Internal Helpers
        // ═══════════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Compiles a new <see cref="KernelExecutionTopology"/> from the given module list.
        /// Creates a fresh <see cref="SystemScheduler"/>, registers all global systems and
        /// all module-provided systems (reusing cached instances where possible), then
        /// performs topological sorting. Safe to call from any thread.
        /// </summary>
        private KernelExecutionTopology BuildTopology(List<ModuleEntry> modules)
        {
            var scheduler = new SystemScheduler { FeatureGate = FeatureGate };

            // Static global systems always come first in every topology
            foreach (var sys in _registeredGlobalSystems)
                scheduler.RegisterSystem(sys);

            // Module-provided systems — reuse cached instances to preserve state
            foreach (var entry in modules)
            {
                if (entry.RegisteredSystems != null)
                {
                    // Re-register the same instances (no new objects created)
                    foreach (var sys in entry.RegisteredSystems)
                        scheduler.RegisterSystem(sys, entry.Module.GetType());

                    // Backward-compat safety for entries created before SimulationSystems existed.
                    if (entry.SimulationSystems == null)
                    {
                        entry.SimulationSystems = entry.RegisteredSystems
                            .Where(sys =>
                            {
                                var attr = (UpdateInPhaseAttribute?)Attribute.GetCustomAttribute(
                                    sys.GetType(), typeof(UpdateInPhaseAttribute), inherit: true);
                                return attr != null && attr.Phase == SystemPhase.Simulation;
                            })
                            .ToList();
                    }
                }
                else
                {
                    // First time: capture system instances via CapturingSystemRegistry
                    var capturing = new CapturingSystemRegistry(scheduler, entry.Module.GetType());
                    entry.Module.RegisterSystems(capturing);
                    entry.RegisteredSystems = capturing.Captured;
                    entry.SimulationSystems = capturing.SimulationCaptured;
                    entry.ManualSystems     = capturing.ManualCaptured;
                }
            }

            scheduler.BuildExecutionOrders();

            return new KernelExecutionTopology(
                modules.AsReadOnly(),
                scheduler);
        }

        /// <summary>
        /// Assigns the appropriate <see cref="ISnapshotProvider"/> to a newly installed
        /// <paramref name="newEntry"/> using a topology-wide evaluation of the full
        /// <paramref name="allModules"/> list. This ensures that shared providers
        /// (e.g. <see cref="SharedSnapshotProvider"/> for SoD convoys) correctly incorporate
        /// the new module's component mask and aren't allocated in isolation.
        ///
        /// <para>
        /// For the initial version, existing modules keep their providers unless they need
        /// to join a new shared group. A future enhancement should fully re-evaluate the
        /// <c>UnionMask</c> and replace shared providers when the mask expands.
        /// </para>
        /// </summary>
        private void AssignProviderForDynamicInstall(List<ModuleEntry> allModules, ModuleEntry newEntry)
        {
            // Cache component mask
            newEntry.ComponentMask = GetComponentMask(newEntry.Module);

            try { newEntry.Module.Policy.Validate(); } catch { /* Handled during full init */ }

            var policy = newEntry.Module.Policy;

            switch (policy.Strategy)
            {
                case DataStrategy.Direct:
                    newEntry.Provider = null!;
                    newEntry.HasExclusiveProvider = false;
                    break;

                case DataStrategy.GDB:
                {
                    // Find existing GDB group members with the same execution characteristics
                    var groupMembers = allModules
                        .Where(e => e != newEntry
                            && e.Module.Policy.Strategy == DataStrategy.GDB
                            && e.Module.Policy.Mode == policy.Mode
                            && e.Module.Policy.TargetFrequencyHz == policy.TargetFrequencyHz
                            && e.Module.Policy.Mode != RunMode.Asynchronous
                            && e.Provider is DoubleBufferProvider
                            && !e.HasManualProvider)
                        .ToList();

                    if (groupMembers.Count > 0)
                    {
                        var existingGdb = groupMembers[0].Provider as DoubleBufferProvider;

                        // Re-evaluate UnionMask: if the new module introduces components not
                        // covered by the current provider, allocate a wider provider.
                        if (existingGdb?.UnionMask == null)
                        {
                            // Provider is full-sync — already covers all components.
                            newEntry.Provider = groupMembers[0].Provider;
                            newEntry.HasExclusiveProvider = false;
                        }
                        else
                        {
                            var allInConvoy = groupMembers.Concat(new[] { newEntry }).ToList();
                            var newUnionMask = CalculateUnionMask(allInConvoy);

                            if (newUnionMask.Equals(existingGdb.UnionMask.Value))
                            {
                                // Mask unchanged — reuse the existing provider.
                                newEntry.Provider = groupMembers[0].Provider;
                                newEntry.HasExclusiveProvider = false;
                            }
                            else
                            {
                                // Mask expanded: allocate a new DoubleBufferProvider with wider mask.
                                var newGdbProvider = new DoubleBufferProvider(
                                    _liveWorld, _eventAccumulator, newUnionMask, _schemaSetup);

                                // Point all convoy members (+ new entry) at the new provider.
                                // Old provider will be unreferenced and eligible for GC once
                                // any in-flight views from the previous frame are released.
                                // ⭐ CE-3293 S4 — it stops holding the event history now.
                                (existingGdb as Fdp.ModuleHost.Providers.IEventHistoryReader)?.ReleaseEventReader();
                                foreach (var e in allInConvoy)
                                {
                                    e.Provider = newGdbProvider;
                                    e.HasExclusiveProvider = false;
                                }
                            }
                        }
                    }
                    else
                    {
                        var unionMask = CalculateUnionMask(new List<ModuleEntry> { newEntry });
                        newEntry.Provider = new DoubleBufferProvider(
                            _liveWorld, _eventAccumulator, unionMask, _schemaSetup);
                        newEntry.HasExclusiveProvider = true;
                    }
                    break;
                }

                case DataStrategy.SoD:
                {
                    var groupMembers = allModules
                        .Where(e => e != newEntry
                            && e.Module.Policy.Strategy == DataStrategy.SoD
                            && e.Module.Policy.Mode == policy.Mode
                            && e.Module.Policy.TargetFrequencyHz == policy.TargetFrequencyHz
                            && e.Module.Policy.Mode != RunMode.Asynchronous
                            && !e.HasManualProvider)
                        .ToList();

                    if (groupMembers.Count == 0)
                    {
                        // Exclusive OnDemandProvider for a solo module
                        newEntry.Provider = new OnDemandProvider(
                            _liveWorld, _eventAccumulator, newEntry.ComponentMask,
                            _schemaSetup, initialPoolSize: 5);
                        newEntry.HasExclusiveProvider = true;
                    }
                    else
                    {
                        // Find existing shared provider for the convoy
                        var existingShared = groupMembers
                            .FirstOrDefault(e => e.Provider is SharedSnapshotProvider)
                            ?.Provider as SharedSnapshotProvider;

                        if (existingShared != null)
                        {
                            // Re-evaluate UnionMask: if the incoming module introduces components not
                            // covered by the existing provider, allocate a new wider provider.
                            var allInConvoy = groupMembers.Concat(new[] { newEntry }).ToList();
                            var newUnionMask = CalculateUnionMask(allInConvoy);

                            if (newUnionMask.Equals(existingShared.UnionMask))
                            {
                                // Mask unchanged — reuse the existing shared provider.
                                newEntry.Provider = existingShared;
                                newEntry.HasExclusiveProvider = false;
                            }
                            else
                            {
                                // Mask expanded: allocate a new SharedSnapshotProvider.
                                var newSharedProvider = new SharedSnapshotProvider(
                                    _liveWorld, _eventAccumulator, newUnionMask, _snapshotPool!);

                                // Reroute all convoy members (+ new entry) to the new provider.
                                // The old provider will naturally drain as in-flight views are
                                // released back to it by the still-running harvest loop.
                                // ⭐ CE-3293 S4 — it stops holding the event history now.
                                existingShared.ReleaseEventReader();
                                foreach (var e in allInConvoy)
                                {
                                    e.Provider = newSharedProvider;
                                    e.HasExclusiveProvider = false;
                                }
                            }
                        }
                        else
                        {
                            // Promote the convoy to a SharedSnapshotProvider
                            var groupPlusnew = groupMembers.Concat(new[] { newEntry }).ToList();
                            var unionMask = CalculateUnionMask(groupPlusnew);
                            var sharedProvider = new SharedSnapshotProvider(
                                _liveWorld, _eventAccumulator, unionMask, _snapshotPool!);

                            foreach (var e in groupPlusnew)
                            {
                                // ⭐ CE-3293 S4 — each member's own provider stops holding the event history
                                (e.Provider as Fdp.ModuleHost.Providers.IEventHistoryReader)?.ReleaseEventReader();
                                e.Provider = sharedProvider;
                                e.HasExclusiveProvider = false;
                            }
                        }
                    }
                    break;
                }

                default:
                    FdpLog<ModuleHostKernel>.Warn(
                        "[ModuleHost] Unknown DataStrategy for module '{0}'. No provider assigned.",
                        newEntry.Module.Name);
                    break;
            }
        }

        internal class ModuleEntry
        {
            public IEcsModule Module { get; set; } = null!;
            /// <summary>⭐ CE-4433 — this module's part labels for <see cref="KernelFrameTimings"/>, built once.</summary>
            internal string? TimingSyncPoint, TimingHarvest, TimingAcquire, TimingRun;
            /// <summary>⭐ CE-3293 (R-3036) — when the module's own Tick runs (and, for a background module, its dispatch). Read at
            /// registration; gated from S5 on.</summary>
            public TickPolicy TickPolicy { get; set; }
            public ISnapshotProvider Provider { get; set; } = null!;
            public int FramesSinceLastRun { get; set; }
            /// <summary>⭐ CE-3427 C-1 — the Stopwatch timestamp of the last dispatch (the live wall-clock cadence).</summary>
            public long LastDispatchTimestamp { get; set; }
            public ISimulationView? LastView { get; set; }
            public int ExecutionCount; // Field for Interlocked
            
            // Async State (NEW - for World C)
            public Task? CurrentTask { get; set; }

            /// <summary>⭐ CE-3066 — a run that TIMED OUT and was abandoned but is still executing: it keeps reading its view and
            /// writing its command buffers and the module's own state. While it lives the module is NOT re-dispatched and its
            /// view is NOT released (the pool would recycle a snapshot the run is still reading).</summary>
            public Task? ZombieTask { get; set; }
            public ISimulationView? ZombieView { get; set; }
            public ISnapshotProvider? ZombieProvider { get; set; }
            public ISimulationView? LeasedView { get; set; }

            /// <summary>
            /// The <see cref="ISnapshotProvider"/> that issued <see cref="LeasedView"/>.
            /// Captured at acquire time so that <c>HarvestEntry</c> can always release
            /// the view back to the correct provider, even when <see cref="Provider"/> has
            /// been remapped (e.g. on a convoy UnionMask upgrade).
            /// </summary>
            public ISnapshotProvider? LeasedProvider { get; set; }

            public float AccumulatedDeltaTime { get; set; }
            public uint LastRunTick { get; set; }  // For reactive scheduling prep

            /// <summary>⭐ CE-3292 — the sim-time slot of the last run (stepped mode decides the next by it); reset with a new timeline.</summary>
            public long LastRunSlot { get; set; } = long.MinValue;
            /// <summary>⭐ CE-3292 — the timeline the current run was dispatched in; a run from an older one is discarded at harvest.</summary>
            public int DispatchEpoch { get; set; }
            
            // Caching
            public BitMask512 ComponentMask; 
            
            // NEW for BATCH-04: Resilience
            // Fault de-duplication (CE-189). A module that throws every frame used to print a full
            // stack every frame; ten thousand identical lines hide a fault as effectively as silence.
            // The first occurrence of each distinct signature is reported in full, repeats are counted,
            // and the running total is surfaced through GetExecutionStats.
            public string? LastFaultSignature { get; set; }
            public int     LastFaultRepeats;      // Field for Interlocked
            public int     TotalFaults;           // Field for Interlocked

            public ModuleCircuitBreaker? CircuitBreaker { get; set; }
            public int MaxExpectedRuntimeMs { get; set; }
            /// <summary>⭐ F-3 (CE-4503) — a stepped run past <see cref="MaxExpectedRuntimeMs"/> was reported (once per module).</summary>
            public bool SteppedOverrunReported;
            public int FailureThreshold { get; set; }
            public int CircuitResetTimeoutMs { get; set; }

            // ═══════════════════════════════════════════════════════════
            // Dynamic Module Hot-Plugging State
            // ═══════════════════════════════════════════════════════════

            /// <summary>
            /// Current lifecycle state of this module entry.
            /// Transitions: Loading → Ready (on RCU swap-in) → Draining (on RCU swap-out) → Disposed.
            /// </summary>
            public ModuleLifecycleState LifecycleState { get; set; } = ModuleLifecycleState.Ready;

            /// <summary>
            /// Signalled by the main-thread draining harvester once the module's in-flight task
            /// is done and providers are released. Completing this TCS unblocks the
            /// <see cref="ModuleHostKernel.UninstallModuleAsync"/> awaiter.
            /// </summary>
            public TaskCompletionSource? DrainCompletionSource { get; set; }

            /// <summary>
            /// Cached references to system instances registered by this module.
            /// Reused when rebuilding the execution topology to avoid re-creating system objects
            /// and losing any accumulated state (e.g. profiling counters, cached queries).
            /// </summary>
            public List<IEcsModuleSystem>? RegisteredSystems { get; set; }
            /// <summary>⭐ CE-3427 — the systems the module ticks itself (<c>RegisterManualSystem</c>): kept apart from
            /// <see cref="RegisteredSystems"/> (never dispatched by the kernel), recorded only so diagnostics name their module — they read
            /// "Unknown" before, and the scale rig could not tell an off-frame run (EqsSolverSystem) from frame work.</summary>
            public List<IEcsModuleSystem>? ManualSystems { get; set; }

            /// <summary>
            /// Subset of <see cref="RegisteredSystems"/> containing only
            /// <see cref="SystemPhase.Simulation"/> systems.
            /// Used by the module dispatch loop to avoid double-executing
            /// systems that are also driven by global phase execution.
            /// </summary>
            public List<IEcsModuleSystem>? SimulationSystems { get; set; }

            /// <summary>
            /// True when this entry owns its provider exclusively and should dispose it
            /// on teardown. False when the provider is shared with other modules.
            /// </summary>
            public bool HasExclusiveProvider { get; set; }

            /// <summary>
            /// True if the user manually assigned a provider during initial setup.
            /// These modules should NOT be forcefully grouped into shared convoys during dynamic installs.
            /// </summary>
            public bool HasManualProvider { get; set; }
        }

        // ═══════════════════════════════════════════════════════════
        // RCU Infrastructure: Pending Topology Operation
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Represents an atomic topology change compiled on a background thread and
        /// queued for application on the next <see cref="SystemPhase.BeforeSync"/> boundary.
        /// </summary>
        private sealed class PendingTopologyOperation
        {
            /// <summary>The new topology to atomically swap in on the next frame.</summary>
            public KernelExecutionTopology NewTopology { get; }

            /// <summary>
            /// Signalled by the main thread immediately after the pointer swap.
            /// Completing this TCS unblocks the <c>await swapTcs.Task;</c> line in
            /// <see cref="ModuleHostKernel.InstallModuleAsync"/> or
            /// <see cref="ModuleHostKernel.UninstallModuleAsync"/>.
            /// </summary>
            public TaskCompletionSource SwapCompletion { get; }

            /// <summary>
            /// For uninstall operations: the entries removed from the topology.
            /// The main thread adds them to <c>_drainingModules</c> during the swap.
            /// Null or empty for install operations.
            /// </summary>
            public IReadOnlyList<ModuleEntry>? DrainEntries { get; }

            public PendingTopologyOperation(
                KernelExecutionTopology newTopology,
                TaskCompletionSource swapCompletion,
                IReadOnlyList<ModuleEntry>? drainEntries)
            {
                NewTopology = newTopology;
                SwapCompletion = swapCompletion;
                DrainEntries = drainEntries;
            }
        }

        // ═══════════════════════════════════════════════════════════
        // RCU Infrastructure: Capturing System Registry
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Wraps a <see cref="SystemScheduler"/> to record which system instances a module
        /// registers. Cached instances are reused on subsequent topology rebuilds, preserving
        /// system state (e.g. profiling counters, cached queries) across hot-plug events.
        /// </summary>

        private sealed class CapturingSystemRegistry : ISystemRegistry
        {
            private readonly SystemScheduler _scheduler;
            public List<IEcsModuleSystem> Captured { get; } = new();
            public List<IEcsModuleSystem> SimulationCaptured { get; } = new();
            public List<IEcsModuleSystem> ManualCaptured { get; } = new();

            private readonly Type _ownerModule;

            public CapturingSystemRegistry(SystemScheduler scheduler, Type ownerModule)
            {
                _scheduler = scheduler;
                _ownerModule = ownerModule;
            }

            public void RegisterSystem<T>(T system) where T : IEcsModuleSystem
            {
                var attr = (UpdateInPhaseAttribute?)Attribute.GetCustomAttribute(
                    system.GetType(), typeof(UpdateInPhaseAttribute), inherit: true);

                // Capture all module systems so they are preserved across topology rebuilds
                // and removed with the module on uninstall.
                Captured.Add(system);

                if (attr != null && attr.Phase == SystemPhase.Simulation)
                {
                    // Simulation systems are the only ones executed by module dispatch loops.
                    SimulationCaptured.Add(system);
                }

                _scheduler.RegisterSystem(system, _ownerModule);
            }

            public IEcsModuleSystem RegisterManualSystem<T>(T system) where T : IEcsModuleSystem
            {
                // Do NOT add to Captured! Manual systems are meant to be ticked 
                // explicitly by the module's own Tick() method. ManualCaptured only names their module in diagnostics.
                ManualCaptured.Add(system);
                return _scheduler.RegisterManualSystem(system);
            }
        }
    }

}
