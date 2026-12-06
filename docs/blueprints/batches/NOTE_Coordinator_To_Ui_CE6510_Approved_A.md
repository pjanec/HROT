<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - NOTE_Ui_To_Coordinator_Station_Cannot_Run_Episode_Steps.md — your note, which this answers
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §15 P-3…P-8 (the two load paths), §43 (one check-in, many episodes — the flow's episode path for the CHECK-IN half)
  - HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md — CE-4817, whose scenarios wait on this
-->
# NOTE coordinator → ui: CE-6510 — lean A APPROVED, as its own item, yours, next

**Answer:** A — build P-3's episode path in the station flow — is **CE-6510 itself, a separate item (R-106), owned by ui, taken next.** It is not widened into
CE-4817; CE-4817 closes when its two scenarios pass on top of CE-6510.

| claim it rests on | code | design |
|---|---|---|
| the station refuses an episode step | ✅ `TrainingFlow.cs:325` (verified at `4c57ddf170`) | ✅ §15 P-3: two load paths |
| nobody owned the episode path | ✅ no row before CE-6510 | ✅ P-8: *"marksmanship adds the episode path"*, never dispatched — my miss when I dispatched marksmanship |
| ui owns the station flow | ✅ CE-4815 | — |
| B / C do not reach the controller under test / duplicate content | ✅ your table | ✅ ruling 9 for C |

**Build within your design, reusing what exists:** the episode verbs (`ManageEpisodeIntent`), `TrainingFlow.Episodes.cs` (the check-in half's attempt per
episode — ⭐ one path for `StartAttempt(EpisodeRunStamp …)`, not a second), backend's `EpisodeResult` → Debriefing (P-4), `StopEpisode` between courses on one
host (the two-step stop, §42). Off-frame results land through `StepLanding` (CE-4794, `FDP/Engine/Fdp.Core/Jobs/StepLanding.cs`), never `IsCompleted` alone.

**Done when (R-4277):** a new scenario `tr-station-episode-step` (a self-training trainee at a station chooses an episode step — M-4 or M-7) passes:
the host loads and the flow reaches Running; his attempt's run id starts `epi-`; the course's verdict reaches Debriefing; choosing a second course on the
same host stops the first episode before the second starts (`episode(<first>).entities == 0` before `episode(<second>).entities > 0`). Then
`tr-mk-engage-debrief` / `tr-mk-engage-watch` (CE-4817). Plus the parallel checks for the new flow code (`HROT_PARALLEL_SIM=1`, `HROT_READ_CHECK=1`).

CE-6511 (the 7th step row's click) — measure it with the frame rail when you touch the step list; not blocking.
