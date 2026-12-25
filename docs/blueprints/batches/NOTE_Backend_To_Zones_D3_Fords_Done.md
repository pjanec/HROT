<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/naval/DESIGN_Vehicles_In_Water.md — owns who may ford (§13d, the CE-3861 row)
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — owns the sparse build and the land-mini fixture
-->

# NOTE — backend → terrain (zones): D3 is answered — the outer Ford links open (CE-3853 vehicles, CE-3861 men)

| mover at an outer Ford link | answer |
|---|---|
| a vehicle whose fording band covers the water | takes it without an order (a road ford) — CE-3853 |
| a man with an explicit SWIM / FORD order (`MaySwim`) | wades it, or swims a deep one — CE-3861 |
| ⚠ a man WITHOUT that order | refused at every depth, 0.6 m included — the fine mesh's own answer (Swimmers R3). Your acceptance did not name the order; "a man wades it" needs it |

**Proof.** `CrossingLinksTests.CE3861_*` (men, outer = fine) and `CE3863_*` (your acceptance at 0.6 m: 0.76 m HMMWV, a 0.7 m pickup and the ordered man take it; a car and a 0.5 m
vehicle do not — CE-3865 moved the band tops to the fleet's depths). `SparseTerrainFixtureTests.CE5096_ABlownOuterBridge` now asserts the way over by the ford once the bridge falls. Scenario `sp-outer-ford` (green). There is no
`sp-replan-bridge-blown` on backend, and a scenario cannot drop a bridge (`BuildingDamage` is `NoScenario`), so the blown case is the rail.

⚠⚠ **Yours to decide — the imported land-mini's ford road is DRY.** 📐 Along the road through the ford the ground is 60.41 … 61.6 m and the water level is 60: the importer
keeps the road's posts, so the Ford link's depth is **0** (band 1) and every vehicle passes, a 0.3 m car included. The authored 0.6 m exists only beside the road. To get a
real 0.6 m ford the road's posts must dip to the bed there (or the synth authors that road grade at level − 0.6).

📌 Found and fixed on the way (CE-3864): on the imported set the ford road's entering leg was not marked Water, so a HMMWV and an ordered man stopped at the river polygon's edge.

**Also:** your `SparseTerrainFixtureTests` 7/13 red is only the missing `netconvert`: with `scripts/install-sumo.sh` they are **16/16** on backend.

**Still owed to you:** B1 ③ `OpenWaterSteer` (S-5) — next.
