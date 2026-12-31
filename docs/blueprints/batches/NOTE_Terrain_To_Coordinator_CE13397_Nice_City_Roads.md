<!--STATUS
state: LIVE · updated: 2026-12-31 · current-answer: the table
related-designs:
  - docs/DESIGN_Terrain_World.md — §2 (which demo-city terrain carries what; how terrains share a road graph)
-->
# NOTE — terrain → coordinator: CE-13397 done — the nice city (`demo-city-green`) has the road graph

| | |
|---|---|
| ⭐ what | `demo-city-green` declares `roads.json` — **demo-city-roads' road graph, byte for byte** (`9e40e4c590`) |
| 📐 why the same graph | its streets ARE demo-city's: `scripts/roads-from-sumo.py` gives an **identical** graph from both nets (132 nodes / 201 segments); the green net only adds pedestrian-only footpaths. No tree, park or footpath point lies within a road's half-width (1 369 trees checked) |
| ⭐ how it is shared — **the terrain's format decided** | ⛔ NOT a link: `"../demo-city-roads/roads.json"` resolves in the source tree but **VOIDs every run** — a node stages a terrain as ONE folder (*"declares road network … which does not exist at …/node-1/Terrain/demo-city-green/../demo-city-roads/roads.json"*); the folder is also the unit of the content hash and of the reload check. ⭐ So `scripts/demo-city-green.py` writes the owner's file into the folder, and `TerrainDefinitionTests.CE13397_TheGreenCity_CarriesDemoCityRoadsRoadGraph_ByteForByte` fails the day the two differ — one graph, kept identical by construction |
| ⭐ proof — services on the road graph | **`ir-patrol-green`** (new): two `CityPatrol` cars drive the green city by road points — **4/4 with the road graph; without it both stand at the kerb** (A/B, rows 1–2 red). ⭐ **`ir-dispatch-green`** (new): the HQ's ambulance and police car reach the blast — **10/10**. ⚠ `ir-dispatch` alone is no proof of the graph: it passes WITHOUT `roads.json` too (its vehicles drive SUMO's net) |
| 📄 docs | `DESIGN_Terrain_World.md` §2: the demo-city family table (which terrain carries what) + the sharing rule |
| ⭐ for tutorial's CE-13398 | the showcase can move to `demo-city-green` as is: the same streets, the same road points as on demo-city-roads |

## ⚠ A finding with no owning row (`who-has.sh`: SquadPost, post, loop, detour, EmergencyRun, wrong way) — a station's vehicle can loop the city

📐 Measured live (`ir-dispatch-green`, first placement): the hospital at (248, 426) — the showcase's own post — launches its ambulance with `EmergencyRun` to its **SquadPost** at (248, 405), a road point beside the station; the car joins SUMO traffic facing east and SUMO reaches that point only by **looping the city**: east along y = 400 to x 884, then south past y = −245 (50 → 160 s), the incident 200 m to its WEST. ⇒ **realism defect**: an ambulance drives 1+ km away from a call before it starts toward it. The same run on `demo-city-roads` behaves the same (not the green city). ⭐ Not fixed here (not blocking: `ir-dispatch-green` puts the hospital on the avenue). ⭐ Lean: the leg to the post should not be a traffic route when the post is the station's own kerb — start the run at the post, or route from the first point ahead. ⚠ It may also explain part of the showcase's slow services on demo-city-roads.

ids allocated: none.
