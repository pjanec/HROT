using System.Numerics;
using Fdp.Toolkit.Combat;
using Hrot.Core.Tkb;
using Hrot.Editor.UiFrameRail;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Xunit;
using Hrot.Map.Common;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ CE-4806 (DESIGN_Marksmanship_Training §5b U-1b) — the targets on a REAL frame (Xvfb), through the production body layer: a full silhouette (2024) placed 5 m in front of the camera shows its FACE texture (the picture's tint at the
/// face centre's screen point) and its stand (the legs below it differ from the empty scene); all six types side by side (<c>targets-six.png</c>, beside mockup T9's face); the per-target path (texture lookup + quad) allocates 0 B once warm.
/// 🔴 Red-proof (compiles): the face quad not drawn ⇒ the face-centre pixel is the paper box, not the picture's tint ⇒ red.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class TargetsFrameRail
{
    private static readonly int[] Six = { (int)TkbEntityTypes.Urban_ArcheryTarget, (int)TkbEntityTypes.Urban_RoundTenRing, (int)TkbEntityTypes.Urban_FullSilhouette, (int)TkbEntityTypes.Urban_HalfSilhouette,
                                          (int)TkbEntityTypes.Urban_HeadTarget, (int)TkbEntityTypes.Urban_NoShootSilhouette };

    /// <summary>Looks at <paramref name="at"/> from the FRONT of a target (+x of it) at <paramref name="dist"/>.</summary>
    private static void FromFront(AirCombatLooksRail.JetScene s, Vector3 at, float dist) => s.Look(at, dist, FrontYaw, 0.0f);
    private const float FrontYaw = MathF.PI;   // the orbit's yaw that puts the eye on +x of the target

    private static int Dist(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);

    [SkippableFact]
    public void U1b_AFullSilhouette_ShowsItsFace_AndItsStand_InTheRealFrame()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var s = new AirCombatLooksRail.JetScene();
        TargetFacePictures.Reset();
        var face = TargetScoring.FaceOf(s.Tkb.GetByType(TkbEntityTypes.Urban_FullSilhouette), out float plane)!;
        var centre = new Vector3(s.Spot.X + plane + 0.02f, s.Spot.Y, s.Ground + face.FaceCentreZ);   // a hair in front of the face's centre
        FromFront(s, centre, 5f);
        for (int i = 0; i < 4; i++) s.Render();   // settle: the trees stream in over the first frames
        var without = AirCombatLooksRail.ScreenOf(s);
        var target = s.Jet(TkbEntityTypes.Urban_FullSilhouette, 0f, 0f);
        var with = AirCombatLooksRail.ScreenOf(s);
        s.Shot(AirCombatLooksRail.ShotsDir(), "targets-silhouette.png");
        Assert.True(AirCombatLooksRail.Diff(without, with) > 500, "the target is drawn");

        var p = s.Switch.Camera3D.WorldToScreen(centre);
        var px = with.Colours[(int)p.Y * with.W + (int)p.X];
        var torso = TargetFacePictures.TintOf(2, face.Zones.Count, false);   // the zone at the face centre: the torso rectangle
        Assert.True(Dist(px, torso) < 45, $"the face centre shows the picture's torso tint ({torso.R},{torso.G},{torso.B}), got ({px.R},{px.G},{px.B})");
        Assert.True(TargetFacePictures.Loaded((int)TkbEntityTypes.Urban_FullSilhouette));
        Assert.True(s.Bodies.TargetFacesDrawn >= 1);

        // the stand: a leg point (behind the frame, 5 cm up) differs from the bare scene
        var leg = new Vector3(s.Spot.X + 0.08f, s.Spot.Y + 0.15f, s.Ground + 0.05f);
        var lp = s.Switch.Camera3D.WorldToScreen(leg);
        Assert.True(Dist(with.Colours[(int)lp.Y * with.W + (int)lp.X], without.Colours[(int)lp.Y * with.W + (int)lp.X]) > 25, "a leg of the stand stands below the face");
    }

    [SkippableFact]
    public void U1b_TheSixTargets_SideBySide_AndTheTargetPathAllocatesNothing()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var s = new AirCombatLooksRail.JetScene();
        TargetFacePictures.Reset();
        for (int i = 0; i < Six.Length; i++) s.Jet(Six[i], 0f, 0f, dy: (i - 2.5f) * 1.5f);
        FromFront(s, new Vector3(s.Spot.X, s.Spot.Y, s.Ground + 0.9f), 9f);
        for (int i = 0; i < 6; i++) s.Render();
        s.Shot(AirCombatLooksRail.ShotsDir(), "targets-six.png");
        Assert.Equal(6, s.Bodies.TargetFacesDrawn);
        foreach (int t in Six) Assert.True(TargetFacePictures.Loaded(t), $"{t} has its face texture");

        // 0 B: the per-target draw path once warm (the texture lookup and the quad), inside a real frame
        var db = s.Tkb; var f2 = TargetScoring.FaceOf(db.GetByType(Six[2]), out _)!;
        var plane = Matrix4x4.CreateTranslation(s.Spot.X, s.Spot.Y, s.Ground + 1f);
        long d = -1;
        s.Frame.Step(() => { Raylib.BeginMode3D(new Camera3D { Position = new Vector3(5f, 1f, 0f), Target = Vector3.Zero, Up = Vector3.UnitY, FovY = 45f }); TargetFaceQuad.Draw(TargetFacePictures.TextureOf(Six[2], f2), plane, f2.Width, f2.Height); Raylib.EndMode3D(); });
        s.Frame.Step(() =>
        {
            Raylib.BeginMode3D(new Camera3D { Position = new Vector3(5f, 1f, 0f), Target = Vector3.Zero, Up = Vector3.UnitY, FovY = 45f });
            long a = GC.GetAllocatedBytesForCurrentThread();
            TargetFaceQuad.Draw(TargetFacePictures.TextureOf(Six[2], f2), plane, f2.Width, f2.Height);
            d = GC.GetAllocatedBytesForCurrentThread() - a;
            Raylib.EndMode3D();
        });
        Assert.Equal(0L, d);
    }
}
