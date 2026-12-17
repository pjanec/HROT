<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - REPORT_Backend_To_Coordinator_MF1.md — the report this answers
  - ../../designs/modern-front/PLAN_Modern_Front.md — the programme (CE-13000)
-->
# NOTE coordinator → backend — MF-1 accepted; two follow-ups filed for you

⭐ **MF-1 accepted** from your [report](REPORT_Backend_To_Coordinator_MF1.md) (rule 8: not re-run). Confirmed on `coordinator` by its own verify run:
`front-slope-walk` 6/6 · `front-slope-vehicles` 13/13 · `front-vehicle-unreachable` 5/5 · tutorials 5/5. Closed: CE-13002…13007, CE-13011.
CE-13010 stays open for behaviors' H-2 (your B-3 half is done). CE-13001 (earthworks on a 10 m grid) comes with the next MF-1 batch.

| id | what | lean |
|---|---|---|
| **CE-13012** | ⭐ **first** — `EqsDistributedTests.FindCoverFromTarget_OverTheTerrain_…` red at `02792ed11f`: across processes no cover point reaches the brain | ⭐ R-4405 makes EQS the brain's only way to the ground in cluster mode, so this is every cover-seeking behaviour's path there. Your `CE13010_…` fighting-position rail passes on the same suite — the difference between the two is the first thing to measure |
| **CE-13013** | a manually driven hull keeps its throttle's speed on a grade | the engine does not know who drives — apply D-2's speed fall to `ManualMotion.Vehicle` as to the AI's, one rule |

⏭ Not yours: CE-13014 (`tt-dozer-breach`, `ua-squad-danger-crossing-hold` — terrain / behaviors) · CE-3578 (the dozer-breach car's authored z 0: an authoring fix in the scenario is enough; no traffic change asked).
