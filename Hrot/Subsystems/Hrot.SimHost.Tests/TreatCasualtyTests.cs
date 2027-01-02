using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13328</c> (MD-1; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §20.1, §20.1a) — the ONE treatment step: the
    /// medic kneels beside his casualty for the treatment time and then STABILISES him — ⛔ he does not heal him, so the man still needs a
    /// stretcher (MD-4). The dead are passed by.
    /// </summary>
    public sealed class TreatCasualtyTests
    {
        private const float Max = 100f;

        private sealed class World : IDisposable
        {
            public readonly EntityRepository Repo = new();
            public double Now;

            public World()
            {
                Repo.RegisterComponent<SimTransform>();
                Repo.RegisterComponent<Health>();
                Repo.RegisterComponent<EffectState>();
                Repo.RegisterComponent<InjuryThresholds>();
                Repo.RegisterComponent<BleedOut>();
                Repo.SetSingleton(new GlobalTime { TotalTime = 0.0 });
            }

            public void Advance(float seconds)
            {
                Now += seconds;
                Repo.SetSingleton(new GlobalTime { TotalTime = Now });
            }

            public Entity Man(float x, float health)
            {
                var e = Repo.CreateEntity();
                Repo.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
                Repo.AddComponent(e, new Health { Current = health, Max = Max });
                Repo.AddComponent(e, new InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, BleedPerSecond = 0.01f });
                return e;
            }

            public void Dispose() => Repo.Dispose();
        }

        private static bool Stabilised(World w, Entity man)
            => w.Repo.HasComponent<EffectState>(man) && w.Repo.GetComponentRO<EffectState>(man).Stabilised != 0;

        /// <summary>
        /// ⭐⭐ THE REALISM ROW: the medic kneels for the treatment time and only THEN is the casualty stabilised — a man is not made safe by a
        /// medic walking past him.
        /// 🔴 Red-proof (compiles): stabilise as soon as he is in reach (drop the elapsed-time test) ⇒ he is stabilised at the first tick.
        /// </summary>
        [Fact]
        public void CE13328_TheCasualtyIsStabilised_OnlyAfterTheTreatmentTime()
        {
            using var w = new World();
            var medic = w.Man(0f, Max);
            var casualty = w.Man(1f, 20f);          // incapacitated: below the 30 % threshold
            var ws = default(TreatCasualtyNodes.TreatState);

            Assert.Equal(NodeStatus.Running, TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 10f, ref ws));
            Assert.False(Stabilised(w, casualty), "not stabilised the moment he kneels");

            w.Advance(9f);
            Assert.Equal(NodeStatus.Running, TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 10f, ref ws));
            Assert.False(Stabilised(w, casualty), "not stabilised a second early");

            w.Advance(2f);
            Assert.Equal(NodeStatus.Success, TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 10f, ref ws));
            Assert.True(Stabilised(w, casualty), "stabilised once the treatment time is up");
        }

        /// <summary>⭐⭐ <c>CE-13472</c> — his work done he STANDS UP: nobody kneels on over a man who is treated. And a man called away in the middle of it stands up too.
        /// 🔴 Before: the kneel was never taken back; the officer stayed crouched beside the man until the ambulance came.</summary>
        [Fact]
        public void CE13472_TreatedOrCalledAway_HeStandsUp()
        {
            using var w = new World();
            w.Repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            var medic = w.Man(0f, Max);
            w.Repo.AddComponent(medic, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing });
            Fdp.Toolkit.Tkb.Domain.StanceId Stance() => w.Repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(medic).TargetStance;
            var casualty = w.Man(1f, 20f);
            var ws = default(TreatCasualtyNodes.TreatState);
            TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 1f, ref ws);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Stance());
            w.Advance(2f);
            Assert.Equal(NodeStatus.Success, TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 1f, ref ws));
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, Stance());

            ws = default;
            TreatCasualtyNodes.Treat(w.Repo, medic, w.Man(1.2f, 20f), 10f, ref ws);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, Stance());
            TreatCasualtyNodes.Leave(w.Repo, medic, ref ws);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, Stance());
        }

        /// <summary>
        /// ⭐⭐ THE ROW THAT KEEPS MD-4 ALIVE: stabilising is NOT healing. The man's health is untouched, so he is still Incapacitated and still
        /// needs a stretcher to the ambulance.
        /// 🔴 Red-proof (compiles): call <c>CombatLife.Revive</c> instead of <c>Stabilise</c> ⇒ his health is Max and he is Ok.
        /// </summary>
        [Fact]
        public void CE13328_StabilisingIsNotHealing_HeStillNeedsAStretcher()
        {
            using var w = new World();
            var medic = w.Man(0f, Max);
            var casualty = w.Man(1f, 20f);
            var ws = default(TreatCasualtyNodes.TreatState);

            TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 1f, ref ws);
            w.Advance(2f);
            Assert.Equal(NodeStatus.Success, TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 1f, ref ws));

            Assert.True(Stabilised(w, casualty));
            ref readonly var hp = ref w.Repo.GetComponentRO<Health>(casualty);
            Assert.Equal(20f, hp.Current);                                                     // ⛔ not healed
            Assert.Equal(InjuryState.Incapacitated, Injury.StateOf(w.Repo, casualty, in hp));  // ⛔ still down
        }

        /// <summary>
        /// ⭐⭐ A STABILISED MAN STOPS BLEEDING TOWARD DEATH — the one thing the bleed model learns from treatment.
        /// 🔴 Red-proof (compiles): drop the Stabilised test from <c>BleedOutSystem</c>'s chain ⇒ his health keeps falling.
        /// </summary>
        [Fact]
        public void CE13328_AStabilisedMan_StopsBleedingOut()
        {
            using var w = new World();
            var bleeding = w.Man(0f, 20f);
            var treated = w.Man(5f, 20f);
            Assert.Null(CombatLife.Stabilise(w.Repo, treated));

            var bleed = new Fdp.Toolkit.Combat.Systems.BleedOutSystem();
            for (int step = 0; step < 5; step++) { w.Advance(1f); bleed.Execute(w.Repo, 1f); }

            Assert.True(w.Repo.GetComponentRO<Health>(bleeding).Current < 20f, "the untreated man bleeds");
            Assert.Equal(20f, w.Repo.GetComponentRO<Health>(treated).Current);   // ⛔ the treated one does not
        }

        /// <summary>⭐ The dead are passed by — a medic never kneels over a body (the scenario's realism row).</summary>
        [Fact]
        public void CE13328_TheDeadArePassedBy()
        {
            using var w = new World();
            var medic = w.Man(0f, Max);
            var dead = w.Man(1f, 0f);
            var ws = default(TreatCasualtyNodes.TreatState);

            Assert.Equal(NodeStatus.Failure, TreatCasualtyNodes.Treat(w.Repo, medic, dead, 1f, ref ws));
            Assert.False(Stabilised(w, dead));
        }

        /// <summary>⛔ Stabilise refuses a dead man and says why — the one body, on either path.</summary>
        [Fact]
        public void CE13328_Stabilise_RefusesTheDead_AndSaysWhy()
        {
            using var w = new World();
            var dead = w.Man(0f, 0f);
            Assert.Equal("he is dead", CombatLife.Stabilise(w.Repo, dead));
            Assert.False(Stabilised(w, dead));
        }

        /// <summary>
        /// ⭐⭐ MD-3 — THE SQUAD MEDIC TREATS BEFORE HE CARRIES: his order asks for the treatment, and the carry behaviour's own tree does it
        /// before the lift. ⛔ Every OTHER carry asks for none, so a drag out of fire still does not kneel in the open.
        /// 🔴 Red-proof (compiles): drop `TreatSeconds` from the medic's order ⇒ it is 0 and he lifts without treating.
        /// </summary>
        [Fact]
        public void CE13328_TheSquadMedicsOrder_AsksForTheTreatment_AndOtherCarriesDoNot()
        {
            // ⭐ the MemberOrder carries it, so a play — and only a play that means it — asks for the treatment
            var order = default(Hrot.AI.Behaviors.Brains.MemberOrder);
            Assert.Equal(0f, order.TreatSeconds);   // ⛔ no play asks by accident

            // the authored contract's own default is NO treatment — the carry is unchanged for everyone else
            var plain = default(Hrot.Map.Definitions.Behavior.CarryCasualtyParamsJsonDto);
            Assert.Equal(0f, plain.TreatSeconds);

            // and the step itself is a no-op when none is asked for
            using var w = new World();
            var carrier = w.Man(0f, Max);
            var casualty = w.Man(1f, 20f);
            var none = new TreatCasualtyNodes.TreatParams { Casualty = casualty, Seconds = 0f };
            var state = default(TreatCasualtyNodes.TreatState);
            Assert.Equal(NodeStatus.Success, TreatCasualtyNodes.TreatStep(ref none, ref state, carrier, w.Repo));
            Assert.False(Stabilised(w, casualty), "no treatment asked for, none given");

            // asked for, it treats
            var asked = new TreatCasualtyNodes.TreatParams { Casualty = casualty, Seconds = 1f };
            Assert.Equal(NodeStatus.Running, TreatCasualtyNodes.TreatStep(ref asked, ref state, carrier, w.Repo));
            w.Advance(2f);
            Assert.Equal(NodeStatus.Success, TreatCasualtyNodes.TreatStep(ref asked, ref state, carrier, w.Repo));
            Assert.True(Stabilised(w, casualty));
        }

        /// <summary>
        /// ⛔⛔ <c>CE-13329</c> — ONE EMPTY ANSWER MUST NEVER END HIS DAY. `AskTerrainAll` answers TRUE with an empty buffer both for "nothing
        /// to ask" and for a genuinely clear scene, and at t≈0 the casualties may not be registered yet — so an empty answer early is noise,
        /// not a verdict. 📌 This is CE-13319's latching bug in a second shape, and it cost the first `ir-medics-treat` run: every medic
        /// finished at t≈0 and nobody was treated.
        /// 🔴 Red-proof (compiles): set Done on the first empty answer ⇒ he is finished before he has walked a step.
        /// </summary>
        [Fact]
        public unsafe void CE13329_OneEmptyAnswerDoesNotEndHisDay()
        {
            using var w = new World();
            // the child sensor the ask raises needs these; ⛔ nothing here RUNS the solver, so every ask stays unanswered — which is exactly
            // the shape this rail is about: he must keep asking, not finish.
            w.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Spatial.Eqs.EqsSensor>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Spatial.Eqs.EqsCognitiveBuffer>();
            var medic = w.Man(0f, Max);   // ⛔ no casualty in the world at all: every ask answers empty

            var p = new MedicalResponseBehavior.MedicalResponseParams { Search = 100f, TreatSeconds = 1f, HasScene = 1 };
            var ws = default(MedicalResponseBehavior.MedicalResponseState);

            // the warm-up: empties here are not even counted
            for (int i = 0; i < 6; i++)
            {
                Assert.Equal(NodeStatus.Running, MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo));
                w.Advance(0.5f);
            }
            Assert.Equal(0, ws.Done);

            // past the warm-up a single empty answer is still not a verdict
            w.Advance(MedicalResponseBehavior.WarmUpSeconds + 1f);
            Assert.Equal(NodeStatus.Running, MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo));
            Assert.Equal(0, ws.Done);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13329</c> — THE MEDIC WORKS THE LIST, one man at a time: while he is treating somebody he asks for nobody else, and when
        /// that man is done he lets him go so the next ask (which now skips the stabilised one) brings up the next casualty.
        /// 🔴 Red-proof (compiles): leave <c>CasualtyPacked</c> set after the treatment ⇒ he kneels over the same man for ever and `Treated`
        /// never passes 1.
        /// </summary>
        [Fact]
        public unsafe void CE13329_TheMedicTreatsOneManThenLetsHimGo()
        {
            using var w = new World();
            var medic = w.Man(0f, Max);
            var casualty = w.Man(1f, 20f);

            var p = new MedicalResponseBehavior.MedicalResponseParams { Search = 100f, TreatSeconds = 1f, HasScene = 1 };
            var ws = default(MedicalResponseBehavior.MedicalResponseState);
            ws.HasScene = 1;
            ws.CasualtyPacked = (long)casualty.PackedValue;   // as an answer would have left it

            Assert.Equal(NodeStatus.Running, MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo));
            Assert.Equal((long)casualty.PackedValue, ws.CasualtyPacked);   // still his man
            Assert.Equal(0, ws.Treated);

            w.Advance(2f);
            Assert.Equal(NodeStatus.Running, MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo));

            Assert.True(Stabilised(w, casualty), "the man he had is stabilised");
            Assert.Equal(1, ws.Treated);
            Assert.Equal(0L, ws.CasualtyPacked);   // ⭐ let go, so the next ask brings up the next casualty
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13355</c> (§21.8) — A MEDIC WITH HIS OWN VEHICLE stretchers the man he treated to it — while it carries no casualty yet; with no vehicle,
        /// or one that already took a casualty, he only treats and goes on. 🔴 Red-proofs (compiling): the vehicle check dropped ⇒ no stretcher in case 1 ·
        /// the carries-a-casualty check dropped ⇒ a stretcher in case 2.
        /// </summary>
        [Theory]
        [InlineData(true, false, true)]    // his empty ambulance ⇒ he takes the man to it
        [InlineData(true, true, false)]    // it already carries a casualty ⇒ he goes on treating
        [InlineData(false, false, false)]  // no vehicle (ir-medics-treat's medics) ⇒ only treats, as before
        public unsafe void CE13355_AfterTheTreatment_TheMedicStretchersHisManToHisOwnEmptyVehicle(bool hasVehicle, bool alreadyLoaded, bool stretchers)
        {
            using var w = new World();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            var medic = w.Man(0f, Max);
            var casualty = w.Man(1f, 20f);
            var ambulance = w.Repo.CreateEntity();
            var load = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            if (alreadyLoaded) { load.Passengers[1] = w.Man(30f, 20f); load.Count = 1; }   // an incapacitated man aboard
            w.Repo.AddComponent(ambulance, load);

            var p = new MedicalResponseBehavior.MedicalResponseParams { Search = 100f, TreatSeconds = 1f, HasScene = 1, Vehicle = hasVehicle ? ambulance : Entity.Null };
            var ws = default(MedicalResponseBehavior.MedicalResponseState);
            ws.HasScene = 1;
            ws.CasualtyPacked = (long)casualty.PackedValue;
            MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo);
            w.Advance(2f);
            MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo);

            Assert.True(Stabilised(w, casualty), "treated first, always");
            Assert.Equal(stretchers ? (long)casualty.PackedValue : 0L, ws.StretcherPacked);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13462</c> ① (🔒 R-4482: "the crew leaves together") — HIS OWN AMBULANCE IS LOADED (his partner seated a casualty): with no living man in his hands he goes
        /// back to it (his claim names it, so it waits — <c>MedicComes</c>); treating a living man he finishes him first, his claim naming the ambulance meanwhile and keeping its
        /// <c>Since</c> (the older claim wins a tie). 📐 lc-showcase-armed-response: each ambulance left a medic behind. 🔴 Red-proofs: the loaded-ambulance step removed ⇒
        /// nobody goes back, no claim names it · a fresh <c>Since</c> ⇒ the second case's Since moves.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public unsafe void CE13462_HisAmbulanceIsLoaded_HeGetsIn_OrFinishesTheLivingManFirst(bool treatingALivingMan)
        {
            using var w = new World();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.CasualtyClaim>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.LocomotionChannel>();
            var medic = w.Man(0f, Max);
            w.Repo.AddComponent(medic, new Fdp.Toolkit.Behavior.Components.LocomotionChannel());
            var ambulance = w.Repo.CreateEntity();
            w.Repo.AddComponent(ambulance, new SimTransform { Position = new Vector3(8f, 0f, 0f), Rotation = Quaternion.Identity });
            var load = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            load.Passengers[2] = w.Man(8f, 20f); load.Count = 1;                   // his partner seated a man in it
            w.Repo.AddComponent(ambulance, load);
            var living = w.Man(2f, 20f);

            var p = new MedicalResponseBehavior.MedicalResponseParams { Search = 100f, TreatSeconds = 30f, HasScene = 1, Vehicle = ambulance };
            var ws = default(MedicalResponseBehavior.MedicalResponseState);
            ws.HasScene = 1; ws.IsOut = 1;
            if (treatingALivingMan)
            {
                ws.CasualtyPacked = (long)living.PackedValue;
                w.Repo.AddComponent(medic, new Fdp.Toolkit.Combat.Components.CasualtyClaim { Casualty = ws.CasualtyPacked, Since = 0.0, Until = 60.0 });
            }
            w.Advance(3f); w.Repo.SetSimulationTime((float)w.Now);
            MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo);

            if (treatingALivingMan)
            {
                var claim = w.Repo.GetComponentRO<Fdp.Toolkit.Combat.Components.CasualtyClaim>(medic);
                Assert.Equal(ambulance, claim.Boards);                                              // ⭐ "wait for me"
                Assert.Equal(0, ws.GoesBack);                                                       // he finishes the man first
                Assert.Equal((long)living.PackedValue, ws.CasualtyPacked);
                Assert.Equal(0.0, claim.Since);                                                     // ⛔ his claim keeps its age
            }
            else
            {
                // nothing in hand: he stops working and goes back (GoBack — its own claim makes the ambulance wait, CE-15056; this bare ambulance has no seat
                // list, so GoBack ends at once with Done — ⛔ without the step he would go on asking for casualties, neither flag set)
                Assert.True(ws.GoesBack != 0 || ws.Done != 0, "he goes back to his loaded ambulance");
                Assert.Equal(0L, ws.CasualtyPacked);
            }
        }

        /// <summary>⭐⭐ <c>CE-13462</c> ② (§10a) — A BODY goes to the hospital too: with room in his own ambulance the medic stretchers it, ⛔ never kneeling over it (the treatment
        /// refuses the dead); with no vehicle he passes it by, as before. 📐 lc-showcase-armed-response: the crew came back and got out again, and nobody lifted a body.
        /// 🔴 Red-proofs: the body step removed ⇒ the treatment refuses him and nothing is stretchered · <c>FirstStep</c> without the dead ⇒ he is told to walk (step 10).</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public unsafe void CE13462_ABodyIsStretcheredToHisOwnEmptyAmbulance_NeverKneltOver(bool hasVehicle)
        {
            using var w = new World();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            var medic = w.Man(0f, Max);
            var body = w.Man(1f, 0f);
            var ambulance = w.Repo.CreateEntity();
            w.Repo.AddComponent(ambulance, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
            var p = new MedicalResponseBehavior.MedicalResponseParams { Search = 100f, TreatSeconds = 1f, HasScene = 1, Vehicle = hasVehicle ? ambulance : Entity.Null };
            var ws = default(MedicalResponseBehavior.MedicalResponseState);
            ws.HasScene = 1; ws.IsOut = 1;
            ws.CasualtyPacked = (long)body.PackedValue;
            MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo);
            Assert.False(Stabilised(w, body), "never knelt over");
            Assert.Equal(hasVehicle ? (long)body.PackedValue : 0L, ws.StretcherPacked);
            if (hasVehicle) Assert.Equal(1, ws.StretcherStep);                      // ⭐ CARRIED — ⛔ never told to walk (📐 step 10, WalkStep, for good)
        }

        /// <summary>⭐⭐ <c>CE-13462</c> ② — he RIDES with his loaded ambulance (not done): while it carries someone he stays in; back at the scene, standing and empty
        /// (it came back for the dead), he gets out and carries on. 🔴 Red-proof: the ride-back step removed ⇒ back at the scene he stays seated.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public unsafe void CE13462_HeRidesWithHisLoadedAmbulance_AndGetsOutWhenItIsBackEmpty(bool stillLoaded)
        {
            using var w = new World();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            var medic = w.Man(10f, Max);
            var ambulance = w.Repo.CreateEntity();
            w.Repo.AddComponent(ambulance, new SimTransform { Position = new Vector3(10f, 0f, 0f), Rotation = Quaternion.Identity });
            var load = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            load.Passengers[0] = medic; load.Count = 1;
            if (stillLoaded) { load.Passengers[2] = w.Man(10f, 20f); load.Count = 2; }
            w.Repo.AddComponent(ambulance, load);
            w.Repo.AddComponent(medic, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = ambulance, Seat = 0, Mode = Fdp.Toolkit.Behavior.Components.CarryMode.Seated });

            var p = new MedicalResponseBehavior.MedicalResponseParams { Search = 100f, TreatSeconds = 5f, HasScene = 1, Vehicle = ambulance };
            var ws = default(MedicalResponseBehavior.MedicalResponseState);
            ws.HasScene = 1; ws.IsOut = 1; ws.RidesBack = 1; ws.Scene = new Vector3(0f, 0f, 0f);
            Assert.Equal(NodeStatus.Running, MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo));
            if (stillLoaded) Assert.Equal((1, 1), (ws.RidesBack, ws.IsOut));   // still carrying: he rides on
            else Assert.Equal((0, 0), (ws.RidesBack, ws.IsOut));                // back and empty: he gets out next
        }

        /// <summary>
        /// ⭐⭐ <c>CE-15056</c> (📐 tutorial T119: a driver at 37 of 100 HP, both medics kneeling over him for good) — A HURT MAN WHO CAN WALK IS TOLD TO WALK to the ambulance, once, and never lifted;
        /// while another man lies down at the scene the ambulance's place is not his; collapsing on the way he is carried after all.
        /// 🔴 Red-proofs (compiling): <c>FirstStep</c> always 1 (as before) ⇒ no order · <c>SomebodyIsWorse</c> false ⇒ the second case · the collapse clause dropped ⇒ the last step.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public unsafe void CE15056_AHurtManWhoCanWalk_IsToldToWalkToTheAmbulance_UnlessAWorseManWaits(bool worseManThere)
        {
            using var w = new World();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.CasualtyClaim>();
            w.Repo.Bus.RegisterManaged<Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent>();
            var medic = w.Man(0f, Max);
            var hurt = w.Man(1f, 37f);                       // wounded: he walks
            if (worseManThere) w.Man(20f, 20f);              // down
            var ambulance = w.Repo.CreateEntity();
            w.Repo.AddComponent(ambulance, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
            w.Repo.AddComponent(ambulance, new Fdp.Toolkit.Replication.Components.NetworkIdentity(1719));

            var p = new MedicalResponseBehavior.MedicalResponseParams { Search = 100f, TreatSeconds = 1f, HasScene = 1, Vehicle = ambulance };
            var ws = default(MedicalResponseBehavior.MedicalResponseState);
            ws.HasScene = 1; ws.IsOut = 1;
            ws.CasualtyPacked = (long)hurt.PackedValue;
            void Tick(float seconds) { w.Advance(seconds); w.Repo.SetSimulationTime((float)w.Now); MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo); }
            Tick(0f); Tick(2f);
            Assert.True(Stabilised(w, hurt), "treated first, always");
            Assert.Equal(worseManThere ? 0L : (long)hurt.PackedValue, ws.StretcherPacked);
            if (worseManThere) return;

            Assert.Equal(MedicalResponseBehavior.WalkStep, ws.StretcherStep);
            Tick(0.1f); Tick(0.1f);
            w.Repo.Bus.SwapBuffers();
            var told = Assert.Single(w.Repo.Bus.ReadManaged<Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent>());
            Assert.Equal(hurt, told.Entity);
            Assert.Equal(Hrot.Map.Definitions.Behavior.BehaviorNames.Embark, told.IntentId);
            Assert.Contains("\"vehicle\":1719", told.JsonParams);
            var claim = w.Repo.GetComponentRO<Fdp.Toolkit.Combat.Components.CasualtyClaim>(medic);   // ⭐ a civilian reads it here
            Assert.Equal(((long)hurt.PackedValue, ambulance), (claim.Casualty, claim.Boards));

            w.Repo.SetComponent(hurt, new Health { Current = 20f, Max = Max });   // he goes down on the way
            Tick(0.1f);
            Assert.Equal(1, ws.StretcherStep);
        }

        /// <summary>⭐⭐ <c>CE-15056</c> — two medics took the same man in the same tick: the one farther from him lets him go, the nearer one keeps him (📐 T119: they crowded each other out of reach until
        /// he died). 🔴 Red-proofs: the tie never asked ⇒ both keep him · decided by the id ⇒ the farther one keeps him.</summary>
        [Fact]
        public void CE15056_TwoMedicsTookHimInOneTick_OneLetsGo()
        {
            using var w = new World();
            w.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.CasualtyClaim>();
            var far = w.Man(9f, Max); var near = w.Man(3f, Max);   // ⭐ the farther one has the lower id
            var man = w.Man(1f, 20f);
            foreach (var m in new[] { far, near })
                w.Repo.AddComponent(m, new Fdp.Toolkit.Combat.Components.CasualtyClaim { Casualty = (long)man.PackedValue, Until = 60, Since = 0 });
            long After(Entity medic)
            {
                var p = new MedicalResponseBehavior.MedicalResponseParams { Search = 100f, TreatSeconds = 5f, HasScene = 1 };
                var ws = default(MedicalResponseBehavior.MedicalResponseState);
                ws.HasScene = 1; ws.IsOut = 1; ws.CasualtyPacked = (long)man.PackedValue;
                MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo);
                return ws.CasualtyPacked;
            }
            Assert.Equal(0L, After(far));
            Assert.Equal((long)man.PackedValue, After(near));
        }

        /// <summary>⭐⭐ <c>CE-18129</c> — his loading failed with the man still in his arms: he tries again; his ambulance taken meanwhile ⇒ he lays him down; his hands empty ⇒ he goes on to the next.
        /// 🔴 Red-proofs: the held man forgotten (as before) ⇒ rows 1 and 2 · the taken ambulance not asked ⇒ row 2.</summary>
        [Theory]
        [InlineData(true, false, MedicalResponseBehavior.LoadStep)]
        [InlineData(true, true, MedicalResponseBehavior.PutDownStep)]
        [InlineData(false, false, 0)]
        public unsafe void CE18129_TheLoadingFailed_HeDoesNotForgetTheManInHisArms(bool holdsHim, bool ambulanceTaken, byte step)
        {
            using var w = new World();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            var medic = w.Man(0f, Max);
            var casualty = w.Man(0.5f, 20f);
            var arms = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            if (holdsHim) { arms.Passengers[0] = casualty; arms.Count = 1; }
            w.Repo.AddComponent(medic, arms);
            var ambulance = w.Repo.CreateEntity();
            var load = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            if (ambulanceTaken) { load.Passengers[1] = w.Man(30f, 20f); load.Count = 1; }
            w.Repo.AddComponent(ambulance, load);   // no place in the world: every loading fails at once

            var p = new MedicalResponseBehavior.MedicalResponseParams { Search = 100f, TreatSeconds = 1f, HasScene = 1, Vehicle = ambulance };
            var ws = default(MedicalResponseBehavior.MedicalResponseState);
            ws.HasScene = 1; ws.IsOut = 1;
            ws.StretcherPacked = (long)casualty.PackedValue;
            ws.StretcherStep = MedicalResponseBehavior.LoadStep;
            ws.Load = new LoadCasualtyNodeParams { Vehicle = ambulance };
            MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo);
            Assert.Equal(holdsHim ? (long)casualty.PackedValue : 0L, ws.StretcherPacked);
            if (holdsHim) Assert.Equal(step, ws.StretcherStep);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9) — a driver hurt in his crashed car: the medic works on him from BESIDE the hull (its
        /// middle is out of his reach), then gets him out of the seat — one Disembark command, after the work — before the stretcher. 🔴 Red-proofs (compiling): <c>Beside</c>
        /// null ⇒ he never kneels · the wreck clause dropped from <c>WantsHim</c> ⇒ no stretcher · the extricate step skipped ⇒ no command.
        /// </summary>
        [Fact]
        public unsafe void CE13364_ADriverHurtInHisCar_IsTreatedAtItsSide_AndGotOutOfHisSeat()
        {
            using var w = new World();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            w.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            w.Repo.RegisterComponent<CarKinem.Core.VehicleParams>();
            w.Repo.Bus.Register<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>();
            var car = w.Repo.CreateEntity();
            w.Repo.AddComponent(car, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            w.Repo.AddComponent(car, new CarKinem.Core.VehicleParams { Length = 4.5f, Width = 2f, Class = CarKinem.Core.VehicleClass.PersonalCar });
            var driver = w.Man(0f, 20f);
            w.Repo.AddComponent(driver, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = car, Seat = 0 });
            var medic = w.Man(0f, Max);
            w.Repo.SetComponent(medic, new SimTransform { Position = new Vector3(0f, -1.9f, 0f), Rotation = Quaternion.Identity });   // at the hull's right side, 1.9 m from its middle
            var ambulance = w.Repo.CreateEntity();
            w.Repo.AddComponent(ambulance, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());

            var p = new MedicalResponseBehavior.MedicalResponseParams { Search = 100f, TreatSeconds = 1f, HasScene = 1, Vehicle = ambulance };
            var ws = default(MedicalResponseBehavior.MedicalResponseState);
            ws.HasScene = 1;
            ws.CasualtyPacked = (long)driver.PackedValue;
            void Tick(float seconds) { w.Advance(seconds); w.Repo.SetSimulationTime((float)w.Now); MedicalResponseBehavior.Respond(ref p, ref ws, medic, w.Repo); }
            int Out() { w.Repo.Bus.SwapBuffers(); return w.Repo.Bus.Read<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>().Length; }

            Tick(0f);
            Tick(2f);
            Assert.True(Stabilised(w, driver), "treated from beside the car");
            Assert.Equal((long)driver.PackedValue, ws.StretcherPacked);
            Tick(0.1f);
            Assert.Equal(0, Out());                                       // it takes work to get him out
            Tick(MedicalResponseBehavior.ExtricateSeconds + 0.1f);
            Assert.Equal(1, Out());
            Tick(0.1f);
            Assert.Equal(0, Out());                                       // asked once
            w.Repo.RemoveComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(driver);
            Tick(0.1f);
            Assert.Equal(1, ws.StretcherStep);                            // out: now he is carried like any other
        }

        /// <summary>⭐ A medic out of reach walks to the casualty first — he does not treat from across the street.</summary>
        [Fact]
        public void CE13328_OutOfReach_HeWalksToHimFirst()
        {
            using var w = new World();
            var medic = w.Man(0f, Max);
            var casualty = w.Man(30f, 20f);
            var ws = default(TreatCasualtyNodes.TreatState);

            for (int tick = 0; tick < 5; tick++) { w.Advance(1f); TreatCasualtyNodes.Treat(w.Repo, medic, casualty, 1f, ref ws); }

            Assert.Equal(0, ws.Kneeling);
            Assert.False(Stabilised(w, casualty));
        }
    }
}
