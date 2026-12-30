using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐ <c>CE-2236</c> (CV-7, R-3013; docs/DESIGN_Civilians_And_Crowd_Control.md §5e) — one candidate per EXTERIOR ground-storey door of
    /// a non-solid building within the search radius that is not Locked: a point <see cref="InsetMetres"/> past the door, inside the
    /// building's footprint. A locked door is no way in (R-4035: "if the doors can be opened"); a closed one is, the mover opens it
    /// (<c>DoorPassageSystem</c>). A world with no terrain or no buildings answers nothing.
    /// </summary>
    public sealed class EnterableDoorGenerator : PointPatternGenerator
    {
        /// <summary>How far past the door, into the building, the candidate stands (m). Default 2.</summary>
        public float InsetMetres { get; set; } = 2f;

        protected override void Layout(ISimulationView view, Entity observer, ref EqsSensor sensor, Vector2 anchor, ref Emitter emit)
        {
            if (view is not EntityRepository repo || !repo.HasSingletonManaged<TerrainWorld>()) return;
            var world = repo.GetSingletonManaged<TerrainWorld>()!;
            if (world.Doors.Count == 0 || world.Buildings.Count == 0) return;
            var doors = DoorStates.Of(view, world);
            float r2 = sensor.SearchRadius * sensor.SearchRadius;
            for (int i = 0; i < world.Doors.Count && !emit.Full; i++)
            {
                var d = world.Doors[i];
                if (doors[i] == TerrainDoorState.Locked) continue;
                if (Vector2.DistanceSquared(d.Center, anchor) > r2) continue;
                if (TryInside(world, d, InsetMetres, out var inside)) emit.Add(inside);
            }
        }

        /// <summary>The point <paramref name="inset"/> metres past <paramref name="door"/> inside its building — false for a door of a free
        /// wall, a solid building, an upper storey, or an inner door (both sides inside).</summary>
        public static bool TryInside(TerrainWorld world, TerrainDoorDef door, float inset, out Vector2 inside)
        {
            inside = default;
            if (door.Panel < 0 || door.Panel >= world.Panels.Count) return false;
            var panel = world.Panels[door.Panel];
            if (panel.Building < 0 || panel.Building >= world.Buildings.Count || panel.Storey != 0) return false;
            var building = world.Buildings[panel.Building];
            if (building.Solid || building.Footprint.Length < 3) return false;
            var along = panel.B - panel.A;
            if (along.LengthSquared() < 1e-6f) return false;
            var normal = Vector2.Normalize(new Vector2(-along.Y, along.X));
            var a = door.Center + normal * inset;
            var b = door.Center - normal * inset;
            bool inA = PolygonMath.Contains(building.Footprint, a), inB = PolygonMath.Contains(building.Footprint, b);
            if (inA == inB) return false;   // an inner door, or a door off its own footprint
            inside = inA ? a : b;
            return true;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-2236</c> (CV-7) — keeps a candidate only when it stands inside the footprint of a non-solid building (any storey's floor plan
    /// is the footprint). The reusable "is this point indoors?" filter; <see cref="IsInside"/> is the same question for a caller.
    /// </summary>
    public sealed class InsideTest : IEqsTest
    {
        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterCheap;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            var world = view is EntityRepository repo && repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == -1L) continue;
                if (world == null || IsInside(world, new Vector2(c.PositionX, c.PositionY), out _)) continue;
                c.EntityId = -1;
            }
        }

        /// <summary>True when <paramref name="p"/> is inside a non-solid building's footprint; <paramref name="building"/> is its index.</summary>
        public static bool IsInside(TerrainWorld world, Vector2 p, out int building)
        {
            IReadOnlyList<TerrainBuilding> list = world.Buildings;
            for (int b = 0; b < list.Count; b++)
                if (!list[b].Solid && list[b].Footprint.Length >= 3 && PolygonMath.Contains(list[b].Footprint, p)) { building = b; return true; }
            building = -1;
            return false;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-13310</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §20.2, SD-4) — rejects a candidate inside a building that is ON FIRE:
    /// any burning spot (<see cref="FireZones.CollectSpots"/>) standing within the footprint of the candidate's building. A burning building is never a shelter.
    /// </summary>
    public sealed class NotBurningBuildingTest : IEqsTest
    {
        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterCheap;

        [ThreadStatic] private static List<Vector4>? t_spots;   // the solver runs in parallel — no shared scratch

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || !repo.HasSingletonManaged<TerrainWorld>()) return;
            var world = repo.GetSingletonManaged<TerrainWorld>()!;
            var spots = t_spots ??= new List<Vector4>();
            spots.Clear();
            if (FireZones.CollectSpots(view, FireZones.NowOf(view), spots) == 0) return;
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == -1L || !InsideTest.IsInside(world, new Vector2(c.PositionX, c.PositionY), out int building)) continue;
                var footprint = world.Buildings[building].Footprint;
                for (int s = 0; s < spots.Count; s++)
                    if (PolygonMath.Contains(footprint, new Vector2(spots[s].X, spots[s].Y))) { c.EntityId = -1; break; }
            }
        }
    }

    /// <summary>
    /// ⭐ <c>CE-13310</c> (§20.2, SD-3 / SD-4) — keeps the shelter away from the blast: the asker hands the blast's place as the sensor's point for context slot 1
    /// (<see cref="EqsSensor.ContextPoint1"/> with <see cref="EqsSensor.Point1Bit"/>, the CE-3063 "hide from a point"). A candidate within
    /// <see cref="ClearOfBlastMetres"/> (flat) of it is rejected, but ONLY when another surviving candidate is clear (a man with nowhere else still hides).
    /// No point ⇒ nothing. ⚠ Runs after <see cref="NavmeshReachableTest"/>, so "another clears it" means one he can walk to.
    /// </summary>
    public sealed class AwayFromBlastTest : IEqsTest
    {
        /// <summary>SD-3 / SD-4 — how far from a blast a shelter must be when one is (m).</summary>
        public float ClearOfBlastMetres { get; set; } = 60f;

        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterExpensive;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if ((sensor.ContextPointMask & EqsSensor.Point1Bit) == 0) return;
            var blast = new Vector2(sensor.ContextPoint1.X, sensor.ContextPoint1.Y);
            float r2 = ClearOfBlastMetres * ClearOfBlastMetres;
            bool anyClear = false;
            for (int i = 0; i < candidates.Length && !anyClear; i++)
                anyClear = candidates[i].EntityId != -1L && Vector2.DistanceSquared(blast, new Vector2(candidates[i].PositionX, candidates[i].PositionY)) >= r2;
            if (!anyClear) return;
            for (int i = 0; i < candidates.Length; i++)
                if (candidates[i].EntityId != -1L && Vector2.DistanceSquared(blast, new Vector2(candidates[i].PositionX, candidates[i].PositionY)) < r2)
                    candidates[i].EntityId = -1;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-2236</c> (CV-7, §5e) — where a panicking civilian hides: just inside the nearest reachable building through a door that is
    /// not locked. Door candidates (<see cref="EnterableDoorGenerator"/>), indoors (<see cref="InsideTest"/>), reachable through the doors
    /// as they are now (<see cref="NavmeshReachableTest"/> — a locked door is a wall), nearest and cheapest to walk first. No enterable
    /// building in reach answers nothing; the caller cowers instead.
    /// </summary>
    [EqsTemplate(AssetId)]
    public static class FindEnterableShelter
    {
        public const string AssetId = "fa67c557-6b8b-4d67-a0b6-11a378a0e348";
        public const uint BlueprintId = 0xC540D2FBu;   // EqsTemplateRegistry.BlueprintIdOf(AssetId) — pinned by EnterableShelterTests

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId     = BlueprintId,
            Generator       = new EnterableDoorGenerator { AnchorSlot = 0 },
            FilterCheap     = new IEqsTest[] { new InsideTest(), new NotBurningBuildingTest() },   // ⭐ CE-13310 — never a burning one
            FilterExpensive = new IEqsTest[] { new NavmeshReachableTest(), new AwayFromBlastTest() },   // ⭐ CE-13310 — away from the blast when one can be
            ScoreCheap      = new IEqsTest[] { new DistanceScoreTest() },
            ScoreExpensive  = new IEqsTest[] { new PathCostScoreTest() },
            MaxCandidates   = 32,
        };
    }
}
