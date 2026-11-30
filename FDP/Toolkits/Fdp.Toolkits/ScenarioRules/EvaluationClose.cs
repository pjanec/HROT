using System.Collections.Generic;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Scenario;

namespace Fdp.Toolkit.ScenarioRules
{
    /// <summary>
    /// ⭐ CE-4742 (📄 docs/designs/training/DESIGN_Training_Data_And_Rules.md §28 PC-1, TDR-4) — an evaluation macro INSTANCE's own close: the instance closes (one trainee's
    /// standards, one course) while the exercise keeps running. On the instance entity; absent = Running. Every objective inside the instance asks
    /// <see cref="ExerciseResult.PhaseOf(ISimulationView, Entity)"/> and so takes its kind's close rule when this says Closing (or Ended). Unmanaged, recorded, <c>NoScenario</c>, brain-local
    /// (no wire descriptor: only the owner's objectives read it — the instance's objectives are replicated by their own statuses).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.EvaluationClose)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct EvaluationClose
    {
        /// <summary>Closing (every objective of the instance is being judged) or Ended; Running is never stored.</summary>
        public ExercisePhase Phase;
        /// <summary>Sim time (s) the close was asked.</summary>
        public SimInstant AtSimTime;
        /// <summary>Why (the requester's words).</summary>
        public FixedString64 Reason;
    }

    /// <summary>⭐ CE-4742 PC-4 — the SERIAL writes of an instance's close (the follow-up path CE-3448's <c>RuleAfterPhase</c> runs them in).</summary>
    public static class InstanceClose
    {
        /// <summary>
        /// <see cref="EvaluationClose"/> = Closing on <paramref name="instance"/> AND every instance nested in it (an instance whose <see cref="MacroOrigin"/> chain leads to it),
        /// so a later lookup is ONE hop. Never downgrades (an Ended stays Ended). <paramref name="affected"/> (optional) collects the network ids of every instance closed.
        /// </summary>
        public static void Close(EntityRepository world, Entity instance, SimInstant at, string reason, List<int>? affected = null)
        {
            if (instance.IsNull || !world.IsAlive(instance) || !world.IsComponentTypeRegistered<EvaluationClose>()) return;
            int root = EntityRef.Of(world, instance).NetworkId;
            if (root == 0) return;
            var ids = new HashSet<int> { root };
            var instances = new List<(Entity E, int Id, int Parent)>();
            if (world.IsComponentTypeRegistered<MacroOrigin>())
                foreach (var e in world.Query().With<MacroOrigin>().WithLifecycle(EntityLifecycle.All).Build())
                    if (world.HasManagedComponent<MacroInstance>(e))
                        instances.Add((e, EntityRef.Of(world, e).NetworkId, world.GetComponentRO<MacroOrigin>(e).Instance.NetworkId));
            for (bool grew = true; grew;)
            {
                grew = false;
                foreach (var (_, id, parent) in instances)
                    if (id != 0 && ids.Contains(parent) && ids.Add(id)) grew = true;
            }
            var r = new FixedString64(reason);
            Mark(world, instance, at, r);
            affected?.Add(root);
            foreach (var (e, id, _) in instances)
                if (id != root && ids.Contains(id)) { Mark(world, e, at, r); affected?.Add(id); }
            ClosePhaseIndex.Invalidate(world);
        }

        private static void Mark(EntityRepository world, Entity e, SimInstant at, FixedString64 reason)
        {
            if (!world.IsAlive(e)) return;
            if (!world.HasComponent<EvaluationClose>(e)) { world.AddComponent(e, new EvaluationClose { Phase = ExercisePhase.Closing, AtSimTime = at, Reason = reason }); return; }   // added WITH its final value
            ref var c = ref world.GetComponentRW<EvaluationClose>(e);
            if (c.Phase != ExercisePhase.Running) return;
            c.Phase = ExercisePhase.Closing; c.AtSimTime = at; c.Reason = reason;
        }

        /// <summary>
        /// PC-4 — an instance that is Closing and whose every objective has closed (its root settles last: a composite closes only after its children) becomes Ended.
        /// Run in the serial pre-pass, only while a close is open (<paramref name="closing"/> non-empty).
        /// </summary>
        internal static void Settle(EntityRepository world, List<Entity> closing, ref EntityQuery? objectives)
        {
            if (!world.IsComponentTypeRegistered<ObjectiveStatus>() || !world.IsComponentTypeRegistered<MacroOrigin>()) return;
            objectives ??= world.Query().With<ObjectiveStatus>().With<MacroOrigin>().Build();   // cached: a close that waits on open objectives costs 0 B per tick
            for (int i = 0; i < closing.Count; i++)
            {
                var inst = closing[i];
                if (!world.IsAlive(inst)) continue;
                int id = EntityRef.Of(world, inst).NetworkId;
                int total = 0, open = 0;
                foreach (var e in objectives)
                {
                    if (world.GetComponentRO<MacroOrigin>(e).Instance.NetworkId != id) continue;
                    ref readonly var s = ref world.GetComponentRO<ObjectiveStatus>(e);
                    if (s.Role == ObjectiveRole.Trigger) continue;
                    total++;
                    if (s.Closed == 0) open++;
                }
                if (total > 0 && open == 0) world.GetComponentRW<EvaluationClose>(inst).Phase = ExercisePhase.Ended;
            }
        }
    }

    /// <summary>
    /// ⭐ CE-4742 PC-3 — the table <see cref="ExerciseResult.PhaseOf(ISimulationView, Entity)"/> reads: the exercise's phase (read ONCE) and the phase of every instance that carries an
    /// <see cref="EvaluationClose"/>, keyed by the instance's network id. Built in the brains' SERIAL pre-pass each tick (<see cref="PrepareFrame"/>, from <c>BrainPhase</c>) into reused
    /// buffers — a lookup allocates nothing and reads no other entity's component, so the per-instance close keeps the parallel rule. Inside a per-entity phase it is FROZEN as the
    /// pre-pass left it (as <c>RuleTree</c>); outside one a write that changes a phase (<see cref="Invalidate"/>) is seen by the next reader, as the old per-call query was.
    /// </summary>
    public sealed class ClosePhaseIndex
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<EntityRepository, ClosePhaseIndex> s_of = new();

        private readonly Dictionary<int, ExercisePhase> _byInstance = new();
        private readonly List<Entity> _closing = new();
        private EntityQuery? _exerciseQuery, _closeQuery, _objectiveQuery;
        private ExercisePhase _exercise;
        private bool _dirty = true;

        /// <summary>The number of rebuilds — a rail reads it.</summary>
        public int Builds { get; private set; }

        /// <summary>The serial pre-pass (BrainPhase): settles an instance whose objectives all closed, then rebuilds the table.</summary>
        public static void PrepareFrame(EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<ExerciseResult>() && !world.IsComponentTypeRegistered<EvaluationClose>()) return;   // a world with no rules has nothing to keep
            var idx = s_of.GetValue(world, static _ => new ClosePhaseIndex());
            if (idx._closing.Count > 0) InstanceClose.Settle(world, idx._closing, ref idx._objectiveQuery);
            idx.Rebuild(world);
        }

        /// <summary>A phase was written (the exercise's, an instance's): the next reader outside a phase rebuilds.</summary>
        public static void Invalidate(EntityRepository world)
        {
            if (s_of.TryGetValue(world, out var idx)) idx._dirty = true;
        }

        /// <summary>The phase an objective <paramref name="self"/> must judge by: the LATER of the exercise's and its instance's.</summary>
        public static ExercisePhase PhaseOf(EntityRepository world, Entity self)
        {
            var idx = s_of.GetValue(world, static _ => new ClosePhaseIndex());
            if (idx._dirty && !ParallelReadCheck.Defers(world)) idx.Rebuild(world);
            var phase = idx._exercise;
            if (idx._byInstance.Count > 0 && !self.IsNull && world.IsComponentTypeRegistered<MacroOrigin>() && world.HasComponent<MacroOrigin>(self))
            {
                int inst = world.GetComponentRO<MacroOrigin>(self).Instance.NetworkId;   // self's OWN component
                if (inst != 0 && idx._byInstance.TryGetValue(inst, out var p) && p > phase) phase = p;
            }
            return phase;
        }

        private void Rebuild(EntityRepository world)
        {
            _dirty = false;
            Builds++;
            _exercise = ExercisePhase.Running;
            _byInstance.Clear();
            _closing.Clear();
            if (world.IsComponentTypeRegistered<ExerciseResult>())
            {
                _exerciseQuery ??= world.Query().With<ExerciseResult>().WithLifecycle(EntityLifecycle.All).Build();
                foreach (var e in _exerciseQuery) { _exercise = world.GetComponentRO<ExerciseResult>(e).Phase; break; }
            }
            if (world.IsComponentTypeRegistered<EvaluationClose>())
            {
                _closeQuery ??= world.Query().With<EvaluationClose>().WithLifecycle(EntityLifecycle.All).Build();
                foreach (var e in _closeQuery)
                {
                    var phase = world.GetComponentRO<EvaluationClose>(e).Phase;
                    if (phase == ExercisePhase.Running) continue;
                    int id = EntityRef.Of(world, e).NetworkId;
                    if (id == 0) continue;
                    _byInstance[id] = phase;
                    if (phase == ExercisePhase.Closing) _closing.Add(e);
                }
            }
        }
    }
}
