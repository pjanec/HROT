using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Diagnostics.Gizmos.Interaction;
using Fdp.Toolkit.Diagnostics.Gizmos.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Vis2D.Abstractions;
using MapMouseButton = Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton;
using MapKeyboardKey = Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey;
using Hrot.Common.Constants;
using Hrot.Core.Mission;
using Hrot.ScenarioEditor.Map;
using Hrot.UI.Common.Facades;
using Xunit;

namespace Hrot.Presentation.Tests.Gizmos;

/// <summary>
/// ⭐⭐ <c>CE-3171</c> (docs/DESIGN_Entity_Control.md §8a, §7 S3) — the RTS command tool: LMB selects (Shift adds, empty ground
/// clears) through the one selection request; RMB on a hostile attacks it, anywhere else moves every selected unit there; the
/// tool is exclusive (so the map's menus are off) and Esc leaves; it exists only where the map can order units.
/// </summary>
public sealed class RtsCommandToolTests : IDisposable
{
    private readonly EntityRepository _w = new();
    private readonly NetworkEntityMap _map = new();
    private readonly HitAt _pick = new();

    public RtsCommandToolTests()
    {
        _w.RegisterComponent<SimTransform>();
        _w.RegisterComponent<NetworkIdentity>();
        _w.RegisterComponent<EntityInfo>();
        _w.SetSingletonManaged(_map);
    }

    public void Dispose() => _w.Dispose();

    /// <summary>A station whose map has one entity under each registered point.</summary>
    private sealed class HitAt : IMapPickService
    {
        public readonly Dictionary<Vector2, int> Under = new();
        public Task<GeoPoint> PickLocationAsync(CancellationToken ct = default) => new TaskCompletionSource<GeoPoint>().Task;
        public Task<int> PickEntityAsync(string[]? filterPresets = null, CancellationToken ct = default) => new TaskCompletionSource<int>().Task;
        public Task<IReadOnlyList<int>> PickAreaEntitiesAsync(string[]? filterPresets = null, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<int>>(Array.Empty<int>());
        public int EntityAt(Vector2 worldXY) => Under.TryGetValue(worldXY, out int id) ? id : -1;
    }

    private Entity Unit(int id, ForceId side, Vector2 at)
    {
        var e = _w.CreateEntity();
        _w.AddComponent(e, new SimTransform { Position = new Vector3(at, 0) });
        _w.AddComponent(e, new NetworkIdentity(id));
        _w.AddComponent(e, new EntityInfo { ForceId = side });
        _map.Register(id, e);
        _pick.Under[at] = (int)id;
        _w.SetDisType(e, new DISEntityType { Value = (3UL << 56) | (1UL << 48) | (225UL << 32) | (1UL << 24) });   // ⭐ CE-2143 — a soldier
        return e;
    }

    private RtsCommands Commands(params Entity[] selected) => new(_w, () => selected, () => _pick);

    private T[] Read<T>() where T : class
    {
        _w.Bus.SwapBuffers();
        return _w.Bus.ReadManaged<T>().ToArray();
    }

    [Fact]
    public void CE3171_LeftClick_SelectsTheUnit_ShiftAdds_EmptyGroundClears()
    {
        var a = Unit(10, ForceId.Friend, new Vector2(1, 1));
        var rts = Commands();

        rts.Select(new Vector2(1, 1), additive: false);
        var replace = Assert.Single(Read<SelectionChangeRequest>());
        Assert.Equal(SelectionChangeMode.Replace, replace.Mode);
        Assert.Equal(a, Assert.Single(replace.Entities));

        rts.Select(new Vector2(1, 1), additive: true);
        Assert.Equal(SelectionChangeMode.Add, Assert.Single(Read<SelectionChangeRequest>()).Mode);

        rts.Select(new Vector2(50, 50), additive: false);
        Assert.Equal(SelectionChangeMode.Clear, Assert.Single(Read<SelectionChangeRequest>()).Mode);
        rts.Select(new Vector2(50, 50), additive: true);   // Shift on empty ground keeps the selection
        Assert.Empty(Read<SelectionChangeRequest>());
    }

    [Fact]
    public void CE3171_RightClick_OnAHostile_AttacksIt_WithEverySelectedUnit()
    {
        var a = Unit(10, ForceId.Friend, new Vector2(1, 1));
        var b = Unit(11, ForceId.Friend, new Vector2(2, 1));
        Unit(20, ForceId.Hostile, new Vector2(40, 0));

        Assert.Equal(2, Commands(a, b).Command(new Vector2(40, 0)));
        var orders = Read<AssignTacticalIntentEvent>();
        Assert.Equal(2, orders.Length);
        Assert.All(orders, o => Assert.Equal("Order.Attack", o.IntentId));     // ⭐ CE-2143 — the EnemyClick order; the unit picks how
        Assert.All(orders, o => Assert.Contains("\"Target\":20", o.JsonParams));
        Assert.Equal(new[] { a, b }, orders.Select(o => o.Entity).ToArray());
    }

    /// <summary>⭐ CE-1133 / CE-1978 — ONE order per gesture: the ground click is Move, the enemy click Attack, and no other order claims either. 📐 The convoy
    /// order (CE-9004) was bound to GroundClick too; it sorts first, so every RTS ground right-click became a Convoy order that needs a form — no unit moved,
    /// and this suite went red. ✅ Red-proof: the convoy gesture back ⇒ red.</summary>
    [Fact]
    public void CE1133_EachClickGesture_NamesExactlyOneOrder()
    {
        foreach (var (gesture, order) in new[] { (Hrot.Map.Definitions.Behavior.Orders.OrderGesture.GroundClick, "Move"), (Hrot.Map.Definitions.Behavior.Orders.OrderGesture.EnemyClick, "Attack") })
        {
            var all = Hrot.Common.Orders.OrderMenu.Orders.Where(o => o.Gesture == gesture).Select(o => o.Name).ToArray();
            Assert.Equal(new[] { order }, all);
        }
    }

    [Fact]
    public void CE3171_RightClick_OnGround_OrAFriendOrANeutral_MovesThere()
    {
        var a = Unit(10, ForceId.Friend, new Vector2(1, 1));
        Unit(12, ForceId.Friend, new Vector2(5, 5));
        Unit(30, ForceId.Neutral, new Vector2(9, 9));
        var rts = Commands(a);

        foreach (var at in new[] { new Vector2(120, -40), new Vector2(5, 5), new Vector2(9, 9) })
        {
            Assert.Equal(1, rts.Command(at));
            var move = Assert.Single(Read<AssignTacticalIntentEvent>());
            Assert.Equal("Order.Move", move.IntentId);                            // ⭐ CE-2143 — the GroundClick order
            Assert.Contains($"\"Location\":[{at.X},{at.Y}]", move.JsonParams); // ⭐ CE-4575 — local metres [x, y] (S0 item 5; ⭐ CE-3713: a 2-D click gives no height); ⛔ was [y, x]
        }
    }

    [Fact]
    public void CE3171_TheGizmo_IsExclusive_RoutesItsGestures_AndEscLeaves()
    {
        var a = Unit(10, ForceId.Friend, new Vector2(1, 1));
        Unit(20, ForceId.Hostile, new Vector2(40, 0));
        bool removed = false;
        var gizmo = new RtsCommandGizmo(Commands(a), () => removed = true);
        Assert.True(gizmo.RequiresExclusiveFocus, "exclusive focus is what switches the map's menus off");
        Assert.True(gizmo.WantsRawInput);

        gizmo.OnKeyEvent(MapKeyboardKey.LeftShift, isPressed: true);
        gizmo.OnMouseEvent(MapMouseButton.Left, isPressed: false, new Vector3(1, 1, 0));
        Assert.Equal(SelectionChangeMode.Add, Assert.Single(Read<SelectionChangeRequest>()).Mode);

        gizmo.OnMouseEvent(MapMouseButton.Right, isPressed: true, new Vector3(40, 0, 0));
        Assert.Empty(Read<AssignTacticalIntentEvent>());               // ⭐ CE-1077 — not on the press …
        gizmo.OnMouseEvent(MapMouseButton.Right, isPressed: false, new Vector3(40, 0, 0));
        Assert.Equal("Order.Attack", Assert.Single(Read<AssignTacticalIntentEvent>()).IntentId);   // … on the click's release
        Assert.False(removed, "RMB commands; it does not cancel the tool");

        gizmo.OnKeyEvent(MapKeyboardKey.Escape, isPressed: true);
        Assert.False(removed, "R-4163 — RTS is sticky: Esc never leaves it (only View ▸ RTS command mode does)");
    }

    /// <summary>
    /// ⭐⭐ CE-1075 / CE-1071 — END TO END on the backend half: View ▸ RTS Command Mode arms the tool, it takes the input focus and puts
    /// its capture binding in the frame, and a mouse event on the map's bus reaches it (the path a real click takes after the
    /// terminal). 🔒 User, 2026-10-14: "In RTS mode the key shortcut do not work, not even mouse click do anything". 🔴 Two defects
    /// broke it: the frame was FULL and the binding was dropped (so the terminal never routed a click — CE-1071), and a Shift-click
    /// arrived as <c>Left | ShiftMask</c>, which matched no branch (CE-1075). The older rails called the gizmo directly and saw neither.
    /// </summary>
    [Fact]
    public void CE1075_AClick_ReachesTheArmedTool_ThroughTheMapsBus_EvenWithAFullFrame_AndShiftClickAdds()
    {
        var a = Unit(10, ForceId.Friend, new Vector2(1, 1));
        var mi = MapInteractionPack.Build(new MapInteractionContext { World = _w, BufferCapacity = 64 });
        mi.MenuOrders.PickService = () => _pick;
        Assert.True(mi.Actions.TryGetHandler(GlobalActionIds.ToggleRtsCommand, out var toggle));
        toggle!(_w, Entity.Null);

        for (int i = 0; i < 200; i++)                                         // a frame far over capacity
            mi.Buffer.DrawLine(Vector3.Zero, Vector3.UnitX, new Fdp.Toolkit.Diagnostics.Gizmos.Rgba32(1, 2, 3, 255));
        mi.GlobalManager.Execute(_w, 0.016f);
        Assert.Contains(mi.Buffer.GetFrame().ToArray(), p => p.Shape == Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.InputCaptureBinding);

        void Click(MapMouseButton button, Vector3 at)
        {
            mi.InteractionBus.Publish(new GizmoMouseEvent { Button = button, IsPressed = false, WorldPos = at });
            mi.InteractionBus.SwapBuffers();
            mi.GlobalManager.Execute(_w, 0.016f);
        }

        Click(MapMouseButton.Left, new Vector3(1, 1, 0));
        var replace = Assert.Single(Read<SelectionChangeRequest>());
        Assert.Equal(SelectionChangeMode.Replace, replace.Mode);
        Assert.Equal(a, Assert.Single(replace.Entities));

        Click(MapMouseButton.Left | MapMouseButton.ShiftMask, new Vector3(1, 1, 0));   // what the terminal sends for a Shift-click
        Assert.Equal(SelectionChangeMode.Add, Assert.Single(Read<SelectionChangeRequest>()).Mode);
    }

    /// <summary>
    /// ⭐ Next_2 A-4 (CE-4342; 🔒 user: <i>"multi-selected entities: dragging one moves only that one"</i>) — END TO END through the map pack: three units selected,
    /// the drag gizmo registered as every host registers it, the terminal's events on the interaction bus (a press on unit B, drags, the commit) — every
    /// selected unit moves by the same delta (their offsets kept) and the selection stays whole; an unselected unit stays put.
    /// </summary>
    [Fact]
    public void CE4342_DraggingOneOfThreeSelected_MovesAllThree_ThroughTheMapsBus()
    {
        _w.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
        var drag = new Hrot.ScenarioEditor.Gizmos.EntityDragGizmoDefinition();
        var mi = MapInteractionPack.Build(new MapInteractionContext { World = _w, BufferCapacity = 256, ContributeExtras = regs => regs.Gizmos.Register(drag) });
        var a = Unit(10, ForceId.Friend, new Vector2(10, 10));   // the units come after the map, as in a session
        var b = Unit(11, ForceId.Friend, new Vector2(20, 10));
        var c = Unit(12, ForceId.Friend, new Vector2(30, 15));
        var d = Unit(13, ForceId.Friend, new Vector2(80, 80));   // not selected
        foreach (var e in new[] { a, b, c, d }) _w.AddComponent(e, new Hrot.Map.Common.Components.SelectionState());
        foreach (var e in new[] { a, b, c, d }) _w.Bus.Publish(new Fdp.Toolkit.Lifecycle.Events.ConstructionOrder { Entity = e });   // as the lifecycle module announces a built unit

        void Frame()
        {
            mi.InteractionBus.SwapBuffers();
            mi.SelectionInteraction.Tick(0.016f);
            mi.DataDrivenSystem.Execute(_w, 0.016f);
            mi.GlobalManager.Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            mi.SelectionRequests.Execute(_w, 0.016f);
            _w.Tick();
        }
        _w.Bus.PublishManaged(SelectionChangeRequest.ReplaceWith(new[] { a, b, c }));
        Frame(); Frame();
        var history = new Hrot.Presentation.Edits.EditHistory();
        Fdp.Toolkit.Replication.Edits.EditSteps.Install(_w, new Hrot.Presentation.Edits.WorldUndoRecorder(history, new Fdp.Toolkit.Replay.WorldSnapshotRing(), () => true, () => 0.0));
        int gizmos = 0; foreach (var e in new[] { a, b, c, d }) if (mi.DataDrivenSystem.HasActiveGizmo(e)) gizmos++;   // the drag gizmo exists on every unit (the lifecycle announced them)
        Assert.Equal(3, mi.Selection.SelectedEntities.Count);

        var token = new Fdp.Toolkit.Diagnostics.Gizmos.PickToken { AnchorId = 11, GizmoTypeId = drag.GizmoTypeId };
        var p0 = new[] { a, b, c, d }.Select(e => _w.GetComponent<SimTransform>(e).Position).ToArray();
        mi.InteractionBus.Publish(new GizmoMouseEvent { Button = MapMouseButton.Left, IsPressed = true, WorldPos = new Vector3(20, 10, 0) });
        mi.InteractionBus.Publish(new GizmoInteractionStartedEvent { Token = token, WorldPos = new Vector3(20, 10, 0) });
        Frame();
        mi.InteractionBus.Publish(new GizmoDragUpdateEvent { Token = token, WorldPos = new Vector3(25, 12, 0) });
        Frame();
        mi.InteractionBus.Publish(new GizmoDragUpdateEvent { Token = token, WorldPos = new Vector3(30, 14, 0) });
        Frame();
        mi.InteractionBus.Publish(new GizmoInteractionCommitEvent { Token = token, WorldPos = new Vector3(30, 14, 0) });
        mi.InteractionBus.Publish(new GizmoMouseEvent { Button = MapMouseButton.Left, IsPressed = false, WorldPos = new Vector3(30, 14, 0) });
        Frame(); Frame();

        var moved = new[] { a, b, c }.Select(e => _w.GetComponent<SimTransform>(e).Position).ToArray();
        var sel = Hrot.ScenarioEditor.Map.MapUiStates.SelectionOf(_w);
        string diag = $"b {p0[1]}→{moved[1]}; MapUiStates selection {(sel == null ? "NULL" : sel.SelectedEntities.Count.ToString())}; pack selection {mi.Selection.SelectedEntities.Count}; drag gizmos {gizmos}";
        for (int i = 0; i < 3; i++)
            Assert.True(Vector3.Distance(moved[i], p0[i] + new Vector3(10, 4, 0)) < 0.01f, $"unit {i} moved by the drag's delta ({p0[i]} → {moved[i]}); {diag}");
        Assert.Equal(p0[3], _w.GetComponent<SimTransform>(d).Position);
        Assert.Equal(3, mi.Selection.SelectedEntities.Count);   // a drag keeps the selection whole
        Assert.Equal(1, history.Count);                           // ONE undo step for the group
        Assert.True(history.Undo());
        for (int i = 0; i < 3; i++) Assert.Equal(p0[i], _w.GetComponent<SimTransform>(new[] { a, b, c }[i]).Position);
    }

    /// <summary>
    /// ⭐⭐ CE-4342 (reopened 2026-11-15) — the user's path, END TO END from the TERMINAL: 📐 measured live (a real editor, real X input) — a Shift-click and a
    /// Ctrl-click REPLACED the selection (the left press's Started carried no modifiers; only the raw route did), so "select three, drag one" moved only the
    /// grabbed one. Here every press goes through the terminal's own pieces — <c>GizmoInteractionProxyTool</c> with the modifiers the terminal polled
    /// (<c>HeldModifiers</c>) and the map's <c>DebugGizmoLayer.OnInteraction</c> onto the pack's interaction bus — and the drag gizmo is registered as the editor
    /// registers it, with the REAL write router (<c>EntityWriteRouter.For</c>). Click A, Shift-click B, Ctrl-click C ⇒ three selected; drag B ⇒ all three move by
    /// the drag's delta (offsets kept), D stays, ONE undo step restores all three.
    /// 🔴 Red-proof (compiles): <c>GizmoInteractionProxyTool</c> passing 0 instead of <c>startedActionId</c> ⇒ the selection is C alone ⇒ red.
    /// </summary>
    [Fact]
    public void CE4342_ShiftAndCtrlClick_ThroughTheTerminal_BuildTheSelection_AndADragMovesAllThree_ThroughTheRealRouter()
    {
        _w.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
        var drag = new Hrot.ScenarioEditor.Gizmos.EntityDragGizmoDefinition(writerFactory: Fdp.Toolkit.Replication.Attributes.EntityWriteRouter.For);
        var mi = MapInteractionPack.Build(new MapInteractionContext { World = _w, BufferCapacity = 256, ContributeExtras = regs => regs.Gizmos.Register(drag) });
        var terminal = new Fdp.Toolkit.Vis2D.Layers.DebugGizmoLayer(31, new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(16), mi.InteractionBus);
        var a = Unit(10, ForceId.Friend, new Vector2(10, 10));
        var b = Unit(11, ForceId.Friend, new Vector2(20, 10));
        var c = Unit(12, ForceId.Friend, new Vector2(30, 15));
        var d = Unit(13, ForceId.Friend, new Vector2(80, 80));
        foreach (var e in new[] { a, b, c, d }) _w.AddComponent(e, new Hrot.Map.Common.Components.SelectionState());
        foreach (var e in new[] { a, b, c, d }) _w.SetAuthority<SimTransform>(e, true);   // the editor's one node owns its units: the router applies here
        foreach (var e in new[] { a, b, c, d }) _w.Bus.Publish(new Fdp.Toolkit.Lifecycle.Events.ConstructionOrder { Entity = e });

        void Frame()
        {
            mi.InteractionBus.SwapBuffers();
            mi.SelectionInteraction.Tick(0.016f);
            mi.DataDrivenSystem.Execute(_w, 0.016f);
            mi.GlobalManager.Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            mi.SelectionRequests.Execute(_w, 0.016f);
            _w.Tick();
        }
        // ⭐ the terminal's press: the modifiers it polled ride on Started (what DebugGizmoLayer.HandleInput builds for a left press)
        GizmoMap.Presentation.GizmoInteractionProxyTool Press(int id, Vector2 at, uint gizmoType, params Raylib_cs.KeyboardKey[] held)
        {
            int mods = GizmoMap.Presentation.DebugGizmoLayer.HeldModifiers(k => Array.IndexOf(held, k) >= 0);
            var token = new Fdp.Toolkit.Diagnostics.Gizmos.GizmoPickToken { AnchorId = id, GizmoTypeId = gizmoType };
            var tool = new GizmoMap.Presentation.GizmoInteractionProxyTool(token, at, terminal.OnInteraction, startedActionId: (int)MapMouseButton.Left | mods);
            tool.HandlePress(at, Raylib_cs.MouseButton.Left);
            return tool;
        }
        void Click(int id, Vector2 at, params Raylib_cs.KeyboardKey[] held)
        {
            var tool = Press(id, at, 0u, held);
            tool.HandleClick(at, Raylib_cs.MouseButton.Left);
            Frame(); Frame();
        }

        Assert.Equal((int)MapMouseButton.ShiftMask, GizmoMap.Presentation.DebugGizmoLayer.HeldModifiers(k => k == Raylib_cs.KeyboardKey.RightShift));
        Assert.Equal((int)(MapMouseButton.CtrlMask | MapMouseButton.AltMask),
            GizmoMap.Presentation.DebugGizmoLayer.HeldModifiers(k => k is Raylib_cs.KeyboardKey.LeftControl or Raylib_cs.KeyboardKey.LeftAlt));

        Frame();
        Click(10, new Vector2(10, 10));
        Click(11, new Vector2(20, 10), Raylib_cs.KeyboardKey.LeftShift);
        Click(12, new Vector2(30, 15), Raylib_cs.KeyboardKey.LeftControl);
        Assert.Equal(new[] { a, b, c }.OrderBy(e => e.Index), mi.Selection.SelectedEntities.OrderBy(e => e.Index));

        var history = new Hrot.Presentation.Edits.EditHistory();
        Fdp.Toolkit.Replication.Edits.EditSteps.Install(_w, new Hrot.Presentation.Edits.WorldUndoRecorder(history, new Fdp.Toolkit.Replay.WorldSnapshotRing(), () => true, () => 0.0));
        var p0 = new[] { a, b, c, d }.Select(e => _w.GetComponent<SimTransform>(e).Position).ToArray();
        var grab = Press(11, new Vector2(20, 10), drag.GizmoTypeId);
        Frame();
        grab.HandleDrag(new Vector2(25, 12), new Vector2(5, 2)); Frame();
        grab.HandleDrag(new Vector2(30, 14), new Vector2(5, 2)); Frame();
        grab.HandleClick(new Vector2(30, 14), Raylib_cs.MouseButton.Left);
        Frame(); Frame();

        var moved = new[] { a, b, c }.Select(e => _w.GetComponent<SimTransform>(e).Position).ToArray();
        for (int i = 0; i < 3; i++)
            Assert.True(Vector3.Distance(moved[i], p0[i] + new Vector3(10, 4, 0)) < 0.01f, $"unit {i}: {p0[i]} → {moved[i]}");
        Assert.Equal(p0[3], _w.GetComponent<SimTransform>(d).Position);
        Assert.Equal(3, mi.Selection.SelectedEntities.Count);
        Assert.Equal(1, history.Count);
        Assert.True(history.Undo());
        for (int i = 0; i < 3; i++) Assert.Equal(p0[i], _w.GetComponent<SimTransform>(new[] { a, b, c }[i]).Position);

        // ⭐⭐ CE-4342 — and the map still drags AFTER the Undo: 📐 measured live, the undo's in-place restore moved the world epoch, the gizmo system tore down
        //   every drag gizmo and nothing re-created them (a restore publishes no ConstructionOrder) ⇒ the next drag moved NONE. 🔴 Red-proof (compiles):
        //   DataDrivenGizmoSystem without AdoptLivingEntities ⇒ the second drag moves nothing ⇒ red.
        Frame(); Frame();
        Assert.True(mi.DataDrivenSystem.HasActiveGizmo(b), "the drag gizmo is back on the restored unit");
        var again = Press(11, new Vector2(20, 10), drag.GizmoTypeId);
        Frame();
        again.HandleDrag(new Vector2(20, 30), new Vector2(0, 20)); Frame();
        again.HandleClick(new Vector2(20, 30), Raylib_cs.MouseButton.Left);
        Frame(); Frame();
        for (int i = 0; i < 3; i++)
            Assert.True(Vector3.Distance(_w.GetComponent<SimTransform>(new[] { a, b, c }[i]).Position, p0[i] + new Vector3(0, 20, 0)) < 0.01f, $"unit {i} after the undo");
        Assert.True(history.CanUndo, "the second drag is a step too");
    }

    /// <summary>
    /// ⭐ CE-1133 — 🔒 user, 2026-10-16: <i>"The right-click-to-move also seems to affect also for no longer selected entities."</i>
    /// END TO END through the pack: select A and B, then click C alone (a Replace), let the selection system apply each request as
    /// the host does, then right-click the ground — exactly C is ordered. Pins that the order loop reads the selection the map
    /// shows, never an earlier one.
    /// </summary>
    [Fact]
    public void CE1133_AfterReselecting_ARightClick_OrdersOnlyTheUnitsSelectedNow()
    {
        _w.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
        var a = Unit(10, ForceId.Friend, new Vector2(1, 1));
        var b = Unit(11, ForceId.Friend, new Vector2(2, 1));
        var c = Unit(12, ForceId.Friend, new Vector2(3, 1));
        var mi = MapInteractionPack.Build(new MapInteractionContext { World = _w, BufferCapacity = 64 });
        mi.MenuOrders.PickService = () => _pick;
        Assert.True(mi.Actions.TryGetHandler(GlobalActionIds.ToggleRtsCommand, out var toggle));
        toggle!(_w, Entity.Null);
        mi.GlobalManager.Execute(_w, 0.016f);

        void Mouse(MapMouseButton button, bool pressed, Vector3 at)
        {
            mi.InteractionBus.Publish(new GizmoMouseEvent { Button = button, IsPressed = pressed, WorldPos = at });
            mi.InteractionBus.SwapBuffers();
            mi.GlobalManager.Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            mi.SelectionRequests.Execute(_w, 0.016f);                       // the host applies the request in its tick
        }

        Mouse(MapMouseButton.Left, false, new Vector3(1, 1, 0));
        Mouse(MapMouseButton.Left | MapMouseButton.ShiftMask, false, new Vector3(2, 1, 0));
        Assert.Equal(new[] { a, b }, mi.Selection.SelectedEntities.ToArray());

        Mouse(MapMouseButton.Left, false, new Vector3(3, 1, 0));             // C alone: A and B are deselected
        Assert.Equal(new[] { c }, mi.Selection.SelectedEntities.ToArray());

        Mouse(MapMouseButton.Right, true, new Vector3(80, 80, 0));
        mi.InteractionBus.Publish(new GizmoMouseEvent { Button = MapMouseButton.Right, IsPressed = false, WorldPos = new Vector3(80, 80, 0) });
        mi.InteractionBus.SwapBuffers();
        mi.GlobalManager.Execute(_w, 0.016f);
        var move = Assert.Single(Read<AssignTacticalIntentEvent>());
        Assert.Equal(c, move.Entity);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1133</c> (drone, <c>2026-12-23</c>, the old-bug sweep) — the SECOND way to deselect, which no rail covered: the user's
    /// report is <i>"The right-click-to-move also seems to affect also for no longer selected entities"</i> and the existing end-to-end rail
    /// only deselects by RE-SELECTING someone else (a Replace). 📐 Measured: <c>CE3171_LeftClick_SelectsTheUnit_ShiftAdds_EmptyGroundClears</c>
    /// asserts a <c>Clear</c> is EMITTED on empty ground but never right-clicks afterwards, so "cleared, then ordered" was untested.
    /// END TO END through the pack: select A and B, LEFT-click empty ground (the Clear the host applies), then right-click the ground —
    /// NOBODY is ordered. A selection that the map no longer shows must command nothing.
    /// </summary>
    [Fact]
    public void CE1133_AfterClearingOnEmptyGround_ARightClick_OrdersNobody()
    {
        _w.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
        var a = Unit(10, ForceId.Friend, new Vector2(1, 1));
        var b = Unit(11, ForceId.Friend, new Vector2(2, 1));
        var mi = MapInteractionPack.Build(new MapInteractionContext { World = _w, BufferCapacity = 64 });
        mi.MenuOrders.PickService = () => _pick;
        Assert.True(mi.Actions.TryGetHandler(GlobalActionIds.ToggleRtsCommand, out var toggle));
        toggle!(_w, Entity.Null);
        mi.GlobalManager.Execute(_w, 0.016f);

        void Mouse(MapMouseButton button, bool pressed, Vector3 at)
        {
            mi.InteractionBus.Publish(new GizmoMouseEvent { Button = button, IsPressed = pressed, WorldPos = at });
            mi.InteractionBus.SwapBuffers();
            mi.GlobalManager.Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            mi.SelectionRequests.Execute(_w, 0.016f);                       // the host applies the request in its tick
        }

        Mouse(MapMouseButton.Left, false, new Vector3(1, 1, 0));
        Mouse(MapMouseButton.Left | MapMouseButton.ShiftMask, false, new Vector3(2, 1, 0));
        Assert.Equal(new[] { a, b }, mi.Selection.SelectedEntities.ToArray());

        Mouse(MapMouseButton.Left, false, new Vector3(90, 90, 0));           // empty ground: the selection is CLEARED
        Assert.Empty(mi.Selection.SelectedEntities.ToArray());

        Read<AssignTacticalIntentEvent>();                                   // drain anything the clicks above produced
        Mouse(MapMouseButton.Right, true, new Vector3(80, 80, 0));
        mi.InteractionBus.Publish(new GizmoMouseEvent { Button = MapMouseButton.Right, IsPressed = false, WorldPos = new Vector3(80, 80, 0) });
        mi.InteractionBus.SwapBuffers();
        mi.GlobalManager.Execute(_w, 0.016f);
        Assert.Empty(Read<AssignTacticalIntentEvent>());                     // ⛔ an order here would be the user's bug
    }

    /// <summary>
    /// ⭐⭐ CE-1077 (docs/DESIGN_Entity_Control.md §13.6) — 🔒 user, 2026-10-14: "in RTS mode a right click commands and a right drag
    /// only looks". A right press, the mouse moving (the terminal's drag updates — the 3-D look, the 2-D pan) and a release orders
    /// nothing; a still click (a little jitter allowed) orders at the PRESS point, where the operator clicked.
    /// </summary>
    [Fact]
    public void CE1077_ARightDrag_OnlyLooks_ARightClick_CommandsAtThePressPoint()
    {
        var a = Unit(10, ForceId.Friend, new Vector2(1, 1));
        Unit(20, ForceId.Hostile, new Vector2(40, 0));
        var gizmo = new RtsCommandGizmo(Commands(a), () => { });

        gizmo.OnMouseEvent(MapMouseButton.Right, isPressed: true, new Vector3(40, 0, 0));
        for (int i = 0; i < 12; i++) gizmo.OnDragUpdate(new Vector3(40 + i, i, 0));   // looking around
        gizmo.OnMouseEvent(MapMouseButton.Right, isPressed: false, new Vector3(60, 9, 0));
        Assert.Empty(Read<AssignTacticalIntentEvent>());

        gizmo.OnMouseEvent(MapMouseButton.Right, isPressed: true, new Vector3(40, 0, 0));
        gizmo.OnDragUpdate(new Vector3(40.1f, 0, 0));                                    // a hand's jitter
        gizmo.OnDragUpdate(new Vector3(40, 0.1f, 0));
        gizmo.OnMouseEvent(MapMouseButton.Right, isPressed: false, new Vector3(40.2f, 0.1f, 0));
        var order = Assert.Single(Read<AssignTacticalIntentEvent>());
        Assert.Equal("Order.Attack", order.IntentId);                                    // the hostile under the PRESS
        Assert.Contains("\"Target\":20", order.JsonParams);

        gizmo.OnMouseEvent(MapMouseButton.Right, isPressed: false, new Vector3(40, 0, 0)); // a release with no press of its own
        Assert.Empty(Read<AssignTacticalIntentEvent>());
    }

    /// <summary>
    /// ⭐⭐ B-10 K7 (docs/UX/DESIGN_Input_And_Commands.md §6b, R-4163) — THE SAME CLICK means a different thing by scope: a right click is the MENU in the map scope (the empty-space menu on ground,
    /// the entity's on a unit) and MOVE / ATTACK in the RTS scope (the Command hat's scope sits in front of the map's); a gesture the RTS scope does not declare (a left drag on ground = the band)
    /// falls through to the map's row; every other hat resolves in the map scope.
    /// 🔴 Red-proof (compiles): the router asking the map scope before the hat's ⇒ the RTS right click resolves to the menu ⇒ red.
    /// </summary>
    [Fact]
    public void K7_TheSameClick_IsTheMenuInTheMapScope_MoveOrAttackInTheRtsScope()
    {
        var router = MapGestureRouter.Shared;
        Fdp.Toolkit.Input.GestureEntry? Row(Hrot.Common.Editing.Hat hat, Fdp.Toolkit.Input.GestureButton b, Fdp.Toolkit.Input.GestureTarget t,
            Fdp.Toolkit.Input.GestureModifiers m = Fdp.Toolkit.Input.GestureModifiers.None, Fdp.Toolkit.Input.GestureKind k = Fdp.Toolkit.Input.GestureKind.Click)
            => router.Resolve(hat, new Fdp.Toolkit.Input.MapGesture(b, k, m, t), out var e) ? e : null;
        string? Id(Hrot.Common.Editing.Hat hat, Fdp.Toolkit.Input.GestureButton b, Fdp.Toolkit.Input.GestureTarget t, Fdp.Toolkit.Input.GestureModifiers m = Fdp.Toolkit.Input.GestureModifiers.None)
            => Row(hat, b, t, m)?.Action.CommandId;
        var L = Fdp.Toolkit.Input.GestureButton.Left; var R = Fdp.Toolkit.Input.GestureButton.Right;
        var G = Fdp.Toolkit.Input.GestureTarget.Ground; var E = Fdp.Toolkit.Input.GestureTarget.Entity;
        var S = Fdp.Toolkit.Input.GestureTarget.Selected; var H = Fdp.Toolkit.Input.GestureTarget.Hostile;
        var shift = Fdp.Toolkit.Input.GestureModifiers.Shift; var ctrl = Fdp.Toolkit.Input.GestureModifiers.Ctrl;
        var obs = Hrot.Common.Editing.Hat.Observe; var cmd = Hrot.Common.Editing.Hat.Command;

        // the right click: the menu in the map scope …
        Assert.Equal(MapGestureIds.MenuEmpty, Id(obs, R, G));
        Assert.Equal(MapGestureIds.MenuEntity, Id(obs, R, E));
        Assert.Equal(MapGestureIds.MenuEntity, Id(obs, R, H));
        Assert.Equal(MapGestureIds.MenuSelection, Id(obs, R, S));
        // … Move / Attack in the RTS scope
        Assert.Equal(MapGestureIds.RtsMove, Id(cmd, R, G));
        Assert.Equal(MapGestureIds.RtsAttack, Id(cmd, R, H));
        Assert.Equal(MapGestureIds.RtsMove, Id(cmd, R, E));                    // a friend / neutral: a move to its position (Entity Control §8a)
        Assert.Equal(MapGestureIds.RtsAttackForce, Id(cmd, R, E, ctrl));       // Ctrl: attack whatever is there (CE-1132)
        Assert.Equal(MapGestureIds.RtsMove, Id(cmd, R, G, ctrl));              // … on empty ground it is still a move
        // the left click: the selection rules in the map scope (a member narrows, ground clears) and RTS select / add
        Assert.Equal(MapGestureIds.Select, Id(obs, L, S));
        Assert.Equal(MapGestureIds.Clear, Id(obs, L, G));
        Assert.Equal(MapGestureIds.RtsSelect, Id(cmd, L, E));
        Assert.Equal(MapGestureIds.RtsSelectAdd, Id(cmd, L, E, shift));
        // not declared by RTS ⇒ falls through to the map scope: the rubber band is still the map's
        var band = Row(cmd, L, G, k: Fdp.Toolkit.Input.GestureKind.Drag)!.Value;
        Assert.Equal(MapGestureIds.Band, band.Action.CommandId);
        Assert.Equal(Fdp.Toolkit.Input.InputScope.Map, band.Scope);
        // every other hat resolves in the map scope — RTS in front of it only while it is the hat (it has no effect in Edit)
        foreach (var hat in new[] { Hrot.Common.Editing.Hat.Edit, Hrot.Common.Editing.Hat.Embodied, Hrot.Common.Editing.Hat.Direct })
            Assert.Equal(MapGestureIds.MenuEmpty, Id(hat, R, G));
        Assert.Empty(router.Keymap.ValidateGestures());
        // ⭐ RTS overrides only GESTURES: it declares no key, so 2-D / 3-D, Ctrl+S, the camera keys and the letters fall through untouched
        //   ⭐ K4 (§6g): the keymap now also holds the EMBODIED hat's keys (held / axis rows of the FPS station) — the claim is about the RTS (Command) hat's scope: no key row of it
        for (int i = 0; i < router.Keymap.Count; i++)
            Assert.False(router.Keymap[i].Scope == Fdp.Toolkit.Input.InputScope.Hat && router.Keymap[i].WindowKind == MapGestureBindings.RtsHat, "the RTS scope declares a KEY: " + router.Keymap[i].Action);
    }

    /// <summary>⛔ Hot path (R-2084) — resolving a gesture allocates nothing.</summary>
    [Fact]
    public void K7_ResolvingAGesture_AllocatesNothing()
    {
        var router = MapGestureRouter.Shared;
        var g = new Fdp.Toolkit.Input.MapGesture(Fdp.Toolkit.Input.GestureButton.Right, Fdp.Toolkit.Input.GestureKind.Click, Fdp.Toolkit.Input.GestureModifiers.Ctrl, Fdp.Toolkit.Input.GestureTarget.Hostile);
        for (int i = 0; i < 3; i++) router.Resolve(Hrot.Common.Editing.Hat.Command, in g, out _);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) router.Resolve(Hrot.Common.Editing.Hat.Command, in g, out _);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>
    /// ⭐⭐ B-10 K7 — the RTS gizmo owns NO gesture meaning: it runs the row its scope chain gives. Rebind a right click on a hostile to Move in a keymap of its own and the same click
    /// MOVES the unit instead of attacking; with no row at all the click does nothing; Ctrl + right click on a friend attacks it (the bound force row).
    /// 🔴 Red-proof (compiles): the gizmo calling <c>Command</c> directly (the pre-K7 hand-written branch) ⇒ the rebound click still attacks ⇒ red.
    /// </summary>
    [Fact]
    public void K7_TheGizmoRunsWhatItsScopeBinds_NotWhatItWasWrittenWith()
    {
        var a = Unit(10, ForceId.Friend, new Vector2(1, 1));
        Unit(12, ForceId.Friend, new Vector2(5, 5));
        Unit(20, ForceId.Hostile, new Vector2(40, 0));
        void RightClick(RtsCommandGizmo g, Vector3 at, bool ctrl = false)
        {
            var b = ctrl ? MapMouseButton.Right | MapMouseButton.CtrlMask : MapMouseButton.Right;
            g.OnMouseEvent(b, isPressed: true, at);
            g.OnMouseEvent(b, isPressed: false, at);
        }

        // the defaults: Ctrl + right click on a friend is the bound force row ⇒ an Attack order
        var standard = new RtsCommandGizmo(Commands(a), () => { });
        RightClick(standard, new Vector3(5, 5, 0), ctrl: true);
        var forced = Assert.Single(Read<AssignTacticalIntentEvent>());
        Assert.Equal("Order.Attack", forced.IntentId);
        Assert.Contains("\"Target\":12", forced.JsonParams);

        // a keymap that rebinds RMB on a hostile to Move
        var rebound = new Fdp.Toolkit.Input.Keymap();
        rebound.DeclareGesture(new(new Fdp.Toolkit.Input.MapGesture(Fdp.Toolkit.Input.GestureButton.Right, Fdp.Toolkit.Input.GestureKind.Click, Fdp.Toolkit.Input.GestureModifiers.None,
            Fdp.Toolkit.Input.GestureTarget.Hostile), Fdp.Toolkit.Input.InputScope.Hat, MapGestureBindings.RtsHat, Fdp.Toolkit.Input.ActionRef.Command(MapGestureIds.RtsMove)));
        var custom = new RtsCommandGizmo(Commands(a), () => { }, gestures: new MapGestureRouter(rebound));
        RightClick(custom, new Vector3(40, 0, 0));
        Assert.Equal("Order.Move", Assert.Single(Read<AssignTacticalIntentEvent>()).IntentId);

        RightClick(custom, new Vector3(120, -40, 0));                           // ground: no row in this keymap ⇒ nothing
        Assert.Empty(Read<AssignTacticalIntentEvent>());
        custom.OnMouseEvent(MapMouseButton.Left, isPressed: false, new Vector3(1, 1, 0));   // and no select row either
        Assert.Empty(Read<SelectionChangeRequest>());
    }

    [Fact]
    public void CE3171_TheTool_IsOfferedOnALiveMap_ArmsWithAPick_AndIsAbsentInAReplay()
    {
        var mi = MapInteractionPack.Build(new MapInteractionContext { World = _w });
        Assert.True(mi.Actions.TryGetHandler(GlobalActionIds.ToggleRtsCommand, out var toggle));
        Assert.False(mi.Tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.RtsCommand), "headless: no pick, nothing to click");

        mi.MenuOrders.PickService = () => _pick;
        toggle!(_w, Entity.Null);
        Assert.Equal(Hrot.ScenarioEditor.Tools.ScenarioToolIds.RtsCommand, mi.Tools.ActiveModal?.Id);

        using var replayWorld = new EntityRepository();
        var replay = MapInteractionPack.Build(new MapInteractionContext { World = replayWorld });
        replay.MenuOrders.PickService = () => _pick;
        Fdp.Toolkit.Replay.ReplayState.Enter(replayWorld);   // ⭐ DAR F7 — a recording is shown: the tool does not arm
        Assert.False(replay.Tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.RtsCommand), "a recording takes no orders");
    }

    /// <summary>⭐ Seats H2 (CE-4279, docs/UX/DESIGN_Seats_And_Hats.md §3.2) — a Player's / an observer's station cannot arm the RTS tool; a side controller's
    /// station can, and every order it sends is locked to ITS side by construction (EntityOrders' default side lock), so a selected enemy is refused.
    /// 🔴 Red-proof (compiles): the EntityOrders default side lock removed ⇒ the hostile is ordered too ⇒ red.</summary>
    [Fact]
    public void H2_APlayerCannotArmTheTool_ASideControllerOrdersOnlyItsSide()
    {
        var seat = Hrot.Common.Infrastructure.Seat.Player;
        Hrot.Common.Editing.StationMode.Install(_w, () => Hrot.Common.Editing.EditingMode.Live, () => seat, () => ForceId.Friend);
        var mi = MapInteractionPack.Build(new MapInteractionContext { World = _w });
        mi.MenuOrders.PickService = () => _pick;
        Assert.False(mi.Tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.RtsCommand), "a Player commands nothing from the map");
        seat = Hrot.Common.Infrastructure.Seat.Observer;
        Assert.False(mi.Tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.RtsCommand), "nor does an observer");
        seat = Hrot.Common.Infrastructure.Seat.SideController;
        Assert.True(mi.Tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.RtsCommand), "a side controller commands");

        var mine = Unit(10, ForceId.Friend, new Vector2(1, 1));
        var theirs = Unit(30, ForceId.Hostile, new Vector2(5, 5));
        Commands(mine, theirs).Command(new Vector2(60, 60));                            // move both — only mine goes
        Assert.Equal(new[] { mine }, Read<AssignTacticalIntentEvent>().Select(o => o.Entity).ToArray());
        Assert.Equal(ForceId.Friend, new Hrot.Common.Orders.EntityOrders(_w, _map, null).SideLock);
    }
}
