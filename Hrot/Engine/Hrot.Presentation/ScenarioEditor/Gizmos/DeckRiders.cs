using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Terrain;

namespace Hrot.ScenarioEditor.Gizmos;

/// <summary>
/// ⭐⭐ <c>CE-6708</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5q) — what stands on a vehicle's deck while the scenario is being EDITED, so a move or a turn
/// of the vehicle takes it along.
/// <para>⭐ The ONE "what stands on this frame" rule of play: <see cref="TerrainWorld.FloorFrameAt"/> with the walker's tolerance, the body asked as
/// <see cref="TerrainWorld.Asker"/> (a carrier never stands on its own layout). <see cref="Aboard"/> itself is not read: it is written by a body's own step, which does
/// not run while editing, and it is not saved.</para>
/// </summary>
internal static class DeckRiders
{
    /// <summary>Adds to <paramref name="units"/> everything that stands on a deck of a unit in it (and on the decks of those, down the chain), and records in
    /// <paramref name="carrierOf"/> the carrier of each unit that stands on one — a unit already chosen included. A user action: it walks every entity once.</summary>
    public static void Add(EntityRepository world, List<Entity> units, HashSet<Entity> seen, Dictionary<Entity, Entity> carrierOf)
    {
        if (!world.IsComponentTypeRegistered<FramedBuilding>() || !world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()
            || !world.HasSingletonManaged<TerrainWorld>() || world.GetSingletonManaged<TerrainWorld>() is not { } terrain) return;
        bool framed = false;
        for (int i = 0; i < units.Count && !framed; i++) framed = world.HasComponent<FramedBuilding>(units[i]);
        if (!framed) return;

        var frames = FramePoses.Of(world, terrain.FrameAssets);
        var standing = new List<(Entity Body, Entity Carrier)>();
        bool seats = world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        var before = TerrainWorld.Asker;
        try
        {
            foreach (var e in world.Query().With<SimTransform>().With<Fdp.Toolkit.Replication.Components.TkbIdentity>().Build())
            {
                if (seats && world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e)) continue;   // a seat is not a place on the floor
                TerrainWorld.Asker = e;
                int f = TerrainWorld.FloorFrameAt(frames, world.GetComponentRO<SimTransform>(e).Position, global::CarKinem.Systems.CarKinematicsSystem.AboardFloorTolerance);
                if (f >= 0) standing.Add((e, frames[f].Entity));
            }
        }
        finally { TerrainWorld.Asker = before; }

        var moving = new HashSet<Entity>(units);
        for (bool grew = true; grew; )
        {
            grew = false;
            foreach (var (body, carrier) in standing)
            {
                if (carrierOf.ContainsKey(body) || !moving.Contains(carrier)) continue;
                carrierOf[body] = carrier;
                if (seen.Add(body)) { units.Add(body); moving.Add(body); }
                grew = true;
            }
        }
    }
}
