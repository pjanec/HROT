using System.ComponentModel;
using System.Text.Json.Serialization;
using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>What a round does beyond its direct hit. 📄 docs/DESIGN_Building_Interiors.md §3k (W-1).</summary>
    public enum WarheadKind : byte
    {
        /// <summary>No explosive: the direct hit only (a bullet, a kinetic penetrator).</summary>
        Kinetic = 0,
        /// <summary>High explosive: blast and fragments.</summary>
        HighExplosive = 1,
        /// <summary>Fragmentation (a grenade): fragments first, a small blast.</summary>
        Fragmentation = 2,
        /// <summary>Shaped charge (HEAT/HEDP): the jet is the direct hit; a small blast and fragments around it.</summary>
        ShapedCharge = 3,
        /// <summary>⭐ <c>CE-3219</c> (civilians B-1, CV-6 ⓓ) — non-lethal blunt: a baton round, a stone; the hit knocks the man down.</summary>
        Blunt = 4,
        /// <summary>⭐ <c>CE-3219</c> — an irritant (tear gas): its burst leaves a cloud that irritates those inside.</summary>
        Irritant = 5,
        /// <summary>⭐ <c>CE-3219</c> — a stun grenade: one stun hit to everyone in its radius.</summary>
        Stun = 6,
        /// <summary>⭐ <c>CE-3219</c> part 3 — a smoke round: a cloud that blocks sight (<see cref="WarheadDto.CloudRadiusM"/>), no harm.</summary>
        Smoke = 7,
        /// <summary>⭐ <c>CE-4635</c> / <c>CE-4637</c> (R-3111, flame weapons F-5, F-6) — INCENDIARY: a flamethrower's fuel (its jet: <see cref="WarheadDto.FlameRangeM"/>,
        /// <see cref="WarheadDto.FlameHalfAngleDeg"/>) or a napalm bomb (its burning ellipse: <see cref="WarheadDto.AreaLengthM"/> × <see cref="WarheadDto.AreaWidthM"/>);
        /// both burn for <see cref="WarheadDto.BurnSeconds"/>. Appended.</summary>
        Incendiary = 8,
        /// <summary>⭐ <c>CE-3901</c> (flame §9 W-1) — WATER: a fire hose's or a monitor's stream — it arcs (<see cref="WarheadDto.StreamSpeedMps"/>) and cools the fire
        /// it lands on (<see cref="WarheadDto.StreamFlowLps"/> over <see cref="WarheadDto.SplashRadiusM"/>). Harms nobody. Appended.</summary>
        Water = 9,
    }

    /// <summary>When a warhead detonates. v1: impact and time (W-4); airburst is later.</summary>
    public enum FuzeKind : byte
    {
        /// <summary>On the first contact — an entity or the terrain.</summary>
        Impact = 0,
        /// <summary><see cref="WarheadDto.FuzeDelayS"/> after it is fired, or on contact if it stops first.</summary>
        Time = 1,
        /// <summary>⭐ <c>CE-2187</c> (DESIGN_Missiles_And_Ammo §3c, AD2) — a guided round bursts when it passes within
        /// <see cref="WarheadDto.ProximityFuzeM"/> of its target (or on contact): a SAM rarely strikes the hull.</summary>
        Proximity = 2,
    }

    /// <summary>
    /// ⭐⭐ Buildings programme Stage 6 (<c>CE-1032</c>, R-225 W-1) — the warhead of a MUNITION type: the TKB entry of the round
    /// (<see cref="WeaponMountDto.AmmoGuid"/>) carries it; a detonation carries only the munition's type id and every node looks the
    /// numbers up here (§3e — one source). A munition with no <see cref="WarheadDto"/> falls back to the reference library by the
    /// ammo's NAME (<c>ParameterResolver.Warhead</c>), then to none (kinetic).
    /// <para>Ranges are where the effect ENDS: blast does <see cref="BlastLethalDamage"/> inside <see cref="BlastLethalRadiusM"/>,
    /// falling to 0 at <see cref="BlastInjuryRadiusM"/>; fragments do <see cref="FragmentDamage"/> at the burst, falling to 0 at
    /// <see cref="FragmentRadiusM"/>, and each wall or body on the line takes its share (§3k W-6′, W-7′).</para>
    /// </summary>
    [TkbDescriptor("Gen.Warhead")]
    public record WarheadDto
    {
        public WarheadKind Kind { get; init; }

        [EditUnit("kg TNT")]
        [Description("Explosive mass, TNT-equivalent kg.")]
        public float ExplosiveKg { get; init; }

        [EditUnit("m")]
        [Description("Blast: full damage inside this radius.")]
        public float BlastLethalRadiusM { get; init; }

        [EditUnit("m")]
        [Description("Blast: no damage beyond this radius.")]
        public float BlastInjuryRadiusM { get; init; }

        [Description("Blast damage inside the lethal radius.")]
        public float BlastLethalDamage { get; init; }

        [EditUnit("m")]
        [Description("Fragments: no damage beyond this radius.")]
        public float FragmentRadiusM { get; init; }

        [EditUnit("mm RHA")]
        [Description("Penetration of one fragment, mm RHA (against walls and armour).")]
        public float FragmentPenetrationMm { get; init; }

        [Description("Fragment damage to a fully exposed target at the burst.")]
        public float FragmentDamage { get; init; }

        /// <summary>⭐ AE5 (DESIGN_Armour_Hit_Model §7.7) — how many fragments the casing breaks into; with it a HULL counts the
        /// fragments that strike it. 0 = not stated: a hull takes the person rule (<see cref="FragmentDamage"/>).</summary>
        [Description("Fragments the casing breaks into (a hull counts the ones that strike it). 0 = not stated.")]
        public float FragmentCount { get; init; }

        /// <summary>⭐ AE5 — the damage ONE fragment that penetrates does to a hull: the kinetic law every bullet uses
        /// (perSqrtJoule · √(½ m v₀²)).</summary>
        [Description("Damage of one penetrating fragment on a hull (the kinetic law of a bullet).")]
        public float FragmentHitDamage { get; init; }

        /// <summary>⭐ CE-3203 (DESIGN_Building_Interiors §3k.1, W-6″) — the damage ONE fragment does to a MAN at the burst's speed
        /// (woundPerSqrtJoule · √(½ m v₀²)); it falls with the fragment's speed (<see cref="FragmentDragM"/>). 0 = not stated.</summary>
        [Description("Damage of one fragment hitting a man, at the burst (falls with its speed).")]
        public float FragmentWoundDamage { get; init; }

        /// <summary>⭐ CE-3203 — the distance over which a fragment's speed falls to 1/e (drag; a heavier fragment carries further). Its
        /// per-hit damage and its penetration fall with that speed. 0 = no drag.</summary>
        [EditUnit("m")]
        [Description("Distance over which a fragment's speed falls to 1/e (drag).")]
        public float FragmentDragM { get; init; }

        public FuzeKind Fuze { get; init; }

        [EditUnit("s")]
        [Description("Time fuze: seconds from firing to detonation.")]
        public float FuzeDelayS { get; init; }

        /// <summary>⭐ <c>CE-2187</c> (§3c, AD2) — a proximity fuze's reach: the guided round bursts the tick it passes this close to its
        /// target's middle.</summary>
        [EditUnit("m")]
        [Description("Proximity fuze: bursts when the guided round passes this close to its target.")]
        public float ProximityFuzeM { get; init; }

        [Description("Fired on a high arc at a point (mortar, thrown grenade), not straight at a target.")]
        public bool Indirect { get; init; }

        /// <summary>⭐ M3 (D-C) — a TANDEM shaped charge (a precursor for reactive armour). Reads the same armour column as a single
        /// shaped charge until ERA exists (<c>ArmorModel.ArmourFor</c>). Meaningful only with <see cref="WarheadKind.ShapedCharge"/>.</summary>
        [Description("Tandem shaped charge (defeats reactive armour once ERA exists).")]
        public bool Tandem { get; init; }

        /// <summary>⭐ <c>CE-3219</c> (civilians B-1, CV-6) — how long a non-lethal warhead's effect lasts on a man (s): a <see cref="WarheadKind.Blunt"/>
        /// round's knock-down, a <see cref="WarheadKind.Stun"/> burst's stun at its centre (it falls off with the blast), an
        /// <see cref="WarheadKind.Irritant"/> cloud's irritation per pulse.</summary>
        [EditUnit("s")]
        [Description("How long a non-lethal effect lasts (s): a blunt round's knock-down, a stun burst's stun, an irritant's irritation.")]
        public float EffectSeconds { get; init; }

        /// <summary>⭐ <c>CE-3930</c> (unreal-ig's note; 🔒 user 2026-12-30: <i>"a blast pushes the men near it down for a few seconds"</i>) — how far a LETHAL burst
        /// throws a man it does not kill to the ground (m). 0 ⇒ the burst's near-miss ring, 2 × <see cref="BlastInjuryRadiusM"/> (the ring at which a burst is fire to
        /// every person, CE-4584).</summary>
        [EditUnit("m")]
        [Description("How far a lethal burst throws a man to the ground (m); 0 = twice the blast injury radius.")]
        public float KnockdownRadiusM { get; init; }

        /// <summary>⭐ <c>CE-3930</c> — how long he is down at the burst (s), falling off with distance to <see cref="Fdp.Toolkit.Combat.Systems.AreaEffectSystem.ShockRiseSeconds"/>
        /// at the ring's edge — ⛔ never shorter: the knockdown INCLUDES the shocked rise (the IG's "Getting Up — shocked", on his feet at 5.0 s). 0 ⇒ 9 s.</summary>
        [EditUnit("s")]
        [Description("How long a lethal burst keeps a man down at its centre (s); 0 = 9 s. Never less than the 5 s shocked rise.")]
        public float KnockdownSeconds { get; init; }

        /// <summary>True when the warhead has any area effect.</summary>
        [EditUnit("m")]
        [Description("⭐ CE-3219 — the cloud an Irritant or Smoke burst leaves: its radius (0 = no cloud).")]
        public float CloudRadiusM { get; init; }

        [EditUnit("m")]
        [Description("The cloud's height above the burst (0 = 3 m).")]
        public float CloudHeightM { get; init; }

        [EditUnit("s")]
        [Description("How long the cloud lasts (it thins over its last third).")]
        public float CloudSeconds { get; init; }

        /// <summary>⭐ <c>CE-4662</c> (thermal drivers TD-12) — this round's SMOKE also blocks infrared (a phosphorus screen), not only sight (a
        /// coloured signal smoke). The cloud it leaves carries it (<c>AreaEffectCloud.BlocksInfrared</c>), so an image generator knows whether a
        /// thermal sight sees through.</summary>
        [Description("The smoke also blocks thermal (infrared) sights, not only the eye (a phosphorus screen).")]
        public bool SmokeBlocksInfrared { get; init; }

        /// <summary>⭐ <c>CE-4649</c> (bows BW-9, R-3100) — this round's SHOT is silent: no report to the AI's hearing ring, no muzzle flash, no barrel heat (an
        /// arrow, a bolt). Per MUNITION, so a man with a bow AND a rifle stays loud with the rifle. Readers ask <c>Munitions.IsSilent</c>.</summary>
        [Description("The shot makes no sound the AI hears and no muzzle flash (an arrow or a bolt).")]
        public bool Silent { get; init; }

        /// <summary>⭐ CE-4635 (flame weapons F-6) — an incendiary jet's reach (m); 0 = not a jet (a napalm bomb). ⭐ CE-3926 — saved again: a stray [JsonIgnore] meant for HasAreaEffect sat above it.</summary>
        public float FlameRangeM { get; init; }
        /// <summary>⭐ CE-4635 — the jet cone's half-angle (degrees).</summary>
        public float FlameHalfAngleDeg { get; init; }
        /// <summary>⭐ CE-4635 / CE-4637 — how hard what it lights burns, 0..1 (0 ⇒ 1): the spots' <c>FireState</c> intensity, the exposure rate.</summary>
        public float FlameIntensity { get; init; }
        /// <summary>⭐ CE-4637 (flame weapons F-5) — a napalm strike's burning ellipse along the flight line: its length and width (m).</summary>
        public float AreaLengthM { get; init; }
        /// <summary>⭐ CE-4637 — the ellipse's width (m).</summary>
        public float AreaWidthM { get; init; }
        /// <summary>⭐ CE-4635 / CE-4637 — how long what it lights burns (s): a napalm spot, the burning fuel where a jet ends.</summary>
        public float BurnSeconds { get; init; }
        /// <summary>⭐ <c>CE-3901</c> (flame §9 W-3 / W-4) — a STREAM's speed at the nozzle (m/s): the stream falls on a gravity arc (<c>StreamArc</c>); 0 = a flame's
        /// straight cone (every flame munition built before §9).</summary>
        public float StreamSpeedMps { get; init; }
        /// <summary>⭐ <c>CE-3901</c> (W-5) — a water stream's flow (litres per second): the water that lands each tick (<c>FireDouseEvent.Litres</c>).</summary>
        public float StreamFlowLps { get; init; }
        /// <summary>⭐ <c>CE-3901</c> (W-5) — the radius the stream wets where it lands (m).</summary>
        public float SplashRadiusM { get; init; }

        /// <summary>⭐ <c>CE-13311</c> (Urban Incident §20.4, IR-6) — the burst IGNITES every burnable room whose volume lies within this reach (m), through the
        /// one house-fire model (<c>BuildingFires</c>); 0 = it lights no room (a grenade). Appended.</summary>
        [EditUnit("m")]
        [Description("The burst sets alight every burnable room within this distance (0 = none).")]
        public float IgnitesWithinM { get; init; }

        [JsonIgnore]   // ⭐ CE-3926 — derived, never saved (it had lost this attribute to FlameRangeM)
        public bool HasAreaEffect => BlastInjuryRadiusM > 0f || FragmentRadiusM > 0f;

        /// <summary>⭐ <c>CE-11057</c> — the burst lays a burning AREA (a napalm bomb: an incendiary with <see cref="AreaLengthM"/> × <see cref="AreaWidthM"/>).
        /// ⭐ It bursts where it lands like any area round (<c>WarheadRound.BitsOf</c>). ⛔ Not part of <see cref="HasAreaEffect"/>, which means BLAST /
        /// FRAGMENTS to its other readers (danger areas, the blast system, ammo choice).</summary>
        [JsonIgnore]
        public bool HasFireArea => Kind == WarheadKind.Incendiary && AreaLengthM > 0f && AreaWidthM > 0f;

        /// <summary>⭐ <c>CE-3219</c> part 3 — the burst leaves a gas / smoke cloud.</summary>
        [JsonIgnore]
        public bool HasCloud => CloudRadiusM > 0f && CloudSeconds > 0f && (Kind == WarheadKind.Irritant || Kind == WarheadKind.Smoke);
    }
}
