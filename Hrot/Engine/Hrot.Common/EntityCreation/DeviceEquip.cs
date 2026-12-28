using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Common.EntityCreation
{
    /// <summary>
    /// ⭐⭐⭐ Simulated devices SD-S5e (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10b, D-172 – D-183) — THE ONE API for giving a unit a device, taking it
    /// away, stacking it, and pairing it: what every entry point calls (the Unit form's Kit list, Crew &amp; cargo's <i>Mount device…</i>, the map's <i>Equip ▸</i>, the
    /// Device form — the ui lane's), on every host (the editor in the Author hat, the Instructor hat in a live run — D-176). ⭐ Nothing new boards or creates an entity:
    /// <list type="bullet">
    ///   <item><see cref="Equip"/> = ONE <see cref="EntityCreationRequest"/> of the device type carrying a <see cref="PresetSeatIntent"/> (the host's first free station that
    ///   accepts the type's kinds — a man's kit seat, a vehicle's device station) — the seat presets' own path (WS-4): <c>CreateEntityRequestSystem</c> creates it,
    ///   <c>SeatPresetSystem</c> boards it — sent as a journalled creation (<see cref="EditOp.Create"/>).</item>
    ///   <item><see cref="TakeAway"/> = the one delete path (<see cref="EditOp.Delete"/>), the device first out of its carrier's list.</item>
    ///   <item><see cref="StackOn"/> / <see cref="Unstack"/> = the one embark path (<see cref="EmbarkEntityCommand"/> / <see cref="DisembarkEntityCommand"/>, a journalled
    ///   interaction) — an item aboard another carrier MOVES (<see cref="Embarkation.TryEmbark"/>, D-182).</item>
    ///   <item><see cref="SetLink"/> / <see cref="SetControlled"/> = an attribute write (<see cref="AttributeIds.DeviceLink"/> / <see cref="AttributeIds.DeviceControls"/>)
    ///   through <see cref="Edits.Submit"/> — applied on the owner, asked of it elsewhere (Details forms §2.2).</item>
    /// </list>
    /// ⭐ Every action answers <c>null</c> when it was SENT (its outcome lands in the edit journal under the request id), else the whole reason it was not
    /// (<i>"kit full — 4 of 4"</i>, the replay's read-only refusal). ⭐ The queries (<see cref="KitOf"/>, <see cref="FreeKitSeats"/>, <see cref="StackableHosts"/>,
    /// <see cref="ReceivesFrom"/>, <see cref="IsLoose"/>) are what the forms read every frame: ⛔⛔ 0 B (R-2084) — spans the caller owns, a cached query per world.
    /// </summary>
    public static class DeviceEquip
    {
        /// <summary>One carried device and the seat of its carrier it is in (a man's kit seat 4–7, a vehicle's device station, a stacking station).</summary>
        public readonly record struct KitSeat(Entity Device, int Seat);

        // ── the actions ──────────────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// ⭐⭐ D-172 — gives <paramref name="host"/> a device of TKB type <paramref name="type"/>, created INTO his first free station that accepts it. Null when the
        /// creation was sent, else why not: not a device type, no such host, nowhere to put it (<i>"kit full — 4 of 4"</i>), or the edit gate's refusal (a recording
        /// is read-only — D-176).
        /// </summary>
        public static string? Equip(EntityRepository world, Entity host, long type) => Equip(world, host, type, out _);

        /// <summary><see cref="Equip(EntityRepository, Entity, long)"/>, with the request id the outcome is journalled under (<see cref="EditJournal.Find"/>).</summary>
        public static string? Equip(EntityRepository world, Entity host, long type, out Guid requestId)
        {
            ArgumentNullException.ThrowIfNull(world);
            requestId = Guid.Empty;
            if (CanEquip(world, host, type, out int seat) is { } why) return why;
            var template = TemplateOf(world, type)!;
            string typeName = NameOf(template);
            int hostId = NetworkIdResolver.RuntimeNetworkIdOf(world, host);
            var components = ComponentsOf(typeName, Has<EntityInfo>(world, host) ? world.GetComponentRO<EntityInfo>(host).ForceId : ForceId.Neutral, hostId, seat,
                Has<SimTransform>(world, host) ? world.GetComponentRO<SimTransform>(host) : null, null);
            var ticket = Edits.Submit(world, EditOp.Create(id => world.Bus.PublishManaged(new EntityCreationRequest
            {
                RequestId = id,
                TkbType = (TkbTypeId)type,
                InitialComponents = components,
            }), $"Equip {UnitName(world, host)} with {typeName}"));
            requestId = ticket.RequestId;
            return RefusalOf(world, ticket);
        }

        /// <summary>⭐ The ONE device-creation body (<see cref="Equip"/> and <see cref="EquipAtSpawn"/>): its name, its side, the seat it is boarded into
        /// (<see cref="PresetSeatIntent"/>), where it is created (the host's place, then boarded) and any extra components WITH their final values.</summary>
        private static List<object> ComponentsOf(string typeName, ForceId side, int hostNetworkId, int seat, SimTransform? at, IReadOnlyList<object>? extra)
        {
            var components = new List<object>
            {
                new EntityInfo { Name = new FixedString64(typeName), ForceId = side },
                new PresetSeatIntent { HostNetworkId = hostNetworkId, Seat = (byte)seat },
            };
            if (at is { } t) components.Add(t);   // created where he stands, then boarded
            if (extra is not null) for (int i = 0; i < extra.Count; i++) components.Add(extra[i]);
            return components;
        }

        /// <summary>
        /// ⭐⭐ CE-4732 / CE-4734 (training stations §19 TST-3) — the NON-EDIT form of <see cref="Equip"/> for a man that does not exist yet: the deploy server equips
        /// a trainee's devices IN THE SAME BATCH as his man (his network id pre-allocated). The seat comes from his TYPE's carrier (<paramref name="hostType"/>:
        /// <paramref name="seat"/> ≥ 0 that station, −1 = the first station accepting the device's kinds that is not in <paramref name="usedSeats"/>), the components
        /// from the ONE body (<c>ComponentsOf</c>) with <paramref name="extra"/> (<c>ReplicaOf</c>, <c>DeviceParams</c>) carrying their final values. ⛔ Nothing is
        /// journalled (not an edit: no undo entry, allowed while recording); nothing is sent — the caller creates it through its own creation path (the server's
        /// spawner, which pre-allocates the device's id). Null with <paramref name="components"/> filled, else why not (<c>DeviceTypeUnknown</c> /
        /// <c>DeviceNotEquippable</c>, the reason after a colon).
        /// </summary>
        public static string? EquipAtSpawn(EntityRepository world, int hostNetworkId, long hostType, ForceId side, long type, int seat, IReadOnlyList<object>? extra,
                                           SimTransform? at, ref ushort usedSeats, out List<object> components, out int chosenSeat)
        {
            ArgumentNullException.ThrowIfNull(world);
            components = null!; chosenSeat = -1;
            // ⭐⭐ CE-3510 (training §22 RW-4, R-3122) — the ONE item-at-spawn body: a DEVICE (a kit / device station) or a CARRIED WEAPON (a weapon system that
            //   fires carried — the replica's real weapon, into the HANDS). ⛔ No second spawn helper for weapons (ruling 9).
            if (TemplateOf(world, type) is not { } template) return $"DeviceTypeUnknown: type {type} is not a device or a carried weapon";
            bool weapon = false;
            byte kinds;
            if (template.GetDescriptor<DeviceDefDto>() is { } dto) kinds = (byte)dto.MountKinds;
            else if (template.GetDescriptor<WeaponSystemDto>() is { FireWhileCarried: true } ws && (ws.MountKinds & MountKinds.Carried) != 0) { kinds = (byte)MountKinds.Carried; weapon = true; }
            else return $"DeviceTypeUnknown: type {type} is not a device or a carried weapon";
            if (TemplateOf(world, hostType)?.GetDescriptor<CarrierDefDto>() is not { } carrier) return $"DeviceNotEquippable: type {hostType} carries nothing";
            int n = Math.Min(carrier.Seats.Count, PassengerBuffer.Capacity);
            if (seat >= 0)
            {
                if (seat >= n || carrier.Seats[seat].Role != SeatRole.Station || ((byte)carrier.Seats[seat].Accepts & kinds) == 0 || (usedSeats & (1 << seat)) != 0)
                    return $"DeviceNotEquippable: station {seat} does not take a {NameOf(template).ToLowerInvariant()}";
                chosenSeat = seat;
            }
            else
                for (int i = 0; i < n && chosenSeat < 0; i++)
                    if (carrier.Seats[i].Role == SeatRole.Station && ((byte)carrier.Seats[i].Accepts & kinds) != 0 && (usedSeats & (1 << i)) == 0 && carrier.Seats[i].StartWith == 0
                        && (!weapon || !carrier.Seats[i].Stowed))   // ⭐ a carried weapon goes into the HANDS (an un-stowed carry station), never the back or the hidden one
                        chosenSeat = i;
            if (chosenSeat < 0) return weapon ? $"DeviceNotEquippable: no free hands take a {NameOf(template).ToLowerInvariant()}"
                                              : $"DeviceNotEquippable: no free station takes a {NameOf(template).ToLowerInvariant()}";
            usedSeats |= (ushort)(1 << chosenSeat);
            components = ComponentsOf(NameOf(template), side, hostNetworkId, chosenSeat, at, extra);
            return null;
        }

        /// <summary>The check <see cref="Equip"/> makes, sending nothing: null when <paramref name="type"/> can be given to <paramref name="host"/> now (with the
        /// <paramref name="seat"/> it would take), else why not. The ui lane greys an <i>Equip ▸</i> row with it.</summary>
        public static string? CanEquip(EntityRepository world, Entity host, long type, out int seat)
        {
            seat = -1;
            if (host.IsNull || !world.IsAlive(host)) return "the unit is gone";
            if (TemplateOf(world, type) is not { } template || template.GetDescriptor<DeviceDefDto>() is not { } dto) return $"type {type} is not a device";
            if (!Has<PassengerBuffer>(world, host) || !Has<CarrierStations>(world, host)) return $"{UnitName(world, host)} has no station for a device";
            if (NetworkIdResolver.RuntimeNetworkIdOf(world, host) <= 0) return $"{UnitName(world, host)} has no network id yet";
            seat = Embarkation.FreeStation(world, host, (byte)dto.MountKinds);
            if (seat == -2) { seat = -1; return $"{UnitName(world, host)} has no station that takes a {NameOf(template).ToLowerInvariant()}"; }
            if (seat < 0)
            {
                int total = Stations(world, host, (byte)dto.MountKinds, out _);
                return Embarkation.IsPersonCarrier(world, host) ? $"kit full — {total} of {total}" : $"device stations full — {total} of {total}";
            }
            return null;
        }

        /// <summary>
        /// ⭐ D-172 — takes <paramref name="device"/> away: out of its carrier's list (on the node that owns that list), then deleted through the one delete path.
        /// Null when sent, else why not. ⭐ One undo step (Edit mode).
        /// </summary>
        public static string? TakeAway(EntityRepository world, Entity device)
        {
            ArgumentNullException.ThrowIfNull(world);
            if (!IsDevice(world, device)) return "not a device";
            var op = EditOp.Delete(device, $"Take away {UnitName(world, device)}");
            if (GateRefusal(world, op) is not null) return RefusalOf(world, Edits.Submit(world, op));   // journalled as refused; nothing taken out of the list
            EditSteps.Begin(world, op.Label);
            try
            {
                var carrier = CarrierOf(world, device);
                // ⚠ a deleted passenger would leave its handle in the list (nothing frees a seat whose occupant is gone) — so the list lets go of it FIRST, where
                //   the world is written (a threaded node's sim world, posted ahead of the delete's own job — CE-11060's queue keeps the order)
                if (!carrier.IsNull) OnTheSimWorld(world, sim => { if (Embarkation.OwnsVehicle(sim, carrier)) Embarkation.Unlist(sim, device, carrier); }, "device: out of its carrier's list");
                return RefusalOf(world, Edits.Submit(world, op));
            }
            finally { EditSteps.End(world); }
        }

        /// <summary>
        /// ⭐⭐ D-182 — stacks <paramref name="device"/> on <paramref name="host"/> (another device with a free stacking station that accepts it): the one embark
        /// path, as a journalled interaction the host's owner answers; the device MOVES out of whatever carried it (a kit seat, another stack). Null when sent, else
        /// why not (not devices, the same one, the host is stacked on it, no free station).
        /// </summary>
        public static string? StackOn(EntityRepository world, Entity device, Entity host)
        {
            ArgumentNullException.ThrowIfNull(world);
            if (CanStackOn(world, device, host) is { } why) return why;
            if (CarrierOf(world, device) == host) return null;   // already there
            var ticket = Edits.Submit(world, EditOp.Interact(host, id => world.Bus.Publish(new EmbarkEntityCommand
            {
                Passenger = device, Vehicle = host, Mode = CarryMode.Seated, RequestId = id,
            }), $"Stack {UnitName(world, device)} on {UnitName(world, host)}"));
            return RefusalOf(world, ticket);
        }

        /// <summary>The check <see cref="StackOn"/> makes, sending nothing (null = it may; also null when it is already stacked there).</summary>
        public static string? CanStackOn(EntityRepository world, Entity device, Entity host)
        {
            if (!IsDevice(world, device) || !IsDevice(world, host)) return "a device stacks only on a device";
            if (device == host) return "a device cannot stack on itself";
            if (Carries(world, device, host)) return $"{UnitName(world, host)} is stacked on {UnitName(world, device)}";
            if (CarrierOf(world, device) == host) return null;
            int station = Embarkation.FreeStation(world, host, KindsOf(world, device));
            if (station == -2) return $"{UnitName(world, host)} has no stacking station for it";
            if (station < 0) return $"{UnitName(world, host)}'s stacking station is taken";
            return null;
        }

        /// <summary>
        /// ⭐⭐ D-182 — takes <paramref name="device"/> off the device it is stacked on: back into the kit of the man who carries that stack (his first free station that
        /// accepts it), else onto the ground where the host lies. Null when sent, else why not (it is not stacked).
        /// </summary>
        public static string? Unstack(EntityRepository world, Entity device)
        {
            ArgumentNullException.ThrowIfNull(world);
            if (!IsDevice(world, device)) return "not a device";
            var host = CarrierOf(world, device);
            if (host.IsNull || !IsDevice(world, host)) return $"{UnitName(world, device)} is not stacked";
            var man = PersonUnder(world, host);
            string label = $"Take {UnitName(world, device)} off {UnitName(world, host)}";
            if (!man.IsNull && Embarkation.CanEmbark(world, device, man, SeatRole.Passenger, CarryMode.Carried) == EmbarkResult.Applied)
                return RefusalOf(world, Edits.Submit(world, EditOp.Interact(man, id => world.Bus.Publish(new EmbarkEntityCommand
                {
                    Passenger = device, Vehicle = man, Mode = CarryMode.Carried, RequestId = id,
                }), label)));
            return RefusalOf(world, Edits.Submit(world, EditOp.Interact(host, id => world.Bus.Publish(new DisembarkEntityCommand
            {
                Passenger = device, Vehicle = host, RequestId = id,
            }), label)));
        }

        /// <summary>
        /// ⭐⭐ D-175 / D-183 — <paramref name="device"/> SENDS to <paramref name="peer"/> in link slot <paramref name="slot"/> (0 = <c>DeviceLinks.Peer0</c>, 1 = Peer1);
        /// <see cref="Entity.Null"/> clears it. An authored <see cref="EntityLink"/> (its GUID kept), written through the edit framework. Null when sent, else why not.
        /// </summary>
        public static string? SetLink(EntityRepository world, Entity device, int slot, Entity peer)
        {
            ArgumentNullException.ThrowIfNull(world);
            if (!IsDevice(world, device)) return "not a device";
            if (slot is < 0 or > 1) return "a device has two link slots (0, 1)";
            if (!peer.IsNull && (!IsDevice(world, peer) || peer == device)) return "a device links only to another device";
            return WriteRef(world, device, AttributeIds.DeviceLink, slot, peer, peer.IsNull ? $"Unlink {UnitName(world, device)}" : $"Link {UnitName(world, device)} to {UnitName(world, peer)}");
        }

        /// <summary>
        /// ⭐ D-175 (D-147) — <paramref name="device"/> COMMANDS <paramref name="entity"/> in slot <paramref name="slot"/> (0–3 of <c>ControlledEntities</c>: a drone, a
        /// weapon); <see cref="Entity.Null"/> clears it. Null when sent, else why not.
        /// </summary>
        public static string? SetControlled(EntityRepository world, Entity device, int slot, Entity entity)
        {
            ArgumentNullException.ThrowIfNull(world);
            if (!IsDevice(world, device)) return "not a device";
            if (slot < 0 || slot >= ControlledEntities.Count) return $"a device commands {ControlledEntities.Count} entities (slots 0–{ControlledEntities.Count - 1})";
            if (!entity.IsNull && (!world.IsAlive(entity) || entity == device)) return "it cannot command that";
            return WriteRef(world, device, AttributeIds.DeviceControls, slot, entity, entity.IsNull ? $"Clear {UnitName(world, device)}'s control {slot}" : $"{UnitName(world, device)} controls {UnitName(world, entity)}");
        }

        /// <summary>
        /// ⭐ CE-6672 (§3.10c P-2, P-3) — the device's own behaviour params become <paramref name="json"/> (the whole object), written through the edit framework
        /// (<see cref="AttributeIds.DeviceParams"/>: the owner REPLACES the <c>DeviceParams</c> record, and the device tick restarts the behaviour with it). Undoable.
        /// ⚠ Nothing is validated here — the caller checks (<c>BehaviorParamsValidation</c>), as the device tick does at the restart. Null when sent, else why not.
        /// </summary>
        public static string? SetParams(EntityRepository world, Entity device, string json)
        {
            ArgumentNullException.ThrowIfNull(world);
            if (!IsDevice(world, device)) return "not a device";
            var change = new EntityAttributeChange { AttributeId = AttributeIds.DeviceParams, Value = AttributeValue.FromString(string.IsNullOrWhiteSpace(json) ? "{}" : json) };
            return RefusalOf(world, Edits.Submit(world, EditOp.Write(device, change, $"Set {UnitName(world, device)}'s parameters")));
        }

        // ── the queries (0 B — every frame of an open form) ─────────────────────────────────────────────────────────────────────────

        /// <summary>Is <paramref name="e"/> a device (its type's <see cref="DeviceInfo"/>)?</summary>
        public static bool IsDevice(EntityRepository world, Entity e) => !e.IsNull && world.IsAlive(e) && Has<DeviceInfo>(world, e);

        /// <summary>⭐ D-179 / D-180 — is <paramref name="device"/> lying LOOSE (a device nobody carries and on no stack or station) — what <i>Take</i> is offered for?</summary>
        public static bool IsLoose(EntityRepository world, Entity device) => IsDevice(world, device) && !Has<IsEmbarkedTag>(world, device);

        /// <summary>What carries <paramref name="device"/> (a man, a vehicle, a host device), or <see cref="Entity.Null"/>.</summary>
        public static Entity CarrierOf(EntityRepository world, Entity device)
            => !device.IsNull && world.IsAlive(device) && Has<IsEmbarkedTag>(world, device) ? world.GetComponentRO<IsEmbarkedTag>(device).VehicleEntity : Entity.Null;

        /// <summary>⭐ D-173 (the Kit list, Crew &amp; cargo's device rows) — the devices <paramref name="host"/> carries in its stations, in seat order, into
        /// <paramref name="into"/>; returns how many. 0 B.</summary>
        public static int KitOf(EntityRepository world, Entity host, Span<KitSeat> into)
        {
            if (host.IsNull || !world.IsAlive(host) || !Has<PassengerBuffer>(world, host)) return 0;
            ref readonly var buffer = ref world.GetComponentRO<PassengerBuffer>(host);
            int n = 0;
            for (int i = 0; i < PassengerBuffer.Capacity && n < into.Length; i++)
            {
                var thing = buffer.Passengers[i];
                if (!thing.IsNull && world.IsAlive(thing) && Has<DeviceInfo>(world, thing)) into[n++] = new KitSeat(thing, i);
            }
            return n;
        }

        /// <summary>⭐ D-173 (the Kit footer <i>"2 of 4 kit stations free"</i>) — how many of <paramref name="host"/>'s stations that take a device are free;
        /// <paramref name="total"/> = how many it has. 0 B.</summary>
        public static int FreeKitSeats(EntityRepository world, Entity host, out int total)
        {
            total = Stations(world, host, (byte)MountKinds.Device, out int free);
            return free;
        }

        /// <summary>⭐ D-182 (the Device form's <i>Stacked on</i>) — the devices <paramref name="device"/> may be stacked on: a free stacking station that accepts it, never
        /// itself or one stacked on it — and the one it is on now; into <paramref name="into"/>, returns how many. 0 B (a query cached per world).</summary>
        public static int StackableHosts(EntityRepository world, Entity device, Span<Entity> into)
        {
            if (!IsDevice(world, device)) return 0;
            byte kinds = KindsOf(world, device);
            var current = CarrierOf(world, device);
            int n = 0;
            foreach (var host in Devices(world))
            {
                if (n >= into.Length) break;
                if (host == device || Carries(world, device, host)) continue;
                if (host == current || Embarkation.FreeStation(world, host, kinds) >= 0) into[n++] = host;
            }
            return n;
        }

        /// <summary>⭐ D-183 (the Device form's read-only <i>Receives from</i>) — the devices whose <see cref="DeviceLinks"/> name <paramref name="device"/>; into
        /// <paramref name="into"/>, returns how many. 0 B (a compare of network ids — nothing is resolved).</summary>
        public static int ReceivesFrom(EntityRepository world, Entity device, Span<Entity> into)
        {
            if (!IsDevice(world, device) || !world.IsComponentTypeRegistered<DeviceLinks>()) return 0;
            int id = NetworkIdResolver.RuntimeNetworkIdOf(world, device);
            if (id <= 0) return 0;
            var me = new EntityRef(id);
            int n = 0;
            foreach (var sender in Devices(world))
            {
                if (n >= into.Length) break;
                if (sender != device && world.HasComponent<DeviceLinks>(sender) && world.GetComponentRO<DeviceLinks>(sender).Names(me)) into[n++] = sender;
            }
            return n;
        }

        /// <summary>The device <paramref name="device"/> carries on its stacking station (the Device form's <i>Carries</i>), or <see cref="Entity.Null"/>.</summary>
        public static Entity StackedOn(EntityRepository world, Entity device)
        {
            Span<KitSeat> one = stackalloc KitSeat[1];
            return KitOf(world, device, one) > 0 ? one[0].Device : Entity.Null;
        }

        // ── helpers ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────

        private static string? WriteRef(EntityRepository world, Entity device, ushort attribute, int slot, Entity target, string label)
        {
            long id = 0;
            if (!target.IsNull)
            {
                id = NetworkIdResolver.RuntimeNetworkIdOf(world, target);
                if (id <= 0) return $"{UnitName(world, target)} has no network id yet";
            }
            var change = new EntityAttributeChange { AttributeId = attribute, SubIndex1 = (short)slot, Value = AttributeValue.FromLong(id) };
            return RefusalOf(world, Edits.Submit(world, EditOp.Write(device, change, label)));
        }

        /// <summary>Does <paramref name="device"/> carry <paramref name="other"/> — directly or down its stack?</summary>
        private static bool Carries(EntityRepository world, Entity device, Entity other)
        {
            var e = other;
            for (int guard = 0; guard < 8 && !e.IsNull; guard++)
            {
                var up = CarrierOf(world, e);
                if (up == device) return true;
                e = up;
            }
            return false;
        }

        /// <summary>The man under a stack: walks up the carriers from <paramref name="host"/> to the first person carrier (null when the stack lies alone or sits in a vehicle).</summary>
        private static Entity PersonUnder(EntityRepository world, Entity host)
        {
            var e = host;
            for (int guard = 0; guard < 8 && !e.IsNull; guard++)
            {
                if (Embarkation.IsPersonCarrier(world, e)) return e;
                e = CarrierOf(world, e);
            }
            return Entity.Null;
        }

        private static int Stations(EntityRepository world, Entity host, byte kinds, out int free)
        {
            free = 0;
            if (host.IsNull || !world.IsAlive(host) || !Has<PassengerBuffer>(world, host) || !Has<CarrierStations>(world, host)) return 0;
            ref readonly var buffer = ref world.GetComponentRO<PassengerBuffer>(host);
            ref readonly var stations = ref world.GetComponentRO<CarrierStations>(host);
            int total = 0;
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                if (!stations.IsStation(i) || (stations.Seats[i].Accepts & kinds) == 0) continue;
                total++;
                if (buffer.Passengers[i].IsNull) free++;
            }
            return total;
        }

        private static byte KindsOf(EntityRepository world, Entity device)
            => Has<Fdp.Toolkit.Combat.Mountable>(world, device) ? world.GetComponentRO<Fdp.Toolkit.Combat.Mountable>(device).MountKinds : (byte)MountKinds.Device;

        private static TkbTemplate? TemplateOf(EntityRepository world, long type)
            => world.HasSingletonManaged<ITkbDatabase>() && world.GetSingletonManaged<ITkbDatabase>() is { } db && db.TryGetByType(type, out var t) ? t : null;

        private static string NameOf(TkbTemplate t)
            => t.GetDescriptor<TkbMasterDto>() is { CustomName.Length: > 0 } m ? m.CustomName : t.Name;

        private static string UnitName(EntityRepository world, Entity e)
            => Has<EntityInfo>(world, e) && world.GetComponentRO<EntityInfo>(e).Name.ToString() is { Length: > 0 } n ? n : $"entity {e.Index}";

        /// <summary>What the gate would answer to <paramref name="op"/> before it is sent (the replay's read-only refusal, the station's seat), or null.</summary>
        private static string? GateRefusal(EntityRepository world, EditOp op)
            => Fdp.Toolkit.Replay.ReplayState.IsActive(world) ? Edits.ReplayRefusal : EditGate.Of(world)?.Refuse(world, op);

        /// <summary>Null when the ticket was sent; the journalled reason when the gate or the route refused it.</summary>
        private static string? RefusalOf(EntityRepository world, EditTicket ticket)
        {
            if (ticket.Route != EntityWriteRoute.Refused) return null;
            return EditJournal.Of(world).Find(ticket.RequestId) is { Reason.Length: > 0 } entry ? entry.Reason : "refused";
        }

        /// <summary>Runs <paramref name="act"/> where the world is written: on a threaded node's simulation world (posted to the one sim job queue, in order with the edits
        /// posted after it), else here.</summary>
        private static void OnTheSimWorld(EntityRepository world, Action<EntityRepository> act, string label)
        {
            if (Fdp.Core.Threading.SimJobs.LinkOf(world) is { } link && !link.Jobs.OnSimThread) link.Jobs.Post(act, label);
            else act(world);
        }

        private static readonly ConditionalWeakTable<EntityRepository, EntityQuery> s_devices = new();

        /// <summary>Every device in <paramref name="world"/> (one query per world, built once).</summary>
        private static EntityQuery Devices(EntityRepository world)
            => s_devices.GetValue(world, static w => w.Query().With<DeviceInfo>().Build());

        private static bool Has<T>(EntityRepository world, Entity e) where T : unmanaged
            => world.IsComponentTypeRegistered<T>() && world.HasComponent<T>(e);
    }
}
