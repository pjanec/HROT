<!--STATUS
state: LIVE
updated: 2026-12-12  (PM-F footsteps, glass, fire added; wind + thunder rejected)
build-state: PM-A + R-1065 (files) + PM-B (automatic fire) + PM-C (engines, jet) + PM-D (animals) + PM-E (crash) + PM-F (footsteps, glass, fire, flamethrower) BUILT (2026-12-12, ui — see the AS BUILT sections at the end); every slice built; R-1066 (weapon + ammunition, §2a) BUILT 2026-12-13 (CE-6553)
current-answer: the whole file — §1 diagrams, §2 the model → sound-type map, §3 decisions (leans for the user's approval), §4 slices and rails
stale-below: §1 sequence diagram — SUPERSEDED by PM-A AS BUILT (R-1064: no placeholder while rendering, a model clip is silent until ready; Pump/Pick on the frame)
known-rot: none
known-conflict: none
related-designs:
  - ../../blueprints/batches/HANDOFF_UnrealIg_To_Ui_Procedural_Sound_Models.md — the dispatch of PM-A..PM-E to the ui lane (2026-12-12)
  - DESIGN_FPS_Audio.md — OWNS HROT's playback: AudioLayer, SoundMixer, Spatializer, IAudioOutput, the TKB SoundDto / SoundSetDto, the SoundSynth placeholders (AU-8). This file adds a third clip source (a measured MODEL) beside Files and Synth; the mixer, the spatial rules and the budget are unchanged
  - DESIGN_Ambience.md — the ambient beds; untouched here (no bed was modelled)
  - ../IG/DESIGN_IG_Squad_Radio.md — the Unreal IG's voices; §9 there owns the TTS radio lines (radio_lines.json) - recorded speech, not a model, and not HROT's
  - ../../DESIGN_Thermal_And_Acoustic_Sensing.md — OWNS what the AI hears (AcousticSignatureDto ranges); the models change what the OPERATOR hears, never a range
  - ../../blueprints/Architect_Question_95_Sound_Signatures_And_Lossless_Hearing.md — OPEN: a per-weapon SIM signature; a different consumer (the AI), may later read a model's band levels
-->

# Procedural sound models — HROT's sounds rendered from measured numbers *(unreal-ig, `2026-12-12`)*

🔒 User, `2026-12-12`: *"the sound samples cannot be shared publicly"* — Unreal's effects ported to HROT as code. Judged by ear against the
originals: automatic weapons *"almost cannot tell the difference"*; big bangs *"Amazing"*; explosions *"good enough"* (the C4 one); engines
*"The sounds are good"*; jets *"great"*; animals *"quite okay … usable"*; the wall breach: one variant of three good.

⭐ **What exists:** 38 models + the reference renderer in [`scripts/audio/`](../../../scripts/audio/README.md). A model is ~450–4 000 numbers
(band levels over time, rhythms, filters) measured from a recording; `render_model.py` turns it back into sound. ⛔ No audio is stored.

## 0. INVENTORY *(2026-12-12)*

| query | total | finding |
|---|---|---|
| `search_graph` Class `.*(Sound\|Audio\|Synth).*` | 67 (incl. tests, perception) | playback: `AudioLayer`, `SoundMixer`, `SoundSources`, `SoundSynthesizer`, `SoundTrack`, `IAudioOutput` (`RaylibAudioOutput`, `NullAudioOutput`, `RecordingAudioOutput`), `AudioSettings`; data: `SoundDto`, `SoundSetDto`, `AnimalSoundCatalog`; the rest is AI perception |
| `search_graph` `.*(Fft\|FFT\|Fourier\|Biquad\|Butterworth\|Lpc).*` + grep `class .*(Fft\|Fourier\|Biquad)` | 0 | ⛔ no FFT, no filter class in HROT — the port needs one small DSP kit |
| read `AudioLayer.cs:228-257` | — | ⭐ a clip is `Define(type, short[] samples, sampleRate)` ONCE per sound type, then played by alias: the model renders into exactly that call |
| read `SoundSources.Shot` (`SoundSources.cs:150-175`) | — | ⭐ a shot event arrives PER ROUND with `Automatic`; today an automatic weapon plays a burst clip at most every `BurstEvery` = 0.9 s |
| read `SoundSynthesizer.Make` | — | the placeholders: 22 050 Hz mono, one deterministic seed per `SoundSynth` |

## 1. The diagrams

```mermaid
classDiagram
    direction LR
    class SoundDto { <<existing TKB>> Files · Model NEW · Synth · VolumeDb · ReferenceM · Loop · Priority }
    class AudioLayer { <<existing>> defines clips on first use }
    class SoundSources { <<existing>> Shot · Burst · Movers }
    class SoundMixer { <<existing>> 32 voices }
    class SoundSynthesizer { <<existing>> placeholders }
    class SoundModelLibrary { <<NEW>> Load(name) · Variants(name) · Ready }
    class ModelRenderer { <<NEW pure>> Single · Auto · Engine · Voice · Jet }
    class ModelDsp { <<NEW pure>> Fft · Butter band-pass · Drive · LSF to LPC }
    class AutoFireVoice { <<NEW in SoundSources>> a round per shot event · the tail when firing stops }
    class SoundModelDto { <<NEW, JSON in assets/audio/models>> kind · bands · envelope knots · texture · rhythm · voice frames }
    AudioLayer ..> SoundModelLibrary : Model named ⇒ its rendered variants
    AudioLayer ..> SoundSynthesizer : neither Files nor Model
    SoundModelLibrary --> ModelRenderer
    SoundModelLibrary ..> SoundModelDto : reads
    ModelRenderer --> ModelDsp
    SoundSources --> AutoFireVoice
    SoundSources --> SoundMixer
    AudioLayer ..> SoundDto
```
*What the picture shows that prose hid:* the model is a third CLIP SOURCE inside `AudioLayer`'s existing define step (`Files` > `Model` > `Synth`), so the
mixer, the spatial rules, the budget and every host stay as they are. The only playback change is automatic fire (`AutoFireVoice`): it plays the model's
ROUND per shot event instead of one burst clip per 0.9 s.

```mermaid
sequenceDiagram
    participant L as AudioLayer
    participant B as SoundModelLibrary
    participant W as worker thread
    participant R as ModelRenderer
    participant O as IAudioOutput
    L->>B: the device opened: Prepare(every sound type naming a Model)
    B->>W: render each model, 4 seeds (variants)
    W->>R: Render(model, seed) → short[] at 48 kHz
    R-->>W: samples
    W-->>B: done (per model)
    Note over L,B: until a model is ready its type plays the Synth placeholder - never silence
    L->>B: first use of type 7301: Ready?
    B-->>L: 4 variants
    L->>O: Define(7301#0..3, samples, 48000)
```

```mermaid
graph TD
    subgraph every map host - unchanged wiring
      AL[AudioLayer] --> SS[SoundSources]
      SS --> MX[SoundMixer]
      MX --> OUT[IAudioOutput]
      AL -->|device open| LIB[SoundModelLibrary NEW]
      LIB -->|worker| REN[ModelRenderer NEW]
    end
    subgraph data
      JS[assets/audio/models/*.json NEW - moved from scripts/audio/models] --> LIB
      TKB[TKB SoundDto.Model NEW] --> AL
    end
    subgraph offline only - never in the build
      REC[the purchased recordings - local] -.->|scripts/audio measure| JS
      PY[render_model.py - the reference] -.->|golden band levels| RAIL[rails]
    end
```
*Caption:* the dashed edges never run in a build: the recordings and Python are only how a model is MADE and how the C# port is CHECKED. A host
without a sound device opens no device and so renders nothing (the `Silent` state of DESIGN_FPS_Audio §1).

## 2. The model → sound-type map (the starting set; TKB ids of DESIGN_FPS_Audio §5)

| sound type | model(s) | playback |
|---|---|---|
| 7301 shot small | `single_rifle_m4` (the default); 7386 `single_rifle_ak` and 7385 `single_pistol` by WEAPON (§2a) | one-shot |
| 7302 shot medium · 7303 large | `single_sniper` (also the sniper weapons' shot) · `single_tank_gun`; 7387 `single_howitzer` by weapon | one-shot |
| 7307 burst · 7366-7370 | 7307 `auto_rifle_m4` (the default) · 7366 `auto_rifle_ak` · 7367 `auto_mg_m240` · 7368 `auto_mg_heavy` · 7369 `auto_smg_mac10` · 7370 `auto_autocannon` — picked by the WEAPON (§2a) | ⭐ a ROUND per shot event + the TAIL (PM-5) |
| 7311–7313, huge | `single_grenade` · `single_expl_close` · `single_expl_c4` · `single_expl_massive` | one-shot |
| rocket launch | `single_rocket_launch` | one-shot |
| Crash (a wall / a building hit) | `single_wall_large` at pitch 0.92 + `rubble_rattle_1` at 0.6 | two clips together, as the Unreal client mixes them |
| 7341 movers: wheeled · tracked · rotor | `engine_car_*`, `engine_truck_*` · `engine_tank_*` · `engine_heli_*`; a propeller plane `engine_prop_plane` | idle + run loops cross-faded by speed (PM-6) |
| 7345 jet | `jet.py` presets: idle / cruise / full power | three loops cross-faded by speed (PM-7) |
| animals 7800–7895 | `voice_dog_small/big`, `voice_cow`, `voice_crow`, `voice_raven`, `voice_duck`, `voice_goose`, `voice_rooster`, `voice_pig_grunt/squeal` | one call per play, pitch jitter |

| 7341 footsteps | `single_foot_<dirt/street/mud/sand/metal/glass>_01..04` (metal: + rings) — by the ground under the mover, 4 takes each | ⭐ a STEP per footfall at the gait's step rate (from speed), the takes round-robin — not a loop (as PM-5's rounds) |
| 7356 glass | `single_glass_break_01..03` (+ rings: the pane's own tones) | one-shot |
| 🆕 a fire burning (a wreck, a ground fire) — no type yet | `engine_fire_crackle` (texture + pops) | a held loop while the fire burns |
| 7357 flame roar | ⭐ `burst_flamethrower` (ignition + the held jet's texture + the cut-off), from the pack's whole burst — user `2026-12-12`: "the first pair sounds good" (the steady 2.5 s loop Unreal plays "is just a flame fire") | ignition when the jet lights, the held jet, the cut-off when it stops |

Sounds with no model keep their `Synth` sound — the sound itself, not a placeholder (R-1064) — (doors, birds, insects, town, dragon). ⛔ Wind and thunder were modelled and judged unusable
(user, `2026-12-12`) — the `Synth` wind stays.

### 2a. Which sound a shot plays — weapon AND ammunition (R-1066, user `2026-12-13`) — ✅ BUILT (CE-6553)

🔒 *"i think its the combination of weapon AND ammo what determines the proper sound"* → approved lean. `SoundTkbCatalog.ShotFor(tkb, ammo, damage, shooterType, weaponType)` resolves **per field** (`Shot`, `ShotFar`, `Burst`), first hit wins:
① the weapon's set's `ByAmmo` entry for this round (`SoundByAmmoDto`: ammo TKB type + `Shot` / `ShotFar` / `Burst`) · ② the weapon's own set · ③ the ammunition's set · ④ the shooter type's set · ⑤ the generic size fallback (7301-7303, burst 7307).
⛔ No pair table: most weapons need one set, only a pair that truly differs (subsonic, a suppressor) gets a `ByAmmo` entry — ⭐ none exists in the catalogue today (no subsonic / suppressed round is registered), so the field is empty everywhere; the rails use a test TKB.

```mermaid
sequenceDiagram
    participant E as EffectSpawnSystem
    participant C as SoundTkbCatalog
    participant Ev as SoundEvents.Shot
    participant S as SoundSources
    E->>C: WeaponTypeOf(mount) once per shot: WeaponGuid, else the WeaponType NAME
    E->>Ev: Add(Shot ... ShooterType, WeaponType)
    S->>S: ShotSoundsOf: cache per (weapon, ammo, shooter, damage)
    S->>C: first call only: ShotFor(tkb, ammo, damage, shooter, weapon)
    C-->>S: (Near, Far, Burst) per field: pair, weapon, ammo, shooter, size default
```
*Caption:* the weapon is resolved ONCE per shot where the mount is already in hand (the spawner), never by the audio layer; the steady frame is one dictionary hit (zero bytes — the layer's allocation rails run with a weapon and a round).

⭐ **As built.** A weapon is a MOUNT, and the catalogue has no weapon TKB types (`WeaponGuid` is 0 on every built-in mount; the library keys weapons by `WeaponType` name), so the weapon's sound set sits on a hidden **weapon sound type** (ids 7388…7395, `SoundTkbCatalog.WeaponSounds`, registered beside the sounds); a mount names it by its own `WeaponGuid` (a weapon a person authored as a TKB type) else, for the built-ins, by its `WeaponType` name (`SoundTkbCatalog.WeaponTypeOf`, table below).
⛔ `WeaponGuid` is NOT written on the built-in mounts: it is copied into the recorded `WeaponMountInfo` component, so a sound lookup must not move world state. New sound types for the weapons' single shots: 7385 pistol (`single_pistol`), 7386 AK (`single_rifle_ak`), 7387 howitzer (`single_howitzer`; heard as far as a large shot); the sniper reuses 7302 (`single_sniper`).

| weapon sound type | its sounds | built-in weapons mapped (`WeaponType`) |
|---|---|---|
| 7388 AK-class rifle | shot 7386 · burst 7366 | `AK_Rifle` — the insurgents' rifle (`UrbanCombatTkbCatalog.AkRifle`: the rifle's numbers, named) |
| 7389 M240 / PKM MG | burst 7367 | `PKM_LMG` (infantry + insurgent machine gunners) · `7.62mm_coax` · `7.62mm_RWS` |
| 7390 heavy MG | burst 7368 | `12.7mm_M2` · `12.7mm_DShK` |
| 7391 SMG | burst 7369 | none — no SMG exists in the catalogue (the type is ready for an authored one) |
| 7392 autocannon | burst 7370 | `2A14_23mm` · `25mm_M242` · `GSh-30-1 30mm` · `M61A1 Vulcan 20mm` · `GAU-8 Avenger` |
| 7393 pistol | shot 7385 | `Glock17_9mm` · `9mm_pistol` |
| 7394 sniper / marksman | shot 7302 | `M24_Sniper` · `M110_DMR` · `SVD_DMR` |
| 7395 howitzer | shot 7387 | `105mm_M119` · `155mm_M284` |
| *(left on the default)* | 7301 / 7307 | `M4_Carbine` · `M4A1_5.56mm` · `5.56mm_rifle` (the M4 IS the default) · `M249_LMG` (5.56, no model) · `7.62mm_M134*` (no minigun model) · `M1014_Shotgun` · mortars `60/81/120mm` · tank guns (sized by their flash: 7303) · missiles, flame, dispensers |

⚠ A weapon type's sounds name a clip; the **range** a shot is heard at is unchanged (the type's firing audible range, else by the size of the near clip).

## 3. Decisions — ✅ approved by the user `2026-12-12` (R-1064), PM-2 and PM-4 as amended by them

🔒 **User, `2026-12-12` (R-1064):** *"no bought pack anytmore. HROT shoudl use synthetized sounds. No priorities, no placeholder, just the synthetized sounds. The sound samples, if needed and not yet existing, should be generated on the first run and cached for next time."* · *"yes for sure let's use HROT synthetized sounds that the handoff does not replace with better versions."*
⇒ a sound is EITHER a model OR (no model yet) a `SoundSynth` sound — that synth sound is the sound itself, not a stand-in; no `Files` source, no fallback order;
a clip is rendered in memory on a worker at start, exactly as today's `SoundSynthesizer` clips are made at device open (`AudioLayer.cs:228`); ⭐ a disk cache (outside git, keyed by model + renderer version) is added ONLY if the measured C# render time of the whole set makes start-up noticeably slower (PM-A measures it — the user's *"if needed"*); a clip not yet ready is silent.
⭐⭐ **R-1065 (user, `2026-12-12`, "confirmed") — ONE path for every clip, the generated file IS the cache.** PM-A measured ~100 ms per clip on one core
(28 singles × 4 variants = 12 s) ⇒ a cache is needed. 🔒 User: *"couldn't it be the same path that the samples are generated only if there are no already
existing samples on the disk? Could the synthetic ones be generated into the same place and with same name where the original samples would be placed?"*
⇒ every clip (model, `SoundSynth` effect, animal, voice line) has a file `assets/audio/<sound name>[_v<n>].wav` (the audio asset folder, `AudioLayer.AssetFolder`):
present ⇒ loaded through the existing `DefineFile`; absent ⇒ rendered on the worker, written (temp file + atomic rename — the NAS is shared by nodes),
then loaded. A generated file has a sidecar `.key` (model JSON hash + renderer version); a stale key ⇒ re-rendered; ⭐ a file with NO sidecar was put there
by a person (e.g. a better voice line) and is used as is, never overwritten. `assets/audio/*.wav` + `*.key` are git-ignored (no audio in git).


| # | decision | lean | rejected — one line each |
|---|---|---|---|
| **PM-1** | where the models live | **`assets/audio/models/*.json`**, moved from `scripts/audio/models` (the scripts write there) — ONE copy | two copies (scripts + assets) — they drift · embedded resources — the TKB editor could not name them |
| **PM-2** | how a sound names one | **`SoundDto.Model`** (a model name); ⛔ SUPERSEDED by R-1064: ~~the clip source order Files > Model > Synth~~ ⇒ a model when it names one, else its `Synth` sound; `Files` is no longer a source | a new `SoundSynth` member per model — 38 enum values, and every new model would need code |
| **PM-3** | sample rate | **48 kHz** for model clips (`Define` already takes the rate per clip) | 22 050 Hz like the placeholders — cuts everything above 11 kHz, where a shot's crack lives |
| **PM-4** | when to render | **on a worker thread, 4 seed variants per model**; ⛔ SUPERSEDED by R-1064: ~~at every device open, the placeholder until ready~~ ⇒ rendered in memory at start like the `SoundSynth` clips; a disk cache only if PM-A's measured render time needs one; silent until ready | at build time into WAV files — then audio files ship after all · on first use on the frame — a 50–300 ms render would hitch (hot-path rule) |
| **PM-5** | automatic fire | **round by round**: each shot event plays one round clip (6 variants, the model's round + spacing jitter are baked per variant); when a shooter's shots stop for > 2 × its spacing, the TAIL clip plays once | the burst loop every 0.9 s (today) — the user judged round-by-round "almost cannot tell the difference"; a loop cannot follow the sim's real rate or stop when firing stops |
| **PM-6** | engines | **two held loops per mover (idle, run), gains by speed share**; pitch as today (0.9 + 0.25 · speed) | one loop pitched — an idle pitched up does not sound like driving |
| **PM-7** | the jet | **three pre-rendered loops** (idle, cruise, full power) cross-faded by speed / ReferenceSpeed; direction (from the nose) left for later | the full physical model at run time — its directivity needs the aircraft's heading relative to the ear, not yet passed |
| **PM-8** | proof the port is right | a rail per kind renders the C# clip and compares its **1/3-octave band levels over time** with golden numbers written by `render_model.py` (≤ 3 dB median per band, same length ±5 %) | listening only — nothing would catch a regression · sample-exact — the noise is random; only its shape is the model |
| **PM-9** | the voice budget | a gun's rounds share ONE budget slot per shooter (a new round steals the gun's previous round voice when the budget is full) | each round a voice — one MG at 900 rounds/min would hold 5 of the 32 |
| **PM-10** | licences | the models are measurements and ours; AU-8's table gains a row per model naming its source recording and, for the Commons animals, the recordist (as `scripts/audio/README.md`) | treating a model like the recording — it holds no audio |

## 4. Slices and rails

| slice | builds | acceptance (rails red-proved by a mutation) |
|---|---|---|
| **PM-A** single | `ModelDsp` (radix-2 FFT, Butterworth band-pass as biquads, drive), `ModelRenderer.Single` (bands × knot envelope × roughness + texture + drive), `SoundModelDto`, `SoundDto.Model`, `SoundModelLibrary` (worker, variants), the move of the JSONs | ★ band-level rail for `single_tank_gun`, `single_expl_c4`, `single_rifle_m4` against goldens; ★ the placeholder plays until ready, then the model (null output records the clip ids); ★ zero allocation in a steady frame (`GC.GetAllocatedBytesForCurrentThread`) |
| **PM-B** automatic | `ModelRenderer.Auto` (round + tail tables), `AutoFireVoice` in `SoundSources` (PM-5, PM-9) | ★ 10 shot events ⇒ 10 round plays + 1 tail after the gap; ★ budget: 3 MGs firing keep ≤ 3 round voices; ★ band rail for `auto_mg_m240` |
| **PM-C** engines + jet | `ModelRenderer.Engine` (texture: pulse at the rhythm + shared / own swings by their modulation spectra + tones), the idle / run pair (PM-6), the jet loops (PM-7) | ★ loop seam: no step > 1 dB at the wrap; ★ band rail for `engine_heli_run` and the rhythm within 2 % (modulation spectrum peak) |
| **PM-D** animals | `ModelRenderer.Voice` (glottal pulses + noise through LSF→LPC per 10 ms frame, the EQ curve) | ★ band rail for `voice_dog_big`, `voice_cow`; f0 contour within 5 % |
| **PM-E** crash | the `Crash` type = `single_wall_large` + `rubble_rattle_1` | ★ two clips start together at the right gains |
| **PM-F** footsteps, glass, fire *(added `2026-12-12`)* | `ModelRenderer` gains **rings** (decaying sines over the band noise, `rings.py`) and **pops** (Poisson clicks scaled per band to the measured gain, `pops.py`); steps per footfall (7341); the glass one-shot (7356); a fire-burning type + loop; the flamethrower `burst` (7357): ignition when the jet lights, the held texture, the cut-off when it stops | ★ band rail for `single_glass_break_01` and the ring frequencies within 1 %; ★ `engine_fire_crackle`: pop rate within 20 %, band levels ≤ 3 dB median; ★ a walking mover plays one step clip per footfall |

⚠ Live check (T-1 / the scenario rule): a scenario with a firefight, a tank and a helicopter is heard on the user's machine before each slice is called
done; the band rails are the regression guard.

## PM-A AS BUILT *(ui, `2026-12-12`, CE-6528; R-1064 applied)*

⭐ Built as §1 draws it, with R-1064's amendments. Files: `Hrot.Presentation/Audio/Models/` — `ModelDsp` (radix-2 FFT, Butterworth band-pass as 3 biquads, drive, the 1/3-octave band analysis) · `SoundModelDto` · `ModelRenderer.Single` · `SoundModelLibrary`; `SoundDto.Model`; `SoundMixer.Models`; `AudioLayer.DefineClips`; the JSON move (PM-1) to `assets/audio/models/`.

| # | as built | vs the design above |
|---|---|---|
| 1 | a sound is its model when `SoundDto.Model` names one, else its `Synth` sound. `AudioLayer.DefineClips` calls `SoundModelLibrary.Define(output, type, model)` for a model type and defines nothing else for it; **no `Files` source in any of the three loops** (built-ins, animals, voice lines) | ⛔ SUPERSEDES the §1 sequence's *"until ready the Synth placeholder plays — never silence"*: a clip not ready is simply not defined, so the mixer's play finds nothing and it is silent (R-1064) |
| 2 | ONE worker thread renders each model (4 seeds = variants) in memory; the frame thread only `Pump`s finished clips into `Define` and `Pick`s a variant per play (`SoundMixer.Update` → `Models?.Pick(clip)`). Variant 0 is the type's own clip key, variant v is `type + v·1 000 000` (`ClipKey` / `TypeOf`; the film recorder's category lookup uses `TypeOf`). Rendered clips are also kept in a process-wide in-memory table (a second layer does not render again) — ⛔ no disk cache | PM-4's disk cache is NOT built: see the measurement |
| 3 | the catalogue maps 7301 → `single_rifle_m4`, 7302 → `single_sniper`, 7303 → `single_tank_gun`, 7311 → `single_grenade`, 7312 → `single_expl_close`, 7313 → `single_expl_c4`, 7314 → `single_expl_massive` | §2 lists the models per class, not per id; this is the order of its rows. ⚠ **no rocket-launch sound type exists in `SoundTkbCatalog`** (nothing plays `single_rocket_launch`); howitzer / pistol / AK are reachable only by a per-weapon `SoundSetDto` naming a type that names them (not wired) |
| 4 | the PM-8 rail: `render_model.py --bands out.json --seeds N` writes 1/3-octave band POWER per frame (Hann 4096, hop 2048, bins [f·2^-1/6, f·2^1/6), a sine of amplitude 1 = 0.5, mean power over N seeds); `ModelDsp.BandPower` is the same definition. Goldens (numbers only, 12 seeds) in `Hrot.Presentation.Tests/Audio/Goldens/`. The rail averages 12 C# variants and checks per band the median over the frames within 40 dB of the band's peak of \|C# − Python\| ≤ 3 dB and the length ± 5 % | measured: tank gun ≤ 2.2 dB, c4 ≤ 2.1 dB, M4 ≤ 2.9 dB per band; ⚠ **the M4 clip is 4.3 % shorter than the reference** (48 203 vs 50 392 samples) and its 160–250 Hz bands are the closest to the limit — a small systematic bias in the tail level, inside the criterion, not chased |
| 5 | rings (glass, metal footsteps — PM-F) and the kinds `auto`, `engine`, `burst`, `voice` are not rendered: `SoundModelDto.Unsupported` says so and the library reports the model in `Failures` | PM-B…PM-F |

📐 **MEASURED render time** (the user's *"cached … if needed"*, PM-4), one core, this VM, **Release** build, 4 variants per model: `single_rifle_m4` 392 ms · `single_expl_c4` 676 ms · `single_tank_gun` 1 014 ms; the seven models the catalogue names: **6.3 s** in total on the worker; **all 28 single-shot models without rings: 12.0 s**. (A Debug build is 2–3× slower: 819 / 1 148 / 1 762 ms.) The 39 models of the other kinds and the ringed ones are not ported yet, so the total for all 67 is not measured; the engines are 6 s loops and the autos have rounds and tails, so expect 2–4× the singles' total (an extrapolation). ⇒ **PM-A alone needs no cache** (6 s on a background thread, the clips silent until then, the three big ones first in the catalogue order); ⭐ **decide the cache when PM-B / PM-C land**, with their own measured numbers.

⚠ Existing rails that played a model type now wait for the worker (`Listening()` in `AudioTests` calls `layer.Models.WaitIdle`) and compare `SoundModelLibrary.TypeOf(clip)`.

## R-1065 AS BUILT — the files *(ui, `2026-12-12`, CE-6530)*

⭐ ONE path for every clip of `AudioLayer` (the built-in effects, the animals, the voice lines): `SoundClipLibrary` (was `SoundModelLibrary`; ⛔ SUPERSEDES PM-A row 2's "in-memory, no cache"). `AudioLayer.DefineClips` gives it a `Source` per sound type; the library's workers do all the disk work.

| # | as built | note |
|---|---|---|
| 1 | file = `AudioLayer.AssetFolder/<name>.wav` (a model: `<name>_v1…_v4.wav`; automatic fire: `_v1…_v6` + `<name>_tail.wav`); `<name>` = `AudioLayer.FileNameOf(sound name)`: ASCII letters and digits, any other run becomes one `_` (`Sound: shot small` → `Sound_shot_small`); **names come from the TKB sound's name** — the built-ins' `BuiltIn[type].Name`, the voice lines' `Voice: …` names, and for the animals (whose TKB sounds carry no name) `Animal s<species> l<line>`. A name used twice gets `_<type id>` appended (none collide today). `HROT_AUDIO_ASSETS` overrides `AssetFolder` (the tests) and `new AudioLayer(…, audioFolder:)` does too | |
| 2 | present + `.key` matching ⇒ loaded; absent / stale key / unreadable keyed file ⇒ rendered on a worker, written (temp file + `File.Move(overwrite)`), then defined; a file with NO `.key` ⇒ a person's, loaded as is, ⛔ never overwritten (and, if unreadable, left alone and silent). A model sound may also be replaced as a whole by a hand-placed `<name>.wav` | the WAV is written before its key, so a crash between leaves a valid unkeyed file (used as is) |
| 3 | `.key` = `model <sha256-8 of the model JSON bytes> r<ModelRenderer.RendererVersion>` / `synth s<SoundSynthesizer.SynthVersion> <enum or species+line or voice+text>`; **bump the constant on any DSP / generator change** | a damaged WAV is only noticed when it cannot be read (short / bad header); a flipped sample inside a valid file is not |
| 4 | loading happens on the workers too: `WavReader` decodes 16-bit PCM there and the frame `Define`s the samples; only a hand-placed WAV that is not 16-bit PCM goes through `IAudioOutput.DefineFile` on the frame — which stays as the loader | `SoundDto.Files` is REMOVED (nothing reads it); CE-6529's leftovers are settled: `DefineFile` and `AssetFolder` stay in use |
| 5 | `.gitignore`: `assets/audio/*.wav`, `*.key`, `*.tmp` | |

📐 **MEASURED start** (the whole catalogue = 267 clips: 35 effects, 128 animal calls, the voice lines, the 7 single-shot models × 4 variants and — PM-B — the 6 automatic models × 7; 3 workers on 4 cores): **Release: cold 3.7 s (308 clips rendered and written, 25.5 MB), warm 0.33 s (308 files read); Debug: 6.0 s / 0.48 s** — 4 cores, 3 workers, all off the frame thread; the 28 ring-free single models alone took 12.4 s on one worker and 4.8 s on three before the files existed.

## PM-B AS BUILT — automatic fire *(ui, `2026-12-12`, CE-6531; PM-5, PM-9)*

| # | as built | vs the design |
|---|---|---|
| 1 | `ModelRenderer.AutoRound(dto, seed)` (one round: its table for W ms + 40 ms of decay running on under the next round, a random gain ±0.7 dB, roughness) and `AutoTail(dto, seed)` (the tail table from 2·W ms — where the layer starts it — to its end, trimmed at −60 dB), on ONE scale (the reference round's peak = 0.8) so a round and its tail keep the model's proportion. A model sound of kind `auto` makes `AutoRounds` = 6 round variants + 1 tail | the rounds' spacing jitter is NOT baked into the clips: the shot events' own timing is the spacing |
| 2 | catalogue: 7307 `Burst` → `auto_rifle_m4`; new types 7366 `BurstRifleAk` → `auto_rifle_ak`, 7367 `BurstMgM240` → `auto_mg_m240`, 7368 `BurstMgHeavy` → `auto_mg_heavy`, 7369 `BurstSmg` → `auto_smg_mac10`, 7370 `BurstAutocannon` → `auto_autocannon` (ids checked free on every branch); a weapon picks one by `SoundSetDto.Burst` | the design §2 lists the weapons, not ids; nothing names 7366–7370 yet (a TKB weapon's sound set does) |
| 3 | `SoundSources.Shot`: an automatic shot whose burst sound is a model with a spacing plays ONE ROUND per event (`SoundClipLibrary.Pick` = the next of 6 variants); `AutoFireVoice` (one per shooter, reused) remembers the last round; `AutoTails` (once a frame) requests the TAIL once when no round came for twice the longer of the model's spacing and the sim's own observed interval. A sound that is not a model keeps today's burst clip every `BurstEvery` | the observed-interval term is new: a gun slower than the model's spacing must not get a tail between rounds |
| 4 | PM-9: `SoundMixer.Request(…, slot)` — sounds sharing a slot (the shooter) hold ONE voice: a new one stops the slot's previous voice, always (not only when the budget is full) | the design said "when the budget is full"; always is simpler and a round's decay is covered by the next crack |
| 5 | rails (`ModelRendererTests`): `AutoMg_BandLevels_…` (8 rounds + tail assembled as the playback does vs the Python numbers: ≤ 1.3 dB per band, length +2.4 %), `TenShotEvents_…` (10 rounds, 1 tail after the gap, none again, a new burst a new tail), `ThreeMachineGuns_…` (≤ 3 round voices), `AutomaticFire_AllocatesNothingBeyondAPlainShot_…` (bursts and tails measured over 60 bursts) | `layer.Update` itself allocates in the mixer (a voice object per play, a list copy) — pre-existing, not changed; the rail measures what the SOURCES add |



## PM-C AS BUILT — engines and the jet *(ui, `2026-12-12`, CE-6532, CE-6533; PM-6, PM-7)*

| # | as built | vs the design |
|---|---|---|
| 1 | `ModelRenderer.Loops.cs`: kind `engine` = the texture model (per band a power, a log envelope of a periodic pulse at the rhythm plus a shared and an own swing from the modulation spectra, tones, optional pops) rendered as ONE 6 s clip; kind `jet` = the parameter set of `jet_loops.py` (JSON `jet_idle/cruise/full`), at a fixed 60° off-nose angle | a loop is a 6 s clip plus a 0.5 s equal-power cross-fade of the tail into the head |
| 2 | wrap: after the cross-fade the head is gain-matched to the tail level (at most ±6 dB, eased over 1 s), then the peak is set to 0.89. Rail: no 200 ms window steps by more than 1 dB at the wrap (measured ≤ 0.15 dB, six loops) | the design only asked "seamless"; without the match a natural swing gave 4.6 dB (tank idle) |
| 3 | catalogue: wheeled 7371 / tracked 7372 / rotor 7373 run loops beside the idle types; jet cruise 7374, full 7375. `SoundTkbCatalog.LayersOf(idleType)` lists a mover's loops and `LayerWeight` is an equal-power cosine cross-fade by the speed share. Mixer keys: layer 0 = `Index+1`, layer k = `((3+k)<<40)+Index`; `MaxLoops` 12 → 20 | wheeled maps to the car loops (nothing in the entity says truck); no propeller-plane type exists, so `engine_prop_plane` renders and is band/rhythm-railed but nothing plays it |
| 4 | `SoundSources.HoldMovers` holds every layer of a mover; a layered engine's gain is the weight alone (the old 0.35 + 0.65·level is gone); the pitch stays 0.9 + 0.25·speed | |
| 5 | rails: `EngineHeliRun_BandLevels_…` (≤ 2.3 dB median per band vs Python), the rhythm of heli and prop plane within 2 % (21.93 Hz vs 21.93; 29.46 vs 29.45), the loop wrap, the cross-fade, a tracked mover's idle/run gains by speed (1 m/s: 0.240 / 0.078; 10 m/s: 0 / 0.281) | `scripts/audio/render_model.py --bands` now peak-normalises like the C# renderer |
| 6 | start (308 → 313 clips, 30.1 MB): Release cold 6.4 s, warm 0.45 s (was 3.7 / 0.33) | the six engine and three jet loops cost about 2.7 s on three workers |

### Hot path (CE-6533)

`SoundMixer` pools its voices and indexes instead of copying a list; `RoundPasses` reuses its sets and queries; `EffectTkbCatalog.DefaultFor/KineticFor` return cached instances (56 B per shot before). Rails: a moving engine and a whole `layer.Update` frame with shots and engines playing allocate 0 B (600 / 900 frames). This replaces the PM-B remark that the mixer allocates.

## PM-D AS BUILT — animals *(ui, `2026-12-12`, CE-6534)*

| # | as built | vs the design |
|---|---|---|
| 1 | `ModelRenderer.Voice(dto, call, seed)` (`ModelRenderer.Voice.cs`): per 10 ms frame a level, pitch, voicing and 18 LSFs; glottal pulses (jitter 1 %, shimmer 8 %, optional period doubling by the model's `rough`) mixed with noise by `voicing^1.5`, an all-pole filter with the LSFs interpolated per frame (state carried across frames as scipy's `zi`), the pre-emphasis undone, the level matched per frame, a 5 ms ramp, the species' 22-gain EQ (FFT padded to a power of two), 16 → 48 kHz by a 61-tap Kaiser(5) polyphase filter, peak 0.89 | one call = one clip (the Python dump concatenates the calls with 0.25 s of silence; the rail does the same) |
| 2 | `SoundModelDto`: kind `voice` parses (`calls`, `eq_db`, and `rough` as ONE number — a converter reads it beside the other kinds' per-band table). `SoundClipLibrary` makes one clip per call: `<name>_v1…_vN` | the other kinds have a fixed 4 / 7 / 1 files |
| 3 | `AnimalSoundCatalog.ModelOf(species, line)` for the call, alarm and special lines: cattle `voice_cow`; guard dog `voice_dog_big`, hunting dog `voice_dog_small`; bird `voice_crow`, bird flock `voice_raven`; hen `voice_rooster`; duck and duck flock `voice_duck`; pig `voice_pig_grunt` (call) / `voice_pig_squeal` (alarm, special). Sheep, horses, cat, goat, rabbit and every movement line (hooves, wings, flutter) keep `SoundSynthesizer.Animal` | the design lists the models, not the species: the dog / bird / hen / pig split is the lean applied (the guard dog is the Rottweiler's bark; a bird flock the raven) |
| 4 | `voice_goose` is rendered and railed but no species plays it (no goose species exists) — like `engine_prop_plane` | |
| 5 | a play = ONE call: the library's variants round-robin the calls, the sound's own 6 % pitch jitter stays | |
| 6 | rails: band levels of `voice_dog_big` and `voice_cow` vs the Python numbers (median per band ≤ 2.5 dB, same frame count); the cow's f0 contour within 5 % (median 0.8 %, 80th percentile 1.2 %) and the dog's first call (steady-pitch frames only, 2.0 % / 4.7 %); calls deterministic per seed, every shipped voice model renders at peak 0.89 | ⚠ the dog's analysis jumps by an octave between frames (112 → 516 Hz in two), so only frames whose neighbours agree within 10 % are compared (9 of 21 in call 0); call 1 measures 6.1 % median with the autocorrelation tracker (it follows the model's pulses by construction — the tracker, not the render, is the limit) and is not asserted |

## PM-E AS BUILT — the crash *(ui, `2026-12-12`, CE-6535)*

| # | as built | vs the design |
|---|---|---|
| 1 | `Crash` (7355) is the model `single_wall_large`, the new type `CrashRubble` (7376) the model `rubble_rattle_1` (a 6 s texture played once, not looped) | the rubble's 0.6 is read as a LEVEL (the Unreal client's volume), the wall's 0.92 as the pitch |
| 2 | `SoundSources.Crash` requests both in one call: the wall at `CrashPitch` 0.92 × the sound's jitter, the rubble at `RubbleGain` 0.6 of the wall's level, the same delay and place | |
| 3 | rail `ACrash_…`: one breach ⇒ both clips start in the same `layer.Update`, back to back, pitch ratio 0.92, gain ratio 0.6 (the mixer's own distance / rate factors are common to both) | red-proved with both constants at 1 |

## PM-F AS BUILT — footsteps, glass, fire, the flamethrower *(ui, `2026-12-12`, CE-6536; handoff 2)*

| # | as built | vs the design |
|---|---|---|
| 1 | `ModelRenderer.Single` adds the **rings** (`rings.py`: per ring a decaying sine, a fresh phase and ±1 % detune per variant, 0.5 ms attack) over the band noise set to the model's `noise_peak`, then the drive. `SoundModelDto` reads `rings`, `noise_peak` | rings are the glass breaks' and the metal footsteps' modal part |
| 2 | **pops** (`pops.py`) were already ported in PM-C; PM-F found them wrong: `ModelDsp.ButterBandpass` does not normalise its gain (right for noise that is rescaled to unit rms) but the pops are calibrated against the bed's energy in a band — the clicks came out 10⁷ too loud and buried the bed. `ButterBandpassUnity` (unit gain at the band centre, as scipy) now serves the pops: the fire's band levels match the reference | the `engine_fire_crackle` rail is what exposed it |
| 3 | the `burst` kind: `BurstWhole` = render_model's burst (ignition cross-faded into the held texture, the cut-off ramp) for the rail; `BurstPart` = its three CLIPS — 0 the ignition (`ign_s` long, its end fading over `xfade_s`), 1 the held jet (a seamless 6 s loop, `hold_db` under the ignition), 2 the cut-off (0.8 s at `cutoff_db_per_s`, a 20 ms ramp to zero) | the jet's length is the sim's, so the playback cannot use the whole |
| 4 | a sound may name SEVERAL models (`"a,b,c"`: one clip per model, the takes) or one PART of a burst model (`"burst_flamethrower:hold"`); the library hashes all the models into the sidecar key | the four takes per ground and the three glass breaks are separate recordings, not seeds of one |
| 5 | **footsteps**: 7341 is the dirt's sound and no longer a loop; new 7377 street, 7378 mud, 7379 sand, 7380 metal, 7381 glass (ids free on every branch); each the 4 takes of its ground, round-robin. `SoundSources` plays ONE clip per footfall: the rate is `1.2 + 0.45·v` steps/s (at most 4: a walk at 1.4 m/s ≈ 1.8, a run at 5 m/s ≈ 3.5), advanced by the audio time since the man was last seen (so it never depends on which frames held him), the ground under him by `GroundSurfaces.Of(world).ClassAt(x, y)` | ⚠ **the ground**: the surface-class grid (the ONE answer HROT has) knows road, water, open, scrub, forest and field. Road → street, water → mud, the rest → dirt. **Sand, metal and glass footsteps exist but nothing selects them** (CE-6538) |
| 6 | a footstep is a quiet sound (−18 dB, 4 m reference): below the 10⁻³ gain threshold beyond ≈ 20 m, so a man is only heard that near; a one-shot per footfall replaces the old held loop (the loop's cap of `MaxMovers` still applies) | unchanged level and range |
| 7 | **glass** 7356: the three breaks are the three clips of one sound (rings included) | |
| 8 | **fire** 7384 `FireBurning`: `engine_fire_crackle` (texture + pops) held as a loop for each of the `MaxFires` = 3 nearest burning spots, read through the picture's own rule `Hrot.Look.Effects.FlameLook` (a wreck, a wagon, a building, a ground-fire cell: `FireState` spots, kind Spot) — one rule for the flames drawn and the crackle heard | the design said "a wreck or a ground fire"; the rule is shared, not a second query |
| 9 | **flamethrower** 7357 `FlameRoar` is now the held jet (`burst_flamethrower:hold`); 7382 `FlameIgnition` plays when `FlameJets` lights a jet (not when a jet is first SEEN already burning: a seek or a late join missed it), the held jet fades in over `FlameHoldFadeS` = 0.15 s starting `FlameHoldDelayS` = 0.45 s into the burst (the model's `ign_s − xfade_s`, railed equal to the JSON), 7383 `FlameCutoff` plays once, where and how loud the jet last was, when it is no longer held | replaces the `FlameRoar` synth loop of DESIGN_FPS_Audio §10 |
| 10 | rails: band levels vs the Python numbers for `single_foot_dirt_01` and `_metal_01` (5 dB: a footstep is 3–12 analysis frames and the golden is 6 seeds), `single_glass_break_01` (≤ 2.5 dB), `engine_fire_crackle` (≤ 4.1 dB) and the whole flamethrower (≤ 3.6 dB); the ring raises its band by > 3 dB; the parts (ignition ends faded, the hold loops with no step, the cut-off falls ≈ 11 dB over its 0.7 s, the hold sits `hold_db` under the ignition); footfalls at 1.4 and 5 m/s = 22 and 41 in 12 s as the rate says (written out in the rail, not read back); the ground selects mud in a pond and dirt beside it; a man standing makes none; the nearest 3 fires are held and go when they burn out; the flame sequence (ignition once → held jet → cut-off once → a new burst, its own ignition); zero allocation over 900 frames with footfalls, a fire and a lit flamer (one 392 B growth happens in the first 1500 frames, then 0) | |
| 11 | start (Release, 4 cores, 3 workers): **cold 7.5 s for 387 clips (35.2 MB), warm 0.42 s** — was 6.2 s / 0.42 s for 359 clips after PM-E | the 28 new clips cost 1.3 s cold, on the workers |

## R-4277 AS BUILT — the scenarios *(ui, `2026-12-13`, CE-6539 … CE-6542)*

🔒 R-4277: a feature works when its scenarios pass. **The `audio` cue** ([DESIGN_Scenario_Regression §3](../../DESIGN_Scenario_Regression.md)) counts what the mixer STARTED, by sound and by source (`model` | `synth`): `SoundMixer` writes `SoundVerifyLog` at every one-shot played and loop begun; the verify run turns it on when the checks hold an `audio` row, and the map's `AudioLayer` then listens from the checks' `"listener": [x, y, z]` with no held unit and no device, into a recording output, after making every clip once (`WaitIdle`) so the first frame is heard. ⚠ Presentation state: `"windowed": true` (a hidden window under xvfb — the editor's headless run has no map and no AudioLayer; **measured**: a headless run refuses the row at load). The run's log prints the totals (`[audio-log] sound 7384 model loop: 1 start(s)`).

| scenario (`scenarios/tests/`) | window | what it judges | from |
|---|---|---|---|
| `audio-rifle-bursts` | 30 s | rifle shots start from `single_rifle_m4` (≥ 20), never the synth; the bullets' crack is still the synth | `rifle-bursts` |
| `audio-auto-fire` | 70 s | an M2's rounds and tail start from `auto_rifle_m4` (≥ 5), never the synth | `ua-m2-engage` |
| `audio-dozer-breach` | 80 s | a tracked dozer's idle (7343) and run (7372) loops, a car's idle (7342) and run (7371), all models | `va-dozer-breach-wall` |
| `audio-herd-road` | 60 s | cattle call (7800) and alarm (7801) from `voice_cow`; the convoy's wheeled loops; the hooves stay synth | `ua-animal-herd-road` |
| `audio-guard-dog` | 60 s | the bark (7842) from `voice_dog_big`; the patrol's dirt footfalls (7341) ≥ 20; the paws stay synth | `ua-animal-guard-dog` |
| `audio-footsteps` | 30 s | street takes (7377) on the road and dirt takes (7341) on open ground, ≥ 10 each, none synth | `te-osm-bridge` |
| `audio-glass` | 20 s | the broken pane starts the glass sound (7356) from the models | `gw-shoot-the-window` |
| `audio-fire` | 60 s | a burning wreck starts the crackle (7384) from `engine_fire_crackle` | `th-burning-wreck` |
| `audio-flamethrower` | 30 s | ignition (7382) → held jet (7357, after it) → cut-off (7383, after that), all from `burst_flamethrower` | `fl-flamethrower-cone` |

Golden: **off** (`"golden": false`) — a windowed run's timing is not the headless run's (§ the windowed tier), and these judge what was heard, not the world's state.

⚠ **What no scenario can judge** — each recorded as an open row: the **crash** (CE-6541: `ContactBreachEvent` is published only for a hull a PLAYER drives — `HullBreakGate`; the AI dozer's cut and a blast make none) and **footsteps in water** (CE-6538: a man never walks into water — a 'Wader' ordered down the river did not move). Both keep their rails (`ACrash_…`, `TheGroundUnderTheMan_…`).

### ⭐ Found by the first scenario run — the threaded editor heard no shot, blast, crash or glass (CE-6540)

📐 With the node threaded (the default), the effect spawner runs on the SIMULATION world S, but the layer listens on the presentation world A, and `SoundEvents` was keyed by world: the spawner found no queue, so **every gunshot, burst, crash and breaking pane was silent** (`shots queued 0` against `169` with `HROT_THREADED_KERNEL=0`, same scenario). Every unit rail drives one world, so none saw it. Fixed: `StagedPresentation.PresentationOf(S)` names A, `SoundEvents.Of` falls back through it, and the queue is now locked and DRAINED by the layer (`Drain()`, two lists swapped) since a writer on another thread appends while the UI reads.
