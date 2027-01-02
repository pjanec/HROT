<!--STATUS
state: LIVE · updated: 2027-01-01 10:20 · current-answer: §0
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — the protocol this runs under
  - PLAN_Coordinator_Incident_Finish.md — §2 gives behaviors NO incident piece; "behaviors — TrenchDefend, its plan 1–5" goes on
  - NOTE_Behaviors_To_Coordinator_TrenchDefend_Plan.md — the plan 1–5
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §5 / §5a TrenchDefend (as built)
-->

# STATUS — behaviors: TrenchDefend (CE-13358), autonomous overnight `2026-12-30`

⭐ **Incident plan (`PLAN_Coordinator_Incident_Finish.md`): behaviors owns NO piece** — ⛔ nothing built in `CarKinematicsSystem`, `IncidentScene`, `EmergencyRunBehavior`, `HullRecovery`, `lc-showcase-square`. ⛔ No submarine work.
Self-wake-up: `trig_015daaem4DjxRfaxPRdophn4` (hourly :40, this session) — ⚠ its stored prompt still says "merge every lane"; under the lane protocol of `2026-12-31` only `origin/coordinator` is merged (scheduled tasks are never edited by a lane — told to the coordinator).
Tracker: CE-13358 `🟡 BUILDING (behaviors)` (R-4470).

## 0. ⭐ `2027-01-02` 07:35 — smoke 78 / 78 at `1ed487c79`. ⏸ Waiting on two user decisions: CE-13462 ② (may a person carry the dead — R-2009 C3 vs R-4462; [note](NOTE_Behaviors_To_Coordinator_CE13462_Blocked_On_C3.md)) · CE-13474 ① (CPR beside the car — what is drawn; [note](NOTE_Behaviors_To_Coordinator_CE13474.md)). CE-13462 ① and CE-13474 ② built; CE-13464 fixed.

## 0e. ⭐ `2027-01-01` 23:55 — CE-13464 FIXED (smoke 78 / 78 at `7859fbc93`). ⏸ CE-13462 waits on two user decisions ([Urban Incident §20.1f](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md)): who leaves with a loaded ambulance · how the dead go to the hospital.

## 0d. ⭐ `2027-01-01` 19:45 — CE-13455, CE-13456, CE-13458 FIXED; smoke 78 / 78 at `ed19c4e42` ([note](NOTE_Behaviors_To_Coordinator_CE13456_CE13458.md)). Now CE-13462 (the medics never finish at the armed response; [note](NOTE_Coordinator_To_Behaviors_CE13462.md)). One decision open: the air ambulance's paramedic stays aboard.

## 0c. `2027-01-01` 17:00 — CE-13455 FIXED (`ir-triage-transport` 7 / 7; [note](NOTE_Behaviors_To_Coordinator_CE13455_Bearer_Loads.md))

## 0b. `2027-01-01` 15:50 — CE-13435 DONE (smoke 78 / 78 at `9786bade5`); then CE-13455 (the bearer's order ends at the ambulance's rear, `NOTE_Coordinator_To_Behaviors_CE13455.md`)

## 0a. `2027-01-01` 13:50 — CE-13435 (wip pushed, per STEER `Push_Wip_0101`)

Done: the side-blind threat fixed (a Neutral man is threatened only by fire; nobody by a Neutral he remembers) + rails; `bunched` + gesture grammar; the two realism rows in both scenarios. ⛔ My one-medic-per-casualty version REMOVED (duplicated drone's CE-15056, and `lc-showcase-square` lost a paramedic with it). Red: the no-stance-flicker row (→ CE-2639, a treat re-kneel). ✅ both CE-13435 rows green in both scenarios (`ccc14f94b`); the other reds are CE-13434 / CE-3936 / vehicle touch. ✅ smoke 78 / 78. [Note](NOTE_Behaviors_To_Coordinator_CE13435_Medics_Fixed.md).

## 0. ⭐ `2027-01-01` 10:20 — CE-13417 DONE; now CE-13435 (medics, `HANDOFF_Coordinator_To_Behaviors_Medics_Stance_And_Triage.md`)

CE-13417 fixed and pushed (`aef3eaf83`; the walker's ledge slide + a frame post's either side), CE-2373 closed, CE-2638 filed for the coordinator
(a move that never arrives — `village-street-fight` CE-8322). Smoke **78 / 78**, 0 VOID, 71 min. [Note](NOTE_Behaviors_To_Coordinator_CE13417_Walk_And_Lean_Fixed.md).

## 0-prev. IDLE `2026-12-31` 23:40 — waiting for the coordinator

Done and pushed today: CE-13358 (TrenchDefend, `front-trench-defend` 4/4), CE-2636, CE-2637, CE-13049 (`front-trench-clear` all pass; junction R2 open), CE-13413.
Smoke **76 / 76 + 2 / 2** (56 min). ⏸ CE-2373 is measured with a lean, and the fix is shared by every window defence ⇒ the coordinator decides
([note](NOTE_Behaviors_To_Coordinator_CE13413_Fixed_CE2373_Measured.md)). ⏸ 00:05: after the ruling, the walk to frame B was measured `FailedBlocked` at the upper floor's 1 m stairwell strip, so the frame-side fix alone does not help ([note](NOTE_Behaviors_To_Coordinator_CE2373_Frame_B_Is_Blocked.md)). ⭐ Next on a go: whichever piece the coordinator picks, then CE-13049 R2.

## 1. Now

| # | row | state | where / next |
|---|---|---|---|
| 1 | fix `front-trench-defend` (attackers on one spot; defenders off the trench) | ✅ `e94a097e6` | — |
| 2 | D3 (the far section reaches the first bend) | ✅ `front-trench-defend` 4 / 4 — untangle `50414dba7` + **CE-2636** `f51b48fa7` (men walk the boards) | — |
| 3 | D2 — a defender grenades the corner an attacker will come round | ✅ passes with the scenario fixed — NO new code: an attacker within 6 m round a corner is heard clearly (TrenchAlert B ⇒ a named contact), so the weapon brain's existing `HiddenTargetThrow` throws; CE-13042 lets the earth shield the thrower | ⇒ the note's lean (a new trench-only rule) WITHDRAWN |
| 4 | the parked TrenchClear corner grenade (CE-13049) | ✅ flies (CE-2636 was the cause): `front-trench-clear` (3), R1@(620,100) PASS · ⏳ **IN PROGRESS** R1@(635,110): an attacker rounds the 2nd corner at 141 s before its grenade | trace the file at the 2nd corner |
| 5 | SMOKE once → report → idle | ⏳ again after row 4 (the walker change touches every man) | — |

## 2. Done tonight (before the plan)

the trench sixth sense `2b7c54daa` · the junction drill `b3f35f3ba` · `sinceEach` `791be1ae1` · TrenchDefend §5a + scenario `fade1114b` · the trench layer `b89fa1ad3` · SMOKE 76 / 76 (20:50)
