using System;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Components;
using Hrot.Editor.UiFrameRail;
using Hrot.UI.Common.Map2D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map2D;

/// <summary>
/// ⭐ CE-6515 S-1 (docs/DESIGN_Map2D_Relief_Background.md §10, mockup <c>docs/designs/map/mockups/map2d-relief.svg</c> §8 values) in REAL frames (Xvfb; a skip is not a pass): a synthetic hill
/// (z = 295·exp(−r²/2σ²), 20 m posts) drawn by <see cref="ReliefLayer2D"/> — ① the north-west light: the slope facing it is lighter than the one facing away, flat ground the 0.74 sand;
/// ② contour lines along a transect number 10 / 28 / 58 at the 50 / 20 / 10 m tiers (the zoom decides), each count equal to the levels the ground actually crosses; ③ a terrain with no
/// grid is the flat tint over its rectangle, nothing outside; ④ Relief off ⇒ the frame is the empty map's, Contours off ⇒ no line pixel, shading kept; ⑤ a new grid instance uploads, the same one does not;
/// ⑥ 0 B over 30 steady draws; ⑦ it is registered before the plan, by the shared pack, and is 2-D only.
/// 🔴 Red-proofs (compile): <c>ReliefStyle.MidBelowZoom</c> 1.5 → 3 ⇒ ② and the tier test go red; the shader's <c>contours</c> uniform always 1 (ignoring the switch) ⇒ ④'s Contours-off assert goes red.
/// </summary>
[Collection(Hrot.Presentation.Tests.Map3D.Map3DFrameRail.Serial)]
public sealed class ReliefLayer2DFrameRail
{
    private const int W = 1280, H = 800;
    private const int N = 60; private const float Cell = 20f;           // 60 × 60 posts, 20 m: 1180 m square
    private static readonly Vector2 Origin = new(-590f, -590f);
    private const float Amp = 295f, Sigma = 150f;

    private static TerrainHeightGrid Hill(float lift = 0f)
    {
        var z = new float[N * N];
        for (int r = 0; r < N; r++) for (int c = 0; c < N; c++)
        {
            float x = Origin.X + c * Cell, y = Origin.Y + r * Cell;
            z[r * N + c] = lift + Amp * MathF.Exp(-(x * x + y * y) / (2f * Sigma * Sigma));
        }
        return new TerrainHeightGrid(Origin, Cell, N, N, z);
    }

    private static EntityRepository WorldOf(TerrainHeightGrid? grid)
    {
        var w = new EntityRepository();
        w.RegisterManagedComponent<TerrainWorld>();
        w.SetSingletonManaged(new TerrainWorld { Name = "hill", BoundsMin = Origin, BoundsMax = Origin + new Vector2((N - 1) * Cell), Height = grid });
        return w;
    }

    /// <summary>Renders the map at <paramref name="zoom"/>, centred on the origin: only the relief layer (or none when <paramref name="layer"/> is false).</summary>
    private static Image Render(EntityRepository world, float zoom, bool relief = true, bool contours = true, bool layer = true, string? png = null, Action<ReliefLayer2D>? seen = null, bool labels = false)
    {
        using var frame = UiFrameHarness.Begin(W, H);
        var canvas = new MapCanvas(input: null);
        var cam = new MapCamera();
        canvas.Camera = cam;
        var target = new Vector2(-W / 2f / zoom, H / 2f / zoom);
        cam.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        var l = new ReliefLayer2D(() => world, () => relief, () => contours, () => canvas.Camera);
        l.DrawLabels = labels;
        if (layer) canvas.AddLayer(l);
        for (int i = 0; i < 300 && (i < 3 || (layer && relief && contours && l.LabelsVersion == 0)); i++) { frame.StepN(1, () => canvas.Draw()); System.Threading.Thread.Sleep(5); }
        frame.StepN(3, () => canvas.Draw());
        seen?.Invoke(l);
        if (png != null) frame.Screenshot(png);
        return Raylib.LoadImageFromScreen();
    }

    private static Vector2 Screen(float zoom, float wx, float wy) => new((wx + W / 2f / zoom) * zoom, (H / 2f / zoom - wy) * zoom);

    private static string Shots()
    {
        string d = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } s ? s : Path.Combine(Path.GetTempPath(), "hrot-relief-s1");
        Directory.CreateDirectory(d);
        return d;
    }

    /// <summary>A contour-line pixel: sand has blue/red 0.872 at any shade; the brown line pulls it well below.</summary>
    private static bool IsLine(Color c) => c.R > 0 && c.B / (float)c.R < 0.80f;
    private static int Lum(Color c) => c.R + c.G + c.B;

    /// <summary>The lines along the transect y = 0, inside the terrain: runs of line pixels.</summary>
    private static int LinesAlongTransect(Image im, float zoom)
    {
        float x0 = Screen(zoom, Origin.X, 0).X + 3f, x1 = Screen(zoom, Origin.X + (N - 1) * Cell, 0).X - 3f;
        int y = (int)Screen(zoom, 0, 0).Y, runs = 0; bool inRun = false;
        for (int x = Math.Max(0, (int)x0); x <= Math.Min(W - 1, (int)x1); x++)
        {
            bool line = IsLine(Raylib.GetImageColor(im, x, y));
            if (line && !inRun) runs++;
            inRun = line;
        }
        return runs;
    }

    /// <summary>The levels the real ground crosses along the visible part of the transect (walked at 0.25 m — independent of the shader).</summary>
    private static int LevelsCrossed(TerrainHeightGrid g, float zoom, float interval)
    {
        float xa = Math.Max(Origin.X, -W / 2f / zoom + 1f), xb = Math.Min(Origin.X + (N - 1) * Cell, W / 2f / zoom - 1f);
        int n = 0; long prev = (long)MathF.Floor(g.Sample(xa, 0f) / interval);
        for (float x = xa; x <= xb; x += 0.25f) { long k = (long)MathF.Floor(g.Sample(x, 0f) / interval); if (k != prev) { n += (int)Math.Abs(k - prev); prev = k; } }
        return n;
    }

    [SkippableFact]
    public void TheHillIsLitFromTheNorthWest_TheWestSlopeLighterThanTheEast_FlatGroundTheSandAt074()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var g = Hill(); var world = WorldOf(g);
        using var im = new ImageHolder(Render(world, 1f, contours: false, png: Path.Combine(Shots(), "relief-shading.png")));
        var west = Raylib.GetImageColor(im.Image, (int)Screen(1f, -150f, 0).X, (int)Screen(1f, -150f, 0).Y);   // z rises toward the east: faces west, toward the light
        var east = Raylib.GetImageColor(im.Image, (int)Screen(1f, 150f, 0).X, (int)Screen(1f, 150f, 0).Y);
        Assert.True(Lum(west) > Lum(east) + 120, $"the slope facing the north-west light is lighter ({Lum(west)}) than the one facing away ({Lum(east)})");
        var south = Raylib.GetImageColor(im.Image, (int)Screen(1f, 0f, -150f).X, (int)Screen(1f, 0f, -150f).Y);   // faces south
        var north = Raylib.GetImageColor(im.Image, (int)Screen(1f, 0f, 150f).X, (int)Screen(1f, 0f, 150f).Y);     // faces north, toward the light
        Assert.True(Lum(north) > Lum(south) + 120, "the north-facing slope is lighter than the south-facing one");
        var corner = Raylib.GetImageColor(im.Image, (int)Screen(1f, -570f, -380f).X, (int)Screen(1f, -570f, -380f).Y);   // 3.8 σ out: flat
        Assert.InRange(corner.R, 172, 176); Assert.InRange(corner.G, 167, 171); Assert.InRange(corner.B, 150, 154);        // sand 235·228·205 × 0.74
    }

    [SkippableTheory]
    [InlineData(0.25f, 50f, 10)]
    [InlineData(1.0f, 20f, 28)]
    [InlineData(2.0f, 10f, 58)]
    public void TheContourLines_FollowTheZoomTier_AndEqualTheLevelsTheGroundCrosses(float zoom, float interval, int expectedAtThisTier)
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var g = Hill(); var world = WorldOf(g);
        float used = 0f;
        using var im = new ImageHolder(Render(world, zoom, png: Path.Combine(Shots(), $"relief-contours-{interval:0}m.png"), seen: l => used = l.LastInterval));
        Assert.Equal(interval, used);
        int expected = LevelsCrossed(g, zoom, interval);
        int seen = LinesAlongTransect(im.Image, zoom);
        if (zoom >= 2f) Assert.InRange(expected, expectedAtThisTier - 10, expectedAtThisTier);   // zoom 2 sees 640 m of the 1180: the outer lines are off screen
        else Assert.Equal(expectedAtThisTier, expected);
        Assert.InRange(seen, expected - 2, expected + 2);
    }

    [SkippableFact]
    public void ATerrainWithNoGrid_IsTheFlatTintOverItsRectangle_AndNothingOutside()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var world = WorldOf(null);
        using var with = new ImageHolder(Render(world, 1f, png: Path.Combine(Shots(), "relief-flat.png")));
        using var empty = new ImageHolder(Render(world, 1f, layer: false));
        foreach (var (wx, wy) in new[] { (-500f, -380f), (0f, 0f), (480f, 300f), (-100f, 380f) })
        {
            var p = Screen(1f, wx, wy); var c = Raylib.GetImageColor(with.Image, (int)p.X, (int)p.Y);
            Assert.True(Math.Abs(c.R - 174) <= 2 && Math.Abs(c.G - 169) <= 2 && Math.Abs(c.B - 152) <= 2, $"the flat tint at ({wx},{wy}): {c.R},{c.G},{c.B}");
        }
        foreach (var (wx, wy) in new[] { (-620f, 0f), (625f, 100f), (-615f, 300f), (630f, -300f) })   // outside the −590..590 square, inside the view
        {
            var p = Screen(1f, wx, wy);
            if (p.X < 0 || p.Y < 0 || p.X >= W || p.Y >= H || (Math.Abs(wx) <= 590f && Math.Abs(wy) <= 590f)) continue;
            Assert.Equal(Raylib.GetImageColor(empty.Image, (int)p.X, (int)p.Y), Raylib.GetImageColor(with.Image, (int)p.X, (int)p.Y));
        }
        Assert.Equal(0, LinesAlongTransect(with.Image, 1f));
    }

    [SkippableFact]
    public void ReliefOff_ChangesNoPixel_ContoursOff_LeavesTheShadingAndNoLine()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var g = Hill(); var world = WorldOf(g);
        using var empty = new ImageHolder(Render(world, 1f, layer: false));
        using var off = new ImageHolder(Render(world, 1f, relief: false));
        for (int y = 0; y < H; y += 5) for (int x = 0; x < W; x += 5)
            Assert.Equal(Raylib.GetImageColor(empty.Image, x, y), Raylib.GetImageColor(off.Image, x, y));
        using var shade = new ImageHolder(Render(world, 1f, contours: false));
        using var lines = new ImageHolder(Render(world, 1f, contours: true));
        Assert.Equal(0, LinesAlongTransect(shade.Image, 1f));   // no contour-coloured pixel along the transect …
        int linePixels = 0, shadePixels = 0;
        for (int y = 0; y < H; y += 3) for (int x = 0; x < W; x += 3) { if (IsLine(Raylib.GetImageColor(shade.Image, x, y))) shadePixels++; if (IsLine(Raylib.GetImageColor(lines.Image, x, y))) linePixels++; }
        Assert.Equal(0, shadePixels);                            // … nor anywhere
        Assert.True(linePixels > 200, $"with Contours on the lines are there ({linePixels})");
        var p = Screen(1f, -150f, 0f);   // an ink-free point on the slope reads the same with and without lines: the shading stays
        Assert.True(Lum(Raylib.GetImageColor(shade.Image, (int)p.X, (int)p.Y)) > 200, "the shading is drawn with Contours off");
    }

    [SkippableFact]
    public void ANewGridInstance_Uploads_TheSameOne_DoesNot_AndAThreeDMapNeverDrawsIt()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var g = Hill(); var world = WorldOf(g);
        using var frame = UiFrameHarness.Begin(W, H);
        var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
        cam.ApplyCameraView(new MapCameraView { Target = new Vector2(-640f, 400f), Zoom = 1f, SmoothTarget = new Vector2(-640f, 400f), SmoothZoom = 1f });
        var layer = new ReliefLayer2D(() => world, () => true, () => true, () => canvas.Camera) { DrawLabels = false };
        canvas.AddLayer(layer);
        frame.StepN(5, () => canvas.Draw());
        Assert.True(layer.ShaderWorks);
        Assert.Equal((1, 1), (layer.Builds, layer.Uploads));
        world.SetSingletonManaged(new TerrainWorld { Name = "hill", BoundsMin = Origin, BoundsMax = Origin + new Vector2((N - 1) * Cell), Height = g });   // another world object, the SAME grid
        frame.StepN(3, () => canvas.Draw());
        Assert.Equal((1, 1), (layer.Builds, layer.Uploads));
        var edited = g.Patched(10, 10, 20, 20, (c, r, z) => z + 30f);                                                                                          // a ground edit: a new grid instance
        world.SetSingletonManaged(new TerrainWorld { Name = "hill", BoundsMin = Origin, BoundsMax = Origin + new Vector2((N - 1) * Cell), Height = edited });
        frame.StepN(3, () => canvas.Draw());
        Assert.Equal((2, 2), (layer.Builds, layer.Uploads));
        Assert.Equal(edited[15, 15], layer.Source.Heights[15 * N + 15]);   // the new posts are what the GPU holds
        Assert.False(((IMapLayer)layer).Has3D);                               // the 3-D map draws its own ground (canvas: Is3D && !Has3D ⇒ skipped)
    }

    [SkippableFact]
    public void TheSteadyFrame_AllocatesNothing()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var world = WorldOf(Hill());
        using var frame = UiFrameHarness.Begin(W, H);
        var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
        cam.ApplyCameraView(new MapCameraView { Target = new Vector2(-640f, 400f), Zoom = 1f, SmoothTarget = new Vector2(-640f, 400f), SmoothZoom = 1f });
        var layer = new ReliefLayer2D(() => world, () => true, () => true, () => canvas.Camera) { DrawLabels = false };
        var ctx = new RenderContext { Zoom = 1f, ViewSize = new Vector2(W, H) };
        long bytes = 0; int n = 0;
        frame.StepN(40, () =>
        {
            cam.BeginMode();
            long before = GC.GetAllocatedBytesForCurrentThread();
            layer.Draw(ctx);
            long used = GC.GetAllocatedBytesForCurrentThread() - before;
            cam.EndMode();
            if (n++ >= 10) bytes += used;   // the first frames build and upload
        });
        Assert.Equal(1, layer.CacheRenders);   // a still view rendered the relief once; the 30 steady draws were a blit
        Assert.Equal(0L, bytes);   // ⭐ HOT PATH — 0 B over 30 steady draws (RB-12)
    }

    /// <summary>R-4146 — the real ground: the Štěchovice input set's own 30 m grid drawn at the mockup's three windows (map2d-relief.svg panels 1-3); PNGs to <c>HROT_RAIL_SHOTS</c>.</summary>
    [SkippableFact]
    public void TheStechoviceHeights_DrawAtTheMockupsThreeWindows_WithTheirIntervals()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string? src = Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree();
        string dir = src == null ? "" : Path.Combine(src, "assets", "terrain-input", "Stechovice", "heights");
        Skip.If(!File.Exists(Path.Combine(dir, "heights.f32")), "the Stechovice input set is not in this checkout");
        var raw = File.ReadAllBytes(Path.Combine(dir, "heights.f32"));
        const int cols = 137, rows = 145; var z = new float[cols * rows];
        for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) z[(rows - 1 - r) * cols + c] = BitConverter.ToSingle(raw, (r * cols + c) * 4);   // the file is north-first
        var o = new Vector2(-2021f, -2128f);
        var grid = new TerrainHeightGrid(o, 30f, cols, rows, z);
        var world = new EntityRepository(); world.RegisterManagedComponent<TerrainWorld>();
        world.SetSingletonManaged(new TerrainWorld { Name = "stechovice", BoundsMin = o, BoundsMax = o + new Vector2((cols - 1) * 30f, (rows - 1) * 30f), Height = grid });
        // (centre, size px, metres/px, expected interval)
        foreach (var (name, cx, cy, w, h, mpp, interval) in new[] { ("far", 19f, 32f, 705, 745, 6f, 50f), ("middle", -450f, -200f, 625, 417, 2.4f, 20f), ("close", -400f, 100f, 667, 500, 0.6f, 10f) })
        {
            using var frame = UiFrameHarness.Begin(w, h);
            var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
            float zoom = 1f / mpp; var target = new Vector2(cx - w / 2f / zoom, cy + h / 2f / zoom);
            cam.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
            var layer = new ReliefLayer2D(() => world, () => true, () => true, () => canvas.Camera) { DrawLabels = false };
            canvas.AddLayer(layer);
            frame.StepN(3, () => canvas.Draw());
            frame.Screenshot(Path.Combine(Shots(), $"stechovice-{name}.png"));
            using var im = new ImageHolder(Raylib.LoadImageFromScreen());
            Assert.Equal(interval, layer.LastInterval);
            int lines = 0;
            for (int y = 0; y < h; y += 2) for (int x = 0; x < w; x += 2) if (IsLine(Raylib.GetImageColor(im.Image, x, y))) lines++;
            Assert.True(lines > 100, $"{name}: contour lines drawn ({lines})");
            // frame time (Xvfb = llvmpipe, a CPU rasteriser: an upper bound, not a GPU's number): 60 frames with the relief vs 60 with an empty map, the whole frame (clear, draw, swap)
            var sw = System.Diagnostics.Stopwatch.StartNew(); frame.StepN(60, () => canvas.Draw()); double withMs = sw.Elapsed.TotalMilliseconds / 60.0;
            var empty = new MapCanvas(input: null); empty.Camera = cam;
            sw.Restart(); frame.StepN(60, () => empty.Draw()); double emptyMs = sw.Elapsed.TotalMilliseconds / 60.0;
            string line = $"{name} {w}x{h} (xvfb/llvmpipe): relief frame {withMs:0.00} ms, empty frame {emptyMs:0.00} ms, relief draw ≈ {withMs - emptyMs:0.00} ms";
            Console.WriteLine(line); File.AppendAllText(Path.Combine(Shots(), "frame-time.txt"), line + "\n");
        }
    }

    /// <summary>⭐ Follow-up A (CE-4559, shared <see cref="FrameCache{TKey}"/>): a still view renders the relief ONCE over many frames; a pan, a zoom, a switch or a new grid re-renders;
    /// and the cached frame is the direct frame (within 1 px). 🔴 Red-proof: a key that leaves the camera's Target out ⇒ the pan assert goes red.</summary>
    [SkippableFact]
    public void TheCachedRelief_RendersOnceWhileStill_RerendersOnAPanAZoomASwitch_AndEqualsTheDirectFrame()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var g = Hill(); var world = WorldOf(g);
        using var frame = UiFrameHarness.Begin(W, H);
        var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
        void View(Vector2 centre, float zoom) { var tg = centre + new Vector2(-W / 2f / zoom, H / 2f / zoom); cam.ApplyCameraView(new MapCameraView { Target = tg, Zoom = zoom, SmoothTarget = tg, SmoothZoom = zoom }); }
        bool contours = true;
        var layer = new ReliefLayer2D(() => world, () => true, () => contours, () => canvas.Camera) { DrawLabels = false };
        canvas.AddLayer(layer);
        View(Vector2.Zero, 1f);
        frame.StepN(30, () => canvas.Draw());
        Assert.Equal(1, layer.CacheRenders);                                   // 30 still frames, one render
        frame.Screenshot(Path.Combine(Shots(), "relief-cached.png"));
        using var cached = new ImageHolder(Raylib.LoadImageFromScreen());
        View(new Vector2(40f, 0f), 1f); frame.StepN(3, () => canvas.Draw());
        Assert.Equal(2, layer.CacheRenders);                                   // a pan: once more (then still again)
        View(new Vector2(40f, 0f), 1.2f); frame.StepN(3, () => canvas.Draw());
        Assert.Equal(3, layer.CacheRenders);                                   // a zoom
        contours = false; frame.StepN(3, () => canvas.Draw());
        Assert.Equal(4, layer.CacheRenders);                                   // a switch
        contours = true; View(Vector2.Zero, 1f); frame.StepN(3, () => canvas.Draw());
        Assert.Equal(5, layer.CacheRenders);
        world.SetSingletonManaged(new TerrainWorld { Name = "hill", BoundsMin = Origin, BoundsMax = Origin + new Vector2((N - 1) * Cell), Height = g.Patched(5, 5, 8, 8, (c, r, z) => z + 1f) });
        frame.StepN(3, () => canvas.Draw());
        Assert.Equal(6, layer.CacheRenders);                                   // a new grid instance
        // the direct frame (cache off) — the same view — against the cached one
        layer.UseCache = false; world.SetSingletonManaged(new TerrainWorld { Name = "hill", BoundsMin = Origin, BoundsMax = Origin + new Vector2((N - 1) * Cell), Height = g });
        frame.StepN(3, () => canvas.Draw());
        frame.Screenshot(Path.Combine(Shots(), "relief-direct.png"));
        using var direct = new ImageHolder(Raylib.LoadImageFromScreen());
        Assert.Equal(6, layer.CacheRenders);                                   // the direct path touches no cache
        int bad = 0, total = 0;
        for (int y = 2; y < H - 2; y += 3) for (int x = 2; x < W - 2; x += 3)
        {
            total++; var a = Raylib.GetImageColor(cached.Image, x, y); bool near = false;
            for (int dy = -1; dy <= 1 && !near; dy++) for (int dx = -1; dx <= 1 && !near; dx++)
            { var b = Raylib.GetImageColor(direct.Image, x + dx, y + dy); near = Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) < 24; }
            if (!near) bad++;
        }
        // ⭐ CE-6515 S-5 — the cached frame is antialiased (2 × 2): the contour lines' edge pixels may differ from the direct frame's hard ones — a handful, never a missing or shifted line (≤ 0.1 %)
        Assert.True(bad <= total / 1000, $"the cached frame equals the direct one within 1 px ({bad} of {total} sampled pixels differ)");
    }

    /// <summary>The steady-frame cost (Xvfb = llvmpipe, a CPU rasteriser: an upper bound): a still camera (the cache's blit) vs a panning one (a render every frame) vs the old direct path.</summary>
    [SkippableFact]
    public void TheCache_MakesAStillFrameCheap_Measured()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var world = WorldOf(Hill());
        using var frame = UiFrameHarness.Begin(W, H);
        var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
        void View(Vector2 centre) { var tg = centre + new Vector2(-W / 2f, H / 2f); cam.ApplyCameraView(new MapCameraView { Target = tg, Zoom = 1f, SmoothTarget = tg, SmoothZoom = 1f }); }
        var layer = new ReliefLayer2D(() => world, () => true, () => true, () => canvas.Camera) { DrawLabels = false };
        canvas.AddLayer(layer); View(Vector2.Zero);
        frame.StepN(5, () => canvas.Draw());
        double Time(Action step) { var sw = System.Diagnostics.Stopwatch.StartNew(); frame.StepN(60, step); return sw.Elapsed.TotalMilliseconds / 60.0; }
        double still = Time(() => canvas.Draw());
        float x = 0f; double pan = Time(() => { View(new Vector2(x += 1f, 0f)); canvas.Draw(); });
        layer.UseCache = false; View(Vector2.Zero); double direct = Time(() => canvas.Draw());
        var empty = new MapCanvas(input: null) { Camera = cam }; double none = Time(() => empty.Draw());
        string line = $"{W}x{H} relief, xvfb/llvmpipe: still camera {still:0.00} ms, panning {pan:0.00} ms, direct (no cache) {direct:0.00} ms, empty map {none:0.00} ms";
        Console.WriteLine(line); File.AppendAllText(Path.Combine(Shots(), "frame-time-cache.txt"), line + "\n");
        Assert.True(still < pan, $"a still frame is cheaper than a panning one: {line}");
    }

    /// <summary>⭐ CE-6515 S-3 — THE rail RB-5 names: the line the GPU draws passes under EVERY label anchor (the frame is rendered with the labels off; a contour-coloured pixel lies within 2 px of each
    /// anchor). 🔴 Red-proof: the CPU twin shifted half a post ⇒ the anchors leave the lines ⇒ red.</summary>
    [SkippableTheory]
    [InlineData(0.25f, 0, 1)]
    [InlineData(1.0f, 1, 3)]
    [InlineData(2.0f, 2, 3)]
    public void TheGpuLine_PassesUnderEveryLabelAnchor(float zoom, int tier, int atLeast)
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var g = Hill(); var world = WorldOf(g);
        ContourLabel[] labels = Array.Empty<ContourLabel>();
        using var im = new ImageHolder(Render(world, zoom, png: Path.Combine(Shots(), $"relief-anchors-tier{tier}.png"), seen: l => labels = l.LabelsOf(tier)));
        Assert.NotEmpty(labels);
        int inView = 0, missed = 0;
        foreach (var l in labels)
        {
            var p = Screen(zoom, l.Position.X, l.Position.Y);
            if (p.X < 12 || p.Y < 12 || p.X > W - 12 || p.Y > H - 12) continue;
            inView++;
            bool line = false;
            for (int dy = -2; dy <= 2 && !line; dy++) for (int dx = -2; dx <= 2 && !line; dx++) line = IsLine(Raylib.GetImageColor(im.Image, (int)p.X + dx, (int)p.Y + dy));
            if (!line) missed++;
        }
        Assert.True(inView >= atLeast, $"anti-vacuity: {inView} anchors in view at tier {tier}");
        Assert.Equal(0, missed);
    }

    [SkippableFact]
    public void TheLabels_AreDrawnOnTheIndexLines_OnlyUnderTheContoursSwitch_AndTheTierDecidesTheSet()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var g = Hill(); var world = WorldOf(g);
        static bool Ink(Color c) => Math.Abs(c.R - 95) <= 14 && Math.Abs(c.G - 65) <= 14 && Math.Abs(c.B - 35) <= 14;   // the digits' CORE pixels (antialiased, so fewer than before: 40 is the bar at 4×)
        static int InkIn(Image im) { int n = 0; for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (Ink(Raylib.GetImageColor(im, x, y))) n++; return n; }
        using var font = DefaultFontScope.Take();   // ⭐ CE-6680 — the bar below is measured with the default font; a rail before may have left the app's
        int drawnMid = 0, drawnFar = 0, drawnOff = -1;
        using var on = new ImageHolder(Render(world, 1f, labels: true, png: Path.Combine(Shots(), "relief-labels-mid.png"), seen: l => drawnMid = l.LabelsDrawn));
        using var off = new ImageHolder(Render(world, 1f, contours: false, labels: true, seen: l => drawnOff = l.LabelsDrawn));
        using var far = new ImageHolder(Render(world, 0.25f, labels: true, png: Path.Combine(Shots(), "relief-labels-far.png"), seen: l => drawnFar = l.LabelsDrawn));
        using var near = new ImageHolder(Render(world, 2f, labels: true, png: Path.Combine(Shots(), "relief-labels-near.png")));
        using var plain = new ImageHolder(Render(world, 1f, labels: false));
        Assert.True(drawnMid >= 3, $"the middle tier labels its index lines in view ({drawnMid})");
        Assert.True(InkIn(on.Image) > 40, $"the digits are drawn ({InkIn(on.Image)} ink pixels)");   // ⭐ CE-6515 — at 4× the ink spreads into the edges: fewer exact-colour core pixels (52 measured)
        Assert.Equal(0, InkIn(plain.Image));                       // labels off: none
        Assert.Equal(0, drawnOff); Assert.Equal(0, InkIn(off.Image));   // Contours off ⇒ no labels
        Assert.True(drawnFar >= 1 && drawnFar < drawnMid, $"the far tier shows its own, fewer: far {drawnFar}, middle {drawnMid}");
    }

    [Fact]
    public void ThePackRegistersTheReliefBeforeThePlan_AndTheTwoRowsAreOnByDefault()
    {
        var dto = new Hrot.Common.Diagnostics.Gizmos.LayerControlDto();
        Assert.True(dto.Map.Relief); Assert.True(dto.Map.Contours);
        var mask = dto.ToMask();
        Assert.True(mask.IsSet(DebugTraceLayers.Relief)); Assert.True(mask.IsSet(DebugTraceLayers.Contours));
        Assert.Equal((35, 36), (DebugTraceLayers.Relief, DebugTraceLayers.Contours));
        Assert.True(DebugTraceLayers.Contours < Hrot.Common.Diagnostics.Gizmos.LayerControlDto.FirstUntoggledLayer);
    }

    private sealed class ImageHolder : IDisposable
    {
        public readonly Image Image;
        public ImageHolder(Image image) { Image = image; }
        public void Dispose() => Raylib.UnloadImage(Image);
    }
}
