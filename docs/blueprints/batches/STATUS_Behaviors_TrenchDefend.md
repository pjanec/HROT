<!--STATUS
state: LIVE · updated: 2026-12-31 01:00 · current-answer: §1
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — the protocol this runs under
  - PLAN_Coordinator_Incident_Finish.md — §2 gives behaviors NO incident piece; "behaviors — TrenchDefend, its plan 1–5" goes on
  - NOTE_Behaviors_To_Coordinator_TrenchDefend_Plan.md — the plan 1–5
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §5 / §5a TrenchDefend (as built)
-->

# STATUS — behaviors: TrenchDefend (CE-13358), autonomous overnight `2026-12-30`

⭐ **Incident plan (`PLAN_Coordinator_Incident_Finish.md`): behaviors owns NO piece** — ⛔ nothing built in `CarKinematicsSystem`, `IncidentScene`, `EmergencyRunBehavior`, `HullRecovery`, `lc-showcase-square`. ⛔ No submarine work.
Self-wake-up: `trig_015daaem4DjxRfaxPRdophn4` (hourly :40, this session).

## 1. Now

| # | row | state | where / next |
|---|---|---|---|
| 1 | fix `front-trench-defend` (attackers on one spot; defenders off the trench) | ✅ `e94a097e6` | — |
| 2 | D3 (the far section reaches the first bend) | ⏳ FIX BUILT, VERIFYING (01:00) — cause measured by trace: the plan's greedy post pick sent three men to the bend's bays PAST four squad-mates; a trench is one man wide, so each move answered "blocked" and they never moved in 180 s. Fix: `DefencePostPicker.Untangle` — hole-to-hole posts only, swaps lowering the squared walk ⇒ the order-keeping assignment. Rail `CE13358_DefencePostPicker_InATrench_*` | running: scenario red-proof (the plan's call removed ⇒ D3 red), squad suites with the parallel checks, front-trench-defend / -occupy, tut-m1-ground, sq- / pc-defend-house |
| 3 | D2 — a defender grenades the corner an attacker will come round | ✅ passes with the scenario fixed — NO new code: an attacker within 6 m round a corner is heard clearly (TrenchAlert B ⇒ a named contact), so the weapon brain's existing `HiddenTargetThrow` throws; CE-13042 lets the earth shield the thrower | ⇒ the note's lean (a new trench-only rule) WITHDRAWN |
| 4 | the parked TrenchClear corner grenade (CE-13049): the thrower, fighting in his bay, never walks to his throwing point | ⏳ next | ⚠ checked tonight: it is NOT peek-and-fire's TakeTheHole holding men in bays (it never ran in the defence trace) — and the attacking file waits ~180 s at the west end before rounding the first bend: likely the same stall. Look for the "blocked by a squad-mate" shape there too (the file stacked one man wide) |
| 5 | SMOKE once → report (gate contract) → idle here | ⏳ | — |

## 2. Done tonight (before the plan)

the trench sixth sense `2b7c54daa` · the junction drill `b3f35f3ba` · `sinceEach` `791be1ae1` · TrenchDefend §5a + scenario `fade1114b` · the trench layer `b89fa1ad3` · SMOKE 76 / 76 (20:50)
