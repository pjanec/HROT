using Fdp.Presentation.Editing;
using Fdp.Toolkit.Replication;

namespace Hrot.Presentation.Facades;

/// <summary>
/// ⭐⭐ THE per-frame pick broker: adapts the async <see cref="Hrot.UI.Common.Facades.IMapPickService"/> to the
/// synchronous polling contract of <see cref="IMapPickContext"/> — one pick in flight, keyed by the field's
/// path, its result handed to whoever asks for that path. 📄 <c>docs/blueprints/DESIGN_Map_Picking_Unification.md</c> P4.
///
/// <para>Used by the component editor (path = the edit node's <c>JsonPath</c>, via
/// <c>ComponentReflector.EditPickerContext</c>) and by the mission panel (path = <c>$.tasks[i].Prop</c>, which owns one
/// over its per-frame service). ⛔ The mission panel's own copy of this state machine — and the
/// <c>IPickInteractionContext</c> it implemented — were deleted.</para>
/// </summary>
public sealed class MapPickBroker : IMapPickContext
{
    private readonly Func<Hrot.UI.Common.Facades.IMapPickService?> _pickService;

    private string? _pendingPath;
    private Task<int>? _entityPickTask;
    private Task<Fdp.Core.WorldPoint>? _locationPickTask;
    private Task<AreaLink>? _areaEditTask;   // ⭐ CE-4206 R2
    private Task<Fdp.Toolkit.Vis2D.Gizmos.PickedSector>? _sectorTask;   // ⭐ CE-4979

    /// <summary>A broker over a fixed pick service.</summary>
    public MapPickBroker(Hrot.UI.Common.Facades.IMapPickService pickService)
    {
        if (pickService == null) throw new ArgumentNullException(nameof(pickService));
        _pickService = () => pickService;
    }

    /// <summary>A broker over a service read at REQUEST time — for a host that receives it per frame (the mission
    /// panel's <c>DrawContent(service, pick)</c>). A request with no service available is ignored.</summary>
    public MapPickBroker(Func<Hrot.UI.Common.Facades.IMapPickService?> pickService)
        => _pickService = pickService ?? throw new ArgumentNullException(nameof(pickService));

    /// <summary>⭐ <c>CE-4206</c> R1 (F2) — the live reference scope the reference leaves read: set explicitly, else the pick service's
    /// (<see cref="Hrot.UI.Common.Facades.IMapPickService.References"/> — the canvas adapter builds one over the repository it holds).</summary>
    public Fdp.Toolkit.Scenario.LiveRefScope? References { get => _references ?? _pickService()?.References; set => _references = value; }
    private Fdp.Toolkit.Scenario.LiveRefScope? _references;

    /// <summary><c>true</c> while an entity pick is in flight (for any path).</summary>
    public bool IsEntityPickPending => _entityPickTask is { IsCompleted: false };

    /// <summary><c>true</c> while a location pick is in flight (for any path).</summary>
    public bool IsLocationPickPending => _locationPickTask is { IsCompleted: false };

    /// <summary>
    /// ⭐ <c>CE-1059</c> — the optional entity LIST: opens a searchable list narrowed by the presets and calls back with the
    /// chosen entity's network id (<see cref="Hrot.Presentation.Orders.EntityListSource.Opener"/>); answers <c>false</c> when it
    /// cannot open now. Null ⇒ no <c>List…</c> button. 📄 <c>docs/DESIGN_Orders_Params_Entity_Classes.md</c> §13.12 O3.
    /// </summary>
    /// ⭐ CE-18047 — the call back carries the network ids the chosen row stands for: one, or a part's several (<see cref="IMapPickContext.PartsPreset"/>).
    public Func<string[]?, Action<IReadOnlyList<int>>, bool>? EntityList { get; set; }

    private string? _groupPath;
    private IReadOnlyList<int> _group = Array.Empty<int>();

    /// <inheritdoc/>
    public bool TryConsumeEntityGroupPick(string jsonPath, out IReadOnlyList<int> networkIds)
    {
        networkIds = _group;
        if (_groupPath == null || _groupPath != jsonPath) return false;
        _groupPath = null;
        return true;
    }

    /// <inheritdoc/>
    public bool CanListEntities => EntityList != null;

    /// <inheritdoc/>
    /// <remarks>Nothing is pending while the list is open (the list has no cancel callback, so a pending state could hang);
    /// the choice lands as a COMPLETED entity pick for <paramref name="jsonPath"/>, consumed like a map pick.</remarks>
    public void RequestEntityListPick(string jsonPath, string[]? filterPresets)
    {
        var open = EntityList;
        if (open == null) return;
        open(filterPresets, chosen =>
        {
            if (chosen.Count == 0) return;
            if (chosen.Count > 1) { _groupPath = jsonPath; _group = chosen; return; }   // ⭐ CE-18047 — a part: several entities, consumed as a group
            _pendingPath      = jsonPath;
            _entityPickTask   = Task.FromResult(chosen[0]);
            _locationPickTask = null;
        });
    }

    /// <summary>
    /// ⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-174) — the optional TYPE chooser: opens the one type picker (<c>AddEntityAction.OpenTypePick</c>) on a gallery group
    /// with a title and a footer action, and calls back with the chosen TKB type; answers <c>false</c> when it cannot open now. Null ⇒ a form list offers no type add.
    /// </summary>
    public Func<string?, string, string, Action<long>, bool>? TypeList { get; set; }

    private string? _typePath;
    private long _type;

    /// <inheritdoc/>
    public bool CanPickTypes => TypeList != null;

    /// <inheritdoc/>
    /// <remarks>Like the entity list: nothing is pending while the gallery is open; the choice lands for <paramref name="jsonPath"/> and is consumed once.</remarks>
    public void RequestTypePick(string jsonPath, string? group, string title, string actionLabel)
    {
        var open = TypeList;
        if (open == null) return;
        open(group, title, actionLabel, type => { _typePath = jsonPath; _type = type; });
    }

    /// <inheritdoc/>
    public bool TryConsumeTypePick(string jsonPath, out long tkbType)
    {
        tkbType = 0;
        if (_typePath == null || _typePath != jsonPath) return false;
        tkbType = _type;
        _typePath = null;
        return true;
    }

    /// <inheritdoc/>
    public bool IsPickPendingFor(string jsonPath)
        => _pendingPath == jsonPath && (IsEntityPickPending || IsLocationPickPending || _areaEditTask is { IsCompleted: false } || _sectorTask is { IsCompleted: false });

    /// <inheritdoc/>
    public bool CanShowOnMap => _pickService()?.CanShowOnMap ?? false;

    private Fdp.Presentation.Editing.MapPreview? _preview;
    /// <summary>⭐ U-10 (DESIGN_Show_On_Map §2) — the map's preview service: the pick service's (its canvas'), or one set here (a rail).</summary>
    public Fdp.Presentation.Editing.MapPreview? Preview { get => _preview ?? _pickService()?.Preview; set => _preview = value; }

    /// <inheritdoc/>
    public void ShowOnMap(EntityRef entity) => _pickService()?.ShowOnMap(entity);

    /// <inheritdoc/>
    public void ShowOnMap(Fdp.Core.WorldPoint point) => _pickService()?.ShowOnMap(point);

    /// <summary>⭐ N-5 — the pick service's primary selection (the entity picker measures distance from it).</summary>
    public bool TryGetSelectionPosition(out Fdp.Core.WorldPoint position)
    {
        position = default;
        return _pickService() is { } s && s.TryGetSelectionPosition(out position);
    }

    /// <summary>⭐ CE-4973 — the pick service's primary selection id (the entity picker leaves it out).</summary>
    public bool TryGetSelectionId(out int networkId)
    {
        networkId = 0;
        return _pickService() is { } s && s.TryGetSelectionId(out networkId);
    }

    /// <inheritdoc/>
    public void RequestAreaEdit(string jsonPath, AreaLink start)
    {
        var service = _pickService();
        if (service == null) return;
        _pendingPath      = jsonPath;
        _areaEditTask     = service.EditAreaAsync(start);
        _entityPickTask   = null;
        _locationPickTask = null;
        _sectorTask       = null;
    }

    /// <inheritdoc/>
    public bool TryConsumeAreaEdit(string jsonPath, out AreaLink area)
    {
        area = default;
        if (_pendingPath != jsonPath || _areaEditTask is not { IsCompleted: true } task) return false;

        _pendingPath  = null;
        _areaEditTask = null;
        if (!task.IsCompletedSuccessfully) return false;   // cancelled (Esc) or faulted
        area = task.Result;
        return true;
    }

    /// <inheritdoc/>
    public void RequestSectorPick(string jsonPath, Fdp.Core.WorldPoint apex, bool withRange)
    {
        var service = _pickService();
        if (service == null) return;
        _pendingPath      = jsonPath;
        _sectorTask       = service.PickSectorAsync(apex, withRange);
        _entityPickTask   = null;
        _locationPickTask = null;
        _areaEditTask     = null;
    }

    /// <inheritdoc/>
    public bool TryConsumeSectorPick(string jsonPath, out Fdp.Toolkit.Vis2D.Gizmos.PickedSector sector)
    {
        sector = default;
        if (_pendingPath != jsonPath || _sectorTask is not { IsCompleted: true } task) return false;
        _pendingPath = null;
        _sectorTask  = null;
        if (!task.IsCompletedSuccessfully) return false;   // cancelled (Esc / right-click) or faulted
        sector = task.Result;
        return true;
    }

    /// <inheritdoc/>
    public void RequestEntityPick(string jsonPath, string[]? filterPresets)
    {
        var service = _pickService();
        if (service == null) return;
        _pendingPath      = jsonPath;
        _entityPickTask   = service.PickEntityAsync(filterPresets, Hrot.ScenarioEditor.Tools.PickPrompts.For("a unit", jsonPath));   // ⭐ B-17 P4 — the banner names the asking field
        _locationPickTask = null;
        _areaEditTask     = null;
        _sectorTask       = null;
    }

    /// <inheritdoc/>
    public void RequestLocationPick(string jsonPath)
    {
        var service = _pickService();
        if (service == null) return;
        _pendingPath      = jsonPath;
        _locationPickTask = service.PickLocalAsync(Hrot.ScenarioEditor.Tools.PickPrompts.For("a point", jsonPath));   // ⭐ B-17 P4 banner;  ⭐ S0 item 5: local metres, written as a PointLink
        _entityPickTask   = null;
        _areaEditTask     = null;
        _sectorTask       = null;
    }

    /// <inheritdoc/>
    /// <remarks>⭐ The picked entity's NETWORK id as an <see cref="EntityRef"/> — the form an authored field stores
    /// (<c>DESIGN_Entity_Reference.md</c> D5); a pick of an entity with no identity yields nothing.</remarks>
    public bool TryConsumeEntityPick(string jsonPath, out EntityRef picked)
    {
        picked = EntityRef.None;
        if (_pendingPath != jsonPath || _entityPickTask is not { IsCompleted: true } task) return false;

        _pendingPath    = null;
        _entityPickTask = null;
        if (!task.IsCompletedSuccessfully || task.Result <= 0) return false;   // cancelled, faulted, or no identity
        picked = new EntityRef(task.Result);
        return true;
    }

    /// <inheritdoc/>
    /// <summary>⭐ U-25 / S4 — a location pick that lands on a named Point stores the POINT (its position and its GUID, the chip's exact form — resolved once,
    /// SR-130); anywhere else, the coordinates as before. ⭐ Here, in the one broker every host's pickers go through, so every point picker offers named points.</summary>
    internal PointLink SnapToNamedPoint(Fdp.Core.WorldPoint at)
    {
        if (_pickService() is not { } svc) return new PointLink(at);
        int net = svc.NamedPointAt(new System.Numerics.Vector2(at.X, at.Y));
        return net > 0 && PointOf(net) is { } link ? link : new PointLink(NotUnderTheGround(at));
    }

    /// <summary>⭐ CE-15019 (found walking tutorial T67) — a picked place is never UNDER the ground: the 2-D map's click has no height (Z 0), and on land 3 m up that is a point inside the hill —
    /// a gunboat told to fire on a man there found no water that sees him and stayed. ⚠ Only raised: over the sea the bed lies lower and the point stays on the surface; a 3-D hit (a roof) is above.</summary>
    private Fdp.Core.WorldPoint NotUnderTheGround(Fdp.Core.WorldPoint at)
    {
        if (References?.World is not { } world || Fdp.Toolkit.World.WorldQuery.Of(world) is not { } terrain) return at;
        float ground = terrain.GroundHeightAt(at.X, at.Y);
        return ground > at.Z ? new Fdp.Core.WorldPoint(at.X, at.Y, ground) : at;
    }

    /// <summary>The named Point <paramref name="networkId"/> as a <see cref="PointLink"/> — its position and (when it has one) its GUID, the chip's exact form (resolved once, SR-130); null when it is not in the world. ONE
    /// conversion for a click on the point (<see cref="SnapToNamedPoint"/>) and a choice from the Points list.</summary>
    private PointLink? PointOf(int networkId)
    {
        if (References is not { } refs) return null;
        var point = new EntityRef(networkId);
        if (!refs.TryPositionOf(point, out var where)) return null;
        return refs.TryGuidOf(point, out var guid) ? new PointLink(where, Fdp.Core.RefSpec.ByExact(guid)) : new PointLink(where);
    }

    public bool TryConsumeLocationPick(string jsonPath, out PointLink location)
    {
        location = default;
        // ⭐ U-25 / S4 — a choice from the Points LIST completes as an ENTITY pick for this path: it is the named point's reference, the same PointLink a click on it gives
        if (_pendingPath == jsonPath && _entityPickTask is { IsCompleted: true } listed)
        {
            _pendingPath    = null;
            _entityPickTask = null;
            if (!listed.IsCompletedSuccessfully || listed.Result <= 0 || PointOf(listed.Result) is not { } chosen) return false;
            location = chosen;
            return true;
        }
        if (_pendingPath != jsonPath || _locationPickTask is not { IsCompleted: true } task) return false;

        _pendingPath      = null;
        _locationPickTask = null;
        if (!task.IsCompletedSuccessfully) return false;
        location = SnapToNamedPoint(task.Result);
        return true;
    }
}
