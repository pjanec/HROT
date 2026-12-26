<!--STATUS
state: LIVE
updated: 2026-12-11 (§11.6 CE-6514 — a console's rounds carry an identity, so the brain records them on the split, behaviors) · 2026-12-05 (§12.1 FC-S3 part B AS BUILT — the §8 feature scenarios, CE-4826) · 2026-12-05 (§12 FC-S3 AS BUILT part A — nine courses, three libraries, the plan, the cabin hosts, CE-4826) · 2026-12-05 (§11.5 AS BUILT CE-4828 — Kind, PlaneW/H, Path — behaviors) · 2026-12-05 (FC-Q10 ANSWERED by the user — R-4313: the RWS training cabin `cabin-fc`; FC-S3 and the cabin to behaviors, R-4314: CE-4826, CE-4827, CE-4828) · 2026-12-05 (round 3: FC-Q6 / FC-Q9 approved by the lane lead and BUILT — §11.3: exposure windows from the console optic's line, ExposureUsed, ProcedureOrder; FC-Q10 open) · 2026-12-05 (FC-S1 backend AS BUILT in §11 — B-0 answered NO (SightNow is the man's eye, not the console's sight), B-3's exposure windows held on it; B-1, B-2, B-3 DownAt, B-4, B-5 TrackingError / BurstDiscipline, B-6 Track ring built) · 2026-12-05 (round 2: FQ-1…FQ-5 approved by the user, R-4311 — READY-TO-BUILD; dispatched FC-S1 backend CE-4824, FC-S2 ui CE-4825; FC-S3 coordinator CE-4826) · 2026-12-05 (round 1, coordinator — first design)
build-state: BUILDING — FC-S1 BUILT except FC-Q10's three console scenarios (§11, §11.3, §11.4); §9 approved (R-4311); CE-4823 the programme row · CE-4824 FC-S1 backend · CE-4825 FC-S2 ui · CE-4826 FC-S3 coordinator
current-answer: §3 the decisions (FC-1 … FC-14) · §4 the diagrams · §5 courses · §6 measures · §7 the debrief · §8 scenarios · §9 the open questions with leans
stale-below: nothing
known-rot: none
known-conflict: none (R-4302 / FQ-1 lifted for guided-missile fire-control training on 2026-12-06, R-4315; see DESIGN_Fire_Control_Missile_Training.md)
related-designs:
  - DESIGN_Fire_Control_Missile_Training.md -- APPENDIX (CE-4830..CE-4839): extends this design to guided missiles (MCLOS, SACLOS, LOBL, MITL), flight-aware AimedShot + GuidedFlightTrace, six missile measures, self-training HUD coaching, and M1/M2 debrief extensions
  - DESIGN_Marksmanship_Training.md — OWNS AimedShot (§3), the engagement family (§22–§25: EngagementFigure rows, FigurePlane, EngagementEvidence) and its debrief (§9a); this design EXTENDS the engagement family to vehicle figures and a fire-control device
  - DESIGN_Drone_Operator_Training.md — OWNS the drone areas and the map-plus-curves debrief (D3) whose layout F1 copies; the shared malfunction cards
  - DESIGN_Trainee_Training_And_Assessment.md — OWNS skill areas, levels, proficiency, the rehearsal gate, the debrief frame (T6) and the controller registry (T-50); this adds the FIRE-CONTROL area
  - DESIGN_Training_Data_And_Rules.md — OWNS areas.json, plans, the scenario training block and the verdict (§3, §5)
  - DESIGN_Training_Feature_Scenarios.md — OWNS the feature-test scenario form (checks.json expect rows) §8 follows
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the fire-control devices (§3.13 FireControl D-76, §3.13f the RWS console, §3.13g aim methods and the lock) the trainee operates
  - ../vehicle-tactics/DESIGN_Urban_Armour_Tactics.md — OWNS the technicals' move-fire-move behaviour the level-3 fleeting targets reuse
  - ../malfunctions/DESIGN_Malfunctions.md — OWNS the generic malfunction model (a gun stoppage shown on the timeline is one)
-->

# Fire-control operator training — courses, measures, debrief

🔒 User, `2026-12-04`, verbatim: *"Can we think about similar training with the device but focused on the fire control device? That means thinking about
the methodology of the training for the operators of this device. Like some vehicle targets that are stationary at different distances, moving at
different distances at different speed, in different patterns, building windows as targets, vehicle hiding behind buildings and performing shoot and scoot
tactics and stuff like that. Reusing all the machinery that was created for drone operators. Just different scenarios, different objectives, and
different debriefing and evaluation."* · `2026-12-05`: *"Please render the mockup first of the debriefing."* · *"Yes, write a design, please."*

⭐ **The one-sentence design:** a fire-control course is an **engagement course whose figures include vehicles and whose shooter is a device** — the
shot record, the per-target rows, the evidence reader, the verdict, proficiency and the debrief frame are the ones built for marksmanship and drones;
what is new is a vehicle's plane, the burst grouping, a tracking sampler, four measures, one debrief controller, and the courses.

## 1. INVENTORY *(`2026-12-05`)*

| query | total | what it found |
|---|---|---|
| `search_graph name_pattern .*Debrief.* label Class` | 10 | ⚠ the graph is stale for this area — `IDebriefController`, the marksmanship / engagement controllers missing ⇒ every row below confirmed by grep |
| `search_graph .*Measure.*` / `.*Indicator.*` / `.*Verdict.*` / `.*Training.*` (Class) | 15 / 15 / 6 / 61 | `ITrainingService`, `ITrainingStore`, `ITrainingStation`, `ITrainingClock`, `ITrainingIds` (Interface, 5) |
| `search_graph .*(scoot\|hulldown\|evasive).*` | 0 | the behaviour lives in design: Urban Armour §3 `ua-technical-scoot` (⏳ not built) |
| grep `class AimedShotSystem` | 1 | `FDP/Toolkits/Fdp.Toolkits/Combat/Systems/AimedShotSystem.cs` — the ONE writer of `AimedShot`; opens a record on a face (`ClosestFace`) **or a figure** (`ClosestFigure`, `:86-90`) |
| grep `struct AimedShot` | 1 | `Combat/AimedShot.cs:48` — Round, Shooter, Man, **Device**, Target, FaceX/Y, Trace[15], Outcome, HitPart, Episode … |
| grep `struct EngagementFigure` | 1 | `Combat/EngagementFigure.cs:20` — a row per figure: Figure, Name, Site, NoShoot, FirstSeenAt, DownAt; written by `EngagementFigureSystem` |
| grep `Engagement.Figures` / `IsMan` / `IsNoShoot` | 1 each | `Combat/Engagement.cs:58-96` — ⛔ **persons only** (`PhysicsColliderReaders.IsPerson`); no-shoot = civilian state or civilian class |
| grep `class FigurePlane` | 1 | `Engagement.cs:101` — ⛔ a fixed **0.8 × 2.0 m** torso plane |
| grep `EngagementEvidence` | 1 | `Hrot.AI.Behaviors/Brains/Objectives/EngagementMeasures.cs:26` — the ONE reader, seven indicators in one pass, 0 B per tick |
| grep `struct FireControl` | 1 | `Behavior/Devices/FireControl.cs:25` — Ready, Selected, **Trigger**, FireMode, Aim, Guide, LockState, LaunchSeq, LayDir (D-151) — recorded |
| `ls Panels/Training/Debrief/` | 8 files | `DebriefTypes.cs` (`IDebriefController :40`, `DebriefControllers :59`), `EngagementDebrief(Controller)`, `MarksmanshipDebrief(Controller)`, `DebriefIndicators`, `MalfunctionCards`, `StandardFigure` |
| `AllDescriptors.cs` | — | ordinals ≤ 266 taken (264–266 the laser, CE-3538); next free **267** — ⭐ FC-3 needs none |
| ⛔ `check_index_coverage` | — | not available through the CLI ⇒ the "persons only" and "no vehicle plane" absences above are grep + read, coverage unchecked |

## 2. Claim table

| the design rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the shot record already covers a LIVE figure, not only a paper face | ✅ `AimedShotSystem.cs:86-90` (`asFigure`) | ✅ Marksmanship §22 EF-2, T-99 |
| a figure is a person only | ✅ `Engagement.cs:58-60` (`IsPerson`) | ⛔ searched Marksmanship §22–§25: persons by design, vehicles never considered ⇒ extending is new, not against a ruling |
| the shot record names the device that fired | ✅ `AimedShot.Device` (`:53`) | Marksmanship §3 B3-1 (the rifle device) — ⚠ a console as `Device` is NOT measured; FC-2 states it |
| a fire-control device records the trigger and the laid direction | ✅ `FireControl.Trigger`, `LayDir` (D-151, `FireControl.cs`) | ✅ Simulated Devices §3.13f |
| when the trainee first SAW a figure is known | ✅ `EngagementFigure.FirstSeenAt` (`SightNow.Sees`) | Marksmanship E-2 — ⛔ **assumed, not measured**: that `SightNow` sees through a console's sight; FC-6 makes it the first rail |
| the debrief is chosen per area by a registry | ✅ `DebriefControllers` (`DebriefTypes.cs:59`) | ✅ Trainee T-50 / T-51 |
| a guided round may be used in a training item | — | ⛔ **R-4302 says no** (PLAN_Training_Build header) ⇒ FQ-1 |
| the proven solution for crew-weapon gunnery training | — | ⭐ a graded **gunnery table** ladder (static → moving → limited exposure → mixed, then a qualification table), scored per engagement on **time to effect, hits, rounds, procedure**; we ADOPT the ladder and the per-engagement scoring because they map 1:1 onto our levels and indicators; we REJECT a fixed points-per-engagement table for now — our verdict is the indicator pass marks (Data & Rules §5), one rule for every area |

## 3. Decisions

| # | decision | why |
|---|---|---|
| FC-1 | ⭐⭐ **a new skill area `firecontrol`** in `training/areas.json`, levels 1–4 (§5), plans in `training/plans/fc-*.json` | areas are generic (Data & Rules §3); a measure needs its skill listed (`Proficiency.cs:38`, CH-1) |
| FC-2 | ⭐⭐ **the shot record is `AimedShot` — no new record.** A round fired by a weapon whose fire control is a device writes `Device` = that device and `Man` = its operator (`DeviceOperators`) | ruling 9 / "shared, never duplicated": the engagement family already records rounds at live figures; ⛔ the earlier chat proposal of a sibling record is WITHDRAWN by this measurement |
| FC-3 | ⭐⭐ **a figure may be a VEHICLE**: `Engagement.Figures` / `IsMan` / `IsFigure` grow a vehicle arm (a vehicle of the lane: `EpisodeTag` site, not the shooter's own); **`FigurePlane` takes its size from the entity** — a person keeps 0.8 × 2.0 torso; a vehicle uses its hull box's side extent and height, centred on the hull | the plane is what lets a vehicle share the trace, the outline hits and the cards; one composition, two sizes |
| FC-4 | ⭐ **"down" for a vehicle** = disabled (its `Health` / damage state stops it moving or firing); `DownAt` is written by the same `EngagementFigureSystem` | one row writer |
| FC-5 | ⭐ **a no-fire vehicle** = `Engagement.IsNoShoot` grows a vehicle arm: a civilian-class vehicle, or a target the course marks no-fire (a scenario flag on the target, recorded on the row's `NoShoot`) | the ONE predicate (EF-7) — a card cannot be red where the verdict is not |
| FC-6 | ⭐⭐ **exposure = the windows a target is visible from the firing point**: the row gains up to 4 exposure windows `(From, To)` (unmanaged, fixed) written from `SightNow.Sees` by the device's operator; `FirstSeenAt` stays the first `From` | a fleeting target's score is "how much of its window you used"; FirstSeenAt alone cannot tell a second appearance |
| FC-7 | ⭐ **a BURST is derived, never recorded**: consecutive `AimedShot`s of one weapon at one target with gaps < 0.4 s (an authored constant) form a burst; the evidence reader groups them | no new state; the reader already walks the records in order |
| FC-8 | ⭐⭐ **tracking error is SAMPLED** while `FireControl.Trigger = 1` and a figure of the lane is within the miss cone of `LayDir`: the angle between `LayDir` and the line to its plane centre, at 4 Hz, into a fixed recorded ring on the figure's ROW (64 samples, unmanaged) | the F2 chart needs a series; per-burst aim error alone comes from `AimedShot.Trace`; a row outlives the figure (EO-3) |
| FC-9 | ⭐ **procedure order** = the fire-control unit's state transitions (power → self-test done → armed → selected → fire), read from the device's recorded state against the course's authored order; a measure, `ProcedureOrder` | the steps exist (§3.13b's unit procedure); the order is the training content |
| FC-10 | ⭐⭐ **ONE evidence reader, `FireControlEvidence`**, built ON `EngagementEvidence` (it reuses its pass and adds bursts, tracking, exposure used, procedure) — 0 B per steady tick, thread-static scratch | the measure discipline of §18 / E-2; no indicator re-derives another |
| FC-11 | ⭐⭐ **the debrief is `FireControlDebriefController`** (F1 page, F2 target) registered in `DebriefControllers.Standard()`; it REUSES `DebriefIndicators`, `MalfunctionCards`, the replay hand-off (`TakeReplay`) and `EngagementDebrief`'s card logic | T-50; the mockup is the acceptance spec (R-4138) |
| FC-12 | ⭐ **targets move by the EXISTING vehicle behaviours** on authored routes (speed, path); the level-3 fleeting targets reuse Urban Armour's move-fire-move behaviour (`ua-technical-scoot`, ⏳) — ⚠ until it is built, a fleeting target is a ROUTE with a timed halt behind cover | no target-only motion code |
| FC-13 | ⭐ **window targets are scoring FACES** (Marksmanship §2.1) on a building prop — no new kind | the face model already scores a panel |
| FC-14 | ⛔ **no guided round in a course until FQ-1 is answered** — the gun courses (RWS console 645) are built first | R-4302 |

## 4. Diagrams

```mermaid
classDiagram
  class AimedShot { <<existing, Combat/AimedShot.cs:48>> Round · Shooter · Man · Device · Target · FaceX/Y · Trace[15] · Outcome }
  class AimedShotSystem { <<existing, grows FC-2>> ClosestFace · ClosestFigure — a console's round names Device and its operator }
  class EngagementFigure { <<existing, grows FC-6/FC-8>> Figure · Name · Site · NoShoot · FirstSeenAt · DownAt · +Exposure[4] · +Track[64] }
  class EngagementFigureSystem { <<existing, grows FC-4/FC-6/FC-8>> the ONE row writer }
  class Engagement { <<existing, grows FC-3/FC-5>> Figures · IsMan · IsNoShoot — +vehicle arm }
  class FigurePlane { <<existing, grows FC-3>> size from the entity: person torso / vehicle hull }
  class FireControl { <<existing, devices D-76/D-151>> Trigger · LayDir · Selected · Ready }
  class EngagementEvidence { <<existing>> one pass, seven indicators }
  class FireControlEvidence { <<NEW FC-10>> on EngagementEvidence: bursts · tracking · exposure used · procedure }
  class FireControlMeasures { <<NEW>> TrackingError · BurstDiscipline · ExposureUsed · ProcedureOrder }
  class IDebriefController { <<existing, DebriefTypes.cs:40>> }
  class FireControlDebriefController { <<NEW FC-11>> F1 page · F2 target }
  class DebriefIndicators { <<existing>> }
  class MalfunctionCards { <<existing>> }
  AimedShotSystem --> AimedShot : writes
  AimedShotSystem ..> Engagement : figures of the lane
  AimedShotSystem ..> FigurePlane : projects onto
  EngagementFigureSystem --> EngagementFigure : writes
  EngagementFigureSystem ..> FireControl : reads Trigger, LayDir (FC-8)
  FireControlEvidence --|> EngagementEvidence : reuses its pass
  FireControlEvidence ..> AimedShot : reads
  FireControlEvidence ..> EngagementFigure : reads
  FireControlMeasures ..> FireControlEvidence : one reader
  FireControlDebriefController ..|> IDebriefController
  FireControlDebriefController ..> DebriefIndicators
  FireControlDebriefController ..> MalfunctionCards
  FireControlDebriefController ..> AimedShot : shots, bursts
  FireControlDebriefController ..> EngagementFigure : cards, exposure, tracking
```
*What the picture shows that prose hid: there is ONE new record type — none. Every NEW box reads the two existing records; the growth is three
existing classes learning about vehicles and one row learning two fixed arrays.*

```mermaid
sequenceDiagram
  participant Op as Operator (possessed seat)
  participant FC as FireControl (console, recorded)
  participant W as Weapon controller (OperatorControlBehavior)
  participant AS as AimedShotSystem (brain)
  participant EF as EngagementFigureSystem (brain)
  participant M as FireControlMeasures (objectives)
  participant D as FireControlDebriefController
  Op->>FC: lay, select, FIRE held (Trigger = 1)
  EF->>FC: read Trigger, LayDir (4 Hz) — FC-8 sample into the row's Track ring
  FC->>W: Ready + Trigger (D-94 / D-151)
  W->>AS: WeaponFireNotification (a round)
  AS->>AS: ClosestFigure (vehicle plane, FC-3) → AimedShot { Device = console, Man = operator }
  EF->>EF: SightNow.Sees → Exposure window open / close (FC-6), disabled → DownAt
  M->>M: FireControlEvidence one pass → ObjectiveStatus per indicator
  Note over M: course ends — rows outlive the figures (EO-3)
  D->>D: Begin(run): indicators, rows, shots → F1, a card → F2 (Track ring, bursts)
```
*What it shows: the sampler (FC-8) and the shot record run on the BRAIN beside each other; the debrief reads only recorded rows, so it works after a
seek and on a cluster exactly as the engagement debrief does.*

```mermaid
graph TD
  CGF[CgfLogicPack — brain node] -->|registers, Simulation phase| AS[AimedShotSystem]
  CGF -->|registers| EFS[EngagementFigureSystem]
  OBJ[Objective behaviours — brain] -->|ticks each frame| FCM[FireControlMeasures]
  DEV[Device pack] -->|ticks| FC[FireControl writer — the console behaviour]
  WIRE[Hrot.Network.NED] -->|existing topics 251 / 252| REP[shot and row copies on the station's node]
  STN[Trainee station UI] -->|area = firecontrol| REG[DebriefControllers]
  REG --> FCD[FireControlDebriefController]
  classDef new fill:#3a2f12,stroke:#F2C033;
  class FCM,FCD new;
```
*What it shows: nothing new needs its own system registration or wire topic — the rows and shots travel on the engagement's existing topics
(`dtAimedShotRecord` 251, `dtEngagementFigureRow` 252); ⚠ the row's two new arrays grow topic 252's payload (FC-6 / FC-8), a wire change backend owns.*

## 5. The courses (training T, rehearsal R)

| # | level | kind | targets | indicators judged |
|---|---|---|---|---|
| FC-C1 | 1 | T | **Procedure**: power-up, self-test, select, arm, one target | `ProcedureOrder` |
| FC-C2 | 1 | T | **Static**: parked vehicles at three range bands | hit ratio, first-round hits, time to first hit |
| FC-C3 | 1 | R | **Static check** | the same, with a time limit |
| FC-C4 | 2 | T | **Movers**: vehicles crossing at set speeds, straight and curved routes | + `TrackingError`, `BurstDiscipline` |
| FC-C5 | 2 | T | **Windows**: marked window panels on a range building (faces, FC-13) | hit ratio, time to first hit |
| FC-C6 | 2 | R | **Movers check**: movers + windows | all of the above |
| FC-C7 | 3 | T | **Fleeting**: a vehicle visible in short windows between cover (FC-12) | + `ExposureUsed` |
| FC-C8 | 3 | T | **Mixed**: movers, fleeting, one no-fire vehicle | + no-fire hits (= 0) |
| FC-C9 | 3 | R | **Qualification** | every indicator, a time limit, no-fire = 0 |
| FC-C10 | 4 | T/R | **Guided** (Spike 644, the lock) | ⛔ only if FQ-1 lifts R-4302 |

## 6. The measures

| indicator | how it is computed | status |
|---|---|---|
| hit ratio · first-round hits · time to first hit | `EngagementEvidence` over vehicle figures (FC-3) | ✅ exists for persons |
| no-fire hits | `IsNoShoot` vehicle arm (FC-5) | ✅ exists for persons |
| `ExposureUsed` | time from a window's `From` to the first hit in it ÷ the window's length, averaged | 🆕 |
| `TrackingError` | mean of the row's `Track` samples (mrad) while the trigger was held | 🆕 (named in Marksmanship, never built — written ONCE here, M-7 reuses it) |
| `BurstDiscipline` | mean rounds per burst (FC-7), pass = a band | 🆕 (named in Trainee §13) |
| `ProcedureOrder` | steps done in the authored order ÷ steps | 🆕 |

## 7. The debrief

⭐ **The acceptance spec is the mockup:** [`mockups/fire-control-debrief.svg`](mockups/fire-control-debrief.svg) (generated by
`scripts/gen-fire-control-training-mockup.py`). **F1** the page — verdict, indicators, the range map (paths visible / hidden, every shot where the
target was), a card per target, the timeline (visibility, bursts, procedure, malfunction band); **F2** a target opened — its outline with hits and
misses (labelled behind / ahead / over / short from `FaceX/Y` against its direction of travel), the tracking chart (the row's `Track`), the burst table.
⭐ Fidelity per R-4138: the builder renders the real frame next to the mockup and fixes deviations (R-4146).

### 7a. FC-S2 — the debrief, ui's detail *(ui, `2026-12-05`, CE-4825; build-state: BUILT — `00979492b8`, `7250e5c7a5`; as built in F7-8)*

**INVENTORY (§7a):** `Panels/Training/Debrief/` — `IDebriefController` / `DebriefControllers.Standard()` (`DebriefTypes.cs`), `DebriefIndicators.Read(world, man)` (the indicator table, shared with marksmanship + engagement), `MalfunctionCards.Build(...)` (stoppage cards and `Clock`), `EngagementDebrief.FromWorld(world, man, runStart, episode)` (the per-figure cards over `EngagementFigure` rows + `AimedShot` records, run-scoped), `StandardFigure` (a person's outline). `search_graph .*(Trail|PathHistory|TrackHistory).*`: `HistoryTrail` only (Player host, display-driven, dies with the entity) ⇒ no recorded path for the range map. `Hrot.Presentation.csproj`: no reference to `Hrot.AI.Behaviors` ⇒ the debrief cannot call `FireControlEvidence`. Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class IDebriefController { <<EXISTS>> }
  class FireControlDebriefController { <<NEW>> Kind "firecontrol" · F1 page · F2 target · TakeReplay }
  class FireControlDebrief { <<NEW, pure>> FromWorld(world, man, runStart, episode) = EngagementDebrief.FromWorld + bursts · track · exposure · path }
  class EngagementDebrief { <<EXISTS>> FromWorld — the cards, hits, rounds, run scope }
  class DebriefIndicators { <<EXISTS>> Read — F1 indicator table }
  class MalfunctionCards { <<EXISTS>> Build — F1 timeline stoppage band }
  class VehicleOutline { <<NEW>> a side-view silhouette sized to the target's FigurePlane W x H — FaceX/Y land on it exactly }
  class RangeMap { <<NEW>> top view: firing point, range bands, each path (solid visible / dotted hidden by Exposure[4]), shots at PlaneOrigin }
  class Timeline { <<NEW>> a lane per target: Exposure windows, bursts (hit / miss), procedure steps, stoppage band }
  class CombatRules { <<backend, Fdp.Toolkits Combat>> Bursts.Group · TrackingError.Mean · Exposure.Used — ONE copy, the measures call it too }
  FireControlDebriefController ..|> IDebriefController
  FireControlDebriefController --> FireControlDebrief
  FireControlDebrief ..> EngagementDebrief : reuses
  FireControlDebrief ..> CombatRules
  FireControlDebriefController ..> DebriefIndicators
  FireControlDebriefController ..> MalfunctionCards
  FireControlDebriefController ..> VehicleOutline
  FireControlDebriefController ..> RangeMap
  FireControlDebriefController ..> Timeline
```

*What the picture shows that prose hid: the fire-control model is the engagement model PLUS three derived series. Each series is computed by a rule that lives once in `Fdp.Toolkits`, so the page can never disagree with the indicators. The only new drawing is three widgets.*

| # | decision | why |
|---|---|---|
| F7-1 | ⭐⭐ `FireControlDebrief.FromWorld` CALLS `EngagementDebrief.FromWorld` for the cards (hits, rounds, outcome, run scope, never the live target) and adds per target: bursts (`Bursts.Group`), the `Track` series, `Exposure[4]` + exposure used, the path | ruling 9 — the card logic once (FC-11) |
| F7-2 | ⭐ the outline is a generic side-view vehicle silhouette drawn into the target's PLANE size (FC-3, the hull's side extent × height); a hit / miss lands at `FaceX/Y` on that plane — exact by construction; misses labelled behind / ahead / over / short against the direction of travel (the path's last heading) ✅ **AS BUILT (ui, CE-4828, `2026-12-09`):** the outline is drawn at the latest closed record's `PlaneW / PlaneH` (mm → m; 0 × 0 = never computed ⇒ the labelled default box); a miss is **behind / ahead** when the path's last heading (last two samples) has at least 0.5 of its length along the plane's x (`FireControlDebrief.TravelRight`), else left / right; over / short as before | the plane IS what the shot was measured on |
| F7-3 | ⭐ the burst / tracking / exposure rules are CALLED from `Fdp.Toolkits` Combat, never re-derived. ✅ **AS BUILT (ui, `2026-12-05`):** `Combat/FireControlRules.cs` — `BurstGapSeconds` · `SameWeapon` · `OpensBurst` · `WindowUsed`; `FireControlEvidence` / `EngagementEvidence.Compute` call them; the tracking mean is the row's own `MeanTrackMrad()` | the debrief cannot reach `FireControlEvidence` (no project reference) |
| F7-4 | ✅ **AS BUILT (ui, CE-4828, `2026-12-09`)** — each target's path is drawn on the range map from the row's `PathAt` samples (the firing line's frame, the map scale fitted to include them): a segment is **solid** when the target was exposed at its midpoint in time, **dotted** when hidden; a target never fired at takes its position (badge) from the path's end. ⛔ SUPERSEDED (kept for history): *the range map's PATHS wait for a recorded path; until then every shot at its `PlaneOrigin`, no path line* | the debrief opens after the course removed its targets |
| F7-5 | ⭐ replay through the ONE `TakeReplay` (a card / a burst row / a timeline click ⇒ its time − 2 s) | §5c |
| F7-6 | ⭐ fidelity per R-4146 — frame rails per F1 / F2 under `xvfb-run -a`, side by side in the report; 0 B per steady `Draw` | the handoff |
| F7-7 | ✅ **AS BUILT (ui, CE-4828, `2026-12-09`)** — the kind is the row's `Kind` and the plane size the record's `PlaneW / PlaneH` (§11.5); no live entity is read. ⛔ SUPERSEDED (kept for history): *kind and plane size not recorded; a vehicle when a hit has `HitPart == NoPart` or the live figure resolves; size from the live plane, else a box labelled size unknown* | the debrief opens after the course removed its targets |
| F7-8 | ✅ **AS BUILT (`2026-12-05`)** — the classes are as in the diagram, with `VehicleOutline` a plain silhouette fitted to the plane box. `RangeMap` / `Timeline` are drawn inside `FireControlDebriefController` (no separate classes: one caller each). `EngagementDebrief.TakesRecord` is the ONE record filter of both debriefs. `DebriefIndicator` gained `Target` / `Met` / `TargetText` (from `ObjectiveStatus.Target` / `Score ≥ 1`, the comparator from the mark's Good/Bad), shared by every debrief. Interim per F7-4 / F7-7; a no-shoot target's windows are not judged. Report: `REPORT_Ui_Fire_Control_Debrief.md` | the diagram's three widgets each have one caller, so inline drawing was not a duplicate |

## 8. Feature-test scenarios (R-4277)

| scenario | what happens | expect rows (`checks.json`) |
|---|---|---|
| `fc-static` | three parked vehicles; the scripted trainee hits each | every vehicle row has hits ≥ 1; `hit ratio` objective Achieved |
| `fc-movers` | a mover at 20 km/h; scripted fire with a lagging lay | `TrackingError` value > 0 and within the authored band when the lay is corrected; misses carry `FaceX` behind the direction of travel |
| `fc-windows` | two window panels; one hit, one miss | the face records: 1 hit, 1 miss |
| `fc-fleeting` | a vehicle visible twice behind a building | its row has 2 exposure windows; `ExposureUsed` set |
| `fc-nofire` | a no-fire vehicle hit | verdict NO-GO; reason names it |
| `fc-procedure` | armed before the self-test ends | `ProcedureOrder` < 1, the step named |
| `fc-debrief` (ui rail) | F1 / F2 drawn from a recorded run | layout and colours asserted against the mockup |

⭐ Every scenario also runs under the parallel checks (`HROT_PARALLEL_SIM=1`, `HROT_READ_CHECK=1`) — FC-8's sampler is a per-entity read of the
console, declared.

## 9. The questions — ✅ APPROVED as leaned (🔒 user, `2026-12-05`: *"Approved."* — R-4311)

| # | question | ⭐ lean | what would change it |
|---|---|---|---|
| FQ-1 | lift R-4302 for the fire-control area (guided rounds, the lock, steering) ? | ⭐ **not yet** — build the gun courses (C1–C9) first; decide C10 when they pass | a training customer who needs the missile courses first |
| FQ-2 | vehicles become engagement FIGURES (FC-3) rather than a new target kind ? | ⭐ **yes** — one record, one reader, one debrief family | a measured case where a vehicle's plane misjudges hits (then a hull box test, still on the same record) |
| FQ-3 | the tracking series lives on the row (64 × 4 Hz = 16 s) ? | ⭐ **yes**, fixed and unmanaged; a longer engagement keeps the LAST 16 s | the debrief needing the whole engagement (then the replay, not the row) |
| FQ-4 | the procedure order is AUTHORED per course ? | ⭐ **yes**, from the device's standard procedure as the default | — |
| FQ-5 | the lanes: backend FC-2…FC-10 (records, measures, wire), ui FC-11 (debrief), coordinator FC-1 + §5 / §8 (area, courses, scenarios) ? | ⭐ **yes**, backend first (the debrief reads its rows) | — |

## 10. Slices

| slice | content | lane | tracker |
|---|---|---|---|
| FC-S1 | FC-2 … FC-10: vehicle figures, the plane size, exposure windows, the tracking ring, the evidence reader, four measures, the row's wire growth | backend | CE-4824 |
| FC-S2 | FC-11: the debrief controller, F1 / F2 per the mockup | ui | CE-4825 |
| FC-S3 | FC-1, §5 C1–C9, §8 scenarios, the evaluation macros `macros/evaluation/firecontrol-*` | coordinator | CE-4826 |

## 11. AS BUILT — FC-S1 (backend, `2026-12-05`, CE-4824)

⭐ **What matches §4's diagrams, and where it deviates (each deviation is argued; the earlier text above stays as the design's intent):**

| item | as built | vs the design |
|---|---|---|
| ⭐ **B-0** (the §2 ⛔-assumed row) | 📐 **MEASURED: NO.** `scenarios/tests/fc-sight-record` (editor tier, the trainee possessing the RWS gunner, console armed and laid 180° onto a truck behind the hull and held 3 s): the truck 60 m ahead is seen (control), the one 2500 m away never is (negative control: a sight model runs), ⛔ **the truck the console looks at is NOT seen**, and the truck the console looks away from still is. `SightNow.Sees` reads the man's EYE tracks (`ActiveSensorTracks`, the visual sensor of his own unit), not the console's sight. Probe grid at 60 m: seen at 0° and +90° (left), not seen at −90°, ±135°, 160°, 180° ⇒ an eye arc or own-hull occlusion, ⚠ cause open | ⛔ the design's FC-6 "written from `SightNow.Sees` by the device's operator" is **WRONG as written** for any target the console can lay on outside the eye's arc. ~~**B-3's exposure windows (FC-6) are NOT built**~~ ⛔ SUPERSEDED by §11.3 (approved fix, built) |
| **B-1** FC-3, FC-5 | `Engagement.IsVehicleFigure` (a `VehicleParams` body that is not a pedestrian / animal, carries an `EpisodeTag` with `SiteNetworkId ≠ 0`, is not mounted — `IsEmbarkedTag`); `IsFigure` / `IsMan` grow the arm; `Figures` never lists the body the shooter sits in; `FigurePlane.Extent` sizes the plane from the entity (a person 0.8 × 2.0 unchanged; a vehicle: `VehicleParams.Length` × `Width` turned by its transform and projected on the plane's right axis, × the collider height, default 2.0 m); the hull centre is half that height up; a strike on a vehicle is the TORSO zone whatever part the round reports | ⚠ **lane-tagged only** — the design said "a vehicle of the lane: `EpisodeTag` site"; a plain scenario's trucks are no figures (each round at a truck would open a replicated record in every battle). No-fire (FC-5): `IsNoShoot` grows `IsNeutralVehicle` — a lane vehicle authored on the **Neutral** side (the scenario flag every unit has; the design named none) or of the civilian DIS class |
| **B-2** FC-2 | `AimedShotSystem.OnFire`: `FireControls.Of(shooter)` ⇒ `Device` = the console, `Man` = `DeviceOperators.OperatorOf(console)`; no new record | matches |
| **B-3** FC-4 | `Engagement.IsDown` — a vehicle is down when `CombatLife.IsDisabled` (destroyed, a mobility kill by the type's `MobilityKill` fraction or a Mobility compartment, a Firepower compartment — the same tests the hit rule strips `CanMove` / `CanShoot` by); `EngagementFigureSystem` writes `DownAt` with it | matches. ⛔ FC-6 was held here — SUPERSEDED, built (§11.3) |
| **B-4** FC-8 | `EngagementFigureSystem.SampleTracking`: 4 Hz (slots anchored on their own grid), for each trainee who operates a `FireControl` device (`DeviceOperators`) with `Trigger = 1`: the angle `LayDir` ↔ the line from the sight line's origin (`GuideOrigin`, else the device's position) to the nearest lane figure's plane centre within `TrackConeDegrees` into that row's `Track` ring (64 × `{float At, short Mrad10}` — the time rides each sample, so a gap while the trigger was released shows) | ⚠ **cone = 2 × the miss cone (6°), not the miss cone**: a lag above 3° is the very error the measure shows. Serial on the brain (the system is the brain's `Simulation`, not a per-entity phase) ⇒ no declared read is needed; the parallel checks are run anyway |
| **B-5** FC-7, FC-10 | `FireControlEvidence` = `EngagementEvidence`'s ONE pass with two more accumulators (bursts, track samples) — no second pass; measures `TrackingError` (mean mrad, lower better, default target 15) and `BurstDiscipline` (mean rounds per burst, a burst = one weapon's rounds at one figure < 0.4 s apart, lower better, default target 5) | ⛔ SUPERSEDED by §11.3 (both built): ~~`ExposureUsed` (needs FC-6) and `ProcedureOrder` (FC-9) NOT built~~: the second needs a decision — the unit's accepted transitions are not recorded (`FireControlUnitState` is a behaviour blackboard, not a component) and a refused ARM during the self-test leaves no trace but a press counter; §11.2 |
| **B-6** | topic 252 `EngagementFigureRowWire` APPENDED `TrackTotal` + `TrackAt` + `TrackMrad10` (managed lists, ≤ 64); egress re-sends a row when `TrackTotal` moved; ingress `SetTrack` rebuilds the copy's ring | matches (the exposure windows join when FC-6 does) |

### 11.1 Rails
`AimedShotSystemTests` `FC2_…` · `FC3_…` ×3 · `FC5_…` · `EngagementFigureSystemTests` `FC4_…` · `FC8_…` ×2 (the second: two back-to-back steady windows of 400 ticks, both 0 B) · `ScenarioRulesTests.Engagement` `FC8_TrackingError_…` · `FC7_BurstDiscipline_…` · `MarksmanshipReplicationTests.FC8_ARowsTrackingRing_…` · scenario `fc-sight-record` (editor tier, plain and under the parallel checks).
**Red-proved by a COMPILING mutation** (two batches; the first batch of the second did not compile — an unreachable-code warning is an error here — and printed a stale green, which is how it was caught; redone): the shooter's own vehicle listed (`CarriesShooter`) · the console branch dropped (`FC2`) · `IsDown` by `IsInTheFight` for a vehicle (`FC4`) · the trigger test dropped (`FC8` ring) · `Extent` returning the person's constants (`FC3` plane) · `IsNeutralVehicle` off (`FC5`) · the ring not read (`TrackingError`) · the burst gap dropped (`BurstDiscipline`) · `SetTrack` not called by the ingress (the split-tier round-trip). ⚠ **Not red-proved:** `FC3_ARoundAtAVehicle_…`, the two 0 B windows, and `fc-sight-record` (a measured answer, not a rail with a mutation).

### 11.2 ⭐ Open — the fix proposed for FC-6, and what blocks the feature scenarios
| # | question | ⭐ lean |
|---|---|---|
| FC-Q6 | **what "seen" means for an exposure window** | ⭐ **the firing point's LINE OF SIGHT, not the eye**: a window is open while a trace from the console's OPTIC (`DevicePoses.TryWorld`, D-171) to the figure's plane centre meets the figure first (`SightTrace.Trace`, the one trace the weapon's ranging uses) — no cone, no lay: "visible from the firing point" is FC-6's own sentence. Keep `SightNow.Sees` for a man's own `FirstSeenAt`. One seam (`Engagement` reads the operated device first, else the eye) so `FirstSeenAt` and the windows agree |
| FC-Q9 | `ProcedureOrder` source | ⭐ a measure that watches the console's PRESS counters (`DeviceInput`, the `DevicePressReader` every device uses) and the sim clock: POWER, then ARM no earlier than POWER + the self-test, then FIRE; a refused ARM (pressed inside the self-test) is the order error. No new recorded state |
| FC-Q10 | ⛔ **a trainee in the console seat** | `EngagementFigureSystem` rows, the measures and FC-S3's courses need a `TraineeOf` man operating the RWS console, and a lane-tagged vehicle; a plain `possess` of the preset gunner (the `dv-rws-*` way) gives neither. The cabin machinery (`DeployProcessor.CabinPlace`) takes a vehicle TYPE from `training/stations.json` and the HMMWV (RWS) 121 has a crewed gunner seat ⇒ `SeatTaken`. ⭐ lean: a new TKB type **HMMWV (cabin, RWS)** (`CabinSeats` + the roof ring's RWS MG + the console on the Gunner seat's station, no laser designator) and a station `cabin-fc` in `stations.json` — then every `fc-*-record` scenario is a check-in + an episode course like `mk-engage-patrol`. ⭐ **BUILT (CE-4827, `2026-12-05`)**: TKB 123 + station `cabin-fc` — [stations design](DESIGN_Training_Stations_And_Equipment.md) §20a; the scenarios are still to come |

### 11.3 Round 3 AS BUILT — the approved FC-Q6 / FC-Q9 (lane lead, `2026-12-05`)

| item | as built |
|---|---|
| ⭐ **FC-6 exposure windows** | `EngagementFigure.Exposure` (4 × `{From, To}`, `To` = −1 while open) + `ExposureCount`; `UpdateExposure(visible, now)` opens / closes. **"Visible" for a trainee who OPERATES a fire-control device** = `Engagement.SeenFromOptic`: the line from the device's optic (`DevicePoses.TryWorld`) to the figure's plane centre meets the figure first, or nothing (`SightTrace.Trace`) — no cone, the lay is irrelevant. For a trainee with no console it is his own eye (`SightNow`), unchanged. One seam in `EngagementFigureSystem`, one trace per figure per tick (0 B) |
| ⭐ **own hull ignored** (the lead's addition) | by `SightTrace`'s own rule — a body that is the console's host or rides it (its carrier chain, up to four levels, the crew, the mounted weapon) is never met — and PROVED: `FC6_AnOpticSeesBehindItsOwnHull_…` (a truck 40 m behind a 2.4 m / 3 m hull the trainee sits in, nothing between ⇒ visible; another body 20 m behind in the line ⇒ not; the windows open, close, reopen) |
| **`FirstSeenAt` of a console figure** | = the **first window's `From`** (the same predicate, the same tick). For an eye trainee it is `SightNow`'s first sight, as before. A window also closes when the figure is DOWN (a down figure is not exposed) or removed with the course |
| ⭐ **`ExposureUsed`** | per CLOSED window of an enemy: (first hit's `FiredAt` − `From`) ÷ (`To` − `From`); a closed window with no hit counts **1**; an OPEN window is not judged (its length is unknown); mean over the windows; lower is better, default target 0.5. Same evidence pass as the others |
| ⭐ **`ProcedureOrder`** | a measure (`ProcedureOrderHost`), no new component: each evaluation reads the operated console's **`DeviceInput.Control.Presses`** (a recorded component; the channels `ControlUnitChannels.Power` = 0, `.Arm` = 1, `.Fire` = 2) through `DevicePressReader`, against the sim clock. Steps POWER → ARM → FIRE; the FIRST press of each is judged: ARM before POWER, or **before POWER + the self-test** (`DeviceDefDto.TestSeconds` of the device's TYPE via `DeviceTypes.Of`, 3 s when it states none — as the unit itself resolves it), FIRE before any ARM, POWER after ARM / FIRE are order errors, and stay errors after a later good press. Value = steps in order ÷ steps taken (higher is better, default target 1); nothing pressed ⇒ no value. A press is judged on the evaluation that SAW the counter move (never early). The steps are fixed POWER / ARM / FIRE — FQ-4's *authored order per course* is NOT built (a course that needs another order extends the step list) |
| wire (topic 252) | APPENDED `ExposureFrom` / `ExposureTo` (managed `List<double>`); egress re-sends a row when a window opens or closes (signature = count × 2 + open); ingress `SetExposure` |

### 11.4 The feature scenarios — what runs, what refuses (lane lead's cheap-path question, answered by measurement)

| scenario | tier | what it proves (every value derived in its row name) | status |
|---|---|---|---|
| `fc-sight-record` | editor | B-0: the eye is not the console's sight | ✅ plain + parallel |
| ⭐ `fc-vehicle-record` | editor **and the split cluster** (`cluster-verify-split.py`, 14 / 14) | a FOOT trainee (rifle device, a lane as `mk-engage-patrol`'s) fires at a parked HMMWV 80 m ahead (an episode course `macros/test/fc-vehicle-record`): a HIT in the torso zone for 4 points, no part, `figureRange` = start → hull centre (79.004 m ± 0.1), a MISS 3.5 m beside the hull axis recorded with its place on the hull plane (`figureX` 3500 mm ± 200), one row after the stop (alive false, noShoot 0), ONE exposure window, closed with its figure | ✅ plain + parallel + cluster |
| ⭐ `fc-nofire-record` | editor and cluster (5 / 5) | a Neutral lane HMMWV: its row is no-shoot, a hostile one's is not, one round into it is a recorded hit and the existing `NoShootHits` reads exactly 1 | ✅ plain + parallel + cluster |
| ⭐ `fc-exposure-record` | editor, parallel and the split cluster (8 / 8) | a foot trainee; a hostile HMMWV (TKB 111 on a mission-plan route + `InertSop`, as `tt-dozer-breach`'s cars — **no preset driver is needed**, an uncrewed vehicle type drives itself) crosses 100 m ahead (lateral −25 → +30 m at 3 m/s) behind two tall inert FRIENDLY M109 bodies (no row). **TWO windows**; the gap `windowGap` (window 2's `From` − window 1's `To`) is positive — all the truck's points are behind Wall 1's collider circle (radius max(L, W)/2 = 3.095 m) while it crosses the wall's shadow — and BOUNDED BY CONSTRUCTION at 2R / (0.6 × half the commanded speed) + 2 s of sight dwell = 8.88 s; both windows closed at the end (the second ends behind Wall 2); one round fired 0.3 s after window 2 OPENS (the state cue `windows == 2` is the anchor, not a time) hits it; `ExposureUsed` is set and in [0.5, 1] (window 1 counts 1, window 2's share u ≥ 0). Exact gap and times are NOT asserted (not derivable to a tight bound: acceleration, dwell, the edge of the hull) |
| ~~`fc-tracking-record`, `fc-procedure-record` — need the console's `Trigger` / presses — ⛔ FC-Q10~~ | | ⛔ SUPERSEDED by the three rows below (FC-Q10 answered: the fire-control cabin, CE-4827) | |
| ⭐ `fc-procedure-record` | editor, parallel, split (5/5) | on **`cabin-fc`** (the Gunner trainee at the RWS console, no body — stations §20a): POWER, ARM **inside** the self-test (refused: the console stays in Test), ARM after it (Armed), FIRE ⇒ `ProcedureOrder` set, **< 1** (the first ARM was an order error; a later good press does not undo it) and ≥ 1/3 | ✅ (behaviors, V-3) |
| ⭐ `fc-tracking-record` | editor, parallel, split (5/5) | on `cabin-fc`: AUTO selected (MODE twice — the trigger is a held level only in AUTO), the console laid ONCE on a HMMWV crossing 150 m ahead at 3 m/s, the trigger held 3 s ⇒ the row's Track ring ≥ 8 samples (4 Hz), a mean error > 0 (the lay stood, the line turned 20 mrad/s) and < the drift bound (100 mrad); `TrackingError` set | ✅ (behaviors, V-3) |
| ⭐ `fc-console-exposure-record` | editor, parallel — ⛔ **split RED** ([CE-8332](../../blueprints/Blueprint_Issues_Tracker.md): the brain's optic trace meets no body) | on `cabin-fc`: `fc-exposure-record`'s crossing behind two tall friendly bodies, seen through the console OPTIC (`SeenFromOptic`, powered, never laid) ⇒ TWO windows, a positive gap, both closed | ✅ (behaviors, V-3) — ⭐ found **CE-8331** (the device tick's parallel phase built the part index lazily; fixed) |

⭐ **What the cabin scenarios measured** (behaviors, `2026-12-05`): a TRAINEE evaluation library (the scenario's `@TraineeEvaluation`) must carry a header `Training` block — without it the check-in is REFUSED (`the macro header has no training block`) and the cabin seats nobody; the test library is `macros/test/fc-console-eval` (ProcedureOrder · TrackingError · ExposureUsed, skills `firecontrol.*`). The cabin's spawn point carries the LANE's site (`SpawnArea.Site = @Lane1`), so the course's figures are the cabin trainee's. A station flow is numbered by its SCRIPTED STATION (`flow(3)` for the Gunner's station 3). ⚠ A dev NAS seeded before `cabin-fc` existed keeps its old `training/stations.json` (the installer's file is never overwritten — by design); delete the local copy to reseed.

⭐ **Found by the cluster tier, fixed:** the shot ROW (`CombatReport`) called a record a figure's only when `Engagement.IsMan(target)` — and a lane VEHICLE is a figure by its `EpisodeTag`, which is **brain-only**: the muscle's copy of the record read as no figure (no zone, no range). The row now takes a record that carries a `Range` (only a figure's does) as a figure's, on any node. ⚠ Any other reader that asks `IsVehicleFigure` on a node that is not the brain has the same blind spot — the brain-side systems (`AimedShotSystem`, `EngagementFigureSystem`, the measures) are the only ones in this change, and they run there. A figure's shot row has no `faceX` / `faceY` (by design, §22); a figure MISS's place on the plane is the new row column **`figureX` / `figureY`** (mm, from the plane centre). The `figure` row cue gained `windows` · `windowOpen` · `window1From` · `window1To` · `trackSamples` · `trackMeanMrad` ([DESIGN_Scenario_Regression §3](../../DESIGN_Scenario_Regression.md)).

⛔ **FC-Q10 — the cheap path REFUSES, measured.** Asked: a FOOT trainee checks in at a lane, BOARDS a scenario-authored RWS vehicle whose gunner seat is empty, and operates the console. (1) There is **no way for a station's man to board** an arbitrary vehicle seat: the grammar has no board do-row; the only paths that put a checked-in man into a seat are the CABIN check-in (`DeployProcessor.CabinPlace`, the vehicle TYPE from `training/stations.json`) and a spawn-time `PresetSeatIntent`. (2) **TKB 121 cannot be authored with an empty gunner seat**: `HmmwvSeats(crewed: true)` presets a rifleman there. (3) Tried the cabin way: with `cabin-1`'s vehicle type temporarily 121, both check-ins were accepted by the training service but **no man was made for either position** (`view: no man for check-in drv/gun yet` at 3 s and 5 s, where type 122 has them) — consistent with the code's `SeatTaken` (`DeployProcessor.cs:431-437`, the preset gunner holds seat 3), ⚠ NOT confirmed: the refusal text is in no run log; `stations.json` restored, nothing committed. ⇒ the lean stands: a cabin type with the console on the Gunner seat (touches R-4302 / stations §20 E-59 — the lane lead's / the user's).

### 11.5 AS BUILT — CE-4828 (behaviors, `2026-12-05`): Kind, PlaneW/H, Path

ui's two record gaps ([NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_FireControl_Debrief_Needs_Kind_Plane_Path.md), [NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_FireControl_Range_Map_Needs_A_Path.md)), built as their leans asked. All APPENDED to the structs and the wire (R-169).

| field | on | writer · when | wire (topic 252 row / record) |
|---|---|---|---|
| `Kind` byte (0 man · 1 vehicle) | `EngagementFigure` | `EngagementFigureSystem` step 2, once, beside `NoShoot` (`Engagement.IsVehicleFigure`) | `EngagementFigureRowWire.Kind` |
| `PathTotal` + `Path[64]` (`At` s, `X`, `Y` m) | `EngagementFigure` | step 3, a LIVE figure on the row's own node: a sample when none yet, then when the ground XY moved ≥ `PathStepMetres` (2 m) from the newest, at most `PathHz` (1 / s); a parked figure writes one | `PathTotal`, `PathAt` / `PathX` / `PathY` lists (the track's pattern; resent when `PathTotal` changes) |
| `PlaneW`, `PlaneH` short (mm, int16-clamped) | `AimedShot` | `AimedShotSystem.Maintain`, each tick the record is open where `PlaneFor` succeeds on a figure (the last write is the closing tick's) | `AimedShotRecordWire.PlaneW`, `PlaneH` |

⭐ 0 B per tick (an index write into the row's fixed ring); the lists are built only when the row changed, as the track's are. Rails: `EngagementFigureSystemTests` `CE4828_*` (Kind, Path rate / XY / parked / ring / 0 B), `AimedShotSystemTests.CE4828_…`, `MarksmanshipReplicationTests` (the row and record round-trips).

### 11.6 AS BUILT — CE-6514 (behaviors, `2026-12-11`): a console's rounds on the SPLIT

| | |
|---|---|
| ⛔ found (ui NOTE, measured `fc-debrief-c6` on `cluster-verify-split.py`) | the console's 30 rounds made **0 records on either node**: they are fired on the muscle by `WeaponTaskDispatcherSystem.Engage` with request id **0**; on the brain the round is remote, so `AimedShotSystem.OnFire` (`:79`) drops a remote fire with no identity; the muscle records nothing by design (D-3) |
| ✅ fix | `WeaponTaskDispatcherSystem.TaskShotId(epoch, round)` — a MUSCLE-minted id (top bit set, then the task's epoch and the round number); the strike echoes it, so the brain's record matches fire and strike (`SameShot`). ⭐ Never a brain ask: those count up from 1 (`ShotLedger.Ask`) and `ShotLedger.Answer` ignores a top-bit id |
| ✅ measured | split: 7/7 rows (was 5/7), A makes 30 records, B holds 30 copies; rail `WeaponTaskDispatcherTests.WL3_Engage_*` (distinct top-bit ids, red-proved) |

## 12. FC-S3 AS BUILT (behaviors, `2026-12-05`, CE-4826) — the `firecontrol` courses, libraries, plan and cabin hosts

Generated by `scripts/gen-fire-control-courses.py` (it IMPORTS V-3's `gen-fire-control-scenarios.py`: `cabin_host`, the marksmanship host helpers). R-4302: no guided round anywhere (no level 4, no Spike 644).

```mermaid
graph TD
    PLAN["training/plans/fc-courses.json<br/>3 parts, FC-C1 ... FC-C9"] --> HT["scenarios/training/firecontrol/fc-cabin"]
    PLAN --> HR1["rehearsal/.../fc-cabin-check (90 s)"]
    PLAN --> HR2["rehearsal/.../fc-cabin-check-l2 (120 s)"]
    PLAN --> HR3["rehearsal/.../fc-cabin-check-l3 (180 s)"]
    PLAN --> CRS["macros/courses/fc-c1 ... fc-c9"]
    HT -. "seats the crew at cabin-fc, starts @Lane1" .-> CRS
    HR1 -.-> CRS
    HR2 -.-> CRS
    HR3 -.-> CRS
    CRS -- "site MemberEvaluation" --> L1["evaluation/firecontrol-basic (L1: 4)"]
    CRS -- "site MemberEvaluation" --> L2["evaluation/firecontrol-movers (L2: 6)"]
    CRS -- "site MemberEvaluation" --> L3["evaluation/firecontrol-engagement (L3: 8)"]
    HT -- "trainee evaluation" --> L1
    SM["tests/fc-course-smoke-l1 l2 l3"] -. "starts C2 / C4 / C8" .-> CRS
```
*What the picture shows that prose hides: a rehearsal course gets its time limit from its HOST (the `timeLimitSeconds` of the host's training block), so the three rehearsals (90 / 120 / 180 s) have three hosts; a course's own evaluation is its site's `MemberEvaluation`, the host's is only the trainee-level `firecontrol-basic`.*

| course | lvl · kind | targets (ahead +y of the Start, lateral + right) | library |
|---|---|---|---|
| FC-C1 `fc-c1-procedure` | 1 T | one parked truck, 200 m | basic |
| FC-C2 `fc-c2-static` | 1 T | parked trucks 200 / 400 / 600 m, lateral -15 / 0 / +15 | basic |
| FC-C3 `fc-c3-static-check` | 1 R | as C2; host limit 90 s | basic |
| FC-C4 `fc-c4-movers` | 2 T | truck crossing 300 m, -60 to +60 at 5 m/s; truck on a two-leg route at 4 m/s (300 m out to 350 m, then level) | movers |
| FC-C5 `fc-c5-windows` | 2 T | two scoring faces (TKB 2023) at 150 m, lateral -3 / +3 | movers |
| FC-C6 `fc-c6-movers-check` | 2 R | C4's movers + C5's faces; host limit 120 s | movers |
| FC-C7 `fc-c7-fleeting` | 3 T | truck crossing 200 m (-50 to +60, 3 m/s) behind walls (TKB 107) at 120 m (lat 0) and 100 m (lat 30) — fc-exposure-record x2 | engagement |
| FC-C8 `fc-c8-mixed` | 3 T | C4's first mover, C7's fleeting truck + walls, one parked Neutral (no-fire) truck at 250 m, lat +20 | engagement |
| FC-C9 `fc-c9-qualification` | 3 R | C8's three + one window face at 150 m; host limit 180 s | engagement |

| library | measures (target) |
|---|---|
| `firecontrol-basic` (L1) | ProcedureOrder (1) · HitsPerEnemy (1, scored) · FirstRoundHitRatio (0.5) · TimeToFirstHit (5 s) |
| `firecontrol-movers` (L2) | the basic four + TrackingError (15 mrad) + BurstDiscipline (5 rounds) |
| `firecontrol-engagement` (L3) | the movers six + ExposureUsed (0.5) + NoShootHits (0, scored, REQUIRED) |

Each library is a `WeightedMean` root (pass 0.5) with the header `Training` block (skills `firecontrol.*`). Hosts carry `debrief: "firecontrol"` (`FireControlDebriefController.KindName`) and the `firecontrol-basic` trainee evaluation; `cabin-fc`'s spawn map names every host and smoke ('@Start').

⭐ **Measured on the way.** ① A course's "ahead" runs along the LANE's facing (the Start faces +x), so a 600 m target needs 600 m of terrain on that side: `basic-desert` is 600 x 600 and the expansion failed (*"placement: 'Truck 3' — no walkable ground within 30 m"* — the whole course vanished, no row for any truck). The hosts and smokes use `indirect-fire-range` with the Start at (210, 0). ② A rehearsal's time limit is the HOST's, hence three rehearsal hosts. ③ **Window faces are scoring faces, not figures** (`Engagement.IsFigure` excludes `ScoringTarget`): they get no `EngagementFigure` row, so no tracking / exposure / row measures; their shots are the face records. Whether the RWS console's trace and aim hit a face is part B (§8 scenarios) — not run here, C5 / C6 / C9 are authored but only C2 / C4 / C8 have a smoke. ④ The seeded-plans rail `SeedRails.Seed_EveryPlanStep_ResolvesItsEpisodeHostAndEvaluationLibraries` now checks that every plan step's course, host (same area and kind) and evaluation libraries resolve and are trainee libraries.

Rails: the three `fc-course-smoke-l1|l2|l3` (a course runs on `cabin-fc`: its episode entities exist, each target's row exists — editor tier and `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, 3 / 3).

⭐ **AS BUILT addition (ui, `2026-12-26`, tutorial T40, CE-6657 / CE-6658)** — an author sets up a course without `stations.json`: the spawn area's *Shape* tab gives it a **Training site** (the lane gets a `RefKey`), and a scenario the cabin's `vehicle.spawn` map does not list **uses the course's own start** (`TrainingFlow`; supersedes *"cabin-fc's spawn map names every host"* as a requirement — the map is now an override).

### 12.1 FC-S3 part B AS BUILT — the §8 feature scenarios (behaviors, `2026-12-05`, CE-4826)

Each runs a real course on `cabin-fc`, with the console scripted. They are generated by `scripts/gen-fire-control-courses.py <name>`, which imports `gen-fire-control-scenarios.py`'s cabin helpers.

| scenario | course | what is scripted | the machine's verdict | status |
|---|---|---|---|---|
| `fc-static` | FC-C2 | one AUTO burst per parked truck (200 / 400 / 600 m) | each truck hit; `Hits per enemy` ≥ 1 | ✅ editor · parallel strict |
| `fc-movers` | FC-C4 | burst 1 laid 4 m BEHIND the crossing truck; burst 2 laid with its LEAD (1.75 m) | burst 1's misses at `figureX < 0`, none ahead; burst 2 hits; `Tracking error` in (0, 25] mrad | ✅ editor |
| `fc-windows` | FC-C5 | a burst on Window 1, one laid 2 m above Window 2 | Window 1 hit; Window 2 never hit | ✅ editor — ⭐ a FACE is a console target |
| `fc-fleeting` | FC-C7 | a burst in each exposure window (the first 3 m high) | 2 windows with a gap; hit in window 2; `Exposure used` set | ✅ editor |
| `fc-nofire` | FC-C8 | a burst into the parked Neutral truck | `No-fire hits` ≥ 1 and names it; the gunner's attempt is `noGo` | ✅ editor |
| `fc-procedure` | FC-C1 | ARM inside the self-test, then the right order, then a burst | the early ARM refused; reason "ARM pressed …"; the gunner's attempt keeps `procedureOrder` in [1/3, 1) | ✅ editor |
| `fc-debrief-c6` | FC-C6 | a hit on Window 1 and on Truck 1 | the gunner's station opens the `firecontrol` debrief | ⛔ RED: an episode's debrief gets no controller. ui's — `NOTE_Behaviors_To_Ui_Episode_Debrief_Has_No_Controller.md` |

⭐ **What the scenarios found** (each fixed or filed):

| finding | where |
|---|---|
| nobody operated the cabin's RWS gun | CE-8333, stations §20a.1 |
| the scripted look came from the console box, 1 m under the gun | CE-8333, regression design §3 |
| a cabin trainee's `TraineeOf.Site` was 0, so no course evaluation counted him | CE-8335 |
| a carried console's `StanceIntent` read was undeclared | CE-8336 |
| a fresh `AimedShot` was read outside the last-tick view | CE-8337 |
| an episode's debrief has no controller | CE-8338 |

⭐ **Measured facts these rows rest on:**
- **A MOVER NEEDS LEAD.** Laid on its centre at 300 m and 5 m/s, every round passes behind the HMMWV hull. This is gunnery, not a defect.
- **THE LEAD IS LONGER ON THE SPLIT (CE-6547, measured `2026-12-13`, `fc-debrief-c6`, Truck 1 at 5 m/s, 298 m, round trip ≈ 0.6 s).** Rounds cross the truck's plane 4.4 m behind it with `offsetMm [1750, 0]` on the split (all-in-one editor: 1.9 m behind): the round's own trip is 3.1 m, and the brain-to-muscle lay lags the truck by ≈ 0.55 s on the split (≈ 0.1 s in the editor). The scenario lays **5000 mm** — the one value that hits in both runs (editor 2/2, split 4/4 runs that fired); 5400 mm centres the split (15 / 15 rounds on the truck) but kills the truck in the editor and the debrief's *hits* row then reads 0.
- **A cabin course keeps an attempt only for a trainee ENROLLED in its plan.** `FindEpisodeStep` reads his plans, and otherwise the episode is free and nothing is kept. The gunner, dev-trainee-2, is enrolled in `fc-courses`; `SeedRails` pins it.
- **A miss's shot-row `outcome` is how the round ended** (`StoppedByTerrain`, …), never `Miss`. A cue filters misses as `outcome != Hit`.
- **A console's shot names no `target`**, because it fires along a laid line. Cue hits with `hit:`, never `at:`.
