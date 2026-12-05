using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Diagnostics.Gizmos.Interaction;
using Hrot.Common.Constants;
using Hrot.Common.EntityCreation;
using Hrot.Look.Devices;

namespace Hrot.Common.Actions;

/// <summary>
/// ⭐⭐ SD-S5e (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10b D-173 ③; mockup <c>designs/devices/mockups/devices-equip.svg</c> panel 27) — the map's
/// <b>Equip ▸</b> on a unit that has a device station (a man's kit, a vehicle's device station): a header saying where it goes and how much room is left, then one
/// row per device TYPE in its colour; a row the unit cannot take is greyed with the backend's own reason (<see cref="DeviceEquip.CanEquip"/> — <i>"kit full — 4 of 4"</i>).
/// A pick calls <see cref="DeviceEquip.Equip"/> — the same action as the Unit form's Kit list (D-173: three ways in, ONE action).
/// </summary>
public static class DeviceMenu
{
    /// <summary>One device type the menu offers: its TKB type, its name, its look.</summary>
    public readonly record struct DeviceType(long Type, string Name, DeviceKind Kind);

    [ThreadStatic] private static ITkbDatabase? t_for;
    [ThreadStatic] private static DeviceType[]? t_types;

    /// <summary>The catalogue's device types (every <c>Gen.Device</c>), by type id — the order the rows' ids follow (<see cref="GlobalActionIds.EquipDeviceBase"/> + index);
    /// at most <see cref="GlobalActionIds.EquipDeviceCount"/>. Built once per catalogue.</summary>
    public static IReadOnlyList<DeviceType> Types(ITkbDatabase? tkb)
    {
        if (tkb == null) return Array.Empty<DeviceType>();
        if (ReferenceEquals(tkb, t_for) && t_types != null) return t_types;
        var list = new List<DeviceType>();
        foreach (var t in tkb.GetAll())
        {
            if (t.GetDescriptor<DeviceDefDto>() == null) continue;
            var master = t.GetDescriptor<TkbMasterDto>();
            string name = master != null && !string.IsNullOrWhiteSpace(master.CustomName) ? master.CustomName : t.Name;
            list.Add(new DeviceType((long)t.TkbType, name, DeviceLooks.KindOf(t)));
        }
        list.Sort((a, b) => a.Type.CompareTo(b.Type));
        if (list.Count > GlobalActionIds.EquipDeviceCount) list.RemoveRange(GlobalActionIds.EquipDeviceCount, list.Count - GlobalActionIds.EquipDeviceCount);
        t_types = list.ToArray(); t_for = tkb;
        return t_types;
    }

    /// <summary>The type a row id stands for; false when the id is not an Equip row.</summary>
    public static bool TryTypeOf(ITkbDatabase? tkb, int actionId, out long type)
    {
        type = 0;
        int i = actionId - GlobalActionIds.EquipDeviceBase;
        var types = Types(tkb);
        if (i < 0 || i >= types.Count) return false;
        type = types[i].Type;
        return true;
    }

    /// <summary>The submenu for <paramref name="unit"/> (null when it has no device station or the catalogue lists no device).</summary>
    public static ContextMenuItemDto? Submenu(EntityRepository world, Entity unit)
    {
        int free = DeviceEquip.FreeKitSeats(world, unit, out int total);
        if (total <= 0) return null;
        var tkb = world.HasSingletonManaged<ITkbDatabase>() ? world.GetSingletonManaged<ITkbDatabase>() : null;
        var types = Types(tkb);
        if (types.Count == 0) return null;
        bool person = Fdp.Toolkit.Behavior.Embarkation.IsPersonCarrier(world, unit);
        var rows = new ContextMenuItemDto[types.Count + 1];
        rows[0] = new ContextMenuItemDto { Label = (person ? "Into his kit" : "Into a device station") + $" ({free} of {total} free)", Enabled = false };
        for (int i = 0; i < types.Count; i++)
        {
            string? why = DeviceEquip.CanEquip(world, unit, types[i].Type, out _);
            rows[i + 1] = why == null
                ? new ContextMenuItemDto { Id = GlobalActionIds.EquipDeviceBase + i, Label = types[i].Name, Icon = DeviceLooks.IconKey(types[i].Kind) }
                : new ContextMenuItemDto { Id = GlobalActionIds.EquipDeviceBase + i, Label = types[i].Name + "   — " + why, Icon = DeviceLooks.IconKey(types[i].Kind), Enabled = false, Tooltip = why };
        }
        return new ContextMenuItemDto { Label = "Equip", Icon = "device/equip", Children = rows };
    }
}
