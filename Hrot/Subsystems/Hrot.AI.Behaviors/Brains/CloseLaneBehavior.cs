using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Hrot.MuscleCharacter.Animation.Look;
using Fdp.Toolkit.Squad.Command;
using Hrot.AI.Behaviors.Orders;
using Hrot.Map.Common.Components;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13364</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9) — a police GROUP closes ONE LANE round an accident. It writes the closed stretch and whose
    /// turn it is on itself (<see cref="LaneClosure"/>, which the traffic reads), gives the two sides their turns with a pause between so the stretch empties, and — once its
    /// car stands — sends two of its men to the ends to direct the traffic (<c>DirectTraffic</c>). Running until it gets another order; leaving opens the lane.
    /// <para>⭐ Parallel (R-4212): it writes only its own component; its men are ordered through <see cref="CommandOrders"/>.</para>
    /// </summary>
    public static class CloseLaneBehavior
    {
        public const float DefaultShiftM = 3.5f, DefaultTurnSeconds = 20f, DefaultClearSeconds = 8f;
        /// <summary>An officer stands this far to the RIGHT of the closed lane's centre line, clear of the cars (m).</summary>
        public const float KerbM = 2.8f;

        [StructLayout(LayoutKind.Sequential)]
        public struct CloseLaneParams
        {
            public Vector3 From, To;
            public float Shift;
            public SimDuration Turn, Clear;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct CloseLaneState
        {
            public byte Started;
            /// <summary>The phase of the turns: 0 the closed side, 1 pause, 2 the oncoming side, 3 pause.</summary>
            public byte Phase;
            public SimInstant PhaseEnds;
            /// <summary>The men at the two ends (packed; 0 = nobody yet).</summary>
            public long AtFrom, AtTo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public CloseLaneParams Params;
            public CloseLaneState State;
        }

        [BehaviorResolver(BehaviorNames.CloseLane)]
        public static void Resolve(in CloseLaneParamsJsonDto authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Params = new CloseLaneParams
            {
                From = (Vector3)authored.From, To = (Vector3)authored.To, Shift = authored.Shift > 0f ? authored.Shift : DefaultShiftM,
                Turn = authored.TurnSeconds > (SimDuration)0f ? authored.TurnSeconds : (SimDuration)DefaultTurnSeconds,
                Clear = authored.ClearSeconds > (SimDuration)0f ? authored.ClearSeconds : (SimDuration)DefaultClearSeconds,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.CloseLane, Params = typeof(CloseLaneParamsJsonDto), Categories = BehaviorCategory.Commander,
                  Description = "Closes one lane round an accident and waves the two sides past in turn.")]
        [BTreeDefinition(BehaviorNames.CloseLane, Curated = true, Group = "Library/Command", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Close);

        /// <summary>One tick: whose turn it is, then the men at the ends.</summary>
        public static NodeStatus Close(ref CloseLaneParams p, ref CloseLaneState ws, Entity self, EntityRepository world)
        {
            if (!world.IsComponentTypeRegistered<LaneClosure>()) return NodeStatus.Failure;
            var now = (SimInstant)world.SimulationTime;
            if (ws.Started == 0)
            {
                ws.Started = 1;
                ws.PhaseEnds = now + p.Turn;
                Write(world, self, in p, ws.Phase);
            }
            else if (now >= ws.PhaseEnds)
            {
                ws.Phase = (byte)((ws.Phase + 1) % 4);
                ws.PhaseEnds = now + ((ws.Phase & 1) == 0 ? p.Turn : p.Clear);
                Write(world, self, in p, ws.Phase);
            }
            Post(ref p, ref ws, self, world);
            return NodeStatus.Running;
        }

        /// <summary>Whose turn a phase is.</summary>
        public static byte GoOf(byte phase) => phase switch { 0 => LaneClosure.ClosedSide, 2 => LaneClosure.OncomingSide, _ => LaneClosure.Nobody };

        private static void Write(EntityRepository world, Entity self, in CloseLaneParams p, byte phase)
        {
            var closure = new LaneClosure
            {
                From = new WorldPoint(p.From.X, p.From.Y, p.From.Z), To = new WorldPoint(p.To.X, p.To.Y, p.To.Z), Shift = p.Shift, Go = GoOf(phase),
            };
            if (world.HasComponent<LaneClosure>(self)) world.SetComponent(self, closure);
            else world.AddComponent(self, closure);   // added with its final value (the parallel rule)
        }

        /// <summary>A man for each end that has none, once the group's car stands: the driver and his mate get out and walk there.</summary>
        private static void Post(ref CloseLaneParams p, ref CloseLaneState ws, Entity self, EntityRepository world)
        {
            if (Held(world, ws.AtFrom) && Held(world, ws.AtTo)) return;
            var car = SupportCommandBehavior.CarOf(world, self);   // ⭐ CE-13387
            if (car.IsNull || !Stands(world, car)) return;
            var way = Vector2.Normalize(new Vector2(p.To.X - p.From.X, p.To.Y - p.From.Y));
            var kerb = new Vector3(way.Y, -way.X, 0f) * KerbM;
            for (int seat = 0; VehicleRiders.Next(world, car, ref seat, out var man);)
            {
                if ((long)man.PackedValue == ws.AtFrom || (long)man.PackedValue == ws.AtTo) continue;
                bool from = !Held(world, ws.AtFrom);
                if (!from && Held(world, ws.AtTo)) return;
                var end = from ? p.From : p.To;
                var look = end + new Vector3(way.X, way.Y, 0f) * (from ? -30f : 30f);
                CommandOrders.Assign(world, self, man, BehaviorNames.DirectTraffic, JsonSerializer.Serialize(new DirectTrafficParamsJsonDto
                {
                    Post = end + kerb, Look = look, Side = from ? LaneClosure.ClosedSide : LaneClosure.OncomingSide,
                    Group = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(CommandPictureOps.NetIdOf(world, self))),
                }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), newOrder: true);
                if (from) ws.AtFrom = (long)man.PackedValue; else ws.AtTo = (long)man.PackedValue;
            }
        }

        private static bool Held(EntityRepository world, long packed)
            => packed != 0 && CombatLife.IsAlive(world, new Entity((ulong)packed));

        private static bool Stands(EntityRepository world, Entity car)
            => !world.IsComponentTypeRegistered<SimVelocity>() || !world.HasComponent<SimVelocity>(car) || world.GetComponentRO<SimVelocity>(car).Linear.LengthSquared() < 0.04f;

        /// <summary>Another order: the lane is open again (the closure with no shift is none).</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.CloseLaneBehavior.Close")]
        public static void Deactivate_Close(ref CloseLaneParams p, ref CloseLaneState ws, Entity self, EntityRepository world)
        {
            if (world.IsComponentTypeRegistered<LaneClosure>() && world.HasComponent<LaneClosure>(self)) world.SetComponent(self, default(LaneClosure));
            ws = default;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-13364</c> — one officer at an end of a closed lane: out of the car, to his place at the kerb, looking at his side; he waves (<see cref="GestureKind.Waving"/>)
    /// while his side has its turn and holds up a hand (<see cref="GestureKind.Warning"/>) while it waits. ⭐ Whose turn it is he reads from his group's
    /// <see cref="LaneClosure"/> — a declared cross-entity read, served from the tick-start view.
    /// </summary>
    public static class DirectTrafficBehavior
    {
        public const float WalkSpeed = 1.8f, ArriveM = 0.8f;

        [StructLayout(LayoutKind.Sequential)]
        public struct DirectTrafficParams
        {
            public Vector3 Post, Look;
            public Entity Group;
            public byte Side;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DirectTrafficState
        {
            /// <summary>0 in the car · 1 to be sent · 2 walking · 3 at his place.</summary>
            public byte Stage;
            public DisembarkNodeParams Out;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public DirectTrafficParams Params;
            public DirectTrafficState State;
        }

        [BehaviorResolver(BehaviorNames.DirectTraffic)]
        public static void Resolve(in DirectTrafficParamsJsonDto authored, ref Blackboard block, EntityRepository world, Entity self)
        {
            block.Params = new DirectTrafficParams { Post = (Vector3)authored.Post, Look = (Vector3)authored.Look, Side = authored.Side, Group = authored.Group.Ref.Resolve(world) };
            block.State = default;
        }

        [Behavior(BehaviorNames.DirectTraffic, Params = typeof(DirectTrafficParamsJsonDto), Categories = BehaviorCategory.Civilian | BehaviorCategory.Infantry,
                  Description = "Stands at one end of a closed lane and waves its side past when it has its turn.")]
        [BTreeDefinition(BehaviorNames.DirectTraffic, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Direct);

        /// <summary>One tick.</summary>
        public static NodeStatus Direct(ref DirectTrafficParams p, ref DirectTrafficState ws, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            if (ws.Stage == 0)
            {
                if (world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(self))
                {
                    EmbarkNodes.Disembark(ref ws.Out, self, world);   // refused while the car still rolls: asked again
                    return NodeStatus.Running;
                }
                ws.Stage = 1;
            }
            if (ws.Stage == 1) { if (LocomotionMoveTo.Issue(world, self, p.Post, WalkSpeed, ArriveM, MoveGait.Upright /* CE-13472 */)) ws.Stage = 2; return NodeStatus.Running; }
            if (ws.Stage == 2)
            {
                var walk = LocomotionMoveTo.Status(world, self);
                if (walk == NodeStatus.Running) return NodeStatus.Running;
                if (walk == NodeStatus.Failure) { ws.Stage = 1; return NodeStatus.Running; }
                ws.Stage = 3;
            }
            uint run = world.HasComponent<BehaviorState>(self) ? world.GetComponentRO<BehaviorState>(self).InstanceId : 0u;
            LookRequest.AtPoint(world, self, p.Look, behaviorInstance: run);
            OnHisFeet.Stand(world, self);
            byte go = !p.Group.IsNull && world.IsAlive(p.Group) && world.IsComponentTypeRegistered<LaneClosure>() && world.HasComponent<LaneClosure>(p.Group)
                ? world.GetComponentRO<LaneClosure>(p.Group).Go : LaneClosure.Nobody;
            Gestures.Set(world, self, go == p.Side ? GestureKind.Waving : GestureKind.Warning);
            return NodeStatus.Running;
        }

        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.DirectTrafficBehavior.Direct")]
        public static void Deactivate_Direct(ref DirectTrafficParams p, ref DirectTrafficState ws, Entity self, EntityRepository world)
        {
            Gestures.Set(world, self, GestureKind.None);
            if (ws.Stage == 2) LocomotionMoveTo.Stop(world, self);
            ws = default;
        }
    }
}
