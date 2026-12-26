using Fdp.Toolkit.Replication;

namespace Fdp.Presentation.Editing
{
    /// <summary>
    /// ⭐⭐ THE pick context: brokers async map/entity pick requests between an editing surface — the component editor
    /// and the mission panel — and the application's map pick service (<c>DESIGN_Map_Picking_Unification.md</c> P4;
    /// the mission panel's own <c>IPickInteractionContext</c> was deleted).
    /// Requests are keyed on the stable <c>EditNode.JsonPath</c> so pending picks
    /// survive a <c>RebuildDocument</c> call.
    /// </summary>
    public interface IMapPickContext
    {
        /// <summary>⭐ U-25 / S4 — the entity-list preset that narrows the list to the scenario's named <b>Points</b> (TKB type 8816): a host's list opener reads <c>tkb:&lt;type&gt;</c> as "only entities of that TKB type".</summary>
        public const string NamedPointsPreset = "tkb:8816";

        /// <summary>Returns <see langword="true"/> if a pick is currently in flight for the given path.</summary>
        bool IsPickPendingFor(string jsonPath);

        /// <summary>Initiates an entity pick for the field at <paramref name="jsonPath"/>.</summary>
        void RequestEntityPick(string jsonPath, string[]? filterPresets);

        /// <summary>Initiates a world-location pick for the field at <paramref name="jsonPath"/>.</summary>
        void RequestLocationPick(string jsonPath);

        /// <summary>
        /// Attempts to consume a completed entity pick.
        /// Returns <see langword="true"/> and sets <paramref name="picked"/> — the picked entity's NETWORK id, the form an
        /// authored field stores (<c>DESIGN_Entity_Reference.md</c> D1) — when a result is available.
        /// </summary>
        bool TryConsumeEntityPick(string jsonPath, out EntityRef picked);

        /// <summary>
        /// Attempts to consume a completed location pick.
        /// Returns <see langword="true"/> and sets <paramref name="location"/> (local metres, S0 item 5 / SR-135) when a
        /// result is available.
        /// </summary>
        bool TryConsumeLocationPick(string jsonPath, out Fdp.Toolkit.Replication.PointLink location);

        /// <summary>
        /// ⭐ <c>CE-1059</c> — <see langword="true"/> when this context can also offer the operator a searchable LIST of entities
        /// (the drawer then shows <c>List…</c> beside <c>Pick Entity</c>). The chosen entity arrives through the same
        /// <see cref="TryConsumeEntityPick"/>. 📄 <c>docs/DESIGN_Orders_Params_Entity_Classes.md</c> §13.12 O3.
        /// </summary>
        bool CanListEntities => false;

        /// <summary>⭐ <c>CE-1059</c> — opens the entity list for the field at <paramref name="jsonPath"/>, narrowed by
        /// <paramref name="filterPresets"/> as a map pick is. A no-op where <see cref="CanListEntities"/> is false.</summary>
        void RequestEntityListPick(string jsonPath, string[]? filterPresets) { }

        /// <summary>⭐ CE-18047 — a <see cref="RequestEntityListPick"/> preset: the list also offers PARTS of a unit that are no entity of their own (a squad's fire teams). Choosing one answers several entities at
        /// once, through <see cref="TryConsumeEntityGroupPick"/>; every other row still answers one, as before. ⛔ Only a field that can take several may ask.</summary>
        public const string PartsPreset = "parts";

        /// <summary>⭐ CE-18047 — the entities (network ids, two or more) a chosen PART stands for; false when none was chosen for <paramref name="jsonPath"/>. Consumed once.</summary>
        bool TryConsumeEntityGroupPick(string jsonPath, out System.Collections.Generic.IReadOnlyList<int> networkIds) { networkIds = System.Array.Empty<int>(); return false; }

        /// <summary>⭐ SD-S5e (DESIGN_Simulated_Devices §3.10b D-174) — <see langword="true"/> when this context can open the ONE type picker (the Add Entity gallery) as a
        /// CHOOSER: a form list's <i>Equip…</i> picks a TYPE, not an entity. False (the default) for a host with no gallery: the list then offers no type add.</summary>
        bool CanPickTypes => false;

        /// <summary>⭐ SD-S5e — opens the type picker for the list at <paramref name="jsonPath"/> on <paramref name="group"/> (a gallery group, e.g. <i>Devices</i>; null ⇒ All),
        /// titled <paramref name="title"/>, its footer action <paramref name="actionLabel"/>. The chosen type arrives through <see cref="TryConsumeTypePick"/>. A no-op where
        /// <see cref="CanPickTypes"/> is false.</summary>
        void RequestTypePick(string jsonPath, string? group, string title, string actionLabel) { }

        /// <summary>⭐ SD-S5e — the type chosen for <paramref name="jsonPath"/>, once (consumed).</summary>
        bool TryConsumeTypePick(string jsonPath, out long tkbType) { tkbType = 0; return false; }

        /// <summary>
        /// ⭐ <c>CE-4206</c> R1 (DESIGN_Map_Picking_Unification §6.2, F2) — the LIVE reference scope of the world this surface edits: the names, GUIDs and keys the
        /// reference leaves (<c>EntityLink</c>, <c>PointLink</c>) show and write. <see langword="null"/> (the default) for a host with no repository
        /// (ExCon over DDS): the leaves then draw the plain forms, honestly.
        /// </summary>
        Fdp.Toolkit.Scenario.LiveRefScope? References => null;

        /// <summary>⭐ <c>CE-4206</c> R2 (F6) — starts editing the AREA SHAPE at <paramref name="jsonPath"/> on the map, from <paramref name="start"/> (circle / rectangle; anything else
        /// places a new circle). A no-op where the host cannot.</summary>
        void RequestAreaEdit(string jsonPath, Fdp.Toolkit.Replication.AreaLink start) { }

        /// <summary>⭐ U-10 / M2 (DESIGN_Show_On_Map §2) — the map's preview service: a row whose type has a place (<see cref="MapPreviews.Has"/>) draws the ⌖,
        /// hover previews, click pins. <see langword="null"/> (the default) for a host with no map: no ⌖.</summary>
        MapPreview? Preview => null;

        /// <summary>⭐ <c>CE-4206</c> R3 (F8) — this context can centre the map on a value (the leaves then draw <i>Show on map</i>).</summary>
        bool CanShowOnMap => false;

        /// <summary>⭐ <c>CE-4206</c> R3 (F8) — centres the map on the entity <paramref name="entity"/> (the map menu's Center View move). A no-op where <see cref="CanShowOnMap"/> is false.</summary>
        void ShowOnMap(Fdp.Toolkit.Replication.EntityRef entity) { }

        /// <summary>⭐ <c>CE-4206</c> R3 (F8) — centres the map on the point <paramref name="point"/> (local metres).</summary>
        void ShowOnMap(Fdp.Core.WorldPoint point) { }

        /// <summary>⭐ <c>CE-4206</c> R2 — a finished area edit for <paramref name="jsonPath"/>, once. <see langword="false"/> while none is ready (or it was cancelled).</summary>
        bool TryConsumeAreaEdit(string jsonPath, out Fdp.Toolkit.Replication.AreaLink area) { area = default; return false; }

        /// <summary>⭐ CE-4979 (walk 6 S-1) — starts a SECTOR pick for the form at <paramref name="jsonPath"/> around <paramref name="apex"/> (the order's Position): the left
        /// edge, the right edge and, with <paramref name="withRange"/>, the outer range, drawn live on the map. A no-op where the host cannot.</summary>
        void RequestSectorPick(string jsonPath, Fdp.Core.WorldPoint apex, bool withRange) { }

        /// <summary>⭐ CE-4979 — a finished sector pick for <paramref name="jsonPath"/>, once. <see langword="false"/> while none is ready (or it was cancelled).</summary>
        bool TryConsumeSectorPick(string jsonPath, out Fdp.Toolkit.Vis2D.Gizmos.PickedSector sector) { sector = default; return false; }

        /// <summary>⭐ N-5 (DESIGN_Struct_Editor §5) — where the host's selection stands: the entity picker's distance column measures from it. False ⇒ no distances.</summary>
        bool TryGetSelectionPosition(out Fdp.Core.WorldPoint position) { position = default; return false; }

        /// <summary>⭐ CE-4973 (LC-47) — the network id of the host's primary selection: the unit whose form is being filled, so the entity picker does not offer it as its
        /// own target (a man was offered himself as his Attack target). False ⇒ nothing excluded.</summary>
        bool TryGetSelectionId(out int networkId) { networkId = 0; return false; }
    }
}
