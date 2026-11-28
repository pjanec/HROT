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
}
