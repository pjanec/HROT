using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Interaction;
using GizmoMap.Network;
using Raylib_cs;

namespace GizmoMap.Presentation
{
    /// <summary>
    /// Standalone Raylib rendering component that drives a <see cref="DebugPrimitiveRenderer2D"/>.
    ///
    /// Buffer-agnostic: callers pass the primitive span and intern map on each call so
    /// the same layer instance can be shared across multiple buffer sources (local viewer,
    /// remote gizmo stream, etc.).
    ///
    /// Adapted from Fdp.Presentation DebugGizmoLayer with the following differences:
    /// - No ISimulationView or FdpEventBus parameters.
    /// - No IMapLayer interface (lives in Fdp.Toolkit.Vis2D.Abstractions).
    /// - Constructor takes only renderer; buffer data is passed per-call.
    /// </summary>
    public sealed class DebugGizmoLayer
    {
        private readonly DebugPrimitiveRenderer2D _renderer;

        // Active drag interaction tool driven by mouse input.
        private GizmoInteractionProxyTool? _activeTool;

        // Context menu presenter (ImGui popup).
        private readonly ContextMenuAdapter _contextMenuAdapter = new();

        /// <summary>⭐ CE-1994 — the map's right-click menu (its open items, for <c>/ui/map/menu</c>).</summary>
        public ContextMenuAdapter ContextMenu => _contextMenuAdapter;

        /// <summary>
        /// ⭐ CE-2387 (T6; docs/DESIGN_Evaluation_Cost_And_Cadence.md §5 C3, R-2083) — the ENTITY menu, built when the user right-clicks: the host turns
        /// the picked network id into the menu JSON (null = no menu). 🔒 User, <c>2026-08-10</c>: <i>"Serialise on right-click, not per <c>Draw</c>"</i>
        /// (docs/UX/UX_Feature_Cross_Surface_Actions.md:158). A <c>ContextMenuBinding</c> primitive for the id still wins (a route / vertex gizmo's own menu).
        /// </summary>
        public Func<long, string?>? MenuResolver { get; set; }
        private Vector2 _rightPressScreenPos;
        private bool _rightWasDragged;

        // ⭐⭐⭐ CE-259n — a raw RELEASE is only delivered when its own PRESS was (see RawButtonGate).
        //   ⛔ Per button, and held across frames: "is a press of THIS button outstanding" is not a
        //   per-frame fact. Without these, a right-click on an ImGui PANEL ended a map gizmo, because the
        //   press was correctly withheld and the release was sent anyway.
        private RawButtonGate _leftRaw;
        private RawButtonGate _rightRaw;
        private const float RightDragThresholdSq = 25f;

        // Main menu aggregator: collects MainMenuBinding primitives each frame.
        private readonly MainMenuAdapter _mainMenuAdapter = new();

        public DebugGizmoLayer(DebugPrimitiveRenderer2D renderer)
        {
            _renderer = renderer;
        }

        /// <summary>
        /// Optional resolver that renders a colored icon for right-click context-menu items
        /// carrying an <c>"icon"</c> key. Injected by the host (which owns the icon vocabulary);
        /// null (default) renders text-only.
        /// </summary>
        public MenuIconResolver? ContextMenuIconResolver
        {
            get => _contextMenuAdapter.IconResolver;
            set => _contextMenuAdapter.IconResolver = value;
        }

        public void Render(ReadOnlySpan<DebugPrimitive> primitives, Camera2D camera, float zoom)
        {
            _renderer.Render(primitives, camera, zoom);
        }

        public void ExtractMetaPrimitives(ReadOnlySpan<DebugPrimitive> primitives, StringInternMap internMap)
        {
            foreach (ref readonly var prim in primitives)
            {
                if (prim.Shape == DebugPrimitiveShape.MainMenuBinding)
                {
                    string? json = internMap.TryResolve(prim.StringHash);
                    if (json != null)
                        _mainMenuAdapter.Schedule(json);
                }
                else if (prim.Shape == DebugPrimitiveShape.ContextMenuBinding)
                {
                    // (Optional) Menu hashes can also be cached here if needed by the terminal
                }
            }
        }

        /// <summary>
        /// Polls Raylib mouse/keyboard state and routes input to the active
        /// <see cref="GizmoInteractionProxyTool"/>, or starts a new one when the
        /// operator left-clicks inside a <see cref="DebugPrimitiveShape.Box2D"/> primitive.
        /// Right-clicking a Box2D with a <see cref="DebugPrimitiveShape.ContextMenuBinding"/>
        /// schedules a context menu popup (rendered via <see cref="DrawContextMenu"/>).
        /// When no entity box is hit, falls back to the canvas anchor (<c>-1L</c>) so the
        /// empty-space menu is resolved through the same pipeline.
        ///
        /// When an <see cref="DebugPrimitiveShape.InputCaptureBinding"/> with exclusive mode
        /// is present in the frame, all raw HW events are routed to the capturing token and
        /// normal spatial hit-testing is suppressed.
        ///
        /// Hit-testing iterates the primitive buffer in reverse so the last-submitted (topmost)
        /// Box2D wins. <see cref="DebugPrimitive.DebugLayer"/> is NOT used as a Z-order key.
        /// </summary>
        /// <param name="primitives">Current frame of debug primitives from the gizmo buffer.</param>
        /// <param name="internMap">Intern map used to resolve string hashes in context-menu bindings.</param>
        /// <param name="camera">Current camera used to convert screen pixels to world space.</param>
        /// <param name="onInteraction">
        /// Optional callback invoked with the pick token, event kind, world position, actionId,
        /// and stateFlags.
        /// For RawInput: actionId=(int)MapMouseButton or (int)MapKeyboardKey;
        /// stateFlags bit7=1 mouse/0 keyboard, bit0=1 pressed/0 released.
        /// For Started: actionId=(int)MapMouseButton — WHICH BUTTON began the interaction. Left is 0,
        /// so a producer that does not set it reads as Left, which is what every left-press path is.
        /// A consumer needs this because right-click and left-click have DIFFERENT selection rules
        /// (see UX_Feature_Selection.md §2.3); without it the two gestures are indistinguishable here.
        /// For DragUpdate/Commit/Cancel actionId=0 and stateFlags=0.
        /// </param>
        /// <summary>⭐ CE-1033 S2 — the height of the drag point this frame, handed to the active proxy tool.</summary>
        private float _dragZ;

        public void HandleInput(
            ReadOnlySpan<DebugPrimitive> primitives,
            StringInternMap internMap,
            Camera2D camera,
            Action<GizmoPickToken, GizmoInteractionEventKind, Vector3, int, byte>? onInteraction = null,
            Func<Vector2, bool, Vector3>? screenToWorld = null,
            Func<Vector3, float>? zoomAt = null,
            Func<int>? nextTypedKey = null,
            bool? keyboardCaptured = null,
            Func<long, bool>? rayOnlyAnchor = null)
        {
            var screenPos = global::Fdp.Presentation.Raylib.WindowInput.GetMousePosition();
            // ⭐ CE-1033 S2 (M19) — a host camera that knows height (the 3-D map) answers screen → world itself: the PICK point for
            //   presses and hovers, the TERRAIN point for drags (P2). Without one, the 2-D math at Z = 0 — byte-identical to before.
            var worldPos3 = screenToWorld?.Invoke(screenPos, false)
                            ?? new Vector3(Raylib.GetScreenToWorld2D(screenPos, camera), 0f);
            var worldPos  = new Vector2(worldPos3.X, worldPos3.Y);
            var dragPos3  = screenToWorld?.Invoke(screenPos, true) ?? worldPos3;
            var dragPos   = new Vector2(dragPos3.X, dragPos3.Y);
            _dragZ = dragPos3.Z;
            float pickZoom = zoomAt?.Invoke(worldPos3) ?? camera.Zoom;
            var delta = global::Fdp.Presentation.Raylib.WindowInput.GetMouseDelta();
            
            // FIX: Respect ImGui hardware capture state
            bool isMouseCaptured = ImGuiNET.ImGui.GetIO().WantCaptureMouse;
            // ⭐ B-10 K1 (HROT docs/UX/DESIGN_Input_And_Commands.md §5a) — a host that knows who has the keyboard (the map, or a focused
            //   panel) says so; standalone, ImGui's own capture.
            bool isKeyboardCaptured = keyboardCaptured ?? ImGuiNET.ImGui.GetIO().WantCaptureKeyboard;

            // ⭐⭐⭐ S5 (DESIGN_Gizmo_Anchor_Identity.md §6) — THE CAPTURE BINDING IS KEYED BY ONE ID.
            //   ⛔ HISTORY, and it is why the generation is no longer read here. S0 first patched the
            //     filter to compare (value, generation) because the comparison used only the VALUE, so a
            //     click leaked past an exclusive tool to whichever entity's ECS index equalled the active
            //     tool's id -- GlobalGizmoManager keyed its binding by a TOOL id from NewId() (1, 2, 3...)
            //     while an entity pick box routed its ECS AnchorIndex, the same small-integer range.
            //   ⭐ S5 removed the CAUSE instead: identity is now the network id on both sides
            //     (DebugPrimitive.BoxAnchorId / InputCaptureBinding.StructNetworkId), and tool ids are
            //     allocated from a DISJOINT high range (GlobalGizmoManager.ToolAnchorIdBase, §6.1).
            //   ⇒ one id space, one comparison. Re-adding a generation term would reintroduce the
            //     two-domain thinking this step deleted.
            // ⭐⭐ CE-4342 (reopened 2026-11-15) — the held modifiers, polled ONCE per frame and packed into BOTH the raw route below and the
            //   left-press Started (GizmoInteractionStartedEvent.Button's documented contract: "It also carries ShiftMask / CtrlMask / AltMask").
            //   🔴 Only the raw route carried them: every left press reached SelectionInteractionSystem as a plain Left, so the map's Shift-click
            //   (add), Ctrl-click (toggle), Alt-click (cycle) and Shift-band rows (B-17 P5) never fired in the product — a Shift-click REPLACED the
            //   selection, and "select three, drag one" moved only the grabbed one. 📐 Measured live on a real editor with X input (STATUS_Ui_Group_Drag.md).
            int modifiers = HeldModifiers(static k => global::Fdp.Presentation.Raylib.WindowInput.IsKeyDown(k));

            long? exclusiveAnchorId = null;
            bool routeRawInput = false;
            var captureToken = default(GizmoPickToken);
            
            for (int i = 0; i < primitives.Length; i++)
            {
                ref readonly var prim = ref primitives[i];
                if (prim.Shape != DebugPrimitiveShape.InputCaptureBinding) continue;
                if ((prim.ConditionMask & 1u) != 0)
                    exclusiveAnchorId = prim.StructNetworkId;
                if ((prim.ConditionMask & 2u) != 0) routeRawInput = true;
                captureToken = new GizmoPickToken
                {
                    AnchorId     = prim.StructNetworkId,   // ⭐ S5 — IDENTITY: network id (or a tool id)
                    SubElementId = prim.SubElementId,
                };
                break;
            }

            // ⭐⭐ CE-18019 (tutorial) — remember whether THIS left gesture began over ImGui. 📌 An ARMED tool (Edit Route, Edit Shape …)
            //   is handed every left drag and release below with no capture check, so a click in a PANEL moved the thing the tool was
            //   editing: measured, setting a waypoint's Hold in the Waypoint Editor dragged that waypoint to the world point under the
            //   panel click — (652,200) → (-214.7,625.1), and ui's own mapDrag guard named the pixel. ⛔ Silent data loss while editing.
            //   ⭐ The press, not the frame, decides: a drag that STARTED on the map keeps running when the pointer crosses a panel.
            if (global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonPressed(MouseButton.Right))
            {
                _rightPressScreenPos = screenPos;
                // If ImGui captured the press, treat it as already dragged so it never triggers a canvas menu upon release
                _rightWasDragged = isMouseCaptured;
            }

            if (global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonDown(MouseButton.Right) &&
                Vector2.DistanceSquared(_rightPressScreenPos, screenPos) > RightDragThresholdSq)
            {
                _rightWasDragged = true;
            }

            // ---- Build menu bindings dictionary from ContextMenuBinding meta-primitives ---
            var menuBindings = new Dictionary<long, uint>();
            foreach (ref readonly var prim in primitives)
            {
                if (prim.Shape == DebugPrimitiveShape.ContextMenuBinding)
                    menuBindings[prim.StructNetworkId] = prim.StringHash;
            }

            // ---- Try to start a new interaction on left press ----------------------------
            // Gate activation: ignore if ImGui is capturing the mouse
            if (_activeTool == null && !isMouseCaptured && global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonPressed(MouseButton.Left))
            {
                var best = FindTopmostWithHandles(primitives, worldPos, rayOnlyAnchor != null ? dragPos : (Vector2?)null, pickZoom, exclusiveAnchorId, rayOnlyAnchor);
                if (best.HasValue)
                {
                    var hit = best.Value;
                    
                    var token = MakePickToken(in hit);
                    _activeTool = new GizmoInteractionProxyTool(
                        token, worldPos, onInteraction, onExit: () => _activeTool = null, hit.Space,
                        initialZ: worldPos3.Z, height: () => _dragZ,
                        startedActionId: (int)MapMouseButton.Left | modifiers);   // ⭐ CE-4342 — the press's modifiers ride with it
                    _activeTool.HandlePress(worldPos, MouseButton.Left);
                }
                else if (!exclusiveAnchorId.HasValue)
                {
                    // Canvas fallback to allow selection-rect interactions.
                    _activeTool = new GizmoInteractionProxyTool(
                        default, worldPos,
                        onInteraction, onExit: () => _activeTool = null,
                        initialZ: worldPos3.Z, height: () => _dragZ,
                        startedActionId: (int)MapMouseButton.Left | modifiers);   // ⭐ CE-4342 — a Shift-band ADDS (map.band.add)
                    _activeTool.HandlePress(worldPos, MouseButton.Left);
                }
            }

            // ---- Right-click: show context menu for the topmost hit primitive, or canvas ---
            bool contextMenuOpened = false;
            if (_activeTool == null && global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonReleased(MouseButton.Right))
            {
                bool suppressMenu = _rightWasDragged;
                _rightWasDragged = false;
                
                // Block context menu if ImGui currently captures the mouse
                if (!suppressMenu && !isMouseCaptured)
                {
                    long hitNetworkId = -1L; // canvas anchor fallback

                    var best = FindTopmostWithHandles(primitives, worldPos, rayOnlyAnchor != null ? dragPos : (Vector2?)null, pickZoom, exclusiveAnchorId, rayOnlyAnchor);
                    if (best.HasValue)
                    {
                        var hit = best.Value;
                        hitNetworkId = hit.BoxAnchorId != 0 ? hit.BoxAnchorId : -1L;

                        var token = MakePickToken(in hit);
                        // Tag the button. Previously this passed 0 -- i.e. Left -- so a consumer could not
                        // tell a right-click from a left one and had to treat both the same. That made
                        // right-clicking a member of a multi-selection collapse the selection, which
                        // UX_Feature_Selection.md §2.3 forbids. No new field: actionId already exists on
                        // this callback and already carries a MapMouseButton for RawInput below.
                        onInteraction?.Invoke(token, GizmoInteractionEventKind.Started, worldPos3,
                            (int)MapMouseButton.Right, 0);
                    }
                    else if (!exclusiveAnchorId.HasValue)
                    {
                        // Empty-space right-click. This emitted NOTHING before, so a consumer had no way
                        // to learn the operator had clicked the canvas and §2.3's "right-click empty space
                        // clears the selection" row could not be implemented at all. The token is default
                        // (an invalid pick) -- the same signal the left-press canvas fallback uses -- and
                        // the button distinguishes it from that one, which means "begin a rubber band".
                        //
                        // The exclusive guard mirrors the one below: while a tool holds exclusive capture,
                        // a click away from its anchor is suppressed (hitNetworkId is forced to 0 so no
                        // menu opens). Emitting a canvas clear here would bypass that and deselect the
                        // entity being edited -- UX_Feature_Selection.md §2.6 rules the opposite.
                        onInteraction?.Invoke(default, GizmoInteractionEventKind.Started, worldPos3,
                            (int)MapMouseButton.Right, 0);
                    }

                    hitNetworkId = ResolveMenuAnchor(exclusiveAnchorId, hitNetworkId, menuBindings.ContainsKey);

                    if (hitNetworkId != 0 && hitNetworkId != -1L && menuBindings.TryGetValue(hitNetworkId, out uint menuHash))
                    {
                        string? json = internMap.TryResolve(menuHash);
                        if (json != null)
                        {
                            _contextMenuAdapter.Schedule(hitNetworkId, json);
                            contextMenuOpened = true;
                        }
                    }
                    else if (hitNetworkId != 0 && hitNetworkId != -1L && MenuResolver?.Invoke(hitNetworkId) is { } built)   // ⭐ CE-2387 — built now, for the one entity clicked
                    {
                        _contextMenuAdapter.Schedule(hitNetworkId, built);
                        contextMenuOpened = true;
                    }
                    else if (hitNetworkId == -1L && menuBindings.TryGetValue(-1L, out uint canvasHash))
                    {
                        string? json = internMap.TryResolve(canvasHash);
                        if (json != null)
                        {
                            _contextMenuAdapter.Schedule(-1L, json);
                            contextMenuOpened = true;
                        }
                    }
                }
            }

            // ---- Drive the active drag tool with subsequent mouse state ----------------
            // If the tool is already active, it receives input updates (releases/drags) even
            // if the mouse strays over ImGui, otherwise drags would get stuck.
            if (_activeTool != null)
            {
                // ⛔⛔ CE-18029 — a `_leftGestureFromUi` guard WAS added here and MEASURED WRONG twice over; do not re-add it.
                //   ① The instrumented run showed the waypoint moved with NO release through this block at all — the culprit is the
                //      raw-input arm below, not this one. ② On this editor `WantCaptureMouse` reads TRUE even over the map (the
                //      hovered window is not the dock-space host), so such a flag is ALWAYS set and silently blocks every real
                //      map drag — which is exactly the regression it produced (a waypoint could no longer be dragged at all).
                if (global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonDown(MouseButton.Left))
                {
                    if (delta.X != 0f || delta.Y != 0f)
                        _activeTool.HandleDrag(dragPos, delta);
                }

                if (global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonReleased(MouseButton.Left))
                    _activeTool.HandleClick(dragPos, MouseButton.Left);

                if (global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonReleased(MouseButton.Right))
                    _activeTool.HandleClick(dragPos, MouseButton.Right);

                if (!isKeyboardCaptured && global::Fdp.Presentation.Raylib.WindowInput.IsKeyPressed(KeyboardKey.Escape))
                    _activeTool.HandleKeyPressed(KeyboardKey.Escape);
            }

            // ⭐⭐⭐ CE-18029 / CE-18019 — THE REAL CAUSE, measured with a log on both paths: this raw-input arm sends a
            //   DragUpdate on ANY pointer move with a delta — no button held and NO capture check — and the route gizmo's
            //   OnDragUpdate sets the selected waypoint to that world point. ⇒ merely MOVING the pointer across the
            //   Waypoint Editor to reach its Hold combo dragged the waypoint under the panel: (652,200) → (-214.7,625.1).
            //   📌 The instrumented run is unambiguous: two `OnDragUpdate vertex=0 … capture=True` with NO release through
            //   the armed-tool block — ⇒ my earlier guard there was in the wrong place, which is why "verified" was wrong.
            //   ⭐ A pointer over an ImGui panel is not the map's: ask the CURRENT frame's capture, because a hover has no press.
            //   ⚠ Two guards were TRIED HERE AND MEASURED WRONG, recorded so nobody repeats them: `!isMouseCaptured` lets the
            //   FIRST move onto a panel through (ImGui's capture is a frame behind on arrival — the waypoint landed on that
            //   frame's point), and `ImGuiElements.PanelOver(screenPos)` also blocks a LEGITIMATE map drag (the hovered window
            //   over the map is not the dock-space host, which is why `WantCaptureMouse` reads true everywhere on this editor).
            //   ⭐⭐ THE RULE THAT HOLDS: a DRAG needs a HELD BUTTON. A pointer that merely moves — over the map or over a panel —
            //   must not move the thing a tool is editing. That is what the event means everywhere else in this system.
            if ((exclusiveAnchorId.HasValue || routeRawInput)
                && global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonDown(MouseButton.Left)
                && (delta.X != 0f || delta.Y != 0f))
            {
                onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.DragUpdate, dragPos3, 0, 0);
            }

            if (routeRawInput)
            {
                // ---- Modifier Packing (Zero-Allocation Backend Context) ----
                // We explicitly poll modifiers every frame and pack them as bitmasks directly
                // into the event payload. This allows the backend tools to evaluate interaction rules
                // statelessly without maintaining an asynchronous key-state dictionary.
                // ⭐ CE-4342 — polled once at the top of HandleInput (HeldModifiers); the masks are the same bits for keys and buttons.

                // Only send raw PRESSED events if ImGui doesn't want the mouse...
                if (global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonPressed(MouseButton.Left))
                {
                    if (_leftRaw.OnPress(isMouseCaptured))
                        onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput,
                            worldPos3, (int)MapMouseButton.Left | modifiers, 0x81);
                }
                // ...and send the release whenever ITS OWN PRESS was delivered — wherever the pointer has
                // since travelled. ⭐ That still prevents the stuck backend input queue the original
                // comment guarded (press on map, release over a panel ⇒ delivered), ⛔ while no longer
                // handing a gizmo a release it never earned (press swallowed by a panel ⇒ suppressed).
                //   🔴 CE-259n: VertexEditGizmo treats a right-RELEASE as "commit and exit", so an
                //   unpaired one destroyed the edit on any panel right-click.
                else if (global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonReleased(MouseButton.Left))
                {
                    if (_leftRaw.OnRelease())
                        onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput,
                            worldPos3, (int)MapMouseButton.Left | modifiers, 0x80);
                }

                if (global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonPressed(MouseButton.Right))
                {
                    if (_rightRaw.OnPress(isMouseCaptured))
                        onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput,
                            worldPos3, (int)MapMouseButton.Right | modifiers, 0x81);
                }
                else if (global::Fdp.Presentation.Raylib.WindowInput.IsMouseButtonReleased(MouseButton.Right))
                {
                    // ⚠ !contextMenuOpened is PRESERVED: the map's own canvas menu consumes the release.
                    if (_rightRaw.OnRelease() && !contextMenuOpened)
                        onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput,
                            worldPos3, (int)MapMouseButton.Right | modifiers, 0x80);
                }

                // ---- Generic Input Queue ----
                // Every key PRESS this frame (Raylib queues all of them, Escape included) is streamed over the boundary.
                // ⭐ CE-3175 — the queue has ONE reader per frame. A host whose MapCanvas already drained it (to route keys to
                //   its layers) hands the keys on through nextTypedKey; without that, this read found an empty queue and every
                //   key press — Escape on a backend tool among them — was lost. Standalone (no canvas): Raylib's own queue.
                StreamTypedKeys(nextTypedKey ?? global::Fdp.Presentation.Raylib.WindowInput.GetKeyPressed, isKeyboardCaptured, modifiers,
                    key => onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput, worldPos3, key, 0x01));

                // =====================================================================
                // HARDWARE ABSTRACTION WORKAROUND: STRUCTURAL KEY POLLING
                // =====================================================================
                // Raylib's GetKeyPressed() completely ignores non-printable structural keys
                // (Escape, Tab, Delete, Enter) and provides absolutely no queue for *release* events.
                //
                // We must explicitly poll IsKeyReleased for these structural keys to guarantee
                // the decoupled backend state machines receive the 0x00 (release) payload.
                // Without this explicit polling, a remote backend tool would permanently hang
                // waiting for a key-up event that the windowing library failed to queue.
                if (!isKeyboardCaptured)
                {
                    if (global::Fdp.Presentation.Raylib.WindowInput.IsKeyReleased(KeyboardKey.Escape))
                        onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput,
                            worldPos3, (int)MapKeyboardKey.Escape | modifiers, 0x00);
                    if (global::Fdp.Presentation.Raylib.WindowInput.IsKeyReleased(KeyboardKey.Enter))
                        onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput,
                            worldPos3, (int)MapKeyboardKey.Enter | modifiers, 0x00);
                    if (global::Fdp.Presentation.Raylib.WindowInput.IsKeyReleased(KeyboardKey.Delete))
                        onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput,
                            worldPos3, (int)MapKeyboardKey.Delete | modifiers, 0x00);
                    if (global::Fdp.Presentation.Raylib.WindowInput.IsKeyReleased(KeyboardKey.Tab))
                        onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput,
                            worldPos3, (int)MapKeyboardKey.Tab | modifiers, 0x00);

                    // We also explicitly poll modifier presses/releases so backend tools
                    // that use them as hotkeys (e.g. holding Shift to snap to grid) receive the transitions.
                    void RouteMod(KeyboardKey rlKey, MapKeyboardKey mapKey)
                    {
                        if (global::Fdp.Presentation.Raylib.WindowInput.IsKeyPressed(rlKey))
                            onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput,
                                worldPos3, (int)mapKey | modifiers, 0x01);
                        if (global::Fdp.Presentation.Raylib.WindowInput.IsKeyReleased(rlKey))
                            onInteraction?.Invoke(captureToken, GizmoInteractionEventKind.RawInput,
                                worldPos3, (int)mapKey | modifiers, 0x00);
                    }

                    RouteMod(KeyboardKey.LeftShift, MapKeyboardKey.LeftShift);
                    RouteMod(KeyboardKey.RightShift, MapKeyboardKey.RightShift);
                    RouteMod(KeyboardKey.LeftControl, MapKeyboardKey.LeftControl);
                    RouteMod(KeyboardKey.RightControl, MapKeyboardKey.RightControl);
                    RouteMod(KeyboardKey.LeftAlt, MapKeyboardKey.LeftAlt);
                    RouteMod(KeyboardKey.RightAlt, MapKeyboardKey.RightAlt);
                }
            }
        }

        /// <summary>
        /// Returns the aggregated main-menu items collected from <see cref="DebugPrimitiveShape.MainMenuBinding"/>
        /// primitives during the most recent <see cref="ExtractMetaPrimitives"/> call, then clears internal state.
        /// Pass the returned list to <see cref="ImGuiMenuRenderer.DrawMenus"/> inside a
        /// <c>rlImGui.Begin()</c>/<c>rlImGui.End()</c> block to merge gizmo-provided menus
        /// with the host application menu bar.
        /// </summary>
        /// <summary>
        /// ⭐ <c>CE-3175</c> — drains <paramref name="nextKey"/> (always — a key read is a key consumed) and, unless the keyboard is
        /// captured by a text field, emits each press with this frame's modifier bits. Apart from Raylib so a headless rail can drive it.
        /// </summary>
        /// <summary>
        /// ⭐ CE-4342 — the held modifiers as the mask bits both <see cref="MapMouseButton"/> and <see cref="MapKeyboardKey"/> carry (28 Shift · 29 Ctrl ·
        /// 30 Alt; either side's key). ONE composition for the left-press <c>Started</c> and the raw route. Public so a rail can assert it without a window.
        /// </summary>
        public static int HeldModifiers(Func<KeyboardKey, bool> isKeyDown)
        {
            int m = 0;
            if (isKeyDown(KeyboardKey.LeftShift) || isKeyDown(KeyboardKey.RightShift)) m |= (int)MapMouseButton.ShiftMask;
            if (isKeyDown(KeyboardKey.LeftControl) || isKeyDown(KeyboardKey.RightControl)) m |= (int)MapMouseButton.CtrlMask;
            if (isKeyDown(KeyboardKey.LeftAlt) || isKeyDown(KeyboardKey.RightAlt)) m |= (int)MapMouseButton.AltMask;
            return m;
        }

        public static int StreamTypedKeys(Func<int> nextKey, bool isKeyboardCaptured, int modifiers, Action<int> emit)
        {
            int key, sent = 0;
            while ((key = nextKey()) != 0)
            {
                if (isKeyboardCaptured) continue;
                emit(key | modifiers);
                sent++;
            }
            return sent;
        }

        /// <summary>
        /// ⭐ B-17 P2 (📄 docs/UX/DESIGN_Map_Interaction.md §2.5, D11) — whose menu a right-click opens. Without an exclusive tool: the hit anchor (or the
        /// canvas, -1). While a tool holds exclusive capture, a click on something else is suppressed (0) — as before — EXCEPT a click on open map: that opens
        /// the capturing tool's OWN menu when it bound one (the drawing menu: Finish · Remove last point · Cancel). ⛔ Right-click no longer finishes or cancels
        /// a drawing; this is where it opens its menu instead. Pure, so a rail drives it without Raylib.
        /// </summary>
        public static long ResolveMenuAnchor(long? exclusiveAnchorId, long hitNetworkId, Func<long, bool> hasMenuBinding)
        {
            if (!exclusiveAnchorId.HasValue) return hitNetworkId;
            if (hitNetworkId == -1L && hasMenuBinding(exclusiveAnchorId.Value)) return exclusiveAnchorId.Value;
            return hitNetworkId != exclusiveAnchorId.Value ? 0 : hitNetworkId;
        }

        public IReadOnlyList<ContextMenuItemDto> ConsumeMainMenu() => _mainMenuAdapter.ConsumeItems();

        /// <summary>
        /// Renders gizmo-contributed items inside the ImGui main menu bar.
        /// Opens a <c>BeginMainMenuBar</c>/<c>EndMainMenuBar</c> block only when items are present.
        /// Must be called inside an <c>rlImGui.Begin()</c>/<c>rlImGui.End()</c> block each frame.
        /// </summary>
        /// <param name="onAction">Callback invoked with the clicked action id.</param>
        public void DrawMainMenu(Action<int>? onAction = null)
        {
            var items = ConsumeMainMenu();
            if (items.Count == 0) return;
            if (!ImGuiNET.ImGui.BeginMainMenuBar()) return;
            ImGuiMenuRenderer.DrawMenus(items, onAction);
            ImGuiNET.ImGui.EndMainMenuBar();
        }

        /// <summary>
        /// Renders any pending context menu popup via ImGui.
        /// Must be called inside an <c>rlImGui.Begin()</c>/<c>rlImGui.End()</c> block each frame.
        /// </summary>
        /// <param name="onMenuAction">
        /// Callback invoked with the pick token and clicked action id when the operator selects a menu item.
        /// </param>
        public void DrawContextMenu(Action<GizmoPickToken, int>? onMenuAction = null)
        {
            _contextMenuAdapter.DrawScheduled((anchorId, actionId) =>
                onMenuAction?.Invoke(new GizmoPickToken { AnchorId = anchorId }, actionId));
        }

        public void DrawStructInspector(Action<long, uint, string>? onStructUpdate = null, Action<long, uint>? onClosed = null)
        {
            _renderer.DrawStructInspector(onStructUpdate, onClosed);
        }

        /// <summary>
        /// ⭐⭐⭐ <b>The UNFILTERED spatial hit-test — <c>CE-259p</c>.</b>
        /// 📄 <c>docs/UX/UX_Feature_Tool_Model.md</c> §4.7g.
        ///
        /// <para>🔴 <b>Why this is public:</b> <c>IMapLayer.PickEntity</c> is implemented as <c>=> null</c>
        /// by <b>every</b> production layer in the repo, so <c>MapCanvas.PickTopmostEntity</c> always
        /// yielded <c>null</c> and <c>EntityPickerGizmo</c> — whose whole pick arm is gated on that
        /// hit-test — could never pick anything. Meanwhile the terminal has had a real, working hit-test
        /// all along: <c>FindTopmostInteractivePrimitive</c>, the one that makes ordinary SELECTION work.
        /// ⇒ ⭐ this exposes the LIVE mechanism instead of adding a second one (seam law).</para>
        ///
        /// <para>⭐⭐ <b>Deliberately UNFILTERED by the capture binding.</b> A picker holds exclusive focus,
        /// and <see cref="HandleInput"/> uses <c>exclusiveAnchorId</c> so that nothing ELSE starts an
        /// interaction underneath it. ⛔ But the picker itself must be able to see what it is pointing at —
        /// that is its entire job. ⇒ *"only the capture holder receives interactions"* and *"the capture
        /// holder may hit-test"* are compatible, and conflating them is what made the picker blind.</para>
        ///
        /// <para>⭐⭐⭐ <b>§6.7, 2026-09-11 — RETURNS THE NETWORK ID.</b> ⛔ It used to return
        /// <c>(int Index, ushort Generation)</c> — the hit primitive's ECS handle, which the caller turned
        /// straight back into an <c>Entity</c>. ⇒ a process-local handle crossing an assembly boundary
        /// that exists to be ECS-free. Now it answers with the anchor's IDENTITY and the caller resolves
        /// it in its own world (📄 <c>docs/DESIGN_Gizmo_Anchor_Identity.md</c> §6.7).</para>
        ///
        /// <para>⚠ Yields a result only for a primitive carrying a real anchor id
        /// (<c>BoxAnchorId != 0</c>). ⛔ A sub-element-only handle yields <see langword="null"/> rather
        /// than a fabricated identity. ⚠ A TOOL id (≥ <c>1&lt;&lt;40</c>, the disjoint range of §6.1) is
        /// returned as-is and simply resolves to no entity — which is the correct answer for it.</para>
        ///
        /// <para>⛔ <b>Returns an id, not an <c>Entity</c>, on purpose:</b> this project is deliberately
        /// decoupled from <c>Fdp.Core</c> (see the type header).</para>
        /// </summary>
        public static long? PickTopmostAnchorId(
            ReadOnlySpan<DebugPrimitive> primitives, Vector2 worldPos, float zoom)
        {
            var best = FindTopmostInteractivePrimitive(primitives, worldPos, zoom, exclusiveAnchorId: null);
            if (!best.HasValue) return null;

            long id = best.Value.BoxAnchorId;
            return id != 0 ? id : (long?)null;
        }

        /// <summary>
        /// ⭐⭐⭐ <b>S5 (DESIGN_Gizmo_Anchor_Identity.md §6) — ONE ID, AND IT IS THE NETWORK ID.</b>
        /// The single place a hit primitive becomes a <see cref="GizmoPickToken"/>.
        ///
        /// <para>⛔ Both call sites in <see cref="HandleInput"/> used to build the token inline as
        /// <c>anchorId = AnchorGeneration != 0 ? AnchorIndex : BoxAnchorId</c> — a PROCESS-LOCAL ECS index
        /// in a field <c>GizmoPickToken.cs:8</c> documents as a *"NetworkId / semantic object id"*. That is
        /// defect <c>D2</c> of the design, and having it written twice is how the left-press arm kept the
        /// old behaviour after the right-click arm was fixed.</para>
        ///
        /// <para>⭐⭐ <b>§6.7, 2026-09-11 — THE ECS PAYLOAD IS GONE.</b> This used to also copy
        /// <c>hit.AnchorIndex</c> and <c>hit.AnchorGeneration</c> into the token so a consumer could
        /// rebuild an <c>Entity</c> with no lookup. ⛔ The token now carries <b>only</b> the network id;
        /// each consumer resolves it in its own world. See <c>GizmoPickToken.cs</c> for why the payload's
        /// justification did not survive measurement.</para>
        ///
        /// <para>⭐ Public so a rail can assert it without a live window — <see cref="HandleInput"/> needs
        /// Raylib. ⛔ A test that RE-IMPLEMENTS this is blind to exactly the bug above.</para>
        /// </summary>
        public static GizmoPickToken MakePickToken(in DebugPrimitive hit) => new GizmoPickToken
        {
            AnchorId     = hit.BoxAnchorId,        // ⭐ IDENTITY: the network id (or a disjoint tool id)
            SubElementId = hit.SubElementId,
            GizmoTypeId  = hit.GizmoTypeId,
        };

        /// <summary>⭐ Test seam: the disjoint tool-anchor-id range (§6.1), without a Fdp.Toolkits reference.</summary>
        public static long ToolCaptureIdForTests(int n) => (1L << 40) + n;

        /// <summary>
        /// ⭐⭐ <b>Test seam for the exclusive-capture filter (S0/S5).</b> Mirrors
        /// <see cref="PickTopmostAnchorId"/> -- which exists for the same reason -- but lets a rail
        /// supply the capture binding that <see cref="HandleInput"/> would have scanned out of the frame.
        ///
        /// <para>⛔ Without this the filter is unreachable from a test: the public entry point hard-codes
        /// <c>exclusiveAnchorId: null</c> and <see cref="HandleInput"/> needs a live window.</para>
        /// </summary>
        public static long? PickTopmostAnchorIdUnderCapture(
            ReadOnlySpan<DebugPrimitive> primitives, Vector2 worldPos, float zoom,
            long? exclusiveAnchorId)
        {
            var best = FindTopmostInteractivePrimitive(primitives, worldPos, zoom, exclusiveAnchorId);
            if (!best.HasValue) return null;

            long id = best.Value.BoxAnchorId;
            return id != 0 ? id : (long?)null;
        }

        /// <summary>
        /// ⭐ CE-1466 — test seam for the 3-D press: <see cref="PickTopmostAnchorId"/> with the camera's <paramref name="rayOnlyAnchor"/> rule (an anchor
        /// whose body the 3-D view DRAWS is hit only when the camera's ray hit that body). ⛔ <see cref="HandleInput"/> needs a live window.
        /// </summary>
        public static long? PickTopmostAnchorIdIn3D(
            ReadOnlySpan<DebugPrimitive> primitives, Vector2 worldPos, float zoom, Func<long, bool> rayOnlyAnchor, Vector2? terrainPos = null)
        {
            var best = FindTopmostWithHandles(primitives, worldPos, terrainPos, zoom, null, rayOnlyAnchor);
            if (!best.HasValue) return null;
            long id = best.Value.BoxAnchorId;
            return id != 0 ? id : (long?)null;
        }

        /// <summary>
        /// ⭐⭐ CE-4965 (V-4, LC-38; docs/UX/UX_Feature_Tool_Model.md §4.7g — an ACTIVE tool's handles beat entity boxes) — the 3-D press: the pick ray stops at the first BODY (a car), and its point is where the entity primitives are
        /// tested. A tool's handle (a plan marker) lies on the TERRAIN behind that body, at the same pixel — so the ray point misses it and the car won. ⇒ when the camera gave a terrain point as well (<paramref name="terrainPos"/>),
        /// the HANDLES are tested there too and one beats whatever the ray point picked unless that was a handle itself — the same rule as 2-D (a tool handle / sub-element handle keeps priority over any unit point).
        /// </summary>
        private static DebugPrimitive? FindTopmostWithHandles(
            ReadOnlySpan<DebugPrimitive> primitives, Vector2 rayPos, Vector2? terrainPos, float zoom, long? exclusiveAnchorId, Func<long, bool>? rayOnlyAnchor)
        {
            var best = FindTopmostInteractivePrimitive(primitives, rayPos, zoom, exclusiveAnchorId, rayOnlyAnchor);
            if (terrainPos is not { } ground || ground == rayPos || (best.HasValue && IsHandle(best.Value))) return best;
            var handle = FindTopmostInteractivePrimitive(primitives, ground, zoom, exclusiveAnchorId, rayOnlyAnchor, handlesOnly: true);
            return handle ?? best;
        }

        /// <summary>A tool's handle or capture (a disjoint tool id) or an entity's own sub-element handle — what keeps priority over a unit's point.</summary>
        private static bool IsHandle(in DebugPrimitive prim) => prim.BoxAnchorId >= (1L << 40) || prim.SubElementId != 0;

        private static DebugPrimitive? FindTopmostInteractivePrimitive(
            ReadOnlySpan<DebugPrimitive> primitives,
            Vector2 testPos,
            float zoom,
            long? exclusiveAnchorId = null,
            Func<long, bool>? rayOnlyAnchor = null,
            bool handlesOnly = false)
        {
            DebugPrimitive? best = null;
            float bestDistSq = float.MaxValue;   // ⭐ CE-3147 — the nearest-wins tie-break among equal layers
            int bestRank = -1;                   // ⭐ CE-4957 — 2 tool / sub-element handle · 1 a unit's point (pick box) · 0 any other hit
            float effZoom = zoom > 0f ? zoom : 1f;

            for (int i = primitives.Length - 1; i >= 0; i--)
            {
                ref readonly var prim = ref primitives[i];
                if (PrimitiveKind.IsMeta(prim.Shape) || PrimitiveKind.IsPanel(prim.Shape)) continue;   // ⭐ CC-14 — only a Box2D / Sphere can hit below, so this is the same set

                if (prim.AnchorIndex == 0 && prim.SubElementId == 0 && prim.BoxAnchorId == 0) continue;
                // ⭐⭐ CE-1466 — in 3-D an entity the view DRAWS as a body is hit by the camera's RAY (its drawn box + a few pixels), never by its 2-D
                //   footprint at the ray's ground point: a press 3 m beside a 0.5 m man selected him (the 5 m symbol's 3 m half + 5 px). The host says
                //   which anchors those are (null in 2-D ⇒ unchanged); a handle / area / route / tool anchor has no body and keeps this test.
                if (rayOnlyAnchor != null && prim.BoxAnchorId != 0 && rayOnlyAnchor(prim.BoxAnchorId)) continue;

                // ⭐⭐⭐ S5 (DESIGN_Gizmo_Anchor_Identity.md §6) — ONE ID, AND IT IS THE NETWORK ID.
                //   ⛔ This used to multiplex two addressing domains:
                //        anchorId = AnchorGeneration != 0 ? AnchorIndex : BoxAnchorId
                //     ...and then compare only the VALUE, so a TOOL id matched an entity whose ECS index
                //     happened to equal it (S0 patched that by also comparing the generation).
                //   ⭐ Identity is now BoxAnchorId on BOTH sides: every entity primitive stamps its network
                //     id there (EntityPresentationGizmoShared.EmitPickBox, and the tool handles likewise),
                //     and a binding carries the same id in StructNetworkId. Tool ids come from a DISJOINT
                //     range so the single space stays unambiguous (GlobalGizmoManager.ToolAnchorIdBase).
                //   ⇒ S0's generation term is GONE: with one id space it adds nothing and reintroduces the
                //     two-domain thinking this step removes.
                long anchorId = prim.BoxAnchorId;
                if (exclusiveAnchorId.HasValue && anchorId != exclusiveAnchorId.Value) continue;
                if (handlesOnly && !IsHandle(in prim)) continue;   // ⭐ CE-4965 — the 3-D terrain-point pass tests handles only

                // ⭐⭐⭐ CE-3147 — THE PICK AREA NOW USES THE SAME SCALE THE RENDERER DRAWS WITH.
                //   🔒 User, `2026-10-09`: "select sensitive area still big, diameter shouldn't be much bigger than
                //   entity symbol." 🔴 The bug was a UNIT MISMATCH, not a bad constant: the entity's pick box is
                //   emitted as 8×8 with SizeMode defaulting to ScreenPixels (EntityPresentationGizmoShared.cs:38-45,
                //   DebugPrimitive.cs:331), the renderer scales it by 1/zoom (DebugPrimitiveRenderer2D.cs:211, applied
                //   :308-311) — and this test compared the RAW extent, scaling only the 5 px slack. ⇒ drawn half-extent
                //   8/zoom m vs pick half-extent 8 + 5/zoom m: equal only at zoom 1, and at zoom 50 the sensitive area
                //   was ~400 screen px against 8 px drawn.
                //   ⭐ `geomScale` is deliberately the SAME expression as the renderer's, so draw and pick cannot
                //   drift apart again; the slack reduces to the old `5f / effZoom` / `5f`, i.e. unchanged.
                float geomScale = prim.SizeMode == SizeMode.ScreenPixels ? 1f / effZoom : 1f;
                // ⭐⭐⭐ CE-3147 — THE SLACK IS ALWAYS 5 SCREEN PIXELS, whatever the primitive's SizeMode.
                //   📐 The comparison below happens in WORLD units (an extent is multiplied by geomScale to get
                //   there), so a slack of `5f * geomScale` meant 5 METRES for a WorldMeters primitive — which would
                //   swamp an entity pick box that is now ~3 m. ⭐ Slack is a human-precision allowance: it belongs
                //   in screen space, where "within 5 px of the shape" means the same thing at every zoom.
                float hitRadius = effZoom > 0f ? 5f / effZoom : 5f;
                bool hit = false;

                if (prim.Shape == DebugPrimitiveShape.Box2D)
                {
                    // ⭐⭐⭐ CE-259ac — AN ORIENTED-BOX TEST. The renderer has ALWAYS drawn Box2D rotated
                    //   (DebugPrimitiveRenderer2D.cs:296 Raylib.DrawRectanglePro(..., prim.BoxAngleDeg, ...),
                    //   and :139 even composes the anchor's yaw for EntityLocal) while this test compared
                    //   axis-aligned extents. ⇒ 🔴 A ROTATED BOX DREW ROTATED AND PICKED AXIS-ALIGNED:
                    //   draw and pick disagreed, which is a defect in its own right. Latent only because
                    //   no production gizmo had set a non-zero angle yet — and the moment one does, a
                    //   diagonal box's pick area is its bounding square.
                    //   ⭐ It is also what makes A LINE CLICKABLE: a clickable segment IS a thin oriented
                    //     box, so with this the terminal needs no new shape and DebugPrimitive needs no
                    //     new field. See DebugPrimitive.MakePickSegment.
                    //   ⭐ Reduces EXACTLY to the old comparison when BoxAngleDeg == 0.
                    float lx = testPos.X - prim.BoxCenterX;
                    float ly = testPos.Y - prim.BoxCenterY;
                    if (prim.BoxAngleDeg != 0f)
                    {
                        // Rotate the probe INTO box space (i.e. by -angle).
                        float rad = -prim.BoxAngleDeg * (MathF.PI / 180f);
                        float c = MathF.Cos(rad), sn = MathF.Sin(rad);
                        (lx, ly) = (lx * c - ly * sn, lx * sn + ly * c);
                    }
                    hit = Math.Abs(lx) <= (prim.BoxExtentX * geomScale + hitRadius)
                       && Math.Abs(ly) <= (prim.BoxExtentY * geomScale + hitRadius);
                }
                else if (prim.Shape == DebugPrimitiveShape.Sphere)
                {
                    float dx = testPos.X - prim.BoxCenterX;
                    float dy = testPos.Y - prim.BoxCenterY;
                    float r = prim.SphereRadius * geomScale + hitRadius;
                    hit = (dx * dx + dy * dy) <= (r * r);
                }

                // ⭐⭐ CE-3147 — NEAREST WINS AMONG EQUAL LAYERS. 🔒 User: "clicking on entity in vicinity of another
                //   is ignored as the click falls into the sensitive area of the first one." 🔴 This test had NO
                //   distance term at all: among primitives on the same DebugLayer the FIRST hit in the buffer walk
                //   won, i.e. by EMISSION ORDER. ⇒ two adjacent entities always resolved to the same one, whichever
                //   was emitted first, however much closer the cursor was to the other. ⚠ The layer term still
                //   dominates — a tool handle on a higher layer must keep beating an entity underneath it.
                if (hit)
                {
                    float cdx = testPos.X - prim.BoxCenterX;
                    float cdy = testPos.Y - prim.BoxCenterY;
                    float distSq = cdx * cdx + cdy * cdy;

                    // ⭐⭐ CE-4957 (LC-29) — ONE PICK RULE: a click picks the unit whose POINT is nearest. A unit's point is its invisible pick box (IsPickTarget);
                    //   anything else that merely carries an anchor id (a drawn label box, a ring, a decoration) counts only when NO point is under the click, and never
                    //   by its layer. 🔴 The layer term used to let a neighbour's higher-layer decoration beat the nearer unit's point — a click at the squad's point
                    //   selected the soldier. ⭐ What keeps priority by LAYER is what is meant to: a tool's handle / capture (a disjoint tool id) and an entity's own
                    //   sub-element handle (SubElementId ≠ 0: an area's vertex) — they beat any point underneath, as before (CE-259r).
                    int rank = IsHandle(in prim) ? 2 : PrimitiveKind.IsPickTarget(in prim) ? 1 : 0;
                    bool wins;
                    if (best == null || rank > bestRank) wins = true;
                    else if (rank < bestRank) wins = false;
                    else if (rank == 2) wins = prim.DebugLayer > best.Value.DebugLayer || (prim.DebugLayer == best.Value.DebugLayer && distSq < bestDistSq);
                    else wins = distSq < bestDistSq || (rank == 0 && distSq == bestDistSq && prim.DebugLayer > best.Value.DebugLayer);   // points: nearest; others: nearest, the upper layer on a tie

                    if (wins)
                    {
                        best = prim;
                        bestDistSq = distSq;
                        bestRank = rank;
                    }
                }
            }

            return best;
        }
    }
}
