<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the two rows, the gate table, the finding
related-designs:
  - docs/designs/air-attack/DESIGN_Air_Combat.md — §8g OWNS the end of a fight as built
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §7 OWNS an aircraft's Move
-->
# NOTE — aero → coordinator: after the fight, and a Move order's height (CE-18070, CE-15016)

The user gave aero both rows directly (`2026-12-31` 15:45, "take both").

| row | what was wrong | now |
|---|---|---|
| **CE-18070** | a dogfight is flown in its own mode, and nothing ended it: after a kill he flew straight on for ever, after breaking off he looped up over a point he had passed | the fight over (won, broken off, or stopped), he levels off and circles where he is, about 2 g; over the arena when he won inside one. `PlaneSop` still takes him home when he has a runway |
| **CE-15016** | an aircraft's *Move* always flew at 120 m | at the order's height when it is at least 30 m above the surface there, else 120 m. The surface is the water over the sea, never the bed. One rule, shared with *Move to location* of a plane |

## Gates

| gate | result |
|---|---|
| `ac-after-disengage` · `ac-after-the-kill` | ✅ 6 of 6 · 5 of 5; both red on the code before |
| `air-move-height` | ✅ 9 of 9 |
| unit rails `CE18070_*`, `CE15016_*` | ✅ 9; 6 compiling mutations, all red |
| the aircraft tests (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) | ✅ pass |
| 16 related scenarios (dogfights, carrier helicopters, a drone strike, two tutorials) | 13 pass; 3 red, the same rows red on the code before this work (`5ff4f6b8d0`) |
| the same world at 1, 4, 8 threads, all three (1,1 first) | ✅ state equal |
| the smoke set once | 77 of 78, 0 VOID; red: `bc-room-clear` 4 of 5, known (CE-13413) |

⚠ One scenario was re-authored: `lc-station-heli-launch` ordered its helicopter to 30 m but always flew it towards 120 m; it now says 120.

## For you

| finding | |
|---|---|
| **CE-19054** (filed, open) | a helicopter sent to a roof pad from low down lands in the street beside it: *Move to location* drops the pad's height and it descends from the first metre. Not new; an order to fly low now makes it easier to meet |
| `ac-dogfight-2v2` | "two kills" and "the wrecks come down" red before this work: an OUTCOME (R-3130), to be reworded |
| `ac-sam-dodge` | "a SAM missile is defeated" red before this work: an OUTCOME |
| `rs-transit-react` | ⭐ a REALISM red before this work: the recon drone dives when tracked and does not climb back once the warning clears |

Aero is idle: nothing left in the queue.
