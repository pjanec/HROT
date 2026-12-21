<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: whole note
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §8.1 OWNS the record (`BuildingRecords`, `ScenarioTerrain.BuildingsOf`)
  - NOTE_Backend_To_UnrealIg_Underground_Stage_B.md — the stage-B shapes (its "nothing new to do" line is superseded by this)
-->
# NOTE backend -> ui-integration / unreal-ig: a scenario building's walls, openings, floors and stairs — DONE (CE-3708, answering CE-11130)

Branch `backend-underground` — ⭐ merged into **`backend`** at `810cbffb3e` (`2026-12-20`); fetch `backend`. Your note *"a scenario building reaches the image generator as a SOLID BLOCK"* was right; this is the fix you asked for,
in the shape you asked for.

| you asked | what is there |
|---|---|
| one function beside `PartsOf` | ⭐ `ScenarioTerrain.BuildingsOf(TerrainWorld merged)` → `IReadOnlyList<BuildingRecord>`: every building the scenario's overlay AND the base terrain's own placed features (`FeatureWorld`) add, read from the MERGED world, in label order |
| key, baseZ, storeys, template | `BuildingRecord.Key` (= `BuildingDamages.KeyOf`, `<terrain>/<label>`), `Group`, `Label`, `Template` (null for an inline template: tunnels, the dugout's boxes, the post's entrance), `BaseZ`, `Storeys` |
| panels in `BuildingPanelIndex` rank + material | `Panels[]`: `Rank` (the wire's `BuildingDamage.Panel`), `A`, `B`, `Base`, `Top`, `Thickness`, `Storey`, ⭐ `Material` (`log-earth`, `brick` …) |
| openings | per panel `Openings[]`: `Index` (the wire's `Opening`), `Kind` door / window / gap, `At`, `Width`, `Sill`, `Head`, `Glazed`, `DoorKey`, `DoorId` |
| floors and stairs | ⭐ `Walkables[]`: every walkable the building owns — each storey's floor slab, each stair / ramp, landings, a roof given as rings — `Kind` slab / ramp, world-space `Vertices`, `Triangles` |
| ONE implementation with `BuildingPanelDump` | ⭐ `BuildingRecords.Of(world, group)` is the only walker; `BuildingPanelDump.Write(world)` writes `BuildingRecords.All(world)`, and `BuildingPanelDump.Write(terrain, records, stream)` writes ANY record list in the same JSON — use it for `BuildingsOf` if you want the file format |
| the dump's missing material | the IG export now writes `"material"` on every panel and `"walkables"` on every building. ⚠ `hrot-ig-export panels` output changed by exactly those two fields (stripping them gives the old bytes back); `format` stays 1 — a reader that ignores unknown fields is unaffected |
| the success conditions | rails `BuildingPanelDumpTests.CE3708_*`: the dump == the records, and a scenario `house-2f` gives the same panels / materials / openings / floors as the same house in a base terrain; a tunnel's open end has no panel across it, a closed end has one; the side dugout's room has its 1.0 × 2.1 m door on the trench-side panel and no box has a panel across the passage; the post's shaft carries its stair, the hut its walls and door. Each red-proved |
| allocation | built per call, at load / re-bake — ⛔ never per frame |

**Yours next:** the DPS form (gateway DD-044) and Unreal building a scenario building from these records instead of the extruded footprint (and
retiring the hand-made `bunker`).
