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
