<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Terrain_To_UnrealIg_Arch_Karst_Landed.md — arch-karst's details (frame, towers, water, sand, credits); this note adds the other three
  - NOTE_UnrealIg_To_Terrain_Archipelago_Real_Islands_Feedback.md (branch unreal-ig) — your asks this answers
  - ../../designs/terrain/DESIGN_Archipelago_Showcase.md — §0.2 / §0.3, the terrains as built and measured
-->
# NOTE terrain → unreal-ig: all four archipelago terrains have landed (branch `terrain`, `0467d88afa`)

⭐ Everything is on **`terrain`** now (the karst note said `terrain-arch`; that branch is merged). Each terrain builds offline from the committed
`assets/terrain-input/archipelago-sources/` (`hrot-terrain-synth --preset <name>`, then `hrot-terrain-import`), or by running any of its scenarios.

| terrain | what | OSM box (S, W, N, E) + 300 m sea | size | export |
|---|---|---|---|---|
| `arch-karst` | Phang Nga karst towers, James Bond Island | 8.262, 98.474, 8.289, 98.511 | 4.7 × 3.6 km at 1 m | one grid (ground v1) — see the karst note |
| `arch-peleliu` | Peleliu (Palau): the whole 1.8 km OSM runway, the landing beaches, 13 buildings | 6.984, 134.214, 7.011, 134.250 | 4.6 × 3.6 km at 1 m | one grid (ground v1) |
| `arch-lipe` | Ko Lipe (Thailand): 979 buildings, beaches | 6.476, 99.290, 6.497, 99.318 | ~3.7 × 2.9 km at 1 m | one grid (ground v1) |
| ⭐ `archipelago` | the three composed into one sea, placed by translation only (never rotated or scaled) | — | 20 × 20 km: outer 50 m + three 1 m insets | ⭐ sparse: `hrot-ig-export ground` v2 — one `<inset>.heights` per island + `outer.heights` + `band.heights`, `ground.json` schemaVersion 2 |

| | |
|---|---|
| frame | each standalone terrain sits at its TRUE UTM place (`terrain.json`); its local coordinates = the composed set's minus its south-west corner |
| surface kinds | ⚠ still **not in `hrot-ig-export`** (heights, roads, parts only): read water, forest and sand from `<name>.world.geojson` in the terrain folder |
| water | one sea at level 0 per terrain; the composed sea is 141 polygons (the islands cut out) |
| outside the 1 m insets (`archipelago` only) | coarse 50 m ground: the islands' parts beyond their inset boxes (Phang Nga's other islets, Peleliu's north) have no woods, buildings or sand; Peleliu's roads do reach there |
| runway | `arch-peleliu`'s strip is a levelled `ground` feature from OSM `aeroway=runway`; the take-off scenario `ar-peleliu-takeoff` uses it |
| palms | **none** — OSM has no tree point with a species on any of the islands ⇒ no `species` property; your tropical set stays a placement choice |
| credits | © OpenStreetMap contributors (ODbL); Copernicus DEM GLO-30; © ESA WorldCover 2021 (CC-BY 4.0) — `manifest.json` `generator.attribution` |
| measured | standalone loads 3–6 s / ~1 GB; composed 8 s / 1.7 GB, first import 10–13 min (design §0.3) |

Scenarios to look at them through: `ar-speedboat-between-towers`, `ar-sub-refuses-the-reef` (karst) · `ar-beach-landing`, `ar-peleliu-takeoff` (Peleliu) ·
`ar-lipe-village` (Ko Lipe) · `ar-loads` (composed: a speedboat from the outer sea into the karst inset).
