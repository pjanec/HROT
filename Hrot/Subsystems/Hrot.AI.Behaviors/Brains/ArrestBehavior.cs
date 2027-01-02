using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13375</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, D7–D9) — <c>Arrest</c>: a policeman takes a held man away.
    /// Out of the car → find him → challenge → cuff → search → walk him to the car → seat him in the back → board.
    /// <para>⭐ A man who does not comply is told to (<c>Surrender</c>, as a reaction) and given <see cref="ComplySeconds"/>; then the job fails. Failed or done, he boards his
    /// car again. ⭐ He writes only himself: custody and the seat are events, the challenge is a callout.</para>
    /// <para>⭐ <c>CE-13381</c> (§12) — a suspect AT LARGE (<c>hunt</c>): he looks for him first, where he was last seen and then round it, runs after him while he sees him, and arrests him as above.</para>
    /// </summary>
    public static class ArrestBehavior
    {
        public const float SearchRadiusM = 30f, ChallengeM = 15f, ReachM = 1.6f, WaitForHimM = 3f, ResumeHimM = 2.2f, ArriveWithHimM = 3f, ComplySeconds = 30f;
        private const float WalkSpeed = 1.4f, CarPointM = 1f, AskEverySeconds = 0.5f;

        public enum Phase : byte { Out = 0, Find = 1, Approach = 2, Restrain = 3, Search = 4, Lead = 5, Seat = 6, Board = 7, Hunt = 8, /* ⭐ CE-13395 */ Collect = 9, /* ⭐ CE-13491 */ TakeOut = 10 }

        /// <summary>⭐ <c>CE-13381</c> — his run (m/s), his jog while he searches, and how long he searches with no sight of the man (s).</summary>
        public const float RunSpeed = 5f, SearchSpeed = 2.5f;
        public const double HuntSeconds = 240.0;
        /// <summary>⭐ <c>CE-13494</c> — from "police!" to the order (s).</summary>
        public const double OrderAfterSeconds = 1.2;
        /// <summary>⭐ The search: six points on a ring this far (m) from where the man was last seen, then six on one twice as far.</summary>
        public const float RingM = 25f;
        public const int RingPoints = 6, Legs = 1 + 2 * RingPoints;

        [StructLayout(LayoutKind.Sequential)]
        public struct ArrestParams
        {
            public Entity Vehicle, Suspect;
            public Vector3 Scene;
            public byte HasScene;
            /// <summary>⭐ <c>CE-13381</c> — the suspect is at large.</summary>
            public byte Hunt;
            /// <summary>⭐ <c>CE-13396</c> — the description he looks by (<see cref="SuspectLook"/>), 0 = none.</summary>
            public uint Look;
            /// <summary>⭐ <c>CE-3945</c> — the call was a ROBBERY of a bag: only somebody's bag proves the man (a weapon alone does not).</summary>
            public byte Bag;
            /// <summary>⭐ <c>CE-13491</c> — the stolen car (Null = none told).</summary>
            public Entity Car;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ArrestState
        {
            public byte Phase;
            public byte Challenged, Told, Failed, Walking;
            public Entity Suspect;
            public Vector3 WalkTo;
            /// <summary>When he was told to comply / when he last asked custody (sim s).</summary>
            public SimInstant ToldAt, AskedAt;
            /// <summary>⭐ <c>CE-13494</c> — when he called "police!", and 1 once he said "you're under arrest".</summary>
            public SimInstant ChallengedAt;
            public byte SaidArrest;
            public uint Seating;
            public DisembarkNodeParams Out;
            public EmbarkNodeParams Board;
            /// <summary>⭐ <c>CE-13381</c> — the hunt: where he last saw the man (the scene until he has), since when he has not, and which leg of the search he is on.</summary>
            public Vector3 LastSeen;
            public SimInstant UnseenSince;
            public byte Leg;
            /// <summary>⭐ <c>CE-13491</c> — the stolen car: since when he goes to it, 1 once he looked into it, and where it stood then.</summary>
            public SimInstant CarSince;
            public byte CarLooked;
            public Vector3 CarAt;
            /// <summary>⭐ <c>CE-13395</c> — the thing on the ground he is picking up, since when, his pick-up action, and how many he has.</summary>
            public Entity Thing;
            public SimInstant ThingSince;
            public uint Picking;
            public byte Things;
            /// <summary>⭐ <c>CE-13396</c> — 1 once he found something on him; the men he has let go.</summary>
            public byte Evidence;
            public Entity Cleared, ClearedBefore;
            /// <summary>⭐ <c>CE-3945</c> — 1 once the search of a lookalike found a weapon but not the bag: he is held for the weapon.</summary>
            public byte Armed;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ArrestBlackboard
        {
            public ArrestParams Params;
            public ArrestState State;
        }

        [BehaviorResolver(BehaviorNames.Arrest)]
        public static void Resolve(in ArrestParamsJsonDto authored, ref ArrestBlackboard block, EntityRepository world, Entity self)
        {
            var scene = authored.Scene.Local;
            block.Params = new ArrestParams
            {
                Vehicle = authored.Vehicle.Ref.Resolve(world),
                Suspect = authored.Suspect.Ref.Resolve(world),
                Scene = scene,
                HasScene = scene == Vector3.Zero ? (byte)0 : (byte)1,
                Hunt = authored.Hunt ? (byte)1 : (byte)0,
                Look = authored.Look,
                Bag = authored.Bag ? (byte)1 : (byte)0,
                Car = authored.Car.Ref.Resolve(world),
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.Arrest, Classes = new[] { "SecurityForce", "Infantry" } /* CE-6558 */, Params = typeof(ArrestParamsJsonDto),
            Categories = BehaviorCategory.Civilian | BehaviorCategory.AllMilitary, Description = "Arrests a held man: cuffs and searches him, walks him to the car and seats him in the back.")]
        [BTreeDefinition(BehaviorNames.Arrest, Curated = true, Group = "Library/Orders", ParamsType = typeof(ArrestBlackboard))]
        public static BTreeBuilder<ArrestBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ArrestBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        /// <summary>One tick of the arrest. Running until he is back aboard: Success with the man in the car, Failure without.</summary>
        public static unsafe NodeStatus Tick(ref ArrestParams p, ref ArrestState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            var vehicle = p.Vehicle;
            bool car = !vehicle.IsNull && world.IsAlive(vehicle) && world.HasComponent<PassengerBuffer>(vehicle) && world.HasComponent<SimTransform>(vehicle);
            if (!car) return NodeStatus.Failure;
            double now = world.SimulationTime;
            Vector3 at = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
            var phase = (Phase)s.Phase;

            if (phase == Phase.Out)
            {
                if (IsEmbarked(world, self))
                {
                    if (EmbarkNodes.Disembark(ref s.Out, self, world) != NodeStatus.Success) return NodeStatus.Running;   // refused while it moves: asked again
                    s.Out = default;
                }
                s.Phase = (byte)(p.Hunt != 0 ? Phase.Hunt : Phase.Find);
                return NodeStatus.Running;
            }

            if (phase == Phase.TakeOut) return TakeOut(ref p, ref s, self, world, at, now);   // ⭐ CE-13491
            if (phase == Phase.Hunt) return Hunt(ref p, ref s, self, world, at, now);

            if (phase == Phase.Find)
            {
                s.Suspect = !p.Suspect.IsNull && world.IsAlive(p.Suspect) ? p.Suspect : NearestHeld(world, self, p.HasScene != 0 ? p.Scene : at);
                if (s.Suspect.IsNull) return GiveUp(ref s, self, world);
                s.Phase = (byte)Phase.Approach;
                return NodeStatus.Running;
            }

            if (phase == Phase.Board)
            {
                s.Board.Vehicle = vehicle;
                var boarded = EmbarkNodes.Embark(ref s.Board, self, world);
                if (boarded == NodeStatus.Running) return NodeStatus.Running;
                return s.Failed != 0 || boarded != NodeStatus.Success ? NodeStatus.Failure : NodeStatus.Success;
            }

            // every phase below needs him
            var man = s.Suspect;
            if (!world.IsAlive(man) || !world.HasComponent<SimTransform>(man)) return GiveUp(ref s, self, world);
            Vector3 him = world.GetComponentRO<SimTransform>(man).Position.AsVector3;
            float far = Vector3.Distance(at, him);
            bool aboard = IsEmbarked(world, man) && world.GetComponentRO<IsEmbarkedTag>(man).VehicleEntity == vehicle;

            if (far <= ReachM && HoldsABag(world, man)) s.Evidence = 1;   // ⭐ CE-13396 — in plain sight, before his hands are tied
            switch (phase)
            {
                case Phase.Approach when p.Hunt != 0 && !CustodyRules.Complies(world, man) && far > ChallengeM:   // ⭐ CE-13381 — he got away again
                    s.Phase = (byte)Phase.Hunt; s.Told = 0; s.Challenged = 0; s.UnseenSince = default;
                    return NodeStatus.Running;

                case Phase.Approach when BoardingDoors.On(world, man, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle):   // ⭐ CE-13416 — he is stepping out of a car: nobody is cuffed in a doorway
                    Halt(ref s, self, world);
                    return NodeStatus.Running;

                case Phase.Approach:
                    // ⭐⭐ CE-13494 — "Police!"; a moment later what the man is to do ("drop it" to one with a weapon in his hand, else "hands up"), and only then does he have to answer
                    if (s.Challenged == 0 && far <= ChallengeM)
                    {
                        bool holds = Armament.LethalInHand(world, man);
                        Callouts.Tell(world, self, holds ? UtteranceKind.CmdDropIt : UtteranceKind.Challenge, man);
                        s.Challenged = 1; s.ChallengedAt = (SimInstant)now;
                    }
                    if (!CustodyRules.Complies(world, man) && !Effects.IsKnockedDown(world, man))   // ⭐ CE-13491 — taken out of the car and held down, he is cuffed as he is
                    {
                        if (s.Told == 0 && far <= ChallengeM && now - s.ChallengedAt >= OrderAfterSeconds)
                        {
                            Callouts.Tell(world, self, Armament.LethalInHand(world, man) ? UtteranceKind.CmdDropIt : UtteranceKind.CmdHandsUp, man);
                            s.Told = 1; s.ToldAt = (SimInstant)now;
                            world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
                            {
                                Entity = man, IntentId = BehaviorNames.Surrender, JsonParams = "{}", Origin = BehaviorOrigin.Reaction,
                            });
                        }
                        if (s.Told != 0 && now - s.ToldAt >= ComplySeconds) return GiveUp(ref s, self, world);
                        if (far > ChallengeM * 0.5f) Walk(ref s, self, world, him); else Halt(ref s, self, world);   // he keeps his distance from a man not complying
                        return NodeStatus.Running;
                    }
                    if (far > ReachM) { Walk(ref s, self, world, him); return NodeStatus.Running; }
                    Halt(ref s, self, world);
                    s.Phase = (byte)Phase.Restrain;
                    s.LastSeen = him;   // ⭐ CE-13395 — what he let go of lies HERE: 📐 s6-gunman-drops-his-pistol, a searched man is nudged 4 m on before the search is over
                    return NodeStatus.Running;

                case Phase.Restrain:
                    // ⭐ CE-13479 — cuffed already (left there by another officer): he takes HIM over too, else the man follows nobody. 📐 lc-showcase-noticing: the officer waited for him by the car for ever.
                    //   ⚠ Who holds him is known only where his custody is applied.
                    if (CustodyRules.IsRestrained(world, man) && (world.GetComponentRO<Custody>(man).HeldBy == self || !CustodyRules.Owns(world, man))) { s.Phase = (byte)Phase.Search; s.AskedAt = default; return NodeStatus.Running; }
                    if (far > ReachM) { s.Phase = (byte)Phase.Approach; return NodeStatus.Running; }
                    if (s.SaidArrest == 0) { s.SaidArrest = 1; Callouts.Tell(world, self, UtteranceKind.UnderArrest, man); }   // ⭐ CE-13494
                    Ask(ref s, world, man, self, CustodyVerb.Restrain, now);
                    return NodeStatus.Running;

                case Phase.Search:
                {
                    bool has = world.HasComponent<Custody>(man);
                    var custody = has ? world.GetComponentRO<Custody>(man) : default;
                    // ⭐ CE-13396 — stopped by a description alone: what he has on him decides. (Asked while he searches him: the search itself puts the weapons on the ground.)
                    //   ⭐⭐ CE-3945 (Everyday Calls §18.4) — a ROBBERY's proof is the stolen thing: on a robbery hunt only somebody's bag proves him; a lookalike
                    //   with a weapon but not the bag is HELD for the weapon (he stays cuffed, a second car is asked for him) and the hunt for the man with the bag goes on.
                    if (custody.Searching != 0)
                    {
                        if (p.Bag == 0) { if (HidesAWeapon(world, man)) s.Evidence = 1; }
                        else if (HasSomebodysBag(world, man)) s.Evidence = 1;
                        else if (CarriesAWeapon(world, man)) s.Armed = 1;
                    }
                    if (custody.Searched != 0 && s.Evidence == 0 && !(p.Bag != 0 ? BagNear(world, self, s.LastSeen) : Evidence(world, self, s.LastSeen)).IsNull) s.Evidence = 1;   // ⭐ CE-13395 — or what he let go of when he gave up
                    if (custody.Searched != 0 && p.Look != 0 && s.Evidence == 0)
                    {
                        if (s.Armed != 0)
                        {
                            EmergencyDispatch.Call(world, self, Fdp.Toolkit.Squad.Command.RequestKind.SuspectHeld, world.GetComponentRO<SimTransform>(man).Position.AsVector3);   // ⭐ CE-3945 — held for the weapon
                            CustodyRules.Ask(world, man, self, CustodyVerb.LeaveHeld);   // ⭐ CE-13479 — he waits HERE: 📐 lc-showcase-noticing, he walked after the hunting officer, 60 m off and back
                        }
                        else CustodyRules.Ask(world, man, self, CustodyVerb.ReleaseCustody);
                        s.Armed = 0;
                        s.ClearedBefore = s.Cleared; s.Cleared = man; s.Suspect = Entity.Null;
                        s.Told = 0; s.Challenged = 0; s.SaidArrest = 0; s.AskedAt = default; s.UnseenSince = (SimInstant)Math.Max(now, 1e-6);   // and goes on where he was looking
                        s.Phase = (byte)Phase.Hunt;
                        return NodeStatus.Running;
                    }
                    if (custody.Searched != 0) { s.Phase = (byte)Phase.Collect; return NodeStatus.Running; }
                    if (far > ReachM) { Walk(ref s, self, world, him); return NodeStatus.Running; }
                    Halt(ref s, self, world);
                    if (custody.Searching == 0) Ask(ref s, world, man, self, CustodyVerb.Search, now);
                    return NodeStatus.Running;
                }

                case Phase.Collect:
                    if (!Collect(ref s, self, world, at, now)) s.Phase = (byte)Phase.Lead;
                    return NodeStatus.Running;

                case Phase.Lead:
                {
                    if (aboard) { s.Phase = (byte)Phase.Board; return NodeStatus.Running; }
                    var point = BoardingDoors.PointFor(world, man, vehicle);   // ⭐ CE-13409 — the PRISONER's door: the back one
                    // ⭐ CE-13375 — an escort walks at his prisoner's pace and waits when he lags (the second bound: not stop-and-go on the same metre)
                    if (far > (s.Walking != 0 ? WaitForHimM : ResumeHimM)) { Halt(ref s, self, world); return NodeStatus.Running; }
                    if (Vector3.Distance(at, point) > CarPointM) { Walk(ref s, self, world, point); return NodeStatus.Running; }
                    Halt(ref s, self, world);
                    if (far <= ArriveWithHimM) s.Phase = (byte)Phase.Seat;
                    return NodeStatus.Running;
                }

                case Phase.Seat:
                {
                    if (aboard)
                    {
                        if (s.Seating != 0 && EmbarkNodes.OwnsInteraction(world, self, s.Seating, BehaviorConstants.ActionIdEmbark)) EmbarkNodes.Release(world, self);
                        s.Seating = 0;
                        s.Phase = (byte)Phase.Board;
                        return NodeStatus.Running;
                    }
                    if (!world.HasComponent<InteractionChannel>(self)) return GiveUp(ref s, self, world);
                    if (s.Seating != 0 && EmbarkNodes.OwnsInteraction(world, self, s.Seating, BehaviorConstants.ActionIdEmbark))
                    {
                        if (world.GetComponentRO<InteractionChannel>(self).Status == NodeStatus.Running) return NodeStatus.Running;
                        bool refused = world.GetComponentRO<InteractionChannel>(self).Status != NodeStatus.Success;
                        EmbarkNodes.Release(world, self);
                        s.Seating = 0;
                        if (refused) s.Phase = (byte)Phase.Lead;   // out of reach, or the car is full: he brings him up again
                        return NodeStatus.Running;
                    }
                    CarryNodes.HoldLoadingDoors(world, vehicle, self, Embarkation.SeatFor(world, man, vehicle, SeatRole.Passenger));   // ⭐ CE-13418 — HIS door only; it shuts once he sits
                    ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
                    CarryNodes.SeatIn(world, self, ref channel, vehicle, man, Embarkation.BoardingRange(world, vehicle));
                    s.Seating = channel.ActionInstanceId;
                    return NodeStatus.Running;
                }
            }
            return NodeStatus.Running;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13381</c> — the suspect is at large: while he SEES him (his own eyes) he runs at him, and near enough the arrest begins; out of sight, he goes to where he last saw him, then round it, ring by ring, until
        /// <see cref="HuntSeconds"/> are up or every point is looked at. A suspect nobody could name is the first man with a weapon he sees.
        /// </summary>
        private static NodeStatus Hunt(ref ArrestParams p, ref ArrestState s, Entity self, EntityRepository world, Vector3 at, double now)
        {
            if (s.UnseenSince == default)
            {
                if (s.Suspect.IsNull) { s.Suspect = p.Suspect; s.LastSeen = p.HasScene != 0 ? p.Scene : at; }
                s.UnseenSince = (SimInstant)Math.Max(now, 1e-6);
                s.Leg = 0;
            }
            var man = s.Suspect;
            if (!man.IsNull && (!world.IsAlive(man) || CustodyRules.InCustody(world, man))) return GiveUp(ref s, self, world);   // gone, or somebody else has him
            if (Sees(world, self, in p, in s, ref man, out var him))
            {
                s.Suspect = man; s.LastSeen = him; s.UnseenSince = (SimInstant)Math.Max(now, 1e-6); s.Leg = 0;
                if (Vector3.Distance(at, him) <= ChallengeM) { Halt(ref s, self, world); s.Phase = (byte)Phase.Approach; return NodeStatus.Running; }
                Walk(ref s, self, world, him, RunSpeed);
                return NodeStatus.Running;
            }
            if (now - s.UnseenSince > HuntSeconds) return GiveUp(ref s, self, world);
            if (LooksInTheCar(ref p, ref s, self, world, at, now)) return NodeStatus.Running;   // ⭐ CE-13491
            var to = SearchPoint(s.LastSeen, s.Leg);
            if (s.Walking != 0 && Vector3.Distance(s.WalkTo, to) <= 1f && LocomotionMoveTo.Status(world, self) != NodeStatus.Running)   // there, or no way there: the next
            {
                s.Walking = 0;
                if (++s.Leg >= Legs) return GiveUp(ref s, self, world);
                to = SearchPoint(s.LastSeen, s.Leg);
            }
            Walk(ref s, self, world, to, s.Leg == 0 ? RunSpeed : SearchSpeed);
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-13491</c> — a stolen car standing within this of him he goes to (m); he looks in from this near its driver's door (m); he walks to it at most this long (s); a man told to get out
        /// has this long (s) before he is taken out.</summary>
        public const float CarWithinM = 150f, LookInM = 1.5f;
        public const double ToTheCarSeconds = 90.0, GetOutSeconds = 6.0;

        /// <summary>⭐⭐ <c>CE-13491</c> (the user, live: <i>"police officer searching the place wont find him, going around the area, while the stolen car with the thief is standing on the street"</i>) —
        /// THE STOLEN CAR IS THE FIRST PLACE HE LOOKS, once for every place it stands at. Somebody in it ⇒ he is told to get out (<see cref="TakeOut"/>). Empty ⇒ the search goes on round the car.
        /// False = nothing to look into: none told, far off, or it drives.</summary>
        private static bool LooksInTheCar(ref ArrestParams p, ref ArrestState s, Entity self, EntityRepository world, Vector3 at, double now)
        {
            var car = p.Car;
            if (car.IsNull || !world.IsAlive(car) || !world.HasComponent<SimTransform>(car) || !Carjacking.Stands(world, car)) { s.CarSince = default; return false; }
            var stands = world.GetComponentRO<SimTransform>(car).Position.AsVector3;
            if (Vector3.Distance(at, stands) > CarWithinM || s.CarLooked != 0 && Vector3.Distance(stands, s.CarAt) < 5f) return false;
            if (s.CarSince == default) s.CarSince = (SimInstant)Math.Max(now, 1e-6);
            if (!Carjacking.TryDoor(world, car, out var door)) door = stands;
            bool gaveUp = now - s.CarSince > ToTheCarSeconds;
            if (!gaveUp && new Vector2(at.X - door.X, at.Y - door.Y).Length() > LookInM) { Walk(ref s, self, world, door, RunSpeed); return true; }
            Halt(ref s, self, world);
            s.CarSince = default;
            var man = gaveUp ? Entity.Null : Carjacking.DriverOf(world, car);
            if (man.IsNull)
            {
                s.CarLooked = 1; s.CarAt = stands;
                if (!gaveUp) { s.LastSeen = stands; s.Leg = 1; }   // he left it here: round it
                return true;
            }
            s.Suspect = man; s.Evidence = 1;   // ⭐ he sits in the stolen car: that is the proof
            s.ToldAt = (SimInstant)now;
            Callouts.Tell(world, self, UtteranceKind.CmdComeOut, man);
            world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
            {
                Entity = man, IntentId = BehaviorNames.ComplyAtCheckpoint, JsonParams = "{}", Origin = BehaviorOrigin.Reaction,
            });
            s.Phase = (byte)Phase.TakeOut;
            return true;
        }

        /// <summary>⭐ <c>CE-13491</c> — "out, hands up" (the checkpoint's step). He gets out ⇒ the arrest as ever. He stays in his seat — a player, a man who will not — ⇒ he is taken out and held down
        /// (<see cref="Carjacking.PullOut"/>). It drives off ⇒ the hunt goes on.</summary>
        private static NodeStatus TakeOut(ref ArrestParams p, ref ArrestState s, Entity self, EntityRepository world, Vector3 at, double now)
        {
            var man = s.Suspect;
            if (!world.IsAlive(man)) return GiveUp(ref s, self, world);
            if (!IsEmbarked(world, man))
            {
                if (!BoardingDoors.On(world, man, Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle)) s.Phase = (byte)Phase.Approach;
                return NodeStatus.Running;
            }
            if (!world.IsAlive(p.Car) || !Carjacking.Stands(world, p.Car)) { s.Phase = (byte)Phase.Hunt; s.UnseenSince = default; s.CarLooked = 0; return NodeStatus.Running; }
            if (now - s.ToldAt < GetOutSeconds)   // ⭐ CE-13416 — he makes room at the door meanwhile
            {
                var room = TrafficStopTalkBehavior.StepBack(world, p.Car, default);
                if (now >= (double)s.ToldAt && new Vector2(at.X - room.X, at.Y - room.Y).Length() > 0.6f) Walk(ref s, self, world, room); else Halt(ref s, self, world);
                return NodeStatus.Running;
            }
            if (Carjacking.PullOut(world, self, p.Car, police: true)) { Callouts.Tell(world, self, UtteranceKind.CmdDown, man); s.ToldAt = (SimInstant)(now + 10.0); return NodeStatus.Running; }   // on his way out; asked again should it fail
            if (Carjacking.TryDoor(world, p.Car, out var door) && new Vector2(at.X - door.X, at.Y - door.Y).Length() > LookInM) Walk(ref s, self, world, door);
            return NodeStatus.Running;
        }

        /// <summary>The <paramref name="leg"/>-th place he looks: where the man was last seen, then the rings round it.</summary>
        public static Vector3 SearchPoint(Vector3 lastSeen, int leg)
        {
            if (leg <= 0) return lastSeen;
            int ring = (leg - 1) / RingPoints + 1, k = (leg - 1) % RingPoints;
            float a = (ring == 1 ? k : k + 0.5f) * 2f * MathF.PI / RingPoints;
            return lastSeen + new Vector3(MathF.Cos(a), MathF.Sin(a), 0f) * (RingM * ring);
        }

        /// <summary>⭐ <c>CE-13396</c> — a man with a bag in his hand: hers.</summary>
        private static bool HoldsABag(EntityRepository world, Entity man)
            => world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponPosture>() && world.HasComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>(man)
                && world.GetComponentRO<Fdp.Toolkit.Combat.Components.WeaponPosture>(man).HeldItem == Fdp.Toolkit.Combat.Components.HeldItemKind.Bag;

        /// <summary>⭐ <c>CE-13396</c> — what the search turns up: a weapon on him.</summary>
        private static bool HidesAWeapon(EntityRepository world, Entity man) => HasSomebodysBag(world, man) || CarriesAWeapon(world, man);

        /// <summary>⭐ <c>CE-3945</c> — he holds a bag that is not his (the robbery's proof; also what the HQ asks of the robber it describes).</summary>
        internal static bool HasSomebodysBag(EntityRepository world, Entity man) => HeldItems.Of(world, man) == HeldItemKind.Bag && Bags.OwnerOf(world, man) != man;

        private static bool CarriesAWeapon(EntityRepository world, Entity man)
        {
            for (int i = 0; i < PassengerBuffer.Capacity; i++) if (!StationWeaponBehavior.WeaponIn(world, man, i).IsNull) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-3945</c> — a robbery's evidence on the ground: a bag lying within <see cref="EvidenceM"/> of <paramref name="place"/> (⛔ not a weapon: a searched lookalike's own lies there too).</summary>
        private static Entity BagNear(EntityRepository world, Entity self, Vector3 place) => Bags.CanHold(world, self) ? Bags.Nearest(world, place, EvidenceM) : Entity.Null;

        /// <summary>Does he see <paramref name="man"/> now — or, while he does not know who it is: a man who looks as the caller said (⭐ <c>CE-13396</c>), and with no description any man whose weapon would frighten
        /// people (who is then <paramref name="man"/>)?</summary>
        private static unsafe bool Sees(EntityRepository world, Entity self, in ArrestParams p, in ArrestState s, ref Entity man, out Vector3 at)
        {
            at = default;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>() || !world.HasComponent<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>(self)) return false;
            ref readonly var tracks = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.ActiveSensorTracks>(self);
            for (int i = 0; i < tracks.Count; i++)
            {
                if ((tracks.Modalities[i] & (byte)Fdp.Toolkit.Perception.Components.SensorModality.Visual) == 0) continue;
                var seen = new Entity((ulong)tracks.EntityIds[i]);
                if (!world.IsAlive(seen) || !world.HasComponent<SimTransform>(seen)) continue;
                if (!man.IsNull ? seen != man : seen == s.Cleared || seen == s.ClearedBefore || WeaponInView.LevelOf(world, self, seen, 0f, out _) <= 0f && (p.Look == 0 || SuspectLook.Of(world, seen) != p.Look)) continue;
                man = seen;
                at = world.GetComponentRO<SimTransform>(seen).Position.AsVector3;
                return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13395</c> (📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.14c DP-6) — what lies near the searched man is evidence: a bag, a weapon he dropped or the search found. He picks it up, one after another,
        /// and puts a weapon out of his hands. False when nothing is left (or a thing will not come): on with the man.
        /// </summary>
        private static bool Collect(ref ArrestState s, Entity self, EntityRepository world, Vector3 at, double now)
        {
            if (!s.Thing.IsNull && Has(world, self, s.Thing, s.Picking == uint.MaxValue))
            {
                if (s.Picking != uint.MaxValue)   // a weapon: into his pocket
                {
                    if (EmbarkNodes.OwnsInteraction(world, self, s.Picking, BehaviorConstants.ActionIdPickUp)) EmbarkNodes.Release(world, self);
                    int pocket = CarryStations.Hidden(world, self);
                    if (pocket >= 0) CarryStations.Ask(world, self, s.Thing, pocket);
                }
                s.Thing = Entity.Null; s.Picking = 0; s.Things++;
            }
            if (s.Thing.IsNull)
            {
                Halt(ref s, self, world);
                if (s.Things >= MaxThings) return false;
                s.Thing = Evidence(world, self, s.LastSeen);
                if (s.Thing.IsNull) return false;
                s.ThingSince = (SimInstant)Math.Max(now, 1e-6);
            }
            if (now - s.ThingSince > ThingSeconds || (s.Picking == 0 && !world.IsAlive(s.Thing)))   // it will not come, or somebody else has it
            {
                if (s.Picking != 0 && s.Picking != uint.MaxValue && EmbarkNodes.OwnsInteraction(world, self, s.Picking, BehaviorConstants.ActionIdPickUp)) EmbarkNodes.Release(world, self);
                Halt(ref s, self, world);
                s.Thing = Entity.Null; s.Picking = 0;
                return false;
            }
            if (s.Picking != 0) return true;   // asked: the answer comes
            var there = world.GetComponentRO<SimTransform>(s.Thing).Position.AsVector3;
            if (Vector3.Distance(at, there) > TakeM) { Walk(ref s, self, world, there); return true; }
            Halt(ref s, self, world);
            if (Items.IsMountable(world, s.Thing))
            {
                if (!world.HasComponent<InteractionChannel>(self)) return false;
                ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
                CarryNodes.Take(world, self, ref channel, s.Thing);
                s.Picking = channel.ActionInstanceId;
            }
            else if (RoundPickUp.Ask(world, self, s.Thing)) s.Picking = uint.MaxValue;
            return true;
        }

        /// <summary>⭐ <c>CE-13395</c> — how near the place he was cuffed a thing is his (m), how near he stands to pick it up (m), how long he tries for one (s), how many he takes.</summary>
        public const float EvidenceM = 5f, TakeM = 1.2f;
        private const double ThingSeconds = 12.0;
        private const int MaxThings = 3;

        private static bool Has(EntityRepository world, Entity self, Entity thing, bool bag)
            => bag ? HeldItems.Of(world, self) == HeldItemKind.Bag
                   : world.IsAlive(thing) && IsEmbarked(world, thing) && world.GetComponentRO<IsEmbarkedTag>(thing).VehicleEntity == self;

        /// <summary>The nearest thing lying within <see cref="EvidenceM"/> of <paramref name="place"/> that he has a hand for: a bag, else a weapon nobody carries.</summary>
        private static Entity Evidence(EntityRepository world, Entity self, Vector3 place)
        {
            var bag = Bags.CanHold(world, self) ? Bags.Nearest(world, place, EvidenceM) : Entity.Null;
            if (!bag.IsNull) return bag;
            var found = Entity.Null;
            if (!world.IsComponentTypeRegistered<Mountable>() || !Embarkation.IsPersonCarrier(world, self)) return found;
            float best = EvidenceM * EvidenceM;
            foreach (var thing in world.Query().With<Mountable>().With<SimTransform>().Build())
            {
                if (IsEmbarked(world, thing) || !WeaponSystems.IsWeaponSystem(world, thing)
                    || world.GetComponentRO<Mountable>(thing).Portable == (byte)Fdp.Toolkit.Tkb.Domain.WeaponPortability.Static) continue;
                float d = Vector3.DistanceSquared(world.GetComponentRO<SimTransform>(thing).Position.AsVector3, place);
                if (d > best || Embarkation.CanEmbark(world, thing, self, SeatRole.Passenger, CarryMode.Carried) != EmbarkResult.Applied) continue;
                best = d;
                found = thing;
            }
            return found;
        }

        /// <summary>The job cannot be done: back to the car, and it ends in Failure.</summary>
        private static NodeStatus GiveUp(ref ArrestState s, Entity self, EntityRepository world)
        {
            Halt(ref s, self, world);
            s.Failed = 1;
            s.Phase = (byte)Phase.Board;
            return NodeStatus.Running;
        }

        private static void Ask(ref ArrestState s, EntityRepository world, Entity man, Entity self, CustodyVerb verb, double now)
        {
            if (s.AskedAt > 0d && now - s.AskedAt < AskEverySeconds) return;
            CustodyRules.Ask(world, man, self, verb);
            s.AskedAt = (SimInstant)Math.Max(now, 1e-6);
        }

        /// <summary>⭐ <c>CE-13375</c> — escorting, he walks upright too: a tactical move under alarm is re-paced to a rush (📐 4 m/s asked), which no cuffed man keeps up with.
        /// ⭐ <c>CE-13381</c> — hunting, he runs UPRIGHT: 📐 s6-street-robbery, a policeman who sees a gunman goes crouched by default, at 1.5 m/s, and nobody was ever caught at that.</summary>
        /// <remarks>⭐ <c>CE-13472</c> — and every other step of an arrest too: he walks up to a man who gives himself up on his feet.</remarks>
        private static void Walk(ref ArrestState s, Entity self, EntityRepository world, Vector3 to, float speed = WalkSpeed)
        {
            if (s.Walking != 0 && Vector3.Distance(s.WalkTo, to) <= 1f && LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return;
            if (LocomotionMoveTo.Issue(world, self, to, speed, 0.5f, MoveGait.Upright, source: MoveSource.Order)) { s.Walking = 1; s.WalkTo = to; }
        }

        private static void Halt(ref ArrestState s, Entity self, EntityRepository world)
        {
            if (s.Walking != 0) LocomotionMoveTo.Stop(world, self);
            s.Walking = 0;
        }

        private static bool IsEmbarked(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(e);

        /// <summary>⭐ <c>CE-13479</c> — cuffed and in another living officer's hands: that one's prisoner. 📐 lc-showcase-noticing: the second car's officer took the robber out of the first one's
        /// hands, and the man he was sent for stayed on the pavement. ⚠ A man only DETAINED by a guard (<c>HoldAndCall</c>) is there to be taken.</summary>
        private static bool LedByAnother(EntityRepository world, Entity man, Entity self)
        {
            ref readonly var c = ref world.GetComponentRO<Custody>(man);
            return c.Restrained != 0 && !c.HeldBy.IsNull && c.HeldBy != self && world.IsAlive(c.HeldBy);
        }

        /// <summary>The man in custody nearest <paramref name="scene"/> within <see cref="SearchRadiusM"/>, or Null. ⭐ Asked once per arrest.</summary>
        private static Entity NearestHeld(EntityRepository world, Entity self, Vector3 scene)
        {
            var found = Entity.Null;
            if (!world.IsComponentTypeRegistered<Custody>()) return found;
            float best = SearchRadiusM * SearchRadiusM;
            foreach (var man in world.Query().With<Custody>().With<SimTransform>().Build())
            {
                if (man == self || !CustodyRules.InCustody(world, man)) continue;
                if (IsEmbarked(world, man) || LedByAnother(world, man, self)) continue;
                float d = Vector3.DistanceSquared(world.GetComponentRO<SimTransform>(man).Position.AsVector3, scene);
                if (d <= best) { best = d; found = man; }
            }
            return found;
        }
    }
}
