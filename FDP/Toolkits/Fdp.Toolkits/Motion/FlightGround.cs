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
        /// ⭐⭐⭐ <c>CE-14026</c> / <c>CE-14027</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §34, §36) — how far THIS airframe's reference
        /// point sits above what it stands on, because it rides on its GEAR and not on the surface.
        /// <para>🔒 Measured: a UH-60 rests <b>1.75 m</b> above a carrier's deck (CE-13143: A-10 1.75, C-130 ≈ 4), so a flat 1 m clearance said
        /// "airborne" for an aircraft that was standing on her.</para>
        /// ⛔⛔ And a flat BIGGER constant is worse, not better: <see cref="Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft"/> is
        /// <i>"a helicopter, a quadcopter"</i> — ONE class — so 5 m would call a drone hovering still at 4 m "on the ground" and blind air defence
        /// to it. ⭐ <c>BodyGeometry.RestingHeight</c> answers per TYPE and returns <b>0</b> for a body with no gear contacts, so the drone keeps the
        /// tight clearance by construction. ⇒ the question is never "which constant", it is "how tall is ITS undercarriage".
        /// </summary>
        public static float RestHeightOf(EntityRepository repo, Entity e)
            => Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(repo, e, out var t)
               && t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>() is { } g
                   ? Fdp.Toolkit.Tkb.Domain.BodyGeometry.RestingHeight(g) : 0f;
        public const float StillMps = 0.5f;

        public static bool OnTheGround(EntityRepository repo, Entity e)
        {
            if (repo.IsComponentTypeRegistered<FlightState>() && repo.HasComponent<FlightState>(e) && repo.GetComponentRO<FlightState>(e).Airborne == 0)
                return true;
            if (!repo.HasComponent<SimTransform>(e)) return false;
            var at = repo.GetComponentRO<SimTransform>(e).Position;
            var world = Fdp.Toolkit.World.WorldQuery.Of(repo);
            float surface = world?.SurfaceZ(at.X, at.Y, at.Z) ?? 0f;   // ⭐ CE-14005 — the deck / roof / ground under it, not the bare terrain
            // ⭐⭐ CE-14027 (§36) — the clearance is this airframe's OWN gear height plus the tolerance; a PLACED one reads Airborne 1 (CE-3819) and
            //   only this arm answers for it, so with a flat 1 m a parked helicopter stayed an AIR CONTACT its own side could be cued at.
            if (at.Z - surface > GroundClearanceM + RestHeightOf(repo, e)) return false;
            return !Fdp.Toolkit.Replication.ReplicatedMotion.Of(repo, e, out _, out var v) || v.Length() < StillMps;
        }
    }
}
