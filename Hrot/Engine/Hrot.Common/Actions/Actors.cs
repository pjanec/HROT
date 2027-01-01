using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Common.Actions
{
    /// <summary>
    /// ⭐ CE-6592 (⑨ from walking T12, and walking T17) — THE one test of "is this an ACTOR" (a soldier, a unit, a vehicle a crew fights in) as opposed to a thing on the map: a MAP
    /// GRAPHIC (an area, a route, a minefield, a weather region, a placed house — <see cref="Fdp.Toolkit.Perception.MapGraphic"/>) or a CAR ON A TRACK (a lift car, a train car —
    /// <see cref="Fdp.Toolkit.Terrain.Track"/>). A non-actor gets no soldier rows on the Unit tab, no Orders tab, and none of a unit's map-menu items (orders, Embark…, Copy / Paste plan,
    /// Add rule about this unit…). ⛔ Was three separate tests (the forms, the Orders tab, none in the map menu — a house's menu offered Embark…).
    /// </summary>
    public static class Actors
    {
        public static bool IsActor(ISimulationView v, Entity e)
            => !(v is EntityRepository r
                 && ((r.IsComponentTypeRegistered<Fdp.Toolkit.Perception.MapGraphic>() && r.HasComponent<Fdp.Toolkit.Perception.MapGraphic>(e))
                     || (r.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Track>() && r.HasComponent<Fdp.Toolkit.Terrain.Track>(e))
                     || HasNoBody(r, e)));

        /// <summary>⭐ CE-18096 (tutorial T88) — an authored thing with no body at all: a RULE (objective, trigger), a course, a placed MACRO, a deploy role, the traffic settings. ⛔ A rule's Unit tab offered
        /// a weapon, a seat to board and a commander.</summary>
        private static bool HasNoBody(EntityRepository r, Entity e)
            => r.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>() && r.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(e)
               && (long)r.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(e).TkbType is Hrot.Map.Common.TkbEntityTypes.Objective or Hrot.Map.Common.TkbEntityTypes.Trigger
                   or Hrot.Map.Common.TkbEntityTypes.Course or Hrot.Map.Common.TkbEntityTypes.ScenarioMacro or Hrot.Map.Common.TkbEntityTypes.DeployRole or Hrot.Map.Common.TkbEntityTypes.TrafficDemand
                   or Hrot.Map.Common.TkbEntityTypes.ControlMarker
                   or Hrot.Map.Common.TkbEntityTypes.AnimalArea;   // ⭐ CE-13352's walk — a population area was offered a seat, a commander and a second man
    }
}
