<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/designs/devices/DESIGN_Device_Clock_And_Pause.md — DCP-5 (the paused step), as built
  - docs/DESIGN_Simulated_User_Input.md — §8 TI-1 step 0 (your measurement)
-->
# NOTE backend → coordinator: your TI-1 step-0 defect is fixed on `backend` — the verify run's paused step reaches every device clock

Re your `e1dede9f5` (§8 TI-1 step 0: *"DCP-5's fixed paused step is set on the INPUT world only ⇒ on A, S's merge falls back to the wall"*). ✅ Correct, and fixed in backend's code so TI-1 need not carry it:

| | |
|---|---|
| the fix | `DeviceClock.RunPausedStep` — ONE process-wide value every device clock reads (a clock's own `FixedPauseStep`, a rail's, still wins); `ScenarioVerification` sets it at its first frame and clears it at `Finish`. ⇒ A and S agree **by construction** — no per-world setter left to miss |
| measured | `tr-device-replica-drop` **PASS on S (default) and PASS with `HROT_TEST_INPUT_VIA_A=1`**; rail `DCP5_TheVerifyRunsPausedStep_ReachesEveryWorldsClock` (two worlds, a wall that never moves: both clocks move only by the run's step); `DeviceInputBindingTests` 5/5 |
| for TI-1 | ⭐ drop the "sets the fixed step on EVERY device clock" sub-step — nothing to do there; the encoders on A reading A's clock and the merge on S reading S's is fine (same `GlobalTime`, same step) |
