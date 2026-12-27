using System.Collections.Generic;
using System;
using System.Text.Json;
using Fdp.Presentation.Editing;
using Fdp.Toolkit.Behavior;
using Hrot.Map.Definitions.Behavior;
using StructEdit.Core;

namespace Hrot.Presentation.Behavior;

/// <summary>
/// ⭐⭐ <c>CE-3043</c> / <c>CE-1023</c> — THE ONE PARAMS FORM: edit a behaviour's authored params (its params type) as a StructEdit
/// document and produce the JSON an assignment carries. Every screen that edits a behaviour's params draws THIS — the AI section
/// (task / SOP / instance rows) and the mission panel's tasks. 📄 <c>docs/DESIGN_Sensors_And_Doctrine.md</c> §7.6, §7.6b.
/// <para>⭐ Reads and writes with <see cref="BehaviorParams.JsonOptions"/> — the options every parse side uses — so what
/// the form writes is exactly what the behaviour reads (<c>DESIGN_Decision_Layer.md</c> §4.4: one options object both
/// ways).</para>
/// <para>⭐ A field is picked on the map by its TYPE (<c>EntityRef</c>, <c>PickableGeoPoint</c>) through the context passed to
/// <see cref="DrawFields"/>; open the session over <see cref="ComponentEditServices"/>' standard leaves or those fields are
/// read-only containers. ⛔ HISTORY: it lived in <c>Hrot.Editor.AiShared</c>, where the mission panel could not reach it, so the
/// panel kept a second form (<c>BehaviorUiCompiler</c>, deleted by CE-1023).</para>
/// <para>⚠ A params type is always a container (every <c>[Behavior(Params = …)]</c> is a DTO), so the root is bound and no
/// scalar box is needed — a leaf type is refused.</para>
/// </summary>
public static class BehaviorParamsForm
{
    /// <summary>⭐ CE-18034 — a host sets this to have the next <see cref="DrawFields"/> record its fields' labels and rectangles
    /// in <see cref="LastFieldRects"/>; a mission task's fields are drawn here, not through <c>FormView</c>.</summary>
    public static bool CaptureLayout { get; set; }
    /// <summary>⭐ CE-18034 — the fields of the last measured pass (label, min, max); empty until one runs.</summary>
    public static IReadOnlyList<(string Label, System.Numerics.Vector2 Min, System.Numerics.Vector2 Max)> LastFieldRects { get; private set; }
        = System.Array.Empty<(string, System.Numerics.Vector2, System.Numerics.Vector2)>();
    /// <summary>⭐ CE-18034 — a host drops the last pass's rects, so a form that did NOT draw them cannot publish them.</summary>
    public static void ClearLastFieldRects()
        => LastFieldRects = System.Array.Empty<(string, System.Numerics.Vector2, System.Numerics.Vector2)>();

    /// <summary>
    /// The params type of the behaviour <paramref name="name"/>: the node's registry first (it also knows a blueprint
    /// behaviour's generated <c>Params</c>), else the declared contract (<see cref="ParamsDtoRegistry.Default"/>); null when
    /// neither knows one. ⭐ The one lookup — the AI section and the mission panel both ask here.
    /// </summary>
    public static Type? ParamsTypeOf(string? name, BehaviorRegistry? registry)
    {
        if (string.IsNullOrEmpty(name)) return null;
        if (registry != null && registry.TryGetId(name, out int id) && registry.TryGetDefinition(id, out var d)
            && d.JsonParamsDtoType is { } own)
            return own;
        return ParamsDtoRegistry.Default.TryGetBehavior(name, out var declared) ? declared.ParamsType : null;
    }

    /// <summary>The params type's value from <paramref name="json"/>; the type's default when the JSON is empty or invalid.</summary>
    public static object Hydrate(Type paramsType, string? json)
    {
        if (paramsType is null) throw new ArgumentNullException(nameof(paramsType));
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                if (JsonSerializer.Deserialize(json, paramsType, BehaviorParams.JsonOptions) is { } value) return value;
            }
            catch (JsonException) { }
            catch (NotSupportedException) { }
        }
        return Activator.CreateInstance(paramsType)!;
    }

    /// <summary>Opens an edit session over <paramref name="paramsType"/> seeded from <paramref name="json"/>.</summary>
    public static IEditSession Open(IComponentEditService editService, Type paramsType, string? json)
    {
        if (editService is null) throw new ArgumentNullException(nameof(editService));
        if (paramsType is null) throw new ArgumentNullException(nameof(paramsType));
        if (paramsType.IsPrimitive || paramsType.IsEnum || paramsType == typeof(string))
            throw new ArgumentException($"A behaviour's params type is a DTO, not the leaf {paramsType.Name}.", nameof(paramsType));
        return editService.Open(Hydrate(paramsType, json), paramsType, null);
    }

    /// <summary>
    /// ⭐ Draws the session's fields as a two-column table; a pickable field asks <paramref name="picks"/> (null ⇒ no Pick button).
    /// Give each form on one screen its own scope (<see cref="ScopedMapPickContext"/>) — one broker holds one pending pick.
    /// ⭐ CE-4210 P2 — <paramref name="binds"/>: a caller that HAS the entity passes its bind context (prefix <c>"Behavior.Params"</c> …) so a params field can be fed from a parameter; null ⇒ no bind button (a mission task / order has no entity).
    /// </summary>
    public static void DrawFields(IEditSession session, IMapPickContext? picks, string tableId = "params", Fdp.Presentation.Editing.IParamBindContext? binds = null, System.Collections.Generic.IReadOnlySet<string>? only = null,
                                  Fdp.Presentation.Editing.Types.TypeCatalogue? types = null, IServiceProvider? services = null, Fdp.Core.DISEntityType? unit = null)
    {
        if (session is null) throw new ArgumentNullException(nameof(session));
        if (!Fdp.Presentation.Editing.StructTable.Begin(tableId)) return;   // ⭐ CE-3384 — the ONE struct-table chrome
        if (session.RebuildState == EditRebuildState.RebuildRequired) session.RebuildDocument();
        // ⭐ CE-4218 — the value leaf of a property match (RE-3) and the Type combo are STANDARD types now (CE-3378, N-1): no per-frame dictionary. ⭐ `only` = a tab's fields (RuleTabs): the root's fields by name, the rest of the document untouched
        // ⭐ CE-4220 — `types`: a host's own cells (the rule editor's do-list drawer holds the step sessions, so it lives across frames), an overlay it built ONCE on TypeCatalogue.Standard; it wins for its type
        var drawer = DrawerOf(session, picks, binds, types, services);
        // ⭐ CE-18034 — when a host asked to measure this pass, record each field's label and rectangle.
        drawer.CaptureLayout = CaptureLayout;
        if (CaptureLayout) { drawer.ClearFieldRects(); LastFieldRects = drawer.FieldRects; }
        // ⭐ CE-4955 (LC-27) — units, one-line help, "default" for an unset number, the "A or B" labels and the fields this unit has no use for (ParamFieldNotes)
        var holder = Drawers.GetOrCreateValue(session);
        holder.Notes ??= new ParamFieldNotes();
        holder.Notes.HasUnit = unit.HasValue; if (unit.HasValue) holder.Notes.Dis = unit.Value;
        drawer.Notes = holder.Notes;
        if (only != null && ComponentEditDrawer.FieldsOwner(session.Document.Root) is { } owner)
        {
            for (int i = 0, n = owner.Children.Count; i < n; i++) { var child = owner.Children[i]; if (only.Contains(child.Name)) drawer.DrawEditNode(child); }
        }
        else
        {
            // ⭐ CE-4979 — a DTO that honours a sector ([SectorFields]) gets its "Pick sector on map" row right after its last sector field
            holder.SectorChecked |= TrySectorRow(holder, session);
            if (holder.Sector is { } sector && ComponentEditDrawer.FieldsOwner(session.Document.Root) is { } sectorOwner)
            {
                sector.Picks = picks; sector.Drawer = drawer; sector.Bind(sectorOwner);
                drawer.AfterField = sector.AfterField;
            }
            else if (holder.Point is { } point && ComponentEditDrawer.FieldsOwner(session.Document.Root) is { } pointOwner)   // ⭐ CE-18077 — a point kept as three numbers ([PointFields])
            {
                point.Picks = picks; point.Drawer = drawer; point.Bind(pointOwner);
                drawer.AfterField = point.AfterField;
            }
            else if (holder.Place is { } place && ComponentEditDrawer.FieldsOwner(session.Document.Root) is { } placeOwner)   // ⭐ CE-15024 — bare X / Y / Z get "Pick on map"
            {
                place.Picks = picks; place.Drawer = drawer; place.Bind(placeOwner);
                drawer.AfterField = place.AfterField;
            }
            else drawer.AfterField = null;
            drawer.DrawRoot(session.Document.Root);
        }
        Fdp.Presentation.Editing.StructTable.End();
    }

    /// <summary>The session's sector row, made once (the first frame): null when its params type carries no <see cref="SectorFieldsAttribute"/>.</summary>
    private static bool TrySectorRow(DrawerHolder holder, IEditSession session)
    {
        if (holder.SectorChecked) return true;
        var owner = ComponentEditDrawer.FieldsOwner(session.Document.Root)?.ClrType;
        holder.Sector = SectorPickRow.For(owner);
        holder.Point = holder.Sector is null ? PointPickRow.For(owner) : null;   // ⭐ CE-18077 (tutorial) — a type MARKED [PointFields] first
        if (holder.Sector is null && holder.Point is null) holder.Place = PlacePickRow.For(owner);   // ⭐ CE-15024 (drone) — bare X / Y / Z; ⚠ the same concept twice: to unify (NOTE_Coordinator_To_All_Lanes_Duplicate_Fixes_At_Merge)
        return true;
    }

    /// <summary>For rails (CE-4979): the session's <i>Sector</i> row, or null (no sector on its DTO, or before its first frame).</summary>
    public static SectorPickRow? SectorRowFor(IEditSession session) => Drawers.TryGetValue(session, out var h) ? h.Sector : null;

    /// <summary>For rails (CE-4970): the ONE drawer a session's form draws with, or null before its first frame.</summary>
    public static ComponentEditDrawer? DrawerFor(IEditSession session) => Drawers.TryGetValue(session, out var h) ? h.Drawer : null;

    private sealed class DrawerHolder { public bool SectorChecked; public SectorPickRow? Sector; public PlacePickRow? Place; public PointPickRow? Point; public ParamFieldNotes? Notes; public ComponentEditDrawer Drawer = null!; public IMapPickContext? Picks; public Fdp.Presentation.Editing.IParamBindContext? Binds; public Fdp.Presentation.Editing.Types.TypeCatalogue? Types; public IServiceProvider? Services; }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IEditSession, DrawerHolder> Drawers = new();

    /// <summary>⭐ CE-3384 — ONE drawer per session (it was built EVERY FRAME: its text cells, open flags and refusal lines lived one frame): rebuilt only when a host passes a different pick context / bind context / catalogue.
    /// ⭐ N-4: the params type's own defaults.</summary>
    private static ComponentEditDrawer DrawerOf(IEditSession session, IMapPickContext? picks, Fdp.Presentation.Editing.IParamBindContext? binds, Fdp.Presentation.Editing.Types.TypeCatalogue? types, IServiceProvider? services)
    {
        var h = Drawers.GetOrCreateValue(session);
        if (h.Drawer is null || !ReferenceEquals(h.Picks, picks) || !ReferenceEquals(h.Binds, binds) || !ReferenceEquals(h.Types, types) || !ReferenceEquals(h.Services, services))
        {
            h.Drawer = new ComponentEditDrawer(session, picks, paramBindContext: binds, types: types, services: services, defaults: Fdp.Presentation.Editing.TypeDefaults.For(session.Document.Root.ClrType));
            h.Picks = picks; h.Binds = binds; h.Types = types; h.Services = services;
        }
        return h.Drawer;
    }

    /// <summary>Commits <paramref name="session"/> and returns the assignment's JSON.</summary>
    public static string CommitToJson(IEditSession session, Type paramsType)
        => ToJson(session.Commit(), paramsType);

    /// <summary>A params value as the assignment's JSON (the parse side's options).</summary>
    public static string ToJson(object value, Type paramsType)
        => JsonSerializer.Serialize(value, paramsType, BehaviorParams.JsonOptions);
}

/// <summary>
/// ⭐ <c>CE-1023</c> (§7.6b F4) — one params form bound to a JSON its owner keeps (a mission task's <c>BehaviorParams</c>): the
/// session is reopened only when that JSON changes from OUTSIDE the form (a snapshot sync, another behaviour), and an edit comes
/// back as new JSON once — opening never rewrites the owner's JSON. No ImGui here; the owner draws <see cref="Session"/> with
/// <see cref="BehaviorParamsForm.DrawFields"/>.
/// </summary>
public sealed class BehaviorParamsEditor
{
    private readonly IComponentEditService _editService;
    private string? _source;      // the owner's JSON the session reflects
    private string? _committed;   // the session's value as JSON when last opened / committed

    public BehaviorParamsEditor(IComponentEditService editService)
        => _editService = editService ?? throw new ArgumentNullException(nameof(editService));

    /// <summary>The open session (null before the first <see cref="Sync"/> with a type).</summary>
    public IEditSession? Session { get; private set; }

    /// <summary>The params type the session edits.</summary>
    public Type? Type { get; private set; }

    /// <summary>Binds to <paramref name="type"/> and the owner's <paramref name="json"/>; reopens when either changed outside.</summary>
    public void Sync(Type? type, string? json)
    {
        if (type == null) { Close(); return; }
        if (Session != null && type == Type && (json == _source || json == _committed)) return;
        Close();
        Type     = type;
        Session  = BehaviorParamsForm.Open(_editService, type, json);
        _source  = json;
        _committed = BehaviorParamsForm.ToJson(BehaviorParamsForm.Hydrate(type, json), type);
    }

    /// <summary>The new JSON when the form was edited since the last call; null when nothing changed.</summary>
    public string? Edited()
    {
        if (Session is not { IsDirty: true } s || Type == null) return null;
        string json = BehaviorParamsForm.CommitToJson(s, Type);
        if (json == _committed) return null;
        _committed = json;
        _source    = json;
        return json;
    }

    private void Close()
    {
        Session?.Dispose();
        Session = null;
        Type = null;
        _source = _committed = null;
    }
}
