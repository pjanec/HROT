using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Hrot.CGF.Systems;
using Hrot.Common.Systems;   // Q65 obstacle 1: the request tier moved here
using Hrot.Core.Network;
using Fdp.Toolkit.Replication.Attributes;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Tkb;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.NetworkSpawning;
using Hrot.Map.Common;

namespace Hrot.SimHost.Tests
{
    // â”€â”€â”€ Stubs â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    internal sealed class StubIdAllocator : INetworkIdAllocator
    {
        private int _next;
        public long LastAllocatedId { get; private set; }

        public StubIdAllocator(int startId = 100) => _next = startId;
        public int AllocateId() { LastAllocatedId = _next; return _next++; }
        public void Reset(int startId = 0) => _next = startId;
        public void Dispose() { }
    }

    internal sealed class StubRequestSource : IEntityCreationRequestSource
    {
        private readonly List<EntityCreationRequest> _pending = new();

        public void Enqueue(EntityCreationRequest r) => _pending.Add(r);

        public void ProcessRequests(Action<EntityCreationRequest> handler)
        {
            foreach (var req in _pending)
                handler(req);
            _pending.Clear();
        }

        public void Dispose() { }
    }

    internal struct AckRecord
    {
        public Guid RequestId;
        public int  EntityId;   // stored as int to match pre-existing assertions
        public int  StatusCode; // same values as EntityOperationStatus
    }

    internal sealed class StubAckSink : IEntityAckSink
    {
        public List<AckRecord> WrittenAcks { get; } = new();

        public void WriteAck(Guid requestId, int entityId, EntityOperationStatus status)
            => WrittenAcks.Add(new AckRecord
            {
                RequestId  = requestId,
                EntityId   = (int)entityId,
                StatusCode = (int)status,
            });

        public void Dispose() { }
    }

    internal sealed class StubOwnershipStrategy : Fdp.Toolkit.Replication.Abstractions.IOwnershipDistributionStrategy
    {
        private readonly List<DescriptorGrant> _grants = new();

        public void AddGrant(long descriptorTypeId, int nodeId)
            => _grants.Add(new DescriptorGrant { DescriptorTypeId = descriptorTypeId, NodeId = (Fdp.Core.NodeId)(nodeId) });

        public IReadOnlyList<DescriptorGrant> GetInitialGrants(in Fdp.Toolkit.Replication.Abstractions.GrantRequest request)
            => _grants;
    }

    // â”€â”€â”€ Tests â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    public class CreateEntityRequestSystemTests
    {
        private const long  ValidTkbType  = 42L;
        // ValidDisType is kept as ulong for engine-side assertions.
        private const ulong ValidDisType  = 0x0100_0000_0000_0001UL;
        private const int   LocalNodeId   = 7;

        // â”€â”€ Fixture helpers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        private static TkbDatabase CreateTkb()
        {
            var db = new TkbDatabase();
            db.Register(new TkbTemplate("TestVehicle", ValidTkbType));
            return db;
        }

        private static EntityRepository CreateWorld()
        {
            var repo = new EntityRepository();
            // Register component types that SpawnEntityCommand will carry through the bus
            repo.RegisterComponent<NetworkIdentity>();
            repo.RegisterComponent<NetworkAuthority>();
            repo.RegisterComponent<TkbIdentity>();
            repo.RegisterComponent<GhostStateTracker>();
            // Register events used by NetworkSpawningSystem if it were running
            repo.RegisterEvent<Fdp.Toolkit.Lifecycle.Events.ConstructionOrder>();
            repo.RegisterEvent<Fdp.Toolkit.Lifecycle.Events.DestructionOrder>();
            return repo;
        }

        private static EntityCreationRequest MakeValidRequest(long tkbType = ValidTkbType) =>
            new EntityCreationRequest
            {
                RequestId          = Guid.NewGuid(),
                OwnerAppInstanceId = LocalNodeId,
                TkbType            = (Fdp.Core.TkbTypeId)(tkbType),
                DisType            = ValidDisType,
            };

        private static (CreateEntityRequestSystem system, StubAckSink ackSink, StubIdAllocator idAlloc)
            BuildSystem(ITkbDatabase tkb, StubRequestSource requestSource)
        {
            var idAlloc = new StubIdAllocator(startId: 100);
            var ackSink = new StubAckSink();
            var system  = new CreateEntityRequestSystem(
                requestSource, ackSink, tkb, idAlloc, LocalNodeId,
                jsonAttributeCompiler: null);
            return (system, ackSink, idAlloc);
        }

        // â”€â”€ Tests â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        // ── ⭐⭐ Weapon systems WS-4 (W-I; STEER_Behaviors_To_Backend_Weapon_Systems_Crew_Presets; DESIGN_Weapon_Systems §4d) ──────────

        private const long PresetHost = 9104L, PresetGun = 9600L, PresetMan = 9200L;

        /// <summary>
        /// ⭐⭐ Air Ops slice 6a F4 (DESIGN_Air_Operations §7a; 🔒 user `2026-10-14` "extend the wire capacity") — a placed doors-off UH-60
        /// (404, the REAL catalogue) spawns its two door gunners and two M134s into seats 8–11, beyond the old 8-wide list: its 8 rider seats
        /// stay free for a squad. Boarded, each M134 is controlled by the helicopter and fires while its door gunner is in the fight; a door
        /// gunner shot ⇒ his gun falls silent (<c>NoGunner</c>), the other still fires. ✅ Red-proof: Capacity 8 ⇒ the translator refuses 12
        /// seats ⇒ red.
        /// </summary>
        [Fact]
        public void F4_APlacedDoorsOffBlackHawk_HoldsTwoM134s_AndTwoDoorGunners_ItsRidersSeatsStayFree()
        {
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            var repo   = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(Hrot.Map.Common.TkbEntityTypes.Heli_UH60_DoorsOff), DisType = ValidDisType,
                InitialComponents = new List<object> { new EntityInfo { Name = "H1", ForceId = ForceId.Friend } },
            });
            var (system, _, _) = BuildSystem(tkb, source);
            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            Assert.Equal(5, commands.Count);   // the helicopter + 2 door gunners + 2 M134s
            var seats = commands.Where(c => c.TkbType != Hrot.Map.Common.TkbEntityTypes.Heli_UH60_DoorsOff)
                .Select(c => ((long)c.TkbType, ((Fdp.Toolkit.Behavior.Components.PresetSeatIntent)c.InitialComponents!.Single(i => i is Fdp.Toolkit.Behavior.Components.PresetSeatIntent)).Seat))
                .OrderBy(x => x.Seat).ToArray();
            Assert.Equal(new[] { (Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman, (byte)8), (Hrot.Map.Common.TkbEntityTypes.WeaponSystem_M134Minigun, (byte)9),
                                 (Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman, (byte)10), (Hrot.Map.Common.TkbEntityTypes.WeaponSystem_M134Minigun, (byte)11) }, seats);

            // boarded by SeatPresetSystem on the real types
            using var w = new EntityRepository();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.OpenPassengerCabin>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>();
            w.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); w.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            w.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
            w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            var placed = new List<(Entity, byte)>();
            foreach (var (type, seat) in seats)
            {
                var e = w.CreateEntity();
                if (type == Hrot.Map.Common.TkbEntityTypes.WeaponSystem_M134Minigun)
                    new Fdp.Toolkit.Combat.WeaponSystemTkbTranslator().Inject(w, e, tkb.GetByType(type));
                else w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
                w.AddComponent(e, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 700, Seat = seat });
                placed.Add((e, seat));
            }
            var heli = w.CreateEntity();
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(w, heli, tkb.GetByType(Hrot.Map.Common.TkbEntityTypes.Heli_UH60_DoorsOff));
            map.Register(700, heli);
            new Hrot.Common.EntityCreation.SeatPresetSystem(map).Execute(w, 0f);

            var list = w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(heli);
            foreach (var (e, seat) in placed) Assert.Equal(e, list.Passengers[seat]);
            Assert.Equal(8, Fdp.Toolkit.Behavior.Embarkation.CapacityOf(w, heli));        // the riders' seats
            Assert.Equal(0, Fdp.Toolkit.Behavior.Embarkation.FreeSeat(w, heli));          // … all still free
            var (leftGunner, leftGun, rightGun) = (placed[0].Item1, placed[1].Item1, placed[3].Item1);
            Assert.Equal(heli, Fdp.Toolkit.Combat.WeaponSystems.ControllerOf(w, leftGun));
            Assert.True(Fdp.Toolkit.Combat.WeaponSystems.CanFire(w, leftGun));
            Assert.True(Fdp.Toolkit.Combat.WeaponSystems.CanFire(w, rightGun));

            w.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(leftGunner).Current = 0f;   // the left door gunner is shot
            Assert.False(Fdp.Toolkit.Combat.WeaponSystems.CanFire(w, leftGun, out var why));
            Assert.Equal(Fdp.Toolkit.Combat.WeaponHold.NoGunner, why);
            Assert.True(Fdp.Toolkit.Combat.WeaponSystems.CanFire(w, rightGun));
        }

        /// <summary>
        /// ⭐⭐ CE-11104 (DESIGN_Player_Join D-9; user <c>2026-12-12</c>: "yes, build both") — the CREW of a PLAYABLE vehicle is playable: the HMMWV's (102, the real catalogue) rifleman is created WITH <c>Playable { the vehicle's
        /// side, "&lt;vehicle&gt; — &lt;seat role&gt;" }</c>; the M2 in its ring is no crewman and gets none; the crew of a vehicle WITHOUT <c>Playable</c> is not playable. 🔴 Mutations: the preset ignoring the host's
        /// Playable ⇒ the first row red; every preset playable (no person test) ⇒ the gun row red.
        /// </summary>
        [Fact]
        public void CE11104_TheCrewOfAPlayableVehicle_IsCreatedPlayable_AndTheCrewOfAnotherVehicleIsNot()
        {
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            List<SpawnEntityCommand> Spawn(bool playable, Fdp.Core.ForceId side)
            {
                var repo = CreateWorld();
                var source = new StubRequestSource();
                var comps = new List<object> { new EntityInfo { Name = "H1", ForceId = side } };
                if (playable) comps.Add(new Hrot.Common.Playable { Side = side, SlotName = new Fdp.Core.FixedString32("Technical") });
                source.Enqueue(new EntityCreationRequest { RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Truck_HMMWV, DisType = ValidDisType, InitialComponents = comps });
                var (system, _, _) = BuildSystem(tkb, source);
                system.Execute(repo, 0f);
                repo.Bus.SwapBuffers();
                return ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>().Where(c => c.TkbType != Hrot.Map.Common.TkbEntityTypes.Truck_HMMWV).ToList();
            }

            var crewed = Spawn(true, Fdp.Core.ForceId.Hostile);
            var man = Assert.Single(crewed, c => (long)c.TkbType == Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman);
            var p = Assert.Single(man.InitialComponents!.OfType<Hrot.Common.Playable>());
            Assert.Equal(Fdp.Core.ForceId.Hostile, p.Side);                                             // the vehicle's side
            Assert.StartsWith("H1 — ", p.SlotName.ToString());                                          // its name, then the seat's role
            Assert.DoesNotContain(crewed.Where(c => (long)c.TkbType != Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman), c => c.InitialComponents!.Any(i => i is Hrot.Common.Playable));   // the ring gun is no crewman

            var plain = Spawn(false, Fdp.Core.ForceId.Friend);
            Assert.NotEmpty(plain);
            Assert.All(plain, c => Assert.DoesNotContain(c.InitialComponents!, i => i is Hrot.Common.Playable));
        }

        /// <summary>
        /// ⭐⭐ ui handoff P1 (DESIGN_Weapon_Systems §5a; the twin of the 104 rails above, on the REAL catalogue) — a placed armed variant
        /// spawns its weapon and its gunner into the seats its type names: the HMMWV (102) its rifleman into the roof-ring gunner seat 3
        /// and an M2 into the ring station 4 (its three passenger seats 0–2 stay free); the new technicals 108 / 109 a DShK / an M134 into
        /// the bed station 2 and a rifleman into gunner seat 1. Boarded, the weapon is controlled by the vehicle and may fire. A save /
        /// load (the request carries SeatPresetsFilled) adds NEITHER again. (Red by construction — not run: 102 with the old
        /// PassengerSeats(3) ⇒ one command.)
        /// </summary>
        [Theory]
        [InlineData(Hrot.Map.Common.TkbEntityTypes.Truck_HMMWV, Hrot.Map.Common.TkbEntityTypes.WeaponSystem_M2Hmg, 3, 4, 3, Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman)]
        [InlineData(Hrot.Map.Common.TkbEntityTypes.Technical_Dshk, Hrot.Map.Common.TkbEntityTypes.WeaponSystem_DshkHmg, 1, 2, 0, Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman)]
        [InlineData(Hrot.Map.Common.TkbEntityTypes.Technical_Minigun, Hrot.Map.Common.TkbEntityTypes.WeaponSystem_M134Minigun, 1, 2, 0, Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman)]
        [InlineData(Hrot.Map.Common.TkbEntityTypes.Technical_Zu23, Hrot.Map.Common.TkbEntityTypes.WeaponSystem_Zu23, 1, 2, 0, Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman)]   // ⭐ CE-2190
        // ⭐ BR-16 — the urban APC's 12.7 mm RWS: an M2 in roof station 9, worked by an enclosed soldier in gunner seat 8; its squad's 8 seats stay free
        [InlineData((long)TkbEntityTypes.Urban_MilitaryApc, Hrot.Map.Common.TkbEntityTypes.WeaponSystem_M2Hmg, 8, 9, 8,
                    (long)TkbEntityTypes.Urban_InfantrySoldier)]
        public void P1_APlacedArmedVariant_HoldsItsWeaponAndGunner_AndALoadAddsNeither(long hostType, long weaponType, int gunnerSeat,
                                                                                        int stationSeat, int riders, long gunnerType)
        {
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            SpawnEntityCommand[] Place(object mark)
            {
                var repo = CreateWorld();
                var source = new StubRequestSource();
                source.Enqueue(new EntityCreationRequest
                {
                    RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(hostType), DisType = ValidDisType, PreAllocatedNetworkId = 900,
                    InitialComponents = new List<object> { mark },
                });
                var (system, _, _) = BuildSystem(tkb, source);
                system.Execute(repo, 0f);
                repo.Bus.SwapBuffers();
                return ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>().ToArray();
            }

            var commands = Place(new EntityInfo { Name = "V1", ForceId = ForceId.Friend });
            Assert.Equal(3, commands.Length);   // the vehicle + its weapon + its gunner
            var seats = commands.Where(c => c.TkbType != hostType)
                .Select(c => ((long)c.TkbType, ((Fdp.Toolkit.Behavior.Components.PresetSeatIntent)c.InitialComponents!.Single(i => i is Fdp.Toolkit.Behavior.Components.PresetSeatIntent)).Seat))
                .OrderBy(x => x.Seat).ToArray();
            Assert.Equal(new[] { (gunnerType, (byte)gunnerSeat), (weaponType, (byte)stationSeat) }, seats);
            Assert.Single(Place(new Fdp.Toolkit.Behavior.Components.SeatPresetsFilled { Filled = 1 }));   // the saved vehicle: neither again

            using var w = new EntityRepository();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.OpenPassengerCabin>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>();
            w.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); w.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            w.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
            w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            Entity gun = Entity.Null;
            foreach (var (type, seat) in seats)
            {
                var e = w.CreateEntity();
                if (type == weaponType) { new Fdp.Toolkit.Combat.WeaponSystemTkbTranslator().Inject(w, e, tkb.GetByType(type)); gun = e; }
                else w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
                w.AddComponent(e, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 900, Seat = seat });
            }
            var vehicle = w.CreateEntity();
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(w, vehicle, tkb.GetByType(hostType));
            map.Register(900, vehicle);
            new Hrot.Common.EntityCreation.SeatPresetSystem(map).Execute(w, 0f);

            Assert.Equal(gun, w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(vehicle).Passengers[stationSeat]);
            Assert.Equal(vehicle, Fdp.Toolkit.Combat.WeaponSystems.ControllerOf(w, gun));
            Assert.True(Fdp.Toolkit.Combat.WeaponSystems.CanFire(w, gun));
            Assert.Equal(riders, Fdp.Toolkit.Behavior.Embarkation.CapacityOf(w, vehicle));   // the HMMWV's three passenger seats …
            if (riders > 0) Assert.Equal(0, Fdp.Toolkit.Behavior.Embarkation.FreeSeat(w, vehicle));   // … all still free
        }

        /// <summary>
        /// ⭐⭐ <c>CE-8333</c> (devices D-149; stations §20a) — the fire-control cabin's roof RWS gun OPERATES ITSELF: its preset is created with the task
        /// <c>RemoteOperated</c> (a pending <c>UnitIntent</c>, origin Superior), and once boarded into the ring it is its OWN controller and keeps
        /// <c>CanShoot</c> (nobody in the cabin is possessed, and the cabin's brain is an SOP that must never fire — CE-2084). ⛔ Type 121's ring is
        /// unchanged: no task, the vehicle its controller, CanShoot stripped aboard (its possessed gunner works it).
        /// 🔴 Mutation: <c>ControllerOf</c> without the OperatesItself branch ⇒ the cabin's controller is the vehicle ⇒ red.
        /// ⭐ <c>CE-13067</c> (Combat_Ugv UG-2) — the GUN ROBOT's MG is the same self-operated mount (its ring, seat 0): created RemoteOperated, its own controller, CanShoot kept.
        /// </summary>
        [Theory]
        [InlineData(Hrot.Map.Common.TkbEntityTypes.Truck_HMMWV_CabinRws, true, Hrot.Map.Common.TkbEntityTypes.WeaponSystem_RwsMg, 4)]
        [InlineData(Hrot.Map.Common.TkbEntityTypes.Truck_HMMWV_Rws, false, Hrot.Map.Common.TkbEntityTypes.WeaponSystem_RwsMg, 4)]
        [InlineData(Hrot.Map.Common.TkbEntityTypes.Ugv_Gun, true, Hrot.Map.Common.TkbEntityTypes.WeaponSystem_UgvMg, 0)]   // ⭐ CE-13067
        public void CE8333_TheCabinsRwsGun_StartsRemoteOperated_AndIsItsOwnController_TheRwsHmmwvsIsNot(long hostType, bool operatesItself, long weaponType, int ringSeat)
        {
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            var repo = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)hostType, DisType = ValidDisType, PreAllocatedNetworkId = 900,
                InitialComponents = new List<object> { new EntityInfo { Name = "V1", ForceId = ForceId.Friend } },
            });
            var (system, _, _) = BuildSystem(tkb, source);
            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var gunCommand = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>().ToArray().Single(c => (long)c.TkbType == weaponType);
            var task = gunCommand.InitialComponents!.OfType<Fdp.Toolkit.Behavior.Components.UnitIntent>().ToArray();
            if (operatesItself)
            {
                var intent = Assert.Single(task);
                Assert.Equal(Hrot.Map.Definitions.Behavior.BehaviorNames.RemoteOperated, intent.Behavior.Name);
                Assert.Equal(Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Superior, intent.Behavior.Origin);
            }
            else Assert.Empty(task);
            byte ring = ((Fdp.Toolkit.Behavior.Components.PresetSeatIntent)gunCommand.InitialComponents!.Single(i => i is Fdp.Toolkit.Behavior.Components.PresetSeatIntent)).Seat;
            Assert.Equal(ringSeat, ring);

            using var w = new EntityRepository();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.OpenPassengerCabin>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>();
            w.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); w.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            w.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            var gun = w.CreateEntity();
            new Fdp.Toolkit.Combat.WeaponSystemTkbTranslator().Inject(w, gun, tkb.GetByType(weaponType));
            w.AddComponent(gun, new Fdp.Toolkit.Behavior.Components.ActorCapabilityState { Capabilities = Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanShoot });
            w.AddComponent(gun, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 900, Seat = ring });
            var vehicle = w.CreateEntity();
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(w, vehicle, tkb.GetByType(hostType));
            map.Register(900, vehicle);
            new Hrot.Common.EntityCreation.SeatPresetSystem(map).Execute(w, 0f);

            Assert.Equal(gun, w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(vehicle).Passengers[ring]);
            Assert.Equal(operatesItself, Fdp.Toolkit.Behavior.Embarkation.OperatesItself(w, vehicle, ring));
            Assert.Equal(operatesItself ? gun : vehicle, Fdp.Toolkit.Combat.WeaponSystems.ControllerOf(w, gun));
            Assert.Equal(operatesItself, (w.GetComponentRO<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>(gun).Capabilities
                                          & Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanShoot) != 0);
        }

        /// <summary>
        /// ⭐ <c>CE-11107</c> — the link the RWS HMMWV's gunner relies on: type 121's console is CREATED with <c>ControlledEntities</c> naming the ring gun's network id (<c>SeatDto.ControlsSeat</c>), so
        /// <c>FireControls.Of(gun)</c> finds it (the possessed man fires through it). 🔴 Mutation: <c>ControlsSeat</c> unread in <c>SeatPresets.ControlsOf</c> ⇒ no <c>ControlledEntities</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE11107_Type121_TheConsoleIsCreatedNamingTheRingGun()
        {
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            var repo = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Truck_HMMWV_Rws, DisType = ValidDisType, PreAllocatedNetworkId = 900,
                InitialComponents = new List<object> { new EntityInfo { Name = "V1", ForceId = ForceId.Friend } },
            });
            var (system, _, _) = BuildSystem(tkb, source);
            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>().ToArray();
            var gun = commands.Single(c => (long)c.TkbType == Hrot.Map.Common.TkbEntityTypes.WeaponSystem_RwsMg);
            var console = commands.Single(c => (long)c.TkbType == Hrot.Map.Common.TkbEntityTypes.Device_RwsConsole);
            var named = console.InitialComponents!.OfType<Fdp.Toolkit.Behavior.Devices.ControlledEntities>().Single();
            Assert.Equal(gun.NetworkId, named.Entity0.Ref.NetworkId);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2187</c> (DESIGN_Weapon_Systems §5c) — a placed MANPADS gunner (202) comes with his Stinger (613): ONE more spawn command
        /// (the launcher, for his carry station — seat 1), and once the preset fills it the launcher rides on his back, HE controls it
        /// (it fires carried) and it can fire. The first soldier preset with a weapon on his back.
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-2596</c> (user 2026-12-21, point 1) — the BODY capabilities are always the type's: a rifleman (200) loaded with a capability
        /// list saved before his type had a body with stances (<c>CanMove, CanShoot, CanInteract</c>) spawns able to change stance and aim; the
        /// authored flags stay as saved (a list without CanMove keeps him unable to move). 📐 33 scenarios froze their men upright. 🔴 Red-proof:
        /// drop the OR in CreateEntityRequestSystem ⇒ no CanChangeStance ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE2596_ASavedCapabilityList_GetsTheTypesBodyCapabilities_KeepsItsAuthoredOnes(bool canMove)
        {
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            var repo = CreateWorld();
            var source = new StubRequestSource();
            var saved = Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanShoot | Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanInteract
                      | (canMove ? Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanMove : 0);
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman),
                DisType = ValidDisType, PreAllocatedNetworkId = 903,
                InitialComponents = new List<object> { new EntityInfo { Name = "R1", ForceId = ForceId.Friend },
                                                       new Fdp.Toolkit.Behavior.Components.ActorCapabilityState { Capabilities = saved } },
            });
            var (system, _, _) = BuildSystem(tkb, source);
            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var man = Assert.Single(((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>().ToArray(),
                                    c => c.TkbType == Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman);
            var caps = ((Fdp.Toolkit.Behavior.Components.ActorCapabilityState)man.InitialComponents!
                .Single(i => i is Fdp.Toolkit.Behavior.Components.ActorCapabilityState)).Capabilities;
            Assert.True(caps.HasFlag(Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanChangeStance));
            Assert.True(caps.HasFlag(Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanAim));
            Assert.Equal(canMove, caps.HasFlag(Fdp.Toolkit.Behavior.Components.ActorCapabilities.CanMove));   // authored: as saved
        }

        [Fact]
        public void CE2187_APlacedStingerGunner_CarriesALauncherHeCanFire()
        {
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            var repo = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(Hrot.Map.Common.TkbEntityTypes.Infantry_StingerGunner),
                DisType = ValidDisType, PreAllocatedNetworkId = 901, InitialComponents = new List<object> { new EntityInfo { Name = "S1", ForceId = ForceId.Friend } },
            });
            var (system, _, _) = BuildSystem(tkb, source);
            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>().ToArray();
            Assert.Equal(2, commands.Length);   // the soldier + his launcher
            var launcherCmd = Assert.Single(commands, c => c.TkbType == Hrot.Map.Common.TkbEntityTypes.WeaponSystem_Stinger);
            Assert.Equal(1, ((Fdp.Toolkit.Behavior.Components.PresetSeatIntent)launcherCmd.InitialComponents!
                .Single(i => i is Fdp.Toolkit.Behavior.Components.PresetSeatIntent)).Seat);

            using var w = new EntityRepository();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.OpenPassengerCabin>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            w.RegisterComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>();
            w.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); w.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            w.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
            w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            var launcher = w.CreateEntity();
            new Fdp.Toolkit.Combat.WeaponSystemTkbTranslator().Inject(w, launcher, tkb.GetByType(Hrot.Map.Common.TkbEntityTypes.WeaponSystem_Stinger));
            w.AddComponent(launcher, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 901, Seat = 1 });
            var soldier = w.CreateEntity();
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(w, soldier, tkb.GetByType(Hrot.Map.Common.TkbEntityTypes.Infantry_StingerGunner));
            w.AddComponent(soldier, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
            map.Register(901, soldier);
            new Hrot.Common.EntityCreation.SeatPresetSystem(map).Execute(w, 0f);

            Assert.Equal(launcher, w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(soldier).Passengers[1]);
            Assert.Equal(soldier, Fdp.Toolkit.Combat.WeaponSystems.ControllerOf(w, launcher));
            Assert.True(Fdp.Toolkit.Combat.WeaponSystems.CanFire(w, launcher));
        }

        /// <summary>
        /// ⭐⭐ Simulated devices S1e-1 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.1 R7-4, §3.2 D-1″, §3.3 R4-2) — a placed OBSERVER HMMWV (120)
        /// comes with its laser rangefinder (640) PRE-MOUNTED: one preset spawn for its device station (seat 7); boarded, the device is an ITEM of kind
        /// Device (its type's <c>Mountable</c>) and a DEVICE (its type's <c>DeviceInfo</c>: the rangefinder's behaviour), and its operator is whoever sits
        /// in the COMMANDER seat (6) that operates the station — the device walk writes the <c>Operated</c> row naming HIS station.
        /// </summary>
        [Fact]
        public void S1e1_APlacedObserverHmmwv_PreMountsItsRangefinder_OperatedByTheCommanderSeat()
        {
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            var repo = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(Hrot.Map.Common.TkbEntityTypes.Truck_HMMWV_Observer),
                DisType = ValidDisType, PreAllocatedNetworkId = 902, InitialComponents = new List<object> { new EntityInfo { Name = "OP", ForceId = ForceId.Friend } },
            });
            var (system, _, _) = BuildSystem(tkb, source);
            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>().ToArray();
            Assert.Equal(3, commands.Length);   // the HMMWV (no crew) + its roof M2 + its rangefinder
            var deviceCmd = Assert.Single(commands, c => c.TkbType == Hrot.Map.Common.TkbEntityTypes.Device_LaserRangefinder);
            Assert.Equal(7, ((Fdp.Toolkit.Behavior.Components.PresetSeatIntent)deviceCmd.InitialComponents!
                .Single(i => i is Fdp.Toolkit.Behavior.Components.PresetSeatIntent)).Seat);

            using var w = new EntityRepository();
            SimHostComponentRegistry.RegisterAll(w);
            CognitiveComponentRegistry.RegisterAll(w);
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            var device = w.CreateEntity();
            var deviceType = tkb.GetByType(Hrot.Map.Common.TkbEntityTypes.Device_LaserRangefinder);
            new Fdp.Toolkit.Behavior.Translators.BehaviorTkbTranslator().Inject(w, device, deviceType);
            new Fdp.Toolkit.Behavior.Devices.DeviceTkbTranslator().Inject(w, device, deviceType);
            w.AddComponent(device, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 902, Seat = 7 });
            var hmmwv = w.CreateEntity();
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(w, hmmwv, tkb.GetByType(Hrot.Map.Common.TkbEntityTypes.Truck_HMMWV_Observer));
            map.Register(902, hmmwv);
            new Hrot.Common.EntityCreation.SeatPresetSystem(map).Execute(w, 0f);

            Assert.Equal(device, w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(hmmwv).Passengers[7]);
            Assert.Equal((byte)Fdp.Toolkit.Tkb.Domain.MountKinds.Device, w.GetComponentRO<Fdp.Toolkit.Combat.Mountable>(device).MountKinds);
            Assert.Equal(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceRangefinder, w.GetComponentRO<Fdp.Toolkit.Behavior.Devices.DeviceInfo>(device).Behavior.ToString());
            Assert.False(Fdp.Toolkit.Combat.WeaponSystems.IsWeaponSystem(w, device));   // an item, never a weapon

            // the commander takes seat 6 and is possessed by station 7: the walk makes him the device's operator, the row names HIS station
            var commander = w.CreateEntity();
            w.AddComponent(commander, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
            Assert.Equal(Fdp.Toolkit.Behavior.EmbarkResult.Applied, Fdp.Toolkit.Behavior.Embarkation.TryEmbarkAt(w, commander, hmmwv, 6));
            Assert.Equal(commander, Fdp.Toolkit.Behavior.Devices.DeviceOperators.OperatorOf(w, device));
            w.AddComponent(commander, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (StationId)7, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Riding, Epoch = 1 });
            Fdp.Toolkit.Behavior.Devices.DeviceOperators.Sync(w, device);
            var row = w.GetComponentRO<Fdp.Toolkit.Behavior.Possession.PossessedBy>(device);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.PossessionMode.Operated, row.Mode);
            Assert.Equal((StationId)7, row.StationNodeId);
            Assert.Equal(commander, w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(hmmwv).Passengers[6]);   // the seat holds HIM, not the device
        }

        /// <summary>A technical's TKB: a host with a driver seat, a gunner seat starting with a rifleman and a pintle station starting
        /// with an M2; the M2 and the rifleman.</summary>
        private static TkbDatabase PresetTkb()
        {
            var db = new TkbDatabase();
            var host = new TkbTemplate("Technical", PresetHost);
            host.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CarrierDefDto { Seats =
            {
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver },
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, StartWith = PresetMan },
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station,
                    Accepts = Fdp.Toolkit.Tkb.Domain.MountKinds.Pintle, OperatedBy = 1, NeedsGunner = true, StartWith = PresetGun },
            } });
            db.Register(host);
            var gun = new TkbTemplate("M2", PresetGun);
            gun.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSystemDto { MountKinds = Fdp.Toolkit.Tkb.Domain.MountKinds.Pintle });
            db.Register(gun);
            db.Register(new TkbTemplate("Rifleman", PresetMan));
            return db;
        }

        /// <summary>⭐ CE-13490 — a seat its author filled gets no second man; the type's other seats are filled as ever, and the host is marked. 🔴 Red-proof: the authored riders not read ⇒ three commands.</summary>
        [Fact]
        public void CE13490_ASeatTheAuthorFilled_GetsNoPreset()
        {
            SpawnEntityCommand[] Place(params int[] seats)
            {
                var repo = CreateWorld();
                var source = new StubRequestSource();
                var riders = new Hrot.Common.Serializers.InitialPassengersIntent();
                riders.Seats.AddRange(seats);
                source.Enqueue(new EntityCreationRequest
                {
                    RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(PresetHost), DisType = ValidDisType,
                    InitialComponents = new List<object> { new EntityInfo { Name = "T1", ForceId = ForceId.Hostile }, riders },
                });
                var (system, _, _) = BuildSystem(PresetTkb(), source);
                system.Execute(repo, 0f);
                repo.Bus.SwapBuffers();
                return ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>().ToArray();
            }

            var one = Place(1);   // the gunner's seat: its gun still comes
            Assert.Equal(new[] { PresetHost, PresetGun }.OrderBy(t => t), one.Select(c => (long)c.TkbType).OrderBy(t => t));
            var both = Assert.Single(Place(1, 2));
            Assert.Contains(both.InitialComponents!, c => c is Fdp.Toolkit.Behavior.Components.SeatPresetsFilled);
        }

        /// <summary>
        /// ⭐⭐ WS-4 (W-I) — a placed technical is ONE request, and the node servicing it spawns its seat presets beside it: the M2 for the
        /// station, a rifleman of the HOST'S SIDE for the gunner seat, each naming its seat on its host (PresetSeatIntent); the host is
        /// marked filled (SeatPresetsFilled, saved). ✅ Red-proof: without the 3.6/4c steps ⇒ one command ⇒ red.
        /// </summary>
        [Fact]
        public void WS4_APlacedHost_SpawnsItsSeatPresets_OfItsSide_AndIsMarkedFilled()
        {
            var repo   = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(PresetHost), DisType = ValidDisType,
                InitialComponents = new List<object> { new EntityInfo { Name = "T1", ForceId = ForceId.Hostile } },
            });
            var (system, _, _) = BuildSystem(PresetTkb(), source);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            Assert.Equal(3, commands.Count);
            var host = commands.Single(c => c.TkbType == PresetHost);
            Assert.Contains(host.InitialComponents!, c => c is Fdp.Toolkit.Behavior.Components.SeatPresetsFilled);
            foreach (var (type, seat) in new[] { (PresetMan, 1), (PresetGun, 2) })
            {
                var preset = commands.Single(c => c.TkbType == type);
                var intent = (Fdp.Toolkit.Behavior.Components.PresetSeatIntent)preset.InitialComponents!.Single(c => c is Fdp.Toolkit.Behavior.Components.PresetSeatIntent);
                Assert.Equal((host.NetworkId, (byte)seat), (intent.HostNetworkId, intent.Seat));
                Assert.Equal(ForceId.Hostile, ((EntityInfo)preset.InitialComponents!.Single(c => c is EntityInfo)).ForceId);
                Assert.Equal(host.OwnerNodeId, preset.OwnerNodeId);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13108</c> (W&amp;B §10.9 A3; Small_Boat_Raids SR-1) — ONE BOAT REQUEST CARRIES ITS MEN: a boat (its crew presets + three passenger seats) asked with a
        /// <c>CarriedLoad</c> of four men of squad 777 spawns the boat, its crew presets AND three men — each a seat preset of a FREE PASSENGER seat (3, 4, 5, in order), of the boat's side,
        /// subordinated to squad 777 (<c>InitialUnitSubordinateIntent</c>); the fourth has no seat and is not created; the load never reaches the boat; the type's crew is not
        /// subordinated. 🔴 Red-proof: the load not filled ⇒ three commands.
        /// </summary>
        [Fact]
        public void CE13108_ABoatRequest_CarriesItsMen_SeatedInItsFreePassengerSeats_AndSubordinatedToTheirSquad()
        {
            const long Boat = 9131L;
            var db = PresetTkb();
            var boat = new TkbTemplate("RHIB", Boat);
            boat.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CarrierDefDto { Seats =
            {
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver },
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, StartWith = PresetMan },
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station,
                    Accepts = Fdp.Toolkit.Tkb.Domain.MountKinds.Pintle, OperatedBy = 1, NeedsGunner = true, StartWith = PresetGun },
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Passenger },
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Passenger },
                new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Passenger },
            } });
            db.Register(boat);
            var repo   = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(Boat), DisType = ValidDisType,
                InitialComponents = new List<object>
                {
                    new EntityInfo { Name = "RHIB 1", ForceId = ForceId.Friend },
                    new Hrot.Common.EntityCreation.CarriedLoad(new[] { PresetMan, PresetMan, PresetMan, PresetMan }, 777),
                },
            });
            var (system, _, _) = BuildSystem(db, source);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            Assert.Equal(6, commands.Count);   // the boat, its gunner and gun, three of the four men
            var host = commands.Single(c => c.TkbType == Boat);
            Assert.DoesNotContain(host.InitialComponents!, c => c is Hrot.Common.EntityCreation.CarriedLoad);
            var men = commands.Where(c => c.InitialComponents!.Any(x => x is Hrot.Common.Serializers.InitialUnitSubordinateIntent)).ToList();
            Assert.Equal(3, men.Count);
            Assert.Equal(new byte[] { 3, 4, 5 }, men.Select(m => ((Fdp.Toolkit.Behavior.Components.PresetSeatIntent)m.InitialComponents!.Single(c => c is Fdp.Toolkit.Behavior.Components.PresetSeatIntent)).Seat).OrderBy(x => x).ToArray());
            foreach (var m in men)
            {
                Assert.Equal(PresetMan, (long)m.TkbType);
                Assert.Equal(777, ((Hrot.Common.Serializers.InitialUnitSubordinateIntent)m.InitialComponents!.Single(c => c is Hrot.Common.Serializers.InitialUnitSubordinateIntent)).CommanderNetworkId.Ref.NetworkId);
                Assert.Equal(ForceId.Friend, ((EntityInfo)m.InitialComponents!.Single(c => c is EntityInfo)).ForceId);
            }
            var crew = commands.Single(c => c.InitialComponents!.Any(x => x is Fdp.Toolkit.Behavior.Components.PresetSeatIntent p && p.Seat == 1));
            Assert.DoesNotContain(crew.InitialComponents!, c => c is Hrot.Common.Serializers.InitialUnitSubordinateIntent);   // the type's own crew belongs to no squad
        }

        /// <summary>
        /// ⭐⭐ WS-4 (W-I, the steer's rail) — a save / load adds NEITHER again: the loaded host's request carries the saved
        /// SeatPresetsFilled, so only the host is spawned (its saved M2 and gunner come back as their own entities, boarded by the saved
        /// passenger list). ✅ Red-proof: ToFill ignoring the mark ⇒ three commands ⇒ red.
        /// </summary>
        [Fact]
        public void WS4_ALoadedHost_AlreadyFilled_SpawnsNoPresetsAgain()
        {
            var repo   = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(PresetHost), DisType = ValidDisType,
                PreAllocatedNetworkId = 555,
                InitialComponents = new List<object> { new Fdp.Toolkit.Behavior.Components.SeatPresetsFilled { Filled = 1 } },
            });
            var (system, _, _) = BuildSystem(PresetTkb(), source);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            Assert.Single(((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>());
        }

        /// <summary>
        /// ⭐⭐ WS-4 (W-I) — SeatPresetSystem boards each preset into the seat its TYPE names (not the first free one of a role): the M2
        /// into the station, the rifleman into the gunner seat, once the host is there; then the intents are gone. A preset whose host has
        /// not arrived waits. ✅ Red-proof: boarding with TryEmbark (first free seat of the passenger role) ⇒ the rifleman finds no
        /// passenger seat ⇒ red.
        /// </summary>
        [Fact]
        public void WS4_SeatPresetSystem_BoardsEachPresetIntoItsSeat_OnceTheHostIsThere()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierStations>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.OpenPassengerCabin>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemParams>(); repo.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.WeaponSystemState>();
            var db = PresetTkb();
            var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
            var gun = repo.CreateEntity();
            new Fdp.Toolkit.Combat.WeaponSystemTkbTranslator().Inject(repo, gun, db.GetByType(PresetGun));
            repo.AddComponent(gun, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 700, Seat = 2 });
            var man = repo.CreateEntity();
            repo.AddComponent(man, new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = 700, Seat = 1 });
            var system = new Hrot.Common.EntityCreation.SeatPresetSystem(map);

            system.Execute(repo, 0f);   // the host is not here yet: both wait
            Assert.True(repo.HasComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>(gun));

            var host = repo.CreateEntity();
            new Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator().Inject(repo, host, db.GetByType(PresetHost));
            map.Register(700, host);
            system.Execute(repo, 0f);

            var list = repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(host);
            Assert.Equal((man, gun), (list.Passengers[1], list.Passengers[2]));
            Assert.False(repo.HasComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>(gun));
            Assert.False(repo.HasComponent<Fdp.Toolkit.Behavior.Components.PresetSeatIntent>(man));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-143</c> — <b>the default is <c>AllPeers</c>, so adoption changes NOTHING.</b>
        /// 📌 Both publish sites hardcoded <c>ReliableInitType.AllPeers</c>; the request now carries the
        /// axis. ⛔ If the default ever drifts, every existing caller silently changes its wire
        /// behaviour — this rail is what makes acceptance ⑥'s "byte-identical default" checkable here.
        /// </summary>
        [Fact]
        public void InitType_DefaultsToAllPeers_SoExistingCallersAreUnchanged()
        {
            var repo   = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(MakeValidRequest());          // ⭐ does NOT set InitType
            var (system, _, _) = BuildSystem(CreateTkb(), source);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            Assert.Single(commands);
            Assert.Equal(Fdp.Toolkit.Replication.ReliableInitType.AllPeers, commands[0].InitType);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-143</c> — <b>an explicit <c>None</c> REACHES the published command.</b>
        /// 📌 This is the capability the row exists for: an IG map drawing is a single-owner presentation
        /// entity, and waiting for every peer to ACK it is pointless latency and a stall risk when a peer
        /// is absent. ⛔ Without this rail the field could be added and silently ignored — the
        /// silent-default shape.
        /// </summary>
        [Fact]
        public void InitType_WhenTheRequestSaysNone_ThePublishedCommandSaysNone()
        {
            var repo   = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId          = Guid.NewGuid(),
                OwnerAppInstanceId = LocalNodeId,
                TkbType            = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType            = ValidDisType,
                InitType           = Fdp.Toolkit.Replication.ReliableInitType.None,
            });
            var (system, _, _) = BuildSystem(CreateTkb(), source);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            Assert.Single(commands);
            Assert.Equal(Fdp.Toolkit.Replication.ReliableInitType.None, commands[0].InitType);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-143</c> — <b>NEITHER publish site may hardcode the value again.</b>
        ///
        /// <para>📌 There are TWO sites: the root entity and each auto-spawned TKB child. The child site
        /// is not reachable from this fixture's single-template TKB, so a behavioural rail would cover
        /// only half the change. ⭐ This scan covers both, and it is the guard against the specific
        /// regression of someone re-introducing a literal during a merge.</para>
        ///
        /// <para>⚠ Comments are stripped first (<c>CE-156</c>): the doc comments above the two sites
        /// legitimately mention <c>AllPeers</c>, and a raw scan would redden on the prose explaining the
        /// fix.</para>
        /// </summary>
        [Fact]
        public void InitType_IsNotHardcodedAtEitherPublishSite()
        {
            var code = CompositionRootSource.StripComments(
                CompositionRootSource.ReadRepoSource(
                    "Hrot/Engine/Hrot.Common/Systems/CreateEntityRequestSystem.cs"));

            Assert.Equal(3,   // ⭐ WS-4 — the parent, the children, and the seat presets (W-I)
                System.Text.RegularExpressions.Regex.Matches(
                code, @"InitType\s*=\s*pending\.Request\.InitType").Count);
            Assert.DoesNotContain("InitType          = ReliableInitType.AllPeers", code);
        }

        // ── D2 — the throwaway flag (R-140) ─────────────────────────────────────────

        /// <summary>
        /// ⭐⭐ <c>D2</c> — <b>the default is <c>false</c>, so nothing existing becomes transient.</b>
        /// ⛔ If this default ever drifts, every scenario-load request silently starts producing entities
        /// the serializer skips — i.e. <b>saving a scenario would quietly lose entities</b>. That failure
        /// is invisible until someone reloads, which is exactly why it gets a rail.
        /// </summary>
        [Fact]
        public void IsTransient_DefaultsToFalse_SoExistingCallersAreUnchanged()
        {
            var repo   = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(MakeValidRequest());          // ⭐ does NOT set IsTransient
            var (system, _, _) = BuildSystem(CreateTkb(), source);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            Assert.Single(commands);
            Assert.False(commands[0].IsTransient);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>D2</c> — <b>an explicit <c>true</c> REACHES the published command.</b>
        /// 📌 The capability the flag exists for: a passive node's sketch must not reach a saved scenario
        /// (<c>R-140</c>). ⛔ Without this rail the field could be added and silently ignored — the
        /// silent-default shape, and the ninth instance of it in this programme.
        /// </summary>
        [Fact]
        public void IsTransient_WhenTheRequestSaysTrue_ThePublishedCommandSaysTrue()
        {
            var repo   = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId          = Guid.NewGuid(),
                OwnerAppInstanceId = LocalNodeId,
                TkbType            = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType            = ValidDisType,
                IsTransient        = true,
            });
            var (system, _, _) = BuildSystem(CreateTkb(), source);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            Assert.Single(commands);
            Assert.True(commands[0].IsTransient);
        }

        /// <summary>
        /// ⭐⭐ <c>D2</c> — <b>NEITHER publish site may drop the flag.</b>
        ///
        /// <para>📌 Same two-site problem <c>CE-143</c> has: the root entity and each auto-spawned TKB
        /// child. ⭐ The child site is unreachable from this fixture's single-template TKB, so a
        /// behavioural rail covers only half. ⚠ And the child half MATTERS — a sketch's children are part
        /// of the same sketch, so a template with <c>N</c> children would otherwise save <c>N</c>
        /// orphans.</para>
        /// </summary>
        [Fact]
        public void IsTransient_IsForwardedAtBothPublishSites()
        {
            var code = CompositionRootSource.StripComments(
                CompositionRootSource.ReadRepoSource(
                    "Hrot/Engine/Hrot.Common/Systems/CreateEntityRequestSystem.cs"));

            Assert.Equal(3,   // ⭐ WS-4 — the parent, the children, and the seat presets (W-I)
                System.Text.RegularExpressions.Regex.Matches(
                code, @"IsTransient\s*=\s*pending\.Request\.IsTransient").Count);
        }

        /// <summary>⭐ <c>CE-515</c> ③ — the request's reliable-init timeout (<c>CE-292</c>) REACHES the spawn order: the
        /// debug API's <c>POST /entities/spawn</c> now goes through the pack and must keep its <c>reliableTimeoutSeconds</c>
        /// knob. ⛔ Added and silently ignored would be the silent-default shape.</summary>
        [Fact]
        public void ReliableInitTimeout_WhenTheRequestCarriesOne_ThePublishedCommandCarriesIt()
        {
            var repo   = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId           = Guid.NewGuid(),
                OwnerAppInstanceId  = LocalNodeId,
                TkbType             = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType             = ValidDisType,
                InitType            = Fdp.Toolkit.Replication.ReliableInitType.AllPeers,
                ReliableInitTimeout = TimeSpan.FromSeconds(7),
            });
            var (system, _, _) = BuildSystem(CreateTkb(), source);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            Assert.Single(commands);
            Assert.Equal(TimeSpan.FromSeconds(7), commands[0].ReliableInitTimeout);
        }

        /// <summary><c>CE-515</c> ③ — both publish sites (the root and each TKB child) carry the timeout, as they carry
        /// <c>InitType</c>.</summary>
        [Fact]
        public void ReliableInitTimeout_IsForwardedAtBothPublishSites()
        {
            var code = CompositionRootSource.StripComments(
                CompositionRootSource.ReadRepoSource(
                    "Hrot/Engine/Hrot.Common/Systems/CreateEntityRequestSystem.cs"));

            Assert.Equal(3,   // ⭐ WS-4 — the parent, the children, and the seat presets (W-I)
                System.Text.RegularExpressions.Regex.Matches(
                code, @"ReliableInitTimeout\s*=\s*pending\.Request\.ReliableInitTimeout").Count);
        }

        /// <summary>⭐ <c>CE-1017</c> S2 — the request's birth-height request REACHES the spawn order (resolved by
        /// <c>NetworkSpawningSystem</c>); absent stays absent. 📄 docs/DESIGN_Add_Entity_Picker.md §2e.</summary>
        /// <summary>
        /// ⭐ <c>CE-2139</c> (C3, rule K2) — a scenario saved before C3 stores a unit as <c>1.1.225</c> (a land platform). A
        /// COMPOSITE therefore always spawns with its TEMPLATE's DIS type; any other type keeps what its request carries.
        /// </summary>
        [Fact]
        public void CE2139_AComposite_SpawnsWithItsTemplatesDisType_NotTheRequests()
        {
            const long unitType = 43L;
            var unitDis = Hrot.Core.Tkb.UnitDis.Land(Hrot.Core.Tkb.UnitArm.Armor, Hrot.Core.Tkb.UnitEchelon.Platoon, 225);
            var tkb = CreateTkb();
            var unit = new TkbTemplate("Platoon", unitType) { DisType = unitDis };
            unit.AddDescriptor(new Hrot.Map.Definitions.Tkb.TkbCompositionDef { Echelon = "Platoon" });
            tkb.Register(unit);

            var stale = new DISEntityType { Kind = 1, Domain = 1, Country = 225 }.Value;   // what a pre-C3 save holds
            var repo = CreateWorld();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(unitType), DisType = stale,
            });
            source.Enqueue(MakeValidRequest());
            var (system, _, _) = BuildSystem(tkb, source);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            Assert.Equal(unitDis.Value, commands.Single(c => c.TkbType == unitType).DisType);
            Assert.Equal(ValidDisType, commands.Single(c => c.TkbType == ValidTkbType).DisType);   // a non-composite: unchanged
        }

        [Fact]
        public void CE1017_SpawnHeight_WhenTheRequestCarriesOne_ThePublishedCommandCarriesIt()
        {
            var repo   = CreateWorld();
            var source = new StubRequestSource();
            var height = new Fdp.Toolkit.NetworkSpawning.SpawnHeight(Fdp.Toolkit.NetworkSpawning.SpawnHeightMode.OnLevel, 2);
            source.Enqueue(new EntityCreationRequest
            {
                RequestId          = Guid.NewGuid(),
                OwnerAppInstanceId = LocalNodeId,
                TkbType            = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType            = ValidDisType,
                SpawnHeight        = height,
            });
            source.Enqueue(MakeValidRequest());
            var (system, _, _) = BuildSystem(CreateTkb(), source);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            Assert.Equal(2, commands.Count);
            Assert.Equal(height, commands[0].SpawnHeight);
            Assert.Null(commands[1].SpawnHeight);
        }

        /// <summary><c>CE-1017</c> S2 — both publish sites (the root and each TKB child) carry it, so children resolve the
        /// same level at their own x,y.</summary>
        [Fact]
        public void CE1017_SpawnHeight_IsForwardedAtBothPublishSites()
        {
            var code = CompositionRootSource.StripComments(
                CompositionRootSource.ReadRepoSource(
                    "Hrot/Engine/Hrot.Common/Systems/CreateEntityRequestSystem.cs"));

            Assert.Equal(3,   // ⭐ WS-4 — the parent, the children, and the seat presets (W-I)
                System.Text.RegularExpressions.Regex.Matches(
                code, @"SpawnHeight\s*=\s*(heightGiven\s*\?\s*null\s*:\s*)?pending\.Request\.SpawnHeight").Count);   // ⭐ CE-6604 — a man in a trench bay is born at the boards' height as given
        }

        [Fact]
        public void ProcessRequest_ValidTkbType_PublishesSpawnEntityCommand()
        {
            // Arrange
            var repo    = CreateWorld();
            var tkb     = CreateTkb();
            var source  = new StubRequestSource();
            var request = MakeValidRequest();
            source.Enqueue(request);

            var (system, _, _) = BuildSystem(tkb, source);

            // Act
            system.Execute(repo, 0f);

            // Assert: SpawnEntityCommand must be in the write buffer â€” swap to make it visible
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            Assert.Single(commands);
            var cmd = commands[0];
            Assert.Equal(ValidTkbType,  cmd.TkbType);
            Assert.Equal(ValidDisType,  cmd.DisType);
            Assert.Equal(LocalNodeId,   cmd.OwnerNodeId);
            Assert.Equal(request.RequestId, cmd.RequestId);
        }

        [Fact]
        public void ProcessRequest_UnknownTkbType_SendsErrorAck()
        {
            // Arrange
            var repo    = CreateWorld();
            var tkb     = CreateTkb();        // only ValidTkbType is registered
            var source  = new StubRequestSource();
            var request = MakeValidRequest(tkbType: 9999L);  // unknown type
            source.Enqueue(request);

            var (system, ackSink, _) = BuildSystem(tkb, source);

            // Act
            system.Execute(repo, 0f);

            // Assert: error ACK sent, no SpawnEntityCommand published
            Assert.Single(ackSink.WrittenAcks);
            Assert.Equal((int)EntityOperationStatus.UnknownDescriptorType, ackSink.WrittenAcks[0].StatusCode);
            Assert.Equal(request.RequestId, ackSink.WrittenAcks[0].RequestId);

            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            Assert.Empty(commands);
        }

        [Fact]
        public void ProcessRequest_AllocatesNewNetworkId()
        {
            // Arrange
            var repo    = CreateWorld();
            var tkb     = CreateTkb();
            var source  = new StubRequestSource();
            source.Enqueue(MakeValidRequest());

            var (system, ackSink, idAlloc) = BuildSystem(tkb, source);

            // Act
            system.Execute(repo, 0f);

            // Assert: allocator was called and Phase-1 InProgress ACK carries the allocated ID
            Assert.Equal(100L, idAlloc.LastAllocatedId);
            Assert.Single(ackSink.WrittenAcks);
            Assert.Equal(100, ackSink.WrittenAcks[0].EntityId);
            Assert.Equal((int)EntityOperationStatus.InProgress, ackSink.WrittenAcks[0].StatusCode);
        }

        // â”€â”€ GC04: Time-slicing â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        [Fact]
        public void TimeSlicing_OnThousandRequests_DispatchesExactlyMaxPerTickOnFirstFrame()
        {
            // Arrange â€” enqueue 1000 valid requests.
            const int TotalRequests = 1000;
            var repo   = CreateWorld();
            var tkb    = CreateTkb();
            var source = new StubRequestSource();
            for (int i = 0; i < TotalRequests; i++)
                source.Enqueue(MakeValidRequest());

            var (system, _, _) = BuildSystem(tkb, source);

            // Act â€” single tick.
            system.Execute(repo, 0f);

            // Assert: exactly MaxRequestsPerTick commands published this tick.
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            Assert.Equal(CreateEntityRequestSystem.MaxRequestsPerTick, commands.Count);

            // Assert: remaining requests are still in the queue.
            int expectedRemaining = TotalRequests - CreateEntityRequestSystem.MaxRequestsPerTick;
            Assert.Equal(expectedRemaining, system.PendingQueueCount);
        }

        [Fact]
        public void TimeSlicing_OnThousandRequests_AcksAllSentOnFirstFrame()
        {
            // Arrange â€” enqueue 1000 valid requests.
            const int TotalRequests = 1000;
            var repo   = CreateWorld();
            var tkb    = CreateTkb();
            var source = new StubRequestSource();
            for (int i = 0; i < TotalRequests; i++)
                source.Enqueue(MakeValidRequest());

            var idAlloc = new StubIdAllocator(startId: 1);
            var ackSink = new StubAckSink();
            var system  = new CreateEntityRequestSystem(
                source, ackSink, tkb, idAlloc, LocalNodeId,
                jsonAttributeCompiler: null);

            // Act â€” single tick.
            system.Execute(repo, 0f);

            // Assert: all 1000 Phase-1 InProgress ACKs sent synchronously, even though
            // only MaxRequestsPerTick SpawnEntityCommands were dispatched this frame.
            Assert.Equal(TotalRequests, ackSink.WrittenAcks.Count);

            // Every Phase-1 ACK must be InProgress.
            foreach (var ack in ackSink.WrittenAcks)
                Assert.Equal((int)EntityOperationStatus.InProgress, ack.StatusCode);
        }

        [Fact]
        public void TimeSlicing_SecondFrame_ProcessesRemainingRequests()
        {            // Arrange â€” enqueue exactly MaxRequestsPerTick + 1 requests.
            int totalRequests = CreateEntityRequestSystem.MaxRequestsPerTick + 1;
            var repo   = CreateWorld();
            var tkb    = CreateTkb();
            var source = new StubRequestSource();
            for (int i = 0; i < totalRequests; i++)
                source.Enqueue(MakeValidRequest());

            var (system, _, _) = BuildSystem(tkb, source);

            // Act â€” first tick: should dispatch MaxRequestsPerTick, leave 1 in queue.
            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var firstFrameCmds = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            // Capture count *before* a second swap clears the backing buffer.
            int firstFrameCount = firstFrameCmds.Count;

            // Act â€” second tick: source is empty, queue has 1 item.
            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var secondFrameCmds = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            // Assert
            Assert.Equal(CreateEntityRequestSystem.MaxRequestsPerTick, firstFrameCount);
            Assert.Single(secondFrameCmds);
            Assert.Equal(0, system.PendingQueueCount);
        }

        // â”€â”€ ATTR-JSON: JSON attribute path â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        private static EntityRepository CreateWorldWithPlayerEntityData()
        {
            var repo = CreateWorld();
            repo.RegisterComponent<EntityInfo>();
            return repo;
        }

        /// <summary>
        /// When <c>InitialAttributesJson</c> contains a Name patch the entity spawns
        /// with the correct name via the JSON compiler path.
        /// </summary>
        [Fact]
        public void ProcessRequest_Json_PatchesName()
        {
            // Arrange
            var repo   = CreateWorldWithPlayerEntityData();
            var tkb    = CreateTkb();
            var source = new StubRequestSource();
            var request = new EntityCreationRequest
            {
                RequestId          = Guid.NewGuid(),
                OwnerAppInstanceId = LocalNodeId,
                TkbType            = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType            = ValidDisType,
                InitialAttributesJson = "{\"Name\":\"Delta\"}",
            };
            source.Enqueue(request);

            var jsonCompiler = AttributeCompilerFactory.Build();
            var idAlloc      = new StubIdAllocator(startId: 100);
            var ackSink      = new StubAckSink();
            var system       = new CreateEntityRequestSystem(
                source, ackSink, tkb, idAlloc, LocalNodeId,
                jsonAttributeCompiler: jsonCompiler);

            // Act
            system.Execute(repo, 0f);

            // Assert: SpawnEntityCommand carries EntityInfo with Name = "Delta".
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            Assert.Single(commands);

            var initialComponents = commands[0].InitialComponents;
            Assert.NotNull(initialComponents);
            var entityData = Assert.Single(initialComponents!.OfType<EntityInfo>());
            Assert.Equal("Delta", entityData.Name.ToString());
        }

        // â”€â”€ BD1-P7T1: Delegate caching â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        /// <summary>
        /// BD1-P7T1 SC1: The delegate passed to <c>ProcessRequests</c> must be the same
        /// cached instance on every <c>Execute</c> call â€” ReferenceEquals must return
        /// <c>true</c> across two separate Execute invocations.
        /// </summary>
        [Fact]
        public void ProcessRequests_UsesPreCachedDelegate()
        {
            var repo   = CreateWorld();
            var tkb    = CreateTkb();
            var source = new CapturingRequestSource();
            var ackSink = new StubAckSink();
            var idAlloc = new StubIdAllocator(startId: 100);

            var system = new CreateEntityRequestSystem(
                source, ackSink, tkb, idAlloc, LocalNodeId,
                jsonAttributeCompiler: null);

            // Execute twice so the source can capture the delegate both times.
            system.Execute(repo, 0f);
            system.Execute(repo, 0f);

            Assert.Equal(2, source.CapturedDelegates.Count);
            Assert.True(
                ReferenceEquals(source.CapturedDelegates[0], source.CapturedDelegates[1]),
                "The delegate passed to ProcessRequests must be the same cached instance on every Execute call.");
        }

        /// <summary>
        /// BD1-P7T1 SC2: Refactored path must preserve existing behaviour â€”
        /// a valid request still produces a SpawnEntityCommand and an ACK.
        /// </summary>
        [Fact]
        public void ProcessRequests_DelegateCache_BehaviourRegression()
        {
            var repo    = CreateWorld();
            var tkb     = CreateTkb();
            var source  = new StubRequestSource();
            source.Enqueue(MakeValidRequest());

            var (system, ackSink, _) = BuildSystem(tkb, source);
            system.Execute(repo, 0f);

            // ACK sent (Phase-1 InProgress â€” Phase-2 is dispatched by NedRequestFinalizationSystem).
            Assert.Single(ackSink.WrittenAcks);
            Assert.Equal((int)EntityOperationStatus.InProgress, ackSink.WrittenAcks[0].StatusCode);

            // SpawnEntityCommand produced.
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            Assert.Single(commands);
        }

        [Fact]
        public void ProcessRequest_DefaultProcessor_PublishesDeferredTakeOwnershipForNavigationStatus()
        {
            var repo    = CreateWorld();
            var tkb     = CreateTkb();
            var source  = new StubRequestSource();
            source.Enqueue(MakeValidRequest());

            var ackSink = new StubAckSink();
            var idAlloc = new StubIdAllocator(startId: 100);
            var ownershipStrategy = new StubOwnershipStrategy();
            ownershipStrategy.AddGrant(DescriptorTypeOrdinals.WorldPos, 11);
            ownershipStrategy.AddGrant(DescriptorTypeOrdinals.NavigationStatus, 11);

            var system = new CreateEntityRequestSystem(
                source, ackSink, tkb, idAlloc, LocalNodeId,
                jsonAttributeCompiler: null,
                finalizationSystem: null,
                isDefaultProcessor: true,
                ownershipStrategy: ownershipStrategy);

            system.Execute(repo, 0f);

            repo.Bus.SwapBuffers();
            var dtoCommands = ((ISimulationView)repo).ReadManagedEvents<DeferredTakeOwnershipCommand>();

            Assert.Single(dtoCommands);
            Assert.Contains(dtoCommands[0].Grants, g => g.DescriptorTypeId == DescriptorTypeOrdinals.WorldPos && g.NodeId == 11);
            Assert.Contains(dtoCommands[0].Grants, g => g.DescriptorTypeId == DescriptorTypeOrdinals.NavigationStatus && g.NodeId == 11);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-271</c> — <b>a NON-ARBITER local owner distributes its non-role components via
        /// the auto-takeover grant, exactly as the arbiter does.</b>
        ///
        /// <para>🔒 <c>R-138</c> (canon): <i>"THE SYSTEM IS FULLY DISTRIBUTED: EVERY ECS NODE CAN CREATE
        /// ENTITIES … a node that originates its own entity … authority moves at runtime over the
        /// <c>OwnershipUpdate</c> topic, with the previous owner symmetrically yielding."</i> A request
        /// TARGETED AT THIS NODE (<c>OwnerAppInstanceId == LocalNodeId</c>) is serviced locally and this
        /// node OWNS the entity — so it must hand off the components its role does not cover, the same
        /// birth-critical handoff the design names (<c>DESIGN_Role_Affinity_Ownership.md</c> §3.1).</para>
        ///
        /// <para>⛔ <b>The defect this rail reproduces:</b> grant publication was gated on
        /// <c>isDefaultProcessor</c> — the broadcast TIEBREAKER for <c>Owner == 0</c> requests, NOT an
        /// authority gate (<c>Q65</c> §4). That is the pre-auto-takeover <i>"the arbiter is the sole
        /// owner"</i> assumption, valid only before <c>DeferredTakeOwnership</c> existed. A non-arbiter
        /// creator (e.g. IG under <c>R-138</c>) therefore kept every component and handed off nothing, so
        /// a Muscle could never take <c>dtWorldPos</c> and the entity was frozen from the cluster's view.</para>
        ///
        /// <para>⚠ It is impossible for two nodes to publish grants for one entity: exactly one node
        /// services a given creation (the level-1 routing guard, <c>IsHandledLocally</c>), and that node
        /// is the one publishing here. So un-gating cannot double-grant.</para>
        /// </summary>
        [Fact]
        public void ProcessRequest_NonArbiterLocalOwner_PublishesDeferredTakeOwnership()
        {
            var repo    = CreateWorld();
            var tkb     = CreateTkb();
            var source  = new StubRequestSource();
            source.Enqueue(MakeValidRequest());   // OwnerAppInstanceId == LocalNodeId ⇒ handled locally, this node owns it

            var ackSink = new StubAckSink();
            var idAlloc = new StubIdAllocator(startId: 100);
            var ownershipStrategy = new StubOwnershipStrategy();
            ownershipStrategy.AddGrant(DescriptorTypeOrdinals.WorldPos, 11);
            ownershipStrategy.AddGrant(DescriptorTypeOrdinals.NavigationStatus, 11);

            var system = new CreateEntityRequestSystem(
                source, ackSink, tkb, idAlloc, LocalNodeId,
                jsonAttributeCompiler: null,
                finalizationSystem: null,
                isDefaultProcessor: false,          // ⛔ NOT the arbiter — a plain local creating owner
                ownershipStrategy: ownershipStrategy);

            system.Execute(repo, 0f);

            repo.Bus.SwapBuffers();
            var dtoCommands = ((ISimulationView)repo).ReadManagedEvents<DeferredTakeOwnershipCommand>();

            Assert.Single(dtoCommands);
            Assert.Contains(dtoCommands[0].Grants, g => g.DescriptorTypeId == DescriptorTypeOrdinals.WorldPos && g.NodeId == 11);
            Assert.Contains(dtoCommands[0].Grants, g => g.DescriptorTypeId == DescriptorTypeOrdinals.NavigationStatus && g.NodeId == 11);
        }

        // -- C013: PreAllocatedNetworkId and ChildComponentOverrides ──────────────────────────

        private static TkbDatabase CreateTkbWithChild(int childInstanceId = 2, long childTkbType = 43L)
        {
            var db     = new TkbDatabase();
            var parent = new TkbTemplate("TestParent", ValidTkbType);
            parent.ChildBlueprints.Add(new ChildBlueprintDefinition(childInstanceId, (Fdp.Core.TkbTypeId)(childTkbType)));
            db.Register(parent);
            db.Register(new TkbTemplate("TestChild", childTkbType));
            return db;
        }

        /// <summary>C013 SC1: Normal request (PreAllocatedNetworkId == 0) still calls AllocateId().</summary>
        [Fact]
        public void C013_NormalRequest_AllocateIdCalled()
        {
            var repo   = CreateWorld();
            var tkb    = CreateTkb();
            var source = new StubRequestSource();
            source.Enqueue(MakeValidRequest());

            var idAlloc = new StubIdAllocator(startId: 100);
            var ackSink = new StubAckSink();
            var system  = new CreateEntityRequestSystem(source, ackSink, tkb, idAlloc, LocalNodeId);

            system.Execute(repo, 0f);

            // AllocateId() was called and returned 100.
            Assert.Equal(100L, idAlloc.LastAllocatedId);

            // ACK carries the allocated ID.
            Assert.Single(ackSink.WrittenAcks);
            Assert.Equal(100, ackSink.WrittenAcks[0].EntityId);

            // SpawnEntityCommand uses the allocated network ID.
            repo.Bus.SwapBuffers();
            var cmds = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            Assert.Single(cmds);
            Assert.Equal(100L, cmds[0].NetworkId);
        }

        /// <summary>C013 SC2: Pre-allocated ID bypasses AllocateId().</summary>
        [Fact]
        public void C013_PreAllocatedNetworkId_BypassesAllocator()
        {
            var repo   = CreateWorld();
            var tkb    = CreateTkb();
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId          = Guid.NewGuid(),
                OwnerAppInstanceId = LocalNodeId,
                TkbType            = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType            = ValidDisType,
                PreAllocatedNetworkId = 5555,
            });

            var idAlloc = new StubIdAllocator(startId: 999);
            var ackSink = new StubAckSink();
            var system  = new CreateEntityRequestSystem(source, ackSink, tkb, idAlloc, LocalNodeId);

            system.Execute(repo, 0f);

            // AllocateId() must NOT have been called (LastAllocatedId stays at 0).
            Assert.Equal(0L, idAlloc.LastAllocatedId);

            // ACK carries the pre-allocated ID.
            Assert.Single(ackSink.WrittenAcks);
            Assert.Equal(5555, ackSink.WrittenAcks[0].EntityId);

            // SpawnEntityCommand uses the pre-allocated network ID.
            repo.Bus.SwapBuffers();
            var cmds = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            Assert.Single(cmds);
            Assert.Equal(5555L, cmds[0].NetworkId);
        }

        /// <summary>C013 SC3: Child uses pre-allocated ID and override components merged.</summary>
        [Fact]
        public void C013_ChildOverride_UsesPreAllocatedIdAndMergesComponents()
        {
            var repo   = CreateWorld();
            var tkb    = CreateTkbWithChild(childInstanceId: 2);
            var source = new StubRequestSource();
            var overrideComp = new SimTransform { Position = new System.Numerics.Vector3(1.0f, 2.0f, 0f) };
            source.Enqueue(new EntityCreationRequest
            {
                RequestId          = Guid.NewGuid(),
                OwnerAppInstanceId = LocalNodeId,
                TkbType            = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType            = ValidDisType,
                ChildComponentOverrides = new Dictionary<int, (int PreAllocatedId, IReadOnlyList<object> Components)>
                {
                    { 2, (9001, new List<object> { overrideComp }) },
                },
            });

            var idAlloc = new StubIdAllocator(startId: 100);
            var ackSink = new StubAckSink();
            var system  = new CreateEntityRequestSystem(source, ackSink, tkb, idAlloc, LocalNodeId);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            var cmds = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            // 1 parent + 1 child
            Assert.Equal(2, cmds.Count);

            var childCmd = cmds.FirstOrDefault(c => c.NetworkId == 9001L);
            Assert.Equal(9001L, childCmd.NetworkId);
            Assert.NotNull(childCmd.InitialComponents);
            Assert.Contains(childCmd.InitialComponents!, c => c is SimTransform);

            // AllocateId() called only once (for the parent at 100); NOT called for the child.
            Assert.Equal(100L, idAlloc.LastAllocatedId);
        }

        /// <summary>C013 SC4: PreAllocatedId == 0 in override entry falls through to AllocateId().</summary>
        [Fact]
        public void C013_ChildOverride_ZeroPreAllocatedId_FallsBackToAllocator()
        {
            var repo   = CreateWorld();
            var tkb    = CreateTkbWithChild(childInstanceId: 2);
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId          = Guid.NewGuid(),
                OwnerAppInstanceId = LocalNodeId,
                TkbType            = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType            = ValidDisType,
                PreAllocatedNetworkId = 5555,   // parent pre-allocated — avoids parent alloc
                ChildComponentOverrides = new Dictionary<int, (int PreAllocatedId, IReadOnlyList<object> Components)>
                {
                    { 2, (0, new List<object>()) },   // 0 means "fall through"
                },
            });

            var idAlloc = new StubIdAllocator(startId: 100);
            var ackSink = new StubAckSink();
            var system  = new CreateEntityRequestSystem(source, ackSink, tkb, idAlloc, LocalNodeId);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            var cmds = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            Assert.Equal(2, cmds.Count);

            // AllocateId() called exactly once — for the child (parent was pre-allocated).
            Assert.Equal(100L, idAlloc.LastAllocatedId);
            var childCmd = cmds.First(c => c.NetworkId != 5555L);
            Assert.Equal(100L, childCmd.NetworkId);
        }

        /// <summary>C013 SC5: Null ChildComponentOverrides — AllocateId() called for each child.</summary>
        [Fact]
        public void C013_NullChildComponentOverrides_AllocatorCalledPerChild()
        {
            var repo = CreateWorld();
            var db   = new TkbDatabase();
            var parent = new TkbTemplate("TestParent2", ValidTkbType);
            parent.ChildBlueprints.Add(new ChildBlueprintDefinition(1, (Fdp.Core.TkbTypeId)(43L)));
            parent.ChildBlueprints.Add(new ChildBlueprintDefinition(2, (Fdp.Core.TkbTypeId)(44L)));
            db.Register(parent);
            db.Register(new TkbTemplate("Child1", 43L));
            db.Register(new TkbTemplate("Child2", 44L));

            var source = new StubRequestSource();
            // ChildComponentOverrides is null (default)
            source.Enqueue(new EntityCreationRequest
            {
                RequestId          = Guid.NewGuid(),
                OwnerAppInstanceId = LocalNodeId,
                TkbType            = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType            = ValidDisType,
            });

            var idAlloc = new StubIdAllocator(startId: 100);
            var ackSink = new StubAckSink();
            var system  = new CreateEntityRequestSystem(source, ackSink, db, idAlloc, LocalNodeId);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            var cmds = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            // 1 parent + 2 children
            Assert.Equal(3, cmds.Count);

            // AllocateId() called for parent (100) and both children (101, 102).
            // LastAllocatedId will be 102 (the last call).
            Assert.Equal(102L, idAlloc.LastAllocatedId);
        }

        /// <summary>
        /// C013 SC6: When a scenario-load request (⭐ CE-3324: <c>IsScenarioLoad</c>, no longer inferred from the id) has a
        /// ChildComponentOverrides dict that does NOT contain an entry for a child's InstanceId,
        /// that child is intentionally SKIPPED (ORBAT-dedup path — subordinate was extracted as a
        /// root entity). Only the parent SpawnEntityCommand is published; AllocateId() is not called.
        /// </summary>
        // Production intentionally skips children with no override entry on scenario load
        // (CreateEntityRequestSystem: "Prevent duplicate ORBAT entities on scenario load" — the
        // subordinate was extracted as a root entity). Architect-confirmed 2026-07-12 (DECISIONS D-14).
        [Fact]
        public void C013_ChildOverride_KeyAbsent_ChildSkipped_OnScenarioLoad()
        {
            var repo   = CreateWorld();
            var tkb    = CreateTkbWithChild(childInstanceId: 2);
            var source = new StubRequestSource();
            // Override has key 99 — not matching child InstanceId 2
            source.Enqueue(new EntityCreationRequest
            {
                RequestId          = Guid.NewGuid(),
                OwnerAppInstanceId = LocalNodeId,
                TkbType            = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType            = ValidDisType,
                PreAllocatedNetworkId = 5555,
                IsScenarioLoad        = true,   // ⭐ CE-3324 — what StagingEntityExtractor says
                ChildComponentOverrides = new Dictionary<int, (int PreAllocatedId, IReadOnlyList<object> Components)>
                {
                    { 99, (9999, new List<object>()) },  // no entry for InstanceId 2
                },
            });

            var idAlloc = new StubIdAllocator(startId: 100);
            var ackSink = new StubAckSink();
            var system  = new CreateEntityRequestSystem(source, ackSink, tkb, idAlloc, LocalNodeId);

            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            var cmds = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();

            // On scenario load, a child with no override entry
            // is SKIPPED — only the parent is spawned. AllocateId() is not called.
            Assert.Single(cmds);
            Assert.Equal(5555L, cmds[0].NetworkId);
            Assert.Equal(0L, idAlloc.LastAllocatedId);
        }

        /// <summary>
        /// ⭐ CE-3324 — a RUNTIME request that fixes its own id (a traffic conversion, terrain objects, a test hook — and since CE-4024
        /// that id crosses the wire) is NOT a scenario load: the template's children are spawned as on any request. ⛔ It used to be
        /// read as one (<c>PreAllocatedNetworkId != 0</c>) and the children were silently skipped.
        /// </summary>
        [Fact]
        public void CE3324_ARuntimeRequestWithAFixedId_StillGetsItsChildren()
        {
            var repo   = CreateWorld();
            var tkb    = CreateTkbWithChild(childInstanceId: 2);
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId             = Guid.NewGuid(),
                OwnerAppInstanceId    = LocalNodeId,
                TkbType               = (Fdp.Core.TkbTypeId)(ValidTkbType),
                DisType               = ValidDisType,
                PreAllocatedNetworkId = 5555,   // fixed by its author — and nothing says "scenario load"
            });

            var idAlloc = new StubIdAllocator(startId: 100);
            var system  = new CreateEntityRequestSystem(source, new StubAckSink(), tkb, idAlloc, LocalNodeId);
            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();

            var cmds = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>();
            Assert.Equal(2, cmds.Count);                                   // the parent AND its child
            Assert.Contains(cmds, c => c.NetworkId == 5555L);
            Assert.Contains(cmds, c => c.NetworkId == 100L);               // the child's id from the allocator
        }

        // ── ⭐⭐ CE-4953 (DESIGN_Add_Entity_Picker §2k) — a composite placed WITH ITS MEN ───────────────────────────────────────────────

        private static List<SpawnEntityCommand> PlaceUnit(long unitType, bool withMembers, bool isScenarioLoad, float headingDeg, out int unitId, string name = "Squad 1",
            Fdp.Toolkit.Terrain.TerrainWorld? terrain = null, Fdp.Toolkit.NetworkSpawning.SpawnHeight? spawnHeight = null)
        {
            var tkb    = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            var repo   = CreateWorld();
            if (terrain != null) repo.SetSingletonManaged(terrain);   // ⭐ CE-6604 — the world the men are spawned on holds the terrain
            var source = new StubRequestSource();
            source.Enqueue(new EntityCreationRequest
            {
                RequestId = Guid.NewGuid(), OwnerAppInstanceId = LocalNodeId, TkbType = (Fdp.Core.TkbTypeId)(unitType), DisType = ValidDisType,
                WithMembers = withMembers, IsScenarioLoad = isScenarioLoad, SpawnHeight = spawnHeight,
                InitialComponents = new List<object>
                {
                    new EntityInfo { Name = name, ForceId = ForceId.Friend },
                    new SimTransform { Position = new WorldPoint(100f, 200f, 0f), Rotation = WorldRotation.FromHeadingDeg(headingDeg) },
                },
            });
            var (system, _, idAlloc) = BuildSystem(tkb, source);
            system.Execute(repo, 0f);
            repo.Bus.SwapBuffers();
            var commands = ((ISimulationView)repo).ReadManagedEvents<SpawnEntityCommand>().ToList();
            unitId = 100;
            return commands;
        }

        private static T Intent<T>(SpawnEntityCommand c) => (T)c.InitialComponents!.Single(i => i is T);

        /// <summary>
        /// CE-4953: a squad placed WITH ITS MEN spawns the squad + 9 men (the leader and two fire teams of four), each attached to the squad (network id) with his role and fire team, named per K-4 and laid out per K-3
        /// (here heading east: ahead = +X world, left = +Y). ✅ Red-proof: drop the <c>WithMembers</c> gate ⇒ the next two rails (no flag / scenario load) go red.
        /// </summary>
        [Fact]
        public void CE4953_ASquadWithItsMen_SpawnsNineMenAttachedWithRoleTeamNameAndPlace()
        {
            var commands = PlaceUnit(Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad, withMembers: true, isScenarioLoad: false, headingDeg: 90f, out int unitId);
            Assert.Equal(10, commands.Count);                                   // the squad + 9 men (K-2's list is 1 + 2 × 4 — see §2k.1)
            Assert.Equal(unitId, commands[0].NetworkId);
            var men = commands.Skip(1).ToList();

            var expected = new (long Type, Fdp.Core.CommandHierarchy.TacticalDesignation D, Fdp.Core.CommandHierarchy.FireTeam T, string Name, float X, float Y)[]
            {
                (Hrot.Map.Common.TkbEntityTypes.Infantry_Officer,            Fdp.Core.CommandHierarchy.TacticalDesignation.SquadLeader,       Fdp.Core.CommandHierarchy.FireTeam.None, "Squad 1 Leader",                   102f, 200f),
                (Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman,           Fdp.Core.CommandHierarchy.TacticalDesignation.TeamLeader,        Fdp.Core.CommandHierarchy.FireTeam.A,    "Squad 1 A Team Leader",            100f, 203f),
                (Hrot.Map.Common.TkbEntityTypes.Infantry_AutomaticRifleman,  Fdp.Core.CommandHierarchy.TacticalDesignation.AutomaticRifleman, Fdp.Core.CommandHierarchy.FireTeam.A,    "Squad 1 A Automatic Rifleman",     97f, 203f),
                (Hrot.Map.Common.TkbEntityTypes.Infantry_Grenadier,          Fdp.Core.CommandHierarchy.TacticalDesignation.Grenadier,         Fdp.Core.CommandHierarchy.FireTeam.A,    "Squad 1 A Grenadier",              94f, 203f),
                (Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman,           Fdp.Core.CommandHierarchy.TacticalDesignation.Wingman,           Fdp.Core.CommandHierarchy.FireTeam.A,    "Squad 1 A Rifleman",               91f, 203f),
                (Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman,           Fdp.Core.CommandHierarchy.TacticalDesignation.TeamLeader,        Fdp.Core.CommandHierarchy.FireTeam.B,    "Squad 1 B Team Leader",            100f, 197f),
                (Hrot.Map.Common.TkbEntityTypes.Infantry_AutomaticRifleman,  Fdp.Core.CommandHierarchy.TacticalDesignation.AutomaticRifleman, Fdp.Core.CommandHierarchy.FireTeam.B,    "Squad 1 B Automatic Rifleman",     97f, 197f),
                (Hrot.Map.Common.TkbEntityTypes.Infantry_Grenadier,          Fdp.Core.CommandHierarchy.TacticalDesignation.Grenadier,         Fdp.Core.CommandHierarchy.FireTeam.B,    "Squad 1 B Grenadier",              94f, 197f),
                (Hrot.Map.Common.TkbEntityTypes.Infantry_Rifleman,           Fdp.Core.CommandHierarchy.TacticalDesignation.Wingman,           Fdp.Core.CommandHierarchy.FireTeam.B,    "Squad 1 B Rifleman",               91f, 197f),
            };
            Assert.Equal(expected.Length, men.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                var m = men[i]; var e = expected[i];
                Assert.Equal(e.Type, (long)m.TkbType);
                var intent = Intent<Hrot.Common.Serializers.InitialUnitSubordinateIntent>(m);
                Assert.Equal(unitId, (int)intent.CommanderNetworkId.Ref.NetworkId);   // attached to the squad
                Assert.Equal(e.D, intent.Designation);
                Assert.Equal(e.T, intent.FireTeam);
                Assert.Equal(e.Name, Intent<EntityInfo>(m).Name.ToString());
                Assert.Equal(ForceId.Friend, Intent<EntityInfo>(m).ForceId);
                Assert.Equal(e.X, m.InitialTransform!.Value.Position.X, 3);
                Assert.Equal(e.Y, m.InitialTransform!.Value.Position.Y, 3);
            }
        }

        /// <summary>CE-4953 K-3: the layout turns with the placement's heading — facing NORTH the leader stands 2 m north and team A's column 3 m WEST.</summary>
        [Fact]
        public void CE4953_TheMenLayout_TurnsWithThePlacementsHeading()
        {
            var commands = PlaceUnit(Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad, withMembers: true, isScenarioLoad: false, headingDeg: 0f, out _);
            var leader = commands[1].InitialTransform!.Value.Position;
            Assert.Equal(100f, leader.X, 3); Assert.Equal(202f, leader.Y, 3);
            var teamALeader = commands[2].InitialTransform!.Value.Position;
            Assert.Equal(97f, teamALeader.X, 3); Assert.Equal(200f, teamALeader.Y, 3);
        }

        /// <summary>
        /// ⭐ CE-6604 (ui; found walking tutorial T9; DESIGN_Add_Entity_Picker §2k K-7) — a squad placed WITH ITS MEN in an east–west trench, facing north, takes the trench's BAYS:
        /// all nine men on its line (y 200 — the north-facing bays), each 2.5 m bay nearest the click, each facing north; the same squad in the open keeps the K-3 formation.
        /// 📌 Before: the north–south formation put 2 of 9 on the line and 7 on the surface beside it. 🔴 Red-proof (compiles): <c>TrenchBays</c> → <c>null</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE6604_ASquadPlacedInATrench_TakesItsBays_FacingTheBankItFaces()
        {
            var trench = new Fdp.Toolkit.Terrain.GroundShape(Fdp.Toolkit.Terrain.GroundShapeMode.V,
                new[] { new System.Numerics.Vector2(70f, 200f), new System.Numerics.Vector2(130f, 200f) }, 4f, 0, "trench") { Obstacle = true };
            var world = new Fdp.Toolkit.Terrain.TerrainWorld { GroundShapes = new[] { trench } };
            var men = PlaceUnit(Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad, withMembers: true, isScenarioLoad: false, headingDeg: 0f, out _, terrain: world,
                spawnHeight: Fdp.Toolkit.NetworkSpawning.SpawnHeight.OnGround).Skip(1).ToList();
            Assert.Equal(9, men.Count);
            // ⭐ the bay's height is the boards', born AS GIVEN: 📐 live, the placement's "on the ground" request resolved every man to the V's floor (z −2)
            Assert.All(men, m => Assert.Null(m.SpawnHeight));
            var xs = new List<float>();
            foreach (var m in men)
            {
                var at = m.InitialTransform!.Value;
                Assert.Equal(200f, at.Position.Y, 3);                                    // on the trench's line
                xs.Add(at.Position.X);
                var f = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, (System.Numerics.Quaternion)at.Rotation);
                Assert.True(f.Y > 0.99f, $"facing north, got ({f.X:0.00}, {f.Y:0.00})");   // the bank the squad faces
            }
            xs.Sort();
            for (int i = 1; i < xs.Count; i++) Assert.Equal(2.5f, xs[i] - xs[i - 1], 2);    // one man per bay
            Assert.InRange(xs[0], 88f, 90f); Assert.InRange(xs[^1], 108f, 110f);         // the nine bays nearest the click (x 100)

            var open = PlaceUnit(Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad, withMembers: true, isScenarioLoad: false, headingDeg: 0f, out _,
                terrain: new Fdp.Toolkit.Terrain.TerrainWorld { GroundShapes = new[] { trench with { Polygon = new[] { new System.Numerics.Vector2(70f, 260f), new System.Numerics.Vector2(130f, 260f) } } } });
            Assert.Equal(202f, open[1].InitialTransform!.Value.Position.Y, 3);           // no trench under the click: the K-3 formation (the leader 2 m ahead)
        }

        /// <summary>CE-4953: without the flag a squad is placed EMPTY, exactly as before; a scenario load never spawns men (the file holds them).</summary>
        [Theory]
        [InlineData(false, false)]
        [InlineData(true,  true)]
        public void CE4953_WithoutTheFlag_OrOnAScenarioLoad_NoMenAreSpawned(bool withMembers, bool isScenarioLoad)
        {
            var commands = PlaceUnit(Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad, withMembers, isScenarioLoad, headingDeg: 90f, out _);
            Assert.Single(commands);
        }

        /// <summary>CE-4953 K-1: a composite WITH child blueprints (the auto-spawning tank platoon) is unchanged by the flag — step 5 spawns its children, the men source stays out.</summary>
        [Fact]
        public void CE4953_ACompositeWithChildBlueprints_IsUnchangedByTheFlag()
        {
            var without = PlaceUnit(Hrot.Map.Common.TkbEntityTypes.Unit_TankPlatoon_Auto, withMembers: false, isScenarioLoad: false, headingDeg: 90f, out _);
            var with    = PlaceUnit(Hrot.Map.Common.TkbEntityTypes.Unit_TankPlatoon_Auto, withMembers: true,  isScenarioLoad: false, headingDeg: 90f, out _);
            Assert.Equal(5, without.Count);   // the platoon + 4 tanks
            Assert.Equal(without.Count, with.Count);
            Assert.All(with.Skip(1), c => Assert.Equal(100f, c.InitialTransform!.Value.Position.X, 3));   // at the platoon's own place, as today
        }

        // ── ⭐⭐ CE-4980 (walk 6 S-2) — a platoon / company placed WITH ITS MEN recurses: platoon → squads → men ─────────────────────────────────

        private static int CommanderOf(SpawnEntityCommand c) => (int)Intent<Hrot.Common.Serializers.InitialUnitSubordinateIntent>(c).CommanderNetworkId.Ref.NetworkId;

        /// <summary>
        /// CE-4980: an Infantry Platoon placed with its men is the platoon + 3 squads + 27 men; each squad is attached to the platoon and named by its echelon, each man to
        /// HIS squad and named by his role under it; the squads stand side by side and no two squads' men stand closer than the gap. ✅ Red-proof: stop the tail recursing
        /// ⇒ 4 commands (the defect as measured: a platoon and 3 empty squads).
        /// </summary>
        [Fact]
        public void CE4980_APlatoonWithItsMen_IsThreeSquadsOfNine_EachManUnderHisOwnSquad()
        {
            var commands = PlaceUnit(Hrot.Map.Common.TkbEntityTypes.Unit_InfantryPlatoon, withMembers: true, isScenarioLoad: false, headingDeg: 90f, out int platoonId, name: "1st Platoon");
            Assert.Equal(1 + 3 + 27, commands.Count);
            Assert.Equal(platoonId, commands[0].NetworkId);

            var squads = commands.Where(c => (long)c.TkbType == Hrot.Map.Common.TkbEntityTypes.Unit_InfantrySquad).ToList();
            Assert.Equal(3, squads.Count);
            Assert.Equal(new[] { "1st Platoon Squad 1", "1st Platoon Squad 2", "1st Platoon Squad 3" }, squads.Select(s => Intent<EntityInfo>(s).Name.ToString()).ToArray());
            Assert.All(squads, s => Assert.Equal(platoonId, CommanderOf(s)));

            var squadIds = squads.Select(s => s.NetworkId).ToHashSet();
            var men = commands.Skip(1).Where(c => !squadIds.Contains(c.NetworkId)).ToList();
            Assert.Equal(27, men.Count);
            foreach (var squad in squads)
            {
                var his = men.Where(m => CommanderOf(m) == squad.NetworkId).ToList();
                Assert.Equal(9, his.Count);
                string stem = Intent<EntityInfo>(squad).Name.ToString();
                Assert.Equal(stem + " Leader", Intent<EntityInfo>(his[0]).Name.ToString());
                Assert.Contains(his, m => Intent<EntityInfo>(m).Name.ToString() == stem + " B Automatic Rifleman");
                Assert.All(his, m => Assert.Equal(ForceId.Friend, Intent<EntityInfo>(m).ForceId));
            }

            // The squads stand apart: no man of one squad within the gap of a man of another.
            float closest = float.MaxValue;
            foreach (var a in men) foreach (var b in men)
                if (CommanderOf(a) != CommanderOf(b))
                {
                    var pa = a.InitialTransform!.Value.Position; var pb = b.InitialTransform!.Value.Position;
                    closest = System.Math.Min(closest, System.MathF.Sqrt((pa.X - pb.X) * (pa.X - pb.X) + (pa.Y - pb.Y) * (pa.Y - pb.Y)));
                }
            Assert.True(closest >= Hrot.Map.Definitions.Tkb.CompositeMembers.UnitGap - 0.01f, $"two squads' men stand {closest:0.0} m apart");
        }

        /// <summary>CE-4980: a company goes all the way down — 1 + 3 platoons + 9 squads + 81 men, every network id and every derived GUID distinct.</summary>
        [Fact]
        public void CE4980_ACompanyWithItsMen_GoesAllTheWayDown_WithDistinctIdsAndGuids()
        {
            var commands = PlaceUnit(Hrot.Map.Common.TkbEntityTypes.Unit_InfantryCompany, withMembers: true, isScenarioLoad: false, headingDeg: 0f, out _, name: "A Company");
            Assert.Equal(1 + 3 + 9 + 81, commands.Count);
            Assert.Equal(commands.Count, commands.Select(c => c.NetworkId).Distinct().Count());
            var guids = commands.Skip(1).Select(c => c.InitialComponents!.OfType<Fdp.Toolkit.Scenario.EntityGuid>().Single().Value).ToList();
            Assert.Equal(guids.Count, guids.Distinct().Count());
            Assert.Contains(commands, c => Intent<EntityInfo>(c).Name.ToString() == "A Company Platoon 2 Squad 3 A Grenadier");
        }

        /// <summary>CE-4980: without the flag a platoon is placed EMPTY, as before.</summary>
        [Fact]
        public void CE4980_APlatoonWithoutTheFlag_IsPlacedEmpty()
            => Assert.Single(PlaceUnit(Hrot.Map.Common.TkbEntityTypes.Unit_InfantryPlatoon, withMembers: false, isScenarioLoad: false, headingDeg: 90f, out _));
    }

    // â”€â”€ Delegate capture test helper â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

    /// <summary>
    /// A <see cref="ICreateEntityRequestSource"/> stub that records the delegate
    /// instance passed to <see cref="ProcessRequests"/> on each call, allowing
    /// tests to verify the delegate is cached (same instance on repeated calls).
    /// </summary>
    internal sealed class CapturingRequestSource : IEntityCreationRequestSource
    {
        public List<Action<EntityCreationRequest>> CapturedDelegates { get; } = new();

        public void ProcessRequests(Action<EntityCreationRequest> handler)
            => CapturedDelegates.Add(handler);

        public void Dispose() { }
    }
}
