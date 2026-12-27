using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.Editor.UiFrameRail;
using Hrot.Terrain.Import;
using Raylib_cs;
using Xunit;
using Xunit.Abstractions;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ <c>CE-5103</c> (docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §13.1, §8 "Map3D on sparse-land-mini") — a SPARSE terrain in the 3-D map: <c>sparse-land-mini</c>
/// (the committed input set, imported once per machine into the temp folder) draws as THREE chunk sets — the village and the farm at 1 m, the 8 km outer at 20 m — and a
/// camera looking along an inset's edge sees GROUND on every pixel of every row that crosses it: no sky through a crack or a gap between an inset, its collar and the outer.
/// A steady frame allocates nothing. Frames to <c>HROT_RAIL_SHOTS</c> (⛔ never git).
/// 🔴 Red-proof (compiles): the outer's chunks skipping one lattice cell too wide (<c>TerrainWorldMesh.ChunkSets</c>, <c>Ci0 − 1</c>) ⇒ a 20 m gap west of each inset, sky on the rows.
/// <c>xvfb-run -a dotnet test … --filter "FullyQualifiedName~SparseTerrainMap3DFrameRail"</c>
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class SparseTerrainMap3DFrameRail
{
    private readonly ITestOutputHelper _out;
    public SparseTerrainMap3DFrameRail(ITestOutputHelper output) => _out = output;

    private static readonly Color Sky = new(120, 150, 190, 255);
    private static readonly Color Magenta = new(255, 0, 255, 255);
    private static readonly object Gate = new();

    /// <summary>sparse-land-mini, imported from <c>assets/terrain-input</c> (a navmesh is not needed to draw: no prefill). Cached by the manifest's hash under the temp folder.</summary>
    internal static TerrainWorld? SparseLandMini() => Imported("sparse-land-mini");

    private static readonly Dictionary<string, TerrainWorld?> Worlds = new();

    /// <summary>A committed input set, imported once per machine (cached by its manifest's hash under the temp folder) and read once per process.</summary>
    internal static TerrainWorld? Imported(string name)
    {
        lock (Gate)
        {
            if (Worlds.TryGetValue(name, out var known)) return known;
            string? src = ContentLayout.TryFindSourceTree();
            string input = src == null ? "" : Path.Combine(src, "assets", "terrain-input", name);
            if (!File.Exists(Path.Combine(input, "manifest.json"))) return null;
            string sha = Hrot.Terrain.InputSet.Manifest.Sha256(Path.Combine(input, "manifest.json"))[..12];
            string root = Path.Combine(Path.GetTempPath(), $"hrot-{name}-" + sha);
            string def = Path.Combine(root, "terrain", name, "terrain.json");
            if (!File.Exists(def))
            {
                Directory.CreateDirectory(Path.Combine(root, "terrain")); Directory.CreateDirectory(Path.Combine(root, "scenarios"));
                new TerrainImporter(Path.Combine(root, "terrain"), Path.Combine(root, "scenarios")).ImportAsync(input, name, true, null, CancellationToken.None).GetAwaiter().GetResult();
            }
            return Worlds[name] = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), name);
        }
    }

    private static string Shots() => Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-frames");

    private static Camera3D Cam(Vector3 eye, Vector3 target) => new() { Position = HrotToRaylib.Position(eye), Target = HrotToRaylib.Position(target), Up = Vector3.UnitY, FovY = 55f, Projection = CameraProjection.Perspective };

    private static void Pass(UiFrameSession frame, TerrainLayer3D layer, Camera3D cam, Color? clear = null) => frame.Step(() =>
    {
        Raylib.ClearBackground(clear ?? Sky);
        Rlgl.SetClipPlanes(0.1, 6000.0);
        Raylib.BeginMode3D(cam); layer.Draw3D(new RenderContext()); Raylib.EndMode3D();
        Rlgl.SetClipPlanes(0.01, 1000.0);
    });

    private static void Settle(UiFrameSession frame, TerrainLayer3D layer, Camera3D cam, Color? clear = null)
    {
        IMeshLayer3D mesh = layer;
        mesh.RequestBuild();
        var sw = Stopwatch.StartNew();
        while (!mesh.IsBuilt && sw.Elapsed < TimeSpan.FromSeconds(300)) { mesh.PumpBuild(); Pass(frame, layer, cam, clear); Thread.Sleep(5); }
        Assert.True(mesh.IsBuilt, "the chunk sets' coarse picture is built");
        sw.Restart();
        do { Pass(frame, layer, cam, clear); Thread.Sleep(5); } while (layer.ChunkSets!.Any(s => s.Pending > 0) && sw.Elapsed < TimeSpan.FromSeconds(300));
        for (int i = 0; i < 3; i++) Pass(frame, layer, cam, clear);
    }

    [SkippableFact]
    public void CE5103_SparseLandMini_DrawsThreeChunkSets_AndNoSkyAlongARowCrossingAnInsetEdge()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var terrain = SparseLandMini();
        Skip.If(terrain == null, "the sparse-land-mini input set is not in this checkout");
        Assert.Equal(2, terrain!.Insets.Count);   // the village and the farm
        var world = Map3DTests.WorldWith(terrain);
        var layer = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        using var frame = UiFrameHarness.Begin(960, 600);
        LitShader.Reset();

        // a camera on the outer looking ALONG each inset's west edge (north): the edge runs up the screen, so every lower row crosses it
        var cameras = new List<(string Name, Camera3D Cam)>();
        foreach (var inset in terrain.Insets)
        {
            float x = inset.Min.X, y0 = inset.Min.Y + 40f, y1 = (inset.Min.Y + inset.Max.Y) * 0.5f;
            float gz = terrain.GroundHeightAt(x, y0);
            cameras.Add((inset.Name, Cam(new Vector3(x - 25f, y0 - 60f, gz + 45f), new Vector3(x, y1, terrain.GroundHeightAt(x, y1)))));
        }
        // ⭐ ported from zones' rail at the CE-5103 unification: straight down over the first inset's west edge from 3 500 m (coarse levels and the collar)
        {
            var inset = terrain.Insets[0]; var at = new Vector2(inset.Min.X, (inset.Min.Y + inset.Max.Y) * 0.5f); float gz = terrain.GroundHeightAt(at.X, at.Y);
            cameras.Add((inset.Name + "-high", new Camera3D { Position = HrotToRaylib.Position(new Vector3(at, gz + 3500f)), Target = HrotToRaylib.Position(new Vector3(at, gz)),
                Up = new Vector3(0f, 0f, -1f), FovY = 40f, Projection = CameraProjection.Perspective }));
        }

        Settle(frame, layer, cameras[0].Cam);
        Assert.Equal(terrain.Insets.Count + 1, layer.ChunkSets!.Count);   // ⭐ a set per inset, and the outer
        Assert.Equal(3, layer.ChunkSets.Count);
        _out.WriteLine($"sets: {string.Join(" · ", layer.ChunkSets.Select(s => $"{s.Layout.Nx}×{s.Layout.Ny} chunks of {s.Layout.ChunkSize} m, cell {s.Layout.Cell} m, {s.Layout.Levels} levels"))}");

        Directory.CreateDirectory(Shots());
        foreach (var (name, cam) in cameras)
        {
            Settle(frame, layer, cam);
            string png = Path.Combine(Shots(), $"sparse-3d-{name}-edge.png");
            frame.Screenshot(png);
            var image = Raylib.LoadImage(png);
            try
            {
                int rowsChecked = 0;
                // ⭐ CE-5507 (R-5081) — past the OUTER nothing is drawn (the end of the world): judge only the columns whose ground lies inside it. The high camera
                //   (3 500 m, 40°) sees ~2 km either side of the village's west edge — past the outer's east edge at x 4 000, which the old 4 km band painted
                int xEnd = image.Width;
                var outerMax = terrain.Outer!.Max;
                var edgeOnScreen = Raylib.GetWorldToScreenEx(HrotToRaylib.Position(new Vector3(outerMax.X, (terrain.Insets[0].Min.Y + terrain.Insets[0].Max.Y) * 0.5f, terrain.GroundHeightAt(outerMax.X - 1f, terrain.Insets[0].Min.Y))), cam, image.Width, image.Height);
                if (edgeOnScreen.X > 0 && edgeOnScreen.X < image.Width) xEnd = (int)edgeOnScreen.X - 3;
                for (int y = (int)(image.Height * 0.55f); y < image.Height - 4; y += 6)
                {
                    int sky = 0, firstSky = -1;
                    for (int x = 0; x < xEnd; x++)
                    {
                        var c = Raylib.GetImageColor(image, x, y);
                        if (Math.Abs(c.R - Sky.R) + Math.Abs(c.G - Sky.G) + Math.Abs(c.B - Sky.B) <= 6) { sky++; if (firstSky < 0) firstSky = x; }
                    }
                    Assert.True(sky == 0, $"{name}: row {y} crosses the inset's edge and shows SKY on {sky} pixels (first at x {firstSky}) — a gap between the inset, its collar and the outer ({png})");
                    rowsChecked++;
                }
                _out.WriteLine($"{name}: {rowsChecked} rows across the edge, no sky; {layer.TriangleCount:N0} triangles drawn");
            }
            finally { Raylib.UnloadImage(image); }
        }

        // ⭐ 0 B — a steady frame over every set allocates nothing
        long a0 = 0, a1 = 0;
        var still = cameras[0].Cam;
        Settle(frame, layer, still);
        for (int i = 0; i < 10; i++)
            frame.Step(() =>
            {
                Raylib.BeginMode3D(still);
                a0 += GC.GetAllocatedBytesForCurrentThread(); layer.Draw3D(new RenderContext()); a1 += GC.GetAllocatedBytesForCurrentThread();
                Raylib.EndMode3D();
            });
        Assert.All(layer.ChunkSets, s => Assert.Equal(0, s.Pending));
        _out.WriteLine($"steady frame: {a1 - a0} B over 10 frames");
        Assert.Equal(0L, a1 - a0);
    }

    /// <summary>⭐ CE-5103 — a pick finds the ground in EVERY set: down into the village, the farm and the outer (no display needed: the pick grids build on workers).</summary>
    [Fact]
    public void CE5103_APick_HitsTheGround_InEachInset_AndOnTheOuter()
    {
        var terrain = SparseLandMini();
        Skip.If(terrain == null, "the sparse-land-mini input set is not in this checkout");
        var world = Map3DTests.WorldWith(terrain!);
        var picker = new TerrainPicker(() => WorldQuery.RenderGeometryOf(world));
        var points = terrain!.Insets.Select(s => (s.Min + s.Max) * 0.5f + new Vector2(13f, -7f)).Append(new Vector2(terrain.Outer!.Min.X + 900f, terrain.Outer.Min.Y + 700f)).ToList();
        foreach (var p in points)
        {
            float gz = terrain.GroundHeightAt(p.X, p.Y);
            var origin = new Vector3(p, gz + 300f);
            PickResult hit = default; bool ok = false;
            var sw = Stopwatch.StartNew();
            while (!(ok = picker.TryPick(origin, -Vector3.UnitZ, 1000f, out hit)) && sw.Elapsed < TimeSpan.FromSeconds(60)) Thread.Sleep(10);   // the first ray asks for its chunks
            Assert.True(ok, $"a pick at {p} hits the drawn ground");
            Assert.InRange(hit.Point.Z, gz - 0.6f, gz + 0.6f);
            Assert.InRange(TerrainWorldMesh.ChunkSetOf(terrain, p), 0, 2);
        }
        Assert.Equal(3, picker.ChunkSets.Count);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-6646</c> (DESIGN_Sparse_Terrain_Build §13 "water") — the SEA round <c>sparse-sea-mini</c>'s harbour is drawn from every camera: a far oblique view and a close
    /// one over the harbour, and every on-screen point of open sea (deeper than 1 m; its pixel the projection of the water surface) is WATER-coloured, never the seabed.
    /// 📐 Was: the sea is two 10 × 20 km polygons owned by the outer set and filed under ONE 3.2 km chunk each (their box centre, 8 km south of the harbour) ⇒ drawn only
    /// while that chunk was in view; the per-block outer sea (CE-5098) stops at the inset ⇒ inside the harbour the seabed showed from far, and almost always from close.
    /// 🔴 Red-proof (compiles): a water polygon filed whole under its centre's chunk again (<c>TerrainWorldMesh.ChunkSets.File</c>: <c>Water[Of(min, max)]</c> in place of <c>FileWater</c>) ⇒ both cameras red.
    /// </summary>
    [SkippableFact]
    public void CE6646_SparseSeaMini_TheSeaRoundTheHarbour_IsDrawnFromFarAndClose()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var terrain = Imported("sparse-sea-mini");
        Skip.If(terrain == null, "the sparse-sea-mini input set is not in this checkout");
        var harbour = terrain!.Insets[0];
        float cx = (harbour.Min.X + harbour.Max.X) * 0.5f;
        SeaIsDrawn(terrain, "sparse-sea", harbour.Min - new Vector2(3000f), new Vector2(harbour.Max.X + 3000f, harbour.Max.Y), new[]
        {
            ("far", Cam(new Vector3(cx - 900f, harbour.Min.Y - 1800f, 700f), new Vector3(cx, harbour.Min.Y + 250f, 0f))),
            ("close", Cam(new Vector3(cx + 60f, harbour.Min.Y + 60f, 14f), new Vector3(cx - 40f, harbour.Min.Y + 330f, 0f))),
        });
    }

    /// <summary>⭐ CE-6646 — the same on a ONE-GRID terrain (<c>sparse-sea-tiny</c>: a 4 × 3.7 km sea polygon, 10 m posts): a close camera at the shore, far from the
    /// polygon's centre. 📐 The defect is older than CE-5103: every chunked terrain filed a water polygon under its centre's chunk (CE-3423 L-5).</summary>
    [SkippableFact]
    public void CE6646_AOneGridSea_IsDrawnAwayFromItsCentre()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var terrain = Imported("sparse-sea-tiny");
        Skip.If(terrain == null, "the sparse-sea-tiny input set is not in this checkout");
        Assert.Empty(terrain!.Insets.Where(i => !i.Whole));
        var min = terrain.BoundsMin; var max = terrain.BoundsMax;
        SeaIsDrawn(terrain, "sea-tiny", min + new Vector2(150f), max - new Vector2(150f), new[]   // ⚠ off the terrain's edge: a seam to the apron where the sea meets the edge (pre-existing, not this rail's)
        {
            ("close", Cam(new Vector3(max.X - 200f, min.Y + 3500f, 40f), new Vector3(max.X - 260f, min.Y + 3420f, 0f))),
            ("far", Cam(new Vector3(min.X - 300f, max.Y + 300f, 500f), new Vector3((min.X + max.X) * 0.5f, (min.Y + max.Y) * 0.5f, 0f))),
        });
    }

    /// <summary>Deeper than 1 m here and 100 m round (the coarsest drawn level near a shore can lift a coarse cell over the water).</summary>
    private static bool OpenSea(TerrainWorld terrain, float x, float y, float level)
    {
        if (!(terrain.GroundHeightAt(x, y) < level - 1f)) return false;
        for (int i = 0; i < 8; i++)
        {
            float a = i * MathF.PI / 4f;
            if (!(terrain.GroundHeightAt(x + (100f * MathF.Cos(a)), y + (100f * MathF.Sin(a))) < level - 1f)) return false;
        }
        return true;
    }

    private void SeaIsDrawn(TerrainWorld terrain, string tag, Vector2 sampleMin, Vector2 sampleMax, (string Name, Camera3D Cam)[] cameras)
    {
        var water = TerrainWater.Of(terrain);
        foreach (var s in terrain.Surfaces)
            if (s.Type == TerrainSurfaceType.Water) _out.WriteLine($"water polygon {s.WaterKind} level {TerrainWater.LevelOf(terrain, s)}: {s.Min} .. {s.Max}, {s.Polygon.Length} vertices");
        _out.WriteLine($"insets: {string.Join(" · ", terrain.Insets.Select(i => $"{i.Name} {i.Min}..{i.Max}"))}; outer sea level {terrain.Outer?.SeaLevel}");
        var world = Map3DTests.WorldWith(terrain);
        var layer = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        using var frame = UiFrameHarness.Begin(960, 600);
        LitShader.Reset();
        Directory.CreateDirectory(Shots());
        Settle(frame, layer, cameras[0].Cam, Magenta);
        _out.WriteLine($"sets: {string.Join(" · ", layer.ChunkSets!.Select(s => $"{s.Layout.Nx}×{s.Layout.Ny} of {s.Layout.ChunkSize} m"))}");
        float step = MathF.Max(10f, (sampleMax.X - sampleMin.X) / 300f);
        foreach (var (name, cam) in cameras)
        {
            Settle(frame, layer, cam, Magenta);   // ⛔ never the sky's blue: a hole in the water must not read as water
            string png = Path.Combine(Shots(), $"{tag}-{name}.png");
            frame.Screenshot(png);
            var image = Raylib.LoadImage(png);
            try
            {
                int checkedPoints = 0, ground = 0; string first = "";
                var eye = HrotToRaylib.ToHrot(cam.Position); var fwd = HrotToRaylib.ToHrot(cam.Target) - eye;
                for (float y = sampleMin.Y; y <= sampleMax.Y; y += step)
                    for (float x = sampleMin.X; x <= sampleMax.X; x += step)
                    {
                        if (water.At(new Vector2(x, y)) is not { } body) continue;
                        float level = TerrainWater.LevelOf(terrain, body);
                        if (!OpenSea(terrain, x, y, level)) continue;   // open sea only (a shore pixel may be either; a far coarse level rounds the shore)
                        var rel = new Vector3(x, y, level) - eye;
                        if (Vector3.Dot(rel, fwd) <= 0f || rel.Length() > 5500f) continue;
                        if (-rel.Z < 0.05f * new Vector2(rel.X, rel.Y).Length()) continue;   // seen at least 3° down: a grazing point's pixel is the horizon's
                        var sp = Raylib.GetWorldToScreenEx(HrotToRaylib.Position(new Vector3(x, y, level)), cam, image.Width, image.Height);
                        int px = (int)sp.X, py = (int)sp.Y;
                        if (px < 2 || py < 2 || px >= image.Width - 2 || py >= image.Height - 2) continue;
                        var c = Raylib.GetImageColor(image, px, py);
                        checkedPoints++;
                        if (c.B > c.G && c.B > c.R) continue;   // water (TerrainLayer3D.WaterColor, lit)
                        if (ground++ == 0) first = $"({x}, {y}) at pixel ({px}, {py}) is {c.R},{c.G},{c.B}";
                    }
                _out.WriteLine($"{name}: {checkedPoints} open-sea points on screen, {ground} not water (first {first}); {layer.TriangleCount:N0} triangles ({png})");
                Assert.True(checkedPoints > 50, $"{name}: the camera sees the sea ({checkedPoints} points)");
                Assert.True(ground == 0, $"{name}: {ground} of {checkedPoints} open-sea points show the SEABED, not water — the first {first} ({png})");
            }
            finally { Raylib.UnloadImage(image); }
        }
    }
}
