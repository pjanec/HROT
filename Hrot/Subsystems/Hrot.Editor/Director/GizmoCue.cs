using System;
using System.Globalization;
using Fdp.Toolkit.Diagnostics.Gizmos;

namespace Hrot.Editor.Director;

/// <summary>
/// ⭐ U-3 (docs/DESIGN_Scenario_Regression.md §20 / the cue table) — the <c>on: "gizmo"</c> cue's ONE path form: <c>&lt;layer&gt;</c> or <c>&lt;layer&gt;.&lt;shape&gt;</c>, a debug layer (a <see cref="DebugTraceLayers"/> constant by name,
/// <c>TrainingAim</c>, or its number) and optionally a primitive shape (<see cref="DebugPrimitiveShape"/> by name, <c>Sphere</c>). The cue's <c>count</c> is how many such primitives the host's PUBLISHED gizmo frame holds — the frame the
/// layer mask has already filtered, so a layer the view hides has none. ONE source: <c>DebugApiService.GizmoCount</c>; this class only parses the path.
/// </summary>
internal static class GizmoCue
{
    public const string Form = "<layer>[.<shape>|.active] — a DebugTraceLayers name or number, a DebugPrimitiveShape name, or active (the layer's bit in the published mask: 1 / 0)";

    /// <summary>The pseudo-shape of <c>.active</c>: the count is 1 when the published frame's layer mask has the layer ON, else 0.</summary>
    public const int ActiveShape = -2;

    public static bool TryParse(string path, out byte layer, out int shape)
    {
        layer = 0; shape = -1;
        string layerPart = path, shapePart = "";
        int dot = path.IndexOf('.');
        if (dot >= 0) { layerPart = path[..dot]; shapePart = path[(dot + 1)..]; }
        if (byte.TryParse(layerPart, NumberStyles.None, CultureInfo.InvariantCulture, out layer)) { }
        else
        {
            var f = typeof(DebugTraceLayers).GetField(layerPart);
            if (f is null || !f.IsLiteral || f.FieldType != typeof(byte)) return false;
            layer = (byte)f.GetRawConstantValue()!;
        }
        if (shapePart.Length == 0) return true;
        if (shapePart == "active") { shape = ActiveShape; return true; }   // the layer's bit in the mask the view is given: 1 / 0
        if (!Enum.TryParse<DebugPrimitiveShape>(shapePart, out var sh) || !Enum.IsDefined(sh)) return false;
        shape = (int)sh;
        return true;
    }
}
