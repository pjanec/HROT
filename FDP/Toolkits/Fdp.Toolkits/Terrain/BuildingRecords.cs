using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>One opening of a panel, in the panel's list order (the wire's <c>WindowDamage.Opening</c>).</summary>
    public sealed record OpeningRecord(int Index, string Kind, float At, float Width, float Sill, float Head, bool Glazed, string? DoorKey, string? DoorId);

    /// <summary>One wall panel of a group, at its <see cref="BuildingPanelIndex"/> rank (the wire's <c>BuildingDamage.Panel</c> / <c>WindowDamage.Panel</c>).</summary>
    public sealed record PanelRecord(int Rank, Vector2 A, Vector2 B, float Base, float Top, float Thickness, int Storey, string Material, IReadOnlyList<OpeningRecord> Openings);

    /// <summary>One walkable a building owns — a storey's floor slab, a stair or ramp, a landing, a roof given as rings — as the world holds it (world-space vertices, triangle indices).</summary>
    public sealed record WalkableRecord(string Kind, IReadOnlyList<Vector3> Vertices, IReadOnlyList<int> Triangles);

    /// <summary>One WALL GROUP (<see cref="WallGroups"/>: a building, or a free-wall line) as a client builds it.</summary>
    public sealed record BuildingRecord(string Key, int Group, string Kind, string? Template, float BaseZ, int Storeys, string Label,
                                        IReadOnlyList<PanelRecord> Panels, IReadOnlyList<WalkableRecord> Walkables);

    /// <summary>
    /// ⭐⭐ <c>CE-3708</c> (📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §8.1; asked by unreal-ig, CE-11130) — THE one walker that turns a world's wall group into what a client needs to BUILD it:
    /// its panels in <see cref="BuildingPanelIndex"/> rank (the damage wire's numbering) with material and openings, and the walkables the building owns (floors, stairs). ⭐ <see cref="BuildingPanelDump"/> (the IG export of a
    /// terrain) and <see cref="ScenarioTerrain.BuildingsOf"/> (the scenario's own buildings) both read it, so a house gives the same walls whichever way it reaches a client. ⛔ Load-time only: it allocates (R-2084 — never per frame).
    /// </summary>
    public static class BuildingRecords
    {
        /// <summary>The record of wall group <paramref name="group"/> of <paramref name="world"/>.</summary>
        public static BuildingRecord Of(TerrainWorld world, int group)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            bool building = WallGroups.IsBuilding(world, group);
            var panels = new List<PanelRecord>();
            for (int rank = 0; ; rank++)
            {
                int gp = BuildingPanelIndex.ToGlobal(world, group, rank);
                if (gp < 0) break;
                var p = world.Panels[gp];
                var openings = new OpeningRecord[p.Openings.Count];
                for (int o = 0; o < openings.Length; o++)
                {
                    var op = p.Openings[o];
                    string? id = null;
                    if (op.DoorKey != null) { int slash = op.DoorKey.LastIndexOf('/'); id = slash >= 0 ? op.DoorKey.Substring(slash + 1) : op.DoorKey; }
                    openings[o] = new OpeningRecord(o, op.Kind switch { TerrainOpeningKind.Door => "door", TerrainOpeningKind.Window => "window", _ => "gap" },
                                                    op.At, op.Width, op.SillZ, op.HeadZ, op.Glazed, op.DoorKey, id);
                }
                panels.Add(new PanelRecord(rank, p.A, p.B, p.BaseZ, p.TopZ, p.Thickness, p.Storey, p.Material?.Name ?? "", openings));
            }
            var walkables = new List<WalkableRecord>();
            if (building)
                foreach (var w in world.Walkables)
                    if (w.Building == group)
                        walkables.Add(new WalkableRecord(w.Kind == TerrainWalkableKind.Ramp ? "ramp" : "slab", w.Vertices, w.Triangles));
            if (!building) return new BuildingRecord(BuildingDamages.KeyOf(world, group), group, "wallLine", null, 0f, 0, "", panels, walkables);
            var b = world.Buildings[group];
            return new BuildingRecord(BuildingDamages.KeyOf(world, group), group, "building", b.Template, b.BaseZ, b.Storeys, b.Label, panels, walkables);
        }

        /// <summary>The records of every wall group of <paramref name="world"/>, in group order.</summary>
        public static IReadOnlyList<BuildingRecord> All(TerrainWorld world)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            int n = WallGroups.Count(world);
            var list = new BuildingRecord[n];
            for (int g = 0; g < n; g++) list[g] = Of(world, g);
            return list;
        }
    }
}
