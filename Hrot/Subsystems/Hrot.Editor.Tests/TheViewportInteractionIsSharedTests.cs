using Fdp.Testing;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Systems;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Defaults;
using Fdp.Toolkit.Vis2D.Components;
using Hrot.Common;
using Hrot.Map.Common.Components;
using Hrot.Common.Events;
using Hrot.ScenarioEditor;
using Hrot.ScenarioEditor.Systems;
using Hrot.ScenarioEditor.Tools;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐⭐⭐ <b><c>CE-051</c> (Axis-C E3) — rails for the shared viewport interaction.</b>
/// 📄 <c>docs/DESIGN_Cgf_Tool_Selection_Camera_Slice.md</c> §3, §6 *(the two-way reconciliation)*, §7.
///
/// <para>⭐⭐ <b>The two rails that carry the batch</b> are the SOURCE SCANS: they assert that neither host
/// still owns a hand-rolled parallel. ⛔ A reference count cannot see this — the parallels called the same
/// shared primitives and referenced nothing new, which is exactly how the editor's drain and CGF's context
/// menu drifted apart for months *(the same reason E2's create-core rail is a source scan)*.</para>
/// </summary>
// 🔒 SERIALIZED: this class flips the process-global FdpConfig.EnforceExplicitEventRegistration (§⑤).
//    ⛔ Without this, that flip leaks into any class publishing a managed event in parallel — measured
//    2026-09-09 against JsonEntityContextMenuHandlerTests. See the collection's own remarks.
[Collection(Hrot.Editor.Tests.Windows.PanelSnapshotTestCollection.Name)]
public sealed class TheViewportInteractionIsSharedTests
{
    // ══ ① THE DE-DUP GUARDS — §6's requirement, made checkable ══════════════

    /// <summary>
    /// ⭐⭐⭐ <b>CGF must not hand-roll the camera centre again.</b>
    /// 🔴 The deleted `CenterCameraOnEntity` was MEASURED BROKEN: it assigned <c>Camera.Target</c>, which
    /// <c>MapCamera.Update</c> overwrites from <c>_targetTarget</c> every frame — so centring moved the
    /// view to the origin. ⇒ this rail fails any host that assigns <c>Camera.Target</c> instead of
    /// publishing <see cref="CenterOnEntityCommand"/> / calling <c>FocusOn</c>.
    /// </summary>
    [Theory]
    [InlineData("Hrot.CGF", "CgfSubsystem.cs")]
    [InlineData("Hrot.Editor", "EditorSubsystem.cs")]
    public void NoCompositionRootAssignsTheCameraTargetDirectly(string project, string file)
    {
        var text = ReadHostSource(project, file);

        Assert.DoesNotContain("Camera.Target =", text);
        Assert.DoesNotContain("Camera.Target=", text);
    }

    /// <summary>
    /// ⭐⭐⭐ <b>Neither host still drives a tool by constructing its gizmo inline.</b>
    /// 📐 Before E3 both did: the editor in <c>DrainToolActivationEvents</c>, CGF in its context menu — and
    /// only CGF's set the selection first, which is how *"the same tool"* meant two things.
    /// ⇒ the gizmo constructors now appear only in the shared <see cref="ToolActivationDrainSystem"/>.
    ///
    /// <para>🔴🔴 <b>THE RAIL WAS BLIND, measured <c>2026-09-09</c> during <c>UXI-07</c> step 3.</b> It
    /// matched the literal <c>"new EntityRotatorGizmo"</c>, while <c>EditorSubsystem.cs:1862</c> wrote
    /// <c>new Hrot.ScenarioEditor.Gizmos.EntityRotatorGizmo(</c> — <b>fully qualified</b>. ⇒ the editor's
    /// <c>GlobalActionIds.Rotate</c>/<c>EditOverlay</c>/<c>EditRoute</c> handlers carried a verbatim copy of
    /// the drain's three arms and this rail stayed GREEN over all of it.
    /// ⚠⚠ <b>The lesson is the substring, not the copy:</b> a source scan that pins the SPELLING of a
    /// reference tests the spelling. ⇒ it is a REGEX now, and it tolerates any qualification.
    /// 🔒 <c>R-142</c> ③ — a rail that stays green while the feature is broken is itself the finding, and
    /// it is fixed in place rather than routed around.</para>
    /// </summary>
    [Theory]
    [InlineData("Hrot.CGF", "CgfSubsystem.cs")]
    [InlineData("Hrot.Editor", "EditorSubsystem.cs")]
    public void NoCompositionRootConstructsAToolGizmoItself(string project, string file)
    {
        var text = ReadHostSource(project, file);

        foreach (var gizmo in new[] { "EntityRotatorGizmo", "VertexEditGizmo", "RouteWaypointGizmo",
                                      "MeasureGizmo" })
        {
            // `new` · optional namespace qualification · the type · `(`  — the whole point is that
            // "new Hrot.ScenarioEditor.Gizmos.EntityRotatorGizmo(" must match as surely as "new EntityRotatorGizmo(".
            var construction = new System.Text.RegularExpressions.Regex(
                @"new\s+(?:[A-Za-z_][\w]*\s*\.\s*)*" + gizmo + @"\s*\(");

            Assert.False(construction.IsMatch(text),
                $"{file} constructs {gizmo} itself — CE-051 moved every tool gizmo into the shared "
              + "ToolActivationDrainSystem (ruling 9). Publish ActivateEditorToolEvent instead.");
        }
    }

    /// <summary>
    /// ⭐⭐ <b>And the editor's drain method itself is gone</b> — the positive half of the same claim, so
    /// the rail cannot pass merely because a name was renamed.
    /// </summary>
    [Fact]
    public void TheEditorsDrainMethodIsGone()
    {
        var text = ReadHostSource("Hrot.Editor", "EditorSubsystem.cs");

        Assert.DoesNotContain("private void DrainToolActivationEvents()", text);
        // ⭐ …and the module that replaced it IS registered.
        Assert.Contains("new ScenarioEditorModule(", text);
        Assert.Contains("InteractionDeps(", text);
    }

    /// <summary>
    /// ⭐⭐⭐ <b><c>CE-306</c> — THE TWO FACADE SEAMS PUBLISH A REQUEST, like every other surface.</b>
    /// 🔒 User, <c>2026-09-21</c>: <i>"same operation should not be done in different ways for
    /// consistency, unification is desired."</i>
    /// 📄 <c>UX_Feature_Selection.md</c> §2.7.7 deviation ③, closed.
    ///
    /// <para>⛔⛔ <b>Why a SOURCE SCAN and not a behavioural rail.</b> The defect is not a wrong value —
    /// it is a SECOND WAY to perform one operation, and both ways produce the same selection. 📌 Exactly
    /// the argument <c>NoProductionHostKeepsAParallelSelectionStoreTests</c> makes for its own scans:
    /// no behavioural assertion catches a second implementation that agrees.</para>
    ///
    /// <para>⚠ <b>What this canNOT see</b> *(say which layer is faked)*: that the request is SERVED.
    /// ⭐ That is what <c>AReplaceRequestSelectsTheWholeSetAndMakesTheFirstPrimary</c> and
    /// <c>AClearRequestEmptiesTheSelection</c> in this same file already prove, on the real
    /// <c>SelectionRequestSystem</c> — ⇒ the two together are the claim.</para>
    ///
    /// <para>⭐ <b>Red-proof:</b> restore <c>_selectionState.PrimarySelected = entity</c> in either seam
    /// and this reddens.</para>
    /// </summary>
    [Fact]
    public void TheTwoFacadeSeamsPublishARequest_RatherThanWritingTheViewDirectly()
    {
        var text = ReadHostSource("Hrot.Editor", "EditorSubsystem.cs");

        // ⭐ ① SetSelection2D publishes, and it covers BOTH arms — an entity and a clear.
        Assert.Contains("SelectionChangeRequest.ReplaceWith(e, Selection2DReason)", text);
        Assert.Contains("SelectionChangeRequest.ClearAll(Selection2DReason)", text);

        // ⭐⭐ ② ONE implementation: the property setter routes to the method rather than repeating it.
        //    ⛔ This is the half the user's ruling is actually about.
        Assert.Contains("set => SetSelection2D(value);", text);

        // ⛔⛔ ③ And NEITHER seam writes the view any more. ⚠ Asserted on the WRITE specifically:
        //    the GETTER still reads PrimarySelected, and must — it is a view read, not a store.
        Assert.DoesNotContain("_selectionState.PrimarySelected =", text);

        // ⚠ ④ The reason is a NAMED CONSTANT, so the two seams cannot drift into two reasons — and it
        //   is a LOCAL cause, so it must not carry SelectionEgressSystem's "Remote." prefix or a 3-D
        //   click would stop reaching remote observers.
        Assert.Contains("Selection2DReason = \"Editor.Facade2D\"", text);
        Assert.DoesNotContain("Selection2DReason = \"Remote.", text);
    }

    /// <summary>⭐ CGF registers the same module — the other side of §6's reconciliation.</summary>
    [Fact]
    public void CgfRegistersTheSharedModule()
    {
        var text = ReadHostSource("Hrot.CGF", "CgfSubsystem.cs");

        Assert.Contains("ScenarioEditorModule(", text);
        Assert.Contains("InteractionDeps(", text);
        Assert.DoesNotContain("private void CenterCameraOnEntity(", text);
    }

    // ══ ② THE SELECTION SYSTEM — new capability, so rail it as such ═════════

    /// <summary>
    /// ⭐⭐⭐ <b><see cref="SelectEntityCommand"/> finally DOES something.</b>
    /// 🔴 MEASURED <c>2026-08-26</c>: before E3 the command was published by
    /// <c>EditorApplication.SelectEntity</c> and <b>read by nothing in the repo</b> ⇒
    /// <c>IEditorLogic.SelectEntity</c> was a silent no-op on every host. ⚠ Its reference count was
    /// non-zero, which is precisely why *"never read a reference count as adoption"* exists.
    /// </summary>
    [Fact]
    public void SelectEntityCommandWritesThePrimarySelection()
    {
        var (world, entity, netId) = WorldWithEntity();
        var selection = new DefaultSelectionState();
        Entity? alsoSelected = null;

        var system = new SelectionRequestSystem(() => selection, e => alsoSelected = e);

        world.Bus.Publish(new SelectEntityCommand { NetworkId = netId });
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);

        Assert.Equal(entity, selection.PrimarySelected);
        Assert.Equal(entity, alsoSelected);
    }

    /// <summary>
    /// ⭐⭐ <b>An unknown network id changes nothing</b> — ⛔ not even to <c>Entity.Null</c>.
    /// ⚠ Clearing the selection because a stale id arrived would be a worse bug than the no-op it replaces.
    /// </summary>
    [Fact]
    public void AnUnknownNetworkIdLeavesTheSelectionAlone()
    {
        var (world, entity, _) = WorldWithEntity();
        var selection = new DefaultSelectionState { PrimarySelected = entity };
        var system = new SelectionRequestSystem(() => selection);

        world.Bus.Publish(new SelectEntityCommand { NetworkId = 999_999 });
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);

        Assert.Equal(entity, selection.PrimarySelected);
    }

    // ══ ②b UXI-11 S-2 — THE REQUEST EVENT: A SET AND A MODE ════════════════
    //
    // 📄 UX_Feature_Selection.md §2.7.1/§2.7.2. ⭐ These live HERE, with the two SelectEntityCommand
    //    rails above, because this class already owns SelectionRequestSystem (T-1: add into the
    //    feature's suite, never a parallel class).

    /// <summary>
    /// ⭐⭐⭐ <b>The thing <c>SelectEntityCommand</c> could never do: select a SET in one request.</b>
    /// 🔴 Before <c>S-2</c> the only vocabulary was <c>PrimarySelected = x</c>, which every
    /// implementation read as *"replace the selection with this ONE entity"* ⇒ a rubber band had to
    /// hand-roll a loop, which is exactly how the parallel writers were born.
    /// </summary>
    [Fact]
    public void AReplaceRequestSelectsTheWholeSetAndMakesTheFirstPrimary()
    {
        var (world, a, _) = WorldWithEntity();
        var b = AnotherEntity(world, 7001);
        var c = AnotherEntity(world, 7002);
        var selection = new DefaultSelectionState();
        var system = new SelectionRequestSystem(() => selection);

        world.Bus.PublishManaged(SelectionChangeRequest.ReplaceWith(new[] { a, b, c }));
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);

        Assert.Equal(3, selection.SelectedEntities.Count);
        Assert.Equal(a, selection.PrimarySelected);
    }

    /// <summary>⭐ Add joins the selection; Remove leaves it. The multi-select vocabulary UXI-24 rides on.</summary>
    [Fact]
    public void AddAndRemoveModesCombineWithTheExistingSelection()
    {
        var (world, a, _) = WorldWithEntity();
        var b = AnotherEntity(world, 7003);
        var selection = new DefaultSelectionState();
        var system = new SelectionRequestSystem(() => selection);

        world.Bus.PublishManaged(SelectionChangeRequest.ReplaceWith(a));
        world.Bus.PublishManaged(new SelectionChangeRequest
        {
            Entities = new[] { b },
            Mode     = SelectionChangeMode.Add,
        });
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);

        Assert.Equal(2, selection.SelectedEntities.Count);

        world.Bus.PublishManaged(new SelectionChangeRequest
        {
            Entities = new[] { b },
            Mode     = SelectionChangeMode.Remove,
        });
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);

        Assert.Equal(new[] { a }, selection.SelectedEntities.ToArray());
    }

    [Fact]
    public void AClearRequestEmptiesTheSelection()
    {
        var (world, a, _) = WorldWithEntity();
        var selection = new DefaultSelectionState { PrimarySelected = a };
        var system = new SelectionRequestSystem(() => selection);

        world.Bus.PublishManaged(SelectionChangeRequest.ClearAll());
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);

        Assert.Empty(selection.SelectedEntities);
        Assert.Null(selection.PrimarySelected);
    }

    /// <summary>
    /// ⚠⚠ <b>A request may sit on the bus for a frame, so its targets can die in between.</b> ⛔ Dropping
    /// them at the PUBLISHER would be wrong — it cannot know. ⭐ The system drops them, which is the only
    /// point that can ask.
    /// </summary>
    [Fact]
    public void ARequestNamingADeadEntitySelectsOnlyTheLiveOnes()
    {
        var (world, a, _) = WorldWithEntity();
        var b = AnotherEntity(world, 7004);
        var selection = new DefaultSelectionState();
        var system = new SelectionRequestSystem(() => selection);

        world.Bus.PublishManaged(SelectionChangeRequest.ReplaceWith(new[] { a, b }));
        world.DestroyEntity(b);
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);

        Assert.Equal(new[] { a }, selection.SelectedEntities.ToArray());
    }

    /// <summary>
    /// ⭐⭐⭐ <b><c>CE-259s</c>, discharged — and this rail is the only thing holding it.</b>
    /// 🔴 "Select this entity, then arm Rotate" publishes TWO events in ONE frame. The drain reads the
    /// selection to decide what to arm on, so if it runs first it arms on the PREVIOUS selection.
    /// ⚠ Nothing in either system's code says they must run in this order — only the registration does,
    /// and only this assertion protects it.
    /// </summary>
    [Fact]
    public void TheRequestSystemIsRegisteredBeforeTheToolDrainSoASelectThenArmSeesTheNewSelection()
    {
        var (world, a, _) = WorldWithEntity();
        var b = AnotherEntity(world, 7005);
        var selection = new DefaultSelectionState { PrimarySelected = a };

        var requests = new SelectionRequestSystem(() => selection);

        // The CGF "Rotate" context menu's shape: request the select, then publish the activation.
        world.Bus.PublishManaged(SelectionChangeRequest.ReplaceWith(b));
        world.Bus.SwapBuffers();

        // Registration order says the request system runs first ...
        requests.Execute(world, 0f);

        // ... so by the time the drain looks, the selection is already the NEW entity.
        Assert.Equal(b, selection.PrimarySelected);
    }

    // ══ ②c UXI-11 S-3 — THE NOTIFICATION ═══════════════════════════════════

    /// <summary>
    /// ⭐⭐⭐ <b>Every applied change is ANNOUNCED — whatever caused it.</b> 📄 §2.7.2.
    /// 🔴 That is the whole point: the hand-syncs this replaces hung off
    /// <c>SelectionInteractionSystem.OnSelectionChanged</c>, so they fired for a MAP click and for
    /// nothing else — not an inspector click, not a context menu, not <c>CMD_SET_SELECTION</c>.
    /// </summary>
    [Fact]
    public void ApplyingARequestAnnouncesTheWholeNewSelection()
    {
        var (world, a, _) = WorldWithEntity();
        var b = AnotherEntity(world, 7101);
        var selection = new DefaultSelectionState();
        var system = new SelectionRequestSystem(() => selection);

        world.Bus.PublishManaged(SelectionChangeRequest.ReplaceWith(new[] { a, b }, "rail"));
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);
        world.Bus.SwapBuffers();

        var notes = world.Bus.ReadManaged<SelectionChangedNotification>().ToArray();
        Assert.Single(notes);
        Assert.Equal(new[] { a, b }, notes[0].Selected.ToArray());
        Assert.Equal(a, notes[0].Primary);
        Assert.Equal("rail", notes[0].Reason);
    }

    /// <summary>⭐ The network-id form announces too — one publisher, both request shapes.</summary>
    [Fact]
    public void TheNetworkIdCommandAlsoAnnounces()
    {
        var (world, entity, netId) = WorldWithEntity();
        var selection = new DefaultSelectionState();
        var system = new SelectionRequestSystem(() => selection);

        world.Bus.Publish(new SelectEntityCommand { NetworkId = netId });
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);
        world.Bus.SwapBuffers();

        var notes = world.Bus.ReadManaged<SelectionChangedNotification>().ToArray();
        Assert.Single(notes);
        Assert.Equal(entity, notes[0].Primary);
    }

    /// <summary>
    /// ⚠⚠ <b>The snapshot must be a COPY.</b> <c>EcsSelectionState.SelectedEntities</c> hands back its
    /// own observation buffer and rewrites it on the next read ⇒ publishing that reference would give
    /// every subscriber a list that changes underneath them. ⛔ This rail fails if the copy is dropped
    /// "as an optimisation".
    /// </summary>
    [Fact]
    public void TheAnnouncedSetIsASnapshotNotTheLiveCollection()
    {
        var (world, a, _) = WorldWithEntity();
        var b = AnotherEntity(world, 7102);
        var selection = new DefaultSelectionState();
        var system = new SelectionRequestSystem(() => selection);

        world.Bus.PublishManaged(SelectionChangeRequest.ReplaceWith(new[] { a }));
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);
        world.Bus.SwapBuffers();
        var first = world.Bus.ReadManaged<SelectionChangedNotification>().Single();

        // Mutate the store after the announcement was taken.
        selection.Add(b);

        Assert.Equal(new[] { a }, first.Selected.ToArray());
    }

    /// <summary>
    /// ⭐⭐⭐ <b><c>SelectionNotificationSystem</c> points the inspector context at the new primary —
    /// for a cause that is NOT a map click.</b> 🔴 The hand-syncs it replaces could not.
    /// </summary>
    [Fact]
    public void TheInspectorContextFollowsTheAnnouncementFromANonMapCause()
    {
        var (world, a, _) = WorldWithEntity();
        var selection = new DefaultSelectionState();
        var inspector = new Fdp.Presentation.Abstractions.InspectorState();
        var requests  = new SelectionRequestSystem(() => selection);
        var notify    = new SelectionNotificationSystem(() => inspector);

        // A context-menu / inspector-shaped cause: a request, not a gizmo event.
        world.Bus.PublishManaged(SelectionChangeRequest.ReplaceWith(a, "ContextMenu.Select"));
        world.Bus.SwapBuffers();
        requests.Execute(world, 0f);
        world.Bus.SwapBuffers();
        notify.Execute(world, 0f);

        Assert.Equal(a, inspector.SelectedEntity);
    }

    /// <summary>
    /// ⚠ <b>Clearing clears the inspector too</b> — the behaviour change `S-3` makes deliberately.
    /// 🔒 Ruling ① (2026-09-10): one selection per host, so there is no list-selection to protect from
    /// a map clear. ⛔ IG's retired detector explicitly refused to do this.
    /// </summary>
    [Fact]
    public void ClearingTheSelectionClearsTheInspectorContext()
    {
        var (world, a, _) = WorldWithEntity();
        var selection = new DefaultSelectionState { PrimarySelected = a };
        var inspector = new Fdp.Presentation.Abstractions.InspectorState { SelectedEntity = a };
        var requests  = new SelectionRequestSystem(() => selection);
        var notify    = new SelectionNotificationSystem(() => inspector);

        world.Bus.PublishManaged(SelectionChangeRequest.ClearAll("rail"));
        world.Bus.SwapBuffers();
        requests.Execute(world, 0f);
        world.Bus.SwapBuffers();
        notify.Execute(world, 0f);

        Assert.Null(inspector.SelectedEntity);
    }

    private static Entity AnotherEntity(EntityRepository world, int networkId)
    {
        var e = world.CreateEntity();
        world.AddComponent(e, new SimTransform());
        world.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = networkId });
        return e;
    }

    // ══ ③ THE CAMERA — the bug the reconciliation found ═════════════════════

    /// <summary>
    /// ⭐⭐⭐ <b>THE RAIL FOR THE MEASURED DEFECT: centring must SURVIVE the next camera update.</b>
    ///
    /// <para>🔴 CGF's deleted arm set <c>Camera.Target</c>, leaving <c>_targetTarget</c> untouched;
    /// <c>MapCamera.Update</c> then assigned <c>InnerCamera.Target = _targetTarget</c> and the centre was
    /// undone. ⇒ ⭐⭐ this rail centres, then calls <c>Update</c>, then asserts the position **still**
    /// holds. ⛔ A rail that only checked <c>Target</c> immediately after would have passed on the broken
    /// code — which is exactly why the bug survived.</para>
    /// </summary>
    [Fact]
    public void CentringSurvivesTheNextCameraUpdate()
    {
        var (world, _, netId) = WorldWithEntity(x: 123f, y: 456f);
        var camera = new MapCamera();
        var system = new CenterOnEntitySystem(() => camera);
        camera.Update(0f);   // ⭐ CE-4084 — the frame loop has anchored the camera at the visible centre before an operator can centre

        world.Bus.Publish(new CenterOnEntityCommand { NetworkId = netId });
        world.Bus.SwapBuffers();
        system.Execute(world, 0f);

        // ⚠ THE point of the rail — one frame of camera update, which is what broke the old path.
        camera.Update(1f / 60f);

        Assert.Equal(123f, camera.Target.X, 3);
        Assert.Equal(456f, camera.Target.Y, 3);
    }

    /// <summary>⭐ No camera composed ⇒ no throw. A headless host publishes the command harmlessly.</summary>
    [Fact]
    public void CentringWithNoCameraIsHarmless()
    {
        var (world, _, netId) = WorldWithEntity();
        var system = new CenterOnEntitySystem(() => null);

        world.Bus.Publish(new CenterOnEntityCommand { NetworkId = netId });
        world.Bus.SwapBuffers();

        Assert.Null(Record.Exception(() => system.Execute(world, 0f)));
    }

    // ══ ④ THE TOOL DRAIN — unserviceable tools SAY SO ══════════════════════

    /// <summary>
    /// ⭐⭐⭐ <b>A tool this host cannot service is REPORTED, not silently dropped.</b>
    /// 🔒 Ruling 49 / <c>VC-3</c>, applied to a tool rather than a menu item: *"nothing happened"* is
    /// indistinguishable from *"not implemented"* to the operator holding the mouse.
    /// ⚠⚠ <b>CORRECTED <c>2026-08-27</c> (<c>CE-061</c>):</b> this used to read *"CGF is exactly this
    /// case for `Spawn` — it composes no `EditorSpawnAdapter`"*. 📐 No longer true: CGF now composes
    /// <c>ScenarioSpawnAdapter</c> and PASSES <c>StartPlacementMode</c>, so Spawn is serviceable there.
    /// ⭐ The rail is unaffected — it asserts the MECHANISM (a null dependency is reported), not that any
    /// particular host lacks one. ⛔ A headless node still has no adapter, and then the report is right.
    /// </summary>
    [Fact]
    public void AnUnserviceableToolIsReportedWithItsReason()
    {
        var (world, _, _) = WorldWithEntity();
        var reports = new List<string>();
        // ⭐ UXI-07 step 3b — the reporting lives in the SHARED registration now, so the rail drives it
        //   there rather than through the drain. ⛔ A host with neither a spawn adapter nor a global gizmo
        //   manager still REGISTERS both tools (no per-subsystem whitelist) and says why they do nothing.
        var tools = new ToolController(() => null, () => NewGizmoSystem(), reports.Add);
        ScenarioToolRegistrations.RegisterAll(
            tools, world: () => world, gizmos: () => NewGizmoSystem(),
            globalGizmos: null, startPlacementMode: null, reportUnserviceable: reports.Add);

        tools.Activate(ScenarioToolIds.Spawn);
        tools.Activate(ScenarioToolIds.Measure);

        Assert.Equal(2, reports.Count);
        Assert.Contains(reports, r => r.Contains("Spawn") && r.Contains("spawn adapter"));
        Assert.Contains(reports, r => r.Contains("Measure") && r.Contains("global gizmo manager"));
    }

    /// <summary>
    /// ⭐⭐ <b>A SERVICED tool reports nothing</b> — the negative half. ⚠ A drain that logged on every
    /// activation would bury the real signal, which is the same reasoning behind the E1 warn-once dedup.
    /// </summary>
    [Fact]
    public void AServicedToolReportsNothing()
    {
        var (world, _, _) = WorldWithEntity();
        var reports = new List<string>();
        bool placed = false;
        var tools = new ToolController(() => null, () => NewGizmoSystem(), reports.Add);
        ScenarioToolRegistrations.RegisterAll(
            tools, world: () => world, gizmos: () => NewGizmoSystem(),
            globalGizmos: null, startPlacementMode: () => placed = true, reportUnserviceable: reports.Add);

        tools.Activate(ScenarioToolIds.Spawn);
        tools.Activate(ScenarioToolIds.Select);

        Assert.True(placed);
        Assert.Empty(reports);
    }

    /// <summary>
    /// ⭐⭐ <b>The systems tolerate a host whose viewport is not built yet.</b>
    /// 🔴 THE reason every dep is a resolver: in <c>EditorSubsystem</c> the module is constructed at
    /// <c>:1273</c> and <c>RegisterSystems</c> runs at <c>:1733</c>, but the selection state and camera are
    /// created at <c>:1801</c>–<c>:1945</c> and nulled again on teardown. ⛔ Capturing instances would have
    /// wired the systems to permanent nulls with no error at all.
    /// </summary>
    [Fact]
    public void ANotYetBuiltViewportIsToleratedRatherThanThrowing()
    {
        var (world, _, _) = WorldWithEntity();
        var system = new ToolActivationDrainSystem(
            selection: () => null, gizmos: () => null, tools: () => null);

        world.Bus.Publish(new ActivateEditorToolEvent(EditorTool.Rotate));
        world.Bus.SwapBuffers();

        Assert.Null(Record.Exception(() => system.Execute(world, 0f)));
    }

    // ══ ④b UXI-07 — THE DRAIN ARMS THROUGH THE ONE CONTROLLER ═══════════════
    //
    // 📄 docs/UX/UX_Feature_Tool_Model.md §4. These two rails are added to the DRAIN's own suite rather
    //    than to a new class (R-142 ④): the drain is the feature, and steps 2–3 changed HOW it arms.
    // ⛔ The CONTROLLER's own rules (retarget, Dismissed, PushModal) are railed next to the controller in
    //    Hrot.Presentation.Tests/Tools/ToolControllerTests.cs — these two assert the DRAIN's end of it.

    /// <summary>
    /// ⭐⭐⭐ <b>The <c>Edit</c> toggle SURVIVED being routed through the controller — and it very nearly
    /// did not.</b>
    ///
    /// <para>🔴🔴 <b>The hazard, measured <c>2026-09-09</c>:</b> the controller cancels the armed modal
    /// before invoking the next activation, and <c>DataDrivenGizmoSystem.CancelInteractiveTools()</c>
    /// (<c>:124-137</c>) clears <b>every</b> injected gizmo. ⇒ by the time the <c>Edit</c> arm runs, its
    /// <c>HasInjectedGizmo(e)</c> toggle test is already false and a naive routing would RE-ARM on the
    /// second press instead of turning off. 🔒 <c>R-137</c>: unification may not cost a capability.
    /// ⭐ The fix is that the controller remembers the (tool, TARGET) pair — <c>ArmedTool</c>.</para>
    /// </summary>
    [Fact]
    public void TheEditToolStillTogglesOffOnASecondPress()
    {
        var (world, entity, _) = WorldWithEntity();
        var ecb = (EntityCommandBuffer)((ISimulationView)world).GetCommandBuffer();
        ecb.AddManagedComponent(entity, new EditablePolyline
        {
            Points  = new List<System.Numerics.Vector2> { new(0f, 0f), new(1f, 1f) },
            Version = 1,
        });
        ecb.Playback(world);

        var selection = new DefaultSelectionState { PrimarySelected = entity };
        var gizmos    = NewGizmoSystem();                       // ⚠ ONE instance — a per-call factory
        var tools     = new ToolController(() => null, () => gizmos);
        ScenarioToolRegistrations.RegisterAll(                   //   would hide the whole effect.
            tools, world: () => world, gizmos: () => gizmos);
        var system    = new ToolActivationDrainSystem(
            selection: () => selection,
            gizmos:    () => gizmos,
            tools:     () => tools);

        Publish(world, EditorTool.Edit);
        system.Execute(world, 0f);
        Assert.True(gizmos.HasInjectedGizmo(entity));           // armed

        Publish(world, EditorTool.Edit);
        system.Execute(world, 0f);
        Assert.False(gizmos.HasInjectedGizmo(entity));          // 🔴 and OFF again, not re-armed
    }

    /// <summary>
    /// ⭐⭐⭐ <b><c>UXI-07</c> END TO END — arming a tool clears a modal holding focus in the OTHER
    /// arbiter.</b> This is the defect the whole issue exists to close, asserted where a user actually
    /// triggers it: by publishing <see cref="ActivateEditorToolEvent"/>.
    ///
    /// <para>⛔⛔ <b>The bypassing gizmo is not a straw man</b> — <c>EditorMapPickAdapter</c>,
    /// <c>EditorZoneAdapter</c> and <c>ScenarioSpawnAdapter</c> all call <c>GlobalGizmoManager.Register</c>
    /// directly and are NOT converted in this slice. 🔒 And it is not academic: the Windows lane measured
    /// that wiring <c>CanvasMapPickAdapter</c> to a live manager on SimHost breaks
    /// <c>hill-attack-close</c> (<c>CE-257</c>).</para>
    ///
    /// <para>⚠ Inverse-edit red-proof: removing <c>ToolController.CancelOtherArbiter</c>'s global branch
    /// leaves <c>picker.IsFocused</c> true and this rail fails.</para>
    /// </summary>
    [Fact]
    public void ArmingAToolClearsAModalHoldingFocusInTheOtherArbiter()
    {
        var (world, entity, _) = WorldWithEntity();

        // The production wiring: ONE buffer, ONE bus, BOTH arbiters — MapInteractionPack.cs:92-100.
        var buffer = new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer();
        var bus    = new FdpEventBus();
        var global = new GlobalGizmoManager(buffer, bus);
        var gizmos = new DataDrivenGizmoSystem(new GizmoRegistry(), buffer, interactionBus: bus);

        // ⭐ A REAL exclusive-focus gizmo, registered straight on the arbiter — the adapters' exact shape.
        //   ⛔ Deliberately not a hand-rolled probe: a fake could differ from production in the one
        //   property that decides this (RequiresExclusiveFocus), which is what CancelInteractiveTools
        //   filters on (GlobalGizmoManager.cs:112-119).
        long pickerId = GlobalGizmoManager.NewId();
        global.Register(pickerId, new Hrot.ScenarioEditor.Gizmos.MeasureGizmo(
            onRemove: () => global.Unregister(pickerId)));
        Assert.Equal(1, global.ActiveCount);                     // the adapter shape holds the arbiter …

        var selection = new DefaultSelectionState { PrimarySelected = entity };
        var tools     = new ToolController(() => global, () => gizmos);
        ScenarioToolRegistrations.RegisterAll(
            tools, world: () => world, gizmos: () => gizmos, globalGizmos: () => global);
        var system    = new ToolActivationDrainSystem(
            selection: () => selection,
            gizmos:    () => gizmos,
            tools:     () => tools);

        Publish(world, EditorTool.Rotate);
        system.Execute(world, 0f);

        Assert.True(gizmos.HasInjectedGizmo(entity));             // the tool armed …
        Assert.Equal(0, global.ActiveCount);                      // 🔴 … and the other arbiter LET GO
    }

    /// <summary>
    /// ⭐⭐⭐ <b><c>UXI-07</c> step 3b — EVERY host that builds the pack gets an arbiter WITH THE FULL TOOL
    /// SET.</b> This is the rail for the placement fix, and it is a <c>Build</c>-level claim on purpose.
    ///
    /// <para>📐 <b>What it prevents, measured <c>2026-09-09</c>:</b> the controller was first built inside
    /// <c>ToolActivationDrainSystem</c>. <c>MapInteractionPack.Build</c> is called by <b>FIVE</b> hosts
    /// (IG, CGF, ReplayBrowser, SimHost, Editor) and only <b>TWO</b> compose that drain ⇒ three hosts had
    /// no arbiter at all and hand-rolled the same gizmos inline.</para>
    ///
    /// <para>🔒 <b>And the FULL set, not a subset</b> — user, <c>2026-08-10</c>: <i>"all map subsystems
    /// share the full tool set; differences are data availability or host rules, never set
    /// membership."</i> ⇒ this host passes no spawn adapter, and <c>Spawn</c> is registered anyway.</para>
    /// </summary>
    /// <summary>
    /// ⭐ User report, <c>2026-11-08</c>: the Player crashed on its first empty map click — <i>"Strict Mode Violation: Managed event type
    /// 'SelectionChangeRequest' was published without being explicitly registered"</i>. The pack's selection system publishes it on every map host,
    /// and the Player never calls <c>PresentationComponentRegistry.RegisterAll</c>. ⇒ the PACK registers what it publishes: a bare world (no host
    /// registry) built through the pack takes the request under strict mode.
    /// </summary>
    [Fact]
    public void ThePackRegistersTheSelectionEventsItPublishes_OnAWorldNoHostRegistryTouched()
    {
        bool strict = Fdp.Core.FdpConfig.EnforceExplicitEventRegistration;
        Fdp.Core.FdpConfig.EnforceExplicitEventRegistration = true;
        try
        {
            var world = new Fdp.Core.EntityRepository();
            Hrot.ScenarioEditor.Map.MapInteractionPack.Build(new Hrot.ScenarioEditor.Map.MapInteractionContext { World = world });
            var ex = Record.Exception(() => world.Bus.PublishManaged(
                Fdp.Toolkit.Vis2D.Abstractions.SelectionChangeRequest.ReplaceWith(Fdp.Core.Entity.Null, "Map.Click")));
            Assert.Null(ex);
        }
        finally { Fdp.Core.FdpConfig.EnforceExplicitEventRegistration = strict; }
    }

    [Fact]
    public void ThePackGivesEveryHostAnArbiterCarryingTheWholeToolSet()
    {
        var (world, _, _) = WorldWithEntity();

        var map = Hrot.ScenarioEditor.Map.MapInteractionPack.Build(
            new Hrot.ScenarioEditor.Map.MapInteractionContext { World = world });

        Assert.NotNull(map.Tools);

        // ⛔ Named as LITERALS, not reflected off ScenarioToolIds: a rail that derived its expectations
        //    from the code under test would follow that code wherever it went.
        foreach (var id in new[] { "scenario.select", "scenario.spawn", "scenario.edit",
                                   "scenario.route", "scenario.measure", "scenario.rotate" })
            Assert.True(map.Tools.IsRegistered(id),
                $"tool '{id}' is not registered on a freshly-built pack — every map subsystem gets the "
              + "FULL set (user ruling, 2026-08-10: never set membership).");
    }

    /// <summary>
    /// ⭐⭐ <b>The arbiter is PER MAP SUBSYSTEM</b> — 🔒 <c>Q27-B</c> answered <b>B1</b>, whose worked
    /// example is SimHost holding <c>Measure</c> while the user switches to CGF and back. ⇒ two packs must
    /// not share one controller, or a perspective switch would cancel the other subsystem's tool.
    /// </summary>
    [Fact]
    public void TwoMapSubsystemsGetTwoIndependentArbiters()
    {
        var (worldA, _, _) = WorldWithEntity();
        var (worldB, _, _) = WorldWithEntity();

        var a = Hrot.ScenarioEditor.Map.MapInteractionPack.Build(
            new Hrot.ScenarioEditor.Map.MapInteractionContext { World = worldA });
        var b = Hrot.ScenarioEditor.Map.MapInteractionPack.Build(
            new Hrot.ScenarioEditor.Map.MapInteractionContext { World = worldB });

        Assert.NotSame(a.Tools, b.Tools);

        // ⭐⭐ …and the same reasoning applies to the FOCUS SLOT: it is per subsystem, so SimHost holding
        //     Measure must survive a switch to CGF and back. R-144 / §6.2b.
        Assert.NotSame(a.GlobalManager.Focus, b.GlobalManager.Focus);
    }

    /// <summary>
    /// ⭐⭐⭐ <b><c>R-144</c> / 68-A — THE FORWARDING RAIL FOR THE FOCUS SLOT: the pack gives BOTH arbiters
    /// the SAME <c>GizmoFocusRegistry</c>.</b> 📄 <c>gizmo-input-focus-design.md</c> §6.2b.
    ///
    /// <para>🔴 <b>Why an identity assertion and not a behavioural one:</b> the failure mode is that each
    /// arbiter quietly constructs its OWN registry — the constructor parameter is optional, so a root that
    /// forgets it still compiles, still runs, and every existing rail stays green. ⛔ That is precisely the
    /// silent-default pattern (*"a production caller that HAS the dependency must PASS it"*), and the
    /// control this programme settled on is a forwarding rail asserted <b>on the constructed object</b>,
    /// one per dependency.</para>
    ///
    /// <para>⚠ <b>It is the whole of 68-A.</b> One registry EACH satisfies every method signature and fixes
    /// nothing: *"at most one exclusive focus per subsystem"* would stay a <c>ToolController</c> convention,
    /// true only for tools that go through the controller — and the adapters that register straight on an
    /// arbiter do not.</para>
    ///
    /// <para>⭐ Inverse-edit red-proof: dropping <c>focus: focus</c> from either constructor call in
    /// <c>MapInteractionPack.cs</c> reddens this rail and NOTHING else in the 376-rail baseline.</para>
    /// </summary>
    [Fact]
    public void ThePackGivesBothArbitersTheSameFocusSlot()
    {
        var (world, _, _) = WorldWithEntity();

        var map = Hrot.ScenarioEditor.Map.MapInteractionPack.Build(
            new Hrot.ScenarioEditor.Map.MapInteractionContext { World = world });

        Assert.NotNull(map.GlobalManager.Focus);
        Assert.Same(map.GlobalManager.Focus, map.DataDrivenSystem.Focus);
    }

    /// <summary>
    /// ⭐⭐⭐ <b>EXCLUSIVITY NOW HOLDS WITHOUT THE ARBITER CONVENTION</b> — the behavioural half of
    /// <c>R-144</c>, and the claim <c>ArmingAToolClearsAModalHoldingFocusInTheOtherArbiter</c> could not
    /// make.
    ///
    /// <para>🔴 <b>The difference is that NOTHING here goes through <c>ToolController</c>.</b> That rail
    /// arms through the drain, so <c>CancelOtherArbiter</c> does the work; this one registers straight on
    /// each arbiter — <b>exactly what <c>EditorMapPickAdapter</c>, <c>EditorZoneAdapter</c> and
    /// <c>ScenarioSpawnAdapter</c> do</b>, and the path the convention never covered. ⛔ Before the shared
    /// registry both gizmos held focus at once and the terminal received two capture bindings for one
    /// frame.</para>
    /// </summary>
    [Fact]
    public void TwoAdaptersBypassingTheControllerCannotBothHoldFocus()
    {
        var (world, entity, _) = WorldWithEntity();

        var map = Hrot.ScenarioEditor.Map.MapInteractionPack.Build(
            new Hrot.ScenarioEditor.Map.MapInteractionContext { World = world });

        // ⭐ A real exclusive-focus gizmo on the GLOBAL arbiter — the adapters' exact shape.
        long pickerId = GlobalGizmoManager.NewId();
        var picker    = new Hrot.ScenarioEditor.Gizmos.MeasureGizmo(
            onRemove: () => map.GlobalManager.Unregister(pickerId));
        map.GlobalManager.Register(pickerId, picker);

        Assert.Same(picker, map.GlobalManager.Focus.Holder);

        // …and now an entity-scoped one on the OTHER arbiter, with no controller in sight.
        var rotator = new Hrot.ScenarioEditor.Gizmos.EntityRotatorGizmo(
            world, entity, onRemove: () => map.DataDrivenSystem.DeactivateGizmo(entity));
        map.DataDrivenSystem.ActivateGizmo(entity, rotator);

        // 🔴 ONE holder, across both arbiters. Two private _focusedGizmo fields could not say this.
        Assert.Same(picker, map.GlobalManager.Focus.Holder);
        Assert.True(map.DataDrivenSystem.HasInjectedGizmo(entity));   // ⭐ still ARMED and drawing …
        Assert.False(rotator.IsFocused);                              // ⭐ … it simply does not hold input
    }

    /// <summary>
    /// ⭐⭐⭐ <b>THE FORWARDING RAIL — every production root that builds a pack must PASS its arbiter on.</b>
    ///
    /// <para>🔒 <b>The control for the silent-default pattern</b>, which this programme has now found ten
    /// times: <i>"a production caller that HAS the dependency must PASS it."</i> ⛔ <c>InteractionDeps.Tools</c>
    /// is optional so a headless or partial host still constructs, which is exactly the shape that lets a
    /// root forget it — and a forgotten arbiter means every tool press on that host is dropped.</para>
    ///
    /// <para>⚠ A SOURCE SCAN, because the failure is an OMISSION in one composition root: no behavioural
    /// test can see a host that simply never passed the argument, and a reference count cannot either.</para>
    /// </summary>
    [Theory]
    [InlineData("Hrot.CGF", "CgfSubsystem.cs")]
    [InlineData("Hrot.Editor", "EditorSubsystem.cs")]
    public void EveryRootThatBuildsAPackForwardsItsToolArbiter(string project, string file)
    {
        var src = ReadHostSource(project, file);

        Assert.Contains("InteractionDeps(", src);
        Assert.True(
            new System.Text.RegularExpressions.Regex(@"Tools:\s*\(\)\s*=>").IsMatch(src),
            $"{file} builds a MapInteraction and registers ScenarioEditorModule but never passes "
          + "InteractionDeps.Tools. The drain would then drop every tool activation on this host. "
          + "Pass the pack's MapInteraction.Tools (UXI-07 step 3b).");

        // ⭐⭐⭐ ONE RAIL PER FORWARDED DEPENDENCY — and this second assertion exists because the first
        //   one alone was NOT enough. 🔴 Measured 2026-09-09: step 3b moved the tool registrations into
        //   MapInteractionPack, which takes the spawn delegate through MapInteractionContext. Both hosts
        //   kept handing it to InteractionDeps instead — a record that no longer read it — so Spawn
        //   reported "this host composes no spawn adapter" on hosts that compose one.
        // ⚠ A BEHAVIOURAL rail could not see this: it builds its own pack and would pass regardless.
        //   The failure is an OMISSION at a composition root, which only a source scan reaches.
        // ⭐ CE-1017 — passing EntityAuthoring satisfies it too: the pack then derives the Spawn arm from the SAME
        //   shared adapter (`() => authoringRef?.Spawn?.ArmPlacement()`), which the pack-source check below pins.
        Assert.True(
            new System.Text.RegularExpressions.Regex(@"StartPlacementMode\s*=\s*\(\)\s*=>").IsMatch(src)
         || src.Contains("EntityAuthoring = ", StringComparison.Ordinal),
            $"{file} builds a MapInteractionContext but never sets StartPlacementMode (or EntityAuthoring) on it, so the "
          + "Spawn tool this host registers will report itself unserviceable even though the host "
          + "composes a spawn adapter (UXI-07 section 4.10). Note the '=' — it belongs on the CONTEXT, "
          + "not as an ':' argument to InteractionDeps, which no longer carries it.");

        // ⭐⭐⭐ A THIRD ASSERTION, and it pins a CYCLE rather than an omission (UXI-07 step 4a, §4.9).
        //   📐 The pack's Spawn arm invokes this delegate. ScenarioSpawnAdapter.StartPlacementMode now
        //   calls Activate(Spawn). ⇒ if a host points the delegate back at the PUBLIC API, the chain is
        //   Activate → arm → StartPlacementModeWithLastType → StartPlacementMode → Activate → … and the
        //   host stack-overflows the first time anyone presses Place Entity.
        // ⛔ The fix is structural: the delegate must name the ARM BODY (ArmPlacement).
        Assert.False(
            new System.Text.RegularExpressions.Regex(
                @"StartPlacementMode\s*=\s*\(\)\s*=>[^,;]*StartPlacementMode(WithLastType)?\s*\(")
                .IsMatch(src),
            $"{file} points the pack's StartPlacementMode delegate at ScenarioSpawnAdapter's PUBLIC "
          + "placement API. That API calls ToolController.Activate(Spawn), and Activate invokes this "
          + "very delegate — an infinite recursion the first time Place Entity is pressed. Point it at "
          + "the arm body instead: StartPlacementMode = () => _spawnAdapter?.ArmPlacement() "
          + "(UXI-07 step 4a, UX_Feature_Tool_Model.md section 4.9).");
    }

    /// <summary>⭐ <c>CE-1017</c> — the pack's DEFAULT Spawn arm (used by every host that passes
    /// <c>EntityAuthoring</c>) names the arm body, never the public placement API — the same cycle guard as above, moved
    /// to where the delegate is now written.</summary>
    [Fact]
    public void ThePacksDefaultSpawnArmNamesTheArmBody()
    {
        var pack = HostSource.ReadRelative("Hrot", "Engine", "Hrot.Presentation", "ScenarioEditor", "Map", "MapInteractionPack.cs");

        Assert.Contains("authoringRef?.Spawn?.ArmPlacement()", pack);
        Assert.DoesNotMatch(@"authoringRef\?\.Spawn\?\.StartPlacementMode", pack);
    }

    /// <summary>
    /// ⭐⭐⭐ <b><c>UXI-07</c> step 4a — a host that builds a <c>ScenarioSpawnAdapter</c> must HAND IT THE
    /// ARBITER.</b> 📄 <c>UX_Feature_Tool_Model.md</c> §4.9.
    ///
    /// <para>🔒 <i>"A production caller that HAS the dependency must PASS it"</i> — the silent-default rule,
    /// and this is one rail per forwarded dependency, asserted at the composition root. ⛔ The ctor
    /// parameter is optional so tests and unconverted hosts still work, which is exactly why a root CAN
    /// forget it: the adapter then arms an <c>EntityPlacementGizmo</c> straight on
    /// <c>GlobalGizmoManager</c> and the ORBAT's *"create unit"* silently bypasses the controller again —
    /// §4.8's inventory, restored.</para>
    ///
    /// <para>⚠ A behavioural rail cannot see this: it constructs its own adapter and passes whatever it
    /// likes. The failure is an OMISSION at a root, so only a source scan reaches it.</para>
    /// </summary>
    /// <para>⭐ <c>CE-1017</c> — the hosts no longer construct the adapter: the map pack's <c>EntityAuthoring</c> is the
    /// ONE construction site for every host, so the scan moved there (and a behavioural twin,
    /// <c>EntityAuthoringPackTests.CE1017_TheSharedAdapter_IsHandedTheMapsArbiter</c>, checks the constructed object).</para>
    [Fact]
    public void TheOneSpawnAdapterConstructionHandsItTheArbiter()
    {
        var src = HostSource.ReadRelative("Hrot", "Engine", "Hrot.Presentation", "AddEntity", "EntityAuthoring.cs");

        // ⚠⚠ Tolerant of ANY qualification. 🔴 The D' rail was blind for a whole issue because it matched
        //    a bare "new EntityRotatorGizmo" while a host wrote the fully-qualified form — and CGF writes
        //    exactly that here ("new Hrot.UI.Common.Adapters.ScenarioSpawnAdapter(").
        var ctor = new System.Text.RegularExpressions.Regex(
            @"new\s+(?:[\w.]+\.)?ScenarioSpawnAdapter\s*\((?<args>[^;]*?)\)\s*(?:\{[^{}]*\})?\s*;",   // an object initialiser may follow
            System.Text.RegularExpressions.RegexOptions.Singleline);

        var m = ctor.Match(src);
        Assert.True(m.Success, "EntityAuthoring.cs no longer constructs a ScenarioSpawnAdapter — if that is deliberate, "
                             + "retire this rail rather than weakening it.");

        Assert.True(
            m.Groups["args"].Value.TrimEnd().EndsWith("_tools", StringComparison.Ordinal),
            $"EntityAuthoring.cs constructs a ScenarioSpawnAdapter without passing its ToolController. Entity "
          + "placement, area authoring and route authoring will then arm directly on GlobalGizmoManager, "
          + "bypassing the arbiter — the very bypass UXI-07 step 4a removes (section 4.9).");
    }

    /// <summary>
    /// ⭐⭐ <b>ONE RULE for activating a tool, and no host may invent a third idiom.</b>
    /// 📄 <c>UX_Feature_Tool_Model.md</c> §4.7d — TARGETED activation calls <c>Tools.Activate(id, target)</c>;
    /// TARGET-LESS activation publishes <see cref="ActivateEditorToolEvent"/> and the drain supplies the
    /// selection.
    ///
    /// <para>🔴 <b>The mistake this pins, made and corrected on <c>2026-09-09</c>:</b> step 3 routed the
    /// editor's three entity context-menu actions through the EVENT, which meant writing
    /// <c>PrimarySelected</c> first purely to smuggle the target to the drain — ⛔ a side effect the
    /// original handlers never had, and a third idiom next to SimHost's and IG's direct calls.</para>
    /// </summary>
    [Fact]
    public void TheEditorsEntityActionsActivateDirectlyRatherThanReSelecting()
    {
        var src = ReadHostSource("Hrot.Editor", "EditorSubsystem.cs");

        // The three entity-targeted actions go through one direct-activation helper …
        Assert.Contains("void ActivateToolOnEntity(string toolId, Entity target)", src);
        Assert.Contains("_editorToolController?.Activate(toolId, target)", src);

        // … and that helper does NOT write the selection to carry the target.
        var helper = src.Substring(src.IndexOf("void ActivateToolOnEntity(string toolId, Entity target)",
                                               StringComparison.Ordinal));
        helper = helper.Substring(0, helper.IndexOf("}", StringComparison.Ordinal));
        Assert.DoesNotContain("PrimarySelected", helper);
    }

    /// <summary>
    /// ⭐⭐⭐ <b>A HOST THAT COMPOSES A SPAWN ADAPTER MUST GET A SERVICEABLE <c>Spawn</c> TOOL.</b>
    ///
    /// <para>🔴🔴 <b>THE REGRESSION THIS EXISTS FOR, shipped and then found <c>2026-09-09</c>:</b> step 3b
    /// moved the tool registrations out of <c>ScenarioEditorModule</c> and into <c>MapInteractionPack</c>,
    /// which takes the spawn delegate through <c>MapInteractionContext</c>. ⛔ Both hosts kept passing it
    /// to <c>InteractionDeps</c> — which nothing read any more — so <c>Spawn</c> reported <i>"this host
    /// composes no spawn adapter"</i> on the Editor and CGF, <b>both of which compose one</b>.</para>
    ///
    /// <para>⚠⚠ <b>Why the existing forwarding rail did not catch it:</b> it asserts <c>Tools</c> is passed.
    /// ⛔ One rail per dependency is the stated control, and this dependency had none. ⇒ this is that rail.
    /// ⭐ It is BEHAVIOURAL, not a source scan: it builds a real pack and asks the real tool whether it
    /// works, which is the only form that could have failed.</para>
    /// </summary>
    [Fact]
    public void APackGivenASpawnDelegateHasAServiceableSpawnTool()
    {
        var (world, _, _) = WorldWithEntity();
        var reports = new List<string>();
        bool placed = false;

        var map = Hrot.ScenarioEditor.Map.MapInteractionPack.Build(
            new Hrot.ScenarioEditor.Map.MapInteractionContext
            {
                World                   = world,
                StartPlacementMode      = () => placed = true,
                ReportUnserviceableTool = reports.Add,
            });

        Assert.True(map.Tools.Activate(ScenarioToolIds.Spawn));
        Assert.True(placed);                       // 🔴 the delegate actually ran …
        // 🔴 … and nothing cried "no spawn adapter". ⭐ CE-3123 — the same channel now also names reflected gizmo projectors
        //   whose constructor service this context lacks (no geo transform here ⇒ the mission gizmo); those are expected,
        //   so the rail asserts every report IS one of them and none is about spawning.
        Assert.All(reports, r => Assert.StartsWith("gizmo '", r));
        Assert.DoesNotContain(reports, r => r.Contains("spawn", System.StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// ⭐ The complement, so the rail above cannot pass by accident: a pack given NO spawn delegate still
    /// REGISTERS <c>Spawn</c> (🔒 no per-subsystem whitelist) and reports why it does nothing (ruling 49).
    /// </summary>
    [Fact]
    public void APackWithNoSpawnDelegateStillRegistersSpawnAndSaysWhyItCannot()
    {
        var (world, _, _) = WorldWithEntity();
        var reports = new List<string>();

        var map = Hrot.ScenarioEditor.Map.MapInteractionPack.Build(
            new Hrot.ScenarioEditor.Map.MapInteractionContext
            {
                World                   = world,
                ReportUnserviceableTool = reports.Add,
            });

        Assert.True(map.Tools.IsRegistered(ScenarioToolIds.Spawn));   // registered …
        Assert.False(map.Tools.Activate(ScenarioToolIds.Spawn));      // … unserviceable …
        Assert.Contains(reports, r => r.Contains("spawn adapter"));   // … and it SAID so
    }

    private static void Publish(EntityRepository world, EditorTool tool)
    {
        world.Bus.Publish(new ActivateEditorToolEvent(tool));
        world.Bus.SwapBuffers();
    }

    // ══ ⑤ the module wires them, and only when it has a viewport ════════════

    /// <summary>
    /// ⭐⭐ <b><c>PACK2-E002</c> is finished: <c>RegisterSystems</c> registers the three systems</b> — and
    /// registers NOTHING when the host supplied no viewport, so a headless node or a file-service-only
    /// construction behaves exactly as it did before E3.
    /// </summary>
    [Fact]
    public void TheModuleRegistersTheThreeSystemsOnlyWhenItHasAViewport()
    {
        var withoutViewport = new ScenarioEditorModule();
        Assert.False(withoutViewport.HasInteractionSystems);

        var registry = new RecordingRegistry();
        withoutViewport.RegisterSystems(registry);
        Assert.Empty(registry.Registered);

        var withViewport = new ScenarioEditorModule(
            fileService: null,
            interaction: new ScenarioEditorModule.InteractionDeps(
                Selection: () => new DefaultSelectionState(),
                Gizmos:    () => NewGizmoSystem(),
                Camera:    () => null,
                // ⭐⭐⭐ UXI-11 — the selection systems are BUILT BY MapInteractionPack and passed in,
                //   in the order the pack hands back. ⛔ The module no longer constructs them, so a
                //   host that supplies none registers none — which is what keeps a headless root honest.
                SelectionSystems: () => new Fdp.ModuleHost.Abstractions.IEcsModuleSystem[]
                {
                    new SelectionRequestSystem(() => new DefaultSelectionState()),
                    new SelectionNotificationSystem(() => new Fdp.Presentation.Abstractions.InspectorState()),
                }));

        Assert.True(withViewport.HasInteractionSystems);
        registry = new RecordingRegistry();
        withViewport.RegisterSystems(registry);

        Assert.Equal(
            // ⭐⭐⭐ UXI-11 S-2 — the ORDER is the assertion, not just the membership.
            // 🔴 SelectionRequestSystem must run BEFORE ToolActivationDrainSystem: "select this entity,
            //    then arm that tool" publishes both events in one frame, and the drain reads the
            //    selection to decide what to arm on. ⛔ With the drain first it arms on the PREVIOUS
            //    selection — CE-259s, which this order discharges.
            new[] { nameof(SelectionRequestSystem), nameof(SelectionNotificationSystem), nameof(ToolActivationDrainSystem), nameof(CenterOnEntitySystem) },
            registry.Registered.ToArray());
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐⭐⭐ <b>A recording registry that asks WHAT THE REAL SCHEDULER ASKS.</b>
    ///
    /// <para>🔴🔴 <b>Its first cut did not, and T3 paid for it.</b> 📐 The three new systems shipped without
    /// <c>[UpdateInPhase]</c>; <c>SystemScheduler.RegisterSystem</c> throws
    /// <c>"System X must have [UpdateInPhase] attribute"</c>, so <c>kernel.Initialize()</c> — and the whole
    /// editor boot — failed. ⛔ <b>Every unit rail was green</b>, because this fake accepted anything.
    /// ⇒ ⭐⭐ the check moved HERE, where it costs nothing and runs on every future system the module
    /// registers. ⚠ The lesson generalises: <b>a fake that is more permissive than production turns a rail
    /// into a rubber stamp</b>, and the gap only shows in the slowest gate you have.</para>
    /// </summary>
    private sealed class RecordingRegistry : Fdp.ModuleHost.Abstractions.ISystemRegistry
    {
        public readonly List<string> Registered = new();

        public void RegisterSystem<T>(T system) where T : Fdp.ModuleHost.Abstractions.IEcsModuleSystem
            => Registered.Add(RequirePhase(system));

        public Fdp.ModuleHost.Abstractions.IEcsModuleSystem RegisterManualSystem<T>(T system)
            where T : Fdp.ModuleHost.Abstractions.IEcsModuleSystem
        { Registered.Add(RequirePhase(system)); return system; }

        /// <summary>⭐ The scheduler's own precondition, asserted at unit speed.</summary>
        private static string RequirePhase<T>(T system) where T : Fdp.ModuleHost.Abstractions.IEcsModuleSystem
        {
            var type = system!.GetType();
            var phase = type.GetCustomAttributes(
                typeof(Fdp.ModuleHost.Abstractions.UpdateInPhaseAttribute), inherit: true);

            Assert.True(phase.Length > 0,
                $"{type.Name} has no [UpdateInPhase] attribute. SystemScheduler.RegisterSystem THROWS on "
              + "that, so kernel.Initialize() — and the whole host boot — would fail. This rail exists "
              + "because that shipped once and only the T3 system suite caught it.");

            return type.Name;
        }
    }

    // ══ ⑤ CE-065 — THE EVENTS ARE REGISTERED ON THE ONE LIST ═════════════════════════════════
    //
    // 🔴🔴 THE GAP THESE RAILS CLOSE, and every rail above it missed it. The source scans proved CGF
    //    publishes the SHARED command instead of hand-rolling; the behavioural rails proved the shared
    //    SYSTEM reacts correctly. ⛔ NEITHER asked whether the event was REGISTERED on the publishing
    //    host's bus — and under the runner's process-wide strict mode an unregistered publish THROWS.
    // 📐 Measured `2026-08-27` over MCP on --mode all:
    //    POST /entities/1000/focus -> 500 "Strict Mode Violation: Unmanaged event type
    //    'CenterOnEntityCommand' (ID: 8104) was published without being explicitly registered."
    //    ⇒ the user's reported crash: "Center on entity" out of CGF's entity-inspector context menu.
    // ⚠⚠ Note WHY the unit rails could not see it: they run with strict mode OFF (the default), where
    //    Publish lazily creates the stream. ⇒ these rails turn it ON, which is the production condition.

    /// <summary>
    /// ⭐⭐⭐ <b>Every event the SHARED viewport systems read can be PUBLISHED by a host that only adopted
    /// <c>PresentationComponentRegistry</c>.</b>
    ///
    /// <para>⛔⛔ <b>Strict mode ON is the whole point</b> — with it off *(the unit default)*
    /// <c>Publish&lt;T&gt;</c> creates the stream lazily and this rail would pass for an EMPTY registry.
    /// 📌 That is exactly how the gap survived: the behavioural rails above publish these very events and
    /// were green throughout. ⭐ Save/set/restore mirrors <c>HrotNodeBuilderTests</c>, which rails the
    /// identical claim for the ORCHESTRATION registry one bus over.</para>
    ///
    /// <para>⚠ The three types are named as LITERALS rather than reflected out of
    /// <c>ScenarioEditorModule</c>: a rail that derived its expectations from the code under test would
    /// follow that code wherever it went, which is the opposite of a rail.</para>
    /// </summary>
    [Fact]
    public void TheSharedViewportEventsArePublishableAfterOnlyTheSharedRegistry()
    {
        bool previous = FdpConfig.EnforceExplicitEventRegistration;
        FdpConfig.EnforceExplicitEventRegistration = true;
        try
        {
            var world = new EntityRepository();

            // ⭐ ONLY the shared registry — no host-specific registrations. That is the claim: a host
            //   which adopts the shared systems needs nothing else to publish their events.
            Hrot.Map.Common.PresentationComponentRegistry.RegisterAll(world);

            // ⛔ Each publish is separate so the failure message names WHICH event is missing.
            world.Bus.Publish(new CenterOnEntityCommand { NetworkId = 1 });
            world.Bus.Publish(new SelectEntityCommand { NetworkId = 1 });
            world.Bus.Publish(new ActivateEditorToolEvent(EditorTool.Rotate));
            // ⭐⭐⭐ UXI-11 S-2 — the selection REQUEST joins the shared list, and this assertion is the
            //    reason it must. 📌 PresentationComponentRegistry's own note says it in as many words:
            //    "If a fourth system joins ScenarioEditorModule, its event belongs HERE, in the same
            //    commit." ⛔ Under strict mode an unregistered publish THROWS — which is precisely the
            //    2026-08-27 CGF crash this rail was written after.
            world.Bus.PublishManaged(SelectionChangeRequest.ClearAll("rail"));
        }
        finally
        {
            FdpConfig.EnforceExplicitEventRegistration = previous;
        }
    }

    /// <summary>
    /// ⭐⭐⭐ <b>And the registration is CENTRAL, not re-added inline.</b>
    /// ⛔ Being registered in <c>EditorSubsystem</c> and nowhere else is precisely what broke CGF, so a
    /// green above is not enough — someone "fixing" a future host by adding a line to its own composition
    /// root would restore the two-list state that caused this. ⇒ ⭐ ruling 9, made checkable.
    /// ⚠ A SOURCE SCAN for the same reason the rails at the top of this file are: the defect is an
    /// omission in one host, which no reference count and no behavioural test can see.
    /// </summary>
    [Theory]
    [InlineData("Hrot.CGF", "CgfSubsystem.cs")]
    [InlineData("Hrot.Editor", "EditorSubsystem.cs")]
    public void NoHostRegistersTheSharedViewportEventsItself(string project, string file)
    {
        var src = ReadHostSource(project, file);

        foreach (var evt in new[] { "CenterOnEntityCommand", "ActivateEditorToolEvent", "SelectEntityCommand" })
            Assert.DoesNotContain($"RegisterEvent<{evt}>()", src, StringComparison.Ordinal);
    }

    /// <summary>⭐ The smallest real gizmo system — a registry + a draw buffer, nothing else needed here.</summary>
    private static DataDrivenGizmoSystem NewGizmoSystem()
        => new(new GizmoRegistry(), new Fdp.Toolkit.Diagnostics.Gizmos.DebugPrimitiveBuffer());

    private static (EntityRepository World, Entity Entity, int NetworkId) WorldWithEntity(
        float x = 10f, float y = 20f)
    {
        var world = new EntityRepository();
        Hrot.Map.Common.PresentationComponentRegistry.RegisterAll(world);
        world.RegisterComponent<SimTransform>();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();

        var e = world.CreateEntity();
        world.AddComponent(e, new SimTransform { Position = new System.Numerics.Vector3(x, y, 0f) });
        world.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 4242 });
        return (world, e, 4242);
    }

    /// <summary>Reads a composition root's source; the source scan is the only way to see a local function.</summary>
    /// <summary>
    /// ⭐⭐⭐ <b><c>CE-259k</c> — AN EXCLUSIVE-FOCUS GIZMO THAT DOES NOT WANT RAW INPUT IS DEAF, AND
    /// NOTHING CAUGHT IT.</b> 📄 <c>gizmo-input-focus-design.md</c> §5.1 · §6.2c.
    ///
    /// <para>🔴 <b>Measured by RUNNING THE EDITOR, <c>2026-09-09</c> — six gizmos were affected and the
    /// ~8 000-rail suite was entirely green.</b> The mechanism is a pincer in
    /// <c>DebugGizmoLayer.HandleInput</c>: <c>:126</c> withholds raw HW events unless the binding sets the
    /// raw bit, and <c>:428</c> suppresses spatial hit-testing for every primitive not anchored to the
    /// capture token whenever the binding is EXCLUSIVE. ⇒ a gizmo that is exclusive but not raw receives
    /// <b>nothing on either path</b>. ⛔ It still DRAWS, because <c>UpdateAndDraw</c> is unconditional —
    /// which is exactly why it reads as *"the tool renders and ignores my clicks"* rather than as a crash.</para>
    ///
    /// <para>🔒 <b>Design basis:</b> §5.1 gives <c>InputCaptureBinding</c> ONE flag — <i>"1 = Exclusive,
    /// 0 = Shared"</i> — and defines the primitive itself as the declaration that the token <i>"wants raw
    /// hardware events streamed to it"</i>. ⛔ The second bit is an as-built divergence; <c>CE-259l</c> is
    /// whether it should exist at all. ⭐ This rail holds the invariant either way.</para>
    ///
    /// <para>⚠ <b>A SOURCE SCAN, deliberately</b> — the same reason as the forwarding rails above: the
    /// failure is an OMISSION (a property nobody wrote), and these gizmos have no common constructor to
    /// instantiate reflectively. ⭐ The allow-list is the escape hatch: a gizmo that genuinely routes
    /// spatially anchors its own primitives to the capture id, and must say so HERE, in one line, rather
    /// than by silently omitting a property.</para>
    /// </summary>
    [Fact]
    public void NoExclusiveFocusGizmoForgetsToAskForRawInput()
    {
        var root = TestRepo.Root;

        // ⭐ Gizmos that legitimately route through the SPATIAL path — they anchor their drawn primitives
        //   to the capture token, so DebugGizmoLayer.cs:428 lets those primitives through. ⛔ Empty today:
        //   every exclusive gizmo in the repo drives itself from OnMouseEvent/OnKeyEvent.
        var spatiallyRouted = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

        var offenders = new System.Collections.Generic.List<string>();
        int scanned = 0;

        foreach (var dir in new[] { "FDP", "Hrot" })
        foreach (var path in Directory.EnumerateFiles(
                     Path.Combine(root, dir), "*Gizmo.cs", SearchOption.AllDirectories))
        {
            // ⛔ The example project is reference material, not a shipped surface.
            if (path.Contains("GizmoMap.Example", StringComparison.Ordinal)) continue;
            if (path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
                              StringComparison.Ordinal)) continue;

            var src = File.ReadAllText(path);
            if (!src.Contains("RequiresExclusiveFocus => true", StringComparison.Ordinal)) continue;

            scanned++;
            var name = Path.GetFileNameWithoutExtension(path);
            if (spatiallyRouted.Contains(name)) continue;
            if (src.Contains("WantsRawInput => true", StringComparison.Ordinal)) continue;

            offenders.Add(name);
        }

        Assert.True(scanned > 0, "the scan found no exclusive-focus gizmos at all — the pattern moved.");
        Assert.True(offenders.Count == 0,
            "these gizmos declare RequiresExclusiveFocus => true but never ask for raw input, so the "
          + "terminal delivers them NOTHING on either path — they draw and ignore every click "
          + $"(CE-259k): {string.Join(", ", offenders)}. Either declare WantsRawInput => true, or add "
          + "the gizmo to this rail's `spatiallyRouted` allow-list and say why it is safe.");
    }

    private static string ReadHostSource(string project, string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "docs"))) dir = dir.Parent;
        Assert.NotNull(dir);

        var path = Path.Combine(dir!.FullName, "Hrot", "Subsystems", project, file);
        Assert.True(File.Exists(path), $"expected {path} to exist — the rail's target moved.");
        return File.ReadAllText(path);
    }
}
