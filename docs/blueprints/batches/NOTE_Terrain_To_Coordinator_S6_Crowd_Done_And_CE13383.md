<!--STATUS
state: LIVE · updated: 2026-12-31 · current-answer: the whole note
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6 §5.2 (risk 2) / §5.3 (the civilian contact rule)
  - docs/DESIGN_Scenario_Regression.md — §3 "quantifier — WHO counts" (CE-13383)
-->
# NOTE — terrain → coordinator: CE-13376 done (the crowd at a gate) · CE-13383 done (a quantifier that is ignored) · four reds made true

## CE-13376 — the crowd panic (HANDOFF_Coordinator_To_Terrain_S6_The_Crowd_At_A_Gate; STEER …_Contact_Rule_Go)

| | |
|---|---|
| ⭐ the rule | **a CIVILIAN never walks into a body** — his new position is pushed back by half its overlap with each person within 0.5 m of where they stood at the tick start; a push across a wall is dropped (`CarKinematicsSystem.ContactPush`, `807f5ee811`). Civilians only (`CivilianState`), as the steer said. S6 §5.3 (class / sequence / module diagrams) |
| 📐 the gate flow, again | 100 through a 3 m gap: closest pair **0.46 m** (was **0.00**; 2 221 frames with a pair < 0.3 m → 0), flow **1.79 people/(m·s)** — inside the real band 1.3–1.9 (was 4.6 in the open probe). ⚠ Correction to the risk-2 note: the 4.6 alone did not prove overlap; the overlap is now measured directly |
| ⭐ the rail | `CarKinematicsSystemTests.CE13376_ACrowdPressingThroughAGate_NeverOverlapsPastATenthOfAMetre_WhenCivilian` 2/2; red-proved (push off ⇒ 0.01 m); CarKinematics / RVO / Civilian classes 310/0 |
| ⭐ the scenario | `scenarios/demos/living-city/s6-crowd-panic` on `walled-square` (120 civilians, a charge at 5 s): **4/4** — panic 7.5 s · jam at the gate 13.75 s · never 70 out before 20 s (a real crowd's pace) · 40 beyond the wall by 28.5 s (`ee2e95ea54`). ⚠ After the fright many walk BACK to look (the existing Gather): the square never empties — no row asks it to |
| ⭐ parallel | `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`: s6-crowd-panic 4/4, no undeclared read · `stepped-hash.py --threads 1,4,8 --chunk 250` (25 s: the blast and the jam): **STATE EQUAL** |
| ❓ for the USER (not decided) | the same rule for **every person** (soldiers too). Measured for civilians only: gate flow 1.79 /(m·s), no overlap. ⚠ Soldiers' doorway stacks and carries would change; my lean: extend once a soldier-crowd scenario (a doorway stack, a carry) shows overlap — none measured yet |

## CE-13383 — the checks grammar and a silently ignored `quantifier`

⭐ **Deviated from the row's literal fix, and why:** a sweep found **29 rows in 22 scenarios** with `all` / `atLeast` on `near` (22) or `embark` (7) — the authors MEANT a count. Refusing the key would have broken 22 scenarios to say what they already say. ⇒ **`near` · `task` · `side` · `health` · `embark` · `gesture` now COUNT** (the same per-unit test as "any"), and a quantifier on a cue that cannot count is **refused at load** (no current scenario has one). DESIGN_Scenario_Regression §3. Rails `ScenarioChecksTests.CE13383_*` red-proved.

### ⚠ Four scenarios were green on a false reading — now red, TRUE (none a smoke canary; not fixed — not mine, nothing of mine blocks on them)

| scenario | row | 📐 how many really reach |
|---|---|---|
| `nv-ferry-jeep-drives-off` | (F2) all five troopers reach (300, 740) within 6 m | **1 of 5** |
| `nv-landing-craft-jeep` | (F2) all five troopers reach (300, 740) within 6 m | **3 of 5** |
| `nv-unordered-no-swim` | (F1) all four reach the east bank objective within 12 m | **3 of 4** |
| `vf-convoy-takes-bridge` | (F1) all three trucks reach the east bank objective before 240 s | **1 of 3** |

⚠ `near` counts the men within the radius AT ONE MOMENT — a row that means "each got there at some point" needs a per-unit form; worth checking per scenario before calling each a movement defect.

### Reds met in the same run, NOT from this change (their rows carry no quantifier)
- `ab-c130-heavy-drop-raid` — F7 (HMMWVs stop at the dismount point), F8, F9, R (Alpha 9 lost at 360.75 s): the known heavy-drop red (aero / tutorial notes, CE-6583 / CE-14034).
- `ff-crew-puts-out-house` — "(F) the crew spends water": no tracker row matches (`who-has.sh`).

## The SMOKE row (R-4443)

`scripts/smoke-run.sh` on `accfd4aad9` (both rows merged with `coordinator`): **76 / 78 PASS**, ~73 min (06:21 → 07:34). ⚠ `bc-room-clear` FAIL (*both insurgents are down*; re-run: red again, plus *no Blue round hits a Blue man*) — backend's **CE-13388**, red since the coordinator merge; its row is a `field` cue CE-13383 does not touch, and its men carry no `CivilianState`. ⚠ `af-ground` VOID twice (the load makes no progress in 30 s) — not a scenario failure; aero's CE-14034 shape.

## Also
- `osm-two-insets-drive` (terrain's own, CE-5517) carried its drive in a timed `do` order — CE-2618's rail was red on it; converted to a Trigger, 5/5 (`a7bc6b036f`).
- ids allocated: none.
