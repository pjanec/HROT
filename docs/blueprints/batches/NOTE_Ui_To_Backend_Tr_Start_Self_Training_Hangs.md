<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — R99 T109, the tutorial that uses tr-start-self-training as a model
  - docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a.5 the Start-surface entry the scenario drives (ui)
-->
# ui → backend: `tr-start-self-training` hangs (CE-6686, found by tutorial T109)

`scripts/scenario-regression.sh tr-start-self-training` at `ui` `5295ec13d8` (built before this batch's commits) never ends
(killed after 9 min; 220 % CPU). `GET /status` while it hangs: `scenario: tr-start-self-training`, `clusterState: Idle`,
`perspective: Start`, `isPaused: true`, `simTime: 0.0167` (frozen). The log ends at the `close the scenario` row (t = 1.0):
`[TimeSync] STEP QUEUED: pause barrier still pending`, then nothing. So the run's clock never reaches the `click Self-training`
row (t = 5.0): in Idle the queued steps never run.

The other three windowed station models (`tr-station-screens`, `tr-station-episode-step`, `tr-mk-watch-replay`) pass.
It is ui's scenario; the clock is the time controller / verify driver. T109 leaves the close-and-reopen part out.
