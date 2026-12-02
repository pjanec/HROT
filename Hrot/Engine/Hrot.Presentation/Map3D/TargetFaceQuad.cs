using System.Numerics;
using Fdp.Toolkit.Vis3D;
using Raylib_cs;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ CE-4806 (docs/designs/training/DESIGN_Marksmanship_Training.md §5b U1-3) — the TEXTURED QUAD a target's face is printed on, drawn the <c>CloudDeckRenderer</c> way (<c>Rlgl.SetTexture</c> + <c>Begin(Quads)</c>, the batch
/// flushed around it: changing the texture mid-batch would reset the earlier quads to the default one). The plane is the scoring face's (B2-1): <paramref name="facePlaneToWorld"/> takes the face's local space — x = OUT of the face
/// toward the shooter, y = the target's own left (the shooter's RIGHT, he faces −x), z = up — to HROT world space; the quad is <c>width × height</c> centred on the origin, facing +X.
/// <c>u = 0</c> at the shooter's LEFT (local −y) and grows to his right; <c>v = 0</c> at the TOP. The vertices go through <see cref="HrotToRaylib.Position"/> (the one conversion the body layer's matrices use too), wound
/// counter-clockwise seen from the shooter, so with back-face culling ON — chosen — the quad is invisible from behind (the paper box behind it shows instead), and the depth test stays ON so a wall in front hides it.
/// The quad is lifted <see cref="FrontLift"/> toward the shooter so it does not z-fight with the paper's front. Needs a GL context, inside <c>BeginMode3D</c>.
/// </summary>
public static class TargetFaceQuad
{
    /// <summary>How far (m) in front of the plane the picture floats — clear of the paper box's own front face.</summary>
    public const float FrontLift = 0.0005f;

    /// <summary>Draws <paramref name="texture"/> on the quad. The texture's alpha is honoured; the tint is white (the picture's own colours).</summary>
    public static void Draw(Texture2D texture, in Matrix4x4 facePlaneToWorld, float width, float height)
    {
        if (texture.Id == 0 || width <= 0f || height <= 0f) return;
        float hw = width / 2f, hh = height / 2f;
        var m = facePlaneToWorld;
        Vector3 Corner(float y, float zz) { var p = Vector3.Transform(new Vector3(FrontLift, y, zz), m); return HrotToRaylib.Position(p); }
        var tl = Corner(-hw, hh); var bl = Corner(-hw, -hh); var br = Corner(hw, -hh); var tr = Corner(hw, hh);

        Rlgl.DrawRenderBatchActive();   // what is queued keeps its own texture
        Rlgl.EnableDepthTest();
        Rlgl.EnableBackfaceCulling();
        Rlgl.SetTexture(texture.Id);
        Rlgl.Begin(DrawMode.Quads);
        Rlgl.Color4ub(255, 255, 255, 255);
        Rlgl.TexCoord2f(0f, 0f); Rlgl.Vertex3f(tl.X, tl.Y, tl.Z);   // counter-clockwise seen from the shooter: top-left, bottom-left, bottom-right, top-right
        Rlgl.TexCoord2f(0f, 1f); Rlgl.Vertex3f(bl.X, bl.Y, bl.Z);
        Rlgl.TexCoord2f(1f, 1f); Rlgl.Vertex3f(br.X, br.Y, br.Z);
        Rlgl.TexCoord2f(1f, 0f); Rlgl.Vertex3f(tr.X, tr.Y, tr.Z);
        Rlgl.End();
        Rlgl.DrawRenderBatchActive();   // flush with THIS texture bound
        Rlgl.SetTexture(0);
    }
}
