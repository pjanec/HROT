using System;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Systems;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐⭐ Simulated devices S1a (docs/designs/devices/DESIGN_Simulated_Devices.md §3.5, D-72) — THE DEVICE TICK: every device's logic, every
    /// frame, PAUSED OR NOT. A device is logic that REUSES the brain machinery, never an AI: so it is the brain tick's OWN routine
    /// (<see cref="BrainTickSystem"/>, serial and parallel paths, one code), filtered to <see cref="DeviceInfo"/> and scheduled
    /// <see cref="TickPolicy.EveryFrame"/> — while <see cref="BrainTickSystem"/> walks every brain EXCEPT the devices.
    /// <para>📐 Why a separate EVERY-FRAME entry (not the brain tick's <c>WhenTimeAdvances</c>): an every-frame system reads each frame's events once
    /// (no step window, <c>SystemScheduler.cs:240-270</c>), so nothing a device saw in a pause is read again at resume; and no AI cadence policy can
    /// reach a device. ⭐ As built, a SUBCLASS rather than the design's extracted runner: it is literally the same tick code, with each instance's own
    /// records (the finish latch, the relayout record) — less code, no second loop (ruling 9).</para>
    /// <para>The pre-pass (serial, before the phase): ⛔ nothing while a replay plays (a paused replay must never overwrite the restored state — R3-3);
    /// ⭐ a device whose behaviour is not running (new, finished, faulted, cleared) is STARTED from its <see cref="DeviceInfo.Behavior"/> through the
    /// configured ingress instance (R6-2, R7-12) — in pause too, so a trainee can use a device before time ever advances; a device's logic never stops.
    /// Pause is observation only: the device's logic ticks on SIM time (dt = 0 in pause — R6-4); its INPUT timers run on the <see cref="DeviceClock"/> (R-3120).</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.EveryFrame)]
    public sealed class DeviceTickSystem : BrainTickSystem
    {
        private readonly BehaviorIngressSystem _ingress;
        private readonly BehaviorRegistry _paramsRegistry;   // ⭐ CE-4735 — the strict check of a device's params at its start
        [Fdp.Core.WorldDerived("the world's DeviceClock the merge reads (DeviceClock.Of) — a reference, re-bound when the world changes")]
        private DeviceClock? _clockFor;
        private readonly bool _gate;
        private EntityQuery? _devices;
        private EntityRepository? _queryFor;
        // a device whose start was REFUSED (an unknown behaviour, the gate) is not retried every frame: no string, no allocation — until its run changes
        [Fdp.Core.WorldDerived("a retry guard keyed by entity index + the run's InstanceId: a stale entry (another world) has another InstanceId and costs one retry, never a wrong answer")]
        private readonly System.Collections.Generic.Dictionary<int, (uint Instance, DeviceParams? Params)> _refusedAtInstance = new();
        // ⭐ CE-6672 (§3.10c P-4) — the DeviceParams record each running device was started with: a DIFFERENT record (a reference compare, 0 B) restarts it
        [Fdp.Core.WorldDerived("keyed by entity index: an unknown running device is adopted as it is; a stale entry of another world is overwritten by that device's start")]
        private readonly System.Collections.Generic.Dictionary<int, DeviceParams?> _startedWith = new();

        /// <summary>⭐ SD-S5v (D-138) — the device-side merge of every source's sparse input events (its bookkeeping; its clock is the world's <see cref="DeviceClock"/>,
        /// R-3120 — unless a rail set its own).</summary>
        public DeviceInputMerge Merge { get; } = new();

        /// <summary>Starts ever made (a rail reads it; never reset).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter (rails)")]
        public int Starts { get; private set; }
        /// <summary>⭐ CE-6672 — running devices restarted because their params record was replaced.</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter (rails)")]
        public int Restarts { get; private set; }
        /// <summary>⭐ CE-4735 — devices whose params the strict check refused at their start (each runs nothing; the log names why).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter (rails)")]
        public int Refused { get; private set; }

        public DeviceTickSystem(BehaviorRegistry registry, BehaviorIngressSystem ingress, bool gateOnAuthority = false)
            : base(registry, gateOnAuthority)
        {
            _ingress = ingress ?? throw new ArgumentNullException(nameof(ingress));
            _paramsRegistry = registry;
            _gate = gateOnAuthority;
        }

        protected override bool IsDeviceTick => true;

        protected override bool BeforeDeviceTick(EntityRepository repo)
        {
            if (!repo.IsComponentTypeRegistered<DeviceInfo>() || !repo.IsComponentTypeRegistered<BehaviorState>()) return false;
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(repo)) return false;
            // ⭐⭐ R-3120 DCP-4 / DCP-7 — the DEVICE CLOCK first: the input timers below run on it (sim time running, the wall — or a verify run's fixed step — paused)
            var clock = DeviceClock.Of(repo);
            if (clock.Advance(repo, this, deviceTick: true)) Merge.ForgetAll();   // it went backwards (a load, a seek): every stamp is in its future
            // bound once per world; ⛔ never over a clock a rail set before the first tick (ClockSet with nothing bound by us)
            if (!ReferenceEquals(_clockFor, clock) && (!Merge.ClockSet || _clockFor != null)) { var c = clock; Merge.Clock = () => c.Now; _clockFor = c; }
            if (_devices == null || !ReferenceEquals(repo, _queryFor))
            {
                _devices = repo.Query().With<DeviceInfo>().WithOwnedWhen<BehaviorState>(_gate).Build();
                _queryFor = repo;
                // ⭐ S1d-3 — the device input's event is the device tick's to read: registered here (as PossessionSystem registers the body's), so a
                //   station's input reaches a device on every host — ⛔ before, only the rails registered it and no production frame was ever ingested
                if (!repo.Bus.IsRegistered<DeviceInputEvent>()) repo.Bus.Register<DeviceInputEvent>();
                if (!repo.IsComponentTypeRegistered<DeviceInput>()) repo.RegisterComponent<DeviceInput>();
                // ⭐ SD-S5b (D-119) — and the device MESSAGE: the receiver's ingest lives here, so the event is registered here (a send from the device phase rides
                //   the batch's command buffer, which needs the stream)
                if (!repo.Bus.IsRegistered<DeviceMessageEvent>()) repo.Bus.Register<DeviceMessageEvent>();
                if (!repo.IsComponentTypeRegistered<DeviceInbox>()) repo.RegisterComponent<DeviceInbox>();
            }
            foreach (var e in _devices)
            {
                DeviceOperators.Sync(repo, e);   // ⭐ S1b-1 — who operates it, every frame (R7-1); writes only on a change
                ref readonly var b = ref repo.GetComponentRO<BehaviorState>(e);
                if (b.ActiveBehaviorHash != BehaviorIds.None) { RestartIfReconfigured(repo, e, b.ActiveBehaviorHash); continue; }
                ref readonly var info = ref repo.GetComponentRO<DeviceInfo>(e);
                if (info.Behavior.IsEmpty) continue;
                var record = ParamsOf(repo, e);
                // ⭐ a refused start is retried only when its run or its params record changes (CE-6672: a fixed value starts it)
                if (_refusedAtInstance.TryGetValue(e.Index, out var at) && at.Instance == b.InstanceId && Equals(at.Params, record)) continue;
                string name = info.Behavior.ToString();   // a start is rare (a new device, a finish): the string is fine here
                // ⭐ CE-4735 (training §16 E-42) — started WITH its params (validated when it was made), else empty
                string json = record?.Json ?? "{}";
                if (!Accepted(e, name, json)) { _refusedAtInstance[e.Index] = (b.InstanceId, record); continue; }
                if (_ingress.AssignNow(repo, e, name, json, BehaviorOrigin.Self)) { Starts++; _startedWith[e.Index] = record; _refusedAtInstance.Remove(e.Index); }
                else _refusedAtInstance[e.Index] = (b.InstanceId, record);
            }
            // ⭐ S1b-2 / ⭐⭐ SD-S5v (D-138) — the DEVICE INGEST: this frame's SPARSE input events aimed at a device this node runs, sent by the station its
            //   row names (the existing HeldBy gate, PossessionMode.Operated), merged IN ARRIVAL ORDER into the device's own DeviceInput (DeviceInputMerge:
            //   presses add up, fields last-writer-wins under the source priority). Every frame, so a press in pause reaches the device, each event read once.
            if (repo.Bus.IsRegistered<DeviceInputEvent>() && repo.IsComponentTypeRegistered<DeviceInput>() && repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Possession.PossessedBy>())
                foreach (ref readonly var f in repo.ReadEvents<DeviceInputEvent>())
                {
                    if (!DeviceMarker.IsDevice(repo, f.Device) || !Fdp.Toolkit.Behavior.Possession.PossessionSystem.OwnsBrain(repo, f.Device)) continue;
                    if (!Fdp.Toolkit.Behavior.Possession.PossessionSystem.HeldBy(repo, f.Device, f.Station)) continue;
                    if (repo.GetComponentRO<Fdp.Toolkit.Behavior.Possession.PossessedBy>(f.Device).Mode != Fdp.Toolkit.Behavior.Possession.PossessionMode.Operated) continue;
                    bool has = repo.HasComponent<DeviceInput>(f.Device);
                    if (!has) Merge.Forget(f.Device);   // a clean input (a new operator, R7-11): every source starts afresh
                    var input = has ? repo.GetComponentRO<DeviceInput>(f.Device) : default;
                    if (!Merge.Apply(in f, ref input)) continue;
                    if (has) repo.SetComponent(f.Device, input); else repo.AddComponent(f.Device, input);
                }
            // ⭐ CE-4737 (training TST-16) — a replica-served device records WHO feeds it and whether its replica is heard (no signal), on a change only
            if (repo.IsComponentTypeRegistered<ReplicaOf>() && repo.IsComponentTypeRegistered<DeviceInputBinding>())
            {
                double now = Merge.Clock();
                foreach (var e in _devices)
                {
                    if (!repo.HasComponent<ReplicaOf>(e)) continue;
                    var want = new DeviceInputBinding { ReplicaId = repo.GetComponentRO<ReplicaOf>(e).ReplicaId };
                    if (Merge.Heard(e, now, DeviceInputMerge.SignalSeconds * clock.Rate, out var best, out bool physical)) { want.Heard = 1; want.Source = best; want.Signal = physical ? (byte)1 : (byte)0; }
                    if (!repo.HasComponent<DeviceInputBinding>(e)) { repo.AddComponent(e, want); continue; }
                    ref readonly var had = ref repo.GetComponentRO<DeviceInputBinding>(e);
                    if (had.Heard != want.Heard || had.Signal != want.Signal || had.Source != want.Source || !had.ReplicaId.Equals(want.ReplicaId)) repo.SetComponent(e, want);
                }
            }
            // ⭐⭐ SD-S5b (D-119) — the MESSAGE ingest, beside the input merge: last frame's DeviceMessageEvents filed into each target's inbox (newest two), which its
            //   own behaviour reads this frame — one tick late, applied by the receiver only. No operator gate: the address is the authorisation (D-53).
            DeviceMessages.Ingest(repo);
            BrainPhase.PrepareDeviceFrame(repo);   // ⭐ CE-8331 — the indexes device logic reads, serially, before its (parallel) phase
            return true;
        }

        private static DeviceParams? ParamsOf(EntityRepository repo, Entity e)
            => repo.TryGetTable(typeof(DeviceParams), out _) && repo.HasManagedComponent<DeviceParams>(e) ? ((ISimulationView)repo).GetManagedComponentRO<DeviceParams>(e) : null;

        // ⭐ CE-4735 (TST-14) — STRICT, whoever set them (a scenario-PLACED device's own params, DeviceParamsTranslator; a trainee's were already checked by
        //   the deploy server): an unknown key or a bad value ⇒ the device does not start with them and the log says why (CE-2377's rule for a brain), never a silent default
        private bool Accepted(Entity e, string name, string json)
        {
            if (json.Length <= 2 || BehaviorParamsValidation.Validate(_paramsRegistry, name, json) is not { Count: > 0 } problems) return true;
            Fdp.Core.Logging.FdpLog<DeviceTickSystem>.Error("[DeviceTick] device #{0} '{1}' not (re)started: its params are refused — {2}", e.Index, name, string.Join("; ", problems));
            Refused++;
            return false;
        }

        // ⭐⭐ CE-6672 (§3.10c P-4) — a RUNNING device whose DeviceParams record was replaced is restarted with the new json through the same ingress path as its
        //   start (never a write of BehaviorState by hand). Every writer of the record gets the restart by construction. A refused value leaves the old run going.
        private void RestartIfReconfigured(EntityRepository repo, Entity e, int runningHash)
        {
            var record = ParamsOf(repo, e);
            if (!_startedWith.TryGetValue(e.Index, out var had)) { _startedWith[e.Index] = record; return; }   // started by no tick of ours: adopted as it is
            if (Equals(had, record)) return;   // ⭐ CE-6671 — by VALUE: a restore (a review return) gives a NEW record object holding the same params, which is no change
            _startedWith[e.Index] = record;   // judged once, whatever the outcome
            var behavior = repo.GetComponentRO<DeviceInfo>(e).Behavior;
            if (behavior.IsEmpty) return;
            string name = behavior.ToString();
            if (!_paramsRegistry.TryGetId(name, out int id) || id != runningHash) return;   // something else runs on it: its own params are not ours to restart
            string json = record?.Json ?? "{}";
            if (Accepted(e, name, json) && _ingress.AssignNow(repo, e, name, json, BehaviorOrigin.Self)) Restarts++;
        }

        protected override void RequestRestart(EntityRepository repo, Entity entity, string behaviorName, string json)
        {
            if (_ingress.AssignNow(repo, entity, behaviorName, json, BehaviorOrigin.Self)) Starts++;
        }
    }
}
