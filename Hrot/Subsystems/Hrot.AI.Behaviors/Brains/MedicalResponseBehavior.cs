using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Spatial.Eqs;
using FDP.Eqs;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13329</c> (MD-2; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §3.2, §21.6) — <c>MedicalResponse</c>, the
    /// CIVIL MEDIC at a scene: SEARCH → TRIAGE → TREAT, over and over until nobody is left to treat.
    ///
    /// <para>⭐ <b>The triage is the ASK</b> (<see cref="FindCasualties"/>): the incapacitated first, then the wounded, each nearest him first,
    /// with the dead, the already stabilised and anyone beside a fire left out. ⛔ No brain-side ranking exists to drift from it.</para>
    ///
    /// <para>⭐ <b>The treatment is the ONE step</b> (<see cref="TreatCasualtyNodes"/>, §20.1) — the same one the squad medic uses before he
    /// carries. ⛔ Never a second treatment.</para>
    ///
    /// <para>⭐ He asks AGAIN after each man: the one he treated is stabilised, so the answer no longer offers him and the next casualty comes
    /// up by itself. ⛔ No list is kept on the brain, so none can go stale.</para>
    /// </summary>
    public static class MedicalResponseBehavior
    {
        /// <summary>The child sensor that asks for the casualties (one per medic).</summary>
        public const int CasualtiesSite = 0x13329001;

        /// <summary>How far round the scene he looks for casualties (m); 0 keeps this.</summary>
        public const float DefaultSearchMetres = 120f;

        /// <summary>⛔ <c>CE-14042</c> — how long a medic's claim on a casualty holds (s) before it lapses, so a medic who never arrives
        /// does not reserve a man for ever. Comfortably longer than a walk across a scene plus a treatment.</summary>
        public const float ClaimSeconds = 60f;

        /// <summary>How long he waits for an answer before trying again (s).</summary>
        public const float AskTimeoutSeconds = 5f;

        /// <summary>⛔ <b>How many EMPTY answers in a row mean the scene really is clear.</b> 📌 CE-13319's lesson in a second shape: ONE empty
        /// answer at t≈0 — before the casualties are registered, or before the solver's first pass — must never end a medic's day.</summary>
        public const byte EmptyAsksBeforeDone = 3;

        /// <summary>⛔ Empty answers before this much sim time has passed are not counted at all: the world is still settling.</summary>
        public const float WarmUpSeconds = 5f;

        [StructLayout(LayoutKind.Sequential)]
        public struct MedicalResponseParams
        {
            public float Search;
            public float TreatSeconds;
            /// <summary>Where the incident is; valid when <see cref="HasScene"/> is 1, else where he stands when it starts.</summary>
            public Vector3 Scene;
            public byte HasScene;
            /// <summary>⭐ <c>CE-13355</c> — his own vehicle (Null = he only treats).</summary>
            public Entity Vehicle;
            /// <summary>⭐ <c>CE-13362</c> — the CCS, where the waiting are loaded first (<see cref="HasCcs"/> 0 = none).</summary>
            public Vector3 Ccs;
            public byte HasCcs;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MedicalResponseState
        {
            public EqsSensorHandle Sensor;
            public uint LastAnswerTick;
            public Vector3 Scene;
            public byte HasScene;
            /// <summary>1 while an ask is out.</summary>
            public byte Asking;
            public SimInstant Since;
            /// <summary>The casualty he is treating (0 = none).</summary>
            public long CasualtyPacked;
            public TreatCasualtyNodes.TreatState Treating;
            /// <summary>How many he has stabilised (⭐ a scenario reads it; diagnostics).</summary>
            public byte Treated;
            /// <summary>1 once the scene is CLEAR — several empty answers in a row, not one (see <see cref="EmptyAsksBeforeDone"/>).</summary>
            public byte Done;
            /// <summary>How many empty answers have come in a row; any casualty found resets it.</summary>
            public byte EmptyAsks;
            /// <summary>When he started, so an early empty answer can be ignored.</summary>
            public SimInstant Started;
            /// <summary>1 once <see cref="Started"/> is set.</summary>
            public byte HasStarted;
            /// <summary>⭐ <c>CE-13355</c> — the man he is stretchering to his vehicle (0 = none), and the step: 1 take, 2 seat him, 3 board.</summary>
            public long StretcherPacked;
            public byte StretcherStep;
            /// <summary>⭐ <c>CE-13364</c> — getting him out of a wreck's seat: since when, and 1 once asked.</summary>
            public byte ExtricateAsked;
            public SimInstant ExtricateSince;
            /// <summary>⭐ <c>CE-15056</c> — when he told the man who can walk to go to the ambulance (0 = not yet), and since when he waits for him to be aboard.</summary>
            public SimInstant WalkToldAt;
            public SimInstant WalkSince;
            /// <summary>⭐ <c>CE-15056</c> — when he last said he is on his way to the ambulance; and 1 once nobody is left and he goes back to it himself.</summary>
            public SimInstant BoardingSaidAt;
            public byte GoesBack;
            /// <summary>⭐ <c>CE-13462</c> ② — 1 while he rides with his LOADED ambulance: it may come back for the dead (EmergencyRun), and then he gets out again.</summary>
            public byte RidesBack;
            public PickUpNodeParams Take;
            public LoadCasualtyNodeParams Load;
            public EmbarkNodeParams Board;
            /// <summary>⭐ <c>CE-18129</c> — laying down the man he could not load.</summary>
            public PutDownNodeParams Down;
            /// <summary>⭐ <c>CE-13355</c> — the crew get out first (§2 <i>"crew out"</i>): his own disembark, while he still sits in a vehicle.</summary>
            public DisembarkNodeParams Out;
            public byte IsOut;
            /// <summary>⭐ <c>CE-13362</c> — the CCS ask, and 1 while the man in hand came from it (a short re-check, not a full treatment).</summary>
            public EqsSensorHandle WaitSensor;
            public uint WaitTick;
            public byte FromCcs;
            /// <summary>⭐ <c>CE-13361</c> — the walking casualty he last sent to the CCS, and when (he is not told again within <see cref="TellAgainSeconds"/>).</summary>
            public long ToldPacked;
            public SimInstant ToldAt;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MedicalResponseBlackboard
        {
            public MedicalResponseParams Params;
            public MedicalResponseState State;
        }

        [BehaviorResolver(BehaviorNames.MedicalResponse)]
        public static void Resolve(in MedicalResponseParamsJsonDto authored, ref MedicalResponseBlackboard block, EntityRepository world, Entity self)
        {
            var scene = authored.Scene.Local;
            block.Params = new MedicalResponseParams
            {
                Search = authored.Search > 0f ? authored.Search : DefaultSearchMetres,
                TreatSeconds = authored.TreatSeconds > 0f ? authored.TreatSeconds : TreatCasualtyNodes.DefaultTreatSeconds,
                Scene = scene,
                HasScene = scene == Vector3.Zero ? (byte)0 : (byte)1,
                Vehicle = authored.Vehicle.Ref.Resolve(world),   // ⭐ CE-13355
                Ccs = authored.Ccs.Local,                         // ⭐ CE-13362
                HasCcs = authored.Ccs.Local == Vector3.Zero ? (byte)0 : (byte)1,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.MedicalResponse, Classes = new[] { "Infantry", "SecurityForce", "Civilian" }, Params = typeof(MedicalResponseParamsJsonDto),
                  Categories = BehaviorCategory.Civilian | BehaviorCategory.AllMilitary, Description = "Searches a scene, triages the casualties and treats them.")]
        [BTreeDefinition(BehaviorNames.MedicalResponse, Curated = true, Group = "Library/Casualties and engineering", ParamsType = typeof(MedicalResponseBlackboard))]
        public static BTreeBuilder<MedicalResponseBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<MedicalResponseBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Respond);

        /// <summary>
        /// One tick: treat the man he has, else ask for the next. ⭐ Running while anybody is left; Success once an answer comes back empty —
        /// the scene's casualties are all stabilised.
        /// </summary>
        public static NodeStatus Respond(ref MedicalResponseParams p, ref MedicalResponseState ws, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Running;
            // ⛔ A ZERO RADIUS IS NEVER A MEANINGFUL ASK — it answers "nobody, anywhere" for ever. The resolver fills these in, but a brain
            //   whose params never reached it (a default-constructed blackboard) must still behave like a medic, not like a statue.
            float search = p.Search > 0f ? p.Search : DefaultSearchMetres;
            float treatFor = p.TreatSeconds > 0f ? p.TreatSeconds : TreatCasualtyNodes.DefaultTreatSeconds;
            if (ws.HasScene == 0)
            {
                ws.Scene = p.HasScene != 0 ? p.Scene : world.GetComponentRO<SimTransform>(self).Position;
                ws.HasScene = 1;
            }
            if (ws.Done != 0) return NodeStatus.Success;
            // ⭐⭐ CE-13462 ② (R-4482) — he rode away with his loaded ambulance; it came BACK for the dead (EmergencyRun's Home leg): standing empty near the scene
            //   again, he gets out and carries on — ⛔ no new order (the HQ orders a crew once per incident, IncidentScene.OrderMedics). 📐 §20.1f
            if (ws.RidesBack != 0 && ws.GoesBack == 0)   // ⚠ once aboard: while he still walks to it, GoBack carries him (📐 a first build froze him 9 m short of the door)
            {
                if (!BackAtTheScene(in p, in ws, world, self)) return NodeStatus.Running;
                ws.RidesBack = 0; ws.GoesBack = 0; ws.IsOut = 0; ws.Asking = 0; ws.EmptyAsks = 0; ws.HasStarted = 0; ws.Board = default;
                return NodeStatus.Running;
            }

            // ⭐ CE-13355 — a crew man ordered from his seat gets out first (⛔ a man CARRIED is a casualty, never a medic: only a seated rider)
            if (ws.IsOut == 0)
            {
                if (SeatedInAVehicle(world, self))
                {
                    // ⚠ Failure = refused (the vehicle still moving): asked again next tick. Out ⇒ an unset scene is where he stands NOW, not where he sat
                    if (EmbarkNodes.Disembark(ref ws.Out, self, world) != NodeStatus.Success) return NodeStatus.Running;
                    ws.Out = default;
                    ws.HasScene = 0;
                    ws.IsOut = 1;
                    return NodeStatus.Running;
                }
                ws.IsOut = 1;
            }

            // ⭐⭐ CE-13355 — the man he treated goes to HIS vehicle: take him, seat him, board (StretcherToVehicle's own three nodes, ⛔ no second carry)
            if (ws.StretcherPacked != 0)
            {
                if (ws.StretcherStep != WalkStep) KeepBoarding(ref ws, world, self);   // ⭐ CE-15056 — the ambulance waits for me while I hold this claim
                var status = Stretcher(ref ws, self, world);
                if (status == NodeStatus.Success) Unclaim(world, self);   // ⭐ CE-15056 — aboard: the ambulance may go
                if (status == NodeStatus.Success)
                {
                    // ⭐⭐ CE-13462 ② — aboard with him: the run takes them to the hospital; with bodies still lying at his scene it comes back for them, and he rides
                    //   with it (📐 lc-showcase-armed-response: the LOADER's order ended here, so he never got out again)
                    if (DeadAtMyScene(in ws, world)) { ws.RidesBack = 1; ws.StretcherPacked = 0; ws.StretcherStep = 0; return NodeStatus.Running; }
                    ws.Done = 1; return NodeStatus.Success;
                }
                // ⭐⭐ CE-18129 — he could not, and HOLDS him: he tries again; his vehicle taken or gone ⇒ he lays him down first. ⛔ Was: he let the task go and kept the man, and took nobody else for
                //   the rest of the incident (📐 ir-incident-medics: one failed walk at the crowded CCS)
                if (status == NodeStatus.Failure && Embarkation.LoadOf(world, self) is var held && !held.IsNull && (long)held.PackedValue == ws.StretcherPacked)
                {
                    bool free = !p.Vehicle.IsNull && world.IsAlive(p.Vehicle) && !EmergencyRunBehavior.CarriesCasualty(world, p.Vehicle);
                    ws.StretcherStep = free ? LoadStep : PutDownStep;
                    ws.Load = new LoadCasualtyNodeParams { Vehicle = p.Vehicle };
                    ws.Down = default;
                }
                else if (status == NodeStatus.Failure) { ws.StretcherPacked = 0; Unclaim(world, self); }   // ⚠ he could not: he goes on treating
                return NodeStatus.Running;
            }

            // ⭐⭐ CE-13462 ① (🔒 R-4482, the user: "the crew leaves together") — HIS OWN AMBULANCE IS LOADED (his partner seated a casualty in it): he goes with it.
            //   With no LIVING man in his hands he leaves what he is doing and gets in (GoBack — its claim is what makes the ambulance wait, MedicComes); treating
            //   a living man, he first finishes him, and his claim names the ambulance meanwhile so it waits. 📐 lc-showcase-armed-response: each ambulance left a
            //   medic behind — GoBack came only when NOTHING was left to treat, and the dead kept him busy for ever (Urban Incident §20.1f)
            if (ws.GoesBack == 0 && MyAmbulanceIsLoaded(in p, world, self))
            {
                var inHand = new Entity((ulong)ws.CasualtyPacked);
                bool living = ws.CasualtyPacked != 0 && world.IsAlive(inHand) && Fdp.Toolkit.Combat.Injury.StateOf(world, inHand) != Fdp.Toolkit.Combat.InjuryState.Dead;
                if (!living)
                {
                    if (ws.CasualtyPacked != 0) TreatCasualtyNodes.Leave(world, self, ref ws.Treating);
                    ws.CasualtyPacked = 0; ws.FromCcs = 0; ws.Treating = default;
                    Unclaim(world, self);
                    ws.RidesBack = DeadAtMyScene(in ws, world) ? (byte)1 : (byte)0;   // ⭐ ② — he rides with it when it will come back for the dead
                    return GoBack(ref ws, in p, world, self, world.SimulationTime);
                }
                WaitForMe(world, self, p.Vehicle);
            }

            // ⭐ the man in hand first: one casualty at a time, to the end
            if (ws.CasualtyPacked != 0)
            {
                var casualty = new Entity((ulong)ws.CasualtyPacked);
                // ⭐⭐ CE-15056 — two medics took him in the same tick (neither could see the other's claim yet): one lets him go and asks for the next man. 📐 T119: both walked round one man, each pushing
                //   the other out of reach, for 33 s until he was dead, and then round the next one
                if (AnotherHasHim(world, self, ws.CasualtyPacked))
                {
                    TreatCasualtyNodes.Leave(world, self, ref ws.Treating);
                    ws.CasualtyPacked = 0; ws.FromCcs = 0; ws.Treating = default;
                    Unclaim(world, self);
                    return NodeStatus.Running;
                }
                // ⭐⭐ CE-13462 ② (§10a: "the dead go to the hospital too — after the living, in the same ambulances") — a BODY: no kneel (the treatment refuses the dead,
                //   rightly), straight to the stretcher into his own ambulance when it has room; the triage already offered the living first. 📐 lc-showcase-armed-response:
                //   the ambulance came back and its crew got out again, but nothing ever lifted a body — the stretcher started only after a successful treatment
                if (world.IsAlive(casualty) && Fdp.Toolkit.Combat.Injury.StateOf(world, casualty) == Fdp.Toolkit.Combat.InjuryState.Dead)
                {
                    if (WantsHim(world, p.Vehicle, casualty) && !SomebodyIsWorse(world, casualty, search)) StartStretcher(ref ws, casualty, p.Vehicle, world);
                    ws.CasualtyPacked = 0; ws.FromCcs = 0; ws.Treating = default;
                    if (ws.StretcherPacked == 0) Unclaim(world, self);
                    return NodeStatus.Running;
                }
                var status = TreatCasualtyNodes.Treat(world, self, casualty, treatFor, ref ws.Treating);
                if (status == NodeStatus.Running) return NodeStatus.Running;
                if (status == NodeStatus.Success && ws.Treated < byte.MaxValue) ws.Treated++;
                if (status == NodeStatus.Success && WantsHim(world, p.Vehicle, casualty) && !SomebodyIsWorse(world, casualty, search)) StartStretcher(ref ws, casualty, p.Vehicle, world);   // ⭐ CE-13355
                ws.CasualtyPacked = 0;          // ⭐ treated, or he is gone: ask again — he is stabilised now, so the answer skips him
                ws.FromCcs = 0;
                ws.Treating = default;
                if (ws.StretcherPacked == 0) Unclaim(world, self);   // ⭐ CE-14042 — my claim dies with my interest in him (⭐ CE-15056 — he whom I bring to the ambulance stays mine until we are both aboard)
                return NodeStatus.Running;
            }

            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0.0;
            if (ws.GoesBack != 0) return GoBack(ref ws, in p, world, self, now);
            if (ws.HasStarted == 0) { ws.Started = (SimInstant)now; ws.HasStarted = 1; }
            if (ws.Asking == 0) { ws.Asking = 1; ws.Since = (SimInstant)now; }

            // ⭐⭐ CE-13362 — THE CCS HAND-OVER: with room in his own vehicle, the worst man WAITING at the CCS first (stabilised or not, P1 before P2),
            //   a short re-check, then the stretcher (the step below, as for a man he treated himself)
            if (Waiting(in p, ref ws, self, world)) return NodeStatus.Running;

            bool got = SquadManeuverRunner.AskTerrainAll(world, self, ref ws.Sensor, ref ws.LastAnswerTick, FindCasualties.BlueprintId,
                                                   CasualtiesSite, search, self, ws.Scene, out var answers);
            if (!got)
            {
                // ⚠ an ask that never answers must not freeze him: let it go and ask afresh
                if (now - ws.Since > AskTimeoutSeconds) { Drop(world, ref ws); ws.Asking = 0; }
                return NodeStatus.Running;
            }
            ws.Asking = 0;

            var found = answers.GetSpanRO();
            int answered = Math.Clamp(answers.Count, 0, found.Length);   // ⛔ the span is the CAPACITY, never the count (CE-13319's lesson)
            if (answered == 0)
            {
                // ⛔⛔ CE-13319's lesson in a second shape: ONE empty answer must never end his day. AskTerrainAll answers TRUE with an empty
                //   buffer both for "nothing to ask" and for a genuinely clear scene, and at t≈0 the casualties may not be registered yet.
                //   ⭐ So: ignore empties while the world settles, and take the scene as clear only after several in a row.
                if (now - ws.Started > WarmUpSeconds && ws.EmptyAsks < byte.MaxValue) ws.EmptyAsks++;
                if (ws.EmptyAsks >= EmptyAsksBeforeDone) return GoBack(ref ws, in p, world, self, now);
                return NodeStatus.Running;
            }
            ws.EmptyAsks = 0;   // ⭐ somebody is there: the count starts afresh

            // ⭐ the top of the triage: the ask already put him there
            // ⭐⭐ CE-13361 (C4, IR-14) — at an incident (a CCS), a WOUNDED man can walk (P3): he is TOLD to go to the CCS and is treated there, never followed.
            //   📐 Why the medic used to follow him: the triage offers the wounded in one tier whether he lies or walks, and the treatment step re-issues its walk
            //   to wherever he is — a man on the move never comes within reach (ir-incident-medics, 125–175 s, ~2 m behind). ⛔ No CCS (ir-medics-treat) ⇒ as before.
            int pick = 0;
            if (p.HasCcs != 0)
            {
                pick = -1;
                for (int i = 0; i < answered && pick < 0; i++)
                {
                    var c = new Entity((ulong)found[i].EntityId);
                    if (Fdp.Toolkit.Combat.Injury.StateOf(world, c) != Fdp.Toolkit.Combat.InjuryState.Wounded || NearCcs(world, c, p.Ccs)) { pick = i; continue; }
                    Tell(ref ws, self, world, c, now);
                }
                if (pick < 0) return NodeStatus.Running;   // only walking casualties: they are on their way; ⛔ not "the scene is clear"
            }
            ws.CasualtyPacked = found[pick].EntityId;
            ws.Treating = default;
            Claim(world, self, ws.CasualtyPacked, now);   // ⭐⭐ CE-14042 — so a second medic goes to the NEXT man, not to mine
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14042</c> — MARK THE MAN AS MINE, on MYSELF (the <c>CoverClaim</c> pattern), so the triage answer hides him from the
        /// other medics. ⭐ A SELF-write, which the parallel rule allows; ⛔ the casualty is never written here.
        /// ⭐ The claim is re-stamped every time he is re-taken, and <see cref="ClaimSeconds"/> expires it if the medic never arrives.
        /// </summary>
        internal static void Claim(EntityRepository world, Entity self, long casualty, double now, Entity boards = default)
        {
            if (!world.IsComponentTypeRegistered<CasualtyClaim>()) return;
            var claim = new CasualtyClaim { Casualty = casualty, Until = now + ClaimSeconds, Since = now, Boards = boards };
            // ⭐ the parallel rule: a component is ADDED with its final value, never added and then written
            if (world.HasComponent<CasualtyClaim>(self)) world.SetComponent(self, claim);
            else world.AddComponent(self, claim);
        }

        /// <summary>⭐ <c>CE-13462</c> ① — his own ambulance is here and carries a casualty, and he is not in it.</summary>
        private static bool MyAmbulanceIsLoaded(in MedicalResponseParams p, EntityRepository world, Entity self)
            => !p.Vehicle.IsNull && world.IsAlive(p.Vehicle) && EmergencyRunBehavior.Loaded(world, p.Vehicle)   // ⭐ ② a body too
               && !(world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(self) && world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity == p.Vehicle);

        /// <summary>⭐ <c>CE-13462</c> ② — bodies still lie at his scene (the run comes back for them, <see cref="EmergencyRunBehavior.DeadLeftAt"/>): he rides back. ⛔ Otherwise
        /// he finishes as before — a <c>MedicalResponse</c> that never ends would block an authored medic's next task. Asked once, on boarding.</summary>
        private static bool DeadAtMyScene(in MedicalResponseState ws, EntityRepository world) => ws.HasScene != 0 && EmergencyRunBehavior.DeadLeftAt(world, ws.Scene);

        /// <summary>⭐ <c>CE-13462</c> ② — he sits in his own ambulance, it stands still, carries nobody, within <see cref="BackAtSceneMetres"/> of his scene.</summary>
        private static bool BackAtTheScene(in MedicalResponseParams p, in MedicalResponseState ws, EntityRepository world, Entity self)
        {
            if (p.Vehicle.IsNull || !world.IsAlive(p.Vehicle) || !world.HasComponent<SimTransform>(p.Vehicle)) return false;
            if (!SeatedInAVehicle(world, self) || world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity != p.Vehicle) return false;
            if (EmergencyRunBehavior.Loaded(world, p.Vehicle)) return false;
            if (world.IsComponentTypeRegistered<SimVelocity>() && world.HasComponent<SimVelocity>(p.Vehicle)
                && world.GetComponentRO<SimVelocity>(p.Vehicle).Linear.LengthSquared() > StandingMps * StandingMps) return false;
            var at = world.GetComponentRO<SimTransform>(p.Vehicle).Position;
            return Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(ws.Scene.X, ws.Scene.Y)) <= BackAtSceneMetres;
        }

        /// <summary>⭐ <c>CE-13462</c> ② — back at the scene: within this of it (m), and standing below this (m/s).</summary>
        public const float BackAtSceneMetres = 80f, StandingMps = 0.3f;

        /// <summary>⭐ <c>CE-13462</c> ① — "wait for me": his claim on the man he treats also names his ambulance, renewed, ⛔ keeping its <c>Since</c> (the older claim
        /// wins a tie, <see cref="AnotherHasHim"/> — a fresh one would give his man away).</summary>
        private static void WaitForMe(EntityRepository world, Entity self, Entity vehicle)
        {
            if (!world.IsComponentTypeRegistered<CasualtyClaim>() || !world.HasComponent<CasualtyClaim>(self)) return;
            var claim = world.GetComponentRO<CasualtyClaim>(self);
            double now = world.SimulationTime;
            if (claim.Boards == vehicle && claim.Until - now > ClaimSeconds - SayAgainSeconds) return;   // fresh enough
            claim.Boards = vehicle;
            claim.Until = now + ClaimSeconds;
            world.SetComponent(self, claim);
        }

        /// <summary>⭐ <c>CE-15056</c> — does another medic have this man: an older live claim, or one of the same tick by the medic who is NEARER to him (then the lower id). 📐 By id alone the man of lc-showcase-traffic-accident bled out: his medic had got out on the far side of the ambulance, the other was 8 m ahead. ⭐ Seen a tick late (the tick-start view), by both alike.</summary>
        private static bool AnotherHasHim(EntityRepository world, Entity self, long casualty)
        {
            if (!world.IsComponentTypeRegistered<CasualtyClaim>() || !world.HasComponent<CasualtyClaim>(self)) return false;
            var mine = world.GetComponentRO<CasualtyClaim>(self);
            double now = world.SimulationTime;
            if (mine.Casualty != casualty || mine.Until <= now || now - mine.Since > TieSeconds) return false;   // ⭐ a tie shows at once: asked only then (the query allocates)
            foreach (var medic in world.Query().With<CasualtyClaim>().Build())
            {
                if (medic == self) continue;
                ref readonly var his = ref world.GetComponentRO<CasualtyClaim>(medic);
                if (his.Casualty == casualty && his.Until > now && (his.Since < mine.Since || his.Since == mine.Since && Nearer(medic))) return true;
            }
            return false;

            bool Nearer(Entity other)
            {
                var him = new Entity((ulong)casualty);
                float his = ToHim(world, other, him), my = ToHim(world, self, him);
                return his < my || his == my && other.PackedValue < self.PackedValue;
            }
        }

        private static float ToHim(EntityRepository world, Entity medic, Entity casualty)
            => world.IsAlive(casualty) && world.HasComponent<SimTransform>(casualty) && world.HasComponent<SimTransform>(medic)
                ? Vector3.Distance(world.GetComponentRO<SimTransform>(medic).Position, world.GetComponentRO<SimTransform>(casualty).Position) : 0f;

        /// <summary>How long after taking a man a medic looks whether another took him too (s); how often he says again that he is on his way to the ambulance (s).</summary>
        public const float TieSeconds = 0.5f, SayAgainSeconds = 5f;
        /// <summary>The ambulance is gone when it is farther than this (m): a medic does not walk after it.</summary>
        public const float GoBackMetres = 60f;

        /// <summary>⭐ <c>CE-15056</c> — "wait for me": his claim names the ambulance he is getting into (<c>EmergencyRunBehavior</c> holds its stand for it).</summary>
        private static void KeepBoarding(ref MedicalResponseState ws, EntityRepository world, Entity self)
        {
            double now = world.SimulationTime;
            if (ws.StretcherStep == BoardStep || ws.BoardingSaidAt > 0d && now - ws.BoardingSaidAt < SayAgainSeconds) return;   // ⛔ on the last stretch the claim runs out: nobody waits for good
            ws.BoardingSaidAt = (SimInstant)Math.Max(now, 1e-3);
            Claim(world, self, ws.StretcherPacked, now, ws.Load.Vehicle);
        }

        /// <summary>⭐ <c>CE-15056</c> — nobody is left to treat: he goes back to his own ambulance and gets in, if it is still there and has a place. 📐 T119, <c>ir-traffic-accident</c>: the second medic
        /// stood in the street for the rest of the run and his ambulance left without him.</summary>
        private static NodeStatus GoBack(ref MedicalResponseState ws, in MedicalResponseParams p, EntityRepository world, Entity self, double now)
        {
            if (ws.GoesBack == 0)
            {
                bool there = !p.Vehicle.IsNull && world.IsAlive(p.Vehicle) && world.HasComponent<SimTransform>(p.Vehicle) && Embarkation.FreeSeat(world, p.Vehicle, SeatRole.Passenger) >= 0
                    && Vector3.Distance(world.GetComponentRO<SimTransform>(p.Vehicle).Position, world.GetComponentRO<SimTransform>(self).Position) <= GoBackMetres;
                if (!there) { ws.Done = 1; return NodeStatus.Success; }
                ws.GoesBack = 1;
                ws.Board = new EmbarkNodeParams { Vehicle = p.Vehicle };
                Claim(world, self, 0L, now, p.Vehicle);   // once: after ClaimSeconds nobody waits for him
            }
            var status = EmbarkNodes.Embark(ref ws.Board, self, world);
            if (status == NodeStatus.Running) return NodeStatus.Running;
            Unclaim(world, self);
            if (status == NodeStatus.Success && ws.RidesBack != 0) { ws.GoesBack = 0; return NodeStatus.Running; }   // ⭐ CE-13462 ② — aboard, riding; not done
            ws.RidesBack = 0;
            ws.Done = 1;
            return NodeStatus.Success;
        }

        /// <summary>⛔ Drops my claim, so the man I am leaving is offered to the next medic at once.</summary>
        internal static void Unclaim(EntityRepository world, Entity self)
        {
            if (!world.IsComponentTypeRegistered<CasualtyClaim>() || !world.HasComponent<CasualtyClaim>(self)) return;
            world.SetComponent(self, default(CasualtyClaim));
        }

        /// <summary>Leaving the scene (a new order): the ask and the kneeling stop.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.MedicalResponseBehavior.Respond")]
        public static void Deactivate_Respond(ref MedicalResponseParams p, ref MedicalResponseState ws, Entity self, EntityRepository world)
        {
            TreatCasualtyNodes.Leave(world, self, ref ws.Treating);
            Unclaim(world, self);   // ⭐ CE-14042 — a medic pulled off the scene releases his man to the others
            Drop(world, ref ws);
            ws = default;
        }

        /// <summary>⭐ <c>CE-13361</c> — how long before the same walking casualty is told again, and how long the call is heard (s).</summary>
        public const float TellAgainSeconds = 15f, TellSeconds = 2f;

        /// <summary>⭐ <c>CE-13362</c> — already stabilised (by the police, a firefighter, another medic): a short re-check, not a full treatment.</summary>
        private static bool Stabilised(EntityRepository world, Entity man)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.EffectState>() && world.HasComponent<Fdp.Toolkit.Combat.EffectState>(man) && world.GetComponentRO<Fdp.Toolkit.Combat.EffectState>(man).Stabilised != 0;

        private static bool NearCcs(EntityRepository world, Entity man, Vector3 ccs)
        {
            if (!world.HasComponent<SimTransform>(man)) return false;
            var at = world.GetComponentRO<SimTransform>(man).Position;
            return Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(ccs.X, ccs.Y)) <= WaitAtCcsMetres;
        }

        /// <summary>⭐ <c>CE-13361</c> — "go to the collection point": <see cref="Fdp.Toolkit.Civilians.UtteranceKind.CmdMove"/> ADDRESSED to him, said after the phase through the data's one
        /// door (<c>Utterances.Say</c>; ⛔ not the squad callout policy — a paramedic has no squad in earshot), at most once per <see cref="TellAgainSeconds"/>.</summary>
        private static void Tell(ref MedicalResponseState ws, Entity self, EntityRepository world, Entity man, double now)
        {
            if (ws.ToldPacked == (long)man.PackedValue && now - ws.ToldAt < TellAgainSeconds) return;
            ws.ToldPacked = (long)man.PackedValue;
            ws.ToldAt = (SimInstant)now;
            if (Fdp.Core.ParallelReadCheck.Defers(world)) { Fdp.Core.ParallelReadCheck.CurrentBatch!.Later(TellAfterPhase.Instance, self, 0, (long)man.PackedValue); return; }
            Fdp.Toolkit.Civilians.Utterances.Say(world, self, Fdp.Toolkit.Civilians.UtteranceKind.CmdMove, man, now, TellSeconds);
        }

        private sealed class TellAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly TellAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg)
                => Fdp.Toolkit.Civilians.Utterances.Say(repo, e, Fdp.Toolkit.Civilians.UtteranceKind.CmdMove, new Entity((ulong)arg),
                       repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0.0, TellSeconds);
        }

        /// <summary>⭐ <c>CE-13362</c> — the CCS ask's site, and how far round the CCS a man waits there (m).</summary>
        public const int WaitSite = 0x13362001;
        public const float WaitAtCcsMetres = 8f;

        /// <summary>⭐ <c>CE-13362</c> — takes the first living man the CCS ask offers (the triage order: P1 first) as the man in hand, from the CCS; true when he did.</summary>
        private static bool Waiting(in MedicalResponseParams p, ref MedicalResponseState ws, Entity self, EntityRepository world)
        {
            if (p.HasCcs == 0 || p.Vehicle.IsNull || !world.IsAlive(p.Vehicle) || EmergencyRunBehavior.CarriesCasualty(world, p.Vehicle)) return false;
            if (!SquadManeuverRunner.AskTerrainAll(world, self, ref ws.WaitSensor, ref ws.WaitTick, FindWaitingCasualties.BlueprintId,
                                                   WaitSite, WaitAtCcsMetres, self, p.Ccs, out var answers)) return false;
            var found = answers.GetSpanRO();
            int count = Math.Clamp(answers.Count, 0, found.Length);
            for (int i = 0; i < count; i++)
            {
                var man = new Entity((ulong)found[i].EntityId);
                if (!world.IsAlive(man) || Fdp.Toolkit.Combat.Injury.StateOf(world, man) == Fdp.Toolkit.Combat.InjuryState.Dead) continue;   // the living first
                if (world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(man)) continue;
                // ⭐ already STABILISED (the police, a firefighter, another medic): straight to the stretcher — ⛔ no second kneel. 📐 Both medics of one
                //   ambulance took the same man in one frame and their two kneels crowded each other out of reach for ever; the stretcher's pick-up
                //   refuses a man someone else already holds, so the second goes on to the next.
                if (Stabilised(world, man))
                {
                    if (SomebodyIsWorse(world, man, p.Search > 0f ? p.Search : DefaultSearchMetres)) return false;   // ⭐ CE-15056
                    StartStretcher(ref ws, man, p.Vehicle, world);
                    return true;
                }
                ws.CasualtyPacked = found[i].EntityId;
                ws.Treating = default;
                ws.FromCcs = 1;
                double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0.0;
                Claim(world, self, ws.CasualtyPacked, now);   // ⭐ CE-14042 — the second medic takes the next man
                return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-13355</c> — he sits in a vehicle's seat (embarked, seated — never a man being carried).</summary>
        private static bool SeatedInAVehicle(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(self)
               && world.GetComponentRO<IsEmbarkedTag>(self).Mode == CarryMode.Seated;

        /// <summary>⭐ <c>CE-13355</c> — his vehicle is still here, carries no casualty yet, and the man is down and in nobody's hands.</summary>
        private static bool WantsHim(EntityRepository world, Entity vehicle, Entity casualty)
            => !vehicle.IsNull && world.IsAlive(vehicle) && world.IsAlive(casualty) && !EmergencyRunBehavior.CarriesCasualty(world, vehicle)
               && (!world.IsComponentTypeRegistered<IsEmbarkedTag>() || !world.HasComponent<IsEmbarkedTag>(casualty) || SeatedInAWreck(world, casualty, vehicle, out _));

        /// <summary>⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9) — he sits in the seat of ANOTHER vehicle that is no ambulance (a crashed car): the medic
        /// gets him out before he is carried. ⛔ Never a man in somebody's hands, nor one an ambulance already has.</summary>
        private static bool SeatedInAWreck(EntityRepository world, Entity casualty, Entity ambulance, out Entity wreck)
        {
            wreck = Entity.Null;
            if (!SeatedInAVehicle(world, casualty)) return false;
            wreck = world.GetComponentRO<IsEmbarkedTag>(casualty).VehicleEntity;
            return !wreck.IsNull && world.IsAlive(wreck) && !wreck.Equals(ambulance) && !Embarkation.IsPersonCarrier(world, wreck)
                   && SupportCommandBehavior.ServiceOf(world, wreck)?.Service != Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance;
        }

        /// <summary>⭐ <c>CE-13364</c> — how long the medic works to get him out of his seat (s), and how long he waits for him to be out before he gives him up.</summary>
        public const float ExtricateSeconds = 6f, ExtricateTimeoutSeconds = 12f;

        /// <summary>The stretcher step before the three nodes: out of the wreck.</summary>
        private const byte ExtricateStep = 9;

        /// <summary>⭐ <c>CE-18129</c> — the stretcher steps he goes back to: seating him, and laying him down.</summary>
        public const byte LoadStep = 2, BoardStep = 3, PutDownStep = 8;

        /// <summary>⭐⭐ <c>CE-15056</c> — the step of a man who can WALK, how long before he is told again, and how long the medic waits for him to be aboard (s).</summary>
        public const byte WalkStep = 10;
        public const float TellToWalkAgainSeconds = 15f, WalkTimeoutSeconds = 60f;
        /// <summary>A hurt man's pace to the ambulance (m/s).</summary>
        public const float WalkMps = 1.2f;
        private static readonly int s_embarkHash = BehaviorHash.FromName(BehaviorNames.Embark), s_civilianHash = BehaviorHash.FromName(BehaviorNames.CivilianHsm),
            s_reactHash = BehaviorHash.FromName(BehaviorNames.CivilianReact);

        /// <summary>A man who is down is carried; a hurt man who can walk walks (<c>Embarkation.TryEmbark</c>: only a man DOWN is ever carried).</summary>
        /// <summary>⭐ <c>CE-15056</c> — who is carried (step 1) and who is told to walk (<see cref="WalkStep"/>). ⭐⭐ <c>CE-13462</c> — the DEAD are carried: 📐 a body was told to
        /// walk to the ambulance (it is not "incapacitated") and its medic waited for it for good (lc-showcase-armed-response, a probe: step 10 from 209 s to the end).</summary>
        private static byte FirstStep(EntityRepository world, Entity man)
            => Fdp.Toolkit.Combat.Injury.IsIncapacitated(world, man) || Fdp.Toolkit.Combat.Injury.StateOf(world, man) == Fdp.Toolkit.Combat.InjuryState.Dead ? (byte)1 : WalkStep;

        /// <summary>
        /// ⭐⭐ <c>CE-15056</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.6i) — the hurt man who can walk is TOLD to get into the ambulance (the medic's own claim names it; anyone but a civilian is ordered) and walks there himself; the
        /// medic goes with him and boards. Success = both aboard. He collapses on the way ⇒ he is carried after all. 📐 Before: the medic tried to lift him, was refused, and tried again for good
        /// (tutorial T119: a driver at 37 of 100 HP, both paramedics kneeling over him for 100 s, the ambulance empty 16 m away).
        /// ⛔ The man is never written here: the order is an event, as every order is.
        /// </summary>
        private static NodeStatus WalkHim(ref MedicalResponseState ws, Entity self, EntityRepository world)
        {
            var man = new Entity((ulong)ws.StretcherPacked);
            var ambulance = ws.Load.Vehicle;
            if (!world.IsAlive(man) || !world.IsAlive(ambulance)) return NodeStatus.Failure;
            bool aboard = SeatedInAVehicle(world, man) && world.GetComponentRO<IsEmbarkedTag>(man).VehicleEntity == ambulance;
            bool meAboard = SeatedInAVehicle(world, self);
            double now = world.SimulationTime;
            if (!aboard)
            {
                if (EmergencyRunBehavior.CarriesCasualty(world, ambulance)) return meAboard ? NodeStatus.Success : NodeStatus.Failure;   // it took another man: he rides with that one, or goes on treating
                if (Fdp.Toolkit.Combat.Injury.IsIncapacitated(world, man))
                {
                    ws.StretcherStep = 1;
                    ws.Board = new EmbarkNodeParams { Vehicle = ambulance };
                    if (meAboard) ws.IsOut = 0;   // out again, to fetch him
                    return NodeStatus.Running;
                }
                if (ws.WalkSince <= 0d) ws.WalkSince = (SimInstant)Math.Max(now, 1e-3);
                if (now - ws.WalkSince > WalkTimeoutSeconds) { if (meAboard) ws.IsOut = 0; return NodeStatus.Failure; }   // he does not come
                if (ws.WalkToldAt <= 0d || now - ws.WalkToldAt >= TellToWalkAgainSeconds)
                {
                    ws.WalkToldAt = (SimInstant)Math.Max(now, 1e-3);
                    Claim(world, self, ws.StretcherPacked, now, ambulance);   // ⭐ a civilian reads it himself (CivilianBehavior.InMedicsHands)
                    if (!TakesOrders(world, man)) return NodeStatus.Running;
                    int net = world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(ambulance)
                        ? world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(ambulance).Value : 0;
                    world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
                    {
                        Entity = man, IntentId = BehaviorNames.Embark, Origin = BehaviorOrigin.Superior,
                        JsonParams = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{{\"vehicle\":{net},\"speed\":{WalkMps}}}"),
                    });
                }
            }
            if (meAboard) return aboard ? NodeStatus.Success : NodeStatus.Running;
            return EmbarkNodes.Embark(ref ws.Board, self, world) == NodeStatus.Failure && aboard ? NodeStatus.Failure : NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-15056</c> — the one place in the ambulance is for the worst hurt (C4: P1 first): while a living man lies DOWN within <paramref name="within"/> of a man who can walk, in no
        /// ambulance yet, the walking man waits. ⛔ Asked once per man treated and while one waits at the CCS, never of a man who is down himself.</summary>
        private static bool SomebodyIsWorse(EntityRepository world, Entity man, float within)
        {
            if (Fdp.Toolkit.Combat.Injury.StateOf(world, man) != Fdp.Toolkit.Combat.InjuryState.Wounded || !world.HasComponent<SimTransform>(man)) return false;
            var at = world.GetComponentRO<SimTransform>(man).Position;
            foreach (var e in world.Query().With<Health>().With<InjuryThresholds>().With<SimTransform>().Build())
            {
                if (e == man || Fdp.Toolkit.Combat.Injury.StateOf(world, e) != Fdp.Toolkit.Combat.InjuryState.Incapacitated || Fdp.Toolkit.Animals.Animals.IsAnimal(world, e)) continue;
                var there = world.GetComponentRO<SimTransform>(e).Position;
                if (Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(there.X, there.Y)) > within) continue;
                if (SeatedInAVehicle(world, e) && SupportCommandBehavior.ServiceOf(world, world.GetComponentRO<IsEmbarkedTag>(e).VehicleEntity)?.Service == Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance) continue;
                return true;
            }
            return false;
        }

        /// <summary>Anyone but a civilian looking after his own wound: a soldier, a policeman is ORDERED aboard (once: not while he is getting in).</summary>
        private static bool TakesOrders(EntityRepository world, Entity man)
        {
            if (!world.IsComponentTypeRegistered<BehaviorState>() || !world.HasComponent<BehaviorState>(man)) return true;
            int does = world.GetComponentRO<BehaviorState>(man).ActiveBehaviorHash;
            return does != s_embarkHash && does != s_civilianHash && does != s_reactHash;
        }

        private static void StartStretcher(ref MedicalResponseState ws, Entity casualty, Entity vehicle, EntityRepository world)
        {
            ws.StretcherPacked = (long)casualty.PackedValue;
            ws.StretcherStep = SeatedInAWreck(world, casualty, vehicle, out _) ? ExtricateStep : FirstStep(world, casualty);   // ⭐ CE-13364 — out of his seat first
            ws.WalkToldAt = default; ws.WalkSince = default; ws.BoardingSaidAt = default;
            ws.ExtricateSince = default; ws.ExtricateAsked = 0;
            ws.Take = new PickUpNodeParams { Casualty = casualty, Mode = CarryMode.Carried };   // ⭐ carried, as StretcherToVehicle's default
            ws.Load = new LoadCasualtyNodeParams { Vehicle = vehicle };
            ws.Board = new EmbarkNodeParams { Vehicle = vehicle };
        }

        /// <summary>⭐ <c>CE-13355</c> — one tick of the three nodes, in order. ⚠ His vehicle took another man first ⇒ he puts this one down and goes on.</summary>
        private static NodeStatus Stretcher(ref MedicalResponseState ws, Entity self, EntityRepository world)
        {
            if (ws.StretcherStep == 1 && EmergencyRunBehavior.CarriesCasualty(world, ws.Load.Vehicle)) return NodeStatus.Failure;
            if (ws.StretcherStep == ExtricateStep)
            {
                var man = new Entity((ulong)ws.StretcherPacked);
                double now = world.SimulationTime;
                if (ws.ExtricateSince <= 0d) ws.ExtricateSince = (SimInstant)Math.Max(now, 1e-3);
                if (!SeatedInAWreck(world, man, ws.Load.Vehicle, out var wreck)) { ws.StretcherStep = FirstStep(world, man); return NodeStatus.Running; }   // he is out
                if (now - ws.ExtricateSince > ExtricateTimeoutSeconds) return NodeStatus.Failure;
                Gestures.Set(world, self, GestureKind.Treating);
                if (ws.ExtricateAsked == 0 && now - ws.ExtricateSince >= ExtricateSeconds)
                {
                    ws.ExtricateAsked = 1;
                    Gestures.Set(world, self, GestureKind.None);
                    world.Bus.Publish(new Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand { Passenger = man, Vehicle = wreck });   // the wreck's owner applies it, as PutDown's
                }
                return NodeStatus.Running;
            }
            if (ws.StretcherStep == WalkStep) return WalkHim(ref ws, self, world);
            if (ws.StretcherStep == PutDownStep) return CarryNodes.PutDown(ref ws.Down, self, world) == NodeStatus.Running ? NodeStatus.Running : NodeStatus.Failure;   // down: free for the next man
            var step = ws.StretcherStep switch
            {
                1 => CarryNodes.PickUp(ref ws.Take, self, world),
                2 => CarryNodes.LoadCasualty(ref ws.Load, self, world),
                _ => EmbarkNodes.Embark(ref ws.Board, self, world),
            };
            if (step == NodeStatus.Running) return NodeStatus.Running;
            if (step == NodeStatus.Failure) { ws.StretcherStep = 0; return NodeStatus.Failure; }
            return ++ws.StretcherStep > 3 ? NodeStatus.Success : NodeStatus.Running;
        }

        private static void Drop(EntityRepository world, ref MedicalResponseState ws)
        {
            if (ws.Sensor.IsValid && world.IsAlive(ws.Sensor.ChildId)) EqsChildSensor.Destroy(world, ws.Sensor.ChildId);
            ws.Sensor = default;
            if (ws.WaitSensor.IsValid && world.IsAlive(ws.WaitSensor.ChildId)) EqsChildSensor.Destroy(world, ws.WaitSensor.ChildId);   // ⭐ CE-13362
            ws.WaitSensor = default;
        }
    }
}
