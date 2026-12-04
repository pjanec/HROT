using System;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication;

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ CH-2 (CE-4803; docs/designs/training/DESIGN_Marksmanship_Training.md §19 CH2-2) — runs a COURSE: serial, in the BRAIN's Simulation (⭐ CE-3533, §26 D-1: <c>CgfLogicPack</c> — training logic never runs on the muscle), so BEFORE <see cref="TargetMechanismSystem"/>'s PostSimulation (in one world a row it starts rises in the same tick; on a split the plan reaches the muscle by <c>dtTargetSchedule</c>, which restarts its mechanism). For each controller (a <see cref="CourseProgress"/> beside its
    /// <see cref="CourseDefinition"/>): the first tick builds the ORDER (the rows' own order; with <see cref="CourseDefinition.Shuffle"/> the rows of each <see cref="CourseRow.Group"/> &gt; 0 are permuted among the slots the group occupies, by a deterministic xorshift PRNG seeded from the recorded
    /// <see cref="CourseDefinition.Seed"/> and the group — no shared <see cref="Random"/>); then, when the next row's <c>Start</c> after the previous target went down has passed, it writes ONE exposure into that row's target's <see cref="TargetMechanism"/> (<c>Origin</c> = now — B-4's as-built rule: the
    /// exposure rises at <c>Rise[0] = 0</c> after it, holds for the row's <c>Up</c>, falls on a strike when <c>FallsWhenHit</c>); it advances when that target is down again (hit or time up, read from the mechanism) and sets <see cref="CourseProgress.Done"/> after the last row. A target that is gone or has no mechanism is
    /// SKIPPED. Never starts a row while the replay owns the world. ⭐ 0 B in the steady state (a cached query, no list, no closure).
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class CourseSystem : IEcsModuleSystem
    {
        private readonly bool _gateOnAuthority;

        /// <param name="gateOnAuthority">The brain pack's one execution gate: when set, only the node owning a controller's <see cref="CourseProgress"/> runs it.</param>
        public CourseSystem(bool gateOnAuthority = false) => _gateOnAuthority = gateOnAuthority;

        private EntityRepository? _queryRepo;
        private EntityQuery _query = null!;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<CourseProgress>() || !repo.IsComponentTypeRegistered<TargetMechanism>()) return;
            if (!ReferenceEquals(_queryRepo, repo)) { _query = repo.Query().With<CourseProgress>().Build(); _queryRepo = repo; }
            double now = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;
            foreach (var e in _query)
            {
                ref readonly var p = ref repo.GetComponentRO<CourseProgress>(e);
                if (p.Done != 0) continue;
                if (_gateOnAuthority && !repo.HasAuthority<CourseProgress>(e)) continue;
                if (!repo.HasManagedComponent<CourseDefinition>(e) || ((ISimulationView)repo).GetManagedComponentRO<CourseDefinition>(e) is not { } def) continue;
                ref var w = ref repo.GetComponentRW<CourseProgress>(e);
                if (w.Built == 0) { Build(ref w, def, now); Fdp.Core.Logging.FdpLog<CourseSystem>.Info($"[Course] built: {w.Rows} row(s), first start at {w.NextRise:0.0} s"); continue; }
                Advance(repo, ref w, def, now);
            }
        }

        /// <summary>The order of the slots, the state cleared; the first row may start after its own <c>Start</c>.</summary>
        internal static void Build(ref CourseProgress p, CourseDefinition def, double now)
        {
            int n = Math.Min(def.Rows.Count, CourseProgress.MaxRows);
            p.Rows = n; p.ActiveSlot = -1; p.NextSlot = 0; p.Origin = now; p.Built = 1; p.Done = 0;
            for (int i = 0; i < CourseProgress.MaxRows; i++) { p.Order[i] = (byte)(i < n ? i : 0); p.State[i] = CourseProgress.Pending; }
            if (def.Shuffle)
                for (int g = 1; g <= 255; g++)   // each group's rows are permuted among ITS slots (Fisher-Yates over the slots the group holds)
                {
                    int count = 0;
                    for (int i = 0; i < n; i++) if (def.Rows[i].Group == g) count++;
                    if (count < 2) continue;
                    uint rng = Seed(def.Seed, g);
                    for (int k = count - 1; k > 0; k--)
                    {
                        int j = (int)(Next(ref rng) % (uint)(k + 1));
                        int a = NthSlotOf(def, n, g, k), b = NthSlotOf(def, n, g, j);
                        (p.Order[a], p.Order[b]) = (p.Order[b], p.Order[a]);
                    }
                }
            p.NextRise = n > 0 ? now + Math.Max(0f, def.Rows[p.Order[0]].Start) : now;
            if (n == 0) p.Done = 1;
        }

        /// <summary>The slot index of the <paramref name="k"/>-th (0-based) row of group <paramref name="g"/> in the unshuffled order.</summary>
        private static int NthSlotOf(CourseDefinition def, int n, int g, int k)
        {
            for (int i = 0; i < n; i++) if (def.Rows[i].Group == g && k-- == 0) return i;
            return 0;
        }

        /// <summary>A deterministic non-zero seed per (course seed, group): xorshift32 never sits at 0.</summary>
        internal static uint Seed(uint seed, int group)
        {
            uint s = seed ^ (uint)(group * unchecked((int)0x9E3779B9));
            s ^= s >> 16; s *= 0x7FEB352D; s ^= s >> 15; s *= 0x846CA68B; s ^= s >> 16;   // a mix, so seeds 1, 2, 3 do not start alike
            return s == 0 ? 0x6D2B79F5u : s;
        }

        internal static uint Next(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }

        private static void Advance(EntityRepository repo, ref CourseProgress p, CourseDefinition def, double now)
        {
            if (p.ActiveSlot >= 0)
            {
                var row = def.Rows[p.Order[p.ActiveSlot]];
                var target = row.Target.Ref.Resolve(repo);
                byte state = CourseProgress.Exposed;
                if (target.IsNull || !repo.IsAlive(target) || !repo.HasComponent<TargetMechanism>(target)) state = CourseProgress.Skipped;
                else
                {
                    ref readonly var m = ref repo.GetComponentRO<TargetMechanism>(target);
                    if (m.Up == 0 && m.Exposure >= 1 && m.DownReason != TargetMechanism.NoReason)
                        state = m.DownReason == TargetMechanism.DownByHit ? CourseProgress.DownByHit : CourseProgress.DownByTimeout;
                }
                if (state == CourseProgress.Exposed) return;   // still up (or about to rise): the row runs
                p.State[p.ActiveSlot] = state;
                p.ActiveSlot = -1;
                if (p.NextSlot >= p.Rows) { p.Done = 1; return; }
                p.NextRise = now + Math.Max(0f, def.Rows[p.Order[p.NextSlot]].Start);
            }
            if (p.NextSlot >= p.Rows) { p.Done = 1; return; }
            if (now + 1e-9 < p.NextRise) return;
            int slot = p.NextSlot;
            var next = def.Rows[p.Order[slot]];
            var t = next.Target.Ref.Resolve(repo);
            if (t.IsNull || !repo.IsAlive(t) || !repo.HasComponent<TargetMechanism>(t))
            {
                Fdp.Core.Logging.FdpLog<CourseSystem>.Warn($"[Course] row {p.Order[slot]} is skipped: its target {next.Target} resolves to no live target with a mechanism");   // a user-visible misauthoring, once per row
                p.State[slot] = CourseProgress.Skipped; p.NextSlot++;
                if (p.NextSlot >= p.Rows) p.Done = 1; else p.NextRise = now + Math.Max(0f, def.Rows[p.Order[p.NextSlot]].Start);
                return;
            }
            // ONE exposure from now (B-4's as-built rule): rises at once (Rise 0), holds Up, falls on a strike when asked
            ref var m2 = ref repo.GetComponentRW<TargetMechanism>(t);
            m2.Kind = TargetMechanism.PopUp; m2.Count = 1; m2.Exposure = 0; m2.Up = 0; m2.DownReason = TargetMechanism.NoReason; m2.DownAt = 0d;
            m2.FallsWhenHit = (byte)(next.FallsWhenHit ? 1 : 0); m2.Armed = 1; m2.Origin = now;
            m2.Rise[0] = 0f; m2.Hold[0] = next.Up;
            p.State[slot] = CourseProgress.Exposed; p.ActiveSlot = slot; p.NextSlot++;
        }
    }
}
