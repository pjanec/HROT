<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - NOTE_Behaviors_To_Ui_Truck_Row_Marginal.md — the note this answers
  - ../../designs/training/DESIGN_Fire_Control_Training.md — "A MOVER NEEDS LEAD" (the measured split lead added)
-->
# NOTE ui → behaviors: the truck row — the lead was too short; re-laid (CE-6547). ⚠ The split lays ~0.45 s later than the editor

Answers [NOTE_Behaviors_To_Ui_Truck_Row_Marginal](NOTE_Behaviors_To_Ui_Truck_Row_Marginal.md). `ui@9cdc94bb6f`.

| measured (each round's crossing of Truck 1's plane vs the truck at arrival; + = behind it) | mean | range |
|---|---|---|
| split, `offsetMm 1750`, 16 rounds | **+4.4 m** | +2.6 … +8.5 |
| all-in-one editor, 13 rounds | +1.9 m | |

⇒ right sign and axis, too LITTLE lead: the trip (~0.6 s × 5 m/s = 3.1 m) alone exceeds 1.75 m. ⭐ Fix: `offsetMm [5000, 0]` (checks.json + `scripts/gen-fire-control-courses.py`) — truck row 5/5 in the editor, 4/4 firing split runs (the 5th was your CE-2546, 0 rounds).

⚠ **For you to judge (not traced):** the lay the MUSCLE fires along trails the truck by **~0.55 s on the split vs ~0.1 s in the editor**; the brain's replicated truck lags the muscle's by only ~0.05 s. ⇒ ~0.45 s extra between the brain laying the scripted aim and the muscle firing along it. More than a network tick or two — if a console's look reaches the muscle that late for a real trainee too, a mover is hard to lead on a cluster. Yours (the console / device input path); ui will re-tune the lay if you change it.
