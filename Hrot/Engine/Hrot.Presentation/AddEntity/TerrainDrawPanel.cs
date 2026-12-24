using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common;
using ImGuiNET;
using NodeEditor.Core.Widgets;
using static Hrot.UI.Common.TerrainOsm.OsmWizardStyle;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐⭐ Terrain authoring follow-up 2 (docs/DESIGN_Terrain_Authoring.md §15a; mockup 3 ①②③) — what the user chose for the terrain feature being DRAWN: a wall / fence / hedge's kind and height, a bridge's width, a scatter's recipe, density and seed. ONE object the drawing panel edits and the
/// commit reads (<see cref="Born"/>), so the panel and the entity can never disagree. Pure.
/// </summary>
public sealed class TerrainDrawOptions
{
    /// <summary>Wall, fence, hedge: the three kinds a LINE can be switched between (the mockup's Kind row).</summary>
    public static readonly (byte Kind, string Name)[] LineKinds = { (TerrainFeature.Hedge, "Hedge"), (TerrainFeature.Wall, "Wall"), (TerrainFeature.Fence, "Fence") };
    /// <summary>The density row (the mockup's Low · Normal · High) as multiples of the recipe's own items per 100 m².</summary>
    public static readonly (string Name, float Factor)[] Densities = { ("Low", 0.5f), ("Normal", 1f), ("High", 2f) };

    private readonly string _spec;

    private TerrainDrawOptions(string spec, byte kind, string template, TerrainShape shape, uint seed) { _spec = spec; Kind = kind; Template = template; Shape = shape; Seed = seed; }

    /// <summary>The options of a <c>feature:&lt;kind&gt;:&lt;template&gt;:&lt;Shape&gt;</c> spec of a LINE or an AREA; null for anything else (a point is one click and has nothing to set).</summary>
    public static TerrainDrawOptions? From(string? spec)
        => TerrainBirth.FeatureOf(spec) is { Shape: not TerrainShape.Point } f
            ? new TerrainDrawOptions(spec!, f.Kind, f.Template, f.Shape, TerrainBirth.NewSeed()) { Snap = f.Kind != TerrainFeature.Runway }   // ⭐ CE-13144 — a runway is not laid along roads or walls
            : null;

    public byte Kind { get; private set; }
    /// <summary>The material of a wall / fence / hedge (empty = the kind's), a scatter's recipe id.</summary>
    public string Template { get; private set; }
    public TerrainShape Shape { get; }
    /// <summary>Metres: a wall / fence / hedge's height, a bridge's deck width; 0 = the kind's default.</summary>
    public float Height { get; set; }
    public uint Seed { get; private set; }
    /// <summary>Scatter only: the Low · Normal · High choice (an index into <see cref="Densities"/>).</summary>
    public int Density { get; set; } = 1;
    /// <summary>Scatter only: the recipes that can be scattered, (id, name, items per 100 m²) — filled by the host from the recipes that carry a <c>scatter</c> section.</summary>
    public IReadOnlyList<(string Id, string Name, float Density)> ScatterRecipes { get; set; } = Array.Empty<(string, string, float)>();

    /// <summary>A wall / fence / hedge — drawn as a line, or (⭐ CE-5012, TE-7) round a plot as an area and born as a CLOSED line (<see cref="IsClosedWall"/>).</summary>
    public bool IsLine => Kind is TerrainFeature.Wall or TerrainFeature.Fence or TerrainFeature.Hedge;
    /// <summary>⭐ CE-5012 (TE-7) — <i>Wall around a plot</i>: a wall drawn as an area, stored as a closed line (the first point repeated).</summary>
    public bool IsClosedWall => IsLine && Shape == TerrainShape.Area;
    /// <summary>⭐ CE-13021 (NR-2) — an anti-drone NETTING line: a Fence whose template is <c>netting[:width]</c>. Its height is the CANOPY's, its width rides in the template, it is built in 10 m bays.</summary>
    public bool IsNetting => Kind == TerrainFeature.Fence && Template.StartsWith(FeatureExpander.NettingTemplate, StringComparison.Ordinal);
    /// <summary>The netting's width (m): the template's, else the default 7.</summary>
    public float NetWidthShown => FeatureExpander.NettingWidthOf(Template);
    /// <summary>⭐ CE-13021 — sets the netting's width: it IS the template (<c>netting</c> for the default, <c>netting:&lt;w&gt;</c> else) — never a second field.</summary>
    public void SetNetWidth(float width) => Template = Math.Abs(width - FeatureExpander.NetWidth) < 0.05f ? FeatureExpander.NettingTemplate : FeatureExpander.NettingTemplate + ":" + width.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
    /// <summary>The 10 m bays a netting line of <paramref name="lengthM"/> is built in (the expander's own count: ceil(length / bay), at least 1).</summary>
    public static int BaysOf(float lengthM) => Math.Max(1, (int)MathF.Ceiling(lengthM / FeatureExpander.NetBay - 1e-3f));
    public bool IsBridge => Kind == TerrainFeature.Bridge;
    /// <summary>⭐ CE-13144 — a runway: its Height is its WIDTH; drawn end to end (the first and last points are the thresholds).</summary>
    public bool IsRunway => Kind == TerrainFeature.Runway;
    public bool IsScatter => Kind == TerrainFeature.Scatter;
    /// <summary>⭐ CE-4592 (P-5 2b, mockup B) — a ground AREA (Level / Raise / Lower).</summary>
    public bool IsGround => Kind == TerrainFeature.Ground && Shape == TerrainShape.Area;
    /// <summary>⭐ CE-4593 (P-6, mockup D) — a ditch LINE (Ditch / Anti-tank ditch).</summary>
    public bool IsDitch => Kind == TerrainFeature.Ground && Shape == TerrainShape.Line;
    /// <summary>Whether a panel has anything to ask: the line kinds, the bridge, the scatter, a ground area, a ditch. A wood, scrub or water area is just drawn.</summary>
    public bool HasPanel => IsLine || IsBridge || IsScatter || IsGround || IsDitch || IsTreeRow || IsTreeGroup || IsRunway;

    /// <summary>⭐ CE-5008 (TE-3, mockup B) — a ROW of lone trees along a line.</summary>
    public bool IsTreeRow => Kind == TerrainFeature.Row;
    /// <summary>⭐ CE-5008 (TE-3) — a GROUP of lone trees in an area.</summary>
    public bool IsTreeGroup => Kind == TerrainFeature.Group;
    /// <summary>⭐ CE-5009 (TE-6, R-5033) — snapping of a terrain LINE (road edges, house walls, line ends): ON by default; Ctrl on the map frees one click.</summary>
    public bool Snap { get; set; } = true;
    /// <summary>⭐ CE-5009 — how far outside a road's edge a snapped line runs, metres (0…10; default 1).</summary>
    public float RoadOffset { get; set; } = 1f;
    /// <summary>A row's spacing in metres (0 = the default 8 m).</summary>
    public float Spacing { get; set; }
    public float SpacingShown => Spacing > 0f ? Spacing : FeatureExpander.DefaultRowSpacing;
    /// <summary>A group's tree count (0 = the default 10).</summary>
    public int Count { get; set; }
    public int CountShown => Count > 0 ? Count : FeatureExpander.DefaultGroupCount;
    /// <summary>⭐ How many trees the row makes along <paramref name="points"/> — by the SAME placement routine the expander uses, so the panel and the entity cannot disagree.</summary>
    public int TreesAlong(IReadOnlyList<Vector2> points) => points.Count < 2 ? 0 : FeatureExpander.CountAlong(points, SpacingShown);

    /// <summary>⭐ CE-4592 — the ground area's Mode row (the template), as the mockup's draw panel: Level · Raise · Lower.</summary>
    public static readonly (string Mode, string Name)[] GroundModes = { ("level", "Level"), ("raise", "Raise"), ("lower", "Lower") };
    /// <summary>⭐ CE-4593 — the ditch's Preset row: Ditch · Anti-tank ditch (the Foxhole is a click, not a line).</summary>
    public static readonly (string Mode, string Name)[] DitchModes = { ("ditch", "Ditch"), ("at-ditch", "Anti-tank ditch"), ("berm", "Berm") };   // ⭐ CE-5012 (TE-12) — the berm raises

    /// <summary>⭐ CE-4592 / CE-4593 — the value typed in the panel (a raise / lower dZ, a level Z, a ditch depth); null = the mode's default.</summary>
    public float? GroundValue { get; set; }
    /// <summary>The ground at the first drawn point (the host's sampler) — what Level defaults to; null when the host gives none.</summary>
    public float? LevelDefault { get; set; }

    /// <summary>The value the panel shows and the entity is born with: the typed one, else the mode's default (raise 2 m, lower 1 m, level the ground at the first point, a ditch its preset's depth).</summary>
    public float GroundValueShown => GroundValue ?? Template switch
    {
        "raise" => TerrainBirth.DefaultRaise,
        "lower" => TerrainBirth.DefaultLower,
        "level" => LevelDefault ?? 0f,
        _ => DitchPresets.Of(Template)?.Depth ?? 0f,
    };

    /// <summary>The value row's label: <c>Raise by</c> · <c>Lower by</c> · <c>Level to</c> · <c>Depth</c>.</summary>
    public string ValueLabel => Template switch { "raise" => "Raise by", "lower" => "Lower by", "level" => "Level to", "berm" => "Height", _ => "Depth" };

    /// <summary>Switches a ground area's mode / a ditch's preset; the typed value goes back to the new mode's default.</summary>
    public void SetMode(string mode) { if (mode != Template) { Template = mode; GroundValue = null; } }

    /// <summary>⭐ The effect of the shape being drawn (the hint and the tint read it) — rebuilt only when the mode, the value or the points change (a user action, R-2084).</summary>
    public GroundEffect EffectOf(IReadOnlyList<Vector2> points, TerrainGhostContext? ctx)
    {
        if (ctx is null) return GroundEffect.None;
        float v = GroundValueShown;
        ulong key = GroundEffect.KeyOf(Template, v, points);
        if (key != _effectKey || !ReferenceEquals(ctx, _effectCtx))
        {
            _effectKey = key; _effectCtx = ctx;
            try { _effect = GroundEffect.Of(ctx.Base, ctx.Roads, ctx.Assets, Template, IsDitch && GroundValue is null ? 0f : v, points); }
            catch (ArgumentException) { _effect = GroundEffect.None; }   // a self-crossing polygon while drawing: no read-out until it is fixed
        }
        return _effect;
    }
    private ulong _effectKey; private TerrainGhostContext? _effectCtx; private GroundEffect _effect = GroundEffect.None;

    public string KindName
    {
        get
        {
            foreach (var (k, n) in LineKinds) if (k == Kind) return n;
            if (IsGround) return "Ground";
            if (IsDitch) { foreach (var (m, n) in DitchModes) if (m == Template) return n; return "Ditch"; }
            return IsBridge ? "Bridge" : IsScatter ? "Scatter" : IsRunway ? "Runway" : "Terrain feature";
        }
    }

    public void SetKind(byte kind) { if (kind != Kind) { Kind = kind; Height = 0f; } }
    public void SetTemplate(string template) => Template = template;
    public void Reroll() => Seed = TerrainBirth.NewSeed();

    /// <summary>The height the kind gives when none was typed (metres).</summary>
    public float DefaultHeight => IsNetting ? FeatureExpander.NetHeight : Kind switch { TerrainFeature.Wall => FeatureExpander.DefaultWallHeight, TerrainFeature.Fence => FeatureExpander.DefaultFenceHeight, TerrainFeature.Hedge => FeatureExpander.DefaultHedgeHeight, TerrainFeature.Bridge => FeatureExpander.DefaultBridgeWidth, TerrainFeature.Runway => TerrainRunway.DefaultWidth, _ => 0f };
    public float HeightShown => Height > 0f ? Height : DefaultHeight;

    /// <summary>A scatter's items per 100 m²: the chosen recipe's own density × the density row's factor.</summary>
    public float ItemsPer100m2
    {
        get
        {
            foreach (var r in ScatterRecipes) if (r.Id == Template) return r.Density * Densities[Math.Clamp(Density, 0, Densities.Length - 1)].Factor;
            return 0f;
        }
    }

    /// <summary>The entity this drawing is born as: the area style dropped (a terrain feature is no map overlay), the <see cref="TerrainFeature"/> with the panel's kind, height / width, recipe, density and seed, and its name.</summary>
    public void Born(List<object> comps)
    {
        comps.RemoveAll(c => c is Hrot.Map.Common.Components.MapOverlayStyle);
        TerrainBirth.BornWith(TkbEntityTypes.TerrainFeature, _spec, Hrot.ScenarioEditor.Gizmos.EntityPlacementGizmo.FacingNorth, comps, Seed);
        int i = comps.FindIndex(c => c is TerrainFeature);
        if (i < 0) return;
        var f = (TerrainFeature)comps[i];
        f.Kind = Kind; f.Template = new FixedString32(Template);
        if (Kind == TerrainFeature.Ground)
        {
            // ⭐ CE-4592 / CE-4593 — the mode and its value; the DRAW ORDER (Seed) stays the birth's (TerrainBirth.DrawOrderNow — the newest wins, V-28).
            //   ⛔ Was: Pad = the line height (0) and Seed = a random seed, so a drawn Raise rose by nothing and its order was random.
            f.Pad = IsDitch && GroundValue is null ? 0f : GroundValueShown;   // a ditch with no typed depth keeps 0 = its preset's
        }
        else { f.Seed = Seed; f.Pad = IsScatter ? ItemsPer100m2 : IsTreeRow ? SpacingShown : IsTreeGroup ? CountShown : Height; }   // ⭐ CE-5008 — a row's Pad is its spacing, a group's its count
        comps[i] = f;
        int n = comps.FindIndex(c => c is EntityInfo);
        if (n >= 0) { var info = (EntityInfo)comps[n]; info.Name = new FixedString64(TerrainBirth.FeatureName((Kind, Template, Shape))); comps[n] = info; }
    }

    /// <summary>Metres along the placed points.</summary>
    public static float Length(IReadOnlyList<Vector2> points)
    {
        float len = 0f;
        for (int i = 1; i < points.Count; i++) len += Vector2.Distance(points[i - 1], points[i]);
        return len;
    }

    /// <summary>Square metres of the polygon the points make (0 for fewer than three).</summary>
    public static float Area(IReadOnlyList<Vector2> points)
    {
        if (points.Count < 3) return 0f;
        float a = 0f;
        for (int i = 0; i < points.Count; i++) { var p = points[i]; var q = points[(i + 1) % points.Count]; a += p.X * q.Y - q.X * p.Y; }
        return MathF.Abs(a) * 0.5f;
    }

    /// <summary>A scatter's expected item count: area / 100 × the density, capped at the engine's 2 000 (T-2).</summary>
    public float ItemsOf(IReadOnlyList<Vector2> points) => Math.Min(2000f, Area(points) / 100f * ItemsPer100m2);
}

/// <summary>What the drawing panel reads and drives: the options of the feature being drawn (null when no terrain feature is), the points placed so far, and the two ways out.</summary>
public interface ITerrainDrawSource
{
    TerrainDrawOptions? Options { get; }
    /// <summary>⭐ CE-5008 (TE-5, mockup D) — the options of the OBSTACLE ROW tool while it is armed (a line that becomes N obstacle entities); null otherwise.</summary>
    ObstacleRowOptions? Row => null;
    IReadOnlyList<Vector2> Points { get; }
    /// <summary>⭐ CE-4592 — the base world, its roads and assets the ground read-outs measure on (the same context the placing ghost uses); null = no terrain, no read-out.</summary>
    TerrainGhostContext? Context { get; }
    /// <summary>The panel's <i>Done</i> (Enter on the map).</summary>
    void Finish();
    /// <summary>The panel's <i>Cancel</i> (Esc on the map).</summary>
    void Cancel();
}

/// <summary>
/// ⭐⭐ Terrain authoring follow-up 2 (mockup 3 ① ② ③, R-4138) — the small panel that stands beside the map while a terrain feature is DRAWN: <b>① a wall / fence / hedge</b> (<i>Hedge — click to add a point</i>, the Kind row, the Height field, the length and <i>Enter ends</i>), <b>② a bridge</b>
/// (<i>Bridge — spans 46 m</i>, what it makes, what is later), <b>③ the area scatter</b> (<i>Scatter in this area</i>: What, Density, ≈ items · seed, the dice, Done / Cancel). It edits the <see cref="TerrainDrawOptions"/> the commit reads; it is a frame overlay the editor registers and it draws
/// nothing when no such tool is armed. ⛔ The scatter's <i>What</i> lists only recipes that carry a <c>scatter</c> section — none ships yet (backend's T-3), so the scatter pick is greyed and this panel is not reached in production; a rail drives it with a test recipe.
/// </summary>
public sealed class TerrainDrawPanel
{
    public const string WindowId = "##terrain_draw_panel";
    private readonly Func<ITerrainDrawSource?> _source;
    private string _lenText = "", _itemsText = ""; private int _lenKey = -1, _itemsKey = -1;

    public TerrainDrawPanel(Func<ITerrainDrawSource?> source) => _source = source ?? throw new ArgumentNullException(nameof(source));

    /// <summary>Where each element was drawn last frame (a rail's measure).</summary>
    public readonly Dictionary<string, (Vector2 Min, Vector2 Max)> Rects = new();
    public readonly Dictionary<string, (string Glyph, Vector4 Colour)> Glyphs = new();
    /// <summary>The panel's lines as last drawn (title, then the rows' texts): what a rail compares with the mockup's words.</summary>
    public readonly List<string> Lines = new();

    /// <summary>The frame overlay (<c>RegisterFrameOverlay</c>): draws the panel while a terrain feature with something to ask is being drawn.</summary>
    public void Draw()
    {
        var src = _source();
        var o = src?.Options;
        var row = src?.Row;
        if (src is null || (row is null && (o is null || !o.HasPanel))) { Rects.Clear(); return; }
        var vp = ImGui.GetMainViewport();
        float s = ImGui.GetFontSize() / 14f;
        ImGui.SetNextWindowPos(new Vector2(vp.WorkPos.X + 24f * s, vp.WorkPos.Y + vp.WorkSize.Y - 40f * s), ImGuiCond.Always, new Vector2(0f, 1f));
        ImGui.SetNextWindowSize(new Vector2(260f * s, 0f), ImGuiCond.Always);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, POPUP with { W = 0.96f }); ImGui.PushStyleColor(ImGuiCol.Border, o is { IsScatter: true } ? AMBER : ACC);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 4f * s); ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f); ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(12f, 10f) * s);
        bool open = ImGui.Begin(WindowId, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoCollapse);
        if (open)
        {
            Rects.Clear(); Glyphs.Clear(); Lines.Clear();
            Rects["panel"] = (ImGui.GetWindowPos(), ImGui.GetWindowPos() + ImGui.GetWindowSize());
            if (row is not null) ObstacleRow(src, row, s); else if (o!.IsTreeRow) TreeRow(src, o, s); else if (o.IsTreeGroup) TreeGroup(src, o, s); else if (o.IsLine) Line(src, o, s); else if (o.IsBridge) Bridge(src, o, s); else if (o.IsRunway) Runway(src, o, s); else if (o.IsGround || o.IsDitch) Ground(src, o, s); else Scatter(src, o, s);
        }
        ImGui.End();
        ImGui.PopStyleVar(3); ImGui.PopStyleColor(2);
    }

    private void Title(string glyphKey, string text)
    {
        var icon = Icons.Get(glyphKey);
        ImGui.TextColored(icon.Color, icon.Glyph); Glyphs["title"] = (icon.Glyph, icon.Color);
        ImGui.SameLine(); ImGui.TextUnformatted(text); Lines.Add(text);
    }

    private string _lineTailText = ""; private int _lineTailKey = -1;
    /// <summary>The line's tail text — length, a netting's bays, <i>Enter ends</i> — rebuilt only when the line changes (0 B steady, R-2084).</summary>
    private string TailText(IReadOnlyList<Vector2> pts, bool netting)
    {
        int key = ((int)Math.Round(TerrainDrawOptions.Length(pts)) * 64 + pts.Count) * 2 + (netting ? 1 : 0);
        if (key != _lineTailKey)
        {
            _lineTailKey = key;
            _lineTailText = (pts.Count > 1 ? Len(pts) + (netting ? $" · {TerrainDrawOptions.BaysOf(TerrainDrawOptions.Length(pts))} bays" : "") + " · " : "") + "Enter ends";
        }
        return _lineTailText;
    }

    private string Len(IReadOnlyList<Vector2> pts)
    {
        int key = (int)Math.Round(TerrainDrawOptions.Length(pts)) * 64 + pts.Count;
        if (key != _lenKey) { _lenKey = key; _lenText = $"{TerrainDrawOptions.Length(pts):0} m"; }
        return _lenText;
    }

    private void Line(ITerrainDrawSource src, TerrainDrawOptions o, float s)
    {
        var pts = src.Points;
        string title = $"{o.KindName} — " + (pts.Count == 0 ? "click to start" : "click to add a point");
        Title("terrain/walls", title);
        ImGui.Spacing();
        // Kind
        float rowY = ImGui.GetCursorPosY();
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Kind");
        float x0 = 60f * s;
        for (int i = 0; i < TerrainDrawOptions.LineKinds.Length; i++)
        {
            ImGui.SameLine(x0 + i * 62f * s);
            var (k, name) = TerrainDrawOptions.LineKinds[i];
            bool sel = o.Kind == k;
            ImGui.PushStyleColor(ImGuiCol.Button, sel ? BTNSEL : BTN);
            if (sel) { ImGui.PushStyleColor(ImGuiCol.Border, ACC); ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f); }
            if (ImGui.Button(name + "##kind_" + k, new Vector2(58f * s, 22f * s))) o.SetKind(k);
            if (sel) { ImGui.PopStyleVar(); ImGui.PopStyleColor(); }
            ImGui.PopStyleColor();
            Rects["kind:" + name] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
        // Height
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, o.IsNetting ? "Canopy" : "Height");   // ⭐ CE-13021 — a netting's height is its canopy's
        ImGui.SameLine(x0); ImGui.SetNextItemWidth(60f * s);
        float h = o.HeightShown;
        if (ImGui.InputFloat("##height", ref h, 0f, 0f, "%.1f m") && h > 0f && h < 50f) o.Height = h;
        Rects["height"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.SameLine(x0 + 70f * s); ImGui.AlignTextToFramePadding();
        string tail = TailText(pts, o.IsNetting);
        ImGui.TextColored(NOTE, tail); Lines.Add(tail);
        if (o.IsNetting)   // ⭐ CE-13021 — the Width row writes the template
        {
            ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Width");
            ImGui.SameLine(x0); ImGui.SetNextItemWidth(60f * s);
            float nw = o.NetWidthShown;
            if (ImGui.InputFloat("##netwidth", ref nw, 0f, 0f, "%.1f m") && nw > 1f && nw < 50f) o.SetNetWidth(nw);
            Rects["netwidth"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
        // ⭐ CE-5009 (TE-6) — Snap: on by default; the road offset beside it (a closed wall round a plot does not snap, so it has neither)
        if (!o.IsClosedWall)
        {
            ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Snap");
            ImGui.SameLine(x0); bool snap = o.Snap;
            if (ImGui.Checkbox("##snap", ref snap)) o.Snap = snap;
            Rects["snap"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            ImGui.SameLine(); ImGui.TextColored(NOTE, "roads · walls · ends");
            ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Road offset");
            ImGui.SameLine(x0 + 24f * s); ImGui.SetNextItemWidth(70f * s);
            ImGui.BeginDisabled(!o.Snap);
            float off = o.RoadOffset;
            if (ImGui.DragFloat("##roadoffset", ref off, 0.1f, 0f, 10f, "%.1f m")) o.RoadOffset = Math.Clamp(off, 0f, 10f);
            ImGui.EndDisabled();
            Rects["offset"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
    }

    // ── ⭐ CE-13144 (mockup docs/designs/air-attack/runway-editor.svg a) ──

    /// <summary><i>Runway — click the other end</i>, the Width, <i>1 200 m · Enter ends</i>, and what a runway needs.</summary>
    private void Runway(ITerrainDrawSource src, TerrainDrawOptions o, float s)
    {
        var pts = src.Points;
        Title("terrain/runway", pts.Count == 0 ? "Runway — click one end" : pts.Count == 1 ? "Runway — click the other end" : "Runway");
        ImGui.Spacing();
        float x0 = 60f * s;
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Width");
        ImGui.SameLine(x0); ImGui.SetNextItemWidth(60f * s);
        float w = o.HeightShown;
        if (ImGui.InputFloat("##runwaywidth", ref w, 0f, 0f, "%.0f m") && w >= TerrainRunway.MinWidth && w <= 100f) o.Height = w;
        Rects["width"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.SameLine(x0 + 70f * s); ImGui.AlignTextToFramePadding();
        string tail = TailText(pts, false);
        ImGui.TextColored(NOTE, tail); Lines.Add(tail);
        const string need = "300 m or longer; pads are added";
        ImGui.TextColored(NOTE, need); Lines.Add(need);
    }

    // ── ⭐ CE-5008 (TE-3 / TE-5; mockups B and D) ─────────────────────────────────────────────────────────────────

    private string _treesText = ""; private int _treesKey = -1; private string _rowText = ""; private int _rowKey = -1;

    /// <summary>A row of lone trees: <i>Tree row — click to add a point</i>, the Spacing field, <i>16 trees · 124 m · Enter ends</i> (the count by the expander's own placement).</summary>
    private void TreeRow(ITerrainDrawSource src, TerrainDrawOptions o, float s)
    {
        var pts = src.Points;
        Title("terrain/vegetation", "Tree row — " + (pts.Count == 0 ? "click to start" : "click to add a point"));
        ImGui.Spacing();
        float x0 = 66f * s;
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Spacing");
        ImGui.SameLine(x0); ImGui.SetNextItemWidth(70f * s);
        float v = o.SpacingShown;
        if (ImGui.InputFloat("##spacing", ref v, 0f, 0f, "%.1f m") && v >= 0.5f && v <= 100f) o.Spacing = v;
        Rects["spacing"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        int key = (int)Math.Round(TerrainDrawOptions.Length(pts)) * 4096 + pts.Count * 64 + (int)Math.Round(o.SpacingShown * 2f);
        if (key != _treesKey) { _treesKey = key; _treesText = pts.Count > 1 ? $"{o.TreesAlong(pts)} trees · {TerrainDrawOptions.Length(pts):0} m · Enter ends" : "Enter ends"; }
        string text = _treesText;
        ImGui.TextColored(NOTE, text); Lines.Add(text);
    }

    /// <summary>A group of lone trees: <i>Tree group — click the corners</i>, the Count field, the seed and the dice.</summary>
    private void TreeGroup(ITerrainDrawSource src, TerrainDrawOptions o, float s)
    {
        var pts = src.Points;
        Title("terrain/vegetation", "Tree group — " + (pts.Count == 0 ? "click to start" : "click to add a corner"));
        ImGui.Spacing();
        float x0 = 66f * s;
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Count");
        ImGui.SameLine(x0); ImGui.SetNextItemWidth(70f * s);
        int n = o.CountShown;
        if (ImGui.InputInt("##count", ref n, 0, 0) && n >= 1 && n <= FeatureExpander.MaxScatterItems) o.Count = n;
        Rects["count"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        int key = (int)(o.Seed % 100000);
        if (key != _treesKey) { _treesKey = key; _treesText = $"seed {o.Seed}"; }
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Seed"); ImGui.SameLine(x0); ImGui.TextColored(NOTE, _treesText); Lines.Add(_treesText);
        ImGui.SameLine(x0 + 90f * s);
        var dice = Icons.Get("terrain/reroll");
        ImGui.PushStyleColor(ImGuiCol.Text, dice.Color);
        if (ImGui.Button(dice.Glyph + "##dice", new Vector2(30f * s, 22f * s))) o.Reroll();
        ImGui.PopStyleColor();
        Rects["dice"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Glyphs["dice"] = (dice.Glyph, dice.Color);
        ImGui.TextColored(NOTE, "Enter ends"); Lines.Add("Enter ends");
    }

    /// <summary>The obstacle row (mockup D): <i>Obstacles — drag a line for a row</i>, the Item list with its glyphs, the Gap field, Facing Along · Across, <i>4 concrete blocks · 1.5 m gaps · Enter ends</i>.</summary>
    private void ObstacleRow(ITerrainDrawSource src, ObstacleRowOptions row, float s)
    {
        var pts = src.Points;
        Title("terrain/roadblock", "Obstacles — drag a line for a row");
        ImGui.Spacing();
        float x0 = 56f * s;
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Item");
        ImGui.SameLine(x0); ImGui.NewLine();
        foreach (var t in ObstacleRowOptions.Types)
        {
            bool sel = row.TkbType == t.Type;
            var icon = Icons.Get(t.IconKey);
            ImGui.PushStyleColor(ImGuiCol.Header, BTNSEL);
            ImGui.TextColored(icon.Color, icon.Glyph); ImGui.SameLine(34f * s);
            if (ImGui.Selectable(t.Name + "##obs_" + t.Type, sel, ImGuiSelectableFlags.None, new Vector2(200f * s, 0f))) row.SetType(t.Type);
            ImGui.PopStyleColor();
            Rects["item:" + t.Name] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Glyphs["item:" + t.Name] = (icon.Glyph, icon.Color);
        }
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Gap");
        ImGui.SameLine(x0); ImGui.SetNextItemWidth(70f * s);
        float g = row.Gap;
        if (ImGui.InputFloat("##gap", ref g, 0f, 0f, "%.1f m") && g >= 0f && g <= 50f) row.Gap = g;
        Rects["gap"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Facing");
        for (int i = 0; i < 2; i++)
        {
            ImGui.SameLine(x0 + i * 66f * s);
            var f = i == 0 ? RowFacing.Along : RowFacing.Across;
            bool sel = row.Facing == f;
            ImGui.PushStyleColor(ImGuiCol.Button, sel ? BTNSEL : BTN);
            if (ImGui.Button(f + "##facing_" + f, new Vector2(62f * s, 22f * s))) row.Facing = f;
            ImGui.PopStyleColor();
            Rects["facing:" + f] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
        int key = row.CountOf(pts) * 4096 + (int)Math.Round(row.Gap * 10f) * 8 + (int)row.Facing + (int)(row.TkbType % 16) * 1000000 + pts.Count * 100000000;
        if (key != _rowKey) { _rowKey = key; _rowText = pts.Count > 1 ? row.Summary(pts) : "Enter ends"; }
        string text = _rowText;
        ImGui.TextColored(NOTE, text); Lines.Add(text);
    }

    /// <summary>
    /// ⭐⭐ CE-4592 / CE-4593 (P-5 2b, P-6; mockup B's draw panel, D's hint) — <i>Ground — click to add a point</i>, the Mode row (Level · Raise · Lower), the value (<i>Raise by</i> …) and the
    /// skirt it gets, <i>1.2 ha · Enter ends</i>; for a ditch the Preset row (Ditch · Anti-tank ditch), the Depth, <i>64 m · Enter ends</i>; then the two hint lines (the grade, amber over 15 % —
    /// G-19; what is kept out / that it stops at the road). ⚠ Deviation from the mockup, said: the Skirt is a READ-OUT, not a field — it is derived (≥ 4 m, 1.5 × the change, R-5026: no field
    /// until the sibling component, V-27).
    /// </summary>
    private void Ground(ITerrainDrawSource src, TerrainDrawOptions o, float s)
    {
        var pts = src.Points;
        var ctx = src.Context;
        if (o.IsGround && o.LevelDefault is null && pts.Count > 0 && ctx?.Base.InsetAt(pts[0].X, pts[0].Y)?.Height is { } grid) o.LevelDefault = MathF.Round(grid.Sample(pts[0].X, pts[0].Y) * 10f) / 10f;   // ⭐ CE-5094 — the inset under the click
        string title = $"{o.KindName} — " + (pts.Count == 0 ? "click to start" : "click to add a point");
        Title(o.IsDitch && o.Template != "berm" ? "earth/dig" : "earth/mound", title);
        ImGui.Spacing();
        float x0 = 66f * s;
        var modes = o.IsDitch ? TerrainDrawOptions.DitchModes : TerrainDrawOptions.GroundModes;
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, o.IsDitch ? "Preset" : "Mode");
        float bw = o.IsDitch ? 100f : 58f;
        for (int i = 0; i < modes.Length; i++)
        {
            ImGui.SameLine(x0 + i * (bw + 4f) * s);
            var (m, name) = modes[i];
            bool sel = o.Template == m;
            ImGui.PushStyleColor(ImGuiCol.Button, sel ? BTNSEL : BTN);
            if (sel) { ImGui.PushStyleColor(ImGuiCol.Border, ACC); ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1f); }
            if (ImGui.Button(name + "##mode_" + m, new Vector2(bw * s, 22f * s))) o.SetMode(m);
            if (sel) { ImGui.PopStyleVar(); ImGui.PopStyleColor(); }
            ImGui.PopStyleColor();
            Rects["mode:" + name] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, o.ValueLabel);
        ImGui.SameLine(x0); ImGui.SetNextItemWidth(70f * s);
        float v = o.GroundValueShown;
        if (ImGui.InputFloat("##value", ref v, 0f, 0f, "%.1f m"))
        {
            if (o.Template == "level" || (v > 0f && v < 50f)) o.GroundValue = v;
        }
        Rects["value"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        if (o.IsGround)
        {
            float change = o.Template == "level" ? 0f : o.GroundValueShown;
            ImGui.SameLine(x0 + 80f * s); ImGui.AlignTextToFramePadding();
            if (change != _skirtFor || _skirt.Length == 0) { _skirtFor = change; _skirt = o.Template == "level" ? "skirt ≥ 4 m" : $"skirt {MathF.Max(GroundPatches.MinSkirt, GroundPatches.SkirtPerMetreOfCut * MathF.Abs(change)):0.#} m"; }
            string skirt = _skirt;
            ImGui.TextColored(NOTE, skirt); Lines.Add(skirt); Rects["skirt"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
        int tailKey = (o.IsDitch ? (int)Math.Round(TerrainDrawOptions.Length(pts)) : (int)Math.Round(TerrainDrawOptions.Area(pts) / 100f)) * 64 + pts.Count + (o.IsDitch ? 1 << 30 : 0);
        if (tailKey != _tailKey)
        {
            _tailKey = tailKey;
            _tail = o.IsDitch ? (pts.Count > 1 ? $"{TerrainDrawOptions.Length(pts):0} m · " : "") + "Enter ends"
                              : (pts.Count > 2 ? Hectares(TerrainDrawOptions.Area(pts)) + " · " : "") + "Enter ends";
        }
        string tail = _tail;
        ImGui.TextColored(NOTE, tail); Lines.Add(tail);
        // the hint lines — the shape's effect on the merged ground (G-19 shown, never refused; what is kept out)
        var fx = o.EffectOf(pts, ctx);
        if (!ReferenceEquals(fx, GroundEffect.None))
        {
            if (!ReferenceEquals(fx, _hintFor)) { _hintFor = fx; (_hint1, _hint1Warn, _hint2) = Hints(fx); }
            ImGui.Spacing();
            ImGui.TextColored(_hint1Warn ? AMBER : OK, _hint1); Lines.Add(_hint1); Rects["hint1"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            ImGui.TextColored(OK, _hint2); Lines.Add(_hint2); Rects["hint2"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
    }
    private float _skirtFor = float.NaN; private string _skirt = "";
    private int _tailKey = -1; private string _tail = "";
    private GroundEffect? _hintFor; private string _hint1 = "", _hint2 = ""; private bool _hint1Warn;

    /// <summary>The two hint lines of an effect: the grade (warn over 15 %) — or, for a ditch, where it stops — and what is kept out.</summary>
    public static (string Line1, bool Warn, string Line2) Hints(GroundEffect fx)
    {
        string kept = $"kept out: {Plural(fx.HousesKept, "house")}, {Plural(fx.RoadsKept, "road corridor")}";
        if (fx.WillNotForm) return (GroundEffect.CoarseGridWarning(fx.GridCell)!, true, kept);   // ⭐ G-37 — said before it is drawn, never refused
        if (fx.IsDitch) return (fx.RoadsKept > 0 ? "stops at the road — G-29" : "no road crossed", fx.RoadsKept > 0, kept);
        if (fx.RoadsKept == 0) return ("no road reached", false, kept);
        string g = $"steepest road grade {fx.RoadGrade * 100f:0} %";
        return (fx.OverGrade ? g + " (over 15 %) — roads follow; SUMO's net after save" : g + " — roads follow; SUMO's net after save", fx.OverGrade, kept);
    }

    private static string Plural(int n, string what) => n == 1 ? "1 " + what : $"{n} {what}s";
    public static string Hectares(float m2) => m2 >= 10000f ? $"{m2 / 10000f:0.0} ha" : $"{m2:0} m²";

    private void Bridge(ITerrainDrawSource src, TerrainDrawOptions o, float s)
    {
        var pts = src.Points;
        string title = pts.Count < 2 ? "Bridge — click the two ends" : $"Bridge — spans {TerrainDrawOptions.Length(pts):0} m";
        Title("terrain/bridge", title);
        ImGui.Spacing();
        ImGui.TextColored(SUB, "deck + ramps, joined to both banks"); Lines.Add("deck + ramps, joined to both banks");
        // what the engine does not do yet is said, not drawn: backend's T-7 (CE-4423) makes the bridge a road edge at save
        ImGui.TextColored(NOTE, "road edge at save: later (T-7, CE-4423)"); Lines.Add("road edge at save: later (T-7, CE-4423)");
    }

    private void Scatter(ITerrainDrawSource src, TerrainDrawOptions o, float s)
    {
        var pts = src.Points;
        Title("terrain/clutter", "Scatter in this area");
        ImGui.Spacing();
        float x0 = 66f * s;
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "What");
        ImGui.SameLine(x0); ImGui.SetNextItemWidth(170f * s);
        string current = "";
        foreach (var r in o.ScatterRecipes) if (r.Id == o.Template) current = r.Name;
        if (ImGui.BeginCombo("##what", current))
        {
            foreach (var r in o.ScatterRecipes) if (ImGui.Selectable(r.Name, r.Id == o.Template)) o.SetTemplate(r.Id);
            ImGui.EndCombo();
        }
        Rects["what"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, "Density");
        for (int i = 0; i < TerrainDrawOptions.Densities.Length; i++)
        {
            ImGui.SameLine(x0 + i * 54f * s);
            bool sel = o.Density == i;
            ImGui.PushStyleColor(ImGuiCol.Button, sel ? BTNSEL : BTN);
            if (ImGui.Button(TerrainDrawOptions.Densities[i].Name + "##dens_" + i, new Vector2(50f * s, 22f * s))) o.Density = i;
            ImGui.PopStyleColor();
            Rects["density:" + TerrainDrawOptions.Densities[i].Name] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
        int key = (int)Math.Round(o.ItemsOf(pts)) * 8 + o.Density + (int)(o.Seed % 100000) * 100000;
        if (key != _itemsKey) { _itemsKey = key; _itemsText = $"≈ {o.ItemsOf(pts):0} items · seed {o.Seed}"; }
        ImGui.AlignTextToFramePadding(); ImGui.TextColored(SUB, _itemsText); Lines.Add(_itemsText);
        ImGui.SameLine(x0 + 150f * s);
        var dice = Icons.Get("terrain/reroll");
        ImGui.PushStyleColor(ImGuiCol.Text, dice.Color);
        if (ImGui.Button(dice.Glyph + "##dice", new Vector2(30f * s, 22f * s))) o.Reroll();
        ImGui.PopStyleColor();
        Rects["dice"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Glyphs["dice"] = (dice.Glyph, dice.Color);
        ImGui.Spacing();
        ImGui.PushStyleColor(ImGuiCol.Button, BTNSEL);
        if (ImGui.Button("Done##done", new Vector2(80f * s, 22f * s)) && pts.Count >= 3) src.Finish();
        ImGui.PopStyleColor();
        Rects["done"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.SameLine(0, 6f * s);
        if (ImGui.Button("Cancel##cancel", new Vector2(84f * s, 22f * s))) src.Cancel();
        Rects["cancel"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 236f * s);
        ImGui.TextColored(NOTE, "one entity — an area + a recipe + a seed; Unpack makes it single items"); Lines.Add("one entity — an area + a recipe + a seed; Unpack makes it single items");
        ImGui.PopTextWrapPos();
    }
}
