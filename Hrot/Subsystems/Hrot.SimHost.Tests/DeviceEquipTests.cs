using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Edits;
using Fdp.Toolkit.Replication.Services;
using Hrot.CGF.Configuration;
using Hrot.Common.EntityCreation;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐⭐ Simulated devices SD-S5e (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10b D-172 – D-183) — <see cref="DeviceEquip"/>, the ONE API the ui lane's
    /// Kit list, <i>Mount device…</i>, <i>Equip ▸</i> and Device form call: Equip is a creation INTO a seat (the seat presets' path), Take away the one delete, Stack
    /// on / off the one embark path, the pairings an attribute write — on the production registry and the real TKB (the soldier 2002, the observer HMMWV 120, the
    /// devices 640 / 641). The creation itself is the seat presets' (<c>CreateEntityRequestSystemTests.WS4_*</c> / <c>S1e1_*</c>); here the request is materialised
    /// as <c>NetworkSpawningSystem</c> would (its components on a new entity, the type's translators) and <see cref="SeatPresetSystem"/> boards it.
    /// </summary>
    public sealed class DeviceEquipTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly NetworkEntityMap _map = new();
        private readonly ITkbDatabase _tkb = HrotEnvironment.CreateTkb();
        private readonly EmbarkationSystem _embark = new();
        private int _nextId = 500;

        public DeviceEquipTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.EntityGuid>()) _w.RegisterComponent<Fdp.Toolkit.Scenario.EntityGuid>();
            _w.SetSingletonManaged<ITkbDatabase>(_tkb);
            _w.SetSingletonManaged(_map);
            if (!_w.Bus.IsRegisteredManaged<EntityCreationRequest>()) _w.Bus.RegisterManaged<EntityCreationRequest>();
            if (!_w.Bus.IsRegistered<EmbarkEntityCommand>()) _w.Bus.Register<EmbarkEntityCommand>();
            if (!_w.Bus.IsRegistered<DisembarkEntityCommand>()) _w.Bus.Register<DisembarkEntityCommand>();
        }

        public void Dispose() => _w.Dispose();

        // ── the world ────────────────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>An entity of TKB <paramref name="type"/> as its translators make it (a carrier's stations, a device's DeviceInfo + Mountable), named, with a network id and a GUID.</summary>
        private Entity Of(long type, string name, Vector3 at)
        {
            var e = _w.CreateEntity();
            var t = _tkb.GetByType(type)!;
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(_w, e, t);
            new DeviceTkbTranslator().Inject(_w, e, t);
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new EntityInfo { Name = new FixedString64(name), ForceId = ForceId.Friend });
            if (!_w.HasComponent<Fdp.Toolkit.Combat.Components.Health>(e)) _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
            int id = _nextId++;
            _w.AddComponent(e, new NetworkIdentity { Value = id });
            _w.AddComponent(e, new Fdp.Toolkit.Scenario.EntityGuid(Guid.NewGuid()));
            _map.Register(id, e);
            return e;
        }

        private Entity Man(string name = "Rifleman") => Of(TkbEntityTypes.Infantry_Rifleman, name, new Vector3(10f, 20f, 0f));

        /// <summary>The creation requests on the bus this frame (the Equip just sent).</summary>
        private EntityCreationRequest[] Requests()
        {
            _w.Bus.SwapBuffers();
            return ((ISimulationView)_w).ReadManagedEvents<EntityCreationRequest>().ToArray();
        }

        /// <summary>What the creating node does with a request: a new entity of its type with its components, then the seat presets' boarding.</summary>
        private Entity Materialise(EntityCreationRequest r)
        {
            var info = (EntityInfo)r.InitialComponents!.Single(c => c is EntityInfo);
            var tf = (SimTransform)r.InitialComponents!.Single(c => c is SimTransform);
            var e = Of((long)r.TkbType, info.Name.ToString(), (Vector3)tf.Position);
            _w.AddComponent(e, (PresetSeatIntent)r.InitialComponents!.Single(c => c is PresetSeatIntent));
            new SeatPresetSystem(_map).Execute(_w, 0f);
            return e;
        }

        private Entity Equipped(Entity host, long type)
        {
            Assert.Null(DeviceEquip.Equip(_w, host, type));
            return Materialise(Assert.Single(Requests()));
        }

        /// <summary>One frame of the embark path: the commands sent this frame, applied by the list's owner.</summary>
        private void EmbarkFrame()
        {
            _w.Bus.SwapBuffers();
            _embark.Execute(_w, 0f);
        }

        private int SeatOf(Entity thing) => CarryStations.SeatOf(_w, thing, out _);
        private Entity CarrierOf(Entity thing) { CarryStations.SeatOf(_w, thing, out var c); return c; }

        // ── Equip (D-172) ────────────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// ⭐⭐ D-172 — Equip is ONE creation request of the device type carrying a <see cref="PresetSeatIntent"/> for the host's FIRST FREE kit seat (4, then 5), of his
        /// side, where he stands, journalled as a creation; boarded, the device is in that seat. A full kit refuses with the reason and sends nothing. ✅ Red-proof
        /// (compiles): the intent's seat pinned to 4 ⇒ the second device does not board (seat taken) ⇒ red.
        /// </summary>
        [Fact]
        public void SDS5e_Equip_CreatesTheDeviceIntoTheFirstFreeKitSeat_AndAFullKitRefusesWithTheReason()
        {
            var man = Man();
            Assert.Equal(4, DeviceEquip.FreeKitSeats(_w, man, out int total));
            Assert.Equal(4, total);

            Assert.Null(DeviceEquip.Equip(_w, man, TkbEntityTypes.Device_Binoculars, out var id));
            var r = Assert.Single(Requests());
            Assert.Equal((long)TkbEntityTypes.Device_Binoculars, (long)r.TkbType);
            var intent = (PresetSeatIntent)r.InitialComponents!.Single(c => c is PresetSeatIntent);
            Assert.Equal((_w.GetComponentRO<NetworkIdentity>(man).Value, (byte)4), (intent.HostNetworkId, intent.Seat));
            Assert.Equal(ForceId.Friend, ((EntityInfo)r.InitialComponents!.Single(c => c is EntityInfo)).ForceId);
            Assert.Equal(new Vector3(10f, 20f, 0f), (Vector3)((SimTransform)r.InitialComponents!.Single(c => c is SimTransform)).Position);
            Assert.Equal(EditKind.Create, EditJournal.Of(_w).Find(id)!.Kind);   // a journalled creation (edit framework F2)
            var binoculars = Materialise(r);
            Assert.Equal((man, 4), (CarrierOf(binoculars), SeatOf(binoculars)));

            var rangefinder = Equipped(man, TkbEntityTypes.Device_LaserRangefinder);
            Assert.Equal(5, SeatOf(rangefinder));
            Equipped(man, TkbEntityTypes.Device_Binoculars);
            Equipped(man, TkbEntityTypes.Device_LaserRangefinder);
            Assert.Equal(0, DeviceEquip.FreeKitSeats(_w, man, out _));

            Assert.Equal("kit full — 4 of 4", DeviceEquip.Equip(_w, man, TkbEntityTypes.Device_Binoculars));
            Assert.Empty(Requests());
            Assert.Equal("type 200 is not a device", DeviceEquip.Equip(_w, man, TkbEntityTypes.Infantry_Rifleman));
        }

        /// <summary>
        /// ⭐ D-172 / D-173 ② (<i>Mount device…</i>) — the observer HMMWV's DEVICE STATION (seat 7): with its preset rangefinder there it refuses (<i>device stations
        /// full</i>); <see cref="DeviceEquip.TakeAway"/> takes the preset out of the list and deletes it (the one delete path: a <c>DestroyEntityCommand</c>, journalled);
        /// then Equip creates a new device into station 7.
        /// </summary>
        [Fact]
        public void SDS5e_AVehiclesDeviceStation_IsEquippedAfterItsPresetIsTakenAway()
        {
            var hmmwv = Of(TkbEntityTypes.Truck_HMMWV_Observer, "OP", new Vector3(0f, 0f, 0f));
            var preset = Of(TkbEntityTypes.Device_LaserRangefinder, "Laser rangefinder", Vector3.Zero);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbarkAt(_w, preset, hmmwv, 7));
            Assert.Equal("device stations full — 1 of 1", DeviceEquip.Equip(_w, hmmwv, TkbEntityTypes.Device_Binoculars));

            Assert.Null(DeviceEquip.TakeAway(_w, preset));
            Assert.True(_w.GetComponentRO<PassengerBuffer>(hmmwv).Passengers[7].IsNull);   // the list let go of it first
            _w.Bus.SwapBuffers();
            var destroy = Assert.Single(((ISimulationView)_w).ReadManagedEvents<Fdp.Toolkit.NetworkSpawning.Events.DestroyEntityCommand>().ToArray());
            Assert.Equal(_w.GetComponentRO<NetworkIdentity>(preset).Value, destroy.NetworkId);

            var device = Equipped(hmmwv, TkbEntityTypes.Device_Binoculars);
            Assert.Equal((hmmwv, 7), (CarrierOf(device), SeatOf(device)));
        }

        /// <summary>⭐ D-176 — in a recording (Review) every action is refused with the read-only reason and nothing is sent or changed.</summary>
        [Fact]
        public void SDS5e_InAReplay_EveryActionIsRefused_ReadOnly()
        {
            var man = Man();
            var binoculars = Equipped(man, TkbEntityTypes.Device_Binoculars);
            Fdp.Toolkit.Replay.ReplayState.Enter(_w);
            Assert.Equal(Edits.ReplayRefusal, DeviceEquip.Equip(_w, man, TkbEntityTypes.Device_LaserRangefinder));
            Assert.Equal(Edits.ReplayRefusal, DeviceEquip.TakeAway(_w, binoculars));
            Assert.Equal(man, CarrierOf(binoculars));   // not taken out of the list
            Assert.Empty(Requests());
        }

        // ── stacking (D-182) ─────────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// ⭐⭐ D-182 — the binoculars in his kit are STACKED on the rangefinder (its stacking station) through the one embark path: they MOVE (out of the kit seat,
        /// into the station — never listed twice); <see cref="DeviceEquip.Unstack"/> puts them back into his kit; a rangefinder lying ALONE unstacks to the ground.
        /// <see cref="DeviceEquip.StackableHosts"/> lists the rangefinder (free station) and never the binoculars themselves; a cycle is refused. ✅ Red-proof
        /// (compiles): the move's <c>Unlist</c> removed from <c>Embarkation.TryEmbark</c> ⇒ the kit seat still holds them ⇒ red.
        /// </summary>
        [Fact]
        public void SDS5e_StackOn_MovesADeviceFromTheKitOntoTheRangefinder_AndUnstackPutsItBack_OrOnTheGround()
        {
            var man = Man();
            var binoculars = Equipped(man, TkbEntityTypes.Device_Binoculars);
            var rangefinder = Equipped(man, TkbEntityTypes.Device_LaserRangefinder);
            Span<Entity> hosts = stackalloc Entity[8];
            Assert.Equal(rangefinder, hosts[..DeviceEquip.StackableHosts(_w, binoculars, hosts)].ToArray().Single());

            Assert.Null(DeviceEquip.StackOn(_w, binoculars, rangefinder));
            EmbarkFrame();
            Assert.Equal((rangefinder, 0), (CarrierOf(binoculars), SeatOf(binoculars)));
            Assert.True(_w.GetComponentRO<PassengerBuffer>(man).Passengers[4].IsNull);   // moved, not copied
            Assert.Equal(1, _w.GetComponentRO<PassengerBuffer>(man).Count);
            Assert.Equal(binoculars, DeviceEquip.StackedOn(_w, rangefinder));
            Assert.Equal("Binoculars is stacked on Laser rangefinder", DeviceEquip.StackOn(_w, rangefinder, binoculars));   // ⛔ a cycle

            Assert.Null(DeviceEquip.Unstack(_w, binoculars));
            EmbarkFrame();
            Assert.Equal((man, 4), (CarrierOf(binoculars), SeatOf(binoculars)));
            Assert.True(DeviceEquip.StackedOn(_w, rangefinder).IsNull);

            // the rangefinder lying alone, the binoculars on it: off ⇒ on the ground beside it
            var lying = Of(TkbEntityTypes.Device_LaserRangefinder, "Lying rangefinder", new Vector3(100f, 0f, 0f));
            Assert.True(DeviceEquip.IsLoose(_w, lying));
            Assert.Null(DeviceEquip.StackOn(_w, binoculars, lying));
            EmbarkFrame();
            Assert.Equal(lying, CarrierOf(binoculars));
            Assert.Null(DeviceEquip.Unstack(_w, binoculars));
            EmbarkFrame();
            Assert.True(DeviceEquip.IsLoose(_w, binoculars));
            Assert.True(Vector3.Distance(new Vector3(100f, 0f, 0f), (Vector3)_w.GetComponentRO<SimTransform>(binoculars).Position) < 5f);
            Assert.Equal("Binoculars is not stacked", DeviceEquip.Unstack(_w, binoculars));
        }

        // ── pairings (D-175 / D-183) ─────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// ⭐⭐ D-175 / D-183 — <see cref="DeviceEquip.SetLink"/> writes <c>DeviceLinks.Peer0</c> through the edit framework (the <c>Device.Link.*</c> attribute — applied on
        /// the owner, here) as an AUTHORED link: the peer's network id AND its GUID; <see cref="DeviceEquip.ReceivesFrom"/> sees it from the other end; clearing it
        /// clears both. <see cref="DeviceEquip.SetControlled"/> writes <c>ControlledEntities</c> the same way. A non-device peer is refused. ✅ Red-proof (compiles):
        /// the handler's <c>RefSpec.ByExact</c> dropped ⇒ the GUID assertion reds.
        /// </summary>
        [Fact]
        public void SDS5e_SetLinkAndSetControlled_WriteAuthoredLinks_ThroughTheEditFramework_AndReceivesFromSeesThem()
        {
            var man = Man();
            var binoculars = Equipped(man, TkbEntityTypes.Device_Binoculars);
            var rangefinder = Equipped(man, TkbEntityTypes.Device_LaserRangefinder);

            Assert.Null(DeviceEquip.SetLink(_w, rangefinder, 0, binoculars));
            var links = _w.GetComponentRO<DeviceLinks>(rangefinder);
            Assert.Equal(EntityRef.Of(_w, binoculars), links.Peer0.Ref);
            Assert.Equal(Fdp.Core.RefForm.Exact, links.Peer0.Spec.Form);
            Assert.Contains(_w.GetComponentRO<Fdp.Toolkit.Scenario.EntityGuid>(binoculars).Value.ToString(), links.Peer0.Spec.ToString(), StringComparison.OrdinalIgnoreCase);
            Span<Entity> from = stackalloc Entity[4];
            Assert.Equal(rangefinder, from[..DeviceEquip.ReceivesFrom(_w, binoculars, from)].ToArray().Single());
            Assert.Equal(0, DeviceEquip.ReceivesFrom(_w, rangefinder, from));

            Assert.Equal("a device links only to another device", DeviceEquip.SetLink(_w, rangefinder, 1, man));
            Assert.Null(DeviceEquip.SetLink(_w, rangefinder, 0, Entity.Null));
            Assert.True(_w.GetComponentRO<DeviceLinks>(rangefinder).Peer0.IsNone);
            Assert.Equal(0, DeviceEquip.ReceivesFrom(_w, binoculars, from));

            var drone = Of(TkbEntityTypes.Infantry_Rifleman, "Something to command", new Vector3(5f, 5f, 0f));
            Assert.Null(DeviceEquip.SetControlled(_w, rangefinder, 2, drone));
            Assert.Equal(drone, _w.GetComponentRO<ControlledEntities>(rangefinder).Resolve(_w, 2));
        }

        /// <summary>⭐⭐ CE-6672 (§3.10c P-2, P-3) — <see cref="DeviceEquip.SetParams"/> goes through the edit framework (<c>Device.Params</c>): a device with NO params gets the
        /// record, a second write REPLACES it (a new instance, never a mutation), and a non-device is refused. 🔴 Red-proof: the handler's absent-component arm removed ⇒
        /// no record ⇒ red.</summary>
        [Fact]
        public void CE6672_SetParams_WritesAndReplacesTheRecord_ThroughTheEditFramework()
        {
            var man = Man();
            var binoculars = Equipped(man, TkbEntityTypes.Device_Binoculars);
            var view = (Fdp.ModuleHost.Abstractions.ISimulationView)_w;
            Assert.False(_w.TryGetTable(typeof(DeviceParams), out _) && _w.HasManagedComponent<DeviceParams>(binoculars), "anti-vacuity: no params yet");
            Assert.Null(DeviceEquip.SetParams(_w, binoculars, "{\"zoom\":7}"));
            var first = view.GetManagedComponentRO<DeviceParams>(binoculars);
            Assert.Equal("{\"zoom\":7}", first.Json);
            Assert.Null(DeviceEquip.SetParams(_w, binoculars, "{\"zoom\":10}"));
            var second = view.GetManagedComponentRO<DeviceParams>(binoculars);
            Assert.NotSame(first, second);
            Assert.Equal("{\"zoom\":10}", second.Json);
            Assert.Equal("{\"zoom\":7}", first.Json);
            Assert.Equal("not a device", DeviceEquip.SetParams(_w, man, "{}"));
        }

        // ── CE-2518 — the ControlEntity verb, the refusal reasons and the dead-slot clear (drone training §9.2c; devices D-147a) ─────────

        /// <summary>A rule entity whose subject is <paramref name="subject"/> (what a kit's link rule carries: <c>common.subject: ^subject</c>).</summary>
        private Entity RuleOf(Entity subject)
        {
            var r = _w.CreateEntity();
            _w.AddComponent(r, new Fdp.Toolkit.ScenarioRules.ObjectiveLinks { Subject = EntityRef.Of(_w, subject) });
            return r;
        }

        private double _now;
        private string FailureOf(Entity rule) => Fdp.Toolkit.ScenarioRules.Actions.ActionFailure.TryGet(_w, rule, out var f) ? f.Reason.ToString() : "";
        private Fbt.NodeStatus Step(ref Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityParams p, ref Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityState s, Entity rule, double dt = 0.5)
        {
            _now += dt;
            _w.SetSingleton(new GlobalTime { TotalTime = _now, DeltaTime = (float)dt });
            ControlledBy.PrepareFrame(_w);   // the brains' serial pre-pass: what the verb reads back
            return Hrot.AI.Behaviors.Brains.Objectives.Verbs.DeviceVerbs.ControlEntity(ref p, ref s, rule, _w);
        }

        /// <summary>
        /// ⭐⭐ CE-2518 (§9.2c DC-3/4/6) — a kit's link rule names no device: the verb finds the RULE'S SUBJECT's carried device of the named TKB type (by NAME), sends the
        /// <c>DeviceControls</c> write once, stays RUNNING until the pre-pass sees the slot, then succeeds — the slot an AUTHORED link (the drone's GUID), as the form writes it.
        /// ✅ Red-proof (compiles): <c>CarriedOfType</c> ignoring the type ⇒ the binoculars (the first device) are linked ⇒ red.
        /// </summary>
        [Fact]
        public void CE2518_ControlEntity_LinksTheSubjectsCarriedStationToTheDrone_RunningUntilVisible()
        {
            var man = Man();
            var binoculars = Equipped(man, TkbEntityTypes.Device_Binoculars);
            var station = Equipped(man, TkbEntityTypes.Device_DroneStation);
            var drone = Of(TkbEntityTypes.Infantry_Rifleman, "The kit's drone", new Vector3(5f, 5f, 0f));
            var rule = RuleOf(man);
            var p = new Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityParams { DeviceType = new FixedString64("Drone station"), Entity = new EntityLink(EntityRef.Of(_w, drone)) };
            var s = default(Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityState);

            Assert.Equal(Fbt.NodeStatus.Running, Step(ref p, ref s, rule));   // sent; not visible until the next pre-pass
            Assert.Equal(Fbt.NodeStatus.Success, Step(ref p, ref s, rule));
            Assert.Equal(drone, _w.GetComponentRO<ControlledEntities>(station).Resolve(_w, 0));
            Assert.Equal(Fdp.Core.RefForm.Exact, _w.GetComponentRO<ControlledEntities>(station).Entity0.Spec.Form);
            Assert.False(_w.HasComponent<ControlledEntities>(binoculars) && !_w.GetComponentRO<ControlledEntities>(binoculars).Entity0.IsNone);
            Assert.Equal(station, ControlledBy.Of(_w, drone));   // the drone finds its station the way the pilot does
        }

        /// <summary>
        /// ⭐ CE-2518 (DC-3, review B2) — an entity that is not here yet (a kit still expanding) holds the step RUNNING and nothing is sent; once it appears the link is
        /// made. Two devices and no type ⇒ it never guesses: after 30 s sim it FAILS naming why. ✅ Red-proof (compiles): the timeout check removed ⇒ Running for ever ⇒ red.
        /// </summary>
        [Fact]
        public void CE2518_ControlEntity_WaitsForTheEntity_AndAnAmbiguousHolderFailsAfterTheTimeoutNamingWhy()
        {
            var man = Man();
            Equipped(man, TkbEntityTypes.Device_Binoculars);
            var station = Equipped(man, TkbEntityTypes.Device_DroneStation);
            var rule = RuleOf(man);
            const int Later = 9100;
            var p = new Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityParams { DeviceType = new FixedString64(TkbEntityTypes.Device_DroneStation.ToString(System.Globalization.CultureInfo.InvariantCulture)), Entity = new EntityLink(new EntityRef(Later)) };
            var s = default(Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityState);
            for (int i = 0; i < 6; i++) Assert.Equal(Fbt.NodeStatus.Running, Step(ref p, ref s, rule));
            Assert.Equal(0, s.Sent);
            Assert.False(_w.HasComponent<ControlledEntities>(station));

            var drone = _w.CreateEntity();   // it arrives
            _w.AddComponent(drone, new NetworkIdentity { Value = Later });
            _map.Register(Later, drone);
            Assert.Equal(Fbt.NodeStatus.Running, Step(ref p, ref s, rule));
            Assert.Equal(Fbt.NodeStatus.Success, Step(ref p, ref s, rule));
            Assert.Equal(drone, _w.GetComponentRO<ControlledEntities>(station).Resolve(_w, 0));

            var vague = new Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityParams { Entity = new EntityLink(new EntityRef(Later)) };
            var vs = default(Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityState);
            var rule2 = RuleOf(man);
            Fbt.NodeStatus last = Fbt.NodeStatus.Running;
            for (int i = 0; i < 70 && last == Fbt.NodeStatus.Running; i++) last = Step(ref vague, ref vs, rule2);
            Assert.Equal(Fbt.NodeStatus.Failure, last);
            Assert.Contains("name the device type", FailureOf(rule2));

            var unknown = new Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityParams { DeviceType = new FixedString64("No such device"), Entity = new EntityLink(new EntityRef(Later)) };
            var us = default(Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityState);
            var rule3 = RuleOf(man);
            Assert.Equal(Fbt.NodeStatus.Failure, Step(ref unknown, ref us, rule3));   // a type the TKB does not know fails at once
            Assert.Contains("not in the TKB", FailureOf(rule3));

            var empty = new Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityParams { DeviceType = new FixedString64("Drone station") };   // an entity that did not bind
            var es = default(Hrot.AI.Behaviors.Brains.Objectives.Verbs.ControlEntityState);
            var rule4 = RuleOf(man);
            Assert.Equal(Fbt.NodeStatus.Failure, Step(ref empty, ref es, rule4));   // ⛔ never a silent "clear" (CE-2520: it read as success)
            Assert.Contains("no entity named", FailureOf(rule4));
        }

        /// <summary>
        /// ⭐ CE-2518 (D-147a, DC-9) — a slot whose entity was DESTROYED is cleared by the device's owner in the pre-pass (a kit removed at <c>StopEpisode</c>); a slot whose
        /// entity has NOT ARRIVED yet (a load in progress) is kept. ✅ Red-proof (compiles): <c>ClearDestroyed</c> skipped ⇒ the slot still names the dead drone ⇒ red.
        /// </summary>
        [Fact]
        public void CE2518_ADestroyedEntitysSlotIsCleared_ANotYetArrivedOneIsKept()
        {
            var man = Man();
            var station = Equipped(man, TkbEntityTypes.Device_DroneStation);
            const int Later = 9200;
            _w.AddComponent(station, ControlledEntities.Of(Later));   // authored, the drone not here yet
            for (int i = 0; i < 3; i++) ControlledBy.PrepareFrame(_w);
            Assert.False(_w.GetComponentRO<ControlledEntities>(station).Entity0.IsNone);   // kept

            var drone = _w.CreateEntity();
            _w.AddComponent(drone, new NetworkIdentity { Value = Later });
            _map.Register(Later, drone);
            ControlledBy.PrepareFrame(_w);
            Assert.Equal(station, ControlledBy.Of(_w, drone));

            _map.Unregister(Later, 0);
            _w.DestroyEntity(drone);
            ControlledBy.PrepareFrame(_w);
            Assert.True(_w.GetComponentRO<ControlledEntities>(station).Entity0.IsNone);
        }

        /// <summary>
        /// ⭐ CE-2518 (review B2) — the applier SAYS why it refuses: a write naming nothing alive used to return silently and read as Applied.
        /// ✅ Red-proof (compiles): the <c>ctx.Refusal</c> for "nothing alive" removed ⇒ the outcome is not Refused ⇒ red.
        /// </summary>
        [Fact]
        public void CE2518_TheApplierReportsWhyItRefuses()
        {
            var man = Man();
            var station = Equipped(man, TkbEntityTypes.Device_DroneStation);
            _w.AddComponent(station, new ControlledEntities());   // paired once already: this node owns its pairing, so the write is applied (or refused) HERE
            _w.SetAuthority<ControlledEntities>(station, true);
            var t = EditRequests.Write(_w, station, new[] { new Fdp.Toolkit.Replication.Patching.EntityAttributeChange { AttributeId = Fdp.Toolkit.Replication.Patching.AttributeIds.DeviceControls, SubIndex1 = 0, Value = Fdp.Toolkit.Replication.Patching.AttributeValue.FromLong(9300) } });
            Assert.True(EditOutcomeLog.Of(_w).TryGet(t.RequestId, out var o));
            Assert.Equal(EditStatus.Refused, o.Status);
            Assert.Contains("names nothing alive", o.Reason);
        }

        /// <summary>
        /// ⭐⭐ the round trip the ui lane's <c>dv-equip-roundtrip</c> runs in the editor, at the save's own seams: a rifleman Equipped with binoculars and a rangefinder,
        /// the rangefinder linked to the binoculars — the SAVE writes the link as the hand-authored demos hold it (the peer's GUID, <c>EntityLinkJsonConverter</c>), and a
        /// LOAD resolves it through the one load walker to whatever network id the binoculars get in the new world (<c>EntityRefRemap</c> with the load's scope —
        /// <c>StagingEntityExtractor</c>'s); the two kit seats are the <c>PassengerBuffer</c> + <c>IsEmbarkedTag</c> pair the S1e scenarios already save and load.
        /// </summary>
        [Fact]
        public void SDS5e_AnEquippedAndLinkedKit_SavesTheLinkByGuid_AndALoadResolvesItToTheNewNetworkId()
        {
            var man = Man();
            var binoculars = Equipped(man, TkbEntityTypes.Device_Binoculars);
            var rangefinder = Equipped(man, TkbEntityTypes.Device_LaserRangefinder);
            Assert.Null(DeviceEquip.SetLink(_w, rangefinder, 0, binoculars));
            Assert.Equal(((man, 4), (man, 5)), ((CarrierOf(binoculars), SeatOf(binoculars)), (CarrierOf(rangefinder), SeatOf(rangefinder))));

            var opts = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            string saved = System.Text.Json.JsonSerializer.Serialize(_w.GetComponentRO<DeviceLinks>(rangefinder), opts);
            var guid = _w.GetComponentRO<Fdp.Toolkit.Scenario.EntityGuid>(binoculars).Value;
            Assert.Contains(guid.ToString(), saved, StringComparison.OrdinalIgnoreCase);

            var loaded = System.Text.Json.JsonSerializer.Deserialize<DeviceLinks>(saved, opts);
            var scope = new Fdp.Toolkit.Scenario.ScenarioRefScope("rail");
            scope.Add(new EntityRef(9001), null, guid, null);   // the binoculars' network id in the NEW world
            object boxed = loaded;
            Assert.True(EntityRefRemap.WalkObject(boxed, new RefResolve(scope)));
            loaded = (DeviceLinks)boxed;
            Assert.Equal(new EntityRef(9001), loaded.Peer0.Ref);
            Assert.True(loaded.Peer1.IsNone);
        }

        // ── the queries: 0 B ─────────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>⭐ R-2084 — the forms read the queries every frame: <see cref="DeviceEquip.KitOf"/>, <see cref="DeviceEquip.FreeKitSeats"/>,
        /// <see cref="DeviceEquip.StackableHosts"/>, <see cref="DeviceEquip.ReceivesFrom"/>, <see cref="DeviceEquip.IsLoose"/>, <see cref="DeviceEquip.CanEquip"/> on
        /// a kit with room … allocate nothing in a steady frame.</summary>
        [Fact]
        public void SDS5e_TheQueries_AllocateNothing()
        {
            var man = Man();
            var binoculars = Equipped(man, TkbEntityTypes.Device_Binoculars);
            var rangefinder = Equipped(man, TkbEntityTypes.Device_LaserRangefinder);
            Assert.Null(DeviceEquip.SetLink(_w, rangefinder, 0, binoculars));
            Span<DeviceEquip.KitSeat> kit = stackalloc DeviceEquip.KitSeat[8];
            Span<Entity> buf = stackalloc Entity[8];
            int sum = 0;
            void Read(Span<DeviceEquip.KitSeat> k, Span<Entity> b)
            {
                sum += DeviceEquip.KitOf(_w, man, k) + DeviceEquip.FreeKitSeats(_w, man, out _) + DeviceEquip.StackableHosts(_w, binoculars, b)
                     + DeviceEquip.ReceivesFrom(_w, binoculars, b) + (DeviceEquip.IsLoose(_w, binoculars) ? 1 : 0) + (DeviceEquip.StackedOn(_w, rangefinder).IsNull ? 0 : 1)
                     + (DeviceEquip.CanEquip(_w, man, TkbEntityTypes.Device_Binoculars, out _) is null ? 1 : 0);
            }
            for (int i = 0; i < 20; i++) Read(kit, buf);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) Read(kit, buf);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.Equal(2, DeviceEquip.KitOf(_w, man, kit));
            Assert.Equal((binoculars, 4), (kit[0].Device, kit[0].Seat));
        }
    }
}
