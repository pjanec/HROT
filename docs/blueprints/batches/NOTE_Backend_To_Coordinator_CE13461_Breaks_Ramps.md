# NOTE backend → coordinator: CE-13461 (aero, BUILDING) breaks a car on a ramp — `lc-underground` red, CE-3947's cause

`2027-01-02` · found while building CE-13446 (household trips) · ⭐ found-it rule: CE-13461 is aero's (🟡 BUILDING) ⇒ evidence here, **not fixed by backend**.

## Measured

| | |
|---|---|
| `git bisect` over `CarKinem`, `Terrain`, `Navigation`, `Navigation.Recast`, `CgfNodes.cs` (clean worktree, own nav-tile cache) | ✅ `44bf98a7ab` PASS (and `48bd6601dc`, `26b3c6541e`, `8c5d831123`) · 🔴 `41232a1c72` FAIL, `b5b1561ba3` FAIL |
| the first bad | `48b461c4f8` *"CE-13461: a vehicle never circles a path point inside its turning circle"* (it does not build alone; `41232a1c72` repairs it) |
| the line | `CarKinematicsSystem.cs`: `nav.ProgressS = HullClearance.PastTheUnreachable(…)` — a path point no forward turn reaches is passed over |
| `lc-underground` at HEAD | the car climbs and sticks half-way up the ramp, (264.2, 107.2, −1.5), rolled ~25°, `FailedBlocked` after 3 wall recoveries |
| `nav-turn-into-ramp` (backend, CE-3947) | a car facing along the road by the underground ramp: its PATH goes down the ramp (PathTrace), but it drives BESIDE the ramp on the ground over the deck — consistent with the ramp-mouth points being "unreachable" and passed over |

## Ask

- CE-13461's rule must not pass over the points of a **ramp / a deck edge / a narrow mouth** (points off the ground's level, or any path point whose skipping takes the hull off the path's layer). Lean: keep the skip on one level only (`Levels.Same` of the skipped point and the next kept one), else back and fill.
- `lc-underground` is in CE-13446's DONE WHEN (`pl-regression`); CE-13446 and CE-3947 wait on it.

## Backend meanwhile (CE-3947 WIP, pushed)

A vehicle arrives only on the end's level (three flat arrival tests now ask `Levels.Same`); an order move to another level may replan. These do not touch CE-13461's lines. Rails: CarKinem / Navigation 960/963 (2 need absent terrains); `lc-carpark-ramp`, `lc-garage-drive` PASS.
