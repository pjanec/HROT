using System;
using System.Numerics;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Physics.BodyParts;
using ImGuiNET;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐ CE-4817 D-1 (DESIGN_Marksmanship_Training §9a E9-1 / E9-2, mockup T11 / T12) — the STANDARD standing figure the engagement debrief draws its hit marks on, drawn FROM the hit tables: each
/// <see cref="PersonBody.Boxes"/>(<see cref="PersonPose.CivilianStanding"/>) box's 8 corners are projected ONCE (static) into a FRONT view (screen x = −Y: his left on the viewer's right) and a BACK view
/// (screen x = +Y), and a part is drawn as the rounded rectangle of its projection. A mark = the part's box centre + rotation × (local × 2 × half), projected the same way, so a mark can only land on the part that
/// recorded it. Screen space of the figure is (x right, y UP) in metres; <see cref="Map"/> turns it into pixels. ⛔ No allocation after the type initialiser.
/// </summary>
public static class StandardFigure
{
    /// <summary>One part's projected bounding rectangle (metres; x right, y up).</summary>
    public readonly record struct PartRect(byte Part, Vector2 Min, Vector2 Max);

    /// <summary>Metres → pixels for one drawn figure: <c>px = Origin + (x, −y) × Scale</c>.</summary>
    public readonly record struct FigureMap(Vector2 Origin, float Scale)
    {
        public Vector2 ToPx(Vector2 m) => new(Origin.X + m.X * Scale, Origin.Y - m.Y * Scale);
    }

    private static readonly BodyBox[] Boxes = PersonBody.Boxes(PersonPose.CivilianStanding).ToArray();

    /// <summary>Per part id (0…9): its rectangle in the FRONT view.</summary>
    public static readonly PartRect[] Front = Project(back: false);
    /// <summary>Per part id (0…9): its rectangle in the BACK view.</summary>
    public static readonly PartRect[] Back = Project(back: true);

    /// <summary>The figure's bounds (metres, both views are mirror images of one another).</summary>
    public static readonly Vector2 BoundsMin, BoundsMax;

    static StandardFigure()
    {
        var lo = new Vector2(float.MaxValue); var hi = new Vector2(float.MinValue);
        foreach (var r in Front) { lo = Vector2.Min(lo, r.Min); hi = Vector2.Max(hi, r.Max); }
        BoundsMin = lo; BoundsMax = hi;
    }

    /// <summary>The figure's height (m).</summary>
    public static float Height => BoundsMax.Y - BoundsMin.Y;

    private static Vector2 Project(Vector3 p, bool back) => new(back ? -p.Y : p.Y, p.Z);   // front: we face him, his LEFT (+Y) is on our right; back: we stand behind him, his RIGHT (−Y) is on our right

    private static PartRect[] Project(bool back)
    {
        var rows = new PartRect[Boxes.Length];
        for (int i = 0; i < Boxes.Length; i++)
        {
            var b = Boxes[i];
            var lo = new Vector2(float.MaxValue); var hi = new Vector2(float.MinValue);
            for (int c = 0; c < 8; c++)
            {
                var corner = new Vector3((c & 1) == 0 ? -b.Half.X : b.Half.X, (c & 2) == 0 ? -b.Half.Y : b.Half.Y, (c & 4) == 0 ? -b.Half.Z : b.Half.Z);
                var p = Project(b.Centre + Vector3.Transform(corner, b.Rotation), back);
                lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p);
            }
            rows[b.Part] = new PartRect(b.Part, lo, hi);
        }
        return rows;
    }

    /// <summary>
    /// Where a mark lands: the view (<c>Rear</c> ⇒ back, every other face ⇒ front) and its point in the figure's screen space (metres; x right, y up). <paramref name="local"/> is in the part's unit box (−0.5…0.5).
    /// A part id the figure does not have lands at the figure's middle of the front.
    /// </summary>
    public static (bool Back, Vector2 PointM) Place(byte part, Vector3 local, Facing face)
    {
        bool back = face == Facing.Rear;
        if (part >= Boxes.Length) return (back, (BoundsMin + BoundsMax) * 0.5f);
        var b = Boxes[part];
        var p = b.Centre + Vector3.Transform(local * 2f * b.Half, b.Rotation);
        return (back, Project(p, back));
    }

    /// <summary>The map that fits the figure into <paramref name="min"/>…<paramref name="max"/> (pixels), centred, the figure's height filling what the width allows.</summary>
    public static FigureMap Fit(Vector2 min, Vector2 max)
    {
        float bw = BoundsMax.X - BoundsMin.X, bh = BoundsMax.Y - BoundsMin.Y;
        float scale = MathF.Min((max.X - min.X) / bw, (max.Y - min.Y) / bh);
        var centre = (min + max) * 0.5f;
        var mid = (BoundsMin + BoundsMax) * 0.5f;
        return new FigureMap(new Vector2(centre.X - mid.X * scale, centre.Y + mid.Y * scale), scale);
    }

    private static readonly uint PartFill = ImGui.ColorConvertFloat4ToU32(new Vector4(0x3A / 255f, 0x44 / 255f, 0x50 / 255f, 1f)), PartLine = ImGui.ColorConvertFloat4ToU32(new Vector4(0x59 / 255f, 0x62 / 255f, 0x6E / 255f, 1f));

    /// <summary>
    /// Draws the figure (FRONT or BACK) into <paramref name="min"/>…<paramref name="max"/> and returns the transform it used (a part is a rounded rectangle). Allocation-free.
    /// </summary>
    public static FigureMap Draw(ImDrawListPtr dl, Vector2 min, Vector2 max, bool back)
    {
        var map = Fit(min, max);
        var rows = back ? Back : Front;
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            var p0 = map.ToPx(new Vector2(r.Min.X, r.Max.Y)); var p1 = map.ToPx(new Vector2(r.Max.X, r.Min.Y));
            float round = r.Part == PersonPart.Head ? MathF.Min(p1.X - p0.X, p1.Y - p0.Y) * 0.5f : 4f;
            dl.AddRectFilled(p0, p1, PartFill, round);
            dl.AddRect(p0, p1, PartLine, round, ImDrawFlags.None, 1f);
        }
        return map;
    }
}
