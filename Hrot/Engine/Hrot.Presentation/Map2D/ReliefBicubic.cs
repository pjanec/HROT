using System;

namespace Hrot.UI.Common.Map2D;

/// <summary>
/// ⭐ CE-6515 S-3 (docs/DESIGN_Map2D_Relief_Background.md §3, RB-5) — <b>the CPU twin of the relief shader's height sampler</b>: the same Catmull-Rom bicubic on the same R32 posts of a
/// <see cref="ReliefSource"/> (a decimated grid included), the same edge rule (a post index is clamped to the grid), the same float arithmetic. It exists for ONE reason: a contour LABEL must sit
/// exactly on the line the GPU draws, and only code that evaluates the same surface can put it there. ⚠ the shader's SHADING averages five taps of the gradient; its CONTOURS use the centre
/// sample — this is the centre sample's <c>z</c> (and gradient). A rail renders the frame and checks the GPU's line under every label anchor.
/// </summary>
public static class ReliefBicubic
{
    /// <summary>The height at a world point (0 for a flat source).</summary>
    public static float Z(ReliefSource s, float x, float y)
    {
        if (s.IsFlat) return 0f;
        Eval(s, x, y, out float z, out _, out _);
        return z;
    }

    /// <summary>The height and its exact gradient (metres per metre) at a world point.</summary>
    public static void Eval(ReliefSource s, float x, float y, out float z, out float dzdx, out float dzdy)
    {
        z = dzdx = dzdy = 0f;
        if (s.IsFlat) return;
        float gx = (x - s.Origin.X) / s.CellSize, gy = (y - s.Origin.Y) / s.CellSize;
        int i0 = (int)MathF.Floor(gx), j0 = (int)MathF.Floor(gy);
        float tx = gx - MathF.Floor(gx), ty = gy - MathF.Floor(gy);
        Span<float> wx = stackalloc float[4], dwx = stackalloc float[4], wy = stackalloc float[4], dwy = stackalloc float[4];
        Weights(tx, wx, dwx); Weights(ty, wy, dwy);
        for (int j = 0; j < 4; j++)
        {
            int pj = Math.Clamp(j0 + j - 1, 0, s.Rows - 1) * s.Cols;
            for (int i = 0; i < 4; i++)
            {
                float h = s.Heights[pj + Math.Clamp(i0 + i - 1, 0, s.Cols - 1)];
                z += h * wx[i] * wy[j];
                dzdx += h * dwx[i] * wy[j];
                dzdy += h * wx[i] * dwy[j];
            }
        }
        dzdx /= s.CellSize; dzdy /= s.CellSize;
    }

    /// <summary>Catmull-Rom weights of the four posts around a fraction <paramref name="t"/>, and their derivatives (the shader's <c>wts</c> / <c>dwts</c>).</summary>
    private static void Weights(float t, Span<float> w, Span<float> dw)
    {
        float t2 = t * t, t3 = t2 * t;
        w[0] = -0.5f * t3 + t2 - 0.5f * t; w[1] = 1.5f * t3 - 2.5f * t2 + 1f; w[2] = -1.5f * t3 + 2f * t2 + 0.5f * t; w[3] = 0.5f * t3 - 0.5f * t2;
        dw[0] = -1.5f * t2 + 2f * t - 0.5f; dw[1] = 4.5f * t2 - 5f * t; dw[2] = -4.5f * t2 + 4f * t + 0.5f; dw[3] = 1.5f * t2 - t;
    }
}
