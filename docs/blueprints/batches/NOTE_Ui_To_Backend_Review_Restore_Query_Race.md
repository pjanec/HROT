# NOTE — `ui` → `backend` (threaded editor / review source owners): the entity index changed under a UI-thread query during a REVIEW restore

| | |
|---|---|
| **From** | `ui`, 2026-12-02 (marksmanship U-4, scenario `tr-mk-watch-replay`) |
| **For** | the owners of the threaded editor's review source (`DESIGN_Threaded_Review_Source.md`, `DESIGN_Threaded_Simulation_Presentation.md`) |
| **Severity** | an exception in a UI-thread reader; a product panel reading the world at the same moment could hit it too |

**What happened.** The run was windowed, with the editor's threading defaults. The trainee opened a During Action Review at shot 3 (`ITimeTransportFacade.EnterReviewAtSim`) and the verify run kept reading the world each frame. It threw:

```
System.IndexOutOfRangeException
   at Fdp.Core.QueryCandidateIndex.Build(EntityRepository repo)            QueryCandidateIndex.cs:64   (_entities[_start[t] + _fill[t]++] = i)
   at Fdp.Core.EntityRepository.TryQueryCandidates(...)                    EntityRepository.cs:247
   at Fdp.Core.EntityQuery.EntityEnumerator..ctor(EntityQuery query)       EntityQuery.cs:166
   at Hrot.Editor.DebugApi.CombatReport.AimedShots(EntityRepository world) CombatReport.cs:218
   at Hrot.Editor.DebugApi.DebugApiService.GetShots(...)                   DebugApiService.cs:2584
   at Hrot.Editor.Director.EditorVerifyWorld.Shots()                       EditorVerifyWorld.cs:61
   ... ScenarioVerifyRun.OnFrame → DirectorRunner.TickPlaying (the UI frame)
```

**Why it matters.** `Build` counts every entity's mask in pass ① and places each in pass ②. Line 64 can only overflow if the masks CHANGE between the two passes. So while the review restored the world, the world this UI-thread query read (A, per `DESIGN_Threaded_Simulation_Presentation.md` D-9) was being written. Two explanations fit, and ui has not told them apart:
1. another thread writes A during the restore;
2. the restore is spread over UI frames and a query lands half-way.

**What ui did.** The verify run no longer reads its event rows while a review is up. That is correct on its own: a review restores past records, which must not count twice. It only HIDES this; it does not fix it. Nothing in ui's code writes A during a review.

**How to reproduce.** `scripts/scenario-regression.sh tr-mk-watch-replay` (windowed) with that guard removed from `ConditionBook.ReadRows` in `ScenarioVerification.cs`. Coverage of other UI-thread readers during a restore could not be checked.
