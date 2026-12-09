using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐ N-11 (CE-4473; docs/DESIGN_Parallel_Simulation.md §18) — what brain code needs done SERIALLY before the brains' per-entity phase:
    /// <list type="bullet">
    /// <item>⭐ <b>type registration</b> — the types brain code registers lazily ("a world that never faults pays nothing"): a registration creates a
    /// type table every batch thread reads without a lock, so it is a structural change and never happens inside the phase (with the checks on the
    /// repository throws if one does). Run once per world, and again when a contribution changed;</item>
    /// <item>⭐ <b>frame preparation</b> — a per-world index or table brain code builds lazily "on first use this frame" (the rule tree, the
    /// decision cadence's wake table): built here, read-only inside the phase.</item>
    /// </list>
    /// Each owner contributes under ONE key (a hot-reloaded assembly re-contributes under the same key and replaces its entry). The lazy paths in
    /// the owners stay for the serial walk — after the preparation they are no-ops.
    /// </summary>
    public static class BrainPhase
    {
        private readonly struct Entry
        {
            public readonly Action<EntityRepository>? Types;
            public readonly Action<EntityRepository>? Frame;
            public readonly Action? Reads;
            public Entry(Action<EntityRepository>? types, Action<EntityRepository>? frame, Action? reads) { Types = types; Frame = frame; Reads = reads; }
        }

        private static readonly object s_lock = new();
        private static readonly Dictionary<string, Entry> s_byKey = new();
        private static Entry[] s_all = Array.Empty<Entry>();
        private static int s_version;
        private static readonly ConditionalWeakTable<EntityRepository, StrongBox<int>> s_typesDoneFor = new();

        static BrainPhase()
        {
            Contribute("Fdp.Toolkits", RegisterToolkitTypes, PrepareToolkitFrame, BrainReads.Declare);
        }

        private static int s_readsDone = -1;

        /// <summary>Adds (or replaces, by <paramref name="key"/>) an owner's preparation. Thread-safe; called at start-up / assembly load.</summary>
        /// <param name="declareReads">Declares the component types this owner's brain code reads on OTHER entities (process-wide,
        /// <see cref="ParallelReadCheck.DeclareUnmanaged{T}"/>): the last-tick view copies exactly the declared types.</param>
        public static void Contribute(string key, Action<EntityRepository>? registerTypes, Action<EntityRepository>? prepareFrame, Action? declareReads = null)
        {
            if (key is null) throw new ArgumentNullException(nameof(key));
            lock (s_lock)
            {
                s_byKey[key] = new Entry(registerTypes, prepareFrame, declareReads);
                var all = new Entry[s_byKey.Count];
                s_byKey.Values.CopyTo(all, 0);
                s_all = all;
                s_version++;
            }
        }

        /// <summary>The brains' serial pre-pass: the types (once per world and contribution set), then every frame preparation.</summary>
        public static void Prepare(EntityRepository repo)
        {
            var all = s_all;
            var done = s_typesDoneFor.GetValue(repo, static _ => new StrongBox<int>(-1));
            int version = DeclareReads(all);
            if (done.Value != version)
            {
                for (int i = 0; i < all.Length; i++) all[i].Types?.Invoke(repo);
                done.Value = version;
            }
            for (int i = 0; i < all.Length; i++) all[i].Frame?.Invoke(repo);
        }

        /// <summary>The cross reads every contribution declares (process-wide, once per contribution set); returns the set's version.</summary>
        private static int DeclareReads(Entry[] all)
        {
            int version = System.Threading.Volatile.Read(ref s_version);
            if (s_readsDone != version)
            {
                for (int i = 0; i < all.Length; i++) all[i].Reads?.Invoke();
                s_readsDone = version;
            }
            return version;
        }

        private static void RegisterToolkitTypes(EntityRepository repo)
        {
            Fdp.Toolkit.Behavior.Events.BehaviorFault.RegisterTypes(repo);
            Fdp.Toolkit.Behavior.Components.OperatorOrderOutcome.RegisterTypes(repo);
            Fdp.Toolkit.Behavior.Components.SubordinateOrders.RegisterTypes(repo);
            Fdp.Toolkit.Behavior.Components.DesignatedTarget.RegisterTypes(repo);
            Fdp.Toolkit.Perception.Survey.WorldSurveyChildSensor.Register(repo);
            if (!repo.TryGetTable(typeof(Fdp.Toolkit.Squad.SquadDrillTrace), out _)) repo.RegisterManagedComponent<Fdp.Toolkit.Squad.SquadDrillTrace>();   // SquadManeuverRunner
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Squad.SquadDrillState>()) repo.RegisterComponent<Fdp.Toolkit.Squad.SquadDrillState>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.ManualDrive>()) repo.RegisterComponent<Fdp.Toolkit.Navigation.ManualDrive>();              // OperatorControlBehavior
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Possession.OperatorUseStatus>()) repo.RegisterComponent<Fdp.Toolkit.Behavior.Possession.OperatorUseStatus>();   // OperatorControlBehavior
        }

        /// <summary>
        /// ⭐⭐ CE-8331 — the DEVICE tick's serial pre-pass: the per-frame indexes a device's logic READS in its per-entity phase, refreshed before
        /// it. ⛔ Not <see cref="Prepare"/> (devices R6-3: the brain pre-pass writes world-wide state, the stalemate clock). 📐 Measured: without
        /// it the RWS console's turret lookup (<c>TurretParts.Find</c> → <c>PartIndex</c>) folded a part added this frame (a course's vehicles)
        /// into the index INSIDE the parallel device phase — <c>HROT_READ_CHECK=1</c> threw (fc-console-exposure-record).
        /// </summary>
        public static void PrepareDeviceFrame(EntityRepository repo)
        {
            // ⭐ the declared cross reads too (process-wide, idempotent): a session that boots PAUSED ticks its devices before any brain tick has run,
            //   so the declarations must not depend on one having run first
            DeclareReads(s_all);
            Fdp.Toolkit.Replication.Utilities.PartIndex.PrepareFrame(repo);   // a device's host / its weapon's parts (the console's turret)
        }

        private static void PrepareToolkitFrame(EntityRepository repo)
        {
            Fdp.Toolkit.Utility.DecisionCadence.Of(repo).PrepareFrame(repo);
            Fdp.Toolkit.Replication.Utilities.PartIndex.PrepareFrame(repo);   // a unit's parts (its sensors) — read by every brain
            Fdp.Toolkit.Motion.DroneJamming.PrepareFrame(repo);               // ⭐ CE-7014 — the jammer bubbles a drone's brain reads
            Fdp.Toolkit.Behavior.Devices.ControlledBy.PrepareFrame(repo);     // ⭐ devices SD-S2c (D-147) — which device commands an entity (a drone's station)
            Fdp.Toolkit.Motion.AirArenaSystem.PrepareFrame(repo);             // ⭐ CE-10004 — the arenas a fighter's brain reads; the stalemate clock
            Fdp.Toolkit.ScenarioRules.ClosePhaseIndex.PrepareFrame(repo);     // ⭐ CE-4742 PC-3 — the exercise's phase and each evaluation instance's close, read by every objective
        }
    }
}
