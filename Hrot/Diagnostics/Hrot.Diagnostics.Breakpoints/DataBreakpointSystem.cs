using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replay;

namespace Hrot.Diagnostics.Breakpoints;

/// <summary>
/// ECS system that evaluates compiled component predicates and event scanners
/// against the live simulation state each tick.
///
/// Scheduled in <see cref="SystemPhase.PostSimulation"/> so it runs after all module
/// ticks have completed for the frame, but before any rewind is applied.
/// Scheduled after <see cref="RecorderTickSystem"/> (when both are in the same
/// PostSimulation phase) to guarantee the flight recorder captures the natural tick-N
/// state before any rewind is applied.
///
/// Early-out path: if <see cref="IDataBreakpointManager.HasMountedDelegates"/> is false,
/// Execute returns without touching the repository (zero allocation, zero work).
/// </summary>
[UpdateInPhase(SystemPhase.PostSimulation)]
[UpdateAfter(typeof(RecorderTickSystem))]
// ⭐ CE-3935 (G1) — and after the replay's restore: a "changed" condition compares the PreFrame copy with THIS frame, so evaluated before the
//   playback applied the next frame it compared a frame with itself and never fired in a replay (measured: the journal break). An absent system is ignored.
[UpdateAfter(typeof(Fdp.Toolkit.Replay.PlaybackTickSystem))]
[TickMode(TickPolicy.WhenTimeAdvances)]
public sealed class DataBreakpointSystem : IEcsModuleSystem, IReplayFrameCheck
{
    private readonly IDataBreakpointManager _manager;

    // ⭐ CE-3935 — installed once as this world's replay frame check; the world version of the last frame it scanned (that frame is not scanned twice)
    private bool _frameCheckInstalled;
    private uint _frameScannedVersion = uint.MaxValue;
    private readonly bool _eventPath;
    [Fdp.Core.FrameScratch("scratch — cleared at the top of each run and filled from this frame's world")]
    private readonly List<Entity> _pendingHitsBuffer = new();

    /// <summary>
    /// Creates a <see cref="DataBreakpointSystem"/> with component-path support only.
    /// </summary>
    public DataBreakpointSystem(IDataBreakpointManager manager)
        : this(manager, null)
    {
    }

    /// <summary>
    /// Creates a <see cref="DataBreakpointSystem"/> with both component-path and event-path support.
    /// </summary>
    /// <param name="manager">The breakpoint manager that owns breakpoint state.</param>
    /// <param name="bus">
    /// The live event bus. Non-null enables event-scanner breakpoints; pass null to disable the event path. ⭐ CE-3293 S3 — only the
    /// switch: the scanners read the world's events through its repository reads (rule 4 — this system is step-only).
    /// </param>
    public DataBreakpointSystem(IDataBreakpointManager manager, FdpEventBus? bus)
    {
        _manager = manager ?? throw new ArgumentNullException(nameof(manager));
        _eventPath = bus != null;
        // ⭐ CE-3935 — the replay's per-frame check, installed AT CONSTRUCTION on the world the manager watches: every host that builds this system
        //   (the editor, CGF) gets it by construction. 📐 Installed on the first tick instead, a replay opened paused and driven by
        //   POST /replay/advance-frames ran with none (TickMode WhenTimeAdvances: measured, 5000 frames straight past a breakpoint).
        if (manager.World is { } world) { ReplayState.SetFrameCheck(world, this); _frameCheckInstalled = true; }
    }

    /// <inheritdoc/>
    public void Execute(ISimulationView view, float deltaTime)
    {
        if (!_frameCheckInstalled && view is EntityRepository world) { ReplayState.SetFrameCheck(world, this); _frameCheckInstalled = true; }
        // Fast early-out: no compiled delegates mounted.
        // This method intentionally contains no lambdas so that the compiler
        // does not emit closure allocations before this guard is reached.
        if (!_manager.HasMountedDelegates) return;
        ExecuteCore(view);
    }

    /// <summary>The component-predicate scan of THIS frame (CE-1258: a Changed condition compares with the change baseline).</summary>
    private void ScanComponents(EntityRepository repo)
    {
        // ⭐ CE-1258 (BV-28) — a Changed condition compares each entity with the start-of-tick copy, so it is exact per entity.
        using var baseline = Fdp.Toolkit.ReplayBrowser.Search.PredicateChangeBaseline.Use(_manager.ChangeBaseline);

        foreach (var (bp, compiled) in _manager.MountedComponentPredicates)
        {
            // Build a query that filters to entities with all mandatory components.
            var queryBuilder = repo.Query();
            foreach (var t in compiled.MandatoryComponents)
            {
                int componentId = ComponentTypeRegistry.GetId(t);
                if (componentId >= 0)
                    queryBuilder = queryBuilder.WithComponentId(componentId);
            }
            var query = queryBuilder.Build();

            // Collect matches first; OnHit modifies liveRepo (SyncFrom rewind) so it
            // must NOT be called inside the QueryDelta iteration.
            _pendingHitsBuffer.Clear();

            // ⭐ CE-3935 (G1) — a replay SETS the world version to each recorded frame's tick (PlaybackSystem.ApplyFrame), so a seek BACK makes it go
            //   backwards: every restored chunk then looked older than the last scan and was skipped until the replay passed the frame the breakpoint
            //   was armed at (measured: armed at frame 4700, a change at 4685 never fired after a seek to 30 s). ⇒ a version below the last scan is a
            //   seek: scan from scratch.
            if (repo.GlobalVersion < compiled.LastScanVersion) compiled.LastScanVersion = 0;

            // Uses per-predicate LastScanVersion so unchanged chunks are skipped (P11T2).
            foreach (var entity in repo.QueryDelta(query, compiled.LastScanVersion))
            {
                if (bp.FilterEntity is { } filterEntity && filterEntity != entity) continue;
                if (!compiled.Delegate(repo, entity)) continue;
                _pendingHitsBuffer.Add(entity);
            }
            compiled.LastScanVersion = repo.GlobalVersion;   // advance to current version (P11T2)

            foreach (var hitEntity in _pendingHitsBuffer)
                _manager.OnHit(bp, hitEntity);
        }
    }

    // ---- ⭐ CE-3935 — the replay's per-frame check (IReplayFrameCheck) ----

    /// <inheritdoc/>
    public bool Armed => _manager.HasMountedDelegates;

    /// <inheritdoc/>
    public void BeforeFrame(EntityRepository world)
    {
        // what a "changed" compares with: THIS frame's predecessor (per tick it is the PreFrame copy — ChangeBaselineSystem)
        if (_manager.ChangeBaseline is not { } baseline) return;
        var mask = _manager.ChangedComponentMask();
        if (!mask.Equals(default(BitMask512))) baseline.SyncFrom(world, mask);
    }

    /// <inheritdoc/>
    public bool AfterFrame(EntityRepository world)
    {
        ScanComponents(world);
        _frameScannedVersion = world.GlobalVersion;
        return _manager.IsPaused;
    }

    // All lambda/closure code lives here so Execute itself stays allocation-free.
    private void ExecuteCore(ISimulationView view)
    {
        if (view is not EntityRepository repo)
            throw new InvalidOperationException(
                $"DataBreakpointSystem requires EntityRepository, got {view?.GetType().Name ?? "null"}.");

        // ---- Component-data path ----------------------------------------
        // ⭐ CE-3935 — a replay that checked this very frame already (AfterFrame) is not scanned again: a "changed" would fire twice
        if (repo.GlobalVersion != _frameScannedVersion) ScanComponents(repo);
        _frameScannedVersion = uint.MaxValue;

        // ---- Event path -------------------------------------------------

        if (_eventPath)
        {
            foreach (var (bp, scanner) in _manager.MountedEventScanners)
            {
                if (scanner.Evaluate(repo))
                    _manager.OnHit(bp, Entity.Null);
            }
        }

        // ---- Stateful trackers (structural / spatial / lifecycle) --------

        if (_manager.HasStatefulTrackers)
            _manager.EvaluateStatefulBreakpoints(repo);
    }
}
