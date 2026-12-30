<!--STATUS
state: LIVE
build-state: §19 the store BUILT (CE-4716); §20 the rules engine BUILT (CE-4718, CE-4717); the rest DESIGN — a pre-implementation DRAFT of every file format, rule and API shape, written to expose gaps (user, `2026-11-29`); not built
updated: 2026-12-27 (§45 AS BUILT + TDR-11: a course's death close is scoped to its own instances, CE-3898 / CE-3552) · 2026-11-29 (§20 the RULES ENGINE ready to build — pure functions, CE-4718 before CE-4717) · 2026-11-29 (§19 the STORE ready to build — ITrainingStore, JsonFolderTrainingStore, the records, ST-1–ST-8 and its rails; CE-4716) · 2026-11-29 (§18 the second review folded in: one id table (runId per run, the station mints the attempt id, the role in runKey), MacroInsertion copies EpisodeTag, every verdict is his member root, a per-instance close, the episode payload grows and Stop is two steps, late joiners evaluated over their own window, death / respawn, the replication table; ids prefixed TDR-) · 2026-11-29 (§17 the stored attempt distinguishes scenario and episode runs: the run union, runKey, runId, verdictSource, the sim window, the recording union, attempt schemaVersion 2) · 2026-11-29 (§16 the episode's final evaluation: the exercise's closing machinery scoped by ONE PhaseOf(world, self), EpisodeResult, EndEpisode sharing EndExercise's code, ending ≠ removing) · 2026-11-29 (§15 a plan step runs a SCENARIO or an EPISODE (run: {scenario} | {episode, host, args}); the training block in the run's own file; host scenarios; the flow's two load paths; EpisodeResult; slice 1 builds the scenario path only) · 2026-11-29 (§14 a worked example: the nav-basic plan, one trainee through 8 attempts with exact numbers, the variants guided / in-order / release / no re-training; the TR-S2a rails) · 2026-11-29 (§13 unlocking / recommending / imposing in one picture — criteria are data, evaluation only in the service, the recommender's policy chosen per plan) · 2026-11-29 (§12 the async ITrainingService, simplified: Task + Result<T> with refusals as values, the flow polls in its tick) · 2026-11-29 (§11 the exchange end to end — the station flow the only caller, Preview for the debrief, recommendations and series only from the service, guided plans) · 2026-11-29 (§10 round 2: the trainee SPAWNED at a trainee start, StartAttempt when his station first possesses him (TrainingAttemptBinder, TraineeOf), the verdict = his MemberEvaluation member root, indicators in the evaluation macro, plans on the trainee record (seeded), deleted not erased) · 2026-11-29 (first draft — the NAS tree, every file with an example, the scenario header's training block, the rules (proficiency, levels, unlocks, the rehearsal gate, the recommender), the API, machine drivability, and the gaps the drafting exposed)
current-answer: ⭐ §51 a course set up in the editor (CE-6647, BUILT) · ⭐ §50 plans maintained in the web app — draft, one check, publish, retire, the installed copy, assignment (CE-3567, R-3125, READY-TO-BUILD) · ⭐ §49 the way in for a tester — the dev-account hint, File › Training management…, the demo trainees (CE-3566, BUILT) · ⭐ §48 the lane reset between two courses (CE-6512, BUILT — see its AS BUILT) · ⭐ §43 one check-in, many episodes — site members, the flow's episode path, run ids, the recording window (CE-4776/4743p2/4739/4768, READY-TO-BUILD) · ⭐ §42 episodes ③ — the two-step stop (CE-4766, READY-TO-BUILD) · ⭐ §41 the cluster half — the deploy server's node hosts the service (CE-4761 part 2, READY-TO-BUILD) · ⭐ §40 episodes ①+② — one handler on both hosts, a course at a lane, EpisodeSpec (CE-4764/4765, READY-TO-BUILD) · ⭐ §39 navigation level 2 — AvoidArea + ordered checkpoints by triggers (CE-4763, READY-TO-BUILD) · ⭐ §38 who hosts the HTTP host + web app (CE-4761, editor half READY-TO-BUILD) · ⭐ §36 the instructor service (CE-4753 A, READY-TO-BUILD) · ⭐ §37 the web app (CE-4753 B, READY-TO-BUILD) · ⭐ §35 the management rules end to end (CE-4727, BUILT — see its AS BUILT) · ⭐ §34 the station flow part C + the navigation scenarios (CE-4726c + CE-4725 part 2, BUILT — see its AS BUILT) · ⭐ §33 the station flow part B — the state machine (CE-4726b, BUILT — see its AS BUILT) · ⭐ §32 the station flow part A — a training seat (CE-4726a, BUILT — see its AS BUILT) · ⭐ §31 per-trainee evaluation (CE-4743 part 1, BUILT — see its AS BUILT) · ⭐ §30 the HTTP host + remote client (CE-4752, BUILT — see its AS BUILT; the WaitCheckIn cursor fix) · ⭐ §29 CE-4741 measured, parked (D-2) · ⭐ §28 the per-instance close (CE-4742, BUILT — see its AS BUILT) · ⭐ §27 the header Training block + header step catalogue (CE-4725 part 1, BUILT — see its AS BUILT) · ⭐ §26 macro insertion carries the episode (CE-4740, BUILT — see its AS BUILT) · ⭐ §25 the spool (CE-4721, BUILT — see its AS BUILT) · ⭐ §24 the editor's service + debug routes + test clock (CE-4722, BUILT — see its AS BUILT) · ⭐ §23 the embedded service (CE-4720, BUILT — see its AS BUILT) · ⭐ §22 the seed (CE-4719, BUILT — see its AS BUILT) · ⭐ §21 the service contract + fake (H-1, BUILT — see its AS BUILT) · ⭐ §20 the rules engine (CE-4718 + CE-4717, BUILT — see its AS BUILT) · ⭐ §19 the store (CE-4716, BUILT — see its AS BUILT) · ⭐ §18 the review folded in (TDR-1–TDR-15, WINS over §15–§17) · ⭐ the spawn / episode / attempt model is DESIGN_Training_Stations_And_Equipment.md §6 · ⭐ §17 the attempt's run union (S-1–S-7) · ⭐ §16 episode evaluation (V-1–V-7) · ⭐ §15 runs: scenarios and episodes (P-1–P-8) · ⭐ §14 the worked example · ⭐ §13 (R-1–R-5) · ⭐ §12 the async API (A-1–A-4) · ⭐ §11 the exchange (X-1–X-5) · ⭐ §10 (WINS over §3's trainee / root / indicators, §6's StartAttempt timing, §9 G-1 / G-4 / G-5 / G-14) · the whole document · §9 lists the GAPS found while drafting (each with a lean) — the point of the exercise
stale-below: nothing
known-rot: ⛔ SUPERSEDED by §50 (R-3125) — §13's "DEFINED — data, authored in git, seeded" for PLANS and §22's "plans/** always replaced": plans are edited in the web app, the repo copy seeds only an absent plan · ⛔ SUPERSEDED by §22 — §8's `data/shared/training/` (the seed's source is `<repo>/training/`, SD-1) · ⛔ SUPERSEDED by §21 — §12's `AttemptId(Guid)`, its server-issued id, `ScenarioStamp` in StartAttempt and the DTO names StepState / Recommendation (SC-2, SC-3) · ⛔ SUPERSEDED by §18 — S-3 and §17.1's id rows (one id table, TDR-1) · V-3's episode Outcome as the verdict (TDR-3) · G-4b's station-side TraineeOf stamp (stations §19 TST-4) · P-3 / P-6 where they mint ids (TDR-1) · ⛔ SUPERSEDED by §17 — §4.5's attempt `scenario` field and §12's ScenarioStamp / AttemptDraft shape (now the run union, schemaVersion 2) · ⛔ SUPERSEDED by §15 — §4.2's step field "scenario" (now "run", read compatibly) · §12's ScenarioStamp (now RunStamp) · ⛔ SUPERSEDED by §10 — §3's `trainee` / `root` / in-scenario `indicators` (G-5c) · §6 StartAttempt at the Start button (G-4b) · §9 G-14 erase (deleted instead) · the §7 sequence's StartAttempt position
known-conflict: none
related-designs:
  - DESIGN_Drone_Operator_Training.md — §9.10 OWNS the `metMalfunctions` clause, `AttemptRecord.Malfunctions` / `Uncounted`, `PlanStep.NeedsSticks` and the drone plan `dr-basic` (CE-2515 C / CE-2514 DT4-6); §9.9 OWNS the meaning of EpisodeRunStamp.Variant / DrawSeed (the random draw a course attempt RAN) and "Repeat — same" (CE-2515 B)
  - DESIGN_Training_Feature_Scenarios.md — the FEATURE-TEST catalogue: the scenarios and expect rows that prove this design's features work (R-4277)
  - DESIGN_Training_Stations_And_Equipment.md — adds stations.json and replicas.json, the CheckIn command and the station roster; answers how the trainee is bound (at spawn for a scenario, as an argument of StartEpisode)
  - DESIGN_Trainee_Training_And_Assessment.md — OWNS the training-management DECISIONS (T-1…T-112); THIS document makes them concrete as files, formulas and calls, and must change when a decision there changes
  - DESIGN_Marksmanship_Training.md — one training TYPE; its indicators and debrief plug into §3 and §6 here
  - ../../DESIGN_Scenario_Rules.md — OWNS the objectives whose statuses become indicators (§10.2, the common block)
  - ../../DESIGN_Content_Layout.md — OWNS the NAS tree and the ONE seed (ContentSeed.SeedIntoNas) the training data joins
  - ../../DESIGN_Scenario_Regression.md — OWNS checks.json; §7 here asks it for a training do-action and a training expect row
  - ../../DESIGN_Player_Join.md — OWNS role spawning at spawn areas (S2, D-10 / D-11) the trainee start reuses (§10 G-4)
  - ../../DESIGN_Node_Features.md — OWNS the scenario's feature preset (header.features, P-7 / F-27) the HUD indicators use
  - ../../DESIGN_Scenario_Macros.md — OWNS macro expansion; §18 (CE-4769) makes a macro trigger's `do` target (`@Checkpoint2`) resolve to its OWN instance — what §39's finding and §40's episodes need
-->

# DESIGN — training DATA and RULES: every file, formula and call, drafted before building *(first type: checkpoint navigation)*

> 🔒 **User, `2026-11-29`:** *"the checkpoint run is good as i need it to be fully machine drivable/scriptable so that AI agent can drive it throughout the
> development of the training management. can we design (or just present) the details of how the training management file storage formats look like, how the
> recommendation for what next scenarios to train, how to specify what scenario trains what skills (what the extended scenario header would look like) and all
> those little stuff that are good to draft before implementation start to expose possible gaps and flaws?"*

⭐ Every example below is the FIRST type, **checkpoint navigation** (training design §26). All files are JSON, camelCase (as the scenario files are), UTF-8,
culture-invariant numbers, times in **ISO 8601 UTC** (`2026-11-29T14:02:11Z`), and every file carries `schemaVersion`.

## 1. What exists — measured `2026-11-29`

**INVENTORY:**
- `FDP/Toolkits/Fdp.Toolkits/Scenario/ScenarioHeader.cs:38-69`: the header record. Its fields are `SubsystemType`, `TerrainName`, `Description`, `Features` (P-7 / F-27, *the scenario's feature PRESET*), `Kind`, `Params`, `Anchor`, `MaxShift`, `Presets` and `Relocatable`. All header JSON is read and written in ONE place, `ScenarioHeaderJson`.
- `sr-objectives-march/scenario.json`: the file is `{"$meta","header","entities"}`, with `entities` a GUID-keyed map. An objective is an entity (TKB 8860) with `Behavior: {Name, Params: {common: {…}, …}}`.
- `ObjectiveParamsJsonDtos.cs:12-13`: the objective's common block is `title, subject, parent, required, scored, weight, points, deadlineSeconds, startActive, visibleSides`.
- `ObjectiveStatus` (`Value`, `Target`, `Score` 0..1 with lower-is-better folded in, the state) is the replicated per-objective result.
- `ScenarioChecks.cs` (the `do` kinds: `possess`, `body`, `click`, `view`, `control` …; the `expect` kinds read the WORLD: `field`, `shot`, `task`, `near`, `hud` …).
- `ContentSeed.SeedIntoNas` (Content Layout §2 / §5b).

| the drafts rest on | code — how it IS |
|---|---|
| the scenario header is a record read and written in ONE place, `ScenarioHeaderJson` ⇒ a new `training` block joins there | ✅ `ScenarioHeader.cs:126-131` |
| a scenario can already preset node features (`header.features`), so the HUD indicator preset needs no new field | ✅ `ScenarioHeader.cs:49-50` (P-7 / F-27) |
| an objective's result is a replicated status with a normalised `Score` (0..1) and its `Value` / `Target` | ✅ `ObjectiveStatus`, `ObjectiveRules.WriteScore` |
| an objective's weight and `required` already live in its common block | ✅ `ObjectiveParamsJsonDtos.cs:12-13` |
| ⛔ a `checks.json` expect row reads only the WORLD; the training store is outside it | ✅ `ScenarioChecks.cs:501-542` |

## 2. The NAS tree, and who touches what

```
<NAS>/training/                                  ⭐ only the TrainingService reads or writes anything here (T-60, T-72)
  schema.json                                    { "schemaVersion": 1 } — the tree's own version
  areas.json                                     skill areas, their levels and skills, their rule parameters        SEEDED from git
  plans/<planId>.json                            training plans                                                     SEEDED from git
  instructors/<login>.json                       instructor accounts (no secret)                                    SEEDED (dev) · web app
  trainees/<traineeKey>.json                     identity, unit, assigned plans (no secret)                         SEEDED (dev) · web app
  private/credentials/{trainee|instructor}/<key>.json  PIN / password hashes + lockout — the service account only  SEEDED (dev) · web app  (§19 ⑩)
  attempts/<traineeKey>/<yyyy>/<attemptId>.json  one file per attempt, APPEND-ONLY                                  runtime
  events/<traineeKey>/<yyyy>/<eventId>.json      one file per progress event, APPEND-ONLY                           runtime
  progress/<traineeKey>.json                     the derived cache (rebuildable)                                    runtime
  index/units/<unitId>.json                      per-unit summary for the web app (rebuildable)                     runtime
<NAS>/scenarios/training/<area>/<name>/scenario.json  ·  …/rehearsal/<area>/<name>/  the scenarios (content; the service READS their headers)
<station local data>/training-spool/<attemptId>.json  the remote client's durable spool (T-64) — never the NAS
```

```mermaid
classDiagram
  direction LR
  class AreasFile { areas.json }
  class PlanFile { plans/planId.json }
  class ScenarioHeaderTraining { scenario.json header.training }
  class TraineeFile { trainees/key.json }
  class CredentialFile { private/credentials/key.json }
  class AttemptFile { attempts/key/yyyy/id.json }
  class EventFile { events/key/yyyy/id.json }
  class ProgressFile { progress/key.json «cache» }
  class UnitIndex { index/units/unit.json «cache» }
  PlanFile ..> AreasFile : levels, skills
  PlanFile ..> ScenarioHeaderTraining : steps name scenarios
  ScenarioHeaderTraining ..> AreasFile : area, level, skills
  TraineeFile ..> PlanFile : assigned plans
  AttemptFile ..> TraineeFile
  AttemptFile ..> PlanFile : plan + version + step
  AttemptFile ..> ScenarioHeaderTraining : scenario + version
  EventFile ..> TraineeFile
  ProgressFile ..> AttemptFile : derived
  ProgressFile ..> EventFile : derived
  UnitIndex ..> ProgressFile : derived
```

*What the picture shows that prose hid: every arrow points from a RECORD to a DEFINITION, and only the two caches are derived. A definition (area, plan,
scenario) can change version while the records keep naming the version they were made under, so the history never re-reads differently.*

## 3. The scenario header's `training` block — what a scenario trains, and how it is judged

⭐ It joins the header beside `features` (read and written by `ScenarioHeaderJson`). The indicators REFERENCE the scenario's own objectives (T-3): weight and
`required` stay in the objective's common block, and the block adds only what the objective does not know.

```jsonc
// scenarios/training/navigation/nav-n1-three-checkpoints/scenario.json  (header excerpt)
"header": {
  "subsystemType": "Hrot.Scenario",
  "schemaVersion": "1.0",
  "terrainName": "test-town",
  "description": "What: … · Judge: …",
  "features": { "hud.own-evaluation": "on", "hud.objectives": "on" },   // the HUD preset (T-68)
  "training": {
    "schemaVersion": 1,
    "version": 3,                         // bumped by the author whenever the assessment changes (pass marks, indicators); stamped on every attempt
    "area": "navigation",                 // areas.json
    "level": 1,
    "kind": "training",                   // "training" | "rehearsal" (T-11)
    "debrief": null,                      // null = the area's domain default (T-50); "generic" here
    "trainee": "@Trainee",                // the entity the trainee possesses (T-66); the objectives' subject
    "root": "@Course",                    // the composite objective whose GO / NO-GO is the attempt's outcome
    "timeLimitSeconds": 900,              // the run ends here if nothing else ended it (T-1)
    "indicators": [
      { "id": "cp-reached",  "objective": "@CheckpointsReached", "skill": "navigation.route", "icon": "location-dot",
        "unit": "count",     "good": 3,   "bad": 0,   "hud": true },
      { "id": "course-time", "objective": "@CourseTime",         "skill": "navigation.pace",  "icon": "stopwatch",
        "unit": "s",         "good": 420, "bad": 900, "hud": true },
      { "id": "no-forbidden","objective": "@StayOutOfMinefield", "skill": "navigation.discipline", "icon": "ban",
        "unit": "violations","good": 0,   "bad": 1,   "hud": false }
    ]
  }
}
```

| field | rule |
|---|---|
| `area`, `level`, `kind` | the ONE source of a step's area, level and kind (T-61) |
| `version` | an integer the author raises when the assessment changes; the attempt stores it, and the content hash of the file beside it (§4.5) |
| `trainee` | an entity KEY (`@Key`, the scenario-entity-key form); a group scenario lists several roles: `"trainees": ["@Trainee1", "@Trainee2"]` (T-66) |
| `root` | the composite objective (`WeightedMean` / `AllMustPass`) whose final state is GO (Achieved) or NO-GO (Failed) |
| `indicators[].objective` | an objective entity in the SAME scenario; its `Score` (0..1) is the indicator's normalised score; its `Value` is shown with `unit` |
| `indicators[].skill` | a skill of the area (areas.json); several indicators may train one skill |
| `good` / `bad` | DISPLAY marks for the bar's colour ramp (T-23 / §17.4); the PASS is the objective's own (its target and the composite) |
| `hud` | whether the indicator joins the HUD bars when `hud.own-evaluation` is on |

## 4. The files — one example each

### 4.1 `areas.json` — areas, levels, skills and their rule parameters

```jsonc
{
  "schemaVersion": 1,
  "areas": [{
    "id": "navigation", "name": "Checkpoint navigation", "domain": "tactics", "icon": "route",
    "levels": [ { "level": 1, "name": "Basic" }, { "level": 2, "name": "Qualified" } ],
    "skills": [
      { "id": "navigation.route",      "name": "Finding the checkpoints" },
      { "id": "navigation.pace",       "name": "Pace" },
      { "id": "navigation.discipline", "name": "Keeping out of forbidden ground" }
    ],
    "params": {
      "alpha": 0.3,               // the recency weight of the newest result (T-63)
      "fadeHalfLifeDays": 60,     // proficiency fades toward 0 with time since practice
      "ready": 0.8, "nearly": 0.6,
      "rehearsalCooldownHours": 24,
      "retrainingRuns": 2,        // training attempts of that level owed after a NO-GO rehearsal (T-56)
      "validityMonths": null      // null = proven levels never expire (slice 1)
    }
  }]
}
```

### 4.2 `plans/nav-basic.json` — a plan

```jsonc
{
  "schemaVersion": 1, "id": "nav-basic", "version": 2, "name": "Checkpoint navigation — basic course",
  "parts": [
    { "id": "p1", "name": "Level 1", "unlock": { "always": true },
      "steps": [
        { "id": "N-1", "scenario": "training/navigation/nav-n1-three-checkpoints",  "unlock": { "always": true } },
        { "id": "N-2", "scenario": "rehearsal/navigation/nav-n2-three-checkpoints", "unlock": { "anyOf": [
              { "proficiency": { "skillsOf": "N-1", "atLeast": "ready" } },
              { "released": true } ] } } ] },
    { "id": "p2", "name": "Level 2", "unlock": { "levelHeld": { "area": "navigation", "level": 1 } },
      "steps": [
        { "id": "N-3", "scenario": "training/navigation/nav-n3-five-checkpoints",  "unlock": { "always": true } },
        { "id": "N-4", "scenario": "rehearsal/navigation/nav-n4-five-checkpoints", "unlock": { "anyOf": [
              { "proficiency": { "skillsOf": "N-3", "atLeast": "ready" } }, { "released": true } ] } } ] }
  ]
}
```

**The unlock grammar** (one evaluator, every clause pure over the progress):

| clause | true when |
|---|---|
| `{"always": true}` | always |
| `{"levelHeld": {"area", "level"}}` | a rehearsal GO at that level in that area, or a `release` / `levelSet` event (§4.6) |
| `{"stepPassed": "N-3"}` | an attempt of that step ended GO |
| `{"proficiency": {"skillsOf": "N-1" \| "skills": [...], "atLeast": "ready" \| "nearly" \| 0.75}}` | every named skill's proficiency ≥ the mark |
| `{"partComplete": "p1"}` | every step of the part has a GO |
| `{"metMalfunctions": ["drone.link-loss", …]}` | ⭐ CE-2515 C — every named malfunction kind appears in the `Malfunctions` of a COUNTED attempt of this trainee (the union over attempts); the reason names the kinds still missing. Owner: DESIGN_Drone_Operator_Training.md §9.10 (DC-4) |
| `{"released": true}` | an instructor's `release` event names this step or its level |
| `{"allOf": [...]}`, `{"anyOf": [...]}` | the obvious |

⭐ A rehearsal step is ALSO gated by the rehearsal rule (§5.4) whatever its unlock says.

### 4.3 `trainees/<traineeKey>.json` and `private/credentials/<subjectKey>.json`

```jsonc
// trainees/7f3c1e2a-….json
{ "schemaVersion": 1, "key": "7f3c1e2a-5b0d-4c51-9e3e-1f2a4b6c8d90", "militaryId": "CZ-104-88213",
  "firstName": "Adam", "middleName": null, "lastName": "Král", "unit": "2coy",
  "plans": ["nav-basic"], "active": true, "dev": true, "version": 4 }

// private/credentials/7f3c1e2a-….json      (the same shape for an instructor, keyed by the login)
{ "schemaVersion": 1, "subject": "trainee:7f3c1e2a-…",
  "algorithm": "PBKDF2-SHA256", "iterations": 600000, "salt": "base64…", "hash": "base64…",
  "failedAttempts": 0, "lockedUntil": null, "changedUtc": "2026-11-29T08:00:00Z", "version": 2 }
```

### 4.4 `instructors/<login>.json`

```jsonc
{ "schemaVersion": 1, "login": "novak.p", "name": "Sgt. Petr Novák", "role": "instructor",   // "instructor" | "admin"
  "units": ["2coy"], "active": true, "dev": true, "version": 1 }
```

### 4.5 `attempts/<traineeKey>/<yyyy>/<attemptId>.json` — the record

```jsonc
{ "schemaVersion": 1, "id": "a1b2c3d4-…",                     // issued by StartAttempt
  "trainee": "7f3c1e2a-…", "unit": "2coy",                     // the unit AT THE TIME (statistics follow history)
  "session": "s-…", "station": "lane-3-pc",
  "plan": { "id": "nav-basic", "version": 2, "step": "N-2" },
  "scenario": { "path": "rehearsal/navigation/nav-n2-three-checkpoints", "trainingVersion": 3, "contentHash": "sha256:…" },
  "area": "navigation", "level": 1, "kind": "rehearsal",
  "startedUtc": "2026-11-29T14:02:11Z", "endedUtc": "2026-11-29T14:09:40Z", "simSeconds": 448.6,
  "outcome": "NoGo",                                           // "Go" | "NoGo" | "Aborted" | "Abandoned"
  "endReason": "time limit",                                   // the ExerciseResult reason, or "gave up", or "load failed"
  "rootScore": 0.62,
  "indicators": [
    { "id": "cp-reached",   "skill": "navigation.route",      "value": 2,     "unit": "count", "score": 0.67, "state": "Failed" },
    { "id": "course-time",  "skill": "navigation.pace",       "value": 448.6, "unit": "s",     "score": 0.76, "state": "Achieved" },
    { "id": "no-forbidden", "skill": "navigation.discipline", "value": 0,     "unit": "violations", "score": 1.0, "state": "Achieved" } ],
  "summary": null,                                             // the type controller's aggregates (T-36 / T-54); null for the generic debrief
  "recordingRef": null }
```

### 4.6 `events/<traineeKey>/<yyyy>/<eventId>.json` — people's actions (T-57)

```jsonc
{ "schemaVersion": 1, "id": "e-…", "trainee": "7f3c1e2a-…", "utc": "2026-11-29T15:00:00Z",
  "by": "instructor:novak.p",                                  // or "system"
  "kind": "release",                                           // release · levelSet · levelReset · pinReset · planAssign · planUnassign · deactivate · erase
  "payload": { "area": "navigation", "level": 1, "step": "N-2", "reason": "qualified at the live range 12 Nov" } }
```

### 4.7 `progress/<traineeKey>.json` — the cache (rebuildable from §4.5 + §4.6)

```jsonc
{ "schemaVersion": 1, "trainee": "7f3c1e2a-…", "computedUtc": "2026-11-29T14:09:41Z",
  "builtFrom": { "attempts": 7, "events": 1, "lastAttempt": "a1b2c3d4-…", "lastEvent": "e-…" },
  "areas": { "navigation": {
      "level": 1, "provenUtc": "2026-11-27T10:12:00Z",
      "skills": { "navigation.route": 0.71, "navigation.pace": 0.82, "navigation.discipline": 0.95 },
      "area": 0.80, "readiness": "ready",
      "rehearsal": { "nextOpensUtc": "2026-11-30T14:09:40Z", "retrainingOwed": 2, "afterNoGo": "a1b2c3d4-…" } } },
  "plans": { "nav-basic": { "version": 2, "unlocked": ["N-1", "N-2", "N-3"], "passed": ["N-1", "N-3"] } } }
```

## 5. The rules, as formulas

### 5.1 An indicator's score

`score` = the objective's `ObjectiveStatus.Score` at the run's end (0..1; *lower is better* already folded in by the objective). ⭐ No second normalisation.

### 5.2 Proficiency per SKILL (T-63)

For skill *k* of a trainee, over his COUNTED attempts (outcome Go or NoGo, NOT Aborted / Abandoned) in time order, each contributing the mean score of its
indicators that name *k*:

```
p₀ = first counted contribution
pᵢ = α · sᵢ + (1 − α) · pᵢ₋₁                           (α = area.params.alpha)
proficiency(k, now) = p_last · 0.5 ^ (daysSince(last counted attempt with k) / fadeHalfLifeDays)
area proficiency    = the mean of its skills' proficiencies that have any attempt (a skill never trained is excluded, and SAID: "pace: not yet trained")
readiness           = "ready" ≥ params.ready · "nearly" ≥ params.nearly · else "not yet"
```

⭐ A worked check: α 0.3, scores 0.5, 0.7, 0.9 ⇒ 0.5 → 0.56 → 0.662. Five runs of 0.9 from there ⇒ 0.87: repetition approaches the trainee's level
and never exceeds it (T-5).

### 5.3 A level is held

`level(area)` = the highest level L with a rehearsal attempt of area / level L ending **Go**, or a `levelSet` / `release` event for L, minus any later
`levelReset`. ⛔ Proficiency never grants a level.

### 5.4 The rehearsal gate (T-56) — for a rehearsal step at level L

```
lastNoGo = the latest NoGo rehearsal attempt of this area and level L (none ⇒ open)
open when BOTH:
  now ≥ lastNoGo.endedUtc + params.rehearsalCooldownHours
  count(counted TRAINING attempts of area at level L with startedUtc > lastNoGo.endedUtc) ≥ params.retrainingRuns
an instructor's "release" naming the step opens it at once (an event)
```

### 5.5 The recommender

```
candidates = every step of the trainee's ASSIGNED plans that is unlocked (§4.2) and, for a rehearsal, open (§5.4)
for each candidate:
  rehearsal → eligible only when the level is not yet held AND readiness(area) == "ready"
  training  → need = 1 − min over the step's skills of proficiency(skill)        (an untrained skill counts as 0)
pick, in order:
  1. an eligible rehearsal (he is ready: the check comes first)
  2. the training step with the HIGHEST need, ties broken by: the lower level · the LEAST recently attempted · the plan's step order
return up to 3, each with its REASON:
  "Rehearsal N-2 — you are ready (proficiency 0.82)" · "N-3 trains pace (0.41), your weakest skill" · "N-1 — not tried for 21 days"
```

### 5.6 The attempt's outcome

| how the run ended | outcome | counted? |
|---|---|---|
| `ExerciseResult` Ended and the `root` objective Achieved | `Go` | ✅ |
| Ended, root Failed or not Achieved (the time limit, a required objective failed) | `NoGo` | ✅ |
| the trainee pressed *Give up* (the flow tags it before the ender ends the run) | `Aborted` | ⛔ |
| started but never recorded within 24 h, or the load failed | `Abandoned` (written by the service) | ⛔ |

## 6. The API — `ITrainingService` (and the same routes over HTTP)

| call | REST | who | notes |
|---|---|---|---|
| `LogIn(militaryId or login, secret)` → `Session` | `POST /api/v1/sessions` | station, web | lockout; ONE live session per trainee (§9 G-8) |
| `LogOut(session)` | `DELETE /api/v1/sessions/{id}` | both | |
| `Areas(session)` → areas + his levels + readiness | `GET /api/v1/me/areas` | station | T2 |
| `Offered(session, area)` → plan parts / steps with state + the recommendation with reasons | `GET /api/v1/me/areas/{area}/steps` | station | T3, §5.5 |
| `Briefing(session, step)` → the scenario's header + indicators + the gate's reason if closed | `GET /api/v1/me/steps/{step}/briefing` | station | T4 |
| `StartAttempt(session, step)` → attemptId | `POST /api/v1/attempts` | station | refused with the reason when locked or closed |
| `RecordAttempt(session, attempt)` | `PUT /api/v1/attempts/{id}` | station | idempotent on the id (T-60, T-64) |
| `Progress(session)` | `GET /api/v1/me/progress` | station, web | T7, W2 |
| instructor: trainees · units · scenarios · events | `GET/POST /api/v1/trainees…`, `/units/…`, `/scenarios/…`, `POST /api/v1/trainees/{key}/events` | web | W1–W4 |

## 7. Machine drivability — so an AI agent and the regression suite can run it all *(🔒 user)*

```mermaid
sequenceDiagram
  participant A as AI agent / checks.json
  participant D as debug API (/training/…) or the checks' do-actions
  participant F as TrainingFlowSystem
  participant S as ITrainingService (embedded)
  participant R as the run (scripted body)
  A->>D: POST /training/login {militaryId, pin}
  D->>F: the SAME ITrainingFlow call the T1 screen makes
  F->>S: LogIn
  A->>D: GET /training/state → {state: "Choosing", offered: [...], recommended: [...]}
  A->>D: POST /training/choose {step: "N-1"} · POST /training/start
  F->>R: load Live, possess @Trainee
  A->>R: do: body walk [x, y] … (the checkpoints)
  R-->>F: ExerciseResult Ended
  A->>D: GET /training/state → {state: "Debriefing", verdict, indicators}
  A->>D: POST /training/debrief/close
  F->>S: RecordAttempt
  A->>D: GET /training/state → {state: "Choosing", unlocked: ["N-1","N-2"]}
```

*What the picture shows that prose hid: the agent never calls the service directly. It drives the SAME flow the screens drive, so the screens cannot do
anything the agent cannot test.*

| # | decision | why |
|---|---|---|
| D-1 | ⭐⭐⭐ **debug API routes for the flow**: `GET /training/state` (the flow state, offered steps, recommendation with reasons, the gate's reason, the last attempt), `POST /training/login`, `/logout`, `/choose`, `/start`, `/giveup`, `/debrief/close`, `/next`, `/repeat`; each calls `ITrainingFlow` exactly as a screen button does. Plus `GET /training/store/...` (read-only views of the trainee's attempts, events and progress) for asserting | 🔒 user (*"fully machine drivable … AI agent can drive it"*); the `ai-debug-http` pattern |
| D-2 | ⭐⭐ **checks.json gets a `training` do-action** (`{"training": {"login": {"militaryId", "pin"}}}`, `{"choose": "N-1"}`, `"start"`, `"giveUp"`, `"closeDebrief"`) **and a `training` expect row** reading the flow's state and the embedded store (`{"on": "training", "path": "lastAttempt.outcome", "op": "==", "value": "Go"}`, `"unlocked"`, `"rehearsal.nextOpensUtc"`). ⚠ An extension of `DESIGN_Scenario_Regression.md`'s grammar | §1 last row: expect rows read only the world today |
| D-3 | ⭐⭐ **the clock is injectable** in the service (`ITrainingClock`): the debug API's `POST /training/clock {utc}` (dev builds only) lets a test pass the 24 h cool-down in one call | the rehearsal gate must be testable in seconds |
| D-4 | ⭐ **three test layers**: ① rails on the rules engine (synthetic attempts, an injected clock: §5's formulas, the unlock grammar, the gate, the recommender's order) · ② one-run scenarios (`checks.json`: login → run → record, GO and NO-GO) · ③ a multi-run SESSION script (an agent or a scripted list of debug-API calls: N-1 GO → N-2 unlocked → N-2 NO-GO → refused → the clock +24 h → 2 × N-1 → N-2 open) | one scenario run is one attempt; the plan's logic needs several |
| D-5 | ⭐ **a fresh dev store per test**: the embedded service accepts a store root, and every test seeds a temporary one from `data/shared/training/` | tests never share history |

## 8. What the seed holds (`data/shared/training/`, T-59)

| file | dev content |
|---|---|
| `areas.json` | `navigation` (§4.1) |
| `plans/nav-basic.json` | §4.2 |
| `trainees/*.json` + `private/credentials/*.json` | 3 dev trainees (one fresh, one at level 1, one locked out) with PIN `000000`, `dev: true` |
| `instructors/*.json` + credentials | one instructor, one admin, password `dev` |
| ⛔ never | attempts, events, progress: runtime only; the seed never overwrites a non-dev file |

## 9. GAPS the drafting exposed — each with a lean

| # | gap | lean |
|---|---|---|
| G-1 | **which plans a trainee is on** was never said | `trainee.plans`, set by an instructor (`planAssign` event) or by his unit's default plan list (`index/units`) |
| G-2 | **the service needs the scenarios' `training` blocks** to brief, check and recommend: where does it read them? | ⭐ it reads `<NAS>/scenarios/**/scenario.json` headers READ-ONLY (content, not the store) into a catalogue, rebuilt when the seed or a save changes them; a plan step naming a missing scenario is a load-time error the web app shows |
| G-3 | **a scenario changed after attempts were made** (pass marks moved) | the header's `training.version` + the content hash on the attempt; proficiency uses all versions; the web app's scenario statistics split by version |
| G-4 | **which entity is the trainee** in the scenario, and the objectives' subject | `training.trainee: "@Trainee"` (an entity key); every indicator objective's `subject` is that key; a validator refuses a training scenario whose indicators' subject is not a trainee role |
| G-5 | **the outcome from the world**: which objective is "the" verdict | `training.root`; a validator refuses a training scenario without one |
| G-6 | **the HUD bars' good / bad marks** are display-only and could disagree with the objective's pass | they are DISPLAY marks; the briefing shows the objective's own pass, and a validator warns when the pass lies outside [good, bad] |
| G-7 | **an untrained skill** in the area proficiency | excluded from the mean and SAID in the UI ("pace: not yet trained") so a partial picture never reads as complete |
| G-8 | **one trainee logged in on two stations** | one live session per trainee: a second login is refused with "logged in at lane-3-pc since 14:02"; an instructor can end a session |
| G-9 | **unit changes over time** | the attempt stamps the unit at its time; unit statistics use the attempt's unit |
| G-10 | **a training step's GO** | recorded and shown, but it proves nothing: only a rehearsal GO holds a level (§5.3) |
| G-11 | **the expect grammar cannot see attempts** | D-2 (a `training` expect row) |
| G-12 | **a 24 h cool-down in a test** | D-3 (the injectable clock) |
| G-13 | **the forbidden area's objective** ("never enter") | Q-41: an existing area objective inverted if one fits; else one tiny kind, needed only from N-3 |
| G-14 | **erasing a trainee** vs append-only files | erase deletes his attempts / events / progress / credential files and writes ONE `erase` event under a new anonymous key (no personal data) for the audit count; a hard requirement of personal-data law over append-only |
| G-15 | **the time limit vs the objectives' deadlines** | `timeLimitSeconds` ends the RUN; deadlines fail single objectives earlier; the time limit is the scenario's `EndExercise` trigger, authored once |
| G-16 | **plan version changes mid-progress** | the progress is re-derived against the NEW version; a step the new version removed keeps its attempts (shown under "retired steps"); a proven level is never re-locked (T-62) |

## 10. Round 2 — the trainee is SPAWNED, the verdict is his MEMBER ROOT, plans are assigned on the trainee, deleted not erased *(🔒 user, `2026-11-29`)*

> *"trainee is put on a plan by instructor using the web app. for our testing, the plan and the assignment of a trainee to a plan is in the seeded training
> management plan data · G-2: ok · G-3: ok · G4, G5: the trainee is not in the scenario directly, it gets spawned at lane origin position. when spawning in the
> training plan mode (for example the self-training that we designed before), we need to tell the training management system that a trainee started playing a
> scenario. how do we define what objective in the scenario is the verdict? · do not erase trainees, just mark them deleted"*

**INVENTORY (§10):**
- `MemberEvaluationBehavior.cs:24-32` + `MemberEvaluationParamsJsonDto` (`ObjectiveParamsJsonDtos.cs:311-321`: `library`, `overrides`, `members`: roster | side, `aggregate`: mean | points).
- `TraineeDebrief.cs:32-36` (*"the man's member root (a child of a MemberEvaluation whose Subject is him)"*).
- `DESIGN_Player_Join.md` §10 (S2: roles, spawn AREAS: *"a role spawns at a free point of its side's area and is possessed"*, D-10, D-11; built).
- The lane entity (marksmanship §8 T-86).
- Coverage could not be checked.

| the answer rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| **an evaluation that binds LATE already exists**: `MemberEvaluation` inserts, for every member it has not served yet, ONE macro from its library AT that member with args `{subject: member, parent: this}`, live, so a man who appears later still gets his instance and a casualty's instance keeps its result | ✅ `MemberEvaluationBehavior.cs:25-31` | ✅ rules S4 E-1, SR-72 / SR-81 |
| its members are the subject's roster, or every man of the side as he appears (a respawned man is in no roster) | ✅ `members: roster \| side` | ✅ S7 P-5 |
| the inserted macro's ROOT (the "member root", subject = him) is already what the trainee debrief reads as HIS result | ✅ `TraineeDebrief.cs:32-36` | ✅ PH-6 |
| a role is already SPAWNED at a spawn area of its side and possessed by the station | ✅ Player Join S2 (built) | ✅ D-10, D-11 |

```mermaid
sequenceDiagram
  participant F as station flow (self-training — or the deploy flow in a group exercise)
  participant Sv as ITrainingService
  participant W as the world (Live)
  participant St as the trainee start (a spawn point, e.g. a ShootingLane)
  participant B as TrainingAttemptBinder (the station's node)
  participant ME as MemberEvaluation (members: trainees)
  F->>W: load the scenario Live
  F->>St: spawn the TRAINEE role at the start (the S2 role spawn) and possess it
  W-->>B: PossessedBy: this station now holds a trainee-role man
  B->>Sv: StartAttempt(session, step) → attemptId  — "a trainee started playing"
  B->>W: TraineeOf {attemptId} on the man (unmanaged, recorded)
  ME->>W: a member not served yet: insert the evaluation macro AT him, subject = him
  Note over W: the macro's ROOT is his member root = HIS verdict, its leaves his indicators
  W-->>F: ExerciseResult Ended → the member root's state = GO / NO-GO
  F->>Sv: RecordAttempt(attemptId, the member root + the indicators under it)
```

*What the picture shows that prose hid: nothing in the scenario names the trainee in advance. He appears when the station spawns and possesses him, and three
existing mechanisms take it from there: the role spawn, the possession, and the late-binding evaluation. The one new piece is the binder that turns "this
station's trainee is now in a body" into StartAttempt. The verdict is not a fixed objective in the scenario: it is the root of HIS evaluation instance.*

| # | decision | why |
|---|---|---|
| G-1 ✅ | **the plan assignment lives ON THE TRAINEE** (`trainee.plans`, a versioned field the web app edits; each change also writes a `planAssign` / `planUnassign` event for the audit). The SEED's dev trainee files carry their assignments, so a fresh dev store is ready to run | 🔒 user (*"put on a plan by instructor using the web app … for our testing … in the seeded … data"*); ⚠ read as "the seeded trainee records name their plans" — one owner of the fact (the trainee), not a list inside the plan |
| G-4 ✅ | ⛔ **REVISED by stations §6 E-10 / E-11** (the deploy server spawns; the start is a spawn area) — ⭐⭐⭐ **the trainee is SPAWNED, never pre-placed**: the scenario declares a **TRAINEE ROLE** (Player Join D-10: the TKB person type + the role name `Trainee`) and a **TRAINEE START** (a spawn point of the trainee's side with a facing, Player Join D-11 with a point-sized area). A `ShootingLane` (marksmanship §8) IS such a start with a course; a navigation scenario has a plain start at the first leg. The station flow spawns the role at the start and possesses it, on the existing S2 path | 🔒 user (*"spawned at lane origin position"*); ⭐ one spawn path |
| G-4b | ⛔ **REVISED by stations §19 TST-4** (the server stamps TraineeOf) — ⭐⭐ **"a trainee started playing" = the moment his station first possesses a trainee-role man**: a `TrainingAttemptBinder` on the station's node sees the possession, calls `StartAttempt`, and stamps the man with **`TraineeOf {attemptId}`** (unmanaged, recorded). The SAME binder serves the self-training flow and a group exercise joined through the deploy flow. ⛔ SUPERSEDES §6's `StartAttempt` at the briefing's *Start*: the attempt starts with the BODY, not with the button | 🔒 user (*"we need to tell the training management system that a trainee started playing a scenario"*) |
| G-5 ✅ | ⭐⭐⭐ **the verdict is the trainee's MEMBER ROOT**: the scenario holds ONE `MemberEvaluation` objective whose members are the trainees, with a library of EVALUATION MACROS; each spawned trainee gets an instance AT him with subject = him; that instance's root composite (`WeightedMean` / `AllMustPass`) is HIS verdict (Achieved = GO, Failed / not Achieved at the end = NO-GO), and the objectives under it are HIS indicators. The scenario's `training` block names the evaluation (`"evaluation": "@TraineeEvaluation"`) instead of a fixed root | 🔒 user (*"how do we define what objective in the scenario is the verdict?"*); ⭐ exactly what the trainee debrief already reads (claim row 3) |
| G-5b | ⭐ **`MemberEvaluation` gains `members: "trainees"`** — every man carrying `TraineeOf` (a third value beside `roster` and `side`, the same per-member insertion) — so the AI men of the trainee's side get no evaluation | ⚠ the one extension to the rules engine; `side` would evaluate every AI soldier too |
| G-5c | ⭐⭐ **the INDICATORS move into the evaluation MACRO's header** (`training.indicators`, the same shape as §3, the `objective` fields naming objectives INSIDE the macro): one standards macro serves every scenario of a course family with its params (the checkpoints, the deadlines). The SCENARIO's `training` block keeps `version`, `area`, `level`, `kind`, `debrief`, `timeLimitSeconds`, `start`, `role`, `evaluation`. ⛔ SUPERSEDES §3's `trainee` / `root` / in-scenario `indicators` | the indicators belong with the objectives they name |
| G-14 ✅ | ⭐⭐ **trainees are never erased — they are marked DELETED**: `trainee.deleted: {utc, by}` (and an event); a deleted trainee cannot log in, is hidden from lists and statistics by default, keeps every attempt and event, and an Admin can RESTORE him. ⛔ SUPERSEDES §9 G-14 (erase) and training T-72's erase | 🔒 user (*"do not erase trainees, just mark them deleted"*) ⚠ a personal-data retention policy may later require a real erase; that is a user decision, not built |

**§3 revised — the scenario's block and the evaluation macro's block:**

```jsonc
// scenarios/training/navigation/nav-n1-three-checkpoints/scenario.json  (header excerpt)
"training": {
  "schemaVersion": 1, "version": 3, "area": "navigation", "level": 1, "kind": "training", "debrief": null,
  "role": "Trainee",                     // the role the station spawns (Player Join D-10)
  "start": "@Start",                     // the trainee start (a point spawn area with a facing; a ShootingLane is one)
  "evaluation": "@TraineeEvaluation",    // the MemberEvaluation (members: "trainees") whose per-trainee ROOT is the verdict
  "timeLimitSeconds": 900
}
// …and in "entities": the MemberEvaluation objective  { "Behavior": { "Name": "MemberEvaluation", "Params": {
//      "common": { "title": "Trainee evaluation" }, "library": "evaluation/navigation", "members": "trainees" } } }

// macros/evaluation/navigation/Default.json  (the evaluation macro, header excerpt) — inserted AT each trainee, subject = him
"header": { "kind": "macro", "params": [ { "name": "checkpoints" }, { "name": "courseLimitSeconds" } ],
  "training": { "schemaVersion": 1, "root": "@Verdict", "indicators": [
      { "id": "cp-reached",   "objective": "@CheckpointsReached", "skill": "navigation.route",      "icon": "location-dot", "unit": "count", "good": 3,   "bad": 0,   "hud": true },
      { "id": "course-time",  "objective": "@CourseTime",         "skill": "navigation.pace",       "icon": "stopwatch",    "unit": "s",     "good": 420, "bad": 900, "hud": true },
      { "id": "no-forbidden", "objective": "@StayOutOfMinefield", "skill": "navigation.discipline", "icon": "ban",          "unit": "violations", "good": 0, "bad": 1, "hud": false } ] } }
```

| a validator refuses a training scenario … | because |
|---|---|
| without a `role`, a `start` and an `evaluation` whose members are `trainees` | no trainee, no place, no verdict |
| whose evaluation macro has no `training.root`, or an indicator naming an objective outside the macro | the verdict and the indicators must be HIS |
| whose `start` is not of the trainee's side | the spawn would be refused at run time |

## 11. The exchange between the simulation and training management — end to end *(🔒 user, `2026-11-29`: "pls explain how we exchange data between the simulation and the training management system")*

⭐ **Three parties, and ONE rule for who talks to whom:** the **world** (the scenario's entities, objectives and statuses, replicated as today) never calls the
training service; the **station flow** (`TrainingFlowSystem` and its binder and debrief controller, on the trainee's station) is the ONLY caller; the **service**
holds the history and computes everything derived from it (progress, recommendations, series).

```mermaid
sequenceDiagram
  participant T as trainee (screens T1–T7)
  participant F as station flow
  participant Sv as ITrainingService
  participant W as world (Live)
  T->>F: log in
  F->>Sv: LogIn → Session (trainee, levels, assigned plans)
  F->>Sv: Offered(area) → steps (open / locked + why) + RECOMMENDED (reasons)
  T->>F: pick a step (or "Train next" = recommended[0])
  F->>Sv: Briefing(step) → scenario path + its training block + indicators + the gate
  F->>W: load the scenario Live, spawn the trainee role at the start, possess it
  W-->>F: PossessedBy (the binder)
  F->>Sv: StartAttempt(step, scenario version + hash) → attemptId  (re-checks the gate)
  F->>W: TraineeOf {attemptId} on his man → his evaluation is inserted
  Note over F,W: the run — NO service traffic, the HUD reads his objective statuses locally
  W-->>F: ExerciseResult Ended
  F->>F: build the AttemptDraft from the WORLD (his member root + its indicator statuses + the controller's summary)
  F->>Sv: Preview(draft) → progress change + the NEXT recommendations (nothing stored)
  T->>F: the debrief (the world's own detail + the preview's "proficiency 0.62 → 0.68", "What next")
  T->>F: close the debrief
  F->>Sv: RecordAttempt(draft) (via the spool) → the stored progress
  F->>W: unload
  T->>F: My progress
  F->>Sv: History(area, by week) → series for the charts
```

*What the picture shows that prose hid: the service is called only at the edges of a run (before it starts and after it ends), never during it. The debrief's
detail comes from the world, while its "what this did to my progress" comes from the service as a PREVIEW, so the debrief can show it before anything is
recorded.*

| moment | call | carries → returns | where the data comes from |
|---|---|---|---|
| log in | `LogIn(militaryId, pin)` | → `Session {token, trainee, levels, plans}` | the store |
| choose | `Offered(area)` | → `[{step, scenario, kind, level, state: open \| locked \| gated, why, best, attempts}]` + `recommended: [{step, reason}]` | the store + §5.5 (the SERVICE computes it; ⛔ never the station) |
| imposed mode | the same `Offered`; a plan with `"guided": true` lets the station start ONLY `recommended[0]` ("Train next") | — | the plan file |
| brief | `Briefing(step)` | → `{scenario path, training block, indicators (id, icon, unit, good / bad, pass), rules, gate}` | the scenario catalogue (G-2) |
| start | the station loads the scenario itself (the editor's run transport, or its own lane cluster); on POSSESSION the binder calls `StartAttempt(step, scenarioVersion, contentHash)` | → `attemptId` (or a refusal: locked, gated, a session elsewhere) | ⭐ the gate is re-checked HERE, authoritatively |
| run | ⛔ none | — | the HUD bars read his objective statuses in the world |
| end | the flow reads the WORLD: his member root's state (GO / NO-GO), each indicator's `ObjectiveStatus` (value, score, state) by the evaluation macro's `training.indicators`, the debrief controller's `Summary()` | builds `AttemptDraft {attemptId, outcome, endReason, simSeconds, indicators[], summary}` | replicated statuses (the station receives them like any node) |
| debrief | `Preview(draft)` | → `{progressBefore, progressAfter, levelChange?, unlocked[], gate, recommended[]}` — computed by the SAME code as `RecordAttempt`, stored NOWHERE | the store + the draft |
| close | `RecordAttempt(draft)` through the spool (T-64) | → the stored `progress` | — |
| progress | `Progress()` · `History(area, from, to, by: "week" \| "attempt")` | → `{skills: {id: [[weekUtc, p], …]}, indicators: {id: [[attemptUtc, value, score], …]}, levels: [[utc, level]]}` | the store; series computed by the service (§10 of the training design: one measure for the charts and the "ready" decision) |
| web app | the same reads with an instructor session, scoped to his units | — | the store + the unit index |

| # | decision | why |
|---|---|---|
| X-1 | ⭐⭐⭐ **the station flow is the ONLY caller**; the world never calls the service, and the service never reaches into the world | one seam; the world stays free of storage and network calls (no allocation, no blocking on the frame) |
| X-2 | ⭐⭐ **`Preview(draft)`**: the debrief's progress change and "What next" come from the service's own computation over the draft, without storing it. ⚠ When the service is unreachable the debrief says *"your progress updates when the training server is back"*, and the attempt waits in the spool | the gap the drafting exposed: the debrief needs the result before the record (T-36 records at close) |
| X-3 | ⭐⭐ **recommendations and series are computed ONLY by the service**; the station draws what it returns | one implementation of §5 (ruling 9); the web app and the station cannot disagree |
| X-4 | ⭐ **`"guided": true`** on a plan: the station offers only the recommended next step | 🔒 user (*"imposed by the skill progress recommendation mechanism"*) |
| X-5 | ⭐ **the draft's indicator values are read on the station from replicated statuses**, mapped by the evaluation macro's `training.indicators` (§10 G-5c); the station never computes a score itself | the objectives already compute every score (§5.1) |

## 12. The async API the station flow calls — `ITrainingService` (simplified) *(🔒 user, `2026-11-29`: "What will be the async API to the training management system? … Can you show simplified interface?")*

⭐ In `Hrot.Training.Contracts` (no engine dependency, shared with the web app, T-94). One implementation per side: the embedded service, and the HTTP
client (T-13). The same calls back the REST routes of §6.

```csharp
namespace Hrot.Training.Contracts;

public interface ITrainingService
{
    // ── session ────────────────────────────────────────────────────────────────────────────────────────
    Task<Result<Session>>          LogInAsync(string militaryId, string pin, string station, CancellationToken ct = default);
    Task                           LogOutAsync(SessionToken s, CancellationToken ct = default);

    // ── choosing and briefing ─────────────────────────────────────────────────────────────────────────
    Task<Result<AreaOverview[]>>   GetAreasAsync(SessionToken s, CancellationToken ct = default);                  // T2
    Task<Result<Offer>>            GetOfferAsync(SessionToken s, string area, CancellationToken ct = default);     // T3: steps + recommended
    Task<Result<Briefing>>         GetBriefingAsync(SessionToken s, StepRef step, CancellationToken ct = default); // T4

    // ── one attempt ───────────────────────────────────────────────────────────────────────────────────────
    Task<Result<AttemptId>>        StartAttemptAsync(SessionToken s, StepRef step, ScenarioStamp scenario, CancellationToken ct = default);
    Task<Result<AttemptPreview>>   PreviewAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default);    // nothing stored
    Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default); // idempotent on draft.Id

    // ── progress ──────────────────────────────────────────────────────────────────────────────────────────
    Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default);               // T7
    Task<Result<ProgressHistory>>  GetHistoryAsync(SessionToken s, string area, DateTime fromUtc, DateTime toUtc,
                                                   HistoryGrain grain, CancellationToken ct = default);           // charts
}

// ── the result: an expected refusal is a VALUE (shown to the trainee), never an exception ────────────────────
public readonly record struct Result<T>(T? Value, Refusal? Refusal) { public bool Ok => Refusal is null; }
public sealed record Refusal(RefusalCode Code, string Message);   // Message: the sentence the screen shows
public enum RefusalCode { WrongPin, LockedOut, SessionElsewhere, SessionExpired, StepLocked, RehearsalGated, UnknownStep,
                          ScenarioChanged, Unavailable /* the server cannot be reached: the spool takes over */ }

// ── the shapes (records, immutable) ─────────────────────────────────────────────────────────────────────────
public readonly record struct SessionToken(string Value);
public readonly record struct AttemptId(Guid Value);
public sealed record Session(SessionToken Token, TraineeInfo Trainee, string[] Plans);
public sealed record TraineeInfo(string Key, string MilitaryId, string DisplayName, string Unit);
public sealed record StepRef(string Plan, int PlanVersion, string Step);
public sealed record ScenarioStamp(string Path, int TrainingVersion, string ContentHash);

public sealed record AreaOverview(string Area, string Name, string Icon, int LevelHeld, string LevelName,
                                  double Proficiency, Readiness Readiness, Recommendation? Next);
public sealed record Offer(StepState[] Steps, Recommendation[] Recommended, bool Guided);
public sealed record StepState(StepRef Step, string Title, string Kind, int Level, StepOpen Open, string? Why,
                               string? Best, int Attempts);                    // Open: Open | Locked | Gated
public sealed record Recommendation(StepRef Step, string Reason);
public sealed record Briefing(StepRef Step, ScenarioStamp Scenario, string Title, string What, IndicatorInfo[] Indicators,
                              string Rules, string? GateReason);
public sealed record IndicatorInfo(string Id, string Name, string Icon, string Unit, double Good, double Bad, string Pass, bool Hud);

public sealed record AttemptDraft(AttemptId Id, Outcome Outcome, string EndReason, DateTime StartedUtc, DateTime EndedUtc,
                                  double SimSeconds, IndicatorValue[] Indicators, JsonElement? Summary);
public sealed record IndicatorValue(string Id, double Value, double Score, string State);
public sealed record AttemptPreview(ProgressSnapshot Before, ProgressSnapshot After, int? NewLevel, StepRef[] Unlocked,
                                    Recommendation[] Next);
public sealed record ProgressSnapshot(AreaProgress[] Areas);
public sealed record AreaProgress(string Area, int Level, Dictionary<string, double> Skills, double Proficiency, Readiness Readiness,
                                  DateTime? RehearsalOpensUtc, int RetrainingOwed);
public sealed record ProgressHistory(Dictionary<string, SeriesPoint[]> Skills, Dictionary<string, AttemptPoint[]> Indicators,
                                     LevelPoint[] Levels);
public readonly record struct SeriesPoint(DateTime Utc, double Value);
public readonly record struct AttemptPoint(DateTime Utc, double Value, double Score, Outcome Outcome);
public readonly record struct LevelPoint(DateTime Utc, int Level);

public enum Outcome { Go, NoGo, Aborted, Abandoned }
public enum Readiness { NotYet, Nearly, Ready }
public enum HistoryGrain { Week, Attempt }
```

**How the flow calls it — never awaiting on the frame:**

```csharp
// inside TrainingFlowSystem (main thread). ONE pending call at a time; the state machine waits in a "…ing" state.
private Task<Result<Offer>>? _pending;

void OnAreaChosen(string area)
{
    _state = FlowState.FetchingOffer;
    _pending = _service.GetOfferAsync(_session.Token, area, _cts.Token);   // off the frame: the client does the I/O
}

void Tick()                                                               // every frame, allocation-free while waiting
{
    if (_state == FlowState.FetchingOffer && _pending is { IsCompleted: true } t)
    {
        var r = t.Result; _pending = null;
        if (r.Ok) { _offer = r.Value; _state = FlowState.Choosing; }
        else      { _error = r.Refusal!.Message; _state = FlowState.Choosing; }   // the screen shows the sentence
    }
}
```

| # | decision | why |
|---|---|---|
| A-1 | ⭐⭐ **every call is `Task`-returning, takes a `CancellationToken`, and returns `Result<T>`**: an expected refusal is a value with the sentence to show; an exception means a BUG | the station shows refusals; it must never crash on a wrong PIN |
| A-2 | ⭐⭐ **the flow POLLS the task in its tick** (one pending call, a waiting state) instead of `await` on the frame thread or a continuation that touches the world; the embedded service completes on a worker, the HTTP client on its I/O thread | the hot-path and threading rules; no `MainThreadJobQueue` dependency in the flow (T-71 becomes unnecessary for the station) |
| A-3 | ⭐ **`RecordAttemptAsync` returning `Unavailable` is NOT a failure for the flow**: the remote client has already written the draft to its spool and will resend; the flow moves on and the debrief says so (X-2) | T-64 |
| A-4 | ⭐ **the shapes are immutable records** in the contracts assembly, serialised as §4's camelCase JSON (culture-invariant, UTC) | one definition for the station, the server and the web app |

## 13. Unlocking, recommending and imposing — where the criteria are DEFINED and where they RUN *(🔒 user, `2026-11-29`)*

> *"How the mechanism for recommending or imposing next scenarios to train works, where the criteria for recommending are executed and defined, and how also
> the criteria for unlocking next scenarios once the trainee reaches necessary skill level."*

```mermaid
graph TD
  subgraph DEFINED["DEFINED — data, authored in git, seeded"]
    A[areas.json<br/>skills · ready / nearly · alpha · fade · cool-down · re-training]
    P[plans/plan.json<br/>parts + steps · UNLOCK rules · recommend policy · guided]
    H[scenario header training block + its evaluation macro<br/>area · level · kind · indicators → SKILLS]
  end
  subgraph HISTORY["HISTORY — the store"]
    AT[attempts]
    EV[events: release · levelSet · planAssign …]
  end
  subgraph RUN["EXECUTED — ONE place: the TrainingService"]
    PR[Progress: skills' proficiency · levels held · readiness]
    UL[Unlock evaluator — §4.2 grammar]
    GT[Rehearsal gate — §5.4]
    RC[Recommender — §5.5, the plan's policy]
  end
  A --> PR
  H --> PR
  AT --> PR
  EV --> PR
  P --> UL
  PR --> UL
  PR --> GT
  AT --> GT
  UL --> RC
  GT --> RC
  P --> RC
  RC -->|Offer: steps open / locked / gated + why · recommended + reasons · guided| ST[station flow · web app]
  ST -->|StartAttempt: the SAME evaluator re-checks| UL
```

*What the picture shows that prose hid: every CRITERION is data, authored with the area, the plan and the scenario, and it all RUNS in one place, the service,
as a pure function of (definitions, attempts, events, now). The station only shows the answer, and StartAttempt re-asks the same evaluator, so a station can
never start a step the service would refuse.*

| question | where DEFINED | where it RUNS | what it does |
|---|---|---|---|
| what a scenario trains | the evaluation macro's `training.indicators[].skill` (§10 G-5c) | the service, when an attempt is recorded | each indicator's score feeds its skill's proficiency (§5.2) |
| when a skill is "ready" | `areas.json` `params.ready` / `nearly` | the service | `ready` ≥ 0.8 by default |
| when a step UNLOCKS | the plan: each part's and step's `unlock` rule (§4.2: `levelHeld`, `stepPassed`, `proficiency {skills, atLeast}`, `partComplete`, `released`, `allOf` / `anyOf`) | the service's ONE unlock evaluator: on every `GetOffer`, `Preview`, and again in `StartAttempt` | a part unlocks first, then a step inside it; re-evaluated from scratch each time (no stored "unlocked" flag is trusted) |
| when a LEVEL is held | a rehearsal GO at that level (§5.3) or an instructor's `release` / `levelSet` | the service | levels unlock the next parts (`levelHeld`) |
| when a REHEARSAL may be retaken | `areas.json` `rehearsalCooldownHours`, `retrainingRuns` (§5.4) | the service, as part of the step's state | `gated` with the reason, until both are met |
| what is RECOMMENDED | the plan's `recommend` (below) + `areas.json` thresholds | the service's recommender (§5.5), on `GetOffer` and `Preview` | up to 3 steps, each with its reason |
| what is IMPOSED | the plan's `"guided": true` | the station flow obeys it (it is in the `Offer`) | only `recommended[0]` can be started ("Train next") |

**The recommender's policy is per PLAN** (the gap this section closes; §5.5 had one fixed policy):

```jsonc
"recommend": {
  "policy": "weakest-skill",       // "weakest-skill" (§5.5: an open rehearsal when ready, else the training step whose skills are weakest)
                                   // | "in-order"     (the first unlocked step not yet passed, in the plan's order — a strict course)
  "rehearsalWhen": "ready",        // "ready" | "nearly" | "unlocked" — when a rehearsal is offered first
  "maxSuggestions": 3,
  "staleDays": 21                  // a step not practised for this long is suggested ("N-1 — not tried for 21 days")
}
```

| # | decision | why |
|---|---|---|
| R-1 | ⭐⭐⭐ **every criterion is DATA** (areas, plans, the scenarios' skills), and **every evaluation RUNS ONLY in the service**, as a pure function of (definitions, attempts, events, now) | one implementation; the station, the web app and a test cannot disagree; an injected clock tests it (D-3) |
| R-2 | ⭐⭐ **unlocks are never stored as truth**: re-evaluated on every read and re-checked in `StartAttempt` (the progress cache's `unlocked` list is a convenience, rebuilt) | a plan edit or an instructor's release takes effect at once, and a stale cache cannot open a step |
| R-3 | ⭐⭐ **the recommender's POLICY is chosen by the plan** (`recommend.policy`: `weakest-skill` · `in-order`) with its knobs; ⛔ no scripting language for policies — a new policy is a new named policy in the service | a strict course and a free-practice plan need different orders; named policies stay testable |
| R-4 | ⭐ **imposing = `guided`**: the same recommender, but the station offers only its first answer | 🔒 user (*"imposed by the skill progress recommendation mechanism"*), X-4 |
| R-5 | ⭐ **every answer carries its REASON** (why locked, why gated, why recommended) as the sentence the screen shows | the trainee and the instructor must see why, not just what |

## 14. A worked example — one plan, one trainee, every criterion in action *(🔒 user, `2026-11-29`: "provide a concrete but simple example of a plan with these criteria and recommendation settings demonstrated")*

⭐ These numbers are exact (the §5.2 formula, α = 0.3) and become the **rails of TR-S2a** as written: the same attempts in, the same offer out.

### 14.1 The definitions

```jsonc
// areas.json (the navigation area's params)
"params": { "alpha": 0.3, "fadeHalfLifeDays": 60, "ready": 0.8, "nearly": 0.6, "rehearsalCooldownHours": 24, "retrainingRuns": 2, "validityMonths": null }
// skills: navigation.route · navigation.pace · navigation.discipline

// plans/nav-basic.json
{ "schemaVersion": 1, "id": "nav-basic", "version": 2, "name": "Checkpoint navigation — basic course",
  "guided": false,
  "recommend": { "policy": "weakest-skill", "rehearsalWhen": "ready", "maxSuggestions": 2, "staleDays": 14 },
  "parts": [
    { "id": "p1", "name": "Level 1 — Basic", "unlock": { "always": true }, "steps": [
        { "id": "N-1", "scenario": "training/navigation/nav-n1-three-checkpoints",  "unlock": { "always": true } },
        { "id": "N-2", "scenario": "rehearsal/navigation/nav-n2-three-checkpoints",
          "unlock": { "anyOf": [ { "proficiency": { "skillsOf": "N-1", "atLeast": "ready" } }, { "released": true } ] } } ] },
    { "id": "p2", "name": "Level 2 — Qualified", "unlock": { "levelHeld": { "area": "navigation", "level": 1 } }, "steps": [
        { "id": "N-3", "scenario": "training/navigation/nav-n3-five-checkpoints",   "unlock": { "always": true } },
        { "id": "N-4", "scenario": "rehearsal/navigation/nav-n4-five-checkpoints",
          "unlock": { "anyOf": [ { "proficiency": { "skillsOf": "N-3", "atLeast": "ready" } }, { "released": true } ] } } ] } ] }

// what the scenarios train (their evaluation macros' indicators):
//   N-1, N-2: cp-reached → route · course-time → pace
//   N-3, N-4: the same + no-forbidden → discipline
```

### 14.2 Pvt. Adam Král goes through it *(each row evaluated right after the attempt; the fade over hours is ≤ 0.3 % and is ignored here)*

| # | when | he runs | indicator scores (route · pace) | outcome | route | pace | area | what the service then OFFERS |
|---|---|---|---|---|---|---|---|---|
| 0 | day 1 09:00 | — | — | — | — | — | — | **N-1 open** · N-2 🔒 *"needs route and pace ready (not yet trained)"* · part 2 🔒 *"needs Level 1"* · ⭐ recommended: **N-1** *"trains route and pace — not yet trained"* |
| 1 | 09:20 | N-1 | 0.67 · 0.60 | NO-GO | 0.670 | 0.600 | 0.635 nearly | N-2 🔒 *"route 0.67, pace 0.60 — needs 0.80"* · ⭐ **N-1** *"pace 0.60, your weakest skill"* |
| 2 | 09:45 | N-1 | 1.00 · 0.90 | GO | 0.769 | 0.690 | 0.729 nearly | N-2 🔒 *"route 0.77, pace 0.69 — needs 0.80"* · ⭐ **N-1** *"pace 0.69, your weakest"* (a training GO proves nothing, §5.3) |
| 3 | 10:10 | N-1 | 1.00 · 1.00 | GO | 0.838 | 0.783 | 0.811 ready | N-2 🔒 *"pace 0.78 — needs 0.80"* (route is ready; EVERY named skill must be) · ⭐ **N-1** *"pace 0.78"* |
| 4 | 10:35 | N-1 | 1.00 · 1.00 | GO | 0.887 | 0.848 | 0.867 ready | ✅ **N-2 UNLOCKED** (route 0.89, pace 0.85 ≥ 0.80) · ⭐ 1. **N-2** *"Rehearsal — you are ready (0.87)"* (`rehearsalWhen: ready`, so it comes first) · 2. N-1 *"pace 0.85, your weakest"* (`maxSuggestions: 2`) |
| 5 | 14:00 | **N-2** (rehearsal) | 1.00 · 0.55 | **NO-GO** (time limit) | 0.921 | 0.759 | 0.840 ready | N-2 ⏳ **gated** *"opens day 2 at 14:00 · 2 more training runs"* AND 🔒 *"pace 0.76 — needs 0.80"* (the NO-GO's slow pace counts too) · ⭐ **N-1** *"pace 0.76, your weakest"* |
| 6 | 16:00 | N-1 | 1.00 · 1.00 | GO | 0.945 | 0.831 | 0.888 ready | N-2 ⏳ *"opens day 2 at 14:00 · 1 more training run"* (unlock met again: pace 0.83) · ⭐ **N-1** *"pace 0.83"* |
| 7 | day 2 08:00 | N-1 | 1.00 · 1.00 | GO | 0.961 | 0.882 | 0.921 ready | N-2 ⏳ *"opens at 14:00"* (re-training done; the cool-down still runs) · ⭐ **N-1** *"pace 0.88"* |
| — | day 2 14:05 | (opens the station) | | | 0.958 | 0.880 | 0.919 | (6 h since #7: × 0.997) ✅ **N-2 open** · ⭐ 1. **N-2** *"Rehearsal — you are ready (0.92)"* · 2. N-1 |
| 8 | 14:20 | **N-2** | 1.00 · 0.95 | **GO** | 0.973 | 0.902 | 0.938 | ⭐ **LEVEL 1 HELD** (a rehearsal GO, §5.3) ⇒ part 2 unlocks (`levelHeld`) · **N-3 open** · N-4 🔒 *"needs route, pace and discipline ready — discipline not yet trained"* · ⭐ **N-3** *"trains discipline — not yet trained"* (an untrained skill counts as 0, the weakest) |

### 14.3 The same history under the other settings

| setting | what changes | at which row |
|---|---|---|
| `"guided": true` | the station shows ONE button, *Train next*, starting only the first recommendation: after #4 he MUST take the rehearsal N-2; after #5 he must re-train on N-1 | every row: only the ⭐1 is startable |
| `"policy": "in-order"` | the first unlocked step not yet passed, in plan order. N-1 is passed at #2, and N-2 is still locked, so the fallback is the LAST passed training step of the open part (*"practise N-1 until N-2 opens"*); after #4: N-2 | rows 2–7: N-1 by fallback, not by weakest skill; the reasons say *"next in the course"* |
| `"rehearsalWhen": "nearly"` | the rehearsal is suggested first once it is UNLOCKED and the area is ≥ 0.6. ⚠ The step's own unlock still needs every skill ready, so nothing changes in this plan | — (it matters only for a step unlocked by `released` or a weaker rule) |
| an instructor's `release` of N-2 at #2 | N-2 opens at once (`anyOf … released`); the recommender suggests it only when `rehearsalWhen` allows (area 0.73 = nearly, not ready ⇒ not first); under `guided` it is not offered until the recommender picks it | #2 |
| `areas.json` `retrainingRuns: 0` | after #5 only the 24 h cool-down gates N-2 | #5–#7 |

| what the example exposed | lean |
|---|---|
| ⚠ **a NO-GO rehearsal's indicators also move the proficiency** (#5: pace fell to 0.76, re-locking N-2's unlock rule) — is that intended? | ⭐ yes: a rehearsal is a real measurement of the skill; it is counted like any attempt (§5.6) |
| ⚠ `in-order` needs a FALLBACK when the next step is locked | ⭐ the last passed training step of the open part, with the reason *"practise N-1 until N-2 opens"* (as in the row above) |
| ⚠ the time a gate opens must be shown in the STATION's local time while stored in UTC | ⭐ the service returns UTC; the station formats it in local time, culture-invariant (R-4221) |

## 15. A plan step runs a SCENARIO or an EPISODE — one plan, two kinds of run *(🔒 user, `2026-11-29`)*

> *"For the first tests, the scenario should be used, not episodes, but I would like to already think about how the training plan can work with episodes as well
> as with scenarios, because the training plan is generic and should serve different training types. So for marksmanship it can run episodes for simple paper
> target shooting, or it can run engagement scenarios, and maybe those could be also combined in the plan … How can we reference either episode or the full
> scenario from the training plan? And what it means for picking those by the trainee and loading those in the self-training mechanism."*

⭐ Builds on marksmanship §13 (a course run IS an episode: T-113–T-119) and §10 here (the trainee spawned, the verdict as an evaluation root).

```mermaid
classDiagram
  direction LR
  class PlanStep { Id · Run · Unlock }
  class Run { <<one of>> }
  class ScenarioRun { Scenario «a scenario path» }
  class EpisodeRun { Course «a course macro path» · Host «a host scenario path» · Args }
  class ScenarioFile { header.training — scope scenario: area, level, kind, role, start, evaluation, time limit }
  class HostScenario { header.training.host — role, lanes, the hosted areas; NO verdict of its own }
  class CourseMacro { header.training — scope episode: area, level, kind, root, indicators, time limit, loadout }
  PlanStep --> Run
  ScenarioRun ..|> Run
  EpisodeRun ..|> Run
  ScenarioRun --> ScenarioFile
  EpisodeRun --> CourseMacro
  EpisodeRun --> HostScenario
```

*What the picture shows that prose hid: a step names WHAT it runs, and the training block always lives in the runnable's OWN file: a scenario's header, or a
course macro's header. So area, level, kind and indicators come from one place either way, and a plan freely mixes both kinds. The host scenario has no verdict:
it is the place (terrain, lanes, the trainee start) where courses are run.*

### 15.1 The plan — both kinds, mixed

```jsonc
{ "schemaVersion": 1, "id": "mk-rifle", "version": 1, "name": "Rifle marksmanship",
  "recommend": { "policy": "in-order", "rehearsalWhen": "ready", "maxSuggestions": 2 },
  "parts": [
    { "id": "p1", "name": "Level 1 — Basic", "unlock": { "always": true }, "steps": [
        { "id": "M-1", "run": { "episode": "courses/grouping-25",  "host": "ranges/flat-range" } },
        { "id": "M-2", "run": { "episode": "courses/kd-100",       "host": "ranges/flat-range" }, "unlock": { "stepPassed": "M-1" } },
        { "id": "M-3", "run": { "episode": "courses/group-check",  "host": "ranges/flat-range" },
          "unlock": { "proficiency": { "skillsOf": "M-2", "atLeast": "ready" } } } ] },
    { "id": "p4", "name": "Level 4 — Expert", "unlock": { "levelHeld": { "area": "marksmanship", "level": 3 } }, "steps": [
        { "id": "M-10", "run": { "scenario": "training/marksmanship/compound-clearance" } },          // an ENGAGEMENT scenario
        { "id": "M-11", "run": { "scenario": "rehearsal/marksmanship/combat-check" },
          "unlock": { "proficiency": { "skillsOf": "M-10", "atLeast": "ready" } } } ] } ] }
// a step may also give args to its course:  "run": { "episode": "courses/field-fire", "host": "ranges/flat-range", "args": { "upSeconds": [5, 10] } }
// ⭐ the old  "scenario": "…"  on a step (§4.2) is read as  "run": { "scenario": "…" }
```

### 15.2 Where the training block lives

| run | its training block | what it holds |
|---|---|---|
| scenario | the scenario's header (§10) | `scope: "scenario"`, area, level, kind, version, `role`, `start`, `evaluation` (the per-trainee root), `timeLimitSeconds`, debrief |
| episode | the COURSE MACRO's header | `scope: "episode"`, area, level, kind, version, `root` + `indicators` (the course's own objectives, marksmanship T-114), `timeLimitSeconds`, `loadout`, debrief |
| — the host | the HOST scenario's header | `"host": { "role": "Trainee", "lanes": ["@Lane1", …, "@Lane8"], "hosts": ["marksmanship"] }` — the place, never a verdict |

⭐ The service's catalogue (G-2) reads BOTH `scenarios/**/scenario.json` and `macros/courses/**` headers. A plan step whose run names a file without a training
block of the matching scope is a load-time error the web app shows.

### 15.3 Picking — the trainee sees no difference

⭐ The offer (T3) lists steps the same way whatever they run: the title, kind (training / rehearsal), level, the state and the reason come from the run's
training block. The briefing (T4) shows the course or the scenario the same way, plus **where it runs** (*"Lane 3, flat range"* or *"Compound, test-town"*).
Unlocks, the rehearsal gate and the recommender (§4.2, §5) never look at the kind of run.

### 15.4 Loading — the flow's two paths

```mermaid
stateDiagram-v2
  [*] --> Choosing
  Choosing --> Briefing
  Briefing --> LoadScenario : a SCENARIO run
  Briefing --> HostCheck : an EPISODE run
  HostCheck --> LoadHost : another world is loaded (or none)
  HostCheck --> OnLane : the host is already Live here, the trainee on his lane
  LoadHost --> OnLane : host Live · trainee spawned at his lane · possessed
  LoadScenario --> Running : Live · trainee spawned at the start · possessed (the binder starts the attempt)
  OnLane --> Running : StartAttempt → StartEpisode(course at the lane, trainee, attemptId)
  Running --> Debriefing : scenario: ExerciseResult Ended  ·  episode: EpisodeResult Ended
  Debriefing --> Saving
  Saving --> Unloading : the next step is a SCENARIO, another HOST, or Back
  Saving --> StopEpisode : the next step is an EPISODE on the same host (Repeat · Next)
  StopEpisode --> OnLane : the course's entities removed by tag, the trainee reset at the lane
  Unloading --> Choosing
```

*What the picture shows that prose hid: a scenario run always loads and unloads a world. An episode run loads its HOST only when it is not already there, and
then runs course after course on the same lane, with the trainee staying in the world between them. The flow decides which path from the step's run, and a
mixed plan costs one world load each time it switches between the two.*

| # | decision | why |
|---|---|---|
| P-1 | ⭐⭐⭐ **a plan step names a RUN: `{scenario}` or `{episode, host, args?}`**; the training block lives in the run's own file (the scenario's header, or the course macro's header), with `scope` saying which | 🔒 user (*"how can we reference either episode or the full scenario from the training plan?"*); one source per fact |
| P-2 | ⭐⭐ **a HOST scenario** is a scenario whose training block says `host` (role, lanes, the areas it hosts) and has NO verdict; several plans and courses share one host (the flat range) | the place is authored once |
| P-3 | ⭐⭐ **the station flow has two load paths** (the diagram): a scenario run loads and unloads its world per attempt; an episode run reuses a Live host and runs StopEpisode + StartEpisode between attempts. The trainee is spawned once per host load and reset at his lane (position, stance, the course's `loadout`) before each course | the cost of a world load is paid only when it must be |
| P-4 | ⭐⭐ **an episode ENDS by its own result**: the course's `timeLimitSeconds`, its schedule completed, its root final, or an `EndEpisode` verb in the course, written as an **`EpisodeResult`** (the episode's `ExerciseResult`: phase, reason, time) on the course's controller entity. The flow watches it like `ExerciseResult` | ⚠ a gap: episodes today stop only by command (`StopEpisode`); a course must end itself |
| P-5 | ⛔ **SUPERSEDED by stations §6 E-14 / E-17** (an attempt is one participation; it names the episode) — ⭐ **the episode id IS the attempt id** (one attempt = one episode, T-117) | no second id to map |
| P-6 | ⭐ `StartAttempt` names the run: `RunStamp {kind: scenario \| episode, path, host?, trainingVersion, contentHash}` (replacing `ScenarioStamp`, §12); for an episode the attempt starts when the flow starts the episode (the trainee is already possessed) | §12 A-1's shapes, generalised |
| P-7 | ⭐ **the lane**: a station's config names its lane on the host (marksmanship Q-39); in a group session on one host each trainee gets his own lane | one lane per trainee at a time |
| P-8 | ⭐ **slice 1 builds only the SCENARIO path** (navigation); the plan format, the `RunStamp`, the catalogue and the flow's state machine carry the episode shape from the start, so marksmanship adds the episode path without changing a file format | 🔒 user (*"for the first tests, the scenario should be used, not episodes"*) |

| what this exposed | lean |
|---|---|
| ⚠ **DAR in an episode attempt** replays the whole host world, the earlier courses included | ⭐ the replay starts at the episode's start time; in one lane per cluster nothing else is running, so it is clean |
| ⚠ **the trainee's state between courses** (ammunition spent, fatigue, a wound) | ⭐ reset at each StartEpisode from the course's `loadout` and the lane's start; nothing carries over |
| ⚠ **switching between a scenario step and an episode step mid-session** | ⭐ allowed; the flow unloads and loads, and the briefing says *"loading the range…"* |

## 16. The episode's FINAL evaluation — the exercise's closing machinery, SCOPED to the episode *(🔒 user, `2026-11-29`)*

> *"Where and how and when will the episode evaluation run? I mean the final evaluation, like in the scenario we have exercise end event, and on that the
> scenario is evaluated. Do we plan something like that for the episodes as well? I guess we need to. And can we reuse the machinery for evaluation? Just scope
> it to the episode?"*

**INVENTORY (§16):**
- `ExerciseResult.cs:11` (`ExercisePhase` = Running · Closing · Ended), `:47-53` (`PhaseOf(world)`: the ONE global phase, from the World Environment's result).
- `ScenarioVerbs.cs:185-230` (`EndExercise`: Closing, wait for the stragglers, then the outcomes, Ended and `ExerciseEndedEvent`; `CloseTimeoutSeconds = 2.0`).
- `ObjectiveHost.cs:97-99` (every objective, at its next tick once the phase is not Running, takes its kind's close rule ONCE) and `:150-156` (`CloseComposite`: a composite closes when every child has).
- `ObjectiveRules.cs:220-245` (`OnClose`: Active ⇒ Failed *"not achieved by the end"*; a judged-at-end constraint ⇒ Achieved *"within limits"*; Pending ⇒ Skipped; a measure freezes; `Closed = 1`).
- grep `PhaseOf(world)` found 8 more readers: `RuleCadence`, `TriggerBehavior`, `BountyBehavior`, `BestBehavior`, `MemberEvaluationBehavior` …
- Coverage could not be checked.

| the plan rests on | code — how it IS | design |
|---|---|---|
| the scenario's final evaluation is a CLOSING protocol: `EndExercise` sets Closing; each objective closes ITSELF on its next tick by its kind's rule; composites close after all their children; `EndExercise` waits for the stragglers, then writes the outcomes, Ended and `ExerciseEndedEvent` | ✅ the files above | ✅ Scenario Rules §00.9 SR-116 / SR-117 / SR-122 |
| everything in it is generic EXCEPT ONE lookup: the phase every objective reads is the global `ExerciseResult.PhaseOf(world)` | ✅ `ExerciseResult.cs:47` + its readers | — |
| an episode's entities carry `EpisodeTag` (the course's objectives too, once the expander inherits it, marksmanship T-116) | ✅ the tag; ⛔ inheritance not yet built | mgmt-1 §10.1 |
| the episode as an evaluation scope is designed, not built | — | Scenario Rules :1079 |

```mermaid
sequenceDiagram
  participant C as the course's trigger (or the flow / the instructor)
  participant E as EndEpisode (the verb — EndExercise's code, scoped)
  participant R as EpisodeResult (on the course's instance entity)
  participant O as the episode's objectives (EpisodeTag = this episode)
  participant F as the station flow
  C->>E: the schedule is done · the time limit · the root is final · Stop
  E->>R: Phase = Closing (serially, RuleAfterPhase — another entity)
  O->>O: next tick: PhaseOf(world, self) = this episode's Closing ⇒ each takes its close rule once
  O->>O: composites close after their children — the ROOT last
  E->>E: wait for this episode's stragglers (≤ 2 s)
  E->>R: Outcome = the root's state · RootScore · Phase = Ended · EndedAt
  E-->>F: EpisodeEndedEvent {episodeId}
  F->>O: the debrief reads the CLOSED statuses (they stay until StopEpisode)
  F->>F: Saving … then StopEpisode removes the course by its tag
```

*What the picture shows that prose hid: an episode ends by CLOSING (its objectives judge themselves, the same way as at the exercise's end) and only later is
it REMOVED. Ending and removing are two steps, so the debrief reads the final verdict before the course disappears. The only new thing on the objectives' side
is which phase they read.*

| # | decision | why |
|---|---|---|
| V-1 | ⭐⭐⭐ **ONE routine: `ExerciseResult.PhaseOf(world, self)`** — an entity with an `EpisodeTag` gets the LATER of its episode's phase and the exercise's phase; any other entity gets the exercise's. Every reader that asks "is it closing?" (`ObjectiveHost.Enter`, `CloseComposite`, `TriggerBehavior`, `BountyBehavior`, `BestBehavior`, `MemberEvaluationBehavior`) calls it with `self`. ⭐ Nothing else in the closing rules changes | 🔒 user (*"can we reuse the machinery … just scope it to the episode?"*); the one global coupling (claim row 2) |
| V-2 | ⭐⭐⭐ **`EpisodeResult`** (unmanaged, recorded) on the episode's instance entity (the course macro's instance, which carries the tag): `EpisodeId`, `Phase` (the SAME `ExercisePhase`), `EndedAt`, `Reason`, `Outcome` (the root's final state ⇒ Go / NoGo), `RootScore` | the episode's `ExerciseResult`; the flow watches it (§15 P-4) |
| V-3 | ⚠ **REVISED by §18 TDR-3 / TDR-4** (the verdict is each trainee's member root; the close is per instance) — ⭐⭐⭐ **`EndEpisode`, a verb sharing `EndExercise`'s code path**, parameterised by its SCOPE: Closing on the episode's result (serially, as CE-3448 does for the World Environment), the stragglers counted among THIS episode's objectives only, then the outcome from the course's root (`training.root`), Ended, and `EpisodeEndedEvent {episodeId}`. ⛔ Not a copy of `EndExercise`: one implementation, two scopes | ruling 9 |
| V-4 | ⭐⭐ **WHEN an episode ends**: ① its own trigger calls `EndEpisode` (the course's schedule done, or its root final: authored in the course, like a scenario's end rule); ② its `timeLimitSeconds` (a deadline the course's controller enforces); ③ the flow or the instructor (a give-up or a forced stop, reason recorded, the flow tags it Aborted); ④ **the exercise itself ending** closes every running episode too (V-1's "the later of the two phases") | every way a course can stop is a CLOSE first |
| V-5 | ⭐⭐ **ending ≠ removing**: `EndEpisode` only closes and judges; the course's entities stay, frozen and readable, until the flow calls `StopEpisode` after the debrief is saved. A `StopEpisode` on an episode that is still Running first runs `EndEpisode` (reason "stopped"), so a removal never loses a verdict | the debrief reads the closed statuses (T-36) |
| V-6 | ⭐ **where it runs**: on the node that owns the episode's objectives (their brain owner), like `EndExercise`; the result replicates to the station like `ExerciseResult`. In the one-node lane of slice 1 that is the same process | the existing ownership |
| V-7 | ⭐ **0 B per tick**: `PhaseOf(world, self)` resolves an episode's result through a small index (episode id → its instance entity) rebuilt in the serial pre-pass when an episode starts or stops; the global phase stays a single cached read per tick | the hot-path rule (every objective asks every tick) |

| what this exposed | lean |
|---|---|
| ⚠ `PhaseOf(world)` today runs a query per call | ⭐ V-7's index serves both scopes; the global one becomes a cached value (a small win for every scenario too) |
| ⚠ `RuleCadence` (the rules' scheduler) reads the GLOBAL phase to speed up closing | ⭐ it also learns of a closing EPISODE through the same index, so an ending course closes in the next tick, not on its cadence |
| ⚠ a scenario-scoped attempt (navigation) and an episode attempt read their verdict differently | ⭐ the flow reads the verdict from the attempt's scope: `ExerciseResult` + the member root, or `EpisodeResult` (which already holds the root's outcome) |

## 17. The stored attempt distinguishes a SCENARIO run from an EPISODE run *(🔒 user, `2026-11-29`)*

> *"The data structures that are used by the training management system for storing the results, do they count with that now we differentiate between the
> episodes and scenarios? They both keep some results. They are pretty similar, but they are not exactly the same."*

⚠ **They did not.** §4.5's attempt and §12's `AttemptDraft` still had the scenario-only shape (`"scenario": {path, trainingVersion, contentHash}`). §15 P-6
introduced `RunStamp` without carrying it into the stored record or into the keys the statistics group by. This section is the fix, and it SUPERSEDES §4.5's
`scenario` field and §12's `ScenarioStamp` / `AttemptDraft` shape.

| | SCENARIO run | EPISODE run | so the record needs |
|---|---|---|---|
| what was run | a scenario file | a course macro + its ARGS, on a HOST scenario, at a LANE | a `run` union; the args and the host stored |
| what decides the difficulty | the scenario file | the course + its args (an `upSeconds` of 5 is not 10); the host's terrain and light too | a content hash of the course + the args, and the host's hash beside it |
| the verdict comes from | his `MemberEvaluation` member root, at `ExerciseResult` Ended | the course's root, at `EpisodeResult` Ended | `verdictSource` |
| the end reason | `ExerciseResult.Reason` | `EpisodeResult.Reason` | the same field, from the right result |
| the times | the run's start to its end | the episode's start to its end inside a host world running longer | `sim` start and end (the DAR seek window), not only a duration |
| the recording | the whole run (optional, per area) | the host's recording + the episode's time window, and the episode's OWN recording (`EpisodeRecorderModule`) | `recording` as a union too |
| shared with others | a group scenario: several trainees, one run ⇒ several attempts | one trainee per episode | a `runId` grouping the attempts of ONE run |
| where | the station | the station AND the lane | `lane` |
| the statistics group by | the scenario | the course + its args variant (NOT the host) | a derived `runKey` |

### 17.1 The attempt, both shapes

```jsonc
// attempts/<trainee>/<yyyy>/<id>.json — a SCENARIO attempt
{ "schemaVersion": 2, "id": "a1b2…", "trainee": "7f3c…", "unit": "2coy", "session": "s-…", "station": "lane-3-pc",
  "plan": { "id": "nav-basic", "version": 2, "step": "N-2" },
  "run": { "kind": "scenario", "runId": "r-9d2e…",
           "scenario": { "path": "rehearsal/navigation/nav-n2-three-checkpoints", "trainingVersion": 3, "contentHash": "sha256:…" } },
  "runKey": "scenario:rehearsal/navigation/nav-n2-three-checkpoints",
  "area": "navigation", "level": 1, "kind": "rehearsal",
  "startedUtc": "…", "endedUtc": "…", "sim": { "start": 0.0, "end": 448.6 },
  "verdictSource": "memberRoot", "outcome": "NoGo", "endReason": "time limit", "rootScore": 0.62,
  "indicators": [ … as §4.5 … ], "summary": null,
  "recording": null }

// the same file — an EPISODE attempt (a marksmanship course)
{ "schemaVersion": 2, "id": "c7e1…", "trainee": "7f3c…", "unit": "2coy", "session": "s-…", "station": "lane-3-pc",
  "plan": { "id": "mk-rifle", "version": 1, "step": "M-2" },
  "run": { "kind": "episode", "runId": "c7e1…",                                    // one trainee per episode: runId = the attempt id
           "course": { "path": "courses/field-fire", "trainingVersion": 2, "contentHash": "sha256:…" },
           "args": { "upSeconds": [5, 10] }, "argsHash": "sha256:…",
           "host": { "path": "ranges/flat-range", "contentHash": "sha256:…" },
           "lane": "@Lane3", "episodeId": "c7e1…" },                               // the episode id IS the attempt id (§15 P-5)
  "runKey": "episode:courses/field-fire#sha256:…(args)",
  "area": "marksmanship", "level": 2, "kind": "training",
  "startedUtc": "…", "endedUtc": "…", "sim": { "start": 1312.4, "end": 1460.9 },  // inside the host world's clock
  "verdictSource": "episodeRoot", "outcome": "Go", "endReason": "course complete", "rootScore": 0.74,
  "indicators": [ … ], "summary": { "byRange": { … }, "groupMm": { … } },          // the marksmanship controller's Summary() (T-54)
  "recording": { "kind": "episode", "file": "episodes/c7e1…_node1.fdp", "hostRun": "r-…", "window": [1312.4, 1460.9] } }
```

### 17.2 The contract shapes, revised (§12)

```csharp
public abstract record RunStamp(string RunId);                                   // ⭐ the union
public sealed record ScenarioRunStamp(string RunId, ContentRef Scenario) : RunStamp(RunId);
public sealed record EpisodeRunStamp(string RunId, ContentRef Course, JsonElement? Args, string ArgsHash,
                                     ContentRef Host, string Lane, Guid EpisodeId,
                                     int? Variant = null, Guid? DrawSeed = null) : RunStamp(RunId);   // ⭐ CE-2515 B — the random DRAW this run RAN (variant; seed = the salt every Pick / $between drew from; −1 = the host's own); null on a record from before ⇒ "Repeat — same" refuses. Owner: DESIGN_Drone_Operator_Training.md §9.9
public sealed record ContentRef(string Path, int TrainingVersion, string ContentHash);

public enum VerdictSource { MemberRoot, EpisodeRoot }

public sealed record AttemptDraft(AttemptId Id, RunStamp Run, VerdictSource VerdictSource, Outcome Outcome, string EndReason,
                                  DateTime StartedUtc, DateTime EndedUtc, double SimStart, double SimEnd,
                                  IndicatorValue[] Indicators, JsonElement? Summary, RecordingRef? Recording);
public abstract record RecordingRef;
public sealed record RunRecordingRef(string File) : RecordingRef;
public sealed record EpisodeRecordingRef(string File, string HostRun, double WindowStart, double WindowEnd) : RecordingRef;

// StartAttemptAsync(SessionToken s, StepRef step, RunStamp run, …)  — the scenario / episode union in, the attempt id out
```

| # | decision | why |
|---|---|---|
| S-1 | ⭐⭐⭐ **the attempt carries a `run` UNION** (`scenario` \| `episode`): the episode side stores the COURSE, its ARGS (+ their hash), the HOST (+ its hash), the LANE and the episode id; everything else (outcome, indicators, summary, times) is the same for both | 🔒 user (*"pretty similar, but not exactly the same"*); one record, no second attempt type |
| S-2 | ⭐⭐ **`runKey`**, derived and stored: what the statistics group by — `scenario:<path>`, or `episode:<course>#<argsHash>` (the args are part of the difficulty; the host is NOT, it is the place). The web app's scenario page (W4) becomes a RUN page over `runKey` | a course at 5 s exposures is a different exercise from 10 s |
| S-3 | ⛔ **SUPERSEDED by §18 TDR-1** — ⭐⭐ **`runId`** groups the attempts of ONE run: a group scenario's trainees share it; an episode's runId is its own attempt id | group statistics and "who was in that run with me" |
| S-4 | ⭐ **`verdictSource`** (`memberRoot` \| `episodeRoot`) and **`sim {start, end}`** in the host's clock, so a DAR seek knows where the episode lies inside a longer host run | the two verdict paths (§16) and the replay window |
| S-5 | ⭐ **`recording` is a union**: a scenario run's file, or an episode's own file + the host run's file + the window | both recordings exist (§15, `EpisodeRecorderModule`) |
| S-6 | ⭐ `schemaVersion` 2 for attempts; a version-1 file (scenario-only) reads as `run.kind = scenario` with `runKey` derived on read | no migration of history |
| S-7 | ⭐ proficiency (§5.2), levels (§5.3), the gate (§5.4) and the recommender (§5.5) read only the COMMON fields: they never look at the kind of run | 🔒 the plan is generic (§15) |

## 18. The second independent review — EPISODES, ids and evaluation, folded in *(🔒 user, `2026-11-29`)*

> *"'Joining a course late' — trainee to be evaluated as usual, just there will be no data from the time when he was not present · Check-out despawns the
> man for training — yes · … yes fold the fixes in"*

⭐ This section answers the episode reviewer (5 blocking, 9 important). The stations findings are `DESIGN_Training_Stations_And_Equipment.md` §19.
⭐ **It WINS** over §15–§17 where they differ (STATUS known-rot). ⭐ **The ids in this document are prefixed** from here on (M2): `TDR-` for this file's
decisions. The older bare ids (S-, P-, V-, G-) keep their names and are cited by this document's name when quoted elsewhere.

Verified before folding:
- `MacroInsertion.cs:41-47` puts `SimTransform · EntityInfo · EntityGuid · MacroInstance` on an inserted instance, and NO `EpisodeTag`.
- `EpisodeHandlerPayload(EpisodeId, ScenarioId, IsStart)` carries nothing else.
- `MemberEvaluationBehavior.cs:196-202` hard-codes the member's args to `{subject, parent}`, at the member's position with heading 0.

### 18.1 The ids, one table — ⛔ SUPERSEDES S-3, §17.1's id rows, P-3 / P-6 where they differ

| id | minted by | means | scenario run | episode run |
|---|---|---|---|---|
| `runId` | ⭐ the RUN's own id | one run of one content | ⭐ `scn-<scenario load id>` (the node's load counter, already in the world's `ScenarioSession`) | ⭐ `epi-<EpisodeId>` (the episode IS the run) |
| `attemptId` | ⭐⭐ **the STATION** (`att-<stationId>-<seq>`, the same counter the spool uses) | ONE trainee's participation in one run | one per trainee | one per trainee |
| `runKey` | the service | the run + the host's ROLE (M3: `<runId>@<role>` — the editor and a cluster node of the same run never share one) | ✓ | ✓ |
| `checkIn` | the service | one trainee at one station | ✓ | ✓ |

*(TDR-1 = B3 + I3 + M3: one id per fact; an attempt is never the episode.)*

### 18.2 Decisions

| # | finding | decision |
|---|---|---|
| TDR-1 | B3 / I3 / M3 ids | the table above. `RunStamp` gains `runId` for BOTH kinds (a scenario's from the load counter) |
| TDR-2 | B1 the inserted instance has no EpisodeTag | ⭐⭐⭐ **`MacroInsertion` copies the inserter's `EpisodeTag`** onto the instance and every entity it creates (in their creation components, final value), so the episode recorder's filter and `PhaseOf` see them. A rail: an episode's macro inserts an instance and its entities carry the episode id |
| TDR-3 | B2 one verdict for many trainees | ⭐⭐⭐ **every attempt's verdict is HIS `MemberEvaluation` member root** (a scenario's and an episode's alike); `EpisodeResult.Outcome` is the COURSE's outcome only (all ran / aborted / timed out) and is stored on the run, never as anyone's verdict. ⛔ REVISES V-3 |
| TDR-4 | B4 one close per world | ⭐⭐ the close is PER INSTANCE: the evaluation macro instance carries **`EvaluationClose {state, reason, atSimTime}`** (unmanaged, recorded); `RuleRequest.Close` targets an instance; `PhaseOf(world, self)` resolves the instance through `MacroInstance` + `EpisodeTag`. ⭐ The exercise close (`EndExercise`) closes EVERY open instance, then the world (I5) |
| TDR-5 | B5 the payload carries only the id | ⭐⭐ `EpisodeHandlerPayload` APPENDS `MacroPath`, `SiteGuid`, `ArgsJson`; Stop becomes two steps: **close** (evaluation verdicts, `EpisodeResult`, the attempts reported) then **despawn** (the instance and its entities, unless `keep`) |
| TDR-6 | I1 args hard-coded | ⭐⭐ `MemberEvaluation` gains `args` (merged over `{subject, parent}`) and `at: self` (the member's own position and heading, not the parent's) |
| TDR-7 | I2 subject modes | ⭐ two subject-free modes: `trainees` (every `TraineeOf` in the episode EXCEPT those placed by a site, which `site` names) and `site` (every trainee whose `TraineeOf.site` is the episode's site) |
| TDR-8 | I4 replication | ⭐⭐ the table below: who writes, who replicates |
| TDR-9 | I5 scoped close | `Outcomes`, `Stragglers` and the debrief read the INSTANCE they are asked about; the exercise close reports each open instance's attempts as Aborted "exercise ended" |
| TDR-10 | I6 + 🔒 user: late join | ⭐⭐⭐ **a trainee who joins a running course is evaluated as usual — there is simply no data for the time he was not there.** His attempt records `joinedAtSimTime`; indicators measured over the run use only his samples (a time-in-zone over HIS window, a hit ratio over HIS shots); a step that ended before he joined is `NotObserved`, which counts as neither pass nor fail and is SHOWN as such in the debrief |
| TDR-11 | I7 death / respawn | ⭐⭐ his man's death closes HIS attempt as the course says (`onDeath: fail` default; `continue` keeps it open for a respawn on the same check-in); a re-check-in is a NEW attempt; a respawn never moves his `TraineeOf` to another man silently — the server stamps the new man · ⭐ as built (CE-3898): each course closes only its OWN instance of him (the `parent` arg), so two courses on one man each follow their own `onDeath` (§45 AS BUILT) |
| TDR-12 | I8 DAR / restore | ⭐ the trainee index is DERIVED from `TraineeOf` (recorded) and rebuilt on restore or seek; the binder is idempotent (`StartAttempt` with a known `attemptId` answers the existing one) |
| TDR-13 | I9 parallel rule | ⭐ the evaluation reads `TraineeOf`, `EpisodeTag`, `EvaluationClose` as DECLARED reads (stable in its phase); a trainee reset (respawn, repositioning) goes through a command, never a direct write |
| TDR-14 | M5 Stragglers | the straggler list is a pre-sized per-instance buffer (grown, never shrunk) — no per-tick allocation |
| TDR-15 | M4 testing | the training grammar (D-2) gains `do: {"training": {"checkIn": …}}`, `{"episode": {"start" \| "stop": …}}`, and a two-station scenario (`tr-group-two-stations`) with expect rows on each attempt's verdict and on `NotObserved` for the late joiner (`tr-late-join`) |

### 18.3 Who writes and who replicates (TDR-8)

| component | written by | when | recorded | replicated — ⚠ AS BUILT `2026-12-02` |
|---|---|---|---|---|
| `TraineeOf {traineeKey, checkIn, site, runId}` | ⭐ the deploy server (stations TST-4) | at the man's creation | ✓ | ⛔ designed ✓, **NOT BUILT** — no translator or descriptor |
| `EpisodeTag` | the episode start; `MacroInsertion` copies it (TDR-2) | creation | ✓ | ⛔ designed ✓, **NOT BUILT** |
| `EvaluationClose` | the instance's owner (the episode's node) | at close | ✓ | ⛔ brain-local by design (`EvaluationClose.cs:12-13`) — the ✓ was wrong |
| `EpisodeResult` | the same | at close | ✓ | ⛔ not built |
| `CabinOf {cabin}` | the deploy server | at the vehicle's creation | ✓ | ⛔ not built |
| `AimedShot` (closed records), `EngagementFigure` (rows) | the Muscle's `AimedShotSystem` / `EngagementFigureSystem` | at close / on change | ✓ | ⭐ built `2026-12-03` (CE-3519): keyed state topics `dtAimedShotRecord` 251, `dtEngagementFigureRow` 252, copies built on the brain by key ([marksmanship §25](DESIGN_Marksmanship_Training.md)) |
| `TargetMechanism` | the Muscle's `TargetMechanismSystem` | on change | ✓ | ⭐ built `2026-12-03` (CE-11088): per-entity descriptor `dtTargetMechanism` 250 (muscle → brain, the running state) + `dtTargetSchedule` 253 (brain → muscle once, the authored schedule — marksmanship §25 BR-6′) |

⚠ **AS BUILT (ui's sweep, `2026-12-02`; re-checked by grep over `*Translator*` / `*Descriptor*`: none):** nothing in this table is on the wire. It does not matter while the station
flow, the evaluation and the debrief run on the node that loaded the scenario (slice 1; ui's CE-4812 retargets to T-29's all-in-one trainee node). ⭐ The first
feature that runs one of them on ANOTHER node must build the translators it needs — with `AimedShot`, tracked as [CE-3519](../../blueprints/Blueprint_Issues_Tracker.md).
Also read by the station flow and not replicated: `DeployRole`, `SpawnArea` (`AttributeVocabulary.cs:82-86`), `DeviceInputBinding`.

## 19. The STORE — `ITrainingStore` and its JSON folder, READY-TO-BUILD *(CE-4716; plan stage 1)*

⭐ The first build item of the training plan (`PLAN_Training_Build.md` CE-4716): the records of §4 / §17 and the ONE class that reads and writes the NAS
`training/` tree (§2, T-60, T-72). The rules (CE-4717, CE-4718) and the service (CE-4720) build on it.

**INVENTORY (§19):**
- grep `interface I\w*Store\b` over `Hrot/` + `FDP/` (0: no store seam to extend).
- grep `StaleWrite|VersionConflict|ExpectedVersion` (the mission-control ack's `VersionConflictCode`, a wire code, not a file store).
- grep `Rfc2898DeriveBytes|Pbkdf2` (0: no password hashing in the repo).
- `Hrot.AiEditor.Persistence/AtomicFileWriter.cs` (netstandard2.0, delete-then-move — not atomic; an AI-editor assembly the training core must not reference).
- §12's `Result<T>` / `Refusal` / `RefusalCode` (designed for the contracts assembly).
- the class diagram of the trainee design §15 (`ITrainingStore`, `JsonFolderTrainingStore`).
- graph: `search_graph .*Store.* Interface` (1 — `IReplayRestoreGated`, unrelated) · `search_graph .*(Store|Hasher|Credential|Atomic).* Class` (43: preference stores `BookmarkStore` / `FavoritesStore` / `RecentStore` — unversioned UI state; hashers of content ids, not secrets; ⭐ TWO atomic writers: `AtomicFileWriter` (AI-editor persistence) and `AtomicMultiFileWriter` (`Hrot.Editor.AiShared`) — ST-6, CE-4756).
- Coverage could not be checked.

| the design rests on | code — how it IS | design |
|---|---|---|
| nothing in the repo stores versioned JSON records or hashes a secret ⇒ the store is new | ✅ the three greps above (0) | ✅ trainee design §15 (`JsonFolderTrainingStore <<first>>`) |
| only the service writes the store ⇒ a version check under ONE in-process lock is the concurrency control | — | ✅ T-72 (*"Only the service writes the store, so a version check is a lock in one process"*) |
| the contracts assembly has no engine dependency | — | ✅ T-94 |
| the seed copies definitions and the dev roster into the tree at start, before the service opens it | — | ✅ T-59 (the one exception to "only the store touches the files"; it never touches attempts, events or a non-dev credential) |

```mermaid
classDiagram
  direction LR
  class TrainingJson { <<Contracts, static>> Options: camelCase · enums as camelCase strings · UTC ISO-8601 'Z' · invariant numbers · no BOM }
  class Result~T~ { <<Contracts — §12>> Value · Refusal · Ok }
  class RefusalCode { <<Contracts — §12>> + StaleWrite · NotFound · AlreadyExists · Deleted }
  class TraineeRecord { <<Contracts §4.3>> Key · MilitaryId · names · Unit · Plans[] · Active · Dev · Deleted: Utc + By, or none · Version }
  class InstructorRecord { <<Contracts §4.4>> Login · Name · Role · Units[] · Active · Dev · Version }
  class AreasRecord { <<Contracts §4.1>> Areas[]: levels · skills · params }
  class PlanRecord { <<Contracts §4.2>> Id · Version · Name · Parts[] → Steps[] · Unlock: JsonElement (parsed by CE-4717) }
  class AttemptRecord { <<Contracts §17.1, schemaVersion 2>> Id · Trainee · Unit · Session · Station · Plan · Run (scenario | episode) · RunKey · … · Indicators[] }
  class ProgressEventRecord { <<Contracts §4.6>> Id · Trainee · Utc · By · Kind · Payload: JsonElement }
  class ProgressCacheRecord { <<Contracts §4.7>> Trainee · ComputedUtc · BuiltFrom · Areas · Plans · Version }
  class ITrainingStore { <<Hrot.Training>> definitions: Areas · Plan(id) · Plans · PutPlan(plan, expectedVersion) ; people: Trainee(key) · Trainees(includeDeleted) · PutTrainee(r, expectedVersion) · MarkDeleted / Restore(key, by, expectedVersion) · Instructor(login) · PutInstructor ; secrets: SetSecret(subject, pin, expectedVersion) · VerifySecret(subject, pin) · Lockout(subject) · PutLockout ; records: AppendAttempt · Attempts(key) · AppendEvent · Events(key) ; cache: Progress(key) · PutProgress(r, expectedVersion) }
  class JsonFolderTrainingStore { <<Hrot.Training — the ONLY class that touches training/>> root · ITrainingClock · one lock · atomic write (temp + File.Move overwrite) }
  class SecretHasher { <<Hrot.Training, internal>> PBKDF2-SHA256 · 600 000 iterations · 16-byte salt per subject · FixedTimeEquals }
  class CredentialFile { <<Hrot.Training, INTERNAL — never public>> Subject · Algorithm · Iterations · Salt · Hash · FailedAttempts · LockedUntil · ChangedUtc · Version }
  class ITrainingClock { <<Hrot.Training>> UtcNow — injectable (CE-4718's rails, D-3's test clock) }
  JsonFolderTrainingStore ..|> ITrainingStore
  JsonFolderTrainingStore --> SecretHasher
  JsonFolderTrainingStore --> CredentialFile : reads / writes, never returns
  JsonFolderTrainingStore --> ITrainingClock
  JsonFolderTrainingStore ..> TrainingJson
  ITrainingStore ..> Result~T~ : every write
  ITrainingStore ..> TraineeRecord
  ITrainingStore ..> AttemptRecord
  ITrainingStore ..> PlanRecord
```

*What the picture shows that prose hid: the credential is the one shape that is NOT a contract — it lives inside the store's assembly and no public member
returns it, so "the PIN is never readable" is true by the type system (the API offers only `SetSecret` / `VerifySecret`), not by discipline. Every other
shape is an immutable record in the contracts assembly, so the station, the server and the web app read one definition (T-94).*

```mermaid
sequenceDiagram
  participant C as caller (the service, CE-4720)
  participant S as JsonFolderTrainingStore
  participant F as training/trainees/key.json
  C->>S: PutTrainee(record v4, expectedVersion 4)
  S->>S: lock
  S->>F: read the current file → version 4
  alt current == expected
    S->>F: write a temp beside it, then File.Move(overwrite) — the record with version 5
    S-->>C: Ok(5)
  else current ≠ expected (someone saved since you read)
    S-->>C: Refusal StaleWrite "Changed by another edit since you read it (now version 5)."
  end
  S->>S: unlock
```

*What the picture shows that prose hid: a stale write is refused BEFORE anything touches the file, and a successful write never leaves a half-written file
(temp then one move), so a crash mid-write keeps the old version readable.*

```mermaid
graph TD
  SEED[ContentSeed.SeedIntoNas — CE-4719<br/>copies definitions + the dev roster at start] -->|writes, before the service opens| TREE[(NAS training/)]
  SVC[TrainingService — CE-4720] --> ST[JsonFolderTrainingStore]
  ST -->|the only reader / writer at run time| TREE
  ED[the editor — embedded] --> SVC
  TSV[Hrot.TrainingServer] --> SVC
  RULES[rules engine — CE-4717 / CE-4718<br/>pure functions over records] -.reads records handed in by.-> SVC
```

*What the picture shows that prose hid: the store is never ticked — it is called on a person's action (log in, record, an instructor's form), so it is off
the hot path entirely; and the rules engine never touches it, it is given records. Nothing in a node's frame loop reaches the tree.*

| # | decision | why |
|---|---|---|
| ST-1 | ⭐⭐⭐ **three projects** under `Hrot/Subsystems/Training/`: `Hrot.Training.Contracts` (net8.0, BCL only — the records, `Result` / `Refusal`, `TrainingJson`), `Hrot.Training` (the store, later the rules and the service; references Contracts only), `Hrot.Training.Tests` | T-94; the service must run in `Hrot.TrainingServer` and inside the editor with no engine assembly |
| ST-2 | ⭐⭐⭐ **every MUTABLE file carries `version`; a write names the version it read** (0 = create): equal ⇒ written as version + 1; different ⇒ `StaleWrite`, nothing written. Mutable: trainee, instructor, credential, plan, progress cache. **Attempts and events are APPEND-ONLY**: `Append*` refuses an existing id (`AlreadyExists`); there is no update or delete for them | T-62, T-72; history stays true |
| ST-3 | ⭐⭐⭐ **the credential never leaves the store**: `CredentialFile` is internal; the API is `SetSecret(subject, pin, expectedVersion)` (PBKDF2-SHA256, 600 000 iterations, a fresh 16-byte salt, ⛔ a PIN shorter than 6 digits refused), `VerifySecret(subject, pin) → bool` (fixed-time compare) and the lockout state (`FailedAttempts`, `LockedUntil`) read / written as a small public record without the hash. Subjects are `trainee:<key>` / `instructor:<login>`; the file name is the subject's opaque key (T-72), under `private/credentials/` | T-60; true by construction, not by care |
| ST-4 | ⭐⭐ **deleted, not erased**: `MarkDeleted(key, by, expectedVersion)` sets `Deleted {Utc, By}` and appends a `deactivate` event; `Restore` clears it and appends one; `Trainees(includeDeleted: false)` hides them; his attempts, events and progress stay readable. ⛔ No erase (the service refuses a deleted trainee's log-in — CE-4720) | §10 G-14 |
| ST-5 | ⭐⭐ **ONE serializer** (`TrainingJson.Options`): camelCase, enums as camelCase strings, `DateTime` written as UTC ISO-8601 with `Z` (a non-UTC value is refused at write), numbers through the invariant culture, UTF-8 without BOM, indented. Every file carries `schemaVersion`; an attempt of `schemaVersion` 1 reads as a scenario run with `runKey` derived (§17 S-6) | R-4221; §17 S-6 |
| ST-6 | ⭐⭐ **one lock, atomic writes**: every public call holds one in-process lock; a write goes to `<file>.<guid>.tmp` in the same folder, then `File.Move(tmp, file, overwrite: true)`. ⛔ `AtomicFileWriter` is not reused: it lives in an AI-editor assembly (and deletes before it moves); CE-4756 files the duplicate (now three writers) | T-72; a crash keeps the old file |
| ST-7 | ⭐ **the store reads the tree, never caches across calls** (the definitions are small; the progress cache is the cache). Attempts are listed by walking `attempts/<key>/<yyyy>/` | the NAS is the truth; a second process (the seed at start) may have written |
| ST-8 | ⭐ **paths come from the record**, never from a caller string: `trainees/<Key>.json`, `attempts/<Trainee>/<yyyy of StartedUtc>/<Id>.json` — a key containing a path separator or `..` is refused | a trainee key must never escape the tree |

**The rails** (`Hrot.Training.Tests`, the data-and-rules §5 names — see `DESIGN_Training_Feature_Scenarios.md` §5):

| rail | success condition |
|---|---|
| `Pin_Never_Readable` | after `SetSecret`, a scan of EVERY file under the root finds no occurrence of the PIN; reflection over the public types of both assemblies finds no member exposing a salt or hash; `VerifySecret` is true for the PIN and false for another |
| `Deleted_Trainee` | `MarkDeleted` hides him from `Trainees()`, shows him with `includeDeleted`, keeps his attempts and events readable, appends the event; `Restore` brings him back |
| `Plan_Versioning` | an attempt recorded under plan v1 keeps `plan.version` 1 after the plan is saved as v2; saving with the old expected version is refused `StaleWrite` and the file is unchanged |
| `Formats_Invariant` | under `cs-CZ`, every record kind round-trips equal; the written files contain no decimal comma and every time ends in `Z` |
| `Store_StaleWrite` | two writers read version 4; the first writes (5), the second is refused and the file holds the first's content |
| `Store_AppendOnly` | appending an attempt or event with an existing id is refused `AlreadyExists`; the original is unchanged |
| `Store_OnlyTheStoreTouchesFiles` | a source scan of `Hrot.Training*` finds `System.IO.File` / `Directory` / `FileStream` only in `JsonFolderTrainingStore` |
| `Store_PathEscape` | a key with `/`, `\` or `..` is refused; nothing is written outside the root |

⭐ **§19 AS BUILT (`2026-11-29`, CE-4716)** — `Hrot/Subsystems/Training/` (`Hrot.Training.Contracts`, `Hrot.Training`, `Hrot.Training.Tests`); the eight rails
above + `Pin_Rules_And_Lockout`, `Store_Reads_SchemaVersion1_Attempt_AsAScenarioRun`, `Store_Lists_And_Plain_Reads`,
`Secret_TraineeAndInstructor_NeverShare`. Red-proved: the PIN written into the credential's subject · `Trainees` ignoring `includeDeleted` · the version check
off (Plan_Versioning + Store_StaleWrite) · `CurrentCulture` time formatting under cs-CZ · the shared credential folder. ⚠ **Deviations, argued:**
① `RefusalCode.InvalidInput` (a bad key / login / PIN, refused before any IO) beside StaleWrite · NotFound · AlreadyExists · Deleted.
② `PutAreas` is UNVERSIONED (replaced whole): `areas.json` is a seeded definition with no `version` field (§4.1).
③ `PutTrainee` keeps the stored `Deleted` stamp; only `MarkDeleted` / `Restore` change it. `Restore` of a live trainee is `InvalidInput`; `MarkDeleted` of a deleted one is `Deleted`.
④ enums are written **camelCase** (`"noGo"`, `"memberRoot"`) per ST-5 — §4.5 / §17.1's examples show `"NoGo"`; reads are case-insensitive, so both load.
⑤ keyed reads and `Attempts` / `Events` return `Result<…>` (a bad key is a refusal, not an exception); `Trainees` / `Plans` / `Instructors` return arrays.
⑥ free-form JSON (`Unlock`, `Payload`, `Args`, `Summary`) is `JsonElement?`.
⑦ `PlanStep` carries §4.2's `scenario` string AND §15.1's `run` object.
⑧ `AttemptRecord.JoinedAtSimTime` (optional, TDR-10).
⑧a ⭐ CE-2514 / CE-2515 C — `AttemptRecord.Input` (`gamepad` · `keyboard` · `""`), `Malfunctions` (`string[]`: the malfunction kinds that started on the trainee's drone in the run) and `Uncounted` (a reason, empty = it counts: `Counted.IsCounted` = Go/NoGo AND `Uncounted` empty — the one gate); `PlanStep.NeedsSticks` (a step that needs a pad: locked at a station with none, a keyboard run of it is uncounted). All additive: an old record reads `""` / empty. Owner: DESIGN_Drone_Operator_Training.md §9.8 / §9.10.
⑨ `schema.json` is written on the first write.
⑩ ⛔ **the credential folder is split by kind** — `private/credentials/trainee/<key>.json` and `…/instructor/<login>.json`, and the stored subject is checked on every read. Review finding: one folder keyed by the bare id let an instructor login equal to a trainee key share his secret. ⛔ SUPERSEDES §2's `private/credentials/<subjectKey>.json`.
⚠ Known: `MarkDeleted` appends its event before it rewrites the trainee; a crash between the two leaves an event with no stamp (audit only — the next `MarkDeleted` succeeds).

## 20. The RULES ENGINE — proficiency, levels, the rehearsal gate, unlocks and the recommender, READY-TO-BUILD *(CE-4718, then CE-4717)*

⭐ §5 and §13 as code: **pure static functions of (definitions, attempts, events, now)** in `Hrot.Training/Rules/` (R-1). No IO, no clock read, no state —
the service (CE-4720) loads the records through the store and hands them in, so every rail is a table of inputs with an injected `now`.

**INVENTORY (§20):** the §19 store and records (built, CE-4716) · graph `search_graph .*(Unlock|Recommend|Proficien|Ewma|Cooldown).* Class` re-run by the
builder before the first commit (a hit is reused) · grep `Ewma|ExponentialMoving` over `Hrot/` + `FDP/` (the perception/AI smoothing helpers are per-frame
floats on components, not a history fold — not reused) · Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class StepInfo { <<input record>> Plan · Step · Area · Level · Kind (training | rehearsal) · Skills[] — from the scenario catalogue (G-2, CE-4720) }
  class Counted { <<static>> IsCounted(attempt): Go or NoGo · SkillScore(attempt, skill): mean of its indicators naming the skill, or none }
  class Proficiency { <<static — CE-4718>> Skill(area params, attempts, skill, now) → value or untrained · Area(...) → mean of trained skills + the untrained list · Readiness(value, params) → ready | nearly | notYet }
  class Levels { <<static — CE-4718>> Held(area, attempts, events) → level + provenUtc  (§5.3: rehearsal Go, levelSet / release, minus a later levelReset) }
  class RehearsalGate { <<static — CE-4718>> State(area params, level, attempts, events, step, now) → Open, or Gated + opensUtc + trainingOwed + the sentence }
  class UnlockClause { <<parsed from PlanStep.Unlock — CE-4717>> Always · LevelHeld · StepPassed · ProficiencyAtLeast · PartComplete · Released · AllOf · AnyOf }
  class UnlockParser { <<static>> Parse(JsonElement) → UnlockClause, or a refusal naming the bad clause (load-time) }
  class UnlockEvaluator { <<static>> Evaluate(clause, RuleContext) → true / false + the reason sentence }
  class RuleContext { <<record>> plan · steps (StepInfo) · areas · attempts · events · now }
  class StepState { <<record>> Step · Unlocked · Gated · Passed · Reason }
  class Recommender { <<static — CE-4717>> Offer(plan, RuleContext) → StepState[] + Recommendation[] (≤ maxSuggestions, each with its reason) · policies weakest-skill · in-order · guided flag }
  UnlockParser ..> UnlockClause
  UnlockEvaluator ..> UnlockClause
  UnlockEvaluator ..> Levels : levelHeld
  UnlockEvaluator ..> Proficiency : proficiency atLeast
  Recommender ..> UnlockEvaluator
  Recommender ..> RehearsalGate
  Recommender ..> Proficiency
  Proficiency ..> Counted
  RehearsalGate ..> Counted
  Levels ..> Counted
```

*What the picture shows that prose hid: everything below the recommender is CE-4718 and everything that parses or evaluates the plan is CE-4717, and the arrows
only go one way — so CE-4718 is built first and CE-4717 consumes it (the plan's "CE-4717 needs CE-4716 only" was one dependency short). Nothing here
touches a file or a clock: `now` is an argument.*

```mermaid
sequenceDiagram
  participant Sv as TrainingService (CE-4720)
  participant St as ITrainingStore
  participant R as Recommender
  participant U as UnlockEvaluator
  participant G as RehearsalGate
  participant P as Proficiency / Levels
  Sv->>St: Plan · Areas · Attempts(key) · Events(key)
  Sv->>R: Offer(plan, context with now)
  loop each part, then each step
    R->>U: Evaluate(part.unlock), then Evaluate(step.unlock)
    U->>P: levelHeld / proficiency, when a clause asks
    R->>G: State(...) for a rehearsal step
  end
  R->>P: the skills' proficiency for the policy
  R-->>Sv: StepState[] (open / locked / gated + why) + up to 3 recommendations + why
```

*What the picture shows that prose hid: the same `Offer` call answers the station's list AND re-checks a `StartAttempt` (R-2) — there is no second path that
could open a step the list shows locked.*

| # | decision | why |
|---|---|---|
| RE-1 | ⭐⭐⭐ **pure static functions, `now` passed in** — no `ITrainingClock` read inside the rules | R-1; the rails are input tables (D-3's test clock only moves the `now` the service passes) |
| RE-2 | ⭐⭐ **counted = Go or NoGo**; Aborted and Abandoned count nowhere (proficiency, levels, the gate's re-training) | §5.6 |
| RE-3 | ⭐⭐ **proficiency per skill** = EWMA (α from the area) over counted attempts in `StartedUtc` order, each contributing the mean of its indicators naming the skill; faded by `0.5 ^ (days since the last contributing attempt / fadeHalfLifeDays)`; an untrained skill is ABSENT (not 0) and listed; the area value is the mean of the trained skills; a band is ≥ (`ready` 0.8 ⇒ ready, `nearly` 0.6 ⇒ nearly) | §5.2, T-63, G-7 |
| RE-4 | ⭐⭐ **a level** = the highest L with a counted rehearsal Go at L in the area, or a `levelSet` / `release` event naming L, ignoring any granted before a later `levelReset` of that level | §5.3; ⛔ proficiency never grants a level |
| RE-5 | ⭐⭐ **the gate**, for a rehearsal at level L: after the latest NoGo rehearsal at L, open only when `now ≥ endedUtc + cooldownHours` AND counted training attempts at L started after it ≥ `retrainingRuns`; a `release` event naming the step opens it at once; the answer carries `opensUtc`, `trainingOwed` and the sentence (*"rehearsal opens in 6 h · 1 more training run"*) | §5.4, T-56 |
| RE-6 | ⭐⭐ **the unlock grammar** parses ONCE per plan read into `UnlockClause` records; an unknown key or a bad shape is a load-time refusal naming the clause; `skillsOf: "N-1"` resolves to that step's skills; `atLeast` takes `ready` · `nearly` · a number | §4.2, §13 |
| RE-7 | ⭐⭐ **a step is open** only when its part's clause AND its own clause hold, and (rehearsal) the gate is open; a `released` clause reads a `release` event naming the step or its level | §13 table |
| RE-8 | ⭐⭐ **the recommender**: `weakest-skill` (an open rehearsal first when the level is not held and readiness meets `rehearsalWhen`; then the training steps by need = 1 − min skill proficiency (untrained = 0), ties: lower level · least recently attempted · plan order; a step older than `staleDays` says so) · `in-order` (the first open step not yet passed); `guided` passes through on the offer; ≤ `maxSuggestions`, each with its reason sentence | §5.5, §13 R-3–R-5 |
| RE-9 | ⭐ **numbers in reason sentences are invariant** (`0.82`, never `0,82`) | R-4221 |

**The rails** (`Hrot.Training.Tests`, names from the plan and `DESIGN_Training_Feature_Scenarios.md` §5):

| rail | item | success condition |
|---|---|---|
| `Proficiency_Ewma` | CE-4718 | α 0.3: scores 0.5, 0.7, 0.9 ⇒ 0.662 (1e-9); Go, NoGo, Go from 0 matches the formula; an Aborted between them changes nothing |
| `Proficiency_Fade` | CE-4718 | at +0 / +30 / +60 days the value is ×1, ×0.5^(30/60), ×0.5; the ready / nearly bands are exact at 0.8 and 0.6; an untrained skill is absent and listed |
| `Levels_Held` | CE-4718 | a rehearsal Go holds the level; a training Go does not; `levelSet` grants, a later `levelReset` removes |
| `Rehearsal_Gate` | CE-4718 | after a NoGo: 23:59 h refused; 24:00 h with 1 training run still refused (*1 more training run*); 24:00 h with 2 opens; a `release` opens at once; Aborted training runs do not count |
| `UnlockGrammar_<Form>` | CE-4717 | one rail per form (`always`, `levelHeld`, `stepPassed`, `proficiency`, `partComplete`, `released`, `allOf`, `anyOf`) true and false; `UnlockGrammar_Nested` an `allOf(anyOf(...))`; `UnlockGrammar_BadClause` refused with the clause named |
| `Recommender_Policies` | CE-4717 | `weakest-skill` and `in-order` pick per fixture; ties break by level · least recent · plan order; a ready trainee gets the rehearsal first; `guided` set on the offer; each recommendation has its reason |
| `Rules_Invariant` | both | reason sentences under cs-CZ carry no decimal comma |

⭐ **§20 AS BUILT (`2026-11-29`)** — CE-4718 `dd188f9c21` (`Counted`, `Proficiency`, `Levels`, `RehearsalGate`; `StepInfo` + `Readiness` in Contracts — the
catalogue and the web DTOs name the same shape) · CE-4717 `bd5de04afd` (`UnlockClause` per form, `UnlockParser`, `UnlockEvaluator`, `RuleContext`,
`StepState`, `Recommendation`, `RuleOffer`, `Recommender`; `PlanRecord.Recommend` typed `RecommendSettings` + `PlanRecord.Guided`). 28 rails green;
red-proved: α swapped · the re-training count dropped · AnyOf as AllOf · a tie-break dropped · CurrentCulture in a reason. Graph: 14 classes, none reusable
(`CombatProficiency`, `BTreeCooldown*` — not a history fold). ⚠ **Deviations, argued:**
① `RehearsalGate.State` takes the level from `StepInfo` (no separate argument); `Proficiency.Skill` expects the area's attempts, `Area()` filters itself.
② ⭐ a `release` opens the gate only when it is LATER than the latest NoGo — an old release never overrides a newer failure.
③ a `levelReset` naming no level clears every level.
④ `UnlockEvaluator.Evaluate(clause, ctx, subject)` takes the step asked about (`released` names a step or its level); a part's clause is evaluated per step.
⑤ `LevelHeld` is met at that level OR HIGHER.
⑥ `guided` is a plan-level flag (§13 R-4), not inside `recommend`; `in-order` returns up to `maxSuggestions` open, unpassed steps in plan order.
⑦ "least recently attempted" counts every attempt at the step (Aborted included — it is recency of practice, not a result); never attempted sorts first.
⑧ the stale note is appended to the reason (*"…; not tried for 30 days"*).
⑨ an absent `unlock` parses as `always`; a bad clause is refused with its path (`unlock.allOf[1].anyOf[0].nope`).

## 21. The SERVICE CONTRACT and its FAKE — hand-over H-1 to backend, READY-TO-BUILD *(the contract half of CE-4720)*

⭐ Backend's check-in work (CE-4730, CE-4732, CE-4733 — `HANDOFF_Coordinator_To_Backend_Training_Spawn_Devices_Cabin.md` H-1) codes against
`ITrainingService` before the real service exists. This section fixes the CONTRACT (§12 + the check-in calls of stations §10 / §19 + §17.2 / §18's ids) and
an in-memory FAKE; the real embedded service (CE-4720) implements the same interface over the store (§19) and the rules (§20).

**INVENTORY (§21):** §12's interface and shapes · stations §10 (check-in request / response, `WaitCheckInAsync`), §10.5 (check-out), §19 TST-8 (the
server validates a check-in), TST-15 (the server reports a departure) · §17.2 `RunStamp` · §18.1 (the station mints `att-<station>-<seq>`) · the built
Contracts (`Result`, `Refusal`, `Outcome`, `Readiness`, `StepInfo`) and the built `Hrot.Training.Rules` types `StepState` / `Recommendation` (same names as
§12's DTOs) · graph `search_graph .*TrainingService.* Class|Interface` (0 before this) · Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class ITrainingService { <<Contracts>> session: LogIn · LogOut ; choose: GetAreas · GetOffer · GetBriefing ; attempt: StartAttempt(s, step, RunStamp, AttemptId) · Preview · RecordAttempt ; progress: GetProgress · GetHistory ; check-in: CheckIn · WaitCheckIn(station) · CheckOut ; server: ValidateCheckIn(checkIn, station) · ReportDeparture(checkIn, reason) }
  class CheckInRequest { <<Contracts>> RequestId · Station · Trainee (militaryId) · Position? · Replicas[] · Params JSON? · Mode }
  class CheckInInfo { <<Contracts>> CheckIn · Session · Station · Trainee: TraineeInfo · Replicas: ReplicaInfo[] · Position? · Mode · State · CheckedInUtc }
  class CheckOutResult { <<Contracts>> CheckIn · CheckedOutUtc · Released[] · ClosedAttempt? }
  class AttemptId { <<Contracts — CHANGED>> string Value  (att-station-seq, minted by the station, §18.1) }
  class OfferStep { <<Contracts — §12 StepState, renamed>> }
  class OfferRecommendation { <<Contracts — §12 Recommendation, renamed>> }
  class FakeTrainingService { <<Hrot.Training.Testing>> in memory · deterministic · scripted check-ins and trainees · records every call for asserts }
  class EmbeddedTrainingService { <<CE-4720 — NOT here>> the store + the rules }
  FakeTrainingService ..|> ITrainingService
  EmbeddedTrainingService ..|> ITrainingService
  ITrainingService ..> CheckInInfo
  ITrainingService ..> CheckOutResult
  ITrainingService ..> AttemptId
```

*What the picture shows that prose hid: backend never needs the store or the rules — only the interface and a fake that answers like the service; so H-1 is
the contract plus the fake, and CE-4720 later swaps the real object in without backend changing a line.*

| # | decision | why |
|---|---|---|
| SC-1 | ⭐⭐⭐ **the contract is §12 + five check-in calls**: `CheckInAsync(CheckInRequest)` (kiosk / T1 / scripted; idempotent by `RequestId`, E-27) · `WaitCheckInAsync(station)` (the station's long poll, §10.4) · `CheckOutAsync(checkIn, reason)` (§10.5, returns what it closed, E-29) · ⭐ `ValidateCheckInAsync(checkIn, station)` (the deploy server's question, TST-8: open AND at that station ⇒ the `CheckInInfo`, else a refusal) · ⭐ `ReportDepartureAsync(checkIn, reason)` (the server after `NodeDeparted`, TST-15: closes the check-in, frees its replicas) | stations §10 / §19; backend's CE-4730 / 4732 / 4733 call exactly these |
| SC-2 | ⭐⭐ **`AttemptId` becomes a `string`** (`att-<station>-<seq>`), minted by the station and passed INTO `StartAttemptAsync(s, step, RunStamp run, AttemptId id)`; a repeat with a known id answers the existing attempt (TDR-12). `ScenarioStamp` is replaced by §17.2's `RunStamp` | §18.1 SUPERSEDES §12's `Guid` and server-issued id |
| SC-3 | ⭐ **§12's `StepState` / `Recommendation` DTOs are named `OfferStep` / `OfferRecommendation`** — the built rules already own those two names (§20); the service maps one to the other | no two public types of one name across the two assemblies |
| SC-4 | ⭐ **`RefusalCode` gains the check-in refusals**: `NotCheckedIn` · `CheckInElsewhere` · `CheckedOut` · `ReplicaBusy` · `ReplicaInactive` · `ReplicaNotSeen` · `UnknownStation` · `StationInactive` · `PositionTaken` · `UnknownPosition` · `PositionHardwareNotSeen` · `CabinFull` | stations §10.2, §18.3 — a refusal names the sentence to show |
| SC-5 | ⭐⭐ **the FAKE** (`Hrot.Training.Testing.FakeTrainingService`, in `Hrot.Training`): seeded with trainees (military id → key, PIN) and stations; implements every call in memory, deterministically (ids from counters, time from an injected clock); `CheckIn` holds replicas (one holder each, refusing `ReplicaBusy`); `ValidateCheckIn` answers open-at-that-station; `ReportDeparture` / `CheckOut` free replicas; `WaitCheckIn` completes when a check-in for that station exists; offers / progress return minimal fixed answers. A public `Calls` log lets a rail assert what the server asked | backend's rails need a service that behaves, not a mock per test |

⭐ **§21 AS BUILT (`2026-11-29`, `701f8b8081`)** — `Hrot.Training.Contracts/ITrainingService.cs` (15 calls, every one `Task<Result<T>>` + a token;
`LogOutAsync` and `ReportDepartureAsync` return `Result<bool>`) · the §12 DTOs with SC-2 / SC-3 · the check-in shapes `CheckInRequest`, `CheckInInfo`,
`ReplicaInfo`, `PositionInfo`, `CheckOutResult`, `ClosedAttempt`, `CheckInMode` · `Hrot.Training.Testing.FakeTrainingService` (+ `FakeSeed`). 37 rails
green; red-proved: the station comparison skipped · the replica holder check removed. ⚠ **Deviations, argued:** ① `RefusalCode` also gains `UnknownTrainee`
and `UnknownReplica` (stations §10.2 names them) ② `CheckInRequest` carries optional `Pin` (the T1 screen — never echoed), `Spawn`, `Role` (§10.1 / §10.3);
`CheckInInfo` echoes `RequestId` ③ `Briefing` carries a `RunStamp` (SC-2) ④ `PositionInfo.SeatStation` is a `long` ⑤ `WaitCheckInAsync` hands out each
check-in ONCE (the next not yet handed out at that station), so a looping station never re-receives one; cancellation surfaces as
`OperationCanceledException` ⑥ `CheckOutAsync` closes the trainee's started-but-unrecorded attempts as Aborted "left the lane" and returns the first (E-29);
`ReportDepartureAsync` is idempotent ⑦ `CheckInAsync` caches only SUCCESSFUL answers by `RequestId` (a retry after a refusal re-evaluates) ⑧ the fake's
cabin position is a stub (`seen` true, seat station 0) with `PositionTaken` per station + position ⑨ session-bound calls refuse `SessionExpired` without
an open session. ⭐ The service names a station by its `stations.json` id (`lane-3-pc`, `cabin-2`); the deploy server maps its `stationNodeId` to that id
through `stations.json` (backend, CE-4730).

## 22. The TRAINING SEED — `<repo>/training/` through the one `ContentSeed`, READY-TO-BUILD *(CE-4719)*

⭐ T-59 as code: a fresh dev NAS holds the navigation plan, the areas and a dev roster after start; a second start keeps every attempt.

**INVENTORY (§22):** `FDP/Toolkits/Fdp.Toolkits/Orchestration/ContentSeed.cs` (`SeedIntoNas` → `SeedTreeFrom` over `ContentLayout.SeededDirectories` =
scenarios · assets · recipes · macros; `CopyTree` + `ReplaceIfDifferent`, an atomic temp-and-move — ⚠ a FOURTH atomic writer, added to CE-4756) · its callers
`SubsystemOrchestrator.cs:89` and `EditorStrideSubsystem.cs:698` (the editor and every runner already seed at start) · Content Layout §1 (*"the repository
is the development seed of the NAS — the same tree"*) · ⛔ no `data/` folder exists in the repository · the §19 tree (credentials split by kind) · Coverage
could not be checked.

```mermaid
graph TD
  ED[editor start · runner start] --> CS[ContentSeed.SeedIntoNas — the ONE seed]
  CS -->|scenarios · assets · recipes · macros: as today| NAS[(NAS root)]
  CS -->|training: SeedTraining — definitions always, the roster only where dev| T[(NAS training/)]
  T --> ST[JsonFolderTrainingStore — the only runtime reader / writer]
  CS -.never.-> RT[attempts/ · events/ · progress/ · a non-dev trainee or credential]
```

*What the picture shows that prose hid: the training tree joins the seed every host already runs, so no host can forget it; and the seed's one difference from
the other trees is what it must NOT copy — a dev roster file may be refreshed, a real trainee's never.*

| # | decision | why |
|---|---|---|
| SD-1 | ⭐⭐⭐ **the source is `<repo>/training/`** (the NAS tree's own shape: `areas.json`, `plans/`, `trainees/`, `instructors/`, `private/credentials/{trainee,instructor}/`) — ⛔ SUPERSEDES §8's `data/shared/training/` | Content Layout §1 — the repository IS the NAS seed, the same tree; there is no `data/` folder |
| SD-2 | ⭐⭐⭐ **`training` joins `ContentLayout.SeededDirectories`, copied by its own rule `SeedTraining`** inside `ContentSeed`: `areas.json` and `plans/**` always (by `ReplaceIfDifferent`, as every definition); `trainees/`, `instructors/` and `private/credentials/**` ONLY when the SOURCE file says `"dev": true` (a credential: its subject's record is dev) AND the TARGET is absent or also dev; ⛔ nothing under `attempts/`, `events/`, `progress/`, `index/` ever | T-59; ruling 9 — one seed |
| SD-3 | ⭐⭐ **dev credentials are committed as PBKDF2 hashes** (PIN `000000`, password `dev` → `000000` too, as the PIN rule is ≥ 6 digits), generated once by a test helper through the store's `SetSecret` and checked by a rail that verifies each dev subject through the store; ⛔ no clear PIN in git | T-60 |
| SD-4 | ⭐ **the dev roster**: `dev-trainee-1` (fresh), `dev-trainee-2` (fresh, for two-trainee runs), `dev-trainee-3` (locked out: `lockedUntil` 2099-01-01); `dev-instructor` (role instructor), `dev-admin` (role admin); all `"dev": true`, the trainees on `nav-basic`. ⚠ §8's "one at level 1" is NOT seeded: a level is held only through an attempt or an event, and the seed writes neither — CE-4727's scenario builds that state | §8, revised (a seed that wrote events would rewrite history at every start) |
| SD-5 | ⭐ **the seeded navigation plan names its scenarios before they exist** (CE-4725 builds them); a missing scenario is a load-time warning of the catalogue (G-2), never a seed error | the plan is data; the order of build items must not break the seed |
| SD-6 | ⭐⭐ *(added by backend, CE-4730, `2026-11-29`)* **the EQUIPMENT files (`stations.json`, `equipment/replicas.json`) are seeded ONLY when the NAS has none** — ⛔ never replaced: they are the installer's (measured tracker calibrations, the site's stations and replicas). The repo holds dev defaults (`desk-01`, `cabin-1`; virtual binoculars and rangefinder); the editor reads the NAS copy into `FileStationCatalog` (stations §19.3) | an installer's calibration overwritten at the next start would silently mis-aim every replica |

**The rails** (`Hrot.Training.Tests`, with `ContentSeed.SeedTreeFrom` over a temp source + NAS):

| rail | success condition |
|---|---|
| `Seed_FreshNas` | after one seed the store reads `nav-basic`, the `navigation` area, `dev-trainee-1…3`, `dev-instructor`, `dev-admin`; each dev subject verifies with `000000` through `VerifySecret` |
| `Seed_SecondStart_KeepsHistory` | an attempt and an event appended between two seeds are still there after the second; a dev trainee's runtime version bump is overwritten (dev) |
| `Seed_NeverTouchesARealTrainee` | a NAS trainee and credential with `dev: false` and the SAME key as a source dev file stay byte-identical |
| `Seed_RepoTreeIsValid` | every file under `<repo>/training/` deserialises through `TrainingJson` into its record; no file under attempts / events / progress exists in the repo |

## 23. The EMBEDDED SERVICE — `TrainingService` over the store and the rules, READY-TO-BUILD *(CE-4720)*

⭐ The ONE implementation of the rules behind `ITrainingService` (trainee design §15: `TrainingService` + `EmbeddedTrainingService`, T-13). It replaces
backend's fake without a caller change (§21).

**INVENTORY (§23):** the built store (§19), rules (§20), contract + fake (§21), seed (§22) · trainee design §15 (the class diagram: ONE `TrainingService`;
the embedded and HTTP forms only REACH it) · ⛔ no scenario catalogue exists (G-2: the service must know each step's area, level, kind and skills — the
scenario header's `training` block and the evaluation macro's indicators, neither built yet: CE-4725 adds them) · ⛔ no loader for `stations.json` /
`replicas.json` exists (backend's CE-4730) · graph `search_graph .*TrainingService.* Class` (the built fake only) · Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class ITrainingService { <<Contracts — built>> }
  class TrainingService { <<Hrot.Training>> the ONE implementation: sessions · lockout · offers via Recommender · StartAttempt re-checks · RecordAttempt idempotent · progress · check-ins · replica holding · Abandoned sweep }
  class EmbeddedTrainingService { <<Hrot.Training>> forwards each call to a TrainingService it owns, on the thread pool (Task.Run) — never on the caller's frame }
  class IStepCatalog { <<Hrot.Training — NEW seam>> Step(plan, step) → StepInfo · Scenario(path) → title, what, indicators }
  class InMemoryStepCatalog { <<Hrot.Training>> rails and the dev seed until CE-4725's header catalogue }
  class IStationCatalog { <<Hrot.Training — NEW seam>> Station(id) → StationDef · Replica(id) → ReplicaDef }
  class InMemoryStationCatalog { <<Hrot.Training>> rails; backend's CE-4730 loader implements the seam from stations.json / replicas.json }
  class TrainingServiceOptions { MaxFailedLogins 5 · LockoutMinutes 15 · AbandonAfterHours 24 · SessionIdleHours 12 }
  class ITrainingStore { <<built §19>> }
  class Recommender { <<built §20>> }
  TrainingService ..|> ITrainingService
  EmbeddedTrainingService ..|> ITrainingService
  EmbeddedTrainingService --> TrainingService
  TrainingService --> ITrainingStore
  TrainingService --> IStepCatalog
  TrainingService --> IStationCatalog
  TrainingService ..> Recommender
  TrainingService --> TrainingServiceOptions
  InMemoryStepCatalog ..|> IStepCatalog
  InMemoryStationCatalog ..|> IStationCatalog
```

*What the picture shows that prose hid: the service needs TWO facts it cannot read from its own store — what a step trains (from scenario content) and what a
station and a replica are (from the stations / replicas files) — so both enter through a seam with an in-memory form now, and the content-reading forms land
with the items that create that content (CE-4725, backend's CE-4730), never as a second rules path.*

```mermaid
sequenceDiagram
  participant F as station flow
  participant E as EmbeddedTrainingService
  participant S as TrainingService
  participant St as store
  participant R as rules
  F->>E: StartAttemptAsync(s, step, run, att-lane3-17)
  E->>S: (thread pool)
  S->>S: session open? trainee not deleted?
  S->>St: Plan · Areas · Attempts · Events
  S->>R: Recommender.Offer(context, now) — the SAME evaluator as GetOffer (R-2)
  alt the step is open
    S->>S: remember att-lane3-17 as started (idempotent: a known id answers itself)
    S-->>F: Ok(att-lane3-17)
  else locked / gated
    S-->>F: Refusal StepLocked / RehearsalGated + the reason sentence
  end
  F->>E: RecordAttemptAsync(s, draft)
  S->>St: AppendAttempt (AlreadyExists ⇒ answer the existing — idempotent)
  S->>R: progress after
  S-->>F: ProgressSnapshot
```

| # | decision | why |
|---|---|---|
| SV-1 | ⭐⭐⭐ **ONE `TrainingService` (synchronous core, one lock); `EmbeddedTrainingService` runs each call on the thread pool** and returns its task — so the station's frame never runs store IO (§12 A-2) | trainee design §15; the hot-path rule |
| SV-2 | ⭐⭐ **log-in**: unknown military id ⇒ `UnknownTrainee`; deleted ⇒ `Deleted`; locked (`LockedUntil > now`) ⇒ `LockedOut` naming when it lifts; a wrong PIN counts `FailedAttempts` and says the tries left; the `MaxFailedLogins`-th sets `LockedUntil = now + LockoutMinutes`; a right PIN resets the count. ⭐ ONE live session per trainee: a second log-in ⇒ `SessionElsewhere` naming the station and time (G-8); a session idle `SessionIdleHours` expires. Sessions live in memory (a service restart logs everyone out) | T-60, G-8; ⚠ the numbers are LEANS (no design gave them) |
| SV-3 | ⭐⭐ **offers and StartAttempt use the ONE `Recommender.Offer`** over the trainee's ASSIGNED plans; `StartAttempt` refuses a step that offer does not show open; a repeated attempt id answers itself (TDR-12) | R-2 |
| SV-4 | ⭐⭐ **RecordAttempt**: the id must be one this session started (else `UnknownStep`), builds the `AttemptRecord` (unit stamped now, `runKey` = `<run kind>:<path>` + `@<role>` per §18.1), appends it (an existing id ⇒ the existing answer); `Preview` computes the same without storing | T-55, T-60, §18.1 |
| SV-5 | ⭐ **Abandoned**: an attempt started and not recorded within `AbandonAfterHours` is written `Abandoned` by a sweep run at the start of every call (no timer thread) | §5.6, T-64 |
| SV-6 | ⭐⭐ **check-ins** (the contract's five calls): state machine Open → Playing (on `StartAttempt` of its session) → CheckedOut, Open → Refused; replicas held one holder each (`ReplicaBusy`); freed on check-out or `ReportDeparture` only (TST-15); `ValidateCheckIn` as the fake (§21). In memory, like sessions | stations §10, §19 |
| SV-7 | ⭐⭐ **two seams with in-memory forms**: `IStepCatalog` (CE-4725 adds the form that reads scenario headers + evaluation macros) and `IStationCatalog` (backend's CE-4730 adds the JSON loader) | G-2; CE-4730 is backend's |
| SV-8 | ⭐ **the contract suite**: an abstract `TrainingServiceContract` test class run against every `ITrainingService` that implements the rules — the embedded one now, the HTTP client at CE-4752 | the plan's "contract suite green on BOTH clients" |

**The rails** (`Hrot.Training.Tests`): `TrainingServiceContract` (log-in · offer · start · record · progress · check-in round trip, through `EmbeddedTrainingService` on a temp store seeded by §22) · `CheckIn_Lifecycle` (Open → Playing → CheckedOut, Open → Refused, an illegal transition refused) · `Replica_Holding` (one holder; freed on check-out or the departure report only) · `LogIn_Lockout` (N wrong ⇒ locked, the refusal names when it lifts, a right PIN before N resets) · `LogIn_OneSession` · `StartAttempt_RefusesALockedStep` · `RecordAttempt_Idempotent` · `Abandoned_Sweep`.

⭐ **§22 AS BUILT (`2026-11-29`, `e0967f227f` + `98431872fe`)** — `ContentLayout.TrainingDirectoryName` in `SeededDirectories`; `ContentSeed.SeedTraining`
(reads `dev` with `JsonDocument` — Fdp.Toolkits does not reference Hrot.Training); `<repo>/training/` (12 files, written by the store through a skipped
generator rail, so byte-for-byte the store's format). Rails `Seed_FreshNas`, `Seed_SecondStart_KeepsHistory`, `Seed_NeverTouchesARealTrainee`,
`Seed_NeverGivesARealTraineeADevPin`, `Seed_RepoTreeIsValid` (42 green); T-1: `ContentLayoutTests` + `TheContentSeedRunsAtTheOneHostStartTests` 21 / 0,
`CuratedScenariosTests` 13 / 0. ⚠ **Deviations / findings:** ① ⭐ **Save to Git never copies `training/`** (`CuratedScenarios.SaveTreeTo` iterates
`SeededDirectories`, so the NAS's real trainees, credentials and attempts would have gone into git — the seed is ONE-WAY; rail
`CE4719_SaveToGit_NeverCopiesTheTrainingTree`) ② ⭐ a credential is skipped whenever its TARGET subject record exists and is not dev (review finding: a
real trainee with a dev key and no credential would have received the dev PIN) ③ `nav-basic` uses §15.1's `run: {scenario}` form ④ `schema.json` is not
seeded (the store writes it).

⭐ **§23 AS BUILT (`2026-11-29`, `0cf5efbca1`)** — `TrainingService` (partial: core + `TrainingService.CheckIns.cs`), `EmbeddedTrainingService` (`.Core`),
`TrainingServiceOptions` (+ `HostRole` "editor"), `CheckInPhase`, `IStepCatalog` / `ScenarioInfo` / `InMemoryStepCatalog`, `IStationCatalog` /
`InMemoryStationCatalog`; Contracts `StationDef`, `PositionDef`, `ReplicaDef`, `RefusalCode.TraineeInactive`. Rails `LogIn_Lockout`, `LogIn_OneSession`,
`StartAttempt_RefusesALockedStep`, `RecordAttempt_Idempotent`, `Abandoned_Sweep`, `CheckIn_Lifecycle`, `Replica_Holding`, `Levels_And_History` + the
abstract `TrainingServiceContract` (`Contract_RoundTrip`, run by `EmbeddedTrainingServiceContract` on a store seeded from the real `<repo>/training/`):
51 green. Red-proved: no `LockedUntil` · no offer re-check · a double append · replicas freed on `WaitCheckIn`. ⚠ **Deviations, argued:**
① the N-th wrong PIN locks and keeps the count; a lifted lock restarts it ② log-in also checks the station (`UnknownStation` / `StationInactive`); no
credential ⇒ `WrongPin`; an inactive trainee ⇒ `TraineeInactive` ③ ⭐ `runKey` = `<runId>@<role>` (§18.1 wins over §17 S-2's grouping key — the statistics
group by `run.scenario.path` / the course + args hash, read from `run`) ④ `RootScore` is null on a recorded attempt (`AttemptDraft` carries none); an
offer's `Best` is the best root score, else the mean indicator score ⑤ `StartAttempt` answers `ScenarioChanged` when the plan version or the scenario's
content hash differs from the catalogue's ⑥ check-out, a refusal and a departure report each write the session's unrecorded attempts Aborted ("left the
lane" · "check-in refused" · "station lost") and end the session ⑦ `Open → Refused` is `TrainingService.RefuseCheckIn` (core only — no contract call);
`PhaseOf` is core only ⑧ `CheckInInfo.State` "ready" / "playing" ⑨ a check-in reuses the trainee's log-in session at that station ⑩ `Offer.Guided` when
any assigned plan is guided. ⚠ **Known:** started attempts and check-ins live in memory (SV-2 / SV-6) — after a service restart an attempt started before
it is never written `Abandoned` (it simply has no file); the spool (CE-4721) records the station's side.

## 24. The service IN THE EDITOR, its debug routes and the test clock, READY-TO-BUILD *(CE-4722)*

⭐ D-1 / D-3, the part that does not need the station flow: the editor OWNS one embedded service, the debug API reads it and moves its clock. ⚠ D-1's FLOW
routes (`/training/login`, `/choose`, `/start`, `/giveup`, `/debrief/close` …) call `ITrainingFlow`, which is CE-4726 (stage 4) — they land there, on this
same owner.

**INVENTORY (§24):** `Hrot/Subsystems/Hrot.Editor/EditorSubsystem.cs:1875` (the editor builds its `DebugApiService`; optional dependencies are constructor
parameters) · `DebugApiHost.cs` (`_routes.Add(new("GET", "/timeline/lanes", …))`, `RunMain` / `RunMainResult`) · `RouteDoc.cs` (what `/help` lists) ·
`Stride/HrotStrideApp.Game/StrideNodeShell.cs:602` (a player node's debug service — ⛔ no training owner there: a player reaches the service through the
remote client, CE-4752) · the built `EmbeddedTrainingService` + `ITrainingClock` · the seed already runs at editor start (§22) · Coverage could not be
checked.

```mermaid
graph TD
  ES[EditorSubsystem — start] -->|after the seed| TH[TrainingHost.ForNas — ONE per editor]
  TH --> SVC[EmbeddedTrainingService over NAS training/]
  TH --> CLK[AdjustableTrainingClock — UTC + an offset]
  ES -->|passes Func of TrainingHost| DBG[DebugApiService]
  DBG -->|/training/clock · /training/store/*| TH
  FLOW[TrainingFlowSystem — CE-4726, later] -.the same owner.-> TH
  SN[StrideNodeShell — a player node] -.no training owner — remote client, CE-4752.-> X[ ]
```

*What the picture shows that prose hid: the debug routes and the coming station flow must talk to the SAME service object (or the routes would read a store
the flow never wrote) — so the editor owns one `TrainingHost` and hands it to both; the player node deliberately has none.*

| # | decision | why |
|---|---|---|
| ED-1 | ⭐⭐⭐ **`Hrot.Training.Hosting.TrainingHost`** (`ForNas(nasRoot, options)`): the store at `<nas>/training`, an `AdjustableTrainingClock`, the embedded service, and the two in-memory catalogues (empty until CE-4725 / CE-4730 fill them). **The editor builds ONE after the seed** and keeps it | one owner the flow (CE-4726) and the routes share |
| ED-2 | ⭐⭐ **`DebugApiService` takes `Func<TrainingHost?> training`**; the editor passes its host. ⭐ A forwarding rail asserts the CONSTRUCTED debug service in the editor composition holds the editor's host (CLAUDE.md "a production caller that HAS a dependency must pass it") | the silent-default pattern |
| ED-3 | ⭐⭐ **routes** (each in `RouteDoc`, so `/help` lists them): `GET /training/clock` · `POST /training/clock {utc}` or `{addHours}` (moves ONLY the service clock — sim time untouched) · `GET /training/store/trainees` (incl. deleted, flagged) · `GET /training/store/trainee?key=` (the record + attempts + events — ⛔ never a credential) · `GET /training/store/plans` · `GET /training/store/progress?key=` (computed by the service core, no session) | D-1, D-3; machine drivability |
| ED-4 | ⭐ **no extra dev gate on the clock**: the debug API is itself a development surface (it runs only with its port on) | the existing debug-API model |

**The rails:** `TrainingRoutes_ListedInHelp` · `TrainingClock_MovesOnlyTheServiceClock` (POST `addHours: 25` ⇒ the service's `UtcNow` +25 h, the world's sim
time unchanged) · `TrainingStoreView_NeverShowsACredential` (no `salt` / `hash` in any `/training/store/*` answer) · `EditorPassesItsTrainingHost` (the
forwarding rail, ED-2).

⭐ **§24 AS BUILT (`2026-11-29`, `cc5e847ec1`)** — `Hrot.Training/Hosting/TrainingHost.cs` + `AdjustableTrainingClock.cs`; `TrainingService.ProgressOf(key)`
(`GetProgress` reuses it); the editor builds its host in `EditorSubsystem.Initialize` (`TrainingHost.ForNas(ContentLayout.NasRoot)`) — the seed runs
before it on both start paths (`SubsystemOrchestrator.Initialize`, `EditorStrideSubsystem`) — ⭐ also with the debug port OFF (the station flow needs it);
public `EditorSubsystem.TrainingHost`. Routes in `DebugApiService.Training.cs` + `DebugApiHost.cs` + six `RouteDoc`s. Rails: `HostingRails` (2) +
`Hrot.Editor.Tests/DebugApi/TheTrainingRoutesTests` (the four §24 rails, on ONE real headless editor started through the orchestrator — the forwarding rail
asserts the CONSTRUCTED debug service); the route-conformance classes (`EveryRouteIsDocumentedTests`, `EveryRouteReadsItsParamsWhereDerivedTests`,
`AgentGuideTests`, `DebugApiRouteSidesTests`) 46 / 0 with them. Red-proved: `addHours` ignored · the `training:` argument dropped. ⚠ **Deviations:** answers in
the host's `{ok, data, error}` envelope; a clock move takes exactly one of `utc` / `addHours` (else 400) and keeps running from the new value; the trainee
list adds `isDeleted`; the clock rail reads sim time through the time controller (`/sim/state`'s `totalTime` is null on a headless editor).

## 25. The SPOOL — a durable outbox in front of any client, READY-TO-BUILD *(CE-4721)*

⭐ T-64 / A-3: the station SPOOLS every attempt durably before sending it, so a crash or an outage loses nothing (a rehearsal GO included); a failed send
retries; the debrief says so.

**INVENTORY (§25):** T-64 (the spool lives in the station's local data folder, behind `ITrainingService`; the embedded form writes the store directly) · §12
A-3 (`RecordAttemptAsync` answering `Unavailable` is NOT a failure for the flow) · the built `ITrainingService`, `AttemptDraft`, `RefusalCode.Unavailable`,
`TrainingService.RecordAttempt` (idempotent on the attempt id, §23 SV-4) · `TrainingJson` · ⛔ no HTTP client yet (CE-4752) · Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class ITrainingService { <<Contracts>> }
  class SpoolingTrainingService { <<Hrot.Training — decorator>> RecordAttemptAsync: write the draft to the spool FIRST, then send; Unavailable ⇒ kept, answered Unavailable (A-3) · Flush(): resend every spooled draft, oldest first · every other call forwarded unchanged · Pending count }
  class AttemptSpool { <<Hrot.Training — the only IO>> folder · Put(session, draft) atomic · All() oldest first · Remove(id) }
  class InnerClient { the embedded service or (CE-4752) the HTTP client }
  SpoolingTrainingService ..|> ITrainingService
  SpoolingTrainingService --> InnerClient : forwards
  SpoolingTrainingService --> AttemptSpool
```

*What the picture shows that prose hid: the spool is a DECORATOR — it wraps whatever client the station has, so the same outbox serves the embedded service
today and the HTTP client later, and the flow never knows it is there except through `Pending`.*

| # | decision | why |
|---|---|---|
| SP-1 | ⭐⭐⭐ **`SpoolingTrainingService` decorates any `ITrainingService`**: `RecordAttemptAsync` writes `{session, draft}` to the spool (atomic temp + move) BEFORE forwarding; an `Ok` or any refusal other than `Unavailable` removes it; `Unavailable` (or an exception from the transport) keeps it and answers `Unavailable` | T-64, A-3 |
| SP-2 | ⭐⭐ **`Flush()`** resends every spooled draft oldest first (by write time, then id), stopping at the first `Unavailable`; called at construction and before every `RecordAttemptAsync`; the inner service's idempotence (same attempt id ⇒ the existing answer) makes a resend after a lost answer harmless — exactly-once STORED | `Spool_ExactlyOnce` |
| SP-3 | ⭐ **a spooled draft carries its session token**; a resend whose session expired is answered by the service as it answers any stale session — ⚠ the attempt's `StartAttempt` record is the service's (SV-4), so a resend after a SERVICE restart is refused `UnknownStep`; it then stays in the spool and is reported (`Pending`), ⛔ never dropped silently | T-64's "a crash loses nothing" bounded by SV-2's in-memory sessions — said, not hidden |
| SP-4 | ⭐ **one file per attempt** `<spool>/<attemptId>.json`; the folder is the station's local data folder (never the NAS) | T-64 |

**The rails:** `Spool_ExactlyOnce` (an inner that answers `Unavailable` twice, then accepts: after three flushes the store holds the attempt ONCE; a resend
after a lost `Ok` stores nothing new) · `Spool_SurvivesARestart` (a new `SpoolingTrainingService` over the same folder resends what the old one kept) ·
`Spool_RefusalIsNotKept` (a `StepLocked`-style refusal removes the draft) · `Spool_ForwardsEverythingElse` (each other call reaches the inner unchanged).

⭐ **§25 AS BUILT (`2026-11-29`, `b6c8c438a8`)** — `SpoolingTrainingService` (`Flush` / `FlushAsync`, `Pending`, `Stuck` id → refusal code, optional clock),
`AttemptSpool` (+ `SpoolEntry`) — the store's atomic write and path rule are now INTERNAL and SHARED with the spool (`SafeKey`), so no fifth writer (CE-4756
stays at four). ⭐ **SP-3 as built:** a refusal on the flow's OWN `RecordAttemptAsync` removes the draft and is answered (the debrief shows it); a refusal on a
RESEND keeps the file, counts in `Pending`, records `Stuck[id]`, is retried on every flush, and the flush CONTINUES past it; `Unavailable` / a transport
exception keeps it and STOPS the flush. Rails `Spool_ExactlyOnce` (the real embedded service), `Spool_SurvivesARestart`, `Spool_RefusalIsNotKept`,
`Spool_ForwardsEverythingElse` (14 calls), `Spool_RefusedResend_IsKeptAndReported_NeverDroppedSilently`; `Store_OnlyTheStoreTouchesFiles` allows
`AttemptSpool.cs` only. 58 green. Red-proved: send before write · no flush at construction. ⚠ `Flush()` is synchronous over the pool (the constructor cannot
await — build the decorator off the frame); a same-id `Put` keeps the first file and time; an unsafe id is refused `InvalidInput`.

## 26. An inserted macro carries its inserter's EPISODE, READY-TO-BUILD *(CE-4740 — TDR-2)*

**INVENTORY (§26):** `Hrot.AI.Behaviors/Brains/Objectives/Verbs/MacroInsertion.cs` `Request` (the instance's `InitialComponents`: `SimTransform`,
`EntityInfo`, `EntityGuid`, `MacroInstance` — ⛔ no `EpisodeTag`) · `FDP/Engine/Fdp.Core/EpisodeTag.cs` (`EpisodeTag { EpisodeId }`) · the macro EXPANSION site
that creates the instance's entities (`MacroExpansionStatus` is written there — the builder locates it) · the episode recorder's filter and `PhaseOf` read
`EpisodeTag` (TDR-2) · Coverage could not be checked.

```mermaid
sequenceDiagram
  participant I as the inserter (an objective verb, an evaluation, an episode's macro)
  participant M as MacroInsertion.Request
  participant X as the macro expansion
  participant W as world
  I->>M: Request(self, macro, at, args)
  M->>W: EntityCreationRequest — the instance + EpisodeTag(self's) when self carries one
  X->>W: each entity the instance expands into — created WITH the instance's EpisodeTag (final value)
```

*What the picture shows that prose hid: the tag must travel TWO hops — inserter → instance → every entity it expands into — and each hop puts it in the
CREATION components, so no entity ever exists for a tick without its episode (CLAUDE.md "add it WITH its final value").*

| # | decision | why |
|---|---|---|
| EP-1 | ⭐⭐ `Request` adds `EpisodeTag` (the inserter's) to the instance's `InitialComponents` when the inserter carries one; no tag ⇒ unchanged | TDR-2 |
| EP-2 | ⭐⭐ the expansion creates each entity of an instance that carries `EpisodeTag` WITH the same `EpisodeTag` in its creation components | TDR-2; the episode recorder and `PhaseOf` see them from tick one |
| EP-3 | ⭐ an instance WITHOUT a tag expands exactly as today (every existing macro scenario unchanged) | no behaviour change outside episodes |

**The rails:** `InsertedMacro_CarriesTheEpisode` (an inserter with `EpisodeTag e` inserts a macro; on the first tick the instance AND every expanded entity
carry `e`) · `InsertedMacro_WithoutAnEpisode_Unchanged` · the existing macro / objective rails and two macro scenarios unchanged. ⚠ The plan's
`tr-episode-macro-tag` scenario needs the `episode` do-row (FS-G4, CE-4741) — it lands with CE-4741.

## 27. The scenario header's `Training` block and the HEADER STEP CATALOGUE, READY-TO-BUILD *(CE-4725 part 1)*

⭐ §3 / §10 G-5c / §9 G-2 as code: the scenario header carries its `Training` block, the evaluation macro's header carries `Training {root, indicators}`, and
the service learns what each plan step trains by READING those headers (content, read-only) — the `IStepCatalog` form promised in §23 SV-7.

**INVENTORY (§27):** `FDP/Toolkits/Fdp.Toolkits/Scenario/ScenarioHeader.cs` (`ScenarioHeader` record: `Features`, `Kind`, `Params`, `Anchor`, `MaxShift`,
`Presets` …; `ScenarioHeaderJson.HasAny / Write / Read` — the ONE place header JSON is read and written; PascalCase keys) · §10's revised scenario block
(`version, area, level, kind, debrief, role, start, evaluation, timeLimitSeconds`) and the macro block (`root`, `indicators[]`) · the built `IStepCatalog` /
`InMemoryStepCatalog` / `TrainingHost.UseDevCatalogue()` (temporary, Scenario Regression §13 as-built ②) · `Store_OnlyTheStoreTouchesFiles` (IO allowed only in
the store and the spool) · Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class ScenarioHeader { <<FDP — existing>> + Training: JsonObject? — opaque to FDP, round-tripped verbatim }
  class ScenarioHeaderJson { <<FDP — existing, the ONE reader / writer>> + "Training" in HasAny · Write · Read }
  class HeaderStepCatalog { <<Hrot.Training — NEW, read-only content>> scenariosRoot · macrosRoot · Step(plan, step) → StepInfo · Scenario(path) → ScenarioInfo · rebuilt when asked after a change (mtime) }
  class TrainingBlocks { <<Hrot.Training — NEW>> ScenarioTraining: Version, Area, Level, Kind, Debrief, Role, Start, Evaluation, TimeLimitSeconds · MacroTraining: Root, Indicators · parsed from the header's Training node }
  class CompositeStepCatalog { <<Hrot.Training — NEW>> first catalogue that knows the step wins }
  class InMemoryStepCatalog { <<built — UseDevCatalogue's fallback until N-1…N-4 exist>> }
  class IStepCatalog { <<built>> }
  HeaderStepCatalog ..|> IStepCatalog
  CompositeStepCatalog ..|> IStepCatalog
  CompositeStepCatalog --> HeaderStepCatalog : first
  CompositeStepCatalog --> InMemoryStepCatalog : fallback (temporary)
  HeaderStepCatalog ..> TrainingBlocks
  ScenarioHeaderJson ..> ScenarioHeader
```

*What the picture shows that prose hid: FDP only CARRIES the block (it never interprets training), and the service only READS headers (it never writes
content) — so the block has one writer (the scenario's author, through `ScenarioHeaderJson`) and one interpreter (`TrainingBlocks`), and the temporary dev
catalogue survives only as the LAST fallback until the navigation scenarios can be authored.*

| # | decision | why |
|---|---|---|
| HB-1 | ⭐⭐⭐ **`ScenarioHeader.Training` is a `JsonObject?`** round-tripped verbatim by `ScenarioHeaderJson` (key `"Training"`, like `Presets`' args); FDP never interprets it | §3 (*"read and written by `ScenarioHeaderJson`"*); Fdp.Toolkits must not know training types |
| HB-2 | ⭐⭐ **`TrainingBlocks`** (Hrot.Training) parses the scenario block and the macro block; a missing required field (`area`, `level`, `kind`, `evaluation` — the role / start checks need the spawn, H-3) is a refusal naming the file and field | §10's validator table, the part that needs no world |
| HB-3 | ⭐⭐ **`HeaderStepCatalog`** maps a plan step's `run.scenario` path to `<scenariosRoot>/<path>/scenario.json`, reads its header's `Training`, finds the evaluation entity (`Training.evaluation`, an entity key) and its `library`, reads that macro folder's `Default.json` header `Training.indicators[].skill` ⇒ `StepInfo{Area, Level, Kind, Skills}`; `ScenarioInfo` adds title (the scenario's `Description` What line), indicators and the content hash (sha256 of the scenario.json bytes, `sha256:<hex>`). Re-read when a file's write time changes | G-2, G-5c, §17 `contentHash` |
| HB-4 | ⭐ **`CompositeStepCatalog(header, dev)`**: the header catalogue first, the dev one as the fallback; `TrainingHost` composes it. ⛔ The dev fallback is REMOVED with the four navigation scenarios (after H-3) | keeps `tr-harness-smoke` and offers working without pretending the scenarios exist |
| HB-5 | ⭐ **`HeaderStepCatalog.cs` joins `Store_OnlyTheStoreTouchesFiles`' allow-list** — it reads CONTENT (never the training store), exactly as §9 G-2 rules | the rail's purpose is the store's single writer, not "no IO" |

**The rails:** `ScenarioHeader_TrainingRoundTrips` (FDP: a header with a `Training` object writes and reads back byte-equal; a header without one is unchanged —
in the existing `ScenarioHeaderJson` suite) · `HeaderCatalog_ReadsAStep` (a temp scenarios + macros tree: the step's area / level / kind / skills / hash) ·
`HeaderCatalog_RefusesABadBlock` (a missing `area` named with the file) · `HeaderCatalog_SeesAnEdit` (a changed header re-read) · `CompositeCatalog_FallsBack`.

## 28. The PER-INSTANCE close — `EvaluationClose` and `PhaseOf(world, self)`, READY-TO-BUILD *(CE-4742 — TDR-4, V-1, V-7)*

⭐ An evaluation macro INSTANCE (one trainee's standards, one course) closes on its own while the exercise keeps running; every objective asks "am I closing?"
through ONE routine that knows its instance. ⚠ `EpisodeResult` (an episode's own phase, V-2) is CE-4741's; it joins the same routine there.

**INVENTORY (§28):** `FDP/Toolkits/Fdp.Toolkits/ScenarioRules/ExerciseResult.cs:47` (`PhaseOf(world)` — a QUERY per call) · its nine objective readers:
`ObjectiveHost.cs:98, :153`, `RuleCadence.cs:98`, `TriggerBehavior.cs:234`, `BountyBehavior.cs:58, :91`, `BestBehavior.cs:60, :77`,
`MemberEvaluationBehavior.cs:140` (the presentation readers — `InstructorEnd`, `RunModeTypes`, `MissionSummaryModel` — are about the EXERCISE and stay on
`PhaseOf(world)`) · `FDP/Toolkits/Fdp.Toolkits/Scenario/Macros/MacroTypes.cs:56` ⭐ **`MacroOrigin { Instance }` on every expanded child** (`MacroExpander.cs`
`PerChild`) — the link to its instance already exists · `RuleControl.cs:7` `RuleRequest` (no `Close`) · CE-3448's serial `RuleAfterPhase` (how a rule writes
another entity) · Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class EvaluationClose { <<NEW, unmanaged, recorded>> Phase: ExercisePhase · Reason: FixedString64 · AtSimTime }
  class ExerciseResult { <<existing>> + PhaseOf(world, self) — the LATER of the exercise's phase and self's instance's EvaluationClose }
  class ClosePhaseIndex { <<NEW — serial pre-pass, per tick>> the exercise phase (cached once) · instance → its EvaluationClose phase (only closing instances) · reused buffers, 0 B }
  class MacroOrigin { <<existing>> Instance }
  class RuleRequest { <<existing enum>> + Close = 7 (targets an evaluation instance) }
  class CloseInstance { <<NEW — serial, RuleAfterPhase>> writes EvaluationClose Closing on the instance AND its nested instances }
  ExerciseResult ..> ClosePhaseIndex
  ClosePhaseIndex ..> EvaluationClose
  ExerciseResult ..> MacroOrigin : self's own component
  RuleRequest ..> CloseInstance
  CloseInstance ..> EvaluationClose
```

*What the picture shows that prose hid: an objective reads only its OWN `MacroOrigin` and a table built before the phase — never another entity's component —
so the per-instance close keeps the parallel rule; and writing the close onto the nested instances at close time keeps the lookup ONE hop deep.*

| # | decision | why |
|---|---|---|
| PC-1 | ⭐⭐⭐ **`EvaluationClose {Phase, Reason, AtSimTime}`** (unmanaged, recorded, replicated with the instance) on an evaluation macro instance; absent = Running | TDR-4 |
| PC-2 | ⭐⭐⭐ **`ExerciseResult.PhaseOf(world, self)`** = the later of the exercise's phase and the phase of the instance in self's `MacroOrigin` (via the index); an entity with no `MacroOrigin` gets the exercise's. The nine objective readers call it with `self`; ⭐ the exercise closing therefore closes EVERY instance with no extra step (TDR-4's last sentence) | V-1; one routine |
| PC-3 | ⭐⭐⭐ **`ClosePhaseIndex`** is built in the serial pre-pass each tick (the exercise phase read ONCE; the instances carrying `EvaluationClose` ≠ Running, into a reused table); `PhaseOf(world, self)` is a lookup — 0 B per steady tick, no query per call | V-7, R-2084; and the old per-call query disappears for every scenario |
| PC-4 | ⭐⭐ **`RuleRequest.Close = 7`** aimed at an instance; it is applied SERIALLY (the `RuleAfterPhase` path CE-3448 uses for another entity's write): `EvaluationClose = Closing` on the instance and every instance nested in it (their `MacroOrigin` chain), then the objectives close themselves on their next tick by their kind's rule; when the instance's root has closed, `Phase = Ended` | TDR-4; the parallel rule (write another entity by command); one-hop lookup |
| PC-5 | ⭐ **a scenario with no instances or closes behaves exactly as today** (every existing objective scenario's golden unchanged) | the global path is the same value, now cached |

**The rails:** `PhaseOf_Self_FollowsItsInstance` (two instances, one closed: its objectives read Closing, the other's Running, the exercise Running) ·
`PhaseOf_ExerciseClosing_ClosesEveryInstance` · `CloseRequest_ClosesNestedInstances` · `PhaseOf_ZeroAllocation` (300 steady ticks, 0 B) · the objective
rails (`ObjectiveHost`, `MemberEvaluation`, triggers) under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` · `stepped-hash.py --threads 1,4,8`
on one objective scenario · two objective scenarios' goldens SAME. ⚠ `tr-episode-per-instance-close` / `tr-exercise-end` need the `episode` do-row —
they land with CE-4741.

⭐ **§26 AS BUILT (`2026-11-29`, `af1d206dfa`)** — EP-1 in `MacroInsertion.Request` (self's own `EpisodeTag` into the instance's creation components — a read
of SELF only); EP-2 in `Hrot.Common/Macros/MacroExpansionSystem.cs` (`EpisodeOf(instance)` passed to the expander at every expand / re-expand) and
`MacroExpander.cs` (`PerChild`: every child at every nesting level gets the tag in its CREATION components, next to `MacroOrigin`). Rails
`InsertedMacro_CarriesTheEpisode`, `InsertedMacro_WithoutAnEpisode_Unchanged` in the feature's own `MacroExpanderTests` — the class 21 / 0 plain AND under
`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`. Red-proved (by the coordinator after a container restart lost the worker's report): EP-2
disabled ⇒ `InsertedMacro_CarriesTheEpisode` red, the no-episode rail green. ⚠ `tr-episode-macro-tag` lands with CE-4741 (the `episode` do-row).

⭐ **§27 AS BUILT (`2026-11-30`, `6679927556`)** — `ScenarioHeader.Training` round-tripped by `ScenarioHeaderJson` (rail `ScenarioHeader_TrainingRoundTrips`
in the existing `ScenarioPresetsHeaderTests`, 4 / 0); `TrainingBlocks`, `HeaderStepCatalog`, `CompositeStepCatalog`; `TrainingHost` composes
`CompositeStepCatalog(Headers, the dev catalogue)` (`TrainingHost.Headers` / `.Catalogue`). Rails `CatalogRails` (4) + Training 62 / 0; `tr-harness-smoke`
PASS (dev fallback). Red-proved: the `"Training"` write dropped · the catalogue cache ignoring the file stamp. ⚠ **Deviations — two correct the design:**
① ⛔ a macro's file is `<library>/Default/scenario.json` (a macro is a scenario folder), NOT `<library>/Default.json` — the catalogue reads the folder form
(and accepts the file form) ② ⛔ `library` is NAS-relative and already starts with `macros/` (e.g. `macros/evaluation/infantry`) — stripped before joining
`macrosRoot` ③ `Step(plan, step)` gets the step's scenario path through a `Func` the host passes (it reads the store's plan) — the catalogue never touches
the store ④ `IStepCatalog` returns null on a bad block (so the composite falls back); the sentence naming file + field is on `HeaderStepCatalog.Resolve(path)`
⑤ an entity key `@TraineeEvaluation` = the entity whose `RefKey.Value` is `TraineeEvaluation` (learned from `scenarios/showcases/player-station`) ⑥ title =
the description's What sentence (≤ 80 chars); `IndicatorInfo.Name` = `name` or `id`; `Pass` = `pass` or empty ⑦ keys read case-insensitively.

⭐ **§28 AS BUILT (`2026-11-30`, `6a02f65211`)** — `FDP/Toolkits/Fdp.Toolkits/ScenarioRules/EvaluationClose.cs` (`EvaluationClose` id **492**, `InstanceClose`
Close + Settle, `ClosePhaseIndex`); `ExerciseResult.PhaseOf(world, self)`; `RuleRequest.Close = 7`; ⭐ the index is built in
`BrainPhase.PrepareToolkitFrame` (the serial pre-pass BOTH `BrainTickSystem.Prepare` sites run — every host), frozen inside a per-entity phase (as `RuleTree`),
rebuilt outside a phase only when invalidated (`EndExercise`, `InstanceClose.Close`). Rails (in `ScenarioRulesTests`): `PhaseOf_Self_FollowsItsInstance`,
`PhaseOf_ExerciseClosing_ClosesEveryInstance`, `CloseRequest_ClosesNestedInstances`, `PhaseOf_ZeroAllocation`; with the objective / macro / wire classes
196 / 0 plain AND under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`. `stepped-hash.py --threads 1,4,8` on `sr-objectives-march`: STATE EQUAL.
`player-station` PASS (no golden); `sr-objectives-march` PASS with a golden DIFFERENT — ⚠ the identical difference at the base commit (pre-existing,
CE-4757). Red-proved: the instance ignored · LINQ per call. ⚠ **Deviations, argued:** ① EIGHT readers move to `(world, self)`: `RuleCadence`'s
`RuleWakeSystem` watches the EXERCISE edge with no self — instead `Close` wakes every rule of the closed instance (`ObjectiveHost.CloseInstanceOf`) ② ⛔
`EvaluationClose` is recorded but NOT replicated (no descriptor / translator): only the owning node's objectives read it, like `RuleControl` — PC-1's
"replicated with the instance" is deferred until a replica needs it ③ `RuleRequest.Close` is written to any OBJECTIVE of the instance (an instance has no
brain); its own `MacroOrigin.Instance` names what closes ④ `Ended` = every non-trigger objective carrying the instance's `MacroOrigin` has closed (stands in
for "its root closed" — a composite closes after its children), checked in the pre-pass only while a close is open. ⚠ **Id 492**: the coordinator block
476–495 is FULL; 492 was held only by two TEST structs (`VariantFormsTests.PresetSpeed`, `TwoWorldsTests.TwUiOnly`) — no assembly registers both today; both
added to CE-4715; the block's exhaustion is a user decision (`DECISIONS_Coordinator.md` D-1).

## 29. CE-4741 measured — the episode ops are a CROSS-NODE change, PARKED for the user *(`2026-11-30`, D-2)*

⭐ A read-only sweep before designing CE-4741 (episode payload + two-step stop + the `episode` do-row) found it is far larger than its plan row (`RW-M`):

| measured | where |
|---|---|
| ⛔ **the editor has NO episode handler**: `EditorNodeBootstrapper.cs:352` passes `ScenarioHandlers = []`, which also suppresses the default `ReferenceEpisodeLoadHandler` (`NodeBootstrapper.cs:346-347`) ⇒ a StartEpisode in the editor is ACKed `Success, IsParticipating=false` and spawns NOTHING (`ClusterSlave.cs:~770`) | the deterministic editor tier cannot run an episode today |
| the only issuer is the cluster panel (`ClusterScenarioPanel.cs:982, :1009`); ⛔ no debug route, no `IClusterMasterControl` member, no do-row path | a test step needs a new facade method |
| start is validated as a SCENARIO episode: `ScenarioId` required (`ClusterOpRequestAdapter.cs:103`, `TransitionPlanner.cs:207`) + a mandatory `PrefetchScenario` step (`:213`) | a MACRO episode (course at a site) has no scenario id |
| the payload is hand-copied at three wire sites (`ClusterMaster.cs:1958`, `NodeOpMasterTranslator.cs:151` + `NodeEpisodePayloadDto` `OrchestrationPayloadDtos.cs:467`, `NodeOpSlaveTranslator.cs:243`) + `ClusterUiCache.cs:233`; the request DTO at six more (`ClusterOpEgressTranslator.cs:289`, `ClusterOpMasterTranslator.cs:198`, `ClusterOpRequestAdapter.cs:84`, `ClusterScenarioPanel.cs:194/:984/:1011`) | a positional record — every constructor site moves |
| stop is ONE destroy step in both handlers (`CgfEpisodeLoadHandler.cs:171-190`) — no "close, then despawn unless keep" precedent | V-5 / TDR-5 are new behaviour |
| ⛔ `EpisodeRecorderModule` is never started by the episode ops (`EcsRecordReplayController.StartEpisodeRecordingAsync` has NO production caller) | §15's episode recording is new wiring |
| ✅ a macro-instance `EntityCreationRequest` from a node handler DOES expand on the CGF node and the editor (`EntityCreationPack.cs:262`), and CE-4740 already tags its children | the course half is ready |

⇒ ⭐ **lean for the user (D-2):** split CE-4741 into ① a TRAINING episode handler registered on the editor and the CGF node (macro at a site, `EpisodeTag`, the CE-4740 path) ② the request / payload growth with a macro-episode validation rule (no scenario id, no prefetch) ③ the two-step stop folded onto §28's `EvaluationClose` (⭐ `EpisodeResult` = `EvaluationClose` on the course instance + an outcome field — ONE concept, and no new component id while D-1 is open) ④ the `episode` do-row through a new `IClusterMasterControl.ManageEpisode` ⑤ the episode recorder wiring. ⚠ P-8 (*"for the first tests, the scenario should be used, not episodes"*) argues it waits until navigation runs end to end.

## 30. The HTTP HOST and the REMOTE CLIENT, READY-TO-BUILD *(CE-4752)*

⭐ Trainee design §15 (`TrainingHttpHost`, `HttpTrainingServiceClient` in `Hrot.Training.Http`) + T-71 (ONE HTTP stack: `HttpListener`, as the debug API):
the same `ITrainingService` reached over JSON, so a remote station (a player node, a kiosk) and the in-process editor run the SAME contract suite.

**INVENTORY (§30):** `Hrot.Editor/DebugApi/DebugApiHost.cs:34` (`HttpListener` host — the precedent; ⚠ the runbook's trap: bind the `localhost` HOSTNAME,
`127.0.0.1` answers 404) · the built `ITrainingService` (15 calls, §21) and `TrainingServiceContract` (the abstract suite, §23 SV-8) · §6's route table ·
§12 A-1 (a refusal is a value) / A-3 (`Unavailable` when the server cannot be reached — the spool takes over, §25) · Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class ITrainingService { <<Contracts>> }
  class TrainingHttpHost { <<Hrot.Training.Http>> HttpListener on a given prefix · each route → one ITrainingService call · the Result JSON back (200) · Start / Stop }
  class HttpTrainingServiceClient { <<Hrot.Training.Http>> HttpClient · each call → one route · a transport failure ⇒ Refusal Unavailable }
  class TrainingServiceContract { <<built — abstract suite>> }
  class HttpTrainingServiceContract { <<Tests — NEW>> embedded service behind a TrainingHttpHost on localhost + the client }
  TrainingHttpHost --> ITrainingService : wraps ANY implementation
  HttpTrainingServiceClient ..|> ITrainingService
  HttpTrainingServiceClient ..> TrainingHttpHost : HTTP JSON
  HttpTrainingServiceContract --|> TrainingServiceContract
```

*What the picture shows that prose hid: the host wraps the INTERFACE, not the core — so `Hrot.Training.Http` needs only the contracts, a player node can carry
the client without the store or the rules, and the contract suite proves the wire adds nothing and loses nothing.*

| # | decision | why |
|---|---|---|
| HT-1 | ⭐⭐⭐ **`Hrot/Subsystems/Training/Hrot.Training.Http`** (references `Hrot.Training.Contracts` ONLY): `TrainingHttpHost(ITrainingService, prefix)` + `HttpTrainingServiceClient(Uri, HttpClient?)` | trainee design §15; a client without the core |
| HT-2 | ⭐⭐ **the routes** (§6, completed for the 15 calls): `POST /api/v1/sessions` · `DELETE /api/v1/sessions/current` · `GET /api/v1/me/areas` · `GET /api/v1/me/areas/{area}/offer` · `POST /api/v1/me/briefing` {step} · `POST /api/v1/attempts` {step, run, id} · `POST /api/v1/attempts/preview` {draft} · `PUT /api/v1/attempts/{id}` {draft} · `GET /api/v1/me/progress` · `GET /api/v1/me/history?area&fromUtc&toUtc&grain` · `POST /api/v1/checkins` {request} · `GET /api/v1/stations/{station}/checkin?waitSeconds=n` (long poll) · `POST /api/v1/checkins/{id}/checkout` {reason} · `GET /api/v1/checkins/{id}?station=` (validate) · `POST /api/v1/checkins/{id}/departure` {reason}; the session token travels as `Authorization: Bearer <token>` | §6, stations §10 |
| HT-3 | ⭐⭐⭐ **the body is the `Result<T>` JSON (`TrainingJson`), status 200 for BOTH a value and a refusal** (a refusal is a value, A-1); 400 only for a malformed request; the client turns a connection failure, a timeout or a 5xx into `Refusal(Unavailable, "The training server cannot be reached.")` | A-1, A-3; the spool keys on `Unavailable` |
| HT-4 | ⭐ **the long poll**: `WaitCheckIn` holds the request up to `waitSeconds` (default 25) and answers 204 when nothing came; the client loops until a check-in or its token is cancelled | stations §10.4 |
| HT-5 | ⚠ **no authentication beyond the session token in v1**: the check-in and server calls are open on the closed exercise LAN (Q-24); an instructor / kiosk credential arrives with the web app's instructor log-in (CE-4753) | said, not hidden |
| HT-6 | ⭐ **not composed into a host yet**: `Hrot.TrainingServer` and the editor's optional API port come with CE-4753 (the web app is served by the same host) | one item at a time |

**The rails:** `HttpTrainingServiceContract` (the WHOLE abstract suite through host + client on `http://localhost:<free port>/`) · `Http_NoServer_IsUnavailable` ·
`Http_RefusalIsAValue` (a wrong PIN over HTTP is a 200 with the refusal) · `Http_WaitCheckIn_LongPolls` · `Http_Json_Invariant` (under cs-CZ, no decimal comma
on the wire).

⭐ **§30 AS BUILT (`2026-11-30`, `f2ef995986`)** — `Hrot.Training.Http` (`Wire.cs` — the routes and bodies both halves share, `TrainingHttpHost`,
`HttpTrainingServiceClient`; references the contracts only). Routes exactly HT-2 (status 200 value or refusal · 400 malformed · 404 unknown route · 500 a
bug; `waitSeconds` default 25, clamped to 60). Rails: `HttpTrainingServiceContract` (the WHOLE abstract suite through host + client), `Http_NoServer_IsUnavailable`,
`Http_RefusalIsAValue` (+ the raw wire: wrong PIN 200 + refusal · bad JSON 400 · unknown route 404 · no token 200 + `SessionExpired`), `Http_WaitCheckIn_LongPolls`,
`Http_Json_Invariant` (cs-CZ: `0.9` on the wire) — Training 67 / 0. Red-proved: the Bearer header dropped · the transport exception rethrown. ⚠
**Deviations:** a 4xx ⇒ `InvalidInput` (a client bug — never `Unavailable`, which would make the spool retry forever); a non-JSON body ⇒ `Unavailable` (not
our server); a session call without a token reaches the service as an empty token (refused `SessionExpired` — a value); the client's `WaitSeconds` is
settable. ⛔ **Review finding, fixed next:** a check-in handed to a long poll whose client had gone was marked delivered and never re-offered (`WaitCheckIn`
handed each out ONCE, §21 as-built ⑤) ⇒ `WaitCheckIn` takes a CURSOR (`after` = the last check-in the station saw) and the service keeps no delivered state —
a lost answer is simply delivered again. ⛔ SUPERSEDES §21 as-built ⑤.

## 31. Per-trainee evaluation — `members: "trainees"`, `args`, `at: self`, and `CloseFor`, READY-TO-BUILD *(CE-4743 part 1 — the SCENARIO path; G-5b, TDR-6)*

⭐ Each spawned trainee gets HIS evaluation instance (G-5): `MemberEvaluation` learns a third member mode (every man carrying `TraineeOf`, backend's H-3), its
macro takes authored args and the member's own pose, and backend's station-loss path gets the call that closes HIS instance (promised in
`NOTE_Coordinator_To_Backend_Training_H3_Reply.md`). ⚠ The EPISODE subject modes (`trainees` minus site-placed, `site` — TDR-7) and `EpisodeResult` wait for D-2.

**INVENTORY (§31):** `Hrot.AI.Behaviors/Brains/Objectives/MemberEvaluationBehavior.cs` (`Members` 0 roster / 1 side, `:55`; the parse check `:76`; the per-member
insertion `:130-176` — args `{subject, parent}` hard-coded, inserted at the PARENT's position with heading 0; the side census through per-thread scratch,
`:123-125`, CE-4473) · `ObjectiveCensus.MenOfSide` · `TraineeOf` (`FDP/Toolkits/Fdp.Toolkits/Gameplay/TraineeOf.cs`, id 294 — written ONLY by the deploy
server at creation ⇒ nobody writes it in the brain phase: a stable declared read) · `MacroInsertion.Request(..., at, heading, argsJson, salt: <member nid>)` (the
instance GUID is derived from the inserter + the salt) · §28's `InstanceClose.Close` · Coverage could not be checked.

| # | decision | why |
|---|---|---|
| MT-1 | ⭐⭐⭐ **`members: "trainees"`** (`Members = 2`): every man carrying `TraineeOf` (a census helper `ObjectiveCensus.Trainees(world, list)`, per-thread scratch as the side census); no `subject` needed; a trainee who appears later is served on the next tick, as today's late members are | G-5b; the AI men of his side get no evaluation |
| MT-2 | ⭐⭐ **`args`** (an authored object) is merged with `{subject, parent}`; an authored `subject` / `parent` is a parse problem (they are the member's and the evaluation's) | TDR-6 (`MemberEvaluationBehavior.cs:196-202` hard-coded them) |
| MT-3 | ⭐⭐ **`at: "self"`**: the macro is inserted at the MEMBER's position and heading; absent = today's (the parent's position, heading 0) | TDR-6 — a course laid out around the trainee |
| MT-4 | ⭐⭐ **`TraineeEvaluation.CloseFor(world, traineeMan, reason)`** — resolves the instance this evaluation inserted for that member (the derived GUID: the evaluation's own + the member's network id) and closes it through `InstanceClose.Close` (serial — the caller is backend's `NodeDeparted` handling, outside the brain phase); no instance ⇒ false | the H-3 reply; one close path (§28) |
| MT-5 | ⭐ **a scenario without `trainees` is unchanged** (roster / side identical, every existing `MemberEvaluation` golden SAME) | no behaviour change outside training |

**The rails** (in `MemberEvaluation`'s OWN suite): `Trainees_ServesOnlyTraineeOfMen` · `Trainees_LateTraineeIsServed` · `Args_MergedWithSubjectAndParent` (+ a
reserved key refused at parse) · `AtSelf_UsesTheMembersPose` · `CloseFor_ClosesHisInstanceOnly` — plain AND under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1
HROT_WORLD_GUARD=1` · a `MemberEvaluation` scenario's golden SAME (`player-station`'s checks pass) · `stepped-hash.py --threads 1,4,8` on it.

⭐ **§31 AS BUILT (`2026-11-30`, `56f6d4ddbd`)** — `MemberEvaluationBehavior` (`Members = 2` trainees, an `AtSelf` byte, authored `args` as item 1 of its
`ActionArgs`), `ObjectiveCensus.Trainees` (every entity with `TraineeOf` + `SimTransform`), `TraineeOf` declared a read in `AiBrainReads`, the DTO's `args` / `at`;
⭐ `Hrot.AI.Behaviors/Brains/Objectives/TraineeEvaluation.cs` `CloseFor(world, traineeMan, reason)`. Rails (in `ScenarioRulesTests`): the five §31 rails; with the
objective / macro / read-check classes 185 / 0 plain AND under the parallel env; `player-station` PASS, `showcase-crossfire` PASS; `stepped-hash.py --threads
1,4,8` on `player-station`: STATE EQUAL. Red-proved: trainees = the whole side · `CloseFor` closing the first instance found. ⚠ **Deviations:** ① the code
ALREADY inserted at the MEMBER's position (heading 0) — §31's "the parent's position" was wrong; `at: "self"` adds the member's HEADING ② ⭐ `CloseFor` finds
HIS instances by their `subject` arg = his `EntityGuid` (the derived GUID includes the insertion TICK, unknowable later) and closes each through
`InstanceClose.Close` (nested ones with it) ③ the census has NO `IsMan` filter — a downed trainee still owns his instance ④ `CloseFor` allocates — serial callers
only (MT-4). ⚠ No `MemberEvaluation` scenario carries a golden (searched `scenarios/**`, `macros/**`) — MT-5 rests on the 185 rails and the two passing scenarios.

## 32. The station flow, part A — a TRAINING SEAT in the editor, READY-TO-BUILD *(CE-4726a; stations §19 TST-7)*

⭐ CE-4726 (the self-training station flow) splits in three: **A** a seat — one deploy client per station in the editor (this section) · **B** the flow's state
machine over the service, the seat, the load and the debrief · **C** the flow's debug routes (D-1) and the flow do-rows (FS-G1 part 2) with `tr-nav-go` /
`tr-nav-give-up`. ⭐ It is on BOTH lanes' critical path: in the editor tier a trainee is spawned ONLY through a deploy client, and the editor has none.

**INVENTORY (§32):** `Hrot.Gameplay/DeployFlowSystem.cs:42` (the deploy client; `RequestTraining(side, roleNetId, pointNetId, trainee, checkIn, devices, kit)`
`:203`, `RequestCabin` `:222`, `Leave` `:138`; it POSSESSES the spawned man itself through its environment, `:443-452`) — composed in production ONLY by
`GameplayClientPack.cs:36` on the Player host · `EditorNodeBootstrapper.cs:300` (the editor composes the SERVER: `GameplayServerPack(local: true, training:
TrainingGate)`) · `Hrot.Gameplay/LocalGameplayHub.cs:16` (the editor's in-process wire, Player Join §12 / Q114 ✅) · ⭐ the seat RECIPE exists only in a test:
`Hrot.Editor.Tests/TheEditorServesSeatsTests.cs:155-168` (`hub.ClientEnd()` + `DeployFlowSystem(register: false)` + `PlayerSlotReaderSystem` + `EntityOrders
{Station}`; its doc: *"a gateway seat as the gateway will make it"*) · `Hrot.Gameplay/TrainingGate.cs:35` `Bind(stationNodeId, stationId)` — no production caller ·
the scripted stations possess through their own `EntityOrders` (`DebugApiService.Panels.cs:160-187`) · Player Join §12.3 (the gateway-seat sequence) ·
Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class LocalSeat { <<NEW, Hrot.Gameplay — the ONE seat recipe>> Create(world, map, geo, StationId) · End · Flow · Slots · Orders · Tick() · Dispose (leaves) }
  class DeployFlowSystem { <<existing>> register: false — ticked by its owner }
  class LocalGameplayHub { <<existing>> ClientEnd() }
  class EntityOrders { <<existing>> Station = the seat's }
  class TrainingSeats { <<NEW, Hrot.Editor>> one LocalSeat per training station n (StationId.Of(node, n − 1)) · Bind(n, stationsJsonId) on the TrainingGate · Tick() each editor frame }
  class TrainingGate { <<existing>> Bind }
  LocalSeat *-- DeployFlowSystem
  LocalSeat ..> LocalGameplayHub
  LocalSeat *-- EntityOrders
  TrainingSeats *-- LocalSeat
  TrainingSeats ..> TrainingGate : Bind
```

*What the picture shows that prose hid: the seat is ONE recipe (`LocalSeat`) that the editor test, a future gateway and the training flow all build — today it
lives only in a test, which is exactly the duplicate-in-waiting ruling 9 forbids; the training flow only OWNS seats and binds them to their station ids.*

| # | decision | why |
|---|---|---|
| SE-1 | ⭐⭐⭐ **`Hrot.Gameplay.LocalSeat`** = the test recipe moved to production (client end + `register: false` flow + slot reader + the seat's `EntityOrders`, possess through them); `TheEditorServesSeatsTests` uses it | ruling 9 — one recipe for the test, the gateway, the training flow |
| SE-2 | ⭐⭐ **`TrainingSeats`** (editor): a `LocalSeat` per training station n, created on first use; `TrainingGate.Bind(StationId.Of(node, n − 1), <stations.json id>)` so the server maps that seat to its station; ticked from the editor's main `Update` (`EditorSubsystem.cs:3252`), as the film director is | TST-7; the gate's `Bind` finally has its production caller |
| SE-3 | ⭐⭐ **a seat's possess IS the deploy flow's** — a trainee spawned through `RequestTraining` is possessed by his seat (`AwaitPossession`); the scripted station n then DRIVES that man (control / body / view through `ScriptedStationAt(n)`, same station id) without possessing again | one possession route per station; no race between two possessors |
| SE-4 | ⭐ **every verify run starts with no seats** (created on first use, disposed — `Leave` — at the run's end, like the run's training host, TG-5) | runs never share a seat |

**The rails:** `LocalSeat_IsTheTestsRecipe` (`TheEditorServesSeatsTests` green on `LocalSeat`) · `TrainingSeat_SpawnsATraineeWithTraineeOf` (an editor, a checked-in
dev trainee, `RequestTraining` through seat 1 ⇒ a man with `TraineeOf {traineeKey, checkIn}`, possessed by station 1) · `TrainingSeat_BindsItsStation` (the
server maps seat n to its `stations.json` id) · `TrainingSeats_StartFreshPerRun`.

⭐ **§32 AS BUILT (`2026-11-30`, `fa229ddd99`)** — `Hrot.Gameplay/LocalSeat.cs` (the ONE seat recipe; `TheEditorServesSeatsTests` now builds on it, assertions
unchanged) · `Hrot.Editor/Director/TrainingSeats.cs` (`StationOf(n)` = `StationId.Of(node, n − 1)`, `Bind(n, stationsJsonId)` — the caller's mapping, `SeatOf(n)`
on first use, `Tick()`, `Reset()` disposes + unbinds) · `EditorSubsystem.TrainingSeats`, ticked from `Update` beside the director (on a staged editor posted to
the SIM thread, `PostToSim`, so the flow runs on the node world's own thread) · the verify run's `BeginTrainingRun` / `EndTrainingRun` reset the seats ·
⭐ `ScriptedStation.Adopt(networkId)` — the scripted station n takes the seat's man as its body WITHOUT possessing (SE-3). Rails (`TheTrainingSeatsTests`):
`LocalSeat_IsTheTestsRecipe`, `TrainingSeat_SpawnsATraineeWithTraineeOf` (check-in at `desk-01` from the seeded `stations.json`, `RequestTraining` on an authored
`DeployRole` + `SpawnArea` ⇒ Playing, `TraineeOf {dev-trainee-1, checkIn}`, held by the seat's station), `TrainingSeat_BindsItsStation`,
`TrainingSeats_StartFreshPerRun`, the SE-3 drive rail (the adopted man walks 12 m, no second "Take control", still held by the seat) — with the seats / routes /
`ScenarioChecksTests` classes 57 / 0; Training 94 / 0; `tr-harness-smoke`, `sr-two-stations` PASS, goldens SAME. Red-proved: no `Bind` · `Reset` not disposing.
⭐ **Ruled (coordinator, consistent with Scenario Regression §12 ST2-3): seat n ≡ scripted station n ≡ station index n − 1 — seat 1 IS the editor's own station
(index 0)**: on a self-training editor the person at the screen is the trainee at station 1; extra trainees take seats 2…8. ⚠ `LocalSeat` reports gate open /
live / server present (the all-in-one editor); a networked gateway passes its own. ⚠ The staged-editor `PostToSim` path has no rail (the headless editor is not
staged).

## 33. The station flow, part B — the STATE MACHINE, READY-TO-BUILD *(CE-4726b; trainee design §23.2, stations §10 / §19)*

⭐ One `TrainingFlow` per training station (seat n, §32) drives the service, the seat, the load and the debrief. TWO modes share it: **self-training** (the
trainee logs in at the station and picks steps — trainee design §23.2) and **instructor-led** (an outside check-in arrives for the station; when the
instructor's scenario is Live the flow spawns him — stations §10.4, §19 TST-7). ⭐ The second is what every check-in / device / cabin scenario needs.

**INVENTORY (§33):** §32's `LocalSeat` / `TrainingSeats` (`RequestTraining(side, roleNetId, pointNetId, trainee, checkIn, devices, kit)`; the seat possesses) · the
editor's load / unload / state (`DebugApiService.LoadScenarioLive` `:1497` — mints a fresh `ExerciseId` `:1494`; `EditorDirector.StopLive` `:256`;
`IsOperatingLive` `:254`) · `ExerciseResult.PhaseOf(world)` · `TraineeDebrief.Build` / `.Roots` (`Hrot.Presentation/Rules/TraineeDebrief.cs:48-59`, headless) over
`RulesReader.Read(world)` · the spool (§25) over the editor's service · the header `Training` block's `role` / `start` / `evaluation` (§27) · `TraineeOf` (H-3) ·
`TraineeEvaluation` (§31) · ⛔ no `ScenarioSession` load counter (the run id comes from the load's `ExerciseId`) · Coverage could not be checked.

```mermaid
stateDiagram-v2
  [*] --> Idle
  Idle --> Choosing : self — LogIn accepted
  Choosing --> Briefing : choose(step)
  Briefing --> Choosing : back
  Briefing --> Loading : start — load the step's scenario Live
  Idle --> WaitingLive : instructor-led — a check-in for this station (WaitCheckIn cursor)
  WaitingLive --> Spawning : the scenario is Live
  Loading --> Spawning : OperatingLive
  Spawning --> Running : the seat is Playing — StartAttempt(run scn-ExerciseId, att-station-seq)
  Spawning --> Briefing : refused / load failed — nothing started
  Running --> Debriefing : ExerciseResult Ended · giveUp (Aborted) · any death of his man (§45 L-6: the scenario path ends at any death)
  Debriefing --> Saving : closeDebrief — the draft from HIS member root
  Saving --> Unloading : self — spooled (sent or kept)
  Saving --> Idle : instructor-led — spooled · the station waits for the next check-in
  Unloading --> Choosing : next / back
  Choosing --> Idle : logOut
```

*What the picture shows that prose hid: the two modes differ only in how the trainee ARRIVES (a log-in and a choice, or a check-in while the instructor's
scenario runs) and who UNLOADS; spawning, running, the verdict and saving are one path — so the group exercise and self-training cannot drift apart.*

| # | decision | why |
|---|---|---|
| FL-1 | ⭐⭐⭐ **`TrainingFlow`** (Hrot.Editor, one per station, ticked with its seat from `TrainingSeats.Tick`): the states above; every service call is a task POLLED in the tick (§12 A-2), never awaited on the frame; one pending call at a time | §12 A-2; the hot-path rule |
| FL-2 | ⭐⭐ **the spawn**: role + point from the step's header `Training` block (`role` → the scenario's `DeployRole` of that name; `start` → the entity key's `SpawnArea`) in self-training; from the check-in's `role` / `spawn` (stations §10.1) or the scenario's training block in instructor-led; `RequestTraining(side of the role, role, point, trainee key, check-in id, devices from the check-in's replicas, kit)` | TST-1 / TST-2 / TST-7; the server stamps `TraineeOf` |
| FL-3 | ⭐⭐ **the run id** = `scn-<ExerciseId>` of the Live load (⛔ no `ScenarioSession` counter exists); the attempt id = `att-<station id>-<seq>` minted by the flow; `StartAttempt(session, step, ScenarioRunStamp(runId, the catalogue's ContentRef), attemptId)` when the seat reaches Playing (the attempt starts with the BODY, G-4b) | §18.1, TDR-1 |
| FL-4 | ⭐⭐ **the verdict**: on `ExerciseResult` Ended, the flow reads HIS member root (`TraineeDebrief.Roots` filtered to the evaluation's instance whose subject is his man — §31) and builds the `AttemptDraft` (outcome Go = root Achieved, NoGo otherwise; the indicators from the macro block's indicator ids → their objectives' `ObjectiveStatus`); `giveUp` ⇒ Aborted "gave up"; recorded through the SPOOL | T-55, §5.6, §25 |
| FL-5 | ⭐ **unload** in self-training = `StopLive` after saving; in instructor-led the instructor owns the world — the flow only checks the trainee out (`Leave` — TST-6 despawn) when the check-in closes | the world's owner unloads it |
| FL-6 | ⭐ **one flow ⇄ one station ⇄ one session at a time**; a second check-in for a busy station waits (the cursor) | G-8; stations E-27 |

**The rails** (Hrot.Editor.Tests, a real headless editor): `Flow_InstructorLed_SpawnsOnCheckIn` (a scenario Live with a trainee `DeployRole` + `SpawnArea`, a
`checkIn` for station 1 ⇒ the flow spawns him: `TraineeOf`, possessed by station 1, an attempt started) · `Flow_Self_LoginChooseStartRun` (log in dev-trainee-1,
choose a step whose scenario carries a `Training` block, start ⇒ Live, spawned, attempt started) · `Flow_GiveUp_RecordsAborted` · `Flow_Ended_RecordsHisVerdict`
(the member root's state ⇒ the recorded outcome) · `Flow_RunId_IsTheLoadsExercise` · `Flow_ZeroAllocationWhileWaiting` (300 idle ticks, 0 B).

⭐ **§33 AS BUILT (`2026-11-30`, `0f0df129f0`)** — `Hrot.Editor/Director/TrainingFlow.cs` (the states as drawn; one pending service call polled per tick + its own
check-in long poll; `Snapshot()` = state, mode, station, check-in, session, trainee, scenario, run id, attempt id, last refusal, verdict) · `TrainingSeats.FlowOf(n)`
(the station must be bound) / `ExistingFlow(n)`, flows ticked after their seat, disposed in `Reset` · the spooled service (spool under
`nodes/node-<N>/training-spool/own`; a verify run's host gets `training-spool/run-<guid>`) · `MacroTraining.Keys` (RefKey → the macro's entity id). The run id
is `scn-<ExerciseId>` read from the node's `ClusterSlave.View` (a self-training load mints its own intent and waits for `View.ExerciseId` to match); Ended =
`ExerciseResult.PhaseOf(nodeWorld)`; a load failure from `View.OutcomeOf(requestId)`. Test content: `scenarios/tests/tr-flow-nav` (header `training` block,
`DeployRole` Trainee, point `SpawnArea` @Start, `MemberEvaluation` members: trainees + at: self, an end trigger at 25 s) and `macros/test/tr-flow-eval`
(`Training` block, `WeightedMean` Course ⊃ `ReachArea` Reach). Rails `TheTrainingFlowTests` 6 (instructor-led spawn, self login→choose→start→run, give up ⇒
Aborted, Ended ⇒ HIS verdict, run id = the load's exercise, 0 B while waiting) — with seats / routes / `ScenarioChecksTests` 63 / 0; Training 94 / 0;
`tr-harness-smoke`, `sr-two-stations` PASS, goldens SAME. Red-proved: the check-in ignored · the root of no-one recorded. ⚠ **Deviations, argued:** ① the
attempt id is `att-<station>-<yyMMddHHmmss of the training clock>-<seq>` (the flow's counter restarts with the editor, the store does not) ② self-training makes
its OWN check-in at start (the deploy server spawns only a confirmed check-in; log-out checks out) ③ instructor-led finds the step as the trainee's plan step
whose scenario is the one loaded (a check-in names no step); none ⇒ a free exercise, no attempt ④ ⛔ **no devices are passed from the check-in's replicas to
`RequestTraining` yet** — follow-up (the replicas → `DeployDeviceWire` mapping) ⑤ `CloseDebrief` stays explicit (part C) ⑥ the self-training flow `Leave`s its
seat before unloading (the seat's environment always reports Live, §32) ⑦ the instructor-led check-out path is built without a rail. ⚠ `Phase2ConventionTests`
also scans the git-IGNORED scratch NAS `data/shared/` (made by an earlier run) — an environment artifact, not this change.

## 34. The station flow, part C — its routes and do-rows, the navigation scenarios, READY-TO-BUILD *(CE-4726c + CE-4725 part 2)*

⭐ Closes stage 4's machinery: the flow is DRIVEN from outside the same way a screen drives it (D-1, §7), the scenario grammar can say every flow step
(FS-G1 part 2), and the four navigation scenarios exist — so the temporary dev catalogue goes.

**INVENTORY (§34):** the built `TrainingFlow` + `Snapshot()` (§33) · `TrainingSeats.Bind` / `FlowOf` (§32) · the reserved flow do-rows refused with *"lands with
CE-4726"* (`ScenarioChecks.cs:444-451`) · the `on: training` cue (Scenario Regression §13 TG-3) · the debug routes `/training/clock`, `/training/store/*`
(§24) · `TrainingHost.UseDevCatalogue()` (temporary, §27 HB-4) · the seeded `training/plans/nav-basic.json` (N-1…N-4 → `training/navigation/nav-n1-…` paths) ·
`tr-flow-nav` + `tr-flow-eval` (the test content §33 authored — the pattern to copy) · `ReplicaDef.DeviceType` + `DeployDeviceWire` · trainee design §26
T-108–T-111 (the four navigation scenarios) · Coverage could not be checked.

| # | decision | why |
|---|---|---|
| FC-1 | ⭐⭐⭐ **debug routes** (each in `RouteDoc`): `GET /training/state?station=n` (the snapshot) · `POST /training/login {station, militaryId, pin}` · `/training/logout` · `/training/choose {station, step}` · `/training/start` · `/training/back` · `/training/giveup` · `/training/debrief/close` · `POST /training/station {n, id}` (Bind) — each calls the flow EXACTLY as a screen button would | D-1 — the agent never calls the service directly |
| FC-2 | ⭐⭐⭐ **the flow do-rows**: `{"training": {"login": {"militaryId", "pin"}, "station"?}}` · `{"training": {"choose": "N-1"}}` · `"start"` · `"back"` · `"giveUp"` · `"closeDebrief"` · `"logOut"` · `{"training": {"station": {"n": 2, "id": "lane-3-pc"}}}` (Bind); the parse refusals go | FS-G1 part 2 |
| FC-3a | ⭐ *(ui lane, U-4, added later)* two more flow paths: `flow(n).review` (true while the cluster shows a review — the editor time facade's Mode, the station's own source) and `flow(n).review.state` (the flow's state name while a review is up, else no value) — time-free, because a review changes the run's `rel` | the Watch replay scenario `tr-watch-replay` |
| FC-3 | ⭐⭐ **the cue reads the flow**: `flow(n).state` · `flow(n).verdict` · `flow(n).attempt` · `flow(n).refusal.code` · `lastAttempt.*` now = the LAST attempt the flows recorded in this run (through the service, TG-3) | FS-G2 |
| FC-4 | ⭐⭐ **devices from the check-in's replicas**: each `ReplicaInfo` ⇒ `DeployDeviceWire {TkbType = DeviceType, Replica = id, ParamsJson = the check-in's params for it, Seat = the device type's default}` in `RequestTraining` (§33 as-built ④) | backend's device rows (CE-4734 …) |
| FC-5 | ⭐⭐⭐ **the four navigation scenarios** (T-109) at the seeded plan's paths: N-1 training 3 checkpoints generous (route drawn), N-2 rehearsal 3 tight, N-3 training 5 + a forbidden area, N-4 rehearsal 5; each with the header `Training` block (`role`, `start`, `evaluation`), a trainee `DeployRole`, a point `SpawnArea`, a `MemberEvaluation` (members: trainees) over an evaluation macro (`macros/evaluation/navigation/Default`) whose `Training` block names the indicators (cp-reached · course-time · no-forbidden), an end rule (all checkpoints, or the time limit). ⚠ Q-41 (the forbidden area's objective) is checked when N-3 is written; if no existing kind says "never enter", N-3 / N-4 wait and that is a FINDING | T-108–T-111 |
| FC-6 | ⭐⭐ **`UseDevCatalogue()` is REMOVED** — the header catalogue answers every `nav-basic` step from the real scenarios; `tr-harness-smoke` keeps passing | §27 HB-4's promise |

**The scenarios** (the plan's CE-4726 success): **`tr-nav-go`** (instructor-led OR self: log in dev-trainee-1, choose N-1, start, the scripted station walks him
through the 3 checkpoints, close the debrief ⇒ `flow(1).verdict == Go`, `trainee(dev-trainee-1).lastAttempt.outcome == go`, `trainee(dev-trainee-1).step(N-2).state
== open`) · **`tr-nav-give-up`** (choose N-1, start, `giveUp` ⇒ `lastAttempt.outcome == aborted`, N-2 still locked). Both pass
`scripts/scenario-regression.sh`. Rails: `TrainingRoutes_DriveTheFlow`, `TrainingGrammar_FlowRows`, `Flow_PassesTheReplicasAsDevices`.

⭐ **§34 AS BUILT (`2026-11-30`, `6cc296f778` · `380229c761` · `10e88b5925`)** — ① the nine flow routes + `RouteDoc`s (`DebugApiService.Training.cs`, a
`trainingSeats` delegate from the editor), the flow do-rows (the CE-4726 parse refusals gone), the `flow(n).*` cue forms, `trainee:flow(n)` (the man station
n's flow spawned — body / control / view rows ADOPT him automatically), FC-4 devices (`TrainingFlow.DevicesOf`) ② `macros/evaluation/navigation/Default`,
`scenarios/training/navigation/nav-n1-three-checkpoints`, `scenarios/rehearsal/navigation/nav-n2-three-checkpoints` (test-town, T-109); ⭐ `UseDevCatalogue`
REMOVED — a verify run's temp host reads scenarios / macros from the real NAS (`contentRoot`) ③ `scenarios/tests/tr-nav-go` + `tr-nav-give-up`. Rails
`TrainingRoutes_DriveTheFlow`, `TrainingGrammar_FlowRows`, `Flow_PassesTheReplicasAsDevices` (with flow / seats / routes / conformance / `ScenarioChecksTests`
76 / 0); Training 94 / 0. ⭐ **Scenarios: `tr-nav-go` PASS (Running → Go → N-1 recorded → N-2 open → back at the step list) · `tr-nav-give-up` PASS (Aborted,
N-2 locked)** · `tr-harness-smoke` PASS from the REAL headers, golden SAME · `sr-two-stations` PASS. Red-proved: the walk misses checkpoint 3 (5 of 6 rows red)
· a route skipping the flow · no devices. ⚠ **Deviations:** ① ⛔ **no goldens** for `tr-nav-*` — they load the step Live (wall-paced), so snapshot times drift by
milliseconds run to run; the expect rows ARE the verdict (said in each `$doc`) ② the `station` key: a number = the target station, `{n, id}` = the bind row ③
`cp-reached` reads the checkpoints' `WeightedMean` score (unit `ratio`); course time is shown, not scored; the end trigger fires on course time scoring
(ending on the checkpoints alone raced `TimeTo`). ⛔ **FINDINGS (DECISIONS D-3):** Q-41 — NO existing objective kind says "never enter an area" (`ReachArea` /
`HoldArea` count presence, `ClearAreaObjective` enemies, `QuietArea` shots, `NoHarm` / `Protect` harm) ⇒ N-3 / N-4 NOT authored · T-108's "checkpoints IN
ORDER" — `ReachArea` has no sequence ⇒ order is not judged · N-1's drawn route — no existing entity draws one.

## 35. The management rules END TO END on navigation, READY-TO-BUILD *(CE-4727)*

⭐ The plan's CE-4727: the rules engine (§20) proven through real runs, not rails — `DESIGN_Training_Feature_Scenarios.md` §4.1's rows. The grammar needs three
small additions to say them; the expect rows use the AS-BUILT refusal codes (the catalogue's `RehearsalCoolDown` / `RehearsalRetraining` predate §20's
`rehearsalGated` + its reason sentence and `trainingOwed`).

**INVENTORY (§35):** catalogue §4.1 (the rows) · the built flow + do-rows + cue (§33, §34) · the run's fresh temp host (`TrainingHostSlot`, TG-5 — a run writes
only its own temp store) · `RehearsalGate.State` (`OpensUtc`, `TrainingOwed`, the sentence), `Recommender.Offer` (`guided`), `Proficiency` (§20) · the spool
(§25) under the flow's service (§33) · Coverage could not be checked.

| # | decision | why |
|---|---|---|
| MR-1 | ⭐⭐⭐ **a HISTORY do-row** — `{"training": {"history": {"trainee": "dev-trainee-1", "attempts": [{"step": "N-2", "outcome": "noGo", "ago": "PT1H", "scores": {"cp-reached": 0.6}}], "events": [{"kind": "levelSet", "area": "navigation", "level": 1}]}}}` appends records to the RUN's temp store through `ITrainingStore` before the run (fills `area` / `level` / `kind` / `runKey` from the catalogue; times relative to the run's clock). ⭐ It writes ONLY the run's temp store — the seeds `n2-open`, `n2-failed`, `l1-held` become one history row each | the rows' seeded states without chaining runs; a fixture, never production data |
| MR-2 | ⭐⭐ **an OFFLINE do-row** — `{"training": {"offline": true}}` / `false`: the run's flow service sits on an `OfflineSwitch` decorator BENEATH the spool that answers `Unavailable` while on | `tr-nav-spool` — the spool keeps the attempt, resends on `false` |
| MR-3 | ⭐⭐ **guided is enforced by the flow's `choose`**: a plan with `guided` refuses any step but `recommended[0]` — `RefusalCode.Guided` (appended) with the recommended step in the sentence | R-4 (*"the station offers only its first answer"*); the catalogue's `Guided` row |
| MR-4 | ⭐ **cue paths**: `trainee(<key>).recommended` (first recommendation's step) · `trainee(<key>).step(<id>).proficiency` (the min of its skills, untrained = 0) · `trainee(<key>).level(<area>)` · `flow(n).refusal.reason` (the sentence) · `trainee(<key>).lastAttempt.indicator(<id>).score` | the rows' expectations, all through the service |

**The scenarios** (each passes `scripts/scenario-regression.sh`; all start from a history row, none from another scenario's state): `tr-nav-nogo-cooldown`
(N-2 walked too slowly ⇒ noGo; the next choose of N-2 refused `rehearsalGated`, reason names the 24 h) · `tr-nav-retraining-gate` (history: N-2 noGo 25 h ago ⇒
refused, reason "2 more training runs"; run N-1 ⇒ "1 more"; run N-1 ⇒ accepted) · `tr-nav-level-unlock` (history: N-1 go; N-2 walked fast ⇒ go, `level(navigation) ==
1`, N-3's state follows its unlock — ⚠ N-3 has no scenario yet (D-3) so its state reads as the plan says without a catalogue entry) · `tr-nav-guided` (a guided
plan: choose N-2 while N-1 is recommended ⇒ `guided`; choose N-1 accepted) · `tr-nav-proficiency-fade` (history: N-1 go 60 days ago ⇒ `step(N-1).proficiency
< 0.8`, `recommended == N-1`) · `tr-nav-spool` (offline before the end, online 10 s later ⇒ exactly ONE attempt recorded). ⏸ `tr-nav-forbidden-area` waits for D-3;
`tr-nav-hud` is ui's CE-4754.

⭐ **§35 AS BUILT (`2026-11-30`, `3d944cb24a` · `d362d003ae` · `18d3e03084`)** — `TrainingHistory` (the `history` do-row into the RUN's temp host —
`ScenarioVerification` hands it `_w.Training`, the verify run's fresh host; ⭐ a `plan: {id, from, guided}` copies a seeded plan under a new id for that run only),
`Hosting/OfflineSwitch.cs` (the `offline` do-row, beneath the spool), guided refused in `TrainingFlow.Choose` (`RefusalCode.Guided`), the MR-4 cue paths; a
refusal the flow recorded with a code is a VALUE, not a do-row problem. Rails: +4 editor (80), +2 Training (96). ⭐ **Scenarios PASS:** `tr-nav-nogo-cooldown` ·
`tr-nav-retraining-gate` · `tr-nav-level-unlock` · `tr-nav-guided` · `tr-nav-proficiency-fade` · `tr-nav-spool`; `tr-nav-go`, `tr-nav-give-up`, `tr-harness-smoke`,
`sr-two-stations` still PASS. Red-proved: the gate ignoring training runs (4 rows red) · the spool dropped (zero attempts). ⚠ **Deviations:** ① `rehearsalGated`
is refused at START (the briefing of a gated step carries its reason, `GateReason`); `choose` refuses only `guided` ② the cool-down / re-training scenarios use a
`release` event as a fixture so N-2's proficiency unlock holds and the GATE is what is exercised ③ `tr-nav-retraining-gate` has ONE real N-1 run (the second
comes from history) — the "2 more training runs" sentence is read as `step(N-2).state == gated` only ④ the flow resends a spooled attempt every 5 s once the
service is back (before: only on the next record) ⑤ row names say `N1`, not `N-1` (the time grammar read `-1` as an offset) ⑥ no goldens (wall-paced Live
loads). ⛔ **Finding → CE-4758:** with history attempts the editor stalls ~16 s after the load and can spiral at 100 % CPU — ⛔ the training-cue hypothesis was MEASURED AND REFUTED (CE-4758: ~100 store reads in 231 s; the frames go to an editor-tier post-load catch-up, not training code). ⏸ `tr-nav-forbidden-area` waits for D-3; `tr-nav-hud` is ui's CE-4754.


## 36. The INSTRUCTOR side of the service — `IInstructorService`, READY-TO-BUILD *(CE-4753 part A; trainee design §24 T-92–T-95, §23 T-57/T-58, §25 W1–W4)*

**INVENTORY (§36):**
- `ITrainingService` (`Hrot.Training.Contracts/ITrainingService.cs`) has 16 calls, all for the STATION: trainee log-in, offer, attempt, progress, check-in. ⛔ It has NO instructor call.
- §6 sketched the instructor half as one row: *"instructor: trainees · units · scenarios · events"*.
- `ITrainingStore` already holds every read and write the instructor half needs: `Trainees`, `PutTrainee`, `Instructors`, `Instructor(login)`, `SetSecret`, `VerifySecret`, `Lockout`, `AppendEvent`, `Events`, `Attempts`, `Progress`.
- `ProgressEventRecord.Kind` already names `release · levelSet · levelReset · pinReset · planAssign · planUnassign · deactivate · restore · erase`, and the rules read `release` / `levelSet` (`RehearsalGate.cs:23`, `UnlockEvaluator.cs:31`, `Levels.cs:25`).
- `GetHistoryAsync` already computes the series the charts draw.
- `InstructorRecord { Login, Name, Role, Units[], Active, Dev, Version }`.
- `rg stalled|falling` over the training code → 0: the W1 chips have no rule yet.
- Coverage could not be checked (no `check_index_coverage` through the CLI).

**Decision:** a SECOND contract, `IInstructorService`, implemented by the SAME `TrainingService` and by its embedded, fake and HTTP clients.

- Its own session type is `InstructorSession` (login, name, role, units) with its own token map, so a trainee token can never act as an instructor.
- Every read is SCOPED: an `Instructor` sees the trainees whose `Unit` is one of his `Units`, an `Admin` sees all. Outside that scope the answer is the new refusal `OutOfScope`.
- Every write appends a `ProgressEventRecord` with `By = "instructor:<login>"` (T-57).
- Every figure comes from the code the station already uses: `GetHistory`'s series, `Levels`, `RehearsalGate`. ⛔ There is no second computation for the web.

**Rejected:**
- Adding the calls to `ITrainingService`: the station would then carry 10 calls it must never make, and a fake would have to implement both halves.
- A separate instructor service class: that is a second owner of the same store and rules (ruling 9).

**Design docs checked:**
- Trainee design §24 / §25 *applies*: the pages and forms this API serves.
- §23 T-57 / T-58 *applies*: an instructor action is an event, and instructor accounts have a role.
- This doc's §6 row *applies*: the routes, now made concrete.
- §19 ST-3 *applies*: a new PIN is generated by the service and set through `SetSecret`, never returned again.

```mermaid
classDiagram
  class IInstructorService {
    <<Contracts, NEW>>
    +LogInInstructorAsync(login, password) Result~InstructorSession~
    +LogOutInstructorAsync(s) Result~bool~
    +GetUnitAsync(s, unit, area) Result~UnitOverview~
    +GetTraineeAsync(s, key) Result~TraineePage~
    +GetTraineeHistoryAsync(s, key, area, from, to, grain) Result~ProgressHistory~
    +CreateTraineeAsync(s, NewTrainee) Result~TraineeInfo~
    +ResetPinAsync(s, key) Result~string~
    +ReleaseLevelAsync(s, key, area, level, reason) Result~bool~
    +AssignPlanAsync(s, key, plan, on) Result~bool~
    +GetScenarioStatsAsync(s, plan, step, fromUtc, toUtc) Result~ScenarioStats~
    +GetEventsAsync(s, key) Result~ProgressEventRecord[]~
  }
  class ITrainingService { <<Contracts, existing - the station's>> }
  class TrainingService { <<Hrot.Training, existing>> }
  class EmbeddedTrainingService { <<existing>> }
  class HttpTrainingServiceClient { <<existing>> }
  class FakeTrainingService { <<existing>> }
  class TraineeRules { <<Contracts, NEW>> +Validate(NewTrainee) string[] }
  class InstructorStats { <<Hrot.Training/Rules, NEW, pure>> +Flag(history, attempts) TraineeFlag +UnitOverview(...) +ScenarioStats(...) }
  TrainingService ..|> ITrainingService
  TrainingService ..|> IInstructorService
  EmbeddedTrainingService ..|> IInstructorService
  HttpTrainingServiceClient ..|> IInstructorService
  FakeTrainingService ..|> IInstructorService
  TrainingService ..> TraineeRules : the same rules the browser runs
  TrainingService ..> InstructorStats
```

*What the class diagram shows that prose hid:* one implementation with two faces. The four existing classes each gain the second interface; nothing new owns the store.

```mermaid
sequenceDiagram
  participant W as web app (browser)
  participant H as TrainingHttpHost
  participant S as TrainingService
  participant St as ITrainingStore
  W->>H: POST /api/v1/instructor/sessions {login, password}
  H->>S: LogInInstructorAsync
  S->>St: Instructor(login) · Lockout · VerifySecret("instructor", login)
  S-->>W: InstructorSession (token)
  W->>H: POST /api/v1/trainees/{key}/release {area, level, reason} + token
  H->>S: ReleaseLevelAsync
  S->>S: scope check (his units) · reason required
  S->>St: AppendEvent {kind: release, by: instructor:login, payload {area, level, reason}}
  S-->>W: ok — the station's next offer sees the level (R-2: unlocks are re-evaluated on every read)
```

| # | decision | why |
|---|---|---|
| IA-1 | ⭐⭐⭐ **`IInstructorService` is separate from `ITrainingService`, and `TrainingService` implements both.** `InstructorSession(Token, Login, Name, Role, Units)` lives in its own token map | the station and the web app are two audiences; there is one owner |
| IA-2 | ⭐⭐⭐ **Scope:** `Instructor` ⇒ trainees with `Unit ∈ Units`; `Admin` ⇒ all. Outside it ⇒ `OutOfScope`, a new `RefusalCode` | personal data (Q-13) |
| IA-3 | ⭐⭐ **writes are events**: `release` (`{area, level, reason}`, reason required), `pinReset`, `planAssign` / `planUnassign` (and `trainee.plans` through `PutTrainee` with its version, G-1), `create` as `PutTrainee(version 0)` + a `restore`-free first event `created`. `ResetPin` generates a 6-digit PIN with a CSPRNG, calls `SetSecret`, and returns it ONCE | T-57, ST-3 |
| IA-4 | ⭐⭐ **`TraineeRules.Validate(NewTrainee)` lives in Contracts**: military id pattern, names non-empty, unit known. The service calls it, and the web form calls it too | T-94 |
| IA-5 | ⭐⭐ **the W1 chips, a lean (tunable constants in `InstructorStats`):** *stalled* = the last 3 attempts in the area raised the area's proficiency by < 0.01; *falling* = the 4-week proficiency trend < −0.05 | §10 names them without numbers; ⚠ the numbers are a lean, and the code names them as constants |
| IA-6 | ⭐ **routes**: `POST/DELETE /api/v1/instructor/sessions` · `GET /api/v1/units/{unit}?area=` · `GET /api/v1/trainees/{key}` · `GET /api/v1/trainees/{key}/history?area&from&to&grain` · `POST /api/v1/trainees` · `POST /api/v1/trainees/{key}/pin` · `POST /api/v1/trainees/{key}/release` · `POST /api/v1/trainees/{key}/plans` · `GET /api/v1/trainees/{key}/events` · `GET /api/v1/stats/steps/{plan}/{step}?from&to` | §6 |
| IA-7 | ⭐ **the dev seed already carries an instructor + an admin with password `dev`** (§8 row): the rails and the web app log in with them | T-59 |

**The rails (the contract suite, run on the embedded, fake and HTTP clients, as T-13 requires):**
- `Instructor_LogIn_WrongPassword_Refused` and `Instructor_TraineeToken_IsNotAnInstructor`;
- `Scope_OtherUnit_OutOfScope` and `Admin_SeesAllUnits`;
- `Release_WritesTheEvent_AndTheOfferOpens`, which goes through `ITrainingService.GetOfferAsync`, so the station side is the judge;
- `ResetPin_ReturnsOnce_AndTheNewPinLogsIn`;
- `CreateTrainee_ValidatedBySharedRules`;
- `AssignPlan_TheStationsChooseSeesIt`: CE-4753's own "done when";
- `UnitOverview_FromAttempts`, `ScenarioStats_PassRateAndHistogram`, and `Flags_StalledAndFalling` (pure, in the rules tests).

⭐ **§36 AS BUILT (`2026-11-30`, CE-4753 A)** — contracts `IInstructorService` · `InstructorShapes` · `TraineeRules.Validate` + `RefusalCode.OutOfScope` (`Hrot.Training.Contracts`);
`Rules/InstructorStats.cs` (pure; named IA-5 constants; `Row`/`Overview`/`Stats`/`Flag` share `Proficiency.Area`, `Levels.Held`, `RehearsalGate`, and the one `HistoryOf`
that `GetHistory` now also uses — no second formula); `TrainingService.Instructor.cs` (the sync core's instructor half); faces: embedded, fake (in-memory half, no attempts ⇒
empty figures), HTTP host routes + `HttpTrainingServiceClient`. ⛔ **Deviations:** ① the sync core does NOT implement `IInstructorService` (CS0535 — it is async); the
`EmbeddedTrainingService` face does, as it does for `ITrainingService`. ② `OfflineSwitch` and `SpoolingTrainingService` are UNCHANGED (station-only wrappers of
`ITrainingService`; the instructor surface is never spooled). ③ the dev seed's instructor/admin password is the seed `Pin` `000000`, not `dev` (SeedRails pins it) — the
rails log in with that. ④ history/stats routes take `from`/`to` query names. Rails: the §36 list in the abstract `TrainingServiceContract` (embedded + HTTP), `Flags_StalledAndFalling`
(pure) and `Fake_Instructor_LoginScopeCreateReleaseAssign`; red-proofs: `InScope`⇒`true` reddens `Scope_OtherUnit_OutOfScope`, `ReleaseLevel` without the event reddens
`Release_WritesTheEvent_AndTheOfferOpens` (both ×2 faces). No ids allocated.

## 37. The WEB APP — `Hrot.Training.Web` (Blazor WebAssembly + MudBlazor), BUILT *(CE-4753 part B; trainee design §24 / §25)*

**Decision:** one Blazor WebAssembly standalone project, `Hrot/Subsystems/Training/Hrot.Training.Web`.

- It references `Hrot.Training.Contracts` and MudBlazor, and calls the API through the SAME `HttpTrainingServiceClient`.
- That needs the client to sit in an assembly with no `HttpListener`. ⇒ the client moves to a new `Hrot.Training.Http.Client` (net8.0, BCL + Contracts), and the host keeps `Hrot.Training.Http`.
- `TrainingHttpHost` serves the published `wwwroot` as static files: MIME types, `.br` with `Content-Encoding`, and an SPA fallback to `index.html` for any non-`/api` GET.
- The pages are W1–W4 as the mockup draws them (`mockups/training-web-app.svg`; the mockup is the acceptance spec, R-4138).
- The rails are **bUnit** component tests, one class per page, against `FakeTrainingService`.

**Rejected:**
- A second, hand-written browser HTTP client: that is a second implementation of one wire (ruling 9).
- Blazor Server / ASP.NET Core: T-92 rejected a second HTTP stack.
- Testing the pages only through a headless browser: slow, and it needs the app published. bUnit renders the components in-process and is the standard for Blazor.

**Design docs checked:**
- Trainee §24 T-92–T-95 *applies*: the technology, MudBlazor, the shared DTOs, the costs.
- §25 *applies*: the pages.
- This doc's §30 *applies*: the HTTP host the static files join.
- R-4138 *applies*: the mockup is the fidelity spec; the builder renders and compares.

```mermaid
graph TD
  C[Hrot.Training.Contracts<br/>DTOs · IInstructorService · TraineeRules]
  CL[Hrot.Training.Http.Client NEW<br/>HttpTrainingServiceClient MOVED here]
  HO[Hrot.Training.Http<br/>TrainingHttpHost + static files + SPA fallback]
  WEB[Hrot.Training.Web NEW<br/>Blazor WASM · MudBlazor · W1–W4]
  T[Hrot.Training.Web.Tests NEW<br/>bUnit, one class per page]
  CL --> C
  HO --> C
  WEB --> CL
  WEB --> C
  T --> WEB
  ED[Hrot.Editor] --> HO
  ED -.serves the published wwwroot.-> WEB
```

*What the module diagram shows:* the browser code reaches the service only through the one client, and the server only through the one host. The single cross edge is the editor serving the app's files: who publishes them, and where they land, is WA-3.

| # | decision | why |
|---|---|---|
| WA-1 | ⭐⭐⭐ **`Hrot.Training.Http.Client`** holds `HttpTrainingServiceClient`, which implements both interfaces. ⛔ It holds no `HttpListener` (browser-safe) | one wire implementation |
| WA-2 | ⭐⭐ **pages:** `/units/{unit}` (W1), `/trainees/{key}` (W2), the three dialogs of W3 on W2 / W1, `/scenarios/{plan}/{step}` (W4), `/login`. The app bar names the instructor. The drawer holds Units · Trainees · Scenarios; Plans and Audit are listed but disabled in slice 1 | §25 |
| WA-3 | ⭐⭐ **serving:** `dotnet publish` of the web project lands in its own `bin/.../publish/wwwroot`. The host takes a `webRoot` path, null = no app. The editor passes the published folder when it exists. ⛔ No publish inside an ordinary build: the release script publishes | the build stays fast |
| WA-4 | ⭐ **fidelity:** the builder renders each page headless (Playwright over the published app against the fake) and compares it with the mockup panel, fixing deviations itself (R-4146). Screenshots stay out of git | R-4138 / R-4146 |
| WA-5 | ⭐ culture-invariant (R-4221): dates are shown in ISO form or by an explicit invariant format | |

✅ **Feasibility, measured before dispatch (`2026-11-30`):** a scratch `dotnet new blazorwasm` + `MudBlazor 7.15.0` restored in 4.9 s, including the `browser-wasm` runtime pack and `Components.WebAssembly`. An xunit project + `bunit 1.31.3` restored in 2.7 s. No workload was needed.

⭐ **§37 AS BUILT (`2026-11-30`, CE-4753 B)** — WA-1 `Hrot.Training.Http.Client` holds `HttpTrainingServiceClient` AND `Wire` (made `public`; the host references the client for it; namespace `Hrot.Training.Http` kept so no
`using` moved). `Hrot.Training.Web` (BlazorWebAssembly, net8.0, MudBlazor 7.15.0) references Contracts + the client only; `Hrot.Training.Web.Tests` (bUnit 1.31.3). Pages as WA-2:
`/login` · `/units` (+`/units/{unit}` W1) · `/trainees` (+`/trainees/{key}` W2, `TraineeDetail.razor`) · `/scenarios` (+`/scenarios/{plan}/{step}` W4) · the three W3 dialogs in `Shared/`.
The session lives in memory only (a reload signs in again). **Publish:** `dotnet publish Hrot/Subsystems/Training/Hrot.Training.Web -c Release -o <dir>` ⇒ `<dir>/wwwroot` is the `webRoot`
(default output `bin/Release/net8.0/publish/wwwroot`); no publish in the ordinary build. **Measured first load** (Chromium, `localhost`, brotli, cold cache): **3.3 MB over the wire** (3 307 028 B summed
`content-length`; the `.br` files total 2.67 MB, the largest `dotnet.native.wasm` 951 KB, `MudBlazor.wasm` 305 KB), **~1 s** to the login card; 9.1 MB uncompressed on disk. No `wasm-tools` workload ⇒ not AOT, not IL-trimmed.
WA-3 `TrainingHttpHost(…, instructor, webRoot)`: static files with MIME types, a `.br` sibling with `Content-Encoding: br` when accepted, `index.html` for any non-`/api` GET **without a file extension**
(a missing `*.js` is a 404, never the page). ⚠ **Not wired in the editor:** nothing constructs `TrainingHttpHost` outside the rails today (grep: only `Hrot.Training.Tests`), so there is no editor site to pass the
published folder from — the wiring belongs to whoever first hosts the service in a process (pass the folder only if `Directory.Exists`). WA-5: `InvariantGlobalization` is in `Directory.Build.targets` for every
non-test `Exe` (the WASM project is one) and is also set in its csproj; every number/date goes through `Fmt` (invariant). ⛔ **Deviations / additions to §36's contract (all optional trailing members, no
renumbering):** `UnitOverview.Label` + `TraineePage.Labels` (`AreaLabel`: area name, level names, ready threshold) and `ScenarioStats.Title` + `IndicatorFailures.Name/Icon` — the browser has no other way to
get names (the definitions are not on the instructor contract); filled by the core from `areas.json` and the step catalogue. The W2 chart draws one line per SKILL (the history has no area line; a second
formula in the browser would be a second implementation) plus the ready line. Test double: `Hrot.Training/Testing/DemoInstructorService` (the mockup's figures; `FakeTrainingService` keeps no attempts, so its
instructor figures are empty) — used by the page rails and by the fidelity check. **Fidelity (WA-4)** vs the mockup, 680 px wide, rendered from the published app over `TrainingHttpHost` + the demo service:
W1, W2 and W4 match in structure and colours. ⚠ **Not matched, named:** dates are UTC (header says so; the mockup shows local time) · the attempts' *Scenario* column shows the step id (the attempt record carries no
scenario title) · MudBlazor's own sort/pager chrome (the pager shows `1-5 of 5`, the mockup `1–5 of 32 ‹ ›`) · the Reset PIN / New trainee / Release buttons are additions the mockup does not draw · below 600 px the
drawer closes behind a menu button · the W2 *Rehearsal* card is one red sentence (the service's gate sentence), the mockup splits it into two lines · the pass line is drawn at score 0.6 (a presentation line; the verdict
is the recorded outcome). Rails: 25 bUnit (login · layout · W1 ×6 · W2 ×6 · W3 ×3 · W4 ×6) + 5 host rails (`StaticServingRails`); red-proofs: `falling` chip text swapped reddens
`Grid_FlagsTheFallingAndTheStalled_Only`; the SPA fallback removed reddens `Static_SpaFallback_…`. No ids allocated.



## 38. Who HOSTS the training HTTP host and the web app — the EDITOR half, BUILT (editor half) *(CE-4761; §30, §37)*

**INVENTORY (§38):**
- `rg "new TrainingHttpHost"` → the rails only. ⇒ in the product, neither the REST API (CE-4752) nor the web app (CE-4753) is reachable.
- The editor owns ONE `TrainingHostSlot` (`EditorSubsystem.cs:747`, :1898), whose `Current` swaps to a fresh host for a verify run's life; `TrainingGate` already follows `_trainingSlot.Current`.
- The debug API is started by an env var (`EnvVars.HrotDebugApiPort`, `EnvVars.Declarations.cs:43`).
- `artifacts/` is git-ignored.
- Coverage could not be checked.

**Decision (editor half):**
- `EnvVars.HrotTrainingHttpPort` (`HROT_TRAINING_HTTP_PORT`, unset = off). When set, the editor starts ONE `TrainingHttpHost` on that port.
- The host serves a forwarding service that always calls `_trainingSlot.Current`, implementing both interfaces. ⛔ It never captures one host, because a verify run swaps the host.
- `webRoot` = `HROT_TRAINING_WEBROOT` if set, else `<repo>/artifacts/training-web/wwwroot` if it exists, else no app.
- A new `scripts/publish-training-web.sh` publishes the app there.
- The host is disposed with the editor.

**Rejected:**
- Starting it always: a listening port nobody asked for, on every editor.
- Hosting it inside the debug API's listener: two route families on one host. The host already owns `/api/v1/…` and the SPA fallback.

**Design docs checked:**
- §30 *applies*: the host.
- §37 WA-3 *applies*: the published folder, never published by the ordinary build.
- §24 ED-1 *applies*: one service per owning host.
- CLAUDE.md's silent-default rule *applies*: the editor HAS the service, so a rail asserts the host is built with the slot's forwarder.

⏳ **The cluster half is the user's decision (D-4).** It is which process hosts it in a deployment. Lean: the deploy server's node, where the NAS and the store live.

**The rails:**
- `Editor_TrainingHttp_OffByDefault`.
- `Editor_TrainingHttp_ServesTheSlotsCurrentService`: swap the slot during a verify run, and the route answers from the new host.
- `Editor_TrainingHttp_WebRootConvention`.

⭐ **§38 AS BUILT (`2026-11-30`, CE-4761 editor half)** — `EnvVars.HrotTrainingHttpPort` / `HrotTrainingWebRoot` (`EnvVars.Declarations.cs`, beside `HrotDebugApiPort`; the registry rail
`EveryEnvReadIsRegisteredTests` lists neither of my two names as undeclared — its 2 reds are pre-existing (nine other test-only names such as `HROT_C8_OUT`, and two raw reads in `BehaviorIngressSystem` / `SimRng`).
**Placement:** the forwarder is editor code — `Hrot.Editor/Director/TrainingHttp.cs`, beside `TrainingHostSlot` (it needs `TrainingHost` + the slot and `Hrot.Training.Http`, so an `ITrainingHostSource` in
`Hrot.Training` would only add a seam nothing else uses). `TrainingSlotForwarder` implements both interfaces (27 methods, each `slot.Current.Service.X(...)`, nothing captured);
`TrainingHttpComposition.Start(slot, portEnv, webRootEnv, repoRoot)` is the ONE composition — null when the port is unset or not a number, else a started `TrainingHttpHost` on
`http://localhost:<port>/` returned as `TrainingHttpEndpoint` (host, forwarder, port, web root). `EditorSubsystem` calls it right after building `_trainingSlot` (`TryFindSourceTree()` is the repo
root, ContentLayout's one walk-up) and disposes the endpoint with the debug API host in `Shutdown`; `Hrot.Editor.csproj` references `Hrot.Training.Http`. `ResolveWebRoot`: the env var as given, else
`<repo>/artifacts/training-web/wwwroot` if it exists, else null. `scripts/publish-training-web.sh` publishes there. Rails (`TheTrainingHttpHostingTests`, a real headless editor each): `Editor_TrainingHttp_OffByDefault`
(no endpoint constructed, nothing listens), `…_ServesTheSlotsCurrentService` (a trainee created over HTTP in the editor's own store: known, then unknown after `BeginRun`, known again after `EndRun`),
`…_WebRootConvention` (the three cases + the constructed host serves the index with the SPA fallback). 🔴 Red-proof: capturing `slot.Current` once in `Start` reddens the forwarding rail. Deviation: none from §38.
⏳ The cluster half stays D-4. No ids allocated.



## 39. Navigation level 2 — N-3 / N-4: the checkpoints IN ORDER and the FORBIDDEN AREA, BUILT *(CE-4763; R-4303 D-3; trainee design T-108, T-109, Q-41)*

**INVENTORY (§39):**
- `search_graph` `.*(ReachArea|HoldArea|QuietArea|ClearArea).*` Class → 16 results, all presence or enemy kinds. ⛔ None says "never enter".
- `ObjectiveRules.CloseRuleOf` (`ObjectiveRules.cs:221`): `JudgedAtEnd` exists, for `Protect` and `NoHarm`.
- ⭐ **The ORDER already exists:** `ObjectiveCommon.startActive: false` plus a `Trigger` (TKB 8861) with `when: OnEntity <previous> ObjectiveStatus.State == Achieved` and `do: SetObjectiveActive {target, active: true}`. `sr-triggers-march` sequences its phases exactly this way.
- The plan `training/plans/nav-basic.json` already names `training/navigation/nav-n3-five-checkpoints` and `rehearsal/navigation/nav-n4-five-checkpoints`.
- Registration points of a kind: `BehaviorNames`, the params DTO (`ObjectiveParamsJsonDtos.cs`), the behaviour, `ObjectiveStateKeepers` (`[BehaviorStateKeeper]`), `RuleGallery`, `CloseRuleOf`.
- Coverage could not be checked.

**Decision:**
- ⭐ **ONE new objective kind, `AvoidArea`** (Scenario Rules §10.2 row). It mirrors `ReachAreaBehavior`: the census `MenInside` ≥ 1 ⇒ Failed, final; otherwise Active. It is closed `JudgedAtEnd`, so it is Achieved at the end when none entered.
- ⭐⭐ **The checkpoint ORDER uses the existing triggers. `ReachArea` gets NO `after:` field.** The checkpoints after the first start `startActive: false`, and one `Trigger` per checkpoint activates the next when the previous is Achieved.

**Rejected:**
- `ReachArea after:`, which R-4303 approved. That lean rested on *"ReachArea has no sequence"*, and it was never checked against the trigger mechanism. Measured: the trigger plus `SetObjectiveActive` already sequence objectives, so `after:` would be a second implementation of one concept (ruling 9). The INTENT approved in D-3, checkpoints judged in order, is met with zero new code. ⇒ told to the user in chat.
- Inverting `ReachArea`: a negated presence would need a "negate" flag on every area kind.

**Design docs checked:**
- Scenario Rules §10.2 *applies*: the kinds table, which gains the row.
- §10.11 trigger semantics *applies*: one-shot, `fireIfTrueWhenArmed`.
- Trainee T-108 / T-109 *applies*: N-3 is 5 checkpoints, no drawn route, with a forbidden area; N-4 is the rehearsal.
- Q-41 *applies*: its lean is now built.
- This doc's §34 *applies*: N-1 / N-2's authoring, mirrored.

| # | decision | why |
|---|---|---|
| NV-1 | ⭐⭐ `AvoidAreaBehavior` (`Brains/Objectives/`), `AvoidAreaParamsJsonDto {common, area}`, `BehaviorNames.AvoidArea`, a state keeper, a `RuleGallery` entry ("Avoid an area"), and `CloseRuleOf` → `JudgedAtEnd`. Its reason reads *"<n> men inside"* / *"never entered"*. ⛔ No allocation on a steady frame: the reason is written only on a change, as ReachArea does | the one new sim code (D-3) |
| NV-2 | ⭐⭐ **N-3** (training) and **N-4** (rehearsal) are authored as copies of N-1 / N-2, with 5 checkpoints (CP2…CP5 `startActive: false` + 4 triggers) and one `AvoidArea` (required) between CP2 and CP3. N-3's limits are generous, N-4's tight. The `training` header block lists the indicators (checkpoints, time, `forbidden`) | T-109 |
| NV-3 | ⭐ the evaluation macro: N-3 / N-4 use `macros/evaluation/navigation/Default` if its indicator list can name the forbidden area through `args`; otherwise a sibling instance is added beside it, never a second macro file shape | §31 |
| NV-4 | ⭐⭐ **scenarios (R-4277)**: `tr-nav-forbidden-area` (the scripted trainee walks through the forbidden area ⇒ `AvoidArea` Failed at once, the attempt NO-GO with `forbidden` failed) · `tr-nav-order` (he reaches CP3 before CP2 ⇒ CP3 stays Inactive, not Achieved, until CP2) · `tr-nav-level2-go` (fast, clean ⇒ GO, level 2 progress). Plus the `sr-*`-style unit rails of the kind | machine-judged |

**The rails:**
- `AvoidArea_FailsTheMomentOneIsInside`, `AvoidArea_AchievedAtCloseWhenNeverEntered` and `AvoidArea_FailedIsFinal`, all run under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`.
- `AvoidArea_SteadyFrame_ZeroAlloc`.



⭐ **§39 AS BUILT (`2026-11-30`, CE-4763)** — **NV-1** `AvoidAreaBehavior` (`Brains/Objectives/`, a mirror of `ReachAreaBehavior`): `ObjectiveCensus.MenInside` ≥ 1 ⇒ `Settle(Failed, "<n> men inside")`, else Active with the reason
"never entered" written only on a change; `ObjectiveHost.Frame.Evaluate` is `Closed == 0 && State == Active`, so Failed is final (verified by `AvoidArea_FailedIsFinal`, also through the close). Registered in `BehaviorNames.AvoidArea`,
`AvoidAreaParamsJsonDto {common, area}`, `ObjectiveStateKeepers.KeepAvoidArea`, `RuleGallery` ("Avoid an area", after "Reach an area") and `ObjectiveRules.CloseRuleOf` (→ `JudgedAtEnd`); `search_graph`/`search_code` for
`"Protect"` found no other list of kinds (the HUD's `ConductKinds` is deliberately left: a forbidden area stays a visible objective). Rails in `ScenarioRulesTests.AvoidArea.cs` (the existing objective rail class): the 4 named ones, each green plain AND under
`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; 🔴 red-proof: inverting the inside test reddens all four. `SteadyFrame_ZeroAlloc` compares against the SAME world without the objective — the rail's own `Tick` allocates 128 B/tick
(measured equal for none / ReachArea / AvoidArea), so the objective adds exactly 0 B. Also `CloseRuleOf` (+1 assert), `RuleEditorR5cTests` (gallery list) and the offered-behaviours golden (+`AvoidArea` on the Objective type; ⚠ that golden is
ALSO stale from another lane — `BackOut` etc. are missing, the test was already red before this change and stays red). **NV-2/NV-3** N-3 / N-4 are copies of N-1 / N-2 pointing at a SIBLING macro library `macros/evaluation/navigation-level2/Default` (the
Default macro's three checkpoints are fixed in the file, so its args cannot name a forbidden area; same file shape): five required `ReachArea` circles (CP2…CP5 `startActive: false`), a required `AvoidArea` (centre local (-18, 8), 12 m off the CP2→CP3 line), `TimeTo` (target 240 s)
and indicators `cp-reached`, `course-time`, `forbidden` (skill `navigation.discipline`). N-3's limit is 1200 s, N-4's 300 s. ⚠ **FINDING — the order triggers name their targets by KEY (`"target": "@Checkpoint2"`), not by GUID:** a macro's `do` step args are not walked by the
expander's reference remap (only typed `when` leaves are), so a local GUID there never resolves (`no entity with GUID … here ()`, measured). The key resolves through the live scope, which is world-global — so with TWO trainees deployed at once the second instance's triggers
would target the first's checkpoints. A fix is an engine change (walk step args by the action's params type in `EntityRefRemap`, applier-aware so scenario LOAD still leaves them for runtime) — not done; asked of the coordinator. **NV-4** `tr-nav-forbidden-area` (N-3: detour through the area ⇒ NO-GO although `cp-reached` is complete, `forbidden` < 0.5),
`tr-nav-order` (N-4: stands in CP3 first, then 1, 2, 4, 5 ⇒ CP3 never counted, share < 0.5, NO-GO at the limit) and `tr-nav-level2-go` (level 1 + N-4 seeded by the history do-row ⇒ GO, `forbidden` > 0.9, level 2 held), all on `test-town`, no golden (as `tr-nav-go`). ⚠ Not as §39 drew them: the checks cannot
name the run-time objective entities (`field` cues are validated against the HOST scenario's units at load), so "AvoidArea Failed at once" and "CP3 Inactive" are judged through their consequence (the indicators / outcome at the end); the at-once and Inactive facts themselves are the unit rails'.
Runs (`scripts/scenario-regression.sh`, one at a time): tr-nav-go PASS · tr-nav-level-unlock PASS · tr-nav-forbidden-area PASS · tr-nav-order PASS · tr-nav-level2-go PASS. `stepped-hash.py --threads 1,4,8` on `training/navigation/nav-n3-five-checkpoints`: STATE EQUAL (the script runs the scenario as a
plain preview with `--dll` pointed at the Debug runner — no Release runner was built here — and no trainee deploys, so only 6 entities and no objective instances are hashed: it proves the scenario loads and steps equally, not the objectives). Hrot.Training.Tests 129 pass; EntityTypeCatalogTests 46 pass. No ids allocated.

## 40. Episodes ① + ② — ONE episode handler on BOTH hosts, a COURSE MACRO at a lane, ONE payload shape, BUILT *(CE-4764 + CE-4765; R-4303 D-2; §15 P-1…P-8, §29)*

**INVENTORY (§40):**
- `search_graph .*Episode.* Class` → 28 results. The production ones are `CgfEpisodeLoadHandler` (`Hrot.CGF/Orchestration/Handlers`, 29-221), `ReferenceEpisodeLoadHandler` + `EpisodeHandlerPayload(EpisodeId, ScenarioId, IsStart)` (FDP), `NodeEpisodePayloadDto` and `ManageEpisodePayloadDto` (`OrchestrationPayloadDtos.cs:160, :467`), `ManageEpisodeIntent` (`ClusterOpIntents.cs:42`), `EpisodeTag`, `EpisodeRecorderModule`, `EpisodeConsensusAggregator` and `EpisodeProcessManager`.
- **The editor registers NO handler:** `EditorNodeBootstrapper.cs:356` passes `ScenarioHandlers = []`. The CGF node builds its own at `CgfNodeBootstrapper.cs:240` from `serializer, scenarioLoader, extractor, IdAllocator, World, behaviorRemapper`, all of which the editor holds too. `Hrot.Editor` already references `Hrot.CGF`.
- **A macro instance's creation request has ONE shape**, `MacroInsertion.Request` (`Hrot.AI.Behaviors/.../Verbs/MacroInsertion.cs:23`): a transient `ScenarioMacro` request with `MacroInstance {Macro, ArgsJson}`, a derived GUID, and the inserter's `EpisodeTag` in its creation components (CE-4740). ⛔ But it is written for a BRAIN, keyed on `self`.
- **A named place is an entity with a `RefKey`.** `TrainingFlow.cs:411-425` resolves `@Start` that way.
- §29 lists the payload's 3 wire + 6 request hand-copy sites.
- Coverage could not be checked.

**Decision:**
- **① ONE handler, both hosts, by construction.** `CgfEpisodeLoadHandler` is built by ONE factory both bootstrappers call (`EpisodeHandlers.For(spec)`). The editor's `ScenarioHandlers` stops being empty.
- **② The handler serves TWO kinds of episode from ONE payload record, `EpisodeSpec`.** It is `(EpisodeId, ScenarioId?, Course?, At?, ArgsJson?, IsStart)`.
  - A SCENARIO episode (`ScenarioId`) works exactly as today.
  - A COURSE episode (`Course` = a macro path, `At` = a place's `RefKey`) resolves the place on the node and publishes ONE macro-instance creation request, tagged `EpisodeTag(EpisodeId)`.
- That request comes from the SAME builder `MacroInsertion` uses, extracted to a host-free function (`MacroInstanceRequest.Build(macro, at, heading, argsJson, guid, episode?)`). `MacroInsertion.Request` keeps only its brain half: the GUID derived from `self` and the tag read from `self`.
- `EpisodeSpec` replaces the loose `EpisodeId` / `ScenarioId` fields at every site §29 lists.
- **The validation rule:** a course episode needs `Course` + `At` and no `ScenarioId`, and skips the prefetch step; a scenario episode is unchanged.

**Rejected:**
- A second, "training" episode handler: two handlers for one op on one node, the double-registration CGF's comment already warns of (ruling 9).
- Building the macro request inside the handler by hand: a second creation shape for a macro instance. CE-4740 already made the request the one place an episode tag travels.
- Resolving the lane on the master: the place is a node-side entity (`RefKey`), and the master holds no world.

**Design docs checked:**
- §15 P-1…P-8 *applies*: `EpisodeRun {Course, Host, Args}`, and the flow's "StartEpisode(course at the lane, trainee, attemptId)".
- §26 (CE-4740) *applies*: the tag rides the creation components.
- §28 *applies*: the close, which is CE-4766, not here.
- §29 *applies*: the measured sites.
- Marksmanship §13 *applies*: a course run IS an episode.
- CLAUDE.md "make hosts agree by construction" *applies*.

```mermaid
classDiagram
  class EpisodeSpec { <<record, ONE shape — NEW>> EpisodeId · ScenarioId? · Course? · At? · ArgsJson? · IsStart · Validate() string? }
  class CgfEpisodeLoadHandler { <<existing, Hrot.CGF>> PrepareStart: scenario ⇒ extractor (as today) · course ⇒ resolve At, one macro request }
  class EpisodeHandlers { <<NEW>> +For(world, serializer, loader, extractor, ids, remapper) IClusterStateHandler[] }
  class MacroInstanceRequest { <<NEW, extracted>> +Build(macro, at, heading, argsJson, guid, episode?) EntityCreationRequest }
  class MacroInsertion { <<existing, brain half>> +Request(world, self, ...) }
  class CgfNodeBootstrapper { <<existing>> }
  class EditorNodeBootstrapper { <<existing — ScenarioHandlers = [] today>> }
  CgfNodeBootstrapper ..> EpisodeHandlers
  EditorNodeBootstrapper ..> EpisodeHandlers
  EpisodeHandlers ..> CgfEpisodeLoadHandler : builds
  CgfEpisodeLoadHandler ..> EpisodeSpec
  CgfEpisodeLoadHandler ..> MacroInstanceRequest : course episode
  MacroInsertion ..> MacroInstanceRequest
```

*What the class diagram shows that prose hid:* two hosts and one factory, and two macro-request callers sharing one builder. Nothing new owns an op or a creation shape.

```mermaid
sequenceDiagram
  participant F as station flow / episode do-row (CE-4767)
  participant M as ClusterMaster (validates EpisodeSpec)
  participant N as node: CgfEpisodeLoadHandler (editor OR CGF)
  participant W as world: creation pack + MacroExpander
  F->>M: ManageEpisode(EpisodeSpec{Course "courses/kd-100", At "Lane3", Args, IsStart})
  M->>M: Validate (course ⇒ no ScenarioId, no prefetch)
  M->>N: StartEpisode(EpisodeSpec) — prepare
  N->>N: resolve RefKey "Lane3" ⇒ its SimTransform (missing ⇒ not participating, the reason logged)
  M->>N: commit
  N->>W: MacroInstanceRequest.Build(course, at, heading, args, guid, EpisodeTag(id))
  W->>W: expand — every child tagged with the episode (CE-4740)
```

```mermaid
graph TD
  CGF[CGF node] -->|ScenarioHandlers| EH[EpisodeHandlers.For]
  ED[Editor node] -->|ScenarioHandlers — was EMPTY| EH
  EH --> H[CgfEpisodeLoadHandler]
  H -->|scenario episode| X[StagingEntityExtractor]
  H -->|course episode| R[MacroInstanceRequest.Build]
  BR[brain verbs: InsertMacro / MemberEvaluation] --> MI[MacroInsertion.Request] --> R
```

*What the module diagram shows:* the editor's edge into the handler is the new one, and both creation paths end at one builder. Nothing here runs every frame: the handler runs on an op, and expansion is the existing system.

| # | decision | why |
|---|---|---|
| EP-10 | ⭐⭐⭐ **`EpisodeHandlers.For(...)`**, called by `CgfNodeBootstrapper` and `EditorNodeBootstrapper`. The editor's "registers no episode handler" line goes | ① — hosts agree by construction |
| EP-11 | ⭐⭐⭐ **`EpisodeSpec`** (FDP Orchestration, beside `EpisodeHandlerPayload`, which it replaces) carries the payload everywhere: the intent, the request DTOs, the node DTO, the UI cache. The DTOs keep their JSON names and add `Course`, `At` and `Args`, all optional, so an old scenario-episode message still reads | ② — one shape (§29's 9 sites) |
| EP-12 | ⭐⭐ **the course path:** resolve `At` as a `RefKey` entity's `SimTransform` (position + heading), then ONE `MacroInstanceRequest.Build(Course, at, heading, Args, Guid derived from the EpisodeId, EpisodeTag(EpisodeId))`. A missing place or macro ⇒ not participating, with the reason in the op's log | §15 P-3 |
| EP-13 | ⭐⭐ **`MacroInstanceRequest.Build`** is extracted from `MacroInsertion.Request`'s body into an assembly the CGF handler references (both reach `Hrot.Common` or `Hrot.Core`). `MacroInsertion.Request` calls it | ruling 9 — one creation shape |
| EP-14 | ⭐ **validation:** `EpisodeSpec.Validate()`: start ⇒ `EpisodeId` set and exactly one of {`ScenarioId`} / {`Course` + `At`}. A course episode skips `PrefetchScenario` (`TransitionPlanner.cs:213`); stop needs only the id | §29 |
| EP-15 | ⭐ **StopEpisode is unchanged here** (tag ⇒ destroy). The two-step close is CE-4766 | scope |

**The rails:**
- `EditorAndCgf_RegisterTheSameEpisodeHandler`, on the CONSTRUCTED handlers (the silent-default rule).
- `CourseEpisode_SpawnsTheMacroAtThePlace_Tagged`, on the editor composition: StartEpisode, then the instance at the `RefKey`'s position and every expanded child carrying the `EpisodeTag`.
- `CourseEpisode_UnknownPlace_NotParticipating`.
- `EpisodeSpec_Validate` (both kinds, the invalid mixes).
- `ScenarioEpisode_Unchanged`: the existing CGF episode rails stay green.
- `EpisodeSpec_JsonRoundTrip_OldMessageReads`.
- `MacroInsertion_SameRequestAsBefore`: the extracted builder gives the brain path a byte-identical request. The `InsertMacro` / `MemberEvaluation` rails stay green.



⭐ **§40 AS BUILT (`2026-11-30`, CE-4764 + CE-4765)** — **EP-10** `Hrot.CGF/Orchestration/Handlers/EpisodeHandlers.For(serializer, scenarioLoader, extractor, idAllocator, world, remapper)` builds the ONE `CgfEpisodeLoadHandler`; `CgfNodeBootstrapper` and `EditorNodeBootstrapper`
both call it (the editor builds the same `HrotScenarioLoader` over its isolated temp root; its empty list is gone). **EP-11** `EpisodeSpec(EpisodeId, ScenarioId?, Course?, At?, ArgsJson?, IsStart)` (`Fdp.Toolkits/Orchestration/Handlers/EpisodeSpec.cs`, a `record struct` with `Validate()` and
`IsCourse`; a 3-argument constructor keeps the scenario / stop form short) REPLACES `EpisodeHandlerPayload` everywhere; `ManageEpisodeIntent` is now `{TransactionId, Spec}` (its loose `IsStart` / `EpisodeId` / `ScenarioId` fields are gone). `ManageEpisodePayloadDto` and `NodeEpisodePayloadDto` keep their JSON names
and add `Course`, `At`, `Args` (optional, `WhenWritingNull` — an old message reads, and a scenario episode is written byte-identical), each with ONE `From(EpisodeSpec)` / `ToSpec()`; the sites of §29 (`ClusterMaster`, both node translators, the egress / master translators, `ClusterOpRequestAdapter`,
`ClusterUiCache`, `TransitionPlanner`) go through them. ⚠ `ClusterScenarioPanel` (ui's file) changed at ONE place only, `ParseManageEpisodeIntent` (`Spec = dto?.ToSpec()`); its two `new ManageEpisodePayloadDto(...)` calls compile unchanged (the new members are optional). **EP-12** `CgfEpisodeLoadHandler.PrepareCourseEpisode`:
`At` (a leading `@` stripped) is looked up as the entity whose `RefKey` equals it (the station flow's `@Start` lookup), position and heading come from its `SimTransform`, ONE `MacroInstanceRequest.Build(Course, position, heading, ArgsJson, guid, EpisodeTag)` is published at Commit with the GUID `Derive(episodeId, "episode-course:" + course)`;
no such place on the node ⇒ not participating, the reason logged (a missing MACRO file is not pre-checked: the instance then fails in the expander with its reason, as an `InsertMacro` does). **EP-13** `MacroInstanceRequest.Build(macro, at, heading, argsJson, guid, EpisodeTag?)` lives in `Hrot.AI.Behaviors/.../Verbs/` (Hrot.CGF already references that
assembly); `MacroInsertion.Request` keeps its brain half (the GUID from `self`, the tag from `self`). **EP-14** `EpisodeSpec.Validate()` is called by `ClusterOpRequestAdapter` and `TransitionPlanner.PlanManageEpisode`; a course episode enqueues NO `PrefetchScenario` step. **EP-15** `StopEpisode` untouched (the stop arm only reads `EpisodeSpec.EpisodeId`).
Rails: `MacroExpanderTests` (the existing macro-expansion class, whose harness they reuse): `CourseEpisode_SpawnsTheMacroAtThePlace_Tagged` (place `Lane3` at (120, 80) heading 90 ⇒ ONE transient request, position / heading / macro / derived GUID / tag, and every expanded child carries the tag), `CourseEpisode_UnknownPlace_NotParticipating`, `EpisodeSpec_Validate`,
`EpisodeSpec_JsonRoundTrip_OldMessageReads`, `MacroInsertion_SameRequestAsBefore` (the OLD inline body written out, component by component, with and without a tag); `TheEditorRegistersTheEpisodeHandlerTests.EditorAndCgf_RegisterTheSameEpisodeHandler` (a real headless editor: exactly one `CgfEpisodeLoadHandler`, no `ReferenceEpisodeLoadHandler`, first claimant of StartEpisode; the CGF node cannot stand up without most of an application, so
both bootstrappers are checked by source: `EpisodeHandlers.For(` present, no hand-built handler). ⚠ Not as §40 drew them: the spawn rail runs on the handler built by the factory over an in-process world with the expander harness, NOT through a full editor composition's creation pack. 🔴 Red-proofs: the tag dropped from the course request ⇒ the spawn rail red; `Validate` dropping its `At` requirement ⇒ the validation
rail red. Existing episode rails (`CgfEpisodeLoadHandlerTests` 5, `EpisodeLoadClusterOpHandlerTests` 5, `NodeBootstrapperReplayTests` 7, `EveryEcsHostComposes*` 18, `ScenarioRulesTests` 166) stay green. ⚠ Found, not mine: `MacroExpanderTests` fail when run in ONE process with the other episode classes (`Component ID collision: EpisodeTagForTest and RadarEmission both declare [ComponentId(497)]`, a test component against another lane's new one); alone they pass. No ids allocated.

## 41. The CLUSTER half — the DEPLOY SERVER's node hosts the training service, its gate and (opt-in) the HTTP host + web app, BUILT *(CE-4761 part 2; R-4303 D-4)*

**INVENTORY (§41):**
- `rg "new TrainingGate("` → only `EditorSubsystem.cs:1641`.
- `rg "GameplayServerPack("` → the editor passes `training: TrainingGate` (`EditorNodeBootstrapper.cs:300`); ⛔ **the CGF node passes NONE** (`CgfNodeBootstrapper.cs:187`). So in a cluster, the deploy server, which is the elected CGF node (`DeployServerElection`, "one server per cluster: the lowest node id with the feature on"), has NO training service. A trainee check-in cannot spawn there today.
- `rg "TrainingHost.ForNas"` → the editor only (`EditorSubsystem.cs:1898`).
- `TrainingHttpComposition` / `TrainingSlotForwarder` / `TrainingHttpEndpoint` live in `Hrot.Editor/Director/TrainingHttp.cs` (§38), and are editor-only by placement, not by need.
- `Hrot.Gameplay` references `Hrot.Training.Contracts` only.
- Trainee design Q-19 / T-13: *"on the exercise server (the editor / SimHost node that already reaches the NAS)"*. Q-22: *"optionally hosted inside a ClusterRunner node … by the same `TrainingServer` class"*.
- Coverage could not be checked.

**Decision (R-4303 D-4):**
- The CGF node builds ONE `TrainingHost` over `ContentLayout.NasRoot`, with the file station catalogue as the editor does. That is pure construction: the store is touched on the first call.
- It hands `GameplayServerPack` a `TrainingGate` over it, so the elected deploy server gates trainee spawns exactly as the editor's does.
- The SAME `HROT_TRAINING_HTTP_PORT` starts the HTTP host + web app on that node. A deployment sets it on the deploy server's machine only.
- ⭐ The hosting code MOVES out of the editor to `Hrot.Training.Http` (`TrainingHttpComposition`, `TrainingHttpEndpoint`, and a forwarder over a `Func<TrainingHost>`). The editor passes `() => slot.Current`, and the CGF node passes its one host. ⛔ There is no second copy (ruling 9).

**Rejected:**
- Hosting it on the orchestrator / ClusterRunner master: the deploy server is the node that needs the gate. Putting the service elsewhere means a remote call inside the spawn path.
- A standalone `TrainingServer` exe now: a later option for a site without a cluster (D-4's own text), and nothing needs it yet.
- Starting the HTTP host on EVERY CGF node: port collisions on one machine, and several hosts on one store.

**Design docs checked:**
- Trainee Q-19 / T-13 / Q-22 *applies*: where the service runs.
- Stations §6 E-10 *applies*: ONE spawn path, the deploy server, which takes the gate.
- This doc's §38 *applies*: the editor half, which this generalises.
- §24 ED-1 *applies*: one service per owning host.

```mermaid
graph TD
  subgraph Editor["editor node (built, §38)"]
    ES[TrainingHostSlot] --> EG[TrainingGate] --> EDS[GameplayServerPack — deploy server]
  end
  subgraph CGF["CGF node — the ELECTED deploy server (NEW)"]
    CH[TrainingHost over the NAS] --> CG[TrainingGate] --> CDS[GameplayServerPack — deploy server]
  end
  C[TrainingHttpComposition — MOVED to Hrot.Training.Http<br/>forwarder over a Func of TrainingHost] -->|HROT_TRAINING_HTTP_PORT| HH[TrainingHttpHost + web app]
  ES -.->|slot.Current| C
  CH -.->|the one host| C
```

*What the module diagram shows:* the CGF edge into the deploy server's gate is the missing one, and both hosts start the HTTP host through one composition. On a CGF node that is not the elected server, the gate exists but its deploy server never runs, so nothing is served.

| # | decision | why |
|---|---|---|
| CL-1 | ⭐⭐⭐ `CgfNodeBootstrapper` builds `TrainingHost.ForNas(ContentLayout.NasRoot, stations: FileStationCatalog over the NAS)` and passes `training: new TrainingGate(() => host.Service, <the station-id rule backend built>)` to `GameplayServerPack` | the gap measured above |
| CL-2 | ⭐⭐ `TrainingHttpComposition` moves to `Hrot.Training.Http` and takes `Func<TrainingHost?>`. `TrainingSlotForwarder` becomes `TrainingHostForwarder` (same behaviour: it resolves the host on every call). The editor keeps calling it with `() => slot.Current` | ruling 9 |
| CL-3 | ⭐ the CGF node starts it with the same env vars and the same web-root convention, and disposes it on shutdown | §38 |
| CL-4 | ⚠ the `TrainingEquipment.Read` file reader is in the EDITOR (`Hrot.Editor`, backend's note: `Store_OnlyTheStoreTouchesFiles`). ⇒ it moves beside the store, or into a host-free `Hrot.Training/Hosting` helper the rail allows, so the CGF node reads `stations.json` the same way | one reader |

**The rails:**
- `Cgf_DeployServer_HasTheTrainingGate`, on the constructed pack (the silent-default rule).
- `Cgf_TrainingHttp_OffByDefault` and `Cgf_TrainingHttp_StartsOnThePort`.
- The editor's three §38 rails, unchanged, over the moved composition.
- `TrainingHostForwarder_ResolvesEveryCall`.

⭐ **§41 AS BUILT (`2026-11-30`, CE-4761 part 2)** — **CL-1** `Hrot.CGF/CgfTraining.Compose(nasRoot, nodeId, nodeName, registry, httpPortEnv, webRootEnv, repoRoot)` builds the node's ONE `TrainingHost.ForNas(NasRoot, stations: TrainingEquipment.Read(<nas>/training))`, the `TrainingGate` over `() => host.Service`
(station-id rule `FileStationCatalog.Files.StationIdOf(id, node => node == nodeId ? nodeName() : null)`; `ValidateParams` over the node's behaviour registry, `CloseEvaluation = TraineeEvaluation.CloseFor`, exactly the editor's two hooks) and the opt-in endpoint; `CgfNodeBootstrapper.Training(context)` calls it once and the Brain's
`GameplayServer` is `Training(context).ServerPack(election, creation)` (a `GameplayServerPack` with `training: Gate`; the pack gained a read-only `Training` property for the rail). Hrot.CGF now references `Hrot.Training.Http` (which brings `Hrot.Training`); it does not touch Hrot.Editor. **CL-2** `TrainingHttpComposition`, `TrainingHttpEndpoint` and the forwarder moved to
`Hrot.Training.Http/TrainingHttpComposition.cs`; `TrainingSlotForwarder` is `TrainingHostForwarder(Func<TrainingHost?>)` (the host resolved on EVERY call; no host ⇒ refusal `Unavailable`, "The training service is not available."); `Start` takes a `Func<TrainingHost?>`, the editor passes `() => _trainingSlot?.Current`. `Hrot.Training.Http` therefore references
`Hrot.Training` (the HOST side only; the player and the web app carry the Client). The editor's §38 rails stayed where they are and were re-pointed at the moved types (their reflection reads `TrainingHostForwarder._current`). **CL-3** `CgfNodeBootstrapper.Training` reads `HROT_TRAINING_HTTP_PORT` / `HROT_TRAINING_WEBROOT` and `ContentLayout.TryFindSourceTree()` (the same convention); `CgfSubsystem.Shutdown`
calls `DisposeTraining()`. The endpoint starts on EVERY CGF node whose environment sets the port (a deployment sets it on the deploy server's machine only), not only on the elected one. **CL-4** `TrainingEquipment.Read` moved from `Hrot.Editor` to `Hrot.Training.Http/TrainingEquipment.cs` (namespace `Hrot.Training.Http`): `Store_OnlyTheStoreTouchesFiles` scans only
`Hrot.Training` and `Hrot.Training.Contracts`, so the file IO sits in the hosting assembly, beside the composition, with no allow-list change; the editor's `TrainingHostSlot` run copy calls the same reader. Rails: `Cgf_DeployServer_HasTheTrainingGate` (`CgfTrainingRails`, on the constructed pack: `pack.Training` is the node's gate, whose service is the host's, with both hooks wired; plus a source check that the
bootstrapper builds the pack through it), `Cgf_TrainingHttp_OffByDefault`, `Cgf_TrainingHttp_StartsOnThePort` (answers over HTTP, serves the app, stops on Dispose) in `Hrot.SimHost.Tests`; `TrainingHostForwarder_ResolvesEveryCall` in `Hrot.Training.Tests`. 🔴 Red-proofs: the pack built without `training:` ⇒ the gate rail red; the forwarder capturing the host once ⇒ the forwarder rail red.
⚠ The CGF node cannot stand up headless, so the rails build `CgfTraining.Compose` (what the bootstrapper calls), not the node. No ids allocated.


## 42. Episodes ③ — the TWO-STEP STOP on `EvaluationClose`: close and judge, THEN remove, BUILT *(CE-4766; §16 V-2 / V-5, §18 TDR-4, §28)*

**INVENTORY (§42):**
- `CgfEpisodeLoadHandler.PrepareStopEpisode` / `CommitStopEpisode` (`Hrot.CGF/Orchestration/Handlers`): today ONE step, destroying every entity tagged with the episode.
- `EvaluationClose {Phase, AtSimTime, Reason}` (id 492, `EvaluationClose.cs:18`).
- `InstanceClose.Close(world, instance, at, reason)` closes an instance AND its nested instances, serially.
- `InstanceClose.Settle` (run in the serial pre-pass while a close is open) makes it `Ended` once every non-trigger objective of the instance has `Closed` (`EvaluationClose.cs:~92`).
- `RuleRequest.Close` (`ObjectiveHost.cs:125`) is the course-authored "end me" verb, already built.
- `TraineeEvaluation.CloseFor` is the station-loss close (`CgfTraining.cs:33`, `EditorSubsystem.cs:1649`).
- `EpisodeSpec` (§40).
- Coverage could not be checked.

**Decision:**
- **V-2's `EpisodeResult` is NOT a new component.** The episode's result is the course instance's `EvaluationClose` (Running / Closing / Ended, with reason and time) PLUS its root objective's own `ObjectiveStatus` (the outcome, the score). Both already exist and are recorded. ⛔ A copied `Outcome` field would be a second owner of the root's state (ruling 9), so the flow reads the root.
- **Stop becomes two steps (V-5):**
  - ① **CLOSE.** The handler finds the episode's course instance (the `MacroInstance` carrying the episode's `EpisodeTag`) and calls `InstanceClose.Close(…, reason "stopped")` unless it is already Closing or Ended. Its objectives close by their own rules, and `Settle` makes it Ended.
  - ② **REMOVE**, only once the instance is Ended, or after a bounded wait. The existing destroy-by-tag (`DestroyEntityCommand` per tagged network id).
  - `EpisodeSpec` gains **`Keep`** (bool). A stop with `Keep` closes and judges but removes nothing: the debrief reads the frozen statuses, and a second stop without `Keep` removes them.
- The wait lives in ONE small serial system, `EpisodeRemovalSystem`, registered beside the handler by `EpisodeHandlers.For`. It holds a reused list of pending removals and costs 0 B when the list is empty.

**Rejected:**
- A new `EpisodeResult` component: it would duplicate the root's state.
- Waiting inside the op's prepare: an op is a 2PC round, and the close takes several ticks.
- Removing at once: it loses the verdict (V-5's own reason).

**Design docs checked:**
- §16 V-2 / V-3 / V-5 *applies*, V-2 revised here to "no new component".
- §18 TDR-4 *applies*: the close is per instance.
- §28 *applies*: the machinery reused as is.
- §40 *applies*: `EpisodeSpec`, the one handler.

```mermaid
sequenceDiagram
  participant F as flow / do-row (CE-4767)
  participant H as CgfEpisodeLoadHandler
  participant R as EpisodeRemovalSystem (serial, NEW)
  participant W as world (InstanceClose.Settle in the pre-pass)
  F->>H: StopEpisode(EpisodeSpec{EpisodeId, Keep?})
  H->>W: InstanceClose.Close(course instance, "stopped") — unless already Closing / Ended
  H->>R: pending(EpisodeId, instance, deadline = now + MaxCloseSeconds) — unless Keep
  loop each tick while pending
    W->>W: Settle — the instance Ended once its objectives closed
    R->>R: Ended (or the deadline passed, logged) ⇒ DestroyEntityCommand per tagged network id
  end
```

```mermaid
classDiagram
  class EpisodeSpec { <<§40, + Keep>> }
  class CgfEpisodeLoadHandler { <<existing>> Stop: close, then hand the removal to the system }
  class EpisodeRemovalSystem { <<NEW, serial, 0 B idle>> Pending(EpisodeId, Instance, Deadline) · Tick() }
  class InstanceClose { <<existing §28>> Close() · Settle() }
  class EvaluationClose { <<existing, id 492>> Phase · AtSimTime · Reason }
  EpisodeHandlers ..> CgfEpisodeLoadHandler
  EpisodeHandlers ..> EpisodeRemovalSystem : registered together
  CgfEpisodeLoadHandler ..> InstanceClose
  CgfEpisodeLoadHandler ..> EpisodeRemovalSystem
  EpisodeRemovalSystem ..> EvaluationClose : reads Phase
```

*What the diagrams show that prose hid:* nothing new holds the result. The stop only ORDERS two existing mechanisms, the close and the destroy-by-tag, and the one new system waits between them.

| # | decision | why |
|---|---|---|
| EP-20 | ⭐⭐⭐ no `EpisodeResult` component: the result = the instance's `EvaluationClose` + its root's `ObjectiveStatus`. The §15 P-4 / §16 V-2 text is SUPERSEDED here | ruling 9 |
| EP-21 | ⭐⭐⭐ stop = close (unless already closing / ended) then remove when Ended; `Keep` = close only | V-5 |
| EP-22 | ⭐⭐ `EpisodeRemovalSystem`: serial, pending entries in a reused list, a deadline of `MaxCloseSeconds` (sim; 10 s), then remove anyway with the reason logged; 0 B per idle tick | an objective that never closes must not leak a course |
| EP-23 | ⭐ only the node that OWNS the instance closes it (authority, V-6); every participating node removes its own tagged entities when it sees `Ended` replicated, or at the deadline | V-6 |

**The rails:**
- `Stop_ClosesThenRemoves`: the root reads Closed and the instance Ended before any tagged entity is gone.
- `Stop_Keep_ClosesOnly`.
- `Stop_AlreadyEnded_RemovesAtOnce`.
- `Stop_NeverClosing_RemovesAtTheDeadline`.
- `Removal_IdleTick_ZeroAlloc`.
- The existing `CgfEpisodeLoadHandlerTests`, with their expectations updated to the two steps.

⭐ **§42 AS BUILT (`2026-11-30`, CE-4766)** — **EP-20** no new component (none added): the result is the course instance's `EvaluationClose` + its root's `ObjectiveStatus`. **EP-21** `EpisodeSpec` gained `Keep` (a trailing `bool Keep = false`); both payload DTOs carry it as the optional JSON member `Keep`
(`WhenWritingDefault`, so an old message reads and a normal stop is written as before), through the same `From` / `ToSpec`. `CgfEpisodeLoadHandler` stop: `PrepareStopEpisode` finds the COURSE instance (`FindCourseInstance`: the entity with a `MacroInstance` and the episode's `EpisodeTag` that has no `MacroOrigin`, i.e. not a nested instance); with one,
`CommitStopEpisode` runs `CloseThenRemove`: `InstanceClose.Close(world, instance, now, "stopped")` unless its `EvaluationClose` is already Closing / Ended, and ONLY where `HasAuthority(instance)` (the node that owns it), then — unless `Keep` — `EpisodeRemovalSystem.Of(world).Add(episode, instance, now)`. With none (a SCENARIO episode) it is today's direct destroy-by-tag, unchanged (`Keep` has no effect there:
there is nothing to close). **EP-22** `EpisodeRemovalSystem` (`Hrot.CGF/Orchestration/Handlers/`): one per world (`ConditionalWeakTable`), a reused `List<Pending(EpisodeId, Instance, Deadline = now + 10 s sim)>`; its `PrepareFrame` is contributed to `BrainPhase` (`BrainPhase.Contribute("Hrot.CGF.EpisodeRemoval", …)`, called by `EpisodeHandlers.For`, so wherever the handler is composed), i.e. the brains' SERIAL pre-pass, registered AFTER
`Fdp.Toolkits`' own entry, which holds `ClosePhaseIndex.PrepareFrame` ⇒ the `Settle` of a tick precedes the removal of that tick, on the CGF node and the editor alike (both run `BrainPhase.Prepare`). Each tick it removes the entries whose instance is Ended (or gone) or whose deadline passed (a logged warning) through `CgfEpisodeLoadHandler.CollectEpisodeNetworkIds` + `DestroyEntityCommand` (the handler's own code, now `internal static`).
An idle tick returns on `Count == 0`: 0 B, measured. ⚠ `ClosePhaseIndex` sees a new close on the tick AFTER `Close` and settles it the tick after that, so an instance whose objectives are already closed becomes Ended two pre-passes after the stop. **EP-23** a node that does not own the instance does not close it and (the close being brain-local, never replicated) never sees `Ended`: it removes its own tagged
entities at the deadline. Rails (`EpisodeStopRails`, a hand-built world: a tagged course instance, its open root objective, one tagged child; each tick is `BrainPhase.Prepare`): `Stop_ClosesThenRemoves` (Closing with reason "stopped"; nothing removed while the root is open; after it closes the instance is Ended and only THEN 100 / 101 / 102 are destroyed, the root's `Closed` still readable),
`Stop_Keep_ClosesOnly`, `Stop_AlreadyEnded_RemovesAtOnce` (not closed again, reason and time kept), `Stop_NeverClosing_RemovesAtTheDeadline`, `Removal_IdleTick_ZeroAlloc`; `EpisodeSpec_JsonRoundTrip_OldMessageReads` extended with `Keep`. 🔴 Red-proof: the removal not waiting for Ended ⇒ `Stop_ClosesThenRemoves` red. `CgfEpisodeLoadHandlerTests` keep their scenario-episode expectations (a comment names the course path). No ids allocated.



## 43. ONE check-in, MANY episodes on a site — the `site` members, the flow's episode attempts, the run ids, the recording window, PART A AND PART B BUILT *(CE-4776 + CE-4743 part 2 + CE-4739 + CE-4768; stations E-68 / E-69, R-4304; §15, §17, §31, §40, §42)*

**INVENTORY (§43):**
- `MemberEvaluationBehavior.Serve` (`:165`) has the modes roster (0), side (1) and trainees (2: every man with `TraineeOf`, via `ObjectiveCensus.Trainees`). ⛔ There is no `site` mode yet (TDR-7, `:1068`).
- `TraineeOf {TraineeKey, CheckIn, Site, RunId}` (`TraineeOf.cs:14`). The deploy server stamps `Site` from the spawn point's `SpawnArea.Site` (`DeployProcessorSystem.cs:627`, E-23).
- `EpisodeTag {EpisodeId}` (id 84, `Fdp.Core/EpisodeTag.cs`) is copied by the expander onto every child of a tagged instance (CE-4740).
- §40's course path resolves `At` as a `RefKey` entity, which is the SITE.
- `TrainingFlowState { Idle, Choosing, Briefing, Loading, WaitingLive, Spawning, Running, Debriefing, Saving, Unloading }` is the scenario path only. The run id is `"scn-" + ExerciseId` (`TrainingFlow.cs:348`).
- The contract ALREADY carries `EpisodeRunStamp(RunId, Course, Args, ArgsHash, Host, Lane, EpisodeId)` and ⭐ **`EpisodeRecordingRef(File, HostRun, WindowStart, WindowEnd)`** (`Records.cs:16-31`): an episode attempt's recording is a WINDOW of the host run's recording.
- `EpisodeRecorderModule` (a tag-FILTERED recording) has no production caller (§29).
- Coverage could not be checked.

**Decision:**
- **① `members: "site"`** (mode 3). The members are the trainees whose `TraineeOf.Site` is the episode's site.
  - The site travels on the tag itself: **`EpisodeTag` gains `SiteNetworkId`** (the `At` entity's network id, set by the §40 course path). Every child of the course has it, so the evaluation reads its OWN tag.
  - No new component, no args plumbing.
- **② The flow gains the EPISODE path** (E-68 / E-69): `OnSite → EpisodeRunning → EpisodeDebrief → OnSite`.
  - A check-in to a site with no episode spawns his man ONCE and stays **OnSite**.
  - When a member instance for HIS man appears carrying an episode tag (the course's `site` evaluation inserted it), the flow mints the attempt and calls `StartAttempt(EpisodeRunStamp)`. The attempt id is minted by the station (`att-<station>-…`) and the run id is `"epi-" + EpisodeId`.
  - When that instance is Ended (§42 / §28), the flow previews, records and debriefs, then goes back to **OnSite**. ⛔ It never unloads or despawns between episodes.
  - Check-out, or a check-in elsewhere, ends it (backend's server already re-validates, see the retracted cache note).
- **③ Run ids (CE-4739):** `scn-<ExerciseId>` and `epi-<EpisodeId>`. The attempt's `runKey` ends `@<role>`, the station's role from `NodeRoles`. One id table is written into this design.
- **④ Recording (CE-4768): the attempt's `RecordingRef` is `EpisodeRecordingRef(the host run's recording file, HostRun, WindowStart = the attempt's start, WindowEnd = its end)`.** ⛔ The tag-filtered `EpisodeRecorderModule` is NOT wired for training: it would leave out the trainee, whom E-69 never tags. The contract already chose the window. ⇒ §29's item ⑤ is SUPERSEDED.

**Rejected:**
- A new `EpisodeSite` component: the tag already reaches every child.
- Re-spawning per episode: E-69.
- A per-episode filtered recording: it misses the trainee, and the contract already says "window".

**Design docs checked:**
- Stations E-14 / E-17 / E-23 / E-24 / E-68 / E-69 *applies*: the participation model.
- §15 P-3 / P-6 *applies*: two load paths, the run stamp.
- §17 *applies*: scenario vs episode attempts.
- §31 *applies*: member evaluation's modes.
- §40 / §42 *applies*: the handler and the stop.
- TDR-7 *applies*: the `site` mode, built here. Its `trainees`-minus-site-placed variant waits until a scenario hosts episodes AND free trainees at once.

```mermaid
stateDiagram-v2
  [*] --> Idle
  Idle --> Spawning : check-in at a SITE (no episode needed)
  Spawning --> OnSite : his man stands at the site's spawn point (spawned ONCE)
  OnSite --> EpisodeRunning : a member instance for HIS man appears, episode-tagged ⇒ mint attempt · StartAttempt(EpisodeRunStamp epi-id)
  EpisodeRunning --> EpisodeDebrief : that instance Ended (§42) ⇒ Preview · RecordAttempt(EpisodeRecordingRef window)
  EpisodeDebrief --> OnSite : saved — the man stays (E-69)
  OnSite --> Idle : check-out / a check-in elsewhere
  EpisodeRunning --> Idle : check-out mid-episode ⇒ his member closed "left" (CE-4733's path), attempt recorded
```

*What the state diagram shows that prose hid:* the episode path loops through **OnSite** without ever unloading or respawning. The attempt boundary is HIS member instance's life, not the check-in's.

```mermaid
sequenceDiagram
  participant D as instructor / do-row (CE-4767)
  participant H as episode handler (§40)
  participant E as course's MemberEvaluation (members "site")
  participant F as his station's TrainingFlow (OnSite)
  participant S as ITrainingService
  D->>H: StartEpisode(course, At = site)
  H->>H: course instance tagged {EpisodeId, SiteNetworkId}
  E->>E: census: TraineeOf.Site == own tag's SiteNetworkId ⇒ insert his member instance (tagged)
  F->>F: sees his member instance, episode-tagged ⇒ EpisodeRunning
  F->>S: StartAttempt(EpisodeRunStamp "epi-…", att-<station>-…)
  Note over E,F: the course runs, a stop closes it (§42)
  F->>S: RecordAttempt(draft, EpisodeRecordingRef(host recording, window))
  F->>F: OnSite — waiting for the next episode
```

| # | decision | why |
|---|---|---|
| OS-1 | ⭐⭐⭐ `EpisodeTag.SiteNetworkId` (int; 0 = no site), set by §40's course path from `At` and copied with the tag | the evaluation reads its own tag; zero plumbing |
| OS-2 | ⭐⭐⭐ `members: "site"` = mode 3 in `MemberEvaluationBehavior`: a census of `TraineeOf` men whose `Site.NetworkId` == own tag's `SiteNetworkId`; the rest of `Serve` unchanged (ONE path, R-4277) | TDR-7 |
| OS-3 | ⭐⭐⭐ the flow's episode path (the diagram); the scenario path is untouched; which path a check-in takes = whether his spawn point has a site whose host runs episodes (the station's bound site) | E-68 / E-69 |
| OS-4 | ⭐⭐ run ids: `scn-<ExerciseId>` / `epi-<EpisodeId>`; `runKey = "<runId>@<role>"` | CE-4739 |
| OS-5 | ⭐⭐ `EpisodeRecordingRef(file of the host run's recording, HostRun, WindowStart, WindowEnd)` on an episode attempt; `EpisodeRecorderModule` stays unwired for training (§29 ⑤ superseded) | the contract's own shape; E-69 |
| OS-6 | ⚠ a man in TWO overlapping episodes on one site: the second course's evaluation serves him too ⇒ two attempts at once. ⭐ lean: allowed (each its own attempt); the flow tracks a SET of running member instances, not one | it is what "one check-in spans every episode" implies |

**The rails:**
- `SiteMembers_OnlyTheSitesTrainees`, `EpisodeTag_CarriesTheSite`.
- `Flow_OneCheckIn_TwoEpisodes_TwoAttempts` (the man spawned once, two attempts, both recorded with windows), `Flow_CheckInElsewhere_EndsTheSite`, `RunIds_ScnAndEpi`.
- Scenarios: **`tr-episode-site-two-courses`** (check in at a site, two courses one after the other ⇒ two attempts, one man) · **`tr-run-ids`** (now writable) · **`tr-episode-checkout-mid`** (check out mid-course ⇒ his attempt recorded as left, the course goes on).

⭐ **§43 AS BUILT — PART A (OS-1, OS-2, OS-4; coordinator lane, `2026-12-01`; the flow's episode path, OS-3 / OS-5 / OS-6, is PART B and not built):**
- **OS-1 `EpisodeTag.SiteNetworkId`** (`int`, 0 = no site; `Fdp.Core/EpisodeTag.cs`; recorded, no migration; the tag has no replication descriptor): `CgfEpisodeLoadHandler.PrepareCourseEpisode` sets it from the resolved `At` entity's `NetworkIdentity` (`TryFindPlace` now also answers the site; a place with no network id gives 0). ⭐ Measured: the copy onto children already carried the WHOLE struct (`MacroExpander.PerChild` adds the instance's `EpisodeTag?` value; `MacroInsertion` and `MacroExpansionSystem.EpisodeOf` read it whole), so nothing changed there. Rail `EpisodeTag_CarriesTheSite` (`MacroExpanderTests`: the request, the instance and every child carry the site; no network id gives 0).
- **OS-2 `members: "site"`** = mode 3 (`MemberEvaluationBehavior`: resolver, validator text now `'roster', 'side', 'trainees' or 'site'`, `Serve`): no subject, and the census `ObjectiveCensus.TraineesAtSite(world, siteNetworkId, into)` = the `TraineeOf` men whose `Site.NetworkId` is self's OWN `EpisodeTag.SiteNetworkId`; no tag or site 0 gives an empty list (the method returns at once for 0), never every trainee. Same declared read as `Trainees` (`AiBrainReads`); no allocation (the thread-static `s_side`, a query). Rails `SiteMembers_OnlyTheSitesTrainees` (two sites, a siteless trainee and a bot: only site A's two are served; red-proofed by dropping the site filter) and `SiteMembers_NoSite_NoMembers` (site 0, no tag, and the validator), both green under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` (with the `Trainees_*` rails).
- **OS-4 run ids:** one table, `Hrot.Training.Contracts.RunIds` (`Scenario(exerciseId)` = `scn-<D>`, `Episode(episodeId)` = `epi-<D>`, `Key(runId, role)` = `<runId>@<role>`); `TrainingFlow.BeginSpawn` uses `RunIds.Scenario` (the episode helper has no caller until part B). ⭐ Measured: `runKey` was ALREADY `<runId>@<role>` (`TrainingService.RunKey`, `TrainingServiceOptions.HostRole`, default `"editor"`), so the editor was right. ⚠ The CGF host composed its `TrainingHost` with the DEFAULT options, so its attempts would have been stored `@editor`: `CgfTraining.Compose` now passes `HostRole = "cgf"`. (The role is a plain string name, not the `NodeRole` flags: a node can hold several; one host has one service and one role name.) Rails `RunIds_ScnAndEpi` and `RunKey_EndsWithTheRole` (`Hrot.Training.Tests`: the default and the `"cgf"` role, a scenario attempt and an episode attempt stored through the service).

⭐ **§43 AS BUILT — PART B (OS-3, OS-5, OS-6; coordinator lane, `2026-12-01`; the flow's episode path):**
- **Which path (OS-3):** a check-in takes the episode path when its spawn point has a site — `TrainingFlow.TryFindSpawn` reads `SpawnArea.Site.Ref.NetworkId` of the `@Start` point into `_siteNet` (≠ 0 ⇒ episode path, instructor-led only; self-training keeps the scenario path). ⭐ **`SpawnArea.Site` is now an `EntityLink`** (was `EntityRef`): a scenario file may not name an entity by network id (S8), so the site is authored `"Site": "@Lane1"` and the loader fills `.Ref` (`DeployProcessorSystem` writes `TraineeOf.Site = Site.Ref`). `SpawnArea` has no wire descriptor, so no twin changed.
- **The states:** `TrainingFlowState.OnSite` is new (his man spawned ONCE, no attempt, no unload). `EpisodeRunning` / `EpisodeDebrief` are NOT enum states but derived, because a blocking debrief state would stop the flow from seeing the next episode (OS-6): `TrainingFlow.Episodes` (the set, each `Running → Judged → Recording → Done`), `EpisodeDebrief` (the last finished one, cleared by `CloseDebrief()` or the next start), `EpisodePreview`, `EpisodesSeen`. Code: `TrainingFlow.Episodes.cs` (partial). The scenario path is untouched (the only edit in it: `BuildDraft`'s indicator loop became `ReadIndicators`, shared).
- **Detecting an attempt:** each frame the flow looks at episode-tagged `MacroInstance` entities it has not looked at (each net id ONCE; 0 B when nothing is new) and takes the ones whose `subject` arg is his `EntityGuid` (`TraineeEvaluation.ArgOf`) — the member instances `MemberEvaluation members:"site"` inserts. Per attempt: attempt id `att-<station>-<clock>-<seq>` (the scenario path's format, one counter); `EpisodeRunStamp(RunIds.Episode(tag.EpisodeId), course, args, argsHash, host, lane, episodeId)`; then `StartAttempt` → (the instance's `EvaluationClose` reaches Ended) → `Preview` → `RecordAttempt`; one service call at a time. Verdict: HIS member root of THIS instance (`MacroOrigin.Instance`), indicators from the member macro's header (`HeaderStepCatalog.Macro`).
- **OS-5 the recording:** `AttemptDraft.Recording = EpisodeRecordingRef(<file>, HostRun = the host's scn- run id, WindowStart = attempt start sim time, WindowEnd = its end)`. ⭐ The scenario path fills NO recording ref today, so there was nothing to reuse: the flow asks a new env delegate `TrainingFlowEnv.RecordingFile` (the editor passes `RecordReplayController.ActiveRecordingModule.FilePath`). null (no recording running) ⇒ no ref. `EpisodeRecorderModule` is not wired.
- **Defaulted (the contract needs it, the design did not say):** the COURSE content ref is the episode's own course instance (`MacroInstance.Macro` of the tagged non-member instance; the member's macro stands in when none) with `TrainingVersion` 0 and the file's sha256 (`HeaderStepCatalog.Course`); `Host` = the loaded host scenario's content ref; `Lane` = the site entity's `RefKey`; `Args` = the course instance's args (null when `{}`). The plan step is the trainee's step with `run.episode == course`; none ⇒ a free episode (judged, shown, nothing kept, as a free scenario). ⭐ An episode step needs a `StepInfo` or the offer says "not in the catalogue": `HeaderStepCatalog.Step` now reads it from the course macro's header `training` block (`area`, `level`, `kind`; skills stay empty). Seeded plan `training/plans/ep-site.json`.
- **Ending (OS-3):** a check-out, or `CheckInElsewhere` while OnSite, ⇒ `OnCheckInClosed` ⇒ Idle, his man leaves. The deploy server's check-out leave now closes his evaluation instance(s) "left" through CE-4733's `CloseEvaluation` (`DespawnTraineeMade(closeReason: "left")`) — ⚠ this also closes a SCENARIO-path trainee's evaluation at a check-out (it was left running); the service itself records the open attempt Aborted "left the lane" (so the flow records nothing after a check-out). ⚠ `CheckInElsewhere` is handled but not railed: the service refuses a second check-in of the same trainee elsewhere (SessionElsewhere), so only a service double could produce it.
- **Three defects found on the way, fixed (node side, serial):** (1) member instances are not nested in the course (inserted with the tag only), so a course stop closed the course but not them and `FindCourseInstance` could pick a member: `FindCourseInstance` skips member instances (`TraineeEvaluation.IsMemberArgs`: both reserved keys `subject` + `parent`), the stop closes every member beside the course, `EpisodeRemovalSystem` waits for every member to be Ended before removing. (2) ⭐ **an evaluation instance's close never woke a rule that was already FINAL** (Achieved — the usual state of a member's standards): `RuleCadence` puts closed/final rules to sleep and only the EXERCISE's phase change woke them, so an Achieved objective never took its close rule and its instance sat Closing until the 10 s deadline (CE-4742 PC-1 was only ever railed with Active objectives). `RuleWakeSystem` now wakes the rules of every instance that is Closing, every frame until Ended (a one-edge wake stalled the child-then-parent cascade on the second course); ids of gone instances are forgotten (an id may be reused). (3) the scenario cue gained `trainee(k).attempt(n).runId|runKey|outcome|endReason|recording[.windowStart|.windowEnd]`, `flow(n).episodes`, `flow(n).episode(i).phase`.
- **Rails:** `TheTrainingFlowTests` — `Flow_OneCheckIn_TwoEpisodes_TwoAttempts`, `Flow_CheckInElsewhere_EndsTheSite` (check-out mid-course: Idle, member closed "left", attempt Aborted, the course goes on), `Flow_Overlapping_TwoAttempts`. **Scenarios** (`live: true`): `tr-episode-site-two-courses`, `tr-episode-checkout-mid`, `tr-run-ids` (rows 1–2 of its catalogue entry; row 3, two trainees of one run, needs a second spawn point and a per-check-in start — not built; the `scn-` id is railed by `Flow_RunId_IsTheLoadsExercise`).

## 44. The late joiner — NotObserved (CE-4744)

*build-state: READY-TO-BUILD (coordinator, `2026-11-30`; TDR-10, feature scenarios `tr-episode-late-join` + FS-7, stations E-36; §31, §40, §42, §43). ✅ Leans L-1…L-4 APPROVED (R-4306; 🔒 user `2026-11-30`: *"L-1 to L-4 approved, go ahead with CE-4744"*).*

**INVENTORY (§44)** — graph via `scripts/cbm.sh`, then grep:
- `search_graph name_pattern ".*(Objective|Member|Trainee|Episode).*" label Class` → 95 (two pages). The machinery is `ObjectiveRules`, `ObjectiveHost`, `ObjectiveChildren`, `MemberEvaluationBehavior`, `ObjectiveCensus`, `EpisodeTag`, `TraineeDebrief*`. ⛔ Nothing about late joins.
- `search_graph ".*(CourseProgress|CourseDefinition|CourseSchedule|TargetMechanism|AimedShot|HitRatio|NotObserved|JoinedAt).*"` → 24. The marksmanship course schedule exists only as **design diagram elements** (not built). `HitRatioBehavior` is built. There is no `NotObserved` symbol.
- `search_code "ObjectiveState.Skipped" limit 200` → 13 results, 17 matches. Grep agrees. **Production readers: 6 sites** that must decide about a new value: `ObjectiveStatus.IsFinal` :98, `ObjectiveRules.Score` :192 + `OnClose` :242, `ObjectiveChildren.Of` (`ObjectiveAggregators.cs:47-60`, 4 refs), `ScenarioVerbs.Outcomes` :272, `SelectionMeanBehavior.RawMeans` :113, `MissionSummaryModel.EventOf` :266. `BountyBehavior` :94 is a writer.
- The wider enum: grep `ObjectiveState\.` → **38 production files, 115 references**. Readers with a default branch that would misread a new value: `PlayerHud.cs:151` (shows Waiting) and `TraineeDebrief.cs:86-88` (go = false). `RulesModel.cs:184/188` falls to grey, which is right.
- `search_graph ".*(Debrief|Indicator|AttemptDraft|AttemptRecord).*" label Class` → 15. `search_graph label Method ".*(Deadline|LateJoin|Joined|Window).*"` in Objectives → 6, none relevant. `search_graph label Interface ".*Objective.*"` → 0.
- Grep `JoinedAtSimTime` → only the declaration (`Records.cs:78`). `AttemptDraft` (`ServiceShapes.cs:38`) has no such field, and `TrainingService.Build` (:354-366) copies none.
- Grep `deadlineSeconds` in `macros/` → **0 files**. All 10 users are scenarios.
- Coverage could not be checked (no `check_index_coverage` in the CLI).

**What a "step" is, measured (Q1).** A course step is **an objective inside HIS member instance**: one of the children of his member root (for example `navigation-level2`'s Checkpoint1…5, Forbidden and CourseTime, every one with `subject: ^subject`). The flow of a late join:
1. `MemberEvaluation members:"site"` runs its census every tick (`MemberEvaluationBehavior.Serve`). The first tick that sees his `TraineeOf` man at the site inserts his member instance through `MacroInsertion`.
2. His objectives Begin at their own first tick (`ObjectiveHost.Enter` :81 → `ObjectiveRules.Begin` :105) as **Active** (or **Inactive** with `startActive: false`), never Pending. Pending is a composite's "no child started".
3. ⇒ His steps start AT HIS JOIN. Nothing of his can "end before he joined" unless a step's end is set on the COURSE's clock.

The only built per-step end is `common.deadlineSeconds`. It is ABSOLUTE world sim time (`DeadlinePassed` :183 against `ObjectiveHost.Now` = `GlobalTime.TotalTime`). Today a late joiner's step whose deadline already passed is set to **Failed** at its first evaluation (e.g. `ReachAreaBehavior.cs:41`). Its parent reads that as a failed required child (`ObjectiveAggregators.cs:58`), so he gets NO-GO, which contradicts TDR-10.

```mermaid
classDiagram
  direction LR
  class ObjectiveState {
    <<enum, Fdp.Toolkits, CHANGED>>
    Pending Active Achieved Failed Inactive Skipped
    NotObserved = 6 NEW
  }
  class EpisodeTag {
    <<Fdp.Core id 84, CHANGED>>
    EpisodeId
    SiteNetworkId
    StartedAt NEW (course start, sim s)
  }
  class ObjectiveHost {
    <<static, CHANGED>>
    Enter(world, self, ...) Frame
    Frame.CourseNow NEW = Now - own EpisodeTag.StartedAt
  }
  class ObjectiveRules {
    <<static, CHANGED>>
    Begin(..., now, courseNow) NotObserved when deadline already behind
    DeadlinePassed(c, courseNow)
    Timing(s, c, courseStart)
    Score() NaN for Skipped and NotObserved
  }
  class ObjectiveChildren {
    <<static, CHANGED>>
    Of() Tally.NotObserved NEW, never failed, no weight
  }
  class WeightedMeanBehavior {
    <<CHANGED>>
    Aggregate() every child NotObserved gives NotObserved
  }
  class MemberEvaluationBehavior {
    <<unchanged>>
    Serve() inserts his member instance at his join
  }
  class TrainingFlow {
    <<Episodes partial, CHANGED>>
    StartEpisode() JoinedAt when SimStart - StartedAt over 1 s
    BuildEpisodeDraft() root NotObserved gives Aborted
  }
  class AttemptDraft {
    <<record, CHANGED>>
    JoinedAtSimTime NEW optional
  }
  class AttemptRecord {
    <<record, exists>>
    JoinedAtSimTime written now
    Indicators[].State notObserved
  }
  class Counted {
    <<CHANGED>>
    SkillScore() skips NotObserved indicators
  }
  class TraineeDebrief {
    <<CHANGED>>
    card: not observed, go null
  }
  ObjectiveHost ..> EpisodeTag : reads own
  ObjectiveHost ..> ObjectiveRules
  ObjectiveRules ..> ObjectiveState
  WeightedMeanBehavior ..> ObjectiveChildren
  MemberEvaluationBehavior ..> WeightedMeanBehavior : its own aggregate
  TrainingFlow ..> EpisodeTag : course start
  TrainingFlow --> AttemptDraft
  AttemptDraft --> AttemptRecord : TrainingService.Build
  Counted ..> AttemptRecord
  TraineeDebrief ..> ObjectiveState
```

*What the class diagram shows that the prose hid:* every change lands in an EXISTING seam. Two are engine-wide, the enum and the tag field. The training side only reads them. No new component, system or registration is added.

```mermaid
sequenceDiagram
  participant D as do-row / instructor
  participant H as CgfEpisodeLoadHandler
  participant M as course MemberEvaluation site
  participant O as his step objectives
  participant R as his member root WeightedMean
  participant F as his TrainingFlow
  participant S as ITrainingService
  D->>H: StartEpisode(course, At)
  H->>H: EpisodeTag{EpisodeId, SiteNetworkId, StartedAt = now}
  Note over D,F: step 1 deadline 4 s course time passes, B not here
  D->>S: checkIn B (late)
  M->>M: census sees B at the site, MacroInsertion of his member instance (tag copied)
  O->>O: first tick, courseNow = now - StartedAt
  O->>O: step 1 deadline 4 is behind, Begin = NotObserved, final
  O->>O: steps 2 and 3 Begin Active, then Achieved
  R->>R: Aggregate excludes NotObserved, Achieved, score 1
  F->>F: sees his instance, StartEpisode, JoinedAt = SimStart
  D->>H: StopEpisode, close (sec 42)
  F->>S: RecordAttempt(draft Go, step-1 notObserved, JoinedAtSimTime)
  S->>S: Build copies JoinedAtSimTime, SkillScore skips step-1
```

*What the sequence shows that prose hid:* NotObserved is decided ONCE, at the step's first tick, from data the step already holds: its own deadline and its own tag. Nothing watches the trainee's arrival, and the verdict path from §43 is unchanged.

| the lean rests on | code: how it IS | design: how it was MEANT |
|---|---|---|
| his steps begin at his join | ✅ `MemberEvaluationBehavior.Serve` + `ObjectiveHost.Enter:81` → `Begin:105` | ✅ stations E-36; §43 OS-2 |
| no built course has a course-timed step except via a deadline | ✅ grep: 0 `deadlineSeconds` in `macros/`; the course schedule is not built (graph) | ⚠ marksmanship T-101 `CourseProgress` will add course-timed rows. The same rule applies to them when built |
| deadlines are absolute world time, so they are wrong in any episode started later | ✅ `ObjectiveRules.cs:183`, `ObjectiveHost.cs:38` | ⛔ searched §15–§18 and §40–§43: no episode clock is designed |
| a required Skipped is NO-GO | ✅ `ObjectiveAggregators.cs:58` | ✅ Scenario Rules SR-117 (:332), E-5 (:562) |
| HitRatio, Sample (mean, timeAbove) and the held-for kinds already count only HIS window | ✅ they accumulate only under `f.Evaluate` (`Measures.cs:58-66`, `MeasureEvidence.Update`), from his Begin | ✅ TDR-10's two examples |
| TimeTo does NOT measure his window | ✅ `Value = target.ChangedAt`, an absolute time (`Measures.cs` TimeTo) | ⛔ searched, none |
| `JoinedAtSimTime` has no writer and the draft cannot carry it | ✅ `Records.cs:78`, `ServiceShapes.cs:38`, `TrainingService.cs:354` | ✅ TDR-10 |
| the flow's episode attempt starts at his join | ✅ `TrainingFlow.Episodes.cs:133` (`SimStart` when his instance is first seen) | ✅ §43 part B |
| a new enum value is safe on the wire | ✅ the State field is a `byte` (`SimDescriptors.cs` `EntityObjectiveStatus`); the IDL enum is regenerated on build | ✅ Scenario Rules S1 |
| proficiency would be dragged down by a 0-scored missed step | ✅ `Counted.cs:11-16` averages every indicator of a skill | ✅ RE-2 (§20) |
| the proven solution: test and LMS practice marks an item never presented as "not attempted" and leaves it out of the denominator (SCORM's `not attempted`, a GO/NO-GO checklist's N/A) | — | ⭐ ADOPTED: excluded, shown, never a fail. The measured reason: SR-117 would otherwise fail him |

**Decision (Q2, Q3, Q5):**
- ⭐⭐⭐ **NotObserved = an objective that BEGINS after its own deadline.** The deadline is read in **COURSE time**: `now − own EpisodeTag.StartedAt`, which is 0 without a tag, so a scenario keeps its meaning.
  - That is the exact signal for "the step ended before he joined".
  - It is decided in `ObjectiveRules.Begin`, ONCE. Triggers and resets are exempt.
  - It is generic: today it changes nothing measured (0 macro deadlines; scenario objectives begin at load).
- ⭐⭐⭐ **(a) a new `ObjectiveState.NotObserved = 6` (L-1).** It is final (`IsFinal`) and its `Score` is NaN.
  - `ObjectiveChildren.Of` counts it in Count and Final, never in Started, Weight or Failed, even when required.
  - A composite whose children are ALL NotObserved is NotObserved itself, so it rolls up.
  - `OnClose` leaves it (final).
  - `ScenarioVerbs.Outcomes` and `SelectionMean.RawMeans` skip it like a non-required Skipped. `MissionSummary` reports it as news. The HUD shows a grey "not observed" mark.
- ⭐⭐ **`EpisodeTag.StartedAt`** (sim s, L-2): stamped by `CgfEpisodeLoadHandler.PrepareCourseEpisode` (:157) with `SiteNetworkId`, and copied whole with the tag (OS-1 precedent: recorded, no migration, no wire descriptor). ⚠ It is stamped at PREPARE, a few frames before the instance exists. That is harmless at the scale of seconds.
- ⭐⭐ **Q5**: a member root that is NotObserved (he joined after the last step) ⇒ `Outcome.Aborted`, `EndReason` "joined after the last step". It is not counted (RE-2). **FS-7 resolved:** NotObserved is a STEP state (`IndicatorValue.State = "NotObserved"`), never an Outcome.
- ⭐⭐ **Q4 — this row:**
  - The flow writes `JoinedAtSimTime = ep.SimStart` when it is more than `LateJoinSeconds` = 1 s past the tag's `StartedAt`. That second covers the census tick and the expansion.
  - `AttemptDraft` gains an optional trailing `JoinedAtSimTime`, and the service copies it.
  - `Counted.SkillScore` and the instructor's "most failed" denominator skip NotObserved.
- **Follow-ups (not this row):** ① `TimeTo` measured from its own begin (his window; it is also wrong in every episode today). It moves N-1…N-4's `course-time` values. ② the scenario path's `JoinedAtSimTime` (a scenario trainee always spawns seconds in, so "late" needs a reference to be designed). ③ the marksmanship schedule's rows as course-timed steps, when it is built.

**Rejected:**
- (b) Skipped plus a flag: the 6 Skipped readers must all learn the flag, and `ObjectiveStatus` gains a wire field (descriptor + 2 translators). One forgetful reader reads NO-GO silently.
- (c) Skipped as it is: SR-117 makes a required Skipped NO-GO, and the debrief prints "Skipped" with go = false.
- Signal = a course-level objective closed, or a phase past: built courses have no course-level step objective, and a member macro sees only `subject`, `parent` and `args`, so it cannot name a course phase trigger.
- Signal = "he came after the course start" alone: it says he was late, not WHICH step he missed.
- A new `Outcome.NotObserved`: a store enum read by RE-2, the stats and the web. `Aborted` already means "no verdict".
- Keeping deadlines absolute: any deadline in an episode started after it is reached fails at once, and that is the defect we would be keying on.

**Design docs checked:**
- TDR-10 / TDR-15 (§18) — *applies*: the ruling itself.
- §43 OS-2 / part B — *applies*: the member instance and the flow's attempt start.
- §42 / §28 — *applies*: the close; NotObserved is final, so the close and settle are unchanged.
- §20 RE-2 — *applies*: what counts.
- Scenario Rules SR-117 / E-5 / S1-e — *applies*: the Skipped-required rule this row must step around, and the deadline's meaning.
- Feature Scenarios `tr-episode-late-join` + FS-7 — *applies*: acceptance; FS-7 is answered above.
- Stations E-36 — *applies*: a late joiner gets his instance at arrival.
- Marksmanship T-101 — *does not apply yet*: it is not built; recorded as follow-up ③.
- §16 V-4 `timeLimitSeconds` — *does not apply*: it ends the course, not a step.

**The build** (one Sonnet worker; run every rail under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`):

| # | seam | change | rail (in the feature's own suite) |
|---|---|---|---|
| B-1 | `ObjectiveStatus.cs:10, :98`; `SimDescriptors.cs` State comment | `NotObserved = 6`; `IsFinal` includes it | `ObjectiveRulesTests.Score_…`: NotObserved is NaN and final |
| B-2 | `EpisodeTag.cs`; `CgfEpisodeLoadHandler.cs:157` | `double StartedAt` = the node's sim time | `MacroExpanderTests.EpisodeTag_CarriesTheSite`: extended with StartedAt on every child |
| B-3 | `ObjectiveHost.cs:41-100`; `ObjectiveRules.cs:105, :140, :183`; the 7 kinds' `DeadlinePassed(…, f.Now)` + `TriggerBehavior.cs:309` | `Frame.CourseNow`; `Begin(…, courseNow)` sets NotObserved, reason "ended before he joined", when `role != Trigger && then == 0 && DeadlinePassed(c, courseNow)`; `Timing` gets `ExpectedAt = StartedAt + deadline`; the kinds call `DeadlinePassed(in c, f.CourseNow)` | `ScenarioRulesTests`: `LateObjective_PastDeadline_BeginsNotObserved`, `Episode_DeadlineCountsFromCourseStart`, `Reset_AfterDeadline_NotNotObserved` |
| B-4 | `ObjectiveAggregators.cs:33-64, :169-183` | the Tally rules above; all children NotObserved gives NotObserved | `ScenarioRulesTests.Score`: `RequiredNotObserved_NeitherPassNorFail` (red-proof: treat it as Skipped ⇒ Failed), `AllNotObserved_RollsUp` |
| B-5 | `ScenarioVerbs.cs:272`, `SelectionMeanBehavior.cs:113`, `MissionSummaryModel.cs:266`, `PlayerHud.cs:151`, `TraineeDebrief.cs:86-88` | skip it; HUD mark; card text "not observed", go = null | `DebriefModelTests.NotObserved_ShownNeitherGoNorNoGo` |
| B-6 | `ServiceShapes.cs:38`; `TrainingService.cs:354`; `Counted.cs:11`; `InstructorStats.cs:97` | the optional draft field; Build copies it; skip NotObserved | `RulesRails.SkillScore_SkipsNotObserved`; `HttpRails`: the draft round trip with and without the field |
| B-7 | `TrainingFlow.Episodes.cs:114-141, :233-256` | `JoinedAt`; a root that is NotObserved gives Aborted "joined after the last step" | `TheTrainingFlowTests.Flow_LateJoin_RecordsJoinedAt_AndNotObserved`, `Flow_JoinAfterLastStep_Aborted` |
| B-8 | `TrainingCue.cs:104` (`attemptField`) | new paths `trainee(k).attempt(n).joinedAt` and `.indicator(<id>).state` (camelCase) | `ScenarioChecksTests.TrainingGrammar_Parses` |
| B-9 | `macros/test/tr-late-steps/Default` (root `Course`, then `Step1` / `Step2` / `Step3` ReachArea r 15 at self, required, deadlines 4 / 30 / none, header indicators `step-1..3`) + `macros/test/tr-episode-late-course` (`members: site` over it) | — | scenario below |

**`tr-episode-late-join`** (`live: true`, `runFor` 30). The do-rows are `history`, `station desk-01` and `c1 begin` at 6, then the late check-in `ci` at **12** (step 1 ended at course time 4, ≈ t 10), then `c1 halt` at 24. Expect rows in the existing grammar, plus B-8:
1. `refusal(ci).code == null`.
2. `trainee(dev-trainee-1).attempts == 1` after `c1 halt`.
3. `attempt(1).runId contains "epi-"`.
4. ⭐ `attempt(1).indicator(step-1).state == "notObserved"` (①, ④).
5. `attempt(1).indicator(step-2).state == "achieved"` and the same for step-3 (②).
6. ⭐ `attempt(1).outcome == "go"` (③). It is decisive: today the deadline FAILS step 1, and Skipped-required would too, so both give `noGo`.
7. `attempt(1).joinedAt > 10` and `< 18`.

⚠ The grammar has no cue for one WORLD objective of a member instance by title, so ④'s on-screen card is railed by B-5, not by the scenario. A second trainee on time (the contrast) needs a second spawn point, as `tr-run-ids` row 3 does; it is not built, so the contrast is the rail B-3.

⭐ **§44 AS BUILT (CE-4744; coordinator lane, `2026-11-30`; user-approved leans L-1…L-4 = R-4306):** rows B-1…B-9 built as written, with these deviations (the table above is the design; this is what the code does):
- **Inventory re-run** (`scripts/cbm.sh search_code` + `git grep` at the base `9dc158fdc4`; `check_index_coverage` is not in the CLI, so completeness is unchecked): `ObjectiveState` is named in **45 production files / 142 references** (89 files / 458 with tests) — not the design's 38 / 115, which counted a narrower pattern. Every reader the design lists was handled (the six `Skipped` sites, `PlayerHud`, `TraineeDebrief`).
- **B-4 correction:** the all-NotObserved roll-up is in ONE place, `ObjectiveHost.CloseComposite` (a composite still Pending/Inactive when its children have all closed NotObserved settles NotObserved before `OnClose` would make it Skipped). It is NOT in `Aggregate`. `IndicatorValue.State` is the string `NotObserved` (PascalCase); the cue grammar reports it camelCase (`notObserved`).
- **B-9 content:** `tr-late-steps` Step 1 is a ReachArea 5 km from the trainee, so the scenario fails (NO-GO) with NotObserved disabled — a step he could not reach is Failed, not Achieved. Red-proved: `BeginsAfterItsDeadline` disabled ⇒ `step 1 ended before he joined` and `the verdict is GO` both FAIL. `tr-episode-late-join` passes (9 rows); at the base it fails.
- **B-7 rails:** `Flow_LateJoin_RecordsJoinedAt_AndNotObserved`, `Flow_JoinAfterLastStep_Aborted` (plan `ep-late-flow` created by the rail; an episode with no plan step is "free" and records nothing). `Provisional` is now built only once the member root is closed (`MemberRootClosed`), so the draft reads the root after its close verdict, not the moment the close begins.
- **Parallel checks:** every rail above ran under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`. `scripts/stepped-hash.py --threads 1,4,8 --scenario tr-episode-late-join` runs but is NOT comparable: it drives no scripted station, so the world is at 2 s with 6 entities (before the course starts at 6 s and the check-in at 12 s) and the three runs take different step counts. The new per-frame code is one `HasComponent` + `GetComponentRO` read of the objective's own entity (`CourseStartOf`), no allocation.
- **B-3 deviation:** `ObjectiveRules.Begin` is UNCHANGED; the late check is a separate `ObjectiveRules.BeginsAfterItsDeadline(ref s, in c, role, courseNow, now)` called by `ObjectiveHost.Enter` right after the `then != 0` guard, so a reset or a `then`-chained objective never reads NotObserved. `Timing(…, courseStart)` makes `ExpectedAt = courseStart + deadline`. `Frame.CourseNow` = `now - EpisodeTag.StartedAt` (0 outside an episode, so every non-episode scenario is unchanged); the kinds read the deadline against `f.CourseNow`.
- **B-4 deviation:** the all-NotObserved roll-up fires only while the close is open (`ExercisePhase != Running`). Children begin on staggered ticks, so rolling up earlier made the Course root read NotObserved while only step 1 had begun.
- **B-6/B-9:** `HeaderStepCatalog.Macro(library)` strips a trailing `/Default` (the member macro path carries it; indicators were empty without). `HudMark.NotObserved` was APPENDED to the enum (no value shifts).
- **L-4 content:** `macros/test/tr-ended-steps` + `tr-episode-ended-course` (every step has a deadline ≤ 6 s) feed `Flow_JoinAfterLastStep_Aborted`; `Flow_LateJoin_RecordsJoinedAt_AndNotObserved` uses `tr-episode-late-course` on host `tests/tr-episode-late-join`.
- **Not built:** follow-ups ①–③ above.
- ⭐ **L-3 is a behaviour change for EVERY deadline objective, in or out of an episode (deliberate, measured):** an objective whose first tick finds its `deadlineSeconds` already past now reads `NotObserved` where it read `Failed` at the base `9dc158fdc4`. Outside an episode the deadline is read in world time (`StartedAt` = 0), so a scenario objective that is CREATED late with an absolute deadline already behind the clock changes verdict. Measured: `ScenarioRulesTests.P5_MembersBySide_ServesARespawnedMan_AggregatePointsSums` built a `ReachArea` with `deadlineSeconds: 1` at world time ≈ 4.5 s and expected `Failed`; it now reads `NotObserved`. The test's premise (a deadline already past at creation) is exactly what L-3 reclassifies, so the test now sets the deadline just AHEAD of the objective's first tick (`Now + 1.25`). The 1.25 s margin is NOT absorbing a new tick: the objective's components land at the merge and it begins one or more ticks after creation (the `if (!f.Ready) return` of CE-4568, present at the base). The dv-/tr- sweep in the report lists any scenario whose verdict moved for the same reason.
- ✅ **L-7 — an episode stopped AT a late join (CE-4788, BUILT `2026-12-03`).** Two halves, both measured on `tr-episode-stop-at-join` (two trainees on the site; DEV-001 checks in late, the stop lands on the first frame his station flow starts his episode attempt — the anchor `flow(1).episodes >= 1`): ① the member ROOT waits for its children — they are linked in the frame they appear (`60a42f55ec`, with CE-4796), so a root closing in that frame no longer settles `Skipped` "never became active" over zero linked children; ② a STEP closed in the very tick it BEGAN was never observed once ⇒ `NotObserved` "closed before it was observed" (`ObjectiveHost.Enter`, the one place a begin and a close meet) — before it, a step not yet past its deadline (the course's Step 2 / Step 3) read `Failed` "not achieved by the end" and rolled the root up to NO-GO. ⇒ his steps and root read `NotObserved`, his attempt `Aborted` (the flow's L-4 branch), never NO-GO; the other trainee's NO-GO is unchanged. ⚠ Engine-wide like CE-4744's L-3: any objective closed in its first tick, in or out of an episode (measures and captures excepted). ⚠ The attempt's end reason is L-4's "joined after the last step" — true for the steps' shape, imprecise for a stop; a sharper sentence is a follow-up. Rails `CE4788_ARootClosedWithinATickOfCreation_WaitsForItsChildren_AndReadsNotObserved` · `CE4788_StepsClosedInTheTickTheyBegan_ReadNotObserved_EvenBeforeTheirDeadline`. ⛔ HISTORY: filed `2026-12-01` as *a member root that closes before it has seen its children* — the root half only; the step half was found by the scenario.

## 45. Death, respawn and re-check-in (CE-4745)

*build-state: BUILT `2026-12-01` (CE-4745; AS BUILT at the end of this section, deviations marked) — was READY-TO-BUILD (R-4308 — leans L-1…L-3 APPROVED, 🔒 user `2026-12-01`: *"Otherwise approved"*); coordinator, `2026-11-30`; TDR-11, TDR-13, feature scenarios `tr-episode-death-fail`, `tr-episode-death-continue`, `tr-episode-recheckin`; §42, §43, §44; stations E-4, §8, TST-4; Player Join D-14). ⚠ Leans **L-1, L-2 and L-3 need the user** (each reads a word of TDR-11 or a scenario row that the ruling does not settle). L-4…L-6 are coordinator calls.*

**INVENTORY (§45)** — graph via `scripts/cbm.sh`, then grep:
- `search_graph name_pattern ".*(Death|Dead|Died|Kill|Respawn|Incapacit).*" label Class` → 24. The death machinery is combat-side: `DeathCrossings` (`Combat/DeathCrossings.cs:16`, the alive→dead crossing rule), `KillFeed`, `KillerVictimTable`, `MobilityKill`. ⛔ Nothing in training.
- `search_graph name_pattern ".*(Respawn|Revive|Died|OnDeath).*" label Method` → 29. `DeployProcessorSystem.RespawnDelay`, `CombatLife.Revive` / the `revive` do-row, and the railed GAME-player death (`GameplayDeployServerTests.ADeadUnit_MakesTheSlotDead_ThenChoosingAtTheRespawnTime`, `GameplayDeployFlowTests.WithARespawnDelayOfZero_TheFlowStaysDead…`). ⛔ No trainee death rail.
- `search_graph name_pattern ".*(Trainee|CheckIn|Census|MemberEvaluation|TrainingFlow).*" label Class` → 15. ⚠ The index lags HEAD (it has no `TrainingFlow`, no `TraineeEvaluation`), so those two were read by grep.
- `search_code "onDeath" limit 100` → 13 results: only this document, the feature scenarios, the tracker and the plan. ⛔ No code.
- Grep: `Dead|Health|died|death` in `TrainingFlow*.cs` → ONE production hit, the scenario path (`TrainingFlow.cs:530`). `Health|Alive` in `ObjectiveCensus.Trainees` / `TraineesAtSite` (`ObjectiveCensus.cs:163-175`) → none. `CloseEvaluation` → 3 sites (`TrainingGate.cs:36`, `CgfTraining.cs:33`, `EditorSubsystem.cs:1650`; called only from `DespawnTraineeMade`, `DeployProcessorSystem.cs:532`). `PlayerSlotState.Dead` writer → `DeployProcessorSystem.cs:815` only.
- Coverage could not be checked (no `check_index_coverage` in the CLI).

**What happens today, measured (Q1–Q3):**
1. **His man dies** (`Health.Current ≤ 0`, `PossessionSystem.Alive`, `Possession.cs:429`). The deploy server's slot goes Playing → Dead (`DeployProcessorSystem.cs:811-818`) and, after the World Environment's `respawnDelay` (default 10 s, 0 = observe for good; `:836`), Dead → Choosing (`:824-829`). His station's `DeployFlowSystem` follows (`DeployFlowSystem.cs:369-384`).
2. **The scenario path** ends his attempt at the seat's Dead: `TickRunning` builds the draft at once with reason "his man died" (`TrainingFlow.cs:530`; no rail). `onDeath` is not read; the §33 diagram's label "(onDeath fail)" does not hold as built.
3. **The episode path does nothing.** `TickOnSite` (`TrainingFlow.Episodes.cs:84-92`) never looks at the seat. His member instance keeps evaluating a corpse until the course stops; the attempt is then judged with the course's reason ("stopped"). Nobody re-requests a man.
4. **The evaluation does nothing either.** `TraineesAtSite` has no health filter, so the corpse stays a census member; his instance was served already, so nothing changes (`MemberEvaluationBehavior.cs:206-211`). ObjectiveHost has no "subject died" guard.
5. **The census key is the man's network id** (`Served` Ids16, `:209-211`, `IsServed :300`), and the args carry his `EntityGuid` as `subject` (`:222`). ⇒ A respawned man is a NEW member and would get a NEW member instance, and the flow would open a NEW attempt for it.
6. **A respawn is a re-request, and the server already accepts it.** `StationHoldsAMan` counts only a live man (`:505-515`); the validated check-in cache survives a death (`:471`, dropped only on a Leave, E-69); `SpawnTrainee` stamps `TraineeOf {key, checkIn, site}` on the NEW man in his creation components (`:498-501`, `:625-628`); a dead man holds no spawn point (`SpawnPoints.cs:56`). The new man is named `<role> <n+1>` (`:618-621`).
7. **A re-check-in is already a new attempt** (Q3). A check-out closes his instance "left" and the service records the open attempt Aborted (`DespawnTraineeMade :525-536`, §43 part B). A new check-in gets a new id and spawns a new man; the census serves him and the flow (reset to Idle) mints a new attempt. ⇒ ~~`tr-episode-recheckin` should pass with content only~~ ⛔ SUPERSEDED (as built): it needed the site course to keep serving (AS BUILT, "holdOpen").

```mermaid
classDiagram
  direction LR
  class MemberEvaluationParamsJsonDto {
    <<Hrot.Core, CHANGED>>
    onDeath NEW fail or continue
  }
  class MemberEvaluationBehavior {
    <<CHANGED>>
    Block.OnDeath NEW
    Block.Keys Ids16 NEW, check-in hash per served slot
    Block.DeadSeen ushort NEW
    Serve() trainee modes keyed by check-in
  }
  class ObjectiveCensus {
    <<unchanged>>
    TraineesAtSite()
    Trainees()
  }
  class TraineeEvaluation {
    <<CHANGED>>
    CloseFor(world, man, reason) skips a closing instance
    Died = "died" NEW
    Respawned = "respawned" NEW
  }
  class RuleAfterPhase {
    <<existing>>
    Run(world, self, action) serial follow-up
  }
  class InstanceClose {
    <<existing, sec 28>>
    Close()
    Settle()
  }
  class DeployProcessorSystem {
    <<existing, unchanged>>
    Progress() Playing to Dead to Choosing
    HandleTrainee() re-request accepted
    SpawnTrainee() stamps TraineeOf
  }
  class DeployFlowSystem {
    <<existing>>
    Dead then Choosing
    RequestTraining()
  }
  class TrainingFlow {
    <<Episodes partial, CHANGED>>
    TickOnSite() respawn after Dead
    ScanForEpisodes() next LIFE joins the open attempt
    JudgeWhenEnded() waits on respawned
  }
  class StationDef {
    <<CHANGED>>
    Spawns NEW per scenario
  }
  class TraineeOf {
    <<existing>>
    TraineeKey CheckIn Site RunId
  }
  MemberEvaluationParamsJsonDto ..> MemberEvaluationBehavior : Resolve
  MemberEvaluationBehavior ..> ObjectiveCensus : members
  MemberEvaluationBehavior ..> TraineeOf : key = CheckIn
  MemberEvaluationBehavior ..> RuleAfterPhase : close on death or respawn
  RuleAfterPhase ..> TraineeEvaluation
  TraineeEvaluation ..> InstanceClose
  TrainingFlow ..> DeployFlowSystem : re-request on the same check-in
  DeployFlowSystem ..> DeployProcessorSystem : DeployRequest
  DeployProcessorSystem ..> TraineeOf : stamps the new man
  TrainingFlow ..> StationDef : its spawn point
```

*What the class diagram shows that the prose hid:* the server side needs NO change. A death, a respawn and the new man's `TraineeOf` are all built. What is missing is who REACTS: the course's evaluation (which knows `onDeath` and owns the census) and the station's flow (which owns the attempt and the re-request).

```mermaid
sequenceDiagram
  participant K as kill (do-row set Health 0)
  participant P as deploy server
  participant St as his station DeployFlow
  participant F as his TrainingFlow (OnSite)
  participant M as course MemberEvaluation (site)
  participant A as RuleAfterPhase (serial)
  participant L1 as life 1 instance
  participant L2 as life 2 instance
  K->>P: Health 0
  P->>St: slot Dead (respawn at now + delay)
  F->>F: seat Dead seen, attempt marked died
  M->>M: served man dead, first sight
  alt onDeath fail (default)
    M->>A: CloseFor(man, "died")
    A->>L1: InstanceClose.Close
    L1-->>F: Ended, reason died
    F->>F: judge from life 1 root, RecordAttempt
  else onDeath continue
    Note over M,L1: life 1 stays open, attempt stays open
  end
  P->>St: slot Choosing (after the delay)
  F->>St: RequestTraining(same check-in)
  St->>P: DeployRequest
  P->>P: StationHoldsAMan false, cache hit, SpawnTrainee stamps TraineeOf
  alt onDeath fail
    M->>M: new man, served check-in: skip in this course
  else onDeath continue
    M->>A: CloseFor(old man, "respawned")
    M->>L2: MacroInsertion of life 2 (salt = new net id)
    F->>F: life 2 of HIS man, same EpisodeId: rebind the open attempt
    L1-->>F: Ended, reason respawned: ignored
    L2-->>F: Ended at the course stop: judge from life 2 root
  end
```

*What the sequence shows that prose hid:* `onDeath` decides only two things — whether life 1 closes at the death, and whether the census serves his next man in THIS course. The respawn itself, and its `TraineeOf`, are the same path in both modes.

```mermaid
stateDiagram-v2
  [*] --> LifeRunning : his member instance appears (StartAttempt)
  LifeRunning --> Judged : the life Ended, reason not respawned (stop, died, left)
  LifeRunning --> HisManDead : seat Dead, onDeath continue
  HisManDead --> LifeRunning : life n+1 served for his new man (rebind, same attempt id)
  HisManDead --> Judged : the course ends first (reason died)
  Judged --> Recorded : Preview, RecordAttempt
  Recorded --> [*]
```

*What the state diagram shows that prose hid:* one attempt id spans every life in one course; only `HisManDead` is new. Under `fail` there is no way back from a death, because the life closes "died" and the census never serves him again in that course.

| the lean rests on | code: how it IS | design: how it was MEANT |
|---|---|---|
| a death is the slot's Playing → Dead, i.e. Health ≤ 0 | ✅ `DeployProcessorSystem.cs:811-818`, `Possession.cs:429` | ✅ Player Join D-14 / §10 |
| the station returns to Choosing after the delay, for a trainee too | ✅ `:824-829`, `DeployFlowSystem.cs:369-384` (the slot path is shared) | ✅ D-14. ⚠ railed for a game player only |
| neither the episode flow nor the evaluation reacts to a death | ✅ `TrainingFlow.Episodes.cs:84-92`; `ObjectiveCensus.cs:163-175`; `MemberEvaluationBehavior.cs:206-211` | ⛔ searched §42–§44, none |
| a respawned man is a new census member (key = net id) | ✅ `:209-211`, `:300` | ⛔ searched, nothing on a trainee's identity across bodies |
| the server accepts a re-request after a death and stamps TraineeOf on the new man | ✅ `:505-515`, `:471`, `:498-501`, `:625-628`; `SpawnPoints.cs:56` | ✅ TDR-11 "the server stamps the new man"; TST-4; stations E-4 "a death in a group scenario repeats it" |
| a re-check-in already yields a new attempt | ✅ §43 part B (`DespawnTraineeMade` "left", the service's Aborted, a new check-in id) | ✅ TDR-11 |
| closing another entity's instance from the brain phase is a serial follow-up | ✅ `ObjectiveHost.cs:155-175` (`RuleAfterPhase.Run`) | ✅ CLAUDE.md parallel table; TDR-13 |
| Health, TraineeOf and EntityGuid are declared reads | ✅ `BrainReads.cs:18`; `AiBrainReads.cs:38-39` | ✅ TDR-13 |
| `onDeath` belongs to the course author's file | ✅ the course macro is one `MemberEvaluation` (`macros/test/tr-episode-late-course`) | ✅ TDR-11 "as the course says" |
| SR-72's "a casualty's instance stays and keeps its result" binds roster / side | ✅ `MemberEvaluationBehavior.cs:25-31` | ✅ Scenario Rules E-1 (:558), SR-72 (:1656) — trainee modes are newer (CE-4743) |
| a life's subject is bound when it is expanded | ✅ `subject` arg = his `EntityGuid` (`:222`), read into each rule's `ObjectiveCommon.Subject` | ✅ SR-45 |
| a kill needs no new do-row | ✅ `set {who, component, patch}` (`ScenarioChecks.cs:494-500`); precedent `ua-revive` (`Health.Current`) | ✅ Scenario Regression §3 |
| two trainees cannot stand on one site today | ✅ `TryFindSpawn` reads only the header `start`; `ToStationDef` drops `Spawns` (`Equipment.cs:126`); a second man on the same point is `SpawnTaken` | ✅ stations §8 (per-scenario station spawns); `tr-run-ids` row 3 "not built" |
| the proven solution: one ATTEMPT holds many LIVES (an LMS attempt spans suspend/resume; a game keeps the player across respawns) | — | ⭐ ADOPTED for `continue`: one attempt per check-in per course. ⛔ The cross-life merge is NOT adopted: a life's rules are bound to one body (row above), so merging = rebinding every rule of an instance |

**Decision:**
- ⭐⭐⭐ **`onDeath` is a `MemberEvaluation` param** (`"fail"` default · `"continue"`), valid only with `members: "trainees" | "site"` (L-4). Roster / side keep SR-72 unchanged.
- ⭐⭐⭐ **The course's evaluation reacts, keyed by the CHECK-IN** (L-5). For trainee modes the served key becomes `hash(TraineeOf.CheckIn)`; an empty check-in falls back to the net id. Per tick, each served trainee is:
  - **alive, same man** → nothing (as today);
  - **dead, first sight** → `fail`: a follow-up `CloseFor(man, "died")`; `continue`: nothing, his life stays open;
  - **a new man for a served check-in** → `fail`: not served in this course; `continue`: follow-up `CloseFor(old man, "respawned")`, then a NEW life instance for the new man;
  - **dead and never served** → skipped (a corpse is never a new member, "③ the dead man no longer counts").
- ⭐⭐⭐ **The station's flow respawns and keeps one attempt per course.** OnSite: after the seat's Dead → Choosing, the flow re-requests his man on the SAME check-in (the server stamps the new `TraineeOf`). A new member instance of HIS man whose `EpisodeId` has an open attempt joins that attempt as its next life (same attempt id). A life Ended with reason "respawned" is ignored. An attempt judged while his man is dead says "died".
- ⭐⭐ **L-1 (user):** `fail` CLOSES his life at the death and his verdict stays his member root (TDR-3): a step not yet achieved fails by its close rule. It is not a forced NO-GO. A course that wants death itself to be NO-GO after the steps adds a required `Protect` of `^subject` (`TargetObjectives.cs:92`).
- ⭐⭐ **L-2 (user):** under `continue` the verdict is the LAST life's root. The dead life's achievements do not carry. A step whose course-time deadline passed while he was dead reads `NotObserved` (§44 composes: "no data for when he was not there").
- ⭐⭐ **L-3 (user):** the course's own root (the MemberEvaluation aggregate) counts every LIFE; a dead life is a failed member of the COURSE. "The dead man no longer counts" is read as: not a member of any census, and not part of HIS verdict.
- ⭐ **L-6:** the scenario path keeps FL-4 (any death ends the attempt; the reason becomes the shared "died"). `continue` on the scenario path is a follow-up.
- ⭐ **Two trainees on one site** (the fail row ②): the station's per-scenario spawn (`stations.json` `spawns`, stations §8) overrides the header `start`. It also unblocks `tr-run-ids` row 3.

**Rejected:**
- The deploy server closes his life at the slot's Dead, as it does for "left": it would read the course's `onDeath` from another module's blackboard, and the census that decides who is served lives in the evaluation.
- `onDeath` in `EpisodeSpec` or the StartEpisode args: one course would judge death differently per start, and TDR-11 says "the course".
- `onDeath` in the plan step: management data must not change how the world judges.
- `onDeath` in the course macro header's `training` block: the brain phase cannot read the host-side header catalogue.
- One instance rebound to the new man: every rule's subject is bound at expansion, and the evidence of two bodies would mix.
- Census keyed by `TraineeKey`: a re-check-in would not be served, which breaks TDR-11's "a re-check-in is a NEW attempt".
- A new attempt per life: breaks `continue`'s "the same attempt id stays open".
- A forced NO-GO on death: a second owner of the verdict (TDR-3).
- Despawning the corpse at a respawn: the body is world state (kill feed, wreck rules), and the census skip already makes it not count.
- Excluding a superseded life from the course root (the L-3 alternative): it needs a new close outcome in `ObjectiveHost.CloseComposite`, an engine-wide change for a course statistic nobody stores as a verdict.

**Design docs checked:**
- TDR-11 / TDR-13 (§18) — *applies*: the ruling; the follow-up close and the server's creation path are the "commands".
- §42 — *applies*: a life ends by `InstanceClose`; the flow judges at Ended.
- §43 OS-2 / OS-3 / part B — *applies*: the site census, the flow's episode path, the check-out close "left".
- §44 L-1 / L-3 — *applies*: a respawned life is a late joiner for course-timed steps.
- §33 FL-4 — *applies, unchanged*: the scenario path; its diagram's "(onDeath fail)" label is folded as "any death" (L-6).
- Stations E-4 — *applies*: a death repeats the outfitting. E-69 — *does not apply*: it is about episodes adopting the man between courses, not about deaths. §8 `spawns` — *applies*: the per-station spawn point. TST-4 — *applies*: the server stamps `TraineeOf`.
- Player Join D-14 / §10 — *applies*: death → Choosing after the scenario's respawn delay.
- Scenario Rules E-1 / SR-72 — *applies to roster / side only*: unchanged; the trainee modes gain `onDeath` (a line to fold there, B-9).
- Feature Scenarios §4.4 rows — *applies*: acceptance, below.
- Scenario Regression §3 (`set`), §13 (the training cue), `fighting` — *applies*: no grammar gap.

**The build** (one Sonnet worker; every rail under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; L-1…L-3 wait for the user, the rows below assume the leans):

| # | seam | change | rail (in the feature's own suite) · 🔴 red-proof |
|---|---|---|---|
| B-1 | `ObjectiveParamsJsonDtos.cs:320-335`; `MemberEvaluationBehavior.cs:41-58` (Block), `:67-80` (Resolve), `:91-110` (ValidateParams) | `onDeath` string; `Block.OnDeath` byte (0 fail, 1 continue); refused unless `members` is trainees / site, or not `fail` / `continue` | `ScenarioRulesTests`: `OnDeath_RefusedWithRoster`, `OnDeath_UnknownValueRefused` · 🔴 drop the members check |
| B-2 | `MemberEvaluationBehavior.Serve :163-233`, `MakeRoom :314-322` | trainee modes: `Block.Keys` (Ids16, FNV of `TraineeOf.CheckIn` bytes, no `ToString`) beside `Served` (the man's net id), `Block.DeadSeen` (ushort, one bit per slot); `MakeRoom` compacts all three together; the four cases of the Decision; the closes through `RuleAfterPhase.Run(world, self, w => TraineeEvaluation.CloseFor(w, man, reason))` (the man resolved inside the follow-up); the new life's insertion salt = its net id | `ScenarioRulesTests` (the `SiteMembers_*` suite): `SiteMembers_Death_Fail_ClosesOnlyHisInstance` (two trainees, one killed: his instance Closing "died", the other Running) 🔴 no close · `SiteMembers_Death_Fail_RespawnNotServedAgain` 🔴 key by net id · `SiteMembers_Death_Continue_NewLife_OldClosedRespawned` 🔴 skip the old close · `SiteMembers_Corpse_NeverServed` 🔴 drop the alive check · `SiteMembers_EmptyCheckIn_KeysByMan` · `SiteMembers_DeadServed_SteadyTick_ZeroAlloc` (`GC.GetAllocatedBytesForCurrentThread` == 0 over 100 ticks) · the existing roster casualty rail stays green |
| B-3 | `TraineeEvaluation.cs:22-38` | `public const string Died = "died", Respawned = "respawned"`; `CloseFor` leaves an instance already Closing / Ended untouched | `CloseFor_AlreadyClosing_KeepsReasonAndTime` 🔴 close again |
| B-4 | `TrainingFlow.Episodes.cs:84-92` (TickOnSite); `TrainingFlow.cs:380-421` (TickSpawning), `:128` | OnSite: the seat's Dead sets `_sawDead` and marks every Running attempt `Died`; then Choosing ⇒ a respawn: `_manSubject = ""`, `_requested = false`, `State = Spawning` with `_respawning`, which on Playing returns to OnSite and never calls `ResetEpisodes`; a refusal sets `LastRefusal`, stays OnSite and asks again after 2 s wall | `TheTrainingFlowTests.Flow_Death_RespawnsOnTheSameCheckIn` (a new man, his `TraineeOf` key and check-in, the episodes list kept) 🔴 no re-request |
| B-5 | `TrainingFlow.Episodes.cs:102-114` (ScanForEpisodes), `:227-245` (JudgeWhenEnded), `:248-273` (BuildEpisodeDraft) | a new instance of HIS man with an open (Running) attempt of the same `EpisodeId` ⇒ rebind (`InstanceNet`, `Lives++`, `Died = false`, `Provisional = null`), no `EpisodesSeen++`; reason `Respawned` ⇒ keep waiting; a draft built while `Died` says `Died` | `Flow_Death_Fail_RecordsDied_NoSecondAttempt` 🔴 nid key (B-2) · `Flow_Death_Continue_OneAttemptTwoLives_VerdictFromTheLast` 🔴 judge the respawned life · `Flow_Death_Continue_CourseEndsWhileDead_ReasonDied` |
| B-6 | `TrainingFlow.cs:530` | the scenario path's reason is `TraineeEvaluation.Died` (L-6; behaviour unchanged) | — (no rail existed; `Flow_Scenario_DeathEndsTheAttempt` added) |
| B-7 | `StationDefs.cs:13`; `Equipment.cs:126`; `TrainingFlow.TryFindSpawn`; `training/stations.json` | `StationDef.Spawns` (trailing, optional), copied from the row; the station's spawn for the loaded scenario wins over the header `start`; seed station `desk-02` (node `desk-02`) with `spawns` naming `@Start2` in the death host scenarios | `Flow_StationSpawn_OverridesTheHeaderStart` 🔴 ignore the station |
| B-8 | content | `macros/test/tr-life-steps/Default` (root `Course` WeightedMean; `Step1` ReachArea r 15 at self, required; `Step2` ReachArea 5 km, required, `deadlineSeconds` 4; header indicators `step-1`, `step-2`) · `macros/test/tr-episode-death-course` (`members: site` over it) · `macros/test/tr-episode-continue-course` (the same + `onDeath: continue`) · host scenarios with `@Lane1`, `@Start`, `@Start2` and World `respawnDelay: 2` · plan `training/plans/ep-life.json` (one episode step per course) | the three scenarios |
| B-9 | design fold-back | Scenario Rules E-1: one line (trainee modes follow `onDeath`; SR-72 for roster / side); §33's diagram label; the feature catalogue's as-built; this section's AS BUILT | — |

⭐ Each scenario's course starts at 6 s (course time 0); `Step2`'s deadline passes at ≈ 10 s; the kill is at 13 s; with `respawnDelay` 2 the new man stands at ≈ 16 s; the stop is at 24 s; `runFor` 30, `live: true`. The man of station 1 is `Trainee 1` (the server's `<role> <n>`; ⚠ to confirm on the first run — `set` on a server-spawned man has no precedent in a `tr-` scenario).

**`tr-episode-death-fail`** — do: `history` (both trainees on `ep-life`), stations `desk-01` and `desk-02`, `ci` (DEV-001) and `ci2` (DEV-002), `c1 begin` (`test/tr-episode-death-course` at `@Lane1`), `kill` at 13 (`set {who: "Trainee 1", component: "Health", patch: {Current: 0}}`), `c1 halt` at 24. Expect:
1. ⭐ `trainee(dev-trainee-1).attempts == 1` after `kill+2`, before `c1 halt`. It is decisive: today his attempt is recorded only at the stop.
2. `trainee(dev-trainee-1).attempt(1).outcome == "noGo"` and `.endReason contains "died"` (①).
3. ⭐ `trainee(dev-trainee-1).attempts == 1` atEnd: his respawned man got no second attempt in this course (decisive against the net-id key).
4. `field` who `"*"`, `fighting: true`, path `TraineeOf.TraineeKey` == `"dev-trainee-1"`, after `kill+4`: a LIVING man carries his `TraineeOf` (the respawn).
5. `flow(2).episode(1).phase == "running"` after `kill`, before `c1 halt` (②).
6. `trainee(dev-trainee-2).attempt(1).endReason contains "stopped"` atEnd (②).

**`tr-episode-death-continue`** — do: as above with one trainee, the course `test/tr-episode-continue-course`. Expect:
1. ⭐ `flow(1).episode(1).phase == "running"` after `kill+4`, before `c1 halt`, and `trainee(dev-trainee-1).attempts == 0` in the same window (① the attempt stays open).
2. `flow(1).episodes == 1` atEnd (① one attempt id across two lives).
3. `field` who `"*"`, `fighting: true`, `TraineeOf.TraineeKey` == `"dev-trainee-1"` after `kill+4` (②).
4. ⭐ `trainee(dev-trainee-1).attempt(1).outcome == "go"` atEnd (③). It is decisive: life 1 failed `Step2` at its deadline, so a verdict that counted the dead man reads `noGo`.
5. `trainee(dev-trainee-1).attempt(1).indicator(step-2).state == "notObserved"` atEnd (L-2 with §44).

**`tr-episode-recheckin`** — do: `tr-episode-checkout-mid`'s rows, plus `ci2` (desk-01, DEV-001) at 14. Expect:
1. `refusal(ci2).code == null`.
2. ⭐ `trainee(dev-trainee-1).attempts == 2` atEnd (① a NEW attempt: the store keys an attempt by its id and `StartAttempt` is idempotent, so two records are two ids).
3. `attempt(1).outcome == "aborted"` and `attempt(1).endReason contains "left"` (②).
4. `attempt(2).runId contains "epi-"` and `flow(1).state == "onSite"` after `ci2+4`, before `c1 halt`.
5. `attempt(2).joinedAt > 14` (he rejoins a running course: §44).

⚠ **No grammar gap.** The kill is the existing `set` row; a living trainee is the existing `fighting` filter on a `field` cue. There is no `attempt(n).id` cue, and row 2 makes it unnecessary.
⚠ **Could any scenario pass today?** ⛔ SUPERSEDED: measured at base, `tr-episode-recheckin` FAILS (the course had settled on its one member and served nobody new) — see AS BUILT. The two death scenarios cannot: no close at death, no respawn on the episode path, and no second spawn point.

**AS BUILT (coordinator build worker, `2026-12-01`, CE-4745 rows B-1…B-9).** The design above stands except for the deviations below (each found by a run, not by reading).
- **B-1.** `onDeath` on `MemberEvaluationParamsJsonDto` / `Block.OnDeath`; refused unless `members` is `trainees` / `site` (any value, `fail` included, with roster / side / absent) or the value is not `fail` / `continue`. Rails `OnDeath_RefusedWithRoster`, `OnDeath_UnknownValueRefused`.
- **B-2.** `Block.Keys` (Ids16, FNV-1a of the `TraineeOf.CheckIn` bytes, the man's net id when it is empty) + `Block.DeadSeen` (ushort), compacted with `Served` in `MakeRoom`; the four cases as written; closes through `RuleAfterPhase.Run` (`CloseLife`); a new life's insertion salt is its net id (as before). Rails in `ScenarioRulesTests.MemberEvaluation.cs`: `SiteMembers_Death_Fail_ClosesOnlyHisInstance`, `…_Fail_RespawnNotServedAgain`, `…_Continue_NewLife_OldClosedRespawned`, `SiteMembers_Corpse_NeverServed`, `…_EmptyCheckIn_KeysByMan`, `…_DeadServed_SteadyTick_ZeroAlloc` (compares a world with a dead served man to one without: the harness itself allocates), all red-proved. Plain and under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`.
- ⛔ **DEVIATION (new, load-bearing): a SITE course keeps its verdict OPEN while it runs (`holdOpen`).** `WeightedMeanBehavior.Aggregate(…, holdOpen)`; `MemberEvaluation` passes `members == site && phase Running`. Why: measured at base, `tr-episode-recheckin` and a late `kill` both failed because the course-level composite settles (Achieved / Failed) the moment every member root it HAS is final, and a settled composite serves nobody — no death's next man, no re-check-in. ~~`members: trainees` (the scenario path) keeps settling early (CE-4795).~~ ⛔ SUPERSEDED `2026-12-04` — ✅ **CE-4795 BUILT: the trainees mode holds open too** (`holdOpen: members ≥ trainees && phase Running`), because a trainee may check in on the scenario path after the first one has finished. Safe for content, measured: every one of the 67 `members: trainees` scenarios that end the exercise do it on `ScenarioTime`, none on the evaluation settling; no expect row reads the evaluation itself; each verdict is read from the trainee's OWN member instance (`TraineeEvaluation`), and the composite still settles at the close (`OnClose`, phase not Running). Rail `Trainees_StaysOpen_AndServesALateTrainee_AfterTheFirstMemberIsFinal` (red-proved: Active expected, Achieved before); scenario `tr-scenario-two-trainees-late` (red-proved: only *DEV-002's station drafts his own GO* failed before the fix). ⚠ The scenario path records an attempt only when the trainee confirms his debrief, so a scripted run judges `flow(n).verdict`, not `trainee(x).attempt(1)`. Rail `SiteMembers_CourseStaysOpen_WhileItsOnlyMemberIsFinal`, red-proved.
- **B-3.** `TraineeEvaluation.Died` / `Respawned`; `CloseFor` skips an instance already closing / ended (the first reason and time stand). Rail `CloseFor_AlreadyClosing_KeepsReasonAndTime` (red-proved by dropping the guard here and in `InstanceClose.Mark`).
- **B-4 / B-5.** `TrainingFlow.Episodes.cs` `WatchHisLife`: a seat that went through Dead and is Choosing again ⇒ `State = Spawning` with `_respawning`, `_manSubject` cleared; `TickSpawning` returns to OnSite without `ResetEpisodes`; a refusal (`FailSpawn` while `_respawning`) stays on the site and asks again after 2 s wall. `EpisodeAttempt` gained `ManNet` (the man whose root the draft reads; before, `_manNet` was read at judge time), `Lives`, `Died`; `Rebind(ep, net, newMan)` is the §46 one (a new man ⇒ a new life); `JudgeWhenEnded` skips a life ended "respawned" and says "died" for an attempt judged while he is dead. ⚠ Two bugs found by the rails: `_manSubject` was recomputed from the CORPSE in the same tick the respawn began (the new man's instance was then marked seen and skipped), and the transition now returns from `TickOnSite`. Rails (`TheTrainingFlowTests`): `Flow_Death_RespawnsOnTheSameCheckIn`, `Flow_Death_Fail_RecordsDied_NoSecondAttempt`, `Flow_Death_Continue_OneAttemptTwoLives_VerdictFromTheLast`, `Flow_Death_Continue_CourseEndsWhileDead_ReasonDied`, all red-proved.
- **B-6.** The scenario path's reason is `TraineeEvaluation.Died`. Rail `Flow_Scenario_DeathEndsTheAttempt` (waits for his member evaluation first: a corpse is never served, so a death before the instance exists reads "no evaluation of his was found").
- **B-7.** `StationDef.Spawns` copied by `EquipmentCatalog.ToStationDef`; `TryFindSpawn` prefers the station's spawn for the loaded scenario. Seed `desk-02` (`@Start2`). Rail `Flow_StationSpawn_OverridesTheHeaderStart`. ⚠ The editor rails read the staging copy `data/shared/training` (git-ignored, seeded once): a stale `stations.json` there says "Station 'desk-02' is unknown" (CE-4797).
- **B-8.** Content as designed with these changes: `Step1` is a `HoldArea` (2 s) at self, not a `ReachArea` — a first step that achieves at once let the member root settle before `Step2` had begun (CE-4796); the respawn delay is `header.world.GameplaySettings.RespawnDelaySeconds: 2` (a separate entity with the component is NOT read); the kill is `set {who: "Trainee 1", component: "Health", patch: {Current: 0}}` with `"later": ["Trainee 1"]` (the unit does not exist at load) — the open risk is closed: a `set` on a server-spawned man works; `flow(n).episode(i).phase` reads `running` in lower case. Plan `training/plans/ep-life.json` (steps `E-1` death course, `E-2` continue course). Scenarios `tr-episode-death-fail`, `tr-episode-death-continue`, `tr-episode-recheckin` pass (expect rows as listed, with the lower-case phase).
- **B-9.** Scenario Rules E-1 carries a line for `onDeath`; §33's diagram label is "any death"; the Feature Scenarios catalogue rows are built.
- ⭐⭐ **CE-3898 (fixes CE-3552, backend, `2026-12-27`) — a course's death close is scoped to ITS OWN instances.** `MemberEvaluation`'s `CloseLife` passes its own stable id, and `TraineeEvaluation.CloseFor(world, man, reason, parent)` closes only the instances whose `parent` arg is that course. Another course's instance of the same man follows its own `onDeath`, as TDR-11 says ("as the course says"). 📐 Cause (drone, bisected to `975744a1e6`, CE-4795): once `members: trainees` held open while running, the scenario's own trainee evaluation (`onDeath: fail`) was alive at the kill. Its close matched on `subject` alone and also closed the `continue` course's instance, so `tr-episode-death-continue` judged the attempt at the death. ⭐ A close with no course (the deploy server's `CloseEvaluation`: a check-out "left", a lost station) still closes every instance of his, because he is gone from every course. Rail `ScenarioRulesTests.SiteMembers_Death_TwoCourses_EachFollowsItsOwnOnDeath` (red-proved). ⚠ §33's *"`onDeath` is not read on the scenario path"* is NOT this seam: the scenario path keeps FL-4 by L-6 (any death ends the attempt), and `continue` there stays the recorded follow-up.

## 46. Restore and parallel safety (CE-4746)

*build-state: READY-TO-BUILD except L-2 (R-4308 — L-1 APPROVED, 🔒 user `2026-12-01`: *"Otherwise approved"*; L-2 asked back); coordinator, `2026-11-30`; TDR-12, TDR-13, feature scenarios `tr-episode-seek`, `tr-episode-parallel`, `tr-episode-verdict-per-trainee`; §42, §43, §44, §45). ⚠ Leans **L-1 and L-2 need the user**. L-3…L-6 are coordinator calls.*

**INVENTORY (§46)** — graph via `scripts/cbm.sh`, then grep (the index lags HEAD: it has no `TrainingFlow`, `EpisodeRemovalSystem`, `ClosePhaseIndex` or `TraineeEvaluation`, so those were read by grep):
- `search_graph name_pattern ".*(Episode|Trainee|TrainingFlow|MemberEvaluation|ClosePhase|RuleWake).*" label Class` → 37. Production: `CgfEpisodeLoadHandler`, `MemberEvaluationBehavior`, `RuleWakeSystem`, `EpisodeTag`, `EpisodeRecorderModule`, `TraineeDebrief`. ⛔ No class owns a "trainee index".
- `search_graph name_pattern ".*(WorldEpoch|ForgetLastWorld|Restored|ReplayState|AfterRestore).*"` → 60 (first page). The seams: `WorldEpoch` (`Moved` / `Restored`), `AfterRestore.Run` (`WorldKeyframes.cs:180-205`), `ReplayState`, `RuleRequestIds.ForgetIfRestored` (a CWT-held cache keyed on the epoch — the shape for a non-system owner), `EqsSensorConfigIngressTranslator.ForgetLastWorld`.
- Grep `WorldEpoch.Moved` in production → ~50 sites, one shape: `if (WorldEpoch.Moved(view, ref _worldEpoch)) X.Clear();`. This session's two (CE-4772, `b54c651785`): `LightweightRoundIdentitySystem`, `WaterFallSystem`; backend's `CommanderSeats.ForgetLastWorld` (`312ce887f4`).
- Grep `ReplayState|IsReplayActive|OperatingReview` in `Director/TrainingFlow*.cs` and `TrainingSeats.cs` → **0**.
- Grep `Declare(Unmanaged|Managed)<…(EvaluationClose|EpisodeTag|MacroInstance|MacroOrigin)>` → **0** (why none is needed: the claim table).
- Grep `"att-"` → the two mint sites (`TrainingFlow.cs:487`, `TrainingFlow.Episodes.cs:137`); no rail pins the format.
- Grep `"review"|"seek"|"restore"` in `ScenarioChecks.cs` → 0: no do-row or checks key seeks today. `VerifyCommand.RunReviewChecks` (`:252`) and `RunRestoreChecks` (`:178`) are CLI phases.
- ⭐ **The survey, run:** `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=2 HROT_WORLD_GUARD=1` over `Hrot.SimHost.Tests` `SiteMembers_|Trainees_|MemberEvaluation` (10 passed) and `Hrot.Editor.Tests` `TheTrainingFlowTests` (15 passed), `--no-build` on binaries built after `f802d1e236`: **0 findings** (the survey file is written only on a finding; none was written).
- Coverage could not be checked (no `check_index_coverage` in the CLI).

**The non-ECS state a seek or restore can leave stale (measured):**

| owner · state | where | walked by the state rail? | after a DAR review + return | after a restore to an EARLIER point | verdict |
|---|---|---|---|---|---|
| `TrainingFlow` `_episodes`, `_instancesSeen`, `_manSubject` | `TrainingFlow.Episodes.cs:45-47` | ⛔ no — not a system: `TrainingSeats.Tick` from `EditorSubsystem.cs:3373` | ⛔ **ticks DURING the review on the replayed world**: a reviewed moment before his member instance ⇒ `gone` ⇒ Aborted "the course was removed" (`:239`), recorded | ⛔ `_instancesSeen` is stale (ids can repeat: `SequentialIdAllocator : IRestorableIdAllocator`, `:12`); a re-inserted member instance ⇒ a SECOND attempt id (`:104-110`, `:137`) | **fix (B-1, B-2)** |
| `TrainingFlow` scenario path `_attemptId`, `_draft` | `TrainingFlow.cs:97-101`, `TickRunning :523` | ⛔ no | ⚠ the same review hazard (a replayed Ended / seat) | — | fixed by B-1's one guard |
| `EpisodeRemovalSystem._pending` (episode, instance HANDLE, deadline) | `EpisodeRemovalSystem.cs:23`, `:37` | ⛔ no — a CWT-held pre-pass owner | ✅ the return is exact | ⛔ a restore to before the stop keeps the removal ⇒ a running course is destroyed at the deadline; the `keep` choice is not in the world (`CgfEpisodeLoadHandler.cs:272`) | **class C outside the ECS ⇒ move in (B-3)** |
| `ClosePhaseIndex` | `EvaluationClose.cs:100-170` | ⛔ no | ✅ rebuilt every pre-pass | ✅ | A — nothing to do |
| `RuleWakeSystem._instancePhase` | `RuleCadence.cs:120-150` | ✅ `[WorldDerived]` | ✅ | ✅ an absent id is forgotten; a Closing instance wakes every frame | A — nothing to do |
| `MemberEvaluation` `Block.Served` | `MemberEvaluationBehavior.cs:41-48` | — (ECS) | ✅ recorded blackboard | ✅ restored with the world | nothing to do |
| ⭐ **"the trainee index"** = `ObjectiveCensus.Trainees` / `TraineesAtSite` | `ObjectiveCensus.cs:163-175` | — | ✅ | ✅ **derived from `TraineeOf` every tick** | **TDR-12's first half is already true** |
| `TrainingService._started` + the store | `TrainingService.cs:325-329`, `:388` | — (external) | ✅ | ✅ `StartAttempt` with a known id answers it; `RecordAttempt` appends once | **TDR-12's second half is BUILT** |
| deploy join (`DeployFlowSystem`, `DeployProcessorSystem`) | System State Inventory §9 | ✅ S | ✅ | ⚠ a man spawned after the restore point is gone; the join is S by design | follow-up (not this row) |

```mermaid
classDiagram
  direction LR
  class TrainingFlow {
    <<Hrot.Editor, CHANGED>>
    -int _worldEpoch NEW
    Tick() deaf while ReplayState.IsActive NEW
    TickOnSite() Moved then Reattach NEW
    ScanForEpisodes() rebind by EpisodeId
  }
  class EpisodeAttempt {
    <<private, CHANGED>>
    InstanceNet
    EpisodeId
    ExerciseId NEW
    DetachedAtSim NEW
  }
  class ReplayState {
    <<existing, the one replay flag>>
    IsActive(view)
  }
  class WorldEpoch {
    <<existing>>
    Moved(view, ref seen)
    Restored(world)
  }
  class EpisodeRemoval {
    <<NEW unmanaged, recorded, NoScenario>>
    SimInstant Deadline
    byte Sent
  }
  class EpisodeRemovalSystem {
    <<CHANGED, stateless>>
    PrepareFrame(world) query EpisodeRemoval
  }
  class CgfEpisodeLoadHandler {
    <<CHANGED>>
    stop adds EpisodeRemoval unless keep
  }
  class ObjectiveCensus {
    <<unchanged>>
    TraineesAtSite() from TraineeOf each tick
  }
  class MemberEvaluationBehavior {
    <<unchanged>>
    Block.Served in the blackboard
  }
  class TrainingService {
    <<unchanged>>
    StartAttempt() known id answers itself
  }
  class ScenarioChecks {
    <<CHANGED>>
    Review NEW at seconds
  }
  class VerifyCommand {
    <<CHANGED>>
    routes a Review scenario to RunReviewChecks
  }
  class VerifyResult {
    <<CHANGED>>
    WorldHash NEW at runFor
  }
  class WorldHashReport {
    <<NEW, extracted from DebugApiService.GetWorldHash>>
    Of(world, byType, rows, bytes)
  }
  TrainingFlow --> EpisodeAttempt : many
  TrainingFlow ..> ReplayState : deaf
  TrainingFlow ..> WorldEpoch : reattach
  TrainingFlow ..> TrainingService : StartAttempt once per attempt
  CgfEpisodeLoadHandler ..> EpisodeRemoval : adds at stop
  EpisodeRemovalSystem ..> EpisodeRemoval : reads
  MemberEvaluationBehavior ..> ObjectiveCensus
  VerifyCommand ..> ScenarioChecks
  VerifyResult ..> WorldHashReport
```

*What the class diagram shows that the prose hid:* the world side needs nothing new except moving ONE list into a component. Every other change sits in the two owners the state rail cannot see — the editor's flow and a CWT-held pre-pass owner.

```mermaid
sequenceDiagram
  participant V as verifier (H5) / instructor
  participant M as master
  participant W as node world
  participant F as his TrainingFlow (OnSite)
  participant S as ITrainingService
  Note over F: attempt att-1 Running, instance 1042
  V->>M: EnterReview(atSim 0)
  M->>W: ReplayState.Enter, the world shows t = 0 (no course yet)
  F->>F: Tick: ReplayState.IsActive, deaf (no judge, no record)
  V->>M: Seek 1 … 20 s
  V->>M: ExitReview
  M->>W: AfterRestore.Run, WorldEpoch.Restored, ReplayState.Leave
  F->>F: WorldEpoch.Moved: clear seen, rescan
  F->>F: instance 1042 of his man, EpisodeId has att-1 Running: rebind, same id
  Note over V,S: a restore to an EARLIER point (Restart from a checkpoint)
  F->>F: Moved: his instance absent, course instance present: Detached, wait 1 s sim
  W->>W: census re-serves him, a new member instance 1077
  F->>F: rescan: same EpisodeId, att-1 Running: rebind to 1077
  F->>S: nothing (no second StartAttempt)
  F->>F: course instance absent too: Aborted, the world was restored to before this course
```

*What the sequence shows that prose hid:* the flow never needs to know WHICH seek happened. Deaf while the flag is up, then one re-attach on the epoch, keyed by the EPISODE, not by the instance's network id.

```mermaid
graph TD
  ED[EditorSubsystem.Update] -->|every frame, NOT gated by cluster state| TS[TrainingSeats.Tick]
  TS --> TF[TrainingFlow.Tick]
  TF -.->|reads the world even in a review: the hazard| W[(node world)]
  K[ModuleHostKernel] --> TG[TogglableSimulationGroup - OFF in a replay or review]
  TG --> BT[BrainTickSystem]
  BT --> PP[BrainPhase serial pre-pass]
  PP --> CPI[ClosePhaseIndex.PrepareFrame]
  PP --> RT[RuleTree.PrepareFrame]
  PP --> ER[EpisodeRemovalSystem.PrepareFrame]
  BT --> PH[per-entity parallel phase]
  PH --> ME[MemberEvaluation, objectives]
  RC[review return / checkpoint restore] --> AR[AfterRestore.Run] --> WE[WorldEpoch.Restored]
  WE -.->|Moved| TF
  classDef hazard stroke:#c0392b,stroke-width:3px
  class TF hazard
```

*What the module diagram shows:* everything that runs in the brains' group is switched off in a replay or a review by the toggle groups (`ReferenceReplayLoadHandler.EnterReplayGates`, `SystemScheduler.cs:159`), and it restores with the world. The ONE per-frame owner outside that gate is the editor's training flow (red): it is ticked from the editor's update, it reads the world, and it writes the store.

| the lean rests on | code: how it IS | design: how it was MEANT |
|---|---|---|
| the flow ticks during a review and reads the replayed world | ✅ `EditorSubsystem.cs:3373` (not gated); `TrainingFlow.cs:116`; grep `ReplayState` in the flow = 0 | ✅ Replay §12l "every world WRITER reads the flag". ⛔ searched Replay §3 / R7 and §42–§45: the flow is not named |
| in a review before the insertion, the flow RECORDS an Aborted attempt | ✅ `TrainingFlow.Episodes.cs:229-239` (`gone`) → `Advance :180-215` (Preview, RecordAttempt) | ⛔ none: a defect, railed by B-1's red-proof |
| brains, the pre-pass and the rules are off during a review | ✅ `ReferenceReplayLoadHandler.cs` `EnterReplayGates` → `SetSystemsEnabled(false)`; `SystemScheduler.cs:159` (the editor's brains are in `TogglableSimulationGroup`) | ✅ Replay R7 / §12l |
| the trainee index is derived every tick | ✅ `ObjectiveCensus.cs:163-175`; served set in the recorded blackboard `MemberEvaluationBehavior.cs:41-48` | ✅ TDR-12 |
| `StartAttempt` / `RecordAttempt` are idempotent at the service | ✅ `TrainingService.cs:325-329`, `:388` | ✅ TDR-12, SC-2, SV-3 |
| the flow mints a FRESH id per instance it has not seen | ✅ `TrainingFlow.Episodes.cs:104-110`, `:137` | ✅ TDR-1 / §18.1 (the station mints) |
| network ids can repeat after a restore | ✅ `SequentialIdAllocator.cs:12` (`IRestorableIdAllocator`) | ✅ Checkpoint D4. ⚠ not measured for a B4 checkpoint restore — B-2 handles both cases |
| a restore in Live · ended is a NEW exercise | ✅ `ClusterMaster.LiveCheckpoints.cs:16-18` (the recording "inherits" the marks up to X) | ✅ AQ108 R2″ / D30: *"restart from a checkpoint to train again"* |
| a pending removal survives a restore, and `keep` is not in the world | ✅ `EpisodeRemovalSystem.cs:23,37`; `CgfEpisodeLoadHandler.cs:272` | ✅ §42 EP-22; ⛔ no design says what a restore does to it |
| the state rail cannot see the flow or the CWT pre-pass owners | ✅ `EpisodeRemovalSystem` implements no system interface (`:17`); `TrainingFlow` neither | ✅ System State Inventory §1 (walks `IEcsModuleSystem`, `IEcsModule`, `INetworkTranslator`; "static state outside systems … not walked") |
| no cross-entity read needs a new declaration | ✅ `AiBrainReads.cs:38-41` (TraineeOf, EntityGuid, RefKey); `BrainReads.cs:18,22,29` (Health, SimTransform, NetworkIdentity); `EpisodeTag` is read on SELF only (`MemberEvaluationBehavior.cs:179`, `ObjectiveHost.cs:42`, `MacroInsertion.cs:35`); `EvaluationClose` through the serial `ClosePhaseIndex` (`EvaluationClose.cs:131-140`) | ✅ TDR-13 (met by a serial index, which is stronger than a declaration); Parallel §18.5 (a publish goes to the batch buffer) |
| the survey is clean | ✅ `HROT_READ_CHECK=2`, 25 rails, 0 findings | ⚠ a survey sees only the code the rails reach |
| "resets by command" already holds | ✅ the only cross writes are `TraineeEvaluation.CloseFor` (serial-only, `:16-38`) and §45's `RuleAfterPhase` follow-up; a respawn is the server's `DeployRequest` | ✅ TDR-13; §45 |
| a live verify run is stepped, one step per frame | — | ✅ Regression §15, §10 RH-2 |
| ⛔ a live verify run is REPEATABLE (any hash compare needs it) | ⛔ **assumed**: the flow paces on wall time (`TrainingFlow.cs:107`; `NowMs` is not passed at `EditorSubsystem.cs:495`) and service tasks complete off the frame | ⛔ not searched beyond §15 ⇒ **measured FIRST** (`--threads 1,1`, B-5) |
| H5 reviews every second ≤ T from 0, returns exactly, and compares with a straight run | ✅ `VerifyCommand.cs:247-300` | ✅ Regression §10-3 / §10-3a |
| the proven solution: a client of a rewindable simulation keeps its external effects as append-only history and re-attaches its session to stable world identity after a rewind (rollback netcode keys effects by stable ids; an LMS never re-opens a recorded attempt) | — | ⭐ ADOPTED: records are never rewritten; an attempt re-attaches by (episode, his man). ⛔ Rolling back the store is not adopted: it is the trainee's history (T-72, append-only) |

**Decision:**
- ⭐⭐⭐ **The flow is DEAF while the world shows a recording.** At the top of `TrainingFlow.Tick`, after `PollCall` / `FlushSpool` / the load pump, `if (ReplayState.IsActive(world)) return;`. It is the one gate every world writer already reads, so a review, an AAR or a listening replay are all covered.
- ⭐⭐⭐ **The flow RE-ATTACHES at a world move** (`WorldEpoch.Moved(world, ref _worldEpoch)` in `TickOnSite`, the CE-4772 shape):
  - `_instancesSeen` is cleared and rescanned.
  - A found instance of HIS man whose `EpisodeId` has a Running attempt is a REBIND: `InstanceNet` changes, the attempt id does not. This is §45 B-5's rule, written once (L-4).
  - A Done attempt from the SAME exercise: nothing.
  - A Done attempt from ANOTHER exercise: **L-1**.
  - A Running attempt with no instance waits `LateJoinSeconds` (1 s sim) for the census to re-serve him. Then, if the episode's course instance is gone too, it is Aborted "the world was restored to before this course" (L-3).
- ⭐⭐⭐ **The pending removal moves INTO the ECS** (L-5). The stop adds `EpisodeRemoval {Deadline, Sent}` to the course instance with its final value, unless `keep`. `EpisodeRemovalSystem` becomes a cached query over it. A keyframe then restores the stop's intent, `keep` included, by construction.
- ⭐⭐ **Parallel: no code change.** TDR-13's reads are met (claim table) and the survey is clean. CE-4746 adds the parallel scenario lane and the hash check.
- ⭐⭐ **`stepped-hash.py --verify <scenario>`** (L-6). It runs the scenario through the verifier (live, the stations, the do-rows), once per thread count. It compares a `worldHash` that the verify result records at `runFor`, before the stop. It is the SAME function as `/world/hash`, extracted. It measures `1,1` first (repeatability).
- ⭐⭐ **`tr-episode-seek` opts into H5** with `checks.json` `"review": {"at": 20}`, as `"live": true` did (Regression §15 LV-1). The run is reviewed from 0 through the master and returns; the expect rows judge it, and H5's return diff judges the census. ⚠ The EARLIER-point restore has no in-process verifier path (R1's `--verify-restore-at` restores in a fresh process, whose flow holds nothing), so it is railed (B-2), not scenario-tested.
- **L-1 (user):** a world restored to a NEW exercise ("Restart from a checkpoint", Live · ended) puts a course back to running whose attempt is already RECORDED. ⭐ Lean: a NEW attempt (a new id, `JoinedAt` = the restore point, §44), because D30 says a restart is *"to train again"*. Within the SAME exercise (a review's return) nothing is opened. ⛔ The alternative: nothing is recorded for the re-run, so one participation is one attempt.
- **L-2 (user):** `tr-episode-parallel` is a RUN CONFIGURATION, not a scenario folder: `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1 scripts/scenario-regression.sh tr-episode-verdict-per-trainee`. ① same verdicts = the same expect rows; ② an undeclared read throws. The read check is a process-wide `static readonly` (`ParallelReadCheck.cs:24-29`), so a checks key could not switch it. A copied scenario would be a duplicate.

**Rejected:**
- Forget the flow's whole `_episodes` at a world move: a still-running attempt would be minted a second time (the duplicate).
- Derive the attempt id from (station, check-in, episode): it revises TDR-1's mint, and the rebind already prevents a second mint within one flow's life.
- Gate the flow on `ClusterState.OperatingReview`: the flag is the one gate (R-3064, P2), and the cluster state lags the world by a frame.
- `EpisodeRemovalSystem` forgets at `WorldEpoch.Moved` (class A): a restore between a stop and its removal would leak the course.
- Re-derive the removal from `EvaluationClose.Reason == "stopped"`: it cannot tell `keep` from remove.
- A `seek` do-row: a second review driver beside H5's (ruling 9).
- `stepped-hash` on the preview with HTTP orders, as today: an episode needs `OperatingLive` and the scripted stations, which only the verifier drives.
- Declare `EvaluationClose` / `EpisodeTag` as brain reads: no brain reads them across entities, so a declaration would widen the tick-start copy for nothing.

**Design docs checked:**
- TDR-12 / TDR-13 (§18) — *applies*: the ruling. Measured: the index half and the service half are built; the gap is the client.
- §43 part B — *applies*: the flow's episode path, which is what changes.
- §44 — *applies to L-1*: a re-opened attempt is a late joiner.
- §45 B-4 / B-5 / B-7 — *applies*: the rebind rule is shared (L-4); B-7's station spawns are a dependency of `tr-episode-verdict-per-trainee`.
- §42 EP-22 — *applies*: the removal's wait, moved into the ECS.
- System State Inventory §1, §9 — *applies*: the classes; the probe's blind spot is folded in (B-8).
- Replay Time Axis §12l (the flag), R5 / R7 (review states, gates) — *applies*. AQ108 R2″ / D30 — *applies to L-1*.
- Checkpoint and Dry-Run Restore D4 (`AfterRestore`) — *applies*: the epoch bump the re-attach keys on.
- Scenario Regression §10-3 (H5), §15 LV-1, §10 RH-2 — *applies*: the review path, the opt-in precedent, stepped live runs.
- Parallel Simulation §18.5 — *applies*: the declarations and the batch buffer. §18.6–§18.8 — *do not apply*: no squad, weapon or staff phase is touched.
- Edit-Mode Undo U3 (`RuleRequestIds.ForgetIfRestored`) — *applies as shape* for a CWT-held owner.
- Feature Scenarios §4.4 — *applies*: acceptance. Its row ② of `tr-episode-verdict-per-trainee` (`EpisodeResult`) does not apply yet: `EpisodeResult` is CE-4741's (parked, D-2).

**The build** (one Sonnet worker. Every rail runs under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`. Build the TEST project, never the production one. L-1 and L-2 wait for the user; the rows assume the leans):

| # | seam | change | rail (in the feature's own suite) · 🔴 red-proof |
|---|---|---|---|
| B-1 | `TrainingFlow.cs:116-131` (`Tick`) | after `PollCall` / `FlushSpool` / `_sequence.Pump`: `if (_env.World() is { } w && Fdp.Toolkit.Replay.ReplayState.IsActive(w)) return;` (the check-in long poll keeps going — it is not world) | `TheTrainingFlowTests.Flow_InAReview_IsDeaf` (OnSite, attempt Running; `ReplayState.Enter`; destroy his member instance; 30 ticks ⇒ phase Running, no `RecordAttempt`; `Leave` + restore the instance ⇒ still Running) · 🔴 drop the guard ⇒ recorded Aborted "the course was removed" |
| B-2 | `TrainingFlow.Episodes.cs:38-47` (`EpisodeAttempt` + `ExerciseId`, `DetachedAtSim`; `int _worldEpoch`), `:84-92` (`TickOnSite`), `:102-112` (`ScanForEpisodes`), `:227-242` (`JudgeWhenEnded`) | `Moved` ⇒ `_instancesSeen.Clear()`; in the scan, an instance of his man whose `EpisodeId` has a Running attempt ⇒ `Rebind(ep, net)` (no `EpisodesSeen++`, no service call); Done + same `_env.ExerciseId()` ⇒ skip; Done + other exercise ⇒ a new attempt (L-1); `JudgeWhenEnded` on `gone` after a move: within `LateJoinSeconds` sim ⇒ wait; then `CgfEpisodeLoadHandler.FindCourseInstance` null ⇒ Aborted "the world was restored to before this course", else keep waiting. ⚠ The worker writes `Rebind` ONCE, for §45 B-5 to reuse | `Flow_Restore_RunningAttempt_KeepsItsId` (`WorldEpoch.Restored`, the instance re-created with a new net id ⇒ one attempt, same id, the service saw ONE `StartAttempt`) 🔴 no rebind ⇒ 2 attempts · `Flow_Restore_ReusedNetId_IsSeen` (a NEW member instance takes a net id seen before the move ⇒ an attempt) 🔴 no clear · `Flow_Restore_BeforeTheCourse_Aborted` 🔴 no course check ⇒ waits for ever · `Flow_Restore_NewExercise_NewAttempt` (L-1) · `Flow_Steady_ZeroAlloc` (100 OnSite ticks, `GC.GetAllocatedBytesForCurrentThread` == 0) |
| B-3 | NEW `Hrot.CGF/Orchestration/Handlers/EpisodeRemoval.cs` (unmanaged, `[ComponentId]` a new `GlobalComponentIds` id, `[DataPolicy(NoScenario)]`, no wire descriptor); `EpisodeRemovalSystem.cs:17-75`; `CgfEpisodeLoadHandler.cs:272`; `EpisodeRemovalSystem.Register` passes `registerTypes` (the serial pre-pass) | the stop: `AddComponent(instance, new EpisodeRemoval { Deadline = now + MaxCloseSeconds })` unless `keep`; the system: a cached query, the same Ended / deadline test, `Sent = 1` after publishing; `_pending` and `Add` deleted. 0 B idle | `CgfEpisodeLoadHandlerTests`: `Stop_PutsTheRemovalOnTheInstance` · `Keep_PutsNone` · `ARestoredWorld_BetweenStopAndRemoval_StillRemoves` (a FRESH system over the same world — the System State Inventory §7f.1 template) 🔴 the list-based system ⇒ the fresh one removes nothing · `ARestoredWorld_BeforeTheStop_RemovesNothing` (the component absent ⇒ no destroy past the deadline). The §42 EP-22 rails stay green |
| B-4 | `DebugApiService.cs:110` (`GetWorldHash` body → NEW `WorldHashReport.Of(world, byType, rows, bytes)`, where both the debug API and `ScenarioVerification` reach it); `ScenarioVerification.cs:1400` (`VerifyResult.WorldHash`), `:1840` (`Finish`) | `/world/hash` calls the extracted function (byte-identical JSON); `Finish` records `worldHash {simTime, total, types}` BEFORE the live stop; the item JSON carries it | `DirectorRunnerTests.Verify_RecordsTheWorldHash_AtRunFor` (equal to `WorldHashReport.Of` on the same world) 🔴 taken after the stop ⇒ empty `types` · the existing `/world/hash` rails stay green |
| B-5 | `scripts/stepped-hash.py` | `--verify <scenario>`: per entry of `--threads`, `dotnet <dll> --verify <s> --verify-report <out>` with `HROT_SIM_THREADS`, `HROT_PARALLEL_SIM=1`, `HROT_THREADED_KERNEL`; read `worldHash`; the existing compare unchanged (EntityGuid excluded, equal `simTime` required). ⭐ Run `--threads 1,1` FIRST. ⚠ If 1,1 differs, the first suspect is the flow's wall pacing ⇒ pass `NowMs` from the sim clock in `TrainingFlowEnvironment` (`EditorSubsystem.cs:495`), a seam that already exists; any other cause ⇒ a new row | the gate run itself: `1,1` equal, then `1,4,8` equal on `tr-episode-verdict-per-trainee` |
| B-6 | `ScenarioChecks.cs:336` (beside `Live`); `VerifyCommand.cs:61` (`RunChildren`) and `:252` | `"review": {"at": s}` ⇒ `ScenarioChecks.Review`; refused without `"live": true`; `--verify` routes such a scenario through `RunReviewChecks(…, at)`, so `scenario-regression.sh` needs no change | `ScenarioChecksTests.Checks_Review_Parses`, `Checks_ReviewWithoutLive_IsRefused`; `VerifyCommandScenariosTests.AScenarioAskingForAReview_RunsTheReviewCheck` 🔴 the route removed ⇒ a plain verify |
| B-7 | content | `macros/test/tr-pair-steps/Default` (root `Course` WeightedMean; `Step1` a ReachArea whose area holds `@Start` and NOT `@Start2`, 30 m apart, required, `deadlineSeconds` 6; header indicator `step-1`) + `macros/test/tr-episode-pair-course` (`members: site`); host `tests/tr-episode-pair` (`@Lane1`, `@Start`, `@Start2`); plan `training/plans/ep-pair.json`; the two scenarios below. ⚠ Needs §45 B-7 (`desk-02` spawns `@Start2`) | the scenarios |
| B-8 | design fold-back | System State Inventory §1 "what it does not see": the editor's training flows and the CWT-held pre-pass owners (`EpisodeRemovalSystem`, `ClosePhaseIndex`, `RuleTree`); Scenario Regression §15: the `review` key; Feature Scenarios §4.4: the as-built rows (L-2); this section's AS BUILT | — |

**`tr-episode-verdict-per-trainee`** (`live: true`, `runFor` 26). Do: `history` ×2 (dev-trainee-1, dev-trainee-2 on `ep-pair`), `station` 1 `desk-01`, `station` 2 `desk-02`, `ci` (DEV-001 at desk-01) and `ci2` (DEV-002 at desk-02) at 1, `c1 begin` at 6 (`test/tr-episode-pair-course` at `@Lane1`), `c1 halt` at 20. Expect:
1. `refusal(ci).code == null` and `refusal(ci2).code == null`.
2. ⭐ `trainee(dev-trainee-1).attempt(1).outcome == "go"` after `c1 halt` (A stands in the area).
3. ⭐ `trainee(dev-trainee-2).attempt(1).outcome == "noGo"` after `c1 halt` (B never reaches it). It is decisive: one verdict for both would make rows 2 and 3 equal.
4. `trainee(dev-trainee-1).attempt(1).runId contains "epi-"` and the same for dev-trainee-2 (one run).
5. `trainee(dev-trainee-1).attempts == 1` and `trainee(dev-trainee-2).attempts == 1` atEnd.
⚠ Feature row ② (`EpisodeResult.Outcome == "Completed"`) waits for CE-4741. There is no cue for it yet.

**`tr-episode-seek`** (`live: true`, `runFor` 34, `"review": {"at": 20}`). Do: `tr-episode-site-two-courses`'s `history`, `bound` and `ci`; `c1 begin` at 6 (`test/tr-episode-site-course` at `@Lane1`); `c1 halt` at 26. The review enters at 0, before the course exists, seeks every second to 20, and returns. Expect:
1. ⭐ `trainee(dev-trainee-1).attempts == 0` after `c1 begin`, before `c1 halt`. It is decisive: without B-1 the review records Aborted "the course was removed".
2. ⭐ `trainee(dev-trainee-1).attempts == 1` atEnd (no duplicate).
3. `trainee(dev-trainee-1).attempt(1).endReason contains "stopped"` after `c1 halt` (§42's stop, not "the course was removed").
4. `flow(1).episodes == 1` atEnd.
5. H5's own verdicts: the review is the same as live; the RETURN is exact, every component, the blackboard's `Served` included (feature row ②: "the index matches `TraineeOf`"); after the return it is the same as the straight run.
⚠ Row 5's third comparison needs a REPEATABLE live run (the claim table's ⛔ row). If B-5's `1,1` differs, it is reported, not hidden.

**`tr-episode-parallel`** (L-2): the run line above over `tr-episode-verdict-per-trainee`, plus `stepped-hash.py --verify tr-episode-verdict-per-trainee --threads 1,4,8`. Both are their own gate rows, never part of a scenario's verdict (the parallel rule, user `2026-11-16`).

⚠ **Could any of it pass today?** `tr-episode-verdict-per-trainee` cannot: no second spawn point (§45 B-7). `tr-episode-seek` cannot: there is no `review` key, and its row 1 is red by the flow's review hazard.

**AS BUILT (coordinator build worker, `2026-12-01`, CE-4746 rows B-1, B-2 (Moved part), B-3, B-4, B-5, B-6, B-8).** Not built: nothing of §46 — B-7, L-1, L-2 and both scenarios were built in the second pass (`2026-12-02`, the bullets at the end of this list); ⚠ `tr-episode-seek` is RED on H5's return (CE-4792). The design above stands; these are the deviations and the facts it did not know:
- **B-1.** `TrainingFlow.Tick` returns after `PollCall` / `FlushSpool` / `Pump` while `ReplayState.IsActive(world)`. The state switch is skipped as a whole (so the Idle check-in poll is also read only when live). Rail `Flow_InAReview_IsDeaf`, red-proved (guard dropped ⇒ Judged on the first tick).
- **B-2.** `WorldEpoch.Moved` in `TickOnSite` ⇒ `OnWorldMoved`: clears `_instancesSeen` and flags every attempt `WorldMoved`, **only when `_env.ExerciseId()` equals the exercise the flow last saw** (`_seenExercise`). A different exercise changes nothing (today's behaviour; L-1 waits). `Rebind(ep, net)` is written once (§45 B-5 reuses it). A flagged Running attempt whose instance is gone waits `LateJoinSeconds` of sim, then `FindCourseInstance` null ⇒ Aborted "the world was restored to before this course", else it keeps waiting. A finished attempt is flagged for one scan only, so a re-found instance does not open a second attempt. `TrainingEpisodeInfo` gained `InstanceNet`. Rails `Flow_Restore_RunningAttempt_KeepsItsId`, `Flow_Restore_ReusedNetId_IsSeen`, `Flow_Restore_BeforeTheCourse_Aborted`, `Flow_Steady_ZeroAlloc` (100 ticks, 0 B); the first three red-proved by mutation (rebind dropped, clear dropped, course check dropped). `Flow_Restore_NewExercise_NewAttempt` is L-1: not written. The rails put the instance back by hand and call `AfterRestore.Run` (no sim ticks between).
- **B-3.** `EpisodeRemoval { SimInstant Deadline; byte Sent }` in `Hrot.CGF/Orchestration/Handlers`, unmanaged, recorded, `NoScenario`. ⚠ **Id 197**, not a "coordinator id": 476-495 is full and 500-511 is R-44's test-only range; 197 is on the catalogue's FREE list and its only other holder is a Fdp.Core.Tests fixture (the 320/321 precedent; 322 is avoided, it collided). Registered in `CgfComponentRegistry`. The stop adds it to the course instance unless `keep`; `EpisodeRemovalSystem` is stateless (a cached query; `Count` counts unsent components). Rails in `EpisodeStopRails` (the stop suite, not `CgfEpisodeLoadHandlerTests`): `Stop_PutsTheRemovalOnTheInstance`, `Keep_PutsNone`, `ARestoredWorld_BetweenStopAndRemoval_StillRemoves` and `ARestoredWorld_BeforeTheStop_RemovesNothing` (both use a real `WorldKeyframes` capture/apply; the first also a fresh system). Red-proof: the handler adding nothing ⇒ 6 of 9 red. The state rail needed no row: neither class is a system.
- **B-4.** `Hrot.Editor.DebugApi.WorldHashReport.Of(world, byType, rowsOf, rowBytes)`; `/world/hash` delegates (same JSON). `VerifyResult.WorldHash` is taken in `ScenarioVerification.Finish`, from the new `IVerifyWorld.SimWorld` (S on a threaded node; the verifier's `World` is the presentation world A, which is NOT what `/world/hash` hashes). Rail `Verify_RecordsTheWorldHash_AtRunFor`. There was no existing `/world/hash` rail to keep green.
- **B-5.** `stepped-hash.py --verify <scenario>`. **Measured on `tr-episode-late-join`, `--threads 1,1`: NOT repeatable.** Same `simTime` 32 (ticks 2000 / 1993), one type differs: `TraineeOf` (its `CheckIn` is `ci-` + `Guid.NewGuid()`, `TrainingService.Id`). It is NOT the flow's wall pacing; the `NowMs` seam was not needed. 1,4,8 not run (the instruction was to stop). Fix options are a row (CE-4791).
- **B-6.** `ScenarioChecks.Review`, `"review": {"at": s}` (needs `live`); `VerifyCommand.RunChildren` routes through `ReviewOne` (the H5 loop body, shared) and also judges run B's expect rows; a lone review scenario goes through `RunChildren` (`Program.cs`). Tried on `tr-episode-late-join` at 16 s: the review itself is `same`, but the RETURN differs (`RuleEdit` absent after the return) and the run after differs (random `EntityGuid`s of inserted instances): filed CE-4792; the key is NOT left on that scenario.
- **CE-4791 (`2026-12-01`): the check-in id is deterministic in a verify run.** `ITrainingIds` (`RandomTrainingIds` default, `SequentialTrainingIds` = prefix + a per-source counter in 8 hex digits) is injected into `TrainingService` beside the clock; `TrainingHost.Ids` (`AdjustableTrainingIds`) is switched to a sequence by `TrainingHostSlot.BeginRun`, right where the clock is frozen: ONE place. The other minted ids: session `s-` and instructor `i-` tokens and the event id `ev-` use the same source; `JsonFolderTrainingStore` mints one `Guid` event id; none of these reaches the world (only `TraineeOf.CheckIn` does). The flow's attempt id is clock + a counter, and the verify clock is frozen, so it is already deterministic. Rail `HostingRails.TheIdSource_IsRandomByDefault_AndTwoSequencedHostsMintTheSameIds`, red-proved (`Sequence()` a no-op). **Re-measured `stepped-hash.py --verify tr-episode-late-join --threads 1,1`: `TraineeOf` is now equal, but NOT repeatable yet: `BehaviorState`, `BrainJournal`, `Restless`, `SensorContactList` differ (same simTime 32, ticks 1995 / 1989)**: brain-side state, filed CE-4794. 1,4,8 not run.
- **CE-4794 measured (`2026-12-01`): the live step's dt is FIXED, and the non-repeatability is NOT a live-run property.** ① The step: `DirectorRunner.StepOnce` (`DirectorRunner.cs:1048`, `_host.StepBy(_clock.StepSeconds)`, one per frame) is the same for every mode; it becomes `StepTimeIntent{DeltaSeconds}` (`ClusterTimeTransportAdapter.StepBy`, `:178`) and `MasterSyncController.Step(delta)` (`:194`) applies the delta as sent. There is no divergence between the Preview and the Live load (`ScenarioVerifyRun.LoadsLive` only chooses the load). A verify run took 1921 steps for 32 s (60 Hz + 1), equal in both runs. ② The tick counter is the FRAME count and includes frames that take no step (holds, the master behind): 1995 vs 1989 is frames, not steps. ③ **A PREVIEW verify run is also not repeatable at `1,1`:** `ua-tank-ammo` differs in `EqsCognitiveBuffer`, `RecentSenses`, `SensorContactList`, `TargetMemory` (ticks 5155 vs 3792, sim 60.0000038 in both); `test-macro-insert` in `BlueprintBlackboard1024` (ticks 739 vs 760). ④ On `tr-episode-late-join` the differing types vary BETWEEN invocations (`BrainJournal` equal in one pair, different in another) and each time only ONE entity's row differs (BehaviorState #8, 4 bytes mid-double at offset 18-21, i.e. a sim-time field off by a tiny amount; Restless #8 `StillSince`/`NextAt`; SensorContactList #11): timing-dependent brain state (suspects: off-frame completion of async work, e.g. navigation / sensing solved on a worker, read on a frame that depends on the wall; or a frame-keyed rather than sim-keyed schedule). ⭐ **ROOT-CAUSED `2026-12-01` (Time Architecture §17.y):** on `tr-episode-late-join` the first differing step (726) is the trainee's spawn. It landed one step apart in the two runs (t 12.0833 / 12.0667) because `TrainingFlow` and `DeployProcessorSystem.PollValidations` poll their service tasks by `IsCompleted` (§12 A-2 / FL-1). A-2 is right for the hot path, but no rule pins the landing STEP in a Deterministic run. The lean is in §17.y. Earlier: not found yet; no fix made. New tool: `HROT_VERIFY_HASH_ROWS=Type[:bytes]` adds one type's rows to the result's `worldHash`; `stepped-hash.py --verify --rows Type [--bytes]` uses it (§46 B-5).

- **Second pass (`2026-12-02`, coordinator build worker): L-1, B-7, the two scenarios, L-2.**
  - **L-1 (user-approved `2026-12-01`).** `OnWorldMoved` no longer returns for another exercise: the scan starts over either way (`_instancesSeen.Clear()`, every attempt flagged `WorldMoved`). `EpisodeAttempt.ExerciseId` is set at `StartEpisode` (and on a Rebind). In the scan an instance of his man whose latest attempt is Running ⇒ `Rebind` (the one copy); Done + the SAME exercise ⇒ skipped for that scan; Done + ANOTHER exercise ⇒ `StartEpisode`: a new id, `JoinedAt` the restore point by §44's own rule (`SimStart - tag.StartedAt > LateJoinSeconds`). `AttemptOf` now returns the LATEST attempt of an episode (a re-opened attempt shares its `EpisodeId` with the Done one before it; the first-match version would have opened a third). Rails `Flow_Restore_NewExercise_NewAttempt` (the editor's `ClusterView.ExerciseId` is set by reflection: its setter is private, the cluster's own event sets it) and `Flow_Restore_SameExercise_DoneAttempt_NothingOpened`, each red-proved by a compiling mutation (the `ExerciseId` test dropped ⇒ NewExercise red; the Done case always opened ⇒ SameExercise red), restored, touched, rebuilt.
  - **B-7 content.** `macros/test/tr-pair-steps` (root `Course`, `Step1` a required ReachArea, `deadlineSeconds` 6, indicator `step-1`), `macros/test/tr-episode-pair-course` (`members: site`), host `scenarios/tests/tr-episode-pair`, plan `training/plans/ep-pair.json`, desk-02 spawns `tests/tr-episode-pair` and `tests/tr-episode-verdict-per-trainee` on `@Start2`. ⚠ **Deviation from the B-7 row: the area cannot hold `@Start` and not `@Start2`.** A member macro is inserted AT his man's position, and a literal place is relocated from the macro's anchor to that instance anchor (`EntityRefRemap` RELOCATE), so every man's area sits at the same offset from HIM. The decisive input is therefore a walk: the area is a 3 m circle 6 m north of the man (macro-local `[0,6,0]`), and the scenario sends DEV-001's man there (`body.walk`, station 1, at 7 s); DEV-002's man stays (his area is 36 m from where DEV-001 walked). ⚠ And the course must NOT say `at: "self"`: that turns the macro by the man's heading and the area ended up elsewhere (both failed until it was dropped). A `set SimTransform` teleport was tried first and was not used (the row ran, but the step still failed: the man's own driver is the likelier owner of his position; not investigated).
  - **Scenarios.** `tr-episode-verdict-per-trainee` (`live`, `runFor` 26): rows 1-5 as §46 plus a `near` row proving the decisive walk; green. `tr-episode-seek` (`live`, `runFor` 34, `"review": {"at": 20}`): rows 1-4 green in both H5 runs (review and straight); ⛔ H5's own comparison is RED: `returnDiff` `RuleEdit` absent after the return on 7 rule entities and `afterDiff` the random `EntityGuid`s of the inserted instances: **exactly CE-4792**, not fixed here.
  - **L-2.** Run line `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1 NO_BUILD=1 scripts/scenario-regression.sh tr-episode-verdict-per-trainee`: pass (8 expect rows + the walk row, no read-check throw). `stepped-hash.py --verify tr-episode-verdict-per-trainee --threads 1,4,8`: **STATE EQUAL (EntityGuid excluded)**, 0 types differ at 4 and at 8 threads (simTime 26.0000019 in all three; ticks 1628 / 1626 / 1636 are frames, not steps).

## 47. CE-6510 — the station's SELF episode path: a self-trainee runs an EPISODE step (§15 P-3 … P-7), AS TO BE BUILT *(ui, `2026-12-03`; coordinator NOTE_Coordinator_To_Ui_CE6510_Approved_A.md; build-state: READY-TO-BUILD)*

**INVENTORY (§47):**
- Graph queries:
  - `search_graph name_pattern ".*(Episode).*"` for `Class` returned the handlers (`CgfEpisodeLoadHandler`, `ReferenceEpisodeLoadHandler`), `ManageEpisodeIntent`, `EpisodeTag`, `EpisodeId`, `EpisodeSpec`, `EpisodeConsensusAggregator`, `EpisodeRecorderModule` and others.
  - `search_graph name_pattern ".*MasterControl.*"` returned `IClusterMasterControl` (with `ManageEpisode`, `IClusterMasterControl.cs:55`) and its four implementations, the bus one being `OrchestrationBusMasterControl.ManageEpisode` (`:77`).
- grep:
  - The refusal: `TrainingFlow.RequestBriefing` (`TrainingFlow.cs:325`).
  - The check-in half of the episode path: `TrainingFlow.Episodes.cs` (`TickOnSite`, `ScanForEpisodes`, `StartEpisode`, `Advance`, `JudgeWhenEnded`, `BuildEpisodeDraft`).
  - The site decision: `TryFindSpawn` (`:542` `_siteNet`), and `TickSpawning` `:470`, where ONLY InstructorLed goes OnSite.
  - The verify run's episode row: `ScenarioVerification.ApplyEpisode` (`:1826-1840`, an `EpisodeSpec(id, null, course, at, args, true)` through `Master.ManageEpisode`).
  - The env factory is built ONCE in `TrainingStationCore.FlowEnvironment` (`:78-88`) from `TrainingStationServices` (`Send` only).
  - The plan runs: `mk-basic` M-4…M-7 `run {episode, host}`.
  - The host `training/marksmanship/mk-engage-patrol`: `@Start` is a `SpawnArea` whose site is `Lane1`.
- Coverage could not be checked.

| the design rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the episode half exists, but only for a CHECK-IN: spawn at a site ⇒ OnSite; each member instance of his = one attempt; judged by its `EvaluationClose` | ✅ `TrainingFlow.Episodes.cs:91-329`, `TickSpawning:470` | ✅ §43 OS-3…OS-6 |
| an episode is started by ONE op on every host: `IClusterMasterControl.ManageEpisode(EpisodeSpec course+at)` | ✅ `IClusterMasterControl.cs:55`, bus `:77`, verify run `:1837` | ✅ §40 EP-14 |
| the stop is the built two-step close (judge, then remove) | ✅ §42 (CE-4766) | ✅ §42 |
| ⭐ the proven solution: a flow that OWNS a long-running host world and runs sessions in it — load once, then start / stop SUB-SESSIONS (an arena's rounds, a range's details) | — | ⭐ adopted: it is P-3; the measured reason it fits is that the host load is the expensive step (`LoadTimeoutMs` 180 s) and a course is cheap |

```mermaid
stateDiagram-v2
  [*] --> Choosing
  Choosing --> Briefing : Choose — a scenario step, ⭐ or an EPISODE step (no refusal)
  Briefing --> Loading : Start — scenario: load it · ⭐ episode: load its HOST (unless the host is already Live, see Choosing ⇒ Starting)
  Loading --> Spawning : Live
  Spawning --> Starting : ⭐ an episode step, spawned at a site (the header's start, or the station's spawn on that host)
  Spawning --> Running : a scenario step (unchanged)
  Starting --> OnSite : ⭐ the flow sends ManageEpisode(start: course at the site's RefKey, args + subject = his guid)
  OnSite --> Debriefing : ⭐ SELF: HIS attempt (minted by the scan, ONE path) is Judged ⇒ its draft is the run's
  Running --> Debriefing : (unchanged)
  Debriefing --> Saving
  Saving --> Choosing : ⭐ an episode run: the HOST stays Live, his man stays (P-3)
  Saving --> Unloading : a scenario run (unchanged)
  Choosing --> Stopping : ⭐ an episode step on the SAME host while an episode of his is still in the world
  Stopping --> Starting : the episode's entities are gone (the two-step stop, §42)
  Choosing --> Unloading : ⭐ Back, a scenario step, or ANOTHER host — the host world goes first
```

*What the picture shows that prose hid: the self path adds only three states (Starting, Stopping, and OnSite's exit to Debriefing). Everything between "the course is in the world" and "his attempt is judged" is the check-in path, unchanged, so there is ONE way an episode attempt is minted, judged and drafted.*

```mermaid
sequenceDiagram
  participant P as Station page (T3 Start)
  participant F as TrainingFlow (self)
  participant M as IClusterMasterControl
  participant W as node world
  participant S as ITrainingService
  P->>F: Start (an EpisodeRunStamp step, host H)
  F->>M: Transition(Live load H) — only when H is not already Live
  F->>W: spawn at the header's start (a site ⇒ _siteNet)
  F->>M: ManageEpisode(EpisodeSpec(epi id, course, at = site RefKey, args{subject}, start))
  W-->>F: an episode-tagged member instance of his (ScanForEpisodes — the check-in path's code)
  F->>S: StartAttempt(EpisodeRunStamp) (Advance — unchanged)
  W-->>F: EvaluationClose Ended (JudgeWhenEnded — unchanged) ⇒ draft
  F->>F: SELF ⇒ Debriefing with that draft (the scenario path's debrief + save)
  P->>F: Next / Repeat (an episode on H)
  F->>M: ManageEpisode(stop, epi id) — the two-step close
  W-->>F: the course's entities gone ⇒ the next start
```

```mermaid
graph TD
  ED[Editor: TrainingStationServices.ManageEpisode = its master.ManageEpisode] --> CORE[TrainingStationCore.FlowEnvironment — ONE env]
  CGF[CGF brain node: = OrchestrationBusMasterControl.ManageEpisode] --> CORE
  CORE --> FLOW[TrainingFlow — ticked by TrainingStationCore.Tick in the host's Update]
  FLOW -->|start / stop| MASTER[ClusterMaster.ProcessManageEpisodeIntents]
  MASTER --> H[the episode handler on the nodes — §40]
  HL[a headless host without a master]:::dead -.->|ManageEpisode null ⇒ the step is refused with the reason| FLOW
  classDef dead stroke:#c33,stroke-dasharray:4
```

*Who calls what each frame: the flow is ticked by the station core in the host's own Update (CE-4815), never by a sim phase. So the parallel rule's checks apply only to the world reads it already does. A host whose services carry no master refuses an episode step with a reason, and never waits forever.*

| # | decision | why |
|---|---|---|
| SE-1 | ⭐⭐ `TrainingStationServices` gains `Action<ManageEpisodeIntent>? ManageEpisode`, passed into `TrainingFlowEnv` by the ONE factory (`FlowEnvironment`); the editor passes its master's `ManageEpisode`, the CGF node `OrchestrationBusMasterControl.ManageEpisode`. ⛔ A caller that holds a master must pass it (the silent-default rule: a rail asserts it on the CONSTRUCTED env, per host) | the one existing op (§40), never a second path |
| SE-2 | ⭐ `RequestBriefing` accepts an `EpisodeRunStamp`: `_scenarioPath` = its HOST, `_course` / `_courseArgs` from the stamp; with no `ManageEpisode` the step is refused *"this host cannot start an episode"* | the refusal names the reason, never a silent wait (the measured defect: no PROBLEM was raised) |
| SE-3 | ⭐ Start: when the cluster is Live on the same host (and its exercise is the flow's), go straight to Starting (no reload, P-3); otherwise the Live load of the host as today | P-3: a world load only when it must |
| SE-4 | ⭐⭐ Spawning: a SELF episode step spawned at a site ⇒ Starting (the `:470` branch, widened to Self when the step is an episode). Starting sends `ManageEpisode` start ONCE: id = a fresh `EpisodeId`, course, `at` = the site's RefKey (`RefKeyOfNet(_siteNet)`), args = the stamp's args + `subject` = his guid; then OnSite. ⛔ The attempt is minted by `ScanForEpisodes` (ONE path) — the flow does not call `StartAttempt` itself | §43's attempt rule stays the only one |
| SE-5 | ⭐⭐ OnSite in SELF mode: when the attempt of the episode the flow started reaches Judged ⇒ `_draft` = its draft, the episode attempt is marked Done WITHOUT its own record call, and the flow enters Debriefing ⇒ Saving (the scenario path's ONE save) | one save path for a self run; the debrief controller (CE-4817) sees state Debriefing as for a scenario |
| SE-6 | ⭐ Saving, an episode run ⇒ Choosing with the host Live and his man kept; the next Choose: an episode step on the SAME host ⇒ Stopping (`ManageEpisode` stop of the last episode; wait until its entities are gone, `EpisodeTag` count 0) ⇒ Starting; anything else (Back, a scenario step, another host) ⇒ Unloading first | P-3 |
| SE-7 | ⭐ his man between courses: kept where he is (⚠ P-3's reset at the lane, the course's `loadout`, is NOT built here: it needs a reset op the deploy server does not have — filed as a follow-up row, not silently skipped) | scope; said |
| SE-8 | ⭐ the off-frame landing: the episode start's acceptance is observed in the WORLD (the scan), never by a task's `IsCompleted` (CE-4794 `StepLanding` stays the service calls' rule) | the coordinator's note |
| SE-9 | ⭐ a run id `epi-…` (the existing `RunIds.Episode`); the debrief's `RunStartSim` = the attempt's `SimStart`; the station's recording window per §43 OS-5 | §43 |

**The proof (R-4277):**
- `tr-station-episode-step`, a self trainee at desk-01 who chooses M-7:
  - the host loads and the flow reaches OnSite;
  - his attempt's run id starts `epi-`;
  - the course's verdict reaches Debriefing;
  - choosing M-7 again stops the first episode before the second starts (`episode(<first>).entities == 0` before `episode(<second>).entities > 0`).
- Then `tr-mk-engage-debrief` / `tr-mk-engage-watch` (CE-4817).
- Rails: `TheTrainingFlowTests` (the flow's own suite) under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`.
- A forwarding rail per host: the constructed env carries `ManageEpisode`.

⭐ **§47 AS BUILT (`2026-12-03`, ui, CE-6510)** — `TrainingFlow.cs` / `TrainingFlow.Episodes.cs` (`Starting`, `Stopping` states; `TickStarting`, `TickStopping`, `SelfJudged`, `ReleaseKeptHost`), `TrainingStationCore.cs` (`ManageEpisode` on the services and the env), `EditorSubsystem` / `CgfSubsystem` (`ManageEpisode: master.ManageEpisode`), `StationSession.Map` (Starting / Stopping show as Spawning). Rails: `TheTrainingFlowTests.SelfEpisode_*` (3: the editor's env carries the op · no master ⇒ refused with the reason · the whole path, red-proved twice), `TheCgfComposesTheTrainingStationTests.CgfPassesItsMastersEpisodeOpToTheFlow`, scenario `tr-station-episode-step`. Per row:

| row | as built |
|---|---|
| SE-1 | ✅ as designed. `TrainingStationServices.ManageEpisode` → `TrainingFlowEnv.ManageEpisode` in the ONE factory; the editor and the CGF node pass `master.ManageEpisode`. The forwarding rail asserts it on the CONSTRUCTED env (`TrainingStationCore.PassesManageEpisode`; the editor also on the flow's env) |
| SE-2 | ✅ `RequestBriefing` takes an `EpisodeRunStamp` (host = `_scenarioPath`, course + args kept); no op ⇒ *"this host cannot start an episode"* (`TrainingFlow.EpisodeRefusal`) |
| SE-3 | ✅ Start reuses a Live host of the same path with his man still Playing (`_hostKept`); otherwise the kept host is released and the load sequence unloads before it loads. ⚠ the choice is taken at **Start** (Briefing), not at Choose: Choose only briefs, so "Choosing ⇒ Stopping" of the diagram is "Briefing ⇒ Stopping" |
| SE-4 | ✅ Spawning ⇒ Starting for a self episode step at a site (not on a respawn: that goes back OnSite); Starting sends ONE start (fresh id, `at` = the site's RefKey, the stamp's args) ⇒ OnSite; the scan mints the attempt. ⚠ **`subject` is NOT added to the args**: the courses use `members: "site"` (`macros/courses/*`, `macros/test/tr-episode-*`), so the member macro's `subject` is filled by the member insertion, exactly as for a check-in; the check-in path passes none either |
| SE-5 | ✅ `SelfJudged`: `_draft` = the attempt's draft, the attempt is Done without Advance's own record, State = Debriefing; `CloseDebrief` records ONCE. The run id the flow shows is the episode's (`flow(n).runId`); the recording window keeps the HOST run id (`_hostRunId`) |
| SE-6 | ✅ Saving ⇒ Choosing with the host Live and his man kept; the next Start of an episode on that host with his course still in the world ⇒ Stopping (ONE stop, wait until no `EpisodeTag` of that episode remains, 30 s wall deadline ⇒ back to Choosing with the reason) ⇒ Starting. ⚠ an attempt of the stopped course that was never judged is DROPPED (not recorded). ⚠ added: `GiveUp()` in OnSite of a self episode sends the §42 stop with `Keep` (close and judge, remove nothing) — a patrol has no end of its own; `LogOut` from Choosing with a kept host releases the man and unloads |
| SE-7 | ✅ his man stays where he is; the lane reset (loadout) is NOT built — follow-up (needs a reset op the deploy server lacks) |
| SE-8 | ✅ observed in the WORLD (the scan); no task `IsCompleted` is read for the start |
| SE-9 | ✅ `RunIds.Episode`; `RunStartSim` = the attempt's `SimStart` |

📐 Cue paths added for the proof (`docs/DESIGN_Scenario_Regression.md`): `flow(n).runId`, `flow(n).episode(i).entities`. Known: `CloseStation` from Choosing with a kept host leaves the host Live (follow-up).

**✅ AS BUILT `2026-12-03` (ui, CE-6510; task 33 `726f5a1743` + `5fb10ada41`, task 34 `f841a2e773`):**

| as built | deviation from §47, and why |
|---|---|
| SE-1, SE-2, SE-5, SE-8, SE-9 as written; forwarding rails on the CONSTRUCTED env for the editor and CGF (`TrainingStationCore.PassesManageEpisode`) | — |
| SE-3: a Live host of the same path with his man Playing is reused; else the load sequence unloads before it loads | decided at **Start** (from Briefing), not at Choose — Choose only briefs; the diagram's Choosing ⇒ Stopping is Briefing ⇒ Stopping |
| SE-4: ONE start (fresh id, `at` = the site's RefKey, the stamp's args) | ⛔ no `subject` arg: every course (`macros/courses/*`, `macros/test/tr-episode-*`) uses `members: "site"`, as the check-in path does |
| GiveUp on a self episode = the §42 stop with `Keep` ⇒ the course closes and is JUDGED (its real verdict), not recorded Aborted "gave up" | an engagement has no end of its own: giving up IS its normal end |
| a never-judged attempt of a stopped course is dropped, not recorded · LogOut / CloseStation from Choosing drop a kept host through ONE `DropKeptHost` (task 34; not in `Dispose`, which a verify run's seat reset calls) | — |
| cues `flow(n).runId`, `flow(n).episode(i).entities` | the flow mints its own episode id, so no scenario name could address it |
| SE-7 (the lane reset) not built | ⇒ CE-6512 |
| proof: `tr-station-episode-step` 13/13; `tr-mk-engage-debrief` PASS; `tr-mk-engage-watch` red on its 3 Seek rows ⇒ CE-6513 (a second review in one verify run) | — |


## 48. CE-6512 — the LANE RESET between two courses on one host (P-3, E-69) *(backend, `2026-12-05`; the queue's G-2; build-state: BUILT — see its AS BUILT at the end of this section)*

**INVENTORY** *(read-only sweep + grep, `2026-12-05`)*: ⛔ no reset, re-equip or teleport operation exists (the deploy server's kinds are flags — `Leave`, `Trainee`, `Observe`, role — `GameplayTopics.cs:25-56`, `DeployProcessorSystem.cs:236-250`); the only runtime moves are TEST hooks (the runner's `move`, `SimHostApp.TestHook_SimulateDrag` — write `SimTransform`, mark WorldPos dirty, `SimHostApp.cs:848-862`) · `SimTransform` is the MUSCLE's (`HrotOwnershipGroups.cs:155`); `StanceIntent` the BRAIN's, written only through `StanceRequest.Set` (`StanceRequest.cs:17-24`) · a body moved from outside is teleported by the physics (Stride notices an external `SimTransform` change, zeroes a vehicle's velocity — `BulletPhysicsBodyService.cs:1257, 1288`) · the brain-decides / muscle-applies precedent: `ManualDrive` (brain group, `dtManualDrive`, `HrotOwnershipGroups.cs:73-75`) and drone `AirframeCondition` · the lane's point: the station flow already resolves it (`Spawns[scenario]` else the header's `Start`, `TrainingFlow.cs:584-612`) · the flow's seam: `TickStopping` waits until the course is gone, then `Starting` (`TrainingFlow.Episodes.cs:392-405`) · ⚠ a course's `loadout` is DESIGN-ONLY (§15 :801-889; `TrainingBlocks.cs` parses no `loadout`; no course macro has one).

```mermaid
classDiagram
  direction LR
  class PlaceRequest { <<NEW unmanaged, recorded, BRAIN group, on the man>> Pos : WorldPoint · Yaw : float · Seq : uint }
  class PlaceRequestSystem { <<NEW, the MUSCLE (SimTransform's owner), serial>> Seq moved ⇒ write SimTransform (pos, yaw), velocity 0, WorldPos dirty — the drag hook's pattern, ONE writer }
  class TrainingFlow { <<existing>> + a Resetting step between Stopping and Starting }
  class StanceRequest { <<existing — the one stance writer>> Set(man, Standing) }
  class SpawnPoints { <<existing>> the lane's point }
  TrainingFlow ..> PlaceRequest : Seq + 1, the lane's point (dtPlaceRequest, brain → muscle)
  TrainingFlow ..> StanceRequest : standing
  PlaceRequestSystem ..> PlaceRequest : applies once per Seq
```

```mermaid
sequenceDiagram
  participant F as station flow (brain)
  participant M as his man
  participant P as PlaceRequestSystem (muscle — the same node on the editor)
  F->>F: Stopping: the course is gone (EpisodeInWorld false)
  F->>M: PlaceRequest {lane point, yaw, Seq+1} · StanceRequest.Set(Standing)
  P->>M: Seq moved ⇒ SimTransform = the point, velocity 0, dirty
  F->>F: Resetting: wait on STATE — his SimTransform within 0.5 m of the point (deadline 10 s ⇒ the reason names it, the course starts anyway)
  F->>F: Starting
```

*What the pictures show that prose hid:* the position is the muscle's, so the brain cannot write it — it writes a REQUEST the owner applies, exactly as `ManualDrive` does; on the editor both ends are one node, so one path serves both hosts by construction; and the flow waits on the man's actual place, never on a time (the D-1 rule).

| # | decision | rejected — one line |
|---|---|---|
| LR-1 | ⭐⭐ **`PlaceRequest` (brain group, unmanaged, recorded, `Seq`) + `PlaceRequestSystem` on the `SimTransform` owner** — the ONE way a brain moves a live body | a deploy-server op: the server is not the position's owner either · an event topic: lost by a late joiner · writing `SimTransform` on the brain: the muscle overwrites it |
| LR-2 | ⭐ **the flow resets in a `Resetting` step** after Stopping (the course gone) and before Starting; the point is the one the flow already resolved for his spawn | resetting at Starting: the old course's figures may still stand there |
| LR-3 | ⭐ **stance → standing** through `StanceRequest.Set`; a possessed man's next key press takes over as usual | — |
| LR-4 | ⛔ **loadout: NOT in this slice** — no course declares one (`TrainingBlocks` parses none); when one does, the reset re-equips through `DeviceEquip.EquipAtSpawn` (E-4) | building a re-equip with nothing to read |
| LR-5 | ⭐ **the wait is on state** (within 0.5 m), deadline 10 s ⇒ a reason, the course still starts | a fixed delay |

**Proof (R-4277):** rails — `PlaceRequestSystem` applies once per `Seq` (a repeated sample does nothing), zero velocity, 0 B steady; the flow's Resetting step (moves, waits, deadline reason); parallel checks; the wire round-trip `dtPlaceRequest` (next free ordinal, measured at build). Scenario `tr-episode-lane-reset` — two courses on one host; the trainee walks 10 m off his lane during course 1; course 2 starts with him within 0.5 m of the lane point and standing — editor AND `cluster-verify-split.py` (if the course runs on the split; CE-3526 may block — then the editor only, said so).

⭐ **§48 AS BUILT (`2026-12-05`, backend, CE-6512; the prior READY-TO-BUILD state above is SUPERSEDED where it differs — each difference is in the table).**

| row | as built |
|---|---|
| LR-1 | ✅ `PlaceRequest {Pos: WorldPoint, Yaw: float (radians, as `ManualDrive.Yaw`), Seq: uint}` — `Fdp.Toolkit.Navigation` beside `ManualDrive`; **component id 94** (measured FREE by `ComponentIdCatalogueTests`; its only other users are `Fdp.ModuleHost.Tests` fixtures, a project that never registers a Hrot type); Brain group (`HrotOwnershipGroups`), registered in `HrotSharedComponentRegistry`; wire **`dtPlaceRequest` = 267** (`EntityPlaceRequest`, reliable · transient-local · keep-last 1; the `RamOrder` pair, on change — a new `Seq` is a change; ingress ADDS the component with its final value, the man carries none until his first request); `NedOwnershipGroupBinding` maps it; `SharedTranslatorPack` yields both translators |
| LR-1 system | ✅ `CarKinem.Systems.PlaceRequestSystem` in `GroundKinematicsModule.SimulationSystems`, FIRST after the trajectory restore (before the spatial hash and anything that moves a body), `WithOwned<SimTransform>` as the mover's own query, `EveryFrame` (a paused world places too). Once per `Seq`: a per-body memo on the system (not static); writes `SimTransform` pos + yaw, zeroes `SimVelocity` and `VehicleState.Speed`. ⚠ **Deviation — adoption:** the first pass over a world, and every pass after the world is REPLACED in place (`WorldEpoch.Moved`), ADOPTS the requests it finds as already applied — a restored man stays where he was saved, a node booting mid-exercise never teleports him on a stale request (the cost: a request that arrives before the system's very first tick is lost — only at node boot) |
| LR-1 mark dirty | ⛔ **Deviation — no `WorldPos` dirty mark.** The drag hook's `SmartEgressUtil.MarkDirty` is read by NO `dtWorldPos` egress (grep: nothing but the hook calls it; the position egress compares `SimTransform` with its shadow), so the system writes only `SimTransform` |
| LR-2 | ✅ `TrainingFlowState.Resetting` — entered from Briefing's kept-host path in BOTH cases (his last course still in the world ⇒ Stopping ⇒ Resetting; already gone ⇒ Resetting) and replaces Stopping's old exit to Starting. The point is his SPAWN POINT (`_pointNet`, kept at the spawn), read through the ONE shared `SpawnPoints.PlaceOf` (the ground there + its `FacingDeg`; `PickPoint` now ends in it too — one place for "where a point puts a man"). `StationSession.Map` shows Resetting as Spawning, `CloseStation` treats it as active |
| LR-1 flow's write | ✅ the flow writes the man's `PlaceRequest` DIRECTLY on the node's world (added with its final value the first time, `Seq` + 1 after) and `StanceRequest.Set(Standing, 0)` — the same thread and the same all-in-one node that already hold the flow's reads; ⚠ **on a split cluster the flow's node is not the brain's node**, so the request is published only where the node owns the `dtPlaceRequest` group — see CE-3526 below |
| LR-3 | ✅ as designed |
| LR-4 | ✅ as designed — no loadout |
| LR-5 | ✅ within 0.5 m (horizontal), deadline **10 sim seconds** (`SimClock`), the reason in `LastRefusal` — *"the man was not at the lane point after 10 s (N m from it); the course starts anyway"* — and the course starts. A missing man / point / registration gives its own reason and starts too |

**Rails (the feature's own suite first, T-1):** `TheTrainingFlowTests.SelfEpisode_StepRunsTheCourse_…` EXTENDED (he walks 10 m off and crouches between the courses; at the second course's first frame he is within 0.5 m, `Seq` 1, standing, no refusal) + NEW `SelfEpisode_TheLaneResetDeadline_NamesTheReason_AndTheCourseStartsAnyway` (the node does not own his `SimTransform` ⇒ nothing applies the request ⇒ Resetting waits, the reason names the lane point and 10 s, the course starts) — 5/5 plain AND under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, red-proved (the request carrying `Seq` 0 ⇒ "Actual: 10 m"); `PlaceRequestSystemTests` (6: once per `Seq`, a repeated sample does nothing, velocity zero, a non-owner does nothing, adoption, **0 B** over 1000 steady passes) red-proved (the memo broken ⇒ red); `EntityGroundDamageTranslatorTests.CE6512_…RoundTripsByteForByte_OnOrdinal267`; the descriptor-map and role-group lists; the composition snapshots regenerated (additive: one system line per host and its renumbering, +1 component type, +2 translators). Scenario **`tr-episode-lane-reset`** (hand-authored, live, anchored on `onsite` / `debrief1` / `second`; host `tests/tr-episode-site-two-courses`, plan `ep-site` step E-1): the walk-off is a `set` row (10 m to (100, 110), crouched); at the first frame the second course exists he is within 0.5 m of (100, 100) and `StanceIntent.TargetStance` reads Standing, no refusal — **PASS in the editor, plain and under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`**. ⚠ The Resetting state itself lasts a frame or two, so no scenario row samples it; the flow rails do. ⛔ **Split (`cluster-verify-split.py`): NOT a proof.** The course runs there (CE-3526 does not block it), but the live driver's `set` cannot write a body's `SimTransform` on A (owned by the muscle — only the HTTP cluster tier retries through the owner), so he never walks off and the reset rows pass vacuously — **whether the request crosses the wire on a real split is therefore NOT proven** (only its byte round trip is: the 267 rail) ⇒ [CE-3551](../../blueprints/Blueprint_Issues_Tracker.md); the HTTP cluster tier has no training service. Editor tier only until CE-3551.


## 49. CE-3566 — the way IN for a tester: the dev-account hint, File › Training management…, the DEMO trainees *(backend, `2026-12-12`; build-state: BUILT — see its AS BUILT at the end of this section)*

> 🔒 User, `2026-12-12` (R-3124): *"in self-training i have no idea how to log in to try it. also Hrot main screen is missing the menu item to open the trainee
> management web page. I think HROT needs some example trainee with example data already existing as part of the seeding data so it is possible to test all the
> features of self-training and training management."* · *"clicking the training management button on main menu should start the backend on some default port
> if not yet running and open a web browser on the local url (if the menu is on the editor or cgf cluster node where the backend would run anyway)"*

**INVENTORY** — `scripts/cbm.sh search_graph` `(TrainingHistory|TrainingHttpComposition|TrainingStationCore|ContentSeed|TrainingStationScreens|ScenarioMenuCommands|.*Seed.*Training.*)`
Class ⇒ **3** (`ContentSeed`, `ScenarioMenuCommands`, a seed rail) — ⚠ the index is STALE for the training subsystem (it misses `TrainingHistory`, `TrainingComposition`), so the
set below is grep's, and coverage could not be checked:

| exists | file | used for |
|---|---|---|
| the dev roster + PBKDF2 credentials (PIN `000000`, SD-3/SD-4) | `training/trainees/dev-*.json`, `training/private/credentials/**` | ⭐ reused: the demo trainees join it the same way |
| the seed rule for `training/` | `ContentSeed.SeedTraining` (`ContentSeed.cs:89`) | ⭐ extended: `demo/**` copied as a definition |
| the HISTORY writer (MR-1, the `history` do-row) | `Hrot.Editor/Director/TrainingHistory.cs` + `ScenarioChecks.HistoryAction` | ⭐ reused, MOVED to `Hrot.Training.Station` so the CGF node has it too — one writer |
| the ONE training composition (gate, host, slot, opt-in HTTP host) | `TrainingComposition.cs` | ⭐ extended: `EnsureHttp` and the demo history on the OWN host |
| the HTTP host + web app composition | `TrainingHttpComposition.Start` (env-port only) | ⭐ extended: a start on a GIVEN port |
| the three shared Self-training delegates, both hosts | `TrainingStationCore` (`:143`), `ScenarioMenuCommands.Register` | ⭐ mirrored: two delegates for the new item |
| the T1 login page | `TrainingStationScreens.DrawLogIn` (`:169`), port `ITrainingStation` | ⭐ extended: one hint line |

```mermaid
classDiagram
  class TrainingComposition { <<existing>> +Start() +Http +EnsureHttp(defaultPort) NEW }
  class TrainingHttpComposition { <<existing>> +Start(host, portEnv, webRootEnv, repoRoot) +StartOn(host, port, webRoot) NEW +ResolveWebRoot() }
  class TrainingWebPublish { <<NEW, Hrot.Training.Http>> +Ensure(repoRoot) Task~string?~ +State }
  class DemoHistory { <<NEW, Hrot.Training.Station>> +ApplyOnce(host) : problems }
  class TrainingHistory { <<existing, MOVED from Hrot.Editor.Director>> +Apply(host, HistoryAction) }
  class HistoryAction { <<existing record, MOVED with it>> }
  class TrainingStationCore { <<existing>> +OpenTrainingManagement() NEW +TrainingManagementDisabledReason() NEW +DevAccountsHint() NEW }
  class ScenarioMenuCommands { <<existing>> File/Training management… NEW }
  class ITrainingStation { <<existing port>> +DevAccountsHint NEW, default null }
  class StationSession { <<existing>> }
  class TrainingStationScreens { <<existing>> T1 hint line NEW }
  class ContentSeed { <<existing>> SeedTraining copies demo/** NEW }
  TrainingComposition --> DemoHistory : Start, OWN host only
  DemoHistory --> TrainingHistory
  TrainingHistory --> HistoryAction
  TrainingStationCore --> TrainingComposition : EnsureHttp
  TrainingComposition --> TrainingWebPublish : web root missing
  TrainingComposition --> TrainingHttpComposition : StartOn
  ScenarioMenuCommands --> TrainingStationCore : two delegates, both hosts
  StationSession ..|> ITrainingStation
  TrainingStationScreens --> ITrainingStation : DevAccountsHint
  StationSession --> TrainingStationCore : DevAccountsHint
```

*What the picture shows that prose hid:* nothing here is a second implementation — the demo history is the MR-1 writer moved to where both hosts reach it; the menu item is
two delegates on the core every host already gets; the HTTP start is the existing composition given a port. The only NEW logic is the publish-on-first-use and the "once" rule.

```mermaid
sequenceDiagram
  participant U as User
  participant M as File menu / Start surface
  participant C as TrainingStationCore
  participant T as TrainingComposition
  participant P as TrainingWebPublish
  participant H as TrainingHttpComposition
  participant B as Browser
  U->>M: Training management…
  M->>C: OpenTrainingManagement()
  C->>T: EnsureHttp(8180)
  alt the host already listens (env port, or an earlier click)
    T-->>C: its URL
  else no web root yet (a source checkout)
    T->>P: Ensure(repoRoot) - dotnet publish to artifacts/training-web, background
    Note over M: item greyed - "publishing the web app (first time, about a minute)"
    P-->>T: wwwroot
    T->>H: StartOn(host, port, wwwroot)
  end
  C->>B: open http://localhost:port/
```

*What it shows:* one click always ends in a browser at the running app; the port is the env var's when set, else 8180; the first click in a source checkout publishes once.

```mermaid
graph TD
  ED[EditorSubsystem - File menu, Start surface] -->|ScenarioMenuCommands.Register| CORE[TrainingStationCore]
  CGF[CgfSubsystem - File menu, brain node with UI] -->|ScenarioMenuCommands.Register| CORE
  CORE --> COMP[TrainingComposition - the ONE per node]
  COMP -->|Start: own host only| DEMO[DemoHistory.ApplyOnce]
  SLOT[TrainingHostSlot.BeginRun - verify run] -.never.-> DEMO
  COMP --> HTTP[TrainingHttpHost + web app]
```

*What it shows:* the demo history reaches the editor's and the CGF node's OWN store only — a verify run's fresh host never gets it (dotted), so no scenario verdict moves.

📄 Mockup (the acceptance spec, R-4138): [`mockups/training-way-in.svg`](mockups/training-way-in.svg) — generated by `scripts/gen-training-way-in-mockup.py`; the Start-surface action (DM-2) and T1's dev line (DM-1).

| # | decision | why |
|---|---|---|
| DM-1 | ⭐⭐ **T1 shows ONE hint line under the PIN** while the host's roster holds active DEV trainees: *"Development accounts: DEV-001 · DEV-002 · DEMO-001 · DEMO-002 — PIN 000000"* (locked ones left out). A NAS without dev trainees shows nothing | the dev PIN is already public (SD-3); a site's real roster never prints |
| DM-2 | ⭐⭐ **File › Training management…**, right after Self-training… (so the Start surface draws it as a button too), drawn in every cluster state; greyed with its reason on a node that does not host the training service (the CGF node: unless it is the elected deploy server, as Self-training…) | user: *"start the backend … if not yet running and open a web browser"* |
| DM-3 | ⭐⭐ **the port: `HROT_TRAINING_HTTP_PORT` if set, else 8180** (measured free in the repo); a click is the explicit ask, so §38's "no port nobody asked for" holds | §38 rejected always-on, not on-demand |
| DM-4 | ⭐ **no web root ⇒ publish once on first use** (`dotnet publish` of `Hrot.Training.Web` into `artifacts/training-web`, measured 40 s / 15 MB), in the background, the item greyed with the reason meanwhile; ⛔ never in the ordinary build (WA-3). No SDK / no source tree ⇒ greyed: *"the web app is not published (scripts/publish-training-web.sh)"* | WA-3's reason (a fast build) kept |
| DM-5 | ⭐⭐ **two DEMO trainees**, `dev: true`, unit `demo` (never `dev`: a unit view of `dev` in a scenario does not move), PIN `000000` through the SD-3 helper: **`demo-trainee-1` (DEMO-001)** on nav-basic, mk-basic and dr-basic with a rich history; **`demo-trainee-2` (DEMO-002)** on nav-basic with an old history (faded proficiency) and a NO-GO an hour ago (the rehearsal cool-down) | user: *"test all the features"* |
| DM-6 | ⭐⭐⭐ **their history is `training/demo/<key>.history.json` in the MR-1 do-row's own JSON** (`attempts` with `ago`, `events`), written by THE MR-1 writer, ONCE: at `TrainingComposition.Start`, for a demo file whose trainee is DEV and has NO attempt and NO event in the store. ⛔ SUPERSEDES SD-4's *"the seed writes no history"* for these two trainees only | SD-4's reason was *"a seed that wrote events would rewrite history at every start"* — "once, when empty" never rewrites; ⭐ times relative to the first start, so the cool-down and the fade look fresh |
| DM-7 | ⭐ **verify runs never get it**: `TrainingHostSlot.BeginRun` builds its host without DemoHistory | the cues assume *"the run's host is fresh, so every attempt is the run's"* (`TrainingCue.cs:173`) |

Rejected: **always-on HTTP host** — §38 · **publish in the ordinary build** — WA-3, +40 s per build · **a second history format or writer** — MR-1 exists · **demo history
with fixed dates** — the cool-down and the fade would be stale on any later day · **demo trainees in unit `dev`** — would move a unit overview in a scenario.

**Done when** (feature scenario + rails): the rails `Seed_DemoHistory_Once` (applied when empty, never twice, never on a non-dev, never in a verify run), `Menu_TrainingManagement_*`
(registered on both hosts, the port rule, the greyed reasons), `T1_DevAccountsHint` (shown with dev trainees, absent without); the scenario `tr-demo-seeded` (a demo trainee's
progress and the cool-down read through the service); the T1 and Start-surface frames compared with their mockups.

⭐ **§49 AS BUILT (`2026-12-12`, CE-3566)** — as designed, with these differences:
- **The history parser moved too**: `TrainingHistory.Parse` (and `AgoOf`) live beside the writer in `Hrot.Training.Station/TrainingHistory.cs`; `ScenarioChecks`'s `history` row calls it. One parser, one writer.
- **The dev instructors' scope is `["demo", "dev"]`** (demo FIRST): the web app opens on the instructor's first unit, so a tester sees data on the first screen.
- **`TrainingCompositionOptions.ManagementDefaultPort`** (null = 8180) lets a rail pick a free port without the env var (which starts the host at boot).
- **No `tr-demo-seeded` scenario**: a verify run's host never gets the demo history (DM-7), so a scenario cannot see it — the rails `CgfTrainingRails.CE3566_*` (written completely and once, never over a real trainee, never into a verify run's host) carry it, with the end-to-end run below.
- 📐 **End to end** (Release editor, windowed under Xvfb; the menu command through `POST /editor/commands/training.management/invoke`, the seam a click uses): the item enabled; the first invoke published the app and the backend answered on 8180; a second invoke reused it; Playwright signed in as `dev-instructor` and read the demo unit (levels held, proficiency, trends), DEMO-001 (navigation Level 1, marksmanship's rehearsal in its cool-down "opens in 21 h · 2 more training runs", 15 attempts), DEMO-002 (its N-2 rehearsal in cool-down) and M-2's statistics (pass rate 67 % of 3, the most-failed indicators). ⚠ A HEADLESS editor has no shell command dispatcher: the menu item is a windowed (or CGF-with-UI) feature, as every menu item.
- ✅ **The drone steps are scored** (the gap found here, fixed the same day): an EPISODE step took its skills from nothing — `HeaderStepCatalog.EpisodeStep` returned no skills, so `skillsOf` on an episode step (M-6, M-9, M-11, the drone steps) could open only by an instructor's release, and the recommender saw no skills. ⭐ Now `HeaderStepCatalog.EpisodeEvaluation(course)` reads the course's per-trainee evaluation library (its `MemberEvaluation` entity, §31) and the step trains that library's skills; the demo writer stamps an episode attempt's indicators and run path the same way. Rails `CgfTrainingRails.CE3566_AnEpisodeStep_TrainsItsCoursesEvaluationSkills` (red-proved: empty skills ⇒ red) and the demo-history rail's drone assertion; 11 training scenarios (the six drone courses, dt-debrief, tr-station-episode-step, tr-nav-proficiency-fade, both tr-mk-engage) pass.

## 50. CE-3567 — PLANS ARE MAINTAINED IN THE WEB APP: list, edit as a draft, check, publish, retire, assign *(backend, `2026-12-12`; R-3125; build-state: BUILT — the API half by backend, the web pages by ui, see their AS BUILT tables at the end)*

> 🔒 **User, `2026-12-12`:** *"No way of maintaining plans by hand"* — then, on the seven leans below: *"Leans accepted"*.
> ⛔ This SUPERSEDES trainee design Q-2 (*"JSON on the NAS by hand first; an instructor's plan editor in HROT later"*) and T-58's *"Plans stay JSON files authored
> in git"*, and §22 / `ContentSeed`'s *"`plans/**` always replaced"*.

**INVENTORY (§50)** — graph (`search_graph name_pattern ".*(Plan|StepCatalog|Unlock).*"`, after a re-index: the first query returned 0 for `HeaderStepCatalog`, the
index was stale) + grep; ⚠ coverage could not be checked (no `check_index_coverage` through the CLI):

| what exists | where | used by the editor as |
|---|---|---|
| `PlanRecord { Id, Version, Name, Recommend, Guided, Parts[] }`, `PlanPart { Id, Name, Unlock, Steps[] }`, `PlanStep { Id, Scenario, Run, Unlock, NeedsSticks }` | `Contracts/Definitions.cs:39-70` | ⭐ the edited shape — no second plan model |
| `ITrainingStore.Plans()` (reads `plans/*.json`, TOP DIRECTORY ONLY) · `Plan(id)` · `PutPlan(plan, expectedVersion)` (versioned) | `ITrainingStore.cs:16-17`, `JsonFolderTrainingStore.cs:51-62` | ⭐ publish = `PutPlan`; a sub-folder is invisible to trainees |
| `UnlockParser.Parse` · `UnlockEvaluator` · `Recommender` | `Rules/` | ⭐ the check parses every unlock with the SAME parser the offer uses |
| `HeaderStepCatalog.Resolve(scenario)` · `EpisodeEvaluation(course)` · `IStepCatalog { Step, Scenario }` | `HeaderStepCatalog.cs:58,107`, `IStepCatalog.cs:12` | ⭐ the check resolves every step; ⛔ there is NO list of content — added here (PE-5) |
| ⭐ THREE `IStepCatalog`s (graph, after the re-index — grep had found two): `HeaderStepCatalog`, `InMemoryStepCatalog`, and **`CompositeStepCatalog`** (first part that knows a step wins), which is what the service gets in production (`Hosting/TrainingHost.cs:43`: `new CompositeStepCatalog(Headers, Steps)`) | `CompositeStepCatalog.cs:6` | ⭐ `Content()` is on the INTERFACE (the composite unions by path, first wins); ⛔ `PlanCheck` never downcasts to `HeaderStepCatalog` |
| `IInstructorService` — 11 calls; for plans only `AssignPlanAsync`; scope `Instructor`/`Admin` (`InScope`) | `IInstructorService.cs:27`, `TrainingService.Instructor.cs:64,240` | ⭐ extended (PE-2); ⛔ no call lists or reads a plan |
| `StartAttempt` refuses an offer of an older plan version: `ScenarioChanged` *"The plan changed since the list was shown"* | `TrainingService.cs:347` | ⭐ already the publish-while-training answer (PE-7) |
| the web app: Plans and Audit drawer items `Disabled="true"`; Scenarios page = two TYPED fields; no `.razor` calls `AssignPlanAsync` | `Shared/MainLayout.razor:34`, `Pages/ScenariosIndex.razor:8-11` | W5–W8 |
| `ContentSeed.SeedTraining`: `plans/**` copied by `CopyTree` (replace when different) on every seed | `FDP/Toolkits/Fdp.Toolkits/Orchestration/ContentSeed.cs:69,94` | ⛔ would wipe every in-app edit — changed (PE-6) |
| the seeded plans: 11 files, unlock nesting ≤ 1 level (`any/allOf` of leaf clauses) | `training/plans/*.json` (measured) | ⭐ the flat rule form covers all of them (PE-9) |

**Decision:** plans live in the NAS store and are edited in the web app's Plans page — a DRAFT beside the published plan, ONE check in the service, Publish makes the
next version. The repo's plan files become the INSTALLED copy: they seed a plan that does not exist yet, and are otherwise only offered for review.

**Rejected:**
- *Editing the published plan in place* — a trainee mid-list would see half an edit, and every save would be a version.
- *A plan editor in the HROT editor (ImGui)* — instructors already work in the web app; two editors for one record (ruling 9).
- *Keeping git as the source, the app writing back to the repo* — the NAS has no repo; the user ruled git authoring out.
- *A full visual rule builder with nesting* — no seeded plan nests deeper than one level; JSON covers the rest through the same parser.
- *Deleting a plan* — attempts and events keep its id; retire hides it instead.

**Design docs checked:**
- trainee design Q-2, T-58 — ⛔ superseded by R-3125 (known-rot added there).
- §4.2 / §13 R-1, R-2 *apply*: criteria are data; unlocks re-evaluated on every read ⇒ a publish takes effect at the next offer.
- §36 IA-1..IA-3 *apply*: one `TrainingService` behind `IInstructorService`; scope; every write an event.
- §37 / §25 W1-W4 *apply*: the pages and their look; the mockup is the spec (R-4138).
- §22 SD-6 *applies as the precedent*: stations.json is already "copy only when absent".
- trainee design G-16 *applies*: progress against a new version is re-derived (R-2 makes it automatic).

```mermaid
classDiagram
  class IInstructorService {
    <<Contracts, existing + NEW calls>>
    +ListPlansAsync(s, includeRetired) Result~PlanSummary[]~
    +GetPlanAsync(s, id) Result~PlanPage~
    +CreatePlanAsync(s, id, name) Result~PlanPage~
    +SaveDraftAsync(s, PlanRecord draft, expectedDraftVersion) Result~PlanPage~
    +PublishPlanAsync(s, id, expectedVersion) Result~PlanPage~
    +DiscardDraftAsync(s, id) Result~bool~
    +RetirePlanAsync(s, id, on) Result~bool~
    +TakeInstalledAsync(s, id) Result~PlanPage~
    +ListContentAsync(s) Result~ContentEntry[]~
    +ReleaseStepAsync(s, key, plan, step, reason) Result~bool~
    +ListEventsAsync(s, from, to, kind, by) Result~ProgressEventRecord[]~
    +AssignPlanAsync(s, key, plan, on) existing
  }
  class PlanSummary { <<Contracts NEW>> Id Name Version Steps Trainees HasDraft Errors Retired InstalledDiffers }
  class PlanPage { <<Contracts NEW>> PlanRecord Published  PlanRecord Draft  PlanProblem[] Problems  StepUse[] Attempts  bool CanEdit }
  class PlanProblem { <<Contracts NEW>> Severity Where Text }
  class ContentEntry { <<Contracts NEW>> Kind Path Title Area Level ScenarioKind Skills What Judge Host }
  class PlanRecord { <<Contracts existing>> +bool Retired NEW }
  class PlanCheck { <<Hrot.Training/Rules NEW, pure>> +Check(plan, IStepCatalog, AreasRecord, attemptsByStep) PlanProblem[] }
  class IStepCatalog { <<existing>> +Step() +Scenario() +Content() ContentEntry[] NEW }
  class HeaderStepCatalog { <<existing>> +Resolve() +EpisodeEvaluation() +Content() NEW }
  class ITrainingStore { <<existing>> +Plans() +PutPlan() +Draft(id) NEW +PutDraft() NEW +DeleteDraft() NEW +Installed(id) NEW }
  class TrainingService { <<existing>> plans half NEW in TrainingService.Plans.cs }
  class ContentSeed { <<Fdp.Toolkits existing>> plans: copy-if-absent + installed/ always }
  TrainingService ..> PlanCheck
  TrainingService ..> ITrainingStore
  TrainingService ..> IStepCatalog
  PlanCheck ..> UnlockParser : the offer's parser
  HeaderStepCatalog ..|> IStepCatalog
  IInstructorService ..> PlanPage
  PlanPage --> PlanProblem
```

*What the class diagram shows that prose hid:* nothing new owns a plan — the store keeps it, the service is the only writer, and the CHECK is one pure function used
by the list, the editor and Publish alike; the content list is the station's own catalogue, not a second index.

```mermaid
sequenceDiagram
  participant W as web app (Admin)
  participant S as TrainingService
  participant C as PlanCheck
  participant St as ITrainingStore
  participant T as a station (trainee)
  W->>S: SaveDraftAsync(draft, expectedDraftVersion)
  S->>St: PutDraft (plans/drafts/id.json, versioned)
  S->>C: Check(draft, catalogue, areas, attempts per step)
  S-->>W: PlanPage (Problems: errors + warnings)
  W->>S: PublishPlanAsync(id, expectedVersion)
  S->>C: Check(draft) — any error ⇒ refused InvalidInput, nothing written
  S->>St: PutPlan(draft with Version = v+1, expected v)
  S->>St: DeleteDraft · AppendEvent {kind: planPublish, by: instructor:login, trainee: -, payload {plan, version}}
  S-->>W: PlanPage (v+1, no draft)
  T->>S: GetOffer — re-evaluated against v+1 (R-2)
  T->>S: StartAttempt(step stamped v) ⇒ ScenarioChanged "choose again" (existing)
```

*What the sequence shows:* publishing needs no migration — the station's next read IS the migration (R-2), and the one race (a list shown before the publish) already has
its answer at `TrainingService.cs:347`.

```mermaid
graph TD
  REPO[repo training/plans/*.json] -->|seed: copy ONLY if absent| NAS[NAS plans/id.json — published, the app owns it]
  REPO -->|seed: ALWAYS replace when different| INST[NAS plans/installed/id.json — the release's copy]
  DR[NAS plans/drafts/id.json] -->|Publish| NAS
  INST -->|Take installed ⇒ becomes the DRAFT| DR
  NAS --> OFF[station offer · recommender · web app]
  DR -.never read by.-> OFF
  INST -.never read by.-> OFF
```

*What the module diagram shows:* the three folders and who reads each — only the published file reaches a trainee (`Plans()` reads the top directory only); a
release's new plan content arrives as a reviewable "newer installed" draft, never silently over an edit.

📄 Mockup (the acceptance spec, R-4138): [`mockups/training-web-plans.svg`](mockups/training-web-plans.svg) — generated by `scripts/gen-training-plans-mockup.py`;
W5 list · W6 editor · W7 picker · W8 assignment and the Scenarios pickers · W9 a trainee's plan progress and release-a-step · W10 Audit.

| # | decision | why |
|---|---|---|
| PE-1 | ⭐⭐⭐ **the web app's Plans page** (W5 list, W6 editor, W7 picker) — the drawer item is enabled | 🔒 lean 1 accepted; instructors already work there |
| PE-2 | ⭐⭐ **`IInstructorService` gains the plan calls** (class diagram), implemented by `TrainingService` (a new `TrainingService.Plans.cs` partial), the embedded face, the HTTP host + client, and the fake; routes `GET /api/v1/plans` · `GET/POST /api/v1/plans/{id}` · `PUT /api/v1/plans/{id}/draft` · `DELETE …/draft` · `POST …/publish` · `POST …/retire` · `POST …/take-installed` · `GET /api/v1/content` | one contract, four faces (IA-1) |
| PE-3 | ⭐⭐⭐ **edits go to a DRAFT** `plans/drafts/<id>.json` (versioned put, so two Admins cannot overwrite each other: `StaleWrite`); **Publish** = check ⇒ `PutPlan(draft, Version = v + 1)` ⇒ delete the draft ⇒ one `planPublish` audit event; **Discard** deletes the draft; **Create** writes an empty draft only (a plan with no published version is listed as *draft* and offered to nobody) | 🔒 lean 3; trainees never see a half edit |
| PE-4 | ⭐⭐⭐ **ONE check, `PlanCheck.Check`** (pure, `Hrot.Training/Rules`). ERRORS: ids empty / unsafe / duplicated (plan, part, step); a step with neither or both of scenario and run; a scenario, course or host path not in `IStepCatalog.Content()` (built by `HeaderStepCatalog` from `Resolve` / `EpisodeEvaluation`, so a header it cannot read is absent, with its refusal kept as the entry's problem); an unlock `UnlockParser` refuses; a clause naming a step or part not in the plan (`stepPassed`, `skillsOf`, `partComplete`); `levelHeld` / `skills` naming an area or skill `areas.json` lacks; recommend values outside their sets. WARNINGS: a removed step or a changed step id that has attempts (*"drops N attempts of M trainees from their progress"*); an episode step whose course names no evaluation library (no skills ⇒ `skillsOf` never opens). Run on every `GetPlan` / `ListPlans` (published + draft) and in Publish (errors refuse) | 🔒 lean 7; a seeded or hand-placed bad file is visible before a trainee hits it |
| PE-5 | ⭐⭐ **`IStepCatalog.Content()`** lists the training content: every scenario whose header carries a `training` block (path, title, area, level, kind, skills, what, judge) and every course macro with a `MemberEvaluation` (path, title, skills, and the host = the one scenario whose header names the course, when exactly one does); `HeaderStepCatalog` builds it once and caches by the folders' write times; `InMemoryStepCatalog` answers from its table; `CompositeStepCatalog` unions its parts by path, first wins (as `Step` / `Scenario` already do) | 🔒 lean 6 — pick, never type; one catalogue |
| PE-6 | ⭐⭐⭐ **the seed: `plans/*.json` copied ONLY when the target is absent; every repo plan ALSO always into `plans/installed/<id>.json`** (replace when different). A published plan whose installed copy differs shows *newer installed*; **Take installed** loads it as the DRAFT (reviewed, then published like any edit) | 🔒 lean 4; ⚠ refined: "only when absent" alone would stop a release's plan updates reaching an existing NAS for good — the installed copy keeps them visible without ever overwriting an edit |
| PE-7 | ⭐⭐ **versions and running trainees**: nothing migrates — progress is re-derived on every read (R-2, G-16); an offer shown before the publish is refused at start with `ScenarioChanged` (existing); attempts keep their `PlanStamp` (plan, version, step) | measured `TrainingService.cs:347` |
| PE-8 | ⭐⭐ **who**: ONLY an `Admin` creates, saves, publishes, discards, retires, takes installed (else the new refusal `NotAllowed`); every signed-in instructor LISTS and READS every plan (definitions, not personal data) and ASSIGNS within his scope (existing `AssignPlanAsync`) | 🔒 lean 2 |
| PE-9 | ⭐⭐ **the unlock rule form**: a combinator (any of / all of / just one) over leaf rule rows — Always · Step passed (step select) · Proficiency (skills of a step, or skills; at least ready / nearly / a number) · Level held (area, level) · Part complete · Released · Met malfunctions; **Edit as JSON** for anything the form cannot show (nesting), checked by the same parser through PE-4 | 🔒 lean 5; covers every seeded plan (measured depth ≤ 1) |
| PE-10 | ⭐⭐ **step ids are the identity across versions**: the id field is read-only once the step has attempts (its attempts and the `stepPassed` clauses of other steps name it) | a renamed step would silently lose its history |
| PE-11 | ⭐ **retire**: `PlanRecord.Retired = true`, published as a version; a retired plan is offered to nobody (the offer skips it), cannot be assigned, and is hidden from W5 unless asked; its trainees keep the assignment (un-retire restores it) and their history | ids stay valid for attempts and events |
| PE-12 | ⭐ **W8**: the trainee page's Plans card (assign / unassign with `AssignPlanAsync`), the New trainee dialog's plan multi-select (`NewTrainee.Plans`, already in the contract), the Scenarios page's plan + step selects (from `ListPlans` / `GetPlan`) | closes the read-only gaps of the earlier answer |
| PE-13 | ⭐ **audit**: `planCreate` · `planPublish` · `planRetire` · `planDiscard` events with `By = instructor:<login>` and `TraineeKey = "-"` (the existing `AppendEvent`), the Audit page's future source | T-57 — every instructor action is an event |
| PE-14 | ⭐⭐ **the instructor sees the trainee's plans as the station does, and releases a STEP** (W9): `TraineePage` gains `PlanOffer[] Plans` — the trainee's own `OffersOf(t, attempts, events, now)` (`TrainingService.cs`, the station's offer), so every step's state and REASON is the evaluator's own; a new `ReleaseStepAsync(s, key, plan, step, reason)` writes a `release` event with `{plan, step, reason}` (reason required, scoped). ⭐ The rules already honour it: `UnlockEvaluator.Names` matches a release that names the step (`UnlockEvaluator.cs:60-65`); ⚠ it matches the step id only — the payload also carries the plan, and `Names` is tightened to check it when present (two plans may share a step id). ~~A release never lifts a rehearsal cool-down~~ ⛔ SUPERSEDED (AS BUILT row 7): a release naming the step opens it at once, cool-down included — RE-5 (§23), built and pinned | 🔒 user `2026-12-12`: *"instructor unlocking levels etc"*; measured: the rules support a step release, the API and the web did not |
| PE-15 | ⭐ **the Audit page** (W10, the drawer item enabled): `ListEventsAsync(s, from, to, kind?, by?)` over the store's events — trainee events within scope, every plan event; read-only | T-57: every instructor action is an event; the page was a disabled placeholder |

**Who builds what** (user, `2026-12-12`: *"shouldnt we give the web app to the ui lane?"* — yes): ⭐ **backend** builds the API half (contracts, store,
`PlanCheck`, `Content()`, the service, the faces, the seed, the HTTP routes and client — PE-2…PE-8, PE-10, PE-11, PE-13…PE-15's calls); ⭐ **ui** builds the PAGES
(W5–W10, PE-1, PE-9, PE-12, the pages of PE-14 / PE-15) against it, through `HANDOFF_Backend_To_Ui_Training_Plans_Pages.md`. The web app is dark (CE-6523); the
mockup is drawn in that palette.

**Done when** (rails + the feature-test scenario, R-4277):
- the contract suite (embedded + HTTP faces): `Plans_List_ShowsVersionTraineesDraftProblems` · `Plans_Draft_IsNotOffered_UntilPublished` · `Plans_Publish_RefusedWithErrors_NothingWritten`
  · `Plans_Publish_NextOfferSeesTheNewStep` (judged through `ITrainingService.GetOfferAsync`) · `Plans_Publish_OldOfferStart_ScenarioChanged` · `Plans_Draft_StaleWrite`
  · `Plans_InstructorReads_AdminWrites_NotAllowed` · `Plans_Retire_NotOffered_NotAssignable` · `Plans_TakeInstalled_BecomesTheDraft` · `ReleaseStep_OpensThatStepOnly_ReasonRequired` (judged through the station's offer) · `TraineePage_PlansAreTheStationsOffer` · `Audit_ListsScopedEvents`;
- pure: `PlanCheck_*` (one per error and warning above, plus `AllSeededPlansPass` over `training/plans/*.json`);
- seed: `Seed_Plans_CopiedOnlyWhenAbsent_InstalledAlways`;
- catalogue: `Content_ListsTrainingScenariosAndCourses` (with the drone course's host);
- bUnit: one class per page (`PlansPage`, `PlanEditor`, `StepPicker`, the trainee Plans card, the Scenarios selects); the W5–W8 frames rendered and compared with the mockup;
- the scenario **`tr-plan-publish`** (`scenarios/tests/`): an Admin publishes a draft adding a step; `expect` rows: the trainee's offer lists the new step after the
  publish and not before; the old version's start is refused `ScenarioChanged`; the publish event is in the store. ⚠ If `checks.json` has no instructor do-action,
  the grammar is extended (a `trainingInstructor` do-row over the same embedded face), never judged from a log.

⭐ **§50 AS BUILT — S1 + S2 (`2026-12-12`, backend, CE-3567; the service, the store, the check, the content list, the seed and BOTH wire faces; the web pages follow in S3).**
Built as drawn (the class, sequence and module diagrams hold); the deviations and measured facts, the table above superseded where it differs:

| # | deviation / fact | why |
|---|---|---|
| 1 | **S1 and S2 landed in ONE commit** | the abstract contract suite runs on the embedded AND the HTTP face, so S1's rails cannot be green without S2's routes |
| 2 | `PlanPage.Problems` = the check of the DRAFT when there is one, else of the published plan; `PlanPage` also carries `InstalledDiffers` and `DraftUtc`; `PlanSummary` also carries `Warnings` and `DraftUtc`; `TraineePage` carries `Plans` (`TraineePlan[]`, not `PlanOffer[]` — the service's `PlanOffer` is private) and `Assigned` (every assigned plan id, retired ones too, so a retired assignment can still be removed) | the editor needs the draft's findings and the grid needs the counts |
| 3 | the DRAFT record's `Version` is the DRAFT file's own concurrency version (`PutDraft` expects it; 0 = none yet); `PublishPlanAsync(expectedVersion)` expects the PUBLISHED version (0 = none) and writes `Version = published + 1` (`PutPlan`'s own rule) | two Admins on one draft ⇒ `StaleWrite`; a stale publish ⇒ `StaleWrite` |
| 4 | `ContentEntry` gained `Problem`: a header the catalogue cannot read is LISTED with its refusal (not absent), so the check can say *"cannot be read: <file>: training.area is required"* instead of the misleading *"not found"* | PE-4's own wording asks for the refusal to be kept |
| 5 | `ContentEntry.Host` = the one scenario whose header TEXT (description) contains the course path; ⚠ **measured: the seeded drone hosts do not name their course, so `Host` is null for them** (a plan names its host itself; `PlanCheck` demands a host only when the step names none AND the content names none) | no structural link between a host and a course exists in the content |
| 6 | `PlanCheck.Check(plan, catalogue, areas, attemptsByStep?, published?)`: the removal warning compares the draft with the PUBLISHED plan; plus errors for a run naming both scenario and course, a recommend `MaxSuggestions` / `StaleDays` below 0, a `levelHeld` level the area lacks | PE-4 lists "recommend values outside their sets"; the rest are the same shape |
| 7 | ⛔⛔ **PE-14's *"a release never lifts a rehearsal cool-down"* is WRONG against the built rules** and was NOT built: RE-5 (§23) says *"a `release` event naming the step opens it at once"* and `RulesRails` (`RehearsalGate`, release rows) pins it. `ReleaseStepAsync` therefore lifts a step's cool-down exactly as RE-5 says; W9's *"a release does not lift a cool-down"* PROPOSAL line is superseded. ⚠ If the user wants the other rule it is a one-line change in `RehearsalGate.State` (and that rail) — a ruling, not a build detail | measured: `RehearsalGate.cs` `released` row |
| 8 | the release naming a plan is honoured by BOTH `UnlockEvaluator.Names` and `RehearsalGate` (a payload without `plan` — every older event — still matches by step id) | two plans may share a step id |
| 9 | `ReleaseStepAsync` also refuses a plan that is not assigned to the trainee (`InvalidInput`) and a step the plan lacks (`UnknownStep`) | a release for nothing is a typo |
| 9b | ⭐ **CE-6653 (ui, `2026-12-26`)**: it also refuses a release that would not open the step — the step's rule names no `released` clause and no cool-down is lifted — with the rule's own reason, writing no event. ⛔ SUPERSEDES the silent no-op (the dialog said *Opens now*) | a release only opens what the rule lets it open (§4.2) |
| 10 | `ListEventsAsync` is newest-first; `by` accepts the login or the stored `instructor:<login>`; the store gained `AllEvents()`, `Draft` / `Drafts` / `PutDraft` / `DeleteDraft` / `DraftSavedUtc` / `Installed`; plan events are filed under trainee key `-` (the existing `AppendEvent` accepts it) | PE-13 / PE-15 |
| 11 | Retire / un-retire publishes a version (`Retired` flag on the published plan); Publish keeps the published plan's `Retired` (a draft cannot change it); CreateTrainee also refuses a retired plan | PE-11 |
| 12 | the seed copies only the TOP-level `plans/*.json` (a verify run's source is the NAS: its `drafts/` and `installed/` are not carried) | a verify run must not inherit a draft |
| 13 | `TrainingHostForwarder` (`Hrot.Training.Http/TrainingHttpComposition.cs`) forwards the eleven new calls — ⚠ it was missing from the INVENTORY (a 12th implementer of `IInstructorService`; the build named it) | every host serves through it |
| 14 | 🔴 **a latent defect found by the seeded-plans rail and fixed**: `HeaderStepCatalog.Cached` keyed its cache by FILE only, yet one file is read two ways (a course macro is also another course's evaluation library) ⇒ `InvalidCastException`. The key now includes the result type | enumerating every course (`Content()`) is what first read both |
| 15 | `FakeTrainingService` keeps its plans half in memory over an `InMemoryStepCatalog` (`Catalogue`), with no installed folder (`TakeInstalled` ⇒ `NotFound`); `DemoInstructorService` carries the mockup's W5–W10 figures and a second login `horakova` / `dev` (Admin) | the web rails render against it |

**Rails (S1+S2):** contract (embedded + HTTP) `Plans_List_ShowsVersionTraineesDraftProblems` · `Plans_Draft_IsNotOffered_UntilPublished` · `Plans_Publish_NextOfferSeesTheNewStep` · `Plans_Publish_RefusedWithErrors_NothingWritten` · `Plans_Publish_OldOfferStart_ScenarioChanged` · `Plans_Draft_StaleWrite` · `Plans_InstructorReads_AdminWrites_NotAllowed` · `Plans_Retire_NotOffered_NotAssignable` · `Plans_TakeInstalled_BecomesTheDraft` · `ReleaseStep_OpensThatStepOnly_ReasonRequired` · `TraineePage_PlansAreTheStationsOffer` · `Plans_Draft_WarnsAboutARemovedStepWithAttempts` · `Audit_ListsScopedEvents` (`ServiceRails.cs`); pure `PlanCheckRails` (one per error and warning, `PlanCheck_WorksThroughAComposite`, `PlanCheck_AllSeededPlansPass` — **all 11 seeded plans pass**); `Seed_Plans_CopiedOnlyWhenAbsent_InstalledAlways`; `Content_ListsTrainingScenariosAndCourses`; `Store_Draft_VersionedBesideThePlan_InstalledReadOnly`; `UnlockGrammar_Released_NamesThePlanWhenItCarriesOne`. Red-proofs (each a compiling mutation, restored and touched): the stepPassed row of `PlanCheck` ⇒ `PlanCheck_Unlock_NamesAStepOrPartTheMissing`; the Publish error check ⇒ `Plans_Publish_RefusedWithErrors_NothingWritten` (×2 faces); the `Retired` skip in `OffersOf` ⇒ `Plans_Retire_…` (×2); the Admin check ⇒ `Plans_InstructorReads_…` (×2); `ReleaseStep` without its event ⇒ `ReleaseStep_…` (×2); `Names` ignoring the plan ⇒ `UnlockGrammar_Released_NamesThePlan…`; Publish not writing the plan ⇒ `Plans_Publish_NextOfferSeesTheNewStep` (×2); `Plans()` reading sub-folders ⇒ the store rail; `Content()` cached forever ⇒ the content rail; the seed overwriting a published plan ⇒ the seed rail.

⭐ **§50 AS BUILT — scope (`2026-12-12`, user via the coordinator):** the WEB PAGES (W5–W10: Plans list, editor, step picker, trainee Plans card + plan progress + release-a-step, New-trainee plan pick, Scenarios selects, Audit) are the **ui lane's**; backend built only the API (S1 + S2 above, commit `f82751fda1`). The pages' draft (unbuilt against the dark theme, never committed) is offered to ui as `UnlockModel` / `PlanEditModel` (the form's model over the one `PlanRecord`), `RuleEditor`, `StepPickerDialog`, `PlansIndex`, `PlanEditor`, `AuditPage`. No web project file changed in this build.

⭐ **§50 AS BUILT — the feature scenario `tr-plan-publish` and its grammar (`2026-12-12`, backend; cross-lane: the editor's checks grammar).** `scenarios/tests/tr-plan-publish/` (catalogue row: `DESIGN_Training_Feature_Scenarios.md` §4.1). The checks grammar gained the training do-row `instructor: {as, call: saveDraft | publish | discard | retire | releaseStep, plan, draft?, on?, trainee?, step?, reason?}` (a named row; `ScenarioChecks.InstructorActionOf`, executed by `ScenarioVerification.ApplyInstructor`): it logs in as the dev-seed instructor (the seed PIN) and makes the ONE call through the run host's embedded service — the instance the HTTP face forwards to; `publish` expects the current published version, `saveDraft` the current draft version; a refusal is a value, not a problem of the row. New training cue paths: `instructor(<row>).result` (`ok` or the camelCase refusal code), `plan(<id>).version` (published, 0 = none), `plan(<id>).errors` (the plan check's error count on the draft-or-published plan, as `PlanSummary`). "Absent" needs no new op: a null reads `== null`. Measured: the station flow's `Choose(stepId)` stamps the plan version at choose time and `Start` sends that stamp, so the stale-start row (`flow(1).refusal.code == "scenarioChanged"`) is real, not faked.

⭐ **CE-6654 (ui, `2026-12-26`, tutorial T39)** — the `instructor` do-row also takes `create` (with `name`) and `assign` (with `trainee`, `on`), the web app's New plan and a trainee's Plans card: `tut-39-training-plan-operations` replays the pages' calls, so a new plan no longer has to pre-exist in the seed.

⭐ **§50 AS BUILT — ui, the web pages (`2026-12-12`, CE-6527; `Hrot/Subsystems/Training/Hrot.Training.Web`, dark theme CE-6523 untouched).** Built as the mockup draws it, from the backend's unverified drafts (adapted, dark-styled, compiled, railed). One bUnit class per page, against `DemoInstructorService` (Admin `horakova` / `dev`):

| page (mockup) | component file | rail class | deviation from the mockup (and why) |
|---|---|---|---|
| drawer — Plans, Audit enabled (PE-1, PE-15) | `Shared/MainLayout.razor` | `LayoutRails` (the disabled-items row now asserts none) | — |
| W5 Plans list | `Pages/PlansIndex.razor` · `Shared/NewPlanDialog.razor` | `PlansIndexRails` (+ `DialogRails.NewPlan_…`) | New plan is a dialog (the mockup's own PROPOSAL); no pager (a plan list is short) |
| W6 plan editor | `Pages/PlanEditor.razor` · `Shared/RuleEditor.razor` · `Shared/PlanEditModel.cs` · `Shared/UnlockModel.cs` | `PlanEditorRails` | a Name field sits in Settings (the mockup shows the name only as the title); Save draft is disabled until something changed; **Retire is disabled while a draft exists** (the mockup greys it); the tree's move up / down / remove handles show on hover or selection and the drag grip is a glyph only (no drag and drop yet); the rule rows are editable inline (the mockup draws them collapsed); a step whose path is not in the content list shows the path with a red *not in the content* card |
| W7 step picker | `Shared/StepPickerDialog.razor` | `StepPickerRails` | the area filter starts at *any* |
| W8 Plans card · New trainee · Scenarios pickers | `Pages/TraineeDetail.razor` · `Shared/NewTraineeDialog.razor` · `Pages/ScenariosIndex.razor` | `TraineePageRails` · `DialogRails` · `ScenarioPageRails` | the Step select lists step ids (the contract has no step title on `GetPlan`) |
| W9 Plans tab · Release step / level | `Pages/TraineeDetail.razor` (tabs Overview · Plans · Attempts) · `Shared/ReleaseStepDialog.razor` | `TraineePageRails` · `DialogRails` | the level link is derived (*Level N held: no — Release level N*, N = the lowest shut level above the held one) and opens the existing Release-a-level dialog; a locked step is amber only when the evaluator says *gated* |
| W10 Audit | `Pages/AuditPage.razor` | `AuditPageRails` | *By* shows the login (the event carries no display name); the date range defaults to the last 30 days |
| shared | `Shared/PlainSelect.razor` (a native `<select>` — MudBlazor 7.15 has no native select) · `wwwroot/css/app.css` | — | the mockup's underline selects are drawn with it |

⚠ Cross-lane touches (backend files, minimal): `Hrot.Training/Testing/DemoInstructorService.cs` — `TraineePage.Assigned` carries the mockup's two plans and `AssignPlanAsync` records its call (the W8 rails need both). `InstructorPage.Done(Result<bool>)` was added beside `Take`. Facts for the next reader: the fidelity side-by-sides were produced by rendering each page with bUnit inside `MainLayout` (the theme provider emits the palette), wrapping `cut.Markup` in HTML with MudBlazor's own CSS and `app.css`, and screenshotting with Playwright — no server; ⚠ bUnit leaves the drawer closed (no breakpoint JS), so the harness flips its open classes. The demo's draft steps (N-1…N-5) name paths the demo content list does not hold, so W6 shows them as *not in the content* where the mockup shows resolved titles.

## 51. CE-6647 — a training course is SET UP IN THE EDITOR: the Scenario tab's *Training course* section *(ui, `2026-12-26`; found walking tutorial T38 (CE-13208); mockup [`mockups/training-course-editor.svg`](mockups/training-course-editor.svg); build-state: BUILT — see §51.4)*

**The gap** (measured, editor UI only): a scenario becomes a course by `header.training` (§27) naming a deploy role, a spawn point `@Key` and an evaluation `@Key`. ⛔ No editor surface wrote the block, no
surface wrote an entity's `RefKey`, and a Deploy Role's person was a bare TKB number in the raw *Components* tab. A course could only be hand-written JSON.

**INVENTORY** (grep + `search_graph`, `ui` 2026-12-26): `ScenarioHeader.Training` (opaque `JsonObject`, carried and round-tripped — HB-1) · `ScenarioDescription.HeaderOf / Stamp / HeaderJsonOf`
(the resident header) · `ScenarioSaveCore.HeaderOf` (⛔ did NOT copy `Training` — a save dropped the block) · `HeaderParamsSchemaSource` (the header writer with the ONE `EditHistory`) ·
`ParametersDrawer` (the collapsing header under the Scenario tab, `ScenarioFooter`) · `TrainingBlocks.ParseScenario` (the ONE reader) · `StochasticUnitFill.IsPerson` · `RefKey` (read by
`TrainingFlow.TryFindSpawn`; no editor writer) · `DeployRole` (born by `GameplayBirth`, Person 0; no form).

```mermaid
classDiagram
  direction LR
  class TrainingCourseSection { <<NEW, Hrot.Editor>> Draw(): the collapsing header under the Scenario tab }
  class TrainingCourseAuthoring { <<NEW, Hrot.Editor, no ImGui>> Read() Course · SetOn() · SetField() · PickRole() · SetRoleName() · SetPerson() · PickStart() · PickEvaluation() · Problem() }
  class ScenarioDescription { <<existing>> HeaderOf · Stamp : header.Training }
  class EditHistory { <<existing, ONE undo>> Do(label, apply, undo) }
  class TrainingBlocks { <<existing>> ParseScenario : the refusal line }
  class DeployRole { <<existing component>> Name · PersonTkbType }
  class RefKey { <<existing component>> Value : written when an entity is first picked }
  class ScenarioSaveCore { <<existing, FIXED>> HeaderOf now copies Training }
  TrainingCourseSection --> TrainingCourseAuthoring
  TrainingCourseAuthoring --> ScenarioDescription
  TrainingCourseAuthoring --> EditHistory
  TrainingCourseAuthoring ..> TrainingBlocks
  TrainingCourseAuthoring --> DeployRole
  TrainingCourseAuthoring --> RefKey
```

*What the picture shows: one new model and one new drawer; the block, the undo, the reader and the save are the existing ones.*

```mermaid
sequenceDiagram
  participant U as author
  participant S as TrainingCourseSection
  participant A as TrainingCourseAuthoring
  participant W as editor world
  U->>S: tick Training course
  S->>A: SetOn(true)
  A->>W: Stamp(header + training block) — one undo step
  U->>S: Starts at ▸ Firing point
  S->>A: PickStart(entity)
  A->>W: RefKey "FiringPoint" on the area (if none) + training.start "@FiringPoint" — one undo step
  U->>S: File ▸ Save
  Note over W: ScenarioSaveCore.HeaderOf copies Training ⇒ the file carries the block
```

```mermaid
graph TD
  ES[EditorSubsystem.RegisterWindows] -->|constructs, passes the world + EditHistory + TKB db| S[TrainingCourseSection]
  SF[EntityDetailsBundle.ScenarioFooter] -->|every frame the Scenario tab draws| S
  SF --> P[ParametersDrawer]
  CGF[CGF / player hosts] -.never compose it — authoring is the editor's.-> S
```

*What the picture shows: the section exists only in the editor, under the one Scenario tab, above Parameters.*

| # | decision |
|---|---|
| CE-6647-1 | the section writes the block with the §27 field names; `debrief` stays as loaded (null on a new course) |
| CE-6647-2 | picking a start / evaluation gives the entity a `RefKey` from its name (letters and digits, ≤ 31 bytes, suffixed until unique) — only when it has none; an authored key is never renamed |
| CE-6647-3 | *Starts at* offers the spawn areas; *Scored by* offers the `MemberEvaluation` rules; *Role* offers the Deploy Roles, with its name and person edited in place |
| CE-6647-5 | every write goes through the host's writer (`WriteScenarioWorld`: a sim-thread job in the threaded editor — the UI's world is a copy the next tick overwrites, CE-6649); ticking the course and taking the only start / evaluation is ONE step |
| CE-6647-4 | the status line is `TrainingBlocks.ParseScenario` plus the three lookups the station flow makes — never a second validator of the block |

| CE-6647-6 | ⭐ CE-6661 (T46) — the role's extra kits (`DeployRole` Kit1…3) are rows under *Person*: a name and a person, `+ Add kit` up to three (`(remove the kit)` empties one); one undo step each. Rails `TheTrainingCourseSectionTests.CE13216_…` (mockup updated) |

### 51.4 AS BUILT
Filled by the batch: see `TheTrainingCourseSectionTests` (Hrot.Editor.Tests). ⚠ Not built here: the evaluation's `args` (e.g. `faceA` for the two-face basic check) stay JSON-only — the generic
library `macros/evaluation/marksmanship` needs none.
