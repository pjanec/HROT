using Fdp.Core;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐ <c>CE-2436</c> AU-5 (DESIGN_Assault_Under_Fire §9.6) — the ONE answer to "is this aircraft on the ground?": its motion model put it down
    /// (<see cref="FlightState.Airborne"/> 0), or it stands within <see cref="GroundClearanceM"/> of the ground and does not move (a drone PLACED
    /// beside its operator reads <c>Airborne</c> 1 — the translator's default — until a flying order runs its model; measured live).
    /// <para>⭐⭐ <c>CE-14005</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R2) — "the ground" is THE SURFACE UNDER IT, a moving
    /// building's deck included, not the bare terrain: an airframe standing on a carrier's flight deck is down, not flying 20 m up. The query this
    /// already holds answers it — <c>WorldQuery.Of</c> hands back a <c>TerrainWorldQuery</c> whose <c>Doors</c> carry the frame poses, and its
    /// <see cref="Fdp.Toolkit.World.IWorldQuery.SurfaceZ"/> consults them; only the function asked was wrong. ⛔ Before, a PLACED airframe on a deck
    /// read as airborne, so <c>AirContacts.IsAir</c> made it an air contact and its own side's air defence could be cued at it (<c>CE-3819</c>).
    /// ⚠ This also makes a flyer resting on a ROOF "on the ground", which is the same question answered consistently.</para>
    /// </summary>
    public static class FlightGround
    {
        public const float GroundClearanceM = 1f;

        /// <summary>
        /// ⭐⭐ <c>CE-14026</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §34) — the clearance for an AIRCRAFT resting on its GEAR (m).
        /// 🔒 An airframe's reference point does NOT sit on the surface: it rides on the undercarriage — <c>CE-13143</c> measured A-10 1.75,
        /// C-130 ≈ 4, and the carrier scenario measured a UH-60 at 1.1–2.1 m above her deck. ⛔ <see cref="GroundClearanceM"/>'s 1 m is below ALL of
        /// them, so an aircraft genuinely standing on a deck read as off it.
        /// ⭐ Same value as <c>AirHolds.PlaneOnTheGroundMetres</c>, which learned this for the fixed wing in CE-13143; this is the rotorcraft half.
        /// </summary>
        public const float GearClearanceM = 5f;
        public const float StillMps = 0.5f;

        public static bool OnTheGround(EntityRepository repo, Entity e)
        {
            if (repo.IsComponentTypeRegistered<FlightState>() && repo.HasComponent<FlightState>(e) && repo.GetComponentRO<FlightState>(e).Airborne == 0)
                return true;
            if (!repo.HasComponent<SimTransform>(e)) return false;
            var at = repo.GetComponentRO<SimTransform>(e).Position;
            var world = Fdp.Toolkit.World.WorldQuery.Of(repo);
            float surface = world?.SurfaceZ(at.X, at.Y, at.Z) ?? 0f;   // ⭐ CE-14005 — the deck / roof / ground under it, not the bare terrain
            if (at.Z - surface > GroundClearanceM) return false;
            return !Fdp.Toolkit.Replication.ReplicatedMotion.Of(repo, e, out _, out var v) || v.Length() < StillMps;
        }
    }
}
