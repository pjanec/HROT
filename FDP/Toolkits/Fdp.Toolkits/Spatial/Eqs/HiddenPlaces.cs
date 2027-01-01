using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13445</c> ③ (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.2 — 🔒 the user: "removed when back home or in invisible place like garage bay behind a garage door … underground
    /// garages can be fake unlimited capacity place … not seen from outside") — IS THIS A HIDDEN PLACE, where a car may be made or removed without anyone seeing it: BELOW the ground (an underground
    /// level) · on a COVERED deck (above the ground, under its building's top level — ⛔ an open roof deck is seen) · in a GARAGE behind its door while the door is SHUT. ⛔ The street, a shop floor, an
    /// open lot: never. The muscle answers it (the terrain is its, R-3151); a brain asks by EQS (<see cref="IsHiddenPlace"/>).
    /// </summary>
    public static class HiddenPlaces
    {
        /// <summary>How far under its building's top level (m) a deck must be to have a roof over it.</summary>
        public const float UnderRoofM = 1.5f;

        /// <summary>Is <paramref name="at"/> hidden (see the type)? <paramref name="repo"/> (the live world) answers a garage door's state; without it a garage is never hidden.</summary>
        public static bool IsHidden(EntityRepository? repo, TerrainWorld world, Vector3 at)
        {
            float ground = world.GroundHeightAt(at.X, at.Y);
            if (at.Z <= ground - VehicleEntrances.OffGroundM) return true;   // an underground level
            var xy = new Vector2(at.X, at.Y);
            if (at.Z >= ground + VehicleEntrances.OffGroundM)
                for (int b = 0; b < world.Buildings.Count; b++)
                {
                    var building = world.Buildings[b];
                    if (building.StoreyZ.Count < 2 || !PolygonMath.Contains(building.Footprint, xy)) continue;
                    if (at.Z <= building.StoreyZ[building.StoreyZ.Count - 1] - UnderRoofM) return true;   // a deck with a level over it
                }
            if (repo == null || !GarageEnds.TryFind(world, xy, 0f, out var end) || GarageEnds.DepthInside(end.DoorAt, end.Out, xy, 0f) <= 0f) return false;
            int panel = world.Doors[end.Door].Panel;
            int owner = panel >= 0 && panel < world.Panels.Count ? world.Panels[panel].Building : -1;
            if (owner < 0 || owner >= world.Buildings.Count || !PolygonMath.Contains(world.Buildings[owner].Footprint, xy)) return false;
            var door = TerrainObjects.Find(repo, world.Doors[end.Door].Key);
            return !door.IsNull && repo.IsAlive(door) && repo.HasComponent<DoorState>(door)
                && repo.GetComponentRO<DoorState>(door).State is TerrainDoorState.Closed or TerrainDoorState.Locked;   // behind its SHUT door
        }
    }

    /// <summary>⭐ <c>CE-13445</c> ③ — the ask's point (slot 1, else the asker) as ONE result when it is a hidden place, none when it is not.</summary>
    public sealed class HiddenPlaceGenerator : IEqsGenerator
    {
        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length < 1) return 0;
            if (!EqsContext.AnchorPosition(view, observer, sensor, 1, out var at)) return -1;
            if (!repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } world) return 0;
            if (!HiddenPlaces.IsHidden(repo, world, at)) return 0;
            candidates[0] = new EqsResult { EntityId = 0, PositionX = at.X, PositionY = at.Y, PositionZ = at.Z, Score = 1f };
            return 1;
        }
    }

    /// <summary>⭐ <c>CE-13445</c> ③ — IS THIS A HIDDEN PLACE (<see cref="HiddenPlaceGenerator"/>): one result = yes.</summary>
    [EqsTemplate(AssetId)]
    public static class IsHiddenPlace
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e134453";
        public const uint BlueprintId = 0xC4A6C793u;   // EqsTemplateRegistry.BlueprintIdOf(AssetId), pinned by GarageEndsTests

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate { BlueprintId = BlueprintId, Generator = new HiddenPlaceGenerator(), MaxCandidates = 1 };
    }
}
