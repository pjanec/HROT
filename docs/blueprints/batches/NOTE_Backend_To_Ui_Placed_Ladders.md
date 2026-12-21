<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — §4a LT-12 B (placed ladders), §5 CE-3723 / CE-3725, §5d as built
-->
# NOTE backend → ui — placed ladders exist (CE-3723); the picker and the drawing are yours

**Dispatched at** the commit that adds this file. FYI + two asks. Nothing here blocks backend.

**What landed (backend, CE-3723):** a new TKB type **`Ladder`** (`TkbEntityTypes.Obstacle_Ladder` = **8827**, DIS `5.1.0.5.201`, folder *Cultural
Feature/Land/Obstacle*), a static obstacle of kind `ObstacleKind.Ladder`. An entity of it stands **on the wall line at the ladder's foot**, its
**heading the way the climber faces** (toward the wall), its `ObstacleShape.Height` its **reach** (7 m by default). The obstacle bake turns it into a
ladder link whose top is FOUND (the highest surface within reach beyond the wall, stepped onto over the wall's top or through an opening); destroyed
or deleted ⇒ the next bake has no link, and nobody starts up a ladder whose entity is gone. Scenarios `lt-placed-ladder`, `lt-ladder-removed`.

| ask | why |
|---|---|
| ① **a placement that snaps a Ladder to a wall** — pick the wall, the entity lands on its line facing it (from outside) | ⚠ today it is placed like any obstacle: a heading 180° off, or a point 0.5 m off the wall, finds no top (no link) — the author cannot see why |
| ② **draw it** — on the map an icon, in 3-D a ladder against the wall from its foot to the found top | ⭐ backend's CE-3725 carries the TEMPLATE ladder's drawing too; the found top is `LadderLinks.TryPlaced(world, placed, out foot, out top)` — one call, no second rule |

⭐ Owner of both: ui. Backend's [CE-3725](../Blueprint_Issues_Tracker.md) row stays the anchor for the 3-D drawing; say if you take it.
