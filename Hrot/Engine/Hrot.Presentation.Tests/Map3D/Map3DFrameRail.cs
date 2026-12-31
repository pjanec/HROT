using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.Core.Tkb;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using Hrot.MuscleCharacter.Animation.Components;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ CE-1033 S1 — the 3-D map RENDERS, in a real window (Xvfb in the cloud, so Mesa's software GL): test-town's terrain and one
/// entity of every built-in kit, through the production canvas, switch, shader and layers. Screenshots go to
/// <c>HROT_RAIL_SHOTS</c> (else the temp folder). Skips — never fails — where there is no display.
/// 📄 docs/DESIGN_Map_3D_Mode.md §6 S1, §7 (the shader on the cloud's GL; the overhead swap pose).
/// <c>xvfb-run -a -s "-screen 0 1280x800x24" dotnet test … --filter "FullyQualifiedName~Map3DFrameRail"</c>
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class Map3DFrameRail
{
    /// <summary>The window must not share the process with tests running in parallel — measured: one full-suite run in two
    /// crashed the test host before this collection existed.</summary>
    public const string Serial = "Map3DFrameRail (serial, owns the window)";

    private static readonly (long Type, StanceId Stance, float Dx, float Dy)[] Cast =
    {
        (TkbEntityTypes.Tank_M1Abrams, StanceId.Standing, -24f, 0f),
        (TkbEntityTypes.IFV_Bradley, StanceId.Standing, -12f, 0f),
        (TkbEntityTypes.Urban_MilitaryApc, StanceId.Standing, 18f, 0f),
        (TkbEntityTypes.Truck_HMMWV, StanceId.Standing, 0f, 0f),
        (TkbEntityTypes.Urban_CivilianCar, StanceId.Standing, 9f, 0f),
        (TkbEntityTypes.Infantry_Rifleman, StanceId.Standing, -6f, -9f),
        (TkbEntityTypes.Infantry_Rifleman, StanceId.Crouched, -3f, -9f),
        (TkbEntityTypes.Infantry_Rifleman, StanceId.Prone, 0f, -9f),
        (TkbEntityTypes.Civilian_AdultMale, StanceId.Standing, 3f, -9f),
        (TkbEntityTypes.Unit_TankPlatoon, StanceId.Standing, 6f, -9f),   // a unit: no body
    };

    /// <summary>
    /// ⭐ <c>CE-1394</c> — the 3-D layers build their meshes on a WORKER and upload them on a later frame (<c>R-1046</c>, <c>BackgroundMeshBuild</c>), so a rail that asserts on a layer's triangles (or on pixels
    /// those triangles draw) steps frames until it is there — never one fixed frame. Bounded (≈ 12 s): a build that never lands fails the rail's own assertion with its own message.
    /// </summary>
    internal static void StepUntil(Hrot.Editor.UiFrameRail.UiFrameSession frame, MapCanvas canvas, Func<bool> done, int maxFrames = 600)
    {
        for (int i = 0; i < maxFrames && !done(); i++) { frame.Step(canvas.Draw); System.Threading.Thread.Sleep(20); }
    }

    /// <summary>
    /// ⭐ The APRON (user, 2026-10-30: "the empty space around our terrain is now shown really empty … draw there some fake terrain surface" · "there
    /// needs to be some basic texture on it so when we move the camera we see that something is moving"). From the town's east edge looking OUT, the
    /// lower half beyond the edge is ground, not sky: green, and TEXTURED (the grass pattern on world position — it varies across the patch).
    /// </summary>
    [SkippableFact]
    public void TheApron_BeyondTheTerrainsEdge_IsTexturedGround_NotEmptySky()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        var query = WorldQuery.Of(world)!;
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var terrainLayer = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        canvas.AddLayer(terrainLayer);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        sw.Set(true);
        frame.Step(canvas.Draw);
        StepUntil(frame, canvas, () => terrainLayer.TriangleCount > 1000);
        for (int i = 0; i < 40 && sw.IsSwitching; i++) { sw.Camera3D.Update(1f / 30f); frame.Step(canvas.Draw); }

        // the eye just inside the east edge, looking east (yaw 0) and a little down: everything in the lower middle is past the edge
        float midY = (terrain.BoundsMin.Y + terrain.BoundsMax.Y) / 2f, edge = terrain.BoundsMax.X;
        sw.Camera3D.Pose = new CameraPose(new Vector3(edge + 120f, midY, query.GroundHeightAt(edge + 120f, midY)), 110f, 0f, -0.3f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        string png = Path.Combine(shots, "map3d-apron.png");
        frame.Screenshot(png);

        var image = Raylib.LoadImage(png);
        try
        {
            int ground = 0, n = 0;
            double sum = 0, sum2 = 0;
            for (int y = 470; y < 560; y += 2)
                for (int x = 440; x < 840; x += 2)
                {
                    var c = Raylib.GetImageColor(image, x, y);
                    n++;
                    if (c.G > c.B + 10 && c.G >= c.R) ground++;
                    double l = 0.3 * c.R + 0.59 * c.G + 0.11 * c.B;
                    sum += l; sum2 += l * l;
                }
            double sd = Math.Sqrt(Math.Max(0, sum2 / n - (sum / n) * (sum / n)));
            Assert.True(ground > n * 0.8, $"beyond the terrain's edge is ground ({ground} of {n} green) — not the empty sky");
            Assert.True(sd > 2.0, $"and it is textured (luminance spread {sd:0.00}), so a moving camera sees it move");

            // ⭐ CE-4122 (§6ad-2) — and HILLY: where the ground meets the horizon is not a straight line. ⚠ Not measured from the pixels (the haze blends the far
            //   ground into the sky, so a pixel scan finds a ragged edge on a FLAT apron too — measured, the first version of this rail passed with the hills off):
            //   the DRAWN ground's points at one depth across the view (a line 1.5 km ahead, ±1.5 km across), projected through the camera the picture was
            //   taken with. The camera has no roll, so on flat ground they share ONE screen row; the hills spread them.
            var eye = sw.Camera3D.Eye;
            var rows = new List<float>();
            for (float side = -1500f; side <= 1500f; side += 50f)
                rows.Add(sw.Camera3D.WorldToScreen(new Vector3(eye.X + 1500f, eye.Y + side, query.GroundHeightAt(eye.X + 1500f, eye.Y + side))).Y);
            Assert.True(rows.Max() - rows.Min() >= 3f, $"the far ground is hilly: its horizon rows span {rows.Min():0.0}..{rows.Max():0.0} px — a straight line on a flat apron");
        }
        finally { Raylib.UnloadImage(image); }

        // and from out on the apron looking BACK at the town: the seam, for the eye (no assertion — the vertex rail pins that it meets the edge)
        sw.Camera3D.Pose = new CameraPose(new Vector3(edge - 40f, midY, query.GroundHeightAt(edge - 40f, midY)), 260f, MathF.PI * 0.92f, -0.35f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "map3d-apron-seam.png"));
    }

    /// <summary>
    /// ⭐ The pistol in both hands (user, 2026-10-30: "held with both hands forward from the body if aiming and both hands lowered … if weapon at
    /// ease"): two soldiers with their sidearm selected (mount 1), one AIMED and one AT EASE, drawn side by side — <c>map3d-pistol.png</c>. The pose
    /// itself is pinned by <c>Map3DTests.CE1236_EveryWeapon_IsDrawnAsWhatItIs</c>; this draws it.
    /// </summary>
    [SkippableFact]
    public void ThePistol_Aimed_AndAtEase_IsHeldInBothHands()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        foreach (var (dy, kind) in new[] { (1.0f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed), (-1.0f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase) })
        {
            var e = world.CreateEntity();
            float x = spot.X, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, query.GroundHeightAt(x, y)), Rotation = Quaternion.Identity });   // facing +x (east)
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Urban_InfantrySoldier) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = kind, ActiveMount = 1, Point = new Vector3(x + 30f, y, 1.5f) });
        }
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var terrainLayer = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        canvas.AddLayer(terrainLayer);
        canvas.AddLayer(bodies);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        sw.Set(true);
        frame.Step(canvas.Draw);
        StepUntil(frame, canvas, () => terrainLayer.TriangleCount > 1000);
        for (int i = 0; i < 40 && sw.IsSwitching; i++) { sw.Camera3D.Update(1f / 30f); frame.Step(canvas.Draw); }
        // from his front-left (north-east), at chest height
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, query.GroundHeightAt(spot.X, spot.Y) + 1.0f), 4.2f, MathF.PI * 0.80f, -0.08f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "map3d-pistol.png"));
        Assert.Equal(2, bodies.BodiesDrawn);
    }

    /// <summary>⭐ CE-4388 (render under load, R-2) — a body outside the view is not posed or drawn: one soldier in front of the camera, one 100 m BEHIND the eye
    /// ⇒ one drawn, one culled. 📐 Measured on Windows, 2026-11-10: every body was drawn each frame in view or not (31 ms at 1 000 men). 🔴 Red-proof (compiles):
    /// <c>cull</c> forced false in <c>EntityBodyLayer3D.Draw3D</c> ⇒ two drawn, none culled.</summary>
    [SkippableFact]
    public void CE4388_ABodyBehindTheCamera_IsNotDrawn()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        Entity Soldier(float x, float y)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, query.GroundHeightAt(x, y)), Rotation = Quaternion.Identity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Urban_InfantrySoldier) });
            return e;
        }
        Soldier(spot.X, spot.Y);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var terrainLayer = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        canvas.AddLayer(terrainLayer);
        canvas.AddLayer(bodies);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        sw.Set(true);
        frame.Step(canvas.Draw);
        StepUntil(frame, canvas, () => terrainLayer.TriangleCount > 1000);
        for (int i = 0; i < 40 && sw.IsSwitching; i++) { sw.Camera3D.Update(1f / 30f); frame.Step(canvas.Draw); }
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, query.GroundHeightAt(spot.X, spot.Y) + 1.0f), 6f, MathF.PI * 0.80f, -0.15f);
        frame.Step(canvas.Draw);
        var behind = sw.Camera3D.Eye - (sw.Camera3D.Forward * 100f);   // 100 m behind the eye, along its line of sight
        Soldier(behind.X, behind.Y);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        Assert.Equal(1, bodies.BodiesDrawn);
        Assert.Equal(1, bodies.BodiesCulled);

        // ⭐ CE-4388 (DESIGN_Map_View_Filter D-2) — the gizmo filter's frustum is computed in the UPDATE from the camera (no draw pass): it must judge every
        //   body exactly as the draw pass did. A third soldier 400 m off to the side of the view, out of it.
        var side = new Vector3(-sw.Camera3D.Forward.Y, sw.Camera3D.Forward.X, 0f);
        var away = sw.Camera3D.LookAt + side * 400f;
        var third = Soldier(away.X, away.Y);
        frame.Step(canvas.Draw);
        var snapshot = new Hrot.ScenarioEditor.Map.MapViewSnapshot();
        snapshot.Write3D(sw.Camera3D);
        Assert.True(snapshot.Active, "the camera gives a frustum without drawing");
        int inView = 0;
        foreach (var e in world.Query().With<SimTransform>().Build()) if (snapshot.InView(world, e)) inView++;
        Assert.Equal(bodies.BodiesDrawn, inView);
        Assert.False(snapshot.InView(world, third), "400 m to the side is out of the view");
    }

    /// <summary>⭐ CE-4388 (render under load) — the gizmo wire sphere from the CACHED mesh draws the same pixels as raylib's <c>DrawSphereWires</c> it replaces,
    /// and far faster. 📐 Measured on Windows: 240 route-waypoint spheres = 15.9 ms a frame through <c>DrawSphereWires</c> (≈ 4 600 trig calls per sphere).
    /// 🔴 Red-proof (compiles): the cached mesh's segments from a different ring count ⇒ the pixels differ.</summary>
    [SkippableFact]
    public void CE4388_TheCachedWireSphere_DrawsWhatDrawSphereWiresDrew_AndFaster()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var frame = UiFrameHarness.Begin(640, 480);
        var cam = new Camera3D { Position = new Vector3(0f, 3f, 9f), Target = Vector3.Zero, Up = Vector3.UnitY, FovY = 45f, Projection = CameraProjection.Perspective };
        var green = new Color(40, 220, 60, 255);
        Image Shot(Action draw)
        {
            frame.Step(() => { Raylib.ClearBackground(Color.Black); Raylib.BeginMode3D(cam); draw(); Raylib.EndMode3D(); });
            return Raylib.LoadImageFromScreen();
        }
        var sink = RaylibGizmoSink3D.Shared;
        var raylibOwn = Shot(() => Raylib.DrawSphereWires(new Vector3(0f, 0f, 0f), 2.5f, RaylibGizmoSink3D.SphereRings, RaylibGizmoSink3D.SphereSlices, green));
        // the sink takes HROT space: HROT (x, y, z) → raylib (x, z, −y), so the raylib origin is the HROT origin
        var cached = Shot(() => sink.Sphere(Vector3.Zero, 2.5f, new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(40, 220, 60, 255), default));
        int lit = 0, differ = 0;
        try
        {
            for (int y = 0; y < raylibOwn.Height; y++)
                for (int x = 0; x < raylibOwn.Width; x++)
                {
                    var a = Raylib.GetImageColor(raylibOwn, x, y); var b = Raylib.GetImageColor(cached, x, y);
                    bool la = a.G > 100, lb = b.G > 100;
                    if (la) lit++;
                    if (la != lb) differ++;
                }
        }
        finally { Raylib.UnloadImage(raylibOwn); Raylib.UnloadImage(cached); }
        Assert.True(lit > 500, $"the reference sphere is drawn ({lit} px)");
        Assert.True(differ <= lit / 50, $"the cached wire sphere draws the same lines: {differ} of {lit} lit pixels differ");

        // and the cost: 240 spheres each way, in one frame
        long tOld = 0, tNew = 0;
        frame.Step(() =>
        {
            Raylib.BeginMode3D(cam);
            long s0 = System.Diagnostics.Stopwatch.GetTimestamp();
            for (int k = 0; k < 240; k++) Raylib.DrawSphereWires(new Vector3(k % 16 - 8, 0f, k / 16 - 8), 0.3f, RaylibGizmoSink3D.SphereRings, RaylibGizmoSink3D.SphereSlices, green);
            Rlgl.DrawRenderBatchActive();
            long s1 = System.Diagnostics.Stopwatch.GetTimestamp();
            for (int k = 0; k < 240; k++) sink.Sphere(new Vector3(k % 16 - 8, -(k / 16 - 8), 0f), 0.3f, new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(40, 220, 60, 255), default);
            Rlgl.DrawRenderBatchActive();
            long s2 = System.Diagnostics.Stopwatch.GetTimestamp();
            Raylib.EndMode3D();
            tOld = s1 - s0; tNew = s2 - s1;
        });
        // ⭐ CE-6680 — the speed claim is a GPU's: on a software GL (llvmpipe, the Linux rails) 240 mesh draws cost about TWICE the batched lines, so it is asserted only where a GPU runs the rails
        if (Environment.GetEnvironmentVariable("HROT_GPU_RAILS") == "1")
            Assert.True(tNew * 3 < tOld, $"the cached mesh is at least 3x faster: {tNew * 1000.0 / System.Diagnostics.Stopwatch.Frequency:0.00} ms vs {tOld * 1000.0 / System.Diagnostics.Stopwatch.Frequency:0.00} ms for 240");
    }

    [SkippableFact]
    public void S1_TestTown_In3D_DrawsTheTerrainAndEveryKit_OnThisGL()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        var tkb = Map3DTests.BuiltIn();

        // The cast stands on a street near the middle of the town, on the ground there (R-248).
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        var poses = new Dictionary<Entity, ArticulationPose>();
        foreach (var c in Cast)
        {
            var e = world.CreateEntity();
            // ⭐ §3.11 — the M1 traverses 60° left with the gun raised, the Bradley 90° right: the articulated parts, posed.
            if (c.Type == TkbEntityTypes.Tank_M1Abrams) poses[e] = new ArticulationPose(MathF.PI / 3f, 0.25f);
            if (c.Type == TkbEntityTypes.IFV_Bradley) poses[e] = new ArticulationPose(-MathF.PI / 2f, 0.1f);
            float x = spot.X + c.Dx, y = spot.Y + c.Dy;
            world.AddComponent(e, new SimTransform
            {
                Position = new Vector3(x, y, query.GroundHeightAt(x, y)),
                Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.35f),
            });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(c.Type) });
            world.AddComponent(e, new StanceIntent { TargetStance = c.Stance });
        }

        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();   // a new window: the shared shader compiles in THIS context
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        var zoom = 4f;
        // ⭐ CE-1040 — north-up: the Target (the screen's top-left) is the view's WEST and NORTH edge.
        var target = new Vector2(spot.X - 1280f / 2f / zoom, spot.Y + 800f / 2f / zoom);
        two.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        canvas.Camera = two;
        var terrainLayer = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        var bodies = new EntityBodyLayer3D(() => world, () => tkb,
            (w, e) => poses.TryGetValue(e, out var p) ? p : ArticulationPose.Neutral);
        canvas.AddLayer(terrainLayer);
        canvas.AddLayer(bodies);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);

        // ① the swap pose: overhead, same centre and scale as the 2-D view
        sw.Set(true);
        frame.Step(canvas.Draw);
        StepUntil(frame, canvas, () => terrainLayer.TriangleCount > 1000);   // ⭐ CE-1394 — the terrain mesh is built in the background
        frame.Screenshot(Path.Combine(shots, "map3d-1-overhead.png"));
        Assert.True(LitShader.Shared.IsValid, "the lit shader did not compile on this GL");
        Assert.True(terrainLayer.TriangleCount > 1000, $"terrain triangles: {terrainLayer.TriangleCount}");
        Assert.Equal(Cast.Length - 1, bodies.BodiesDrawn);

        // ② the animated tilt, run to its end
        for (int i = 0; i < 40 && sw.IsSwitching; i++)
        {
            sw.Camera3D.Update(1f / 30f);
            frame.Step(canvas.Draw);
        }
        Assert.False(sw.IsSwitching);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "map3d-2-tilted.png"));

        // ③ close up on the cast, from the south-east
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 2f, spot.Y - 4f, query.GroundHeightAt(spot.X, spot.Y)), 48f,
                                          MathF.PI * 0.72f, -0.42f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "map3d-3-close.png"));
        Assert.Equal(Cast.Length - 1, bodies.BodiesDrawn);
        Assert.True(bodies.PartsDrawn > 40, $"parts drawn: {bodies.PartsDrawn}");

        // ④ the built-in aircraft (CE-1041): two flying (gear up), the C-130 parked on the ground resting on its gear
        var air = new (long Type, float Dx, float Dy, float Alt)[]
        {
            (TkbEntityTypes.Heli_UH60, 14f, 30f, 22f),
            (TkbEntityTypes.Jet_F16, -30f, 45f, 38f),
            (TkbEntityTypes.Cargo_C130, 0f, 0f, 0f),         // 0 ⇒ parked on open ground (found below): its CG at the resting pose
        };
        var apron = FindOpenArea(query, spot + new Vector2(40f, 60f), 24f);
        foreach (var a in air)
        {
            var e = world.CreateEntity();
            float x = a.Alt > 0f ? spot.X + a.Dx : apron.X, y = a.Alt > 0f ? spot.Y + a.Dy : apron.Y, yaw = 0.9f;
            Vector3 position;
            Quaternion rotation;
            if (a.Alt > 0f)
            {
                position = new Vector3(x, y, query.GroundHeightAt(x, y) + a.Alt);
                rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.15f);
            }
            else
            {
                var geometry = tkb.GetByType(a.Type).GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>()!;
                var rest = Fdp.Toolkit.Tkb.Domain.BodyGeometry.RestingPose(geometry, new Vector2(x, y), yaw, query.GroundHeightAt);
                position = new Vector3(x, y, rest.Z);
                rotation = Fdp.Toolkit.Tkb.Domain.BodyGeometry.Rotation(yaw, rest);
            }
            world.AddComponent(e, new SimTransform { Position = position, Rotation = rotation });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(a.Type) });
        }
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 6f, spot.Y + 50f, query.GroundHeightAt(spot.X, spot.Y) + 30f), 120f,
                                          MathF.PI * 0.5f, -0.22f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "map3d-4-aircraft.png"));
        Assert.Equal(Cast.Length - 1 + air.Length, bodies.BodiesDrawn);

        // ⑤ the posed turrets, close
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 18f, spot.Y, query.GroundHeightAt(spot.X - 18f, spot.Y)), 24f,
                                          MathF.PI * 0.62f, -0.5f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "map3d-5-turrets.png"));

        // ⑥ the parked C-130 on its gear (the gear drawn at the TKB's contact points)
        {
            float cx = apron.X, cy = apron.Y;
            sw.Camera3D.Pose = new CameraPose(new Vector3(cx, cy, query.GroundHeightAt(cx, cy) + 3f), 46f, 0.9f - MathF.PI / 2f, -0.14f);   // from its left side
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            frame.Screenshot(Path.Combine(shots, "map3d-6-parked-c130.png"));
        }

        // ⑦ CE-1033 S3 — gizmos in 3-D, through the production gizmo layer: a measurement line and a pick ring DRAPED on the
        //   ground (z = 0, M18), a fire trace from the M1's muzzle height, a fragment radius with height, and a ground label.
        {
            var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
            var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus())
            {
                CurrentCamera = () => canvas.Camera,
            };
            gizmos.Renderer3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
            canvas.AddLayer(gizmos);
            var yellow = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(255, 220, 40);
            var red = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(255, 60, 40);
            var tank = new Vector2(spot.X - 12f, spot.Y);
            float gz = query.GroundHeightAt(tank.X, tank.Y);
            buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeLine(
                new Vector3(spot.X - 25f, spot.Y - 6f, 0f), new Vector3(spot.X + 15f, spot.Y - 6f, 0f), yellow, 2f,
                target: Fdp.Toolkit.Diagnostics.Gizmos.PipelineTarget.Map2D));
            buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeSphere(
                new Vector3(tank, 0f), 5f, yellow, 1.5f, target: Fdp.Toolkit.Diagnostics.Gizmos.PipelineTarget.Map2D));
            buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeLine(
                new Vector3(tank, gz + 2.4f), new Vector3(spot.X + 30f, spot.Y + 40f, gz + 1f), red, 1.5f,
                target: Fdp.Toolkit.Diagnostics.Gizmos.PipelineTarget.Map2D));
            buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeSphere(
                new Vector3(spot.X + 30f, spot.Y + 40f, gz + 1f), 6f, red, 1.5f, target: Fdp.Toolkit.Diagnostics.Gizmos.PipelineTarget.Map2D));
            var label = Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeText(spot.X - 25f, spot.Y - 6f,
                new Fdp.Toolkit.Diagnostics.Gizmos.FixedString32("40 m"), yellow, fontSizePx: 16f);
            label.TargetView = Fdp.Toolkit.Diagnostics.Gizmos.PipelineTarget.Map2D;
            buffer.AppendRaw(label);
            // ⭐ S5b — the tank's CARD (§3.6): frame in the side colour, health bar, name — drawn above its body, leader down to it.
            buffer.DrawSpatialAnchor(4242, tank.X, tank.Y, gz, 0f, 0f, 0f);
            var card = Fdp.Toolkit.Diagnostics.Gizmos.EntityCards.Card(buffer, 4242, Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.Labels);
            card.Row(0).Frame(new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(235, 72, 60));
            card.Row(10).Bar(0.6f, new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(255, 255, 0), new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(40, 40, 40, 220));
            card.Row(20).Text("T-72 #4242", new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(240, 240, 240));

            sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y + 10f, gz), 70f, MathF.PI * 0.75f, -0.45f);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            frame.Screenshot(Path.Combine(shots, "map3d-7-gizmos.png"));
            Assert.True(gizmos.Renderer3D.LinesDrawn > 20, $"gizmo lines: {gizmos.Renderer3D.LinesDrawn}");
            Assert.Equal(0, gizmos.Renderer3D.Skipped.Total);
            Assert.Equal(1, gizmos.LabelsDrawn3D);
            Assert.Equal(1, gizmos.Cards.CardsDrawn);
        }

        // ⑧ CE-1042 E3 — realism effects from their TKB type: a large explosion mid-bloom, a crater decal draped on the ground,
        //   a medium explosion, and a 125 mm muzzle flash at the T-72's hull front.
        {
            Hrot.Map.Common.PresentationComponentRegistry.RegisterEffects(world);
            world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
            var effectsLayer = new Hrot.UI.Common.Effects.EffectLayer(() => world, () => tkb, bodies) { GroundHeight = query.GroundHeightAt };
            canvas.AddLayer(effectsLayer);
            void Fx(long type, Vector3 at, float age, Entity shooter = default)
            {
                var e = world.CreateEntity();
                world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
                var look = Hrot.Core.Tkb.EffectTkbCatalog.VisualOf(tkb, type)!;
                world.AddComponent(e, Fdp.Toolkit.Time.Lifespan.Starting(-age, look.Duration));   // W1: sim time 0 here ⇒ `age` seconds old
                if (shooter != default) world.AddComponent(e, new Hrot.Map.Common.Components.EffectAnchor { Shooter = shooter });
            }
            var blast = new Vector2(spot.X + 25f, spot.Y + 25f);
            float bz = query.GroundHeightAt(blast.X, blast.Y);
            Fx(TkbEntityTypes.Effect_ExplosionLarge, new Vector3(blast, bz + 1f), 0.5f);
            Fx(TkbEntityTypes.Effect_DecalLarge, new Vector3(blast.X - 9f, blast.Y - 4f, query.GroundHeightAt(blast.X - 9f, blast.Y - 4f)), 5f);
            Fx(TkbEntityTypes.Effect_ExplosionMedium, new Vector3(blast.X - 15f, blast.Y + 8f, bz + 0.5f), 0.3f);
            Entity t72 = default;
            foreach (var e in world.Query().With<TkbIdentity>().Build())
                if (world.GetComponentRO<TkbIdentity>(e).TkbType == TkbEntityTypes.Tank_T72) t72 = e;
            Fx(TkbEntityTypes.Effect_MuzzleFlashLarge, Vector3.Zero, 0.02f, t72);

            sw.Camera3D.Pose = new CameraPose(new Vector3(blast.X - 15f, blast.Y - 5f, bz), 70f, MathF.PI * 0.8f, -0.35f);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            frame.Screenshot(Path.Combine(shots, "map3d-8-effects.png"));
            Assert.Equal(4, effectsLayer.Drawn);
        }

        // ⑨ CE-1225 (docs/DESIGN_Command_Display.md §8) — the Sectors layer in 3-D: a platoon's three line squads, each with its slice of
        //   the platoon's arc (DA-52, a commander's arc ⇒ drawn for everyone), draped on the ground; a rifleman's own arc is not drawn.
        {
            world.RegisterComponent<Fdp.Toolkit.Behavior.Components.EngagementArea>();
            world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
            var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
            buffer.SetActiveLayers(new Hrot.Common.Diagnostics.Gizmos.LayerControlDto { Command = { Sectors = true } }.ToMask());
            var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(30, buffer, new Fdp.Core.FdpEventBus())   // < 32: the canvas hides higher bits
            {
                CurrentCamera = () => canvas.Camera,
            };
            gizmos.Renderer3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
            canvas.AddLayer(gizmos);
            var origin = new Vector3(spot.X, spot.Y - 40f, 0f);
            var platoon = world.CreateEntity();
            Entity squad2 = default;
            float[] lefts = { 300f, 340f, 20f };
            for (int i = 0; i < 3; i++)
            {
                var squad = world.CreateEntity();
                world.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = platoon });
                world.AddComponent(squad, new Fdp.Toolkit.Behavior.Components.EngagementArea
                {
                    ArcSet = 1, ArcOrigin = origin, LeftBearing = lefts[i], RightBearing = (lefts[i] + 40f) % 360f, MaxRange = 70f,
                });
                if (i == 1) squad2 = squad;
                else world.AddComponent(world.CreateEntity(), new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = squad });   // he leads a man ⇒ a commander
            }
            var rifleman = world.CreateEntity();
            world.AddComponent(rifleman, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = squad2 });
            world.AddComponent(rifleman, new Fdp.Toolkit.Behavior.Components.EngagementArea
            {
                ArcSet = 1, ArcOrigin = origin, LeftBearing = 150f, RightBearing = 210f, MaxRange = 40f,
            });
            new Hrot.ScenarioEditor.Gizmos.SectorAreasGizmo().Draw(world, buffer);

            float oz = query.GroundHeightAt(origin.X, origin.Y);
            sw.Camera3D.Pose = new CameraPose(new Vector3(origin.X, origin.Y + 35f, oz), 150f, MathF.PI * 1.5f, -0.75f);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            frame.Screenshot(Path.Combine(shots, "map3d-9-sectors.png"));
            Assert.True(gizmos.Renderer3D.LinesDrawn > 3 * 6, $"sector lines: {gizmos.Renderer3D.LinesDrawn}");   // three arcs, each 2 edges + 4 far pieces
            Assert.Equal(0, gizmos.Renderer3D.Skipped.Total);
        }

        AssertLooksLikeAWorld(Path.Combine(shots, "map3d-2-tilted.png"));
        AssertLooksLikeAWorld(Path.Combine(shots, "map3d-3-close.png"));
    }

    /// <summary>
    /// ⭐ CE-4862 (docs/DESIGN_Map_3D_Mode.md §6al.5) — a SEEK snaps every per-entity drawing tracker: the same man at the same time is drawn the same whichever time was drawn before it (a still no longer depends on the one before),
    /// and a man at health 0 right after a seek lies (a body first seen dead) instead of starting his fall at 0. The seek is the production one: the world restored (<c>WorldEpoch.Restored</c>) with the clock moved.
    /// 🔴 Mutation: <c>SnapOnJump</c> not forgetting (an early return) ⇒ layer 1 blends standing → prone (T &lt; 1) and the fall starts at T 0.
    /// </summary>
    [SkippableFact]
    public void CE4862_ASeekSnapsThePose_AStillDoesNotDependOnThePreviousOne_AndADeadManLiesAfterIt()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>(); world.RegisterComponent<TkbIdentity>(); world.RegisterComponent<StanceIntent>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        Hrot.Map.Common.PresentationComponentRegistry.RegisterEffects(world);
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        void At(double t) => world.SetSingletonUnmanaged(new GlobalTime { TotalTime = t });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        int net = 700;
        Entity Man(float dx, float dy, StanceId stance)
        {
            var e = world.CreateEntity(); float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, query.GroundHeightAt(x, y)), Rotation = Quaternion.Identity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)TkbEntityTypes.Infantry_Rifleman });
            world.AddComponent(e, new StanceIntent { TargetStance = stance });
            world.AddComponent(e, new NetworkIdentity { Value = ++net });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            return e;
        }
        var walker = Man(0f, 0f, StanceId.Standing); var faller = Man(2f, 0f, StanceId.Standing);
        using var frame = UiFrameHarness.Begin(640, 400);
        LitShader.Reset();
        EntityBodyLayer3D NewLayer(out MapCanvas canvas)
        {
            canvas = new MapCanvas(input: null); var two = new MapCamera(); canvas.Camera = two;
            var layer = new EntityBodyLayer3D(() => world, () => tkb);
            canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world))); canvas.AddLayer(layer);
            var sw = new MapViewSwitch(canvas, two); sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y); sw.Set(true, animate: false);
            sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 6f, spot.Y - 2f, query.GroundHeightAt(spot.X, spot.Y)), 20f, MathF.PI * 0.72f, -0.30f);
            return layer;
        }
        void Seek(double to) { Fdp.Toolkit.Replication.Services.WorldEpoch.Restored(world); At(to); }   // the review's seek: the world put back, the clock moved

        // layer 1: drawn at 5.3 s (standing, alive), then SEEKED to 22.4 s where he is prone and the other man is dead
        var l1 = NewLayer(out var c1);
        At(5.3); frame.Step(c1.Draw); frame.Step(c1.Draw);
        world.SetComponent(walker, new StanceIntent { TargetStance = StanceId.Prone }); world.SetComponent(faller, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
        Seek(22.4); frame.Step(c1.Draw);
        // layer 2: drawn at 22.0 s in the same state, then 22.4 s (no seek between: the usual order)
        var l2 = NewLayer(out var c2);
        At(22.0); frame.Step(c2.Draw); frame.Step(c2.Draw); At(22.4); frame.Step(c2.Draw);
        Assert.True(l1.Snaps >= 1);
        foreach (var (name, l) in new[] { ("after 5.3 s", l1), ("after 22.0 s", l2) })
        {
            var (from, to, t) = l.Stances.Of(walker, StanceId.Prone, 22.4);
            Assert.True(from == StanceId.Prone && to == StanceId.Prone && t == 1f, $"{name}: the stance is {from} → {to} at {t:0.00}");
            Assert.Equal(1f, l.Falls.Dead(faller, 22.4).T);                                 // lying, not at the start of a fall
        }
        // and the fall right after a warm-up 0.5 s before (alive at 6.0, dead at 6.5 after a seek): lying, the seek told him not to fall
        var l3 = NewLayer(out var c3);
        world.SetComponent(faller, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
        At(6.0); frame.Step(c3.Draw); frame.Step(c3.Draw);
        world.SetComponent(faller, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
        Seek(6.5); frame.Step(c3.Draw);
        Assert.Equal(1f, l3.Falls.Dead(faller, 6.5).T);
        // while a plain frame (no seek) still falls: alive at 7.0, dead at 7.2 ⇒ part-way down
        var l4 = NewLayer(out var c4);
        world.SetComponent(faller, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
        At(7.0); frame.Step(c4.Draw); frame.Step(c4.Draw);
        world.SetComponent(faller, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
        At(7.0 + 1d / 60d); frame.Step(c4.Draw); At(7.3); frame.Step(c4.Draw);
        Assert.InRange(l4.Falls.Dead(faller, 7.3).T, 0.2f, 0.8f);

        // ⭐ CE-4862 (Windows re-check) — the two seeks the stills flow makes and the first rule missed:
        //   ① a FORWARD review seek rolls on with no keyframe (no WorldEpoch move): 1.0 s → 22.4 s snaps
        var l5 = NewLayer(out var c5);
        world.SetComponent(faller, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
        At(1.0); frame.Step(c5.Draw); frame.Step(c5.Draw);
        world.SetComponent(faller, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
        At(22.4); frame.Step(c5.Draw);
        Assert.Equal(1, l5.Snaps); Assert.Equal(1f, l5.Falls.Dead(faller, 22.4).T);
        //   ② the restore lands one frame BEFORE its clock (the keyframe, then the time): still a snap
        var l6 = NewLayer(out var c6);
        world.SetComponent(faller, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
        At(22.4); frame.Step(c6.Draw); frame.Step(c6.Draw);
        world.SetComponent(faller, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
        Fdp.Toolkit.Replication.Services.WorldEpoch.Restored(world); frame.Step(c6.Draw);       // the restore's frame: the clock not moved yet
        At(22.4 + 0.5); frame.Step(c6.Draw);                                                    // a half-second forward, next frame
        Assert.Equal(1, l6.Snaps); Assert.Equal(1f, l6.Falls.Dead(faller, 22.9).T);
    }

    /// <summary>
    /// ⭐ CE-1050 W2–W4 (docs/DESIGN_Visual_Effects.md §7) — the destroyed-entity story on a real GL: three vehicles killed at sim 0
    /// (an M1, a Bradley, a civilian car) beside a living T-72 — near-black wrecks, flames and smoke made by the production
    /// <c>WreckSpawnSystem</c>; three riflemen — one found dead (lying), one falling mid-way, one alive; later frames with the fire
    /// dying down (52 s) and only fading smoke left (150 s); and the 2-D map with the MIL-STD X on the wrecks' symbols.
    /// </summary>
    [SkippableFact]
    public void W_DestroyedEntities_BlackWrecksBurnAndSmoke_DeadMenLie_AndThe2DSymbolsCarryTheX()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        Hrot.Map.Common.PresentationComponentRegistry.RegisterEffects(world);
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        void At(double t) => world.SetSingletonUnmanaged(new GlobalTime { TotalTime = t });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        int net = 500;
        Entity Put(long type, float dx, float dy, float hp, StanceId stance = StanceId.Standing, float yaw = 0.35f)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, query.GroundHeightAt(x, y)),
                                                     Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = stance });
            world.AddComponent(e, new NetworkIdentity { Value = ++net });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = hp, Max = 100f });
            return e;
        }
        void Kill(Entity e) => world.SetComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
        var m1 = Put(TkbEntityTypes.Tank_M1Abrams, -22f, 0f, 100f);
        var bradley = Put(TkbEntityTypes.IFV_Bradley, -10f, 1f, 100f, yaw: 1.2f);
        var car = Put(TkbEntityTypes.Urban_CivilianCar, 2f, 0f, 100f, yaw: -0.4f);
        Put(TkbEntityTypes.Tank_T72, 14f, 0f, 100f);                                       // alive, for comparison
        Put(TkbEntityTypes.Infantry_Rifleman, -6f, -9f, 0f, StanceId.Standing, 0.9f);      // found dead: lying
        var falling = Put(TkbEntityTypes.Infantry_Rifleman, -3f, -9f, 100f, StanceId.Crouched, 0.9f);
        Put(TkbEntityTypes.Infantry_Rifleman, 0f, -9f, 100f, StanceId.Standing, 0.9f);     // alive

        // the kills happen at sim 0, through the production spawner (a crossing makes flames and smoke)
        At(0.0);
        var wrecks = new Hrot.Presentation.Tests.BurningWrecks(world);   // ⭐ CE-4660 — the kill lights the hull, the flames read its FireState
        void Tick()
        {
            wrecks.Execute(world, 0f);
            ((EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetCommandBuffer()).Playback(world);
        }
        Tick();
        Kill(m1); Kill(bradley); Kill(car);
        Tick();
        Assert.Equal(0, wrecks.Spawned);   // ⭐ CE-4635 — the wreck rule is retired: no effect entity; the flames below are drawn from each hull's FireState

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();   // a new window: the shared shader compiles in THIS context
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var effects = new Hrot.UI.Common.Effects.EffectLayer(() => world, () => tkb, bodies) { GroundHeight = query.GroundHeightAt };
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        canvas.AddLayer(effects);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        sw.Set(true, animate: false);
        var close = new CameraPose(new Vector3(spot.X - 6f, spot.Y - 2f, query.GroundHeightAt(spot.X, spot.Y)), 46f, MathF.PI * 0.72f, -0.30f);
        sw.Camera3D.Pose = close;

        // the falling man: seen alive at 7.7 s, dead from 8.0 s, drawn at 8.3 s — half-way down
        At(7.7);
        frame.Step(canvas.Draw);
        Kill(falling);
        At(8.0);
        frame.Step(canvas.Draw);
        At(8.3);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "wreck-1-burning-8s.png"));
        Assert.Equal(6, effects.Drawn);
        Assert.Equal(7, bodies.BodiesDrawn);
        Assert.Equal(0.5f, bodies.Falls.Dead(falling, 8.3).T, 2);

        // the riflemen up close: dead (lying, rifle dropped), falling, alive
        var men = new Vector2(spot.X - 3f, spot.Y - 9f);
        sw.Camera3D.Pose = new CameraPose(new Vector3(men, query.GroundHeightAt(men.X, men.Y)), 9f, MathF.PI * 0.62f, -0.45f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "wreck-2-riflemen-8s.png"));

        // a wreck up close, from the side
        var tank = world.GetComponentRO<SimTransform>(m1).Position;
        sw.Camera3D.Pose = new CameraPose(tank, 22f, MathF.PI * 0.85f, -0.22f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "wreck-3-m1-closeup-8s.png"));

        // later: the fire dying down at 52 s; at 150 s the flames are gone and the smoke is fading
        sw.Camera3D.Pose = close;
        At(52.0);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "wreck-4-dying-fire-52s.png"));
        Assert.Equal(6, effects.Drawn);
        At(150.0);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "wreck-5-fading-smoke-150s.png"));
        Assert.Equal(6, effects.Drawn);   // ⭐ CE-4635 — the flames burn as long as the hull's FireSeconds (a wheeled hull 10 min, a tracked one 30), each with its small smoke
        At(2000.0);
        frame.Step(canvas.Draw);
        Assert.Equal(0, effects.Drawn);   // every spot is out: nothing is drawn

        // the 2-D map at 8.3 s: the symbols (the production EntityPresentationGizmo) with the X on the three wrecks, the puffs from above
        At(8.3);
        var canvas2 = new MapCanvas(input: null);
        var cam2 = new MapCamera();
        const float zoom = 9f;
        var target = new Vector2(spot.X - 4f - 1280f / 2f / zoom, spot.Y - 3f + 800f / 2f / zoom);
        cam2.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        canvas2.Camera = cam2;
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus(), camera: cam2);
        canvas2.AddLayer(effects);
        canvas2.AddLayer(gizmos);
        var symbol = new Hrot.ScenarioEditor.Gizmos.EntityPresentationGizmo();
        foreach (var e in world.Query().With<NetworkIdentity>().With<SimTransform>().Build())
            symbol.Draw(world, e, buffer);
        gizmos.Update(0.016f);
        frame.Step(canvas2.Draw);
        frame.Step(canvas2.Draw);
        frame.Screenshot(Path.Combine(shots, "wreck-6-map2d-x-8s.png"));
    }

    /// <summary>
    /// ⭐ P1 (docs/DESIGN_Visual_Effects.md §8) — rounds on a real GL: a grenade mid-throw from a rifleman, a grenade LYING by a living
    /// soldier with its fuze burning, an 81 mm bomb on its way down, and a test MISSILE type (Munition.Visual Missile + smoke trail) —
    /// the bodies at least <see cref="Hrot.UI.Common.Effects.ProjectileLayer.MinPixels"/> tall; then the 2-D map with the projector's
    /// markers and the lying grenade's fuze seconds.
    /// </summary>
    [SkippableFact]
    public void P_Projectiles_AGrenadeFliesAndLies_ABombFalls_AMissileTrailsSmoke()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<SimVelocity>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
        var tkb = Map3DTests.BuiltIn();
        const long TestMissile = 6999;
        var missileType = new Fdp.Interfaces.TkbTemplate("Test ATGM", TestMissile);
        missileType.AddDescriptor(new MunitionVisualDto { Shape = MunitionShape.Missile, Length = 1.2f, Diameter = 0.14f, ColorHex = "#6B6E4A", SmokeTrail = true });
        tkb.Register(missileType);
        const long TestTracer = 6998;   // ⭐ P2 — a tracer bullet type (the TKB switch, PR-F)
        var tracerType = new Fdp.Interfaces.TkbTemplate("Test 7.62 tracer", TestTracer);
        tracerType.AddDescriptor(new MunitionVisualDto { Shape = MunitionShape.Bullet, Tracer = true });
        tkb.Register(tracerType);
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 3.3 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        void Soldier(float dx, float dy, StanceId stance, float yaw)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            world.AddComponent(e, new StanceIntent { TargetStance = stance });
        }
        Entity Round(long ammo, Vector3 at, Vector3 velocity, byte warhead, float fuze = 0f, Vector3 muzzle = default)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            world.AddComponent(e, new SimVelocity { Linear = velocity });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.BallisticProjectile
            {
                Ammo = ammo, Warhead = warhead, FuzeRemaining = fuze, PreviousPosition = at - velocity * 0.05f, Muzzle = muzzle,
            });
            return e;
        }
        const byte Grenade = Fdp.Toolkit.Combat.Components.WarheadRound.Arc | Fdp.Toolkit.Combat.Components.WarheadRound.TimeFuze
                           | Fdp.Toolkit.Combat.Components.WarheadRound.Area;
        Soldier(-8f, 0f, StanceId.Standing, 0f);       // the thrower
        Soldier(6f, 2f, StanceId.Crouched, MathF.PI);   // the one the grenade landed by
        var throwPoint = new Vector3(spot.X - 2f, spot.Y + 0.3f, G(spot.X - 2f, spot.Y) + 3.4f);
        Round(TkbEntityTypes.Munition_M67Grenade, throwPoint, new Vector3(9f, 0.5f, 1.5f), Grenade, 3.6f);
        Round(TkbEntityTypes.Munition_M67Grenade, new Vector3(spot.X + 4.5f, spot.Y + 0.5f, G(spot.X + 4.5f, spot.Y + 0.5f)), Vector3.Zero,
              (byte)(Grenade | Fdp.Toolkit.Combat.Components.WarheadRound.Landed), 2.7f);
        Round(TkbEntityTypes.Munition_81mmMortarHe, new Vector3(spot.X + 10f, spot.Y + 12f, G(spot.X, spot.Y) + 14f), new Vector3(20f, 4f, -45f),
              Fdp.Toolkit.Combat.Components.WarheadRound.Arc | Fdp.Toolkit.Combat.Components.WarheadRound.Area);
        // a machine-gun burst of tracers from the thrower toward the north-east, three rounds in the air, one slightly off (a miss)
        var mg = new Vector3(spot.X - 8f, spot.Y, G(spot.X - 8f, spot.Y) + 1.4f);
        foreach (var (range, off) in new[] { (60f, 0f), (110f, 0f), (160f, 4f) })
        {
            var dir = Vector3.Normalize(new Vector3(0.55f, 1f, 0.02f) + new Vector3(off * 0.004f, 0, 0));
            Round(TestTracer, mg + dir * range, dir * 850f, 0, muzzle: mg);
        }
        var missileAt = new Vector3(spot.X - 6f, spot.Y + 22f, G(spot.X, spot.Y) + 5f);
        Round(TestMissile, missileAt, new Vector3(160f, -10f, 0f), 0, muzzle: missileAt + new Vector3(-50f, 3f, -1f));

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        var rounds = new Hrot.UI.Common.Effects.ProjectileLayer(() => world, () => tkb, () => sw.Camera3D) { GroundHeight = G };
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        canvas.AddLayer(rounds);
        sw.Set(true, animate: false);

        // from the south, looking north: the soldiers in front, the bomb falling above them, the missile crossing behind
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 2f, spot.Y + 10f, G(spot.X, spot.Y) + 5f), 36f, MathF.PI * 0.5f, -0.12f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "rounds-1-overview.png"));
        Assert.Equal(7, rounds.Drawn);

        // close on the throw and the lying grenade, at the soldiers' height
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 1f, spot.Y + 0.5f, G(spot.X, spot.Y) + 1.6f), 9f, MathF.PI * 0.5f, -0.12f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "rounds-2-grenade-close.png"));

        // 2-D: the projector's streaks, markers and the lying grenade's fuze seconds
        var canvas2 = new MapCanvas(input: null);
        var cam2 = new MapCamera();
        const float zoom = 14f;
        var target = new Vector2(spot.X + 2f - 1280f / 2f / zoom, spot.Y + 8f + 800f / 2f / zoom);
        cam2.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        canvas2.Camera = cam2;
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus(), camera: cam2);
        canvas2.AddLayer(gizmos);
        var projector = new Hrot.ScenarioEditor.Gizmos.ProjectilePresentationGizmo();
        foreach (var e in world.Query().With<Fdp.Toolkit.Combat.Components.BallisticProjectile>().With<SimTransform>().Build())
            projector.Draw(world, e, buffer);
        gizmos.Update(0.016f);
        frame.Step(canvas2.Draw);
        frame.Step(canvas2.Draw);
        frame.Screenshot(Path.Combine(shots, "rounds-3-map2d.png"));
    }

    /// <summary>
    /// ⭐ WL-6 (docs/DESIGN_Weapon_Layers.md W-13, R-272) — soldiers in the weapon brain's postures on a real GL: at ease (rifle low),
    /// ready (at the chest), aimed (shouldered; one turned toward a target off to his left, the other straight ahead), crouched aimed,
    /// prone; a soldier RUNNING (leaning forward, arms on the rifle) and a civilian walking (arms swinging).
    /// </summary>
    [SkippableFact]
    public void WL6_SoldiersHoldTheirRiflesInTheWeaponBrainsPosture()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        double now = 1.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        var foe = world.CreateEntity();   // what the turned soldier aims at — off to his left, not drawn (no TKB identity)
        world.AddComponent(foe, new SimTransform { Position = new Vector3(spot.X + 6f, spot.Y + 30f, G(spot.X, spot.Y)), Rotation = Quaternion.Identity });
        Entity Person(float dx, float dy, long type, StanceId stance, Fdp.Toolkit.Combat.Components.WeaponPostureKind posture, Entity aimAt = default)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // all face +x (east)
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = stance });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = posture, Target = aimAt });
            return e;
        }
        const long Rifleman = TkbEntityTypes.Infantry_Rifleman;
        Person(0f, 6f, Rifleman, StanceId.Standing, Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase);
        Person(0f, 3f, Rifleman, StanceId.Standing, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready);
        Person(0f, 0f, Rifleman, StanceId.Standing, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed);   // aimed, at nothing placed: straight ahead
        Person(0f, -3f, Rifleman, StanceId.Standing, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, foe);
        Person(0f, -6f, Rifleman, StanceId.Crouched, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed);
        Person(1.5f, -9f, Rifleman, StanceId.Prone, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed);
        var runner = Person(-5f, 1.5f, Rifleman, StanceId.Standing, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready);
        var glider = Person(-5f, -1.5f, Rifleman, StanceId.Standing, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed);   // ⭐ WL-6c — the glide
        var walker = Person(-5f, -4.5f, TkbEntityTypes.Civilian_AdultMale, StanceId.Standing, Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        // from the south-east, a little above them: they face east, so this is a front three-quarter view — the rifles and arms read
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 1f, spot.Y - 1.5f, G(spot.X, spot.Y) + 1.0f), 12f, MathF.PI * 0.80f, -0.10f);

        // the runner at 6 m/s and the walker at 1.4 m/s, over a few frames of sim time, so the gait and the lean are live
        void Move(Entity e, float speed, double dt)
        {
            var tf = world.GetComponent<SimTransform>(e);
            tf.Position += new Vector3(speed * (float)dt, 0f, 0f);
            tf.Position = tf.Position with { Z = G(tf.Position.X, tf.Position.Y) };
            world.SetComponent(e, tf);
        }
        for (int i = 0; i < 9; i++)
        {
            now += 1.0 / 30.0;
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
            Move(runner, 6f, 1.0 / 30.0);
            Move(walker, 1.4f, 1.0 / 30.0);
            Move(glider, 1.2f, 1.0 / 30.0);
            frame.Step(canvas.Draw);
        }
        frame.Screenshot(Path.Combine(shots, "posture-1-side.png"));
        Assert.Equal(9, bodies.BodiesDrawn);

        // closer, side-on from the south, on the aimed pair (the one turned toward the target on his left) and the crouched one
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 0.3f, spot.Y - 3f, G(spot.X, spot.Y) + 1.1f), 6.5f, MathF.PI * 0.62f, -0.08f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "posture-2-aimed-close.png"));

        // ⭐ WL-6c — side-on, low: the athletic stance (knees bent, feet staggered) and the glide (aimed, walking, short steps)
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 2.5f, spot.Y - 1f, G(spot.X, spot.Y) + 0.8f), 7.5f, MathF.PI * 0.5f, -0.04f);
        for (int i = 0; i < 4; i++)
        {
            now += 1.0 / 30.0;
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
            Move(glider, 1.2f, 1.0 / 30.0);
            Move(runner, 6f, 1.0 / 30.0);
            Move(walker, 1.4f, 1.0 / 30.0);
            frame.Step(canvas.Draw);
        }
        frame.Screenshot(Path.Combine(shots, "posture-3-athletic-and-glide.png"));

        // the prone soldier, close: side-on, then from the front-left (the arms and the rifle)
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 2.0f, spot.Y - 9f, G(spot.X, spot.Y) + 0.15f), 2.6f, MathF.PI * 0.5f, -0.18f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "posture-4-prone-side.png"));
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 2.0f, spot.Y - 9f, G(spot.X, spot.Y) + 0.15f), 2.4f, MathF.PI * 0.85f, -0.30f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "posture-5-prone-front.png"));

        // ⭐ WL-6d — a crawling soldier (0.6 m/s), side-on, at two points of the cycle: left elbow forward, then right
        var crawler = Person(4f, -12f, Rifleman, StanceId.Prone, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready);
        // from above and behind-left: a crawl reads by its limbs spreading and drawing in, which a low camera hides behind the body
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 4.4f, spot.Y - 12f, G(spot.X, spot.Y) + 0.1f), 3.2f, MathF.PI * 0.20f, -0.95f);
        void CrawlFrames(int n)
        {
            for (int i = 0; i < n; i++)
            {
                now += 1.0 / 60.0;
                world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
                Move(crawler, 0.6f, 1.0 / 60.0);
                frame.Step(canvas.Draw);
            }
        }
        CrawlFrames(18);   // 0.18 m: about a quarter of a cycle
        frame.Screenshot(Path.Combine(shots, "posture-6-crawl-a.png"));
        CrawlFrames(35);   // half a cycle on
        frame.Screenshot(Path.Combine(shots, "posture-7-crawl-b.png"));
    }

    /// <summary>
    /// ⭐⭐ CE-1081 … CE-1084 (docs/DESIGN_Map_3D_Mode.md §6m) — the (V) acceptance, a real frame: a soldier CARRYING a casualty across his
    /// shoulders and one DRAGGING another on his back (both walking east, the casualties placed as the sim places them), a WOUNDED soldier
    /// limping, one DOWN on his back, and a doors-off Black Hawk hovering 2 m up with riders in both doors, legs out — then one of them
    /// leaves his seat and is caught mid-jump. Screenshots: <c>held-1-carried-dragged.png</c>, <c>held-2-wounded-down.png</c>,
    /// <c>held-3-doors-off.png</c>, <c>held-4-jump.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1081_V_TheCarried_TheDragged_TheWounded_TheDown_AndRidersInTheDoors()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        double now = 1.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        Entity Person(float dx, float dy, float health = 100f)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // all face +x
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, WoundedSpeedFactor = 0.6f });
            return e;
        }
        void Hold(Entity carrier, Entity casualty, Fdp.Toolkit.Behavior.Components.CarryMode mode)
        {
            world.AddComponent(carrier, new Fdp.Toolkit.Behavior.Components.PersonCarrier { CarrySpeedFactor = 0.5f, DragSpeedFactor = 0.3f, DragBehindMetres = 1f });
            var list = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 };
            list.Passengers[0] = casualty;   // ⭐ CE-1085 — as the sim lists him
            list.SetMode(0, mode);
            world.AddComponent(carrier, list);
            world.AddComponent(casualty, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = carrier, Exposed = 1, Mode = mode });
        }
        var bearer = Person(0f, 3f);
        var carried = Person(0f, 3f, health: 20f);
        Hold(bearer, carried, Fdp.Toolkit.Behavior.Components.CarryMode.Carried);
        var puller = Person(0f, 0f);
        var dragged = Person(-1f, 0f, health: 20f);
        Hold(puller, dragged, Fdp.Toolkit.Behavior.Components.CarryMode.Dragged);
        var limper = Person(-1f, -3f, health: 50f);
        Person(1.5f, -6f, health: 20f);   // down

        // the sim's EmbarkedStateSystem places the casualties: carried at the carrier, dragged 1 m behind him
        void Walk(Entity e, float speed, double dt)
        {
            var tf = world.GetComponent<SimTransform>(e);
            tf.Position += new Vector3(speed * (float)dt, 0f, 0f);
            tf.Position = tf.Position with { Z = G(tf.Position.X, tf.Position.Y) };
            world.SetComponent(e, tf);
        }
        void Follow(Entity casualty, Entity carrier, float behind)
        {
            var c = world.GetComponent<SimTransform>(carrier);
            world.SetComponent(casualty, new SimTransform { Position = c.Position - new Vector3(behind, 0f, 0f), Rotation = c.Rotation });
        }

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        // front three-quarter, from the south-east: the carried man across the shoulders, the dragged one on his back behind his puller
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 0.5f, spot.Y + 1.0f, G(spot.X, spot.Y) + 1.0f), 9f, MathF.PI * 0.78f, -0.18f);
        for (int i = 0; i < 9; i++)
        {
            now += 1.0 / 30.0;
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
            Walk(bearer, 1.5f, 1.0 / 30.0); Follow(carried, bearer, 0f);
            Walk(puller, 1.0f, 1.0 / 30.0); Follow(dragged, puller, 1f);
            Walk(limper, 0.8f, 1.0 / 30.0);
            frame.Step(canvas.Draw);
        }
        frame.Screenshot(Path.Combine(shots, "held-1-carried-dragged.png"));
        Assert.Equal(6, bodies.BodiesDrawn);
        Assert.Equal(CarriageKind.Carried, Carriage.Of(world, carried, tkb).Kind);

        // close and side-on from the north (the carrier walks east, left to right): the casualty across his shoulders
        var bearerAt = world.GetComponent<SimTransform>(bearer).Position;
        sw.Camera3D.Pose = new CameraPose(bearerAt + new Vector3(0f, 0f, 1.2f), 4.2f, -MathF.PI * 0.42f, -0.12f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "held-1b-carried-close.png"));

        // side-on from the south, low: the limp (bent, short steps) and the man down
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 0.5f, spot.Y - 4.5f, G(spot.X, spot.Y) + 0.7f), 7f, MathF.PI * 0.5f, -0.10f);
        for (int i = 0; i < 4; i++)
        {
            now += 1.0 / 30.0;
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
            Walk(limper, 0.8f, 1.0 / 30.0);
            frame.Step(canvas.Draw);
        }
        frame.Screenshot(Path.Combine(shots, "held-2-wounded-down.png"));

        // ⭐ CE-1083 — a doors-off Black Hawk hovering 2 m above the ground 25 m north, three riders in each door, legs out
        float hx = spot.X + 5f, hy = spot.Y + 25f;
        var heli = world.CreateEntity();
        world.AddComponent(heli, new SimTransform { Position = new Vector3(hx, hy, G(hx, hy) + 1.75f + 2f), Rotation = Quaternion.Identity });
        world.AddComponent(heli, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Heli_UH60_DoorsOff) });
        var riders = new List<Entity>();
        foreach (byte seat in new byte[] { 0, 1, 2, 4, 5, 6 })
        {
            var r = Person(5f, 25f);
            world.SetComponent(r, world.GetComponent<SimTransform>(heli));   // the sim keeps a rider at the vehicle's reference point
            world.AddComponent(r, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = heli, Exposed = 1, Seat = seat });
            riders.Add(r);
        }
        sw.Camera3D.Pose = new CameraPose(new Vector3(hx + 0.5f, hy, G(hx, hy) + 3f), 16f, MathF.PI * 0.70f, -0.12f);
        for (int i = 0; i < 3; i++)
        {
            now += 1.0 / 30.0;
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
            frame.Step(canvas.Draw);
        }
        frame.Screenshot(Path.Combine(shots, "held-3-doors-off.png"));
        Assert.All(riders, r => Assert.Equal(CarriageKind.Seated, Carriage.Of(world, r, tkb).Kind));

        // ⭐ CE-1084 — the forward left rider leaves his seat: the sim puts him beside the hovering helicopter, on the ground; he is
        //   drawn falling from the door
        var jumper = riders[0];
        world.RemoveComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(jumper);
        world.SetComponent(jumper, new SimTransform { Position = new Vector3(hx + 2.4f, hy + 3.5f, G(hx + 2.4f, hy + 3.5f)), Rotation = Quaternion.Identity });
        // from the north (the left door's side), on the jumper: mid-air below the door
        sw.Camera3D.Pose = new CameraPose(new Vector3(hx + 2.4f, hy + 3.5f, G(hx, hy) + 1.8f), 9f, -MathF.PI * 0.40f, -0.05f);
        now += 1.0 / 30.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
        frame.Step(canvas.Draw);
        now += 0.20;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "held-4-jump.png"));
        Assert.Equal(1, bodies.JumpsDrawn);
    }

    /// <summary>
    /// ⭐ LR-3 (docs/DESIGN_Visual_Effects.md §8.5, R-271) — what a DUMB VIEWER draws: no combat state at all (BallisticProjectile is not
    /// even registered), only replicated rounds — <c>LightweightRound</c> + the munition type + position + velocity, as the
    /// EntityMaster / WorldPos ingress leaves them. The built-in types: a 5.56 tracer burst, a 120 mm APFSDS-T, an RPG-7 and a TOW with
    /// their smoke, an 81 mm bomb falling and an M67 lying (a viewer knows no fuze); then the 2-D map's <c>LightweightRoundGizmo</c>.
    /// </summary>
    [SkippableFact]
    public void LR_AViewerDrawsReplicatedRounds_FromMasterAndPositionOnly()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<SimVelocity>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.LightweightRound>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 3.3 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        void Soldier(float dx, float dy, StanceId stance, float yaw)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            world.AddComponent(e, new StanceIntent { TargetStance = stance });
        }
        int sent = 0;
        void Replicated(long type, Vector3 at, Vector3 velocity)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            world.AddComponent(e, new SimVelocity { Linear = velocity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, default(Fdp.Toolkit.Replication.Components.LightweightRound));
            sent++;
        }
        Soldier(-8f, 0f, StanceId.Standing, 0f);
        Soldier(6f, 2f, StanceId.Crouched, MathF.PI);
        var mg = new Vector3(spot.X - 8f, spot.Y, G(spot.X - 8f, spot.Y) + 1.4f);
        foreach (var range in new[] { 40f, 75f, 110f })
        {
            var dir = Vector3.Normalize(new Vector3(0.55f, 1f, 0.02f));
            Replicated(TkbEntityTypes.Munition_556Tracer, mg + dir * range, dir * 900f);
        }
        Replicated(TkbEntityTypes.Munition_120mmApfsds, new Vector3(spot.X - 30f, spot.Y + 30f, G(spot.X, spot.Y) + 2.5f), new Vector3(1650f, 0f, 0f));
        Replicated(TkbEntityTypes.Munition_Rpg7Rocket, new Vector3(spot.X + 2f, spot.Y + 16f, G(spot.X, spot.Y) + 3f), new Vector3(-110f, 8f, 1f));
        Replicated(TkbEntityTypes.Munition_TowMissile, new Vector3(spot.X - 8f, spot.Y + 24f, G(spot.X, spot.Y) + 6f), new Vector3(180f, -6f, 0f));
        Replicated(TkbEntityTypes.Munition_81mmMortarHe, new Vector3(spot.X + 10f, spot.Y + 12f, G(spot.X, spot.Y) + 14f), new Vector3(20f, 4f, -45f));
        Replicated(TkbEntityTypes.Munition_M67Grenade, new Vector3(spot.X + 4.5f, spot.Y + 0.5f, G(spot.X + 4.5f, spot.Y + 0.5f)), Vector3.Zero);
        Replicated(TkbEntityTypes.Munition_556Ball, mg + new Vector3(0, 30, 0), new Vector3(0, 900, 0));   // never sent for real; drawn as nothing

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        var rounds = new Hrot.UI.Common.Effects.ProjectileLayer(() => world, () => tkb, () => sw.Camera3D) { GroundHeight = G };
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        canvas.AddLayer(rounds);
        sw.Set(true, animate: false);

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 2f, spot.Y + 10f, G(spot.X, spot.Y) + 5f), 40f, MathF.PI * 0.5f, -0.12f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "lr-1-viewer-overview.png"));
        Assert.Equal(sent - 1, rounds.Drawn);                                    // all but the ball
        Assert.Equal(2, bodies.BodiesDrawn);                                        // ⛔ the two soldiers only — no round as a purple box

        var canvas2 = new MapCanvas(input: null);
        var cam2 = new MapCamera();
        const float zoom = 12f;
        var target = new Vector2(spot.X + 2f - 1280f / 2f / zoom, spot.Y + 12f + 800f / 2f / zoom);
        cam2.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        canvas2.Camera = cam2;
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus(), camera: cam2);
        canvas2.AddLayer(gizmos);
        var projector = new Hrot.ScenarioEditor.Gizmos.LightweightRoundGizmo();
        foreach (var e in world.Query().With<Fdp.Toolkit.Replication.Components.LightweightRound>().With<SimTransform>().Build())
            projector.Draw(world, e, buffer);
        gizmos.Update(0.016f);
        frame.Step(canvas2.Draw);
        frame.Step(canvas2.Draw);
        frame.Screenshot(Path.Combine(shots, "lr-2-viewer-map2d.png"));
    }

    /// <summary>
    /// ⭐ CE-1034 H3b + H5d — a REAL height-grid terrain through the 3-D map: highway-rest's relief, the overpass (a deck 6 m up on two
    /// ramps) over the highway, a car on the deck and a truck on the highway under it. 📄 docs/DESIGN_Terrain_Height.md §3.4, §5.
    /// </summary>
    [SkippableFact]
    public void H5d_HighwayRest_In3D_DrawsTheReliefTheOverpassAndBothLevels()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.HighwayRest();
        Assert.NotNull(Fdp.Toolkit.Terrain.TerrainTestGrid.Grid(terrain));
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        var tkb = Map3DTests.BuiltIn();
        var query = WorldQuery.Of(world)!;
        void Put(long type, float x, float y, float z, float yaw)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, z), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
        }
        float g = query.GroundHeightAt(200f, 150f);
        Put(TkbEntityTypes.Urban_CivilianCar, 200f, 147f, query.SurfaceZ(200f, 147f, g + 6f), MathF.PI / 2f);   // on the deck
        Put(TkbEntityTypes.Truck_HMMWV, 196f, 152f, g, 0f);                                                          // under it, on the highway
        Put(TkbEntityTypes.Urban_CivilianCar, 200f, 115f, query.SurfaceZ(200f, 115f, g + 3f), MathF.PI / 2f);   // half-way up the ramp

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();   // a new window: the shared shader compiles in THIS context
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var terrainLayer = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        canvas.AddLayer(terrainLayer);
        canvas.AddLayer(bodies);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        sw.Set(true, animate: false);
        // from the south-west, looking along the highway at the overpass
        sw.Camera3D.Pose = new CameraPose(new Vector3(200f, 150f, g + 3f), 75f, MathF.PI * 0.18f, -0.32f);
        frame.Step(canvas.Draw);
        StepUntil(frame, canvas, () => terrainLayer.TriangleCount > 2000);   // CE-1394: the mesh is built on a worker (the hilly apron, CE-4122, made it a little bigger)
        frame.Step(canvas.Draw);
        string png = Path.Combine(shots, "map3d-9-highway-rest.png");
        frame.Screenshot(png);

        Assert.True(terrainLayer.TriangleCount > 2000, $"terrain triangles: {terrainLayer.TriangleCount}");
        Assert.Equal(3, bodies.BodiesDrawn);
        // the relief and the overpass drew: ground green fills the lower half, the deck/ramp surfaces show over it
        var image = Raylib.LoadImage(png);
        try
        {
            int ground = 0, deck = 0;
            for (int y = 400; y < 800; y += 4)
                for (int x = 0; x < 1280; x += 4)
                {
                    var c = Raylib.GetImageColor(image, x, y);
                    if (c.G > c.R + 15 && c.G > c.B + 15) ground++;
                    if (IsSlate(c)) deck++;   // ⭐ CE-1341 — the deck is a roof surface: slate grey now, not red
                }
            Assert.True(ground > 5000, $"ground pixels {ground}");
            Assert.True(deck > 300, $"overpass pixels {deck}");
        }
        finally { Raylib.UnloadImage(image); }
    }

    /// <summary>⭐ CE-4404 — Units ▸ Labels hides the entity cards on the map, 2-D AND 3-D, through the REAL chain (the layer gizmo's mask → the buffer → the renderer → the card pass):
    /// 🔒 user, 2026-11-10: <i>"unticking Labels leaves the labels / cards over the entities shown"</i>. Counts the cards drawn with the box on, then off, in each view.</summary>
    [SkippableFact]
    public void CE4404_TheLabelsCheckbox_HidesTheCards_In2DAnd3D()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var frame = UiFrameHarness.Begin(1280, 800);
        using var world = new EntityRepository();
        world.SetSingletonManaged(new Hrot.Common.Orders.OrdersOffered());
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        const float zoom = 4f;
        var target = new Vector2(-1280f / 2f / zoom, 800f / 2f / zoom);
        two.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        canvas.Camera = two;
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var layers = new Hrot.Common.Diagnostics.Gizmos.LayerControlGizmo(7, new Fdp.Core.FdpEventBus(), new StructEdit.Reflection.ComponentEditServiceBuilder().Build(), settings: new Fdp.Toolkit.Diagnostics.Gizmos.Settings.GizmoSettingsRegistry());
        var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus(), camera: two) { CurrentCamera = () => canvas.Camera };
        canvas.AddLayer(gizmos);
        var sw = new MapViewSwitch(canvas, two);
        layers.Is3D = () => sw.Is3D;

        int Cards(bool is3D)
        {
            sw.Set(is3D, animate: false);
            if (is3D) sw.Camera3D.Pose = new CameraPose(new Vector3(-100f, -60f, 40f), 60f, MathF.PI * 0.5f, -0.6f);
            int drawn = 0;
            for (int i = 0; i < 3; i++)
            {
                buffer.Clear();
                layers.UpdateAndDraw(world, 0.016f, buffer);   // the mask, as the global gizmo manager runs it
                buffer.DrawSpatialAnchor(77, -100f, -30f, 0f, 0f, 0f, 0f);
                var card = Fdp.Toolkit.Diagnostics.Gizmos.EntityCards.Card(buffer, 77, Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.Labels);
                card.Row(0).Frame(new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(90, 150, 255));
                card.Row(20).Text("M1A2 #77", new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(240, 240, 240));
                gizmos.Update(0.016f);
                frame.Step(canvas.Draw);
                drawn = gizmos.Cards.CardsDrawn;
            }
            return drawn;
        }
        void Untick(bool is3D)
        {
            var dto = new Hrot.Common.Diagnostics.Gizmos.LayerControlDto { View = is3D ? Hrot.Common.Diagnostics.Gizmos.LayerControlSets.View3D : Hrot.Common.Diagnostics.Gizmos.LayerControlSets.View2D, Units = { Labels = false } };
            using var s = new StructEdit.Reflection.ComponentEditServiceBuilder().Build().Open(dto, typeof(Hrot.Common.Diagnostics.Gizmos.LayerControlDto));
            layers.OnStructUpdate(StructEdit.Json.EditSessionJsonExtensions.ToJson(s));
        }
        Assert.Equal(1, Cards(false));
        Untick(false);
        Assert.Equal(0, Cards(false));
        Assert.Equal(1, Cards(true));   // the 3-D set is its own: still ticked
        Untick(true);
        Assert.Equal(0, Cards(true));
    }

    /// <summary>A RIDGE for <see cref="CE4582_TheCardsHideBehindTheRidge_TheSelectedOneAndTheToggleOff_DoNot"/>: a long low wall across the view, drawn in
    /// the 3-D pass with depth (as the terrain is).</summary>
    private sealed class Ridge : Fdp.Toolkit.Vis2D.Abstractions.IMapLayer
    {
        public float Y = 10f, Height = 7f;
        public string Name => "Ridge";
        public int LayerBitIndex => -1;
        public bool Has3D => true;
        public void Update(float dt) { }
        public void Draw(Fdp.Toolkit.Vis2D.Abstractions.RenderContext ctx) { }
        public void Draw3D(Fdp.Toolkit.Vis2D.Abstractions.RenderContext ctx) => Raylib.DrawCube(HrotToRaylib.Position(new Vector3(0f, Y, Height / 2f)), 200f, Height, 1f, new Color(40, 120, 40, 255));
        public bool HandleInput(Vector2 worldPos, Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton button, bool isPressed) => false;
        public Entity? PickEntity(Vector2 worldPos) => null;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4582</c> (docs/DESIGN_Map_3D_Mode.md §6am, acceptance 1 and 5) — through the REAL chain (the layer gizmo's row → the buffer's bit → the
    /// overlay's occlusion scope → the card renderer and the label overlay): a unit BEYOND a ridge has its card cut at the ridge line — the part above it
    /// drawn, nothing below; a unit in FRONT keeps its whole card; the SELECTED unit beyond the ridge keeps its whole card (D-4); a place label beyond the
    /// ridge is cut the same way (D-8); with Units ▸ Hide labels behind terrain unticked every card is drawn whole (M13, today).
    /// 🔴 Red-proofs (compile): <c>Occlusion3D.Begin</c> not called ⇒ the magenta card below the ridge line; <c>AlwaysOnTop</c> not consulted ⇒ the
    /// yellow card cut.
    /// </summary>
    [SkippableFact]
    public void CE4582_TheCardsHideBehindTheRidge_TheSelectedOneAndTheToggleOff_DoNot()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        using var frame = UiFrameHarness.Begin(1280, 800);
        using var world = new EntityRepository();
        world.SetSingletonManaged(new Hrot.Common.Orders.OrdersOffered());
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var layers = new Hrot.Common.Diagnostics.Gizmos.LayerControlGizmo(7, new Fdp.Core.FdpEventBus(), new StructEdit.Reflection.ComponentEditServiceBuilder().Build(), settings: new Fdp.Toolkit.Diagnostics.Gizmos.Settings.GizmoSettingsRegistry());
        var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus(), camera: two) { CurrentCamera = () => canvas.Camera };
        // the production wiring (MapInteractionPack.AttachMapLayers): the switch is the buffer's bit, the selection always on top
        gizmos.Occlusion3D.Enabled = () => buffer.IsLayerActive(Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.HideLabelsBehindTerrain);
        const long Behind = 301, Front = 302, Selected = 303;
        gizmos.Cards.AlwaysOnTop = id => id == Selected;
        canvas.AddLayer(new Ridge());
        canvas.AddLayer(gizmos);
        var sw = new MapViewSwitch(canvas, two);
        layers.Is3D = () => sw.Is3D;
        sw.Set(true, animate: false);
        // looking north, a little down, from 60 m south of the origin; the ridge 10 m north of it, 7 m high
        sw.Camera3D.Pose = new CameraPose(Vector3.Zero, 60f, MathF.PI * 0.5f, -0.15f);

        var magenta = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(255, 0, 255);
        var cyan = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(0, 255, 255);
        var yellow = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(255, 230, 0);
        var white = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(240, 240, 240);
        void Card(long id, Vector3 at, Fdp.Toolkit.Diagnostics.Gizmos.Rgba32 side)
        {
            buffer.DrawSpatialAnchor((int)id, at.X, at.Y, at.Z, 0f, 0f, 0f);
            var card = Fdp.Toolkit.Diagnostics.Gizmos.EntityCards.Card(buffer, (int)id, Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.Labels);
            card.Row(0).Frame(side, backgroundAlpha: 0);
            for (byte r = 20; r < 25; r++) card.Row(r).Text("Bravo 1-2", white);   // a tall card: the ridge line crosses it
        }
        Image Shot(string name)
        {
            for (int i = 0; i < 3; i++)
            {
                buffer.Clear();
                layers.UpdateAndDraw(world, 0.016f, buffer);   // the mask, as the global gizmo manager runs it
                Card(Behind, new Vector3(-14f, 30f, 0f), magenta);
                Card(Front, new Vector3(14f, -20f, 0f), cyan);
                Card(Selected, new Vector3(14f, 30f, 0f), yellow);
                // a PLACE label beyond the ridge (D-8): orange, big
                buffer.DrawText(-34f, 30f, new Fdp.Core.FixedString32("WP 7"), new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(255, 140, 0), fontSizePx: 40f);
                gizmos.Update(0.016f);
                frame.Step(canvas.Draw);
            }
            string png = Path.Combine(shots, name);
            frame.Screenshot(png);
            return Raylib.LoadImage(png);
        }

        var cam = sw.Camera3D;
        int bx = (int)cam.WorldToScreen(new Vector3(-14f, 30f, 2f)).X, fx = (int)cam.WorldToScreen(new Vector3(14f, -20f, 2f)).X, sx = (int)cam.WorldToScreen(new Vector3(14f, 30f, 2f)).X;
        int lx = (int)cam.WorldToScreen(new Vector3(-34f, 30f, 0f)).X;

        var on = Shot("ce4582-hidden-behind-ridge.png");
        Untick();
        var off = Shot("ce4582-toggle-off.png");
        try
        {
            int top = RidgeTop(on, bx);
            Assert.True(top > 0, "the ridge must draw (fixture)");
            var bOn = Count(on, 255, 0, 255, bx - 80, bx + 80, top);
            var bOff = Count(off, 255, 0, 255, bx - 80, bx + 80, top);
            Assert.True(bOff.Below > 0 && bOff.Above > 0, $"fixture: the ridge line must cross the card beyond it (toggle off: above {bOff.Above}, below {bOff.Below})");
            Assert.True(bOn.Above > 0, $"the part of the card ABOVE the ridge line is drawn (above {bOn.Above})");
            Assert.Equal(0, bOn.Below);   // ⭐ D-1 — below the ridge line: hidden
            var fOn = Count(on, 0, 255, 255, fx - 80, fx + 80, 0); var fOff = Count(off, 0, 255, 255, fx - 80, fx + 80, 0);
            Assert.True(fOn.Below > 0 && fOn.Below == fOff.Below, $"a unit in FRONT keeps its whole card (on {fOn.Below}, off {fOff.Below})");
            var sOn = Count(on, 255, 230, 0, sx - 80, sx + 80, 0); var sOff = Count(off, 255, 230, 0, sx - 80, sx + 80, 0);
            Assert.True(sOn.Below > 0 && sOn.Below == sOff.Below, $"⭐ D-4 — the SELECTED unit beyond the ridge keeps its whole card (on {sOn.Below}, off {sOff.Below})");
            int ltop = RidgeTop(on, lx);
            // in FRONT of the ridge's face only (below the wall there is open sky: nothing stands in front of the label there, so it shows — rightly)
            int lbottom = RidgeBottom(on, lx);
            int lInOff = CountIn(off, 255, 140, 0, lx - 120, lx + 120, ltop + 2, lbottom - 2), lInOn = CountIn(on, 255, 140, 0, lx - 120, lx + 120, ltop + 2, lbottom - 2);
            Assert.True(lInOff > 0, $"fixture: the place label lies over the ridge's face (off: {lInOff})");
            Assert.Equal(0, lInOn);   // ⭐ D-8 — a place label beyond the ridge is cut the same way
            Assert.True(gizmos.Occlusion3D.Tested == 0, "the toggle OFF frame opens no scope");
        }
        finally { Raylib.UnloadImage(on); Raylib.UnloadImage(off); }

        // ⭐ D-10 (R-2084) — the scope adds 0 B per steady frame: the overlay pass allocates the same with it as without it
        long Overlay()
        {
            long delta = 0;
            frame.Step(() => { canvas.Draw(); var ctx = new Fdp.Toolkit.Vis2D.Abstractions.RenderContext { VisibleLayersMask = uint.MaxValue }; long a0 = GC.GetAllocatedBytesForCurrentThread(); gizmos.DrawOverlay(ctx); delta = GC.GetAllocatedBytesForCurrentThread() - a0; });
            return delta;
        }
        for (int i = 0; i < 5; i++) Overlay();
        long without = Overlay();
        gizmos.Occlusion3D.Enabled = () => true;
        for (int i = 0; i < 5; i++) Overlay();
        long with = Overlay();
        Assert.True(gizmos.Occlusion3D.Tested > 0, "the measured frame opened the scope");
        Assert.True(with <= without, $"the occlusion scope allocated {with - without} B more per frame (with {with}, without {without})");

        void Untick()
        {
            var dto = new Hrot.Common.Diagnostics.Gizmos.LayerControlDto { View = Hrot.Common.Diagnostics.Gizmos.LayerControlSets.View3D, Units = { HideLabelsBehindTerrain = false } };
            using var s = new StructEdit.Reflection.ComponentEditServiceBuilder().Build().Open(dto, typeof(Hrot.Common.Diagnostics.Gizmos.LayerControlDto));
            layers.OnStructUpdate(StructEdit.Json.EditSessionJsonExtensions.ToJson(s));
        }
    }

    private static bool IsRgb(Color c, int r, int g, int b) => Math.Abs(c.R - r) < 40 && Math.Abs(c.G - g) < 40 && Math.Abs(c.B - b) < 40;

    /// <summary>The ridge's top edge in a column: the first ridge-green pixel from the top (−1 = none).</summary>
    private static int RidgeTop(Image img, int x)
    {
        for (int y = 0; y < img.Height; y++) if (IsRgb(Raylib.GetImageColor(img, x, y), 40, 120, 40)) return y;
        return -1;
    }

    /// <summary>The ridge's bottom edge in a column: the last ridge-green pixel (−1 = none).</summary>
    private static int RidgeBottom(Image img, int x)
    {
        for (int y = img.Height - 1; y >= 0; y--) if (IsRgb(Raylib.GetImageColor(img, x, y), 40, 120, 40)) return y;
        return -1;
    }

    /// <summary>Pixels of one colour in columns [x0, x1) and rows [y0, y1].</summary>
    private static int CountIn(Image img, int r, int g, int b, int x0, int x1, int y0, int y1)
    {
        int n = 0;
        for (int y = Math.Max(0, y0); y <= Math.Min(img.Height - 1, y1); y++)
            for (int x = Math.Max(0, x0); x < Math.Min(img.Width, x1); x++)
                if (IsRgb(Raylib.GetImageColor(img, x, y), r, g, b)) n++;
        return n;
    }

    /// <summary>Pixels of one colour in columns [x0, x1) above and below a row (±1 px of the row itself not counted).</summary>
    private static (int Above, int Below) Count(Image img, int r, int g, int b, int x0, int x1, int row)
    {
        int above = 0, below = 0;
        for (int y = 0; y < img.Height; y++)
            for (int x = Math.Max(0, x0); x < Math.Min(img.Width, x1); x++)
                if (IsRgb(Raylib.GetImageColor(img, x, y), r, g, b)) { if (y < row - 1) above++; else if (y > row + 1) below++; }
        return (above, below);
    }

    /// <summary>
    /// ⭐ CE-1040 — the 2-D map draws NORTH UP (docs/DESIGN_Map_North_Up.md): a red filled triangle north of the centre lands in
    /// the top half of the picture, a blue box south of it in the bottom half, and both SURVIVE the mirror (back-face culling is
    /// off for the 2-D pass, N4); the gizmo text draws (N3).
    /// </summary>
    [SkippableFact]
    public void CE1040_The2DMap_DrawsNorthUp_AndFilledShapesAndTextSurviveTheMirror()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();   // a new window: the shared shader compiles in THIS context
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        const float zoom = 4f;
        var target = new Vector2(-1280f / 2f / zoom, 800f / 2f / zoom);   // centre (0, 0), north-up: the top edge is north
        two.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        canvas.Camera = two;
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus(), camera: two);
        canvas.AddLayer(gizmos);
        var red = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(230, 30, 30);
        var blue = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(30, 60, 230);
        // a CCW triangle (as world data usually is) north of the centre
        buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeFilledTriangle(new Vector2(-20, 40), new Vector2(20, 40), new Vector2(0, 70), red));
        buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeBox2D(new Vector2(0f, -50f), new Vector2(20f, 10f), blue,
            sizeMode: Fdp.Toolkit.Diagnostics.Gizmos.SizeMode.WorldMeters, fillColor: blue));
        buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeText(-40f, 20f, new Fdp.Toolkit.Diagnostics.Gizmos.FixedString32("NORTH"),
            new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(255, 255, 255), fontSizePx: 30f));
        // a big "T" east of the centre: upright, its crossbar is its TOP (N3 — world text is un-flipped at its point)
        buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeText(60f, 30f, new Fdp.Toolkit.Diagnostics.Gizmos.FixedString32("T"),
            new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(255, 255, 255), fontSizePx: 60f));
        // ⭐ CE-1033 S5b — an entity CARD in 2-D (§3.6), south-west of the centre: the same renderer as in 3-D, over the symbol
        buffer.DrawSpatialAnchor(77, -100f, -30f, 0f, 0f, 0f, 0f);
        var card = Fdp.Toolkit.Diagnostics.Gizmos.EntityCards.Card(buffer, 77, Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.Labels);
        card.Row(0).Frame(new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(90, 150, 255));
        card.Row(10).Bar(0.8f, new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(0, 230, 0), new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(40, 40, 40, 220));
        card.Row(20).Text("M1A2 #77", new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(240, 240, 240));
        gizmos.Update(0.016f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        Assert.Equal(1, gizmos.Cards.CardsDrawn);
        string png = Path.Combine(shots, "map2d-north-up.png");
        frame.Screenshot(png);

        var image = Raylib.LoadImage(png);
        try
        {
            int redTop = 0, redBottom = 0, blueTop = 0, blueBottom = 0, white = 0;
            for (int y = 0; y < 800; y += 2)
                for (int x = 0; x < 1280; x += 2)
                {
                    var c = Raylib.GetImageColor(image, x, y);
                    bool isRed = c.R > 180 && c.G < 90 && c.B < 90, isBlue = c.B > 180 && c.R < 90 && c.G < 120;
                    if (isRed) { if (y < 400) redTop++; else redBottom++; }
                    if (isBlue) { if (y < 400) blueTop++; else blueBottom++; }
                    if (c.R > 230 && c.G > 230 && c.B > 230) white++;
                }
            Assert.True(redTop > 200 && redBottom == 0, $"the triangle north of the centre must draw in the TOP half (top {redTop}, bottom {redBottom})");
            Assert.True(blueBottom > 200 && blueTop == 0, $"the box south of the centre must draw in the BOTTOM half (top {blueTop}, bottom {blueBottom})");
            Assert.True(white > 20, $"the gizmo text must draw (white pixels: {white})");
            // the "T": the widest white row is in the top third of the glyph ⇒ upright, not mirrored
            int top = int.MaxValue, bottom = -1, bestRow = -1, bestCount = 0;
            for (int y = 150; y < 450; y++)
            {
                int count = 0;
                for (int x = 860; x < 1040; x++)
                {
                    var c = Raylib.GetImageColor(image, x, y);
                    if (c.R > 230 && c.G > 230 && c.B > 230) count++;
                }
                if (count == 0) continue;
                top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                if (count > bestCount) { bestCount = count; bestRow = y; }
            }
            Assert.True(bottom > top, "the T must draw east of the centre");
            Assert.True(bestRow < top + (bottom - top) / 3, $"the T's crossbar (row {bestRow}) must be its TOP ({top}..{bottom}) — text upright");
        }
        finally { Raylib.UnloadImage(image); }
    }

    /// <summary>
    /// ⭐ <c>CE-1228</c> — on the north-up 2-D map (culling off, CE-1040 N4) a translucent filled triangle is blended ONCE, in both
    /// windings of its data: a white triangle at alpha 90 over the map's grey reads as one blend, not two. ✅ Red-proof: both windings drawn
    /// again ⇒ ~182 instead of ~142.
    /// </summary>
    [SkippableFact]
    public void CE1228_ATranslucentFill_IsBlendedOnce_OnTheNorthUpMap()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        const float zoom = 4f;
        var target = new Vector2(-1280f / 2f / zoom, 800f / 2f / zoom);
        two.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        canvas.Camera = two;
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        canvas.AddLayer(new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus(), camera: two));
        var glass = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(255, 255, 255, 90);
        buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeFilledTriangle(new Vector2(-60, 10), new Vector2(-10, 10), new Vector2(-35, 60), glass));   // CCW
        buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeFilledTriangle(new Vector2(10, 10), new Vector2(35, 60), new Vector2(60, 10), glass));     // CW
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        string png = Path.Combine(shots, "map2d-ce1228-one-blend.png");
        frame.Screenshot(png);
        var image = Raylib.LoadImage(png);
        try
        {
            var bg = Raylib.GetImageColor(image, 640, 700);
            int Expected(int under) => under + (255 - under) * 90 / 255;
            foreach (var at in new[] { new Vector2(-35f, 25f), new Vector2(35f, 25f) })
            {
                var px = Raylib.GetImageColor(image, (int)(640f + at.X * zoom), (int)(400f - at.Y * zoom));
                Assert.InRange(px.R, Expected(bg.R) - 10, Expected(bg.R) + 10);
            }
        }
        finally { Raylib.UnloadImage(image); }
    }

    /// <summary>
    /// ⭐⭐ CE-1227 (V) — demo-city's 2-D terrain through the PRODUCTION attach (<see cref="Hrot.ScenarioEditor.Map.MapInteractionPack.AttachMapLayers"/>),
    /// in a real window: the retained <see cref="Hrot.UI.Common.Map2D.TerrainLayer2D"/> sits under the gizmo layer, draws the whole city
    /// (its fills in one mesh, built once), and a red box in the map's 16 384 buffer — the stand-in for a unit symbol — draws over it.
    /// Unticking "Terrain (2-D)" removes the city and keeps the box. Screenshots: <c>terrain2d-1-demo-city.png</c>,
    /// <c>terrain2d-2-off.png</c>, <c>terrain2d-3-close.png</c>. 📄 docs/DESIGN_Terrain_World.md §10.
    /// </summary>
    [SkippableFact]
    public void CE1227_V_DemoCity_TheTerrainIsARetainedLayer_UnderTheGizmos()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        using var world = Hrot.Presentation.Tests.Map2D.TerrainLayer2DTests.DemoCity();
        // ⭐ CE-4588 — the city is a scenario WITH content: one entity carrying EntityInfo. Without it the map's empty-scenario hint (L-12 / CE-4311,
        //   docs/UX/DESIGN_Scenario_Lifecycle_Review.md LC-1 — correct for an empty world) drew its notice band across the centre, ≈ 4 300 "only the layer" samples
        if (!world.IsComponentTypeRegistered<Fdp.Core.EntityInfo>()) world.RegisterComponent<Fdp.Core.EntityInfo>();
        world.AddComponent(world.CreateEntity(), new Fdp.Core.EntityInfo());
        var plan = Hrot.UI.Common.Map2D.TerrainLayer2D.PlanOf(world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>());
        var lo = new Vector2(float.MaxValue); var hi = new Vector2(float.MinValue);
        foreach (var v in plan.FillVertices) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var cam = new MapCamera();
        canvas.Camera = cam;
        void Look(Vector2 centre, float zoom)
        {
            var target = centre + new Vector2(-1280f / 2f / zoom, 800f / 2f / zoom);   // north-up: the top-left corner's world point
            cam.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        }
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(Hrot.ScenarioEditor.Map.MapInteractionContext.DefaultBufferCapacity);
        // ⭐ CE-1453 — the production map now carries its 2-D GRID (CE-1380/1420: a layer of its own, ON by default through the buffer's Grid bit). The reference is the TERRAIN's old path alone, so the
        //   comparison turns the grid off — every other layer stays on (≈ 10 k grid-line samples were the "only the layer" difference)
        var noGrid = new Hrot.Common.Diagnostics.Gizmos.LayerControlDto { Map = { Grid = false, Relief = false, Contours = false, Traffic = false } }.ToMask();   // ⭐ CE-6515 — the relief and the real-width roads (a SUMO net) are drawn UNDER the plan; this rail compares the PLAN with the old path
        buffer.SetActiveLayers(noGrid);
        var layers = Hrot.ScenarioEditor.Map.MapInteractionPack.AttachMapLayers(canvas, buffer, new FdpEventBus(), () => world);
        var terrain = layers.Terrain2D!;
        Assert.True(canvas.Layers.ToList().IndexOf(terrain) < canvas.Layers.ToList().IndexOf(layers.GizmoLayer), "the terrain is drawn UNDER the gizmos");

        var centre = (lo + hi) / 2f;
        var red = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(230, 20, 20);
        buffer.AppendRaw(Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive.MakeBox2D(centre, new Vector2(25f, 25f), red,
            sizeMode: Fdp.Toolkit.Diagnostics.Gizmos.SizeMode.WorldMeters, fillColor: red));

        (int Terrain, int Red) Count(string png)
        {
            var image = Raylib.LoadImage(png);
            try
            {
                int t = 0, r = 0;
                for (int y = 0; y < 800; y += 2)
                    for (int x = 0; x < 1280; x += 2)
                    {
                        var c = Raylib.GetImageColor(image, x, y);
                        bool bg = Math.Abs(c.R - 80) < 12 && Math.Abs(c.G - 80) < 12 && Math.Abs(c.B - 80) < 12;
                        bool isRed = c.R > 200 && c.G < 60 && c.B < 60;
                        if (isRed) r++; else if (!bg) t++;
                    }
                return (t, r);
            }
            finally { Raylib.UnloadImage(image); }
        }

        // ⓪ the REFERENCE: the same plan through the old path — every primitive in a gizmo buffer big enough to hold it, drawn by the
        //   gizmo layer at the same camera. The retained layer must draw the same picture (orientation, colours, strokes).
        float fit = Math.Min(1280f / (hi.X - lo.X), 800f / (hi.Y - lo.Y)) * 0.95f;
        Look(centre, fit);
        //   Without its labels: at this zoom the layer leaves them out on purpose (LabelMinZoom) — the old path smeared all 1 500.
        //   ⭐ CE-4588 — and at this OVERVIEW zoom as U-4 draws it (docs/DESIGN_Terrain_Authoring.md U-4, `TerrainLayer2D.InteriorMinZoom`): a template house is its
        //   footprint TOP — its fills kept, its interior strokes skipped, the tan top over them. The reference used to keep every house's floor-plan strokes,
        //   whose walls stand just outside the top (≈ 1 400 "only the old path" samples, every one a house's edge) — a superseded look, not a coverage gap.
        Assert.True(fit < Hrot.UI.Common.Map2D.TerrainLayer2D.InteriorMinZoom, $"anti-vacuity: the whole-city view is an overview zoom ({fit} px/m)");
        var terrainWorld = world.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>();
        var tops = Hrot.UI.Common.Map2D.TerrainLayer2D.HouseTops.Of(terrainWorld);
        Assert.True(tops.Count > 10, $"anti-vacuity: demo-city has template houses ({tops.Count})");
        var emitted = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(262_144);
        var marks = new List<(int Start, int Building)>();
        Hrot.ScenarioEditor.Gizmos.TerrainPlan2D.Emit(terrainWorld, emitted, null, null, b => marks.Add((emitted.Count, b)));
        Assert.Equal(0, emitted.DroppedCount);
        var refBuffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(262_144);
        var all = emitted.GetFrame().ToArray();
        for (int i = 0, m = 0, building = -1; i < all.Length; i++)
        {
            while (m < marks.Count && marks[m].Start <= i) building = marks[m++].Building;
            var p = all[i];
            if (p.Shape == Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.Text) continue;
            bool templateHouse = building >= 0 && tops.IsHouse != null && building < tops.IsHouse.Length && tops.IsHouse[building];
            if (templateHouse && p.Shape != Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.FilledTriangle) continue;   // its interior strokes: not at overview zoom
            refBuffer.AppendRaw(p);
        }
        foreach (var p in tops.Prims) refBuffer.AppendRaw(p);   // the tops, over their floor plans
        var refCanvas = new MapCanvas(input: null) { Camera = cam };
        refCanvas.AddLayer(new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, refBuffer, new FdpEventBus(), camera: cam));
        frame.StepN(2, refCanvas.Draw);
        string reference = Path.Combine(Path.GetTempPath(), "terrain2d-0-gizmo-reference.png");
        frame.Screenshot(reference);

        // ① the whole city, through the retained layer, with the red box in the production buffer
        frame.StepN(3, canvas.Draw);
        string on = Path.Combine(shots, "terrain2d-1-demo-city.png");
        frame.Screenshot(on);
        var whole = Count(on);
        Assert.Equal(1, terrain.Builds);   // built once, not per frame
        Assert.True(terrain.FillTriangles > 1000, $"fills {terrain.FillTriangles}");
        Assert.True(whole.Terrain > 8_000, $"the city must draw (terrain pixels {whole.Terrain})");
        Assert.True(whole.Red > 20, $"the gizmo box must draw over the city (red pixels {whole.Red})");
        var a = Raylib.LoadImage(reference); var b = Raylib.LoadImage(on);
        try
        {
            int inked = 0, same = 0, onlyOld = 0, onlyNew = 0, colour = 0;
            var diff = Raylib.GenImageColor(1280, 800, new Color(0, 0, 0, 255));
            for (int y = 0; y < 800; y += 2)
                for (int x = 0; x < 1280; x += 2)
                {
                    var p = Raylib.GetImageColor(a, x, y); var q = Raylib.GetImageColor(b, x, y);
                    if (q.R > 200 && q.G < 60 && q.B < 60) continue;   // the red box is not terrain
                    bool pBg = Math.Abs(p.R - 80) < 12 && Math.Abs(p.G - 80) < 12 && Math.Abs(p.B - 80) < 12;
                    bool qBg = Math.Abs(q.R - 80) < 12 && Math.Abs(q.G - 80) < 12 && Math.Abs(q.B - 80) < 12;
                    if (pBg && qBg) continue;
                    inked++;
                    if (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) < 40) { same++; Raylib.ImageDrawPixel(ref diff, x, y, new Color(70, 70, 70, 255)); }
                    else if (qBg) { onlyOld++; Raylib.ImageDrawPixel(ref diff, x, y, new Color(255, 255, 0, 255)); }
                    else if (pBg) { onlyNew++; Raylib.ImageDrawPixel(ref diff, x, y, new Color(0, 255, 255, 255)); }
                    else { colour++; Raylib.ImageDrawPixel(ref diff, x, y, new Color(255, 0, 255, 255)); }
                }
            Raylib.ExportImage(diff, Path.Combine(Path.GetTempPath(), "terrain2d-diff.png"));
            Raylib.UnloadImage(diff);
            // ⭐ COVERAGE is the parity: the same shapes in the same places (orientation, mirror, geometry). ⚠ Colour is NOT compared —
            //   📐 the gizmo renderer draws every FilledTriangle in BOTH windings and the 2-D camera turns culling off (CE-1040 N4), so the
            //   old path blended each translucent fill TWICE; the mesh blends it once, as its colour says (measured: the sand house, the
            //   slabs and the walls differ, the opaque-enough tower and orange houses agree). Recorded in Terrain World §10.
            // ⭐ CE-6515 S-5 — the cached layer is antialiased (2 × 2 supersampled), the old path is not: a fringe of edge pixels (≈ 3 % here) is `only the layer`. Coverage still must agree: 5 %, was 2 %.
            Assert.True(inked > 8_000 && onlyOld + onlyNew <= inked / 20,
                $"the retained layer must cover what the gizmo path covered: {same} of {inked} inked samples agree "
                + $"(only the old path {onlyOld}, only the layer {onlyNew}, colour differs {colour})");
        }
        finally { Raylib.UnloadImage(a); Raylib.UnloadImage(b); }

        // ② "Terrain (2-D)" unticked: the city goes, the gizmo stays
        buffer.SetActiveLayers(new Hrot.Common.Diagnostics.Gizmos.LayerControlDto { Map = { Terrain2D = false, Grid = false, Relief = false, Contours = false, Traffic = false } }.ToMask());
        frame.StepN(2, canvas.Draw);
        string off = Path.Combine(shots, "terrain2d-2-off.png");
        frame.Screenshot(off);
        var hidden = Count(off);
        Assert.True(hidden.Terrain < whole.Terrain / 20, $"unticked, the city must go (terrain pixels {hidden.Terrain} vs {whole.Terrain})");
        Assert.True(hidden.Red > 20, $"the gizmo box stays (red pixels {hidden.Red})");

        // ③ close up: outlines and labels in view only
        //   ⭐ CE-4588 — read on the UNCACHED path: since CE-4559 (render-perf G-5) a still view is drawn from the plan's cached texture, and a cache-hit
        //   frame hands NO stroke to the renderer (`StrokesDrawn` = 0, true of that frame). The cull this step pins is the cache's own render path.
        terrain.UseCache = false;
        buffer.SetActiveLayers(noGrid);
        Look(centre, 6f);
        frame.StepN(2, canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "terrain2d-3-close.png"));
        Assert.Equal(1, terrain.Builds);
        Assert.True(terrain.StrokesDrawn > 0 && terrain.StrokesDrawn < terrain.Strokes,
            $"close up only what is in view is drawn ({terrain.StrokesDrawn} of {terrain.Strokes})");

        // ④ ⭐ CE-1233 (routes-1 §8.1) — uc-convoy-hit's route "Avenue E north" (652,30)→(652,380) over the city, through the REAL route
        //   gizmo and the production renderer: a line you can see and a circle at each waypoint. Screenshot: route-1-convoy.png.
        world.RegisterComponent<TkbIdentity>();
        world.RegisterManagedComponent<Hrot.Map.Common.Components.RoutePlan>();
        var routeEntity = world.CreateEntity();
        world.AddComponent(routeEntity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.TacGraphic_Route) });
        var avenue = new Hrot.Map.Common.Components.RoutePlan();
        avenue = avenue.WithWaypoints(w =>
        {
            w.Add(new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(652f, 30f, 0f), TargetSpeed = 8f });
            w.Add(new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(652f, 380f, 0f), TargetSpeed = 8f });
        });
        world.SetManagedComponent(routeEntity, avenue);
        buffer.Clear();
        new Hrot.ScenarioEditor.Gizmos.RouteGizmo().Draw(world, routeEntity, buffer);
        Look(new Vector2(652f, 60f), 3f);   // the southern waypoint and 260 m of the avenue
        frame.StepN(2, canvas.Draw);
        string routePng = Path.Combine(shots, "route-1-convoy.png");
        frame.Screenshot(routePng);
        var shot = Raylib.LoadImage(routePng);
        try
        {
            int blue = 0, dot = 0;
            var wp = cam.WorldToScreen(new Vector2(652f, 30f));
            for (int y = 0; y < 800; y++)
                for (int x = 0; x < 1280; x++)
                {
                    var c = Raylib.GetImageColor(shot, x, y);
                    if (c.R < 110 && c.G is > 100 and < 180 && c.B > 220)
                    {
                        blue++;
                        if (Vector2.Distance(new Vector2(x, y), wp) <= Hrot.ScenarioEditor.Gizmos.RouteGizmo.WaypointPixels + 1f) dot++;
                    }
                }
            Assert.True(blue > 300, $"the route must be visible over the avenue (route-blue pixels {blue})");
            Assert.True(dot > 20, $"the southern waypoint must carry its circle (route-blue pixels within it {dot})");
        }
        finally { Raylib.UnloadImage(shot); }
    }

    /// <summary>
    /// ⭐ CE-3174 (V) — the FPS STATION, in a real window: a rifleman this station holds (<see cref="Fdp.Toolkit.Behavior.Possession.PossessedBy"/>)
    /// on test-town's ground, looking at a tank across the street. The production canvas + switch + <see cref="PossessionStation"/>
    /// put the map into first person on him (the <see cref="FpsCameraDriver"/> on the 3-D camera), and the overlay draws the crosshair
    /// and the HUD — health and ammunition per mount. 📄 docs/DESIGN_Entity_Control.md §8d, §13.3. Screenshot: <c>fps-1-station.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE3174_V_TheFpsStation_DrawsTheFirstPersonView_AndTheHud()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponAmmo>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        var tkb = Map3DTests.BuiltIn();
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);

        var tank = world.CreateEntity();
        world.AddComponent(tank, new SimTransform { Position = new Vector3(spot.X, spot.Y, query.GroundHeightAt(spot.X, spot.Y)),
                                                    Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.2f) });
        world.AddComponent(tank, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Tank_M1Abrams) });

        var stand = FindOpenArea(query, spot - new Vector2(22f, 0f), 2f);
        float yaw = MathF.Atan2(spot.Y - stand.Y, spot.X - stand.X);   // facing the tank
        var me = world.CreateEntity();
        world.AddComponent(me, new SimTransform { Position = new Vector3(stand.X, stand.Y, query.GroundHeightAt(stand.X, stand.Y)),
                                                  Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
        world.AddComponent(me, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
        world.AddComponent(me, new StanceIntent { TargetStance = StanceId.Standing });
        world.AddComponent(me, new Fdp.Toolkit.Combat.Components.Health { Current = 74f, Max = 100f });
        var ammo = new Fdp.Toolkit.Combat.Components.WeaponAmmo { Count = 2 };
        ammo.Set(0, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 112, MaxAmmo = 150, MagazineSize = 30, MagazineRounds = 22 });
        ammo.Set(1, new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 3, MaxAmmo = 4 });
        world.AddComponent(me, ammo);
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        map.Register(1001, me);
        map.Register(1002, tank);
        world.SetSingletonManaged(map);
        world.AddComponent(me, new Fdp.Toolkit.Behavior.Possession.PossessedBy
        {
            StationNodeId = (Fdp.Core.StationId)(0), Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1,   // this node (no authority data ⇒ 0)
        });

        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        var target = new Vector2(spot.X - 1280f / 2f / 4f, spot.Y + 800f / 2f / 4f);
        two.ApplyCameraView(new MapCameraView { Target = target, Zoom = 4f, SmoothTarget = target, SmoothZoom = 4f });
        canvas.Camera = two;
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        var bodies = new EntityBodyLayer3D(() => world, () => tkb, (w, e) => ArticulationPose.Neutral);
        canvas.AddLayer(bodies);
        var sw = new MapViewSwitch(canvas, two, new MapCamera3D { ViewportOverride = new Vector2(1280, 800) });
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        // ⭐ CE-1454 — this rail asserts the view FROM HIS EYES; the station's default is over the shoulder since CE-1293 (UC-3, 2.27 m behind him), so the rail asks for the eyes view explicitly (as every other PossessionStation rail does)
        var station = new PossessionStation(sw, () => world) { OverShoulder = false };
        canvas.AddLayer(station);

        station.Update(1f / 30f);
        Assert.True(station.InFps, "the station follows PossessedBy into first person");
        Assert.True(sw.Is3D);
        sw.Camera3D.Update(1f / 30f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        string png = Path.Combine(shots, "fps-1-station.png");
        frame.Screenshot(png);

        var eye = sw.Camera3D.Eye;
        Assert.InRange(Vector2.Distance(new Vector2(eye.X, eye.Y), stand), 0f, 0.05f);                 // the eye is on the rifleman
        Assert.InRange(eye.Z - query.GroundHeightAt(stand.X, stand.Y), 1.2f, 2.0f);                       // at a standing eye height
        Assert.True(bodies.BodiesDrawn >= 1, "the tank across the street is drawn");
        var lines = PossessionStation.Hud.Lines(world, me, mount: 0, vehicle: false, hullLocked: false);
        // ⭐ CE-1079 — each weapon is numbered by its KEY (1-4), not its mount index (this display-only rail had not run since)
        Assert.Equal(new[] { "HEALTH 74/100", "> 1 WEAPON  112/150  [22]", "  2 WEAPON  3/4" }, lines[..3]);
    }

    /// <summary>A picker answering one network id under the crosshair (the rail chooses what the operator looks at).</summary>
    private sealed class LookingAt : IPicker3D
    {
        public int Id;
        public PickFilter Kind => PickFilter.EntityParts;
        public bool TryPick(Vector3 origin, Vector3 direction, float maxDistance, out PickResult hit)
        {
            hit = new PickResult(origin + direction * 2f, PickKind.Entity, 2f, Id);
            return Id != 0;
        }
    }

    /// <summary>The keys and mouse of one frame.</summary>
    private sealed class FrameInput : Fdp.Toolkit.Vis2D.Abstractions.IInputProvider
    {
        public readonly System.Collections.Generic.HashSet<int> Down = new(), Pressed = new();
        public Vector2 MousePosition { get; set; } = new(640, 400);
        public Vector2 MouseDelta { get; set; }
        public float MouseWheelMove { get; set; }
        public bool IsMouseButtonPressed(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsMouseButtonDown(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsMouseButtonReleased(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsKeyPressed(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => Pressed.Contains((int)k);
        public bool IsKeyDown(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => Down.Contains((int)k);
        public bool IsKeyReleased(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false;
        public int GetKeyPressed() => 0;
        public bool IsMouseCaptured => false;
        public bool IsKeyboardCaptured => false;
        public void SetCursorLocked(bool locked) { }
    }

    /// <summary>
    /// ⭐ CE-1158 (V) (docs/DESIGN_Entity_Control.md §8h.9) — the FPS use key on screen: a rifleman this station holds looks at a man who is
    /// down. ① the PROMPT under the crosshair (<c>E  Drag</c>), ② the same man farther off, GREYED with its reason (<c>too far</c>), ③ holding
    /// <c>E</c> opens the LIST (Drag · Carry), ④ the brain's VERDICT for our press (<c>Drag: done</c>). Screenshots:
    /// <c>fps-use-1-prompt.png</c> … <c>fps-use-4-verdict.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1158_V_TheUseKey_PromptGreyedListAndVerdict()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        void Reg<T>() where T : unmanaged { if (!world.IsComponentTypeRegistered<T>()) world.RegisterComponent<T>(); }
        Reg<SimTransform>(); Reg<TkbIdentity>(); Reg<StanceIntent>(); Reg<Fdp.Toolkit.Behavior.Possession.PossessedBy>();
        Reg<Fdp.Toolkit.Combat.Components.WeaponAmmo>(); Reg<Fdp.Toolkit.Combat.Components.Health>();
        Reg<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(); Reg<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
        Reg<Fdp.Toolkit.Behavior.Components.CarrierStations>(); Reg<Fdp.Toolkit.Behavior.Components.OpenPassengerCabin>();
        Reg<Fdp.Toolkit.Behavior.Components.PersonCarrier>(); Reg<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        Reg<Fdp.Toolkit.Behavior.Components.IsAssistingTag>(); Reg<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
        Reg<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>(); Reg<Fdp.Toolkit.Combat.WeaponSystemParams>(); Reg<Fdp.Toolkit.Combat.Mountable>();
        Reg<Fdp.Toolkit.Combat.WeaponSystemState>(); Reg<Fdp.Toolkit.Terrain.DoorState>(); Reg<Fdp.Toolkit.Motion.Locomotion>();
        Reg<Fdp.Core.CommandHierarchy.UnitEntity>(); Reg<Fdp.Toolkit.Behavior.Possession.OperatorUseStatus>();
        if (!world.IsComponentTypeRegistered<EntityInfo>()) world.RegisterComponent<EntityInfo>();
        world.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        var rifleman = tkb.GetByType(TkbEntityTypes.Infantry_Rifleman);
        var query = WorldQuery.Of(world)!;
        var stand = FindOpenArea(query, FindOpenGround(terrain, query), 6f);
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        world.SetSingletonManaged(map);

        Entity Man(Vector2 at, float health, int net, StanceId stance)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(at.X, at.Y, query.GroundHeightAt(at.X, at.Y)), Rotation = Quaternion.Identity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            world.AddComponent(e, new StanceIntent { TargetStance = stance });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
            world.AddComponent(e, new Fdp.Toolkit.Behavior.Components.ActorCapabilityState
            {
                Capabilities = Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanMove | Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanShoot
                             | Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanInteract,
            });
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(world, e, rifleman);
            new Fdp.Toolkit.Combat.Translators.InjuryTkbTranslator().Inject(world, e, rifleman);
            map.Register(net, e);
            return e;
        }
        var me = Man(stand, 100f, 1001, StanceId.Standing);   // he faces east (+X)
        var down = Man(stand + new Vector2(1.0f, 0.2f), 10f, 1002, StanceId.Prone);   // a man down, in reach
        Man(stand + new Vector2(6f, -0.4f), 10f, 1003, StanceId.Prone);   // another, out of reach
        world.AddComponent(me, new Fdp.Toolkit.Behavior.Possession.PossessedBy
        {
            StationNodeId = (Fdp.Core.StationId)(0), Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1,
        });

        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        var bodies = new EntityBodyLayer3D(() => world, () => tkb, (w, e) => ArticulationPose.Neutral);
        canvas.AddLayer(bodies);
        var sw = new MapViewSwitch(canvas, two, new MapCamera3D { ViewportOverride = new Vector2(1280, 800) });
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        var looking = new LookingAt();
        sw.Camera3D.Pickers.Add(looking);
        var station = new PossessionStation(sw, () => world, bodies);
        canvas.AddLayer(station);
        station.Update(1f / 30f);
        Assert.True(station.InFps);
        var driver = Assert.IsType<FpsCameraDriver>(sw.Camera3D.Driver);

        string[] Shot(string name, FrameInput input, int lookAt, float dt = 1f / 30f)
        {
            looking.Id = lookAt;
            station.Update(dt);
            sw.Camera3D.Update(1f / 30f);
            sw.Camera3D.HandleInput(input);
            world.Bus.SwapBuffers();
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            frame.Screenshot(Path.Combine(shots, name));
            return driver.UseLines(world).Select(l => l.Text).ToArray();
        }
        var look = new FrameInput { MouseDelta = new Vector2(0f, 120f) };   // look down at him
        Assert.Equal(new[] { "F  Drag" }, Shot("fps-use-1-prompt.png", look, 1002));
        Assert.Equal(new[] { "F  Drag (too far)" }, Shot("fps-use-2-greyed.png", new FrameInput(), 1003));

        var press = new FrameInput();
        press.Pressed.Add((int)KeyboardKey.F); press.Down.Add((int)KeyboardKey.F);
        Shot("fps-use-0-pressed.png", press, 1002);
        var hold = new FrameInput();
        hold.Down.Add((int)KeyboardKey.F);
        Assert.Equal(new[] { "> 1  Drag", "  2  Carry" }, Shot("fps-use-3-list.png", hold, 1002, FpsCameraDriver.HoldSeconds + 0.05f));

        Shot("fps-use-3b-released.png", new FrameInput(), 1002);   // let go: the press of Drag is sent
        Assert.Equal(1, driver.UseSeq);
        world.AddComponent(me, new Fdp.Toolkit.Behavior.Possession.OperatorUseStatus
        {
            UseSeq = 1, Outcome = Fdp.Toolkit.Behavior.Possession.UseOutcome.Done, ActionId = 9,
        });
        Assert.Equal(new[] { "F  Drag", "Drag: done" }, Shot("fps-use-4-verdict.png", new FrameInput(), 1002));
        File.Delete(Path.Combine(shots, "fps-use-0-pressed.png"));
        File.Delete(Path.Combine(shots, "fps-use-3b-released.png"));

        // ⭐ CE-1215 (docs/DESIGN_Entity_Control.md §8j H-1, H-2) — he has just hit the man at his feet (the marker round the crosshair),
        //   and a round has hit him from his right-rear (he faces east; it travelled north-east): a red arc at the screen's lower right
        double now = Fdp.Toolkit.Time.SimClock.Of(world).TotalTime;
        var feedback = Hrot.UI.Common.Effects.HitFeedback.In(world);
        feedback.Record(me, down, new Vector3(stand.X + 1f, stand.Y, 0f), new Vector3(1f, 0f, 0f), 30f, now);
        feedback.Record(Entity.Null, me, new Vector3(stand.X, stand.Y, 1.2f), new Vector3(1f, 1f, 0f), 40f, now);
        // ⭐ CE-1217 (§8k C-1, C-2) — the compass strip at the top, and the friend's name over him (both of his side)
        if (!world.IsComponentTypeRegistered<EntityInfo>()) world.RegisterComponent<EntityInfo>();
        world.AddComponent(me, new EntityInfo { Name = new FixedString64("Rifleman Novak"), ForceId = ForceId.Friend });
        world.AddComponent(down, new EntityInfo { Name = new FixedString64("Pvt. Dvorak"), ForceId = ForceId.Friend });
        var buddy = Man(stand + new Vector2(7f, 1.5f), 100f, 1004, StanceId.Standing);   // a friend standing ahead: his name over his head
        world.AddComponent(buddy, new EntityInfo { Name = new FixedString64("Cpl. Svoboda"), ForceId = ForceId.Friend });
        Shot("fps-hit-feedback.png", new FrameInput { MouseDelta = new Vector2(0f, -90f) }, 1002);   // look up to the standing friend
    }

    /// <summary>The point nearest <paramref name="from"/> with a clear square of ground ±<paramref name="half"/> metres around it.</summary>
    private static Vector2 FindOpenArea(IWorldQuery query, Vector2 from, float half)
    {
        for (float r = 0f; r < 500f; r += 8f)
            for (int k = 0; k < 16; k++)
            {
                float a = k * MathF.PI / 8f;
                var p = from + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                bool open = true;
                for (float dx = -half; dx <= half && open; dx += 4f)
                    for (float dy = -half; dy <= half && open; dy += 4f)
                        open = MathF.Abs(query.SurfaceZ(p.X + dx, p.Y + dy, 0) - query.GroundHeightAt(p.X + dx, p.Y + dy)) < 0.2f;
                if (open) return p;
            }
        return from;
    }

    /// <summary>
    /// ⭐ CE-1064 (docs/DESIGN_Map_3D_Mode.md §6j) — the CROUCHED figure, still and on the move: a soldier crouched at ease, ready and
    /// aimed, a soldier RUNNING crouched at 3 m/s (R-265's crouched run, the stance's 0.5 speed cap) with his rifle ready, and a
    /// civilian moving crouched. Side-on, at two points of the gait cycle, so the legs can be seen to move.
    /// </summary>
    [SkippableFact]
    public void CE1064_ACrouchedFigure_StillAndRunning()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        double now = 1.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        Entity Person(float dx, float dy, long type, Fdp.Toolkit.Combat.Components.WeaponPostureKind posture)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // all face +x (east)
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Crouched });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = posture });
            return e;
        }
        const long Rifleman = TkbEntityTypes.Infantry_Rifleman;
        Person(0f, 3f, Rifleman, Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase);
        Person(0f, 1.5f, Rifleman, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready);
        Person(0f, 0f, Rifleman, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed);
        var runner = Person(-4f, -1.5f, Rifleman, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready);
        var civilian = Person(-4f, -3f, TkbEntityTypes.Civilian_AdultMale, Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        void Move(Entity e, float speed, double dt)
        {
            var tf = world.GetComponent<SimTransform>(e);
            tf.Position += new Vector3(speed * (float)dt, 0f, 0f);
            tf.Position = tf.Position with { Z = G(tf.Position.X, tf.Position.Y) };
            world.SetComponent(e, tf);
        }
        void Frames(int n)
        {
            for (int i = 0; i < n; i++)
            {
                now += 1.0 / 30.0;
                world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
                Move(runner, 3f, 1.0 / 30.0);
                Move(civilian, 1.5f, 1.0 / 30.0);
                frame.Step(canvas.Draw);
            }
        }

        // side-on from the south, low: the three still ones (front three-quarter), then the movers
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 1f, spot.Y, G(spot.X, spot.Y) + 0.6f), 8f, MathF.PI * 0.62f, -0.06f);
        Frames(6);
        frame.Screenshot(Path.Combine(shots, "crouch-1-still-and-moving.png"));
        Assert.Equal(5, bodies.BodiesDrawn);

        // follow the runner side-on, at two points of his stride (a quarter cycle apart: 0.4 m at 3 m/s)
        CameraPose Beside(Entity e) => new(world.GetComponent<SimTransform>(e).Position + new Vector3(0.1f, 0f, 0.6f), 4.5f, MathF.PI * 0.5f, -0.05f);
        sw.Camera3D.Pose = Beside(runner);
        Frames(1);
        frame.Screenshot(Path.Combine(shots, "crouch-2-run-a.png"));
        Frames(3);
        sw.Camera3D.Pose = Beside(runner);
        Frames(1);
        frame.Screenshot(Path.Combine(shots, "crouch-3-run-b.png"));
        // ⭐ a frame with no sim time (a pause): he stays mid-stride, not back in the kneel
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "crouch-4-paused.png"));
    }

    /// <summary>
    /// ⭐ CE-1068 (docs/DESIGN_Map_3D_Mode.md §6k) — bt-range's doors in the 3-D map as door ENTITIES (the way the load creates them):
    /// one shut, one open (swung on its hinge), one destroyed (gone). Each is photographed from the side it opens to. ⛔ Before, each
    /// door entity was an unknown purple box in the middle of its doorway.
    /// </summary>
    [SkippableFact]
    public void CE1068_Doors_ShutOpenAndDestroyed()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.BtRange();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
        world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 1.0 });
        var states = new[] { Fdp.Toolkit.Terrain.TerrainDoorState.Closed, Fdp.Toolkit.Terrain.TerrainDoorState.Open };
        Assert.True(terrain.Doors.Count >= states.Length, "bt-range has two doors");
        var doors = new Entity[states.Length];
        for (int i = 0; i < states.Length; i++)
        {
            var def = terrain.Doors[i];
            var e = doors[i] = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(def.Center, def.SillZ), Rotation = Quaternion.Identity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Door) });
            world.AddComponent(e, new Fdp.Toolkit.Terrain.DoorState { State = states[i] });
            world.AddComponent(e, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = def.Key });
        }

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        var query = WorldQuery.Of(world)!;
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        CameraPose Facing(int i)
        {
            var fp = terrain.DoorLeaves[i].Footprint;
            var n = Vector2.Normalize(fp[3] - fp[0]);                     // the side the leaf swings to
            var def = terrain.Doors[i];
            return new CameraPose(new Vector3(def.Center, def.SillZ + 1.0f), 5.5f, MathF.Atan2(-n.Y, -n.X) + 0.35f, -0.18f);
        }
        sw.Camera3D.Pose = Facing(0);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "door-1-closed.png"));
        sw.Camera3D.Pose = Facing(1);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "door-2-open.png"));
        Assert.Equal(2, bodies.DoorsDrawn);

        // the shut door is destroyed: from the same camera, its doorway is empty
        world.SetComponent(doors[0], new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Destroyed });
        sw.Camera3D.Pose = Facing(0);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "door-3-destroyed.png"));
        Assert.Equal(1, bodies.DoorsDrawn);   // the destroyed one is not drawn

        // ⭐ CE-1069 — the open door is shut and LOCKED: it swings shut over sim time and its wood takes the locked tint
        world.SetComponent(doors[1], new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Locked });
        sw.Camera3D.Pose = Facing(1);
        for (int k = 1; k <= 30; k++)
        {
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 1.0 + k / 30.0 });
            frame.Step(canvas.Draw);
        }
        frame.Screenshot(Path.Combine(shots, "door-4-locked.png"));
    }

    /// <summary>
    /// ⭐ CE-1070 (docs/DESIGN_Visual_Effects.md §6c) — where a muzzle flash is drawn: on an M1 and a T-72 (large), a Bradley (medium) and
    /// three riflemen (small: standing ready, standing aimed, crouched aimed). Each flash is 0.02 s old, anchored to its shooter's weapon
    /// as the spawner does it. Side-on, then close on the riflemen.
    /// </summary>
    [SkippableFact]
    public void CE1070_MuzzleFlashes_AtTheWeapons()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        Hrot.Map.Common.PresentationComponentRegistry.RegisterEffects(world);
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        Entity Unit(long type, float dx, float dy, StanceId stance = StanceId.Standing,
                    Fdp.Toolkit.Combat.Components.WeaponPostureKind posture = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // facing +x (east)
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = stance });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = posture });
            return e;
        }
        void Flash(long type, Entity shooter)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = world.GetComponentRO<SimTransform>(shooter).Position, Rotation = Quaternion.Identity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            var look = Hrot.Core.Tkb.EffectTkbCatalog.VisualOf(tkb, type)!;
            world.AddComponent(e, Fdp.Toolkit.Time.Lifespan.Starting(-0.02, look.Duration));
            var at = world.GetComponentRO<SimTransform>(shooter).Position;
            world.AddComponent(e, new Hrot.Map.Common.Components.EffectAnchor { Shooter = shooter, Toward = at + new Vector3(200f, 0f, 0f) });
        }
        Flash(TkbEntityTypes.Effect_MuzzleFlashLarge, Unit(TkbEntityTypes.Tank_M1Abrams, -14f, 10f));
        Flash(TkbEntityTypes.Effect_MuzzleFlashLarge, Unit(TkbEntityTypes.Tank_T72, -14f, 0f));
        Flash(TkbEntityTypes.Effect_MuzzleFlashMedium, Unit(TkbEntityTypes.IFV_Bradley, -14f, -10f));
        var riflemen = new[]
        {
            Unit(TkbEntityTypes.Infantry_Rifleman, 4f, 3f),
            Unit(TkbEntityTypes.Infantry_Rifleman, 4f, 0f, StanceId.Standing, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed),
            Unit(TkbEntityTypes.Infantry_Rifleman, 4f, -3f, StanceId.Crouched, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed),
        };
        foreach (var r in riflemen) Flash(TkbEntityTypes.Effect_MuzzleFlashSmall, r);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var effects = new Hrot.UI.Common.Effects.EffectLayer(() => world, () => tkb, bodies) { GroundHeight = query.GroundHeightAt };
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        canvas.AddLayer(effects);
        sw.Set(true, animate: false);

        // side-on from the south: the three vehicles and the three riflemen face east (+x)
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 5f, spot.Y, G(spot.X, spot.Y) + 1.5f), 30f, MathF.PI * 0.5f, -0.12f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "muzzle-1-all.png"));
        Assert.Equal(6, effects.Drawn);

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 4.5f, spot.Y, G(spot.X, spot.Y) + 1.0f), 6f, MathF.PI * 0.5f, -0.08f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "muzzle-2-riflemen.png"));

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 10f, spot.Y, G(spot.X, spot.Y) + 2f), 13f, MathF.PI * 0.5f, -0.1f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "muzzle-3-t72.png"));
    }

    /// <summary>
    /// ⭐ CE-1097 (docs/DESIGN_Map_3D_Mode.md §6o) — the (V) acceptance for the face: riflemen standing ready, aimed and crouched, a civilian
    /// and a dead soldier, all facing east; seen face-on from the east, then from above. Every head carries its face — eyes, nose, mouth —
    /// a soldier's helmet in his uniform a step darker, the civilian's hair; the dead man's face looks up. Screenshots <c>face-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1097_V_TheFigures_HaveFaces_AndSoldiersWearHelmets()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        Entity Unit(long type, float dy, StanceId stance = StanceId.Standing,
                    Fdp.Toolkit.Combat.Components.WeaponPostureKind posture = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready, float dx = 0f)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // facing +x (east)
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = stance });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = posture });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            return e;
        }
        Unit(TkbEntityTypes.Infantry_Rifleman, 1.6f);
        Unit(TkbEntityTypes.Infantry_Rifleman, 0.6f, StanceId.Standing, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed);
        Unit(TkbEntityTypes.Infantry_Rifleman, -0.4f, StanceId.Crouched);
        Unit(TkbEntityTypes.Civilian_AdultMale, -1.4f);   // a PERSON (TkbEntityTypes.CivilianPedestrian is drawn as a box)
        var dead = Unit(TkbEntityTypes.Infantry_Rifleman, 0f, dx: -2.4f);
        world.SetComponent(dead, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });   // first seen dead: he lies there

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        // face-on: the camera east of them, looking west at their faces
        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y + 0.1f, ground + 1.0f), 5.6f, MathF.PI, -0.10f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "face-1-front.png"));
        Assert.True(LitShader.Shared.IsValid, "the shader with the body surface compiled");   // ⭐ CE-1101 — else Raylib draws unlit, silently
        Assert.Equal(BodySurface.Glsl, LitShader.Surface);       // ⭐ CE-1101 — and it IS the body surface (else the counters lie: nothing is painted)
        Assert.Equal(5, bodies.FacesPainted);                    // ⭐ CE-1101 (§6r) — five faces painted by the shader
        Assert.InRange(bodies.FaceDetailsDrawn, 4, 5);           // and a helmet or hair box each (a civilian may be bald)

        // close on the standing riflemen
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y + 1.1f, ground + 1.55f), 1.6f, MathF.PI, -0.05f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "face-2-close.png"));

        // from above and behind them: the helmets, and the dead man's face looking up
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 1.2f, spot.Y, ground + 0.4f), 5.5f, 0.35f, -0.75f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "face-3-above.png"));
    }

    /// <summary>
    /// ⭐ CE-1098 (docs/DESIGN_Map_3D_Mode.md §6p) — the (V) acceptance for blood: five riflemen facing east at health 100, 85, 50 and 15,
    /// and a dead one; more spots the more hurt he is (0 + 2 + 4 + 7 + 8). Face-on, then from above. Screenshots <c>blood-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1098_V_BloodSpots_GrowAsTheyAreHurt()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        void Man(float dy, float health, float dx = 0f)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // facing +x (east)
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
        }
        Man(1.8f, 100f);
        Man(0.6f, 85f);
        Man(-0.6f, 50f);
        Man(-1.8f, 15f);
        Man(0f, 0f, dx: -2.4f);   // dead: on his back behind them

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 1.0f), 5.8f, MathF.PI, -0.10f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "blood-1-front.png"));
        Assert.Equal(0 + 2 + 4 + 7 + 8, bodies.StainsDrawn);

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 1.2f, spot.Y, ground + 0.4f), 5.5f, 0.35f, -0.75f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "blood-2-above.png"));
    }

    /// <summary>
    /// ⭐ CE-1105 (docs/DESIGN_Map_3D_Mode.md §6u) — the (V) acceptance for a burst you can see: an AH-64 hovering at 20 m fires its chin M134
    /// at a T-72 80 m ahead; 0.12 s later the stream of tracer dashes runs from the chin turret toward the tank. Side-on, then from behind the
    /// helicopter; then a doors-off UH-60's door gunners, the south one firing. Screenshots <c>stream-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1105_V_TheAttackHelicopterFiresABurst()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        Entity Put(long type, float dx, float dy, float up)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y) + up), Rotation = Quaternion.Identity });   // facing +x
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            return e;
        }
        var heli = Put(TkbEntityTypes.Heli_AH64, 0f, 0f, 1.33f + 20f);
        var tank = Put(TkbEntityTypes.Tank_T72, 80f, 0f, 0f);
        const double now = 3.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
        Hrot.UI.Common.Effects.RecentShots.In(world).Record(heli, 0, now - 0.12, world.GetComponentRO<SimTransform>(tank).Position + new Vector3(0, 0, 1.2f));

        // a doors-off Black Hawk (404) hovering 15 m up behind it, its two door gunners at their M134s (seats 8 / 10, stations 9 / 11 — the
        //   preset's own); the south door gun fires at the ground to the south-east
        var hawk = Put(TkbEntityTypes.Heli_UH60_DoorsOff, -14f, 30f, 1.75f + 15f);
        var hawkAt = world.GetComponentRO<SimTransform>(hawk).Position;
        var doorGun = Entity.Null;
        var doorSeats = tkb.GetByType(TkbEntityTypes.Heli_UH60_DoorsOff)!.GetDescriptor<CarrierDefDto>()!.Seats;
        foreach (var (gunnerSeat, side) in new[] { (8, 1f), (10, -1f) })
        {
            var man = Put(TkbEntityTypes.Infantry_Rifleman, 0f, 0f, 0f);
            world.SetComponent(man, world.GetComponent<SimTransform>(hawk));   // the sim keeps a rider at the vehicle's reference point
            world.AddComponent(man, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = hawk, Exposed = 1, Seat = (byte)gunnerSeat });
            var gun = world.CreateEntity();
            world.AddComponent(gun, new SimTransform { Position = hawkAt + new Vector3(doorSeats[gunnerSeat + 1].X, doorSeats[gunnerSeat + 1].Y, doorSeats[gunnerSeat + 1].Z), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, side * MathF.PI / 2f) });
            world.AddComponent(gun, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.WeaponSystem_M134Minigun) });
            world.AddComponent(gun, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1 }); world.AddComponent(gun, new Fdp.Toolkit.Combat.Mountable());
            world.AddComponent(gun, new Fdp.Toolkit.Combat.WeaponSystemState { Deploy = Fdp.Toolkit.Combat.WeaponDeploy.Deployed });
            world.AddComponent(gun, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = hawk, Exposed = 1, Seat = (byte)(gunnerSeat + 1) });
            if (side < 0) doorGun = gun;
        }
        float gx = hawkAt.X + 45f, gy = hawkAt.Y - 55f;
        Hrot.UI.Common.Effects.RecentShots.In(world).Record(doorGun, 0, now - 0.10, new Vector3(gx, gy, G(gx, gy)));

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        var rounds = new Hrot.UI.Common.Effects.ProjectileLayer(() => world, () => tkb, () => sw.Camera3D) { GroundHeight = G };
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        canvas.AddLayer(rounds);
        sw.Set(true, animate: false);

        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 40f, spot.Y, ground + 16f), 75f, MathF.PI * 0.5f, -0.10f);   // from the south, above the roofs
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "stream-1-side.png"));
        Assert.Equal(2, rounds.StreamsDrawn);   // the chin gun and the door gun

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 40f, spot.Y, ground + 4f), 62f, 0.25f, -0.65f);   // behind the helicopter, looking down the stream
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "stream-2-behind.png"));

        sw.Camera3D.Pose = new CameraPose(hawkAt + new Vector3(3.1f, -1.0f, -0.4f), 5.5f, MathF.PI * 0.62f, -0.05f);   // from the south-east, close: the door gunners
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "stream-3-door-gun.png"));
        Assert.Equal(2, rounds.StreamsDrawn);
    }

    /// <summary>
    /// ⭐ CE-1102 / CE-1107 (docs/DESIGN_Map_3D_Mode.md §6n) — backend's weapon PRESETS drawn: the HMMWV (102) with its roof-ring M2 and
    /// gunner, the DShK technical (108) and the minigun technical (109), each crewed from its own catalogue seats as the sim spawns them
    /// (a seat's <c>StartWith</c>: a weapon at its station's place, a man embarked in his seat). Screenshot <c>presets-1.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1102_V_TheArmedPresets()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        int crew = 0, weapons = 0;
        void Preset(long type, float dx)
        {
            var host = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y;
            world.AddComponent(host, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // facing east
            world.AddComponent(host, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            var at = world.GetComponentRO<SimTransform>(host).Position;
            var seats = tkb.GetByType(type)!.GetDescriptor<CarrierDefDto>()!.Seats;
            for (int s = 0; s < seats.Count; s++)
            {
                if (seats[s].StartWith == 0) continue;
                var e = world.CreateEntity();
                world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(seats[s].StartWith) });
                world.AddComponent(e, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = host, Exposed = (byte)(seats[s].Exposed != false ? 1 : 0), Seat = (byte)s });
                if (seats[s].Role == Fdp.Toolkit.Behavior.Components.SeatRole.Station)
                {
                    world.AddComponent(e, new SimTransform { Position = at + new Vector3(seats[s].X, seats[s].Y, seats[s].Z), Rotation = Quaternion.Identity });
                    world.AddComponent(e, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1 }); world.AddComponent(e, new Fdp.Toolkit.Combat.Mountable());
                    world.AddComponent(e, new Fdp.Toolkit.Combat.WeaponSystemState { Deploy = Fdp.Toolkit.Combat.WeaponDeploy.Deployed });
                    weapons++;
                }
                else
                {
                    world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });   // a rider at the host's reference
                    world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
                    if (seats[s].Exposed != false) crew++;   // an enclosed rider is not drawn
                }
            }
        }
        Preset(TkbEntityTypes.Truck_HMMWV, -7f);
        Preset(TkbEntityTypes.Technical_Dshk, 0f);
        Preset(TkbEntityTypes.Technical_Minigun, 7f);
        Assert.Equal(3, weapons);   // an M2, a DShK, an M134 — each in its station

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 1.5f), 17f, MathF.PI * 0.62f, -0.30f);   // from the south-east, above
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "presets-1.png"));
        Assert.Equal(3 + weapons + crew, bodies.BodiesDrawn);
    }

    /// <summary>
    /// ⭐ CE-1122 (docs/DESIGN_Map_3D_Mode.md §6y) — blood where he was hit: a soldier hit in the chest, the left upper arm and the right
    /// shin; one hit in the side with a fragment; one burned on the back; a dead man with his marks where he fell. Screenshot <c>hit-marks.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1122_V_BloodWhereHeWasHit()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Physics.BodyParts.HitMarks>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        int marks = 0;
        void Man(float dx, float health, params (byte Part, Vector3 At, Fdp.Toolkit.Physics.BodyParts.HitMarkKind Kind)[] hits)
        {
            var m = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y;
            world.AddComponent(m, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI * 0.5f) });   // facing north, toward the camera
            world.AddComponent(m, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            world.AddComponent(m, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(m, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
            var hm = new Fdp.Toolkit.Physics.BodyParts.HitMarks();
            foreach (var h in hits) hm.Add(h.Part, h.At, 0, h.Kind);
            world.AddComponent(m, hm);
            marks += hits.Length;
        }
        var bullet = Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet;
        Man(-1.6f, 40f, (4, new Vector3(0.5f, 0.15f, 0.1f), bullet), (6, new Vector3(0.1f, 0.5f, 0f), bullet), (3, new Vector3(0.1f, 0f, 0.5f), bullet));
        Man(0f, 70f, (4, new Vector3(0.1f, -0.5f, 0.0f), Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Fragment), (5, new Vector3(0.5f, 0.2f, -0.2f), Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Fragment));
        Man(1.6f, 60f, (4, new Vector3(-0.5f, 0f, 0.2f), Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Burn), (4, new Vector3(0.5f, -0.1f, -0.25f), bullet));
        Man(3.4f, 0f, (4, new Vector3(0.5f, 0.0f, 0.15f), bullet), (0, new Vector3(0.1f, 0f, 0.5f), bullet));   // dead: his marks where he fell

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 0.9f, spot.Y, ground + 0.9f), 5.5f, MathF.PI * 1.5f, -0.22f);   // from the north, the men facing it
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "hit-marks.png"));
        Assert.Equal(marks, bodies.StainsDrawn);   // every mark drawn on its part; none from the seeded fallback
    }

    /// <summary>
    /// ⭐ CE-6572 (docs/DESIGN_Map_3D_Mode.md §6y, vehicles) — bullet holes in a parked car and a sedan, seen from the shot side: every mark is a hole
    /// drawn. Screenshot <c>vehicle-holes.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE6572_V_BulletHolesOnCars()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Physics.BodyParts.HitMarks>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        int marks = 0;
        void Car(float dx, long type)
        {
            var c = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y;
            world.AddComponent(c, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });
            world.AddComponent(c, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
            Span<Fdp.Toolkit.Physics.BodyParts.BodyBox> boxes = stackalloc Fdp.Toolkit.Physics.BodyParts.BodyBox[Fdp.Toolkit.Physics.BodyParts.VehicleBody.MaxBoxes];
            foreach (var (hx, hz) in new[] { (-1.2f, 0.6f), (-0.4f, 0.75f), (0.2f, 0.5f), (0.5f, 1.15f), (1.4f, 0.7f) })   // from the north, into the left side
                if (Fdp.Toolkit.Physics.BodyParts.BodyPartRay.TryHit(world, c, new Vector3(x + hx, y + 10f, G(x, y) + hz), new Vector3(x + hx, y - 10f, G(x, y) + hz), boxes, out var hit, out _))
                {
                    Fdp.Toolkit.Physics.BodyParts.HitMarksWriter.Mark(world, c, hit.Part, hit.LocalPoint, (byte)hit.Face, Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet, hit.Box, hit.Dir);
                    marks++;
                }
        }
        Car(-2.8f, TkbEntityTypes.Obstacle_Car);
        Car(2.8f, TkbEntityTypes.Urban_CivilianCar);   // drawn with a sedan kit, hit as the generic car

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, G(spot.X, spot.Y) + 0.7f), 8f, MathF.PI * 1.5f, -0.2f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "vehicle-holes.png"));
        Assert.True(marks >= 6, $"marks {marks}");
        Assert.Equal(marks, bodies.StainsDrawn);
    }

    /// <summary>
    /// ⭐ CE-1146 (docs/DESIGN_Map_3D_Mode.md §6aa) — the weather's sky at eye height over the town: a clear noon, a sunset (the warm horizon,
    /// the sun's disc), the darkest night (still a dusk — the user's twilight floor), and a 150 m fog. The production camera, shader and
    /// layers; the atmosphere set as WeatherSkyLayer sets it in first person. Screenshots <c>weather-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1146_V_NoonSunsetNightAndFog()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        for (int i = 0; i < 3; i++)
        {
            var m = world.CreateEntity();
            float x = spot.X + 4f + i * 1.5f, y = spot.Y - 6f;
            world.AddComponent(m, new SimTransform { Position = new Vector3(x, y, G(x, y)) });
            world.AddComponent(m, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            world.AddComponent(m, new StanceIntent { TargetStance = StanceId.Standing });
        }

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(new EntityBodyLayer3D(() => world, () => tkb));
        sw.Set(true, animate: false);
        float ground = G(spot.X, spot.Y);
        // looking south, a little up, from eye height: the sun is in the south at noon and set in the south-west in the sunset shot
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y - 8f, ground + 1.6f), 8f, MathF.PI * 1.5f, -0.02f);

        static Fdp.Toolkit.Weather.WeatherSample S(double el, double az, float light, float vis = 20000f)
            => new() { SunElevationDeg = el, SunAzimuthDeg = az, RelativeLight = light, VisibilityM = vis };
        float Shot(string name, Fdp.Toolkit.Weather.WeatherSample sample)
        {
            sw.Camera3D.Atmosphere = WeatherSky.Of(sample);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            string path = Path.Combine(shots, name);
            frame.Screenshot(path);
            var img = Raylib.LoadImage(path);
            try
            {
                double sum = 0; int n = 0;
                for (int y = 0; y < img.Height; y += 20)
                    for (int x = 0; x < img.Width; x += 20) { var c = Raylib.GetImageColor(img, x, y); sum += 0.299 * c.R + 0.587 * c.G + 0.114 * c.B; n++; }
                return (float)(sum / Math.Max(1, n));
            }
            finally { Raylib.UnloadImage(img); }
        }

        float noon = Shot("weather-noon.png", S(55, 180, 1f));
        float sunset = Shot("weather-sunset.png", S(2, 200, 0.32f));
        float night = Shot("weather-night.png", S(-35, 0, 0.001f));
        float fog = Shot("weather-fog.png", S(40, 180, 0.8f, vis: 150f));

        // ⭐ CE-1146 (2026-10-19) — the FREE camera in the same 150 m fog, 120 m from what it looks at: the fog starts there, so the ground
        //   it looks at is seen (with the fog from the eye it would be ~85 % fog colour), and the far town fades
        var mist = WeatherSky.Of(S(40, 180, 0.8f, vis: 150f));
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 5f, spot.Y - 6f, ground), 120f, MathF.PI * 1.5f, -0.55f);
        Shot("weather-free-camera-fog.png", S(40, 180, 0.8f, vis: 150f));
        var centreShot = Raylib.LoadImage(Path.Combine(shots, "weather-free-camera-fog.png"));
        Color centre;
        try { centre = Raylib.GetImageColor(centreShot, centreShot.Width / 2, centreShot.Height / 2); }
        finally { Raylib.UnloadImage(centreShot); }
        int fogDistance = Math.Abs(centre.R - mist.SkyHorizon.R) + Math.Abs(centre.G - mist.SkyHorizon.G) + Math.Abs(centre.B - mist.SkyHorizon.B);
        Assert.True(fogDistance > 40, $"what the free camera looks at is fogged out: centre {centre.R},{centre.G},{centre.B} vs fog {mist.SkyHorizon.R},{mist.SkyHorizon.G},{mist.SkyHorizon.B}");
        sw.Camera3D.Atmosphere = null;

        Assert.True(night < noon * 0.75f, $"night {night:F0} darker than noon {noon:F0}");
        Assert.True(night > noon * 0.25f, $"but never black: night {night:F0} vs noon {noon:F0} (the twilight floor)");
        Assert.True(sunset < noon, $"sunset {sunset:F0} vs noon {noon:F0}");
        Assert.True(fog > 0f);
    }

    /// <summary>
    /// ⭐ CE-1146 CL (docs/DESIGN_Map_3D_Mode.md §6aa.CL; 🔒 user, 2026-10-22: <i>"yes exactly that"</i>) — the cloud decks through the
    /// production camera: from eye height looking up, scattered cumulus, an overcast stratus and cirrus streaks, each a sky unlike the clear
    /// one; and a FREE camera high above a deck still sees the map (the deck is background — the world is drawn over it). Screenshots
    /// <c>weather-clouds-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1146_V_CL_CloudLayers_FromBelow_AndTheMapStaysVisibleFromAbove()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        sw.Set(true, animate: false);
        float ground = G(spot.X, spot.Y);

        var noon = new Fdp.Toolkit.Weather.WeatherSample { SunElevationDeg = 50, SunAzimuthDeg = 180, RelativeLight = 1f, VisibilityM = 20000f };
        Fdp.Toolkit.Weather.WeatherSample With(byte octas, Fdp.Toolkit.Weather.CloudKind kind, float baseM)
        {
            var w = Fdp.Toolkit.Weather.WeatherConditions.Standard;
            w.CloudCount = 1;
            w.SetCloud(0, baseM, 500f, octas, kind);
            return noon with { Clouds = Fdp.Toolkit.Weather.CloudDeck.Of(w), CloudOctasAbove = octas };
        }
        Image Shot(string name, Fdp.Toolkit.Weather.WeatherSample sample, bool deck = true)
        {
            sw.Camera3D.Atmosphere = deck ? WeatherSky.Of(sample) : WeatherSky.Of(sample) with { Clouds = null };
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            string path = Path.Combine(shots, name);
            frame.Screenshot(path);
            return Raylib.LoadImage(path);
        }
        // the share of the sky band (the top third) that is CLOUD — grey to white, not the sky's blue (an octas count greys the sky
        //   itself, WS-3, so "differs from the clear shot" would count the gaps too)
        static float Cloud(Image a)
        {
            int cloud = 0, n = 0;
            for (int y = 0; y < a.Height / 3; y += 4)
                for (int x = 0; x < a.Width; x += 4)
                {
                    var p = Raylib.GetImageColor(a, x, y);
                    int lo = Math.Min(p.R, Math.Min(p.G, p.B)), hi = Math.Max(p.R, Math.Max(p.G, p.B));
                    if (lo > 90 && hi - lo < 22) cloud++;   // grey to white: a lit top or an overcast's underside
                    n++;
                }
            return cloud / (float)Math.Max(1, n);
        }
        // the share of the sky band that a translucent deck (cirrus) BRIGHTENS against the clear sky
        static float Brighter(Image clearShot, Image a)
        {
            int lit = 0, n = 0;
            for (int y = 0; y < a.Height / 3; y += 4)
                for (int x = 0; x < a.Width; x += 4)
                {
                    var p = Raylib.GetImageColor(clearShot, x, y); var q = Raylib.GetImageColor(a, x, y);
                    if (q.R + q.G + q.B - (p.R + p.G + p.B) > 60) lit++;
                    n++;
                }
            return lit / (float)Math.Max(1, n);
        }

        // from eye height, looking south and up
        const float up = 0.35f;   // the pose names the LOOK-AT point: put it 8 m ahead of an eye 1.6 m above the ground
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y - 8f * MathF.Cos(up), ground + 1.6f + 8f * MathF.Sin(up)), 8f, MathF.PI * 1.5f, up);
        var clear = Shot("weather-clouds-clear.png", noon);
        var scattered = Shot("weather-clouds-scattered-cumulus.png", With(4, Fdp.Toolkit.Weather.CloudKind.Cumulus, ground + 1500f));
        var overcast = Shot("weather-clouds-overcast-stratus.png", With(8, Fdp.Toolkit.Weather.CloudKind.Stratus, ground + 600f));
        var cirrus = Shot("weather-clouds-cirrus.png", With(3, Fdp.Toolkit.Weather.CloudKind.Cirrus, ground + 7000f));
        Assert.Equal(1, CloudDeckRenderer.LayersDrawn);
        try
        {
            float cl = Cloud(clear), sc = Cloud(scattered), ov = Cloud(overcast), ci = Brighter(clear, cirrus);
            Assert.True(cl < 0.01f, $"a clear sky has no cloud ({cl:P0})");
            Assert.True(sc > 0.2f && sc < 0.85f, $"scattered cumulus: part of the sky ({sc:P0})");
            Assert.True(ov > 0.9f, $"an overcast hides the blue ({ov:P0})");
            Assert.True(ci > 0.1f && ci < 0.85f, $"cirrus: streaks brighten part of the sky ({ci:P0})");
        }
        finally { Raylib.UnloadImage(clear); Raylib.UnloadImage(scattered); Raylib.UnloadImage(overcast); Raylib.UnloadImage(cirrus); }

        // a FREE camera 3 km up, looking down through a deck 600 m up: the map is not covered
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground), 3000f, MathF.PI * 1.5f, -1.2f);
        // ⚠ the same weather with the deck taken out: an overcast dims the light (WS-2), so only the DECK may differ
        var overcastAbove = With(8, Fdp.Toolkit.Weather.CloudKind.Stratus, ground + 600f);
        var mapClear = Shot("weather-clouds-from-above-no-deck.png", overcastAbove, deck: false);
        var mapCloud = Shot("weather-clouds-from-above-overcast.png", overcastAbove);
        try
        {
            var c0 = Raylib.GetImageColor(mapClear, mapClear.Width / 2, mapClear.Height / 2);
            var c1 = Raylib.GetImageColor(mapCloud, mapCloud.Width / 2, mapCloud.Height / 2);
            Assert.True(Math.Abs(c0.R - c1.R) + Math.Abs(c0.G - c1.G) + Math.Abs(c0.B - c1.B) < 40,
                $"the map under a deck stays visible: {c0.R},{c0.G},{c0.B} vs {c1.R},{c1.G},{c1.B}");
        }
        finally { Raylib.UnloadImage(mapClear); Raylib.UnloadImage(mapCloud); sw.Camera3D.Atmosphere = null; }
    }

    /// <summary>
    /// ⭐ CE-1146 PR-1 (docs/DESIGN_Map_3D_Mode.md §6aa) — rain and snow over the 3-D scene, through the PRODUCTION path: a global weather entity
    /// (<c>WeatherConditions</c>) raining 6 mm/h with a wind, <c>WeatherSkyLayer.Update</c> sampling it at what the camera looks at, its overlay
    /// drawing the drops. Dry ⇒ none; rain ⇒ as many as the rate asks, and the frame differs from the dry one; then snow. Screenshots
    /// <c>weather-rain.png</c>, <c>weather-snow.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1146_V_PR1_RainAndSnow_FromTheWorldsWeather()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>();
        world.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        for (int i = 0; i < 3; i++)
        {
            var m = world.CreateEntity();
            float x = spot.X + 4f + i * 1.5f, y = spot.Y - 6f;
            world.AddComponent(m, new SimTransform { Position = new Vector3(x, y, G(x, y)) });
            world.AddComponent(m, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            world.AddComponent(m, new StanceIntent { TargetStance = StanceId.Standing });
        }
        var env = world.CreateEntity();
        world.AddComponent(env, Fdp.Toolkit.Weather.ScenarioClock.Default);
        var weather = Fdp.Toolkit.Weather.WeatherConditions.SteadyWind(new Vector2(-8f, 0f));   // blowing west: from the right, looking south
        world.AddComponent(env, weather);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(new EntityBodyLayer3D(() => world, () => tkb));
        var sky = new WeatherSkyLayer(sw, () => world);
        canvas.AddLayer(sky);
        sw.Set(true, animate: false);
        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y - 8f, ground + 1.6f), 30f, MathF.PI * 1.5f, -0.15f);

        string Shot(string name)
        {
            sky.Update(0.016f);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            string path = Path.Combine(shots, name);
            frame.Screenshot(path);
            return path;
        }
        string dry = Shot("weather-dry.png");
        Assert.Equal(0, sky.DropsDrawn);

        weather.Precipitation = (byte)Fdp.Toolkit.Weather.PrecipitationKind.Rain;
        weather.PrecipitationMmPerHour = 6f;
        world.SetComponent(env, weather);
        string rain = Shot("weather-rain.png");
        Assert.Equal(Precipitation.CountOf(Fdp.Toolkit.Weather.PrecipitationKind.Rain, 6f), sky.DropsDrawn);

        var a = Raylib.LoadImage(dry);
        var b = Raylib.LoadImage(rain);
        int changed = 0, n = 0;
        try
        {
            for (int y = 0; y < a.Height; y += 4)
                for (int x = 0; x < a.Width; x += 4)
                {
                    var p = Raylib.GetImageColor(a, x, y); var q = Raylib.GetImageColor(b, x, y);
                    if (Math.Abs(p.R - q.R) + Math.Abs(p.G - q.G) + Math.Abs(p.B - q.B) > 24) changed++;
                    n++;
                }
        }
        finally { Raylib.UnloadImage(a); Raylib.UnloadImage(b); }
        Assert.True(changed > n / 200, $"the rain shows: {changed} of {n} sampled pixels changed");

        weather.Precipitation = (byte)Fdp.Toolkit.Weather.PrecipitationKind.Snow;
        weather.PrecipitationMmPerHour = 2f;
        world.SetComponent(env, weather);
        Shot("weather-snow.png");
        Assert.Equal(Precipitation.CountOf(Fdp.Toolkit.Weather.PrecipitationKind.Snow, 2f), sky.DropsDrawn);
    }

    /// <summary>
    /// ⭐ CE-1119 U-2 (docs/DESIGN_Map_3D_Mode.md §6w) — the ejection: three pilots in the sky — on the seat with its rocket burning, on the
    /// seat burnt out, and under an opening canopy with the empty seat falling away beneath him. Screenshot <c>airborne-5-ejection.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1119_V_U2_TheEjectionSeat()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Motion.Descent>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        const double Now = 100.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = Now });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float ground = query.GroundHeightAt(spot.X, spot.Y);
        void Pilot(float dx, float up, Fdp.Toolkit.Motion.DescentPhase phase, double since)
        {
            var m = world.CreateEntity();
            world.AddComponent(m, new SimTransform { Position = new Vector3(spot.X + dx, spot.Y, ground + up), Rotation = Quaternion.Identity });
            world.AddComponent(m, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Pilot) });
            world.AddComponent(m, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(m, new Fdp.Toolkit.Motion.Descent { Kind = Fdp.Toolkit.Motion.DescentKind.Ejection, Phase = phase, PhaseSince = (SimInstant)(Now - since),
                                                                   Canopy = Fdp.Toolkit.Motion.CanopyKind.Round });
        }
        Pilot(-4f, 40f, Fdp.Toolkit.Motion.DescentPhase.Exit, 0.3);
        Pilot(0f, 40f, Fdp.Toolkit.Motion.DescentPhase.Exit, 1.3);
        Pilot(5f, 38f, Fdp.Toolkit.Motion.DescentPhase.Deploying, 0.45);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 0.5f, spot.Y, ground + 38.5f), 13f, -MathF.PI / 2f, -0.05f);   // from the south, level
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "airborne-5-ejection.png"));
        Assert.Equal(3, bodies.EjectionSeatsDrawn);
    }

    /// <summary>
    /// ⭐ CE-13166 (Airborne §11.10, mockup cargo-canopies.svg) — a HMMWV on a cargo drop in a REAL frame, at three phases: opening, open, and touched down (the canopies collapsing behind it), plus a landed,
    /// still rigged one with no descent (the platform only) and one freed (nothing). Extraction (Exit) shows the platform, no canopy. The canopies are drawn whatever the screen band; a steady frame allocates
    /// no more than the same frame without them. 🔴 Red-proof: <c>DrawCargoDrop</c> not called ⇒ no canopy. Shots <c>ce13166-cargo-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE13166_ACargoDrop_ThreeCanopies_AtEveryPhase()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Motion.Descent>();
        world.RegisterComponent<Fdp.Toolkit.Motion.CargoRig>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        const double Now = 100.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = Now });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float ground = query.GroundHeightAt(spot.X, spot.Y);
        Entity Load(float dx, float up, Fdp.Toolkit.Motion.DescentPhase? phase, double since, float touchdown = 0f, float deRigged = 0f)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(spot.X + dx, spot.Y, ground + up), Rotation = Quaternion.Identity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Truck_HMMWV) });
            world.AddComponent(e, new Fdp.Toolkit.Motion.CargoRig { TouchdownMps = touchdown, DeRigged01 = deRigged });
            if (phase is { } p)
                world.AddComponent(e, new Fdp.Toolkit.Motion.Descent { Kind = Fdp.Toolkit.Motion.DescentKind.CargoDrop, Phase = p, PhaseSince = (SimInstant)(Now - since), Canopy = Fdp.Toolkit.Motion.CanopyKind.Round });
            return e;
        }
        var opening = Load(-60f, 40f, Fdp.Toolkit.Motion.DescentPhase.Deploying, 2.0);
        var open = Load(0f, 40f, Fdp.Toolkit.Motion.DescentPhase.Canopy, 3.0);
        var down = Load(60f, 0f, Fdp.Toolkit.Motion.DescentPhase.Landed, 0.6, touchdown: 8f);
        var rigged = Load(-22f, 0f, null, 0, touchdown: 8f);
        var freed = Load(22f, 0f, null, 0, touchdown: 8f, deRigged: 1f);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 32f), 175f, -MathF.PI / 2f, -0.04f);   // from the south, level: all five
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "ce13166-cargo-phases.png"));
        Assert.Equal(9, bodies.CargoCanopiesDrawn);                // three each: opening, open, collapsing
        Assert.Equal(4, bodies.CargoPlatformsDrawn);               // those three + the landed one still rigged; not the freed one

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 52f), 72f, -MathF.PI / 2f, -0.02f);   // the open one alone, as the mockup's side view
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "ce13166-cargo-open.png"));
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 42f, spot.Y, ground + 4f), 45f, -MathF.PI / 2f, -0.35f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "ce13166-cargo-landed.png"));

        // Exit (on its rollers down the hold): the platform, no canopy
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 32f), 175f, -MathF.PI / 2f, -0.04f);
        world.SetComponent(open, new Fdp.Toolkit.Motion.Descent { Kind = Fdp.Toolkit.Motion.DescentKind.CargoDrop, Phase = Fdp.Toolkit.Motion.DescentPhase.Exit, PhaseSince = (SimInstant)(Now - 0.5), Canopy = Fdp.Toolkit.Motion.CanopyKind.Round });
        frame.Step(canvas.Draw);
        Assert.Equal(6, bodies.CargoCanopiesDrawn);
        Assert.Equal(4, bodies.CargoPlatformsDrawn);

        long Steady()
        {
            for (int i = 0; i < 3; i++) frame.Step(canvas.Draw);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) frame.Step(canvas.Draw);
            return (GC.GetAllocatedBytesForCurrentThread() - before) / 20;
        }
        long with = Steady();
        foreach (var e in new[] { opening, open, down }) world.RemoveComponent<Fdp.Toolkit.Motion.Descent>(e);
        foreach (var e in new[] { rigged, down, opening, open, freed }) world.RemoveComponent<Fdp.Toolkit.Motion.CargoRig>(e);
        long without = Steady();
        Assert.Equal((0, 0), (bodies.CargoCanopiesDrawn, bodies.CargoPlatformsDrawn));
        Assert.True(with - without < 64, $"the cargo drawing allocates nothing per steady frame: {with} B with, {without} B without");
    }

    /// <summary>
    /// ⭐ CE-1119 (docs/DESIGN_Map_3D_Mode.md §6w) — airborne: a doors-off UH-60 hovering 12 m up, ROPING, two SF men on its ropes; a stick of
    /// paratroopers in every phase (the exit tuck, a free-fall arch, a canopy opening, round canopies — one banked —, a ram-air wing banked
    /// in a spiral, the flare, the landing roll, sitting up landed). Then the hold ends: the ropes are cut and lie where they fell, and a man
    /// whose descent ended is not drawn jumping from his seat. Screenshots <c>airborne-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1119_V_FastRopes_Canopies_AndEveryDescentPhase()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Motion.Descent>();
        world.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        const double Now = 100.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = Now });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        float ground = G(spot.X, spot.Y);

        // the helicopter, roping, nose east
        var heli = world.CreateEntity();
        world.AddComponent(heli, new SimTransform { Position = new Vector3(spot.X, spot.Y, ground + 12f), Rotation = Quaternion.Identity });
        world.AddComponent(heli, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Heli_UH60_DoorsOff) });
        world.AddComponent(heli, new Fdp.Toolkit.Navigation.NavigationStatus { Phase = Fdp.Toolkit.Navigation.NavigationPhase.Roping });
        Entity Man(long type, Vector3 at, Quaternion facing, Fdp.Toolkit.Motion.Descent? descent)
        {
            var m = world.CreateEntity();
            world.AddComponent(m, new SimTransform { Position = at, Rotation = facing });
            world.AddComponent(m, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(m, new StanceIntent { TargetStance = StanceId.Standing });
            if (descent is { } dsc) world.AddComponent(m, dsc);
            return m;
        }
        // the two SF men first SEATED in the cabin (seen riding at its height), then out on the ropes
        var roper = new List<Entity>();
        var onRope = new List<(Vector3 At, Quaternion Facing, Fdp.Toolkit.Motion.Descent D)>();
        for (int k = 0; k < 2; k++)
        {
            Assert.True(Fdp.Toolkit.Motion.DescentRules.TryAnchor(world, new Fdp.Toolkit.Motion.Descent { Anchor = heli, AnchorIndex = (byte)k }, out var top, out _, out _));
            var m = Man(TkbEntityTypes.Infantry_SfOperator, world.GetComponentRO<SimTransform>(heli).Position, Quaternion.Identity, null);
            world.AddComponent(m, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = heli, Exposed = 1, Seat = (byte)(2 + k) });
            roper.Add(m);
            onRope.Add((top - new Vector3(0f, 0f, 4f + 4f * k) - new Vector3(0f, 0f, 1.9f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, k == 0 ? MathF.PI / 2f : -MathF.PI / 2f),
                        new Fdp.Toolkit.Motion.Descent { Kind = Fdp.Toolkit.Motion.DescentKind.FastRope, Phase = Fdp.Toolkit.Motion.DescentPhase.Slide, Anchor = heli, AnchorIndex = (byte)k, PhaseSince = (SimInstant)(Now - 1.0) }));
        }

        // the stick, in a line to the north of the helicopter, each in its phase
        var east = Quaternion.Identity;
        var banked = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 22f * MathF.PI / 180f);
        Fdp.Toolkit.Motion.Descent Para(Fdp.Toolkit.Motion.DescentKind kind, Fdp.Toolkit.Motion.DescentPhase phase, double since,
                                        Fdp.Toolkit.Motion.CanopyKind canopy = Fdp.Toolkit.Motion.CanopyKind.Round)
            => new() { Kind = kind, Phase = phase, PhaseSince = (SimInstant)(Now - since), Canopy = canopy };
        var round = Fdp.Toolkit.Motion.DescentKind.StaticLine;
        var mff = Fdp.Toolkit.Motion.DescentKind.FreeFall;
        float y0 = spot.Y + 14f;
        var stick = new (Fdp.Toolkit.Motion.Descent D, float Height, Quaternion Facing, long Type)[]
        {
            (Para(round, Fdp.Toolkit.Motion.DescentPhase.Exit, 0.2), 30f, east, TkbEntityTypes.Infantry_Paratrooper),
            (Para(mff, Fdp.Toolkit.Motion.DescentPhase.FreeFalling, 3, Fdp.Toolkit.Motion.CanopyKind.RamAir), 34f, east, TkbEntityTypes.Infantry_SfOperator),
            (Para(round, Fdp.Toolkit.Motion.DescentPhase.Deploying, 1.6), 26f, east, TkbEntityTypes.Infantry_Paratrooper),
            (Para(round, Fdp.Toolkit.Motion.DescentPhase.Canopy, 8), 18f, east, TkbEntityTypes.Infantry_Paratrooper),
            (Para(round, Fdp.Toolkit.Motion.DescentPhase.Canopy, 8), 22f, banked, TkbEntityTypes.Infantry_Paratrooper),
            (Para(mff, Fdp.Toolkit.Motion.DescentPhase.Canopy, 8, Fdp.Toolkit.Motion.CanopyKind.RamAir), 16f, banked, TkbEntityTypes.Infantry_SfOperator),
            (Para(mff, Fdp.Toolkit.Motion.DescentPhase.Flare, 0.5, Fdp.Toolkit.Motion.CanopyKind.RamAir), 2.5f, east, TkbEntityTypes.Infantry_SfOperator),
            (Para(round, Fdp.Toolkit.Motion.DescentPhase.Landing, 0.5), 0f, east, TkbEntityTypes.Infantry_Paratrooper),
            (Para(round, Fdp.Toolkit.Motion.DescentPhase.Landed, 5), 0f, east, TkbEntityTypes.Infantry_Paratrooper),
        };
        for (int i = 0; i < stick.Length; i++)
        {
            float x = spot.X - 24f + 12f * i, y = y0;
            Man(stick[i].Type, new Vector3(x, y, G(x, y) + stick[i].Height), stick[i].Facing, stick[i].D);
        }
        int canopies = stick.Count(s => s.D.Phase is not (Fdp.Toolkit.Motion.DescentPhase.Exit or Fdp.Toolkit.Motion.DescentPhase.FreeFalling));

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 6f), 30f, MathF.PI * 1.45f, -0.18f);   // from the south, the helicopter and its ropes
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = Now - 0.3 });
        frame.Step(canvas.Draw);                      // seated in the cabin: the jump tracker sees them ride at its height
        for (int k = 0; k < 2; k++)
        {
            world.RemoveComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(roper[k]);
            world.SetComponent(roper[k], new SimTransform { Position = onRope[k].At, Rotation = onRope[k].Facing });
            world.AddComponent(roper[k], onRope[k].D);
        }
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = Now });
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "airborne-1-ropes.png"));
        Assert.Equal(2, bodies.RopesDrawn);
        Assert.Equal(2 + stick.Length, bodies.DescentsDrawn);
        Assert.Equal(canopies, bodies.CanopiesDrawn);

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 24f, y0, ground + 17f), 78f, MathF.PI * 1.5f, -0.06f);   // the stick, side-on
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "airborne-2-the-stick.png"));
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 60f, y0, ground + 1.5f), 16f, MathF.PI * 1.40f, -0.28f);   // the flare, the roll, landed
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "airborne-3-landing.png"));

        // the hold ends: the men are off the rope, the helicopter stops roping — the ropes are cut, and nobody jumps from a seat
        foreach (var m in roper)   // down: Landed on the ground for a frame (as the slide ends), then the descent is over
        {
            var tf = world.GetComponentRO<SimTransform>(m);
            world.SetComponent(m, tf with { Position = new Vector3(tf.Position.X, tf.Position.Y, G(tf.Position.X, tf.Position.Y)) });
            var dsc = world.GetComponentRO<Fdp.Toolkit.Motion.Descent>(m);
            world.SetComponent(m, dsc with { Phase = Fdp.Toolkit.Motion.DescentPhase.Landed, PhaseSince = (SimInstant)Now });
        }
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = Now + 0.05 });
        frame.Step(canvas.Draw);
        Assert.Equal(2, bodies.RopesDrawn);   // still roping: the ropes hang until the helicopter stops
        foreach (var m in roper) world.RemoveComponent<Fdp.Toolkit.Motion.Descent>(m);
        world.SetComponent(heli, new Fdp.Toolkit.Navigation.NavigationStatus { Phase = Fdp.Toolkit.Navigation.NavigationPhase.Idle });
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = Now + 0.1 });
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 2f), 18f, MathF.PI * 1.45f, -0.30f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "airborne-4-ropes-cut.png"));
        Assert.Equal(0, bodies.RopesDrawn);
        Assert.Equal(2, bodies.CutRopesDrawn);
        Assert.Equal(0, bodies.JumpsDrawn);   // on the ground 0.4 s after they were seen seated 12 m up: their descent, not a jump
    }

    /// <summary>
    /// ⭐ CE-1104 (docs/DESIGN_Map_3D_Mode.md §6t) — the (V) acceptance for a team carry: two medics carrying a wounded soldier on a stretcher,
    /// and a mortar team carrying a 120 mm mortar between them, all facing east. Side-on, then from above. Screenshots <c>team-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1104_V_AStretcher_AndATwoManWeapon()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsAssistingTag>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        Entity Put(long type, float dx, float dy, float health = 100f)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // facing +x (east)
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
            return e;
        }
        // the stretcher: the front medic, the rear one 2 m behind, the casualty half way (as the sim places them)
        var front = Put(TkbEntityTypes.Infantry_Rifleman, 1.0f, 2f);
        var rear = Put(TkbEntityTypes.Infantry_Rifleman, -1.0f, 2f);
        var casualty = Put(TkbEntityTypes.Infantry_Rifleman, 0f, 2f, health: 35f);
        world.AddComponent(front, new Fdp.Toolkit.Behavior.Components.PersonCarrier { CarrySpeedFactor = 0.5f, DragSpeedFactor = 0.3f });
        var list = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1, Assistant = rear };
        list.Passengers[0] = casualty;
        list.SetMode(0, Fdp.Toolkit.Behavior.Components.CarryMode.Stretcher);
        world.AddComponent(front, list);
        world.AddComponent(casualty, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = front, Exposed = 1, Mode = Fdp.Toolkit.Behavior.Components.CarryMode.Stretcher });
        world.AddComponent(rear, new Fdp.Toolkit.Behavior.Components.IsAssistingTag { Carrier = front });
        // the mortar team
        var gunner = Put(TkbEntityTypes.Infantry_Rifleman, 1.0f, -2f);
        var loader = Put(TkbEntityTypes.Infantry_Rifleman, -1.0f, -2f);
        var mortar = world.CreateEntity();
        world.AddComponent(mortar, new SimTransform { Position = world.GetComponentRO<SimTransform>(gunner).Position, Rotation = Quaternion.Identity });
        world.AddComponent(mortar, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.WeaponSystem_Mortar120) });
        world.AddComponent(mortar, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1 }); world.AddComponent(mortar, new Fdp.Toolkit.Combat.Mountable { Portable = (byte)WeaponPortability.TwoMan });
        world.AddComponent(gunner, new Fdp.Toolkit.Behavior.Components.PersonCarrier { CarrySpeedFactor = 0.5f, DragSpeedFactor = 0.3f });
        var crew = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1, Assistant = loader };
        crew.Passengers[1] = mortar;
        world.AddComponent(gunner, crew);
        world.AddComponent(mortar, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = gunner, Seat = 1, Exposed = 1 });   // a carried load is seen
        world.AddComponent(loader, new Fdp.Toolkit.Behavior.Components.IsAssistingTag { Carrier = gunner });

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 0.9f), 8.5f, MathF.PI * 0.5f, -0.12f);   // from the south
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "team-1-side.png"));
        Assert.Equal((Litters: 1, TeamLoads: 1), (Litters: bodies.LittersDrawn, TeamLoads: bodies.TeamLoadsDrawn));

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 0.5f), 7f, 0.4f, -0.8f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "team-2-above.png"));
    }

    /// <summary>
    /// ⭐ CE-1103 (docs/DESIGN_Map_3D_Mode.md §6s) — the (V) acceptance for the AH-64: one on its wheels, one hovering at 18 m with its rotors
    /// turning, a UH-60 beside them for scale. Side-on, then from above and ahead. Screenshots <c>ah64-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1103_V_TheAttackHelicopter()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        void Aircraft(long type, float dx, float dy, float up)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y) + 1.33f + up), Rotation = Quaternion.Identity });   // CG above its wheels
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
        }
        Aircraft(TkbEntityTypes.Heli_AH64, 0f, 0f, 0f);
        Aircraft(TkbEntityTypes.Heli_AH64, 4f, 20f, 18f);
        Aircraft(TkbEntityTypes.Heli_UH60, 2f, -20f, 0f);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        float ground = G(spot.X, spot.Y);
        for (int k = 0; k < 20; k++)   // the hovering one's rotors spool up
        {
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = k / 10.0 });
            sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 2f, spot.Y, ground + 6f), 52f, MathF.PI * 0.5f, -0.10f);
            frame.Step(canvas.Draw);
        }
        frame.Screenshot(Path.Combine(shots, "ah64-1-side.png"));
        Assert.Equal(3, bodies.BodiesDrawn);

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 1f, spot.Y, ground + 1.5f), 16f, MathF.PI + 0.6f, -0.45f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "ah64-2-close.png"));
    }

    /// <summary>
    /// ⭐ CE-1099 (docs/DESIGN_Map_3D_Mode.md §6q) — the (V) acceptance for what people wear: a row of ten civilians (each dressed from his
    /// own seed), three children, and soldiers of each side — two friends (woodland), two hostiles (fleck), one neutral (plain). Face-on,
    /// then from above. Screenshots <c>dress-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1099_V_Civilians_Children_AndSoldiersBySide()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<EntityInfo>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        void Person(long type, float dx, float dy, ForceId side = ForceId.Neutral)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // facing +x (east)
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(e, new EntityInfo { ForceId = side });
        }
        long civilian = TkbEntityTypes.Civilian_AdultMale, child = TkbEntityTypes.Civilian_Child;
        for (int i = 0; i < 10; i++) Person(civilian, 0f, 4.5f - i * 0.9f);
        Person(child, 1.0f, 2.2f); Person(child, 1.0f, 1.3f); Person(child, 1.0f, 0.4f);
        Person(TkbEntityTypes.Infantry_Rifleman, 2.6f, 2.0f, ForceId.Friend);    // in front of the civilians (the camera is east)
        Person(TkbEntityTypes.Infantry_Rifleman, 2.6f, 1.0f, ForceId.Friend);
        Person(TkbEntityTypes.Infantry_Rifleman, 2.6f, -0.5f, ForceId.Hostile);
        Person(TkbEntityTypes.Infantry_Rifleman, 2.6f, -1.5f, ForceId.Hostile);
        Person(TkbEntityTypes.Infantry_Rifleman, 2.6f, -3.0f);
        long car = TkbEntityTypes.Urban_CivilianCar;   // ⭐ CE-1100 — three cars behind them, each its own paint
        Person(car, -7.0f, 4.0f); Person(car, -7.0f, 0.0f); Person(car, -7.0f, -4.0f);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 0.9f), 11.5f, MathF.PI, -0.08f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "dress-1-front.png"));
        Assert.True(LitShader.Shared.IsValid, "the shader with the body surface compiled");
        Assert.Equal(4 * 9, bodies.CamoPainted);                  // ⭐ CE-1101 (§6r) — two friends and two hostiles: legs, torso, arms painted
        Assert.Equal(10 + 3 + 5, bodies.FacesPainted);            // every head has its face
        Assert.InRange(bodies.DetailsDrawn, 0, 3 * 13);            // no camouflage boxes: only ties, shirts, skirts and long hair

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 2.6f, spot.Y - 0.5f, ground + 1.1f), 4.6f, MathF.PI, -0.10f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "dress-2-soldiers.png"));

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 0.5f, spot.Y, ground + 0.3f), 9f, 0.3f, -0.8f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "dress-3-above.png"));
    }

    /// <summary>
    /// ⭐ CE-4648 (docs/designs/person-looks/DESIGN_Person_Outfits.md §6) — the (V) acceptance for the Middle-East wardrobes, drawn with the data path's STAND-INS
    /// (robe and abaya = a long box, scarves = the long-hair box in the cloth's colour, chest rig = the vest box): a row each of men, women, boys, girls and the
    /// elderly (1105–1110), and the fighters (2003, 2010, 2012; 2011 merged into 2003, CE-6557) with their rifles. Face-on, then the fighters closer. Screenshots <c>ce4648-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE4648_V_MiddleEastPeople_AndFighters_AreDressedFromTheirWardrobes()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<EntityInfo>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        int people = 0;
        void Person(long type, float dx, float dy, ForceId side = ForceId.Neutral)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // facing +x (east)
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(e, new EntityInfo { ForceId = side });
            people++;
        }
        // the back row: eight of each civilian (the seeds differ per entity); the front row: the fighters
        long[] cast = [1105, 1106, 1107, 1108, 1109, 1110];
        for (int row = 0; row < cast.Length; row++)
            for (int i = 0; i < 6; i++) Person(cast[row], 0.9f * (row % 2), 4.5f - (row * 6 + i) * 0.26f);
        long[] fighters = [TkbEntityTypes.Urban_Insurgent, TkbEntityTypes.Urban_MiddleEastFighter,
                           TkbEntityTypes.Urban_MiddleEastMachineGunner];
        for (int i = 0; i < 8; i++) Person(fighters[i % fighters.Length], 3.0f, 2.6f - i * 0.7f, ForceId.Hostile);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 0.9f), 13f, MathF.PI, -0.08f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "ce4648-1-the-cast.png"));
        Assert.True(LitShader.Shared.IsValid, "the shader with the body surface compiled");
        Assert.Equal(0, bodies.CamoPainted);           // ⭐ OF-11 — the fighters wear their wardrobe, not their side's camouflage
        Assert.Equal(people, bodies.FacesPainted);     // every head has its face
        Assert.True(bodies.DetailsDrawn >= people, "robes, scarves and rigs are details");

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 3.0f, spot.Y - 1.0f, ground + 1.1f), 5.0f, MathF.PI, -0.10f);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "ce4648-2-the-fighters.png"));
    }

    /// <summary>
    /// ⭐ CE-1201 (docs/DESIGN_Entity_Control.md §8p) — the over-the-shoulder view: a rifleman seen from behind his right shoulder, his head
    /// drawn, looking where he aims. Screenshot <c>ce1201-over-the-shoulder.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1201_V_OverTheShoulder()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        var at = new Vector3(spot.X, spot.Y, query.GroundHeightAt(spot.X, spot.Y));
        var man = world.CreateEntity();
        world.AddComponent(man, new SimTransform { Position = at, Rotation = Quaternion.Identity });
        world.AddComponent(man, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
        world.AddComponent(man, new StanceIntent { TargetStance = StanceId.Standing });
        world.AddComponent(man, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed,
            Point = at + new Vector3(50f, 0f, 1.4f) });
        var target = world.CreateEntity();   // something to aim at
        world.AddComponent(target, new SimTransform { Position = at + new Vector3(14f, 1f, 0f), Rotation = Quaternion.Identity });
        world.AddComponent(target, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Truck_HMMWV) });

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb) { FirstPerson = man, ShowFirstPersonHead = true };
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        var cam = sw.Camera3D;
        cam.Yaw = 0f; cam.Pitch = -0.04f; cam.Roll = 0f;
        cam.Distance = cam.MinDistance;
        var eye = at + new Vector3(0f, 0f, 1.65f);
        cam.LookAt = FpsCameraDriver.ShoulderCamera(eye, cam.Forward, ControlScheme.Person, cam.GroundHeight) + cam.Forward * cam.Distance;
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "ce1201-over-the-shoulder.png"));
        Assert.True(bodies.FacesPainted > 0 || bodies.FaceDetailsDrawn > 0 || bodies.PartsDrawn > 10, "he is drawn, his head too");
    }

    /// <summary>
    /// ⭐ CE-1200 (docs/DESIGN_Entity_Control.md §8o) — first person in a vehicle draws the vehicle, from a crew eye: the HMMWV from the
    /// driver's seat (its bonnet ahead), the tank from the commander's hatch (its turret and barrel), the UH-60 from the cockpit. 🔒 User,
    /// live: <i>"in FPS mode the vehicle model should not be turned off — once the camera looks from proper cockpit place, seeing vehicle parts
    /// is not so much distracting"</i>. Screenshots <c>ce1200-crew-eye-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1200_V_FirstPersonInAVehicle_DrawsIt_FromACrewEye()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        var cam = sw.Camera3D;
        foreach (var (type, name, z) in new[] { (TkbEntityTypes.Truck_HMMWV, "hmmwv", 0f), (TkbEntityTypes.Tank_T72, "tank", 0f), (TkbEntityTypes.Heli_UH60, "uh60", 30f) })
        {
            var v = world.CreateEntity();
            var at = new Vector3(spot.X, spot.Y, query.GroundHeightAt(spot.X, spot.Y) + z);
            world.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            world.AddComponent(v, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            bodies.FirstPerson = v;
            frame.Step(canvas.Draw);   // the first frame draws it and learns its crew eye
            Assert.True(bodies.TryGetEyeLocal(v, out var local), $"{name}: a crew eye");
            var eye = at + local;
            cam.Yaw = 0f; cam.Pitch = -0.12f; cam.Roll = 0f;   // looking ahead (east), a little down
            cam.Distance = cam.MinDistance;
            cam.LookAt = eye + cam.Forward * cam.Distance;
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            frame.Screenshot(Path.Combine(shots, $"ce1200-crew-eye-{name}.png"));
            world.DestroyEntity(v);
        }
    }

    /// <summary>
    /// ⭐ CE-1202 (docs/DESIGN_Map_3D_Mode.md §6n N-2) — the DShK technical with its gun swung to the left: the gunner kneels BEHIND the gun,
    /// turned with it, not where his seat was. Screenshot <c>ce1202-gunner-turns.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1202_V_TheTechnicalsGunner_TurnsWithTheGun()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var bodies = StationGunnerScene(TkbEntityTypes.Technical_Dshk, TkbEntityTypes.WeaponSystem_DshkHmg, "ce1202-gunner-turns.png");
        Assert.Equal(1, bodies.GunnersTurned);
    }

    /// <summary>⭐ CE-1459 — the HMMWV's M2 in its roof ring is DRAWN (user, 2026-10-31: "the machine gun on the vehicle is not rendered, i see just the
    /// AI gunner standing there") and turns with its gunner: the station's exposure comes from the type, so an enclosed station would be skipped.
    /// Screenshot <c>ce1459-hmmwv-m2.png</c>.</summary>
    [SkippableFact]
    public void CE1459_TheHmmwvsM2_IsDrawn_AndTurnsWithItsGunner()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var bodies = StationGunnerScene(TkbEntityTypes.Truck_HMMWV, TkbEntityTypes.WeaponSystem_M2Hmg, "ce1459-hmmwv-m2.png");
        Assert.Equal(3, bodies.BodiesDrawn);   // the HMMWV, its gunner AND its M2
        Assert.Equal(1, bodies.GunnersTurned);
    }

    /// <summary>A vehicle of <paramref name="vehicleType"/> with its gunner seated and a <paramref name="weaponType"/> in its station, the gun turned 90°
    /// left and a little up, drawn to <paramref name="png"/>; the bodies layer, for the rail's own assertions.</summary>
    private static EntityBodyLayer3D StationGunnerScene(long vehicleType, long weaponType, string png)
    {
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        var at = new Vector3(spot.X, spot.Y, query.GroundHeightAt(spot.X, spot.Y));
        var carrier = tkb.GetByType(vehicleType)!.GetDescriptor<CarrierDefDto>()!;
        var seats = carrier.Seats;
        // ⭐ each seat's exposure as the TYPE declares it (the runtime's rule) — ⛔ was hard-coded 1, which is how the HMMWV's hidden M2 passed
        byte Exposed(int i) => (byte)((seats[i].Exposed ?? carrier.Exposure == Fdp.Toolkit.Behavior.Components.PassengerExposure.Open) ? 1 : 0);
        int gunnerSeat = seats.FindIndex(x => x.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Gunner);
        int stationSeat = seats.FindIndex(x => x.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Station);
        var technical = world.CreateEntity();   // the vehicle
        world.AddComponent(technical, new SimTransform { Position = at, Rotation = Quaternion.Identity });
        world.AddComponent(technical, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(vehicleType) });
        var gunner = world.CreateEntity();
        world.AddComponent(gunner, new SimTransform { Position = at, Rotation = Quaternion.Identity });
        world.AddComponent(gunner, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
        world.AddComponent(gunner, new StanceIntent { TargetStance = StanceId.Standing });
        world.AddComponent(gunner, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = technical, Exposed = Exposed(gunnerSeat), Seat = (byte)gunnerSeat });
        var gun = world.CreateEntity();
        var st = seats[stationSeat];
        world.AddComponent(gun, new SimTransform { Position = at + new Vector3(st.X, st.Y, st.Z), Rotation = Quaternion.Identity });
        world.AddComponent(gun, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(weaponType) });
        world.AddComponent(gun, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = technical, Exposed = Exposed(stationSeat), Seat = (byte)stationSeat });
        world.AddComponent(gun, new Fdp.Toolkit.Combat.WeaponSystemState { Deploy = Fdp.Toolkit.Combat.WeaponDeploy.Deployed });
        var list = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = (byte)seats.Count };
        list.Passengers[gunnerSeat] = gunner; list.Passengers[stationSeat] = gun;
        world.AddComponent(technical, list);
        var stations = new Fdp.Toolkit.Behavior.Components.CarrierStations { StationMask = (ushort)(1 << stationSeat) };
        stations.Seats[stationSeat] = new Fdp.Toolkit.Behavior.Components.StationSeat { OperatedBy = (sbyte)gunnerSeat, X = st.X, Y = st.Y, Z = st.Z };
        world.AddComponent(technical, stations);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb, (_, e) => e == gun ? new ArticulationPose(MathF.PI / 2f, 0.1f) : ArticulationPose.Neutral);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(at + new Vector3(-1f, 0f, 1.6f), 8f, MathF.PI * 1.25f, -0.45f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, png));
        return bodies;
    }

    /// <summary>
    /// ⭐ CE-1169 / CE-1172 / CE-1173 / CE-1174 (docs/DESIGN_People_Display.md §5 U7, U11, U12, U13) — the (V) acceptance for the people
    /// items of the overnight list: a man on his phone, one with binoculars up, one with a stone ready; the three police officers — the baton
    /// man (cap, vest, belt, baton), the shield man (riot helmet, visor, shield), the launcher man (his launcher's yellow band); and a TOY
    /// rifle lying on the ground, orange. Screenshots <c>people-overnight-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void PeopleOvernight_V_HeldItems_ThePoliceLook_TheToy_TheBand()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<EntityInfo>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        var tkb = Map3DTests.BuiltIn();
        Assert.True(tkb.TryGetByType(TkbEntityTypes.WeaponSystem_PickUpRifle, out var pickUp));
        var toyType = new Fdp.Interfaces.TkbTemplate("Toy rifle", 99_616) { DisType = pickUp!.DisType };
        toyType.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto {
            Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms,
            Appearance = new Fdp.Toolkit.Tkb.Domain.ItemAppearanceDto { Look = Fdp.Toolkit.Tkb.Domain.ItemLook.Rifle } } } });
        tkb.Register(toyType);
        Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(tkb);   // the baton round's warhead: the launcher's band
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        Entity Person(long type, float dx, Fdp.Toolkit.Combat.Components.HeldItemKind held = default,
                      Fdp.Toolkit.Combat.Components.WeaponPostureKind posture = default)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = posture, HeldItem = held, Point = new Vector3(x + 50f, y, G(x, y) + 1.4f) });
            return e;
        }
        long civ = TkbEntityTypes.Civilian_AdultMale;
        Person(civ, -6.0f, Fdp.Toolkit.Combat.Components.HeldItemKind.Phone);
        Person(civ, -4.0f, Fdp.Toolkit.Combat.Components.HeldItemKind.Binoculars);
        var thrower = Person(civ, -2.0f, Fdp.Toolkit.Combat.Components.HeldItemKind.Throwable);
        Fdp.Toolkit.Combat.PersonHands.EnsureOnPersons(tkb);   // as HrotEnvironment.CreateTkb does: every person has hands
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponAmmo>();
        int hands = Fdp.Toolkit.Combat.PersonHands.MountIndex(world, thrower);
        var ammo = new Fdp.Toolkit.Combat.Components.WeaponAmmo { Count = (byte)(hands + 1) };   // the stone in his hand, as a viewer node reads it
        switch (hands)
        {
            case 0: ammo.Load0 = TkbEntityTypes.Munition_Stone; ammo.LoadRounds0 = 3; break;
            case 1: ammo.Load1 = TkbEntityTypes.Munition_Stone; ammo.LoadRounds1 = 3; break;
            case 2: ammo.Load2 = TkbEntityTypes.Munition_Stone; ammo.LoadRounds2 = 3; break;
        }
        world.AddComponent(thrower, ammo);
        Assert.NotNull(EntityBodyLayer3D.ThrowableDetail(world, thrower, tkb, BlockFigure.Parts(StanceId.Standing, false)));
        Person(TkbEntityTypes.Security_Baton, 0.5f);
        Person(TkbEntityTypes.Security_Shield, 2.5f);
        Person(TkbEntityTypes.Security_Launcher, 4.5f, posture: Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready);
        // ⭐ CE-1179 (U18) — a surrendered soldier, his rifle laid at his feet, hands up; a placed charge beside the toy, its light on
        world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
        var surrendered = Person(TkbEntityTypes.Urban_InfantrySoldier, 8.5f, posture: Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase);
        Fdp.Toolkit.Combat.WeaponLaying.LayDown(world, surrendered, 0);
        world.AddComponent(surrendered, new Fdp.Toolkit.Creatures.Demeanour { Kind = Fdp.Toolkit.Combat.GestureKind.HandsUp });
        var placed = world.CreateEntity();
        world.AddComponent(placed, new SimTransform { Position = new Vector3(spot.X + 7.4f, spot.Y - 0.9f, G(spot.X + 7.4f, spot.Y - 0.9f)), Rotation = Quaternion.Identity });
        world.AddComponent(placed, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.WeaponSystem_ExplosiveCharge) });
        var lying = world.CreateEntity();   // the toy, lying on the ground in front of them
        world.AddComponent(lying, new SimTransform { Position = new Vector3(spot.X + 6.5f, spot.Y - 0.6f, G(spot.X + 6.5f, spot.Y - 0.6f)), Rotation = Quaternion.Identity });
        world.AddComponent(lying, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(99_616) });

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 4.0f, spot.Y, ground + 1.3f), 4.6f, -3f * MathF.PI / 4f, -0.10f);   // the civilians, from their front-right
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "people-overnight-1-phone-binoculars-stone.png"));
        Assert.True(LitShader.Shared.IsValid, "the shader compiled");
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 4.0f, spot.Y - 0.3f, ground + 1.0f), 5.4f, -3f * MathF.PI / 4f, -0.14f);   // police + the toy, from their front
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "people-overnight-2-police-toy.png"));
        Assert.True(bodies.DetailsDrawn > 0, "the vests, belts and the band are drawn");
        Assert.Equal(1, bodies.ChargeLightsDrawn);   // the placed charge's light, on at t = 0

        // ⭐ CE-1177 (U16) — four faces close up: calm, afraid, angry, in pain
        world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
        float fy = spot.Y + 6f;
        Entity Face(float dx)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, fy, G(x, fy)), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f) });   // facing the camera
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(civ) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            return e;
        }
        Face(-1.2f);                                                                                                  // calm
        Fdp.Toolkit.Creatures.Demeanours.SetMood(world, Face(-0.4f), Fdp.Toolkit.Civilians.CivilianMode.Panic, fear: 1f, anger: 0f);
        Fdp.Toolkit.Creatures.Demeanours.SetMood(world, Face(0.4f), Fdp.Toolkit.Civilians.CivilianMode.Riot, fear: 0f, anger: 1f);
        var hurt = Face(1.2f);
        world.AddComponent(hurt, new Fdp.Toolkit.Combat.Components.Health { Current = 40f, Max = 100f });
        world.AddComponent(hurt, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, WoundedSpeedFactor = 0.6f });
        float fg = G(spot.X, fy);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, fy, fg + 1.55f), 3.4f, -MathF.PI / 2f, -0.02f);   // eye level
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "people-overnight-3-faces-calm-afraid-angry-pain.png"));

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 8.0f, spot.Y - 0.5f, ground + 0.4f), 5.0f, -3f * MathF.PI / 4f, -0.42f);   // CE-1179
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "people-overnight-4-laid-down-and-a-placed-charge.png"));
    }

    /// <summary>
    /// ⭐ CE-1236 (docs/DESIGN_People_Display.md §5 U7a) — the (V) acceptance for the held weapons: a row of soldiers, each with his weapon
    /// up as the weapon brain would have it — the rifleman, his pistol, the PKM gunner, the sniper, the insurgent's RPG (aimed, then at ease
    /// on his rifle with the RPG on his back), the Javelin at ease, the MortarTeam firing (his mortar in front of him) and at ease (on his
    /// back). Side-on, then three-quarter. Screenshots <c>weapons-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1236_V_EveryWeapon_IsDrawnAsWhatItIs()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<EntityInfo>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        void Soldier(long type, float dx, Fdp.Toolkit.Combat.Components.WeaponPostureKind posture, byte mount = 0)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y;   // a file, each facing +x: broadside from the south
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });   // facing +x (east)
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(e, new EntityInfo { ForceId = ForceId.Friend });
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = posture, ActiveMount = mount,
                Point = new Vector3(x + 50f, y, G(x, y) + 1.4f) });
        }
        long soldier = TkbEntityTypes.Urban_InfantrySoldier, insurgent = TkbEntityTypes.Urban_Insurgent;
        Soldier(soldier, -12.0f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed);                                  // the rifle
        Soldier(soldier, -9.5f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, mount: 1);                        // his pistol
        Soldier(TkbEntityTypes.Infantry_MachineGunnerPkm, -7.0f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready);
        Soldier(TkbEntityTypes.Infantry_Sniper, -4.5f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed);
        Soldier(insurgent, -2.0f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed);                                // the RPG
        Soldier(insurgent, 1.0f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase, mount: 1);                   // on his rifle, the RPG on his back
        Soldier(TkbEntityTypes.Urban_JavelinTeam, 3.5f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase);
        Soldier(TkbEntityTypes.Urban_MortarTeam, 6.5f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready);   // firing
        Soldier(TkbEntityTypes.Urban_MortarTeam, 9.5f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase);  // carrying it
        // ⭐ CE-13393 — two civilians with a drawn pistol: down at his side, and aimed
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        void Covert(float dx, Fdp.Toolkit.Combat.Components.WeaponPostureKind posture)
        {
            var pistol = world.CreateEntity();
            world.AddComponent(pistol, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)TkbEntityTypes.WeaponSystem_PickUpPistol });
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = Quaternion.Identity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)TkbEntityTypes.Civilian_AdultMale });
            world.AddComponent(e, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            var stations = new Fdp.Toolkit.Behavior.Components.CarrierStations { StationMask = 1 << 1 };
            stations.Seats[1].Accepts = (byte)Fdp.Toolkit.Tkb.Domain.MountKinds.Carried;
            world.AddComponent(e, stations);
            var list = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 };
            list.Passengers[1] = pistol;
            world.AddComponent(e, list);
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = posture, HeldItem = Fdp.Toolkit.Combat.Components.HeldItemKind.Weapon, Point = new Vector3(x + 50f, y, G(x, y) + 1.4f) });
        }
        Covert(12.0f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase);
        Covert(13.5f, Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);

        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 6.6f, spot.Y, ground + 1.0f), 8.2f, -MathF.PI / 2f, -0.06f);   // from the south: rifle … RPG
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "weapons-1-rifle-pistol-mg-sniper-rpg.png"));
        Assert.True(LitShader.Shared.IsValid, "the shader compiled");
        Assert.Equal(1, bodies.MortarsDrawn);                 // the firing mortarman's mortar stands in front of him
        Assert.Equal(1, bodies.ShoulderedDrawn);              // the aimed RPG is on the shoulder (the Javelin is at ease)

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 5.2f, spot.Y, ground + 1.0f), 7.5f, -MathF.PI / 2f, -0.06f);   // RPG slung … mortars
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "weapons-2-slung-javelin-mortars.png"));
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 6.9f, spot.Y - 0.2f, ground + 0.8f), 4.2f, -3f * MathF.PI / 4f, -0.22f);   // the firing mortarman, from his front
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "weapons-3-mortar-close.png"));
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 12.8f, spot.Y, ground + 1.1f), 4.2f, -3f * MathF.PI / 4f, -0.12f);   // the civilians' pistols
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "weapons-4-civilian-pistol.png"));
    }

    /// <summary>
    /// ⭐ CE-1115 (docs/DESIGN_Visual_Effects.md §9) — the (V) acceptance for decoys: a UH-60 flying east 40 m up has released a salvo of
    /// four flares (0.3 s apart, the oldest 1.2 s ago) and one chaff bundle — each a fire notification as backend's dispenser raises it,
    /// drawn by the spawn system and the effect layer. Screenshot <c>decoy-1-flares.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1115_V_FlaresAndChaff()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        Hrot.Map.Common.PresentationComponentRegistry.RegisterEffects(world);
        world.RegisterEvent<Fdp.Toolkit.Combat.Events.WeaponFireNotification>();
        var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();   // the host's full TKB: the expendables (6034 / 6035) and their effects
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        double now = 50.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float ground = query.GroundHeightAt(spot.X, spot.Y);

        var velocity = new Vector3(45f, 0f, 0f);   // east, 45 m/s
        var heliAt = new Vector3(spot.X, spot.Y, ground + 40f);
        var heli = world.CreateEntity();
        world.AddComponent(heli, new SimTransform { Position = heliAt, Rotation = Quaternion.Identity });
        world.AddComponent(heli, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Heli_UH60) });
        void Release(long ammo, double ago)   // where the aircraft was then: it flew on at its velocity since
            => world.Bus.Publish(new Fdp.Toolkit.Combat.Events.WeaponFireNotification
            {
                Shooter = heli, WeaponIndex = 1, AmmoGuid = ammo, Quantity = 1, FiredAt = (SimInstant)(now - ago),
                Origin = heliAt - velocity * (float)ago + new Vector3(0f, 0f, -1f), Velocity = velocity,
            });
        for (int i = 0; i < 4; i++) Release(TkbEntityTypes.Munition_Flare, 1.2 - i * 0.3);
        Release(TkbEntityTypes.Munition_Chaff, 1.5);
        world.Bus.SwapBuffers();
        new Hrot.UI.Common.Effects.EffectSpawnSystem().Execute(world, 0.016f);
        ((Fdp.Core.EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetCommandBuffer()).Playback(world);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var effects = new Hrot.UI.Common.Effects.EffectLayer(() => world, () => tkb, bodies) { GroundHeight = query.GroundHeightAt };
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        canvas.AddLayer(effects);
        sw.Set(true, animate: false);

        sw.Camera3D.Pose = new CameraPose(heliAt + new Vector3(-22f, 0f, -6f), 38f, MathF.PI * 1.5f, -0.05f);   // from the south, level, close
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "decoy-1-flares.png"));
        var drawn = effects.Resolve();
        Assert.Equal(4, drawn.Count(r => r.Look.Kind == EffectKind.Flare));   // four flares and the chaff cloud, no muzzle flash
        Assert.Equal(1, drawn.Count(r => r.Look.Kind == EffectKind.Chaff));
        Assert.Equal(5, drawn.Count);
    }

    /// <summary>
    /// ⭐ CE-1178 + CE-1175 (docs/DESIGN_People_Display.md §5 U17, U14) — four protesters (hands up, fist raised, a sign, waving) and a
    /// police officer giving the WARNING, in 3-D, with the production card gizmos (frame, name, and the effect / gesture line as the card's
    /// row 50): every line sits in a card ABOVE the man's head, none at his feet; the arms are caught mid-motion. Screenshot
    /// <c>people-1-lines-above.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1178_V_TheLinesSitAboveTheHeads()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<EntityInfo>();
        world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
        world.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();
        var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 100.3 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float ground = query.GroundHeightAt(spot.X, spot.Y);
        int net = 7100;
        var men = new System.Collections.Generic.List<Entity>();

        Entity Man(long type, float dx, Fdp.Toolkit.Combat.GestureKind gesture, string name)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(spot.X + dx, spot.Y, query.GroundHeightAt(spot.X + dx, spot.Y)),
                                                     Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f) });   // facing the camera
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new NetworkIdentity(++net));
            world.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = ForceId.Neutral });
            Assert.True(Fdp.Toolkit.Combat.Gestures.Set(world, e, gesture));
            men.Add(e);
            return e;
        }
        long civ = TkbEntityTypes.Civilian_AdultMale;
        Man(civ, -4f, Fdp.Toolkit.Combat.GestureKind.HandsUp, "Civilian");
        Man(civ, -2f, Fdp.Toolkit.Combat.GestureKind.FistRaised, "Civilian");
        Man(civ, 0f, Fdp.Toolkit.Combat.GestureKind.HoldSign, "Civilian");
        Man(civ, 2f, Fdp.Toolkit.Combat.GestureKind.Waving, "Civilian");
        Man(TkbEntityTypes.Security_Baton, 4.5f, Fdp.Toolkit.Combat.GestureKind.Warning, "Police");

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus()) { CurrentCamera = () => canvas.Camera };
        gizmos.Renderer3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        gizmos.LabelLift = bodies.TopAbove;   // as MapInteractionPack wires it
        canvas.AddLayer(gizmos);
        var frameGizmo = new Hrot.Common.Diagnostics.Gizmos.EntityCardFrameGizmo();
        var nameGizmo = new Hrot.Common.Diagnostics.Gizmos.EntityNameGizmo();
        var lineGizmo = new Hrot.Common.Diagnostics.Gizmos.GestureGizmo();
        foreach (var e in men)
        {
            var at = world.GetComponentRO<SimTransform>(e).Position;
            buffer.DrawSpatialAnchor(world.GetComponentRO<NetworkIdentity>(e).Value, at.X, at.Y, at.Z, 0f, 0f, 0f);
            frameGizmo.Draw(world, e, buffer);
            nameGizmo.Draw(world, e, buffer);
            lineGizmo.Draw(world, e, buffer);
        }

        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, ground + 1.4f), 11f, MathF.PI * 1.5f, -0.12f);   // from the south, eye height
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "people-1-lines-above.png"));
        Assert.Equal(men.Count, gizmos.Cards.CardsDrawn);
        Assert.Equal(0, gizmos.LabelsDrawn3D);   // no loose line left on the ground
        Assert.All(men, e => Assert.NotNull(bodies.TopAbove(world.GetComponentRO<NetworkIdentity>(e).Value)));
        float? TopOf(int k) => bodies.TopAbove(world.GetComponentRO<NetworkIdentity>(men[k]).Value);
        Assert.True(TopOf(2) > TopOf(1) + 0.3f, "the sign carrier's card does not clear his sign");
    }

    /// <summary>
    /// ⭐ CE-1169 / CE-1179 — a pick-up rifle, a pick-up pistol and an explosive charge lying on the ground, beside a soldier for scale and
    /// the M2 on its tripod each of them used to be drawn as. Screenshot <c>people-3-items-on-the-ground.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1169_V_ItemsOnTheGround_AreWhatTheyAre()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 100.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float ground = query.GroundHeightAt(spot.X, spot.Y);
        var facing = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.6f);
        Entity Put(long type, float dx)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(spot.X + dx, spot.Y, query.GroundHeightAt(spot.X + dx, spot.Y)), Rotation = facing });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            return e;
        }
        Put(TkbEntityTypes.WeaponSystem_PickUpRifle, -1.2f);
        Put(TkbEntityTypes.WeaponSystem_PickUpPistol, -0.2f);
        Put(TkbEntityTypes.WeaponSystem_ExplosiveCharge, 0.6f);
        Put(TkbEntityTypes.Infantry_Rifleman, 1.6f);
        Put(TkbEntityTypes.WeaponSystem_M2Hmg, 3.2f);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 1f, spot.Y, ground + 0.3f), 5f, MathF.PI * 1.5f, -0.45f);   // from the south, looking down
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "people-3-items-on-the-ground.png"));
        Assert.Equal(5, bodies.BodiesDrawn);
    }

    /// <summary>
    /// ⭐ CE-1193 (backend's <c>Lean</c>, CE-3257 §13 LN-2) — three soldiers facing the camera: leaning LEFT, upright, leaning RIGHT, and a
    /// fourth leaning left while crouched. The drawn eye of each leaning man sits <see cref="Fdp.Toolkit.Combat.Leans.Shift"/> beside the
    /// upright man's (his own left), at the same height, with his feet where they were. Screenshot <c>people-2-lean.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1193_V_TheLeanIsDrawnAsTheSimLeans()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Lean>();
        world.RegisterComponent<StanceIntent>();
        var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 100.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float ground = query.GroundHeightAt(spot.X, spot.Y);
        var facing = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f);   // facing the camera (south): his left is the picture's right

        Entity Man(float dx, Fdp.Toolkit.Combat.LeanSide side, StanceId stance = StanceId.Standing)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(spot.X + dx, spot.Y, query.GroundHeightAt(spot.X + dx, spot.Y)), Rotation = facing });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            world.AddComponent(e, new StanceIntent { TargetStance = stance });
            Assert.True(Fdp.Toolkit.Combat.Leans.Set(world, e, side));
            return e;
        }
        var left = Man(-3f, Fdp.Toolkit.Combat.LeanSide.LeanLeft);
        var none = Man(-1f, Fdp.Toolkit.Combat.LeanSide.LeanNone);
        var right = Man(1f, Fdp.Toolkit.Combat.LeanSide.LeanRight);
        var crouched = Man(3f, Fdp.Toolkit.Combat.LeanSide.LeanLeft, StanceId.Crouched);
        var plain = Man(5f, Fdp.Toolkit.Combat.LeanSide.LeanNone, StanceId.Crouched);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 1f, spot.Y, ground + 1.2f), 9f, MathF.PI * 1.5f, -0.08f);   // from the south, eye height
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "people-2-lean.png"));

        Vector3 Eye(Entity e) { Assert.True(bodies.TryGetEyeLocal(e, out var v), "not drawn as a figure"); return v; }
        float shift = Fdp.Toolkit.Combat.Leans.Shift;
        var upright = Eye(none);
        // body frame: +Y is his left — each eye sits 0.4 m · (its height / the stance's eye) beside the upright one, no higher, no lower
        float k = upright.Z / Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightStanding;
        Assert.Equal(upright.Y + shift * k, Eye(left).Y, 3);
        Assert.Equal(upright.Y - shift * k, Eye(right).Y, 3);
        Assert.Equal(upright.Z, Eye(left).Z, 3);
        Assert.Equal(upright.X, Eye(left).X, 3);
        var low = Eye(plain);
        Assert.Equal(low.Y + shift * low.Z / Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightCrouched, Eye(crouched).Y, 3);
    }

    /// <summary>
    /// ⭐ CE-1165 (civilian U-4, docs/DESIGN_Civilians_And_Crowd_Control.md §8.8) — the (V) acceptance for the clouds: a tear-gas cloud
    /// (6 m, 3 m high) over three civilians and a smoke cloud (8 m, 4 m high) beside them, from backend's replicated
    /// <c>AreaEffectCloud</c>; 3-D from the south, then the 2-D map with the production symbol gizmo (the civilians get symbols, the clouds
    /// none). Screenshots <c>cloud-1-3d.png</c>, <c>cloud-2-map2d.png</c>.
    /// </summary>
    /// <summary>
    /// ⭐ CE-4865 (unreal-ig note §5, <c>va-pop-smoke</c>: "the smoke cloud is not drawn on the 3-D map") — a smoke obscurant exactly as the tank's dischargers leave it (measured live: <c>AreaEffectCloud</c> Smoke, radius 10 m, height 6 m,
    /// transmittance 0.1, 60 s, <c>TkbType</c> 7202) is drawn by the ONE cloud drawing: the cloud counter goes 0 → 1 and the frame DIFFERS from the same frame without it over a large area (not a few pixels). Measured at HEAD this passes — the drawing
    /// reads the component the burst makes (<c>EffectLayer.ResolveCloudsInto</c>) — and a live editor review of the scenario shows 12 clouds in a still (never committed). 🔴 Mutation: <c>EffectLayer.Draw3D</c> not drawing the puffs ⇒ the pixel row goes red.
    /// </summary>
    [SkippableFact]
    public void CE4865_ASmokeObscurantInTheWorld_IsDrawnOnTheGround_ThePixelsDifferFromTheBareGround()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>(); world.RegisterComponent<TkbIdentity>(); world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Combat.AreaEffectCloud>();
        Hrot.Map.Common.PresentationComponentRegistry.RegisterEffects(world);
        var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 40.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float ground = query.GroundHeightAt(spot.X, spot.Y);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null); var two = new MapCamera(); canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var effects = new Hrot.UI.Common.Effects.EffectLayer(() => world, () => tkb, bodies) { GroundHeight = query.GroundHeightAt };
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world))); canvas.AddLayer(bodies); canvas.AddLayer(effects);
        sw.Set(true, animate: false);
        var at = new Vector3(spot.X, spot.Y, ground);
        sw.Camera3D.Pose = new CameraPose(at + new Vector3(14f, 0f, 2f), 44f, MathF.PI * 1.5f, -0.28f);
        static int Diff(AirCombatLooksRail.Pixels a, AirCombatLooksRail.Pixels b)
        {
            int n = 0;
            for (int i = 0; i < a.Colours.Length; i++)
                if (Math.Abs(a.Colours[i].R - b.Colours[i].R) + Math.Abs(a.Colours[i].G - b.Colours[i].G) + Math.Abs(a.Colours[i].B - b.Colours[i].B) > 24) n++;
            return n;
        }
        frame.Step(canvas.Draw);
        var bare = AirCombatLooksRail.ScreenOf(frame, () => frame.Step(canvas.Draw));
        var bare2 = AirCombatLooksRail.ScreenOf(frame, () => frame.Step(canvas.Draw));   // the frame's own noise: the same scene twice
        // ⭐ CE-6680 — the terrain's meshes are built off the frame (R-1046): wait until two frames agree before the scene counts as bare
        for (int k = 0; k < 300 && Diff(bare, bare2) > 300; k++)
        {
            System.Threading.Thread.Sleep(20);
            bare = bare2; bare2 = AirCombatLooksRail.ScreenOf(frame, () => frame.Step(canvas.Draw));
        }
        Assert.Equal(0, effects.CloudsDrawn);

        var smoke = world.CreateEntity();
        world.AddComponent(smoke, new SimTransform { Position = at, Rotation = Quaternion.Identity });
        world.AddComponent(smoke, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Hrot.Core.Tkb.AreaEffectCloudTkb.Type });
        world.AddComponent(smoke, new NetworkIdentity(9001));
        world.AddComponent(smoke, new Fdp.Toolkit.Combat.AreaEffectCloud { Kind = Fdp.Toolkit.Combat.CloudKind.Smoke, Radius = 10f, Height = 6f, SightTransmittance = 0.1f, BornAtSimSeconds = (SimInstant)22.9, Seconds = 60f });
        frame.Step(canvas.Draw);
        var withSmoke = AirCombatLooksRail.ScreenOf(frame, () => frame.Step(canvas.Draw));
        Assert.Equal(1, effects.CloudsDrawn);
        int noise = Diff(bare, bare2), differing = Diff(bare, withSmoke);
        Assert.True(differing > 4000 && differing > 10 * (noise + 1), $"the cloud changes {differing} px of the frame; the bare scene alone changes {noise}");
        frame.Screenshot(Path.Combine(shots, "smoke-1-3d.png"));
    }

    [SkippableFact]
    public void CE1165_V_GasAndSmokeClouds()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<NetworkIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Combat.AreaEffectCloud>();
        Hrot.Map.Common.PresentationComponentRegistry.RegisterEffects(world);
        var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 100.0 });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float ground = query.GroundHeightAt(spot.X, spot.Y);
        int net = 7000;

        Entity Place(long type, Vector3 at)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            world.AddComponent(e, new NetworkIdentity(++net));
            return e;
        }
        var gasAt = new Vector3(spot.X, spot.Y, ground);
        var gas = Place(Hrot.Core.Tkb.AreaEffectCloudTkb.Type, gasAt);
        world.AddComponent(gas, new Fdp.Toolkit.Combat.AreaEffectCloud
        {
            Kind = Fdp.Toolkit.Combat.CloudKind.TearGas, Radius = 6f, Height = 3f, SightTransmittance = 0.4f, BornAtSimSeconds = (SimInstant)90.0, Seconds = 60f,
        });
        var smokeAt = new Vector3(spot.X + 16f, spot.Y + 2f, query.GroundHeightAt(spot.X + 16f, spot.Y + 2f));
        var smoke = Place(Hrot.Core.Tkb.AreaEffectCloudTkb.Type, smokeAt);
        world.AddComponent(smoke, new Fdp.Toolkit.Combat.AreaEffectCloud
        {
            Kind = Fdp.Toolkit.Combat.CloudKind.Smoke, Radius = 8f, Height = 4f, SightTransmittance = 0.1f, BornAtSimSeconds = (SimInstant)95.0, Seconds = 75f,
        });
        foreach (var off in new[] { new Vector2(-1.5f, 0.5f), new Vector2(1f, -1f), new Vector2(7.5f, 1f) })
            Place(TkbEntityTypes.Civilian_AdultMale,
                  new Vector3(spot.X + off.X, spot.Y + off.Y, query.GroundHeightAt(spot.X + off.X, spot.Y + off.Y)));

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var effects = new Hrot.UI.Common.Effects.EffectLayer(() => world, () => tkb, bodies) { GroundHeight = query.GroundHeightAt };
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        canvas.AddLayer(effects);
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(gasAt + new Vector3(8f, 0f, 2f), 34f, MathF.PI * 1.5f, -0.28f);   // from the south, a little above
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "cloud-1-3d.png"));
        Assert.Equal(2, effects.CloudsDrawn);
        Assert.False(bodies.TryGetBox(world, gas, tkb, out _, out _, out _));   // no unknown box where the cloud stands

        var canvas2 = new MapCanvas(input: null);
        var cam2 = new MapCamera();
        const float zoom = 18f;
        var target = new Vector2(spot.X + 8f - 1280f / 2f / zoom, spot.Y + 800f / 2f / zoom);
        cam2.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        canvas2.Camera = cam2;
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus(), camera: cam2);
        canvas2.AddLayer(effects);
        canvas2.AddLayer(gizmos);
        var symbol = new Hrot.ScenarioEditor.Gizmos.EntityPresentationGizmo();
        int symbols = 0;
        foreach (var e in world.Query().With<NetworkIdentity>().With<SimTransform>().Build())
        {
            int before = buffer.GetFrame().Length;
            symbol.Draw(world, e, buffer);
            if (buffer.GetFrame().Length > before) symbols++;
        }
        gizmos.Update(0.016f);
        frame.Step(canvas2.Draw);
        frame.Step(canvas2.Draw);
        frame.Screenshot(Path.Combine(shots, "cloud-2-map2d.png"));
        Assert.Equal(3, symbols);   // the three civilians; neither cloud
        Assert.Equal(2, effects.CloudsDrawn);
    }

    /// <summary>
    /// ⭐ CE-1112 (docs/DESIGN_Map_3D_Mode.md §6v) — the (V) acceptance for backend's air defence, from the CATALOGUE types: a ZU-23-2 (615)
    /// stowed on its wheels beside one deployed on its jacks with its gunner SEATED on it, a Stinger (613) lying on the ground; a Stinger
    /// gunner (202) with his launcher on his back and an Igla gunner (203) aiming his on his shoulder; the ZU-23 technical (110) with the gun
    /// on its bed floor and its gunner on the gun's seat. All facing north. Screenshots <c>ad-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1112_V_TheAirDefence()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
        var tkb = Map3DTests.BuiltIn();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        double now = 20.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        var north = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);
        Entity Put(long type, float dx, float dy)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y)), Rotation = north });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            return e;
        }
        Entity Weapon(long type, float dx, float dy, Fdp.Toolkit.Combat.WeaponDeploy deploy = Fdp.Toolkit.Combat.WeaponDeploy.Deployed)
        {
            var w = Put(type, dx, dy);
            world.AddComponent(w, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1, DeploySeconds = 3f, PackSeconds = 3f }); world.AddComponent(w, new Fdp.Toolkit.Combat.Mountable { Portable = 1 });
            world.AddComponent(w, new Fdp.Toolkit.Combat.WeaponSystemState { Deploy = deploy });
            return w;
        }
        Entity Soldier(long type, float dx, float dy)
        {
            var s = Put(type, dx, dy);
            world.AddComponent(s, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(s, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            return s;
        }
        Entity Carrying(Entity bearer, long launcherType)
        {
            var launcher = Weapon(launcherType, 0f, 0f, Fdp.Toolkit.Combat.WeaponDeploy.Stowed);
            world.SetComponent(launcher, world.GetComponent<SimTransform>(bearer));
            world.AddComponent(bearer, new Fdp.Toolkit.Behavior.Components.PersonCarrier { CarrySpeedFactor = 0.85f, DragSpeedFactor = 0.3f });
            var list = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 2 };
            list.Passengers[1] = launcher;
            world.AddComponent(bearer, list);
            world.AddComponent(launcher, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = bearer, Exposed = 1, Seat = 1 });
            return launcher;
        }

        // the guns, west to east: a ZU-23 stowed, one deployed and manned, a Stinger on the ground
        Weapon(TkbEntityTypes.WeaponSystem_Zu23, -6f, 0f, Fdp.Toolkit.Combat.WeaponDeploy.Stowed);
        var zu = Weapon(TkbEntityTypes.WeaponSystem_Zu23, 0f, 0f);
        var zuGunner = Soldier(TkbEntityTypes.Infantry_Rifleman, 0f, 0f);
        world.AddComponent(zuGunner, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = zu, Exposed = 1, Seat = 0 });
        Weapon(TkbEntityTypes.WeaponSystem_Stinger, 4f, 1f);

        // the MANPADS gunners: one carrying his Stinger, one aiming his Igla (it just fired)
        var bearer = Soldier(TkbEntityTypes.Infantry_StingerGunner, -3f, -6f);
        Carrying(bearer, TkbEntityTypes.WeaponSystem_Stinger);
        var aimer = Soldier(TkbEntityTypes.Infantry_IglaGunner, -0.5f, -6f);
        var igla = Carrying(aimer, TkbEntityTypes.WeaponSystem_Igla);
        world.SetComponent(aimer, new Fdp.Toolkit.Combat.Components.WeaponPosture
        {
            Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, Point = new Vector3(spot.X + 40f, spot.Y + 300f, G(spot.X, spot.Y) + 300f),
        });
        Hrot.UI.Common.Effects.RecentShots.In(world).Record(igla, 0, now - 0.5);

        // the ZU-23 technical: its gun at its station seat, its gunner in his seat, as the sim spawns them (seat StartWith)
        var tech = Put(TkbEntityTypes.Technical_Zu23, 6f, -9f);
        var techTf = world.GetComponent<SimTransform>(tech);
        var seats = tkb.GetByType(TkbEntityTypes.Technical_Zu23)!.GetDescriptor<CarrierDefDto>()!.Seats;
        for (int i = 0; i < seats.Count; i++)
        {
            if (seats[i].StartWith == 0) continue;
            if (seats[i].Role == Fdp.Toolkit.Behavior.Components.SeatRole.Station)
            {
                var gun = Weapon(seats[i].StartWith, 0f, 0f);
                world.SetComponent(gun, new SimTransform { Position = techTf.Position + Vector3.Transform(new Vector3(seats[i].X, seats[i].Y, seats[i].Z), techTf.Rotation), Rotation = techTf.Rotation });
                world.AddComponent(gun, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = tech, Exposed = 1, Seat = (byte)i });
            }
            else
            {
                var man = Soldier(seats[i].StartWith, 0f, 0f);
                world.SetComponent(man, techTf);
                world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = tech, Exposed = 1, Seat = (byte)i });
            }
        }

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        sw.Set(true, animate: false);
        void Draw(int n = 2) { for (int i = 0; i < n; i++) { now += 1.0 / 30.0; world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now }); frame.Step(canvas.Draw); } }

        float ground = G(spot.X, spot.Y);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 1f, spot.Y + 1f, ground + 0.8f), 12f, MathF.PI * 0.62f, -0.22f);   // the guns, from the south-east
        Draw();
        frame.Screenshot(Path.Combine(shots, "ad-1-zu23-stinger.png"));
        Assert.Equal(1, bodies.GunnersDrawn);   // the man seated on the deployed ZU-23

        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 1.7f, spot.Y - 6f, ground + 1.3f), 5f, MathF.PI * 1.20f, -0.10f);   // the MANPADS gunners, from the south-west
        Draw();
        frame.Screenshot(Path.Combine(shots, "ad-2-manpads-gunners.png"));
        Assert.Equal(1, bodies.CarriedDrawn);
        Assert.Equal(1, bodies.ShoulderedDrawn);

        sw.Camera3D.Pose = new CameraPose(techTf.Position + new Vector3(0f, 0f, 1.4f), 10f, MathF.PI * 1.25f, -0.25f);   // the technical
        Draw();
        frame.Screenshot(Path.Combine(shots, "ad-3-technical.png"));
    }

    /// <summary>A point of plain ground (not inside a building footprint) closest to the town's middle.</summary>
    /// <summary>
    /// ⭐⭐ CE-1085 … CE-1093 (docs/DESIGN_Map_3D_Mode.md §6n) — the (V) acceptance, a real frame: a row of weapon systems — a tripod HMG
    /// STOWED beside one DEPLOYED with its gunner kneeling at the grips, a Kornet with its gunner, a mortar laid at 60° with its gunner, a
    /// towed howitzer with its trails spread and a man at the breech, a sentry gun, a self-propelled howitzer; a soldier carrying a Javelin
    /// on his back, one holding a launcher on his shoulder just after firing, an FPV drone hovering; a technical with its M2 in the bed and a
    /// kneeling gunner; a missile's top-attack trail; an A-10 with two of its four bombs left. Screenshots <c>ws-*.png</c>.
    /// </summary>
    [SkippableFact]
    public void CE1085_V_WeaponSystems_Gunners_Launchers_TheDrone_AndTheAttackPlane()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<SimVelocity>();
        world.RegisterComponent<TkbIdentity>();
        world.RegisterComponent<StanceIntent>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponAmmo>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
        world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
        var tkb = Map3DTests.BuiltIn();
        Fdp.Core.DISEntityType Dis(byte category, byte sub = 0) => new() { Kind = 1, Domain = 1, Country = 225, Category = category, Subcategory = sub };
        void Type(int id, string name, Fdp.Core.DISEntityType dis) => tkb.Register(new Fdp.Interfaces.TkbTemplate(name, id) { DisType = dis });
        Type(990001, "M2 HMG (test)", Dis(42, 1)); Type(990002, "M134 minigun (test)", Dis(42, 2)); Type(990003, "Kornet (test)", Dis(43, 1));
        Type(990004, "Javelin (test)", Dis(43, 2)); Type(990005, "Sentry gun (test)", Dis(42, 4)); Type(990006, "81 mm mortar (test)", Dis(10));
        Type(990007, "M119 105 mm (test)", Dis(5)); Type(990008, "M109 155 mm (test)", Dis(4));
        var pickup = new Fdp.Interfaces.TkbTemplate("Technical (test)", 990009) { DisType = Dis(6) };
        pickup.AddDescriptor(new CarrierDefDto
        {
            Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open,
            Seats =
            {
                new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver, Exposed = false },
                new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, X = -1.95f, Y = 0f, Z = 1.35f, Pose = SeatPose.Kneel },
                new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, X = -1.0f, Y = 0f, Z = 1.35f },
            },
        });
        tkb.Register(pickup);
        const long TestMissile = 6999;
        var missileType = new Fdp.Interfaces.TkbTemplate("Test ATGM", TestMissile);
        missileType.AddDescriptor(new MunitionVisualDto { Shape = MunitionShape.Missile, Length = 1.2f, Diameter = 0.14f, ColorHex = "#6B6E4A", SmokeTrail = true });
        tkb.Register(missileType);
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        double now = 20.0;
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float G(float x, float y) => query.GroundHeightAt(x, y);
        Entity Put(long type, float dx, float dy, float yaw = 0f, float up = 0f)
        {
            var e = world.CreateEntity();
            float x = spot.X + dx, y = spot.Y + dy;
            world.AddComponent(e, new SimTransform { Position = new Vector3(x, y, G(x, y) + up), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            return e;
        }
        Entity Weapon(long type, float dx, float dy, Fdp.Toolkit.Combat.WeaponDeploy deploy = Fdp.Toolkit.Combat.WeaponDeploy.Deployed)
        {
            var w = Put(type, dx, dy);
            world.AddComponent(w, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1, DeploySeconds = 3f, PackSeconds = 3f }); world.AddComponent(w, new Fdp.Toolkit.Combat.Mountable { Portable = 1 });
            world.AddComponent(w, new Fdp.Toolkit.Combat.WeaponSystemState { Deploy = deploy });
            return w;
        }
        Entity Soldier(float dx, float dy, long type = TkbEntityTypes.Infantry_Rifleman)
        {
            var s = Put(type, dx, dy);
            world.AddComponent(s, new StanceIntent { TargetStance = StanceId.Standing });
            world.AddComponent(s, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            return s;
        }
        void Mans(Entity weapon)
        {
            var man = Soldier(0f, 0f);
            world.SetComponent(man, world.GetComponent<SimTransform>(weapon));   // the sim keeps a gunner at his weapon's origin
            world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = weapon, Exposed = 1, Seat = 0 });
        }
        // the row, west to east (x), all facing north (+y)
        float north = MathF.PI / 2f;
        Weapon(990001, -14f, 0f, Fdp.Toolkit.Combat.WeaponDeploy.Stowed);
        var hmg = Weapon(990001, -11f, 0f); Mans(hmg);
        var kornet = Weapon(990003, -7.5f, 0f); Mans(kornet);
        var mortar = Weapon(990006, -4f, 0f); Mans(mortar);
        var howitzer = Weapon(990007, 2f, 0f); Mans(howitzer);
        Weapon(990005, 7f, 0f);
        Weapon(990002, 9.5f, 0f);
        var spGun = Put(990008, 17f, 2f);
        foreach (var w in new[] { hmg, kornet, mortar, howitzer })
            world.SetComponent(w, world.GetComponent<SimTransform>(w) with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, north) });
        foreach (var w in new[] { hmg, kornet, mortar, howitzer })
            foreach (var g in world.Query().With<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>().Build())
                if (world.GetComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(g).VehicleEntity == w)
                    world.SetComponent(g, world.GetComponent<SimTransform>(w));

        // a soldier carrying a Javelin (on his back) and one who has just fired a launcher (on his shoulder), and an FPV drone above them
        var bearer = Soldier(-6f, -7f);
        var javelin = Weapon(990004, -6f, -7f, Fdp.Toolkit.Combat.WeaponDeploy.Stowed);
        world.AddComponent(bearer, new Fdp.Toolkit.Behavior.Components.PersonCarrier { CarrySpeedFactor = 0.5f, DragSpeedFactor = 0.3f });
        var list = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 2 };
        list.Passengers[1] = javelin;
        world.AddComponent(bearer, list);
        world.AddComponent(javelin, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = bearer, Exposed = 1, Seat = 1 });
        var shooter = Soldier(-3f, -7f, TkbEntityTypes.Urban_JavelinTeam);
        world.SetComponent(shooter, new Fdp.Toolkit.Combat.Components.WeaponPosture
        {
            Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, Point = new Vector3(spot.X - 3f, spot.Y + 60f, G(spot.X, spot.Y) + 1.5f),
        });
        var suite = tkb.GetByType(TkbEntityTypes.Urban_JavelinTeam)!.GetDescriptor<WeaponSuiteDto>()!;
        int launcher = suite.Mounts.FindIndex(m => m.Category == WeaponCategory.Atgm);
        Hrot.UI.Common.Effects.RecentShots.In(world).Record(shooter, launcher, now - 0.5);
        Put(TkbEntityTypes.Drone_Fpv, -4.5f, -5f, up: 2.5f);

        // a technical, its M2 in the bed's station and a gunner kneeling behind it
        var tech = Put(990009, 4f, -9f);
        var techTf = world.GetComponent<SimTransform>(tech);
        var m2 = Weapon(990001, 0f, 0f);
        world.SetComponent(m2, new SimTransform { Position = techTf.Position + new Vector3(-1.0f, 0f, 1.35f), Rotation = techTf.Rotation });
        world.AddComponent(m2, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = tech, Exposed = 1, Seat = 2 });
        var techGunner = Soldier(0f, 0f);
        world.SetComponent(techGunner, techTf);
        world.AddComponent(techGunner, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = tech, Exposed = 1, Seat = 1 });

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => G(x, y);
        var rounds = new Hrot.UI.Common.Effects.ProjectileLayer(() => world, () => tkb, () => sw.Camera3D) { GroundHeight = G };
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        canvas.AddLayer(rounds);
        sw.Set(true, animate: false);
        void Draw(int n = 2) { for (int i = 0; i < n; i++) { now += 1.0 / 30.0; world.SetSingletonUnmanaged(new GlobalTime { TotalTime = now }); frame.Step(canvas.Draw); } }

        // the row of weapons, from the south-east, a little above
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 1f, spot.Y + 0.5f, G(spot.X, spot.Y) + 0.8f), 15f, MathF.PI * 0.58f, -0.22f);
        Draw();
        frame.Screenshot(Path.Combine(shots, "ws-1-weapons.png"));
        Assert.Equal(4, bodies.GunnersDrawn);   // the four men at ground weapons (the technical's gunner is drawn from his SEAT, a Kneel seat pose)

        // the closer half: the stowed and deployed HMG, the Kornet and the mortar, their gunners
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 9f, spot.Y + 0.3f, G(spot.X, spot.Y) + 0.6f), 7f, MathF.PI * 0.62f, -0.18f);
        Draw();
        frame.Screenshot(Path.Combine(shots, "ws-2-hmg-kornet-mortar.png"));

        // the Javelin on a back, the launcher on a shoulder, the drone
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 4.5f, spot.Y - 6.5f, G(spot.X, spot.Y) + 1.4f), 6f, MathF.PI * 1.15f, -0.10f);
        Draw();
        frame.Screenshot(Path.Combine(shots, "ws-3-carried-shouldered-drone.png"));
        Assert.Equal(1, bodies.CarriedDrawn);
        Assert.Equal(1, bodies.ShoulderedDrawn);

        // the technical
        sw.Camera3D.Pose = new CameraPose(techTf.Position + new Vector3(0f, 0f, 1.2f), 8f, MathF.PI * 1.25f, -0.25f);
        Draw();
        frame.Screenshot(Path.Combine(shots, "ws-4-technical.png"));

        // the laid guns side-on, from the west and above: the mortar at 60°, the howitzer at 25°
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X - 1f, spot.Y + 1f, G(spot.X, spot.Y) + 1f), 11f, 0f, -0.30f);
        Draw();
        frame.Screenshot(Path.Combine(shots, "ws-4b-laid-guns.png"));

        // a missile's top attack: up from the launcher, over and down onto the SP howitzer — the trail bends with it
        var sp = world.GetComponent<SimTransform>(spGun).Position;
        var start = new Vector3(spot.X - 120f, spot.Y - 7f, G(spot.X, spot.Y) + 1.5f);   // fired from 140 m west
        var missile = world.CreateEntity();
        world.AddComponent(missile, new SimTransform { Position = start, Rotation = Quaternion.Identity });
        world.AddComponent(missile, new SimVelocity());
        world.AddComponent(missile, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Ammo = TestMissile, Muzzle = start, PreviousPosition = start });
        Vector3 Arc(float t) => Vector3.Lerp(start, sp, t) + new Vector3(0f, 0f, 45f * MathF.Sin(MathF.PI * MathF.Min(1f, t * 1.15f)));
        sw.Camera3D.Pose = new CameraPose((start + sp) / 2f + new Vector3(0f, 0f, 18f), 120f, MathF.PI * 0.5f, -0.05f);   // from the south
        for (int i = 1; i <= 70; i++)
        {
            float t = i / 80f;
            var at = Arc(t);
            world.SetComponent(missile, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            world.SetComponent(missile, new SimVelocity { Linear = (Arc(t + 0.01f) - at) * 100f });
            Draw(1);
        }
        frame.Screenshot(Path.Combine(shots, "ws-5-top-attack-trail.png"));

        // ⭐ CE-2172 / CE-1096 (air hand-off U1 / U2) — a helicopter's route drawn by the REAL route gizmo through the production gizmo
        //   layer: on the ground (z 0, draped), then 30 m, 60 m and 30 m above it at its waypoints (HeightAgl), Z-up
        world.RegisterManagedComponent<Hrot.Map.Common.Components.RoutePlan>();
        var route = world.CreateEntity();
        world.AddComponent(route, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.TacGraphic_Route) });
        var plan = new Hrot.Map.Common.Components.RoutePlan();
        plan = plan.WithWaypoints(wps =>
        {
            wps.Add(new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(spot.X - 25f, spot.Y + 20f, 0f) });
            wps.Add(new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(spot.X - 5f, spot.Y + 35f, 0f), HeightAgl = 30f });
            wps.Add(new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(spot.X + 20f, spot.Y + 30f, 0f), HeightAgl = 60f });
            wps.Add(new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(spot.X + 40f, spot.Y + 10f, 0f), HeightAgl = 30f,
                                                                   Kind = Fdp.Toolkit.Navigation.RouteWaypointKind.Ground });
        });
        world.SetManagedComponent(route, plan);
        var routeBuffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var routeLayer = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, routeBuffer, new Fdp.Core.FdpEventBus()) { CurrentCamera = () => canvas.Camera };
        routeLayer.Renderer3D.GroundHeight = (x, y) => G(x, y);
        canvas.AddLayer(routeLayer);
        new Hrot.ScenarioEditor.Gizmos.RouteGizmo().Draw(world, route, routeBuffer);
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X + 5f, spot.Y + 25f, G(spot.X, spot.Y) + 20f), 110f, MathF.PI * 0.40f, -0.18f);
        Draw();
        frame.Screenshot(Path.Combine(shots, "ws-7-route-heights.png"));

        // an A-10 flying 60 m over the row, two of its four bombs gone
        var a10 = Put(TkbEntityTypes.Jet_AttackA10, 0f, 10f, yaw: MathF.PI * 0.85f, up: 60f);
        world.AddComponent(a10, new Fdp.Toolkit.Combat.Components.WeaponAmmo { Count = 1, Ammo0 = 2, Max0 = 4 });
        sw.Camera3D.Pose = new CameraPose(world.GetComponent<SimTransform>(a10).Position, 24f, MathF.PI * 1.3f, -0.30f);
        Draw();
        frame.Screenshot(Path.Combine(shots, "ws-6-a10.png"));
    }

    /// <summary>
    /// ⭐ <c>CE-1196</c> (docs/DESIGN_Map_3D_Mode.md §6z CA-4) — demo-city's SUMO roads seen from 2 km, the near plane where <c>R-1014</c> keeps
    /// it: every sampled asphalt triangle shows asphalt, never our ground through it. 🔒 User, live: <i>"sumo roads (black) z-fight heavily
    /// with artificial terrain if looked at from distance"</i>. Screenshot <c>map3d-ce1196-roads-from-afar.png</c>.
    /// ✅ Red-proof: the road pass's <c>SetDepthBias</c> at 0 ⇒ the asphalt share falls (measured in the as-built).
    /// </summary>
    [SkippableFact]
    public void CE1196_V_FromAfar_TheRoadsShowOverTheGround()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        using var world = Hrot.Presentation.Tests.Map2D.TerrainLayer2DTests.DemoCity();
        var net = Hrot.Traffic.TrafficNetCache.Of(world)!;
        var query = WorldQuery.Of(world)!;
        var asphalt = net.Roads.Meshes.Where(m => m.Kind == Sim.Scene.SceneKind.Asphalt && !m.Sidewalk).ToArray();
        Assert.NotEmpty(asphalt);
        var lo = new Vector2(float.MaxValue); var hi = new Vector2(float.MinValue);
        foreach (var m in asphalt) foreach (var v in m.Vertices) { lo = Vector2.Min(lo, new Vector2(v.X, v.Y)); hi = Vector2.Max(hi, new Vector2(v.X, v.Y)); }
        var mid = (lo + hi) / 2f;

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var terrain3D = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        canvas.AddLayer(terrain3D);
        var traffic = new TrafficLayer3D(() => world);
        canvas.AddLayer(traffic);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(new Vector3(mid.X, mid.Y, query.GroundHeightAt(mid.X, mid.Y)), 2000f, MathF.PI * 0.3f, -1.35f);   // near top-down
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        StepUntil(frame, canvas, () => terrain3D.TriangleCount > 0 && traffic.TriangleCount > 1000);   // ⭐ CE-1394 — the meshes are built in the background
        string png = Path.Combine(shots, "map3d-ce1196-roads-from-afar.png");
        frame.Screenshot(png);
        Assert.True(traffic.TriangleCount > 1000, $"road triangles: {traffic.TriangleCount}");
        Assert.Equal(0.001f, MapCamera3D.NearClipShare);   // R-1014: the near plane is not what fixed it

        var cam = sw.Camera3D;
        var image = Raylib.LoadImage(png);
        try
        {
            int sampled = 0, grey = 0;
            var misses = new List<string>();
            foreach (var m in asphalt)
                for (int t = 0; t + 2 < m.Indices.Length; t += 3)
                {
                    var a = m.Vertices[m.Indices[t]]; var b = m.Vertices[m.Indices[t + 1]]; var c = m.Vertices[m.Indices[t + 2]];
                    var centre = (a + b + c) / 3f;
                    if (Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y)) < 3f) continue;   // too small to land on a whole pixel
                    var s = cam.WorldToScreen(centre);
                    if (s.X < 2 || s.Y < 2 || s.X > 1277 || s.Y > 797) continue;
                    var px = Raylib.GetImageColor(image, (int)s.X, (int)s.Y);
                    int max = Math.Max(px.R, Math.Max(px.G, px.B)), min = Math.Min(px.R, Math.Min(px.G, px.B));
                    sampled++;
                    // ⭐ CE-1197 — the road SURFACE's neutral grey, the asphalt's or the sidewalk's beside it (from 2 km a lane is two pixels
                    //   wide); the ground is tinted (green / olive), so ground through the road still fails
                    if (max - min < 16 && max < 225) grey++;
                    else if (misses.Count < 40) misses.Add($"({px.R},{px.G},{px.B})");
                }
            Assert.True(sampled > 200, $"anti-vacuity: asphalt samples on screen {sampled}");
            Assert.True(grey >= sampled * 0.9, $"asphalt shown at {grey} of {sampled} sampled road triangles; misses {string.Join(" ", misses)}");
        }
        finally { Raylib.UnloadImage(image); }
    }

    /// <summary>
    /// ⭐ AQ93 E2b ("adjust after netconvert") — 🔒 user: <i>"after I do the OpenStreetMap terrain import or even the random terrain generation, why the Sumo road network is rendered at zero
    /// level while the rest of the terrain was generated to some much higher level"</i>. The random generator END TO END (a hilly 500 m terrain, the real importer, the road net netconvert builds and
    /// <c>NetElevation</c> lifts), loaded as the editor loads it and drawn in 3-D: the net is not flat, every asphalt vertex of the road scene is within a few centimetres of the terrain's ground, and
    /// the terrain really has relief (anti-vacuity). Screenshot <c>map3d-e2b-random-roads-on-hills.png</c>. Needs netconvert (scripts/install-sumo.sh): without it the rail says so and passes.
    /// ✅ Red-proof: <c>NetElevation.Apply</c> not called by the generator ⇒ a flat net ⇒ the loader drapes it instead, so red on the NOT-flat assertion.
    /// </summary>
    [SkippableFact]
    public void E2b_V_ARandomTerrain_TheRoadsStandOnTheHills()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        Skip.If(Hrot.Terrain.InputSet.Netconvert.Locate() is not { Problem: null }, "no netconvert of the right version (scripts/install-sumo.sh)");
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        string root = Path.Combine(Path.GetTempPath(), "e2b-rand-" + Guid.NewGuid().ToString("N")[..8]);
        try
        {
            string terrains = Path.Combine(root, "terrain"), scenarios = Path.Combine(root, "scenarios");
            var pipeline = new Hrot.Terrain.Random.RandomTerrainPipeline(terrains, new string?[] { Fdp.Toolkit.Orchestration.ContentLayout.TerrainRecipeAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!) });
            var preview = pipeline.Preview(new Hrot.Terrain.Random.RandomTerrainOptions { SizeMetres = 500, Relief = Hrot.Terrain.Random.ReliefLevel.Hilly, GroundSeed = 5 });
            pipeline.OpenInEditorAsync(preview, "e2b-rand", scenarios, terrains).GetAwaiter().GetResult();

            using var world = new EntityRepository();
            var residency = new Hrot.Map.Common.Services.TerrainResidency(new Fdp.Toolkit.Terrain.TerrainCatalog(new[] { terrains }), new CarKinem.Road.RoadNetworkHolder());
            residency.AttachContent(new Hrot.Traffic.SumoNetTerrainLoader());
            residency.Commit(world, residency.Prepare("e2b-rand"));
            var net = Hrot.Traffic.TrafficNetCache.Of(world);
            Assert.NotNull(net);
            Assert.Null(net!.Drape);   // not flat: the importer wrote the heights into the net, nothing is draped at load
            Assert.False(Hrot.Traffic.TrafficDrape.IsFlat(net.Model));

            var query = WorldQuery.Of(world)!;
            var asphalt = net.Roads.Meshes.Where(m => m.Kind == Sim.Scene.SceneKind.Asphalt && !m.Sidewalk).ToArray();
            Assert.NotEmpty(asphalt);
            float lo = float.MaxValue, hi = float.MinValue, worst = 0f; var mid = Vector2.Zero; int n = 0;
            foreach (var m in asphalt)
                foreach (var v in m.Vertices)
                {
                    float g = query.GroundHeightAt(v.X, v.Y);
                    worst = MathF.Max(worst, MathF.Abs(v.Z - g)); lo = MathF.Min(lo, g); hi = MathF.Max(hi, g); mid += new Vector2(v.X, v.Y); n++;
                }
            mid /= n;
            Assert.True(hi - lo > 2f, $"anti-vacuity: the roads run over {hi - lo} m of relief");
            Assert.True(MathF.Abs(lo) > 1f || preview.ReliefRange.Min < 1.0, $"the ground under the roads is at {lo}..{hi} m (the terrain's relief range {preview.ReliefRange.Min}..{preview.ReliefRange.Max})");
            Assert.True(worst < 0.5f, $"the worst road vertex is {worst} m off the ground (ground {lo}..{hi} m, terrain relief {preview.ReliefRange.Min}..{preview.ReliefRange.Max})");

            using var frame = UiFrameHarness.Begin(1280, 800);
            LitShader.Reset();
            var canvas = new MapCanvas(input: null);
            var two = new MapCamera();
            canvas.Camera = two;
            var terrain3D = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
            canvas.AddLayer(terrain3D);
            var traffic = new TrafficLayer3D(() => world);
            canvas.AddLayer(traffic);
            var sw = new MapViewSwitch(canvas, two);
            sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
            sw.Set(true, animate: false);
            sw.Camera3D.Pose = new CameraPose(new Vector3(mid.X, mid.Y, query.GroundHeightAt(mid.X, mid.Y)), 420f, MathF.PI * 0.3f, -0.6f);
            frame.Step(canvas.Draw);
            frame.Step(canvas.Draw);
            StepUntil(frame, canvas, () => terrain3D.TriangleCount > 0 && traffic.TriangleCount > 200);
            for (int i = 0; i < 120; i++) { frame.Step(canvas.Draw); System.Threading.Thread.Sleep(10); }   // the terrain's chunks stream in over a few frames
            frame.Screenshot(Path.Combine(shots, "map3d-e2b-random-roads-on-hills.png"));
            Assert.True(traffic.TriangleCount > 200, $"road triangles: {traffic.TriangleCount}");
        }
        finally { try { Directory.Delete(root, true); } catch (IOException) { } }
    }

    /// <summary>
    /// ⭐ <c>CE-1197</c> — close over a demo-city junction, the sidewalks are drawn light grey beside the dark carriageway. 🔒 User, live,
    /// <c>2026-10-19</c>: <i>"side-walks on sumo roads not rendered in different shade of gray"</i>. Screenshot
    /// <c>map3d-ce1197-sidewalks.png</c>. ✅ Red-proof: <c>TrafficRoadScene.IsSidewalk</c> ⇒ false (no light pixel on a sidewalk).
    /// </summary>
    [SkippableFact]
    public void CE1197_V_TheSidewalks_AreLightGrey_BesideTheCarriageway()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        using var world = Hrot.Presentation.Tests.Map2D.TerrainLayer2DTests.DemoCity();
        var net = Hrot.Traffic.TrafficNetCache.Of(world)!;
        var query = WorldQuery.Of(world)!;
        var walk = net.Roads.Meshes.Single(m => m.Sidewalk);
        var at = new Vector2(400f, 400f);   // junction d_4_4

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        var terrain3D = new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world));
        var traffic3D = new TrafficLayer3D(() => world);
        canvas.AddLayer(terrain3D);
        canvas.AddLayer(traffic3D);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = new CameraPose(new Vector3(at.X, at.Y, query.GroundHeightAt(at.X, at.Y)), 70f, MathF.PI * 0.3f, -0.9f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        StepUntil(frame, canvas, () => terrain3D.TriangleCount > 0 && traffic3D.TriangleCount > 0);   // ⭐ CE-1394 — the meshes are built in the background
        string png = Path.Combine(shots, "map3d-ce1197-sidewalks.png");
        frame.Screenshot(png);

        var cam = sw.Camera3D;
        var image = Raylib.LoadImage(png);
        try
        {
            int sampled = 0, light = 0;
            for (int t = 0; t + 2 < walk.Indices.Length; t += 3)
            {
                var a = walk.Vertices[walk.Indices[t]]; var b = walk.Vertices[walk.Indices[t + 1]]; var c = walk.Vertices[walk.Indices[t + 2]];
                var centre = (a + b + c) / 3f;
                if (Vector2.Distance(new Vector2(centre.X, centre.Y), at) > 45f) continue;
                var s = cam.WorldToScreen(centre);
                if (s.X < 2 || s.Y < 2 || s.X > 1277 || s.Y > 797) continue;
                var px = Raylib.GetImageColor(image, (int)s.X, (int)s.Y);
                int max = Math.Max(px.R, Math.Max(px.G, px.B)), min = Math.Min(px.R, Math.Min(px.G, px.B));
                sampled++;
                if (max - min < 24 && min > 100) light++;
            }
            Assert.True(sampled > 10, $"anti-vacuity: sidewalk samples on screen {sampled}");
            Assert.True(light >= sampled * 0.7, $"sidewalk light grey at {light} of {sampled} sampled triangles");
        }
        finally { Raylib.UnloadImage(image); }
    }

    /// <summary>
    /// ⭐ <c>CE-1196</c> (§6z CA-4) — two gizmos' translucent discs overlapping on the ground blend evenly where they overlap (the 2-D map's
    /// painter's rule), never a speckle of one colour through the other. 🔒 User, <c>2026-10-20</c>: <i>"same flicker is for multiple gizmos
    /// showing filled circle on the ground in 3d."</i> Screenshot <c>map3d-ce1196-overlapping-fills.png</c>.
    /// ✅ Red-proof: depth writes left on for the fills ⇒ the overlap's spread grows.
    /// </summary>
    [SkippableFact]
    public void CE1196_V_OverlappingGroundFills_BlendEvenly()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query) + new Vector2(-8f, -4f);

        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        canvas.Camera = two;
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var gizmos = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, buffer, new Fdp.Core.FdpEventBus()) { CurrentCamera = () => canvas.Camera };
        gizmos.Renderer3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        canvas.AddLayer(gizmos);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => query.GroundHeightAt(x, y);
        // two 7 m squares, 3.7 m apart — their 3 m drape grids do not line up, as two gizmos' discs never do
        var red = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(230, 40, 40, 140);
        var blue = new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(40, 60, 230, 140);
        buffer.DrawBox2D(spot, new Vector2(7f, 7f), red, thickness: 0f, sizeMode: Fdp.Toolkit.Diagnostics.Gizmos.SizeMode.WorldMeters, fillColor: red);
        buffer.DrawBox2D(spot + new Vector2(3.7f, 2.3f), new Vector2(7f, 7f), blue, thickness: 0f, sizeMode: Fdp.Toolkit.Diagnostics.Gizmos.SizeMode.WorldMeters, fillColor: blue);
        sw.Set(true, animate: false);
        var at = new Vector3(spot.X + 1.8f, spot.Y + 1.1f, query.GroundHeightAt(spot.X, spot.Y));
        sw.Camera3D.Pose = new CameraPose(at, 60f, MathF.PI * 0.3f, -0.7f);
        frame.Step(canvas.Draw);
        frame.Step(canvas.Draw);
        string png = Path.Combine(shots, "map3d-ce1196-overlapping-fills.png");
        frame.Screenshot(png);

        var cam = sw.Camera3D;
        var image = Raylib.LoadImage(png);
        try
        {
            var reds = new List<int>(); var blues = new List<int>();
            for (float x = spot.X - 2.5f; x <= spot.X + 6f; x += 0.25f)   // inside both squares (with a margin)
                for (float y = spot.Y - 3.5f; y <= spot.Y + 6f; y += 0.25f)
                {
                    var s = cam.WorldToScreen(new Vector3(x, y, query.GroundHeightAt(x, y)));
                    if (s.X < 0 || s.Y < 0 || s.X >= 1280 || s.Y >= 800) continue;
                    var px = Raylib.GetImageColor(image, (int)s.X, (int)s.Y);
                    reds.Add(px.R); blues.Add(px.B);
                }
            Assert.True(reds.Count > 500, $"anti-vacuity: overlap samples {reds.Count}");
            static int Spread(List<int> v) { v.Sort(); return v[(int)(v.Count * 0.98)] - v[(int)(v.Count * 0.02)]; }
            Assert.True(Spread(reds) <= 24 && Spread(blues) <= 24, $"the overlap is not even: red spread {Spread(reds)}, blue spread {Spread(blues)}");
            Assert.True(reds.Average() > 60 && blues.Average() > 60, $"both fills show: red {reds.Average():0}, blue {blues.Average():0}");
        }
        finally { Raylib.UnloadImage(image); }
    }

    internal static Vector2 FindOpenGround(Fdp.Toolkit.Terrain.TerrainWorld terrain, IWorldQuery query)
    {
        var mid = (terrain.BoundsMin + terrain.BoundsMax) / 2f;
        for (float r = 0f; r < 400f; r += 6f)
            for (int k = 0; k < 16; k++)
            {
                float a = k * MathF.PI / 8f;
                var p = mid + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                bool open = true;
                for (float dx = -30f; dx <= 15f && open; dx += 3f)
                    for (float dy = -12f; dy <= 4f && open; dy += 3f)
                        open = MathF.Abs(query.SurfaceZ(p.X + dx, p.Y + dy, 0) - query.GroundHeightAt(p.X + dx, p.Y + dy)) < 0.2f;
                if (open) return p;
            }
        return mid;
    }

    /// <summary>The picture is the lit scene, not a blank: sky at the top, and below it pixels of all three terrain kinds —
    /// ground (green), roof (slate grey) and wall (warm grey) — each lit to more than one shade.</summary>
    /// <summary>⭐ CE-1341 — a roof's slate grey: grey, a touch bluer than red (the walls are a touch warmer).</summary>
    private static bool IsSlate(Raylib_cs.Color c) => Math.Abs(c.R - c.G) < 14 && c.B > c.R + 2 && c.B - c.R < 30 && c.R > 40;

    private static void AssertLooksLikeAWorld(string png)
    {
        var image = Raylib.LoadImage(png);
        try
        {
            Assert.True(image.Width > 0, $"no screenshot at {png}");
            // the tilted overview's top edge is the far distance: sky — or, since the apron (2026-10-30) draws ground round the terrain out to the
            //   horizon, that ground. ⛔ Never a blank (black / the clear colour).
            var top = Raylib.GetImageColor(image, 4, 4);
            if (png.Contains("tilted")) Assert.True(top.B > top.R || (top.G > top.R && top.G > top.B), $"the top of {Path.GetFileName(png)} is neither sky nor ground: {top.R},{top.G},{top.B}");
            int ground = 0, roof = 0, wall = 0, dark = 0;
            var shades = new HashSet<int>();
            for (int y = image.Height / 4; y < image.Height; y += 5)
                for (int x = 0; x < image.Width; x += 5)
                {
                    var c = Raylib.GetImageColor(image, x, y);
                    shades.Add((c.R >> 3) << 10 | (c.G >> 3) << 5 | (c.B >> 3));
                    if (c.G > c.R + 10 && c.G > c.B + 10) ground++;
                    else if (IsSlate(c)) roof++;   // ⭐ CE-1341 — slate grey (bluer than the warm-grey walls), was red-brown
                    else if (Math.Abs(c.R - c.G) < 14 && Math.Abs(c.G - c.B) < 14 && c.R > 70 && c.R < 235) wall++;
                    if (c.R < 64 && c.G < 64 && c.B < 64) dark++;
                }
            string name = Path.GetFileName(png);
            Assert.True(ground > 500, $"{name}: ground pixels {ground}");
            Assert.True(shades.Count > 8, $"{name}: only {shades.Count} shades — not lit");
            if (name.Contains("tilted"))
            {
                Assert.True(roof > 50, $"{name}: roof pixels {roof}");
                Assert.True(wall > 50, $"{name}: wall pixels {wall}");
            }
            else
            {
                Assert.True(dark > 60, $"{name}: dark (track, wheel) pixels {dark} — the vehicles are not drawn");
            }
        }
        finally { Raylib.UnloadImage(image); }
    }

    /// <summary>
    /// ⭐ CE-1457 (§6ad-3) — one of EACH body style in a row (sedan, estate, hatchback, SUV, van, bus, box truck), each in the paint
    /// <c>TrafficPaint</c> gives its id: <c>map3d-ce1457-traffic-styles.png</c> under <c>HROT_RAIL_SHOTS</c> (not in git).
    /// </summary>
    [SkippableFact]
    public void CE1457_OneOfEachTrafficStyle_IsDrawnInARow_InItsOwnPaint()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        var tkb = Map3DTests.BuiltIn();
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float Z(float x, float y) => query.GroundHeightAt(x, y);
        long[] types = { TkbEntityTypes.Urban_TrafficSedan, TkbEntityTypes.Urban_TrafficEstate, TkbEntityTypes.Urban_TrafficHatchback,
                         TkbEntityTypes.Urban_TrafficSuv, TkbEntityTypes.Urban_TrafficVan, TkbEntityTypes.Urban_TrafficBus, TkbEntityTypes.Urban_TrafficTruck };
        var cars = new List<Hrot.Traffic.TrafficCarPose>();
        float x0 = spot.X - 20f;
        for (int i = 0; i < types.Length; i++)
        {
            float x = x0 + new[] { 0f, 6f, 12f, 18f, 25f, 36f, 49f }[i], y = spot.Y + 5f;
            tkb.TryGetByType(types[i], out var t);
            var size = EntityBodyLayer3D.Resolve(t).Size;
            string id = "veh" + (7 * i + 3);
            cars.Add(new Hrot.Traffic.TrafficCarPose(1, default, id, 3001 + i, (Fdp.Core.TkbTypeId)(types[i]), Hrot.Traffic.TrafficPaint.Of(id, types[i]), x, y, Z(x, y), 0f, size.X, size.Y));
        }
        world.SetSingletonManaged(new Hrot.Traffic.TrafficFrame(cars, _ => false, new Dictionary<int, byte>(), new List<Hrot.Traffic.TrafficPedPose>(), _ => false));

        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        var target = new Vector2(spot.X - 1280f / 8f, spot.Y + 800f / 8f);
        two.ApplyCameraView(new MapCameraView { Target = target, Zoom = 4f, SmoothTarget = target, SmoothZoom = 4f });
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb, ambient: Hrot.UI.Common.Map3D.TrafficAmbientBodies.Of);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => Z(x, y);
        sw.Set(true);
        for (int i = 0; i < 40 && sw.IsSwitching; i++) { sw.Camera3D.Update(1f / 30f); frame.Step(canvas.Draw); }
        // from the street-side, a little above, looking along the row
        sw.Camera3D.Pose = new CameraPose(new Vector3(x0 + 25f, spot.Y + 5f, Z(x0 + 25f, spot.Y + 5f) + 1f), 46f, -MathF.PI * 0.5f + 0.0f, -0.18f);
        for (int k = 0; k < 8; k++) frame.Step(canvas.Draw);
        frame.Screenshot(Path.Combine(shots, "map3d-ce1457-traffic-styles.png"));
        Assert.Equal(types.Length, bodies.AmbientDrawn);
        Assert.True(bodies.PartsDrawn > types.Length * 8, $"parts drawn: {bodies.PartsDrawn}");
        Assert.True(cars.Select(c => c.Color).Distinct().Count() >= 3, "the row is painted in several colours");
    }

    /// <summary>⭐ CE-4031 (AQ93 §15.8) — SUMO's FAR pedestrians and cars (no entities) are drawn as ours: civilians in their own clothes,
    /// faces and hair (typed and seeded by their network ids), walking; cars as their types' kits in their paint. 🔒 User, 2026-10-18:
    /// <i>"definitely not a gray uniform figures please"</i>. ⛔ Before: one grey box a person, one blue box a car (TrafficLayer3D).
    /// Screenshot <c>map3d-ce4031-sumo-people.png</c>.</summary>
    [SkippableFact]
    public void CE4031_SumoFarPeopleAndCars_AreDrawnAsOurFiguresAndKits()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);

        var terrain = Map3DTests.TestTown();
        var world = Map3DTests.WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<TkbIdentity>();
        var tkb = Map3DTests.BuiltIn();
        var query = WorldQuery.Of(world)!;
        var spot = FindOpenGround(terrain, query);
        float Z(float x, float y) => query.GroundHeightAt(x, y);

        // ten walkers (ids 1001..1010: every civilian type by the id rule) and four cars (the T1 traffic types, two painted)
        Hrot.Traffic.TrafficFrame FrameAt(float t)
        {
            var peds = new List<Hrot.Traffic.TrafficPedPose>();
            for (int i = 0; i < 10; i++)
            {
                float x = spot.X - 6f + 1.4f * i + 1.3f * t, y = spot.Y - 3f + (i % 2) * 1.5f;
                peds.Add(new Hrot.Traffic.TrafficPedPose(1, 1001 + i, (1001 + i).ToString(), x, y, Z(x, y), 0f));
            }
            var cars = new List<Hrot.Traffic.TrafficCarPose>();
            long[] types = { TkbEntityTypes.Urban_TrafficHatchback, TkbEntityTypes.Urban_TrafficVan, TkbEntityTypes.Urban_TrafficTruck, TkbEntityTypes.Urban_TrafficHatchback };
            uint[] paint = { 0, 0xC03028, 0, 0x2A5BA8 };
            for (int i = 0; i < 4; i++)
            {
                float x = spot.X - 10f + 7f * i + 8f * t, y = spot.Y + 5f;
                cars.Add(new Hrot.Traffic.TrafficCarPose(1, default, "veh" + i, 2001 + i, (Fdp.Core.TkbTypeId)(types[i]), paint[i], x, y, Z(x, y), 0f, 4f, 1.8f));
            }
            return new Hrot.Traffic.TrafficFrame(cars, _ => false, new Dictionary<int, byte>(), peds, _ => false);
        }

        string shots = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-map3d");
        Directory.CreateDirectory(shots);
        using var frame = UiFrameHarness.Begin(1280, 800);
        LitShader.Reset();
        var canvas = new MapCanvas(input: null);
        var two = new MapCamera();
        var target = new Vector2(spot.X - 1280f / 8f, spot.Y + 800f / 8f);
        two.ApplyCameraView(new MapCameraView { Target = target, Zoom = 4f, SmoothTarget = target, SmoothZoom = 4f });
        canvas.Camera = two;
        var bodies = new EntityBodyLayer3D(() => world, () => tkb, ambient: Hrot.UI.Common.Map3D.TrafficAmbientBodies.Of);
        canvas.AddLayer(new TerrainLayer3D(() => WorldQuery.RenderGeometryOf(world)));
        canvas.AddLayer(bodies);
        var sw = new MapViewSwitch(canvas, two);
        sw.Camera3D.GroundHeight = (x, y) => Z(x, y);
        sw.Set(true);
        for (int i = 0; i < 40 && sw.IsSwitching; i++) { sw.Camera3D.Update(1f / 30f); frame.Step(canvas.Draw); }
        sw.Camera3D.Pose = new CameraPose(new Vector3(spot.X, spot.Y, Z(spot.X, spot.Y)), 22f, MathF.PI * 0.62f, -0.30f);
        for (int k = 0; k < 12; k++)   // they walk and drive a few frames: the gait is the tracker's, keyed by id
        {
            world.SetSingletonManaged(FrameAt(k / 30f));
            frame.Step(canvas.Draw);
        }
        frame.Screenshot(Path.Combine(shots, "map3d-ce4031-sumo-people.png"));

        Assert.Equal(0, bodies.BodiesDrawn);            // no entity at all
        Assert.Equal(14, bodies.AmbientDrawn);          // every far walker and car, as a body
        Assert.True(bodies.PartsDrawn > 10 * 10, $"parts drawn: {bodies.PartsDrawn} — figures and kits, not one box each");
        Assert.True(bodies.FacesPainted >= 10, $"faces painted: {bodies.FacesPainted}");
        Assert.True(bodies.DetailsDrawn > 0, "the outfits' details (hair, collars…) are drawn");
        // the clothes differ walker to walker (seeded by the id), never one uniform colour
        var tops = Enumerable.Range(0, 10).Select(i => Outfits.For(1001 + i, Hrot.Traffic.TrafficReplicas.PedestrianTypeOf(1001 + i), false, false, null,
                                                                   Fdp.Core.ForceId.Neutral)).Select(o => o.ToString()).Distinct().Count();
        Assert.True(tops >= 5, $"only {tops} distinct outfits among ten walkers");
    }
}

/// <summary>Runs <see cref="Map3DFrameRail"/> alone, after the parallel tests (the Blueprints frame rails do the same).</summary>
[CollectionDefinition(Map3DFrameRail.Serial, DisableParallelization = true)]
public sealed class Map3DFrameRailCollection { }
