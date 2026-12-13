using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Replication.Components;
using Hrot.Common.Diagnostics.Gizmos;

namespace Hrot.ScenarioEditor.Gizmos;

/// <summary>
/// ⭐ CE-4961 (LC-34; docs/UX/floor-3d-visual.svg) — the short line at a man's marker after PgUp / PgDn moved him a floor: <i>"Rifleman 3 → 1st floor above ground (1 of 3) · Ctrl+Z undoes"</i>, or <i>"already on the top floor"</i>.
/// Shown for <see cref="Seconds"/> (the UI's wall clock — it is a user message, not simulation state). The map's key handler (<c>MenuShortcuts</c>) posts it, <see cref="FloorNoticeGizmo"/> draws it as a CARD row, so the 2-D and the 3-D map show the same line.
/// </summary>
public static class FloorNotices
{
    /// <summary>How long a notice stays.</summary>
    public const double Seconds = 2.0;

    private static readonly Dictionary<Entity, (string Text, long Until)> Table = new();

    /// <summary>Posts <paramref name="text"/> at <paramref name="unit"/>'s marker (replacing the one it had).</summary>
    public static void Post(Entity unit, string text, long nowMs = -1)
    {
        if (nowMs < 0) nowMs = Environment.TickCount64;
        Table[unit] = (text, nowMs + (long)(Seconds * 1000));
    }

    /// <summary>True while any notice is held (a steady frame with none costs one read per entity).</summary>
    public static bool Any => Table.Count > 0;

    /// <summary>The unit's live notice, or null; expired ones are dropped.</summary>
    public static string? TextOf(Entity unit, long nowMs = -1)
    {
        if (Table.Count == 0 || !Table.TryGetValue(unit, out var n)) return null;
        if (nowMs < 0) nowMs = Environment.TickCount64;
        if (nowMs >= n.Until) { Table.Remove(unit); return null; }
        return n.Text;
    }

    /// <summary>Forgets every notice (rails).</summary>
    public static void Clear() => Table.Clear();
}

/// <summary>⭐ CE-4961 — draws a unit's <see cref="FloorNotices"/> line as a card row (30, under the name). Nothing posted ⇒ a single bool read per unit.</summary>
[GizmoProjector(typeof(NetworkIdentity), typeof(SimTransform), MaxMetresPerPixel = CardZoom.NameMaxMetresPerPixel)]
public sealed class FloorNoticeGizmo : IStatelessGizmo
{
    public const byte Row = 30;
    private static readonly Rgba32 Green = new(74, 222, 128, 255);

    public GizmoInputs? Inputs { get; }   // null: a notice is time-bound, the picture is not held

    public void Draw(ISimulationView view, Entity entity, IDebugDrawBuilder draw)
    {
        if (!FloorNotices.Any) return;
        if (FloorNotices.TextOf(entity) is not { } text) return;
        int net = view.GetComponentRO<NetworkIdentity>(entity).Value;
        if (net == 0) return;
        // a card line holds 31 characters: the floor on one row, what undoes it on the next ("1st floor above ground (1 of 3)" / "Ctrl+Z undoes")
        int cut = text.IndexOf(" · ", StringComparison.Ordinal);
        var card = draw.Card(net, DebugTraceLayers.Labels, Fdp.Toolkit.Squad.CombatEffective.IsUnit(view, entity));
        card.Row(Row).Text(cut < 0 ? text : text.Substring(0, cut), Green);
        if (cut >= 0) card.Row(Row + 1).Text(text.Substring(cut + 3), Green);
    }
}
