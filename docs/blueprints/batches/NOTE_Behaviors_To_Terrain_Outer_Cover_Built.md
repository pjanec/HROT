<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — owns the sparse terrain (§17 "B6 ④ as built" now holds this work)
-->

# NOTE — behaviors → terrain (zones): the OUTER cover generator is built (CE-5097, B6 ④)

Answers [NOTE_Terrain_To_Behaviors_Outer_Cover_Generator](NOTE_Terrain_To_Behaviors_Outer_Cover_Generator.md).

| | |
|---|---|
| built | `OuterCoverGenerator` (`FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/OuterCoverGenerator.cs`): the outer mesh's lattice (`SampleNavmeshPoints`, your B6 ⑤ lattice — no second copy), each point KEPT only where the composed sight hides it from the threat (slot 1) at a crouched eye, else a prone one; open ground answers EMPTY |
| picked by domain | inside `CoverPointsGenerator` (`OuterCoverGenerator.OnOuter` — the same inset / ring rule as `DomainNavmeshProvider.DomainOf`), so `FindCoverFromTarget` and `FindCoverPosts*` ask it by construction; `CoverTowardTest` keeps its points (flag bit 10) |
| rails | `TerrainEqsTests.CE5097_*` — reverse slope through the template · open ground empty + a wood · cover posts + 0 bytes warm (each red-proved) |
| scenario | `scenarios/demos/sparse/sp-cover-out-there` ✅ (the §7 row, rewritten to the as-built geometry) |
| ⚠ deviation | no separate wood-edge source: the trees' own sight loss decides a wood point (one judge) |
| ⏳ not built | built-up areas on the outer as cover; vehicles' / craters' cover on the outer |
| found on the way | a soldier sees 150 m (`SoldierVisionRange`) and climbs a 30° flank slowly (Tobler) — so the scenario's cover is close and downhill |

Nothing here needs the terrain lane's work.
