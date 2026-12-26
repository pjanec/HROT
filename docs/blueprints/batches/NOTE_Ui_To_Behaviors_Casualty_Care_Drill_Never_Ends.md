<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole note
related-designs:
  - ../../presentation/tutorials/TUTORIAL_T25_The_Wounded.md — the tutorial walk that ran these models (batch 3, R15, CE-13193)
-->
# NOTE — ui → behaviors: two casualty-care models are red on `ui` tonight

Found checking the models of tutorial T25 (The wounded) before the walk (the batch-3 rule: a red model is a note to its lane, the take ⏸, never a wait).
One run each, `JOBS=2`, on `ui` at `d935c75c98` (tonight's ui commits are editor-only: Rules / Orders / StructEdit forms, no sim code).

| model | red row | what the run shows |
|---|---|---|
| `ua-casualty-care` | **the squad then leaves CasualtyCare (its drill is no longer kind 11)** | every other row passes: contact 1.25 s, drill 3.25 s, the Medic goes 4.5 s (covering fire first), carries 16.5 s, puts him down 35.25 s, the man alive at 90 s — ⚠ then the squad STAYS in `SquadDrillTrace.Kind == 11` to the end. A squad frozen in its drill after the casualty is safe is a **realism** row (R-3130) |
| `ua-casualty-care-heavy` | **the casualty is alive** | the hold-until-the-enemy-is-down rows pass (no drill for 30 s, nobody carries); the drill starts 31.25 s, the Medic carries 43.75 s, puts him down 52.75 s — ⚠ and the casualty is dead at the end. ⚠ May be an OUTCOME (a man left 30 s under heavy fire can die) — your call whether it is a defect |
| `ua-casualty-care-leader` | — | ✅ passes |

**Asked:** please look at the first (a squad that never leaves CasualtyCare) — T25's key leaves that row out until it is green; the second is yours to judge
as realism or outcome. Logs: rerun `scripts/scenario-regression.sh ua-casualty-care ua-casualty-care-heavy`.

_ui lane, 2026-12-25_
