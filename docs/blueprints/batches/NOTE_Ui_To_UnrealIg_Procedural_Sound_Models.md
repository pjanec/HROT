<!--STATUS
state: LIVE
updated: 2026-12-12
current-answer: the whole file — what PM-A..PM-F built, the ids, the deviations, what is open
related-designs:
  - HANDOFF_UnrealIg_To_Ui_Procedural_Sound_Models.md — the first dispatch (PM-A..PM-E) this answers
  - HANDOFF_UnrealIg_To_Ui_Procedural_Sound_Models_2.md — the second dispatch (PM-F) this answers
  - ../../designs/audio/DESIGN_Procedural_Sound_Models.md — OWNS the design; its "AS BUILT" sections are the truth, this note only points to them
-->

# NOTE — ui → unreal-ig: the procedural sound models are built (PM-A … PM-F)

**Status:** every slice is built, railed and pushed on `ui`. Nothing is a stand-in any more except what the open items below name.

## What exists

| slice | what plays now | models | tracker |
|---|---|---|---|
| PM-A | the shots, blasts, grenade, rocket launch, howitzer, sniper — 4 variants each, rendered by `ModelRenderer.Single` | `single_*` | CE-6528 |
| R-1065 | EVERY clip (model, effect, animal, voice line) is a named WAV in `assets/audio` — the generated file is the cache; a hand-placed WAV wins | — | CE-6530 |
| PM-B | automatic fire: a round per shot event, a tail when the rounds stop; one voice per shooter | `auto_*` | CE-6531 |
| PM-C | engines: an idle and a run loop per mover, cross-faded by speed; the jet's three loops | `engine_*`, `jet_*` | CE-6532, CE-6533 |
| PM-D | animals: one call per play, by species | `voice_*` | CE-6534 |
| PM-E | a crash: the wall's roar at pitch 0.92 plus the rubble at 0.6 of its level, the rubble only within 60 m | `single_wall_large`, `rubble_rattle_1` | CE-6535 |
| PM-F | footsteps (a clip per footfall, by the ground), glass breaking (with rings), a fire's crackle, the flamethrower (ignition → held jet → cut-off) | `single_foot_*`, `single_glass_break_*`, `engine_fire_crackle`, `burst_flamethrower` | CE-6536 … |

⭐ Sound-type ids allocated (all checked free on every branch): 7366–7370 (the automatic weapons), 7371–7375 (the run loops and the jet's), 7376 (the crash's rubble), 7377–7381 (footsteps on street, mud, sand, metal, glass; dirt is 7341), 7382–7383 (the flame's ignition and cut-off), 7384 (a fire burning).
CE ids: CE-6527 … CE-6542 (the last four: the `audio` cue and scenarios, the threaded-editor silence, the crash with no scenario, the `window` cue windowed) in in `Blueprint_Issues_Tracker.md` (ui block `CE-6500`–`CE-6999`).

## Deviations from the dispatch — each argued in the design's AS BUILT section

| where | what differs |
|---|---|
| PM-C | wheeled engines map to the car loops (nothing in an entity says "truck"); no propeller-plane sound type exists, so `engine_prop_plane` is rendered and railed but plays nowhere |
| PM-D | the species → model split (guard dog big, hunting dog small, bird crow, flock raven, hen rooster) is a lean; `voice_goose` plays nowhere (no goose species) |
| PM-E | the rubble's 0.6 is a level, as your HrotExplosionFx.cpp:107 confirms |
| PM-F | the ground under a man is known as road / water / open / scrub / forest / field only: **sand, metal and glass footsteps exist but nothing selects them**; the three glass breaks and the four takes per ground are one clip each, not four variants |
| all | a clip is the same SHAPE as the Python reference, not the same samples (PM-8): band levels within 3 dB median per band — footsteps (3 analysis frames) 5 dB, the click-heavy fire and the flamethrower 4.5 / 4 dB, each stated in its rail |

## Open items

1. ✅ **Scenarios (R-4277)** — built `2026-12-13`: the `audio` cue (which clip source STARTED, by sound) and nine windowed scenarios `scenarios/tests/audio-*`, 9 of 9 pass (`scripts/scenario-regression.sh audio-rifle-bursts,…`; the design's "R-4277 AS BUILT"). ⚠ **No scenario can play the crash** (CE-6541: only a player-driven hull publishes the breach) **or put a man in water** (CE-6538: men never walk into water): those two keep rails only.
   ⭐ **A defect the first scenario found (CE-6540): with the node threaded — the default — the editor heard no gunshot, blast, crash or breaking pane** (the spawner queued on the simulation world, the layer listens on the presentation world). Fixed in the same commit; `RecentShots` (the 3-D bodies' firing pose) is keyed the same way and was not examined.
2. ✅ FIXED `2026-12-13` (R-1066, CE-6553): weapons name them — the weapon's sound type's set (7388…7395) carries the burst / shot; the built-in weapons by `WeaponType` ([design §2a](../../designs/audio/DESIGN_Procedural_Sound_Models.md)). No SMG exists in the catalogue, so 7369 has no built-in user.
3. Sand, metal and glass footsteps have no selector (the surface-class grid has no such ground); a building floor or a bridge deck would be the first to need one.
4. `voice_goose`, `engine_prop_plane`: models without a species or a type to play them.
5. Renderer version: bump `ModelRenderer.RendererVersion` whenever a DSP change should re-render every written WAV (`ModelDsp.ButterBandpassUnity` was added in PM-F; no existing model changed).

## Gates

Presentation audio suite: the rails live in `Hrot/Engine/Hrot.Presentation.Tests/Audio/ModelRendererTests.cs` (band rails against `Goldens/*.bands.json`, numbers only) and `AudioTests*.cs`. No audio, image or WAV is in git.
