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
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.AI.Behaviors.Brains;
using Hrot.AI.Behaviors.Devices.DroneStation;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Common.Components;
using Hrot.Map.Definitions.Behavior;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ CE-2513 (DT-3, docs/designs/training/DESIGN_Drone_Operator_Training.md §8 D1, mockup <c>drone-training.svg</c> panel D1; R-4138 / R-4146) — THE REAL FRAME of the drone OSD's training additions: the
/// ROUTE chip (ON ROUTE green / OFF ROUTE n m amber, centred under the heading tape at the mockup's y 64, 104 × 20) and the next-waypoint marker (a gold diamond where the waypoint is in the picture,
/// its name and distance to the right), drawn by the production projector through the 3-D map's gizmo layer bound to the station; and THE BARS BESIDE THE OSD: the indicator column
/// (<c>PlayerHudLayer.DrawIndicatorBars</c>) started where the station puts it measures clear of the OSD's top-left furniture (mode chip, ARMED) and its gimbal column — and the column at its own
/// default top-left would NOT be (the anti-vacuity row). PNGs to <c>HROT_RAIL_SHOTS</c> as <c>drone-osd-d1-*.png</c>; SKIPS without a display: <c>xvfb-run -a dotnet test … --filter FullyQualifiedName~DroneTrainingOsdFrameRail</c>.
/// 🔴 Red-proof (compiles): <c>PossessionStation.IndicatorBarsAt</c> returning null ⇒ the bars rectangle meets the mode chip ⇒ red.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class DroneTrainingOsdFrameRail
{
    private const int NetId = 4343, W = 1280, H = 800;
    private const float K = DroneStationHudGizmo.K, Top = (H - ViewCanvas.Height) / 2f;

    private static Vector2 At(float mx, float my) => new(mx * K, Top + my * K);
    private static bool Green(Color c) => c.G > 170 && c.R < 140 && c.B < 140;
    private static bool Amber(Color c) => c.R > 200 && c.G > 150 && c.G < 210 && c.B < 90;
    private static bool Gold(Color c) => c.R > 200 && c.G > 170 && c.B < 90;

    private static (int n, Vector2 lo, Vector2 hi) Count(Image image, Vector2 centre, float rx, float ry, Func<Color, bool> match)
    {
        int n = 0; var lo = new Vector2(float.MaxValue); var hi = new Vector2(float.MinValue);
        for (int y = Math.Max(0, (int)(centre.Y - ry)); y < Math.Min(H, (int)(centre.Y + ry)); y++)
            for (int x = Math.Max(0, (int)(centre.X - rx)); x < Math.Min(W, (int)(centre.X + rx)); x++)
                if (match(Raylib.GetImageColor(image, x, y))) { n++; var v = new Vector2(x, y); lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
        return (n, lo, hi);
    }

    private static bool Meets(Rectangle a, Rectangle b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    [SkippableFact]
    public void DT3_TheRouteChip_AndTheNextWaypointMarker_AreWhereMockupD1PutsThem_AndTheBarsDoNotCoverTheOsd()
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
            sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 42f), 60f, 0f, -0.5f);

            if (!world.IsComponentTypeRegistered<BehaviorState>()) world.RegisterComponent<BehaviorState>();
            if (!world.IsComponentTypeRegistered<DeviceInfo>()) world.RegisterComponent<DeviceInfo>();
            if (!world.IsComponentTypeRegistered<PossessedBy>()) world.RegisterComponent<PossessedBy>();
            if (!world.IsComponentTypeRegistered<NetworkIdentity>()) world.RegisterComponent<NetworkIdentity>();
            if (!world.IsComponentTypeRegistered<SimTransform>()) world.RegisterComponent<SimTransform>();
            if (!world.IsComponentTypeRegistered<SimVelocity>()) world.RegisterComponent<SimVelocity>();
            if (!world.IsComponentTypeRegistered<DroneLink>()) world.RegisterComponent<DroneLink>();
            if (!world.IsComponentTypeRegistered<DroneBattery>()) world.RegisterComponent<DroneBattery>();
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.MacroOrigin>()) world.RegisterComponent<Fdp.Toolkit.Scenario.MacroOrigin>();
            if (!world.TryGetTable(typeof(RoutePlan), out _)) world.RegisterManagedComponent<RoutePlan>();
            BlueprintTierTable.RegisterAll(world);
            world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());

            var station = world.CreateEntity();
            world.AddComponent(station, new BehaviorState());
            world.SetAuthority<BehaviorState>(station, true);
            world.AddComponent(station, new DeviceInfo { DeviceType = 642, Behavior = new FixedString64(BehaviorNames.DeviceDroneStation) });
            world.AddComponent(station, new NetworkIdentity { Value = NetId });
            world.AddComponent(station, new PossessedBy { StationNodeId = (StationId)5, Mode = PossessionMode.Operated, Epoch = 1 });
            var drone = world.CreateEntity();
            var kit = new Fdp.Toolkit.Scenario.MacroOrigin { Instance = new Fdp.Toolkit.Replication.EntityRef(7) };
            world.AddComponent(drone, kit);
            var route = world.CreateEntity();
            world.AddComponent(route, kit);
            // the route: north from 100 m to 500 m ahead of the spot, the drone flies up it
            world.SetManagedComponent(route, new RoutePlan
            {
                Waypoints = new[] { new RouteWaypoint { Position = new Vector3(spot.X, spot.Y + 100f, ground) }, new RouteWaypoint { Position = new Vector3(spot.X, spot.Y + 420f, ground) },
                                    new RouteWaypoint { Position = new Vector3(spot.X, spot.Y + 700f, ground) } },
            });
            var home = new Vector3(spot.X, spot.Y, ground);
            var registry = new StatelessGizmoRegistry();
            registry.Register(new DroneStationHudGizmo(), typeof(DroneStationHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!.RequiredComponents);
            var system = new StatelessGizmoSystem(registry, buffer);
            void Set<T>(T v) where T : unmanaged { if (world.HasComponent<T>(drone)) world.SetComponent(drone, v); else world.AddComponent(drone, v); }

            Image Render(string name, float east, Action? over = null)
            {
                var at = new Vector3(spot.X + east, spot.Y + 180f, ground + 42f);
                Set(new SimTransform { Position = at, Rotation = WorldRotation.FromHeadingDeg(0f) });
                world.SetAuthority<SimTransform>(drone, true);
                Set(new SimVelocity { Linear = new Vector3(0, 8.4f, 0) });
                Set(new DroneLink { Quality = 1f, Phase = PilotPhase.Manual });
                Set(new DroneBattery { Remaining01 = 0.78f });
                UnitMemory.Ref<RemotePilotState>(world, drone) = new RemotePilotState { Ready = 1, Home = home, Phase = PilotPhase.Manual };
                UnitMemory.Ref<DroneStationState>(world, station) = new DroneStationState
                { Mode = DroneStationMode.Flying, Command = RemoteMode.Fly, CameraPitch = -10f * MathF.PI / 180f, Drone = drone, Power = 1 };
                world.SetSingleton(new GlobalTime { FrameNumber = 100, DeltaTime = 1f / 60f, TotalTime = 100 });
                buffer.EndFrame(0f);
                system.Execute(world, 0f);
                frame.Step(() => { canvas.Draw(); over?.Invoke(); });
                frame.Step(() => { canvas.Draw(); over?.Invoke(); });
                string png = Path.Combine(shots, $"drone-osd-d1-{name}.png");
                frame.Screenshot(png);
                return Raylib.LoadImage(png);
            }

            // ── the chip: ON ROUTE (green), centred at x 320 / y 64–84, 104 wide; the marker over the waypoint's pixel ──
            var on = Render("on-route", 0f);
            try
            {
                var chip = Count(on, At(320, 74), 120, 26, Green);
                Assert.True(chip.n > 250, $"the ON ROUTE chip is drawn in green ({chip.n})");
                Assert.InRange(chip.hi.X - chip.lo.X, 104 * K - 8, 104 * K + 8);          // the mockup's 104 px chip
                Assert.InRange(chip.lo.Y, At(0, 64).Y - 3, At(0, 64).Y + 3);             // its top edge at y 64
                Assert.InRange((chip.lo.X + chip.hi.X) / 2f, At(320, 0).X - 4, At(320, 0).X + 4);   // centred under the heading tape
                // the marker: the waypoint's projection (WP 2 — the nearest segment's end), gold, with its name to the right
                Assert.True(DroneStationHudGizmo.Project(new Vector3(spot.X, spot.Y + 180f, ground + 42f), MathF.PI / 2f, -10f * MathF.PI / 180f, new Vector3(spot.X, spot.Y + 420f, ground), out var c));
                var m = Count(on, new Vector2(c.X, c.Y + Top), 30, 30, Gold);
                Assert.True(m.n > 60, $"the next waypoint's diamond is in the picture, gold ({m.n})");
                var words = Count(on, new Vector2(c.X + 16 * K + 40, c.Y + Top), 60, 26, Gold);
                Assert.True(words.n > 60, $"'WP 2' and its distance, gold, right of the diamond ({words.n})");
            }
            finally { Raylib.UnloadImage(on); }

            // ── OFF ROUTE: amber, the metres in the words ──
            var off = Render("off-route", 25f);
            try
            {
                var chip = Count(off, At(320, 74), 140, 26, Amber);
                Assert.True(chip.n > 250, $"the OFF ROUTE chip is drawn in amber ({chip.n})");
                Assert.True(Count(off, At(320, 74), 140, 26, Green).n < 40, "no green left on the chip");
            }
            finally { Raylib.UnloadImage(off); }

            // ── the bars beside the OSD: measured rectangles ──
            var model = new Hrot.UI.Common.Rules.TrainingHudModel(Array.Empty<Hrot.UI.Common.Rules.ObjectiveLine>(), new[]
            {
                Row("Battery at landing", "71 %", 0.8f), Row("Route kept", "97 %", 0.92f), Row("Link losses", "0", 1f),
            }, false);
            Vector2 view = new(W, H);
            Vector2? placed = PossessionStation.IndicatorBarsAt(world, station, view);
            Assert.NotNull(placed);
            var bare = Render("bars-none", 0f);
            var withBars = Render("bars-under-chip", 0f, () => PlayerHudLayer.DrawIndicatorBars(model, null, placed));
            var atDefault = Render("bars-at-default", 0f, () => PlayerHudLayer.DrawIndicatorBars(model, null));
            try
            {
                var placedRect = Changed(bare, withBars);
                var defaultRect = Changed(bare, atDefault);
                // the OSD's top-left furniture (mode chip + ARMED) and its gimbal column, from the mockup's numbers (canvas px; the 1280 × 800 window puts the canvas at y 40)
                var chipAndArmed = new Rectangle(14 * K, Top + 14 * K, 176 * K, 24 * K);
                var gimbal = new Rectangle(10 * K, Top + 88 * K, 60 * K, 188 * K);
                Assert.True(placedRect.Width > 200 && placedRect.Height > 60, $"the bars column is drawn ({placedRect.Width} × {placedRect.Height})");
                Assert.False(Meets(placedRect, chipAndArmed), $"the bars {Str(placedRect)} do not cover the mode chip / ARMED {Str(chipAndArmed)}");
                Assert.False(Meets(placedRect, gimbal), $"the bars {Str(placedRect)} do not cover the gimbal scale {Str(gimbal)}");
                Assert.True(Meets(defaultRect, chipAndArmed), $"anti-vacuity: at the layer's own top-left {Str(defaultRect)} the column WOULD cover the mode chip {Str(chipAndArmed)}");
            }
            finally { Raylib.UnloadImage(bare); Raylib.UnloadImage(withBars); Raylib.UnloadImage(atDefault); }
        }
        finally { GizmoMap.Presentation.DebugPrimitiveRenderer2D.TextFont = fontBefore; }
    }

    private static string Str(Rectangle r) => $"[x {r.X:0}…{r.X + r.Width:0}, y {r.Y:0}…{r.Y + r.Height:0}]";

    private static Hrot.UI.Common.Rules.StandardLine Row(string title, string value, float fill)
        => new(0, title, value, fill, 0.5f, 0x5BD06A) { Bar = new Hrot.UI.Common.Rules.IndicatorBar(Hrot.UI.Common.Rules.IndicatorIcons.Glyph("route"), 0x4DA3FF, fill, 0x5BD06A, value) };

    /// <summary>The bounding rectangle of the pixels that differ between two frames of the same size (a colour step above the noise).</summary>
    private static Rectangle Changed(Image a, Image b)
    {
        int x0 = W, y0 = H, x1 = -1, y1 = -1;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var p = Raylib.GetImageColor(a, x, y); var q = Raylib.GetImageColor(b, x, y);
                if (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) < 24) continue;
                if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
            }
        return x1 < 0 ? default : new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }
}
