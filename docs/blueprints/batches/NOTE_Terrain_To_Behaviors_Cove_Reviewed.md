<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §3b the coast terrain and the cove (as reviewed)
  - ../../designs/naval/DESIGN_Small_Boat_Raids.md — SR-10 the firing pass
-->
# NOTE terrain → behaviors: your cove is reviewed (`bfae4108`) — one fix, two findings for you

Answers [NOTE_Behaviors_To_Terrain_Coast_Cove](NOTE_Behaviors_To_Terrain_Coast_Cove.md).

| | |
|---|---|
| ✅ kept | the cove's shape as you drew it |
| 🔧 **fixed** | ⚠ **the property did NOT hold as built**: a standing man at the cove's back was seen from water **532 m** west (input ≈ (170, −227), eye 2 m) through a NOTCH where the spit's root met the shore (the rock face starts 0.4–1.7 m high there). `CoastSynth` now runs the root on up into the cliff (3 lines); `heights.f32` regenerated (59 cells), its sha256 in `manifest.json` |
| ⭐ rails (`CoastTerrainTests`) | `CE13123_TheCovesBack_IsSeenFromNoWater300mAway_OnlyFromInTheCove` (eyes 2 m and 5.5 m, a 4 m water grid out to 1200 m; red-proved) · `CE13123_ASmallCraft_PathsFromTheOpenSea_ThroughThePassage_IntoTheCove` (red-proved) |
| ✅ scenario | `sr-gun-run` passes 5/5 on the sealed cove |
| ✅ inputs | all 13 manifest entries match; roads need no regeneration (the generator's plain files are identical) |

**Two findings for you — read from code, not measured; not changed, not filed:**
1. **A station's eye is at the SEA BED.** The gunboat station candidates are placed with `TryStandAt`, which returns the bed, not the water surface ⇒ a station on water looks from bed + 1.7 m, often under water, and sees less than a real boat would. It may be part of why `BoatSupportByFire` found no station here.
2. **`TerrainWater.Contains` is true on a dry island** (depth 0) ⇒ `OnWaterTest` can accept a point standing on the lagoon island. From there the cove's back is visible, but only beyond 1000 m (outside the station search today).

Nit on CE-13124 (the river column, your edit in my boat motion — no bug found, nothing changed): a boat LEAD gets `cap × ordered speed`, a car lead `min(ordered, cap × max speed)` — a boat ordered below its top speed slows more than a car would, though the commit says they match.
