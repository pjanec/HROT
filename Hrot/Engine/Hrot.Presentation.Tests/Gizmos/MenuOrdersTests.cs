using Fdp.Testing;
using System;
using Fdp.Toolkit.Behavior.Components;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Hrot.Common.Constants;
using Hrot.Common.Diagnostics.Gizmos;
using Hrot.Common.Orders;
using Hrot.Map.Common;
using Hrot.Core.Mission;
using Hrot.ScenarioEditor.Map;
using Hrot.UI.Common.Facades;
using Xunit;

namespace Hrot.Presentation.Tests.Gizmos;

/// <summary>
/// ⭐⭐ <c>CE-3169</c> (docs/DESIGN_Entity_Control.md §4.2, §7 S2) — the unit menu's orders (⭐ CE-2143: the ones the unit's class fulfils), registered ONCE by the
/// map pack on every live host: Move and Engage take a follow-up pick and become the same order the HTTP route publishes; a
/// cancelled pick orders nothing; a replay offers and registers none of them.
/// </summary>
[Xunit.Collection(Hrot.Presentation.Tests.ImGuiTestCollection.Name)]   // ⭐ one global ImGui context
public sealed class MenuOrdersTests : IDisposable
{
    private const int UnitId = 77, EnemyId = 88;
    private readonly EntityRepository _w = new();
    private readonly NetworkEntityMap _map = new();
    private readonly Entity _unit;

    public MenuOrdersTests()
    {
        _w.RegisterComponent<SimTransform>();
        _w.RegisterComponent<NetworkIdentity>();
        _w.SetSingletonManaged(_map);
        _unit = Add(UnitId);
        Add(EnemyId);
        // ⭐ CE-2143 — a SOLDIER (DIS 3.1.225.1: class Person → Infantry): its class fulfils Move / Attack / Hold (PersonMove …).
        _w.SetDisType(_unit, new DISEntityType { Value = (3UL << 56) | (1UL << 48) | (225UL << 32) | (1UL << 24) });
    }

    /// <summary>⭐ CE-2143 — the unit-menu action id of an order (the menu offers orders, not a fixed three).</summary>
    private static int Id(string order) { Assert.True(OrderMenu.TryGetByName(order, out var o), order); return o.ActionId; }

    public void Dispose() => _w.Dispose();

    private Entity Add(int id)
    {
        var e = _w.CreateEntity();
        _w.AddComponent(e, new SimTransform { Position = new Vector3(5, 5, 0) });
        _w.AddComponent(e, new NetworkIdentity(id));
        _map.Register(id, e);
        return e;
    }

    private sealed class FakePick : IMapPickService
    {
        public TaskCompletionSource<GeoPoint>? Location;
        public TaskCompletionSource<int>? Enemy;
        public Task<GeoPoint> PickLocationAsync(CancellationToken ct = default) => (Location = new()).Task;
        public string[]? Presets;
        public Task<int> PickEntityAsync(string[]? filterPresets = null, CancellationToken ct = default) { Presets = filterPresets; return (Enemy = new()).Task; }
        public Task<IReadOnlyList<int>> PickAreaEntitiesAsync(string[]? filterPresets = null, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<int>>(Array.Empty<int>());
        // ⭐ CE-6500 — the two-point pick: its prompts and its live label as the menu asked
        public TaskCompletionSource<(WorldPoint A, WorldPoint B)>? Segment;
        public string? First, Second;
        public Func<Vector2, Vector2, Fdp.Toolkit.Vis2D.Gizmos.SegmentHint>? Hint;
        public Task<(WorldPoint A, WorldPoint B)> PickSegmentAsync(string? firstPrompt, string? secondPrompt,
            Func<Vector2, Vector2, Fdp.Toolkit.Vis2D.Gizmos.SegmentHint>? hint = null, CancellationToken ct = default)
        { First = firstPrompt; Second = secondPrompt; Hint = hint; return (Segment = new()).Task; }
    }

    private (MapInteraction mi, FakePick pick) Live()
    {
        var mi = MapInteractionPack.Build(new MapInteractionContext { World = _w });
        var pick = new FakePick();
        mi.MenuOrders.PickService = () => pick;
        return (mi, pick);
    }

    private void Click(MapInteraction mi, int actionId)
    {
        Assert.True(mi.Actions.TryGetHandler(actionId, out var handler), $"action {actionId} registered");
        handler!(_w, _unit);
    }

    private AssignTacticalIntentEvent[] Published(MapInteraction mi)
    {
        mi.MenuOrders.Execute(_w, 0.016f);
        _w.Bus.SwapBuffers();
        return _w.Bus.ReadManaged<AssignTacticalIntentEvent>().ToArray();
    }

    /// <summary>
    /// ⭐⭐ CE-1076 (docs/DESIGN_Entity_Control.md §13.6) — the keys the unit menu shows run its items on the selected unit: a typed M
    /// sends the SAME menu action a click on "Move" sends (its pick, its Esc), A Attack, H Hold, P Possess. 🔒 User, 2026-10-14: "the
    /// keys shown next to the order name in the entity context menu (M = move, A = attack …) i supposed they would work plainly for the
    /// currently selected entity". Not with Ctrl / Alt, not with nothing selected, not while another tool holds the map — but yes in
    /// RTS command mode.
    /// </summary>
    [Fact]
    public void CE1076_AMenuShortcut_RunsTheSelectedUnitsItem_ThroughTheSameMenuAction()
    {
        var (mi, _) = Live();
        int? Typed(int key, bool modified = false)
        {
            mi.InteractionBus.Publish(new Hrot.Common.Interactions.MapShortcutKeyEvent { Key = key, Modified = modified });
            mi.InteractionBus.SwapBuffers();
            mi.MenuShortcuts.Execute(_w, 0.016f);
            mi.InteractionBus.SwapBuffers();
            var sent = mi.InteractionBus.Read<Fdp.Toolkit.Diagnostics.Gizmos.Events.GizmoMenuActionEvent>().ToArray();
            if (sent.Length == 0) return null;
            Assert.Equal(UnitId, Assert.Single(sent).AnchorId);   // the menu of the selected unit, as a click on it
            return sent[0].ActionId;
        }

        Assert.Null(Typed('M'));                                       // nothing selected: nothing to order
        if (!_w.IsComponentTypeRegistered<Hrot.Map.Common.Components.SelectionState>()) _w.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
        mi.Selection.PrimarySelected = _unit;
        Assert.Equal(Id("Move"), Typed('M'));
        Assert.Equal(Id("Attack"), Typed('A'));
        Assert.Equal(Id("Hold"), Typed('H'));
        Assert.Equal(GlobalActionIds.Possess, Typed('P'));
        Assert.Equal(GlobalActionIds.CenterOnEntity, Typed('C'));
        Assert.Null(Typed('Q'));                                       // no item shows Q
        Assert.Null(Typed('M', modified: true));                       // Ctrl+M / Alt+M are the application's

        mi.MenuOrders.PickService = () => new FakePick();
        mi.Tools.Register(new Hrot.ScenarioEditor.Tools.ToolDescriptor("test.tool", "Busy", Hrot.ScenarioEditor.Tools.ToolModality.Modal,
            Hrot.ScenarioEditor.Tools.ToolArbiter.None), _ => Hrot.ScenarioEditor.Tools.ToolActivationOutcome.Armed);
        Assert.True(mi.Tools.Activate("test.tool"));
        Assert.Null(Typed('M'));                                       // a tool holds the map's keys
        Assert.True(mi.Tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.RtsCommand));
        Assert.Equal(Id("Move"), Typed('M'));                          // …except the RTS command tool
        Assert.Equal(6, mi.MenuShortcuts.Fired);
        Assert.Contains(mi.MenuShortcuts, mi.InteractionSystems);       // scheduled wherever the map's interaction runs
        Assert.Contains(typeof(MenuShortcuts), mi.RequiredSystems);
    }

    /// <summary>
    /// ⭐⭐ CE-4961 (LC-34, docs/UX/DESIGN_Map_Interaction.md "D16 in 3-D") — PgUp / PgDn typed on the map with two men selected inside a building (ground · 3 m · 6 m) move EACH of them one floor (z 3), post the 2 s line at each marker
    /// (<i>1st floor above ground (1 of 2) · Ctrl+Z undoes</i>) and do nothing while another tool holds the map's keys (a placement owns them) or with Ctrl held. ✅ Red-proof (compiles): <c>MenuShortcuts</c> without the PageUp / PageDown arm ⇒ the
    /// key resolves no menu item ⇒ nobody moves ⇒ red.
    /// </summary>
    [Fact]
    public void CE4961_PgUpPgDn_OnTheSelection_MoveEachManAFloor_NotWhileAToolHoldsTheKeys()
    {
        var (mi, _) = Live();
        _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "slab" }, "geometry": { "type": "Polygon", "coordinates": [[[0,0,3],[10,0,3],[10,10,3],[0,10,3],[0,0,3]]] } },
              { "type": "Feature", "properties": { "kind": "slab" }, "geometry": { "type": "Polygon", "coordinates": [[[0,0,6],[10,0,6],[10,10,6],[0,10,6],[0,0,6]]] } } ] }
            """, "range"));
        if (!_w.IsComponentTypeRegistered<Hrot.Map.Common.Components.SelectionState>()) _w.RegisterComponent<Hrot.Map.Common.Components.SelectionState>();
        _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        var second = Add(99);
        foreach (var e in new[] { _unit, second })
        {
            _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
            _w.SetAuthority<SimTransform>(e, true);
        }
        mi.Selection.PrimarySelected = _unit; mi.Selection.Add(second);
        Hrot.ScenarioEditor.Gizmos.FloorNotices.Clear();
        float Z(Entity e) => _w.GetComponentRO<SimTransform>(e).Position.Z;
        void Type(int key, bool modified = false)
        {
            mi.InteractionBus.Publish(new Hrot.Common.Interactions.MapShortcutKeyEvent { Key = key, Modified = modified });
            mi.InteractionBus.SwapBuffers();
            mi.MenuShortcuts.Execute(_w, 0.016f);
        }

        Type(Hrot.ScenarioEditor.Gizmos.PlacementSession.KeyPageUp, modified: true);
        Assert.Equal((0f, 0f), (Z(_unit), Z(second)));                                 // Ctrl+PgUp is the application's
        Type(Hrot.ScenarioEditor.Gizmos.PlacementSession.KeyPageUp);
        Assert.Equal((3f, 3f), (Z(_unit), Z(second)));
        Assert.Equal("1st floor above ground (1 of 2) · Ctrl+Z undoes", Hrot.ScenarioEditor.Gizmos.FloorNotices.TextOf(_unit));
        Assert.Equal("1st floor above ground (1 of 2) · Ctrl+Z undoes", Hrot.ScenarioEditor.Gizmos.FloorNotices.TextOf(second));
        Type(Hrot.ScenarioEditor.Gizmos.PlacementSession.KeyPageDown);
        Assert.Equal((0f, 0f), (Z(_unit), Z(second)));

        mi.Tools.Register(new Hrot.ScenarioEditor.Tools.ToolDescriptor("test.tool", "Busy", Hrot.ScenarioEditor.Tools.ToolModality.Modal,
            Hrot.ScenarioEditor.Tools.ToolArbiter.None), _ => Hrot.ScenarioEditor.Tools.ToolActivationOutcome.Armed);
        Assert.True(mi.Tools.Activate("test.tool"));
        Type(Hrot.ScenarioEditor.Gizmos.PlacementSession.KeyPageUp);
        Assert.Equal((0f, 0f), (Z(_unit), Z(second)));                                 // a tool (the placement) holds PgUp / PgDn
        Hrot.ScenarioEditor.Gizmos.FloorNotices.Clear();
    }

    /// <summary>⭐ CE-1076 — the canvas' key layer hands every typed key on, with Ctrl / Alt marked, and none in first person (where
    /// W, A, S, D and C drive the unit).</summary>
    [Fact]
    public void CE1076_TheKeyLayer_ForwardsTypedKeys_ButNotInFirstPerson()
    {
        var bus = new FdpEventBus();
        Hrot.Common.Interactions.InteractionEventRegistry.RegisterAll(bus);
        var camera = new Fdp.Toolkit.Vis3D.MapCamera3D { ViewportOverride = new Vector2(640, 480) };
        bool ctrl = false;
        var layer = new MenuShortcutKeyLayer(bus, () => camera, () => ctrl);
        Assert.False(layer.HandleKeyInput((Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey)'M'));   // consumes nothing
        ctrl = true;
        layer.HandleKeyInput((Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey)'C');
        bus.SwapBuffers();
        var keys = bus.Read<Hrot.Common.Interactions.MapShortcutKeyEvent>().ToArray();
        Assert.Equal(new[] { ('M', false), ('C', true) }, keys.Select(k => ((char)k.Key, k.Modified)).ToArray());

        camera.Driver = new NoDriver();
        layer.HandleKeyInput((Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey)'M');
        bus.SwapBuffers();
        Assert.Empty(bus.Read<Hrot.Common.Interactions.MapShortcutKeyEvent>().ToArray());
    }

    /// <summary>
    /// ⭐ B-10 K2 (docs/UX/DESIGN_Input_And_Commands.md §6, CE-4281) — while the free-fly camera FLIES (the right button held), its W A S D E Q
    /// are movement keys: A / S / E must not also fire Attack / Strike / Edit on the selected unit. Released, the letters work again.
    /// ✅ Red-proof: the layer not asking <c>IsFlying</c> ⇒ 'A' is published while flying.
    /// </summary>
    [Fact]
    public void CE4281_WhileTheFreeFlyCameraFlies_TheMenuLettersStandDown()
    {
        var bus = new Fdp.Core.FdpEventBus();
        Hrot.Common.Interactions.InteractionEventRegistry.RegisterAll(bus);
        var camera = new Fdp.Toolkit.Vis3D.MapCamera3D { ViewportOverride = new Vector2(640, 480) };
        var layer = new MenuShortcutKeyLayer(bus, () => camera, () => false);
        var rmb = new RightButton { Down = true };

        camera.HandleInput(rmb);
        camera.HandleInput(rmb);
        Assert.True(camera.IsFlying);
        layer.HandleKeyInput((Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey)'A');
        bus.SwapBuffers();
        Assert.Empty(bus.Read<Hrot.Common.Interactions.MapShortcutKeyEvent>().ToArray());

        rmb.Down = false;
        camera.HandleInput(rmb);
        Assert.False(camera.IsFlying);
        layer.HandleKeyInput((Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey)'A');
        bus.SwapBuffers();
        Assert.Equal('A', (char)Assert.Single(bus.Read<Hrot.Common.Interactions.MapShortcutKeyEvent>().ToArray()).Key);
    }

    private static (MenuShortcutKeyLayer layer, Fdp.Core.FdpEventBus bus, Fdp.Toolkit.Vis3D.MapCamera3D camera, Func<Hrot.Common.Editing.Hat> setHat) KeyLayer(Func<Hrot.Common.Editing.Hat>? hat = null)
    {
        var bus = new Fdp.Core.FdpEventBus();
        Hrot.Common.Interactions.InteractionEventRegistry.RegisterAll(bus);
        var camera = new Fdp.Toolkit.Vis3D.MapCamera3D { ViewportOverride = new Vector2(640, 480) };
        return (new MenuShortcutKeyLayer(bus, () => camera, () => false, hat), bus, camera, hat!);
    }

    private static char[] Typed(Fdp.Core.FdpEventBus bus, MenuShortcutKeyLayer layer, params char[] keys)
    {
        foreach (var k in keys) layer.HandleKeyInput((Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey)k);
        bus.SwapBuffers();
        return bus.Read<Hrot.Common.Interactions.MapShortcutKeyEvent>().ToArray().Select(e => (char)e.Key).ToArray();
    }

    /// <summary>
    /// ⭐⭐ B-10 K2 (docs/UX/DESIGN_Input_And_Commands.md §6, R-4169) — 🔒 user, 2026-11-08: <i>"Yes, letters stay on while following."</i> The map letters stand down only for a HAT that
    /// owns the keyboard (Embodied, Direct — read from the HatArbiter, not from the camera), and a CAMERA scope in front of the map scope claims only the keys the camera reads: a follow
    /// camera's W A S D Esc (they hand the camera back). Following a unit, Center fires; in first person nothing does.
    /// 🔴 Red-proof (compiles): the layer standing down on <c>camera.Driver != null</c> (the K2 finding: ANY driver) instead of <c>OwnsKey</c> ⇒ Center is lost while following ⇒ red;
    /// the hat check dropped ⇒ first person publishes ⇒ red.
    /// </summary>
    [Fact]
    public void K2_FollowingAUnit_AMapLetterFires_InFirstPerson_NoneDoes()
    {
        var hat = Hrot.Common.Editing.Hat.Observe;
        var (layer, bus, camera, _) = KeyLayer(() => hat);
        Assert.Equal(new[] { 'C', 'M' }, Typed(bus, layer, 'C', 'M'));   // the free camera: everything fires

        camera.Driver = new Hrot.UI.Common.Map3D.FollowCameraDriver(() => _w, _unit, bodies: null);
        Assert.Equal(new[] { 'C', 'P', 'M' }, Typed(bus, layer, 'C', 'W', 'P', 'A', 'M'));   // following: Center, Possess, Move fire; W and A are the follow camera's own
        Assert.Empty(Typed(bus, layer, (char)Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey.Escape));   // …and so is Esc (it lets go)

        camera.Driver = null;
        hat = Hrot.Common.Editing.Hat.Embodied;                              // first person: the hat owns the keyboard — even with no driver on the camera
        Assert.Empty(Typed(bus, layer, 'C', 'W', 'M'));
        hat = Hrot.Common.Editing.Hat.Direct;
        Assert.Empty(Typed(bus, layer, 'C'));
        hat = Hrot.Common.Editing.Hat.Command;                               // RTS declares no key of its own: the letters stay (Input §6b)
        Assert.Equal(new[] { 'C', 'M' }, Typed(bus, layer, 'C', 'M'));
        hat = Hrot.Common.Editing.Hat.Edit;
        Assert.Equal(new[] { 'R' }, Typed(bus, layer, 'R'));
    }

    /// <summary>⭐ B-10 K2 — the camera scope claims ONLY what the camera reads: a flying free camera owns W A S D E Q, every other letter (Center, Move …) still fires while the right button is held.
    /// 🔴 Red-proof (compiles): <c>OwnsKey</c> answering true for every key while flying (the pre-K2 blanket stand-down) ⇒ 'C' is lost ⇒ red.</summary>
    [Fact]
    public void K2_TheCameraScope_OverridesOnlyWhatTheFlyingCameraUses()
    {
        var (layer, bus, camera, _) = KeyLayer();
        var rmb = new RightButton { Down = true };
        camera.HandleInput(rmb);
        camera.HandleInput(rmb);
        Assert.True(camera.IsFlying);
        Assert.Equal(new[] { 'C', 'M', 'H' }, Typed(bus, layer, 'W', 'A', 'S', 'D', 'E', 'Q', 'C', 'M', 'H'));
    }

    /// <summary>⭐ B-10 K2 (CE-4281) — the order letters are DECLARED, never derived from the order's name: every order of the vocabulary declares one, they are distinct, and none
    /// collides with a letter the unit menu's other actions declare (P Possess, C Center, R Rotate, Space Select …). A new order without a letter is named here.
    /// 🔴 Red-proof (compiles): <c>ObserveFire</c> declaring "A" ⇒ distinctness red; an order missing from the table ⇒ the first assertion names it.</summary>
    [Fact]
    public void K2_OrderLettersAreDeclaredAndDistinct()
    {
        var declared = Hrot.Common.Actions.MapMenuActions.OrderShortcuts;
        foreach (var o in OrderMenu.Orders) Assert.True(declared.ContainsKey(o.Name), $"order '{o.Name}' declares no map letter (MapMenuActions.OrderShortcuts)");
        Assert.Equal(declared.Count, declared.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var catalogue = new Hrot.Common.Actions.ActionCatalogue();
        Hrot.Common.Actions.MapMenuActions.DeclareInto(catalogue);
        var unitLetters = catalogue.All.Where(d => d.Shortcut != null && (d.Targets & Hrot.Common.Actions.ActionTarget.Unit) != 0).Select(d => d.Shortcut!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var letter in declared.Values) Assert.DoesNotContain(letter, unitLetters);
        Assert.Equal("M", Hrot.Common.Actions.MapMenuActions.OrderItem(OrderMenu.Orders.First(o => o.Name == "Move"), degraded: false, form: false)!.Shortcut);
    }

    /// <summary>
    /// ⭐⭐ B-10 K6 (docs/UX/DESIGN_Input_And_Commands.md §6f) — the map's menu letters (declared on the actions, K2) and its mouse gestures (K7) are rows of the ONE process keymap, so the Keyboard shortcuts window
    /// lists them: per target class (unit / area / zone / route) with the action's label, no letter bound twice for one class.
    /// 🔴 Red-proof (compiles): <c>DeclareKeys</c> not called from <c>MapGestureBindings.Declare</c> ⇒ no letter rows ⇒ red; two actions declaring "E" for the unit ⇒ <c>Validate</c> names the conflict.
    /// </summary>
    [Fact]
    public void K6_TheMapLettersAndGestures_AreRowsOfTheOneKeymap_WithoutAConflict()
    {
        var map = MapGestureRouter.Shared.Keymap;
        Assert.Same(Fdp.Toolkit.Input.Keymap.Process, map);
        var rows = new Fdp.Presentation.Input.ShortcutRows(map).Rows("");
        void Has(string scope, string binding, string action) => Assert.Contains(rows, r => r.Scope == scope && r.Binding == binding && r.Action == action);
        Has("Map · unit", "M", "Move"); Has("Map · unit", "A", "Attack"); Has("Map · unit", "P", "Possess (FPS)"); Has("Map · unit", "C", "Center View"); Has("Map · unit", "Ctrl+C", "Copy");
        Has("Map · area", "E", "Edit Shape"); Has("Map · route", "E", "Edit Route");                      // the same letter, two target classes
        Has("Map", "Right click on the ground", "Menu for empty space"); Has("Command hat", "Right click on the ground or a friendly", "RTS: move here");
        Assert.DoesNotContain(map.Validate(), c => c.First.Scope == Fdp.Toolkit.Input.InputScope.Map);
        Assert.Empty(map.ValidateGestures());
    }

    private sealed class RightButton : Fdp.Toolkit.Vis2D.Abstractions.IInputProvider
    {
        public bool Down;
        public Vector2 MousePosition => new(320, 240);
        public Vector2 MouseDelta => Vector2.Zero;
        public float MouseWheelMove => 0f;
        public bool IsMouseButtonPressed(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsMouseButtonDown(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => Down && b == Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton.Right;
        public bool IsMouseButtonReleased(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsKeyPressed(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false;
        public bool IsKeyDown(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false;
        public bool IsKeyReleased(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false;
        public int GetKeyPressed() => 0;
        public bool IsMouseCaptured => false;
        public bool IsKeyboardCaptured => false;
    }

    private sealed class NoDriver : Fdp.Toolkit.Vis3D.ICameraDriver
    {
        public void Update(Fdp.Toolkit.Vis3D.MapCamera3D camera, float dt) { }
        public bool HandleInput(Fdp.Toolkit.Vis3D.MapCamera3D camera, Fdp.Toolkit.Vis2D.Abstractions.IInputProvider input) => true;
        public void Detached(Fdp.Toolkit.Vis3D.MapCamera3D camera) { }
    }

    [Fact]
    public void CE1076_TheShortcutText_IsALetterOrAKeyName_AndADisabledItemDoesNotRun()
    {
        Assert.Equal('M', MenuShortcuts.KeyOf("m"));
        Assert.Equal(32, MenuShortcuts.KeyOf("Space"));
        Assert.Equal((int)Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey.Escape, MenuShortcuts.KeyOf("Esc"));
        Assert.Null(MenuShortcuts.KeyOf(""));
        var items = new[]
        {
            new Fdp.Toolkit.Diagnostics.Gizmos.Interaction.ContextMenuItemDto { Id = 5, Label = "Move", Shortcut = "M", Enabled = false },
            new Fdp.Toolkit.Diagnostics.Gizmos.Interaction.ContextMenuItemDto { Label = "More", Children = new[]
            {
                new Fdp.Toolkit.Diagnostics.Gizmos.Interaction.ContextMenuItemDto { Id = 9, Label = "Mark", Shortcut = "K" },
            } },
        };
        Assert.Null(MenuShortcuts.ActionFor(items, 'M'));               // disabled (a heavily damaged unit's Move)
        Assert.Equal(9, MenuShortcuts.ActionFor(items, 'K'));           // found in a submenu
    }

    [Fact]
    public void CE3169_MoveHere_PicksAPoint_ThenOrdersTheMove()
    {
        var (mi, pick) = Live();
        Click(mi, Id("Move"));
        Assert.True(mi.MenuOrders.IsPicking);
        Assert.Empty(Published(mi));                                  // nothing until the operator picks

        pick.Location!.SetResult(new GeoPoint(120, -40, 0));          // no geo transform here: world metres
        var order = Assert.Single(Published(mi));
        Assert.Equal(_unit, order.Entity);
        Assert.Equal("Order.Move", order.IntentId);                    // ⭐ CE-2143 — the ORDER; the unit picks how
        Assert.Equal(Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Operator, order.Origin);
        Assert.Contains("\"Location\":[-40,120]", order.JsonParams);    // ⭐ S0 item 5: local metres [x, y] (⭐ CE-3713: a 2-D click gives no height) (the stub has no frame: x = the longitude field)
    }

    /// <summary>⭐ CE-13289 (Mission plan §5.8 E7, found walking tutorial T113) — <i>Add to the plan ▸ Move</i>: offered only on a unit with a plan; the same point pick, then a
    /// plan commit with one more task at the END — no order published (that would hold the plan). 🔴 Red-proof (compiles): <c>AddToPlan</c> replaced by <c>Send</c> ⇒ red.</summary>
    [Fact]
    public void CE13289_AddToThePlan_AppendsATask_InsteadOfOrdering()
    {
        _w.RegisterManagedComponent<ActiveMissionPlan>();
        _w.RegisterComponent<MissionPlanQueue>();
        _w.RegisterComponent<BehaviorState>();
        _w.RegisterEvent<Hrot.Common.Events.MissionControlAckEvent>();
        _w.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.016f, TimeScale = 1f });
        var (mi, pick) = Live();
        DrawFrame(mi.OrderForm!);
        Assert.DoesNotContain("Add to the plan", ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit));   // no mission service yet
        var missions = new Hrot.UI.Common.Adapters.ScenarioMissionService(_w.Bus, _w, new Fdp.Toolkit.Behavior.BehaviorRegistry());
        mi.MenuOrders.Missions = () => missions;
        Assert.DoesNotContain("Add to the plan", ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit));   // no plan yet
        _w.SetManagedComponent(_unit, new ActiveMissionPlan { Plan = new() { Tasks = { new() { TaskId = Guid.NewGuid(), BehaviorName = "Order.Hold" } } } });
        var menu = ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit);
        Assert.Contains("Add to the plan", menu);
        int action = GlobalActionIds.AddToPlanBase + (Id("Move") - OrderMenu.ActionBase);
        Assert.Contains($"\"id\":{action},", menu);

        // the plan has ENDED (E7: a finished plan makes the new task current): its one task done, the queue past it
        var done = new MissionPlanQueue { TaskCount = 1, CurrentTask = 1 };
        done.Outcomes[0] = MissionPhaseOutcome.Done;
        _w.AddComponent(_unit, done);

        Click(mi, action);
        pick.Location!.SetResult(new GeoPoint(120, -40, 0));
        Assert.Empty(Published(mi));                                                    // ⛔ not an order
        var intent = Assert.Single(_w.Bus.ReadManaged<Hrot.Common.Events.MissionControlIntent>().ToArray());
        Assert.Equal(UnitId, intent.TargetEntityId);
        var tasks = intent.Payload.FullMissionData!.Tasks;
        Assert.Equal(new[] { "Order.Hold", "Order.Move" }, tasks.Select(t => t.BehaviorId).ToArray());
        Assert.Contains("\"Location\":[-40,120]", tasks[1].BehaviorParams);

        // ⭐ through the executor: the appended task is the RUNNING one, the done one stays done
        new Hrot.Common.Systems.MissionControlExecutionSystem(_map, new Fdp.Toolkit.Behavior.BehaviorRegistry(), new Fdp.Toolkit.Behavior.TacticalOrderMapper.TacticalIntentMapperRegistry())
            .Execute(_w, 0.016f);
        var queue = _w.GetComponentRO<MissionPlanQueue>(_unit);
        Assert.Equal((2, 1, 0), ((int)queue.TaskCount, (int)queue.CurrentTask, (int)queue.Halted));
        Assert.Equal(MissionPhaseOutcome.Done, queue.Outcomes[0]);
        Assert.Equal(MissionPhaseOutcome.None, queue.Outcomes[1]);
    }

    // ── ⭐ CE-6500 (docs/designs/engineering/DESIGN_Bridge_Laying.md §13; NOTE_Backend_To_Ui_Bridge_Laying) — Lay bridge: ONE two-point pick ─────────────────

    private const int EngineerId = 99;

    /// <summary>An assault bridge layer (DIS 1.1.225.3.4.1 — R-1067, TKB 118) on a flat map with a river y 60 → 60 + <paramref name="riverWidth"/>; the TKB and terrain on the world.</summary>
    private Entity Engineer(float riverWidth = 12f)
    {
        if (!_w.IsComponentTypeRegistered<TkbIdentity>()) _w.RegisterComponent<TkbIdentity>();
        _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
        string y1 = (60f + riverWidth).ToString(System.Globalization.CultureInfo.InvariantCulture);
        _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-50,-50,300,300],\"groundZ\":0},\"features\":[" +
            "{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-50,60],[300,60],[300," + y1 + "],[-50," + y1 + "],[-50,60]]]}}]}", "river"));
        var e = Add(EngineerId);
        _w.SetDisType(e, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Engineer_AssaultBridgeLayer));   // ⭐ CE-6627 — the ONE table (R-1067 moved it to SISO 1.1.225.3.4.1; a literal 9.3 left the class unmatched)
        _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Engineer_AssaultBridgeLayer });
        return e;
    }

    /// <summary>
    /// ⭐⭐ CE-6500 — Lay bridge from the unit menu is ONE gesture: its two required map points make it <c>OrderPick.TwoPoints</c> (no longer the order form's
    /// "Lay bridge…"), the pick names both banks in one banner, carries the order's live label, and on (A, B) ONE order goes with NearBank = A and FarBank = B.
    /// 🔴 Red-proof (compiles): <c>PickOf</c> without the TwoPoints arm ⇒ Several ⇒ the order form, no segment pick ⇒ red.
    /// </summary>
    [Fact]
    public void CE6500_LayBridge_IsOneTwoPointPick_ThenOneOrderWithBothBanks()
    {
        var engineer = Engineer();
        Assert.True(OrderMenu.TryGetByName("LayBridge", out var lay));
        Assert.Equal((OrderPick.TwoPoints, "NearBank"), (lay.Pick, lay.PickField));
        var (mi, pick) = Live();
        Assert.True(mi.Actions.TryGetHandler(lay.ActionId, out var handler));
        handler!(_w, engineer);
        Assert.True(mi.MenuOrders.IsPicking);
        Assert.Equal(("the near bank", "the far bank"), (pick.First, pick.Second));
        Assert.NotNull(pick.Hint);                                     // LayBridge's own label
        Assert.Empty(Published(mi));

        pick.Segment!.SetResult((new WorldPoint(80f, 50f, 0f), new WorldPoint(80f, 82f, 0f)));
        var order = Assert.Single(Published(mi));
        Assert.Equal((engineer, "Order.LayBridge"), (order.Entity, order.IntentId));
        Assert.Contains("\"NearBank\":[80,50]", order.JsonParams);
        Assert.Contains("\"FarBank\":[80,82]", order.JsonParams);
    }

    /// <summary>
    /// ⭐ CE-6500 (U-2) — the label is the engineer's OWN plan (<c>BridgeLaying.PlanFor</c>, the brain's call): across a 12 m river it fits and says the gap; across a
    /// 30 m one it says the refusal in <c>BridgeLaying.Say</c>'s words; a bank in the water says so. A unit with no bridge says it carries none.
    /// </summary>
    [Theory]
    [InlineData(12f, 50f, 82f, true, "gap ")]
    [InlineData(30f, 50f, 100f, false, "wider than")]
    [InlineData(12f, 65f, 90f, false, "near bank is in the water")]
    public void CE6500_TheLayBridgeLabel_IsTheEngineersOwnPlan(float river, float nearY, float farY, bool ok, string words)
    {
        var engineer = Engineer(river);
        var hint = Hrot.Presentation.Orders.OrderSegmentHints.LayBridge(_w, engineer, new Vector2(80f, nearY), new Vector2(80f, farY));
        Assert.Equal(ok, hint.Ok);
        Assert.Contains(words, hint.Text);
        Assert.True(Fdp.Toolkit.Terrain.BridgeLaying.PlanFor(_w, engineer, new Vector2(80f, nearY), new Vector2(80f, farY), out var plan, out _));
        Assert.Equal(ok, plan.Ok);                                     // the same call the brain plans with
        Assert.False(Hrot.Presentation.Orders.OrderSegmentHints.LayBridge(_w, _unit, new Vector2(80f, nearY), new Vector2(80f, farY)).Ok);   // the soldier carries no bridge
        Assert.Null(Hrot.Presentation.Orders.OrderSegmentHints.For("Move", _w, engineer));   // an order with no label: the plain line
    }

    [Fact]
    public void CE3169_Engage_PicksAnEnemy_ThenOrdersTheAttack()
    {
        var (mi, pick) = Live();
        Click(mi, Id("Attack"));
        pick.Enemy!.SetResult((int)EnemyId);
        var order = Assert.Single(Published(mi));
        Assert.Equal("Order.Attack", order.IntentId);
        Assert.Contains($"\"Target\":{EnemyId}", order.JsonParams);
    }

    [Fact]
    public void CE3169_ACancelledPick_OrdersNothing()
    {
        var (mi, pick) = Live();
        Click(mi, Id("Move"));
        pick.Location!.SetCanceled();
        Assert.Empty(Published(mi));
        Assert.False(mi.MenuOrders.IsPicking);

        Click(mi, Id("Attack"));
        pick.Enemy!.SetResult(-1);                                     // the adapter's "nothing valid picked"
        Assert.Empty(Published(mi));
    }

    [Fact]
    public void CE3169_Stop_HoldsAtOnce()
    {
        var (mi, _) = Live();
        Click(mi, Id("Hold"));
        _w.Bus.SwapBuffers();
        var order = Assert.Single(_w.Bus.ReadManaged<AssignTacticalIntentEvent>().ToArray());
        Assert.Equal("Order.Hold", order.IntentId);
    }

    /// <summary>⭐ CE-8615 (DESIGN_Stochastic_Unit_UI UI-9, mockup ⑤) — an AGGREGATE unit's menu has the Resolution › group while running: its state row, the
    /// request rows greyed with their reason (already stochastic · not pinned · no fusion request); a click on Make physical now writes the unit's PIN through the
    /// one edit path, and the menu (re-composed — the pin is part of its cache key) then says so. A unit without AggregateUnit has no such group.
    /// 🔴 Red-proof (compiles): <c>PinFor</c> answering null ⇒ the click writes nothing ⇒ red.</summary>
    [Fact]
    public void CE8615_AnAggregateUnitsMenu_RequestsAResolution_AndThePinIsWritten()
    {
        var (mi, _) = Live();
        Assert.DoesNotContain("Make physical now", ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit));   // not aggregate: no group
        _w.RegisterComponent<Fdp.Toolkit.Aggregate.AggregateUnit>();
        _w.AddComponent(_unit, new Fdp.Toolkit.Aggregate.AggregateUnit { Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic, Echelon = 1 });
        var menu = ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit);
        foreach (var want in new[] { "Resolution", "now: stochastic", "not pinned", "Make physical now", "Aggregate now", "already stochastic", "Pin - keep as it is", "Unpin (policy decides)" })
            Assert.Contains(want, menu);
        // ⛔ R-8008 — the FusionSquad is shown nowhere: no "Make fusion" row, and a unit that IS Fusion (recorded) reads as stochastic
        Assert.DoesNotContain("usion", menu, StringComparison.OrdinalIgnoreCase);
        _w.SetComponent(_unit, new Fdp.Toolkit.Aggregate.AggregateUnit { Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Fusion, Echelon = 1 });
        var fusionMenu = ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit);
        Assert.DoesNotContain("usion", fusionMenu, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("now: stochastic", fusionMenu);
        _w.SetComponent(_unit, new Fdp.Toolkit.Aggregate.AggregateUnit { Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic, Echelon = 1 });
        // the clicked unit has a network identity ⇒ the write is REQUESTED from its owner (the one edit path): the command carries the pin
        Click(mi, GlobalActionIds.ResolutionPhysical);
        _w.Bus.SwapBuffers();
        var cmd = Assert.Single(_w.Bus.ReadManaged<Fdp.Toolkit.Replication.Events.UpdateEntityAttributeCommand>().ToArray());
        Assert.Equal(UnitId, cmd.NetworkId);
        var change = Assert.Single(cmd.AttributeChanges);
        Assert.Equal(Fdp.Toolkit.Replication.Patching.AttributeIds.AggregatePin, change.AttributeId);
        Assert.Equal((int)Fdp.Toolkit.Aggregate.ResolutionPin.PinPhysical, change.Value.IntValue);
        // the owner applied it ⇒ the re-composed menu says so (the pin is part of the menu's cache key)
        _w.SetComponent(_unit, new Fdp.Toolkit.Aggregate.AggregateUnit { Resolution = Fdp.Toolkit.Aggregate.AggregateResolution.Stochastic, Echelon = 1, Pin = Fdp.Toolkit.Aggregate.ResolutionPin.PinPhysical });
        Assert.Contains("pinned physical", ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit));
    }

    /// <summary>⭐ CE-3174 (§8d) — the unit menu's Possess (FPS) asks to possess the unit for THIS station; the station's map then
    /// follows PossessedBy into first person (PossessionStationTests).</summary>
    [Fact]
    public void CE3174_Possess_AsksToPossessTheUnit_ForThisStation()
    {
        var (mi, _) = Live();
        Assert.Contains("Possess (FPS)", ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit));
        Click(mi, GlobalActionIds.Possess);
        _w.Bus.SwapBuffers();
        var ask = Assert.Single(_w.Bus.Read<Fdp.Toolkit.Behavior.Possession.PossessRequestEvent>().ToArray());
        Assert.Equal(_unit, ask.Unit);
        Assert.Equal(Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, ask.Mode);
    }

    /// <summary>⭐ CE-1205 (docs/DESIGN_Entity_Control.md §8m PK-7) — a WEAPON is manned, never possessed: its menu keeps Possess (FPS)
    /// greyed with the reason, and the possess order (the menu's, HTTP's, MCP's) is refused with the same words — no request goes out.
    /// ✅ Red-proof: Possessability.Refusal returning null ⇒ the item is live and the request is published.</summary>
    [Fact]
    public void CE1205_AWeapon_IsNotPossessed_TheMenuSaysWhy_AndTheOrderIsRefused()
    {
        var (mi, _) = Live();
        if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.WeaponSystemParams>()) _w.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Mountable>()) _w.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
        _w.AddComponent(_unit, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1 }); _w.AddComponent(_unit, new Fdp.Toolkit.Combat.Mountable());
        var menu = ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit);
        Assert.Contains("Possess (FPS)", menu);
        Assert.Contains(Fdp.Toolkit.Behavior.Possession.Possessability.WeaponIsManned, menu);
        var orders = new EntityOrders(_w, _map, geo: null);
        var refused = orders.Possess(UnitId);
        Assert.Equal(OrderRefusal.NotPossessable, refused.Refusal);
        Assert.Contains("manned", refused.Detail);
        _w.Bus.SwapBuffers();
        Assert.Empty(_w.Bus.Read<Fdp.Toolkit.Behavior.Possession.PossessRequestEvent>().ToArray());
        _ = mi;
    }

    /// <summary>⭐⭐ CE-3494 (R2, R8; DESIGN_Unit_Intent.md §3.2) — in EDIT mode an order AUTHORS the unit's starting task (its <c>UnitIntent</c>,
    /// saved, started when time first advances) and publishes nothing; Release un-authors it; a unit whose task a live mission plan drives is
    /// refused (one source for the task) — the map MENU offers no orders in edit mode at all (D15). 🔴 Red-proof: drop the edit-mode branch in
    /// <c>EntityOrders.Publish</c> ⇒ no intent and an AssignTacticalIntentEvent on the bus.</summary>
    [Fact]
    public void CE3494_EditMode_AnOrderAuthorsTheIntent_ReleaseUnauthorsIt_APlannedUnitIsRefused()
    {
        Hrot.Common.Editing.StationMode.Install(_w, () => Hrot.Common.Editing.EditingMode.Edit);
        var orders = new EntityOrders(_w, _map, geo: null);
        if (!_w.IsComponentTypeRegistered<BehaviorState>()) _w.RegisterComponent<BehaviorState>();
        _w.AddComponent(_unit, new BehaviorState());                                                    // ⭐ §10 — authoring happens where the brain runs
        _w.SetAuthority<BehaviorState>(_unit, true);

        var sent = orders.Hold(UnitId);
        Assert.True(sent.Accepted, sent.Detail);
        var intent = Assert.IsType<UnitIntent>(((Fdp.ModuleHost.Abstractions.ISimulationView)_w).GetManagedComponentRO<UnitIntent>(_unit));
        Assert.Equal("Order.Hold", intent.Behavior!.Name);
        Assert.Equal(BehaviorOrigin.Superior, intent.Behavior.Origin);                                  // authoring (R-193)
        _w.Bus.SwapBuffers();
        Assert.Empty(_w.Bus.ReadManaged<AssignTacticalIntentEvent>());                                   // no live order

        Assert.True(orders.Release(UnitId).Accepted);
        Assert.False(_w.HasManagedComponent<UnitIntent>(_unit));                                         // un-authored

        _w.RegisterComponent<MissionPlanQueue>();
        _w.AddComponent(_unit, new MissionPlanQueue { TaskCount = 2, CurrentTask = 0 });
        var refused = orders.Hold(UnitId);
        Assert.Equal(OrderRefusal.DrivenByPlan, refused.Refusal);
        Assert.False(_w.HasManagedComponent<UnitIntent>(_unit));
        Assert.Contains("mission plan", refused.Detail);
    }

    /// <summary>⭐⭐ <c>CE-4952</c> (LC-24) — on the THREADED editor the orders' world is the presentation world A (it carries a <c>SimLink</c>): an edit-mode
    /// order and its release are POSTED to the simulation thread (<c>SimJobs.Run</c>, the one UI→simulation path) and land only when the job runs there —
    /// ⛔ never a direct write into A, which the next staging pull overwrites. 🔴 Red-proof: <c>EntityOrders.Author</c> writing <c>_world</c> directly ⇒
    /// the intent is there before the drain.</summary>
    [Fact]
    public void CE4952_Threaded_AnEditModeOrderAndItsRelease_AreRunOnTheSimThread()
    {
        Hrot.Common.Editing.StationMode.Install(_w, () => Hrot.Common.Editing.EditingMode.Edit);
        if (!_w.IsComponentTypeRegistered<BehaviorState>()) _w.RegisterComponent<BehaviorState>();
        _w.AddComponent(_unit, new BehaviorState());
        _w.SetAuthority<BehaviorState>(_unit, true);
        var jobs = new Fdp.Core.Threading.SimJobQueue();
        _w.SetSingletonManaged(new Fdp.Core.Threading.SimLink(jobs, _w));   // the job's world: one repository stands in for S, so only the ROUTE is under test
        var orders = new EntityOrders(_w, _map, geo: null);

        Assert.True(orders.Hold(UnitId).Accepted);
        Assert.False(_w.TryGetTable(typeof(UnitIntent), out _) && _w.HasManagedComponent<UnitIntent>(_unit));   // posted, not written
        Assert.Equal(1, jobs.Pending);
        jobs.Drain(_w);
        Assert.Equal("Order.Hold", ((Fdp.ModuleHost.Abstractions.ISimulationView)_w).GetManagedComponentRO<UnitIntent>(_unit).Behavior!.Name);

        Assert.True(orders.Release(UnitId).Accepted);
        Assert.True(_w.HasManagedComponent<UnitIntent>(_unit));   // the release waits for its job too
        jobs.Drain(_w);
        Assert.False(_w.HasManagedComponent<UnitIntent>(_unit));
    }

    /// <summary>⭐⭐ CE-3494 §10 (R-3119) — LIVE, a person's order is the unit's INTENT where its brain runs (origin Operator, the request id in the
    /// slot, no event; a release is the slot's Clear); a station WITHOUT the brain sends the event as before (the egress forwards it).
    /// 🔴 Red-proof: OwnsBrain always false ⇒ an event and no intent for the brain-owning world.</summary>
    [Fact]
    public void CE3494_Live_APersonsOrderIsTheIntentOnTheBrainsNode_AnEventElsewhere()
    {
        Hrot.Common.Editing.StationMode.Install(_w, () => Hrot.Common.Editing.EditingMode.Live);
        var orders = new EntityOrders(_w, _map, geo: null);
        Assert.True(orders.Hold(UnitId).Accepted);                                                       // no brain here: forwarded
        Assert.False(_w.TryGetTable(typeof(UnitIntent), out _) && _w.HasManagedComponent<UnitIntent>(_unit));
        _w.Bus.SwapBuffers();
        Assert.Single(_w.Bus.ReadManaged<AssignTacticalIntentEvent>());

        if (!_w.IsComponentTypeRegistered<BehaviorState>()) _w.RegisterComponent<BehaviorState>();
        _w.AddComponent(_unit, new BehaviorState());                                                    // the brain runs here
        _w.SetAuthority<BehaviorState>(_unit, true);
        _w.Bus.SwapBuffers();
        Assert.True(orders.Hold(UnitId).Accepted);
        _w.Bus.SwapBuffers();
        Assert.Empty(_w.Bus.ReadManaged<AssignTacticalIntentEvent>());
        var slot = Fdp.Toolkit.Behavior.UnitIntents.Pending(_w, _unit)!.Behavior!;
        Assert.Equal("Order.Hold", slot.Name);
        Assert.Equal(BehaviorOrigin.Operator, slot.Origin);
        Assert.NotEqual(System.Guid.Empty, slot.RequestId);
        Assert.True(orders.Release(UnitId).Accepted);
        Assert.True(Fdp.Toolkit.Behavior.UnitIntents.Pending(_w, _unit)!.Behavior!.Clear);
    }

    /// <summary>⭐ CE-4575 (X-9) — the HTTP / MCP move (<c>EntityOrders.Move</c>) sends its point as local metres <c>[x, y, 0]</c>, the form
    /// the brain reads (S0 item 5); lat/lon on a node with no geographic frame is refused, never guessed. 🔴 Red-proof: the old
    /// <c>[y, x]</c> fallback back ⇒ the published Location is <c>[-40,30]</c>.</summary>
    [Fact]
    public void X9_TheMoveSendsLocalMetres_AndLatLonWithoutAFrameIsRefused()
    {
        var orders = new EntityOrders(_w, _map, geo: null);
        var sent = orders.Move(UnitId, x: 30f, y: -40f);
        Assert.True(sent.Accepted, sent.Detail);
        Assert.Contains("\"Location\":[30,-40]", sent.JsonParams);

        var refused = orders.Move(UnitId, lat: 50.0, lon: 14.0);
        Assert.Equal(OrderRefusal.BadRequest, refused.Refusal);
        Assert.Contains("geographic frame", refused.Detail);
    }

    /// <summary>⭐ CE-1230 (docs/designs/gizmos-1/canvas-context-menu-design.md §11 OM-2, OM-3, R-1019) — the map's (and so the ORBAT
    /// tree's) menu embarks and disembarks: a man on foot offers "Embark…", which picks the vehicle on the map and boards him; aboard, he
    /// offers "Disembark", which sends him out of the vehicle he is in; a vehicle offers neither. ✅ Red-proof: the Embark handler not
    /// registered ⇒ the click finds no action.</summary>
    [Fact]
    public void CE1230_TheSharedMenu_EmbarksOnAVehiclePick_AndDisembarksAUnitAboard()
    {
        var (mi, pick) = Live();
        if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
        var bmp = Add(99);
        _w.AddComponent(bmp, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
        string Item(int id) => $"\"id\":{id},";
        Assert.Contains(Item(GlobalActionIds.Embark), ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit));
        Assert.DoesNotContain(Item(GlobalActionIds.Embark), ContextMenuProjectorGizmo.MenuJsonFor(_w, bmp));   // a vehicle is boarded, it does not board

        Click(mi, GlobalActionIds.Embark);
        pick.Enemy!.SetResult(99);
        mi.MenuOrders.Execute(_w, 0.016f);
        _w.Bus.SwapBuffers();
        var board = Assert.Single(_w.Bus.Read<Fdp.Toolkit.Behavior.Events.EmbarkEntityCommand>().ToArray());
        Assert.Equal((_unit, bmp), (board.Passenger, board.Vehicle));

        _w.AddComponent(_unit, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = bmp });   // aboard now
        var menu = ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit);
        Assert.Contains(Item(GlobalActionIds.Disembark), menu);
        Assert.DoesNotContain(Item(GlobalActionIds.Embark), menu);
        Click(mi, GlobalActionIds.Disembark);
        _w.Bus.SwapBuffers();
        var leave = Assert.Single(_w.Bus.Read<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>().ToArray());
        Assert.Equal((_unit, bmp), (leave.Passenger, leave.Vehicle));
    }

    [Fact]
    public void CE3169_AHostWithNoPick_IssuesNothing_SoARelayedMenuActionIsNotOrderedTwice()
    {
        var mi = MapInteractionPack.Build(new MapInteractionContext { World = _w });   // headless: nobody set PickService
        Click(mi, Id("Hold"));
        Click(mi, Id("Move"));
        Assert.Empty(Published(mi));
    }

    [Fact]
    public void CE3169_TheUnitMenu_OffersOrders_OnALiveMap_AndNotInAReplay()
    {
        var unit = _unit;
        Assert.DoesNotContain("\"Move\"", ContextMenuProjectorGizmo.MenuJsonFor(_w, unit));   // no map built yet

        using var replayWorld = new EntityRepository();
        replayWorld.RegisterComponent<SimTransform>();
        replayWorld.RegisterComponent<NetworkIdentity>();
        MapInteractionPack.Build(new MapInteractionContext { World = replayWorld });
        Fdp.Toolkit.Replay.ReplayState.Enter(replayWorld);   // ⭐ DAR F7 — the world says it shows a recording (R-3064)
        var ghost = replayWorld.CreateEntity();
        replayWorld.AddComponent(ghost, new NetworkIdentity(5));
        Assert.DoesNotContain("\"Move\"", ContextMenuProjectorGizmo.MenuJsonFor(replayWorld, ghost));

        var (live, _) = Live();
        var menu = ContextMenuProjectorGizmo.MenuJsonFor(_w, unit);
        Assert.Contains("\"Move\"", menu);                                  // ⭐ CE-2143 — the orders a soldier's class fulfils
        Assert.Contains("\"Attack\"", menu);
        Assert.Contains($"\"id\":{Id("Hold")},", menu);
        Assert.Contains(typeof(MenuOrders), live.RequiredSystems);
        Assert.Contains(live.MenuOrders, live.InteractionSystems);   // scheduled wherever the map's interaction runs
    }

    /// <summary>⭐ CE-3169 — the location picker's Esc and right-click CANCEL (the adapter turns that into a cancelled task); a pick
    /// cancelled before used to leave <c>PickLocationAsync</c> pending for ever, so a menu's follow-up pick would hang.</summary>
    [Fact]
    public void CE3169_TheLocationPicker_ReportsACancel_OnEscapeAndRightClick()
    {
        int cancelled = 0, removed = 0, picked = 0;
        var esc = new Fdp.Toolkit.Vis2D.Gizmos.FdpLocationPickerGizmo(_ => picked++, () => removed++, () => cancelled++);
        esc.OnKeyEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey.Escape, isPressed: true);
        var right = new Fdp.Toolkit.Vis2D.Gizmos.FdpLocationPickerGizmo(_ => picked++, () => removed++, () => cancelled++);
        right.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Right, isPressed: true, Vector3.Zero);
        Assert.Equal((2, 2, 0), (cancelled, removed, picked));

        var click = new Fdp.Toolkit.Vis2D.Gizmos.FdpLocationPickerGizmo(_ => picked++, () => removed++, () => cancelled++);
        click.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, isPressed: false, Vector3.One);
        Assert.Equal((2, 3, 1), (cancelled, removed, picked));
    }

    /// <summary>⭐ CE-2143 (D4-D, D4-H) — the menu lists EXACTLY the orders the unit's class fulfils: a soldier gets Move / Attack /
    /// Hold and Possess; a squad (a body-less unit, DIS Kind 11) gets its own three and no Possess; an entity no class of which has
    /// an order behaviour gets no orders at all.</summary>
    [Fact]
    public void CE2143_TheMenu_ListsExactlyTheOrdersTheUnitsClassFulfils()
    {
        var (_, _) = Live();
        var soldier = ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit);
        foreach (var o in new[] { "Move", "Attack", "Hold" }) Assert.Contains($"\"id\":{Id(o)},", soldier);
        Assert.Contains("Possess (FPS)", soldier);

        _w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitEntity>();
        var squad = Add(99);
        _w.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitEntity());
        _w.SetDisType(squad, Hrot.Core.Tkb.UnitDis.Land(Hrot.Core.Tkb.UnitArm.Infantry, Hrot.Core.Tkb.UnitEchelon.Squad, 225));
        var squadMenu = ContextMenuProjectorGizmo.MenuJsonFor(_w, squad);
        foreach (var o in new[] { "Move", "Attack", "Hold" }) Assert.Contains($"\"id\":{Id(o)},", squadMenu);
        Assert.DoesNotContain("Possess (FPS)", squadMenu);

        var munition = Add(100);
        _w.SetDisType(munition, new DISEntityType { Value = 2UL << 56 });            // a munition: no class has an order behaviour
        var none = ContextMenuProjectorGizmo.MenuJsonFor(_w, munition);
        foreach (var o in OrderMenu.Orders) Assert.DoesNotContain($"\"id\":{o.ActionId},", none);
    }

    // ── CE-2148 (P5, design §13.11) ─────────────────────────────────────────────────────────────────────────────────

    private struct TwoPicks
    {
        [System.ComponentModel.DataAnnotations.Required] public Fdp.Toolkit.Replication.EntityLink Who;
        [System.ComponentModel.DataAnnotations.Required] public Fdp.Toolkit.Replication.PointLink Where;
    }

    private sealed class FakeForm : IOrderForm
    {
        public OrderDraft? Opened;
        public void Open(OrderDraft draft) => Opened = draft;
    }

    /// <summary>⭐ F5 — every sender gets the same refusal: an order missing a required field is refused, NAMING it, and nothing is
    /// published; a key spelled in another case counts (R-2005).</summary>
    [Fact]
    public void CE2148_AnOrderMissingARequiredField_IsRefusedNamingIt()
    {
        var orders = new EntityOrders(_w, _map, null);
        var r = orders.Order(UnitId, "Move", "{}");
        Assert.Equal(OrderRefusal.BadRequest, r.Refusal);
        Assert.Contains("Location", r.Detail);
        r = orders.Order(UnitId, "Attack", "{\"target\":0}");
        Assert.Equal(OrderRefusal.BadRequest, r.Refusal);
        Assert.Contains("Target", r.Detail);
        _w.Bus.SwapBuffers();
        Assert.Empty(_w.Bus.ReadManaged<AssignTacticalIntentEvent>());

        Assert.True(orders.Order(UnitId, "Attack", $"{{\"target\":{EnemyId}}}").Accepted);
    }

    /// <summary>⭐ F6 / P5-d — a draft the gesture cannot complete goes to the host's order FORM (a world singleton), which sends it
    /// through the draft; with no form on the host it is refused (logged) and nothing is sent.</summary>
    [Fact]
    public void CE2148_AnIncompleteDraft_OpensTheOrderForm_WhichSendsThroughTheDraft()
    {
        var info = new OrderInfo("Attack", typeof(TwoPicks), 0, Hrot.Map.Definitions.Behavior.Orders.OrderGesture.None,
            OrderMenu.PickOf(typeof(TwoPicks)).Pick, null, OrderMenu.FieldsOf(typeof(TwoPicks)));
        string? sent = null;
        var draft = OrderMenu.Draft(info, new[] { UnitId }, new OrderContext(EnemyId, null), json => { sent = json; return Array.Empty<OrderResult>(); });
        Assert.Equal("Where", draft.Missing.Single().Name);

        MenuOrders.OpenForm(_w, draft);   // no form on this host: refused, nothing sent
        Assert.Null(sent);

        var form = new FakeForm();
        _w.SetSingletonManaged<IOrderForm>(form);
        MenuOrders.OpenForm(_w, draft);
        Assert.Same(draft, form.Opened);
        form.Opened!.Send("{\"Who\":88,\"Where\":[1,2]}");
        Assert.Equal("{\"Who\":88,\"Where\":[1,2]}", sent);
    }

    // ── CE-2149 (P6, design §13.3) ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>⭐ F7 stage 1 — Designate › Set target picks an entity once; a later Attack from the menu then goes at once with that
    /// target (no second pick); Set route narrows the pick to roads; Clear forgets.</summary>
    [Fact]
    public void CE2149_ADesignatedTarget_LetsAttackGoWithoutAPick_AndClearForgetsIt()
    {
        var (mi, pick) = Live();
        Click(mi, GlobalActionIds.DesignateTarget);
        Assert.Null(pick.Presets);
        pick.Enemy!.SetResult((int)EnemyId);
        Assert.Empty(Published(mi));                                      // a designation is not an order
        Assert.True(OrderDesignations.Of(_w)!.TryGet(UnitId, DesignationKind.Target, out var t));
        Assert.Equal(EnemyId, t.GetValue<int>());

        pick.Enemy = null;
        Click(mi, Id("Attack"));
        Assert.Null(pick.Enemy);                                          // no pick: the designation filled Target
        var sent = Published(mi).Single(e => e.Entity == _unit);
        Assert.Contains($"\"Target\":{EnemyId}", sent.JsonParams);

        Click(mi, GlobalActionIds.DesignateRoute);
        Assert.Equal(new[] { OrderDesignations.RoutePreset }, pick.Presets);

        Click(mi, GlobalActionIds.DesignateClear);
        Assert.False(OrderDesignations.Of(_w)!.TryGet(UnitId, DesignationKind.Target, out _));
    }

    /// <summary>⭐ §13.3 staleness — a designated target that is gone is dropped, and Attack asks for a pick again.</summary>
    [Fact]
    public void CE2149_AGoneTarget_IsDropped_AndAttackPicksAgain()
    {
        var (mi, pick) = Live();
        OrderDesignations.For(_w).Set(UnitId, DesignationKind.Target, System.Text.Json.Nodes.JsonValue.Create(EnemyId));
        Assert.True(_map.TryGetEntity(EnemyId, out var enemy));
        _w.DestroyEntity(enemy);

        Click(mi, Id("Attack"));
        Assert.NotNull(pick.Enemy);                                       // the pick is back
        Assert.False(OrderDesignations.Of(_w)!.TryGet(UnitId, DesignationKind.Target, out _));
    }

    /// <summary>⭐ The unit menu carries the Designate submenu where the unit takes orders.</summary>
    [Fact]
    public void CE2149_TheUnitMenu_OffersDesignate()
    {
        var (_, _) = Live();
        var menu = ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit);
        Assert.Contains("Designate", menu);
        Assert.Contains($"\"id\":{GlobalActionIds.DesignateArea},", menu);
    }

    // ── CE-1059 (P5b, the order form — design §13.12) ───────────────────────────────────────────────────────────────

    private static void DrawFrame(Hrot.Presentation.Orders.OrderForm form)
    {
        using var imgui = new Hrot.Presentation.Tests.ImGuiTestFixture();
        imgui.NewFrame();
        form.Draw();
        imgui.Render();
    }

    /// <summary>⭐ CE-3494 (R-3115; DESIGN_Unit_Intent.md §5 E) — the order form says when the order HOLDS a unit's mission plan: built once when
    /// the form opens, only for a unit a live plan drives (none ⇒ no notice). 🔴 Red-proof: PlanNoticeFor returning null ⇒ the first assertion.</summary>
    [Fact]
    public void CE3494_TheOrderForm_SaysTheOrderHoldsThePlan_OnlyForAPlannedUnit()
    {
        var pick = new FakePick();
        var form = new Hrot.Presentation.Orders.OrderForm(_w, () => pick);
        var info = new OrderInfo("TwoPicks", typeof(TwoPicks), 0, Hrot.Map.Definitions.Behavior.Orders.OrderGesture.None,
            OrderMenu.PickOf(typeof(TwoPicks)).Pick, null, OrderMenu.FieldsOf(typeof(TwoPicks)));
        int[] units = { UnitId };
        OrderDraft Draft() => OrderMenu.Draft(info, units, new OrderContext(EnemyId, null), json => Array.Empty<OrderResult>());

        form.Open(Draft());
        Assert.Null(form.Entries[0].PlanNotice);                                       // no plan: no notice

        _w.RegisterComponent<MissionPlanQueue>();
        _w.AddComponent(_unit, new MissionPlanQueue { TaskCount = 2, CurrentTask = 0 });
        form.Open(Draft());
        Assert.Contains("mission plan", form.Entries[1].PlanNotice);
        DrawFrame(form);                                                               // drawn, nothing thrown
    }

    /// <summary>⭐ Acceptance 1 — an order with two required picks opens the form PREFILLED with the gesture's pick; a form left
    /// incomplete sends nothing; once the second pick lands (a map pick through the form's own scoped broker, drawn by THE params
    /// form) Send goes through the draft, once per unit, carrying both.</summary>
    [Fact]
    public void CE1059_ATwoPickOrder_OpensTheFormPrefilled_SendsOncePerUnit_AndAnIncompleteFormSendsNothing()
    {
        var pick = new FakePick();
        var form = new Hrot.Presentation.Orders.OrderForm(_w, () => pick);
        var info = new OrderInfo("TwoPicks", typeof(TwoPicks), 0, Hrot.Map.Definitions.Behavior.Orders.OrderGesture.None,
            OrderMenu.PickOf(typeof(TwoPicks)).Pick, null, OrderMenu.FieldsOf(typeof(TwoPicks)));
        var sent = new List<(long Unit, string Json)>();
        int[] units = { UnitId, 66 };
        var draft = OrderMenu.Draft(info, units, new OrderContext(EnemyId, null),
            json => units.Select(u => { sent.Add((u, json)); return new OrderResult(OrderRefusal.None, "", "", ""); }).ToArray());
        Assert.Equal(OrderPick.Several, info.Pick);

        form.Open(draft);
        var entry = Assert.Single(form.Entries);
        Assert.Contains($"\"Who\":{EnemyId}", entry.Json().ToJsonString());          // prefilled from the gesture
        Assert.Equal("Where", Assert.Single(entry.Missing).Name);
        Assert.False(entry.Send());                                                    // incomplete: nothing sent
        DrawFrame(form);
        Assert.Empty(sent);

        form.PicksFor(entry).RequestLocationPick("$.Where");                           // the field's Pick Map button
        pick.Location!.SetResult(new GeoPoint(50.5, 14.25, 0));
        DrawFrame(form);                                                               // the params form consumes the pick
        Assert.Empty(entry.Missing);

        Assert.True(entry.Send());
        Assert.Equal(new[] { UnitId, 66L }, sent.Select(x => x.Unit));                 // once per unit
        Assert.All(sent, x => Assert.Contains($"\"Who\":{EnemyId}", x.Json));
        Assert.All(sent, x => Assert.Contains("\"Where\":[14.25,50.5,0]", x.Json));
        DrawFrame(form);
        Assert.Empty(form.Entries);                                                    // every unit accepted: the form closes
    }

    /// <summary>
    /// ⭐ §6n's last blocked item, measured after behaviors' IF-2 (docs/designs/indirect-fire/DESIGN_Indirect_Fire.md §3.7) — the FIRE-MISSION
    /// form: a battery (unit 304, DIS 11.1.225.4) and an SP howitzer (107, 1.1.225.4) are offered Strike in the unit menu and in "Order with
    /// options", and the Strike form carries every fire-mission field (method, rounds, sheaf and its width, control, time on target, danger
    /// close) — the same reflected form every order uses, no Strike-specific screen.
    /// </summary>
    [Fact]
    public void IF2_ABatteryAndAnSpGun_AreOfferedStrike_AndItsFormCarriesTheFireMission()
    {
        Assert.True(OrderMenu.TryGetByName("Strike", out var strike));
        var fields = strike.Fields.Select(f => f.Name).ToArray();
        foreach (var name in new[] { "Location", "Method", "Rounds", "Sheaf", "SheafWidthM", "Control", "ImpactInS", "DangerClose" })
            Assert.Contains(name, fields);

        var (mi, _) = Live();
        mi.OrderForm!.Register();   // "Order with options" is offered where a form is drawn
        foreach (ulong dis in new[] { (11UL << 56) | (1UL << 48) | (225UL << 32) | (4UL << 24), (1UL << 56) | (1UL << 48) | (225UL << 32) | (4UL << 24) })
        {
            _w.SetDisType(_unit, new DISEntityType { Value = dis });
            var menu = ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit);
            Assert.Contains($"\"id\":{strike.ActionId},", menu);
            Assert.Contains($"\"id\":{GlobalActionIds.OrderWithOptionsBase + (strike.ActionId - OrderMenu.ActionBase)},", menu);
        }

        mi.MenuOrders.Selected = () => new[] { _unit };
        Click(mi, GlobalActionIds.OrderWithOptionsBase + (strike.ActionId - OrderMenu.ActionBase));
        var entry = Assert.Single(mi.OrderForm.Entries);
        Assert.Equal("Location", Assert.Single(entry.Missing).Name);   // the point is the one required field; the mission has defaults
        DrawFrame(mi.OrderForm);                                        // the reflected form draws the fire-mission fields
    }

    /// <summary>
    /// ⭐ §6x FX-1 / FX-2 (docs/DESIGN_Map_3D_Mode.md) — the fire mission's aim points: three M109s laid on a parallel sheaf (their replicated
    /// posture AIMED at their own points, as <c>FireAtPoint</c> reports while they wait for the fire time) draw three rings of their round's burst
    /// with a cross each; only the SELECTED gun draws its dashed line; a rifleman aimed at a point (no indirect weapon) and a gun that is only
    /// READY draw nothing; every map host registers the overlay, a replay included.
    /// </summary>
    [Fact]
    public void FX1_EachGunLaidOnAPoint_MarksItsAimPoint_AndOnlyTheSelectedOneDrawsItsLine()
    {
        var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
        _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(tkb);
        _w.RegisterComponent<TkbIdentity>();
        _w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
        Entity Unit(long type, Vector3 at, Fdp.Toolkit.Combat.Components.WeaponPostureKind kind, Vector3 aim)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at });
            _w.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture { Kind = kind, Point = aim });
            return e;
        }
        var guns = new List<Entity>();
        for (int i = 0; i < 3; i++)   // a parallel sheaf: each gun on its own point, 40 m apart across the line of fire
            guns.Add(Unit(Hrot.Map.Common.TkbEntityTypes.Sph_M109, new Vector3(0f, 40f * i, 0f), Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, new Vector3(6000f, 40f * i, 0f)));
        Unit(Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman, new Vector3(50f, 0f, 0f), Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, new Vector3(300f, 0f, 0f));
        Unit(Hrot.Map.Common.TkbEntityTypes.Sph_M109, new Vector3(0f, 200f, 0f), Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready, new Vector3(6000f, 200f, 0f));

        var aims = new List<(Entity Gun, Vector3 Aim, float Radius)>();
        Hrot.Presentation.Orders.FireMissionOverlayGizmo.AimsOf(_w, aims);
        Assert.Equal(guns, aims.Select(a => a.Gun));
        Assert.Equal(new[] { 0f, 40f, 80f }, aims.Select(a => a.Aim.Y));
        Assert.All(aims, a => Assert.True(a.Radius > 5f, "a ring the size of the round's burst"));

        var overlay = new Hrot.Presentation.Orders.FireMissionOverlayGizmo(() => new[] { guns[1] });
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(capacity: 64);
        overlay.UpdateAndDraw(_w, 0f, buffer);
        Assert.Equal((3, 1), (overlay.MarksDrawn, overlay.LinesDrawn));
        int rings = 0, lines = 0;
        foreach (var p in buffer.GetFrame())
        {
            if (p.Shape == Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.Sphere) rings++;
            if (p.Shape == Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.Line) lines++;
        }
        Assert.Equal(3, rings);
        Assert.Equal(3 * 2 + 1, lines);   // a cross per mark, one line to the selected gun's point

        string pack = System.IO.File.ReadAllText(System.IO.Path.Combine(TestRepo.Root, "Hrot/Engine/Hrot.Presentation/ScenarioEditor/Map/MapInteractionPack.cs"));
        int registered = pack.IndexOf("new Hrot.Presentation.Orders.FireMissionOverlayGizmo(", StringComparison.Ordinal);
        Assert.True(registered > 0 && registered < pack.IndexOf("menuOrders.RegisterOn(actions)", StringComparison.Ordinal),
            "registered on every map host, before the orders (a replay draws the marks too)");
    }

    /// <summary>⭐ A4 (R-4162) — a PLAIN order on a selected unit goes to EVERY selected unit ("doesn't matter which one was right clicked"); on a
    /// unit outside the selection, to that unit alone. ⛔ SUPERSEDES O6 (plain menu orders stay one unit). 🔴 Red-proof: <c>Begin</c> back to
    /// <c>new[] { id }</c> ⇒ one order ⇒ red.</summary>
    [Fact]
    public void A4_APlainOrderOnASelectedUnit_GoesToEverySelectedUnit_OutsideTheSelectionToThatUnitAlone()
    {
        var (mi, _) = Live();
        var other = Add(66);
        _w.SetDisType(other, _w.GetDisType(_unit));
        mi.MenuOrders.Selected = () => new[] { _unit, other };
        Click(mi, Id("Hold"));
        _w.Bus.SwapBuffers();
        var orders = _w.Bus.ReadManaged<AssignTacticalIntentEvent>().ToArray();
        Assert.Equal(new[] { _unit, other }, orders.Select(o => o.Entity).OrderBy(e => e.Index));
        Assert.All(orders, o => Assert.Equal("Order.Hold", o.IntentId));

        mi.MenuOrders.Selected = () => new[] { other };                                // the clicked unit is NOT selected
        Click(mi, Id("Hold"));
        _w.Bus.SwapBuffers();
        Assert.Equal(_unit, Assert.Single(_w.Bus.ReadManaged<AssignTacticalIntentEvent>().ToArray()).Entity);
    }

    /// <summary>
    /// ⭐ W-1 / P-8 8d (Mission plan M3 / E2) — the SELECTED unit's plan on the map: a numbered marker at each task's FIRST place field, a task with no
    /// place (<i>Hold</i>) at the previous one's, the route from the unit (solid to task 1, dashed after); the markers coloured by the queue — done
    /// green, running amber, planned grey (which units: the Path family's policy). 🔴 Red-proof:
    /// the Hold-at-previous rule broken (a placeless task at the unit) ⇒ red. ⭐ The ONE drawing of a plan: <c>MissionPresentationGizmo</c> (the Path family).
    /// </summary>
    [Fact]
    public void P8d_TheSelectedUnitsPlan_IsNumberedMarkersAndItsRoute()
    {
        _w.RegisterManagedComponent<ActiveMissionPlan>();
        _w.RegisterComponent<MissionPlanQueue>();
        Assert.True(OrderMenu.TryGetByName("Move", out var move));
        string MoveTo(float x, float y)
        {
            var dto = Activator.CreateInstance(move.Dto)!;
            var field = (System.Reflection.MemberInfo?)move.Dto.GetField("Location") ?? move.Dto.GetProperty("Location")!;
            if (field is System.Reflection.FieldInfo fi) fi.SetValue(dto, new Fdp.Toolkit.Replication.PointLink(new Vector3(x, y, 0)));
            else ((System.Reflection.PropertyInfo)field).SetValue(dto, new Fdp.Toolkit.Replication.PointLink(new Vector3(x, y, 0)));
            return Hrot.Presentation.Behavior.BehaviorParamsForm.ToJson(dto, move.Dto);
        }
        var plan = new DomainMissionPlan();
        plan.Tasks.Add(new DomainMissionTask { TaskId = Guid.NewGuid(), BehaviorName = "Order.Move", BehaviorParams = MoveTo(100, 200) });
        plan.Tasks.Add(new DomainMissionTask { TaskId = Guid.NewGuid(), BehaviorName = "Order.Hold", BehaviorParams = "{}" });
        plan.Tasks.Add(new DomainMissionTask { TaskId = Guid.NewGuid(), BehaviorName = "Order.Move", BehaviorParams = MoveTo(300, 50) });
        _w.SetManagedComponent(_unit, new ActiveMissionPlan { Plan = plan });
        _w.AddComponent(_unit, new MissionPlanQueue { CurrentTask = 1, TaskCount = 3 });

        var gizmo = new Hrot.ScenarioEditor.Gizmos.MissionPresentationGizmo(Fdp.Modules.Geographic.Transforms.UtmTransform.AtOrigin(0, 0, 0));
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(capacity: 64);
        gizmo.Draw(_w, _unit, buffer);
        var frame = buffer.GetFrame().ToArray();
        var markers = frame.Where(p => p.Shape == Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.Sphere).ToArray();
        Assert.Equal(3, markers.Length);
        Assert.Equal(new[] { new Vector3(100, 200, 0), new Vector3(100, 200, 0), new Vector3(300, 50, 0) }, markers.Select(m => m.SphereCenter));   // Hold sits at task 1's place
        var lines = frame.Where(p => p.Shape == Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.Line).ToArray();
        Assert.Equal(2, lines.Length);   // unit → 1 (solid), 1 → 3 (dashed) — Hold adds no zero-length line
    }

    private sealed class FakeMissions : IMissionEditorService
    {
        public Func<MissionPlan?> Snapshot = () => null;
        public long Version = 7;
        public readonly List<(int Net, MissionPlan Plan, long Base)> Commits = new();
        public IReadOnlyList<string> GetAvailableBehaviors(int entityId) => Array.Empty<string>();
        public (MissionPlan? Plan, long Version) GetMissionSnapshot(int entityId) => (Snapshot(), Version);
        public Task<Hrot.UI.Common.Models.MissionCommitResult> CommitMissionAsync(int entityId, MissionPlan plan, long baseVersion)
        { Commits.Add((entityId, plan, baseVersion)); return Task.FromResult(new Hrot.UI.Common.Models.MissionCommitResult(true, baseVersion + 1)); }
        public Task<Hrot.UI.Common.Models.MissionCommitResult> SendControlCommandAsync(int entityId, eMissionCommandType type, Guid taskId)
            => Task.FromResult(new Hrot.UI.Common.Models.MissionCommitResult(true, Version));
    }

    private string MoveTo(float x, float y)
    {
        Assert.True(OrderMenu.TryGetByName("Move", out var move));
        var dto = Activator.CreateInstance(move.Dto)!;
        var field = (System.Reflection.MemberInfo?)move.Dto.GetField("Location") ?? move.Dto.GetProperty("Location")!;
        if (field is System.Reflection.FieldInfo fi) fi.SetValue(dto, new Fdp.Toolkit.Replication.PointLink(new Vector3(x, y, 0)));
        else ((System.Reflection.PropertyInfo)field).SetValue(dto, new Fdp.Toolkit.Replication.PointLink(new Vector3(x, y, 0)));
        return Hrot.Presentation.Behavior.BehaviorParamsForm.ToJson(dto, move.Dto);
    }

    /// <summary>Move (100, 200) · Hold · Move (300, 50) on the unit, and the facade's snapshot of the same plan.</summary>
    private (DomainMissionPlan Plan, FakeMissions Missions) PlanOfThree()
    {
        _w.RegisterManagedComponent<ActiveMissionPlan>();
        var plan = new DomainMissionPlan();
        plan.Tasks.Add(new DomainMissionTask { TaskId = Guid.NewGuid(), BehaviorName = "Order.Move", BehaviorParams = MoveTo(100, 200) });
        plan.Tasks.Add(new DomainMissionTask { TaskId = Guid.NewGuid(), BehaviorName = "Order.Hold", BehaviorParams = "{}" });
        plan.Tasks.Add(new DomainMissionTask { TaskId = Guid.NewGuid(), BehaviorName = "Order.Move", BehaviorParams = MoveTo(300, 50) });
        _w.SetManagedComponent(_unit, new ActiveMissionPlan { Plan = plan });
        var missions = new FakeMissions
        {
            Snapshot = () => new MissionPlan { Tasks = plan.Tasks.Select(t => new MissionTask { TaskId = t.TaskId, BehaviorId = t.BehaviorName, BehaviorParams = t.BehaviorParams }).ToList() },
        };
        return (plan, missions);
    }

    private static Vector3 LocationOf(string json)
    {
        Assert.True(OrderMenu.TryGetByName("Move", out var move));
        var dto = Hrot.Presentation.Behavior.BehaviorParamsForm.Hydrate(move.Dto, json);
        var v = move.Dto.GetField("Location")?.GetValue(dto) ?? move.Dto.GetProperty("Location")!.GetValue(dto);
        return (Vector3)(Fdp.Toolkit.Replication.PointLink)v!;
    }

    /// <summary>
    /// ⭐ W-1 / P-8 8d-2 (📄 docs/UX/DESIGN_Mission_Plan_Editor.md §5.8 E2, §5.12) — <i>Edit plan on the map</i> is offered on a unit WITH a plan
    /// (only); choosing it arms the Plan tool on the map every host builds (the facade from the host's <c>Services</c>, asked at activation), and a host
    /// with no mission facade REPORTS why. 🔴 Red-proof: the pack not forwarding <c>ctx.Services</c> to the tool registrations ⇒ Unserviceable ⇒ red.
    /// </summary>
    [Fact]
    public void P8d2_EditPlanOnTheMap_IsOfferedOnAPlannedUnit_AndArmsThePlanTool()
    {
        _w.RegisterManagedComponent<ActiveMissionPlan>();
        Assert.False(Hrot.Common.Actions.MapMenuActions.ContextFor(_w, _unit).Unit.Plan);
        var (_, missions) = PlanOfThree();
        Assert.True(Hrot.Common.Actions.MapMenuActions.ContextFor(_w, _unit).Unit.Plan);
        Assert.Contains("Edit plan on the map", Hrot.Common.Actions.MapMenuActions.JsonFor(_w, _unit));

        var reasons = new List<string>();
        var bare = MapInteractionPack.Build(new MapInteractionContext { World = _w, ReportUnserviceableTool = reasons.Add });
        bare.Tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.Plan, _unit);
        Assert.False(bare.DataDrivenSystem.HasInjectedGizmo(_unit));
        Assert.Contains(reasons, r => r.Contains("mission editor"));

        var mi = MapInteractionPack.Build(new MapInteractionContext { World = _w, Services = MapServices.Of((Func<object?>)(() => missions)) });
        mi.Tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.Plan, _unit);
        Assert.True(mi.DataDrivenSystem.HasInjectedGizmo(_unit));
        Assert.Equal(Hrot.ScenarioEditor.Tools.ScenarioToolIds.Plan, mi.Tools.ActiveModal?.Id);
    }

    /// <summary>
    /// ⭐ W-1 / P-8 8d-2 — a handle on each task whose place is a POINT, on its marker (the Hold, which sits at the previous place, has none); dragging
    /// task 3's handle rewrites ITS <c>Location</c> and commits the WHOLE plan at the snapshot's version through the facade — task 1 untouched. 🔴 Red-proof:
    /// the commit sent with base version 0 (no precondition, the P-7 7c bug) ⇒ red.
    /// </summary>
    [Fact]
    public void P8d2_DraggingATasksMarker_MovesItsPlace_AndCommitsThePlan()
    {
        var (plan, missions) = PlanOfThree();
        bool removed = false;
        var gizmo = new Hrot.ScenarioEditor.Gizmos.MissionPlanEditGizmo(_w, _unit, UnitId, () => removed = true, missions);
        gizmo.SetFocus(true);
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(capacity: 64);
        gizmo.UpdateAndDraw(_w, 0.016f, buffer);
        var handles = buffer.GetFrame().ToArray().Where(p => p.Shape == Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.Box2D).ToArray();
        Assert.Equal(new[] { (1, 100f, 200f), (3, 300f, 50f) }, handles.Select(h => ((int)h.SubElementId, h.BoxCenterX, h.BoxCenterY)));
        Assert.All(handles, h => Assert.Equal(UnitId, h.BoxAnchorId));

        gizmo.OnInteractionStarted(new Fdp.Toolkit.Diagnostics.Gizmos.GizmoPickToken { SubElementId = 3 }, new Vector3(300, 50, 0));
        gizmo.OnDragUpdate(new Vector3(250, 80, 0));
        gizmo.OnCommit(new Vector3(260, 90, 0));
        var (net, sent, baseVersion) = Assert.Single(missions.Commits);
        Assert.Equal(UnitId, net);
        Assert.Equal(7, baseVersion);
        Assert.Equal(new Vector3(260, 90, 0), LocationOf(sent.Tasks[2].BehaviorParams));
        Assert.Equal(new Vector3(100, 200, 0), LocationOf(sent.Tasks[0].BehaviorParams));
        Assert.Equal(plan.Tasks.Select(t => t.TaskId), sent.Tasks.Select(t => t.TaskId));

        gizmo.OnInteractionStarted(new Fdp.Toolkit.Diagnostics.Gizmos.GizmoPickToken { SubElementId = 2 }, default);   // the Hold: no place to move
        gizmo.OnCommit(new Vector3(1, 1, 0));
        Assert.Single(missions.Commits);
        gizmo.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Right, false, default);
        Assert.True(removed);
    }

    /// <summary>⭐ O5 / O6 / O7 — "Order with options › Move" opens the form for the SELECTION the clicked unit is in; Send publishes
    /// the order once per selected unit through EntityOrders, and the remember tick stores the point as both units' designation.</summary>
    [Fact]
    public void CE1059_OrderWithOptions_OrdersTheSelection_ThroughTheForm_AndRemembersThePoint()
    {
        var (mi, pick) = Live();
        var other = Add(66);
        _w.SetDisType(other, _w.GetDisType(_unit));
        mi.MenuOrders.Selected = () => new[] { _unit, other };
        Assert.NotNull(mi.OrderForm);
        mi.OrderForm!.Register();

        Click(mi, GlobalActionIds.OrderWithOptionsBase + (Id("Move") - OrderMenu.ActionBase));
        var entry = Assert.Single(mi.OrderForm.Entries);
        Assert.Equal(new[] { UnitId, 66 }, entry.Draft.Units);
        Assert.Empty(Published(mi));                                                   // nothing until Send

        mi.OrderForm.PicksFor(entry).RequestLocationPick("$.Location");
        pick.Location!.SetResult(new GeoPoint(50.5, 14.25, 0));   // a geodetic point — behaviors' CE-2176 fix refuses a local [y, x] (|lat| > 90)
        DrawFrame(mi.OrderForm);
        entry.Remember = true;
        Assert.True(entry.Send());

        var orders = Published(mi);
        Assert.Equal(2, orders.Length);
        Assert.All(orders, o => Assert.Equal("Order.Move", o.IntentId));
        Assert.Equal(new[] { _unit, other }, orders.Select(o => o.Entity).OrderBy(e => e.Index));
        foreach (int u in new[] { UnitId, 66L })
            Assert.True(OrderDesignations.Of(_w)!.TryGet(u, DesignationKind.MapPoint, out _), $"unit {u} remembers the point");
    }

    /// <summary>⭐ Acceptance 2 — the menu shows a <c>Several</c> order as <c>Name…</c> and offers "Order with options" ONLY where a form
    /// is registered; a node that never draws a form (headless) shows neither.</summary>
    [Fact]
    public void CE1059_TheMenu_OffersTheForm_OnlyWhereOneIsRegistered()
    {
        var several = new OrderInfo("Escort", typeof(TwoPicks), OrderMenu.ActionBase + 5, Hrot.Map.Definitions.Behavior.Orders.OrderGesture.None,
            OrderPick.Several, null, OrderMenu.FieldsOf(typeof(TwoPicks)));
        Assert.Null(ContextMenuProjectorGizmo.OrderItem(several, degraded: false, form: false));
        var item = ContextMenuProjectorGizmo.OrderItem(several, degraded: false, form: true)!;
        Assert.Equal("Escort…", item.Label);
        Assert.Equal(several.ActionId, item.Id);                                        // its own id ⇒ MenuOrders.Begin ⇒ the form

        var (mi, _) = Live();                                                           // a live map, but nothing drew the form yet
        Assert.DoesNotContain("Order with options", ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit));
        DrawFrame(mi.OrderForm!);                                                       // the host draws it ⇒ registered ⇒ offered
        Assert.True(mi.OrderForm!.IsRegistered);
        var menu = ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit);
        Assert.Contains("Order with options", menu);
        Assert.Contains($"\"id\":{GlobalActionIds.OrderWithOptionsBase + (Id("Move") - OrderMenu.ActionBase)},", menu);
    }

    /// <summary>⭐ U6 / O6 — Designate › Set target on a unit of the selection sets it for EVERY selected unit; the overlay then draws
    /// a dashed target line from each selected unit.</summary>
    [Fact]
    public void CE1059_DesignateOnASelection_SetsEveryUnit_AndTheOverlayDrawsIt()
    {
        var (mi, pick) = Live();
        var other = Add(66);
        mi.MenuOrders.Selected = () => new[] { _unit, other };
        Click(mi, GlobalActionIds.DesignateTarget);
        pick.Enemy!.SetResult((int)EnemyId);
        Published(mi);
        foreach (int u in new[] { UnitId, 66L })
            Assert.True(OrderDesignations.Of(_w)!.TryGet(u, DesignationKind.Target, out _), $"unit {u}");

        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(capacity: 32);
        new Hrot.Presentation.Orders.DesignationOverlayGizmo(() => new[] { _unit, other }).UpdateAndDraw(_w, 0f, buffer);
        int lines = 0;
        foreach (var p in buffer.GetFrame())
            if (p.Shape == Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveShape.Line
                && p.Color.Equals(Hrot.Presentation.Orders.DesignationOverlayGizmo.TargetColor)) lines++;
        Assert.Equal(2, lines);

        var nothing = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer(capacity: 32);
        new Hrot.Presentation.Orders.DesignationOverlayGizmo(() => Array.Empty<Entity>()).UpdateAndDraw(_w, 0f, nothing);
        Assert.Equal(0, nothing.Count);                                                 // only the SELECTION is drawn
    }

    /// <summary>⭐ O3 — the entity LIST answers through the same broker as a map pick: the choice lands as a completed entity pick
    /// for the field's path; the list leaves out the units being ordered.</summary>
    [Fact]
    public void CE1059_TheEntityList_AnswersThroughTheSamePick_AndLeavesOutTheOrderedUnits()
    {
        var broker = new Hrot.Presentation.Facades.MapPickBroker(new FakePick());
        Assert.False(broker.CanListEntities);
        string[]? asked = null;
        broker.EntityList = (presets, chosen) => { asked = presets; chosen(new[] { (int)EnemyId }); return true; };
        Assert.True(broker.CanListEntities);
        var scoped = new Fdp.Presentation.Editing.ScopedMapPickContext(broker, "$.orderForm1");
        Assert.True(scoped.CanListEntities);
        scoped.RequestEntityListPick("$.Who", new[] { "units_ground" });
        Assert.Equal(new[] { "units_ground" }, asked);
        Assert.True(scoped.TryConsumeEntityPick("$.Who", out var picked));
        Assert.Equal(EnemyId, picked.NetworkId);

        var entries = Hrot.Presentation.Orders.EntityListSource.Entries(_w, null, exclude: new[] { UnitId });
        Assert.Contains(entries, e => e.Tag is int id && id == EnemyId);
        Assert.DoesNotContain(entries, e => e.Tag is int id && id == UnitId);
    }

    /// <summary>⭐ DAR F7 (D-E, <c>DESIGN_Replay_Time_Axis_And_Review.md</c> §12j row 41) — a map built LIVE hides its order items (and their
    /// key shortcuts, which read the same menu) for as long as its world shows a recording, then offers them again. ⛔ The build-time
    /// predicate this replaces left the editor and CGF offering orders in a review: they build their map before any review starts.</summary>
    [Fact]
    public void DARF7_ALiveMap_HidesItsOrders_WhileItShowsARecording_AndOffersThemAgainAfter()
    {
        var (live, _) = Live();
        Assert.Contains("\"Move\"", ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit));

        Fdp.Toolkit.Replay.ReplayState.Enter(_w);   // a review or a replay starts on this world (R-3064)
        var inReview = ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit);
        Assert.DoesNotContain("\"Move\"", inReview);
        Assert.DoesNotContain($"\"id\":{GlobalActionIds.Possess},", inReview);
        Assert.DoesNotContain("Designate", inReview);

        Fdp.Toolkit.Replay.ReplayState.Leave(_w);   // back to live
        Assert.Contains("\"Move\"", ContextMenuProjectorGizmo.MenuJsonFor(_w, _unit));
        Assert.Contains(live.MenuOrders, live.InteractionSystems);
    }

    /// <summary>⭐ DAR F7 — Add Entity greys out while the map shows a recording, and gives the host's own reason back after.</summary>
    [Fact]
    public void DARF7_AddEntity_IsSuspended_WhileARecordingIsShown()
    {
        string? hostReason = null;
        var mi = MapInteractionPack.Build(new MapInteractionContext
        {
            World = _w,
            EntityAuthoring = new Hrot.UI.Common.AddEntity.EntityAuthoringInputs(() => null, () => null)
            {
                SuspendedReason = () => hostReason,
            },
        });
        var add = mi.EntityAuthoring!.AddEntity;
        Assert.Null(add.SuspendedReason);

        Fdp.Toolkit.Replay.ReplayState.Enter(_w);
        Assert.Equal("a recording is shown", add.SuspendedReason);

        Fdp.Toolkit.Replay.ReplayState.Leave(_w);
        hostReason = "loading";
        Assert.Equal("loading", add.SuspendedReason);
    }

    /// <summary>
    /// ⭐ <c>CE-6591</c> (docs/DESIGN_Terrain_Editor_UX.md §5a TE-20 ②) — a placed POINT earthwork's map menu offers <i>Rotate</i> and <i>Delete</i> and no <i>Edit Shape</i>; a line earthwork (a ditch)
    /// keeps <i>Edit Shape</i> and gets no <i>Rotate</i> (lines turn by their points, TE-15). 🔴 Red-proof (compiles): Rotate's Offer back to Unit-only (the Area target dropped) ⇒ the bunker row goes red.
    /// </summary>
    [Fact]
    public void CE6591_APointEarthwork_IsOfferedRotateAndDelete_NotEditShape_ALineTheOtherWay()
    {
        _w.RegisterComponent<Fdp.Toolkit.Terrain.TerrainFeature>();
        _w.RegisterManagedComponent<Hrot.Map.Common.Components.EditablePolyline>();
        Entity Feature(int id, string template, params Vector2[] pts)
        {
            var e = Add(id);
            _w.AddComponent(e, new Fdp.Toolkit.Terrain.TerrainFeature { Kind = Fdp.Toolkit.Terrain.TerrainFeature.Ground, Template = new FixedString32(template) });
            _w.SetManagedComponent(e, new Hrot.Map.Common.Components.EditablePolyline { Points = pts });
            return e;
        }
        var bunker = Feature(301, "bunker", Vector2.Zero);
        var ditch = Feature(302, "ditch", new Vector2(-10, 0), new Vector2(10, 0));
        string Item(int id) => $"\"id\":{id},";
        Assert.DoesNotContain(Item(GlobalActionIds.Rotate), ContextMenuProjectorGizmo.MenuJsonFor(_w, bunker));   // the Terrain toolbar closed: placed terrain offers nothing (R-5036)
        Fdp.Toolkit.Terrain.TerrainLock.SetOpen(_w, true);
        var b = ContextMenuProjectorGizmo.MenuJsonFor(_w, bunker);
        Assert.Contains(Item(GlobalActionIds.Rotate), b);
        Assert.Contains(Item(GlobalActionIds.Delete), b);
        Assert.DoesNotContain(Item(GlobalActionIds.EditOverlay), b);
        Assert.DoesNotContain(Item(GlobalActionIds.AddRuleForArea), b);   // no area to enter
        var d = ContextMenuProjectorGizmo.MenuJsonFor(_w, ditch);
        Assert.Contains(Item(GlobalActionIds.EditOverlay), d);
        Assert.DoesNotContain(Item(GlobalActionIds.Rotate), d);
        Assert.Contains(Item(GlobalActionIds.Delete), d);
    }
}
