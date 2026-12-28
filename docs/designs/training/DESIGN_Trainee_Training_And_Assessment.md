<!--STATUS
state: LIVE
build-state: DESIGN — initial ideas recorded, OPEN for discussion (user, `2026-11-28`: "lets pls start writing a design document by recording the initial ideas and then we will be thinking about the whole concept and discussing improvements")
updated: 2026-11-29 (the files / formulas / API / drivability drafted in DESIGN_Training_Data_And_Rules.md) · 2026-11-29 (§26 the FIRST training type for management is CHECKPOINT NAVIGATION — existing objectives, the generic debrief, scripted trainees; marksmanship its own effort) · 2026-11-29 (§25 mockups W1–W4: the instructor web app) · 2026-11-29 (round 10 — the web app on Blazor WebAssembly standalone, served by the one HttpListener host, MudBlazor, shared Contracts; §24) · 2026-11-28 (round 9 — the independent review folded in: §23 WINS over every earlier section (one attempt writer, rehearsal cool-down + re-training, ProgressEvents, instructors in the web app, the training seed, credentials apart, versioning, formulas, the spool, UTC, groups, DAR, the HUD on hud.own-evaluation, one HTTP stack, personal data, slices with proofs)) · 2026-11-28 (round 8 — a debrief CONTROLLER per training type (T-50–T-52), Q-34 / Q-35 approved; §22) · 2026-11-28 (round 7 — the debrief lives in Live · ended and its replay is DAR, the station flow owns the ended phase, the frame is built on TraineeDebrief; MARKSMANSHIP moved to DESIGN_Marksmanship_Training.md (§17, §20.3–§20.4, T9–T10); §21) · 2026-11-28 (round 6 — a 15-point trace in int16 mm face-relative, the recording link optional and no rebuild from it, lanes as own clusters first and a shared world later, several trainees per station, no idle log-out, mockups T9–T10; §20.6–§20.7) · 2026-11-28 (round 5 — the station flow (TrainingFlowSystem, one flow per station, Run ▸ Self-training in the editor, a lane in a cluster), the debrief body per training type, AimedShot entities with the aim trace, aggregates-only to the service, the replay gizmo; §20) · 2026-11-28 (round 4 — the self-training mockups T1–T8, an icon on every indicator, the debrief after every run, one flat range scene; §19) · 2026-11-28 (round 3 — slice 1 is MARKSMANSHIP: the rifle device (devices §3.13g), scoring faces generalising the archery target, target types and mechanisms, the level ladder and the courses M-1–M-11, the HUD bars, validity infinite; §17–§18) · 2026-11-28 (round 2 — the user's answers: invented skill indicators, devices as the measurement channels (sensors, fake devices), training and rehearsal as separate scenarios, the training service as a standalone C# module with an HTTP API and a web app, reached by nodes through one in-process interface that hides embedded vs remote; §12–§16) · 2026-11-28 (round 1 — the user's answers: the run's end, a hashed PIN, indicators and weighted aggregation in the scenario, plan unlock rules, repetition without accumulation, HUD indicators, decay, skills by what he operates, stats and trends; §8–§11) · 2026-11-28 (first draft — the user's ideas, the inventory, the proven approach, a first model, the questions)
current-answer: ⭐ §19a the station screens AS TO BE BUILT (CE-4754) + §19a.3 the RACK PICK at log-in + §19a.4 self-training STAYS IN THE EDITOR, a demonstrator (R-1059) + §19a.5 START SELF-TRAINING from the idle Start surface (READY-TO-BUILD) + §19a.6 SELF-TRAINING ON THE CGF BRAIN NODE, one composition + one station bundle (BUILT, R-4310; the composition side as-built: Subsystem Composition §4.1ah) · ⭐ §26 the first training type (T-108–T-112) · ⭐ §24 the web app (T-92–T-95) · ⭐ §23 the review folded in (T-55–T-73 — WINS where earlier text disagrees; §23.1 the model, §23.2 THE state machine, §23.4 slices) · §22 round 8 (T-50–T-52: a debrief controller per type) · §21 round 7 (T-46–T-49: the debrief in Live · ended, DAR, the ended phase's owner, the split) · §20 round 5 + round 6 (§20.6 lanes / stations / trainees, §20.7 mockups T9–T10) (T-26–T-38: the station flow, the debrief per type, the per-shot record, the replay gizmo) · §19 the self-training sequence + mockups (T-23–T-25) · §17 slice 1 marksmanship (T-18–T-22, the ladder, the courses, the HUD bars, the slices) · §18 round-4 questions · §12 round 2 (decisions T-10–T-17) · §13 more indicators · §14 devices as measurement channels (diagrams) · §15 the training service (diagrams) · §16 round-3 questions · §8 round 1 (decisions T-1–T-9) · §9 the indicator catalogue · §10 stats and trends · §11 round-2 questions · §0 the user's ideas · §1 what exists · §2 the proven approach · §3 the model (diagrams) · §4 the storage API · §5 the trainee station flow · §6 skill and recommendation rules (first cut) · §7 the questions with leans
stale-below: nothing
known-rot: ⛔ SUPERSEDED by R-3125 (data-and-rules §50, `2026-12-12`) — Q-2's "JSON on the NAS by hand first; an instructor's plan editor in HROT later" and T-58's "Plans stay JSON files authored in git": plans are edited in the web app's Plans page · ⛔ SUPERSEDED by §19a.4 (R-1059) — §19a's `PlayerGatewayStation <<LATER — the Player's gateway seat>>`: self-training stays in the editor; no Player station (the gateway is the DPS / Unreal path) · ⛔ SUPERSEDED by §24 — §15's server-rendered HTML web app (T-92: Blazor WebAssembly) · ⛔ SUPERSEDED by §23 — T-14 + the §5 and §15 sequences (one writer: the station flow, T-55) · §6 "retakes not restricted" for rehearsals + Q-6 (T-56) · "the attempt is the one fact" (T-57) · Q-23's in-memory outbox (T-64) · T-7's event and §17.4's hud.indicators (T-68, extend hud.own-evaluation) · the state diagrams of §5, §19, §20.1, §21 (T-69: §23.2) · Q-21's Kestrel lean (T-71) · PlanStep.Area / Level and Indicator.Skill area as sources (T-61) · Q-15/Q-16/Q-17 (T-73) · T-30's "body in a shared frame" and T-48's "frame on TraineeDebrief" are SUPERSEDED by T-50 (a controller per type, shared widgets) · §3's first cut put Training / Rehearsal on the PlanStep — round 2 (T-11) moved it to the scenario (§3 is updated); §4's last rule ("one service") is detailed by §15; §11 Q-18 / Q-19 are answered by T-11 / T-13
known-conflict: none
related-designs:
  - DESIGN_Fire_Control_Training.md — adds the FIRE-CONTROL skill area (vehicle and window targets operated from a fire-control device)
  - ../malfunctions/DESIGN_Malfunctions.md — OWNS the MalfunctionReaction measure and the shared MalfunctionCards debrief part
  - DESIGN_Drone_Operator_Training.md — OWNS the drone skill areas (multirotor, fixed-wing), their levels, measures and the in-scenario malfunctions
  - ../../DESIGN_Subsystem_Composition_Unification.md — OWNS host composition (the node bootstrap §2, the UI bundles §2.1 / §3.2 / §3.3, HostDescription §4.1ag); §19a.6 adds the training composition + the station bundle there (CE-4815)
  - PLAN_Training_Build.md — breaks the slices TR-S2a…TR-S5 and the sibling designs into 9 stages and tracked items CE-4716…CE-4755
  - DESIGN_Training_Feature_Scenarios.md — the FEATURE-TEST catalogue: the scenarios and expect rows that prove this design's features work (R-4277)
  - DESIGN_Training_Stations_And_Equipment.md — OWNS the CHECK-IN (trainee + replicas at a station, from an outside system or the T1 screen), the station and replica registries, and how the trainee is outfitted at spawn
  - DESIGN_Training_Data_And_Rules.md — OWNS the concrete FILES, formulas, API shape and machine drivability of these decisions (the pre-implementation draft, with its gaps G-1–G-16)
  - ../../EXPLAINER_Scenario_Evaluation_And_Direction.md — OWNS what a scenario scores (objectives, measures, composites, pass marks, MemberEvaluation, ExerciseResult — §6, §8); THIS design consumes their results per trainee
  - ../../DESIGN_Scenario_Rules.md — OWNS the rules engine that computes the scores (§00.8, §00.11)
  - ../../DESIGN_Player_HUD_And_Debrief.md — OWNS the Player's briefing screen (§10) and the trainee debrief; the self-training flow reuses both
  - ../../DESIGN_Content_Layout.md — OWNS the NAS tree (the shared drive) — the training data gets its folder there, behind the API
  - ../../DESIGN_Scenario_Regression.md — OWNS checks.json (machine-judged expect rows) — a different purpose (engine regression), named so the two are not confused
  - DESIGN_Marksmanship_Training.md — OWNS the MARKSMANSHIP type: targets, scoring faces, courses, AimedShot, its debrief body and gizmo (moved out of §17 / §20.3–§20.4)
  - ../../DESIGN_Replay_Time_Axis_And_Review.md — OWNS During Action Review, the replay every debrief uses (T-46)
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the devices: §3.13g the RIFLE DEVICE (SD-S7) slice 1 aims with; §3.13e the input path the sensors use (§14)
  - ../mgmt-1/DESIGN.md — OWNS episodes (ManageEpisode: a micro-scenario started / stopped / evaluated inside a running world) the shared-world lane mode (§20.6 T-39 b) would use
  - ../../DESIGN_Player_Join.md — OWNS the Player's deploy flow (DeployFlowSystem / IDeployFlow) and gameplay as packs; §20 adds the training flow beside it (one station flow per station)
  - ../../UX/DESIGN_Seats_And_Hats.md — OWNS seats and hats (Author / Instructor / Trainee); the self-training station is a trainee seat
-->

# DESIGN — trainee training, assessment and self-training *(initial ideas — open for discussion)*

## 0. The user's ideas *(🔒 `2026-11-28`, verbatim)*

> *"a system for evaluating trainee performance, recording their results to persistent storage (hidden behind API with some primitive folder/json file base
> implementation on shared drive), maintaining a training plans (a sequence of training scenarios, each scenario with defined success conditions), maintaining
> the progress of the trainees in the plan (what scenario he was training recently), evaluating his skill level in certain area based on the results achieved
> in scenarios focused to desired skill, automatic suggesting of what scenarios he might be training next to reach desired skill level, also UI for the
> trainee station allowing for trainee-operated self-training"*
>
> * trainee logs in · he picks the skill area to train / rehearse · he is offered the scenarios he can exercise · he picks one · the automatic briefing screen
>   shows (based on scenario description and thumbnail, maybe other attributes) · then scenario starts and it runs until … *(⚠ the sentence ends here — Q-10)*
>
> *"scenario contains the scoring criteria producing various performance indicators · there are training scenarios and rehearsal scenarios · training
> scenarios hone the skills, rehearsal scenarios if passed unlock next scenarios · higher skill level unlocks more training scenarios (focused on next skills,
> requiring the previous skills) · rehearsal scenarios check if the trainee is skilled enough for given level · trainee progress is remembered, next time he
> logs in under same military id the system knows what to offer based on his remembered skill level · training plans to be stored in json on shared drive ·
> trainee database to be stored in json on shared drive · all data access needs to go via API (never directly to file system operations) so later we can
> switch to some database storage · trainee is identified via military id number, but carries personal infos like first middle and last name, and military
> unit he belongs to"*

## 1. What exists — measured `2026-11-28`

**INVENTORY:** `scripts/cbm.sh search_graph name_pattern=.*(Score|Scoring|Objective|Debrief|Briefing|Trainee|Assessment|Skill|Grade|Evaluation|Performance|Kpi|Indicator).*`
`label=Class` (the objective / measure family, `Briefing` / `BriefingContent`, `DebriefInputs` / `DebriefMan`, `PerformanceMetrics` — no trainee, skill or plan
class) · `search_graph .*(Login|Account|MilitaryId|TraineeId|Identity|UserProfile|Roster|Callsign|PlayerName).*` (`PlayerName`, `NodeRoster`, `UnitRoster` —
no trainee identity, no login) · grep `trainee|skill level|training plan` over `docs/` · `docs/DESIGN_Content_Layout.md` (the NAS). Coverage could not be checked.

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a scenario already SCORES: objectives (achieved / failed), measures (a value against a target → a 0..1 score), composites (weighted mean, all-must-pass, points) with a PASS mark — GO / NO-GO is `Score ≥ Pass` | ✅ `ObjectiveStatus` + `ObjectiveLinks`, `ObjectiveRules.PassOf` | ✅ `EXPLAINER_Scenario_Evaluation_And_Direction.md` §6 (SR-19, SR-72 …, E-1…E-5) |
| scores can be PER MAN: `MemberEvaluation` inserts an evaluation macro for each man of a roster; the roll-up follows the command chain | ✅ `MemberEvaluationBehavior` | ✅ same §6.1 / §6.3 |
| the exercise ends with a result per side `{Outcome, Points, Score}` | ✅ `FDP/Toolkits/Fdp.Toolkits/ScenarioRules/ExerciseResult.cs:33` | ✅ §8 |
| a trainee already sees a BRIEFING (the description, who I am, my side's objectives) and a DEBRIEF at the end | ✅ `RunMode.PlayerBriefing`, `RulesBundle.OpenPlayersSummary` | ✅ `DESIGN_Player_HUD_And_Debrief.md` §10 |
| a scenario carries a description (What / Judge) and a picture (`preview.jpg` 320 × 180 beside `scenario.json`), and scenarios sit in category FOLDERS | ✅ the scenario header; `preview.jpg` | ✅ `DESIGN_Add_Entity_Picker.md` §2j; `DESIGN_Content_Layout.md` §6 |
| a SHARED DRIVE exists: the NAS root, read by every node; the repository is its development seed | ✅ `ClusterConfiguration.NasBasePath`, `ContentRoots`, `StorageGatewayModule` | ✅ `DESIGN_Content_Layout.md` §1–§2 |
| every shot, hit, order and objective change is recorded with its time — a score traces to its moment | ✅ the recording, the event timeline | ✅ README *Evidence for every judgement* |
| a trainee IDENTITY, a skill, a training plan, a person's history across exercises | ⛔ none | ⛔ searched, none found — THIS design |

⇒ ⭐ **The engine already answers *"how well did he do in THIS run?"*. What is missing is everything ACROSS runs**: who he is, what plan he follows, what he has
proved, and what he should do next.

## 2. The proven approach — what training-management systems and military doctrine do

| practice | what it is | ⭐ what we take |
|---|---|---|
| **Task – Conditions – Standard** (army training doctrine) | every trained task is written as *what to do*, *under which conditions*, *to what standard*; the evaluation is GO / NO-GO against the standard | a scenario's assessment is written T-C-S: the skill (task), the scenario (conditions), the indicators with pass marks (standard) — the engine's `Pass` already is the standard |
| **Train vs. evaluate** (formative vs. summative assessment) | practice runs are for learning and give feedback; a qualification run (a check ride, a range qualification) decides | the user's TRAINING vs REHEARSAL scenarios exactly |
| **Mastery learning, prerequisites** | a learner advances when he masters a unit; units form a prerequisite graph | skill LEVELS per AREA, unlocked by a passed rehearsal; a level may require levels of other areas |
| **Competency profile (T / P / U)** | per task: Trained · Practiced (needs practice) · Untrained | a skill level PLUS a proficiency estimate from training runs ("ready for the rehearsal?") |
| **Skill decay, refresher** | qualifications expire; skills fade without practice | optional later: a level needs re-proof after N months (Q-7) |
| **xAPI ("Experience API") statements** | a learning record = *actor · verb · object · result · context*, stored in a Learning Record Store behind an API | ⭐ the ATTEMPT record has this shape, so a later export to an LMS / LRS is a mapping, not a rewrite (Q-12) |
| **Repository pattern** | data access through an interface; the storage is an implementation | the user's rule: the API, a JSON-folder implementation now, a database later |

## 3. The model — round 1 *(the user: "first model looks good", + the answers of §8)*

```mermaid
classDiagram
  direction LR
  class Trainee { MilitaryId «the key» · FirstName · MiddleName · LastName · Unit · Active }
  class Credential { MilitaryId · PasswordHash (a salted, slow hash — never the PIN itself) · Salt · Algorithm · FailedAttempts · LockedUntil }
  class SkillArea { Id · Name · Domain (weapon · weapon system · vehicle · device · tactics) · Levels 1..N · Validity (months) }
  class TrainingPlan { Id · Name · Version · Parts }
  class PlanPart { Name · Steps · Unlock UnlockRule }
  class UnlockRule { all of: level ≥ L in area A · step S passed · proficiency ≥ P on area A · part P complete — or the instructor's release }
  class PlanStep { Scenario · Area · Level · Unlock UnlockRule }
  class ScenarioAssessment { «in the SCENARIO» Kind Training or Rehearsal · Indicators · Aggregation (weighted composites) · Pass rule · HUD indicators }
  class Indicator { Id · Name · Unit · Measure (a scenario measure / objective) · Target · Pass · Weight · Skill area · Lower is better }
  class HudIndicator { Indicator · ShownAtStart · instructor may toggle }
  class Attempt { «the ONE recorded fact» Id · MilitaryId · Plan · Step · Scenario + version · Started · Ended · Outcome GO / NO-GO / Aborted · Indicator values · Aggregate score · Recording ref · Station }
  class TraineeProgress { «derived, a cache» per area: Level + ProvenAt + proficiency · per plan: parts unlocked, last step }
  class Stats { «derived» per trainee · per unit · per scenario: series and trends }
  class Recommender { Next(trainee, area) → steps, reasons }
  Trainee -- Credential
  TrainingPlan *-- PlanPart
  PlanPart *-- PlanStep
  PlanPart --> UnlockRule
  PlanStep --> UnlockRule
  PlanStep --> ScenarioAssessment : the scenario's
  ScenarioAssessment *-- Indicator
  ScenarioAssessment *-- HudIndicator
  Indicator --> SkillArea
  Attempt --> Trainee
  Attempt --> PlanStep
  TraineeProgress ..> Attempt : derived from
  Stats ..> Attempt : derived from
  Recommender ..> TraineeProgress
  Recommender ..> TrainingPlan
```

*What the picture shows that prose hid: the ATTEMPT is the one fact the system records — progress and skill levels are DERIVED from attempts (and cached), so
a changed rule can be re-run over the history; and a scenario's indicators are its OWN objectives and measures, named, not a second scoring system.*

| concept | first-cut meaning |
|---|---|
| **Skill area** | a domain of competence: *marksmanship*, *observation and reporting*, *fire control (laser designation)*, *drone operation*, *squad movement* … each with ordered LEVELS |
| **Training scenario** | hones a skill at a level; its result is FEEDBACK (indicators, a proficiency estimate); passing does not unlock — it builds readiness |
| **Rehearsal scenario** | checks a level; GO ⇒ the trainee HOLDS that level in that area, which unlocks the steps that require it |
| **Indicator** | a named number from the scenario's scoring (*hit ratio*, *time to first report*, *range error*, *rounds per hit*, *civilians harmed*) with a pass mark and the skill area it speaks for |
| **Attempt** | one trainee, one scenario run: who, what, when, the indicator values, GO / NO-GO, a link to the recording |
| **Progress** | per area: the level he holds and how ready he is for the next; per plan: where he is |

## 4. The storage API — the user's rule: never the file system directly

```mermaid
classDiagram
  class ITrainingStore { <<interface>> Trainees · Plans · Attempts · Progress }
  class ITraineeRepository { Get(militaryId) · Find(text) · Save(trainee, expectedVersion) }
  class IPlanRepository { List() · Get(id) · Save(plan) }
  class IAttemptRepository { Append(attempt) · ForTrainee(militaryId) · ForScenario(path) }
  class IProgressRepository { Get(militaryId) · Save(progress, expectedVersion) }
  class JsonFolderTrainingStore { <<first implementation>> the NAS folder training/ }
  class DatabaseTrainingStore { <<later>> }
  ITrainingStore *-- ITraineeRepository
  ITrainingStore *-- IPlanRepository
  ITrainingStore *-- IAttemptRepository
  ITrainingStore *-- IProgressRepository
  JsonFolderTrainingStore ..|> ITrainingStore
  DatabaseTrainingStore ..|> ITrainingStore
```

```
<NAS root>/training/
  plans/<plan-id>.json                  training plans (hand-edited first; an editor later)
  areas.json                            the skill areas and their levels
  trainees/<military-id>.json           identity + personal data
  progress/<military-id>.json           derived progress (a cache — rebuildable from attempts)
  attempts/<military-id>/<yyyy-mm-dd>-<attempt-id>.json   one file per attempt — APPEND-ONLY
```

| ⭐ first-cut rule | why |
|---|---|
| one file per attempt, never rewritten | several stations finish runs at once — append-only files cannot collide on a shared drive |
| a trainee / progress file carries a VERSION; a save with a stale version is refused | two stations editing one trainee do not silently overwrite each other |
| progress is a CACHE of the attempts | a lost or corrupt progress file is rebuilt; a changed rule is re-applied to the history |
| the store is reached through ONE service (`TrainingService`), never by a station's own file access | the API boundary the user asked for — swapping the store touches one registration |

## 5. The trainee station — the self-training flow *(first cut)*

```mermaid
sequenceDiagram
  participant T as trainee
  participant S as trainee station (Player)
  participant R as TrainingService (behind the API)
  participant E as the exercise (scenario run)
  T->>S: military id (+ PIN? — Q-1)
  S->>R: GetTrainee · GetProgress
  R-->>S: name, unit, levels per area
  T->>S: picks a skill area
  S->>R: Recommend(trainee, area)
  R-->>S: the steps he may do (training + the rehearsal he is ready for), the recommended one marked, locked ones with why
  T->>S: picks one
  S->>S: BRIEFING — the scenario's description, picture, the indicators he is judged on and their pass marks, the time limit
  S->>E: start the scenario, his seat = the scenario's trainee unit (Q-11)
  E-->>S: the run ends — objectives final, time out, or he gives up (Q-10)
  E-->>R: the indicator values and the outcome (from the scenario's scores)
  R->>R: Append(attempt) · update progress (a GO in a rehearsal raises his level)
  S->>S: DEBRIEF — his indicators against the pass marks, GO / NO-GO, what to work on, the recording link, the next recommendation
```

*What the picture shows that prose hid: the station never computes a score or a level — the exercise scores (existing machinery), the service records and
derives; the station only shows.*

**Screens** *(mockups later, R-4143)*: ① log-in · ② skill area (his level per area) · ③ scenario list (recommended · available · locked with the requirement)
· ④ briefing · ⑤ the run · ⑥ debrief (GO / NO-GO, indicators, next) · ⑦ my progress (history per area).

## 6. Skill level, proficiency, decay and recommendation — round 1

| rule | round 1 |
|---|---|
| **level held** in an area | the highest level whose REHEARSAL he passed (GO); it carries `ProvenAt` |
| **decay** (🔒 user: *"skill decay yes"*) | past the area's `Validity` (months) since `ProvenAt` the level shows **refresh due** — still held (unlocks stay), and the recommender offers that level's rehearsal first; past a second, longer limit (lean 2 × validity) it drops one level |
| **proficiency** per indicator | a RECENCY-WEIGHTED mean of his TRAINING attempts' scores (an exponential moving average over the last attempts, older ones weigh less), × a time factor that fades with days since the last attempt (lean half-life 60 days) — shown *ready · nearly · not yet* |
| ⛔ **repetition does not accumulate** (🔒 user) | proficiency is a MEAN, never a sum or a best-of: ten weak runs do not add up to a strong one, and a single lucky run does not lift it far; the attempt COUNT is shown separately as experience, it scores nothing |
| **unlocking** (🔒 user: *"plan also needs some criteria to unlock next parts"*) | a plan is PARTS of steps; a part — and a single step — opens when its `UnlockRule` holds: levels in areas, given steps passed, proficiency on an area, a previous part complete — or the instructor's release (recorded) |
| **rehearsal offered** | when its part is open and his proficiency says *ready* (or the instructor opens it); retakes are not restricted (🔒 user) — a GO is a GO, a NO-GO only records |
| **recommendation** | in the chosen area: ① a level that is *refresh due* — its rehearsal; ② a rehearsal he is ready for; ③ the training step whose indicators are his weakest; ④ one he has not done; never a locked step; each with a one-line *why* |
| **failed rehearsal** | the debrief names the failed indicators and recommends the training steps that train them |

## 7. Questions — leans for the discussion

| # | question | lean |
|---|---|---|
| ✅ Q-1 | **log-in** — 🔒 user: *"yes with PIN/password (hash stored for it, never in readable form)"* ⇒ T-2: the military id alone, or with a PIN / password? | an id + a short PIN set by the instructor — a shared station must not let anyone record results under another man's id |
| Q-2 | **who writes plans and skill areas** | ⛔ SUPERSEDED by R-3125: plans are created and edited in the web app's Plans page (data-and-rules §50); areas stay seeded JSON |
| ✅ Q-3 | **where the indicators are declared** — 🔒 user: *"indicators in scenario, with calculation rules for aggregated indicators (weight based scoring)"* ⇒ T-3: in the scenario or in the plan? | in the SCENARIO (its own objectives / measures, each tagged with a skill area and marked as an indicator) — the plan only references scenarios; one scenario serves several plans |
| Q-4 | **the level scale** | per area, 3–5 named levels; a requirement can name another area's level (*designation L2 needs observation L1*) |
| ✅ Q-5 | **when is a rehearsal offered** — ⇒ §6, T-4 | when his training proficiency says *ready*; the instructor can open it anyway |
| ✅ Q-6 | **retakes** — 🔒 user: *"repetition should not accumulate the score by sheer repetition, but repetition does not need to be restricted"* ⇒ T-5 | training: any time; rehearsal: after a cool-down or an instructor's release — so it is not passed by repetition |
| ✅ Q-7 | **skill decay** — 🔒 user: *"skill decay yes"* ⇒ §6, T-6 | later: a level carries the date it was proven; past a validity period it shows *refresh due* (not lost) |
| Q-8 | **team scenarios** (several trainees in one run) | one attempt per trainee from his `MemberEvaluation` scores; the team result is context |
| Q-9 | **instructor powers** | see every trainee's history, reset or set a level (with a reason, recorded), release a rehearsal, abort a run |
| ✅ Q-10 | **when does the run end** — 🔒 user: *"follow your lean"* ⇒ T-1 (the sentence was cut off) | when the scenario's result is final (its objectives achieved / failed), at its time limit, or when he gives up — an abort records *Aborted*, never a NO-GO |
| Q-11 | **which unit is he in the scenario** | the scenario names its TRAINEE seat (a playable unit with deploy role *trainee*); the station possesses it at start — no lobby |
| Q-12 | **interoperability** | the attempt record shaped like an xAPI statement so an LMS / LRS export is a mapping |
| Q-13 | **personal data** | names and unit only, on the NAS with its access rights; the military id is the key; a trainee can be deactivated, not deleted (his attempts stay) |
| Q-14 | **evidence** | every attempt links its recording (the existing archive), so a debrief or an instructor can jump to the moment an indicator was earned or lost |

## 8. Round 1 — the user's answers *(🔒 `2026-11-28`)* and the decisions they make

> *"first model looks good · When does the run end: follow your lean · log-in: yes with PIN/password (hash stored for it, never in readable form) · indicators
> in scenario, with calculation rules for aggregated indicators (weight based scoring) · plan also needs some criteria to unlock next parts · retakes:
> repetition should not accumulate the score by sheer repetition, but repetition does not need to be restricted · some indicators might need to be shown to
> the trainee on his HUD during the scenario, but optionally, if enabled (scenario header defines which ones, turnable on/off during exercise via event
> messages from instructor) · skill decay yes · skills are mostly in operating some device (his personal weapon, a weapon system, a vehicle, some kind of
> tactics he needs to master etc.) — like for marksmanship training it is various how well he can hit some targets in the scenario, sometimes with time
> limits, ammo limits, exposure to enemy, hit dispersion limits (on paper target), shoot-noshoot or target recognition scenarios etc. · for weapon system the
> skills related to it (aiming stability, being able to hit targets at several level difficulty, picking correct target etc.) · for vehicle driving (assume
> physical replica of vehicle control or whole cabin) how well he handles the vehicle in various situations · we will need also some stats how well the
> trainee is doing in various skill areas and the trends"*

| # | decision | why |
|---|---|---|
| T-1 | the run ends when the scenario's result is final (its objectives achieved / failed), at its time limit, or when he gives up — giving up records **Aborted**, never a NO-GO, and is not in his proficiency | 🔒 user (Q-10 lean) |
| T-2 | ⭐⭐ **log-in = military id + PIN / password**; the store keeps only a SALTED SLOW HASH (PBKDF2-SHA256 or Argon2id, a random salt per trainee, the algorithm and its cost stored with it so it can be raised) — ⛔ never the PIN, never reversible; a wrong PIN counts, five in a row lock the account for a while; the instructor sets or resets it (the trainee may change it) | 🔒 user; the proven practice for stored secrets |
| T-3 | ⭐⭐ **indicators live in the SCENARIO**: each is one of the scenario's own scored objectives / measures, tagged `indicator` with its skill area, unit, target, pass mark and weight; the AGGREGATE (the attempt's overall score and GO / NO-GO) is the scenario's weighted composites — the existing `WeightedMean` / `AllMustPass` / `Points` (EXPLAINER §6.1), so a required indicator below its pass fails the whole (CE-2378) | 🔒 user (*"weight based scoring"*); one scoring machinery |
| T-4 | ⭐ **plans are PARTS with UNLOCK RULES** (§6, the `UnlockRule` of §3): levels, passed steps, proficiency, a previous part, or the instructor's release | 🔒 user |
| T-5 | ⭐ **repetition is free, it accumulates nothing** — proficiency is a recency-weighted mean (§6) | 🔒 user |
| T-6 | ⭐ **decay**: a proven level has a validity; past it *refresh due*, past twice it drops a level; proficiency fades with time since practice (§6) | 🔒 user |
| T-7 | ⛔ **PARTLY SUPERSEDED by T-68** (extend `hud.own-evaluation`, toggled by node features) — ⭐⭐ **HUD indicators** — the scenario header lists the indicators the trainee MAY see while he trains, each `shownAtStart` on / off; the instructor turns each on / off during the run by an exercise-control event to that trainee's station (the existing exercise-control path, EXPLAINER §3); the Player HUD draws them as one more `hud.*` feature (`DESIGN_Player_HUD_And_Debrief.md`). ⭐ Lean: a REHEARSAL shows none by default (it is the check, not the lesson) | 🔒 user |
| T-8 | ⭐ **skill areas follow what he operates** — a DOMAIN (personal weapon · weapon system · vehicle · device · tactics) with areas inside it; the catalogue of §9 is the first set | 🔒 user |
| T-9 | ⭐⭐ **stats and trends** are DERIVED from attempts (§10) — no second store | 🔒 user |

## 9. The indicator catalogue — what each skill measures, and what the scoring can already measure *(round 1)*

⭐ Measured `2026-11-28` (EXPLAINER §6.1): the scenario scoring today has **`HitRatio` · `Count` (shots, hits, kills, fratricide, civilians harmed, reports, …)
· `ReportLatency` · `TimeTo` · `Sample` (any registered utility input)**, objectives with **deadlines**, and **`NoHarm`**. Rows marked 🆕 need a NEW measure kind
(a small behaviour over the one `ObjectiveRules`, owned by the scenario-rules design — `DESIGN_Scenario_Rules.md`).

| domain | indicator | how it is measured | exists? |
|---|---|---|---|
| **personal weapon — marksmanship** | hits / hit ratio on the targets | `HitRatio`, `Count` hits | ✅ |
| | within a time limit | the objective's deadline · `TimeTo` (first hit, all targets down) | ✅ |
| | within an ammo limit · rounds per hit | rounds issued (the scenario's loadout) · `Count` shots ÷ hits | ✅ (a ratio composite) |
| | exposure to enemy (seconds visible to the opposing side while engaging) | 🆕 `ExposureTime` — the seconds an enemy perceives him (the perception the AI already computes) | 🆕 |
| | hit DISPERSION on a paper target (group size, mean distance from the aim point) | 🆕 `Dispersion` — over the hit points on a target entity (the hit already knows its point) | 🆕 |
| | shoot / no-shoot | hits on hostile targets ✅ `Count` · hits on no-shoot targets ✅ `Count` civilians harmed / `NoHarm` | ✅ |
| | target recognition (identifies friend / foe / type correctly) | 🆕 `ReportAccuracy` — a report's identified type / side against the truth (reports are counted today, not judged) | 🆕 |
| **weapon system** | aiming STABILITY (how steady the sight is held before and during the shot) | 🆕 `AimStability` — the spread of his aim direction over the last second before each shot (the possessed station's look / the device's pose) | 🆕 |
| | hits at difficulty levels (ranges, moving targets) | `HitRatio` per target group (the scenario groups its targets by difficulty) | ✅ |
| | picking the correct target (priority, the right one first) | 🆕 `TargetOrder` — the order he engaged against the scenario's priority list · ✅ fratricide `Count` | 🆕 |
| | the procedure (devices: power, arm, mode, the code …) | the device's own state as `Sample` / objective conditions (the device scenarios' `memory` rows) | ✅ (as objectives) |
| **vehicle driving** (a physical replica or cabin — the device input path, SD-S5) | route completed in time | `TimeTo` reach · the route objective | ✅ |
| | collisions, obstacles hit, damage | 🆕 `Count` collisions (the vehicle's contact events) · ✅ its damage | 🆕 / ✅ |
| | off the road / out of the lane, speed over the limit | 🆕 `TimeOutside` (seconds off the road surface / out of a zone) · 🆕 `TimeOver` (seconds above a speed) | 🆕 |
| | smoothness (harsh braking, acceleration, stalls) | 🆕 `Harshness` — counts of accelerations beyond a limit | 🆕 |
| **tactics** (squad movement, reporting, reacting) | objectives achieved, losses, reports and their latency | the existing objectives, `Count` losses, `ReportLatency`, `MemberEvaluation` per man | ✅ |

⇒ ⭐ about half of the examples are measurable today; the 🆕 kinds are each a small measure on the shared rule set — a scenario-rules work item per kind, ordered
by which skill area the first plan trains (Q-15).

## 10. Stats and trends *(round 1 — 🔒 user: "we will need also some stats how well the trainee is doing in various skill areas and the trends")*

| view | shows | from |
|---|---|---|
| **trainee — my progress** | per area: level (and *refresh due*), proficiency *ready / nearly / not yet*, a sparkline of his aggregate score over his attempts, attempts done, last practised | his attempts |
| **trainee — one area** | per indicator: his trend over time against its pass mark; his weakest indicators; the steps that train them | his attempts |
| **instructor — a unit** (a cohort: the trainees of one military unit) | per area: how many at each level, who is *refresh due*, the mean proficiency and its trend over weeks; who is stalled (no progress in N attempts) | the unit's attempts |
| **instructor — a scenario** | pass rate (its real difficulty), the indicator distributions, the indicators most often failed | the scenario's attempts |

| ⭐ rule | why |
|---|---|
| every number is computed from the attempts by a `StatsService` behind the same API (a cached summary is allowed, never the source) | one fact recorded, everything else derived (§3) |
| a TREND is a time series of the recency-weighted proficiency (weekly points), not raw scores | the same measure that decides *ready*, so the chart and the recommendation cannot disagree |
| the instructor's views are filtered by unit; a trainee sees only himself | personal data (Q-13) |

## 11. Questions — round 2

| # | question | lean |
|---|---|---|
| Q-15 | **which skill area first** — the first real plan decides which 🆕 measures are built first | ⭐ marksmanship with the personal weapon: most indicators exist today (only exposure, dispersion, recognition are new), and the paper-target range is a simple first scenario family |
| Q-16 | **the levels' names** | a common scale for every area: 1 Basic · 2 Intermediate · 3 Advanced (· 4 Expert where an area needs it) — one vocabulary for the stats across areas |
| Q-17 | **validity periods** | per area, set by the plan's author (lean 6 months for weapons and vehicles, 3 for devices with a procedure) |
| ~~Q-18~~ ✅ T-11 | **a step that is both** (a training run that also checks) | no — a scenario is used as training OR rehearsal in a step; the same scenario file may appear as training in one step and rehearsal in another (with different pass marks?) — ⚠ then the pass marks belong to the STEP, overriding the scenario's (to decide) |
| ~~Q-19~~ ✅ T-13 | **where the service runs** | on the exercise server (the editor / SimHost node that already reaches the NAS); stations call it over the existing HTTP API — a station never opens the NAS for training data |
| Q-20 | **the HUD indicators' look** | a small panel of name · value · pass mark (green / red) — mockup in the next round |

## 12. Round 2 — the user's answers *(🔒 `2026-11-28`)* and the decisions they make

> *"feel free to come up with skill indicators, like keeping the aim on moving target, picking proper ammo type against targets etc. · some measurements
> require the external data inputs, from some external sensors (weapon stability, heart rate, trainee posture/exposure recognition sensor etc. Maybe we could
> somehow utilize the existing device player input change events for bringing the measured values in, or using the panel outputs for similar purpose, maybe
> device brain for some kind of processing, not sure. Devices are very often the sources of the evaluable data channels so we likely do not need anything new as
> "external data channels" as the devices with their IO adapters, brain, and outputs can already largely provide that. Also some "fake devices" can be used for
> where there is no "real" device but we need the values measured. · i would rather not use same scenario for training and rehearsal, they belong to different
> folders, likely having different evaluation criteria · service should be a standalone csharp module having its HTTP API that is not just REST but also
> provides some simple web application allowing for browsing the stored information like skill status and trends, per individual trainee or whole military
> unit · best if the service is integratable into existing clusterrunner nodes, accessible via some in-process method API that hides the transport type or the
> location of the service so the node does not know if the service is just internal embedded in some all-in-one kind of application or if it is a networked
> central service running on some kind of a server. This is for easy development and testing inside the editor all-in-one solution without the need to deploy
> and run separate service executable."*

**INVENTORY (round 2):**
- `scripts/cbm.sh search_graph`:
  - `.*(Gateway|Client|Proxy|Remote|InProcess|Embedded|Loopback|Transport).*` with `label=Interface` returned 8 seams. All are UI or bus seams (`IReplayTransport`, `IRunTransport`, `ITimeControlGateway`, `ICommandGateway`, `ILinkedClient` …). ⛔ None is a *service client that hides where its service runs*.
  - `.*(StorageGateway|HttpListener|HttpServer|WebHost|HttpApi|DebugHttp|StaticFile|Dashboard).*` with `label=Class` returned 5 (`StorageGatewayModule`, `EventDrivenStorageGateway` + tests).
  - ammo concepts: `search_code AmmoType|Warhead|…` found `AmmoChoice`, `WarheadDto`, `WeaponFireNotification`.
- grep `HttpListener` outside tests found 2 files: `DebugApiHost` and `EditorSubsystem`. ⛔ The repository has no ASP.NET.
- Read: `Measures.cs` (`SampleBehavior`), `UtilityScorer.cs:32-84` (`UtilityInputReaderStore`), `DeviceInput.cs`, `DevicePanel.cs`, `DeviceDefDto.cs`, `DevicePanelIo.cs`, `ExerciseResult.cs`, `AmmoChoice.cs`.
- Coverage could not be checked (the CLI has no `check_index_coverage`).

| the leans below rest on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a device's input already carries an ABSOLUTE value with a RANGE: an `Axis` change is −1…1 on the wire and the type's descriptor gives the element its `Min` / `Max` | ✅ `DeviceInput.cs:31-48`, `DeviceDefDto.cs:122-124` | ✅ devices §3.13e D-142 (the descriptor) |
| any source can send sparse changes, and they merge on the device by priority | ✅ `IDevicePanelIo` (`DevicePanelIo.cs:17`), `DeviceInputMerge` (`DeviceInput.cs:137-210`) | ✅ devices D-138 / D-145 |
| a device has 16 float OUTPUT values, 4 text lines and 32 lamps, written only by its own tick. ⚠ They carry no names in the TKB | ✅ `DevicePanel.cs:17-60`; `DeviceDefDto` has no outputs list | ✅ devices D-28 (one writer) |
| a scenario measure can already read a number: `Sample` reads a `[UtilityInput]` on its SUBJECT every tick (mean / max / time above). ⚠ The reader store is keyed by name to a static reader, with no parameter | ✅ `Measures.cs:253-300`, `UtilityScorer.cs:43-72` | ✅ EXPLAINER §6.1 SR-20 |
| the right round against a target is already ONE rule: the expected damage of a round of a given ammo on the face the shot meets (the AI's choice uses it) | ✅ `AmmoChoice.cs:16-42` | ✅ `DESIGN_Missiles_And_Ammo.md` §2 (R-212 A1, no second formula) |
| the exercise result is written on ONE node, the owner of the World Environment, and replicated | ✅ `ExerciseResult.cs:24-27`, `ScenarioVerbs.cs:199-216` | ✅ `DESIGN_Scenario_Rules.md` §00.9 SR-116 |
| a scenario distributed to a node lands in `nodes/node-N/scenarios/{id}`, so its category folder is not part of its path there | ✅ `StorageGatewayModule.cs:27-45` | ✅ `DESIGN_Content_Layout.md` §2 |
| a node already hosts HTTP: `HttpListener` bound to `localhost` | ✅ `DebugApiHost.cs:34, :121` | ✅ the HTTP runbook |
| the proven solution for *"one interface, local or remote"* is a client interface with an in-process implementation and a remote proxy (the classic Remote Proxy / service-locator split; gRPC's in-process channel; ASP.NET's `HttpClient` against `TestServer`). We ADOPT it because it is the user's exact requirement, and the only cost is that every call is async | — | ⛔ searched `docs/` + `.dev/`: no design for a location-transparent service client |

| # | decision | why |
|---|---|---|
| T-10 | ⭐⭐ **Devices ARE the measurement channels. No new "external data" path** (§14). A sensor is a device type whose descriptor names its readings as range-scaled `Axis` elements. Its adapter is an `IDevicePanelIo` that sends sparse changes like every other source. Its tick (the device brain) filters and derives, then writes named OUTPUT values on `DevicePanel`, and a scenario measure reads those outputs by name. A **fake device** is the same type with a synthetic adapter: scripted, or simulated from the sim, e.g. a heart rate derived from the man's stress. | 🔒 user; ⭐ one input path for HUD clicks, replicas, trackers and now sensors (devices ruling 9: one implementation per concept) |
| T-11 | ⭐⭐ **A scenario is EITHER training OR rehearsal, never both**. The scenario's assessment header declares `kind`, and the pass marks are the scenario's own (no step override). Its library folder agrees (`training/<area>/…`, `rehearsal/<area>/…`); a validator warns when the folder and `kind` differ. | 🔒 user; ⭐ the header, not the folder, is the one fact, because a scenario distributed to a node loses its folder (claim row 7) |
| T-12 | ⭐⭐ **The training service is a standalone C# module**: a core library, an HTTP host that serves REST and a small server-rendered WEB APP (status and trends per trainee and per unit, per scenario), and a standalone executable (§15). | 🔒 user |
| T-13 | ⭐⭐⭐ **Nodes reach it through ONE in-process interface `ITrainingService`** (async), with two implementations: **embedded** (the service object in the same process, as in the editor all-in-one or a test) and **remote** (an HTTP client to a central server). A connector picks one from the cluster configuration. ⛔ No node code names either implementation. | 🔒 user; ⭐ async even when embedded, so no caller can come to depend on a synchronous answer. ⇒ the two cannot differ by construction |
| T-14 | ⛔ **SUPERSEDED by T-55** (the station flow writes it) — ⭐ **ONE writer of an attempt**: the node that owns the World Environment (where `ExerciseResult` is written) builds the attempt when the phase turns Ended, from the objectives tagged `indicator`, and sends it through `ITrainingService`. | ⭐ claim row 6: the result already has one owner; the attempt follows it |
| T-15 | ⭐ **Only the service touches the store**: the PIN is checked IN the service, and the hash never leaves it. A station sends the military id and PIN and gets a session token back. | 🔒 round 1 T-2 + the API rule |
| T-16 | ⭐ **the indicator catalogue grows** (§13): aim kept on a moving target, the right round, reaction time, miss bias, burst discipline, muzzle safety, range estimation, designation hold, and the sensor-borne ones (aim steadiness, heart rate, posture / exposure). | 🔒 user (*"feel free to come up with skill indicators"*) |
| T-17 | ⭐ **one reader of a device output** (`DeviceOutputs.TryRead(world, subject, name)`), shared by `Sample`, the `InputAbove` leaf, the rules view and the HUD indicator. The subject may be the device itself or a man carrying one (the first device in his kit whose type names that output). | ⭐ the same rule that gave `Sample` and `InputAbove` one reader (`UtilityScorer.cs:69`). ⛔ Not 16 more registered inputs: a registered input has no parameter, so the name-to-index lookup belongs in the measure's resolve |

## 13. More indicators *(round 2 — 🔒 user: "feel free to come up with skill indicators")*

⭐ Source: **sim** = measured from the simulation by a scenario measure; **device** = a device output (§14), from a real sensor or a fake device.

| skill | indicator | what it says | measured how | source |
|---|---|---|---|---|
| marksmanship · weapon system | 🆕 **`TrackingError`**: aim kept on a MOVING target | the mean angle (mils) between his aim line and the target's centre while he engages it, plus the share of that time the aim is inside the target's silhouette | the possessed station's aim (or the sight device's pose, `DevicePoses.TryWorld`) against the target's position, each tick the target is engaged | sim |
| | 🆕 **`AmmoSuitability`**: the right round for the target | per shot, the expected damage of the round he fired ÷ that of the best round he had. 1 = the right round | ⭐ `AmmoChoice.ExpectedDamage` on `WeaponFireNotification`, the SAME rule the AI's choice uses (claim row 5), so trainee and AI are judged alike | sim |
| | 🆕 **`ReactionTime`** | seconds from a target becoming visible to him to his first aimed shot at it | his perception of the target + the shot | sim |
| | 🆕 **`MissBias`** | the mean miss vector (high / low / left / right; ahead or behind a mover), which diagnoses a jerked trigger or a wrong lead | over the misses near a target (the round's closest approach) | sim |
| | 🆕 **`BurstDiscipline`** (MG, RWS) | the share of bursts within the doctrine length (e.g. 3–7 rounds) | the shot timeline per trigger press | sim |
| | 🆕 **`MuzzleSafety`** | seconds his aim line swept a friendly within N m (a safety failure, usually a required indicator) | his aim against friendly positions | sim |
| | **`Dispersion`**, **`ExposureTime`**, **`TargetOrder`**, shoot / no-shoot | (§9) | | sim |
| | 🆕 **`AimSteadiness`** | how still the weapon is held in the second before each shot | ⭐ a weapon-mounted motion sensor's device: its adapter sends the gyro axes and its brain derives the steadiness output | device |
| observation · fire control | 🆕 **`RangeEstimateError`** | the reported range against the truth (by eye with binoculars, or a rangefinder's reading he reported) | the report's range vs the true distance | sim |
| | 🆕 **`DesignationHold`** | the share of a guided round's flight the laser spot stayed on the target | the designator's spot (`LaserSpotSystem`) vs the target, until impact | sim |
| | 🆕 **`ReportCompleteness`** | the fields of a report (what, where, how many, doing what) present and correct | the report against the truth | sim |
| drone operation | 🆕 **`BatteryMargin`** | battery left at landing (too low = failed) | `DroneBattery` at the landing | sim |
| | 🆕 **`LinkLosses`** | the times he flew out of link or into jamming | `DroneLink` | sim |
| | 🆕 **`TargetInView`** | seconds the target was in the drone camera's frame | the drone's view (`DeviceView`) vs the target | sim |
| vehicle driving | 🆕 **`LaneKeeping`** | the RMS offset from the lane centre | the vehicle's position against the road | sim |
| | 🆕 **`StopAccuracy`** | the distance from a stop line or a marked spot | the position at stop | sim |
| | 🆕 **`ConvoyGap`** | seconds outside the ordered interval to the vehicle ahead | the distance to the leader | sim |
| any (stress, fitness) | 🆕 **`HeartRate`**: mean, max, time above a zone; recovery after contact | the stress the scenario put on him and how he recovered | ⭐ a heart-rate belt's device (a real belt, or a fake device driven from the man's stress) | device |
| any (exposure) | 🆕 **`PostureExposure`** | his REAL body's exposure (standing / kneeling / behind cover) from a posture-recognition sensor, against the cover the scenario offers | ⭐ the posture sensor's device: its adapter sends the recognised posture as a switch and the exposure as an axis | device |

⚠ *PostureExposure* only MEASURES his real body. Making his avatar FOLLOW the recognised posture is a separate feature (a tracked body), not this design.

## 14. Devices as measurement channels *(round 2 — T-10, T-17)*

```mermaid
classDiagram
  direction LR
  class IDevicePanelIo { <<interface — EXISTS>> Source · Encoder · OwnsLook · OwnsLatching }
  class SensorAdapter { <<new, per sensor>> reads the belt / IMU / camera; sends Axis + Switch changes }
  class FakeSensorAdapter { <<new>> scripted values, or derived from the sim (stress → heart rate) }
  class DeviceInputEvent { <<EXISTS 5204>> sparse InputChange: Axis −1…1, Switch, Button }
  class DeviceDefDto { <<EXISTS TKB>> Behavior · Elements (Axis Min/Max) · Outputs 🆕 (name · unit · index) }
  class DeviceTickSystem { <<EXISTS>> the device brain: merge, then the type's Behavior }
  class SensorBehavior { <<new>> pass-through, or filter + derive (gyro → steadiness) }
  class DevicePanel { <<EXISTS>> Values[16] · Text[4] · Lamps }
  class DeviceOutputs { <<new>> TryRead(world, subject, name) — the device, or the first in the man's kit naming it }
  class SampleBehavior { <<EXISTS measure>> gains device-output form }
  class HudIndicator { <<this design>> }
  SensorAdapter ..|> IDevicePanelIo
  FakeSensorAdapter ..|> IDevicePanelIo
  IDevicePanelIo --> DeviceInputEvent : sends changes
  DeviceInputEvent --> DeviceTickSystem : merged on the device
  DeviceTickSystem --> SensorBehavior : the type's behaviour
  SensorBehavior --> DevicePanel : writes named outputs
  DeviceDefDto ..> SensorBehavior : names elements + outputs
  DeviceOutputs ..> DevicePanel : reads
  DeviceOutputs ..> DeviceDefDto : name → index
  SampleBehavior --> DeviceOutputs
  HudIndicator --> DeviceOutputs
```

*What the picture shows that the prose hid: the ONLY new boxes are the sensor adapters, a sensor behaviour, an `Outputs` list on the TKB type and one reader. The
sample's path from a physical sensor to a score is the same as a replica's button press reaching a device. A fake device differs from a real one only in the
adapter box, the swap the device IO was built for.*

```mermaid
sequenceDiagram
  participant Belt as heart-rate belt (or a fake source)
  participant Ad as SensorAdapter : IDevicePanelIo
  participant Dev as the sensor device (its tick)
  participant Pan as DevicePanel.Values
  participant M as Sample measure (scenario)
  participant St as ObjectiveStatus (indicator)
  Belt->>Ad: 142 bpm
  Ad->>Dev: DeviceInputEvent Axis 0 = 0.11 (Min 40, Max 220)
  Note over Dev: the merge, then SensorBehavior — smooth, decode to 142
  Dev->>Pan: Values[HeartRate] = 142 (only on a change)
  M->>Pan: DeviceOutputs.TryRead(trainee, "HeartRate")
  M->>St: Value = mean / max / time above the zone
```

| ⭐ rule | why |
|---|---|
| a sensor sends CHANGES at its own rate. The device holds the last value, and the measure samples it every tick | ⭐ the sparse-change wire (D-138): a 1 Hz belt and a 200 Hz IMU share one path |
| a reading is RECORDED as the device's panel values (unmanaged), so the replay shows the heart rate at any moment | ⭐ the recording rule for unmanaged components; ⚠ an `Axis` keeps only 2⁻²⁴ of its range, which is ample for bpm and degrees |
| 🆕 `DeviceDefDto.Outputs` names each value an output carries (name, unit, index into the 16) | ⛔ today the 16 are unnamed and "the type names them" only in prose (`DevicePanel.cs:40`) |
| a sensor device sits in the man's kit like any device (`DeviceEquip.Equip`). A sensor that is not a man's (a target-mounted hit sensor) is a loose device placed by the scenario | ⭐ the Equip API exists (SD-S5e) |

## 15. The training service *(round 2 — T-12, T-13, T-14, T-15)*

```mermaid
classDiagram
  direction TB
  class ITrainingService { <<interface — Hrot.Training.Contracts>> LogIn(militaryId, pin) → Session · Offered(session, area) · StartAttempt · RecordAttempt · Progress · Stats · Plans · Trainees }
  class TrainingService { <<core — Hrot.Training>> the rules: unlock, proficiency, decay, recommender, stats }
  class ITrainingStore { <<interface>> §4 }
  class JsonFolderTrainingStore { <<first>> NAS training/ }
  class EmbeddedTrainingService { <<in-process>> forwards to a TrainingService it owns }
  class HttpTrainingServiceClient { <<remote — Hrot.Training.Http>> JSON over HTTP }
  class TrainingHttpHost { <<Hrot.Training.Http>> REST /api/v1/… + the web app pages }
  class TrainingWebApp { server-rendered HTML + SVG trends: units · trainee · area · scenario }
  class TrainingServiceConnector { Connect(config) → ITrainingService }
  class TrainingServer { <<executable>> a TrainingService + a TrainingHttpHost }
  EmbeddedTrainingService ..|> ITrainingService
  HttpTrainingServiceClient ..|> ITrainingService
  TrainingService ..|> ITrainingService
  TrainingService --> ITrainingStore
  JsonFolderTrainingStore ..|> ITrainingStore
  EmbeddedTrainingService --> TrainingService
  TrainingHttpHost --> TrainingService
  TrainingHttpHost *-- TrainingWebApp
  HttpTrainingServiceClient ..> TrainingHttpHost : HTTP
  TrainingServer *-- TrainingService
  TrainingServer *-- TrainingHttpHost
  TrainingServiceConnector ..> EmbeddedTrainingService : Mode = Embedded
  TrainingServiceConnector ..> HttpTrainingServiceClient : Mode = Remote
```

*What the picture shows that prose hid: there is ONE `TrainingService`. The embedded and remote forms are two ways to REACH it, never two implementations of
its rules, and the HTTP host wraps the same object whether it runs in the editor or on a server. So the web app also works in the all-in-one editor at
`localhost`, with no separate deployment.*

```mermaid
graph TD
  subgraph AIO["editor all-in-one (development · tests)"]
    E1[Player / trainee station view] --> C1[TrainingServiceConnector<br/>Mode = Embedded]
    E2[World Environment owner<br/>AttemptBuilder] --> C1
    C1 --> S1[TrainingService]
    S1 --> H1[TrainingHttpHost on localhost<br/>web app + REST, optional]
  end
  subgraph CL["cluster (an exercise)"]
    P[Player nodes — trainee stations] --> C2[TrainingServiceConnector<br/>Mode = Remote]
    O[the node owning the World Environment<br/>AttemptBuilder] --> C2
    C2 -->|HTTP JSON| TS[TrainingServer — exe, or hosted in a ClusterRunner node]
    TS --> NAS[(NAS training/)]
    W[instructor's browser] -->|web app| TS
  end
```

*What the picture shows that prose hid: in a cluster only the server touches `training/` on the NAS. The stations, the attempt writer and the browser all go
through it. ⚠ In the all-in-one editor the embedded service writes the NAS folder itself, which is right for one process. ⛔ Several embedded services against one
shared folder are NOT a supported setup (§4's append-only files and versions keep it safe, but the cluster's config names ONE server).*

```mermaid
sequenceDiagram
  participant St as trainee station (Player)
  participant Sv as ITrainingService (embedded or remote — unknown to the caller)
  participant Ts as TrainingService
  participant Env as World Environment owner
  St->>Sv: LogIn(militaryId, pin)
  Sv->>Ts: verify against the stored salted hash
  Ts-->>St: Session (token, trainee, unit)
  St->>Sv: Offered(session, "marksmanship")
  Sv-->>St: steps unlocked + recommended, with reasons
  St->>Sv: StartAttempt(session, step) → attemptId
  Note over St,Env: the scenario runs — indicators are its own objectives (T-3)
  Env->>Env: ExerciseResult.Phase = Ended
  Env->>Sv: RecordAttempt(attemptId, indicators, aggregate, GO / NO-GO, recording ref)
  Sv->>Ts: append — progress re-derived
  St->>Sv: Progress(session) → the debrief's "your level" line
```

| ⭐ rule | why |
|---|---|
| ⭐⭐ every `ITrainingService` call is `async` and is made OFF the frame thread. Its answer comes back to the frame through the existing main-thread job queue (`MainThreadJobQueue`, the debug API's path) | the hot-path rule: no call per frame, no blocking a frame on the network; and the embedded form behaves like the remote one |
| ⭐ the REST routes and the client share ONE set of DTOs (`Hrot.Training.Contracts`) | one contract, so the client and host cannot drift |
| ⭐ the web app is server-rendered HTML with inline SVG sparklines: no JavaScript framework, no build step | a small, self-contained page set, served by the same host |
| ⭐ the web app needs an instructor log-in; a trainee may see only his own pages | personal data (Q-13) |
| ⭐ the attempt carries a client-made id, so a retried `RecordAttempt` cannot record twice | the remote form can retry on a lost answer |
| ⭐ a contract test runs the SAME suite against the embedded form and against the remote form over a loopback host | ⭐ the proof that the node "does not know" which it has: the two must pass identically |

## 16. Questions — round 3

| # | question | lean |
|---|---|---|
| Q-15 | **which skill area first** | ⭐ marksmanship with the personal weapon (§9, plus `TrackingError`, `AmmoSuitability` not needed yet, `ReactionTime`, `MissBias`, `MuzzleSafety`) |
| Q-16 | **the levels' names** | 1 Basic · 2 Intermediate · 3 Advanced (· 4 Expert) for every area |
| Q-17 | **validity periods** | per area, set by the plan's author (lean 6 months weapons / vehicles, 3 months devices with a procedure) |
| Q-20 | **the HUD indicators' look** | a small panel of name · value · pass mark (green / red); mockup with the station screens |
| Q-21 | **the HTTP server** | ⭐ ASP.NET Core minimal API (Kestrel), in-process in either host. Reason: a central server must accept LAN connections, and the repo's `HttpListener` binds `localhost` only (`DebugApiHost.cs:121`); on Windows a non-localhost listener needs an admin URL reservation. ⇒ the debug API stays as it is. Alternative: `HttpListener` with `http://+:port/` and a one-off `netsh` reservation on the server |
| Q-22 | **where the central server runs** | ⭐ its own executable (`Hrot.TrainingServer`) on the exercise server, and optionally hosted inside a ClusterRunner node (the orchestrator's) by the same `TrainingServer` class, so the cluster needs no extra process when convenient |
| Q-23 | **when the server is unreachable** | ⭐ a TRAINING run still runs; its attempt waits in the client's in-memory outbox and is sent when the server is back (lost if the station closes first, with a warning). A REHEARSAL does not start, because the check must count |
| Q-24 | **HTTPS** | ⭐ plain HTTP on the closed exercise LAN first; HTTPS with a server certificate before any network with others on it. ⚠ The PIN crosses the wire in the log-in call |
| Q-25 | **the posture sensor** | ⭐ measure only (an indicator); making the avatar follow his real posture is a separate design |

## 17. Slice 1 — MARKSMANSHIP *(round 3)* — ⛔ MOVED

⭐ **Moved `2026-11-28` to [`DESIGN_Marksmanship_Training.md`](DESIGN_Marksmanship_Training.md)** (🔒 user: *"we should separate the training plan design from the marksmanship details … we will have many more training types and cant be all detailed in one single document together with training management"*): the scoring face and target types (T-18–T-22), the levels and the courses M-1–M-11, the slices TR-S1a–c. Decision ids are kept. ⭐ What applies to EVERY training type stays here: the HUD bars (§17.4 below), the training service, the station flow, the debrief frame.

### 17.4 The HUD indicators — stacked bars *(🔒 user)*

| | |
|---|---|
| ⭐ a small column of bars (one per shown indicator), each with its name, its value and a fill | 🔒 user |
| ⭐ colour by WHERE the value is between the indicator's `Good` and `Bad` marks: green at good, through orange at the midpoint, to red at bad (a continuous rainbow ramp) | 🔒 user; ⇒ `Indicator` gains `Good` and `Bad` (the pass mark sits between them) |
| ⭐ the bar fills toward the GOOD side (a steadier hold = a fuller, greener bar) whether lower or higher is better | one reading for every indicator |
| ⭐ the column is drawn by the Player HUD as `hud.indicators`, from the scenario's `hudIndicators` list (T-7); the instructor toggles each | the mockup comes with the station screens |

## 18. Questions — round 4

| # | question | lean |
|---|---|---|
| Q-26 | **the level names** | ⭐ Basic · Qualified · Advanced · Expert (§17.2), with optional grades inside Qualified |
| Q-27 | **the first lane geometry** | ⭐ a flat range scene: a firing line with lanes, target lines at 25 / 50 / 100 … 300 m (one generated scene, reused by every marksmanship scenario) |
| Q-28 | **mockups next** | ⭐ the trainee station screens + the HUD bars + the debrief target view, together, before TR-S1d / TR-S4 |
| Q-29 | **build order** | ⭐ TR-S1a → TR-S1b → TR-S1c first (they prove the shooting chain and the scoring with no service), then TR-S2 |

## 19. The self-training sequence — mockups *(round 4 — 🔒 user, `2026-11-28`)*

> *"the indicator needs a little icon on the left to know what value it shows. level names OK · shooting range as flat scene with lanes yes · mockups should come
> now, full self-training sequence including the debriefing at the end of each scenario · then we will summarize the design · no implementation yet"*

⭐ Q-26 (level names) ✅, Q-27 (one flat range scene with lanes) ✅, Q-28 (mockups now) ✅. ⛔ No implementation until the summary is agreed.

📄 [`mockups/training-self-training.svg`](mockups/training-self-training.svg) — generated by `scripts/gen-training-mockups.py` (the house kit,
`scripts/mockup_kit.py`; FontAwesome icons in the colour of their meaning, R-4139).

```mermaid
stateDiagram-v2
  [*] --> LogIn
  LogIn --> Areas : PIN accepted (T1)
  LogIn --> LogIn : wrong PIN — tries left, then a lock
  Areas --> Plan : Train (T2)
  Areas --> Progress : My progress
  Plan --> Briefing : an unlocked step (T3)
  Briefing --> Plan : Back
  Briefing --> Run : Start (T4)
  Run --> Debrief : the result is final, the time is up, or he gives up (T5, T-1)
  Debrief --> Briefing : Repeat · Next
  Debrief --> Replay : Watch replay
  Replay --> Debrief
  Debrief --> Plan
  Progress --> Areas
  Areas --> [*] : log out
```

*What the picture shows that prose hid: every run ends in the debrief, whatever the outcome, and the debrief is also where he goes next. Repeat and Next both
pass through the briefing again, so he always sees how the next run is judged before it starts.*

| panel | screen | what it fixes |
|---|---|---|
| T1 | **Log in** | military id + PIN; a wrong PIN says how many tries are left before the lock; the PIN is checked by the service (T-15) |
| T2 | **Skill areas** | one card per area: the level held, the proficiency bar, how ready for the next level, the recommended next step, Train; locked areas say what unlocks them |
| T3 | **The plan** | the levels as collapsing headers; per step: kind (Training blue / Rehearsal amber), best result or GO, attempts; locked steps say why; ★ the recommendation |
| T4 | **Briefing** | the picture, the What text, **How you are judged** (each indicator with its icon and pass mark, or "shown on your HUD"), the rules, which weapon input is live |
| T5 | **The run** | the HUD bars top-left: **ICON · name · bar · value** (🔒 user: *"a little icon on the left"*) |
| T6 | **Debrief** (after EVERY scenario) | GO / NO-GO / Aborted; the proficiency change; the indicator table; the result by range; **each target's face with its holes numbered in firing order** and the miss-bias arrow; What next with its reason; Repeat · Watch replay · Next |
| T7 | **My progress** | the weekly proficiency curve with the ready line and a medal where a level was proven; per indicator a sparkline, the latest value and a trend word |
| T8 | **The bar** | its anatomy, the green → orange → red ramp between `Good` and `Bad`, the slice-1 icon set |

| # | decision | why |
|---|---|---|
| T-23 | ⭐⭐ **every indicator carries an ICON**: the HUD bar, the briefing's judged list, the debrief table and the progress list all lead with it, in its colour. An `Indicator` names its icon; each measure kind gives a default (Steadiness = hand, Group size = arrows to a dot, Score = bullseye, Hits = dot in a circle, Reaction time = stopwatch, Miss bias = compass, Heart rate = heart pulse). | 🔒 user; ⭐ one icon per meaning everywhere (R-4139) |
| T-24 | ⭐ **the debrief follows every run**: it is the station's own page, built from the attempt just recorded. A NO-GO puts the failed rows first, and an Aborted run shows the indicators without a proficiency change. | 🔒 user (*"including the debriefing at the end of each scenario"*); T-1 |
| T-25 | ⭐ **the range is ONE generated flat scene**: a firing line with lanes and target lines at 25 / 50 / 100 … 300 m, reused by every marksmanship scenario | 🔒 user (Q-27) |

## 19a. The station screens AS TO BE BUILT — CE-4754 / CE-4755 *(ui, `2026-12-01`; handoff [`HANDOFF_Coordinator_To_UI_Training_Station_Screens.md`](../../blueprints/batches/HANDOFF_Coordinator_To_UI_Training_Station_Screens.md), R-4308)*

⭐ The mockups T1–T8 above are the acceptance spec (R-4138); this section names the classes that draw them, what they read, and who calls them. ⭐ **The
screens add NO training logic** — every value is the flow's snapshot or a read of the service with the flow's session (ruling 9). §23.2 stays THE state machine.

**INVENTORY (§19a):**
- grep:
  - `class TrainingFlow` → `Hrot.Editor/Director/TrainingFlow.cs` (684 lines), `.Episodes.cs`; `TrainingFlowSnapshot` `:33`; verbs `LogIn` `:223` · `LogOut` `:238` · `Choose` `:252/:282` · `Back` `:294` · `Start` `:302` · `GiveUp` `:526` · `CloseDebrief` `:620`.
  - The flow reads the service only for `GetOfferAsync` (resolving a step id) `:257` and `GetBriefingAsync` `:273`. ⛔ No STATION calls `GetAreas` / `GetProgress` / `GetHistory`: a repo-wide `grep -E` finds only the implementations, their decorators (spool, offline switch, HTTP client) and the HTTP host's routes for the web app (`TrainingHttpHost.cs:151-161`).
  - Owned by `TrainingSeats` (`EditorSubsystem.cs:472`), ticked on the SIM thread on a staged editor (`:3373` `PostToSim`).
  - `ITrainingService` (`Hrot.Training.Contracts`, no project references).
  - `IndicatorInfo(Id, Name, Icon, Unit, Good, Bad, Pass, Hud)` (`ServiceShapes.cs:33`) is built from the macro's `MacroIndicator` (`HeaderStepCatalog.cs:53`). The flow maps each indicator to the objective in HIS instance through `MacroTraining.Keys` → `MacroOrigin.Local` (`TrainingFlow.ReadIndicators` `:602`).
  - ⛔ The replicated `ObjectiveStatus` carries `Value` · `Target` · `Score` · `Pass`, and NO `Good` / `Bad` / icon (`ObjectiveStatus.cs:31-97`).
  - `hud.own-evaluation` is drawn by `PlayerHudLayer.DrawStandards` `:207` (a right-hand text box, "MY STANDARDS", LINQ per frame) from `TrainingHud.Build` (`Rules/PlayerHud.cs:83`).
  - The precedent screen-over-flow port: `IDeployFlow` (`Hrot.Gameplay/DeployFlowView.cs:13`) drawn by `DeployScreen` (`Hrot.Presentation/Panels/DeployScreen.cs:18`).
  - The trainee debrief: `TraineeDebriefWindow` / `TraineeDebriefViewModel` (`Windows/DebriefWindows.cs`), `TraineeDebrief.Build` (headless).
  - `Hrot.Presentation` references `Hrot.Gameplay`, not `Hrot.Training.Contracts`; `Hrot.Editor` references both.
- graph (`search_graph`):
  - `.*Debrief.*(Window|Panel|View|Model)` → 14, the `TraineeDebrief*` family.
  - `.*(DeployScreen|DeployFlowView|IDeployFlow).*` → 21, the deploy port.
  - `.*(StationPage|TrainingPage|SelfTraining).*` → 0.
  - `.*(TrainingStation|StationScreen|IndicatorBar).*` → 0 (nothing to reuse under those names).
  - ⚠ `.*TrainingFlow.*` and `.*TrainingSeat.*` → 0 EVEN AFTER a fresh `index_repository` (`2026-12-01`), while grep finds both files. ⇒ the graph does not cover `Hrot.Editor/Director`; there, a graph zero is not an absence.
- Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class ITrainingStation {
    <<NEW, Hrot.Presentation — the screens' port, as IDeployFlow is the deploy screen's>>
    +Snapshot TrainingFlowView
    +Areas AreaOverview[]
    +Offer Offer
    +Briefing Briefing
    +Progress ProgressSnapshot
    +Debrief TraineeDebriefViewModel
    +LogIn(id, pin) +Choose(step) +Back() +Start() +GiveUp() +CloseDebrief() +LogOut()
  }
  class TrainingStationScreens {
    <<NEW, Hrot.Presentation/Panels/Training>>
    T1 LogIn · T2 Areas · T3 Plan · T4 Briefing · T6 Debrief · T7 Progress
    +Draw(ITrainingStation) full-viewport page, ImGui
  }
  class EditorTrainingStation {
    <<NEW, Hrot.Editor/Director>>
    adapts TrainingFlow (seat 1) + reads the service with its session
    verbs posted to the SIM thread
  }
  class TrainingFlow { <<existing, Hrot.Editor>> Snapshot() · LogIn · Choose · Start · GiveUp · CloseDebrief }
  class ITrainingService { <<existing, Contracts>> GetAreas · GetOffer · GetProgress · GetHistory }
  class IndicatorBars {
    <<NEW, Hrot.Presentation/Rules — pure>>
    +Ramp(value, good, bad) colour + fill
    +Rows(statuses, marks) IndicatorBar[] (reused buffer)
  }
  class PlayerHudLayer { <<existing>> hud.own-evaluation: DrawStandards → DrawBars }
  class TraineeDebriefWindow { <<existing>> the GENERIC debrief body (T6) }
  class PlayerGatewayStation { <<LATER — the Player's gateway seat>> }
  ITrainingStation <|.. EditorTrainingStation
  ITrainingStation <|.. PlayerGatewayStation
  EditorTrainingStation --> TrainingFlow
  EditorTrainingStation ..> ITrainingService : reads only
  TrainingStationScreens ..> ITrainingStation
  TrainingStationScreens ..> IndicatorBars : T2 / T6 / T7 / T8 rows
  TrainingStationScreens ..> TraineeDebriefWindow : T6 body
  PlayerHudLayer ..> IndicatorBars : T5
```
*What the picture shows that the prose hid:* the screens and the HUD share ONE bar rule (`IndicatorBars`, the T8 ramp), and the screens never touch
`TrainingFlow` or the service directly. They depend only on the port, so the Player's gateway seat (later) draws the same screens by implementing it once.
⭐ The adapter is the ONLY new reader of the service, and it only reads.

```mermaid
sequenceDiagram
  participant UI as TrainingStationScreens (main thread)
  participant St as EditorTrainingStation
  participant F as TrainingFlow (SIM thread)
  participant Svc as ITrainingService
  UI->>St: LogIn(id, pin)
  St->>F: PostToSim → LogIn
  F->>Svc: LogInAsync (polled in Tick)
  F-->>St: Snapshot: Choosing, Session
  St->>Svc: GetAreasAsync / GetOfferAsync / GetProgressAsync (on entering Choosing, once per state change)
  UI->>St: Choose(step) · Start()
  St->>F: PostToSim → Choose / Start
  F-->>St: Snapshot: Briefing → Loading → Running
  Note over UI: Running ⇒ no page, the T5 bars on the HUD
  F-->>St: Snapshot: Debriefing (Verdict, EpisodeDebrief / TraineeDebrief)
  UI->>St: CloseDebrief() → Repeat · Next · Back
```
*What the picture shows that the prose hid:* the service reads happen ONCE per state change on the adapter (a task, polled), never per frame from the
screens, and every verb crosses to the SIM thread the way the seats are ticked. ⇒ the steady-state frame allocates nothing (the hot-path rule).

```mermaid
graph TD
  ES["EditorSubsystem.Update (main)"] -->|"PostToSim"| TS["TrainingSeats.Tick → TrainingFlow.Tick (SIM)"]
  ES -->|"each frame, while a self-training seat 1 exists and is not Running"| SCR["TrainingStationScreens.Draw"]
  HUD["PlayerHudLayer.Draw (every host with the HUD)"] -->|"hud.own-evaluation on"| BARS["IndicatorBars.Rows"]
  SCR --> PORT["EditorTrainingStation : ITrainingStation"]
  PORT --> TS
  PL["Player host — no training flow yet"]:::later -.-> SCR
  classDef later fill:#eee,stroke:#999,color:#666,stroke-dasharray: 4 3
```
*What the picture shows that the prose hid:* today ONLY the editor has a training flow (seat 1 = the editor's own station, §32 ruling). The Player draws the
HUD bars (they read the world), but it has no screens until its gateway seat exists. That edge is dashed: it is not reached, by design, in CE-4754.

| # | decision | ⭐ lean | why |
|---|---|---|---|
| SS-1 | where the screens live and what they read | ⭐ `Hrot.Presentation/Panels/Training`, through `ITrainingStation` (`Hrot.Presentation` gains a reference to the dependency-free `Hrot.Training.Contracts`); the editor's adapter implements it | the `IDeployFlow` / `DeployScreen` precedent; one set of screens for every host |
| SS-2 | how the HUD bars get `Good` / `Bad` / icon | ⭐ from the scenario's evaluation MACRO (`MacroIndicator`, `hud: true`), matched to the measure in his instance by the SAME key → `MacroOrigin.Local` map the flow uses. A measure with no mark keeps today's text row | ⛔ no wire change (the replicated status has no marks); the macro file is on the NAS every node reads |
| SS-3 | where the bars draw | ⭐ the mockup's place: top-left, one column, `ICON · name · bar · value`; `hud.own-evaluation` stays ONE element (T-68): bar rows where marks exist, text rows otherwise | 🔒 user (§19 T5); ruling 9 |
| SS-4 | a page or a window | ⭐ a full-viewport page in every state except `Running` / `OnSite` (the 3-D view then has the station) and `Idle` of a non-self seat | the mockups are pages; the deploy screen is one |
| SS-5 | T6 | ⭐ the debrief page wraps the EXISTING `TraineeDebriefWindow` body (GO / NO-GO / Aborted, *not observed* rows) with the mockup's header (proficiency change from `AttemptPreview`) and buttons Repeat · Watch replay · Next. The marksmanship target faces stay out (*"no targets in this course"*) | T-50 the generic controller; CE-4755 keeps the end-of-run summaries |
| SS-6 | the regression | ⭐ frame rails per mockup state (layout measured, icons and colours asserted, a 0 B steady frame, `cs-CZ`); `tr-nav-hud`; a windowed `ui`-row scenario that logs in and picks N-1 through the screens | R-4146, R-4277 |

### 19a.1 As built — row ① the bars *(CE-4754, `a098d70814`, `2026-12-01`)*

| | as built | deviation from the leans above |
|---|---|---|
| the rule | `Hrot.Presentation/Rules/IndicatorBars.cs`: `Fill(value, good, bad)` (BAD → GOOD, 0..1), `Ramp(fill)` (green 5BD06A → orange F29B38 → red E65555, the mockup's `ramp`), `ValueText` (`ratio` ⇒ `33 %`, `s` ⇒ `2:05`, else the number and unit, culture-invariant) · `IndicatorIcons` (name → FontAwesome glyph + the colour of its meaning; the glyphs added to `IconsFontAwesome6`) | — |
| the marks | `IndicatorMarks.Of(world).For(w, measure)`: `MacroOrigin` → the instance's `MacroInstance.Macro` → the world's `IMacroLibrary` → `TrainingBlocks.ParseMacroDocument` (⭐ the ONE macro-file reader, moved out of `HeaderStepCatalog`) → the indicator whose objective key maps to `MacroOrigin.Local`. Cached per world, by entity | SS-2 as leaned |
| the rows | `TrainingHud.Build(…, markOf)`: HIS indicators with `hud: true` are BARS, first, in tree order — **whatever their role**; a `hud: false` indicator is off the HUD; his other scored measures stay text rows (`StandardLine.Bar` null) | ⚠ **SS-3 widened, measured:** the navigation macro's `@Checkpoints` is a `WeightedMean` composite and `@CourseTime` a `TimeTo` with `scored: false` ⇒ the old "my standards" filter (scored MEASURES only) would have shown NEITHER |
| the draw | `PlayerHudLayer.DrawIndicatorBars`: top-left from `Top`, rows 300 × 26 px (`BarsLeft` / `BarRowW` / `BarRowH` / `BarStart` / `BarValueW`, constants a frame rail measures), index loops; the right-hand box keeps only the text rows | SS-3 as leaned |
| the proof | ⭐ the `hud` cue's new key **`element: "hud.own-evaluation"`** (`ScenarioChecks.cs`, `ScenarioVerification.HudElementHolds`): reads `PlayerHudLayer.Compose` for the man `station:n` drives — the model the HUD draws; `count` = rows, `text` = `"<name> <value>"`; a station driving no man reads 0 rows. 📌 **Measured:** the old `hud` cue reads only a DEVICE HUD's published gizmo run, so it could not see `hud.own-evaluation` at all. Scenario `tr-nav-hud` | the grammar extended (R-4277: a cue the grammar cannot say ⇒ extend it) |

### 19a.1b As built — the pages *(CE-4754, the Sonnet worker, reviewed; `d654aaddc8` · `d4854db9ad` · `01947189f9` · `bed375e11e` · `e5bcf665b3`)*

| | as built | ⚠ deviation (why) |
|---|---|---|
| the port | `Hrot.Presentation/Panels/Training/ITrainingStation.cs`: the view `TrainingFlowView` (its own state enum `StationScreenState`, `TrainingStationMode`; `StationMode` was taken) · data `Areas` · `Offer` (+ `ShowArea`, `OfferArea`) · `Briefing` · `Progress` · `Preview` · `History` (+ `ShowHistory`, `HistoryArea`) · verbs `LogIn` `LogOut` `Choose` `Back` `Start` `GiveUp` `CloseDebrief` `CloseAndChoose` | `ShowArea` / `ShowHistory`: T3 / T7 of a chosen area need their own read |
| the adapter | `Hrot.Editor/Director/EditorTrainingStation.cs`: one read per entry (a generation counter), verbs posted to the SIM thread on a staged editor (a posted verb's refusal comes back through the view); `CloseAndChoose` queues the choice until the flow is back at Choosing (Repeat · Next) | — |
| the flow | ⭐ cross-lane, `TrainingFlow.Preview`: the scenario path asks `PreviewAsync` ONCE in Debriefing (its own polled task, so `CloseDebrief` is never "a call is pending"), cleared at Start | the episode path already had `EpisodePreview` |
| the pages | `TrainingStationScreens` (+ `TrainingStationPages`): T1 · T2 · T3 (a scrolling list) · T4 · T6 (wraps `TraineeDebriefWindow.DrawContent`) · T7 (draw-list chart); glyphs added to `IconsFontAwesome6`, area icons to `IndicatorIcons` | T2: no LOCKED area card — `AreaOverview` carries no lock / unlock rule · the next level's NAME is not in the data ("the next level") · T4: the scenario picture is a framed placeholder (no reusable `preview.jpg` drawer in `Hrot.Presentation`) · T6: Watch replay DISABLED (DAR from the station comes later); a Done button added (a plain close) |
| the proof | frame rails `TrainingStationScreensFrameRail` (T1, T2+T3, T4, T6, T7 — layout from the probe, icons and colours asserted, 0 B steady, cs-CZ, each red-proved) · `TheTrainingFlowTests.Station_*` · scenarios `tr-station-screens` (windowed: TYPED log-in → Train → N-1 → Open briefing → Start), `tr-station-screens-bad-pin` (stays idle, `WrongPin`) | ⭐ the `ui` do-row learned to TYPE (`{imgui, type, enter}`, the same `TypeImGui` as the HTTP route) — it could only click |

⭐ **CE-6683 (`2026-12-28`, ui):** real plan titles and lock reasons are long, so on T3 the title column (mockup x 170–340) and the result / reason column (358 … the row's star) are each CUT with "…" (once per data change and UI scale) and the whole text is a tooltip; T2's *Next:* is cut at the card the same way. Rail `CE6683_T3_LongTitleAndReason_DoNotOverlap`.

⭐ **CE-6684 (`2026-12-28`, ui):** the station page is the whole screen — it takes the focus back when another window (the editor's Start surface after a refused load) appears over it, unless a popup is open. Rail `CE6684_AWindowAppearingLater_DoesNotCoverTheStationPage`.

⭐ **CE-6685 (`2026-12-28`, ui):** *Give up* had no screen, and *Esc* — the only way to get the mouse back from his man — was judged as a DEATH (NO-GO). A release (`DeployFlowState.Choosing`) is now *Give up* (`Aborted`, "released his man"); a death stays `Dead`. While his self-training run is Running the station draws only *Esc — give up the run* at the top right (mockup T5). ⛔ A clickable button was built first and dropped: while embodied the mouse belongs to the man. Rails `Flow_Scenario_ReleaseIsGiveUp`, `CE6685_Running_ShowsHowToGiveUp`.

### 19a.2 CE-4755 — the ENDED phase under the station flow, READY-TO-BUILD *(T-47, T-52, Q-35 ✅)*

**INVENTORY (§19a.2):**
- grep:
  - The end of a run is opened today by ONE watcher, `RulesBundle.WatchTheRun` (`Hrot.Editor.AiShared/Rules/RulesBundle.cs:117`), on every host that composes the bundle (editor `EditorSubsystem.cs:5845`, Player `PlayerSubsystem.cs:242`, CGF `CgfSubsystem.cs:1341`, Replay Browser `ReplayBrowserSubsystem.cs:1087`).
  - A trainee-only host (the Player) gets `OpenPlayersSummary` (`:141`, the trainee debrief / game summary by profile, once per end). Every other host focuses Mission summary ~~when Live starts~~ (⛔ withdrawn `2026-12-12`, CE-6526: only at the end) and when it ends.
  - `IStationFlow` / `IDebriefController` / `OnEnded` → 0 hits in code (T-27 / T-47 / T-50 name them; nothing built).
- Graph: does not cover `Hrot.Editor*` (§19a); grep only.
- Coverage could not be checked.

```mermaid
classDiagram
  class IStationFlow { <<NEW, Hrot.Presentation/Panels/Training>> +OnEnded() }
  class EndOfRunSummaries { <<NEW, Hrot.Editor.AiShared/Rules — today's code MOVED, unchanged>> +OnEnded() opens the trainee debrief / game summary (trainee-only) or Mission summary }
  class EditorTrainingStation { <<existing, Hrot.Editor>> +OnEnded() nothing: the flow's Debriefing draws T6 }
  class RulesBundle { <<existing>> WatchTheRun: on the rising end ⇒ (host.StationFlow() ?? summaries).OnEnded() }
  class RulesHostServices { <<existing>> +StationFlow Func~IStationFlow?~ (new, optional) }
  IStationFlow <|.. EndOfRunSummaries
  IStationFlow <|.. EditorTrainingStation
  RulesBundle --> EndOfRunSummaries : the default flow
  RulesBundle ..> RulesHostServices : StationFlow
```
*What the picture shows that the prose hid:* the end of a run gets ONE owner per station by construction. With no station flow composed, the default IS
today's summaries, so every host behaves as now. The editor passes its self-training station only while seat 1 runs a SELF attempt, and then the
summaries stay shut and T6 is the end.

| # | decision | why |
|---|---|---|
| EP-1 | ⭐ the seam is only `OnEnded()` now; `OwnsIdleScreen` / `DrawIdle` (T-27) come when the deploy flow is put behind it | demand-driven; T-27's idle half has no second consumer yet |
| EP-2 | ⭐ `EndOfRunSummaries` is the CURRENT code moved verbatim (the Mission-summary focus on start / end, the Player's profile rule) | behaviour unchanged = Q-35's acceptance |
| EP-3 | ⭐ the editor's `StationFlow` is its `EditorTrainingStation` only while seat 1's flow is in SELF mode and past Idle; otherwise null | an instructor-led editor keeps its Mission summary |

**As built** *(ui lane, 2026-12-01)*: `IStationFlow` (`Hrot.Presentation/Panels/Training/IStationFlow.cs`), `EndOfRunSummaries` (`Hrot.Editor.AiShared/Rules/`; the OPENING code moved, the rising-end DETECTION stays in `RulesBundle` because it reads the host's run choice — `RisingPlayersEnd`), `RulesHostServices.StationFlow`, `EditorTrainingStation : IStationFlow` (`OnEnded` empty), and the editor's `SelfTrainingStationFlow()` (seat 1, SELF mode, past Idle). Deviation: `RulesBundle.SummaryOpenings` is now the Live-start openings plus `EndOfRunSummaries.Openings` (same counts as before); Live STARTING stays in the bundle, as it is not an end. Rails: the 17 existing `ThePlayersSummaryOpensAtTheEndTests` / `TheRulesBundleTests` unchanged and green; NEW `CE4755_TheStationFlow_OwnsTheEnd_TheSummariesStayShut` (red-proved: the summaries also called ⇒ red). Commit: `git log -- Hrot/Engine/Hrot.Presentation/Panels/Training/IStationFlow.cs`.

**Rails:** the existing `ThePlayersSummaryOpensAtTheEndTests` stay green unchanged. NEW: a host whose `StationFlow` returns a flow ⇒ at the end its
`OnEnded` is called once and no summary window is focused. The editor adapter's `OnEnded` opens nothing.

### 19a.3 The RACK PICK at log-in — what a self-trainee holds, BUILT `2026-12-02` *(ui, `2026-12-02`; 🔒 user "approved" same day; stations design :63, §10.3)*

📌 **Found by** `tr-mk-debrief` (marksmanship U-2). A trainee who logs in at the station and starts M-2 spawns with **no rifle device**, so he cannot fire. The causes:
- `TrainingFlow.cs:426`: the self check-in sends `Array.Empty<string>()` replicas.
- `:445` / `:462`: `DevicesOf(_checkIn)` reads only an instructor check-in. In self mode `_checkIn` is null, so a self check-in's replicas could never reach the spawn either.

**INVENTORY (§19a.3):**
- Graph: `search_graph name_pattern ".*(Replica|Rack|StationCatalog|StationDef).*"` for `Class` returned no rack or picker class. The hits were replication and tracking types.
- grep:
  - `StationRow.Rack` carries the comment *"the replicas normally kept here (the T1 picker's list; not ownership)"* (`Hrot.Training.Contracts/Equipment.cs:22-23`).
  - `ReplicaRow.Name` (`:48-49`).
  - `IStationCatalog { Station, Replica }` (`Hrot.Training/IStationCatalog.cs`). Its records `StationDef` / `ReplicaDef` (`StationDefs.cs:14, :19`) carry no rack and no name. `FileStationCatalog` wraps the `EquipmentCatalog` rows (`FileStationCatalog.cs:10-21`).
  - The flow already reaches `host.Stations` (`TrainingFlow.cs:439, :486`).
  - `CheckInRequest.Replicas` exists (`ServiceShapes.cs:63`).
  - `CheckInInfo.Replicas` are resolved `ReplicaInfo` (`:75`).
- Coverage could not be checked.

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the trainee picks his replica on T1 from the station's rack | ⛔ T1 has no pick (CE-4754) | ✅ stations design `:63` "the T1 screen: PIN + pick the replica from the station's rack"; §10.3 example `"replicas": ["B-V01"], "mode": "selfTraining"` |
| a replica gives the device AND the carried weapon | ✅ `DevicesOf` → `DeployDeviceWire{TkbType, Replica, WeaponTkbType}` (`:462-469`) | ✅ E-10 (one spawn path; devices come from the check-in's replicas) |
| "the crosshair" means the input fallback of a held replica that is not heard, not a device of its own | ✅ TST-16 `DeviceInputBinding.Signal` (the station's virtual panel when no replica / tracker is heard) | ✅ T4 mockup line *"the crosshair (no replica connected)"* |
| the service validates the replicas against the station | ✅ `CheckInAsync` resolves them into `ReplicaInfo` | ✅ §10.3 |

```mermaid
classDiagram
  direction LR
  class StationDef { <<existing, Hrot.Training.Contracts>> + Rack : string[] (NEW, from StationRow.Rack) }
  class ReplicaDef { <<existing>> + Name : string? (NEW, from ReplicaRow.Name) }
  class FileStationCatalog { <<existing>> fills Rack and Name from the rows it already reads }
  class ITrainingStation { <<existing port>> + Rack : RackItem[]? (NEW) · LogIn(id, pin, replicas) (NEW overload) · + Weapon : RackItem? (NEW, for T4) }
  class RackItem { <<NEW record, Presentation>> Id · Name · Kind }
  class EditorTrainingStation { <<existing adapter>> Rack from host.Stations (station + each replica) }
  class TrainingFlow { <<existing>> keeps the picked ids for the session · the self check-in sends them · keeps the self CheckInInfo ⇒ DevicesOf applies }
  class TrainingStationPages { <<existing T1 / T4>> T1 the rack list · T4 the weapon line }
  class IndicatorIcons { <<existing>> + the replica kinds rifle · pistol · binoculars · rangefinder }
  FileStationCatalog ..> StationDef
  FileStationCatalog ..> ReplicaDef
  EditorTrainingStation ..|> ITrainingStation
  EditorTrainingStation ..> FileStationCatalog
  EditorTrainingStation ..> TrainingFlow
  TrainingStationPages ..> ITrainingStation
  TrainingStationPages ..> IndicatorIcons
```

*What the picture shows that the prose hid: the rack reaches the screen through the catalogue the flow ALREADY uses (`host.Stations`), not a second file reader. And the fix is TWO edges: the pick on T1, and the flow KEEPING the self check-in's `CheckInInfo` so the one `DevicesOf` serves both modes.*

```mermaid
sequenceDiagram
  participant T1 as T1 page
  participant A as EditorTrainingStation
  participant F as TrainingFlow
  participant S as ITrainingService
  participant D as deploy server
  T1->>A: Rack (once, after the station is bound)
  A-->>T1: [B-V01 binoculars, …, R-V01 rifle, …]
  T1->>A: LogIn(id, pin, ["R-V01"])
  A->>F: LogIn(id, pin, replicas) and keep the replicas for the session
  Note over F: Start
  F->>S: CheckInAsync(…, Replicas: ["R-V01"], SelfTraining)
  S-->>F: CheckInInfo (R-V01 resolved, DeviceType 649, Weapon 625)
  F->>F: _selfCheckInInfo = it
  F->>D: RequestTraining(…, DevicesOf(_checkIn ?? _selfCheckInInfo))
  D-->>F: the man, with the rifle device and its weapon in his hands
```

```mermaid
graph TD
  ES[EditorSubsystem] --> A[EditorTrainingStation seat 1]
  A --> F[TrainingFlow]
  A --> CAT[host.Stations FileStationCatalog]
  F --> SV[ITrainingService.CheckInAsync]
  F --> DS[deploy server RequestTraining]
  IL[instructor-led check-in]:::same --> F
  classDef same stroke:#5aa9ff
```

*Instructor-led check-ins are unchanged: they already carry replicas, and `DevicesOf(_checkIn)` keeps reading them. Only the self path gains an input.*

| # | decision | why |
|---|---|---|
| RP-1 | ⭐⭐ **T1 lists the station's rack under the PIN**: one row per replica, with a tick, the kind icon in its colour, the name and the id. **Nothing is ticked by default.** Log in sends the ticked ids. Mockup **T1b** (`mockups/training-rack-pick.svg`, generator `scripts/gen-training-rack-mockup.py`). | stations design `:63`. A default tick would guess which replica is in his hands. 🔒 user approved |
| RP-2 | ⭐⭐ **the ticks are kept for the session**: every Start's self check-in carries them, and log-out forgets them | the replica is physically at the desk for the session. ⛔ No re-pick per step |
| RP-3 | ⭐⭐ **the flow keeps the self check-in's `CheckInInfo`**, and the spawn uses `DevicesOf(_checkIn ?? self)` | ONE device path for both modes (ruling 9; E-10) |
| RP-4 | ⭐ **T4's weapon line**: a picked replica shows its kind icon, name and id, plus *"not connected yet ⇒ the crosshair aims it until the replica is heard"*. None picked shows an amber warning, *"Your weapon: none — tick it on the log-in screen"*. Mockup **T4** in the same file | the original T4 line *"the crosshair (no replica connected)"* is the fallback of a HELD replica (TST-16). ⚠ Its unconditional form in `training-self-training.svg` is superseded by this |
| RP-5 | ⭐ the rack and the names come through **`host.Stations`**: `StationDef` gains `Rack` and `ReplicaDef` gains `Name`, both filled by `FileStationCatalog` from the rows it reads | ⛔ no second file reader. ⚠ A cross-lane edit of backend's contract, named in the commit |
| RP-6 | ⭐ the replica kinds get icons in the ONE icon table (`IndicatorIcons`): rifle red, pistol orange, binoculars teal, rangefinder blue | R-4139. The table already holds the area icons |

**Scenarios (R-4277):**
- `tr-mk-debrief`, `tr-mk-debrief-holes` and `tr-mk-watch-replay` tick R-V01 on T1 (a ui row) and then run the real self path.
- `tr-station-screens` stays green with nothing ticked. Its T4 expect, if any, reads the none warning.
- A rail on `DevicesOf` covers the self check-in: a self `CheckInInfo` with R-V01 gives one `DeployDeviceWire` (TkbType 649, Weapon 625).

**✅ AS BUILT `2026-12-02` (ui, task 18; rails `TrainingStationScreensFrameRail.T1b_*` / `T4_WeaponLine_*`, `TheTrainingFlowTests.Flow_SelfRun_*`, `EquipmentRails.TheFileCatalogue_CarriesTheRack_*`; scenarios `tr-mk-debrief`, `-holes`, `tr-mk-watch-replay`):**

| as built | deviation from §19a.3, and why |
|---|---|
| contracts (a cross-lane edit of backend's `Hrot.Training.Contracts`): `StationDef.Rack` (`string[]`, never null) and `ReplicaDef.Name` (`string?`), optional trailing parameters, filled by `EquipmentCatalog.ToStationDef` / `ToReplicaDef` from `StationRow.Rack` / `ReplicaRow.Name` | the mapping lives in `Equipment.cs` (where the row → def conversion is), not in `FileStationCatalog` itself |
| port: `RackItem(Id, Name, Kind)`, `ITrainingStation.Rack` / `Weapon` / `StationId` / `LogIn(id, pin, replicas)` as default interface members; `EditorTrainingStation` builds the rack once per bound station through `TrainingFlow.Catalogue` (= `host.Stations`), skipping inactive or unknown replicas; `Weapon` = the first picked replica | `StationId` is new (the T1 header names the station) |
| flow: `LogIn(id, pin, replicas)` keeps the ids for the session (`PickedReplicas`), the self check-in sends them, `_selfCheckInInfo` keeps the answer and `DevicesOf(_checkIn ?? _selfCheckInInfo)` serves both modes; log-out clears both | — |
| T1: under the PIN a header "What you hold — <station>'s rack", the hint, one row per replica (ImGui checkbox `##ts_rack_<id>`, kind icon in its colour, name, id right-aligned; nothing ticked); the Log in button and the "None ticked …" note sit under the last row; T4: the weapon line in its two states; `IndicatorIcons`: `rifle` red · `pistol` orange · `rangefinder` blue (binoculars teal was there); `Fa.Gun` and `Fa.RulerHorizontal` added | the rack column is 380 px wide (the fields stay 280): a name such as "Binoculars 2 (virtual, preset 10x)" and its id must share a row. The rail font draws `—` and `⇒` as `?`; the editor font has them |
| ⭐ also built (found by the scenarios): a T3 row's ImGui id is `##ts_step_<stepId>` (was `##ts_step<k>`, the row's position — the recommender's order moves rows); a scenario names the row through its child window: `##mt_training_station/##ts_steps/##ts_step_MK-2`; the debrief controller's items sit in `##ts_debrief_body` | the old position ids were silently ignored by every earlier scenario (the default selection hid it) |

### 19a.4 SELF-TRAINING STAYS IN THE EDITOR — a DEMONSTRATOR, no Player path *(ui, `2026-12-02`; CE-4812; 🔒 user ruling R-1059)*

> 🔒 **User, `2026-12-02`, verbatim:** *"Instead of creating an all-in-one player executable, we can keep the all-in-one editor mode which is already existing, and we just might run it in a special player mode."* · *"This is more like a demo of self-training, which can very well run in the editor environment only. So we do not need to be going to the production stage with the self-training."* · *"I would keep it in the editor, even with some kind of side effects for simplicity. As a demonstrator, it would be okay."*

| # | decision | why |
|---|---|---|
| PS-0 | ⭐⭐⭐ **self-training runs in the EDITOR only.** No Player executable, no remote station, no new protocol. The editor already IS T-29's all-in-one lane (the station, its sim and the flow in one process, the station its own master) | 🔒 user (R-1059). ⭐ Measured `2026-12-02`: every dependency of the flow is in that process (the training host, the deploy server and its gate, the master load); a Player replica lacks `DeployRole`, `SpawnArea`, `EpisodeTag` and `EvaluationClose`; a Player cannot reach the service (no client, no URL, the HTTP host binds `localhost`) |
| PS-1 | ⭐ **nothing is built for it now.** The editor's Run ▸ Self-training already demonstrates the whole path, proven by `tr-station-screens`, `tr-station-screens-bad-pin`, `tr-nav-hud`, `tr-watch-replay`, `tr-mk-debrief`, `tr-mk-debrief-holes` and `tr-mk-watch-replay` | the demonstrator exists |
| PS-2 | ⏳ **OPTIONAL, only if asked: a "Trainee" perspective** that hides the authoring windows, for a cleaner demo. Side effects are acceptable (R-1059) | 🔒 user: *"maybe the player self-training mode would be just another perspective of the editor. I don't know."* ⇒ not built until asked |
| PS-3 | ⭐ **the shared-world, many-trainees form stays LATER** (T-39 / §20.6). The findings an independent review made for a Player in a shared cluster are kept in the HISTORY below for that day | the measurements are not wasted |

**Findings that outlive this section** (each filed):
- `AimedShot` does not reach other nodes: [NOTE_Ui_To_Backend_AimedShot_In_The_Cluster.md](../../blueprints/batches/NOTE_Ui_To_Backend_AimedShot_In_The_Cluster.md) (T-83).
- The verify run reads the sim world from the UI thread: CE-6507 / CE-3517.
- The composed training host's forwarder drops the long-poll cursor and the tokens; the data design claims `TraineeOf` / `EpisodeTag` replicate, but no translator exists: [NOTE_Ui_To_Backend_Training_Forwarder_And_Replication_Claims.md](../../blueprints/batches/NOTE_Ui_To_Backend_Training_Forwarder_And_Replication_Claims.md).

### 19a.5 START SELF-TRAINING from the idle Start surface — T-28 built at last, READY-TO-BUILD *(ui, `2026-12-02`; CE-4814 S-1, [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_UI_Self_Training_Start.md))*

> 🔒 **User, `2026-12-02`:** *"yes, give ui the menu entry. It should be on the main menu which is shown in the middle of the screen in idle."*

**INVENTORY (§19a.5):**
- grep:
  - The Start surface draws every menu item registered with `allowedInIdle: true` as an action button (`Fdp.Presentation/ImGui/WindowManager/StartSurfaceWindow.cs:68, :76-83`). The precedent is `ScenarioMenuCommands.RegisterCommand(…, allowedInIdle: true)` with `dynamicDisplayName: Unavailable(…)` for the greyed reason (`Hrot.Editor.AiShared/Scenarios/ScenarioMenuCommands.cs:195-215`).
  - The ONE bind path is `TrainingSeats.Bind(n, id)` then `FlowOf(n)` (`Hrot.Editor/Director/TrainingSeats.cs:42, :62`). `POST /training/station` is a guard plus those two calls (`DebugApiService.Training.cs:115-118, :174-177`).
  - Seat 1's flow existing ⇒ `TrainingStationScreens.Visible` draws T1 full-screen (`TrainingStationScreens.cs:92-100`; `EditorSubsystem.TrainingStationOfSeat1`).
  - The real Start surface was measured from `TheStartScreenOnTheRealEditorTests` (`u1-start-real-editor-x1.0.png`, `2026-12-02`): actions Open scenario… · New scenario… · Load checkpoint… · Open recording… · Close · Exit · About, plus Recent.
  - The stations are `training/stations.json`: `desk-01`, `desk-02` (`selfTraining` + `instructorLed`), and `cabin-1`.
- Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class SelfTrainingCommand { <<NEW, registered by EditorSubsystem beside the scenario commands>> id training.self · "Self-training…" · menu File/Self-training… (as built) · allowedInIdle · greyed "no training host" when there is none }
  class StationPick { <<NEW, pure>> Desk(stations, editorNode) → the selfTraining, non-cabin row whose node is this editor's, else the first }
  class TrainingSeats { <<existing>> Bind(n, id) · FlowOf(n) — THE bind path }
  class DebugApiService { <<existing>> POST /training/station → the same Bind + FlowOf }
  class StartSurfaceWindow { <<existing>> draws every allowedInIdle item as a button }
  class TrainingStationScreens { <<existing>> T1 while seat 1 is Idle (self) }
  SelfTrainingCommand ..> StationPick
  SelfTrainingCommand ..> TrainingSeats : Bind(1, desk) · FlowOf(1)
  DebugApiService ..> TrainingSeats : the same two calls
  StartSurfaceWindow ..> SelfTrainingCommand : a button
  TrainingStationScreens ..> TrainingSeats : seat 1's flow exists
```

*What the picture shows: the button adds NO new path. It is the debug route's two calls behind a menu command, and the Start surface already draws any command so registered.*

```mermaid
sequenceDiagram
  participant U as user (idle editor)
  participant S as Start surface
  participant C as SelfTrainingCommand
  participant T as TrainingSeats
  participant P as T1 page
  U->>S: click Self-training…
  S->>C: Invoke
  C->>T: Bind(1, StationPick.Desk(...)) · FlowOf(1)
  T-->>P: seat 1's flow exists ⇒ T1 drawn full-screen (the Start surface yields)
  U->>P: log in · choose · Start ⇒ the flow loads the step's scenario itself (LiveLoadIntent)
  U->>P: … close the debrief · log out
  P-->>S: the flow back to Idle, nothing loaded ⇒ the Start surface again
```

```mermaid
graph TD
  ES[EditorSubsystem — registers the command with the scenario commands] --> GM[GlobalMenu: File/Self-training… (as built; was Run/…), allowedInIdle]
  GM --> SS[StartSurfaceWindow — idle]
  GM --> MB[the main menu bar Run menu — also reachable while a scenario is loaded]
  SS -->|click| CMD[SelfTrainingCommand]
  CMD --> TS[TrainingSeats seat 1]
```

| # | decision | why |
|---|---|---|
| ST-1 | ⭐⭐ **ONE command, `Self-training…`** (id `training.self`, menu `Run/Self-training…`, **`allowedInIdle: true`**), registered INSIDE the shared `ScenarioMenuCommands.Register` as an optional `startSelfTraining` delegate (§19a.6 RV-7): the editor passes it (→ `TrainingSeats.Bind(1, desk)` then `FlowOf(1)`, the debug route's two calls); a host passing none shows it greyed with its reason. ⛔ No second bind path, no second registration | the handoff; ruling 9; every Start surface by construction |
| ST-2 | ⭐ **the desk:** the `selfTraining` station (not a cabin) whose `node` is this editor's node name, else the FIRST such desk (desk-01). The tooltip names it. ⛔ No chooser | a demonstrator (R-1059); one desk is all the demo needs |
| ST-3 | ⭐ **greyed with its reason** when there is no training host: the `Unavailable` pattern of Load / New scenario… | the Start surface's existing look |
| ST-4 | ⭐ **the look:** the person-rifle icon in blue (as T1), placed after *Open recording…*. Mockup `mockups/training-start-self-training.svg` (generator `scripts/gen-training-start-mockup.py`). Only the button and its tooltip are specified; the rest is context (R-4151) | R-4138 / R-4143 |
| ST-6 | ⭐⭐ **the way BACK: T1 carries `Close the station`** (bottom-left, mockup T1b in `mockups/training-rack-pick.svg`). It closes seat 1 (a new `TrainingSeats.Close(n)`: that seat's flow and seat disposed, its gate binding dropped — the one-seat half of `Reset`, which then reuses it). With no flow, T1 stops drawing ⇒ the Start surface. ⭐ Log-OUT keeps returning to T1 (the desk waits for its next trainee) | 📐 measured by `tr-start-self-training` (`0f1acf6f03`): after log-out seat 1's flow still exists ⇒ T1 redraws (`TrainingStationScreens.cs:103`), and nothing on T1 led back ⇒ a trap, also BEFORE a log-in (a mistaken click). ⇒ the handoff's "log out ⇒ the Start surface" is met as "log out ⇒ T1; Close the station ⇒ the Start surface" |
| ST-5 | ⚠ **to verify, not assume:** (a) Start from a truly IDLE editor (nothing loaded) loads the step's scenario by itself (`TrainingFlow.cs` ~:354); (b) log-out after a run returns the editor to the Start surface; (c) the verify run can REACH Idle: close its loaded scenario through the Start surface's own *Close* or a ui row, and keep observing. ⛔ If any of these fails, it is a FINDING (report it; extend the runner / the grammar as its own item), never papered over | the handoff's own instruction |

**AS-BUILT (CE-4814 S-1, `2026-12-02`) — three deviations, prior text SUPERSEDED:**
- ⛔ **SUPERSEDED (ST-1 / ST-4 path): `Run/Self-training…`.** 📐 Measured: the Start surface draws its buttons in MENU-BAR order and *Run* comes after *File*, so a `Run/…` item drew AFTER *Exit* / *About*, not after *Open recording…* as the mockup specifies. ⭐ **As built: `File/Self-training…`** (`FileMenuLayout.SelfTraining`, ranked right after *Open Exercise Recording…*, drawn **only while the cluster is Idle** — a loaded scenario's File menu is unchanged). Registered by the shared `ScenarioMenuCommands.Register` (`startSelfTraining`, `selfTrainingDisabledReason`, `selfTrainingDeskLabel`); the editor passes `TrainingSeats.Bind(1, desk.Id)` + `FlowOf(1)` (`EditorSubsystem.SelfTrainingDesk`, the desk by the pure `StationPick.Desk`).
- ⭐ **The tooltip on an ENABLED Start button is new machinery** (the surface showed a tooltip only for a disabled one): `MenuItemNode.Tooltip` → `IdleAction.Tooltip` → `StartButton.Tip`, set through `MenuCommandAdapter.Register(…, tooltip:)`; read when drawn (the host may not exist at registration). Text: *Start a self-training at desk-01* + *Training room — desk 1 (training/stations.json)*.
- ⭐ **The glyph colour:** `StartSurfaceWindow.GlyphColour` — blue for `training.self`, grey for every other action.
- ✅ **ST-5 MEASURED (`2026-12-03`, scenario `tr-start-self-training`).** (c) had FAILED first — no `ui` row could return a windowed run to Idle (the File popup `##Menu_00` is not a nameable window) — ⇒ ⭐ **a new `ui` row `{"command": "<shell command id>"}`** (`ScenarioChecks.UiActionOf`, `DebugApiService.RunUiAction` → `CommandUi` → the very `InvokeEditorCommand` the `POST /editor/commands/{id}/invoke` route runs; unknown id ⇒ refused naming it, DISABLED ⇒ its reason). `scenario.close` takes the run to Idle (`Perspective Scenario → Start`) and **the verify run keeps observing** (rows judged at 57 s and 90 s). **(a) ✅** from a truly Idle editor the click binds desk-01, T1 draws, and the typed log-in → N-1 → Start loads the step by itself and reaches `running` (21.3 s). **(b) ⚠ NOT as the design assumed:** after the run, the debrief close and the log-out the flow is `idle` (measured), but seat 1's flow still EXISTS and `TrainingStationScreens.Visible` is true for an Idle, non-instructor flow (`TrainingStationScreens.cs:103`) ⇒ the editor shows the **T1 log-in page, not the Start surface**. The Start surface returns only when no flow is drawn; not pixel-measured, derived from that rule + the measured flow state.

- ✅ **ST-6 AS-BUILT (CE-4814, `2026-12-03`).** `TrainingSeats.Close(n)` (flow + seat disposed, gate binding dropped; no-op when absent) and `Reset` loops over it. Port `ITrainingStation.CloseStation()` (default member: refused "this station cannot be closed here"); `EditorTrainingStation` refuses while a run is active (Loading / WaitingLive / Spawning / Running / Saving / Debriefing, **plus Unloading and OnSite** — a deviation from the six named: closing mid-unload or on an instructor-led site would dispose a flow still owning a loaded scenario), else `seats.Close(n)`, posted to the sim thread when staged. T1 draws `##ts_close_station` (170 x 28, 14 px from the left and 18 px from the bottom, grey `Fa.RightFromBracket` — the repo's sign-out glyph, `f08b`; the mockup's `f2f5` is its FA6 twin) whenever it draws; a refusal shows in the error box; `Probe.CloseStationButton`. Proof: `tr-start-self-training` (log-out ⇒ T1 idle · close ⇒ `flow(1).state` null · the Start surface's *Self-training…* clicked again ⇒ idle — the click itself proves the Start surface draws, no new cue needed · closing before a log-in goes back too) and the rails `TrainingStationScreensFrameRail.T1_CloseTheStation_*`, `TheTrainingSeatsTests.Close_*`, `TheTrainingFlowTests.Station_Port_CloseStation_*`.

**Scenario (R-4277) — BUILT as `tr-start-self-training` (the log-out row ends at the flow `idle`, not the Start surface — ST-5 (b)):**
- `tr-start-self-training` (windowed ui rows): reach Idle; from the Start surface click **Self-training…** ⇒ T1 shows; log in `DEV-001` / `000000` (tick R-V01 only if a step needs it; N-1 does not); choose N-1 (`##ts_step_N-1`); Start; give up; close the debrief ⇒ the step list; log out ⇒ the Start surface again.
- Expect rows: `flow(1).state` along the way; the Start surface's button present and enabled.

Frame rail: the Start surface with the new button against the mockup (`TheStartScreenOnTheRealEditorTests`' frame, extended); the existing Start-surface rails unchanged.

### 19a.6 SELF-TRAINING ON THE CGF BRAIN NODE — ONE training composition, ONE station bundle, BUILT (`2026-12-03`; the proof 7/7 — see C-3) *(ui, `2026-12-02`; CE-4815, [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_UI_Self_Training_On_The_CGF_Node.md); 🔒 R-4310 refining R-1059; items C-1…C-4 approved)*

> 🔒 **User, `2026-12-02`:** *"It should work also in the situation when the brain node and muscle node are not all in one, but two separated processes. In such a case, the self-training is controlled from the brain node."* · *"we always keep and try to maintain the direction that the bootstrap process is unified and shared"*

**INVENTORY (§19a.6)** (two read-only sweeps plus spot checks, `2026-12-02`):
- Graph: `search_graph .*UiBundle.*` found 1 interface (`IUiBundle`) and 2 classes (`UiBundleHost`, `UiBundleContext`). `search_graph .*(TrainingComposition|TrainingStationBundle).*` found 0.
- **Two training compositions:**
  - CGF: `CgfTraining.Compose` (`Hrot.CGF/CgfTraining.cs:26-36`) builds the host, gate, HTTP host and server pack (`:39-40`).
  - The editor builds the same inline: the gate at `EditorSubsystem.cs:1659-1668`, the slot at `:1923-1924`, the HTTP host at `:1926-1927`.
  - The gate's station-id lookup, `ValidateParams`, `CloseEvaluation` and the HTTP start are identical. They differ in HostRole (`"editor"` default vs `"cgf"`), the per-verify-run `TrainingHostSlot` (editor only, `Director/TrainingCue.cs:295-330`), the spool (editor only, `:477-488`) and the server pack (`local: true` vs DDS + election, `GameplayServerPack.cs:80-82`).
- **The station is wired inline in the editor only:**
  - seats, flow env, station port, end owner (`EditorSubsystem.cs:472-515`);
  - screens (`:6276`);
  - the seats' tick (`:3393`);
  - the `/training/*` routes through `DebugApiService`'s editor constructor (`DebugApiService.cs:621-627`, passed at `EditorSubsystem.cs:2032-2033`).
  - The cluster API host builds `DebugApiService` WITHOUT training (`Program.cs:553-563`), so every `/training/*` route on a CGF node answers 404 (`DebugApiService.Training.cs:23,30`).
- **The bundle seam:** `IUiBundle { Name; RegisterInto(UiBundleContext) }`; the context offers `Windows`, `Menu`, `Toolbar`, `StatusBar`, `RegisterFrameOverlay` (`Fdp.Presentation/ImGui/IUiBundle.cs:36-88`). Each bundle takes its own host-services record (`RulesHostServices`, `RuleEditorServicesFactory.cs:16-41`). The §3.2 constraint: no module, system, translator or participant. `RulesBundle` is composed by both hosts (`EditorSubsystem.cs:5858-5883`, `CgfSubsystem.cs:1341-1364`).
- **Every station dependency has a CGF equivalent except four:**
  - recording file: `NodeBootstrapper.RecordReplayController` exists but is private in CGF;
  - staged posting: CGF is not staged ⇒ null;
  - the spool;
  - **the seat's server end**: `LocalSeat` reads the in-process `LocalGameplayHub` (`LocalSeat.cs:29`), which only a `local: true` server pack serves, and CGF's is DDS.
- `IGameplayWire` is 8 members: 4 server ends, 4 player ends (`GameplayWireContracts.cs`). The processor takes exactly ONE wire (`GameplayServerPack.cs:62-70`).
- **The multi-process run:** there is no brain / muscle mode. The legal split is `--mode orchestrator,cgf` (windowed, the Brain) plus `--mode simhost --headless` (the MuscleGround) (`HrotRunnerConfiguration.cs:442-445`; `DESIGN_Node_Roles_And_Policies.md:134-135, 362-363`). The precedent harness is `scripts/multiplayer-cycle.py` (stdlib, its own processes and Xvfb, PASS/FAIL per step, 91 s).
- ⚠ Runbook rot: `RUNBOOK_Cluster_Debugging_Over_Http.md` §1.0 / §1.2 name an `ig` mode that the runner rejects (`HrotRunnerConfiguration.cs:435`). Fixed in C-4.
- Coverage could not be checked.

| the design rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| one place a thing is composed | ⛔ two training compositions; the station editor-only | ✅ ruling 9; Subsystem Composition §2.1 / §3.3 ("a host composes a LIST"); 🔒 user (above) |
| a remote station's 3 blockers (§19a.4 HISTORY) do not apply | ✅ here the screens, the flow and the world are IN the brain process (CGF loads the scenario, runs the brains, owns the host) | ✅ R-4310 "controlled from the brain node" |
| a bundle composes UI only | ✅ `IUiBundle.cs:20-29` | ✅ §3.2 |
| a CGF seat needs a server end in its own process | ⛔ CGF's pack is DDS-only, and `LocalSeat` reads only the hub | ⛔ searched `docs/`, none found ⇒ CF-4 below |

**The proven solution for the class:** *composition root + plug-in modules.* One factory composes a service graph from a host's options, and each host passes its own; the UI half is a list of bundles. Adopted because the repo already has both halves (`SharedApplicationBootstrapper` for the node, `IUiBundle` for the UI) and the divergence is that training never joined them.

```mermaid
classDiagram
  direction LR
  class TrainingComposition { <<NEW, Hrot.Training.Station>> Compose(TrainingCompositionOptions) → Host · Gate · Http? · ServerPack(local | election) · Dispose ; options: HostRole · NasRoot · NodeId + NodeName · Registry() · PerRunSlot? (the editor's) }
  class TrainingHostSlot { <<MOVED Hrot.Editor → Hrot.Training.Station>> the per-verify-run host — an OPTION of the composition }
  class TrainingStationBundle { <<NEW IUiBundle, Hrot.Training.Station>> RegisterInto: the Self-training… command (CE-4814) · TrainingStationScreens · the end owner · the seats' tick (frame overlay) }
  class TrainingStationServices { <<NEW record, the bundle's deps>> World · EntityMap · Geo · NodeId · Gate · ClusterView · MasterControl · Training (host / service) · TimeTransport · RecordingFile? · Post? · DebriefBody }
  class TrainingSeats { <<MOVED>> }
  class TrainingFlow { <<MOVED>> }
  class StationSession { <<MOVED, was EditorTrainingStation (Roslyn rename)>> }
  class JoinedGameplayWire { <<NEW Hrot.Gameplay>> a server wire over DDS + the node's LocalGameplayHub: requests from both, status / offers / slots to both }
  class CgfTraining { <<RETIRED → TrainingComposition>> }
  class EditorSubsystem { <<existing>> composes the bundle; keeps NO training construction }
  class CgfSubsystem { <<existing>> composes the bundle when windowed }
  class DebugApiService { <<existing>> /training/* fed from the host's ITrainingStationHost (editor AND cluster constructor) }
  TrainingComposition --> TrainingHostSlot : optional
  TrainingStationBundle --> TrainingStationServices
  TrainingStationBundle --> TrainingSeats
  TrainingSeats --> TrainingFlow
  TrainingStationBundle --> StationSession
  EditorSubsystem ..> TrainingComposition
  CgfSubsystem ..> TrainingComposition
  EditorSubsystem ..> TrainingStationBundle
  CgfSubsystem ..> TrainingStationBundle
  TrainingComposition ..> JoinedGameplayWire : CGF — a DDS server that also hosts local seats
  DebugApiService ..> TrainingSeats
```

*What the picture shows that prose hid:*
- Everything training-specific moves into ONE assembly that both hosts reference. Each host keeps only the deps it passes.
- The ONLY new runtime piece is the joined wire. It is what lets a DDS deploy server also serve the seat in its own process; without it, a CGF station spawns nothing.

```mermaid
sequenceDiagram
  participant O as orchestrator (process A)
  participant C as CGF brain with UI (process A)
  participant M as SimHost muscle (process B)
  participant H as proof script / trainee
  H->>C: POST /training/station {n:1,id:desk-01} (or click Self-training…)
  C->>C: TrainingStationBundle: Bind(1, desk) · FlowOf(1) ⇒ T1
  H->>C: login · choose N-1 · start
  C->>O: LiveLoadIntent (MasterControl over the bus)
  O-->>C: Live (and M loads its half)
  C->>C: seat 1 RequestTraining over the JOINED wire ⇒ the deploy server (same node) spawns + possesses
  M-->>C: the man's kinematics (owned by M) replicate
  H->>C: give up / finish · closeDebrief
  C->>C: verdict judged (rules on C's world) · attempt recorded ONCE via the host
  H->>C: GET /training/store/... ⇒ the machine verdict
```

```mermaid
graph TD
  subgraph A["process A — orchestrator,cgf (windowed)"]
    CB[CgfNodeBootstrapper] -->|TrainingComposition: host + gate + http + server pack on the JOINED wire| GS[deploy server]
    CS[CgfSubsystem.RegisterWindows] -->|UiBundleHost.Compose| TB[TrainingStationBundle]
    TB -->|frame overlay, every frame| SEATS[TrainingSeats.Tick]
    TB --> SCR[TrainingStationScreens + Self-training…]
    API[ClusterRunner debug API] -->|ITrainingStationHost| SEATS
  end
  subgraph E["the editor (all-in-one, unchanged behaviour)"]
    EB[EditorNodeBootstrapper] -->|TrainingComposition: per-run slot option, local server pack| EGS[deploy server]
    ES[EditorSubsystem] -->|UiBundleHost.Compose| ETB[TrainingStationBundle]
    ETB -->|PostToSim when staged| ESEATS[TrainingSeats.Tick]
  end
  subgraph B["process B — simhost --headless (muscle)"]
    SIM[the man's kinematics]
  end
  HEADLESS[a HEADLESS CGF]:::dead -.->|RegisterWindows returns early: no bundle, no station| TB
  classDef dead stroke:#c33,stroke-dasharray:4
```

*Who ticks the seats each frame: the bundle's frame overlay on the UI thread, or the editor's sim thread when staged (`Post`). A HEADLESS CGF composes no bundle, so it gets no station. That is right: self-training is controlled from a brain node WITH its UI (R-4310).*

| # | decision | why |
|---|---|---|
| CF-1 (C-1) | ⭐⭐⭐ **`TrainingComposition`** in a NEW `Hrot.Training.Station` assembly (refs: Training, Training.Http, Gameplay, AI.Behaviors, Presentation). It REPLACES `CgfTraining` and the editor's inline copy. Its options are HostRole, the per-run slot, local / DDS, NodeId and NodeName. `new TrainingGate(` remains at ONE production site | handoff C-1. ⛔ Rejected: `Hrot.CGF` as the home (the editor would compose "CGF" code; CGF must not hold editor-shared station UI) |
| CF-2 (C-2) | ⭐⭐⭐ **`TrainingStationBundle : IUiBundle`** with its deps record `TrainingStationServices`. It MOVES `TrainingSeats`, `TrainingFlow` and `EditorTrainingStation` (renamed `StationSession` with Roslyn) into `Hrot.Training.Station`. It registers the screens, the end owner, CE-4814's `Self-training…` command and the seats' tick (frame overlay, or `Post` when staged). NO module or system (§3.2). The flow's one CGF call (`TrainingFlow.Episodes.cs:306`) becomes an env `Func` | handoff C-2; ⛔ no `if (host == …)` (ruling 58): each host passes its deps |
| CF-3 | ⭐⭐ **the `/training/*` routes:** a small `ITrainingStationHost { Host; Seats }` that both hosts expose. `DebugApiService` gets it in its editor AND cluster constructors, and the cluster composition (`Program.cs:553`) finds it on the CGF subsystem | ⭐ a bundle cannot register routes (§3.2); the routes stay in ONE place |
| CF-4 | ⭐⭐ **`JoinedGameplayWire`** (Hrot.Gameplay): a server wire over DDS + the node's `LocalGameplayHub`. CGF uses it when it hosts the station bundle, so its own seat 1 reaches its own deploy server in-process, and remote clients still reach it over DDS | ⛔ Rejected: a DDS-loopback seat (a second transport path for the node's own seat) and a second deploy server (two servers break the election). ⚠ Cross-lane (`Hrot.Gameplay`), named in the commit |
| CF-5 | ⭐ **HostRole stays per host** (`"editor"` / `"cgf"`) as a parameter; the run key `<runId>@<role>` keeps telling the hosts apart | the handoff: "`HostRole` a parameter" |
| CF-6 | ⭐ **the spool** joins the composition as an option (the editor's today). CGF uses it too: a brain node's attempts must survive a service outage the same way | one implementation |
| CF-7 | ⭐ **the recording file:** CGF exposes its `NodeBootstrapper.RecordReplayController` (now private) as the env's `RecordingFile` | Watch replay needs it |
| CF-8 (C-3) | ⭐⭐ **the proof is a checked-in script, `scripts/tr-cgf-self-training.py`** (the `multiplayer-cycle.py` precedent): a fresh `FDP_STAGING_ROOT`; process A `--mode orchestrator,cgf` windowed under Xvfb with `HROT_DEBUG_API_PORT`; process B `--mode simhost --headless --no-wait`; it drives the `/training/*` routes on A; the verdict is machine-read — the attempt recorded ONCE (`/training/store/...`), N-2 unlocked, the man's kinematics owner = B's node id (`/entities/{id}/ownership` on both). Exit 0 / 1 | ⛔ Rejected: extending the scenario runner to multi-process (§11.2, designed, no code; the far larger cost) |
| CF-9 | ⚠ **to measure while building, each a STOP-and-report if it fails:** (a) how the trainee walks N-1's checkpoints over HTTP (the editor's scripted walk is editor-only; `POST /entities/{id}/control` per the runbook §6.1); (b) a load sent from the CGF bus reaches the orchestrator in the same process; (c) the CGF wins the deploy-server election | measured unknowns, never assumed |

**⭐⭐ THE INDEPENDENT REVIEW, FOLDED IN (`2026-12-02`: 2 blockers, 4 major, 3 minor, each verified). These rows WIN over CF-1…CF-9 where they differ:**

| # | finding | the revision |
|---|---|---|
| RV-1 | ⛔ BLOCKER: seats in a UI bundle break the HEADLESS editor. About 38 `tr-*` scenarios run `--headless`; no window ⇒ no `RegisterWindows` ⇒ no frame overlay (`Program.cs:582-583`, `WindowManager.cs:914`) | ⭐⭐ the station CORE (`TrainingStationCore`: seats, flow env, the routes' host, the end owner) is NON-UI. Each host composes it with its training composition and ticks it in its OWN `Update` (the editor: `PostToSim` when staged, as today `:3393`; CGF: `CgfSubsystem.Update`). `TrainingStationBundle` keeps ONLY the screens (`TrainingStationScreens.Register`) and reads the core through its deps |
| RV-2 | ⛔ BLOCKER: a CGF that is NOT the elected deploy server: its seat, gate bind and "server always exists" (`LocalSeat.cs:29-33`, `TrainingSeats.cs:46`) are node-local, and the flow would wait forever | ⭐⭐ **scope: the station runs on the ELECTED deploy-server brain node.** `Self-training…` is greyed elsewhere, with the reason ("this brain node is not the cluster's deploy server"). On the elected node the server is in-process, so the joined wire suffices. ✅ DECIDED `2026-12-03` (user, R-1060): A |
| RV-3 | MAJOR: CGF never passes the station flow to `RulesBundle` (`CgfSubsystem.cs:1341-1364`), the silent-default pattern | CGF passes `StationFlow`; a forwarding rail asserts it on the constructed bundle |
| RV-4 | MAJOR: a threaded CGF (`HROT_THREADED_KERNEL=3`) shows no windows (`SubsystemOrchestrator.cs:281`) | RV-1 removes the tick race. ⚠ Stated LIMIT: a threaded CGF has no station screens (and no other windows) |
| RV-5 | MAJOR: "the joined wire when it hosts the bundle" is a host branch, and too late (the server pack is built at bootstrap, `CgfNodeBootstrapper.cs:198`) | CGF ALWAYS uses the joined wire; an unused hub costs nothing |
| RV-6 | MAJOR: a mid-run deployed man's kinematics on the SEPARATE muscle process has no precedent (`multiplayer-cycle.py` runs the fused `-m server`) | CF-9(d): measured by the proof; a STOP-and-report if it fails |
| RV-7 | MINOR: a bundle context has no command registry | the `Self-training…` command is an optional parameter of the SHARED `ScenarioMenuCommands.Register` that the editor, CGF and the orchestrator already call (`EditorSubsystem.cs:5095`, `CgfSubsystem.cs:2470`, `OrchestratorSubsystem.cs:340`). A host that passes none shows it greyed with its reason ⇒ every Start surface has it by construction. ⭐ CE-4814 S-1 is BUILT there from the start |
| RV-8 | MINOR: the new assembly is optional (`Hrot.Editor` refs `Hrot.CGF`) | kept: `Hrot.Training.Station` holds shared training code, not CGF code; no cycle (verified) |
| RV-9 | MINOR: the runbook rot is wider | C-4 fixes `ig`, `excon` and `all`'s roster in §1.0 / §1.2 |

- ✅ **C-1 AS BUILT (`2026-12-03`, CE-4815).** New assembly `Hrot.Training.Station` (`Hrot/Subsystems/Training/`, net8.0; refs Training · Contracts · Http · Gameplay · AI.Behaviors · Fdp.Toolkits; ⛔ never Editor / CGF; in `HROT.sln`). `TrainingComposition` has **two phases** — a deviation from "one `Compose`" forced by the editor's build order: `Create(options)` builds the gate (it resolves the host per request through `CurrentHost`), `Start()` builds the host, the optional `TrainingHostSlot` and the opt-in HTTP host once the content seed has run; `Compose` = both (CGF). Options: `HostRole` · `NasRoot` · `NodeId` + `NodeName` (Func) · `Registry` (Func) · `PerRunSlot` · `HttpPort` / `WebRoot` / `RepoRoot` · `SpoolFolder(inRun)` (CF-6: the editor's spool moved in; CGF passes none until C-2) · `ServerPack(election, creation, local)`. `TrainingHostSlot` moved out of `TrainingCue.cs` into the new assembly (namespace `Hrot.Training.Station`). `CgfTraining` is deleted; `CgfNodeBootstrapper.Training(context)` returns the composition (HostRole `"cgf"`, DDS + election, unchanged). The editor builds the gate in `Initialize` (before the bootstrap, `EditorNodeBootstrapper.Training` set) and calls `Start()` in section 8b. `new TrainingGate(` has ONE production site (`TrainingComposition.cs`), pinned by `CgfTrainingRails.TheTrainingGate_IsConstructedInOnePlace_TheComposition`; the editor's forwarding rail `TheTrainingRoutesTests.EditorDeployServerAsksItsTrainingService` asserts the pack's gate is the composition's.

- ✅ **C-2a AS BUILT (`2026-12-03`, CE-4815).** MOVED (`git mv`, namespace `Hrot.Training.Station`) from `Hrot.Editor/Director`: `TrainingFlow` (+ `.Episodes`), `TrainingSeats`, `StationPick`, and `EditorTrainingStation` — the type renamed **`StationSession`** with Roslyn (preview ⇒ apply; 3 files touched). NEW: **`TrainingStationCore`** (non-UI: `Seats`, `StationOf1()`, `EndOwner()` = the old `SelfTrainingStationFlow`, `Tick(dt)`, the three `Self-training…` delegates `StartSelfTraining` / `SelfTrainingDisabledReason` / `SelfTrainingDeskLabel`, and `ITrainingStationHost { Host; Seats }`), its deps record **`TrainingStationServices`** (every member a `Func`; `Staged` + `PostToSim` instead of a nullable `Post`, so a host that learns it is staged late still posts), and **`TrainingStationBundle : IUiBundle`** — `RegisterInto` registers ONLY `TrainingStationScreens` (a windowed host; a headless one registers no windows, so no screens, but composes the core). The editor builds the record in ONE place (`EditorSubsystem.BuildTrainingCore`), ticks the core from `Update` (`_trainingCore?.Tick`), and composes the bundle at the same spot the screens were registered. The flow's one CGF call became **`TrainingFlowEnv.CourseInstanceGone`** (the editor passes `CgfEpisodeLoadHandler.FindCourseInstance(world, id).IsNull`; ⭐ null = never gone ⇒ the attempt keeps waiting for his member instance — no Abort without proof). `Hrot.Training.Station` now also references `Hrot.Presentation` (the ports) and gives `Hrot.Editor.Tests` `InternalsVisibleTo` (the flow's internal helpers). The routes still take `training:` / `trainingSeats:` from the core. Rails: `TheTrainingStationIsComposedOnceTests` (the constructed windowed editor composes the bundle over its ONE core) and `TheEditorBuildsNoStationItselfTests` (source: no `new TrainingSeats(` / `new StationSession(` / `TrainingStationScreens.Register(` left in `EditorSubsystem`).

- ✅ **C-2b AS BUILT (`2026-12-03`, CE-4815).** The CGF brain node composes the SAME station: `CgfSubsystem.BuildTrainingCore` builds ONE `TrainingStationServices` from `_context` (world / map / geo / node id / `ClusterSlave.View` / `OrchestrationBusMasterControl` over `_context.EventBus` — the same class `Via` wraps), the C-1 composition's gate, host and **spooled service** (CGF now has a spool: `…/nodes/node-N/training-spool/own`, CF-6), `_clusterTimeAdapter`, `CgfNodeBootstrapper.RecordReplayController` (CF-7, now public), `_context.PresentationWorld` and `_rulesBundle.TraineeDebrief`; `Staged = false`. ⭐ It ticks in `Update`'s **`beforeKernel`** — inside `_context.Tick`, i.e. on the thread that runs the node frame, threaded or not (RV-4's limit — no screens — is only about windows). `TrainingStationBundle` is composed in `RegisterWindows` beside `RulesBundle`; ⭐ a HEADLESS CGF registers no windows ⇒ it has the core (routes, tick) and **no screens**. RV-3: CGF's `RulesHostServices` passes `StationFlow: () => TrainingCore?.EndOwner()` (`RulesBundle.PassesStationFlow` is the rail's read). RV-7 / RV-2: CGF passes the core's three `Self-training…` delegates to `ScenarioMenuCommands.Register`; the command is greyed with *"this brain node is not the cluster's deploy server"* until `GameplayServerPack.Processor.IsServer` (the processor's last election, re-read ≈ 1 s) is true — ⚠ it reads false for the first frames after boot too. CF-4 / RV-5: **`JoinedGameplayWire`** (`Hrot.Gameplay`): `Requests` and `SlotReader` read DDS + hub, `Status` / `Offers` / `SlotWriter` write both, the player ends are null, a side with no ends leaves the other alone; `GameplayServerPack(joined: true)` (mutually exclusive with `local`) and `TrainingComposition.ServerPack(…, joined:)`; `CgfNodeBootstrapper` ALWAYS asks for it. CF-3: `IProvidesTrainingStation` (implemented by `CgfSubsystem`) + `ClusterDebugApiComposition.TrainingStation`; the cluster `DebugApiService` constructor gained `training:` / `trainingSeats:` and `Program.cs` passes the found host's — the editor's path is unchanged. Rails: `TheCgfComposesTheTrainingStationTests` (core + bundle + `PassesStationFlow` + the joined wire on the constructed windowed CGF; the elected / not-elected greyed state), `JoinedGameplayWireTests`.

- ✅ **`2026-12-03` 12:00 — 7/7 (`e9ff2eb67a`): line (iii) WAS a script bug, not a finding** (backend measured it, [NOTE](../../blueprints/batches/NOTE_Backend_To_Ui_Deployed_Man_IS_Handed_To_The_Muscle.md)): ownership is per DESCRIPTOR, and `primaryOwnerId` is the MASTER descriptor's owner — the creator (the brain) by design; the man's kinematics are `dtWorldPos` (descriptorTypeId 2), owned by B (node 1) after the auto-takeover. The script now reads that descriptor's owner ⇒ `{'A': 1, 'B': 1}`. ⛔ The (iii) analysis below ("the man is NOT owned by the SimHost", the `SpawnerOf` cause) is SUPERSEDED. · was 🟡 **C-3 AS BUILT (`2026-12-03`, CE-4815) — `scripts/tr-cgf-self-training.py`** (stdlib; process A `--mode orchestrator,cgf --no-wait` windowed under a private Xvfb + process B `--mode simhost --headless --no-wait`, one fresh `FDP_STAGING_ROOT`, a random DDS domain, free ports; drives A's `/training/*` routes — bind desk-01, log in DEV-001, choose N-1, start, WALK the man to the three checkpoints by `POST /entities/{id}/control`, close the debrief; `--give-up` plays the other path; always kills both processes and Xvfb). **Verdict, 3 consecutive runs, 62–63 s wall each (the bisect shared the CPU): 6 of 7 lines PASS** — setup (training content seeded by `ContentSeed`; both answer `/status`) · station (Running) · (iv) the CGF won the election · run ends (verdict Go) · **(i)** the attempt is recorded ONCE with outcome `go` · **(ii)** N-2 OPEN (navigation readiness `ready` = the plan's N-2 unlock rule) — with `--give-up`: outcome `aborted`, readiness `notYet` ⇒ N-2 LOCKED, 6/7 as well · ⛔ **(iii) FAILS — and it is a FINDING, not a script bug: the man is NOT owned by the SimHost.** Measured on both nodes: `GET /entities/1006/ownership` → `primaryOwnerId` **400** (the CGF) for every descriptor, the kinematics (`creator` group, components 50 / 65) and the `Brain` group alike; B's node id is 1 and holds none. 📐 Cause: `GameplayServerPack.SpawnerOf` publishes the man's creation with `OwnerAppInstanceId = c.NodeId` (`GameplayServerPack.cs:104`) — the deploy server's OWN node, by design ("one man, owned by THIS node"); a split brain / muscle cluster has no hand-over of a deployed man to the muscle. ⇒ **RV-6 is answered NO**; what the design wanted (muscle owns the man) needs a decision — a ruling or an item for the lane that owns deploy (backend), not a workaround in the script.
  - **CF-9 measured:** (a) ✅ walking over HTTP works (`yaw` is ABSOLUTE, radians, 0 = +X, counter-clockwise; Position[0..1] = x, y; ~7 s per leg) — ⚠ but **wait ~14 s of sim time first**: the checkpoint objectives arm over the first ~8 s, and a trainee reaching checkpoint 1 earlier is judged on it alone (the WeightedMean closes at once ⇒ an instant, false GO; seen in 2 of 3 early runs) — a defect of the objective engine worth its own item · (b) ✅ the load the flow sends from A's bus reaches the orchestrator in the SAME process: Running after 4 s · (c) ✅ the CGF is the elected deploy server (read from the effect — the man's creator is A's cgf node 400 — because **the cluster API serves no editor-command dispatcher**, so `GET /editor/commands/training.self` is unreadable there: "No editor-command dispatcher is reachable") · (d) ⛔ NO (above).
  - One code change: `GET /training/state` now carries `manNetId` (`DebugApiService.Training.cs`). Runbook §1.0 / §1.2 corrected from `HrotRunnerConfiguration.cs` (`ig` / `excon` / `ios` are not modes; `all` = `orchestrator,simhost,player,cgf,traffic`; `server` = `orchestrator,cgf`).

**Build order (each green before the next):**
1. **CE-4814 S-1:** the button, in the editor as designed (§19a.5).
2. **C-1:** the assembly, `TrainingComposition`, both bootstrappers on it, and the forwarding rails. The editor's behaviour is unchanged.
3. **C-2:**
   - the MOVE plus the bundle;
   - the editor composes the bundle (every editor training scenario green, no golden moved);
   - CGF composes it;
   - the joined wire;
   - the routes on the cluster API.
4. **C-3:** the proof script.
5. **C-4:** the as-built here and in `DESIGN_Subsystem_Composition_Unification.md` (a §4.1ah beside §4.1ag), plus the runbook fix.

## 20. Round 5 — starting self-training, the debrief per training type, the per-shot record, replay gizmos *(🔒 user, `2026-11-28`)*

> *"how to initiate self training mode from editor's UI … i guess it is some sequence of idle cluster-state-machine mode screens which has its own
> self-training controller with its own state machine for moving through the screens. The idle state might need some controller like that, swappable in
> dependency of what mode we are in (editor, self-training, game player join/deployment etc.) · especially the debriefing screen needs to be specific to given
> training type (marksmanship, observation, drone control...) Training type likely stored in scenario header. · for marksmanship, how will we store the hits per
> target so that we can show them in debriefing. How will we store the aiming trajectory a short time before and short time after a shot so that we can show
> them projected to the target (the one that we were shooting closest around in case we haven't hit it directly) - likely some objective/measure-type entities?
> Parts of aiming trajectory might be shared across multiple shots fired in close succession - might need some singleton (not saved to recording) based
> storage per weapon device, and some new type of entities representing each hit including several points of the aiming trajectory 1 sec before and 1 sec
> after the shot? We likely do not want to store every shot to the trainee performance database, instead we store some already processed indicators … the
> debriefing screen will read from the exercise own data sources … once the debriefing is done the processed/aggregated results are saved to the trainee
> performance database · during replay, we might want to show some extra gizmos on the 3d screen, for example the aiming trajectory for each weapon, projected
> on the target plane when aiming goes via the target, and hits etc."*

**INVENTORY (§20):**
- `search_graph`:
  - `.*(Idle|Lobby|RunMode|ClusterState|StationMode|AppMode|ModeController|Deploy|JoinFlow).*` (Class / Interface / Enum) found the cluster states (`ClusterState`: Idle, Loading/Operating/Unloading × Edit / Preview / Live / Replay / Review), the node op handlers (`IClusterStateHandler`, `IIdleResetHandler`: the node's load work, not screens), the editor's `RunModeChoice` / `RunModeBinding`, the Player's **`DeployFlowSystem` / `IDeployFlow` / `DeployScreen`**, and `StationMode`.
  - `.*(ClusterOp|ClusterControl|LoadScenario).*` found `ClusterOpIntent` → `ClusterOpEgressTranslator` → the orchestrator (`TransitionState` …).
  - `.*(Layer3D|Gizmo.*Layer|Trace|Trail|Tracer|Trajectory).*` (Class) found `FireTraceGizmo` + `ShotTraces` (a recorded ring of the last 64 shots), `ShotLog` / `ShotRecord` (a managed debug ring of 256, not recorded), `DetonationTraces`, `HistoryTrail`, `PathTrace`.
- Read:
  - `DESIGN_Player_Join.md` §1, §2, §12;
  - `DeployFlowSystem.cs` / `DeployFlowView.cs`, `StationSeat.cs`;
  - `RecorderSystem.cs:178-211` (events are recorded with the frame), `DataPolicyAttribute.cs`;
  - `DevicePose.cs:14-15`, `WeaponFireEvents.cs:100-161`, `DetonationNotification.cs`, `ShotLog.cs`, `CombatTraces.cs`.
- Coverage could not be checked.

| the decisions rest on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a station's own SCREEN FLOW already exists for one mode: the Player's deploy is a state machine in ONE system (`DeployFlowSystem`); its screen only draws it through `IDeployFlow`; it waits in Idle with *"Waiting for the server to load a scenario"* | ✅ `DeployFlowSystem.cs`, `DeployFlowView.cs:13-29`, `DeployScreen.cs` | ✅ `DESIGN_Player_Join.md` §9.2 D-4/D-7 |
| gameplay is composed as PACKS by choice, never in the orchestrator; in the editor the server and the flows meet through an in-process hub, in a cluster over DDS | ✅ `GameplayServerPack` / `GameplayClientPack`, `LocalGameplayHub` | ✅ Player Join R-4102, §12 (Q114) |
| a station that is not the master can ask the orchestrator for a cluster transition (`ClusterOpIntent` → `ClusterOpRequest`) | ✅ `ClusterCqrsEvents.cs:323-347`, `ClusterOpType.TransitionState` | ✅ the ExCon path. ⛔ **not measured: whether a PLAYER node is ALLOWED to send it** (admission policy, Q110) |
| there is no Trainee seat: a trainee is a `Player` seat | ✅ `StationSeat.cs:9-17` | ✅ Seats §3.2 |
| the recording keeps bus EVENTS with each frame (`WeaponFireNotification`, `DetonationNotification`) and every unmanaged component not marked otherwise, the device's `DevicePose` included (`NoScenario` only) | ✅ `RecorderSystem.cs:207-211`, `DevicePose.cs:14-15` | ✅ the flight recorder |
| a shot's launch (shooter, round, origin, velocity, time) and its strike (shooter, target, point, travel) are separate events. ⚠ The strike carries no round id, so a strike is tied to its shot by shooter + time + direction (or by appending the round id) | ✅ `WeaponFireEvents.cs:106-161`, `DetonationNotification.cs` | ⛔ searched, no design ties them |
| a recorded overlay that live and replay draw alike already exists for shots (`FireTraceGizmo` reads the recorded `ShotTraces` ring) | ✅ `FireTraceGizmo.cs:9-15`, `CombatTraces.cs:55-72` | ✅ `DESIGN_Terrain_Combat_Tuning.md` §5 |
| the proven solution for a simulator front end: an ATTRACT / MENU / RUN / DEBRIEF state machine per mode, with a scoring model that keeps per-event detail for the after-action review and sends only the scores to the training records (the xAPI split between the activity's own log and the LRS statement). We ADOPT both: they are the user's own two proposals, and the deploy flow is the same shape already | — | ⭐ general practice |

### 20.1 Who drives the station — ONE station flow per station, chosen by composition

```mermaid
graph TD
  subgraph AIO["editor (all-in-one) — Run ▸ Self-training…"]
    ED[editor UI: RunModeChoice] -->|switches the station to| TF1[TrainingFlowSystem]
    TF1 -->|run transport, as ▶ Live| RT[the editor's IRunTransport]
    TF1 --> SV1[ITrainingService — embedded]
    TF1 --> SCR1[training screens T1–T7]
  end
  subgraph LANE["a self-training lane (cluster)"]
    TS[trainee station: Player seat + TrainingClientPack] --> TF2[TrainingFlowSystem]
    TF2 -->|ClusterOpIntent TransitionState| ORC[orchestrator]
    TF2 --> SV2[ITrainingService — remote]
    SIM[sim node] --- ORC
  end
  subgraph GAME["a game (unchanged)"]
    PL[Player seat + GameplayClientPack] --> DF[DeployFlowSystem]
  end
```

*What the picture shows that prose hid: the "swappable idle controller" is the STATION FLOW a station composes. That is the editor's own UI, the deploy flow,
or the new training flow, and the waiting screen draws whichever is there. The training flow drives the run exactly as the editor's ▶ Live does in the
all-in-one, and asks the orchestrator in a lane. Nothing in the orchestrator knows about training (R-4102).*

```mermaid
stateDiagram-v2
  [*] --> LoggedOut
  LoggedOut --> Choosing : log-in accepted
  Choosing --> Briefing : a step picked
  Briefing --> Choosing : Back
  Briefing --> Loading : Start — load the scenario Live
  Loading --> Running : the cluster is OperatingLive
  Loading --> Briefing : the load failed (the reason shown)
  Running --> Debriefing : ExerciseResult Ended (or he gives up)
  Debriefing --> Saving : the debrief closes — the attempt's aggregates are sent
  Saving --> Briefing : Repeat or Next
  Saving --> Choosing : Back to the plan
  Debriefing --> Replaying : Watch replay
  Replaying --> Debriefing
  Choosing --> LoggedOut : log out (no automatic idle log-out — §20.6)
```

*What the picture shows that prose hid: the world stays loaded through the debrief, so the debrief reads the run's own detailed data. The attempt is sent only
when the debrief closes, and the cluster unloads after that.*

| # | decision | why |
|---|---|---|
| T-26 | ⭐⭐ **`TrainingFlowSystem`, one class holding the whole state machine** (the diagram above); the screens T1–T7 only draw it, through `ITrainingFlow`, as `DeployScreen` draws `IDeployFlow`. | ⭐ the deploy flow's proven shape (claim row 1); ⛔ no logic in the screens |
| T-27 | ⭐⭐ **a station composes AT MOST ONE station flow**: the editor's UI, the deploy flow, or the training flow. A `TrainingClientPack` composes the training flow, switched on by a node feature (`training.self-station`, `DESIGN_Node_Features.md`). The waiting screen draws the composed flow. ⭐ A small shared seam `IStationFlow` (`OwnsIdleScreen`, `DrawIdle`) is implemented by both the deploy and the training flows, so the host has ONE question to ask. | 🔒 user (*"swappable in dependency of what mode we are in"*); R-4102 packs; ruling 9 (one host, not two screens racing) |
| T-28 | ⭐⭐ **from the editor: `Self-training…` on the idle Start surface (as built `File ▸ Self-training…`, Idle only — §19a.5 AS-BUILT; ⛔ SUPERSEDED: `Run ▸ Self-training…`)** switches the editor's station to the Player seat with the training flow (embedded service). The editor's authoring UI hides and the station screens fill the window; **Exit self-training** (from the T2 top bar, behind a confirmation) returns to the editor in Edit. The flow drives the run through the editor's own run transport, the path ▶ Live takes. | 🔒 user (*"how to initiate self training mode from editor's UI"*); the all-in-one needs no second process (T-13) |
| T-29 | ⭐⭐ **slice 1: each lane is its OWN cluster** — usually ONE all-in-one node (the station, its sim and the training flow in one process), so the station IS its cluster's master and drives the run like the editor's ▶ Live: no orchestrator permission is needed. The shared-world mode is §20.6 (later). | 🔒 user (*"i would start with the each lane individual cluster as it is way more flexible and closer to what we have now"*) |

### 20.2 The training type selects the debrief — and the debrief has one frame

```mermaid
classDiagram
  direction LR
  class ScenarioAssessment { «the scenario header» Kind Training or Rehearsal · Area «marksmanship.rifle» · Level · Debrief «defaults from the area's domain» }
  class DebriefPages { <<registry>> For(debriefKind) → IDebriefPage, the generic one when none }
  class IDebriefPage { <<interface>> DrawBody(run data, attempt) }
  class MarksmanshipDebrief { targets with numbered holes · aim traces · by range · group · bias }
  class ObservationDebrief { <<later>> reports vs truth on a map }
  class DroneDebrief { <<later>> flight path · battery · link }
  class GenericDebrief { the indicator table }
  class DebriefFrame { <<shared>> verdict · proficiency change · What next · Repeat / Replay / Next }
  DebriefPages --> IDebriefPage
  MarksmanshipDebrief ..|> IDebriefPage
  ObservationDebrief ..|> IDebriefPage
  DroneDebrief ..|> IDebriefPage
  GenericDebrief ..|> IDebriefPage
  DebriefFrame --> DebriefPages : the body
  ScenarioAssessment ..> DebriefPages : names the kind
```

| # | decision | why |
|---|---|---|
| T-30 | ⭐⭐ **the scenario header's `assessment` names its skill AREA, and the area's DOMAIN selects the debrief BODY** (`marksmanship`, later `observation`, `drone`, `driving` …; an explicit `debrief` field may override). The FRAME (verdict, proficiency change, What next, the buttons) is shared, and an area with no page of its own gets the generic indicator table. | 🔒 user (*"the debriefing screen needs to be specific to given training type … stored in scenario header"*); one frame, so every type ends the same way |

### 20.3 / 20.4 The per-shot record and the replay gizmo — ⛔ MOVED

⭐ Moved to [`DESIGN_Marksmanship_Training.md`](DESIGN_Marksmanship_Training.md) §3–§4 (T-31–T-38, ids kept): they are marksmanship's. ⭐ The RULE they follow stays here as T-36: **the debrief reads the run's own detailed data while it is still loaded; the service receives aggregates only.** Every training type keeps its own detail records in the same way.

### 20.5 Questions — round 5

| # | question | lean |
|---|---|---|
| ~~Q-30~~ ✅ | **lane control** | ✅ answered: each lane its own (all-in-one) cluster first (T-29); the shared world later (§20.6) |
| ~~Q-31~~ ✅ | **the trace window** | ✅ 15 points over −1 s…+1 s, int16 mm face-relative (T-31) |
| ~~Q-32~~ ✅ | **idle log-out** | ✅ none — no automatic idle log-out (🔒 user) |
| ~~Q-33~~ ✅ | **mockups for the run-to-debrief details** | ✅ T9 (the debrief's target view with *Show aim*) and T10 (the replay gizmo) — §20.7 |

### 20.6 Lanes, stations and trainees *(🔒 user, `2026-11-28`)*

> *"I can imagine two modes · each lane individual cluster (likely an all-in-one single node solution) · one shared world with multiple shooting lanes,
> players standing next to each other, each with avatar and DevicePose offset so they are looking at different part of the world where their targets are
> appearing using little sub-scenarios called "episodes" (just anticipated, not yet fully implemented) · both modes make sense, i would start with the "each
> lane individual cluster" · also note that a "shooting lane" (more a physical trainee station) can be shared by multiple trainees in case of group scenarios -
> especially not those shooting range based, lane-less, any-terrain scenarios · no automatic idle logout necessary"*

```mermaid
classDiagram
  direction LR
  class Station { «a physical trainee station / shooting lane» StationId · Devices attached (replica rifle …) }
  class TrainingSession { «one sitting at a station» Station · Trainees 1..N · Scenario · Mode }
  class Trainee
  class SeatAssignment { Trainee · the avatar (unit) he operates · his devices }
  class Attempt { «one per TRAINEE per run» }
  class LaneMode { <<enum>> OwnCluster · SharedWorld }
  Station "1" -- "0..1" TrainingSession : now
  TrainingSession "1" *-- "1..*" SeatAssignment
  SeatAssignment --> Trainee
  TrainingSession ..> LaneMode
  Attempt --> Trainee
  Attempt --> TrainingSession
```

*What the picture shows that prose hid: a STATION is not a trainee. A session at one station may hold several trainees (a group scenario), each operating his
own avatar, and each gets his OWN attempt from the same run (the per-man scoring already exists, `MemberEvaluation`).*

| # | decision | why |
|---|---|---|
| T-39 | ⭐⭐ **two lane modes, `OwnCluster` first**: (a) **OwnCluster**: each station runs its own exercise, usually one all-in-one node (T-29); (b) **SharedWorld** (LATER): one world with many lanes side by side, each trainee an avatar whose `DevicePose` offset turns his view to his own part of the world, with his targets run by an EPISODE (a micro-scenario, `mgmt-1/DESIGN.md` `ManageEpisode` Start / Stop / Eval / Forget, designed and partly built). | 🔒 user; ⭐ (a) is what exists now; (b) waits for episodes |
| T-40 | ⭐⭐ **a station may host SEVERAL trainees in one session** (a group scenario, typically a lane-less any-terrain one): each logs in to the session, is assigned the avatar he operates (the scenario's roles), and gets his own attempt, scored per man by the scenario (`MemberEvaluation`). Slice 1 builds ONE trainee per station; the model carries 1..N from the start. | 🔒 user; ⭐ the per-man scoring exists (EXPLAINER §6.1) |
| T-41 | ⭐ **no automatic idle log-out**; the trainee logs out himself | 🔒 user |

### 20.7 Mockups T9 and T10 — ⛔ MOVED

⭐ T9 (the target view with *Show aim*) and T10 (the replay gizmo) are marksmanship's: [`mockups/marksmanship-debrief.svg`](mockups/marksmanship-debrief.svg), described in the marksmanship design §5.

## 21. Round 7 — the debrief lives in LIVE · ENDED, its replay is During Action Review; the document split *(🔒 user, `2026-11-28`)*

> *"i am thinking about how the replay fits to the debriefing (replay in the whole-cluster meaning as we know it now, not a next artificial new replay invented
> just for marksmanship); maybe the during action review fits relatively well as it does not need going through idle; the debriefing can not be happening in
> idle state of the cluster state machine but in some state of the "scenario end" when the exercise session is still live in the memory; so the debrief is not
> controlled by the idle controller but likely by the debriefing controller (does the concept exist already, are you planning it?) · I see we have gone very
> wide with the features and maybe we should separate the training plan design from the marksmanship details"*

**INVENTORY (§21):**
- `search_graph .*(Debrief|PlayersSummary|AfterAction|Aar|Summary.*Window|EndScreen|Ended).*` (Class) found `TraineeDebrief` / `TraineeDebriefData` / `TraineeDebriefWindow`, `DebriefInputs` / `DebriefMan`, `GameSummaryWindow`, `MissionSummaryWindow`, `ExerciseEndedEvent`, `AarTransportSegment`.
- Read:
  - `DESIGN_Player_HUD_And_Debrief.md` (PH-6, §7, §10, the CE-3418 row);
  - `DebriefWindows.cs:55-68, :181-193`, `TraineeDebrief.cs:16-36`;
  - `DESIGN_Replay_Time_Axis_And_Review.md` (§0, §3a, R6, P4);
  - `RunModeTypes.cs:445-460` (`IExerciseEnder.HasEnded`: "Live · ended is DERIVED … no FSM state").
- Coverage could not be checked.

| the decisions rest on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| "the scenario has ended" is NOT a cluster state: the cluster stays `OperatingLive`, and `ExerciseResult.Phase == Ended` makes it **Live · ended** (derived, CE-3413) | ✅ `RunModeTypes.cs:450-455`, `ExerciseResult.cs:24-40` | ✅ Scenario Lifecycle LC-17, rules SR-116 |
| at that moment the station ALREADY opens its own summary: the trainee debrief (training profile) or the game summary (game profile) | ✅ `RulesBundle.OpenPlayersSummary` (CE-3418) | ✅ Player HUD §10 row CE-3418 |
| a **trainee debrief already exists as DATA**: per man, each standard as a GO / NO-GO card, his score against the levels above him, went well / work on, his moments, each a SEEK | ✅ `TraineeDebrief.cs:32-36`, `TraineeDebriefWindow` | ✅ PH-6 (SR-112 ①) |
| **During Action Review** replays the live run IN PLACE: `OperatingLive → LoadingReview → OperatingReview → UnloadingReview → OperatingLive`, the live world kept as a full RAM checkpoint and restored, never through Idle; a seek on a live host's timeline enters it | ✅ PW / P0 / P1 / P3 built | ✅ `DESIGN_Replay_Time_Axis_And_Review.md` §0, §3a, R6, P4 |
| ⚠ a debrief CONTROLLER (a state owning the time between the end and the unload) does not exist: the summary is opened by a trigger and closed by the user | ⛔ no class owns that phase | ⛔ searched `docs/` + `.dev/`: none — THIS design (T-26 already gives the training flow a *Debriefing* state) |

```mermaid
stateDiagram-v2
  direction LR
  state "OperatingLive" as L {
    [*] --> Running
    Running --> Ended : ExerciseResult Ended (or he gives up)
    state Ended {
      [*] --> Debriefing
      Debriefing --> Saving : the debrief closes — aggregates to the service
    }
  }
  Ended --> Review : Watch replay · a shot's / moment's seek (DAR)
  Review --> Ended : leave the review — the same debrief, where he was
  Saving --> Unloading : Repeat · Next · Back to the plan
  Unloading --> Idle
  Idle --> [*]
```

*What the picture shows that prose hid: the whole debrief, its replays included, happens INSIDE `OperatingLive` once the result is Ended. The replay is the
cluster's own review (DAR), which returns to the same live world, so the debrief's data is never reloaded. Idle is reached only after the attempt is saved, and
the idle controller never sees the debrief.*

| # | decision | why |
|---|---|---|
| T-46 | ⭐⭐⭐ **the debrief lives in LIVE · ENDED, never in Idle**, and **every replay from it is During Action Review**: *Watch replay* and every seek (a moment, a shot) enter DAR, and leaving DAR returns to the debrief exactly where it was. The live run is RECORDED (DAR needs it) and, for marksmanship, deleted soon after the session (T-36). ⛔ No replay of training's own. | 🔒 user (*"replay in the whole-cluster meaning … the during action review fits"*); claim row 4 |
| T-47 | ⭐⭐ **the "debriefing controller" is the STATION FLOW's ended phase**: the training flow (T-26) owns *Debriefing → Saving*, and it leaves Live only after saving. ⭐ The same hook serves the other flows, so the end of a run has ONE owner per station: the editor's and the game Player's `OpenPlayersSummary` (CE-3418) becomes their station flow's ended phase, through the shared `IStationFlow` seam (T-27: `OnEnded`, `DrawEnded`). | 🔒 user (*"does the concept exist already"*): ⚠ half of it does (the summary opens at the end, claim row 2); the OWNER of that phase does not (claim row 5) |
| T-48 | ⭐⭐ **the debrief FRAME is built ON `TraineeDebrief`** (PH-6), not beside it: its GO / NO-GO cards ARE the generic body (T-30), its moments are the seeks into DAR, and a training type's body (the marksmanship targets) is added to it. ⛔ No second trainee-debrief window. | ⭐ seam law: the per-man debrief exists (claim row 3); ruling 9 |
| T-49 | ⭐ **training TYPES get their own design documents**: [`DESIGN_Marksmanship_Training.md`](DESIGN_Marksmanship_Training.md) is the first (its targets, courses, per-shot record, debrief body, gizmo, mockups T9–T10). THIS document keeps training MANAGEMENT for every type: trainees, plans, attempts, the service, the station flow, the debrief frame, the HUD bars, the indicator catalogue. | 🔒 user |

| # | question | lean |
|---|---|---|
| ~~Q-35~~ ✅ | **T-47's blast radius**: moving the editor's and the game's end-of-run summary under their station flows | ⭐ yes, but as its own small slice after TR-S4: today's behaviour stays (the summary still opens at the end); only its OWNER moves. ⚠ It touches the ui lane's PH-6 / CE-3418, so it goes to them as a handoff |

## 22. Round 8 — a DEBRIEF CONTROLLER per training type *(🔒 user, `2026-11-28`)*

> *"q-35: ok · there will need to be different debriefing controller per training type (marksmanship for sure needs different debriefing than drone control) ·
> Q-34: ok"*

⭐ Q-35 ✅ (the end-of-run summary of the editor and the game moves under their station flows: a small slice after TR-S4, a ui-lane handoff at build time).
Q-34 ✅ (marksmanship design §6).

```mermaid
classDiagram
  direction LR
  class TrainingFlowSystem { <<the station flow, T-26>> Running → Debriefing → Saving · owns entry and exit only }
  class IDebriefController { <<interface>> Begin(run, attempt) · Tick() · Draw() · Seek → DAR · IsDone · Summary() → the attempt's aggregates }
  class DebriefControllers { <<registry>> For(scenario.assessment) → a controller; Generic when the type has none }
  class GenericDebriefController { built on TraineeDebrief (PH-6): GO / NO-GO cards, moments }
  class MarksmanshipDebriefController { <<marksmanship design §5>> its own states: overview · target view · shot · DAR }
  class DroneDebriefController { <<later, its own design>> flight path · battery · link · DAR }
  class DebriefParts { <<shared widgets, NOT a frame>> verdict header · proficiency change · What next · Repeat / Replay / Next row }
  class DuringActionReview { <<EXISTS — the cluster's review>> }
  TrainingFlowSystem --> DebriefControllers : at Ended
  DebriefControllers --> IDebriefController
  GenericDebriefController ..|> IDebriefController
  MarksmanshipDebriefController ..|> IDebriefController
  DroneDebriefController ..|> IDebriefController
  MarksmanshipDebriefController ..> DebriefParts : uses
  DroneDebriefController ..> DebriefParts : uses
  GenericDebriefController ..> DebriefParts : uses
  IDebriefController ..> DuringActionReview : every replay / seek
```

*What the picture shows that prose hid: the station flow only HANDS the ended phase to a controller and takes it back. Each training type's controller has its own
states, screens and replays, and it produces its own aggregates for the attempt. What looks the same across types (the verdict, What next, the buttons) is a set
of shared widgets each controller places itself, not a frame that forces one layout.*

```mermaid
sequenceDiagram
  participant F as TrainingFlowSystem
  participant R as DebriefControllers
  participant C as the type's controller
  participant D as During Action Review
  participant Sv as ITrainingService
  F->>R: ExerciseResult Ended — For(scenario.assessment)
  R-->>F: MarksmanshipDebriefController (or Generic)
  F->>C: Begin(run data, the attempt so far)
  loop his debrief
    C->>C: its own states (targets, shots …)
    C->>D: Watch replay / a seek — enter DAR
    D-->>C: leave DAR — back where he was
  end
  C-->>F: IsDone (Repeat · Next · Back)
  F->>C: Summary() — the type's aggregates
  F->>Sv: RecordAttempt(indicators + summary)
  F->>F: Saving → leave Live
```

| # | decision | why |
|---|---|---|
| T-50 | ⭐⭐⭐ **one DEBRIEF CONTROLLER per training type** (`IDebriefController`), chosen by a registry from the scenario's `assessment` (its area's domain, or an explicit `debrief`). It owns its own state machine, screens and replays (each a DAR entry), and it produces the type's SUMMARY for the attempt. The station flow only starts it at Ended and takes it back when done, then saves. A type with no controller gets the **generic** one, built on `TraineeDebrief`. ⭐ **SUPERSEDES** T-30's "body in a shared frame" and T-48's "frame on TraineeDebrief": the shared look is now **widgets** each controller places (`DebriefParts`), and `TraineeDebrief` is the generic controller's data. | 🔒 user (*"different debriefing controller per training type"*); ⭐ the deploy flow's shape again (one class owns the states, the screen only draws) |
| T-51 | ⭐ **each type's design owns its controller**: marksmanship's is in [`DESIGN_Marksmanship_Training.md`](DESIGN_Marksmanship_Training.md) §5a; drone, observation and driving get theirs with their own documents | T-49 (the split) |
| T-52 | ⭐ **the same hook serves the editor and the game** (Q-35): their station flows hand the ended phase to the existing summaries (the trainee debrief, the game summary) as controllers, so the end of a run has one shape on every station | Q-35 ✅ |

## 23. The independent review, folded in *(round 9 — 🔒 user, `2026-11-28`)*

> *"yes fold into the design · rehearsal retakes: cool down with re-training before next attempt · instructor accounts: web app, but for development we need a
> ready to use environment with already registered trainees and plans (and scenarios) - the data files should be deployed using same mechanism as scenarios
> (stored in git, copied to working NAS folder on system run)"*

⭐ An independent reviewer read this design against the code: **6 blocking, 9 important, 4 minor** findings. Every one is answered below. **This section WINS
wherever an earlier section disagrees**: the earlier text is marked ⛔ SUPERSEDED in the STATUS block's `known-rot`. Prior art newly measured for it:
- `HudFeatures.OwnEvaluation = "hud.own-evaluation"` (*"Training HUD: your own standards - value against target, coloured by how you are doing"*, `FeatureChange.Live`, `HudFeatures.cs:30, :74`);
- `ContentSeed.SeedIntoNas` (the ONE host-start seed of the NAS from the repository, `DESIGN_Content_Layout.md` §2 / §5b; `data/shared/scenarios`);
- `MainThreadJobQueue` (in the editor assembly, `Hrot/Subsystems/Hrot.Editor/DebugApi/MainThreadJobQueue.cs:11`).

### 23.1 The consolidated model

```mermaid
classDiagram
  direction LR
  class Trainee { Key «opaque GUID — file names» · MilitaryId · names · Unit · Active · Dev «seeded» }
  class Credential { «training/private/, the service only» Key · PinHash (PBKDF2-SHA256, ≥ 600 000 iterations, per-trainee salt) · FailedAttempts · LockedUntil }
  class Instructor { Login · Name · Role (Instructor · Admin) · Units · Credential }
  class SkillArea { Id · Domain · Levels · Params (α, half-life, ready / nearly, cool-down, re-training) }
  class TrainingPlan { Id · Version · SchemaVersion · Parts }
  class PlanStep { StepId «stable» · Scenario «area, level, kind come from its header» · Unlock }
  class Attempt { «append-only» Id «issued at StartAttempt» · TraineeKey · Session · Plan + Version + StepId · Scenario + version · StartedUtc · EndedUtc · Outcome GO / NO-GO / Aborted / Abandoned · Indicators · Summary · RecordingRef? }
  class ProgressEvent { «append-only» Id · TraineeKey · Utc · By (instructor / system) · Kind (release · level set · level reset · PIN reset · erase) · Payload }
  class TraineeProgress { «derived cache» from Attempts + ProgressEvents + now }
  class TrainingSession { Station · Trainees 1..N · Scenario }
  Trainee -- Credential
  Instructor -- Credential
  TrainingPlan *-- PlanStep
  Attempt --> Trainee
  Attempt --> PlanStep
  Attempt --> TrainingSession
  ProgressEvent --> Trainee
  TraineeProgress ..> Attempt
  TraineeProgress ..> ProgressEvent
```

*What the picture shows that prose hid: progress is derived from TWO append-only records, the attempts and the people's actions (release, set, reset). The
attempt carries the plan's VERSION and a stable step id, so a plan edit never reinterprets history. The area, level and kind of a step come only from its
scenario's header. Credentials live apart from everything a node can read.*

### 23.2 The consolidated station flow (the ONE current state machine)

```mermaid
stateDiagram-v2
  [*] --> LoggedOut
  LoggedOut --> Choosing : log-in accepted (a session token)
  Choosing --> Briefing : a step picked (a rehearsal only when T-56 allows)
  Briefing --> Choosing : Back
  Briefing --> Loading : Start — StartAttempt (attempt id), load Live
  Loading --> Running : OperatingLive
  Loading --> Briefing : load failed — the attempt marked Abandoned
  Running --> Debriefing : ExerciseResult Ended · or Give up (the flow tags Aborted)
  Debriefing --> Review : a replay / seek (DAR)
  Review --> Debriefing : leave DAR — the controller re-reads the restored world
  Debriefing --> Saving : the type's controller IsDone — the attempt goes to the spool, then the service
  Saving --> Unloading : sent, or spooled when the service is away
  Unloading --> Briefing : Repeat · Next (reload)
  Unloading --> Choosing : Back
  Choosing --> LoggedOut : log out (no idle log-out, T-41)
```

*What the picture shows that prose hid: Repeat RELOADS the scenario (through Unloading), so every attempt starts from the authored world. Saving never blocks on the
network, because the attempt is in the station's spool before it is sent. A failed load leaves no dangling attempt.* ⭐ This SUPERSEDES the diagrams of §5, §19,
§20.1 and §21.

### 23.3 Decisions

| # | finding (reviewer) | decision | why |
|---|---|---|---|
| T-55 | B1 two writers of the attempt | ⭐⭐ **the STATION FLOW is the one writer**: it holds the session token and the attempt id, and after the debrief it builds the attempt from the scenario's indicator statuses (replicated `ObjectiveStatus` values, read on the station) plus the type controller's `Summary()`. ⛔ SUPERSEDES T-14 and the §5 / §15 sequences. In the SharedWorld mode each station writes its own trainees' attempts. | one writer, and it is the one with the session |
| T-56 | B2 a rehearsal passed by repetition | ⭐⭐⭐ **after a NO-GO rehearsal, the next rehearsal of that level opens only after BOTH a cool-down AND re-training**: the cool-down passes (wall clock, per area, default 24 h) and he completes the re-training (a set number of training attempts of that level, default 2; the plan may name WHICH steps, e.g. the steps whose indicators failed) since the NO-GO. The briefing and T3 say what is still needed (*"rehearsal opens in 6 h · 1 more training run"*). Training retakes stay free and accumulate nothing (T-5). ⛔ SUPERSEDES §6 "retakes are not restricted" for rehearsals, and the Q-6 lean. | 🔒 user (*"cool down with re-training before next attempt"*) |
| T-57 | B3 the attempt is not the only fact | ⭐⭐ **`ProgressEvent`, an append-only record of PEOPLE's actions** (release, level set or reset, PIN reset, erase), beside the attempts; progress = f(attempts, events, now). Decay is NOT stored (it is a function of time). | progress must stay rebuildable |
| T-58 | B4 no instructor, no way to create data | ⭐⭐ **`Instructor` accounts with a role (Instructor · Admin)**, logging into the WEB APP, which gains FORMS: create / deactivate a trainee, set or reset a PIN, release or reset a level (each a `ProgressEvent`), and view everything. ~~Plans stay JSON files authored in git~~ ⛔ SUPERSEDED by R-3125: plans are edited in the web app (data-and-rules §50). | 🔒 user (*"instructor accounts: web app"*) |
| T-59 | B4 a ready dev environment | ⭐⭐⭐ **the training data is SEEDED like the scenarios**: `data/shared/training/` in git (`areas.json`, `plans/`, a DEV roster of trainees and instructors with known dev PINs, marked `Dev: true`) is copied into the NAS working `training/` folder at start by the same **`ContentSeed.SeedIntoNas`** (one more curated tree). The scenarios a plan names live in `scenarios/training/<area>/` and `scenarios/rehearsal/<area>/`, seeded as today. ⛔ The seed NEVER touches attempts, progress events or a non-dev trainee's credentials, so a seeded NAS keeps its history. | 🔒 user (*"ready to use environment … deployed using same mechanism as scenarios"*); ⭐ one seed (Content Layout §2, R-ruling "one pattern") |
| T-60 | B5 the PIN on a readable drive; forged attempts | ⭐⭐ **credentials live in `training/private/`, which only the SERVICE reads** (in production, a folder only its account may open; nodes never mount it). PIN ≥ 6 digits, PBKDF2-SHA256 ≥ 600 000 iterations, salt per trainee; lockout state in the credential file. **Every write carries the session token**, and `RecordAttempt` must name the attempt id that `StartAttempt` issued to that session (one record per id, idempotent). ⚠ Plain HTTP on the closed exercise LAN still carries the PIN in clear (Q-24); HTTPS before any shared network. | the online lockout means nothing if the hash can be copied |
| T-61 | I8 area / level in three places | ⭐ **the scenario header is the one source** of a step's area, level and kind; a `PlanStep` names only its scenario and its stable id. One rehearsal scenario sits at one level; a plan that wants it at another level uses another scenario. | T-11's own logic, applied to the rest |
| T-62 | I9 no versioning | ⭐ every file carries `schemaVersion`; steps carry stable ids; an attempt carries the plan id + version + step id. A plan edit is a new VERSION: proven levels stay proven, unlocks are re-evaluated against the new version, and a level once proven is never re-locked by an edit. | history must stay true |
| T-63 | I10 formulas | ⭐⭐ **proficiency per indicator** = an exponentially weighted mean of its normalised score over his attempts (α per area, default 0.3), faded toward 0 with time since practice (half-life per area, default 60 days). **Per area** = the indicators' weighted mean (their `Weight`). **Ready** ≥ 0.8 · **nearly** ≥ 0.6 (per area). **Recommender**: among unlocked steps, the training step whose indicators are the area's weakest, ties broken by least recent; a rehearsal only when ready and T-56 allows. Parameters live in `areas.json`. With infinite validity (slice 1) no level drops; a fade never re-locks a part. | buildable and testable with an injected clock |
| T-64 | I11 crash, give-up, outage | ⭐⭐ **the station SPOOLS every attempt durably before sending** (the remote client's own spool in the station's local data folder, behind `ITrainingService`; the embedded form writes the store directly), so a crash or an outage loses nothing, a rehearsal GO included. *Give up* is tagged Aborted by the flow itself (it knows he pressed it; the ender then ends the run). A started attempt never recorded becomes **Abandoned** after 24 h. A failed send stays in the spool and retries; the debrief says so. ⛔ SUPERSEDES Q-23's in-memory outbox. | 🔒 round 1 (*"repetition"*) and Q-23 (*"the check must count"*) |
| T-65 | I12 time | ⭐ the **service stamps wall-clock UTC** (start, end, events); cool-downs, decay and trends use it; sim time travels only as seek points into the run. All files ISO 8601, culture-invariant (R-4221). | station clocks differ; sim time is not calendar time |
| T-66 | I13 groups and avatars | ⭐ the flow possesses the trainee's avatar through the deploy path's `EntityOrders.Possess`: the scenario names its TRAINEE role(s); with several trainees each session member gets one. `Summary(trainee)` per member; slice 1 builds one trainee. | T-40 made buildable |
| T-67 | I14 the controller during DAR | ⭐ the type controller's state lives OUTSIDE the world (on the flow); during the review it draws nothing but the review's own UI; on leaving it RE-READS the run data from the restored world (entity handles re-resolved). | DAR restores a checkpoint |
| T-68 | I7 the HUD bars duplicate `hud.own-evaluation` | ⭐⭐ **the HUD bars EXTEND `hud.own-evaluation`** (the existing "my standards" element) with the icon and the green → orange → red ramp; the scenario's feature PRESET says which indicators show; the instructor toggles live through node features (`FeatureChange.Live`). In an own-cluster lane with no instructor, the preset decides; a rehearsal's preset shows none. ⛔ SUPERSEDES T-7's new event and §17.4's `hud.indicators` name. | ruling 9 — one HUD element for "my standards" |
| T-69 | I15 three state machines | ⭐ §23.2 is the ONE state machine; the earlier ones are history | — |
| T-70 | B6 no machine proof | ⭐⭐ the slice table of §23.4, each slice with its scenario rows or rails, the rules engine tested with an INJECTED clock | R-4277 |
| T-71 | m18 prior-art placement | ⭐ `MainThreadJobQueue` moves to a common assembly (the client needs it on a Player). ⭐ **Q-21 re-leaned: ONE HTTP stack** — the server uses `HttpListener` like the debug API, bound to `http://+:<port>/` with a one-off URL reservation by the install script; ⛔ Kestrel would be a second stack | ruling 9 |
| T-72 | ⛔ **erase SUPERSEDED** (data-and-rules §10: deleted, not erased) — m19 personal data | ⭐ file names use the trainee's opaque KEY, never the military id; an Admin can ERASE a trainee (files removed, an erase event kept without personal data); deactivate is the default. `RecordingRef` is optional and cleared when the recording is deleted. **Only the service writes the store**, so a version check is a lock in one process. A per-unit INDEX file kept by the service makes unit statistics cheap | data protection; the NAS is not a database |
| T-73 | m16 stale questions | Q-15 ✅ marksmanship · Q-16 ✅ Q-26's names · Q-17 ✅ infinite for slice 1 · T-7's rehearsal HUD ✅ T-68 | — |

### 23.4 Slices — training management, each with its proof

| slice | what | proof | lane |
|---|---|---|---|
| **TR-S2a** | the model + JSON store + the rules engine (unlock, T-56 cool-down + re-training, T-63 formulas) | unit rails with an injected clock: unlock after a GO; a rehearsal refused before the cool-down, and before the re-training; Aborted counts nowhere; a plan edit keeps a proven level | coordinator |
| **TR-S2b** | the training seed (T-59) + the dev roster | a fresh NAS after start holds the plans, areas and dev trainees; a second start keeps every attempt | coordinator |
| **TR-S2c** | the service + embedded client + log-in / lockout + the station flow + the attempt writer + spool | scenario `tr-self-training-m1`: the dev trainee logs in (scripted), runs M-1, and the expect rows read the attempt's indicators and outcome; rails for lockout and Abandoned | coordinator |
| **TR-S3** | the HTTP host + web app (browse + instructor forms) + the remote client + spool | the CONTRACT suite on both clients (T-13); web-app frame rails | coordinator |
| **TR-S4** | the station screens T1–T8 + the HUD bars on `hud.own-evaluation` | frame rails per mockup (R-4146) | ui |
| **TR-S5** | the ended phase under every station flow (Q-35) | the existing summaries open as before (rails) | ui |

## 24. The web app on Blazor WebAssembly *(round 10 — 🔒 user, `2026-11-29`)*

> *"Would it make sense to build the trainee performance SPA web application on Microsoft Blazor technology? Will it simplify the implementation by allowing the
> reuse of various form and table and chart elements with proven functionality? Will it help keeping the sources in C# and not far to the other logic of the
> training management, sharing the dtos, reducing maintenance?"*

**INVENTORY (§24):** `find -name "*.razor"` → 0 · `-type d -name wwwroot` → 0 · `*.csproj` naming `Sdk.Web` / `BlazorWebAssembly` / `Microsoft.AspNetCore` → 0 ⇒ ⛔ the
repository has NO web front end and NO ASP.NET today · `dotnet --version` 8.0.428 · `Directory.Build.targets:12` `InvariantGlobalization` for every executable ·
the one HTTP stack is `HttpListener` (`DebugApiHost.cs:34`; T-71).

| the decision rests on | how it IS | why it matters |
|---|---|---|
| the proven way to build a data-browsing + forms + charts SPA is a component framework with a component library; for a C# shop that is Blazor, whose WebAssembly form needs NO server framework (it is static files) | — | ⭐ adopt: forms, validated inputs, sortable / paged tables, dialogs and line charts come ready-made and tested |
| Blazor **WebAssembly standalone** is a folder of static files (`index.html`, `_framework/*.wasm`, `blazor.boot.json`) that ANY static file server serves; it calls the JSON API with `HttpClient` | ✅ the .NET 8 SDK carries `Microsoft.NET.Sdk.BlazorWebAssembly` (no extra workload for a non-AOT build) | ⭐ the server stays `HttpListener` — ONE HTTP stack (T-71) |
| Blazor **Server** / a Blazor Web App needs ASP.NET Core (Kestrel) and a live SignalR circuit per user | ⛔ not in the repo | ⛔ a second HTTP stack and per-user server state |
| the app shares the contract assembly `Hrot.Training.Contracts` (DTOs, enums, the same validation) with the service and the clients | — | ⭐ one definition of every DTO; a rename is a compile error in the browser code too |

```mermaid
graph TD
  subgraph Browser["instructor's / trainee's browser"]
    WA[Hrot.Training.Web — Blazor WebAssembly<br/>MudBlazor: forms · tables · charts]
  end
  subgraph Server["TrainingServer (exe, or hosted in a node / the editor)"]
    H[TrainingHttpHost — HttpListener<br/>/api/v1/… JSON · static files of the app · SPA fallback]
    S[TrainingService]
  end
  C[(Hrot.Training.Contracts<br/>DTOs + validation)]
  WA -->|HttpClient + session token| H
  H --> S
  WA -. references .-> C
  H -. references .-> C
  S -. references .-> C
```

*What the picture shows that prose hid: the browser app, the server and the in-process clients all compile against ONE contract assembly. The server only
SERVES the app's files beside its JSON API, so Blazor adds no second server framework.*

| # | decision | why |
|---|---|---|
| T-92 | ⭐⭐ **YES — the web app is a Blazor WebAssembly standalone app (`Hrot.Training.Web`)**, served as static files by `TrainingHttpHost` (the same `HttpListener` host as the API: correct MIME types, the precompressed `.br` files with `Content-Encoding`, an SPA fallback to `index.html`), calling the JSON API with the session token. ⛔ SUPERSEDES §15's "server-rendered HTML + inline SVG, no JavaScript framework". | 🔒 user (reuse proven form / table / chart elements, C# sources, shared DTOs) |
| T-93 | ⭐ **one component library: MudBlazor** (MIT): forms with validation, data grids (sort, filter, page), dialogs, and its line / bar charts for the trends; a second chart package only if a chart it lacks is needed | one look, one dependency to keep current |
| T-94 | ⭐ **the DTOs and their validation live in `Hrot.Training.Contracts`** (no dependency on the engine), referenced by the web app, the service, the embedded client and the HTTP client | ruling 9 — one definition |
| T-95 | ⭐ costs, stated: a first load of a few MB per browser (cached afterwards; trivial on the exercise LAN); the app is published to static files at build time, so an air-gapped site needs no internet; it is culture-invariant like every HROT executable (R-4221); NuGet packages are restored at development time only | ⚠ known before choosing |

| # | question | lean |
|---|---|---|
| Q-37 | the trainee's own pages (his progress) in the same web app, beside the instructor pages | ⭐ yes — one app, the pages filtered by role (T-58) |

## 25. Mockups W1–W4 — the instructor web app *(🔒 user, `2026-11-29`: "draw the missing mockups")*

📄 [`mockups/training-web-app.svg`](mockups/training-web-app.svg) (generator `scripts/gen-training-mockups.py`), drawn in MudBlazor's default Material look (T-92, T-93):

| panel | what it fixes |
|---|---|
| **W1** a unit's overview | the app bar and drawer (Units · Trainees · Scenarios · Plans · Audit) · the LEVELS card (distribution, the unit's mean proficiency and its 4-week trend) · the trainee grid: level, proficiency bar (the HUD's ramp), trend sparkline, last practised, a *stalled* / *falling* chip |
| **W2** a trainee's page | per area the level and proficiency · the REHEARSAL card saying why the next one is not open (cool-down left, re-training owed — T-56) · the weekly proficiency chart with the ready line · the attempts grid (no shot-level data, T-36) |
| **W3** the instructor's forms | new trainee (validated by the shared Contracts rules, T-94) · reset PIN (a new PIN shown ONCE) · release a level (a required reason) — each a ProgressEvent (T-57) |
| **W4** a scenario's statistics | pass rate, the score histogram with the pass line, the most often failed indicators with their icons, the pass-rate trend |

## 26. The FIRST training type to build management on — CHECKPOINT NAVIGATION, not marksmanship *(🔒 user, `2026-11-29`)*

> *"our marksmanship training has evolved into something pretty big and rich which feels more like a separate effort, not a prerequisite for training
> management. i would like to develop and test the training management on something simpler. What could it be?"*

**INVENTORY (§26):** the objective kinds (`BehaviorNames.cs:359-366`: `ReachArea`, `HoldArea`, `ClearAreaObjective` …; `TimeTo`, `Count`, `NoHarm`, the
composites `WeightedMean` / `AllMustPass`) · `ReachAreaBehavior.cs:14-15` (*"at least MinMen of the subject's men inside the area; Failed at the deadline"*) ·
`sr-objectives-march` (a march judged by `ReachArea` + deadlines under a `WeightedMean`) · the scripted body (`ScenarioChecks.cs:417-437`: `do: {possess}` +
`body: {walk: [x, y] | a unit, use}`, used by `dv-device-pickup`) · the generic debrief `TraineeDebrief` (PH-6, per-man GO / NO-GO cards from a
`MemberEvaluation`; `player-station` and the showcases use it).

| the choice rests on | code — how it IS |
|---|---|
| a man's arrival at a place, by a deadline, is ALREADY a scored objective (`ReachArea`, subject = the trainee, `minMen` 1), and several roll up into a GO / NO-GO by a weighted composite | ✅ `ReachAreaBehavior`, the composites; `sr-objectives-march` runs it |
| a trainee's per-man GO / NO-GO cards are ALREADY drawn by the generic debrief | ✅ `TraineeDebrief` |
| a regression scenario can ALREADY possess a man and walk him to points | ✅ `do: possess` + `body: walk` |
| ⇒ **no new simulation code** is needed: every new line of code is TRAINING MANAGEMENT's own | |

| # | decision | why |
|---|---|---|
| T-108 | ⭐⭐⭐ **the first training type is CHECKPOINT NAVIGATION** (area `navigation.checkpoints`, domain *tactics / movement*): the trainee, possessed (FPS), moves through a set of checkpoints in order within time limits, avoiding a forbidden area. Every indicator is an EXISTING objective: checkpoints reached (`ReachArea` per checkpoint, subject = the trainee), time to each (`TimeTo` / the deadlines), the whole course's time, and a **forbidden area** (an existing area objective, failed if he enters it). The debrief is the **GENERIC controller on `TraineeDebrief`** (T-50): no type-specific controller is needed. | 🔒 user (*"something simpler"*); ⭐ it exercises EVERY management piece with zero new simulation code |
| T-109 | ⭐⭐ **its plan** (`data/shared/training/plans/navigation.json`, seeded, T-59): Level 1 *Basic*: **N-1** training, 3 checkpoints, generous limits, the route drawn on the map; **N-2** rehearsal, 3 checkpoints, tight limit. Level 2 *Qualified* (unlocks after N-2 GO): **N-3** training, 5 checkpoints, no drawn route, a forbidden area; **N-4** rehearsal. Scenarios in `scenarios/training/navigation/` and `scenarios/rehearsal/navigation/` on an existing terrain (test-town), each with its `checks.json` | two levels, training + rehearsal at each: enough to prove unlocks, the cool-down + re-training rule (T-56), proficiency, the recommender |
| T-110 | ⭐⭐ **what it proves, slice by slice**: TR-S2a (rules engine, injected clock) · TR-S2b (the seed: a dev trainee + the navigation plan ready) · TR-S2c (log in → choose N-1 → brief → run → the GENERIC debrief → the attempt recorded with its indicators → N-2 unlocked → a NO-GO on N-2 → refused until the cool-down and the re-training) · TR-S3 (web app pages W1–W4 over real navigation attempts) · TR-S4 (the station screens; the HUD bars on `hud.own-evaluation`: "next checkpoint", "time left") · TR-S5 (the ended phase) | the whole management stack on one type that already runs |
| T-111 | ⭐ **the regression proof is a scripted trainee**: each navigation scenario's `checks.json` possesses the trainee and walks him through the checkpoints (`body: walk [x, y]`), once fast (expect the GO, the attempt's indicators, N-2 unlocked) and once too slow (expect the NO-GO, the rehearsal refused before the cool-down) | R-4277: machine-judged, headless |
| T-112 | ⭐ **marksmanship becomes its OWN effort** that plugs in later through the same seams (its area, its debrief controller, its aggregates); its slices TR-S1a–e no longer gate training management | 🔒 user (*"more like a separate effort, not a prerequisite"*) |

**Rejected — one line each:**
- *Rangefinder / observation drill.* It needs the new device-output reader (T-17) and a range-error measure: new code outside management.
- *Archery* (`bw-archery-contest` already scores rings). The contest is AI archers; a trainee bow drill needs targets, lanes and courses, i.e. marksmanship's work again.
- *A squad tactics scenario* (`MemberEvaluation` showcases). Too much else running (AI, combat, randomness) for a deterministic first proof of management.
- *Marksmanship M-1 first.* It needs the rifle device, scoring faces and the per-shot record before management can be tested at all: the user's own concern.

| # | question | lean |
|---|---|---|
| Q-41 | the forbidden area's objective | ⭐ an existing area objective inverted (the trainee's man INSIDE it fails it). ⚠ Which existing kind expresses "never enter" exactly is to be checked when N-3 is written; if none does, one tiny objective kind is the only new sim code, and N-1 / N-2 do not need it |

## ⛔ HISTORY — §19a.4 as first designed (a Player joining a shared cluster), SUPERSEDED `2026-12-02` by R-1059

⛔ **Do not quote this as current.** It designed the flow on the CGF server with the Player as a remote screen (`RemoteTrainingStation`, `StationViewTopic` / `StationVerbTopic`, `RemoteSeatProxy`, a windowed cluster tier). An independent review found 3 blockers and 5 major gaps, and it contradicted T-29. The user then ruled R-1059. The full text is in git at `db365b9f5b` (`docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md` §19a.4) for the shared-world stage (T-39).
