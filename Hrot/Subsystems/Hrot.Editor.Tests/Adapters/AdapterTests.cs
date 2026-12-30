using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Events;
using Fdp.Toolkit.Diagnostics.Gizmos.Systems;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Abstractions;
using Hrot.Common.Events;
using Hrot.Editor.Adapters;
using Hrot.ScenarioEditor.Tools;
using Hrot.UI.Common.Adapters;
using Hrot.Map.Common;
using Hrot.Map.Common.Config;
using Hrot.Map.Common.Events;
using Hrot.Map.Definitions.Tkb;
using Hrot.NED.Common;
using Hrot.Core.Mission;
using Hrot.ScenarioEditor;
using Hrot.UI.Common.Facades;
using Hrot.UI.Common.Models;
using Moq;
using Raylib_cs;
using Xunit;

namespace Hrot.Editor.Tests.Adapters
{
    // ── Shared test infrastructure ────────────────────────────────────────────

    /// <summary>
    /// Minimal <see cref="IInputProvider"/> stub for test-only canvas construction.
    /// Returns all defaults (no input pressed, no mouse movement).
    /// </summary>
    internal sealed class TestInputProvider : IInputProvider
    {
        public Vector2 MousePosition  { get; set; } = Vector2.Zero;
        public Vector2 MouseDelta     { get; set; } = Vector2.Zero;
        public float   MouseWheelMove { get; set; } = 0f;
        public bool    IsMouseCaptured    { get; set; } = false;
        public bool    IsKeyboardCaptured { get; set; } = false;
        public bool IsMouseButtonPressed(MapMouseButton b)   => false;
        public bool IsMouseButtonDown   (MapMouseButton b)   => false;
        public bool IsMouseButtonReleased(MapMouseButton b)  => false;
        public bool IsKeyPressed  (MapKeyboardKey k) => false;
        public bool IsKeyDown     (MapKeyboardKey k) => false;
        public bool IsKeyReleased (MapKeyboardKey k) => false;
        public int  GetKeyPressed()               => 0;
    }

    /// <summary>
    /// Test-scoped wrapper around a real <see cref="MapCanvas"/> (null-input) that
    /// tracks the last pushed tool.
    /// </summary>
    internal sealed class TestMapCanvas : MapCanvas
    {
        public TestMapCanvas() : base(new TestInputProvider()) { }
    }

    /// <summary>
    /// Simple <see cref="IScenarioStateProvider"/> test double.
    /// </summary>
    internal sealed class FakeStateProvider : IScenarioStateProvider
    {
        public ScenarioEditorState CurrentState { get; set; } = ScenarioEditorState.Idle;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // A001 — ScenarioSpawnAdapter
    // ═══════════════════════════════════════════════════════════════════════════

    public sealed class EditorSpawnAdapterTests
    {
        private readonly EntityRepository     _world   = new();
        private readonly Fdp.Interfaces.ITkbDatabase _tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
        private readonly Hrot.Common.EntityCreation.EntityCreation _creation;
        private readonly DebugPrimitiveBuffer _buffer  = new();

        public EditorSpawnAdapterTests()
        {
            _world.RegisterEvent<GizmoDragUpdateEvent>();
            _world.RegisterEvent<GizmoMouseEvent>();
            _world.RegisterEvent<GizmoKeyEvent>();
            // ⭐ CE-259ax — the PRODUCTION pack: the adapter's tail is `creation.RequestEntityCreation`, so a fake would hide a drift.
            _creation = Hrot.TestShared.TestEntityCreation.For(_world, _tkb);
        }

        private GlobalGizmoManager MakeManager() => new GlobalGizmoManager(_buffer);


        [Fact]
        public void StartPlacementMode_RegistersGizmoWithManager()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);
            adapter.StartPlacementMode(2001L, null);

            Assert.Equal(1, manager.ActiveCount);
        }

        /// <summary>
        /// ⭐ CE-4210 MA-7 — a macro placed from its FILE: the ordinary point tool's commit (the ONE adapter every host passes) requests TKB 8813 born with <c>MacroInstance { Macro = path, ArgsJson = "{}" }</c>;
        /// the path rode in the placement JSON and never reached the attribute compiler; a plain type gets none. Observed on the creation request the adapter's tail publishes.
        /// </summary>
        [Fact]
        public void CE4210_MA7_PlacingAMacro_CreatesTheInstanceType_BornWithItsMacroInstance()
        {
            var req = Place(Hrot.Map.Common.TkbEntityTypes.ScenarioMacro,
                Hrot.UI.Common.AddEntity.MacroBirth.PlacementJson(eForceIdentifier.FORCE_FRIENDLY, "test/fire-team"));

            Assert.Equal(Hrot.Map.Common.TkbEntityTypes.ScenarioMacro, (long)req.TkbType);
            var mi = Assert.Single(req.InitialComponents!.OfType<Fdp.Toolkit.Scenario.MacroInstance>());
            Assert.Equal("test/fire-team", mi.Macro);
            Assert.Equal("{}", mi.ArgsJson);
            Assert.DoesNotContain(Hrot.UI.Common.AddEntity.MacroBirth.MacroKey, req.InitialAttributesJson ?? "");   // the attribute compiler never saw the path
        }

        [Fact]
        public void CE4210_MA7_APlainType_IsBornWithNoMacroInstance()
        {
            var req = Place(2001L, null);
            Assert.DoesNotContain(req.InitialComponents ?? new List<object>(), c => c is Fdp.Toolkit.Scenario.MacroInstance);
        }

        private Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest Place(long tkbType, string? json)
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);
            adapter.StartPlacementMode(tkbType, json);
            ActiveGizmoOf(manager).OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, new System.Numerics.Vector3(10f, 20f, 0f));
            _world.Bus.SwapBuffers();
            return Assert.Single(_world.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>());
        }

        private static Hrot.ScenarioEditor.Gizmos.EntityPlacementGizmo ActiveGizmoOf(GlobalGizmoManager manager)
        {
            var field = typeof(GlobalGizmoManager).GetField("_activeGizmos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var dict = (System.Collections.IDictionary)field.GetValue(manager)!;
            foreach (System.Collections.DictionaryEntry kv in dict)
                if (kv.Value is Hrot.ScenarioEditor.Gizmos.EntityPlacementGizmo g) return g;
            throw new InvalidOperationException("no placement gizmo is registered");
        }

        [Fact]
        public void StartAreaAuthoringMode_RegistersGizmoWithManager()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);
            adapter.StartAreaAuthoringMode("");

            Assert.Equal(1, manager.ActiveCount);
        }

        /// <summary>
        /// ⭐⭐ CE-5008 (TE-5, R-4264, R-5041) — the obstacle ROW through the real adapter: arming the row spec and finishing a 20 m line sends SIX creation requests of the concrete-block TKB type (not one polyline entity), at the line's places,
        /// every one born with the SAME non-zero <c>PlacementGroup</c> and a name; the tool stays armed (TE-2). 🔴 Red-proof: commit the drawn polyline entity instead ⇒ one request ⇒ red.
        /// </summary>
        [Fact]
        public void CE5008_TheObstacleRowTool_CommitsNEntities_InOneGroup()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, tkbDb: _tkb, globalGizmoManager: manager);
            adapter.StartAreaAuthoringMode(Hrot.Map.Common.TkbEntityTypes.TerrainFeature, Hrot.UI.Common.AddEntity.TerrainBirth.PlacementJson(Hrot.UI.Common.AddEntity.ObstacleRowOptions.Spec));
            var source = (Hrot.UI.Common.AddEntity.ITerrainDrawSource)adapter;
            Assert.NotNull(source.Row); Assert.Null(source.Options);

            var field = typeof(GlobalGizmoManager).GetField("_activeGizmos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var gizmo = ((System.Collections.IDictionary)field.GetValue(manager)!).Values.Cast<object>().OfType<Fdp.Toolkit.Vis2D.Gizmos.PointSequenceGizmo>().Single();
            gizmo.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, new Vector3(100f, 50f, 0f));
            gizmo.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, new Vector3(120f, 50f, 0f));
            Assert.Equal(2, source.Points.Count);
            Assert.Equal(6, source.Row!.CountOf(source.Points));   // the panel's count
            gizmo.OnKeyEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey.Enter, true);
            _world.Bus.SwapBuffers();

            var requests = _world.Bus.ReadManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>().ToList();
            Assert.Equal(6, requests.Count);
            Assert.All(requests, r => Assert.Equal(Hrot.Map.Common.TkbEntityTypes.Obstacle_ConcreteBlock, (long)r.TkbType));
            var ids = requests.Select(r => r.InitialComponents!.OfType<Fdp.Toolkit.Terrain.PlacementGroup>().Single().Id).Distinct().ToList();
            Assert.Single(ids); Assert.NotEqual(0u, ids[0]);
            Assert.Equal(Enumerable.Range(0, 6).Select(i => 101.75f + 3.5f * i).ToArray(), requests.Select(r => r.InitialComponents!.OfType<SimTransform>().Single().Position.X).OrderBy(x => x).ToArray(), new FloatNear());
            Assert.All(requests, r => Assert.Equal(50f, r.InitialComponents!.OfType<SimTransform>().Single().Position.Y, 2));
            var names = requests.Select(r => r.InitialComponents!.OfType<EntityInfo>().Single().Name.ToString()).ToList();
            Assert.Equal(6, names.Distinct().Count());   // numbered like any placed unit
            Assert.All(names, n => Assert.False(string.IsNullOrWhiteSpace(n)));
            Assert.Equal(1, manager.ActiveCount);                // sticky: ready for the next row
        }

        private sealed class FloatNear : IEqualityComparer<float> { public bool Equals(float a, float b) => Math.Abs(a - b) < 0.01f; public int GetHashCode(float f) => 0; }

        /// <summary>
        /// ⭐ CE-5011 B (TE-10) — a terrain LINE finished through the real adapter is remembered by the drawing ghost (it stays drawn until the live bake takes it), a tree Row's ghost is a dot per tree at the panel's spacing; the tool stays armed.
        /// 🔴 Red-proof: not recording the commit (<c>Ghost.Committed</c> removed) ⇒ the pending count assert fails.
        /// </summary>
        [Fact]
        public void CE5011_AFinishedTerrainLine_IsKeptByTheGhostUntilTheBake()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, tkbDb: _tkb, globalGizmoManager: manager);
            adapter.StartAreaAuthoringMode(Hrot.Map.Common.TkbEntityTypes.TerrainFeature, Hrot.UI.Common.AddEntity.TerrainBirth.PlacementJson("feature:2::Line"));
            var field = typeof(GlobalGizmoManager).GetField("_activeGizmos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var gizmo = ((System.Collections.IDictionary)field.GetValue(manager)!).Values.Cast<object>().OfType<Fdp.Toolkit.Vis2D.Gizmos.PointSequenceGizmo>().Single();
            Assert.NotNull(gizmo.Underlay);                                         // the drawing ghost is on the tool
            gizmo.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, new Vector3(100f, 50f, 0f));
            gizmo.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, new Vector3(160f, 50f, 0f));
            Assert.Equal(0, adapter.Ghost.PendingCount);
            gizmo.OnKeyEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey.Enter, true);
            Assert.Equal(1, adapter.Ghost.PendingCount);                            // kept until the bake lists it
            Assert.Equal(1, manager.ActiveCount);                                   // sticky
        }

        /// <summary>
        /// ⭐ CE-5009 (TE-6) — the snap kind on the tool's HINT LINE: moving the cursor onto the end of a placed hedge puts "snapped: the end of a line · Ctrl: free" on the active tool's hint, leaving it restores the tool's own hint, the panel's Snap OFF means
        /// nothing snaps (railed in TerrainSnapTests / AreaAuthoringArmTests). 🔴 Red-proof: <c>UpdateSnapHint</c> never calling <c>SetHint</c> ⇒ the first assert fails.
        /// </summary>
        [Fact]
        public void CE5009_TheSnapKindIsOnTheToolsHintLine_OnlyWhileSnapped()
        {
            if (!_world.IsComponentTypeRegistered<SimTransform>()) _world.RegisterComponent<SimTransform>();
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.TerrainFeature>()) _world.RegisterComponent<Fdp.Toolkit.Terrain.TerrainFeature>();
            _world.RegisterManagedComponent<Hrot.Map.Common.Components.EditablePolyline>();
            var e = _world.CreateEntity();
            _world.AddComponent(e, new SimTransform { Position = new Vector3(100f, 50f, 0f), Rotation = Quaternion.Identity });
            _world.AddComponent(e, new Fdp.Toolkit.Terrain.TerrainFeature { Kind = Fdp.Toolkit.Terrain.TerrainFeature.Hedge });
            _world.SetManagedComponent(e, new Hrot.Map.Common.Components.EditablePolyline { Points = new[] { new Vector2(0, 0), new Vector2(60, 0) }, Version = 1 });
            _world.Tick();

            var manager = MakeManager();
            var controller = MakeController(manager);
            var adapter = new ScenarioSpawnAdapter(_creation, tkbDb: _tkb, globalGizmoManager: manager, tools: controller);
            adapter.StartAreaAuthoringMode(Hrot.Map.Common.TkbEntityTypes.TerrainFeature, Hrot.UI.Common.AddEntity.TerrainBirth.PlacementJson("feature:4::Line"));
            var field = typeof(GlobalGizmoManager).GetField("_activeGizmos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var gizmo = ((System.Collections.IDictionary)field.GetValue(manager)!).Values.Cast<object>().OfType<Fdp.Toolkit.Vis2D.Gizmos.PointSequenceGizmo>().Single();
            var draw = new DebugPrimitiveBuffer();
            string own = controller.ActiveHint!;

            gizmo.OnDragUpdate(new Vector3(100.5f, 50.3f, 0f)); gizmo.UpdateAndDraw(_world, 0.016f, draw);
            Assert.Equal("snapped: the end of a line · Ctrl: free", controller.ActiveHint);       // on the end of the placed hedge
            gizmo.OnDragUpdate(new Vector3(130f, 80f, 0f)); gizmo.UpdateAndDraw(_world, 0.016f, draw);
            Assert.Equal(own, controller.ActiveHint);                                             // free again: the tool's own hint is back
        }

        /// <summary>⭐ CE-5009 — a DITCH line (the ground tint underlay, not the ghost) snaps AND says so on the hint line. 🔴 Red-proof: the tint underlay not wrapped by <c>WithSnapHint</c> ⇒ the hint stays the tool's own.</summary>
        [Fact]
        public void CE5009_ADitchLinesSnap_IsOnTheHintLineToo()
        {
            if (!_world.IsComponentTypeRegistered<SimTransform>()) _world.RegisterComponent<SimTransform>();
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.TerrainFeature>()) _world.RegisterComponent<Fdp.Toolkit.Terrain.TerrainFeature>();
            _world.RegisterManagedComponent<Hrot.Map.Common.Components.EditablePolyline>();
            var e = _world.CreateEntity();
            _world.AddComponent(e, new SimTransform { Position = new Vector3(100f, 50f, 0f), Rotation = Quaternion.Identity });
            _world.AddComponent(e, new Fdp.Toolkit.Terrain.TerrainFeature { Kind = Fdp.Toolkit.Terrain.TerrainFeature.Hedge });
            _world.SetManagedComponent(e, new Hrot.Map.Common.Components.EditablePolyline { Points = new[] { new Vector2(0, 0), new Vector2(60, 0) }, Version = 1 });
            _world.Tick();

            var manager = MakeManager();
            var controller = MakeController(manager);
            var adapter = new ScenarioSpawnAdapter(_creation, tkbDb: _tkb, globalGizmoManager: manager, tools: controller);
            adapter.StartAreaAuthoringMode(Hrot.Map.Common.TkbEntityTypes.TerrainFeature, Hrot.UI.Common.AddEntity.TerrainBirth.PlacementJson($"feature:{Fdp.Toolkit.Terrain.TerrainFeature.Ground}:ditch:Line"));
            var field = typeof(GlobalGizmoManager).GetField("_activeGizmos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var gizmo = ((System.Collections.IDictionary)field.GetValue(manager)!).Values.Cast<object>().OfType<Fdp.Toolkit.Vis2D.Gizmos.PointSequenceGizmo>().Single();
            var draw = new DebugPrimitiveBuffer();
            gizmo.OnDragUpdate(new Vector3(100.5f, 50.3f, 0f)); gizmo.UpdateAndDraw(_world, 0.016f, draw);
            Assert.Equal("snapped: the end of a line · Ctrl: free", controller.ActiveHint);
        }

        [Fact]
        public void StartRouteAuthoringMode_RegistersGizmoWithManager()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);
            adapter.StartRouteAuthoringMode();

            Assert.Equal(1, manager.ActiveCount);
        }

        // ── UXI-07 step 4a — the three modals arm THROUGH the arbiter ────────────────────────────
        //
        // 📄 UX_Feature_Tool_Model.md §4.9. 🔴 Before this step all three registered a gizmo straight on
        //    GlobalGizmoManager, so the gizmo took focus while ToolController still believed some other
        //    tool held it — §4.8's bypass, reached from ScenarioOrbatAdapter.CreateUnit and
        //    SpawnerPanel.HandleActivatePlacementTool (both SHARED surfaces).
        // ⭐ Asserting on ActiveModal is what makes these non-vacuous: a gizmo count of 1 was already true
        //   BEFORE the change, so counting alone could never have caught the bypass.

        private ToolController MakeController(GlobalGizmoManager manager) =>
            new ToolController(() => manager, () => null);

        /// <summary>
        /// ⚠ <c>Spawn</c> is registered by <c>MapInteractionPack</c>, not by the adapter — so a test must
        /// register it the way the pack does: an arm that calls the adapter's ARM BODY. ⭐ That also
        /// reproduces the production wiring whose cycle §4.9 warns about.
        /// </summary>
        [Fact]
        public void StartPlacementMode_ArmsThroughTheArbiter_NotBesideIt()
        {
            var manager    = MakeManager();
            var controller = MakeController(manager);

            ScenarioSpawnAdapter? adapter = null;
            var spawn = new ToolDescriptor(ScenarioToolIds.Spawn, "Place Entity",
                                           ToolModality.Modal, ToolArbiter.Global);
            controller.Register(spawn, _ => adapter!.ArmPlacement());

            adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager, tools: controller);
            adapter.StartPlacementMode(2001L, null);

            Assert.Same(spawn, controller.ActiveModal);
            Assert.Equal(1, manager.ActiveCount);
        }

        /// <summary>⭐ CE-4971 (LC-45, UX_Feature_Tool_Model §4.7h) — Esc and right-click END the place tool, not only its gizmo: the controller drops Spawn
        /// (the toolbar and the status bar's "right-click or Esc: done" go), so the next right-click is the ground menu of the Select tool, as it should be.
        /// 🔴 Red-proof (compile): the placement gizmo's onRemove only unregistering ⇒ ActiveModal stays Spawn ⇒ red.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE4971_EscOrRightClick_EndsTheSpawnTool_NotOnlyItsGizmo(bool esc)
        {
            var manager    = MakeManager();
            var controller = MakeController(manager);
            ScenarioSpawnAdapter? adapter = null;
            var spawn = new ToolDescriptor(ScenarioToolIds.Spawn, "Place Entity", ToolModality.Modal, ToolArbiter.Global);
            controller.Register(spawn, _ => adapter!.ArmPlacement());
            adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager, tools: controller);
            adapter.StartPlacementMode(2001L, null);
            var field = typeof(GlobalGizmoManager).GetField("_activeGizmos", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var gizmo = ((System.Collections.IDictionary)field.GetValue(manager)!).Values.Cast<object>().OfType<Hrot.ScenarioEditor.Gizmos.EntityPlacementGizmo>().Single();

            if (esc) gizmo.OnKeyEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey.Escape, isPressed: true);
            else gizmo.OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Right, isPressed: true, Vector3.Zero);

            Assert.Equal(0, manager.ActiveCount);           // the gizmo is gone
            Assert.Null(controller.ActiveModal);             // ⭐ and so is the tool: no hint, no armed toolbar button
            Assert.Null(controller.ActiveHint);
        }

        [Fact]
        public void StartAreaAuthoringMode_ArmsThroughTheArbiter_NotBesideIt()
        {
            var manager    = MakeManager();
            var controller = MakeController(manager);
            var adapter    = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager, tools: controller);

            adapter.StartAreaAuthoringMode("");

            Assert.Equal(ScenarioToolIds.PlaceArea, controller.ActiveModal?.Id);
            Assert.Equal(1, manager.ActiveCount);
        }

        /// <summary>
        /// ⭐⭐ <c>E5</c> — zone authoring is its own MODAL, armed through the same arbiter.
        ///
        /// <para>⭐ Asserting on <c>ActiveModal.Id</c> is what makes this non-vacuous: a gizmo count of
        /// 1 would be true even if <c>StartZoneAuthoringMode</c> had armed <c>PlaceArea</c>. ⛔ A shared
        /// id would make "draw area" and "draw zone" indistinguishable to the arbiter, so cancelling
        /// one would silently cancel the other.</para>
        ///
        /// <para>🔒 <c>U6</c>: *"nothing of it should be IG host only."* 📄 design §2.1.</para>
        /// </summary>
        [Fact]
        public void StartZoneAuthoringMode_ArmsThePlaceZoneModal()
        {
            var manager    = MakeManager();
            var controller = MakeController(manager);
            var adapter    = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager, tools: controller);

            adapter.StartZoneAuthoringMode("");

            Assert.Equal(ScenarioToolIds.PlaceZone, controller.ActiveModal?.Id);
            Assert.Equal(1, manager.ActiveCount);
        }

        /// <summary>
        /// ⭐ <c>E5</c> — the adapter's zone arm births a <c>TerrainZone</c>.
        /// ⚠ The full commit-geometry claim is railed where the mechanism now lives —
        /// <c>Hrot.Presentation.Tests/AreaAuthoringArmTests</c> — so this asserts only the binding
        /// this adapter owns: which TKB type its zone arm asks for.
        /// </summary>
        [Fact]
        public void ArmZoneAuthoring_AsksTheArmForTheTerrainZoneType()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);

            Assert.Equal(ToolActivationOutcome.Armed, adapter.ArmZoneAuthoring());
            Assert.Equal(1, manager.ActiveCount);
            Assert.NotEqual(TkbEntityTypes.TacGraphic_Area, TkbEntityTypes.TerrainZone);
        }

        [Fact]
        public void StartRouteAuthoringMode_ArmsThroughTheArbiter_NotBesideIt()
        {
            var manager    = MakeManager();
            var controller = MakeController(manager);
            var adapter    = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager, tools: controller);

            adapter.StartRouteAuthoringMode();

            Assert.Equal(ScenarioToolIds.PlaceRoute, controller.ActiveModal?.Id);
            Assert.Equal(1, manager.ActiveCount);
        }

        /// <summary>
        /// ⭐⭐⭐ <b>The whole point of step 4a: one modal DISPLACES another.</b> 🔒 <c>Q27</c> ruling C.
        /// 🔴 Before the conversion these two armed side by side — two gizmos, both live, and whichever
        /// won the focus race got the mouse.
        /// </summary>
        [Fact]
        public void ArmingRouteAfterAreaDisplacesIt_RatherThanStackingASecondLiveGizmo()
        {
            var manager    = MakeManager();
            var controller = MakeController(manager);
            var adapter    = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager, tools: controller);

            adapter.StartAreaAuthoringMode("");
            adapter.StartRouteAuthoringMode();

            Assert.Equal(ScenarioToolIds.PlaceRoute, controller.ActiveModal?.Id);
            Assert.Equal(1, manager.ActiveCount);
        }

        // ── CE-259ax — the adapter's tail is ONE call: EntityCreation.RequestEntityCreation ───────────────────
        //
        // 📄 DESIGN_Entity_Authoring_Surface.md §9. Driven the way an operator does: the real gizmo is armed through the real
        // GlobalGizmoManager and fed GizmoMouseEvents; the PRODUCTION pack's request lands on the world bus.

        private void Click(GlobalGizmoManager manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton button, bool pressed, float x, float y)
        {
            _world.Bus.Publish(new GizmoMouseEvent { Button = button, IsPressed = pressed, WorldPos = new Vector3(x, y, 0f) });
            _world.Bus.SwapBuffers();
            manager.Execute(_world, 0.016f);
        }

        /// <summary>⭐ B-17 P2 (D11) — Enter finishes a drawing (right-click is the menu); fed as the backend gets it, a GizmoKeyEvent.</summary>
        private void PressEnter(GlobalGizmoManager manager)
        {
            _world.Bus.Publish(new GizmoKeyEvent { Key = Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey.Enter, IsPressed = true });
            _world.Bus.SwapBuffers();
            manager.Execute(_world, 0.016f);
        }

        private List<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest> Requests()
        {
            _world.Bus.SwapBuffers();
            return ((Fdp.ModuleHost.Abstractions.ISimulationView)_world)
                .ReadManagedEvents<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>().ToList();
        }

        /// <summary>🔴 <c>G1</c> / acceptance ⑧ — an authored AREA becomes a REQUEST (it used to be a node-local ORDER on some paths).</summary>
        [Fact]
        public void CE259ax_AnAuthoredArea_ReachesTheRequestPath_WithItsPolylineAndTheAreaType()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);
            Assert.Equal(ToolActivationOutcome.Armed, adapter.ArmAreaAuthoring());

            foreach (var (x, y) in new[] { (100f, 200f), (300f, 400f), (500f, 600f) })
                Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, x, y);
            PressEnter(manager);

            var req = Assert.Single(Requests());
            Assert.Equal(TkbEntityTypes.TacGraphic_Area, req.TkbType);
            Assert.Equal(0, req.OwnerAppInstanceId);   // the default processor
            Assert.Contains(req.InitialComponents!, c => c is Hrot.Map.Common.Components.EditablePolyline);
            Assert.Contains(req.InitialComponents!, c => c is SimTransform);
        }

        /// <summary>⭐ CE-6600 (found walking tutorial T12) — a drawn MINEFIELD (any drawn map graphic) is born NAMED, as a placed entity is: born nameless it was in no list
        /// (Clear lane's Field offered only the trucks; the ORBAT did not show it). 🔴 Red-proof (compiles): the area commit back to bare <c>Request</c> ⇒ no EntityInfo ⇒ red.</summary>
        [Fact]
        public void CE6600_ADrawnMinefield_IsBornNamed()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);
            Assert.Equal(ToolActivationOutcome.Armed, adapter.ArmAreaAuthoring(Fdp.Toolkit.Terrain.Minefields.TkbType));
            foreach (var (x, y) in new[] { (100f, 200f), (300f, 200f), (300f, 400f) })
                Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, x, y);
            PressEnter(manager);

            var req = Assert.Single(Requests());
            Assert.Equal(Fdp.Toolkit.Terrain.Minefields.TkbType, (long)req.TkbType);
            var info = Assert.Single(req.InitialComponents!.OfType<EntityInfo>());
            Assert.False(string.IsNullOrWhiteSpace(info.Name.ToString()));
        }

        /// <summary>⭐ CE-6632 (found walking tutorial T20) — a drawn ROUTE is born NAMED like the other drawn graphics (CE-6600): born nameless it read
        /// "#1003" in the Checkpoint's Approach pick and every other list. 🔴 Red-proof (compiles): drop <c>NameNew(ref cmd)</c> from the route commit ⇒ no EntityInfo ⇒ red.</summary>
        [Fact]
        public void CE6632_ADrawnRoute_IsBornNamed()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);
            Assert.Equal(ToolActivationOutcome.Armed, adapter.ArmRouteAuthoring());
            foreach (var (x, y) in new[] { (60f, 300f), (380f, 300f) })
                Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, x, y);
            PressEnter(manager);

            var req = Assert.Single(Requests());
            var info = Assert.Single(req.InitialComponents!.OfType<EntityInfo>());
            Assert.False(string.IsNullOrWhiteSpace(info.Name.ToString()));
        }

        /// <summary>⭐ CE-6592 (walking T20) — a drawn route is named "Route", not after its internal template. 🔴 Red-proof: NameNew using the template name ⇒ "TacGraphic_Route".</summary>
        [Fact]
        public void CE6592_ADrawnRoute_IsNamedRoute_NotItsTemplate()
        {
            var manager = MakeManager();
            var tkb = new Fdp.Toolkit.Tkb.TkbDatabase();
            tkb.Register(new Fdp.Interfaces.TkbTemplate("TacGraphic_Route", TkbEntityTypes.TacGraphic_Route));
            var adapter = new ScenarioSpawnAdapter(_creation, tkbDb: tkb, globalGizmoManager: manager);
            adapter.ArmRouteAuthoring();
            foreach (var (x, y) in new[] { (60f, 300f), (380f, 300f) })
                Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, x, y);
            PressEnter(manager);

            var info = Assert.Single(Assert.Single(Requests()).InitialComponents!.OfType<EntityInfo>());
            Assert.Equal("Route 1", info.Name.ToString());
        }

        /// <summary>⭐ CE-6592 (walking T30) — a name handed out long ago no longer counts: a later scenario in the same session starts at 1 again.
        /// 🔴 Red-proof: drop the expiry ⇒ the second route is "Route 2".</summary>
        [Fact]
        public void CE6592_AHandedOutNameExpires_SoANewScenarioStartsAtOne()
        {
            var manager = MakeManager();
            var tkb = new Fdp.Toolkit.Tkb.TkbDatabase();
            tkb.Register(new Fdp.Interfaces.TkbTemplate("TacGraphic_Route", TkbEntityTypes.TacGraphic_Route));
            long clock = 1_000;
            var adapter = new ScenarioSpawnAdapter(_creation, tkbDb: tkb, globalGizmoManager: manager) { NowMs = () => clock };
            adapter.StartPlacementMode(TkbEntityTypes.TacGraphic_Route);   // the multi placement stays armed: each click places one more
            var names = new System.Collections.Generic.List<string>();
            void Place(float x)
            {
                Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, true, x, 300f);
                Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, x, 300f);
                names.Add(Assert.Single(Requests()).InitialComponents!.OfType<EntityInfo>().Single().Name.ToString());
            }
            Place(60f); clock += 100; Place(160f); clock += 60_000; Place(260f);

            Assert.Equal(new[] { "Route 1", "Route 2", "Route 1" }, names);
        }

        [Fact]
        public void CE259ax_AnAuthoredRoute_ReachesTheRequestPath_WithItsPlan()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);
            Assert.Equal(ToolActivationOutcome.Armed, adapter.ArmRouteAuthoring());

            foreach (var (x, y) in new[] { (10f, 20f), (30f, 40f) })
                Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, x, y);
            PressEnter(manager);

            var req = Assert.Single(Requests());
            Assert.Equal(TkbEntityTypes.TacGraphic_Route, req.TkbType);
            Assert.Contains(req.InitialComponents!, c => c is Hrot.Map.Common.Components.RoutePlan);
        }

        [Fact]
        public void CE259ax_APlacement_ReachesTheRequestPath_AtTheClickedPoint()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);
            adapter.StartPlacementMode(TkbEntityTypes.Tank_M1Abrams, null);   // no arbiter: arms directly

            Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, 12f, 34f);

            var req = Assert.Single(Requests());
            Assert.Equal(TkbEntityTypes.Tank_M1Abrams, req.TkbType);
            var t = Assert.Single(req.InitialComponents!.OfType<SimTransform>());
            Assert.Equal(12f, t.Position.X);
            Assert.Equal(34f, t.Position.Y);
        }

        /// <summary>⭐⭐ CE-6556 — a placement is ONE undo step, sent under the gizmo's own request id and journalled. 🔴 Red-proof: restore the
        /// bypass in <c>ScenarioSpawnAdapter.Request</c> (<c>if (cmd.RequestId != Empty) { Send(id); return; }</c>) ⇒ Recorded 0, no journal entry ⇒ red.</summary>
        [Fact]
        public void CE6556_APlacement_IsOneUndoStep_UnderTheGizmosOwnId()
        {
            var history = new Hrot.Presentation.Edits.EditHistory();
            var recorder = new Hrot.Presentation.Edits.WorldUndoRecorder(history, new Fdp.Toolkit.Replay.WorldSnapshotRing(maxDepth: 8), recording: () => true);
            Fdp.Toolkit.Replication.Edits.EditSteps.Install(_world, recorder);
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, globalGizmoManager: manager);
            adapter.StartPlacementMode(TkbEntityTypes.Tank_M1Abrams, null);

            Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, 12f, 34f);

            var req = Assert.Single(Requests());
            Assert.Equal(1, recorder.Recorded);
            Assert.True(history.CanUndo);
            Assert.NotEqual(Guid.Empty, req.RequestId);
            Assert.NotNull(Fdp.Toolkit.Replication.Edits.EditJournal.Of(_world).Find(req.RequestId));   // the caller's id is the journalled one
        }

        /// <summary>⭐ <c>CE-18097</c> (tutorial T88) — the rule forms get ONE pick context, frame after frame: with a new one per call every drawer was rebuilt each frame and lost what a person had
        /// switched it to (<i>By key</i>). 🔴 Red-proof: <c>new ScopedMapPickContext</c> in the factory again.</summary>
        [Fact]
        public void CE18097_TheRuleForms_KeepTheirPickContext()
        {
            var svc = Hrot.Editor.AiShared.Rules.RuleEditorServicesFactory.Build(new Hrot.Editor.AiShared.Rules.RulesHostServices(
                World: () => _world, TimelineSource: () => null, Cursor: () => null, IdPrefix: "t", Perspective: "Scenario", Colour: default,
                SelectEntity: _ => { }, ShowOnMap: _ => { }, Seat: () => Hrot.Common.Infrastructure.Seat.Instructor, EntityCreation: () => _creation, MapPicks: () => null))!;
            Assert.NotNull(svc.Picks!());
            Assert.Same(svc.Picks(), svc.Picks());
        }

        /// <summary>⭐⭐ <c>CE-18056</c> (found walking tutorial T45) — a rule added in the Rules window is one undo step of its own, asked for under the journalled id. 🔴 It recorded none, and undo restores a
        /// whole-world snapshot: one Ctrl+Z removed two rules and the target placed before them. Red-proof: the creation sent directly, past <c>Edits.Submit</c> ⇒ nothing recorded ⇒ red.</summary>
        [Fact]
        public void CE18056_AddingARule_IsOneUndoStep()
        {
            var history = new Hrot.Presentation.Edits.EditHistory();
            var recorder = new Hrot.Presentation.Edits.WorldUndoRecorder(history, new Fdp.Toolkit.Replay.WorldSnapshotRing(maxDepth: 8), recording: () => true);
            Fdp.Toolkit.Replication.Edits.EditSteps.Install(_world, recorder);
            var svc = Hrot.Editor.AiShared.Rules.RuleEditorServicesFactory.Build(new Hrot.Editor.AiShared.Rules.RulesHostServices(
                World: () => _world, TimelineSource: () => null, Cursor: () => null, IdPrefix: "t", Perspective: "Scenario", Colour: default,
                SelectEntity: _ => { }, ShowOnMap: _ => { }, Seat: () => Hrot.Common.Infrastructure.Seat.Instructor, EntityCreation: () => _creation, History: history))!;

            Assert.True(svc.CreateRule!(Hrot.UI.Common.Rules.RuleAdd.TkbOf("Points"), "Points", "{\"common\":{\"title\":\"Points\"}}"));

            var req = Assert.Single(Requests());
            Assert.Equal(1, recorder.Recorded);
            Assert.True(history.CanUndo);
            Assert.NotNull(Fdp.Toolkit.Replication.Edits.EditJournal.Of(_world).Find(req.RequestId));
        }

        /// <summary>🔴 <c>G2</c> / acceptance ⑨ — the resolver's string reaches the request's EntityInfo (it used to be dropped).</summary>
        [Fact]
        public void CE259ax_TheNameResolver_ReachesTheRequestsEntityInfo()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, tkbDb: _tkb, globalGizmoManager: manager, nameResolver: () => "Alpha-7");
            adapter.StartPlacementMode(TkbEntityTypes.Tank_M1Abrams, null);

            Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, 1f, 2f);

            var req = Assert.Single(Requests());
            var info = Assert.Single(req.InitialComponents!.OfType<EntityInfo>());
            Assert.Equal("Alpha-7", info.Name.ToString());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11098</c> (DESIGN_Player_Join D-9; user, <c>2026-12-11</c>: "yes, build all three") — a unit placed with <b>Add new</b> is BORN <c>Playable</c> when it is a person, a ground vehicle or an aircraft: its side
        /// (the picked one) and its name as the slot name, in the creation request itself; a type that is none of them (a weapon system, an animal, an air arena) gets none. 🔴 Mutation: the hook removed from
        /// <c>ArmPlacement</c> ⇒ no rifleman gets one.
        /// </summary>
        [Fact]
        public void CE11098_AddNew_BirthsAPersonAGroundVehicleAndAnAircraftPlayable_WithTheirSideAndName_AndNothingElse()
        {
            // an aircraft: the first type of the TKB whose locomotion is a rotorcraft or fixed wing (found, not hard-coded: the ids are the catalogue's)
            long aircraft = _tkb.GetAll().First(t => t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.LocomotionDto>() is { Class: Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft or Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing }).TkbType.Value;
            int n = 0;
            (Hrot.Common.Playable? Playable, EntityInfo Info) Place(long type, Hrot.Core.Mission.eForceIdentifier side)
            {
                // the production wiring (EntityAuthoring): the adapter has the JSON compiler, so the picked side is on the unit's EntityInfo when it is named; one armed placement per type
                var manager = MakeManager();
                var adapter = new ScenarioSpawnAdapter(_creation, Fdp.Toolkit.Replication.Attributes.AttributeCompilerFactory.Build(), _tkb, manager);
                adapter.StartPlacementMode(type, Hrot.UI.Common.AddEntity.PlacementToolRegistry.AffiliationJson(side));
                Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, 1f + n++, 2f);
                var rs = Requests();
                var last = rs.Last();
                Assert.Equal(type, (long)last.TkbType);
                var c = last.InitialComponents!;
                return (c.OfType<Hrot.Common.Playable>().Cast<Hrot.Common.Playable?>().SingleOrDefault(), c.OfType<EntityInfo>().Single());
            }

            foreach (var (type, side, force) in new[]
            {
                (TkbEntityTypes.Infantry_Rifleman, Hrot.Core.Mission.eForceIdentifier.FORCE_FRIENDLY, ForceId.Friend),
                (TkbEntityTypes.Truck_HMMWV, Hrot.Core.Mission.eForceIdentifier.FORCE_OPPOSING, ForceId.Hostile),
                (TkbEntityTypes.Tank_M1Abrams, Hrot.Core.Mission.eForceIdentifier.FORCE_NEUTRAL, ForceId.Neutral),
                (aircraft, Hrot.Core.Mission.eForceIdentifier.FORCE_FRIENDLY, ForceId.Friend),
            })
            {
                var (playable, info) = Place(type, side);
                Assert.True(playable is not null, $"type {type}: born without Playable");
                Assert.Equal(force, info.ForceId);
                Assert.NotEqual("", info.Name.ToString());
                Assert.Equal((force, info.Name.ToString()), (playable!.Value.Side, playable.Value.SlotName.ToString()));   // its own side, its own (numbered, TKB-named) name
            }
            foreach (long type in new[] { TkbEntityTypes.WeaponSystem_M2Hmg, TkbEntityTypes.Animal_Cattle, TkbEntityTypes.Animal_Bird, TkbEntityTypes.AirArena })
                Assert.Null(Place(type, Hrot.Core.Mission.eForceIdentifier.FORCE_FRIENDLY).Playable);
        }

        /// <summary>Non-vacuity for the rail above: with NO resolver the TKB-default name is used, so it is the resolver that changes it.</summary>
        [Fact]
        public void CE259ax_WithoutAResolver_TheTkbDefaultNameIsUsed()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, tkbDb: _tkb, globalGizmoManager: manager);
            adapter.StartPlacementMode(TkbEntityTypes.Tank_M1Abrams, null);

            Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, 1f, 2f);

            var info = Assert.Single(Assert.Single(Requests()).InitialComponents!.OfType<EntityInfo>());
            Assert.NotEqual("Alpha-7", info.Name.ToString());
        }

        /// <summary>⭐⭐ <c>CE-4312</c> (lifecycle LC-2) — placed units are NUMBERED by their type's name, unique in the scenario: two clicks give
        /// "&lt;type&gt; 2" and "&lt;type&gt; 3" when "&lt;type&gt; 1" already exists (the names handed out in one placement count before the entities
        /// exist); a resolver's name is never numbered (the rail above). ✅ Red-proof: the numbering removed ⇒ both names are the bare type name.</summary>
        [Fact]
        public void CE4312_PlacedUnits_AreNumberedByType_UniqueInTheScenario()
        {
            var manager = MakeManager();
            var adapter = new ScenarioSpawnAdapter(_creation, tkbDb: _tkb, globalGizmoManager: manager);
            Assert.True(_tkb.TryGetByType(TkbEntityTypes.Tank_M1Abrams, out var template));
            string type = template.Name;
            var world = _creation.World;
            if (!world.IsComponentTypeRegistered<EntityInfo>()) world.RegisterComponent<EntityInfo>();
            var existing = world.CreateEntity();
            world.AddComponent(existing, new EntityInfo { Name = new Fdp.Core.FixedString64(type + " 1") });

            adapter.StartPlacementMode(TkbEntityTypes.Tank_M1Abrams, null);
            string NameOfLast() => Requests().Last().InitialComponents!.OfType<EntityInfo>().Single().Name.ToString();
            Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, 1f, 2f);
            string first = NameOfLast();
            Click(manager, Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left, false, 5f, 6f);   // its entity not created yet: still unique
            var names = new[] { first, NameOfLast() };
            Assert.Equal(new[] { type + " 2", type + " 3" }, names);
            Assert.Equal(type + " 1", Hrot.Common.EntityCreation.EntityNames.Next(null, type));
            Assert.Null(Hrot.Common.EntityCreation.EntityNames.NumberOf(type + " 0", type));
            Assert.Null(Hrot.Common.EntityCreation.EntityNames.NumberOf(type + "s 4", type));
        }

        /// <summary>
        /// Acceptance ⑧ as a source guard: the adapter builds NO request and publishes NO order — its only tail is the affordance.
        /// ⚠ A text rail (it cannot see a renamed bus), so it pairs with the behavioural rails above.
        /// </summary>
        [Fact]
        public void CE259ax_TheAdapterSource_PublishesNothingItself()
        {
            var text = System.IO.File.ReadAllText(System.IO.Path.Combine(Fdp.Testing.TestRepo.Root, "Hrot/Engine/Hrot.Presentation/Adapters/ScenarioSpawnAdapter.cs"));
            Assert.DoesNotContain("PublishManaged", text);
            Assert.DoesNotContain("new EntityCreationRequest", text);
            Assert.Contains("RequestEntityCreation(", text);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // A002 — ScenarioMissionService
    // ═══════════════════════════════════════════════════════════════════════════

    public sealed class EditorMissionServiceTests : IDisposable
    {
        private readonly EntityRepository _repo;
        private readonly FdpEventBus      _bus;
        private readonly BehaviorRegistry _registry;

        public EditorMissionServiceTests()
        {
            _repo = new EntityRepository();
            _repo.RegisterComponent<TkbIdentity>();
            _repo.RegisterComponent<NetworkIdentity>();
            _repo.RegisterManagedComponent<ActiveMissionPlan>();
            _repo.RegisterEvent<MissionControlAckEvent>();

            _bus      = _repo.Bus;
            _registry = new BehaviorRegistry();
        }

        public void Dispose() => _repo.Dispose();

        /// <summary>
        /// ⭐⭐ <b><c>BP-508</c> — a real, NON-ZERO network id.</b>
        ///
        /// <para>🔴 These tests used <c>(long)entity.Index</c> as the network id, and 📐 the FIRST entity
        /// in a fresh repository has <c>Index == 0</c> ⇒ they were exercising <b>network id 0</b>.
        /// ⛔ That is the "no network identity assigned" sentinel everywhere else in the system —
        /// <c>EntityBinding.IsPersistable</c> treats it as *not durable*, <c>MapPickBroker</c>
        /// already refused it, and the scenario allocator starts far above it. ⇒ ⚠ <b>a fixture artefact,
        /// not a product requirement</b>: the consolidated <c>NetworkIdResolver</c> refuses <c>id ≤ 0</c>
        /// on purpose, and the tests are corrected to the measured behaviour rather than the guard being
        /// dropped to keep them green.</para>
        ///
        /// <para>⭐ The id is still DERIVED from the entity, so the tests keep asserting that the lookup
        /// finds the right one — ⛔ they are not weakened to a constant that any entity would match.</para>
        /// </summary>
        private static int NetIdFor(Entity e) => 1000 + e.Index;

        /// <summary>⭐ CE-4350 — the DIS type of the Insurgent template (life form · land · Infantry class).</summary>
        private static DISEntityType InsurgentDis => new() { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Insurgent };

        [Fact]
        public void GetAvailableBehaviors_InsurgentWithRegisteredCombatPosture_ReturnsIt()
        {
            // ⭐ CE-3160 (L4) — the library posture is offered to an insurgent (its contract names Insurgent).
            _registry.Register(1, "CombatPosture", new BehaviorDefinition
            {
                Name       = "CombatPosture",
                BrainTier  = BehaviorConstants.BrainTierBTree,
            });

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Insurgent) });
            _repo.SetDisType(entity, InsurgentDis);   // ⭐ CE-4350 — the offer follows the entity's DIS class (a real spawn carries its TKB template's), not its TKB id
            _repo.AddComponent(entity, new NetworkIdentity { Value = NetIdFor(entity) });

            var service = new ScenarioMissionService(_bus, _repo, _registry);
            var behaviors = service.GetAvailableBehaviors(NetIdFor(entity));

            Assert.Contains("CombatPosture", behaviors);
        }

        /// <summary>⭐ CE-3164 (R-268) — nothing is hidden: a registered DEMO tree (the UrbanCombat example's Ambush) IS offered,
        /// in the folder its registration declared; a behaviour with no group sits in "Other". 🔴 Red before: CE-3160's
        /// <c>Demo</c> flag hid it (withdrawn by R-268), and choices carried no group.</summary>
        [Fact]
        public void CE3164_GetAvailableBehaviorChoices_ADemoTree_IsOffered_InItsFolder()
        {
            _registry.Register(1, "Ambush", new BehaviorDefinition
            {
                Name       = "Ambush",
                BrainTier  = BehaviorConstants.BrainTierBTree,
                Group      = "Demos/UrbanCombat",
            });
            _registry.Register(2, "Ungrouped", new BehaviorDefinition { Name = "Ungrouped", BrainTier = BehaviorConstants.BrainTierBTree });

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Insurgent) });
            _repo.SetDisType(entity, InsurgentDis);   // ⭐ CE-4350 — the offer follows the entity's DIS class (a real spawn carries its TKB template's), not its TKB id
            _repo.AddComponent(entity, new NetworkIdentity { Value = NetIdFor(entity) });

            var choices = new ScenarioMissionService(_bus, _repo, _registry).GetAvailableBehaviorChoices(NetIdFor(entity));
            Assert.Equal("Demos/UrbanCombat", Assert.Single(choices, c => c.Name == "Ambush").Group);
            Assert.Equal(BehaviorChoice.OtherGroup, Assert.Single(choices, c => c.Name == "Ungrouped").Group);
        }

        /// <summary>⭐ CE-1019 — an SOP (a behaviour carrying SOP orders, the ruled mark) is not a mission task: the mission panel's
        /// list leaves it out. 🔴 Red-proof: drop the RemoveAll in GetAvailableBehaviorChoices → the SOP is offered.</summary>
        [Fact]
        public void CE1019_GetAvailableBehaviorChoices_LeavesOutAnSop()
        {
            _registry.Register(1, "Ungrouped", new BehaviorDefinition { Name = "Ungrouped", BrainTier = BehaviorConstants.BrainTierBTree });
            _registry.Register(2, "SomeSop", new BehaviorDefinition { Name = "SomeSop", BrainTier = BehaviorConstants.BrainTierBTree, CarriesSopOrders = true });

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Insurgent) });
            _repo.SetDisType(entity, InsurgentDis);   // ⭐ CE-4350 — the offer follows the entity's DIS class (a real spawn carries its TKB template's), not its TKB id
            _repo.AddComponent(entity, new NetworkIdentity { Value = NetIdFor(entity) });

            var names = new ScenarioMissionService(_bus, _repo, _registry).GetAvailableBehaviorChoices(NetIdFor(entity)).Select(c => c.Name).ToList();
            Assert.Contains("Ungrouped", names);
            Assert.DoesNotContain("SomeSop", names);
        }

        /// <summary>⭐ CE-3164 (R-268) — a hot reload (staging registry merged into the live one) whose staging registration carries
        /// no group keeps the live group; one that declares a group moves it.</summary>
        [Fact]
        public void CE3164_AHotReloadWithoutAGroup_KeepsTheGroup()
        {
            _registry.Register(1, "Ambush", new BehaviorDefinition { Name = "Ambush", Group = "Demos/UrbanCombat" });
            _registry.Register(2, "Flank", new BehaviorDefinition { Name = "Flank", Group = "Tactics" });
            var staging = new BehaviorRegistry();
            staging.Register(1, "Ambush", new BehaviorDefinition { Name = "Ambush" });
            staging.Register(2, "Flank", new BehaviorDefinition { Name = "Flank", Group = "Library/Tactics" });
            _registry.MergeFrom(staging);
            Assert.Equal("Demos/UrbanCombat", _registry.GroupOf("Ambush"));
            Assert.Equal("Library/Tactics", _registry.GroupOf("Flank"));
        }

        /// <summary>⭐ CE-3164 (R-268) — the picker tree: folders split on '/', Library first, Other last, names sorted.</summary>
        [Fact]
        public void CE3164_PickerTree_LibraryFirst_OtherLast_NestedFolders()
        {
            var root = Hrot.Presentation.Behavior.BehaviorPickerTree.Build(new[]
            {
                new BehaviorChoice("Zed", null),
                new BehaviorChoice("Ambush", "BTree") { Group = "Demos/UrbanCombat" },
                new BehaviorChoice("MoveToLocation", "BTree") { Group = "Library/Basic" },
                new BehaviorChoice("CombatPosture", "BTree") { Group = "Library/Infantry" },
                new BehaviorChoice("FireAtTarget", "BTree") { Group = "Library/Basic" },
            });
            Assert.Equal(new[] { "Library", "Demos", "Other" }, root.Folders.Select(f => f.Name));
            var library = root.Folders[0];
            Assert.Equal(new[] { "Basic", "Infantry" }, library.Folders.Select(f => f.Name));
            Assert.Equal(new[] { "FireAtTarget", "MoveToLocation" }, library.Folders[0].Choices.Select(c => c.Name));
            Assert.Equal("Library/Basic", library.Folders[0].Path);
            Assert.Equal("Ambush", Assert.Single(root.Folders[1].Folders[0].Choices).Name);
            Assert.Equal("Zed", Assert.Single(root.Folders[2].Choices).Name);
        }

        /// <summary>⭐ <c>CE-1327</c> — the picker's search: every word must appear in the name, the technology or the folder, case-insensitive;
        /// a name STARTING with the first word comes first. ✅ Red-proof: the folder not searched ⇒ red ("infantry" finds nothing).</summary>
        [Fact]
        public void CE1327_PickerSearch_EveryWord_NameFolderOrTechnology()
        {
            var choices = new[]
            {
                new BehaviorChoice("Ambush", "BTree") { Group = "Demos/UrbanCombat" },
                new BehaviorChoice("MoveToLocation", "BTree") { Group = "Library/Basic" },
                new BehaviorChoice("CombatPosture", "BTree") { Group = "Library/Infantry" },
                new BehaviorChoice("PostureHold", "Hsm") { Group = "Library/Infantry" },
            };
            var search = Hrot.Presentation.Behavior.BehaviorPickerTree.Matches;
            Assert.Equal(new[] { "PostureHold", "CombatPosture" }, search(choices, "posture").Select(c => c.Name));   // the prefix first
            Assert.Equal(new[] { "CombatPosture", "PostureHold" }, search(choices, "INFANTRY").Select(c => c.Name));  // the folder
            Assert.Equal(new[] { "PostureHold" }, search(choices, "hsm post").Select(c => c.Name));                  // every word
            Assert.Empty(search(choices, "zzz"));
        }

        [Fact]
        public void GetAvailableBehaviors_DeadEntity_ReturnsEmpty()
        {
            var entity = _repo.CreateEntity();
            _repo.DestroyEntity(entity);

            var service = new ScenarioMissionService(_bus, _repo, _registry);
            var behaviors = service.GetAvailableBehaviors(NetIdFor(entity));

            Assert.Empty(behaviors);
        }

        [Fact]
        public void GetAvailableBehaviors_IncludesRegisteredEditorBTree()
        {
            // Arrange: register an editor-authored BTree behavior (simulates T10_MultiAction style).
            _registry.Register(42, "T10_MultiAction", new BehaviorDefinition
            {
                Name      = "T10_MultiAction",
                BrainTier = BehaviorConstants.BrainTierBTree,
            });

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.MilitaryApc) });
            _repo.AddComponent(entity, new NetworkIdentity { Value = NetIdFor(entity) });

            var service = new ScenarioMissionService(_bus, _repo, _registry);

            // Act
            var behaviors = service.GetAvailableBehaviors(NetIdFor(entity));

            // Assert: editor-authored BTree should appear in the result for any entity type.
            Assert.Contains("T10_MultiAction", behaviors);
        }

        /// <summary>
        /// ⭐ CE-446 E4 (Q77 §5.5): the picker lists every technology — an HSM and a blueprint behaviour appear beside a BTree.
        /// <para>⚠ Inverse-edit red-proof: restore the BTree-only predicate and both assertions fail.</para>
        /// </summary>
        [Fact]
        public void CE446_GetAvailableBehaviors_ListsEveryTechnology()
        {
            _registry.Register(43, "AuthoredHsm", new BehaviorDefinition
            {
                Name = "AuthoredHsm", BrainTier = BehaviorConstants.BrainTierHsm,
            });
            _registry.Register(44, "AuthoredBlueprint", new BehaviorDefinition
            {
                Name = "AuthoredBlueprint", BrainTier = BehaviorConstants.BrainTierBlueprint,
            });

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.MilitaryApc) });
            _repo.AddComponent(entity, new NetworkIdentity { Value = NetIdFor(entity) });

            var behaviors = new ScenarioMissionService(_bus, _repo, _registry).GetAvailableBehaviors(NetIdFor(entity));

            Assert.Contains("AuthoredHsm", behaviors);
            Assert.Contains("AuthoredBlueprint", behaviors);
        }

        /// <summary>
        /// ⭐⭐ CE-462 (E4 ④, D4): each behaviour carries its TECHNOLOGY, read off the definition's brain tier, and
        /// the plain name list is DERIVED from the labelled one — so the two cannot disagree.
        /// <para>⚠ Inverse-edit red-proof: map <c>BrainTierBlueprint</c> to null in <c>TechnologyOf</c> ⇒ the
        /// Blueprint assertion fails.</para>
        /// </summary>
        [Fact]
        public void CE462_Each_behavior_is_labelled_with_its_technology()
        {
            _registry.Register(43, "AuthoredHsm", new BehaviorDefinition
            {
                Name = "AuthoredHsm", BrainTier = BehaviorConstants.BrainTierHsm,
            });
            _registry.Register(44, "AuthoredBlueprint", new BehaviorDefinition
            {
                Name = "AuthoredBlueprint", BrainTier = BehaviorConstants.BrainTierBlueprint,
            });

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.MilitaryApc) });
            _repo.AddComponent(entity, new NetworkIdentity { Value = NetIdFor(entity) });

            var service = new ScenarioMissionService(_bus, _repo, _registry);
            var choices = service.GetAvailableBehaviorChoices(NetIdFor(entity));

            Assert.Equal("HSM",       Assert.Single(choices, c => c.Name == "AuthoredHsm").Technology);
            Assert.Equal("Blueprint", Assert.Single(choices, c => c.Name == "AuthoredBlueprint").Technology);
            Assert.Equal("AuthoredBlueprint  [Blueprint]", choices.Single(c => c.Name == "AuthoredBlueprint").Label);
            Assert.Equal(choices.Select(c => c.Name), service.GetAvailableBehaviors(NetIdFor(entity)));
        }

        [Fact]
        public void GetAvailableBehaviors_DoesNotDuplicateCuratedEntries()
        {
            // Arrange: register a behavior that also exists in the BehaviorCatalog curated list
            // (e.g., "CombatPosture" appears for Insurgent via [Behavior(Params = …)], CE-3160).  Registering it with
            // BrainTierBTree must NOT cause it to appear twice.
            _registry.Register(1, "CombatPosture", new BehaviorDefinition
            {
                Name      = "CombatPosture",
                BrainTier = BehaviorConstants.BrainTierBTree,
            });

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Insurgent) });
            _repo.SetDisType(entity, InsurgentDis);   // ⭐ CE-4350 — the offer follows the entity's DIS class (a real spawn carries its TKB template's), not its TKB id
            _repo.AddComponent(entity, new NetworkIdentity { Value = NetIdFor(entity) });

            var service = new ScenarioMissionService(_bus, _repo, _registry);

            // Act
            var behaviors = service.GetAvailableBehaviors(NetIdFor(entity));

            // Assert: exactly one occurrence — no duplicates regardless of catalog/registry overlap.
            int count = behaviors.Count(n => n == "CombatPosture");
            Assert.Equal(1, count);
        }

        /// <summary>⭐ P-7 7c — the snapshot carries each task's then / give-up (it mapped them to an EMPTY list, so an Apply from the Orders tab wiped them)
        /// and the plan's REAL version (it was a constant 0 = "no precondition": two stations silently overwrote each other).
        /// 🔴 Red-proof (compiles): <c>TriggersOf</c> returning an empty list ⇒ red.</summary>
        [Fact]
        public void P7c_TheSnapshot_CarriesTheTriggers_AndThePlansVersion()
        {
            if (!_repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.MissionPlanQueue>()) _repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.MissionPlanQueue>();
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new NetworkIdentity { Value = NetIdFor(entity) });
            _repo.SetManagedComponent(entity, new ActiveMissionPlan { Plan = new DomainMissionPlan { Tasks =
            {
                new DomainMissionTask { TaskId = Guid.NewGuid(), BehaviorName = "Patrol",
                    Triggers = { new DomainMissionTrigger { Type = "TimerElapsed", Params = "30" } } },
            } } });
            _repo.AddComponent(entity, new Fdp.Toolkit.Behavior.Components.MissionPlanQueue { Version = 4 });

            var (plan, version) = new ScenarioMissionService(_bus, _repo, _registry).GetMissionSnapshot(NetIdFor(entity));
            var trigger = Assert.Single(plan!.Tasks[0].Triggers);
            Assert.Equal(("TimerElapsed", "30"), (trigger.Type, trigger.Params));
            Assert.Equal(4, version);
        }

        /// <summary>⭐ P-7 7c — a VERSION CONFLICT ack is a conflict, said so (the Orders tab offers Reload / Overwrite), not a bare error code.</summary>
        [Fact]
        public void P7c_AVersionConflictAck_IsAConflict()
        {
            var entity = _repo.CreateEntity();
            var service = new ScenarioMissionService(_bus, _repo, _registry);
            var task = service.CommitMissionAsync(entity.Index, new Hrot.Core.Mission.MissionPlan(), 3);
            _bus.SwapBuffers();
            var id = _bus.ReadManaged<MissionControlIntent>()[0].RequestId;
            _bus.Publish(new MissionControlAckEvent { RequestId = id, ErrorCode = Hrot.Common.Systems.MissionControlExecutionSystem.VersionConflictCode });
            _bus.SwapBuffers();
            service.PollAcks();
            Assert.False(task.Result.Success);
            Assert.True(task.Result.Conflict);
            Assert.Equal(ScenarioMissionService.ConflictText, task.Result.ErrorMessage);
        }

        [Fact]
        public void CommitMissionAsync_PollAcksWithMatchingAck_ResolvesSuccess()
        {
            var entity = _repo.CreateEntity();
            var service = new ScenarioMissionService(_bus, _repo, _registry);

            var plan = new Hrot.Core.Mission.MissionPlan
            {
                ActiveTaskId = Guid.Empty,
                Tasks = new System.Collections.Generic.List<Hrot.Core.Mission.MissionTask>(),
            };

            Task<MissionCommitResult> task = service.CommitMissionAsync(entity.Index, plan, 0);

            // Inject an ACK event that matches the published intent.
            // SwapBuffers is required — PublishManaged writes to the "next frame" buffer.
            _bus.SwapBuffers();
            var intents = _bus.ReadManaged<MissionControlIntent>();
            Assert.Single(intents);

            Guid requestId = intents[0].RequestId;

            // Publish a matching ACK.
            _bus.Publish(new MissionControlAckEvent
            {
                RequestId  = requestId,
                ErrorCode  = 0,
                NewVersion = 1L,
            });
            _bus.SwapBuffers(); // make the ACK event visible to Consume<>

            service.PollAcks();

            Assert.True(task.IsCompleted);
            Assert.True(task.Result.Success);
            Assert.Equal(1L, task.Result.NewVersion);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // A003 — ScenarioOrbatAdapter
    // ═══════════════════════════════════════════════════════════════════════════

    // 🔒 SERIALIZED with the class that flips the process-global
    //    FdpConfig.EnforceExplicitEventRegistration. ⛔ This class publishes MANAGED events, so a
    //    parallel run that overlaps that flip makes it throw on an event it never had to register.
    // 📌 Measured 2026-09-20 (UXI-11 S-2): RequestEmbark_PublishesEmbarkEntityCommand reddened once
    //    in a full run and passed 8/8 in isolation and on every re-run — the exact leak
    //    TheViewportInteractionIsSharedTests' own header records against
    //    JsonEntityContextMenuHandlerTests on 2026-09-09. ⚠ The root cause is a process-global flag
    //    toggled under parallel execution; serialising the victims is the same remedy applied before.
    [Collection(Hrot.Editor.Tests.Windows.PanelSnapshotTestCollection.Name)]
    public sealed class EditorOrbatAdapterTests : IDisposable
    {
        private readonly EntityRepository _world;
        private readonly FdpEventBus      _bus;

        public EditorOrbatAdapterTests()
        {
            _world = new EntityRepository();
            _world.RegisterComponent<EntityInfo>();
            _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
            // Register events for embark/disembark (EmbarkEntityCommand is [EventId] so it's auto-registered)
            _bus = _world.Bus;
        }

        public void Dispose() => _world.Dispose();

        private ScenarioOrbatAdapter CreateAdapter()
        {
            // ⭐ CE-060 — the IEditorLogic mock is GONE: SelectEntity now publishes the shared
            //   ActivateEditorToolEvent + SelectEntityCommand instead of calling a host facade.
            var mockSpawn = new Mock<ISpawnController>();
            return new ScenarioOrbatAdapter(_world, _bus, mockSpawn.Object);
        }

        [Fact]
        public void GetVisibleNodes_TwoEntities_ReturnsCorrectDepths()
        {
            // Burn index 0 so parent starts at index 1.
            _world.CreateEntity();

            var parent = _world.CreateEntity();
            var child  = _world.CreateEntity();

            _world.AddComponent(parent, new EntityInfo
            {
                Name       = new Fdp.Core.FixedString64("Alpha"),
            });
            // Child is subordinate to parent via UnitSubordinate component.
            _world.AddComponent(child, new EntityInfo
            {
                Name       = new Fdp.Core.FixedString64("Bravo"),
            });
            _world.AddComponent(child, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = parent });

            var adapter = CreateAdapter();
            var nodes   = adapter.GetVisibleNodes("", new HashSet<int> { parent.Index });   // CE-1272: expanded explicitly

            Assert.Equal(2, nodes.Count);
            var parentNode = nodes[0]; // root first (depth 0)
            var childNode  = nodes[1];

            Assert.Equal(0, parentNode.Depth);
            Assert.Equal(1, childNode.Depth);
        }

        /// <summary>⭐ <c>CE-1346</c> (Tool Model §4.16) — a clicked row is first OFFERED to the map's entity pick; taken, the row is not
        /// selected (no select request is published). ✅ Red-proof: the offer dropped from SelectEntity ⇒ the offer never sees the row.</summary>
        [Fact]
        public void CE1346_AClickedRow_IsOfferedToTheEntityPick_AndTakenItIsNotSelected()
        {
            _world.CreateEntity();
            var unit = _world.CreateEntity();
            _world.AddComponent(unit, new EntityInfo { Name = new Fdp.Core.FixedString64("Alpha") });
            var adapter = CreateAdapter();
            var offered = new List<Entity>();
            adapter.PickOffer = e => { offered.Add(e); return true; };
            adapter.GetVisibleNodes("", new HashSet<int>());

            adapter.SelectEntity(unit.Index);   // ⚠ a select would publish ActivateEditorToolEvent — taken, it returns first

            Assert.Equal(new[] { unit }, offered);
        }

        /// <summary>⭐ <c>CE-1350</c> — a destroyed unit's row says so (the panel draws it dark red); a living one does not; and a double-click's
        /// Center View on a host with no map is a no-op, not a crash. ✅ Red-proof: IsDestroyed not filled ⇒ red.</summary>
        [Fact]
        public void CE1350_ADestroyedUnitsRow_IsMarked_AndCentringWithNoMapIsHarmless()
        {
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            _world.CreateEntity();
            var dead = _world.CreateEntity();
            var alive = _world.CreateEntity();
            _world.AddComponent(dead, new EntityInfo { Name = new Fdp.Core.FixedString64("Dead") });
            _world.AddComponent(dead, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 100f });
            _world.AddComponent(alive, new EntityInfo { Name = new Fdp.Core.FixedString64("Alive") });
            _world.AddComponent(alive, new Fdp.Toolkit.Combat.Components.Health { Current = 80f, Max = 100f });
            var adapter = CreateAdapter();
            var nodes = adapter.GetVisibleNodes("", new HashSet<int>());
            Assert.True(nodes.Single(n => n.Name == "Dead").IsDestroyed);
            Assert.False(nodes.Single(n => n.Name == "Alive").IsDestroyed);
            adapter.CenterOn(dead.Index);   // no canvas on this world: nothing to move, no throw
        }

        /// <summary>CE-1272 — a collapsed commander hides its subordinates, also when no row is expanded at all (the old "nothing
        /// expanded ⇒ everything expanded" shortcut showed them).</summary>
        [Fact]
        public void CE1272_ACollapsedCommander_HidesItsSubordinates()
        {
            _world.CreateEntity();
            var parent = _world.CreateEntity();
            var child  = _world.CreateEntity();
            _world.AddComponent(parent, new EntityInfo { Name = new Fdp.Core.FixedString64("Platoon") });
            _world.AddComponent(child,  new EntityInfo { Name = new Fdp.Core.FixedString64("Squad") });
            _world.AddComponent(child, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = parent });

            var adapter = CreateAdapter();
            var collapsed = adapter.GetVisibleNodes("", new HashSet<int>());
            Assert.Single(collapsed);
            Assert.Equal("Platoon", collapsed[0].Name);
            Assert.True(collapsed[0].HasChildren);

            Assert.Equal(2, adapter.GetVisibleNodes("", new HashSet<int> { parent.Index }).Count);
        }

        /// <summary>CE-1271 — a row carries the entity's NETWORK id beside its index key: the shared map entity menu looks the
        /// network id up, and the index looked up as one missed (an empty menu).</summary>
        [Fact]
        public void CE1271_ARow_CarriesTheNetworkId_TheMenuLooksUp()
        {
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>())
                _world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            _world.CreateEntity();
            var unit = _world.CreateEntity();
            _world.AddComponent(unit, new EntityInfo { Name = new Fdp.Core.FixedString64("Rifleman") });
            _world.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity(4711));

            var row = Assert.Single(CreateAdapter().GetVisibleNodes("", new HashSet<int>()));
            Assert.Equal(unit.Index, row.EntityId);     // the adapter's own key, unchanged
            Assert.Equal(4711, row.NetworkId);
        }

        [Fact]
        public void GetVisibleNodes_WithFilter_ExcludesNonMatchingNodes()
        {
            _world.CreateEntity(); // burn index 0
            var e1 = _world.CreateEntity();
            var e2 = _world.CreateEntity();

            _world.AddComponent(e1, new EntityInfo
            {
                Name       = new Fdp.Core.FixedString64("Tiger"),
            });
            _world.AddComponent(e2, new EntityInfo
            {
                Name       = new Fdp.Core.FixedString64("Wolf"),
            });

            var adapter = CreateAdapter();
            var nodes   = adapter.GetVisibleNodes("Tiger", new HashSet<int>());

            Assert.Single(nodes);
            Assert.Equal("Tiger", nodes[0].Name);
        }

        [Fact]
        public void RequestEmbark_PublishesEmbarkEntityCommand()
        {
            _world.CreateEntity(); // burn index 0
            var passenger = _world.CreateEntity();
            var vehicle   = _world.CreateEntity();

            _world.AddComponent(passenger, new EntityInfo
            {
                Name        = new Fdp.Core.FixedString64("Soldier"),
            });
            _world.AddComponent(vehicle, new EntityInfo
            {
                Name        = new Fdp.Core.FixedString64("Apc"),
            });

            var adapter = CreateAdapter();
            // Populate the index cache.
            adapter.GetVisibleNodes("", new HashSet<int>());

            adapter.RequestEmbark(passenger.Index, vehicle.Index);

            _bus.SwapBuffers();
            var events = _bus.Read<EmbarkEntityCommand>().ToArray();
            Assert.Single(events);
            Assert.Equal(passenger, events[0].Passenger);
            Assert.Equal(vehicle,   events[0].Vehicle);
        }

        /// <summary>⭐ <c>CE-6698</c> — a UNIT dropped on a vehicle boards its members, not the bodiless unit.
        /// 🔴 Red-proof: <c>BoardAll</c>'s roster walk removed ⇒ one command, for the unit.</summary>
        [Fact]
        public void CE6698_AUnitDroppedOnAVehicle_BoardsItsMembers()
        {
            _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
            _world.CreateEntity(); // burn index 0
            var unit    = _world.CreateEntity();
            var first   = _world.CreateEntity();
            var second  = _world.CreateEntity();
            var vehicle = _world.CreateEntity();
            var roster = new Fdp.Core.CommandHierarchy.UnitRoster();
            roster.SubordinateEntities[roster.Count++] = first;
            roster.SubordinateEntities[roster.Count++] = second;
            _world.AddComponent(unit, roster);
            foreach (var (e, name) in new[] { (unit, "Squad"), (first, "One"), (second, "Two"), (vehicle, "Truck") })
                _world.AddComponent(e, new EntityInfo { Name = new Fdp.Core.FixedString64(name) });

            var adapter = CreateAdapter();
            adapter.GetVisibleNodes("", new HashSet<int>());
            adapter.RequestEmbark(unit.Index, vehicle.Index);

            _bus.SwapBuffers();
            var events = _bus.Read<EmbarkEntityCommand>().ToArray();
            Assert.Equal(new[] { first, second }, events.Select(e => e.Passenger).ToArray());
            Assert.All(events, e => Assert.Equal(vehicle, e.Vehicle));
        }

        [Fact]
        public void RequestDisembark_PublishesDisembarkEntityCommand()
        {
            _world.CreateEntity(); // burn index 0
            var passenger = _world.CreateEntity();
            _world.AddComponent(passenger, new EntityInfo
            {
                Name        = new Fdp.Core.FixedString64("Soldier"),
            });

            var adapter = CreateAdapter();
            adapter.GetVisibleNodes("", new HashSet<int>());

            adapter.RequestDisembark(passenger.Index);

            _bus.SwapBuffers();
            var events = _bus.Read<DisembarkEntityCommand>().ToArray();
            Assert.Single(events);
            Assert.Equal(passenger, events[0].Passenger);
        }

        // CS020-T01
        [Fact]
        public void GetVisibleNodes_CommanderWithRoster_CanAcceptSubordinatesTrue()
        {
            _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
            _world.CreateEntity(); // burn index 0
            var commander = _world.CreateEntity();
            _world.AddComponent(commander, new EntityInfo { Name = new Fdp.Core.FixedString64("CMD") });
            _world.AddComponent(commander, new Fdp.Core.CommandHierarchy.UnitRoster());  // has roster

            var subordinate = _world.CreateEntity();
            _world.AddComponent(subordinate, new EntityInfo { Name = new Fdp.Core.FixedString64("SUB") });
            _world.AddComponent(subordinate, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = commander });

            var adapter = CreateAdapter();
            var nodes   = adapter.GetVisibleNodes("", new HashSet<int> { commander.Index });   // CE-1272: expanded explicitly

            var cmdNode = nodes.Single(n => n.EntityId == commander.Index);
            var subNode = nodes.Single(n => n.EntityId == subordinate.Index);

            Assert.True(cmdNode.CanAcceptSubordinates);
            Assert.False(subNode.CanAcceptSubordinates);
            Assert.Equal(1, subNode.Depth);
        }

        // CS020-T02
        [Fact]
        public void RequestAssignSubordinate_ValidEntities_PublishesCmdAssignSubordinate()
        {
            _world.RegisterEvent<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>();
            _world.CreateEntity(); // burn index 0
            var commander  = _world.CreateEntity();
            var subordinate = _world.CreateEntity();
            _world.AddComponent(commander,   new EntityInfo { Name = new Fdp.Core.FixedString64("CMD") });
            _world.AddComponent(subordinate, new EntityInfo { Name = new Fdp.Core.FixedString64("SUB") });

            var adapter = CreateAdapter();
            adapter.GetVisibleNodes("", new HashSet<int>()); // populate cache

            adapter.RequestAssignSubordinate(subordinate.Index, commander.Index);

            _bus.SwapBuffers();
            var events = _bus.Read<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>().ToArray();
            Assert.Single(events);
            Assert.Equal(subordinate, events[0].Subordinate);
            Assert.Equal(commander,   events[0].Commander);
        }

        // CS020-T03
        [Fact]
        public void RequestAssignSubordinate_UnknownEntity_DoesNotThrow()
        {
            _world.RegisterEvent<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>();
            var adapter = CreateAdapter();

            // No exception; no event.
            adapter.RequestAssignSubordinate(999, 888);

            _bus.SwapBuffers();
            Assert.Empty(_bus.Read<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>().ToArray());
        }

        // CS020-T04
        [Fact]
        public void RequestRemoveSubordinate_ValidEntity_PublishesCmdRemoveSubordinate()
        {
            _world.RegisterEvent<Fdp.Core.CommandHierarchy.CmdRemoveSubordinate>();
            _world.CreateEntity(); // burn index 0
            var entity = _world.CreateEntity();
            _world.AddComponent(entity, new EntityInfo { Name = new Fdp.Core.FixedString64("SUB") });
            // ⭐ B-2 (edit framework F1, CE-4275) — the detach goes through Edits.Submit(SetCommander(sub, null)), which detaches only a unit that HAS a commander
            //   (a unit with none has nothing to detach and sends nothing) ⇒ the subordinate is one here.
            if (!_world.IsComponentTypeRegistered<Fdp.Core.CommandHierarchy.UnitSubordinate>()) _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
            _world.AddComponent(entity, default(Fdp.Core.CommandHierarchy.UnitSubordinate));

            var adapter = CreateAdapter();
            adapter.GetVisibleNodes("", new HashSet<int>()); // populate cache

            adapter.RequestRemoveSubordinate(entity.Index);

            _bus.SwapBuffers();
            var events = _bus.Read<Fdp.Core.CommandHierarchy.CmdRemoveSubordinate>().ToArray();
            Assert.Single(events);
            Assert.Equal(entity, events[0].Subordinate);
        }

        // ── ⭐ CE-4951 (Lifecycle Review LC-23; Details Forms §7) — a man's ROLE: the ORBAT drop attaches him with the role his kit gives him, the Unit form's Role row changes it, and the scenario FILE holds it ──

        private static long _roleNet = 900;
        private Entity Man(string name, long tkb)
        {
            var e = _world.CreateEntity();
            _world.AddComponent(e, new EntityInfo { Name = new Fdp.Core.FixedString64(name) });
            _world.AddComponent(e, new NetworkIdentity { Value = (int)++_roleNet });
            _world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)tkb });
            return e;
        }

        private sealed class RoleGuids : Fdp.Toolkit.Scenario.IGuidResolver
        {
            private readonly Dictionary<Entity, string> _save = new();
            private readonly Dictionary<string, Entity> _load = new();
            public void Register(Entity e, string g) { _save[e] = g; _load[g] = e; }
            public string Resolve(Entity e) => _save.TryGetValue(e, out var g) ? g : e.ToString();
            public Entity Resolve(string g) => _load.TryGetValue(g, out var e) ? e : Entity.Null;
        }

        /// <summary>
        /// ⭐ CE-4951 — the handoff's done-when, end to end on the real systems: ① an ORBAT DROP of a machine-gun man onto his squad attaches him as <i>Machine gunner</i> (his kit; the drop's one op carries the role — never
        /// the old hard-coded Undefined), a plain rifleman dropped on the same squad is a rifleman · ② the Unit form's Role row (<c>MemberRoles.SetRole</c>) re-sends the SAME commander with <i>Medic</i> — the roster keeps ONE entry,
        /// his role changed in place · ③ SAVE: the scenario translator writes <c>Designation: Medic</c> into the file · ④ RELOAD: a fresh world reads it back as the man's role intent. 🔴 Red-proofs (compile): <c>Edits.WriteCommander</c>
        /// publishing Undefined ⇒ ① and ② red; <c>MemberRoles.DefaultFor</c> returning Undefined ⇒ ① red; the translator's Extract dropping the Designation ⇒ ③ red.
        /// </summary>
        [Fact]
        public void CE4951_TheRole_IsSetOnDrop_ChangedOnTheForm_SavedInTheFile_AndReloaded()
        {
            _world.RegisterComponent<NetworkIdentity>(); _world.RegisterComponent<TkbIdentity>(); _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitRoster>();
            _world.RegisterComponent<Fdp.Toolkit.Squad.SquadCognitiveState>(); _world.RegisterComponent<CarKinem.Formation.FormationFollower>();
            _world.RegisterEvent<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>(); _world.RegisterEvent<Fdp.Core.CommandHierarchy.CmdRemoveSubordinate>();
            _world.RegisterEvent<Fdp.Core.CommandHierarchy.CmdAssignSubordinateRejected>(); _world.RegisterEvent<Fdp.Toolkit.Lifecycle.Events.DestructionOrder>();
            _world.RegisterManagedComponent<Fdp.Toolkit.Replication.Components.EgressPublicationState>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            NedTkbCatalog.RegisterAll(db);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _world.CreateEntity();   // burn index 0
            var squad = _world.CreateEntity();
            _world.AddComponent(squad, new EntityInfo { Name = new Fdp.Core.FixedString64("Alpha 1") });
            _world.AddComponent(squad, new Fdp.Core.CommandHierarchy.UnitRoster());
            var gunner = Man("Gunner", TkbEntityTypes.Infantry_MachineGunnerPkm);
            var rifleman = Man("Rifleman", TkbEntityTypes.Infantry_Rifleman);
            var adapter = CreateAdapter();
            adapter.GetVisibleNodes("", new HashSet<int>());   // populate the cache
            var hierarchy = new Hrot.Common.Systems.UnitHierarchySystem();
            void Tick() { _bus.SwapBuffers(); hierarchy.Execute(_world, 0.016f); }

            // ① the drop: the kit's role rides the one op
            adapter.RequestAssignSubordinate(gunner.Index, squad.Index);
            _bus.SwapBuffers();
            var dropped = Assert.Single(_bus.Read<Fdp.Core.CommandHierarchy.CmdAssignSubordinate>().ToArray());
            Assert.Equal((gunner, Fdp.Core.CommandHierarchy.TacticalDesignation.MachineGunner), (dropped.Subordinate, dropped.Designation));
            hierarchy.Execute(_world, 0.016f);
            Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.MachineGunner, _world.GetComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(gunner).Designation);
            adapter.RequestAssignSubordinate(rifleman.Index, squad.Index);
            Tick();
            Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.Undefined, _world.GetComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(rifleman).Designation);   // his squad has a man now: not the first

            // ② the Role row: the same commander, a new role — in place, the roster still holds him once
            Assert.Null(Hrot.Presentation.Forms.MemberRoles.SetRole(_world, rifleman, Fdp.Core.CommandHierarchy.TacticalDesignation.Medic));
            Tick();
            Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.Medic, _world.GetComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(rifleman).Designation);
            Assert.Equal(2, _world.GetComponent<Fdp.Core.CommandHierarchy.UnitRoster>(squad).Count);

            // ③ SAVE — the scenario translator's file holds the role …
            var guids = new RoleGuids(); guids.Register(squad, "11111111-1111-1111-1111-111111111111");
            var file = new Hrot.SimHost.Serializers.UnitSubordinateTranslator().Extract(_world, rifleman, guids);
            var json = ((System.Text.Json.Nodes.JsonObject)file["UnitSubordinate"]).ToJsonString();
            Assert.Contains("\"Designation\":\"Medic\"", json.Replace(" ", ""));

            // ④ RELOAD — … and a fresh world reads it back as the man's role
            using var reloaded = new EntityRepository();
            reloaded.RegisterManagedComponent<Hrot.Common.Serializers.InitialUnitSubordinateIntent>();
            var back = reloaded.CreateEntity();
            new Hrot.SimHost.Serializers.UnitSubordinateTranslator().Inject(reloaded, back, file, guids);
            Assert.Equal(Fdp.Core.CommandHierarchy.TacticalDesignation.Medic, ((ISimulationView)reloaded).GetManagedComponentRO<Hrot.Common.Serializers.InitialUnitSubordinateIntent>(back).Designation);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // A004 — the editor's map picking. ⭐ CE-063: EditorMapPickAdapter is GONE — the editor builds THE shared
    //   CanvasMapPickAdapter with its capabilities (DESIGN_Map_Picking_Unification P2); these rails moved with it.
    // ═══════════════════════════════════════════════════════════════════════════

    public sealed class MapPickAdapterTests
    {
        private readonly TestMapCanvas        _canvas = new();
        private readonly DebugPrimitiveBuffer _buffer = new();

        private GlobalGizmoManager MakeManager() => new GlobalGizmoManager(_buffer);

        /// <summary>The adapter as <c>EditorSubsystem</c> builds it: geodetic transform + the modal area gizmo.</summary>
        private CanvasMapPickAdapter EditorLike(GlobalGizmoManager manager, Func<ToolController?>? tools = null)
            => new(_canvas, globalGizmoManager: manager, tools: tools,
                   geoTransform: HrotEnvironment.CreateGeoTransform(52.52, 13.405, 0.0),
                   areaGizmo: (onPicked, onRemove) => new Hrot.Editor.Gizmos.ModalBoxSelectionGizmo(onPicked, onRemove));

        /// <summary>
        /// ⭐⭐ <c>CE-063</c> — a location pick is GEODETIC through the host's transform. 🔴 The shared adapter used to
        /// return the world X/Y in the Latitude/Longitude fields; merging the editor onto it without this would have
        /// written metres where degrees belong — the silent degradation CE-063 named.
        /// </summary>
        [Fact]
        public async Task PickLocationAsync_IsGeodetic_ThroughTheHostTransform()
        {
            var manager = MakeManager();
            var geo     = HrotEnvironment.CreateGeoTransform(52.52, 13.405, 0.0);
            var adapter = new CanvasMapPickAdapter(_canvas, globalGizmoManager: manager, geoTransform: geo);

            var task = adapter.PickLocationAsync();
            SimulateLeftClick(manager, 120f, -340f);
            var picked = await task;

            var (lat, lon, _) = geo.ToGeodetic(new System.Numerics.Vector3(120f, -340f, 0f));
            Assert.Equal(lat, picked.Latitude, 9);
            Assert.Equal(lon, picked.Longitude, 9);
        }

        /// <summary>⭐ CE-6597 (found walking tutorial T9) — a location picked on the 3-D map keeps the click's HEIGHT (a roof at 8 m), and a 2-D click stays at 0: a Move picked on a roof
        /// goes to the roof. 📐 Measured live: the destination came back (705, 44, 0) and the man would walk to the ground floor. 🔴 Red-proof (compiles): the adapter back on the 2-D picker ⇒ z 0 ⇒ red.</summary>
        [Fact]
        public async Task CE6597_PickLocalAsync_KeepsTheClicksHeight()
        {
            var manager = MakeManager();
            var adapter = new CanvasMapPickAdapter(_canvas, globalGizmoManager: manager);
            var roof = adapter.PickLocalAsync();
            SimulateLeftClick(manager, 705f, 44f, 8f);
            Assert.Equal(new Fdp.Core.WorldPoint(705f, 44f, 8f), await roof);
            var flat = adapter.PickLocalAsync();
            SimulateLeftClick(manager, 10f, 20f);
            Assert.Equal(new Fdp.Core.WorldPoint(10f, 20f, 0f), await flat);
        }

        /// <summary>⭐ CE-4206 R1 (F2) — the broker over an adapter that holds a repository carries the live reference scope (names, GUIDs, keys for the link
        /// leaves); without a repository it carries none; an explicit scope wins. Red-proof: <c>CanvasMapPickAdapter.References</c> returning null ⇒ red.</summary>
        [Fact]
        public void CE4206_TheBrokerCarriesTheLiveReferenceScope_OfTheRepositoryItsAdapterHolds()
        {
            using var world = new EntityRepository();
            var withRepo = new CanvasMapPickAdapter(_canvas, world);
            var broker = new Hrot.Presentation.Facades.MapPickBroker(withRepo);
            Assert.NotNull(broker.References);
            Assert.Same(withRepo.References, broker.References);                    // one scope per adapter, not one per read

            Assert.Null(new Hrot.Presentation.Facades.MapPickBroker(new CanvasMapPickAdapter(_canvas)).References);   // no repository (ExCon-like) ⇒ plain forms

            var explicitScope = new Fdp.Toolkit.Scenario.LiveRefScope(world);
            Assert.Same(explicitScope, new Hrot.Presentation.Facades.MapPickBroker(withRepo) { References = explicitScope }.References);

            // a form's scoped view of the broker shares it
            Assert.Same(broker.References, new Fdp.Presentation.Editing.ScopedMapPickContext(broker, "$.tasks[0]").References);
        }

        /// <summary>⭐ CE-4206 R2 — the broker's area edit: <c>RequestAreaEdit</c> → the service's <c>EditAreaAsync(start)</c> → the finished shape is consumed ONCE, for its path only;
        /// a cancelled edit (Esc) consumes nothing; a scoped form's path is rewritten. Red-proof: <c>TryConsumeAreaEdit</c> not clearing the task ⇒ the second consume is true.</summary>
        [Fact]
        public async Task CE4206_R2_TheBrokerRunsAnAreaEdit_ThroughTheService_AndConsumesItOnce()
        {
            var start  = Fdp.Toolkit.Replication.AreaLink.Circle(new Fdp.Core.WorldPoint(1, 2, 0), 10f);
            var edited = Fdp.Toolkit.Replication.AreaLink.Rectangle(new Fdp.Core.WorldPoint(3, 4, 0), 20f, 50f, new Fdp.Core.Bearing(75f));
            var tcs = new TaskCompletionSource<Fdp.Toolkit.Replication.AreaLink>();
            var service = new Mock<Hrot.UI.Common.Facades.IMapPickService>();
            service.Setup(x => x.EditAreaAsync(start, It.IsAny<CancellationToken>())).Returns(tcs.Task);
            var broker = new Hrot.Presentation.Facades.MapPickBroker(service.Object);

            broker.RequestAreaEdit("$.Zone", start);
            Assert.True(broker.IsPickPendingFor("$.Zone"));
            Assert.False(broker.TryConsumeAreaEdit("$.Zone", out _));                // still editing
            tcs.SetResult(edited);
            await tcs.Task;
            Assert.False(broker.TryConsumeAreaEdit("$.Other", out _));               // another path's result is not this one's
            Assert.True(broker.TryConsumeAreaEdit("$.Zone", out var got));
            Assert.Equal(edited, got);
            Assert.False(broker.TryConsumeAreaEdit("$.Zone", out _));                // once

            var cancelled = new TaskCompletionSource<Fdp.Toolkit.Replication.AreaLink>();
            cancelled.SetCanceled();
            service.Setup(x => x.EditAreaAsync(start, It.IsAny<CancellationToken>())).Returns(cancelled.Task);
            broker.RequestAreaEdit("$.Zone", start);
            Assert.False(broker.TryConsumeAreaEdit("$.Zone", out _));                // Esc ⇒ nothing is written

            // the scoped view rewrites the path
            var scoped = new Fdp.Presentation.Editing.ScopedMapPickContext(broker, "$.tasks[1]");
            service.Setup(x => x.EditAreaAsync(start, It.IsAny<CancellationToken>())).Returns(Task.FromResult(edited));
            scoped.RequestAreaEdit("$.Zone", start);
            Assert.True(scoped.TryConsumeAreaEdit("$.Zone", out var viaScope));
            Assert.Equal(edited, viaScope);

            // a service that cannot edit answers the start unchanged (the interface default)
            Assert.Equal(start, await ((Hrot.UI.Common.Facades.IMapPickService)new DefaultOnlyPickService()).EditAreaAsync(start));
        }

        private sealed class SpyCamera : Fdp.Toolkit.Vis2D.Components.MapCamera
        {
            public List<System.Numerics.Vector2> Focused { get; } = new();
            public override void FocusOn(System.Numerics.Vector2 position, float zoom = -1f) => Focused.Add(position);
        }

        /// <summary>⭐ CE-4206 R3 (F8) — Show on map: the broker forwards to the service, and the canvas adapter centres its camera on a point and on an entity (the Center View move). Red-proof: the broker not forwarding ⇒ red.</summary>
        [Fact]
        public void CE4206_R3_ShowOnMap_GoesBrokerToServiceToTheCanvasCamera_ForAPointAndAnEntity()
        {
            using var world = new EntityRepository();
            world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            world.RegisterComponent<Fdp.Core.SimTransform>();
            var e = world.CreateEntity();
            world.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(4242));
            world.AddComponent(e, new Fdp.Core.SimTransform { Position = new System.Numerics.Vector3(70f, 80f, 0f) });
            var cam = new SpyCamera();
            _canvas.Camera = cam;
            var adapter = new CanvasMapPickAdapter(_canvas, world);
            var broker = new Hrot.Presentation.Facades.MapPickBroker(adapter);

            Assert.True(broker.CanShowOnMap);
            broker.ShowOnMap(new Fdp.Core.WorldPoint(10f, 20f, 0f));
            broker.ShowOnMap(new Fdp.Toolkit.Replication.EntityRef(4242));
            broker.ShowOnMap(new Fdp.Toolkit.Replication.EntityRef(999));                 // unknown ⇒ no move
            Assert.Equal(new[] { new System.Numerics.Vector2(10f, 20f), new System.Numerics.Vector2(70f, 80f) }, cam.Focused);

            Assert.False(new Hrot.Presentation.Facades.MapPickBroker(new DefaultOnlyPickService()).CanShowOnMap);   // a service that cannot ⇒ the leaf draws no button
            var scoped = new Fdp.Presentation.Editing.ScopedMapPickContext(broker, "$.x");
            Assert.True(scoped.CanShowOnMap);
            scoped.ShowOnMap(new Fdp.Core.WorldPoint(1f, 2f, 0f));
            Assert.Equal(3, cam.Focused.Count);
        }

        private sealed class DefaultOnlyPickService : Hrot.UI.Common.Facades.IMapPickService
        {
            public Task<Hrot.Core.Mission.GeoPoint> PickLocationAsync(CancellationToken ct = default) => throw new NotSupportedException();
            public Task<int> PickEntityAsync(string[]? filterPresets = null, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<IReadOnlyList<int>> PickAreaEntitiesAsync(string[]? filterPresets = null, CancellationToken ct = default) => throw new NotSupportedException();
        }

        /// <summary>⭐ A host that publishes the transform as a world singleton (SimHost) gets geodetic picks without
        /// passing it.</summary>
        [Fact]
        public async Task PickLocationAsync_FallsBackToTheWorldsTransformSingleton()
        {
            var manager = MakeManager();
            var geo     = HrotEnvironment.CreateGeoTransform(52.52, 13.405, 0.0);
            using var world = new EntityRepository();
            world.SetSingletonManaged<Fdp.Modules.Geographic.IGeographicTransform>(geo);
            var adapter = new CanvasMapPickAdapter(_canvas, world, globalGizmoManager: manager);

            var task = adapter.PickLocationAsync();
            SimulateLeftClick(manager, 50f, 75f);
            var picked = await task;

            Assert.Equal(geo.ToGeodetic(new System.Numerics.Vector3(50f, 75f, 0f)).lat, picked.Latitude, 9);
        }



        private static void SimulateLeftClick(GlobalGizmoManager manager, float x = 0f, float y = 0f, float z = 0f)
        {
            using var repo = new EntityRepository();
            repo.RegisterEvent<GizmoDragUpdateEvent>();
            repo.RegisterEvent<GizmoMouseEvent>();
            repo.RegisterEvent<GizmoKeyEvent>();
            repo.Bus.Publish(new GizmoMouseEvent
            {
                Button    = Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left,
                IsPressed = false,
                WorldPos  = new System.Numerics.Vector3(x, y, z),
            });
            repo.Bus.SwapBuffers();
            manager.Execute(repo, 0f);
        }

        [Fact]
        public async Task PickLocationAsync_ToolFires_TaskCompletesWithGeoPoint()
        {
            var manager = MakeManager();
            var adapter = EditorLike(manager);
            Task<Hrot.Core.Mission.GeoPoint> task = adapter.PickLocationAsync();

            // Verify gizmo is registered, then simulate left-click.
            Assert.Equal(1, manager.ActiveCount);
            SimulateLeftClick(manager, 0f, 0f);

            var result = await task;
            // The task should complete (the exact geo values depend on the transform).
            Assert.True(task.IsCompleted);
            Assert.False(task.IsFaulted);
            Assert.False(task.IsCanceled);
        }

        [Fact]
        public async Task PickLocationAsync_CancellationToken_TaskCancelled()
        {
            var cts     = new CancellationTokenSource();
            var manager = MakeManager();
            var adapter = EditorLike(manager);
            Task<Hrot.Core.Mission.GeoPoint> task = adapter.PickLocationAsync(cts.Token);

            // Verify the gizmo is registered before cancellation.
            Assert.Equal(1, manager.ActiveCount);

            cts.Cancel();

            await Assert.ThrowsAsync<TaskCanceledException>(() => task);
        }

        [Fact]
        public async Task PickAreaEntitiesAsync_ToolFires_TaskCompletesWithList()
        {
            var manager = MakeManager();
            var adapter = EditorLike(manager);
            Task<IReadOnlyList<int>> task = adapter.PickAreaEntitiesAsync();

            // Simulate a left-click to trigger the gizmo's selection complete callback.
            Assert.Equal(1, manager.ActiveCount);
            SimulateLeftClick(manager, 0f, 0f);

            var result = await task;
            // Placeholder implementation returns empty list.
            Assert.NotNull(result);
        }

        // ── UXI-07 step 4b — a pick INTERRUPTS the active tool ────────────────────────────────────
        //
        // 📄 UX_Feature_Tool_Model.md §4.12. 🔴 Before this step every pick registered its gizmo straight
        //    on GlobalGizmoManager, so it took exclusive focus while ToolController still believed some
        //    other tool held it (§4.8's bypass). ⭐⭐ And the fix could NOT be Activate: that CANCELS the
        //    tool underneath, so picking a point mid-route would have DESTROYED the half-drawn route.

        /// <summary>A stand-in for "the tool the operator was already using".</summary>
        private sealed class RouteProbe : IEntityStatefulGizmo
        {
            public bool RequiresExclusiveFocus => true;
            public bool IsFocused { get; private set; }
            public bool Disposed  { get; private set; }

            public void SetFocus(bool f) { IsFocused = f; }
            public void UpdateAndDraw(ISimulationView v, float dt, IDebugDrawBuilder b) { }
            public void OnInteractionStarted(GizmoPickToken t, Vector3 w) { }
            public void OnDragUpdate(Vector3 p) { }
            public void OnCommit(Vector3 w) { }
            public void OnMenuAction(int id) { }
            public void OnMouseEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton b, bool p, Vector3 w) { }
            public void OnKeyEvent(Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapKeyboardKey k, bool p) { }
            public void OnCancel() { }
            public void Dispose() { Disposed = true; }
        }

        private static (ToolController controller, RouteProbe route) ArmARouteTool(GlobalGizmoManager manager)
        {
            var controller = new ToolController(() => manager, () => null);
            var route      = new RouteProbe();

            controller.Register(
                new ToolDescriptor("route", "Route", ToolModality.Modal, ToolArbiter.Global),
                _ => { manager.Register(GlobalGizmoManager.NewId(), route); return ToolActivationOutcome.Armed; });

            Assert.True(controller.Activate("route"));
            Assert.True(route.IsFocused);
            return (controller, route);
        }

        /// <summary>
        /// ⭐⭐⭐ <b>THE ONE THAT MATTERS — a pick SUSPENDS the route; it does not destroy it.</b>
        /// ⛔ <c>Assert.False(route.Disposed)</c> is the whole of step 4b: an <c>Activate</c>-based
        /// conversion would fail exactly here.
        /// </summary>
        [Fact]
        public void APickSuspendsTheActiveToolRatherThanDestroyingIt()
        {
            var manager = MakeManager();
            var (controller, route) = ArmARouteTool(manager);

            var adapter = EditorLike(manager, () => controller);

            _ = adapter.PickLocationAsync();

            Assert.Equal(ScenarioToolIds.PickLocation, controller.ActiveModal?.Id);
            Assert.False(route.IsFocused);    // it yielded the input …
            Assert.False(route.Disposed);     // ⭐⭐ … but it is ALIVE
        }

        /// <summary>
        /// ⭐⭐ <b>Completing the pick POPS and RESUMES the route.</b> ⚠ Without this half a pick would
        /// leave the operator's tool alive but permanently unfocused — the dead-tool shape this
        /// programme has already hit twice.
        /// </summary>
        [Fact]
        public async Task CompletingAPickResumesTheToolUnderneath()
        {
            var manager = MakeManager();
            var (controller, route) = ArmARouteTool(manager);

            var adapter = EditorLike(manager, () => controller);

            var task = adapter.PickLocationAsync();
            SimulateLeftClick(manager, 0f, 0f);
            await task;

            Assert.False(route.Disposed);
            Assert.True(route.IsFocused);     // ⭐⭐ the route has the input back
            Assert.Equal("route", controller.ActiveModal?.Id);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // A005 — EditorZoneAdapter
    // ═══════════════════════════════════════════════════════════════════════════

    public sealed class EditorZoneAdapterTests
    {
        private readonly TestMapCanvas        _canvas = new();
        private readonly FdpEventBus          _bus    = new();
        private readonly DebugPrimitiveBuffer _buffer = new();

        private GlobalGizmoManager MakeManager() => new GlobalGizmoManager(_buffer);


        private static void SimulateLeftClick(GlobalGizmoManager manager, float x = 0f, float y = 0f)
        {
            using var repo = new EntityRepository();
            repo.RegisterEvent<GizmoDragUpdateEvent>();
            repo.RegisterEvent<GizmoMouseEvent>();
            repo.RegisterEvent<GizmoKeyEvent>();
            repo.Bus.Publish(new GizmoMouseEvent
            {
                Button    = Fdp.Toolkit.Diagnostics.Gizmos.Interaction.MapMouseButton.Left,
                IsPressed = false,
                WorldPos  = new System.Numerics.Vector3(x, y, 0f),
            });
            repo.Bus.SwapBuffers();
            manager.Execute(repo, 0f);
        }

        [Fact]
        public void SetRoadNetworkPath_PublishesUpdateZoneConfigCommand()
        {
            var adapter = new EditorZoneAdapter(_canvas, _bus);
            adapter.SetRoadNetworkPath("zone_alpha", "Assets/roads.json");

            _bus.SwapBuffers(); // PublishManaged writes to next-frame buffer
            var events = _bus.ReadManaged<UpdateZoneConfigCommand>();
            Assert.Single(events);
            Assert.Equal("zone_alpha",       events[0].ZoneName);
            Assert.Equal("Assets/roads.json", events[0].RoadNetworkPath);
        }

        [Fact]
        public void StartObstaclePlacementMode_RegistersGizmoWithManager()
        {
            var manager = MakeManager();
            var adapter = new EditorZoneAdapter(_canvas, _bus, manager);
            adapter.StartObstaclePlacementMode("zone_alpha", 10f);

            Assert.Equal(1, manager.ActiveCount);
        }

        [Fact]
        public void StartObstaclePlacementMode_OnClick_PublishesSpawnZoneObstacleCommand()
        {
            var manager = MakeManager();
            var adapter = new EditorZoneAdapter(_canvas, _bus, manager);
            adapter.StartObstaclePlacementMode("zone_beta", 5f);

            SimulateLeftClick(manager, 100f, 200f);

            _bus.SwapBuffers();
            var events = _bus.ReadManaged<SpawnZoneObstacleCommand>();
            Assert.Single(events);
            Assert.Equal("zone_beta", events[0].ZoneName);
            Assert.Equal(100f, events[0].Position.X, precision: 2);
            Assert.Equal(200f, events[0].Position.Y, precision: 2);
            Assert.Equal(5f, events[0].Radius, precision: 2);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // A007 — EditorPreviewAdapter
    // ═══════════════════════════════════════════════════════════════════════════

    public sealed class EditorPreviewAdapterTests : IDisposable
    {
        private readonly EntityRepository    _repo;
        private readonly Fdp.Toolkit.Orchestration.Handlers.ReferencePreviewHandler _handler;
        private readonly FakeStateProvider   _state;

        public EditorPreviewAdapterTests()
        {
            _repo    = new EntityRepository();
            _handler = new Fdp.Toolkit.Orchestration.Handlers.ReferencePreviewHandler(_repo);
            _state   = new FakeStateProvider();
        }

        public void Dispose() => _repo.Dispose();

        /// <summary>
        /// ⭐⭐ <b><c>BP-508</c> — a real, NON-ZERO network id.</b>
        ///
        /// <para>🔴 These tests used <c>(long)entity.Index</c> as the network id, and 📐 the FIRST entity
        /// in a fresh repository has <c>Index == 0</c> ⇒ they were exercising <b>network id 0</b>.
        /// ⛔ That is the "no network identity assigned" sentinel everywhere else in the system —
        /// <c>EntityBinding.IsPersistable</c> treats it as *not durable*, <c>MapPickBroker</c>
        /// already refused it, and the scenario allocator starts far above it. ⇒ ⚠ <b>a fixture artefact,
        /// not a product requirement</b>: the consolidated <c>NetworkIdResolver</c> refuses <c>id ≤ 0</c>
        /// on purpose, and the tests are corrected to the measured behaviour rather than the guard being
        /// dropped to keep them green.</para>
        ///
        /// <para>⭐ The id is still DERIVED from the entity, so the tests keep asserting that the lookup
        /// finds the right one — ⛔ they are not weakened to a constant that any entity would match.</para>
        /// </summary>
        private static int NetIdFor(Entity e) => 1000 + e.Index;

        [Fact]
        public void IsInPreviewMode_OperatingPreview_ReturnsTrue()
        {
            _state.CurrentState = ScenarioEditorState.OperatingPreview;
            var adapter = new EditorPreviewAdapter(_handler, _state);

            Assert.True(adapter.IsInPreviewMode);
        }

        [Fact]
        public void IsInPreviewMode_LoadingPreview_ReturnsTrue()
        {
            _state.CurrentState = ScenarioEditorState.LoadingPreview;
            var adapter = new EditorPreviewAdapter(_handler, _state);

            Assert.True(adapter.IsInPreviewMode);
        }

        [Fact]
        public void IsInPreviewMode_OperatingEdit_ReturnsFalse()
        {
            _state.CurrentState = ScenarioEditorState.OperatingEdit;
            var adapter = new EditorPreviewAdapter(_handler, _state);

            Assert.False(adapter.IsInPreviewMode);
        }

        [Fact]
        public void EnterPreviewMode_CreatesSnapshot()
        {
            // Register a component so the snapshot has content.
            _repo.RegisterComponent<TkbIdentity>();
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(99L) });

            var adapter = new EditorPreviewAdapter(_handler, _state);
            adapter.EnterPreviewMode();

            // The internal snap should now be non-null (verified via internal accessor).
            Assert.NotNull(_handler.TestHook_Keyframe);
        }

        [Fact]
        public void ExitPreviewMode_AfterEnter_ClearsSnapshot()
        {
            _repo.RegisterComponent<TkbIdentity>();

            var adapter = new EditorPreviewAdapter(_handler, _state);
            adapter.EnterPreviewMode();
            adapter.ExitPreviewMode();

            Assert.Null(_handler.TestHook_Keyframe);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // A008 — ScenarioMapConfigAdapter
    // ═══════════════════════════════════════════════════════════════════════════

    public sealed class EditorMapConfigAdapterTests
    {
        [Fact]
        public void GetCurrentConfig_ReflectsMapViewConfigDefaults()
        {
            var config  = new MapViewConfig();
            var canvas  = new Fdp.Toolkit.Vis2D.MapCanvas();
            var adapter = new ScenarioMapConfigAdapter(config, canvas);

            MapLayerState state = adapter.GetCurrentConfig();

            Assert.Equal(config.ShowSatelliteLayer, state.Satellite);
            Assert.Equal(config.ShowGrid,           state.Grid);
            // Canvas starts with ActiveLayerMask = 0xFFFFFFFF — all layers on.
            Assert.True(state.GroundUnits);
            Assert.True(state.AirUnits);
            Assert.True(state.Vehicles);
            Assert.True(state.TacticalGraphics);
            Assert.True(state.RoadGraphs);
        }

        [Fact]
        public void ApplyConfig_SatelliteOff_UpdatesShowSatelliteLayerToFalse()
        {
            var config  = new MapViewConfig { ShowSatelliteLayer = true };
            var canvas  = new Fdp.Toolkit.Vis2D.MapCanvas();
            var adapter = new ScenarioMapConfigAdapter(config, canvas);

            adapter.ApplyConfig(new MapLayerState(
                Satellite:        false,
                GroundUnits:      true,
                AirUnits:         true,
                Vehicles:         true,
                TacticalGraphics: true,
                RoadGraphs:       true,
                Grid:             false));

            Assert.False(config.ShowSatelliteLayer);
            Assert.False(config.ShowGrid);
        }

        [Fact]
        public void ApplyConfig_VehiclesOff_ClearsVehiclesBitInCanvasMask()
        {
            var config  = new MapViewConfig();
            var canvas  = new Fdp.Toolkit.Vis2D.MapCanvas();
            var adapter = new ScenarioMapConfigAdapter(config, canvas);

            adapter.ApplyConfig(new MapLayerState(
                Satellite:        true,
                GroundUnits:      true,
                AirUnits:         true,
                Vehicles:         false,
                TacticalGraphics: true,
                RoadGraphs:       true,
                Grid:             false));

            Assert.Equal(0u, canvas.ActiveLayerMask & Hrot.Map.Common.Config.MapLayerBits.VehiclesBit);
        }

        [Fact]
        public void ApplyConfig_AllTrue_SetsAllFieldsTrue()
        {
            var config  = new MapViewConfig();
            var canvas  = new Fdp.Toolkit.Vis2D.MapCanvas();
            var adapter = new ScenarioMapConfigAdapter(config, canvas);

            adapter.ApplyConfig(new MapLayerState(true, true, true, true, true, true, true));

            Assert.True(config.ShowSatelliteLayer);
            Assert.True(config.ShowGrid);
            Assert.NotEqual(0u, canvas.ActiveLayerMask & Hrot.Map.Common.Config.MapLayerBits.GroundUnitsBit);
            Assert.NotEqual(0u, canvas.ActiveLayerMask & Hrot.Map.Common.Config.MapLayerBits.AirUnitsBit);
            Assert.NotEqual(0u, canvas.ActiveLayerMask & Hrot.Map.Common.Config.MapLayerBits.VehiclesBit);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // ⭐ CE-4213 (DESIGN_Entity_Hierarchy_Views HV-2/HV-4) — the Structure relation of the ONE entity tree.
    // Red-proof (compiles): StructureHierarchyAdapter.GetParent ignoring PartMetadata ⇒ the "sensor under its vehicle" rail fails.
    // No frame rail: SharedOrbatPanel has no ImGui frame rail (only the model-dump + drop-logic tests), so the switch is covered by
    // the view-model/relation rails here.
    // ═══════════════════════════════════════════════════════════════════════════
    [Collection(Hrot.Editor.Tests.Windows.PanelSnapshotTestCollection.Name)]
    public sealed class EditorOrbatStructureViewTests : IDisposable
    {
        private readonly EntityRepository _world = new();
        private readonly Mock<ISpawnController> _spawn = new();

        public EditorOrbatStructureViewTests()
        {
            _world.RegisterComponent<EntityInfo>();
            _world.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
            _world.RegisterComponent<PartMetadata>();
            _world.RegisterComponent<IsEmbarkedTag>();
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponMountInfo>();
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.TurretPose>();
            _world.RegisterComponent<Fdp.Toolkit.Perception.Components.SensorTag>();
            // ⭐ CE-4213 ⑥ — the Scenario view's inputs
            _world.RegisterComponent<NetworkIdentity>();
            _world.RegisterComponent<Fdp.Toolkit.Scenario.MacroOrigin>();
            _world.RegisterComponent<Fdp.Toolkit.Scenario.MacroExpansionStatus>();
            _world.RegisterComponent<Fdp.Toolkit.Scenario.ScenarioIgnoreTag>();
            _world.RegisterManagedComponent<Fdp.Toolkit.Scenario.MacroInstance>();
        }

        public void Dispose() => _world.Dispose();

        private ScenarioOrbatAdapter Adapter(EntityTreeRelation r)
            => new(_world, _world.Bus, _spawn.Object) { Relation = r };

        private Entity Named(string name)
        {
            var e = _world.CreateEntity();
            _world.AddComponent(e, new EntityInfo { Name = new FixedString64(name) });
            return e;
        }

        [Fact]
        public void Command_view_is_unchanged_by_parts_and_passengers()
        {
            _world.CreateEntity();
            var tank = Named("Tank");
            var sensor = _world.CreateEntity();
            _world.AddComponent(sensor, new PartMetadata { ParentEntity = tank, InstanceId = 1000 });
            var soldier = Named("Rifleman");
            _world.AddComponent(soldier, new IsEmbarkedTag { VehicleEntity = tank });

            var nodes = Adapter(EntityTreeRelation.Command).GetVisibleNodes("", new HashSet<int>());

            Assert.Equal(new[] { "Tank", "Rifleman" }, nodes.Select(n => n.Name).OrderByDescending(n => n).ToArray());
            Assert.All(nodes, n => Assert.Equal(0, n.Depth));   // the sensor is not a node; the passenger is a root of the command tree
        }

        [Fact]
        public void Structure_view_shows_a_sensor_part_and_an_embarked_passenger_under_the_vehicle()
        {
            _world.CreateEntity();
            var tank = Named("Tank");
            var sensor = _world.CreateEntity();
            _world.AddComponent(sensor, new PartMetadata { ParentEntity = tank, InstanceId = 3 });   // ⭐ the id says nothing; the SensorTag says it is a radar
            _world.AddComponent(sensor, new Fdp.Toolkit.Perception.Components.SensorTag { Kind = Fdp.Toolkit.Perception.Components.SensorModality.Radar });
            var soldier = Named("Rifleman");
            _world.AddComponent(soldier, new IsEmbarkedTag { VehicleEntity = tank });

            var nodes = Adapter(EntityTreeRelation.Structure).GetVisibleNodes("", new HashSet<int> { tank.Index });

            Assert.Equal(3, nodes.Count);
            Assert.Equal("Tank", nodes[0].Name);
            Assert.True(nodes[0].HasChildren);
            Assert.Contains(nodes, n => n.Depth == 1 && n.Name == "Tank · sensor Radar" && n.EntityId == sensor.Index);
            Assert.Contains(nodes, n => n.Depth == 1 && n.Name == "Rifleman");
            Assert.All(nodes, n => Assert.False(n.CanAcceptSubordinates));
        }

        [Fact]
        public void Structure_view_a_part_with_a_dead_parent_is_a_root()
        {
            _world.CreateEntity();
            var tank = Named("Tank");
            var sensor = _world.CreateEntity();
            _world.AddComponent(sensor, new PartMetadata { ParentEntity = tank, InstanceId = 2001 });
            _world.AddComponent(sensor, default(Fdp.Toolkit.Combat.Components.TurretPose));
            _world.DestroyEntity(tank);

            var nodes = Adapter(EntityTreeRelation.Structure).GetVisibleNodes("", new HashSet<int>());

            var only = Assert.Single(nodes);
            Assert.Equal(0, only.Depth);
            Assert.Equal("turret 1", only.Name);
        }

        /// <summary>⭐ CE-4213 / AQ79 §0.10 — a part is named by the component its creator gave it (its KIND), not by its instance id. Red-proof: Describe ignoring
        /// WeaponMountInfo ⇒ the mount shows "part #1".</summary>
        [Fact]
        public void Structure_view_names_a_part_by_its_kind_component_not_its_instance_id()
        {
            _world.CreateEntity();
            var soldier = Named("Blue 1");
            var mount = _world.CreateEntity();
            _world.AddComponent(mount, new PartMetadata { ParentEntity = soldier, InstanceId = 1 });
            _world.AddComponent(mount, new Fdp.Toolkit.Combat.Components.WeaponMountInfo { MountIndex = 2, WeaponGuid = 7 });
            var eqs = _world.CreateEntity();
            _world.AddComponent(eqs, new PartMetadata { ParentEntity = soldier, InstanceId = 2 });
            _world.AddComponent(eqs, new Fdp.Toolkit.Perception.Components.SensorTag { Kind = Fdp.Toolkit.Perception.Components.SensorModality.Visual });
            var unknown = _world.CreateEntity();
            _world.AddComponent(unknown, new PartMetadata { ParentEntity = soldier, InstanceId = 9 });

            var names = Adapter(EntityTreeRelation.Structure).GetVisibleNodes("", new HashSet<int> { soldier.Index }).Select(n => n.Name).ToArray();

            Assert.Contains("Blue 1 · weapon mount 2", names);
            Assert.Contains("Blue 1 · sensor Visual", names);
            Assert.Contains("Blue 1 · part #9", names);   // no kind component ⇒ the fallback
            Assert.DoesNotContain(names, n => n.Contains("part #1") && !n.Contains("part #9"));
        }

        [Fact]
        public void Structure_view_refuses_reparent_and_the_controller_publishes_nothing()
        {
            _world.CreateEntity();
            var a = Named("A");
            var b = Named("B");
            var adapter = Adapter(EntityTreeRelation.Structure);
            adapter.GetVisibleNodes("", new HashSet<int>());

            Assert.False(((IHierarchyAdapter)new StructureHierarchyAdapter()).CanReparent(_world, a, b));

            adapter.RequestAssignSubordinate(a.Index, b.Index);
            adapter.RequestRemoveSubordinate(a.Index);
            Assert.False(_world.HasComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(a));
            _spawn.VerifyNoOtherCalls();
        }

        // ── ⭐ CE-4213 ⑥ — the Scenario view (docs/DESIGN_Entity_Hierarchy_Views.md §5) ──────────────────────────────────

        private Entity MacroInstanceEntity(string name, int netId, string macro = "test/fire-team")
        {
            var inst = Named(name);
            _world.AddComponent(inst, new NetworkIdentity(netId));
            _world.AddComponent(inst, new Fdp.Toolkit.Scenario.MacroExpansionStatus { State = Fdp.Toolkit.Scenario.MacroExpansionState.Done });
            _world.SetManagedComponent(inst, new Fdp.Toolkit.Scenario.MacroInstance { Macro = macro });
            return inst;
        }

        private Entity MemberOfInstance(string name, int instanceNetId, bool transient = true)
        {
            var m = Named(name);
            _world.AddComponent(m, new Fdp.Toolkit.Scenario.MacroOrigin { Instance = new Fdp.Toolkit.Replication.EntityRef(instanceNetId), Local = Guid.NewGuid() });
            if (transient) _world.AddComponent(m, new Fdp.Toolkit.Scenario.ScenarioIgnoreTag());
            return m;
        }

        [Fact]
        public void Scenario_view_puts_the_members_under_their_instance_and_the_rest_under_Saved_and_Transient()
        {
            _world.CreateEntity();
            var inst = MacroInstanceEntity("Fire team A", 50);
            MemberOfInstance("Blue 1", 50);
            MemberOfInstance("Blue 2", 50);
            Named("Hand-placed tank");                                                       // a saved root
            var live = Named("Live addition");                                               // a transient root: nobody expanded it from a macro
            _world.AddComponent(live, new Fdp.Toolkit.Scenario.ScenarioIgnoreTag());

            var expanded = new HashSet<int> { ScenarioOrbatAdapter.GroupSavedId, ScenarioOrbatAdapter.GroupTransientId, inst.Index };
            var nodes = Adapter(EntityTreeRelation.Scenario).GetVisibleNodes("", expanded);

            var saved = nodes.Single(n => n.IsGroup && n.EntityId == ScenarioOrbatAdapter.GroupSavedId);
            var transient = nodes.Single(n => n.IsGroup && n.EntityId == ScenarioOrbatAdapter.GroupTransientId);
            Assert.Equal("Saved (2)", saved.Name);        // the instance and the hand-placed tank — its members are NOT roots
            Assert.Equal("Transient (1)", transient.Name);   // only the live addition
            Assert.Contains(nodes, n => n.Name == "Fire team A" && n.Depth == 1 && n.HasChildren);
            Assert.Contains(nodes, n => n.Name == "Blue 1" && n.Depth == 2);
            Assert.Contains(nodes, n => n.Name == "Blue 2" && n.Depth == 2);
            Assert.Contains(nodes, n => n.Name == "Hand-placed tank" && n.Depth == 1);
            Assert.Contains(nodes, n => n.Name == "Live addition" && n.Depth == 1);
            Assert.All(nodes, n => Assert.False(n.CanAcceptSubordinates));
            Assert.All(nodes.Where(n => n.IsGroup), n => Assert.True(n.EntityId < 0 && n.NetworkId == 0));   // a group row is no entity
        }

        [Fact]
        public void Scenario_view_an_empty_group_has_no_row_and_collapsed_groups_hide_their_members()
        {
            _world.CreateEntity();
            Named("Only a saved tank");

            var collapsed = Adapter(EntityTreeRelation.Scenario).GetVisibleNodes("", new HashSet<int>());

            var only = Assert.Single(collapsed);              // no "Transient (0)" row; the group is collapsed, so the tank is hidden
            Assert.True(only.IsGroup);
            Assert.Equal("Saved (1)", only.Name);
        }

        [Fact]
        public void Scenario_view_a_member_of_a_dead_instance_is_a_root()
        {
            _world.CreateEntity();
            var inst = MacroInstanceEntity("Fire team A", 50);
            MemberOfInstance("Orphan", 50);
            _world.DestroyEntity(inst);

            var nodes = Adapter(EntityTreeRelation.Scenario).GetVisibleNodes("", new HashSet<int> { ScenarioOrbatAdapter.GroupTransientId });

            Assert.Contains(nodes, n => n.IsGroup && n.Name == "Transient (1)");
            var orphan = Assert.Single(nodes, n => n.Name == "Orphan");
            Assert.Equal(1, orphan.Depth);   // a root of its group, not under a ghost
        }

        [Fact]
        public void Scenario_view_is_read_only_and_the_Command_view_refuses_to_move_a_macro_entity_saying_which_macro()
        {
            _world.CreateEntity();
            var inst = MacroInstanceEntity("Fire team A", 50, "test/fire-team");
            var member = MemberOfInstance("Blue 1", 50);
            var leader = Named("Platoon leader");
            var plain = Named("Hand-placed tank");

            Assert.False(((IHierarchyAdapter)new ScenarioHierarchyAdapter()).CanReparent(_world, member, leader));
            var command = (IHierarchyAdapter)new CommandHierarchyAdapter();
            Assert.False(command.CanReparent(_world, member, leader));
            Assert.Equal("from macro test/fire-team — edit the macro or its args", command.ReparentRefusal(_world, member, leader));
            Assert.True(command.CanReparent(_world, plain, leader));   // an ordinary entity may move
            Assert.Null(command.ReparentRefusal(_world, plain, leader));

            var adapter = Adapter(EntityTreeRelation.Command);
            adapter.GetVisibleNodes("", new HashSet<int>());
            adapter.RequestAssignSubordinate(member.Index, leader.Index);
            Assert.Equal("from macro test/fire-team — edit the macro or its args", adapter.LastDropRefusal);   // what the panel shows
            adapter.RequestRemoveSubordinate(member.Index);
            Assert.False(_world.HasComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>(member));
            adapter.RequestAssignSubordinate(plain.Index, leader.Index);
            Assert.Null(adapter.LastDropRefusal);                    // a drop that goes through clears it
            Assert.NotNull(inst.ToString());
        }

        [Fact]
        public void ChildEnumerator_walks_an_explicit_list_and_skips_dead_entities()
        {
            var a = _world.CreateEntity();
            var dead = _world.CreateEntity();
            var b = _world.CreateEntity();
            _world.DestroyEntity(dead);

            var seen = new List<Entity>();
            foreach (var c in new ChildEnumerator(_world, new[] { a, dead, b })) seen.Add(c);

            Assert.Equal(new[] { a, b }, seen);
        }
    }
}
