using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Replication.Components;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-6603</c> ② (📄 docs/designs/minefields/DESIGN_Minefields.md §11 MS-B3) — the BREACHES at work: every vehicle running <c>ClearLane</c>, its
    /// position and its side, gathered ONCE per frame in the brains' serial pre-pass (<see cref="AiBrainReads"/>, beside the rules' tree) and only READ in
    /// the parallel phase — a lock-free read of data prepared before the phase (CLAUDE.md, the parallel rule). A convoy's lead holds short of one on its way
    /// (<see cref="PlatformConvoyBehavior"/>). Fixed buffers, grown never shrunk: 0 B in a steady frame.
    /// </summary>
    public sealed class BreachWorks
    {
        private static readonly ConditionalWeakTable<EntityRepository, BreachWorks> s_works = new();
        private static readonly int ClearLaneHash = BehaviorHash.FromName(BehaviorNames.ClearLane);

        private EntityQuery? _units;
        private Vector2[] _at = new Vector2[4];
        private ForceId[] _side = new ForceId[4];

        /// <summary>How many breach vehicles are at work this frame.</summary>
        public int Count { get; private set; }

        /// <summary>The serial pre-pass: gathers the vehicles running <c>ClearLane</c>.</summary>
        public static void PrepareFrame(EntityRepository world)
        {
            var w = s_works.GetValue(world, static _ => new BreachWorks());
            w.Count = 0;
            if (!world.IsComponentTypeRegistered<BehaviorState>() || !world.IsComponentTypeRegistered<SimTransform>()) return;
            w._units ??= world.Query().With<BehaviorState>().With<SimTransform>().Build();
            foreach (var e in w._units)
            {
                if (world.GetComponentRO<BehaviorState>(e).ActiveBehaviorHash != ClearLaneHash) continue;
                if (w.Count == w._at.Length) { Array.Resize(ref w._at, w.Count * 2); Array.Resize(ref w._side, w.Count * 2); }
                var p = world.GetComponentRO<SimTransform>(e).Position;
                w._at[w.Count] = new Vector2(p.X, p.Y);
                w._side[w.Count] = world.HasComponent<EntityInfo>(e) ? world.GetComponentRO<EntityInfo>(e).ForceId : ForceId.Neutral;
                w.Count++;
            }
        }

        /// <summary>This frame's breaches in <paramref name="world"/> (none before the first pre-pass).</summary>
        public static BreachWorks? Of(EntityRepository world) => s_works.TryGetValue(world, out var w) ? w : null;

        /// <summary>⭐ <c>CE-6603</c> ② — a breach of <paramref name="side"/> lies on the way from <paramref name="from"/> to <paramref name="to"/>: ahead (along the
        /// line, at most <paramref name="aheadMetres"/>) and within <paramref name="corridorMetres"/> of it.</summary>
        public bool OnTheWay(ForceId side, Vector2 from, Vector2 to, float aheadMetres, float corridorMetres)
        {
            var d = to - from;
            float len = d.Length();
            if (len < 1e-3f) return false;
            var u = d / len;
            for (int i = 0; i < Count; i++)
            {
                if (_side[i] != side) continue;
                var r = _at[i] - from;
                float along = Vector2.Dot(r, u);
                if (along <= 0f || along > MathF.Min(aheadMetres, len + aheadMetres)) continue;
                if (MathF.Abs(r.X * u.Y - r.Y * u.X) <= corridorMetres) return true;
            }
            return false;
        }
    }
}
