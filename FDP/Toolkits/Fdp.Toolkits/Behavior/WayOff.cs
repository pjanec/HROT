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
    /// ⭐⭐ <c>CE-13394</c> / <c>CE-15028</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5p) — A MAN OR VEHICLE ON HIS WAY OFF A DECK OVER ITS RAMP: the one rule for "he is leaving", asked
    /// by both ends. The brain asks <see cref="Over"/> before it starts a move off the deck (the ramp up ⇒ it asks it down and waits); the boarding arbiter asks <see cref="Anyone"/> before it
    /// closes a ramp nobody has used for a while (someone on his way ⇒ it stays down). 📐 Before: an idle ramp counted only who stands ON it, and rose in the faces of four men 3 to 7 m from it.
    /// </summary>
    public static class WayOff
    {
        /// <summary>The vehicle must be slower than this (m/s), and the ramp's foot in water no deeper than this (m): a craft under way or afloat offshore lowers nothing.</summary>
        public const float StandsMps = 0.5f, WadeM = 1.2f;

        /// <summary>True when <paramref name="who"/> stands on the deck of a standing vehicle with a usable ramp and <paramref name="goal"/> lies off that vehicle.</summary>
        public static bool Over(EntityRepository repo, Entity who, Vector3 goal, out Entity vehicle, out int slot, out OpeningDto ramp)
        {
            slot = -1; ramp = null!;
            vehicle = VehicleCabins.StandsIn(repo, who);
            return !vehicle.IsNull && VehicleOpeningsCatalog.RampServing(repo, vehicle, -1, out slot, out ramp) && !ramp.Gangway && Leaves(repo, vehicle, goal) && Usable(repo, vehicle, ramp);
        }

        /// <summary>May the ramp be down for someone now: the vehicle stands, is not in the air, may open it (an open-sea hull only at its berth), and its foot is not in deep water.</summary>
        public static bool Usable(EntityRepository repo, Entity vehicle, OpeningDto ramp)
        {
            if (!repo.HasComponent<SimTransform>(vehicle) || !Moored.MayOpenRamps(repo, vehicle)) return false;
            if (repo.IsComponentTypeRegistered<SimVelocity>() && repo.HasComponent<SimVelocity>(vehicle) && repo.GetComponentRO<SimVelocity>(vehicle).Linear.Length() >= StandsMps) return false;
            if (repo.IsComponentTypeRegistered<FlightState>() && repo.HasComponent<FlightState>(vehicle) && repo.GetComponentRO<FlightState>(vehicle).Airborne != 0) return false;
            if (!repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } terrain) return true;
            var water = TerrainWater.Of(terrain);
            var foot = Gangways.Foot(repo, vehicle, ramp, Gangways.FootM);
            var at = new Vector2(foot.X, foot.Y);
            return !water.Contains(at) || water.DepthAt(terrain, at) <= WadeM;
        }

        /// <summary>Is anyone standing <c>Aboard</c> <paramref name="vehicle"/> moving to a goal off it? <paramref name="aboard"/>: every entity with <see cref="Aboard"/>. 0 B.</summary>
        public static bool Anyone(EntityRepository repo, Entity vehicle, OpeningDto ramp, EntityQuery aboard)
        {
            if (ramp.LengthM <= 0f || !repo.IsComponentTypeRegistered<NavigationIntent>() || !repo.IsComponentTypeRegistered<NavigationStatus>()) return false;
            foreach (var e in aboard)
            {
                if (!repo.HasComponent<NavigationIntent>(e)) continue;
                ref readonly var intent = ref repo.GetComponentRO<NavigationIntent>(e);
                if (intent.Mode == NavigationMode.None || intent.Mode == NavigationMode.Manual) continue;
                if (repo.HasComponent<NavigationStatus>(e) && repo.GetComponentRO<NavigationStatus>(e) is var s && s.IntentId == intent.IntentId && s.Result != NavigationResult.InProgress) continue;   // arrived, or gave up
                if (repo.GetComponentRO<Aboard>(e).Frame.Resolve(repo) == vehicle && Leaves(repo, vehicle, intent.FinalDestination)) return Usable(repo, vehicle, ramp);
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
