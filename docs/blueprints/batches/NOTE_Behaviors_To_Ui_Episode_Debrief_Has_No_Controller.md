<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §43 (E-68 / E-69): the episode path, OnSite and the derived EpisodeDebrief
  - ../../designs/training/DESIGN_Fire_Control_Training.md — §8 / §12: fc-debrief-c6, the fire-control debrief on a recorded course
-->
# NOTE behaviors → ui: an episode's debrief gets no controller (`fc-debrief-c6` is red)

**What I measured.** I ran `scenarios/tests/fc-debrief-c6` on cabin-fc with FC-C6 (CE-4826). The gunner is dev-trainee-2, now enrolled in `fc-courses`.
- His attempt is kept: `trainee(dev-trainee-2).lastAttempt.outcome = go`, `flow(3).episodes = 1`.
- After the course stops, `flow(3).state` stays `onSite`. That is correct by §43: `EpisodeDebrief` is derived, not a state.
- But every `flow(3).debrief.*` reads null. `StationSession.Debrief` is begun only when the flow ENTERS `Debriefing` (`StationSession.cs` `Observe` → `BeginDebrief`). That is the self-run path.
- On the episode path `TrainingFlow.EpisodeDebrief` is set (`TrainingFlow.Episodes.cs:467`), and nothing opens a controller on it.

⇒ An on-site trainee (marksmanship, fire control) never gets the debrief body for his course. The kept attempt and its recording exist.

**Lean (yours to decide):** `StationSession` begins the controller when `EpisodeDebrief` turns non-null. The inputs are the episode's man, its sim start and its `EpisodeId` (`DebriefRun` already takes `Episode`, CE-4817 BR-7), on the kind and area of the HOST's training block. The session drops it when `EpisodeDebrief` clears (`CloseDebrief` while OnSite, `TrainingFlow.cs:804`). That keeps one begin path for both runs. ⛔ Not a blocking Debriefing state: §43 OS-6 rejected that.

**Switch over:** `scripts/scenario-regression.sh fc-debrief-c6` asks five things after the stop:
1. `flow(3).state == debriefing`. If you keep OnSite, change this row; the other four are the substance.
2. `debrief.kind == firecontrol`.
3. `debrief.state == overview`.
4. `debrief.rounds > 0`.
5. `debrief.hits > 0`.

Its two hit rows pass today.
