using System;
using Fdp.Toolkit.Physics.BodyParts;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-2571</c> (docs/DESIGN_Injury_States.md §10, HS-1…HS-8 approved by the user 2026-12-15) — the HIT SHOCK: how long a person
    /// hit by a round is knocked down, by the ZONE it struck and by whether that zone's armour STOPPED it (a plate, a helmet — a blunt blow,
    /// no wound) or it got THROUGH (a wound). The seconds are the zone's data (<see cref="ResolvedZone.ShockSeconds"/> /
    /// <see cref="ResolvedZone.ShockStoppedSeconds"/>, per class, overridable per type — HL-12); the knockdown rides the existing
    /// <see cref="HitEffect.Impact"/> into <see cref="EffectState"/> (HS-1). Deterministic: the ±<see cref="Spread"/> comes from the hit's own
    /// numbers (HS-6), so a replay repeats it.
    /// </summary>
    public static class HitShock
    {
        /// <summary>HS-6 — the seconds vary by up to this share either way, from the hit's seed.</summary>
        public const float Spread = 0.3f;

        /// <summary>HS-3 — the armour TOOK the round when the round's chance to get through it is below this.</summary>
        public const float StoppedBelow = 0.5f;

        /// <summary>True when <paramref name="armour"/> (mm RHA, the zone's on the face entered) stopped a round of <paramref name="penetration"/>.</summary>
        public static bool ArmourTook(float armour, float penetration)
            => armour > 0f && penetration > 0f && ArmorModel.PenetrationChance(penetration, armour) < StoppedBelow;

        /// <summary>⭐ <c>CE-3931</c> (🔒 user 2026-12-30: <i>"yes, floor head torso leg, keep arm"</i>; unreal-ig's carry/get-up note F–H) — a zone shock of at least
        /// this many seconds THROWS the man down (head, torso, leg in the starters); a shorter one (the arm's 2 s) is a STAGGER with a plain quick rise.</summary>
        public const float ThrowsDownFromSeconds = 3f;

        /// <summary>True when a shock of <paramref name="baseSeconds"/> (the zone's, before the spread) throws the man down.</summary>
        public static bool ThrowsDown(float baseSeconds) => baseSeconds >= ThrowsDownFromSeconds;

        /// <summary>The knocked-down seconds for a round on <paramref name="zone"/>; 0 = no shock. <paramref name="seed"/> = the hit's own
        /// numbers (any deterministic mix of them). ⭐ <c>CE-3931</c> — a shock that THROWS him down is never shorter than the shocked rise
        /// (<see cref="Systems.AreaEffectSystem.ShockRiseSeconds"/>: he is on his feet only then, the IG's "Getting Up — shocked"); a stagger keeps its seconds.</summary>
        public static float Seconds(ResolvedZone zone, float armour, float penetration, uint seed)
        {
            float s = ArmourTook(armour, penetration) ? zone.ShockStoppedSeconds : zone.ShockSeconds;
            if (s <= 0f) return 0f;
            float spread = s * (1f + Spread * (2f * Unit(seed) - 1f));
            return ThrowsDown(s) ? MathF.Max(Systems.AreaEffectSystem.ShockRiseSeconds, spread) : spread;
        }

        /// <summary>A deterministic 0..1 from <paramref name="seed"/> (an integer hash; no Random, no allocation).</summary>
        internal static float Unit(uint seed)
        {
            uint x = seed * 0x9E3779B1u;
            x ^= x >> 15; x *= 0x85EBCA77u; x ^= x >> 13; x *= 0xC2B2AE3Du; x ^= x >> 16;
            return (x & 0xFFFFFF) / 16777215f;
        }

        /// <summary>The seed of one hit: the target, the shooter and the hit point (bit-exact), mixed.</summary>
        public static uint SeedOf(int target, int shooter, float x, float y, float z)
            => unchecked((uint)target * 73856093u ^ (uint)shooter * 19349663u ^ (uint)BitConverter.SingleToInt32Bits(x) * 83492791u
                         ^ (uint)BitConverter.SingleToInt32Bits(y) * 2654435761u ^ (uint)BitConverter.SingleToInt32Bits(z));
    }
}
