using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Determinism;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13396</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md, E18) — <c>BackgroundCrimes</c>: the small crimes of a place, now and then. A marker runs it; at a low rate (more by night) it picks a robber
    /// near somebody with a bag, or a man near a parked car, and orders the crime. ⛔ It tells nobody: whether the police come is up to whoever saw it.
    /// <para>⭐ The gaps are drawn from the seed and the count of crimes so far, so a run repeats. The people are those already there. It writes only itself; the criminal gets an order (R-4212). It looks round only
    /// when a crime is due (R-2084).</para>
    /// </summary>
    public static class BackgroundCrimesBehavior
    {
        public const float DefaultRadiusM = 200f, DefaultPerHour = 1f, DefaultNightFactor = 2f;
        /// <summary>A robber goes for somebody within this, a thief for a car within this (m).</summary>
        public const float VictimM = 60f, CarM = 60f;
        /// <summary>How far he runs with the bag (m).</summary>
        public const float EscapeM = 70f;
        /// <summary>How far a stolen car goes (m).</summary>
        public const float DriveOffM = 150f;
        /// <summary>Nobody to do it, or nobody to do it to: looked for again after this (s).</summary>
        public const double RetrySeconds = 10.0;

        [StructLayout(LayoutKind.Sequential)]
        public struct CrimesParams
        {
            public float RadiusM, PerHour, NightFactor;
            public int AtMost, Seed;
            public byte Muggings, CarThefts;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct CrimesState
        {
            public SimInstant NextAt;
            /// <summary>Crimes ordered so far, and looks round that found nothing.</summary>
            public int Done, Looks;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct CrimesBlackboard { public CrimesParams Params; public CrimesState State; }

        [BehaviorResolver(BehaviorNames.BackgroundCrimes)]
        public static void Resolve(in BackgroundCrimesParamsJsonDto authored, ref CrimesBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new CrimesParams
            {
                RadiusM = authored.RadiusM > 0f ? authored.RadiusM : DefaultRadiusM,
                PerHour = authored.CrimesPerHour > 0f ? authored.CrimesPerHour : DefaultPerHour,
                NightFactor = authored.NightFactor > 0f ? authored.NightFactor : DefaultNightFactor,
                AtMost = authored.AtMost,
                Seed = authored.Seed,
                Muggings = authored.NoMuggings ? (byte)0 : (byte)1,
                CarThefts = authored.NoCarThefts ? (byte)0 : (byte)1,
            };
            block.State = default;
        }

        [Behavior(BehaviorNames.BackgroundCrimes, Classes = new[] { "Control", "Unit" }, Params = typeof(BackgroundCrimesParamsJsonDto), Categories = BehaviorCategory.Civilian,
            Description = "The small crimes of a place, now and then: a mugging, a parked car taken. The police come only when somebody saw it and calls.")]
        [BTreeDefinition(BehaviorNames.BackgroundCrimes, Curated = true, Group = "Library/Crowd and surrender", ParamsType = typeof(CrimesBlackboard))]
        public static BTreeBuilder<CrimesBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<CrimesBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        public static NodeStatus Tick(ref CrimesParams p, ref CrimesState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            if (p.AtMost > 0 && s.Done >= p.AtMost) return NodeStatus.Success;
            double now = world.SimulationTime;
            if (s.NextAt == SimInstant.Zero) s.NextAt = (SimInstant)(now + Gap(in p, s.Done, world));
            if (now < (double)s.NextAt) return NodeStatus.Running;

            var rng = SimRng.FromSim(p.Seed, 0x13396 + s.Done * 31 + s.Looks, 0f);
            var centre = (Vector3)world.GetComponentRO<SimTransform>(self).Position;
            bool mugging = p.Muggings != 0 && (p.CarThefts == 0 || rng.NextSingle() < 0.5f);
            bool done = mugging ? Mug(world, in p, centre, ref rng) || p.CarThefts != 0 && TakeACar(world, in p, centre, ref rng)
                                : p.CarThefts != 0 && TakeACar(world, in p, centre, ref rng) || p.Muggings != 0 && Mug(world, in p, centre, ref rng);
            if (done) { s.Done++; s.Looks = 0; s.NextAt = (SimInstant)(now + Gap(in p, s.Done, world)); }
            else { s.Looks++; s.NextAt = (SimInstant)(now + RetrySeconds); }
            return NodeStatus.Running;
        }

        /// <summary>The time to the <paramref name="n"/>-th crime (s): exponential, so they come at no rhythm.</summary>
        public static double Gap(in CrimesParams p, int n, EntityRepository world)
        {
            float rate = p.PerHour * (Fdp.Toolkit.Animals.HerdSystem.IsNight(world, world.SimulationTime) ? p.NightFactor : 1f);
            float u = Math.Clamp(SimRng.FromSim(p.Seed, 0x13397 + n * 17, 0f).NextSingle(), 1e-3f, 0.999f);
            return -Math.Log(u) * 3600.0 / rate;
        }

        [ThreadStatic] private static EntityQuery? t_people, t_cars;
        [ThreadStatic] private static EntityRepository? t_for;

        private static void Queries(EntityRepository world)
        {
            if (ReferenceEquals(t_for, world) && t_people != null) return;
            t_people = world.Query().With<CivilianState>().With<SimTransform>().With<TkbIdentity>().Build();
            t_cars = world.Query().With<PassengerBuffer>().With<SimTransform>().With<EntityInfo>().Build();
            t_for = world;
        }

        private static bool Within(EntityRepository world, Entity e, Vector3 of, float m, out Vector3 at)
        {
            at = (Vector3)world.GetComponentRO<SimTransform>(e).Position;
            return new Vector2(at.X - of.X, at.Y - of.Y).LengthSquared() <= m * m;
        }

        /// <summary>He goes about his day: free to be picked, or to be robbed.</summary>
        private static bool AtEase(EntityRepository world, Entity e)
            => world.IsAlive(e) && CombatLife.IsAlive(world, e) && !Injury.IsIncapacitated(world, e) && world.GetComponentRO<CivilianState>(e).Mode == CivilianMode.Routine
               && !(world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(e)) && !CustodyRules.InCustody(world, e);

        private static bool Mug(EntityRepository world, in CrimesParams p, Vector3 centre, ref SimRng rng)
        {
            Queries(world);
            // one pass each, every fitting one equally likely (reservoir): no list
            int n = 0; var robber = Entity.Null; Vector3 from = default;
            foreach (var e in t_people!)
                if (world.GetComponentRO<TkbIdentity>(e).TkbType == TkbEntityTypes.Civilian_Robber && AtEase(world, e) && Within(world, e, centre, p.RadiusM, out var at) && rng.NextSingle() * ++n < 1f) { robber = e; from = at; }
            if (robber.IsNull) return false;
            n = 0; var victim = Entity.Null; Vector3 there = default;
            foreach (var e in t_people)
                if (e != robber && HasABag(world, e) && AtEase(world, e) && Within(world, e, from, VictimM, out var at) && rng.NextSingle() * ++n < 1f) { victim = e; there = at; }
            if (victim.IsNull) return false;
            Order(world, robber, BehaviorNames.StreetRobbery, new StreetRobberyParamsJsonDto { Victim = Link(world, victim), Escape = Point(Away(there, from, ref rng, EscapeM)) });
            return true;
        }

        private static bool TakeACar(EntityRepository world, in CrimesParams p, Vector3 centre, ref SimRng rng)
        {
            Queries(world);
            int n = 0; var car = Entity.Null; Vector3 there = default;
            foreach (var e in t_cars!)
                if (IsParkedCar(world, e) && Within(world, e, centre, p.RadiusM, out var at) && rng.NextSingle() * ++n < 1f) { car = e; there = at; }
            if (car.IsNull) return false;
            n = 0; var thief = Entity.Null;
            foreach (var e in t_people!)
                if (world.GetComponentRO<TkbIdentity>(e).TkbType is var type && (type == TkbEntityTypes.Civilian_AdultMale || type == TkbEntityTypes.Civilian_Robber) && AtEase(world, e) && Within(world, e, there, CarM, out _)
                    && rng.NextSingle() * ++n < 1f) thief = e;
            if (thief.IsNull) return false;
            Order(world, thief, BehaviorNames.StealCar, new StealCarParamsJsonDto { Car = Link(world, car), Away = Point(Away(there, there - Vector3.UnitX, ref rng, DriveOffM)) });
            return true;
        }

        private static bool HasABag(EntityRepository world, Entity e)
            => world.IsComponentTypeRegistered<WeaponPosture>() && world.HasComponent<WeaponPosture>(e) && world.GetComponentRO<WeaponPosture>(e).HeldItem == HeldItemKind.Bag;

        /// <summary>A civilian car that stands empty; ⛔ no car of the services.</summary>
        private static bool IsParkedCar(EntityRepository world, Entity e)
            => world.IsAlive(e) && CombatLife.IsAlive(world, e) && world.GetComponentRO<EntityInfo>(e).ForceId == ForceId.Neutral && StealCarBehavior.IsFree(world, e)
               && Fdp.Toolkit.Motion.Locomotions.Of(world, e) == LocomotionClass.Wheeled && SupportCommandBehavior.ServiceOf(world, e) == null && IncidentScene.Standing(world, e);

        /// <summary>Away from <paramref name="there"/>, a little to one side.</summary>
        private static Vector3 Away(Vector3 there, Vector3 from, ref SimRng rng, float m)
        {
            float a = MathF.Atan2(from.Y - there.Y, from.X - there.X) + (rng.NextSingle() - 0.5f) * 1.5f;
            return there + new Vector3(MathF.Cos(a), MathF.Sin(a), 0f) * m;
        }

        private static EntityLink Link(EntityRepository world, Entity e) => new(EntityRef.Of(world, e));
        private static PointLink Point(Vector3 at) => new(new WorldPoint(at.X, at.Y, at.Z));

        private static void Order<T>(EntityRepository world, Entity who, string behaviour, T with) where T : struct
            => world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
            {
                Entity = who, IntentId = behaviour, JsonParams = System.Text.Json.JsonSerializer.Serialize(with, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed), Origin = BehaviorOrigin.Superior,
            });
    }
}
