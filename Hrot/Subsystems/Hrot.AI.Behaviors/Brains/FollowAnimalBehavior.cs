using FDP.Eqs;
using Fbt.Compiler;
using Fbt.Kernel;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Spatial.Eqs;
using Hrot.Map.Definitions.Behavior;
using System.Numerics;
using System.Runtime.InteropServices;
using System;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13465</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17.3c, H3) — <c>FollowAnimal</c>, on the police CAR: it keeps a large dangerous animal in view from a distance until it is down. Nobody
    /// gets out.
    /// <para>⭐ Where the animal is, its crew SEE (<see cref="AnimalControlBehavior.Large"/>); unseen, where they last saw it. ⭐ Parallel (R-4212): it writes only its own locomotion channel.</para>
    /// </summary>
    public static class FollowAnimalBehavior
    {
        /// <summary>Farther than this it drives on, up to that distance (m).</summary>
        public const float FarM = 55f, StandOffM = 40f;
        /// <summary>It drives anew when the animal has gone this far from where it was driving to (m), at most this often (s); it gives up this long after its crew last saw it (s).</summary>
        public const float ReaimM = 15f, ReaimSeconds = 2f, GiveUpSeconds = AnimalControlBehavior.HuntSeconds;
        /// <summary>Its speed (m/s): a town street, no chase.</summary>
        public const float SpeedMps = 12f;

        [StructLayout(LayoutKind.Sequential)]
        public struct FollowAnimalState
        {
            public Vector3 Seen, DrivesTo;
            public Entity Animal;
            public SimInstant SeenAt, AimedAt;
            public byte Driving;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct FollowAnimalBlackboard { public FollowAnimalState State; }

        [BehaviorResolver(BehaviorNames.FollowAnimal)]
        public static void Resolve(in FollowAnimalParamsJsonDto authored, ref FollowAnimalBlackboard block, EntityRepository world, Entity self)
            => block.State = new FollowAnimalState { Seen = authored.Scene.Local };

        [Behavior(BehaviorNames.FollowAnimal, Classes = new[] { "LandPlatform" }, Params = typeof(FollowAnimalParamsJsonDto), Categories = BehaviorCategory.Civilian,
            Description = "A police car follows a large dangerous animal at a distance; nobody gets out.")]
        [BTreeDefinition(BehaviorNames.FollowAnimal, Curated = true, Group = "Library/Orders", ParamsType = typeof(FollowAnimalBlackboard))]
        public static BTreeBuilder<FollowAnimalBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<FollowAnimalBlackboard, BTreeContext>()
                .Action(bb => bb.State, Follow);

        [SharedAiAction]
        public static NodeStatus Follow(ref FollowAnimalState s, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            double now = Math.Max(world.SimulationTime, 1e-6);
            if ((double)s.SeenAt <= 0d) s.SeenAt = (SimInstant)now;
            if (!s.Animal.IsNull && (!world.IsAlive(s.Animal) || !Injury.IsInTheFight(world, s.Animal))) { Stand(ref s, self, world); return NodeStatus.Success; }
            for (int seat = 0; VehicleRiders.Next(world, self, ref seat, out var man);)
                if (AnimalControlBehavior.Large(world, man, out var it, out var at)) { s.Animal = it; s.Seen = at; s.SeenAt = (SimInstant)now; break; }
            if (now - (double)s.SeenAt > GiveUpSeconds) { Stand(ref s, self, world); return NodeStatus.Success; }

            var here = world.GetComponentRO<SimTransform>(self).Position.AsVector3;
            float d = CruiseLegs.Flat(here, s.Seen);
            bool inView = now - (double)s.SeenAt < 1d && !s.Animal.IsNull;
            if (s.Driving == 0 && inView && d <= FarM) return NodeStatus.Running;
            float within = inView ? StandOffM : CruiseLegs.ArrivedM;   // unseen: to where it was last seen
            if (s.Driving != 0 && d <= within) { Stand(ref s, self, world); return NodeStatus.Running; }
            if (s.Driving != 0 && (now - (double)s.AimedAt < ReaimSeconds
                                   || CruiseLegs.Flat(s.DrivesTo, s.Seen) < ReaimM && LocomotionMoveTo.Status(world, self) == NodeStatus.Running)) return NodeStatus.Running;
            if (d <= within) return NodeStatus.Running;
            s.AimedAt = (SimInstant)now;
            s.DrivesTo = s.Seen;
            s.Driving = LocomotionMoveTo.Issue(world, self, s.Seen, SpeedMps, within, roadUse: CruiseLegs.Road(world), source: MoveSource.Order) ? (byte)1 : (byte)0;
            return NodeStatus.Running;
        }

        private static void Stand(ref FollowAnimalState s, Entity self, EntityRepository world)
        {
            if (s.Driving != 0) LocomotionMoveTo.Stop(world, self);
            s.Driving = 0;
        }

        /// <summary>It is given something else to do.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.FollowAnimalBehavior.Follow")]
        public static void Deactivate_Follow(ref FollowAnimalState s, Entity self, EntityRepository world) => Stand(ref s, self, world);
    }
}
