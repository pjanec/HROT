using System;
using System.Numerics;
using Fdp.Toolkit.Diagnostics.Gizmos;

namespace Fdp.Toolkit.Vis2D.Gizmos;

/// <summary>
/// ⭐ CE-4979 (walk 6 S-1; mockup docs/UX/defend-sector-visual.svg) — THE drawing of a sector on the map: its two edges from the apex and its far edge, on the ground.
/// The Sectors layer's engagement areas (<c>CommandPictureGizmo.DrawArc</c>) and the Defend form's live sector pick (<see cref="SectorPickerGizmo"/>) both draw
/// through it, so a picked sector looks exactly like the one the units then hold. Bearings are compass degrees (0 = north = +Y, clockwise); the sector runs
/// clockwise from <c>left</c> to <c>right</c>. Allocates nothing.
/// </summary>
public static class SectorArc
{
    /// <summary>The arc's far edge is drawn in steps of at most this many degrees.</summary>
    public const float StepDegrees = 10f;

    /// <summary>A compass bearing (0 = north +Y, 90 = east +X) as a unit vector on the map plane.</summary>
    public static Vector3 Dir(float bearingDeg)
    {
        float r = bearingDeg * MathF.PI / 180f;
        return new Vector3(MathF.Sin(r), MathF.Cos(r), 0f);
    }

    /// <summary>The compass bearing (degrees, [0, 360)) from <paramref name="apex"/> to <paramref name="point"/> on the map plane.</summary>
    public static float BearingTo(Vector2 apex, Vector2 point) => AreaShapeHandles.BearingTo(apex, point);

    /// <summary>How far clockwise the sector runs from <paramref name="left"/> to <paramref name="right"/> (degrees, (0, 360]; equal edges = the whole circle).</summary>
    public static float Sweep(float left, float right)
    {
        float sweep = ((right - left) % 360f + 360f) % 360f;
        return sweep == 0f ? 360f : sweep;
    }

    /// <summary>Draws the sector: both edges from <paramref name="near"/> to <paramref name="far"/> and the far edge between them, at z 0.</summary>
    public static void Draw(IDebugDrawBuilder draw, Vector2 apex, float left, float right, float near, float far, Rgba32 colour, float thickness = 1.5f, byte layer = 0)
    {
        float sweep = Sweep(left, right);
        var origin = new Vector3(apex.X, apex.Y, 0f);
        draw.DrawLine(origin + Dir(left) * near, origin + Dir(left) * far, colour, thickness, layer: layer);
        draw.DrawLine(origin + Dir(left + sweep) * near, origin + Dir(left + sweep) * far, colour, thickness, layer: layer);
        int steps = Math.Max(2, (int)(sweep / StepDegrees));
        for (int i = 0; i < steps; i++)
        {
            float b0 = left + sweep * i / steps, b1 = left + sweep * (i + 1) / steps;
            draw.DrawLine(origin + Dir(b0) * far, origin + Dir(b1) * far, colour, thickness, layer: layer);
        }
    }
}
