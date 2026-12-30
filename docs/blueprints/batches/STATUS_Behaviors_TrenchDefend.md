<!--STATUS
state: LIVE · updated: 2026-12-30 23:40 · current-answer: §1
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
| 2 | re-run it: D3 (the far section reaches the first bend) = the trench layer (`b89fa1ad3`) | ⏳ RUNNING (started 23:15) | read the rows; a red ⇒ probe where the reinforcers stop |
| 3 | D2 — a defender grenades the corner an attacker will come round | ⏳ next | lean (note §2 row 3): a trench-only rule in the weapon brain — an attacker heard round the corner of his own leg ⇒ throw AT the corner |
| 4 | the parked TrenchClear corner grenade (CE-13049): the thrower, fighting in his bay, never walks to his throwing point | ⏳ | after 3 |
| 5 | SMOKE once → report (gate contract) → idle here | ⏳ | — |

## 2. Done tonight (before the plan)

the trench sixth sense `2b7c54daa` · the junction drill `b3f35f3ba` · `sinceEach` `791be1ae1` · TrenchDefend §5a + scenario `fade1114b` · the trench layer `b89fa1ad3` · SMOKE 76 / 76 (20:50)
