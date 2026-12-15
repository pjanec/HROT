using Hrot.Common;

namespace Hrot.ScenarioEditor.Tools
{
    /// <summary>
    /// ⭐⭐ <b>The tool vocabulary, and its bridge to the legacy <see cref="EditorTool"/> enum.</b>
    /// 📄 <c>docs/UX/UX_Feature_Tool_Model.md</c> §4.
    ///
    /// <para>🔒 <c>Q27</c> ruling D — <i>"an action activates a tool; a tool is not an action"</i>. ⇒ these
    /// ids are the TOOL vocabulary and are deliberately NOT <c>GlobalActionId</c>s.</para>
    ///
    /// <para>⚠⚠ <b><see cref="EditorTool"/> is NOT retired here, and that is deliberate.</b> It is the
    /// wire form of <c>ActivateEditorToolEvent</c>, which both hosts publish and which
    /// <c>PresentationComponentRegistry</c> registers. ⛔ Retiring it is a separate change with its own
    /// blast radius; this slice adds a vocabulary beside it and maps between them in ONE place, so there is
    /// no second mapping to drift. ⭐ Its own header already records that the enum is *"the surviving
    /// vocabulary of a deleted architecture"* — that stays true and is `UXI-07`'s later business.</para>
    /// </summary>
    public static class ScenarioToolIds
    {
        /// <summary>🔒 The NULL modal tool — a real state, not a dead case. <c>Q27</c>, and it supersedes
        /// <c>UXI-02</c>'s proposal to delete the dead <c>Select</c> button.</summary>
        public const string Select  = "scenario.select";

        /// <summary>Entity placement / spawn mode.</summary>
        public const string Spawn   = "scenario.spawn";

        /// <summary>Vertex edit on an <c>EditablePolyline</c>.</summary>
        public const string Edit    = "scenario.edit";

        /// <summary>Waypoint edit on a <c>RoutePlan</c>.</summary>
        public const string Route   = "scenario.route";
        /// <summary>⭐ W-1 / P-8 8d-2 — a unit's mission plan: drag a task's marker to move its place (<c>MissionPlanEditGizmo</c>).</summary>
        public const string Plan    = "scenario.plan";

        /// <summary>Measurement line.</summary>
        public const string Measure = "scenario.measure";

        /// <summary>⭐ CE-3171 — the RTS command tool: LMB selects, RMB moves the selection or attacks a hostile
        /// (docs/DESIGN_Entity_Control.md §8a).</summary>
        public const string RtsCommand = "orders.rtsCommand";

        /// <summary>Entity rotation.</summary>
        public const string Rotate  = "scenario.rotate";

        // ── UXI-07 step 4a — the modal interactions that used to arm the arbiter DIRECTLY ─────────
        //
        // ⭐⭐ These are TOOLS by Q27's definition — "at most one active tool requiring focus per
        //    subsystem" — even though none of them belongs on the toolbar. 🔒 That is exactly why
        //    ToolDescriptor.ShowOnToolbar defaults to FALSE: the user's ruling, "tools do not
        //    necessarily need to be shown on the toolbar — this must be optional."
        // ⛔ They were NOT tool ids before because they were never routed through an arbiter; §4.8's
        //    inventory is what turned them from "adapter internals" into named modals.

        /// <summary>Zone obstacle placement — <c>IZoneAuthoringController.StartObstaclePlacementMode</c>.</summary>
        public const string PlaceObstacle = "scenario.place.obstacle";


        /// <summary>Area (polygon) authoring — <c>ISpawnController.StartAreaAuthoringMode</c>.</summary>
        public const string PlaceArea = "scenario.place.area";

        /// <summary>Route (waypoint sequence) authoring — <c>ISpawnController.StartRouteAuthoringMode</c>.</summary>
        public const string PlaceRoute = "scenario.place.route";

        /// <summary>
        /// ⭐⭐ <c>E5</c> — terrain-zone authoring: <c>ISpawnController.StartZoneAuthoringMode</c>.
        ///
        /// <para>⭐ Deliberately its OWN id rather than a parameter on <see cref="PlaceArea"/>: an
        /// arbiter tells tools apart BY ID, so sharing one would make "draw area" and "draw zone"
        /// indistinguishable to the toolbar, to <c>ActiveModal</c>, and to whatever cancels one of them.
        /// ⛔ Same mechanism (<c>AreaAuthoringArm</c>), different <c>TkbType</c> — 📄 design §2.1:
        /// <c>TkbType</c> is THE discriminator.</para>
        /// </summary>
        public const string PlaceZone = "scenario.place.zone";

        // ── UXI-07 step 4b — the PICKERS ─────────────────────────────────────────────────────────
        //
        // ⭐⭐⭐ These are INTERRUPTIONS, not switches: they are pushed with ToolController.PushModal so
        //    the tool underneath is SUSPENDED and resumes when the pick finishes. ⛔ Activating them
        //    would DESTROY a half-drawn route instead of pausing it — §4.8's measured reason 4b could
        //    not be built before PushModal existed.

        /// <summary>Pick one world location — <c>IMapPickService.PickLocationAsync</c>.</summary>
        public const string PickLocation = "scenario.pick.location";

        /// <summary>⭐ CE-6500 — pick TWO world points in one gesture (A, then B) — <c>IMapPickService.PickSegmentAsync</c>.</summary>
        public const string PickSegment = "scenario.pick.segment";

        /// <summary>⭐ CE-4979 — pick a SECTOR around a fixed apex (left edge, right edge, optionally the outer range) — <c>IMapPickService.PickSectorAsync</c>.</summary>
        public const string PickSector = "scenario.pick.sector";

        /// <summary>Pick one entity — <c>IMapPickService.PickEntityAsync</c>.</summary>
        public const string PickEntity = "scenario.pick.entity";

        /// <summary>Box-select entities — <c>IMapPickService.PickAreaEntitiesAsync</c>.</summary>
        public const string PickArea = "scenario.pick.area";

        /// <summary>
        /// ⛔ SUPERSEDED (CE-4206 R2) — was: drag a spatial BOUNDS rectangle (<c>ISpatialPickerContext.RequestBoundingBoxPick</c>, deleted); the search area is now <see cref="EditAreaShape"/>. Unused; kept with <c>BoundingBoxPickerGizmo</c> pending a design-corpus check.
        /// ⚠ Deliberately distinct from <see cref="PickArea"/>: same gesture, different meaning and a
        /// different result. <c>PickArea</c> returns the ENTITIES inside the box; this returns the BOX,
        /// as a search filter. ⛔ Collapsing them would make one of the two lie about what it yields.
        /// </summary>
        public const string PickBounds = "scenario.pick.bounds";

        /// <summary>⭐ CE-4206 R2 — edit an <c>AreaLink</c> SHAPE (circle / rectangle) with handles — <c>IMapPickService.EditAreaAsync</c>.</summary>
        public const string EditAreaShape = "scenario.edit.areashape";

        /// <summary>
        /// The ONE mapping from the legacy enum to the tool vocabulary. ⛔ If a second one appears, that is
        /// the duplication this issue exists to remove.
        /// </summary>
        public static string ForEditorTool(EditorTool tool) => tool switch
        {
            EditorTool.Select  => Select,
            EditorTool.Spawn   => Spawn,
            EditorTool.Edit    => Edit,
            EditorTool.Route   => Route,
            EditorTool.Measure => Measure,
            EditorTool.Rotate  => Rotate,
            EditorTool.Plan    => Plan,
            _                  => tool.ToString(),
        };
    }
}
