using System.Numerics;
using System.Reflection;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Blueprints.Partitioning;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Systems;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.AI.Behaviors.Devices.DriverControls;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Definitions.Behavior;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ CE-4748 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §21; R-4138 / R-4146) — THE REAL FRAME of the driver controls' HUD, one per mockup panel
/// (<c>docs/designs/devices/mockups/devices-hud-driver.svg</c> 22 driving in D · 23 engine off · 24 reversing, braking, the horn held): the production projector run
/// by the production gizmo system into a map buffer, drawn by the 3-D map's gizmo layer BOUND to the device, over the test town. Each frame is measured where the
/// mockup puts each element (the canvas fit: 1280 × 800 ⇒ the 1280 × 720 canvas at y + 40; the mockup's 640 × 360 frame × 2). PNGs to <c>HROT_RAIL_SHOTS</c> as
/// <c>driver-&lt;n&gt;-*.png</c>; SKIPS without a display: <c>xvfb-run -a dotnet test … --filter FullyQualifiedName~DriverControlsHudFrameRail</c>.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class DriverControlsHudFrameRail
{
    private const int NetId = 4747, W = 1280, H = 800;
    private const float K = DriverControlsHudGizmo.K, Top = (H - ViewCanvas.Height) / 2f;

    private static Vector2 At(float mx, float my) => new(mx * K, Top + my * K);

    private static (int n, Vector2 centre) Count(Image image, Vector2 c, float rx, float ry, Func<Color, bool> match)
    {
        int n = 0; var lo = new Vector2(float.MaxValue); var hi = new Vector2(float.MinValue);
        for (int y = Math.Max(0, (int)(c.Y - ry)); y < Math.Min(H, (int)(c.Y + ry)); y++)
            for (int x = Math.Max(0, (int)(c.X - rx)); x < Math.Min(W, (int)(c.X + rx)); x++)
                if (match(Raylib.GetImageColor(image, x, y))) { n++; var v = new Vector2(x, y); lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
        return (n, n > 0 ? (lo + hi) * 0.5f : Vector2.Zero);
    }

    private static bool Gold(Color c) => c.R > 200 && c.G > 170 && c.B < 90;
    private static bool Green(Color c) => c.G > 170 && c.R < 140 && c.B < 140;
    private static bool Red(Color c) => c.R > 190 && c.G < 110 && c.B < 110;
    private static bool Blue(Color c) => c.B > 140 && c.R < 90 && c.G > 80 && c.G < 130;

    [SkippableFact]
    public void CE4748_TheRealFrame_OfEachDriverMockupPanel_PutsEachElementAtTheMockupsAnchor()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        var query = WorldQuery.Of(world)!;

        using var frame = UiFrameHarness.Begin(W, H);
        LitShader.Reset();
        var fontBefore = GizmoMap.Presentation.DebugPrimitiveRenderer2D.TextFont;
        Fdp.Presentation.Fonts.GizmoFont.Load();
        try
        {
            var canvas = new MapCanvas(input: null);
            var two = new MapCamera();
            canvas.Camera = two;
            var terrainLayer = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
            canvas.AddLayer(terrainLayer);
            var buffer = new DebugPrimitiveBuffer(8192);
            var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new FdpEventBus()) { CurrentCamera = () => canvas.Camera, BoundSource = NetId };
            canvas.AddLayer(gizmos);
            var sw = new MapViewSwitch(canvas, two);
            sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
            sw.Set(true, animate: false);
            frame.Step(canvas.Draw);
            Map3DFrameRail.StepUntil(frame, canvas, () => terrainLayer.TriangleCount > 1000);
            var spot = Map3DFrameRail.FindOpenGround(terrain, query);
            float ground = query.GroundHeightAt(spot.X, spot.Y);
            sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 1.7f), 45f, 0f, -0.02f);   // the driver's eye (context)

            foreach (var reg in new Action[] { () => world.RegisterComponent<BehaviorState>(), () => world.RegisterComponent<DeviceInfo>(), () => world.RegisterComponent<PossessedBy>(),
                                               () => world.RegisterComponent<NetworkIdentity>(), () => world.RegisterComponent<SimTransform>(), () => world.RegisterComponent<DriveControl>(),
                                               () => world.RegisterComponent<IsEmbarkedTag>(), () => world.RegisterComponent<SimVelocity>() })
                try { reg(); } catch (InvalidOperationException) { }   // already registered by the town
            world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());   // the real type 650: labels, key boxes

            var vehicle = world.CreateEntity();
            world.AddComponent(vehicle, new SimVelocity { Linear = new Vector3(0f, 42f / 3.6f, 0f) });
            var device = world.CreateEntity();
            world.AddComponent(device, new BehaviorState());
            world.SetAuthority<BehaviorState>(device, true);
            world.AddComponent(device, new DeviceInfo { DeviceType = 650, Behavior = new FixedString64(BehaviorNames.DeviceDriverControls) });
            world.AddComponent(device, new NetworkIdentity { Value = NetId });
            world.AddComponent(device, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 1 });
            world.AddComponent(device, new SimTransform { Position = new Vector3(spot.X, spot.Y, ground + 1.7f), Rotation = Quaternion.Identity });
            world.AddComponent(device, new IsEmbarkedTag { VehicleEntity = vehicle, Seat = 6 });
            world.AddComponent(device, new DriveControl());
            var registry = new StatelessGizmoRegistry();
            registry.Register(new DriverControlsHudGizmo(), typeof(DriverControlsHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!.RequiredComponents);
            var system = new StatelessGizmoSystem(registry, buffer);

            Image Render(string name, DriveControl dc, float kmh)
            {
                world.SetComponent(device, dc);
                world.SetComponent(vehicle, new SimVelocity { Linear = new Vector3(0f, kmh / 3.6f, 0f) });
                world.SetSingleton(new GlobalTime { FrameNumber = 0, DeltaTime = 1f / 60f, TotalTime = 100 });
                buffer.EndFrame(0f);
                system.Execute(world, 0f);
                frame.Step(canvas.Draw);
                frame.Step(canvas.Draw);
                string png = Path.Combine(shots, $"driver-{name}.png");
                frame.Screenshot(png);
                Assert.True(gizmos.ScreenPass.Drawn > 30, $"{name}: the bound view's screen pass drew the HUD ({gizmos.ScreenPass.Drawn} primitives)");
                Assert.Equal(0, gizmos.ScreenPass.Skipped);
                return Raylib.LoadImage(png);
            }

            // the mockup's anchors (its 640 × 360 frame)
            var engineValue = At(100 + 10, 70 - 5);
            var lightsValue = At(100 + 10, 89 - 5);
            var speed = At(600 - 50, 78 - 9);
            var throttle = At(40 + 45, 238 + 4);
            var brake = At(40 + 60, 262 + 4);
            var gearD = At(40 + 12, 296 + 11);
            var gearR = At(40 + 28 + 12, 296 + 11);
            var chipRow = At(500, 307);

            // ── 22 · driving in D, engine and lights on, throttle 60 %, 42 km/h ──
            var img = Render("22-driving", new DriveControl { Throttle = 0.6f, Steer = 0.25f, Gear = 0, Engine = 1, Lights = 1, Operated = 1 }, 42f);
            try
            {
                Assert.True(Count(img, engineValue, 14, 8, Green).n > 40, "ENGINE ON in green");
                Assert.True(Count(img, lightsValue, 14, 8, Gold).n > 40, "LIGHTS ON in gold");
                Assert.True(Count(img, speed, 55, 14, Gold).n > 200, "the speed in gold, top-right");
                Assert.True(Count(img, throttle, 45, 4, Green).n > 120, "the throttle bar's green fill");
                Assert.True(Count(img, brake, 60, 4, Red).n < 10, "no brake");
                Assert.True(Count(img, gearD, 11, 10, Gold).n > 150, "D lit gold");
                Assert.True(Count(img, chipRow, 120, 12, Blue).n > 300, "ENGINE and LIGHTS chips lit");
            }
            finally { Raylib.UnloadImage(img); }

            // ── 23 · engine off: the throttle grey, no gear lit, 0 km/h ──
            img = Render("23-engine-off", new DriveControl { Throttle = 0.5f, Gear = 0, Engine = 0, Operated = 1 }, 0f);
            try
            {
                Assert.True(Count(img, engineValue, 14, 8, Green).n < 10, "ENGINE no longer green");
                Assert.True(Count(img, throttle, 45, 4, Green).n < 10, "the throttle bar not green");
                Assert.True(Count(img, gearD, 11, 10, Gold).n < 20, "no gear lit");
                Assert.True(Count(img, chipRow, 120, 12, Blue).n < 100, "no chip lit");
            }
            finally { Raylib.UnloadImage(img); }

            // ── 24 · reversing: R, braking 80 %, the horn held ──
            img = Render("24-reversing", new DriveControl { Brake = 0.8f, Steer = -0.4f, Gear = -1, Engine = 1, Horn = 1, Operated = 1 }, 6f);
            try
            {
                Assert.True(Count(img, brake, 60, 4, Red).n > 150, "the brake bar's red fill");
                Assert.True(Count(img, gearR, 11, 10, Gold).n > 150, "R lit gold");
                Assert.True(Count(img, gearD, 11, 10, Gold).n < 20, "D not lit");
            }
            finally { Raylib.UnloadImage(img); }
        }
        finally { GizmoMap.Presentation.DebugPrimitiveRenderer2D.TextFont = fontBefore; }
    }
}
