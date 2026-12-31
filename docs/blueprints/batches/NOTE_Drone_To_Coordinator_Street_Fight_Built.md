<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole file
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — OWNS the street fight (§13; as built §13.5)
  - HANDOFF_Coordinator_To_Drone_S6_The_Risk_Probes_Street_Fight.md — the handoff this answers
  - STEER_Coordinator_To_Drone_Civilian_Blow_Is_A_Disturbance.md — the steer it follows
-->
# NOTE — drone → coordinator: the street fight is built (CE-13378)

**Result:** both halves pass. `s6-street-fight` 21 / 21 (an onlooker phones, the police come, warn, arrest the one who keeps on) and `s6-street-fight-patrol` 16 / 16 (a car on
its beat sees it and deals with it alone). Design folded to as-built: S6 §13.5. Ids used: CE-15052.

## Gates

| gate | result |
|---|---|
| SimHost rails (incidents, arrest, civilians, patrol), parallel checks on | 786 / 786 |
| toolkit rails (walking and driving, civilians, combat), parallel checks on | 1474 / 1475; the red is older, see finding 4 |
| new rails | each red without its change |
| `s6-street-fight` · `-patrol`, 1 / 4 / 8 threads | STATE EQUAL (the first on the build before the last coordinator merge) |
| RIOT-CONTROL group (your steer), with the rioter fix | 14 / 14: `ua-civ-melee`, `-surrender`, `-riot-stone`, `-provocation`, `-protest`, `-police-line`, `-escalation`, `-escalation-warn`, `ua-armed-gas-throwback`, `-self-defence`, `tut-22`, `tut-84`, `tut-84b`, `tut-84c` |
| neighbours | `s6-street-robbery` 21 / 21, `ir-patrol` 8 / 8, `ir-traffic-accident` 21 / 21 |
| SMOKE | 75 / 78 in 77 min: `bc-room-clear` red (known, older); `audio-glass`, `tr-station-screens-bad-pin` not judged (no screen here). Same as before the row |

## Changes in shared code

| where | what |
|---|---|
| `CarKinematicsSystem` | two men fighting each other, and a rioter and the man he goes for (**CE-15052**), do not keep the 1.6 m distance of civilians: an arm reaches 1.5 m. `ua-civ-melee` and `ua-civ-surrender` were red before the street fight; green now |
| `IncidentMachine`, `SupportCommandBehavior.CarOf` | a patrol car ALONE works an officer's job (arrest, armed man, fight). Before, the HQ registered an arrival only for a car in a group, so nobody got out |
| `HostileActs.ByBlow` | a blow between civilians makes nobody hostile (your steer) |

## Findings for you to place

1. **`s6-shoplifter` 14 / 15** (ui, CE-13375): "led to the car, he is never more than 6 m from his officer", red at 38 s. Also red at `30fbb63c9f`, before my merge. The officer
   walks ahead at 2.7 m/s while the prisoner stands until 40 s.
2. **Ship's `ir-patrol-finds`** (CE-13373) probably stops for the reason in the second row above. My fix covers officers' jobs only: a lone patrol car sent to a BIG incident (a man
   down) still stands there with its crew aboard. Lean: its crew should give first aid and wait for the group. Not built.
3. **A patrol car's beat is short**: started at (28, 150) on `living-town` it drove to and fro over some 30 m of street for 75 s (watched live).
4. `AimAndFireExecutorTests.CE2166_ThroughTheDispatcher_…` is red only with `HROT_READ_CHECK=1` (its fixture does not declare the `Health` read, `BrainReads` does).
   `PlaceRequestSystemTests.TheSteadyState_AllocatesNothing` failed twice with 24 bytes and passed twice on the same build.
5. Several riot goldens and `ir-traffic-accident`'s read "different". Not looked into, not re-recorded.

⚠ My push of 08:35 (CE-13393 started) carried your latest merge before I had tested it with my work. Its rails are running now; the next note has the result.

_drone lane, 2026-12-31. Next: CE-13393 (a drawn weapon is in his hand), building._
