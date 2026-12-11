using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Signatures;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-4870</c> (flame weapons §7c; 📄 docs/designs/weapons/DESIGN_Flame_Weapons.md, the "a soldier never picks a place in a fire" row) —
    /// WHERE IT BURNS, as ground circles: every burning <see cref="FireSpot"/> of every <see cref="FireState"/> holder (a wreck, a building's
    /// damage record, a terrain cell's record), its centre in the world and its radius. ⭐ ONE rule for both readers: <c>BurnSystem</c> burns a
    /// body inside a circle; the EQS filter pipeline (<c>EqsFilters.Run</c>) keeps every positional query — cover, retreat, flank — out of
    /// one (plus <see cref="KeepOutM"/>). 📌 Found live: the Hut Flamer's cover reaction (<c>FightFromCover</c>) chose the west wall of the timber
    /// house he had just set alight, stood at the fire's edge and burned to death (<c>fl-timber-house</c>).
    /// </summary>
    public static class FireZones
    {
        /// <summary>How far outside a fire's reach a chosen place must stay (m): a fire spreads, and a man is not a point.</summary>
        public const float KeepOutM = 2f;

        /// <summary>The world centre of <paramref name="spot"/> on a holder at <paramref name="xf"/> (spots are in the holder's frame).</summary>
        public static Vector3 Centre(in SimTransform xf, in FireSpot spot)
            => xf.Position + Vector3.Transform(new Vector3(spot.X, spot.Y, spot.Z), xf.Rotation);

        /// <summary>
        /// Every spot burning at <paramref name="now"/> on <paramref name="view"/>, appended to <paramref name="into"/> as (centre X, centre Y,
        /// radius). Returns the count appended. ⛔ No allocation once <paramref name="into"/> has grown (the caller keeps it).
        /// </summary>
        public static int Collect(ISimulationView view, double now, List<Vector3> into)
        {
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<FireState>()) return 0;
            int n = 0;
            foreach (var holder in HoldersOn(view))
            {
                ref readonly var fire = ref view.GetComponentRO<FireState>(holder);
                if (!fire.IsBurning(now)) continue;
                ref readonly var xf = ref view.GetComponentRO<SimTransform>(holder);
                for (int i = 0; i < fire.Count; i++)
                {
                    var spot = fire.Get(i);
                    if (!spot.IsBurning(now)) continue;
                    var c = Centre(in xf, in spot);
                    into.Add(new Vector3(c.X, c.Y, spot.Radius));
                    n++;
                }
            }
            return n;
        }

        // ⭐ the holder query, cached per THREAD per repository: the EQS solver runs this on several workers at once, and a Query() that finds the
        //   repository's one pooled builder busy allocates a fresh one (~300 B) — 📌 measured by EqsModuleTests.P1 (304 / 608 B on a warm run).
        //   A few slots, because a module's snapshots come from a pool. EntityQuery is immutable and the repository hands the same one out per filter.
        private const int QuerySlots = 4;
        [ThreadStatic] private static EntityRepository?[]? _queryRepo;
        [ThreadStatic] private static EntityQuery?[]? _query;
        [ThreadStatic] private static int _queryNext;

        private static EntityQuery HoldersOn(ISimulationView view)
        {
            if (view is not EntityRepository repo) return view.Query().With<FireState>().With<SimTransform>().Build();
            var repos = _queryRepo ??= new EntityRepository?[QuerySlots];
            var queries = _query ??= new EntityQuery?[QuerySlots];
            for (int i = 0; i < QuerySlots; i++)
                if (ReferenceEquals(repos[i], repo)) return queries[i]!;
            var q = repo.Query().With<FireState>().With<SimTransform>().Build();
            int slot = _queryNext; _queryNext = (slot + 1) % QuerySlots;
            repos[slot] = repo; queries[slot] = q;
            return q;
        }

        /// <summary>True when (<paramref name="x"/>, <paramref name="y"/>) is within a circle of <paramref name="zones"/> widened by
        /// <paramref name="margin"/>.</summary>
        public static bool Inside(List<Vector3> zones, float x, float y, float margin)
        {
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i];
                float dx = x - z.X, dy = y - z.Y, r = z.Z + margin;
                if (dx * dx + dy * dy <= r * r) return true;
            }
            return false;
        }

        [ThreadStatic] private static List<Vector3>? _scratch;

        /// <summary>
        /// The sim time of <paramref name="view"/>: its <see cref="GlobalTime"/> (the clock a module's SNAPSHOT is given, CE-3267 <c>CopyClockFrom</c>),
        /// else <see cref="ISimulationView.Time"/>. ⛔ Not <c>view.Time</c> alone: a snapshot's <c>SyncFrom</c> never copies it — 📌 measured, the EQS solver
        /// read 0, every fire was "not lit yet" and the keep-out never fired.
        /// </summary>
        public static double NowOf(ISimulationView view)
            => view is EntityRepository r && r.HasSingletonUnmanaged<GlobalTime>() ? r.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : view.Time;

        /// <summary>
        /// Rejects (<c>EntityId = -1</c>) every POSITIONAL candidate (<c>EntityId == 0</c>) inside a fire on <paramref name="view"/> (plus
        /// <see cref="KeepOutM"/>). Entity candidates are untouched — a burning enemy is still a target. Per-thread scratch: the solver and the
        /// map's gizmo run it on their own threads.
        /// </summary>
        public static void RejectPositionsInFire(ISimulationView view, Span<Spatial.Eqs.EqsResult> candidates)
        {
            bool anyPositional = false;
            for (int i = 0; i < candidates.Length; i++) if (candidates[i].EntityId == 0L) { anyPositional = true; break; }
            if (!anyPositional) return;
            var zones = _scratch ??= new List<Vector3>();
            zones.Clear();
            if (Collect(view, NowOf(view), zones) == 0) return;
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == 0L && Inside(zones, c.PositionX, c.PositionY, KeepOutM)) c.EntityId = -1L;
            }
        }
    }
}
