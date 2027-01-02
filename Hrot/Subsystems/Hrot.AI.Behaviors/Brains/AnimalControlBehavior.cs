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
    /// ⭐⭐ <c>CE-13379</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17) — <c>AnimalControl</c>: the officer gets out, looks for the animal that was reported with HIS OWN eyes
    /// (<see cref="AnimalInView.SeenBy"/>), and shoots it while it attacks. One that has calmed down he watches a while. It is down, calm or nowhere ⇒ back to the car.
    /// <para>⭐⭐ <c>CE-13465</c> (§17.3c) — he LOOKS from the car first. One that gores (a buffalo) is nobody's to go after on foot: he stays aboard, reports it and where it is, again and again, until it is down; the HQ
    /// has his car follow it and sends the marksman's helicopter.</para>
    /// <para>⭐ Whether he may fire, with what and past whom stays with the weapon brain (<see cref="PostureNodes"/>). ⭐ He writes only himself.</para>
    /// </summary>
    public static class AnimalControlBehavior
    {
        /// <summary>He fires at an attacking animal this near (m), and does not walk nearer to one than this (m).</summary>
        public const float ShootM = 40f, StandOffM = 12f;
        /// <summary>He watches a calm one this long (s), makes sure of a dead one this long (s), and looks for one he does not see this long (s).</summary>
        public const float WatchSeconds = 20f, SettleSeconds = 4f, SearchSeconds = 90f;
        /// <summary>⭐ CE-13465 — before he gets out he looks round from the car this long (s); he says where a large animal is this often (s), and gives it up this long after anybody last saw it (s).</summary>
        public const float LookSeconds = 3f, ReportSeconds = 5f, HuntSeconds = 240f;
        /// <summary>The search: six points this far round the place it was reported (m).</summary>
        public const float RingM = 30f;
        private const float RunSpeed = 3f, ReachM = 2f, CooldownSeconds = 0.6f;

        public enum Phase : byte { Out = 0, Search = 1, Deal = 2, Settle = 3, Board = 4, /** ⭐ CE-13465 — aboard, watching a large animal. */ Watch = 5 }

        [StructLayout(LayoutKind.Sequential)]
        public struct AnimalControlParams { public Entity Vehicle; public Vector3 Scene; }

        [StructLayout(LayoutKind.Sequential)]
        public struct AnimalControlState
        {
            public byte Phase, Walking, Leg;
            /// <summary>⭐ CE-13465 — 1: it gores; once he is back aboard he watches it from the car.</summary>
            public byte Large;
            public SimInstant Since, CalmSince, SeenAt, ReportedAt;
            public Vector3 WalkTo, LastSeen;
            public Entity Animal;
            public DisembarkNodeParams Out;
            public EmbarkNodeParams Board;
            public EngageState Engage;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct AnimalControlBlackboard { public AnimalControlParams Params; public AnimalControlState State; }

        [BehaviorResolver(BehaviorNames.AnimalControl)]
        public static void Resolve(in AnimalControlParamsJsonDto authored, ref AnimalControlBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new AnimalControlParams { Vehicle = authored.Vehicle.Ref.Resolve(world), Scene = authored.Scene.Local };
            block.State = default;
        }

        [Behavior(BehaviorNames.AnimalControl, Classes = new[] { "SecurityForce", "Infantry" } /* CE-6558 */, Params = typeof(AnimalControlParamsJsonDto),
            Categories = BehaviorCategory.Civilian | BehaviorCategory.AllMilitary, Description = "Looks for an animal that attacks people and shoots it while it does.")]
        [BTreeDefinition(BehaviorNames.AnimalControl, Curated = true, Group = "Library/Orders", ParamsType = typeof(AnimalControlBlackboard))]
        public static BTreeBuilder<AnimalControlBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<AnimalControlBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        public static NodeStatus Tick(ref AnimalControlParams p, ref AnimalControlState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            var car = p.Vehicle;
            if (car.IsNull || !world.IsAlive(car) || !world.HasComponent<PassengerBuffer>(car) || !world.HasComponent<SimTransform>(car)) return NodeStatus.Failure;
            double now = world.SimulationTime;
            switch ((Phase)s.Phase)
            {
                case Phase.Out:
                    if ((double)s.Since <= 0d) s.Since = (SimInstant)Math.Max(now, 1e-6);
                    if (Large(world, self, out var big, out var there))   // ⭐ CE-13465 — nobody gets out to it
                    {
                        s.Animal = big; s.LastSeen = there; s.Large = 1;
                        Go(ref s, Aboard(world, self) ? Phase.Watch : Phase.Board, now);
                        return NodeStatus.Running;
                    }
                    if (Aboard(world, self) && now - (double)s.Since < LookSeconds) return NodeStatus.Running;
                    if (Aboard(world, self)
                        && EmbarkNodes.Disembark(ref s.Out, self, world) != NodeStatus.Success) return NodeStatus.Running;   // refused while it moves: asked again
                    s.Out = default;
                    s.LastSeen = p.Scene;
                    Go(ref s, Phase.Search, now);
                    return NodeStatus.Running;

                case Phase.Search:
                {
                    var seen = AnimalInView.NoticedBy(world, self, out var at);
                    if (!seen.IsNull)
                    {
                        s.Animal = seen; s.LastSeen = at; s.CalmSince = default;
                        Go(ref s, Phase.Deal, now);
                        return NodeStatus.Running;
                    }
                    if (now - (double)s.Since > SearchSeconds) return Done(ref s, self, world, now);
                    if (s.Leg == 0 && !AnimalInView.KnownTo(world, self, out var heard).IsNull) s.LastSeen = heard;   // ⭐ CE-13425 — he goes to where he hears it
                    var to = SearchPoint(s.LastSeen, s.Leg);
                    if (Flat(Here(world, self), to) <= ReachM * 2f || s.Walking != 0 && LocomotionMoveTo.Status(world, self) == NodeStatus.Failure)
                    {
                        s.Leg = (byte)(s.Leg >= 6 ? 1 : s.Leg + 1);
                        s.Walking = 0;
                        return NodeStatus.Running;
                    }
                    Walk(ref s, self, world, to, ReachM);
                    return NodeStatus.Running;
                }

                case Phase.Deal:
                {
                    if (!world.IsAlive(s.Animal) || !Injury.IsInTheFight(world, s.Animal)) { Halt(ref s, self, world); Go(ref s, Phase.Settle, now); return NodeStatus.Running; }
                    var seen = AnimalInView.NoticedBy(world, self, out var at);
                    if (seen.IsNull)   // out of sight: from where he last saw it
                    {
                        s.Leg = 0;
                        Go(ref s, Phase.Search, now);
                        return NodeStatus.Running;
                    }
                    s.Animal = seen; s.LastSeen = at;
                    if (Gores(world, seen)) { s.Large = 1; Halt(ref s, self, world); Go(ref s, Phase.Board, now); return NodeStatus.Running; }   // ⭐ CE-13465 — back to the car, he watches it from there
                    // ⭐ CE-13425 — he knows it is there and does not see it (behind the door frame, at his back): he turns to it and goes up to it until he does. 📐 lc-showcase-dog-attack: he stood
                    //   outside the wall with his pistol up, and nothing to shoot at
                    if (AnimalInView.SeenBy(world, self, out _, any: true).IsNull)
                    {
                        Hrot.MuscleCharacter.Animation.Look.LookRequest.AtEntity(world, self, seen);
                        Walk(ref s, self, world, at, 1f);
                        return NodeStatus.Running;
                    }
                    float d = Flat(Here(world, self), at);
                    if (!Fdp.Toolkit.Animals.Animals.IsDangerous(world, seen))
                    {
                        if ((double)s.CalmSince <= 0d) s.CalmSince = (SimInstant)Math.Max(now, 1e-6);
                        if (now - (double)s.CalmSince > WatchSeconds) return Done(ref s, self, world, now);
                        const float near = StandOffM * 2f;
                        if (d > near) Walk(ref s, self, world, at, near); else Halt(ref s, self, world);
                        return NodeStatus.Running;
                    }
                    s.CalmSince = default;
                    if (d > ShootM) { Walk(ref s, self, world, at, StandOffM); return NodeStatus.Running; }
                    Halt(ref s, self, world);
                    PostureNodes.Fire(world, self, ref s.Engage, CooldownSeconds, 0, seen);
                    return NodeStatus.Running;
                }

                case Phase.Settle:   // he makes sure it is over
                {
                    if (!AnimalInView.SeenBy(world, self, out _).IsNull) { Go(ref s, Phase.Search, now); return NodeStatus.Running; }   // another one
                    return now - (double)s.Since < SettleSeconds ? NodeStatus.Running : Done(ref s, self, world, now);
                }

                case Phase.Watch:   // ⭐ CE-13465 — from the car, until it is down
                {
                    if ((double)s.SeenAt <= 0d) s.SeenAt = (SimInstant)Math.Max(now, 1e-6);
                    if (!world.IsAlive(s.Animal) || !Injury.IsInTheFight(world, s.Animal)) return NodeStatus.Success;
                    bool sees = Large(world, self, out var it, out var at);
                    if (sees) { s.Animal = it; s.LastSeen = at; s.SeenAt = (SimInstant)now; }
                    else if (now - (double)s.SeenAt > HuntSeconds) return NodeStatus.Success;
                    if ((sees || (double)s.ReportedAt <= 0d) && now - (double)s.ReportedAt >= ReportSeconds
                        && EmergencyDispatch.Call(world, self, Fdp.Toolkit.Squad.Command.RequestKind.LargeAnimal, s.LastSeen)) s.ReportedAt = (SimInstant)now;
                    return NodeStatus.Running;
                }

                default:
                {
                    s.Board.Vehicle = car;
                    var aboard = Aboard(world, self) ? NodeStatus.Success : EmbarkNodes.Embark(ref s.Board, self, world);
                    if (aboard != NodeStatus.Success || s.Large == 0) return aboard;
                    Go(ref s, Phase.Watch, now);
                    return NodeStatus.Running;
                }
            }
        }

        private static bool Aboard(EntityRepository world, Entity self) => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(self);

        /// <summary>⭐ <c>CE-13465</c> — an animal that gores (a buffalo), calm or not.</summary>
        public static bool Gores(EntityRepository world, Entity animal) => Fdp.Toolkit.Animals.AnimalFear.TemperamentOf(world, animal) is { Gores: true };

        /// <summary>⭐ <c>CE-13465</c> — the large animal <paramref name="man"/> sees now, and where.</summary>
        public static bool Large(EntityRepository world, Entity man, out Entity animal, out Vector3 at)
        {
            animal = AnimalInView.SeenBy(world, man, out at, any: true);
            return !animal.IsNull && Gores(world, animal);
        }

        /// <summary>Where it was last seen (leg 0), then six points round it.</summary>
        internal static Vector3 SearchPoint(Vector3 seen, int leg)
        {
            if (leg <= 0) return seen;
            float a = (leg - 1) * MathF.PI / 3f;
            return seen + new Vector3(MathF.Cos(a), MathF.Sin(a), 0f) * RingM;
        }

        private static NodeStatus Done(ref AnimalControlState s, Entity self, EntityRepository world, double now)
        {
            Halt(ref s, self, world);
            Go(ref s, Phase.Board, now);
            return NodeStatus.Running;
        }

        private static void Go(ref AnimalControlState s, Phase to, double now) { s.Phase = (byte)to; s.Since = (SimInstant)Math.Max(now, 1e-6); }

        private static Vector3 Here(EntityRepository world, Entity e) => world.GetComponentRO<SimTransform>(e).Position.AsVector3;

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));

        private static void Walk(ref AnimalControlState s, Entity self, EntityRepository world, Vector3 to, float within)
        {
            if (s.Walking != 0 && Flat(s.WalkTo, to) <= 3f && LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return;
            if (LocomotionMoveTo.Issue(world, self, to, RunSpeed, within, source: MoveSource.Order)) { s.Walking = 1; s.WalkTo = to; }
        }

        private static void Halt(ref AnimalControlState s, Entity self, EntityRepository world)
        {
            if (s.Walking != 0) LocomotionMoveTo.Stop(world, self);
            s.Walking = 0;
        }
    }
}
