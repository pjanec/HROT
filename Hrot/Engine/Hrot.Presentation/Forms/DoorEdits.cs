using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Replication.Attributes;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Terrain;
using Hrot.Common.Constants;

namespace Hrot.Presentation.Forms;

/// <summary>
/// ⭐ <c>CE-6641</c> (📄 docs/DESIGN_Building_Interiors.md §3j "5f"; mockup docs/UX/door-state-visual.svg) — the AUTHOR sets a door's state: the Details <b>Door</b> tab
/// (<see cref="Decl"/>) and the door's map menu (Open · Close · Lock · Unlock · Break, <see cref="Register"/>) both end in ONE edit, <see cref="Set"/>:
/// <c>Edits.Submit</c> of the <see cref="AttributeIds.DoorState"/> attribute, applied by the door's OWNER at once (paused
/// or not — the attribute route, not the actor's <c>DoorCommandEvent</c>, which runs only while time advances), one undo step, written by a save into
/// <c>TerrainObjects</c> (5e) when it differs from the terrain's.
/// ⛔ Hot path (CLAUDE.md): the key text is read every frame — cached by key (a new string only when a door is first shown).
/// </summary>
public static class DoorEdits
{
    /// <summary>A terrain door: a terrain object with a door state.</summary>
    public static bool IsDoor(EntityRepository w, Entity e)
        => w.IsAlive(e) && w.IsComponentTypeRegistered<DoorState>() && w.HasComponent<DoorState>(e) && w.HasManagedComponent<TerrainObjectKey>(e);

    /// <summary>The state a menu action leads to (the author's: no rules, no time — Unlock leaves it closed, Break destroys it); null for another action.</summary>
    public static TerrainDoorState? StateOf(int actionId) => actionId switch
    {
        GlobalActionIds.DoorOpen => TerrainDoorState.Open,
        GlobalActionIds.DoorClose => TerrainDoorState.Closed,
        GlobalActionIds.DoorLock => TerrainDoorState.Locked,
        GlobalActionIds.DoorUnlock => TerrainDoorState.Closed,
        GlobalActionIds.DoorBreak => TerrainDoorState.Destroyed,
        _ => null,
    };

    /// <summary>The one write: the door's state through the edit framework (owner-routed, one undo step). Null when <paramref name="door"/> is not a door.</summary>
    public static EditTicket? Set(EntityRepository w, Entity door, TerrainDoorState state, string? label = null)
    {
        if (!IsDoor(w, door)) return null;
        return Fdp.Toolkit.Replication.Edits.Edits.Submit(w, EditOp.Write(door, new EntityAttributeChange { AttributeId = AttributeIds.DoorState, Value = AttributeValue.FromInt((int)state) },
            label ?? LabelOf(state)));
    }

    /// <summary>The undo step's name.</summary>
    public static string LabelOf(TerrainDoorState state) => state switch
    {
        TerrainDoorState.Open => "Open the door",
        TerrainDoorState.Locked => "Lock the door",
        TerrainDoorState.Destroyed => "Break the door",
        _ => "Close the door",
    };

    /// <summary>The five menu actions, on a host's action registry (every host: <c>SharedHostActions</c>).</summary>
    public static void Register(Hrot.Common.Interactions.GlobalActionRegistry actions)
    {
        foreach (int id in new[] { GlobalActionIds.DoorOpen, GlobalActionIds.DoorClose, GlobalActionIds.DoorLock, GlobalActionIds.DoorUnlock, GlobalActionIds.DoorBreak })
        {
            var state = StateOf(id)!.Value;
            string label = id == GlobalActionIds.DoorUnlock ? "Unlock the door" : LabelOf(state);
            actions.Register(id, (view, target) => { if (view is EntityRepository w) Set(w, target, state, label); });
        }
    }

    // ── the Details Door tab ───────────────────────────────────────────────────────────────────────────

    private static readonly string[] StateWords = { "Closed", "Open", "Locked", "Destroyed" };   // TerrainDoorState's order (0..3)
    private static readonly NodeEditor.Core.Widgets.IconGlyph[] StateIcons =
    {
        NodeEditor.Core.Widgets.Icons.Get("door/close"), NodeEditor.Core.Widgets.Icons.Get("door/open"),
        NodeEditor.Core.Widgets.Icons.Get("door/lock"), NodeEditor.Core.Widgets.Icons.Get("door/break"),
    };
    private static readonly Dictionary<string, FixedString64> KeyTexts = new(StringComparer.Ordinal);

    /// <summary>"CQB House · back" — the door's terrain-object key (<c>&lt;terrain&gt;/&lt;building&gt;/&lt;door&gt;</c>) without the terrain.</summary>
    public static FixedString64 KeyText(EntityRepository w, Entity e)
    {
        string key = w.GetComponent<TerrainObjectKey>(e).Key;
        if (KeyTexts.TryGetValue(key, out var text)) return text;
        int first = key.IndexOf('/'), last = key.LastIndexOf('/');
        string s = first >= 0 && last > first ? key.Substring(first + 1, last - first - 1) + " · " + key.Substring(last + 1) : key;
        return KeyTexts[key] = new FixedString64(s.Length > 60 ? s.Substring(0, 60) : s);
    }

    /// <summary>⭐ The <b>Door</b> form: which door (read-only) and its State — four glyph toggles, the chosen word after them (mockup B).</summary>
    public static readonly FormDecl Decl = new()
    {
        Id = "form.door", Title = "Door", Order = 10, Requires = new[] { typeof(DoorState) },
        Offers = IsDoor,
        Fields = new[]
        {
            new FormField { Label = "Door", Section = "Door", Kind = FieldKind.Text, ReadText = KeyText },
            new FormField
            {
                Label = "State", Kind = FieldKind.Choice, Attribute = "Door.State", Choices = StateWords,
                ChoiceValue = i => AttributeValue.FromInt(i), ChoiceIcons = StateIcons,
            },
        },
    };
}
