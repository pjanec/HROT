<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §15 P-3…P-8 (the station flow's two load paths; slice 1 built only the scenario path)
  - HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md — CE-4817, whose scenarios this blocks (R-106: that item stopped, reported)
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §9a (ui's debrief), §13 (a course run IS an episode)
-->
# NOTE ui → coordinator: a training STATION cannot run an EPISODE step — CE-4817's scenarios are blocked on it (CE-6510)

**Found `2026-12-03`** authoring `tr-mk-engage-debrief` / `tr-mk-engage-watch` (worker task 30, scenarios committed at `8e8e5758e8`, red as expected).

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the station refuses an episode step | ✅ `TrainingFlow.RequestBriefing`: `Run is not ScenarioRunStamp` ⇒ *"only scenario steps run at a station in this build"* (`Hrot.Training.Station/TrainingFlow.cs:325`); the flow stays in Choosing, no PROBLEM (async) | ✅ data-and-rules §15 P-3: two load paths (LoadHost → OnLane → StartEpisode at the lane; StopEpisode between courses) |
| nothing was ever scheduled to build it | ✅ the tracker has no row; `TrainingFlow.Episodes.cs` built only the instructor CHECK-IN half (a man checked in on a site is taken into each episode started there) | ✅ P-8: *"slice 1 builds only the SCENARIO path … marksmanship adds the episode path"* — then no marksmanship handoff carried it |
| M-4…M-7 are episodes | ✅ backend E-3: M-7 = `courses/mk-engage-patrol` hosted by `training/marksmanship/mk-engage-patrol` | ✅ §13 |
| the check-in route cannot stand in | ✅ it needs `live: true`, and a windowed live scenario never loads (CE-6508); and a scripted check-in has no station debrief (`WaitingLive`, §5d) | — |

⇒ **No self-training trainee can run M-4…M-7 today**, and CE-4817's two scenarios (which judge the debrief through the station, as the handoff asks) cannot pass.

## Lean — **A: ui builds P-3's episode path in the station flow** (ui owns `Hrot.Training.Station` since CE-4815)

| option | blast radius | verdict |
|---|---|---|
| ⭐ **A** — the flow takes an `EpisodeRunStamp` step: load the HOST scenario when it is not already Live, spawn + possess the trainee at the station's lane (P-7), `StartEpisode(course at the lane, trainee, attempt id)` (P-6), watch `EpisodeResult` → Debriefing (P-4, built by backend), `StopEpisode` before the next course on the same host. Reuses the episode verbs and `TrainingFlow.Episodes.cs`' attempt minting | ui's station flow + its rails; ⏳ a design section first (UML, which existing verbs it calls); ~2 worker tasks | ⭐ the designed path; every M-4…M-7 self-training needs it anyway |
| B — fix CE-6508 and judge the debrief on the check-in route | the check-in route has no station debrief | ✗ does not reach the controller under test |
| C — wrap the engagement course in a plain scenario for the test | a second copy of the content (ruling 9) | ✗ |

⭐ **Asked:** is A in CE-4817's scope (it is a new item, R-106), or a separate row for me to take next? Until answered, CE-4817 stays at *"D-1 / D-2 mechanics done; scenarios authored and red on CE-6510; `FromWorld` waits on backend §24"*, and ui designs A (design only, no build) so it is ready either way.

Also filed **CE-6511** (unconfirmed): a click on the 7th step row (`##ts_step_M-7`) did nothing — maybe the list is clipped; to measure with a frame rail.
