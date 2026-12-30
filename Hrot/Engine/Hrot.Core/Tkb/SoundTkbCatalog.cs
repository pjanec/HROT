using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// ⭐ CE-1120 (docs/designs/audio/DESIGN_FPS_Audio.md AU-5, §5) — the SOUND types, the twin of <see cref="EffectTkbCatalog"/>: each a TKB
    /// entry with its <see cref="SoundDto"/>, hidden from the palette; a munition's sounds follow its EFFECT sizes (the flash a shot draws
    /// picks its sound, the fireball a burst draws picks its bang), so what is seen and what is heard always agree.
    /// </summary>
    public static class SoundTkbCatalog
    {
        public const float CrashPitch = 0.92f, RubbleGain = 0.6f, RubbleRangeM = 60f;
        public const float FlameHoldDelayS = 0.45f, FlameHoldFadeS = 0.15f;

        /// <summary>The voice priorities (AU-7): higher keeps playing when the voices run out.</summary>
        public const byte PriorityOwn = 7, PriorityShotNear = 6, PriorityExplosion = 5, PriorityBulletPass = 4, PriorityShotFar = 3,
            PriorityImpact = 3, PriorityMoving = 2, PriorityAmbient = 1;

        /// <summary>The built-in sound types (§5): every one a generated placeholder until a file is named.</summary>
        public static readonly IReadOnlyDictionary<long, (string Name, SoundDto Sound)> BuiltIn =
            new Dictionary<long, (string, SoundDto)>
            {
                [TkbEntityTypes.Sound_ShotSmall]       = ("Sound: shot small",       S(SoundSynth.ShotSmall,       15f, SoundCategory.Weapons,    PriorityShotNear, 0f, model: "single_rifle_m4")),   // ⭐ PM-A (§2)
                [TkbEntityTypes.Sound_ShotMedium]      = ("Sound: shot medium",      S(SoundSynth.ShotMedium,      25f, SoundCategory.Weapons,    PriorityShotNear, 2f, model: "single_sniper")),
                [TkbEntityTypes.Sound_ShotLarge]       = ("Sound: shot large",       S(SoundSynth.ShotLarge,       40f, SoundCategory.Weapons,    PriorityShotNear, 4f, model: "single_tank_gun")),
                [TkbEntityTypes.Sound_ShotFarSmall]    = ("Sound: shot far small",   S(SoundSynth.ShotFarSmall,   120f, SoundCategory.Weapons,    PriorityShotFar, -4f)),
                [TkbEntityTypes.Sound_ShotFarMedium]   = ("Sound: shot far medium",  S(SoundSynth.ShotFarMedium,  150f, SoundCategory.Weapons,    PriorityShotFar, -2f)),
                [TkbEntityTypes.Sound_ShotFarLarge]    = ("Sound: shot far large",   S(SoundSynth.ShotFarLarge,   200f, SoundCategory.Weapons,    PriorityShotFar, 0f)),
                [TkbEntityTypes.Sound_ShotPistol]      = ("Sound: shot pistol",      S(SoundSynth.ShotSmall,        8f, SoundCategory.Weapons,    PriorityShotNear, -2f, model: "single_pistol")),   // ⭐ R-1066
                [TkbEntityTypes.Sound_ShotRifleAk]     = ("Sound: shot AK",          S(SoundSynth.ShotSmall,       15f, SoundCategory.Weapons,    PriorityShotNear, 0f, model: "single_rifle_ak")),
                [TkbEntityTypes.Sound_ShotHowitzer]    = ("Sound: shot howitzer",    S(SoundSynth.ShotLarge,       60f, SoundCategory.Weapons,    PriorityShotNear, 6f, model: "single_howitzer")),
                [TkbEntityTypes.Sound_Burst]           = ("Sound: burst",            S(SoundSynth.Burst,           15f, SoundCategory.Weapons,    PriorityShotNear, 0f, model: "auto_rifle_m4")),   // ⭐ PM-B
                [TkbEntityTypes.Sound_BurstRifleAk]    = ("Sound: burst AK",         S(SoundSynth.Burst,           15f, SoundCategory.Weapons,    PriorityShotNear, 0f, model: "auto_rifle_ak")),
                [TkbEntityTypes.Sound_BurstMgM240]     = ("Sound: burst MG M240",    S(SoundSynth.Burst,           20f, SoundCategory.Weapons,    PriorityShotNear, 2f, model: "auto_mg_m240")),
                [TkbEntityTypes.Sound_BurstMgHeavy]    = ("Sound: burst heavy MG",   S(SoundSynth.Burst,           30f, SoundCategory.Weapons,    PriorityShotNear, 3f, model: "auto_mg_heavy")),
                [TkbEntityTypes.Sound_BurstSmg]        = ("Sound: burst SMG",        S(SoundSynth.Burst,           10f, SoundCategory.Weapons,    PriorityShotNear, -2f, model: "auto_smg_mac10")),
                [TkbEntityTypes.Sound_BurstAutocannon] = ("Sound: burst autocannon", S(SoundSynth.Burst,           40f, SoundCategory.Weapons,    PriorityShotNear, 4f, model: "auto_autocannon")),
                [TkbEntityTypes.Sound_ExplosionSmall]  = ("Sound: explosion small",  S(SoundSynth.ExplosionSmall,  25f, SoundCategory.Explosions, PriorityExplosion, 2f, model: "single_grenade")),
                [TkbEntityTypes.Sound_ExplosionMedium] = ("Sound: explosion medium", S(SoundSynth.ExplosionMedium, 40f, SoundCategory.Explosions, PriorityExplosion, 4f, model: "single_expl_close")),
                [TkbEntityTypes.Sound_ExplosionLarge]  = ("Sound: explosion large",  S(SoundSynth.ExplosionLarge,  60f, SoundCategory.Explosions, PriorityExplosion, 6f, model: "single_expl_c4")),
                [TkbEntityTypes.Sound_ExplosionHuge]   = ("Sound: explosion huge",   S(SoundSynth.ExplosionHuge,   90f, SoundCategory.Explosions, PriorityExplosion, 8f, model: "single_expl_massive")),   // ⭐ CE-1231
                [TkbEntityTypes.Sound_BulletPass]      = ("Sound: bullet pass",      S(SoundSynth.BulletPass,       3f, SoundCategory.Impacts,    PriorityBulletPass, -2f, range: 30f)),
                [TkbEntityTypes.Sound_ImpactSoft]      = ("Sound: impact soft",      S(SoundSynth.ImpactSoft,       5f, SoundCategory.Impacts,    PriorityImpact, -6f, range: 120f)),
                [TkbEntityTypes.Sound_ImpactHard]      = ("Sound: impact hard",      S(SoundSynth.ImpactHard,       5f, SoundCategory.Impacts,    PriorityImpact, -4f, range: 200f)),
                [TkbEntityTypes.Sound_Footsteps]       = ("Sound: footsteps",        S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("dirt"))),   // ⭐ PM-F: one clip per FOOTFALL (the four takes of the ground), no longer a loop
                [TkbEntityTypes.Sound_FootStreet]      = ("Sound: footsteps street", S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("street"))),
                [TkbEntityTypes.Sound_FootMud]         = ("Sound: footsteps mud",    S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("mud"))),
                [TkbEntityTypes.Sound_FootSand]        = ("Sound: footsteps sand",   S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("sand"))),
                [TkbEntityTypes.Sound_FootMetal]       = ("Sound: footsteps metal",  S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("metal"))),
                [TkbEntityTypes.Sound_FootGlass]       = ("Sound: footsteps glass",  S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("glass"))),   // ⭐ CE-1141 — was -6 dB: "way less loud … too close to the rifle shot"
                [TkbEntityTypes.Sound_WheeledEngine]   = ("Sound: wheeled engine",   S(SoundSynth.WheeledEngine,   10f, SoundCategory.Vehicles,   PriorityMoving, -2f, loop: true, model: "engine_car_idle")),   // ⭐ PM-C: the idle loop; the run loop is WheeledRun
                [TkbEntityTypes.Sound_TrackedEngine]   = ("Sound: tracked engine",   S(SoundSynth.TrackedEngine,   15f, SoundCategory.Vehicles,   PriorityMoving, 0f, loop: true, model: "engine_tank_idle")),
                [TkbEntityTypes.Sound_Rotor]           = ("Sound: rotor",            S(SoundSynth.Rotor,           25f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, model: "engine_heli_idle")),
                [TkbEntityTypes.Sound_Jet]             = ("Sound: jet",              S(SoundSynth.Jet,             40f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, model: "jet_idle")),
                [TkbEntityTypes.Sound_WheeledRun]      = ("Sound: wheeled engine run", S(SoundSynth.WheeledEngine, 10f, SoundCategory.Vehicles, PriorityMoving, -2f, loop: true, model: "engine_car_run")),
                [TkbEntityTypes.Sound_TrackedRun]      = ("Sound: tracked engine run", S(SoundSynth.TrackedEngine, 15f, SoundCategory.Vehicles, PriorityMoving, 0f, loop: true, model: "engine_tank_run")),
                [TkbEntityTypes.Sound_RotorRun]        = ("Sound: rotor run",        S(SoundSynth.Rotor,           25f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, model: "engine_heli_run")),
                [TkbEntityTypes.Sound_JetCruise]       = ("Sound: jet cruise",       S(SoundSynth.Jet,             40f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, model: "jet_cruise")),
                [TkbEntityTypes.Sound_JetFull]         = ("Sound: jet full power",   S(SoundSynth.Jet,             40f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, model: "jet_full")),
                [TkbEntityTypes.Sound_Reload]          = ("Sound: reload",           S(SoundSynth.Reload,           1f, SoundCategory.Own,        PriorityOwn, -4f)),
                [TkbEntityTypes.Sound_EmptyClick]      = ("Sound: empty click",      S(SoundSynth.EmptyClick,       1f, SoundCategory.Own,        PriorityOwn, -6f)),
                [TkbEntityTypes.Sound_Breathing]       = ("Sound: breathing",        S(SoundSynth.Breathing,        1f, SoundCategory.Own,        PriorityOwn, -12f, loop: true)),
                [TkbEntityTypes.Sound_Door]            = ("Sound: door",             S(SoundSynth.Door,             4f, SoundCategory.Impacts,    PriorityImpact, -4f, range: 60f)),
                [TkbEntityTypes.Sound_Crash]           = ("Sound: crash",            S(SoundSynth.Crash,           12f, SoundCategory.Impacts,    PriorityImpact, 0f, range: 300f, model: "single_wall_large")),   // ⭐ CE-4600 (B-3b); PM-E: the roar
                [TkbEntityTypes.Sound_CrashRubble]     = ("Sound: crash rubble",     S(SoundSynth.Crash,           12f, SoundCategory.Impacts,    PriorityImpact, 0f, range: 300f, model: "rubble_rattle_1")),     // ⭐ PM-E: the rubble falling
                [TkbEntityTypes.Sound_Glass]           = ("Sound: glass",            S(SoundSynth.Glass,            8f, SoundCategory.Impacts,    PriorityImpact, -2f, range: 150f, model: "single_glass_break_01,single_glass_break_02,single_glass_break_03")),   // ⭐ PM-F: the three recorded breaks, rings and all   // ⭐ CE-5034
                [TkbEntityTypes.Sound_FlameRoar]       = ("Sound: flame roar",       S(SoundSynth.FlameRoar,       15f, SoundCategory.Weapons,    PriorityMoving, 0f, loop: true, model: "burst_flamethrower:hold")),   // ⭐ PM-F: the held jet (ignition and cut-off are their own clips)
                [TkbEntityTypes.Sound_FlameIgnition]   = ("Sound: flame ignition",   S(SoundSynth.FlameRoar,       15f, SoundCategory.Weapons,    PriorityMoving, 0f, model: "burst_flamethrower:ignition")),
                [TkbEntityTypes.Sound_FlameCutoff]     = ("Sound: flame cut-off",    S(SoundSynth.FlameRoar,       15f, SoundCategory.Weapons,    PriorityMoving, 0f, model: "burst_flamethrower:cutoff")),
                [TkbEntityTypes.Sound_FireBurning]     = ("Sound: fire burning",     S(SoundSynth.FlameRoar,        8f, SoundCategory.Ambient,    PriorityMoving, -6f, loop: true, range: 80f, model: "engine_fire_crackle")),   // ⭐ CE-4635 — like a heavy engine: 15 m reference
                [TkbEntityTypes.Sound_Siren]           = ("Sound: siren",            S(SoundSynth.Siren,           25f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, range: 600f)),   // ⭐ CE-13297: a generated placeholder until a file or model is named
                [TkbEntityTypes.Sound_DragonWhoosh]    = ("Sound: dragon wingbeat",  S(SoundSynth.DragonWhoosh,    20f, SoundCategory.Vehicles,   PriorityMoving, 0f, range: 400f)),       // ⭐ CE-4634
                [TkbEntityTypes.Sound_DragonRoar]      = ("Sound: dragon roar",      S(SoundSynth.DragonRoar,      40f, SoundCategory.Vehicles,   PriorityExplosion, 4f, range: 1500f)),   // ⭐ CE-4634 — heard as far as the TKB's 1.5 km
                [TkbEntityTypes.Sound_DragonDeathRoar] = ("Sound: dragon dying",     S(SoundSynth.DragonDeathRoar, 40f, SoundCategory.Vehicles,   PriorityExplosion, 4f, range: 1500f)),   // ⭐ CE-4634
                [TkbEntityTypes.Sound_Wind]            = ("Sound: wind",             S(SoundSynth.Wind,             1f, SoundCategory.Ambient,    PriorityAmbient, -14f, loop: true)),
                [TkbEntityTypes.Sound_Birds]           = ("Sound: birds",            S(SoundSynth.Birds,            1f, SoundCategory.Ambient,    PriorityAmbient, -16f, loop: true)),
                [TkbEntityTypes.Sound_Insects]         = ("Sound: insects",          S(SoundSynth.Insects,          1f, SoundCategory.Ambient,    PriorityAmbient, -20f, loop: true)),
                [TkbEntityTypes.Sound_Town]            = ("Sound: town",             S(SoundSynth.Town,             1f, SoundCategory.Ambient,    PriorityAmbient, -18f, loop: true)),
                [TkbEntityTypes.Sound_BattleRumble]    = ("Sound: battle rumble",    S(SoundSynth.BattleRumble,     1f, SoundCategory.Ambient,    PriorityAmbient, -8f, loop: true)),
            };

        /// <summary>⭐ R-1066 (§2a) — the weapon sound types: a name and the sounds of the weapons of that class (a zero field takes the ammunition's, the shooter's, then the size default). The two weapons a class
        /// has no model for (the M4 — the default —, a minigun, the M249, a shotgun, a mortar) have no type and sound as the default does.</summary>
        public static readonly IReadOnlyDictionary<long, (string Name, SoundSetDto Set)> WeaponSounds =
            new Dictionary<long, (string, SoundSetDto)>
            {
                [TkbEntityTypes.Sound_WeaponAk]         = ("Weapon sound: AK-class rifle",       new() { Shot = TkbEntityTypes.Sound_ShotRifleAk,  Burst = TkbEntityTypes.Sound_BurstRifleAk }),
                [TkbEntityTypes.Sound_WeaponMgM240]     = ("Weapon sound: M240 / PKM machine gun", new() { Burst = TkbEntityTypes.Sound_BurstMgM240 }),
                [TkbEntityTypes.Sound_WeaponMgHeavy]    = ("Weapon sound: heavy machine gun",    new() { Burst = TkbEntityTypes.Sound_BurstMgHeavy }),
                [TkbEntityTypes.Sound_WeaponSmg]        = ("Weapon sound: submachine gun",       new() { Burst = TkbEntityTypes.Sound_BurstSmg }),
                [TkbEntityTypes.Sound_WeaponAutocannon] = ("Weapon sound: autocannon",           new() { Burst = TkbEntityTypes.Sound_BurstAutocannon }),
                [TkbEntityTypes.Sound_WeaponPistol]     = ("Weapon sound: pistol",               new() { Shot = TkbEntityTypes.Sound_ShotPistol }),
                [TkbEntityTypes.Sound_WeaponSniper]     = ("Weapon sound: sniper / marksman rifle", new() { Shot = TkbEntityTypes.Sound_ShotMedium }),
                [TkbEntityTypes.Sound_WeaponHowitzer]   = ("Weapon sound: howitzer",             new() { Shot = TkbEntityTypes.Sound_ShotHowitzer }),
            };

        /// <summary>⭐ R-1066 — the built-in weapons by their <c>WeaponMountDto.WeaponType</c> name → their weapon sound type (a weapon not listed sounds as the default does).</summary>
        private static readonly Dictionary<string, long> WeaponByName = new(StringComparer.Ordinal)
        {
            ["AK_Rifle"] = TkbEntityTypes.Sound_WeaponAk,
            ["7.62mm_RWS"] = TkbEntityTypes.Sound_WeaponMgM240, ["7.62mm_coax"] = TkbEntityTypes.Sound_WeaponMgM240, ["PKM_LMG"] = TkbEntityTypes.Sound_WeaponMgM240,
            ["12.7mm_M2"] = TkbEntityTypes.Sound_WeaponMgHeavy, ["12.7mm_DShK"] = TkbEntityTypes.Sound_WeaponMgHeavy,
            ["2A14_23mm"] = TkbEntityTypes.Sound_WeaponAutocannon, ["25mm_M242"] = TkbEntityTypes.Sound_WeaponAutocannon, ["GSh-30-1 30mm"] = TkbEntityTypes.Sound_WeaponAutocannon, ["M61A1 Vulcan 20mm"] = TkbEntityTypes.Sound_WeaponAutocannon, ["GAU-8 Avenger"] = TkbEntityTypes.Sound_WeaponAutocannon,
            ["Glock17_9mm"] = TkbEntityTypes.Sound_WeaponPistol, ["9mm_pistol"] = TkbEntityTypes.Sound_WeaponPistol,
            ["M24_Sniper"] = TkbEntityTypes.Sound_WeaponSniper, ["M110_DMR"] = TkbEntityTypes.Sound_WeaponSniper, ["SVD_DMR"] = TkbEntityTypes.Sound_WeaponSniper,
            ["105mm_M119"] = TkbEntityTypes.Sound_WeaponHowitzer, ["155mm_M284"] = TkbEntityTypes.Sound_WeaponHowitzer,
        };

        /// <summary>⭐ R-1066 — the weapon sound type of a mount: its own <c>WeaponGuid</c> (a weapon TKB type a person authored) when it names one, else the built-in weapon of its <c>WeaponType</c> name, else 0. Allocation-free; resolved
        /// once per shot at queue time.</summary>
        public static long WeaponTypeOf(WeaponMountDto? mount)
        {
            if (mount == null) return 0L;
            if (mount.WeaponGuid != 0) return unchecked((long)mount.WeaponGuid);
            return mount.WeaponType.Length != 0 && WeaponByName.TryGetValue(mount.WeaponType, out long t) ? t : 0L;
        }

        private static string Takes(string ground) => $"single_foot_{ground}_01,single_foot_{ground}_02,single_foot_{ground}_03,single_foot_{ground}_04";

        private static SoundDto S(SoundSynth synth, float reference, SoundCategory category, byte priority, float db, bool loop = false, float range = 0f, string model = "", float jitter = 0f)
            => new() { Synth = synth, Model = model, PitchJitter = jitter, ReferenceM = reference, Category = category, Priority = priority, VolumeDb = db, Loop = loop, RangeM = range };

        /// <summary>How a sound type sounds: its TKB <see cref="SoundDto"/>, else the built-in one of that id; null for a type that is no sound.</summary>
        public static SoundDto? SoundOf(ITkbDatabase? tkb, long soundType)
        {
            if (soundType == 0) return null;
            if (tkb != null && tkb.TryGetByType(soundType, out var t) && t?.GetDescriptor<SoundDto>() is { } s) return s;
            return BuiltIn.TryGetValue(soundType, out var b) ? b.Sound : null;
        }

        /// <summary>
        /// ⭐ AU-5 / R-1066 (§2a) — the sounds of a SHOT: a shot's sound is its WEAPON and its AMMUNITION. Per field (<c>Shot</c>, <c>ShotFar</c>, <c>Burst</c>) the first of these that names one wins:
        /// ① the weapon's <see cref="SoundSetDto.ByAmmo"/> entry for this round · ② the weapon's own set · ③ the munition's set · ④ the shooter type's set · ⑤ by the size of the flash the shot draws
        /// (<see cref="EffectTkbCatalog.EffectsFor"/>): small, medium or large; a burst for an automatic weapon. No flash (a bomb leaving its rack) ⇒ no shot sound.
        /// </summary>
        /// <param name="weaponType">The weapon's sound type (<see cref="WeaponTypeOf(WeaponMountDto?)"/>); 0 = none.</param>
        public static (long Near, long Far, long Burst) ShotFor(ITkbDatabase? tkb, long ammoType, float damagePerHit, long shooterType = 0, long weaponType = 0)
        {
            var weapon = SetOf(tkb, weaponType);
            var pair = ByAmmo(weapon, ammoType);
            var ammo = SetOf(tkb, ammoType);
            var shooter = SetOf(tkb, shooterType);
            var flash = EffectTkbCatalog.EffectsFor(tkb, ammoType, damagePerHit).MuzzleFlash;
            var (near, far) = flash switch
            {
                TkbEntityTypes.Effect_MuzzleFlashSmall => (TkbEntityTypes.Sound_ShotSmall, TkbEntityTypes.Sound_ShotFarSmall),
                TkbEntityTypes.Effect_MuzzleFlashMedium => (TkbEntityTypes.Sound_ShotMedium, TkbEntityTypes.Sound_ShotFarMedium),
                TkbEntityTypes.Effect_MuzzleFlashLarge => (TkbEntityTypes.Sound_ShotLarge, TkbEntityTypes.Sound_ShotFarLarge),
                _ => (0L, 0L),
            };
            return (First(pair?.Shot, weapon?.Shot, ammo?.Shot, shooter?.Shot, near),
                    First(pair?.ShotFar, weapon?.ShotFar, ammo?.ShotFar, shooter?.ShotFar, far),
                    First(pair?.Burst, weapon?.Burst, ammo?.Burst, shooter?.Burst, near != 0 ? TkbEntityTypes.Sound_Burst : 0));
        }

        /// <summary>⭐ R-1066 — the weapon set's entry for this round, or null. An index loop: no enumerator.</summary>
        private static SoundByAmmoDto? ByAmmo(SoundSetDto? weapon, long ammoType)
        {
            if (weapon == null || ammoType == 0) return null;
            var list = weapon.ByAmmo;
            for (int i = 0; i < list.Count; i++) if (list[i].Ammo == ammoType) return list[i];
            return null;
        }

        private static long First(long? a, long? b, long? c, long? d, long fallback)
            => a is > 0 ? a.Value : b is > 0 ? b.Value : c is > 0 ? c.Value : d is > 0 ? d.Value : fallback;

        /// <summary>⭐ AU-5 — the bang of a DETONATION: the munition's set first, else by the size of the fireball it draws.</summary>
        public static long DetonationFor(ITkbDatabase? tkb, long ammoType, float damage)
        {
            var own = SetOf(tkb, ammoType);
            long bang = EffectTkbCatalog.EffectsFor(tkb, ammoType, damage).Explosion switch
            {
                TkbEntityTypes.Effect_ExplosionSmall or TkbEntityTypes.Effect_ImpactPuffMedium or TkbEntityTypes.Effect_ImpactPuffLarge => TkbEntityTypes.Sound_ExplosionSmall,   // ⭐ CE-4145 — an inert round's impact sounds like a rifle's, not a burst
                TkbEntityTypes.Effect_ExplosionMedium => TkbEntityTypes.Sound_ExplosionMedium,
                TkbEntityTypes.Effect_ExplosionLarge => TkbEntityTypes.Sound_ExplosionLarge,
                TkbEntityTypes.Effect_ExplosionHuge => TkbEntityTypes.Sound_ExplosionHuge,   // ⭐ CE-1231
                _ => 0L,
            };
            return Pick(own?.Detonation, bang);
        }

        /// <summary>
        /// ⭐ PM-6 / PM-7 — the loops a mover holds TOGETHER, by speed: its idle loop first, then its run loop (a jet: idle, cruise, full power). Null for a sound that is one loop. The layers are cross-faded
        /// with equal power by the mover's speed share (<see cref="LayerWeight"/>).
        /// </summary>
        public static long[]? LayersOf(long idleType) => idleType switch
        {
            TkbEntityTypes.Sound_WheeledEngine => WheeledLayers, TkbEntityTypes.Sound_TrackedEngine => TrackedLayers, TkbEntityTypes.Sound_Rotor => RotorLayers, TkbEntityTypes.Sound_Jet => JetLayers, _ => null,
        };
        private static readonly long[] WheeledLayers = { TkbEntityTypes.Sound_WheeledEngine, TkbEntityTypes.Sound_WheeledRun }, TrackedLayers = { TkbEntityTypes.Sound_TrackedEngine, TkbEntityTypes.Sound_TrackedRun }, RotorLayers = { TkbEntityTypes.Sound_Rotor, TkbEntityTypes.Sound_RotorRun }, JetLayers = { TkbEntityTypes.Sound_Jet, TkbEntityTypes.Sound_JetCruise, TkbEntityTypes.Sound_JetFull };

        /// <summary>The share (0…1 of amplitude, equal power) of layer <paramref name="i"/> of <paramref name="layers"/> at speed share <paramref name="level"/> (0 = idle … 1 = flat out).</summary>
        public static float LayerWeight(int layers, int i, float level)
        {
            float pos = Math.Clamp(level, 0f, 1f) * (layers - 1);   // 0 … layers-1
            float d = Math.Abs(pos - i);
            return d >= 1f ? 0f : MathF.Cos(d * MathF.PI / 2f);
        }

        /// <summary>⭐ AU-5 — the loop a MOVER makes: the type's set first, else by its sound class (a fixed-wing flyer ⇒ the jet).</summary>
        public static long MovingFor(ITkbDatabase? tkb, long type, SoundSourceClass cls, bool fixedWing)
        {
            var own = SetOf(tkb, type);
            long byClass = fixedWing ? TkbEntityTypes.Sound_Jet : cls switch
            {
                SoundSourceClass.Footsteps => TkbEntityTypes.Sound_Footsteps,
                SoundSourceClass.WheeledEngine => TkbEntityTypes.Sound_WheeledEngine,
                SoundSourceClass.TrackedEngine => TkbEntityTypes.Sound_TrackedEngine,
                SoundSourceClass.Rotor => TkbEntityTypes.Sound_Rotor,
                _ => 0L,
            };
            return Pick(own?.Moving, byClass);
        }

        private static long Pick(long? own, long fallback) => own is > 0 ? own.Value : fallback;

        private static SoundSetDto? SetOf(ITkbDatabase? tkb, long type)
            => type != 0 && tkb != null && tkb.TryGetByType(type, out var t) ? t?.GetDescriptor<SoundSetDto>() : null;

        /// <summary>Registers the sound types (hidden from the palette). ⚠ Once per database.</summary>
        public static void RegisterAll(ITkbDatabase tkb)
        {
            if (tkb == null) throw new ArgumentNullException(nameof(tkb));
            foreach (var (type, (name, sound)) in BuiltIn)
            {
                var t = new TkbTemplate(name, type);
                t.AddDescriptor(new TkbMasterDto { CustomName = name, HideFromPalette = true });
                t.AddDescriptor(sound);
                tkb.Register(t);
            }
            foreach (var (type, (name, set)) in WeaponSounds)   // ⭐ R-1066 — the weapon sound types (hidden, like the sounds)
            {
                var t = new TkbTemplate(name, type);
                t.AddDescriptor(new TkbMasterDto { CustomName = name, HideFromPalette = true });
                t.AddDescriptor(set);
                tkb.Register(t);
            }
        }
    }
}
