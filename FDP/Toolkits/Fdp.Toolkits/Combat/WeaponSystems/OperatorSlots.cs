using System;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-11107</c> (DESIGN_Simulated_Devices D-150 as-built; user, <c>2026-12-12</c>) — the weapon SLOTS a possessed man can select, ONE rule for every host (HROT's station and the gateway's
    /// player station; formerly <c>PossessionStation.Hud.Slots</c> / <c>Resolve</c> and a copy in the gateway). Slot <c>0…n-1</c> = his own mounts (<see cref="WeaponAmmo"/>), slot
    /// <see cref="WeaponSystems.ControlledMountBase"/> + k = the k-th weapon system he controls (<see cref="WeaponSystems.Controlled"/>).
    /// <para>⭐ A man who OPERATES A STATION from a CLOSED seat (<see cref="IsEmbarkedTag.Exposed"/> == 0 — an RWS operator sits INSIDE) fires the station's weapon and nothing else: his own mounts are NOT offered and an
    /// own-mount index names the first controlled weapon (<see cref="Effective"/>). In an exposed seat (the M2 HMMWV's ring) both stay.</para>
    /// </summary>
    public static class OperatorSlots
    {
        /// <summary>The most slots a unit has.</summary>
        public const int MaxSlots = 32;

        /// <summary>Does <paramref name="unit"/> operate a station weapon from a seat that is not exposed (then his own mounts are not his to fire)?</summary>
        public static bool ClosedStationGunner(EntityRepository w, Entity unit)
            => WeaponSystems.OperatesAStation(w, unit) && w.GetComponentRO<IsEmbarkedTag>(unit).Exposed == 0;

        /// <summary>The unit's weapon list in key order (see the class summary); returns the count, at least 1 (mount 0 when there is nothing). 0 B.</summary>
        public static int Slots(EntityRepository w, Entity unit, Span<int> into)
        {
            int n = 0;
            int own = w.IsComponentTypeRegistered<WeaponAmmo>() && w.HasComponent<WeaponAmmo>(unit) ? w.GetComponentRO<WeaponAmmo>(unit).Count : 0;
            Span<Entity> weapons = stackalloc Entity[WeaponSystems.MaxControlled];
            int controlled = WeaponSystems.Controlled(w, unit, weapons);
            if (controlled > 0 && ClosedStationGunner(w, unit)) own = 0;   // ⭐ CE-11107 — a closed seat's gunner: the station's weapon only
            for (int m = 0; m < own && n < into.Length; m++) into[n++] = m;
            for (int k = 0; k < controlled && n < into.Length; k++) into[n++] = WeaponSystems.ControlledMountBase + k;
            if (n == 0 && into.Length > 0) into[n++] = 0;
            return n;
        }

        /// <summary>The entity and its own mount a slot fires: a controlled weapon's mount 0, else the unit's mount.</summary>
        public static (Entity Holder, int Mount) Resolve(EntityRepository w, Entity unit, int mount)
        {
            if (!WeaponSystems.IsControlledIndex(mount)) return (unit, mount);
            var weapon = WeaponSystems.ControlledAt(w, unit, mount);
            return weapon.IsNull ? (unit, mount) : (weapon, 0);
        }

        /// <summary>The slot a unit's order really names: a closed-seat station gunner's own-mount index (0, auto, his rifle) is the first controlled weapon; anything else as sent.</summary>
        public static int Effective(EntityRepository w, Entity unit, int mount)
        {
            if (WeaponSystems.IsControlledIndex(mount) || !ClosedStationGunner(w, unit)) return mount;
            return WeaponSystems.ControlledAt(w, unit, WeaponSystems.ControlledMountBase).IsNull ? mount : WeaponSystems.ControlledMountBase;
        }

        /// <summary>⭐ CE-1307 (one rule for every host) — the first controlled index in <paramref name="slots"/>, or -1: the slot a man who takes a seat that works a weapon starts on.</summary>
        public static int SeatDefault(ReadOnlySpan<int> slots)
        {
            for (int k = 0; k < slots.Length; k++) if (WeaponSystems.IsControlledIndex(slots[k])) return slots[k];
            return -1;
        }
    }
}
