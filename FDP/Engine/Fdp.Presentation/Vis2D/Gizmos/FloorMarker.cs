using System;
using System.Numerics;
using Fdp.Toolkit.Diagnostics.Gizmos;

namespace Fdp.Toolkit.Vis2D.Gizmos;

/// <summary>
/// ⭐ CE-4961 (LC-34, docs/UX/floor-3d-visual.svg) — the on-top marker of a chosen floor: a green ring at chest height over it, a dashed drop line and a dot at
/// the floor — so WHERE shows even behind walls. 3-D only (the 2-D map has no height). ⭐ CE-6551 — LINES flagged <see cref="LineFlags.OnTop"/>.
/// ⭐ CE-6592 — moved out of the placement ghost so the location pick draws the SAME one.
/// </summary>
public static class FloorMarker
{
    public static readonly Rgba32 Green = new(74, 222, 128, 255);

    public static void Draw(IDebugDrawBuilder draw, Vector3 floor)
    {
        var chest = new Vector3(floor.X, floor.Y, floor.Z + 1.3f);
        Ring(draw, chest, 0.7f, 24, 2.2f);
        Line(draw, chest, floor, 2f, LineStyle.Dashed);
        Ring(draw, floor, 0.3f, 12, 2f);   // the dot: a small ring crossed out
        Line(draw, floor - new Vector3(0.3f, 0f, 0f), floor + new Vector3(0.3f, 0f, 0f), 2f, LineStyle.Solid);
        Line(draw, floor - new Vector3(0f, 0.3f, 0f), floor + new Vector3(0f, 0.3f, 0f), 2f, LineStyle.Solid);
    }

    private static void Ring(IDebugDrawBuilder draw, Vector3 centre, float radius, int segments, float thickness)
    {
        var previous = centre + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float a = i * MathF.Tau / segments;
            var next = centre + new Vector3(MathF.Cos(a) * radius, MathF.Sin(a) * radius, 0f);
            Line(draw, previous, next, thickness, LineStyle.Solid);
            previous = next;
        }
    }

    private static void Line(IDebugDrawBuilder draw, Vector3 from, Vector3 to, float thickness, LineStyle style)
    {
        var p = DebugPrimitive.MakeLine(from, to, Green, thickness, SizeMode.ScreenPixels, PipelineTarget.Viewport3D, 0, style);
        p.LineFlags = LineFlags.OnTop;
        draw.EmitRaw(in p);
    }
}
