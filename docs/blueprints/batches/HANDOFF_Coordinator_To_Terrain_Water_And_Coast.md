<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — the design (R-4426); §3 NV-3…NV-7, §8 the scenarios this terrain must serve, §9 W1
-->
# HANDOFF coordinator → terrain — water gets a bed; the coastal test terrain `coast` (R-4426, W1)

**Dispatched at** the commit that adds this file. ⭐ Scope FROZEN at that sha; later documents are FYI — a premise that fails ⇒ stop THAT item
and report. **Order:** after what you have in flight; these three are W1, the ground every later naval stage stands on.

🔒 **User, `2026-12-20`:** *"check what we can delegate to the terrain lane. I think the modeling the bed of the sea or the lake or the river would be
the right step, and creating a terrain that contains the sea, the shore, and the river flowing into the sea. Where we can test all the stuff"*

**Design:** [DESIGN_Water_And_Boats](../../designs/naval/DESIGN_Water_And_Boats.md) — §2 the picture, §3 NV-3…NV-7, §8 the scenarios.

| id | what | judged by |
|---|---|---|
| **CE-13092** | NV-6 / NV-7 **the bed and the depth**: today a water polygon's ground is only "cut out" and its level sits 0.15 m under the lowest bank (`TerrainWater.cs`, CE-4695 / CE-11074) ⇒ ⚠ **measure first** that no depth is kept; then a water body gets a BED — an authored depth, else a default per kind (a river from its width, a lake, a sea shelf falling from the coastline) — carved under the water like a ground shape (the V-trench precedent); `TerrainWater.BedAt` / `DepthAt`; a coastal terrain's SEA LEVEL and coastline (OSM `natural=coastline` assembled into the sea polygon — the importer reads `natural=water` / `riverbank` today, `WaterRules`); the Naval nav layer baked where depth ≥ a draught class | rails (depth at a point; a river's bed lower in the middle; the sea shelf); the drawn ground and the gateway's water agree |
| **CE-13093** | NV-3 / NV-4 **the water surface function**: `WaterSurface.HeightAt(x, y, t)` = the body's still level (`TerrainWater.LevelOf`) + a pure wave term from the scenario's `SeaState` (flat by default; a sum of a few sines along its direction) — shared code (FDP toolkit), no state | rails: deterministic (same answer twice, on two worlds, in replay); flat at sea state 0 |
| **CE-13104** | ⭐ **the coastal test terrain `coast`** (~2 × 2 km): the SEA; a gentle SANDY BEACH (a landing craft can beach); a steep / rocky SHORE (a boat runs aground, men climb); a RIVER flowing into the sea with banks, a ford (wading) and a deep reach (swimming); a QUAY / harbour wall with a LADDER (link traversal LT-4); a little road behind the beach. ⭐ Lean: a real coast imported like `front-line` (OSM + Copernicus) with an authored input set for the beach, the quay and the landing points — or a synthesized one if no real place gives all of it in 2 km; say which and why | the §8 scenarios run on it (the naval lanes write them); a `preview.jpg` (R-4135) |

⭐ The rule to keep in view: **every floating thing and swimmer is placed by `WaterSurface.HeightAt` on the SimHost** — the function is shared code,
never a brain's. Report each item's rails and fold the as-built into the design's §3 / §9.
