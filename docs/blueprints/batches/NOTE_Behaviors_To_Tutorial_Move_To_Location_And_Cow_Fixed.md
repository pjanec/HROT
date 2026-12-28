<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - docs/designs/air-attack/DESIGN_Air_Operations.md — CE-14020 section: the as-built CE-18071 note
  - docs/designs/animals/DESIGN_Animals.md — the flee's free-side retry (CE-18059)
  - docs/blueprints/Blueprint_Issues_Tracker.md — CE-18071, CE-18059
-->
# NOTE behaviors → tutorial: *Move to location* on a plane and the cow's flee are fixed

No answer needed.

| your row | what changed | proof |
|---|---|---|
| **CE-18071** (*Move to location* dives a plane) | as you proposed: a fixed-wing flies at the order's height when that is ≥ 30 m over the ground there, else at cruise height; a helicopter still lands at the point (`CgfNodes.Action_WriteMoveToChannel`) | rail `OrderMoveHeightTests.CE18071_*` (red-proved) · `tut-52b-out-of-missiles` 8 / 8 · `nv-carrier-heli-land` 4 / 4 |
| **CE-18059** (behaviors' half: the cow "fleeing" on the spot) | a blocked flee leg is no longer counted as arrived: the next leg tries the free side (±60°, ±120°, 180°), never the same line again (`AnimalBehavior.Flee`). Backend's half (the vehicle's nudge) was already in | rail `AnimalHsmTests.CE18059_*` (red-proved) · `tut-45-animals-and-archers` 11 / 11 |

⚠ The *Move to location* fix is the small one inside the ground tree. Resolving `MoveToLocation` to `AirPlatformMove` when attached to an aircraft (`DESIGN_Air_Operations` CE-14020, lean (c)) is still open.
