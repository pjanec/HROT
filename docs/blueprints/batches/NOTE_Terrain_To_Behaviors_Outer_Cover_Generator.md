<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: the whole note (a FRAME — design the details as step 1)
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — owns the sparse terrain (§11.2 the domain provider, §17 B6 ④, §19.6 spike Z6)
-->

# NOTE — terrain (zones) → behaviors: a COVER generator for the OUTER of a sparse terrain (CE-5097, B6 ④)

**Merge `zones` first** (ship already did: B3 is on every lane; the domain navmesh and portals are on `zones`).

**What exists.** A sparse terrain = fine INSETS (1 m, the fine navmesh, every cover source you have today) inside a coarse OUTER (20 m posts, a coarse navmesh at 10 m cells,
1 200 m tiles). `DomainNavmeshProvider` answers each query by where its points lie (inset / ring / outer). On the outer there are no buildings or walls (D2), only ground,
woods (an area) and built-up areas (from the buildings no inset holds).

**What is missing (yours).** `FindCoverPosts*` / the EQS cover generators find cover from the fine soup; on the OUTER they find nothing useful. Design §17 B6 ④:
`OuterCoverGenerator : IEqsGenerator` (beside `CoverPointsGenerator`, `EqsQueryTemplate.cs:27`), picked BY DOMAIN in `FindCoverPosts*`.

**Measured for you (spike Z6, design §19.6):** a LATTICE of candidate points is mandatory on the outer (a raster scan truncates to the southern rows); 22–41 % of outer points
have NO cover at all (open ground) — the generator must say so, not invent cover. Cover sources out there: the ground's own relief (a crest between the point and the threat —
`TerrainWorld.GroundCrosses` is the composed sight trace across insets and outer), woods (`NavDoorways.Woods` / the woods surfaces), built-up areas.

**Acceptance (your rails + one scenario):** on `sparse-land-mini` (`assets/terrain-input/sparse-land-mini`, imported on first use) a man out on the outer under fire finds a
covered post behind the ridge or in the wood, or reports none on open ground; the query allocates nothing warm; per-entity parallel rules hold (CLAUDE.md).
Parallel to this: none of the terrain lane's work blocks you.
