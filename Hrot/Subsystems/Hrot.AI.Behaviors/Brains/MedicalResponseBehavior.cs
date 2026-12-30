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
            public PickUpNodeParams Take;
            public LoadCasualtyNodeParams Load;
            public EmbarkNodeParams Board;
            /// <summary>⭐ <c>CE-13355</c> — the crew get out first (§2 <i>"crew out"</i>): his own disembark, while he still sits in a vehicle.</summary>
            public DisembarkNodeParams Out;
            public byte IsOut;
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
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.MedicalResponse, Params = typeof(MedicalResponseParamsJsonDto),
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
                var status = Stretcher(ref ws, self, world);
                if (status == NodeStatus.Success) { ws.Done = 1; return NodeStatus.Success; }   // aboard with him: the run takes them to the hospital
                if (status == NodeStatus.Failure) ws.StretcherPacked = 0;   // ⚠ he could not: he goes on treating
                return NodeStatus.Running;
            }

            // ⭐ the man in hand first: one casualty at a time, to the end
            if (ws.CasualtyPacked != 0)
            {
                var casualty = new Entity((ulong)ws.CasualtyPacked);
                var status = TreatCasualtyNodes.Treat(world, self, casualty, treatFor, ref ws.Treating);
                if (status == NodeStatus.Running) return NodeStatus.Running;
                if (status == NodeStatus.Success && ws.Treated < byte.MaxValue) ws.Treated++;
                if (status == NodeStatus.Success && WantsHim(world, p.Vehicle, casualty)) StartStretcher(ref ws, casualty, p.Vehicle, world);   // ⭐ CE-13355
                ws.CasualtyPacked = 0;          // ⭐ treated, or he is gone: ask again — he is stabilised now, so the answer skips him
                ws.Treating = default;
                Unclaim(world, self);           // ⭐ CE-14042 — my claim dies with my interest in him
                return NodeStatus.Running;
            }

            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0.0;
            if (ws.HasStarted == 0) { ws.Started = (SimInstant)now; ws.HasStarted = 1; }
            if (ws.Asking == 0) { ws.Asking = 1; ws.Since = (SimInstant)now; }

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
                if (ws.EmptyAsks >= EmptyAsksBeforeDone) { ws.Done = 1; return NodeStatus.Success; }
                return NodeStatus.Running;
            }
            ws.EmptyAsks = 0;   // ⭐ somebody is there: the count starts afresh

            // ⭐ the top of the triage: the ask already put him there
            ws.CasualtyPacked = found[0].EntityId;
            ws.Treating = default;
            Claim(world, self, ws.CasualtyPacked, now);   // ⭐⭐ CE-14042 — so a second medic goes to the NEXT man, not to mine
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14042</c> — MARK THE MAN AS MINE, on MYSELF (the <c>CoverClaim</c> pattern), so the triage answer hides him from the
        /// other medics. ⭐ A SELF-write, which the parallel rule allows; ⛔ the casualty is never written here.
        /// ⭐ The claim is re-stamped every time he is re-taken, and <see cref="ClaimSeconds"/> expires it if the medic never arrives.
        /// </summary>
        private static void Claim(EntityRepository world, Entity self, long casualty, double now)
        {
            if (!world.IsComponentTypeRegistered<CasualtyClaim>()) return;
            var claim = new CasualtyClaim { Casualty = casualty, Until = now + ClaimSeconds, Since = now };
            // ⭐ the parallel rule: a component is ADDED with its final value, never added and then written
            if (world.HasComponent<CasualtyClaim>(self)) world.SetComponent(self, claim);
            else world.AddComponent(self, claim);
        }

        /// <summary>⛔ Drops my claim, so the man I am leaving is offered to the next medic at once.</summary>
        private static void Unclaim(EntityRepository world, Entity self)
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

        /// <summary>⭐ <c>CE-13355</c> — he sits in a vehicle's seat (embarked, seated — never a man being carried).</summary>
        private static bool SeatedInAVehicle(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(self)
               && world.GetComponentRO<IsEmbarkedTag>(self).Mode == CarryMode.Seated;

        /// <summary>⭐ <c>CE-13355</c> — his vehicle is still here, carries no casualty yet, and the man is down and in nobody's hands.</summary>
        private static bool WantsHim(EntityRepository world, Entity vehicle, Entity casualty)
            => !vehicle.IsNull && world.IsAlive(vehicle) && world.IsAlive(casualty) && !EmergencyRunBehavior.CarriesCasualty(world, vehicle)
               && (!world.IsComponentTypeRegistered<IsEmbarkedTag>() || !world.HasComponent<IsEmbarkedTag>(casualty) || SeatedInAWreck(world, casualty, vehicle, out _));

        /// <summary>⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §7) — he sits in the seat of ANOTHER vehicle that is no ambulance (a crashed car): the medic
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

        private static void StartStretcher(ref MedicalResponseState ws, Entity casualty, Entity vehicle, EntityRepository world)
        {
            ws.StretcherPacked = (long)casualty.PackedValue;
            ws.StretcherStep = SeatedInAWreck(world, casualty, vehicle, out _) ? ExtricateStep : (byte)1;   // ⭐ CE-13364 — out of his seat first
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
                if (!SeatedInAWreck(world, man, ws.Load.Vehicle, out var wreck)) { ws.StretcherStep = 1; return NodeStatus.Running; }   // he is out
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
        }
    }
}
