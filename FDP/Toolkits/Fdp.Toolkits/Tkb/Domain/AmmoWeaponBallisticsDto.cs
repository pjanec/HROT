using System.ComponentModel;
using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// Ballistic profile for an ammunition round against a specific weapon system.
    /// Supports multi-instance via TkbTemplate PartId when the same ammo type
    /// has distinct profiles for different weapons.
    /// </summary>
    [TkbDescriptor("Gen.AmmoWeaponBallistics")]
    public record AmmoWeaponBallisticsDto
    {
        /// <summary>TKB GUID of the weapon this ballistic profile applies to. 0 = Generic.</summary>
        [WeaponRef]
        [Description("Weapon TKB GUID this ballistic profile applies to. 0 = Generic.")]
        public long WeaponGuid { get; init; }

        /// <summary>Projectile velocity at muzzle exit.</summary>
        [EditUnit("m/s")]
        public float MuzzleSpeed { get; init; }

        /// <summary>Base damage applied on hit.</summary>
        [Description("Base damage applied on hit.")]
        public float Damage { get; init; }

        /// <summary>
        /// ⭐ Buildings §3d P1 (R-217) — armour penetration of this round FIRED FROM this weapon, mm RHA (the same round from a
        /// longer barrel penetrates more). 0 = not stated ⇒ the next step of the lookup applies (the generic profile, then the
        /// mount's own <c>WeaponMountDto.Penetration</c>). v1 is one constant per pair; a penetration-vs-range table is later (P1c).
        /// </summary>
        [EditUnit("mm RHA")]
        [Description("Armour penetration of this round from this weapon, mm RHA. 0 = not stated.")]
        public float PenetrationMm { get; init; }

        /// <summary>
        /// ⭐ Indirect fire IF-1 (I2, IF-B; docs/designs/indirect-fire/DESIGN_Indirect_Fire.md §4) — the round's CHARGES from this weapon: one
        /// launch speed per charge, ascending (m/s). ⚠ <b>VACUUM-EQUIVALENT</b>: each is <c>v = √(g · R_max)</c> for that charge's real maximum
        /// range, so the flight (gravity, no drag) reaches the real RANGE; its time of flight is shorter than a real one (accepted, IF-B).
        /// <c>FireSolution.For</c> picks the lowest charge that reaches on the chosen arc. Empty = no charges: the mount's single
        /// <c>MuzzleVelocity</c>, as before.
        /// </summary>
        [EditUnit("m/s")]
        [Description("Launch speed per charge, ascending, vacuum-equivalent (v = sqrt(g * max range)). Empty = the mount's single muzzle velocity.")]
        public System.Collections.Generic.List<float> ChargeSpeedsMps { get; init; } = new();

        /// <summary>
        /// ⭐ SD-S7 R-2 (CE-4784; docs/designs/devices/DESIGN_Simulated_Devices.md §3.13g-B2, D-194; APPENDED) — the round's <b>G7 ballistic coefficient</b>
        /// (lb/in², as published). A HUMAN-aimed round of this ammo × weapon flies the point-mass trajectory (gravity + G7 drag, <c>PointMass</c>);
        /// 0 = not stated ⇒ it flies as every other round (D-199: AI rounds never use it).
        /// </summary>
        [EditUnit("lb/in²")]
        [Description("G7 ballistic coefficient (lb/in²). A human-aimed round flies gravity + G7 drag. 0 = not stated.")]
        public float G7Bc { get; init; }
    }
}
