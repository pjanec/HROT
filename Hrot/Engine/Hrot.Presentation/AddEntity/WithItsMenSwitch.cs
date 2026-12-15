using Fdp.Core.CommandHierarchy;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Core.Tkb;
using Hrot.Map.Definitions.Tkb;
using ImGuiNET;
using NodeEditor.UI.Picker;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐ <c>CE-4953</c> (ui half, DESIGN_Add_Entity_Picker §2k.2, mockup docs/UX/with-its-men-visual.svg) — the picker's <i>with its men</i> switch: ONE per <see cref="AddEntityAction"/> (remembered for the session, default ON),
/// offered only for a type that CAN have men. ON ⇒ the placement JSON is marked by <see cref="MembersBirth.Mark"/> (the ONE call backend built); OFF ⇒ nothing, the unit is placed empty as before.
/// The side pane's <i>Men</i> fact follows it, so the preview never lies.
/// </summary>
[Fdp.Core.NotState("picker UI switch; per-session view state of one picker action")]
public sealed class WithItsMenSwitch
{
    /// <summary>The switch's label (also the footer checkbox's).</summary>
    public const string Label = "with its men";

    /// <summary>The checkbox's id (a constant: nothing is concatenated per frame).</summary>
    public const string CheckboxId = Label + "##withItsMen";

    /// <summary>The hover text.</summary>
    public const string Hover = "Places the squad with its men around the click.";

    /// <summary>Whether the next placement brings its men. Default ON — an author placing a squad wants its men.</summary>
    public bool On { get; set; } = true;

    /// <summary>True when the type can have men: a <see cref="TkbCompositionDef"/> and NO child blueprints (backend's rule, §2k.1 — a type with child blueprints already brings its children; a person or a vehicle has no composition).</summary>
    public static bool Offered(TkbTemplate? t)
        => t is not null && t.GetDescriptor<TkbCompositionDef>() is { Subordinates.Count: > 0 } && t.ChildBlueprints.Count == 0;

    /// <summary>The men a type brings, from its composition (the same pure layout the creation tail spawns). ⭐ CE-4980 — with the TKB, down through its sub-units
    /// (a platoon: the 27 men of its 3 squads), the creation tail's own rule (<see cref="CompositeMembers.UnitsIn"/>).</summary>
    public static int MenCount(TkbCompositionDef comp, ITkbDatabase? tkb = null)
        => tkb is null ? CompositeMembers.Of(comp, "").Count : CompositeMembers.MenIn(comp, CompositeMembers.UnitsIn(tkb));

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TkbCompositionDef, string> _onText = new();

    /// <summary>The <i>Men</i> fact when the switch is ON: the count and what they are, read from the composition — <c>9 - a squad leader and two fire teams of four, with their roles</c>. Built once per composition (the pane asks every frame — HOT PATH, R-2084).</summary>
    /// <para>⭐ CE-4980 — with the TKB a unit of sub-units says what it brings down to the men: <c>27 - three squads of nine, with their roles</c>. Cached per composition
    /// (one TKB per process).</para>
    public static string OnText(TkbCompositionDef comp, ITkbDatabase? tkb = null)
        => tkb is null ? _onText.GetValue(comp, static c => BuildOnText(c)) : _onTextNested.GetValue(comp, c => BuildNestedText(c, tkb) ?? BuildOnText(c));

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<TkbCompositionDef, string> _onTextNested = new();

    /// <summary>CE-4980 — the fact for a unit whose members include sub-units; null when it has none (the flat text then).</summary>
    private static string? BuildNestedText(TkbCompositionDef comp, ITkbDatabase tkb)
    {
        var unitOf = CompositeMembers.UnitsIn(tkb);
        var members = CompositeMembers.Of(comp, "", unitOf);
        int units = 0, loose = 0, per = -1;
        string? echelon = null;
        bool even = true;
        foreach (var m in members)
        {
            if (m.Composition is not { } sub) { loose++; continue; }
            units++;
            int n = CompositeMembers.MenIn(sub, unitOf);
            if (per < 0) per = n; else if (per != n) even = false;
            if (echelon is null) echelon = sub.Echelon; else if (echelon != sub.Echelon) even = false;
        }
        if (units == 0) return null;
        string head = CompositeMembers.MenIn(comp, unitOf).ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (even && loose == 0 && !string.IsNullOrEmpty(echelon))
            return $"{head} - {Number(units)} {echelon!.ToLowerInvariant()}{(units == 1 ? "" : "s")} of {Number(per)}, with their roles";
        return $"{head} - in {Number(units)} sub-units, with their roles";
    }

    private static string BuildOnText(TkbCompositionDef comp)
    {
        var men = CompositeMembers.Of(comp, "");
        int n = men.Count, lead = 0, squadLeaders = 0, teams = 0, teamSize = 0;
        bool even = true;
        Span<int> perTeam = stackalloc int[8];
        foreach (var m in men)
        {
            if (m.FireTeam == FireTeam.None) { lead++; if (m.Designation == TacticalDesignation.SquadLeader) squadLeaders++; }
            else if ((int)m.FireTeam < perTeam.Length) perTeam[(int)m.FireTeam]++;
        }
        for (int i = 0; i < perTeam.Length; i++)
            if (perTeam[i] > 0) { teams++; if (teamSize == 0) teamSize = perTeam[i]; else if (teamSize != perTeam[i]) even = false; }
        string head = n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (teams > 0 && even && lead <= 1)
        {
            string leader = lead == 0 ? "" : squadLeaders == 1 ? "a squad leader and " : "a leader and ";
            return $"{head} - {leader}{Number(teams)} fire team{(teams == 1 ? "" : "s")} of {Number(teamSize)}, with their roles";
        }
        return $"{head} - one per slot of its composition, with their roles";
    }

    /// <summary>The <i>Men</i> fact when the switch is OFF (today's text, CE-4958).</summary>
    public const string OffText = "none - it comes empty; attach its men after placing it";

    private static string Number(int n) => n switch { 1 => "one", 2 => "two", 3 => "three", 4 => "four", 5 => "five", 6 => "six", 7 => "seven", 8 => "eight", 9 => "nine", _ => n.ToString(System.Globalization.CultureInfo.InvariantCulture) };

    /// <summary>The switch's own row above the picker's buttons (mockup): the checkbox and a blue info mark with the hover. For a type that cannot have men the row stays empty (a Dummy), so the layout does not jump.</summary>
    public void DrawFooter(ITkbDatabase tkb, PickerEntry? entry)
    {
        if (entry?.Tag is not EntityTypeEntry { Terrain: null, MacroPath: null } e
            || !tkb.TryGetByType((long)e.TkbType, out var t) || !Offered(t))
        {
            ImGui.Dummy(new System.Numerics.Vector2(1f, ImGui.GetFrameHeight()));
            return;
        }
        var rowTop = ImGui.GetCursorScreenPos();
        bool on = On;
        if (ImGui.Checkbox(CheckboxId, ref on)) On = on;
        var min = ImGui.GetItemRectMin(); var max = ImGui.GetItemRectMax();
        bool hover = ImGui.IsItemHovered();
        ImGui.SameLine();
        ImGui.PushStyleColor(ImGuiCol.Text, NodeEditor.Core.Widgets.IconPalette.Blue);
        ImGui.TextUnformatted(Fdp.Presentation.Fonts.IconsFontAwesome6.CircleInfo);
        ImGui.PopStyleColor();
        if (hover || ImGui.IsItemHovered()) ImGui.SetTooltip(Hover);
        LastDrawn = new Drawn(rowTop, min, max, ImGui.GetItemRectMin());
    }

    /// <summary>Where the switch was last drawn (screen pixels): the footer row's start, the checkbox's rectangle, and the blue info mark's top-left. A frame rail measures the layout from it (R-4143); null until drawn.</summary>
    public Drawn? LastDrawn { get; private set; }

    /// <summary>The measured placement of the switch.</summary>
    public readonly record struct Drawn(System.Numerics.Vector2 RowStart, System.Numerics.Vector2 Min, System.Numerics.Vector2 Max, System.Numerics.Vector2 Info);

    /// <summary>Forgets <see cref="LastDrawn"/> (a rail clears it before a frame to see whether the frame drew the switch).</summary>
    public void ClearDrawn() => LastDrawn = null;
}
