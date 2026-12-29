using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Diagnostics.Gizmos.Events;
using Fdp.Toolkit.Diagnostics.Gizmos.Interaction;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Hrot.Map.Common.Components;
using Fdp.Toolkit.Input;
using Hrot.ScenarioEditor.Gizmos;
using Hrot.ScenarioEditor.Map;
// ⚠ Aliased, not imported: Fdp.Toolkit.Vis2D.Abstractions also declares MapKeyboardKey, which
//   would make the Delete-key check ambiguous with the gizmo interaction one already in use.
using SelectionChangeRequest = Fdp.Toolkit.Vis2D.Abstractions.SelectionChangeRequest;

namespace Hrot.ScenarioEditor.Systems;

/// <summary>
/// ECS system that translates gizmo interaction events into <see cref="SelectionState"/>
/// component mutations.
///
/// Consumes (non-destructive read -- safe to share with DataDrivenGizmoSystem):
///   <see cref="GizmoInteractionStartedEvent"/> -- entity click: select; empty space: start rubber-band
///   <see cref="GizmoDragUpdateEvent"/>          -- rubber-band update
///   <see cref="GizmoInteractionCommitEvent"/>   -- rubber-band commit or click confirm
///   <see cref="GizmoInteractionCancelEvent"/>   -- rubber-band cancel
///   <see cref="GizmoKeyEvent"/>                 -- Delete key: destroy all selected entities
///
/// Replaces the selection logic formerly in
/// <c>Hrot.ScenarioEditor.Tools.StandardInteractionTool</c> (Phase 5 eradication).
/// </summary>
[Fdp.Core.NotState("a system/module, classified on its own")]
public sealed class SelectionInteractionSystem
{
    private readonly Func<EntityRepository> _worldOf;

    // ⭐ CE-3328 — resolved per use: a host that switches the world it shows (the Replay Browser) hands a provider.
    private EntityRepository _world => _worldOf();
    private readonly FdpEventBus _interactionBus;
    private readonly RubberBandState? _rubberBandState;
    /// <summary>⭐ B-10 K7 (§6b) — the MAP scope's gesture rows: WHICH selection effect a click has is declared in the keymap, not branched on here.</summary>
    private readonly MapGestureRouter _gestures;

    /// ⭐⭐ UXI-11 S-1 -- the component writes live in ONE place now.
    /// ⛔ This system used to carry its own SetSelected/ClearAllSelections; EcsSelectionState carries
    ///   the same two and is the view every host reads through, so keeping both would be two
    ///   implementations of "what selected looks like on the component" (ruling 9).
    /// ⭐ Constructing our own is correct, not a silent default: the view is a read-through HANDLE
    ///   with no store behind it, so an instance made here and one made by the host cannot disagree.
    private readonly Hrot.ScenarioEditor.Selection.EcsSelectionState _selection;

    /// <summary>
    /// ⭐⭐ Isolates the BUTTON from <see cref="MapMouseButton"/>'s modifier masks. ⚠ The enum is
    /// <c>[Flags]</c> and packs <c>ShiftMask</c>/<c>CtrlMask</c>/<c>AltMask</c> into bits 28-30, so
    /// <c>Button == MapMouseButton.Right</c> would be FALSE for a shift-right-click — ⛔ a bug that
    /// would appear only once someone held a modifier, which is the worst kind to ship.
    /// </summary>
    private const MapMouseButton ButtonMask = (MapMouseButton)0xFF;

    // ⭐ B-17 P5 — Shift-drag band: the band ADDS to the selection (a plain band replaces it).
    private bool    _boxAdds;

    // ⭐ B-17 P5 — a plain press on a member of a MULTI-selection must not narrow it before we know whether it is a click or the start of a
    //   drag (a drag on any selected unit moves them ALL — GroupTransform): the narrowing waits for the release and only happens when
    //   nothing was dragged. ⚠ Still "a left-click on a member of a five-selection narrows it to that one" — at the release.
    private Entity _pendingNarrow = Entity.Null;
    private Vector3 _pendingNarrowPos;
    private bool   _pendingDragged;

    // ⭐ B-17 P5 — Alt-click cycling: the unit the last Alt-click chose (a request is served a frame later, so the selection cannot say).
    private Entity _cycleLast = Entity.Null;

    // Rubber-band selection tracking.
    private bool    _isBoxSelecting;
    private Vector2 _boxStart;
    private Vector2 _boxCurrent;

    /// <summary>
    /// Optional callback fired after selection changes. Subscribe to publish network
    /// selection-change events (e.g. SelectionChangedEventDto) without coupling
    /// this system to network infrastructure.
    /// Receives (selectedEntity, worldPos). selectedEntity == Entity.Null means
    /// empty-space click (deselect all).
    /// </summary>
    public Action<Entity, System.Numerics.Vector3>? OnSelectionChanged;

    /// <summary>
    /// ⭐ B-17 P6 — whether a tool holds the keyboard (an exclusive gizmo that wants raw input — the shape and route editors): while it does, Delete is THE TOOL'S
    /// (it deletes the selected point) and this system does not also destroy the selected entities. Null = no such arbiter (a bare host or a rail): Delete deletes, as before.
    /// <c>MapInteractionPack</c> sets it from the one focus slot.
    /// </summary>
    public Func<bool>? ToolOwnsKeys { get; set; }

    /// <summary>
    /// ⭐ CE-4976 (walk 5) — who asks <i>"the squad and its men, or only the squad?"</i> when a delete takes a commander with men under it (the editor: its one
    /// confirmation slot). Null = no asker (a bare host, a rail): the unit alone goes, as before.
    /// </summary>
    public Action<DeleteQuestion>? AskDelete { get; set; }

    /// <summary>⭐ CE-4976 — the question: its title, its text, the two answers' labels and detail lines (WITH the men first — the default) and what answering does
    /// (<c>true</c> = with the men).</summary>
    public sealed record DeleteQuestion(string Title, string Text, string WithMen, string WithMenDetail, string OnlyUnits, string OnlyUnitsDetail, Action<bool> Answer);

    // ⭐ CE-4976 — the commanders a delete this frame wants to ask about: a menu Delete over a selection calls the handler once per entity, so they are gathered
    //   and asked ONCE, at the next Tick (a user action — the list is reused, empty in the steady state)
    private readonly List<Entity> _askDelete = new();

    public SelectionInteractionSystem(
        EntityRepository world,
        FdpEventBus interactionBus,
        RubberBandState? rubberBandState = null,
        Hrot.ScenarioEditor.Selection.EcsSelectionState? selection = null,
        MapGestureRouter? gestures = null)
        : this(Fixed(world), interactionBus, rubberBandState, selection, gestures) { }

    private static Func<EntityRepository> Fixed(EntityRepository world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return () => world;
    }

    /// <summary>⭐ <c>CE-3328</c> — over the world a provider returns each frame (the shown world, which a host may switch).</summary>
    public SelectionInteractionSystem(
        Func<EntityRepository> world,
        FdpEventBus interactionBus,
        RubberBandState? rubberBandState = null,
        // ⭐⭐⭐ UXI-11 — the PACK's view. ⚠ Optional only for direct test construction; ⛔ in
        //   production MapInteractionPack always passes the one it built, so this system and the
        //   host write through the same object rather than two handles over one world.
        Hrot.ScenarioEditor.Selection.EcsSelectionState? selection = null,
        MapGestureRouter? gestures = null)
    {
        _gestures        = gestures ?? MapGestureRouter.Shared;   // ⭐ the process's map keymap — one declaration, not per-host state
        _worldOf         = world          ?? throw new ArgumentNullException(nameof(world));
        _interactionBus  = interactionBus ?? throw new ArgumentNullException(nameof(interactionBus));
        _rubberBandState = rubberBandState;
        _selection       = selection ?? new Hrot.ScenarioEditor.Selection.EcsSelectionState(_worldOf);
    }

    public void Tick(float dt)
    {
        if (_askDelete.Count > 0) FlushDeleteQuestion();

        // Selection from gizmo entity clicks / rubber-band start.
        foreach (ref readonly var evt in _interactionBus.Read<GizmoInteractionStartedEvent>())
        {
            // ⭐⭐⭐ §6.7 (DESIGN_Gizmo_Anchor_Identity.md) — the token carries the anchor's NETWORK id;
            //   this system holds the world, so this is where it becomes a handle.
            //   ⛔ It used to read `evt.Token.Target` — an ECS handle the terminal had forwarded as a
            //     token payload so that no lookup was needed here. See GizmoPickToken.cs for why that
            //     payload is gone.
            //   ⚠ Entity.Null still means "empty space" and still starts a rubber band: an AnchorId of
            //     0 or -1 (the canvas sentinel) resolves to nothing, which is the same signal.
            var entity = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveAnchorId(
                _world, evt.Token.AnchorId);

            // ⭐⭐⭐ UXI-11 S-4b — §2.3's rows are BUTTON-SPECIFIC, so this is where the two gestures
            //   part company. ⛔ Until the terminal tagged the button, a right-release and a left-press
            //   arrived as the same event and every press took the left branch below.
            bool isRight = (evt.Button & ButtonMask) == MapMouseButton.Right;
            var button = isRight ? GestureButton.Right : GestureButton.Left;

            if (entity.IsNull)
            {
                if (isRight)
                {
                    // ⭐ A4 / R-4163 — right-click on empty space leaves the selection ALONE (its menu is the empty-space menu only:
                    //   measure, add entity here …). 🔒 "if there are entities selected and I right click the empty space, the menu should be for
                    //   the empty space only, not for the selection". ⛔ SUPERSEDED: §2.3 row 3 "right-click on empty space CLEARS".
                    //   ⛔ It must not start a rubber band either: a band is a left-drag gesture. ⭐ K7: the map scope's row says so
                    //   (map.menu.empty) — there is nothing to do here, the terminal opens the menu.
                    continue;
                }

                // Empty-space press: begin rubber-band selection — ⭐ K7: when the map scope binds a left DRAG on ground to the band.
                var drag = new MapGesture(button, GestureKind.Drag, ModifiersOf(evt.Button), GestureTarget.Ground);
                if (!_gestures.ResolveMap(in drag, out var bandRow)) continue;
                bool bandAdds = MapGestureIds.Is(bandRow, MapGestureIds.BandAdd);
                if (!bandAdds && !MapGestureIds.Is(bandRow, MapGestureIds.Band)) continue;
                _isBoxSelecting = true;
                _boxAdds = bandAdds;
                _pendingNarrow = Entity.Null;
                _boxStart   = new Vector2(evt.WorldPos.X, evt.WorldPos.Y);
                _boxCurrent = _boxStart;
                if (_rubberBandState != null)
                {
                    _rubberBandState.IsActive = false;
                    _rubberBandState.Start    = _boxStart;
                    _rubberBandState.Current  = _boxStart;
                    // ⭐ CE-1136 — in 3-D the band is the screen rectangle between the press and the cursor
                    var screen = _rubberBandState.Projector?.Invoke(evt.WorldPos);
                    _rubberBandState.InScreen = screen.HasValue;
                    _rubberBandState.ScreenStart = _rubberBandState.ScreenCurrent = screen ?? default;
                }
            }
            else if (_world.IsAlive(entity))
            {
                // ⭐⭐⭐ UXI-11 S-4b — §2.3's rows are BUTTON-SPECIFIC, so this is where the two gestures
                //   part company. ⭐ B-10 K7 — and TARGET-specific: the map scope declares them (MapGestureBindings):
                //   map.menu.selection = a right-click INSIDE the selection leaves it alone — 🔒 ruled 2026-08-12, load-bearing: the 2026-09-10
                //   fan-out ruling ("a menu opened on a selection affects all selected") is impossible if the gesture that opens the menu
                //   destroys the multi-selection. ⛔ NOT applied to a left-press (map.select): a left-click on a member of a five-selection
                //   must still narrow it to that one. ⚠ A right-click OUTSIDE the selection (map.menu.entity) still replaces it.
                var target = _selection.IsSelected(entity) ? GestureTarget.Selected : GestureTarget.Entity;
                var gesture = new MapGesture(button, GestureKind.Click, ModifiersOf(evt.Button), target);
                if (!_gestures.ResolveMap(in gesture, out var row)) continue;   // unbound ⇒ not ours
                if (MapGestureIds.Is(row, MapGestureIds.MenuSelection))
                {
                    OnSelectionChanged?.Invoke(entity, evt.WorldPos);
                    continue;
                }
                bool isAdd = MapGestureIds.Is(row, MapGestureIds.SelectAdd), isToggle = MapGestureIds.Is(row, MapGestureIds.SelectToggle), isCycle = MapGestureIds.Is(row, MapGestureIds.SelectCycle);
                if (!isAdd && !isToggle && !isCycle && !MapGestureIds.Is(row, MapGestureIds.Select) && !MapGestureIds.Is(row, MapGestureIds.MenuEntity)) continue;   // the menu / band rows are not selection effects
                _pendingNarrow = Entity.Null;

                // ⭐ B-17 P5 — the modifier rows (declared in MapGestureBindings, never keys checked here): Shift adds · Ctrl toggles · Alt cycles the overlapped units.
                var group = GroupOf(entity);   // ⭐ CE-5008 (R-5041) — one member of a placed row stands for the whole group (Alt-click, below, still picks the single unit)
                if (isAdd)    { Request(group is null ? SelectionChangeRequest.AddTo(entity, "Map.ShiftClick") : SelectionChangeRequest.AddTo(group, "Map.ShiftClick")); OnSelectionChanged?.Invoke(entity, evt.WorldPos); continue; }
                if (isToggle)
                {
                    if (_selection.IsSelected(entity)) { if (group is null) Request(SelectionChangeRequest.RemoveFrom(entity, "Map.CtrlClick")); else foreach (var m in group) Request(SelectionChangeRequest.RemoveFrom(m, "Map.CtrlClick")); }
                    else Request(group is null ? SelectionChangeRequest.AddTo(entity, "Map.CtrlClick") : SelectionChangeRequest.AddTo(group, "Map.CtrlClick"));
                    OnSelectionChanged?.Invoke(entity, evt.WorldPos);
                    continue;
                }
                if (isCycle)
                {
                    var next = NextOverlapped(entity, evt.WorldPos);
                    _cycleLast = next;
                    Request(SelectionChangeRequest.ReplaceWith(next, "Map.AltClick"));
                    OnSelectionChanged?.Invoke(next, evt.WorldPos);
                    continue;
                }
                _cycleLast = Entity.Null;

                // ⭐ B-17 P5 — a plain LEFT press on a member of a multi-selection waits for the release (see _pendingNarrow).
                if (!isRight && target == GestureTarget.Selected && _selection.SelectedEntities.Count > 1)
                {
                    _pendingNarrow = entity; _pendingNarrowPos = evt.WorldPos; _pendingDragged = false;
                    continue;
                }

                // ⭐⭐⭐ UXI-11 S-4 — A MAP CLICK IS A REQUEST NOW, like every other surface.
                // 🔴 This closes a defect S-3 introduced: the hand-syncs that pointed each host's
                //    IInspectorContext at a map click were deleted in favour of the NOTIFICATION —
                //    but this system wrote the component DIRECTLY and announced nothing, so the
                //    details pane stopped following map clicks on every host. Requesting fixes it
                //    for all of them at once, because the request system is what announces.
                // ⚠ The callback still fires IMMEDIATELY: it means "the operator clicked this
                //   entity", which is true now — ⛔ not "the selection is X", which is true next frame.
                // ⭐ B-17 P5 — the modifier masks are read ABOVE (Shift => Add, Ctrl => toggle, Alt => cycle), through the map scope's rows.
                Request(group is null ? SelectionChangeRequest.ReplaceWith(entity, isRight ? "Map.RightClick" : "Map.Click")
                                      : SelectionChangeRequest.ReplaceWith(group, isRight ? "Map.RightClick" : "Map.Click"));
                OnSelectionChanged?.Invoke(entity, evt.WorldPos);
            }
        }

        // Rubber-band position update.
        foreach (ref readonly var evt in _interactionBus.Read<GizmoDragUpdateEvent>())
        {
            if (!_pendingNarrow.IsNull) _pendingDragged = true;   // ⭐ B-17 P5 — the press became a drag: the selection stays whole, the drag moves it all
            if (!_isBoxSelecting) continue;
            _boxCurrent = new Vector2(evt.WorldPos.X, evt.WorldPos.Y);
            if (_rubberBandState != null)
            {
                _rubberBandState.IsActive = true;
                _rubberBandState.Current  = _boxCurrent;
                if (_rubberBandState.InScreen && _rubberBandState.Projector?.Invoke(evt.WorldPos) is { } screen)
                    _rubberBandState.ScreenCurrent = screen;   // ⭐ CE-1136
            }
        }

        // Commit: finalise rubber-band selection (or treat tiny drag as deselect).
        foreach (ref readonly var evt in _interactionBus.Read<GizmoInteractionCommitEvent>())
        {
            if (!_pendingNarrow.IsNull)
            {
                var pending = _pendingNarrow; _pendingNarrow = Entity.Null;
                if (!_pendingDragged && _world.IsAlive(pending))
                {
                    Request(GroupOf(pending) is { } pendingGroup ? SelectionChangeRequest.ReplaceWith(pendingGroup, "Map.Click") : SelectionChangeRequest.ReplaceWith(pending, "Map.Click"));
                    OnSelectionChanged?.Invoke(pending, _pendingNarrowPos);
                }
            }
            if (!_isBoxSelecting) continue;
            _isBoxSelecting = false;
            if (_rubberBandState != null) _rubberBandState.IsActive = false;
            ExecuteBoxSelection();
        }

        // Cancel: abort rubber-band.
        foreach (ref readonly var evt in _interactionBus.Read<GizmoInteractionCancelEvent>())
        {
            _pendingNarrow = Entity.Null;
            if (!_isBoxSelecting) continue;
            _isBoxSelecting = false;
            if (_rubberBandState != null) _rubberBandState.IsActive = false;
        }

        // Delete key: destroy all currently selected entities.
        foreach (ref readonly var key in _interactionBus.Read<GizmoKeyEvent>())
        {
            if (key.Key != MapKeyboardKey.Delete || key.IsPressed) continue;
            if (ToolOwnsKeys?.Invoke() == true) continue;   // ⭐ B-17 P6 — a tool that takes raw input owns Delete (the shape / route editors delete a POINT with it, never the selected unit or route)
            DeleteSelected("Map.DeleteKey");
        }
    }

    /// <summary>
    /// ⭐ The user delete of THE SELECTION — the map's Delete key and ⭐ CE-6592 (found re-measuring CE-6611) <i>Edit ▸ Delete</i> (which works wherever the keyboard is: the ORBAT tree,
    /// a panel — the map's key needs the map to hold the keyboard): one path, one undo step. A recording is never edited. Returns how many were selected (0 = nothing to delete).
    /// </summary>
    public int DeleteSelected(string reason)
    {
        if (Fdp.Toolkit.Replay.ReplayState.IsActive(_world)) return 0;   // ⭐ DAR F7 — a recording is not edited
        var toDestroy = new List<Entity>();
        var q = _world.Query().With<SelectionState>().WithLifecycle(EntityLifecycle.All).Build();
        foreach (var e in q)
        {
            if (!_world.IsAlive(e)) continue;
            var s = _world.GetComponent<SelectionState>(e);
            if (!s.IsSelected && !s.IsPrimarySelection) continue;
            toDestroy.Add(e);
        }

        // ⭐ CE-5017 (TE-9) — deleting several is ONE undo step (a row of obstacles, ten trees), as the menu's Delete over the selection is
        // ⭐ CE-4976 — a squad with men under it asks first (the answer deletes, and clears the selection, then)
        if (toDestroy.Count > 0 && Delete(toDestroy))
            Request(SelectionChangeRequest.ClearAll(reason));
        return toDestroy.Count;
    }

    /// <summary>
    /// ⭐ CE-4976 (walk 5) — THE user delete of <paramref name="units"/> (the Delete key and the menu's Delete, one path): when one of them commands men who are not
    /// themselves being deleted and an <see cref="AskDelete"/> is set, the question is asked (once, next Tick) and nothing is deleted yet — returns false; otherwise
    /// the units alone are deleted now, as one step — returns true.
    /// </summary>
    public bool Delete(IReadOnlyList<Entity> units)
    {
        if (AskDelete is not null && MenUnder(_world, units) > 0)
        {
            foreach (var u in units) if (!_askDelete.Contains(u)) _askDelete.Add(u);
            return false;
        }
        DeleteUnits(_world, units, withMembers: false);
        return true;
    }

    private void FlushDeleteQuestion()
    {
        var units = _askDelete.ToArray();
        _askDelete.Clear();
        if (AskDelete is not { } ask) return;
        int men = MenUnder(_world, units);
        if (men == 0) { DeleteUnits(_world, units, withMembers: false); return; }
        string who = units.Length == 1 ? Fdp.Toolkit.Squad.Command.CommandReportText.UnitName(_world, units[0]) is { Length: > 0 } n ? n : "the unit" : $"the {units.Length} units";
        // ⭐ CE-4982 finding 3 (P3) — a sub-unit is not a man: "its 3 units and 27 men", never "its 30 men"
        var (subUnits, soldiers) = UnitsAndMenUnder(_world, units);
        string menWord = (soldiers == 1 ? "1 man" : $"{soldiers} men");
        if (subUnits > 0) menWord = (subUnits == 1 ? "1 unit" : $"{subUnits} units") + (soldiers > 0 ? " and " + menWord : "");
        ask(new DeleteQuestion(
            Title: units.Length == 1 ? $"Delete {who}" : "Delete the units",
            Text: units.Length == 1 ? $"{who} has {menWord} {(CommandsAnyone(_world, units) ? "under it" : "aboard")}." : $"{who} have {menWord} under them.",
            WithMen: units.Length == 1 ? $"Delete {who} and its {menWord}" : $"Delete {who} and the {menWord} under them",
            WithMenDetail: "everyone goes — one undo step puts them all back",
            OnlyUnits: $"Only {who} (the men stay)",
            OnlyUnitsDetail: "the men stay on the map as loose soldiers",
            Answer: withMen =>
            {
                DeleteUnits(_world, units, withMen);
                Request(SelectionChangeRequest.ClearAll("Map.Delete"));
            }));
    }

    /// <summary>⭐ CE-4976 — how many live men are under <paramref name="units"/> (recursively) or aboard them (CE-15030) who are not among them.</summary>
    public static int MenUnder(EntityRepository world, IReadOnlyList<Entity> units)
    {
        var under = new List<Entity>();
        CollectWith(world, units, under, null);
        return under.Count;
    }

    /// <summary>
    /// ⭐ CE-15030 (found walking tutorial T82) — everything that goes with <paramref name="units"/>: into <paramref name="men"/> (null = the men stay) those they command and those ABOARD
    /// them; into <paramref name="weapons"/> the weapon systems on them — a truck's cannon, a gunner's missile — which are never anything on their own. 📐 Before, a deleted gun truck left its
    /// gunner and its cannon hanging in the air. A carrier comes before what it carries. A user action, so it may allocate.
    /// </summary>
    private static void CollectWith(EntityRepository world, IReadOnlyList<Entity> units, List<Entity>? men, List<Entity>? weapons)
    {
        var seen = new HashSet<Entity>(units);
        var carriers = new List<Entity>(units);
        if (men is not null)
        {
            foreach (var u in units) Fdp.Core.CommandHierarchy.UnitRoster.CollectMembers(world, u, men, seen);
            carriers.AddRange(men);
        }
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>()) return;
        for (int c = 0; c < carriers.Count; c++)   // grows as it goes: a jeep aboard a ferry has its own crew
        {
            if (!world.IsAlive(carriers[c]) || !world.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(carriers[c])) continue;
            var seats = world.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(carriers[c]).Passengers;
            for (int i = 0; i < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity; i++)
            {
                var p = seats[i];
                if (p.IsNull || !world.IsAlive(p) || seen.Contains(p)) continue;
                var into = Fdp.Toolkit.Combat.WeaponSystems.IsWeaponSystem(world, p) ? weapons : men;
                if (into is null) continue;
                seen.Add(p); into.Add(p); carriers.Add(p);
            }
        }
    }

    private static bool CommandsAnyone(EntityRepository world, IReadOnlyList<Entity> units)
    {
        var seen = new HashSet<Entity>(units); var under = new List<Entity>();
        foreach (var u in units) Fdp.Core.CommandHierarchy.UnitRoster.CollectMembers(world, u, under, seen);
        return under.Count > 0;
    }

    /// <summary>A vehicle aboard another is no man.</summary>
    private static bool IsVehicle(EntityRepository world, Entity e)
        => world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() && world.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(e)
           && !(world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PersonCarrier>() && world.HasComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>(e));

    /// <summary>⭐ CE-4982 (P3) — who is under <paramref name="units"/>, split: the sub-units (they command someone alive) and the men (the rest).</summary>
    public static (int Units, int Men) UnitsAndMenUnder(EntityRepository world, IReadOnlyList<Entity> units)
    {
        var under = new List<Entity>();
        CollectWith(world, units, under, null);
        int sub = 0;
        var probe = new List<Entity>(); var none = new HashSet<Entity>();
        foreach (var m in under)
        {
            probe.Clear(); none.Clear(); none.Add(m);
            Fdp.Core.CommandHierarchy.UnitRoster.CollectMembers(world, m, probe, none);
            if (probe.Count > 0 || IsVehicle(world, m)) sub++;
        }
        return (sub, under.Count - sub);
    }

    /// <summary>⭐ CE-4976 — deletes <paramref name="units"/>, and with <paramref name="withMembers"/> everyone under them (the men before their commander), as ONE undo step.</summary>
    public static void DeleteUnits(EntityRepository world, IReadOnlyList<Entity> units, bool withMembers)
    {
        var all = new List<Entity>(); var weapons = new List<Entity>();
        CollectWith(world, units, withMembers ? all : null, weapons);
        all.Reverse();   // the deepest first
        weapons.Reverse();
        all.InsertRange(0, weapons);   // ⭐ CE-15030 — a weapon goes with what carries it
        // ⭐ CE-18058 (ship; found walking tutorial T45) — what a placement brought goes with it (a deleted APC left its driver and gun): before their host, once each
        var came = new List<Entity>();
        foreach (var u in units) Hrot.Common.EntityCreation.SeatPresets.CameWith(world, u, came);
        foreach (var u in units) Hrot.UI.Common.AddEntity.StationBirth.PostsOf(world, u, came);   // ⭐ CE-6695 (LP-4) — a station's building takes its post
        foreach (var c in came) if (!all.Contains(c)) all.Add(c);
        foreach (var u in units) if (!all.Contains(u)) all.Add(u);
        bool bracket = all.Count > 1;
        if (bracket) Fdp.Toolkit.Replication.Edits.EditSteps.Begin(world, "Delete");
        try { foreach (var e in all) DeleteEntity(world, e); }
        finally { if (bracket) Fdp.Toolkit.Replication.Edits.EditSteps.End(world); }
    }

    /// <summary>⭐ CE-4410 — THE delete of one entity, shared by the Delete key and the map / inspector entity menu's Delete (one path, never two): a replicated entity goes
    /// through the edit framework (⭐ CE-4276 F2 — the request id end to end; a non-owner asks the owner and keeps the replica until it is disposed), a local one is destroyed here.</summary>
    public static void DeleteEntity(EntityRepository world, Entity e)
    {
        if (!world.IsAlive(e)) return;
        if (Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, e) > 0)   // an id of 0 is "no durable identity" — nothing to ask an owner about
            Fdp.Toolkit.Replication.Edits.Edits.Submit(world, Fdp.Toolkit.Replication.Edits.EditOp.Delete(e, "Delete"));
        else
            world.DestroyEntity(e);
    }

    /// <summary>
    /// Clears all ECS SelectionState components. Call before a world reset.
    ///
    /// <para>⭐⭐ <b>Deliberately IMMEDIATE, unlike every gesture above.</b> A world reset cannot wait a
    /// frame for a request to be served — the world it would apply to is the one being torn down.
    /// ⛔ It is also the only member of this class with no production caller: it exists for the reset
    /// path and the rails, which is why it is safe for it to bypass the request.</para>
    /// </summary>
    public void ClearAllSelections() => _selection.ClearCore();

    /// <summary>
    /// ⭐ CE-5008 (R-5041) — every live entity of <paramref name="entity"/>'s <see cref="Fdp.Toolkit.Terrain.PlacementGroup"/> (a placed row of obstacles), or null when it is in none / alone. A user click, so the scan may allocate.
    /// </summary>
    private List<Entity>? GroupOf(Entity entity)
    {
        if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.PlacementGroup>() || !_world.HasComponent<Fdp.Toolkit.Terrain.PlacementGroup>(entity)) return null;
        uint id = _world.GetComponentRO<Fdp.Toolkit.Terrain.PlacementGroup>(entity).Id;
        if (id == 0) return null;
        var members = new List<Entity>();
        foreach (var e in _world.Query().With<Fdp.Toolkit.Terrain.PlacementGroup>().Build())
            if (_world.GetComponentRO<Fdp.Toolkit.Terrain.PlacementGroup>(e).Id == id) members.Add(e);
        return members.Count > 1 ? members : null;
    }

    /// <summary>
    /// ⭐⭐⭐ Every gesture goes through here — 🔒 §2.7.3 rule 1, <c>SelectionRequestSystem</c> is the
    /// only writer. ⚠ One frame later than the direct write it replaces; §2.5 rules that structural.
    /// </summary>
    private void Request(SelectionChangeRequest request)
        => _world.Bus.PublishManaged(request);

    /// <summary>
    /// Finalises a rubber-band selection. Selects all entities with
    /// <see cref="NetworkIdentity"/> whose <see cref="SimTransform"/> position lies within
    /// the drag rectangle. A drag smaller than 2 world units in both axes is treated as
    /// a click-on-empty-space (deselect all).
    /// </summary>
    private void ExecuteBoxSelection()
    {
        if (_rubberBandState is { InScreen: true, Projector: { } projector }) { ExecuteScreenBoxSelection(_rubberBandState, projector); return; }

        float dx = Math.Abs(_boxCurrent.X - _boxStart.X);
        float dy = Math.Abs(_boxCurrent.Y - _boxStart.Y);
        if (dx < 2f && dy < 2f)
        {
            // Tiny drag: treat as deselect-all click.
            EmptyClick();
            return;
        }

        float minX = Math.Min(_boxStart.X, _boxCurrent.X);
        float maxX = Math.Max(_boxStart.X, _boxCurrent.X);
        float minY = Math.Min(_boxStart.Y, _boxCurrent.Y);
        float maxY = Math.Max(_boxStart.Y, _boxCurrent.Y);

        // ⭐⭐⭐ UXI-11 S-4 — ONE request carrying the whole set, rather than a clear plus N writes.
        // ⭐ This is what SelectionChangeMode was for: a rubber band is a single Replace, so the ring,
        //   the panels and the announcement all see the finished selection instead of N intermediate
        //   ones. ⛔ The old loop published nothing at all.
        var inBox = new List<Entity>();

        var q = _world.Query().With<SimTransform>().WithLifecycle(EntityLifecycle.All).Build();
        foreach (var e in q)
        {
            if (!InBand(e)) continue;
            ref readonly var tf = ref _world.GetComponentRO<SimTransform>(e);
            float px = tf.Position.X;
            float py = tf.Position.Y;
            if (px >= minX && px <= maxX && py >= minY && py <= maxY)
                inBox.Add(e);
        }

        RequestBand(inBox);
    }

    /// <summary>⭐ CE-4977 (walk 5) — what a band takes: a live entity with a network id, ⛔ never a terrain OBJECT (a lamp, a door, a fence
    /// post baked into the terrain — 507 of tut-1's 515 entities). A band is a gesture for gathering units; a terrain object is still picked
    /// by a click (an order may target a door). Placed terrain features are refused later by <c>TerrainLock</c> (TE-17).</summary>
    private bool InBand(Entity e)
        => _world.IsAlive(e) && _world.HasComponent<NetworkIdentity>(e)
           && !_world.HasManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>(e);

    /// <summary>⭐ B-17 P5 — the band's result: a Shift-band ADDS to the selection, a plain band replaces it.</summary>
    private void RequestBand(List<Entity> inBox)
        => Request(_boxAdds ? SelectionChangeRequest.AddTo(inBox, "Map.RubberBand.Add") : SelectionChangeRequest.ReplaceWith(inBox, "Map.RubberBand"));

    /// <summary>⭐ CE-1136 — the 3-D band: a drag under <see cref="ScreenClickPixels"/> is a click on empty space (clears); otherwise every
    /// entity with a <see cref="NetworkIdentity"/> whose position projects inside the screen rectangle (and lies in front of the eye).</summary>
    private void ExecuteScreenBoxSelection(RubberBandState band, Func<Vector3, Vector2?> projector)
    {
        var a = band.ScreenStart; var b = band.ScreenCurrent;
        if (Math.Abs(a.X - b.X) < ScreenClickPixels && Math.Abs(a.Y - b.Y) < ScreenClickPixels)
        {
            EmptyClick();
            return;
        }
        var min = Vector2.Min(a, b); var max = Vector2.Max(a, b);
        var inBox = new List<Entity>();
        foreach (var e in _world.Query().With<SimTransform>().WithLifecycle(EntityLifecycle.All).Build())
        {
            if (!InBand(e)) continue;
            if (projector(_world.GetComponentRO<SimTransform>(e).Position) is not { } p) continue;
            if (p.X >= min.X && p.X <= max.X && p.Y >= min.Y && p.Y <= max.Y) inBox.Add(e);
        }
        RequestBand(inBox);
    }

    /// <summary>⭐ B-10 K7 — a click on empty ground: cleared when the map scope's left click on ground is <c>map.clear</c> (R-4163).</summary>
    private void EmptyClick()
    {
        if (_boxAdds) return;   // ⭐ B-17 P5 — a Shift-drag that did not go anywhere adds nothing and clears nothing
        var click = new MapGesture(GestureButton.Left, GestureKind.Click, GestureModifiers.None, GestureTarget.Ground);
        if (!_gestures.ResolveMap(in click, out var row) || !MapGestureIds.Is(row, MapGestureIds.Clear)) return;
        Request(SelectionChangeRequest.ClearAll("Map.EmptyClick"));
        OnSelectionChanged?.Invoke(Entity.Null, new Vector3(_boxStart.X, _boxStart.Y, 0f));
    }

    /// <summary>
    /// ⭐ B-17 P5 — Alt-click: the units OVERLAPPED under <paramref name="at"/> are those whose own pick area (<c>EntityFootprint.InteractionRadiusMetres</c>, the same query
    /// select and drag use) contains the point; they are cycled in entity-index order. The first Alt-click gives the unit that was picked, each next one the next unit; the
    /// reference is the unit the last Alt-click chose, else the primary selection. ⚠ The pick itself names ONE unit (the terminal's hit-test), so the set comes from the world.
    /// </summary>
    private Entity NextOverlapped(Entity picked, Vector3 at)
    {
        var hits = new List<Entity>();
        foreach (var e in _world.Query().With<SimTransform>().WithLifecycle(EntityLifecycle.All).Build())
        {
            if (!_world.IsAlive(e) || !_world.HasComponent<NetworkIdentity>(e)) continue;
            var p = _world.GetComponentRO<SimTransform>(e).Position;
            float r = Fdp.Toolkit.Diagnostics.Gizmos.EntityFootprint.InteractionRadiusMetres(_world, e);
            if (e == picked || (Math.Abs(p.X - at.X) <= r && Math.Abs(p.Y - at.Y) <= r)) hits.Add(e);
        }
        if (hits.Count < 2) return picked;
        hits.Sort((a, b) => a.Index.CompareTo(b.Index));

        Entity reference = !_cycleLast.IsNull && hits.Contains(_cycleLast) ? _cycleLast
                         : _selection.PrimarySelected is { } primary && !primary.IsNull && hits.Contains(primary) ? primary
                         : Entity.Null;
        if (reference.IsNull) return picked;
        return hits[(hits.IndexOf(reference) + 1) % hits.Count];
    }

    /// <summary>The modifiers the terminal packed into the button's high bits (<see cref="MapMouseButton.ShiftMask"/> …).</summary>
    private static GestureModifiers ModifiersOf(MapMouseButton button)
        => ((button & MapMouseButton.ShiftMask) != 0 ? GestureModifiers.Shift : 0)
         | ((button & MapMouseButton.CtrlMask) != 0 ? GestureModifiers.Ctrl : 0)
         | ((button & MapMouseButton.AltMask) != 0 ? GestureModifiers.Alt : 0);

    /// <summary>⭐ CE-1136 — a 3-D drag smaller than this (px, both ways) is a click.</summary>
    public const float ScreenClickPixels = 4f;
}

