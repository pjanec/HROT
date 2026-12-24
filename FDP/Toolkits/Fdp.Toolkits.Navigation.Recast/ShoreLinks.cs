using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐⭐ <c>CE-3826</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R2, §5 S-2) — the SHORE LINKS: where the shore band's water borders land standing more than the infantry
/// step (<see cref="InfantryStepM"/>) above the water's level — a quay, a river's steep bank — a pair of one-way off-mesh links every <see cref="SpacingM"/> along the edge: OUT of the water
/// up onto the land (crossed as the <see cref="TraversalKind.OverSide"/> climb, CE-3735 — the boat-side climb's hand-made rise) and IN off the land down into the water (the same crossing,
/// downward: a short drop). Their OWN flag, <see cref="NavPolyFlags.Shore"/> (⛔ not <see cref="NavPolyFlags.Climb"/>, closed to a man without the climb modifier): opened only by a filter
/// that MAY SWIM (<see cref="DoorAwareQueryFilter.WithWater"/>). A land higher than <see cref="MaxClimbM"/> above the water gets none (a ladder's job). Baked into the infantry layer
/// (<c>RecastNavmeshFactory.JumpAndClimbLinks</c>); each link is part of its start tile's key. Bake time only — allocation is fine. Positions are RECAST space (x east, y up, z north).
/// </summary>
public static class ShoreLinks
{
    /// <summary>The spacing of the links along a steep edge (m).</summary>
    public const float SpacingM = 5f;
    /// <summary>The infantry layer's climb (m, <c>RecastNavmeshBaker</c>'s infantry <c>MaxStepHeight</c>): a bank no higher above the water is walked out of, no link needed.</summary>
    public const float InfantryStepM = 0.4f;
    /// <summary>⭐ The step at the water's edge above which a bank needs a link (m): the infantry step plus a voxel's margin (Recast quantises heights to 0.2 m — a 0.4 m edge is walked).</summary>
    public const float SteepStepM = InfantryStepM + 0.1f;
    /// <summary>How far outside the polygon's edge the step is read (m).</summary>
    public const float EdgeProbeM = 0.1f;
    /// <summary>⭐ The highest bank a swimmer hauls himself up without a ladder (m above the water) — and the highest a man drops in from. A design value (a 2 m quay apron: yes; a cliff: no).</summary>
    public const float MaxClimbM = 2.5f;
    /// <summary>How far past the edge, beyond one ground cell, each end lies (m): clear of the mesh's 0.3 m erosion at the wall.</summary>
    public const float ReachBeyondCellM = 0.6f;
    /// <summary>The first off-mesh user id of a shore link (jump 0…, climb 1 000 000…, ladder 2 000 000…, lift 3 000 000…).</summary>
    public const int FirstUserId = 4_000_000;

    /// <summary>Every shore link of <paramref name="world"/>, in surface / edge order (stable ids); empty without band water.</summary>
    public static List<JumpLinks.Link> For(TerrainWorld world)
    {
        var list = new List<JumpLinks.Link>();
        var band = BandWater.ShoreBand.Of(world);
        if (band.Empty) return list;
        var water = TerrainWater.Of(world);
        var parts = TerrainWorldMesh.FineGroundCells(world);   // ⭐ CE-5096 — a link stands where the fine ground is (a sparse terrain: in an inset ⊕ ring)
        foreach (var s in world.Surfaces)
        {
            if (s.Type != TerrainSurfaceType.Water || s.Polygon.Length < 3) continue;
            float level = TerrainWater.LevelOf(world, s);
            if (!float.IsFinite(level)) continue;
            var poly = s.Polygon;
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % n];
                if (a == b) continue;
                var d = b - a; float len = d.Length();
                if (len < 1e-3f) continue;
                d /= len;
                var normal = new Vector2(-d.Y, d.X);
                int count = Math.Max(1, (int)MathF.Floor(len / SpacingM));
                for (int k = 0; k < count; k++)
                {
                    var p = a + d * ((k + 0.5f) * len / count);
                    float cell = 0f;
                    for (int g = 0; g < parts.Count && cell == 0f; g++)
                        if (parts.Count == 1 || (p.X >= parts[g].Min.X && p.Y >= parts[g].Min.Y && p.X <= parts[g].Max.X && p.Y <= parts[g].Max.Y)) cell = parts[g].Cell;
                    if (cell == 0f) continue;   // no fine ground here
                    float reach = cell + ReachBeyondCellM;
                    // which side is this body's water: the probe half a metre either way
                    Vector2 inward;
                    if (water.At(p + normal * 0.5f) == s && water.At(p - normal * 0.5f) == null) inward = normal;
                    else if (water.At(p - normal * 0.5f) == s && water.At(p + normal * 0.5f) == null) inward = -normal;
                    else continue;   // water on both sides (two bodies meet), or a sliver
                    var wet = p + inward * reach; var dry = p - inward * reach;
                    if (dry.X < world.BoundsMin.X || dry.Y < world.BoundsMin.Y || dry.X > world.BoundsMax.X || dry.Y > world.BoundsMax.Y) continue;   // ⛔ the map's edge is no shore
                    if (water.At(dry) != null || water.At(wet) != s || !band.Contains(wet)) continue;
                    if (!(water.DepthAt(world, wet) > 0f)) continue;   // the water end in the band's water (not its rim)
                    float landZ = world.GroundHeightAt(dry.X, dry.Y);
                    // the STEP at the water's edge (the land just outside it), never the height a sloping beach reaches a few metres in: 📐 coast's 1 : 25 beach stands 0.4 m at its edge
                    //   (walked out of — nv-wade-ashore) and 0.5 m where the link would land, and a link there led a boarder of nv-board-and-stand through the craft's wall
                    var edge = p - inward * EdgeProbeM;
                    float step = world.GroundHeightAt(edge.X, edge.Y) - level;
                    float rise = landZ - level;
                    if (step <= SteepStepM || rise > MaxClimbM) continue;   // a shore he walks out of needs none; a cliff is a ladder's
                    list.Add(new JumpLinks.Link(wet.X, level, wet.Y, dry.X, landZ, dry.Y, FirstUserId + list.Count, NavPolyFlags.Shore, OneWay: true));   // OUT: climb up
                    list.Add(new JumpLinks.Link(dry.X, landZ, dry.Y, wet.X, level, wet.Y, FirstUserId + list.Count, NavPolyFlags.Shore, OneWay: true));   // IN: drop down
                }
            }
        }
        return list;
    }
}
