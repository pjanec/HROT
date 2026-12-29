using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common.Components;
using Hrot.UI.Common.AddEntity;
using ImGuiNET;
using NodeEditor.Core.Widgets;

namespace Hrot.Editor.AiShared.Shell;

/// <summary>
/// ⭐⭐ <c>CE-4592</c> / <c>CE-4593</c> (P-5 part 2b, P-6; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md §9.16; mockup <c>docs/UX/ground-shaping-and-ditches.svg</c> C and D) — the <b>Ground</b> /
/// <b>Ditch</b> tab of Details for a placed ground shape: the Mode row (Level to Z · Raise by dZ · Lower by dZ · Crater greyed — V-14) or the Preset row (Ditch · Anti-tank ditch), the value
/// (label-first, <see cref="FormGrid"/>), the derived Skirt / Width / Bank slope, and the <b>Effect</b> section measured by the ONE <see cref="GroundEffect"/> (the grade, the area and change,
/// what is kept out, the draw order, the SUMO line; a ditch's cover, vehicles, infantry, the road stop). Edits are one undo step each (<see cref="GroundFeatureOps"/>).
/// ⭐ A Details view on the existing seam (<see cref="DetailsViewDescriptor"/>, beside the Block tab) — no parallel panel. The effect is rebuilt only when the shape changes (R-2084).
/// ⚠ Deviations from the mockup, said: Skirt, Width and Bank slope are READ-OUTS (derived — R-5026: no fields until the sibling component, V-27); the Seed row is not drawn (a shape's Seed is its draw order).
/// </summary>
public sealed class GroundFeatureDetailsView : IDetailsViewInstance
{
    private const string Form = "terrain.ground";
    /// <summary>The ground area's Mode row, as the mockup labels it.</summary>
    public static readonly (string Mode, string Name)[] Modes = { ("level", "Level to Z"), ("raise", "Raise by dZ"), ("lower", "Lower by dZ") };
    public static readonly (string Mode, string Name)[] Presets = { ("ditch", "Ditch"), ("at-ditch", "Anti-tank ditch"), ("foxhole", "Foxhole"), ("dugout", "Dugout") };   // ⭐ CE-13020 — the dugout joins the foxhole's row
    private static readonly string[] ButtonIds = { "Level to Z##m_level", "Raise by dZ##m_raise", "Lower by dZ##m_lower", "Ditch##m_ditch", "Anti-tank ditch##m_at-ditch", "Foxhole##m_foxhole", "Dugout##m_dugout" };
    private static readonly string[] RectIds = { "mode:Level to Z", "mode:Raise by dZ", "mode:Lower by dZ", "mode:Ditch", "mode:Anti-tank ditch", "mode:Foxhole", "mode:Dugout" };

    /// <summary>⭐ CE-3715 — which form a Ground template gets: the shaping <see cref="Modes"/> (a ground patch), the earthwork <see cref="Presets"/> row (a ditch, an anti-tank ditch, a foxhole, a dugout), or the read-only
    /// <see cref="FormShape.Underground"/> one (a buried room, a tunnel, a post: ⛔ never a ditch, level, raise or lower button).</summary>
    public enum FormShape { Modes, Presets, Underground }

    /// <summary>The form of <paramref name="template"/> — ONE table the view and its rail read.</summary>
    public static FormShape ShapeOf(string template)
        => IsUnderground(template) ? FormShape.Underground : template == DitchPresets.Dugout || DitchPresets.Of(template) is not null ? FormShape.Presets : FormShape.Modes;

    /// <summary>A buried kind: a side dugout, a tunnel, an underground post (either), a buried room, the underground garage.</summary>
    public static bool IsUnderground(string template)
        => template is DitchPresets.SideDugout or DitchPresets.BuriedRoom or FeatureExpander.UndergroundPostTemplate or FeatureExpander.UndergroundPostZigzag
                    or FeatureExpander.UndergroundGarageTemplate   // ⭐ CE-13303
                    or DitchPresets.Bunker   // ⭐ CE-6588 (the M1 walk) — a bunker sunk to the boards: it fell through to the shaping form (Level / Raise / Lower, "area 0 m²")
           || template.StartsWith(FeatureExpander.TunnelPrefix, StringComparison.Ordinal);

    /// <summary>A kind placed by ONE click and a heading (not a line): a foxhole, a dugout and every buried kind but a tunnel.</summary>
    public static bool IsPointKind(string template) => template is "foxhole" or DitchPresets.Dugout || (IsUnderground(template) && !template.StartsWith(FeatureExpander.TunnelPrefix, StringComparison.Ordinal));
    private static readonly string[] EffectIds = { "effect:0", "effect:1", "effect:2", "effect:3", "effect:4", "effect:5", "effect:6" };
    /// <summary>⭐ CE-13303 — the garage deck's storey height (its template's).</summary>
    public const float GarageDeckHeight = 3f;
    public const string CraterNote = "a crater is a crater RECORD, not a ground shape — later (V-14)";

    private readonly Func<EntityRepository?> _world;
    private readonly Func<TerrainGhostContext?> _context;
    private Entity _entity = Entity.Null;
    private ulong _key; private TerrainGhostContext? _keyCtx;
    private GroundEffect _fx = GroundEffect.None;
    private readonly List<(string Glyph, string Text, string? Sub, bool Warn)> _effect = new();
    private float _value;
    private readonly List<(string Label, string Value, string Note)> _readOuts = new();

    /// <summary>The screen rectangles of what the last <see cref="Draw"/> placed (<c>mode:&lt;name&gt;</c>, <c>value</c>, <c>effect:&lt;i&gt;</c>) — the frame rail's measure.</summary>
    public Dictionary<string, (Vector2 Min, Vector2 Max)> Rects { get; } = new();
    /// <summary>The Effect rows as last drawn (glyph key, text) — what a rail compares with the mockup's words.</summary>
    public IReadOnlyList<(string Glyph, string Text, string? Sub, bool Warn)> Effect => _effect;

    public GroundFeatureDetailsView(Func<EntityRepository?> world, Func<TerrainGhostContext?> context)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>The shape's drawn points (terrain-local): its position + its <see cref="EditablePolyline"/> (relative); a foxhole has none.</summary>
    public static Vector2[] PointsOf(EntityRepository world, Entity e)
    {
        if (!world.HasComponent<SimTransform>(e)) return Array.Empty<Vector2>();
        var at = world.GetComponentRO<SimTransform>(e).Position;
        if (!world.HasManagedComponent<EditablePolyline>(e) || ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<EditablePolyline>(e) is not { } poly) return Array.Empty<Vector2>();
        var pts = new Vector2[poly.Points.Count];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(at.X, at.Y) + poly.Points[i];
        return pts;
    }

    private Vector3 _ptsAt = new(float.NaN); private int _ptsVersion = -1; private Entity _ptsOf = Entity.Null; private Vector2[] _pts = Array.Empty<Vector2>();

    /// <summary>The points, rebuilt only when the shape moved or its outline changed (the polyline's <c>Version</c>) — not per frame (R-2084).</summary>
    private Vector2[] CachedPoints(EntityRepository world, Entity e)
    {
        var at = world.HasComponent<SimTransform>(e) ? world.GetComponentRO<SimTransform>(e).Position : default;
        int version = world.HasManagedComponent<EditablePolyline>(e) && ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<EditablePolyline>(e) is { } poly ? poly.Version : -2;
        if (e != _ptsOf || at != _ptsAt || version != _ptsVersion) { _ptsOf = e; _ptsAt = at; _ptsVersion = version; _pts = PointsOf(world, e); }
        return _pts;
    }

    public void Draw(DetailsContext context, string idScope)
    {
        if (context.Entities is not { Count: 1 } || _world() is not { } world) return;
        var e = context.Entities[0];
        if (!GroundFeatureOps.IsGround(world, e)) { ImGui.TextDisabled("Select one ground shape."); return; }
        var f = world.GetComponentRO<TerrainFeature>(e);
        string mode = f.Template.ToString() ?? "raise";
        var shape = ShapeOf(mode);
        bool ditch = shape == FormShape.Presets;   // the Preset row (a dugout has no DitchPresets entry: it is the foxhole's click)
        if (e != _entity || !ImGui.IsAnyItemActive()) _value = DitchPresets.Of(mode) is { } preset && f.Pad == 0f ? preset.Depth : mode == DitchPresets.BuriedRoom && f.Pad == 0f ? DitchPresets.BuriedDepth : f.Pad;
        _entity = e;
        Rects.Clear();
        ImGui.PushID(idScope); ImGui.PushID("ground");
        if (shape == FormShape.Underground) { DrawUnderground(world, e, f, mode); ImGui.PopID(); ImGui.PopID(); return; }

        var ctx = _context();
        var pts = CachedPoints(world, e);
        Refresh(world, e, f, mode, pts, ctx);

        // the Mode / Preset row — one row of buttons, the current one selected
        FormGrid.BeginField(Form, ditch ? "Preset" : "Mode");
        var row = ditch ? Presets : Modes;
        bool foxhole = IsPointKind(mode);   // a foxhole and a dugout are a click
        for (int i = 0; i < row.Length; i++)
        {
            var (m, name) = row[i];
            if (i > 0) ImGui.SameLine();
            bool sel = m == mode;
            bool enabled = ditch ? (foxhole ? IsPointKind(m) : !IsPointKind(m)) : true;   // a foxhole / dugout is a click, a ditch a line: neither turns into the other
            ImGui.BeginDisabled(!enabled);
            if (sel) ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetStyle().Colors[(int)ImGuiCol.ButtonActive]);
            if (ImGui.Button(ButtonIds[(ditch ? 3 : 0) + i]) && !sel) GroundFeatureOps.SetMode(world, e, m, DefaultValue(m, world, e, ctx));
            if (sel) ImGui.PopStyleColor();
            ImGui.EndDisabled();
            Rects[RectIds[(ditch ? 3 : 0) + i]] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
        if (!ditch)
        {
            ImGui.SameLine();
            ImGui.BeginDisabled(true); ImGui.Button("Crater##m_crater"); ImGui.EndDisabled();
            Rects["mode:Crater"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ImGui.SetTooltip(CraterNote);
        }
        FormGrid.EndField();

        // the value
        string label = mode switch { "raise" => "Raise by", "lower" => "Lower by", "level" => "Level to", _ => "Depth" };
        FormGrid.BeginField(Form, label);
        if (mode == DitchPresets.Dugout && ImGui.IsItemHovered()) ImGui.SetTooltip("The hole's depth; the thin roof is laid on the natural ground.");
        ImGui.SetNextItemWidth(90f * ImGui.GetFontSize() / 14f);
        ImGui.InputFloat("##value", ref _value, 0f, 0f, "%.1f m");
        if (ImGui.IsItemDeactivatedAfterEdit()) GroundFeatureOps.SetValue(world, e, _value);
        Rects["value"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();

        if (Hrot.Map.Common.Components.PointEarthwork.Is(world, e)) HeadingRow(world, e, f);   // ⭐ CE-6591 TE-20 ④ — a foxhole's / dugout's open end

        // the derived read-outs (R-5026), built in Refresh
        for (int i = 0; i < _readOuts.Count; i++) ReadOut(_readOuts[i].Label, _readOuts[i].Value, _readOuts[i].Note);

        ImGui.SeparatorText("Effect");
        for (int i = 0; i < _effect.Count; i++)
        {
            var (g, t, sub, warn) = _effect[i];
            var icon = Icons.Get(g);
            ImGui.TextColored(icon.Color, icon.Glyph); ImGui.SameLine();
            if (warn) ImGui.TextColored(IconPalette.Warning, t); else ImGui.TextUnformatted(t);
            if (i < EffectIds.Length) Rects[EffectIds[i]] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            if (sub != null) { ImGui.Indent(ImGui.GetFontSize() * 1.4f); ImGui.TextDisabled(sub); ImGui.Unindent(ImGui.GetFontSize() * 1.4f); }
        }
        ImGui.PopID(); ImGui.PopID();
    }

    /// <summary>⭐ CE-3715 — the read-only form of a buried kind: what it is, its heading, its size, the earth over it and the way in; a buried room's depth is the one editable row. No Mode / Preset buttons.</summary>
    private void DrawUnderground(EntityRepository world, Entity e, in TerrainFeature f, string mode)
    {
        RefreshRefusal(world, e, f, mode);
        var (what, size, wayIn) = UndergroundFacts(mode);
        ReadOut("Kind", what, "");
        if (Hrot.Map.Common.Components.PointEarthwork.Is(world, e)) HeadingRow(world, e, f);   // ⭐ CE-6591 TE-20 ④ — typed, not read-only
        ReadOut("Size", size, "");
        ReadOut("Earth", EarthOf(mode), "");   // ⭐ CE-6592 — the bunker's own roof, not the buried kinds' cover
        if (Refusal is { } why)   // ⭐ CE-6568 — the expander's refusal, shown here (the feature stays unbaked)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, IconPalette.Red);
            ImGui.TextWrapped("not placed: " + why);
            ImGui.PopStyleColor();
            Rects["refusal"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
        ReadOut("Way in", wayIn, "");
        if (mode == DitchPresets.BuriedRoom)
        {
            FormGrid.BeginField(Form, "Floor depth");
            ImGui.SetNextItemWidth(90f * ImGui.GetFontSize() / 14f);
            ImGui.InputFloat("##value", ref _value, 0f, 0f, "%.1f m");
            if (ImGui.IsItemDeactivatedAfterEdit()) GroundFeatureOps.SetValue(world, e, _value);
            Rects["value"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            FormGrid.EndField();
        }
    }

    private float _heading, _headingSeen = float.NaN; private Entity _headingOf;

    /// <summary>
    /// ⭐ CE-6591 (DESIGN_Terrain_Editor_UX §5a TE-20 ④) — a placed point earthwork's HEADING, typed: shown as a bearing (0 = north, clockwise — what a person reads off a map, as this row
    /// showed it before) and written through <see cref="GroundFeatureOps.SetHeading"/> (the feature's counter-clockwise heading and the transform, ONE undo step) — the op the Rotate gizmo's release calls.
    /// </summary>
    private void HeadingRow(EntityRepository world, Entity e, in TerrainFeature f)
    {
        float bearing = BearingOf(f.HeadingDeg);
        // ⭐ CE-6594 — reload the field only when the entity or the STORED heading changes (a turn by the gizmo, an undo). 📐 Measured live: reloading whenever no item was active
        //   reset the typed value on the very frame ImGui reports the commit (Enter ⇒ the item is no longer active), so every typed heading committed the old one — a no-op
        if (e != _headingOf || bearing != _headingSeen) { _heading = bearing; _headingSeen = bearing; }
        _headingOf = e;
        FormGrid.BeginField(Form, "Heading");
        ImGui.SetNextItemWidth(90f * ImGui.GetFontSize() / 14f);
        ImGui.InputFloat("##heading", ref _heading, 0f, 0f, "%.0f°");
        if (ImGui.IsItemDeactivatedAfterEdit()) GroundFeatureOps.SetHeading(world, e, HeadingOfBearing(_heading));
        Rects["heading"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.SameLine(); ImGui.TextDisabled("its door / open end · 0 = north, clockwise");
        FormGrid.EndField();
    }

    /// <summary>The feature's heading (counter-clockwise from north) as a bearing (clockwise from north), rounded to a degree, in [0, 360).</summary>
    public static float BearingOf(float headingDeg) { float b = MathF.Round((360f - headingDeg) % 360f); return b >= 360f ? 0f : b < 0f ? b + 360f : b; }
    /// <summary>A typed bearing as the feature's heading (the inverse of <see cref="BearingOf"/>).</summary>
    public static float HeadingOfBearing(float bearing) => ((360f - bearing) % 360f + 360f) % 360f;

    private ulong _refusalKey; private TerrainGhostContext? _refusalCtx; private bool _refusalKnown;

    /// <summary>⭐ CE-6568 — why the expander would refuse the shown buried feature (too little earth), or null.</summary>
    public string? Refusal { get; private set; }

    /// <summary>Asks the expander again only when the feature or the terrain changed (R-2084).</summary>
    private void RefreshRefusal(EntityRepository world, Entity e, in TerrainFeature f, string mode)
    {
        var ctx = _context();
        var at = world.HasComponent<SimTransform>(e) ? world.GetComponentRO<SimTransform>(e).Position : default;
        var pts = CachedPoints(world, e);
        ulong key = GroundEffect.KeyOf(mode, f.Pad, pts) ^ ((ulong)(uint)e.Index << 32) ^ (ulong)(uint)BitConverter.SingleToInt32Bits(at.X) * 31UL
                    ^ (ulong)(uint)BitConverter.SingleToInt32Bits(at.Y) * 131UL ^ (ulong)(uint)BitConverter.SingleToInt32Bits(f.HeadingDeg) * 1031UL;
        if (_refusalKnown && key == _refusalKey && ReferenceEquals(ctx, _refusalCtx)) return;
        _refusalKnown = true; _refusalKey = key; _refusalCtx = ctx;
        Refusal = null;
        if (ctx is null) return;
        try
        {
            var parts = OverlayExpansion.Feature(new OverlayExpansion.FeatureSpec("details", f.Kind, mode, f.HeadingDeg, f.Pad, f.Seed, new Vector2(at.X, at.Y), pts, ""), ctx.Base, ctx.Assets, ctx.RecipeRoots);
            Refusal = BuriedRefusal.Of(parts, ctx.Base, ctx.Assets) is { } why ? System.Text.RegularExpressions.Regex.Replace(why, " of 'details[^']*'", "") : null;   // the scratch label is nobody's
        }
        catch (Exception ex) when (ex is ArgumentException or System.IO.IOException) { Refusal = ex.Message; }
    }

    /// <summary>What a buried kind is, its size and its way in — read off the backend's constants (never copied numbers).</summary>
    public static (string What, string Size, string WayIn) UndergroundFacts(string mode) => mode switch
    {
        DitchPresets.SideDugout => ("Side dugout", $"{FeatureExpander.DugoutRoomLength:0.#} × {FeatureExpander.DugoutRoomWidth:0.#} m room", "the trench boards, down a stepped passage"),
        DitchPresets.BuriedRoom => ("Buried room", $"{FeatureExpander.DugoutRoomLength:0.#} × {FeatureExpander.DugoutRoomWidth:0.#} m room", "a board approach out of its north-wall door"),
        FeatureExpander.UndergroundPostTemplate => ("Underground post", "two buried storeys, two rooms each", "a stair hut on the surface toward the heading"),
        DitchPresets.Bunker => ("Bunker", $"one log-earth room under a {DitchPresets.BunkerRoofThickness:0.0} m roof, its floor at the trench's boards", "its door toward the heading"),
        FeatureExpander.UndergroundPostZigzag => ("Underground post (zigzag)", "two buried storeys, a two-flight shaft", "a stair hut on the surface toward the heading"),
        FeatureExpander.UndergroundGarageTemplate => ("Underground garage", $"20 × 30 m deck, floor {GarageDeckHeight + 1f:0.#} m down",   // the deck is assets/buildings/underground-garage.building.json (railed)
                                                      $"a {FeatureExpander.GarageRampWidth:0.#} m vehicle ramp at {FeatureExpander.GarageRampSlopeDeg:0.#}° toward the heading"),
        FeatureExpander.TunnelPrefix + "vehicle" => ("Vehicle tunnel", $"{FeatureExpander.VehicleTunnelWidth:0.#} × {FeatureExpander.VehicleTunnelHeight:0.#} m clear", "open ends where it meets air"),
        _ => ("Infantry tunnel", $"{FeatureExpander.InfantryTunnelWidth:0.#} × 2.1 m clear", "open ends where it meets air"),
    };

    /// <summary>⭐ CE-6592 (found walking tutorial M1) — the Earth row by kind: a bunker sits at the trench's boards under its own log-earth roof (its Size row says so); the buried kinds lie under ≥ 1 m of earth.
    /// 📐 Before, every underground kind read "under ≥ 1 m of earth" — on a bunker it contradicted its own 0.7 m roof.</summary>
    public static string EarthOf(string mode) => mode == DitchPresets.Bunker
        ? $"its {DitchPresets.BunkerRoofThickness:0.0} m log-earth roof, at the surface"
        : "under ≥ 1 m of earth";

    private static void ReadOut(string label, string value, string note)
    {
        FormGrid.BeginField(Form, label);
        ImGui.TextUnformatted(value); ImGui.SameLine(); ImGui.TextDisabled(note);
        FormGrid.EndField();
    }

    /// <summary>The value a mode switch sets: raise 2 m, lower 1 m, level the base ground at the shape's position, a ditch preset 0 (= its own depth).</summary>
    private static float DefaultValue(string mode, EntityRepository world, Entity e, TerrainGhostContext? ctx) => mode switch
    {
        "raise" => TerrainBirth.DefaultRaise,
        "lower" => TerrainBirth.DefaultLower,
        "level" => world.HasComponent<SimTransform>(e) && ctx?.Base is { } b && b.InsetAt(world.GetComponentRO<SimTransform>(e).Position.X, world.GetComponentRO<SimTransform>(e).Position.Y)?.Height is { } g   // ⭐ CE-5094 — the inset under it
            ? MathF.Round(g.Sample(world.GetComponentRO<SimTransform>(e).Position.X, world.GetComponentRO<SimTransform>(e).Position.Y) * 10f) / 10f : 0f,
        _ => 0f,
    };

    /// <summary>Rebuilds the effect and its rows when the shape (mode, value, points, position) or the base changed — a user action, never per frame.</summary>
    private void Refresh(EntityRepository world, Entity e, in TerrainFeature f, string mode, Vector2[] pts, TerrainGhostContext? ctx)
    {
        ulong key = GroundEffect.KeyOf(mode, f.Pad, pts) ^ ((ulong)(uint)e.Index << 32) ^ f.Seed;
        if (key == _key && ReferenceEquals(ctx, _keyCtx) && _effect.Count > 0) return;
        _key = key; _keyCtx = ctx;
        bool ditch = DitchPresets.Of(mode) is not null || mode == DitchPresets.Dugout;
        try { _fx = ctx is null || pts.Length < 2 ? GroundEffect.None : GroundEffect.Of(ctx.Base, ctx.Roads, ctx.Assets, mode, f.Pad, pts); }
        catch (ArgumentException) { _fx = GroundEffect.None; }
        _effect.Clear(); _readOuts.Clear();
        if (ditch)
        {
            var p = DitchPresets.Of(mode == DitchPresets.Dugout ? "foxhole" : mode)!.Value;   // a dugout is the foxhole's V (CE-13036 VT-6)
            float depth = f.Pad > 0f ? f.Pad : p.Depth, bank = 0.6f * depth + 0.3f;
            _readOuts.Add(("Width", mode is "foxhole" or DitchPresets.Dugout ? $"{p.Width:0.0} × {DitchPresets.FoxholeLength:0.0} m" : $"{p.Width:0.0} m", "the preset's"));
            _readOuts.Add(("Bank slope", $"{MathF.Atan2(depth, bank) * 180f / MathF.PI:0}°", "walls ≤ 60°: infantry climb"));
        }
        else _readOuts.Add(("Skirt", mode == "level" ? "≥ 4 m" : $"{MathF.Max(GroundPatches.MinSkirt, GroundPatches.SkirtPerMetreOfCut * MathF.Abs(f.Pad)):0.#} m", "the blend to natural ground"));
        var (older, newer, olderName) = Overlaps(world, e, f.Seed, pts);
        if (ditch) DitchRows(mode, f, pts, older, newer); else GroundRows(mode, f, older, newer, olderName);
    }

    private void GroundRows(string mode, in TerrainFeature f, int older, int newer, string? olderName)
    {
        var fx = _fx;
        if (ReferenceEquals(fx, GroundEffect.None)) _effect.Add(("form/info", "no terrain to measure on", null, false));
        else if (fx.RoadsKept == 0) _effect.Add(("form/info", "no road reached", null, false));
        else _effect.Add(("form/warning", fx.OverGrade ? $"steepest road grade {fx.RoadGrade * 100f:0} % — over 15 %" : $"steepest road grade {fx.RoadGrade * 100f:0} %", null, fx.OverGrade));
        string did = mode switch { "level" => $"levelled to {f.Pad:0.0} m", "lower" => $"lowered {f.Pad:0.0} m", _ => $"raised {f.Pad:0.0} m" };
        _effect.Add(("earth/mound", $"area {TerrainDrawPanel.Hectares(fx.Area)} · {did}", null, false));
        _effect.Add(("earth/kept", $"kept out: {Count(fx.HousesKept, "house")} + skirt · {Count(fx.RoadsKept, "road corridor")}", null, false));
        _effect.Add(("earth/layers", DrawOrderText(older, newer, olderName), null, false));
        _effect.Add(("terrain/roads", "SUMO net re-elevated at save (our roads follow now)", null, false));
    }

    private void DitchRows(string mode, in TerrainFeature f, Vector2[] pts, int older, int newer)
    {
        bool dugout = mode == DitchPresets.Dugout;
        if (dugout) mode = "foxhole";   // the dugout's hole IS the foxhole's; its roof is one more row
        var p = DitchPresets.Of(mode)!.Value;
        float depth = f.Pad > 0f ? f.Pad : p.Depth;
        // ⭐ G-37 — the honest limit, first: on a coarse grid the ditch / foxhole does not form
        if (_keyCtx?.Base is { Insets.Count: > 0 } kb && pts.Length > 0 && GroundEffect.CoarseGridWarning(kb.FineCellAt(pts[0].X, pts[0].Y)) is { } coarse) _effect.Add(("form/warning", coarse, null, true));   // ⭐ CE-5094; ⭐ CE-5103 — the cell WHERE the feature is (an inset's, or the outer's), not the finest anywhere
        string stance = depth >= 1.5f ? "stand" : depth >= 0.9f ? "crouch" : depth >= 0.45f ? "prone" : "none";
        if (p.Raise)
        {
            // ⭐ CE-5012 (TE-12) — a berm is RAISED ground: what it does is the height grid's (sight, slopes), no ditch area, no cover points of its own
            _effect.Add(("earth/mound", $"raised {depth:0.0} m · {p.Width:0.0} m wide", null, false));
            _effect.Add(("earth/vehicle", "vehicles: by its slopes (the navmesh reads the ground)", null, false));
            _effect.Add(("earth/cover", "sight: the raised ground hides what is behind it", "(no cover points of its own)", false));
        }
        else if (mode == "foxhole")
        {
            _effect.Add(("earth/cover", $"cover: 4 points all round · {stance}", "(the defence takes them — V-29)", false));
            _effect.Add(("earth/vehicle", "vehicles: not closed (a dip)", null, false));
            if (dugout) _effect.Add(("earth/cover", "thin roof — hides, stops nothing", "(branches: sight 0.1, a few mm of steel — the boards under it stay walkable)", false));   // ⭐ CE-13020 / CE-3715
        }
        else
        {
            _effect.Add(("earth/cover", $"cover: {stance} along both banks", "(floor points, a pair facing each bank — V-30)", false));
            _effect.Add(("earth/vehicle", "vehicles: wheeled closed · tracked closed", "(every vehicle avoids a ditch area — D-2)", false));
        }
        _effect.Add(("earth/infantry", "infantry passes (a small cost)", null, false));
        if (mode != "foxhole") _effect.Add(("terrain/roads", _fx.RoadsKept > 0 ? "stops at the road corridor (G-29)" : "crosses no road", null, false));
        float len = TerrainDrawOptions.Length(pts);
        _effect.Add(("earth/layers", mode == "foxhole" ? DrawOrderText(older, newer, null) : $"{len:0} m · {pts.Length} vertices · {(newer == 0 ? "newest on top" : $"under {Count(newer, "newer shape")}")}", null, false));
    }

    private static string DrawOrderText(int older, int newer, string? olderName)
    {
        if (newer > 0) return $"under {Count(newer, "newer shape")} — the newest wins (V-28)";
        if (older == 1 && olderName != null) return $"drawn over {olderName} — the newest wins (V-28)";
        if (older > 0) return $"drawn over {Count(older, "shape")} — the newest wins (V-28)";
        return "overlaps no other shape";
    }

    private static string Count(int n, string what) => n == 1 ? "1 " + what : $"{n} {what}s";

    /// <summary>The other ground shapes whose drawn box meets this one's: how many are older (a lower draw order) and newer, and the older one's name when there is one.</summary>
    private static (int Older, int Newer, string? OlderName) Overlaps(EntityRepository world, Entity self, uint order, Vector2[] pts)
    {
        if (pts.Length == 0) return (0, 0, null);
        var (lo, hi) = Box(pts);
        int older = 0, newer = 0; string? name = null;
        foreach (var other in world.Query().With<TerrainFeature>().Build())
        {
            if (other == self) continue;
            var o = world.GetComponentRO<TerrainFeature>(other);
            if (o.Kind != TerrainFeature.Ground) continue;
            var op = PointsOf(world, other);
            if (op.Length == 0) continue;
            var (a, b) = Box(op);
            if (b.X < lo.X || a.X > hi.X || b.Y < lo.Y || a.Y > hi.Y) continue;
            if (o.Seed < order) { older++; name = world.HasComponent<EntityInfo>(other) ? world.GetComponentRO<EntityInfo>(other).Name.ToString() : null; }
            else newer++;
        }
        return (older, newer, older == 1 ? name : null);
    }

    private static (Vector2 Min, Vector2 Max) Box(Vector2[] p)
    {
        var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
        foreach (var q in p) { min = Vector2.Min(min, q); max = Vector2.Max(max, q); }
        return (min, max);
    }

    public void Dispose() { }
}

/// <summary>The Ground / Ditch Details view's descriptor — offered for exactly one selected ground-shape <see cref="TerrainFeature"/>, while authoring.</summary>
public static class GroundFeatureDetailsViewDescriptor
{
    public const string ViewId = "details.groundfeature";
    /// <summary>Beside the Block tab (37).</summary>
    public const int Rank = 38;

    public static DetailsViewDescriptor For(Func<EntityRepository?> world, Func<TerrainGhostContext?> context)
    {
        ArgumentNullException.ThrowIfNull(world); ArgumentNullException.ThrowIfNull(context);
        var instance = new GroundFeatureDetailsView(world, context);
        return new DetailsViewDescriptor(
            Id:        ViewId,
            Title:     "Ground",
            Rank:      Rank,
            AppliesTo: ctx => DetailsViewPredicates.ExactlyOneEntity(ctx) && world() is { } w && GroundFeatureOps.IsGround(w, ctx.Entities[0]),
            Create:    () => instance)
        {
            Requires     = new[] { typeof(TerrainFeature) },
            Availability = new Hrot.Common.Actions.ActionAvailability(Hrot.Common.Actions.ActionModes.InEdit),
        };
    }
}
