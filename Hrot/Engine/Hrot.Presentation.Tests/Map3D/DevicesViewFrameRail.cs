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
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.AI.Behaviors.Devices.Binoculars;
using Hrot.AI.Behaviors.Devices.Rangefinder;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Definitions.Behavior;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ Simulated devices S1d-3 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10 D-42 / D-75, §3.6 D-38, the Mockups table; R-4138 / R-4146) — THE
/// REAL FRAME of the FPS STATION looking through its devices: a possessed man who operates the binoculars and the rangefinder (their Operated rows); the
/// production projectors run by the production gizmo system into the map's buffer; the station's view cycle binds the map's gizmo layer
/// (<c>PossessionStation.ViewLayer</c>, as the map pack wires it). Panel 1 — bound to the binoculars: the two-eyepiece frame, the mil reticle at the
/// 7× field (and the camera at that field), the zoom list with 7× lit, the name. Panel 6 — switched to the rangefinder: its HUD, the <c>VIEW ▸</c> label
/// with the crosshairs icon in red and the cycle strip (eye · binoculars · rangefinder) with the rangefinder framed; ⭐ SD-S5v — the free cursor over the RANGE
/// chip ⇒ the virtual panel's gold hover frame around it. Each element is measured at the
/// mockup's anchor (the canvas fit: 1280 × 800 ⇒ the canvas at y + 40). PNGs to <c>HROT_RAIL_SHOTS</c> as <c>devices-view-&lt;n&gt;-*.png</c>; SKIPS
/// without a display: <c>xvfb-run -a dotnet test … --filter FullyQualifiedName~DevicesViewFrameRail</c>.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class DevicesViewFrameRail
{
    /// <summary>⭐ SD-S5v — a mouse at a point and nothing pressed (the virtual panel's POINT frame).</summary>
    private sealed class PointInput : Fdp.Toolkit.Vis2D.Abstractions.IInputProvider
    {
        public Vector2 MousePosition { get; set; }
        public Vector2 MouseDelta => Vector2.Zero;
        public float MouseWheelMove => 0f;
        public bool? Locked { get; private set; }
        public bool IsMouseButtonPressed(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsMouseButtonDown(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsMouseButtonReleased(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsKeyPressed(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false;
        public bool IsKeyDown(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false;
        public bool IsKeyReleased(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false;
        public int GetKeyPressed() => 0;
        public bool IsMouseCaptured => false;
        public bool IsKeyboardCaptured => false;
        public void SetCursorLocked(bool locked) => Locked = locked;
    }

    private const int W = 1280, H = 800;
    private const float K = BinocularsHudGizmo.K, Top = (H - ViewCanvas.Height) / 2f;

    private static Vector2 At(float mx, float my) => new(mx * K, Top + my * K);

    private static (int n, Vector2 centre) Count(Image image, float cx, float cy, float rx, float ry, Func<Color, bool> match)
    {
        int n = 0; var lo = new Vector2(float.MaxValue); var hi = new Vector2(float.MinValue);
        for (int y = Math.Max(0, (int)(cy - ry)); y < Math.Min(H, (int)(cy + ry)); y++)
            for (int x = Math.Max(0, (int)(cx - rx)); x < Math.Min(W, (int)(cx + rx)); x++)
                if (match(Raylib.GetImageColor(image, x, y))) { n++; var v = new Vector2(x, y); lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
        return (n, n > 0 ? (lo + hi) * 0.5f : Vector2.Zero);
    }

    private static bool Gold(Color c) => c.R > 200 && c.G > 160 && c.B < 90;
    private static bool White(Color c) => c.R > 225 && c.G > 225 && c.B > 225;
    private static bool Teal(Color c) => c.G > 150 && c.B > 130 && c.R < 120;
    private static bool Red(Color c) => c.R > 190 && c.G < 120 && c.B < 120;
    private static bool Dark(Color c) => c.R < 30 && c.G < 30 && c.B < 30;

    [SkippableFact]
    public void S1d3_TheRealFrame_ThroughTheBinoculars_AndSwitchingToTheRangefinder_PutsEachElementAtTheMockupsAnchor()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        void Reg<T>() where T : unmanaged { if (!world.IsComponentTypeRegistered<T>()) world.RegisterComponent<T>(); }
        Reg<SimTransform>(); Reg<PossessedBy>(); Reg<BehaviorState>(); Reg<DeviceInfo>(); Reg<NetworkIdentity>(); Reg<DevicePose>();
        Reg<Fdp.Toolkit.Combat.Components.Health>(); Reg<Fdp.Toolkit.Combat.Components.WeaponAmmo>();
        BlueprintTierTable.RegisterAll(world);
        if (!world.HasSingleton<GlobalTime>()) world.SetSingleton(new GlobalTime());
        var query = WorldQuery.Of(world)!;
        var spot = Map3DFrameRail.FindOpenGround(terrain, query);
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        world.SetSingletonManaged(map);
        var me = world.CreateEntity();
        var at = new Vector3(spot.X, spot.Y, query.GroundHeightAt(spot.X, spot.Y));
        world.AddComponent(me, new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.05f) });
        world.AddComponent(me, new Fdp.Toolkit.Combat.Components.Health { Current = 90f, Max = 100f });
        world.AddComponent(me, new PossessedBy { StationNodeId = (StationId)0, Mode = PossessionMode.Fps, Epoch = 1 });
        map.Register(1001, me);
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());   // ⭐ SD-S5v — the real types: the chips' hotkeys
        Entity Device(int netId, string behaviour, float fov)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = at + new Vector3(0f, 0f, 1.5f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.05f) });
            world.AddComponent(e, new BehaviorState());
            world.SetAuthority<BehaviorState>(e, true);
            world.AddComponent(e, new DeviceInfo { DeviceType = behaviour == BehaviorNames.DeviceRangefinder ? Hrot.Map.Common.TkbEntityTypes.Device_LaserRangefinder
                                                                                                        : Hrot.Map.Common.TkbEntityTypes.Device_Binoculars, Behavior = new FixedString64(behaviour) });
            world.AddComponent(e, new NetworkIdentity { Value = netId });
            world.AddComponent(e, new PossessedBy { StationNodeId = (StationId)0, Mode = PossessionMode.Operated, Epoch = 1 });
            world.AddComponent(e, new DevicePose { Orientation = Quaternion.Identity, FovDegrees = fov });
            map.Register(netId, e);
            return e;
        }
        var binoculars = Device(7001, BehaviorNames.DeviceBinoculars, BinocularsZoom.FovDegrees(1));
        var rangefinder = Device(7002, BehaviorNames.DeviceRangefinder, RangefinderBehavior.FovDegrees);
        UnitMemory.Ref<BinocularsState>(world, binoculars) = new BinocularsState { Zoom = 1, Ready = 1 };
        UnitMemory.Ref<RangefinderState>(world, rangefinder) = new RangefinderState();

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
            var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new FdpEventBus()) { CurrentCamera = () => canvas.Camera };
            canvas.AddLayer(gizmos);
            var sw = new MapViewSwitch(canvas, two, new MapCamera3D { ViewportOverride = new Vector2(W, H) });
            sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
            var station = new PossessionStation(sw, () => world) { OverShoulder = false, ViewLayer = gizmos };   // as MapInteractionPack wires it
            canvas.AddLayer(station);
            var registry = new StatelessGizmoRegistry();
            registry.Register(new BinocularsHudGizmo(), typeof(BinocularsHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!.RequiredComponents);
            registry.Register(new RangefinderHudGizmo(), typeof(RangefinderHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!.RequiredComponents);
            var system = new StatelessGizmoSystem(registry, buffer);

            station.Update(1f / 30f);
            Assert.True(station.InFps);
            frame.Step(canvas.Draw);
            Map3DFrameRail.StepUntil(frame, canvas, () => terrainLayer.TriangleCount > 1000);

            Image Render(string name)
            {
                buffer.EndFrame(0f);
                system.Execute(world, 0f);
                sw.Camera3D.Update(1f / 30f);
                frame.Step(canvas.Draw);
                frame.Step(canvas.Draw);
                string png = Path.Combine(shots, $"devices-view-{name}.png");
                frame.Screenshot(png);
                return Raylib.LoadImage(png);
            }

            // ── 1 · through the binoculars (the strip gone: its time passed) ──
            station.CycleView(+1);
            Assert.Equal(binoculars, station.BoundDevice);
            Assert.Equal(7001, gizmos.BoundSource);
            station.Update(PossessionStation.SwitchStripSeconds + 0.1f);
            Assert.False(station.Switching);
            var img = Render("1-binoculars");
            try
            {
                Assert.Equal(BinocularsZoom.FovDegrees(1), sw.Camera3D.FovyDegrees, 3);       // the camera at the bound source's field (7×)
                Assert.True(gizmos.ScreenPass.Drawn > 200, $"the bound view drew the binoculars HUD ({gizmos.ScreenPass.Drawn})");
                Assert.True(Dark(Raylib.GetImageColor(img, 30, 400)) && Dark(Raylib.GetImageColor(img, 640, (int)At(0, 8).Y)), "dark outside the eyepieces");
                Assert.False(Dark(Raylib.GetImageColor(img, (int)At(230 - 60, 160).X, (int)At(230 - 60, 160).Y)), "the left eyepiece is clear");
                var step = At(460 - 14 - 10, BinocularsHudGizmo.StepsBaseline + 18 - 5);         // "7×", right-aligned at 446, baseline 150
                var g = Count(img, step.X, step.Y, 40, 22, Gold);
                Assert.True(g.n > 60, $"7× lit in gold ({g.n})");
                Assert.InRange(g.centre.Y, step.Y - 8, step.Y + 8);
                var five = At(446 - 10, BinocularsHudGizmo.StepsBaseline - 4);
                Assert.Equal(0, Count(img, five.X, five.Y, 30, 12, Gold).n);                     // 5× dim
                Assert.True(Count(img, five.X, five.Y, 30, 12, c => c.R > 100 && c.R < 160 && Math.Abs(c.R - c.B) < 20).n > 10, "5× drawn dim, clear of the VIEW label");
                var name = At(230, BinocularsHudGizmo.NameBaseline - 4);
                Assert.True(Count(img, name.X, name.Y, 120, 18, c => c.R > 170 && c.G > 170 && c.B > 175).n > 60, "BINOCULARS bottom-centre");
                float tick = 259f / 2f + 10f * BinocularsHudGizmo.PxPerMil(BinocularsZoom.FovDegrees(1));
                var ten = At(230 + 4, tick);                                                     // the 10-mil tick's right half, under the centre
                Assert.True(Count(img, ten.X, ten.Y, 8, 3, White).n > 4, "the 10-mil tick at the 7× scale");
                var mark = At(460 - 36 + 7, 78 + 8);
                Assert.True(Count(img, mark.X, mark.Y, 24, 24, Teal).n > 40, "the binoculars mark in teal");
            }
            finally { Raylib.UnloadImage(img); }

            // ── 6 · switched to the rangefinder: its HUD, the VIEW label and the strip ──
            station.CycleView(+1);
            Assert.Equal(rangefinder, station.BoundDevice);
            Assert.True(station.Switching);
            img = Render("6-switching");
            try
            {
                Assert.Equal(RangefinderBehavior.FovDegrees, sw.Camera3D.FovyDegrees, 3);
                var lamp = At(460 - 24, 82);
                Assert.True(Count(img, lamp.X, lamp.Y, 14, 14, c => c.R < 60 && c.G < 60).n > 20, "the rangefinder's HUD (its dark lamp)");
                var label = At(460 - 14 - 60, 104);                                              // the label box, right column, under the lamp
                Assert.True(Count(img, label.X, label.Y, 70, 10, White).n > 60, "LASER RANGEFINDER in the label");
                var icon = Count(img, At(460 - 14 - 165, 104).X, At(460 - 14 - 165, 104).Y, 60, 14, Red);
                Assert.True(icon.n > 30, $"the label's crosshairs in red ({icon.n})");
                float sx = 230f - 45f * 3 + 5f;                                                  // the strip (3 sources)
                var framed = Count(img, At(sx + 180 + 43, 141 + 12).X, At(sx + 180 + 43, 141 + 12).Y, 125, 36, c => c.R > 180 && c.G > 180 && c.B > 190 && c.R < 225);
                Assert.True(framed.n > 40, $"the rangefinder framed in the strip ({framed.n})");
                Assert.True(Count(img, At(sx + 90 + 12, 153).X, At(sx + 90 + 12, 153).Y, 22, 22, c => c.G > 100 && c.B > 90 && c.R < 100).n > 20, "the binoculars' icon, teal (dimmed)");
                Assert.True(Count(img, At(sx + 180 + 12, 153).X, At(sx + 180 + 12, 153).Y, 22, 22, Red).n > 20, "the rangefinder's icon, red");
            }
            finally { Raylib.UnloadImage(img); }

            // ── ⭐ SD-S5v (mockup panel 2 / 4) · the VIRTUAL PANEL's hover: the free cursor over the RANGE chip ⇒ the station frames it in gold ──
            var chip = At(RangefinderHudGizmo.ChipX + RangefinderHudGizmo.ChipW / 2f, RangefinderHudGizmo.ChipY + RangefinderHudGizmo.ChipH / 2f);
            var point = new PointInput { MousePosition = chip };
            sw.Camera3D.HandleInput(point);
            Assert.False(point.Locked ?? true);                                                  // POINT: the cursor is free
            img = Render("6-hover");
            try
            {
                var hover = station.LastHover;
                var top = At(RangefinderHudGizmo.ChipX, RangefinderHudGizmo.ChipY);
                Assert.InRange(hover.X, top.X - 0.2f * RangefinderHudGizmo.ChipH * K, top.X - 1f);   // the frame sits just outside the chip
                Assert.InRange(hover.Y, top.Y - 0.2f * RangefinderHudGizmo.ChipH * K, top.Y - 1f);
                var edge = Count(img, chip.X, hover.Y + 1f, RangefinderHudGizmo.ChipW * K / 2f - 6f, 3f, Gold);
                Assert.True(edge.n > 60, $"the gold hover frame along the chip's top ({edge.n})");
                var below = At(RangefinderHudGizmo.ChipX + RangefinderHudGizmo.ChipW / 2f, RangefinderHudGizmo.ChipY + RangefinderHudGizmo.ChipStep);
                Assert.Equal(0, Count(img, below.X, below.Y - 8f, 60f, 3f, Gold).n);             // MODE's chip is not framed
            }
            finally { Raylib.UnloadImage(img); }

            // ⛔ back to the plain eye: no device HUD, no label, the map's field
            station.CycleView(+1);
            Assert.True(station.BoundDevice.IsNull);
            station.Update(PossessionStation.SwitchStripSeconds + 0.1f);
            img = Render("eye");
            try
            {
                Assert.Equal(0, gizmos.ScreenPass.Drawn);
                Assert.Equal(FpsZoom.NormalFovDegrees, sw.Camera3D.FovyDegrees, 3);
            }
            finally { Raylib.UnloadImage(img); }
        }
        finally { GizmoMap.Presentation.DebugPrimitiveRenderer2D.TextFont = fontBefore; }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4771</c> (§16 part ②, option A; TST-10) — the REAL frame at a training CABIN seat: NO body is possessed, the man's seat (<c>CabinPosition</c>) names this station, and its own id
    /// (<c>OwnStation</c>, as <c>MapInteractionPack.AttachMapLayers</c> wires it) puts the view THROUGH his seat's device at once — the device's field, its HUD drawn by the screen pass, dark
    /// outside the eyepieces — the same picture the body path draws (<c>devices-view-cabin.png</c>). 🔴 Red-proof: no <c>OwnStation</c> ⇒ nothing operated ⇒ the plain map, no HUD ⇒ red.
    /// </summary>
    [SkippableFact]
    public void CE4771_TheRealFrame_AtACabinSeat_WithNoBody_IsThroughItsSeatsDevice()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        void Reg<T>() where T : unmanaged { if (!world.IsComponentTypeRegistered<T>()) world.RegisterComponent<T>(); }
        Reg<SimTransform>(); Reg<PossessedBy>(); Reg<BehaviorState>(); Reg<DeviceInfo>(); Reg<NetworkIdentity>(); Reg<DevicePose>(); Reg<Hrot.Common.CabinPosition>();
        BlueprintTierTable.RegisterAll(world);
        if (!world.HasSingleton<GlobalTime>()) world.SetSingleton(new GlobalTime());
        var query = WorldQuery.Of(world)!;
        var spot = Map3DFrameRail.FindOpenGround(terrain, query);
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        world.SetSingletonManaged(map);
        var own = StationId.Of((NodeId)1, 0);
        var at = new Vector3(spot.X, spot.Y, query.GroundHeightAt(spot.X, spot.Y));
        var man = world.CreateEntity();   // seated in the cabin, NOT possessed
        world.AddComponent(man, new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.05f) });
        world.AddComponent(man, new Hrot.Common.CabinPosition { Station = own });
        map.Register(1001, man);
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
        var seatDevice = world.CreateEntity();
        world.AddComponent(seatDevice, new SimTransform { Position = at + new Vector3(0f, 0f, 1.5f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.05f) });
        world.AddComponent(seatDevice, new BehaviorState());
        world.SetAuthority<BehaviorState>(seatDevice, true);
        world.AddComponent(seatDevice, new DeviceInfo { DeviceType = Hrot.Map.Common.TkbEntityTypes.Device_Binoculars, Behavior = new FixedString64(BehaviorNames.DeviceBinoculars) });
        world.AddComponent(seatDevice, new NetworkIdentity { Value = 7001 });
        world.AddComponent(seatDevice, new PossessedBy { StationNodeId = own, Mode = PossessionMode.Operated, Epoch = 1 });
        world.AddComponent(seatDevice, new DevicePose { Orientation = Quaternion.Identity, FovDegrees = BinocularsZoom.FovDegrees(1) });
        map.Register(7001, seatDevice);
        UnitMemory.Ref<BinocularsState>(world, seatDevice) = new BinocularsState { Zoom = 1, Ready = 1 };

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
            var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new FdpEventBus()) { CurrentCamera = () => canvas.Camera };
            canvas.AddLayer(gizmos);
            var sw = new MapViewSwitch(canvas, two, new MapCamera3D { ViewportOverride = new Vector2(W, H) });
            sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
            var station = new PossessionStation(sw, () => world) { OverShoulder = false, ViewLayer = gizmos, OwnStation = () => own };   // as MapInteractionPack wires it
            canvas.AddLayer(station);
            var registry = new StatelessGizmoRegistry();
            registry.Register(new BinocularsHudGizmo(), typeof(BinocularsHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!.RequiredComponents);
            var system = new StatelessGizmoSystem(registry, buffer);

            station.Update(1f / 30f);
            Assert.True(station.Operating, "a cabin seat with no body: operate-only");
            Assert.Equal(seatDevice, station.BoundDevice);   // bound at once to his seat's device
            frame.Step(canvas.Draw);
            Map3DFrameRail.StepUntil(frame, canvas, () => terrainLayer.TriangleCount > 1000);
            station.Update(PossessionStation.SwitchStripSeconds + 0.1f);
            buffer.EndFrame(0f);
            system.Execute(world, 0f);
            sw.Camera3D.Update(1f / 30f);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            string png = Path.Combine(shots, "devices-view-cabin.png");
            frame.Screenshot(png);
            var img = Raylib.LoadImage(png);
            try
            {
                Assert.Equal(BinocularsZoom.FovDegrees(1), sw.Camera3D.FovyDegrees, 3);          // the seat device's field
                Assert.True(gizmos.ScreenPass.Drawn > 200, $"its HUD is drawn ({gizmos.ScreenPass.Drawn})");
                Assert.True(Dark(Raylib.GetImageColor(img, 30, 400)), "dark outside the eyepieces");
                Assert.Equal(0, station.FramesSent);                                              // ⛔ no body frame
            }
            finally { Raylib.UnloadImage(img); }
        }
        finally { GizmoMap.Presentation.DebugPrimitiveRenderer2D.TextFont = fontBefore; }
    }

    /// <summary>
    /// ⭐⭐ D-71 (user `2026-11-30`; mockup <c>devices-hud-sensor.svg</c> panel 33) — the REAL frame through the binoculars in THERMAL, the sensor view wired as
    /// <c>MapInteractionPack</c> wires it (<see cref="SensorView.Source"/> from the station's bound device, the canvas' post-process, the weather sky): the view IS thermal
    /// (inside the eyepieces the picture is grey — R ≈ G ≈ B — where the day view is green and blue), the SENSOR chip is drawn LIT, and the map's own setting (off)
    /// is what the view returns to once nothing is bound. Renders <c>devices-view-sensor-thermal.png</c> for the side-by-side with the mockup.
    /// 🔴 Red-proof: <c>SensorView.Update</c> not reading <c>Source</c> ⇒ a day picture ⇒ red.
    /// </summary>
    [SkippableFact]
    public void D71_TheRealFrame_ThroughTheBinocularsInThermal_IsAThermalPicture_WithItsSensorChipLit()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        void Reg<T>() where T : unmanaged { if (!world.IsComponentTypeRegistered<T>()) world.RegisterComponent<T>(); }
        Reg<SimTransform>(); Reg<PossessedBy>(); Reg<BehaviorState>(); Reg<DeviceInfo>(); Reg<NetworkIdentity>(); Reg<DevicePose>(); Reg<DeviceSensor>();
        Reg<Fdp.Toolkit.Combat.Components.Health>(); Reg<Fdp.Toolkit.Combat.Components.WeaponAmmo>();
        BlueprintTierTable.RegisterAll(world);
        if (!world.HasSingleton<GlobalTime>()) world.SetSingleton(new GlobalTime());
        var query = WorldQuery.Of(world)!;
        var spot = Map3DFrameRail.FindOpenGround(terrain, query);
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        world.SetSingletonManaged(map);
        var me = world.CreateEntity();
        var at = new Vector3(spot.X, spot.Y, query.GroundHeightAt(spot.X, spot.Y));
        world.AddComponent(me, new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.05f) });
        world.AddComponent(me, new Fdp.Toolkit.Combat.Components.Health { Current = 90f, Max = 100f });
        world.AddComponent(me, new PossessedBy { StationNodeId = (StationId)0, Mode = PossessionMode.Fps, Epoch = 1 });
        map.Register(1001, me);
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
        var bino = world.CreateEntity();
        world.AddComponent(bino, new SimTransform { Position = at + new Vector3(0f, 0f, 1.5f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.05f) });
        world.AddComponent(bino, new BehaviorState());
        world.SetAuthority<BehaviorState>(bino, true);
        world.AddComponent(bino, new DeviceInfo { DeviceType = Hrot.Map.Common.TkbEntityTypes.Device_Binoculars, Behavior = new FixedString64(BehaviorNames.DeviceBinoculars) });
        world.AddComponent(bino, new NetworkIdentity { Value = 7001 });
        world.AddComponent(bino, new PossessedBy { StationNodeId = (StationId)0, Mode = PossessionMode.Operated, Epoch = 1 });
        world.AddComponent(bino, new DevicePose { Orientation = Quaternion.Identity, FovDegrees = BinocularsZoom.FovDegrees(1) });
        world.AddComponent(bino, new DeviceSensor { Mode = ViewSensor.Thermal });   // its SENSOR pressed once
        map.Register(7001, bino);
        UnitMemory.Ref<BinocularsState>(world, bino) = new BinocularsState { Zoom = 1, Ready = 1 };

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
            var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new FdpEventBus()) { CurrentCamera = () => canvas.Camera };
            canvas.AddLayer(gizmos);
            var sw = new MapViewSwitch(canvas, two, new MapCamera3D { ViewportOverride = new Vector2(W, H) });
            sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
            var sensor = new SensorView(sw, bus: null, keys: new Fdp.Toolkit.Input.ManualChordInput(), keymap: new Fdp.Toolkit.Input.Keymap());   // as MapInteractionPack wires it
            canvas.PostProcess = sensor.Post;
            canvas.AddLayer(sensor);
            var sky = new WeatherSkyLayer(sw, () => world) { Sensor = sensor };
            canvas.AddLayer(sky);
            var station = new PossessionStation(sw, () => world) { OverShoulder = false, ViewLayer = gizmos };
            sensor.Source = () => !station.BoundDevice.IsNull && DeviceSensors.TryViewOf(world, station.BoundDevice, out var m) ? m : null;   // the MapInteractionPack line
            canvas.AddLayer(station);
            var registry = new StatelessGizmoRegistry();
            registry.Register(new BinocularsHudGizmo(), typeof(BinocularsHudGizmo).GetCustomAttribute<GizmoProjectorAttribute>()!.RequiredComponents);
            var system = new StatelessGizmoSystem(registry, buffer);

            station.Update(1f / 30f);
            Assert.True(station.InFps);
            frame.Step(canvas.Draw);
            Map3DFrameRail.StepUntil(frame, canvas, () => terrainLayer.TriangleCount > 1000);
            station.CycleView(+1);
            Assert.Equal(bino, station.BoundDevice);
            station.Update(PossessionStation.SwitchStripSeconds + 0.1f);
            buffer.EndFrame(0f);
            system.Execute(world, 0f);
            Assert.Contains(buffer.GetFrame().ToArray(), p => PanelButtons.Is(p) && p.PanelElement == DeviceSensors.ButtonOf(world, Hrot.Map.Common.TkbEntityTypes.Device_Binoculars)
                                                             && p.PanelState == PanelButtonState.Lit);   // ① the SENSOR chip, lit
            sw.Camera3D.Update(1f / 30f);
            sensor.Update(1f / 30f);   // the canvas' layer updates (this rail drives them by hand, as the station's above):
            sky.Update(1f / 30f);      // the sensor reads its device, then the sky applies the sensor's look (SensorView.Apply)
            for (int i = 0; i < 3; i++) frame.Step(canvas.Draw);
            Assert.Equal(Fdp.Toolkit.Vis2D.Abstractions.SceneSensor.Thermal, sensor.Mode);   // ③ the view follows the device
            Assert.True(sensor.FollowsDevice);
            string png = Path.Combine(shots, "devices-view-sensor-thermal.png");
            frame.Screenshot(png);
            var img = Raylib.LoadImage(png);
            try
            {
                // the GRASS in the left eyepiece (green in daylight): a grey wall would pass a grey test by daylight alone
                int grey = 0, n = 0;
                for (int y = 600; y <= 640; y += 4) for (int x = 260; x <= 340; x += 8)
                {
                    var px = Raylib.GetImageColor(img, x * W / 1280, y * H / 800); n++;
                    if (Math.Abs(px.R - px.G) < 14 && Math.Abs(px.G - px.B) < 14) grey++;
                }
                Assert.True(grey > n * 3 / 4, $"the view inside the eyepieces is a thermal (grey) picture ({grey} of {n} grey)");
            }
            finally { Raylib.UnloadImage(img); }

            station.CycleView(+1);   // back to his own eyes: the map's own setting (off) returns
            station.Update(PossessionStation.SwitchStripSeconds + 0.1f);
            sensor.Update(0f);
            Assert.False(sensor.FollowsDevice);
            Assert.Equal(Fdp.Toolkit.Vis2D.Abstractions.SceneSensor.None, sensor.Mode);
        }
        finally { GizmoMap.Presentation.DebugPrimitiveRenderer2D.TextFont = fontBefore; LitShader.Reset(); }
    }
}
