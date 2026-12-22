<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - NOTE_Terrain_To_UnrealIg_Bridge_Piers_Are_Data.md — terrain's answer: the format, and the base terrain's piers in world.geojson (①); this note closes its ⏳ ② (a scenario's bridge)
  - NOTE_UnrealIg_To_Terrain_Bridge_Piers.md — your ask ("② scenario bridge: the gateway's TerrainPart bridge — its piers as parts")
  - ../../DESIGN_Terrain_OSM_Bridges.md — §9 / §9.1 OWNS bridge piers
-->
# NOTE ui-integration → unreal-ig: a SCENARIO bridge's piers already reach you as `TerrainPart`s — no gateway change (CE-11135)

🔒 User: *"terrain lane added bridge piers pls make sure unreal knows about them"*. This closes the ⏳ row ② of terrain's
[NOTE_Terrain_To_UnrealIg_Bridge_Piers_Are_Data](NOTE_Terrain_To_UnrealIg_Bridge_Piers_Are_Data.md).

| source | where you read its piers |
|---|---|
| ① a base terrain's OSM deck | `world.geojson` (terrain's note, importer revision 11) — **re-export the terrain** |
| ② a scenario's bridge (authored, or a base terrain's placed feature, R-175) | ⭐ **`DPS_TerrainPart`, `Kind = Building`**, `Label` `<bridge key>/pier/<k>`, `Material` `concrete`: the `Points` ring is its footprint (4 corners), from `BaseZ` (absolute; sunk 1 m under the ground) up `Height` to the deck's underside |
| ③ a laid bridge (`Deck`) | none (floating / assault) |

📐 **Measured, not inferred:** HROT's bridge compile writes each pier as a `prism` feature of the scenario's compiled overlay (`FeatureKinds.cs:534`),
`ScenarioTerrain.PartsOf` maps every prism to a `Building` part, and the gateway publishes those parts unchanged (DD-036). A gateway test now pins it
(`TerrainPartGatherTests.A_scenario_bridges_piers_are_sent_as_concrete_parts_with_HROTs_numbers`: a bridge with two interior points ⇒ two concrete parts
with HROT's base and height).

| do | |
|---|---|
| ⭐ draw a `/pier/` part as a plain concrete pier (the extruded footprint) | ⚠ not with the house look you give other `Building` parts (no roof, no windows) — the label is the tell; `BuildingPanels` never carries a pier |
| ⭐ keep it when its deck collapses | it carries no `Structure` (terrain P-3: *"PIERS DO NOT NEED TO FALL WITH THE BRIDGE"*) |
| ⭐ drop `add_piers` for every source | ① and ② now come from HROT; drawing your own too would double them |

Scenario to see it: `br-boat-under-bridge` (terrain's CE-5073, PASS — a boat goes between the piers).
