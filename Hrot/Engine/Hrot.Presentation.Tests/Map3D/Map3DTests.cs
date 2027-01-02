using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Combat.Components;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Fdp.Toolkit.World;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using Hrot.UI.Common.AddEntity;
using Hrot.UI.Common.Map3D;
using Xunit;
using PostureBlend = Hrot.Look.People.PostureBlend;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ CE-1033 S1 — the 3-D map's window-free rails: the family classifier over the whole built-in catalog, the shape kits and
/// poses, the camera's screen ↔ ground math and the 2-D ↔ 3-D switch. 📄 docs/DESIGN_Map_3D_Mode.md §3.2, §3.5, M2, M7, M12.
/// </summary>
public sealed class Map3DTests
{
    internal static TkbDatabase BuiltIn()
    {
        var db = new TkbDatabase();
        NedTkbCatalog.RegisterAll(db);
        UrbanCombatTkbCatalog.RegisterAll(db);
        CivilianTkbCatalog.RegisterAll(db);   // ⭐ CE-1162 — backend's civilian family + security forces (CE-3220), as HrotEnvironment registers them
        return db;
    }

    /// <summary>The icon fallback exactly as it was before the extraction — the oracle that the extraction changed nothing.</summary>
    private static string? OldFallbackIconName(TkbTemplate t)
    {
        if (t.GetDescriptor<TkbCompositionDef>() is not null) return "_unit";
        var d = t.DisType;
        if (d.Kind == 3) return "_person";
        if (d.Kind == 1 && d.Domain == 1)
            return d.Category switch { 1 or 4 => "_tank", 2 => "_afv", 3 or 6 or 7 or 28 or 81 or 82 or 83 => "_wheeled", 80 => "_motorcycle", _ => null };   // ⭐ CE-11042: 82 (bus) and 83 (cargo truck) are wheeled bodies too, on purpose   // ⭐ CE-4618: 28 (the radar SAM truck) is a wheeled body on the picker too   // ⭐ IF-1: 4 (SP artillery) moved on purpose
        return null;
    }

    // ── CE-1044 — the free camera behaves like Unity's scene view ───────────────────────────────────────────────────────────

    private sealed class FakeInput : Fdp.Toolkit.Vis2D.Abstractions.IInputProvider
    {
        public Vector2 MousePosition { get; set; }
        public Vector2 MouseDelta => Vector2.Zero;
        public float MouseWheelMove { get; set; }
        public bool RightDown { get; set; }
        public HashSet<int> Keys { get; } = new();
        public bool IsMouseButtonPressed(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsMouseButtonDown(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => b == Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton.Right && RightDown;
        public bool IsMouseButtonReleased(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsKeyPressed(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false;
        public bool IsKeyDown(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => Keys.Contains((int)k);
        public bool IsKeyReleased(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false;
        public int GetKeyPressed() => 0;
        public bool IsMouseCaptured => false;
        public bool IsKeyboardCaptured => false;
    }

    private static MapCamera3D FlyCamera() => new()
    {
        ViewportOverride = new Vector2(1280, 720),
        GroundHeight = (_, _) => 0f,                       // the relief follow is ON — that is what used to fight the free camera
        Pose = new CameraPose(new Vector3(0, 0, 0), 100f, MapCamera3D.NorthUpYaw, -0.5f),
    };

    private static void Frame(MapCamera3D cam, FakeInput input, float dt = 0.016f)
    {
        cam.Update(dt);
        cam.HandleInput(input);
    }

    /// <summary>
    /// ⭐⭐⭐ CE-1044 — right-drag LOOKS around the eye; it does not move the eye. 🔒 User, 2026-10-10: "when i press right button and
    /// move mouse up/down the camera is not just changing the pitch but travel up/down". 🔴 The per-frame ground pin on the look-at
    /// height moved the EYE every time a pitch change moved the look-at.
    /// </summary>
    [Fact]
    public void CE1044_RightDragUpDown_ChangesThePitch_AndTheEyeStaysWhereItIs()
    {
        var cam = FlyCamera();
        var input = new FakeInput { RightDown = true, MousePosition = new Vector2(600, 400) };
        Frame(cam, input);                                  // the press frame: arms the look
        var eye = cam.Eye;
        float pitch = cam.Pitch;

        for (int i = 1; i <= 20; i++)
        {
            input.MousePosition = new Vector2(600, 400 - i * 6);   // mouse UP
            Frame(cam, input);
        }

        Assert.NotEqual(pitch, cam.Pitch, 3);               // it looked
        Assert.True(Vector3.Distance(eye, cam.Eye) < 0.05f, $"the eye travelled {Vector3.Distance(eye, cam.Eye):F2} m while only looking");
    }

    /// <summary>⭐⭐⭐ CE-1044 — W flies along the view direction, vertical part included (Unity). Used to fly level: the ground pin ate the vertical part.</summary>
    [Fact]
    public void CE1044_W_FliesToWhereTheCameraIsLooking()
    {
        var cam = FlyCamera();
        var input = new FakeInput { RightDown = true, MousePosition = new Vector2(600, 400) };
        input.Keys.Add((int)Raylib_cs.KeyboardKey.W);
        Frame(cam, input);
        var eye = cam.Eye;
        var forward = cam.Forward;

        for (int i = 0; i < 30; i++) Frame(cam, input);

        var travelled = cam.Eye - eye;
        Assert.True(travelled.Length() > 2f, "W did not move the camera");
        Assert.True(Vector3.Dot(Vector3.Normalize(travelled), forward) > 0.999f,
            $"W flew {Vector3.Normalize(travelled)} but the camera looks along {forward}");
        Assert.True(travelled.Z < -1f, "looking down, forward must descend");
    }

    /// <summary>⭐ CE-1044 — the relief follow still works for what it was for: a middle-drag pan keeps the look-at point on the ground.</summary>
    [Fact]
    public void CE1044_ThePan_StillKeepsTheLookAtOnTheRelief()
    {
        var cam = FlyCamera();
        cam.GroundHeight = (x, _) => x * 0.1f;              // a slope
        cam.Update(0.016f);
        cam.LookAt += new Vector3(100, 0, 0);               // what a pan does: sideways only
        cam.Update(0.016f);
        Assert.Equal(10f, cam.LookAt.Z, 3);
    }

    /// <summary>
    /// ⭐⭐⭐ CE-1054 — the 3-D map's ground height resolves the terrain ONCE per tick, not once per point. 🔒 User, 2026-10-11: "the 3d
    /// view had extremely low fps (1 FPS or so)". 🔴 Every draped gizmo point re-resolved the whole terrain query; a scene of ~2 250 lines
    /// at up to 160 points each is hundreds of thousands of resolutions a frame.
    /// </summary>
    [Fact]
    public void CE1054_TheGroundHeight_ResolvesTheTerrainOncePerTick_NotOncePerPoint()
    {
        var repo = new EntityRepository();
        repo.SetSingletonManaged(new TerrainWorld { Name = "t" });
        int asked = 0;
        long tick = 1;
        var ground = new CachedGroundHeight(() => { asked++; return repo; }, () => tick);

        for (int i = 0; i < 5000; i++) ground.At(i, i * 0.5f);
        Assert.Equal(1, asked);                              // 5 000 points, one resolution

        tick = 2;                                            // the next frame re-reads (a scenario load can replace the terrain)
        ground.At(0, 0);
        Assert.Equal(2, asked);
    }

    [Fact]
    public void CE1054_TheGroundHeight_WithoutATerrain_IsZero_AndStillResolvesOnce()
    {
        int asked = 0;
        var ground = new CachedGroundHeight(() => { asked++; return null; }, () => 7);
        Assert.Equal(0f, ground.At(10, 10));
        Assert.Equal(0f, ground.At(20, 20));
        Assert.Equal(1, asked);
    }

    /// <summary>
    /// ⭐⭐ CE-1142 (supersedes CE-1044's "a tenth of the distance") — the fly speed follows the EYE's height above the ground, starts at a
    /// quarter, reaches full in a second and keeps accelerating to 5× while held; Shift ×4, Ctrl ×20, both ×100 — distinct. 🔒 User,
    /// 2026-10-16: "slower starting speed with acceleration desired … Ctrl+alt+shift modifiers are somewhat weak, similar to each other".
    /// </summary>
    [Fact]
    public void CE1142_TheFlySpeed_FollowsTheEyeHeight_StartsSlow_Accelerates_AndTheModifiersAreDistinct()
    {
        // ⭐ CE-1340 — high up (40 m, past the ground boost) as before; the acceleration reaches its 5× in 3 s (was 5)
        Assert.Equal(16f, MapCamera3D.FlySpeed(40f, 1f, false, false), 3);           // 40 m up: 16 m/s once ramped
        Assert.Equal(4f, MapCamera3D.FlySpeed(40f, 0f, false, false), 3);            // the press: a quarter
        Assert.Equal(80f, MapCamera3D.FlySpeed(40f, 3f, false, false), 3);           // held 3 s: 5×
        Assert.Equal(80f, MapCamera3D.FlySpeed(40f, 5f, false, false), 3);           // and no more after
        Assert.Equal(MapCamera3D.FlyMinSpeed, MapCamera3D.FlySpeed(0.5f, 1f, false, false), 3);   // on the ground: the floor
        Assert.Equal(1.2f, MapCamera3D.FlyMinSpeed, 3);                              // twice the old 0.6
        Assert.Equal(2f * 2f * 0.4f * 5f, MapCamera3D.FlySpeed(2f, 3f, false, false), 3);   // a standing eye (2 m): twice the old full speed
        Assert.Equal(64f, MapCamera3D.FlySpeed(40f, 1f, true, false), 3);
        Assert.Equal(320f, MapCamera3D.FlySpeed(40f, 1f, false, true), 3);
        Assert.Equal(1600f, MapCamera3D.FlySpeed(40f, 1f, true, true), 3);
    }

    /// <summary>⭐ CE-1142 — a metre above a soldier with the pivot far ahead, a short tap moves centimetres, not the 30 m/s the old
    /// distance-based speed flew (Distance 300 ⇒ 30 m/s).</summary>
    [Fact]
    public void CE1142_CloseToTheGround_ATapMovesCentimetres_WhateverTheLookDistance()
    {
        var cam = FlyCamera();
        cam.Pose = new CameraPose(new Vector3(300f, 0f, 0f), 300f, 0f, -0.004f);   // the eye ~1.2 m up, looking 300 m ahead
        var input = new FakeInput { RightDown = true, MousePosition = new Vector2(600, 400) };
        Frame(cam, input);                                  // arms the look
        input.Keys.Add((int)Raylib_cs.KeyboardKey.W);
        var eye = cam.Eye;
        for (int i = 0; i < 12; i++) Frame(cam, input);     // ~0.2 s
        Assert.InRange(Vector3.Distance(eye, cam.Eye), 0.005f, 0.3f);
    }

    /// <summary>
    /// ⭐⭐ CE-1138 / CE-4408 — a LONE wheel click is a small step (the keys' speed at the eye's height for <c>WheelStepSeconds</c>); clicks in quick succession grow it, so a fast
    /// spin travels far. 🔒 User, 2026-10-16: "multiple wheel clicks needed to switch to faster mode for travelling long distances."
    /// </summary>
    [Fact]
    public void CE1138_ALoneClickNudges_AFastSpinTravelsFar()
    {
        var lone = FlyCamera();
        var start = lone.Eye;
        var input = new FakeInput { MousePosition = new Vector2(600, 400) };
        float expected = 0f;
        for (int c = 0; c < 5; c++)                         // five clicks a second apart
        {
            expected += MapCamera3D.WheelStep(lone.EyeHeightAboveGround(), 0);
            input.MouseWheelMove = 1f; Frame(lone, input, 0.016f);
            input.MouseWheelMove = 0f; for (int i = 0; i < 60; i++) Frame(lone, input, 0.016f);
        }
        float loneTravel = Vector3.Distance(start, lone.Eye);
        Assert.Equal(expected, loneTravel, 0);              // five lone nudges, each at the height it was made from
        var spin = FlyCamera();
        for (int c = 0; c < 5; c++)                         // the same five, 50 ms apart
        {
            input.MouseWheelMove = 1f; Frame(spin, input, 0.016f);
            input.MouseWheelMove = 0f; for (int i = 0; i < 3; i++) Frame(spin, input, 0.016f);
        }
        for (int i = 0; i < 120; i++) Frame(spin, input, 0.016f);
        float spinTravel = Vector3.Distance(start, spin.Eye);
        Assert.True(spinTravel >= 1.8f * loneTravel, $"the spin flew {spinTravel:F1} m, the lone clicks {loneTravel:F1} m");
    }

    /// <summary>
    /// ⭐⭐ CE-1072 (docs/DESIGN_Map_3D_Mode.md §6l) — a wheel click GLIDES (over a few frames) to its step instead of JUMPING; ⭐ CE-4408: the step is the eye flying ALONG THE VIEW by
    /// the keys' rule, and <c>Distance</c> (the pivot's) is not what the wheel changes.
    /// 🔒 User, 2026-10-14: "the scroll button based camera moving forwards and backwards jumps with each click instead of being a smooth flight".
    /// </summary>
    [Fact]
    public void CE1072_AWheelClick_GlidesToItsStep_OverSeveralFrames_InsteadOfJumping()
    {
        var cam = FlyCamera();
        var start = cam.Eye; var forward = cam.Forward; float step = MapCamera3D.WheelStep(cam.EyeHeightAboveGround(), 0);
        var input = new FakeInput { MousePosition = new Vector2(600, 400), MouseWheelMove = 1f };
        Frame(cam, input);
        input.MouseWheelMove = 0f;
        Assert.Equal(0f, Vector3.Distance(start, cam.Eye), 3);   // the click frame: nothing jumped
        Frame(cam, input);
        float firstFrame = Vector3.Distance(start, cam.Eye);
        Assert.InRange(firstFrame, 0.001f, step * 0.99f);        // the next frame: on the way, not there
        for (int i = 0; i < 60; i++) Frame(cam, input);
        Assert.Equal(step, Vector3.Distance(start, cam.Eye), 2);
        Assert.True(Vector3.Dot(Vector3.Normalize(cam.Eye - start), forward) > 0.9999f, "along the view");
        Assert.Equal(0f, cam.LookAt.Z, 2);                       // ⭐ CE-4408 — the pivot stays on the ground along the view; Distance follows the height
        Assert.Equal(cam.EyeHeightAboveGround() / MathF.Sin(0.5f), cam.Distance, 1);

        input.MouseWheelMove = -1f;                              // and back out the same way
        Frame(cam, input);
        input.MouseWheelMove = 0f;
        for (int i = 0; i < 60; i++) Frame(cam, input);
        Assert.True(Vector3.Distance(start, cam.Eye) < step * 0.1f, "one click back flies (about) as far back");
    }

    /// <summary>⭐ CE-1072 / CE-4408 — the wheel never stops at a "closest distance": the eye keeps flying forward, through the pivot and past it.</summary>
    [Fact]
    public void CE1072_TheWheelKeepsFlyingForward_PastWherePivotWas()
    {
        var cam = FlyCamera();
        cam.Pose = new CameraPose(new Vector3(0, 0, 0f), cam.MinDistance, MapCamera3D.NorthUpYaw, -0.3f);
        var eye = cam.Eye;
        var forward = cam.Forward;
        var input = new FakeInput { MousePosition = new Vector2(600, 400), MouseWheelMove = 1f };
        for (int i = 0; i < 3; i++) Frame(cam, input);      // three clicks
        input.MouseWheelMove = 0f;
        for (int i = 0; i < 60; i++) Frame(cam, input);
        var flown = cam.Eye - eye;
        Assert.True(flown.Length() > 0.3f, $"flew only {flown.Length():F2} m");   // near the ground a click is small (the keys' rule)
        Assert.True(Vector3.Dot(Vector3.Normalize(flown), forward) > 0.999f, "along the view");
    }

    /// <summary>
    /// ⭐⭐ CE-4408 — 🔒 user, 2026-11-10: <i>"It works okay for the keyboard, that really moves slower close to the ground, but the wheel doesn't follow this convention."</i> ONE speed rule:
    /// a click close to the GROUND flies less than a click high up, and equals the keys' basis speed × <c>WheelStepSeconds</c> at that height.
    /// 🔴 Red-proof (compiles): the step a share of <c>Distance</c> again ⇒ both clicks travel the same (the same pivot distance) ⇒ red.
    /// </summary>
    [Fact]
    public void CE4408_AClickNearTheGround_FliesLessThanOneHighUp_ByTheKeysRule()
    {
        float Click(float eyeHeight)
        {
            var cam = FlyCamera();                           // the pivot on the ground, 1 km along the view both times
            cam.Pose = new CameraPose(new Vector3(0, 0, 0f), 1000f, MapCamera3D.NorthUpYaw, -MathF.Asin(eyeHeight / 1000f));
            var start = cam.Eye;
            Assert.Equal(eyeHeight, cam.EyeHeightAboveGround(), 1);
            var input = new FakeInput { MousePosition = new Vector2(600, 400), MouseWheelMove = 1f };
            Frame(cam, input);
            input.MouseWheelMove = 0f;
            for (int i = 0; i < 90; i++) Frame(cam, input);
            return Vector3.Distance(start, cam.Eye);
        }
        float near = Click(4f), high = Click(400f);
        Assert.True(near < high * 0.1f, $"a click at 4 m flew {near:F2} m, at 400 m {high:F2} m");
        Assert.Equal(MapCamera3D.FlyBasisSpeed(4f) * MapCamera3D.WheelStepSeconds, near, 1);
        Assert.Equal(MapCamera3D.FlyBasisSpeed(400f) * MapCamera3D.WheelStepSeconds, high, 0);
    }

    /// <summary>
    /// ⭐⭐ CE-4408 — 🔒 user: <i>"the entity card collapses to its text and does not come back when the camera flies back in"</i>. The level of detail reads the camera's REAL distance:
    /// scrolling out then in (and flying low with the keys while the pivot stays far) brings the card level back — the metres-per-pixel is the same on the way back as on the way out.
    /// 🔴 Red-proof (compiles): <c>LodMetresPerPixel</c> returning <c>MetresPerPixel</c> ⇒ the low eye with the far pivot still reads "far" ⇒ red.
    /// </summary>
    [Fact]
    public void CE4408_ScrollingOutThenIn_BringsTheCardLevelBack_AndAFarPivotDoesNotHideItNearTheGround()
    {
        var cam = FlyCamera();
        cam.Update(0.016f);
        float start = cam.LodMetresPerPixel;
        var input = new FakeInput { MousePosition = new Vector2(600, 400) };
        for (int c = 0; c < 12; c++) { input.MouseWheelMove = -1f; Frame(cam, input); input.MouseWheelMove = 0f; for (int i = 0; i < 6; i++) Frame(cam, input); }
        for (int i = 0; i < 60; i++) Frame(cam, input);
        Assert.True(cam.LodMetresPerPixel > start * 1.5f, "out: the level coarsens");
        for (int c = 0; c < 40; c++) { input.MouseWheelMove = 1f; Frame(cam, input); input.MouseWheelMove = 0f; for (int i = 0; i < 6; i++) Frame(cam, input); }
        for (int i = 0; i < 60; i++) Frame(cam, input);
        Assert.True(cam.LodMetresPerPixel < start, $"back in: {cam.LodMetresPerPixel:F3} m/px is finer than the start's {start:F3}");

        // the pivot far away (the old drift), the eye 2 m above the ground looking ahead: the LOD must be near, not the pivot's
        var low = FlyCamera();
        low.Pose = new CameraPose(new Vector3(0, 400f, 2f), 400f, MapCamera3D.NorthUpYaw, 0.0f);   // the eye 2 m up looking level, the pivot 400 m ahead
        low.Update(0.016f);
        Assert.True(low.MetresPerPixel > 0.3f, "the pivot's own scale is coarse");
        Assert.True(low.LodMetresPerPixel < low.MetresPerPixel * 0.2f, $"LOD {low.LodMetresPerPixel:F3} vs pivot {low.MetresPerPixel:F3}");
    }

    /// <summary>⭐ CE-4408 — hot path: a wheel flight allocates nothing in the steady state (R-2084).</summary>
    [Fact]
    public void CE4408_TheWheelFlight_AllocatesNothing_PerFrame()
    {
        var cam = FlyCamera();
        var input = new FakeInput { MousePosition = new Vector2(600, 400) };
        long Measure()
        {
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 30; i++) { input.MouseWheelMove = (i % 5 == 0) ? 1f : 0f; Frame(cam, input); _ = cam.LodMetresPerPixel; }
            return System.GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Measure(); Measure();                                // warm up (JIT)
        long best = long.MaxValue;
        for (int k = 0; k < 8; k++) best = System.Math.Min(best, Measure());   // the smallest window: JIT tiering can allocate inside one
        Assert.Equal(0L, best);
    }

    /// <summary>⭐ CE-1072 — W eases in and out over a few frames: the first frame moves less than a settled frame, and letting go
    /// does not stop dead.</summary>
    [Fact]
    public void CE1072_TheFly_EasesInAndOut()
    {
        var cam = FlyCamera();
        var input = new FakeInput { RightDown = true, MousePosition = new Vector2(600, 400) };
        Frame(cam, input);                                  // arms the look
        input.Keys.Add((int)Raylib_cs.KeyboardKey.W);
        var e0 = cam.Eye; Frame(cam, input); float first = Vector3.Distance(e0, cam.Eye);
        for (int i = 0; i < 30; i++) Frame(cam, input);
        var e1 = cam.Eye; Frame(cam, input); float settled = Vector3.Distance(e1, cam.Eye);
        input.Keys.Clear();
        var e2 = cam.Eye; Frame(cam, input); float coasting = Vector3.Distance(e2, cam.Eye);
        Assert.True(first < settled * 0.5f, $"first {first:F3} m vs settled {settled:F3} m");
        Assert.InRange(coasting, 0.001f, settled * 0.95f);
    }

    /// <summary>
    /// ⭐ CE-1073 (§6l) — the head is part <see cref="BlockFigure.HeadIndex"/> of EVERY figure (each stance, soldier or not, each
    /// posture, the dead): the first-person eye is read from it, so a reordered pose would put the camera in a leg.
    /// </summary>
    [Fact]
    public void CE1073_EveryFigurePose_KeepsTheHead_AtHeadIndex()
    {
        var metres = new Vector3(0.35f, 0.55f, 1.8f);
        // the head is one 0.20 × 0.21 × 0.24 m box in every pose — lying down (prone, dead) it is the same box on its side
        string Box(KitPart p)
        {
            var m = p.Extent * metres;
            return string.Join(" ", new[] { m.X, m.Y, m.Z }.Select(v => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).OrderBy(v => v));   // ⭐ R-4221 — never the machine's decimal comma
        }
        var head = BlockFigure.Parts(StanceId.Standing, soldier: false)[BlockFigure.HeadIndex];
        Assert.Equal(1.60f / 1.8f, head.Centre.Z, 3);
        Assert.Equal("0.20 0.21 0.24", Box(head));
        foreach (StanceId stance in new[] { StanceId.Standing, StanceId.Crouched, StanceId.Prone })
            foreach (bool soldier in new[] { false, true })
                foreach (WeaponPostureKind posture in System.Enum.GetValues<WeaponPostureKind>())
                {
                    var parts = BlockFigure.Parts(stance, soldier, posture);
                    Assert.True(parts.Length > BlockFigure.HeadIndex);
                    Assert.True(Box(head) == Box(parts[BlockFigure.HeadIndex]), $"{stance}/{soldier}/{posture}");
                }
        // the dead man's head is a touch smaller (0.22 m) — still a head-sized box: no side under 0.18 m or over 0.26 m (a torso or a limb fails)
        var dead = BlockFigure.Fall(BlockFigure.Parts(StanceId.Standing, true), 1f, true)[BlockFigure.HeadIndex].Extent * metres;
        Assert.All(new[] { dead.X, dead.Y, dead.Z }, v => Assert.InRange(MathF.Abs(v), 0.18f, 0.26f));
    }

    /// <summary>
    /// ⭐⭐ CE-1073 — the eye goes WITH the drawn head: a running lean carries it forward and down, a crouch lowers it, prone puts it
    /// near the ground. 🔒 User, 2026-10-14: "When moving forward the character leans a bit forward basically putting his head in front
    /// of the FPS camera so i see nothing".
    /// </summary>
    [Fact]
    public void CE1073_TheEye_FollowsTheDrawnHead_LeanCrouchProne()
    {
        var size = new Vector3(0.35f, 0.55f, 1.8f);
        Vector3 Eye(StanceId stance, MotionPose motion)
            => EntityBodyLayer3D.EyeLocal(BlockFigure.Parts(stance, true)[BlockFigure.HeadIndex], size, default,
                                         ArticulationPose.Neutral, motion, Matrix4x4.Identity);
        var upright = Eye(StanceId.Standing, MotionPose.Still with { HipZ = 0.5f });
        Assert.InRange(upright.Z, 1.55f, 1.75f);
        Assert.InRange(upright.X, 0.05f, 0.15f);              // the face, ahead of the reference point
        var leaning = Eye(StanceId.Standing, MotionPose.Still with { HipZ = 0.5f, Lean = 0.35f });
        Assert.True(leaning.X > upright.X + 0.2f, $"a run's lean carries the eye forward: {upright} -> {leaning}");
        Assert.True(leaning.Z < upright.Z, "and down");
        Assert.True(Eye(StanceId.Crouched, MotionPose.Still with { HipZ = BlockFigure.HipFraction(StanceId.Crouched) }).Z < 1.3f);
        Assert.True(Eye(StanceId.Prone, MotionPose.Still).Z < 0.6f);
    }

    [Fact]
    public void S1_TheIconFallback_IsUnchangedByTheExtraction_ForEveryBuiltInType()
    {
        foreach (var t in BuiltIn().GetAll())
            Assert.Equal(VisualFamilies.Of(t) is VisualFamily.MineClearer or VisualFamily.BridgeLayer or VisualFamily.FloatingBridge or VisualFamily.Bulldozer   // ⭐ R-1067 — the D9R is SISO armoured utility (3.22), which the OLD switch reads as wheeled; its icon is its family's, unchanged · ⭐ CE-1955 — the mine clearer (CE-4624) and ⭐ CE-6502 the
                             ? VisualFamilies.IconName(VisualFamilies.Of(t)) : OldFallbackIconName(t),                                     //   bridge engineers have their own families, on purpose
                         EntityTypeCatalog.FallbackIconName(t));
    }

    [Fact]
    public void S1_EveryPlaceableBuiltInType_HasAFamily_UnitsExcepted()
    {
        var db = BuiltIn();
        var missing = new List<string>();
        foreach (var e in EntityTypeCatalog.Build(db).Where(e => e.HasSide))
        {
            var family = VisualFamilies.Of(db.GetByType(e.TkbType));
            if (family == VisualFamily.Unknown) missing.Add($"{e.Name} ({e.DisText})");
        }
        Assert.True(missing.Count == 0, "types drawn as an unknown box: " + string.Join(", ", missing));
    }

    /// <summary>⭐ CE-3781 — the boats, the robots and the drone team post have the families their classes name (a TKB box is the kit's frame).</summary>
    [Theory]
    [InlineData(TkbEntityTypes.Boat_Swift, VisualFamily.PatrolCraft)]
    [InlineData(TkbEntityTypes.Boat_Cb90, VisualFamily.CombatBoat)]
    [InlineData(TkbEntityTypes.Boat_LandingCraft, VisualFamily.LandingCraft)]
    [InlineData(TkbEntityTypes.Boat_Speed, VisualFamily.Motorboat)]
    [InlineData(TkbEntityTypes.Boat_AssaultRhib, VisualFamily.AssaultRhib)]   // ⭐ CE-6579
    [InlineData(TkbEntityTypes.Boat_RescueInflatable, VisualFamily.AssaultRhib)]   // ⭐ CE-13178
    [InlineData(TkbEntityTypes.Boat_Crrc, VisualFamily.AssaultRhib)]
    [InlineData(TkbEntityTypes.Boat_FastRib, VisualFamily.AssaultRhib)]
    [InlineData(TkbEntityTypes.Boat_JetSki, VisualFamily.Motorboat)]   // ⭐ CE-3899 — the speedboat's family (Private Motorboat, 1.3.*.84) until ui gives them a kit
    [InlineData(TkbEntityTypes.Boat_JetSki2, VisualFamily.Motorboat)]
    [InlineData(TkbEntityTypes.Ship_Small, VisualFamily.SmallShip)]
    [InlineData(TkbEntityTypes.Ship_CarFerryLct, VisualFamily.SmallShip)]   // ⭐ CE-5121
    [InlineData(TkbEntityTypes.Ship_CruiseFerry, VisualFamily.SmallShip)]
    [InlineData(TkbEntityTypes.Ship_Cutter, VisualFamily.CombatBoat)]
    [InlineData(TkbEntityTypes.Ship_SuezTanker, VisualFamily.SmallShip)]   // ⭐ CE-3908 — the nearest hull until the tankers have their own
    [InlineData(TkbEntityTypes.Ship_Tanker, VisualFamily.SmallShip)]
    [InlineData(TkbEntityTypes.Ship_Coaster, VisualFamily.SmallShip)]
    [InlineData(TkbEntityTypes.Boat_Patrol18, VisualFamily.CombatBoat)]    // ⭐ CE-3908 — patrol craft with a turret to turn
    [InlineData(TkbEntityTypes.Boat_PatrolM21, VisualFamily.CombatBoat)]
    [InlineData(TkbEntityTypes.Ugv_Gun, VisualFamily.Ugv)]
    [InlineData(TkbEntityTypes.Ugv_Kamikaze, VisualFamily.Ugv)]
    [InlineData(TkbEntityTypes.Facility_DroneTeamPost, VisualFamily.DroneTeamPost)]
    [InlineData(TkbEntityTypes.Station_Hospital, VisualFamily.StationPost)]   // ⭐ CE-13294
    [InlineData(TkbEntityTypes.Station_News, VisualFamily.StationPost)]
    public void CE3781_TheNewTypes_MapToTheirFamily_AndTheirKitIsDrawn(long type, VisualFamily expected)
    {
        var t = BuiltIn().GetByType(type);
        Assert.Equal(expected, VisualFamilies.Of(t));
        Assert.NotEmpty(ShapeKits.For(expected).Parts);
        var look = EntityBodyLayer3D.Resolve(t);
        foreach (var p in ShapeKits.For(expected).Parts)   // every part inside the type's box (a fraction in −½…½ across and 0…1 up)
        {
            Assert.InRange(MathF.Abs(p.Centre.X) + p.Extent.X / 2f, 0f, 0.5001f);
            Assert.InRange(MathF.Abs(p.Centre.Y) + p.Extent.Y / 2f, 0f, 0.5001f);
            Assert.InRange(p.Centre.Z - p.Extent.Z / 2f, -0.0001f, 1f);
            Assert.InRange(p.Centre.Z + p.Extent.Z / 2f, 0f, 1.0001f);
        }
        Assert.True(look.Size.X > 0f && look.Size.Z > 0f);
    }

    /// <summary>
    /// ⭐ CE-3781 / CE-3751 (NOTE_Backend_To_Ui_Boat_Kits) — the landing craft's kit is an OPEN hull with its engine and fuel inside: the names match the parts, every part lies in the TKB's box,
    /// the well (12.1 × 4.6 m, 1.6 m of gunwale over the deck at frameZ 0.27 — <c>assets/buildings/lcm-well.building.json</c>) is EMPTY — no part enters its volume —, the engine sits aft in the house under the
    /// tower, the fuel between the bottom and the deck, and the bow ramp, posed from the type's shaped opening, stands up shut and lies forward of its hinge when down.
    /// </summary>
    [Fact]
    public void CE3781_TheLandingCraftKit_IsAnOpenHull_WithTheEngineAndFuelInside()
    {
        var db = BuiltIn();
        var lcm = db.GetByType(TkbEntityTypes.Boat_LandingCraft);
        var size = EntityBodyLayer3D.Resolve(lcm).Size;
        Assert.Equal(new Vector3(BoatKits.LcL, BoatKits.LcW, BoatKits.LcH), size);   // the kit's frame is the TKB's box: keel to the tower's top
        var parts = ShapeKits.For(VisualFamily.LandingCraft).Parts;
        Assert.Equal(BoatKits.LandingCraftPartNames.Length, parts.Length);

        // the parts in BODY metres: x forward, y left, z above the water line (the box bottom is the keel, 1.45 m under it)
        (Vector3 Min, Vector3 Max) Box(string name)
        {
            var p = parts[Array.IndexOf(BoatKits.LandingCraftPartNames, name)];
            var c = new Vector3(p.Centre.X * size.X, p.Centre.Y * size.Y, p.Centre.Z * size.Z - BoatKits.LcDraught);
            var h = p.Extent * size * 0.5f;
            return (c - h, c + h);
        }
        foreach (var n in BoatKits.LandingCraftPartNames)
        {
            var (min, max) = Box(n);
            Assert.True(min.X >= -size.X / 2f - 1e-3f && max.X <= size.X / 2f + 1e-3f && MathF.Max(-min.Y, max.Y) <= size.Y / 2f + 1e-3f
                        && min.Z >= -BoatKits.LcDraught - 1e-3f && max.Z <= size.Z - BoatKits.LcDraught + 1e-3f, n + " is outside the craft's box");
        }

        // the well is open: no part enters its inside (x −4.3…7.3, y ±2.1, z 0.4…1.8 above the water — the deck's top is 0.27, the gunwale's 1.87)
        var wellMin = new Vector3(-4.3f, -2.1f, 0.4f);
        var wellMax = new Vector3(7.3f, 2.1f, 1.8f);
        foreach (var n in BoatKits.LandingCraftPartNames)
        {
            var (min, max) = Box(n);
            bool inside = min.X < wellMax.X && max.X > wellMin.X && min.Y < wellMax.Y && max.Y > wellMin.Y && min.Z < wellMax.Z && max.Z > wellMin.Z;
            Assert.False(inside, n + " fills the well (the men stand in it)");
        }
        var deck = Box("WellDeck");
        Assert.InRange(deck.Max.Z, 0.269f, 0.271f);   // men stand on the layout's frameZ 0.27
        var side = Box("SideLeft");
        Assert.InRange(side.Max.Z - deck.Max.Z, 1.59f, 1.61f);   // the 1.6 m gunwale

        // the engine: aft, in the house under the tower; the fuel: under the well's deck, over the bottom
        var engine = Box("Engine"); var house = Box("AftRoof"); var tower = Box("TowerRoof");
        Assert.True(engine.Max.X < -4.6f && engine.Min.X > -8.05f && engine.Max.Z < house.Max.Z, "the engine is aft, under the house's roof");
        Assert.True(tower.Max.X < engine.Max.X + 1.5f && tower.Max.Z > house.Max.Z, "the coxswain's tower stands over the engine house");
        foreach (var f in new[] { "FuelLeft", "FuelRight" })
        {
            var fuel = Box(f);
            Assert.True(fuel.Min.Z > Box("Bottom").Max.Z && fuel.Max.Z < deck.Min.Z && fuel.Min.X > -4.6f && fuel.Max.X < 7.54f, f + " lies under the well's deck, over the bottom");
        }

        // the ramp: the type's shaped opening — shut it stands up from the hinge, down it lies ahead of it
        var o = Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(lcm).Single(x => x.Kind == OpeningKind.Ramp);
        var panel = Hrot.Look.Vehicles.VehicleSockets.ShapedRamp(new Vector3(o.HingeX, o.HingeY, o.HingeZ), o.WidthM, o.LengthM, o.DownDegrees);
        var shut = panel.Hinge + panel.AcrossAt(0f);
        var down = panel.Hinge + panel.AcrossAt(1f);
        Assert.True(MathF.Abs(shut.X - o.HingeX) < 1e-3f && MathF.Abs(shut.Z - (o.HingeZ + o.LengthM)) < 1e-3f, "shut, the ramp stands up at the bow");
        Assert.True(down.X > o.HingeX + o.LengthM * 0.99f && MathF.Abs(down.Z - o.HingeZ) < 0.3f, "down, it lies ahead of the hinge");
    }

    /// <summary>
    /// ⭐ CE-6564 — the CB90 is drawn with a turret kit of its own (the Swift keeps the plain one): placed from its TKB <c>TurretDto</c>, its barrels turn with the turret's
    /// azimuth about the TKB's pivot, the hull does not move; its parts are named (≤ 16, Engine / Fuel / Magazine inside the hull).
    /// 🔴 Red-proof: the turret split of <c>VisualFamilies.Of</c> dropped (CB90 = PatrolCraft) ⇒ no turret part.
    /// </summary>
    [Fact]
    public void CE6564_TheCB90sTurret_TurnsAboutItsTkbPivot_TheSwiftHasNone()
    {
        var db = BuiltIn();
        var cb = db.GetByType(TkbEntityTypes.Boat_Cb90)!;
        var look = EntityBodyLayer3D.Resolve(cb);
        var kit = EntityBodyLayer3D.KitOf(look);
        Assert.True(kit.IsArticulated, "the CB90's kit has no turret");
        Assert.False(EntityBodyLayer3D.KitOf(EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Boat_Swift))).IsArticulated, "the Swift has no turret");

        var names = BoatKits.CombatBoatPartNames;
        Assert.Equal(names.Length, BoatKits.CombatBoat.Parts.Length);
        Assert.Equal(names.Length, names.Distinct().Count());
        Assert.True(names.Length <= Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts);
        KitPart Named(KitPart[] parts, string n) => parts[Array.IndexOf(names, n)];
        var hull = Named(BoatKits.CombatBoat.Parts, "Hull");
        foreach (var n in new[] { "Engine", "Fuel", "Magazine" })
        {
            var p = Named(BoatKits.CombatBoat.Parts, n);
            Assert.True(MathF.Abs(p.Centre.X - hull.Centre.X) + p.Extent.X / 2f <= hull.Extent.X / 2f && MathF.Abs(p.Centre.Z - hull.Centre.Z) + p.Extent.Z / 2f <= hull.Extent.Z / 2f, n + " not inside the hull");
        }

        var (parts, pivots) = KitFromTkb.For(kit, cb, look.Size);
        var turret = cb.GetDescriptor<Fdp.Toolkit.Tkb.Domain.TurretSuiteDto>()!.Turrets[0];
        var g = look.Geometry!;
        var kitToBody = Matrix4x4.CreateTranslation(g.BodyCentreX, g.BodyCentreY, g.BodyCentreZ - look.Size.Z / 2f);
        Vector3 At(int i, float az) => Vector3.Transform(Vector3.Zero, parts[i].BodyTransform(look.Size, pivots, new ArticulationPose(az, 0f)) * kitToBody);
        int barrel = Array.IndexOf(names, "BarrelLeft"), body = Array.IndexOf(names, "Hull");
        var ahead = At(barrel, 0f);
        var port = At(barrel, MathF.PI / 2f);   // turned 90° left
        Assert.True(ahead.X > turret.PivotX + 1f, $"forward: {ahead}");
        Assert.True(port.Y > turret.PivotY + 1f && MathF.Abs(port.X - turret.PivotX) < 0.3f, $"turned left about the pivot: {port}");
        Assert.Equal(At(body, 0f), At(body, MathF.PI / 2f));
        // the barrel's tip is the TKB's muzzle (trunnion + 2.79 m), within a few centimetres
        var tip = Vector3.Transform(new Vector3(0.5f, 0f, 0f), parts[barrel].BodyTransform(look.Size, pivots, ArticulationPose.Neutral) * kitToBody);
        Assert.InRange(tip.X - (turret.PivotX + turret.TrunnionX), 2.7f, 2.9f);
    }

    /// <summary>
    /// ⭐ CE-3751 / CE-3756 / CE-3764 (NOTE_Coordinator_To_Ui_Boat_And_Bus_Kits_Decided — ui authors the part kits; a ship keeps at most 16 parts) — the patrol craft, the bus and
    /// the box truck name every part, and their ENGINE / FUEL (and the boat's MAGAZINE) lie inside the hull, the body or the type's box, where a round that gets in strikes them.
    /// </summary>
    [Fact]
    public void CE3751_ThePatrolCraftBusAndTruckKits_NameTheirParts_WithTheEngineFuelAndMagazineInside()
    {
        static bool Inside(KitPart inner, KitPart outer)
        {
            var a0 = inner.Centre - inner.Extent / 2f; var a1 = inner.Centre + inner.Extent / 2f;
            var b0 = outer.Centre - outer.Extent / 2f; var b1 = outer.Centre + outer.Extent / 2f;
            return a0.X >= b0.X && a0.Y >= b0.Y && a0.Z >= b0.Z && a1.X <= b1.X && a1.Y <= b1.Y && a1.Z <= b1.Z;
        }
        static KitPart Named(ShapeKit kit, string[] names, string name) => kit.Parts[Array.IndexOf(names, name)];

        // the patrol craft: ≤ 16 parts (PartDamage.MaxParts — CE-3764 A), the compartments enclosed by the hull
        var boat = BoatKits.PatrolCraft; var bn = BoatKits.PatrolCraftPartNames;
        Assert.Equal(bn.Length, boat.Parts.Length);
        Assert.True(boat.Parts.Length <= Fdp.Toolkit.Physics.BodyParts.PartDamage.MaxParts, $"{boat.Parts.Length} parts — a ship groups its compartments into at most 16");
        Assert.Equal(bn.Length, bn.Distinct().Count());
        foreach (var n in new[] { "Engine", "Fuel", "Magazine" })
            Assert.True(Inside(Named(boat, bn, n), Named(boat, bn, "Hull")), n + " is not inside the patrol craft's hull");
        Assert.True(Named(boat, bn, "Engine").Centre.X < 0f, "the engine room is aft");

        // the bus and the box truck: every part named (the wheels after the body); the engine and fuel inside the type's box
        foreach (var (kit, names, shell) in new[] { (CarKits.Bus, CarKits.BusPartNames, "Body"), (CarKits.BoxTruck, CarKits.BoxTruckPartNames, "Cab") })
        {
            Assert.Equal(names.Length, kit.Parts.Length);
            Assert.Equal(names.Length, names.Distinct().Count());
            for (int i = 0; i < names.Length; i++)
                if (names[i].StartsWith("Spoke")) Assert.Equal(PartRole.WheelSpoke, kit.Parts[i].Role);
                else if (names[i].StartsWith("Wheel")) Assert.Equal(PartShape.Cylinder, kit.Parts[i].Shape);
            var engine = Named(kit, names, "Engine"); var fuel = Named(kit, names, "Fuel");
            Assert.True(Inside(engine, Named(kit, names, shell)), "the engine is not inside the " + shell);
            Assert.True(MathF.Abs(fuel.Centre.X) + fuel.Extent.X / 2f <= 0.5f && MathF.Abs(fuel.Centre.Y) + fuel.Extent.Y / 2f <= 0.5f && fuel.Centre.Z - fuel.Extent.Z / 2f >= 0f,
                "the fuel tank is outside the type's box");
        }
        Assert.True(Inside(Named(CarKits.Bus, CarKits.BusPartNames, "Fuel"), Named(CarKits.Bus, CarKits.BusPartNames, "Body")), "the bus's tank is not inside its body");
    }

    [Theory]
    [InlineData(TkbEntityTypes.Tank_M1Abrams, VisualFamily.Tank)]
    [InlineData(TkbEntityTypes.Tank_T72, VisualFamily.Tank)]
    [InlineData(TkbEntityTypes.IFV_Bradley, VisualFamily.Afv)]
    [InlineData(TkbEntityTypes.Urban_MilitaryApc, VisualFamily.Afv)]
    [InlineData(TkbEntityTypes.Truck_HMMWV, VisualFamily.WheeledUtility)]
    [InlineData(TkbEntityTypes.Urban_CivilianCar, VisualFamily.WheeledCar)]
    [InlineData(TkbEntityTypes.Infantry_Rifleman, VisualFamily.Person)]
    [InlineData(TkbEntityTypes.Civilian_AdultMale, VisualFamily.Person)]
    [InlineData(TkbEntityTypes.Unit_TankPlatoon, VisualFamily.Unit)]
    public void S1_BuiltInTypes_MapToTheirKit(long type, VisualFamily expected)
        => Assert.Equal(expected, VisualFamilies.Of(BuiltIn().GetByType(type)));

    [Fact]
    public void S1_ASoldierCarriesARifle_ACivilianDoesNot()
    {
        var db = BuiltIn();
        Assert.True(EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Infantry_Rifleman)).Soldier);
        Assert.False(EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Civilian_AdultMale)).Soldier);
        Assert.Equal(BlockFigure.Parts(StanceId.Standing, false).Length + 1, BlockFigure.Parts(StanceId.Standing, true).Length);
    }

    private static float Top(KitPart[] parts, Vector3 size) => parts.Max(p => Vector3.Transform(Vector3.Zero, p.BodyTransform(size)).Z
                                                                           + p.Extent.Z * size.Z / 2f);

    [Fact]
    public void S1_TheThreeStances_AreThreeHeights()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        float standing = Top(BlockFigure.Parts(StanceId.Standing, true), size);
        float crouched = Top(BlockFigure.Parts(StanceId.Crouched, true), size);
        float prone = Top(BlockFigure.Parts(StanceId.Prone, true), size);
        Assert.InRange(standing, 1.65f, 1.85f);
        Assert.InRange(crouched, 1.0f, 1.35f);
        Assert.InRange(prone, 0.2f, 0.45f);
    }

    [Theory]
    [InlineData(VisualFamily.Tank)]
    [InlineData(VisualFamily.Afv)]
    [InlineData(VisualFamily.WheeledCar)]
    [InlineData(VisualFamily.WheeledUtility)]
    [InlineData(VisualFamily.Helicopter)]
    [InlineData(VisualFamily.Jet)]
    [InlineData(VisualFamily.CargoPlane)]
    public void S1_EveryVehiclePart_SitsInsideTheTypesBox_AndTheKitStandsOnTheGround(VisualFamily family)
    {
        var size = ShapeKits.DefaultSize(family);
        float lowest = float.MaxValue;
        foreach (var part in ShapeKits.For(family).Parts)
        {
            var m = part.BodyTransform(size);
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -0.5f : 0.5f, part.Shape != PartShape.Box ? ((i & 4) == 0 ? 0f : 1f) : ((i & 4) == 0 ? -0.5f : 0.5f));
                var p = Vector3.Transform(corner, m);
                Assert.InRange(p.X, -size.X * 0.75f, size.X * 0.75f);   // a barrel may overhang the hull
                Assert.InRange(p.Y, -size.Y * 0.55f, size.Y * 0.55f);
                Assert.InRange(p.Z, -0.05f, size.Z * 1.02f);
                lowest = MathF.Min(lowest, p.Z);
            }
        }
        Assert.InRange(lowest, -0.05f, 0.05f);
    }

    [Fact]
    public void S1_TheTankBarrel_PointsForward()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Tank);
        var barrel = ShapeKits.Tank.Parts.Single(p => p.Shape == PartShape.Cylinder);
        var m = barrel.BodyTransform(size);
        var a = Vector3.Transform(new Vector3(0, 0, 0), m);
        var b = Vector3.Transform(new Vector3(0, 0, 1), m);
        Assert.True(MathF.Abs(b.X - a.X) > 3f && MathF.Abs(b.Y - a.Y) < 1e-3f && MathF.Abs(b.Z - a.Z) < 1e-3f, $"barrel axis {a} → {b}");
        Assert.True(MathF.Max(a.X, b.X) > size.X / 2f, "the barrel reaches past the hull front");
    }

    /// <summary>⭐ CE-2138 (C2) — the family switch exactly as it was before the class table: the oracle the sweep compares to.</summary>
    private static VisualFamily OldFamily(DISEntityType d)
    {
        if (d.Kind == 3) return VisualFamily.Person;
        if (d.Kind == 1 && d.Domain == 1)
            return d.Category switch
            {
                1 => VisualFamily.Tank, 2 => VisualFamily.Afv, 81 or 82 or 83 => VisualFamily.WheeledCar,   // ⭐ CE-11042 — the bus and the cargo truck draw as wheeled cars, on purpose
               
                3 or 6 or 7 => VisualFamily.WheeledUtility,
                4 => VisualFamily.SpArtillery, 5 or 10 or 42 or 43 => VisualFamily.WeaponSystem,   // ⭐ CE-1087 / CE-1089 — deliberately moved off Unknown; ⭐ R-1067 — the weapon systems are SISO 42 / 43 now (50 is SISO's Unmanned: Unknown)
                28 => VisualFamily.AirDefenceVehicle,   // ⭐ CE-4618 — the radar SAM truck's class (1.1.*.28), deliberately new
                80 => VisualFamily.Motorcycle,   // ⭐ CE-4621 — the motorcycle's class (1.1.*.80), deliberately new
                _ => VisualFamily.Unknown,
            };
        if (d.Kind == 1 && d.Domain == 2)
            return d.Category switch
            {
                20 => VisualFamily.AttackHelicopter,   // ⭐ CE-1103 — the attack helicopter has its own kit now
                >= 21 and <= 25 => VisualFamily.Helicopter,
                2 => VisualFamily.AttackJet,   // ⭐ CE-1092 — the attack plane has its own kit now
                1 or 6 or 7 or 40 or 47 or 50 => VisualFamily.Jet,
                3 or 4 or 5 or 8 or 57 => VisualFamily.CargoPlane,
                _ => VisualFamily.Unknown,
            };
        return VisualFamily.Unknown;
    }

    /// <summary>⭐ CE-2138 (C2) — <c>VisualFamilies.Of</c> rebuilt on the class table keeps the family of EVERY Kind × Domain ×
    /// Category (countries and subcategories too), not just the built-in types.</summary>
    [Fact]
    public void CE2138_TheClassTable_KeepsEveryFamily_AcrossTheWholeDisSpace()
    {
        var moved = new List<string>();
        foreach (byte kind in new byte[] { 0, 1, 2, 3, 4, 9, 10, 12 })
            for (int domain = 0; domain <= 6; domain++)
                for (int category = 0; category <= 255; category++)
                    foreach (ushort country in new ushort[] { 0, 222, 225 })
                    {
                        var d = new DISEntityType { Kind = kind, Domain = (byte)domain, Category = (byte)category, Country = country, Subcategory = 3 };
                        if (VisualFamilies.IsAnimal(VisualFamilies.Of(d))) continue;   // ⭐ CE-4623 — Kind 3 categories 200-208 are the ANIMALS now (AnimalModelRail), no longer the man the old switch fell up to
                        var now = VisualFamilies.Of(new TkbTemplate("sweep", 9999) { DisType = d });
                        if (now == VisualFamily.BridgeLayer && d.Kind == 1 && d.Domain == 1 && d.Category == 9) continue;   // ⭐ CE-6502 — 1.1.*.9.3 is the assault bridge layer's own family now, on purpose
                        if (now == VisualFamily.Ugv && d.Kind == 1 && d.Domain == 1 && d.Category == 50) continue;   // ⭐ CE-3781 — the combat robots (1.1.*.50) have their own family now, on purpose
                        if (now is VisualFamily.PatrolCraft or VisualFamily.CombatBoat or VisualFamily.LandingCraft or VisualFamily.Motorboat or VisualFamily.AssaultRhib or VisualFamily.SmallShip && d.Kind == 1 && d.Domain == 3 && d.Category is 7 or 11 or 84 or 18 or 16 or 1 or 65 or 101) continue;   // ⭐ CE-3781 — the boats (1.3.*.7 / .11 / .84) and the raid's (.18 the Assault RHIB, .16 the small ship — CE-6579), likewise
                        if ((now == VisualFamily.SmallShip && d.Category == 6 || now == VisualFamily.Motorboat && d.Category == 50) && d.Kind == 1 && d.Domain == 3) continue;   // ⭐ CE-13187 — the frigates (1.3.*.6) and the strike USVs (1.3.*.50), the nearest families, on purpose
                        if (now == VisualFamily.SmallShip && d.Kind == 1 && d.Domain == 3 && d.Category == 80) continue;   // ⭐ CE-5121 — the passenger vessels (1.3.*.80), the nearest family, on purpose
                        if (now == VisualFamily.SmallShip && d.Kind == 1 && d.Domain == 3 && d.Category is 81 or 82) continue;   // ⭐ CE-3908 — the feeder (1.3.*.81) and the tankers (1.3.*.82), the nearest family, on purpose
                        if (now == VisualFamily.SmallShip && d.Kind == 1 && d.Domain == 4 && d.Category == 5) continue;   // ⭐ CE-18074 — the submarine (1.4.*.5), the nearest hull, on purpose
                        if (now == VisualFamily.Jet && d.Kind == 1 && d.Domain == 2 && d.Category == 85) continue;   // ⭐ CE-3816 — the civil light aircraft (SISO air 85, the Cessna) are drawn as the nearest family, on purpose
                        if (now != OldFamily(d)) moved.Add($"{d}: {OldFamily(d)} -> {now}");
                    }
        Assert.True(moved.Count == 0, string.Join(", ", moved.Take(20)));
    }

    /// <summary>⭐ CE-2138 — every class a family or a 2-D avatar is keyed on exists in the table (a rename cannot silently
    /// turn a family into Unknown).</summary>
    [Fact]
    public void CE2138_EveryClassAFamilyOrAvatarNames_IsInTheTable()
    {
        foreach (var name in VisualFamilies.FamilyOfClass.Keys.Concat(Hrot.Presentation.Map.EntityClassShapeLibrary.ProfileOfClass.Keys))
            Assert.True(EntityClassTable.Default.Find(name) is not null, $"no class '{name}'");
    }

    /// <summary>⭐ CE-2127 — the 2-D avatar reads Category from bits 24–31: a helicopter is rotary-wing, a jet / trainer / UAV /
    /// airliner fixed-wing. 🔴 Before, Category came from Country's high byte (0 for US/RU), so every aircraft drew fixed-wing.</summary>
    [Theory]
    [InlineData(21, GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.RotaryWing)]
    [InlineData(25, GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.RotaryWing)]
    [InlineData(1, GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.FixedWing)]
    [InlineData(40, GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.FixedWing)]
    [InlineData(50, GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.FixedWing)]
    [InlineData(57, GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.FixedWing)]
    public void CE2127_TheAvatar_ReadsTheRealCategory(byte category, string expected)
    {
        var dis = new DISEntityType { Kind = 1, Domain = 2, Country = 225, Category = category }.Value;
        Assert.Equal(expected, new GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary().GetShape(null, dis).Name);
        Assert.Equal(expected, new Hrot.Presentation.Map.EntityClassShapeLibrary().GetShape(null, dis).Name);
    }

    /// <summary>
    /// ⭐ <c>CE-3148</c> — 🔒 user: <i>"all entities in the duel scenario are rendered as pink boxes."</i> Every static obstacle states its DIS
    /// type: the parked car is a car (1.1.0.81 ⇒ the ground-vehicle avatar, the WheeledCar 3-D family), the sandbag wall, concrete block
    /// and crate are cultural features (5.1 ⇒ their footprint outline) — none is the magenta unknown-type box any more; and a 2-D avatar
    /// is sized from the obstacle's own footprint (<c>ObstacleShape</c>), not the renderer's 5 × 2.5 m default.
    /// </summary>
    [Fact]
    public void CE3148_EveryObstacle_HasADisType_TheCarDrawsAsACar_TheRestAsTheirFootprint_AtTheirSize()
    {
        var db = new TkbDatabase();
        NedTkbCatalog.RegisterObstacles(db);
        var shapes = new Hrot.Presentation.Map.EntityClassShapeLibrary();
        var car = db.GetByType(TkbEntityTypes.Obstacle_Car)!;
        Assert.Equal(GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.GroundVehicle, shapes.GetShape(null, car.DisType.Value).Name);
        Assert.Equal(VisualFamily.WheeledCar, VisualFamilies.Of(car));
        foreach (var type in new[] { TkbEntityTypes.Obstacle_SandbagWall, TkbEntityTypes.Obstacle_ConcreteBlock, TkbEntityTypes.Obstacle_Crate })
        {
            var t = db.GetByType(type)!;
            Assert.Equal(5, t.DisType.Kind);
            Assert.Equal(GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.CulturalFeature, shapes.GetShape(null, t.DisType.Value).Name);
            Assert.Null(t.GetDescriptor<TkbMasterDto>());   // not a picker entry (a sided unit) — the type only
        }

        using var world = new EntityRepository();
        world.RegisterComponent<ObstacleShape>();
        var e = world.CreateEntity();
        world.AddComponent(e, new ObstacleShape { Length = 3f, Width = 0.6f, Height = 1f });
        Hrot.ScenarioEditor.Gizmos.EntityPresentationGizmoShared.TryGetVehicleDimensions(world, e, out float length, out float width);
        Assert.Equal((3f, 0.6f), (length, width));
    }

    /// <summary>
    /// <summary>
    /// ⭐ CE-18063 — every boat and ship of the catalogue is drawn on the 2-D map at its TKB hull (they have no <c>VehicleParams</c>; a 191 m ferry drew 5 m long), and the placement
    /// ghost shows the same size. The click area is NOT the hull: a ship's would swallow the clicks on the men aboard. 🔴 Red-proof: either branch out ⇒ 0 or 5 m.
    /// </summary>
    [Fact]
    public void CE18063_EveryBoatIsDrawnAtItsHull_AndItsGhostToo()
    {
        var db = BuiltIn();
        using var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        world.SetSingletonManaged<ITkbDatabase>(db);
        var shapes = new Hrot.Presentation.Map.EntityClassShapeLibrary();
        int hulls = 0;
        foreach (var t in db.GetAll().Where(t => t.GetDescriptor<HullParamsDto>() is not null))
        {
            var body = t.GetDescriptor<BodyGeometryDto>()!;
            var e = world.CreateEntity();
            world.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = t.TkbType });
            world.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface });
            Hrot.ScenarioEditor.Gizmos.EntityPresentationGizmoShared.TryGetVehicleDimensions(world, e, out float length, out float width);
            Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.Dimensions(t, out float ghostLength, out float ghostWidth);
            Assert.Equal((t.Name, body.Length, body.Width), (t.Name, length, width));
            Assert.Equal((t.Name, body.Length, body.Width), (t.Name, ghostLength, ghostWidth));
            var outline = shapes.GetShape(null, t.DisType.Value);
            Assert.True(outline.Name == Hrot.Presentation.Map.EntityClassShapeLibrary.Vessel && outline.Elements.Count == 1, $"{t.Name}: drawn as '{outline.Name}'");
            Assert.True(Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.InteractionRadiusMetres(world, e) < 4f, $"{t.Name}: the click area stays small");
            hulls++;
        }
        Assert.True(hulls >= 5, $"{hulls} hull types");
    }

    /// ⭐ <c>CE-15025</c> (tutorial T80) — a ship, a boat and a transport plane are drawn on the 2-D map at their type's own hull, not at the 5 × 2.5 m default, and the placement ghost is the same
    /// size; a soldier and a rifleman's gun keep the default symbol, and the area that picks the ship stays small (men are placed on her deck).
    /// 🔴 Red-proof: drop the <c>HullDimensions</c> branch in <c>TryGetVehicleDimensions</c> ⇒ 0 (the renderer's default) ⇒ red.
    /// </summary>
    [Theory]
    [InlineData(TkbEntityTypes.Ship_Small, true)]
    [InlineData(TkbEntityTypes.Boat_Swift, true)]
    [InlineData(TkbEntityTypes.Cargo_C130, true)]
    [InlineData(TkbEntityTypes.Infantry_Grenadier, false)]
    public void CE15025_AShipIsDrawnAtHerHullsSize(long type, bool hull)
    {
        var db = BuiltIn();
        using var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        var e = world.CreateEntity();
        world.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
        Hrot.ScenarioEditor.Gizmos.EntityPresentationGizmoShared.TryGetVehicleDimensions(world, e, out float length, out float width);
        var body = db.GetByType(type)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>();
        Assert.Equal(hull ? (body!.Length, body.Width) : (0f, 0f), (length, width));
        if (!hull) return;
        if (type != TkbEntityTypes.Cargo_C130)   // … and as a vessel, not as the unknown type's magenta box
            Assert.Equal(Hrot.Presentation.Map.EntityClassShapeLibrary.Vessel, new Hrot.Presentation.Map.EntityClassShapeLibrary().GetShape(null, db.GetByType(type)!.DisType.Value).Name);
        Assert.True(length > 10f);
        Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.Dimensions(db.GetByType(type)!, out float ghostL, out float ghostW);
        Assert.Equal((length, width), (ghostL, ghostW));
        Assert.True(Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.InteractionRadiusMetres(world, e) < 4f);
    }

    /// <summary>
    /// ⭐ terrain's note (NOTE_Terrain_To_Ui_Obstacle_Drawing, CE-4656) — a baked CULTURAL-FEATURE obstacle (DIS kind 5: sandbags, block, crate,
    /// barrel, jersey barrier, guard booth, wreck) has ONE drawer, the terrain mesh's material box: the 3-D body layer draws nothing for it (the
    /// no-body look). The parked car (kind 1) stays a car the body layer draws (CE-4656 took it off the terrain side).
    /// </summary>
    [Fact]
    public void CE4656_ACulturalFeatureObstacle_IsDrawnByTheTerrainOnly_TheCarByTheBodyLayer()
    {
        var db = new TkbDatabase();
        NedTkbCatalog.RegisterObstacles(db);
        using var world = new EntityRepository();
        var layer = new EntityBodyLayer3D(() => world, () => db);
        var kinds = new List<string>();
        foreach (var type in TkbEntityTypes.Obstacles.Append(TkbEntityTypes.Obstacle_Wreck))
        {
            if (type == TkbEntityTypes.Obstacle_Car) continue;
            var family = layer.LookOf(type, db).Family;
            if (family != VisualFamily.Unit) kinds.Add($"{type}: {family}");
        }
        Assert.True(kinds.Count == 0, "drawn twice (a body over the terrain box): " + string.Join(", ", kinds));
        Assert.Equal(VisualFamily.WheeledCar, layer.LookOf(TkbEntityTypes.Obstacle_Car, db).Family);
    }

    /// <summary>⭐ CE-2138 — the class-table avatar picks what the (fixed) GizmoMap switch picks over the whole DIS space, and a
    /// named shape still wins.</summary>
    [Fact]
    public void CE2138_TheClassAvatar_AgreesWithTheDisSwitch_AcrossTheDisSpace()
    {
        var byClass = new Hrot.Presentation.Map.EntityClassShapeLibrary();
        var bySwitch = new GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary();
        var moved = new List<string>();
        foreach (byte kind in new byte[] { 0, 1, 2, 3, 4, 5, 9, 11 })   // ⭐ CE-3148 — 5, a cultural feature
            for (int domain = 0; domain <= 6; domain++)
                for (int category = 0; category <= 255; category++)
                {
                    var d = new DISEntityType { Kind = kind, Domain = (byte)domain, Category = (byte)category, Country = 225 };
                    if (VisualFamilies.IsAnimal(VisualFamilies.Of(d))) continue;   // ⭐ CE-4623 — an animal has its own outline now (AnimalModelRail), not the man's line the DIS switch gives Kind 3
                    if (kind == 1 && (domain is 3 or 4)) { Assert.Equal(Hrot.Presentation.Map.EntityClassShapeLibrary.Vessel, byClass.GetShape(null, d.Value).Name); continue; }   // ⭐ CE-18063 — a boat has its own outline; the DIS switch has none
                    string a = byClass.GetShape(null, d.Value).Name, b = bySwitch.GetShape(null, d.Value).Name;
                    // ⭐ SR-178 — the ONE deliberate difference: the class table's ScenarioMacro (5.0.*.90) has its own marker profile; GizmoMap's
                    //   DIS switch (the non-HROT hosts' fallback) cannot know an HROT class and keeps the cultural-feature footprint.
                    // ⭐ CE-15025 — a vessel (1.3, 1.4) has her own hull outline; the switch knows none and answers its fallback box.
                    if (kind == 1 && domain is (3 or 4) && a == Hrot.Presentation.Map.EntityClassShapeLibrary.Vessel && b == GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.Fallback) continue;
                    if (a != b && !(kind == 5 && category == 90 && a == GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.ScenarioMacro))
                        moved.Add($"{d}: {b} -> {a}");
                }
        Assert.True(moved.Count == 0, string.Join(", ", moved.Take(20)));
        Assert.Equal(GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.Humanoid,
                     byClass.GetShape(GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.Humanoid, 0).Name);
    }

    /// <summary>⭐ CE-2139 (C3) — a unit is a unit by its DIS Kind: family Unit (no body), no 2-D avatar, in the ground-units map
    /// layer but no longer in "vehicles" (it was, as 1.1.225); a composite with a PLATFORM DIS type is no longer special.</summary>
    [Fact]
    public void CE2139_AUnit_IsAUnitByItsDisKind_NoBodyNoAvatar_NotAVehicle()
    {
        var squad = BuiltIn().GetByType(TkbEntityTypes.Unit_InfantrySquad)!;
        Assert.Equal(VisualFamily.Unit, VisualFamilies.Of(squad));
        Assert.Equal(VisualFamily.Unit, VisualFamilies.Of(UnitDis.Land(UnitArm.Artillery, UnitEchelon.Battalion, 78)));
        Assert.Equal(GizmoMap.Presentation.Shapes.DefaultEntityShapeLibrary.Fallback,
                     new Hrot.Presentation.Map.EntityClassShapeLibrary().GetShape(null, squad.DisType.Value).Name);

        bool In(string layer) => Hrot.Presentation.Map.MapLayerRegistry.All.Single(l => l.Name == layer).IsMember(default, squad.DisType, null!);
        Assert.True(In("units_ground"));     // the DIS-only layers; the others read components
        Assert.False(In("vehicles"));

        var platformComposite = new TkbTemplate("old", 9998) { DisType = new DISEntityType { Kind = 1, Domain = 1, Country = 225 } };
        platformComposite.AddDescriptor(new TkbCompositionDef());
        Assert.Equal(VisualFamily.Unknown, VisualFamilies.Of(platformComposite));   // the DIS type decides, not the composition
    }

    /// <summary>⭐ <c>CE-3213</c> (backend, cross-lane) — the units layers hold UNITS only (platforms, life forms, composites): an anti-air round (munition domain
    /// 1) is not a ground unit, an anti-armour round (domain 2) not an air unit, a flare (expendable, air) neither; a tank and a helicopter
    /// are. 🔴 Red-proof: before, the layers keyed on the domain alone.</summary>
    [Fact]
    public void CE3213_TheUnitsLayers_HoldUnits_NotRoundsOrDecoys()
    {
        bool In(string layer, DISEntityType dis) => Hrot.Presentation.Map.MapLayerRegistry.All.Single(l => l.Name == layer).IsMember(default, dis, null!);
        Assert.False(In("units_ground", new DISEntityType { Kind = 2, Domain = 1, Country = 225, Category = 1, Subcategory = 15 }));   // Stinger
        Assert.False(In("units_air", new DISEntityType { Kind = 2, Domain = 2, Country = 225, Category = 1, Subcategory = 8 }));      // Javelin
        Assert.False(In("units_air", new DISEntityType { Kind = 8, Domain = 2, Category = 2 }));                                     // a flare
        Assert.True(In("units_ground", new DISEntityType { Kind = 1, Domain = 1, Country = 225, Category = 1 }));                    // a tank
        Assert.True(In("units_ground", new DISEntityType { Kind = 3, Domain = 1, Country = 225, Category = DisCodes.LifeFormCategory.Army }));                    // a soldier
        Assert.True(In("units_air", new DISEntityType { Kind = 1, Domain = 2, Country = 225, Category = 20 }));                      // a helicopter
    }

    /// <summary>⭐ <c>CE-1058</c> — the 3-D map: a passenger inside an ENCLOSED vehicle has no body box (so nothing to pick, no
    /// selection cube — and the body loop skips it by the same rule); an exposed rider keeps its box, carried at the vehicle.</summary>
    [Fact]
    public void CE1058_AnEnclosedPassenger_HasNoBody_AnExposedRiderHasOne()
    {
        var world = new EntityRepository();
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        var db = BuiltIn();
        Entity Soldier(byte exposed, bool aboard)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new SimTransform { Position = new Vector3(5f, 5f, 0f), Rotation = Quaternion.Identity });
            world.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            if (aboard) world.AddComponent(e, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { Exposed = exposed });
            return e;
        }
        var layer = new EntityBodyLayer3D(() => world, () => db);
        Assert.True(layer.TryGetBox(world, Soldier(0, aboard: false), db, out _, out _, out _));
        Assert.False(layer.TryGetBox(world, Soldier(0, aboard: true), db, out _, out _, out _));    // inside an APC
        Assert.True(layer.TryGetBox(world, Soldier(1, aboard: true), db, out _, out _, out _));     // on a motorcycle
    }

    // ── ⭐ CE-1081 … CE-1084 (docs/DESIGN_Map_3D_Mode.md §6m) — the carried, the dragged, the wounded, the seated, the jump down ──

    private static (EntityRepository World, ITkbDatabase Db) HeldWorld()
    {
        var world = new EntityRepository();
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        world.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
        return (world, BuiltIn());
    }

    private static Entity Man(EntityRepository world, Vector3 at, float health = 100f, long type = TkbEntityTypes.Infantry_Rifleman)
    {
        var e = world.CreateEntity();
        world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
        world.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
        world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
        world.AddComponent(e, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, WoundedSpeedFactor = 0.6f });
        return e;
    }

    private static Entity Carries(EntityRepository world, Entity carrier, Entity casualty, Fdp.Toolkit.Behavior.Components.CarryMode mode)
    {
        world.AddComponent(carrier, new Fdp.Toolkit.Behavior.Components.PersonCarrier { CarrySpeedFactor = 0.5f, DragSpeedFactor = 0.3f, DragBehindMetres = 1f });
        var list = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 };
        list.Passengers[0] = casualty;   // ⭐ CE-1085 — as the sim lists him (the classifier reads WHO is in the seat, not the count)
        list.SetMode(0, mode);
        world.AddComponent(carrier, list);
        world.AddComponent(casualty, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = carrier, Exposed = 1, Mode = mode });
        return casualty;
    }

    /// <summary>
    /// ⭐⭐ CE-1164 (civilian U-3, docs/DESIGN_Civilians_And_Crowd_Control.md §8 U3-a/c) — a man KNOCKED DOWN by a non-lethal hit (the stored
    /// <c>EffectState</c>, CE-3219) lies like a man down at FULL health, and stands again when the effect runs out; the 2-D line says what
    /// runs (DOWN · STUNNED · GASSED), and nothing once it is over.
    /// </summary>
    [Fact]
    public void CE1164_AKnockedDownMan_LiesDown_UntilItRunsOut_AndThe2DLineSaysWhatRuns()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });
            var man = Man(world, new Vector3(0f, 0f, 0f));
            Assert.Equal(CarriageKind.Free, Carriage.Of(world, man, db).Kind);
            Assert.Null(Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Text(world, man));

            world.AddComponent(man, new Fdp.Toolkit.Combat.EffectState { KnockedDownUntil = (SimInstant)14.0, IrritatedUntil = (SimInstant)30.0 });
            Assert.Equal(CarriageKind.Downed, Carriage.Of(world, man, db).Kind);   // at full health
            Assert.Equal("DOWN · GASSED", Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Text(world, man));

            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 20.0 });       // the knock-down is over, the gas is not
            Assert.Equal(CarriageKind.Free, Carriage.Of(world, man, db).Kind);
            Assert.Equal("GASSED", Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Text(world, man));

            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 40.0 });
            Assert.Null(Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Text(world, man));
        }
    }

    /// <summary>
    /// ⭐ CE-1170 (docs/DESIGN_People_Display.md §5 U9) — AIMED AT A PERSON: a line from his weapon (his shoulder, a rifleman's type has no
    /// muzzle data) to the target's chest; none when he only holds it ready, none at a vehicle, none at a dead man. On UnitDetails (off by
    /// default). ✅ Red-proof: the person check removed ⇒ the vehicle case draws.
    /// </summary>
    [Fact]
    public void CE1170_AimedAtAPerson_ALineFromHisShoulderToTheTargetsChest_OnlyThen()
    {
        var (world, _) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            if (!world.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>()) world.RegisterComponent<CarKinem.Core.VehicleParams>();
            var shooter = Man(world, new Vector3(0f, 0f, 2f));
            var target = Man(world, new Vector3(10f, 0f, 2f));
            world.AddComponent(target, new CarKinem.Core.VehicleParams { Class = CarKinem.Core.VehicleClass.Pedestrian });
            var car = world.CreateEntity();
            world.AddComponent(car, new SimTransform { Position = new Vector3(0f, 10f, 2f), Rotation = Quaternion.Identity });
            world.AddComponent(car, new CarKinem.Core.VehicleParams { Class = CarKinem.Core.VehicleClass.PersonalCar });
            var posture = new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready, Target = target };
            world.AddComponent(shooter, posture);
            Assert.False(Hrot.Common.Diagnostics.Gizmos.AimLineGizmo.Of(world, shooter, out _, out _));   // ready, not aimed

            world.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponPosture>(shooter).Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed;
            Assert.True(Hrot.Common.Diagnostics.Gizmos.AimLineGizmo.Of(world, shooter, out var from, out var to));
            Assert.Equal(new Vector3(10f, 0f, 2f + Hrot.Common.Diagnostics.Gizmos.AimLineGizmo.ChestZ), to);
            Assert.Equal(2f + Hrot.Common.Diagnostics.Gizmos.AimLineGizmo.ShoulderZ, from.Z, 3);
            Assert.True(from.X > 0.4f && from.X < 0.6f, $"half a metre toward him: {from}");

            world.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponPosture>(shooter).Target = car;
            Assert.False(Hrot.Common.Diagnostics.Gizmos.AimLineGizmo.Of(world, shooter, out _, out _));   // a vehicle: the posture shows it

            world.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponPosture>(shooter).Target = target;
            world.DestroyEntity(target);
            Assert.False(Hrot.Common.Diagnostics.Gizmos.AimLineGizmo.Of(world, shooter, out _, out _));
        }
    }

    /// <summary>
    /// ⭐⭐ CE-1081 … CE-1083 — ONE classifier says how a man is held, from what every map host already has: the embarked tag (carried /
    /// dragged by a person carrier, seated in an exposed seat with a place), the carrier's own list (he carries / drags), and the injury
    /// state off the replicated health (wounded — combinable; incapacitated — down). An ENCLOSED seat, or an open one with no place, is
    /// no carriage of its own (the old rule draws or hides him).
    /// </summary>
    [Fact]
    public void CE1081_TheCarriage_SaysHowAManIsHeld()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            var bearer = Man(world, new Vector3(0f, 0f, 0f));
            var carried = Carries(world, bearer, Man(world, Vector3.Zero, health: 20f), Fdp.Toolkit.Behavior.Components.CarryMode.Carried);
            Assert.Equal((CarriageKind.Carried, bearer), (Carriage.Of(world, carried, db).Kind, Carriage.Of(world, carried, db).Holder));
            Assert.Equal(CarriageKind.Carrying, Carriage.Of(world, bearer, db).Kind);

            var puller = Man(world, new Vector3(10f, 0f, 0f), health: 50f);   // a WOUNDED man can still drag
            var dragged = Carries(world, puller, Man(world, Vector3.Zero, health: 20f), Fdp.Toolkit.Behavior.Components.CarryMode.Dragged);
            Assert.Equal(CarriageKind.Dragged, Carriage.Of(world, dragged, db).Kind);
            Assert.Equal(new FigureCarriage(CarriageKind.Dragging, Wounded: true), Carriage.Of(world, puller, db));

            var heli = Man(world, new Vector3(50f, 0f, 1.75f), type: TkbEntityTypes.Heli_UH60_DoorsOff);
            var rider = Man(world, Vector3.Zero);
            world.AddComponent(rider, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = heli, Exposed = 1, Seat = 5 });
            var seated = Carriage.Of(world, rider, db);
            Assert.Equal(CarriageKind.Seated, seated.Kind);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.SeatPose.SitLegsOut, seated.Seat!.Pose);
            Assert.True(seated.Seat.Y < 0f, "seat 5 is in the RIGHT door");

            var inside = Man(world, Vector3.Zero);
            world.AddComponent(inside, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = heli, Exposed = 0, Seat = 1 });
            Assert.Equal(CarriageKind.Free, Carriage.Of(world, inside, db).Kind);

            Assert.Equal(new FigureCarriage(CarriageKind.Free, Wounded: true), Carriage.Of(world, Man(world, Vector3.Zero, health: 50f), db));
            Assert.Equal(CarriageKind.Downed, Carriage.Of(world, Man(world, Vector3.Zero, health: 20f), db).Kind);
            Assert.Equal(FigureCarriage.Free, Carriage.Of(world, Man(world, Vector3.Zero), db));
        }
    }

    // ── ⭐ CE-1085 … CE-1094 (docs/DESIGN_Map_3D_Mode.md §6n) — weapon systems, the drone, the attack plane ──

    private static Entity WeaponSystem(EntityRepository world, Vector3 at)
    {
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.WeaponSystemParams>()) world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Mountable>()) world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
        var w = world.CreateEntity();
        world.AddComponent(w, new SimTransform { Position = at, Rotation = Quaternion.Identity });
        world.AddComponent(w, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1 }); world.AddComponent(w, new Fdp.Toolkit.Combat.Mountable { Portable = 1 });
        return w;
    }

    /// <summary>
    /// ⭐⭐ CE-1085 (§6n N-3) — a soldier's casualty seat and his carry station are read APART: a weapon system in his list is the LOAD he
    /// carries, never a casualty. 📌 Red before: CE-1081 read seat 0's mode whenever the list was not empty, so a man with only a Javelin in
    /// his carry station (seat 1) was drawn CARRYING someone. ⭐ CE-1088 (N-2) — a man in a weapon's own seat MANS it.
    /// </summary>
    [Fact]
    public void CE1085_AWeaponHeCarries_IsHisLoad_NotACasualty_AndAManAtAWeapon_MansIt()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            var javelinMan = Man(world, Vector3.Zero);
            var javelin = WeaponSystem(world, Vector3.Zero);
            world.AddComponent(javelinMan, new Fdp.Toolkit.Behavior.Components.PersonCarrier { CarrySpeedFactor = 0.5f, DragSpeedFactor = 0.3f });
            var list = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 2 };
            list.Passengers[1] = javelin;   // the carry station; seat 0 (the casualty seat) empty, its mode bits 0 = Seated
            world.AddComponent(javelinMan, list);
            Assert.Equal(new FigureCarriage(CarriageKind.Free, Load: javelin), Carriage.Of(world, javelinMan, db));

            var both = Man(world, new Vector3(5f, 0f, 0f));
            var hmg = WeaponSystem(world, Vector3.Zero);
            var casualty = Carries(world, both, Man(world, Vector3.Zero, health: 20f), Fdp.Toolkit.Behavior.Components.CarryMode.Carried);
            ref var bothList = ref world.GetComponentRW<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(both);
            bothList.Passengers[0] = casualty;
            bothList.Passengers[1] = hmg;
            Assert.Equal(new FigureCarriage(CarriageKind.Carrying, Load: hmg), Carriage.Of(world, both, db));

            var mortar = WeaponSystem(world, new Vector3(20f, 0f, 0f));
            var gunner = Man(world, new Vector3(20f, 0f, 0f));
            world.AddComponent(gunner, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = mortar, Exposed = 1, Seat = 0 });
            var manning = Carriage.Of(world, gunner, db);
            Assert.Equal((CarriageKind.Manning, mortar), (manning.Kind, manning.Holder));
        }
    }

    /// <summary>
    /// ⭐⭐ CE-1086 (§6n N-7) — the FPV drone (403) is a QUADCOPTER as big as its flight body (0.6 × 0.6 × 0.3 m), not a 15 m fighter: a
    /// <c>Uav</c> that flies as a <c>Rotorcraft</c> is the Drone family; a fixed-wing type of the same Jet family stays a jet. Its four rotors
    /// spin about their own motors while it lives.
    /// </summary>
    [Fact]
    public void CE1086_TheFpvDrone_IsAQuadcopter_AsBigAsItsFlightBody()
    {
        var db = BuiltIn();
        var drone = EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Drone_Fpv));
        Assert.Equal(VisualFamily.Drone, drone.Family);
        // ⭐ CE-1955 — AS BIG AS ITS FLIGHT BODY, read from it (CE-7026 made the quadcopters' one airframe 0.35 × 0.35 × 0.15 m with feet; the 0.6 m here was stale)
        var body = db.GetByType(TkbEntityTypes.Drone_Fpv).GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>()!;
        Assert.Equal(new Vector3(body.Length, body.Width, body.Height), drone.Size);
        Assert.Equal(VisualFamily.Jet, EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Jet_F16)).Family);

        var rotors = ShapeKits.Drone.Parts.Where(p => p.Role == PartRole.Rotor).ToArray();
        Assert.Equal(4, rotors.Length);
        var tracker = new MotionTracker();
        var e = new Entity(7, 1);
        tracker.Advance(e, Vector3.Zero, Quaternion.Identity, VisualFamily.Drone, drone.Size, 10.0, rotorTurning: true);
        var pose = tracker.Advance(e, Vector3.Zero, Quaternion.Identity, VisualFamily.Drone, drone.Size, 10.03, rotorTurning: true);
        Assert.NotEqual(0f, pose.Rotor);
        foreach (var r in rotors)   // each spins about its own motor: its centre stays where it is
        {
            var still = Vector3.Transform(Vector3.Zero, r.BodyTransform(drone.Size));
            var spun = Vector3.Transform(Vector3.Zero, r.BodyTransform(drone.Size, default, ArticulationPose.Neutral, pose));
            Assert.InRange(Vector3.Distance(still, spun), 0f, 1e-4f);
        }
    }

    private static Fdp.Core.DISEntityType Dis(byte category, byte subcategory = 0)
        => new() { Kind = 1, Domain = 1, Country = 225, Category = category, Subcategory = subcategory };

    /// <summary>
    /// ⭐ CE-1169 / CE-1179 (People Display U7, U8, U18) — a pick-up rifle, a pick-up pistol and an explosive charge are drawn as what they
    /// are, not as the generic HMG on its tripod: their classes (DIS 1.1.*.42.6 / 42.7 / 43.4 — R-1067; was 50.8 / .9 / .10) name their kits; the catalogue's types resolve
    /// to them; a pistol not in his hands sits on his hip, a rifle slung on his back, a hand weapon in his hands is held level in front.
    /// 🔒 User, live, 2026-10-19: <i>"pistol weapon carried by person as entity appears as a big machine gun; same if dropped — shown as MG
    /// on a tripod"</i>.
    /// </summary>
    [Fact]
    public void CE1169_APickUpWeaponOrACharge_IsDrawnAsWhatItIs()
    {
        Assert.Equal(WeaponKind.Rifle, WeaponKits.KindOf(Dis(42, 6)));
        Assert.Equal(WeaponKind.Pistol, WeaponKits.KindOf(Dis(42, 7)));
        Assert.Equal(WeaponKind.Charge, WeaponKits.KindOf(Dis(43, 4)));
        var db = BuiltIn();
        using var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        WeaponKind KindOfType(long type)
        {
            var e = world.CreateEntity();
            world.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            return WeaponKits.TypeOf(world, db, e).Kind;
        }
        Assert.Equal(WeaponKind.Rifle, KindOfType(TkbEntityTypes.WeaponSystem_PickUpRifle));
        Assert.Equal(WeaponKind.Pistol, KindOfType(TkbEntityTypes.WeaponSystem_PickUpPistol));
        Assert.Equal(WeaponKind.Charge, KindOfType(TkbEntityTypes.WeaponSystem_ExplosiveCharge));
        Assert.Equal(WeaponKind.Hmg, KindOfType(TkbEntityTypes.WeaponSystem_M2Hmg));

        // small, low things — no tripod: every part of each kit lies within 0.25 m of the ground, the HMG stands higher
        foreach (var kind in new[] { WeaponKind.Rifle, WeaponKind.Pistol, WeaponKind.Charge })
        {
            var size = WeaponKits.DefaultSize(kind);
            Assert.True(size.X < 1f && size.Z < 0.25f, $"{kind}: {size}");
            // not the HMG's kit (⭐ CE-1232: compared part by part — the two-shell charge happens to have the HMG's part COUNT)
            Assert.False(WeaponKits.Kit(WeaponKind.Hmg, false).Parts.SequenceEqual(WeaponKits.Kit(kind, false).Parts), $"{kind} draws the HMG");
            Assert.Null(WeaponKits.GunnerSpot(kind));                 // nobody kneels behind it
        }
        // ⭐ CE-1232 (VE §11 CH-3) — the charge reads as what it is: two shells (each a body and an ogive) bundled with wire, not a box
        var chargeKit = WeaponKits.Kit(WeaponKind.Charge, false).Parts;
        Assert.Equal(2, chargeKit.Count(p => p.Shape == PartShape.Cone));
        Assert.True(chargeKit.Count(p => p.Shape == PartShape.Cylinder && p.Axis == PartAxis.X) == 2, "two shells lying");
        Assert.True(WeaponKits.IsHandWeapon(WeaponKind.Rifle) && WeaponKits.IsHandWeapon(WeaponKind.Pistol));
        Assert.False(WeaponKits.IsHandWeapon(WeaponKind.Charge) || WeaponKits.IsHandWeapon(WeaponKind.Hmg));

        // where he carries it: the hip below the hands, the back behind him, the hands in front
        var body = Matrix4x4.Identity;
        var hip = Vector3.Transform(Vector3.Zero, WeaponKits.OnHip(body, 1.8f, WeaponKits.DefaultSize(WeaponKind.Pistol)));
        var hands = Vector3.Transform(Vector3.Zero, WeaponKits.InHands(body, 1.8f, WeaponKits.DefaultSize(WeaponKind.Rifle)));
        var back = Vector3.Transform(Vector3.Zero, WeaponKits.OnBack(body, 1.8f, WeaponKits.DefaultSize(WeaponKind.Rifle)));
        Assert.True(hands.X > 0.1f, $"in front: {hands}");
        Assert.True(back.X < 0f, $"behind: {back}");
        Assert.True(hip.Y < -0.1f && hip.Z < hands.Z, $"at his right hip: {hip}");
    }

    /// <summary>
    /// ⭐⭐ CE-1087 (§6n N-1) — every weapon-system class draws its OWN kit (no purple box): the kind comes from the class chain (HMG,
    /// minigun, ATGM, launcher, sentry, and the mortar and towed gun of Indirect Fire IF-G); each kind's stowed and deployed kits have the
    /// same parts in the same order, so a deploy blends; only a fully deployed kit articulates; the deploy state's timing reads as 0 → 1.
    /// </summary>
    [Fact]
    public void CE1087_EveryWeaponSystemClass_HasItsKit_StowedAndDeployed_Blending()
    {
        Assert.Equal(VisualFamily.WeaponSystem, VisualFamilies.Of(Dis(42, 1)));
        Assert.Equal(VisualFamily.WeaponSystem, VisualFamilies.Of(Dis(10)));      // Mortar
        Assert.Equal(VisualFamily.WeaponSystem, VisualFamilies.Of(Dis(5)));       // TowedArtillery
        Assert.Equal(VisualFamily.SpArtillery, VisualFamilies.Of(Dis(4)));        // SelfPropelledArtillery
        Assert.Equal(WeaponKind.Hmg, WeaponKits.KindOf(Dis(42, 1)));
        Assert.Equal(WeaponKind.Minigun, WeaponKits.KindOf(Dis(42, 2)));
        Assert.Equal(WeaponKind.Atgm, WeaponKits.KindOf(Dis(43, 1)));
        Assert.Equal(WeaponKind.Launcher, WeaponKits.KindOf(Dis(43, 2)));
        Assert.Equal(WeaponKind.Sentry, WeaponKits.KindOf(Dis(42, 4)));
        Assert.Equal(WeaponKind.Manpads, WeaponKits.KindOf(Dis(43, 3)));        // ⭐ CE-1112 — Stinger / Igla
        Assert.Equal(WeaponKind.AaGun, WeaponKits.KindOf(Dis(42, 5)));          // ⭐ CE-1112 — ZU-23-2
        Assert.Equal(WeaponKind.Hmg, WeaponKits.KindOf(Dis(42)));                // a plain weapon system
        Assert.Equal(WeaponKind.Mortar, WeaponKits.KindOf(Dis(10)));
        Assert.Equal(WeaponKind.TowedGun, WeaponKits.KindOf(Dis(5)));

        foreach (var kind in Enum.GetValues<WeaponKind>())
        {
            var stowed = WeaponKits.Kit(kind, deployed: false);
            var deployed = WeaponKits.Kit(kind, deployed: true);
            Assert.Equal(stowed.Parts.Length, deployed.Parts.Length);
            Assert.DoesNotContain(stowed.Parts, p => p.Role is PartRole.Turret or PartRole.Gun);
            var half = WeaponKits.Blend(kind, 0.5f);
            Assert.Equal(deployed.Parts.Length, half.Parts.Length);
            Assert.False(half.IsArticulated);
        }
        // the tripod HMG stands its gun up on its legs when deployed (stowed it lies on the ground)
        var size = WeaponKits.DefaultSize(WeaponKind.Hmg);
        float Top(ShapeKit k) => k.Parts.Max(p => Vector3.Transform(Vector3.Zero, p.BodyTransform(size)).Z);
        Assert.True(Top(WeaponKits.Kit(WeaponKind.Hmg, true)) > Top(WeaponKits.Kit(WeaponKind.Hmg, false)) + 0.3f);
        Assert.True(WeaponKits.Kit(WeaponKind.Hmg, true).IsArticulated);

        Assert.Equal(1f, WeaponKits.Deployment(Fdp.Toolkit.Combat.WeaponDeploy.Deployed, 0, 5, 3f));
        Assert.Equal(0f, WeaponKits.Deployment(Fdp.Toolkit.Combat.WeaponDeploy.Stowed, 0, 5, 3f));
        Assert.Equal(1f / 3f, WeaponKits.Deployment(Fdp.Toolkit.Combat.WeaponDeploy.Deploying, until: 7, now: 5, seconds: 3f), 3);
        Assert.Equal(2f / 3f, WeaponKits.Deployment(Fdp.Toolkit.Combat.WeaponDeploy.Packing, until: 7, now: 5, seconds: 3f), 3);
    }

    /// <summary>
    /// ⭐⭐ CE-1088 (§6n N-2) — a man in a weapon's own seat is drawn AT it: behind a tripod HMG, kneeling, his hands on its spade grips;
    /// he turns with the weapon's traverse (about its pivot), and a seat that declares a place wins. The pose keeps the shared part order.
    /// </summary>
    [Fact]
    public void CE1088_AGunner_KneelsBehindHisHmg_HandsOnTheGrips_AndTurnsWithIt()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            var hmgType = new TkbTemplate("Test HMG", 990001) { DisType = Dis(42, 1) };
            ((TkbDatabase)db).Register(hmgType);
            var hmg = WeaponSystem(world, new Vector3(100f, 50f, 0f));
            world.AddComponent(hmg, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(990001) });
            var gunner = Man(world, new Vector3(100f, 50f, 0f));
            world.AddComponent(gunner, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = hmg, Exposed = 1, Seat = 0 });
            var carriage = Carriage.Of(world, gunner, db);

            float azimuth = 0f;
            var layer = new EntityBodyLayer3D(() => world, () => db, (_, _) => new ArticulationPose(azimuth, 0f));
            var man = ShapeKits.DefaultSize(VisualFamily.Person);
            Assert.True(layer.GunnerFrame(world, carriage, man, 0d, out var frame, out var pose));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.SeatPose.Kneel, pose);
            bool kneel = true;
            var at = Vector3.Transform(Vector3.Zero, frame);
            Assert.InRange(at.X, 98.9f, 99.2f);   // ~0.95 m behind the pintle
            Assert.InRange(at.Y, 49.9f, 50.1f);
            var parts = BlockFigure.AtWeapon(kneel: true, soldier: true);
            Assert.Equal(BlockFigure.Parts(StanceId.Standing, true).Length, parts.Length);
            var hand = Vector3.Transform(new Vector3(0f, 0f, 0.5f), parts[BlockFigure.TorsoIndex + 3].BodyTransform(man) * frame);   // left forearm end
            var grips = Vector3.Transform(Vector3.Zero, WeaponKits.Kit(WeaponKind.Hmg, true).Parts[7].BodyTransform(WeaponKits.DefaultSize(WeaponKind.Hmg)))
                        + new Vector3(100f, 50f, 0f);
            Assert.InRange(Vector3.Distance(hand, grips), 0f, 0.35f);

            azimuth = MathF.PI / 2f;   // the gun traverses to its left: he goes round with it, behind it again
            Assert.True(layer.GunnerFrame(world, carriage, man, 0d, out var turned, out _));
            var turnedAt = Vector3.Transform(Vector3.Zero, turned);
            Assert.InRange(turnedAt.Y, 48.9f, 49.2f);
            Assert.InRange(turnedAt.X, 99.9f, 100.1f);
        }
    }

    /// <summary>
    /// ⭐⭐ CE-1112 (§6v AD-V2 … AD-V4) — backend's air defence drawn: the catalogue's launchers 613 / 614 are MANPADS and the 615 a
    /// ZU-23 (by their class rows, not as HMGs); the ZU-23's gunner SITS on its left seat (hips at the seat) and turns with it; a MANPADS is
    /// shoulder-fired and throws a backblast like the other tubes; the ZU-23 is not.
    /// </summary>
    [Fact]
    public void CE1112_TheMANPADS_AndTheZu23_DrawAsThemselves_AndTheZu23sGunnerSits()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            var builtIn = BuiltIn();
            Assert.Equal(WeaponKind.Manpads, WeaponKits.KindOf(builtIn.GetByType(TkbEntityTypes.WeaponSystem_Stinger)!.DisType));
            Assert.Equal(WeaponKind.Manpads, WeaponKits.KindOf(builtIn.GetByType(TkbEntityTypes.WeaponSystem_Igla)!.DisType));
            Assert.Equal(WeaponKind.AaGun, WeaponKits.KindOf(builtIn.GetByType(TkbEntityTypes.WeaponSystem_Zu23)!.DisType));
            Assert.True(WeaponKits.IsShoulderFired(WeaponKind.Manpads));
            Assert.False(WeaponKits.IsShoulderFired(WeaponKind.AaGun));
            // AD-V5 — mounted in a vehicle's station it loses its ground carriage (3 jacks, 2 wheels); other kinds keep every part
            Assert.Equal(17 - 5, WeaponKits.Mounted(WeaponKind.AaGun, WeaponKits.Kit(WeaponKind.AaGun, true).Parts).Length);
            Assert.Equal(WeaponKits.Kit(WeaponKind.Hmg, true).Parts.Length, WeaponKits.Mounted(WeaponKind.Hmg, WeaponKits.Kit(WeaponKind.Hmg, true).Parts).Length);

            ((TkbDatabase)db).Register(new TkbTemplate("Test ZU-23", 990011) { DisType = Dis(42, 5) });
            var gun = WeaponSystem(world, new Vector3(100f, 50f, 0f));
            world.AddComponent(gun, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(990011) });
            var gunner = Man(world, new Vector3(100f, 50f, 0f));
            world.AddComponent(gunner, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = gun, Exposed = 1, Seat = 0 });
            var carriage = Carriage.Of(world, gunner, db);

            float azimuth = 0f;
            var layer = new EntityBodyLayer3D(() => world, () => db, (_, _) => new ArticulationPose(azimuth, 0f));
            var man = ShapeKits.DefaultSize(VisualFamily.Person);
            Assert.True(layer.GunnerFrame(world, carriage, man, 0d, out var frame, out var pose));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, pose);
            var hips = Vector3.Transform(Vector3.Zero, frame);
            var size = WeaponKits.DefaultSize(WeaponKind.AaGun);
            var seat = Vector3.Transform(Vector3.Zero, WeaponKits.Kit(WeaponKind.AaGun, true).Parts[14].BodyTransform(size)) + new Vector3(100f, 50f, 0f);
            Assert.InRange(hips.X - seat.X, -0.05f, 0.05f);                // over the left seat
            Assert.InRange(hips.Y - seat.Y, -0.05f, 0.05f);
            Assert.InRange(hips.Z - seat.Z, 0f, 0.15f);                    // sitting on it, not in it

            azimuth = MathF.PI / 2f;                                        // the gun traverses left: he goes round with it
            Assert.True(layer.GunnerFrame(world, carriage, man, 0d, out var turned, out _));
            var turnedAt = Vector3.Transform(Vector3.Zero, turned);
            Assert.InRange(turnedAt.X, 100f - 0.50f, 100f - 0.40f);         // his left (+y) offset is now behind (−x)
            Assert.InRange(turnedAt.Y, 50f - 0.60f, 50f - 0.50f);
        }
    }

    /// <summary>
    /// ⭐⭐ CE-1090 (§6n N-4) — the launcher in his hands: the rifle part becomes a 1.1 m tube on the shoulder along his aim (a third of it
    /// behind the shoulder), whose FRONT is where the flash leaves; who throws what: a soldier's launcher mount (the Javelin team's) a
    /// backblast, a rifle nothing, a self-propelled gun a ground blast; the backblast billows behind him on the line of fire.
    /// </summary>
    [Fact]
    public void CE1090_TheLauncherOnTheShoulder_AndWhoThrowsABlast()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var aimed = BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.Aimed);
        var shouldered = BlockFigure.Shouldered(aimed);
        var tube = shouldered[BlockFigure.WeaponIndex];
        Assert.Equal(PartShape.Cylinder, tube.Shape);
        var (tip, forward) = EntityBodyLayer3D.WeaponTip(tube, size, default, ArticulationPose.Neutral, MotionPose.Still, Matrix4x4.Identity);
        var (rifleTip, _) = EntityBodyLayer3D.WeaponTip(aimed[BlockFigure.WeaponIndex], size, default, ArticulationPose.Neutral, MotionPose.Still, Matrix4x4.Identity);
        var tail = tip - forward * BlockFigure.TubeLength;
        Assert.True(forward.X > 0.9f, $"the tube points along his aim ({forward})");
        Assert.True(tail.X < -0.05f, $"its rear sticks out behind the shoulder (tail x {tail.X:0.00})");
        Assert.InRange(tip.Z, 1.25f, 1.55f);
        Assert.True(MathF.Abs(tip.X - rifleTip.X) < 0.5f);

        var (world, db) = HeldWorld();
        using (world)
        {
            world.SetSingletonManaged<ITkbDatabase>(db);
            var javelin = Man(world, Vector3.Zero, type: TkbEntityTypes.Urban_JavelinTeam);
            int launcher = -1;
            var suite = db.GetByType(TkbEntityTypes.Urban_JavelinTeam)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto>()!;
            for (int i = 0; i < suite.Mounts.Count; i++) if (suite.Mounts[i].Category == Fdp.Toolkit.Tkb.Domain.WeaponCategory.Atgm) launcher = i;
            Assert.True(launcher >= 0);
            Assert.Equal(FiringBlast.Backblast, WeaponKits.BlastOf(world, db, javelin, suite.Mounts[launcher]));
            Assert.Equal(FiringBlast.None, WeaponKits.BlastOf(world, db, javelin, suite.Mounts[launcher == 0 ? 1 : 0]));
            var sp = new TkbTemplate("Test SP howitzer", 990002) { DisType = Dis(4) };
            ((TkbDatabase)db).Register(sp);
            var gun = Man(world, Vector3.Zero, type: 990002);
            Assert.Equal(FiringBlast.Ground, WeaponKits.BlastOf(world, db, gun, null));

            var shots = Hrot.UI.Common.Effects.RecentShots.In(world);
            shots.Record(javelin, launcher, at: 10.0);
            Assert.True(shots.FiredWithin(javelin, 12.0, WeaponKits.ShoulderSeconds, out int m) && m == launcher);
            Assert.False(shots.FiredWithin(javelin, 15.0, WeaponKits.ShoulderSeconds, out _));
        }
        var back = WeaponKits.BackblastPoint(new Vector3(10f, 0f, 0f), Quaternion.Identity, new Vector3(110f, 0f, 0f));
        Assert.True(back.X < 9f && MathF.Abs(back.Y) < 0.01f, $"behind him on the line of fire ({back})");
    }

    /// <summary>
    /// ⭐ CE-1107 (§6n N-4, backend P4) — the launcher is on his shoulder from the moment he SELECTS it, before any shot: the replicated
    /// <c>WeaponPosture.ActiveMount</c> names the Javelin team's launcher (mount 0) ⇒ shouldered; his rifle (mount 1) ⇒ not; a rifleman's
    /// rifle ⇒ not; a rifleman carrying a Javelin weapon system with it selected (a controlled index, 32 + k) ⇒ shouldered.
    /// </summary>
    [Fact]
    public void CE1107_TheSelectedLauncherIsShouldered_BeforeTheFirstShot()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            world.SetSingletonManaged<ITkbDatabase>(db);
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
            bool Shoulders(Entity man, int mount)
            {
                world.SetComponent(man, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = WeaponPostureKind.Aimed, ActiveMount = (byte)mount });
                return EntityBodyLayer3D.Shouldering(world, man, Carriage.Of(world, man, db), db, now: 5.0);
            }
            var javelin = Man(world, Vector3.Zero, type: TkbEntityTypes.Urban_JavelinTeam);
            world.AddComponent(javelin, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            Assert.True(Shoulders(javelin, 0), "his launcher selected");
            Assert.False(Shoulders(javelin, 1), "his rifle selected");
            var rifleman = Man(world, new Vector3(5f, 0f, 0f));
            world.AddComponent(rifleman, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            Assert.False(Shoulders(rifleman, 0));

            // a rifleman carrying a Javelin weapon system (fires carried): it is his first controlled weapon
            var bearer = Man(world, new Vector3(10f, 0f, 0f));
            world.AddComponent(bearer, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            var tube = world.CreateEntity();
            world.AddComponent(tube, new SimTransform { Position = new Vector3(10f, 0f, 0f), Rotation = Quaternion.Identity });
            world.AddComponent(tube, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.WeaponSystem_Javelin) });
            world.AddComponent(tube, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1, FireWhileCarried = 1 }); world.AddComponent(tube, new Fdp.Toolkit.Combat.Mountable { Portable = 1 });
            world.AddComponent(tube, new Fdp.Toolkit.Combat.WeaponSystemState { Deploy = Fdp.Toolkit.Combat.WeaponDeploy.Stowed });
            world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
            world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(world, bearer, ((TkbDatabase)db).GetByType(TkbEntityTypes.Infantry_Rifleman)!);   // his seats and stations, as the sim gives them
            var stations = world.GetComponentRO<Fdp.Toolkit.Behavior.Components.CarrierStations>(bearer);
            int carry = Enumerable.Range(0, Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity).First(i => stations.IsStation(i));
            var list = world.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(bearer);
            list.Passengers[carry] = tube;
            list.Count = 1;
            world.SetComponent(bearer, list);
            world.AddComponent(tube, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = bearer, Exposed = 1, Seat = (byte)carry });
            Assert.Equal(tube, Fdp.Toolkit.Combat.WeaponSystems.ControlledAt(world, bearer, Fdp.Toolkit.Combat.WeaponSystems.ControlledMountBase));
            Assert.True(Shoulders(bearer, Fdp.Toolkit.Combat.WeaponSystems.ControlledMountBase), "the carried launcher selected");
            Assert.False(Shoulders(bearer, 0), "his own rifle selected");
        }
    }

    /// <summary>
    /// ⭐ CE-1169 (People Display §5 U8) — the exercise-control layer "Concealed (ExCon)": a pistol in a man's HIDDEN station is outlined at
    /// his hip on the Concealed layer only (gone with the layer hidden); the same pistol in his HANDS is not (the figure draws it); the layer
    /// is OFF by default and inside the toggled range. ✅ Red-proof: the gizmo asking <c>IsStowed</c> instead of <c>IsConcealed</c> ⇒ the
    /// pistol on his back is outlined too, and the rail fails.
    /// </summary>
    [Fact]
    public void CE1169_TheConcealedLayer_OutlinesOnlyWhatIsCarriedHidden()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            world.SetSingletonManaged<ITkbDatabase>(db);
            world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
            world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            var man = Man(world, new Vector3(10f, 20f, 0f));
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(world, man, ((TkbDatabase)db).GetByType(TkbEntityTypes.Infantry_Rifleman)!);
            var pistol = world.CreateEntity();
            world.AddComponent(pistol, new SimTransform { Position = new Vector3(10f, 20f, 0f), Rotation = Quaternion.Identity });
            world.AddComponent(pistol, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.WeaponSystem_PickUpPistol) });
            void CarryIn(int seat)
            {
                var list = world.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(man);
                for (int i = 0; i < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity; i++) if (list.Passengers[i] == pistol) list.Passengers[i] = Entity.Null;
                list.Passengers[seat] = pistol;
                list.Count = 1;
                world.SetComponent(man, list);
                var tag = new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = man, Exposed = 1, Seat = (byte)seat };
                if (world.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(pistol)) world.SetComponent(pistol, tag);
                else world.AddComponent(pistol, tag);
            }
            var gizmo = new Hrot.Common.Diagnostics.Gizmos.ConcealedItemGizmo();

            int hidden = Fdp.Toolkit.Behavior.CarryStations.Hidden(world, man);
            Assert.True(hidden >= 0, "a rifleman has a hidden station");
            CarryIn(hidden);
            Assert.True(Hrot.Common.Diagnostics.Gizmos.ConcealedItemGizmo.Of(world, pistol, out var carrier, out var at));
            Assert.Equal(man, carrier);
            Assert.Equal(new Vector3(10f, 20f, Hrot.Common.Diagnostics.Gizmos.ConcealedItemGizmo.HipZ), at);
            Fdp.TestShared.GizmoLayerProbe.AssertOnItsOwnLayer(d => gizmo.Draw(world, pistol, d), Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.Concealed);

            CarryIn(Fdp.Toolkit.Behavior.CarryStations.Back(world, man));
            Assert.False(Hrot.Common.Diagnostics.Gizmos.ConcealedItemGizmo.Of(world, pistol, out _, out _), "slung on his back: seen, not concealed");
            CarryIn(Fdp.Toolkit.Behavior.CarryStations.Hands(world, man));
            Assert.False(Hrot.Common.Diagnostics.Gizmos.ConcealedItemGizmo.Of(world, pistol, out _, out _), "in his hands: the figure draws it");

            var all = new Hrot.Common.Diagnostics.Gizmos.LayerControlDto().ToMask();
            Assert.False(all.IsSet(Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.Concealed), "off by default");
            Assert.True(Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.Concealed < Hrot.Common.Diagnostics.Gizmos.LayerControlDto.FirstUntoggledLayer, "inside the toggled range");
            Assert.True(new Hrot.Common.Diagnostics.Gizmos.LayerControlDto { Units = { Concealed = true } }.ToMask().IsSet(Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.Concealed));
        }
    }

    /// <summary>
    /// ⭐⭐ CE-1091 (§6n N-6) — the smoke trail follows the REMEMBERED path (it bends as the round did — a top-attack climb and dive), not a
    /// straight line back to the muzzle; a shell or a bomb draws only a faint streak of its last two seconds; a bullet nothing.
    /// </summary>
    [Fact]
    public void CE1091_TheTrailFollowsThePath_AShellStreaksItsLastTwoSeconds()
    {
        var missile = new Fdp.Toolkit.Tkb.Domain.MunitionVisualDto { Shape = Fdp.Toolkit.Tkb.Domain.MunitionShape.Missile, SmokeTrail = true, Length = 1.1f, Diameter = 0.13f };
        var path = new Hrot.UI.Common.Effects.ProjectileLayer.RoundPath();
        // a top attack: out level 0 → 30 m, climbing to 40 m up at x 60, then diving onto x 100
        for (int i = 0; i <= 100; i++)
        {
            float x = i;
            float z = x < 30f ? 1f : x < 60f ? 1f + (x - 30f) * 39f / 30f : 40f - (x - 60f) * 39f / 40f;
            path.Add(new Vector3(x, 0f, z), i * 0.05);   // 5 s of flight
        }
        var round = new Hrot.Look.Effects.RoundState(missile, new Vector3(100f, 0f, 1f), Vector3.Normalize(new Vector3(1f, 0f, -1f)), false, 0f,
                                                                    new Vector3(0f, 0f, 1f), 7, 140f);
        var curved = Hrot.UI.Common.Effects.ProjectileLayer.TrailOf(round, path);
        var straight = Hrot.UI.Common.Effects.ProjectileLayer.TrailOf(round);
        Assert.NotEmpty(curved);
        Assert.True(curved.Max(p => p.At.Z) > 25f, "the trail climbs over the top of the arc");
        Assert.True(straight.Max(p => p.At.Z) < 10f, "(the old straight trail never left the line)");

        var shell = missile with { Shape = Fdp.Toolkit.Tkb.Domain.MunitionShape.Shell, SmokeTrail = false };
        var streak = Hrot.UI.Common.Effects.ProjectileLayer.StreakOf(round with { Look = shell }, path, now: 5.0);
        Assert.NotEmpty(streak);
        Assert.All(streak, l => Assert.True(l.To.X >= 60f - 0.01f, "only the last two seconds (x 60 … 100)"));
        Assert.Empty(Hrot.UI.Common.Effects.ProjectileLayer.StreakOf(round, path, now: 5.0));   // a missile: smoke, no streak
    }

    /// <summary>
    /// ⭐⭐ CE-1093 (§6n N-9) — a helicopter's rotor RUNS while it takes off from the ground (below the "airborne" height, moving), spools up
    /// over <see cref="MotionTracker.RotorSpoolSeconds"/> rather than snapping, and its tail-rotor blades spin about their own axle.
    /// 📌 Red before: the rotor stood still until the body was 5 m above its resting height.
    /// </summary>
    [Fact]
    public void CE1093_TheRotorRunsWhileItTakesOff_SpoolingUp_AndTheTailRotorSpins()
    {
        var t = new MotionTracker();
        var heli = new Entity(9, 1);
        var size = ShapeKits.DefaultSize(VisualFamily.Helicopter);
        t.Advance(heli, Vector3.Zero, Quaternion.Identity, VisualFamily.Helicopter, size, 0.0, rotorTurning: false);
        float prev = 0f, firstStep = 0f, lateStep = 0f;
        for (int i = 1; i <= 60; i++)   // 3 s rising 0.5 m/s: never "airborne"
        {
            var pose = t.Advance(heli, new Vector3(0f, 0f, i * 0.025f), Quaternion.Identity, VisualFamily.Helicopter, size, i * 0.05, rotorTurning: false);
            float step = MathF.Abs(pose.Rotor - prev);
            if (i == 2) firstStep = step;
            if (i == 59) lateStep = step;
            prev = pose.Rotor;
        }
        Assert.True(prev != 0f, "the rotor turns while it lifts off");
        Assert.True(lateStep > firstStep * 3f, $"and it spools up ({firstStep:0.000} → {lateStep:0.000} rad a frame)");

        var tail = ShapeKits.Helicopter.Parts.Where(k => k.Role == PartRole.TailRotor).ToArray();
        Assert.Equal(2, tail.Length);
        var spun = new MotionPose(0.9f, 0, 0);
        foreach (var blade in tail)
        {
            var still = Vector3.Transform(Vector3.Zero, blade.BodyTransform(size));
            Assert.InRange(Vector3.Distance(still, Vector3.Transform(Vector3.Zero, blade.BodyTransform(size, default, ArticulationPose.Neutral, spun))), 0f, 1e-3f);
            Assert.NotEqual(Vector3.Transform(new Vector3(0.5f, 0f, 0f), blade.BodyTransform(size)),
                            Vector3.Transform(new Vector3(0.5f, 0f, 0f), blade.BodyTransform(size, default, ArticulationPose.Neutral, spun)));
        }
    }

    /// <summary>⭐ <c>CE-1353</c> — a flying helicopter's rotor turns EVENLY frame to frame although the sim advances in uneven fixed steps
    /// (0, 2, 1, … steps a frame): the angle follows the frame clock × the sim's smoothed pace, so four blades no longer seem to flick back
    /// and forth; a paused sim still stops it. ✅ Red-proof: the frame clock not passed (the old per-frame sim dt) ⇒ steps of 0 and 52°.</summary>
    [Fact]
    public void CE1353_TheRotorSpinsEvenly_OverUnevenSimSteps_AndStopsWhenPaused()
    {
        var t = new MotionTracker();
        var heli = new Entity(9, 1);
        var size = ShapeKits.DefaultSize(VisualFamily.AttackHelicopter);
        const double frame = 1.0 / 60.0, simStep = 1.0 / 60.0;
        int[] steps = { 0, 2, 1, 1, 0, 2, 1, 2, 0, 1 };
        double sim = 0, wall = 0;
        float prev = t.Advance(heli, new Vector3(0, 0, 40), Quaternion.Identity, VisualFamily.AttackHelicopter, size, sim, true, wall).Rotor;
        var turns = new List<float>();
        for (int i = 1; i <= 240; i++)
        {
            wall += frame; sim += steps[i % steps.Length] * simStep;
            float now = t.Advance(heli, new Vector3(0, 0, 40), Quaternion.Identity, VisualFamily.AttackHelicopter, size, sim, true, wall).Rotor;
            float turn = MathF.IEEERemainder(now - prev, 2f * MathF.PI);
            if (i > 120) turns.Add(turn);   // after the pace has settled
            prev = now;
        }
        float full = MotionTracker.RotorRevsPerSecond * 2f * MathF.PI * (float)frame;   // the turn a frame at the sim's average pace (≈ 1 × real time)
        Assert.All(turns, x => Assert.InRange(x, full * 0.75f, full * 1.25f));     // even: every frame within 25 % of the mean, never 0, never double

        for (int i = 0; i < 60; i++)   // paused: the sim clock stands
        {
            wall += frame;
            float now = t.Advance(heli, new Vector3(0, 0, 40), Quaternion.Identity, VisualFamily.AttackHelicopter, size, sim, true, wall).Rotor;
            if (i == 59) Assert.InRange(MathF.Abs(MathF.IEEERemainder(now - prev, 2f * MathF.PI)), 0f, full * 0.05f);   // stopped within a second
            prev = now;
        }
    }

    /// <summary>
    /// ⭐⭐ CE-1092 (§6n N-8) — the A-10 is an ATTACK PLANE, not an F-16: its own kit (straight wing, twin fins), and a bomb on a pylon for
    /// every round its bomb rack still holds — the replicated ammo mirror counts them down.
    /// </summary>
    [Fact]
    public void CE1092_TheAttackPlane_HasItsOwnKit_AndCarriesTheBombsItHasLeft()
    {
        var db = BuiltIn();
        Assert.Equal(VisualFamily.AttackJet, EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Jet_AttackA10)).Family);
        Assert.Same(ShapeKits.AttackJet, ShapeKits.For(VisualFamily.AttackJet));
        Assert.Equal(2, ShapeKits.AttackJet.Parts.Count(p => p.Shape == PartShape.Box && p.Extent.Z > 0.25f && p.Extent.Y < 0.02f));   // twin fins

        using var world = new EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        world.RegisterComponent<WeaponAmmo>();
        world.SetSingletonManaged<ITkbDatabase>(db);
        var plane = world.CreateEntity();
        world.AddComponent(plane, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Jet_AttackA10) });
        Assert.Equal(4, EntityBodyLayer3D.BombsLeft(world, plane, db));   // no mirror yet: the full load
        world.AddComponent(plane, new WeaponAmmo { Count = 1, Ammo0 = 1, Max0 = 4 });
        Assert.Equal(1, EntityBodyLayer3D.BombsLeft(world, plane, db));
    }

    /// <summary>⭐ CE-1097 (docs/DESIGN_Map_3D_Mode.md §6o F-1, F-4) — every pose's head is skin, tagged with the side its face is on:
    /// upright, crouched, prone, crawling, seated and at a weapon its front; on his back (dead, downed, dragged) up; draped over a shoulder
    /// down. No other part is a head. A fall turns the face over halfway.</summary>
    [Fact]
    public void CE1097_EveryHead_IsSkin_WithItsFaceSide_AndAFallTurnsItOverHalfway()
    {
        foreach (bool soldier in new[] { true, false })
        {
            var poses = new List<(string Name, KitPart[] Parts, FaceOn Face)>();
            foreach (var stance in new[] { StanceId.Standing, StanceId.Crouched, StanceId.Prone })
                foreach (var posture in new[] { WeaponPostureKind.AtEase, WeaponPostureKind.Ready, WeaponPostureKind.Aimed })
                    poses.Add(($"{stance}/{posture}", BlockFigure.Parts(stance, soldier, posture), FaceOn.Front));
            poses.Add(("crawl", BlockFigure.CrawlPose(soldier, 1f), FaceOn.Front));
            poses.Add(("seated", BlockFigure.Seated(false, soldier), FaceOn.Front));
            poses.Add(("at a weapon", BlockFigure.AtWeapon(true, soldier), FaceOn.Front));
            poses.Add(("dead", BlockFigure.Dead(soldier), FaceOn.Up));
            poses.Add(("downed", BlockFigure.Downed(soldier), FaceOn.Up));
            poses.Add(("dragged", BlockFigure.Towed(soldier), FaceOn.Up));
            poses.Add(("draped", BlockFigure.Draped(soldier), FaceOn.Down));
            foreach (var (name, parts, face) in poses)
            {
                Assert.Equal(face, parts[BlockFigure.HeadIndex].Face);
                Assert.Equal(ColourRole.Skin, parts[BlockFigure.HeadIndex].Colour);
                Assert.Single(parts, p => p.Face != FaceOn.None);   // only the head ($name)
            }
        }
        var standing = BlockFigure.Parts(StanceId.Standing, true);
        Assert.Equal(FaceOn.Front, BlockFigure.Fall(standing, 0.4f, true)[BlockFigure.HeadIndex].Face);
        Assert.Equal(FaceOn.Up, BlockFigure.Fall(standing, 0.6f, true)[BlockFigure.HeadIndex].Face);
    }

    /// <summary>⭐ CE-1099 (docs/DESIGN_Map_3D_Mode.md §6q O-1, O-2, O-5) — civilians of a type with no colour are NOT the family green and
    /// VARY: across sixty men every kind of clothes appears — long and short sleeves, trousers, shorts and skirts, a suit, long hair and
    /// none; each man's outfit is repeatable. A type WITH a colour dresses its men in that colour, lighter or darker.</summary>
    // ── ⭐ CE-4648 (docs/designs/person-looks/DESIGN_Person_Outfits.md §6) — the dressing is IDENTICAL after the wardrobes moved to data ──

    private const int BaselineSeeds = 500;

    private static string BaselineFixture([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(here)!, "Fixtures", "outfits-baseline.txt");

    /// <summary>How the 3-D map dresses a man of <paramref name="look"/>'s type (the one call the layer makes).</summary>
    private static Outfit DressedLike(in EntityBodyLayer3D.TypeLook look, long seed, long type, Fdp.Core.ForceId side, Raylib_cs.Color? own)
        => Outfits.For(seed, type, look.Soldier, look.Child, own.ToRgba(), side, look.Kit, look.Elderly, look.Sex, look.Wardrobe);

    private static void Fold(ref uint h, string text) { foreach (char c in text) h = (h ^ c) * 16777619u; }

    private static string ColourText(Hrot.Look.Rgba c) => $"{c.R},{c.G},{c.B},{c.A}";

    /// <summary>One man's whole dressing as text: every part colour, his face and the details drawn on his parts — what a frame is made of.</summary>
    private static string DressingText(in Outfit o, System.Collections.Generic.List<PartDetail> details)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(ColourText(o.Top)).Append('|').Append(ColourText(o.Sleeve)).Append('|').Append(ColourText(o.Bottom)).Append('|').Append(ColourText(o.Shin)).Append('|')
          .Append(ColourText(o.Skin)).Append('|').Append(ColourText(o.Hair)).Append('|').Append(o.HairStyle).Append('|').Append(o.Legwear).Append('|')
          .Append(o.Suit).Append('|').Append(ColourText(o.Tie)).Append('|').Append(o.Camo).Append('|').Append(o.Child).Append('|').Append(o.Soldier).Append('|')
          .Append(o.Face.EyeSpacing).Append(',').Append(o.Face.MouthHalfWidth).Append(',').Append(o.Face.BrowHalfHeight).Append(',').Append(o.Face.Beard).Append(',')
          .Append(ColourText(o.Face.EyeColour)).Append(',').Append(ColourText(o.Face.Lips)).Append('|').Append(o.Police).Append('|').Append(o.Riot);
        Outfits.Details(o, 0, details);
        foreach (var d in details)
            sb.Append(';').Append(d.Part).Append(d.Centre).Append(d.Extent).Append(ColourText(d.Colour)).Append(d.Turned);
        return sb.ToString();
    }

    /// <summary>Every person type of the built-in catalogue, dressed as the 3-D map dresses it: seeds 1..500, each side where a side matters,
    /// with and without the type's own colour. One line per (type, side, own): the hash of each seed's dressing, then a 0/1 per seed saying he was a woman.</summary>
    private static System.Collections.Generic.List<string> DressingLines()
    {
        var lines = new System.Collections.Generic.List<string>();
        var details = new System.Collections.Generic.List<PartDetail>();
        foreach (var t in BuiltIn().GetAll().OrderBy(x => x.TkbType))
        {
            if (VisualFamilies.Of(t) != VisualFamily.Person) continue;
            var look = EntityBodyLayer3D.Resolve(t);
            var sides = look.Soldier || look.Kit != PersonKit.Civilian
                ? new[] { Fdp.Core.ForceId.Friend, Fdp.Core.ForceId.Hostile, Fdp.Core.ForceId.Neutral }
                : new[] { Fdp.Core.ForceId.Neutral };
            foreach (var side in sides)
                foreach (bool own in look.TypeColoured ? new[] { false, true } : new[] { false })
                {
                    var hashes = new System.Text.StringBuilder();
                    var women = new System.Text.StringBuilder();
                    for (int seed = 1; seed <= BaselineSeeds; seed++)
                    {
                        var o = DressedLike(look, seed, t.TkbType, side, own ? look.Colour : null);
                        uint h = 2166136261u;
                        Fold(ref h, DressingText(o, details));
                        hashes.Append(h.ToString("x8"));
                        women.Append(o.Woman ? '1' : '0');
                    }
                    lines.Add($"{t.TkbType} {side} {(own ? "own" : "none")} {hashes} {women}");
                }
        }
        return lines;
    }

    [Fact]
    public void CE4648_EveryExistingPersonType_IsDressedExactlyAsBeforeTheWardrobesMovedToData()
    {
        var now = DressingLines();
        if (System.Environment.GetEnvironmentVariable("HROT_OUTFITS_RECORD") == "1")
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(BaselineFixture())!);
            System.IO.File.WriteAllLines(BaselineFixture(), now);
            return;
        }
        var before = System.IO.File.ReadAllLines(BaselineFixture()).ToDictionary(l => string.Join(' ', l.Split(' ').Take(3)));
        int compared = 0, moved = 0;
        foreach (var line in now)
        {
            var f = line.Split(' ');
            string key = string.Join(' ', f.Take(3));
            if (!before.TryGetValue(key, out var was)) continue;   // a type that did not exist then: its own rails
            long type = long.Parse(f[0]);
            if (type == 2003) continue;   // OF-12 — the Insurgent's NEW wardrobe: its own rail
            var w = was.Split(' ');
            var tpl = BuiltIn().GetByType(type)!;
            var sex = tpl.GetDescriptor<PersonDto>()?.Sex ?? PersonSex.Unspecified;
            for (int s = 0; s < BaselineSeeds; s++)
            {
                bool wasWoman = w[4][s] == '1';
                bool same = w[3].AsSpan(s * 8, 8).SequenceEqual(f[3].AsSpan(s * 8, 8));
                compared++;
                if (sex == PersonSex.Unspecified || wasWoman == (sex == PersonSex.Female))
                    Assert.True(same, $"type {type} {f[1]} {f[2]} seed {s + 1}: the dressing moved");
                else
                {   // OF-2 — the type says who he is: only a seed whose old chance of sex DISAGREED with the type changes
                    moved++;
                    Assert.Equal(sex == PersonSex.Female, f[4][s] == '1');
                }
            }
        }
        Assert.True(compared > 5000, $"compared only {compared}");
        Assert.True(moved > 0);   // the defect really was there to fix (1101 / 1102 drew the other sex half the time)
    }

    private static EntityBodyLayer3D.TypeLook LookOf(long type) => EntityBodyLayer3D.Resolve(BuiltIn().GetByType(type)!);

    private static OutfitSlot SlotOf(params OutfitOption[] options) => new() { Options = [.. options] };

    private static OutfitOption OptionOf(string kind, float weight = 1f, OutfitCamo camo = OutfitCamo.None, string[]? colours = null)
        => new() { Kind = kind, Weight = weight, Camo = camo, Colours = [.. colours ?? []] };

    /// <summary>⭐ CE-4648 OF-2 — the type's <c>PersonDto.Sex</c> says who he is: <c>Female</c> ⇒ 200 seeds, 200 women; <c>Male</c> ⇒ 200 men; <c>Unspecified</c> ⇒ both
    /// (the defect: the "adult female" type 1102 was a man half the time, because nothing read the sex).</summary>
    [Fact]
    public void CE4648_OF2_ATypesSex_DecidesWhoHeIs_AnUnspecifiedTypeDrawsBoth()
    {
        var woman = LookOf(TkbEntityTypes.Civilian_AdultFemale);
        var man = LookOf(TkbEntityTypes.Civilian_AdultMale);
        var either = LookOf(TkbEntityTypes.Civilian_Elderly);   // Unspecified
        int women = 0, men = 0, eitherWomen = 0, eitherMen = 0;
        for (int seed = 1; seed <= 200; seed++)
        {
            if (DressedLike(woman, seed, 1102, Fdp.Core.ForceId.Neutral, null).Woman) women++;
            if (!DressedLike(man, seed, 1101, Fdp.Core.ForceId.Neutral, null).Woman) men++;
            if (DressedLike(either, seed, 1104, Fdp.Core.ForceId.Neutral, null).Woman) eitherWomen++; else eitherMen++;
        }
        Assert.Equal(200, women);
        Assert.Equal(200, men);
        Assert.InRange(eitherWomen, 40, 160);
        Assert.InRange(eitherMen, 40, 160);
        foreach (var (type, female) in new[] { (1105, false), (1106, true), (1107, false), (1108, true), (1109, false), (1110, true) })
        {
            var look = LookOf(type);
            for (int seed = 1; seed <= 200; seed++) Assert.Equal(female, DressedLike(look, seed, type, Fdp.Core.ForceId.Neutral, null).Woman);
        }
    }

    /// <summary>⭐ CE-4648 OF-6 — the same seed is the same outfit from two TypeLooks built separately, and ADDING AN OPTION to one slot of one type
    /// moves no other slot (each slot is exactly one option draw and one colour draw, even when it has a single option).</summary>
    [Fact]
    public void CE4648_OF6_TheSameSeedIsTheSameOutfit_AndAnOptionAddedToOneSlot_MovesNoOtherSlot()
    {
        var a = LookOf(TkbEntityTypes.Civilian_MiddleEastMan);
        var b = LookOf(TkbEntityTypes.Civilian_MiddleEastMan);
        Assert.NotSame(a.Wardrobe, b.Wardrobe);   // two looks, flattened separately
        var plain = Wardrobe.Of(OutfitCatalog.MiddleEastMan)!;
        var grown = Wardrobe.Of(OutfitCatalog.MiddleEastMan with
        {   // the man's Legs slot has ONE option; give it a second (rarely picked)
            Legs = SlotOf(OutfitCatalog.MiddleEastMan.Legs.Options[0], OptionOf("Shorts", 0.001f, colours: [OutfitCatalog.Bottoms[0]])),
        })!;
        var neutral = Fdp.Core.ForceId.Neutral;
        var men = LookOf(TkbEntityTypes.Civilian_AdultMale);
        for (int seed = 1; seed <= 500; seed++)
        {
            Assert.Equal(DressedLike(a, seed, 1105, neutral, null), DressedLike(b, seed, 1105, neutral, null));
            var was = Outfits.For(seed, 1105, false, false, null, neutral, PersonKit.Civilian, false, PersonSex.Male, plain);
            var now = Outfits.For(seed, 1105, false, false, null, neutral, PersonKit.Civilian, false, PersonSex.Male, grown);
            Assert.Equal((was.Skin, was.Top, was.Sleeve, was.Hair, was.HairStyle, was.Face, was.HeadKind, was.HeadCloth, was.OverKind, was.TopKind),
                         (now.Skin, now.Top, now.Sleeve, now.Hair, now.HairStyle, now.Face, now.HeadKind, now.HeadCloth, now.OverKind, now.TopKind));
        }
        // and a type that has no wardrobe (1101) does not know 1105's lists at all
        var before = DressedLike(men, 7, 1101, neutral, null);
        Assert.Equal(before, DressedLike(LookOf(TkbEntityTypes.Civilian_AdultMale), 7, 1101, neutral, null));
    }

    /// <summary>⭐ CE-4648 OF-7 — dressing a street of 500 people (every wardrobe, old and new) allocates NOTHING in the steady state.</summary>
    [Fact]
    public void CE4648_OF7_DressingFiveHundredPeople_AllocatesNothing()
    {
        long[] types = [1101, 1102, 1103, 1104, 1105, 1106, 1107, 1108, 1109, 1110, 2002, 2003, 2010, 2012, 1201, 1203];   // CE-6557: 2011 merged into 2003
        var looks = new EntityBodyLayer3D.TypeLook[types.Length];
        for (int i = 0; i < types.Length; i++) looks[i] = LookOf(types[i]);
        var details = new System.Collections.Generic.List<PartDetail>(64);
        int sink = 0;
        void Street()
        {
            for (int i = 0; i < 500; i++)
            {
                int k = i % types.Length;
                var o = Outfits.For(i + 1, types[k], looks[k].Soldier, looks[k].Child, null, (Fdp.Core.ForceId)(i % 3), looks[k].Kit, looks[k].Elderly, looks[k].Sex, looks[k].Wardrobe);
                Outfits.Details(o, i, details);
                sink += o.Top.R + details.Count + (int)Outfits.ColourOfPart(o, 4)!.Value.G;
            }
        }
        Street(); Street();   // JIT, static init and the details list's growth are first-call costs
        long before = GC.GetAllocatedBytesForCurrentThread();
        Street();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(sink != 0);
        Assert.Equal(0L, allocated);
    }

    /// <summary>⭐ CE-4648 OF-11 — a type WITH an <c>OutfitDto</c> wears it whatever its class: the Infantry-class fighter gets no side camouflage and no side cloth;
    /// a type whose top is a <c>Uniform</c> that says <c>BySide</c> keeps R-1020's cloth and pattern by side.</summary>
    [Fact]
    public void CE4648_OF11_TheWardrobeWinsOverTheClass_UnlessHisTopIsAUniformBySide()
    {
        var fighter = LookOf(TkbEntityTypes.Urban_MiddleEastFighter);
        Assert.True(fighter.Soldier);   // he still carries the rifle (the held weapon follows the class)
        Assert.Equal(PersonKit.Soldier, fighter.Kit);
        Assert.NotNull(fighter.Wardrobe);
        foreach (var side in new[] { Fdp.Core.ForceId.Friend, Fdp.Core.ForceId.Hostile, Fdp.Core.ForceId.Neutral })
            for (int seed = 1; seed <= 200; seed++)
            {
                var o = DressedLike(fighter, seed, 2010, side, null);
                Assert.Equal(CamoPattern.None, o.Camo);
                Assert.False(o.Police);
                Assert.True(o.Dressed);
                Assert.NotEqual(Outfits.DesertCloth, o.Top);
                Assert.NotEqual(Outfits.WoodlandCloth, o.Top);
            }

        var bySide = Wardrobe.Of(new OutfitDto { Top = SlotOf(OptionOf("Uniform", camo: OutfitCamo.BySide)) })!;
        Outfit Of(Fdp.Core.ForceId side) => Outfits.For(5, 9999, true, false, null, side, PersonKit.Soldier, false, PersonSex.Male, bySide);
        Assert.Equal((CamoPattern.Desert, Outfits.DesertCloth), (Of(Fdp.Core.ForceId.Hostile).Camo, Of(Fdp.Core.ForceId.Hostile).Top));
        Assert.Equal((CamoPattern.Woodland, Outfits.WoodlandCloth), (Of(Fdp.Core.ForceId.Friend).Camo, Of(Fdp.Core.ForceId.Friend).Top));
        Assert.Equal(CamoPattern.None, Of(Fdp.Core.ForceId.Neutral).Camo);
        // …and a Uniform that does NOT say BySide is a plain cloth
        var plainUniform = Wardrobe.Of(new OutfitDto { Top = SlotOf(OptionOf("Uniform", colours: ["#445566"])) })!;
        Assert.Equal(CamoPattern.None, Outfits.For(5, 9999, true, false, null, Fdp.Core.ForceId.Hostile, PersonKit.Soldier, false, PersonSex.Male, plainUniform).Camo);
    }

    /// <summary>⭐ CE-4648 OF-12 — the Insurgent (2003) wears the fighter wardrobe: no uniform, no camouflage, the same on either side; his weapons, body and brain are
    /// the template's own (and the three new fighters are the SAME template with another weapon set — no copied descriptors).</summary>
    [Fact]
    public void CE4648_OF12_TheInsurgent_WearsTheFighterWardrobe_AndTheFightersShareHisTemplate()
    {
        var insurgent = LookOf(TkbEntityTypes.Urban_Insurgent);
        Assert.NotNull(insurgent.Wardrobe);
        var heads = new System.Collections.Generic.HashSet<OutfitHead>();
        int rigs = 0;
        for (int seed = 1; seed <= 500; seed++)
        {
            var hostile = DressedLike(insurgent, seed, 2003, Fdp.Core.ForceId.Hostile, null);
            Assert.Equal(CamoPattern.None, hostile.Camo);
            Assert.Equal(hostile, DressedLike(insurgent, seed, 2003, Fdp.Core.ForceId.Friend, null));   // his side does not change what he wears
            heads.Add(hostile.HeadKind);
            if (hostile.OverKind == OutfitOver.ChestRig) rigs++;
        }
        Assert.Contains(OutfitHead.Shemagh, heads);
        Assert.Contains(OutfitHead.ShemaghFaceWrap, heads);
        Assert.InRange(rigs, 200, 400);   // 60 % wear an ammunition chest rig

        var db = BuiltIn();
        var t2003 = db.GetByType(TkbEntityTypes.Urban_Insurgent)!;
        foreach (long type in new long[] { TkbEntityTypes.Urban_MiddleEastFighter, TkbEntityTypes.Urban_MiddleEastMachineGunner })
        {
            var t = db.GetByType(type)!;
            Assert.Equal(t2003.GetDescriptor<BehaviorProfileDto>(), t.GetDescriptor<BehaviorProfileDto>());
            Assert.Equal(t2003.GetDescriptor<CombatPlatformDefDto>(), t.GetDescriptor<CombatPlatformDefDto>());
            Assert.Equal((t2003.GetDescriptor<SensorCapabilitiesDto>()!.VisionRange, t2003.GetDescriptor<SensorCapabilitiesDto>()!.HearingRange),
                         (t.GetDescriptor<SensorCapabilitiesDto>()!.VisionRange, t.GetDescriptor<SensorCapabilitiesDto>()!.HearingRange));
            Assert.Equal(t2003.GetDescriptor<TemperamentDto>(), t.GetDescriptor<TemperamentDto>());
            Assert.Same(OutfitCatalog.MiddleEastFighter, t.GetDescriptor<OutfitDto>());
        }
        var mounts = (long type) => db.GetByType(type)!.GetDescriptor<WeaponSuiteDto>()!.Mounts;
        Assert.Equal(2, mounts(TkbEntityTypes.Urban_Insurgent).Count);          // RPG + rifle, as ever
        Assert.Equal(WeaponCategory.SmallArms, Assert.Single(mounts(TkbEntityTypes.Urban_MiddleEastFighter)).Category);
        var mg = Assert.Single(mounts(TkbEntityTypes.Urban_MiddleEastMachineGunner));
        Assert.Equal(WeaponCategory.MachineGun, mg.Category);
        Assert.Equal(TkbEntityTypes.Munition_762Ball, (int)mg.AmmoGuid);
    }

    /// <summary>⭐ CE-4648 OF-8 — the six Middle-East civilians are authored through the one civilian helper: who they are (age, sex), what they wear (an
    /// <c>OutfitDto</c>), and the picture the 3-D map resolves from it.</summary>
    [Fact]
    public void CE4648_OF8_TheMiddleEastCivilians_AreAuthored_WithTheirAgeSexAndWardrobe()
    {
        var db = BuiltIn();
        foreach (var (type, age, sex) in new[]
        {
            (1105, AgeBand.Adult, PersonSex.Male), (1106, AgeBand.Adult, PersonSex.Female), (1107, AgeBand.Child, PersonSex.Male),
            (1108, AgeBand.Child, PersonSex.Female), (1109, AgeBand.Elderly, PersonSex.Male), (1110, AgeBand.Elderly, PersonSex.Female),
        })
        {
            var t = db.GetByType(type)!;
            var person = t.GetDescriptor<PersonDto>()!;
            Assert.Equal((age, sex), (person.Age, person.Sex));
            Assert.NotNull(t.GetDescriptor<OutfitDto>());
            Assert.NotNull(t.GetDescriptor<BehaviorProfileDto>());   // a civilian's brain and body come with the one helper
            var look = EntityBodyLayer3D.Resolve(t);
            Assert.Equal(VisualFamily.Person, look.Family);
            Assert.Equal(age == AgeBand.Child, look.Child);
            Assert.Equal(age == AgeBand.Elderly, look.Elderly);
            Assert.Equal(sex, look.Sex);
            Assert.False(look.Soldier);
        }
    }

    /// <summary>⭐ CE-4648 OF-5 / OF-4 — what a garment hides, and the stand-ins that draw the new kinds: a scarf or veil hides the hair (it is drawn long, in the
    /// cloth's colour), a niqab or a face wrap hides the beard, a robe or an abaya hides the legs (a long box in its colour), a chest rig is a vest box.</summary>
    [Fact]
    public void CE4648_OF5_ScarvesHideHair_RobesHideLegs_VeilsHideTheBeard_AndTheNewGarmentsAreDrawnForReal()
    {
        var neutral = Fdp.Core.ForceId.Neutral;
        var details = new System.Collections.Generic.List<PartDetail>();
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (long type in new long[] { 1105, 1106, 1107, 1108, 1109, 1110, 2010 })
        {
            var look = LookOf(type);
            for (int seed = 1; seed <= 300; seed++)
            {
                var o = DressedLike(look, seed, type, neutral, null);
                Outfits.Details(o, seed, details);
                bool Has(int part, float minZ) => details.Any(d => d.Part == part && d.Extent.Z >= minZ);
                if (o.HeadKind is OutfitHead.Hijab or OutfitHead.Niqab or OutfitHead.Shemagh or OutfitHead.ShemaghFaceWrap)
                {
                    Assert.Equal(HairStyle.None, o.HairStyle);   // ⭐ CE-4648 S2 — the scarf is drawn for real now (PersonOutfitsRail): the hair is simply hidden
                    Assert.Equal(o.HeadCloth, o.Hair);
                    Assert.True(details.Any(d => d.Part == BlockFigure.HeadIndex && d.Colour.Equals(o.HeadKind == OutfitHead.Shemagh && o.HeadCloth.R > 150 && o.HeadCloth.G < 130 ? Raylib_cs.Color.White : o.HeadCloth)
                                                 || d.Part == BlockFigure.HeadIndex), "the headwear's boxes");
                    seen.Add(o.HeadKind.ToString());
                }
                if (o.HeadKind is OutfitHead.Niqab or OutfitHead.ShemaghFaceWrap)
                {
                    Assert.Equal(BeardKind.None, o.Face.Beard);
                    Assert.True(details.Any(d => d.Part == BlockFigure.HeadIndex && (d.Centre.X + d.Extent.X / 2f) * 0.21f >= 0.118f && 1.60f + d.Centre.Z * 0.24f < 1.6f), "the veil across the lower face");
                }
                if (o.HeadKind is OutfitHead.Skullcap or OutfitHead.Cap) { Assert.True(Has(BlockFigure.HeadIndex, 0.1f)); seen.Add(o.HeadKind.ToString()); }
                if (o.TopKind is OutfitTop.Robe or OutfitTop.Abaya)
                {
                    Assert.Equal(Legwear.Hidden, o.Legwear);
                    Assert.Equal(o.Top, o.Bottom);          // the legs are the robe's colour
                    Assert.True(details.Any(d => d.Part == BlockFigure.TorsoIndex && d.Extent.Z >= 0.8f), "the robe's boxes, to the ankles");
                    seen.Add(o.TopKind.ToString());
                }
                if (o.Legwear == Legwear.LongSkirt) { Assert.True(Has(BlockFigure.TorsoIndex, 1.4f)); seen.Add("LongSkirt"); }
                if (o.OverKind == OutfitOver.ChestRig) { Assert.Contains(details, d => d.Part == BlockFigure.TorsoIndex && d.Colour.Equals(o.OverColour)); seen.Add("ChestRig"); }
            }
        }
        foreach (var kind in new[] { "Hijab", "Niqab", "Shemagh", "ShemaghFaceWrap", "Skullcap", "Cap", "Robe", "Abaya", "LongSkirt", "ChestRig" })
            Assert.Contains(kind, seen);
    }

    [Fact]
    public void CE1099_Civilians_VaryInWhatTheyWear_AndATypesColourIsKept()
    {
        var green = EntityBodyLayer3D.DefaultColour(VisualFamily.Person);
        var men = Enumerable.Range(1, 60).Select(s => Outfits.For(s, 1001, soldier: false, child: false, own: null, Fdp.Core.ForceId.Neutral)).ToArray();
        Assert.DoesNotContain(men, o => o.Top.Equals(green));
        Assert.True(men.Select(o => (o.Top.R, o.Top.G, o.Top.B)).Distinct().Count() >= 8, "their tops vary");
        Assert.Contains(men, o => !o.Suit && o.Sleeve.Equals(o.Skin));                    // short sleeves
        Assert.Contains(men, o => !o.Suit && o.Sleeve.Equals(o.Top));                     // long sleeves
        Assert.Contains(men, o => o.Legwear == Legwear.Trousers);
        Assert.Contains(men, o => o.Legwear == Legwear.Shorts);
        Assert.Contains(men, o => o.Legwear == Legwear.Skirt);
        Assert.Contains(men, o => o.Suit);
        Assert.Contains(men, o => o.HairStyle == HairStyle.Long);
        Assert.Contains(men, o => o.HairStyle == HairStyle.None);
        Assert.True(men.Select(o => (o.Skin.R, o.Skin.G, o.Skin.B)).Distinct().Count() >= 3, "their skin varies");
        Assert.Equal(Outfits.For(17, 1001, false, false, null, Fdp.Core.ForceId.Neutral), Outfits.For(17, 1001, false, false, null, Fdp.Core.ForceId.Neutral));

        var red = new Hrot.Look.Rgba(200, 50, 50, 255);
        var reds = Enumerable.Range(1, 40).Select(s => Outfits.For(s, 1001, false, false, red, Fdp.Core.ForceId.Neutral)).Where(o => !o.Suit).ToArray();
        Assert.All(reds, o => Assert.True(o.Top.R > 2 * o.Top.G && o.Top.R > 2 * o.Top.B, $"a red type's man wears red ({o.Top.R},{o.Top.G},{o.Top.B})"));
        Assert.True(reds.Select(o => o.Top.R).Distinct().Count() >= 5, "lighter or darker, man by man");
    }

    /// <summary>⭐ CE-1099 (§6q O-2) — what the clothes do to the figure: short sleeves bare the forearms, shorts and a skirt the shins (a
    /// skirt the thighs too, under it), and the details come with them — a skirt, a suit's shirt and tie, long hair down the back.</summary>
    [Fact]
    public void CE1099_TheClothesColourTheParts_AndBringTheirDetails()
    {
        var all = Enumerable.Range(1, 200).Select(s => Outfits.For(s, 1001, false, false, null, Fdp.Core.ForceId.Neutral)).ToArray();
        var details = new List<PartDetail>();

        var skirt = all.First(o => o.Legwear == Legwear.Skirt);
        Assert.Equal(skirt.Skin, Outfits.ColourOfPart(skirt, 0));
        Assert.Equal(skirt.Skin, Outfits.ColourOfPart(skirt, 1));
        Outfits.Details(skirt, 1, details);
        Assert.Contains(details, d => d.Part == BlockFigure.TorsoIndex && d.Centre.Z < -0.5f && d.Colour.Equals(skirt.Bottom) && d.Turned);

        var shorts = all.First(o => o.Legwear == Legwear.Shorts);
        Assert.Equal(shorts.Bottom, Outfits.ColourOfPart(shorts, 0));
        Assert.Equal(shorts.Skin, Outfits.ColourOfPart(shorts, 3));

        var suit = all.First(o => o.Suit);
        Outfits.Details(suit, 1, details);
        Assert.Equal(2, details.Count(d => d.Part == BlockFigure.TorsoIndex && d.Centre.X > 0.5f));   // the shirt and the tie, on his chest
        Assert.Equal(suit.Top, Outfits.ColourOfPart(suit, 9));                                        // a jacket's sleeves

        var longHair = all.First(o => o.HairStyle == HairStyle.Long && !o.Suit && o.Legwear != Legwear.Skirt);
        Outfits.Details(longHair, 1, details);
        Assert.Single(details, d => d.Part == BlockFigure.HeadIndex && d.Centre.X < 0f && d.Colour.Equals(longHair.Hair));

        Assert.Equal(all[0].Skin, Outfits.ColourOfPart(all[0], BlockFigure.HeadIndex));
        Assert.Null(Outfits.ColourOfPart(all[0], BlockFigure.WeaponIndex));
    }

    /// <summary>⭐ CE-1099 (§6q O-4) — a soldier keeps his uniform (his trousers the same cloth darker, no longer black) and his SIDE adds
    /// camouflage: a friend's woodland is fewer, larger patches, a hostile's fleck more, smaller ones; a neutral's uniform is plain.</summary>
    [Fact]
    public void CE1099_ASoldiersSide_GivesHisUniformItsCamouflage()
    {
        var olive = new Hrot.Look.Rgba(85, 107, 47, 255);
        var friend = Outfits.For(9, 200, soldier: true, child: false, olive, Fdp.Core.ForceId.Friend);
        var hostile = Outfits.For(9, 200, true, false, olive, Fdp.Core.ForceId.Hostile);
        var neutral = Outfits.For(9, 200, true, false, olive, Fdp.Core.ForceId.Neutral);
        Assert.Equal(olive, friend.Top);
        Assert.Equal(olive, Outfits.ColourOfPart(friend, 7));
        Assert.True(friend.Bottom.G < olive.G && friend.Bottom.G > friend.Bottom.R, "his trousers are the uniform's green, darker");
        Assert.Equal((CamoPattern.Woodland, CamoPattern.Desert, CamoPattern.None), (friend.Camo, hostile.Camo, neutral.Camo));   // ⭐ CE-1235: desert, was fleck

        // ⭐ CE-1101 (§6r) — the pattern is the SHADER's: no patch boxes; its tones differ by side — fleck reads paler than woodland
        var d = new List<PartDetail>();
        Outfits.Details(friend, 9, d);
        Assert.Empty(d);
        Outfits.Details(hostile, 9, d);
        Assert.Empty(d);
        static float Light((Hrot.Look.Rgba, Hrot.Look.Rgba, Hrot.Look.Rgba) t) => (t.Item1.R + t.Item1.G + t.Item2.R + t.Item2.G + t.Item3.R + t.Item3.G) / 6f;
        Assert.True(Light(Outfits.CamoTones(CamoPattern.Desert)) > Light(Outfits.CamoTones(CamoPattern.Woodland)) + 20f, "a hostile's desert reads paler");
        Assert.NotEqual(Outfits.CamoSeed(9), Outfits.CamoSeed(10));   // no two men wear the same cut
        Assert.Equal(Outfits.CamoSeed(9), Outfits.CamoSeed(9));
    }

    /// <summary>⭐ CE-1235 (docs/DESIGN_Map_3D_Mode.md §6q O-4a, R-1020) — with no colour of his own, a soldier's SIDE picks his cloth, not only
    /// his pattern: a friend green-olive woodland, a hostile khaki desert, a neutral plain olive — so blue and red read apart in a dim room
    /// (📌 the pc-defend-house complaint: both sides wore the same olive under sparse spots). His own (or his type's) colour still wins,
    /// and the shader paints the desert pattern as its own kind.</summary>
    [Fact]
    public void CE1235_ASoldiersSide_PicksHisCloth_FriendWoodland_HostileDesert_HisOwnColourStillWins()
    {
        var friend = Outfits.For(9, 2002, soldier: true, child: false, own: null, Fdp.Core.ForceId.Friend);
        var hostile = Outfits.For(9, 2002, true, false, null, Fdp.Core.ForceId.Hostile);
        var neutral = Outfits.For(9, 2002, true, false, null, Fdp.Core.ForceId.Neutral);
        Assert.Equal((Outfits.WoodlandCloth, Outfits.DesertCloth, Outfits.WoodlandCloth), (friend.Top, hostile.Top, neutral.Top));
        Assert.Equal((CamoPattern.Woodland, CamoPattern.Desert, CamoPattern.None), (friend.Camo, hostile.Camo, neutral.Camo));
        static float Gap(Hrot.Look.Rgba a, Hrot.Look.Rgba b) => MathF.Sqrt((a.R - b.R) * (a.R - b.R) + (a.G - b.G) * (a.G - b.G) + (a.B - b.B) * (a.B - b.B));
        Assert.True(Gap(friend.Top, hostile.Top) > 90f, $"the two sides' cloth reads apart ({Gap(friend.Top, hostile.Top):F0})");
        Assert.True(Gap(friend.Bottom, hostile.Bottom) > 70f, "and so do their trousers");
        Assert.True(hostile.Top.R > hostile.Top.B + 40 && hostile.Top.R + hostile.Top.G > friend.Top.R + friend.Top.G + 100, "desert is khaki: warm and pale");

        var own = new Hrot.Look.Rgba(40, 60, 90, 255);
        Assert.Equal(own, Outfits.For(9, 2002, true, false, own, Fdp.Core.ForceId.Hostile).Top);   // an authored / type colour still wins
        Assert.Equal(Outfits.PoliceUniform, Outfits.For(9, 2002, true, false, null, Fdp.Core.ForceId.Hostile, PersonKit.Security).Top);
        Assert.Equal((int)SurfaceKind.Desert, 4);
        Assert.Contains("bodyPattern == 4", BodySurface.Glsl);
    }

    /// <summary>⭐ CE-1235 (§6q O-4a, R-1020; 🔒 User, `2026-10-21`: "Yes") — a SOLDIER's type colour does not make his cloth: the type's colour is
    /// stamped onto every spawned entity, so the BDC riflemen (olive `#556B2F` on the type) would wear olive on both sides. His own is one that
    /// DIFFERS from his type's; a civilian keeps his type's colour (O-1), and a police officer his.</summary>
    [Fact]
    public void CE1235_ASoldiersTypeColour_DoesNotMakeHisCloth_AColourHeNamesStillDoes()
    {
        var w = new EntityRepository();
        w.RegisterComponent<EntityAppearance>();
        var olive = new Raylib_cs.Color(0x55, 0x6B, 0x2F, 255);
        var soldier = new EntityBodyLayer3D.TypeLook(VisualFamily.Person, Vector3.One, olive, Soldier: true, TypeColoured: true);
        var stamped = w.CreateEntity();
        w.AddComponent(stamped, EntityAppearance.FromHex("#556B2F"));      // what PresentationTkbTranslator stamps from his type
        var named = w.CreateEntity();
        w.AddComponent(named, EntityAppearance.Of(40, 60, 90));           // a colour the scenario gave HIM
        var plain = w.CreateEntity();
        Assert.Null(EntityBodyLayer3D.OwnColourOf(w, stamped, soldier));
        Assert.Null(EntityBodyLayer3D.OwnColourOf(w, plain, soldier));
        Assert.Equal(new Raylib_cs.Color(40, 60, 90, 255), EntityBodyLayer3D.OwnColourOf(w, named, soldier));

        var civilian = soldier with { Soldier = false };
        Assert.Equal(olive, EntityBodyLayer3D.OwnColourOf(w, stamped, civilian));   // O-1 — a civilian wears his type's colour
        var police = soldier with { Kit = PersonKit.Security };
        Assert.Equal(olive, EntityBodyLayer3D.OwnColourOf(w, stamped, police));
    }

    /// <summary>
    /// ⭐ CE-1236 (docs/DESIGN_People_Display.md §5 U7a, R-1022; 🔒 User, `2026-10-21`: "The soldiers can have different type of weapons …
    /// they all have a single rifle-like rod" · "the mortar shells are coming from two soldiers standing and there is no mortar rendered") —
    /// each weapon's look from the data the type already has: the sidearm (its Pistol appearance), the PKM (MachineGun), the sniper (a scope),
    /// the insurgent's RPG (its rocket), the Javelin (Atgm), the MortarTeam's 81 mm (its bomb); the figure reshaped for it, its details, and a
    /// launcher he is not using on his back.
    /// </summary>
    [Fact]
    public void CE1236_EveryWeapon_IsDrawnAsWhatItIs()
    {
        var db = BuiltIn();
        HeldLook Mount(long type, int i) => HeldWeapons.LookOf(db, db.GetByType(type)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[i]);
        Assert.Equal((HeldLook.Rifle, HeldLook.Pistol), (Mount(TkbEntityTypes.Urban_InfantrySoldier, 0), Mount(TkbEntityTypes.Urban_InfantrySoldier, 1)));
        Assert.Equal((HeldLook.Rpg, HeldLook.Rifle), (Mount(TkbEntityTypes.Urban_Insurgent, 0), Mount(TkbEntityTypes.Urban_Insurgent, 1)));
        Assert.Equal(HeldLook.MissileTube, Mount(TkbEntityTypes.Urban_JavelinTeam, 0));
        Assert.Equal(HeldLook.Mortar, Mount(TkbEntityTypes.Urban_MortarTeam, 0));
        Assert.Equal(HeldLook.MachineGun, Mount(TkbEntityTypes.Infantry_MachineGunnerPkm, 0));
        Assert.Equal(HeldLook.ScopedRifle, Mount(TkbEntityTypes.Infantry_Sniper, 0));
        Assert.Equal(HeldLook.Manpads, HeldWeapons.LookOf(WeaponKind.Manpads));   // a carried Igla / Stinger

        // what he holds is the SELECTED mount (replicated); a launcher of his own he is not using is slung
        var (world, _) = HeldWorld();
        using (world)
        {
            world.SetSingletonManaged<ITkbDatabase>(db);
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            var rpg = Man(world, Vector3.Zero, type: TkbEntityTypes.Urban_Insurgent);
            world.AddComponent(rpg, new Fdp.Toolkit.Combat.Components.WeaponPosture { ActiveMount = 1 });
            Assert.Equal((HeldLook.Rifle, HeldLook.Rpg), HeldWeapons.Of(world, rpg, db, out _));
            world.SetComponent(rpg, new Fdp.Toolkit.Combat.Components.WeaponPosture { ActiveMount = 0 });
            Assert.Equal((HeldLook.Rpg, HeldLook.Rifle), HeldWeapons.Of(world, rpg, db, out _));

            // ⭐ CE-13393 — a civilian's DRAWN pistol, down at his side (no aim selected it): a pistol. 🔴 Red-proof: HeldWeapons without Drawn ⇒ his bare hands read as a rifle
            var civilian = Man(world, Vector3.Zero, type: TkbEntityTypes.Civilian_AdultMale);
            world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            var drawn = Man(world, Vector3.Zero, type: TkbEntityTypes.WeaponSystem_PickUpPistol);
            var stations = new Fdp.Toolkit.Behavior.Components.CarrierStations { StationMask = 1 << 1 };
            stations.Seats[1].Accepts = (byte)Fdp.Toolkit.Tkb.Domain.MountKinds.Carried;
            world.AddComponent(civilian, stations);
            var list = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1 };
            list.Passengers[1] = drawn;
            world.AddComponent(civilian, list);
            world.AddComponent(civilian, new Fdp.Toolkit.Combat.Components.WeaponPosture { HeldItem = Fdp.Toolkit.Combat.Components.HeldItemKind.Weapon });
            Assert.Equal(HeldLook.Pistol, HeldWeapons.Of(world, civilian, db, out _).InHands);
        }

        // the figure: the parts keep their count and order; only the weapon (and for a pistol / a mortar, the hands) change
        static float Length(KitPart p) { var (a, b) = BlockFigure.Ends(p); return Vector3.Distance(a, b); }
        var aimed = BlockFigure.Parts(StanceId.Standing, soldier: true, WeaponPostureKind.Aimed);
        float rifle = Length(aimed[BlockFigure.WeaponIndex]);
        var pistol = BlockFigure.Held(aimed, HeldLook.Pistol, WeaponPostureKind.Aimed);
        Assert.Equal(aimed.Length, pistol.Length);
        Assert.InRange(Length(pistol[BlockFigure.WeaponIndex]), 0.18f, 0.26f);
        Assert.True(Vector3.Distance(BlockFigure.Ends(pistol[7]).B, BlockFigure.Ends(pistol[9]).B) < 0.10f, "both hands on the pistol");
        // 🔒 user, 2026-10-30 — aimed: both arms forward, the hands at shoulder height, the pistol level; at ease: both hands lowered, still on it,
        //   the muzzle down (⛔ was: his hands on his chest in every posture)
        {
            var chest = (BlockFigure.Ends(aimed[6]).A + BlockFigure.Ends(aimed[8]).A) / 2f;
            var hand = BlockFigure.Ends(pistol[9]).B;
            Assert.True(hand.X - chest.X > 0.40f, $"aimed: the hands out in front ({hand.X - chest.X:F2} m)");
            Assert.InRange(hand.Z - chest.Z, -0.12f, 0.06f);
            var (s, m) = BlockFigure.Ends(pistol[BlockFigure.WeaponIndex]);
            Assert.True(MathF.Abs(m.Z - s.Z) < 0.03f && m.X > s.X, "aimed: the pistol level, pointing forward");

            var easeParts = BlockFigure.Parts(StanceId.Standing, soldier: true, WeaponPostureKind.AtEase);
            var ease = BlockFigure.Held(easeParts, HeldLook.Pistol, WeaponPostureKind.AtEase);
            var easeChest = (BlockFigure.Ends(easeParts[6]).A + BlockFigure.Ends(easeParts[8]).A) / 2f;
            var low = BlockFigure.Ends(ease[9]).B;
            Assert.True(easeChest.Z - low.Z > 0.30f, $"at ease: the hands lowered ({easeChest.Z - low.Z:F2} m below the shoulders)");
            Assert.True(Vector3.Distance(BlockFigure.Ends(ease[7]).B, low) < 0.10f, "at ease: still both hands on it");
            var (es, em) = BlockFigure.Ends(ease[BlockFigure.WeaponIndex]);
            Assert.True(em.Z < es.Z - 0.05f, "at ease: the muzzle down");
            // ⭐ CE-13487 — a policeman nobody threatens: in the holster at his right hip, neither hand on it
            var holstered = BlockFigure.Held(easeParts, HeldLook.HolsteredPistol, WeaponPostureKind.AtEase);
            var (hs, hm) = BlockFigure.Ends(holstered[BlockFigure.WeaponIndex]);
            Assert.True(hs.Y < 0f && hs.Z < easeChest.Z - 0.35f && hm.Z < hs.Z, $"at the right hip, muzzle down: {hs}");
            foreach (int hand2 in new[] { 7, 9 }) Assert.True(Vector3.Distance(BlockFigure.Ends(holstered[hand2]).B, hs) > 0.08f, "his hands are off it");
            Assert.True(Vector3.Distance(BlockFigure.Ends(holstered[7]).B, BlockFigure.Ends(holstered[9]).B) > 0.3f, "his arms hang at his sides");
        }
        Assert.True(Length(BlockFigure.Held(aimed, HeldLook.MachineGun, WeaponPostureKind.Aimed)[BlockFigure.WeaponIndex]) > rifle + 0.2f, "a machine gun is longer");
        Assert.Equal(PartShape.Cylinder, BlockFigure.Held(aimed, HeldLook.Rpg, WeaponPostureKind.Aimed)[BlockFigure.WeaponIndex].Shape);
        var atEase = BlockFigure.Parts(StanceId.Standing, soldier: true, WeaponPostureKind.AtEase);
        Assert.Equal(PartShape.Cylinder, BlockFigure.Held(atEase, HeldLook.Manpads, WeaponPostureKind.AtEase)[BlockFigure.WeaponIndex].Shape);   // not only aimed
        Assert.Same(atEase, BlockFigure.Held(atEase, HeldLook.Rifle, WeaponPostureKind.AtEase));

        // the mortar: nothing in his hands; fired, the hands go to the mouth of the tube standing in front of him; at ease they hang
        Assert.InRange(EntityBodyLayer3D.MortarMouth.X, 0.2f, 1.2f);
        Assert.InRange(EntityBodyLayer3D.MortarMouth.Z, 0.7f, 1.4f);
        var ready = BlockFigure.Parts(StanceId.Standing, soldier: true, WeaponPostureKind.Ready);
        var firing = BlockFigure.Held(ready, HeldLook.Mortar, WeaponPostureKind.Ready, EntityBodyLayer3D.MortarMouth);
        Assert.Equal(Vector3.Zero, firing[BlockFigure.WeaponIndex].Extent);
        float right = Vector3.Distance(BlockFigure.Ends(firing[9]).B, EntityBodyLayer3D.MortarMouth);
        Assert.True(right < 0.12f, $"his right hand at the tube's mouth ({right:F2} m)");
        var shoulderL = BlockFigure.Ends(firing[6]).A;   // the left arm reaches out toward it, as far as it goes
        Assert.True(Vector3.Distance(BlockFigure.Ends(firing[7]).B, EntityBodyLayer3D.MortarMouth)
                    < Vector3.Distance(shoulderL, EntityBodyLayer3D.MortarMouth) - 0.5f, "his left hand reaches toward it");
        var carrying = BlockFigure.Held(atEase, HeldLook.Mortar, WeaponPostureKind.AtEase);
        Assert.True(BlockFigure.Ends(carrying[7]).B.Z < 0.95f && BlockFigure.Ends(carrying[9]).B.Z < 0.95f, "at ease his hands hang");

        // the details: a machine gun's box and bipod, the slung launcher on his back, the mortar on his back at ease (and not when fired)
        var d = new List<PartDetail>();
        BlockFigure.WeaponDetails(HeldLook.MachineGun, HeldLook.Rifle, WeaponPostureKind.Ready, d);
        Assert.Equal(2, d.Count(x => x.Part == BlockFigure.WeaponIndex));
        d.Clear();
        BlockFigure.WeaponDetails(HeldLook.Rifle, HeldLook.Rpg, WeaponPostureKind.AtEase, d);
        Assert.Single(d, x => x.Part == BlockFigure.TorsoIndex);
        d.Clear();
        BlockFigure.WeaponDetails(HeldLook.Mortar, HeldLook.Rifle, WeaponPostureKind.AtEase, d);
        Assert.Equal(2, d.Count(x => x.Part == BlockFigure.TorsoIndex));
        d.Clear();
        BlockFigure.WeaponDetails(HeldLook.Mortar, HeldLook.Rifle, WeaponPostureKind.Ready, d);
        Assert.Empty(d);
    }

    /// <summary>
    /// ⭐ CE-1976 (bows BW-10; docs/designs/weapons/bows-visuals.svg) — the BOW and the CROSSBOW: category 14 says Bow, its round (arrow / bolt) says which; the figure draws a stave, a string and — aimed — the arrow DRAWN to the cheek
    /// (bow arm straight to the grip, string hand at the face); carried, the bow hangs in his left hand; a bow has a QUIVER on his back, a crossbow a bolt case at his hip.
    /// </summary>
    [Fact]
    public void CE1976_TheBowAndTheCrossbow_AreDrawn_TheStringDrawnToTheCheek_TheQuiverOnTheBack()
    {
        var db = Hrot.Map.Common.HrotEnvironment.CreateTkb();   // the whole catalogue: the archer, the crossbowman, the fun pack's warrior
        HeldLook Mount(long type, int i) => HeldWeapons.LookOf(db, db.GetByType(type)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[i]);
        Assert.Equal(HeldLook.Bow, Mount(TkbEntityTypes.Urban_Archer, 0));
        Assert.Equal(HeldLook.Crossbow, Mount(TkbEntityTypes.Urban_Crossbowman, 0));
        Assert.Equal(HeldLook.Bow, Mount(TkbEntityTypes.Fun_NativeWarrior, 0));          // the warrior's bow (his hatchet is the second mount)

        var aimed = BlockFigure.Parts(StanceId.Standing, soldier: true, WeaponPostureKind.Aimed);
        var bow = BlockFigure.Held(aimed, HeldLook.Bow, WeaponPostureKind.Aimed);
        Assert.True(bow.Length >= aimed.Length + 8, "a stave (4 limbs), a string (2), a point and the vanes are parts of his figure");
        var chest = (BlockFigure.Ends(aimed[6]).A + BlockFigure.Ends(aimed[8]).A) / 2f;
        var left = BlockFigure.Ends(bow[7]).B;      // the bow hand
        var right = BlockFigure.Ends(bow[9]).B;     // the string hand
        Assert.True(left.X - chest.X > 0.45f, $"the bow arm out in front ({left.X - chest.X:F2} m)");
        Assert.True(right.X - chest.X < 0.15f && MathF.Abs(right.Z - chest.Z) < 0.2f, "the string hand drawn back to the cheek");
        var (nock, point) = BlockFigure.Ends(bow[BlockFigure.WeaponIndex]);            // the arrow (the weapon part)
        Assert.True(Vector3.Distance(nock, right) < 0.05f && point.X > left.X - 0.15f, "the arrow runs from the string hand to the bow");
        float drawn = MathF.Abs(nock.X - left.X);
        var carried = BlockFigure.Held(BlockFigure.Parts(StanceId.Standing, soldier: true, WeaponPostureKind.AtEase), HeldLook.Bow, WeaponPostureKind.AtEase);
        var grip = BlockFigure.Ends(carried[7]).B;
        Assert.True(grip.Z < 1.0f, "carried: the bow hangs in his left hand at his side");
        Assert.True(carried.Length >= aimed.Length + 5 && drawn > 0.4f, "carried: stave and string, no arrow in the hand");

        var xbow = BlockFigure.Held(aimed, HeldLook.Crossbow, WeaponPostureKind.Aimed);
        Assert.True(xbow.Length >= aimed.Length + 6, "a prod (4), the string (2), a bolt");
        Assert.Equal(ColourRole.Wood, xbow[BlockFigure.WeaponIndex].Colour);

        var d = new List<PartDetail>();
        BlockFigure.WeaponDetails(HeldLook.Bow, HeldLook.Rifle, WeaponPostureKind.AtEase, d);
        Assert.Equal(6, d.Count(x => x.Part == BlockFigure.TorsoIndex));               // the quiver: three stepped boxes + three fletchings
        Assert.All(d, x => Assert.True(x.Centre.X < -0.5f, "on his BACK"));
        d.Clear();
        BlockFigure.WeaponDetails(HeldLook.Crossbow, HeldLook.Rifle, WeaponPostureKind.AtEase, d);
        Assert.Equal(2, d.Count(x => x.Part == BlockFigure.TorsoIndex));               // the bolt case at his hip
        d.Clear();
        BlockFigure.WeaponDetails(HeldLook.Rifle, HeldLook.Rifle, WeaponPostureKind.AtEase, d);
        Assert.Empty(d);                                                               // a rifleman has no quiver
        Assert.Same(aimed, BlockFigure.Held(aimed, HeldLook.Rifle, WeaponPostureKind.Aimed));
    }

    /// <summary>⭐ CE-1101 (docs/DESIGN_Map_3D_Mode.md §6r S-3) — faces VARY man by man and are repeatable: eye spacing, mouth width, brow
    /// weight, eye and lip colours; some grown men have a moustache or a beard, never a woman or a child.</summary>
    [Fact]
    public void CE1101_FacesVaryManByMan_AndOnlyGrownMenWearBeards()
    {
        var men = Enumerable.Range(1, 80).Select(s => Outfits.FaceOf(s, 200, woman: false, child: false)).ToArray();
        Assert.Contains(men, f => f.Beard == BeardKind.Beard);
        Assert.Contains(men, f => f.Beard == BeardKind.Moustache);
        Assert.Contains(men, f => f.Beard == BeardKind.None);
        Assert.True(men.Select(f => f.EyeColour).Distinct().Count() >= 4, "eye colours vary");
        Assert.True(men.Max(f => f.EyeSpacing) - men.Min(f => f.EyeSpacing) > 0.05f, "eye spacing varies");
        Assert.True(men.Max(f => f.MouthHalfWidth) - men.Min(f => f.MouthHalfWidth) > 0.05f, "mouths vary");
        Assert.All(men, f => Assert.InRange(f.EyeSpacing + 0.085f, 0f, 0.5f));   // an eye stays on the face
        Assert.All(Enumerable.Range(1, 80), s => Assert.Equal(BeardKind.None, Outfits.FaceOf(s, 1001, woman: true, child: false).Beard));
        Assert.All(Enumerable.Range(1, 80), s => Assert.Equal(BeardKind.None, Outfits.FaceOf(s, 1003, woman: false, child: true).Beard));
        Assert.Equal(Outfits.FaceOf(5, 200, false, false), Outfits.FaceOf(5, 200, false, false));
        Assert.Equal(Outfits.FaceOf(5, 200, false, false), Outfits.For(5, 200, soldier: true, child: false, null, Fdp.Core.ForceId.Friend).Face);
    }

    /// <summary>⭐ CE-1100 (docs/DESIGN_Map_3D_Mode.md §6q O-6) — personal cars of a type with no colour are not all the family blue: each car
    /// has a street colour (mostly white, black, silver, grey), repeatable per car; a car with its own colour keeps its hue, lighter or darker.</summary>
    [Fact]
    public void CE1100_PersonalCars_EachHaveTheirOwnPaint()
    {
        var blue = EntityBodyLayer3D.DefaultColour(VisualFamily.WheeledCar);
        var cars = Enumerable.Range(1, 80).Select(s => Outfits.CarColour(s, 1002, own: null)).ToArray();
        Assert.DoesNotContain(cars, c => c.Equals(blue));
        Assert.True(cars.Select(c => (c.R, c.G, c.B)).Distinct().Count() >= 6, "the paints vary");
        int neutral = cars.Count(c => Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B)) < 12);
        Assert.InRange(neutral, 40, 80);   // white, black, silver and grey are most of the street
        Assert.Equal(Outfits.CarColour(33, 1002, null), Outfits.CarColour(33, 1002, null));
        var red = new Hrot.Look.Rgba(180, 30, 30, 255);
        Assert.All(Enumerable.Range(1, 20).Select(s => Outfits.CarColour(s, 1002, red)), c => Assert.True(c.R > 3 * c.G, "a red car stays red"));
        Assert.Equal(VisualFamily.WheeledCar, EntityBodyLayer3D.Resolve(BuiltIn().GetByType(TkbEntityTypes.Urban_CivilianCar)).Family);
    }

    /// <summary>⭐ CE-1104 (docs/DESIGN_Map_3D_Mode.md §6t) — a team carry is found from the carrier's list and the derived tag: the casualty
    /// on a STRETCHER (held by the front man, the assistant his partner), the front man at its front handles, the assistant at its rear;
    /// a TWO-MAN weapon in the carry station with an assistant makes a front and a rear man too. The load is drawn MIDWAY between the
    /// pair at their hands, facing the front man's way. 📌 Before: the casualty fell to Free (drawn standing), the carrier to Carrying.</summary>
    [Fact]
    public void CE1104_ATeamCarry_IsFoundFromTheList_AndItsLoadHangsBetweenThePair()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsAssistingTag>();
            var front = Man(world, new Vector3(10f, 0f, 0f));
            var rear = Man(world, new Vector3(8f, 0f, 0f));
            var casualty = Man(world, new Vector3(9f, 0f, 0f), health: 20f);
            Carries(world, front, casualty, Fdp.Toolkit.Behavior.Components.CarryMode.Stretcher);
            var list = world.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(front);
            list.Assistant = rear;
            world.SetComponent(front, list);
            world.AddComponent(rear, new Fdp.Toolkit.Behavior.Components.IsAssistingTag { Carrier = front });

            var onIt = Carriage.Of(world, casualty, db);
            Assert.Equal((CarriageKind.OnStretcher, front, rear), (onIt.Kind, onIt.Holder, onIt.Partner));
            var atFront = Carriage.Of(world, front, db);
            Assert.Equal((CarriageKind.StretcherFront, rear), (atFront.Kind, atFront.Partner));
            var atRear = Carriage.Of(world, rear, db);
            Assert.Equal((CarriageKind.StretcherRear, front), (atRear.Kind, atRear.Holder));

            var frame = Carriage.TeamFrame(world.GetComponentRO<SimTransform>(front), world.GetComponentRO<SimTransform>(rear));
            Assert.True(Vector3.Distance(new Vector3(9f, 0f, Carriage.HandleHeight), frame.Translation) < 1e-4f, $"midway at the hands: {frame.Translation}");
            Assert.True(Vector3.TransformNormal(Vector3.UnitX, frame).X > 0.99f, "facing the front man's way");

            // a two-man weapon: the 120 mm mortar in the carry station, an assistant at its rear
            var crewFront = Man(world, new Vector3(20f, 0f, 0f));
            var crewRear = Man(world, new Vector3(18f, 0f, 0f));
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.WeaponSystemParams>()) world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Mountable>()) world.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            var mortar = world.CreateEntity();
            world.AddComponent(mortar, new SimTransform { Position = new Vector3(20f, 0f, 0f), Rotation = Quaternion.Identity });
            world.AddComponent(mortar, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1 }); world.AddComponent(mortar, new Fdp.Toolkit.Combat.Mountable { Portable = (byte)WeaponPortability.TwoMan });
            world.AddComponent(crewFront, new Fdp.Toolkit.Behavior.Components.PersonCarrier { CarrySpeedFactor = 0.5f, DragSpeedFactor = 0.3f });
            var crew = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 1, Assistant = crewRear };
            crew.Passengers[1] = mortar;
            world.AddComponent(crewFront, crew);
            world.AddComponent(crewRear, new Fdp.Toolkit.Behavior.Components.IsAssistingTag { Carrier = crewFront });
            var teamFront = Carriage.Of(world, crewFront, db);
            Assert.Equal((CarriageKind.TeamFront, mortar, crewRear), (teamFront.Kind, teamFront.Load, teamFront.Partner));
            var teamRear = Carriage.Of(world, crewRear, db);
            Assert.Equal((CarriageKind.TeamRear, crewFront, mortar), (teamRear.Kind, teamRear.Holder, teamRear.Load));
        }
    }

    /// <summary>⭐ CE-1104 (§6t T-b1 … T-b3) — the figures: on the litter he lies on his back with his head toward the front man and the
    /// litter's poles end at the handles; the front man's hands are behind him at the handles' height, the rear man's ahead of him.</summary>
    [Fact]
    public void CE1104_HeLiesOnTheLitter_AndTheirHandsAreOnItsHandles()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        Vector3 At(KitPart p, Vector3 unit) => Vector3.Transform(unit, p.BodyTransform(size));
        var litter = BlockFigure.OnLitter(soldier: true);
        Assert.True(At(litter[BlockFigure.HeadIndex], Vector3.Zero).X > At(litter[BlockFigure.TorsoIndex], Vector3.Zero).X, "his head toward the front man");
        Assert.Equal(FaceOn.Up, litter[BlockFigure.HeadIndex].Face);
        var poles = litter.Where(p => p.Colour == ColourRole.Metal && p.Extent.X * size.X > 1.5f).ToArray();
        Assert.Equal(2, poles.Length);
        Assert.All(poles, p => Assert.InRange(At(p, new Vector3(0.5f, 0f, 0f)).X, BlockFigure.LitterHalfLength - 0.01f, BlockFigure.LitterHalfLength + 0.01f));
        Assert.Single(litter, p => p.Colour == ColourRole.Canvas);

        var standing = BlockFigure.Parts(StanceId.Standing, true);
        var frontHand = At(BlockFigure.HandleArms(standing, front: true, soldier: true)[7], new Vector3(0.5f, 0f, 0f));   // the left forearm's end
        var rearHand = At(BlockFigure.HandleArms(standing, front: false, soldier: true)[7], new Vector3(0.5f, 0f, 0f));
        Assert.True(frontHand.X < -0.1f && MathF.Abs(frontHand.Z - Carriage.HandleHeight) < 0.02f, $"front hands behind him at the handles: {frontHand}");
        Assert.True(rearHand.X > 0.1f && MathF.Abs(rearHand.Z - Carriage.HandleHeight) < 0.02f, $"rear hands ahead of him: {rearHand}");
    }

    /// <summary>⭐ CE-1103 (docs/DESIGN_Map_3D_Mode.md §6s) — the AH-64 is an ATTACK helicopter, not a UH-60: its own kit (a chin gun on a
    /// turret, four rotor blades, a tail rotor, two rocket pods), sized by its TKB box; its rotors spool as a helicopter's.</summary>
    [Fact]
    public void CE1103_TheAh64_HasItsOwnKit_AChinGunTurret_AndRotors()
    {
        var look = EntityBodyLayer3D.Resolve(BuiltIn().GetByType(TkbEntityTypes.Heli_AH64));
        Assert.Equal(VisualFamily.AttackHelicopter, look.Family);
        Assert.Same(ShapeKits.AttackHelicopter, ShapeKits.For(VisualFamily.AttackHelicopter));
        Assert.Equal(new Vector3(17.73f, 14.63f, 3.87f), look.Size);
        var kit = ShapeKits.AttackHelicopter;
        Assert.True(kit.IsArticulated);
        Assert.Single(kit.Parts, p => p.Role == PartRole.Turret);
        Assert.Single(kit.Parts, p => p.Role == PartRole.Gun);
        Assert.Equal(2, kit.Parts.Count(p => p.Role == PartRole.Rotor));
        Assert.Equal(2, kit.Parts.Count(p => p.Role == PartRole.TailRotor));
        Assert.Equal(2, kit.Parts.Count(p => p.Shape == PartShape.Cylinder && p.Axis == PartAxis.X && p.Colour == ColourRole.Dark));   // the pods
        Assert.Equal(VisualFamily.Helicopter, EntityBodyLayer3D.Resolve(BuiltIn().GetByType(TkbEntityTypes.Heli_UH60)).Family);   // the UH-60 stays

        var motion = new MotionTracker();
        var e = new Entity(1, 1);
        float last = 0f;
        for (int k = 0; k < 120; k++)
            last = motion.Advance(e, new Vector3(0f, 0f, 30f), Quaternion.Identity, VisualFamily.AttackHelicopter, look.Size, k / 30.0, rotorTurning: true).Rotor;
        Assert.NotEqual(0f, last);   // its rotor turns
    }

    /// <summary>⭐ CE-1099 (§6q O-3) — the CivilianChild type is a person 1.25 m tall, drawn as a child; a grown pedestrian is not.</summary>
    [Fact]
    public void CE1099_TheChildType_IsASmallPerson_DrawnAsAChild()
    {
        var db = BuiltIn();
        var child = EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Civilian_Child));
        Assert.Equal(VisualFamily.Person, child.Family);
        Assert.True(child.Child);
        Assert.False(child.Soldier);
        Assert.InRange(child.Size.Z, 1.2f, 1.3f);
        var grown = EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Civilian_AdultMale));
        Assert.False(grown.Child);
        Assert.False(grown.TypeColoured);   // ⇒ his clothes come from the everyday palette, not the family green
    }

    /// <summary>
    /// ⭐⭐ CE-1162 (civilian U-1, docs/DESIGN_Civilians_And_Crowd_Control.md §8 U1-a) — the person kit comes from the CLASS: the new civilian
    /// family draws in clothes, a security-force officer in the navy police uniform with no camouflage whatever his side (unarmed until his
    /// type carries a weapon, B-5), an infantryman as before. 🔒 Before: a hard-coded <c>DIS Category == 1</c> drew the police officer as a
    /// civilian.
    /// </summary>
    [Fact]
    public void CE1162_ThePersonKit_ComesFromTheClass_PoliceWearTheirUniform_CiviliansTheirClothes()
    {
        var db = BuiltIn();
        var civilian = EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Civilian_AdultMale));
        var police = EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Security_Shield));
        Assert.Equal((VisualFamily.Person, PersonKit.Civilian, false), (civilian.Family, civilian.Kit, civilian.Soldier));
        Assert.Equal((VisualFamily.Person, PersonKit.Security, false), (police.Family, police.Kit, police.Soldier));   // stun grenades only
        var launcher = EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Security_Launcher));
        Assert.Equal((PersonKit.Security, true), (launcher.Kit, launcher.Soldier));   // a baton launcher is held: he carries it
        foreach (var t in db.GetAll())
            if (t.DisType.Kind == 3 && t.DisType.Category == 1 && EntityBodyLayer3D.Resolve(t).Family == VisualFamily.Person)
                Assert.Equal(PersonKit.Soldier, EntityBodyLayer3D.Resolve(t).Kit);   // every infantryman is still a soldier

        foreach (var side in new[] { ForceId.Neutral, ForceId.Friend, ForceId.Hostile })
        {
            var uniform = Outfits.For(7, TkbEntityTypes.Security_Shield, police.Soldier, false, null, side, police.Kit);
            Assert.Equal((Outfits.PoliceUniform, CamoPattern.None, Legwear.Trousers), (uniform.Top, uniform.Camo, uniform.Legwear));
        }
        var clothes = Outfits.For(7, TkbEntityTypes.Civilian_AdultMale, civilian.Soldier, false, null, ForceId.Neutral, civilian.Kit);
        Assert.NotEqual(Outfits.PoliceUniform, clothes.Top);
        Assert.False(clothes.Soldier);
    }

    /// <summary>⭐ CE-1162 (civilian U1-b, docs/DESIGN_Civilians_And_Crowd_Control.md §8) — the TYPE says an elderly person (backend F-4,
    /// <c>PersonDto.Age</c>): grey or white hair, long trousers or a skirt (never shorts), on every seed; a younger adult keeps his clothes.</summary>
    [Fact]
    public void CE1162_AnElderlyType_IsDressedAndGreyedAsOne()
    {
        var db = BuiltIn();
        var old = EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Civilian_Elderly));
        var adult = EntityBodyLayer3D.Resolve(db.GetByType(TkbEntityTypes.Civilian_AdultMale));
        Assert.Equal((true, false, false), (old.Elderly, adult.Elderly, old.Child));
        int grey = 0;
        for (long seed = 1; seed <= 40; seed++)
        {
            var o = Outfits.For(seed, TkbEntityTypes.Civilian_Elderly, false, false, null, ForceId.Neutral, old.Kit, old.Elderly);
            Assert.NotEqual(Legwear.Shorts, o.Legwear);
            float sat = MathF.Max(o.Hair.R, MathF.Max(o.Hair.G, o.Hair.B)) - MathF.Min(o.Hair.R, MathF.Min(o.Hair.G, o.Hair.B));
            Assert.True(sat <= 8f && o.Hair.R >= 130, $"seed {seed}: hair {o.Hair.R},{o.Hair.G},{o.Hair.B} is not grey");
            grey++;
        }
        Assert.Equal(40, grey);
    }

    /// <summary>⭐ CE-1164 (civilian U-3, §8 U3-a) — a COWERING civilian (backend F-3, <c>EffectState.Cowering</c>) is drawn crouched with
    /// his forearms over his head: as low as a crouch, and the only parts that differ from the crouch are the arms, which reach above his
    /// head's middle. A soldier never cowers in the drawing; the 2-D line says COWERING.</summary>
    [Fact]
    public void CE1164_ACoweringCivilian_CrouchesWithHisArmsOverHisHead()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });
            var man = Man(world, new Vector3(0f, 0f, 0f));
            Assert.False(EntityBodyLayer3D.Cowers(world, man, soldier: false));
            Assert.True(Fdp.Toolkit.Combat.Effects.SetCowering(world, man, true));
            Assert.True(EntityBodyLayer3D.Cowers(world, man, soldier: false));
            Assert.False(EntityBodyLayer3D.Cowers(world, man, soldier: true));
            Assert.Equal("COWERING", Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Text(world, man));
            Assert.True(Fdp.Toolkit.Combat.Effects.SetCowering(world, man, false));
            Assert.False(EntityBodyLayer3D.Cowers(world, man, soldier: false));
        }

        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var crouched = BlockFigure.Parts(StanceId.Crouched, soldier: false);
        var cower = BlockFigure.Cower;
        Assert.Equal(crouched.Length, cower.Length);
        Assert.InRange(Top(cower, size), Top(crouched, size) - 0.05f, Top(crouched, size) + 0.15f);
        float headMid = Vector3.Transform(Vector3.Zero, cower[BlockFigure.HeadIndex].BodyTransform(size)).Z;
        var arms = Enumerable.Range(0, cower.Length).Where(i => cower[i] != crouched[i]).ToList();
        Assert.NotEmpty(arms);
        Assert.All(arms, i => Assert.NotEqual(BlockFigure.HeadIndex, i));
        Assert.True(arms.Max(i => Top([cower[i]], size)) > headMid, "the hands are not over the head");
    }

    /// <summary>⭐ CE-1166 (civilian U-6, docs/DESIGN_Civilians_And_Crowd_Control.md §8.7) — each gesture changes ONLY the four arm parts
    /// of a standing and of a crouched figure (the frame's acceptance: the arm boxes differ from the stance's), None changes nothing, a
    /// soldier's rifle is slung, and HoldSign alone adds the pole and a board above his head.</summary>
    [Theory]
    [InlineData(BlockFigure.ArmGesture.HandsUp)]
    [InlineData(BlockFigure.ArmGesture.FistRaised)]
    [InlineData(BlockFigure.ArmGesture.HoldSign)]
    [InlineData(BlockFigure.ArmGesture.Waving)]
    [InlineData(BlockFigure.ArmGesture.Throwing)]
    [InlineData(BlockFigure.ArmGesture.Warning)]
    public void CE1166_EachGesture_ChangesOnlyTheArms(BlockFigure.ArmGesture gesture)
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        foreach (var (stance, crouched) in new[] { (StanceId.Standing, false), (StanceId.Crouched, true) })
        {
            var plain = BlockFigure.Parts(stance, soldier: false);
            Assert.Same(plain, BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.None, crouched, false));
            var shown = BlockFigure.GestureArms(plain, gesture, crouched, soldier: false);
            int extra = gesture == BlockFigure.ArmGesture.HoldSign ? BlockFigure.PlacardParts : 0;
            Assert.Equal(plain.Length + extra, shown.Length);
            var changed = Enumerable.Range(0, plain.Length).Where(i => plain[i] != shown[i]).ToList();
            Assert.Equal(Enumerable.Range(BlockFigure.TorsoIndex + 2, 4), changed);   // the four arm parts, nothing else
            if (gesture == BlockFigure.ArmGesture.HoldSign)
                Assert.True(Top(shown[^1..], size) > Top(plain, size) + 0.3f, $"{stance}: the board is not above his head");

            var armed = BlockFigure.Parts(stance, soldier: true);
            var slung = BlockFigure.GestureArms(armed, gesture, crouched, soldier: true);
            Assert.NotEqual(armed[BlockFigure.WeaponIndex], slung[BlockFigure.WeaponIndex]);
        }
    }

    /// <summary>⭐ CE-1166 (§8.7 U6-b) — the drawing's names ARE backend's (B-6 <c>GestureKind</c>), name for name and byte for byte, so
    /// the cast in <c>Gestured</c> cannot drift: a gesture added on one side fails here. ⭐ CE-1308 — the IDLE kinds (behaviors' CE-2368,
    /// <c>Gestures.IsIdle</c>) are moods, not arm poses: they never reach the cast (<c>BlockFigure.IdleArms</c> draws them), so the ACTS are
    /// what must match; a new kind that is neither an act here nor idle still fails.</summary>
    [Fact]
    public void CE1166_TheDrawingsGestures_AreBackendsGestures_ByteForByte()
    {
        var acts = Enum.GetValues<Fdp.Toolkit.Combat.GestureKind>().Where(k => !Fdp.Toolkit.Combat.Gestures.IsIdle(k)).Select(k => k.ToString());
        Assert.Equal(acts, Enum.GetNames<BlockFigure.ArmGesture>());
        foreach (var kind in Enum.GetValues<Fdp.Toolkit.Combat.GestureKind>().Where(k => !Fdp.Toolkit.Combat.Gestures.IsIdle(k)))
            Assert.Equal(kind.ToString(), ((BlockFigure.ArmGesture)(byte)kind).ToString());
    }

    /// <summary>⭐ <c>CE-13405</c> — a talking, pointing or yelling man is drawn with his own arms (never the throw's wind-up) and is labelled so; the three values are
    /// pinned, they are on the wire. 🔴 Red-proof: a pose removed ⇒ it is drawn as the wind-up.</summary>
    [Fact]
    public void CE13405_TalkPointAndYell_HaveTheirOwnArms_AndWords()
    {
        var plain = BlockFigure.Parts(StanceId.Standing, soldier: false);
        KitPart[] Arms(BlockFigure.ArmGesture g) => BlockFigure.GestureArms(plain, g, false, false);
        var windUp = Arms(BlockFigure.ArmGesture.Throwing);
        int right = BlockFigure.TorsoIndex + 5;
        foreach (var g in new[] { BlockFigure.ArmGesture.Talking, BlockFigure.ArmGesture.Pointing, BlockFigure.ArmGesture.Yelling })
        {
            Assert.NotEqual(plain[right], Arms(g)[right]);
            Assert.NotEqual(windUp[right], Arms(g)[right]);
        }
        Assert.True(Arms(BlockFigure.ArmGesture.Pointing)[right].Centre.X > 0.3f, "the forearm reaches out toward the other man");
        Assert.Equal((18, 19, "SITTING", "TALKING"), ((int)Fdp.Toolkit.Combat.GestureKind.Sitting, (int)Fdp.Toolkit.Combat.GestureKind.SittingTalking,
            Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.GestureWord(Fdp.Toolkit.Combat.GestureKind.Sitting), Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.GestureWord(Fdp.Toolkit.Combat.GestureKind.SittingTalking)));
        Assert.Equal((15, 16, 17), ((int)Fdp.Toolkit.Combat.GestureKind.Talking, (int)Fdp.Toolkit.Combat.GestureKind.Pointing, (int)Fdp.Toolkit.Combat.GestureKind.Yelling));
        string? Word(Fdp.Toolkit.Combat.GestureKind k) => Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.GestureWord(k);
        Assert.Equal(("TALKING", "POINTING", "YELLING"), (Word(Fdp.Toolkit.Combat.GestureKind.Talking), Word(Fdp.Toolkit.Combat.GestureKind.Pointing), Word(Fdp.Toolkit.Combat.GestureKind.Yelling)));
    }

    /// <summary>⭐ <c>CE-13375</c> — a cuffed man's hands are behind him and the map says CUFFED. 🔴 Red-proof: the Cuffed pose removed ⇒ he is drawn mid-throw.</summary>
    [Fact]
    public void CE13375_ACuffedMan_HasHisHandsBehindHim_AndIsLabelledSo()
    {
        var plain = BlockFigure.Parts(StanceId.Standing, soldier: false);
        var cuffed = BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.Cuffed, false, false);
        foreach (var i in new[] { BlockFigure.TorsoIndex + 3, BlockFigure.TorsoIndex + 5 })
        {
            var forearm = cuffed[i];
            Assert.NotEqual(plain[i], forearm);
            Assert.True(forearm.Centre.X < -0.1f && forearm.Centre.Z < 1.3f, $"the forearm is behind him, low: {forearm.Centre}");
        }
        Assert.Same(plain, BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.Treating, false, false));
        Assert.Equal("CUFFED", Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.GestureWord(Fdp.Toolkit.Combat.GestureKind.Cuffed));
    }

    /// <summary>⭐ CE-1195 — a man who has just thrown (a shot from his hands mount) is drawn mid-throw for <c>ThrowSeconds</c>: the
    /// throwing hand sweeps from behind his shoulder (the wind-up) to in front of him and lower (the follow-through); a rifle shot, an old
    /// throw or a man carried draws no throw. 🔒 User, live, 2026-10-19: <i>"there is no animation for person throwing stone"</i>.</summary>
    [Fact]
    public void CE1195_AThrow_SweepsTheArmFromTheWindUpToTheFollowThrough()
    {
        var plain = BlockFigure.Parts(StanceId.Standing, soldier: false);
        Vector3 Hand(KitPart[] parts) => parts[BlockFigure.TorsoIndex + 5].Centre;   // the right forearm
        var windUp = Hand(BlockFigure.ThrowArms(plain, false, false, 0f));
        var through = Hand(BlockFigure.ThrowArms(plain, false, false, 1f));
        Assert.True(windUp.X < 0f, $"the wind-up: the hand behind him ({windUp})");
        Assert.True(through.X > 0.05f && through.Z < windUp.Z, $"the follow-through: in front and lower ({through})");

        var (world, db) = HeldWorld();
        using (world)
        {
            Fdp.Toolkit.Combat.PersonHands.EnsureOnPersons(db);   // as HrotEnvironment.CreateTkb does: every person has hands
            world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var man = Man(world, Vector3.Zero, type: TkbEntityTypes.Infantry_Rifleman);
            int hands = Fdp.Toolkit.Combat.PersonHands.MountIndex(world, man);
            Assert.True(hands > 0, "a rifleman has his hands mount after his rifle");
            var shots = Hrot.UI.Common.Effects.RecentShots.In(world);
            shots.Record(man, hands, 10.0);
            var mid = EntityBodyLayer3D.Thrown(world, man, false, FigureCarriage.Free, plain, 10.3);
            Assert.NotEqual(plain, mid);
            Assert.Same(plain, EntityBodyLayer3D.Thrown(world, man, false, FigureCarriage.Free, plain, 10.0 + BlockFigure.ThrowSeconds + 0.1));   // over
            Assert.Same(plain, EntityBodyLayer3D.Thrown(world, man, false, new FigureCarriage(CarriageKind.Carrying), plain, 10.3));            // his arms are busy
            shots.Record(man, 0, 20.0);                                                                                                          // his rifle
            Assert.Same(plain, EntityBodyLayer3D.Thrown(world, man, false, FigureCarriage.Free, plain, 20.2));
        }
    }

    /// <summary>
    /// ⭐ CE-1169 (People Display §5 U7) — what he holds that is not his weapon (the replicated <c>HeldItem</c>): the phone at his ear while
    /// he stands and in front of him while he walks (a slab in the hand), the binoculars up at his eyes in both hands (a box between them),
    /// a throwable low in the right hand with its round as its munition looks; a soldier's rifle slung meanwhile; a carried or cowering man,
    /// or nothing held, draws the figure as it is. ✅ Red-proof: <c>HeldItemShown</c> returning the parts untouched.
    /// </summary>
    [Fact]
    public void CE1169_APhoneAtTheEar_BinocularsAtTheEyes_AStoneInTheHand()
    {
        var plain = BlockFigure.Parts(StanceId.Standing, soldier: false);
        Vector3 HandR(KitPart[] parts) => parts[BlockFigure.TorsoIndex + 5].Centre * new Vector3(0.35f, 0.55f, 1.8f);   // metres
        Vector3 HandL(KitPart[] parts) => parts[BlockFigure.TorsoIndex + 3].Centre * new Vector3(0.35f, 0.55f, 1.8f);
        var Phone = Fdp.Toolkit.Combat.Components.HeldItemKind.Phone;
        var Bino = Fdp.Toolkit.Combat.Components.HeldItemKind.Binoculars;
        var Stone = Fdp.Toolkit.Combat.Components.HeldItemKind.Throwable;

        var call = BlockFigure.HeldItemArms(plain, Phone, crouched: false, soldier: false, walking: false);
        var look = BlockFigure.HeldItemArms(plain, Phone, crouched: false, soldier: false, walking: true);
        Assert.True(HandR(call).Z > 1.35f, $"at his ear: the forearm up by his head ({HandR(call)})");
        Assert.True(HandR(look).Z < 1.25f && HandR(look).X > 0.1f, $"walking: in front of him, low ({HandR(look)})");
        Assert.Equal(plain.Length + 1, call.Length);                                                             // the phone
        var bino = BlockFigure.HeldItemArms(plain, Bino, false, false, false);
        Assert.True(HandR(bino).Z > 1.4f && HandL(bino).Z > 1.4f, $"both hands up at his eyes ({HandL(bino)}, {HandR(bino)})");
        Assert.Equal(plain.Length + 1, bino.Length);                                                             // the binoculars
        var bag = BlockFigure.HeldItemArms(plain, Fdp.Toolkit.Combat.Components.HeldItemKind.Bag, false, false, walking: true);   // ⭐ CE-13381 — a bag hangs from his hand
        Assert.Equal(plain.Length + 1, bag.Length);
        var stone = BlockFigure.HeldItemArms(plain, Stone, false, false, false);
        Assert.True(HandR(stone).Z < 1.3f && HandR(stone).X > 0.05f, $"low and ready ({HandR(stone)})");
        Assert.Equal(plain.Length, stone.Length);                                                                // its round is a detail
        var round = BlockFigure.ThrowableDetail(stone, 0.08f, 0.07f, new Raylib_cs.Color(130, 128, 120, 255));
        Assert.NotNull(round);
        Assert.Equal(BlockFigure.TorsoIndex + 5, round!.Value.Part);
        Assert.True(round.Value.Centre.X > 0.5f, "beyond the end of the forearm: in the hand");
        Assert.Same(plain, BlockFigure.HeldItemArms(plain, Fdp.Toolkit.Combat.Components.HeldItemKind.None, false, false, false));

        var armed = BlockFigure.Parts(StanceId.Standing, soldier: true, WeaponPostureKind.Ready);
        var slung = BlockFigure.HeldItemArms(armed, Bino, false, soldier: true, walking: false)[BlockFigure.WeaponIndex];
        Assert.True(slung.Centre.X < 0f, $"a soldier's rifle slung on his back ({slung.Centre})");

        var (world, _) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            var man = Man(world, Vector3.Zero);
            world.AddComponent(man, new Fdp.Toolkit.Combat.Components.WeaponPosture { HeldItem = Phone });
            var (shown, item) = EntityBodyLayer3D.HeldItemShown(world, man, false, FigureCarriage.Free, plain, MotionPose.Still);
            Assert.Equal(Phone, item);
            Assert.NotEqual(plain, shown);
            Assert.Same(plain, EntityBodyLayer3D.HeldItemShown(world, man, false, new FigureCarriage(CarriageKind.Carrying), plain, MotionPose.Still).Parts);   // busy
            world.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponPosture>(man).HeldItem = Fdp.Toolkit.Combat.Components.HeldItemKind.Weapon;
            Assert.Same(plain, EntityBodyLayer3D.HeldItemShown(world, man, false, FigureCarriage.Free, plain, MotionPose.Still).Parts);         // his weapon: Held's
        }
    }

    /// <summary>
    /// ⭐ CE-1173 / CE-1174 (People Display §5 U12, U13) — a held weapon's colour tells the truth: a mount that LOOKS like a rifle or pistol
    /// and names no round is a toy (orange — covered whole), one that fires only non-lethal rounds (the baton launcher) wears a yellow band;
    /// a rifle, the hands and a grenade wear nothing; a weapon-system TYPE with a toy mount is drawn orange. ✅ Red-proof: <c>IsToy</c> ⇒
    /// false.
    /// </summary>
    [Fact]
    public void CE1173_CE1174_AToyIsOrange_ABatonLauncherHasAYellowBand()
    {
        var toy = new WeaponMountDto { Category = WeaponCategory.SmallArms, Appearance = new ItemAppearanceDto { Look = ItemLook.Rifle, Lethal = true } };
        var oldMount = new WeaponMountDto { Category = WeaponCategory.SmallArms };   // names no round, states no look: a weapon
        Assert.True(HeldWeapons.IsToy(toy));
        Assert.False(HeldWeapons.IsToy(oldMount));

        var (world, db) = HeldWorld();
        using (world)
        {
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(db);   // the rounds' warheads (production registers them with every catalogue)
            world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            Assert.Equal(HeldMarking.Toy, HeldWeapons.MarkingOf(world, toy));
            Assert.Equal(HeldMarking.None, HeldWeapons.MarkingOf(world, oldMount));
            var launcher = new WeaponMountDto { Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)TkbEntityTypes.Munition_BatonRound };
            Assert.Equal(HeldMarking.LessLethal, HeldWeapons.MarkingOf(world, launcher));
            var rifle = new WeaponMountDto { Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)TkbEntityTypes.Munition_556Ball };
            Assert.Equal(HeldMarking.None, HeldWeapons.MarkingOf(world, rifle));
            Assert.Equal(HeldMarking.None, HeldWeapons.MarkingOf(world, Fdp.Toolkit.Combat.PersonHands.Mount()));
        }
        var into = new List<PartDetail>();
        BlockFigure.MarkingDetail(HeldMarking.Toy, into);
        BlockFigure.MarkingDetail(HeldMarking.LessLethal, into);
        BlockFigure.MarkingDetail(HeldMarking.None, into);
        Assert.Equal(2, into.Count);
        Assert.All(into, d => Assert.Equal(BlockFigure.WeaponIndex, d.Part));
        Assert.Equal(BlockFigure.ToyOrange.ToRgba(), into[0].Colour);
        Assert.True(into[0].Extent.X > 1f, "the toy covered whole");
        Assert.Equal(BlockFigure.LessLethalYellow.ToRgba(), into[1].Colour);
        Assert.True(into[1].Extent.X < 0.3f, "a band, not a cover");

        Assert.True(db.TryGetByType(TkbEntityTypes.WeaponSystem_PickUpRifle, out var pickUp));
        var toyType = new TkbTemplate("Toy rifle", 99_616) { DisType = pickUp!.DisType };
        toyType.AddDescriptor(new WeaponSuiteDto { Mounts = { toy } });
        Assert.True(EntityBodyLayer3D.Resolve(toyType).Toy);
        Assert.False(EntityBodyLayer3D.Resolve(pickUp).Toy);
    }

    /// <summary>
    /// ⭐ CE-1172 (People Display §5 U11) — the police look: a police officer's head wears a peaked cap (crown, white band, black peak), the
    /// shield man a riot helmet with a visor; his outfit carries a vest, two pouches and a belt; the baton man holds a baton, the shield man
    /// a shield — from his type. 🔒 Live, 2026-10-20: <i>"Police officer not rendered with baton even if he is hittingn someone."</i>
    /// ✅ Red-proof: <c>PoliceKit</c> returning the parts untouched.
    /// </summary>
    [Fact]
    public void CE1172_ThePoliceLook_CapOrRiotHelmet_VestAndBelt_BatonOrShield()
    {
        Assert.Contains(BlockFigure.PoliceHead(riot: false), p => p.Shade == FaceShade.Peak);
        Assert.Contains(BlockFigure.PoliceHead(riot: false), p => p.Shade == FaceShade.CapBand);
        Assert.Contains(BlockFigure.PoliceHead(riot: true), p => p.Shade == FaceShade.Visor);
        Assert.Equal(Outfits.CapBand.ToColor(), EntityBodyLayer3D.FaceColour(FaceShade.CapBand, Outfits.PoliceUniform.ToColor()));

        var baton = Outfits.For(7, TkbEntityTypes.Security_Baton, soldier: false, child: false, own: null, ForceId.Friend, PersonKit.Security);
        var shield = Outfits.For(7, TkbEntityTypes.Security_Shield, soldier: false, child: false, own: null, ForceId.Friend, PersonKit.Security);
        Assert.True(baton.Police && !baton.Riot);
        Assert.True(shield.Police && shield.Riot);
        var details = new List<PartDetail>();
        Outfits.Details(baton, 7, details);
        Assert.Contains(details, d => d.Colour.Equals(Outfits.PoliceBelt));
        Assert.Contains(details, d => d.Colour.Equals(Outfits.PoliceVest));
        var civilian = Outfits.For(7, TkbEntityTypes.Civilian_AdultMale, false, false, null, ForceId.Neutral);
        Assert.False(civilian.Police);

        var plain = BlockFigure.Parts(StanceId.Standing, soldier: false);
        var (world, _) = HeldWorld();
        using (world)
        {
            var man = Man(world, Vector3.Zero, type: TkbEntityTypes.Security_Baton);
            var withBaton = EntityBodyLayer3D.PoliceKit(world, man, TkbEntityTypes.Security_Baton, FigureCarriage.Free, plain);
            Assert.Equal(plain.Length + 1, withBaton.Length);
            var stick = withBaton[^1].Centre * new Vector3(0.35f, 0.55f, 1.8f);
            Assert.True(stick.Z < 0.9f && stick.Y < 0f, $"the baton hangs from his right hand ({stick})");
            var withShield = EntityBodyLayer3D.PoliceKit(world, man, TkbEntityTypes.Security_Shield, FigureCarriage.Free, plain);
            Assert.True(withShield[^1].Centre.X > 0f && withShield[^1].Centre.Y > 0f, "the shield in front of his left side");
            Assert.Same(plain, EntityBodyLayer3D.PoliceKit(world, man, TkbEntityTypes.Security_Launcher, FigureCarriage.Free, plain));
            Assert.Same(plain, EntityBodyLayer3D.PoliceKit(world, man, TkbEntityTypes.Security_Baton, new FigureCarriage(CarriageKind.Carrying), plain));
        }
    }

    /// <summary>
    /// ⭐⭐ CE-1309 (docs/DESIGN_People_Display.md §7e U20) — the MIND-STATE bar: a soldier's stress fills a row right under his health bar,
    /// with a white tick at his BREAKING POINT (his effective nerve — the brain's own <c>Stresses.BreakLevel</c>), slate blue calm, amber
    /// nervous (from 0.4 of the way to breaking), red and BROKEN once broken; a civilian's fear (his own state, else the replicated quarter);
    /// nothing for a calm man, a man down, or with the "Mind state" layer off.
    /// 🔒 User, 2026-10-24: "maybe as some bar chart floating above soldier's head".
    /// 🔴 Red-proofs (each red): the tick at the fill, not his breaking point · nervous only at the breaking point · no replicated-fear
    /// fallback. ⚠ The layer-off case stays green with the gizmo's own layer check removed: the buffer refuses a hidden layer at emit
    /// (CE-1071), so that check only saves work — the layer switch is guarded there, not here.
    /// </summary>
    [Fact]
    public void CE1309_TheMindStateBar_StressWithHisBreakingPoint_ACiviliansFear_OnItsOwnLayer()
    {
        var (world, _) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Behavior.Components.Stress>();
            world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CombatTemperament>();
            world.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            world.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            Entity Person(int net, Vector3 at)
            {
                var m = Man(world, at);
                world.AddComponent(m, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Pedestrian });
                world.AddComponent(m, new Fdp.Toolkit.Replication.Components.NetworkIdentity(net));
                return m;
            }
            var B = Hrot.Common.Diagnostics.Gizmos.MindBand.None;
            var soldier = Person(2001, Vector3.Zero);
            // nerve 0.5, obedience 0 — he acts out his nerve: breaking point 0.5, nervous from 0.2
            world.AddComponent(soldier, new Fdp.Toolkit.Behavior.Components.CombatTemperament
            {
                Nerve = 0.5f, Obedience = 0f,
                Set = Fdp.Toolkit.Behavior.Components.CombatTemperament.NerveSet | Fdp.Toolkit.Behavior.Components.CombatTemperament.ObedienceSet,
            });
            Assert.Equal(B, Hrot.Common.Diagnostics.Gizmos.MindStateBar.Of(world, soldier).Band);                      // never stressed: nothing

            world.AddComponent(soldier, new Fdp.Toolkit.Behavior.Components.Stress { Level = 0.1f });
            var (fill, tick, band) = Hrot.Common.Diagnostics.Gizmos.MindStateBar.Of(world, soldier);
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MindBand.Calm, band);
            Assert.Equal(0.1f, fill, 3);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.Stresses.BreakLevel(world, soldier), tick, 3);              // the tick is his breaking point
            Assert.Equal(0.5f, tick, 3);

            world.SetComponent(soldier, new Fdp.Toolkit.Behavior.Components.Stress { Level = 0.3f });
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MindBand.Nervous, Hrot.Common.Diagnostics.Gizmos.MindStateBar.Of(world, soldier).Band);
            world.SetComponent(soldier, new Fdp.Toolkit.Behavior.Components.Stress { Level = 0.55f, Broken = 1 });
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MindBand.Broken, Hrot.Common.Diagnostics.Gizmos.MindStateBar.Of(world, soldier).Band);
            world.SetComponent(soldier, new Fdp.Toolkit.Behavior.Components.Stress { Level = 0.005f });
            Assert.Equal(B, Hrot.Common.Diagnostics.Gizmos.MindStateBar.Of(world, soldier).Band);                      // calmed down: nothing

            // a civilian: his own fear on the brain node, else the replicated quarter
            var civilian = Person(2002, new Vector3(5f, 0f, 0f));
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Fear>()) world.RegisterComponent<Fdp.Toolkit.Creatures.Fear>();   // ⭐ CE-4628 — his fear is the shared Fear
            world.AddComponent(civilian, new Fdp.Toolkit.Civilians.CivilianState());
            world.AddComponent(civilian, new Fdp.Toolkit.Creatures.Fear { Value = 0.7f });
            var fear = Hrot.Common.Diagnostics.Gizmos.MindStateBar.Of(world, civilian);
            Assert.Equal((0.7f, -1f, Hrot.Common.Diagnostics.Gizmos.MindBand.Fear), (MathF.Round(fear.Fill, 3), fear.Tick, fear.Band));
            var onAPlayer = Person(2003, new Vector3(10f, 0f, 0f));
            Fdp.Toolkit.Creatures.Demeanours.SetMood(world, onAPlayer, Fdp.Toolkit.Civilians.CivilianMode.Routine, fear: 0.5f, anger: 0f);
            Assert.Equal(0.5f, Hrot.Common.Diagnostics.Gizmos.MindStateBar.Of(world, onAPlayer).Fill, 3);

            // the gizmo: a card row right under the health bar, on its own layer; BROKEN under it
            Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive[] Emit(Entity who, bool layerOn)
            {
                var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
                var mask = new Fdp.Toolkit.Diagnostics.Gizmos.LayerMask256();
                mask.SetBit(Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.Labels);   // ⭐ CE-1955 — the card itself (CE-4582 D-6: a row with no card is inert)
                if (layerOn) mask.SetBit(Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.MindState);
                buffer.SetActiveLayers(mask);
                new Hrot.Common.Diagnostics.Gizmos.MindStateGizmo().Draw(world, who, buffer);
                return buffer.GetFrame().ToArray();
            }
            world.SetComponent(soldier, new Fdp.Toolkit.Behavior.Components.Stress { Level = 0.55f, Broken = 1 });
            Assert.Empty(Emit(soldier, layerOn: false));                                                                  // the layer is off: nothing
            var prims = Emit(soldier, layerOn: true);
            Assert.All(prims, p => Assert.Equal(Fdp.Toolkit.Diagnostics.Gizmos.CoordinateSpace.EntityCard, p.Space));
            Assert.All(prims, p => Assert.Equal(2001, p.AnchorIndex));
            Assert.All(prims, p => Assert.Equal(Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.MindState, p.DebugLayer));
            var bar = prims.Where(p => p.ZIndex == Hrot.Common.Diagnostics.Gizmos.MindStateGizmo.Row).ToArray();
            Assert.Equal(3, bar.Length);                                                                                  // back, fill, tick
            Assert.True(Hrot.Common.Diagnostics.Gizmos.MindStateGizmo.Row > Hrot.Common.Diagnostics.Gizmos.HealthBarGizmo.Row
                     && Hrot.Common.Diagnostics.Gizmos.MindStateGizmo.Row < 20, "right under the health bar, above the name");
            Assert.Equal(0.5f, bar[2].BoxCenterX, 3);                                                                     // the tick at his breaking point
            Assert.Equal("BROKEN", prims.Single(p => p.ZIndex == Hrot.Common.Diagnostics.Gizmos.MindStateGizmo.BrokenRow).TextContent.ToString());
            Assert.Equal(2, Emit(civilian, layerOn: true).Length);                                                         // a civilian: back and fill, no tick

            world.SetComponent(soldier, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
            Assert.Empty(Emit(soldier, layerOn: true));                                                                   // a man down: nothing
        }
    }

    /// <summary>
    /// ⭐ CE-1176 / CE-1177 (People Display §5 U15, U16) — ONE mark per person, by the priority rule: what he says (G1's Utterance, fading
    /// over its last half second; the police warning gesture counts) beats how he feels (pain, then anger, fear, alarm — G2's Mood (was Demeanour),
    /// from the second quarter); calm and silent shows nothing. His FACE shows the feeling whatever he says. ✅ Red-proof: speech checked
    /// after the mood ⇒ the insult case shows anger.
    /// </summary>
    [Fact]
    public void CE1176_CE1177_OneMarkPerPerson_SpeechFirst_ThenHowHeFeels_AndHisFace()
    {
        var (world, _) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Civilians.Utterance>();
            world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });
            var M = Hrot.Common.Diagnostics.Gizmos.MarkKind.None;
            var man = Man(world, Vector3.Zero);
            Assert.Equal(M, Hrot.Common.Diagnostics.Gizmos.Marks.Of(world, man, 10.0).Kind);                      // calm and silent

            Fdp.Toolkit.Creatures.Demeanours.SetMood(world, man, Fdp.Toolkit.Civilians.CivilianMode.Routine, fear: 0.8f, anger: 0f);
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MarkKind.Fear, Hrot.Common.Diagnostics.Gizmos.Marks.Of(world, man, 10.0).Kind);
            Fdp.Toolkit.Creatures.Demeanours.SetMood(world, man, Fdp.Toolkit.Civilians.CivilianMode.Riot, fear: 0.8f, anger: 0.6f);
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MarkKind.Anger, Hrot.Common.Diagnostics.Gizmos.Marks.Of(world, man, 10.0).Kind);   // anger before fear

            Fdp.Toolkit.Civilians.Utterances.Say(world, man, Fdp.Toolkit.Civilians.UtteranceKind.Insult, Entity.Null, now: 10.0, seconds: 2f);
            var (kind, alpha) = Hrot.Common.Diagnostics.Gizmos.Marks.Of(world, man, 10.5);
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MarkKind.Insult, kind);                                     // speech wins
            Assert.Equal(1f, alpha);
            Assert.Equal(0.5f, Hrot.Common.Diagnostics.Gizmos.Marks.Of(world, man, 11.75).Alpha, 3);               // fading its last half second
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MarkKind.Anger, Hrot.Common.Diagnostics.Gizmos.Marks.Of(world, man, 12.0).Kind);   // over: his mood again
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MarkKind.Anger, Hrot.Common.Diagnostics.Gizmos.Marks.MoodOf(world, man));       // the face, whatever he says

            Fdp.Toolkit.Civilians.Utterances.Say(world, man, Fdp.Toolkit.Civilians.UtteranceKind.CmdHandsUp, Entity.Null, now: 20.0, seconds: 2f);
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MarkKind.Order, Hrot.Common.Diagnostics.Gizmos.Marks.Of(world, man, 20.5).Kind);  // a command is an order

            var officer = Man(world, new Vector3(5f, 0f, 0f));
            world.AddComponent(officer, new Fdp.Toolkit.Creatures.Demeanour { Kind = Fdp.Toolkit.Combat.GestureKind.Warning });
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MarkKind.Warning, Hrot.Common.Diagnostics.Gizmos.Marks.Of(world, officer, 10.0).Kind);

            var hurt = Man(world, new Vector3(10f, 0f, 0f), health: 50f);
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.MarkKind.Pain, Hrot.Common.Diagnostics.Gizmos.Marks.Of(world, hurt, 10.0).Kind);
        }
        foreach (var k in Enum.GetValues<Hrot.Common.Diagnostics.Gizmos.MarkKind>())
            Assert.True(Hrot.Common.Diagnostics.Gizmos.Marks.Glyph(k).Length <= 3, $"{k}: a small mark");
        Assert.Equal(Vector3.Zero, BodySurface.Expression(Hrot.Common.Diagnostics.Gizmos.MarkKind.None));
        var afraid = BodySurface.Expression(Hrot.Common.Diagnostics.Gizmos.MarkKind.Fear);
        var angry = BodySurface.Expression(Hrot.Common.Diagnostics.Gizmos.MarkKind.Anger);
        var pain = BodySurface.Expression(Hrot.Common.Diagnostics.Gizmos.MarkKind.Pain);
        Assert.True(afraid.X > 0f && afraid.Y > 0f, "afraid: brows raised, mouth open");
        Assert.True(angry.X < 0f && angry.Y < 0f, "angry: brows knitted, mouth tight");
        Assert.True(pain.Z > 0f, "in pain: eyes squeezed");
    }

    /// <summary>
    /// ⭐ CE-1179 (People Display §5 U18) — the rest of the items on the ground: a weapon LAID DOWN (surrender) lies at his feet, across his
    /// path, its length kept; a PLACED charge blinks red a quarter second each second, the same on every node, and a carried or stationed one
    /// does not. ✅ Red-proof: <c>LaidDownInHands</c> ⇒ false.
    /// </summary>
    [Fact]
    public void CE1179_ALaidDownWeapon_LiesAtHisFeet_APlacedChargeBlinks()
    {
        var armed = BlockFigure.Parts(StanceId.Standing, soldier: true, WeaponPostureKind.Ready);
        var laid = BlockFigure.LaidAtFeet(armed);
        var (a, b) = BlockFigure.Ends(laid[BlockFigure.WeaponIndex]);
        Assert.True(a.Z < 0.1f && b.Z < 0.1f, $"on the ground ({a}, {b})");
        var (ra, rb) = BlockFigure.Ends(armed[BlockFigure.WeaponIndex]);
        Assert.Equal(Vector3.Distance(ra, rb), Vector3.Distance(a, b), 2);   // its length kept

        var (world, _) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            var man = Man(world, Vector3.Zero);
            world.AddComponent(man, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            Assert.False(EntityBodyLayer3D.LaidDownInHands(world, man));
            Fdp.Toolkit.Combat.WeaponLaying.LayDown(world, man, 0);
            Assert.True(EntityBodyLayer3D.LaidDownInHands(world, man));

            var charge = world.CreateEntity();
            Assert.True(EntityBodyLayer3D.ChargeLightOn(world, charge, 10.1));
            Assert.False(EntityBodyLayer3D.ChargeLightOn(world, charge, 10.5));
            world.AddComponent(charge, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = man });
            Assert.False(EntityBodyLayer3D.ChargeLightOn(world, charge, 10.1));   // worn or carried: dark
        }
    }

    /// <summary>
    /// ⭐ CE-1202 (Map 3-D §6n N-2) — 🔒 user, live: <i>"the gun operator on a mounted weapon is not moving when the weapon turns"</i>. The
    /// gunner in a vehicle's seat that OPERATES a station (the technical's bed pintle) turns with the station's weapon: his place swung about
    /// the weapon's traverse pivot by its azimuth, so he stays behind it; a man in any other seat, or a weapon not deployed, does not turn.
    /// ✅ Red-proof: <c>TurnedWithStation</c> returning the seat frame unchanged.
    /// </summary>
    [Fact]
    public void CE1202_TheGunnerOfAStationWeapon_TurnsWithIt()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            world.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
            var technical = world.CreateEntity();
            world.AddComponent(technical, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            world.AddComponent(technical, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Technical_Dshk) });
            var gunner = Man(world, Vector3.Zero);
            var gun = world.CreateEntity();
            world.AddComponent(gun, new SimTransform { Position = new Vector3(-1.3f, 0f, 1.0f), Rotation = Quaternion.Identity });
            world.AddComponent(gun, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.WeaponSystem_DshkHmg) });
            world.AddComponent(gun, new Fdp.Toolkit.Combat.WeaponSystemState { Deploy = Fdp.Toolkit.Combat.WeaponDeploy.Deployed });
            var list = new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = 3 };
            list.Passengers[1] = gunner; list.Passengers[2] = gun;
            world.AddComponent(technical, list);
            var stations = new Fdp.Toolkit.Behavior.Components.CarrierStations { StationMask = 1 << 2 };
            stations.Seats[2] = new Fdp.Toolkit.Behavior.Components.StationSeat { OperatedBy = 1, X = -1.3f, Z = 1.0f };
            world.AddComponent(technical, stations);
            world.AddComponent(gunner, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = technical, Exposed = 1, Seat = 1 });

            float azimuth = MathF.PI / 2f;   // the gun swung to the left
            var layer = new EntityBodyLayer3D(() => world, () => db, (_, e) => e == gun ? new ArticulationPose(azimuth, 0f) : ArticulationPose.Neutral);
            var seat = Matrix4x4.CreateTranslation(-2.0f, 0f, 0.9f);   // kneeling behind the pintle, in the bed
            var turned = layer.TurnedWithStation(world, gunner, seat, 0d);
            Assert.True(layer.StationTurn(world, gun, 0d, out var pivot, out _));
            float before = Vector2.Distance(new Vector2(seat.Translation.X, seat.Translation.Y), new Vector2(pivot.X, pivot.Y));
            float after = Vector2.Distance(new Vector2(turned.Translation.X, turned.Translation.Y), new Vector2(pivot.X, pivot.Y));
            Assert.Equal(before, after, 3);                                           // the same distance behind the gun …
            Assert.True(turned.Translation.Y < seat.Translation.Y - 0.3f, $"… swung round with it ({seat.Translation} → {turned.Translation})");
            var facing = Vector3.TransformNormal(Vector3.UnitX, turned);
            Assert.True(facing.Y > 0.9f, $"and facing where the gun points ({facing})");

            var rider = Man(world, Vector3.Zero);
            world.AddComponent(rider, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = technical, Exposed = 1, Seat = 0 });
            Assert.Equal(seat, layer.TurnedWithStation(world, rider, seat, 0d));    // the driver's seat operates nothing
            world.GetComponentRW<Fdp.Toolkit.Combat.WeaponSystemState>(gun).Deploy = Fdp.Toolkit.Combat.WeaponDeploy.Stowed;
            Assert.Equal(seat, layer.TurnedWithStation(world, gunner, seat, 0d));   // stowed: it does not turn, nor he
        }
    }

    /// <summary>
    /// ⭐ CE-1200 (Entity Control §8o CR-2) — every vehicle and aircraft kind has a CREW eye: inside its cab / canopy / cockpit glass (that
    /// box culls itself from inside, the rest of the vehicle stays in view), on the left where two sit side by side; a tank, an AFV and a
    /// self-propelled gun a commander's eye above the turret's roof. A person and a unit have none. ✅ Red-proof: the glass branch removed ⇒
    /// a car's eye falls back to none.
    /// </summary>
    [Fact]
    public void CE1200_EveryVehicleKind_HasACrewEye_InsideItsGlass_OrAboveItsTurret()
    {
        foreach (var family in new[] { VisualFamily.WheeledCar, VisualFamily.WheeledUtility, VisualFamily.Helicopter, VisualFamily.Jet,
                                       VisualFamily.CargoPlane, VisualFamily.AttackJet, VisualFamily.AttackHelicopter, VisualFamily.Drone })
        {
            var size = ShapeKits.DefaultSize(family);
            var eye = EntityBodyLayer3D.CrewEye(family, size);
            Assert.True(eye.HasValue, $"{family}: a crew eye");
            var glass = ShapeKits.For(family).Parts.First(p => p.Colour == ColourRole.Glass);
            var lo = (glass.Centre - glass.Extent / 2f) * size;
            var hi = (glass.Centre + glass.Extent / 2f) * size;
            Assert.True(eye!.Value.X > lo.X && eye.Value.X < hi.X && eye.Value.Y > lo.Y && eye.Value.Y < hi.Y && eye.Value.Z > lo.Z && eye.Value.Z < hi.Z,
                $"{family}: the eye {eye} inside its glass {lo}..{hi} — the box culls itself from inside");
            Assert.True(eye.Value.X > glass.Centre.X * size.X, $"{family}: in the front half of it");
        }
        Assert.True(EntityBodyLayer3D.CrewEye(VisualFamily.WheeledCar, ShapeKits.DefaultSize(VisualFamily.WheeledCar))!.Value.Y > 0f, "a car's driver sits on the left");
        foreach (var family in new[] { VisualFamily.Tank, VisualFamily.Afv, VisualFamily.SpArtillery })
        {
            var size = ShapeKits.DefaultSize(family);
            var turret = ShapeKits.For(family).Parts.First(p => p.Role == PartRole.Turret);
            var eye = EntityBodyLayer3D.CrewEye(family, size);
            Assert.True(eye.HasValue && eye.Value.Z > (turret.Centre.Z + turret.Extent.Z / 2f) * size.Z + 0.3f, $"{family}: above the turret's roof ({eye})");
        }
        Assert.Null(EntityBodyLayer3D.CrewEye(VisualFamily.Person, ShapeKits.DefaultSize(VisualFamily.Person)));
        Assert.Null(EntityBodyLayer3D.CrewEye(VisualFamily.Unit, Vector3.One));
    }

    /// <summary>
    /// ⭐ CE-1201 (Entity Control §8p OS-2, OS-4) — the over-the-shoulder camera: a person's 2.2 m behind his eye along the LEVEL look,
    /// 0.55 m to his right, a little up — looking down does not dig it into him; a vehicle's and a flyer's a chase camera straight behind
    /// and above; never under the ground. ✅ Red-proof: the right offset's sign flipped ⇒ the camera is on his left.
    /// </summary>
    [Fact]
    public void CE1201_TheShoulderCamera_BehindAndRightOfHisEye_AChaseCameraForAVehicle()
    {
        var eye = new Vector3(10f, 20f, 1.7f);
        var east = Vector3.UnitX;
        var c = Hrot.UI.Common.Map3D.FpsCameraDriver.ShoulderCamera(eye, east, Hrot.UI.Common.Map3D.ControlScheme.Person, null);
        Assert.Equal(eye.X - Hrot.UI.Common.Map3D.FpsCameraDriver.ShoulderBack, c.X, 3);
        Assert.True(c.Y < eye.Y - 0.5f, $"on his right (facing east, right is -y): {c}");
        Assert.True(c.Z > eye.Z, "a little above his eyes");
        var down = Vector3.Normalize(new Vector3(1f, 0f, -1f));
        var cDown = Hrot.UI.Common.Map3D.FpsCameraDriver.ShoulderCamera(eye, down, Hrot.UI.Common.Map3D.ControlScheme.Person, null);
        Assert.Equal(c, cDown);   // the level look: looking down does not move it into him
        var car = Hrot.UI.Common.Map3D.FpsCameraDriver.ShoulderCamera(eye, east, Hrot.UI.Common.Map3D.ControlScheme.Vehicle, null);
        Assert.True(car.X < eye.X - 5f && Math.Abs(car.Y - eye.Y) < 1e-3f && car.Z > eye.Z + 2f, $"a chase camera: behind, above ({car})");
        var heli = Hrot.UI.Common.Map3D.FpsCameraDriver.ShoulderCamera(eye, east, Hrot.UI.Common.Map3D.ControlScheme.Rotorcraft, null);
        Assert.True(heli.X < car.X, "a flyer's further back");
        var hill = Hrot.UI.Common.Map3D.FpsCameraDriver.ShoulderCamera(eye, east, Hrot.UI.Common.Map3D.ControlScheme.Person, (_, _) => 5f);
        Assert.True(hill.Z >= 5f + Hrot.UI.Common.Map3D.FpsCameraDriver.CameraAboveGround - 1e-4f, "never under the ground");

        // OS-1 — View › First Person: Over the Shoulder reaches the station through the view-mode layer
        using var world = new EntityRepository();
        world.Bus.Register<Hrot.Common.Diagnostics.Gizmos.ToggleShoulderViewEvent>();
        world.Bus.Register<Hrot.Common.Diagnostics.Gizmos.ToggleMap3DEvent>();
        var canvas = new Fdp.Toolkit.Vis2D.MapCanvas(input: null);
        var layer = new MapViewModeLayer(new MapViewSwitch(canvas, new Fdp.Toolkit.Vis2D.Components.MapCamera()), world.Bus);
        bool over = false;
        layer.ToggleShoulder = () => over = !over;
        world.Bus.Publish(new Hrot.Common.Diagnostics.Gizmos.ToggleShoulderViewEvent());
        world.Bus.SwapBuffers();
        layer.Update(0.016f);
        Assert.True(over, "the menu item toggled the view");
        Assert.Equal(256, Hrot.Common.Constants.GlobalActionIds.ToggleShoulderView);
    }

    private sealed class StillDriver : Fdp.Toolkit.Vis3D.ICameraDriver
    {
        public void Update(Fdp.Toolkit.Vis3D.MapCamera3D camera, float dt) { }
        public bool HandleInput(Fdp.Toolkit.Vis3D.MapCamera3D camera, Fdp.Toolkit.Vis2D.Abstractions.IInputProvider input) => false;
    }

    /// <summary>⭐ CE-1970 — a driver (possession, a follow, the film) taking the camera DURING a 2-D ↔ 3-D switch, or the switch's animation replaced, used
    /// to leave the switch "switching" for good: the camera drops the animation's end callback, so every later Ctrl+M / View ▸ 2-D / 3-D Map was
    /// ignored. 🔒 User, 2026-11-17: "pressing Ctrl-M did not switch the map from 3D to 2D or back … there was no way to switch back to 2D map".
    /// ✅ Red-proof: <c>Switching()</c> returning <c>_toggling</c> alone ⇒ the map stays 3-D.</summary>
    [Fact]
    public void CE1970_ADriverTakingTheCameraMidSwitch_NeverLocksTheSwitch()
    {
        var canvas = new Fdp.Toolkit.Vis2D.MapCanvas(input: null);
        var two = new Fdp.Toolkit.Vis2D.Components.MapCamera();
        canvas.Camera = two;
        var sw = new MapViewSwitch(canvas, two);
        sw.Set(true);                                          // animated: mid-switch
        Assert.True(sw.Is3D && sw.IsSwitching);
        sw.Camera3D.Driver = new StillDriver();                // a follow / the station takes the camera: the end callback is dropped
        sw.Camera3D.Driver = null;                             // and lets go
        sw.Toggle();                                           // Ctrl+M / View ▸ 2-D / 3-D Map
        for (int i = 0; i < 60; i++) sw.Camera3D.Update(0.05f);
        Assert.False(sw.Is3D);                                 // back in 2-D

        sw.Set(true);
        sw.Camera3D.AnimateTo(sw.Camera3D.Pose, 0.1f);         // a focus replaces the switch's animation (and its callback)
        for (int i = 0; i < 10; i++) sw.Camera3D.Update(0.05f);
        sw.Toggle();
        for (int i = 0; i < 60; i++) sw.Camera3D.Update(0.05f);
        Assert.False(sw.Is3D);
    }

    /// <summary>
    /// ⭐ CE-1119 U-2 (Map 3-D §6w; airborne §7 U-2) — the EJECTION: on the seat he sits (the seat's pan under him, its back behind), its
    /// rocket's flame under it for the first second, shrinking; once his canopy deploys the empty seat falls away beneath him, tumbling,
    /// then is gone; no seat for any other descent. ✅ Red-proof: the flame's condition dropped ⇒ a flame after burn-out.
    /// </summary>
    [Fact]
    public void CE1119_U2_TheEjectionSeat_ItsFlame_ThenTheSeatFallingAway()
    {
        var seat = new List<(PartShape Shape, Matrix4x4 Local, bool Flame)>();
        Fdp.Toolkit.Motion.Descent D(Fdp.Toolkit.Motion.DescentPhase phase, double since)
            => new() { Kind = Fdp.Toolkit.Motion.DescentKind.Ejection, Phase = phase, PhaseSince = (SimInstant)(100.0 - since), Canopy = Fdp.Toolkit.Motion.CanopyKind.Round };

        Assert.Equal(DescentPose.SittingOut, DescentDraw.PoseOf(Fdp.Toolkit.Motion.DescentKind.Ejection, Fdp.Toolkit.Motion.DescentPhase.Exit));
        DescentDraw.EjectionSeat(D(Fdp.Toolkit.Motion.DescentPhase.Exit, 0.2), 100.0, seat);
        Assert.Equal(4, seat.Count);
        Assert.Single(seat, p => p.Flame);
        var flame = seat.Single(p => p.Flame).Local;
        Assert.True(Vector3.Transform(new Vector3(0f, 0f, 1f), flame).Z < -0.5f, "the flame points down from under the seat");
        DescentDraw.EjectionSeat(D(Fdp.Toolkit.Motion.DescentPhase.Exit, 1.3), 100.0, seat);
        Assert.Equal(3, seat.Count);                                               // burnt out: the seat alone
        Assert.DoesNotContain(seat, p => p.Flame);
        DescentDraw.EjectionSeat(D(Fdp.Toolkit.Motion.DescentPhase.Deploying, 0.6), 100.0, seat);
        Assert.Equal(3, seat.Count);
        Assert.True(seat[0].Local.Translation.Z < -1.5f, $"falling away beneath him ({seat[0].Local.Translation})");
        DescentDraw.EjectionSeat(D(Fdp.Toolkit.Motion.DescentPhase.Deploying, 2.0), 100.0, seat);
        Assert.Empty(seat);                                                        // gone
        DescentDraw.EjectionSeat(new Fdp.Toolkit.Motion.Descent { Kind = Fdp.Toolkit.Motion.DescentKind.StaticLine, Phase = Fdp.Toolkit.Motion.DescentPhase.Exit, PhaseSince = (SimInstant)99.8 }, 100.0, seat);
        Assert.Empty(seat);                                                        // a paratrooper has no seat
    }

    /// <summary>⭐ CE-1171 (People Display §5 U10) — a blow struck is drawn: a fist punches out and back at the chin, a knife stabs low with
    /// a blade in the hand, a baton swings from above the head down in front with the stick; the body draws it for 0.45 s, a busy or cowering man does not swing.</summary>
    [Fact]
    public void CE1171_ABlowStruck_SwingsTheArm_AFistOutAndBack_AKnifeLow_ABatonOverhead()
    {
        var plain = BlockFigure.Parts(StanceId.Standing, soldier: false);
        Vector3 Hand(KitPart[] parts) => parts[BlockFigure.TorsoIndex + 5].Centre;   // the right forearm
        var fist = Fdp.Toolkit.Combat.MeleeWeapon.MeleeFist;
        var knife = Fdp.Toolkit.Combat.MeleeWeapon.MeleeKnife;
        var baton = Fdp.Toolkit.Combat.MeleeWeapon.MeleeBaton;
        var guard = Hand(BlockFigure.StrikeArms(plain, false, false, fist, 0f));
        var punch = Hand(BlockFigure.StrikeArms(plain, false, false, fist, 0.5f));
        Assert.True(punch.X > guard.X + 0.15f, $"the punch reaches out ({guard} → {punch})");
        Assert.True(Vector3.Distance(guard, Hand(BlockFigure.StrikeArms(plain, false, false, fist, 1f))) < 1e-3f, "and comes back");
        var stab = BlockFigure.StrikeArms(plain, false, false, knife, 0.5f);
        Assert.True(Hand(stab).Z < punch.Z - 0.1f, $"the stab is lower than the punch ({Hand(stab)} vs {punch})");
        Assert.Equal(plain.Length + 1, stab.Length);                                                      // the blade
        var raised = Hand(BlockFigure.StrikeArms(plain, false, false, baton, 0f));
        var down = BlockFigure.StrikeArms(plain, false, false, baton, 1f);
        Assert.True(raised.Z > guard.Z + 0.2f && raised.X < 0f && Hand(down).X > 0.1f && Hand(down).Z < raised.Z, $"the baton: raised high behind, over and down in front ({raised} → {Hand(down)})");   // kit units
        Assert.Equal(plain.Length + 1, down.Length);                                                      // the stick

        var (world, _) = HeldWorld();
        using (world)
        {
            var man = Man(world, Vector3.Zero);
            Hrot.UI.Common.Effects.StrikeTracker.In(world).Record(man, baton, 10.0);
            var mid = EntityBodyLayer3D.Struck(world, man, false, FigureCarriage.Free, plain, 10.2);
            Assert.NotEqual(plain, mid);
            Assert.Same(plain, EntityBodyLayer3D.Struck(world, man, false, FigureCarriage.Free, plain, 10.0 + BlockFigure.StrikeSeconds + 0.1));   // over
            Assert.Same(plain, EntityBodyLayer3D.Struck(world, man, false, new FigureCarriage(CarriageKind.Carrying), plain, 10.2));            // busy
        }
    }

    /// <summary>⭐ CE-1166 (§8.7 U6-a, U6-e) — the replicated gesture reaches the figure: a free man's arms show it; cowering, carrying or
    /// None leave the arms to their owner; the 2-D line says HANDS UP or PROTEST, after any effect.</summary>
    [Fact]
    public void CE1166_TheReplicatedGesture_DrivesTheArms_AndThe2DLine()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();
            world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });
            var man = Man(world, new Vector3(0f, 0f, 0f));
            var plain = BlockFigure.Parts(StanceId.Standing, soldier: false);
            Assert.Same(plain, EntityBodyLayer3D.Gestured(world, man, false, FigureCarriage.Free, plain));
            Assert.Null(Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Text(world, man));

            Assert.True(Fdp.Toolkit.Combat.Gestures.Set(world, man, Fdp.Toolkit.Combat.GestureKind.HandsUp));
            var shown = EntityBodyLayer3D.Gestured(world, man, false, FigureCarriage.Free, plain);
            Assert.Equal(BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.HandsUp, false, false, EntityBodyLayer3D.GestureClock(world, man, 0)), shown);   // ⭐ CE-1175: on his own clock
            Assert.Equal("HANDS UP", Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Text(world, man));
            Assert.Same(plain, EntityBodyLayer3D.Gestured(world, man, false, new FigureCarriage(CarriageKind.Carrying), plain));

            Assert.True(Fdp.Toolkit.Combat.Gestures.Set(world, man, Fdp.Toolkit.Combat.GestureKind.HoldSign));
            Assert.Equal(plain.Length + BlockFigure.PlacardParts, EntityBodyLayer3D.Gestured(world, man, false, FigureCarriage.Free, plain).Length);
            Assert.Equal("PROTEST", Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Text(world, man));

            // ⭐ behaviors' police WARNING (EL-3) is its own pose and word — not the throwing wind-up, not "PROTEST"
            Assert.True(Fdp.Toolkit.Combat.Gestures.Set(world, man, Fdp.Toolkit.Combat.GestureKind.Warning));
            Assert.NotEqual(BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.Throwing, false, false),
                            EntityBodyLayer3D.Gestured(world, man, false, FigureCarriage.Free, plain));
            Assert.Equal("WARNING", Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Text(world, man));
            Assert.True(Fdp.Toolkit.Combat.Gestures.Set(world, man, Fdp.Toolkit.Combat.GestureKind.HoldSign));

            Assert.True(Fdp.Toolkit.Combat.Effects.SetCowering(world, man, true));   // cowering owns the arms
            Assert.Same(plain, EntityBodyLayer3D.Gestured(world, man, false, FigureCarriage.Free, plain));
            Assert.Equal("COWERING · PROTEST", Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Text(world, man));
        }
    }

    /// <summary>⭐ CE-1193 (backend's <c>Lean</c>, CE-3257 §13 LN-2) — the drawn lean IS the sim's: a shear about his feet across his left
    /// axis that moves a point at his eye height exactly <see cref="Fdp.Toolkit.Combat.Leans.Shift"/> (left +, right −), leaves the feet
    /// where they are, scales for a crouched eye, and does nothing to a man who does not lean or lies prone.</summary>
    [Fact]
    public void CE1193_TheDrawnLean_IsTheSimsShear()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Combat.Lean>();
            world.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            var man = Man(world, Vector3.Zero);
            Assert.Equal(Matrix4x4.Identity, EntityBodyLayer3D.LeanShear(world, man));
            float stand = Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightStanding;
            float crouch = Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightCrouched;

            Assert.True(Fdp.Toolkit.Combat.Leans.Set(world, man, Fdp.Toolkit.Combat.LeanSide.LeanLeft));
            var left = EntityBodyLayer3D.LeanShear(world, man);
            Assert.Equal(Fdp.Toolkit.Combat.Leans.Shift, Vector3.Transform(new Vector3(0f, 0f, stand), left).Y, 4);   // his eye: 0.4 m to his left
            Assert.Equal(stand, Vector3.Transform(new Vector3(0f, 0f, stand), left).Z, 4);                             // not lowered
            Assert.Equal(Vector3.Zero, Vector3.Transform(Vector3.Zero, left));                                          // his feet stay at the corner
            Assert.Equal(0.1f, Vector3.Transform(new Vector3(0.1f, 0f, 1f), left).X, 4);                                // no forward pitch

            Assert.True(Fdp.Toolkit.Combat.Leans.Set(world, man, Fdp.Toolkit.Combat.LeanSide.LeanRight));
            Assert.Equal(-Fdp.Toolkit.Combat.Leans.Shift, Vector3.Transform(new Vector3(0f, 0f, stand), EntityBodyLayer3D.LeanShear(world, man)).Y, 4);

            world.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = StanceId.Crouched });
            Assert.Equal(-Fdp.Toolkit.Combat.Leans.Shift, Vector3.Transform(new Vector3(0f, 0f, crouch), EntityBodyLayer3D.LeanShear(world, man)).Y, 4);
            // ⭐ CE-2371 (AQ104 G) — his DEPTH: a man who leans 0.55 m is drawn 0.55 m round the corner, the sim's own number.
            //   🔴 Red-proof: the constant Leans.Shift back in LeanShear ⇒ 0.4 here.
            Assert.True(Fdp.Toolkit.Combat.Leans.SetDepth(world, man, 0.55f));
            Assert.Equal(-Fdp.Toolkit.Combat.Leans.ShiftOf(world, man), Vector3.Transform(new Vector3(0f, 0f, crouch), EntityBodyLayer3D.LeanShear(world, man)).Y, 4);
            Assert.Equal(0.55f, Fdp.Toolkit.Combat.Leans.ShiftOf(world, man), 2);

            world.GetComponentRW<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(man).TargetStance = StanceId.Prone;
            Assert.Equal(Matrix4x4.Identity, EntityBodyLayer3D.LeanShear(world, man));   // a prone man does not lean (the sim ignores it too)
        }
    }

    /// <summary>⭐ CE-1178 (docs/DESIGN_People_Display.md §5 U17) — the effect / gesture line is a ROW OF HIS CARD, keyed by his network id,
    /// so it sits above his head in 3-D (the card's anchor is the body top, S5b) and above the symbol in 2-D; ⛔ not loose ground text, which
    /// 3-D drew at his feet. A man with no network id (no card) keeps the loose line.</summary>
    [Fact]
    public void CE1178_TheOverheadLine_IsARowOfHisCard_NotTextAtHisFeet()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();
            world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });
            var man = Man(world, new Vector3(0f, 0f, 0f));
            Assert.True(Fdp.Toolkit.Combat.Gestures.Set(world, man, Fdp.Toolkit.Combat.GestureKind.HandsUp));

            Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitive[] Emit()
            {
                var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
                new Hrot.Common.Diagnostics.Gizmos.GestureGizmo().Draw(world, man, buffer);
                return buffer.GetFrame().ToArray();
            }

            Assert.Equal(Fdp.Toolkit.Diagnostics.Gizmos.CoordinateSpace.World, Assert.Single(Emit()).Space);   // no network id: no card, the loose line

            world.AddComponent(man, new Fdp.Toolkit.Replication.Components.NetworkIdentity(1043));
            var prims = Emit();
            var row = Assert.Single(prims);
            Assert.Equal(Fdp.Toolkit.Diagnostics.Gizmos.CoordinateSpace.EntityCard, row.Space);
            Assert.Equal(1043, row.AnchorIndex);
            Assert.Equal(Hrot.Common.Diagnostics.Gizmos.EffectStateGizmo.Row, row.ZIndex);
            Assert.Equal(Fdp.Toolkit.Diagnostics.Gizmos.DebugTraceLayers.Labels, row.DebugLayer);
            Assert.Equal("HANDS UP", row.TextContent.ToString());

            // the card renderer puts it ABOVE the entity's anchor point (in 3-D that point is the top of his body)
            var at = new Vector2(400f, 300f);
            var card = Assert.Single(new GizmoMap.Presentation.EntityCardRenderer().Layout(prims, id => id == 1043 ? at : null, (s, px) => 7f * s.Length));
            Assert.True(card.Rect.Y + card.Rect.Height < at.Y);
        }

        // and in 3-D the card's point is the top of what is DRAWN: above a protest sign's board, never covering it
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var plain = BlockFigure.Parts(StanceId.Standing, soldier: false);
        var sign = BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.HoldSign, false, false);
        Assert.Equal(size.Z, EntityBodyLayer3D.LabelTop(plain, size), 3);
        Assert.True(EntityBodyLayer3D.LabelTop(sign, size) >= Top([sign[^1]], size) - 1e-3f, "the card covers the sign");
        Assert.True(EntityBodyLayer3D.LabelTop(sign, size) > size.Z + 0.3f);
    }

    /// <summary>⭐ CE-1166 (§8.7 U6-c) — the shapes read as what they are: hands up puts BOTH hands above the head, a raised fist ONE, and
    /// the wind-up puts the throwing hand behind the shoulder line.</summary>
    [Fact]
    public void CE1166_TheShapes_ReadAsTheGesture()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var plain = BlockFigure.Parts(StanceId.Standing, soldier: false);
        float headTop = Top([plain[BlockFigure.HeadIndex]], size);
        int HandsAboveHead(KitPart[] parts) => new[] { BlockFigure.TorsoIndex + 3, BlockFigure.TorsoIndex + 5 }
            .Count(i => Top([parts[i]], size) > headTop);
        Assert.Equal(0, HandsAboveHead(plain));
        Assert.Equal(2, HandsAboveHead(BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.HandsUp, false, false)));
        Assert.Equal(1, HandsAboveHead(BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.FistRaised, false, false)));
        var windUp = BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.Throwing, false, false);
        Assert.True(Vector3.Transform(Vector3.Zero, windUp[BlockFigure.TorsoIndex + 5].BodyTransform(size)).X < -0.1f, "the throwing hand is not back");
    }

    /// <summary>⭐ CE-1175 (docs/DESIGN_People_Display.md §5 U14) — the gestures MOVE, with no state: at t = 0 the static pose; the fist
    /// pumps and the wave waves about the elbow (the forearm keeps its length), the sign bobs 6 cm, hands-up sways, and through the whole
    /// cycle the shape still reads as the gesture (one fist / both hands above the head); the warning and the wind-up hold still. Each man
    /// runs on his own clock (sim time + his seed's offset — the same on every node, different from his neighbour's) and the drawing
    /// passes sim time through.</summary>
    [Fact]
    public void CE1175_TheGestures_Move_OnEachMansOwnClock_AndStillReadAsTheGesture()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var plain = BlockFigure.Parts(StanceId.Standing, soldier: false);
        float headTop = Top([plain[BlockFigure.HeadIndex]], size);
        Vector3 At(KitPart part) => Vector3.Transform(Vector3.Zero, part.BodyTransform(size));
        int HandsAboveHead(KitPart[] parts) => new[] { BlockFigure.TorsoIndex + 3, BlockFigure.TorsoIndex + 5 }
            .Count(i => Top([parts[i]], size) > headTop);
        const int RightForearm = BlockFigure.TorsoIndex + 5;

        foreach (var g in new[] { BlockFigure.ArmGesture.FistRaised, BlockFigure.ArmGesture.HoldSign, BlockFigure.ArmGesture.HandsUp, BlockFigure.ArmGesture.Waving })
        {
            Assert.Equal(BlockFigure.GestureArms(plain, g, false, false), BlockFigure.GestureArms(plain, g, false, false, 0f));
            float hz = g switch { BlockFigure.ArmGesture.FistRaised => 1.4f, BlockFigure.ArmGesture.HoldSign => 0.8f, BlockFigure.ArmGesture.HandsUp => 0.5f, _ => 1.8f };
            var still = BlockFigure.GestureArms(plain, g, false, false);
            var peak = BlockFigure.GestureArms(plain, g, false, false, 1f / (4f * hz));
            Assert.True(Vector3.Distance(At(still[RightForearm]), At(peak[RightForearm])) > 0.02f, $"{g}: the arm does not move");
            Assert.Equal(still[RightForearm].Extent.X, peak[RightForearm].Extent.X, 3);   // a rotation: the forearm keeps its length
        }
        var bobbed = BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.HoldSign, false, false, 1f / (4f * 0.8f));
        var board = BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.HoldSign, false, false);
        float rise = At(bobbed[^1]).Z - At(board[^1]).Z;
        Assert.True(rise > 0.02f, "the sign does not bob");
        Assert.Equal(At(bobbed[RightForearm]).Z - At(board[RightForearm]).Z, rise, 3);   // the board rides with the hands
        for (float t = 0f; t < 2f; t += 0.05f)
        {
            Assert.Equal(1, HandsAboveHead(BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.FistRaised, false, false, t)));
            Assert.Equal(2, HandsAboveHead(BlockFigure.GestureArms(plain, BlockFigure.ArmGesture.HandsUp, false, false, t)));
        }
        foreach (var g in new[] { BlockFigure.ArmGesture.Warning, BlockFigure.ArmGesture.Throwing })
            Assert.Equal(BlockFigure.GestureArms(plain, g, false, false), BlockFigure.GestureArms(plain, g, false, false, 0.37f));

        var (world, db) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();
            world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            var a = Man(world, Vector3.Zero);
            var b = Man(world, new Vector3(1f, 0f, 0f));
            world.AddComponent(a, new Fdp.Toolkit.Replication.Components.NetworkIdentity(1043));
            world.AddComponent(b, new Fdp.Toolkit.Replication.Components.NetworkIdentity(1044));
            Assert.Equal(EntityBodyLayer3D.GestureClock(world, a, 12.0) + 1f, EntityBodyLayer3D.GestureClock(world, a, 13.0), 3);
            Assert.True(MathF.Abs(EntityBodyLayer3D.GestureClock(world, a, 12.0) - EntityBodyLayer3D.GestureClock(world, b, 12.0)) > 0.05f,
                        "neighbours pump in step");
            Assert.True(Fdp.Toolkit.Combat.Gestures.Set(world, a, Fdp.Toolkit.Combat.GestureKind.FistRaised));
            Assert.NotEqual(EntityBodyLayer3D.Gestured(world, a, false, FigureCarriage.Free, plain, 12.0),
                            EntityBodyLayer3D.Gestured(world, a, false, FigureCarriage.Free, plain, 12.18));
        }
    }

    /// <summary>
    /// ⭐⭐ CE-1308 (docs/DESIGN_People_Display.md §7d U19; behaviors' CE-2368 handoff) — the IDLE moods, drawn on each man's clock:
    /// SMOKING — the right hand at his lips, then low, a cigarette in it; a soldier's rifle stays where his posture holds it. A STRETCH —
    /// both hands over a civilian's head (a soldier's right only, the rifle untouched), the plain figure at rest. SHIFTING WEIGHT — the
    /// upper body sways over the standing leg (the legs stay), the free knee bends. LOOKING ABOUT — the head sweeps, but a real look wins.
    /// 🔒 User, 2026-10-24: "Some of them could be smoking a cigarette, some of them just moving their bodies, stepping from one leg to the other."
    /// 🔴 Red-proofs (each red): smoking not drawn · the sway zeroed · a soldier's left arm stretched too · the drawn sweep over a real
    /// look · the layer routing idle kinds to the acts · the sweep keyed on <c>HeadYaw == 0</c> again (cuts into behaviors' glance straight ahead).
    /// </summary>
    [Fact]
    public void CE1308_TheIdleMoods_Smoke_Stretch_ShiftTheWeight_AndLookAbout_OnEachMansClock()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        Vector3 At(KitPart part) => Vector3.Transform(Vector3.Zero, part.BodyTransform(size));
        const int RightForearm = BlockFigure.TorsoIndex + 5, LeftForearm = BlockFigure.TorsoIndex + 3;
        var civ = BlockFigure.Parts(StanceId.Standing, soldier: false);
        var sol = BlockFigure.Parts(StanceId.Standing, soldier: true);
        float headTop = Top([civ[BlockFigure.HeadIndex]], size);
        var lips = At(civ[BlockFigure.HeadIndex]);

        // smoking: up at his lips, then down; a cigarette appended; the soldier's rifle untouched
        float atLips = BlockFigure.SmokeRise + 1f, low = 6f;
        var smoking = BlockFigure.IdleArms(civ, Fdp.Toolkit.Combat.GestureKind.IdleSmoking, false, false, atLips);
        var resting = BlockFigure.IdleArms(civ, Fdp.Toolkit.Combat.GestureKind.IdleSmoking, false, false, low);
        Assert.Equal(civ.Length + 1, smoking.Length);
        Assert.Equal(ColourRole.Canvas, smoking[^1].Colour);
        Assert.True(Vector3.Distance(At(smoking[^1]), lips) < 0.25f, $"the cigarette at his mouth ({At(smoking[^1])} vs {lips})");
        Assert.True(Vector3.Distance(At(resting[^1]), lips) > 0.4f, "and down again");
        var soldierSmoking = BlockFigure.IdleArms(sol, Fdp.Toolkit.Combat.GestureKind.IdleSmoking, false, true, atLips);
        Assert.Equal(sol[BlockFigure.WeaponIndex], soldierSmoking[BlockFigure.WeaponIndex]);        // a mood: the rifle stays
        Assert.Equal(sol[LeftForearm], soldierSmoking[LeftForearm]);                                  // his left hand on it

        // a stretch: both hands over a civilian's head; a soldier's right only; at rest the plain figure
        float held = BlockFigure.StretchRise + 1f;
        var stretched = BlockFigure.IdleArms(civ, Fdp.Toolkit.Combat.GestureKind.IdleStretch, false, false, held);
        Assert.True(Top([stretched[RightForearm]], size) > headTop && Top([stretched[LeftForearm]], size) > headTop, "both hands over his head");
        var soldierStretched = BlockFigure.IdleArms(sol, Fdp.Toolkit.Combat.GestureKind.IdleStretch, false, true, held);
        Assert.True(Top([soldierStretched[RightForearm]], size) > headTop);
        Assert.Equal(sol[LeftForearm], soldierStretched[LeftForearm]);
        Assert.Equal(sol[BlockFigure.WeaponIndex], soldierStretched[BlockFigure.WeaponIndex]);
        Assert.Same(civ, BlockFigure.IdleArms(civ, Fdp.Toolkit.Combat.GestureKind.IdleStretch, false, false, 7f));

        // shifting weight: the upper body sways over the left leg, the legs stay
        float leftward = BlockFigure.ShiftCycle / 4f;
        var shifted = BlockFigure.IdleArms(civ, Fdp.Toolkit.Combat.GestureKind.IdleShiftWeight, false, false, leftward);
        Assert.Equal(BlockFigure.ShiftSway, At(shifted[BlockFigure.TorsoIndex]).Y - At(civ[BlockFigure.TorsoIndex]).Y, 3);
        Assert.Equal(BlockFigure.ShiftSway, At(shifted[BlockFigure.HeadIndex]).Y - At(civ[BlockFigure.HeadIndex]).Y, 3);
        for (int i = 0; i < BlockFigure.TorsoIndex; i++) Assert.Equal(civ[i], shifted[i]);

        // the motion half, on the man's own clock: the free knee bends (never both); looking about turns the head — a real look wins
        var (world, _) = HeldWorld();
        using (world)
        {
            world.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            world.RegisterComponent<Fdp.Toolkit.Perception.Look.LookState>();
            var man = Man(world, Vector3.Zero);
            Fdp.Toolkit.Combat.Gestures.Set(world, man, Fdp.Toolkit.Combat.GestureKind.IdleShiftWeight);
            bool left = false, right = false;
            for (double t = 0; t < BlockFigure.ShiftCycle; t += 0.25)
            {
                var m = EntityBodyLayer3D.IdleMotion(world, man, MotionPose.Still, t);
                Assert.False(m.KneeFlexL > 0f && m.KneeFlexR > 0f, "both knees at once");
                left |= m.KneeFlexL > 0.2f; right |= m.KneeFlexR > 0.2f;
            }
            Assert.True(left && right, "from one leg to the other");

            Fdp.Toolkit.Combat.Gestures.Set(world, man, Fdp.Toolkit.Combat.GestureKind.IdleLookAbout);
            float most = 0f;
            for (double t = 0; t < EntityBodyLayer3D.LookAboutCycle; t += 0.5)
                most = MathF.Max(most, MathF.Abs(EntityBodyLayer3D.IdleMotion(world, man, MotionPose.Still, t).HeadTurn));
            Assert.True(most > 0.4f, "he looks about");
            world.AddComponent(man, new Fdp.Toolkit.Perception.Look.LookState { HeadYaw = (Fdp.Core.Angle)(0.3f) });
            for (double t = 0; t < EntityBodyLayer3D.LookAboutCycle; t += 0.5)
                Assert.Equal(0f, EntityBodyLayer3D.IdleMotion(world, man, MotionPose.Still, t).HeadTurn);   // a real look: no drawn sweep
            // behaviors' idle glance passes STRAIGHT AHEAD (HeadYaw 0): his eyes still own the head — no drawn sweep cutting in
            world.SetComponent(man, new Fdp.Toolkit.Perception.Look.LookState { HeadYaw = (Fdp.Core.Angle)(0f) });
            for (double t = 0; t < EntityBodyLayer3D.LookAboutCycle; t += 0.5)
                Assert.Equal(0f, EntityBodyLayer3D.IdleMotion(world, man, MotionPose.Still, t).HeadTurn);

            Fdp.Toolkit.Combat.Gestures.Set(world, man, Fdp.Toolkit.Combat.GestureKind.IdleSmoking);   // through the layer: drawn, not the wind-up
            var drawn = EntityBodyLayer3D.Gestured(world, man, false, FigureCarriage.Free, civ, 0.0);
            Assert.Equal(civ.Length + 1, drawn.Length);
        }
    }

    /// <summary>⭐ CE-1098 (docs/DESIGN_Map_3D_Mode.md §6p B-2) — how many blood spots: none unhurt, one after any hit, more as health drops,
    /// all eight at none left (a dead man), none for a pool with no maximum.</summary>
    [Fact]
    public void CE1098_TheSpots_GrowWithTheHealthLost()
    {
        Assert.Equal(0, BlockFigure.StainCount(100f, 100f));
        Assert.Equal(1, BlockFigure.StainCount(99f, 100f));
        Assert.Equal(2, BlockFigure.StainCount(85f, 100f));
        Assert.Equal(4, BlockFigure.StainCount(50f, 100f));
        Assert.Equal(7, BlockFigure.StainCount(15f, 100f));
        Assert.Equal(BlockFigure.MaxStains, BlockFigure.StainCount(0f, 100f));
        Assert.Equal(BlockFigure.MaxStains, BlockFigure.StainCount(-20f, 100f));
        Assert.Equal(0, BlockFigure.StainCount(0f, 0f));
    }

    /// <summary>⭐ CE-1098 (§6p B-1, B-3) — a spot is REPEATABLE (the same man's spot k is the same on every call and every node, so his spots
    /// stay put and the earlier ones stay as more appear), different men bleed in different places, and every spot lies flat ON a side of a
    /// body part — never the head (his face), never the rifle.</summary>
    [Fact]
    public void CE1098_TheSpots_AreRepeatable_DifferPerMan_AndLieOnTheBody()
    {
        Assert.Equal(BlockFigure.StainOf(4711, 3), BlockFigure.StainOf(4711, 3));
        var one = Enumerable.Range(0, BlockFigure.MaxStains).Select(k => BlockFigure.StainOf(4711, k)).ToArray();
        var other = Enumerable.Range(0, BlockFigure.MaxStains).Select(k => BlockFigure.StainOf(4712, k)).ToArray();
        Assert.NotEqual(one, other);
        var parts = new HashSet<int>();
        for (long seed = 1; seed <= 200; seed++)
            for (int k = 0; k < BlockFigure.MaxStains; k++)
            {
                var st = BlockFigure.StainOf(seed, k);
                parts.Add(st.Part);
                Assert.NotEqual(BlockFigure.HeadIndex, st.Part);
                Assert.NotEqual(BlockFigure.WeaponIndex, st.Part);
                float[] c = [st.Centre.X, st.Centre.Y, st.Centre.Z];
                Assert.Equal(1, c.Count(v => MathF.Abs(v) > 0.5f));                  // proud of exactly one side
                float[] e = [st.Extent.X, st.Extent.Y, st.Extent.Z];
                for (int i = 0; i < 3; i++)
                    if (MathF.Abs(c[i]) <= 0.5f) Assert.InRange(MathF.Abs(c[i]) + e[i] / 2f, 0f, 0.5f);   // and wholly inside it
            }
        Assert.Contains(BlockFigure.TorsoIndex, parts);
        Assert.Contains(0, parts);   // a thigh
        Assert.Contains(6, parts);   // an upper arm
    }

    /// <summary>⭐ CE-1097 (§6o F-2, F-3, F-4) — WHERE the face is drawn: on a standing soldier the eyes are in front of his head and the helmet
    /// on top of it; on a dead one (on his back) the eyes look UP and the helmet is at the far end of his head from his body; draped over a
    /// shoulder his eyes look DOWN. A soldier's helmet is his uniform a step darker (green stays green); a civilian has hair, no helmet.</summary>
    [Fact]
    public void CE1097_TheFaceIsOnItsSide_TheHelmetOnTop_InTheUniformDarker()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        Vector3 Centre(KitPart head, FaceShade shade)
            => Vector3.Transform(Vector3.Zero, BlockFigure.FaceDetail(BlockFigure.FaceParts(true).First(d => d.Shade == shade), head.Face, head.BodyTransform(size)));
        Vector3 HeadCentre(KitPart head) => Vector3.Transform(Vector3.Zero, head.BodyTransform(size));
        // ⭐ CE-1101 (§6r) — the features are PAINTED on the side BodySurface.AxesOf names (in the head part's own frame)
        Vector3 FaceSide(KitPart head) => Vector3.TransformNormal(BodySurface.AxesOf(head.Face).Face, head.BodyTransform(size));

        var up = BlockFigure.Parts(StanceId.Standing, true)[BlockFigure.HeadIndex];
        Assert.True(FaceSide(up).X > 0.09f, "a standing man's face is the front of his head");
        Assert.True(Centre(up, FaceShade.Helmet).Z > HeadCentre(up).Z + 0.07f, "his helmet is on top");
        Assert.Equal((Vector3.UnitX, Vector3.UnitZ), BodySurface.AxesOf(FaceOn.Front));

        var dead = BlockFigure.Dead(true)[BlockFigure.HeadIndex];
        Assert.True(FaceSide(dead).Z > 0.09f, "a dead man on his back looks up");
        Assert.True(Centre(dead, FaceShade.Helmet).X > HeadCentre(dead).X + 0.07f, "his helmet is at the end of his head, away from his body");

        var draped = BlockFigure.Draped(true)[BlockFigure.HeadIndex];
        Assert.True(FaceSide(draped).Z < -0.09f, "draped over a shoulder he looks down");
        Assert.Single(BlockFigure.FaceParts(true));    // the helmet only: the eyes, nose and mouth are the shader's
        Assert.Single(BlockFigure.FaceParts(false));   // the hair only

        Assert.Contains(BlockFigure.FaceParts(true), d => d.Shade == FaceShade.Helmet);
        Assert.DoesNotContain(BlockFigure.FaceParts(false), d => d.Shade == FaceShade.Helmet);
        Assert.Contains(BlockFigure.FaceParts(false), d => d.Shade == FaceShade.Hair);
        var uniform = EntityBodyLayer3D.DefaultColour(VisualFamily.Person);
        var helmet = EntityBodyLayer3D.FaceColour(FaceShade.Helmet, uniform);
        Assert.True(helmet.G < uniform.G && helmet.G > helmet.R && helmet.G > helmet.B, "a green uniform's helmet is a darker green");
        Assert.Equal(EntityBodyLayer3D.Skin, EntityBodyLayer3D.PartColour(ColourRole.Skin, uniform, wreck: false));
    }

    /// <summary>⭐ CE-1081 (C-1) — the CARRIED man lies across his carrier's shoulders: his middle at the shoulders' height, crosswise (his
    /// head off to the carrier's LEFT and hanging lower), not standing inside the carrier as the sim's position alone would draw him.</summary>
    [Fact]
    public void CE1081_TheCarriedMan_LiesAcrossTheShoulders_HisHeadHangingAtTheLeft()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var carrierBody = Matrix4x4.CreateTranslation(10f, 20f, 0f);   // facing +X
        var frame = Carriage.OnShoulders(carrierBody, size.Z);
        var parts = BlockFigure.Draped(soldier: true);
        var torso = Vector3.Transform(Vector3.Zero, parts[BlockFigure.TorsoIndex].BodyTransform(size) * frame);
        var head = Vector3.Transform(Vector3.Zero, parts[BlockFigure.HeadIndex].BodyTransform(size) * frame);
        Assert.InRange(torso.Z, 1.4f, 1.7f);
        Assert.InRange(torso.X, 9.8f, 10.2f);
        Assert.True(head.Y > torso.Y + 0.2f, $"head {head} is not off to the carrier's left of the torso {torso}");
        Assert.True(head.Z < torso.Z, "the head hangs");
    }

    /// <summary>⭐ CE-1081 / CE-1082 / CE-1083 — every new figure keeps the shared parts-in-order rule (10 parts, 11 with a rifle; the
    /// head at <see cref="BlockFigure.HeadIndex"/>), so blends, the eye and the muzzle find their parts.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CE1081_EveryHeldFigure_KeepsTheSharedPartOrder(bool soldier)
    {
        int n = BlockFigure.Parts(StanceId.Standing, soldier).Length;
        foreach (var parts in new[]
                 {
                     BlockFigure.Draped(soldier), BlockFigure.Towed(soldier), BlockFigure.Seated(true, soldier), BlockFigure.Seated(false, soldier),
                     BlockFigure.Downed(soldier), BlockFigure.CarrierArms(BlockFigure.Parts(StanceId.Standing, soldier), drag: true, soldier),
                 })
        {
            Assert.Equal(n, parts.Length);
            Assert.True(parts[BlockFigure.HeadIndex].Extent.Z > 0f);
        }
    }

    /// <summary>
    /// ⭐⭐ CE-1083 (C-3) — the doors-off Black Hawk's riders sit IN ITS DOORS: eight open seats with places; a rider's hips are at his seat
    /// (the vehicle turned and moved), he faces out of his door, and his legs hang down outside the fuselage. 🔒 User, 2026-10-14: "some
    /// helicopters might not have side doors … so passenger soldiers can be shown there".
    /// </summary>
    [Fact]
    public void CE1083_ADoorsOffBlackHawk_SeatsItsRidersInTheDoors_LegsOut()
    {
        var db = BuiltIn();
        Assert.True(db.TryGetByType(TkbEntityTypes.Heli_UH60_DoorsOff, out var heli) && heli != null);
        var carrier = heli!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>()!;
        Assert.Equal(Fdp.Toolkit.Behavior.Components.PassengerExposure.Open, carrier.Exposure);
        // ⭐ F4 (Air Ops §7a) — 12 seats now: the 8 riders in the doors, then two door gunners and two door guns forward of them
        var riders = carrier.Seats.Where(s => s.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Passenger).ToList();
        Assert.Equal(8, riders.Count);
        Assert.All(riders, seat => Assert.True(seat.HasPlace && MathF.Abs(seat.Y) > 1f));
        Assert.All(carrier.Seats, seat => Assert.True(seat.HasPlace));
        Assert.Null(db.GetByType(TkbEntityTypes.Heli_UH60)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>());   // the doors-on one is unchanged

        var seat = carrier.Seats[0];                                   // the left door, forward
        var heliBody = Matrix4x4.CreateFromYawPitchRoll(0f, 0f, MathF.PI / 2f) * Matrix4x4.CreateTranslation(100f, 50f, 1.75f);   // turned to face +Y
        var frame = Carriage.InSeat(heliBody, seat);
        var hips = Vector3.Transform(Vector3.Zero, frame);
        var expected = Vector3.Transform(new Vector3(seat.X, seat.Y, seat.Z), heliBody);
        Assert.InRange(Vector3.Distance(hips, expected), 0f, 0.01f);
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var parts = BlockFigure.Seated(legsOut: true, soldier: true);
        var foot = Vector3.Transform(Vector3.Zero, parts[1].BodyTransform(size) * frame);   // the left shin
        var outward = Vector3.TransformNormal(new Vector3(0f, MathF.Sign(seat.Y), 0f), heliBody);
        Assert.True(Vector3.Dot(foot - hips, outward) > 0.25f, $"his legs hang OUT of the door (out {Vector3.Dot(foot - hips, outward):0.00} m)");
        Assert.True(foot.Z < hips.Z - 0.3f, "and down");
    }

    /// <summary>
    /// ⭐ CE-1106 — the doors-off Black Hawk's DOOR GUNNERS sit in the doors like its riders (at 0.95 m off the centreline his body was drawn
    /// inside the fuselage, only his legs and arms showing), legs out, and his M134 stands in front of him, its pivot at his lap (below his eyes).
    /// </summary>
    [Fact]
    public void CE1106_ADoorGunnerSitsInHisDoor_HisGunInFrontOfHim()
    {
        var seats = BuiltIn().GetByType(TkbEntityTypes.Heli_UH60_DoorsOff)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>()!.Seats;
        float riders = seats.Where(s => s.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Passenger).Min(s => MathF.Abs(s.Y));
        foreach (int g in new[] { 8, 10 })
        {
            var (man, gun) = (seats[g], seats[g + 1]);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, man.Role);
            Assert.Equal(g, gun.OperatedBy);
            Assert.True(MathF.Abs(man.Y) >= riders - 1e-3f, $"in the door, not inside the fuselage (|Y| {MathF.Abs(man.Y)} < the riders' {riders})");
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.SeatPose.SitLegsOut, man.Pose);
            Assert.True(MathF.Abs(gun.Y) > MathF.Abs(man.Y) && MathF.Sign(gun.Y) == MathF.Sign(man.Y), "the gun outboard of him");
            Assert.InRange(gun.X - man.X, -0.3f, 0.3f);
            // 🔒 user, 2026-10-30 — 40 cm lower than the first fit (chest): the pivot (0.3 m above the station) at his LAP, so the gun is below his
            //   eyes and a possessed gunner sees past it (⛔ was 0.3…0.6 m above the seat — the gun sat in front of his face)
            Assert.InRange(gun.Z + 0.3f - man.Z, -0.1f, 0.15f);
        }
    }

    /// <summary>
    /// ⭐ CE-1108 — the gunner of every armed preset has a PLACE at his gun: the technicals' (104 / 105 / 108 / 109) stands (⭐ CE-19040; knelt before) in the bed
    /// behind the pintle (without a place he was drawn at the pickup's reference point, inside the body); the HMMWV's (102) stands in the
    /// roof hatch (seated at 1.2 m only his head cleared the roof). The place is his feet; the gun's pivot is at his chest height.
    /// </summary>
    [Theory]
    [InlineData(TkbEntityTypes.Truck_HMMWV, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand)]
    [InlineData(TkbEntityTypes.Technical_Hmg, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand)]
    [InlineData(TkbEntityTypes.Technical_Atgm, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand)]
    [InlineData(TkbEntityTypes.Technical_Dshk, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand)]
    [InlineData(TkbEntityTypes.Technical_Minigun, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand)]
    public void CE1108_AnArmedPresetsGunner_StandsOrKneelsAtHisGun(long type, Fdp.Toolkit.Tkb.Domain.SeatPose pose)
    {
        var db = BuiltIn();
        var seats = db.GetByType(type)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>()!.Seats;
        var station = seats.Single(s => s.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Station);
        var gunner = seats[station.OperatedBy];
        Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, gunner.Role);
        Assert.True(gunner.HasPlace, "a place, or he is drawn inside the body");
        Assert.Equal(pose, gunner.Pose);
        Assert.InRange(station.X - gunner.X, 0f, 0.8f);   // at or just behind his gun
        var pivot = db.GetByType(station.StartWith)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.TurretSuiteDto>()!.Turrets[0].PivotZ;
        Assert.InRange(station.Z + pivot - gunner.Z, 0.9f, 1.7f);   // from his feet to the gun: chest height kneeling or standing
    }

    /// <summary>
    /// ⭐ CE-1084 (C-4) — the JUMP DOWN: a rider seen in a raised seat who is free the next frame is drawn that much higher, falling as
    /// 1 − t² over the free-fall time, then crouched on landing, then free; a seat no higher than standing hips + 0.5 m is a step, not a
    /// jump; a ride not seen ending (a jump in time) shows no fall.
    /// </summary>
    [Fact]
    public void CE1084_LeavingARaisedSeat_IsAFall_ThenACrouchedLanding()
    {
        var drops = new DismountDrop();
        var a = new Entity(1, 1);
        drops.Riding(a, hipsZ: 3.0f, now: 10.0);
        var (lift0, jumping0) = drops.Free(a, standingHipsZ: 0.9f, now: 10.1);
        Assert.True(jumping0);
        Assert.InRange(lift0, 1.0f, 2.1f);
        float fall = DismountDrop.FallSeconds(2.1f);
        var (liftLater, _) = drops.Free(a, 0.9f, 10.1 + fall * 0.8);
        Assert.True(liftLater < lift0 * 0.5f, "falling");
        Assert.Equal((0f, true), drops.Free(a, 0.9f, 10.1 + fall + 0.1));                          // landed, crouched
        Assert.Equal((0f, false), drops.Free(a, 0.9f, 10.1 + fall + DismountDrop.LandSeconds + 0.1)); // up again

        var b = new Entity(2, 1);
        drops.Riding(b, hipsZ: 1.2f, now: 10.0);
        Assert.Equal((0f, false), drops.Free(b, 0.9f, 10.05));                                       // a landed Black Hawk: a step
        var c = new Entity(3, 1);
        drops.Riding(c, hipsZ: 4.0f, now: 10.0);
        Assert.Equal((0f, false), drops.Free(c, 0.9f, 12.0));                                        // not seen ending
    }

    /// <summary>
    /// ⭐ CE-1082 (C-2) — a WOUNDED man limps: his upper body bent ~15°, his right knee no longer bends (a stiff leg), his steps shorter —
    /// standing still he is still bent. ⭐ CE-1081 — a man carrying leans under the load and his hands go up to it; dragging, further.
    /// </summary>
    [Fact]
    public void CE1082_AWoundedManLimps_AndACarrierLeansUnderHisLoad()
    {
        var (world, db) = HeldWorld();
        using (world)
        {
            var e = Man(world, Vector3.Zero, health: 50f);
            var walking = new MotionPose(0f, 0f, 0.5f, Stride: 1f, KneeFlexL: 0.4f, KneeFlexR: 0.4f);
            var parts = BlockFigure.Parts(StanceId.Standing, soldier: true);
            var (_, limp) = EntityBodyLayer3D.Burdened(world, e, Carriage.Of(world, e, db), true, parts, walking);
            Assert.Equal(BlockFigure.WoundedLean, limp.Lean, 3);
            Assert.Equal(0f, limp.KneeFlexR);
            Assert.Equal(0.4f, limp.KneeFlexL, 3);
            Assert.True(limp.Swing < walking.Swing);

            var healthy = Man(world, Vector3.Zero);
            var (sameParts, same) = EntityBodyLayer3D.Burdened(world, healthy, Carriage.Of(world, healthy, db), true, parts, walking);
            Assert.Equal(walking, same);
            Assert.Same(parts, sameParts);

            var bearer = Man(world, Vector3.Zero);
            Carries(world, bearer, Man(world, Vector3.Zero, health: 20f), Fdp.Toolkit.Behavior.Components.CarryMode.Carried);
            var (arms, leaning) = EntityBodyLayer3D.Burdened(world, bearer, Carriage.Of(world, bearer, db), true, parts, walking);
            Assert.Equal(BlockFigure.CarryLean, leaning.Lean, 3);
            var size = ShapeKits.DefaultSize(VisualFamily.Person);
            var hand = Vector3.Transform(new Vector3(0.5f, 0f, 0f), arms[BlockFigure.TorsoIndex + 3].BodyTransform(size));   // left forearm's end
            Assert.True(hand.Z > 1.4f, $"his hand {hand} is up on the load");
        }
    }

    // ── aircraft (SISO-REF-010 platform / air categories) ──

    [Theory]
    [InlineData(20, VisualFamily.AttackHelicopter)]
    [InlineData(21, VisualFamily.Helicopter)]
    [InlineData(23, VisualFamily.Helicopter)]
    [InlineData(25, VisualFamily.Helicopter)]
    [InlineData(1, VisualFamily.Jet)]
    [InlineData(2, VisualFamily.AttackJet)]   // ⭐ CE-1092
    [InlineData(50, VisualFamily.Jet)]
    [InlineData(4, VisualFamily.CargoPlane)]
    [InlineData(3, VisualFamily.CargoPlane)]
    [InlineData(57, VisualFamily.CargoPlane)]
    [InlineData(0, VisualFamily.Unknown)]
    public void Air_TheDisCategory_PicksTheKit(byte category, VisualFamily expected)
    {
        var t = new TkbTemplate("air", 9100 + category) { DisType = new DISEntityType { Kind = 1, Domain = 2, Category = category } };
        Assert.Equal(expected, VisualFamilies.Of(t));
        Assert.Null(EntityTypeCatalog.FallbackIconName(t));   // no air glyph exists — the picker's icon is unchanged
    }

    [Fact]
    public void Air_TheJetsNoseCone_PointsForward()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Jet);
        var cone = ShapeKits.Jet.Parts.Single(p => p.Shape == PartShape.Cone);
        var m = cone.BodyTransform(size);
        var baseCentre = Vector3.Transform(Vector3.Zero, m);
        var apex = Vector3.Transform(new Vector3(0, 0, 1), m);
        Assert.True(apex.X > baseCentre.X + 1f, $"cone base {baseCentre} apex {apex}");
    }

    // ── built-in aircraft (CE-1041, Body.Geometry) ──

    [Theory]
    [InlineData(TkbEntityTypes.Heli_UH60, VisualFamily.Helicopter)]
    [InlineData(TkbEntityTypes.Jet_F16, VisualFamily.Jet)]
    [InlineData(TkbEntityTypes.Cargo_C130, VisualFamily.CargoPlane)]
    public void Aircraft_BuiltIn_HaveTheirKit_TheirGeometry_AndNoCarKinematics(long type, VisualFamily family)
    {
        var t = BuiltIn().GetByType(type);
        Assert.Equal(family, VisualFamilies.Of(t));
        Assert.Null(t.GetDescriptor<VehicleParametersDto>());            // no car kinematics for an aircraft
        var g = Assert.IsType<BodyGeometryDto>(t.GetDescriptor<BodyGeometryDto>());
        Assert.Equal(ReferencePointKind.CentreOfGravity, g.ReferencePoint);
        Assert.True(g.GroundContacts.Count >= 3, "a body rests on at least three points");

        // The size box's bottom is where the tyres touch: the drawing and the landing agree on the ground line.
        float lowestTyre = g.GroundContacts.Min(c => c.Z);
        Assert.InRange(g.BodyCentreZ - g.Height / 2f - lowestTyre, -0.05f, 0.05f);
        // ⭐ CE-12042 — the C-130H is fitted to unreal-ig's model: its centre of gravity is 2.7 m above the ground parked.
        if (type == TkbEntityTypes.Cargo_C130) Assert.Equal(2.7f, BodyGeometry.RestingHeight(g), 2);
        else Assert.InRange(BodyGeometry.RestingHeight(g), 1f, 4f);

        // ⭐ The map sizes the kit from the geometry, not the family default.
        var look = EntityBodyLayer3D.Resolve(t);
        Assert.Equal(new Vector3(g.Length, g.Width, g.Height), look.Size);
        Assert.Same(g, look.Geometry);
    }

    [Fact]
    public void Aircraft_AreListedInAddEntity_UnderTheirDisAirCategory()
    {
        var catalog = EntityTypeCatalog.Build(BuiltIn());
        Assert.Contains(catalog, e => e.TkbType == TkbEntityTypes.Heli_UH60 && e.Category.Contains("Utility Helicopter"));
        Assert.Contains(catalog, e => e.TkbType == TkbEntityTypes.Jet_F16 && e.Category.Contains("Fighter"));
        Assert.Contains(catalog, e => e.TkbType == TkbEntityTypes.Cargo_C130 && e.Category.Contains("Cargo"));
    }

    // ── articulation (§3.11) ──

    private static Vector3 Muzzle(ShapeKit kit, Vector3 size, ArticulationPose pose)
    {
        var gun = kit.Parts.Single(p => p.Role == PartRole.Gun);
        return Vector3.Transform(new Vector3(0, 0, 1), gun.BodyTransform(size, kit.Pivots, pose));   // the cylinder's far end
    }

    [Theory]
    [InlineData(VisualFamily.Tank)]
    [InlineData(VisualFamily.Afv)]
    public void Articulation_TheTurretTraverses_AndTheGunElevates_TheHullStays(VisualFamily family)
    {
        var kit = ShapeKits.For(family);
        var size = ShapeKits.DefaultSize(family);
        Assert.True(kit.IsArticulated);

        var ahead = Muzzle(kit, size, ArticulationPose.Neutral);
        var left = Muzzle(kit, size, new ArticulationPose(MathF.PI / 2f, 0f));
        var raised = Muzzle(kit, size, new ArticulationPose(0f, 0.3f));

        var pivot = new Vector2(kit.Pivots.Turret.X * size.X, kit.Pivots.Turret.Y * size.Y);
        float reach = 0.25f * size.X;
        Assert.True(ahead.X > pivot.X + reach && MathF.Abs(ahead.Y) < 0.01f, $"neutral muzzle {ahead}");
        Assert.True(left.Y > pivot.Y + reach && MathF.Abs(left.X - pivot.X) < 0.01f, $"turret 90° left: muzzle {left}");   // CCW = left
        Assert.True(raised.Z > ahead.Z + 0.3f, $"elevated muzzle {raised} vs {ahead}");

        Assert.InRange(Vector2.Distance(new Vector2(ahead.X, ahead.Y), pivot) - Vector2.Distance(new Vector2(left.X, left.Y), pivot), -0.01f, 0.01f);

        foreach (var hull in kit.Parts.Where(p => p.Role == PartRole.Hull))
            Assert.Equal(hull.BodyTransform(size), hull.BodyTransform(size, kit.Pivots, new ArticulationPose(1.2f, 0.4f)));
    }

    // ── the camera ──

    /// <summary>A fixed screen: the frame rail may have a window open in parallel, and the camera reads the window's size.</summary>
    private static readonly Vector2 Viewport = new(1280, 720);

    private static MapCamera Camera2D(Vector2 centre, float zoom)
    {
        var c = new MapCamera();
        var vp = Viewport;
        // ⭐ CE-1040 — the Target is the world point at the screen's top-left; north-up, the screen's top is the view's NORTH edge.
        var target = new Vector2(centre.X - vp.X / 2f / zoom, centre.Y + vp.Y / 2f / zoom);
        c.ApplyCameraView(new MapCameraView { Target = target, Zoom = zoom, SmoothTarget = target, SmoothZoom = zoom });
        return c;
    }

    [Fact]
    public void S1_TheOverheadPose_ShowsWhatThe2DMapShows_SameCentre_SameScale()
    {
        var two = Camera2D(new Vector2(250, -40), 2.5f);
        var three = new MapCamera3D { ViewportOverride = Viewport };
        three.Pose = three.OverheadMatching(two);

        var centre = three.ScreenToWorld(new Vector2(640, 360));
        Assert.InRange(Vector2.Distance(centre, new Vector2(250, -40)), 0f, 0.05f);
        Assert.InRange(three.MetresPerPixel, 1f / 2.5f * 0.999f, 1f / 2.5f * 1.001f);
        Assert.InRange(three.Zoom, 2.5f * 0.999f, 2.5f * 1.001f);
    }

    [Fact]
    public void S1_In3D_NorthIsUp_AndEastIsRight()
    {
        var three = new MapCamera3D { ViewportOverride = Viewport, LookAt = new Vector3(0, 0, 5), Distance = 200f };
        var centre = three.WorldToScreen(new Vector2(0, 0));
        var north = three.WorldToScreen(new Vector2(0, 20));
        var east = three.WorldToScreen(new Vector2(20, 0));
        Assert.True(north.Y < centre.Y - 10f, $"north {north} should be above the centre {centre}");
        Assert.True(east.X > centre.X + 10f, $"east {east} should be right of the centre {centre}");
    }

    [Theory]
    [InlineData(-89.9f, 300f)]
    [InlineData(-35f, 300f)]
    [InlineData(-12f, 80f)]
    public void S1_ScreenToWorld_AndBack_AreInverses_OnTheGround(float pitchDeg, float distance)
    {
        var three = new MapCamera3D { ViewportOverride = Viewport, LookAt = new Vector3(100, 50, 3), Distance = distance, Pitch = pitchDeg * MathF.PI / 180f, Yaw = 0.7f };
        foreach (var px in new[] { new Vector2(640, 360), new Vector2(200, 600), new Vector2(1100, 500) })
        {
            var ground = three.ScreenToWorld(px);
            var back = three.WorldToScreen(ground);
            Assert.InRange(Vector2.Distance(px, back), 0f, 0.5f);
        }
    }

    [Fact]
    public void S1_AHorizonPixel_GivesAFiniteFarPoint_NeverNaN()
    {
        var three = new MapCamera3D { ViewportOverride = Viewport, Distance = 50f, Pitch = -0.05f };
        var p = three.ScreenToWorld(new Vector2(640, 5));
        Assert.True(float.IsFinite(p.X) && float.IsFinite(p.Y));
    }

    [Fact]
    public void S1_TheSwitch_RoundTrips_The2DView()
    {
        var canvas = new Fdp.Toolkit.Vis2D.MapCanvas(input: null);
        var two = Camera2D(new Vector2(-120, 300), 1.7f);
        canvas.Camera = two;
        var sw = new MapViewSwitch(canvas, two, new MapCamera3D { ViewportOverride = Viewport });

        sw.Set(true, animate: false);
        Assert.True(sw.Is3D);
        Assert.Same(sw.Camera3D, canvas.Camera);
        Assert.InRange(sw.Camera3D.Pitch, sw.TiltPitch - 1e-3f, sw.TiltPitch + 1e-3f);

        sw.Set(false, animate: false);
        Assert.False(sw.Is3D);
        Assert.Same(two, canvas.Camera);
        Assert.InRange(two.Zoom, 1.7f * 0.999f, 1.7f * 1.001f);
        var centre = two.ScreenToWorld(new Vector2(640, 360));
        Assert.InRange(Vector2.Distance(centre, new Vector2(-120, 300)), 0f, 0.05f);
    }

    // ── CE-4084 (docs/DESIGN_Map_3D_Mode.md §6af) — the map's centre is the centre of the VISIBLE area ──────────────────────────

    private static readonly Vector2 BigView = new(1600, 900);
    private static readonly Vector2 OffCentre = new(1000, 380);   // the hole between docked panels, not the window's middle (800, 450)

    private static MapCamera3D DockedCamera(Vector2 centre) => new()
    {
        ViewportOverride = BigView,
        ViewCentreSource = _ => centre,
        GroundHeight = (_, _) => 0f,
        Pose = new CameraPose(new Vector3(10, 20, 0), 150f, 0.7f, -0.6f),
    };

    /// <summary>The projection exactly as it was before CE-4084 (principal point = the window's middle): the oracle for "no dockspace, no change".</summary>
    private static Vector2 OldWorldToScreen(MapCamera3D c, Vector3 world, Vector2 vp)
    {
        var v = world - c.Eye;
        float z = Vector3.Dot(v, c.Forward);
        float tan = MathF.Tan(c.FovyDegrees * MathF.PI / 360f), aspect = vp.X / vp.Y;
        float nx = Vector3.Dot(v, c.Right) / (z * tan * aspect), ny = Vector3.Dot(v, c.Up) / (z * tan);
        return new Vector2((nx + 1f) * 0.5f * vp.X, (1f - ny) * 0.5f * vp.Y);
    }

    private static Vector3 OldRayDirection(MapCamera3D c, Vector2 px, Vector2 vp)
    {
        float nx = 2f * px.X / vp.X - 1f, ny = 1f - 2f * px.Y / vp.Y;
        float tan = MathF.Tan(c.FovyDegrees * MathF.PI / 360f), aspect = vp.X / vp.Y;
        return Vector3.Normalize(c.Forward + c.Right * (nx * tan * aspect) + c.Up * (ny * tan));
    }

    /// <summary>⭐ CE-4084 SC1 — with an off-centre visible area c: the look-at point is drawn AT c; a pixel's ray and the world point's pixel are inverses
    /// (the pick equals the draw); the frustum Raylib is given puts the view axis at NDC (0,0) of c, with the field of view's scale unchanged.</summary>
    [Fact]
    public void CE4084_OffCentre_TheLookAtIsDrawnAtTheVisibleCentre_PickEqualsDraw_AndTheFrustumAgrees()
    {
        var cam = DockedCamera(OffCentre);
        var at = cam.WorldToScreen(cam.LookAt);
        Assert.InRange(Vector2.Distance(at, OffCentre), 0f, 0.05f);

        foreach (var p in new[] { new Vector2(300, 200), new Vector2(1000, 380), new Vector2(1500, 800), new Vector2(120, 700) })
        {
            var onRay = cam.Eye + cam.RayDirection(p) * 90f;
            Assert.InRange(Vector2.Distance(cam.WorldToScreen(onRay), p), 0f, 0.1f);
        }

        // the frustum: the view axis (x = y = 0 on the near plane) lands on the pixel c; the width/height (the scale) are the symmetric ones
        double near = cam.NearClip;
        var f = MapCamera3D.FrustumBounds(BigView, OffCentre, cam.FovyDegrees, near);
        double pxX = (0 - f.Left) / (f.Right - f.Left) * BigView.X, pxY = (f.Top - 0) / (f.Top - f.Bottom) * BigView.Y;
        Assert.Equal(OffCentre.X, pxX, 2);
        Assert.Equal(OffCentre.Y, pxY, 2);
        var sym = MapCamera3D.FrustumBounds(BigView, BigView / 2f, cam.FovyDegrees, near);
        Assert.Equal(sym.Right - sym.Left, f.Right - f.Left, 6);
        Assert.Equal(sym.Top - sym.Bottom, f.Top - f.Bottom, 6);
        Assert.Equal(-sym.Left, sym.Right, 9);                 // and the centred one is exactly symmetric — Raylib's own
        Assert.Equal(-sym.Bottom, sym.Top, 9);
    }

    /// <summary>⭐ CE-4084 SC2 — with the visible centre at the window's middle, the projection and the ray are what they were before.</summary>
    [Fact]
    public void CE4084_CentredVisibleArea_ChangesNothing_ProjectionAndRayAreTheOldOnes()
    {
        var cam = DockedCamera(BigView / 2f);
        foreach (var w in new[] { new Vector3(10, 20, 0), new Vector3(60, -30, 5), new Vector3(-20, 90, 12) })
            Assert.InRange(Vector2.Distance(cam.WorldToScreen(w), OldWorldToScreen(cam, w, BigView)), 0f, 0.01f);
        foreach (var p in new[] { new Vector2(0, 0), new Vector2(800, 450), new Vector2(1234, 321) })
            Assert.InRange(Vector3.Distance(cam.RayDirection(p), OldRayDirection(cam, p, BigView)), 0f, 1e-5f);
        var f = MapCamera3D.FrustumBounds(BigView, BigView / 2f, cam.FovyDegrees, 1.0);
        Assert.Equal(-f.Left, f.Right, 9);
    }

    /// <summary>⭐ CE-4084 SC3 — the wheel zooms toward the VISIBLE centre: the eye travels along the view axis, which passes through c, so the
    /// ground point under c is the same after the glide as before.</summary>
    [Fact]
    public void CE4084_TheWheel_HeadsForTheWorldPointUnderTheVisibleCentre()
    {
        var cam = DockedCamera(OffCentre);
        var input = new FakeInput { MousePosition = new Vector2(600, 400) };
        cam.Update(0.016f);
        var before = cam.ScreenToWorld(OffCentre);
        var eyeBefore = cam.Eye;

        input.MouseWheelMove = 1f; Frame(cam, input);
        input.MouseWheelMove = 0f; for (int i = 0; i < 60; i++) Frame(cam, input);

        Assert.True(Vector3.Distance(eyeBefore, cam.Eye) > 0.5f, "the wheel did not travel");   // ⭐ CE-4408 — the eye flies; Distance is no longer what the wheel moves
        var after = cam.ScreenToWorld(OffCentre);
        Assert.InRange(Vector2.Distance(before, after), 0f, 0.1f);
    }

    /// <summary>⭐ CE-4084 SC5 — 2-D ↔ 3-D keeps the world point at the visible centre: the overhead pose that matches a 2-D camera, and the 2-D
    /// camera matched back by the switch, both centre the same ground point at c.</summary>
    [Fact]
    public void CE4084_TheSwitch_KeepsTheWorldPointAtTheVisibleCentre_BothWays()
    {
        var focus = new Vector2(250, -40);
        var two = new MapCamera { ViewportOverride = BigView, ViewCentreSource = _ => OffCentre };
        two.Zoom = 2.5f;
        two.Update(0.016f);                                  // anchors the 2-D camera at c
        two.FocusOn(focus);
        two.Update(0.016f);
        Assert.InRange(Vector2.Distance(two.WorldToScreen(focus), OffCentre), 0f, 0.05f);

        var three = new MapCamera3D { ViewportOverride = BigView, ViewCentreSource = _ => OffCentre };
        three.Pose = three.OverheadMatching(two);            // 2-D → 3-D
        Assert.InRange(Vector2.Distance(new Vector2(three.LookAt.X, three.LookAt.Y), focus), 0f, 0.05f);
        Assert.InRange(Vector2.Distance(three.WorldToScreen(new Vector2(focus.X, focus.Y)), OffCentre), 0f, 0.05f);

        var canvas = new Fdp.Toolkit.Vis2D.MapCanvas(input: null);
        canvas.Camera = two;
        var sw = new MapViewSwitch(canvas, two, new MapCamera3D { ViewportOverride = BigView, ViewCentreSource = _ => OffCentre });
        sw.Set(true, animate: false);
        sw.Set(false, animate: false);                       // 3-D → 2-D
        Assert.InRange(Vector2.Distance(two.ScreenToWorld(OffCentre), focus), 0f, 0.05f);
    }

    // ── CE-1033 S4 — the terrain by surface and material, water ──

    [Fact]
    public void S4_TheTerrainTags_LeaveTheNavmeshSoupUnchanged_AndColourForestAndWater()
    {
        var town = TestTown();
        Fdp.Toolkit.Terrain.TerrainWorldMesh.Build(town, out var soupV, out var soupI);
        Fdp.Toolkit.Terrain.TerrainWorldMesh.Build(town, out var tagV, out var tagI, out var tags);
        Assert.Equal(soupV, tagV);                                       // the navmesh is baked from exactly the same triangles
        Assert.Equal(soupI, tagI);
        Assert.Equal(tagI.Length / 3, tags.Length);
        Assert.Contains(tags, t => t.Kind == Fdp.Toolkit.Terrain.TerrainTriangleKind.Wall && t.Material == "concrete");
        Assert.Contains(tags, t => t.Material == Fdp.Toolkit.Terrain.TerrainWorldMesh.ForestMaterial);   // test-town has a forest

        var geometry = WorldQuery.RenderGeometryOf(WorldWith(town))!;
        geometry.BuildTagged(out var verts, out var indices, out var kinds, out var materials);
        Assert.Contains(TerrainSurfaceKind.Water, kinds);                                     // and a pond, drawn into its hole
        Assert.Equal(kinds.Length, materials.Length);
        TerrainLayer3D.BuildVertexData(verts, indices, kinds, materials, out _, out var normals, out var colours);
        int water = Array.IndexOf(kinds, TerrainSurfaceKind.Water);
        Assert.Equal(TerrainLayer3D.WaterColor, colours[3 * water]);
        Assert.True(normals[3 * water].Y > 0.9f, "the water faces up");
        int forest = Array.IndexOf(materials, "forest");
        Assert.Equal(TerrainLayer3D.ForestColor with { A = 249 }, colours[3 * forest]);   // ⭐ CE-1333 — the alpha is the material code
        int wall = Enumerable.Range(0, kinds.Length).First(i => kinds[i] == TerrainSurfaceKind.Wall && materials[i] == "concrete");
        Assert.Equal(247, colours[3 * wall].A);                                                   // a concrete wall: panels
        int roof = Enumerable.Range(0, kinds.Length).First(i => kinds[i] == TerrainSurfaceKind.Roof);
        Assert.Contains(colours[3 * roof].A, new byte[] { 241, 245 });                            // a roof: tiles (241: a brick one)
        Assert.Equal(new Raylib_cs.Color(172, 96, 72, 255), TerrainLayer3D.ColourOf(TerrainSurfaceKind.Wall, "brick"));
        Assert.Equal(TerrainLayer3D.RoofColor, TerrainLayer3D.ColourOf(TerrainSurfaceKind.Roof, "concrete"));
    }

    // ── CE-1033 S4 — things come alive (§6 S4): wheels roll, limbs swing, a rotor turns ──

    [Fact]
    public void S4_WheelsRollByTheDistanceDriven_BackwardsInReverse_AndATeleportDoesNotSpinThem()
    {
        var t = new MotionTracker();
        var car = new Entity(1, 1);
        var size = new Vector3(4.5f, 1.8f, 1.5f);
        float radius = ShapeKits.WheelRadiusOfHeight * size.Z;
        t.Advance(car, Vector3.Zero, Quaternion.Identity, VisualFamily.WheeledCar, size, 0, false);
        var p = t.Advance(car, new Vector3(1f, 0, 0), Quaternion.Identity, VisualFamily.WheeledCar, size, 0.1, false);
        Assert.Equal(1f / radius % (MathF.PI * 2f), p.WheelRoll, 3);
        p = t.Advance(car, new Vector3(0.5f, 0, 0), Quaternion.Identity, VisualFamily.WheeledCar, size, 0.2, false);
        Assert.Equal(0.5f / radius % (MathF.PI * 2f), p.WheelRoll, 3);                        // reversing rolls back
        var before = p.WheelRoll;
        p = t.Advance(car, new Vector3(500f, 0, 0), Quaternion.Identity, VisualFamily.WheeledCar, size, 0.3, false);
        Assert.Equal(before, p.WheelRoll, 4);                                                  // a teleport is not driving
    }

    [Fact]
    public void S4_AWalkingFigureSwingsItsLimbs_AStandingOneDoesNot_ByTheSharedGaitRule()
    {
        var t = new MotionTracker();
        var man = new Entity(2, 1);
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        float maxSwing = 0f, minSwing = 0f;
        for (int i = 0; i <= 60; i++)   // 1.5 m/s for 2 s at 30 Hz — a full walk
        {
            var pose = t.Advance(man, new Vector3(i * 0.05f, 0, 0), Quaternion.Identity, VisualFamily.Person, size, i / 30.0, false);
            maxSwing = MathF.Max(maxSwing, pose.Swing); minSwing = MathF.Min(minSwing, pose.Swing);
        }
        Assert.True(maxSwing > 0.3f && minSwing < -0.3f, $"the legs swing both ways at a walk ({minSwing}..{maxSwing})");
        var still = t.Advance(man, new Vector3(3f, 0, 0), Quaternion.Identity, VisualFamily.Person, size, 2.1, false);
        Assert.Equal(0f, still.Swing);

        // the left leg's foot goes FORWARD (+x) on a positive swing
        var leg = BlockFigure.Parts(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, false)
                             .Last(k => k.Role == PartRole.LegLeft);   // WL-6c — the shin (thigh + shin swing together from the hip)
        var foot = Vector3.Transform(new Vector3(0.5f, 0, 0), leg.BodyTransform(size, default, ArticulationPose.Neutral, new MotionPose(0, 0, 0.4f)));
        var footStill = Vector3.Transform(new Vector3(0.5f, 0, 0), leg.BodyTransform(size));
        Assert.True(foot.X > footStill.X + 0.1f, $"left foot forward: {foot} vs {footStill}");
    }

    [Fact]
    public void S4_AStanceChange_Blends_HalfWayIsBetweenTheTwoPoses()
    {
        var stand = BlockFigure.Parts(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, true);
        var prone = BlockFigure.Parts(Fdp.Toolkit.Tkb.Domain.StanceId.Prone, true);
        var half = BlockFigure.Blend(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, Fdp.Toolkit.Tkb.Domain.StanceId.Prone, 0.5f, true);
        Assert.Equal(stand.Length, half.Length);
        for (int i = 0; i < half.Length; i++)
            Assert.InRange(Vector3.Distance(half[i].Centre, (stand[i].Centre + prone[i].Centre) / 2f), 0f, 1e-4f);
        Assert.Same(prone, BlockFigure.Blend(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, Fdp.Toolkit.Tkb.Domain.StanceId.Prone, 1f, true));
    }

    // ── ⭐ WL-6 (docs/DESIGN_Weapon_Layers.md W-13e, R-272) — the rifle in the weapon brain's posture ─────────────────────────────

    private static Vector3 End(KitPart p, Vector3 size, float along = 0.5f) => Vector3.Transform(new Vector3(along, 0, 0), p.BodyTransform(size));

    private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        float t = Math.Clamp(Vector3.Dot(p - a, ab) / ab.LengthSquared(), 0f, 1f);
        return Vector3.Distance(p, a + ab * t);
    }

    /// <summary>⭐ WL-6 (W-13e) — at ease the rifle hangs low, muzzle down; ready it is at the chest, muzzle forward and down; aimed it
    /// is level at the shoulder. In every posture and stance both hands are ON the rifle and each arm's two segments meet at the elbow.</summary>
    [Theory]
    [InlineData(StanceId.Standing)]
    [InlineData(StanceId.Crouched)]
    public void WL6_TheRifleIsHeldInThePosture_HandsOnIt_ElbowsJoined(StanceId stance)
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        float Muzzle(WeaponPostureKind k) => End(BlockFigure.Parts(stance, true, k)[^1], size).Z;
        float Stock(WeaponPostureKind k) => End(BlockFigure.Parts(stance, true, k)[^1], size, -0.5f).Z;
        Assert.True(Muzzle(WeaponPostureKind.AtEase) < Muzzle(WeaponPostureKind.Ready), "at ease is lower than ready");
        Assert.True(Muzzle(WeaponPostureKind.Ready) < Muzzle(WeaponPostureKind.Aimed), "ready is lower than aimed");
        Assert.Equal(Stock(WeaponPostureKind.Aimed), Muzzle(WeaponPostureKind.Aimed), 2);          // aimed is level
        Assert.True(Muzzle(WeaponPostureKind.AtEase) < Stock(WeaponPostureKind.AtEase) - 0.4f, "at ease: muzzle well down");

        foreach (WeaponPostureKind k in Enum.GetValues(typeof(WeaponPostureKind)))
        {
            var parts = BlockFigure.Parts(stance, true, k);
            Assert.Equal(BlockFigure.Parts(stance, false).Length + 1, parts.Length);
            var rifle = parts[^1];
            Vector3 stock = End(rifle, size, -0.5f), muzzle = End(rifle, size);
            for (int arm = BlockFigure.TorsoIndex + 2; arm <= BlockFigure.TorsoIndex + 4; arm += 2)   // left then right: upper arm, forearm
            {
                Assert.InRange(Vector3.Distance(End(parts[arm], size), End(parts[arm + 1], size, -0.5f)), 0f, 0.01f);   // the elbow
                Assert.InRange(DistanceToSegment(End(parts[arm + 1], size), stock, muzzle), 0f, 0.07f);                // the hand on the rifle
            }
            Assert.All(parts, p => Assert.False(p.Role is PartRole.ArmLeft or PartRole.ArmRight, "an armed soldier's arms hold the rifle — they do not swing"));
        }
    }

    /// <summary>⭐ WL-6 — a civilian's arm swings as one piece from the shoulder: the forearm follows the upper arm.</summary>
    [Fact]
    public void WL6_ACiviliansArm_SwingsFromTheShoulder_ForearmAndAll()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var parts = BlockFigure.Parts(StanceId.Standing, false);
        var swing = new MotionPose(0, 0, 0.5f);
        var upper = parts[BlockFigure.TorsoIndex + 2]; var fore = parts[BlockFigure.TorsoIndex + 3];
        Assert.Equal(PartRole.ArmLeft, upper.Role);
        Assert.Equal(PartRole.ArmLeft, fore.Role);
        var elbow = Vector3.Transform(new Vector3(0.5f, 0, 0), upper.BodyTransform(size, default, ArticulationPose.Neutral, swing));
        var forearmTop = Vector3.Transform(new Vector3(-0.5f, 0, 0), fore.BodyTransform(size, default, ArticulationPose.Neutral, swing));
        Assert.InRange(Vector3.Distance(elbow, forearmTop), 0f, 0.01f);
        var hand = Vector3.Transform(new Vector3(0.5f, 0, 0), fore.BodyTransform(size, default, ArticulationPose.Neutral, swing));
        Assert.True(hand.X < End(fore, size).X - 0.15f, $"the left arm swings BACK on a positive swing: {hand}");
    }

    /// <summary>⭐ WL-6 (W-13e) — a running figure leans forward from the hip (12° at a full run), a walking one barely, a still one not;
    /// the legs do not lean.</summary>
    [Fact]
    public void WL6_ARunningFigureLeansForward_FromTheHip()
    {
        var t = new MotionTracker();
        var man = new Entity(3, 1);
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        MotionPose pose = default;
        for (int i = 0; i <= 30; i++) pose = t.Advance(man, new Vector3(i * 0.2f, 0, 0), Quaternion.Identity, VisualFamily.Person, size, i / 30.0, false);   // 6 m/s
        Assert.Equal(MotionTracker.RunLean, pose.Lean, 2);
        var still = t.Advance(man, new Vector3(6f, 0, 0), Quaternion.Identity, VisualFamily.Person, size, 1.1, false);
        Assert.Equal(0f, still.Lean);

        var parts = BlockFigure.Parts(StanceId.Standing, true);
        var head = parts[BlockFigure.TorsoIndex + 1];
        var leaning = new MotionPose(0, 0, 0, Lean: MotionTracker.RunLean, HipZ: 0.5f);
        var headAt = Vector3.Transform(Vector3.Zero, head.BodyTransform(size, default, ArticulationPose.Neutral, leaning));
        Assert.True(headAt.X > 0.12f, $"the head goes forward: {headAt}");
        var leg = parts[0];
        Assert.Equal(Vector3.Transform(Vector3.Zero, leg.BodyTransform(size)),
                     Vector3.Transform(Vector3.Zero, leg.BodyTransform(size, default, ArticulationPose.Neutral, leaning)));
    }

    /// <summary>⭐ WL-6 (W-13e) — an AIMED soldier turns his upper body toward his target (his heading does not change) and pitches it;
    /// the turn is clamped at 75°; a soldier not aimed, or aimed at nothing placeable, does not turn.</summary>
    [Fact]
    public void WL6_AnAimedSoldierTurnsAndPitchesTowardHisTarget_Clamped()
    {
        var world = new EntityRepository();
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var man = world.CreateEntity();
        var tf = new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity };
        world.AddComponent(man, tf);
        var target = world.CreateEntity();
        world.AddComponent(target, new SimTransform { Position = new Vector3(20f, 20f, -10f), Rotation = Quaternion.Identity });
        world.AddComponent(man, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = WeaponPostureKind.Ready, Target = target });
        Assert.False(EntityBodyLayer3D.TryAim(world, man, tf, size, StanceId.Standing, out _, out _));      // ready: not aimed

        world.SetComponent(man, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = WeaponPostureKind.Aimed, Target = target });
        Assert.True(EntityBodyLayer3D.TryAim(world, man, tf, size, StanceId.Standing, out float twist, out float pitch));
        Assert.Equal(MathF.PI / 4f, twist, 2);                                     // 45° to the left
        Assert.True(pitch < -0.2f, $"pitched down at the lower target: {pitch}");

        world.SetComponent(target, new SimTransform { Position = new Vector3(-10f, 1f, 1f), Rotation = Quaternion.Identity });
        Assert.True(EntityBodyLayer3D.TryAim(world, man, tf, size, StanceId.Standing, out twist, out _));
        Assert.Equal(EntityBodyLayer3D.MaxAimTwist, twist, 3);                     // behind him: clamped

        world.SetComponent(man, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = WeaponPostureKind.Aimed, Point = new Vector3(0f, -30f, 1.4f) });
        Assert.True(EntityBodyLayer3D.TryAim(world, man, tf, size, StanceId.Standing, out twist, out _));
        Assert.Equal(-EntityBodyLayer3D.MaxAimTwist, twist, 3);                    // a point square to his right — clamped at 75°
    }

    /// <summary>⭐ WL-6b (docs/DESIGN_Weapon_Layers.md §5h) — a posture change moves the rifle over 0.3 s of SIM time: a unit first seen
    /// is simply in its posture; halfway the muzzle is between the two poses; a pause (no sim time) freezes it; a change mid-blend starts
    /// from the nearer end; a clock that goes back snaps.</summary>
    [Fact]
    public void WL6b_APostureChangeMovesTheRifleOverSimTime_NotInOneFrame()
    {
        var blend = new PostureBlend();
        var man = new Entity(7, 1);
        Assert.Equal((WeaponPostureKind.AtEase, WeaponPostureKind.AtEase, 1f), blend.Posture(man, WeaponPostureKind.AtEase, 10.0));
        var (from, to, t) = blend.Posture(man, WeaponPostureKind.Aimed, 10.0);          // the weapon brain raises it
        Assert.Equal((WeaponPostureKind.AtEase, WeaponPostureKind.Aimed, 0f), (from, to, t));
        Assert.Equal(0.5f, blend.Posture(man, WeaponPostureKind.Aimed, 10.15).T, 3);
        Assert.Equal(0.5f, blend.Posture(man, WeaponPostureKind.Aimed, 10.15).T, 3);     // paused: frozen
        Assert.Equal(1f, blend.Posture(man, WeaponPostureKind.Aimed, 10.4).T);
        blend.Posture(man, WeaponPostureKind.Ready, 11.0);                                  // a new change …
        var mid = blend.Posture(man, WeaponPostureKind.AtEase, 11.2);                       // … and another at 2/3 of it
        Assert.Equal((WeaponPostureKind.Ready, WeaponPostureKind.AtEase), (mid.From, mid.To));   // from the nearer end
        Assert.Equal(1f, blend.Posture(man, WeaponPostureKind.AtEase, 5.0).T);              // a replay jump back: snapped

        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        float Muzzle(KitPart[] parts) => Vector3.Transform(new Vector3(0.5f, 0, 0), parts[^1].BodyTransform(size)).Z;
        float low = Muzzle(BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.AtEase));
        float high = Muzzle(BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.Aimed));
        float half = Muzzle(BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.AtEase, WeaponPostureKind.Aimed, 0.5f));
        Assert.InRange(half, low + 0.1f, high - 0.1f);
        // a soldier walking while he raises his rifle keeps swinging his legs (a posture blend keeps the parts' roles)
        var halfway = BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.AtEase, WeaponPostureKind.Aimed, 0.5f);
        Assert.Equal(PartRole.LegLeft, halfway[0].Role);
        Assert.Equal(PartRole.LegRight, halfway[2].Role);
    }

    /// <summary>⭐ <c>CE-1348</c> — C (crouch) or Z (prone): the drawn figure — and so the eye the first-person camera sits at — goes
    /// SMOOTHLY to the new height. The logical stance changes in the tick it is ordered and the muscle reports its blend a tick later
    /// (first Idle in the OLD stance, then Transitioning from 0): the head never drops to the new height and back up, a muscle blend that
    /// runs ahead is followed, and a change of mind mid-way turns round from where the head is.
    /// ✅ Red-proof: StanceBlend bypassed (the logical stance drawn at once, the old muscle-only blend) ⇒ the head drops and rises.</summary>
    /// <summary>⭐ CE-4862 (Windows re-check, `2026-12-10`) — a figure last drawn crouched whose body has SETTLED prone (the muscle idle in it) is drawn prone at once, even
    /// on a held frame (the clock not moving): 📐 the director's still at 22.4 s after a forward review seek drew the prone Runner crouched — the blend started at the
    /// still's own time and the paused clock never moved it. A body still TRANSITIONING blends as before. 🔴 Red-proof: drop the settled rule ⇒ T 0 ⇒ red.</summary>
    [Fact]
    public void CE4862_ABodySettledInTheStance_IsDrawnThere_OnAHeldFrame()
    {
        var blend = new StanceBlend();
        var man = new Entity(9, 1);
        Hrot.MuscleCharacter.Animation.Components.StanceStatus Muscle(StanceId current, bool moving)
            => new() { CurrentStance = current, Phase = moving ? Hrot.MuscleCharacter.Animation.Components.StanceTransitionPhase.Transitioning : Hrot.MuscleCharacter.Animation.Components.StanceTransitionPhase.Idle };
        blend.Of(man, StanceId.Crouched, 1.0, Muscle(StanceId.Crouched, false));                 // the review's start: crouched
        Assert.Equal((StanceId.Prone, StanceId.Prone, 1f), blend.Of(man, StanceId.Prone, 22.4, Muscle(StanceId.Prone, false)));   // seeked to 22.4 s: settled prone
        Assert.Equal((StanceId.Prone, StanceId.Prone, 1f), blend.Of(man, StanceId.Prone, 22.4, Muscle(StanceId.Prone, false)));   // and held there
        var (from, to, t) = blend.Of(man, StanceId.Crouched, 23.0, Muscle(StanceId.Prone, false));     // ordered up: the body has not started ⇒ a blend from prone
        Assert.Equal((StanceId.Prone, StanceId.Crouched), (from, to)); Assert.True(t < 1f);
    }

    /// <summary>⭐ CE-6570 — a man climbing (muscle idle Crouched, the order still Standing) is drawn crouched; an ordinary crouch / stand order draws as ordered, also while the muscle is mid-change.
    /// 🔴 Red-proof: draw the logical stance only ⇒ the climbing man is upright.</summary>
    [Fact]
    public void CE6570_AManHeldLowByHisBody_IsDrawnLow()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
        w.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
        var e = w.CreateEntity();
        w.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing });
        w.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = Fdp.Toolkit.Tkb.Domain.StanceId.Crouched });
        Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, EntityBodyLayer3D.DrawnStanceOf(w, e));
        w.SetComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Phase = Hrot.MuscleCharacter.Animation.Components.StanceTransitionPhase.Transitioning });
        Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, EntityBodyLayer3D.DrawnStanceOf(w, e));   // standing up: toward the order
        w.SetComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceStatus { CurrentStance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing });
        w.SetComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Crouched });
        Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, EntityBodyLayer3D.DrawnStanceOf(w, e));
    }

    [Fact]
    public void CE1348_CrouchAndProne_MoveTheHeadSmoothly_NeverDownAndBackUp()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        float Head(StanceId from, StanceId to, float t)
            => Vector3.Transform(Vector3.Zero, BlockFigure.Blend(from, to, t, true)[BlockFigure.HeadIndex].BodyTransform(size)).Z;
        var blend = new StanceBlend();
        var man = new Entity(9, 1);
        Hrot.MuscleCharacter.Animation.Components.StanceStatus Muscle(StanceId current, bool moving, float progress = 0f)
            => new() { CurrentStance = current, Phase = moving ? Hrot.MuscleCharacter.Animation.Components.StanceTransitionPhase.Transitioning : Hrot.MuscleCharacter.Animation.Components.StanceTransitionPhase.Idle, TransitionProgress = progress };

        blend.Of(man, StanceId.Standing, 10.0, Muscle(StanceId.Standing, false));
        float standing = Head(StanceId.Standing, StanceId.Standing, 1f), crouched = Head(StanceId.Crouched, StanceId.Crouched, 1f);
        float last = standing;
        var frames = new (double At, Hrot.MuscleCharacter.Animation.Components.StanceStatus Muscle)[]
        {
            (10.016, Muscle(StanceId.Standing, false)),          // C pressed: the logical stance is crouched, the muscle has not started
            (10.033, Muscle(StanceId.Standing, true, 0f)),       // its blend starts at 0
            (10.10, Muscle(StanceId.Standing, true, 0.5f)),      // and runs ahead of ours: followed
            (10.12, Muscle(StanceId.Standing, true, 0.1f)),      // a stale sample behind: never stepped back
            (10.30, Muscle(StanceId.Standing, true, 0.9f)),
            (10.50, Muscle(StanceId.Crouched, false)),
        };
        foreach (var (at, muscle) in frames)
        {
            var (f, to, t) = blend.Of(man, StanceId.Crouched, at, muscle);
            float head = Head(f, to, t);
            Assert.True(head <= last + 1e-4f, $"at {at}: the head rose from {last} to {head}");
            Assert.True(head >= crouched - 1e-4f, $"at {at}: the head went below the crouch ({head} < {crouched})");
            last = head;
        }
        Assert.Equal(crouched, last, 3);

        // the first frame after the order shows the OLD height, not the new one (the jump this fixes)
        var other = new Entity(10, 1);
        blend.Of(other, StanceId.Standing, 20.0);
        var first = blend.Of(other, StanceId.Prone, 20.0, Muscle(StanceId.Standing, false));
        Assert.Equal(standing, Head(first.From, first.To, first.T), 3);
        var mid = blend.Of(other, StanceId.Prone, 20.0 + StanceBlend.ProneSeconds / 2);
        float midHead = Head(mid.From, mid.To, mid.T);
        var back = blend.Of(other, StanceId.Standing, 20.0 + StanceBlend.ProneSeconds / 2);   // a change of mind halfway down
        Assert.Equal(midHead, Head(back.From, back.To, back.T), 2);                           // turns round from where the head is
        Assert.Equal(standing, Head(StanceId.Standing, StanceId.Standing, 1f), 3);
        var up = blend.Of(other, StanceId.Standing, 20.0 + StanceBlend.ProneSeconds * 2);
        Assert.Equal(standing, Head(up.From, up.To, up.T), 3);
    }

    /// <summary>⭐ WL-6b — the aimed body TURNS toward its target over a fraction of a second instead of jumping, and turns back when
    /// it is no longer aimed; a pause freezes it; a unit first seen is already turned.</summary>
    [Fact]
    public void WL6b_TheAimTurnEasesIn_AndBackOut()
    {
        var blend = new PostureBlend();
        var man = new Entity(8, 1);
        Assert.Equal((0f, 0f), blend.Aim(man, 0f, 0f, 1.0));
        var (twist, _) = blend.Aim(man, 1.0f, 0f, 1.05);
        Assert.InRange(twist, 0.2f, 0.5f);                                  // 0.05 s in: part of the way
        Assert.Equal(twist, blend.Aim(man, 1.0f, 0f, 1.05).Twist);          // paused: frozen
        Assert.InRange(blend.Aim(man, 1.0f, 0f, 1.6).Twist, 0.95f, 1.0f);    // ~0.5 s: there
        Assert.InRange(blend.Aim(man, 0f, 0f, 1.65).Twist, 0.5f, 0.8f);      // no longer aimed: turning back
        var other = new Entity(9, 1);
        Assert.Equal(0.7f, blend.Aim(other, 0.7f, 0f, 2.0).Twist);           // first seen: already turned
    }

    /// <summary>
    /// ⭐ CE-1204 (docs/DESIGN_Entity_Control.md §8l LK-5, R-1017) — the drawn HEAD points where his eyes do: it turns on its neck by the
    /// replicated look's head yaw less the torso's drawn twist (within the neck), its face with it; nothing else of the figure moves, and a
    /// man with no look keeps his head on his body; the turn eases in. ✅ Red-proof: the head rotation in <c>BodyTransform</c> removed ⇒
    /// the face stays forward.
    /// </summary>
    [Fact]
    public void CE1204_TheDrawnHead_TurnsWhereHisEyesPoint_LessTheTorsosTwist()
    {
        var world = new EntityRepository();
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<Fdp.Toolkit.Perception.Look.LookState>();
        var man = world.CreateEntity();
        world.AddComponent(man, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        Assert.Equal(0f, EntityBodyLayer3D.HeadTurnOf(world, man, 0f));                              // no look: on his body
        world.AddComponent(man, new Fdp.Toolkit.Perception.Look.LookState { HeadYaw = (Fdp.Core.Angle)(0.6f) });
        Assert.Equal(0.6f, EntityBodyLayer3D.HeadTurnOf(world, man, 0f), 4);                        // no twist: all of it is the neck
        Assert.Equal(0.4f, EntityBodyLayer3D.HeadTurnOf(world, man, 0.2f), 4);                      // the torso already turned 0.2
        Assert.Equal(-70f * MathF.PI / 180f, EntityBodyLayer3D.HeadTurnOf(world, man, 1.3f - 0.6f + 1.3f), 3);   // within the neck

        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var parts = BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.AtEase);
        var head = parts[BlockFigure.HeadIndex];
        Assert.Equal(FaceOn.Front, head.Face);
        var turned = MotionPose.Still with { HeadTurn = MathF.PI / 2f };
        Vector3 Face(MotionPose m) => Vector3.Transform(new Vector3(0.5f, 0f, 0f), head.BodyTransform(size, default, ArticulationPose.Neutral, m))
                                      - Vector3.Transform(Vector3.Zero, head.BodyTransform(size, default, ArticulationPose.Neutral, m));
        Assert.True(Face(MotionPose.Still).X > 0.05f, "the face looks forward");
        var left = Face(turned);
        Assert.True(left.Y > 0.05f && MathF.Abs(left.X) < 1e-3f, $"turned 90° left the face looks left: {left}");
        Assert.Equal(Vector3.Transform(Vector3.Zero, head.BodyTransform(size)),
                     Vector3.Transform(Vector3.Zero, head.BodyTransform(size, default, ArticulationPose.Neutral, turned)));   // on its neck
        Assert.Equal(parts[4].BodyTransform(size), parts[4].BodyTransform(size, default, ArticulationPose.Neutral, turned));  // the torso stays

        var blend = new PostureBlend();
        Assert.Equal(0f, blend.Head(man, 0f, 1.0));
        Assert.InRange(blend.Head(man, 1.0f, 1.05), 0.2f, 0.4f);                                     // 0.05 s in: part of the way
        Assert.InRange(blend.Head(man, 1.0f, 1.8), 0.98f, 1.0f);                                     // there
        world.Dispose();
    }

    // ── ⭐ WL-6c — knees: the athletic fighting stance, the combat glide, the walking knee ─────────────────────────────────────────

    private static Vector3 Point(KitPart p, Vector3 size, float along) => Vector3.Transform(new Vector3(along, 0, 0), p.BodyTransform(size));

    /// <summary>⭐ WL-6c — the knee keeps the thigh and shin lengths, bends forward, and a leg out of reach is straight.</summary>
    [Fact]
    public void WL6c_TheKneeIsSolvedFromHipAndAnkle()
    {
        var hip = new Vector3(0, 0, 0.8f); var ankle = new Vector3(0.1f, 0, 0.02f);
        var knee = BlockFigure.Knee(hip, ankle, 0.44f, 0.44f, Vector3.UnitX);
        Assert.Equal(0.44f, Vector3.Distance(hip, knee), 3);
        Assert.Equal(0.44f, Vector3.Distance(knee, ankle), 3);
        Assert.True(knee.X > 0.1f, $"the knee bends forward: {knee}");
        var straight = BlockFigure.Knee(new Vector3(0, 0, 0.9f), new Vector3(0, 0, -0.5f), 0.44f, 0.44f, Vector3.UnitX);
        Assert.InRange(Vector3.Distance(new Vector3(0, 0, 0.46f), straight), 0f, 1e-5f);
    }

    /// <summary>⭐ WL-6c — an AIMED soldier standing still is in the athletic fighting stance: hips lower, knees bent, the support foot
    /// forward and the firing-side foot back, both feet on the ground, the head lower; at ease he stands straight.</summary>
    [Fact]
    public void WL6c_AnAimedSoldierStandsInTheAthleticStance()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var easy = BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.AtEase);
        var aimed = BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.Aimed);
        float HipZ(KitPart[] p) => Point(p[0], size, -0.5f).Z;
        Assert.Equal(0.90f, HipZ(easy), 2);
        Assert.Equal(0.90f - BlockFigure.AthleticDrop, HipZ(aimed), 2);
        Vector3 ankleL = Point(aimed[1], size, 0.5f), ankleR = Point(aimed[3], size, 0.5f);
        Assert.True(ankleL.X - ankleR.X > 0.3f, $"staggered: left {ankleL}, right {ankleR}");
        Assert.InRange(ankleL.Z, 0f, 0.05f); Assert.InRange(ankleR.Z, 0f, 0.05f);   // on the ground
        var kneeL = Point(aimed[0], size, 0.5f);
        Assert.True(kneeL.X > (Point(aimed[0], size, -0.5f).X + ankleL.X) / 2f + 0.05f, "the knee is bent forward");
        Assert.InRange(Point(easy[1], size, 0.5f).X, -0.01f, 0.01f);              // at ease: straight, feet together under him
        float Head(KitPart[] p) => Vector3.Transform(Vector3.Zero, p[BlockFigure.TorsoIndex + 1].BodyTransform(size)).Z;
        Assert.Equal(Head(easy) - BlockFigure.AthleticDrop, Head(aimed), 2);
    }

    /// <summary>⭐ WL-6c — aimed and on the move he GLIDES: feet back under the lowered hips, knees bent; the leg parts keep their
    /// swing roles; a shin bends back about its knee as the gait swings it through.</summary>
    [Fact]
    public void WL6c_AimedAndMovingHeGlides_KneesBent_AndTheShinBendsAsTheLegSwingsThrough()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var glide = BlockFigure.Glide(BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.Aimed), 1f);
        for (int i = 1; i <= 3; i += 2)
        {
            var ankle = Point(glide[i], size, 0.5f);
            Assert.InRange(ankle.X, -0.01f, 0.07f);                                         // under the hips
            Assert.True(Vector3.Distance(Point(glide[i - 1], size, -0.5f), ankle) < 0.84f, "knees bent");
        }
        Assert.Equal(PartRole.LegLeft, glide[1].Role);
        Assert.Equal(PartRole.LegRight, glide[3].Role);
        Assert.Same(BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.Aimed),
                    BlockFigure.Glide(BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.Aimed), 0f));

        var walk = BlockFigure.Parts(StanceId.Standing, false);
        var shin = walk[1];
        var footStill = Point(shin, size, 0.5f);
        var footBent = Vector3.Transform(new Vector3(0.5f, 0, 0), shin.BodyTransform(size, default, ArticulationPose.Neutral, new MotionPose(0, 0, 0, KneeFlexL: 0.5f)));
        Assert.True(footBent.X < footStill.X - 0.15f && footBent.Z > footStill.Z + 0.04f, $"the foot lifts back: {footBent} vs {footStill}");
        var thigh = walk[0];
        Assert.Equal(Point(thigh, size, 0.5f),
                     Vector3.Transform(new Vector3(0.5f, 0, 0), thigh.BodyTransform(size, default, ArticulationPose.Neutral, new MotionPose(0, 0, 0, KneeFlexL: 0.5f))));

        var t = new MotionTracker();
        var man = new Entity(11, 1);
        MotionPose pose = default;
        for (int i = 0; i <= 30; i++) pose = t.Advance(man, new Vector3(i * 0.05f, 0, 0), Quaternion.Identity, VisualFamily.Person, size, i / 30.0, false);
        Assert.InRange(pose.Stride, 0.9f, 1f);                                              // 1.5 m/s: a full walk
    }

    /// <summary>⭐ WL-6d — the CRAWL: elbows take turns reaching forward, the OPPOSITE knee draws up and out; it stays low; the leg
    /// segments keep their lengths; the rifle is carried, not aimed (well below the shoulder line and never ahead of the hands' reach);
    /// a figure not moving is in his prone pose; the tracker crawls one cycle per 0.7 m.</summary>
    [Fact]
    public void WL6d_ACrawlAlternatesElbowAndOppositeKnee_LowAndCarryingTheRifle()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var prone = BlockFigure.Parts(StanceId.Prone, true, WeaponPostureKind.Aimed);
        Assert.Same(prone, BlockFigure.Crawl(prone, true, 1f, 0f));
        Assert.Equal(prone.Length, BlockFigure.CrawlPose(true, 0f).Length);
        Assert.Equal(BlockFigure.Parts(StanceId.Prone, false).Length, BlockFigure.CrawlPose(false, 0f).Length);

        int t = BlockFigure.TorsoIndex;
        Vector3 ElbowL(KitPart[] p) => Point(p[t + 2], size, 0.5f);
        Vector3 ElbowR(KitPart[] p) => Point(p[t + 4], size, 0.5f);
        Vector3 AnkleL(KitPart[] p) => Point(p[1], size, 0.5f);
        Vector3 AnkleR(KitPart[] p) => Point(p[3], size, 0.5f);
        var leftReach = BlockFigure.CrawlPose(true, MathF.PI / 2f);
        Assert.True(ElbowL(leftReach).X > ElbowR(leftReach).X + 0.25f, "the left elbow reaches forward");
        Assert.True(AnkleR(leftReach).X > AnkleL(leftReach).X + 0.3f && -AnkleR(leftReach).Y > AnkleL(leftReach).Y + 0.2f,
                    $"the right knee draws up and out: R {AnkleR(leftReach)} L {AnkleL(leftReach)}");
        var rightReach = BlockFigure.CrawlPose(true, 3f * MathF.PI / 2f);
        Assert.True(ElbowR(rightReach).X > ElbowL(rightReach).X + 0.25f, "then the right elbow");
        Assert.True(AnkleL(rightReach).X > AnkleR(rightReach).X + 0.3f, "and the left knee");

        for (float phase = 0f; phase < 6.3f; phase += 0.7f)
        {
            var p = BlockFigure.CrawlPose(true, phase);
            Assert.All(p, part => Assert.True(Vector3.Transform(Vector3.Zero, part.BodyTransform(size)).Z < 0.4f, "he stays low"));
            for (int leg = 0; leg <= 2; leg += 2)
            {
                Assert.Equal(0.44f, Vector3.Distance(Point(p[leg], size, -0.5f), Point(p[leg], size, 0.5f)), 2);   // thigh
                Assert.Equal(0.44f, Vector3.Distance(Point(p[leg + 1], size, -0.5f), Point(p[leg + 1], size, 0.5f)), 2);   // shin
            }
            Assert.InRange(Vector3.Distance(Point(p[t + 5], size, 0.5f), Point(p[^1], size, -0.5f)), 0.15f, 0.25f);   // the right hand holds the rifle a quarter along
        }

        var tracker = new MotionTracker();
        var man = new Entity(12, 1);
        MotionPose first = tracker.Advance(man, Vector3.Zero, Quaternion.Identity, VisualFamily.Person, size, 0.0, false), pose = first;
        for (int i = 1; i <= 35; i++) pose = tracker.Advance(man, new Vector3(i * 0.01f, 0, 0), Quaternion.Identity, VisualFamily.Person, size, i / 60.0, false);   // 0.6 m/s
        Assert.Equal(0.35f / MotionTracker.CrawlMetres * MathF.PI * 2f, pose.CrawlPhase, 3);   // half a cycle in 0.35 m
        Assert.Equal(1f, pose.Moving, 2);
        Assert.Equal(0f, tracker.Advance(man, new Vector3(0.35f, 0, 0), Quaternion.Identity, VisualFamily.Person, size, 36 / 60.0, false).Moving);
    }

    // ── ⭐ CE-1064 (docs/DESIGN_Map_3D_Mode.md §6j) — the crouched figure: a kneel when still, a crouched run on the move ─────────────

    /// <summary>⭐ CE-1064 — crouched and STILL, he KNEELS: the firing-side shin lies on the ground, the support shin stands upright with
    /// its foot planted forward, and his hips are over his feet (between the planted foot and the kneeling heel) — ⛔ not behind both
    /// feet, the "sitting on an invisible chair" squat it replaced. The head stays at the crouched stance's height.</summary>
    [Fact]
    public void CE1064_CrouchedAndStill_HeKneels_HipsOverHisFeet()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        foreach (bool soldier in new[] { true, false })
        {
            var kneel = BlockFigure.Parts(StanceId.Crouched, soldier);
            Vector3 rightShinA = Point(kneel[3], size, -0.5f), rightShinB = Point(kneel[3], size, 0.5f);
            Assert.True(rightShinA.Z < 0.12f && rightShinB.Z < 0.12f, $"the kneeling shin lies on the ground: {rightShinA} {rightShinB}");
            Vector3 leftKnee = Point(kneel[1], size, -0.5f), leftFoot = Point(kneel[1], size, 0.5f);
            Assert.True(leftKnee.Z > 0.35f && leftFoot.Z < 0.05f && MathF.Abs(leftKnee.X - leftFoot.X) < 0.08f,
                        $"the support shin stands upright on a planted foot: {leftKnee} {leftFoot}");
            float hipX = Point(kneel[0], size, -0.5f).X;
            float backFoot = MathF.Min(rightShinA.X, rightShinB.X);
            Assert.True(backFoot < hipX && hipX < leftFoot.X, $"the hips are between the feet: {backFoot} < {hipX} < {leftFoot.X}");
            float torsoX = Point(kneel[BlockFigure.TorsoIndex], size, 0f).X;
            Assert.True(backFoot < torsoX && torsoX < leftFoot.X, $"the torso is over the feet: {torsoX}");
            Assert.All(kneel.Take(BlockFigure.TorsoIndex), p => Assert.Equal(PartRole.Hull, p.Role));   // still: nothing swings
        }
    }

    /// <summary>⭐ CE-1064 — crouched and MOVING (R-265's crouched run), the legs SWING: the crouched run's leg parts take the swing roles,
    /// so the gait moves the feet; the hips drop to the run's height, both feet come under him, and his head stays below a standing
    /// man's. ⛔ Before, a crouched figure's legs had no swing role and slid along frozen.</summary>
    [Fact]
    public void CE1064_CrouchedAndMoving_TheLegsSwing_LowAndKneesBent()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        foreach (bool soldier in new[] { true, false })
        {
            var still = BlockFigure.Parts(StanceId.Crouched, soldier, WeaponPostureKind.Ready, WeaponPostureKind.Ready, 1f);
            var run = BlockFigure.CrouchedMoving(still, soldier, WeaponPostureKind.Ready, WeaponPostureKind.Ready, 1f, 1f);
            Assert.Equal(still.Length + 1, run.Length);   // ⭐ round 3 — the run's LOWER BACK is appended after the shared parts (the hunch)
            Assert.Equal(PartRole.LegLeft, run[0].Role); Assert.Equal(PartRole.LegLeft, run[1].Role);
            Assert.Equal(PartRole.LegRight, run[2].Role); Assert.Equal(PartRole.LegRight, run[3].Role);
            Assert.Equal(0.90f - BlockFigure.CrouchRunDrop, Point(run[0], size, -0.5f).Z, 2);   // the run's hips
            for (int i = 1; i <= 3; i += 2)
            {
                var ankle = Point(run[i], size, 0.5f);
                Assert.InRange(ankle.Z, 0f, 0.05f);
                Assert.True(Vector3.Distance(Point(run[i - 1], size, -0.5f), ankle) < 0.80f, "knees bent");
            }
            // the gait moves the left foot forward on a positive swing (thigh and shin from the hip)
            var foot = Vector3.Transform(new Vector3(0.5f, 0, 0), run[1].BodyTransform(size, default, ArticulationPose.Neutral, new MotionPose(0, 0, 0.4f)));
            Assert.True(foot.X > Point(run[1], size, 0.5f).X + 0.1f, $"the left foot swings forward: {foot}");
            // ⭐ the running soldier's posture — the hips are high now (0.80 m); the LOW profile is the lean: his drawn head, leaned by the crouched run's and the gait's lean, is well under a standing man's 1.6 m
            var (hl, hb, hc) = EntityBodyLayer3D.RunPose(MotionTracker.RunLean, 1f);
            var leaned = new MotionPose(0, 0, 0, Lean: hl, HipZ: BlockFigure.CrouchRunHipFraction, ArmCounter: hc, ChestBend: hb);
            var head = Vector3.Transform(Vector3.Zero, run[BlockFigure.TorsoIndex + 1].BodyTransform(size, default, ArticulationPose.Neutral, leaned));
            Assert.True(head.Z < 1.45f, $"a crouched run stays low: his head is at {head.Z}");
            Assert.Same(still, BlockFigure.CrouchedMoving(still, soldier, WeaponPostureKind.Ready, WeaponPostureKind.Ready, 1f, 0f));
        }
    }

    /// <summary>
    /// ⭐ The running soldier's posture, round 3 (docs/DESIGN_Map_3D_Mode.md §6j) — the CROUCHED run is HUNCHED: hips at 0.80 m, the knee bent no more than 60°, the LOWER BACK within 15° of vertical, the CHEST forward 45–55° in total
    /// (the lean about the hip plus the bend about the waist), the head level (forward axis within ±10° of horizontal) and carried ≥ 0.30 m forward of the hips and the held rifle within 5° of its standing pitch — at ease, ready and aimed. The UPRIGHT run at full speed leans its
    /// whole torso 25–35° (<see cref="MotionTracker.RunLean"/>) while the head and the rifle keep their angle.
    /// 🔴 Red-proof: <c>CrouchRunChestBend</c> to 0 ⇒ the chest-forward cell reds; the counter-pitch off ⇒ the head and rifle cells red.
    /// </summary>
    [Fact]
    public void RunPose_TheCrouchedRunIsHunched_TheUprightRunLeansFullTilt_HeadLevel_RifleAtItsPostureAngle()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        const float Rad = 180f / MathF.PI;
        float TiltOf(KitPart part, MotionPose m) => MathF.Acos(Math.Clamp(Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, part.BodyTransform(size, default, ArticulationPose.Neutral, m))).Z, -1f, 1f)) * Rad;
        float HeadPitch(KitPart head, MotionPose m) => MathF.Asin(Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX, head.BodyTransform(size, default, ArticulationPose.Neutral, m))).Z) * Rad;
        float RiflePitch(KitPart rifle, MotionPose m) => MathF.Asin(EntityBodyLayer3D.WeaponTip(rifle, size, default, ArticulationPose.Neutral, m, Matrix4x4.Identity).Forward.Z) * Rad;

        foreach (var posture in new[] { WeaponPostureKind.AtEase, WeaponPostureKind.Ready, WeaponPostureKind.Aimed })
        {
            var standing = BlockFigure.Parts(StanceId.Standing, true, posture, posture, 1f);
            float standingPitch = RiflePitch(standing.Last(p => p.Colour == ColourRole.Metal), MotionPose.Still);

            // ── the crouched run ───────────────────────────────────────────────────────────────────────────────
            var still = BlockFigure.Parts(StanceId.Crouched, true, posture, posture, 1f);
            var run = BlockFigure.CrouchedMoving(still, true, posture, posture, 1f, 1f);
            Assert.Equal(0.80f, Point(run[0], size, -0.5f).Z, 2);   // the hips
            for (int leg = 0; leg < 4; leg += 2)
            {
                Vector3 hip = Point(run[leg], size, -0.5f), knee = Point(run[leg], size, 0.5f), ankle = Point(run[leg + 1], size, 0.5f);
                float bend = MathF.Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(knee - hip), Vector3.Normalize(ankle - knee)), -1f, 1f)) * Rad;
                Assert.True(bend <= 60f, $"{posture}: the knee bends {bend:0}° (≤ 60°)");
            }
            var (lean, chestBend, counter) = EntityBodyLayer3D.RunPose(MotionTracker.RunLean, 1f);   // a full gait lean: the crouch REPLACES it
            var drawn = new MotionPose(0, 0, 0, Lean: lean, HipZ: BlockFigure.CrouchRunHipFraction, ArmCounter: counter, ChestBend: chestBend);
            float lower = TiltOf(run[^1], drawn), chest = TiltOf(run[BlockFigure.TorsoIndex], drawn);
            Assert.True(lower <= 15f, $"{posture}: the lower back is {lower:0}° off vertical (≤ 15°)");
            Assert.InRange(chest, 45f, 55f);
            float headPitch = HeadPitch(run[BlockFigure.TorsoIndex + 1], drawn);
            Assert.True(MathF.Abs(headPitch) <= 10f, $"{posture}: the crouched runner's head looks {headPitch:0}° off horizontal");
            // the bent chest CARRIES the head forward: its centre is ≥ 0.30 m ahead of the hip line (0.31 pivoting about its neck; 0.28 about the shoulders — 0.20 would not tell them apart) (a head swung back over the pelvis fails)
            float headX = Vector3.Transform(Vector3.Zero, run[BlockFigure.TorsoIndex + 1].BodyTransform(size, default, ArticulationPose.Neutral, drawn)).X;
            Assert.True(headX >= 0.30f, $"{posture}: the crouched runner's head is only {headX:0.00} m ahead of the hips");
            float runPitch = RiflePitch(run.Last(p => p.Colour == ColourRole.Metal), drawn);
            Assert.True(MathF.Abs(runPitch - standingPitch) <= 5f, $"{posture}: the rifle points {runPitch:0}° crouched-running, {standingPitch:0}° standing");

            // ── the upright run at full speed ──────────────────────────────────────────────────────────────────
            var full = new MotionPose(0, 0, 0, Lean: MotionTracker.RunLean, HipZ: 0.5f, ArmCounter: MotionTracker.RunLean);
            float torso = TiltOf(standing[BlockFigure.TorsoIndex], full);
            Assert.InRange(torso, 25f, 35f);
            float upHead = HeadPitch(standing[BlockFigure.TorsoIndex + 1], full);
            Assert.True(MathF.Abs(upHead) <= 10f, $"{posture}: the upright runner's head looks {upHead:0}° off horizontal");
            float upRifle = RiflePitch(standing.Last(p => p.Colour == ColourRole.Metal), full);
            Assert.True(MathF.Abs(upRifle - standingPitch) <= 5f, $"{posture}: the rifle points {upRifle:0}° running upright, {standingPitch:0}° standing");
        }
    }

    /// <summary>
    /// ⭐ The upright FULL-SPEED run's LEGS (docs/DESIGN_Map_3D_Mode.md §6j), sampled over one gait cycle: the swinging knee folds up to 1.5–1.9 rad, the stance knee never locks (≥ 0.25 rad), the lowest foot meets the ground (within 5 cm of
    /// where it stands at rest), the thigh swings less and more forward than back; a WALK's knees are exactly as they were. 🔴 Red-proof: the stance knee at 0 (<c>RunKneeSoft</c> 0.35 → 0) ⇒ the stance cell reds.
    /// </summary>
    [Fact]
    public void RunPose_TheUprightFullRunHasBentKnees_FeetOnTheGround_AWalkIsUnchanged()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var legs = BlockFigure.Parts(StanceId.Standing, true, WeaponPostureKind.Ready, WeaponPostureKind.Ready, 1f);
        float maxSwing = 0f, minStance = float.MaxValue, minFoot = float.MaxValue, maxLowest = 0f, maxFwd = 0f, maxBack = 0f;
        for (int i = 0; i < 360; i++)
        {
            float phase = i * MathF.PI * 2f / 360f;
            var m = EntityBodyLayer3D.Stepping(new MotionPose(0, 0, MotionTracker.RunSwing * MathF.Sin(phase), Stride: 1f, GaitPhase: phase, Run: 1f), StanceId.Standing);
            float c = MathF.Cos(phase);   // > 0: the left leg swings forward, < 0: it is on the ground
            maxSwing = MathF.Max(maxSwing, MathF.Max(m.KneeFlexL, m.KneeFlexR));
            minStance = MathF.Min(minStance, c < 0f ? m.KneeFlexL : m.KneeFlexR);
            float lowest = float.MaxValue;
            for (int leg = 0; leg < 4; leg += 2)
            {
                float ankle = Vector3.Transform(new Vector3(0.5f, 0, 0), legs[leg + 1].BodyTransform(size, default, ArticulationPose.Neutral, m)).Z - 0.02f;
                lowest = MathF.Min(lowest, ankle);
            }
            minFoot = MathF.Min(minFoot, lowest); maxLowest = MathF.Max(maxLowest, lowest);
            float thigh = MathF.Asin(Vector3.Normalize(Vector3.Transform(new Vector3(0.5f, 0, 0), legs[0].BodyTransform(size, default, ArticulationPose.Neutral, m)) - Vector3.Transform(new Vector3(-0.5f, 0, 0), legs[0].BodyTransform(size, default, ArticulationPose.Neutral, m))).X);
            maxFwd = MathF.Max(maxFwd, thigh); maxBack = MathF.Max(maxBack, -thigh);
        }
        Assert.InRange(maxSwing, 1.5f, 1.9f);
        Assert.True(minStance >= 0.25f, $"the stance knee flexes at least 0.25 rad, never locked: {minStance:0.00}");
        Assert.InRange(minFoot, -0.05f, 0.05f);   // the lowest foot meets the ground …
        Assert.True(maxLowest <= 0.25f, $"… and at no moment are both feet far off it: {maxLowest:0.00} m");
        Assert.True(maxFwd > maxBack + 0.1f, $"the thigh swings more forward ({maxFwd:0.00}) than back ({maxBack:0.00})");

        // a WALK is exactly as it was: the swing leg's knee lifts by Stride · KneeLift, the other leg is straight
        for (int i = 0; i < 36; i++)
        {
            float phase = i * MathF.PI * 2f / 36f;
            var w = EntityBodyLayer3D.Stepping(new MotionPose(0, 0, MotionTracker.WalkSwing * MathF.Sin(phase), Stride: 1f, GaitPhase: phase), StanceId.Standing);
            Assert.Equal(EntityBodyLayer3D.KneeLift * MathF.Max(0f, MathF.Cos(phase)), w.KneeFlexL, 5);
            Assert.Equal(EntityBodyLayer3D.KneeLift * MathF.Max(0f, -MathF.Cos(phase)), w.KneeFlexR, 5);
        }
    }

    /// <summary>⭐ CE-1064 — a frame in which NO sim time passed and he did not move (a paused sim, a frame drawn between two sim ticks)
    /// keeps his last gait — a pause freezes him mid-stride (R-143) — while one in which time passed and he did not move stops him.</summary>
    [Fact]
    public void CE1064_AFrameWithNoSimTime_KeepsTheGait_AStopEndsIt()
    {
        var t = new MotionTracker();
        var man = new Entity(12, 1);
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        MotionPose walking = default;
        for (int i = 0; i <= 20; i++) walking = t.Advance(man, new Vector3(i * 0.1f, 0, 0), Quaternion.Identity, VisualFamily.Person, size, i / 30.0, false);
        Assert.True(walking.Stride > 0.9f && walking.Swing != 0f, $"walking at 3 m/s: {walking}");
        var paused = t.Advance(man, new Vector3(2.0f, 0, 0), Quaternion.Identity, VisualFamily.Person, size, 20 / 30.0, false);
        Assert.Equal(walking.Swing, paused.Swing);
        Assert.Equal(walking.Stride, paused.Stride);
        Assert.Equal(walking.GaitPhase, paused.GaitPhase);
        var stopped = t.Advance(man, new Vector3(2.0f, 0, 0), Quaternion.Identity, VisualFamily.Person, size, 21 / 30.0, false);
        Assert.Equal(0f, stopped.Stride);
        Assert.Equal(0f, stopped.Swing);
    }

    // ── ⭐ CE-1070 (docs/DESIGN_Visual_Effects.md §6c) — the muzzle flash at the weapon ─────────────────────────────────────────────

    /// <summary>⭐ CE-1070 — a rifleman has no TKB muzzle, so his flash starts where the rifle he is DRAWN holding ends: at the
    /// chest-low muzzle when ready, at eye height pointing at the target when aimed — never above his head (the old box-front fallback
    /// put it at 1.35 m, 0.55 m in front of a crouched man's face).</summary>
    [Fact]
    public void CE1070_ARiflemansMuzzle_IsTheEndOfTheRifleHeIsDrawnHolding()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var body = Matrix4x4.CreateTranslation(100f, 50f, 2f);   // standing at (100, 50) on ground 2 m up, facing +x
        (Vector3 Tip, Vector3 Forward) TipOf(StanceId stance, WeaponPostureKind posture)
        {
            var rifle = BlockFigure.Parts(stance, true, posture).Last(p => p.Colour == ColourRole.Metal);
            return EntityBodyLayer3D.WeaponTip(rifle, size, default, ArticulationPose.Neutral, MotionPose.Still, body);
        }
        var ready = TipOf(StanceId.Standing, WeaponPostureKind.Ready);
        Assert.InRange(ready.Tip.Z - 2f, 0.7f, 1.2f);                       // chest-low, muzzle down and forward
        Assert.True(ready.Tip.X - 100f > 0.6f, $"in front of him: {ready.Tip}");
        Assert.True(ready.Forward.X > 0.7f && ready.Forward.Z < 0f, $"pointing forward and down: {ready.Forward}");
        var aimed = TipOf(StanceId.Standing, WeaponPostureKind.Aimed);
        Assert.InRange(aimed.Tip.Z - 2f, 1.2f, 1.45f);                      // shouldered, under the eye
        Assert.True(aimed.Forward.X > 0.95f, $"level, at the target: {aimed.Forward}");
        var crouched = TipOf(StanceId.Crouched, WeaponPostureKind.Aimed);
        Assert.True(crouched.Tip.Z - 2f < 1.1f, $"below a crouched man's eye: {crouched.Tip}");   // the old fallback said 1.35 m
    }

    /// <summary>⭐ CE-1070 — a tank's barrel direction comes from the same pose as its muzzle (turned with the hull), and the flash's
    /// fireball is centred FORWARD of the muzzle along it by most of its radius — out of the barrel, not swallowing it.</summary>
    [Fact]
    public void CE1070_ATankFlash_BloomsForwardOfItsMuzzle_AlongTheBarrel()
    {
        var w = new EntityRepository();
        w.RegisterComponent<SimTransform>();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        w.SetSingletonManaged<ITkbDatabase>(BuiltIn());
        var tank = w.CreateEntity();
        var yaw = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);   // facing north (+y)
        w.AddComponent(tank, new SimTransform { Position = new Vector3(10f, 20f, 0f), Rotation = yaw });
        w.AddComponent(tank, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Tank_M1Abrams) });
        Assert.True(Fdp.Toolkit.Combat.Muzzle.TryOf(w, tank, 0, out var muzzle, out var forward));
        Assert.InRange(Vector3.Distance(forward, Vector3.UnitY), 0f, 1e-4f);   // the barrel points where the hull does (turret neutral)
        Assert.True(muzzle.Y > 20f + 4f, $"the muzzle is at the barrel's end: {muzzle}");

        var r = new Hrot.UI.Common.Effects.EffectLayer.Resolved(
            EffectTkbCatalog.VisualOf(BuiltIn(), TkbEntityTypes.Effect_MuzzleFlashLarge)!, muzzle, Vector3.Zero, 0f, 1f, default, Forward: forward);
        float radius = 2f;
        var centre = Hrot.UI.Common.Effects.EffectLayer.FlashCentre(r, radius);
        Assert.InRange(Vector3.Distance(centre, muzzle + forward * radius * Hrot.UI.Common.Effects.EffectLayer.FlashForwardOfMuzzle), 0f, 1e-4f);
        Assert.Equal(muzzle.Z, centre.Z, 4);                                 // not above the gun
        Assert.Equal(muzzle, Hrot.UI.Common.Effects.EffectLayer.FlashCentre(r with { Forward = Vector3.Zero }, radius));   // no direction: at the muzzle
    }

    // ── ⭐ CE-1068 (docs/DESIGN_Map_3D_Mode.md §6k) — a door is its LEAF, hinged in its doorway ───────────────────────────────────

    internal static TerrainWorld BtRange()
    {
        var file = Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range", "bt-range.world.geojson");
        return TerrainWorldParser.Parse(File.ReadAllText(file), "bt-range", TerrainAssets.ForFolder(Path.GetDirectoryName(file)!));
    }

    /// <summary>⭐ CE-1068 — the leaf fills its doorway shut (hinge → closed tip, sill → head, the leaf's thickness), turns about the
    /// hinge to stand where the door layer's open line ends, and a destroyed door asks for no angle (it is not drawn).</summary>
    [Fact]
    public void CE1068_ADoorLeaf_TurnsOnItsHinge_AndADestroyedDoorIsNotDrawn()
    {
        var terrain = BtRange();
        Assert.True(terrain.DoorLeaves.Count > 0, "bt-range has doors");
        var leaf = terrain.DoorLeaves[0];
        var (hinge, closedTip) = Hrot.ScenarioEditor.Gizmos.DoorLeafGizmo.Leaf(leaf.Footprint);
        float width = Vector2.Distance(hinge, closedTip);

        var (c0, r0, h0) = DoorLeaf3D.Box(leaf, 0f, TerrainDoorKind.Single);
        Assert.Equal(width / 2f, h0.X, 3);
        Assert.Equal((leaf.TopZ - leaf.BaseZ) / 2f, h0.Z, 3);
        Assert.InRange(h0.Y, 0.01f, 0.05f);                                            // a 5 cm leaf
        Assert.InRange(Vector2.Distance(new Vector2(c0.X, c0.Y), (hinge + closedTip) / 2f), 0f, 1e-3f);   // shut: in the doorway

        var (c1, r1, _) = DoorLeaf3D.Box(leaf, DoorLeaf3D.OpenAngle, TerrainDoorKind.Single);
        var farEdge = new Vector2(c1.X, c1.Y) + (new Vector2(c1.X, c1.Y) - hinge);      // the edge opposite the hinge
        var openTip = Hrot.ScenarioEditor.Gizmos.DoorLeafGizmo.OpenTip(hinge, closedTip);
        Assert.InRange(Vector2.Distance(farEdge, openTip), 0f, 1e-3f);                 // the same side the 2-D layer opens it to
        Assert.InRange(Vector2.Distance(hinge, new Vector2(c1.X, c1.Y)), width / 2f - 1e-3f, width / 2f + 1e-3f);   // still on its hinge

        Assert.Equal(0f, DoorLeaf3D.TargetAngle(TerrainDoorState.Closed));
        Assert.Equal(0f, DoorLeaf3D.TargetAngle(TerrainDoorState.Locked));
        Assert.Equal(DoorLeaf3D.OpenAngle, DoorLeaf3D.TargetAngle(TerrainDoorState.Open));
        Assert.Null(DoorLeaf3D.TargetAngle(TerrainDoorState.Destroyed));
    }

    /// <summary>⭐ CE-13291 (docs/DESIGN_Building_Interiors.md §3m) — a Double door is two half leaves hinged at its jambs, swinging to the same side; a Garage door fills its
    /// doorway shut and rolls UP into the head open. The 2-D lines follow the same rule. 🔴 Red-proof: draw part 1 from the first jamb ⇒ red.</summary>
    [Fact]
    public void CE13291_ADoubleDoorIsTwoHalfLeaves_AndAGarageDoorRollsUp()
    {
        var leaf = BtRange().DoorLeaves[0];
        var (hinge, closedTip) = Hrot.ScenarioEditor.Gizmos.DoorLeafGizmo.Leaf(leaf.Footprint);
        float width = Vector2.Distance(hinge, closedTip);
        var open = Hrot.ScenarioEditor.Gizmos.DoorLeafGizmo.OpenTip(hinge, closedTip);
        var side = Vector2.Normalize(open - hinge);
        Assert.Equal(2, DoorLeaf3D.PartCount(TerrainDoorKind.Double));
        Assert.Equal(1, DoorLeaf3D.PartCount(TerrainDoorKind.Garage));

        for (int part = 0; part < 2; part++)
        {
            var jamb = part == 0 ? hinge : closedTip;
            var (shut, _, half) = DoorLeaf3D.Box(leaf, 0f, TerrainDoorKind.Double, part);
            Assert.Equal(width / 4f, half.X, 3);                                                                             // half a leaf
            Assert.InRange(Vector2.Distance(new Vector2(shut.X, shut.Y), Vector2.Lerp(jamb, part == 0 ? closedTip : hinge, 0.25f)), 0f, 1e-3f);
            var (swung, _, _) = DoorLeaf3D.Box(leaf, DoorLeaf3D.OpenAngle, TerrainDoorKind.Double, part);
            Assert.InRange(Vector2.Distance(new Vector2(swung.X, swung.Y), jamb + side * (width / 4f)), 0f, 1e-3f);           // on its own jamb, the same side
            var (from, to) = Hrot.ScenarioEditor.Gizmos.DoorLeafGizmo.OpenLine(hinge, closedTip, TerrainDoorKind.Double, part);
            Assert.InRange(Vector2.Distance(from, jamb), 0f, 1e-3f);
            Assert.InRange(Vector2.Distance(to, jamb + side * (width / 2f)), 0f, 1e-3f);
        }
        var (both, _, enclosing) = DoorLeaf3D.Enclosing(leaf, 0f, TerrainDoorKind.Double);
        Assert.Equal(width / 2f, enclosing.X, 3);                                                                            // shut, the two fill the doorway
        Assert.InRange(Vector2.Distance(new Vector2(both.X, both.Y), (hinge + closedTip) / 2f), 0f, 1e-3f);

        var (gc, _, gh) = DoorLeaf3D.Box(leaf, 0f, TerrainDoorKind.Garage);
        Assert.Equal(leaf.BaseZ, gc.Z - gh.Z, 3);
        Assert.Equal(leaf.TopZ, gc.Z + gh.Z, 3);
        Assert.Equal(width / 2f, gh.X, 3);
        var (oc, _, oh) = DoorLeaf3D.Box(leaf, DoorLeaf3D.OpenAngle, TerrainDoorKind.Garage);
        Assert.Equal(leaf.TopZ, oc.Z + oh.Z, 3);
        Assert.True(oc.Z - oh.Z >= leaf.TopZ - DoorLeaf3D.RolledHeight - 1e-3f, $"rolled up under the head: {oc.Z - oh.Z} of {leaf.TopZ}");
        Assert.InRange(Vector2.Distance(new Vector2(oc.X, oc.Y), (hinge + closedTip) / 2f), 0f, 1e-3f);                       // it never leaves the wall
    }

    /// <summary>⭐ CE-1069 — a LOCKED door is told apart in 3-D by colour: its wood tinted half-way to the 2-D door layer's locked
    /// purple (one colour language on both maps); shut and open are plain wood (the swing shows which).</summary>
    [Fact]
    public void CE1069_ALockedDoor_IsTintedWithTheTwoDLockedColour()
    {
        Assert.Equal(DoorLeaf3D.Wood, DoorLeaf3D.ColourOf(TerrainDoorState.Closed));
        Assert.Equal(DoorLeaf3D.Wood, DoorLeaf3D.ColourOf(TerrainDoorState.Open));
        var locked = DoorLeaf3D.ColourOf(TerrainDoorState.Locked);
        var purple = Hrot.ScenarioEditor.Gizmos.DoorLeafGizmo.ColorOf(TerrainDoorState.Locked);
        Assert.NotEqual(DoorLeaf3D.Wood, locked);
        Assert.Equal((DoorLeaf3D.Wood.B + purple.B) / 2, locked.B);
        Assert.True(locked.B > DoorLeaf3D.Wood.B + 30, $"visibly purple: {locked.R},{locked.G},{locked.B}");
    }

    /// <summary>⭐ CE-1068 — the leaf SWINGS on sim time (a quarter turn in <see cref="DoorLeaf3D.SwingSeconds"/>), a pause holds
    /// it, and a door first seen just stands in its state.</summary>
    [Fact]
    public void CE1068_ADoorSwings_OnSimTime_AndIsFirstSeenInItsState()
    {
        var swing = new DoorSwing();
        var door = new Entity(5, 1);
        Assert.Equal(DoorLeaf3D.OpenAngle, swing.Angle(door, DoorLeaf3D.OpenAngle, 10.0));   // first seen: already open
        float half = swing.Angle(door, 0f, 10.0 + DoorLeaf3D.SwingSeconds / 2.0);         // closing: half way after half the time
        Assert.Equal(DoorLeaf3D.OpenAngle / 2f, half, 3);
        Assert.Equal(half, swing.Angle(door, 0f, 10.0 + DoorLeaf3D.SwingSeconds / 2.0));  // paused: no time, no swing
        Assert.Equal(0f, swing.Angle(door, 0f, 12.0));                                     // shut
    }

    /// <summary>⭐ CE-6641 — the author OPENS a door in a paused Edit session: the clock stands, so the leaf stands open at once (it never swung — no time
    /// passes); a pause in the middle of a swing still holds it. 🔴 Red-proof (compiles): drop the stood-clock test in <c>DoorSwing.Angle</c> ⇒ the leaf stays shut ⇒ red.</summary>
    [Fact]
    public void CE6641_AStateSetWhileTheClockStands_IsDrawnAtOnce()
    {
        var swing = new DoorSwing();
        var door = new Entity(6, 1);
        Assert.Equal(0f, swing.Angle(door, 0f, 3.0));                                      // shut, paused at t = 3
        Assert.Equal(DoorLeaf3D.OpenAngle, swing.Angle(door, DoorLeaf3D.OpenAngle, 3.0));  // set Open with the clock standing: open now
        Assert.Equal(DoorLeaf3D.OpenAngle, swing.Angle(door, DoorLeaf3D.OpenAngle, 3.0));
        Assert.Equal(DoorLeaf3D.OpenAngle, swing.Angle(door, 0f, 3.0 + 0.0001) , 1);       // a change that arrives WITH time swings (barely moved yet)
    }

    /// <summary>⭐ CE-1068 — a DOOR entity has no shape kit (it used to be an unknown box) and is picked and selected by its LEAF:
    /// open it and its box turns with it, destroy it and there is nothing to pick.</summary>
    [Fact]
    public void CE1068_ADoorEntity_HasNoKit_AndIsPickedByItsLeaf()
    {
        var terrain = BtRange();
        var world = WorldWith(terrain);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        world.RegisterComponent<DoorState>();
        world.RegisterManagedComponent<TerrainObjectKey>();
        var def = terrain.Doors[0];
        var e = world.CreateEntity();
        world.AddComponent(e, new SimTransform { Position = new Vector3(def.Center, def.SillZ), Rotation = Quaternion.Identity });
        world.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Hrot.Map.Common.TkbEntityTypes.Door) });
        world.AddComponent(e, new DoorState { State = TerrainDoorState.Closed });
        world.AddComponent(e, new TerrainObjectKey { Key = def.Key });

        var bodies = new EntityBodyLayer3D(() => world, () => BuiltIn());
        Assert.Equal(VisualFamily.Unit, bodies.LookOf(Hrot.Map.Common.TkbEntityTypes.Door, BuiltIn()).Family);   // no kit, never Unknown

        Assert.True(bodies.TryGetBox(world, e, BuiltIn(), out var centre, out var rotation, out var half));
        var (c0, r0, _) = DoorLeaf3D.Box(terrain.DoorLeaves[0], 0f, TerrainDoorKind.Single);
        Assert.InRange(Vector3.Distance(centre, c0), 0f, 1e-3f);
        Assert.Equal(r0, rotation);
        Assert.True(half.Z > 0.9f, $"the pick box is the door's height: {half}");

        world.SetComponent(e, new DoorState { State = TerrainDoorState.Destroyed });
        Assert.False(bodies.TryGetBox(world, e, BuiltIn(), out _, out _, out _));   // gone: nothing to pick
    }

    /// <summary>⭐ W4 (docs/DESIGN_Visual_Effects.md §7 VE-S) — the dead figure lies on the ground (lower than prone), arms flung out
    /// wider than any stance; a soldier's rifle lies beside him; halfway through the fall he is between his stance and the ground.</summary>
    [Fact]
    public void W4_TheDeadFigureLiesOnTheGround_ArmsOut_AndTheFallBlendsIntoIt()
    {
        var size = ShapeKits.DefaultSize(VisualFamily.Person);
        var dead = BlockFigure.Dead(soldier: true);
        Assert.Equal(BlockFigure.Parts(StanceId.Standing, true).Length, dead.Length);   // same parts, so a fall can blend
        Assert.Equal(BlockFigure.Dead(false).Length + 1, dead.Length);                   // the dropped rifle
        Assert.InRange(Top(dead, size), 0.1f, 0.35f);
        float Reach(KitPart[] parts) => parts.Max(p => MathF.Abs(Vector3.Transform(Vector3.Zero, p.BodyTransform(size)).Y));
        Assert.True(Reach(BlockFigure.Dead(false)) > Reach(BlockFigure.Parts(StanceId.Prone, false)) + 0.1f, "arms flung out");

        var stand = BlockFigure.Parts(StanceId.Standing, true);
        var half = BlockFigure.Fall(stand, 0.5f, true);
        Assert.InRange(Top(half, size), Top(dead, size) + 0.1f, Top(stand, size) - 0.1f);
        Assert.Same(stand, BlockFigure.Fall(stand, 0f, true));
        Assert.Same(dead, BlockFigure.Fall(stand, 1f, true));
    }

    /// <summary>⭐ W4 (VE-S) — a death SEEN happening falls over 0.6 s of sim time from the stance he died in (a pause freezes it); a
    /// body first seen already dead, or a death found across a jump, is simply lying there.</summary>
    [Fact]
    public void W4_AFallIsSimTime_FromHisLastStance_ABodyFoundDeadJustLies()
    {
        var falls = new DeathFall();
        var shot = new Entity(1, 1);
        falls.Alive(shot, StanceId.Crouched, 10.0);
        Assert.Equal((0f, StanceId.Crouched), falls.Dead(shot, 10.0));
        Assert.Equal(0.5f, falls.Dead(shot, 10.3).T, 3);
        Assert.Equal(0.5f, falls.Dead(shot, 10.3).T, 3);                   // paused: the same sim time, the same pose
        Assert.Equal(1f, falls.Dead(shot, 11.0).T);

        Assert.Equal((1f, StanceId.Standing), falls.Dead(new Entity(2, 1), 10.0));   // first seen dead: lying

        var jumped = new Entity(3, 1);
        falls.Alive(jumped, StanceId.Standing, 10.0);
        Assert.Equal(1f, falls.Dead(jumped, 40.0).T);                       // found dead 30 s later (a replay jump): no fall

        falls.EndFrame(new HashSet<Entity> { shot });
        Assert.Equal(1f, falls.Dead(jumped, 40.1).T);                       // forgotten, then first seen dead again
    }

    [Fact]
    public void S4_ARotorTurnsOnSimulationTimeWhileFlying_AndStandsWhenParked()
    {
        var t = new MotionTracker();
        var heli = new Entity(3, 1);
        var size = ShapeKits.DefaultSize(VisualFamily.Helicopter);
        var a = t.Advance(heli, new Vector3(0, 0, 30), Quaternion.Identity, VisualFamily.Helicopter, size, 10.00, rotorTurning: true);
        var b = t.Advance(heli, new Vector3(0, 0, 30), Quaternion.Identity, VisualFamily.Helicopter, size, 10.05, rotorTurning: true);
        Assert.NotEqual(a.Rotor, b.Rotor);
        var c = t.Advance(heli, new Vector3(0, 0, 30), Quaternion.Identity, VisualFamily.Helicopter, size, 10.05, rotorTurning: true);
        Assert.Equal(b.Rotor, c.Rotor);                                              // a paused sim clock freezes it
        // ⭐ CE-1093 (N-9) — parked, it runs on, then spools down and STANDS (no longer the instant the height test failed)
        float last = 0f;
        for (double s = 11.0; s <= 11.0 + MotionTracker.RotorRunOnSeconds + MotionTracker.RotorSpoolSeconds + 1.0; s += 0.1)
            last = t.Advance(heli, Vector3.Zero, Quaternion.Identity, VisualFamily.Helicopter, size, s, rotorTurning: false).Rotor;
        Assert.Equal(last, t.Advance(heli, Vector3.Zero, Quaternion.Identity, VisualFamily.Helicopter, size, 40.0, rotorTurning: false).Rotor);
        // the blades turn about their mast, the spokes about their wheel: the part's centre stays put
        var blade = ShapeKits.Helicopter.Parts.First(k => k.Role == PartRole.Rotor);
        var centre = Vector3.Transform(Vector3.Zero, blade.BodyTransform(size, default, ArticulationPose.Neutral, new MotionPose(1.2f, 0, 0)));
        Assert.InRange(Vector3.Distance(centre, Vector3.Transform(Vector3.Zero, blade.BodyTransform(size))), 0f, 1e-3f);
    }

    // ── S5c — the entity colour (§3.7, M15): built like affiliation ──

    [Fact]
    public void S5c_TheTkbColour_IsStampedOnlyIfAbsent_APerSpawnColourWins_AndNoColourIsStillStamped()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<VisualData>();
        w.RegisterComponent<EntityInfo>();
        w.RegisterComponent<EntityAppearance>();
        var tpl = new TkbTemplate("Painted", 90101);
        tpl.AddDescriptor(new VisualDefinitionDto { SymbolCode = "SFGPUCA---", ColorHex = "#2E4057" });
        var blank = new TkbTemplate("Blank", 90102);
        blank.AddDescriptor(new VisualDefinitionDto { SymbolCode = "SFGPUCA---", ColorHex = "" });
        var translator = new Hrot.Map.Definitions.Tkb.PresentationTkbTranslator();

        var fromTkb = w.CreateEntity();
        translator.Inject(w, fromTkb, tpl);
        var authored = w.CreateEntity();
        w.AddComponent(authored, EntityAppearance.Of(200, 30, 30));   // the scenario's own value, applied before / kept after
        translator.Inject(w, authored, tpl);
        var none = w.CreateEntity();
        translator.Inject(w, none, blank);

        Assert.Equal("#2E4057", w.GetComponentRO<EntityAppearance>(fromTkb).ToHex());
        Assert.Equal("#C81E1E", w.GetComponentRO<EntityAppearance>(authored).ToHex());
        Assert.True(w.HasComponent<EntityAppearance>(none), "always stamped — a [PerInstanceValue] component must never leave a ghost waiting");
        Assert.False(w.GetComponentRO<EntityAppearance>(none).HasColour);
        Assert.Contains(typeof(EntityAppearance), translator.GetProducedComponents());
    }

    [Fact]
    public void S5c_TheBodyColour_IsTheEntitysOwn_ThenTheTkbs_ThenTheFamilys()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<VisualData>();
        w.RegisterComponent<EntityAppearance>();
        var family = new Raylib_cs.Color((byte)1, (byte)2, (byte)3, (byte)255);
        var bare = w.CreateEntity();
        var tkbOnly = w.CreateEntity();
        w.AddComponent(tkbOnly, new VisualData { ColorHex = new FixedString32("#102030") });
        var own = w.CreateEntity();
        w.AddComponent(own, new VisualData { ColorHex = new FixedString32("#102030") });
        w.AddComponent(own, EntityAppearance.Of(250, 200, 10));
        var noColour = w.CreateEntity();
        w.AddComponent(noColour, new VisualData { ColorHex = new FixedString32("#102030") });
        w.AddComponent(noColour, default(EntityAppearance));

        Assert.Equal(family, EntityBodyLayer3D.ColourOf(w, bare, family));
        Assert.Equal(new Raylib_cs.Color((byte)0x10, (byte)0x20, (byte)0x30, (byte)255), EntityBodyLayer3D.ColourOf(w, tkbOnly, family));
        Assert.Equal(new Raylib_cs.Color((byte)250, (byte)200, (byte)10, (byte)255), EntityBodyLayer3D.ColourOf(w, own, family));
        Assert.Equal(new Raylib_cs.Color((byte)0x10, (byte)0x20, (byte)0x30, (byte)255), EntityBodyLayer3D.ColourOf(w, noColour, family));
    }

    [Fact]
    public void S5c_TheColour_IsSavedInTheScenario_AndComesBack()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<EntityAppearance>();
        var e = w.CreateEntity();
        w.AddComponent(e, EntityAppearance.FromHex("#C81E1E"));
        var serializer = new Fdp.Toolkit.Scenario.ScenarioSerializerBuilder("Hrot.Editor").Build();

        string json = serializer.Serialize(w, new Fdp.Toolkit.Scenario.ScenarioHeader("Hrot.Editor")).ToJsonString();
        Assert.Contains("\"EntityAppearance\"", json);

        using var back = new EntityRepository();
        back.RegisterComponent<EntityAppearance>();
        serializer.Deserialize(back, json);
        Entity loaded = default;
        int count = 0;
        foreach (var x in back.Query().With<EntityAppearance>().Build()) { loaded = x; count++; }
        Assert.Equal(1, count);   // the coloured entity comes back
        Assert.Equal("#C81E1E", back.GetComponentRO<EntityAppearance>(loaded).ToHex());
        Assert.Equal(0x2E4057AAu, EntityAppearance.FromHex("#2E4057AA").ColorRgba);   // #RRGGBBAA keeps its alpha
    }

    // ── S5 — the scenario's camera entity (§3.12, R-260) ──

    private static (Fdp.Toolkit.Vis2D.MapCanvas Canvas, MapViewSwitch Switch, MapCamera Two) Map(Vector2 centre, float zoom, Func<float, float, float>? ground = null)
    {
        var canvas = new Fdp.Toolkit.Vis2D.MapCanvas(input: null);
        var two = Camera2D(centre, zoom);
        canvas.Camera = two;
        var sw = new MapViewSwitch(canvas, two, new MapCamera3D { ViewportOverride = Viewport, GroundHeight = ground });
        return (canvas, sw, two);
    }

    private static EntityRepository CameraWorld()
    {
        var w = new EntityRepository();
        w.RegisterComponent<SimTransform>();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        return w;
    }

    private static Entity SaveCamera(EntityRepository w, CameraPose pose)
    {
        var e = w.CreateEntity();
        w.AddComponent(e, Hrot.UI.Common.Map3D.MapCameraPose.ToTransform(pose));
        w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.MapCamera) });
        return e;
    }

    private static void AssertPose(CameraPose expected, CameraPose actual)
    {
        Assert.InRange(Vector3.Distance(expected.LookAt, actual.LookAt), 0f, 0.05f);
        Assert.InRange(MathF.Abs(expected.Distance - actual.Distance), 0f, 0.05f);
        Assert.InRange(MathF.Abs(MathF.IEEERemainder(expected.Yaw - actual.Yaw, 2f * MathF.PI)), 0f, 1e-3f);
        Assert.InRange(MathF.Abs(expected.Pitch - actual.Pitch), 0f, 1e-3f);
    }

    [Fact]
    public void S5_ThePose_RoundTripsThroughAnOrdinarySimTransform_OnASlope_AndOverhead()
    {
        // R-248: never flat — the look-at sits on a slope rising half a metre per metre east
        Func<float, float, float> slope = (x, y) => 0.5f * x;
        var tilted = new CameraPose(new Vector3(100f, 40f, 50f), 220f, 0.7f, -0.6f);
        var tf = Hrot.UI.Common.Map3D.MapCameraPose.ToTransform(tilted);
        AssertPose(tilted, Hrot.UI.Common.Map3D.MapCameraPose.FromTransform(tf, slope));
        Assert.True(tf.Position.Z > 50f, "the position is the EYE, above the look-at");

        var overhead = new CameraPose(new Vector3(-30f, 12f, -15f), 900f, MapCamera3D.NorthUpYaw, MapCamera3D.OverheadPitch);
        var back = Hrot.UI.Common.Map3D.MapCameraPose.FromTransform(Hrot.UI.Common.Map3D.MapCameraPose.ToTransform(overhead), slope);
        AssertPose(overhead, back);
        Assert.True(MapViewSwitch.IsTwoDPose(back), "straight down, north up = the 2-D map");
        Assert.False(MapViewSwitch.IsTwoDPose(tilted));
    }

    /// <summary>⭐ CE-6518 — ONE view-direction formula: the camera, the camera entity's transform and the director's shot all stand at <c>CameraPose.Eye</c>, looking along <c>ForwardOf</c> with <c>UpOf</c> up.
    /// 🔴 Red-proof: a private copy with a sign slip (the old <c>MapCameraPose.Forward</c>) ⇒ the transform's eye leaves <c>pose.Eye</c> ⇒ red.</summary>
    [Fact]
    public void CE6518_TheCamera_ItsTransform_AndTheDirectorsShot_ShareOneEye()
    {
        foreach (var (yaw, pitch) in new[] { (0.7f, -0.6f), (-2.1f, -1.2f), (3.0f, 0.3f), (MapCamera3D.NorthUpYaw, MapCamera3D.OverheadPitch) })
        {
            var pose = new CameraPose(new Vector3(100f, -40f, 12f), 180f, yaw, pitch);
            var camera = new MapCamera3D { LookAt = pose.LookAt, Distance = pose.Distance, Yaw = yaw, Pitch = pitch };
            Assert.InRange(Vector3.Distance(pose.Eye, camera.Eye), 0f, 1e-3f);
            Assert.InRange(Vector3.Distance(CameraPose.UpOf(yaw, pitch), camera.Up), 0f, 1e-5f);
            var tf = Hrot.UI.Common.Map3D.MapCameraPose.ToTransform(pose);
            Assert.InRange(Vector3.Distance(pose.Eye, (Vector3)tf.Position), 0f, 1e-3f);
            var forwardRow = Vector3.Transform(Vector3.UnitX, (Quaternion)tf.Rotation);
            Assert.InRange(Vector3.Distance(CameraPose.ForwardOf(yaw, pitch), forwardRow), 0f, 1e-4f);
            var unitAt = pose.LookAt + new Vector3(20f, 10f, 0f);
            var shot = Hrot.UI.Common.Map3D.Director.PilotCamera.Of(pose, "u1", unitAt);      // a follow shot keeps the eye where the pose put it
            float deg = MathF.PI / 180f;
            var eye = unitAt + new Vector3(0f, 0f, 1.5f) - CameraPose.ForwardOf(shot.Yaw * deg, shot.Pitch * deg) * shot.Distance;
            Assert.InRange(Vector3.Distance(pose.Eye, eye), 0f, 0.01f);
        }
    }

    [Fact]
    public void S5_TheSavedView_IsAdoptedWhenTheScenarioOpens_In3D_OrIn2D_ByItsPitch()
    {
        using var w = CameraWorld();
        var saved3D = new CameraPose(new Vector3(500f, 200f, 0f), 350f, 1.1f, -0.5f);
        SaveCamera(w, saved3D);
        var (canvas, sw, _) = Map(Vector2.Zero, 1f);
        var layer = new Hrot.UI.Common.Map3D.MapCameraLayer(sw, () => w);

        layer.Update(0.016f);

        Assert.True(layer.Adopted);
        Assert.True(sw.Is3D);
        AssertPose(saved3D, sw.Camera3D.Pose);

        using var w2 = CameraWorld();
        SaveCamera(w2, new CameraPose(new Vector3(-80f, 60f, 0f), 400f, MapCamera3D.NorthUpYaw, MapCamera3D.OverheadPitch));
        var (canvas2, sw2, two2) = Map(new Vector2(900f, 900f), 3f);
        new Hrot.UI.Common.Map3D.MapCameraLayer(sw2, () => w2).Update(0.016f);
        Assert.False(sw2.Is3D);
        Assert.Same(two2, canvas2.Camera);
        Assert.InRange(Vector2.Distance(two2.ScreenToWorld(Viewport / 2f), new Vector2(-80f, 60f)), 0f, 0.1f);
    }

    /// <summary>
    /// ⭐ CE-6552 — the saved view comes back when a scenario is reopened: a saved camera WINS over the terrain framing (the terrain is resident
    /// before the scenario's entities arrive, so the framing runs first), and a scenario with no camera still frames the terrain. The real map
    /// layers, attached by the pack. 🔒 §6i as-built.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CE6552_ReopeningAScenario_RestoresItsSavedView_OverTheTerrainFraming(bool in3D)
    {
        var saved = in3D
            ? new CameraPose(new Vector3(500f, 200f, 0f), 350f, 1.1f, -0.5f)
            : new CameraPose(new Vector3(-80f, 60f, 0f), 400f, MapCamera3D.NorthUpYaw, MapCamera3D.OverheadPitch);
        using var w = CameraWorld();
        var (canvas, sw) = PackMap(w);
        Resident(w);                                                   // the terrain loads first
        for (int i = 0; i < 3; i++) OpenViewFrame(canvas);
        sw.Camera2D.ViewportOverride = sw.Camera3D.ViewportOverride = new Vector2(Viewport.X - 200f, Viewport.Y);   // the panels dock: not a move
        OpenViewFrame(canvas);
        sw.Camera2D.ViewportOverride = sw.Camera3D.ViewportOverride = Viewport;
        OpenViewFrame(canvas);
        SaveCamera(w, saved);                                          // then the scenario's entities
        for (int i = 0; i < 6; i++) OpenViewFrame(canvas);

        Assert.Equal(in3D, sw.Is3D);
        if (in3D) { AssertPose(saved, sw.CurrentPose); return; }
        var shown = sw.CurrentPose;                                    // 2-D: the look-at's height is the ground's
        Assert.InRange(Vector2.Distance(new(saved.LookAt.X, saved.LookAt.Y), new(shown.LookAt.X, shown.LookAt.Y)), 0f, 0.05f);
        Assert.InRange(MathF.Abs(saved.Distance - shown.Distance), 0f, 0.5f);
    }

    [Fact]
    public void CE6552_AScenarioWithNoSavedCamera_StillFramesItsTerrain_AndSavesNoView()
    {
        using var w = CameraWorld();
        var (canvas, sw) = PackMap(w);
        Resident(w);
        for (int i = 0; i < 8; i++) OpenViewFrame(canvas);

        Assert.False(sw.Is3D);
        Assert.InRange(Vector2.Distance(sw.Camera2D.ScreenToWorld(Viewport / 2f), new Vector2(1000f, 800f)), 0f, 1f);
        Assert.Null(Hrot.UI.Common.Map3D.MapCameraLayer.Find(w));
            }

    private static (Fdp.Toolkit.Vis2D.MapCanvas Canvas, MapViewSwitch Switch) PackMap(EntityRepository w)
    {
        var canvas = new Fdp.Toolkit.Vis2D.MapCanvas(input: null);
        var layers = Hrot.ScenarioEditor.Map.MapInteractionPack.AttachMapLayers(
            canvas, new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(64), new FdpEventBus(), () => w);
        layers.ViewSwitch.Camera2D.ViewportOverride = Viewport;
        layers.ViewSwitch.Camera3D.ViewportOverride = Viewport;
        return (canvas, layers.ViewSwitch);
    }

    /// <summary>The two layers that decide the opening view, in the pack's order (the others draw, and need a window).</summary>
    private static void OpenViewFrame(Fdp.Toolkit.Vis2D.MapCanvas canvas)
    {
        foreach (var layer in canvas.Layers)
            if (layer is Hrot.UI.Common.Map3D.MapCameraLayer or Hrot.UI.Common.Map2D.TerrainFramingLayer)
                layer.Update(0.5f);
    }

    private static void Resident(EntityRepository w)
    {
        w.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainDefinition { ResolvedName = "t" });
        w.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld { Name = "t", BoundsMin = Vector2.Zero, BoundsMax = new Vector2(2000f, 1600f) });
    }
    /// <summary>
    /// ⭐ CE-1221 (R-260's open question: a scenario with NO saved camera) — once the load settles, the 2-D map frames every placed
    /// entity, centred on them; a saved camera wins; a map the user already moved is left alone; SUMO's traffic is not framed. 🔒 User,
    /// 2026-10-19: <i>"After loading the scenario, please position the 2D map to the center of all the entities in the scenario … Only if
    /// the camera entity is not saved as part of the scenario."</i>
    /// </summary>
    [Fact]
    public void CE1221_AScenarioWithNoSavedCamera_IsFramedIn2D_OnceItsLoadSettles()
    {
        using var w = CameraWorld();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.ReplicationRoute>();
        Entity Unit(float x, float y)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
            w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
            return e;
        }
        var (canvas, sw, two) = Map(new Vector2(-5000f, -5000f), 1f);
        sw.Set(true, animate: false);                          // even from 3-D: the framing shows the 2-D map
        var layer = new Hrot.UI.Common.Map3D.MapCameraLayer(sw, () => w);
        layer.Update(0.016f);                                  // an empty world: nothing to frame
        Unit(1000f, 2000f); Unit(1400f, 2600f); Unit(1800f, 2200f);
        var traffic = Unit(90000f, 90000f);                    // SUMO's car far away: not framed
        w.AddComponent(traffic, new Fdp.Toolkit.Replication.Components.ReplicationRoute(Fdp.Toolkit.Replication.Components.ReplicationRoute.SumoSharp));
        layer.Update(0.5f);
        Assert.False(layer.Framed, "not before the load has settled");
        for (int i = 0; i < 3; i++) layer.Update(0.5f);

        Assert.True(layer.Framed);
        Assert.False(sw.Is3D);
        Assert.Same(two, canvas.Camera);
        Assert.InRange(Vector2.Distance(two.ScreenToWorld(Viewport / 2f), new Vector2(1400f, 2300f)), 0f, 1f);
        foreach (var at in new[] { new Vector2(1000f, 2000f), new Vector2(1400f, 2600f), new Vector2(1800f, 2200f) })
        {
            var px = two.WorldToScreen(at);
            Assert.True(px.X > 0f && px.X < Viewport.X && px.Y > 0f && px.Y < Viewport.Y, $"{at} is off the screen at {px}");
        }
        for (int i = 0; i < 40; i++) layer.Update(0.016f);
        Assert.Null(layer.Camera);                             // framing is not a move: no camera asked for, nothing saved

        // a saved camera wins
        using var w2 = CameraWorld();
        SaveCamera(w2, new CameraPose(new Vector3(-80f, 60f, 0f), 400f, MapCamera3D.NorthUpYaw, MapCamera3D.OverheadPitch));
        var (_, sw2, two2) = Map(new Vector2(900f, 900f), 3f);
        var layer2 = new Hrot.UI.Common.Map3D.MapCameraLayer(sw2, () => w2);
        for (int i = 0; i < 4; i++) layer2.Update(0.5f);
        Assert.True(layer2.Adopted);
        Assert.False(layer2.Framed);

        // a map the user moved first is left alone
        using var w3 = CameraWorld();
        var (_, sw3, two3) = Map(new Vector2(0f, 0f), 1f);
        var layer3 = new Hrot.UI.Common.Map3D.MapCameraLayer(sw3, () => w3);
        layer3.Update(0.016f);
        two3.ApplyCameraView(new MapCameraView { Target = new Vector2(300f, 400f), Zoom = 2f, SmoothTarget = new Vector2(300f, 400f), SmoothZoom = 2f });
        layer3.Update(0.016f);
        var e3 = w3.CreateEntity();
        w3.AddComponent(e3, new SimTransform { Position = new Vector3(5000f, 5000f, 0f), Rotation = Quaternion.Identity });
        w3.AddComponent(e3, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman) });
        for (int i = 0; i < 4; i++) layer3.Update(0.5f);
        Assert.False(layer3.Framed);
    }

    [Fact]
    public void S5_TheFirstMove_RequestsAnUnownedCamera_TheCreatorOwnsIt_AndItsPoseIsKept_AndSaved()
    {
        using var w = CameraWorld();
        // ⭐ CE-3228 — the request rides the world's bus, registered on every creating host (Entity Creation §3.4d)
        w.RegisterManagedEvent<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>();
        List<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest> Asked()
        {
            w.Bus.SwapBuffers();
            return w.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>().ToList();
        }
        var (_, sw, two) = Map(new Vector2(10f, 20f), 2f);
        var layer = new Hrot.UI.Common.Map3D.MapCameraLayer(sw, () => w);
        layer.Update(0.016f);                                  // the baseline
        Assert.Empty(Asked());

        two.ApplyCameraView(new MapCameraView { Target = new Vector2(300f, 400f), Zoom = 2f, SmoothTarget = new Vector2(300f, 400f), SmoothZoom = 2f });
        layer.Update(0.016f);                                  // a move …
        Assert.Empty(Asked());                                 // … nothing asked while the view is still changing
        for (int i = 0; i < 40; i++) layer.Update(0.016f);     // still for > SettleSeconds

        var r = Assert.Single(Asked());                          // one request, not one per frame
        Assert.Equal(TkbEntityTypes.MapCamera, r.TkbType);
        Assert.Equal(Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor, r.OwnerAppInstanceId);   // R-140: unowned
        Assert.True(layer.Requested);

        // the default processor creates it (here: locally, as the editor's one-node cluster does)
        var cam = w.CreateEntity();
        w.AddComponent(cam, (SimTransform)r.InitialComponents![0]);
        w.AddComponent(cam, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = r.TkbType });
        for (int i = 0; i < 40; i++) layer.Update(0.016f);
        Assert.Equal(cam, layer.Camera);
        Assert.False(layer.Requested);
        AssertPose(sw.CurrentPose, Hrot.UI.Common.Map3D.MapCameraPose.FromTransform(w.GetComponentRO<SimTransform>(cam), null));

        sw.Set(true, animate: false);                          // switching to 3-D is a camera move: the owner keeps it
        for (int i = 0; i < 40; i++) layer.Update(0.016f);
        Assert.False(MapViewSwitch.IsTwoDPose(Hrot.UI.Common.Map3D.MapCameraPose.FromTransform(w.GetComponentRO<SimTransform>(cam), null)));
        Assert.Empty(Asked());                                 // moved, never asked for a second one
        Assert.Equal(1, w.EntityCount);

        var serializer = new Fdp.Toolkit.Scenario.ScenarioSerializerBuilder("Hrot.Editor").Build();
        string json = serializer.Serialize(w, new Fdp.Toolkit.Scenario.ScenarioHeader("Hrot.Editor")).ToJsonString();
        Assert.Contains("\"SimTransform\"", json);           // an ordinary saved entity (U7)
    }

    [Fact]
    public void S5_AHostThatCannotCreate_NeverMakesACamera_AndAViewTheUserAlreadyMovedIsNotTakenOver()
    {
        using var w = CameraWorld();                           // no request source: the replay browser
        var (_, sw, two) = Map(Vector2.Zero, 1f);
        var layer = new Hrot.UI.Common.Map3D.MapCameraLayer(sw, () => w);
        layer.Update(0.016f);
        two.ApplyCameraView(new MapCameraView { Target = new Vector2(50f, 50f), Zoom = 1f, SmoothTarget = new Vector2(50f, 50f), SmoothZoom = 1f });
        for (int i = 0; i < 40; i++) layer.Update(0.016f);
        Assert.Equal(0, w.EntityCount);
        Assert.False(layer.Requested);

        SaveCamera(w, new CameraPose(new Vector3(999f, 999f, 0f), 300f, 0.3f, -0.4f));   // arrives after the user moved
        for (int i = 0; i < 40; i++) layer.Update(0.016f);
        Assert.False(sw.Is3D);
        Assert.False(layer.Adopted);
    }

    [Fact]
    public void S5_ACameraTheMapDoesNotOwn_IsNotMoved()
    {
        using var w = CameraWorld();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkAuthority>();
        var cam = SaveCamera(w, new CameraPose(new Vector3(100f, 100f, 0f), 300f, 0.3f, -0.4f));
        w.AddComponent(cam, new Fdp.Toolkit.Replication.Components.NetworkAuthority(primaryOwnerId: 1, localNodeId: 2));   // owned elsewhere
        var before = w.GetComponentRO<SimTransform>(cam);
        var (_, sw, _) = Map(Vector2.Zero, 1f);
        var layer = new Hrot.UI.Common.Map3D.MapCameraLayer(sw, () => w);
        layer.Update(0.016f);                                  // adopts it
        Assert.True(layer.Adopted);
        sw.Camera3D.Pose = sw.Camera3D.Pose with { Yaw = 2.0f };
        for (int i = 0; i < 40; i++) layer.Update(0.016f);
        Assert.Equal(before.Position, w.GetComponentRO<SimTransform>(cam).Position);   // a request needs a pitch path (CE-1047)
    }

    [Fact]
    public void S5_TheCameraIsTheView_NotAThingOnTheMap_NoBody_NoPickBox_NoSymbol()
    {
        var bodies = new EntityBodyLayer3D(() => null, () => null);
        Assert.Equal(VisualFamily.Unit, bodies.LookOf(TkbEntityTypes.MapCamera, null).Family);   // no body, not pickable

        using var w = CameraWorld();
        var cam = SaveCamera(w, new CameraPose(Vector3.Zero, 300f, 0.3f, -0.4f));
        w.AddComponent(cam, new Fdp.Toolkit.Replication.Components.NetworkIdentity(4711));   // as it comes back from a load
        var draw = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        new Hrot.ScenarioEditor.Gizmos.EntityPresentationGizmo().Draw(w, cam, draw);
        Assert.Equal(0, draw.GetFrame().Length);

        var tkb = HrotEnvironment.CreateTkb();
        Assert.True(tkb.TryGetByType(TkbEntityTypes.MapCamera, out var t) && t!.GetDescriptor<TkbMasterDto>()!.HideFromPalette);
    }

    /// <summary>
    /// ⭐ <c>CE-1966</c> (the user, `2026-11-17`: "a pink cube in the middle of every placed terrain feature in 3-D, sometimes bigger than the feature") — a placed terrain FEATURE
    /// (TKB 8818: a wall, a wood, a ditch …) and a terrain BLOCK (8817) have no 3-D body: the terrain mesh draws what they make, and their handle is the feature gizmo's.
    /// They had no look, so the body layer drew its UNKNOWN box at the feature's anchor. 🔴 Red-proof: drop them from <c>EntityBodyLayer3D.LookOf</c>'s no-body list ⇒ Unknown.
    /// </summary>
    [Theory]
    [InlineData(8818L)]
    [InlineData(8817L)]
    public void CE1966_APlacedTerrainFeatureOrBlock_HasNo3DBody(long tkbType)
    {
        Assert.Equal(Hrot.Map.Common.TkbEntityTypes.TerrainFeature, 8818L);
        Assert.Equal(Hrot.Map.Common.TkbEntityTypes.TerrainBlock, 8817L);
        var look = new Hrot.UI.Common.Map3D.EntityBodyLayer3D(() => null!, () => null).LookOf(tkbType, BuiltIn());
        Assert.Equal(Hrot.UI.Common.Map3D.VisualFamily.Unit, look.Family);   // the "no body" look, never the unknown box
        Assert.Equal(System.Numerics.Vector3.Zero, look.Size);
    }

    /// <summary>⭐ CE-1165 (civilian U-4, docs/DESIGN_Civilians_And_Crowd_Control.md §8.8 U4-f) — a gas / smoke CLOUD is drawn by the
    /// effect layer, never as a unit: no 3-D body (TKB 7202), and the one "not a unit" rule (<c>NotAUnit</c>) keeps the 2-D symbol, anchor
    /// and pick box away — the same entity without its cloud component draws as an ordinary unit.</summary>
    [Fact]
    public void CE1165_ACloudIsNotAUnit_NoBody_NoSymbol()
    {
        var bodies = new EntityBodyLayer3D(() => null, () => null);
        Assert.Equal(VisualFamily.Unit, bodies.LookOf(Hrot.Core.Tkb.AreaEffectCloudTkb.Type, null).Family);   // no body, not pickable

        using var w = new EntityRepository();
        w.RegisterComponent<SimTransform>();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        w.RegisterComponent<Fdp.Toolkit.Combat.AreaEffectCloud>();
        var e = w.CreateEntity();
        w.AddComponent(e, new SimTransform { Position = new Vector3(5f, 5f, 0f), Rotation = Quaternion.Identity });
        w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(4712));
        w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Hrot.Core.Tkb.AreaEffectCloudTkb.Type) });
        w.AddComponent(e, new Fdp.Toolkit.Combat.AreaEffectCloud { Kind = Fdp.Toolkit.Combat.CloudKind.Smoke, Radius = 8f, Height = 4f, Seconds = 60f });
        Assert.True(Hrot.Common.Diagnostics.Gizmos.NotAUnit.Is(w, e));

        var draw = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        new Hrot.ScenarioEditor.Gizmos.EntityPresentationGizmo().Draw(w, e, draw);
        Assert.Equal(0, draw.GetFrame().Length);

        w.RemoveComponent<Fdp.Toolkit.Combat.AreaEffectCloud>(e);   // the same entity as a unit: it draws
        Assert.False(Hrot.Common.Diagnostics.Gizmos.NotAUnit.Is(w, e));
        var unit = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        new Hrot.ScenarioEditor.Gizmos.EntityPresentationGizmo().Draw(w, e, unit);
        Assert.NotEqual(0, unit.GetFrame().Length);
    }

    // ── WL-1 — the drawn turret follows its part's TurretPose (docs/DESIGN_Weapon_Layers.md W-9, §3.11 M23) ──

    /// <summary>⭐ WL-1 — the 3-D map poses a kit from turret 0's <c>TurretPose</c>, read LIVE (a turn shows the next frame with no
    /// rebuild), and falls back to forward-and-level when the unit has no turret or the turret part is gone.</summary>
    [Fact]
    public void WL1_TheDrawnTurret_FollowsItsPartsPose_ReadLive()
    {
        using var w = new EntityRepository();
        HrotSharedComponentRegistry.RegisterAll(w);
        var tank = w.CreateEntity();
        var bare = w.CreateEntity();
        var turret = Fdp.Toolkit.Combat.TurretParts.Ensure(w, tank, 0);
        Assert.False(turret.IsNull, "every shared-registry node can build a turret part");
        var source = new TurretPoseSource();

        Assert.Equal(new ArticulationPose(0f, 0f, Published: true), source.PoseOf(w, tank));   // ⭐ CE-1114 — a part's level pose is TRUE, not "none"
        w.GetComponentRW<Fdp.Toolkit.Combat.Components.TurretPose>(turret) =
            new Fdp.Toolkit.Combat.Components.TurretPose { Azimuth = (Fdp.Core.Angle)(0.7f), Elevation = (Fdp.Core.Angle)(0.1f) };
        Assert.Equal(new ArticulationPose(0.7f, 0.1f, Published: true), source.PoseOf(w, tank));
        Assert.Equal(ArticulationPose.Neutral, source.PoseOf(w, bare));
        w.DestroyEntity(turret);
        Assert.Equal(ArticulationPose.Neutral, source.PoseOf(w, tank));
    }

    /// <summary>
    /// ⭐ CE-1114 (§6n N-5) — a mortar / towed gun / ZU-23 is drawn at its turret part's PUBLISHED pose, azimuth and elevation (backend P2
    /// lays it by W-9's replicated <c>TurretPose</c>) — a level gun at 0°, not the default; only a gun with no turret part is drawn at the
    /// default lay (60° for a mortar).
    /// </summary>
    [Fact]
    public void CE1114_AWeaponSystem_IsDrawnAtItsPublishedElevation_ALevelOneIncluded()
    {
        using var w = new EntityRepository();
        HrotSharedComponentRegistry.RegisterAll(w);
        var laid = w.CreateEntity();
        var bare = w.CreateEntity();
        var turret = Fdp.Toolkit.Combat.TurretParts.Ensure(w, laid, 0);
        var source = new TurretPoseSource();
        var layer = new EntityBodyLayer3D(() => w, () => null, source.PoseOf);
        float mortarDefault = WeaponKits.DefaultElevation(WeaponKind.Mortar);

        w.GetComponentRW<Fdp.Toolkit.Combat.Components.TurretPose>(turret) =
            new Fdp.Toolkit.Combat.Components.TurretPose { Azimuth = (Fdp.Core.Angle)(1.2f), Elevation = (Fdp.Core.Angle)(1.3f) };   // laid at ~74°, turned left
        var pose = layer.LaidPose(w, laid, mortarDefault);
        Assert.Equal(1.2f, pose.TurretAzimuth);
        Assert.Equal(1.3f, pose.GunElevation);

        w.GetComponentRW<Fdp.Toolkit.Combat.Components.TurretPose>(turret) =
            new Fdp.Toolkit.Combat.Components.TurretPose { Azimuth = (Fdp.Core.Angle)(0.4f), Elevation = (Fdp.Core.Angle)(0f) };     // a gun laid level (a ZU-23 on the horizon)
        Assert.Equal(0f, layer.LaidPose(w, laid, mortarDefault).GunElevation);

        Assert.Equal(mortarDefault, layer.LaidPose(w, bare, mortarDefault).GunElevation);        // no turret part: the default lay
    }

    /// <summary>⭐ WL-1 — end to end from the catalog: an M1 spawned through the base translator set on a shared-registry world gets
    /// one turret part, a Bradley's two weapons share its one turret, and every catalog weapon carries a category.</summary>
    [Fact]
    public void WL1_CatalogTanks_GetATurretPart_ThroughTheBaseTranslators()
    {
        var tkb = HrotEnvironment.CreateTkb();
        using var w = new EntityRepository();
        HrotSharedComponentRegistry.RegisterAll(w);
        var translators = TkbTranslatorSet.Base();
        foreach (var type in new[] { TkbEntityTypes.Tank_M1Abrams, TkbEntityTypes.IFV_Bradley, TkbEntityTypes.Tank_T72 })
        {
            Assert.True(tkb.TryGetByType(type, out var tpl));
            var e = w.CreateEntity();
            foreach (var t in translators) t.Inject(w, e, tpl!);
            Assert.False(Fdp.Toolkit.Combat.TurretParts.Find(w, e, 0).IsNull, $"type {type} has no turret part");
            Assert.True(Fdp.Toolkit.Combat.TurretParts.Find(w, e, 1).IsNull);
            var mounts = tpl!.GetDescriptor<WeaponSuiteDto>()!.Mounts;
            Assert.All(mounts, m => Assert.Equal(0, m.TurretIndex));
            Assert.All(mounts, m => Assert.NotEqual(WeaponCategory.Unknown, m.Category));
        }
        Assert.True(tkb.TryGetByType(TkbEntityTypes.Infantry_Rifleman, out var rifleman));
        Assert.Null(rifleman!.GetDescriptor<TurretSuiteDto>());
        Assert.Equal(-1, rifleman.GetDescriptor<WeaponSuiteDto>()!.Mounts[0].TurretIndex);
    }

    // ── E4b — the drawn barrel tip IS Muzzle.Of (docs/DESIGN_Visual_Effects.md VE-L, §6b) ──

    /// <summary>⭐ E4b (VE-L) — for every catalog turreted type, the drawn gun's tip (the kit placed from the TKB, posed by the turret
    /// part) is within 5 cm of <see cref="Fdp.Toolkit.Combat.Muzzle.TryOf"/> — where the round leaves and the flash and tracer start —
    /// on a turned, sloped hull with the turret traversed and the gun elevated. (The family kit's own proportions put an M1's tip at
    /// 5.55 m ahead of the reference point against the TKB's 6.4 m — ~0.85 m off, which is what placing the kit from the TKB removes.)</summary>
    [Theory]
    [InlineData(TkbEntityTypes.Tank_M1Abrams)]
    [InlineData(TkbEntityTypes.Tank_T72)]
    [InlineData(TkbEntityTypes.IFV_Bradley)]
    [InlineData(TkbEntityTypes.Heli_AH64)]   // ⭐ CE-1103 — a CG-referenced body: its chin gun is placed through the box offset
    public void E4b_TheDrawnBarrelTip_IsTheMuzzle_Within5cm(long type)
    {
        var tkb = HrotEnvironment.CreateTkb();
        using var w = new EntityRepository();
        HrotSharedComponentRegistry.RegisterAll(w);
        w.SetSingletonManaged<ITkbDatabase>(tkb);
        Assert.True(tkb.TryGetByType(type, out var tpl));
        var tank = w.CreateEntity();
        w.AddComponent(tank, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });   // the spawn path stamps it
        foreach (var t in TkbTranslatorSet.Base()) t.Inject(w, tank, tpl!);
        var hullRotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.7f) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -0.1f);
        w.SetComponent(tank, new SimTransform { Position = new Vector3(30f, -20f, 4f), Rotation = hullRotation });
        var turret = Fdp.Toolkit.Combat.TurretParts.Find(w, tank, 0);
        w.SetComponent(turret, new Fdp.Toolkit.Combat.Components.TurretPose { Azimuth = (Fdp.Core.Angle)(1.1f), Elevation = (Fdp.Core.Angle)(0.15f) });

        var bodies = new EntityBodyLayer3D(() => w, () => tkb, new TurretPoseSource().PoseOf);
        var look = bodies.LookOf(type, tkb);
        var (parts, pivots) = bodies.PlacedKit(ShapeKits.For(look.Family), type, tkb, look.Size);
        var gun = parts.First(p => p.Role == PartRole.Gun);
        var pose = new TurretPoseSource().PoseOf(w, tank);
        var body = Matrix4x4.CreateFromQuaternion(hullRotation) * Matrix4x4.CreateTranslation(new Vector3(30f, -20f, 4f));
        // ⭐ CE-1103 — the kit is drawn in its box; a Body.Geometry shifts the box off the reference point (the renderer's kitToBody)
        var kitToBody = look.Geometry is { } g
            ? Matrix4x4.CreateTranslation(g.BodyCentreX, g.BodyCentreY, g.BodyCentreZ - look.Size.Z / 2f) : Matrix4x4.Identity;
        var tip = Vector3.Transform(new Vector3(0f, 0f, 1f), gun.BodyTransform(look.Size, pivots, pose) * kitToBody * body);   // the unit cylinder's far end

        Assert.True(Fdp.Toolkit.Combat.Muzzle.TryOf(w, tank, 0, out var muzzle));
        Assert.True(Vector3.Distance(tip, muzzle) < 0.05f, $"drawn tip {tip} vs muzzle {muzzle}: {Vector3.Distance(tip, muzzle):F3} m");
    }

    // ── CE-1040 — the 2-D map is north-up (docs/DESIGN_Map_North_Up.md) ──

    [Fact]
    public void CE1040_In2D_NorthIsUp_EastIsRight_AndTheConversionsAreInverses()
    {
        var two = Camera2D(new Vector2(40, -60), 3f);
        var centre = two.WorldToScreen(new Vector2(40, -60));
        var north = two.WorldToScreen(new Vector2(40, -40));
        var east = two.WorldToScreen(new Vector2(60, -60));
        Assert.True(north.Y < centre.Y - 10f, $"north {north} should be ABOVE the centre {centre}");
        Assert.True(east.X > centre.X + 10f, $"east {east} should be right of the centre {centre}");
        Assert.InRange(Vector2.Distance(centre, Viewport / 2f), 0f, 0.01f);
        foreach (var px in new[] { new Vector2(0, 0), new Vector2(200, 650), new Vector2(1279, 3) })
            Assert.InRange(Vector2.Distance(px, two.WorldToScreen(two.ScreenToWorld(px))), 0f, 0.01f);
        Assert.Equal(-1f / 3f, two.ScreenDeltaToWorld(new Vector2(0, 1)).Y, 4);   // a pixel DOWN is south
    }

    [Fact]
    public void CE1040_DraggingTheMapDown_MovesTheViewNorth_AndTheWheelZoomsAboutTheCursor()
    {
        var two = Camera2D(new Vector2(0, 0), 2f);
        two.EnableSmoothing = false;
        var under = two.ScreenToWorld(new Vector2(100, 100));
        two.ProcessInput(0f, new Vector2(100, 100), isPanDown: true, isInputCaptured: false);
        two.ProcessInput(0f, new Vector2(100, 160), isPanDown: true, isInputCaptured: false);   // drag 60 px down
        two.Update(0.016f);
        // the ground point that was under the cursor followed it down
        Assert.InRange(Vector2.Distance(two.WorldToScreen(under), new Vector2(100, 160)), 0f, 0.01f);

        two.ProcessInput(0f, new Vector2(100, 160), isPanDown: false, isInputCaptured: false);
        var atCursor = two.ScreenToWorld(new Vector2(300, 500));
        two.ProcessInput(2f, new Vector2(300, 500), isPanDown: false, isInputCaptured: false);
        two.Update(0.016f);
        Assert.InRange(Vector2.Distance(two.ScreenToWorld(new Vector2(300, 500)), atCursor), 0f, 0.01f);
    }

    [Fact]
    public void CE1040_TheSwitchKeepsNorthUp_ThePointNorthOfTheCentreIsAboveItInBothViews()
    {
        var canvas = new Fdp.Toolkit.Vis2D.MapCanvas(input: null);
        var two = Camera2D(new Vector2(500, 200), 1.2f);
        canvas.Camera = two;
        var sw = new MapViewSwitch(canvas, two, new MapCamera3D { ViewportOverride = Viewport });
        var northOf = new Vector2(500, 260);

        float twoDy = two.WorldToScreen(northOf).Y;
        sw.Set(true, animate: false);
        sw.Camera3D.Pose = sw.Camera3D.OverheadMatching(two);
        float threeDy = sw.Camera3D.WorldToScreen(northOf).Y;
        Assert.True(twoDy < 360f && threeDy < 360f, $"north is above the centre in 2-D ({twoDy}) and in 3-D ({threeDy})");
        Assert.InRange(MathF.Abs(twoDy - threeDy), 0f, 2f);   // the same pixel: the swap does not jump
        sw.Set(false, animate: false);
        Assert.True(two.WorldToScreen(northOf).Y < 360f);
    }

    [Fact]
    public void S1_TheCamera_RefusesToBePoisoned()
    {
        var three = new MapCamera3D();
        three.Pose = new CameraPose(new Vector3(float.NaN, 0, 0), float.NaN, float.NaN, float.NaN);
        three.Update(0.016f);
        Assert.True(float.IsFinite(three.LookAt.X) && float.IsFinite(three.Distance) && float.IsFinite(three.Pitch));
        Assert.True(float.IsFinite(three.Zoom));
    }

    // ── coordinates and terrain ──

    [Fact]
    public void S1_TheModelMatrix_PutsAHrotPointWhereRaylibExpectsIt()
    {
        var pos = new Vector3(10, 20, 3);
        var m = HrotToRaylib.Model(pos, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f), new Vector3(4, 2, 1));
        // Raylib applies the matrix to column vectors: undo the transpose to apply it with System.Numerics.
        var row = Matrix4x4.Transpose(m);
        Assert.Equal(HrotToRaylib.Position(pos), Vector3.Transform(Vector3.Zero, row));
        // The mesh's local +X (forward, length 4) turned 90° left about up ⇒ HROT +Y ⇒ Raylib −Z.
        var tip = Vector3.Transform(new Vector3(0.5f, 0, 0), row) - HrotToRaylib.Position(pos);
        Assert.InRange(Vector3.Distance(tip, new Vector3(0, 0, -2f)), 0f, 1e-4f);
    }

    // ── ⭐ CE-1122 (docs/DESIGN_Map_3D_Mode.md §6y) — blood where he was hit ────────────────────────────────────────────────────────

    /// <summary>⭐ CE-1122 (§6y HM-1, HM-2) — a mark lies flat on the face its point is on, just proud of it, and is sized in METRES: a
    /// bullet's 9 cm spot on the torso's front, a fragment's smaller, a burn's larger and charred; on a forearm it is round, not stretched.</summary>
    [Fact]
    public void CE1122_AMark_LiesFlatOnTheFaceItEntered_SizedInMetres()
    {
        var torso = new Vector3(0.24f, 0.40f, 0.56f);
        var front = BlockFigure.MarkStain(BlockFigure.TorsoIndex, new Vector3(0.5f, 0.1f, -0.2f), Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet, true, torso);
        Assert.Equal((BlockFigure.TorsoIndex, 0.51f, 0.1f, -0.2f), (front.Part, front.Centre.X, front.Centre.Y, front.Centre.Z));
        Assert.Equal(0.03f, front.Extent.X);
        Assert.Equal(BlockFigure.BulletMarkM / torso.Y, front.Extent.Y, 4);
        Assert.Equal(BlockFigure.BulletMarkM / torso.Z, front.Extent.Z, 4);
        Assert.False(front.Char);

        var side = BlockFigure.MarkStain(BlockFigure.TorsoIndex, new Vector3(0.1f, -0.5f, 0.3f), Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Fragment, false, torso);
        Assert.Equal(-0.51f, side.Centre.Y);
        Assert.True(side.Extent.Z < front.Extent.Z, "a fragment's spot is smaller than a bullet's");
        var burn = BlockFigure.MarkStain(BlockFigure.TorsoIndex, new Vector3(0f, 0f, 0.5f), Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Burn, false, torso);
        Assert.True(burn.Char && burn.Extent.X > front.Extent.Y);
        Assert.Equal(0.51f, burn.Centre.Z);

        var forearm = new Vector3(0.30f, 0.10f, 0.10f);   // a limb runs along its own x
        var arm = BlockFigure.MarkStain(7, new Vector3(0.1f, 0.5f, 0f), Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet, true, forearm);
        Assert.Equal(BlockFigure.BulletMarkM, arm.Extent.X * forearm.X, 4);   // 9 cm along the arm…
        Assert.Equal(BlockFigure.BulletMarkM, arm.Extent.Z * forearm.Z, 4);   // …and 9 cm across it
    }

    /// <summary>⭐ CE-1122 (§6y HM-1, HM-3) — a man's replicated marks are his stains, each on the part of its id, the three newest fresh; past
    /// the ring's 24 the oldest are gone; a man with no marks gives none (the seeded spots by health are the layer's fallback).</summary>
    [Fact]
    public void CE1122_TheMarks_AreTheStains_OnTheirParts_TheNewestFresh()
    {
        var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Physics.BodyParts.HitMarks>();
        var man = world.CreateEntity();
        var parts = BlockFigure.Parts(StanceId.Standing, true);
        var size = new Vector3(0.35f, 0.55f, 1.8f);
        var stains = new List<Stain>();
        Assert.Equal(0, EntityBodyLayer3D.MarkStains(world, man, parts, size, stains));

        world.AddComponent(man, new Fdp.Toolkit.Physics.BodyParts.HitMarks());
        byte[] hit = { 4, 6, 1, 4, 5 };
        foreach (var p in hit) world.GetComponentRW<Fdp.Toolkit.Physics.BodyParts.HitMarks>(man).Add(p, new Vector3(0.5f, 0f, 0f), 0, Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet);
        Assert.Equal(5, EntityBodyLayer3D.MarkStains(world, man, parts, size, stains));
        Assert.Equal(hit.Select(p => (int)p), stains.Select(s => s.Part));
        Assert.Equal(new[] { false, false, true, true, true }, stains.Select(s => s.Fresh));

        for (int i = 0; i < 30; i++) world.GetComponentRW<Fdp.Toolkit.Physics.BodyParts.HitMarks>(man).Add(2, new Vector3(0f, 0.5f, 0f), 0, Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Fragment);
        Assert.Equal(Fdp.Toolkit.Physics.BodyParts.HitMarks.Capacity, EntityBodyLayer3D.MarkStains(world, man, parts, size, stains));
        Assert.All(stains, s => Assert.Equal(2, s.Part));   // the five first are gone
    }

    // ── ⭐ CE-6572 (docs/DESIGN_Map_3D_Mode.md §6y, vehicles) — bullet holes ─────────────────────────────────────────────────────────

    private static Fdp.Core.EntityRepository HoleWorld(TkbDatabase db)
    {
        var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        world.RegisterComponent<Fdp.Toolkit.Physics.BodyParts.HitMarks>();
        world.RegisterComponent<Fdp.Toolkit.Terrain.StaticObstacle>();
        world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        return world;
    }

    private static Fdp.Core.Entity Vehicle(Fdp.Core.EntityRepository world, long type)
    {
        var e = world.CreateEntity();
        world.AddComponent(e, new SimTransform { Position = new Vector3(10f, 20f, 0f), Rotation = Quaternion.Identity });
        world.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
        return e;
    }

    /// <summary>The drawn kit of <paramref name="type"/> as the layer draws it, and its kit-to-body offset.</summary>
    private static (EntityBodyLayer3D Layer, TkbTemplate Template, KitPart[] Parts, KitPivots Pivots, Vector3 Size, Matrix4x4 KitToBody) Drawn(TkbDatabase db, long type)
    {
        var layer = new EntityBodyLayer3D(() => null, () => db);
        var template = db.GetByType(type)!;
        var look = layer.LookOf(type, db);
        var (parts, pivots) = layer.PlacedKit(EntityBodyLayer3D.KitOf(look), type, db, look.Size);
        var kitToBody = look.Geometry is { } g ? Matrix4x4.CreateTranslation(g.BodyCentreX, g.BodyCentreY, g.BodyCentreZ - look.Size.Z / 2f) : Matrix4x4.Identity;
        return (layer, template, parts, pivots, look.Size, kitToBody);
    }

    private static Vector3 HoleAt(in Stain hole, KitPart[] parts, Vector3 size, KitPivots pivots, Matrix4x4 kitToBody, ArticulationPose pose)
        => Vector3.Transform(hole.Centre, parts[hole.Part].BodyTransform(size, pivots, pose) * kitToBody);

    /// <summary>
    /// ⭐ CE-6572 ① — a tank's mark on kit box k (a hull box, then a turret box) is ONE dark hole on that box's face at the recorded point (body metres,
    /// against the sim's own posed box); the turret's hole turns with the turret. A man with the same marks still bleeds (the people path is untouched).
    /// 🔴 Red-proof: <c>VehicleHoles</c> ignoring the ring's box ordinal (the largest box of the part) ⇒ the wrong place.
    /// </summary>
    [Fact]
    public void CE6572_AVehiclesMark_IsAHoleOnItsBoxFace_AndTurnsWithTheTurret()
    {
        var db = BuiltIn();
        long tank = db.GetAll().First(t => EntityBodyLayer3D.Resolve(t).Family == VisualFamily.Tank
                                           && Fdp.Toolkit.Physics.BodyParts.VehicleBody.Of(t) != null).TkbType;
        var local = new Vector3(0.1f, 0.5f, 0.2f);
        using var world = HoleWorld(db);
        // the car: the SMALLEST hull box, which only the ring's box ordinal finds (a car's kit has several hull boxes); the tank: its turret box
        foreach (var (type, turretBox) in new[] { ((long)TkbEntityTypes.Obstacle_Car, false), (tank, true) })
        {
            var d = Drawn(db, type);
            var shape = Fdp.Toolkit.Physics.BodyParts.VehicleBody.Of(d.Template)!;
            Span<Fdp.Toolkit.Physics.BodyParts.BodyBox> boxes = stackalloc Fdp.Toolkit.Physics.BodyParts.BodyBox[Fdp.Toolkit.Physics.BodyParts.VehicleBody.MaxBoxes];
            int n = Fdp.Toolkit.Physics.BodyParts.VehicleBody.Pose(shape, d.Size, 0f, 0f, boxes);
            int box = -1;
            float least = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float volume = boxes[i].Half.X * boxes[i].Half.Y * boxes[i].Half.Z;
                if (turretBox ? boxes[i].Part == Fdp.Toolkit.Physics.BodyParts.VehiclePart.Turret && box < 0
                              : boxes[i].Part is Fdp.Toolkit.Physics.BodyParts.VehiclePart.Hull or 254 && volume < least) { least = volume; box = i; }
            }
            Assert.True(box >= 0, "boxes: " + string.Join(" | ", boxes.Slice(0, n).ToArray().Select(x => $"{x.Part}:{x.Half}")));

            var e = Vehicle(world, type);
            var marks = new Fdp.Toolkit.Physics.BodyParts.HitMarks();
            byte part = turretBox ? Fdp.Toolkit.Physics.BodyParts.VehiclePart.Turret : Fdp.Toolkit.Physics.BodyParts.VehiclePart.Hull;
            marks.Add(part, local, 1, Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet, (byte)(box + 1));
            world.AddComponent(e, marks);
            var holes = new List<Stain>();
            Assert.Equal(1, EntityBodyLayer3D.VehicleHoles(world, e, d.Template, d.Parts, d.Size, d.Pivots, d.KitToBody, holes));
            Assert.True(holes[0].Hole && !holes[0].Fresh);
            var want = boxes[box].Centre + Vector3.Transform(local * 2f * boxes[box].Half, boxes[box].Rotation);
            var got = HoleAt(holes[0], d.Parts, d.Size, d.Pivots, d.KitToBody, ArticulationPose.Neutral);
            Assert.True(Vector3.Distance(want, got) < 0.02f, $"box {box + 1}: hole at {got}, the sim's point {want}");
            // small: about 5 cm across on its face, a few millimetres thick
            var metres = d.Parts[holes[0].Part].Extent * d.Size;
            var across = holes[0].Extent * metres;
            Assert.InRange(MathF.Max(across.X, MathF.Max(across.Y, across.Z)), 0.03f, 0.07f);

            if (turretBox)
            {
                Span<Fdp.Toolkit.Physics.BodyParts.BodyBox> turned = stackalloc Fdp.Toolkit.Physics.BodyParts.BodyBox[Fdp.Toolkit.Physics.BodyParts.VehicleBody.MaxBoxes];
                Fdp.Toolkit.Physics.BodyParts.VehicleBody.Pose(shape, d.Size, 0.9f, 0f, turned);
                var wantTurned = turned[box].Centre + Vector3.Transform(local * 2f * turned[box].Half, turned[box].Rotation);
                var gotTurned = HoleAt(holes[0], d.Parts, d.Size, d.Pivots, d.KitToBody, new ArticulationPose(0.9f, 0f));
                Assert.True(Vector3.Distance(wantTurned, gotTurned) < 0.02f, $"turned: {gotTurned} vs {wantTurned}");
            }
        }
    }

    /// <summary>⭐ CE-6572 ② — a PARKED car (a static obstacle) shot by the terrain's own path (<c>ObstacleMarks.Strike</c>) gets its hole where the round
    /// entered; a styled civilian sedan (drawn with <c>CarKits</c>, not the sim's kit) gets its hole on its own drawn surface near the point.</summary>
    [Fact]
    public void CE6572_AParkedCar_AndAStyledCar_GetTheirHoles()
    {
        var db = BuiltIn();
        using var world = HoleWorld(db);
        foreach (var (type, style) in new[] { ((long)TkbEntityTypes.Obstacle_Car, false), ((long)TkbEntityTypes.Urban_CivilianCar, true) })
        {
            var d = Drawn(db, type);
            var e = Vehicle(world, type);
            if (!style) world.AddComponent(e, new Fdp.Toolkit.Terrain.StaticObstacle());
            var from = new Vector3(10f, 30f, 0.6f);
            var to = new Vector3(10f, 10f, 0.6f);   // across the car's left side
            Assert.True(Fdp.Toolkit.Physics.BodyParts.ObstacleMarks.Strike(world, e.Index, from, to, new Vector3(10f, 20.9f, 0.6f), Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet)
                        || Mark(world, e), "the round marks the car");
            var holes = new List<Stain>();
            Assert.Equal(1, EntityBodyLayer3D.VehicleHoles(world, e, d.Template, d.Parts, d.Size, d.Pivots, d.KitToBody, holes));
            var at = HoleAt(holes[0], d.Parts, d.Size, d.Pivots, d.KitToBody, ArticulationPose.Neutral);
            Assert.InRange(at.Y, 0.5f, d.Size.Y / 2f + 0.05f);   // on the left side, within the car
            Assert.InRange(at.Z, 0.2f, 1.1f);
            Assert.InRange(MathF.Abs(at.X), 0f, d.Size.X / 2f);
        }

        static bool Mark(Fdp.Core.EntityRepository w, Fdp.Core.Entity e)   // the civilian sedan is no obstacle: the moving vehicle's writer, as HitResolutionSystem calls it
        {
            Span<Fdp.Toolkit.Physics.BodyParts.BodyBox> boxes = stackalloc Fdp.Toolkit.Physics.BodyParts.BodyBox[Fdp.Toolkit.Physics.BodyParts.VehicleBody.MaxBoxes];
            if (!Fdp.Toolkit.Physics.BodyParts.BodyPartRay.TryHit(w, e, new Vector3(10f, 30f, 0.6f), new Vector3(10f, 10f, 0.6f), boxes, out var hit, out _)) return false;
            Fdp.Toolkit.Physics.BodyParts.HitMarksWriter.Mark(w, e, hit.Part, hit.LocalPoint, (byte)hit.Face, Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet, hit.Box, hit.Dir);
            return true;
        }
    }

    /// <summary>⭐ CE-6572 ③ — the layer's holes are built once per new mark: a steady frame allocates nothing (R-2084), a new mark adds its hole.</summary>
    [Fact]
    public void CE6572_ASteadyFrameOfHoles_AllocatesNothing()
    {
        var db = BuiltIn();
        using var world = HoleWorld(db);
        var d = Drawn(db, TkbEntityTypes.Obstacle_Car);
        var e = Vehicle(world, TkbEntityTypes.Obstacle_Car);
        var marks = new Fdp.Toolkit.Physics.BodyParts.HitMarks();
        marks.Add(0, new Vector3(0f, 0.5f, 0f), 1, Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet, 1);
        world.AddComponent(e, marks);
        Assert.Equal(1, d.Layer.HolesOf(world, e, d.Template, d.Parts, d.Size, d.Pivots, d.KitToBody));
        for (int k = 0; k < 20; k++) d.Layer.HolesOf(world, e, d.Template, d.Parts, d.Size, d.Pivots, d.KitToBody);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int k = 0; k < 200; k++) d.Layer.HolesOf(world, e, d.Template, d.Parts, d.Size, d.Pivots, d.KitToBody);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        world.GetComponentRW<Fdp.Toolkit.Physics.BodyParts.HitMarks>(e).Add(0, new Vector3(0.5f, 0f, 0f), 0, Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet, 1);
        Assert.Equal(2, d.Layer.HolesOf(world, e, d.Template, d.Parts, d.Size, d.Pivots, d.KitToBody));
        Assert.Equal(2, d.Layer.LastStains.Count);
    }

    // ── ⭐ CE-1119 (docs/DESIGN_Map_3D_Mode.md §6w) — airborne drawn ─────────────────────────────────────────────────────────────────

    private static Fdp.Toolkit.Motion.Descent Descending(Fdp.Toolkit.Motion.DescentKind kind, Fdp.Toolkit.Motion.DescentPhase phase, double since,
                                                         Fdp.Toolkit.Motion.CanopyKind canopy = Fdp.Toolkit.Motion.CanopyKind.Round)
        => new() { Kind = kind, Phase = phase, PhaseSince = (SimInstant)since, Canopy = kind == Fdp.Toolkit.Motion.DescentKind.FastRope ? Fdp.Toolkit.Motion.CanopyKind.NoCanopy : canopy };

    /// <summary>⭐ CE-1119 (§6w AB-V2) — every descent phase has its figure in the shared part order (so it blends): the rope slide's hands
    /// above his head, the arch face down, hands up on the toggles under the canopy and down at the hips in the flare, sitting once landed;
    /// the canopy figure grows out of the tuck over the whole opening; off the rope he is a man on his feet (no figure).</summary>
    [Fact]
    public void CE1119_EveryDescentPhase_HasItsFigure_InTheSharedOrder_AndBlendsFromTheOneBefore()
    {
        const float H = 1.8f;
        int armed = BlockFigure.Parts(StanceId.Standing, true).Length;
        float Z(KitPart[] parts, int i) => parts[i].Centre.Z * H;
        const int HandL = BlockFigure.HeadIndex + 2;   // the left forearm (shared order: legs 0-3, torso 4, head 5, left arm 6-7)
        foreach (var kind in new[] { Fdp.Toolkit.Motion.DescentKind.FastRope, Fdp.Toolkit.Motion.DescentKind.StaticLine, Fdp.Toolkit.Motion.DescentKind.FreeFall })
            foreach (var phase in Enum.GetValues<Fdp.Toolkit.Motion.DescentPhase>())
            {
                var figure = DescentDraw.Figure(Descending(kind, phase, 0.0), 10.0, soldier: true, openSeconds: 4f);
                if (kind == Fdp.Toolkit.Motion.DescentKind.FastRope && phase == Fdp.Toolkit.Motion.DescentPhase.Landed) { Assert.Null(figure); continue; }
                Assert.NotNull(figure);
                Assert.Equal(armed, figure!.Length);
                Assert.NotEqual(FaceOn.None, figure[BlockFigure.HeadIndex].Face);
            }

        var rope = BlockFigure.Descending(DescentPose.RopeSlide, true);
        Assert.True(Z(rope, HandL) > Z(rope, BlockFigure.HeadIndex), "on the rope his hands are above his head");
        Assert.Equal(FaceOn.Down, BlockFigure.Descending(DescentPose.Arch, true)[BlockFigure.HeadIndex].Face);
        var under = BlockFigure.Descending(DescentPose.UnderCanopy, true);
        var flare = BlockFigure.Descending(DescentPose.Flare, true);
        Assert.True(Z(under, HandL) > Z(under, BlockFigure.HeadIndex), "under the canopy: hands up on the toggles");
        Assert.True(Z(flare, HandL) < Z(flare, BlockFigure.TorsoIndex), "the flare: toggles pulled down to the hips");
        Assert.True(Z(BlockFigure.Descending(DescentPose.SittingOut, true), BlockFigure.TorsoIndex) < 0.6f, "landed: sitting on the ground");

        // the canopy figure grows out of the tuck over the whole opening, and is complete when it has opened
        var deploying = Descending(Fdp.Toolkit.Motion.DescentKind.StaticLine, Fdp.Toolkit.Motion.DescentPhase.Deploying, 10.0);
        Assert.Equal(BlockFigure.Descending(DescentPose.Tuck, true)[HandL].Centre, DescentDraw.Figure(deploying, 10.0, true, 4f)![HandL].Centre);
        Assert.Equal(under[HandL].Centre, DescentDraw.Figure(deploying, 14.0, true, 4f)![HandL].Centre);
        float mid = Z(DescentDraw.Figure(deploying, 12.0, true, 4f)!, HandL);
        Assert.InRange(mid, Z(BlockFigure.Descending(DescentPose.Tuck, true), HandL) + 0.1f, Z(under, HandL) - 0.1f);
        // a free-fall team opens out of the arch
        var mff = Descending(Fdp.Toolkit.Motion.DescentKind.FreeFall, Fdp.Toolkit.Motion.DescentPhase.Deploying, 10.0);
        Assert.Equal(FaceOn.Down, DescentDraw.Figure(mff, 10.0, true, 4f)![BlockFigure.HeadIndex].Face);
        // a civilian has no weapon part
        Assert.Equal(armed - 1, BlockFigure.Descending(DescentPose.UnderCanopy, false).Length);
    }

    /// <summary>⭐ CE-1119 (§6w AB-V3, AB-V4) — the canopy: none on a rope, at the exit or in free fall; a thin streamer opening to a 10 m round
    /// dome 6.5 m above his shoulders with eight lines (or a three-cell 8.5 m ram-air wing with three lines a side), both with risers; on landing
    /// it falls flat on the ground behind him and the lines go.</summary>
    [Fact]
    public void CE1119_TheCanopy_OpensFromAStreamer_FliesAboveHim_AndFallsFlatBehindHim()
    {
        Assert.Equal(-1f, DescentDraw.Opening(Descending(Fdp.Toolkit.Motion.DescentKind.FastRope, Fdp.Toolkit.Motion.DescentPhase.Slide, 0), 1, 4f));
        Assert.Equal(-1f, DescentDraw.Opening(Descending(Fdp.Toolkit.Motion.DescentKind.FreeFall, Fdp.Toolkit.Motion.DescentPhase.FreeFalling, 0), 1, 4f));
        Assert.Equal(-1f, DescentDraw.Opening(Descending(Fdp.Toolkit.Motion.DescentKind.StaticLine, Fdp.Toolkit.Motion.DescentPhase.Exit, 0), 1, 4f));
        var deploying = Descending(Fdp.Toolkit.Motion.DescentKind.StaticLine, Fdp.Toolkit.Motion.DescentPhase.Deploying, 10.0);
        Assert.True(DescentDraw.Opening(deploying, 11.0, 4f) < DescentDraw.Opening(deploying, 13.0, 4f));
        Assert.Equal(1f, DescentDraw.Opening(deploying, 20.0, 4f));
        Assert.Equal(0f, DescentDraw.Collapse(Descending(Fdp.Toolkit.Motion.DescentKind.StaticLine, Fdp.Toolkit.Motion.DescentPhase.Canopy, 0), 5));
        Assert.Equal(1f, DescentDraw.Collapse(Descending(Fdp.Toolkit.Motion.DescentKind.StaticLine, Fdp.Toolkit.Motion.DescentPhase.Landed, 0), 5));

        var pieces = new List<CanopyPiece>();
        var lines = new List<(Vector3 A, Vector3 B)>();
        DescentDraw.Canopy(Fdp.Toolkit.Motion.CanopyKind.Round, 1f, 0f, pieces, lines);
        var dome = pieces[0].Local;
        Assert.Equal(2f * DescentDraw.RoundRadius, dome.M11, 2);                                  // 10 m across
        Assert.Equal(DescentDraw.ShoulderL.Z + DescentDraw.RoundLines, dome.Translation.Z, 2);     // its skirt 6.5 m above his shoulders
        Assert.Equal(2 + 8, lines.Count);                                                          // two risers, eight lines
        Assert.All(lines.Skip(2), l => Assert.True(l.B.Z > l.A.Z + 5f, "every line runs up from his risers to the skirt"));

        DescentDraw.Canopy(Fdp.Toolkit.Motion.CanopyKind.Round, 0.05f, 0f, pieces, lines);
        Assert.True(pieces[0].Local.M11 < 1f, "opening: a thin streamer");

        DescentDraw.Canopy(Fdp.Toolkit.Motion.CanopyKind.RamAir, 1f, 0f, pieces, lines);
        Assert.Equal(3, pieces.Count);
        Assert.Equal(2 + 6, lines.Count);
        var left = pieces.OrderByDescending(p => p.Local.Translation.Y).First().Local.Translation;
        Assert.True(left.Z < pieces[0].Local.Translation.Z, "the wing's tips arch down");
        Assert.True(left.Y > DescentDraw.RamAirSpan / 4f, "its tip cell out at the side");

        DescentDraw.Canopy(Fdp.Toolkit.Motion.CanopyKind.Round, 1f, 1f, pieces, lines);
        Assert.Empty(lines);
        Assert.True(pieces[0].Local.Translation.Z < 0.5f && pieces[0].Local.Translation.X < -2f, "landed: lying flat on the ground behind him");
    }

    /// <summary>⭐ CE-13166 (Airborne §11.10) — three cargo canopies of 20 m, one ahead, rims touching; their lines from one confluence; four slings to the platform's corners, the platform sized from the vehicle; nothing while packed;
    /// a failed canopy a streamer; landed, flat behind the platform with no lines. 🔴 Red-proof: the platform not sized from the vehicle ⇒ the corner check.</summary>
    [Fact]
    public void CE13166_CargoCanopies_ThreeRoundOnes_OnSlings_PackedShowsNothing_FailedIsAStreamer()
    {
        var size = new Vector3(4.6f, 2.2f, 1.8f);
        var pieces = new List<CanopyPiece>(); var lines = new List<(Vector3 A, Vector3 B)>(); var slings = new List<(Vector3 A, Vector3 B)>();
        DescentDraw.CargoCanopies(size, -1f, 0f, 0, pieces, lines, slings);
        Assert.Equal((0, 0, 0), (pieces.Count, lines.Count, slings.Count));

        DescentDraw.CargoCanopies(size, 1f, 0f, 0, pieces, lines, slings);
        Assert.Equal((6, 24, 4), (pieces.Count, lines.Count, slings.Count));                       // cone + band, eight lines each
        var domes = pieces.Where(p => p.Shape == PartShape.Cone).Select(p => p.Local).ToArray();
        Assert.All(domes, m => Assert.Equal(2f * DescentDraw.CargoRadius, new Vector3(m.M11, m.M12, m.M13).Length(), 2));
        Assert.Equal(DescentDraw.CargoSplay, domes[0].Translation.X, 2);                            // one ahead
        Assert.InRange(Vector3.Distance(domes[0].Translation, domes[1].Translation), 2f * DescentDraw.CargoRadius, 2f * DescentDraw.CargoRadius + 0.2f);   // rims touching
        var confluence = new Vector3(0f, 0f, DescentDraw.PlatformThickness + DescentDraw.CargoConfluence);
        Assert.All(lines, l => Assert.Equal(confluence, l.A));
        Assert.All(slings, l => Assert.Equal(confluence, l.A));
        Assert.Contains(slings, l => l.B == new Vector3((size.X + 1f) / 2f, (size.Y + 0.6f) / 2f, DescentDraw.PlatformThickness));
        var deck = DescentDraw.CargoPlatform(size);
        Assert.Equal((size.X + 1f, size.Y + 0.6f), (deck.M11, deck.M22));

        DescentDraw.CargoCanopies(size, 1f, 0f, 1, pieces, lines, slings);
        Assert.Equal(1, pieces.Count(p => p.Shape == PartShape.Cone && p.Local.M11 * p.Local.M11 + p.Local.M12 * p.Local.M12 < 4f));   // the failed one is a streamer

        DescentDraw.CargoCanopies(size, 1f, 1f, 0, pieces, lines, slings);
        Assert.Equal((6, 0, 0), (pieces.Count, lines.Count, slings.Count));
        Assert.All(pieces.Where(p => p.Shape == PartShape.Cone), p => Assert.True(p.Local.Translation.X < -(size.X / 2f) && p.Local.Translation.Z < 0.5f, "lying behind the platform"));
    }

    /// <summary>⭐ CE-1119 (§6w AB-V5) — a rope hangs from its top to the surface under it, the spare coiled there; a rope too short for the
    /// hover hangs free at its length; a stick runs exactly from one end to the other.</summary>
    [Fact]
    public void CE1119_ARope_HangsFromItsTop_ToTheSurface_OrFreeAtItsLength()
    {
        var top = new Vector3(5f, 6f, 20f);
        var (bottom, spare) = DescentDraw.Rope(top, 8f, 18f);   // a 12 m hover over an 8 m roof
        Assert.Equal(new Vector3(5f, 6f, 8f), bottom);
        Assert.Equal(6f, spare, 3);
        (bottom, spare) = DescentDraw.Rope(top, 0f, 18f);       // 20 m up on an 18 m rope
        Assert.Equal(new Vector3(5f, 6f, 2f), bottom);
        Assert.Equal(0f, spare);
        var stick = DescentDraw.Stick(top, bottom, DescentDraw.RopeThickness);
        Assert.True(Vector3.Distance(Vector3.Transform(new Vector3(0.5f, 0f, 0f), stick), bottom) < 1e-3f
                    || Vector3.Distance(Vector3.Transform(new Vector3(-0.5f, 0f, 0f), stick), bottom) < 1e-3f);
        Assert.True(Vector3.Distance(Vector3.Transform(new Vector3(0.5f, 0f, 0f), stick), top) < 1e-3f
                    || Vector3.Distance(Vector3.Transform(new Vector3(-0.5f, 0f, 0f), stick), top) < 1e-3f);
    }

    /// <summary>⭐ CE-1034 H5d — the highway-rest terrain: a height grid, a highway under an overpass to a drivers' rest area.</summary>
    internal static TerrainWorld HighwayRest()
    {
        var file = Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "highway-rest", "highway-rest.world.geojson");
        return TerrainWorldParser.Parse(File.ReadAllText(file), "highway-rest", TerrainAssets.ForFolder(Path.GetDirectoryName(file)!));
    }

    internal static TerrainWorld TestTown()
    {
        var file = Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "test-town", "test-town.world.geojson");
        return TerrainWorldParser.Parse(File.ReadAllText(file), "test-town", TerrainAssets.ForFolder(Path.GetDirectoryName(file)!));
    }

    [Fact]
    public void S1_TestTown_RendersAsGroundWallsAndRoofs_AllFacingUpOrOut()
    {
        var geometry = WorldQuery.RenderGeometryOf(WorldWith(TestTown()))!;
        Assert.NotNull(geometry);
        geometry.Build(out var verts, out var indices, out var kinds);
        Assert.Contains(TerrainSurfaceKind.Ground, kinds);
        Assert.Contains(TerrainSurfaceKind.Wall, kinds);
        Assert.Contains(TerrainSurfaceKind.Roof, kinds);

        TerrainLayer3D.BuildVertexData(verts, indices, kinds, out var positions, out var normals, out var colours);
        Assert.Equal(indices.Length, positions.Length);
        for (int t = 0; t < kinds.Length; t++)
        {
            if (kinds[t] == TerrainSurfaceKind.Wall) continue;
            Assert.True(normals[3 * t].Y > 0.5f, $"ground/roof triangle {t} faces {normals[3 * t]} (Raylib +Y is up)");
            Assert.Equal(TerrainLayer3D.ColourOf(kinds[t]) with { A = TerrainLayer3D.MaterialCode(kinds[t], null) }, colours[3 * t]);   // CE-1333
        }
    }

    internal static Fdp.Core.EntityRepository WorldWith(TerrainWorld terrain)
    {
        var repo = new Fdp.Core.EntityRepository();
        repo.SetSingletonManaged(terrain);
        return repo;
    }

    // ══ ⭐⭐⭐ R-1046 (CE-4078, DESIGN_Cluster_Load_Phase §11.9) — the 3-D map built in the BACKGROUND, with a status the load waits on ═══════════════════════

    /// <summary>What a fake layer's worker "builds": it names the identity it was built for, so an upload shows which build it came from.</summary>
    private sealed record FakeStreams(object Identity);

    /// <summary>A background-built layer with no GPU: the REAL <see cref="BackgroundMeshBuild{TStreams}"/>, the upload recorded; its build can be held (<see cref="Hold"/>) or made to throw.</summary>
    private sealed class FakeMeshLayer : IMeshLayer3D
    {
        public object? Source;
        public readonly BackgroundMeshBuild<FakeStreams> Build = new();
        public readonly System.Collections.Generic.List<object> Uploaded = new();
        public readonly System.Collections.Generic.List<int> BuildThreads = new();
        public int Builds;
        public System.Threading.ManualResetEventSlim Hold = new(true);   // a build waits here until set
        public string? Throws;
        public string BuildName => "fake";
        public bool HasSource => Source != null;
        public bool IsBuilt => Source != null && Build.IsBuiltFor(Source);
        public string? BuildFailure => Build.Failure;
        public void RequestBuild()
        {
            var id = Source!;
            var hold = Hold;
            Build.Request(id, () =>
            {
                lock (BuildThreads) { Builds++; BuildThreads.Add(System.Environment.CurrentManagedThreadId); }
                hold.Wait();
                if (Throws != null) throw new System.InvalidOperationException(Throws);
                return new FakeStreams(id);
            });
        }
        public void PumpBuild() => Build.Pump(streams => Uploaded.Add(streams.Identity));
    }

    private static void FrameUntil(System.Func<bool> done, string what, System.Action? perFrame = null)
    {
        var end = System.DateTime.UtcNow.AddSeconds(15);
        while (!done())
        {
            Assert.True(System.DateTime.UtcNow < end, "timed out waiting for: " + what);
            perFrame?.Invoke();
            System.Threading.Thread.Sleep(2);
        }
    }

    /// <summary>
    /// ⭐ S1 — <b>the one background build</b>: the CPU build runs OFF the calling (frame) thread and returns at once; the finished result is uploaded ON the frame thread by <c>Pump</c>; it is "built" for ITS identity only.
    /// 🔴 Mutation: <c>Request</c> building synchronously ⇒ the thread and the "still building" cells red.
    /// </summary>
    [Fact]
    public void R1046_TheMeshBuild_RunsOffTheFrameThread_AndIsUploadedOnIt()
    {
        var frame = System.Environment.CurrentManagedThreadId;
        var layer = new FakeMeshLayer { Source = "A", Hold = new System.Threading.ManualResetEventSlim(false) };
        layer.RequestBuild();                                                        // returns at once although the build is held
        Assert.Equal(MeshBuildState.Building, layer.Build.State);
        Assert.False(layer.IsBuilt);
        Assert.False(layer.Build.Pump(_ => { }));                                    // nothing finished: nothing to upload

        layer.Hold.Set();
        int uploadThread = -1;
        FrameUntil(() => layer.Build.State == MeshBuildState.Built, "A uploaded", () => layer.Build.Pump(_ => { uploadThread = System.Environment.CurrentManagedThreadId; layer.Uploaded.Add("A"); }));
        Assert.NotEqual(frame, layer.BuildThreads.Single());                         // built on a worker …
        Assert.Equal(frame, uploadThread);                                           // … uploaded on the frame thread
        Assert.True(layer.Build.IsBuiltFor("A"));
        Assert.False(layer.Build.IsBuiltFor("B"));                                   // built for A is not built for B
        Assert.True(layer.Build.HasRequested("A"));
    }

    /// <summary>
    /// ⭐ S1 — a newer identity SUPERSEDES a pending one: the older build, finishing LAST, is never uploaded. A throwing build reports failed with its message (and is not retried for the same identity; a new identity builds).
    /// 🔴 Mutation: the worker keeping a superseded result (the generation check removed) ⇒ the uploads read A.
    /// </summary>
    [Fact]
    public void R1046_ASupersededBuild_IsNeverUploaded_AndAThrowingBuildReportsFailed()
    {
        var layer = new FakeMeshLayer { Source = "A", Hold = new System.Threading.ManualResetEventSlim(false) };
        var holdA = layer.Hold;
        layer.RequestBuild();                                                        // A: running, held
        layer.Source = "B";
        layer.Hold = new System.Threading.ManualResetEventSlim(true);
        layer.RequestBuild();                                                        // B supersedes it and finishes at once
        FrameUntil(() => layer.Uploaded.Count == 1, "B uploaded", () => layer.PumpBuild());
        Assert.Equal(new object[] { "B" }, layer.Uploaded);

        holdA.Set();                                                                 // A finishes LAST
        FrameUntil(() => layer.Builds == 2, "A's worker started");
        System.Threading.Thread.Sleep(150);                                          // A's worker has had its time to deliver
        for (int i = 0; i < 20; i++) layer.PumpBuild();
        Assert.Equal(new object[] { "B" }, layer.Uploaded);                          // A was discarded
        Assert.True(layer.Build.IsBuiltFor("B"));

        // a throwing build: failed with the message; the same identity is not retried; a new identity builds
        var bad = new FakeMeshLayer { Source = "X", Throws = "boom" };
        bad.RequestBuild();
        FrameUntil(() => bad.Build.State == MeshBuildState.Failed, "X failed");
        Assert.Equal("boom", bad.Build.Failure);
        Assert.Equal("boom", bad.BuildFailure);
        Assert.False(bad.IsBuilt);
        bad.RequestBuild();
        Assert.Equal(1, bad.Builds);                                                 // no retry for X
        bad.Throws = null;
        bad.Source = "Y";
        bad.RequestBuild();
        FrameUntil(() => bad.IsBuilt, "Y built", () => bad.PumpBuild());
        Assert.Null(bad.BuildFailure);
    }

    /// <summary>
    /// ⭐ S2 — <c>Map3DBuild</c>: with <c>OnFirst3DRequest</c> NOTHING builds until the request; <c>Eager</c> builds with no request; <b>per load</b>: built for geometry A, a new identity B is NOT built until B is done (the status is for the
    /// terrain this load committed); a window-less host or a map with no source has nothing to build (built); the step names what builds and a failure surfaces.
    /// 🔴 Mutation: <c>BackgroundMeshBuild.IsBuiltFor</c> ignoring the identity ⇒ the per-load cell reads built for B at once.
    /// </summary>
    [Fact]
    public void R1046_Map3DBuild_IsPerLoad_AndFollowsItsPolicy()
    {
        // OnFirst3DRequest: nothing until the first request
        var lazyLayer = new FakeMeshLayer { Source = "A" };
        var lazy = new Map3DBuild(new IMeshLayer3D[] { lazyLayer }, Map3DBuildPolicy.OnFirst3DRequest, available: () => true);
        for (int i = 0; i < 10; i++) lazy.Update(0.016f);
        System.Threading.Thread.Sleep(50);
        Assert.Equal(0, lazyLayer.Builds);
        Assert.False(lazy.IsBuilt);
        Assert.Equal("3-D map: fake", lazy.Step);
        lazy.Request3D();
        FrameUntil(() => lazy.IsBuilt, "lazy built", () => lazy.Update(0.016f));
        Assert.Equal(1, lazyLayer.Builds);
        Assert.Equal(string.Empty, lazy.Step);

        // Eager: builds with no request; per load: a new identity is not built until it is done
        var layer = new FakeMeshLayer { Source = "A" };
        var eager = new Map3DBuild(new IMeshLayer3D[] { layer }, Map3DBuildPolicy.Eager, available: () => true);
        Assert.False(eager.Requested);
        FrameUntil(() => eager.IsBuilt, "A built with no request", () => eager.Update(0.016f));
        Assert.False(eager.Requested);
        layer.Source = "B";                                                          // a new terrain is committed
        layer.Hold = new System.Threading.ManualResetEventSlim(false);
        Assert.False(eager.IsBuilt);                                                 // ⭐ per load: B is not built, whatever A was
        eager.Update(0.016f);                                                        // the Eager policy starts B
        FrameUntil(() => layer.Builds == 2, "B started");
        Assert.False(eager.IsBuilt);
        layer.Hold.Set();
        FrameUntil(() => eager.IsBuilt, "B built", () => eager.Update(0.016f));
        Assert.Equal(new object[] { "A", "B" }, layer.Uploaded);

        // nothing to build: no source, or no window
        Assert.True(new Map3DBuild(new IMeshLayer3D[] { new FakeMeshLayer() }, Map3DBuildPolicy.Eager, available: () => true).IsBuilt);
        var headless = new FakeMeshLayer { Source = "A" };
        var none = new Map3DBuild(new IMeshLayer3D[] { headless }, Map3DBuildPolicy.Eager, available: () => false);
        none.Request3D(); none.Update(0.016f);
        System.Threading.Thread.Sleep(30);
        Assert.True(none.IsBuilt);
        Assert.Equal(0, headless.Builds);

        // a failure surfaces
        var broken = new FakeMeshLayer { Source = "A", Throws = "no GPU memory" };
        var failing = new Map3DBuild(new IMeshLayer3D[] { broken }, Map3DBuildPolicy.Eager, available: () => true);
        FrameUntil(() => failing.Failure != null, "failure", () => failing.Update(0.016f));
        Assert.Equal("no GPU memory", failing.Failure);
        Assert.False(failing.IsBuilt);
    }

    /// <summary>
    /// ⭐ S3 — <c>MapViewSwitch</c>: a request for 3-D on an UNBUILT map starts the build, stays in 2-D (the camera is not swapped), is pending, and goes to 3-D the frame the build completes; on a built map the switch is immediate
    /// (as before); going back to 2-D cancels a pending request; a failed build drops it with the message.
    /// 🔴 Mutation: the switch swapping at once (the gate removed) ⇒ the first cells red.
    /// </summary>
    [Fact]
    public void R1046_TheSwitch_StaysIn2D_WhileTheMapBuilds_AndGoes3DWhenItIsBuilt()
    {
        MapViewSwitch Switch(FakeMeshLayer layer, out Map3DBuild build, out Fdp.Toolkit.Vis2D.MapCanvas canvas, out MapCamera two)
        {
            two = new MapCamera();
            canvas = new Fdp.Toolkit.Vis2D.MapCanvas(input: null) { Camera = two };
            build = new Map3DBuild(new IMeshLayer3D[] { layer }, Map3DBuildPolicy.OnFirst3DRequest, available: () => true);
            return new MapViewSwitch(canvas, two) { Build = build };
        }

        var layer = new FakeMeshLayer { Source = "A", Hold = new System.Threading.ManualResetEventSlim(false) };
        var sw = Switch(layer, out var build, out var canvas, out var two);
        sw.Set(true, animate: false);
        Assert.False(sw.Is3D);
        Assert.True(sw.Pending3D);
        Assert.Same(two, canvas.Camera);                                             // the camera was NOT swapped
        Assert.True(build.Requested);                                                // the request started the build
        sw.Update();
        Assert.False(sw.Is3D);                                                       // still building

        layer.Hold.Set();
        FrameUntil(() => sw.Is3D, "the switch into 3-D", () => { build.Update(0.016f); sw.Update(); });
        Assert.False(sw.Pending3D);
        Assert.Same(sw.Camera3D, canvas.Camera);

        // a built map: immediate, nothing pending
        var built = new FakeMeshLayer { Source = "A" };
        var sw2 = Switch(built, out var build2, out _, out _);
        build2.Request3D();
        FrameUntil(() => build2.IsBuilt, "built", () => build2.Update(0.016f));
        sw2.Set(true, animate: false);
        Assert.True(sw2.Is3D);
        Assert.False(sw2.Pending3D);

        // going back to 2-D cancels a waiting request; a failed build drops it with the message
        var held = new FakeMeshLayer { Source = "A", Hold = new System.Threading.ManualResetEventSlim(false) };
        var sw3 = Switch(held, out _, out _, out _);
        sw3.Set(true, animate: false);
        Assert.True(sw3.Pending3D);
        sw3.Set(false);
        Assert.False(sw3.Pending3D);
        var broken = new FakeMeshLayer { Source = "A", Throws = "boom" };
        var sw4 = Switch(broken, out var build4, out _, out _);
        sw4.Set(true, animate: false);
        FrameUntil(() => sw4.Pending3DFailure != null, "the failure", () => { build4.Update(0.016f); sw4.Update(); });
        Assert.Equal("boom", sw4.Pending3DFailure);
        Assert.False(sw4.Pending3D);
        Assert.False(sw4.Is3D);
    }

    /// <summary>
    /// ⭐ S4 (the shared attach) — the map the shared attach builds is <c>OnFirst3DRequest</c> by default (CGF, SimHost, the editor, the Replay Browser pass nothing), <c>Eager</c> only when the host says so (the IG, from its profile's
    /// <c>MapInLoad</c> — rail in <c>TheRunChoiceIsOnEveryHostTests</c>); the window-less test host has nothing to build, so its switch stays immediate; and the profile states the policy ONCE.
    /// 🔴 Mutation: <c>MapInLoad ? Eager : OnFirst3DRequest</c> inverted ⇒ the profile cells red.
    /// </summary>
    [Fact]
    public void R1046_TheSharedAttach_DefaultsToTheFirstRequest_AndTheProfileDecidesEager()
    {
        var world = new Fdp.Core.EntityRepository();
        var mi = Hrot.ScenarioEditor.Map.MapInteractionPack.Build(new Hrot.ScenarioEditor.Map.MapInteractionContext { World = world, LayerSettingsPath = "" });
        var canvas = new Fdp.Toolkit.Vis2D.MapCanvas(input: null) { Camera = new MapCamera() };
        var layers = Hrot.ScenarioEditor.Map.MapInteractionPack.AttachMapLayers(canvas, mi.Buffer, mi.InteractionBus, () => world);
        Assert.NotNull(layers.Map3D);
        Assert.Equal(Map3DBuildPolicy.OnFirst3DRequest, layers.Map3D!.Policy);
        Assert.Same(layers.Map3D, layers.ViewSwitch.Build);
        Assert.True(layers.Map3D.IsBuilt);                                           // no window here: nothing to build …
        layers.ViewSwitch.Set(true, animate: false);
        Assert.True(layers.ViewSwitch.Is3D);                                         // … so the switch is immediate, as every existing rail relies on

        // ⭐ Node Features F-17 — the policy is the `map3d.in-load` feature now: ON by default for the Player (the IG, Map2D), OFF for every other host, switchable by --feature.
        Assert.True(Hrot.Common.Infrastructure.Map3dInLoadFeature.OnAtBoot(Fdp.Core.NodeRole.Map2D, onByDefault: true));
        Assert.False(Hrot.Common.Infrastructure.Map3dInLoadFeature.OnAtBoot(Fdp.Core.NodeRole.Brain, onByDefault: false));
    }

    /// <summary>
    /// ⭐ CE-1457 (§6ad-3, TC1/TC2) — the traffic cars are what they are: every body style is its OWN kit (distinct silhouettes, wheels and glass), and a
    /// WheeledCar type that NAMES a style is drawn with it, one that names none keeps the family's kit. 🔴 Red-proof: <c>KitOf</c> ignores the style.
    /// </summary>
    [Fact]
    public void CE1457_EachBodyStyle_IsItsOwnKit_AndATypeNamingOneGetsIt()
    {
        var styles = System.Enum.GetValues<CarBodyStyle>();
        var kits = styles.Select(CarKits.For).ToList();
        var silhouettes = kits.Select(k => string.Join("|", k.Parts.Select(p => $"{p.Shape}{p.Centre}{p.Extent}{p.Colour}{p.PitchDegrees}"))).Distinct().Count();
        Assert.Equal(styles.Length, silhouettes);
        Assert.All(kits, k =>
        {
            Assert.Contains(k.Parts, p => p.Colour == ColourRole.Glass);
            Assert.Equal(4, k.Parts.Count(p => p.Shape == PartShape.Cylinder && p.Axis == PartAxis.Y));   // four wheels (the fire engine's monitor barrel lies along x)
        });
        Assert.NotSame(ShapeKits.WheeledCar, CarKits.Bus);

        var tkb = BuiltIn();
        var expected = new (long Type, CarBodyStyle Style)[]
        {
            (TkbEntityTypes.Urban_CivilianCar, CarBodyStyle.Sedan), (TkbEntityTypes.Urban_TrafficSedan, CarBodyStyle.Sedan),
            (TkbEntityTypes.Urban_TrafficEstate, CarBodyStyle.Estate), (TkbEntityTypes.Urban_TrafficHatchback, CarBodyStyle.SmallHatch),
            (TkbEntityTypes.Urban_TrafficSuv, CarBodyStyle.Suv), (TkbEntityTypes.Urban_TrafficVan, CarBodyStyle.Van),
            (TkbEntityTypes.Urban_TrafficBus, CarBodyStyle.Bus), (TkbEntityTypes.Urban_TrafficTruck, CarBodyStyle.BoxTruck),
        };
        foreach (var (type, style) in expected)
        {
            Assert.True(tkb.TryGetByType(type, out var t));
            var look = EntityBodyLayer3D.Resolve(t);
            Assert.Equal(VisualFamily.WheeledCar, look.Family);
            Assert.Equal(style, look.Style);
            Assert.Same(CarKits.For(style), EntityBodyLayer3D.KitOf(look));
            Assert.False(look.TypeColoured, "no type colour: every car is painted per car");
        }

        // a car type naming no style keeps the family's kit
        var plain = new TkbTemplate("plain", 9999);
        plain.DisType = new DISEntityType { Kind = 1, Domain = 1, Category = 81 };
        var plainLook = EntityBodyLayer3D.Resolve(plain);
        Assert.Null(plainLook.Style);
        Assert.Same(ShapeKits.WheeledCar, EntityBodyLayer3D.KitOf(plainLook));
    }

    /// <summary>⭐ CE-11042 (R-11020; Unreal note NOTE_UnrealIg_To_Ui_Models_And_Freezes §1) — every traffic kind carries its own SISO-REF-010 DIS type
    /// (a DIS-only image generator tells a bus from a sedan), and each lands in a NAMED picker group. ✅ Red-proof: all kinds back on 1.1.0.81.0.</summary>
    [Fact]
    public void CE11042_EveryTrafficKind_HasItsOwnDisType_AndANamedGroup()
    {
        var tkb = BuiltIn();
        var expected = new (long Type, byte Category, byte Sub, string Group)[]
        {
            (TkbEntityTypes.Urban_CivilianCar, 81, 10, "Car"),
            (TkbEntityTypes.Urban_TrafficSedan, 81, 43, "Car"), (TkbEntityTypes.Urban_TrafficEstate, 81, 63, "Car"),
            (TkbEntityTypes.Urban_TrafficHatchback, 81, 52, "Car"), (TkbEntityTypes.Urban_TrafficSuv, 81, 113, "Car"),
            (TkbEntityTypes.Urban_TrafficVan, 83, 74, "Cargo Truck"), (TkbEntityTypes.Urban_TrafficTruck, 83, 101, "Cargo Truck"),
            (TkbEntityTypes.Urban_TrafficBus, 82, 1, "Bus"),
        };
        var seen = new System.Collections.Generic.HashSet<(byte, byte)>();
        foreach (var (type, category, sub, group) in expected)
        {
            Assert.True(tkb.TryGetByType(type, out var t));
            var dis = t.DisType;
            Assert.Equal((byte)1, dis.Kind); Assert.Equal((byte)1, dis.Domain);
            Assert.Equal(category, dis.Category); Assert.Equal(sub, dis.Subcategory);
            Assert.True(seen.Add((category, sub)), $"type {type} shares its DIS type with another kind");
            Assert.Equal(group, Hrot.Core.Tkb.DisNameTable.Default.CategoryName(dis.Kind, dis.Domain, dis.Category));
        }
    }
}
