using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>One opening of a panel, in the panel's list order (the wire's <c>WindowDamage.Opening</c>).</summary>
    /// <param name="DoorIndex">⭐ CE-11133 — a MOVING building's door: its index in the layout (a client keys the live door <c>frame/&lt;vehicle network id&gt;/&lt;DoorIndex&gt;</c>, <c>FrameDoors.KeyOf</c>); −1 otherwise.</param>
    public sealed record OpeningRecord(int Index, string Kind, float At, float Width, float Sill, float Head, bool Glazed, string? DoorKey, string? DoorId, int DoorIndex = -1, string? DoorKind = null);

    /// <summary>One wall panel of a group, at its <see cref="BuildingPanelIndex"/> rank (the wire's <c>BuildingDamage.Panel</c> / <c>WindowDamage.Panel</c>).</summary>
    /// <param name="Merged">⭐ CE-11133 — a moving building's wall that IS the vehicle's hull: the vehicle's model draws it, a client must NOT (its openings still say where the vehicle's own are).</param>
    public sealed record PanelRecord(int Rank, Vector2 A, Vector2 B, float Base, float Top, float Thickness, int Storey, string Material, IReadOnlyList<OpeningRecord> Openings, bool Merged = false);

    /// <summary>One walkable a building owns — a storey's floor slab, a stair or ramp, a landing, a roof given as rings — as the world holds it (world-space vertices, triangle indices).</summary>
    /// <param name="Merged">⭐ CE-11133 — a moving building's floor / roof that IS the vehicle's hull (drawn by its model; a client must not).</param>
    public sealed record WalkableRecord(string Kind, IReadOnlyList<Vector3> Vertices, IReadOnlyList<int> Triangles, bool Merged = false);

    /// <summary>One WALL GROUP (<see cref="WallGroups"/>: a building, or a free-wall line) as a client builds it.</summary>
    public sealed record BuildingRecord(string Key, int Group, string Kind, string? Template, float BaseZ, int Storeys, string Label,
                                        IReadOnlyList<PanelRecord> Panels, IReadOnlyList<WalkableRecord> Walkables, IReadOnlyList<LadderRecord>? Ladders = null);
    /// <summary>
    /// ⭐ <c>CE-3725</c> (DESIGN_Link_Traversal LT-8) — one LADDER a building owns (a template's <c>ladders</c> row, a tunnel's shaft), as a client draws it: it stands on the WALL LINE at <see cref="At"/>
    /// (x, y; z = its foot's floor), rises to <see cref="TopZ"/> (the floor it reaches), the climber facing <see cref="Facing"/> (toward the wall, unit). The climber's own stand points are 0.6 m either side.
    /// </summary>
    public sealed record LadderRecord(Vector3 At, float TopZ, Vector2 Facing);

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
                                                    op.At, op.Width, op.SillZ, op.HeadZ, op.Glazed, op.DoorKey, id, op.DoorKey != null ? world.DoorIndexOf(op.DoorKey) : -1,
                                                    op.Kind == TerrainOpeningKind.Door ? op.DoorKind.ToString() : null);   // ⭐ CE-13291 (D-11)
                }
                panels.Add(new PanelRecord(rank, p.A, p.B, p.BaseZ, p.TopZ, p.Thickness, p.Storey, p.Material?.Name ?? "", openings, p.Merged));
            }
            var walkables = new List<WalkableRecord>();
            if (building)
                foreach (var w in world.Walkables)
                    if (w.Building == group)
                        walkables.Add(new WalkableRecord(w.Kind == TerrainWalkableKind.Ramp ? "ramp" : "slab", w.Vertices, w.Triangles, w.DrawnByEntity));
            if (!building) return new BuildingRecord(BuildingDamages.KeyOf(world, group), group, "wallLine", null, 0f, 0, "", panels, walkables);
            var b = world.Buildings[group];
            var ladders = new List<LadderRecord>(b.Ladders.Count);   // ⭐ CE-3725 — drawn like its stairs, from one record
            foreach (var l in b.Ladders)
            {
                var d = new Vector2(l.Top.X - l.Bottom.X, l.Top.Y - l.Bottom.Y);
                var facing = d.LengthSquared() > 1e-8f ? Vector2.Normalize(d) : Vector2.UnitX;
                ladders.Add(new LadderRecord(new Vector3((l.Bottom.X + l.Top.X) * 0.5f, (l.Bottom.Y + l.Top.Y) * 0.5f, l.Bottom.Z), l.Top.Z, facing));
            }
            return new BuildingRecord(BuildingDamages.KeyOf(world, group), group, "building", b.Template, b.BaseZ, b.Storeys, b.Label, panels, walkables, ladders);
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
