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

        /// <summary>⭐ <c>CE-3906</c> — as <see cref="Collect"/>, with each spot's HEIGHT: (centre X, Y, Z, radius) — a house's rooms stack, and a reader that must tell
        /// the floor above from the room below (the <c>fire</c> check cue) reads this. ⛔ No allocation once <paramref name="into"/> has grown.</summary>
        /// <para>⭐ <c>CE-13495</c> — and, when <paramref name="intensities"/> is given, each spot's <see cref="FireSpot.Intensity"/> at the same index (the <c>fire</c> cue's <c>strength</c>).</para>
        public static int CollectSpots(ISimulationView view, double now, List<Vector4> into, List<float>? intensities = null)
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
                    into.Add(new Vector4(c, spot.Radius));
                    intensities?.Add(spot.Intensity);
                    n++;
                }
            }
            return n;
        }

        // ⭐ the holder query, cached per thread per repository — the EQS solver runs this on several workers at once (World.PerThreadQuery)
        private struct HoldersTag { }
        private static EntityQuery HoldersOn(ISimulationView view)
            => Fdp.Toolkit.World.PerThreadQuery<HoldersTag>.On(view, static v => v.Query().With<FireState>().With<SimTransform>().Build());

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

        /// <summary>The sim time of <paramref name="view"/> — <see cref="Fdp.Toolkit.Time.SimClock.NowOf"/> (the one rule; a snapshot's clock is its GlobalTime).</summary>
        public static double NowOf(ISimulationView view) => Fdp.Toolkit.Time.SimClock.NowOf(view);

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
