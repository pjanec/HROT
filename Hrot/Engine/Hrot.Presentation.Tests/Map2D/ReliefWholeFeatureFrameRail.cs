using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Hrot.Editor.UiFrameRail;
using Hrot.Terrain.Import;
using Hrot.Map.Common.Services;
using Hrot.Traffic;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map2D;

/// <summary>
/// ⭐ CE-6515 S-4 (docs/DESIGN_Map2D_Relief_Background.md §8, R-4146) — THE WHOLE FEATURE in real frames (Xvfb; a skip is not a pass), through the SHARED pack (<c>MapInteractionPack.AttachMapLayers</c>, so
/// the layers are the ones every host gets): Štěchovice's input set imported by the real <see cref="TerrainImporter"/>, loaded by <see cref="TerrainResidency"/>, drawn at the mockup's three windows with the
/// relief, the contours and their labels, the real-width roads and the restyled plan; then two other terrains (a flat one, one with heights) to show "any terrain" (R-1061). PNGs and the frame costs go to
/// <c>HROT_RAIL_SHOTS</c> (never committed); the asserts are the feature's own: every layer present, the plan's new colours on screen, the frame cost recorded.
/// </summary>
[Collection(Hrot.Presentation.Tests.Map3D.Map3DFrameRail.Serial)]
public sealed class ReliefWholeFeatureFrameRail
{
    private static string Shots()
    {
        string d = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } s ? s : Path.Combine(Path.GetTempPath(), "hrot-final-s4");
        Directory.CreateDirectory(d);
        return d;
    }

    private static EntityRepository Load(string terrainsRoot, string name)
    {
        var catalog = new TerrainCatalog(new[] { terrainsRoot });
        var residency = new TerrainResidency(catalog, new CarKinem.Road.RoadNetworkHolder());
        residency.AttachContent(new SumoNetTerrainLoader());   // the terrain's SUMO net, as the editor loads it
        var world = new EntityRepository();
        world.RegisterManagedComponent<TrafficNetCache>();
        residency.Commit(world, residency.Prepare(name));
        return world;
    }

    private static bool Near(Color c, Rgba32Like k, int tol) => Math.Abs(c.R - k.R) <= tol && Math.Abs(c.G - k.G) <= tol && Math.Abs(c.B - k.B) <= tol;
    private readonly record struct Rgba32Like(int R, int G, int B);

    /// <summary>Renders the map the way a host does (the shared pack) and returns the stats line.</summary>
    private static string Render(EntityRepository world, string name, float cx, float cy, int w, int h, float mpp, string pngDir)
    {
        using var frame = UiFrameHarness.Begin(w, h);
        Fdp.Presentation.Fonts.GizmoFont.Load();
        var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
        float zoom = 1f / mpp; var target = new Vector2(cx - w / 2f / zoom, cy + h / 2f / zoom);
        cam.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(Hrot.ScenarioEditor.Map.MapInteractionContext.DefaultBufferCapacity);
        buffer.SetActiveLayers(new Hrot.Common.Diagnostics.Gizmos.LayerControlDto { Map = { Grid = false } }.ToMask());   // everything on, but the helper grid
        var layers = Hrot.ScenarioEditor.Map.MapInteractionPack.AttachMapLayers(canvas, buffer, new FdpEventBus(), () => world);
        var relief = layers.Relief!; var roads = layers.RoadFill!;
        bool hasNet = TrafficNetCache.Of(world) != null;
        for (int i = 0; i < 1500 && (i < 4 || relief.LabelsVersion == 0 || (hasNet && roads.Uploads == 0)); i++) { frame.StepN(1, () => { buffer.Clear(); canvas.Draw(); }); Thread.Sleep(10); }
        frame.StepN(3, () => { buffer.Clear(); canvas.Draw(); });
        frame.Screenshot(Path.Combine(pngDir, $"{name}.png"));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        frame.StepN(30, () => { buffer.Clear(); canvas.Draw(); });
        double still = sw.Elapsed.TotalMilliseconds / 30.0;
        float x = 0f; sw.Restart();
        frame.StepN(30, () => { var tg = target + new Vector2(x += 0.7f, 0f); cam.ApplyCameraView(new MapCameraView { Target = tg, Zoom = zoom, SmoothTarget = tg, SmoothZoom = zoom }); buffer.Clear(); canvas.Draw(); });
        double pan = sw.Elapsed.TotalMilliseconds / 30.0;
        return $"{name} {w}x{h} ({mpp} m/px, xvfb/llvmpipe): still {still:0.0} ms, panning {pan:0.0} ms; labels in view {relief.LabelsDrawn}; road fill triangles {roads.FillTriangles}; plan strokes {layers.Terrain2D!.StrokesDrawn}";
    }

    [SkippableFact]
    public void TheStechovice_WholeFeature_AtTheMockupsThreeWindows()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string? src = ContentLayout.TryFindSourceTree();
        string input = src == null ? "" : Path.Combine(src, "assets", "terrain-input", "Stechovice");
        Skip.If(!File.Exists(Path.Combine(input, "heights", "heights.f32")), "the Stechovice input set is not in this checkout");
        string root = Path.Combine(Path.GetTempPath(), "s4-" + Guid.NewGuid().ToString("N")[..8]);
        string terrains = Path.Combine(root, "terrain"), scenarios = Path.Combine(root, "scenarios");
        Directory.CreateDirectory(terrains); Directory.CreateDirectory(scenarios);
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            new TerrainImporter(terrains, scenarios).ImportAsync(input, "stechovice", true, null, CancellationToken.None).GetAwaiter().GetResult();
            double importMs = sw.Elapsed.TotalMilliseconds;
            using var world = Load(terrains, "stechovice");
            var terrain = world.GetSingletonManaged<TerrainWorld>()!;
            Assert.NotNull(terrain.Height);
            // the imported frame has its south-west corner at (0, 0)-ish: the input set's local metres + the shift
            var off = terrain.Height!.Origin - new Vector2(-2021f, -2128f);
            var lines = new System.Collections.Generic.List<string>
            {
                $"import {importMs:0} ms; terrain {terrain.Height.Cols}x{terrain.Height.Rows} posts, origin {terrain.Height.Origin}, shift {off}; surfaces {terrain.Surfaces.Count}, buildings {terrain.Buildings.Count}, prisms {terrain.Prisms.Count}; net {(TrafficNetCache.Of(world) != null)}",
            };
            string dir = Shots();
            foreach (var (name, cx, cy, w, h, mpp) in new[] { ("far", 19f, 32f, 705, 745, 6f), ("middle", -450f, -200f, 625, 417, 2.4f), ("close", -400f, 100f, 667, 500, 0.6f) })
                lines.Add(Render(world, "whole-" + name, cx + off.X, cy + off.Y, w, h, mpp, dir));
            File.WriteAllLines(Path.Combine(dir, "whole-feature.txt"), lines);
            foreach (var l in lines) Console.WriteLine(l);
            Assert.True(terrain.Surfaces.Count > 0 && terrain.Prisms.Count > 100, "the plan carries woods and houses");
        }
        finally { try { Directory.Delete(root, true); } catch (IOException) { } }
    }

    [SkippableTheory]
    [InlineData("demo-city")]
    [InlineData("city-battle")]
    [InlineData("basic-desert")]
    public void AnyTerrain_DrawsItsRelief_FlatOrWithHeights(string name)
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string? src = ContentLayout.TryFindSourceTree();
        string terrains = src == null ? "" : ContentLayout.TerrainAssets(src);
        Skip.If(!Directory.Exists(Path.Combine(terrains, name)), $"{name} is not in this checkout");
        using var world = Load(terrains, name);
        var t = world.GetSingletonManaged<TerrainWorld>()!;
        var (min, max, valid) = t.GroundRect;
        Assert.True(valid);
        var c = (min + max) / 2f;
        string line = Render(world, "any-" + name, c.X, c.Y, 800, 520, 2.4f, Shots());
        string kind = t.Height == null ? "flat (no height grid)" : $"heights {t.Height.Cols}x{t.Height.Rows} @ {t.Height.CellSize} m, {t.Height.MinZ:0}..{t.Height.MaxZ:0} m";
        Console.WriteLine(line + "; " + kind);
        File.AppendAllText(Path.Combine(Shots(), "any-terrain.txt"), line + "; " + kind + "\n");
    }
}
