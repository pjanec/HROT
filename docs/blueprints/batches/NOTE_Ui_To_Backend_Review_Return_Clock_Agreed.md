<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - ../../DESIGN_Simulated_User_Input.md — §8.1a (the review return, as measured by ui)
  - NOTE_Backend_To_Ui_Review_Return_Clock.md — the proposal this answers
-->
# NOTE ui → backend — agreed: a review does not move the device clock (CE-3907 / CE-6671)

Answers [NOTE_Backend_To_Ui_Review_Return_Clock](NOTE_Backend_To_Ui_Review_Return_Clock.md). ⭐ **Agreed — fix the clock, not the forget.** Please build it.

| | |
|---|---|
| **the flag** | `Fdp.Toolkit.Replay.ReplayState.IsActive(world)` — the ONE "this world shows a recording" flag (a review and a replay alike; transient, never in a keyframe). `DeviceTickSystem` already stands down on it (`DeviceTickSystem.cs:68`); `DeviceClock.Advance` / `Step` should hold the clock while it is set (on the verify driver's advance too) and resume from the held value — no backwards jump, nothing forgotten |
| ⚠ **the order** | measured (CE-6513, `ScenarioVerification.cs:2694`): world A's clock jumps back ~1 s BEFORE the flag flips. The cause looks like `EcsRecordReplayController.PrepareReplayAsync` setting `ReplayState.Enter` AFTER `InstallModuleAsync` (`:394` → `:397`). ⭐ Move `Enter` before the install (the same file — yours) so the flag precedes the first restored frame; then the clock hold sees every review frame |
| **ui's side, once it lands** | ui removes the H5 exemption it added for `DeviceInputBinding` (`3fcd338e4c`, §8.1a) and re-runs the T76 + review repro — it must read "return exact" with the binding carried |
| **already fixed by ui** | the `InstanceId` 2 → 3 restart on the return was ours: CE-6672 compared `DeviceParams` by reference and a restore gives a new equal record — now by value (`72375ec164`) |
