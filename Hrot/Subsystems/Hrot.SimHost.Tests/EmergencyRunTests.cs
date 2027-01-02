using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13324</c> / <c>CE-13325</c> (<c>R-4456</c>; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md **§16a**) — the emergency run's
    /// LEG MACHINE and the two decisions §18.2's revised <c>IR-28</c> turns on: the vehicle **waits at the RVP until called in**, and it takes priority home
    /// **only while carrying a P1 / P2**.
    /// <para>⛔ These rails exist because §16's own sequence diagram would have produced the WRONG trip — no RVP, priority both ways. Each row below is a
    /// thing that diagram got wrong.</para>
    /// 🔴 Red-proofs (each a compiling mutation): <c>Next(ToRvp)</c> → <c>ToStand</c> (skipping the wait) ⇒ the staging rows red · <c>RoadUseOf</c> returning
    /// <c>InTrafficPriority</c> for <c>Home</c> always ⇒ the empty-ambulance rows red · <c>BeaconOn</c> always true ⇒ the beacon-off row red ·
    /// <c>RoadUseOf</c> ignoring <c>trafficRuns</c> ⇒ the no-traffic row red (the <c>CE-9010</c> stranding trap).
    /// </summary>
    public sealed class EmergencyRunTests
    {
        private static EntityRepository World()
        {
            var w = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(w);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(w);
            return w;
        }

        private static Entity Vehicle(EntityRepository w, Vector3 at)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.AddComponent(e, new LocomotionChannel());
            w.AddComponent(e, new BehaviorState { ActiveBehaviorHash = BehaviorHash.FromName(BehaviorNames.EmergencyRun), Origin = BehaviorOrigin.Operator });
            return e;
        }

        // ───────────────────────── the legs ─────────────────────────

        /// <summary>⭐ §16a's state diagram, walked end to end: every leg has exactly one successor and the run ENDS. ⛔ A machine that cannot reach
        /// <c>Done</c> is a vehicle that never returns to stock (<c>IR-29</c>).</summary>
        [Fact]
        public void CE13324_TheLegsRunFromTheBayToDoneAndEndThere()
        {
            var leg = EmergencyRunBehavior.Leg.OutOfBay;
            var seen = new System.Collections.Generic.List<EmergencyRunBehavior.Leg>();
            for (int guard = 0; guard < 32 && leg != EmergencyRunBehavior.Leg.Done; guard++)
            {
                seen.Add(leg);
                leg = EmergencyRunBehavior.Next(leg);
            }
            Assert.Equal(EmergencyRunBehavior.Leg.Done, leg);
            Assert.Equal(new[]
            {
                EmergencyRunBehavior.Leg.OutOfBay, EmergencyRunBehavior.Leg.ToRvp, EmergencyRunBehavior.Leg.AtRvp,
                EmergencyRunBehavior.Leg.ToStand, EmergencyRunBehavior.Leg.Working, EmergencyRunBehavior.Leg.ToExitRoad,
                EmergencyRunBehavior.Leg.Home, EmergencyRunBehavior.Leg.IntoBay,
            }, seen);
            // ⭐ THE ROW §16's diagram would have failed: the RVP is ON the way out, between the SUMO leg and the scene.
            Assert.Equal(EmergencyRunBehavior.Leg.AtRvp, EmergencyRunBehavior.Next(EmergencyRunBehavior.Leg.ToRvp));
            Assert.Equal(EmergencyRunBehavior.Leg.Done, EmergencyRunBehavior.Next(EmergencyRunBehavior.Leg.Done));
        }

        // ───────────────────────── the staging wait (CE-13324) ─────────────────────────

        /// <summary>⭐ <c>ir-staging</c>'s realism row, as a rail: a vehicle that has reached the RVP and has NOT been called in STAYS there — it does not
        /// drive into the cordon. ⛔ §16's diagram had no such state at all.</summary>
        [Fact]
        public void CE13324_AtTheRvpUncalled_ItWaits_AndDoesNotDriveIntoTheCordon()
        {
            var w = World();
            var v = Vehicle(w, new Vector3(0, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams
            {
                Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(150, 0, 0),
                Home = new Vector3(0, 0, 0), Speed = 12f, CalledIn = 0,
            };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.AtRvp };

            for (int i = 0; i < 20; i++)
                Assert.Equal(NodeStatus.Running, EmergencyRunBehavior.Tick(ref p, ref s, v, w));
            Assert.Equal((byte)EmergencyRunBehavior.Leg.AtRvp, s.Leg);   // ⛔ still staged after 20 ticks

            // ⭐ and the moment it is called in, it goes — on ITS OWN call, not a timer
            p.CalledIn = 1;
            Assert.Equal(NodeStatus.Running, EmergencyRunBehavior.Tick(ref p, ref s, v, w));
            Assert.Equal((byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        // ───────────────────────── the ambulance's wait for its casualty (CE-13330) ─────────────────────────

        /// <summary>
        /// ⭐⭐ <c>CE-13330</c> (MD-4, §21.8) — AN AMBULANCE HOLDS ITS STAND UNTIL ITS CASUALTY IS ABOARD, then drives. ⭐ The PASSENGER is
        /// the signal, never a timer and never a blackboard the vehicle cannot see: the medics stretcher him in, `CarriesCasualty` turns true,
        /// and only then does the run leave for the hospital.
        /// 🔴 Red-proof (compiles): drop the WaitsForCasualty hold ⇒ it leaves the scene empty on its first tick at the stand.
        /// </summary>
        [Fact]
        public void CE13330_AnAmbulanceWaitsAtItsStandUntilTheCasualtyIsAboard()
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200, 0, 0));
            w.AddComponent(v, new PassengerBuffer());
            var p = new EmergencyRunBehavior.EmergencyRunParams
            {
                Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(150, 0, 0),
                Home = new Vector3(0, 0, 0), Speed = 12f, CalledIn = 1, WaitsForCasualty = 1,
            };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.Working };

            for (int i = 0; i < 20; i++)
                Assert.Equal(NodeStatus.Running, EmergencyRunBehavior.Tick(ref p, ref s, v, w));
            Assert.Equal((byte)EmergencyRunBehavior.Leg.Working, s.Leg);   // ⛔ still at the scene after 20 ticks — nobody is aboard

            // ⭐ the casualty is stretchered aboard: an INCAPACITATED passenger, which is what CarriesCasualty reads
            var casualty = w.CreateEntity();
            w.AddComponent(casualty, new SimTransform { Position = new Vector3(200, 0, 0), Rotation = Quaternion.Identity });
            w.AddComponent(casualty, new Fdp.Toolkit.Combat.Components.Health { Current = 20f, Max = 100f });
            w.AddComponent(casualty, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, BleedPerSecond = 0.01f });
            var buffer = w.GetComponentRO<PassengerBuffer>(v);
            buffer.Passengers[0] = casualty;
            buffer.Count = 1;
            w.SetComponent(v, buffer);

            Assert.Equal(NodeStatus.Running, EmergencyRunBehavior.Tick(ref p, ref s, v, w));
            Assert.Equal((byte)EmergencyRunBehavior.Leg.ToExitRoad, s.Leg);   // ⭐ now it goes
            Assert.Equal(1, s.CarriesCasualty);                               // ⭐ and it knows it carries one (the home leg is decided here)
        }

        private static Entity Person(EntityRepository w, Vector3 at, float health)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
            w.AddComponent(e, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, BleedPerSecond = 0.01f });
            return e;
        }

        /// <summary>⭐⭐ <c>CE-13462</c> ② (R-4482) — A BODY ABOARD IS A LOAD: the stand is released by it (§10a — the dead ride to the hospital too) — ⛔ it is no casualty:
        /// no priority, no beacon. 🔴 Red-proof: the hold reads <c>CarriesCasualty</c> again ⇒ it holds the stand for ever with the body aboard.</summary>
        [Fact]
        public void CE13462_ABodyAboard_IsALoad_ItLeavesWithItWithoutPriority()
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200, 0, 0));
            var buffer = new PassengerBuffer();
            buffer.Passengers[0] = Person(w, new Vector3(200, 0, 0), 0f); buffer.Count = 1;   // a body
            w.AddComponent(v, buffer);
            var p = new EmergencyRunBehavior.EmergencyRunParams
            {
                Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(150, 0, 0),
                Home = new Vector3(0, 0, 0), Speed = 12f, CalledIn = 1, WaitsForCasualty = 1,
            };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.Working };
            Assert.Equal(NodeStatus.Running, EmergencyRunBehavior.Tick(ref p, ref s, v, w));
            Assert.Equal((byte)EmergencyRunBehavior.Leg.ToExitRoad, s.Leg);
            Assert.Equal((0, 1), (s.CarriesCasualty, s.CarriesBody));
        }

        /// <summary>⭐⭐ <c>CE-13462</c> ② (🔒 R-4482: "the ambulance comes back for the dead after admitting") — home from a run that carried someone, with a body still
        /// lying at its stand: it goes back to the stand; with none, home as before. 📐 lc-showcase-armed-response: the dead lay there for good. 🔴 Red-proof: the return
        /// removed ⇒ it goes into its bay with the body still lying there.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13462_HomeWithABodyStillAtItsStand_ItGoesBackForIt(bool bodyThere)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(0, 0, 0));
            w.AddComponent(v, new PassengerBuffer());
            w.SetComponent(v, new LocomotionChannel { Status = NodeStatus.Success });
            if (bodyThere) Person(w, new Vector3(205, 0, 0), 0f);
            Person(w, new Vector3(500, 0, 0), 0f);                                  // ⛔ a body far from its stand is not its job
            var p = new EmergencyRunBehavior.EmergencyRunParams
            {
                Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(150, 0, 0),
                Home = new Vector3(0, 0, 0), Speed = 12f, CalledIn = 1, WaitsForCasualty = 1,
            };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.Home, Issued = 1, CarriesCasualty = 1 };
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(bodyThere ? (byte)EmergencyRunBehavior.Leg.ToStand : (byte)EmergencyRunBehavior.Leg.IntoBay, s.Leg);
            Assert.Equal(bodyThere ? 1 : 0, s.ReturnsForTheDead);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-15056</c> — the hurt man is in and his medic is still walking to his door: the ambulance stands (📐 T119: it drove off that tick and killed him). Aboard, or his claim run out
        /// ⇒ it goes. 🔴 Red-proof (compiles): <c>MedicComes</c> never asked ⇒ it leaves at once.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE15056_ALoadedAmbulance_WaitsForTheMedicWhoIsGettingIn(bool heGetsIn)
        {
            var w = World();
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.CasualtyClaim>()) w.RegisterComponent<Fdp.Toolkit.Combat.Components.CasualtyClaim>();
            var v = Vehicle(w, new Vector3(200, 0, 0));
            var casualty = w.CreateEntity();
            w.AddComponent(casualty, new Fdp.Toolkit.Combat.Components.Health { Current = 20f, Max = 100f });
            w.AddComponent(casualty, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, BleedPerSecond = 0.01f });
            var load = new PassengerBuffer { Count = 1 };
            load.Passengers[0] = casualty;
            w.AddComponent(v, load);
            var medic = w.CreateEntity();
            w.AddComponent(medic, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            w.AddComponent(medic, new Fdp.Toolkit.Combat.Components.CasualtyClaim { Casualty = (long)casualty.PackedValue, Until = 60, Boards = v });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(150, 0, 0), Speed = 12f, CalledIn = 1, WaitsForCasualty = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.Working };
            void At(float t) { w.SetSimulationTime(t); w.SetSingleton(new GlobalTime { TotalTime = t }); EmergencyRunBehavior.Tick(ref p, ref s, v, w); }

            for (float t = 1f; t < 10f; t += 1f) At(t);
            Assert.Equal((byte)EmergencyRunBehavior.Leg.Working, s.Leg);
            if (heGetsIn) w.AddComponent(medic, new IsEmbarkedTag { VehicleEntity = v, Seat = 1 });
            At(heGetsIn ? 11f : 61f);
            Assert.Equal((byte)EmergencyRunBehavior.Leg.ToExitRoad, s.Leg);
        }

        /// <summary>
        /// ⛔⛔ <c>CE-13330</c> — A FIRE ENGINE IS UNTOUCHED: a run that loads nobody (<c>WaitsForCasualty = 0</c>) leaves its stand as it always
        /// did. 📌 Without this the hold would freeze every fire engine at the scene for ever — the reason the wait is a FLAG and not the default.
        /// </summary>
        [Fact]
        public void CE13330_ARunThatLoadsNobody_LeavesItsStandAsBefore()
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams
            {
                Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(150, 0, 0),
                Home = new Vector3(0, 0, 0), Speed = 12f, CalledIn = 1, WaitsForCasualty = 0,
            };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.Working };

            Assert.Equal(NodeStatus.Running, EmergencyRunBehavior.Tick(ref p, ref s, v, w));
            Assert.Equal((byte)EmergencyRunBehavior.Leg.ToExitRoad, s.Leg);
            Assert.Equal(0, s.CarriesCasualty);
        }

        /// <summary>
        /// ⭐ <c>CE-13375</c> (D4) — the police car at an arrest leaves once its officer got out and is back: nobody out ⇒ it holds; the prisoner aboard instead of the officer ⇒
        /// it still holds. 🔴 Red-proofs (compiling): the WaitsForCrew clause dropped ⇒ it leaves at once · a man in custody counted as crew ⇒ it leaves without its officer.
        /// </summary>
        [Fact]
        public void CE13375_ThePoliceCar_WaitsForItsOfficer_AndAPrisonerAboardIsNoCrew()
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200, 0, 0));
            w.AddComponent(v, new PassengerBuffer());
            var driver = w.CreateEntity();
            var officer = w.CreateEntity();
            var prisoner = w.CreateEntity();
            w.AddComponent(prisoner, new Fdp.Toolkit.Civilians.Custody { Restrained = 1 });
            void Aboard(params Entity[] riders)
            {
                var buffer = new PassengerBuffer { Count = (byte)riders.Length };
                for (int i = 0; i < riders.Length; i++) buffer.Passengers[i] = riders[i];
                w.SetComponent(v, buffer);
            }
            var p = new EmergencyRunBehavior.EmergencyRunParams
            {
                Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(150, 0, 0),
                Home = new Vector3(0, 0, 0), Speed = 12f, CalledIn = 1, WaitsForCrew = 1,
            };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.Working };
            void Holds(string why)
            {
                for (int i = 0; i < 5; i++) Assert.Equal(NodeStatus.Running, EmergencyRunBehavior.Tick(ref p, ref s, v, w));
                Assert.True(s.Leg == (byte)EmergencyRunBehavior.Leg.Working, why);
            }

            Aboard(officer, driver);
            Holds("nobody got out");
            Aboard(driver);
            Holds("the officer is out");
            Aboard(driver, prisoner);
            Holds("the prisoner aboard is not the officer");
            Aboard(driver, prisoner, officer);
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal((byte)EmergencyRunBehavior.Leg.ToExitRoad, s.Leg);
        }

        /// <summary>
        /// ⭐ <c>CE-13401</c> — the officer is out BEFORE the run calls itself Working (the HQ saw the car at its stand first): the car still knows it set out with two, holds
        /// until he is back, then leaves. 🔴 Red-proof: the crew counted only once Working ⇒ it never leaves.
        /// </summary>
        [Fact]
        public void CE13401_AnOfficerOutBeforeTheStand_IsStillWaitedFor_AndTheCarLeavesWithHim()
        {
            var w = World();
            var v = Vehicle(w, new Vector3(150, 0, 0));
            w.AddComponent(v, new PassengerBuffer());
            var driver = w.CreateEntity();
            var officer = w.CreateEntity();
            void Aboard(params Entity[] riders)
            {
                var buffer = new PassengerBuffer { Count = (byte)riders.Length };
                for (int i = 0; i < riders.Length; i++) buffer.Passengers[i] = riders[i];
                w.SetComponent(v, buffer);
            }
            var p = new EmergencyRunBehavior.EmergencyRunParams
            {
                Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(150, 0, 0),
                Home = new Vector3(0, 0, 0), Speed = 12f, CalledIn = 1, WaitsForCrew = 1,
            };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand };
            Aboard(officer, driver);
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);   // on its way
            Aboard(driver);                                   // he is out before the run is Working
            s.Leg = (byte)EmergencyRunBehavior.Leg.Working;
            for (int i = 0; i < 5; i++) EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal((byte)EmergencyRunBehavior.Leg.Working, s.Leg);
            Aboard(driver, officer);
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal((byte)EmergencyRunBehavior.Leg.ToExitRoad, s.Leg);
        }

        private static void TrafficIsRunning(EntityRepository w)
        {
            w.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainDefinition { Name = "t", SumoNet = new Fdp.Toolkit.Terrain.TerrainSumoNet("t.net.xml", 0, 0) });
            w.AddComponent(w.CreateEntity(), Fdp.Toolkit.Traffic.TrafficDemand.Default);
        }

        /// <summary>⭐⭐ <c>CE-13364</c> — a run STARTS in the traffic with right of way where SUMO drives: the way out of the bay is no trip of its own. 🔴 Red-proof (compiles): the
        /// OutOfBay pass dropped ⇒ the first move goes to the rendezvous with RoadUse Never (📐 live: the whole way across yards, siren dark). With no traffic: as before.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13364_WhereTrafficRuns_TheRunStartsInIt(bool traffic)
        {
            var w = World();
            if (traffic) TrafficIsRunning(w);
            var v = Vehicle(w, new Vector3(0, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(100, 0, 0), Speed = 12f };
            var s = default(EmergencyRunBehavior.EmergencyRunState);
            for (int i = 0; i < 3 && s.Issued == 0; i++) EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(1, s.Issued);
            Assert.Equal(traffic ? (byte)EmergencyRunBehavior.Leg.ToRvp : (byte)EmergencyRunBehavior.Leg.OutOfBay, s.Leg);
        }

        /// <summary>⭐⭐ <c>CE-13364</c> — its own way to the stand goes ROUND the wrecks: coming from ahead it is sent beside their near end, then beside their far end, then to the
        /// stand behind them; a way that clears them is straight; a run with no wrecks is untouched. 🔴 Red-proof (compiles): <c>WayRound</c> returning the goal ⇒ red (📐 live:
        /// the police car hit the burning car).</summary>
        [Fact]
        public void CE13364_TheWayToTheStand_GoesRoundTheWrecks()
        {
            var p = new EmergencyRunBehavior.EmergencyRunParams { RoundFrom = new Vector3(95, 0, 0), RoundTo = new Vector3(105, 0, 0), RoundStep = new Vector3(0, 3.5f, 0) };
            var stand = new Vector3(80, 0, 0);
            var here = new Vector3(130, 0, 0);
            int legs = 0;
            while (true)
            {
                var next = EmergencyRunBehavior.WayRound(here, stand, in p);
                for (int i = 0; i <= 50; i++)
                {
                    var x = Vector3.Lerp(here, next, i / 50f);
                    Assert.False(x.X is > 94f and < 106f && MathF.Abs(x.Y) < 2.5f, $"through the wrecks at {x}");
                }
                here = next;
                if (next == stand) break;
                Assert.True(++legs <= 3, "it never gets there");
            }
            Assert.Equal(2, legs);
            Assert.Equal(stand, EmergencyRunBehavior.WayRound(new Vector3(60, 0, 0), stand, in p));                                        // from behind: straight
            Assert.Equal(stand, EmergencyRunBehavior.WayRound(new Vector3(130, 0, 0), stand, new EmergencyRunBehavior.EmergencyRunParams()));   // nothing to go round
        }

        private static unsafe RoadUse IssuedRoadUse(EntityRepository w, Entity e)
        {
            var ch = w.GetComponentRO<LocomotionChannel>(e);
            Assert.Equal(NavigationConstants.ActionIdMoveTo, ch.ActiveAction);
            MoveToParams p = *(MoveToParams*)ch.Params;
            return NavigationConstants.RoadUseOf(p.Flags);
        }

        /// <summary>⭐ <c>CE-13364</c> — at an accident the last metres to the stand (in the closed lane) are driven straight, never along the street's lanes; at every other incident along the
        /// street (CE-18116). 🔴 Red-proof (compiles): <c>atAccident</c> ignored ⇒ red (📐 <c>ir-traffic-accident</c>: past the wrecks into a side street, the driver bled out).</summary>
        [Theory]
        [InlineData(true, RoadUse.Never)]
        [InlineData(false, RoadUse.StronglyPrefer)]
        public void CE13364_AtAnAccident_TheWayToTheStand_IsNotTheStreets(bool accident, RoadUse use)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(170f, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1, RoundStep = accident ? new Vector3(0, 3.5f, 0) : Vector3.Zero };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand };
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(1, s.Issued);
            Assert.Equal(use, IssuedRoadUse(w, v));
        }

        /// <summary>⭐⭐ <c>CE-13434</c> — its move says "arrived" 7 m off its stand (the move's radius): it stops THERE, its hull does not go on to the point. 🔴 Red-proof: no stop on arrival ⇒ the move order still stands. At an accident it drives on to its place.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE13434_ArrivedNearItsStand_ItStopsThere(bool accident)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(170f, 7f, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1, WaitsForCasualty = 1, RoundStep = accident ? new Vector3(0, 3.5f, 0) : Vector3.Zero };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Slowly = 1 };
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            s.Slowly = 1;
            Assert.Equal(NavigationConstants.ActionIdMoveTo, w.GetComponentRO<LocomotionChannel>(v).ActiveAction);
            w.GetComponentRW<SimTransform>(v).Position = new Vector3(200f, 7f, 0);
            w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Success;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal((byte)EmergencyRunBehavior.Leg.Working, s.Leg);
            Assert.Equal(accident, w.GetComponentRO<LocomotionChannel>(v).ActiveAction == NavigationConstants.ActionIdMoveTo);
        }

        /// <summary>⭐ <c>CE-13364</c> — a vehicle that has come to its stand stops there though its move still runs. 🔴 Red-proof (compiles): the OnStandM stop dropped ⇒ it stays on
        /// ToStand (📐 live: the move failed beside a queue and the retry drove it round the block).</summary>
        [Theory]
        [InlineData(3f, true)]
        [InlineData(6f, false)]
        public void CE13364_AtItsStand_ItStops_ThoughItsMoveStillRuns(float metresOff, bool there)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - metresOff, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1, HoldsStand = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            ref var channel = ref w.GetComponentRW<LocomotionChannel>(v);
            channel.Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(there ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        /// <summary>
        /// ⭐ <c>CE-15054</c> (📄 DESIGN_Living_City_Everyday_Calls §9) — at an accident its place is full of the queue: it is pushed aside, passes level with its stand and moves away again ⇒ it stops there, its crew walks
        /// the rest. Still coming nearer, never near it, or no accident: it drives on. 🔴 Red-proof (compiling): <c>PastIt</c> answering false ⇒ the first row drives on (📐 28 m past, and past the wrecks).
        /// </summary>
        [Theory]
        [InlineData(8.5f, 2f, 4f, true, true)]
        [InlineData(8.5f, 6f, 3f, true, false)]
        [InlineData(15f, 2f, 8f, true, false)]
        [InlineData(8.5f, 2f, 4f, false, false)]
        public void CE15054_PastItsStandAtAnAccident_ItStopsLevelWithIt(float aside, float before, float then, bool accident, bool stops)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - before, aside, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1, HoldsStand = 1 };
            if (accident) { p.RoundFrom = new Vector3(214, 0, 0); p.RoundTo = new Vector3(222, 0, 0); p.RoundStep = new Vector3(0, 3.5f, 0); }
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal((byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
            w.GetComponentRW<SimTransform>(v).Position = new Vector3(stops || accident && aside > 10f || !accident ? 200f + then : 200f - then, aside, 0);
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(stops ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        /// <summary>⭐ <c>CE-15046</c> — a wreck ON its stand: it stops as soon as it is near, whichever way it faces, and is on its stand there; with the stand free it drives on.
        /// 🔴 Red-proof (compiles): WreckOn answers false ⇒ the first row drives on (📐 <c>ir-incident-medics</c>: round the block for a stand it could not reach).</summary>
        [Theory]
        [InlineData(3f, true)]
        [InlineData(12f, false)]
        public void CE15046_AWreckOnItsStand_ItStopsNear(float wreckOffStand, bool stops)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(180f, 0, 0));
            w.GetComponentRW<SimTransform>(v).Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI);   // it faces away
            var wreck = w.CreateEntity();
            w.AddComponent(wreck, new SimTransform { Position = new Vector3(200f, wreckOffStand, 0), Rotation = Quaternion.Identity });
            w.AddComponent(wreck, new CarKinem.Core.VehicleParams { Length = 4.5f, Class = CarKinem.Core.VehicleClass.PersonalCar });
            w.AddComponent(wreck, new Fdp.Toolkit.Combat.Components.Health { Current = 40, Max = 100 });
            w.AddComponent(wreck, new SimVelocity { Linear = new Vector3(0, 0, 0.51f) });   // blown up: a trace of vertical speed is not driving
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            ref var channel = ref w.GetComponentRW<LocomotionChannel>(v);
            channel.Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(stops ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
            Assert.Equal(stops, IncidentScene.OnItsStand(w, v, w.GetComponentRO<SimTransform>(v).Position, new Vector3(200, 0, 0), IncidentScene.CordonStandM));
        }

        /// <summary>⭐ <c>CE-15046</c> — a car standing short of its stand behind a wreck IS on its stand (its crew gets out); one still driving, or short of it for no reason, is not.
        /// 🔴 Red-proof (compiles): the stop-short half dropped ⇒ the first row (📐 <c>ir-incident-medics</c>: officers aboard 12 m off while a man bled out).</summary>
        [Theory]
        [InlineData(20f, true, 0f, true)]
        [InlineData(20f, true, 5f, false)]
        [InlineData(20f, false, 0f, false)]
        [InlineData(40f, true, 0f, false)]
        [InlineData(8f, false, 0f, true)]
        public void CE15046_StoppedShortByAWreck_ItIsOnItsStand(float metresOff, bool wreckAhead, float speed, bool onStand)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - metresOff, 0, 0));
            w.AddComponent(v, new SimVelocity { Linear = new Vector3(speed, 0, 0) });
            if (wreckAhead)
            {
                var wreck = w.CreateEntity();
                w.AddComponent(wreck, new SimTransform { Position = new Vector3(199f, 0, 0), Rotation = Quaternion.Identity });
                w.AddComponent(wreck, new CarKinem.Core.VehicleParams { Length = 4.5f, Class = CarKinem.Core.VehicleClass.PersonalCar });
                w.AddComponent(wreck, new Fdp.Toolkit.Combat.Components.Health { Current = 40, Max = 100 });
            }
            Assert.Equal(onStand, IncidentScene.OnItsStand(w, v, w.GetComponentRO<SimTransform>(v).Position, new Vector3(200, 0, 0), IncidentScene.CordonStandM));
        }

        /// <summary>⭐ <c>CE-18124</c> — leaving the scene, home nearer than the exit road: straight home; else by the exit road. 🔴 Red-proof: the rule dropped ⇒ row 1 · its distance dropped ⇒ row 2.</summary>
        [Theory]
        [InlineData(100f, true)]
        [InlineData(-400f, false)]   // home beyond the exit road (CE-13434: home the OTHER way is no reason for it)
        public void CE18124_HomeNearerThanTheExitRoad_ItDrivesStraightHome(float homeOff, bool straight)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(400, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(400, 0, 0), Home = new Vector3(200f - homeOff, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToExitRoad };
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(straight ? (byte)EmergencyRunBehavior.Leg.Home : (byte)EmergencyRunBehavior.Leg.ToExitRoad, s.Leg);
        }

        /// <summary>⭐⭐ <c>CE-13434</c> — within 60 m of a big incident's stand it drives at the scene's speed, in and out; farther off at its own; a move issued at the other speed is asked for again as it crosses over.
        /// 📐 ir-incident-medics: two ambulances met head-on there at 10 m/s and the man aboard died of it. 🔴 Red-proofs: the scene's speed not asked ⇒ rows 1, 3 · the crossing not looked for ⇒ the last two.</summary>
        [Theory]
        [InlineData(EmergencyRunBehavior.Leg.ToStand, 40f, 0, true, EmergencyRunBehavior.SceneSpeed)]
        [InlineData(EmergencyRunBehavior.Leg.ToStand, 90f, 0, true, 12f)]
        [InlineData(EmergencyRunBehavior.Leg.Home, 40f, 0, true, EmergencyRunBehavior.SceneSpeed)]
        [InlineData(EmergencyRunBehavior.Leg.ToStand, 50f, 1, false, 0f)]   // driving in at full speed: asks again
        [InlineData(EmergencyRunBehavior.Leg.Home, 70f, 2, false, 0f)]      // driving out slowly: asks again
        public void CE13434_OnTheScene_ItDrivesSlowly(EmergencyRunBehavior.Leg leg, float off, int issued, bool issues, float speed)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - off, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(0, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(0, 0, 0), Home = new Vector3(-400, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)leg, Issued = (byte)(issued == 0 ? 0 : 1), Own = 1, Slowly = (byte)(issued == 2 ? 1 : 0) };
            ref var channel = ref w.GetComponentRW<LocomotionChannel>(v);
            channel.Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(issues ? 1 : 0, s.Issued);
            if (!issues) return;
            unsafe { ref var c = ref w.GetComponentRW<LocomotionChannel>(v); fixed (byte* at = c.Params) Assert.Equal(speed, ((MoveToParams*)at)->Speed); }
        }

        /// <summary>⭐⭐ <c>CE-13465</c> — sent home from off the road, through the traffic: its first stretch back to the road it drives itself, and it asks for that move ONCE. 📐 lc-showcase-buffalo: still "on the scene" and not
        /// slow, it asked again every tick, no path ever came, and the police car stood in the park for good. 🔴 Red-proof: <c>Own</c> not looked at ⇒ asked again and again.</summary>
        [Fact]
        public void CE13465_HomeThroughTheTraffic_FromOffTheRoad_ItAsksOnce()
        {
            var w = World();
            TrafficIsRunning(w);
            var at = new Vector3(200, 0, 0);
            var v = Vehicle(w, at);
            w.AddComponent(v, new NavigationIntent { Mode = NavigationMode.PathToPoint });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = at, Stand = at, ExitRoad = at, Home = new Vector3(0, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.Home };
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal((1, 0), ((int)s.Issued, (int)s.Own));
            w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Running;
            var asked = w.GetComponentRO<LocomotionChannel>(v).ActionInstanceId;
            for (int i = 0; i < 10; i++) EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(asked, w.GetComponentRO<LocomotionChannel>(v).ActionInstanceId);
        }

        /// <summary>⭐⭐ <c>CE-13434</c> — leaving on its own way, it stands still with its move on: after <c>HeldSeconds</c> it asks for the move again (fresh tries to get free). It drives, or the traffic has it: not.
        /// 🔴 Red-proof: the rule dropped ⇒ row 1 · its two conditions dropped ⇒ rows 2, 3.</summary>
        [Theory]
        [InlineData(0f, false, true)]
        [InlineData(3f, false, false)]
        [InlineData(0f, true, false)]
        public void CE13434_StandingStillOnItsWayHome_ItAsksAgain(float speed, bool traffic, bool asks)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200, 0, 0));
            w.AddComponent(v, new SimVelocity { Linear = new Vector3(speed, 0, 0) });
            w.AddComponent(v, new NavigationIntent { Mode = traffic ? NavigationMode.Traffic : NavigationMode.PathToPoint });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(100, 0, 0), Home = new Vector3(0, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.Home, Issued = 1, Slowly = 1 };
            ref var channel = ref w.GetComponentRW<LocomotionChannel>(v);
            channel.Status = NodeStatus.Running;
            bool again = false;
            for (double t = 10d; t < 10d + EmergencyRunBehavior.HeldSeconds + 2d && !again; t += 0.5d)
            {
                w.SetSingletonUnmanaged(new GlobalTime { TotalTime = (SimInstant)t, DeltaTime = 0.5f, TimeScale = 1f });
                EmergencyRunBehavior.Tick(ref p, ref s, v, w);
                again = s.Issued == 0;
            }
            Assert.Equal(asks, again);
        }

        /// <summary>⭐⭐ <c>CE-13434</c> — the exit road is no way home (the rendezvous beyond the scene, home behind it): straight home, never round through its own colleagues. On the way home it is taken.
        /// 📐 lc-showcase-square: the loaded ambulance drove 130 m north and back down past the whole row. 🔴 Red-proof: the detour test dropped ⇒ row 1 · its allowance dropped ⇒ row 3.</summary>
        [Theory]
        [InlineData(650f, 530f, true)]
        [InlineData(600f, 400f, false)]
        [InlineData(600f, 430f, false)]
        public void CE13434_TheExitRoadIsNoWayHome_ItDrivesStraightHome(float exitX, float exitY, bool straight)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(711, 399, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(exitX, exitY, 0), Stand = new Vector3(711, 399, 0), ExitRoad = new Vector3(exitX, exitY, 0), Home = new Vector3(251, 399, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToExitRoad };
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(straight ? (byte)EmergencyRunBehavior.Leg.Home : (byte)EmergencyRunBehavior.Leg.ToExitRoad, s.Leg);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13434</c> — its stand is a point in the MIDDLE of the street; driving up in its own lane it stops level with it, along the kerb. Farther off than it needs to stop, across the street, on a street that
        /// leads elsewhere, or past it: not yet. 📐 lc-showcase-square: it turned square across the street onto the point and stood so, in everyone's way. 🔴 Red-proofs: the level stop dropped ⇒ rows 1, 2 · the heading test
        /// dropped ⇒ row 5 · the lane test dropped ⇒ row 6.
        /// </summary>
        [Theory]
        [InlineData(198f, -4.8f, 0f, 3f, true)]
        [InlineData(190f, -4.8f, 0f, 10f, true)]
        [InlineData(175f, -4.8f, 0f, 10f, false)]
        [InlineData(203f, -4.8f, 0f, 3f, false)]
        [InlineData(199f, -4.6f, 40f, 6f, false)]
        [InlineData(198f, -9f, 0f, 3f, false)]
        public void CE13434_LevelWithItsStand_ItStopsInItsLane(float x, float y, float headingDeg, float speed, bool stops)
        {
            var w = World();
            var b = new CarKinem.Road.RoadNetworkBuilder();
            b.AddNode(new Vector2(0, 0)); b.AddNode(new Vector2(400, 0));
            b.AddSegment(new Vector2(0, 0), new Vector2(400, 0), new Vector2(400, 0), new Vector2(400, 0), 14f, 3.2f, 4, 0, 1);
            using var holder = new CarKinem.Road.RoadNetworkHolder(b.Build(25f, 40, 40), takeOwnership: true);
            w.SetSingletonManaged(holder);
            var v = Vehicle(w, new Vector3(x, y, 0));
            var turned = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, headingDeg * MathF.PI / 180f);
            w.SetComponent(v, new SimTransform { Position = new Vector3(x, y, 0), Rotation = turned });
            w.AddComponent(v, new SimVelocity { Linear = Vector3.Transform(Vector3.UnitX, turned) * speed });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(20, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1, HoldsStand = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            ref var channel = ref w.GetComponentRW<LocomotionChannel>(v);
            channel.Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(stops ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        /// <summary>⭐ <c>CE-13461</c> — at its waiting place in the middle of the street a vehicle stops in its lane, 15 m before it or less, however slowly it comes; farther off it goes on. 🔴 Red-proof: only its stopping distance asked ⇒ row 1.</summary>
        [Theory]
        [InlineData(189f, 7.4f, true)]
        [InlineData(180f, 7.4f, false)]
        public void CE13461_AtItsWaitingPlace_ItStopsInItsLane(float x, float speed, bool stops)
        {
            var w = World();
            var b = new CarKinem.Road.RoadNetworkBuilder();
            b.AddNode(new Vector2(0, 0)); b.AddNode(new Vector2(400, 0));
            b.AddSegment(new Vector2(0, 0), new Vector2(400, 0), new Vector2(400, 0), new Vector2(400, 0), 14f, 3.2f, 4, 0, 1);
            using var holder = new CarKinem.Road.RoadNetworkHolder(b.Build(25f, 40, 40), takeOwnership: true);
            w.SetSingletonManaged(holder);
            var v = Vehicle(w, new Vector3(x, -4.8f, 0));
            w.AddComponent(v, new SimVelocity { Linear = new Vector3(speed, 0, 0) });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(200, 0, 0), Stand = new Vector3(380, 0, 0), Speed = 12f };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToRvp, Issued = 1 };
            ref var channel = ref w.GetComponentRW<LocomotionChannel>(v);
            channel.Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(stops ? (byte)EmergencyRunBehavior.Leg.AtRvp : (byte)EmergencyRunBehavior.Leg.ToRvp, s.Leg);
        }

        /// <summary>⭐ <c>CE-18123</c> — not called in and on its own way, it stops at the scene's edge; farther off, or driven by the traffic, it goes on to the rendezvous.
        /// 🔴 Red-proofs: the rule dropped ⇒ row 1 · its distance dropped ⇒ row 2 · its traffic test dropped ⇒ row 3.</summary>
        [Theory]
        [InlineData(140f, false, true)]
        [InlineData(120f, false, false)]
        [InlineData(140f, true, false)]
        public void CE18123_NotCalledIn_ItWaitsAtTheEdgeOfTheScene(float x, bool traffic, bool waits)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(x, 0, 0));
            w.AddComponent(v, new Fdp.Toolkit.Navigation.NavigationIntent { Mode = traffic ? Fdp.Toolkit.Navigation.NavigationMode.Traffic : Fdp.Toolkit.Navigation.NavigationMode.DirectPoint });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(320, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToRvp, Issued = 1 };
            w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(waits ? (byte)EmergencyRunBehavior.Leg.AtRvp : (byte)EmergencyRunBehavior.Leg.ToRvp, s.Leg);
        }

        /// <summary>⭐ <c>CE-18123</c> — standing still 6 s near its stand it is held; far from it it waits on. 🔴 Red-proof: the still half dropped ⇒ row 1.</summary>
        [Theory]
        [InlineData(20f, true)]
        [InlineData(40f, false)]
        public void CE18123_StandingStillNearItsStand_ItIsHeld(float metresOff, bool ends)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - metresOff, 0, 0));
            w.AddComponent(v, new SimVelocity());
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            for (double t = 1d; t <= 9d && s.Leg == (byte)EmergencyRunBehavior.Leg.ToStand; t += 0.5d)
            {
                w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.5f, TimeScale = 1f });
                w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Running;
                EmergencyRunBehavior.Tick(ref p, ref s, v, w);
                if (t < EmergencyRunBehavior.StillSeconds) Assert.Equal((byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
            }
            Assert.Equal(ends ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        /// <summary>⭐ <c>CE-18123</c> — called in and nearer to its stand than the rendezvous is, it goes straight in; farther off, or not called in, it goes by the rendezvous.
        /// 🔴 Red-proofs: the skip dropped ⇒ row 1 · its distance test dropped ⇒ row 2 · its call-in test dropped ⇒ row 3.</summary>
        [Theory]
        [InlineData(150f, 1, true)]
        [InlineData(20f, 1, false)]
        [InlineData(150f, 0, false)]
        public void CE18123_CalledIn_AndNearerThanTheRendezvous_ItGoesStraightIn(float x, int calledIn, bool straight)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(x, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = (byte)calledIn };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToRvp };
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(straight ? (byte)EmergencyRunBehavior.Leg.ToStand : (byte)EmergencyRunBehavior.Leg.ToRvp, s.Leg);
        }

        /// <summary>⭐ <c>CE-18122</c> — near its stand a run stops short of a living man lying in its way; a dead one, one beside its way, one on his feet does not stop it.
        /// 🔴 Red-proofs (compile): ManDownAhead not asked ⇒ row 1 · its side test dropped ⇒ row 2 · its state test dropped ⇒ rows 3 and 4.</summary>
        [Theory]
        [InlineData(5.5f, 0f, 20f, true)]
        [InlineData(5.5f, 4f, 20f, false)]
        [InlineData(5.5f, 0f, 0f, false)]
        [InlineData(5.5f, 0f, 100f, false)]
        [InlineData(-6f, 0f, 20f, false)]
        [InlineData(15f, 0f, 20f, false)]   // still far enough off: it stands, and has 12 m to go
        public void CE18122_AManLyingInItsWay_ItStopsShortOfHim(float ahead, float beside, float health, bool stops)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(180f, 0, 0));
            w.AddComponent(v, new CarKinem.Core.VehicleParams { Length = 5.9f, Width = 2.2f, Class = CarKinem.Core.VehicleClass.PersonalCar });
            var man = w.CreateEntity();
            w.AddComponent(man, new SimTransform { Position = new Vector3(180f + ahead, beside, 0), Rotation = Quaternion.Identity });
            w.AddComponent(man, new CarKinem.Core.VehicleParams { Length = 0.6f, Width = 0.4f, Class = CarKinem.Core.VehicleClass.Pedestrian });
            w.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100 });
            w.AddComponent(man, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(stops ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        /// <summary>⭐ <c>CE-16046</c> — it looks out for them from 60 m off its stand (on scene), not only for the last 30. 🔴 Red-proof (compiles): the bound back at <c>StopShortM</c> ⇒ row 1.</summary>
        [Theory]
        [InlineData(45f, true)]
        [InlineData(75f, false)]
        public void CE16046_AManLyingInItsWay_AnywhereOnScene_StopsIt(float metresOff, bool stops)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - metresOff, 0, 0));
            w.AddComponent(v, new CarKinem.Core.VehicleParams { Length = 5.9f, Width = 2.2f, Class = CarKinem.Core.VehicleClass.PersonalCar });
            var man = w.CreateEntity();
            w.AddComponent(man, new SimTransform { Position = new Vector3(205.5f - metresOff, 0, 0), Rotation = Quaternion.Identity });
            w.AddComponent(man, new CarKinem.Core.VehicleParams { Length = 0.6f, Width = 0.4f, Class = CarKinem.Core.VehicleClass.Pedestrian });
            w.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = 20f, Max = 100 });
            w.AddComponent(man, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(stops ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        /// <summary>⭐ <c>CE-16046</c> — nor over a WOUNDED civilian who stands waiting for help: he steps aside for nobody (CE-18124). One who walks, and a wounded soldier on his feet, give way as ever.
        /// 🔴 Red-proofs (compile): the waiting man not asked ⇒ row 1 · his standing not asked ⇒ row 2 · the civilian not asked ⇒ row 3.</summary>
        [Theory]
        [InlineData(true, 0f, true)]
        [InlineData(true, 1.2f, false)]
        [InlineData(false, 0f, false)]
        public void CE16046_AWoundedManWaitingInItsWay_ItStopsShortOfHim(bool civilian, float walks, bool stops)
        {
            var w = World();
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>()) w.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            var v = Vehicle(w, new Vector3(180f, 0, 0));
            w.AddComponent(v, new CarKinem.Core.VehicleParams { Length = 5.9f, Width = 2.2f, Class = CarKinem.Core.VehicleClass.PersonalCar });
            var man = w.CreateEntity();
            w.AddComponent(man, new SimTransform { Position = new Vector3(185.5f, 0, 0), Rotation = Quaternion.Identity });
            w.AddComponent(man, new SimVelocity { Linear = new Vector3(0, walks, 0) });
            w.AddComponent(man, new CarKinem.Core.VehicleParams { Length = 0.6f, Width = 0.4f, Class = CarKinem.Core.VehicleClass.Pedestrian });
            w.AddComponent(man, new Fdp.Toolkit.Combat.Components.Health { Current = 45f, Max = 100 });
            w.AddComponent(man, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            if (civilian) w.AddComponent(man, new Fdp.Toolkit.Civilians.CivilianState());
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(stops ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        /// <summary>⭐ <c>CE-13371</c> — a run that comes no nearer to its stand for <c>HeldSeconds</c> ends its drive there, whatever holds it, though it shuffles back and forth looking for a way; one that
        /// still gains ground, or is held too far off, drives on. 🔴 Red-proofs (compile): HeldForGood answers false ⇒ row 1 · it counts from the first moment near ⇒ row 2 · neither distance bound (it starts counting, and it ends, only within StopShortM) ⇒ row 3.</summary>
        [Theory]
        [InlineData(20f, 0f, true)]    // held 20 m off, backing 3 m and coming on again
        [InlineData(29f, 0.8f, false)] // slowly nearer
        [InlineData(40f, 0f, false)]   // far from its stand
        public void CE13371_HeldForGoodNearItsStand_ItIsOnItsStand(float metresOff, float nearerPerSecond, bool ends)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - metresOff, 0, 0));
            w.AddComponent(v, new SimVelocity { Linear = new Vector3(1f, 0, 0) });   // it moves, back and forth
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            double until = EmergencyRunBehavior.HeldSeconds + 8d;   // its first shuffle still gains it 2 m
            for (double t = 1d; t <= 1d + until && s.Leg == (byte)EmergencyRunBehavior.Leg.ToStand; t += 0.5d)
            {
                w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.5f, TimeScale = 1f });
                float shuffle = nearerPerSecond > 0f ? 0f : 1.5f + 1.5f * MathF.Sin((float)t);
                w.GetComponentRW<SimTransform>(v).Position = new Vector3(200f - metresOff - shuffle + nearerPerSecond * (float)(t - 1d), 0, 0);
                w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Running;
                EmergencyRunBehavior.Tick(ref p, ref s, v, w);
                if (t < EmergencyRunBehavior.HeldSeconds) Assert.Equal((byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);   // never before its time
            }
            Assert.Equal(ends ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        /// <summary>⭐ <c>CE-16046</c> — one that stands STILL on scene (60 m) but beyond 30 m is held too, after <c>HeldSeconds</c>: not after the 6 s that count nearer by, and never from farther off.
        /// 🔴 Red-proofs (compile): the bound back at 30 m ⇒ row 1 · 6 s for every distance ⇒ "never before its time".</summary>
        [Theory]
        [InlineData(39f, true)]    // behind two police cars in a one-lane street
        [InlineData(75f, false)]
        public void CE16046_StandingStillOnScene_ItsCrewWalks(float metresOff, bool ends)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - metresOff, 0, 0));
            w.AddComponent(v, new SimVelocity());
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            for (double t = 1d; t <= 5d + EmergencyRunBehavior.HeldSeconds && s.Leg == (byte)EmergencyRunBehavior.Leg.ToStand; t += 0.5d)
            {
                w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.5f, TimeScale = 1f });
                w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Running;
                EmergencyRunBehavior.Tick(ref p, ref s, v, w);
                if (t < EmergencyRunBehavior.HeldSeconds) Assert.Equal((byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);   // never before its time
            }
            Assert.Equal(ends ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        /// <summary>⭐ <c>CE-13364</c> — near its stand it stops short of a WRECK in its way; a whole car, one beside its line, or one far from the stand does not stop it.
        /// 🔴 Red-proof (compiles): the WreckAhead stop dropped ⇒ the first row stays on ToStand (📐 <c>pl-witness</c>: into the bombed car at 10 m/s).</summary>
        [Theory]
        [InlineData(20f, 10f, 0f, 40, true)]
        [InlineData(20f, 10f, 0f, 100, false)]
        [InlineData(20f, 10f, 5f, 40, false)]
        [InlineData(20f, -10f, 0f, 40, false)]
        [InlineData(60f, 10f, 0f, 40, false)]
        public void CE13364_NearItsStand_ItStopsShortOfAWreck(float metresOff, float ahead, float beside, int health, bool stops)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - metresOff, 0, 0));
            w.AddComponent(v, new SimVelocity { Linear = new Vector3(8f, 0, 0) });   // it needs 16 m to stop
            var wreck = w.CreateEntity();
            w.AddComponent(wreck, new SimTransform { Position = new Vector3(200f - metresOff + ahead, beside, 0), Rotation = Quaternion.Identity });
            w.AddComponent(wreck, new CarKinem.Core.VehicleParams { Length = 4.5f, Class = CarKinem.Core.VehicleClass.PersonalCar });
            w.AddComponent(wreck, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100 });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1 };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToStand, Issued = 1 };
            ref var channel = ref w.GetComponentRW<LocomotionChannel>(v);
            channel.Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(stops ? (byte)EmergencyRunBehavior.Leg.Working : (byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        /// <summary>⭐ <c>CE-13364</c> — near an accident, a vehicle the traffic let go of starts the careful approach; one still in the traffic, or far off, keeps its leg.
        /// 🔴 Red-proof (compiles): the hand-over dropped ⇒ it stays on ToRvp (📐 live: the ambulance ended in a yard).</summary>
        [Theory]
        [InlineData(30f, false, true)]
        [InlineData(30f, true, false)]
        [InlineData(100f, false, false)]
        public void CE13364_WhereTheTrafficLetsGo_TheCarefulApproachBegins(float metresOff, bool inTraffic, bool approaches)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - metresOff, 0, 0));
            w.AddComponent(v, new NavigationIntent { Mode = inTraffic ? NavigationMode.Traffic : NavigationMode.PathToPoint });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(200, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = 1, RoundStep = new Vector3(0, 3.5f, 0) };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToRvp, Issued = 1 };
            ref var channel = ref w.GetComponentRW<LocomotionChannel>(v);
            channel.Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(approaches ? (byte)EmergencyRunBehavior.Leg.AtRvp : (byte)EmergencyRunBehavior.Leg.ToRvp, s.Leg);
        }

        /// <summary>⭐ <c>CE-18118</c> — at the rendezvous a vehicle stops behind the one already waiting there; one that drives, stands beside its line, or is still far ahead does not stop it, and
        /// nothing does far from the rendezvous. 🔴 Red-proof (compiles): the QueueAhead stop dropped ⇒ the first row drives on (📐 <c>lc-showcase-square</c>: two ambulances 0.9 m apart).</summary>
        [Theory]
        [InlineData(15f, 8f, 0f, 0f, true)]
        [InlineData(15f, 8f, 0f, 0f, false, 1)]   // called in: it goes on (📐 ir-traffic-accident)
        [InlineData(15f, 8f, 0f, 6f, false)]
        [InlineData(15f, 8f, 5f, 0f, false)]
        [InlineData(15f, 14f, 0f, 0f, false)]
        [InlineData(60f, 8f, 0f, 0f, false)]
        public void CE18118_AtTheRvp_ItStopsBehindTheOneWaitingThere(float metresOff, float ahead, float beside, float itsSpeed, bool stops, int calledIn = 0)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200f - metresOff, 0, 0));
            w.AddComponent(v, new CarKinem.Core.VehicleParams { Length = 6f, Class = CarKinem.Core.VehicleClass.Truck });
            var first = w.CreateEntity();
            w.AddComponent(first, new SimTransform { Position = new Vector3(200f - metresOff + ahead, beside, 0), Rotation = Quaternion.Identity });
            w.AddComponent(first, new CarKinem.Core.VehicleParams { Length = 6f, Class = CarKinem.Core.VehicleClass.Truck });
            w.AddComponent(first, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
            w.AddComponent(first, new SimVelocity { Linear = new Vector3(itsSpeed, 0, 0) });
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(200, 0, 0), Stand = new Vector3(400, 0, 0), Speed = 12f, CalledIn = (byte)calledIn };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.ToRvp, Issued = 1 };
            w.GetComponentRW<LocomotionChannel>(v).Status = NodeStatus.Running;
            EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(stops ? (byte)EmergencyRunBehavior.Leg.AtRvp : (byte)EmergencyRunBehavior.Leg.ToRvp, s.Leg);
        }

        /// <summary>⭐ <c>CE-18118</c> — called in from its place in the queue (15 m from the point) it goes in; not called in, the same vehicle still drives up. 🔴 Red-proof (compiles): the
        /// called-in reach dropped ⇒ it asks the traffic for a 15 m drive.</summary>
        [Theory]
        [InlineData(1, true)]
        [InlineData(0, false)]
        public void CE18118_CalledInFromTheQueue_ItGoesIn(int calledIn, bool goesIn)
        {
            var w = World();
            var v = Vehicle(w, new Vector3(85f, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), Speed = 12f, CalledIn = (byte)calledIn };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.OutOfBay };
            for (int i = 0; i < 4 && s.Leg != (byte)EmergencyRunBehavior.Leg.ToStand; i++) EmergencyRunBehavior.Tick(ref p, ref s, v, w);
            Assert.Equal(goesIn, s.Leg == (byte)EmergencyRunBehavior.Leg.ToStand);
        }

        /// <summary>⭐ <c>CE-13364</c> — a run that HOLDS its stand (the police car shielding an accident) stays whatever is aboard. 🔴 Red-proof (compiles): the HoldsStand clause
        /// dropped ⇒ it drives home from the scene (📐 measured live).</summary>
        [Fact]
        public void CE13364_APoliceCarAtAnAccident_HoldsItsStand()
        {
            var w = World();
            var v = Vehicle(w, new Vector3(200, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams
            {
                Rvp = new Vector3(100, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(150, 0, 0), Speed = 12f, CalledIn = 1, HoldsStand = 1,
            };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.Working };
            for (int i = 0; i < 20; i++) Assert.Equal(NodeStatus.Running, EmergencyRunBehavior.Tick(ref p, ref s, v, w));
            Assert.Equal((byte)EmergencyRunBehavior.Leg.Working, s.Leg);
        }

        /// <summary>⭐ <c>CE-13315</c> slice C — a vehicle re-ordered while it stands ON its RVP (the HQ calling it in: the run restarts at OutOfBay) passes the
        /// legs whose goal it is already at, without a move, and goes on to its stand. 🔴 Red-proof (compiles): the "already there" pass dropped ⇒ it asks a
        /// move to where it stands, stays on OutOfBay (📌 ir-command-handover: the ambulance never went in).</summary>
        [Fact]
        public void CE13315_ReorderedOnItsRvp_ItPassesTheLegsItIsAt_AndGoesToItsStand()
        {
            var w = World();
            var rvp = new Vector3(100, 0, 0);
            var v = Vehicle(w, rvp + new Vector3(2, 0, 0));
            var p = new EmergencyRunBehavior.EmergencyRunParams
            {
                Rvp = rvp, Stand = new Vector3(200, 0, 0), ExitRoad = rvp, Home = new Vector3(0, 0, 0), Speed = 12f, CalledIn = 1,
            };
            var s = new EmergencyRunBehavior.EmergencyRunState { Leg = (byte)EmergencyRunBehavior.Leg.OutOfBay };
            for (int i = 0; i < 4 && s.Leg != (byte)EmergencyRunBehavior.Leg.ToStand; i++)
                Assert.Equal(NodeStatus.Running, EmergencyRunBehavior.Tick(ref p, ref s, v, w));
            Assert.Equal((byte)EmergencyRunBehavior.Leg.ToStand, s.Leg);
        }

        // ───────────────────────── the home leg (CE-13325) ─────────────────────────

        /// <summary>⭐ §18.2's revised <c>IR-28</c>, the decision §16's diagram got wrong: priority home ONLY with a casualty aboard; empty, it drives in
        /// ordinary traffic with the beacon OFF.</summary>
        [Theory]
        [InlineData(true,  RoadUse.InTrafficPriority, true)]    // a P1/P2 aboard: priority, beacon lit
        [InlineData(false, RoadUse.InTraffic,         false)]   // empty: ordinary traffic, beacon OUT
        public void CE13325_TheHomeLeg_TakesPriorityOnlyWithACasualtyAboard(bool carries, RoadUse expected, bool beacon)
        {
            Assert.Equal(expected, EmergencyRunBehavior.RoadUseOf(EmergencyRunBehavior.Leg.Home, carries, trafficRuns: true));
            Assert.Equal(beacon, EmergencyRunBehavior.BeaconOn(EmergencyRunBehavior.Leg.Home, carries));
            // ⭐ the way OUT is always priority, whoever is aboard — it is going TO the incident
            Assert.Equal(RoadUse.InTrafficPriority, EmergencyRunBehavior.RoadUseOf(EmergencyRunBehavior.Leg.ToRvp, carries, trafficRuns: true));
            Assert.True(EmergencyRunBehavior.BeaconOn(EmergencyRunBehavior.Leg.ToRvp, carries));
        }

        /// <summary>⭐ The legs INSIDE the cordon are our own path — the cordon closes SUMO there, so a handover would strand the vehicle — but ALONG THE STREET (<c>CE-18116</c>):
        /// 📌 lc-showcase-square, told to stay off the road, the police car drove along the shop fronts and caught on a corner. Only the bay leg leaves the road.
        /// 🔴 Red-proof: the street arm dropped ⇒ the first two rows red.</summary>
        [Theory]
        [InlineData(EmergencyRunBehavior.Leg.ToStand, RoadUse.StronglyPrefer)]
        [InlineData(EmergencyRunBehavior.Leg.ToExitRoad, RoadUse.StronglyPrefer)]
        [InlineData(EmergencyRunBehavior.Leg.IntoBay, RoadUse.Never)]
        public void CE13324_TheLegsInsideTheCordonAndTheBay_AreOurOwnPath(EmergencyRunBehavior.Leg leg, RoadUse use)
            => Assert.Equal(use, EmergencyRunBehavior.RoadUseOf(leg, carriesCasualty: true, trafficRuns: true));

        /// <summary>🔴 <c>CE-9010</c>'s stranding trap: where SUMO does no work, a vehicle asked <c>InTraffic</c> is handed to NOBODY and stands still for
        /// ever. ⭐ Every leg must fall back to our own route — ⛔ otherwise the scenarios hang on a map without traffic.</summary>
        [Theory]
        [InlineData(EmergencyRunBehavior.Leg.ToRvp)]
        [InlineData(EmergencyRunBehavior.Leg.Home)]
        public void CE13324_WhereSumoDoesNoWork_NoLegAsksForTraffic(EmergencyRunBehavior.Leg leg)
        {
            Assert.Equal(RoadUse.StronglyPrefer, EmergencyRunBehavior.RoadUseOf(leg, carriesCasualty: true, trafficRuns: false));
            Assert.Equal(RoadUse.StronglyPrefer, EmergencyRunBehavior.RoadUseOf(leg, carriesCasualty: false, trafficRuns: false));
        }

        /// <summary>⭐ The beacon is OUT on an ordinary drive home and ON on every leg of the way to the scene — an empty ambulance with its beacon lit is
        /// what a viewer notices first (<c>R-3130</c> realism).</summary>
        [Fact]
        public void CE13325_TheBeacon_IsOutOnlyOnTheOrdinaryDriveHome()
        {
            Assert.True(EmergencyRunBehavior.BeaconOn(EmergencyRunBehavior.Leg.ToRvp, false));
            Assert.True(EmergencyRunBehavior.BeaconOn(EmergencyRunBehavior.Leg.AtRvp, false));
            Assert.True(EmergencyRunBehavior.BeaconOn(EmergencyRunBehavior.Leg.ToStand, false));
            Assert.False(EmergencyRunBehavior.BeaconOn(EmergencyRunBehavior.Leg.Home, false));   // ⭐ empty: OUT
            Assert.True(EmergencyRunBehavior.BeaconOn(EmergencyRunBehavior.Leg.Home, true));     // ⭐ carrying: lit
            Assert.False(EmergencyRunBehavior.BeaconOn(EmergencyRunBehavior.Leg.IntoBay, true)); // ⭐ parking: OUT
        }

        /// <summary>⭐ <c>CE-13325</c> — an empty vehicle carries no casualty, and the read allocates nothing (<c>R-2084</c>): an index loop over the fixed
        /// buffer. ⚠ The injury itself is DERIVED (<c>Injury.StateOf</c> against Health), never a stored component.</summary>
        [Fact]
        public void CE13325_AnEmptyVehicle_CarriesNoCasualty()
        {
            var w = World();
            var v = Vehicle(w, Vector3.Zero);
            Assert.False(EmergencyRunBehavior.CarriesCasualty(w, v));          // no PassengerBuffer at all
            w.AddComponent(v, new PassengerBuffer());
            Assert.False(EmergencyRunBehavior.CarriesCasualty(w, v));          // an empty one
        }
    }
}
