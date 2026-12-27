using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Definitions.Behavior;
using Hrot.MuscleCharacter.Animation.Components;
using Hrot.MuscleCharacter.Animation.Stance;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-3761</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e J) — <c>PassengerUnderFire</c>: a man riding in a vehicle's cabin (a bus) that is shot at does not sit it out at the window. He gets
    /// up and DROPS TO THE FLOOR; while the vehicle drives he stays down, or with a rifle fights from the windows; once it stands he breaks out through the door AWAY from the fire, the men nearest it first. Outside, his own reactions take over.
    /// <para>⭐ Parallel contract: reads his vehicle's senses, velocity and openings; writes his own channels and stance; doors and seats by event. No allocation.</para>
    /// </summary>
    public static class PassengerUnderFireBehavior
    {
        /// <summary>He lies on the floor at least this long (s) before he goes for the door — and this much longer per metre he is from it, so the doorway is not a knot of men.</summary>
        public const float FloorSeconds = 1.5f, PerMetreSeconds = 0.6f;
        /// <summary>No round at him or his vehicle for this long (s) ⇒ it is over.</summary>
        public const float QuietSeconds = 15f;
        /// <summary>How fresh (s) a hit or a near miss is a reason to react.</summary>
        public const float FreshSeconds = 3f;

        [StructLayout(LayoutKind.Sequential)]
        public struct State
        {
            public DisembarkNodeParams Out;
            public SimInstant Down, LastFire;
            public byte Going;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public State State; }

        [BehaviorResolver(BehaviorNames.PassengerUnderFire)]
        public static void Resolve(in NoParams authored, ref Blackboard block, EntityRepository world, Entity self) => block = default;

        [Behavior(BehaviorNames.PassengerUnderFire, Classes = new[] { "Infantry", "SecurityForce", "Civilian" }, Params = typeof(NoParams), Categories = BehaviorCategory.AllMilitary | BehaviorCategory.Civilian,
            Description = "In a bus under fire: drops to the floor, and breaks out by the door away from the fire once it stands.")]
        [BTreeDefinition(BehaviorNames.PassengerUnderFire, Curated = true, Group = "Library/Reactions", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>().Action(bb => bb.State, Run);

        /// <summary>The SOP row's condition: in a cabin with doors, and he or the vehicle was hit or narrowly missed within <see cref="FreshSeconds"/> — and not on his feet with a rifle in a DRIVING one: he
        /// cannot get out, so he fights from the windows (<c>FireFromSeat</c>, the row below).</summary>
        [SharedAiCondition]
        public static bool UnderFireInACabin(Entity self, EntityRepository world)
            => CabinNodes.Inside(world, self) is var vehicle && !vehicle.IsNull && FiredAt(world, self, vehicle, FreshSeconds) && CabinNodes.HasDoors(world, vehicle, out _)
               && !FightsFromTheWindow(world, self, vehicle);

        private static bool Stands(EntityRepository world, Entity vehicle)
            => !world.HasComponent<SimVelocity>(vehicle) || world.GetComponentRO<SimVelocity>(vehicle).Linear.Length() < CabinNodes.StandingMps;

        private static bool FightsFromTheWindow(EntityRepository world, Entity self, Entity vehicle)
            => !Stands(world, vehicle) && FireFromSeatBehavior.StandsAboard(self, world) && CoverFightConditions.MayFire(self, world) && Fdp.Toolkit.Combat.Armament.ArmedByStatus(world, self)
               && world.HasComponent<ActorCapabilityState>(self) && (world.GetComponentRO<ActorCapabilityState>(self).Capabilities & ActorCapabilities.CanShoot) != 0;

        private static bool FiredAt(EntityRepository world, Entity self, Entity vehicle, float seconds)
            => RecentSensesOf.Within(world, self, SensorChange.Hit, seconds) || RecentSensesOf.Within(world, self, SensorChange.NearMiss, seconds)
               || RecentSensesOf.Within(world, vehicle, SensorChange.Hit, seconds) || RecentSensesOf.Within(world, vehicle, SensorChange.NearMiss, seconds);

        [SharedAiAction]
        public static NodeStatus Run(ref State ws, Entity self, EntityRepository world)
        {
            var vehicle = CabinNodes.Inside(world, self);
            if (vehicle.IsNull || !CabinNodes.HasDoors(world, vehicle, out var cabin))
            {
                StanceRequest.Set(world, self, StanceId.Crouched, 0.3f);
                if (ws.Down > 0 && CabinNodes.StepClear(ref ws.Out, self, world) == NodeStatus.Running) return NodeStatus.Running;   // ⭐ CE-15033 — out of the next man's way first
                return ws.Down > 0 ? NodeStatus.Success : NodeStatus.Failure;   // out: what he does now is his own fight
            }
            double now = Math.Max(world.SimulationTime, 1e-6);
            if (ws.LastFire <= 0 || FiredAt(world, self, vehicle, 0.5f)) ws.LastFire = (SimInstant)now;
            if (world.HasComponent<IsEmbarkedTag>(self)) return CabinNodes.Leave(ref ws.Out, self, world, vehicle, cabin, default) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;   // up from the seat
            ws.Out.Started = 0;
            if (FightsFromTheWindow(world, self, vehicle)) return NodeStatus.Success;   // up, and the bus drives on: to the windows
            if (ws.Down <= 0) ws.Down = (SimInstant)now;
            if (now - ws.LastFire >= QuietSeconds)
            {
                StanceRequest.Set(world, self, StanceId.Standing, 0.3f);
                return NodeStatus.Success;
            }
            var local = world.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(self).Local;
            var fire = FireFrom(world, self, vehicle);
            bool stands = Stands(world, vehicle);
            bool mayGo = stands && VehicleCabins.NearestDoor(VehicleCabins.DoorsOf(world, vehicle, cabin), local, fire, out var door)
                         && now - ws.Down >= FloorSeconds + PerMetreSeconds * Vector2.Distance(new Vector2(local.X, local.Y), new Vector2(door.Inside.X, door.Inside.Y));
            if (!mayGo)
            {
                ws.Going = 0;
                LocomotionMoveTo.StopAboard(world, self);
                StanceRequest.Set(world, self, StanceId.Prone, 0.3f);
                return NodeStatus.Running;
            }
            ws.Going = 1;
            StanceRequest.Set(world, self, StanceId.Crouched, 0.3f);
            return CabinNodes.Leave(ref ws.Out, self, world, vehicle, cabin, fire) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;
        }

        /// <summary>The direction the fire comes from, in the vehicle's frame: the nearest enemy he remembers; zero when he knows of none.</summary>
        private static Vector2 FireFrom(EntityRepository world, Entity self, Entity vehicle)
        {
            if (!world.HasComponent<Fdp.Toolkit.Perception.Components.TargetMemory>(self)) return Vector2.Zero;
            ref readonly var mem = ref world.GetComponentRO<Fdp.Toolkit.Perception.Components.TargetMemory>(self);
            if (mem.Count <= 0) return Vector2.Zero;
            unsafe
            {
                var l = VehicleCabins.ToLocal(world, vehicle, new Vector3(mem.PositionsX[0], mem.PositionsY[0], mem.PositionsZ[0]));
                return new Vector2(l.X, l.Y);
            }
        }
    }
}
