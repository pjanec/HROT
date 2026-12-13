using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// ⭐ CE-1120 (docs/designs/audio/DESIGN_FPS_Audio.md AU-5, §5) — the SOUND types, the twin of <see cref="EffectTkbCatalog"/>: each a TKB
    /// entry with its <see cref="SoundDto"/>, hidden from the palette; a munition's sounds follow its EFFECT sizes (the flash a shot draws
    /// picks its sound, the fireball a burst draws picks its bang), so what is seen and what is heard always agree.
    /// </summary>
    public static class SoundTkbCatalog
    {
        public const long ShotSmall = 7301, ShotMedium = 7302, ShotLarge = 7303;
        public const long ShotFarSmall = 7304, ShotFarMedium = 7305, ShotFarLarge = 7306;
        public const long Burst = 7307;
        public const long ExplosionSmall = 7311, ExplosionMedium = 7312, ExplosionLarge = 7313;
        /// <summary>⭐ CE-1231 (DESIGN_Visual_Effects §11 CH-1) — the bang of the huge burst (<see cref="EffectTkbCatalog.ExplosionHuge"/>).</summary>
        public const long ExplosionHuge = 7314;
        public const long BulletPass = 7321;
        public const long ImpactSoft = 7331, ImpactHard = 7332;
        public const long Footsteps = 7341, WheeledEngine = 7342, TrackedEngine = 7343, Rotor = 7344, Jet = 7345;
        public const long Reload = 7351, EmptyClick = 7352, Breathing = 7353, Door = 7354;
        /// <summary>⭐ CE-4600 (B-3b, V-17) — a wall / fence broken by a vehicle (heard as far as the AI hears it, 300 m).</summary>
        public const long Crash = 7355;
        /// <summary>⭐ PM-E — the RUBBLE that falls with a <see cref="Crash"/> (the second clip of the pair; id 7376 checked free on every branch `2026-12-12`). The crash itself plays at <see cref="CrashPitch"/>, the rubble at <see cref="RubbleGain"/> of its level — as the Unreal client mixes them.</summary>
        public const long CrashRubble = 7376;
        public const float CrashPitch = 0.92f, RubbleGain = 0.6f, RubbleRangeM = 60f;
        /// <summary>⭐ PM-F — the footsteps by the ground under the mover (<see cref="Footsteps"/> is the dirt's): street, mud, sand, metal, glass; ids 7377…7381 checked free on every branch `2026-12-12`. Each sound is the four takes of its ground, one footfall a play.</summary>
        public const long FootStreet = 7377, FootMud = 7378, FootSand = 7379, FootMetal = 7380, FootGlass = 7381;
        /// <summary>⭐ PM-F — the flamethrower's ignition (when the jet lights) and cut-off (when it goes out); the hold is <see cref="FlameRoar"/>. Ids 7382, 7383. The ignition's own length (the model's <c>ign_s</c> less <c>xfade_s</c>) is when the hold fades in.</summary>
        public const long FlameIgnition = 7382, FlameCutoff = 7383;
        public const float FlameHoldDelayS = 0.45f, FlameHoldFadeS = 0.15f;
        /// <summary>⭐ PM-F — a burning wreck / building / ground-fire spot's crackle, a loop held per spot near the ear (id 7384 checked free).</summary>
        public const long FireBurning = 7384;
        /// <summary>⭐ CE-5034 (glass windows GW-3, D-8) — a pane shattering (the AI hears it at 150 m, <c>SoundEmissionSystem</c>).</summary>
        public const long Glass = 7356;
        /// <summary>⭐ CE-4635 (flame weapons §8) — a flamethrower's roar, a LOOP held while its jet is lit (<c>SoundSources.Movers</c>); id checked free on every lane's catalogue.</summary>
        public const long FlameRoar = 7357;
        /// <summary>⭐ CE-4634 (DESIGN_Dragon §8.2 S) — a dragon's wingbeat whoosh, its roar, its dying roar (one-shots, <c>SoundSources.Dragons</c>); ids checked free on every lane's catalogue `2026-11-19`.</summary>
        public const long DragonWhoosh = 7358, DragonRoar = 7359, DragonDeathRoar = 7360;
        /// <summary>⭐ PM-B (R-1065 design §2) — the automatic weapons' ROUND + TAIL sounds, each a measured model (rounds played per shot event, the tail when the rounds stop): a weapon's <c>SoundSetDto.Burst</c> names one;
        /// ids 7366…7370 checked free on every branch's catalogue `2026-12-12`. 7307 (<see cref="Burst"/>) is the default (the M4).</summary>
        public const long BurstRifleAk = 7366, BurstMgM240 = 7367, BurstMgHeavy = 7368, BurstSmg = 7369, BurstAutocannon = 7370;
        /// <summary>⭐ PM-C (PM-6, PM-7) — the RUN loops of the movers (a mover holds its idle loop and its run loop, gains by speed): wheeled, tracked, rotor; and the jet's cruise and full-power loops
        /// (the jet's idle is <see cref="Jet"/>). Ids 7371…7375 checked free on every branch `2026-12-12`.</summary>
        public const long WheeledRun = 7371, TrackedRun = 7372, RotorRun = 7373, JetCruise = 7374, JetFull = 7375;
        /// <summary>⭐ R-1066 (§2a) — the single SHOTS of the weapons that have their own model: a pistol, an AK-class rifle, a howitzer (a sniper's is <see cref="ShotMedium"/>, already <c>single_sniper</c>). Ids 7385…7387 checked free on every branch `2026-12-13`.</summary>
        public const long ShotPistol = 7385, ShotRifleAk = 7386, ShotHowitzer = 7387;
        /// <summary>⭐ R-1066 (§2a) — the WEAPON sound types: a hidden TKB type per weapon class, each carrying the <see cref="SoundSetDto"/> (its shot and its burst) of the weapons of that class; a mount names one by
        /// <c>WeaponGuid</c> or, for the built-in weapons, by its <c>WeaponType</c> name (<see cref="WeaponTypeOf(WeaponMountDto?)"/>). Ids 7388…7395 checked free on every branch `2026-12-13`.</summary>
        public const long WeaponAk = 7388, WeaponMgM240 = 7389, WeaponMgHeavy = 7390, WeaponSmg = 7391, WeaponAutocannon = 7392, WeaponPistol = 7393, WeaponSniper = 7394, WeaponHowitzer = 7395;
        public const long Wind = 7361, Birds = 7362, Insects = 7363, Town = 7364, BattleRumble = 7365;

        /// <summary>The voice priorities (AU-7): higher keeps playing when the voices run out.</summary>
        public const byte PriorityOwn = 7, PriorityShotNear = 6, PriorityExplosion = 5, PriorityBulletPass = 4, PriorityShotFar = 3,
            PriorityImpact = 3, PriorityMoving = 2, PriorityAmbient = 1;

        /// <summary>The built-in sound types (§5): every one a generated placeholder until a file is named.</summary>
        public static readonly IReadOnlyDictionary<long, (string Name, SoundDto Sound)> BuiltIn =
            new Dictionary<long, (string, SoundDto)>
            {
                [ShotSmall]       = ("Sound: shot small",       S(SoundSynth.ShotSmall,       15f, SoundCategory.Weapons,    PriorityShotNear, 0f, model: "single_rifle_m4")),   // ⭐ PM-A (§2)
                [ShotMedium]      = ("Sound: shot medium",      S(SoundSynth.ShotMedium,      25f, SoundCategory.Weapons,    PriorityShotNear, 2f, model: "single_sniper")),
                [ShotLarge]       = ("Sound: shot large",       S(SoundSynth.ShotLarge,       40f, SoundCategory.Weapons,    PriorityShotNear, 4f, model: "single_tank_gun")),
                [ShotFarSmall]    = ("Sound: shot far small",   S(SoundSynth.ShotFarSmall,   120f, SoundCategory.Weapons,    PriorityShotFar, -4f)),
                [ShotFarMedium]   = ("Sound: shot far medium",  S(SoundSynth.ShotFarMedium,  150f, SoundCategory.Weapons,    PriorityShotFar, -2f)),
                [ShotFarLarge]    = ("Sound: shot far large",   S(SoundSynth.ShotFarLarge,   200f, SoundCategory.Weapons,    PriorityShotFar, 0f)),
                [ShotPistol]      = ("Sound: shot pistol",      S(SoundSynth.ShotSmall,        8f, SoundCategory.Weapons,    PriorityShotNear, -2f, model: "single_pistol")),   // ⭐ R-1066
                [ShotRifleAk]     = ("Sound: shot AK",          S(SoundSynth.ShotSmall,       15f, SoundCategory.Weapons,    PriorityShotNear, 0f, model: "single_rifle_ak")),
                [ShotHowitzer]    = ("Sound: shot howitzer",    S(SoundSynth.ShotLarge,       60f, SoundCategory.Weapons,    PriorityShotNear, 6f, model: "single_howitzer")),
                [Burst]           = ("Sound: burst",            S(SoundSynth.Burst,           15f, SoundCategory.Weapons,    PriorityShotNear, 0f, model: "auto_rifle_m4")),   // ⭐ PM-B
                [BurstRifleAk]    = ("Sound: burst AK",         S(SoundSynth.Burst,           15f, SoundCategory.Weapons,    PriorityShotNear, 0f, model: "auto_rifle_ak")),
                [BurstMgM240]     = ("Sound: burst MG M240",    S(SoundSynth.Burst,           20f, SoundCategory.Weapons,    PriorityShotNear, 2f, model: "auto_mg_m240")),
                [BurstMgHeavy]    = ("Sound: burst heavy MG",   S(SoundSynth.Burst,           30f, SoundCategory.Weapons,    PriorityShotNear, 3f, model: "auto_mg_heavy")),
                [BurstSmg]        = ("Sound: burst SMG",        S(SoundSynth.Burst,           10f, SoundCategory.Weapons,    PriorityShotNear, -2f, model: "auto_smg_mac10")),
                [BurstAutocannon] = ("Sound: burst autocannon", S(SoundSynth.Burst,           40f, SoundCategory.Weapons,    PriorityShotNear, 4f, model: "auto_autocannon")),
                [ExplosionSmall]  = ("Sound: explosion small",  S(SoundSynth.ExplosionSmall,  25f, SoundCategory.Explosions, PriorityExplosion, 2f, model: "single_grenade")),
                [ExplosionMedium] = ("Sound: explosion medium", S(SoundSynth.ExplosionMedium, 40f, SoundCategory.Explosions, PriorityExplosion, 4f, model: "single_expl_close")),
                [ExplosionLarge]  = ("Sound: explosion large",  S(SoundSynth.ExplosionLarge,  60f, SoundCategory.Explosions, PriorityExplosion, 6f, model: "single_expl_c4")),
                [ExplosionHuge]   = ("Sound: explosion huge",   S(SoundSynth.ExplosionHuge,   90f, SoundCategory.Explosions, PriorityExplosion, 8f, model: "single_expl_massive")),   // ⭐ CE-1231
                [BulletPass]      = ("Sound: bullet pass",      S(SoundSynth.BulletPass,       3f, SoundCategory.Impacts,    PriorityBulletPass, -2f, range: 30f)),
                [ImpactSoft]      = ("Sound: impact soft",      S(SoundSynth.ImpactSoft,       5f, SoundCategory.Impacts,    PriorityImpact, -6f, range: 120f)),
                [ImpactHard]      = ("Sound: impact hard",      S(SoundSynth.ImpactHard,       5f, SoundCategory.Impacts,    PriorityImpact, -4f, range: 200f)),
                [Footsteps]       = ("Sound: footsteps",        S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("dirt"))),   // ⭐ PM-F: one clip per FOOTFALL (the four takes of the ground), no longer a loop
                [FootStreet]      = ("Sound: footsteps street", S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("street"))),
                [FootMud]         = ("Sound: footsteps mud",    S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("mud"))),
                [FootSand]        = ("Sound: footsteps sand",   S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("sand"))),
                [FootMetal]       = ("Sound: footsteps metal",  S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("metal"))),
                [FootGlass]       = ("Sound: footsteps glass",  S(SoundSynth.Footsteps,        4f, SoundCategory.Vehicles,   PriorityMoving, -18f, jitter: 0.04f, model: Takes("glass"))),   // ⭐ CE-1141 — was -6 dB: "way less loud … too close to the rifle shot"
                [WheeledEngine]   = ("Sound: wheeled engine",   S(SoundSynth.WheeledEngine,   10f, SoundCategory.Vehicles,   PriorityMoving, -2f, loop: true, model: "engine_car_idle")),   // ⭐ PM-C: the idle loop; the run loop is WheeledRun
                [TrackedEngine]   = ("Sound: tracked engine",   S(SoundSynth.TrackedEngine,   15f, SoundCategory.Vehicles,   PriorityMoving, 0f, loop: true, model: "engine_tank_idle")),
                [Rotor]           = ("Sound: rotor",            S(SoundSynth.Rotor,           25f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, model: "engine_heli_idle")),
                [Jet]             = ("Sound: jet",              S(SoundSynth.Jet,             40f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, model: "jet_idle")),
                [WheeledRun]      = ("Sound: wheeled engine run", S(SoundSynth.WheeledEngine, 10f, SoundCategory.Vehicles, PriorityMoving, -2f, loop: true, model: "engine_car_run")),
                [TrackedRun]      = ("Sound: tracked engine run", S(SoundSynth.TrackedEngine, 15f, SoundCategory.Vehicles, PriorityMoving, 0f, loop: true, model: "engine_tank_run")),
                [RotorRun]        = ("Sound: rotor run",        S(SoundSynth.Rotor,           25f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, model: "engine_heli_run")),
                [JetCruise]       = ("Sound: jet cruise",       S(SoundSynth.Jet,             40f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, model: "jet_cruise")),
                [JetFull]         = ("Sound: jet full power",   S(SoundSynth.Jet,             40f, SoundCategory.Vehicles,   PriorityMoving, 2f, loop: true, model: "jet_full")),
                [Reload]          = ("Sound: reload",           S(SoundSynth.Reload,           1f, SoundCategory.Own,        PriorityOwn, -4f)),
                [EmptyClick]      = ("Sound: empty click",      S(SoundSynth.EmptyClick,       1f, SoundCategory.Own,        PriorityOwn, -6f)),
                [Breathing]       = ("Sound: breathing",        S(SoundSynth.Breathing,        1f, SoundCategory.Own,        PriorityOwn, -12f, loop: true)),
                [Door]            = ("Sound: door",             S(SoundSynth.Door,             4f, SoundCategory.Impacts,    PriorityImpact, -4f, range: 60f)),
                [Crash]           = ("Sound: crash",            S(SoundSynth.Crash,           12f, SoundCategory.Impacts,    PriorityImpact, 0f, range: 300f, model: "single_wall_large")),   // ⭐ CE-4600 (B-3b); PM-E: the roar
                [CrashRubble]     = ("Sound: crash rubble",     S(SoundSynth.Crash,           12f, SoundCategory.Impacts,    PriorityImpact, 0f, range: 300f, model: "rubble_rattle_1")),     // ⭐ PM-E: the rubble falling
                [Glass]           = ("Sound: glass",            S(SoundSynth.Glass,            8f, SoundCategory.Impacts,    PriorityImpact, -2f, range: 150f, model: "single_glass_break_01,single_glass_break_02,single_glass_break_03")),   // ⭐ PM-F: the three recorded breaks, rings and all   // ⭐ CE-5034
                [FlameRoar]       = ("Sound: flame roar",       S(SoundSynth.FlameRoar,       15f, SoundCategory.Weapons,    PriorityMoving, 0f, loop: true, model: "burst_flamethrower:hold")),   // ⭐ PM-F: the held jet (ignition and cut-off are their own clips)
                [FlameIgnition]   = ("Sound: flame ignition",   S(SoundSynth.FlameRoar,       15f, SoundCategory.Weapons,    PriorityMoving, 0f, model: "burst_flamethrower:ignition")),
                [FlameCutoff]     = ("Sound: flame cut-off",    S(SoundSynth.FlameRoar,       15f, SoundCategory.Weapons,    PriorityMoving, 0f, model: "burst_flamethrower:cutoff")),
                [FireBurning]     = ("Sound: fire burning",     S(SoundSynth.FlameRoar,        8f, SoundCategory.Ambient,    PriorityMoving, -6f, loop: true, range: 80f, model: "engine_fire_crackle")),   // ⭐ CE-4635 — like a heavy engine: 15 m reference
                [DragonWhoosh]    = ("Sound: dragon wingbeat",  S(SoundSynth.DragonWhoosh,    20f, SoundCategory.Vehicles,   PriorityMoving, 0f, range: 400f)),       // ⭐ CE-4634
                [DragonRoar]      = ("Sound: dragon roar",      S(SoundSynth.DragonRoar,      40f, SoundCategory.Vehicles,   PriorityExplosion, 4f, range: 1500f)),   // ⭐ CE-4634 — heard as far as the TKB's 1.5 km
                [DragonDeathRoar] = ("Sound: dragon dying",     S(SoundSynth.DragonDeathRoar, 40f, SoundCategory.Vehicles,   PriorityExplosion, 4f, range: 1500f)),   // ⭐ CE-4634
                [Wind]            = ("Sound: wind",             S(SoundSynth.Wind,             1f, SoundCategory.Ambient,    PriorityAmbient, -14f, loop: true)),
                [Birds]           = ("Sound: birds",            S(SoundSynth.Birds,            1f, SoundCategory.Ambient,    PriorityAmbient, -16f, loop: true)),
                [Insects]         = ("Sound: insects",          S(SoundSynth.Insects,          1f, SoundCategory.Ambient,    PriorityAmbient, -20f, loop: true)),
                [Town]            = ("Sound: town",             S(SoundSynth.Town,             1f, SoundCategory.Ambient,    PriorityAmbient, -18f, loop: true)),
                [BattleRumble]    = ("Sound: battle rumble",    S(SoundSynth.BattleRumble,     1f, SoundCategory.Ambient,    PriorityAmbient, -8f, loop: true)),
            };

        /// <summary>⭐ R-1066 (§2a) — the weapon sound types: a name and the sounds of the weapons of that class (a zero field takes the ammunition's, the shooter's, then the size default). The two weapons a class
        /// has no model for (the M4 — the default —, a minigun, the M249, a shotgun, a mortar) have no type and sound as the default does.</summary>
        public static readonly IReadOnlyDictionary<long, (string Name, SoundSetDto Set)> WeaponSounds =
            new Dictionary<long, (string, SoundSetDto)>
            {
                [WeaponAk]         = ("Weapon sound: AK-class rifle",       new() { Shot = ShotRifleAk,  Burst = BurstRifleAk }),
                [WeaponMgM240]     = ("Weapon sound: M240 / PKM machine gun", new() { Burst = BurstMgM240 }),
                [WeaponMgHeavy]    = ("Weapon sound: heavy machine gun",    new() { Burst = BurstMgHeavy }),
                [WeaponSmg]        = ("Weapon sound: submachine gun",       new() { Burst = BurstSmg }),
                [WeaponAutocannon] = ("Weapon sound: autocannon",           new() { Burst = BurstAutocannon }),
                [WeaponPistol]     = ("Weapon sound: pistol",               new() { Shot = ShotPistol }),
                [WeaponSniper]     = ("Weapon sound: sniper / marksman rifle", new() { Shot = ShotMedium }),
                [WeaponHowitzer]   = ("Weapon sound: howitzer",             new() { Shot = ShotHowitzer }),
            };

        /// <summary>⭐ R-1066 — the built-in weapons by their <c>WeaponMountDto.WeaponType</c> name → their weapon sound type (a weapon not listed sounds as the default does).</summary>
        private static readonly Dictionary<string, long> WeaponByName = new(StringComparer.Ordinal)
        {
            ["AK_Rifle"] = WeaponAk,
            ["7.62mm_RWS"] = WeaponMgM240, ["7.62mm_coax"] = WeaponMgM240, ["PKM_LMG"] = WeaponMgM240,
            ["12.7mm_M2"] = WeaponMgHeavy, ["12.7mm_DShK"] = WeaponMgHeavy,
            ["2A14_23mm"] = WeaponAutocannon, ["25mm_M242"] = WeaponAutocannon, ["GSh-30-1 30mm"] = WeaponAutocannon, ["M61A1 Vulcan 20mm"] = WeaponAutocannon, ["GAU-8 Avenger"] = WeaponAutocannon,
            ["Glock17_9mm"] = WeaponPistol, ["9mm_pistol"] = WeaponPistol,
            ["M24_Sniper"] = WeaponSniper, ["M110_DMR"] = WeaponSniper, ["SVD_DMR"] = WeaponSniper,
            ["105mm_M119"] = WeaponHowitzer, ["155mm_M284"] = WeaponHowitzer,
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
                EffectTkbCatalog.MuzzleFlashSmall => (ShotSmall, ShotFarSmall),
                EffectTkbCatalog.MuzzleFlashMedium => (ShotMedium, ShotFarMedium),
                EffectTkbCatalog.MuzzleFlashLarge => (ShotLarge, ShotFarLarge),
                _ => (0L, 0L),
            };
            return (First(pair?.Shot, weapon?.Shot, ammo?.Shot, shooter?.Shot, near),
                    First(pair?.ShotFar, weapon?.ShotFar, ammo?.ShotFar, shooter?.ShotFar, far),
                    First(pair?.Burst, weapon?.Burst, ammo?.Burst, shooter?.Burst, near != 0 ? Burst : 0));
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
                EffectTkbCatalog.ExplosionSmall or EffectTkbCatalog.ImpactPuffMedium or EffectTkbCatalog.ImpactPuffLarge => ExplosionSmall,   // ⭐ CE-4145 — an inert round's impact sounds like a rifle's, not a burst
                EffectTkbCatalog.ExplosionMedium => ExplosionMedium,
                EffectTkbCatalog.ExplosionLarge => ExplosionLarge,
                EffectTkbCatalog.ExplosionHuge => ExplosionHuge,   // ⭐ CE-1231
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
            WheeledEngine => WheeledLayers, TrackedEngine => TrackedLayers, Rotor => RotorLayers, Jet => JetLayers, _ => null,
        };
        private static readonly long[] WheeledLayers = { WheeledEngine, WheeledRun }, TrackedLayers = { TrackedEngine, TrackedRun }, RotorLayers = { Rotor, RotorRun }, JetLayers = { Jet, JetCruise, JetFull };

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
            long byClass = fixedWing ? Jet : cls switch
            {
                SoundSourceClass.Footsteps => Footsteps,
                SoundSourceClass.WheeledEngine => WheeledEngine,
                SoundSourceClass.TrackedEngine => TrackedEngine,
                SoundSourceClass.Rotor => Rotor,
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
