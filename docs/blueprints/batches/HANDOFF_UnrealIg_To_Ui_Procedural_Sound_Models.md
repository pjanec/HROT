<!--STATUS
state: LIVE
updated: 2026-12-12
current-answer: the whole file — five slices PM-A..PM-E, do PM-A first
related-designs:
  - ../../designs/audio/DESIGN_Procedural_Sound_Models.md — OWNS the design (§1 class / sequence / module diagrams, §2 the model → sound-type map, §3 PM-1..PM-10, §4 slices and rails); fold the as-built there
  - ../../designs/audio/DESIGN_FPS_Audio.md — OWNS HROT's playback (AudioLayer, SoundMixer, Spatializer, the TKB SoundDto, AU-8 licences); unchanged except the new clip source
  - ../../designs/IG/DESIGN_IG_Squad_Radio.md §9 — NOT part of this handoff (the radio TTS is the Unreal client's, built on unreal-ig)
-->

# HANDOFF — unreal-ig → ui: HROT's sounds rendered from measured models (PM-A..PM-E)

**Dispatched at** `a4e8eb3ccb` on `unreal-ig`. ⭐ **Your scope is FROZEN at that sha; documents that change after it are FYI only.**
A later document that invalidates an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-12`:** *"the sound samples cannot be shared publicly"* — Unreal's effects ported to HROT as code. Then: *"can you write the handoff
for the ui lane to implement the synthesized sounds you prepared?"*

## Why

HROT plays `SoundSynthesizer` placeholders (22 050 Hz) unless a TKB sound names `Files`, and the good recordings are a purchased pack that may not ship.
On `unreal-ig` each Unreal effect was measured into a **model** (numbers, never audio). `scripts/audio/render_model.py` renders a model back into a clip.
The user judged the results by ear: automatic weapons *"almost cannot tell the difference"*; big bangs *"Amazing"*; the C4 explosion *"good enough"*;
animals *"quite okay … usable"*; the wall breach (variant 1 only) accepted. ⇒ Port the renderer to C# and make a model a third clip source.

## What you get (all at the dispatch sha)

| input | where |
|---|---|
| ⭐ the design — UML (§1), the map (§2), decisions with leans (§3), slices + rails (§4) | [`DESIGN_Procedural_Sound_Models.md`](../../designs/audio/DESIGN_Procedural_Sound_Models.md) — ⛔ build against its diagrams; do not redraw them here |
| 38 models | `scripts/audio/models/*.json` (PM-1 moves them to `assets/audio/models/`) |
| ⭐ the REFERENCE renderer — the port is correct when it matches this | `scripts/audio/render_model.py` (+ `lib.py`, `texture.py`, `engine_texture.py`, `voice.py`, `drive.py`; the jet: `jet.py`, `jet_loops.py`) |
| credits / licences | `scripts/audio/README.md` (the Commons recordists for the animals) |

## The decisions — leans in design §3, ⚠ not yet explicitly approved by the user

PM-1 models in `assets/audio/models` (one copy) · PM-2 `SoundDto.Model`, source order **Files > Model > Synth** · PM-3 48 kHz model clips ·
PM-4 render at device open on a worker, 4 seed variants, placeholder until ready · PM-5 automatic fire round by round + the tail ·
PM-6 engines as idle + run loops cross-faded by speed · PM-7 the jet as 3 loops · PM-8 band-level rails against Python goldens ·
PM-9 one budget slot per shooter · PM-10 a licence row per model.
⇒ Build to these leans. ⚠ If a measurement in your code contradicts one, stop that item and ask the user. ⛔ Do not decide it silently.

## The items — design §4, in this order; allocate the CE ids from **your** block and state them in the report

| slice | build | ★ acceptance (design §4) |
|---|---|---|
| **PM-A** single shots + the plumbing | `ModelDsp` (radix-2 FFT, Butterworth band-pass as biquads, drive) · `ModelRenderer.Single` · `SoundModelDto` · `SoundDto.Model` · `SoundModelLibrary` (worker, variants) · the JSON move (PM-1) | band-level rail for `single_tank_gun`, `single_expl_c4`, `single_rifle_m4`; the placeholder plays until ready, then the model (the null output records clip ids); **zero allocation in a steady frame** |
| **PM-B** automatic fire | `ModelRenderer.Auto` (round + tail) · `AutoFireVoice` in `SoundSources` (PM-5, PM-9) | 10 shot events ⇒ 10 round plays + 1 tail after the gap; 3 MGs firing keep ≤ 3 round voices; band rail `auto_mg_m240` |
| **PM-C** engines + jet | `ModelRenderer.Engine` · idle / run pair (PM-6) · jet loops (PM-7) | loop seam: no step > 1 dB at the wrap; band rail `engine_heli_run`, rhythm within 2 % |
| **PM-D** animals | `ModelRenderer.Voice` (glottal pulses + noise, LSF → LPC per 10 ms, EQ) | band rail `voice_dog_big`, `voice_cow`; f0 contour within 5 % |
| **PM-E** crash | the `Crash` type = `single_wall_large` @ 0.92 + `rubble_rattle_1` @ 0.6 | two clips start together at the right gains |

⭐ **Goldens:** `render_model.py` writes WAVs only. Add a band-level dump to it (1/3-octave levels over time, JSON) in the same commit as the
first rail. ⛔ The goldens are numbers; ⛔ never commit a WAV (no audio in git).

## Fences

| ⛔ | |
|---|---|
| ⛔ no audio files in git | not the renders, the goldens or the source recordings. The purchased Sonniss / GfxSounds packs never leave the user's machine |
| ⛔ hot path (CLAUDE.md, R-2084) | rendering happens on the worker. The frame only picks and plays: no LINQ, no per-frame allocation. Rail it with `GC.GetAllocatedBytesForCurrentThread` |
| ⛔ culture | parse model JSON with `CultureInfo.InvariantCulture`. Any rail that prints numbers runs under `cs-CZ` too |
| ⛔ the mixer, Spatializer and budget rules stay as they are | apart from PM-9's per-shooter slot. ⛔ No change to what the AI hears (`AcousticSignatureDto`, Q95) |
| ⛔ no new FFT / filter library dependency | ⇒ `ModelDsp` is ours. Graph and grep at design time found none in HROT; ⭐ re-check before building (seam law) |
| ⭐ sounds with no model keep their `Synth` placeholder | footsteps, doors, glass, wind, birds, insects, town, flame, dragon |

## Scenarios (R-4277)

⭐ The feature ships with feature-test scenarios that use `checks.json` `expect` rows. The lean: one scenario per slice that plays a gun burst, an
explosion, a moving vehicle and an animal, and expects **which clip source played** (Model, not Synth) through the audio null output's clip-id record.
⚠ If the scenario grammar cannot read audio played (existing audio expects read the `Ambience` component, which is sim state), extend the grammar.
⛔ Do not judge it from a log. If you measure that a presentation-only clip cannot be gated by a scenario at all, say so in the report with the evidence.

## Gates — the report contract (CLAUDE.md rule 8)

One row per gate: the verbatim command · counts · delta vs baseline · `--no-build` column. ⭐ **Build the TEST project**, not only the production
one (the stale-binary trap). Name the audio suite you ran (T-1: find the feature's own rails first: `scripts/find.sh AudioLayer`, `SoundSources`).
State that the tree is clean after the runs, and list every id allocated. Each new rail is red-proved by one compiling mutation. ⭐ The proof is
proportionate: this is presentation, so the touched test classes are enough; no cluster or integration gate.

## On return

⭐ Fold the as-built into the design §1–§4 (move superseded state to HISTORY). Add a `docs/USAGES.md` row ("HROT ships its own weapon / engine / animal
sounds, no licensed audio") and a `CAPABILITIES.md` mark from the scenarios. Push a `NOTE_Ui_To_UnrealIg_*` when done.
