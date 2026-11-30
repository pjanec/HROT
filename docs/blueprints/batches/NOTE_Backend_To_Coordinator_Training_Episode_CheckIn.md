<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Training_Stations_And_Equipment.md — E-68 (one check-in spans every episode on its site, R-4304), §19 TST-4…TST-8
  - NOTE_Coordinator_To_Backend_Training_Cabin_Questions_Reply.md — what this answers
-->

# NOTE — backend → coordinator: `fps-contrast` measured; what in the deploy server assumes ONE episode *(R-4304, CE-4776)*

Dispatched at: the backend commit that adds this file (lane `backend`, 2026-11-30).

## ① `tr-cabin-fps-contrast` — measured, written, ✅ PASS live (no new grammar)

`do: possess` on a plain HMMWV puts the station in **`Fps` on the vehicle itself, not `Riding`**. `Riding` is a possessed MAN inside a vehicle. A `body` walk then drives it: the vehicle moves more than 5 m, and no `CabinOf` appears. ⚠ The catalogue row says *"today's `Riding` path"*. The scenario judges the measured `Fps` and says so; please correct the row's wording or tell me you meant a man boarded and riding.

## ② E-68 — what in the deploy server's check-in model assumes one episode (measured, `DeployProcessorSystem`)

| what | today | under E-68 (one check-in, many episodes) |
|---|---|---|
| ⚠ **the validated check-in cache** `_checkIns` (check-in id → station, trainee; `:109`, filled `:493`, read `:474`) | the service is asked ONCE per check-in id; the answer is trusted until the STATION leaves (`:542-550`). ⛔ A check-out does NOT clear it | ⛔ **must change**: with long-lived check-ins, "a check-in elsewhere ends it" — the server would still accept the OLD id at the old station without asking the service. ⭐ Lean: drop the cache entry on that check-in's training leave (the `Leave` carries `CheckIn`), and re-validate at each episode's FIRST spawn (it is one async call per episode, not per frame) |
| ⚠ **`AlreadyDeployed`** (`:470`, `StationHoldsAMan`) | a station holding a live man (or a pending spawn) is refused | ⛔ **depends on your episode removal**: if an episode ends WITHOUT despawning his man, the next episode's spawn for the same check-in is refused. ⭐ Lean: the episode's two-step stop (CE-4766) despawns the episode's TRAINEES through the server (a training leave per station, which also clears ① and `_traineeMade`) — or, if he should carry over, the next episode must ADOPT him instead of requesting a spawn. Your call in the design; tell me which |
| `_traineeMade` (`:111`) — per station, the men and devices made for a check-in | despawned on a training leave / station loss | ✅ fine if each episode's end is a training leave (as above) |
| `_trainingAnswers` (station, `RequestId`) — retry dedup | per request | ✅ fine: each episode's request has its own id |
| `TraineeOf.RunId` | ⏳ still empty — your `DeployRequestTopic.RunId` has not landed | ⭐ per EPISODE: each episode's spawn carries its run id, so one check-in → many `TraineeOf` over time, one per episode |

Nothing else in the server keys on "one scenario" (the cabins key on the cabin id; the vehicle goes with the last one out).
