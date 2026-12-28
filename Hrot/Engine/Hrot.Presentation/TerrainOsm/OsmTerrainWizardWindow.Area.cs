using System;
using System.Numerics;
using Hrot.Terrain.Osm;
using ImGuiNET;
using static Hrot.UI.Common.TerrainOsm.OsmWizardStyle;

namespace Hrot.UI.Common.TerrainOsm;

/// <summary>
/// ⭐ CE-5517 (DESIGN_Terrain_From_OSM §15.1 / §15.6; mockup <c>docs/UX/terrain-osm-coarse-insets-visual.svg</c>) — ① Area: the map with the Area / Add inset tools and the
/// right panel (the area, the 1 m insets, the estimate). Coordinates are the mockup generator's, relative to the window; the window stays 600 high (the mockup's is 620).
/// </summary>
public sealed partial class OsmTerrainWizardWindow
{
    private const float AreaCanvasW = 800, AreaRightX = 822, AreaRightW = 368;
    private const int VisibleInsetRows = 5;
    private static readonly string[] CellNames = { "10 m", "20 m (recommended)", "50 m" };

    private Action? _areaOverlay;
    private OsmWizardModel? _areaModel;
    private float _areaScale = 1;

    /// <summary>The bytes the last Area step's drawing allocated (a rail: 0 in a steady frame, R-2084).</summary>
    public long AreaStepBytes { get; private set; }

    // the rects' keys, built once (no string per frame)
    private const int RowKeys = 64;
    private static readonly string[] RowKey = Keys("row:"), RowSwatchKey = Keys("row.swatch:"), RowNameKey = Keys("row.name:"), RowSizeKey = Keys("row.size:"),
        RowStatusKey = Keys("row.status:"), RowTrashKey = Keys("row.trash:"), RowMsgKey = Keys("row.msg:");
    private static readonly string[] EstKey = Keys("est:", 6), EstValueKey = Keys("est.value:", 6), EstGlyphKey = Keys("est.glyph:", 6);
    private static readonly string[] ChipKey = Keys("chip.text:");
    private static string[] Keys(string prefix, int n = RowKeys)
    {
        var k = new string[n];
        for (int i = 0; i < n; i++) k[i] = prefix + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return k;
    }

    private void AreaStep(OsmWizardModel m, float s)
    {
        long before = GC.GetAllocatedBytesForCurrentThread();
        _areaModel = m; _areaScale = s;
        _areaOverlay ??= () => { ToolButtons(_areaModel!, _areaScale); SearchOverlay(_areaModel!, _areaScale); };
        At(CanvasX, CanvasY, s);
        Map.Draw(m, _tiles, new Vector2(AreaCanvasW, CanvasH) * s, editBox: true, preview: null, s, _areaOverlay);
        Rects["canvas"] = (Map.CanvasMin, Map.CanvasMax);
        if (Map.MergePopup is { } popup) { Rects["popup"] = popup; Rects["merge"] = Map.MergeButton!.Value; }
        var d = Map.Display;
        d.Refresh(m);
        AreaPanel(m, d, s);
        InsetRows(m, d, s, out float noteY);
        EstimatePanel(d, s, noteY + 22);
        for (int i = 0; i < d.Boxes.Count && i < RowKeys; i++) Texts[ChipKey[i]] = d.Boxes[i].Chip;
        for (int i = 0; i < d.Estimate.Length; i++) Texts[EstKey[i]] = d.Estimate[i].Value;
        AreaStepBytes = GC.GetAllocatedBytesForCurrentThread() - before;
    }

    // ── the two map tools (§15.6) ─────────────────────────────────────────────────────────

    private void ToolButtons(OsmWizardModel m, float s)
    {
        ToolButton(m, AreaTool.Area, "##osm_tool_area", "tool:area", AREA_TOOL, "Area", ACC, 46, 63, s);
        ToolButton(m, AreaTool.Inset, "##osm_tool_inset", "tool:inset", PLUS, "Add inset", INSET, 115, 89, s);
    }

    private void ToolButton(OsmWizardModel m, AreaTool tool, string id, string key, string glyph, string label, Vector4 glyphColour, float x, float w, float s)
    {
        var min = Map.CanvasMin + new Vector2(x, 10) * s; var max = min + new Vector2(w, 24) * s;
        ImGui.SetCursorScreenPos(min);
        if (ImGui.InvisibleButton(id, max - min)) m.Tool = tool;
        bool sel = m.Tool == tool;
        var dl = ImGui.GetWindowDrawList();
        dl.AddRectFilled(min, max, ImGui.GetColorU32(sel ? BTNSEL : POPUP), 3 * s);
        dl.AddRect(min, max, ImGui.GetColorU32(sel ? ACC : BORDER), 3 * s);
        float size = 12 * s;
        dl.AddText(ImGui.GetFont(), size, new Vector2(min.X + 7 * s, min.Y + (max.Y - min.Y - size) * 0.5f), ImGui.GetColorU32(glyphColour), glyph);
        dl.AddText(ImGui.GetFont(), size, new Vector2(min.X + 24 * s, min.Y + (max.Y - min.Y - size) * 0.5f), ImGui.GetColorU32(TXT), label);
        Glyphs[key] = (glyph, glyphColour);
        Rects[key] = (min, max);
    }

    // ── the right panel ───────────────────────────────────────────────────────────────────

    /// <summary>The mockup's text at a baseline, in its own size (the mockup's lists are smaller than the app's 14 px).</summary>
    private static Vector2 SmallAt(float x, float baseline, float s, float px, Vector4 colour, string text, bool right = false)
    {
        var size = px * s;
        float k = size / ImGui.GetFontSize();
        var at = W(x, baseline, s) - new Vector2(0, Ascent() * k);
        var ext = ImGui.CalcTextSize(text) * k;
        if (right) at.X -= ext.X;
        ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), size, at, ImGui.GetColorU32(colour), text);
        return at + ext;
    }

    private void AreaPanel(OsmWizardModel m, OsmAreaDisplay d, float s)
    {
        float y = CanvasY;
        Separator("area", AreaRightX, y + 10, AreaRightX + AreaRightW, m.Insets.Count > 0 ? "Coarse area" : "Area", s);
        FieldRow("##ro_size", "field:size", y + 26, "Size", d.SizeValue, s);
        At(AreaRightX, y + 52, s); ImGui.AlignTextToFramePadding();
        ImGui.PushStyleColor(ImGuiCol.Text, TXT); ImGui.TextUnformatted("Cell"); ImGui.PopStyleColor();
        At(AreaRightX + 74, y + 52, s);
        if (m.Insets.Count > 0)
        {
            ImGui.SetNextItemWidth((AreaRightW - 84) * s);
            int cell = Array.IndexOf(OsmArea.OuterCells, m.OuterCellM);
            bool open = ImGui.BeginCombo("##osm_cell", cell >= 0 ? CellNames[cell] : "");
            Rects["field:cell"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            if (open)
            {
                for (int i = 0; i < OsmArea.OuterCells.Length; i++)
                    if (ImGui.Selectable(CellNames[i], i == cell)) m.SetOuterCell(OsmArea.OuterCells[i]);
                ImGui.EndCombo();
            }
        }
        else
        {
            ReadOnlyField("##ro_cell", "1 m — the whole area (no insets)", s);
            Rects["field:cell"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
        FieldRow("##ro_centre", "field:centre", y + 78, "Centre", d.CentreValue, s);
        if (d.AreaProblem.Length > 0)
        {
            var colour = d.AreaProblemStatus == OsmAreaDisplay.Status.Red ? RED : PEND;
            var dl = ImGui.GetWindowDrawList();
            dl.PushClipRect(W(AreaRightX, y + 98, s), W(AreaRightX + AreaRightW, y + 114, s), true);
            var end = SmallAt(AreaRightX, y + 110, s, 11, colour, d.AreaProblem);
            dl.PopClipRect();
            Rects["area.problem"] = (W(AreaRightX, y + 98, s), end);
        }
    }

    private void FieldRow(string id, string key, float y, string label, string value, float s)
    {
        At(AreaRightX, y, s); ImGui.AlignTextToFramePadding();
        ImGui.PushStyleColor(ImGuiCol.Text, TXT); ImGui.TextUnformatted(label); ImGui.PopStyleColor();
        At(AreaRightX + 74, y, s);
        ReadOnlyField(id, value, s);
        Rects[key] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
    }

    private static void ReadOnlyField(string id, string value, float s)
    {
        ImGui.SetNextItemWidth((AreaRightW - 84) * s);
        ImGui.BeginDisabled();
        string v = value;
        ImGui.InputText(id, ref v, 64, ImGuiInputTextFlags.ReadOnly);
        ImGui.EndDisabled();
    }

    private void InsetRows(OsmWizardModel m, OsmAreaDisplay d, float s, out float noteY)
    {
        float y = CanvasY;
        Separator("insets", AreaRightX, y + 116, AreaRightX + AreaRightW, "1 m insets", s);
        int n = m.Insets.Count, shown = Math.Min(n, VisibleInsetRows);
        float top = y + 116 + 18;
        int remove = -1;
        if (n > VisibleInsetRows)
        {
            At(AreaRightX - 2, top - 2, s);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
            ImGui.BeginChild("##osm_insets", new Vector2(AreaRightW + 14, VisibleInsetRows * 26) * s);
            var origin = ImGui.GetCursorScreenPos();
            for (int i = 0; i < n; i++) Row(m, d, i, origin + new Vector2(2, 2 + i * 26) * s, s, ref remove);
            ImGui.SetCursorScreenPos(origin + new Vector2(0, n * 26) * s);
            ImGui.Dummy(Vector2.Zero);
            ImGui.EndChild();
            ImGui.PopStyleVar();
        }
        else
            for (int i = 0; i < n; i++) Row(m, d, i, W(AreaRightX, top + i * 26, s), s, ref remove);
        if (remove >= 0) m.RemoveInset(remove);

        noteY = top + shown * 26 + 10;
        bool hard = m.BoxRefusal != null;
        string note = m.Box == null ? "Drag a box on the map, or search a place."
            : hard ? "Next is greyed until every red is fixed." : "Drag on the map with Add inset; ≥ 200 m between insets.";
        var end = SmallAt(AreaRightX, noteY, s, 11, NOTE, note);
        Rects["insets.note"] = (W(AreaRightX, noteY - 11, s), end);
    }

    /// <summary>One inset row at screen position <paramref name="at"/> (the mockup's <c>inset_rows</c>): swatch, name, size, status, trash.</summary>
    private void Row(OsmWizardModel m, OsmAreaDisplay d, int i, Vector2 at, float s, ref int remove)
    {
        d.Refresh(m);
        var box = d.Boxes[i + 1];
        var dl = ImGui.GetWindowDrawList();
        var rMin = at + new Vector2(-2, -2) * s; var rMax = at + new Vector2(AreaRightW + 2, 22) * s;
        ImGui.PushID(i);
        ImGui.SetCursorScreenPos(rMin);
        ImGui.SetNextItemAllowOverlap();
        if (ImGui.InvisibleButton("##row", rMax - rMin)) m.SelectedInset = i;
        if (box.Status == OsmAreaDisplay.Status.Red) dl.AddRectFilled(rMin, rMax, ImGui.GetColorU32(REDROW), 3 * s);
        else if (m.SelectedInset == i) dl.AddRectFilled(rMin, rMax, ImGui.GetColorU32(NEUTRALSEL), 3 * s);
        var sw0 = at + new Vector2(2, 5) * s; var sw1 = at + new Vector2(14, 17) * s;
        dl.AddRectFilled(sw0, sw1, ImGui.GetColorU32(INSET with { W = 0.25f }));
        dl.AddRect(sw0, sw1, ImGui.GetColorU32(INSET), 0, ImDrawFlags.None, 1.5f * s);

        // the name: an input that looks like text until it is edited
        ImGui.SetCursorScreenPos(at + new Vector2(18, 1) * s);
        ImGui.SetNextItemWidth(124 * s);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, Vector4.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(4 * s, (20 * s - ImGui.GetFontSize()) * 0.5f));
        string name = box.Name;
        if (ImGui.InputText("##name", ref name, 32)) m.RenameInset(i, name);
        ImGui.PopStyleVar(); ImGui.PopStyleColor();
        if (ImGui.IsItemActivated()) m.SelectedInset = i;
        var nMin = ImGui.GetItemRectMin(); var nMax = ImGui.GetItemRectMax();

        float ascent = Ascent(), font = ImGui.GetFontSize();
        float small = 11.5f * s, msgSize = 11 * s;
        float baseline = at.Y + 15 * s;
        var sizeAt = new Vector2(at.X + 150 * s, baseline - ascent * small / font);
        dl.AddText(ImGui.GetFont(), small, sizeAt, ImGui.GetColorU32(SUB), box.Size);
        var (glyph, colour) = StatusGlyph(box.Status);
        var gAt = new Vector2(at.X + 236 * s, at.Y + 5 * s);
        dl.AddText(ImGui.GetFont(), msgSize, gAt, ImGui.GetColorU32(colour), glyph);
        var mAt = new Vector2(at.X + 252 * s, baseline - ascent * msgSize / font);
        float msgRight = at.X + (AreaRightW - 20) * s;
        if (box.Message.Length > 0)
        {
            dl.PushClipRect(mAt, new Vector2(msgRight, mAt.Y + 16 * s), true);
            dl.AddText(ImGui.GetFont(), msgSize, mAt, ImGui.GetColorU32(box.Status == OsmAreaDisplay.Status.Ok ? NOTE : colour), box.Message);
            dl.PopClipRect();
            if (ImGui.IsMouseHoveringRect(mAt, new Vector2(msgRight, mAt.Y + 16 * s))) ImGui.SetTooltip(box.Tooltip);
        }
        var tAt = new Vector2(at.X + (AreaRightW - 14) * s, at.Y + 4 * s);
        ImGui.SetCursorScreenPos(tAt - new Vector2(2, 2) * s);
        if (ImGui.InvisibleButton("##trash", new Vector2(16, 18) * s)) remove = i;
        var tMin = ImGui.GetItemRectMin(); var tMax = ImGui.GetItemRectMax();
        dl.AddText(ImGui.GetFont(), 12 * s, tAt, ImGui.GetColorU32(ImGui.IsItemHovered() ? TXT : SUB), TRASH);
        ImGui.PopID();
        if (i < RowKeys)
        {
            Rects[RowKey[i]] = (rMin, rMax);
            Rects[RowSwatchKey[i]] = (sw0, sw1);
            Rects[RowNameKey[i]] = (nMin, nMax);
            Rects[RowSizeKey[i]] = (sizeAt, sizeAt + new Vector2(1, small));
            Rects[RowStatusKey[i]] = (gAt, gAt + new Vector2(msgSize, msgSize));
            Rects[RowMsgKey[i]] = (mAt, new Vector2(msgRight, mAt.Y + msgSize));
            Rects[RowTrashKey[i]] = (tMin, tMax);
            Glyphs[RowStatusKey[i]] = (glyph, colour);
            Glyphs[RowTrashKey[i]] = (TRASH, SUB);
        }
    }

    private static (string Glyph, Vector4 Colour) StatusGlyph(OsmAreaDisplay.Status st) => st switch
    {
        OsmAreaDisplay.Status.Ok => (CHECK, OK),
        OsmAreaDisplay.Status.Amber => (WARNING, PEND),
        OsmAreaDisplay.Status.Red => (XMARK, RED),
        _ => (CIRCLE, DIS),
    };

    private void EstimatePanel(OsmAreaDisplay d, float s, float y)
    {
        Separator("estimate", AreaRightX, y, AreaRightX + AreaRightW, "Estimate", s);
        var dl = ImGui.GetWindowDrawList();
        for (int i = 0; i < d.Estimate.Length; i++)
        {
            float yy = y + 20 + i * 22;
            var (label, value, status) = d.Estimate[i];
            var (glyph, colour) = StatusGlyph(status);
            dl.AddText(ImGui.GetFont(), 11 * s, W(AreaRightX, yy + 1, s), ImGui.GetColorU32(colour), glyph);
            Glyphs[EstGlyphKey[i]] = (glyph, colour);
            SmallAt(AreaRightX + 18, yy + 12, s, 11.5f, SUB, label);
            var end = SmallAt(AreaRightX + AreaRightW, yy + 12, s, 11.5f, TXT, value, right: true);
            Rects[EstKey[i]] = (W(AreaRightX, yy, s), W(AreaRightX + AreaRightW, yy + 16, s));
            Rects[EstValueKey[i]] = (new Vector2(end.X - 1, end.Y - 12 * s), end);
        }
        float note = y + 30 + d.Estimate.Length * 22;
        if (d.ContentNote.Length > 0)
        {
            dl.PushClipRect(W(AreaRightX, note - 11, s), W(AreaRightX + AreaRightW, note + 4, s), true);
            SmallAt(AreaRightX, note, s, 11, NOTE, d.ContentNote);
            dl.PopClipRect();
            note += 14;
        }
        var last = SmallAt(AreaRightX, note, s, 11, NOTE, "Recommended: ≤ 6 × 6 km per 1 m box, ≤ 40 × 40 km area.");
        Rects["estimate.note"] = (W(AreaRightX, note - 11, s), last);
    }
}
