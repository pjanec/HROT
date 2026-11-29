using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// Simulated devices SD-S4c (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13g D-175; user, 2026-11-28: "the weapon on the muzzle calculates the lead automatically") - THE MUSCLE'S
    /// LEAD: where to aim a STRAIGHT round so it meets a moving target. GENERALISES <c>FireProcessingSystem.LedAtAircraft</c> (CE-2183): an AIR target is led always (as before); any other
    /// target is led when the order says <see cref="AimModes.Led"/> (an operator's lock, a remote console); <see cref="AimModes.Middle"/> (every AI order) leaves a ground target's middle alone.
    /// One function called from BOTH muscle places that aim at a unit - <c>WeaponTaskDispatcherSystem</c> (the turret's pose) and <c>FireProcessingSystem</c> (the round's direction) - so
    /// the pose and the round agree by construction. The round's speed is the fired mount's / the loaded round's / the missile's own; the target's velocity is as this node knows it
    /// (<c>ReplicatedMotion</c>); the shooter's is <see cref="Inherited.Velocity"/> (the launch's own rule). Exact, not approximate: a direct round flies straight, so
    /// <see cref="TargetLead.FlightTime"/> IS its flight time. An indirect mount, a bomb or a guided round is not led here (an arc round has its fire solution, a guided round leads itself).
    /// </summary>
    public static class LeadAim
    {
        /// <summary>The point to aim at: <paramref name="aim"/> (the target's middle) unless the round is led. <paramref name="origin"/> is where the round starts (<c>ShotOrigin.From</c>).</summary>
        public static Vector3 For(EntityRepository repo, Entity shooter, Entity target, int weaponIndex, long ammoGuid, Vector3 origin, Vector3 aim, float weaponMuzzle, byte aimMode)
        {
            if (target.IsNull) return aim;
            bool led = aimMode == AimModes.Led || Fdp.Toolkit.Motion.Locomotions.InAir(repo, target);
            if (!led) return aim;
            var mount = CombatTkb.MountOf(repo, shooter, weaponIndex);
            if (mount?.Category == Fdp.Toolkit.Tkb.Domain.WeaponCategory.Bomb) return aim;
            long ammo = ammoGuid != 0 ? ammoGuid : mount != null ? unchecked((long)mount.AmmoGuid) : 0L;
            if (CombatTkb.WarheadOf(repo, ammo) is { Indirect: true }) return aim;
            var missile = CombatTkb.MissileOf(repo, ammo);
            if (missile != null && missile.Guidance != Fdp.Toolkit.Tkb.Domain.GuidanceKind.Unguided) return aim;
            float speed = missile is { SpeedMps: > 0f } ? missile.SpeedMps
                        : mount is { MuzzleVelocity: > 0f } ? mount.MuzzleVelocity
                        : weaponMuzzle;
            if (!Fdp.Toolkit.Replication.ReplicatedMotion.Of(repo, target, out _, out var targetVelocity)) return aim;
            return TargetLead.Point(origin, Inherited.Velocity(repo, shooter), speed, aim, targetVelocity);
        }
    }
}
