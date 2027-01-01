using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Hrot.Map.Common;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13348</c> (<c>R-4456</c>; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §10, §16) — **THE ONE ADMISSION**, the step
    /// every carrier ends with: the ambulance's <c>EmergencyRun</c> Home leg and the air ambulance on the roof alike.
    /// <para>🔒 User, <c>2026-12-29</c>: <i>"Can't we do it the same way like the drone station counts its drone and how police station counts its police
    /// cars?"</i> · <i>"we do not need new component … we need to save component IDs."</i> ⇒ a hospital's beds are a <see cref="DroneStock"/> keyed by
    /// PRIORITY, exactly as a vehicle station holds its cars. ⛔ No new component.</para>
    /// 🔴 Red-proofs (compiling mutations): <c>TryTake</c> ignored (admit regardless) ⇒ the full-hospital row red · the dead admitted ⇒ the dead row red ·
    /// the bed key made a TKB type ⇒ the "a bed is not a vehicle" row red.
    /// </summary>
    public sealed class HospitalAdmissionTests
    {
        private const long HospitalType = 9101, ManType = 9102, AmbulanceType = 9103;

        private static EntityRepository World(int bedsP1 = 2, int bedsP2 = 4, int bedsP3 = 6)
        {
            var w = new EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(w);
            Hrot.CGF.CgfComponentRegistry.RegisterAll(w);
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var hospital = new Fdp.Interfaces.TkbTemplate("test hospital", HospitalType);
            hospital.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.HospitalDto { BedsP1 = bedsP1, BedsP2 = bedsP2, BedsP3 = bedsP3 });
            db.Register(hospital);
            db.Register(new Fdp.Interfaces.TkbTemplate("test man", ManType));
            db.Register(new Fdp.Interfaces.TkbTemplate("test ambulance", AmbulanceType));
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            return w;
        }

        private static Entity Hospital(EntityRepository w, Vector3 at)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)HospitalType });
            return e;
        }

        private static Entity Carrier(EntityRepository w, Vector3 at, params Entity[] aboard)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)AmbulanceType });
            var buf = new PassengerBuffer();
            for (int i = 0; i < aboard.Length; i++) buf.Passengers[i] = aboard[i];
            buf.Count = aboard.Length;
            w.AddComponent(e, buf);
            return e;
        }

        private static Entity Man(EntityRepository w, Vector3 at, int hp)
        {
            var e = w.CreateEntity();
            w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)ManType });
            w.AddComponent(e, new Health { Current = hp, Max = 100 });
            w.AddComponent(e, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            return e;
        }

        // ───────────────────────── the ambulance path ─────────────────────────

        /// <summary>⭐ A P1 carried to a hospital is ADMITTED: he leaves the scene and a P1 bed is taken.</summary>
        [Fact]
        public void CE13348_AP1CarriedToAHospital_IsAdmitted_AndAP1BedIsTaken()
        {
            var w = World(bedsP1: 2);
            var h = Hospital(w, new Vector3(100, 100, 0));
            var hurt = Man(w, new Vector3(100, 100, 0), hp: 10);
            Assert.Equal(InjuryState.Incapacitated, Injury.StateOf(w, hurt));   // ⛔ the guard: he must really be a P1
            var amb = Carrier(w, new Vector3(103, 100, 0), hurt);

            Assert.Equal(2, HospitalAdmission.FreeBeds(w, h, 1));
            Assert.Equal(1, HospitalAdmission.AdmitFrom(w, amb, h));
            Assert.Equal(1, HospitalAdmission.FreeBeds(w, h, 1));               // ⭐ one bed gone
            Assert.False(w.IsAlive(hurt));                                       // ⭐ he has left the scene
            Assert.Equal(4, HospitalAdmission.FreeBeds(w, h, 2));                // ⛔ a P1 never took a P2 bed
        }

        /// <summary>⭐⭐ The FULL hospital — the case the handoff asked to be named: he STAYS ABOARD and nobody is admitted, so the run can drive on.</summary>
        [Fact]
        public void CE13348_AFullHospital_AdmitsNobody_AndHeStaysAboard()
        {
            var w = World(bedsP1: 1);
            var h = Hospital(w, new Vector3(100, 100, 0));
            var first = Man(w, new Vector3(100, 100, 0), hp: 10);
            var second = Man(w, new Vector3(100, 100, 0), hp: 10);
            var amb = Carrier(w, new Vector3(103, 100, 0), first, second);

            Assert.Equal(1, HospitalAdmission.AdmitFrom(w, amb, h));             // ⭐ the one bed is taken
            Assert.Equal(0, HospitalAdmission.FreeBeds(w, h, 1));
            Assert.False(w.IsAlive(first));
            Assert.True(w.IsAlive(second));                                      // ⛔ the second STAYS ABOARD — never dropped in the car park

            Assert.Equal(0, HospitalAdmission.AdmitFrom(w, amb, h));             // ⭐ and asking again admits nobody
            Assert.True(w.IsAlive(second));
        }

        /// <summary>⛔ The DEAD are not admitted: a body takes no bed and is no admission.</summary>
        [Fact]
        public void CE13354_ARunThatBringsONLYBodies_StillTakesThemIn_AndStillTakesNoBed()
        {
            var w = World(bedsP1: 2);
            var h = Hospital(w, new Vector3(100, 100, 0));
            var body = Man(w, new Vector3(100, 100, 0), hp: 0);
            Assert.Equal(InjuryState.Dead, Injury.StateOf(w, body));
            var amb = Carrier(w, new Vector3(103, 100, 0), body);

            // ⭐⭐ CE-13354 (R-4462) — SUPERSEDES this rail's old claim. ⚠ It used to assert `Assert.True(w.IsAlive(body))` — "he stays aboard,
            //   for the mortuary, not a ward" — which the USER has reversed: the dead go to the hospital too, in the same ambulances.
            //   ⭐ The first two rows are UNCHANGED and still matter: `AdmitFrom` counts only the LIVING, and a body takes NO BED.
            // ⭐⭐ And this is the DEAD-ONLY case: a first build wrote the stock back only `if (admitted > 0)`, so a run carrying nothing but
            //   bodies LOST its tally. That is what the last row pins.
            Assert.Equal(0, HospitalAdmission.AdmitFrom(w, amb, h));              // ⭐ no LIVING patient was admitted
            Assert.Equal(2, HospitalAdmission.FreeBeds(w, h, 1));                 // ⭐ and no bed was taken
            Assert.False(w.IsAlive(body), "the body leaves the scene — it is taken in, not left lying");
            var st = w.GetComponentRO<Fdp.Toolkit.Motion.DroneStock>(h);
            Assert.Equal(1, Fdp.Toolkit.Motion.DroneStocks.CountOf(in st, HospitalAdmission.DeadOnArrivalKey));
        }

        // ───────────────────────── one concept, not two ─────────────────────────

        /// <summary>
        /// ⭐⭐ 🔒 The user's correction: a hospital counts beds the way a station counts its cars — ⭐ the beds live in a <see cref="DroneStock"/>,
        /// ⛔ NOT in a component of their own. ⚠ And a bed key is NEGATIVE, so it can never collide with a vehicle's TKB type in the same map.
        /// </summary>
        [Fact]
        public void CE13348_TheBedsAreTheStationStock_AndABedKeyIsNeverAVehicleType()
        {
            var w = World(bedsP1: 2, bedsP2: 4, bedsP3: 6);
            var h = Hospital(w, new Vector3(100, 100, 0));
            var hurt = Man(w, new Vector3(100, 100, 0), hp: 10);
            var amb = Carrier(w, new Vector3(103, 100, 0), hurt);
            HospitalAdmission.AdmitFrom(w, amb, h);

            // ⭐ the live state is the ORDINARY station stock component — the same one a police station uses for its cars
            Assert.True(w.HasComponent<DroneStock>(h));
            var stock = w.GetComponentRO<DroneStock>(h);
            Assert.Equal(1, DroneStocks.CountOf(in stock, HospitalAdmission.BedKeyP1));
            Assert.Equal(4, DroneStocks.CountOf(in stock, HospitalAdmission.BedKeyP2));

            // ⛔ a bed key is never a TKB type: every one is negative, and TKB types are positive
            Assert.True(HospitalAdmission.BedKeyP1 < 0 && HospitalAdmission.BedKeyP2 < 0 && HospitalAdmission.BedKeyP3 < 0);
            Assert.True(HospitalType > 0);
        }

        // ───────────────────────── the helicopter path ─────────────────────────

        /// <summary>⭐ The air ambulance calls the SAME step on the roof — ⛔ never a second unload per vehicle kind (§21.8).</summary>
        [Fact]
        public void CE13348_TheAirAmbulanceOnTheRoof_CallsTheSameAdmission()
        {
            var w = World(bedsP2: 3);
            var roof = Hospital(w, new Vector3(100, 100, 12f));                  // the hospital's roof pad
            var hurt = Man(w, new Vector3(100, 100, 12f), hp: 40);
            Assert.Equal(InjuryState.Wounded, Injury.StateOf(w, hurt));          // a P2
            var heli = Carrier(w, new Vector3(101, 100, 12f), hurt);

            Assert.Equal(1, HospitalAdmission.AdmitFrom(w, heli, roof));
            Assert.Equal(2, HospitalAdmission.FreeBeds(w, roof, 2));
            Assert.False(w.IsAlive(hurt));
        }

        /// <summary>⭐ A carrier finds its hospital by being AT it; one far away finds none.</summary>
        [Fact]
        public void CE13348_AHospitalIsFoundOnlyWhenTheCarrierIsAtIt()
        {
            var w = World();
            var h = Hospital(w, new Vector3(100, 100, 0));
            Assert.Equal(h, HospitalAdmission.HospitalAt(w, new Vector3(110, 100, 0)));
            Assert.True(HospitalAdmission.HospitalAt(w, new Vector3(400, 100, 0)).IsNull);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13348</c> (`2026-12-30`) — **A HEALTHY CREWMAN IS NOT A PATIENT.** The ambulance's driver and medics ride to the hospital and
        /// stay aboard; only the WOUNDED and the INCAPACITATED are admitted.
        /// <para>🔴 The defect this pins, MEASURED IN A LIVE RUN (ir-hospital-admission, a probe in the admission block): the first build admitted every
        /// live passenger (<c>p != 0</c>), and <c>PriorityOf</c> maps <c>Ok</c> to <b>3</b> ⇒ <c>admitted=3</c> from a vehicle carrying ONE casualty —
        /// the crew were disembarked, DESTROYED and given beds. ⚠ The other six rails missed it because every one of them staged ONLY casualties.</para>
        /// 🔴 Red-proof (compiles): the guard back to <c>if (p == 0) continue;</c> ⇒ the crewman is admitted ⇒ red.
        /// </summary>
        [Fact]
        public void CE13348_AHealthyCrewman_IsNotAdmitted_OnlyTheWoundedAndTheIncapacitated()
        {
            var world = World();
            var at = new Vector3(10f, 10f, 0f);
            var hospital = Hospital(world, at);

            var casualty = Man(world, at, 45);               // Wounded ⇒ P2, a patient
            var driver = Man(world, at, 100);                // Ok ⇒ NOT a patient
            var medic = Man(world, at, 100);                 // Ok ⇒ NOT a patient
            var ambulance = Carrier(world, at, casualty, driver, medic);

            int admitted = Fdp.Toolkit.Behavior.HospitalAdmission.AdmitFrom(world, ambulance, hospital);

            Assert.Equal(1, admitted);                       // ⭐⭐ the casualty ALONE
            Assert.False(world.IsAlive(casualty), "the casualty is in the hospital's care");
            Assert.True(world.IsAlive(driver), "the DRIVER must not be hospitalised");
            Assert.True(world.IsAlive(medic), "the MEDIC must not be hospitalised");
        }


        /// <summary>
        /// ⭐⭐⭐ <c>CE-13354</c> (R-4462; 🔒 user: <i>"i think they should be taken to hospital for simplicity (no special coroner service…)"</i>) —
        /// **THE DEAD ARE TAKEN IN, AND THEY TAKE NO BED.** A body is counted as dead on arrival and leaves the scene; the beds are untouched, so a
        /// hospital full of living patients still receives him.
        /// 🔴 Red-proofs (compiling): the `p == 0` arm removed ⇒ the body stays aboard ⇒ red; `DroneStocks.Put` swapped for `TryTake` ⇒ the bed count
        /// moves ⇒ the "beds unchanged" row red.
        /// </summary>
        [Fact]
        public void CE13354_TheDead_AreTakenIn_AndTakeNoBed()
        {
            var world = World();
            var at = new Vector3(10f, 10f, 0f);
            var hospital = Hospital(world, at);

            var wounded = Man(world, at, 45);                 // P2
            var body = Man(world, at, 0);                     // Dead
            var ambulance = Carrier(world, at, wounded, body);

            int admitted = Fdp.Toolkit.Behavior.HospitalAdmission.AdmitFrom(world, ambulance, hospital);

            Assert.Equal(1, admitted);                        // ⭐ `admitted` counts the LIVING; the dead are tallied, not admitted to a bed
            Assert.False(world.IsAlive(wounded), "the wounded man is in the hospital's care");
            Assert.False(world.IsAlive(body), "⭐⭐ the BODY leaves the scene too — it does not lie there forever");

            var stock = world.GetComponentRO<Fdp.Toolkit.Motion.DroneStock>(hospital);
            Assert.Equal(1, Fdp.Toolkit.Motion.DroneStocks.CountOf(in stock, Fdp.Toolkit.Behavior.HospitalAdmission.DeadOnArrivalKey));
            // ⭐ and the P2 beds fell by exactly ONE — the body took none
            Assert.Equal(3, Fdp.Toolkit.Motion.DroneStocks.CountOf(in stock, Fdp.Toolkit.Behavior.HospitalAdmission.BedKeyP2));
        }

        private struct RunJob : Fdp.Core.Jobs.IEntityBatchJob
        {
            public EntityRepository World;
            public Entity Casualty;
            public bool[] StillThereInThePhase;
            public void ApplyDeferred(EntityRepository repo, in Fdp.Core.Jobs.Deferred d) { }
            public void Execute(Entity e, int index, Fdp.Core.Jobs.BatchContext batch)
            {
                var at = World.GetComponentRO<SimTransform>(e).Position.AsVector3;
                var p = new Hrot.AI.Behaviors.Brains.EmergencyRunBehavior.EmergencyRunParams { Rvp = new Vector3(400, 0, 0), Stand = new Vector3(200, 0, 0), ExitRoad = new Vector3(400, 0, 0), Home = at, Speed = 12f, CalledIn = 1 };
                var s = new Hrot.AI.Behaviors.Brains.EmergencyRunBehavior.EmergencyRunState { Leg = (byte)Hrot.AI.Behaviors.Brains.EmergencyRunBehavior.Leg.Home, Issued = 1, CarriesCasualty = 1 };
                Hrot.AI.Behaviors.Brains.EmergencyRunBehavior.Tick(ref p, ref s, e, World);
                StillThereInThePhase[0] = World.IsAlive(Casualty) && World.GetComponentRO<PassengerBuffer>(e).Count == 1;
            }
        }

        /// <summary>⭐⭐ <c>CE-16049</c> (R-4212) — the ambulance's brain ticks in the parallel phase, and admitting takes ANOTHER man out of the vehicle and the world: nothing of him changes inside the phase, and he is
        /// admitted right after it. 🔴 Red-proof (compiles): admitted inline again ⇒ he is off the vehicle's list inside the phase (📐 <c>lc-showcase-patrol-notices</c> under HROT_READ_CHECK=1 threw there).</summary>
        [Fact]
        public void CE16049_TheAdmission_RunsAfterTheParallelPhase()
        {
            var w = World();
            var at = new Vector3(10f, 10f, 0f);
            var hospital = Hospital(w, at);
            var casualty = Man(w, at, 20);
            var ambulance = Carrier(w, at, casualty);
            w.AddComponent(ambulance, new Fdp.Toolkit.Behavior.Components.LocomotionChannel { Status = Fbt.NodeStatus.Success });
            w.SetSingleton(new GlobalTime { TotalTime = 5.0, DeltaTime = 0.1f, TimeScale = 1f });
            var seen = new bool[1];
            Fdp.Core.Jobs.ParallelEntities.Run(w, new[] { ambulance }, 1, new RunJob { World = w, Casualty = casualty, StillThereInThePhase = seen });
            Assert.True(seen[0], "he was taken out of the ambulance inside the phase");   // ★
            Assert.False(w.IsAlive(casualty), "and he is admitted after it");
            Assert.Equal(1, HospitalAdmission.FreeBeds(w, hospital, 1));
        }
    }
}
