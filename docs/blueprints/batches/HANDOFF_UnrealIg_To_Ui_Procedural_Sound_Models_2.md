<!--STATUS
state: LIVE
updated: 2026-12-12
current-answer: the whole file — one more slice, PM-F, after PM-A..PM-E of the first handoff
related-designs:
  - HANDOFF_UnrealIg_To_Ui_Procedural_Sound_Models.md — the first dispatch (PM-A..PM-E); unchanged by this one
  - ../../designs/audio/DESIGN_Procedural_Sound_Models.md — OWNS the design: §2 the new map rows, §4 slice PM-F
-->

# HANDOFF (2) — unreal-ig → ui: footsteps, glass and fire as models (PM-F)

**Dispatched at** `c06a6671e4`, **re-dispatched** (rule 1a — `ui` did not contain it) at the commit that adds the flamethrower to this file, on `unreal-ig`. ⭐ Scope FROZEN there; the first handoff's scope is unchanged (rule 1: a new
handoff, not an edit). Build PM-F **after** PM-A: it reuses `ModelRenderer.Single` and the texture renderer.

🔒 **User, `2026-12-12`:** *"convert to procedural synthetized sounds also the currently used sound of footsteps, glass breaking, flames,
flamethrower"* → by ear: footsteps, glass and the fire *"okay"*; wind and thunder *"unusable"* (dropped); the flamethrower remodelled from the
pack's whole burst — *"the first pair sounds good"*.

| new input (at this commit) | where |
|---|---|
| 24 footstep models (6 grounds × 4 takes), 3 glass breaks, 1 fire, the flamethrower | `scripts/audio/models/single_foot_*`, `single_glass_break_*`, `engine_fire_crackle.json`, `burst_flamethrower.json` |
| ⭐ two new model parts — port them with the renderer | `rings.py` (the modal tones of glass / metal: decaying sines over the band noise), `pops.py` (a fire's sparse clicks: Poisson times, scaled per band to the measured gain) |
| the reference | `render_model.py` (`single` + rings, `engine` + pops, `burst`); the measuring script `measure_foley.py` |

**Build:** design §2's new rows and §4's **PM-F** row:
- **steps:** one clip per footfall at the gait's step rate, by the ground under the mover. 7341 stops being a loop when a model exists.
- **glass:** a one-shot (7356).
- **fire:** a new fire-burning sound type, held while a wreck or a ground fire burns.
- **flamethrower (7357):** replaces the `FlameRoar` synth loop (design §10 of DESIGN_FPS_Audio). The ignition plays when `FlameJets` lights, then the held texture loops while the jet is lit, then the cut-off fades it when the jet ends (`cutoff_db_per_s`).

⭐ Allocate the type id and the CE ids from your block. ★ Acceptance, gates, fences and the scenario rule are the first handoff's.
