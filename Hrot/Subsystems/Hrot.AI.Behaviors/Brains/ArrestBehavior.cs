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
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13375</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, D7–D9) — <c>Arrest</c>: a policeman takes a held man away.
    /// Out of the car → find him → challenge → cuff → search → walk him to the car → seat him in the back → board.
    /// <para>⭐ A man who does not comply is told to (<c>Surrender</c>, as a reaction) and given <see cref="ComplySeconds"/>; then the job fails. Failed or done, he boards his
    /// car again. ⭐ He writes only himself: custody and the seat are events, the challenge is a callout.</para>
    /// </summary>
    public static class ArrestBehavior
    {
        public const float SearchRadiusM = 30f, ChallengeM = 15f, ReachM = 1.6f, WaitForHimM = 6f, ArriveWithHimM = 3f, ComplySeconds = 30f;
        private const float WalkSpeed = 1.4f, CarPointM = 1f, AskEverySeconds = 0.5f;

        public enum Phase : byte { Out = 0, Find = 1, Approach = 2, Restrain = 3, Search = 4, Lead = 5, Seat = 6, Board = 7 }

        [StructLayout(LayoutKind.Sequential)]
        public struct ArrestParams
        {
            public Entity Vehicle, Suspect;
            public Vector3 Scene;
            public byte HasScene;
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
            public uint Seating;
            public DisembarkNodeParams Out;
            public EmbarkNodeParams Board;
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
                s.Phase = (byte)Phase.Find;
                return NodeStatus.Running;
            }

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

            switch (phase)
            {
                case Phase.Approach:
                    if (s.Challenged == 0 && far <= ChallengeM) { Callouts.Say(world, self, UtteranceKind.Challenge, man); s.Challenged = 1; }
                    if (!CustodyRules.Complies(world, man))
                    {
                        if (s.Told == 0 && far <= ChallengeM)
                        {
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
                    return NodeStatus.Running;

                case Phase.Restrain:
                    if (CustodyRules.IsRestrained(world, man)) { s.Phase = (byte)Phase.Search; s.AskedAt = default; return NodeStatus.Running; }
                    if (far > ReachM) { s.Phase = (byte)Phase.Approach; return NodeStatus.Running; }
                    Ask(ref s, world, man, self, CustodyVerb.Restrain, now);
                    return NodeStatus.Running;

                case Phase.Search:
                {
                    bool has = world.HasComponent<Custody>(man);
                    var custody = has ? world.GetComponentRO<Custody>(man) : default;
                    if (custody.Searched != 0) { s.Phase = (byte)Phase.Lead; return NodeStatus.Running; }
                    if (far > ReachM) { Walk(ref s, self, world, him); return NodeStatus.Running; }
                    Halt(ref s, self, world);
                    if (custody.Searching == 0) Ask(ref s, world, man, self, CustodyVerb.Search, now);
                    return NodeStatus.Running;
                }

                case Phase.Lead:
                {
                    if (aboard) { s.Phase = (byte)Phase.Board; return NodeStatus.Running; }
                    var point = Embarkation.BoardingPoint(world, vehicle);
                    if (far > WaitForHimM) { Halt(ref s, self, world); return NodeStatus.Running; }   // he is behind: wait for him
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
                    CarryNodes.HoldLoadingDoors(world, vehicle, self);
                    ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
                    CarryNodes.SeatIn(world, self, ref channel, vehicle, man, Embarkation.BoardingRange(world, vehicle));
                    s.Seating = channel.ActionInstanceId;
                    return NodeStatus.Running;
                }
            }
            return NodeStatus.Running;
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

        private static void Walk(ref ArrestState s, Entity self, EntityRepository world, Vector3 to)
        {
            if (s.Walking != 0 && Vector3.Distance(s.WalkTo, to) <= 1f && LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return;
            if (LocomotionMoveTo.Issue(world, self, to, WalkSpeed, 0.5f, source: MoveSource.Order)) { s.Walking = 1; s.WalkTo = to; }
        }

        private static void Halt(ref ArrestState s, Entity self, EntityRepository world)
        {
            if (s.Walking != 0) LocomotionMoveTo.Stop(world, self);
            s.Walking = 0;
        }

        private static bool IsEmbarked(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(e);

        /// <summary>The man in custody nearest <paramref name="scene"/> within <see cref="SearchRadiusM"/>, or Null. ⭐ Asked once per arrest.</summary>
        private static Entity NearestHeld(EntityRepository world, Entity self, Vector3 scene)
        {
            var found = Entity.Null;
            if (!world.IsComponentTypeRegistered<Custody>()) return found;
            float best = SearchRadiusM * SearchRadiusM;
            foreach (var man in world.Query().With<Custody>().With<SimTransform>().Build())
            {
                if (man == self || !CustodyRules.InCustody(world, man)) continue;
                float d = Vector3.DistanceSquared(world.GetComponentRO<SimTransform>(man).Position.AsVector3, scene);
                if (d <= best) { best = d; found = man; }
            }
            return found;
        }
    }
}
