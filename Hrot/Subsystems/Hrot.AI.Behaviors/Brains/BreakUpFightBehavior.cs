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
using Fdp.Toolkit.Combat;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13378</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §13) — <c>BreakUpFight</c>: the officer gets out, walks up to the fight, tells them to stop
    /// (<see cref="UtteranceKind.Warning"/>, twice), and arrests the man whose fists are still up (<see cref="ArrestBehavior"/>). Everybody stopped, or nobody there ⇒ back to the car.
    /// <para>⭐ He knows a fight by what anybody sees: raised fists. ⭐ He writes only himself.</para>
    /// </summary>
    public static class BreakUpFightBehavior
    {
        public const float StandOffM = 4f, LookM = 20f, WarnSeconds = 5f, NobodySeconds = 6f, SettleSeconds = 5f, ShoutSeconds = 3f;
        private const float WalkSpeed = 1.8f;

        public enum Phase : byte { Out = 0, WalkUp = 1, Warned = 2, Settle = 3, Arrest = 4, Board = 5 }

        [StructLayout(LayoutKind.Sequential)]
        public struct BreakUpFightParams { public Entity Vehicle; public Vector3 Scene; }

        [StructLayout(LayoutKind.Sequential)]
        public struct BreakUpFightState
        {
            public byte Phase, Warnings, Walking;
            public SimInstant Since;
            public Vector3 WalkTo;
            public DisembarkNodeParams Out;
            public EmbarkNodeParams Board;
            public Entity Suspect;
            public ArrestBehavior.ArrestState Arrest;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BreakUpFightBlackboard { public BreakUpFightParams Params; public BreakUpFightState State; }

        [BehaviorResolver(BehaviorNames.BreakUpFight)]
        public static void Resolve(in BreakUpFightParamsJsonDto authored, ref BreakUpFightBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new BreakUpFightParams { Vehicle = authored.Vehicle.Ref.Resolve(world), Scene = authored.Scene.Local };
            block.State = default;
        }

        [Behavior(BehaviorNames.BreakUpFight, Classes = new[] { "SecurityForce", "Infantry" } /* CE-6558 */, Params = typeof(BreakUpFightParamsJsonDto),
            Categories = BehaviorCategory.Civilian | BehaviorCategory.AllMilitary, Description = "Breaks up a fight: tells them to stop and arrests the one who keeps on.")]
        [BTreeDefinition(BehaviorNames.BreakUpFight, Curated = true, Group = "Library/Orders", ParamsType = typeof(BreakUpFightBlackboard))]
        public static BTreeBuilder<BreakUpFightBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<BreakUpFightBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        public static NodeStatus Tick(ref BreakUpFightParams p, ref BreakUpFightState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            var car = p.Vehicle;
            if (car.IsNull || !world.IsAlive(car) || !world.HasComponent<PassengerBuffer>(car) || !world.HasComponent<SimTransform>(car)) return NodeStatus.Failure;
            double now = world.SimulationTime;
            switch ((Phase)s.Phase)
            {
                case Phase.Out:
                    if (world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(self)
                        && EmbarkNodes.Disembark(ref s.Out, self, world) != NodeStatus.Success) return NodeStatus.Running;   // refused while it moves: asked again
                    s.Out = default;
                    Go(ref s, Phase.WalkUp, now);
                    return NodeStatus.Running;

                case Phase.WalkUp:
                {
                    var man = Fighter(world, self, p.Scene, LookM);
                    var to = man.IsNull ? p.Scene : world.GetComponentRO<SimTransform>(man).Position.AsVector3;
                    if (!man.IsNull) s.Since = (SimInstant)Math.Max(now, 1e-6);
                    if (Flat(world.GetComponentRO<SimTransform>(self).Position.AsVector3, to) > StandOffM)
                    {
                        Walk(ref s, self, world, to);
                        if (man.IsNull && now - (double)s.Since > NobodySeconds * 4) return Done(ref s, self, world, now);
                        return NodeStatus.Running;
                    }
                    Halt(ref s, self, world);
                    if (man.IsNull) return now - (double)s.Since > NobodySeconds ? Done(ref s, self, world, now) : NodeStatus.Running;
                    Warn(ref s, self, world, man, now);
                    return NodeStatus.Running;
                }

                case Phase.Warned:
                {
                    if (now - (double)s.Since < WarnSeconds) return NodeStatus.Running;
                    if (Gestures.Of(world, self) == GestureKind.Warning) Gestures.Set(world, self, GestureKind.None);
                    var man = Fighter(world, self, world.GetComponentRO<SimTransform>(self).Position.AsVector3, LookM);
                    if (man.IsNull) { Go(ref s, Phase.Settle, now); return NodeStatus.Running; }
                    if (s.Warnings < 2) { Warn(ref s, self, world, man, now); return NodeStatus.Running; }
                    s.Suspect = man;
                    s.Arrest = default;
                    Go(ref s, Phase.Arrest, now);
                    return NodeStatus.Running;
                }

                case Phase.Settle:   // he makes sure it is over
                {
                    var man = Fighter(world, self, world.GetComponentRO<SimTransform>(self).Position.AsVector3, LookM);
                    if (!man.IsNull) { s.Warnings = 1; Warn(ref s, self, world, man, now); return NodeStatus.Running; }
                    return now - (double)s.Since < SettleSeconds ? NodeStatus.Running : Done(ref s, self, world, now);
                }

                case Phase.Arrest:
                {
                    var job = new ArrestBehavior.ArrestParams { Vehicle = car, Suspect = s.Suspect, Scene = p.Scene, HasScene = 1 };
                    return ArrestBehavior.Tick(ref job, ref s.Arrest, self, world);   // ⭐ it ends with him back in the car
                }

                default:
                    s.Board.Vehicle = car;
                    return EmbarkNodes.Embark(ref s.Board, self, world);
            }
        }

        private static NodeStatus Done(ref BreakUpFightState s, Entity self, EntityRepository world, double now)
        {
            Halt(ref s, self, world);
            if (Gestures.Of(world, self) == GestureKind.Warning) Gestures.Set(world, self, GestureKind.None);
            Go(ref s, Phase.Board, now);
            return NodeStatus.Running;
        }

        private static void Go(ref BreakUpFightState s, Phase to, double now) { s.Phase = (byte)to; s.Since = (SimInstant)Math.Max(now, 1e-6); }

        private static void Warn(ref BreakUpFightState s, Entity self, EntityRepository world, Entity man, double now)
        {
            Utterances.Say(world, self, UtteranceKind.Warning, man, now, ShoutSeconds);
            Gestures.Set(world, self, GestureKind.Warning);
            s.Warnings++;
            Go(ref s, Phase.Warned, now);
        }

        private struct FightersTag { }

        /// <summary>The nearest man with his fists raised (no policeman, no soldier) within <paramref name="reach"/> of <paramref name="scene"/>, or Null.</summary>
        internal static Entity Fighter(EntityRepository world, Entity self, Vector3 scene, float reach)
        {
            var found = Entity.Null;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Demeanour>()) return found;
            var me = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
            float best = float.MaxValue;
            foreach (var e in Fdp.Toolkit.World.PerThreadQuery<FightersTag>.On(world, static v => v.Query().With<Fdp.Toolkit.Creatures.Demeanour>().With<SimTransform>().Build()))
            {
                if (e == self || Gestures.Of(world, e) != GestureKind.FistRaised || Armament.IsSecurityForce(world, e)) continue;
                var at = world.GetComponentRO<SimTransform>(e).Position.AsVector3;
                float d = Flat(at, me);
                if (Flat(at, scene) > reach || d >= best) continue;
                best = d; found = e;
            }
            return found;
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));

        private static void Walk(ref BreakUpFightState s, Entity self, EntityRepository world, Vector3 to)
        {
            if (s.Walking != 0 && Flat(s.WalkTo, to) <= 1f && LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return;
            if (LocomotionMoveTo.Issue(world, self, to, WalkSpeed, StandOffM * 0.8f, MoveGait.Upright /* CE-13472 */, source: MoveSource.Order)) { s.Walking = 1; s.WalkTo = to; }
        }

        private static void Halt(ref BreakUpFightState s, Entity self, EntityRepository world)
        {
            if (s.Walking != 0) LocomotionMoveTo.Stop(world, self);
            s.Walking = 0;
        }
    }
}
