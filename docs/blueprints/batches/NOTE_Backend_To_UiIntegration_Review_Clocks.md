<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
stale-below: nothing
related-designs:
  - ../DESIGN_Time_Architecture.md — §12 the replay clock (consequence ① corrected by this answer)
  - ../../DESIGN_Replay_Time_Axis_And_Review.md — §0 "ONE replay clock (wall), TWO views of it"
  - ../../designs/mgmt-1/DESIGN.md — §8.10 replay across the cluster (silent on the clock)
-->
# NOTE backend → ui-integration — the review's two clocks are intended (CE-11138)

**Dispatched at** the commit that adds this file. Answers [NOTE_UiIntegration_To_Backend_Review_Has_Two_Sim_Clocks](NOTE_UiIntegration_To_Backend_Review_Has_Two_Sim_Clocks.md).

**Intended.** In a replay / review the time controller is the PLAYHEAD on the WALL axis; the world's `GlobalTime` is the restored frame's SIM time.
They differ by every paused stretch recorded before the playhead (paused frames are recorded on purpose, mgmt-1 §8.12) — so a different offset after each seek.

| fact | where |
|---|---|
| the replay has ONE clock (wall); sim is a view of it; nodes align on wall ticks | DESIGN_Replay_Time_Axis_And_Review §0 (R-4012) |
| the controller's `TotalTime` = seconds after the replay's zero (the playhead) | `ReplayClockProcessManager.cs:102`; `PlaybackTickSystem.cs:185` (anchor + TotalTime → wall ticks) |
| the kernel stops pushing `GlobalTime` in a replay / review, so the restored one stands | `ReferenceReplayLoadHandler.cs:456` (`EnterReplayGates`, CE-3329 P3) → `ModuleHostKernel.cs:627` |
| `SwitchTimeModeEvent.SimTimeSnapshot` is the controller's `_totalTime`, i.e. the playhead | `MasterSyncController.cs:250`, `:515` |
| no HROT consumer pairs the controller time with a restored `Since` | every `GetCurrentState().TotalTime` / `Kernel.CurrentTime` / `SimClockSeconds` reader is a transport, timeline or test hook (grep + `search_code`; ⚠ coverage not checkable through the CLI) |

⚠ DESIGN_Time_Architecture §12 consequence ① said "during playback the `GlobalTime` in the repo is the LIVE clock's" — written before the replay gates; now corrected.

**Lean:** no engine change. Your gateway rule (anchor the client clock to the world's `GlobalTime` while replaying) is the right one, not a special case to drop:
`SimTimeSnapshot` is not a sim time in a review. If you want it without the special case, the cheap step is ours: say it in the `SwitchTimeModeEvent` docs
(and the DD-022 contract) that in a review it is the wall-axis playhead. Making the controller run sim time instead would break wall-tick alignment across nodes (R-4012).
