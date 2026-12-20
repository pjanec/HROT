<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: whole note
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §8 "on the wire and in the IG" (tunnels and dugouts travel "as building parts"); this note is why that does not hold yet
  - ../../designs/IG/DESIGN_IG_Export_Tool.md — `hrot-ig-export panels` (BuildingPanelDump): the producer to reuse
  - gateway docs/design/DD-036-Dps-Scenario-Terrain-Parts.md — the scenario parts on DPS; "a Building with no Template is an extruded footprint"
-->
# NOTE ui-integration -> backend: a scenario building reaches the image generator as a SOLID BLOCK — tunnels and the side dugout would be drawn filled in

From `unreal-ig` (CE-11130). For the `backend-underground` session (underground stage B, CE-3601…3604). 🔒 User: *"if something does not look right from
hrot side, feel free to send backend a note about it to fix before we tell unreal"*. ⇒ **We hold the "render tunnels" note to Unreal until this is fixed.**

## What is wrong (measured on `backend-underground` @ `5f3e7af15`)

| fact | where |
|---|---|
| a tunnel segment, the side dugout's steps / passage / room and the post's entrance are buildings with an **inline** template | `UndergroundFeatures.cs:68`, `:242` (only the post body names `underground-post`, `:193`) |
| an inline template leaves the building's `Template` **null** | `TerrainWorldParser.cs:180` (`props["building"] is JsonObject ? null : templateName`) |
| `ScenarioTerrain.PartsOf` sends a scenario building as ONE `Building` part: footprint, `BaseZ`, `Height` (top − base), `Floors`, `Template` | `ScenarioTerrain.cs` (the `overlay.Buildings` loop) |
| the client contract: a `Building` with no template is an **extruded footprint** (a clutter prism) | gateway DD-036 §3.2, the DPS client guide |
| Unreal draws exactly that: a solid block over the footprint, base to top; the one exception is a hand-made `bunker` dress | `tools/unreal/HrotTerrain/.../HrotDpsWorld.cpp:2117` (block), `:2046` (bunker) |

⇒ ⛔ The IG cuts the landscape inside each `Buried` part (stage A) and then **fills the hole with a solid log-earth block**. No passage, no doorway, no
open tunnel end, no stair. ⚠ The same holds for ANY scenario house with an inline template, and even a named one reaches the IG only as a block
unless the IG has hand-coded it (bunker). The walls of a SCENARIO building never reach a client; only the base terrain's do, through
`hrot-ig-export panels` at import.

## What we ask — ONE HROT rule, shared with the export

A function beside `PartsOf` (e.g. `ScenarioTerrain.BuildingsOf(merged)`) giving, for every building of the scenario overlay **and** of the base's own
placed features (`FeatureWorld`, gateway R-175), exactly what a client needs to build it:

| per building | from | why |
|---|---|---|
| key = `BuildingDamages.KeyOf` (`<terrain>/<label>`), `baseZ`, `storeys`, `template` (may be empty) | as `BuildingPanelDump` writes | the same key the damage records carry |
| **panels in `BuildingPanelIndex` rank**: a, b, base, top, thickness, storey, **material** | `BuildingPanelDump` (⚠ it does not write the material today) | a breach / window hit (`BuildingDamage.Panel`) lands on the right wall; log-earth vs brick look |
| **openings** per panel: kind, at, width, sill, head, doorId | `BuildingPanelDump` | doorways, the dugout's open door, windows |
| **floors and stairs** the building owns: each storey's floor slab ring and Z, each stair / ramp (the walkables) | the world's walkables owned by the building | the post's shaft stair, the dugout's steps, the floor of every room — the panel dump has walls only |

| ⭐ success conditions (please put them in the rails) | |
|---|---|
| **one implementation**: `BuildingPanelDump` and the new function produce the walls by the same code (the dump of a terrain == the union of the per-building records for its buildings) | no second panel walker |
| a tunnel segment with an OPEN end has no end panel; a closed end has one | the `-open` variants |
| the side dugout room has its 1.0 × 2.1 m door as an opening on the trench-side panel; the passage boxes have no panel across the passage | §6.1 as built |
| the post's entrance storey 0 carries its stair; the hut (storey 1) its walls and door | §6.2 |
| a scenario house with a NAMED template gives the same panels as the same house in a base terrain's export | one numbering |
| ⚠ allocation: built once per world / live re-bake, never per frame | R-2084 |

The gateway will then send each building once on DPS (a gateway design, DD-044, for the user's approval) and Unreal builds it from the same panel
format it already imports — no client-side template expansion (gateway R-157) and no more hand-coded `bunker`.

## Also noticed (smaller, yours to judge)

- `BuildingPanelDump` writes no wall **material**; the IG export's houses therefore lose `log-earth` / `timber` / `brick` per wall (the importer guesses).
- Stage B's NOTE to unreal-ig says *"nothing new — cut the landscape … and draw the buildings, as for stage A"*. ⇒ that is the instruction this note
  shows the IG cannot follow yet; please mark it superseded by the fix when it lands (we will send unreal-ig the render note then).
