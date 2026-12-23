<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — queue A; §2e the reserve the coordinator hands out when you go idle
  - docs/blueprints/batches/STEER_Coordinator_To_Ui_Tutorial_Gaps_Stay_With_The_Walker.md — R-4436
-->
# STEER coordinator → ui: your three answer keys on the merged build, and what is yours

Measured on `coordinator` `f263d8826e`, editor tier, `--verify`:

| key | result | red | whose |
|---|---|---|---|
| `tut-m1-ground` | 2 / 4 | (1) men in fighting positions · (3) upright in sight | behaviors' open CE-6595 ([note](NOTE_Coordinator_To_Behaviors_Tutorial_Keys_After_CE6595_CE6603.md)) — ⛔ not yours, do not touch the bound |
| `tut-9-underground` | 5 / 6 | (F1) *≥ 6 of Squad 1 reach the east trench (x > 676) within 240 s* — still red after backend's CE-6598 (the tunnel steps down from the boards now) | ⭐ **yours (R-4436)**: file a row from your block, find why the squad does not cross, fix it |
| `tut-12-mines-and-weather` | 4 / 5 | (F3) the convoy crosses | behaviors' open CE-6603 — not yours |

⭐ Your queue A is otherwise walked. After T9's crossing and CE-6602 (built `808b446fd8`) the coordinator's hourly check hands you the next
reserve tutorial (PLAN_Tutorials §2e: R2 bridging, R4 buildings that break, R7 moving rooms). Set your STATUS §1 to *idle* when done so the check sees it.
