using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13394</c> / <c>CE-15028</c> / <c>CE-3794</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5q) — WHO IS ON HIS WAY OVER A VEHICLE'S RAMP, off its deck or onto it: the one rule,
    /// asked by both ends. The brain asks <see cref="Off"/> / <see cref="On"/> before the move starts (the ramp up ⇒ it asks it down and waits); the boarding arbiter asks <see cref="Anyone"/> before
    /// it closes a ramp nobody has used for a while (someone on his way ⇒ it stays down). 📐 Before: an idle ramp counted only who stands ON it, and rose in the faces of four men 3 to 7 m from it.
    /// </summary>
    public static class RampTraffic
    {
        /// <summary>The vehicle must be slower than this (m/s), and the ramp's foot in water no deeper than this (m): a craft under way or afloat offshore lowers nothing.
        /// 📐 nv-man-overboard: a craft creeping at 0.4 m/s is under way — at 0.5 a swimmer made for a ramp that sailed on without him.</summary>
        public const float StandsMps = 0.15f, WadeM = 1.2f;

        /// <summary>True when <paramref name="who"/> stands on the deck of a standing vehicle with a usable ramp and <paramref name="goal"/> lies off that vehicle.</summary>
        public static bool Off(EntityRepository repo, Entity who, Vector3 goal, out Entity vehicle, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            vehicle = VehicleCabins.StandsIn(repo, who);
            return !vehicle.IsNull && VehicleOpeningsCatalog.RampServing(repo, vehicle, -1, out slot, out ramp) && !ramp.Gangway && Leaves(repo, vehicle, goal) && Usable(repo, vehicle, ramp);
        }

        /// <summary>True when <paramref name="who"/> stands outside <paramref name="vehicle"/>, a standing one with a usable ramp to its deck (⛔ not a gangway, which goes down by itself).</summary>
        public static bool On(EntityRepository repo, Entity who, Entity vehicle, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            return !vehicle.IsNull && repo.IsComponentTypeRegistered<FramedBuilding>() && repo.HasComponent<FramedBuilding>(vehicle) && VehicleCabins.StandsIn(repo, who) != vehicle
                   && VehicleOpeningsCatalog.RampServing(repo, vehicle, -1, out slot, out ramp) && !ramp.Gangway && Usable(repo, vehicle, ramp);
        }

        /// <summary>Could the vehicle lower a ramp now, wherever it leads: it stands, is not in the air, and may open it (an open-sea hull only at its berth).</summary>
        public static bool Stands(EntityRepository repo, Entity vehicle)
        {
            if (!repo.HasComponent<SimTransform>(vehicle) || !Moored.MayOpenRamps(repo, vehicle)) return false;
            if (repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(vehicle) && repo.GetComponentRO<SimVelocity>(vehicle).Linear is var way && way.X * way.X + way.Y * way.Y >= StandsMps * StandsMps) return false;   // over the ground: the waves lift a hull, they do not move it on
            return !repo.IsComponentTypeRegistered<FlightState>() || !repo.HasComponent<FlightState>(vehicle) || repo.GetComponentRO<FlightState>(vehicle).Airborne == 0;
        }

        /// <summary>May the ramp be down for someone now: the vehicle stands, is not in the air, may open it (an open-sea hull only at its berth), and its foot is not in deep water.</summary>
        public static bool Usable(EntityRepository repo, Entity vehicle, OpeningDto ramp)
        {
            return Stands(repo, vehicle) && FootInReach(repo, vehicle, ramp);
        }

        /// <summary>Does the ramp's foot lie on dry ground or in water a man wades (<see cref="WadeM"/>)?</summary>
        public static bool FootInReach(EntityRepository repo, Entity vehicle, OpeningDto ramp)
        {
            if (!repo.HasComponent<SimTransform>(vehicle)) return true;
            if (!repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } terrain) return true;
            var water = TerrainWater.Of(terrain);
            var foot = Gangways.Foot(repo, vehicle, ramp, Gangways.FootM);
            var at = new Vector2(foot.X, foot.Y);
            return !water.Contains(at) || water.DepthAt(terrain, at) <= WadeM;
        }

        /// <summary>Is anyone on his way over the ramp: standing <c>Aboard</c> <paramref name="vehicle"/> and moving to a goal off it, or outside it and moving to a place on it?
        /// <paramref name="movers"/>: every entity with a <see cref="NavigationIntent"/>. 0 B.</summary>
        public static bool Anyone(EntityRepository repo, Entity vehicle, OpeningDto ramp, EntityQuery movers)
        {
            if (ramp.LengthM <= 0f || !Stands(repo, vehicle)) return false;
            bool ends = repo.IsComponentTypeRegistered<NavigationStatus>(), named = repo.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()
                && repo.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(vehicle);
            long id = named ? repo.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(vehicle).Value : 0;
            foreach (var e in movers)
            {
                ref readonly var intent = ref repo.GetComponentRO<NavigationIntent>(e);
                if (intent.Mode is NavigationMode.None or NavigationMode.Manual) continue;
                bool aboard = VehicleCabins.StandsIn(repo, e) == vehicle, onto = id != 0 && intent.Mode == NavigationMode.PathToPoint && intent.RouteEntityId == id;   // a place in this vehicle's frame
                if (aboard == onto) continue;                                                                                                                   // about the deck, or elsewhere
                if (ends && repo.HasComponent<NavigationStatus>(e) && repo.GetComponentRO<NavigationStatus>(e) is var s && s.IntentId == intent.IntentId && s.Result != NavigationResult.InProgress) continue;   // arrived, or gave up
                if (onto || (Leaves(repo, vehicle, NavigationDestination.Of(repo, e, in intent)) && Usable(repo, vehicle, ramp))) return true;
            }
            return false;
        }

        /// <summary>Does <paramref name="goal"/> lie outside the vehicle's body, seen from above (its type's length and width)?</summary>
        private static bool Leaves(EntityRepository repo, Entity vehicle, Vector3 goal)
        {
            if (!repo.HasComponent<SimTransform>(vehicle) || !Combat.CombatTkb.TryGetTemplate(repo, vehicle, out var type) || type.GetDescriptor<BodyGeometryDto>() is not { Length: > 0f } body) return false;
            var at = VehicleCabins.ToLocal(repo, vehicle, goal);
            return MathF.Abs(at.X) > body.Length * 0.5f || MathF.Abs(at.Y) > body.Width * 0.5f;
        }
    }
}
