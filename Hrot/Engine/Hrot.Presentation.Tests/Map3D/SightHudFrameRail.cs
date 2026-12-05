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
using Fdp.Toolkit.Combat.Components;
using Hrot.Editor.UiFrameRail;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ B-5 (CE-4786; DESIGN_Simulated_Devices §3v-B S8-3, R-4138 / R-4146) — THE REAL FRAME of the weapon sight's HUD, one per mockup panel (<c>mockups/devices-hud-weapon-sight.svg</c> 34 IRON · 35 SCOPE): the production projector run by the production gizmo system
/// into a map buffer, drawn by the 3-D map's gizmo layer BOUND to the weapon (its screen pass), over the test town (1280 × 800 ⇒ the 1280 × 720 canvas at y + 40; the mockup's 640 × 360 × 2). PNGs to <c>HROT_RAIL_SHOTS</c> as <c>sight-&lt;n&gt;-*.png</c>;
/// SKIPS without a display: <c>xvfb-run -a dotnet test … --filter FullyQualifiedName~SightHudFrameRail</c>.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class SightHudFrameRail
{
    private const int NetId = 5151, W = 1280, H = 800;
    private const float K = WeaponSightHudProjector.K, Top = (H - ViewCanvas.Height) / 2f;

    private static Vector2 At(float mx, float my) => new(mx * K, Top + my * K);

    private static int Count(Image image, Vector2 c, float rx, float ry, Func<Color, bool> match)
    {
        int n = 0;
        for (int y = Math.Max(0, (int)(c.Y - ry)); y < Math.Min(H, (int)(c.Y + ry)); y++)
            for (int x = Math.Max(0, (int)(c.X - rx)); x < Math.Min(W, (int)(c.X + rx)); x++)
                if (match(Raylib.GetImageColor(image, x, y))) n++;
        return n;
    }

    private static bool Gold(Color c) => c.R > 200 && c.G > 170 && c.B < 90;
    private static bool Dark(Color c) => c.R < 60 && c.G < 60 && c.B < 60;

    [SkippableFact]
    public void B5_TheRealFrame_OfTheIronAndScopePanels_PutsEachElementAtTheMockupsAnchor()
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
            sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 1.7f), 45f, 0f, -0.02f);

            if (!world.IsComponentTypeRegistered<PossessedBy>()) world.RegisterComponent<PossessedBy>();
            if (!world.IsComponentTypeRegistered<NetworkIdentity>()) world.RegisterComponent<NetworkIdentity>();
            if (!world.IsComponentTypeRegistered<SimTransform>()) world.RegisterComponent<SimTransform>();
            if (!world.IsComponentTypeRegistered<WeaponState>()) world.RegisterComponent<WeaponState>();
            if (!world.IsComponentTypeRegistered<TkbIdentity>()) world.RegisterComponent<TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var iron = new Fdp.Interfaces.TkbTemplate("Iron rifle", 4801);
            iron.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms, TurretIndex = -1 } } });
            var scoped = new Fdp.Interfaces.TkbTemplate("Scoped rifle", 4802);
            scoped.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms, TurretIndex = -1, ScopeMagnification = 4f, ScopeFovDegrees = 8f } } });
            db.Register(iron); db.Register(scoped);
            world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var man = world.CreateEntity();
            world.AddComponent(man, new SimTransform { Position = new Vector3(spot.X, spot.Y, ground + 1.7f), Rotation = Quaternion.Identity });
            world.AddComponent(man, new NetworkIdentity { Value = NetId });
            world.AddComponent(man, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Fps, Epoch = 1 });
            world.AddComponent(man, new WeaponState { Ammo = 37, MaxAmmo = 90, MagazineRounds = 12, MagazineSize = 30 });
            world.AddComponent(man, new TkbIdentity { TkbType = (TkbTypeId)4801 });
            var registry = new StatelessGizmoRegistry();
            registry.Register(new WeaponSightHudProjector(), typeof(WeaponSightHudProjector).GetCustomAttribute<GizmoProjectorAttribute>()!.RequiredComponents);
            var system = new StatelessGizmoSystem(registry, buffer);

            Image Render(string name, long type)
            {
                world.SetComponent(man, new TkbIdentity { TkbType = (TkbTypeId)type });
                world.SetSingleton(new GlobalTime { FrameNumber = 0, DeltaTime = 1f / 60f, TotalTime = 100 });
                buffer.EndFrame(0f);
                system.Execute(world, 0f);
                frame.Step(canvas.Draw);
                frame.Step(canvas.Draw);
                string png = Path.Combine(shots, $"sight-{name}.png");
                frame.Screenshot(png);
                Assert.True(gizmos.ScreenPass.Drawn > 8, $"{name}: the bound view's screen pass drew the HUD ({gizmos.ScreenPass.Drawn} primitives)");
                Assert.Equal(0, gizmos.ScreenPass.Skipped);
                return Raylib.LoadImage(png);
            }

            // ── 34 · IRON: the dark aperture ring round the centre, the front post under it, the gold source label top right, RDS gold bottom right ──
            var centre = At(320, 180);
            var img = Render("34-iron", 4801);
            try
            {
                Assert.True(Count(img, centre + new Vector2(0, -70 * K), 30, 12, Dark) > 200, "the rear aperture's ring, dark, above the centre");
                Assert.True(Count(img, centre + new Vector2(0, 60 * K), 6, 40, Dark) > 150, "the front post, dark, under the centre");
                Assert.True(Count(img, At(500, 46), 90, 10, Gold) > 40, "the source label SIGHT: … IRON in gold, top right");
                Assert.True(Count(img, At(534, 306), 30, 10, Gold) > 10, "RDS in gold, bottom right");
            }
            finally { Raylib.UnloadImage(img); }

            // ── 35 · SCOPE: everything outside the scope's circle black, the duplex crosshair across the centre ──
            img = Render("35-scope", 4802);
            try
            {
                Assert.True(Count(img, At(40, 180), 20, 100, Dark) > 3000, "the scope's black surround, left of the circle");
                Assert.True(Count(img, centre + new Vector2(60 * K, 0), 40, 3, Dark) > 150, "the duplex crosshair's thick right arm");
                Assert.True(Count(img, At(500, 46), 90, 10, Gold) > 40, "the label SCOPE 4x in gold, top right");
            }
            finally { Raylib.UnloadImage(img); }
        }
        finally { GizmoMap.Presentation.DebugPrimitiveRenderer2D.TextFont = fontBefore; }
    }
}
