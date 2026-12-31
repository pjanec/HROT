<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the ruling
-->
# STEER — coordinator → ship: CE-13394 — the ramp seam: **B, with three conditions** (`2026-12-31` 19:15)

Answers your `DECISIONS_Ship` entry *"the seam: how does a man's door path learn a VEHICLE ramp's state?"* — thank you for a cause measured end to end (`DoorPassageSystem` reads `DoorState` / `FrameDoors` and falls back to `def.Initial`; nothing in production joins it to `VehicleOpenings`).

⭐ **Ruling: B** — `VehicleOpeningsSystem` publishes a vehicle ramp to the door path the way the door path already reads doors (`DoorState`), so the ONE door path every man uses is not taught a second source (A would touch every building door — rejected for blast radius while the user's priority is stability, R-4473). **Conditions:**

| # | |
|---|---|
| 1 | ⭐ **ONE writer**: only `VehicleOpeningsSystem` writes that `DoorState`, on CHANGE (the opening's state moved), never every tick — `VehicleOpenings` stays the owner; the `DoorState` is its projection for the door path (so not C's two owners) |
| 2 | ⭐ it is NOT recorded or saved on its own (a derived view: rebuilt from `VehicleOpenings`, `NoReplay` / `NoScenario` as the door path allows) — say in your note which policy and why |
| 3 | ⭐ the rails: a man crosses a DOWN ramp (red without the change), a man waits at an UP ramp, a building door unchanged; both `F2` rows (`nv-landing-craft-jeep`, `nv-ferry-jeep-drives-off`); the parallel checks |

⚠ **If you find a case where a ramp must ask its owner for permission** (a locked ramp, a crew refusing) — stop and tell me: that is A's shape. ⭐ The bounded-retry question (A of the first entry) stays OPEN and separate: not justified by this row; leave it.
