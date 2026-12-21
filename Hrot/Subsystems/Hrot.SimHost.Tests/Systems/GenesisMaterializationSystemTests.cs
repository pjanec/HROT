using Fdp.Toolkit.Replication;
using System;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Vis2D.Components;
using Hrot.Common.Serializers;
using Hrot.Map.Common.Components;
using Hrot.SimHost.Systems;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// Unit tests for <see cref="GenesisMaterializationSystem"/> â€” TASK-S404.
    /// </summary>
    public sealed class GenesisMaterializationSystemTests : IDisposable
    {
        private readonly EntityRepository _repo;
        private readonly NetworkEntityMap _entityMap;

        public GenesisMaterializationSystemTests()
        {
            _repo = new EntityRepository();
            _repo.RegisterComponent<Fdp.Toolkit.Squad.SquadCognitiveState>();   // O1: GenesisMaterializationSystem provisions it for commanders
            _repo.RegisterComponent<PassengerBuffer>();
            _repo.RegisterComponent<IsEmbarkedTag>();
            _repo.RegisterComponent<ActorCapabilityState>();   // ⭐ CE-3110 I-2a — boarding strips CanMove / CanShoot
            _repo.RegisterComponent<VisHierarchyNode>();
            _repo.RegisterComponent<PersonalRouteRef>();
            _repo.RegisterComponent<NetworkIdentity>();
            _repo.RegisterManagedComponent<InitialPassengersIntent>();
            _repo.RegisterManagedComponent<InitialVehicleIntent>();
            _repo.RegisterManagedComponent<InitialHierarchyIntent>();
            _repo.RegisterManagedComponent<InitialRouteIntent>();
            _repo.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceLinks>();
            _repo.RegisterManagedComponent<InitialTargetsIntent>();
            _repo.RegisterComponent<UnitRoster>();
            _repo.RegisterComponent<UnitSubordinate>();
            _repo.RegisterManagedComponent<InitialUnitSubordinateIntent>();
            _entityMap = new NetworkEntityMap();
        }

        public void Dispose() => _repo.Dispose();

        private GenesisMaterializationSystem CreateAndStartSystem()
        {
            var sys = new GenesisMaterializationSystem(_entityMap);
            return sys;
        }

        // â”€â”€ Helper: create an entity with NetworkIdentity and register in map â”€â”€

        private Entity CreateNetworkedEntity(int netId)
        {
            var e = _repo.CreateEntity();
            _repo.SetComponent(e, new NetworkIdentity { Value = netId });
            _entityMap.Register(netId, e);
            return e;
        }

        // â”€â”€ Test 1: Passengers deferred until referenced entity alive â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        [Fact]
        public void Passengers_DeferredWhenReferencedEntityNotInMap()
        {
            var vehicle = _repo.CreateEntity();
            var intent = new InitialPassengersIntent();
            intent.PassengerNetworkIds.Add(new EntityRef(99)); // not in map yet
            _repo.RegisterManagedComponent<InitialPassengersIntent>();
            _repo.SetManagedComponent(vehicle, intent);

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            // Not yet resolved â€” intent must remain
            Assert.True(_repo.HasManagedComponent<InitialPassengersIntent>(vehicle));
            Assert.False(_repo.HasComponent<PassengerBuffer>(vehicle));
        }

        // â”€â”€ Test 2: Passengers materialized once referenced entity appears â”€â”€â”€â”€â”€â”€

        [Fact]
        public void Passengers_MaterializedOnceEntityAppearsInMap()
        {
            var passenger = CreateNetworkedEntity(42);

            var vehicle = _repo.CreateEntity();
            _repo.AddComponent(vehicle, new PassengerBuffer());   // ⭐ CE-2151 — a carrier (its type declares Gen.Carrier)
            var intent = new InitialPassengersIntent();
            intent.PassengerNetworkIds.Add(new EntityRef(42));
            _repo.SetManagedComponent(vehicle, intent);

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            Assert.False(_repo.HasManagedComponent<InitialPassengersIntent>(vehicle));
            Assert.True(_repo.HasComponent<PassengerBuffer>(vehicle));
            var buf = _repo.GetComponent<PassengerBuffer>(vehicle);
            Assert.Equal(1, buf.Count);
            Assert.Equal(passenger, buf.Passengers[0]);
        }

        // â”€â”€ Test 3: IsEmbarkedTag written from InitialVehicleIntent â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        [Fact]
        public void Vehicle_MaterializesIsEmbarkedTagOnceVehicleInMap()
        {
            var vehicle = CreateNetworkedEntity(77);
            _repo.AddComponent(vehicle, new PassengerBuffer());   // ⭐ CE-2151 — a carrier

            var soldier = _repo.CreateEntity();
            _repo.SetManagedComponent(soldier, new InitialVehicleIntent { VehicleNetworkId = new EntityRef(77) });

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            Assert.False(_repo.HasManagedComponent<InitialVehicleIntent>(soldier));
            Assert.True(_repo.HasComponent<IsEmbarkedTag>(soldier));
            Assert.Equal(vehicle, _repo.GetComponent<IsEmbarkedTag>(soldier).VehicleEntity);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3110</c> I-2a — a soldier LOADED aboard boards through the one set of rules: it is on the vehicle's list, tagged,
        /// and CANNOT walk away or shoot. 🔴 Red before: genesis wrote the list and the tag itself and never stripped a capability.
        /// </summary>
        [Fact]
        public void CE3110_APassengerLoadedAboard_IsOnTheList_Tagged_AndCannotMoveOrShoot()
        {
            var vehicle = CreateNetworkedEntity(77);
            _repo.AddComponent(vehicle, new PassengerBuffer());   // ⭐ CE-2151 — a carrier
            var soldier = CreateNetworkedEntity(42);
            _repo.AddComponent(soldier, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot });
            var intent = new InitialPassengersIntent();
            intent.PassengerNetworkIds.Add(new EntityRef(42));
            _repo.SetManagedComponent(vehicle, intent);
            _repo.SetManagedComponent(soldier, new InitialVehicleIntent { VehicleNetworkId = new EntityRef(77) });   // both sides say so

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            var buf = _repo.GetComponent<PassengerBuffer>(vehicle);
            Assert.Equal(1, buf.Count);                                       // once, though two intents named it
            Assert.Equal(soldier, buf.Passengers[0]);
            Assert.Equal(vehicle, _repo.GetComponent<IsEmbarkedTag>(soldier).VehicleEntity);
            var caps = _repo.GetComponent<ActorCapabilityState>(soldier).Capabilities;
            Assert.False(caps.HasFlag(ActorCapabilities.CanMove), "a passenger loaded aboard cannot walk away");
            Assert.False(caps.HasFlag(ActorCapabilities.CanShoot), "nor shoot from inside");
        }

        /// <summary>
        /// ⭐ <c>CE-3739</c> — a man CREATED aboard starts in his seat. 🔴 Before: genesis boarded him but left his body where it was spawned, so in
        /// a boat the carry took him for a man boarding from the water (CE-3737) and every man placed in a boat climbed over its side at t 0
        /// (measured on <c>nv-speedboat-to-beach</c>). ✅ Red-proof: drop the <c>PlaceInSeat</c> call in genesis ⇒ he stays at his spawn point.
        /// </summary>
        [Fact]
        public void CE3739_AManLoadedAboard_StartsInHisSeat()
        {
            _repo.RegisterComponent<SimTransform>();
            var vehicle = CreateNetworkedEntity(77);
            _repo.AddComponent(vehicle, new PassengerBuffer());
            _repo.AddComponent(vehicle, new SimTransform { Position = new System.Numerics.Vector3(10, 20, 0), Rotation = System.Numerics.Quaternion.Identity });
            var soldier = CreateNetworkedEntity(42);
            _repo.AddComponent(soldier, new SimTransform { Position = new System.Numerics.Vector3(0, 0, -2), Rotation = System.Numerics.Quaternion.Identity });
            _repo.SetManagedComponent(soldier, new InitialVehicleIntent { VehicleNetworkId = new EntityRef(77) });

            CreateAndStartSystem().Execute(_repo, 0.016f);

            var tag = _repo.GetComponent<IsEmbarkedTag>(soldier);
            Fdp.Toolkit.Behavior.Systems.EmbarkedStateSystem.SeatPose(_repo, vehicle, in tag, in _repo.GetComponentRO<SimTransform>(vehicle), false, out var seat, out _);
            Assert.Equal(seat, _repo.GetComponent<SimTransform>(soldier).Position.AsVector3);
        }

        // â”€â”€ Test 4: VisHierarchyNode written from InitialHierarchyIntent â”€â”€â”€â”€â”€â”€â”€

        /// <summary>
        /// ⭐ <c>CE-2151</c> B-b (R-2009 B3) — a scenario naming passengers for a vehicle whose type carries nobody (no <c>Gen.Carrier</c>, so
        /// no list) does NOT make it a carrier: the boarding is refused, counted, and the intent is still consumed.
        /// ✅ Red-proof: restore <c>EnsureBuffer</c> ⇒ the vehicle gains a list ⇒ red.
        /// </summary>
        [Fact]
        public void CE2151_ANonCarrierNamedAsAVehicle_IsNotMadeACarrier()
        {
            var tank = CreateNetworkedEntity(77);
            var soldier = CreateNetworkedEntity(42);
            _repo.SetManagedComponent(soldier, new InitialVehicleIntent { VehicleNetworkId = new EntityRef(77) });

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            Assert.False(_repo.HasComponent<PassengerBuffer>(tank));
            Assert.False(_repo.HasComponent<IsEmbarkedTag>(soldier));
            Assert.False(_repo.HasManagedComponent<InitialVehicleIntent>(soldier));
            Assert.Equal(1, sys.RefusedBoardings);
        }

        [Fact]
        public void Hierarchy_MaterializesVisHierarchyNodeOnceAllEntitiesInMap()
        {
            var parent     = CreateNetworkedEntity(10);
            var firstChild = CreateNetworkedEntity(20);

            var entity = _repo.CreateEntity();
            _repo.SetManagedComponent(entity, new InitialHierarchyIntent
            {
                ParentNetworkId     = new EntityRef(10),
                FirstChildNetworkId = new EntityRef(20),
                NextSiblingNetworkId = new EntityRef(0), // null
            });

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            Assert.False(_repo.HasManagedComponent<InitialHierarchyIntent>(entity));
            Assert.True(_repo.HasComponent<VisHierarchyNode>(entity));
            var node = _repo.GetComponent<VisHierarchyNode>(entity);
            Assert.Equal(parent,     node.Parent);
            Assert.Equal(firstChild, node.FirstChild);
            Assert.Equal(Entity.Null, node.NextSibling);
        }

        // â”€â”€ Test 5: PersonalRouteRef written from InitialRouteIntent â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        [Fact]
        public void Route_MaterializesPersonalRouteRefOnceRouteInMap()
        {
            var route = CreateNetworkedEntity(55);

            var vehicle = _repo.CreateEntity();
            _repo.SetManagedComponent(vehicle, new InitialRouteIntent { RouteNetworkId = new EntityRef(55) });

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            Assert.False(_repo.HasManagedComponent<InitialRouteIntent>(vehicle));
            Assert.True(_repo.HasComponent<PersonalRouteRef>(vehicle));
            Assert.Equal(route, _repo.GetComponent<PersonalRouteRef>(vehicle).RouteEntity);
        }

        // ── ⭐ SD-S5b (§3.13d D-119) — a device's authored link, resolved once EVERY named peer is alive ──────────────────────────────────

        // â”€â”€ Test 6: TargetMemory partial materialization â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        [Fact]
        public void Targets_PartialMaterialization_UnresolvedEntriesDropped_IntentAlwaysRemoved()
        {
            // Only entity 111 is registered; 222 is not
            var target1 = CreateNetworkedEntity(111);
            _repo.RegisterComponent<TargetMemory>();

            var entity = _repo.CreateEntity();
            var intent = new InitialTargetsIntent();
            intent.Entries.Add(new TargetEntry { NetworkId = new EntityRef(111), PosX = 1f, PosY = 2f, Score = 0.5f });
            intent.Entries.Add(new TargetEntry { NetworkId = new EntityRef(222), PosX = 3f, PosY = 4f, Score = 0.9f });
            _repo.SetManagedComponent(entity, intent);

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            // Intent always removed after first tick
            Assert.False(_repo.HasManagedComponent<InitialTargetsIntent>(entity));

            // TargetMemory: only entry 111 resolved
            Assert.True(_repo.HasComponent<TargetMemory>(entity));
            var mem = _repo.GetComponent<TargetMemory>(entity);
            Assert.Equal(1, mem.Count);
        }

        /// <summary>
        /// ⭐ <c>CE-2232</c> / CE-4035 G-5 — the authored list is MERGED into what the unit already knows: an attack order's target seeded on
        /// the first tick survives the file's (here empty, then one-entry) list. 📐 Live <c>ua-technical-scoot</c>: the write replaced the
        /// memory and the technicals never knew the tank. 🔴 Red-proof: start from a fresh memory ⇒ the seeded target is gone.
        /// </summary>
        [Fact]
        public unsafe void CE2232_TheAuthoredTargets_MergeIntoWhatTheUnitAlreadyKnows()
        {
            var seeded = CreateNetworkedEntity(111);
            var authored = CreateNetworkedEntity(222);
            _repo.RegisterComponent<TargetMemory>();
            var unit = _repo.CreateEntity();
            var mem = new TargetMemory();
            TargetMemory.AddOrUpdateTarget(ref mem, (long)seeded.PackedValue, 5f, 6f, 1f, 1);
            _repo.AddComponent(unit, mem);
            var intent = new InitialTargetsIntent();
            intent.Entries.Add(new TargetEntry { NetworkId = new EntityRef(222), PosX = 3f, PosY = 4f, Score = 0.9f });
            _repo.SetManagedComponent(unit, intent);

            CreateAndStartSystem().Execute(_repo, 0.016f);

            var after = _repo.GetComponent<TargetMemory>(unit);
            Assert.Equal(2, after.Count);
            Assert.Equal((long)seeded.PackedValue, after.EntityIds[0]);
            Assert.Equal((long)authored.PackedValue, after.EntityIds[1]);
        }

        // ── CS014-T01: UnitSubordinate + UnitRoster written when commander in map ──

        [Fact]
        public void UnitSubordinate_WrittenWhenCommanderInMap()
        {
            var commander  = _repo.CreateEntity();
            var subordinate = _repo.CreateEntity();

            const int commanderNetId = 100;
            _entityMap.Register(commanderNetId, commander);

            _repo.SetManagedComponent(subordinate, new InitialUnitSubordinateIntent
            {
                CommanderNetworkId = new EntityRef(commanderNetId),
                Designation        = TacticalDesignation.SquadLeader,
                FireTeam           = FireTeam.A,   // ⭐ CE-2281 / R-3019
            });

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            Assert.False(_repo.HasManagedComponent<InitialUnitSubordinateIntent>(subordinate));
            Assert.True(_repo.HasComponent<UnitSubordinate>(subordinate));
            var sub = _repo.GetComponent<UnitSubordinate>(subordinate);
            Assert.Equal(commander, sub.Commander);
            Assert.Equal(TacticalDesignation.SquadLeader, sub.Designation);
            Assert.Equal(FireTeam.A, sub.FireTeam);   // ⭐ CE-2281 / R-3019 — the scenario's team reaches the component

            Assert.True(_repo.HasComponent<UnitRoster>(commander));
            var roster = _repo.GetComponent<UnitRoster>(commander);
            Assert.Equal(1, roster.Count);
        }

        /// <summary>
        /// ⭐ CE-3565 — a scenario-loaded hierarchy goes on the WIRE: the subordinate's <c>EntityInfo</c> (which carries its <c>CommanderId</c>) is marked
        /// for publication, as <c>UnitHierarchySystem</c>'s assign does. 🔴 Measured on the brain/muscle split: it went out at spawn with no commander and
        /// was never sent again — SimHost had no hierarchy after a load, and only a restore's full republish delivered it.
        /// </summary>
        [Fact]
        public void CE3565_AMaterialisedSubordinate_HasItsEntityInfoMarkedForTheWire()
        {
            var commander   = _repo.CreateEntity();
            var subordinate = _repo.CreateEntity();
            _entityMap.Register(100, commander);
            _repo.SetManagedComponent(subordinate, new InitialUnitSubordinateIntent
            {
                CommanderNetworkId = new EntityRef(100),
                Designation        = TacticalDesignation.SquadLeader,
            });

            CreateAndStartSystem().Execute(_repo, 0.016f);

            Assert.True(_repo.HasManagedComponent<Fdp.Toolkit.Replication.Components.EgressPublicationState>(subordinate));
            var state = ((Fdp.ModuleHost.Abstractions.ISimulationView)_repo).GetManagedComponentRO<Fdp.Toolkit.Replication.Components.EgressPublicationState>(subordinate);
            Assert.Contains(Hrot.Common.Systems.UnitHierarchySystem.EntityInfoDescriptorOrdinal, state.DirtyDescriptors);
        }

        /// <summary>
        /// ⭐ <c>CE-4137</c> — the roster is in network-id order whatever order the members are created in: a Live load after Edit
        /// reuses freed entity slots in reverse, so Bravo (1007) was created before Alpha (1002) and took slot 1 — <c>PlatoonBound</c>
        /// (support = slot 2) sent ALPHA to the support point. 🔴 Red-proof: append in query order ⇒ Bravo is slot 0.
        /// </summary>
        [Fact]
        public void CE4137_TheRosterIsInNetworkIdOrder_WhateverOrderTheMembersAreCreatedIn()
        {
            var commander = _repo.CreateEntity();
            _entityMap.Register(1001, commander);
            var bravo = _repo.CreateEntity();   // created FIRST (the lower entity index), but listed second in the file
            _entityMap.Register(1007, bravo);
            var alpha = _repo.CreateEntity();
            _entityMap.Register(1002, alpha);
            var charlie = _repo.CreateEntity();
            _entityMap.Register(1009, charlie);
            foreach (var e in new[] { bravo, alpha, charlie })
                _repo.SetManagedComponent(e, new InitialUnitSubordinateIntent { CommanderNetworkId = new EntityRef(1001), Designation = TacticalDesignation.Wingman });

            CreateAndStartSystem().Execute(_repo, 0.016f);

            var roster = _repo.GetComponent<UnitRoster>(commander);
            Assert.Equal(3, roster.Count);
            Assert.Equal(alpha, roster.SubordinateEntities[0]);
            Assert.Equal(bravo, roster.SubordinateEntities[1]);
            Assert.Equal(charlie, roster.SubordinateEntities[2]);
        }

        // -- CS014-T02: Intent preserved when commander not yet in map --------------------

        [Fact]
        public void UnitSubordinate_DeferredWhenCommanderNotInMap()
        {
            var subordinate = _repo.CreateEntity();
            // Set entity to Constructing so escape-hatch does not fire.
            _repo.SetLifecycleState(subordinate, EntityLifecycle.Constructing);

            _repo.SetManagedComponent(subordinate, new InitialUnitSubordinateIntent
            {
                CommanderNetworkId = new EntityRef(999),
                Designation        = TacticalDesignation.Wingman,
            });

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            Assert.True(_repo.HasManagedComponent<InitialUnitSubordinateIntent>(subordinate));
            Assert.False(_repo.HasComponent<UnitSubordinate>(subordinate));
        }

        // ── CS014-T03: Intent removed when CommanderNetworkId == 0 ────────────────

        [Fact]
        public void UnitSubordinate_IntentRemovedWhenNetworkIdIsZero()
        {
            var subordinate = _repo.CreateEntity();

            _repo.SetManagedComponent(subordinate, new InitialUnitSubordinateIntent
            {
                CommanderNetworkId = new EntityRef(0),
                Designation        = TacticalDesignation.SquadLeader,
            });

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            Assert.False(_repo.HasManagedComponent<InitialUnitSubordinateIntent>(subordinate));
            Assert.False(_repo.HasComponent<UnitSubordinate>(subordinate));
        }

        // ── CS014-T04: Intent dropped when roster at capacity ─────────────────────

        [Fact]
        public unsafe void UnitSubordinate_IntentDroppedWhenRosterFull()
        {
            var commander = _repo.CreateEntity();
            var roster    = new UnitRoster();
            roster.Count  = UnitRoster.Capacity;
            _repo.SetComponent(commander, roster);

            const int commanderNetId = 200;
            _entityMap.Register(commanderNetId, commander);

            var subordinate = _repo.CreateEntity();
            _repo.SetManagedComponent(subordinate, new InitialUnitSubordinateIntent
            {
                CommanderNetworkId = new EntityRef(commanderNetId),
                Designation        = TacticalDesignation.Support,
            });

            var sys = CreateAndStartSystem();
            sys.Execute(_repo, 0.016f);

            Assert.False(_repo.HasManagedComponent<InitialUnitSubordinateIntent>(subordinate));
            Assert.False(_repo.HasComponent<UnitSubordinate>(subordinate));

            var rosterAfter = _repo.GetComponent<UnitRoster>(commander);
            Assert.Equal(UnitRoster.Capacity, rosterAfter.Count);
        }
    }
}
