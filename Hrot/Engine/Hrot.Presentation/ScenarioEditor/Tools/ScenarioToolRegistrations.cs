using System;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Systems;
using Fdp.Toolkit.Replication.Attributes;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Vis2D.Abstractions;
using Hrot.Common;
using Hrot.Map.Common.Components;
using Hrot.ScenarioEditor.Gizmos;

namespace Hrot.ScenarioEditor.Tools
{
    /// <summary>
    /// ⭐⭐⭐ <b><c>UXI-07</c> step 3b — WHAT the six map tools DO, registered onto a host's arbiter.</b>
    /// 📄 <c>docs/UX/UX_Feature_Tool_Model.md</c> §4 · §4.7c.
    ///
    /// <para>🔒 <b>This split IS <c>Q26</c> constraint 3</b>, quoted in
    /// <c>Architect_Question_27_Tool_Model.md</c>: <i>"a tool descriptor is shared; its activation is
    /// host-bound."</i> ⇒ <b>the DESCRIPTORS and the bodies live here, once</b>; the RESOLVERS that bind
    /// them to a host's selection, gizmo systems and spawn adapter are arguments.</para>
    ///
    /// <para>⛔⛔ <b>Why this is not a method on <c>ToolActivationDrainSystem</c> any more.</b> 📐 Measured
    /// <c>2026-09-09</c>: <c>MapInteractionPack.Build</c> is called by <b>FIVE</b> hosts — IG, CGF,
    /// ReplayBrowser, SimHost and the Editor — but only CGF and the Editor compose
    /// <c>ScenarioEditorModule.InteractionDeps</c> and therefore the drain. ⇒ putting the registrations
    /// inside the drain made the tool set reachable on two hosts out of five, and the other three
    /// hand-rolled the same gizmos inline (the <c>D′</c> idiom: <c>IgApplication.cs</c> ×3,
    /// <c>SimHostApp.cs</c>, <c>SimHostVisualization.cs</c>).</para>
    ///
    /// <para>🔒 <b>And that is a user ruling, not a preference</b> (<c>2026-08-10</c>, in <c>Q27</c>'s
    /// standing rulings): <i>"all map subsystems share the FULL tool set; differences are data
    /// availability or host rules, never set membership"</i> ⇒ <b>do not design a per-subsystem
    /// whitelist.</b> ⭐ A host that cannot service a tool still REGISTERS it and reports why when it is
    /// activated — which is what the <c>Unserviceable</c> outcome is for (ruling 49).</para>
    /// </summary>
    public static class ScenarioToolRegistrations
    {
        /// <summary>
        /// Register the six map tools on <paramref name="controller"/>.
        /// </summary>
        /// <param name="controller">The host's arbiter — <c>MapInteraction.Tools</c>.</param>
        /// <param name="world">
        /// ⚠⚠ A RESOLVER, not the world. The arms run at activation time, which is later than
        /// registration; on a host that rebuilds or tears down its world a captured instance would go
        /// stale silently. ⛔ Returning <see langword="null"/> makes every entity tool report rather than
        /// throw.
        /// </param>
        /// <param name="gizmos">The entity-scoped arbiter. <see langword="null"/> ⇒ those tools report.</param>
        /// <param name="globalGizmos">The non-entity arbiter. <see langword="null"/> ⇒ Measure reports.</param>
        /// <param name="startPlacementMode">
        /// ⭐ The Spawn tool's whole behaviour. <see langword="null"/> on a host that composes no spawn
        /// adapter — ⛔ Spawn is still REGISTERED (the no-whitelist ruling) and reports why.
        /// </param>
        /// <param name="reportUnserviceable">Where the reasons go. Defaults to the FDP log.</param>
        /// <param name="services">⭐ W-1 / P-8 8d-2 — the host's services (<c>MapInteractionContext.Services</c>), asked at ACTIVATION: the Plan tool
        /// commits through the host's <c>IMissionEditorService</c>. A host without one still registers it and reports why (ruling 49).</param>
        public static void RegisterAll(
            ToolController               controller,
            Func<EntityRepository?>      world,
            Func<DataDrivenGizmoSystem?> gizmos,
            Func<GlobalGizmoManager?>?   globalGizmos        = null,
            Action?                      startPlacementMode  = null,
            Action<string>?              reportUnserviceable = null,
            Func<Hrot.ScenarioEditor.Gizmos.MeasureDisplayUnits>? measureUnits = null,
            Func<Type, object?>?         services            = null)
        {
            if (controller == null) throw new ArgumentNullException(nameof(controller));
            if (world      == null) throw new ArgumentNullException(nameof(world));
            if (gizmos     == null) throw new ArgumentNullException(nameof(gizmos));

            // ⭐ ONE sentence shape for every refusal — ToolReport owns the phrasing and the fallback.
            ToolActivationOutcome Unserviceable(EditorTool tool, string reason)
            {
                ToolReport.Unserviceable(reportUnserviceable, tool, reason);
                return ToolActivationOutcome.Unserviceable;
            }

            controller.Register(
                new ToolDescriptor(ScenarioToolIds.Select, "Select", ToolModality.Modal, ToolArbiter.None,
                                   ShowOnToolbar: true),
                // 🔒 The NULL modal tool. It arms nothing of its own — CancelOtherArbiter(None) has already
                //    cleared both sides by the time this runs, and that IS the whole behaviour (Q27).
                _ => ToolActivationOutcome.Armed);

            controller.Register(
                new ToolDescriptor(ScenarioToolIds.Spawn, "Place Entity", ToolModality.Modal, ToolArbiter.Global,
                                   ShowOnToolbar: true, Hint: "click: place · drag: heading · right-click or Esc: done", Glyph: Fdp.Presentation.Fonts.IconsFontAwesome6.LocationDot),
                _ =>
                {
                    if (startPlacementMode == null)
                        return Unserviceable(EditorTool.Spawn, "this host composes no spawn adapter");
                    startPlacementMode();
                    return ToolActivationOutcome.Armed;
                });

            controller.Register(
                new ToolDescriptor(ScenarioToolIds.Edit, "Edit Shape", ToolModality.Modal, ToolArbiter.EntityScoped,
                                   ShowOnToolbar: true, ToggleOnReactivate: true,
                                   Hint: DrawingMenu.EditShapeHint, Glyph: Fdp.Presentation.Fonts.IconsFontAwesome6.DrawPolygon),
                // ⭐ CE-4647 (AC-15) — an AIR ARENA has no outline: "Edit Shape" on it arms its four handles (centre, radius, floor, ceiling: AirArenaHandleGizmo); everything else edits its polyline as ever
                target => world() is { } arenaWorld && Hrot.UI.Common.AddEntity.AirArenaOps.Is(arenaWorld, target)
                    ? ToggleEntityGizmoCore(target, EditorTool.Edit, (w, x) => Hrot.UI.Common.AddEntity.AirArenaOps.Is(w, x), "AirArena",
                          (w, e, netId, onRemove) => new AirArenaHandleGizmo(w, e, netId, onRemove))
                    : ToggleEntityGizmo<EditablePolyline>(target, EditorTool.Edit,
                          (w, e, netId, onRemove) => new VertexEditGizmo(w, e, netId, onRemove)));

            controller.Register(
                new ToolDescriptor(ScenarioToolIds.Route, "Edit Route", ToolModality.Modal, ToolArbiter.EntityScoped,
                                   ShowOnToolbar: true, ToggleOnReactivate: true,
                                   Hint: DrawingMenu.EditRouteHint, Glyph: Fdp.Presentation.Fonts.IconsFontAwesome6.Route),
                target => ToggleEntityGizmo<RoutePlan>(target, EditorTool.Route,
                    (w, e, netId, onRemove) => new RouteWaypointGizmo(w, e, netId, onRemove)));

            // ⭐ W-1 / P-8 8d-2 (📄 docs/UX/DESIGN_Mission_Plan_Editor.md §5.8 E2, §5.12) — a unit's plan edited on the map: a handle on each task
            //   whose place is a point; a drag rewrites that field and commits the WHOLE plan through the mission facade (one undo step in Edit,
            //   conflict-checked in Live — the same commit as the Orders tab). ⛔ Not on the toolbar: it is armed from the unit's menu.
            controller.Register(
                new ToolDescriptor(ScenarioToolIds.Plan, "Edit Plan", ToolModality.Modal, ToolArbiter.EntityScoped,
                                   ShowOnToolbar: false, ToggleOnReactivate: true,
                                   Hint: "drag a task's marker: move its place · right-click or Esc: done", Glyph: Fdp.Presentation.Fonts.IconsFontAwesome6.Route),
                target =>
                {
                    if (services?.Invoke(typeof(Hrot.UI.Common.Facades.IMissionEditorService)) is not Hrot.UI.Common.Facades.IMissionEditorService missions)
                        return Unserviceable(EditorTool.Plan, "this host composes no mission editor");
                    return ToggleEntityGizmo<Fdp.Toolkit.Behavior.Components.ActiveMissionPlan>(target, EditorTool.Plan,
                        (w, e, netId, onRemove) => new MissionPlanEditGizmo(w, e, netId, onRemove, missions));
                });

            controller.Register(
                new ToolDescriptor(ScenarioToolIds.Measure, "Measure", ToolModality.Modal, ToolArbiter.Global,
                                   ShowOnToolbar: true, Hint: "click: start · click: end · right-click or Esc: cancel", Glyph: Fdp.Presentation.Fonts.IconsFontAwesome6.Crosshairs),
                _ =>
                {
                    var global = globalGizmos?.Invoke();
                    if (global == null)
                        return Unserviceable(EditorTool.Measure, "this host composes no global gizmo manager");

                    var id = GlobalGizmoManager.NewId();
                    // ⭐⭐⭐ THE ONE MeasureGizmo (ruling 9). 🔴 IG used to build a SECOND one in
                    //   MeasureToolGizmoAdapter, registered straight on GlobalGizmoManager — two
                    //   implementations of one concept, and the adapter's was the bypass (§4.8).
                    // ⭐ measureUnits is how the surviving SURFACE (IG's settings checkbox + unit
                    //   selector) keeps its behaviour without owning an instance.
                    global.Register(id, new MeasureGizmo(
                        onRemove:      () => { global.Unregister(id); controller.NotifyToolEnded(ScenarioToolIds.Measure); },   // ⭐ CE-4971 (§4.7h) — the tool ends with its gizmo
                        unitsProvider: measureUnits));
                    return ToolActivationOutcome.Armed;
                });

            controller.Register(
                new ToolDescriptor(ScenarioToolIds.Rotate, "Rotate", ToolModality.Modal, ToolArbiter.EntityScoped,
                                   ShowOnToolbar: true, Hint: "drag: rotate · right-click or Esc: cancel", Glyph: Fdp.Presentation.Fonts.IconsFontAwesome6.RotateLeft),
                ActivateRotate);

            // ── the arm bodies ───────────────────────────────────────────────────

            // ⭐⭐ The Edit/Route shape: TOGGLE an entity-scoped gizmo, gated on the component that makes
            //    the tool meaningful. ⚠ The toggle is the part worth sharing rather than re-deriving:
            //    pressing the tool twice must deactivate, ⛔ not stack a second gizmo on the same entity.
            ToolActivationOutcome ToggleEntityGizmo<TComponent>(
                Entity e,
                EditorTool tool,
                Func<EntityRepository, Entity, int, Action, IEntityStatefulGizmo> factory)
                where TComponent : class
                => ToggleEntityGizmoCore(e, tool, (w, x) => w.HasManagedComponent<TComponent>(x), typeof(TComponent).Name, factory);

            ToolActivationOutcome ToggleEntityGizmoCore(
                Entity e,
                EditorTool tool,
                Func<EntityRepository, Entity, bool> has,
                string componentName,
                Func<EntityRepository, Entity, int, Action, IEntityStatefulGizmo> factory)
            {
                if (world() is not { } w)  return Unserviceable(tool, "this host has no world");
                if (gizmos() is not { } g) return Unserviceable(tool, "this host composes no entity gizmo system");

                if (e == Entity.Null)                      return Unserviceable(tool, "nothing is selected");
                if (!has(w, e))
                    return Unserviceable(tool, $"the selected entity has no {componentName}");

                // ⭐⭐⭐ §6.7 — ARM ONLY WITH A REAL ANCHOR ID, because these gizmos' handles are
                //   identified by it: VertexEditGizmo.cs:145 and RouteWaypointGizmo.cs:135 stamp
                //   `BoxAnchorId = _networkId` beside `SubElementId = i + 1`.
                //   ⛔⛔ WITHOUT THIS GUARD a netId of 0 produces handles that are WORSE than
                //     unpickable: `SubElementId != 0` still passes the terminal's interactivity
                //     pre-filter, so a handle WINS the hit-test and consumes the click through a proxy
                //     tool — and then yields a token with `AnchorId == 0`, which resolves to no entity
                //     and reaches no gizmo. ⇒ the click is swallowed AND whatever is underneath is
                //     blocked, silently. 📐 Before §6.7 the ECS payload carried the entity, so netId 0
                //     still worked; deleting the payload is what made this shape fail.
                //   ⚠ Measured unreachable TODAY, and only TRANSITIVELY: the target is the primary
                //     selection (ToolActivationDrainSystem:116) and selection now resolves an anchor id,
                //     so an unreplicated entity cannot become the target. ⛔ That is a property of
                //     ANOTHER subsystem, not of this call — which is exactly the kind of accidental
                //     safety this guard replaces with a stated one. 🔒 The caller HAS the id; it must
                //     check it (the silent-default rule, in its inverse form).
                int anchorId = NetworkIdOf(w, e);
                if (anchorId == 0)
                    return Unserviceable(tool, "the selected entity has no network identity, so its edit handles could not be addressed");

                // ⚠ Still reachable even though the controller cancels our arbiter first: a gizmo injected
                //   by something the controller did not arm (an unconverted adapter) is a real toggle-off.
                if (g.HasInjectedGizmo(e)) { g.DeactivateGizmo(e); return ToolActivationOutcome.Dismissed; }

                // ⭐⭐⭐ THE onRemove PAIR — both halves of the gizmo's lifetime, composed at the ONE site
                //   that has both in scope. 📄 docs/UX/UX_Feature_Tool_Model.md §4.7h.
                // 🔴 Measured 2026-09-10 (operator: "Edit Shape" armed every OTHER time): these gizmos
                //   self-remove on right-release and on Escape (VertexEditGizmo.cs:174-179 / :182-189), and
                //   the old closure told the ARBITER only. The controller kept believing (Edit, e) was
                //   armed, so the next activation hit Activate's ToggleOnReactivate branch and cancelled.
                // ⚠ This is the CE-259n lesson generalised: when one event must update two state holders,
                //   pair them where both are visible — not in whichever one the caller happened to reach.
                string toolId = ScenarioToolIds.ForEditorTool(tool);
                g.ActivateGizmo(e, factory(w, e, anchorId, () =>
                {
                    g.DeactivateGizmo(e);
                    controller.NotifyToolEnded(toolId, e);
                }));
                return ToolActivationOutcome.Armed;
            }

            // ⛔ Unlike Edit/Route this does NOT toggle: it deactivates unconditionally and re-activates.
            //   ⚠ Preserved deliberately — every host did it that way, and a rotate gizmo re-armed on the
            //   same entity is the documented interaction.
            // 🔒 EntityWriteRouter: a host that does not OWN SimTransform cannot poke it directly, so the
            //   router asks the owner (`AX-005b`). That is why this is shared rather than per-host.
            ToolActivationOutcome ActivateRotate(Entity e)
            {
                if (world() is not { } w)  return Unserviceable(EditorTool.Rotate, "this host has no world");
                if (gizmos() is not { } g) return Unserviceable(EditorTool.Rotate, "this host composes no entity gizmo system");

                if (e == Entity.Null)                return Unserviceable(EditorTool.Rotate, "nothing is selected");
                if (!w.HasComponent<SimTransform>(e))
                    return Unserviceable(EditorTool.Rotate, "the selected entity has no SimTransform");

                g.DeactivateGizmo(e);
                // ⭐ The same onRemove PAIR as Edit/Route — EntityRotatorGizmo self-removes through
                //   RequestRemove() (EntityRotatorGizmo.cs:157-160). ⚠ Rotate has no ToggleOnReactivate, so
                //   it does not ALTERNATE like Edit did; what a stale entry costs here is a lying
                //   ActiveModal — which is precisely what UXI-07 step 5's toolbar is meant to bind to.
                //   ⇒ fixed here too rather than left as a second, subtler instance of one defect.
                g.ActivateGizmo(e, new EntityRotatorGizmo(
                    w, e,
                    onRemove: () =>
                    {
                        g.DeactivateGizmo(e);
                        controller.NotifyToolEnded(ScenarioToolIds.Rotate, e);
                    },
                    writer:   EntityWriteRouter.For(w),
                    onHint:   controller.SetHint));   // ⭐ B-17 P5 — a group rotate names its Tab toggle in the tool's hint
                return ToolActivationOutcome.Armed;
            }
        }

        private static int NetworkIdOf(EntityRepository world, Entity e)
            => world.HasComponent<NetworkIdentity>(e)
                ? world.GetComponentRO<NetworkIdentity>(e).Value
                : 0;
    }
}
