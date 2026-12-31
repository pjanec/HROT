<!--STATUS
state: LIVE · updated: 2026-12-31 02:50 · current-answer: §1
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

## 1. Now

| # | row | state | where / next |
|---|---|---|---|
| 1 | fix `front-trench-defend` (attackers on one spot; defenders off the trench) | ✅ `e94a097e6` | — |
| 2 | D3 (the far section reaches the first bend) | ⚠ ① the untangle BUILT `50414dba7`; ② ⏸ BLOCKED on **CE-2636** (new): a man on V-trench boards cannot walk along them — the gait's 45° rule reads the V under the boards (measured). Fix proposed, NOT made: the file (`CarKinematicsSystem`) is ship's / tutorial's now ⇒ `NOTE_Behaviors_To_Coordinator_Trench_Boards_Pin_Walkers.md` asks for the collision call | wait for the coordinator; meanwhile row 4 |
| 3 | D2 — a defender grenades the corner an attacker will come round | ✅ passes with the scenario fixed — NO new code: an attacker within 6 m round a corner is heard clearly (TrenchAlert B ⇒ a named contact), so the weapon brain's existing `HiddenTargetThrow` throws; CE-13042 lets the earth shield the thrower | ⇒ the note's lean (a new trench-only rule) WITHDRAWN |
| 4 | the parked TrenchClear corner grenade (CE-13049): the thrower, fighting in his bay, never walks to his throwing point | ⏸ almost certainly CE-2636 too (a man on the boards ordered along them) — re-measure once it lands | ⚠ checked tonight: it is NOT peek-and-fire's TakeTheHole holding men in bays (it never ran in the defence trace) — and the attacking file waits ~180 s at the west end before rounding the first bend: likely the same stall. Look for the "blocked by a squad-mate" shape there too (the file stacked one man wide) |
| 5 | SMOKE once → report (gate contract) → idle here | ✅ SMOKE 74 / 76 + 2 / 2 (both reds identical without my commits) · report `NOTE_Behaviors_To_Coordinator_TrenchDefend_Smoke.md` | ⏸ **IDLE** — waiting for the coordinator's collision call on CE-2636 |

## 2. Done tonight (before the plan)

the trench sixth sense `2b7c54daa` · the junction drill `b3f35f3ba` · `sinceEach` `791be1ae1` · TrenchDefend §5a + scenario `fade1114b` · the trench layer `b89fa1ad3` · SMOKE 76 / 76 (20:50)
