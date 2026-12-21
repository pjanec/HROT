using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Physics.BodyParts;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13084</c> — a drone's role in a strike (DW-20): any (a lone FPV — its plan follows the target's state), a STOPPER, a FINISHER.</summary>
    public enum DroneStrikeRole : byte { Any = 0, Stopper = 1, Finisher = 2 }

    /// <summary>⭐ <c>CE-13084</c> — one drone's attack: the part it aims at (<see cref="VehiclePart"/>; <see cref="NoPart"/> = the middle, a man or
    /// a target with no plan), the horizontal direction it comes IN from (from the target towards where it starts its run; zero = any), and its
    /// dive angle (degrees; 0 = the dive's own).</summary>
    public readonly struct DroneAttack
    {
        public const byte NoPart = 255;
        public readonly byte Part;
        public readonly Vector2 From;
        public readonly float DiveAngleDeg;
        public readonly bool Stops;

        public DroneAttack(byte part, Vector2 from, float diveAngleDeg, bool stops) { Part = part; From = from; DiveAngleDeg = diveAngleDeg; Stops = stops; }
        public static DroneAttack Middle => new(NoPart, Vector2.Zero, 0f, false);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13084</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.3 DW-19) — THE attack choice, pure, ONE for a lone FPV and a
    /// strike group: a MOVING vehicle (or a stopper's role) ⇒ STOP it — come in LOW from its side or rear onto the running gear on the near side, or the
    /// engine from behind; a STOPPED or immobilised one (or a finisher's role) ⇒ FINISH it — steep from above onto the engine deck. A target that is
    /// not a vehicle ⇒ its middle, the dive's own angle. Reads the target's motion and wounds only (never the world's geometry, R-2037); no
    /// allocation.
    /// <para>⚠ The dive does not take a part or a bearing yet — that is CE-13082 part 2 (backend, <c>AirAttackNodes</c>); until it lands a strike
    /// reads this plan for its ROLE and phase (stop, then finish) and every dive aims at the middle.</para>
    /// </summary>
    public static class DroneAttackPlan
    {
        /// <summary>Faster than this (m/s) a vehicle is moving · the stop's low dive (deg) · the finish's steep dive (deg) · behind it when the
        /// drone is within this cosine of its tail.</summary>
        public const float MovingMps = 1.0f, LowDiveDeg = 15f, SteepDiveDeg = 70f, BehindCos = 0.7f;

        /// <summary>The attack on <paramref name="target"/> for a drone at <paramref name="drone"/> in <paramref name="role"/>.</summary>
        public static DroneAttack For(EntityRepository world, Vector3 drone, Entity target, DroneStrikeRole role)
        {
            if (target.IsNull || !world.IsAlive(target) || !world.HasComponent<SimTransform>(target)
                || !Fdp.Toolkit.Spatial.Eqs.VehicleCover.IsVehicle(world, target)) return DroneAttack.Middle;
            ref readonly var tf = ref world.GetComponentRO<SimTransform>(target);
            Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, target, out var at, out var v);
            bool immobile = VehicleFightFromCoverNodes.Immobile(world, target);
            bool moving = !immobile && new Vector2(v.X, v.Y).Length() > MovingMps;
            var fwd3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
            var fwd = new Vector2(fwd3.X, fwd3.Y);
            if (moving) fwd = new Vector2(v.X, v.Y);
            fwd = fwd.LengthSquared() > 1e-6f ? Vector2.Normalize(fwd) : Vector2.UnitX;
            bool stop = role == DroneStrikeRole.Stopper || role == DroneStrikeRole.Any && moving;
            return Plan(fwd, new Vector2(drone.X - at.X, drone.Y - at.Y), stop);
        }

        /// <summary>The plan from the vehicle's heading <paramref name="fwd"/> (unit), the drone's offset from it, and whether it STOPS (else it finishes).</summary>
        public static DroneAttack Plan(Vector2 fwd, Vector2 toDrone, bool stop)
        {
            var side = new Vector2(-fwd.Y, fwd.X);   // its left
            var dir = toDrone.LengthSquared() > 1e-6f ? Vector2.Normalize(toDrone) : -fwd;
            if (!stop) return new DroneAttack(VehiclePart.Engine, Vector2.Zero, SteepDiveDeg, false);   // the deck, from above: the bearing does not matter
            if (Vector2.Dot(dir, -fwd) >= BehindCos)
                return new DroneAttack(VehiclePart.Engine, -fwd, LowDiveDeg, true);                    // from behind: the engine, low
            bool left = Vector2.Dot(dir, side) >= 0f;
            // the near side's running gear, from its rear quarter (never head-on, where its gun and its crew look)
            var from = Vector2.Normalize((left ? side : -side) - 0.5f * fwd);
            return new DroneAttack(left ? VehiclePart.RunningGearL : VehiclePart.RunningGearR, from, LowDiveDeg, true);
        }
    }
}
