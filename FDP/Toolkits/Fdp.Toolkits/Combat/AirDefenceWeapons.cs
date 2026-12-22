using System;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐ <c>CE-2191</c> (moved here by <c>CE-2309</c>, Command Chain §8d HQ-2) — can a unit fire at an aircraft? One rule, read by the SOPs'
    /// air-defence row (<c>AirDefenceNodes.CanEngageAir</c> forwards here) and by the staff's SPOT, which flags an element <c>AirDefence</c>
    /// when one of its identified contacts can.
    /// </summary>
    public static class AirDefenceWeapons
    {
        /// <summary>The most built-in mounts looked at.</summary>
        public const int MaxMounts = 16;

        /// <summary>
        /// True when <paramref name="unit"/> carries or controls (<see cref="WeaponSystems.Controlled"/>) a weapon able to engage aircraft: a
        /// <see cref="WeaponCategory.Sam"/> launcher whose missile may be fired at the Air domain (Air or Either), or a gun whose turret
        /// elevates to <paramref name="minElevationDeg"/>. A dispenser, a rifle, an ATGM, an M2 on its 70° pintle do not count.
        /// </summary>
        public static bool CanEngageAir(EntityRepository world, Entity unit, float minElevationDeg)
        {
            if (!world.IsAlive(unit)) return false;
            for (int i = 0; i < MaxMounts; i++)
            {
                var m = CombatTkb.MountOf(world, unit, i);
                if (m == null) break;
                if (AirCapable(world, unit, m, minElevationDeg) && HasRounds(world, unit, i)) return true;   // ⭐ CE-4617 (RV-11) — an empty launcher does not count
            }
            Span<Entity> controlled = stackalloc Entity[WeaponSystems.MaxControlled];
            int n = WeaponSystems.Controlled(world, unit, controlled);
            for (int k = 0; k < n; k++)
            {
                if (WeaponSystems.IsBroken(world, controlled[k])) continue;
                var m = CombatTkb.MountOf(world, controlled[k], 0);
                if (m != null && AirCapable(world, controlled[k], m, minElevationDeg) && HasRounds(world, controlled[k], 0)) return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-4617</c> (B-3, RV-11; docs/designs/air-attack/DESIGN_Radar_SAM.md) — does mount <paramref name="mountIndex"/> of <paramref name="owner"/>
        /// have a round left: its <see cref="WeaponState.Ammo"/> (mount 0 on the owner, another on its mount child). A unit whose world keeps no
        /// weapon state for it answers true (nothing can say it is empty — the weapon brain decides, as before).
        /// </summary>
        public static bool HasRounds(EntityRepository world, Entity owner, int mountIndex)
        {
            if (!world.IsComponentTypeRegistered<WeaponState>()) return true;
            if (mountIndex == 0) return !world.HasComponent<WeaponState>(owner) || world.GetComponentRO<WeaponState>(owner).Ammo != 0;
            if (!world.IsComponentTypeRegistered<WeaponMountInfo>()) return true;
            Span<Entity> mounts = stackalloc Entity[8];
            int n = WeaponMountQuery.EnumerateMounts(world, owner, mounts);
            for (int i = 0; i < n; i++)
                if (world.HasComponent<WeaponMountInfo>(mounts[i]) && world.GetComponentRO<WeaponMountInfo>(mounts[i]).MountIndex == mountIndex)
                    return !world.HasComponent<WeaponState>(mounts[i]) || world.GetComponentRO<WeaponState>(mounts[i]).Ammo != 0;
            return true;
        }

        /// <summary>⭐ <c>CE-2436</c> AU-7 (A-10b) — inside this range (m) EVERY man fires at a drone, a rifle too (the last moments before it
        /// strikes); beyond it a rifle holds its fire (the drone gunners engage, the rest take cover). ⭐ <c>CE-13081</c> (R-4427, user `2026-12-22`,
        /// amends R-4420's 20 m): the man a drone DIVES AT may fire at it from about 50 m — the target pick already lets him fire only at a drone
        /// attacking him (<see cref="MayNotFireAtAircraft"/>); the hit chance stays low (the hit model's <c>AirFactor</c>). 📐 front-fpv-vs-rifles-share:
        /// 0 / 5 at 20 m (the riflemen never fired).</summary>
        public const float EveryoneFiresMetres = 50f;

        /// <summary>
        /// ⭐⭐ <c>CE-2436</c> AU-7 (A-10b; R-2110) — may <paramref name="unit"/> fire at a DRONE <paramref name="range"/> metres away? Beside
        /// <see cref="CanEngageAir"/> (aircraft: only a real air-defence weapon): a shotgun within its range, a machine gun or an autocannon
        /// (within its range when declared), anything <see cref="CanEngageAir"/> counts, and inside <see cref="EveryoneFiresMetres"/> any
        /// small arm. Its own mounts and the weapons it controls. Whether a round HITS stays the hit model's (<c>HitModel.ShotHitChance</c>).
        /// </summary>
        public static bool CanEngageDrone(EntityRepository world, Entity unit, float range)
        {
            if (!world.IsAlive(unit)) return false;
            for (int i = 0; i < MaxMounts; i++)
            {
                var m = CombatTkb.MountOf(world, unit, i);
                if (m == null) break;
                if (DroneCapable(world, unit, m, range, i)) return true;
            }
            Span<Entity> controlled = stackalloc Entity[WeaponSystems.MaxControlled];
            int n = WeaponSystems.Controlled(world, unit, controlled);
            for (int k = 0; k < n; k++)
            {
                if (WeaponSystems.IsBroken(world, controlled[k])) continue;
                var m = CombatTkb.MountOf(world, controlled[k], 0);
                if (m != null && DroneCapable(world, controlled[k], m, range, 0)) return true;
            }
            return false;
        }

        /// <summary>⭐ <c>CE-2529</c> — the elevation (°) a gun must reach to count as air defence when nobody names one: the SOPs' air row's
        /// (<c>EngageAircraftParams</c>) — an M2 on its 70° pintle does not count.</summary>
        public const float DefaultMinElevationDeg = 80f;

        /// <summary>
        /// ⭐ <c>CE-2436</c> AU-7 (A-10b) — may <paramref name="unit"/> fire at a drone <paramref name="range"/> metres away
        /// (<see cref="CanEngageDrone"/>)? A unit whose weapons the type does not describe (no mount data) leaves it to the weapon brain, as before.
        /// </summary>
        public static bool MayFireAtDrone(EntityRepository world, Entity unit, float range)
        {
            if (CombatTkb.MountOf(world, unit, 0) == null)
            {
                Span<Entity> controlled = stackalloc Entity[WeaponSystems.MaxControlled];
                if (WeaponSystems.Controlled(world, unit, controlled) == 0) return true;   // no weapon data: the weapon brain decides
            }
            return CanEngageDrone(world, unit, range);
        }

        /// <summary>
        /// ⭐ <c>CE-4869</c> / <c>CE-2529</c> — the ONE rule for whether <paramref name="unit"/> may fire at an AIRCRAFT <paramref name="range"/> metres
        /// away at all: a real air-defence weapon with a round left (<see cref="CanEngageAir"/>), else only what the drone rule allows at that
        /// range (<see cref="MayFireAtDrone"/>: a shotgun or an MG in range, any small arm inside <see cref="EveryoneFiresMetres"/>). The brain's
        /// air row asks it before it fires; the aim-and-fire executor asks it before a dry weapon hands an aircraft to another mount.
        /// </summary>
        public static bool MayFireAtAircraft(EntityRepository world, Entity unit, float minElevationDeg, float range)
            => CanEngageAir(world, unit, minElevationDeg) || MayFireAtDrone(world, unit, range);

        /// <summary>
        /// ⭐⭐ <c>CE-13075</c> (Drone War §6.4, R-4420) — true when <paramref name="target"/> is an AIRCRAFT that <paramref name="unit"/> may NOT fire at
        /// from where they both stand (<see cref="MayFireAtAircraft"/> at their distance). The one question every target pick asks — the brain's
        /// firefight lock and the aim-and-fire executor's re-choice alike — so no path fires at a drone the drone rule forbids. 📐 cc-battalion:
        /// the firefight lock took a recon drone 275–301 m out as its top threat and PKM men fired 99 rounds at drones 92–301 m away.
        /// </summary>
        public static bool MayNotFireAtAircraft(EntityRepository world, Entity unit, Entity target)
            => MayNotFireAtAircraft(world, unit, target, DefaultMinElevationDeg);

        /// <summary>
        /// <see cref="MayNotFireAtAircraft(EntityRepository, Entity, Entity)"/> with the elevation a gun must reach to count as air defence.
        /// ⭐⭐ <c>CE-13029</c> (DW-3, R-4420) — a DRONE (<see cref="AirThreat.Kind(EntityRepository, Entity)"/>: FPV, bomber, recon) is fired at only
        /// while it is ATTACKING him (<see cref="AirThreat.AttackingMe"/>) and inside the drone reach (<see cref="MayFireAtDrone"/>) — a recon drone
        /// never; a real air-defence weapon (<see cref="CanEngageAir"/>) keeps its own rule (it is built for this). 🔒 User, 2026-12-20: <i>"many
        /// soldiers at once firing at those drones. From quite large distance."</i>
        /// </summary>
        public static bool MayNotFireAtAircraft(EntityRepository world, Entity unit, Entity target, float minElevationDeg)
        {
            if (!Fdp.Toolkit.Motion.Locomotions.IsAircraft(world, target)
                || !world.HasComponent<SimTransform>(unit) || !world.HasComponent<SimTransform>(target)) return false;
            float range = System.Numerics.Vector3.Distance((System.Numerics.Vector3)world.GetComponentRO<SimTransform>(unit).Position,
                                                           (System.Numerics.Vector3)world.GetComponentRO<SimTransform>(target).Position);
            return MayNotFireAtAircraft(world, unit, target, minElevationDeg, range);
        }

        /// <summary>The same gate with the range as the CALLER knows it — a brain passes the distance to where it SENSED the aircraft (its memory),
        /// never the true one.</summary>
        public static bool MayNotFireAtAircraft(EntityRepository world, Entity unit, Entity target, float minElevationDeg, float range)
        {
            if (!Fdp.Toolkit.Motion.Locomotions.IsAircraft(world, target)) return false;
            if (CanEngageAir(world, unit, minElevationDeg)) return false;
            var kind = AirThreat.Kind(world, target);
            if (kind is AirThreatKind.Fpv or AirThreatKind.Bomber or AirThreatKind.Recon)
                return !(AirThreat.AttackingMe(world, unit, target) && MayFireAtDrone(world, unit, range));
            return !MayFireAtDrone(world, unit, range);
        }

        /// <summary>⭐⭐ <c>CE-13029</c> (R-4420) — a machine gun's reach against a DRONE (m): a quadcopter is a ~0.3 m target, so not the gun's ground
        /// range. 📐 cc-battalion: PKM gunners (ground range 1000 m) fired at a recon drone 275–301 m out.</summary>
        public const float MachineGunDroneMetres = 100f;

        /// <summary>
        /// ⭐ <c>CE-2436</c> AU-7 (A-10c) — is <paramref name="unit"/> one of the squad's DRONE GUNNERS (he engages a drone where the others take
        /// cover): he carries a shotgun (the anti-drone man) or a machine gun (the MG). His own mounts only.
        /// </summary>
        public static bool IsDroneGunner(EntityRepository world, Entity unit)
        {
            if (!world.IsAlive(unit)) return false;
            for (int i = 0; i < MaxMounts; i++)
            {
                var m = CombatTkb.MountOf(world, unit, i);
                if (m == null) break;
                if (m.Pellets > 1 || m.Category == WeaponCategory.MachineGun) return true;
            }
            return false;
        }

        private static bool DroneCapable(EntityRepository world, Entity owner, WeaponMountDto m, float range, int mountIndex)
        {
            if (m.Hands || m.Category.IsSelfProtection() || m.Category is WeaponCategory.Bomb or WeaponCategory.Grenade or WeaponCategory.Mortar
                or WeaponCategory.Howitzer or WeaponCategory.Atgm or WeaponCategory.TankGun) return false;
            bool inRange = m.Range <= 0f || range <= m.Range;
            if (m.Pellets > 1) return inRange;
            if (m.Category == WeaponCategory.MachineGun) return range <= MachineGunDroneMetres;   // ⭐ CE-13029 — not the ground range
            if (m.Category == WeaponCategory.Autocannon) return inRange;
            // ⭐ CE-4869 — an air-defence weapon counts only with a round left, as in CanEngageAir (RV-11): 📐 ac-sam-dodge's spent Stinger kept
            //   the gunner "able", and his rifle fired ≈47 rounds at a passing F-16
            if (AirCapable(world, owner, m, 80f)) return HasRounds(world, owner, mountIndex);
            return m.Category == WeaponCategory.SmallArms && range <= EveryoneFiresMetres;
        }

        private static bool AirCapable(EntityRepository world, Entity owner, WeaponMountDto m, float minElevationDeg)
        {
            if (m.Category.IsSelfProtection()) return false;
            if (m.Category == WeaponCategory.Sam)
                return CombatTkb.MissileOf(world, unchecked((long)m.AmmoGuid)) is not { } missile || missile.TargetDomain != TargetDomain.Ground;
            if (m.Category is not (WeaponCategory.MachineGun or WeaponCategory.Autocannon)) return false;
            return m.TurretIndex >= 0 && CombatTkb.TurretOf(world, owner, m.TurretIndex) is { } turret && turret.ElevationMaxDeg >= minElevationDeg;
        }
    }
}
