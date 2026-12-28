using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Terrain;

namespace Hrot.ScenarioEditor.Gizmos;

/// <summary>
/// ⭐⭐ <b>The 2-D map's PLAN of the terrain WORLD</b> (docs/DESIGN_Terrain_World.md §7.1 W2/W3, §10) — ground cover, floor
/// slabs and ramps, then buildings and walls, filled and shaded by height, outlined, and labelled.
///
/// <para>⭐⭐ <c>CE-1227</c> (§10, R-1013) — NO LONGER A PROJECTOR. It was the <c>TerrainWorldGizmo</c>, emitting the whole world into
/// the map's gizmo buffer every frame: 📐 73 188 primitives on demo-city against a 16 384 buffer, so the entity symbols and the
/// marquee were dropped. Now <see cref="Hrot.UI.Common.Map2D.TerrainLayer2D"/> calls <see cref="Emit"/> ONCE per loaded terrain into a
/// private buffer, keeps the fills as one mesh and draws the outlines and labels in view. The look is unchanged.</para>
/// <para>⭐ Fills use <see cref="IDebugDrawBuilder.DrawFilledTriangle"/> over the triangles the parser computed ONCE; the plan does
/// no geometry of its own.</para>
/// </summary>
public sealed class TerrainPlan2D
{
    /// <summary>⭐ CE-1227 — the layer every primitive of the plan carries: the "Terrain (2-D)" checkbox (§5e FL-1).</summary>
    public const byte TerrainLayer = DebugTraceLayers.Terrain2D;

    // ⭐ CE-6515 S-4 (docs/DESIGN_Map2D_Relief_Background.md RB-6, §8) — the colours of the approved relief mockup (map2d-relief.svg): woods, water, scrub, buildings. Only the COLOURS moved;
    //   they lie over the relief now (a soft green on sand, not on the old dark background). OsmWizardStyle reads ForestFill / WaterFill: the wizard's preview is this map's look, so it follows.
    public static readonly Rgba32 ForestFill  = new(60, 130, 60, 110);
    public static readonly Rgba32 WaterFill   = new(70, 120, 210, 230);
    /// <summary>⭐ CE-6515 S-4 — a building's fill on the map (the mockup's brick red). ⚠ <see cref="HeightColor"/> stays: the OSM wizard's preview shades by storeys with it.</summary>
    public static readonly Rgba32 BuildingFill = new(150, 40, 40, 230);
    /// <summary>⭐ CE-6515 S-4 — a building's outline: its red, darker (the near-black outline read as black specks on small houses).</summary>
    public static readonly Rgba32 BuildingEdge = new(112, 28, 28, 255);
    private static readonly Rgba32 SlabFill    = new(90, 150, 220, 90);
    private static readonly Rgba32 RampFill    = new(130, 180, 230, 110);
    // ⭐ CE-1021 — a plain wall is a light concrete grey: the old (70,70,70) under a near-black outline read as black on the map.
    public static readonly Rgba32 WallFill    = new(150, 150, 145, 235);
    private static readonly Rgba32 Outline     = new(30, 30, 30, 220);
    private static readonly Rgba32 SlabOutline = new(40, 90, 170, 220);
    private static readonly Rgba32 LabelColor  = new(20, 20, 20, 255);

    /// <summary>Emits the plan of the terrain <paramref name="view"/> holds; nothing when it holds none.</summary>
    public void Draw(ISimulationView view, IDebugDrawBuilder draw)
    {
        if (view is not EntityRepository repo || !repo.HasSingletonManaged<TerrainWorld>()) return;
        var world = repo.GetSingletonManaged<TerrainWorld>();
        if (world != null) Emit(world, draw);
    }

    /// <summary>⭐ CE-1227 — emits <paramref name="world"/>'s plan: fills first (painter's order), then outlines and labels.</summary>
    public static void Emit(TerrainWorld world, IDebugDrawBuilder draw) => Emit(world, draw, null, null, null);

    /// <summary>⭐ CE-4392 X-5 — the height over a storey's floor the plan is cut at: a breach open at this height is a gap in the wall line.</summary>
    public const float PlanCutHeight = 1.0f;

    /// <summary>⭐ CE-4392 X-7 — soot each side of a breach on the plan.</summary>
    public static readonly Rgba32 ScorchFill = new(30, 27, 24, 150);
    private static readonly int[] QuadTriangles = { 0, 1, 2, 0, 2, 3 };

    private const int CanopySides = 12;
    private const float CanopyRadius = 2.4f;
    /// <summary>⭐ T-3 — a lone tree's canopy from above.</summary>
    public static readonly Rgba32 CanopyFill = new(52, 128, 60, 200);
    private static readonly int[] CanopyTriangles = BuildFan(CanopySides);
    private static int[] BuildFan(int n) { var t = new int[(n - 2) * 3]; for (int i = 0; i < n - 2; i++) { t[i * 3] = 0; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = i + 2; } return t; }

    /// <summary>⭐ T-3 (CE-4430) — a block's open strip (a lane, a street, a trench): a neutral road grey.</summary>
    public static readonly Rgba32 LaneFill = new(112, 112, 120, 235);
    /// <summary>⭐ CE-13133 — a runway's strip and pads: asphalt, darker than a lane.</summary>
    public static readonly Rgba32 PavedFill = new(78, 80, 86, 240);
    /// <summary>⭐ CE-5503 — a beach: pale sand.</summary>
    public static readonly Rgba32 SandFill = new(214, 196, 140, 230);
    /// <summary>⭐ T-3 — low scrub: a darker olive than the forest.</summary>
    public static readonly Rgba32 ScrubFill = new(120, 160, 80, 80);   // ⭐ CE-6515 S-4 — the mockup's light scrub (was a darker olive at α220)

    /// <summary>⭐ CE-4593 (mockup D) — a ditch on the plan: its banks dug earth, its floor dark.</summary>
    public static readonly Rgba32 DitchBank = new(74, 60, 38, 235), DitchFloor = new(30, 24, 16, 240);

    /// <summary>⭐ CE-4591 (P-4, V-11; mockup F) — a crater on the plan: the rim's thrown earth, the bowl, its darkest centre.</summary>
    public static readonly Rgba32 CraterRim = new(90, 74, 48, 180), CraterBowl = new(58, 46, 30, 235), CraterCentre = new(34, 26, 16, 245);

    /// <summary>
    /// ⭐⭐ CE-4591 (P-4, V-11; mockup <c>ground-shaping-and-ditches.svg</c> F) — the view's craters on the plan: each a disc of thrown earth to its outer radius, the bowl, a darker centre
    /// (a 16-sided fan each). Emitted only when the crater table changed (the layer keys it by instance), never per frame.
    /// </summary>
    public static void EmitCraters(Fdp.Toolkit.Terrain.CraterTable craters, IDebugDrawBuilder draw)
    {
        for (int i = 0; i < craters.Count; i++)
        {
            var c = craters[i];
            Disc(draw, c.Centre, c.OuterRadius, CraterRim);
            Disc(draw, c.Centre, c.Radius, CraterBowl);
            Disc(draw, c.Centre, c.Radius * 0.5f, CraterCentre);
        }
    }

    private static void Disc(IDebugDrawBuilder draw, Vector2 centre, float r, Rgba32 fill)
    {
        const int K = 16;
        var prev = centre + new Vector2(r, 0f);
        for (int k = 1; k <= K; k++)
        {
            float a = 2f * MathF.PI * k / K;
            var next = centre + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
            draw.DrawFilledTriangle(centre, prev, next, fill, TerrainLayer);
            prev = next;
        }
    }

    /// <summary>⭐ CE-4392 X-2 — a collapsed building's rubble on the plan: a dusty grey-brown fill, a dashed outline.</summary>
    public static readonly Rgba32 RubbleFill = new(128, 118, 104, 235);
    private static readonly Rgba32 RubbleOutline = new(90, 82, 70, 230);

    /// <summary>
    /// ⭐ CE-4392 (DESIGN_Map_3D_Mode §6aj X-5) — the plan as <paramref name="damage"/> leaves it (null = none), the same pieces rule as the 3-D chunks
    /// (<see cref="Fdp.Toolkit.Terrain.DamagedBuildings"/>): a collapsed building's pieces go and its rubble is drawn; a breached panel is re-cut, so the breach is a gap in the wall line.
    /// <paramref name="only"/> (non-null) emits only the pieces of the buildings it accepts — the layer's overlay of the damaged ones. <paramref name="mark"/> is told the building
    /// (−1 = none) before each piece's primitives, so the plan knows which building every fill and stroke belongs to.
    /// </summary>
    public static void Emit(TerrainWorld world, IDebugDrawBuilder draw, Fdp.Toolkit.Terrain.BuildingDamageTable? damage, Func<int, bool>? only, Action<int>? mark)
    {
        bool Wanted(int building) => only == null || (building >= 0 && only(building));
        if (only == null)
        {
            mark?.Invoke(-1);
            foreach (var s in world.Surfaces)
            {
                var fill = s.Type switch
                {
                    TerrainSurfaceType.Forest => ForestFill,
                    TerrainSurfaceType.Scrub  => ScrubFill,   // ⭐ T-3 — scrub (a bush, a patch) and an open strip (a block's lane / street / trench) are drawn; plain open ground is not a surface the base writes
                    TerrainSurfaceType.Open   => LaneFill,
                    TerrainSurfaceType.Paved  => PavedFill,   // ⭐ CE-13133 — a runway
                    TerrainSurfaceType.Sand   => SandFill,    // ⭐ CE-5503 — a beach (⛔ never the water default below)
                    _                         => WaterFill,
                };
                FillPolygon(draw, s.Polygon, s.Triangles, fill);
            }
            // ⭐ CE-4593 (P-6; mockup ground-shaping-and-ditches.svg D — "the ditch drawn as a dug band") — every ditch / anti-tank ditch / foxhole strip: its banks, then its floor darker
            foreach (var g in world.GroundShapes)
            {
                // ⭐ CE-13036 — a trench / foxhole dug for people is a V along its centreline (Polygon): a dug band as wide as the V; its board floor is a walkable, drawn dark below
                if (g.Mode == Fdp.Toolkit.Terrain.GroundShapeMode.V)
                {
                    for (int i = 0; i + 1 < g.Polygon.Length; i++)
                    {
                        Vector2 from = g.Polygon[i], to = g.Polygon[i + 1], run = to - from;
                        if (run.LengthSquared() < 1e-6f) continue;
                        var side = Vector2.Normalize(new Vector2(-run.Y, run.X)) * Fdp.Toolkit.Terrain.GroundShapes.VHalfWidth;
                        draw.DrawFilledTriangle(from + side, from - side, to - side, DitchBank, TerrainLayer); draw.DrawFilledTriangle(from + side, to - side, to + side, DitchBank, TerrainLayer);
                    }
                    continue;
                }
                if (g.Mode != Fdp.Toolkit.Terrain.GroundShapeMode.Ditch || g.Polygon.Length != 4) continue;
                var q = g.Polygon;
                draw.DrawFilledTriangle(q[0], q[1], q[2], DitchBank, TerrainLayer); draw.DrawFilledTriangle(q[0], q[2], q[3], DitchBank, TerrainLayer);
                // the floor: the middle half across the strip (q[0]→q[1] and q[3]→q[2] run across it)
                var a = Vector2.Lerp(q[0], q[1], 0.25f); var b = Vector2.Lerp(q[0], q[1], 0.75f); var c = Vector2.Lerp(q[3], q[2], 0.75f); var d = Vector2.Lerp(q[3], q[2], 0.25f);
                draw.DrawFilledTriangle(a, b, c, DitchFloor, TerrainLayer); draw.DrawFilledTriangle(a, c, d, DitchFloor, TerrainLayer);
            }
        }

        foreach (var w in world.Walkables)
        {
            if (!Wanted(w.Building)) continue;
            if (damage != null && !Fdp.Toolkit.Terrain.DamagedBuildings.Keeps(w, damage)) continue;
            mark?.Invoke(w.Building);
            var plan = new Vector2[w.Vertices.Length];
            for (int i = 0; i < plan.Length; i++) plan[i] = new Vector2(w.Vertices[i].X, w.Vertices[i].Y);
            if (w.Material == Fdp.Toolkit.Terrain.DitchPresets.BoardMaterial) { FillPolygon(draw, plan, w.Triangles, DitchFloor); continue; }   // ⭐ a trench's board floor, not a deck
            FillPolygon(draw, plan, w.Triangles, w.Kind == TerrainWalkableKind.Ramp ? RampFill : SlabFill);
            Outline2(draw, plan, SlabOutline, w.Kind == TerrainWalkableKind.Ramp ? LineStyle.Dashed : LineStyle.Solid);
            // ⭐ CE-6515 S-5 — NO height text on the plan any more (the deck's / ramp's metres): 🔒 user, 2026-12-07 — "the height labels are not needed, they belong to contour lines only"
        }

        foreach (var p in world.Prisms)
        {
            // ⭐ CE-4599 (V-16) — a piece's WALL GROUP: a free wall's (garden wall, fence, hedge) pieces belong to its line, so a breached one is hidden and re-drawn like a building's
            int group = p.Panel >= 0 ? Fdp.Toolkit.Terrain.WallGroups.Of(world, p.Panel) : p.Building;
            if (!Wanted(group)) continue;
            if (damage != null && !Fdp.Toolkit.Terrain.DamagedBuildings.Keeps(p, damage)) continue;
            mark?.Invoke(group);
            EmitPrism(draw, p);
        }

        if (damage != null)
        {
            var panels = new List<int>();
            Fdp.Toolkit.Terrain.DamagedBuildings.BreachedPanels(damage, panels);
            var pieces = new List<TerrainPrism>();
            foreach (int pi in panels)
            {
                if ((uint)pi >= (uint)world.Panels.Count || !Fdp.Toolkit.Terrain.DamagedBuildings.IsRecut(world, damage, pi) || !Wanted(Fdp.Toolkit.Terrain.WallGroups.Of(world, pi))) continue;
                pieces.Clear();
                Fdp.Toolkit.Terrain.DamagedBuildings.RecutPanel(world, damage, pi, pieces);
                mark?.Invoke(Fdp.Toolkit.Terrain.WallGroups.Of(world, pi));
                var panel = world.Panels[pi];
                var dir = Vector2.Normalize(panel.B - panel.A);
                var across = new Vector2(-dir.Y, dir.X) * ((panel.Thickness * 0.5f) + 0.2f);
                foreach (var b in damage.BreachesOf(pi))
                {
                    // ⭐ X-7 — soot each side of the gap (the 3-D wall's scorch ring seen from above), under the wall pieces
                    float m = MathF.Min(0.9f, 0.25f + (0.25f * (b.To - b.From)));
                    foreach (var (u0, u1) in new[] { (b.From - m, b.From), (b.To, b.To + m) })
                    {
                        var p0 = panel.A + (dir * u0); var p1 = panel.A + (dir * u1);
                        var quad = new[] { p0 - across, p1 - across, p1 + across, p0 + across };
                        FillPolygon(draw, quad, QuadTriangles, ScorchFill);
                    }
                }
                foreach (var piece in pieces)
                {
                    // ⭐ the plan is CUT at PlanCutHeight over the floor: a piece that lies in a breach open at that height (the strip under or over a hole) is not drawn,
                    //   so the breach reads as a gap in the wall line — the drawing convention (a window's sill and head pieces, undamaged, are drawn as before)
                    float along = Vector2.Dot(Centroid(piece.Footprint) - panel.A, dir);
                    if (damage.Opens(pi, along, panel.BaseZ + PlanCutHeight)) continue;
                    EmitPrism(draw, piece);
                }
            }
            foreach (int b in damage.CollapsedBuildings)
            {
                if ((uint)b >= (uint)world.Buildings.Count || !Wanted(b)) continue;
                mark?.Invoke(b);
                foreach (var r in BuildingDamageTable.PiecesOf(world, b))   // ⭐ CE-3438 — the mound clipped to land
                {
                FillPolygon(draw, r.Footprint, r.Triangles, RubbleFill);
                Outline2(draw, r.Footprint, RubbleOutline, LineStyle.Dashed, 2f);
                var c = Centroid(r.Footprint);
                if (!string.IsNullOrEmpty(world.Buildings[b].Name)) draw.DrawText(c.X, c.Y, new Fdp.Core.FixedString32($"{world.Buildings[b].Name} rubble"), LabelColor, layer: TerrainLayer);   // ⭐ O-4 — Name, not the stable-key Label; empty ⇒ no text
                }
            }
        }

        // ⭐ Stage 1 — an enterable building is named once, with its storeys (its walls and floors are drawn above).
        for (int bi = 0; bi < world.Buildings.Count; bi++)
        {
            var b = world.Buildings[bi];
            if (b.Solid || !Wanted(bi) || (damage != null && damage.Collapsed(bi))) continue;
            mark?.Invoke(bi);
            var c = Centroid(b.Footprint);
            if (!string.IsNullOrEmpty(b.Name)) draw.DrawText(c.X, c.Y, new Fdp.Core.FixedString32($"{b.Name} {b.Storeys}F"), LabelColor, layer: TerrainLayer);   // ⭐ O-4 — Name, not the stable-key Label; empty ⇒ no text
        }
    }

    private static void EmitPrism(IDebugDrawBuilder draw, TerrainPrism p)
    {
        if (Fdp.Toolkit.Terrain.TerrainWorldMesh.IsVolumeEffect(p)) return;   // ⭐ CE-1165 — a gas / smoke cloud is drawn by its own layer
        if (p.Kind == TerrainPrismKind.Tree)
        {
            // ⭐ T-3 (CE-4430) — a lone tree is its CANOPY seen from above (a green disc, ~2.4 m), under the trunk's own dot — the mockup's orchard / hedgerow-tree look; a 0.3 m trunk alone was a 2-px speck at plan scales
            var c = Centroid(p.Footprint);
            var disc = new Vector2[CanopySides];
            for (int k = 0; k < disc.Length; k++) disc[k] = c + new Vector2(MathF.Cos(k * MathF.Tau / CanopySides), MathF.Sin(k * MathF.Tau / CanopySides)) * CanopyRadius;
            FillPolygon(draw, disc, CanopyTriangles, CanopyFill);
        }
        // ⭐ Stage 1 — a wall/fence piece is coloured by its MATERIAL (the "materials" layer of
        //   DESIGN_Terrain_Combat_Tuning.md §5); fences are dashed. Openings are gaps because a panel's pieces leave them.
        var fill = p.Kind == TerrainPrismKind.Wall ? MaterialColor(p.Material?.Name) : p.Kind == TerrainPrismKind.Building ? BuildingFill : HeightColor(p.Height);   // ⭐ CE-6515 S-4 — buildings: the mockup's red
        FillPolygon(draw, p.Footprint, p.Triangles, fill);
        bool fence = p.Material?.Name?.StartsWith("fence", StringComparison.Ordinal) == true || p.Material?.Name == "hedge";
        // ⭐ CE-1021 — a wall is thinner than a pixel at most zooms, so its FILL vanishes and only the outline shows: the outline
        //   is drawn in the wall's own (slightly darker) colour and thicker, so a thin wall reads as a coloured line, never black.
        bool wall = p.Kind == TerrainPrismKind.Wall;
        Outline2(draw, p.Footprint, wall ? WallEdge(fill) : p.Kind == TerrainPrismKind.Building ? BuildingFill : Outline, fence ? LineStyle.Dashed : LineStyle.Solid,
                 wall ? WallEdgePixels : 1.5f);
        // ⭐ CE-6515 S-5 — and none on a building (its height / storeys: "{h}m {n}F"): the contour lines carry the map's only height text. A building's NAME label (rubble, storeys of a named house) stays.
    }

    /// <summary>⭐ Stage 1 — wall/fence fill by material (unknown or none = the old wall grey).</summary>
    public static Rgba32 MaterialColor(string? material) => material switch
    {
        "brick"             => new Rgba32(160, 70, 50, 230),
        "fence-wood"        => new Rgba32(170, 130, 80, 230),
        "fence-chainlink"   => new Rgba32(170, 170, 170, 160),
        "fence-metal-sheet" => new Rgba32(90, 110, 140, 230),
        "hedge"             => new Rgba32(50, 130, 60, 200),
        "glass"             => new Rgba32(140, 210, 230, 160),
        _                   => WallFill,
    };

    /// <summary>⭐ CE-1021 — a wall's outline width in screen pixels: it is what remains visible of a sub-pixel wall.</summary>
    public const float WallEdgePixels = 2.5f;

    /// <summary>⭐ CE-1021 — a wall's outline: its fill, a little darker and opaque (never the near-black building outline).</summary>
    public static Rgba32 WallEdge(Rgba32 fill) => new((byte)(fill.R * 0.8f), (byte)(fill.G * 0.8f), (byte)(fill.B * 0.8f), 255);

    /// <summary>Building fill shaded by height: low = sand, mid = orange, tall = brick, tower = dark red.</summary>
    public static Rgba32 HeightColor(float height) => height switch
    {
        < 5f  => new Rgba32(225, 205, 160, 220),
        < 15f => new Rgba32(225, 160, 90, 220),
        < 30f => new Rgba32(180, 95, 60, 220),
        _     => new Rgba32(120, 40, 40, 230),
    };

    private static void FillPolygon(IDebugDrawBuilder draw, IReadOnlyList<Vector2> poly, int[] tris, Rgba32 fill)
    {
        for (int t = 0; t + 2 < tris.Length; t += 3)
            draw.DrawFilledTriangle(poly[tris[t]], poly[tris[t + 1]], poly[tris[t + 2]], fill, TerrainLayer);
    }

    private static void Outline2(IDebugDrawBuilder draw, IReadOnlyList<Vector2> poly, Rgba32 color, LineStyle style, float pixels = 1.5f)
    {
        for (int i = 0; i < poly.Count; i++)
        {
            var a = poly[i];
            var b = poly[(i + 1) % poly.Count];
            draw.DrawLine(new Vector3(a, 0f), new Vector3(b, 0f), color, pixels, SizeMode.ScreenPixels,
                layer: TerrainLayer, style: style);
        }
    }

    private static Vector2 Centroid(IReadOnlyList<Vector2> poly)
    {
        var sum = Vector2.Zero;
        foreach (var p in poly) sum += p;
        return poly.Count == 0 ? sum : sum / poly.Count;
    }
}
