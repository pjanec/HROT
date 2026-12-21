using System;
using Fdp.Core;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13086</c> — what a drone does about its link this tick: fly on, HOLD where it is (a piloted drone's failsafe hover), come DOWN
    /// (the failsafe's end), or fly HOME (a supervised drone's last task is over).</summary>
    public enum DroneLinkAction : byte { Fly = 0, Hold = 1, Down = 2, Home = 3 }

    /// <summary>
    /// ⭐⭐ <c>CE-13086</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.2 ②, DW-23 / DW-25) — THE link-loss rule every AI drone behaviour
    /// reads, from its control model (<see cref="DroneControls.Of"/>, CE-13083) and the muscle's radio (<see cref="RadioLink"/>, CE-13077 — the brain only
    /// reads it): the link up ⇒ Fly; lost ⇒ by <see cref="DroneControlDto.OnLinkLost"/> — <b>Failsafe</b> (piloted): Hold, then Down once lost for its type's
    /// <c>FailsafeSeconds</c>; <b>LastTaskThenHome</b> (supervised): Fly on for <see cref="DroneControlDto.LastTaskSeconds"/>, then Home; <b>Continue</b>
    /// (autonomous): Fly. A drone with no station at all (no HQ named, no device flying it — an authored drone of an older scenario) is not judged:
    /// Fly, as before the radio model existed. Pure over its own components; no allocation.
    /// </summary>
    public static class DroneLinkPolicy
    {
        /// <summary>The action now; <paramref name="lostSince"/> is the caller's own state (0 = the link is up).</summary>
        public static DroneLinkAction Decide(EntityRepository world, Entity drone, ref SimInstant lostSince, double now)
        {
            bool lost = world.IsComponentTypeRegistered<RadioLink>() && world.HasComponent<RadioLink>(drone) && world.GetComponentRO<RadioLink>(drone).Lost != 0
                        && Named(world, drone);
            if (!lost) { lostSince = default; return DroneLinkAction.Fly; }
            if ((double)lostSince <= 0d) lostSince = (SimInstant)Math.Max(now, 1e-6);
            double gone = now - (double)lostSince;
            var control = DroneControls.Of(world, drone);
            switch (control.OnLinkLost)
            {
                case DroneLinkLossPolicy.Continue:
                    return DroneLinkAction.Fly;
                case DroneLinkLossPolicy.LastTaskThenHome:
                    return gone >= control.LastTaskSeconds ? DroneLinkAction.Home : DroneLinkAction.Fly;
                default:
                    return gone >= RemoteLinks.FailsafeOf(world, drone) ? DroneLinkAction.Down : DroneLinkAction.Hold;
            }
        }

        /// <summary>Does the drone NAME a station — an HQ (<see cref="DroneHqLink"/>, its post may be gone) or a device flying it? Only then is its link judged.</summary>
        public static bool Named(EntityRepository world, Entity drone)
            => world.IsComponentTypeRegistered<DroneHqLink>() && world.HasComponent<DroneHqLink>(drone)
               || !Fdp.Toolkit.Behavior.Devices.ControlledBy.Of(world, drone).IsNull;
    }
}
