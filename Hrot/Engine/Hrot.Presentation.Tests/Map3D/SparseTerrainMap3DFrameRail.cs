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
    private static readonly object Gate = new();
    private static TerrainWorld? _terrain;

    /// <summary>sparse-land-mini, imported from <c>assets/terrain-input</c> (a navmesh is not needed to draw: no prefill). Cached by the manifest's hash under the temp folder.</summary>
    internal static TerrainWorld? SparseLandMini()
    {
        lock (Gate)
        {
            if (_terrain != null) return _terrain;
            string? src = ContentLayout.TryFindSourceTree();
            string input = src == null ? "" : Path.Combine(src, "assets", "terrain-input", "sparse-land-mini");
            if (!File.Exists(Path.Combine(input, "manifest.json"))) return null;
            string sha = Hrot.Terrain.InputSet.Manifest.Sha256(Path.Combine(input, "manifest.json"))[..12];
            string root = Path.Combine(Path.GetTempPath(), "hrot-sparse-land-mini-" + sha);
            string def = Path.Combine(root, "terrain", "sparse-land-mini", "terrain.json");
            if (!File.Exists(def))
            {
                Directory.CreateDirectory(Path.Combine(root, "terrain")); Directory.CreateDirectory(Path.Combine(root, "scenarios"));
                new TerrainImporter(Path.Combine(root, "terrain"), Path.Combine(root, "scenarios")).ImportAsync(input, "sparse-land-mini", true, null, CancellationToken.None).GetAwaiter().GetResult();
            }
            return _terrain = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "sparse-land-mini");
        }
    }

    private static string Shots() => Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-frames");

    private static Camera3D Cam(Vector3 eye, Vector3 target) => new() { Position = HrotToRaylib.Position(eye), Target = HrotToRaylib.Position(target), Up = Vector3.UnitY, FovY = 55f, Projection = CameraProjection.Perspective };

    private static void Pass(UiFrameSession frame, TerrainLayer3D layer, Camera3D cam) => frame.Step(() =>
    {
        Raylib.ClearBackground(Sky);
        Rlgl.SetClipPlanes(0.1, 6000.0);
        Raylib.BeginMode3D(cam); layer.Draw3D(new RenderContext()); Raylib.EndMode3D();
        Rlgl.SetClipPlanes(0.01, 1000.0);
    });

    private static void Settle(UiFrameSession frame, TerrainLayer3D layer, Camera3D cam)
    {
        IMeshLayer3D mesh = layer;
        mesh.RequestBuild();
        var sw = Stopwatch.StartNew();
        while (!mesh.IsBuilt && sw.Elapsed < TimeSpan.FromSeconds(300)) { mesh.PumpBuild(); Pass(frame, layer, cam); Thread.Sleep(5); }
        Assert.True(mesh.IsBuilt, "the chunk sets' coarse picture is built");
        sw.Restart();
        do { Pass(frame, layer, cam); Thread.Sleep(5); } while (layer.ChunkSets!.Any(s => s.Pending > 0) && sw.Elapsed < TimeSpan.FromSeconds(300));
        for (int i = 0; i < 3; i++) Pass(frame, layer, cam);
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
                for (int y = (int)(image.Height * 0.55f); y < image.Height - 4; y += 6)
                {
                    int sky = 0, firstSky = -1;
                    for (int x = 0; x < image.Width; x++)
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
}
