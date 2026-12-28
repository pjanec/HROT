using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Presentation.Forms;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Common.Actions;
using Hrot.Common.Constants;
using Hrot.Map.Common;
using Hrot.Presentation.Forms;
using Fdp.Toolkit.Replication;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Shell;

/// <summary>
/// ⭐⭐ SD-S5e (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10b D-173, mockup <c>designs/devices/mockups/devices-equip.svg</c> panels 27 / 28) — the two Equip
/// entries built so far, over the backend's <c>DeviceEquip</c> (never a write of their own): the map's <b>Equip ▸</b> (a header with the room left, one row per device
/// type, every row greyed with the backend's reason when the kit is full) and the Unit form's <b>Kit</b> list (a row per carried device, <i>Take away</i>, the footer).
/// </summary>
public sealed class DeviceEquipUiTests : IDisposable
{
    private readonly EntityRepository _w = new();
    private readonly ITkbDatabase _tkb = HrotEnvironment.CreateTkb();
    private int _next = 700;

    public DeviceEquipUiTests()
    {
        HrotSharedComponentRegistry.RegisterAll(_w);
        foreach (var reg in new Action[] {
            () => { if (!_w.IsComponentTypeRegistered<EntityInfo>()) _w.RegisterComponent<EntityInfo>(); },
            () => { if (!_w.IsComponentTypeRegistered<NetworkIdentity>()) _w.RegisterComponent<NetworkIdentity>(); } }) reg();
        _w.SetSingletonManaged(_tkb);
        HrotForms.EnsureRegistered();
    }

    public void Dispose() => _w.Dispose();

    /// <summary>An entity of <paramref name="type"/> as its translators make it (a carrier's stations, a device's DeviceInfo), named, with a network id.</summary>
    private Entity Of(long type, string name)
    {
        var e = _w.CreateEntity();
        var t = _tkb.GetByType(type)!;
        new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(_w, e, t);
        new DeviceTkbTranslator().Inject(_w, e, t);
        _w.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        _w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)type });
        _w.AddComponent(e, new EntityInfo { Name = new FixedString64(name) });
        _w.AddComponent(e, new NetworkIdentity { Value = _next++ });
        return e;
    }

    /// <summary><paramref name="device"/> in <paramref name="man"/>'s kit seat <paramref name="seat"/> (what a saved scenario holds: the list + the tag).</summary>
    private void InKit(Entity man, Entity device, int seat)
    {
        var b = _w.GetComponentRO<PassengerBuffer>(man); b.Passengers[seat] = device; _w.SetComponent(man, b);
        _w.AddComponent(device, new IsEmbarkedTag { VehicleEntity = man, Seat = (byte)seat, Mode = CarryMode.Carried });
    }

    private int[] KitSeats(Entity man)
    {
        var seats = new List<int>();
        ref readonly var st = ref _w.GetComponentRO<CarrierStations>(man);
        for (int i = 0; i < PassengerBuffer.Capacity; i++) if (st.IsStation(i) && (st.Seats[i].Accepts & (byte)MountKinds.Device) != 0) seats.Add(i);
        return seats.ToArray();
    }

    [Fact]
    public void D173_TheMapsEquip_ListsTheDeviceTypes_UnderAHeaderWithTheRoomLeft()
    {
        var man = Of(TkbEntityTypes.Infantry_Rifleman, "Rifleman 2");
        var menu = DeviceMenu.Submenu(_w, man);
        Assert.NotNull(menu);
        Assert.Equal("Equip", menu!.Label);
        var rows = menu.Children!;
        int kit = KitSeats(man).Length;
        Assert.True(kit >= 1, "anti-vacuity: a rifleman has kit stations");
        Assert.Equal($"Into his kit ({kit} of {kit} free)", rows[0].Label);
        Assert.False(rows[0].Enabled ?? true);
        var types = DeviceMenu.Types(_tkb);
        Assert.Equal(types.Count + 1, rows.Length);
        Assert.Contains(types, t => t.Type == TkbEntityTypes.Device_LaserRangefinder);
        for (int i = 0; i < types.Count; i++)
        {
            Assert.Equal(GlobalActionIds.EquipDeviceBase + i, rows[i + 1].Id);
            Assert.Null(rows[i + 1].Enabled);                                              // room: every type offered
            Assert.StartsWith("device/", rows[i + 1].Icon);
            Assert.True(DeviceMenu.TryTypeOf(_tkb, rows[i + 1].Id, out long t) && t == types[i].Type);
        }
    }

    [Fact]
    public void D173_AFullKit_GreysEveryRow_WithTheBackendsReason()
    {
        var man = Of(TkbEntityTypes.Infantry_Rifleman, "Rifleman 2");
        var seats = KitSeats(man);
        foreach (int s in seats) InKit(man, Of(TkbEntityTypes.Device_Binoculars, "Binoculars"), s);
        var rows = DeviceMenu.Submenu(_w, man)!.Children!;
        Assert.Equal($"Into his kit (0 of {seats.Length} free)", rows[0].Label);
        Assert.All(rows.Skip(1), r => { Assert.False(r.Enabled ?? true); Assert.Equal($"kit full — {seats.Length} of {seats.Length}", r.Tooltip); });
    }

    [Fact]
    public void D173_AVehicleWithNoDeviceStation_OffersNoEquip()
        => Assert.Null(DeviceMenu.Submenu(_w, Of(TkbEntityTypes.Tank_M1Abrams, "Tank")));

    private static FormList Kit => HrotForms.Unit.Lists.Single(l => l.Label == "Kit");

    /// <summary>D-173 ① (panel 28) — the Kit list: a row per carried device (Kit 1, Kit 2 · its name), the footer counting the free kit stations, <i>Take away</i>
    /// offered on each row; a man with nothing carried lists nothing and still says how much room he has. 🔴 Red-proof: <c>FillKit</c> adding nothing ⇒ red.</summary>
    [Fact]
    public void D173_TheKitList_ListsHisDevices_AndCountsTheFreeStations()
    {
        var man = Of(TkbEntityTypes.Infantry_Rifleman, "Rifleman 2");
        var seats = KitSeats(man);
        var rows = new List<FormListItem>();
        Kit.Fill(_w, man, rows);
        Assert.Empty(rows);
        Assert.Equal($"{seats.Length} of {seats.Length} kit stations free", Kit.Footer!(_w, man));
        InKit(man, Of(TkbEntityTypes.Device_LaserRangefinder, "Laser rangefinder"), seats[0]);
        InKit(man, Of(TkbEntityTypes.Device_Binoculars, "Binoculars"), seats[1]);
        rows.Clear();
        Kit.Fill(_w, man, rows);
        Assert.Equal(new[] { "Kit 1", "Kit 2" }, rows.Select(r => r.Role));
        Assert.Equal(new[] { "Laser rangefinder", "Binoculars" }, rows.Select(r => r.Who.ToString()));
        Assert.Equal($"{seats.Length - 2} of {seats.Length} kit stations free", Kit.Footer!(_w, man));
        Assert.Equal("Take away", Kit.RemoveLabel);
        Assert.NotNull(Kit.Remove);
    }

    private static FormField Row(string label) => DeviceForm.Decl.Fields.Single(f => f.Label == label);

    /// <summary>D-175 / D-182 / D-183 (panel 30) — the Device form: offered for a device only; <i>Type</i> names the type and its TKB id, <i>Where</i> says the kit seat;
    /// <i>Sends to</i>'s combo lists the scenario's OTHER devices (a carried one is not on the map — the combo reaches it); <i>Stacked on</i> lists only the devices with a free
    /// stacking station that takes this one; <i>Receives from</i> names the device whose link names this one; a device that controls nothing says so.
    /// 🔴 Red-proof: <c>OtherDevices</c> not skipping the device itself ⇒ red.</summary>
    [Fact]
    public void D175_TheDeviceForm_NamesTypeAndPlace_AndItsCombosListOnlyDevices()
    {
        var man = Of(TkbEntityTypes.Infantry_Rifleman, "Rifleman 2");
        var seats = KitSeats(man);
        var rf = Of(TkbEntityTypes.Device_LaserRangefinder, "Laser rangefinder");
        var bino = Of(TkbEntityTypes.Device_Binoculars, "Binoculars");
        InKit(man, rf, seats[0]); InKit(man, bino, seats[1]);
        Assert.True(DeviceForm.Decl.OffersFor(_w, rf));
        Assert.False(DeviceForm.Decl.OffersFor(_w, man));
        Assert.Equal("Laser rangefinder  (TKB 640)", Row("Type").ReadText!(_w, rf).ToString());
        Assert.Equal("Rifleman 2, Kit 2", Row("Where").ReadText!(_w, bino).ToString());
        Span<Entity> c = stackalloc Entity[16];
        int n = Row("Sends to").EntityChoices!(_w, rf, c);
        var candidates = c.Slice(0, n).ToArray();
        Assert.Contains(bino, candidates);
        Assert.DoesNotContain(rf, candidates);
        Assert.DoesNotContain(man, candidates);
        Assert.Equal("Binoculars - Rifleman 2", Row("Sends to").EntityChoiceName!(_w, bino));
        Assert.Equal("(none)", Row("Receives from").ReadText!(_w, bino).ToString());
        _w.AddComponent(rf, DeviceLinks.To(new EntityRef(_w.GetComponentRO<NetworkIdentity>(bino).Value)));
        Assert.Equal("Binoculars", Row("Sends to").ReadText!(_w, rf).ToString());
        Assert.Equal("Laser rangefinder - Rifleman 2", Row("Receives from").ReadText!(_w, bino).ToString());
        n = Row("Stacked on").EntityChoices!(_w, bino, c);
        Assert.All(c.Slice(0, n).ToArray(), h => Assert.True(_w.HasComponent<DeviceInfo>(h), "only devices can be stacked on"));
        Assert.True(Row("Controls").Has!(_w, rf), "a rangefinder controls nothing — the row says so");
        Assert.False(Row("Controls 1").Has!(_w, rf));
    }

    /// <summary>⭐ CE-6666 — a CONTROL device with no <c>ControlledEntities</c> yet (a console just equipped: the first write adds it) offers its Controls picks,
    /// not "this device controls nothing". 🔴 Red-proof: <c>Controls</c> answering only for the component ⇒ red.</summary>
    [Fact]
    public void CE6666_AFreshlyEquippedConsole_OffersItsControlsPicks()
    {
        var console = Of(TkbEntityTypes.Device_RwsConsole, "RWS console");
        Assert.False(_w.HasComponent<Fdp.Toolkit.Behavior.Devices.ControlledEntities>(console));   // anti-vacuity
        Assert.True(Row("Controls 1").Has!(_w, console));
        Assert.False(Row("Controls").Has!(_w, console));
        Assert.Equal("", Row("Controls 1").ReadText!(_w, console).ToString());

        // the 9S415 box is not a "control unit" type but it commands a Malyutka from a man's kit; mounted on a launcher a sight needs none
        var man = Of(TkbEntityTypes.Infantry_Rifleman, "Observer");
        var box = Of(TkbEntityTypes.Device_MalyutkaBox, "9S415");
        InKit(man, box, KitSeats(man)[0]);
        Assert.True(Row("Controls 1").Has!(_w, box));
        var launcher = Of(TkbEntityTypes.WeaponSystem_TowTripodSight, "TOW");
        var sight = Of(TkbEntityTypes.Device_AtgmSight, "Sight unit");
        _w.AddComponent(sight, new IsEmbarkedTag { VehicleEntity = launcher, Seat = 2, Mode = CarryMode.Seated });
        Assert.False(Row("Controls 1").Has!(_w, sight));
    }

    /// <summary>⭐ SD-S5e — the Unit form's label column holds EVERY list's row words (Kit 1, Hands, Second man): the word arrays are built before the declaration
    /// that reads them. 🔴 Red-proof: measured red before the fix — static initialisers run in file order and the arrays sat below <c>Unit</c> (RowLabels null).</summary>
    [Fact]
    public void D173_TheUnitFormsLabelColumn_HoldsEveryListsRowWords()
    {
        Assert.All(HrotForms.Unit.Lists.Where(l => l.Label is "Kit" or "Carries" or "Carried by" or "Second man"), l => Assert.NotNull(l.RowLabels));
        Assert.Contains("Kit 1", HrotForms.Unit.Labels);
        Assert.Contains("Hands", HrotForms.Unit.Labels);
        Assert.Contains("Second man", HrotForms.Unit.Labels);
    }

    private static FormList Stations => HrotForms.CrewAndCargo.Lists.Single(l => l.Label == "Device stations");

    /// <summary>D-173 ① ② / D-174 (panels 28, 29) — <i>Equip…</i> on the Kit list and <i>Mount device…</i> on Crew &amp; cargo are TYPE adds into the ONE
    /// <c>DeviceEquip.Equip</c>, opening the gallery on Devices; each list is shown only for a host with a device station (a rifleman's kit, the observer HMMWV) —
    /// not for a tank. A full kit refuses with the backend's own reason. 🔴 Red-proof: <c>HasDeviceStations</c> answering true ⇒ red.</summary>
    [Fact]
    public void D174_EquipAndMountDevice_AreTypeAddsIntoTheOneEquip_OnlyWhereThereIsAStation()
    {
        var man = Of(TkbEntityTypes.Infantry_Rifleman, "Rifleman 2");
        var tank = Of(TkbEntityTypes.Tank_M1Abrams, "Tank");
        var observer = Of(TkbEntityTypes.Truck_HMMWV_Observer, "Observer");
        Assert.Equal(("Equip...", "Devices", "Equip"), (Kit.AddLabel, Kit.TypeGroup, Kit.TypeAction));
        Assert.Equal(("Mount device...", "Devices", "Mount"), (Stations.AddLabel, Stations.TypeGroup, Stations.TypeAction));
        Assert.True(Kit.Has!(_w, man));
        Assert.False(Kit.Has!(_w, tank));
        Assert.False(Stations.Has!(_w, tank));
        Assert.True(Stations.Has!(_w, observer));
        Assert.Null(Kit.AddType!(_w, man, TkbEntityTypes.Device_Binoculars));   // sent — the creation lands through the edit journal
        var seats = KitSeats(man);
        for (int i = 0; i < seats.Length; i++) InKit(man, Of(TkbEntityTypes.Device_Binoculars, "B" + i), seats[i]);
        Assert.Equal($"kit full — {seats.Length} of {seats.Length}", Kit.AddType!(_w, man, TkbEntityTypes.Device_Binoculars));
    }

    private sealed class FakeTypes
    {
        public (string? Group, string Title, string Action)? Asked;
        public long Answer;
        public bool Open(string? g, string t, string a, Action<long> chosen) { Asked = (g, t, a); chosen(Answer); return true; }
    }

    /// <summary>D-174 — the type choice travels the ONE pick broker: it reaches the host's chooser with the list's group / title / action, lands for the asking
    /// path only, once; a form's scoped view forwards it (a scoped form would otherwise never see it). 🔴 Red-proof: <c>ScopedMapPickContext</c> not forwarding ⇒ red.</summary>
    [Fact]
    public void D174_TheTypeChoice_TravelsTheOneBroker_ForTheAskingPathOnce()
    {
        var types = new FakeTypes { Answer = TkbEntityTypes.Device_Binoculars };
        var broker = new Hrot.Presentation.Facades.MapPickBroker(() => null);
        Assert.False(broker.CanPickTypes);
        broker.TypeList = types.Open;
        var scoped = new Fdp.Presentation.Editing.ScopedMapPickContext(broker, "$.form1");
        Assert.True(scoped.CanPickTypes);
        scoped.RequestTypePick("$.list0", "Devices", "Equip a device", "Equip");
        Assert.Equal(("Devices", "Equip a device", "Equip"), types.Asked!.Value);
        Assert.False(scoped.TryConsumeTypePick("$.list1", out _));
        Assert.True(scoped.TryConsumeTypePick("$.list0", out long t));
        Assert.Equal(TkbEntityTypes.Device_Binoculars, t);
        Assert.False(scoped.TryConsumeTypePick("$.list0", out _));   // consumed
    }

    /// <summary>D-173 ① / D-174 / D-175 in a real frame (panels 28, 30): the Unit form draws the Kit list for a rifleman (rows, footer) and the type choice the
    /// broker holds for that list is consumed by the DRAW into the one <c>DeviceEquip.Equip</c> (no refusal shown); the Device form draws for a kit device. ⭐ Renders
    /// <c>kit-list.png</c> / <c>device-form.png</c> under <c>HROT_RAIL_SHOTS</c> for the mockup side-by-side. 🔴 Red-proof: <c>FormView</c> not consuming the type pick ⇒
    /// the choice is still pending after the draw ⇒ red.</summary>
    [SkippableFact]
    public void D173_TheKitListAndTheDeviceForm_DrawInAFrame_AndADrawConsumesTheTypeChoice()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        var man = Of(TkbEntityTypes.Infantry_Rifleman, "Rifleman 2");
        var seats = KitSeats(man);
        var rf = Of(TkbEntityTypes.Device_LaserRangefinder, "Laser rangefinder");
        InKit(man, rf, seats[0]); InKit(man, Of(TkbEntityTypes.Device_Binoculars, "Binoculars"), seats[1]);
        int kit = -1; for (int i = 0; i < HrotForms.Unit.Lists.Count; i++) if (HrotForms.Unit.Lists[i].Label == "Kit") kit = i;
        var types = new FakeTypes { Answer = TkbEntityTypes.Device_Binoculars };
        var broker = new Hrot.Presentation.Facades.MapPickBroker(() => null) { TypeList = types.Open };
        broker.RequestTypePick("form.unit.list" + kit, "Devices", "Equip a device", "Equip");   // the person chose Binoculars in the gallery
        var view = new FormView { Pick = broker };
        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(700, 760);
        frame.StepN(3, () =>
        {
            ImGuiNET.ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGuiNET.ImGui.SetNextWindowSize(new Vector2(460, 740));
            ImGuiNET.ImGui.Begin("Details##kit");
            view.Draw(HrotForms.Unit, _w, new[] { man }, editable: true);
            ImGuiNET.ImGui.End();
        });
        Assert.False(broker.TryConsumeTypePick("form.unit.list" + kit, out _));   // the draw took it
        Assert.Null(view.ListProblem(kit));                                        // and Equip sent it
        Assert.Equal(2, view.ListRows.Count(r => r == "Laser rangefinder" || r == "Binoculars"));   // in the Kit list ONLY — Carries leaves the kit devices out
        string? dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : null;
        if (dir != null) frame.Screenshot(System.IO.Path.Combine(dir, "kit-list.png"));
        var dview = new FormView { Pick = broker };
        frame.StepN(3, () =>
        {
            ImGuiNET.ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGuiNET.ImGui.SetNextWindowSize(new Vector2(460, 740));
            ImGuiNET.ImGui.Begin("Details##device");
            dview.Draw(DeviceForm.Decl, _w, new[] { rf }, editable: true);
            ImGuiNET.ImGui.End();
        });
        Assert.Contains("Sends to = (none)", dview.Rows);      // ⭐ the choice rows are DRAWN (they read as text, not as a number)
        Assert.Contains("Sends to (2) = (none)", dview.Rows);
        Assert.Contains("Stacked on = (not stacked)", dview.Rows);
        if (dir != null) frame.Screenshot(System.IO.Path.Combine(dir, "device-form.png"));
    }

    /// <summary>⭐⭐ CE-18037 (tutorial T34) — a FRESHLY EQUIPPED ground station, never paired (it has no <c>ControlledEntities</c>), offers its Controls rows, reading (none): its TYPE says
    /// it controls. A control unit too; a rangefinder still says it controls nothing. 🔴 Red-proof: <c>Controls</c> asking only for the component ⇒ red (the shipped defect).</summary>
    [Fact]
    public void CE18037_AStationNeverPaired_OffersItsControlsRows()
    {
        foreach (long type in new long[] { TkbEntityTypes.Device_DroneStation, TkbEntityTypes.Device_RwsConsole })
        {
            var d = Of(type, "Console");
            Assert.False(_w.HasComponent<ControlledEntities>(d), "anti-vacuity: nothing paired it yet");
            Assert.True(Row("Controls 1").Has!(_w, d));
            Assert.False(Row("Controls").Has!(_w, d), "it must not say it controls nothing");
            Assert.Equal("", Row("Controls 1").ReadText!(_w, d).ToString());
        }
        Assert.False(Row("Controls 1").Has!(_w, Of(TkbEntityTypes.Device_LaserRangefinder, "Laser rangefinder")));
    }

    /// <summary>⭐ CE-18038 (tutorial T34; D-175 "opened by selecting a Kit row") — a CLICK on a Kit row, in a real frame, publishes the one selection command for the DEVICE. 🔴 Red-proof: <c>FormView</c> not calling <c>Open</c> ⇒ red.</summary>
    [SkippableFact]
    public void CE18038_AClickOnAKitRow_SelectsTheDevice()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        if (!_w.Bus.IsRegistered<Hrot.Common.Events.SelectEntityCommand>()) _w.RegisterEvent<Hrot.Common.Events.SelectEntityCommand>();
        var man = Of(TkbEntityTypes.Infantry_Rifleman, "Rifleman 2");
        var station = Of(TkbEntityTypes.Device_DroneStation, "Drone station");
        InKit(man, station, KitSeats(man)[0]);
        var form = new FormDecl { Id = "form.kitonly", Title = "Kit", Fields = Array.Empty<FormField>(), Lists = new[] { Kit } };
        var view = new FormView();
        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(500, 300);
        void Step(Action<ImGuiNET.ImGuiIOPtr>? input)
            => frame.StepN(1, () =>
            {
                input?.Invoke(ImGuiNET.ImGui.GetIO());
                ImGuiNET.ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGuiNET.ImGui.SetNextWindowSize(new Vector2(460, 260));
                ImGuiNET.ImGui.Begin("Details##kitclick");
                view.Draw(form, _w, new[] { man }, editable: true);
                ImGuiNET.ImGui.End();
            });
        Step(null); Step(null);
        Assert.True(NodeEditor.Core.Widgets.KitProbe.TryGet(NodeEditor.Core.Widgets.KitProbe.ListBody, out var min, out var max));
        var at = (min + max) * 0.5f;
        void Pos(ImGuiNET.ImGuiIOPtr io) { Raylib_cs.Raylib.SetMousePosition((int)at.X, (int)at.Y); io.AddMousePosEvent(at.X, at.Y); }
        Step(Pos); Step(Pos);
        Step(io => { Pos(io); io.AddMouseButtonEvent(0, true); });
        Step(io => { Pos(io); io.AddMouseButtonEvent(0, false); });
        Step(Pos); Step(Pos);
        _w.Bus.SwapBuffers();
        var sent = _w.ReadEvents<Hrot.Common.Events.SelectEntityCommand>().ToArray();
        Assert.Equal(new[] { _w.GetComponentRO<NetworkIdentity>(station).Value }, sent.Select(c => c.NetworkId));
    }

    // ═══ ⭐ CE-6672 (DESIGN_Simulated_Devices §3.10c, mockup mockups/device-params.svg panels 32 / 33) — the device's own Parameters section ═══

    /// <summary>The production registry pieces the section asks (params type, validator), set as every host sets them; restored on dispose.</summary>
    private sealed class Registry : IDisposable
    {
        private readonly Fdp.Toolkit.Behavior.BehaviorRegistry? _had = Hrot.Presentation.Renderers.BlueprintBlackboardRenderers.BehaviorRegistry;
        public Registry()
        {
            var ai = typeof(Hrot.AI.Behaviors.Brains.CgfNodes).Assembly;
            var registry = new Fdp.Toolkit.Behavior.BehaviorRegistry();
            var staging = new Fdp.Toolkit.Blueprints.BlueprintRegistryStaging();
            Fdp.Toolkit.Blueprints.BlueprintRegistrarScanner.Scan(ai, staging, registry);
            Hrot.Presentation.Behavior.BehaviorSchemaDiscovery.BindJsonParamsDtoTypes(registry, Hrot.Map.Definitions.Behavior.ParamsDtoRegistry.Pinning(ai));
            Hrot.Presentation.Behavior.BehaviorSchemaDiscovery.BindValidators(registry, ai);
            Hrot.Presentation.Renderers.BlueprintBlackboardRenderers.BehaviorRegistry = registry;
        }
        public void Dispose() => Hrot.Presentation.Renderers.BlueprintBlackboardRenderers.BehaviorRegistry = _had;
    }

    private DeviceParams? ParamsOf(Entity d)
        => _w.TryGetTable(typeof(DeviceParams), out _) && _w.HasManagedComponent<DeviceParams>(d) ? ((Fdp.ModuleHost.Abstractions.ISimulationView)_w).GetManagedComponentRO<DeviceParams>(d) : null;

    private static StructEdit.Core.EditNode Field(DeviceForm.ParamsState s, string name)
        => Fdp.Presentation.Editing.ComponentEditDrawer.FieldsOwner(s.Session!.Document.Root)!.Children.Single(c => c.Name == name);

    /// <summary>P-1 / P-2 — Apply writes the whole params object; a value the device tick would refuse writes nothing and says why. 🔴 Red-proof: the validator call dropped ⇒ the refused value is written ⇒ red.</summary>
    [Fact]
    public void CE6672_Apply_WritesTheDevicesParams_ARefusedValueWritesNothing()
    {
        using var registry = new Registry();
        var d = Of(TkbEntityTypes.Device_Binoculars, "Binoculars");
        var s = DeviceForm.ParamsStateOf(_w, d);
        Assert.NotNull(s.Session);
        Field(s, "Zoom").Binding!.SetBoxed(6f);
        Assert.False(DeviceForm.ApplyParams(_w, d));
        Assert.Contains("5, 7, 10", string.Join(" ", s.Problems));
        Assert.Null(ParamsOf(d));
        Field(s, "Zoom").Binding!.SetBoxed(7f);
        Assert.True(DeviceForm.ApplyParams(_w, d));
        Assert.Empty(s.Problems);
        using var json = System.Text.Json.JsonDocument.Parse(ParamsOf(d)!.Json);
        Assert.Equal(7f, json.RootElement.GetProperty("Zoom").GetSingle());
        // Revert re-reads what is saved, dropping what was typed
        Field(DeviceForm.ParamsStateOf(_w, d), "Zoom").Binding!.SetBoxed(10f);
        DeviceForm.RevertParams(_w, d);
        Assert.Equal(7f, Field(DeviceForm.ParamsStateOf(_w, d), "Zoom").Binding!.GetBoxed());
    }

    /// <summary>P-1 / P-5 in a real frame (panels 32 / 33): the rows Zoom and Sensors, Apply / Revert in Edit — a click on Apply writes; while running no buttons, the reason
    /// line, and the fields take no typing; a device whose behaviour has no params says so. Renders <c>device-params-edit.png</c> / <c>device-params-live.png</c> under
    /// <c>HROT_RAIL_SHOTS</c>. 🔴 Red-proof: the <c>BeginDisabled</c> over the running rows dropped ⇒ typing changes the value ⇒ red.</summary>
    [SkippableFact]
    public void CE6672_TheDeviceFormsParametersSection_EditsInEdit_IsReadOnlyWhileRunning()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        using var registry = new Registry();
        var man = Of(TkbEntityTypes.Infantry_Rifleman, "Rifleman 2");
        var bino = Of(TkbEntityTypes.Device_Binoculars, "Binoculars");
        InKit(man, bino, KitSeats(man)[1]);
        var view = new FormView();
        string? dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } x ? x : null;
        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(700, 620);
        Entity target = bino;
        void Step(Action<ImGuiNET.ImGuiIOPtr>? input)
            => frame.StepN(1, () =>
            {
                input?.Invoke(ImGuiNET.ImGui.GetIO());
                ImGuiNET.ImGui.SetNextWindowPos(new Vector2(10, 10)); ImGuiNET.ImGui.SetNextWindowSize(new Vector2(650, 600));
                ImGuiNET.ImGui.Begin("Details##params");
                view.Draw(DeviceForm.Decl, _w, new[] { target }, editable: true);
                ImGuiNET.ImGui.End();
            });
        void Click(Vector2 at)
        {
            void Pos(ImGuiNET.ImGuiIOPtr io) { Raylib_cs.Raylib.SetMousePosition((int)at.X, (int)at.Y); io.AddMousePosEvent(at.X, at.Y); }
            Step(Pos); Step(Pos);
            Step(io => { Pos(io); io.AddMouseButtonEvent(0, true); });
            Step(io => { Pos(io); io.AddMouseButtonEvent(0, false); });
            Step(Pos);
        }
        Hrot.Presentation.Behavior.BehaviorParamsForm.CaptureLayout = true;
        try
        {
            Step(null); Step(null); Step(null);
            var s = DeviceForm.ParamsStateOf(_w, bino);
            Assert.True(s.DrewRows);
            Assert.False(s.DrewReason);
            var rects = Hrot.Presentation.Behavior.BehaviorParamsForm.LastFieldRects;
            Assert.Equal(new[] { "Zoom", "Sensors" }, rects.Select(r => r.Label));
            var zoom = rects[0];
            view.CaptureLayout = true;
            Step(null);
            var formControl = view.ItemRects[0].Min.X;                                      // a form row's control (Type)
            rects = Hrot.Presentation.Behavior.BehaviorParamsForm.LastFieldRects;
            Assert.Equal(rects[0].Min.X, rects[1].Min.X);                                   // the params' controls at one x …
            Assert.InRange(rects[0].Min.X - formControl, -2f, 8f);                          // … which is the form's control column (the mockup, R-4138)
            s = DeviceForm.ParamsStateOf(_w, bino);
            Assert.InRange(s.ApplyMin.X - rects[0].Min.X, -6f, 6f);                         // Apply starts where the values do
            Assert.True(s.ApplyMax.X > s.ApplyMin.X && s.RevertMin.X > s.ApplyMax.X, "Apply then Revert, side by side");
            if (dir != null) frame.Screenshot(System.IO.Path.Combine(dir, "device-params-edit.png"));
            Field(s, "Zoom").Binding!.SetBoxed(7f);
            Click((s.ApplyMin + s.ApplyMax) * 0.5f);
            Assert.NotNull(ParamsOf(bino));
            Assert.Contains("\"Zoom\":7", ParamsOf(bino)!.Json);   // the one params form writes the DTO's names; every reader is case-insensitive
            Step(null);
            if (dir != null) frame.Screenshot(System.IO.Path.Combine(dir, "device-params-applied.png"));

            view.Running = true;
            Step(null); Step(null);
            s = DeviceForm.ParamsStateOf(_w, bino);
            Assert.True(s.DrewRows && s.DrewReason);
            if (dir != null) frame.Screenshot(System.IO.Path.Combine(dir, "device-params-live.png"));
            var before = Field(s, "Zoom").Binding!.GetBoxed();
            Click((zoom.Min + zoom.Max) * 0.5f); Click((zoom.Min + zoom.Max) * 0.5f);           // a double click opens a number field for typing
            Step(io => io.AddInputCharactersUTF8("10")); Step(null);
            Step(io => io.AddKeyEvent(ImGuiNET.ImGuiKey.Enter, true)); Step(io => io.AddKeyEvent(ImGuiNET.ImGuiKey.Enter, false)); Step(null);
            Assert.Equal(before, Field(DeviceForm.ParamsStateOf(_w, bino), "Zoom").Binding!.GetBoxed());

            // a device whose behaviour has no params type
            var other = Of(TkbEntityTypes.Device_LaserRangefinder, "Laser rangefinder");
            var info = _w.GetComponentRO<DeviceInfo>(other); info.Behavior = new FixedString64("NoSuchBehaviour"); _w.SetComponent(other, info);
            view.Running = false; target = other;
            Step(null); Step(null);
            var none = DeviceForm.ParamsStateOf(_w, other);
            Assert.True(none.DrewNoParams && !none.DrewRows);
        }
        finally { Hrot.Presentation.Behavior.BehaviorParamsForm.CaptureLayout = false; }
    }
}
