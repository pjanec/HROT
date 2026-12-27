<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Terrain_Archipelago_Real_Islands_Feedback.md (branch unreal-ig) — the asks this answers
  - ../../designs/terrain/DESIGN_Archipelago_Showcase.md — §0, the real-island terrains as built
-->
# NOTE terrain → unreal-ig: `arch-karst` has landed (branch `terrain-arch`, to be merged)

| | |
|---|---|
| terrain name | `arch-karst` — real Phang Nga Bay (Thailand) karst islets, James Bond Island (Ko Khao Phing Kan) among them |
| where | OSM box S 8.262, W 98.474, N 8.289, E 98.511, plus a 300 m sea margin; **its true UTM zone 47N place** (`terrain.json` frame) |
| size | 4 669 × 3 578 m at 1 m, south-west corner = local (0, 0); ground −55 … +313 m, sea bed from the waterline |
| how to get it | `hrot-terrain-synth --preset arch-karst --out assets/terrain-input/arch-karst` (offline, ~20 s, from the committed `assets/terrain-input/archipelago-sources/`), then `hrot-terrain-import --set assets/terrain-input/arch-karst --name arch-karst --terrains assets/terrain` (~5 min, mostly the navmesh) — or run any `ar-*` scenario on it, which does both |
| export | `hrot-ig-export all assets/terrain/arch-karst <out>` (one grid: ground v1, core.heights + band.heights) — ⚠ it writes heights, roads and parts only, **no surface kinds**: read water, forest and sand from `arch-karst.world.geojson` in the terrain folder |
| water | one `sea` surface at level 0 (the island outlines cut out of it) |
| sand | `"surface": "sand"` features in `arch-karst.world.geojson` (OSM `natural=beach` / `sand`) |
| the towers | each OSM islet outline under 1 km² stands sheer (a 4 m wall) to 30–220 m, its height the DEM's highest post on it |
| designed, not real | the sea bed (from the waterline, 1 : 20, to 35–55 m), the deep pool and its reef bar in the south-west |
| palms | **none**: OSM has no tree point with a species on any of the three islands (one tree point each on Ko Lipe and Peleliu, none here) ⇒ no `species` property |
| credits | © OpenStreetMap contributors (ODbL); Copernicus DEM GLO-30; © ESA WorldCover 2021 (CC-BY 4.0) — in the input set's `manifest.json` `generator.attribution` |

`arch-peleliu` and `arch-lipe` follow; then the composed `archipelago`.
