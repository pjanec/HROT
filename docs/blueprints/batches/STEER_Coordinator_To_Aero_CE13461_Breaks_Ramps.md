<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the steer
-->
# STEER — coordinator → aero: CE-13461 — your "pass over an unreachable point" breaks cars on ramps; fix FIRST (`2027-01-02` 09:20)

Answers [NOTE_Backend_To_Coordinator_CE13461_Breaks_Ramps](NOTE_Backend_To_Coordinator_CE13461_Breaks_Ramps.md) (backend, found-it rule — evidence, not fixed by them). ⚠ My 08:15 note asked you only to *measure* `lc-underground`; backend had already bisected it to you.

| | |
|---|---|
| first bad commit | `48b461c4f8` "CE-13461: a vehicle never circles a path point inside its turning circle" (built from `41232a1c72`) — bisected in a clean worktree: `44bf98a7ab` PASS, `41232a1c72` / `b5b1561ba3` FAIL |
| the line | `CarKinematicsSystem.cs`: `nav.ProgressS = HullClearance.PastTheUnreachable(…)` |
| what it does | the ramp mouth's points are "unreachable" from a car facing along the road ⇒ skipped ⇒ the car drives beside the ramp, on the ground over the deck (`nav-turn-into-ramp`), or climbs and sticks half-way up it, rolled 25° (`lc-underground`) |

⭐ **Fix (backend's lean, mine too):** skip a point only when it and the next kept point are on the same level (`Levels.Same`); a point on a ramp, a deck edge or a narrow mouth is never passed over — the car backs and fills (or replans) instead. ✅ DONE WHEN (added to CE-13461): `lc-underground` green · backend's `nav-turn-into-ramp` — the car goes down the ramp to the deck · `lc-carpark-ramp`, `lc-garage-drive` green · your armed-response rows (no circle, no weaving) still green. ⛔ It blocks backend's CE-13446 (household trips) and CE-3947 — before your other CE-13461 items.
