# Procedural sound models — measured from recordings, rendered without them

HROT's sounds are generated in code (no audio files ship). These scripts **measure** a recording into a small
set of numbers (a *model*) and **render** the sound back from the numbers alone. Only the models and the scripts
live here — ⛔ never the recordings (the purchased packs must not be published).

```bash
python scripts/audio/render_model.py scripts/audio/models/auto_mg_m240.json out.wav --rounds 8
python scripts/audio/render_model.py scripts/audio/models/engine_heli_run.json out.wav --secs 6
```

`render_model.py` is the reference renderer — the spec a C# port in HROT must match.

## The model kinds

| kind | what it holds | used for |
|---|---|---|
| `auto` | per 1/3-octave band: one round's envelope as 9 parameters (rise, peak, fast/slow decay, the second click), the tail after the last round (decay + echo bump), roughness; the measured round spacing and jitter | automatic fire, round by round, with the tail when fire stops |
| `single` | per band: the level at 16 fixed times + two echo bumps; roughness; the **drive** (a soft saturation matched to the original's crest factor — what makes big guns sound big); optional **texture** (a shared crackle all bands follow + an own one per band) | single shots, cannons, explosions |
| `engine` | a sound **texture** (after McDermott & Simoncelli 2011): band power; the log-envelope as a pulse at the engine/rotor rhythm + a shared and an own swing, each with a measured modulation spectrum; steady tones | engine / rotor / rubble loops |
| `single` + rings | the modal part of an impact (`rings.py`): per ring frequency, level, start, decay — measured and removed first, the band noise from what is left | glass, metal footsteps |
| `engine` + pops | the sparse clicks of a texture (`pops.py`): rate, loudness spread, decay, spectrum, and the gain they add per band — the bed measured without them | a wood fire |
| `burst` | a sustained jet: the ignition (a `single`), the jet held (an `engine` texture over the whole burst, its surges kept), the cut-off | the flamethrower |
| `voice` | a source-filter (LPC vocoder) model per call: per 10 ms frame the level, pitch, voicing and the vocal-tract filter (line spectral frequencies); a per-animal EQ curve | animal calls |
| jet | `jet.py` — no recording: built from jet acoustics (large/fine-scale mixing noise, crackle, fan, buzz-saw and compressor tones); `jet_loops.py` renders idle / cruise / full-power loops | jets |

## The models (judged by ear against the originals, `2026-12-12`)

| file | sound | source recording |
|---|---|---|
| `auto_rifle_m4/rifle_ak/mg_m240/mg_heavy/smg_mac10/autocannon` | automatic weapons | GfxSounds *Military Warfare SFX Pack* (purchased) |
| `single_tank_gun/howitzer/grenade/rifle_m4/rifle_ak/pistol/sniper/rocket_launch` | single shots | same pack |
| `single_expl_c4` | ⭐ the large explosion (the only one that kept its texture well) | same pack |
| `single_expl_massive/expl_close` | other explosions (texture weaker) | same pack |
| `single_wall_large` + `rubble_rattle_1` | ⭐ a wall breached (also for a car into a building): the roar played at pitch 0.92 + the rubble at 0.6, as the Unreal client mixes them | the pack + *The Soundcatcher – Seismic Activities* (Sonniss GDC, purchased) |
| `engine_car_idle/car_run` | car (a Range Rover — no small car exists in the packs) | Pole Position *Range Rover 4.4 SDV8* (Sonniss GDC) |
| `engine_truck_idle/truck_run/tank_idle/tank_run/heli_idle/heli_run` | engines and rotors | GfxSounds pack |
| `engine_prop_plane` | propeller aircraft | GfxSounds pack ("aircraft idle") |
| `voice_dog_small` | dog | Wikimedia Commons *Barking of a dog.ogg* — Amada44, CC BY-SA 3.0 |
| `voice_dog_big` | big dog | Commons *Rottweiler Barking.oga* — MichaeltheFox8621, CC BY-SA 4.0 |
| `voice_cow` | cow | Commons *Single Cow Moo.ogg* — MichaeltheFox8621, CC BY-SA 4.0 |
| `voice_crow` | carrion crow | Commons *Corvus corone - Carrion Crow XC491193* — Marie-Lan Taÿ Pamart, CC BY-SA 4.0 |
| `voice_raven` | raven | Commons *Corvus corax - Northern Raven - XC110257* — Jonathon Jongsma, CC BY-SA 3.0 |
| `voice_duck` | mallard | Commons *Anas platyrhynchos - Mallard XC62258* — Jonathon Jongsma, CC BY-SA 3.0 |
| `voice_pig_grunt` | pig grunt | Commons *Pig grunt - Erdie.ogg* — erdie, CC BY 3.0 |
| `voice_pig_squeal/rooster/goose` | pig squeal, rooster, goose | Mechanical Wave *Farm Animals* (Sonniss GDC, purchased) |
| `single_foot_<dirt/street/mud/sand/metal/glass>_01..04` | footsteps, 4 per surface (metal + rings) | GfxSounds pack ("Military boots single footstep on …") |
| `single_glass_break_01..03` | glass breaking (+ rings: the pane's tones) | Mechanical Wave *Glass* ("Glass Break Hit", Sonniss GDC) |
| `engine_fire_crackle` | a wood fire (texture + pops) | UberDuo *The Wood Stove Audio Prop Set* (Sonniss GDC) |
| `burst_flamethrower` | ⭐ the flamethrower firing: ignition, the jet held (its surges), the cut-off — judged "sounds good" | GfxSounds pack ("Flamethrower burst", the whole take) |

⛔ Tried and judged unusable (`2026-12-12`): wind (three beds, texture with slow gusts) and thunder (claps cut from storm recordings, rain
subtracted). Not kept.

The models are measurements (levels, times, frequencies), not audio; the Commons recordists are credited above all the same.

## Measuring a new sound

`v2.py` / `v2auto.py` measure the detailed tables; `param_single.py` / `param.py` distil them into a model; `crest_lib.py` +
`drive.py` the drive; `texture.py` the crackle; `engine_texture.py` an engine loop; `measure_animals.py` + `voice.py` animal calls;
`measure_foley.py` the footsteps / glass / fire / flamethrower models; `commons_dl.py` fetches Commons recordings (with their licences). The recordings' paths in these scripts point at the local
library copies (`D:/Work/Unreal/sounds/…`) — they are tools for re-measuring, not part of a build.

## The squad radio (TTS, for the Unreal client — `docs/designs/IG/DESIGN_IG_Squad_Radio.md` §9)

| file | |
|---|---|
| `radio_lines.json` | every radio line: 73 meanings, 298 wordings, keyed by the client's sets, each with the HROT event that speaks it |
| `radio_voices.py` | renders them with **Piper** (offline; Piper is GPL-3.0, its output is not), one voice per callsign, through `radio_fx.py`; `--demo` assembles whole transmissions |
| `radio_fx.py` | makes any clean voice clip a radio transmission: band-pass, compression, clipping, grit, hiss; the key-up and the squelch tail generated |

Voice: `en_US-libritts_r-medium` — LibriTTS-R, **CC BY 4.0** (credit it). ⛔ `en_US-ryan-*` is non-commercial: never.
The rendered clips go to the client's private audio folder — not to git.
