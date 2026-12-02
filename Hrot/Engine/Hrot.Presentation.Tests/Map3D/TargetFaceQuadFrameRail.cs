using System.Numerics;
using Hrot.Editor.UiFrameRail;
using Hrot.UI.Common.Map3D;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ CE-4806 (DESIGN_Marksmanship_Training §5b U1-3) — <see cref="TargetFaceQuad"/> in a real frame (Xvfb): a test picture (a red TOP-LEFT quadrant on a grey checker) drawn on a plane facing the camera — the shooter,
/// at +X looking toward −X — shows red at the quad's screen top-left and not at its bottom-right (u grows left → right as the shooter sees it, v top → bottom); from BEHIND nothing red is visible (BACK-FACE CULLING ON,
/// chosen: the paper box behind the quad shows from that side, the picture must not mirror through it).
/// 🔴 Red-proof (compiles): the vertices' u swapped (a mirrored picture) ⇒ the top-left row goes red.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class TargetFaceQuadFrameRail
{
    private static string ShotPath(string name)
    {
        string dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-rail-shots");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, name);
    }

    private static bool Red(Color c) => c.R > 200 && c.G < 80 && c.B < 80;

    /// <summary>The camera at HROT (<paramref name="x"/>, 0, 0) looking at the origin through raylib's own camera (the HrotToRaylib conversion puts the eye at the same numbers: x → x).</summary>
    private static Camera3D CameraAt(float x) => new() { Position = new Vector3(x, 0f, 0f), Target = Vector3.Zero, Up = new Vector3(0f, 1f, 0f), FovY = 45f, Projection = CameraProjection.Perspective };

    [SkippableFact]
    public void U1a_TheFaceQuad_IsUprightNotMirrored_FromTheFront_AndHiddenFromBehind()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var frame = UiFrameHarness.Begin(640, 480);
        var image = Raylib.GenImageChecked(64, 64, 8, 8, new Color(200, 200, 200, 255), new Color(235, 235, 235, 255));
        Raylib.ImageDrawRectangle(ref image, 0, 0, 32, 32, new Color(255, 0, 0, 255));   // the top-left quadrant of the picture
        var texture = Raylib.LoadTextureFromImage(image);
        Raylib.UnloadImage(image);
        try
        {
            var plane = Matrix4x4.Identity;   // the face at the origin, its front toward +X (the shooter at +X)
            void Scene(float eyeX, Matrix4x4 m)
            {
                frame.Step(() => { Raylib.BeginMode3D(CameraAt(eyeX)); TargetFaceQuad.Draw(texture, m, 2f, 2f); Raylib.EndMode3D(); });
                frame.Step(() => { Raylib.BeginMode3D(CameraAt(eyeX)); TargetFaceQuad.Draw(texture, m, 2f, 2f); Raylib.EndMode3D(); });
            }
            Color At(Raylib_cs.Image img, int x, int y) => Raylib.GetImageColor(img, x, y);

            Scene(5f, plane);
            string front = ShotPath("target-face-quad-front.png"); frame.Screenshot(front);
            var shot = Raylib.LoadImage(front);
            try
            {
                // 45° vertical fov at 5 m: the 2 m quad is ≈ 232 px square about the centre (320, 240); its top-left picture quadrant's middle is ≈ (262, 182)
                Assert.True(Red(At(shot, 262, 182)), "the quad's screen top-left is the picture's red quadrant (u left → right, v top → bottom)");
                Assert.False(Red(At(shot, 378, 298)), "its bottom-right is not red");
                Assert.False(Red(At(shot, 378, 182)) || Red(At(shot, 262, 298)), "nor are the other two quadrants (not mirrored, not flipped)");
            }
            finally { Raylib.UnloadImage(shot); }

            Scene(-5f, plane);   // the camera BEHIND the face
            string back = ShotPath("target-face-quad-behind.png"); frame.Screenshot(back);
            var behind = Raylib.LoadImage(back);
            try
            {
                int red = 0;
                for (int y = 0; y < behind.Height; y += 2) for (int x = 0; x < behind.Width; x += 2) if (Red(At(behind, x, y))) red++;
                Assert.Equal(0, red);   // culled: the picture is not seen through its own back
            }
            finally { Raylib.UnloadImage(behind); }
        }
        finally { Raylib.UnloadTexture(texture); }
    }
}
