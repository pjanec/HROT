using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Hrot.Common.Constants;
using Hrot.Core.Network;
using Hrot.Map.Definitions.Tkb;
using Hrot.ScenarioEditor.Map;
using Hrot.UI.Common.AddEntity;
using Xunit;

namespace Hrot.Presentation.Tests.AddEntity;

/// <summary>
/// ⭐ <c>CE-1017</c> — the map pack builds ONE entity-authoring surface for every host (spawn adapter, picker, Add Entity
/// action, canvas menu). 🔒 User: "Do we share unified code across simhost and cgf and ig and editor? We should."
/// 📄 docs/DESIGN_Add_Entity_Picker.md §5 "One wiring".
/// </summary>
public sealed class EntityAuthoringPackTests : IDisposable
{
    private readonly EntityRepository _world = new();
    private readonly TkbDatabase _tkb = new();
    private Hrot.Common.EntityCreation.EntityCreation Creation => _creation ??= Hrot.TestShared.TestEntityCreation.For(_world, _tkb);   // ⭐ CE-259ax — the PRODUCTION pack
    private Hrot.Common.EntityCreation.EntityCreation? _creation;

    public EntityAuthoringPackTests()
    {
        _world.RegisterComponent<SimTransform>();
        _world.RegisterComponent<NetworkIdentity>();
        NedTkbCatalog.RegisterAll(_tkb);
    }

    public void Dispose() => _world.Dispose();

    private MapInteraction Build(EntityAuthoringInputs? inputs) => MapInteractionPack.Build(new MapInteractionContext
    {
        World = _world,
        StartEnabled = true,
        EntityAuthoring = inputs,
    });

    private EntityAuthoringInputs Inputs(Func<Hrot.Common.EntityCreation.EntityCreation?>? creation = null)
        => new(() => _tkb, creation ?? (() => Creation));

    [Fact]
    public void CE1017_AHostThatCanAuthor_GetsTheWholeSurface_FromThePack()
    {
        var mi = Build(Inputs());

        Assert.NotNull(mi.EntityAuthoring);
        Assert.Same(mi.EntityAuthoring!.CanvasMenu, mi.CanvasMenu);
        Assert.Contains("Add Entity", mi.CanvasMenu.CurrentJson());
        foreach (int id in new[] { GlobalActionIds.AddEntityFriendly, GlobalActionIds.AddEntityHostile,
                                   GlobalActionIds.AddEntityNeutral, GlobalActionIds.AddMapGraphic })
            Assert.True(mi.Actions.TryGetHandler(id, out _));
        Assert.NotNull(mi.EntityAuthoring.Pickers);                         // the pack's own registry
        Assert.Same(mi.EntityAuthoring.Spawn, mi.EntityAuthoring.Spawn);    // ONE adapter, built once
    }

    [Fact]
    public void CE4142_GL4_ThePack_ForwardsTheGalleryData_ToTheAddEntityAction()
    {
        var gallery = EntityTypeCatalogTests.ShippedGallery();
        var withData = Build(Inputs() with { Gallery = () => gallery });
        var request = withData.EntityAuthoring!.AddEntity.RequestFor(GlobalActionIds.AddEntityFriendly);
        Assert.NotNull(request!.GroupSidebar);                         // a host that HAS the gallery data shows the gallery

        var without = Build(Inputs() with { Gallery = () => null });
        Assert.Null(without.EntityAuthoring!.AddEntity.RequestFor(GlobalActionIds.AddEntityFriendly)!.GroupSidebar);   // none ⇒ the tree
    }

    [Fact]
    public void CE1017_AHostThatCannotAuthor_StillGetsACanvasMenu_WithoutAddEntity()
    {
        var mi = Build(null);

        Assert.Null(mi.EntityAuthoring);
        Assert.DoesNotContain("Add Entity", mi.CanvasMenu.CurrentJson());
        Assert.Contains("Measurement Tool", mi.CanvasMenu.CurrentJson());
        Assert.False(mi.Actions.TryGetHandler(GlobalActionIds.AddEntityHostile, out _));
    }

    [Fact]
    public void CE1017_TheSpawnAdapter_WaitsForTheRequestQueue_AndTheMenuFollows()
    {
        Hrot.Common.EntityCreation.EntityCreation? queue = null;   // the creation pack is composed after the map
        var mi = Build(Inputs(() => queue));

        Assert.Null(mi.EntityAuthoring!.Spawn);
        Assert.DoesNotContain("Add Entity", mi.CanvasMenu.CurrentJson());

        queue = Creation;

        Assert.NotNull(mi.EntityAuthoring.Spawn);
        Assert.Contains("Add Entity", mi.CanvasMenu.CurrentJson());
    }

    [Fact]
    public void CE1017_TheSpawnTool_ArmsThroughTheSameSharedAdapter()
    {
        var mi = Build(Inputs());

        Assert.True(mi.Tools.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.Spawn));
    }

    [Fact]
    public void CE1017_TheSharedAdapter_IsHandedTheMapsArbiter()
    {
        var mi = Build(Inputs());
        Assert.False(mi.Tools.IsRegistered(Hrot.ScenarioEditor.Tools.ScenarioToolIds.PlaceArea));

        _ = mi.EntityAuthoring!.Spawn;   // the adapter registers its authoring tools on the arbiter it was handed

        Assert.True(mi.Tools.IsRegistered(Hrot.ScenarioEditor.Tools.ScenarioToolIds.PlaceArea));
    }

    [Fact]
    public void CE1017_AHostShellRegistry_IsAdopted_NotDuplicated()
    {
        var shell = EntityAuthoring.CreatePickers();
        var mi = Build(Inputs() with { HostPickers = () => shell });

        Assert.Same(shell, mi.EntityAuthoring!.Pickers);
    }

    /// <summary>
    /// ⭐⭐ CE-18000 (docs/DESIGN_Simulated_User_Input.md §7.2a) — an OPEN picker is ADDRESSABLE BY NAME, because the ONE picker factory
    /// registers it as a window-name source. 📌 Found walking tutorial T8a: <c>focus {"window":"New Scenario"}</c> 404'd for five frames
    /// while the picker was open as <c>New Scenario##picker</c>, and the suffix could only be learnt by reading engine source.
    /// 🔴 Red-proof (compiles): drop the <c>AddWindowNameSource</c> call from <c>EntityAuthoring.CreatePickers</c> ⇒ the open picker's name
    /// is absent and this rail fails — which is the whole gap.
    /// </summary>
    [Fact]
    public void CE18000_AnOpenPicker_IsNamedAmongTheAddressableWindows_ByConstruction()
    {
        Fdp.Presentation.Raylib.ImGuiElements.ClearWindowNameSources();
        try
        {
            var pickers = EntityAuthoring.CreatePickers();

            // ⛔ closed: the factory's source must report NOTHING, never a stale name
            Assert.DoesNotContain(Fdp.Presentation.Raylib.ImGuiElements.AddressableWindows(), w => w.Name.Contains("##picker"));

            pickers.OpenPicker(new NodeEditor.UI.Picker.PickerRequest
            {
                ContextKey = "ce18000.test",
                Title = "New Scenario",
                ItemsProvider = () => System.Array.Empty<NodeEditor.UI.Picker.PickerEntry>(),
            }, _ => { });

            var names = Fdp.Presentation.Raylib.ImGuiElements.AddressableWindows();

            Assert.Contains(names, w => w.Name == "New Scenario##picker");   // ⭐ the exact name /ui/imgui/* needs
            Assert.Contains(names, w => w.Source == "asset picker");         // ⭐ and it says where it came from
        }
        finally { Fdp.Presentation.Raylib.ImGuiElements.ClearWindowNameSources(); }
    }

    /// <summary>
    /// ⭐⭐ CE-18005 / CE-18006 (§7.2a) — the ONE save-as factory names the dialog AND publishes its state, so a refused confirm says why.
    /// 🔴 Red-proof (compiles): drop the <c>FrameObserver =</c> line from <c>SaveAsBrowsers.Create</c> ⇒ the closed model is never
    /// published and this rail fails.
    /// </summary>
    [Fact]
    public void CE18006_TheSaveAsDialog_PublishesItsState_IncludingWhyAConfirmWouldBeRefused()
    {
        bool capture = Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.CaptureEnabled;
        Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.CaptureEnabled = true;
        Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.ClearCaptured();
        Fdp.Presentation.Raylib.ImGuiElements.ClearWindowNameSources();
        try
        {
            var dialog = SaveAsBrowsers.Create();
            Assert.NotNull(dialog.FrameObserver);                       // ⭐ wired by the one factory

            SaveAsDialogPanel.Publish(dialog);                          // closed
            var closed = Assert.IsType<SaveAsDialogPanelViewModel>(
                Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.TryGet(SaveAsDialogPanel.PanelIdLiteral));
            Assert.False(closed.IsOpen);
            Assert.Null(closed.WindowName);

            dialog.Open(new NodeEditor.UI.Dialogs.SaveAsRequest
            {
                Title = "New Scenario",
                InitialName = "tut-8a-apc-dropoff",
                ConfirmLabel = "Create",
                GetFolderTree = () => new NodeEditor.UI.Picker.CategoryNode("", System.Array.Empty<NodeEditor.UI.Picker.CategoryNode>()),
                // ⭐ the very case that cost the walk an hour: the name is already taken
                NameExists = (_, _) => true,
                ValidateName = n => n.Length == 0 ? "a name is needed" : null,
            }, _ => { });
            SaveAsDialogPanel.Publish(dialog);

            var open = Assert.IsType<SaveAsDialogPanelViewModel>(
                Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.TryGet(SaveAsDialogPanel.PanelIdLiteral));
            Assert.True(open.IsOpen);
            Assert.Equal("New Scenario" + NodeEditor.UI.Dialogs.SaveAsBrowserDialog.WindowIdSuffix, open.WindowName);
            Assert.Equal("tut-8a-apc-dropoff", open.Name);
            Assert.Equal("Create", open.ConfirmLabel);
            Assert.True(open.PendingOverwrite);     // ⭐⭐ the answer to "why did Enter do nothing?"
            Assert.True(open.IsValid);              // the name is well-formed; it is the DUPLICATE that blocks

            // ⭐ and the name is addressable by a walker
            Assert.Contains(Fdp.Presentation.Raylib.ImGuiElements.AddressableWindows(),
                w => w.Name == "New Scenario" + NodeEditor.UI.Dialogs.SaveAsBrowserDialog.WindowIdSuffix);
        }
        finally
        {
            Fdp.Presentation.Raylib.ImGuiElements.ClearWindowNameSources();
            Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.ClearCaptured();
            Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.CaptureEnabled = capture;
        }
    }

    /// <summary>
    /// ⭐⭐ CE-18002 (§7.2a) — the ONE picker factory also wires the PANEL publisher, so every host that draws a picker publishes what it
    /// is showing. 🔴 Red-proof (compiles): drop the <c>FrameObserver =</c> line from <c>EntityAuthoring.CreatePickers</c> ⇒ red.
    /// </summary>
    [Fact]
    public void CE18002_TheOnePickerFactory_WiresThePanelPublisher_ByConstruction()
        => Assert.NotNull(EntityAuthoring.CreatePickers().FrameObserver);

    /// <summary>
    /// ⭐⭐ CE-18002 — an OPEN picker publishes its ImGui window name and its title, so a walker reads the dialog instead of guessing.
    /// ⚠ The ROWS come from the tree as last DRAWN, so a headless rail sees none — this asserts the identity half, which is what the
    /// walk was blocked on; the rows are covered live (the walk's own measurement).
    /// </summary>
    [Fact]
    public void CE18002_AnOpenPicker_IsPublishedAsAPanel_WithTheNameAWalkerMustAddress()
    {
        bool capture = Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.CaptureEnabled;
        Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.CaptureEnabled = true;
        Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.ClearCaptured();
        try
        {
            var pickers = EntityAuthoring.CreatePickers();

            // ⛔ closed first: "no picker is open" must be PUBLISHED, never silence (silence means "not instrumented")
            AssetPickerPanel.Publish(pickers);
            var closed = Assert.IsType<AssetPickerPanelViewModel>(
                Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.TryGet(AssetPickerPanel.PanelIdLiteral));
            Assert.False(closed.IsOpen);
            Assert.Null(closed.WindowName);

            pickers.OpenPicker(new NodeEditor.UI.Picker.PickerRequest
            {
                ContextKey = "ce18002.test",
                Title = "New Scenario",
                ItemsProvider = () => System.Array.Empty<NodeEditor.UI.Picker.PickerEntry>(),
            }, _ => { });
            AssetPickerPanel.Publish(pickers);

            var open = Assert.IsType<AssetPickerPanelViewModel>(
                Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.TryGet(AssetPickerPanel.PanelIdLiteral));
            Assert.True(open.IsOpen);
            Assert.Equal("New Scenario##picker", open.WindowName);   // ⭐ the addressing key, read from the UI
            Assert.Equal("New Scenario", open.Title);
            Assert.Equal(AssetPickerPanel.PanelKindLiteral, open.PanelKind);
        }
        finally
        {
            Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.ClearCaptured();
            Fdp.Diagnostics.Contracts.Panels.PanelSnapshot.CaptureEnabled = capture;
        }
    }
}
