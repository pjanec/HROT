using System.Text.Json;
using Fdp.Interfaces;
using Hrot.Common.Constants;
using Hrot.Common.Interactions;
using Hrot.Core.Mission;
using Hrot.UI.Common.Facades;
using NodeEditor.Core.Interfaces;
using NodeEditor.UI.Picker;
using Fdp.Core.Serialization;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐ <c>CE-1017</c> S3 — the empty-map <c>Add Entity ▸ Friendly… · Hostile… · Neutral… · ─ · Map Graphics…</c>
/// submenu: each item opens the type picker and the pick ARMS that type's placement tool. 📄
/// docs/DESIGN_Add_Entity_Picker.md D4, D6, D9, sequence in §3.
///
/// <para>🔒 D9 — offered on CAPABILITY: a host that has a TKB, a picker (its <see cref="PickerRegistry.OpenPicker"/>) and an
/// <see cref="ISpawnController"/> (the shared adapter) gets the submenu; one without them gets nothing, not a dead
/// item. While authoring is suspended (Preview, loading) the submenu is shown greyed with its reason.</para>
///
/// <para>⭐ Built by <c>MapInteractionPack</c> from <c>MapInteractionContext.AddEntity</c>, so every map host gets the
/// same one. The three dependencies are resolved at CALL time — hosts build their spawn adapter after the map.</para>
/// </summary>
[Fdp.Core.NotState("menu action; delegates and ids fixed at construction")]
public sealed class AddEntityAction
{
    private readonly Func<ITkbDatabase?> _tkb;
    private readonly Func<Action<PickerRequest, Action<PickerResult>>?> _openPicker;
    private readonly Func<ISpawnController?> _spawn;
    private readonly Func<string?> _suspendedReason;
    private readonly Func<GalleryData?> _gallery;
    private readonly Func<IReadOnlyList<TerrainPick>>? _terrain;   // ⭐ Terrain authoring U-1 — the recipes / templates of the terrain groups (null ⇒ this host offers none)
    private readonly Func<IReadOnlyList<string>>? _macros;   // ⭐ CE-4210 MA-7 — the macro files offered beside the types (null ⇒ this host offers none)

    /// <summary>⭐ CE-4953 (W-1) — the picker's <i>with its men</i> switch: one per action, so it is remembered for the session (default ON).</summary>
    public WithItsMenSwitch WithItsMen { get; } = new();

    /// <summary>⭐ Terrain authoring U-1 — the group the gallery opens on (null ⇒ <i>All</i>); a rail opens it on <i>Blocks</i>.</summary>
    public string? InitialGroup { get; set; }

    /// <summary>⭐ CE-4142 — the id of the footer action that arms the tool (the gallery's default, <i>Place on map</i>).</summary>
    public const string PlaceActionId = "place";

    /// <summary>Creates the action. <paramref name="suspendedReason"/> returns why authoring is suspended now
    /// (e.g. <c>"Authoring is suspended in Preview."</c>), or null when it is not.</summary>
    public AddEntityAction(Func<ITkbDatabase?> tkb, Func<Action<PickerRequest, Action<PickerResult>>?> openPicker,
                           Func<ISpawnController?> spawn, Func<string?>? suspendedReason = null, Func<GalleryData?>? gallery = null,
                           Func<IReadOnlyList<string>>? macros = null, Func<IReadOnlyList<TerrainPick>>? terrain = null)
    {
        _terrain = terrain;
        _macros = macros;
        _gallery = gallery ?? (static () => null);
        _tkb = tkb ?? throw new ArgumentNullException(nameof(tkb));
        _openPicker = openPicker ?? throw new ArgumentNullException(nameof(openPicker));
        _spawn = spawn ?? throw new ArgumentNullException(nameof(spawn));
        _suspendedReason = suspendedReason ?? (static () => null);
    }

    /// <summary>True when this host can service the submenu right now (all three dependencies present).</summary>
    public bool IsAvailable => _tkb() is not null && _openPicker() is not null && _spawn() is not null;

    /// <summary>Why the submenu is greyed now, or null.</summary>
    public string? SuspendedReason => _suspendedReason();

    /// <summary>Registers the four action ids on <paramref name="actions"/>.</summary>
    public void RegisterOn(GlobalActionRegistry actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        foreach (int id in new[] { GlobalActionIds.AddEntityFriendly, GlobalActionIds.AddEntityHostile,
                                   GlobalActionIds.AddEntityNeutral, GlobalActionIds.AddMapGraphic })
        {
            int captured = id;
            actions.Register(captured, (_, _) => Open(captured));
        }
    }

    /// <summary>The side an action id stands for; null for <see cref="GlobalActionIds.AddMapGraphic"/>.</summary>
    public static eForceIdentifier? SideOf(int actionId) => actionId switch
    {
        GlobalActionIds.AddEntityFriendly => eForceIdentifier.FORCE_FRIENDLY,
        GlobalActionIds.AddEntityHostile  => eForceIdentifier.FORCE_OPPOSING,
        GlobalActionIds.AddEntityNeutral  => eForceIdentifier.FORCE_NEUTRAL,
        _                                 => null,
    };

    /// <summary>Opens the picker for <paramref name="actionId"/>; returns false when the host cannot service it
    /// or authoring is suspended (nothing opens).</summary>
    public bool Open(int actionId, System.Numerics.Vector2? anchorScreen = null)
    {
        if (SuspendedReason is not null) return false;
        var tkb = _tkb(); var openPicker = _openPicker(); var spawn = _spawn();
        if (tkb is null || openPicker is null || spawn is null) return false;

        var side = SideOf(actionId);
        openPicker(RequestFor(tkb, actionId, anchorScreen), result => Place(spawn, result, side, tkb, WithItsMen));
        return true;
    }

    /// <summary>The ONE handling of a picked type: arm its placement on the map (a macro its own tool).</summary>
    private static void Place(ISpawnController spawn, PickerResult result, eForceIdentifier? side, ITkbDatabase? tkb = null, WithItsMenSwitch? men = null)
    {
        // The gallery's footer has one action, Place on map (also Enter / double-click); the tree has no actions (ActionId null).
        if (result.ActionId is not null && result.ActionId != PlaceActionId) return;
        if (result.First?.Tag is EntityTypeEntry e)
        {
            if (e.Terrain is { } terrain) PlacementToolRegistry.ArmTerrain(spawn, terrain, side ?? eForceIdentifier.FORCE_NEUTRAL);   // ⭐ Terrain authoring U-2 — a block / house: no side; ⭐ CE-13305 — a station post has one
            else if (e.MacroPath is { } macro) PlacementToolRegistry.ArmMacro(spawn, macro, side ?? eForceIdentifier.FORCE_NEUTRAL);   // ⭐ CE-4210 MA-7
            else
            {
                // ⭐ CE-4953 (W-1) — the switch ON and the type can have men ⇒ the placement carries the mark
                bool offered = men is not null && tkb is not null && tkb.TryGetByType((long)e.TkbType, out var t) && WithItsMenSwitch.Offered(t);
                PlacementToolRegistry.Arm(spawn, e.TkbType, side ?? eForceIdentifier.FORCE_NEUTRAL, offered && men!.On, asOneUnit: offered && men!.AsOneUnit);   // ⭐ CE-13182 — or as ONE stochastic unit
            }
        }
    }

    /// <summary>⭐ SD-S5e — the id of the type chooser's footer action (<see cref="OpenTypePick"/>).</summary>
    public const string ChooseActionId = "choose";

    /// <summary>
    /// ⭐⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-173/D-174, mockup devices-equip.svg panel 29) — the SAME gallery as a TYPE CHOOSER: opened on
    /// <paramref name="group"/> (the Kit list's <i>Devices</i>), titled <paramref name="title"/>, its footer action <paramref name="actionLabel"/> (<i>Equip</i>); the chosen type goes
    /// to <paramref name="chosen"/> — nothing is armed on the map. ⛔ Not a second picker: the request is <see cref="TypePickRequest"/>, built by the gallery's own builder.
    /// False when the host has no TKB, picker or gallery data, or authoring is suspended (nothing opens).
    /// </summary>
    public bool OpenTypePick(string? group, string title, string actionLabel, Action<long> chosen)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        if (SuspendedReason is not null) return false;
        var tkb = _tkb(); var openPicker = _openPicker(); var gallery = _gallery();
        if (tkb is null || openPicker is null || gallery is null) return false;
        openPicker(TypePickRequest(tkb, gallery, group, title, actionLabel), result =>
        {
            if (result.ActionId is not null && result.ActionId != ChooseActionId) return;
            if (result.First?.Tag is EntityTypeEntry { Terrain: null, MacroPath: null } e) chosen(e.TkbType.Value);
        });
        return true;
    }

    /// <summary>⭐ SD-S5e — THE type chooser a <c>MapPickBroker.TypeList</c> takes: the map's own Add Entity action (read at OPEN time — hosts build the map after
    /// their brokers), so every host's Details forms open the same gallery. ⛔ One factory, so no host hand-builds its own (a rail counts the hosts that pass it).</summary>
    public static Func<string?, string, string, Action<long>, bool> Chooser(Func<AddEntityAction?> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        return (group, title, label, chosen) => action() is { } a && a.OpenTypePick(group, title, label, chosen);
    }

    /// <summary>⭐ SD-S5e — the request <see cref="OpenTypePick"/> opens: the gallery on <paramref name="group"/> with one footer action, disabled for what is not a type (a block, a macro).</summary>
    public static PickerRequest TypePickRequest(ITkbDatabase tkb, GalleryData gallery, string? group, string title, string actionLabel)
        => BuildGalleryRequest(tkb, eForceIdentifier.FORCE_NEUTRAL, null, gallery, initialGroup: group, title: title, contextKey: "add-entity/type-choice", devicesOnly: group is not null && group == gallery.Groups.DevicesName, actions: new[]
        {
            new PickerAction(ChooseActionId, actionLabel, IsDefault: true,
                             DisabledReason: e => e?.Tag is EntityTypeEntry { Terrain: null, MacroPath: null } ? null : "Choose a type."),
        });

    /// <summary>⭐ L-13 / CE-4313 (LC-5) — <i>New group…</i> (the ORBAT): the SAME picker rooted at the units folder (a composite unit type comes EMPTY —
    /// its children are not auto-created), placed on the map like any entity. Returns false when the host cannot service it or authoring is suspended.</summary>
    public bool OpenNewGroup(eForceIdentifier side = eForceIdentifier.FORCE_FRIENDLY, System.Numerics.Vector2? anchorScreen = null)
    {
        if (SuspendedReason is not null) return false;
        var tkb = _tkb(); var openPicker = _openPicker(); var spawn = _spawn();
        if (tkb is null || openPicker is null || spawn is null) return false;
        openPicker(NewGroupRequest(tkb, side, anchorScreen), result => Place(spawn, result, side));
        return true;
    }

    /// <summary>The request <see cref="OpenNewGroup"/> opens: only the units folder, titled <i>New group</i>.</summary>
    public static PickerRequest NewGroupRequest(ITkbDatabase tkb, eForceIdentifier side, System.Numerics.Vector2? anchorScreen = null)
        => BuildRequest(tkb, side, anchorScreen, rootFolder: EntityTypeCatalog.UnitsFolder, gallery: null, title: "New group");

    /// <summary>⭐ CE-4142 — the request the menu item <paramref name="actionId"/> opens now (the gallery when this action holds gallery data,
    /// else the tree) — the one path <see cref="Open"/> uses, so a rail asserts what a host actually shows.</summary>
    public PickerRequest? RequestFor(int actionId, System.Numerics.Vector2? anchorScreen = null)
        => _tkb() is { } tkb ? RequestFor(tkb, actionId, anchorScreen) : null;

    private PickerRequest RequestFor(ITkbDatabase tkb, int actionId, System.Numerics.Vector2? anchorScreen)
        => BuildRequest(tkb, SideOf(actionId), anchorScreen, rootFolder: null, _gallery(), _macros?.Invoke(), terrain: _terrain?.Invoke(), initialGroup: InitialGroup, men: WithItsMen);

    /// <summary>The picker request for a side (or the map graphics when <paramref name="side"/> is null).</summary>
    public static PickerRequest BuildRequest(ITkbDatabase tkb, eForceIdentifier? side, System.Numerics.Vector2? anchorScreen = null)
        => BuildRequest(tkb, side, anchorScreen, rootFolder: null);

    /// <summary>
    /// ⭐ CE-1017 D9 — the same picker rooted at one catalog folder (<paramref name="rootFolder"/>, e.g.
    /// <see cref="EntityTypeCatalog.UnitsFolder"/> for the ExCon ORBAT's <i>New Unit</i>): only entries under it are offered.
    /// </summary>
    public static PickerRequest BuildRequest(ITkbDatabase tkb, eForceIdentifier? side, System.Numerics.Vector2? anchorScreen, string? rootFolder)
        => BuildRequest(tkb, side, anchorScreen, rootFolder, gallery: null);

    /// <summary>
    /// ⭐ CE-4142 GL4 — with a <paramref name="gallery"/> (and no <paramref name="rootFolder"/>) the request is the THUMBNAIL GALLERY: the Grid
    /// layout with the group sidebar (G1/G2), List ⇄ Thumbnails (G9), the side pane with facts and the footer action <i>Place on map</i> (G6),
    /// search over all groups (G7) and Recent &amp; favourites as the first group (G10). The side is chosen by the menu item that opened it (G5).
    /// 📄 docs/DESIGN_Add_Entity_Picker.md §2h. A null gallery, or a rooted request (the ExCon ORBAT's <i>New Unit</i>), is the DIS tree as before.
    /// </summary>
    public static PickerRequest BuildRequest(ITkbDatabase tkb, eForceIdentifier? side, System.Numerics.Vector2? anchorScreen, string? rootFolder, GalleryData? gallery, IReadOnlyList<string>? macros = null, string? title = null, IReadOnlyList<TerrainPick>? terrain = null, string? initialGroup = null, WithItsMenSwitch? men = null)
    {
        if (gallery is not null && rootFolder is not { Length: > 0 })
            return BuildGalleryRequest(tkb, side, anchorScreen, gallery, macros, terrain, initialGroup, men: men);
        var catalog = EntityTypeCatalog.Build(tkb, macros: macros, terrain: terrain);
        if (rootFolder is { Length: > 0 })
            catalog = catalog.Where(e => e.Category == rootFolder || e.Category.StartsWith(rootFolder + "/", StringComparison.Ordinal)).ToList();
        return new PickerRequest
        {
            ContextKey             = side is null ? "add-entity/graphics" : "add-entity/types",
            Title                  = title ?? TitleOf(side),
            Layout                 = PickerLayout.Tree,
            ItemsProvider          = () => EntityTypeCatalog.ToPickerEntries(catalog, sideBearing: side is not null),
            AnchorScreen           = anchorScreen,
            FoldSingleChildFolders = true,
            ShowPreview            = true,
        };
    }

    private static PickerRequest BuildGalleryRequest(ITkbDatabase tkb, eForceIdentifier? side, System.Numerics.Vector2? anchorScreen, GalleryData gallery, IReadOnlyList<string>? macros = null, IReadOnlyList<TerrainPick>? terrain = null, string? initialGroup = null,
                                                     string? title = null, PickerAction[]? actions = null, string? contextKey = null, WithItsMenSwitch? men = null, bool devicesOnly = false)
    {
        var catalog = EntityTypeCatalog.Build(tkb, gallery: gallery, macros: macros, terrain: terrain, symbolSide: SymbolSideOf(side), devicesOnly: devicesOnly);
        return new PickerRequest
        {
            ContextKey             = contextKey ?? (side is null ? "add-entity/gallery-graphics" : "add-entity/gallery-types"),   // its own remembered layout and tile size
            Title                  = title ?? TitleOf(side),
            Layout                 = PickerLayout.Grid,
            LayoutChoices          = new[] { PickerLayout.Tree, PickerLayout.Grid },   // List ⇄ Thumbnails
            ItemsProvider          = () => EntityTypeCatalog.ToPickerEntries(catalog, sideBearing: side is not null, gallery: true),
            AnchorScreen           = anchorScreen,
            FoldSingleChildFolders = true,
            DefaultSize            = new System.Numerics.Vector2(1100f, 700f),
            GroupSidebar           = new PickerGroupSidebar(gallery.Groups.SidebarOrder, gallery.Groups.RecentName) { Icons = GroupIcons, DimmedIcons = DimmedGroups },
            InitialGroup           = initialGroup,
            ShowSidePane           = true,
            SidePaneWidth          = 300f,
            DrawPaneAfterDefault   = true,
            DrawPane               = (entry, pane) => AddEntityPane.Draw(tkb, entry, pane, side, men),
            DrawFooterExtra        = men is null ? null : entry => men.DrawFooter(tkb, entry),   // ⭐ CE-4953 — the switch, left of Place on map
            Actions                = actions ?? new[]
            {
                new PickerAction(PlaceActionId, "Place on map", IsDefault: true,
                                 DisabledReason: e => e?.Tag is EntityTypeEntry t ? t.DisabledReason : "Choose something to place."),
            },
        };
    }

    /// <summary>⭐ CE-4967 (W-2) — the frame of a unit's symbol tile: the menu's side (friend blue · hostile red · neutral green), unknown (yellow) for the side-less.</summary>
    internal static GizmoMap.Contracts.Symbology.SymbolAffiliation SymbolSideOf(eForceIdentifier? side) => side switch
    {
        eForceIdentifier.FORCE_FRIENDLY => GizmoMap.Contracts.Symbology.SymbolAffiliation.Friend,
        eForceIdentifier.FORCE_OPPOSING => GizmoMap.Contracts.Symbology.SymbolAffiliation.Hostile,
        eForceIdentifier.FORCE_NEUTRAL  => GizmoMap.Contracts.Symbology.SymbolAffiliation.Neutral,
        _                               => GizmoMap.Contracts.Symbology.SymbolAffiliation.Unknown,
    };

    private static string TitleOf(eForceIdentifier? side) => side switch
    {
        eForceIdentifier.FORCE_FRIENDLY => "Add Friendly Entity",
        eForceIdentifier.FORCE_OPPOSING => "Add Hostile Entity",
        eForceIdentifier.FORCE_NEUTRAL  => "Add Neutral Entity",
        _                               => "Add Map Graphic",
    };

    /// <summary>The submenu as a context-menu JSON item (the <c>ContextMenuAdapter</c> shape): greyed with
    /// <paramref name="suspendedReason"/> in its label when authoring is suspended.</summary>
    public static object MenuItem(string? suspendedReason)
    {
        bool enabled = suspendedReason is null;
        return new
        {
            label = enabled ? "Add Entity" : $"Add Entity ({suspendedReason})",
            enabled,
            children = new object[]
            {
                new { id = GlobalActionIds.AddEntityFriendly, label = "Friendly..." },
                new { id = GlobalActionIds.AddEntityHostile,  label = "Hostile..." },
                new { id = GlobalActionIds.AddEntityNeutral,  label = "Neutral..." },
                new { separator = true },
                new { id = GlobalActionIds.AddMapGraphic,     label = "Map Graphics..." },
            },
        };
    }

    /// <summary>Serializes a menu item list for <c>CanvasContextMenuState.MenuJson</c>.</summary>
    public static string ToJson(IEnumerable<object> items) => JsonSerializer.Serialize(items, FdpJsonOptionsRegistry.DefaultRelaxed);

    /// <summary>⭐ Terrain authoring (mockup 2) — the coloured icon of each gallery group: the six terrain groups from the one icon table, the existing groups as the mockup draws them (their own hue, at half strength).</summary>
    public static readonly IReadOnlyDictionary<string, NodeEditor.Core.Widgets.IconGlyph> GroupIcons = new Dictionary<string, NodeEditor.Core.Widgets.IconGlyph>(StringComparer.Ordinal)
    {
        [TerrainPickCatalog.Blocks] = NodeEditor.Core.Widgets.Icons.Get("terrain/block"),
        [TerrainPickCatalog.Buildings] = NodeEditor.Core.Widgets.Icons.Get("terrain/buildings"),
        [TerrainPickCatalog.Stations] = new("\uf0f8", NodeEditor.Core.Widgets.IconPalette.Green),   // ⭐ CE-13305 — the hospital glyph
        [TerrainPickCatalog.Vegetation] = NodeEditor.Core.Widgets.Icons.Get("terrain/vegetation"),
        [TerrainPickCatalog.Walls] = NodeEditor.Core.Widgets.Icons.Get("terrain/walls"),
        [TerrainPickCatalog.Clutter] = NodeEditor.Core.Widgets.Icons.Get("terrain/clutter"),
        [TerrainPickCatalog.Water] = NodeEditor.Core.Widgets.Icons.Get("terrain/water"),
        ["Recent & favourites"] = new(Fdp.Presentation.Fonts.IconsFontAwesome6.Star, NodeEditor.Core.Widgets.IconPalette.Amber),
        ["Soldiers"] = new(Fdp.Presentation.Fonts.IconsFontAwesome6.PersonRifle, NodeEditor.Core.Widgets.IconPalette.Blue),
        ["Ground vehicles"] = new(Fdp.Presentation.Fonts.IconsFontAwesome6.GroundVehicle, NodeEditor.Core.Widgets.IconPalette.Blue),
        ["Aircraft"] = new(Fdp.Presentation.Fonts.IconsFontAwesome6.Plane, NodeEditor.Core.Widgets.IconPalette.Blue),
        ["Weapon systems"] = new("\uf05b", NodeEditor.Core.Widgets.IconPalette.Blue),
        ["Units"] = new(Fdp.Presentation.Fonts.IconsFontAwesome6.Users, NodeEditor.Core.Widgets.IconPalette.Blue),
        ["Civilians"] = new("\uf007", NodeEditor.Core.Widgets.IconPalette.Blue),
        ["Animals"] = new("\uf1b0", NodeEditor.Core.Widgets.IconPalette.Blue),   // CE-4958 (U-7): the paw — animals are not Soldiers
        ["Tactical symbols"] = new(Fdp.Presentation.Fonts.IconsFontAwesome6.Flag, NodeEditor.Core.Widgets.IconPalette.Teal),
        ["Areas & routes"] = new(Fdp.Presentation.Fonts.IconsFontAwesome6.DrawPolygon, NodeEditor.Core.Widgets.IconPalette.Teal),
        ["Props"] = new(Fdp.Presentation.Fonts.IconsFontAwesome6.Cubes, NodeEditor.Core.Widgets.IconPalette.Grey),
        ["Macros"] = NodeEditor.Core.Widgets.Icons.Get("orbat/scenario"),
        ["Other"] = new("\uf128", NodeEditor.Core.Widgets.IconPalette.Grey),
    };

    /// <summary>The groups whose icons draw at half strength — everything but the six terrain groups (the mockup's "unchanged context").</summary>
    public static readonly IReadOnlySet<string> DimmedGroups = new HashSet<string>(GroupIcons.Keys.Where(k => !TerrainPickCatalog.Groups.Contains(k)), StringComparer.Ordinal);
}
