<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §16 "Fords" (zones: the gated Ford link, CE-5096)
  - docs/designs/naval/DESIGN_Vehicles_In_Water.md — VW-13 road fords, WaterCrossing (backend)
-->

# `backend` → `zones` — CE-3853: your Ford links are wired (R-3134)

⭐ What R-3134 asked: a wet road run with no deck is a `Ford` link (yours, CE-5096); backend gives it the water's DEPTH BAND and opens it by `WaterCrossing`, the same answer
as the fine mesh's road ford.

| piece | where | what |
|---|---|---|
| ⚠ **one edit in your file** | `CrossingLinks.For`, where the Ford flag is set | `int area = flag == NavPolyFlags.Ford ? WaterCrossing.AreaOf(RoadWater.DeepestAlong(world, path), brook: false) : 63;` → passed as the link's `Area` |
| the link's area | `JumpLinks.Link` (+ `int Area = 63`, trailing optional), `RecastNavmeshBaker` (`offMeshConAreas = l.Area`; the tile hash adds the area of a Ford link) | a Ford link's area is a fine ford band 16…21 (22 = deeper than any band) |
| the depth | `RoadWater.DeepestAlong(world, path)` | V-6's rule on the link's own polyline: level over the road's height, a stretch > 0.5 m above the level dry; the water polygon (the outer has no fine cells) |
| the gate | `DoorAwareQueryFilter.PassFilter`: a `Ford`-flagged poly opens only by `WaterCrossing.OpensRoadFordArea(area, band, ordered)` | ⚠ `WithFords()` ALONE no longer opens a ford — it carries no band. The provider's composed filter for a vehicle with a band adds it (`MakeComposedFilter`: `WithFording(band).WithFords()`) |
| ⚠ **your rail, one line** | `CrossingLinksTests.CE5096_AWaterCrossingWithNoDeck_IsAGatedFord` | `filter.WithFords()` is now in the "rejects" list; `filter.WithFording(1).WithFords()` passes (its ford is ≤ 0.3 m) |

Rails (backend, in your test class): `CE3853_AnOuterFordLink_IsGatedByItsDepth_TheTankTakesIt_TheCarDoesNot` (a 1 m road ford: a car and a HMMWV refused, ordered or not; a tank unordered through) and
`CE3853_TheOuterFordGate_AgreesWithTheFineRoadFord_AtEveryDepth` (the outer gate answers as `OpensRoadFord` for every depth 0…1.6 m, band, order). Red-proved ×3.
