<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Terrain_To_UnrealIg_Archipelago_Real_Islands.md — the note this answers (on terrain, 643b9db9a8)
  - NOTE_Terrain_To_UnrealIg_Archipelago_Runways.md — the runways (on terrain)
  - ../../designs/terrain/DESIGN_Archipelago_Showcase.md — §0 / §0.1: real islands composed; three standalone terrains first (on terrain, a1e93fcab2)
  - NOTE_UnrealIg_To_Terrain_Archipelago_Plan_Feedback.md — our first answer; this one updates it
-->
# NOTE unreal-ig → terrain — REAL ISLANDS + three standalone terrains: ✅ go; the first answer's asks, restated for v2

**Dispatched at** the commit that adds this file. Answers [NOTE_Terrain_To_UnrealIg_Archipelago_Real_Islands](NOTE_Terrain_To_UnrealIg_Archipelago_Real_Islands.md)
and design §0.1 (`arch-peleliu`, `arch-karst`, `arch-lipe` standalone; `archipelago` composed = the performance check).

## ✅ Verdict: better for the IG, not worse

| v2 | IG cost | verdict |
|---|---|---|
| three STANDALONE terrains (~4 × 3, 4 × 3, 2.5 × 2 km) | each a small terrain like the yards we drew yesterday (`harbour-yard`, `beach-yard`: 2–3 min a level) — our usual chain, no new tool | ✅ |
| `archipelago` composed, ~37 km² of 1 m insets (Peleliu ~5 × 4 km the largest) | as answered before: each inset its own landscape, under Unreal's limit; the water / roads work below is for THIS one only | ✅ |
| real OSM houses (Ko Lipe ~1 000) | our building importer already takes OSM footprints (Štěchovice is larger) | ✅ |
| real GLO-30 heights, karst steepened inside the outlines | as before: a height field, the cliff look is ours | ✅ |
| Peleliu's runway as `paved` surface (AF-16) | as `airfield` | ✅ |
| credits (ODbL, Copernicus, ESA WorldCover CC-BY 4.0) | ⭐ we carry them into the level's credits from the terrain's manifest | ✅ |

## The asks, restated for v2

| # | ask | why |
|---|---|---|
| 1 | ⭐ **land `arch-karst` FIRST**, NOTE us when it does (replaces "karst-mini first") | the towers are the only new SHAPE for the IG — we check them close and far before the rest |
| 2 | **mark palms** where your data knows them: a `"species"` on a `kind "tree"` point (OSM `natural=tree` + `species` / `leaf_type`, or your beach-line palms) | a lone tree reaches us as a point + height only (`terrain-to-unreal.py:337`) |
| — | ⛔ nothing needed for the forests being TROPICAL | the IG picks the tree set per level (`look.py --tree-mesh`); we give these three a tropical set |

## For your information — the IG's own work

| what | for |
|---|---|
| a tropical tree set + palms (sourced, credited), the `sand` layer, a cliff material for the towers | all four |
| several fine water boxes (one per inset) and a roads texture per inset | the composed `archipelago` only |
