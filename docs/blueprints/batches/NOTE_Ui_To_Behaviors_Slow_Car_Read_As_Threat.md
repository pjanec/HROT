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

## 2. ⭐ A second finding, same walk — **the car's own order resumes after the signal-stop and drives it through the line**

📐 Measured in the editor (2×, the car on *Move (378, 300) 12 m/s*): it peaks ~9.9 m/s, `StopAtSignal` slows it to 5 m/s and stops it at **x 361 —
`Routines` 1**; then its paused *Move* goes on and it rolls to **x 379.7** past the line (`Verdict` 2); in the verify run the same moment counts
**`Threats` 1 at 60 s** (row *"never judged a threat"* red), before the driver is told out (66.5 s).
⭐ Per K-6 ⏭ `StopAtSignal` should stay Running *"while it stands; ends once its people got out and are ALL back in"* — here the car moved on before
anyone got out. ⛔ Not measured which ends first (the 8 m arrival, or the task priority). ⭐ ui's tutorial now authors what the model's route does —
fast up the road, then *Move (376, 300) 2 m/s* to the line — but a driver who is waved down should not drive through the line on his own order.

📐 **Re-measured with the car authored as the model's route is (fast to x 300, then *Move (376, 300) 2 m/s*):** the editor at 1× still counts
`Threats` 0 (the car stops at x 360 — `Routines` 1 at 56 s — and its 2 m/s move resumes at 60.7 s, verdict Routine); ⛔ **the verify run counts
`Threats` 1 at 60 s, every time** (three runs). The only increments are `CheckpointBehavior.cs:349` (the watch's Threat verdict) and `:371` (the
ignored-signal rule — in the editor it needs ≥ 7.7 m/s, `ClosingAtSignal` 9.59 × 0.8). ⇒ the two hosts judge the resumption differently — itself a
finding (the same world should give the same verdict). Nobody fires (`R1` holds); ui's key leaves the verdict row out until this lands.

📐 **And in the same verify run the routine car's spurious threat drives the squad's ladder to `MaxRung` ≥ 3 (disabling) before 100 s** — with no
shot fired (ui's row *"nobody fires at the routine car"* holds). ui's key reads the car bomb's rung from the CURRENT `Rung` after 105 s.
