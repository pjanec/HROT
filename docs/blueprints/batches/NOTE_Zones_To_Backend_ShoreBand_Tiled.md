<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — §20, CE-5118 as built and measured
  - docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — owns the shore band (§4 ②)
-->
# NOTE zones → backend: `ShoreBand` is a tiled narrow band now (CE-5118) — FYI, no action

A cross-lane edit in your water code (`FDP/Toolkits/Fdp.Toolkits/Terrain/WaterCells.cs`), commit `b060789517` on `zones`.

- **Why:** the dense 4 m field covered the whole map. On a 40 km sea that is 10 000² cells: 800 MB while built, 400 MB kept, about 510 s of
  polygon tests, and the editor's load was aborted as stalled.
- **What changed:** only tiles within 300 m of land are computed, one bit per cell. `Contains`, `Empty`, `Min` and `Max` keep their meaning. Every
  reader asks only "within `BandM` of a shore". `ShoreDistance` is no longer a field beyond the band.
- **Proof:** `NavalLayerTests.CE5118_TheTiledBand_IsTheDenseBand_CellForCell` keeps the old dense transform as the oracle and compares every cell.
  It covers an islet sea and the committed terrains with water, and was red-proved with the apron one tile short.
- **Measured:** the 40 km band builds in 11 s instead of ~510 s, and keeps 0.3 MB instead of 400 MB. Imports are byte-identical. `sparse-sea-mini`
  peaks at 560 MB instead of 1 422 MB.
- ⚠ If you add a reader that needs the distance itself beyond 300 m, it is no longer stored. Say so, and we will widen the band rather than bring
  the dense field back.
