using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Squad.Command;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13375</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, D10) — <c>HoldAndCall</c>: go to the man, and once he has given up, detain
    /// him and phone it in (<see cref="RequestKind.SuspectHeld"/>), ONCE. A man who does not comply is neither detained nor reported. Done when somebody else holds him
    /// or he is free of custody. ⭐ Writes only himself: the detention is a custody event, the call a follow-up.
    /// </summary>
    public static class HoldAndCallBehavior
    {
        public const float ReachM = 1.6f;
        private const float WalkSpeed = 1.6f;
        private const double AskEverySeconds = 0.5;

        [StructLayout(LayoutKind.Sequential)]
        public struct HoldAndCallParams { public Entity Suspect; }

        [StructLayout(LayoutKind.Sequential)]
        public struct HoldAndCallState
        {
            /// <summary>1 once the man was detained by me; 1 once the call went out.</summary>
            public byte Held, Called, Walking;
            public SimInstant AskedAt;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HoldAndCallBlackboard
        {
            public HoldAndCallParams Params;
            public HoldAndCallState State;
        }

        [BehaviorResolver(BehaviorNames.HoldAndCall)]
        public static void Resolve(in HoldAndCallParamsJsonDto authored, ref HoldAndCallBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new HoldAndCallParams { Suspect = authored.Suspect.Ref.Resolve(world) };
            block.State = default;
        }

        [Behavior(BehaviorNames.HoldAndCall, Classes = new[] { "Civilian", "SecurityForce", "Infantry" } /* CE-6558 */, Params = typeof(HoldAndCallParamsJsonDto),
            Categories = BehaviorCategory.Civilian, Description = "Holds a man who has given up and phones it in.")]
        [BTreeDefinition(BehaviorNames.HoldAndCall, Curated = true, Group = "Library/Orders", ParamsType = typeof(HoldAndCallBlackboard))]
        public static BTreeBuilder<HoldAndCallBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<HoldAndCallBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        public static NodeStatus Tick(ref HoldAndCallParams p, ref HoldAndCallState s, Entity self, EntityRepository world)
        {
            var man = p.Suspect;
            if (man.IsNull || !world.IsAlive(man) || !world.HasComponent<SimTransform>(man) || !world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            bool has = world.IsComponentTypeRegistered<Custody>() && world.HasComponent<Custody>(man);
            var custody = has ? world.GetComponentRO<Custody>(man) : default;
            bool held = custody.Detained != 0 || custody.Restrained != 0;
            double now = world.SimulationTime;

            if (s.Held != 0)
            {
                Halt(ref s, self, world);
                if (s.Called == 0)
                {
                    s.Called = 1;   // once, whether or not there is anybody to call
                    EmergencyDispatch.Call(world, self, RequestKind.SuspectHeld, world.GetComponentRO<SimTransform>(man).Position.AsVector3);
                }
                // somebody else holds him now, or he is free: the guard's part is over
                return !held || (!custody.HeldBy.IsNull && custody.HeldBy != self) ? NodeStatus.Success : NodeStatus.Running;
            }

            if (held)
            {
                if (custody.HeldBy != self) return NodeStatus.Success;   // somebody else's prisoner
                s.Held = 1;
                return NodeStatus.Running;
            }

            var at = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
            var him = world.GetComponentRO<SimTransform>(man).Position.AsVector3;
            if (Vector3.Distance(at, him) > ReachM)
            {
                if (s.Walking == 0 || LocomotionMoveTo.Status(world, self) != NodeStatus.Running)
                    s.Walking = LocomotionMoveTo.Issue(world, self, him, WalkSpeed, ReachM * 0.6f, source: MoveSource.Order) ? (byte)1 : (byte)0;
                return NodeStatus.Running;
            }
            Halt(ref s, self, world);
            if (CustodyRules.Complies(world, man) && (s.AskedAt <= 0d || now - s.AskedAt >= AskEverySeconds))
            {
                CustodyRules.Ask(world, man, self, CustodyVerb.Detain);
                s.AskedAt = (SimInstant)Math.Max(now, 1e-6);
            }
            return NodeStatus.Running;
        }

        private static void Halt(ref HoldAndCallState s, Entity self, EntityRepository world)
        {
            if (s.Walking != 0) LocomotionMoveTo.Stop(world, self);
            s.Walking = 0;
        }
    }
}
