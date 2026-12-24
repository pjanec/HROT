#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Xunit;

namespace Fdp.Toolkit.Navigation.Tests;

/// <summary>
/// ⭐ <c>CE-5092</c> (sparse terrain B1 ①, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §11.1) — the open-water route: it rounds land, a
/// draught decides the shoals, a clearance erodes the channels, an enclosed goal has no route, the start/goal snap, and the plan is deterministic and
/// allocation-free. The sea is <c>sparse-sea-tiny</c>'s shape (a 4 km sea, an island on the line, a 3 m shoal) at 50 m cells.
/// </summary>
public sealed class WaterRouteTests
{
    // a 4 × 4 km sea, depth 30 m; an island (land) r 250 m at (0, −300); a shoal 3 m deep r 200 m at (0, 700); the coast (land) north of y 1700
    private static float? Sea(float x, float y)
    {
        if (y >= 1700) return null;
        if (MathF.Sqrt(x * x + (y + 300) * (y + 300)) < 250) return null;
        if (MathF.Sqrt(x * x + (y - 700) * (y - 700)) < 200) return 3f;
        return 30f;
    }
    private static WaterGrid Grid(Func<float, float, float?>? depth = null) => WaterGrid.Build(-2000, -2000, 2000, 2000, 50, 10, depth ?? Sea);

    private static bool SegmentStaysOpen(WaterGrid g, Vector2 a, Vector2 b, float draught, float clearance)
    {
        var open = g.OpenMask(draught, clearance);
        int n = (int)MathF.Ceiling(Vector2.Distance(a, b) / 5f);
        for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, i / (float)Math.Max(1, n)); if (!g.CellOf(p.X, p.Y, out int c, out int r) || !open[r * g.Cols + c]) return false; }
        return true;
    }

    [Fact]
    public void CE5092_TheRouteRoundsTheIsland_AndEveryLegStaysOnOpenWater()
    {
        var g = Grid(); var pts = new List<Vector2>(); var s = new WaterRouteScratch();
        Assert.True(WaterRoute.Plan(g, new Vector2(0, -1800), new Vector2(0, 1400), 1.5f, 2.5f, s, pts));
        for (int i = 1; i < pts.Count; i++) Assert.True(SegmentStaysOpen(g, pts[i - 1], pts[i], 1.5f, 2.5f), $"leg {i} crosses closed water");
        float len = 0; for (int i = 1; i < pts.Count; i++) len += Vector2.Distance(pts[i - 1], pts[i]);
        Assert.InRange(len, 3200f, 4200f);   // straight is 3 200 m, through the island
        Assert.True(pts.Count >= 3, "it must turn round the island");
    }

    [Fact]
    public void CE5092_TheDraughtDecidesTheShoal_ASmallCraftCrossesIt_ADeepShipGoesRound()
    {
        var g = Grid(); var s = new WaterRouteScratch();
        bool CrossesShoal(List<Vector2> pts) { for (int i = 1; i < pts.Count; i++) for (int k = 0; k <= 40; k++) { var p = Vector2.Lerp(pts[i - 1], pts[i], k / 40f); if (MathF.Sqrt(p.X * p.X + (p.Y - 700) * (p.Y - 700)) < 150) return true; } return false; }
        var small = new List<Vector2>(); var deep = new List<Vector2>();
        Assert.True(WaterRoute.Plan(g, new Vector2(0, 200), new Vector2(0, 1400), 1.5f, 0f, s, small));
        Assert.True(WaterRoute.Plan(g, new Vector2(0, 200), new Vector2(0, 1400), 11f, 21.5f, s, deep));
        Assert.True(CrossesShoal(small), "a 1.5 m craft crosses a 3 m shoal");
        Assert.False(CrossesShoal(deep), "an 11 m ship never crosses a 3 m shoal");
    }

    [Fact]
    public void CE5092_AnEnclosedGoal_HasNoRoute()
    {
        // a lagoon walled off by land: a ring of land r 400–550 m round (1000, −1000)
        float? Lagoon(float x, float y) { float d = MathF.Sqrt((x - 1000) * (x - 1000) + (y + 1000) * (y + 1000)); return d is > 400 and < 550 ? null : Sea(x, y); }
        var g = Grid(Lagoon); var pts = new List<Vector2>();
        Assert.False(WaterRoute.Plan(g, new Vector2(-1500, -1500), new Vector2(1000, -1000), 1.5f, 0f, new WaterRouteScratch(), pts));
        Assert.Empty(pts);
    }

    [Fact]
    public void CE5092_TheClearanceErodesAChannel_ANarrowGapClosesForAWideHull()
    {
        // a wall of land along x = 0 with a 150 m gap at y 0..150 (three 50 m cells)
        float? Wall(float x, float y) => MathF.Abs(x) < 40 && (y < 0 || y > 150) ? null : 30f;
        var g = Grid(Wall); var s = new WaterRouteScratch(); var pts = new List<Vector2>();
        Assert.True(WaterRoute.Plan(g, new Vector2(-1000, 75), new Vector2(1000, 75), 1.5f, 0f, s, pts), "no clearance: the gap is open");
        Assert.True(WaterRoute.Plan(g, new Vector2(-1000, 75), new Vector2(1000, 75), 1.5f, 25f, s, pts), "one cell of erosion leaves the gap's middle cell");
        Assert.False(WaterRoute.Plan(g, new Vector2(-1000, 75), new Vector2(1000, 75), 1.5f, 80f, s, pts), "two cells of erosion close a three-cell gap");
    }

    [Fact]
    public void CE5092_AStartOnLand_SnapsWithinThreeCells_FartherHasNoRoute()
    {
        var g = Grid(); var s = new WaterRouteScratch(); var pts = new List<Vector2>();
        Assert.True(WaterRoute.Plan(g, new Vector2(0, 1760), new Vector2(0, -1800), 1.5f, 0f, s, pts), "60 m up the beach: snapped");
        Assert.True(pts[0].Y < 1700);
        Assert.False(WaterRoute.Plan(g, new Vector2(0, 1950), new Vector2(0, -1800), 1.5f, 0f, s, pts), "250 m inland: no route");
    }

    [Fact]
    public void CE5092_ThePlanIsDeterministic_AndAllocatesNothingInTheSteadyState()
    {
        var g = Grid(); var s = new WaterRouteScratch(); var a = new List<Vector2>(); var b = new List<Vector2>();
        Assert.True(WaterRoute.Plan(g, new Vector2(-1800, -1800), new Vector2(1500, 1500), 1.5f, 2.5f, s, a));
        for (int i = 0; i < 5; i++) WaterRoute.Plan(g, new Vector2(-1800, -1800), new Vector2(1500, 1500), 1.5f, 2.5f, s, b);
        Assert.Equal(a, b);
        Assert.Equal(a, PlanFresh());
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 50; i++) WaterRoute.Plan(g, new Vector2(-1800, -1800), new Vector2(1500, 1500), 1.5f, 2.5f, s, b);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - a0);

        List<Vector2> PlanFresh() { var p = new List<Vector2>(); WaterRoute.Plan(Grid(), new Vector2(-1800, -1800), new Vector2(1500, 1500), 1.5f, 2.5f, new WaterRouteScratch(), p); return p; }
    }
}
