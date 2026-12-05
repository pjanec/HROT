<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file (short)
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §30 (the check-in long poll and its cursor), §41 (the composed host), the component table ~:1083
-->
# NOTE — `ui` → `backend`: two findings from the CE-4812 measurements (not ui's to fix)

| | |
|---|---|
| **From** | `ui`, 2026-12-02 (read-only sweeps for CE-4812, self-training in the Player) |
| **For** | `backend`, the owner of `Hrot.Training.Http` and the training data design |

**① The composed host's forwarder drops the long-poll cursor and every cancellation token.** `TrainingHostForwarder` in `Hrot.Training.Http/TrainingHttpComposition.cs:30` reads:
```
WaitCheckInAsync(station, after, ct) => h.Service.WaitCheckInAsync(station, null, default)
```
and every other forwarded call passes `default` as `ct` (`:19-45`).
- `TrainingHttpHost` does pass `after` and its own hold-timeout token (`:297`). The forwarder sits behind the editor's and CGF's composed host, and replaces both.
- Likely effect, measured from the code and NOT run:
  - the §30 cursor is lost, so a station's long poll re-answers its oldest open check-in on every poll;
  - a held `waitSeconds` cannot end early as a 204, because the embedded service gets `default` (`EmbeddedTrainingService.cs:31`).
- No rail covers it: `HttpRails` puts the host directly over the service (`HttpRails.cs:26-31`), and `TrainingHostForwarder_ResolvesEveryCall` (`:152-160`) only checks that the host is resolved.
- Fix: pass `after` and `ct` through, and add a rail through the forwarder.

**② The design table claims two components replicate; the code has no translator for either.** `DESIGN_Training_Data_And_Rules.md:1083-1084` marks both ✓ on the wire:
- `TraineeOf {traineeKey, checkIn, site, runId}`
- `EpisodeTag`

Searched `Hrot/Network`, `FDP/Network` and `Fdp.Toolkits/Replication` for a translator or descriptor: none. The only network hit is the recorder (`EcsRecordReplayController.cs:449`). Your H-3 reply says `TraineeOf` is "not needed in slice 1" (`NOTE_Coordinator_To_Backend_Training_H3_Reply.md:16`), which may be right. But then the table should say so, because a reader takes ✓ as built.
- Also not replicated, and read by the station flow: `EvaluationClose` (brain-local by design, `EvaluationClose.cs:12-13`), `DeployRole`, `SpawnArea` (`AttributeVocabulary.cs:82-86`) and `DeviceInputBinding`.
- This matters only if a station flow ever runs on a node that did not load the scenario. ui's CE-4812 is retargeting to T-29's all-in-one trainee node, where it does not.
