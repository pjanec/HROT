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
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Motion;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13465</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17.3c) — <c>AnimalHuntFromAir</c>, on the marksman's HELICOPTER: out to where the animal was reported, round it counter-clockwise
    /// (the target on the sniper's side, the left), the sniper told to shoot it while it is in reach; it is down, or nobody finds it ⇒ home, and down where it began.
    /// <para>⭐ Nothing new circles and nothing new fires: the ONE search circle (<see cref="AirAttackNodes.SearchCircle"/>), and the shot is the marksman's own
    /// (<see cref="ShootAnimalBehavior"/>: his eyes, his seat's arc, nobody on the line of fire). ⭐ Where the animal is, its crew SEE. ⭐ Parallel (R-4212): it writes its own locomotion channel; the order is an event.</para>
    /// </summary>
    public static class AnimalHuntFromAirBehavior
    {
        /// <summary>The circle round the animal (m), its height over the ground there (m), the speed on it (m/s).</summary>
        public const float RadiusM = 60f, HeightAgl = 35f, CircleMps = 15f;
        /// <summary>The sniper is told to shoot within this of it (m), and to hold beyond it.</summary>
        public const float ShootM = 110f;
        /// <summary>It gives up this long (s) after its crew last saw it, or after it came and saw nothing.</summary>
        public const float GiveUpSeconds = 180f;
        /// <summary>After it is down it goes round this much longer (s).</summary>
        public const float SettleSeconds = 4f;
        public const double SteerPeriod = 0.5;
        private const float HomeM = 6f;

        public enum Stage : byte { Out = 0, Circle = 1, Settle = 2, Home = 3, Down = 4 }

        [StructLayout(LayoutKind.Sequential)]
        public struct HuntState
        {
            public Vector3 Seen, Home;
            public Entity Animal;
            public SimInstant SeenAt, NextSteer, Since;
            public byte Stage, Started;
            /// <summary>1 once it was told to set down.</summary>
            public byte Landing;
            /// <summary>1 while the sniper has the order to shoot.</summary>
            public byte Told;
            /// <summary>Where it flies to now.</summary>
            public Vector3 Steer;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HuntBlackboard { public HuntState State; }

        [BehaviorResolver(BehaviorNames.AnimalHuntFromAir)]
        public static void Resolve(in AnimalHuntFromAirParamsJsonDto authored, ref HuntBlackboard block, EntityRepository world, Entity self)
            => block.State = new HuntState { Seen = authored.Scene.Local };

        [Behavior(BehaviorNames.AnimalHuntFromAir, Classes = new[] { "Helicopter" }, Params = typeof(AnimalHuntFromAirParamsJsonDto), Categories = BehaviorCategory.MilitaryApc,
            Description = "A helicopter circles a large dangerous animal while the marksman in its open door shoots it, then flies home and lands.")]
        [BTreeDefinition(BehaviorNames.AnimalHuntFromAir, Curated = true, Group = "Library/Orders", ParamsType = typeof(HuntBlackboard))]
        public static BTreeBuilder<HuntBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<HuntBlackboard, BTreeContext>()
                .Action(bb => bb.State, Hunt);

        [SharedAiAction]
        public static NodeStatus Hunt(ref HuntState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            double now = Math.Max(world.SimulationTime, 1e-6);
            Vector3 at = world.GetComponentRO<SimTransform>(self).Position;
            if (s.Started == 0) { s.Started = 1; s.Home = at; s.SeenAt = (SimInstant)now; }
            float max = world.HasComponent<FlightParams>(self) ? world.GetComponentRO<FlightParams>(self).MaxSpeedMps : 0f;
            if (max <= 0f) max = 35f;
            var stage = (Stage)s.Stage;

            if (stage is Stage.Out or Stage.Circle)
            {
                if (!s.Animal.IsNull && (!world.IsAlive(s.Animal) || !Injury.IsInTheFight(world, s.Animal))) { Go(ref s, Stage.Settle, now); stage = Stage.Settle; }
                else
                {
                    bool sees = false;
                    for (int seat = 0; VehicleRiders.Next(world, self, ref seat, out var man);)
                        if (AnimalControlBehavior.Large(world, man, out var it, out var there)) { s.Animal = it; s.Seen = there; s.SeenAt = (SimInstant)now; sees = true; break; }
                    if (stage == Stage.Out && Flat(at, s.Seen) <= 1.2f * RadiusM) { Go(ref s, Stage.Circle, now); if (!sees) s.SeenAt = (SimInstant)now; stage = Stage.Circle; }
                    if (stage == Stage.Circle && now - (double)s.SeenAt > GiveUpSeconds) { Go(ref s, Stage.Home, now); stage = Stage.Home; }
                    else Shoot(ref s, self, world, !s.Animal.IsNull && Flat(at, s.Seen) <= ShootM);
                }
            }
            if (stage == Stage.Settle && now - (double)s.Since > SettleSeconds) { Go(ref s, Stage.Home, now); stage = Stage.Home; }
            if (stage >= Stage.Settle) Shoot(ref s, self, world, false);

            if (stage == Stage.Home && Flat(at, s.Home) <= HomeM) { Go(ref s, Stage.Down, now); stage = Stage.Down; }
            if (stage == Stage.Down)
            {
                if (s.Landing == 0)
                {
                    // ⭐ to the GROUND under its pad: that is a landing, and it sets down on whatever roof is there. 📐 s6-buffalo: sent to the height it took off from (the pad marker, above the roof), it "arrived" in the air and hovered
                    s.Landing = 1;
                    float ground = Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(s.Home.X, s.Home.Y) ?? 0f;
                    s.Steer = new Vector3(s.Home.X, s.Home.Y, MathF.Min(ground, s.Home.Z));
                    return LocomotionMoveTo.Issue(world, self, s.Steer, max, 2f, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
                }
                return LocomotionMoveTo.Status(world, self);
            }
            if (now < s.NextSteer) return NodeStatus.Running;
            s.NextSteer = (SimInstant)(now + SteerPeriod);
            Vector3 to;
            float speed = max, within = 2f;
            if (stage == Stage.Home) to = new Vector3(s.Home.X, s.Home.Y, s.Home.Z + HeightAgl);
            else
            {
                float ground = Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(s.Seen.X, s.Seen.Y) ?? s.Seen.Z;
                var next = AirAttackNodes.SearchCircle(at, s.Seen, RadiusM);
                to = new Vector3(next.X, next.Y, ground + HeightAgl);
                if (stage != Stage.Out) { speed = MathF.Min(max, CircleMps); within = AirAttackNodes.CircleArrivalM(RadiusM); }
            }
            s.Steer = to;
            return LocomotionMoveTo.Issue(world, self, to, speed, within, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>The marksman is told once to shoot it, and once to hold. Whether a shot leaves is his.</summary>
        private static void Shoot(ref HuntState s, Entity self, EntityRepository world, bool wanted)
        {
            if (wanted == (s.Told != 0)) return;
            var man = DriveByBehavior.PillionOf(world, self);
            if (man.IsNull) return;
            if (!wanted)
            {
                world.Bus.Publish(new ClearBehaviorEvent { Entity = man, Origin = BehaviorOrigin.Superior, OnlyBehaviorHash = ShootHash });
                s.Told = 0;
                return;
            }
            int id = Fdp.Toolkit.Squad.Command.CommandPictureOps.NetIdOf(world, s.Animal);
            if (id == 0 || !world.Bus.IsRegisteredManaged<AssignBehaviorEvent>()) return;
            s.Told = 1;
            world.Bus.PublishManaged(new AssignBehaviorEvent
            {
                Entity = man, BehaviorName = BehaviorNames.ShootAnimal, Origin = BehaviorOrigin.Superior,
                JsonParams = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{{\"animal\":{id}}}"),
            });
        }

        private static readonly int ShootHash = BehaviorHash.FromName(BehaviorNames.ShootAnimal);

        private static void Go(ref HuntState s, Stage to, double now) { s.Stage = (byte)to; s.Since = (SimInstant)now; s.NextSteer = default; }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));
    }
}
