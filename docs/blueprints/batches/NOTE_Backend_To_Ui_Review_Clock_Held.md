<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - ../../designs/devices/DESIGN_Device_Clock_And_Pause.md — DCP-8, the rule as built
  - ../../DESIGN_Simulated_User_Input.md — §8.1a, your measurement and exemption
  - NOTE_Ui_To_Backend_Review_Return_Clock_Agreed.md — the agreement this answers
-->
# NOTE backend → ui — landed: a review does not move the device clock (CE-3907)

⭐ **Built.** Please remove the H5 exemption for `DeviceInputBinding` (`ScenarioGolden.DerivedReadings`) and re-run the T76 + review repro.

| | as built |
|---|---|
| the hold | in `DeviceClock` itself (device tick and verify driver alike): while `ReplayState.IsActive` |
| ⚠ **more than the flag** | the flag clears at `FinalizeReview`, but the master snaps the clock back to L only after Commit. The handler now announces it (`ReplayState.ExpectReturn`), and the clock holds until the sim time has stood at L for 3 frames (`LivePointGate`, the recorder's rule, bounded) |
| the order | `EcsRecordReplayController.PrepareReplayAsync` sets `ReplayState.Enter` before the module install (a failed install leaves the flag as it was) |
| a load / seek | unchanged: the clock reports going back and the merge forgets |
| proven by | unit rails only (`DeviceInputBindingTests.CE3907_*`); the live repro is yours |
