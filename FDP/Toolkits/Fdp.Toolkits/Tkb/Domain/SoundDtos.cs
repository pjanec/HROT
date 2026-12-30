using System.Collections.Generic;
using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>⭐ CE-1120 (Hrot docs/designs/audio/DESIGN_FPS_Audio.md AU-9) — the operator's volume group a sound belongs to.</summary>
    public enum SoundCategory : byte
    {
        Weapons = 0,
        Explosions = 1,
        Vehicles = 2,
        Ambient = 3,
        /// <summary>The possessed unit's own sounds (his weapon, his steps, his breathing, his reload).</summary>
        Own = 4,
        Impacts = 5,
        /// <summary>⭐ CE-2372 (AQ105 F, R-2080) — what people SAY: the squad's calls, the police commands, a crowd's chant. Appended.</summary>
        Voices = 6,
    }

    /// <summary>
    /// ⭐ CE-1120 (AU-8, R-1065) — a sound generated in code when the sound type names no model: the sounds every built-in sound has
    /// (no licence, no binary in the repository); written as <c>assets/audio/<name>.wav</c> on first use, a person replaces it by putting their own file there.
    /// </summary>
    public enum SoundSynth : byte
    {
        None = 0,
        ShotSmall, ShotMedium, ShotLarge,
        ShotFarSmall, ShotFarMedium, ShotFarLarge,
        Burst,
        ExplosionSmall, ExplosionMedium, ExplosionLarge,
        BulletPass, ImpactSoft, ImpactHard,
        Footsteps, WheeledEngine, TrackedEngine, Rotor, Jet,
        Reload, EmptyClick, Breathing, Door,
        Wind, Birds, Insects, Town, BattleRumble,
        /// <summary>⭐ CE-1231 (Hrot DESIGN_Visual_Effects §11 CH-1) — the bang of 5 kg and more (an IED, a vest, a bomb). Appended: stored values never move.</summary>
        ExplosionHuge,
        /// <summary>⭐ CE-2372 (AQ105 F) — a SHOUTED PHRASE, generated from its words and the speaker's voice (<c>VoiceTkbCatalog</c>). Appended.</summary>
        Voice,
        /// <summary>⭐ CE-4600 (B-3b, V-17) — a barrier BROKEN by a vehicle: an impact, then falling rubble. Appended.</summary>
        Crash,
        /// <summary>⭐ CE-4623 (animals AU-8) — an ANIMAL sound (a call, a bark, hooves, wings), generated from its species and line (<c>AnimalSoundCatalog</c>, ids 7800–7895). Appended.</summary>
        Animal,
        /// <summary>⭐ CE-5034 (glass windows GW-3, D-8) — a PANE SHATTERED: a sharp crack, then glass tinkling down. Appended.</summary>
        Glass,
        /// <summary>⭐ CE-4635 (flame weapons §8) — a FLAMETHROWER's roar: low rumbling noise with a hiss and a little crackle, a seamless loop held while the jet is lit. Appended.</summary>
        FlameRoar,
        /// <summary>⭐ CE-4634 (DESIGN_Dragon §8.2 S) — a DRAGON's wingbeat: one heavy whoosh of air per down-stroke. Appended.</summary>
        DragonWhoosh,
        /// <summary>⭐ CE-4634 — a DRAGON's roar: a deep growling beast's voice (on the breath, a take-off, a hit, now and then in flight). Appended.</summary>
        DragonRoar,
        /// <summary>⭐ CE-4634 — a DRAGON dying: a long roar falling away. Appended.</summary>
        DragonDeathRoar,
        /// <summary>⭐ CE-13297 — an emergency vehicle's two-tone SIREN, a seamless loop held while <c>VehicleLights</c> says it sounds. Appended.</summary>
        Siren,
    }

    /// <summary>
    /// ⭐ CE-1120 (Hrot docs/designs/audio/DESIGN_FPS_Audio.md AU-5, §5) — a SOUND TYPE's look, the twin of <see cref="EffectVisualDto"/>:
    /// what plays (a measured model, else a generated sound), how loud, how it falls off and how it loops.
    /// </summary>
    [TkbDescriptor("Sound.Clip")]
    public record SoundDto
    {
        /// <summary>The generated sound used while no file is named.</summary>
        public SoundSynth Synth { get; init; }

        /// <summary>
        /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md PM-2 / R-1064 — a measured MODEL (<c>assets/audio/models/&lt;name&gt;.json</c>) this sound is rendered from: the sound IS its model when it names one,
        /// else its <see cref="Synth"/> sound. Rendered in memory at device open, silent until ready.
        /// </summary>
        public string Model { get; init; } = "";

        /// <summary>Loudness relative to the others (dB; 0 = as authored).</summary>
        [EditUnit("dB")] public float VolumeDb { get; init; }

        /// <summary>Within this distance the sound is at full level (m); beyond it, it falls with distance.</summary>
        [EditUnit("m")] public float ReferenceM { get; init; } = 10f;

        /// <summary>Where it reaches silence (m); 0 ⇒ the source's acoustic range (the AI's hearing range, AU-4).</summary>
        [EditUnit("m")] public float RangeM { get; init; }

        /// <summary>A continuous sound (an engine, a bed) rather than a one-shot.</summary>
        public bool Loop { get; init; }

        /// <summary>A random pitch change per play (fraction), so repeats differ.</summary>
        public float PitchJitter { get; init; } = 0.05f;

        public SoundCategory Category { get; init; }

        /// <summary>Who wins when the voices run out (AU-7): higher keeps playing.</summary>
        public byte Priority { get; init; }
    }

    /// <summary>
    /// ⭐ CE-1120 (AU-5) — the sounds a munition / weapon / type makes, the twin of <see cref="MunitionEffectsDto"/>; a zero field takes
    /// the default of its class (the calibre class of the round, the sound class of the mover).
    /// </summary>
    [TkbDescriptor("Sound.Set")]
    public record SoundSetDto
    {
        public long Shot { get; init; }
        public long ShotFar { get; init; }
        public long Burst { get; init; }
        public long Detonation { get; init; }
        public long Moving { get; init; }

        /// <summary>
        /// ⭐ R-1066 (DESIGN_Procedural_Sound_Models §2a) — on a WEAPON's set: the sounds of one particular ROUND fired from it (a subsonic or suppressed round of the same gun),
        /// matched by the round's TKB type; a zero field takes the weapon's own value. Empty = the weapon sounds the same with every round (almost every weapon). Read only for a shot.
        /// </summary>
        public List<SoundByAmmoDto> ByAmmo { get; init; } = new();
    }

    /// <summary>⭐ R-1066 — one per-ammunition entry of a weapon's <see cref="SoundSetDto"/>: this round (<see cref="Ammo"/>, its TKB type) fired from this weapon sounds as named; a zero field takes the weapon's own.</summary>
    public record SoundByAmmoDto
    {
        /// <summary>The round's TKB type.</summary>
        public long Ammo { get; init; }
        public long Shot { get; init; }
        public long ShotFar { get; init; }
        public long Burst { get; init; }
    }
}
