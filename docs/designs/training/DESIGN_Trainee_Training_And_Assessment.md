<!--STATUS
state: LIVE
build-state: DESIGN — initial ideas recorded, OPEN for discussion (user, `2026-11-28`: "lets pls start writing a design document by recording the initial ideas and then we will be thinking about the whole concept and discussing improvements")
updated: 2026-11-28 (first draft — the user's ideas, the inventory, the proven approach, a first model, the questions)
current-answer: §0 the user's ideas · §1 what exists · §2 the proven approach · §3 the model (diagrams) · §4 the storage API · §5 the trainee station flow · §6 skill and recommendation rules (first cut) · §7 the questions with leans
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - ../../EXPLAINER_Scenario_Evaluation_And_Direction.md — OWNS what a scenario scores (objectives, measures, composites, pass marks, MemberEvaluation, ExerciseResult — §6, §8); THIS design consumes their results per trainee
  - ../../DESIGN_Scenario_Rules.md — OWNS the rules engine that computes the scores (§00.8, §00.11)
  - ../../DESIGN_Player_HUD_And_Debrief.md — OWNS the Player's briefing screen (§10) and the trainee debrief; the self-training flow reuses both
  - ../../DESIGN_Content_Layout.md — OWNS the NAS tree (the shared drive) — the training data gets its folder there, behind the API
  - ../../DESIGN_Scenario_Regression.md — OWNS checks.json (machine-judged expect rows) — a different purpose (engine regression), named so the two are not confused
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

## 3. The model — first cut

```mermaid
classDiagram
  direction LR
  class Trainee { MilitaryId «the key» · FirstName · MiddleName · LastName · Unit · CreatedAt · Active }
  class SkillArea { Id · Name · Description · Levels 1..N (names, e.g. Basic · Intermediate · Advanced) }
  class SkillRequirement { Area · Level }
  class TrainingPlan { Id · Name · Version · Areas · Steps }
  class PlanStep { Scenario (path on the NAS) · Kind Training or Rehearsal · Area · Level · Requires SkillRequirement[] · Unlocks (a Rehearsal: Area → Level) }
  class ScenarioAssessment { Indicators[] · Pass rule · Duration limit — FROM the scenario's own objectives and measures }
  class Indicator { Id (an objective / measure in the scenario) · Name · Unit · Pass mark · Weight · Skill area }
  class Attempt { Id · MilitaryId · Plan · Step · Scenario + its version · Started · Ended · Outcome GO / NO-GO / Aborted · Indicator values · Recording ref · Station }
  class TraineeProgress { MilitaryId · per area: Level + proficiency · per plan: last step, history }
  class Recommender { Next(trainee, area) → steps, reasons }
  class ITrainingStore { <<API>> trainees · plans · attempts · progress }
  TrainingPlan *-- PlanStep
  PlanStep --> SkillRequirement : requires
  PlanStep --> ScenarioAssessment : the scenario's
  ScenarioAssessment *-- Indicator
  Indicator --> SkillArea
  Attempt --> Trainee
  Attempt --> PlanStep
  TraineeProgress --> Trainee
  TraineeProgress ..> Attempt : derived from
  Recommender ..> TraineeProgress
  Recommender ..> TrainingPlan
  ITrainingStore ..> Trainee
  ITrainingStore ..> TrainingPlan
  ITrainingStore ..> Attempt
  ITrainingStore ..> TraineeProgress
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

## 6. Skill level and recommendation — first-cut rules

| rule | first cut |
|---|---|
| **level held** in an area | the highest level whose REHEARSAL he passed (GO) — earned only by a rehearsal |
| **proficiency** toward the next level | from his recent TRAINING attempts at that level: per indicator, the mean of the last N scores (N = 3), shown as *ready / nearly / not yet* |
| **unlocking** | a step is available when he holds every level it requires; a rehearsal is offered when its training steps are done (or his proficiency says ready — Q-5) |
| **recommendation** | in the chosen area at his next level: ① a rehearsal if he is ready; else ② the training step whose indicators are his weakest; else ③ one he has not done; never a locked step; each with a one-line *why* |
| **failed rehearsal** | stays at his level; the debrief names the failed indicators and recommends the training steps that train them |

## 7. Questions — leans for the discussion

| # | question | lean |
|---|---|---|
| Q-1 | **log-in**: the military id alone, or with a PIN / password? | an id + a short PIN set by the instructor — a shared station must not let anyone record results under another man's id |
| Q-2 | **who writes plans and skill areas** | JSON on the NAS by hand first (as the user said); an instructor's plan editor in HROT later |
| Q-3 | **where the indicators are declared**: in the scenario or in the plan? | in the SCENARIO (its own objectives / measures, each tagged with a skill area and marked as an indicator) — the plan only references scenarios; one scenario serves several plans |
| Q-4 | **the level scale** | per area, 3–5 named levels; a requirement can name another area's level (*designation L2 needs observation L1*) |
| Q-5 | **when is a rehearsal offered** | when his training proficiency says *ready*; the instructor can open it anyway |
| Q-6 | **retakes** | training: any time; rehearsal: after a cool-down or an instructor's release — so it is not passed by repetition |
| Q-7 | **skill decay** | later: a level carries the date it was proven; past a validity period it shows *refresh due* (not lost) |
| Q-8 | **team scenarios** (several trainees in one run) | one attempt per trainee from his `MemberEvaluation` scores; the team result is context |
| Q-9 | **instructor powers** | see every trainee's history, reset or set a level (with a reason, recorded), release a rehearsal, abort a run |
| Q-10 | **when does the run end** (the sentence was cut off) | when the scenario's result is final (its objectives achieved / failed), at its time limit, or when he gives up — an abort records *Aborted*, never a NO-GO |
| Q-11 | **which unit is he in the scenario** | the scenario names its TRAINEE seat (a playable unit with deploy role *trainee*); the station possesses it at start — no lobby |
| Q-12 | **interoperability** | the attempt record shaped like an xAPI statement so an LMS / LRS export is a mapping |
| Q-13 | **personal data** | names and unit only, on the NAS with its access rights; the military id is the key; a trainee can be deactivated, not deleted (his attempts stay) |
| Q-14 | **evidence** | every attempt links its recording (the existing archive), so a debrief or an instructor can jump to the moment an indicator was earned or lost |
