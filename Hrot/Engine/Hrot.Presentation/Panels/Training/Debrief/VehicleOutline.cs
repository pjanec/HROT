using System.Numerics;
using ImGuiNET;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐ CE-4825 FC-S2 (DESIGN_Fire_Control_Training §7a F7-2; mockup F2 / the card's picture) — a generic SIDE-VIEW vehicle silhouette (hull, upper box, wheels) drawn into the target's PLANE: the plane's width × height is fitted into the rectangle,
/// so a shot's <c>FaceX / FaceY</c> (metres from the plane centre, x the shooter's right, y up) lands on it exactly through <see cref="OutlineMap"/>. A <see cref="DrawMarks"/>-free pure drawing: no allocation.
/// </summary>
public static class VehicleOutline
{
    /// <summary>The plane → pixel transform of one drawn outline: the plane's centre in pixels and pixels per metre.</summary>
    public readonly record struct OutlineMap(Vector2 Centre, float Scale, Vector2 Min, Vector2 Max)
    {
        public Vector2 ToPx(float x, float y) => new(Centre.X + x * Scale, Centre.Y - y * Scale);
    }

    /// <summary>The map that fits a <paramref name="w"/> × <paramref name="h"/> m plane into [<paramref name="p0"/>, <paramref name="p1"/>] (centred, aspect kept).</summary>
    public static OutlineMap Fit(Vector2 p0, Vector2 p1, float w, float h)
    {
        float sc = System.MathF.Min((p1.X - p0.X) / w, (p1.Y - p0.Y) / h);
        var c = (p0 + p1) * 0.5f;
        var half = new Vector2(w * 0.5f * sc, h * 0.5f * sc);
        return new OutlineMap(c, sc, c - half, c + half);
    }

    /// <summary>Draws the silhouette into the fitted plane box and returns the map the marks must use.</summary>
    public static OutlineMap Draw(ImDrawListPtr dl, Vector2 p0, Vector2 p1, float planeW, float planeH, uint edge, uint fill, uint wheelFill)
    {
        var m = Fit(p0, p1, planeW, planeH);
        float x = m.Min.X, y = m.Min.Y, w = m.Max.X - m.Min.X, h = m.Max.Y - m.Min.Y;
        dl.AddRectFilled(new Vector2(x, y + h * 0.35f), new Vector2(x + w, y + h * 0.77f), fill, 3f);
        dl.AddRect(new Vector2(x, y + h * 0.35f), new Vector2(x + w, y + h * 0.77f), edge, 3f);
        dl.AddRectFilled(new Vector2(x + w * 0.22f, y + h * 0.08f), new Vector2(x + w * 0.68f, y + h * 0.38f), fill, 3f);
        dl.AddRect(new Vector2(x + w * 0.22f, y + h * 0.08f), new Vector2(x + w * 0.68f, y + h * 0.38f), edge, 3f);
        float r = h * 0.13f;
        for (int k = 0; k < 4; k++)
        {
            var c = new Vector2(x + w * (0.14f + k * 0.24f), y + h * 0.84f);
            dl.AddCircleFilled(c, r, wheelFill); dl.AddCircle(c, r, edge);
        }
        return m;
    }
}
