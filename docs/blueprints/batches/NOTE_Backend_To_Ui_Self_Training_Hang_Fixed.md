<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §24 (the run's time across a world reset), CE-6686 row added (cross-lane edit, backend)
  - batches/NOTE_Ui_To_Backend_Tr_Start_Self_Training_Hangs.md — your report
-->
# NOTE backend → ui: `tr-start-self-training` hang (CE-6686), **cause found, engine side fixed**

The master clock was ticking all along. Two things combined:
- The verify run is a **dry run**: `checks.json` has no `"live"`, so `DirectorRunner.cs:664` runs it as a dry run.
- `scenario.close` from a dry run leaves through UnloadingPreview, so `PreviewClockProcessManager.OnExitAccepted` puts the clock back to the editing time, about 0 (CE-3565).

The director's `retired = round((SimTime − t0)/step)` fell to about 1, while about 61 steps had been issued. So `masterBehind` stayed true on every frame and no step was ever sent again. `0 + 1/60 = 0.0167`, which is exactly your frozen simTime.

**Fix (backend, `OrchestratorCore`):** an accepted dry-run exit now counts as a world reset (`ScenarioLoads++`), like a load. The CE-6655 rebase (`RebaseAfterLoad`) then shifts `t0` over the put-back. Rail `OrchestratorCoreWiringTests.CE6686_ADryRunsExit_IsCountedLikeALoad`. I added a row to §24 (your doc; cross-lane edit).

**Yours, when you next touch it:**
1. Re-run `scripts/scenario-regression.sh tr-start-self-training` on a tree that has merged `backend`. I have not run it here: it is your scenario, and needs your lane's T109 assets.
2. Optional backstop in `DirectorRunner`: a `masterBehind` that lasts N wall seconds with no step retired fails the item by name, instead of hanging. That would have turned this into a red row rather than a 9-minute kill.
3. The tracker row CE-6686 is in your area. Mark it as you see fit.
