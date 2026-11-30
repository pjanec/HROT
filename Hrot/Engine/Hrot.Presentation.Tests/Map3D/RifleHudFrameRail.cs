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
using Hrot.AI.Behaviors.Devices.Rifle;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Definitions.Behavior;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ SD-S7 R-1 (CE-4783; docs/designs/devices/DESIGN_Simulated_Devices.md §3.13g D-196 / D-197; R-4138 / R-4146) — THE REAL FRAME of the rifle device's HUD, one per mockup
/// panel (<c>mockups/devices-hud-rifle.svg</c> 33 SAFE · 34 SINGLE · 35 AUTO held): the production projector run by the production gizmo system into a map buffer, drawn by the
/// 3-D map's gizmo layer BOUND to the device (its screen pass), over the test town. Each frame is measured where the mockup puts each element (1280 × 800 ⇒ the 1280 × 720 canvas
/// at y + 40; the mockup's 640 × 360 × 2). ⚠ The WEAPON / POINT banner is the STATION's (<c>PossessionStation.DrawWeaponBanner</c>), not this projector's — its rail is
/// <c>PossessionStationTests.SDS7_*</c>. PNGs to <c>HROT_RAIL_SHOTS</c> as <c>rifle-&lt;n&gt;-*.png</c>; SKIPS without a display:
/// <c>xvfb-run -a dotnet test … --filter FullyQualifiedName~RifleHudFrameRail</c>.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class RifleHudFrameRail
{
    private const int NetId = 4646, W = 1280, H = 800;
    private const float K = RifleHudGizmo.K, Top = (H - ViewCanvas.Height) / 2f;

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
    private static bool Amber(Color c) => c.R > 200 && c.G > 150 && c.G < 210 && c.B < 90;
    private static bool White(Color c) => c.R > 225 && c.G > 225 && c.B > 225;
    private static bool Blue(Color c) => c.B > 140 && c.R < 90 && c.G > 80 && c.G < 130;

    [SkippableFact]
    public void SDS7_TheRealFrame_OfEachRifleMockupPanel_PutsEachElementAtTheMockupsAnchor()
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
            sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 1.7f), 45f, 0f, -0.02f);   // the trainee's eye, level (context only)

            if (!world.IsComponentTypeRegistered<BehaviorState>()) world.RegisterComponent<BehaviorState>();
            if (!world.IsComponentTypeRegistered<DeviceInfo>()) world.RegisterComponent<DeviceInfo>();
            if (!world.IsComponentTypeRegistered<PossessedBy>()) world.RegisterComponent<PossessedBy>();
            if (!world.IsComponentTypeRegistered<NetworkIdentity>()) world.RegisterComponent<NetworkIdentity>();
            if (!world.IsComponentTypeRegistered<SimTransform>()) world.RegisterComponent<SimTransform>();
            BlueprintTierTable.RegisterAll(world);
            world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());   // the real type 649: TRIGGER, MODE (Y)

            var device = world.CreateEntity();
            world.AddComponent(device, new BehaviorState());
            world.SetAuthority<BehaviorState>(device, true);
            world.AddComponent(device, new DeviceInfo { DeviceType = 649, Behavior = new FixedString64(BehaviorNames.DeviceRifle) });
            world.AddComponent(device, new NetworkIdentity { Value = NetId });
            world.AddComponent(device, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 1 });
            world.AddComponent(device, new SimTransform { Position = new Vector3(spot.X, spot.Y, ground + 1.7f), Rotation = Quaternion.Identity });
            var registry = new StatelessGizmoRegistry();
            registry.Register(new RifleHudGizmo(), typeof(RifleHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!.RequiredComponents);
            var system = new StatelessGizmoSystem(registry, buffer);

            Image Render(string name, RifleState st)
            {
                UnitMemory.Ref<RifleState>(world, device) = st;
                world.SetSingleton(new GlobalTime { FrameNumber = 0, DeltaTime = 1f / 60f, TotalTime = 100 });
                buffer.EndFrame(0f);
                system.Execute(world, 0f);
                frame.Step(canvas.Draw);
                frame.Step(canvas.Draw);
                string png = Path.Combine(shots, $"rifle-{name}.png");
                frame.Screenshot(png);
                Assert.True(gizmos.ScreenPass.Drawn > 20, $"{name}: the bound view's screen pass drew the HUD ({gizmos.ScreenPass.Drawn} primitives)");
                Assert.Equal(0, gizmos.ScreenPass.Skipped);
                return Raylib.LoadImage(png);
            }

            // the mockup's anchors (its 640 × 360 frame)
            var mode = At(92 + 24, 66 - 5);
            var shotsAt = At(92 + 8, 85 - 5);
            var title = At(40 + 20, 46 - 4);
            var armRight = At(320 + 57, 180);
            var armDown = At(320, 180 + 57);
            var steadyBar = At(93 + 74, 106.5f);
            var chipRow = At(530, 307);

            // ── 33 · SAFE: the crosshair white, MODE amber ──
            var img = Render("33-safe", new RifleState { Mode = RifleModes.Safe });
            try
            {
                Assert.True(Count(img, mode, 24, 9, Amber).n > 60, "SAFE in amber at MODE");
                Assert.True(Count(img, shotsAt, 10, 9, Gold).n > 15, "SHOTS 0 in gold");
                Assert.True(Count(img, title, 24, 7, White).n + Count(img, title, 24, 7, c => c.R > 170 && c.G > 170 && c.B > 180).n > 30, "the title RIFLE");
                Assert.True(Count(img, armRight, 22, 3, White).n > 30, "the crosshair's right arm, white");
                Assert.True(Count(img, armDown, 3, 22, White).n > 30, "the crosshair's lower arm, white");
                Assert.True(Count(img, armRight, 22, 3, Red).n < 5, "no red on SAFE");
                Assert.True(Count(img, chipRow, 90, 12, White).n > 80, "the chips' labels TRIGGER · MODE");
                Assert.True(Count(img, chipRow, 90, 12, Blue).n < 60, "no chip lit");
            }
            finally { Raylib.UnloadImage(img); }

            // ── 34 · SINGLE, 3 shots, steady 0.4 mil: the crosshair red, MODE green ──
            img = Render("34-single", new RifleState { Mode = RifleModes.Single, Shots = 3, Steadiness = 0.4f });
            try
            {
                Assert.True(Count(img, mode, 30, 9, Green).n > 60, "SINGLE in green");
                Assert.True(Count(img, armRight, 22, 3, Red).n > 30, "the crosshair red");
                var bar = Count(img, steadyBar, 152, 5, Green);
                Assert.True(bar.n > 30, $"the STEADY bar, green ({bar.n})");
                Assert.True(bar.centre.X < At(93 + 30, 0).X, "filled 0.4 of 3 mil");
            }
            finally { Raylib.UnloadImage(img); }

            // ── 35 · AUTO, held, 2.6 mil: MODE red, TRIGGER lit, STEADY red ──
            img = Render("35-auto-held", new RifleState { Mode = RifleModes.Auto, Shots = 12, Steadiness = 2.6f, TriggerHeld = 1 });
            try
            {
                Assert.True(Count(img, mode, 24, 9, Red).n > 50, "AUTO in red");
                Assert.True(Count(img, steadyBar, 152, 5, Red).n > 400, "the STEADY bar red, nearly full");
                Assert.True(Count(img, chipRow, 90, 12, Blue).n > 200, "TRIGGER lit");
            }
            finally { Raylib.UnloadImage(img); }
        }
        finally { GizmoMap.Presentation.DebugPrimitiveRenderer2D.TextFont = fontBefore; }
    }
}
