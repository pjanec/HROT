using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>⭐ <c>CE-13444</c> S-2 — one garage as a car sees it: its Garage door (index in <see cref="TerrainWorld.Doors"/>) and centre, the way OUT of it (a unit vector), where a car of the asked length
    /// stands <see cref="Inside"/> behind it and <see cref="Outside"/> before it, both straight behind / before the door.</summary>
    public readonly record struct GarageEnd(int Door, Vector2 DoorAt, Vector2 Out, Vector2 Inside, Vector2 Outside);

    /// <summary>
    /// ⭐⭐ <c>CE-13444</c> S-2 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.3; DESIGN_City_Pattern_Of_Life.md §8.2) — THE rule for where a car is made and put away in a garage, any garage: a house's, a
    /// station's. A garage is named by a POINT in it (or right at its door). The node that owns the terrain calls <see cref="TryFind"/> itself (a car to be born: put it at <c>Inside</c>, facing <c>Out</c>); a
    /// brain asks by EQS (<see cref="FindGarageEnd"/>).
    /// </summary>
    public static class GarageEnds
    {
        /// <summary>The room behind a car put away, between its tail or nose and the shut door (m), and before the door for a car outside (m).</summary>
        public const float DoorGapM = 0.7f, ApronM = 2.5f;
        /// <summary>How far from the named point the garage's door may be (m).</summary>
        public const float WithinM = 14f;

        public static bool TryFind(TerrainWorld world, Vector2 garage, float carLength, out GarageEnd end)
        {
            end = default;
            float best = WithinM * WithinM;
            bool found = false;
            for (int i = 0; i < world.Doors.Count; i++)
            {
                var d = world.Doors[i];
                float d2 = Vector2.DistanceSquared(d.Center, garage);
                if (d2 >= best || world.DoorKindOf(i) != TerrainDoorKind.Garage) continue;
                if (!EnterableDoorGenerator.TryInside(world, d, 1f, out var inside)) continue;
                best = d2; found = true;
                var outward = Vector2.Normalize(d.Center - inside);
                float half = MathF.Max(0f, carLength) * 0.5f;
                end = new GarageEnd(i, d.Center, outward, d.Center - outward * (half + DoorGapM), d.Center + outward * (half + ApronM));
            }
            return found;
        }

        /// <summary>How far the whole car is past the door, INTO the garage (m; negative: part of it is still in the doorway or outside).</summary>
        public static float DepthInside(Vector2 doorAt, Vector2 outward, Vector2 car, float carLength) => Vector2.Dot(doorAt - car, outward) - carLength * 0.5f;
    }

    /// <summary>⭐ <c>CE-13444</c> S-2 — the garage at the ask's point (slot 1) for the asking vehicle (slot 0: its length), as THREE adjacent results: the door (an ENTITY result), the place inside, the place
    /// outside. Nothing there ⇒ 0 candidates.</summary>
    public sealed class GarageEndGenerator : IEqsGenerator
    {
        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length < 3) return 0;
            if (!EqsContext.AnchorPosition(view, observer, sensor, 1, out var at)) return -1;
            if (!repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } world) return 0;
            var car = EqsContext.Self(view, observer, sensor);
            if (car.IsNull || !VehicleFootprint.Hull(view, car, out float length, out _, out _)) length = 5f;
            if (!GarageEnds.TryFind(world, new Vector2(at.X, at.Y), length, out var end)) return 0;
            var door = TerrainObjects.Find(repo, world.Doors[end.Door].Key);   // once per ask, never per frame (as BayDoorGenerator)
            if (door.IsNull) return 0;
            float z = world.Doors[end.Door].SillZ;
            candidates[0] = new EqsResult { EntityId = (long)door.PackedValue, PositionX = end.DoorAt.X, PositionY = end.DoorAt.Y, PositionZ = z, Score = 0f };
            candidates[1] = new EqsResult { EntityId = 0, PositionX = end.Inside.X, PositionY = end.Inside.Y, PositionZ = z, Score = -1f };
            candidates[2] = new EqsResult { EntityId = 0, PositionX = end.Outside.X, PositionY = end.Outside.Y, PositionZ = z, Score = -2f };
            return 3;
        }

        /// <summary>The garage an answer holds: the door, its centre, the way out, the places inside and outside.</summary>
        public static bool TryRead(ReadOnlySpan<EqsResult> answer, out Entity door, out Vector3 doorAt, out Vector3 inside, out Vector3 outside)
        {
            door = Entity.Null; doorAt = inside = outside = default;
            if (answer.Length < 3 || answer[0].EntityId <= 0) return false;
            door = new Entity((ulong)answer[0].EntityId);
            doorAt = new Vector3(answer[0].PositionX, answer[0].PositionY, answer[0].PositionZ);
            inside = new Vector3(answer[1].PositionX, answer[1].PositionY, answer[1].PositionZ);
            outside = new Vector3(answer[2].PositionX, answer[2].PositionY, answer[2].PositionZ);
            return true;
        }
    }

    /// <summary>⭐ <c>CE-13444</c> S-2 — THIS GARAGE, FOR THIS CAR (<see cref="GarageEndGenerator"/>).</summary>
    [EqsTemplate(AssetId)]
    public static class FindGarageEnd
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e134442";
        public const uint BlueprintId = 0xD3A6DF30u;   // EqsTemplateRegistry.BlueprintIdOf(AssetId), pinned by GarageEndsTests

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate { BlueprintId = BlueprintId, Generator = new GarageEndGenerator(), MaxCandidates = 3 };
    }
}
