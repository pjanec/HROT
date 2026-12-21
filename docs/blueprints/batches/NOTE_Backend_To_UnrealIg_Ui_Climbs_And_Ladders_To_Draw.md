<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — LT-8 (the crossing replicated, drawn from its kind and progress), §5f as built (CE-3725)
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9 the climb over a trench's edge (the Climb kind)
-->
# NOTE backend → unreal-ig + ui — climbs and ladders: what to draw, and where the data is

**Dispatched at** the commit that adds this file. Backend built the crossing (CE-3720…CE-3725, [DESIGN_Link_Traversal](../../designs/motion-models/DESIGN_Link_Traversal.md));
the drawing is yours. Nothing here blocks backend.

| what | where the data is | draw |
|---|---|---|
| ⭐ **a man ON a crossing** (a climb over a trench's edge, a ladder) | DDS topic **`EntityLinkTraversal`** (`dtLinkTraversal` = 271, `hrot-sim-desc`): `EntityId`, `Active` (1 on it, 0 once ended), `Kind` (2 Climb · 5 Ladder), `From` / `To` (x, y, z), `Start` (sim s), `Duration` (s). Sent at the START and at the END only. In HROT nodes: the `LinkTraversal` component on the body (replicated) | progress = (now − `Start`) ÷ `Duration`; the body's own pose already follows the path (`LinkTraversals.At`). ⭐ Ladder: upright, facing the rungs (`To − From` on the ground plane; reversed going down), a climbing clip; Climb: low, rolling over the lip. ⛔ No clip guessed from the position alone (a ladder looks like a teleporting z) |
| ⭐ **a building's ladder** (a template's `ladders` row, a tunnel's ladder shaft) | the building's record: `BuildingRecord.Ladders` (`LadderRecord`: `At` on the wall line, z its foot's floor; `TopZ`; `Facing` the climber's, toward the wall) — and the IG export (`BuildingPanelDump`) writes `"ladders": [{ "at": [x, y, z], "topZ": z, "facing": [x, y] }]` beside `walkables` | a ladder against the wall from `At.Z` to `TopZ`, its rails ~0.5 m apart, standing ~0.1 m off the wall |
| ⭐ **a placed ladder** (an entity, TKB `Ladder` 8827 — [NOTE](NOTE_Backend_To_Ui_Placed_Ladders.md)) | the entity: its position (on the wall line at its foot), heading (the climber's facing), `ObstacleShape.Height` = its REACH; its top is FOUND by `LadderLinks.TryPlaced(world, placed, out foot, out top)` (the same rule the navmesh uses — one call, no second rule) | the same ladder from the foot to the found top; ⚠ no link (too short, a blank wall): draw it leaning, its top at its reach |

⭐ Test scenes: `lt-ladder-roof`, `lt-tower-lookout`, `lt-tunnel-shaft-exit`, `lt-placed-ladder`, `lt-trench-climb-out`, `lt-trench-jump-in`
(`scenarios/demos/traversal/`). Say which of the three you take; backend's [CE-3725](../Blueprint_Issues_Tracker.md) row stays the anchor until then.
