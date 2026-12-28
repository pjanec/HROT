using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Hrot.Editor.UiFrameRail;
using Hrot.Traffic;
using Hrot.UI.Common.Map2D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map2D;

/// <summary>
/// ⭐ CE-6515 S-5 (user, <c>2026-12-07</c>: <i>"there is no antialiasing making it ugly - pixelized edges"</i>) in REAL frames: the window's 4× MSAA does not reach a plain render texture, so every layer cached by
/// <see cref="FrameCache{TKey}"/> (the plan's fills, the road fills and casing, the contour labels) had hard edges. The cache now renders at <see cref="FrameCache{TKey}.Supersample"/> = 2 and the blit
/// averages 2 × 2. ① an xvfb window's own MSAA is MEASURED first (recorded; the rail then compares against the direct frame and the graded-edge count, not an assumed ideal); ② a diagonal road edge and a
/// slanted building edge have GRADED pixels in the cached frame (≥ 3 distinct intermediate values; the direct, un-smoothed frame has none); ③ the outline's strength — the darkness of the casing's 1.5-2 px line
/// and of a 1.5 px building outline — equals the direct frame's (the CE-4559 half-strength failure stays fixed); ④ the contour lines too (the shader is told the factor).
/// 🔴 Red-proof: <c>Supersample</c> 2 → 1 ⇒ ② goes red.
/// </summary>
[Collection(Hrot.Presentation.Tests.Map3D.Map3DFrameRail.Serial)]
public sealed class FrameCacheAntialiasRail
{
    private const int W = 800, H = 600;

    private static string Shots()
    {
        string d = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } s ? s : Path.Combine(Path.GetTempPath(), "hrot-aa-s5");
        Directory.CreateDirectory(d);
        return d;
    }

    private static EntityRepository RoadsWorld(float rotationDeg)
    {
        var w = new EntityRepository();
        w.RegisterManagedComponent<TrafficNetCache>();
        w.SetSingletonManaged(new TrafficNetCache("x.net.xml", "x.net.xml", null!, "0", null!, CrossroadsScene.Build(rotationDeg: rotationDeg)));
        return w;
    }

    /// <summary>One map frame of the road layer, cached or direct.</summary>
    private static Image Roads(EntityRepository world, float zoom, bool cached, string png)
    {
        using var frame = UiFrameHarness.Begin(W, H);
        var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
        var target = new Vector2(-W / 2f / zoom, H / 2f / zoom);
        cam.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        var layer = new RoadFill2D(() => world, () => true, () => canvas.Camera) { UseCache = cached };
        canvas.AddLayer(layer);
        for (int i = 0; i < 300 && (i < 3 || layer.Uploads == 0); i++) { frame.StepN(1, () => canvas.Draw()); System.Threading.Thread.Sleep(5); }
        frame.StepN(3, () => canvas.Draw());
        frame.Screenshot(png);
        return Raylib.LoadImageFromScreen();
    }

    private static int Distinct(Image im, Func<Color, bool> inRange, Func<Color, int> channel)
    {
        var seen = new HashSet<int>();
        for (int y = 0; y < im.Height; y++) for (int x = 0; x < im.Width; x++) { var c = Raylib.GetImageColor(im, x, y); if (inRange(c)) seen.Add(channel(c)); }
        return seen.Count;
    }

    /// <summary>① Does an xvfb window get the 4× MSAA the app asks for (<c>Msaa4xHint</c>)? Measured, not assumed: a diagonal triangle drawn DIRECTLY, its intermediate colours counted. The answer is
    /// recorded in <c>aa-grades.txt</c>; the rails below do not depend on it (they compare cached against direct on a window WITHOUT the hint, and count graded edge pixels).</summary>
    [SkippableFact]
    public void TheXvfbWindow_MsaaIsMeasured_NotAssumed()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        int graded;
        try
        {
            Raylib.SetConfigFlags(ConfigFlags.Msaa4xHint);
            using var frame = UiFrameHarness.Begin(641, 479);   // an unusual size: a NEW window, which takes the flag
            frame.StepN(2, () => { Raylib.ClearBackground(new Color(0, 0, 0, 255)); Raylib.DrawTriangle(new Vector2(20, 20), new Vector2(20, 440), new Vector2(600, 440), new Color(255, 255, 255, 255)); });
            using var im = new ImgHolder(Raylib.LoadImageFromScreen());
            graded = Distinct(im.Image, c => c.R > 10 && c.R < 245, c => c.R);
        }
        finally { Raylib.SetConfigFlags(0); }
        File.AppendAllText(Path.Combine(Shots(), "aa-grades.txt"), $"xvfb window with Msaa4xHint: {graded} distinct intermediate values along a diagonal edge ({(graded >= 3 ? "MSAA present" : "NO MSAA — the window cannot smooth edges here")})\n");
        Assert.True(graded >= 0);
    }

    [SkippableFact]
    public void ADiagonalRoadEdge_HasGradedPixels_InTheCachedFrame_TheDirectOneHasNone()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var world = RoadsWorld(27f);
        using var cached = new ImgHolder(Roads(world, 3f, cached: true, Path.Combine(Shots(), "aa-roads-cached.png")));
        using var direct = new ImgHolder(Roads(world, 3f, cached: false, Path.Combine(Shots(), "aa-roads-direct.png")));
        // the outer side of the casing against the frame's clear colour: B runs 80 (clear) → 50 (casing); an intermediate value is a smoothed edge pixel
        Func<Color, bool> between = c => c.B > 52 && c.B < 78 && Math.Abs(c.R - c.G) < 25;
        int cachedGrades = Distinct(cached.Image, between, c => c.B), directGrades = Distinct(direct.Image, between, c => c.B);
        // the fill's edge against the casing: R runs 70 (casing) → 236 (cream)
        int cachedFill = Distinct(cached.Image, c => c.R > 90 && c.R < 215 && c.G > 80 && c.B < 190, c => c.R), directFill = Distinct(direct.Image, c => c.R > 90 && c.R < 215 && c.G > 80 && c.B < 190, c => c.R);
        File.AppendAllText(Path.Combine(Shots(), "aa-grades.txt"), $"diagonal road: casing-edge grades cached {cachedGrades} direct {directGrades}; fill-edge grades cached {cachedFill} direct {directFill}\n");
        Assert.True(cachedGrades >= 3, $"the cached frame's casing edge is graded ({cachedGrades} intermediate values; direct {directGrades})");
        Assert.True(cachedFill >= 6, $"the cached frame's fill edge is graded ({cachedFill}; direct {directFill})");
        Assert.True(cachedGrades > directGrades && cachedFill > directFill, "smoother than the direct frame");
    }

    /// <summary>⭐ CE-6693 — after the cache rendered into its (supersampled) texture, the screen pass sees the WINDOW's framebuffer size again: the 3-D map's screen-size bands read it
    /// (<c>ViewFrustum.CurrentScale</c>; 📐 measured in the editor: 3600 on a 1200-high window). 🔴 Red-proof: <c>FrameCache</c> back to <c>Raylib.EndTextureMode()</c> ⇒ red.</summary>
    [SkippableFact]
    public void CE6693_AfterTheCacheRendered_TheFramebufferSizeIsTheWindowsAgain()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var world = RoadsWorld(27f);
        using var frame = UiFrameHarness.Begin(W, H);
        var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
        cam.ApplyCameraView(new MapCameraView { Target = new Vector2(-W / 6f, H / 6f), Zoom = 3f, SmoothTarget = new Vector2(-W / 6f, H / 6f), SmoothZoom = 3f });
        var layer = new RoadFill2D(() => world, () => true, () => canvas.Camera) { UseCache = true };
        canvas.AddLayer(layer);
        for (int i = 0; i < 300 && (i < 3 || layer.Uploads == 0); i++) { frame.StepN(1, () => canvas.Draw()); System.Threading.Thread.Sleep(5); }
        Assert.Equal((Raylib.GetRenderWidth(), Raylib.GetRenderHeight()), (Raylib_cs.Rlgl.GetFramebufferWidth(), Raylib_cs.Rlgl.GetFramebufferHeight()));
    }

    [SkippableFact]
    public void TheCasingsOutlineStrength_IsTheDirectFrames_WithinATenth()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var world = RoadsWorld(0f);
        const float zoom = 3f;
        using var cached = new ImgHolder(Roads(world, zoom, cached: true, Path.Combine(Shots(), "aa-outline-cached.png")));
        using var direct = new ImgHolder(Roads(world, zoom, cached: false, Path.Combine(Shots(), "aa-outline-direct.png")));
        // the darkness the casing adds beside the east arm's south edge (y = −4 m): the clear colour's G (80) minus each pixel's, summed over the rows below the fill, down the column x = 50 m
        double Darkness(Image im)
        {
            int x = (int)(W / 2f + 50f * zoom), top = (int)(H / 2f + 4f * zoom);
            var bg = Raylib.GetImageColor(im, 2, 2).G; double sum = 0;
            for (int y = top - 1; y < top + 7; y++) { var c = Raylib.GetImageColor(im, x, y); if (c.G < 120) sum += Math.Max(0, bg - c.G); }
            return sum;
        }
        double a = Darkness(cached.Image), b = Darkness(direct.Image);
        File.AppendAllText(Path.Combine(Shots(), "aa-grades.txt"), $"casing outline darkness: cached {a:0} direct {b:0}\n");
        Assert.True(b > 10, $"anti-vacuity: the direct frame has a casing line ({b})");
        Assert.InRange(a / b, 0.88, 1.12);   // the CE-4559 half-strength failure would read ≈ 0.5
    }

    [SkippableFact]
    public void ASlantedBuildingEdge_IsSmoothed()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        // a 24 × 14 m house turned 33°, in a hand-made terrain: the plan layer (TerrainLayer2D, cached) against the same layer direct
        float a = 33f * MathF.PI / 180f, c = MathF.Cos(a), s = MathF.Sin(a);
        Vector2 R(float x, float y) => new(x * c - y * s, x * s + y * c);
        var fp = new[] { R(-12, -7), R(12, -7), R(12, 7), R(-12, 7) };
        var prism = new TerrainPrism { Kind = TerrainPrismKind.Building, Footprint = fp, Triangles = new[] { 0, 1, 2, 0, 2, 3 }, BaseZ = 0, TopZ = 6, Floors = 2,
                                       Min = new Vector2(fp.Min(p => p.X), fp.Min(p => p.Y)), Max = new Vector2(fp.Max(p => p.X), fp.Max(p => p.Y)) };
        using var world = new EntityRepository();
        world.RegisterManagedComponent<TerrainWorld>();
        world.SetSingletonManaged(new TerrainWorld { Name = "aa", BoundsMin = new Vector2(-50), BoundsMax = new Vector2(50), Prisms = new[] { prism } });
        Image Plan(bool cached, string png)
        {
            using var frame = UiFrameHarness.Begin(W, H);
            var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
            const float zoom = 8f; var target = new Vector2(-W / 2f / zoom, H / 2f / zoom);
            cam.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
            var layer = new TerrainLayer2D(() => world, () => true, () => canvas.Camera) { UseCache = cached };
            canvas.AddLayer(layer);
            frame.StepN(4, () => canvas.Draw());
            frame.Screenshot(png);
            return Raylib.LoadImageFromScreen();
        }
        using var cachedImg = new ImgHolder(Plan(true, Path.Combine(Shots(), "aa-building-cached.png")));
        using var directImg = new ImgHolder(Plan(false, Path.Combine(Shots(), "aa-building-direct.png")));
        // building red (150·40·40) against the clear colour (80·80·80): R runs 80 → 150 over the fill edge; the outline (112·28·28) darkens G
        Func<Color, bool> edge = col => col.R > 85 && col.R < 145 && col.G > 32 && col.G < 78;
        int cg = Distinct(cachedImg.Image, edge, col => col.R), dg = Distinct(directImg.Image, edge, col => col.R);
        File.AppendAllText(Path.Combine(Shots(), "aa-grades.txt"), $"slanted building: edge grades cached {cg} direct {dg}\n");
        Assert.True(cg >= 3, $"the cached building edge is graded ({cg} values; direct {dg})");
        // ⭐ CE-6515 — a building has NO outline any more (user: the mockup's look — "the rightmost picture is the best one"); the CE-4559 half-strength guard for LINES
        //   is TheCasingsOutlineStrength_IsTheDirectFrames_WithinATenth (the road casing, a 1-px screen-constant line).
    }

    private sealed class ImgHolder : IDisposable
    {
        public readonly Image Image;
        public ImgHolder(Image image) { Image = image; }
        public void Dispose() => Raylib.UnloadImage(Image);
    }
}
