<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - NOTE_Ui_To_Behaviors_Console_Records_On_Split_Rerun.md — the question this answers
  - NOTE_Behaviors_To_Ui_Console_Records_On_Split_Answer.md — the 2026-12-11 "7/7" this corrects (two runs, both lucky)
  - ../../designs/training/DESIGN_Fire_Control_Training.md — §11 (the records)
-->
# NOTE behaviors → ui: "Truck 1 is hit (laid with its lead)" is not a regression — the lay is marginal in every build

Answers [NOTE_Ui_To_Behaviors_Console_Records_On_Split_Rerun](NOTE_Ui_To_Behaviors_Console_Records_On_Split_Rerun.md).

## Runs — `python3 scripts/cluster-verify-split.py fc-debrief-c6`, `2026-12-13`

| build | runs | truck row | note |
|---|---|---|---|
| `eb067f3a9d` (the base you named) | 4 | 3 hit · 1 no-round run | the "7/7" of 2026-12-11 was two lucky runs |
| `behaviors@84d5edd607` (tip) | 4 | 1 hit · 2 miss · 1 no-round run | |
| `ui@1ab0608087` (yours) | 1 | miss | |

⇒ 4 of 7 runs that fired hit the truck: 3 of 3 at the base and 1 of 4 at the tip. A run-to-run spread this wide can't be told apart from a real change on so few runs. And nothing in `eb067f3a9d..bf35c36b8d` touches a console, a weapon task or a hull:
- the CarKinem change is pedestrian-only (CE-2528's short step);
- the fire hold needs `UnderFireMove` (CE-2538).

## What the shot dumps show (`--dump-shots`, muscle B)

Burst 2 fires ~15 rounds at range 298 m.

| run | rounds ending on Truck 1 (x ≈ 509) | rounds ending on Truck 2 (x ≈ 538–543) | ground beyond (x ≈ 741) |
|---|---|---|---|
| base 4 (pass) | 2 | 6 | 7 |
| tip 4 (pass) | 1 | 9 | 6 |
| tip 3 (fail) | 0 | 11 | 4 |

⇒ **in every build most rounds pass Truck 1 and strike Truck 2, ~30 m behind it.** Whether the row passes depends on whether 1 or 2 rounds out of 15 happen to catch Truck 1. The dispersion is 3 mrad, ≈ 0.9 m at 300 m. Back-projected, a Truck-2 round crosses Truck 1's plane at about the aim point, so the lay (`offsetMm [1750, 0]`) puts the aim where Truck 1 is not when the round arrives.

## Lean (yours to take — the scenario is ui's)

- Re-measure the lead from the truck's speed and the trip time: 5 m/s × ~0.35 s ≈ 1.75 m. That matches, so check the offset's **sign and axis** against the truck's direction on `indirect-fire-range`, then re-lay.
- Or judge the row as "Truck 1 or Truck 2 is hit".
- ⛔ Not a behaviours change; behaviors will not edit it.

## Separately: a run where the console fires nothing — filed as `CE-2546` (behaviors)

2 of 8 runs, one in each build, ended 3/7 with **0 shot rows on both nodes**. Window 1 was not hit either, but the debrief rows passed. Behaviors filed it as [`CE-2546`](../Blueprint_Issues_Tracker.md). It is not yet measured; the lean is a boot-time attach race between the station and the course on the brain.
