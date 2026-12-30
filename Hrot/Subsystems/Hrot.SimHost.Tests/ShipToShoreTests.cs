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
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Squad.Command;
using Fdp.Toolkit.Squad.Components;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13111</c> / <c>CE-13112</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §10.11; D-1 / D-2 approved by the user <c>2026-12-22</c>) — SHIP TO SHORE:
    /// a ship answers a Lift from the unit under it with ONE boat per stowed squad of that unit, the squad's men created IN it and named as the squad's own, the
    /// squad's marker gone; the wave sends each boat to the lane and home once its squad is out; an empty boat back home goes into the stock (one just launched
    /// never); the landing force asks for the lift once and is done when every squad is out of its boat.
    /// </summary>
    public sealed class ShipToShoreTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private const long SquadType = 7302, Man = 7401;
        private static readonly Vector3 Lane = new(300f, 712f, 0f);

        public ShipToShoreTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<EntityInfo>();
            _w.RegisterComponent<NetworkIdentity>();
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<DroneStock>();
            _w.RegisterComponent<DroneHqLink>();
            _w.RegisterComponent<UnitRoster>();
            _w.RegisterComponent<UnitSubordinate>();
            _w.RegisterComponent<StowedAboard>();
            _w.RegisterComponent<Locomotion>();
            _w.RegisterComponent<NavigationIntent>();
            _w.RegisterComponent<NavigationStatus>();
            _w.RegisterComponent<PassengerBuffer>();
            _w.RegisterComponent<ReportOutbox>();
            _w.RegisterManagedComponent<PendingStrikeGroups>();
            _w.Bus.RegisterManaged<EntityCreationRequest>();
            _w.Bus.RegisterManaged<AssignBehaviorEvent>();
            _w.Bus.RegisterManaged<AssignTacticalIntentEvent>();
            _w.Bus.Register<CmdAssignSubordinate>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var squad = new Fdp.Interfaces.TkbTemplate("TestSquad", SquadType);
            var comp = new Hrot.Map.Definitions.Tkb.TkbCompositionDefBuilder { Echelon = "Squad" };
            comp.Subordinates.Add(new Hrot.Map.Definitions.Tkb.TkbChildSlot { TkbType = new TkbTypeId(Man), Count = 1, Designation = TacticalDesignation.SquadLeader });
            comp.Subordinates.Add(new Hrot.Map.Definitions.Tkb.TkbChildSlot { TkbType = new TkbTypeId(Man), Count = 2, Designation = TacticalDesignation.Wingman, FireTeam = FireTeam.A });
            squad.AddDescriptor(comp.Build());
            db.Register(squad);
            db.Register(new Fdp.Interfaces.TkbTemplate("TestSoldier", Man));
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        }

        public void Dispose() => _w.Dispose();

        private Entity Ship(int rhibs = 4)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(300f, 150f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(e, new EntityInfo { Name = "Raider Ship", ForceId = ForceId.Friend });
            _w.AddComponent(e, new NetworkIdentity { Value = 8001 });
            _w.AddComponent(e, new Health { Current = 5000f, Max = 5000f });
            _w.AddComponent(e, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto
            {
                Entries = new() { new() { Type = TkbEntityTypes.Boat_AssaultRhib, Count = rhibs } },
            }));
            return e;
        }

        private Entity Squad(string name, int nid, Entity? stowedOn)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new EntityInfo { Name = name, ForceId = ForceId.Friend });
            _w.AddComponent(e, new NetworkIdentity { Value = nid });
            _w.AddComponent(e, new TkbIdentity { TkbType = new TkbTypeId(SquadType) });
            _w.AddComponent(e, new UnitRoster());
            if (stowedOn is { } ship) _w.AddComponent(e, new StowedAboard { Ship = new EntityLink(new EntityRef(8001)) });
            return e;
        }

        private Entity Platoon(params Entity[] squads)
        {
            var p = _w.CreateEntity();
            _w.AddComponent(p, new EntityInfo { Name = "Raid Platoon", ForceId = ForceId.Friend });
            _w.AddComponent(p, new NetworkIdentity { Value = 8100 });
            var roster = new UnitRoster();
            foreach (var s in squads) { UnitRoster.Add(ref roster, s); _w.AddComponent(s, new UnitSubordinate { Commander = p }); }
            _w.AddComponent(p, roster);
            return p;
        }

        private EntityCreationRequest[] Asked()
        {
            _w.Bus.SwapBuffers();
            return _w.Bus.ReadManaged<EntityCreationRequest>().ToArray();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13111</c> (D-1, D-2, A6, NV-19/20) — a Lift launches ONE wave: a group "&lt;ship&gt; W1" and one RHIB per STOWED squad of the requester, named
        /// "&lt;ship&gt; W1 RHIB k", each carrying its squad's men (the squad's composition, named as the squad's own) and the squad's network id; the stock falls by
        /// the boats; each launched squad's marker is gone; a squad not stowed (already ashore) gets no boat. 🔴 Red-proof: the names not passed ⇒ red.
        /// </summary>
        [Fact]
        public void CE13111_ALift_LaunchesOneRhibPerStowedSquad_TheirMenAboardAndNamed()
        {
            var ship = Ship();
            var raid1 = Squad("Raid 1", 8201, ship);
            var raid2 = Squad("Raid 2", 8202, ship);
            var ashore = Squad("Raid 3", 8203, null);
            var platoon = Platoon(raid1, raid2, ashore);

            Assert.True(ShipToShore.Answer(_w, ship, platoon, Lane));
            Assert.Equal(2, DroneStocks.CountOf(_w.GetComponentRO<DroneStock>(ship), TkbEntityTypes.Boat_AssaultRhib));
            Assert.False(_w.HasComponent<StowedAboard>(raid1));
            Assert.False(_w.HasComponent<StowedAboard>(raid2));
            var asked = Asked();
            var group = asked.Single(r => r.TkbType == TkbEntityTypes.Unit_InfantrySquad);
            Assert.Equal("Raider Ship W1", (string)((EntityInfo)group.InitialComponents!.Single(c => c is EntityInfo)).Name);
            var boats = asked.Where(r => r.TkbType == TkbEntityTypes.Boat_AssaultRhib).ToArray();
            Assert.Equal(new[] { "Raider Ship W1 RHIB 1", "Raider Ship W1 RHIB 2" },
                boats.Select(b => (string)((EntityInfo)b.InitialComponents!.Single(c => c is EntityInfo)).Name).ToArray());
            var load = (Hrot.Common.EntityCreation.CarriedLoad)boats[0].InitialComponents!.Single(c => c is Hrot.Common.EntityCreation.CarriedLoad);
            Assert.Equal(8201, load.SquadNetworkId);
            Assert.Equal(3, load.Men.Count);
            Assert.Equal(new[] { "Raid 1 Leader", "Raid 1 A Rifleman 1", "Raid 1 A Rifleman 2" }, load.Names!.ToArray());
            // nothing stowed is left: a second Lift launches nothing
            Assert.False(ShipToShore.Answer(_w, ship, platoon, Lane));
        }

        /// <summary>
        /// ⭐ <c>CE-13124</c> (Raids SR-12) — the wave's empty boats HOLD offshore on call: the launched wave's <c>Home</c> is 400 m back from the lane toward the ship
        /// (here 562 m off), where the ship does not take them back; a ship nearer than that holds them at its launch point. 🔴 Red-proof: <c>Home</c> = the launch point ⇒
        /// the boats go back aboard.
        /// </summary>
        [Fact]
        public void CE13124_AWavesEmptyBoats_HoldOffshore_400mOffTheBeach_NotBackAboard()
        {
            var ship = Ship();
            var platoon = Platoon(Squad("Raid 1", 8201, ship));
            Assert.True(ShipToShore.Answer(_w, ship, platoon, Lane));
            var wave = ((Fdp.ModuleHost.Abstractions.ISimulationView)_w).GetManagedComponentRO<PendingStrikeGroups>(ship).Groups.Single();
            var p = System.Text.Json.JsonSerializer.Deserialize<BoatWaveParamsJsonDto>(wave.ParamsJson, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed)!;
            Assert.Equal(400f, Vector2.Distance(new Vector2(p.Home.X, p.Home.Y), new Vector2(Lane.X, Lane.Y)), 1);   // 400 m off the beach …
            Assert.Equal(304.3f, p.Home.X, 1);   // … on the run-in toward the launch point (306, 150): 162 m short of it
            Assert.Equal(312.0f, p.Home.Y, 1);
            var holding = Boat(ship, p.Home, p.Home);
            Assert.False(ShipToShore.TryRecover(_w, holding));
            var near = new Vector3(300f, 400f, 0f);
            Assert.Equal(near, ShipToShore.HoldingPoint(Lane, near));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-19048</c> (📄 docs/designs/undersea/DESIGN_Undersea_Warfare.md §10 F-7) — A SUBMARINE'S BOATS: dived, it launches nothing and nothing is lost; surfaced, a squad of three goes into two boats of two
        /// seats, every man once; the boats appear 8 m to the left of the hull, one behind the other. 🔴 Red-proofs: the depth not asked ⇒ a boat from 25 m down; one boat per squad ⇒ a man never created.
        /// </summary>
        [Fact]
        public void CE19048_ASubmarine_LaunchesOnlySurfaced_BesideItsHull_AndNoManIsLeftBehind()
        {
            _w.RegisterComponent<HullFlooding>();
            var db = _w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var sub = new Fdp.Interfaces.TkbTemplate("TestSub", 7167);
            sub.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto { LaunchForwardM = 0f, LaunchSideM = 8f });
            db.Register(sub);
            var craft = new Fdp.Interfaces.TkbTemplate("TestCraft", TkbEntityTypes.Boat_Crrc);
            var seats = new Fdp.Toolkit.Tkb.Domain.CarrierDefDto();
            seats.Seats.Add(new() { Role = SeatRole.Driver, StartWith = Man });
            seats.Seats.Add(new() { Role = SeatRole.Passenger }); seats.Seats.Add(new() { Role = SeatRole.Passenger });
            craft.AddDescriptor(seats);
            db.Register(craft);
            var ship = Ship();
            _w.AddComponent(ship, new TkbIdentity { TkbType = new TkbTypeId(7167) });
            _w.SetComponent(ship, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto { Entries = new() { new() { Type = TkbEntityTypes.Boat_Crrc, Count = 4 } } }));
            var raid = Squad("Raid 1", 8201, ship);
            var platoon = Platoon(raid);

            _w.AddComponent(ship, new HullFlooding { DepthM = 25f });
            Assert.False(ShipToShore.Answer(_w, ship, platoon, Lane));
            Assert.True(_w.HasComponent<StowedAboard>(raid));
            Assert.Equal(4, DroneStocks.CountOf(_w.GetComponentRO<DroneStock>(ship), TkbEntityTypes.Boat_Crrc));

            _w.SetComponent(ship, new HullFlooding());
            Assert.True(ShipToShore.Answer(_w, ship, platoon, Lane));
            var boats = Asked().Where(r => r.TkbType == TkbEntityTypes.Boat_Crrc).ToArray();
            Assert.Equal(2, boats.Length);
            Assert.Equal(2, DroneStocks.CountOf(_w.GetComponentRO<DroneStock>(ship), TkbEntityTypes.Boat_Crrc));
            var men = boats.SelectMany(b => ((Hrot.Common.EntityCreation.CarriedLoad)b.InitialComponents!.Single(c => c is Hrot.Common.EntityCreation.CarriedLoad)).Names!).ToArray();
            Assert.Equal(new[] { "Raid 1 Leader", "Raid 1 A Rifleman 1", "Raid 1 A Rifleman 2" }, men);
            Vector3 At(int k) => ((SimTransform)boats[k].InitialComponents!.Single(c => c is SimTransform)).Position;   // the hull lies at (300, 150), its bow east: its left is north
            Assert.Equal((158f, 158f), (At(0).Y, At(1).Y));
            Assert.Equal((-7.5f, 7.5f), (At(0).X - 300f, At(1).X - 300f));
        }

        /// <summary>⭐ <c>CE-13111</c> (A5) — short stock: as many squads as boats; the rest stay stowed (and ask again). 🔴 Red-proof: no stock check ⇒ three boats.</summary>
        [Fact]
        public void CE13111_ShortStock_TheRestStayStowed()
        {
            var ship = Ship(rhibs: 1);
            var raid1 = Squad("Raid 1", 8201, ship);
            var raid2 = Squad("Raid 2", 8202, ship);
            var platoon = Platoon(raid1, raid2);
            Assert.True(ShipToShore.Answer(_w, ship, platoon, Lane));
            Assert.Single(Asked().Where(r => r.TkbType == TkbEntityTypes.Boat_AssaultRhib));
            Assert.False(_w.HasComponent<StowedAboard>(raid1));
            Assert.True(_w.HasComponent<StowedAboard>(raid2));
            Assert.True(AmphibiousAssaultBehavior.AnyStowed(_w, platoon));
        }

        private Entity Boat(Entity ship, Vector3 at, Vector3 goingTo, float health = 400f)
        {
            var b = _w.CreateEntity();
            _w.AddComponent(b, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(b, new TkbIdentity { TkbType = new TkbTypeId(TkbEntityTypes.Boat_AssaultRhib) });
            _w.AddComponent(b, new Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface });
            _w.AddComponent(b, new DroneHqLink { Hq = new EntityLink(new EntityRef(8001)) });
            _w.AddComponent(b, new NavigationIntent { IntentId = 3, FinalDestination = goingTo });
            _w.AddComponent(b, new NavigationStatus { IntentId = 3, Result = NavigationResult.Arrived });
            _w.AddComponent(b, new Health { Current = health, Max = 400f });
            return b;
        }

        private Entity Gunboat(Entity ship, Vector3 at)
        {
            if (!_w.IsComponentTypeRegistered<CarrierStations>()) _w.RegisterComponent<CarrierStations>();
            var b = _w.CreateEntity();
            _w.AddComponent(b, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(b, new Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface });
            var held = new PassengerBuffer();
            held.Passengers[0] = _w.CreateEntity();   // its gun, on station 0
            _w.AddComponent(b, held);
            _w.AddComponent(b, new CarrierStations { StationMask = 1 });
            _w.AddComponent(b, new UnitSubordinate { Commander = ship });
            var roster = _w.HasComponent<UnitRoster>(ship) ? _w.GetComponentRO<UnitRoster>(ship) : new UnitRoster();
            UnitRoster.Add(ref roster, b);
            if (_w.HasComponent<UnitRoster>(ship)) _w.SetComponent(ship, roster); else _w.AddComponent(ship, roster);
            return b;
        }

        private Entity Wave(int nid, params Entity[] boats)
        {
            var g = _w.CreateEntity();
            _w.AddComponent(g, new NetworkIdentity { Value = nid });
            var roster = new UnitRoster();
            foreach (var b in boats) UnitRoster.Add(ref roster, b);
            _w.AddComponent(g, roster);
            return g;
        }

        private (Vector2 At, Entity Boat)[] BoatOrders()
        {
            _w.Bus.SwapBuffers();
            return _w.Bus.ReadManaged<AssignTacticalIntentEvent>().ToArray().Where(e => e.IntentId == BehaviorNames.MoveToLocation).Select(e =>
            {
                var t = System.Text.Json.JsonDocument.Parse(e.JsonParams).RootElement.GetProperty("target");
                return (new Vector2(t[0].GetSingle(), t[1].GetSingle()), e.Entity);
            }).ToArray();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-19052</c> (📄 docs/designs/naval/DESIGN_Small_Boat_Raids.md §7e) — every boat of a wave runs in on its OWN strip, in the order the boats lie in across the run-in (no two tracks
        /// cross), and goes back to the holding point on the SAME strip, also when another boat has been lost since. ⛔ Before: one beach point for all, and the second boat rammed the first.
        /// 🔴 Red-proofs: the lane given to every boat · the strip by roster slot (the tracks cross) · the way back ranked anew (a lost boat shifts the strips).
        /// </summary>
        [Fact]
        public void CE19052_AWavesBoats_RunInAndBack_EachOnItsOwnStrip_InTheOrderTheyLie()
        {
            var ship = Ship();
            // the roster's order is NOT the order they lie in: slot 0 in the middle, 1 to the right, 2 to the left
            var mid = Boat(ship, new Vector3(300f, 190f, 0f), Lane);
            var right = Boat(ship, new Vector3(315f, 190f, 0f), Lane);
            var left = Boat(ship, new Vector3(285f, 190f, 0f), Lane);
            var wave = Wave(8300, mid, right, left);
            var p = new BoatWaveParams { Lane = Lane, Home = new Vector3(300f, 312f, 0f) };
            var s = default(BoatWaveState);
            BoatWaveBehavior.Run(ref p, ref s, wave, _w);
            var run = BoatOrders();
            Vector2 Of((Vector2 At, Entity Boat)[] orders, Entity b) => orders.Single(o => o.Boat.Equals(b)).At;
            Assert.Equal(new Vector2(275f, 712f), Of(run, left));
            Assert.Equal(new Vector2(300f, 712f), Of(run, mid));
            Assert.Equal(new Vector2(325f, 712f), Of(run, right));

            _w.DestroyEntity(left);   // lost on the beach
            foreach (var b in new[] { mid, right }) _w.GetComponentRW<NavigationStatus>(b).Phase = NavigationPhase.Unloading;
            BoatWaveBehavior.Run(ref p, ref s, wave, _w);
            var back = BoatOrders();
            Assert.Equal(new Vector2(300f, 312f), Of(back, mid));
            Assert.Equal(new Vector2(325f, 312f), Of(back, right));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13122</c> (📄 docs/designs/naval/DESIGN_Small_Boat_Raids.md §7b, SR-9) — a wave settled ⇒ the ship's FREE gunboat covers the landing: <c>BoatSupportByFire</c> on the landing site
        /// (150 m inland of the lane along the run-in), with the lane and the WAVE's network id. 🔴 Red-proof: the call at the settle dropped / the wave id not passed ⇒ red.
        /// </summary>
        [Fact]
        public void CE13122_AWaveSettled_TheShipsFreeGunboat_CoversTheLanding()
        {
            var ship = Ship();
            var gunboat = Gunboat(ship, new Vector3(500f, 300f, 0f));
            var group = Wave(8300);
            string waveJson = System.Text.Json.JsonSerializer.Serialize(new BoatWaveParamsJsonDto { Lane = Lane, Home = new Vector3(306f, 150f, 0f) }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.True(ShipToShore.CoverLanding(_w, ship, group, waveJson));
            _w.Bus.SwapBuffers();
            var order = _w.Bus.ReadManaged<AssignBehaviorEvent>().ToArray().Single(e => e.Entity.Equals(gunboat));
            Assert.Equal(BehaviorNames.BoatSupportByFire, order.BehaviorName);
            var p = System.Text.Json.JsonSerializer.Deserialize<BoatSupportByFireParamsJsonDto>(order.JsonParams, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
            Assert.Equal(8300, p.Wave);                                                                     // ★ THIS wave
            Assert.True(Vector3.Distance(p.Lane, Lane) < 0.1f);
            Assert.True(Vector3.Distance(p.Target, Lane + new Vector3(0f, ShipToShore.LandingSiteMetres, 0f)) < 0.5f, $"the site {p.Target}");   // ★ inland of the lane
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13122</c> (§7b, SR-9) — the SHIFT: nothing while the wave is far; a boat of the wave within 200 m of the lane ⇒ the gunboat sets its OWN sector (the one
        /// fire-control measure, <c>EngagementArea</c>, through its one writer): fire only from 250 m round the lane outward. Its gunner (no commander of his own, embarked in it) takes
        /// his BOAT's: the beach refused, the depth allowed. 🔴 Red-proofs: the near test dropped ⇒ shifted at once; the carrier fallback dropped ⇒ the beach still allowed.
        /// </summary>
        [Fact]
        public void CE13122_TheFireShifts_WhenABoatOfTheWaveNearsTheBeach_AndItsGunnersSkipTheLanding()
        {
            if (!_w.IsComponentTypeRegistered<EngagementArea>()) _w.RegisterComponent<EngagementArea>();
            if (!_w.IsComponentTypeRegistered<IsEmbarkedTag>()) _w.RegisterComponent<IsEmbarkedTag>();
            if (!_w.Bus.IsRegistered<SetEngagementAreaEvent>()) _w.Bus.Register<SetEngagementAreaEvent>();
            var areas = new Fdp.Toolkit.Behavior.Systems.EngagementAreaSystem();
            var ship = Ship();
            var gunboat = Gunboat(ship, new Vector3(500f, 300f, 0f));
            var rhib = Boat(ship, Lane - new Vector3(0f, 400f, 0f), Lane);
            Wave(8300, rhib);
            var gunner = _w.CreateEntity();
            _w.AddComponent(gunner, new IsEmbarkedTag { VehicleEntity = gunboat });
            var beach = Lane + new Vector3(30f, 120f, 0f);
            var depth = Lane + new Vector3(0f, 400f, 0f);
            var p = new BoatSupportByFireParams { Lane = Lane, Wave = 8300, ShiftMetres = BoatSupportByFireBehavior.DefaultShiftMetres, ShiftRadius = BoatSupportByFireBehavior.DefaultShiftRadius };
            var s = default(BoatSupportByFireState);

            BoatSupportByFireBehavior.ShiftIfNear(_w, gunboat, in p, ref s);
            _w.Bus.SwapBuffers(); areas.Execute(_w, 0.016f);
            Assert.True(EngagementAreas.Allows(_w, gunner, beach));                                            // ★ the wave still 400 m out: the beach is fired on
            _w.GetComponentRW<SimTransform>(rhib).Position = Lane - new Vector3(0f, 150f, 0f);
            BoatSupportByFireBehavior.ShiftIfNear(_w, gunboat, in p, ref s);
            _w.Bus.SwapBuffers(); areas.Execute(_w, 0.016f);
            Assert.False(EngagementAreas.Allows(_w, gunner, beach));                                           // ★ shifted off the beach
            Assert.True(EngagementAreas.Allows(_w, gunner, depth));                                            // ★ the depth still
        }

        /// <summary>
        /// ⭐ <c>CE-13123</c> (📄 docs/designs/naval/DESIGN_Small_Boat_Raids.md §7a, SR-10) — the firing pass's ends from the water that sees the target: A the answer nearest
        /// the boat, B the one farthest from A (a rejected answer is skipped); a run shorter than <see cref="BoatSupportByFireBehavior.PassMinMetres"/> is no pass.
        /// 🔴 Red-proof: A taken as the FIRST answer (not the nearest by measure) ⇒ A is (-150, -60).
        /// </summary>
        [Fact]
        public void CE13123_AFiringPass_RunsFromTheWaterNearestTheBoat_ToTheFarEnd_NeverAShortRun()
        {
            var here = new Vector2(0f, -300f);
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> spots = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[]
            {
                new() { PositionX = -150f, PositionY = -60f },
                new() { PositionX = 0f,    PositionY = -80f },
                new() { PositionX = 900f,  PositionY = -300f, EntityId = -1L },   // rejected: never an end
                new() { PositionX = 160f,  PositionY = -60f },          // farthest from A ⇒ B
                new() { PositionX = -120f, PositionY = -250f },         // nearest the boat (130 m) ⇒ A
            };
            Assert.True(BoatSupportByFireBehavior.PickPass(spots, here, out var a, out var b));
            Assert.Equal(new Vector3(-120f, -250f, 0f), a);                  // ★ the nearest of the four live answers
            Assert.Equal(new Vector3(160f, -60f, 0f), b);                    // ★ the far end of the run from A
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> tight = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[]
            {
                new() { PositionX = 0f, PositionY = -80f }, new() { PositionX = 40f, PositionY = -80f },
            };
            Assert.False(BoatSupportByFireBehavior.PickPass(tight, here, out a, out b));   // ★ 40 m is no pass
            Assert.Equal(Vector3.Zero, a);
            Assert.False(BoatSupportByFireBehavior.PickPass(ReadOnlySpan<Fdp.Toolkit.Spatial.Eqs.EqsResult>.Empty, here, out _, out _));
        }

        /// <summary>
        /// ⭐ <c>CE-13123</c> (SR-10) — the pass's legs: A first, then B, a turn-out off B, A, a turn-out off A, round again; each turn-out lies 20 m off its end, square to
        /// the run, AWAY from the target (📐 <c>sr-gun-run</c>: turning the short way at the cove's closed end put the boat on the beach). 🔴 Red-proof: the side test
        /// dropped ⇒ the turn-out off B lies toward the target.
        /// </summary>
        [Fact]
        public void CE13123_APassTurnsOutAwayFromTheTarget_AtEachEnd()
        {
            var a = new Vector3(1817f, 764f, 0f);
            var b = new Vector3(1665f, 793f, 0f);
            var target = new Vector3(1700f, 813f, 3.1f);   // north of the run, ashore
            Assert.Equal(a, BoatSupportByFireBehavior.LegTarget(0, a, b, target, out bool t0)); Assert.False(t0);
            Assert.Equal(b, BoatSupportByFireBehavior.LegTarget(1, a, b, target, out bool t1)); Assert.False(t1);
            var offB = BoatSupportByFireBehavior.LegTarget(2, a, b, target, out bool t2);
            Assert.True(t2);
            Assert.Equal(BoatSupportByFireBehavior.TurnOutMetres, Vector2.Distance(new Vector2(offB.X, offB.Y), new Vector2(b.X, b.Y)), 2);
            Assert.True(offB.Y < b.Y - 15f);                                                   // ★ to seaward (south), away from the gunner
            Assert.Equal(a, BoatSupportByFireBehavior.LegTarget(3, a, b, target, out _));
            var offA = BoatSupportByFireBehavior.LegTarget(4, a, b, target, out bool t4);
            Assert.True(t4 && offA.Y < a.Y - 15f);                                             // ★ off A too
            Assert.Equal(b, BoatSupportByFireBehavior.LegTarget(5, a, b, target, out _));      // round again
        }

        /// <summary>
        /// ⭐ <c>CE-13111</c> (NV-18, R-6) — an EMPTY boat back at its ship's launch point on its way home goes back into the stock and is removed; one just launched
        /// there (its move is to the lane) is not; a damaged one is not. 🔴 Red-proof: the "on its way home" test dropped ⇒ the just-launched boat is taken back.
        /// </summary>
        [Fact]
        public void CE13111_AnEmptyBoatHome_GoesBackIntoTheStock_NotOneJustLaunched_NorADamagedOne()
        {
            var ship = Ship(rhibs: 2);
            var home = new Vector3(306f, 150f, 0f);   // 6 m ahead (no DroneHqDto here: the default)
            var launched = Boat(ship, home, Lane);
            var back = Boat(ship, home + new Vector3(10f, 0f, 0f), home);
            var hurt = Boat(ship, home, home, health: 200f);
            Assert.False(ShipToShore.TryRecover(_w, launched));
            Assert.False(ShipToShore.TryRecover(_w, hurt));
            Assert.True(ShipToShore.TryRecover(_w, back));
            Assert.Equal(3, DroneStocks.CountOf(_w.GetComponentRO<DroneStock>(ship), TkbEntityTypes.Boat_AssaultRhib));
        }

        /// <summary>
        /// ⭐ <c>CE-3921</c> (Urban Incident §19.2) — a station's AIRCRAFT is home LANDED AT ITS PAD: taken back (stock + 1, no door command); one landed at the bay,
        /// or still airborne over the pad, is not. 🔴 Red-proof (compiles): home = the bay for an aircraft too ⇒ the one on the pad stays.
        /// </summary>
        [Fact]
        public void CE3921_AStationsAircraftLandedOnItsPad_GoesIntoTheStock()
        {
            const long StationType = 7603, HeliType = 7604;
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()!;
            var stationTkb = new Fdp.Interfaces.TkbTemplate("TestPadStation", StationType);
            stationTkb.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { BayForwardM = 3.5f, Pad = new() { ForwardM = 0f, LeftM = -10f, HeightM = 10f } });
            stationTkb.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto { LaunchForwardM = 3.5f });
            db.Register(stationTkb);
            db.Register(new Fdp.Interfaces.TkbTemplate("TestHeli", HeliType));
            if (!_w.IsComponentTypeRegistered<FlightState>()) _w.RegisterComponent<FlightState>();
            if (!_w.Bus.IsRegistered<Fdp.Toolkit.Terrain.DoorCommandEvent>()) _w.Bus.Register<Fdp.Toolkit.Terrain.DoorCommandEvent>();

            var station = _w.CreateEntity();
            _w.AddComponent(station, new SimTransform { Position = new Vector3(106f, 108f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(station, new TkbIdentity { TkbType = new TkbTypeId(StationType) });
            _w.AddComponent(station, new NetworkIdentity { Value = 8301 });
            _w.AddComponent(station, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto { Entries = new() { new() { Type = HeliType, Count = 1 } } }));
            var pad = new Vector3(106f, 98f, 10f);    // 10 m to its right, on the roof
            var bay = new Vector3(109.5f, 108f, 0f);

            Entity Heli(Vector3 at, byte airborne)
            {
                var h = _w.CreateEntity();
                _w.AddComponent(h, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                _w.AddComponent(h, new TkbIdentity { TkbType = new TkbTypeId(HeliType) });
                _w.AddComponent(h, new Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
                _w.AddComponent(h, new FlightState { Airborne = airborne });
                _w.AddComponent(h, new DroneHqLink { Hq = new EntityLink(new EntityRef(8301)) });
                _w.AddComponent(h, new NavigationIntent { FinalDestination = at });
                _w.AddComponent(h, new NavigationStatus());
                return h;
            }
            var atBay = Heli(bay, 0);
            var hovering = Heli(pad, 1);
            var back = Heli(pad, 0);
            Assert.False(ShipToShore.TryRecover(_w, atBay));
            Assert.False(ShipToShore.TryRecover(_w, hovering));
            Assert.True(ShipToShore.TryRecover(_w, back));
            Assert.Equal(2, DroneStocks.CountOf(_w.GetComponentRO<DroneStock>(station), HeliType));
            _w.Bus.SwapBuffers();
            Assert.Empty(_w.Bus.Read<Fdp.Toolkit.Terrain.DoorCommandEvent>().ToArray());
        }

        /// <summary>
        /// ⭐ <c>CE-13295</c> (Urban Incident §19.3) — a STATION's ambulance back at its bay (destination there, at rest, only its seat-preset crew — the paramedic in a
        /// passenger seat) goes into the stock, is removed with its crew, and the bay's Garage door is told to close. Not: 10 m out, still moving, or with a
        /// patient in the back. 🔴 Red-proof (compiles): <c>StationRecoverMetres</c> = the boats' 60 m ⇒ the one 10 m out is taken back.
        /// </summary>
        [Fact]
        public void CE13295_AStationsVehicleBackAtItsBay_GoesIntoTheStock_WithItsCrew_AndTheBayShuts()
        {
            const long StationType = 7601, VanType = 7602;
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()!;
            var stationTkb = new Fdp.Interfaces.TkbTemplate("TestStation", StationType);
            stationTkb.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto { BayForwardM = 3.5f });
            stationTkb.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto { LaunchForwardM = 3.5f });
            db.Register(stationTkb);
            var vanTkb = new Fdp.Interfaces.TkbTemplate("TestVan", VanType);
            var carrier = new Fdp.Toolkit.Tkb.Domain.CarrierDefDto();
            carrier.Seats.Add(new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Driver, StartWith = Man });
            carrier.Seats.Add(new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Passenger, StartWith = Man });
            carrier.Seats.Add(new Fdp.Toolkit.Tkb.Domain.SeatDto { Role = SeatRole.Passenger });
            vanTkb.AddDescriptor(carrier);
            db.Register(vanTkb);

            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                { "type": "FeatureCollection", "features": [ { "type": "Feature", "properties": { "kind": "building", "label": "hospital",
                  "building": { "footprint": [[0,0],[12,0],[12,10],[0,10]], "storeys": [ { "height": 3, "walls": [
                    { "from": [0,0], "to": [12,0], "thickness": 0.3, "material": "brick", "openings": [
                      { "kind": "door", "at": 1, "width": 1, "doorId": "main" },
                      { "kind": "door", "at": 4, "width": 4.8, "headZ": 2.4, "doorId": "bay", "doorKind": "Garage" } ] },
                    { "from": [12,0], "to": [12,10], "thickness": 0.3, "material": "brick" },
                    { "from": [12,10], "to": [0,10], "thickness": 0.3, "material": "brick" },
                    { "from": [0,10], "to": [0,0], "thickness": 0.3, "material": "brick" } ] } ] } },
                  "geometry": { "type": "Point", "coordinates": [100, 100] } } ] }
                """, "town");
            _w.SetSingletonManaged(terrain);
            _w.RegisterComponent<Fdp.Toolkit.Scenario.RefKey>();
            _w.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            _w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            _w.Bus.Register<Fdp.Toolkit.Terrain.DoorCommandEvent>();
            foreach (var reg in new System.Action[] {   // ⭐ CE-2624 — the bay-door ask is an EQS child sensor
                () => _w.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>(), () => _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart>(),
                () => _w.RegisterComponent<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(), () => _w.RegisterComponent<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>() })
                try { reg(); } catch (System.InvalidOperationException) { }   // already registered by the fixture
            var doors = terrain.Doors.Select(def =>
            {
                var d = _w.CreateEntity();
                _w.AddComponent(d, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Open });
                _w.AddComponent(d, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = def.Key });
                return d;
            }).ToArray();
            var bayDoor = doors[Enumerable.Range(0, doors.Length).Single(i => terrain.Doors[i].Key.EndsWith("/bay"))];

            var station = _w.CreateEntity();
            _w.AddComponent(station, new SimTransform { Position = new Vector3(106f, 108f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f) });
            _w.AddComponent(station, new TkbIdentity { TkbType = new TkbTypeId(StationType) });
            _w.AddComponent(station, new Fdp.Toolkit.Scenario.RefKey { Value = "hospital" });
            _w.AddComponent(station, new Health { Current = 500f, Max = 500f });
            _w.AddComponent(station, DroneStocks.From(new Fdp.Toolkit.Tkb.Domain.DroneStockDto { Entries = new() { new() { Type = VanType, Count = 1 } } }));
            var bay = new Vector3(106f, 104.5f, 0f);   // 3.5 m ahead of the post

            Entity Van(Vector3 at, float speed, bool patient, out Entity[] aboard)
            {
                var v = _w.CreateEntity();
                _w.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                _w.AddComponent(v, new SimVelocity { Linear = new Vector3(speed, 0f, 0f) });
                _w.AddComponent(v, new TkbIdentity { TkbType = new TkbTypeId(VanType) });
                _w.AddComponent(v, new Health { Current = 320f, Max = 320f });
                _w.AddComponent(v, new DroneHqLink { Hq = new EntityLink(new EntityRef(8300)) });
                _w.AddComponent(v, new NavigationIntent { FinalDestination = bay });
                _w.AddComponent(v, new NavigationStatus());
                aboard = new Entity[patient ? 3 : 2];
                var seats = new PassengerBuffer();
                for (int i = 0; i < aboard.Length; i++)
                {
                    aboard[i] = _w.CreateEntity();
                    seats.Passengers[i] = aboard[i];
                }
                _w.AddComponent(v, seats);
                return v;
            }
            _w.AddComponent(station, new NetworkIdentity { Value = 8300 });

            var far = Van(bay + new Vector3(0f, -10f, 0f), 0f, false, out _);
            var moving = Van(bay, 2f, false, out _);
            var loaded = Van(bay, 0f, true, out _);
            var back = Van(bay, 0f, false, out var crew);
            Assert.False(ShipToShore.TryRecover(_w, far));
            Assert.False(ShipToShore.TryRecover(_w, moving));
            Assert.False(ShipToShore.TryRecover(_w, loaded));
            Assert.True(ShipToShore.TryRecover(_w, back));

            Assert.Equal(2, DroneStocks.CountOf(_w.GetComponentRO<DroneStock>(station), VanType));
            Assert.All(crew.Append(back), e => Assert.True(!_w.IsAlive(e) || _w.GetLifecycleState(e) == EntityLifecycle.TearDown));
            // ⭐ CE-2624 (R-2037) — the recovery ASKS which door shuts the bay; it never walks the brain's terrain
            _w.Bus.SwapBuffers();
            Assert.Empty(_w.Bus.Read<Fdp.Toolkit.Terrain.DoorCommandEvent>().ToArray());
            var ask = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(_w, station, ShipToShore.BayDoorSite);
            Assert.False(ask.IsNull);
            var sensor = _w.GetComponentRO<Fdp.Toolkit.Spatial.Eqs.EqsSensor>(ask);
            Assert.Equal((Fdp.Toolkit.Spatial.Eqs.FindBayDoor.BlueprintId, station), (sensor.BlueprintId, sensor.ContextSlot0));
            ShipToShore.AskBayDoor(_w, station);   // pending ⇒ not asked twice
            Assert.Equal(ask, Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(_w, station, ShipToShore.BayDoorSite));

            // the solver's side, here on the same world: the Garage door of the station's building nearest the bay — ⛔ not the main door
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> answer = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[1];
            Assert.Equal(1, new Fdp.Toolkit.Spatial.Eqs.BayDoorGenerator().Generate(ask, ref sensor, _w, answer));
            Assert.Equal((long)bayDoor.PackedValue, answer[0].EntityId);

            // not answered yet ⇒ nothing; answered ⇒ Close to that door, the ask removed
            ShipToShore.ShutBayDoorWhenAnswered(_w, station);
            _w.Bus.SwapBuffers();
            Assert.Empty(_w.Bus.Read<Fdp.Toolkit.Terrain.DoorCommandEvent>().ToArray());
            ref var buffer = ref _w.GetComponentRW<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>(ask);
            buffer.GetSpanRW()[0] = answer[0];
            buffer.Count = 1;
            buffer.LastUpdateTick = 1;
            ShipToShore.ShutBayDoorWhenAnswered(_w, station);
            _w.Bus.SwapBuffers();
            var close = Assert.Single(_w.Bus.Read<Fdp.Toolkit.Terrain.DoorCommandEvent>().ToArray());
            Assert.Equal((bayDoor, Fdp.Toolkit.Terrain.DoorVerb.Close), (close.Door, close.Verb));
            ((EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_w).GetCommandBuffer()).Playback(_w);   // the ask's removal is deferred, as every child sensor's
            Assert.True(Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(_w, station, ShipToShore.BayDoorSite).IsNull);
        }

        /// <summary>
        /// ⭐ <c>CE-13112</c> (A5, R-4) — the landing force asks ONCE (a Lift up its chain, at the lane), not again within the re-ask time; a squad out of its boat is
        /// sent INLAND to its beach exit (40 m past the lane along the run-in); done only when every squad is there. 🔴 Red-proof: no move inland ⇒ never sent, never done.
        /// </summary>
        [Fact]
        public void CE13112_TheLandingAsksOnce_AndIsDoneWhenEverySquadIsOutOfItsBoat()
        {
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10 });
            var ship = Ship();
            var raid1 = Squad("Raid 1", 8201, ship);
            var platoon = Platoon(raid1);
            _w.AddComponent(platoon, new UnitSubordinate { Commander = ship });
            var p = new AmphibiousAssaultParams { Lane = Lane, GiveUpSeconds = 600f };
            var s = new AmphibiousAssaultState();
            Assert.Equal(Fbt.NodeStatus.Running, AmphibiousAssaultBehavior.Run(ref p, ref s, platoon, _w));
            Assert.Equal(Fbt.NodeStatus.Running, AmphibiousAssaultBehavior.Run(ref p, ref s, platoon, _w));
            var outbox = _w.GetComponentRO<ReportOutbox>(platoon);
            Assert.Equal(1, outbox.Queued.Count);
            Assert.Equal((byte)RequestKind.Lift, outbox.Queued.Items[0].Report.Subtype);
            Assert.Equal(Lane, outbox.Queued.Items[0].Report.At);
            // launched: the marker gone, but no man exists yet ⇒ not done
            _w.RemoveComponent<StowedAboard>(raid1);
            Assert.Equal(Fbt.NodeStatus.Running, AmphibiousAssaultBehavior.Run(ref p, ref s, platoon, _w));
            // a man of it exists, on foot at the waterline ⇒ sent INLAND to the beach exit (R-4), not done yet
            var man = _w.CreateEntity();
            _w.AddComponent(man, new SimTransform { Position = Lane, Rotation = Quaternion.Identity });
            var roster = _w.GetComponentRO<UnitRoster>(raid1);
            UnitRoster.Add(ref roster, man);
            _w.SetComponent(raid1, roster);
            _w.Bus.SwapBuffers(); _w.Bus.SwapBuffers();
            Assert.Equal(Fbt.NodeStatus.Running, AmphibiousAssaultBehavior.Run(ref p, ref s, platoon, _w));
            _w.Bus.SwapBuffers();
            var sent = _w.Bus.ReadManaged<AssignTacticalIntentEvent>().ToArray();
            Assert.Single(sent);
            Assert.Equal(raid1, sent[0].Entity);
            // at the exit — 40 m past the lane along the run-in, ship → lane (+Y here) ⇒ done
            _w.GetComponentRW<SimTransform>(man).Position = Lane + new Vector3(0f, AmphibiousAssaultBehavior.ExitMetres, 0f);
            Assert.Equal(Fbt.NodeStatus.Success, AmphibiousAssaultBehavior.Run(ref p, ref s, platoon, _w));
        }
    }
}
