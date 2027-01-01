using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Hrot.Map.Common.Components;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-2173</c> slice 3 (B8, B10, R-2015; 📄 docs/designs/air-attack/DESIGN_Air_Operations.md §9b) — what an aircraft's BRAIN knows
    /// about the stop it is making: the motion side holds it at an <c>Unload</c> / <c>Pickup</c> waypoint (<see cref="NavigationPhase.Unloading"/> /
    /// <see cref="NavigationPhase.Loading"/>) and only the brain can say the hold is over — it knows who is aboard and the rosters.
    /// <list type="bullet">
    ///   <item><b>Unload</b>: released when nobody alive is aboard. <b>Drop</b> (airborne insertion B-3): the same.</item>
    ///   <item><b>Rope</b> (B-3): released when nobody alive is aboard AND nobody is on its ropes (<see cref="AnyOnRopes"/>).</item>
    ///   <item><b>Pickup</b>: released when every live member of the waypoint's <c>HoldUnit</c> is aboard THIS aircraft (a man they carried
    ///     seated too — <see cref="SquadEmbarkBehavior.AllAboard"/>). A Pickup that names no unit, or a unit this node cannot find, holds.</item>
    /// </list>
    /// And, for the squad's standing orders, whether a carrier is ON THE GROUND (<see cref="OnTheGround"/>) — nobody gets out of a flying one.
    /// </summary>
    public static class AirHolds
    {
        /// <summary>A body this close to the ground (m) counts as standing on it when its phase says nothing (a helicopter parked at the start).</summary>
        public const float OnTheGroundMetres = 1.5f;
        /// <summary>⭐ <c>CE-13143</c> — the same for a PLANE (m): its reference point rides high on its gear (A-10 1.75, C-130 ≈ 4), and none flies this low outside a take-off or a landing, which the phase names. ⛔ At 1.5 m a parked
        /// A-10 read as flying on its first tick, "went home" where it stood and sat out its turnaround (af-hq-sortie: ordered 630 s late).</summary>
        public const float PlaneOnTheGroundMetres = 5f;

        /// <summary>True when <paramref name="aircraft"/>'s current Unload / Pickup hold may end (see the class remarks); false at any other time.</summary>
        public static bool ShouldRelease(EntityRepository world, Entity aircraft, int routeNetworkId)
        {
            if (!world.HasComponent<NavigationStatus>(aircraft)) return false;
            var phase = world.GetComponentRO<NavigationStatus>(aircraft).Phase;
            if (phase == NavigationPhase.Unloading && AirAmbulanceAtHospital(world, aircraft, out _)) return !EmergencyRunBehavior.CarriesCasualty(world, aircraft);   // ⭐ CE-13456 — its patients admitted; its crew and paramedic stay with it
            if (phase is NavigationPhase.Unloading or NavigationPhase.Dropping) return !AnyLiveAboard(world, aircraft);
            // ⭐ airborne insertion B-3 (D-7) — Unload's rule alone would fly off with men hanging: they leave the passenger list at the door
            if (phase == NavigationPhase.Roping) return !AnyLiveAboard(world, aircraft) && !AnyOnRopes(world, aircraft);
            if (phase != NavigationPhase.Loading) return false;
            var unit = PickupUnitAt(world, routeNetworkId, aircraft);
            return !unit.IsNull && SquadEmbarkBehavior.AllAboard(world, unit, aircraft);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13456</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §20.1e) — AN AIR AMBULANCE DOWN ON A HOSPITAL'S PAD HANDS ITS PATIENTS
        /// OVER: held at its Unload stop there, it admits every casualty aboard through the ONE admission step (<see cref="EmergencyRunBehavior.AdmitAt"/>, the ground
        /// ambulance's own). ⛔ Its pilot, crewman and paramedic are not patients and stay with the machine for the next call — the ground ambulance's rule
        /// (CE-13348) — so the hold ends once no casualty is left aboard (<see cref="ShouldRelease"/>). 📐 Before: nothing admitted at the roof, and the Unload
        /// hold (nobody alive aboard) never ended — the machine sat there with all four seated (the user, live <c>lc-showcase-air-ambulance</c>).
        /// Called from the aircraft's own route step, every tick it writes its route: it does nothing unless held at a hospital with a casualty aboard.
        /// </summary>
        public static void AdmitAtHospitalPad(EntityRepository world, Entity aircraft)
        {
            if (!world.HasComponent<NavigationStatus>(aircraft) || world.GetComponentRO<NavigationStatus>(aircraft).Phase != NavigationPhase.Unloading) return;
            if (!EmergencyRunBehavior.CarriesCasualty(world, aircraft) || !AirAmbulanceAtHospital(world, aircraft, out var hospital)) return;
            EmergencyRunBehavior.AdmitAt(world, aircraft, hospital);
        }

        /// <summary>⭐ <c>CE-13456</c> — <paramref name="aircraft"/> is an AMBULANCE-service flyer standing at a hospital (its pad or its station, <see cref="Fdp.Toolkit.Behavior.HospitalAdmission.HospitalAt"/>).
        /// ⛔ Any other aircraft (a troop helicopter unloading near a hospital) keeps the Unload rule unchanged.</summary>
        private static bool AirAmbulanceAtHospital(EntityRepository world, Entity aircraft, out Entity hospital)
        {
            hospital = Entity.Null;
            if (SupportCommandBehavior.ServiceOf(world, aircraft)?.Service != Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance || !world.HasComponent<SimTransform>(aircraft)) return false;
            hospital = Fdp.Toolkit.Behavior.HospitalAdmission.HospitalAt(world, world.GetComponentRO<SimTransform>(aircraft).Position.AsVector3);
            return !hospital.IsNull;
        }

        /// <summary>True when somebody alive RIDES in <paramref name="vehicle"/> (the dead stay aboard and do not hold it).</summary>
        /// <remarks>⭐ CE-1118 (found building the airborne drills) — only a <see cref="SeatRole.Passenger"/> seat counts: the CREW stays
        /// aboard by design. 🔴 Before, the doors-off UH-60's two door gunners (seats 8–11, <c>StartWith</c> a soldier) held every Unload,
        /// Drop and Rope stop for ever — the helicopter never left its LZ.</remarks>
        public static bool AnyLiveAboard(EntityRepository world, Entity vehicle)
        {
            if (!world.HasComponent<PassengerBuffer>(vehicle)) return false;
            var buffer = world.GetComponentRO<PassengerBuffer>(vehicle);
            bool declared = world.IsComponentTypeRegistered<CarrierSeats>() && world.HasComponent<CarrierSeats>(vehicle);
            var seats = declared ? world.GetComponentRO<CarrierSeats>(vehicle) : default;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                if (buffer.Passengers[i].IsNull || !world.IsAlive(buffer.Passengers[i])) continue;
                if (declared && i < seats.SeatCount && seats.Roles[i] != SeatRole.Passenger) continue;   // crew
                return true;
            }
            return false;
        }

        /// <summary>⭐ Airborne insertion B-3 — true while a live man hangs on <paramref name="aircraft"/>'s ropes: a fast-rope
        /// <see cref="Descent"/> anchored to it, not <see cref="DescentPhase.Landed"/> yet.</summary>
        public static bool AnyOnRopes(EntityRepository world, Entity aircraft)
        {
            if (!world.IsComponentTypeRegistered<Descent>()) return false;
            foreach (var e in world.Query().With<Descent>().Build())
            {
                ref readonly var d = ref world.GetComponentRO<Descent>(e);
                if (d.Kind == DescentKind.FastRope && d.Anchor == aircraft && d.Phase != DescentPhase.Landed) return true;
            }
            return false;
        }

        /// <summary>The unit the route's Pickup waypoint nearest to <paramref name="aircraft"/> waits for (its <c>HoldUnit</c>); Null when the
        /// route, the waypoint or the unit is not known here.</summary>
        public static Entity PickupUnitAt(EntityRepository world, int routeNetworkId, Entity aircraft)
        {
            if (routeNetworkId <= 0 || !world.HasComponent<SimTransform>(aircraft)) return Entity.Null;
            var route = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, routeNetworkId);
            if (route.IsNull || !world.HasManagedComponent<RoutePlan>(route)) return Entity.Null;
            var plan = ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<RoutePlan>(route);
            if (plan == null) return Entity.Null;
            var at = world.GetComponentRO<SimTransform>(aircraft).Position;
            int unit = 0;
            float best = float.MaxValue;
            foreach (var w in plan.Waypoints)
            {
                if (w.Hold != RouteHold.Pickup || w.HoldUnit.Ref.NetworkId <= 0) continue;
                float d = Vector2.DistanceSquared(new Vector2(w.Position.X, w.Position.Y), new Vector2(at.X, at.Y));
                if (d < best) { best = d; unit = w.HoldUnit.Ref.NetworkId; }
            }
            return unit > 0 ? Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, unit) : Entity.Null;
        }

        /// <summary>
        /// True when <paramref name="vehicle"/> stands on the ground: a ground vehicle always; a boat only aground (⭐ CE-13115); an aircraft when its route holds it landed
        /// (<see cref="NavigationPhase.Landed"/> / <c>Unloading</c> / <c>Loading</c>), or — no landing phase — when it sits within
        /// <see cref="OnTheGroundMetres"/> of the terrain this node knows. ⛔ Otherwise it is flying, and nobody gets out.
        /// </summary>
        public static bool OnTheGround(EntityRepository world, Entity vehicle)
        {
            // ⭐ CE-13115 (Water & Boats §10.9 A1, R-4428) — a BOAT stands on the ground only with its bow on the bed (Aground — ⭐ and the beached
            //   state once CE-13107 adds it); afloat it is not: ⛔ "not flying ⇒ on the ground" let the SOP's under-fire dismount put a stopped
            //   boat's squad out into deep water
            if (Locomotions.DomainOf(Locomotions.Of(world, vehicle)) == MotionDomain.Naval)
                return world.HasComponent<NavigationStatus>(vehicle) && world.GetComponentRO<NavigationStatus>(vehicle).Phase == NavigationPhase.Aground;
            if (!Locomotions.InAir(world, vehicle)) return true;
            if (world.HasComponent<NavigationStatus>(vehicle))
            {
                var phase = world.GetComponentRO<NavigationStatus>(vehicle).Phase;
                if (phase is NavigationPhase.Landed or NavigationPhase.Unloading or NavigationPhase.Loading) return true;
                if (phase is NavigationPhase.TakingOff or NavigationPhase.Landing or NavigationPhase.Roping or NavigationPhase.Dropping) return false;
            }
            if (!world.HasComponent<SimTransform>(vehicle)) return false;
            var p = world.GetComponentRO<SimTransform>(vehicle).Position;
            var terrain = Fdp.Toolkit.World.WorldQuery.Of(world);
            // ⭐⭐ CE-14007 (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R4) — "the ground" is THE SURFACE UNDER IT, a moving building's
            //   deck included: a helicopter down on a carrier's flight deck is DOWN, not flying 20 m up. ⛔ Before, a hold never released on a deck
            //   and its passengers never got out — the shape of CE-2207, one deck higher. The query already carries the frame poses (its Doors);
            //   only the function asked was wrong.
            return terrain != null && p.Z - terrain.SurfaceZ(p.X, p.Y, p.Z) <= (Locomotions.Of(world, vehicle) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing ? PlaneOnTheGroundMetres : OnTheGroundMetres);
        }

        /// <summary>The vehicle <paramref name="member"/> rides in, or Null.</summary>
        public static Entity CarrierOf(EntityRepository world, Entity member)
            => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(member)
                ? world.GetComponentRO<IsEmbarkedTag>(member).VehicleEntity
                : Entity.Null;
    }
}
