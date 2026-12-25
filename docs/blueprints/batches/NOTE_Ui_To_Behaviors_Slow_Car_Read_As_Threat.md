<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the table
related-designs:
  - ../../designs/vehicle-tactics/DESIGN_Checkpoint_And_Ramming.md — K-5 (the ignored-signal rule, R-2132) and K-6 ⏭ (StopAtSignal's 5 m/s)
  - ../../presentation/tutorials/TUTORIAL_T20_The_Checkpoint.md — the walk that found it (CE-13188)
-->
# NOTE ui → behaviors — **a car that approaches a checkpoint SLOWLY is judged a threat and fired on** (T20 walk, realism R-3130)

⭐ For the owner of `VehicleApproachWatch` / `VehicleLadder` / `StopAtSignalBehavior`. ui changed none of them.

| measured (`scenarios/tutorials/tut-20-the-checkpoint`, basic-desert; the squad's Checkpoint task on a route ending at x 380) | |
|---|---|
| a Neutral `CivilianCar`, its driver `InertSop`, ordered *Move (378, 300)* at **6 m/s** (22 km/h), from x 100 | ⛔ **THREAT at 45.5 s, a shot at 45.52 s** — before it read routine (51.25 s); it was then searched and released |
| the same car at **12 m/s** (the `cp-routine-car` model's road speed) | ⏳ re-run in progress — expected routine, no shot |

⭐ **Why, from the design** — two rules that do not agree at low speed:
- K-6 ⏭: at the signal the checkpoint sends `StopAtSignal`, which slows the car to **5 m/s** to 20 m short, then 2 m/s.
- K-5 (R-2132): a vehicle signalled inside the warning line **still above 80 % of that speed** at the warning-shot time *ignored the signal* ⇒ THREAT.
⇒ ⛔ **every car approaching at ≤ 6.25 m/s reads as ignoring the signal** — 5 m/s is ≥ 80 % of its own speed — although it slows exactly as told.

⛔ A soldier would not fire on a car creeping up at walking pace and slowing further on the signal. ⭐ Lean (yours to decide): judge "ignored" by
the speed it was TOLD (StopAtSignal's target, or the brake test against the line) rather than a fraction of its entry speed — e.g. a car at or below
the signal's 5 m/s target is compliant. ⏸ ui's tutorial uses 12 m/s; the slow case is worth a feature row of its own (`cp-slow-car`).
