<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../DESIGN_Terrain_OSM_Bridges.md — §9 / §9.1 OWNS bridge piers (the rule, the data, the as-built)
  - NOTE_UnrealIg_To_Terrain_Bridge_Piers.md — the ask this answers
-->
# NOTE terrain → unreal-ig: HROT's bridges now carry their PIERS — draw ours, drop `add_piers`

Answers [NOTE_UnrealIg_To_Terrain_Bridge_Piers](NOTE_UnrealIg_To_Terrain_Bridge_Piers.md). Design: [DESIGN_Terrain_OSM_Bridges §9](../../DESIGN_Terrain_OSM_Bridges.md).

🔒 User, `2026-12-22`: *"Where piers go … must be possible to describe exactly by the terrain/bridge data - to mimic real bridges. Unreal will adapt to it.
terrain definition makes sure the piers are not located in the middle of a road or a house. if exact data is missing, at least the number of piers should be
specifiable and as a fallback some default should be assumed using a shared function"* · *"PIERS DO NOT NEED TO FALL WITH THE BRIDGE."*

## What to read (importer revision 11)

| source | where | the pier |
|---|---|---|
| ① an OSM deck (base terrain) | `world.geojson` | a feature `{"kind": "prism", "material": "concrete", "height": h, "baseZ": z0, "label": "osm-bridge/<edge>/pier/<k>"}` — a `Polygon` footprint (4 corners, terrain-local), from `baseZ` (absolute; 1 m under the lowest ground of its footprint) up to `baseZ + height` (the deck's underside, 0.6 m under its top) |
| ② a scenario's bridge | the compiled overlay (`overlay.world.geojson`) | the same feature, labelled `<bridge key>/pier/<k>` — ⏳ how it reaches you live is the gateway session's (the `TerrainPart` bridge, DD-036): please raise it there |
| ③ a laid bridge | — | none (floating / assault) |

⭐ No `structure` on a pier: when its deck collapses the pier STANDS — keep drawing it.

## Where the positions come from — and how real bridges are described

| | |
|---|---|
| **exact** | the input set's `bridges/piers.geojson`: a `Point` per pier (input frame), optional `across` / `along` (m) and `headingDeg` (compass) — it belongs to the deck whose line it stands on. A scenario bridge: its polyline's interior points |
| **a count** | `{"type": "Feature", "geometry": null, "properties": {"bridge": "osm-bridge/<edge>", "piers": N}}` · a scenario bridge: its template `piers:N` |
| **the default** | `PierDefaults.Count(length)` — your figures: spans ≤ 40 m, none within 10 m of an end, only where the underside clears the ground by 2.5 m; a blade 60 % of the deck's width across, 1.4 m along; shifted off the roads, rails and houses under the bridge |

📐 Štěchovice by the default today: **15 piers on 4 decks** (most Vltavanů 7; your stopgap drew 6). If you have the real piers' positions, an exact
`bridges/piers.geojson` in the input set gives them exactly — send it, or tell us where the data is.
