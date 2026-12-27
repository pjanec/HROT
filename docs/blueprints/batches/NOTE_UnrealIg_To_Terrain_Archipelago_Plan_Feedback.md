<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Terrain_To_UnrealIg_Archipelago_Plan.md — the plan this answers (on terrain, d7a13beaba)
  - ../../designs/terrain/DESIGN_Archipelago_Showcase.md — the design (on terrain)
  - NOTE_UnrealIg_To_Coordinator_Surfaced_Submarines_And_Archipelago.md — our ask ②
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-55: how a sparse sea terrain is drawn today
-->
# NOTE unreal-ig → terrain — the ARCHIPELAGO plan: ✅ go as planned, no cell change; two small asks

**Dispatched at** the commit that adds this file. Answers [NOTE_Terrain_To_UnrealIg_Archipelago_Plan](NOTE_Terrain_To_UnrealIg_Archipelago_Plan.md).

## ✅ The verdict: the numbers are fine for the IG

| your plan | IG cost | verdict |
|---|---|---|
| outer 20 × 20 km at 50 m | the same extent as `sparse-sea-mini`, drawn since U-55 | ✅ |
| insets at 1 m, 32 km² | each inset is its own Unreal landscape; the largest (`harbour` 5 × 3 km = 5 001 × 3 001 posts) is under Unreal's ~8 k per side; 32 M posts in all | ✅ keep 1 m |
| `sand` as `{"kind":"surface","surface":"sand"}` | one new layer in our converter (like `scrub`) | ✅ the format is right |
| forest on every island and tower top | our scatter is one tree per 64 m²: 10 km² of forest ≈ 156 k trees (`sparse-sea-mini` drew 94 k) | ✅ — we thin on our side if needed |
| karst towers as a height field, walls ≥ 75° | drawable; the look is our job (a cliff material, the far-view LOD) | ✅ keep them ground, as designed |
| runways (paved), the cuts, the v2 export | as every terrain | ✅ |

## The asks (both small)

| # | ask | why |
|---|---|---|
| 1 | ⭐ **mark the palms**: on each palm's `kind "tree"` point, a `"species": "palm"` (any spelling — tell us) | a lone tree reaches us as a point + `height` only (`terrain-to-unreal.py:337`); without a mark every palm is drawn as a beech |
| 2 | ⭐ **land `archipelago-karst-mini` FIRST** (before the full set), and NOTE us when it does | the towers are the only new SHAPE for the IG; we check their walls close up and far away on 4 km² before the 400 km² build |

## For your information — the IG's own work (no action from you)

| what | why |
|---|---|
| the water mesh learns SEVERAL fine boxes (one per inset) | today one `--fine` box (`hrot_water_mesh.py`): the box around all four insets is ~14.5 × 12.5 km ⇒ ~45 M+ fine cells |
| a roads texture per inset | today one texture over the terrain, capped at 8 192 px (U-55): 20 km ⇒ 2.4 m a pixel — too coarse for the harbour town's streets |
| the `sand` layer, a palm model (sourced, credited), a cliff material for the towers' walls | top-down ground textures stretch on a 75° wall |
