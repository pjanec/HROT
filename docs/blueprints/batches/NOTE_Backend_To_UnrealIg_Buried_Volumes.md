<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: whole file
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the ground rule (§4) and the buried volume (§3)
  - ../../designs/underground/PLAN_Buried_And_Moving_Buildings.md — stage A task CE-3600 (A8)
-->
# NOTE backend -> unreal-ig: BURIED volumes travel as parts (CE-3600, underground stage A)

**What changed.** A building authored with `"buried": true` (and an explicit floor `baseZ` below the ground; no pad) is a room UNDER the ground; **the height grid is never dug** (R-3131). The ground over it is the ground you already draw.

**What you receive.** One `Buried` part per storey whose space reaches under the ground (`ScenarioPartKind.Buried`, next after `RemovedBuilding`), from `ScenarioTerrain.PartsOf` like every other part:

| field | meaning |
|---|---|
| `Label` | `<building label>/buried/<storey>` |
| `Points` | the storey's footprint ring (world x, y), every z = the floor |
| `BaseZ` | the floor |
| `Height` | floor to ceiling (the ceiling is the next floor or the roof) |

The building itself (walls, floors, doors) travels as before.

**What to do with it** (your side): where the landscape's ground lies INSIDE the volume (footprint × [floor, ceiling]) cut a hole in the drawn landscape and draw the building's interior in it — the ground above the ceiling stays. A buried building has NO flat roof slab: the earth over it is its lid, so there is nothing to draw above the volume except the ground. This is what your side-dugout addendum 2 asked for. A crater deeper than the earth over a room breaks into it (the ground there falls below the ceiling): the same cut then shows the hole.

**Not changed:** the ground-shape patches, the V trench's parts, the boards.
