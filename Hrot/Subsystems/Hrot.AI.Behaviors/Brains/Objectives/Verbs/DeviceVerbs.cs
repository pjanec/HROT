using System;
using System.Text.Json.Nodes;
using Fbt;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules;
using Fdp.Toolkit.ScenarioRules.Actions;

namespace Hrot.AI.Behaviors.Brains.Objectives.Verbs
{
    /// <summary>
    /// ⭐ CE-2518 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9.2c DC-4/6) — <c>ControlEntity</c>'s params: the DEVICE (named, or the device of
    /// <c>DeviceType</c> that <c>Holder</c> carries — no holder = the rule's own subject), the <c>Slot</c> of its <see cref="ControlledEntities"/> (0–3) and the
    /// <c>Entity</c> it commands; <c>Clear</c> = empty the slot instead (⛔ an entity that names nothing is a FAILURE, never a silent clear — CE-2520: a link that did not bind read as "cleared" and succeeded). <c>DeviceType</c> = a TKB type NAME (as the TKB lists it) or its id; empty = the holder's only device.
    /// </summary>
    public struct ControlEntityParams : IActionArgsCheck
    {
        public EntityLink Device;
        public EntityLink Holder;
        public FixedString64 DeviceType;
        public int Slot;
        public EntityLink Entity;
        public bool Clear;
        public ControlEntityParams() { Device = default; Holder = default; DeviceType = default; Slot = 0; Entity = default; Clear = false; }

        public readonly string? Check(JsonObject args)
        {
            foreach (var (k, v) in args)
                if (string.Equals(k, "slot", StringComparison.OrdinalIgnoreCase) && v is JsonValue jv && jv.TryGetValue<int>(out var slot)
                    && (slot < 0 || slot >= ControlledEntities.Count))
                    return $"slot {slot}: a device commands {ControlledEntities.Count} entities (0–{ControlledEntities.Count - 1})";
            return null;
        }
    }

    /// <summary><c>ControlEntity</c>'s working state: when it began, the type it resolved once, and when it last sent.</summary>
    public struct ControlEntityState { public byte Began; public SimInstant BeganAt; public long Type; public byte Sent; public SimInstant SentAt; }

    public static class DeviceVerbs
    {
        /// <summary>Sim seconds the link may take to become visible before the step fails.</summary>
        public const double TimeoutSeconds = 30;
        /// <summary>Sim seconds between two sends of the same write (a silent refusal, a kit still expanding).</summary>
        public const double ResendSeconds = 1;

        /// <summary>
        /// ⭐⭐ CE-2518 (§9.2c DC-3/4/5; devices D-147a) — a device COMMANDS an entity: the one attribute <c>DeviceControls</c> through <see cref="DeviceCommands.Control"/>
        /// (the serial follow-up, <c>RuleAfterPhase</c>). ⭐ RUNNING until the link is VISIBLE (<see cref="ControlledBy.SlotOf"/>, the pre-pass's 0-B answer): it waits
        /// while the entity has no network id or the device is not found, (re)sends at most once per <see cref="ResendSeconds"/>, and fails with the last reason after
        /// <see cref="TimeoutSeconds"/> — the <c>SetAmbience</c> shape. So a one-shot rule in a kit that is still expanding is never spent on nothing.
        /// ⚠ The pairing is brain-local: the device and the entity run their brains on THIS node (DC-12).
        /// </summary>
        [SharedAiAction]
        public static NodeStatus ControlEntity(ref ControlEntityParams p, ref ControlEntityState s, Entity self, EntityRepository world)
        {
            double now = ObjectiveHost.Now(world);
            if (s.Began == 0)
            {
                s.Began = 1; s.BeganAt = (SimInstant)now;
                string? bad = ResolveType(world, p.DeviceType.ToString(), out s.Type);
                if (bad != null) return Fail(world, self, bad);
            }
            if (p.Slot < 0 || p.Slot >= ControlledEntities.Count) return Fail(world, self, $"slot {p.Slot} out of range");
            if (p.Entity.IsNone && !p.Clear) return Fail(world, self, "no entity named (to empty the slot, say clear: true)");
            if (!p.Entity.IsNone && p.Clear) return Fail(world, self, "an entity AND clear: say one");

            string why;
            var device = DeviceOf(in p, s.Type, self, world, out var notFound);
            var entity = p.Entity.IsNone ? Entity.Null : p.Entity.Ref.Resolve(world);
            if (device.IsNull) why = notFound ?? "no device";
            else if (!p.Entity.IsNone && (entity.IsNull || !world.IsAlive(entity))) why = "the entity is not here (yet)";
            else
            {
                var now0 = ControlledBy.SlotOf(world, device, p.Slot);
                if (now0 == entity) return NodeStatus.Success;   // visible (clearing: the slot is empty)
                why = "the device has not applied it yet";
                if (s.Sent == 0 || now - s.SentAt >= ResendSeconds - 1e-9)
                {
                    s.Sent = 1; s.SentAt = (SimInstant)now;
                    int slot = p.Slot;
                    RuleAfterPhase.Run(world, self, w => DeviceCommands.Control(w, device, slot, entity));
                }
            }
            return now - s.BeganAt >= TimeoutSeconds - 1e-9 ? Fail(world, self, why) : NodeStatus.Running;
        }

        /// <summary>The device the step names: <c>Device</c>, else the one <c>Holder</c> (else the rule's subject) carries of the resolved type.</summary>
        private static Entity DeviceOf(in ControlEntityParams p, long type, Entity self, EntityRepository world, out string? why)
        {
            why = null;
            if (!p.Device.IsNone)
            {
                var d = p.Device.Ref.Resolve(world);
                if (d.IsNull || !world.IsAlive(d)) { why = "the device is not here (yet)"; return Entity.Null; }
                if (!DeviceMarker.IsDevice(world, d)) { why = "not a device"; return Entity.Null; }
                return d;
            }
            var holderRef = !p.Holder.IsNone ? p.Holder.Ref
                : world.HasComponent<ObjectiveLinks>(self) ? world.GetComponentRO<ObjectiveLinks>(self).Subject : default;
            if (holderRef.IsNone) { why = "no device, no holder and the rule has no subject"; return Entity.Null; }
            var holder = holderRef.Resolve(world);
            return DeviceCommands.CarriedOfType(world, holder, type, out why);
        }

        /// <summary>A TKB type name or id → its id (0 = none named); null, else why not.</summary>
        private static string? ResolveType(EntityRepository world, string name, out long type)
        {
            type = 0;
            if (string.IsNullOrWhiteSpace(name)) return null;
            if (long.TryParse(name, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out type)) return null;
            if (world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() && world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() is { } db
                && db.TryGetByName(name, out var t)) { type = t.TkbType.Value; return null; }
            return $"device type '{name}' is not in the TKB";
        }

        private static NodeStatus Fail(EntityRepository world, Entity self, string reason)
        {
            ActionFailure.Set(world, self, reason);
            return NodeStatus.Failure;
        }
    }
}
