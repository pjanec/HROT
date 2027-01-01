using Hrot.Map.Definitions.Behavior;
using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13088</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.10 DW-27…DW-29; user: "the drones are expendables like ammo … create the
    /// individual drone entities in the group when the play starts") — a drone HQ's STOCK and the strike GROUP each request creates: the stock falls by the drones asked
    /// for; ONE group and N drones are asked to be created beside the HQ; once they exist the drones go under the group and it gets its play; two requests make two groups
    /// at once; an unused drone landing home goes back into the stock; a group with no live drone dissolves.
    /// </summary>
    public sealed class DroneStrikeGroupsTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private const long Fpv = TkbEntityTypes.Drone_Fpv, Recon = TkbEntityTypes.Drone_Recon;

        public DroneStrikeGroupsTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();   // ⭐ CE-13090
            _w.RegisterComponent<EntityInfo>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<DroneStock>();
            _w.RegisterComponent<DroneHqLink>();
            _w.RegisterComponent<DroneBattery>();
            _w.RegisterComponent<FlightState>();
            _w.RegisterComponent<UnitRoster>();
            _w.RegisterComponent<BehaviorState>();
            _w.RegisterManagedComponent<PendingStrikeGroups>();
            _w.Bus.RegisterManaged<EntityCreationRequest>();
            _w.Bus.RegisterManaged<AssignBehaviorEvent>();
            _w.Bus.Register<CmdAssignSubordinate>();
            _w.RegisterComponent<Fdp.Toolkit.Spatial.Eqs.EqsSensor>();            // ⭐ CE-3922 — the pad query's child sensor
            _w.RegisterComponent<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>();
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();
            _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart>();
        }

        public void Dispose() => _w.Dispose();

        private Entity Post(int fpv = 6, int recon = 2)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(100f, 100f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(e, new EntityInfo { Name = "Post", ForceId = ForceId.Friend });
            _w.AddComponent(e, new NetworkIdentity { Value = 7001 });
            _w.AddComponent(e, new Health { Current = 800f, Max = 800f });
            _w.AddComponent(e, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto
            {
                Entries = new() { new() { Type = Fpv, Count = fpv }, new() { Type = Recon, Count = recon } },
            }));
            return e;
        }

        private EntityCreationRequest[] Asked()
        {
            _w.Bus.SwapBuffers();
            return _w.Bus.ReadManaged<EntityCreationRequest>().ToArray();
        }

        /// <summary>What the creation pipeline would do on this node: the entity, with the request's initial components and its type.</summary>
        private Entity Create(EntityCreationRequest r)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new TkbIdentity { TkbType = r.TkbType });
            foreach (var c in r.InitialComponents!)
                switch (c)
                {
                    case SimTransform t: _w.AddComponent(e, t); break;
                    case EntityInfo i: _w.AddComponent(e, i); break;
                    case DroneHqLink l: _w.AddComponent(e, l); break;
                }
            if (!IsGroup(r))
            {
                _w.AddComponent(e, new DroneBattery { Remaining01 = 1f });
                _w.AddComponent(e, new FlightState { Airborne = 0 });
                _w.AddComponent(e, new Health { Current = 10f, Max = 10f });
            }
            return e;
        }

        /// <summary>A carrier's group unit: an infantry squad, or a civil station's crew (CE-13439).</summary>
        private static bool IsGroup(EntityCreationRequest r)
            => (long)r.TkbType == TkbEntityTypes.Unit_InfantrySquad || (long)r.TkbType is >= TkbEntityTypes.Unit_PolicePatrol and <= TkbEntityTypes.Unit_NewsCrew;

        private DroneStock Stock(Entity hq) => _w.GetComponentRO<DroneStock>(hq);

        /// <summary>
        /// ⭐ DW-27 / DW-28 — a request TAKES from the stock and asks for ONE group (an infantry-squad unit, named after its HQ, the HQ's force) and N drones of the asked
        /// types beside the launch point, each naming its HQ; a request for more than the stock holds changes nothing. 🔴 Red-proof: the stock not lowered ⇒ red.
        /// </summary>
        /// <summary>
        /// ⭐ <c>CE-13109</c> (Water &amp; Boats §10.9 B6) — ONE stock for every carrier: eight slots (was four), so a ship holds its boats beside drones; a
        /// type's stock fills them all, a boat in a high slot is taken and put back like a drone. 🔴 Red-proof: <c>Slots</c> back to 4 ⇒ the fifth type is lost.
        /// </summary>
        [Fact]
        public void CE13109_TheStockHoldsEightTypes_AShipsBoatsBesideItsDrones()
        {
            var dto = new Fdp.Toolkit.Tkb.Domain.DroneStockDto();
            for (int k = 0; k < 6; k++) dto.Entries.Add(new Fdp.Toolkit.Tkb.Domain.DroneStockEntryDto { Type = 9300 + k, Count = 2 + k });
            var s = DroneStocks.From(dto);
            for (int k = 0; k < 6; k++) Assert.Equal(2 + k, DroneStocks.CountOf(s, 9300 + k));   // all six kept
            Assert.True(DroneStocks.TryTake(ref s, 9305, 3));                                    // a boat from slot 5
            Assert.Equal(4, DroneStocks.CountOf(s, 9305));
            Assert.True(DroneStocks.Put(ref s, 9305, recovered: true));                          // and back
            Assert.True(DroneStocks.Put(ref s, 9399, recovered: false));                         // a seventh type: a free slot
            Assert.Equal((5, 1), (DroneStocks.CountOf(s, 9305), DroneStocks.CountOf(s, 9399)));
        }

        [Fact]
        public void CE13088_ARequest_TakesFromTheStock_AndAsksForOneGroupAndItsDrones()
        {
            var post = Post();
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 3), (Recon, 1) }, "DroneStrike", "{}"));
            Assert.Equal(3, DroneStocks.CountOf(Stock(post), Fpv));
            Assert.Equal(1, DroneStocks.CountOf(Stock(post), Recon));
            Assert.Equal(4, Stock(post).Launched);
            var asked = Asked();
            Assert.Equal(5, asked.Length);
            var group = asked.Single(r => r.TkbType == TkbEntityTypes.Unit_InfantrySquad);
            Assert.Equal("Post strike 1", (string)((EntityInfo)group.InitialComponents!.Single(c => c is EntityInfo)).Name);
            var drones = asked.Where(r => r.TkbType != TkbEntityTypes.Unit_InfantrySquad).ToArray();
            Assert.Equal(new long[] { Fpv, Fpv, Fpv, Recon }, drones.Select(r => (long)r.TkbType).ToArray());
            foreach (var d in drones)
            {
                Assert.Equal(7001, ((DroneHqLink)d.InitialComponents!.Single(c => c is DroneHqLink)).Hq.Ref.NetworkId);
                var at = ((SimTransform)d.InitialComponents!.Single(c => c is SimTransform)).Position;
                Assert.InRange(Vector3.Distance(at, new Vector3(106f, 100f, 0f)), 0f, 3f);   // 6 m ahead of the post, side by side
                Assert.Equal(ForceId.Friend, ((EntityInfo)d.InitialComponents!.Single(c => c is EntityInfo)).ForceId);
            }
            // more than it holds: nothing changes, nothing is asked
            Assert.False(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 4) }, "DroneStrike", "{}"));
            Assert.Equal(3, DroneStocks.CountOf(Stock(post), Fpv));
            Assert.Empty(Asked());
        }

        /// <summary>
        /// ⭐ <c>CE-13085</c> (DW-22, DW-28) — a drone POST answers a <c>Strike</c> (<c>CulturalFeatureStrike</c>): ONE strike group of FPVs, as many as its pilot
        /// seats (3 when its control model states none) and no more than its stock — 6 FPVs ⇒ two strikes of 3, the third finds none and fails.
        /// 🔴 Red-proof (compiling mutant): the seat cap dropped (the whole stock) ⇒ red.
        /// </summary>
        [Fact]
        public void CE13085_APostAnswersAStrike_WithOneGroupOfAsManyFpvsAsItsSeats()
        {
            var post = Post();
            var a = new Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.HqStrikeState { Location = new Vector3(400f, 300f, 0f) };
            Assert.Equal(Fbt.NodeStatus.Success, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Strike(ref a, post, _w));
            Assert.Equal(3, DroneStocks.CountOf(Stock(post), Fpv));
            var asked = Asked();
            Assert.Equal(4, asked.Length);                                                      // the group and its 3 FPVs
            Assert.Equal(3, asked.Count(r => (long)r.TkbType == Fpv));
            Assert.Equal(Fbt.NodeStatus.Success, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Strike(ref a, post, _w));   // asked once: no second group
            Assert.Empty(Asked());
            var b = new Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.HqStrikeState { Location = new Vector3(0f, 300f, 0f) };
            Assert.Equal(Fbt.NodeStatus.Success, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Strike(ref b, post, _w));
            Assert.Equal(0, DroneStocks.CountOf(Stock(post), Fpv));
            var c = new Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.HqStrikeState { Location = new Vector3(0f, 300f, 0f) };
            Assert.Equal(Fbt.NodeStatus.Failure, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Strike(ref c, post, _w));   // none left
        }

        /// <summary>A drone naming <paramref name="post"/> (its <c>DroneHqLink</c>), in the air when <paramref name="airborne"/>.</summary>
        private Entity DroneOf(Entity post, bool airborne)
        {
            var d = _w.CreateEntity();
            _w.AddComponent(d, new SimTransform { Position = new Vector3(120f, 100f, airborne ? 50f : 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(d, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Fpv });
            _w.AddComponent(d, new DroneHqLink { Hq = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(_w.GetComponentRO<NetworkIdentity>(post).Value)) });
            _w.AddComponent(d, new FlightState { Airborne = airborne ? (byte)1 : (byte)0 });
            _w.AddComponent(d, new Health { Current = 10f, Max = 10f });
            return d;
        }

        /// <summary>The post's type carries a control model (<c>Gen.DroneControl</c>) with <paramref name="seats"/> and <paramref name="lost"/>.</summary>
        private void PostControl(Entity post, int seats, Fdp.Toolkit.Tkb.Domain.DroneLinkLossPolicy lost)
        {
            const long PostType = 9465;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("test post 3", PostType);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneControlDto { Seats = seats, OnLinkLost = lost, LastTask = 30f });
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _w.AddComponent(post, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)PostType });
        }

        /// <summary>
        /// ⭐ <c>CE-13086</c> (DW-22) — the SEATS count drones in the AIR across all the post's groups: 3 seats, 2 of its drones already flying (a third on the
        /// ground does not count) ⇒ a strike asks ONE FPV; all 3 flying ⇒ none. 🔴 Red-proof (compiling mutant): the airborne count dropped ⇒ red.
        /// </summary>
        [Fact]
        public void CE13086_ThePostsSeats_CountItsDronesInTheAirAcrossGroups()
        {
            var post = Post();
            PostControl(post, 3, Fdp.Toolkit.Tkb.Domain.DroneLinkLossPolicy.Failsafe);
            DroneOf(post, airborne: true); DroneOf(post, airborne: true); DroneOf(post, airborne: false);
            Assert.Equal(2, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Airborne(_w, post));
            var a = new Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.HqStrikeState { Location = new Vector3(400f, 300f, 0f) };
            Assert.Equal(Fbt.NodeStatus.Success, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Strike(ref a, post, _w));
            Assert.Equal(1, Asked().Count(r => (long)r.TkbType == Fpv));
            DroneOf(post, airborne: true);
            var b = new Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.HqStrikeState { Location = new Vector3(400f, 300f, 0f) };
            Assert.Equal(Fbt.NodeStatus.Failure, Hrot.AI.Behaviors.Brains.DroneHqStrikeBehavior.Strike(ref b, post, _w));   // every seat is flying
            Assert.Empty(Asked());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13086</c> (DW-23, DW-25) — THE link-loss rule, by the control model: <b>Failsafe</b> (piloted) ⇒ Hold, then Down after its 5 s; <b>LastTaskThenHome</b>
        /// (supervised) ⇒ Fly for its 30 s, then Home; <b>Continue</b> (autonomous) ⇒ Fly; the link back ⇒ Fly and the clock reset; a drone naming NO station (an
        /// authored drone of an older scenario) ⇒ Fly. 🔴 Red-proof (compiling mutant): the policy ignored (always the failsafe) ⇒ red.
        /// </summary>
        [Fact]
        public void CE13086_TheLinkLossRule_FollowsTheControlModel()
        {
            if (!_w.IsComponentTypeRegistered<RadioLink>()) _w.RegisterComponent<RadioLink>();
            var post = Post();
            var drone = DroneOf(post, airborne: true);
            _w.AddComponent(drone, new RadioLink { Lost = 1 });
            SimInstant since = default;
            Assert.Equal(Hrot.AI.Behaviors.Brains.DroneLinkAction.Hold, Hrot.AI.Behaviors.Brains.DroneLinkPolicy.Decide(_w, drone, ref since, 10.0));
            Assert.Equal(Hrot.AI.Behaviors.Brains.DroneLinkAction.Hold, Hrot.AI.Behaviors.Brains.DroneLinkPolicy.Decide(_w, drone, ref since, 14.0));
            Assert.Equal(Hrot.AI.Behaviors.Brains.DroneLinkAction.Down, Hrot.AI.Behaviors.Brains.DroneLinkPolicy.Decide(_w, drone, ref since, 15.1));
            _w.SetComponent(drone, new RadioLink { Lost = 0, Quality = 1f });
            Assert.Equal(Hrot.AI.Behaviors.Brains.DroneLinkAction.Fly, Hrot.AI.Behaviors.Brains.DroneLinkPolicy.Decide(_w, drone, ref since, 16.0));
            Assert.Equal(0d, (double)since);
            PostControl(post, 0, Fdp.Toolkit.Tkb.Domain.DroneLinkLossPolicy.LastTaskThenHome);
            _w.SetComponent(drone, new RadioLink { Lost = 1 });
            Assert.Equal(Hrot.AI.Behaviors.Brains.DroneLinkAction.Fly, Hrot.AI.Behaviors.Brains.DroneLinkPolicy.Decide(_w, drone, ref since, 20.0));
            Assert.Equal(Hrot.AI.Behaviors.Brains.DroneLinkAction.Fly, Hrot.AI.Behaviors.Brains.DroneLinkPolicy.Decide(_w, drone, ref since, 49.0));
            Assert.Equal(Hrot.AI.Behaviors.Brains.DroneLinkAction.Home, Hrot.AI.Behaviors.Brains.DroneLinkPolicy.Decide(_w, drone, ref since, 50.5));
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            db.TryGetByType(9465, out var t);
            t!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneControlDto { OnLinkLost = Fdp.Toolkit.Tkb.Domain.DroneLinkLossPolicy.Continue });
            Assert.Equal(Hrot.AI.Behaviors.Brains.DroneLinkAction.Fly, Hrot.AI.Behaviors.Brains.DroneLinkPolicy.Decide(_w, drone, ref since, 200.0));
            var authored = _w.CreateEntity();
            _w.AddComponent(authored, new RadioLink { Lost = 1 });
            SimInstant s2 = default;
            Assert.Equal(Hrot.AI.Behaviors.Brains.DroneLinkAction.Fly, Hrot.AI.Behaviors.Brains.DroneLinkPolicy.Decide(_w, authored, ref s2, 100.0));
        }

        /// <summary>
        /// ⭐ <c>CE-13089</c> (D-16) — a launcher's DEFEND (routed to <c>DroneLaunchSwarm</c>) is the ONE neutral Defend order: its Position and SearchRadius
        /// are the swarm's area. 🔴 Red-proof: the radius not read ⇒ 0.
        /// </summary>
        [Fact]
        public void CE13089_ALaunchersDefendOrder_CarriesItsAreaToTheLaunch()
        {
            var opts = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            var defend = System.Text.Json.JsonSerializer.Deserialize<Hrot.AI.Behaviors.Orders.DefendOrder>("{\"Position\":[400,300,0],\"SearchRadius\":250,\"Speed\":2}", opts);
            var block = default(DroneLaunchSwarmBehavior.Blackboard);
            DroneLaunchSwarmBehavior.Resolve(in defend, ref block, _w, Entity.Null);
            Assert.Equal(new Vector3(400, 300, 0), block.Launch.Location);
            Assert.Equal(250f, block.Launch.RadiusM);
        }

        /// <summary>
        /// ⭐ <c>CE-13089</c> (DW-30 / DW-31) — a LAUNCHER launches its whole FPV stock as ONE swarm group running <c>SwarmDefendArea</c>: 6 FPVs ⇒ one group,
        /// 6 drones, the stock 0; asked once; a second launch with nothing left fails. 🔴 Red-proof (compiling mutant): a partial launch ⇒ red.
        /// </summary>
        [Fact]
        public void CE13089_ALauncher_LaunchesItsWholeFpvStockAsOneSwarm()
        {
            var post = Post();
            var a = new Hrot.AI.Behaviors.Brains.DroneLaunchSwarmBehavior.LaunchState { Location = new Vector3(1000f, 0f, 0f), RadiusM = 300f };
            Assert.Equal(Fbt.NodeStatus.Success, Hrot.AI.Behaviors.Brains.DroneLaunchSwarmBehavior.Launch(ref a, post, _w));
            Assert.Equal(0, DroneStocks.CountOf(Stock(post), Fpv));
            Assert.Equal(2, DroneStocks.CountOf(Stock(post), Recon));                       // only the FPVs
            var asked = Asked();
            Assert.Equal(7, asked.Length);
            Assert.Equal(6, asked.Count(r => (long)r.TkbType == Fpv));
            Assert.Equal(Fbt.NodeStatus.Success, Hrot.AI.Behaviors.Brains.DroneLaunchSwarmBehavior.Launch(ref a, post, _w));   // asked once
            Assert.Empty(Asked());
            var b = new Hrot.AI.Behaviors.Brains.DroneLaunchSwarmBehavior.LaunchState { Location = new Vector3(1000f, 0f, 0f), RadiusM = 300f };
            Assert.Equal(Fbt.NodeStatus.Failure, Hrot.AI.Behaviors.Brains.DroneLaunchSwarmBehavior.Launch(ref b, post, _w));
        }

        /// <summary>
        /// ⭐ <c>CE-13295</c> — <c>StationLaunch</c>: a station with two ambulances in stock sends one — asked once (one group, one vehicle linked to it), the stock
        /// falls to 1; a type it does not hold (or more than it holds) fails with nothing changed. 🔴 Red-proof (compiles): <c>Asked</c> not set ⇒ a second ask.
        /// </summary>
        [Fact]
        public void CE13295_AStationLaunches_OneVehicleOfItsStock_AskedOnce()
        {
            var station = Post(fpv: 0, recon: 0);
            _w.SetComponent(station, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto { Entries = new() { new() { Type = TkbEntityTypes.Truck_Ambulance, Count = 2 } } }));
            var block = default(StationLaunchBehavior.Blackboard);
            var order = System.Text.Json.JsonSerializer.Deserialize<StationLaunchParams>("{\"Type\":176}", Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            StationLaunchBehavior.Resolve(in order, ref block, _w, station);

            Assert.Equal(Fbt.NodeStatus.Success, StationLaunchBehavior.Launch(ref block.Launch, station, _w));
            Assert.Equal(1, DroneStocks.CountOf(Stock(station), TkbEntityTypes.Truck_Ambulance));
            var asked = Asked();
            Assert.Equal(2, asked.Length);
            Assert.Single(asked, r => r.TkbType == TkbEntityTypes.Unit_InfantrySquad);
            var vehicle = Assert.Single(asked, r => (long)r.TkbType == TkbEntityTypes.Truck_Ambulance);
            Assert.Contains(vehicle.InitialComponents!, c => c is DroneHqLink);
            Assert.Equal(Fbt.NodeStatus.Success, StationLaunchBehavior.Launch(ref block.Launch, station, _w));
            Assert.Empty(Asked());

            var tooMany = new StationLaunchBehavior.LaunchState { Type = TkbEntityTypes.Truck_Ambulance, Count = 2 };
            var none = new StationLaunchBehavior.LaunchState { Type = TkbEntityTypes.Car_NewsVan, Count = 1 };
            Assert.Equal(Fbt.NodeStatus.Failure, StationLaunchBehavior.Launch(ref tooMany, station, _w));
            Assert.Equal(Fbt.NodeStatus.Failure, StationLaunchBehavior.Launch(ref none, station, _w));
            Assert.Equal(1, DroneStocks.CountOf(Stock(station), TkbEntityTypes.Truck_Ambulance));
        }

        /// <summary>⭐ <c>CE-6704</c> — an order with no type sends the station's first stocked one. 🔴 Red-proof: the default removed ⇒ Failure.</summary>
        [Fact]
        public void CE6704_AStationLaunchWithNoType_SendsItsFirstStockedType()
        {
            var station = Post(fpv: 0, recon: 0);
            _w.SetComponent(station, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto { Entries = new() { new() { Type = TkbEntityTypes.Truck_Ambulance, Count = 2 } } }));
            var block = default(StationLaunchBehavior.Blackboard);
            var order = default(StationLaunchParams);
            StationLaunchBehavior.Resolve(in order, ref block, _w, station);

            Assert.Equal(Fbt.NodeStatus.Success, StationLaunchBehavior.Launch(ref block.Launch, station, _w));
            Assert.Equal(1, DroneStocks.CountOf(Stock(station), TkbEntityTypes.Truck_Ambulance));
        }

        /// <summary>
        /// ⭐ <c>CE-18114</c> (tutorial, the Living City showcase) — a STATION's launched group is a car and its crew, never an infantry squad: at the hand-over it gets <c>InertSop</c>, as a boat wave
        /// does (CE-13122); a drone post's group keeps its type's SOP. 🔴 Red-proof: the station test dropped ⇒ no SOP order (live: the squad SOP's SquadHold took the police car off its EmergencyRun).
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE18114_AStationsGroup_GetsNoInfantryDrill_ADronePostsKeepsIts(bool isStation)
        {
            const long StationType = 9471, Van = 9472;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var st = new Fdp.Interfaces.TkbTemplate("post", StationType);
            if (isStation) st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { BayForwardM = 3.5f });
            st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto { LaunchForwardM = 3.5f });
            db.Register(st);
            db.Register(new Fdp.Interfaces.TkbTemplate("test van", Van));
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _w.Bus.RegisterManaged<AssignSopEvent>();
            var post = Post(fpv: 0, recon: 0);
            _w.AddComponent(post, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)StationType });
            _w.SetComponent(post, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto { Entries = new() { new() { Type = Van, Count = 1 } } }));
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Van, 1) }, "", ""));
            Entity group = Entity.Null;
            foreach (var r in Asked())
            {
                var e = Create(r);
                if (!IsGroup(r)) continue;
                group = e;
                Assert.Equal(isStation ? TkbEntityTypes.Unit_PolicePatrol : TkbEntityTypes.Unit_InfantrySquad, (long)r.TkbType);   // ⭐ CE-13439
            }

            new DroneStrikeGroupSystem().Execute(_w, 0.1f);
            _w.Bus.SwapBuffers();
            var sops = _w.Bus.ReadManaged<AssignSopEvent>().ToArray();
            if (!isStation) { Assert.Empty(sops); return; }
            var sop = Assert.Single(sops);
            Assert.Equal((group, BehaviorNames.InertSop, BehaviorOrigin.Superior), (sop.Entity, sop.BehaviorName, sop.Origin));
        }

        /// <summary>⭐ <c>CE-13439</c> — a civil station's group is its service's crew, never an infantry squad, and every crew type is a civil DIS unit of the real catalogue.
        /// 🔴 Red-proofs: the station's service ignored (one type for all) · a crew type left military.</summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Tkb.Domain.EmergencyService.Police, TkbEntityTypes.Unit_PolicePatrol)]
        [InlineData(Fdp.Toolkit.Tkb.Domain.EmergencyService.ArmedResponse, TkbEntityTypes.Unit_PolicePatrol)]
        [InlineData(Fdp.Toolkit.Tkb.Domain.EmergencyService.Fire, TkbEntityTypes.Unit_FireCrew)]
        [InlineData(Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance, TkbEntityTypes.Unit_AmbulanceCrew)]
        [InlineData(Fdp.Toolkit.Tkb.Domain.EmergencyService.News, TkbEntityTypes.Unit_NewsCrew)]
        public void CE13439_AStationsGroup_IsItsServicesCivilCrew(Fdp.Toolkit.Tkb.Domain.EmergencyService service, long crew)
        {
            const long StationType = 9473;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var st = new Fdp.Interfaces.TkbTemplate("station", StationType);
            st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { Service = service });
            db.Register(st);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var post = Post(fpv: 0, recon: 0);
            _w.AddComponent(post, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)StationType });
            Assert.Equal(crew, DroneStrikeGroups.GroupTypeFor(_w, post));

            var catalogue = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(catalogue);
            var type = catalogue.GetByType(crew);
            Assert.Equal(DisCodes.Kind.Unit, type.DisType.Kind);
            Assert.True(type.DisType.Category >= DisCodes.UnitCategory.CivilFirst, $"{type.Name}: DIS category {type.DisType.Category} is military");
        }

        /// <summary>
        /// ⭐ <c>CE-3921</c> (Urban Incident §19.2) — a station's AIRCRAFT starts at its roof pad (the pad's local point, <c>HeightM</c> above the station), its
        /// vehicle at the bay; a group of aircraft only starts at the pad too. 🔴 Red-proof (compiles): <c>Launch</c> ignoring the pad ⇒ the helicopter at the bay.
        /// </summary>
        [Fact]
        public void CE3921_AStationsAircraft_StartsAtThePad_ItsVehicleAtTheBay()
        {
            const long StationType = 9467, Heli = 9468, Van = 9469;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var st = new Fdp.Interfaces.TkbTemplate("pad station", StationType);
            st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { BayForwardM = 3.5f, Pad = new() { ForwardM = 2f, LeftM = -10f, HeightM = 10f } });
            st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto { LaunchForwardM = 3.5f });
            db.Register(st);
            var heli = new Fdp.Interfaces.TkbTemplate("test heli", Heli);
            heli.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.LocomotionDto { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            db.Register(heli);
            var van = new Fdp.Interfaces.TkbTemplate("test van", Van);
            van.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.LocomotionDto { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled });
            db.Register(van);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var station = Post(fpv: 0, recon: 0);   // at (100, 100, 0), facing +x
            _w.AddComponent(station, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)StationType });
            _w.SetComponent(station, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto
            {
                Entries = new() { new() { Type = Heli, Count = 2 }, new() { Type = Van, Count = 1 } },
            }));
            static Vector3 At(EntityCreationRequest r) => ((SimTransform)r.InitialComponents!.Single(c => c is SimTransform)).Position;
            var bay = new Vector3(103.5f, 100f, 0f);
            var pad = new Vector3(102f, 90f, 10f);   // 2 m ahead, 10 m to its right, 10 m up

            Assert.True(DroneStrikeGroups.Request(_w, station, new[] { (Heli, 1), (Van, 1) }, "", ""));
            var mixed = Asked();
            var h = At(mixed.Single(r => (long)r.TkbType == Heli));
            var v = At(mixed.Single(r => (long)r.TkbType == Van));
            Assert.Equal((pad.X, pad.Z), (h.X, h.Z));
            Assert.InRange(h.Y, pad.Y - 2f, pad.Y + 2f);   // side by side at its point
            Assert.Equal((bay.X, bay.Z), (v.X, v.Z));
            Assert.InRange(v.Y, bay.Y - 2f, bay.Y + 2f);
            Assert.Equal(bay, At(mixed.Single(IsGroup)));

            Assert.True(DroneStrikeGroups.Request(_w, station, new[] { (Heli, 1) }, "", ""));
            var air = Asked();
            Assert.Equal(pad, At(air.Single(r => (long)r.TkbType == Heli)));
            Assert.Equal(pad, At(air.Single(IsGroup)));
        }

        /// <summary>
        /// ⭐ <c>CE-3922</c> (R-3151) — the SimHost's <c>FindPadSurface</c> places a station's pad at the surface under it, asked from above: 7 m on its building's roof,
        /// the ground where nothing stands — never at the anchor's (street) height. 🔴 Red-proof (compiles): the generator placing at the anchor's height ⇒ 0 on the roof.
        /// </summary>
        [Theory]
        [InlineData(-10f, 7f)]    // 10 m to its right: on the roof
        [InlineData(30f, 0f)]     // 30 m to its left: bare ground
        public void CE3922_ThePadQuery_AnswersTheSurfaceUnderThePad(float left, float surface)
        {
            var (station, _) = RoofStation(left);
            _w.SetSingletonManaged(Town());   // the SimHost's world holds the terrain
            var template = Fdp.Toolkit.Spatial.Eqs.FindPadSurface.Build(null!);
            var sensor = new Fdp.Toolkit.Spatial.Eqs.EqsSensor { ContextSlot0 = station };
            var results = new Fdp.Toolkit.Spatial.Eqs.EqsResult[template.MaxCandidates];
            Assert.Equal(1, template.Generator.Generate(station, ref sensor, _w, results));
            Assert.Equal(100f + left, results[0].PositionY, 3);
            Assert.Equal(surface, results[0].PositionZ, 2);
        }

        /// <summary>
        /// ⭐ <c>CE-3922</c> — <c>StationLaunch</c> of an aircraft ASKS first and launches at the answer (the brain's world holds no terrain); with no answer for
        /// <c>PadWaitSeconds</c> it launches at the type's pad height; the sensor is gone either way.
        /// </summary>
        [Theory]
        [InlineData(true, 7f)]
        [InlineData(false, 10f)]
        public void CE3922_AnAircraftLaunch_WaitsForThePadsSurface_ThenFallsBack(bool answered, float height)
        {
            var (station, heli) = RoofStation(-10f);
            var block = new StationLaunchBehavior.LaunchState { Type = heli, Count = 1 };
            _w.SetSingleton(new GlobalTime { TotalTime = 10.0 });
            Assert.Equal(Fbt.NodeStatus.Running, StationLaunchBehavior.Launch(ref block, station, _w));
            Assert.Empty(Asked());
            var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(_w, station, StationLaunchBehavior.PadSite);
            Assert.Equal(Fdp.Toolkit.Spatial.Eqs.FindPadSurface.BlueprintId, _w.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(child).BlueprintId);
            if (answered)
            {
                var b = new Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer { Count = 1, LastUpdateTick = 1 };
                b.GetSpanRW()[0] = new Fdp.Toolkit.Spatial.Eqs.EqsResult { PositionX = 100f, PositionY = 90f, PositionZ = 7f };
                _w.SetComponent(child, b);
            }
            else
            {
                Assert.Equal(Fbt.NodeStatus.Running, StationLaunchBehavior.Launch(ref block, station, _w));
                _w.SetSingleton(new GlobalTime { TotalTime = 10.0 + StationLaunchBehavior.PadWaitSeconds });
            }
            Assert.False(_w.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>());
            Assert.Equal(Fbt.NodeStatus.Success, StationLaunchBehavior.Launch(ref block, station, _w));
            var at = ((SimTransform)Asked().Single(r => (long)r.TkbType == heli).InitialComponents!.Single(c => c is SimTransform)).Position;
            Assert.Equal(90f, at.Y, 3);
            Assert.Equal(height, at.Z, 2);
            ((EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_w).GetCommandBuffer()).Playback(_w);
            Assert.False(_w.IsAlive(child));
        }

        /// <summary>A station at (100, 100) with a roof pad <paramref name="left"/> m to its left and one helicopter in stock.</summary>
        private (Entity Station, long Heli) RoofStation(float left)
        {
            const long StationType = 9470, Heli = 9471;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var st = new Fdp.Interfaces.TkbTemplate("roof station", StationType);
            st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { Pad = new() { LeftM = left, HeightM = 10f } });
            db.Register(st);
            var heli = new Fdp.Interfaces.TkbTemplate("test heli", Heli);
            heli.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.LocomotionDto { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            db.Register(heli);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var station = Post(fpv: 0, recon: 0);   // at (100, 100, 0), facing +x: its right is -y
            _w.AddComponent(station, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)StationType });
            _w.SetComponent(station, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto { Entries = new() { new() { Type = Heli, Count = 1 } } }));
            return (station, Heli);
        }

        /// <summary>A building 90..110 x 80..95: two storeys of 3.5 m, a flat roof.</summary>
        private static Fdp.Toolkit.Terrain.TerrainWorld Town()
        {
            const string walls = """
                [ { "from": [0,0], "to": [20,0], "thickness": 0.3, "material": "brick" }, { "from": [20,0], "to": [20,15], "thickness": 0.3, "material": "brick" },
                  { "from": [20,15], "to": [0,15], "thickness": 0.3, "material": "brick" }, { "from": [0,15], "to": [0,0], "thickness": 0.3, "material": "brick" } ]
                """;
            return Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                { "type": "FeatureCollection", "features": [ { "type": "Feature", "properties": { "kind": "building", "label": "hospital",
                  "building": { "footprint": [[0,0],[20,0],[20,15],[0,15]], "roof": "flat", "storeys": [ { "height": 3.5, "walls": WALLS }, { "height": 3.5, "walls": WALLS } ] } },
                  "geometry": { "type": "Point", "coordinates": [90, 80] } } ] }
                """.Replace("WALLS", walls), "town");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13315</c> (Urban Incident §21.4) — a station under a <c>SupportCommand</c> HQ hands its launched group to the HQ; a station under anyone else
        /// keeps it. 🔴 Red-proof (compiles): <c>HeadquartersOf</c> returning the station ⇒ the group stays under the station ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13315_AStationUnderTheDispatchHq_HandsItsLaunchedGroupToIt(bool isHq)
        {
            _w.RegisterComponent<Fdp.Core.CommandHierarchy.UnitSubordinate>();
            const long StationType = 9466;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("test station", StationType);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto());
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var hq = _w.CreateEntity();
            _w.AddComponent(hq, new BehaviorState { ActiveBehaviorHash = Fdp.Toolkit.Behavior.BehaviorHash.FromName(isHq ? BehaviorNames.SupportCommand : BehaviorNames.MoveToLocation) });
            var station = Post(fpv: 2);
            _w.AddComponent(station, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)StationType });
            _w.AddComponent(station, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = hq });
            var sys = new DroneStrikeGroupSystem();
            Assert.True(DroneStrikeGroups.Request(_w, station, new[] { (Fpv, 1) }, "", ""));
            var asked = Asked();
            var group = Create(asked[0]);
            Create(asked[1]);
            _w.Bus.SwapBuffers();
            sys.Execute(_w, 0.1f);
            _w.Bus.SwapBuffers();
            var assign = _w.Bus.Read<CmdAssignSubordinate>().ToArray();
            Assert.Contains(assign, a => a.Subordinate == group && a.Commander == (isHq ? hq : station));
        }

        /// <summary>
        /// ⭐ <c>CE-2622</c> (PLAN_Living_City D-25) — a STATION's launched group settles UNDER the station (its vehicles under the group, as every group); a drone
        /// post's group is under nobody. 🔴 Red-proof: the station test dropped ⇒ no group-to-station assignment ⇒ red.
        /// </summary>
        [Fact]
        public void CE2622_AStationsLaunchedGroup_SettlesUnderTheStation_ADronePostsDoesNot()
        {
            var station = Post(fpv: 2);
            const long StationType = 9466;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("test station", StationType);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto());
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _w.AddComponent(station, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)StationType });
            var sys = new DroneStrikeGroupSystem();
            Assert.True(DroneStrikeGroups.Request(_w, station, new[] { (Fpv, 1) }, "", ""));
            var asked = Asked();
            var group = Create(asked[0]);
            var vehicle = Create(asked[1]);
            _w.Bus.SwapBuffers();
            sys.Execute(_w, 0.1f);
            _w.Bus.SwapBuffers();
            var assign = _w.Bus.Read<CmdAssignSubordinate>().ToArray();
            Assert.Contains(assign, a => a.Subordinate == vehicle && a.Commander == group);
            Assert.Contains(assign, a => a.Subordinate == group && a.Commander == station);

            var post = Post(fpv: 2);
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 1) }, "", ""));
            var asked2 = Asked();
            var group2 = Create(asked2[0]);
            Create(asked2[1]);
            _w.Bus.SwapBuffers();
            sys.Execute(_w, 0.1f);
            _w.Bus.SwapBuffers();
            Assert.DoesNotContain(_w.Bus.Read<CmdAssignSubordinate>().ToArray(), a => a.Subordinate == group2);
        }

        /// <summary>
        /// ⭐⭐ DW-28 — TWO requests ⇒ TWO groups at once: nothing is assigned while they do not exist here; once they do, each group gets ITS drones (and only its) and its
        /// play, and the wait is over. 🔴 Red-proof: assigning without waiting for every drone ⇒ red.
        /// </summary>
        [Fact]
        public void CE13088_TwoRequests_TwoGroupsAtOnce_EachGivenItsOwnDronesAndPlayOnceTheyExist()
        {
            var post = Post();
            var sys = new DroneStrikeGroupSystem();
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 2) }, "DroneStrike", "{\"Target\":1}"));
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 1) }, "DroneStrike", "{\"Target\":2}"));
            Assert.Equal(3, DroneStocks.CountOf(Stock(post), Fpv));
            var asked = Asked();
            Assert.Equal(5, asked.Length);
            sys.Execute(_w, 0.1f);
            Assert.Equal(0, sys.Assigned);

            // the first group and only one of its drones arrive: still waiting
            var g1 = Create(asked[0]);
            var d1 = Create(asked[1]);
            sys.Execute(_w, 0.1f);
            Assert.Equal(0, sys.Assigned);
            var d2 = Create(asked[2]);
            var g2 = Create(asked[3]);
            var d3 = Create(asked[4]);
            _w.Bus.SwapBuffers();
            sys.Execute(_w, 0.1f);
            Assert.Equal(2, sys.Assigned);
            Assert.False(_w.HasManagedComponent<PendingStrikeGroups>(post));
            _w.Bus.SwapBuffers();
            var assign = _w.Bus.Read<CmdAssignSubordinate>().ToArray();
            Assert.Equal(3, assign.Length);
            Assert.Contains(assign, a => a.Subordinate == d1 && a.Commander == g1);
            Assert.Contains(assign, a => a.Subordinate == d2 && a.Commander == g1);
            Assert.Contains(assign, a => a.Subordinate == d3 && a.Commander == g2);
            var plays = _w.Bus.ReadManaged<AssignBehaviorEvent>().ToArray();
            Assert.Equal("{\"Target\":1}", plays.Single(p => p.Entity == g1).JsonParams);
            Assert.Equal("{\"Target\":2}", plays.Single(p => p.Entity == g2).JsonParams);
        }

        /// <summary>
        /// ⭐ <c>CE-13122</c> (📌 sr-raid-opposed) — a BOAT WAVE's group settles with an inert SOP (a unit of boats has no infantry squad SOP: the default one reacted to a beach sentry and
        /// gave the RHIBs a man's orders); a drone strike group gets none. 🔴 Red-proof: the wave test dropped ⇒ no SOP for the wave ⇒ red.
        /// </summary>
        [Fact]
        public void CE13122_ABoatWavesGroup_SettlesWithAnInertSop_ADroneGroupWithNone()
        {
            if (!_w.Bus.IsRegisteredManaged<AssignSopEvent>()) _w.Bus.RegisterManaged<AssignSopEvent>();
            var post = Post();
            var sys = new DroneStrikeGroupSystem();
            var stock = Stock(post);
            DroneStrikeGroups.Launch(_w, post, 7001, null, ref stock, "Raider Ship W1", new[] { "Raider Ship W1 RHIB 1" }, new[] { Fpv }, null, "BoatWave", "{}");
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 1) }, "DroneStrike", "{\"Target\":1}"));
            foreach (var r in Asked()) Create(r);
            _w.Bus.SwapBuffers();
            sys.Execute(_w, 0.1f);
            _w.Bus.SwapBuffers();
            var sops = _w.Bus.ReadManaged<AssignSopEvent>().ToArray();
            var wave = sops.Single();                                                                   // ★ one: the wave's, never the drone group's
            Assert.Equal(BehaviorNames.InertSop, wave.BehaviorName);
            Assert.Equal("Raider Ship W1", (string)_w.GetComponentRO<EntityInfo>(wave.Entity).Name);
            Assert.Equal(BehaviorOrigin.Superior, wave.Origin);
        }

        /// <summary>⭐ DW-29 — drones that never came within the wait go back into the stock (the ones that did are not counted twice).</summary>
        [Fact]
        public void CE13088_DronesThatNeverCame_GoBackIntoTheStock()
        {
            var post = Post(fpv: 4);
            var sys = new DroneStrikeGroupSystem();
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 3) }, "DroneStrike", "{}"));
            var asked = Asked();
            Create(asked[1]);   // one drone came, the group and two did not
            _w.SetSingleton(new GlobalTime { TotalTime = DroneStrikeGroupSystem.GiveUpSeconds + 1 });
            sys.Execute(_w, 0.1f);
            Assert.Equal(3, DroneStocks.CountOf(Stock(post), Fpv));
            Assert.False(_w.HasManagedComponent<PendingStrikeGroups>(post));
        }

        /// <summary>
        /// ⭐⭐ DW-29 — an UNUSED drone back home (alive, on the ground, near the launch point, after it has flown) goes back into the stock and is removed; one that has not
        /// flown, one far away and a wreck stay as they are. 🔴 Red-proof: the "has flown" test dropped ⇒ a freshly created drone is taken back at once ⇒ red.
        /// </summary>
        [Fact]
        public void CE13088_AnUnusedDroneLandingHome_GoesBackIntoTheStock()
        {
            var post = Post(fpv: 2);
            var sys = new DroneStrikeGroupSystem();
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 2) }, "", ""));
            var asked = Asked();
            var fresh = Create(asked[1]);
            var back = Create(asked[2]);
            sys.Execute(_w, 0.1f);
            Assert.Equal(0, Stock(post).Recovered);   // nothing has flown yet
            Assert.True(_w.IsAlive(fresh));

            _w.SetComponent(back, new DroneBattery { Remaining01 = 0.7f });   // it flew and came back
            var far = Create(asked[1]);
            _w.SetComponent(far, new DroneBattery { Remaining01 = 0.7f });
            _w.SetComponent(far, new SimTransform { Position = new Vector3(400f, 100f, 0f), Rotation = Quaternion.Identity });
            var wreck = Create(asked[1]);
            _w.SetComponent(wreck, new DroneBattery { Remaining01 = 0.7f });
            _w.SetComponent(wreck, new Health { Current = 0f, Max = 10f });
            sys.Execute(_w, 0.1f);
            Assert.Equal(1, sys.Recovered);
            Assert.Equal(1, DroneStocks.CountOf(Stock(post), Fpv));
            Assert.Equal(1, Stock(post).Recovered);
            Assert.False(_w.IsAlive(back));
            Assert.True(_w.IsAlive(far) && _w.IsAlive(wreck) && _w.IsAlive(fresh));
        }

        /// <summary>
        /// ⭐ DW-29 — a strike group with no live drone left DISSOLVES; one with a drone still alive does not; a unit that is not a strike group (an authored squad) is never
        /// touched, even with no live member. 🔴 Red-proof: the name check dropped ⇒ the authored squad dissolves ⇒ red.
        /// </summary>
        [Fact]
        public void CE13088_AStrikeGroupWithNoLiveDrone_Dissolves()
        {
            var post = Post();
            var sys = new DroneStrikeGroupSystem();
            Entity Unit(string name, Entity member)
            {
                var g = _w.CreateEntity();
                _w.AddComponent(g, new TkbIdentity { TkbType = (TkbTypeId)TkbEntityTypes.Unit_InfantrySquad });
                _w.AddComponent(g, new EntityInfo { Name = name, ForceId = ForceId.Friend });
                var roster = new UnitRoster();
                roster.SubordinateEntities[0] = member;
                roster.Count = 1;
                _w.AddComponent(g, roster);
                return g;
            }
            var dead = _w.CreateEntity();
            var live = _w.CreateEntity();
            _w.DestroyEntity(dead);
            var spent = Unit("Post strike 1", dead);
            var flying = Unit("Post strike 2", live);
            var authored = Unit("Second squad", dead);
            sys.Execute(_w, 0.1f);
            Assert.Equal(1, sys.Dissolved);
            Assert.False(_w.IsAlive(spent));
            Assert.True(_w.IsAlive(flying) && _w.IsAlive(authored));
            Assert.True(DroneStrikeGroups.IsStrikeGroupName("Post strike 12"));
            Assert.False(DroneStrikeGroups.IsStrikeGroupName("Post strike team"));
        }

        /// <summary>
        /// ⭐ §12.2 slice ③ (CE-13027 → CE-13088) — a damaged HQ launches nothing until its repair time has passed since it was first damaged; a destroyed one never.
        /// 🔴 Red-proof: the repair test dropped ⇒ the damaged post launches ⇒ red.
        /// </summary>
        [Fact]
        public void CE13088_ADamagedHq_LaunchesNothingUntilRepaired()
        {
            var post = Post();
            var type = new Fdp.Toolkit.Tkb.Domain.DroneHqDto { RepairSeconds = 120f };
            Assert.True(DroneHqs.CanLaunch(_w, post, 10.0, type));
            _w.SetComponent(post, new Health { Current = 500f, Max = 800f, StateSince = 100.0 });
            Assert.False(DroneHqs.CanLaunch(_w, post, 150.0, type));
            Assert.True(DroneHqs.CanLaunch(_w, post, 221.0, type));
            Assert.True(DroneHqs.CanLaunch(_w, post, 150.0, null));   // a launcher with no HQ data: while it stands
            _w.SetComponent(post, new Health { Current = 0f, Max = 800f, StateSince = 100.0 });
            Assert.False(DroneHqs.CanLaunch(_w, post, 900.0, type));
        }

        /// <summary>⭐⭐ R-2084 — a steady frame (drones in the air, a group flying, nothing pending) allocates nothing.</summary>
        [Fact]
        public void CE13088_ASteadyFrame_AllocatesNothing()
        {
            var post = Post();
            var sys = new DroneStrikeGroupSystem();
            Assert.True(DroneStrikeGroups.Request(_w, post, new[] { (Fpv, 2) }, "DroneStrike", "{}"));
            foreach (var r in Asked()) Create(r);
            sys.Execute(_w, 0.1f);
            for (int i = 0; i < 5; i++) sys.Execute(_w, 0.1f);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 50; i++) sys.Execute(_w, 0.1f);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        // ── ⭐ CE-13090 (Drone_War §14.11 DW-31) — any platform launches ─────────────────────────────────────────────────────────────────────────────────

        private Entity Carrier(bool airborne)
        {
            var e = Post(fpv: 4, recon: 0);
            _w.SetComponent(e, new SimTransform { Position = new Vector3(2_000f, 0f, 60f), Rotation = Quaternion.Identity });
            _w.SetComponent(e, new EntityInfo { Name = "Helicopter", ForceId = ForceId.Friend });
            _w.AddComponent(e, new FlightState { Airborne = airborne ? (byte)1 : (byte)0 });
            _w.AddComponent(e, new SimVelocity { Linear = new Vector3(30f, 0f, 0f) });
            return e;
        }

        /// <summary>
        /// ⭐⭐ DW-31 — a FLYING platform releases its drones IN THE AIR: under it (<see cref="DroneStrikeGroups.DropBelowM"/>), at its velocity; the group still forms at the
        /// platform. 🔴 Red-proof: the flight test dropped (every platform launches as on the ground) ⇒ the drones sit 6 m ahead at the heli's height with no velocity ⇒ red.
        /// </summary>
        [Fact]
        public void CE13090_AFlyingPlatform_ReleasesItsDronesUnderIt_AtItsSpeed()
        {
            var heli = Carrier(airborne: true);
            Assert.True(DroneStrikeGroups.Request(_w, heli, new[] { (Fpv, 4) }, "SwarmDefendArea", "{}"));
            Assert.Equal(0, DroneStocks.CountOf(Stock(heli), Fpv));
            var drones = Asked().Where(r => r.TkbType != TkbEntityTypes.Unit_InfantrySquad).ToArray();
            Assert.Equal(4, drones.Length);
            foreach (var d in drones)
            {
                var at = ((SimTransform)d.InitialComponents!.Single(c => c is SimTransform)).Position;
                Assert.Equal(60f - DroneStrikeGroups.DropBelowM, at.Z, 3);
                Assert.InRange(MathF.Abs(at.X - 2_000f), 0f, 0.01f);   // under it, side by side
                Assert.Equal(new Vector3(30f, 0f, 0f), ((SimVelocity)d.InitialComponents!.Single(c => c is SimVelocity)).Linear);
            }
        }

        /// <summary>⭐ DW-31 — the same carrier ON ITS GEAR launches as a truck does: beside it, ahead, with no velocity given.</summary>
        [Fact]
        public void CE13090_APlatformOnTheGround_ReleasesItsDronesBesideIt()
        {
            var heli = Carrier(airborne: false);
            Assert.True(DroneStrikeGroups.Request(_w, heli, new[] { (Fpv, 2) }, "SwarmDefendArea", "{}"));
            foreach (var d in Asked().Where(r => r.TkbType != TkbEntityTypes.Unit_InfantrySquad))
            {
                Assert.InRange(Vector3.Distance(((SimTransform)d.InitialComponents!.Single(c => c is SimTransform)).Position, new Vector3(2_006f, 0f, 60f)), 0f, 2f);
                Assert.DoesNotContain(d.InitialComponents!, c => c is SimVelocity);
            }
        }

        // ── CE-19028: out of a hatch (📄 docs/designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md §3a) ─────────────────────────────────

        private const long HatchBoat = 990161;
        private readonly Fdp.Toolkit.Behavior.Systems.VehicleOpeningsSystem _openings = new();
        private readonly DroneStrikeGroupSystem _groups = new();
        private double _t;
        private readonly System.Collections.Generic.List<(Entity Group, double At)> _given = new();

        /// <summary>A crewless boat (one cargo station) with a hatch at (1.25, 0, 0.42) that opens in 3 s, two drones per launch, 2 s apart.</summary>
        private Entity Boat(int fpv = 4)
        {
            _w.RegisterComponent<PassengerBuffer>();
            _w.RegisterComponent<CarrierSeats>();
            _w.RegisterComponent<VehicleOpenings>();
            _w.RegisterComponent<NetworkAuthority>();
            _w.RegisterComponent<LocomotionChannel>();
            _w.RegisterEvent<OpeningRequestEvent>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("Hatch boat", HatchBoat) { DisType = new DISEntityType { Kind = 1, Domain = 3, Category = 50 } };
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto { ReleaseOpening = 4, PerLaunch = 2, ReleaseGapSeconds = 2f });
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings = new() { new() { Id = 4, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Hatch, OpenSeconds = 3f, HingeX = 1.25f, HingeZ = 0.42f } },
            });
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 0 });
            var b = Post(fpv, 0);
            _w.AddComponent(b, new TkbIdentity { TkbType = (TkbTypeId)HatchBoat });
            _w.AddComponent(b, new PassengerBuffer());
            _w.AddComponent(b, new SimVelocity());
            var seats = new CarrierSeats { SeatCount = 1 };
            seats.Roles[0] = SeatRole.Station;
            _w.AddComponent(b, seats);
            return b;
        }

        /// <summary>One 0.1 s tick: the boat's brain, the group system, the hatch, then what was asked for is created and every flying drone climbs 3 m/s.</summary>
        private System.Collections.Generic.List<Entity> Tick(Entity boat, ref DroneLaunchSwarmBehavior.LaunchState order, out Fbt.NodeStatus status, bool create = true)
        {
            _t += 0.1;
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = _t });
            status = DroneLaunchSwarmBehavior.Launch(ref order, boat, _w);
            _groups.Execute(_w, 0.1f);
            _w.Bus.SwapBuffers();
            _openings.Execute(_w, 0.1f);
            foreach (var a in _w.Bus.ReadManaged<AssignBehaviorEvent>().ToArray()) _given.Add((a.Entity, _t));   // it takes its play up some frames later
            foreach (var (g, at) in _given) if (_t >= at + 0.45 && !_w.HasComponent<BehaviorState>(g)) _w.AddComponent(g, new BehaviorState { ActiveBehaviorHash = 77 });
            var made = new System.Collections.Generic.List<Entity>();
            foreach (var r in _w.Bus.ReadManaged<EntityCreationRequest>().ToArray())
            {
                if (!create && r.TkbType != TkbEntityTypes.Unit_InfantrySquad) continue;
                var e = Create(r);
                if (r.TkbType == TkbEntityTypes.Unit_InfantrySquad) continue;
                _w.AddComponent(e, new LocomotionChannel());
                made.Add(e);
            }
            foreach (var d in _w.Query().With<DroneHqLink>().With<LocomotionChannel>().Build())
                if (_w.GetComponentRO<LocomotionChannel>(d).ActiveAction != 0) _w.GetComponentRW<SimTransform>(d).Position.Z += 0.3f;
            return made;
        }

        private static DroneLaunchSwarmBehavior.LaunchState Order(float x) => new() { Location = new Vector3(x, 0f, 0f), RadiusM = 50f };

        /// <summary>
        /// ⭐⭐ <c>CE-19028</c> — a launch out of a hatch: nothing before the hatch is fully open; each drone is born IN the hatch, rising; never two within the pause nor while the
        /// last is within 3 m; the stock falls one by one; the group gets its play only when both are clear, the order is Success only then; the hatch shuts; the same order again
        /// releases the next two as a second group; an empty stock fails. 🔴 Red-proof: the hatch not waited for · the clear test dropped · Success when asked.
        /// </summary>
        [Fact]
        public void CE19028_ALaunchOutOfAHatch_OpensIt_ReleasesOneByOne_AndIsDoneAtTheHandover()
        {
            var boat = Boat();
            for (int launch = 0; launch < 2; launch++)
            {
                double t0 = _t;
                var order = Order(launch == 0 ? -300f : 300f);
                var bornAt = new System.Collections.Generic.List<double>();
                Entity last = Entity.Null;
                Fbt.NodeStatus status = default;
                double done = 0;
                while (_t < t0 + 30 && done == 0)
                {
                    var lastZ = last.IsNull ? float.MaxValue : _w.GetComponentRO<SimTransform>(last).Position.Z;
                    var made = Tick(boat, ref order, out status);
                    Assert.NotEqual(Fbt.NodeStatus.Failure, status);
                    Assert.True(made.Count <= 1, "never two at once");
                    if (made.Count == 1)
                    {
                        var o = _w.GetComponentRO<VehicleOpenings>(boat);
                        Assert.True(o.ProgressAt(0, 3f, _t) >= 1f, "the hatch is fully open first");
                        Assert.True(lastZ >= 0.42f + HatchReleases.ClearM, $"the last one is clear ({lastZ})");
                        var at = _w.GetComponentRO<SimTransform>(made[0]).Position.AsVector3;
                        Assert.True(Vector3.Distance(at, new Vector3(101.25f, 100f, 0.42f)) < 0.01f, $"born in the hatch ({at})");
                        bornAt.Add(_t);
                        last = made[0];
                        Assert.Equal(4 - launch * 2 - bornAt.Count, DroneStocks.CountOf(Stock(boat), Fpv));
                    }
                    if (status == Fbt.NodeStatus.Success)
                    {
                        done = _t;
                        Assert.True(_w.HasComponent<BehaviorState>(_given[launch].Group), "done only once the group RUNS its play, not when it was sent");
                    }
                }
                Assert.True(done > 0, "the order ends");
                Assert.Equal(2, bornAt.Count);
                Assert.True(bornAt[1] - bornAt[0] >= 1.95, $"the pause ({bornAt[1] - bornAt[0]})");
                Assert.True(_w.GetComponentRO<SimTransform>(last).Position.Z >= 0.42f + HatchReleases.ClearM, "the last one is clear at the handover");
                Assert.Equal(launch + 1, _groups.Assigned);
                Assert.False(HatchReleases.UnderWay(_w, boat));
                for (int i = 0; i < 40; i++) Tick(boat, ref order, out _);
                Assert.Equal(0f, _w.GetComponentRO<VehicleOpenings>(boat).ProgressAt(0, 3f, _t));   // shut
            }
            var none = Order(0f);
            Tick(boat, ref none, out var s);
            Assert.Equal(Fbt.NodeStatus.Failure, s);
        }

        /// <summary>
        /// ⭐ <c>CE-19028</c> — a moving boat opens nothing; a boat lost after the first drone: that one gets the play, the rest stay with the boat; a drone asked for that never
        /// comes is the stock's again and the launch fails. 🔴 Red-proof: each branch of <c>HatchReleases.Step</c> dropped.
        /// </summary>
        [Fact]
        public void CE19028_ABoatThatMoves_IsLost_OrWhoseDroneNeverComes()
        {
            var boat = Boat();
            var order = Order(300f);
            _w.SetComponent(boat, new SimVelocity { Linear = new Vector3(5f, 0f, 0f) });
            for (int i = 0; i < 60; i++) Assert.Empty(Tick(boat, ref order, out _));
            Assert.False(_w.HasComponent<VehicleOpenings>(boat) && _w.GetComponentRO<VehicleOpenings>(boat).IsOpenOrOpening(0));
            _w.SetComponent(boat, new SimVelocity());
            int made = 0;
            for (int i = 0; i < 60 && made == 0; i++) made += Tick(boat, ref order, out _).Count;
            Assert.Equal(1, made);
            _w.SetComponent(boat, new Health { Current = 0f, Max = 800f });
            for (int i = 0; i < 30; i++) Assert.Empty(Tick(boat, ref order, out _));
            Assert.Equal(1, _groups.Assigned);
            Assert.Equal(3, DroneStocks.CountOf(Stock(boat), Fpv));

            _w.SetComponent(boat, new Health { Current = 800f, Max = 800f });
            var again = Order(300f);
            var status = Fbt.NodeStatus.Running;
            bool taken = false;
            for (int i = 0; i < 400 && status != Fbt.NodeStatus.Failure; i++) { Tick(boat, ref again, out status, create: false); taken |= DroneStocks.CountOf(Stock(boat), Fpv) == 2; }
            Assert.True(taken, "one was asked for");
            Assert.Equal(Fbt.NodeStatus.Failure, status);
            Assert.Equal(3, DroneStocks.CountOf(Stock(boat), Fpv));
            Assert.Equal(1, _groups.Assigned);
        }
    }
}
