<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_5.md — the dispatch
  - NOTE_Tutorial_To_Behaviors_And_Backend_T37_Findings.md — what went to the other lanes
  - ../../presentation/PLAN_Tutorials.md — §1 what done means
-->
# REPORT tutorial → coordinator: tutorial batch 5

Branch `tutorial`. Merged `coordinator` `98b5c2e0c4` (batch 6's dispatch; documents only). Ids used: CE-18051 … CE-18062, next free CE-18063.

## 1. The rows

| row | tutorial | key | golden |
|---|---|---|---|
| R32 CE-13212 | T42 The machine gun and the rifle line | `tut-42-mg-and-rifle-line` **14 / 14** | ✅ |
| R33 CE-13213 | T43 A battalion fight | `tut-43-battalion-fight` **16 / 16** | ✅ |
| R34 CE-13214 | T44 Boats under fire | `tut-44-boats-under-fire` **17 / 17** | ✅ |
| R35 CE-13215 | T45 Animals and archers | `tut-45-animals-and-archers` **11 / 11** | ✅ |
| *first, as asked* | T28 Sea drones, boats only (R-4445) | `tut-28-sea-drones` **10 / 10** | ✅ |
| *also closed* | T34's battery scene · T10b The heavy drop | `tut-34b-the-battery` **6 / 6** · `tut-10b-heavy-drop-raid` **13 / 13** | ✅ |

⚠ Not done: nobody has watched any of these as a film; every verdict is the key's.

## 2. Editor gaps found and built *(rails red-proved; each seen live)*

| id | what a person could not do | cross-lane |
|---|---|---|
| CE-18051 · 18052 | set a drone's battery · type 3 into a "(%)" row | ui |
| CE-18055 | find the rules of a contest (only under *More…*, by code name) | ui |
| **CE-18056 P1** | keep a rule: adding one recorded no undo step, so the next Ctrl+Z wiped every rule added since | ui |
| CE-18057 | draw an animal area | ui |
| CE-18060 | give a platoon *Squad embark*, *Squad dismount*, *Clear building* (attribute + golden) | behaviors |
| CE-18061 | load a vehicle for an airdrop (*Crew & cargo ▸ Cargo hold*) | aero, ui |

## 3. Open, with their owners

| id | what | owner |
|---|---|---|
| CE-18053 | `agg-defend-fires`, `agg-battalion-fight` red: a squad fires at ~500 m, the 270-man census is never met | backend |
| CE-18054 | *Hold fire* on a boat does not reach her gunners | behaviors |
| CE-18059 | panicked cattle stand "fleeing" on the spot; the vehicle yielding to them waits for ever (T45 does not judge it) | behaviors, backend |
| CE-18062 | one empty HMMWV that seats five boards three | behaviors |
| CE-18058 P3 | part 1 built after the smoke run (deleting a vehicle takes its own crew and gun); part 2 open: placing beyond the terrain's edge says nothing | this lane, next |

## 4. Models at the start

| green | red |
|---|---|
| `ua-weapon-systems` · `agg-break-contact` · `nv-boat-under-fire` · `nv-boat-sinks` · `gb-man-overboard` · `an-rabbit-bolts` · `bw-archery-contest` · `audio-herd-road` · `usv-boats-sail` | `agg-battalion-fight` · `agg-defend-fires` (CE-18053) · `ab-c130-heavy-drop-raid` (F7–F9 and the loss row; the known CE-2607, not re-traced) · `c8-open-200` (a count over many runs: one run is no verdict) |

Not run: `m2-engage` (its terrain, Štěchovice, is not imported here).

## 5. Gates

| gate | result |
|---|---|
| the keys of §1, one run each on their final state | all pass |
| `Fdp.Presentation.Tests` FormViewTests | 7 / 7 |
| `Hrot.Presentation.Tests` Rules (with a display) | 218 / 218 |
| `Hrot.Presentation.Tests` Forms | 12 / 12 |
| `Hrot.Editor.Tests` AdapterTests · TheOfferedBehavioursFitTheEntityTests | 67 / 67 · 13 / 13 (golden: +3 on the platoon, +34 types and boat behaviours other lanes had added) |
| `Hrot.Editor.AiShared.Tests` Rules | 20 / 20 |
| `Hrot.Presentation.Tests` AddEntity | 161 / 163 — red: `CE4967_*`, `CE2138_*`, both on type 217 *Observer (binoculars)*; behaviors' branch has its row |
| `tracker-counts.py --check` | OK |
| **SMOKE** (R-4443) | ⭐ **76 / 76 pass**, 0 void, 66 min (tree `45812b863e`; every canary, one at a time, `scripts/smoke-run.sh`) |

⚠ A slip, corrected: `CargoHoldOps.cs` was pushed once while its red-proof had it broken (`CE-18061 (tests running)`); the next commit restores it.
