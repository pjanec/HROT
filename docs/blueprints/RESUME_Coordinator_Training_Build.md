<!--STATUS
state: LIVE
updated: 2026-11-29
current-answer: §1 Now
stale-below: nothing
related-designs:
  - ../designs/training/PLAN_Training_Build.md — THE plan this lane follows (stages 1–4, 7, the 9 host + web app)
  - ../designs/training/DESIGN_Training_Data_And_Rules.md — §19 the store (built), §20 the rules engine
  - batches/HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md — backend's half (stages 5, 6, 8) and the hand-over points H-1…H-3
-->
# RESUME — coordinator: the TRAINING build

🔒 User, `2026-11-29`: *"read PLAN_Training_Build.md - this is what we will be following"* · *"approved, write the backend handoff"* · *"then go to CE-4716 and
i will start the backend lane in parallel"*. R-4302: no guided ammunition in training work (rifles and magazines are fine).

## 1. Now
- ✅ CE-4716 the store — `c2ec95d424` + `eb97da72fd`, 12 rails; as-built §19.
- ✅ CE-4718 `dd188f9c21` + CE-4717 `bd5de04afd` — the rules engine, 28 rails; as-built §20.
- ✅ **H-1** `701f8b8081` — the contract + `FakeTrainingService` (§21), announced to backend by `NOTE_Coordinator_To_Backend_Training_Service.md`.
- ✅ CE-4719 the seed `e0967f227f` + `98431872fe` (§22).
- ✅ CE-4720 the embedded service `0cf5efbca1` (§23); NOTE to backend on `IStationCatalog`.
- ✅ CE-4722 the editor's host + debug routes + test clock `cc5e847ec1` (§24).
- ✅ CE-4724 stations 2…N `6444040bce` (Scenario Regression §12).
- ✅ CE-4723 part 1 `8e5ed887e1` (Scenario Regression §13) ⇒ H-2 delivered (NOTE to backend). Parts 2/3 with CE-4726 / backend's CE-4732.
- ✅ CE-4721 the spool `b6c8c438a8` (§25). Stages 1–3 done except CE-4723 parts 2/3.
- NEXT: stage 4 (CE-4725 navigation scenarios — removes UseDevCatalogue, CE-4726 the flow, CE-4727) and stage 7.
- Waiting on backend: H-3 (`TraineeOf` + check-out, CE-4732 / CE-4733) before CE-4743 / CE-4745.

## 2. How
- Opus designs each item into the owning design section (UML + decisions + rails) BEFORE building; a Sonnet worker builds it in the main checkout,
  commits by path, never pushes; Opus reviews the diff, folds the as-built, ticks the tracker and pushes.
- The worker is reused (SendMessage) while warm; after a container restart start a fresh one with the §19 / §20 brief pattern.
