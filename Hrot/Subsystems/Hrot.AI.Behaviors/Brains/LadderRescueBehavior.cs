using Fbt.Compiler;
using Fbt.Kernel;
using Fbt;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;
using Hrot.MuscleCharacter.Animation.Look;
using Hrot.MuscleCharacter.Animation.Stance;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using System;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13374</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §10) — <c>LadderRescue</c>: one firefighter raises a ladder to a window of the storey a hurt man lies on, climbs
    /// in, and carries him down it. ⭐ Only the RAISING is new (<see cref="Raise"/>); the rest is <c>CarryCasualty</c>'s own nodes, and the way up and down is the navmesh's, which has the ladder's link
    /// as soon as the ladder stands. No window a ladder reaches ⇒ he goes in without one, by the stairs.
    /// </summary>
    public static class LadderRescueBehavior
    {
        /// <summary>The longest ladder he has (m, the catalogue type's; he puts up as much of it as the window needs), how long it takes to put up (s), how long he waits for an answer and for the ladder to stand (s).</summary>
        public const float LadderReachM = 7f, RaiseSeconds = 6f, AnswerSeconds = 6f, StandSeconds = 20f;
        /// <summary>How far out from the wall he works, how near that counts as there, and how near an existing ladder is THIS one (m).</summary>
        public const float WorkOffM = 1.2f, AtFootM = 1.0f, SameLadderM = 1.0f;
        /// <summary>His pace to the wall (m/s).</summary>
        public const float WalkSpeed = 3f;
        /// <summary>The site of his ladder query.</summary>
        public const int LadderSite = 0x13374001;

        /// <summary>⚠ Stored as a byte: ⛔ never renumber.</summary>
        public enum Step : byte { Ask = 0, Walk = 1, Raise = 2, Stand = 3, Done = 4 }

        [StructLayout(LayoutKind.Sequential)]
        public struct RaiseParams { public Entity Casualty; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RaiseState
        {
            /// <summary><see cref="Step"/>.</summary>
            public byte Step;
            /// <summary>1 once the walk of this step was given.</summary>
            public byte Walking;
            public SimInstant Since;
            /// <summary>The ladder's place on the wall line at the ground, and the way into the wall (unit vector).</summary>
            public Vector3 At;
            public Vector2 Into;
            /// <summary>How long the ladder is put up (m).</summary>
            public float Length;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct LadderRescueBlackboard
        {
            public RaiseParams Ladder;
            public RaiseState Raising;
            public PickUpNodeParams Take;
            public CgfNodes.MoveToLocationParams Bring;
            public PutDownNodeParams Leave;
            /// <summary>⭐ <c>CE-13489</c> — first aid where he laid him down (CarryCasualty's own treat step, CE-13328).</summary>
            public TreatCasualtyNodes.TreatParams Aid;
            public TreatCasualtyNodes.TreatState Aiding;
        }

        [BehaviorResolver(BehaviorNames.LadderRescue)]
        public static void Resolve(in LadderRescueParamsJsonDto authored, ref LadderRescueBlackboard block, EntityRepository world, Entity self)
        {
            block = default;
            var him = authored.Casualty.Ref.Resolve(world);
            block.Ladder.Casualty = him;
            block.Take = new PickUpNodeParams { Casualty = him, Mode = Fdp.Toolkit.Behavior.Components.CarryMode.Carried };   // ⭐ on the shoulder: nobody is dragged down a ladder
            block.Bring = new CgfNodes.MoveToLocationParams { X = authored.X, Y = authored.Y, ArrivalRadius = CarryCasualtyBehavior.ArrivalRadius, Speed = CarryNodes.DefaultSpeed };
            block.Aid = new TreatCasualtyNodes.TreatParams { Casualty = him, Seconds = TreatCasualtyNodes.DefaultTreatSeconds };
        }

        [Behavior(BehaviorNames.LadderRescue, Classes = new[] { "Infantry", "SecurityForce" }, Params = typeof(LadderRescueParamsJsonDto), Categories = BehaviorCategory.Civilian,
            Description = "A firefighter raises a ladder to a window of the storey a hurt person lies on, climbs in and carries them down it to a point.")]
        [BTreeDefinition(BehaviorNames.LadderRescue, Curated = true, Group = "Library/Casualties and engineering", ParamsType = typeof(LadderRescueBlackboard))]
        public static BTreeBuilder<LadderRescueBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<LadderRescueBlackboard, BTreeContext>()
                .Sequence(seq => seq
                    .StatefulAction(bb => bb.Ladder, bb => bb.Raising, Raise)
                    .Action(bb => bb.Take, CarryNodes.PickUp)
                    .Action(bb => bb.Bring, CgfNodes.Action_WriteMoveToChannel)
                    .Action(bb => bb.Leave, CarryNodes.PutDown)
                    // ⭐⭐ CE-13489 — OUT FIRST, THEN FIRST AID: the treat step CarryCasualty runs before its lift (CE-13328), here AFTER the carry — nobody kneels in the burning
                    //   room. 📐 lc-showcase-window-rescue: laid down untreated he bled to death at 117 s, before the ambulance could come
                    .StatefulAction(bb => bb.Aid, bb => bb.Aiding, TreatCasualtyNodes.TreatStep));

        /// <summary>
        /// The ladder: which window (the scene's query), to the wall, <see cref="RaiseSeconds"/> of work facing it, then the ladder is asked for and waited for: it is acknowledged only once the bake that
        /// makes it climbable has committed (CE-3723). One already standing there is used. ⛔ Never a failure: with no ladder he goes in by the stairs.
        /// </summary>
        [SharedAiAction]
        public static NodeStatus Raise(ref RaiseParams p, ref RaiseState s, Entity self, EntityRepository world)
        {
            if (s.Step == (byte)Step.Done) return NodeStatus.Success;
            if (p.Casualty.IsNull || !world.IsAlive(p.Casualty) || !world.HasComponent<SimTransform>(p.Casualty) || !world.HasComponent<SimTransform>(self)) return NodeStatus.Success;   // the pick-up says what is wrong
            var now = (SimInstant)(world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d);
            if (s.Since <= 0d) s.Since = (SimInstant)Math.Max((double)now, 1e-3);
            switch ((Step)s.Step)
            {
                case Step.Ask:
                {
                    if (!world.IsComponentTypeRegistered<EqsSensor>() || !world.IsComponentTypeRegistered<EqsCognitiveBuffer>()) return End(ref s);
                    var child = EqsChildSensor.Find(world, self, LadderSite);
                    if (!child.IsNull && world.HasComponent<EqsCognitiveBuffer>(child) && world.GetComponentRO<EqsCognitiveBuffer>(child) is { IsReady: true } answer)
                    {
                        bool found = answer.Count > 0;
                        if (found)
                        {
                            var spot = answer.GetSpanRO()[0];
                            s.At = new Vector3(spot.PositionX, spot.PositionY, spot.PositionZ);
                            s.Into = TrenchSections.DecodeHeading(spot.SignatureToken);
                            s.Length = LadderSpotsGenerator.LengthFor(world.GetComponentRO<SimTransform>(p.Casualty).Position.Z - spot.PositionZ);
                        }
                        EqsChildSensor.Destroy(world, child);
                        return found ? Next(ref s, Step.Walk, now) : End(ref s);
                    }
                    if (now - s.Since > AnswerSeconds)
                    {
                        if (!child.IsNull) EqsChildSensor.Destroy(world, child);
                        return End(ref s);
                    }
                    if (child.IsNull)
                    {
                        var config = new EqsSensor { BlueprintId = FindLadderSpot.BlueprintId, Epoch = 1, PublishPolicy = (byte)EqsPublishPolicy.AlwaysPush, ContextSlot0 = self, SearchRadius = LadderReachM };
                        config.ContextPoint1 = world.GetComponentRO<SimTransform>(p.Casualty).Position;
                        config.ContextPointMask = EqsSensor.Point1Bit;
                        EqsChildSensor.Ensure(world, self, LadderSite, in config);
                    }
                    return NodeStatus.Running;
                }
                case Step.Walk:
                {
                    var stand = s.At - new Vector3(s.Into.X, s.Into.Y, 0f) * WorkOffM;
                    var me = world.GetComponentRO<SimTransform>(self).Position;
                    if (Vector2.Distance(new Vector2(me.X, me.Y), new Vector2(stand.X, stand.Y)) <= AtFootM)
                    {
                        LocomotionMoveTo.Stop(world, self);
                        return Next(ref s, Standing(world, s.At).IsNull ? Step.Raise : Step.Stand, now);
                    }
                    if (s.Walking != 0 && LocomotionMoveTo.Status(world, self) == NodeStatus.Failure) return End(ref s);   // he cannot get to the wall
                    if (s.Walking == 0 || LocomotionMoveTo.Status(world, self) != NodeStatus.Running)
                    {
                        LocomotionMoveTo.Issue(world, self, stand, WalkSpeed, AtFootM * 0.5f, MoveGait.Upright, source: MoveSource.Casualty);
                        s.Walking = 1;
                    }
                    return NodeStatus.Running;
                }
                case Step.Raise:
                    LookRequest.AtPoint(world, self, s.At + new Vector3(s.Into.X, s.Into.Y, 1.5f));
                    StanceRequest.Set(world, self, StanceId.Standing, 0f);
                    if (now - s.Since < RaiseSeconds) return NodeStatus.Running;
                    if (Standing(world, s.At).IsNull) Order(world, self, s.At, s.Into, s.Length);
                    return Next(ref s, Step.Stand, now);
                default:
                    var ladder = Standing(world, s.At);
                    if (!ladder.IsNull && world.GetLifecycleState(ladder) == EntityLifecycle.Active) return End(ref s);
                    return now - s.Since > StandSeconds ? End(ref s) : NodeStatus.Running;
            }
        }

        private static NodeStatus Next(ref RaiseState s, Step step, SimInstant now) { s.Step = (byte)step; s.Since = now; s.Walking = 0; return NodeStatus.Running; }
        private static NodeStatus End(ref RaiseState s) { s.Step = (byte)Step.Done; return NodeStatus.Success; }

        private struct LaddersTag { }

        /// <summary>The ladder standing at <paramref name="at"/>, or Null.</summary>
        public static Entity Standing(EntityRepository world, Vector3 at)
        {
            if (!world.IsComponentTypeRegistered<TkbIdentity>()) return Entity.Null;
            foreach (var e in Fdp.Toolkit.World.PerThreadQuery<LaddersTag>.On(world, static v => v.Query().With<TkbIdentity>().With<SimTransform>().WithLifecycle(EntityLifecycle.All).Build()))
            {
                if (world.GetComponentRO<TkbIdentity>(e).TkbType != (TkbTypeId)TkbEntityTypes.Obstacle_Ladder) continue;
                var t = world.GetComponentRO<SimTransform>(e).Position;
                if (Vector2.Distance(new Vector2(t.X, t.Y), new Vector2(at.X, at.Y)) <= SameLadderM) return e;
            }
            return Entity.Null;
        }

        /// <summary>The ladder is created where it stands, through the one creation path; transient: the incident is saved, never what it raised.</summary>
        private static void Order(EntityRepository world, Entity self, Vector3 at, Vector2 into, float length)
        {
            if (!world.Bus.IsRegisteredManaged<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>()) return;
            var asker = world.IsComponentTypeRegistered<Fdp.Toolkit.Scenario.EntityGuid>() && world.HasComponent<Fdp.Toolkit.Scenario.EntityGuid>(self)
                ? world.GetComponentRO<Fdp.Toolkit.Scenario.EntityGuid>(self).Value : Guid.Empty;
            string key = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"ladder:{at.X:0.0},{at.Y:0.0}");
            var components = new List<object>
            {
                new Fdp.Toolkit.Scenario.EntityGuid(Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(asker, key)), new EntityInfo { Name = "Rescue ladder", ForceId = ForceId.Neutral },
                new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(into.Y, into.X)) },
                new ObstacleShape { Length = 0.5f, Width = 0.6f, Height = length },   // ⭐ its own length: the size reaches every node with the entity
            };
            Objectives.RuleAfterPhase.Run(world, self, w => w.Bus.PublishManaged(new Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest
            {
                RequestId = Guid.NewGuid(),
                OwnerAppInstanceId = Hrot.Core.Network.EntityCreationRouting.DefaultEntityCreationRequestProcessor,
                TkbType = (TkbTypeId)TkbEntityTypes.Obstacle_Ladder,
                InitType = Fdp.Toolkit.Replication.ReliableInitType.None,
                IsTransient = true,
                InitialComponents = components,
            }));
        }
    }
}
