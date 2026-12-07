using System;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Hrot.Editor.UiFrameRail;
using Hrot.Traffic;
using Hrot.UI.Common.Map2D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map2D;

/// <summary>
/// ⭐ CE-6515 S-2 (docs/DESIGN_Map2D_Relief_Background.md RB-7, RB-8; mockup <c>map2d-relief.svg</c> panels 2-3) in REAL frames (Xvfb; a skip is not a pass), on the hand-made crossroads
/// (<see cref="CrossroadsScene"/>: 8 m arms, a junction square, 0.8 m centre paint): ① from 0.4 px/m the carriageway is its real width in pixels (8 m × zoom), the casing is a thin dark line on
/// the OUTER edge only, the junction centre is cream with no line through it; ② below 0.4 px/m nothing is drawn; ③ paint only from 1 px/m; ④ at most three mesh draws a render; ⑤ a still view
/// renders once, one upload per net; ⑥ 0 B over 30 steady draws.
/// 🔴 Red-proofs (compile): <c>RoadFillMinZoom</c> → 0.25 (via <c>RoadFillMaxMetresPerPixel</c> 4) ⇒ ② goes red; the seam rule (see <see cref="RoadMeshBuildTests"/>) ⇒ ① red (a casing line through the junction mouth).
/// </summary>
[Collection(Hrot.Presentation.Tests.Map3D.Map3DFrameRail.Serial)]
public sealed class RoadFill2DFrameRail
{
    private const int W = 800, H = 600;

    private static EntityRepository WorldOf()
    {
        var w = new EntityRepository();
        w.RegisterManagedComponent<TrafficNetCache>();
        w.SetSingletonManaged(new TrafficNetCache("x.net.xml", "x.net.xml", null!, "0", null!, CrossroadsScene.Build()));
        return w;
    }

    private static string Shots()
    {
        string d = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } s ? s : Path.Combine(Path.GetTempPath(), "hrot-roads-s2");
        Directory.CreateDirectory(d);
        return d;
    }

    private static bool Near(Color c, Color k, int tol = 8) => Math.Abs(c.R - k.R) <= tol && Math.Abs(c.G - k.G) <= tol && Math.Abs(c.B - k.B) <= tol;
    private static bool IsCream(Color c) => Near(c, RoadFill2D.Fill);
    // the casing line is antialiased (and 1 px wide far out): any pixel clearly darker than the clear colour (G 80) and not cream — a half-covered casing pixel is G ≈ 70
    private static bool IsCasing(Color c) => c.G <= 74 && c.R < 120 && c.B < 90;
    private static bool Ink(Image im, int x, int y) => !Near(Raylib.GetImageColor(im, x, y), Raylib.GetImageColor(im, 2, 2), 4);   // anything but the frame's own clear colour
    private static Vector2 Screen(float zoom, float wx, float wy) => new(W / 2f + wx * zoom, H / 2f - wy * zoom);

    private static (RoadFill2D Layer, Image Image, Action Dispose) Render(float zoom, bool visible = true, bool withNet = true, string? png = null)
    {
        var world = withNet ? WorldOf() : new EntityRepository();
        var frame = UiFrameHarness.Begin(W, H);
        var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
        var target = new Vector2(-W / 2f / zoom, H / 2f / zoom);
        cam.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        var layer = new RoadFill2D(() => world, () => visible, () => canvas.Camera);
        canvas.AddLayer(layer);
        for (int i = 0; i < 200 && (i < 3 || (withNet && visible && zoom >= RoadFill2D.RoadFillMinZoom && layer.Uploads == 0)); i++) { frame.StepN(1, () => canvas.Draw()); System.Threading.Thread.Sleep(10); }
        frame.StepN(2, () => canvas.Draw());
        if (png != null) frame.Screenshot(png);
        var image = Raylib.LoadImageFromScreen();
        return (layer, image, () => { Raylib.UnloadImage(image); frame.Dispose(); world.Dispose(); });
    }

    [SkippableTheory]
    [InlineData(0.42f)]
    [InlineData(2f)]
    [InlineData(5f)]
    public void FromTwoFifthsOfAPixelPerMetre_TheCarriagewayIsItsRealWidth_TheCasingOnlyOutside_TheJunctionIsOneFill(float zoom)
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (layer, im, dispose) = Render(zoom, png: Path.Combine(Shots(), $"roads-zoom-{zoom:0.0}.png"));
        try
        {
            Assert.True(layer.ShaderWorks);
            // a vertical scan across the east arm at x = 50 m: cream = 8 m × zoom pixels; casing pixels sit just outside on both sides
            int x = (int)Screen(zoom, 50f, 0f).X, cream = 0, casing = 0, outsideStray = 0;
            for (int y = 0; y < H; y++)
            {
                var c = Raylib.GetImageColor(im, x, y);
                if (IsCream(c)) cream++; else if (IsCasing(c)) casing++; else if (Ink(im, x, y)) outsideStray++;
            }
            float paint = zoom >= RoadFill2D.MarkingsMinZoom ? 0.8f * zoom : 0f;   // the centre paint takes its pixels out of the cream
            Assert.InRange(cream, 8 * zoom - paint - 2.5f, 8 * zoom - paint + 2.5f);
            Assert.InRange(casing, 1, 8);                   // a 1.5–2 px line centred on each edge, its inner half under the fill
            Assert.True(outsideStray <= 6, $"nothing else is drawn beside the road ({outsideStray})");
            // the junction: its centre and a row through it off the paint are cream — no casing line across the mouth of an arm
            var centre = Screen(zoom, 0f, 0f);
            Assert.True(IsCream(Raylib.GetImageColor(im, (int)centre.X, (int)centre.Y + 1)), "the junction's centre is fill");
            int bad = 0;
            for (float wx = -12f; wx <= 12f; wx += 0.25f)
            {
                var p = Screen(zoom, wx, 2f);
                if (!IsCream(Raylib.GetImageColor(im, (int)p.X, (int)p.Y))) bad++;
            }
            Assert.Equal(0, bad);                           // a row at y = 2 m through the junction and into both arms: all fill, no casing between arm and junction
            // the outline IS drawn at the outer edge: the dark line just beside the arm's side
            var edge = Screen(zoom, 50f, 4f);
            bool anyCasing = false;
            for (int dy = -4; dy <= 1; dy++) anyCasing |= IsCasing(Raylib.GetImageColor(im, (int)edge.X, (int)edge.Y + dy));
            Assert.True(anyCasing, "the casing sits on the outer edge");
        }
        finally { dispose(); }
    }

    [SkippableTheory]
    [InlineData(0.3f)]
    [InlineData(0.39f)]
    public void BelowTwoFifthsOfAPixelPerMetre_NothingIsDrawn(float zoom)
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (layer, im, dispose) = Render(zoom);
        try
        {
            int ink = 0;
            for (int y = 0; y < H; y += 2) for (int x = 0; x < W; x += 2) { if (Ink(im, x, y)) ink++; }
            Assert.Equal(0, ink);
            Assert.Equal(0, layer.CacheRenders); Assert.Equal(0, layer.Uploads);   // nothing was even built: the symbol draws far out
        }
        finally { dispose(); }
    }

    [SkippableFact]
    public void PaintComesFromOnePixelPerMetre_AtMostThreeMeshDrawsARender()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (fills, imFills, d1) = Render(0.8f);
        int paintAtFills; int draws1 = fills.MeshDraws;
        try { var p = Screen(0.8f, 50f, 0f); paintAtFills = Raylib.GetImageColor(imFills, (int)p.X, (int)p.Y).B; } finally { d1(); }
        var (marks, imMarks, d2) = Render(2f, png: Path.Combine(Shots(), "roads-paint.png"));
        int paintAtMarks = 0; int draws2 = marks.MeshDraws;
        try { var p = Screen(2f, 50f, 0f); for (int dy = -1; dy <= 0; dy++) paintAtMarks = Math.Max(paintAtMarks, Raylib.GetImageColor(imMarks, (int)p.X, (int)p.Y + dy).B); } finally { d2(); }
        Assert.Equal(2, draws1);                                       // casing + fill
        Assert.Equal(3, draws2);                                       // casing + fill + markings
        Assert.True(paintAtFills < 215, $"below 1 px/m the centre is plain fill (blue {paintAtFills}; cream 196)");
        Assert.True(paintAtMarks > 225, $"from 1 px/m the paint is there (blue {paintAtMarks})");
    }

    [SkippableFact]
    public void ASwitchOff_OrNoNet_DrawsNothing()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        foreach (var (visible, net) in new[] { (false, true), (true, false) })
        {
            var (layer, im, dispose) = Render(2f, visible, net);
            try
            {
                int ink = 0;
                for (int y = 0; y < H; y += 2) for (int x = 0; x < W; x += 2) { if (Ink(im, x, y)) ink++; }
                Assert.Equal(0, ink); Assert.Equal(0, layer.CacheRenders);
            }
            finally { dispose(); }
        }
    }

    [SkippableFact]
    public void AStillView_RendersOnce_OneUploadPerNet_AndTheSteadyFrameAllocatesNothing()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var world = WorldOf();
        using var frame = UiFrameHarness.Begin(W, H);
        var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
        var target = new Vector2(-W / 2f / 2f, H / 2f / 2f);
        cam.ApplyCameraView(new MapCameraView { Target = target, Zoom = 2f, SmoothTarget = target, SmoothZoom = 2f });
        var layer = new RoadFill2D(() => world, () => true, () => canvas.Camera);
        canvas.AddLayer(layer);
        for (int i = 0; i < 200 && layer.Uploads == 0; i++) { frame.StepN(1, () => canvas.Draw()); System.Threading.Thread.Sleep(10); }
        frame.StepN(30, () => canvas.Draw());
        Assert.Equal(1, layer.Uploads);
        Assert.Equal(1, layer.CacheRenders);                            // one render over 30 still frames
        Assert.Equal(12, layer.CasingEdges);
        Assert.Equal(2 * 4 + 2, layer.FillTriangles);                   // four arm quads + the junction square
        var ctx = new Fdp.Toolkit.Vis2D.Abstractions.RenderContext { Zoom = 2f, ViewSize = new Vector2(W, H) };
        long bytes = 0; int n = 0;
        frame.StepN(40, () =>
        {
            cam.BeginMode();
            long before = GC.GetAllocatedBytesForCurrentThread();
            layer.Draw(ctx);
            long used = GC.GetAllocatedBytesForCurrentThread() - before;
            cam.EndMode();
            if (n++ >= 10) bytes += used;
        });
        Assert.Equal(1, layer.CacheRenders);
        Assert.Equal(0L, bytes);                                        // ⭐ HOT PATH — 0 B over 30 steady draws
        var t2 = target + new Vector2(5f, 0f);
        cam.ApplyCameraView(new MapCameraView { Target = t2, Zoom = 2f, SmoothTarget = t2, SmoothZoom = 2f });
        frame.StepN(2, () => canvas.Draw());
        Assert.Equal(2, layer.CacheRenders);                            // a pan renders once more
    }

    /// <summary>R-4146 — the real net: Štěchovice's <c>roads.net.xml</c> at the mockup's middle and close windows, with the relief under it (the plan is not restyled yet); PNGs and the counts and frame costs
    /// to <c>HROT_RAIL_SHOTS</c> (<c>roads-s2.txt</c>). Skips when the input set is not in the checkout.</summary>
    [SkippableFact]
    public void TheStechoviceNet_DrawsAtTheMockupsMiddleAndCloseWindows_OverTheRelief()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string? src = Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree();
        string dir = src == null ? "" : Path.Combine(src, "assets", "terrain-input", "Stechovice");
        Skip.If(!File.Exists(Path.Combine(dir, "roads", "roads.net.xml")), "the Stechovice input set is not in this checkout");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var model = Sim.Ingest.NetworkParser.ParseXml(File.ReadAllText(Path.Combine(dir, "roads", "roads.net.xml")));
        double parseMs = sw.Elapsed.TotalMilliseconds; sw.Restart();
        var place = SumoNetPlacement.For(model, new Fdp.Toolkit.Terrain.TerrainSumoNet("roads.net.xml", 0, 0), new Fdp.Modules.Geographic.Transforms.UtmTransform(33, false, 457800.0, 5524400.0));
        var scene = TrafficRoadScene.Build(model, place, Vector2.Zero, Vector2.Zero);
        double sceneMs = sw.Elapsed.TotalMilliseconds; sw.Restart();
        var edges = Hrot.UI.Common.Roads.RoadMeshBuild.BoundaryEdges(scene);
        double edgeMs = sw.Elapsed.TotalMilliseconds;
        var lines = new System.Collections.Generic.List<string>
        {
            $"net: parse {parseMs:0} ms, scene {sceneMs:0} ms, boundary edges {edgeMs:0} ms; road triangles (asphalt+junction) {scene.Meshes.Where(m => Hrot.UI.Common.Roads.RoadMeshBuild.IsSurface(m.Kind)).Sum(m => m.TriangleCount)}, " +
            $"paint triangles {scene.Meshes.Where(m => Hrot.UI.Common.Roads.RoadMeshBuild.IsPaint(m.Kind)).Sum(m => m.TriangleCount)}, casing edges {edges.Length}",
        };
        Console.WriteLine(lines[0]);
        // the heights too, as the relief rail loads them
        byte[] raw = File.ReadAllBytes(Path.Combine(dir, "heights", "heights.f32"));
        const int cols = 137, rows = 145; var z = new float[cols * rows];
        for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) z[(rows - 1 - r) * cols + c] = BitConverter.ToSingle(raw, (r * cols + c) * 4);
        var o = new Vector2(-2021f, -2128f);
        var world = new EntityRepository(); world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>(); world.RegisterManagedComponent<TrafficNetCache>();
        world.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld { Name = "stechovice", BoundsMin = o, BoundsMax = o + new Vector2((cols - 1) * 30f, (rows - 1) * 30f),
                                                                         Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(o, 30f, cols, rows, z) });
        world.SetSingletonManaged(new TrafficNetCache("roads.net.xml", "roads.net.xml", model, "0", place, scene));
        foreach (var (name, cx, cy, w, h, mpp) in new[] { ("middle", -450f, -200f, 625, 417, 2.4f), ("close", -400f, 100f, 667, 500, 0.6f) })
        {
            using var frame = UiFrameHarness.Begin(w, h);
            var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
            float zoom = 1f / mpp; var target = new Vector2(cx - w / 2f / zoom, cy + h / 2f / zoom);
            cam.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
            var relief = new ReliefLayer2D(() => world, () => true, () => true, () => canvas.Camera);   // ⭐ S-3: with its contour labels
            canvas.AddLayer(relief);
            var roads = new RoadFill2D(() => world, () => true, () => canvas.Camera);
            canvas.AddLayer(roads);
            for (int i = 0; i < 3000 && (i < 3 || roads.Uploads == 0); i++) { frame.StepN(1, () => canvas.Draw()); System.Threading.Thread.Sleep(20); }
            frame.StepN(3, () => canvas.Draw());
            Assert.True(roads.BuildFailure == null, "the build failed: " + roads.BuildFailure);
            Assert.True(roads.Uploads == 1, $"{name}: uploads {roads.Uploads}, camera zoom {cam.Zoom}, layer min {roads.MinZoom}, net {(TrafficNetCache.Of(world) != null)}");
            frame.Screenshot(Path.Combine(Shots(), $"stechovice-roads-labels-{name}.png"));
            Assert.Equal(1, roads.Uploads); Assert.True(roads.FillTriangles > 50_000, $"fills {roads.FillTriangles}"); Assert.True(roads.MeshDraws <= 3);
            var t = System.Diagnostics.Stopwatch.StartNew(); frame.StepN(30, () => canvas.Draw()); double still = t.Elapsed.TotalMilliseconds / 30.0;
            float x = 0f; t.Restart(); frame.StepN(30, () => { var tg = target + new Vector2(x += 0.7f, 0f); cam.ApplyCameraView(new MapCameraView { Target = tg, Zoom = zoom, SmoothTarget = tg, SmoothZoom = zoom }); canvas.Draw(); });
            double pan = t.Elapsed.TotalMilliseconds / 30.0;
            lines.Add($"{name} {w}x{h} ({mpp} m/px, xvfb/llvmpipe): still {still:0.0} ms, panning {pan:0.0} ms, labels drawn {relief.LabelsDrawn} of {relief.LabelsOf(0).Length}/{relief.LabelsOf(1).Length}/{relief.LabelsOf(2).Length} (far/mid/near; worker build {relief.LabelBuildMs:0} ms), mesh draws {roads.MeshDraws}, fill triangles {roads.FillTriangles}, casing edges {roads.CasingEdges}, paint triangles {roads.MarkingTriangles}");
        }
        File.WriteAllLines(Path.Combine(Shots(), "roads-s2.txt"), lines);
        foreach (var l in lines) Console.WriteLine(l);
    }
}
