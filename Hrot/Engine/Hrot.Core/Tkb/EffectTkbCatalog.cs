using System;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// ⭐ CE-1042 E1 — the built-in realism EFFECT types (docs/DESIGN_Visual_Effects.md VE-C, VE-D): a muzzle flash, an explosion and a
    /// decal in small / medium / large, and a tracer — each a TKB type whose <see cref="EffectVisualDto"/> says how it looks. The two
    /// built-in munitions name theirs (<see cref="MunitionEffectsDto"/>); a mount that loads no ammo type (rifles, cannons today)
    /// gets the default for its calibre class (<see cref="EffectsFor"/>).
    /// <para>Effect entities are local presentation — made on every map host from the fire / hit events, never replicated or saved
    /// (VE-A, VE-B) — so these ids never reach the wire; they are still permanent like every TKB id. Hidden from the palette.</para>
    /// </summary>
    public static class EffectTkbCatalog
    {





        /// <summary>The calibre classes the default effect set is chosen by, from a round's damage per hit (or, ⭐ CE-1231, its explosive).</summary>
        public enum CalibreClass : byte { Small, Medium, Large, Huge }

        /// <summary>Below this damage per hit a round is SMALL calibre (rifles: 25).</summary>
        public const float MediumDamageFrom = 50f;

        /// <summary>From this damage per hit a round is LARGE calibre (tank guns 1100–1200, ATGM 2000; the 25 mm cannon 60 and the
        /// RPG 400 are medium).</summary>
        public const float LargeDamageFrom = 500f;

        /// <summary>⭐ CE-1231 (§11 CH-1) — from these explosive masses (kg) a burst is medium, large, huge: chosen so a round that HITS (sized by
        /// its damage) and the same round that MISSES (sized by its warhead) look alike — the 25 mm HEI (0.03 kg, damage 60) medium both ways,
        /// the RPG (0.73 kg, 400) medium, the 120 mm HEAT (1.6 kg, 1200) and the TOW (3.1 kg, 2000) large.</summary>
        public const float MediumExplosiveFromKg = 0.01f, LargeExplosiveFromKg = 1f, HugeExplosiveFromKg = 5f;

        /// <summary>⭐ CE-1231 (§11 CH-1) — the class of a burst of <paramref name="explosiveKg"/> of explosive.</summary>
        public static CalibreClass ClassOfExplosive(float explosiveKg)
            => explosiveKg >= HugeExplosiveFromKg ? CalibreClass.Huge : explosiveKg >= LargeExplosiveFromKg ? CalibreClass.Large
             : explosiveKg >= MediumExplosiveFromKg ? CalibreClass.Medium : CalibreClass.Small;

        /// <summary>The calibre class of a round with <paramref name="damagePerHit"/> (0 = unknown ⇒ small).</summary>
        public static CalibreClass ClassOf(float damagePerHit)
            => damagePerHit >= LargeDamageFrom ? CalibreClass.Large : damagePerHit >= MediumDamageFrom ? CalibreClass.Medium : CalibreClass.Small;

        /// <summary>The default effect set of a calibre class.</summary>
        public static MunitionEffectsDto DefaultFor(CalibreClass c) => c switch
        {
            CalibreClass.Huge => DefaultHuge,   // the crater
            CalibreClass.Large => DefaultLarge,
            CalibreClass.Medium => DefaultMedium,
            _ => DefaultSmall,
        };

        // ⭐ hot path (R-2084): the sets are immutable records, built ONCE — every shot asks for one (the sound's size, the flash, the decal), and a `new` per call was 56 bytes per shot
        private static readonly MunitionEffectsDto
            DefaultHuge = new() { MuzzleFlash = TkbEntityTypes.Effect_MuzzleFlashLarge, Explosion = TkbEntityTypes.Effect_ExplosionHuge, Decal = TkbEntityTypes.Effect_DecalLarge, Tracer = TkbEntityTypes.Effect_Tracer },
            DefaultLarge = new() { MuzzleFlash = TkbEntityTypes.Effect_MuzzleFlashLarge, Explosion = TkbEntityTypes.Effect_ExplosionLarge, Decal = TkbEntityTypes.Effect_DecalLarge, Tracer = TkbEntityTypes.Effect_Tracer },
            DefaultMedium = new() { MuzzleFlash = TkbEntityTypes.Effect_MuzzleFlashMedium, Explosion = TkbEntityTypes.Effect_ExplosionMedium, Decal = TkbEntityTypes.Effect_DecalMedium, Tracer = TkbEntityTypes.Effect_Tracer },
            DefaultSmall = new() { MuzzleFlash = TkbEntityTypes.Effect_MuzzleFlashSmall, Explosion = TkbEntityTypes.Effect_ExplosionSmall, Decal = TkbEntityTypes.Effect_DecalSmall },
            KineticLarge = DefaultLarge with { Explosion = TkbEntityTypes.Effect_ImpactPuffLarge, Decal = TkbEntityTypes.Effect_DecalGouge },
            KineticMedium = DefaultMedium with { Explosion = TkbEntityTypes.Effect_ImpactPuffMedium, Decal = TkbEntityTypes.Effect_DecalHoleMedium };

        /// <summary>⭐ <c>CE-4145</c> (§12 K-2, K-3) — the set of an INERT round of calibre class <paramref name="c"/>: the class's muzzle flash and tracer
        /// (K-3), but dust and a hole instead of its fireball and crater. Small is the rifle default, already dust.</summary>
        public static MunitionEffectsDto KineticFor(CalibreClass c) => c switch
        {
            CalibreClass.Large or CalibreClass.Huge => KineticLarge,
            CalibreClass.Medium => KineticMedium,
            _ => DefaultSmall,
        };

        /// <summary>⭐ <c>CE-4145</c> (§12 K-1) — a round whose ammo type the TKB KNOWS and whose warhead carries no explosive.</summary>
        public static bool IsKinetic(ITkbDatabase? tkb, long ammoType)
            => tkb != null && ammoType != 0 && tkb.TryGetByType(ammoType, out _) && ExplosiveKgOf(tkb, ammoType) <= 0f;

        /// <summary>
        /// ⭐ VE-D — the effects a round makes: its AMMO type's <see cref="MunitionEffectsDto"/> when it has one, else the default of
        /// its calibre class. The ONE answer the spawn system asks (E2).
        /// <para>⭐⭐ CE-1231 (docs/DESIGN_Visual_Effects.md §11 CH-1, R-1016) — a round that comes with NO damage (an off-target burst, any
        /// burst from another node — neither carries one — and a charge, whose mount has none) bursts and marks by its warhead's EXPLOSIVE
        /// MASS (<see cref="Fdp.Toolkit.Tkb.Parameters.ParameterResolver.Warhead(ITkbDatabase?, long, Fdp.Toolkit.Tkb.Reference.ReferenceLibrary?)"/>,
        /// the one warhead lookup); its flash and tracer stay those of its damage class. ⛔ Was: every such burst drew the 0.8 m puff — the IED,
        /// the vest, a 155 mm shell, a bomb.</para>
        /// </summary>
        public static MunitionEffectsDto EffectsFor(ITkbDatabase? tkb, long ammoType, float damagePerHit)
        {
            if (tkb != null && ammoType != 0 && tkb.TryGetByType(ammoType, out var ammo) && ammo?.GetDescriptor<MunitionEffectsDto>() is { } set)
                return set;
            // ⭐ CE-4145 (§12 K-1) — an INERT round never explodes, whatever its damage: dust and a hole (an unknown ammo keeps the damage default)
            if (damagePerHit > 0f && IsKinetic(tkb, ammoType)) return KineticFor(ClassOf(damagePerHit));
            var byDamage = DefaultFor(ClassOf(damagePerHit));
            if (damagePerHit > 0f) return byDamage;
            float kg = ExplosiveKgOf(tkb, ammoType);
            if (kg <= 0f) return byDamage;
            var burst = DefaultFor(ClassOfExplosive(kg));
            return byDamage with { Explosion = burst.Explosion, Decal = burst.Decal };
        }

        /// <summary>⭐ CE-1231 — the explosive mass (kg) of a munition's warhead; 0 when it has none (a kinetic round) or is unknown.</summary>
        public static float ExplosiveKgOf(ITkbDatabase? tkb, long ammoType)
            => tkb == null || ammoType == 0 ? 0f : Fdp.Toolkit.Tkb.Parameters.ParameterResolver.Warhead(tkb, ammoType).Warhead?.ExplosiveKg ?? 0f;

        /// <summary>The built-in effect types' looks — what <see cref="RegisterAll"/> puts in the TKB, and what
        /// <see cref="VisualOf"/> answers for a host with no TKB (the replay browser — PLAN D4).</summary>
        public static readonly System.Collections.Generic.IReadOnlyDictionary<long, (string Name, EffectVisualDto Visual)> BuiltIn =
            new System.Collections.Generic.Dictionary<long, (string, EffectVisualDto)>
            {
                [TkbEntityTypes.Effect_MuzzleFlashSmall]  = ("Muzzle flash small",  V(EffectKind.MuzzleFlash, 0.06f, 0.5f, "#FFE2A0", 0.03f)),
                [TkbEntityTypes.Effect_MuzzleFlashMedium] = ("Muzzle flash medium", V(EffectKind.MuzzleFlash, 0.10f, 1.4f, "#FFD27F", 0.05f)),
                [TkbEntityTypes.Effect_MuzzleFlashLarge]  = ("Muzzle flash large",  V(EffectKind.MuzzleFlash, 0.18f, 4.0f, "#FFC060", 0.08f)),
                [TkbEntityTypes.Effect_ExplosionSmall]    = ("Explosion small",     V(EffectKind.Explosion, 0.35f, 0.8f, "#C8B89A", 0.2f)),   // an impact puff
                [TkbEntityTypes.Effect_ExplosionMedium]   = ("Explosion medium",    V(EffectKind.Explosion, 0.9f, 5f, "#FF8A30", 0.4f)),
                [TkbEntityTypes.Effect_ExplosionLarge]    = ("Explosion large",     V(EffectKind.Explosion, 1.6f, 12f, "#FF6A20", 0.7f)),
                [TkbEntityTypes.Effect_ExplosionHuge]     = ("Explosion huge",      V(EffectKind.Explosion, 2.2f, 20f, "#F07028", 1.0f)),   // ⭐ CE-1231 — an IED, a vest, a car bomb
                [TkbEntityTypes.Effect_ImpactPuffMedium]  = ("Impact puff medium",  V(EffectKind.Explosion, 0.45f, 1.4f, "#C8B89A", 0.2f)),   // ⭐ CE-4145 — an inert 12.7 / 25 mm round: dust
                [TkbEntityTypes.Effect_ImpactPuffLarge]   = ("Impact puff large",   V(EffectKind.Explosion, 0.7f, 3f, "#B8A88A", 0.3f)),      // ⭐ CE-4145 — an APFSDS: a bigger cloud of dust
                [TkbEntityTypes.Effect_DecalSmall]        = ("Decal small",         V(EffectKind.Decal, 60f, 0.06f, "#1E1A16C0", 10f)),       // a bullet mark — ~5 cm across (CE-1336)
                [TkbEntityTypes.Effect_DecalMedium]       = ("Decal medium",        V(EffectKind.Decal, 180f, 1.8f, "#18140FD0", 30f)),
                [TkbEntityTypes.Effect_DecalLarge]        = ("Decal large",         V(EffectKind.Decal, 300f, 4.5f, "#120F0CE0", 60f)),       // a crater
                [TkbEntityTypes.Effect_DecalHoleMedium]   = ("Decal hole medium",   V(EffectKind.Decal, 60f, 0.08f, "#1E1A16C0", 10f)),      // ⭐ CE-4145 — a 12.7 mm hole, 8 cm
                [TkbEntityTypes.Effect_DecalGouge]        = ("Decal gouge",         V(EffectKind.Decal, 60f, 0.3f, "#1E1A16C0", 10f)),       // ⭐ CE-4145 — an APFSDS gouge, 30 cm
                [TkbEntityTypes.Effect_Tracer]            = ("Tracer",              V(EffectKind.Tracer, 0.25f, 0.12f, "#FFB040", 0.1f)),
                [TkbEntityTypes.Effect_Fire]              = ("Wreck fire",          V(EffectKind.Fire, 60f, 3.2f, "#FF8A2A", 15f)),          // sized for a tank, scaled by the wreck
                [TkbEntityTypes.Effect_Smoke]             = ("Wreck smoke",         V(EffectKind.Smoke, 180f, 3f, "#2E2B28B0", 60f)),
                [TkbEntityTypes.Effect_Backblast]         = ("Backblast",           V(EffectKind.Explosion, 0.8f, 2.6f, "#D8D0C0", 0.6f)),     // ⭐ CE-1090 — a dust cloud
                [TkbEntityTypes.Effect_GunBlast]          = ("Gun blast",           V(EffectKind.Explosion, 1.1f, 6.0f, "#C8BA9C", 0.8f)),
                [TkbEntityTypes.Effect_Flare]             = ("Decoy flare",         V(EffectKind.Flare, 5f, 2.2f, "#FFE9A8", 1.0f)),           // ⭐ CE-1115 — its life is the expendable's
                [TkbEntityTypes.Effect_MissileLaunchFlash] = ("Missile launch flash", V(EffectKind.MuzzleFlash, 0.6f, 2.0f, "#FFC470", 0.3f)),   // ⭐ CE-4618 — the booster's flash, bigger than a tank gun's
                [TkbEntityTypes.Effect_MissileLaunchSmoke] = ("Missile launch smoke", V(EffectKind.Smoke, 5f, 1.1f, "#D4D2CCB8", 2f)),          // ⭐ CE-4618 — the puff left at the mouth
                [TkbEntityTypes.Effect_FlameJet]          = ("Flame jet",           V(EffectKind.FlameJet, 0.25f, 1.0f, "#FF8A2A", 0f)),         // ⭐ CE-4635 — state-driven: Duration is the jet's lit window, Size its muzzle-end width
                [TkbEntityTypes.Effect_WaterStream]       = ("Water stream",        V(EffectKind.WaterStream, 0.25f, 0.18f, "#E6F2FFB0", 0f)),   // ⭐ §9.7 — state-driven; Size: the stream's width at the nozzle
                [TkbEntityTypes.Effect_ChaffCloud]        = ("Chaff cloud",         V(EffectKind.Chaff, 8f, 15f, "#8A8A84C8", 3f)),
            };

        private static EffectVisualDto V(EffectKind kind, float duration, float size, string colour, float fade)
            => new() { Kind = kind, Duration = duration, Size = size, ColorHex = colour, FadeSeconds = fade };

        /// <summary>⭐ How an effect type looks: its TKB <see cref="EffectVisualDto"/>, else the built-in one of that id; null for
        /// a type that is no effect.</summary>
        public static EffectVisualDto? VisualOf(ITkbDatabase? tkb, long effectType)
        {
            if (tkb != null && tkb.TryGetByType(effectType, out var t) && t?.GetDescriptor<EffectVisualDto>() is { } v) return v;
            return BuiltIn.TryGetValue(effectType, out var b) ? b.Visual : null;
        }

        /// <summary>Registers the effect types and the built-in munitions' effect sets. ⚠ Once per database, after
        /// <see cref="MunitionTkbCatalog.RegisterAll"/>.</summary>
        public static void RegisterAll(ITkbDatabase tkb)
        {
            if (tkb == null) throw new ArgumentNullException(nameof(tkb));
            foreach (var (type, (name, visual)) in BuiltIn)
            {
                var t = new TkbTemplate(name, type);
                t.AddDescriptor(new TkbMasterDto { CustomName = name, HideFromPalette = true });
                t.AddDescriptor(visual);
                tkb.Register(t);
            }

            // The two built-in munitions (CE-1032): a hand grenade bursts medium with no flash; the mortar bomb fires with a
            // medium flash and bursts large.
            Set(tkb, TkbEntityTypes.Munition_M67Grenade, new MunitionEffectsDto { Explosion = TkbEntityTypes.Effect_ExplosionMedium, Decal = TkbEntityTypes.Effect_DecalMedium });
            Set(tkb, TkbEntityTypes.Munition_81mmMortarHe, new MunitionEffectsDto { MuzzleFlash = TkbEntityTypes.Effect_MuzzleFlashMedium, Explosion = TkbEntityTypes.Effect_ExplosionLarge, Decal = TkbEntityTypes.Effect_DecalLarge });
            // ⭐ CE-1115 (§9 DV-1) — the expendables (backend's 6034 / 6035, BS-1 §5.4c): their release draws a moving decoy, no flash
            Set(tkb, TkbEntityTypes.Munition_Flare, new MunitionEffectsDto { Release = TkbEntityTypes.Effect_Flare });
            Set(tkb, TkbEntityTypes.Munition_Chaff, new MunitionEffectsDto { Release = TkbEntityTypes.Effect_ChaffCloud });
            // ⭐ CE-4618 (radar SAM U-2) — the SAM's launch: a booster flash at the mouth; it bursts in the air as a medium fragmentation burst (the proximity fuze)
            Set(tkb, TkbEntityTypes.Munition_RadarSamMissile, new MunitionEffectsDto { MuzzleFlash = TkbEntityTypes.Effect_MissileLaunchFlash, Explosion = TkbEntityTypes.Effect_ExplosionMedium, Decal = TkbEntityTypes.Effect_DecalMedium });
            ApplyAirMissileEffects(tkb);   // ⭐ CE-4647 (air combat AC-15 step 4)
            // ⭐ CE-4624 (minefields MS-U4, MR-17; the mockup's 3-D panel) — the mines' bursts: an AP mine a medium dust burst at the foot, an AT mine and the line
            //   charge the huge dark column (several kg of explosive); each scorches the ground under it.
            Set(tkb, TkbEntityTypes.Munition_MineAntiPersonnel, new MunitionEffectsDto { Explosion = TkbEntityTypes.Effect_ExplosionMedium, Decal = TkbEntityTypes.Effect_DecalSmall });
            Set(tkb, TkbEntityTypes.Munition_MineAntiTank, new MunitionEffectsDto { Explosion = TkbEntityTypes.Effect_ExplosionHuge, Decal = TkbEntityTypes.Effect_DecalLarge });
            Set(tkb, TkbEntityTypes.Munition_LineCharge, new MunitionEffectsDto { Explosion = TkbEntityTypes.Effect_ExplosionHuge, Decal = TkbEntityTypes.Effect_DecalLarge });
        }

        /// <summary>The air-to-air missiles (the air lane's contract ids): AIM-9X · AIM-120 · R-73 · R-77.</summary>
        public static readonly long[] AirMissileIds = { TkbEntityTypes.Munition_Aim9x, TkbEntityTypes.Munition_Aim120, TkbEntityTypes.Munition_R73, TkbEntityTypes.Munition_R77 };

        /// <summary>⭐ CE-4647 (air combat AC-15 step 4) — an air-to-air missile leaves its rail like the radar SAM leaves its tube: the booster's flash and the puff of smoke; it bursts as a medium fragmentation burst.
        /// <c>Set</c> skips an id the TKB does not hold.</summary>
        public static void ApplyAirMissileEffects(ITkbDatabase tkb)
        {
            foreach (long aam in AirMissileIds)
                Set(tkb, aam, new MunitionEffectsDto { MuzzleFlash = TkbEntityTypes.Effect_MissileLaunchFlash, Explosion = TkbEntityTypes.Effect_ExplosionMedium, Decal = TkbEntityTypes.Effect_DecalMedium });
        }

        private static void Set(ITkbDatabase tkb, long ammoType, MunitionEffectsDto set)
        {
            if (tkb.TryGetByType(ammoType, out var t) && t != null) t.AddDescriptor(set);
        }
    }
}
