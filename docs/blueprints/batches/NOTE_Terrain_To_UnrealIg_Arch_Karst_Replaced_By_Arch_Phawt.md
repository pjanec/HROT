<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
known-rot: NOTE_Terrain_To_UnrealIg_Arch_Karst_Landed.md — its terrain (`arch-karst`, Phang Nga) no longer exists
related-designs:
  - ../../designs/terrain/DESIGN_Archipelago_Showcase.md — §0 / §0.2 "Phang Nga → Ko Phawt", the as-built
  - NOTE_Terrain_To_UnrealIg_Arch_Karst_Landed.md — the terrain this replaces
-->
# NOTE terrain → unreal-ig: `arch-karst` is REPLACED by `arch-phawt` (Ko Phawt, Myanmar)

🔒 User, `2026-12-27`: *"Replace Phang Nga with Ko Phawt"* (CE-5510). Phang Nga's karst could not be shown with its islands whole: the
whole cluster needs a 2.9 × 7.6 km box, over the OSM import's 6 km side limit (Q-O3). Ko Phawt's whole group fits 4.8 × 6.0 km.

| | |
|---|---|
| terrain name | ⭐ **`arch-phawt`** — ⛔ `arch-karst` is gone (recipe, preview and sources removed) |
| the place | Ko Phawt Kyun and its islands, Mergui Archipelago, Myanmar: OSM box S 10.810, W 98.170, N 10.8642, E 98.214 + a 300 m sea margin; its true UTM zone 47N place (`terrain.json` frame) |
| size | ≈ 5 393 × 6 580 m at 1 m, south-west corner = local (0, 0) |
| how to get it | `hrot-terrain-synth --preset arch-phawt` (offline, from the committed `assets/terrain-input/archipelago-sources/phawt*`), then import as before; the scenario suite does both when `assets/terrain-input/arch-phawt` is missing |
| what it is | forested hills (WorldCover forest, 502 ha), beaches; ⛔ no karst towers (no island is steepened) |
| designed, not real | the sea bed (shelving from the waterline: the real sand flats between the islands are ordinary water), the deep pool and its reef bar W of Ko Phawt |
| composed `archipelago` | its inset is now `phawt` (was `phangnga`), at composed −8696 … −3903, −2989 … 2991 |
| credits | © OpenStreetMap contributors (ODbL); Copernicus DEM GLO-30; © ESA WorldCover 2021 (CC-BY 4.0) |
