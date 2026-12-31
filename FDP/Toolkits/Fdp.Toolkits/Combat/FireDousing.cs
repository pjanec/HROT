using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Signatures;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-3900</c> (📄 docs/designs/weapons/DESIGN_Flame_Weapons.md §9, aero's water-jet handoff W2) — "this much water landed here": published where a
    /// stream lands (<c>WaterJetSystem</c>) on the node that writes the fire records (SimHost's <c>DamageAssessmentModule</c>), read the same frame by
    /// <c>FireDouseSystem</c> — the MIRROR of <see cref="GroundFireEvent"/>: a fire is cooled only by the writer of its record (the owner-local rule), never by the
    /// jet. The place in WORLD metres. LOCAL (the records replicate, the event does not).
    /// </summary>
    [EventId(TerrainEventIds.FireDouse)]
    [StructLayout(LayoutKind.Sequential)]
    public struct FireDouseEvent
    {
        /// <summary>Where the water landed (world metres) and the radius it wets (m).</summary>
        public float X, Y, Z, Radius;
        /// <summary>How much water landed this tick (litres): the stream's flow × the tick.</summary>
        public float Litres;
        /// <summary>⭐ CE-3909 (§9.8) — the building whose footprint decides which side of its walls the water is on, as its index + 1 (0 none: the open, no wall between — the
        /// default, so an older publisher keeps the plain reach), and whether it landed INSIDE it (1) or against it, outside (0). A spot on the other side of that building's
        /// walls is never reached — water does not pass a wall it was stopped by.</summary>
        public int Footprint;
        /// <summary>1 when the water landed inside the <see cref="Footprint"/> building.</summary>
        public byte Inside;
    }
}

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-3900</c> (§9 W2) — THE dousing law: water COOLS a fire. A spot's <see cref="FireSpot.Intensity"/> falls by the water it takes per square metre over
    /// <see cref="DemandLitresPerM2"/> (litres per m² that kill a spot of intensity 1); below <see cref="OutBelow"/> it goes OUT — its life ends now (then the
    /// writers' usual "gone out" path: a ground spot leaves its scorch). ⭐ Its remaining <see cref="FireSpot.Seconds"/> are NOT shortened while it burns: water does
    /// not burn the fuel — a half-doused spot burns on, weaker (it hurts less, <c>BurnSystem</c> × intensity; it spreads slower, §9 W5).
    /// </summary>
    public static class FireDousing
    {
        /// <summary>Litres per m² that put out a spot burning at intensity 1 (📐 class-A fire-ground rule of thumb: 2–6 L/min per m² over ~1 min; the low end, as
        /// the stream is aimed at the fire's seat — a starter value).</summary>
        public const float DemandLitresPerM2 = 2f;

        /// <summary>A spot whose intensity falls below this is out.</summary>
        public const float OutBelow = 0.05f;

        /// <summary>
        /// ⭐⭐ <c>CE-13350</c> (R-4460) — the share of its water that a stream landing on the OTHER SIDE of a burning building's wall still delivers:
        /// a monitor playing on the wall, the window frames and the roof knocks the fire down at HALF strength. Water on the spot's own side counts in
        /// FULL. 🔒 The user: <i>"We are not building a firefighting simulator … Our goal is to show the rescue services in action and actually
        /// extinguishing the fire of the house."</i>
        /// <para>⛔ There is no second dousing model: this is a factor on the litres the ONE <see cref="Douse"/> law already consumes.</para>
        /// </summary>
        public const float ExteriorShare = 0.5f;

        /// <summary>The spot after <paramref name="litres"/> landed on it at <paramref name="now"/>: cooler, or out. A spot not burning is returned unchanged.</summary>
        public static FireSpot Douse(in FireSpot s, float litres, double now)
        {
            if (!(litres > 0f) || !s.IsBurning(now) || !(s.Radius > 0f)) return s;
            float area = MathF.PI * s.Radius * s.Radius;
            float left = s.Intensity - litres / (DemandLitresPerM2 * area);
            if (left >= OutBelow) return new FireSpot(s.X, s.Y, s.Z, s.Radius, s.Since, s.Seconds, left);
            float lived = (float)Math.Max(now - s.Since.Seconds, 1e-3);   // its life ends NOW: IsOut(now) from this tick
            return new FireSpot(s.X, s.Y, s.Z, s.Radius, s.Since, lived, 0f);
        }

        /// <summary>Does water landing at (<paramref name="x"/>, <paramref name="y"/>) within <paramref name="radius"/> reach a spot centred at <paramref name="centre"/>?</summary>
        /// <summary>⭐ CE-3909 — how far above or below the landing a burning spot is still reached (m): the storey it landed on, never the one above or below.</summary>
        public const float VerticalReachM = 2f;

        /// <summary>⭐ CE-3909 (§9.8) — the douse's reach: in the splash, on the same storey (<see cref="VerticalReachM"/>), and on the same side of the walls of the building the
        /// stream landed in or against (<paramref name="sameSide"/>, the caller's footprint test).</summary>
        /// <summary>
        /// ⭐⭐ <c>CE-13350</c> (R-4460, the user: <i>"spraying water on the house should somehow suppress the fire, NO MATTER WHERE THE WATER ACTUALLY
        /// LANDS"</i>) — water REACHES a spot on either side of the building's walls. ⚠ The side no longer BLOCKS: it scales, through
        /// <see cref="ExteriorShare"/>. ⛔ SUPERSEDES the <c>CE-3909</c> same-side block for burning buildings (Flame §9.8, Water Jets §6.2 F-2).
        /// <para>⭐ The STOREY rule stays (<see cref="VerticalReachM"/>): water does not fight a fire two floors up.</para>
        /// </summary>
        public static bool Reaches(Vector3 centre, float spotRadius, in Fdp.Toolkit.Terrain.FireDouseEvent w)
            => MathF.Abs(centre.Z - w.Z) <= VerticalReachM && Reaches(centre, spotRadius, w.X, w.Y, w.Radius);

        public static bool Reaches(Vector3 centre, float spotRadius, float x, float y, float radius)
        {
            float dx = centre.X - x, dy = centre.Y - y, r = spotRadius + radius;
            return dx * dx + dy * dy <= r * r;
        }

        /// <summary>⭐ The ONE "this node writes that fire" test for every holder (a ground record, a building record, a wreck): the owner of its
        /// <c>dtFireState</c> (the descriptor's publisher — its record writer, or a wreck's Health owner), ⛔ never a ghost.</summary>
        public static bool WritesHere(EntityRepository repo, Entity e)
            => Fdp.Toolkit.Terrain.CellRecordSystem<FireState, FireSpot>.OwnsRecord(repo, e, Fdp.Toolkit.Terrain.GroundFireSystem.OwnershipKey);
    }
}

namespace Fdp.Toolkit.Combat.Systems
{
    /// <summary>
    /// ⭐⭐ <c>CE-3900</c> (§9 W2) — THE consumer of <see cref="Fdp.Toolkit.Terrain.FireDouseEvent"/>: every <see cref="FireState"/> holder this node writes
    /// (<see cref="FireDousing.WritesHere"/>) has each burning spot the water reaches cooled by <see cref="FireDousing.Douse"/> — the water of one event shared out
    /// equally among the spots it reaches. ONE consumer for the three holders (a ground record, a building record, a wreck), so no writer learns water. The record is
    /// SET whole (an unmanaged record: the recorder sees it). ⛔ Never in a replay. 0 B per steady frame (no water ⇒ returns at once; the share buffer grows once).
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class FireDouseSystem : IEcsModuleSystem
    {
        /// <summary>Spots put out by water on this node (rails, diagnostics).</summary>
        [field: Fdp.Core.WorldDerived("diagnostic counter of spots put out by water")]
        public long PutOut { get; private set; }

        [Fdp.Core.WorldDerived("per-event spot counts, scratch reused per tick")]
        private int[] _reached = Array.Empty<int>();
        private EntityQuery? _holders;
        private EntityRepository? _holdersRepo;

        /// <summary>
        /// ⭐⭐ <c>CE-13350</c> (R-4460) — how much of this water the spot takes: <b>1</b> on the water's own side of the building's walls,
        /// <see cref="FireDousing.ExteriorShare"/> across them. ⚠ <c>CE-3909</c>'s <c>SameSide</c> returned a BLOCK here and is SUPERSEDED: a stream
        /// playing on the outside of a burning house now knocks its fire down, at half strength.
        /// </summary>
        private static float ShareOf(Fdp.Toolkit.Terrain.TerrainWorld? terrain, System.Numerics.Vector3 c, in Fdp.Toolkit.Terrain.FireDouseEvent w)
        {
            int b = w.Footprint - 1;
            if (b < 0 || terrain == null || b >= terrain.Buildings.Count) return 1f;
            bool inside = Fdp.Toolkit.Terrain.BuildingLayoutCache.BuildingAt(terrain, new System.Numerics.Vector2(c.X, c.Y), c.Z) == b;
            return inside == (w.Inside != 0) ? 1f : FireDousing.ExteriorShare;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-18120</c> (R-4460, the user: <i>"no matter where the water actually lands, if it's on the wall or through the window"</i>) — water playing on the OUTSIDE of a building reaches
        /// every burning room of the storey it hits, however far along; anywhere else it reaches what lies in its splash. ⛔ Was the splash only: 📌 ir-incident-fire's monitor hit the east
        /// wall 7.7 m from the west room it aimed at, and doused nothing for six minutes. ⚠ A hose INSIDE keeps to its room: the crews go in room by room.
        /// </summary>
        private static bool Reached(Fdp.Toolkit.Terrain.TerrainWorld? terrain, System.Numerics.Vector3 c, float radius, in Fdp.Toolkit.Terrain.FireDouseEvent w)
        {
            if (FireDousing.Reaches(c, radius, in w)) return true;
            int b = w.Footprint - 1;
            return b >= 0 && w.Inside == 0 && terrain != null && b < terrain.Buildings.Count && MathF.Abs(c.Z - w.Z) <= FireDousing.VerticalReachM
                   && Fdp.Toolkit.Terrain.BuildingLayoutCache.BuildingAt(terrain, new System.Numerics.Vector2(c.X, c.Y), c.Z) == b;
        }

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo || Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            if (!repo.Bus.IsRegistered<Fdp.Toolkit.Terrain.FireDouseEvent>() || !repo.IsComponentTypeRegistered<FireState>()) return;
            var water = repo.ReadEvents<Fdp.Toolkit.Terrain.FireDouseEvent>();
            if (water.Length == 0) return;
            if (!ReferenceEquals(repo, _holdersRepo)) { _holders = repo.Query().With<FireState>().With<SimTransform>().Build(); _holdersRepo = repo; }
            double now = FireZones.NowOf(repo);
            if (_reached.Length < water.Length) _reached = new int[Math.Max(water.Length, _reached.Length * 2)];
            Array.Clear(_reached, 0, water.Length);
            var terrain = repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;

            // ① how many burning spots each landing reaches (its water is shared among them)
            foreach (var e in _holders!)
            {
                ref readonly var fire = ref repo.GetComponentRO<FireState>(e);
                if (!fire.IsBurning(now) || !FireDousing.WritesHere(repo, e)) continue;
                ref readonly var xf = ref repo.GetComponentRO<SimTransform>(e);
                for (int i = 0; i < fire.Count; i++)
                {
                    var s = fire.Get(i);
                    if (!s.IsBurning(now)) continue;
                    var c = FireZones.Centre(in xf, in s);
                    for (int k = 0; k < water.Length; k++)
                        if (Reached(terrain, c, s.Radius, in water[k])) _reached[k]++;
                }
            }

            // ② each reached spot takes its share; the record is set whole
            foreach (var e in _holders!)
            {
                ref readonly var fireRO = ref repo.GetComponentRO<FireState>(e);
                if (!fireRO.IsBurning(now) || !FireDousing.WritesHere(repo, e)) continue;
                ref readonly var xf = ref repo.GetComponentRO<SimTransform>(e);
                var next = fireRO;
                bool changed = false;
                for (int i = 0; i < next.Count; i++)
                {
                    var s = next.Get(i);
                    if (!s.IsBurning(now)) continue;
                    var c = FireZones.Centre(in xf, in s);
                    float litres = 0f;
                    for (int k = 0; k < water.Length; k++)
                        if (_reached[k] > 0 && Reached(terrain, c, s.Radius, in water[k]))
                            litres += water[k].Litres / _reached[k] * ShareOf(terrain, c, in water[k]);   // ⭐ CE-13350 — half across a wall, full on its own side
                    if (!(litres > 0f)) continue;
                    var cooled = FireDousing.Douse(in s, litres, now);
                    next.Set(i, in cooled);
                    changed = true;
                    if (!cooled.IsBurning(now)) PutOut++;
                }
                if (changed) repo.SetComponent(e, next);
            }
        }
    }
}
