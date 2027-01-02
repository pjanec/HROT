using System.Numerics;
using Fdp.Core;
using Fbt;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Perception.Signatures;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Fdp.Toolkit.Behavior;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13331</c> / <c>CE-13332</c> (<c>R-4456</c>; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §16b) — the fire commander's
    /// play. ⭐ The row that matters is <c>FR-2</c>'s realism: <b>a crew goes in for a man caught in the fire BEFORE the engine is set to work</b> — the one
    /// exception to <c>C1</c>.
    /// 🔴 Red-proofs (compiling mutations): the rescue branch falling through to the fight ⇒ the "not while a man lies in the fire" row red ·
    /// <c>CasualtyInDanger</c> ignoring the danger radius ⇒ the "a man well clear is not a rescue" row red.
    /// </summary>
    public sealed class FireResponseTests
    {
        private static EntityRepository World()
        {
            var w = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(w);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(w);
            w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 100.0, DeltaTime = 0.1f, TimeScale = 1f });
            return w;
        }

        private static void Burning(EntityRepository w, Vector3 at)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var fire = new FireState();
            fire.TryAdd(new FireSpot(at.X, at.Y, at.Z, 3f, (SimInstant)90.0, 300f, 1f), 90.0);
            w.AddComponent(e, fire);
        }

        private static Entity Man(EntityRepository w, Vector3 at, int hp)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.AddComponent(e, new Health { Current = hp, Max = 100 });
            w.AddComponent(e, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            return e;
        }

        private static Entity Commander(EntityRepository w, params Entity[] members)
        {
            var c = w.CreateEntity();
            w.AddComponent(c, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var roster = new UnitRoster();
            for (int i = 0; i < members.Length; i++) roster.SubordinateEntities[i] = members[i];
            roster.Count = members.Length;
            w.AddComponent(c, roster);
            return c;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13374</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §10) — a man down on an UPPER floor is fetched over a ladder, one on the crew's own level is carried out as before;
        /// the order stays the ladder's while the crewman climbs to him; and with no engine named the play is not over while its man still carries him.
        /// 🔴 Red-proofs (compiling): the height not asked ⇒ CarryCasualty upstairs · the last order not looked at ⇒ a second order from the ladder's top · Carrying answers no ⇒ Success with him in his arms.
        /// </summary>
        [Theory]
        [InlineData(3f, BehaviorNames.LadderRescue)]
        [InlineData(0f, BehaviorNames.CarryCasualty)]
        public void CE13374_AManUpstairs_IsFetchedOverALadder(float floor, string how)
        {
            var w = World();
            var scene = new Vector3(100f, 100f, 0f);
            Burning(w, scene);
            var hurt = Man(w, new Vector3(104f, 100f, floor), hp: 5);
            var crew = Man(w, new Vector3(90f, 100f, 0f), hp: 100);
            var fc = Commander(w, crew);
            if (!w.TryGetTable(typeof(SubordinateOrders), out _)) w.RegisterManagedComponent<SubordinateOrders>();
            w.AddComponent(fc, new BehaviorState { InstanceId = 5, ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.FireResponse) });   // his ticking run keeps the orders it gave
            var p = new FireResponseBehavior.FireResponseParams { Scene = scene, Ccs = new Vector3(60f, 100f, 0f), SearchMetres = 40f };
            var s = new FireResponseBehavior.FireResponseState();
            Assert.Equal(NodeStatus.Running, FireResponseBehavior.Tick(ref p, ref s, fc, w));
            Assert.True(CommandOrders.LastOrder(w, fc, crew, out var order, out _));
            Assert.Equal(how, order);
            w.GetComponentRW<SimTransform>(crew).Position = new Vector3(103f, 100f, floor);   // up there with him
            FireResponseBehavior.Tick(ref p, ref s, fc, w);
            CommandOrders.LastOrder(w, fc, crew, out order, out _);
            Assert.Equal(how, order);

            // lifted: nobody lies in the fire any more, but he is not saved yet
            if (!w.IsComponentTypeRegistered<PassengerBuffer>()) w.RegisterComponent<PassengerBuffer>();
            if (!w.IsComponentTypeRegistered<PersonCarrier>()) w.RegisterComponent<PersonCarrier>();
            w.AddComponent(crew, new PersonCarrier());
            var arms = new PassengerBuffer { Count = 1 };
            arms.Passengers[0] = hurt;
            w.AddComponent(crew, arms);
            w.AddComponent(hurt, new IsEmbarkedTag { VehicleEntity = crew });
            Assert.Equal(NodeStatus.Running, FireResponseBehavior.Tick(ref p, ref s, fc, w));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13489</c> — once his crew has carried a man out of the fire, the commander calls his HQ for an ambulance to the CCS — once, and not while the man is still
        /// in a crewman's arms; with nobody rescued he calls nobody. 📐 lc-showcase-window-rescue (the user, live): no ambulance came for the saved man.
        /// 🔴 Red-proof: CallForThem returns at once ⇒ no call ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13489_AManCarriedOut_TheCommanderCallsAnAmbulance_Once(bool rescued)
        {
            var w = World();
            var scene = new Vector3(100f, 100f, 0f);
            Burning(w, scene);
            var ccs = new Vector3(60f, 100f, 0f);
            var hurt = Man(w, rescued ? new Vector3(104f, 100f, 0f) : new Vector3(200f, 100f, 0f), hp: 5);
            var crew = Man(w, new Vector3(90f, 100f, 0f), hp: 100);
            var fc = Commander(w, crew);
            if (!w.TryGetTable(typeof(SubordinateOrders), out _)) w.RegisterManagedComponent<SubordinateOrders>();
            w.AddComponent(fc, new BehaviorState { InstanceId = 5, ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.FireResponse) });
            var hq = Man(w, new Vector3(300f, 300f, 0f), hp: 100);
            w.AddComponent(hq, new BehaviorState { ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.SupportCommand) });
            var p = new FireResponseBehavior.FireResponseParams { Scene = scene, Ccs = ccs, SearchMetres = 40f };
            var s = new FireResponseBehavior.FireResponseState();
            int calls = 0;
            void Tick() { FireResponseBehavior.Tick(ref p, ref s, fc, w); w.Bus.SwapBuffers(); foreach (var n in w.ReadManagedEvents<Fdp.Toolkit.Squad.Command.SquadReportNotification>()) if (n.ToUnit == hq && n.Report.Subtype == (byte)Fdp.Toolkit.Squad.Command.RequestKind.Casevac) calls++; }
            Tick();                                                                       // rescued: a crewman is sent in for him
            Assert.Equal(0, calls);
            if (!w.IsComponentTypeRegistered<PassengerBuffer>()) w.RegisterComponent<PassengerBuffer>();
            if (!w.IsComponentTypeRegistered<PersonCarrier>()) w.RegisterComponent<PersonCarrier>();
            if (rescued)
            {
                w.AddComponent(crew, new PersonCarrier());
                var arms = new PassengerBuffer { Count = 1 };
                arms.Passengers[0] = hurt;
                w.AddComponent(crew, arms);
                w.AddComponent(hurt, new IsEmbarkedTag { VehicleEntity = crew });
                Tick(); Tick();
                Assert.Equal(0, calls);                                                   // ⛔ not while he is in his arms
                w.RemoveComponent<IsEmbarkedTag>(hurt);
                w.GetComponentRW<PassengerBuffer>(crew).Count = 0;
                w.GetComponentRW<SimTransform>(hurt).Position = ccs;                      // laid down at the CCS
            }
            Tick(); Tick(); Tick();
            Assert.Equal(rescued ? 1 : 0, calls);
        }

        /// <summary>⭐ <c>FR-3</c> — a casualty lying in the fire's danger is found; one well clear of it is not.</summary>
        [Fact]
        public void CE13332_ACasualtyInTheFiresDanger_IsFound_AndOneWellClearIsNot()
        {
            var w = World();
            var scene = new Vector3(100f, 100f, 0f);
            Burning(w, scene);

            var hurt = Man(w, new Vector3(104f, 100f, 0f), hp: 5);          // 4 m from the fire — in its danger
            Assert.True(Injury.StateOf(w, hurt) is InjuryState.Incapacitated or InjuryState.Wounded,
                "the staged man must really be a casualty, else this row proves nothing");
            Assert.Equal(hurt, FireResponseBehavior.CasualtyInDanger(w, scene, 40f));

            // ⛔ a hale man in the same place is no rescue
            var w2 = World();
            Burning(w2, scene);
            Man(w2, new Vector3(104f, 100f, 0f), hp: 100);
            Assert.True(FireResponseBehavior.CasualtyInDanger(w2, scene, 40f).IsNull);

            // ⛔ and a casualty WELL CLEAR of the fire is the medics' (MD-2), not a firefighter's rescue
            var w3 = World();
            Burning(w3, scene);
            Man(w3, new Vector3(100f + FireResponseBehavior.DangerM + 10f, 100f, 0f), hp: 5);
            Assert.True(FireResponseBehavior.CasualtyInDanger(w3, scene, 40f).IsNull);
        }

        /// <summary>
        /// ⭐⭐ <c>FR-2</c>, the realism row: while a man lies in the fire, the play stays in RESCUE and the engine is NOT set to work.
        /// ⭐ Once nobody is in danger it moves to FIGHT. ⛔ The reverse order is what the rule forbids.
        /// </summary>
        [Fact]
        public void CE13332_TheEngineIsNotSetToWork_WhileAManLiesInTheFire()
        {
            var w = World();
            var scene = new Vector3(100f, 100f, 0f);
            Burning(w, scene);
            var hurt = Man(w, new Vector3(104f, 100f, 0f), hp: 5);
            var crew = Man(w, new Vector3(90f, 100f, 0f), hp: 100);
            var engine = Man(w, new Vector3(85f, 100f, 0f), hp: 100);      // stands in for the engine entity
            var fc = Commander(w, crew, engine);

            var p = new FireResponseBehavior.FireResponseParams
            {
                Scene = scene, Ccs = new Vector3(60f, 100f, 0f), SearchMetres = 40f, EnginePacked = (long)engine.PackedValue,
            };
            var s = new FireResponseBehavior.FireResponseState();

            for (int i = 0; i < 5; i++) Assert.Equal(NodeStatus.Running, FireResponseBehavior.Tick(ref p, ref s, fc, w));
            Assert.Equal((byte)FireResponseBehavior.Phase.Rescue, s.Phase);
            Assert.Equal(0, s.EngineWorking);                               // ⛔ NOT set to work while he lies there

            // ⭐ he is carried clear (here: healed past the casualty line) ⇒ the play moves to the fire
            w.SetComponent(hurt, new Health { Current = 100, Max = 100 });
            Assert.Equal(NodeStatus.Running, FireResponseBehavior.Tick(ref p, ref s, fc, w));
            Assert.Equal((byte)FireResponseBehavior.Phase.Fight, s.Phase);
            Assert.Equal(1, s.EngineWorking);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13436</c> (the user, watching <c>lc-showcase-square</c>: "no firefighters on scene, only the fire truck") — a STATION's group is its engine alone, its crew rides in it: with a man lying in the
        /// fire the engine is sent at once (the rescuers are in it), nobody is ordered while he still sits in it, the first man OUT goes in for him — never the driver — and when he is saved the rescuer takes up his hose.
        /// 🔴 Red-proofs (compiling): the crew not read from the engine ⇒ it never leaves · the driver counted ⇒ he is sent in.
        /// </summary>
        [Fact]
        public void CE13436_AStationsEngine_BringsItsOwnRescuers()
        {
            var w = World();
            if (!w.TryGetTable(typeof(SubordinateOrders), out _)) w.RegisterManagedComponent<SubordinateOrders>();
            var scene = new Vector3(100f, 100f, 0f);
            Burning(w, scene);
            var hurt = Man(w, new Vector3(104f, 100f, 0f), hp: 5);
            var engine = Man(w, new Vector3(0f, 100f, 0f), hp: 100);
            var driver = Man(w, new Vector3(0f, 100f, 0f), hp: 100);
            var man = Man(w, new Vector3(0f, 100f, 0f), hp: 100);
            foreach (var m in new[] { driver, man }) if (!w.HasComponent<PersonCarrier>(m)) w.AddComponent(m, new PersonCarrier());
            var seats = new CarrierSeats { SeatCount = 2 };
            seats.Roles[0] = SeatRole.Driver; seats.Roles[1] = SeatRole.Passenger;
            w.AddComponent(engine, seats);
            var aboard = new PassengerBuffer { Count = 2 };
            aboard.Passengers[0] = driver; aboard.Passengers[1] = man;
            w.AddComponent(engine, aboard);
            w.AddComponent(driver, new IsEmbarkedTag { VehicleEntity = engine, Seat = 0 });
            w.AddComponent(man, new IsEmbarkedTag { VehicleEntity = engine, Seat = 1 });
            var fc = Commander(w, engine);
            w.AddComponent(fc, new BehaviorState { InstanceId = 5, ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.FireResponse) });
            var p = new FireResponseBehavior.FireResponseParams { Scene = scene, Ccs = new Vector3(60f, 100f, 0f), SearchMetres = 40f, EnginePacked = (long)engine.PackedValue };
            var s = new FireResponseBehavior.FireResponseState();

            FireResponseBehavior.Tick(ref p, ref s, fc, w);
            Assert.Equal((1, 1), (s.CrewCount, s.EngineWorking));
            Assert.True(CommandOrders.LastOrder(w, fc, engine, out var order, out _));
            Assert.Equal(BehaviorNames.Firefight, order);
            Assert.False(CommandOrders.LastOrder(w, fc, man, out _, out _));       // he still rides

            w.RemoveComponent<IsEmbarkedTag>(man);                                   // out at the scene
            FireResponseBehavior.Tick(ref p, ref s, fc, w);
            Assert.True(CommandOrders.LastOrder(w, fc, man, out order, out _));
            Assert.Equal(BehaviorNames.CarryCasualty, order);
            Assert.False(CommandOrders.LastOrder(w, fc, driver, out _, out _));

            w.SetComponent(hurt, new Health { Current = 100, Max = 100 });           // saved
            FireResponseBehavior.Tick(ref p, ref s, fc, w);
            CommandOrders.LastOrder(w, fc, man, out order, out _);
            Assert.Equal(BehaviorNames.Extinguish, order);
        }

        /// <summary>⭐ <c>CE-13436</c> — the fire out, the engine calls its crew back in and is not done before they are aboard; a man with a casualty in his arms is not called.
        /// 🔴 Red-proof (the old ending): Success the moment the fire is out ⇒ nobody is called ⇒ red.</summary>
        [Fact]
        public void CE13436_TheFireOut_TheCrewClimbsBackIn()
        {
            var w = World();
            if (!w.TryGetTable(typeof(SubordinateOrders), out _)) w.RegisterManagedComponent<SubordinateOrders>();
            var engine = Man(w, new Vector3(80f, 100f, 0f), hp: 100);
            var man = Man(w, new Vector3(90f, 100f, 0f), hp: 100);
            var bearer = Man(w, new Vector3(92f, 100f, 0f), hp: 100);
            var hurt = Man(w, new Vector3(92f, 100f, 0f), hp: 5);
            foreach (var m in new[] { man, bearer }) if (!w.HasComponent<PersonCarrier>(m)) w.AddComponent(m, new PersonCarrier());
            var arms = new PassengerBuffer { Count = 1 }; arms.Passengers[0] = hurt;
            w.AddComponent(bearer, arms);
            w.AddComponent(engine, new PassengerBuffer());
            w.AddComponent(engine, new BehaviorState { InstanceId = 7, ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.Firefight) });
            var p = new FirefightParams { Target = new Vector3(100f, 100f, 0f), SearchMetres = 40f, StandOffMetres = 15f, Seconds = 900f };
            var s = new FirefightState { Started = 1, StartedAt = (SimInstant)90.0, Stage = 3, CrewCount = 2, Crew0 = man, Crew1 = bearer };

            for (int i = 0; i < 3; i++) Assert.Equal(NodeStatus.Running, FirefightBehavior.Run(ref p, ref s, engine, w));
            Assert.True(CommandOrders.LastOrder(w, engine, man, out var order, out _));
            Assert.Equal(BehaviorNames.Embark, order);
            Assert.False(CommandOrders.LastOrder(w, engine, bearer, out _, out _));

            ref var aboard = ref w.GetComponentRW<PassengerBuffer>(engine);
            aboard.Count = 2; aboard.Passengers[0] = man; aboard.Passengers[1] = bearer;
            Assert.Equal(NodeStatus.Success, FirefightBehavior.Run(ref p, ref s, engine, w));
        }

        /// <summary>⭐ <c>CE-13436</c> — every ground vehicle a station holds rides with a crew (a driver at least, and someone to get out): the fire engine's seats were empty.</summary>
        [Fact]
        public void CE13436_EveryStationsVehicle_HasACrew()
        {
            var db = (Fdp.Interfaces.ITkbDatabase)HrotEnvironment.CreateTkb();
            foreach (long station in new[] { TkbEntityTypes.Station_Hospital, TkbEntityTypes.Station_Fire, TkbEntityTypes.Station_Police, TkbEntityTypes.Station_News })
                foreach (var held in db.GetByType(station)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneStockDto>()!.Entries)
                {
                    var t = db.GetByType(held.Type)!;
                    var seats = t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>()?.Seats;
                    Assert.True(seats is { Count: > 0 }, t.Name);
                    Assert.True(seats!.Exists(x => x.Role == SeatRole.Driver && x.StartWith != 0), $"{t.Name}: nobody drives it");
                    Assert.True(seats.Exists(x => x.Role != SeatRole.Driver && x.StartWith != 0), $"{t.Name}: nobody can get out of it");
                }
            Assert.Equal(4, db.GetByType(TkbEntityTypes.Truck_FireEngine)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>()!.Seats.FindAll(x => x.StartWith == TkbEntityTypes.Civilian_Firefighter).Count);
        }

        /// <summary>⭐ The engine is NAMED by the order, never sniffed — and it is never sent as a stretcher bearer.</summary>
        [Fact]
        public void CE13331_TheNamedEngine_IsNeverTheStretcherBearer()
        {
            var w = World();
            var crew = Man(w, new Vector3(90f, 100f, 0f), hp: 100);
            var engine = Man(w, new Vector3(85f, 100f, 0f), hp: 100);
            var fc = Commander(w, engine, crew);                            // ⚠ the engine is FIRST in the roster
            Assert.Equal(crew, FireResponseBehavior.FreeCrewman(w, fc, (long)engine.PackedValue));
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13350</c> (`2026-12-30`) — THE FIREFIGHT ORDER CARRIES A DURATION AND A STAND-OFF.
        /// <para>🔴 The defect this pins, measured on `ir-blast-fire`: the first build's json sent only <c>Target</c> and <c>SearchMetres</c>, so
        /// <c>Seconds</c> defaulted to <b>0</b> — and <c>FirefightBehavior.Run</c> opens with
        /// <c>if (now - StartedAt >= p.Seconds) { ReleaseFire; return Success; }</c>. ⇒ the engine FINISHED ITS FIGHT ON THE FIRST TICK, every tick,
        /// and never fired a drop, while its task still read <c>Firefight</c> — so every order-level check PASSED and only
        /// <c>WeaponAmmo.Ammo0</c> never falling gave it away.</para>
        /// ⭐ And <c>StandOffMetres</c> 0 would have parked the engine ON the fire, against `SP-4` / `R-4459`'s 15 m hazard.
        /// 🔴 Red-proof (compiles): either constant set to 0 ⇒ its row red.
        /// </summary>
        [Fact]
        public void CE13350_TheFirefightOrder_LastsLongerThanOneTick_AndStopsShortOfTheFire()
        {
            string json = FireResponseBehavior.FirefightJson(new System.Numerics.Vector3(100f, 200f, 1f), 40f);

            // ⭐⭐ a fight that ends on its first tick is not a fight
            Assert.Contains("\"Seconds\"", json);
            Assert.True(FireResponseBehavior.FirefightSeconds > 1f,
                $"Seconds={FireResponseBehavior.FirefightSeconds}: Firefight returns Success as soon as now-StartedAt >= Seconds");
            // ⭐ and it stops short of the burning house (SP-4 / R-4459)
            Assert.Contains("\"StandOffMetres\"", json);
            Assert.Equal(15f, FireResponseBehavior.FirefightStandOffMetres);
            // ⭐ the house and the reach are still there
            Assert.Contains("\"Target\"", json);
            Assert.Contains("\"SearchMetres\"", json);
        }

    }
}
