using System.Numerics;
using Fdp.Core;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// Simulated devices SD-S4c (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13g D-175) - THE ONE RULE for what a round INHERITS from the body it leaves: extracted from the A4 block of
    /// <c>FireProcessingSystem</c> (Air Operations slice 4: an AIR-domain shooter launches with its carrier's velocity; "a ground shooter is unchanged"). The LAUNCH adds it to the round and
    /// <see cref="LeadAim"/> takes the shooter's velocity from it, so the lead and the launch cannot disagree. Today: the carrier's velocity for an AIR body, zero on the ground - a ground round
    /// does not inherit the vehicle's velocity (fire on the move is modelled by the moving dispersion, DESIGN_Missiles_And_Ammo D-L; CE-3507 would change that physics). If it ever does, only
    /// this function changes. 0 B.
    /// </summary>
    public static class Inherited
    {
        /// <summary>True with the velocity a round leaves <paramref name="body"/> with: an air-domain body that has a velocity.</summary>
        public static bool TryCarrier(EntityRepository repo, Entity body, out Vector3 velocity)
        {
            if (Fdp.Toolkit.Motion.Locomotions.InAir(repo, body) && repo.HasComponent<SimVelocity>(body))
            {
                velocity = repo.GetComponentRO<SimVelocity>(body).Linear;
                return true;
            }
            velocity = Vector3.Zero;
            return false;
        }

        /// <summary>The velocity a round inherits when <paramref name="shooter"/> fires: its body's (<see cref="HitModel.BodyOf"/> - a door gun's helicopter), or zero.</summary>
        public static Vector3 Velocity(EntityRepository repo, Entity shooter)
            => TryCarrier(repo, HitModel.BodyOf(repo, shooter), out var v) ? v : Vector3.Zero;
    }
}
