using System;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Replication.Services;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐ CE-2518 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9.2c DC-4/5/6; devices D-147a) — the RUN-TIME twin of the editor's
    /// <c>DeviceEquip.SetControlled</c>: a device commands an entity in a slot of its <see cref="ControlledEntities"/>. ⭐ The SAME attribute
    /// (<see cref="AttributeIds.DeviceControls"/>) and the ONE applier (<c>FormAttributes.WriteDeviceRef</c>) — the form sends it through the user's
    /// journal (<c>Edits.Submit</c>), a rule's verb through <see cref="EditRequests"/> (applied here when this node owns the device, a change-request to
    /// the owner elsewhere — the <c>MalfunctionCommands</c> precedent). ⚠ <b>Serial callers only</b> for <see cref="Control"/> (a rule verb runs it in
    /// <c>RuleAfterPhase</c>); the finders read only declared tick-start state (the holder's <see cref="PassengerBuffer"/>, each device's
    /// <see cref="DeviceInfo"/>) and allocate nothing.
    /// </summary>
    public static class DeviceCommands
    {
        /// <summary>Asks <paramref name="device"/> to command <paramref name="entity"/> in <paramref name="slot"/> (<see cref="Entity.Null"/> clears it). Null when sent, else why not.</summary>
        public static string? Control(EntityRepository world, Entity device, int slot, Entity entity)
        {
            if (!DeviceMarker.IsDevice(world, device)) return "not a device";
            if (slot < 0 || slot >= ControlledEntities.Count) return $"a device commands {ControlledEntities.Count} entities (slots 0–{ControlledEntities.Count - 1})";
            long id = 0;
            if (!entity.IsNull)
            {
                if (!world.IsAlive(entity) || entity == device) return "it cannot command that";
                id = NetworkIdResolver.RuntimeNetworkIdOf(world, entity);
                if (id <= 0) return "the entity has no network id yet";
            }
            EditRequests.Write(world, device, new[]
            {
                new EntityAttributeChange { AttributeId = AttributeIds.DeviceControls, SubIndex1 = (short)slot, Value = AttributeValue.FromLong(id) },
            });
            return null;
        }

        /// <summary>
        /// The device <paramref name="holder"/> carries (his carry seats that are devices, as <c>DeviceEquip.KitOf</c>) of TKB type <paramref name="deviceType"/>;
        /// 0 = his ONLY carried device. Null with <paramref name="why"/> when he carries none, none of that type, or — no type named — more than one.
        /// </summary>
        public static Entity CarriedOfType(EntityRepository world, Entity holder, long deviceType, out string? why)
        {
            why = null;
            if (holder.IsNull || !world.IsAlive(holder)) { why = "no holder"; return Entity.Null; }
            if (!world.IsComponentTypeRegistered<PassengerBuffer>() || !world.IsComponentTypeRegistered<DeviceInfo>() || !world.HasComponent<PassengerBuffer>(holder))
            { why = "the holder carries no device"; return Entity.Null; }
            ref readonly var seats = ref world.GetComponentRO<PassengerBuffer>(holder);
            Entity found = Entity.Null;
            int devices = 0, matches = 0;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var item = seats.Passengers[i];
                if (item.IsNull || !world.IsAlive(item) || !world.HasComponent<DeviceInfo>(item)) continue;
                devices++;
                if (deviceType != 0 && world.GetComponentRO<DeviceInfo>(item).DeviceType != deviceType) continue;
                matches++;
                if (found.IsNull) found = item;
            }
            if (matches == 1) return found;
            why = devices == 0 ? "the holder carries no device"
                : matches == 0 ? $"the holder carries no device of type {deviceType}"
                : $"the holder carries {matches} devices — name the device type";
            return Entity.Null;
        }
    }
}
