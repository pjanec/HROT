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
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Behavior.Executors;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-3759</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11c, §11e C / F) — men and a vehicle with a CABIN (a bus): in and out through its doors, to a seat and up from it, every walk a walk in
    /// the vehicle's own frame (<see cref="LocomotionMoveTo.WalkAboard"/>, CE-16000). The branches of <see cref="EmbarkNodes"/> for such a vehicle, and the <c>StandUp</c> / <c>SitDown</c> behaviours.
    /// A man who finds no free seat stays standing aboard (CE-3738). Writes his own channels only; doors and seats are asked for by event.
    /// </summary>
    public static class CabinNodes
    {
        /// <summary>His pace in the cabin (m/s) and how near a place in it counts as there (m).</summary>
        public const float AislePace = 1.4f, ThereM = 0.35f;
        /// <summary>The vehicle must be slower than this (m/s) for a man to step in or out.</summary>
        public const float StandingMps = 0.5f;
        /// <summary>From this far (m) from the door's outside he walks to it in the vehicle's frame; from farther he takes an ordinary path.</summary>
        private const float NearDoorM = 3f;

        /// <summary>A vehicle whose cabin has doors that are its openings.</summary>
        public static bool HasDoors(EntityRepository world, Entity vehicle, out FramePieces cabin)
        {
            cabin = VehicleCabins.Of(world, vehicle)!;
            return cabin != null && VehicleCabins.DoorsOf(world, vehicle, cabin).Length > 0;   // ⭐ a role-less door (para doors) is not a way in or out
        }

        /// <summary>The vehicle he is in — seated or standing — or null.</summary>
        public static Entity Inside(EntityRepository world, Entity self)
            => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(self) ? world.GetComponentRO<IsEmbarkedTag>(self).VehicleEntity : VehicleCabins.StandsIn(world, self);

        private static bool Standing(EntityRepository world, Entity vehicle)
            => !world.HasComponent<SimVelocity>(vehicle) || world.GetComponentRO<SimVelocity>(vehicle).Linear.Length() < StandingMps;

        private static int IdOf(EntityRepository world, Entity vehicle)
            => world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(vehicle) ? (int)world.GetComponentRO<Fdp.Toolkit.Replication.Components.NetworkIdentity>(vehicle).Value : 0;

        /// <summary>True once door <paramref name="door"/> stands open; asks for it while it does not.</summary>
        private static bool Opened(EntityRepository world, Entity self, Entity vehicle, in CabinDoor door)
        {
            // asked every tick he waits or passes: the asking holds it open, as a hand on it would
            if (world.Bus.IsRegistered<OpeningRequestEvent>())
                world.Bus.Publish(new OpeningRequestEvent { Vehicle = vehicle, Man = self, Verb = OpeningVerb.Lower, DoorPlus1 = (byte)(door.Opening + 1) });
            return VehicleCabins.IsOpen(world, vehicle, door.Opening);
        }

        /// <summary>One tick of boarding: to the door's outside, the door open, in, and to a seat (<see cref="Sit"/>).</summary>
        internal static NodeStatus Board(ref EmbarkNodeParams p, Entity self, EntityRepository world, Entity vehicle, FramePieces cabin)
        {
            if (VehicleCabins.StandsIn(world, self) == vehicle) return Sit(ref p, self, world, vehicle, cabin);
            if (!world.HasComponent<SimTransform>(vehicle)) return NodeStatus.Failure;
            var local = VehicleCabins.ToLocal(world, vehicle, world.GetComponentRO<SimTransform>(self).Position);
            if (!VehicleCabins.NearestDoor(VehicleCabins.DoorsOf(world, vehicle, cabin), local, Vector2.Zero, out var door)) return NodeStatus.Failure;
            float speed = p.Speed > 0f ? p.Speed : EmbarkNodes.DefaultSpeed;
            float toOutside = Flat(local, door.Outside);
            if (toOutside > NearDoorM || !Standing(world, vehicle))
            {
                // an ordinary walk to the door's outside, sent again when the vehicle moved on
                ref readonly var v = ref world.GetComponentRO<SimTransform>(vehicle);
                var there = v.Position.AsVector3 + Vector3.Transform(door.Outside, v.Rotation);
                if (toOutside <= NearDoorM) { LocomotionMoveTo.Stop(world, self); p.Walking = 0; return NodeStatus.Running; }   // it has not stopped yet: wait beside it
                if (p.Walking != 0 && Vector3.Distance(there, p.WalkTo) <= EmbarkNodes.RewalkMetres)
                {
                    if (LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return NodeStatus.Running;
                    if (p.Walks >= EmbarkNodes.MaxWalks) { p.Walks = 0; p.Walking = 0; return NodeStatus.Failure; }
                }
                if (!LocomotionMoveTo.Issue(world, self, there, speed, NearDoorM * 0.6f, onSurface: true, source: MoveSource.Embark)) return NodeStatus.Failure;
                if (p.Walking == 0 || Vector3.Distance(there, p.WalkTo) <= EmbarkNodes.RewalkMetres) p.Walks++;
                p.Walking = 1;
                p.WalkTo = there;
                return NodeStatus.Running;
            }
            p.Walking = 0; p.Walks = 0;
            bool open = Opened(world, self, vehicle, in door);
            bool inDoorway = ClearThrough(in door, local, door.Outside, door.Inside, VehicleCabins.OutsideM, VehicleCabins.InsideM);
            return Walk(world, self, vehicle, open && inDoorway ? door.Inside : door.Outside, speed) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;
        }

        /// <summary>One tick of sitting down: beside the nearest free seat, then the boarding action; no free seat ⇒ clear of the doors, standing (Success).</summary>
        internal static unsafe NodeStatus Sit(ref EmbarkNodeParams p, Entity self, EntityRepository world, Entity vehicle, FramePieces cabin)
        {
            var local = world.GetComponentRO<Aboard>(self).Local;
            if (VehicleCabins.NearestFreeSeat(world, vehicle, local, out var seat) < 0)
            {
                var spot = new Vector3(cabin.Max.X * 0.55f - (cabin.Max.X - cabin.Min.X) * 0.7f * (HashShare(self)), 0f, local.Z);   // along the aisle, each man his own place
                return Flat(local, spot) <= 0.8f ? NodeStatus.Success : Walk(world, self, vehicle, spot, AislePace);
            }
            var beside = new Vector3(seat.X, seat.Y * 0.4f, local.Z);
            if (Flat(local, beside) > ThereM + 0.25f) return Walk(world, self, vehicle, beside, AislePace) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;
            if (!world.HasComponent<InteractionChannel>(self)) return NodeStatus.Failure;
            ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
            EmbarkNodes.Start(world, self, ref channel, BehaviorConstants.ActionIdEmbark);
            Unsafe.As<byte, EmbarkParams>(ref channel.Params[0]) = new EmbarkParams { VehicleEntity = vehicle, MaxBoardingRange = Embarkation.BoardingRange(world, vehicle), Role = SeatRole.Passenger };
            p.Started = channel.ActionInstanceId;
            return NodeStatus.Running;
        }

        /// <summary>One tick of leaving: up from the seat, to the door (the one away from <paramref name="fire"/>, a direction in the vehicle's frame; zero = the nearest), the door open, out. Success once he is
        /// outside.</summary>
        internal static NodeStatus Leave(ref DisembarkNodeParams p, Entity self, EntityRepository world, Entity vehicle, FramePieces cabin, Vector2 fire)
        {
            if (world.HasComponent<IsEmbarkedTag>(self)) return Rise(ref p, self, world);
            var local = world.GetComponentRO<Aboard>(self).Local;
            if (!VehicleCabins.NearestDoor(VehicleCabins.DoorsOf(world, vehicle, cabin), local, fire, out var door)) return NodeStatus.Failure;
            bool open = Standing(world, vehicle) && Opened(world, self, vehicle, in door);
            bool inDoorway = ClearThrough(in door, local, door.Inside, door.Outside, VehicleCabins.InsideM, VehicleCabins.OutsideM);
            if (!open || !inDoorway) return Walk(world, self, vehicle, door.Inside, AislePace) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;
            // out; once outside he walks on to his own place clear of the door (StepClear): the next one needs the doorway
            var outward = Vector3.Normalize(new Vector3(door.Outside.X - door.Inside.X, door.Outside.Y - door.Inside.Y, 0f));
            ref readonly var at = ref world.GetComponentRO<SimTransform>(vehicle);
            p.ClearTo = at.Position.AsVector3 + Vector3.Transform(ClearSpot(in door, HashShare(self)), at.Rotation);
            p.Clear = 1;
            return Walk(world, self, vehicle, door.Outside + outward * 1.2f, EmbarkNodes.DefaultSpeed) == NodeStatus.Failure ? NodeStatus.Failure : NodeStatus.Running;
        }

        /// <summary>
        /// ⭐ CE-15033 (found walking tutorial T83) — a man's own place outside, clear of <paramref name="door"/>: 2.5-5 m out and up to 4 m to either side, by his <paramref name="share"/> (0..1).
        /// 📐 Before, a walk aboard ended the moment he was outside, so the first men stopped 0.5-1 m from the door: of eight told to get off, or under machine-gun fire, three were out and the rest stood in the aisle.
        /// </summary>
        internal static Vector3 ClearSpot(in CabinDoor door, float share)
        {
            var outward = Vector3.Normalize(new Vector3(door.Outside.X - door.Inside.X, door.Outside.Y - door.Inside.Y, 0f));
            var along = new Vector3(-outward.Y, outward.X, 0f);
            float depth = share * 3f; depth -= MathF.Floor(depth);   // neighbours along the side stand at different depths
            return door.Outside + outward * (1.5f + 2.5f * depth) + along * ((share - 0.5f) * 8f);
        }

        /// <summary>⭐ CE-15033 — one tick of walking clear of the door he came out by; Success when he is there, when there is no way there, or when he left by no door.</summary>
        internal static NodeStatus StepClear(ref DisembarkNodeParams p, Entity self, EntityRepository world)
        {
            if (p.Clear == 1 && LocomotionMoveTo.Issue(world, self, p.ClearTo, EmbarkNodes.DefaultSpeed, 0.6f, onSurface: true, source: MoveSource.Embark)) { p.Clear = 2; return NodeStatus.Running; }
            if (p.Clear == 2 && LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return NodeStatus.Running;
            p.Clear = 0;
            return NodeStatus.Success;
        }

        /// <summary>Starts the stand-up (the disembark command with <c>ExitKind.StandUp</c>).</summary>
        private static unsafe NodeStatus Rise(ref DisembarkNodeParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<InteractionChannel>(self)) return NodeStatus.Failure;
            ref var channel = ref world.GetComponentRW<InteractionChannel>(self);
            EmbarkNodes.Start(world, self, ref channel, BehaviorConstants.ActionIdDisembark);
            Unsafe.As<byte, DisembarkParams>(ref channel.Params[0]) = new DisembarkParams { Exit = Fdp.Toolkit.Motion.ExitKind.StandUp };
            p.Started = channel.ActionInstanceId;
            return NodeStatus.Running;
        }

        private static NodeStatus Walk(EntityRepository world, Entity self, Entity vehicle, Vector3 local, float speed)
            => IdOf(world, vehicle) is var id && id != 0 ? LocomotionMoveTo.WalkAboard(world, self, id, local, speed, ThereM * 0.6f) : NodeStatus.Failure;

        /// <summary>
        /// True when he may step straight through the door: near the place before it, and the straight line to the place behind it passes the opening's middle part. ⛔ Not "he stands ON the
        /// place before it": in a queue he is stopped a stride short of it by the man in front, and would wait there for ever (📌 bus-stand-and-sit).
        /// </summary>
        internal static bool ClearThrough(in CabinDoor door, Vector3 local, Vector3 before, Vector3 behind, float beforeM, float behindM)
        {
            var through = Vector2.Normalize(new Vector2(behind.X - before.X, behind.Y - before.Y));
            var middle = new Vector2(before.X, before.Y) + through * beforeM;
            var d = new Vector2(local.X, local.Y) - middle;
            float along = Vector2.Dot(d, through), aside = MathF.Abs(d.X * through.Y - d.Y * through.X);
            return along > -(beforeM + 1f) && along < behindM && aside * (behindM / (behindM - along)) < 0.35f;
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y));

        private static float HashShare(Entity e) { double f = e.Index * 0.6180339887498949; return (float)(f - Math.Floor(f)); }

        // ── the two behaviours ───────────────────────────────────────────────────────────────

        [StructLayout(LayoutKind.Sequential)]
        public struct StandUpBlackboard { public DisembarkNodeParams Rise; }

        [BehaviorResolver(BehaviorNames.StandUp)]
        public static void ResolveStandUp(in NoParams authored, ref StandUpBlackboard block, EntityRepository world, Entity self)
            => block.Rise = new DisembarkNodeParams { Exit = Fdp.Toolkit.Motion.ExitKind.StandUp };

        [Behavior(BehaviorNames.StandUp, Classes = new[] { "Infantry", "SecurityForce", "Civilian" }, Params = typeof(NoParams), Categories = BehaviorCategory.AllMilitary | BehaviorCategory.Civilian,
            Description = "Stands up from its seat and stays aboard, in a vehicle men walk about in (a bus).")]
        [BTreeDefinition(BehaviorNames.StandUp, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(StandUpBlackboard))]
        public static BTreeBuilder<StandUpBlackboard, BTreeContext> BuildStandUp()
            => new BTreeBuilder<StandUpBlackboard, BTreeContext>().Action(bb => bb.Rise, EmbarkNodes.Disembark);

        [StructLayout(LayoutKind.Sequential)]
        public struct SitDownBlackboard { public EmbarkNodeParams Board; }

        [BehaviorResolver(BehaviorNames.SitDown)]
        public static void ResolveSitDown(in NoParams authored, ref SitDownBlackboard block, EntityRepository world, Entity self) => block.Board = default;

        [Behavior(BehaviorNames.SitDown, Classes = new[] { "Infantry", "SecurityForce", "Civilian" }, Params = typeof(NoParams), Categories = BehaviorCategory.AllMilitary | BehaviorCategory.Civilian,
            Description = "Takes the nearest free seat of the vehicle it stands in.")]
        [BTreeDefinition(BehaviorNames.SitDown, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(SitDownBlackboard))]
        public static BTreeBuilder<SitDownBlackboard, BTreeContext> BuildSitDown()
            => new BTreeBuilder<SitDownBlackboard, BTreeContext>().Action(bb => bb.Board, SitDown);

        /// <summary>Takes the nearest free seat of the vehicle he stands in: the boarding node, already inside. Failure when he stands in none.</summary>
        [SharedAiAction]
        public static NodeStatus SitDown(ref EmbarkNodeParams p, Entity self, EntityRepository world)
        {
            var vehicle = Inside(world, self);
            if (vehicle.IsNull) return NodeStatus.Failure;
            p.Vehicle = vehicle;
            return EmbarkNodes.Embark(ref p, self, world);
        }
    }
}
