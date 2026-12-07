// CE-6515 — map2d-sandbox: draw the 2-D map's ground layers (relief, roads, plan, labels) for a terrain FOLDER, at fixed windows, to PNGs.
// Usage: map2d-sandbox <out-dir> [--terrains <root>] [--name <terrain>] [--import <input-set-dir>] [--window name,cx,cy,w,h,mpp]... [--crop name,x,y,w,h,scale]...
//   --import imports the input set into <root>/<name> ONCE (skipped when that folder exists). Defaults: Štěchovice into the scratch cache, the mockup's three windows.
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Common.Services;
using Hrot.Terrain.Import;
using Hrot.Traffic;
using Raylib_cs;

static class Program
{
    static int Main(string[] args)
    {
        var inv = CultureInfo.InvariantCulture;
        string outDir = args.Length > 0 && !args[0].StartsWith("--") ? args[0] : "map2d-out";
        string root = Arg(args, "--terrains") ?? Path.Combine(Path.GetTempPath(), "map2d-sandbox", "terrain");
        string name = Arg(args, "--name") ?? "stechovice";
        string? input = Arg(args, "--import");
        Directory.CreateDirectory(outDir); Directory.CreateDirectory(root);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        if (input != null && !Directory.Exists(Path.Combine(root, name)))
        {
            string scen = Path.Combine(Path.GetDirectoryName(root)!, "scenarios"); Directory.CreateDirectory(scen);
            new TerrainImporter(root, scen).ImportAsync(input, name, true, null, CancellationToken.None).GetAwaiter().GetResult();
            Console.WriteLine($"imported {name} in {sw.ElapsedMilliseconds} ms (once; cached in {root})");
        }
        sw.Restart();
        var catalog = new TerrainCatalog(new[] { root });
        var residency = new TerrainResidency(catalog, new CarKinem.Road.RoadNetworkHolder());
        residency.AttachContent(new SumoNetTerrainLoader());
        using var world = new EntityRepository();
        world.RegisterManagedComponent<TrafficNetCache>();
        residency.Commit(world, residency.Prepare(name));
        var terrain = world.GetSingletonManaged<TerrainWorld>()!;
        Console.WriteLine($"loaded {name} in {sw.ElapsedMilliseconds} ms; buildings {terrain.Buildings.Count}, net {TrafficNetCache.Of(world) != null}");

        // windows: the mockup's three (Štěchovice scenario coordinates, shifted to the imported frame) unless given
        var off = terrain.Height != null && name == "stechovice" ? terrain.Height.Origin - new Vector2(-2021f, -2128f) : Vector2.Zero;
        var windows = new List<(string N, float Cx, float Cy, int W, int H, float Mpp)>();
        foreach (var w in Args(args, "--window")) { var p = w.Split(','); windows.Add((p[0], F(p[1]) + off.X, F(p[2]) + off.Y, (int)F(p[3]), (int)F(p[4]), F(p[5]))); }
        if (windows.Count == 0)
            foreach (var (n, cx, cy, w, h, mpp) in new[] { ("far", 19f, 32f, 705, 745, 6f), ("middle", -450f, -200f, 625, 417, 2.4f), ("close", -400f, 100f, 667, 500, 0.6f) })
                windows.Add((n, cx + off.X, cy + off.Y, w, h, mpp));
        var crops = Args(args, "--crop").Select(c => c.Split(',')).ToList();

        foreach (var win in windows)
        {
            sw.Restart();
            string png = Path.Combine(outDir, $"{win.N}.png");
            Render(world, win.Cx, win.Cy, win.W, win.H, win.Mpp, png);
            Console.WriteLine($"{win.N}: {win.W}x{win.H} @ {win.Mpp.ToString(inv)} m/px in {sw.ElapsedMilliseconds} ms -> {png}");
            foreach (var c in crops.Where(c => c[0] == win.N))
            {
                var img = Raylib.LoadImage(png);
                Raylib.ImageCrop(ref img, new Rectangle(F(c[1]), F(c[2]), F(c[3]), F(c[4])));
                int s = (int)F(c[5]); Raylib.ImageResizeNN(ref img, img.Width * s, img.Height * s);
                string cp = Path.Combine(outDir, $"{win.N}-crop-{c[1]}-{c[2]}.png");
                Raylib.ExportImage(img, cp); Raylib.UnloadImage(img);
                Console.WriteLine($"  crop -> {cp}");
            }
        }
        return 0;
    }

    static void Render(EntityRepository world, float cx, float cy, int w, int h, float mpp, string png)
    {
        using var frame = UiFrameHarness.Begin(w, h);
        Fdp.Presentation.Fonts.GizmoFont.Load();
        var canvas = new MapCanvas(input: null); var cam = new MapCamera(); canvas.Camera = cam;
        float zoom = 1f / mpp; var target = new Vector2(cx - w / 2f / zoom, cy + h / 2f / zoom);
        cam.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(Hrot.ScenarioEditor.Map.MapInteractionContext.DefaultBufferCapacity);
        buffer.SetActiveLayers(new Hrot.Common.Diagnostics.Gizmos.LayerControlDto { Map = { Grid = false } }.ToMask());
        var layers = Hrot.ScenarioEditor.Map.MapInteractionPack.AttachMapLayers(canvas, buffer, new FdpEventBus(), () => world);
        foreach (var l in canvas.Layers.Where(l => l.GetType().Name == "EmptyScenarioHintLayer").ToList()) canvas.RemoveLayer(l);   // the editor's prompt, not the map
        var relief = layers.Relief!; var roads = layers.RoadFill!;
        bool hasNet = TrafficNetCache.Of(world) != null;
        for (int i = 0; i < 1500 && (i < 4 || relief.LabelsVersion == 0 || (hasNet && roads.Uploads == 0)); i++) { frame.StepN(1, () => { buffer.Clear(); canvas.Draw(); }); Thread.Sleep(5); }
        frame.StepN(3, () => { buffer.Clear(); canvas.Draw(); });
        frame.Screenshot(png);
    }

    static string? Arg(string[] a, string k) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
    static IEnumerable<string> Args(string[] a, string k) { for (int i = 0; i + 1 < a.Length; i++) if (a[i] == k) yield return a[i + 1]; }
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
}
