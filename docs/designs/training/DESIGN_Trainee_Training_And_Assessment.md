<!--STATUS
state: LIVE
build-state: DESIGN — initial ideas recorded, OPEN for discussion (user, `2026-11-28`: "lets pls start writing a design document by recording the initial ideas and then we will be thinking about the whole concept and discussing improvements")
updated: 2026-11-28 (round 1 — the user's answers: the run's end, a hashed PIN, indicators and weighted aggregation in the scenario, plan unlock rules, repetition without accumulation, HUD indicators, decay, skills by what he operates, stats and trends; §8–§11) · 2026-11-28 (first draft — the user's ideas, the inventory, the proven approach, a first model, the questions)
current-answer: §8 round 1 (decisions T-1–T-9) · §9 the indicator catalogue · §10 stats and trends · §11 round-2 questions · §0 the user's ideas · §1 what exists · §2 the proven approach · §3 the model (diagrams) · §4 the storage API · §5 the trainee station flow · §6 skill and recommendation rules (first cut) · §7 the questions with leans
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
  class PlanStep { Scenario · Kind Training or Rehearsal · Area · Level · Unlock UnlockRule }
  class ScenarioAssessment { «in the SCENARIO» Indicators · Aggregation (weighted composites) · Pass rule · HUD indicators }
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
| Q-2 | **who writes plans and skill areas** | JSON on the NAS by hand first (as the user said); an instructor's plan editor in HROT later |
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
| T-7 | ⭐⭐ **HUD indicators** — the scenario header lists the indicators the trainee MAY see while he trains, each `shownAtStart` on / off; the instructor turns each on / off during the run by an exercise-control event to that trainee's station (the existing exercise-control path, EXPLAINER §3); the Player HUD draws them as one more `hud.*` feature (`DESIGN_Player_HUD_And_Debrief.md`). ⭐ Lean: a REHEARSAL shows none by default (it is the check, not the lesson) | 🔒 user |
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
| Q-18 | **a step that is both** (a training run that also checks) | no — a scenario is used as training OR rehearsal in a step; the same scenario file may appear as training in one step and rehearsal in another (with different pass marks?) — ⚠ then the pass marks belong to the STEP, overriding the scenario's (to decide) |
| Q-19 | **where the service runs** | on the exercise server (the editor / SimHost node that already reaches the NAS); stations call it over the existing HTTP API — a station never opens the NAS for training data |
| Q-20 | **the HUD indicators' look** | a small panel of name · value · pass mark (green / red) — mockup in the next round |
