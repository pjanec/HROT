using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Diagnostics.Contracts.Panels;
using ImGuiNET;
using NodeEditor.Core.Widgets;

namespace Fdp.Presentation.WindowManager;

/// <summary>One member of a <see cref="ToolStripEntry"/> family: its glyph (own colour), the label of its popup row, tooltip and action.</summary>
public sealed record ToolStripMember(IconGlyph Glyph, string Label, string Tooltip, Action OnClick)
{
    /// <summary>⭐ CE-6592 — a separator line above this row in its family's dropdown (a second group of members).</summary>
    public bool SeparatorBefore { get; init; }
}

/// <summary>
/// ⭐ CE-5006 W1 — one icon of a <see cref="ToolStripWindow"/>: a coloured glyph (docs/UX/DESIGN_Colour_Icons.md — the glyph wears its colour; lit = framed and full strength), a tooltip, whether it is lit, what a click does.
/// With a <see cref="Family"/> the entry is a dropdown: it shows the chosen member's glyph, a click opens a popup of the members, picking one makes it the face and runs it.
/// </summary>
public sealed class ToolStripEntry
{
    /// <summary>A stable ImGui id for the button (the caller's constant, e.g. <c>"##ts_wall"</c>).</summary>
    public string Id { get; }
    /// <summary>The id of a dropdown entry's popup (built once).</summary>
    public string MenuId { get; }
    public IconGlyph Glyph { get; }
    public string Tooltip { get; }
    public Func<bool>? IsLit { get; init; }
    public Action? OnClick { get; init; }
    /// <summary>The members of a dropdown entry; null for a plain one.</summary>
    public IReadOnlyList<ToolStripMember>? Family { get; init; }
    /// <summary>The chosen member of <see cref="Family"/>.</summary>
    public int Selected { get; set; }

    /// <summary>A family row was picked: it becomes the face AND runs.</summary>
    public void Pick(int index)
    {
        if (Family is null || index < 0 || index >= Family.Count) return;
        Selected = index;
        Family[index].OnClick();
    }

    /// <summary>⭐ CE-1965 — the id of a dropdown entry's ▾ bar (built once).</summary>
    public string BarId { get; }
    /// <summary>⭐ CE-1965 — the face's and the bar's rectangles on the last drawn frame (screen px; a plain entry: default). For rails.</summary>
    public (Vector2 Min, Vector2 Max) LastFace { get; internal set; }
    /// <inheritdoc cref="LastFace"/>
    public (Vector2 Min, Vector2 Max) LastBar { get; internal set; }

    public ToolStripEntry(string id, IconGlyph glyph, string tooltip) { Id = id; MenuId = id + "_menu"; BarId = id + "_bar"; Glyph = glyph; Tooltip = tooltip; }
}

/// <summary>
/// ⭐ CE-5006 W1 (docs/DESIGN_Terrain_Editor_UX.md §5 TE-19, R-5038) — the SHARED dockable tool strip: a list of <see cref="ToolStripEntry"/> laid out by its OWN client size each frame (<see cref="ToolStripLayout"/>: tall ⇒ a column,
/// wide ⇒ a row, wrapping). Nothing editor-specific: a host subclasses it and supplies <see cref="Entries"/>. The steady frame allocates nothing (the position buffer only grows).
/// </summary>
/// <summary>⭐ One tile of a strip as the frame drew it — its label, whether it is LIT (armed), and its rectangle so a walk can CLICK it.</summary>
public sealed record ToolStripTileViewModel(string Id, string Label, bool Lit, bool HasFamily, float X, float Y, float X2, float Y2)
{
    /// <summary>The labels of a dropdown entry's members — what picking the tile would offer.</summary>
    public IReadOnlyList<string> Members { get; init; } = Array.Empty<string>();

    /// <summary>⭐ CE-18110 — the narrow ▾ BAR beside a family tile: the rect that OPENS the family. ⛔ Clicking
    /// just right of the tile misses it (measured on the Terrain strip), so the bar publishes its own rectangle.</summary>
    public float BarX { get; init; }
    /// <inheritdoc cref="BarX"/>
    public float BarY { get; init; }
    /// <inheritdoc cref="BarX"/>
    public float BarX2 { get; init; }
    /// <inheritdoc cref="BarX"/>
    public float BarY2 { get; init; }
}

/// <summary>
/// ⭐⭐ <b><c>CE-18110</c></b> — what a tool strip drew, for <c>GET /panels</c> and the rails.
/// 📌 Found walking T91: the Terrain strip could be OPENED and even driven blind by ImGui path, but
/// <c>GET /panels/terrain_tools</c> answered "instrumented but has published no model" — so a walk could not
/// enumerate the families, read a tile's label, or tell whether a tool had ARMED.
/// ⭐ Published by the BASE class, so every strip (Terrain, Scenario, …) gains it by construction rather than
/// each host remembering to wire it (CLAUDE.md "shared and unified").
/// </summary>
public sealed record ToolStripPanelViewModel(
    string PanelId, string PanelKind, string Title, bool AnyToolArmed,
    string Orientation, IReadOnlyList<ToolStripTileViewModel> Tiles) : IPanelViewModel
{
    /// <summary>⭐ CE-18110 — the rows of the family whose popup is OPEN this frame, each with its rectangle; empty
    /// when none is open. ⛔ Without these a walk cannot pick a member: the popup is a transient ImGui window that
    /// the host does not list.</summary>
    public IReadOnlyList<ToolStripRowViewModel> OpenRows { get; init; } = Array.Empty<ToolStripRowViewModel>();

    public JsonNode Dump() => PanelDump.Of(this);
}

/// <summary>⭐ One row of an OPEN family popup: its label, whether it is the chosen one, and its rectangle.</summary>
public sealed record ToolStripRowViewModel(string Owner, string Label, bool Chosen, float X, float Y, float X2, float Y2);

public abstract class ToolStripWindow : ManagedWindow
{
    private Vector2[] _positions = new Vector2[16];
    private float[] _widths = new float[16];

    protected ToolStripWindow(string id, string title, string perspective, WindowScope scope) : base(id, title, perspective, scope)
    {
        SelectEntry = new ToolStripEntry("##ts_select_" + id, new IconGlyph(Fdp.Presentation.Fonts.IconsFontAwesome6.ArrowPointer, new Vector4(0.92f, 0.92f, 0.95f, 1f)),
                                         "Select — no tool (stop the armed tool)") { OnClick = () => DisarmTool?.Invoke(), IsLit = () => !(AnyToolArmed?.Invoke() ?? false) };
    }

    /// <summary>
    /// ⭐ <c>CE-1977</c> — the way back to plain selection, set by the host: with it, the strip draws a SELECT (arrow) tile at its start — lit while no tool is
    /// armed, a click disarms — and a click on a LIT tool's icon turns that tool off. 🔒 User, 2026-11-18: "The new arrow icon on the very left of the toolbar
    /// is a great idea. Clicking the tool icon again to deactivate it is also approved." Null ⇒ neither (a host with no tools).
    /// </summary>
    public Action? DisarmTool { get; set; }

    /// <summary>⭐ CE-1977 — is any tool armed now (the Select tile is lit when not)?</summary>
    public Func<bool>? AnyToolArmed { get; set; }

    /// <summary>⭐ CE-1977 — the Select tile (drawn first when <see cref="DisarmTool"/> is set).</summary>
    public ToolStripEntry SelectEntry { get; }

    private bool _wasOpen;

    /// <summary>Marks the strip open this frame (the hook runs on every frame the window is open, collapsed or not).</summary>
    protected sealed override void BeforeBegin()
    {
        _wasOpen = true;
        DefaultPlace();
    }

    /// <summary>
    /// ⭐ CE-6592 (walking M1 / T15 / T30) — a strip with NO saved place opens as one row over the MAP's top-left, never at ImGui's default corner, which is over the
    /// ORBAT tree (it covered the tree's rows). <c>FirstUseEver</c>: a place the user (or a shipped layout) gave it is kept.
    /// </summary>
    private void DefaultPlace()
    {
        if (OpenMapArea.Current is not { } map) return;
        var entries = Entries;
        float scale = Gui.GetFontSize() / 14f;
        var style = Gui.GetStyle();
        float tile = TileWidth * scale, split = tile + Fdp.Presentation.Icons.SplitArrow.BarGap + Fdp.Presentation.Icons.SplitArrow.BarWidthNow;
        float width = 2f * style.WindowPadding.X;
        if (DisarmTool is not null) width += tile + style.ItemSpacing.X;
        for (int i = 0; i < entries.Count; i++) width += (entries[i].Family is { Count: > 0 } ? split : tile) + style.ItemSpacing.X;
        width = MathF.Min(width, map.W - 2f * Inset);
        float height = Gui.GetFrameHeight() + TileHeight * scale + 2f * style.WindowPadding.Y + style.ItemSpacing.Y;
        Gui.SetNextWindowPos(new Vector2(map.X + Inset, map.Y + Inset), ImGuiCond.FirstUseEver);
        Gui.SetNextWindowSize(new Vector2(width, height), ImGuiCond.FirstUseEver);
    }

    private const float Inset = 8f;

    /// <summary>
    /// ⭐ CE-6643 (ui; found walking tutorial T32) — CLOSING A STRIP STOPS ITS ARMED TOOL. 📌 A terrain tool armed from the Terrain strip stayed armed after the strip
    /// was closed — nothing showed it, Esc only cancels the shape in progress (the tools are sticky, TE-19), and a placement from the Add Entity picker silently fed it
    /// points. ⇒ on the frame the strip goes from open to closed, an armed tool is disarmed through the ONE disarm (<see cref="DisarmTool"/>).
    /// </summary>
    protected sealed override void OnRenderWhileClosed()
    {
        if (!_wasOpen) return;
        _wasOpen = false;
        if (AnyToolArmed?.Invoke() == true) DisarmTool?.Invoke();
    }

    /// <summary>The icons, in order. Read every frame — return a stable list.</summary>
    protected abstract IReadOnlyList<ToolStripEntry> Entries { get; }

    /// <summary>The orientation chosen on the last drawn frame (for tests and hosts).</summary>
    public ToolStripOrientation LastOrientation { get; private set; }

    protected override void DrawClientArea()
    {
        var entries = Entries;
        int lead = DisarmTool is not null ? 1 : 0;   // ⭐ CE-1977 — the Select tile first
        int count = entries.Count + lead;
        if (count > _positions.Length) _positions = new Vector2[Math.Max(count, _positions.Length * 2)];
        if (count > _widths.Length) _widths = new float[_positions.Length];
        float scale = Gui.GetFontSize() / 14f;   // ⭐ the tile is the mockup's 30 × 26 px at the default font size
        var tile = new Vector2(TileWidth * scale, TileHeight * scale);
        float spacing = Gui.GetStyle().ItemSpacing.X;
        float split = tile.X + Fdp.Presentation.Icons.SplitArrow.BarGap + Fdp.Presentation.Icons.SplitArrow.BarWidthNow;   // ⭐ CE-1965 — a dropdown is face + bar
        if (lead == 1) _widths[0] = tile.X;
        for (int i = 0; i < entries.Count; i++) _widths[lead + i] = entries[i].Family is { Count: > 0 } ? split : tile.X;
        LastOrientation = ToolStripLayout.Compute(count, tile, spacing, Gui.GetContentRegionAvail(), _positions, out _, _widths);
        var origin = Gui.GetCursorPos();
        _tiles.Clear();
        OpenFamilyRows.Clear();
        if (lead == 1) { Gui.SetCursorPos(origin + _positions[0]); DrawEntry(SelectEntry, tile, scale, null); Record(SelectEntry); }
        for (int i = 0; i < entries.Count; i++)
        {
            Gui.SetCursorPos(origin + _positions[lead + i]);
            DrawEntry(entries[i], tile, scale, DisarmTool);
            Record(entries[i]);
        }
        Publish();
    }

    private readonly List<ToolStripTileViewModel> _tiles = new();

    /// <summary>⭐ CE-18110 — remembers the tile just drawn: its label, whether it is lit, and its rectangle.</summary>
    private void Record(ToolStripEntry e)
    {
        var min = Gui.GetItemRectMin();
        var max = Gui.GetItemRectMax();
        var members = Array.Empty<string>();
        if (e.Family is { Count: > 0 } fam)
        {
            var list = new string[fam.Count];
            for (int i = 0; i < fam.Count; i++) list[i] = fam[i].Label;
            members = list;
        }
        _tiles.Add(new ToolStripTileViewModel(e.Id, e.Tooltip, e.IsLit?.Invoke() ?? false,
            e.Family is { Count: > 0 }, min.X, min.Y, max.X, max.Y)
        {
            Members = members,
            BarX = e.LastBar.Min.X, BarY = e.LastBar.Min.Y, BarX2 = e.LastBar.Max.X, BarY2 = e.LastBar.Max.Y,
        });
    }

    /// <summary>⭐ CE-18110 — the strip's model, published every frame it draws.</summary>
    private void Publish()
    {
        PanelSnapshot.DeclareInstrumented(Id);
        if (!PanelSnapshot.CaptureEnabled) return;
        PanelSnapshot.Register(new ToolStripPanelViewModel(
            Id, "tool-strip", Title, AnyToolArmed?.Invoke() ?? false,
            LastOrientation.ToString(), _tiles.ToArray())
        {
            OpenRows = Rows(),
        });
    }

    private static ToolStripRowViewModel[] Rows()
    {
        if (OpenFamilyRows.Count == 0) return Array.Empty<ToolStripRowViewModel>();
        var rows = new ToolStripRowViewModel[OpenFamilyRows.Count];
        for (int i = 0; i < OpenFamilyRows.Count; i++)
        {
            var (owner, label, chosen, min, max) = OpenFamilyRows[i];
            rows[i] = new ToolStripRowViewModel(owner, label, chosen, min.X, min.Y, max.X, max.Y);
        }
        return rows;
    }

    /// <summary>The pin does not fit beside a narrow strip's title.</summary>
    protected override bool ShowPinButton => false;

    /// <summary>⭐ The tile of the mockup's <c>glyph_toggle</c> (docs/UX/terrain-editor.svg panel A, scripts/mockup_kit.py): 30 × 26 at the default font size.</summary>
    internal const float TileWidth = 30f, TileHeight = 26f, GlyphPx = 15f;

    private static readonly Vector4 Neutral = Rgb(0x1C, 0x1C, 0x22), NeutralLit = Rgb(0x34, 0x34, 0x3E), Border = Rgb(0x2E, 0x2E, 0x36), BorderLit = Rgb(0xC8, 0xC8, 0xD4);
    private static Vector4 Rgb(int r, int g, int b) => new(r / 255f, g / 255f, b / 255f, 1f);

    /// <summary>
    /// One framed tile like <c>glyph_toggle</c>: the neutral fill and a dim border, the glyph in its own colour at 65 % — LIT is the lighter fill, a 1.4 px light border and the glyph at full strength. A dropdown's ▾ is the shared bar beside it (<see cref="Fdp.Presentation.Icons.SplitArrow.Bar"/>, CE-1965).
    /// Returns true on a click. Allocates nothing.
    /// </summary>
    private static bool Tile(string id, in IconGlyph glyph, bool lit, string tooltip, Vector2 size, float scale)
    {
        var pos = Gui.GetCursorScreenPos();
        bool clicked = Gui.InvisibleButton(id, size);
        bool hovered = Gui.IsItemHovered();
        var dl = Gui.GetWindowDrawList();
        float rounding = 4f * scale;
        dl.AddRectFilled(pos, pos + size, Gui.GetColorU32(lit ? NeutralLit : Neutral), rounding);
        dl.AddRect(pos, pos + size, Gui.GetColorU32(lit ? BorderLit : Border), rounding, ImDrawFlags.None, lit ? 1.4f * scale : 1f);
        var c = glyph.Color; if (!lit) c.W *= 0.65f;
        float px = GlyphPx * scale;
        float gw = Gui.CalcTextSize(glyph.Glyph).X * (px / Gui.GetFontSize());
        dl.AddText(Gui.GetFont(), px, new Vector2(pos.X + (size.X - gw) * 0.5f, pos.Y + (size.Y - px) * 0.5f), Gui.GetColorU32(c), glyph.Glyph);
        IconButtonChrome.DrawHoverFrame(dl, pos, size, hovered);
        if (hovered && tooltip.Length > 0) Gui.SetTooltip(tooltip);
        return clicked;
    }

    /// <summary>⭐ CE-18110 — the rows of an OPEN family, as the frame drew them, so a walk clicks a published rect
    /// instead of driving a transient ImGui popup (the recipe that beat the combo on the Home runway view).</summary>
    internal static readonly List<(string Owner, string Label, bool Chosen, Vector2 Min, Vector2 Max)> OpenFamilyRows = new();

    private static void DrawEntry(ToolStripEntry e, Vector2 tile, float scale, Action? disarm)
    {
        bool lit = e.IsLit?.Invoke() ?? false;
        if (e.Family is { Count: > 0 } fam)
        {
            int sel = Math.Clamp(e.Selected, 0, fam.Count - 1);
            // ⭐ CE-1965 — a SPLIT button, the SAME as the main toolbar's: the square face runs the member chosen last; the narrow ▾ bar beside it (or a
            //   right-click on the face) opens the members — two hit zones, each lit on its own hover (SplitArrow.Bar)
            if (Tile(e.Id, fam[sel].Glyph, lit, fam[sel].Tooltip, tile, scale)) FaceClicked(e, lit, disarm);
            bool open = Fdp.Presentation.Icons.SplitArrow.Begin(e.BarId, e.MenuId, "Choose…");   // the ONE split arrow (the main toolbar's too)
            e.LastFace = Fdp.Presentation.Icons.SplitArrow.LastFace;
            e.LastBar = Fdp.Presentation.Icons.SplitArrow.LastBar;
            if (open)
            {
                // ⭐ a VERTICAL list: each row the member's glyph in its own colour, its label, a ✓ on the chosen one; each row has its own id scope (no clash with the face)
                for (int i = 0; i < fam.Count; i++)
                {
                    if (fam[i].SeparatorBefore) Gui.Separator();
                    Gui.PushID(i);
                    Gui.TextColored(fam[i].Glyph.Color, fam[i].Glyph.Glyph);
                    Gui.SameLine();
                    bool picked = Gui.MenuItem(fam[i].Label, null, i == sel);
                    OpenFamilyRows.Add((e.Tooltip, fam[i].Label, i == sel, Gui.GetItemRectMin(), Gui.GetItemRectMax()));
                    if (Gui.IsItemHovered() && fam[i].Tooltip.Length > 0) Gui.SetTooltip(fam[i].Tooltip);
                    Gui.PopID();
                    if (picked) e.Pick(i);
                }
                Gui.EndPopup();
            }
        }
        else if (Tile(e.Id, e.Glyph, lit, e.Tooltip, tile, scale)) FaceClicked(e, lit, disarm);
    }

    /// <summary>
    /// ⭐ <c>CE-1977</c> — a click on an entry's icon: a LIT tool's icon turns the tool off (<paramref name="disarm"/>, when the host gave one — never the Select
    /// tile, whose own click is the disarm); otherwise a dropdown runs the member chosen last and a plain entry its action.
    /// </summary>
    public static void FaceClicked(ToolStripEntry e, bool lit, Action? disarm)
    {
        if (lit && disarm is not null) { disarm(); return; }
        if (e.Family is { Count: > 0 } fam) e.Pick(Math.Clamp(e.Selected, 0, fam.Count - 1));
        else e.OnClick?.Invoke();
    }
}
