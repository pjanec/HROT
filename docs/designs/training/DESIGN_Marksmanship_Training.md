<!--STATUS
state: LIVE
build-state: READY-TO-BUILD — ⭐⭐ dispatched `2026-12-02`: backend (HANDOFF_Coordinator_To_Backend_Marksmanship_Core.md: CE-4798, 4799, 4801, 4802, 4786) · ui (HANDOFF_Coordinator_To_UI_Marksmanship_Views.md: CE-4805…4808) · coordinator (CE-4741, 4800, 4803, 4804) · the BLOCK IS LIFTED (user, `2026-12-02`: "i am lifting the block, we can implement it now"): the rest is tracked as CE-4798…CE-4810, PLAN_Training_Build.md stage 10 · ⭐ the RIFLE DEVICE (TR-S1a) is LIFTED and dispatched to backend (R-4307, `2026-12-01`: *"lifted, give it to backend, go ahead"* — devices §3.13g-B, CE-4783…CE-4785); the rest not built (user, `2026-11-28`: "no implementation yet")
updated: 2026-11-29 (known-rot: ⛔ §16 B3-7 (`2026-12-27`, user): an AimedShot is recorded ONLY for a human-held shooter — B3-1 / T-77 / §16 diagrams' "any shooter, an AI archer too" is SUPERSEDED · the second review's revisions — data-and-rules §18, stations §19) · 2026-11-29 (§13 a course run IS an EPISODE: the episode gives lifecycle, isolation and evaluation scope, the macro the relocatable content; the course carries its own evaluation; 1 attempt = 1 episode; supersedes §12's swap) · 2026-11-29 (§12 course swap IN slice 1 — LaneCourse.Set + SetCourse, a macro change is a full replace, the course controller holds the progress; TR-S1e) · 2026-11-29 (§11 mockups T11–T14: the engagement debrief, one enemy opened, lanes in the editor, the Lane form) · 2026-11-29 (§10 the course DEFINITION managed + PROGRESS unmanaged, as the mission plan; the runtime course swap explained; Q-38–Q-40 approved) · 2026-11-29 (§8 lanes and courses as MACROS — ShootingLane = the course's macro instance and the trainee's spawn, CourseSchedule; §9 the ENGAGEMENT family and its debrief — hits on a standard figure from HitMarks, DAR for the 3-D truth) · 2026-11-28 (§7 the independent review folded in — T-74–T-85: the round on the strike, holes from AimedShot (no HitMarks), the face plane, one AimedShot per round for every shooter, record fields, OffFace, TargetMechanism + lanes, testable sway and tracker streams; the rifle device's answers in devices §3.13g-R) · 2026-11-28 (§5a the marksmanship DEBRIEF CONTROLLER — T-50 of the training design; Q-34 approved) · 2026-11-28 (split out of the training design — §2 targets / scoring / levels / courses, §3 the per-shot record, §4 the replay gizmo; §5 the debrief body and the targets' real faces, new)
current-answer: ⭐⭐ §26 WHERE the training logic runs (the brain; the muscle reports physical events — supersedes §25's placement) · ⭐ see DESIGN_Training_Stations_And_Equipment.md §6 for the episode/player model (E-10–E-19) · ⭐ §13 episodes (T-113–T-119) · ⭐ §12 (its swap SUPERSEDED by T-113) course swap (T-103–T-107, TR-S1e) · ⭐ §10 (T-101 the course's definition / progress split, T-102 the runtime swap) · ⭐ §8 lanes + courses (T-86–T-91) · ⭐ §9 engagement (T-96–T-100) · ⭐ §7 the review folded in (WINS over earlier text) · §5a the debrief controller · §5 the marksmanship debrief body + the target images (new) · §2 targets, scoring, levels, courses (T-18–T-22) · §3 AimedShot (T-31–T-36) · §4 the replay gizmo (T-37–T-38) · §6 questions
stale-below: nothing
known-rot: ⛔ REVISED by DESIGN_Training_Data_And_Rules.md §18 — §13's episode Outcome as a trainee's verdict (each trainee's verdict is his member root, TDR-3) and its single close (per instance, TDR-4); a late joiner is evaluated over his own window (TDR-10) · ⛔ REVISED by DESIGN_Training_Stations_And_Equipment.md §19 — the course lane as a spawn AREA (a Point spawn point, TST-1), the station-side outfitting (TST-3 / TST-4), the reload (TST-13) · ⛔ SUPERSEDED by §7 — §2 claim row 3 + T-21 + T-35's HitMarks (T-75) · §2.1's measures-from-strikes (T-77) · T-37's every-shot bore line (T-85: hovered only) · the rifle's PrecisionMils / flat fire / CrosshairRifleAdapter are devices D-193 / D-194 / D-197
known-conflict: none
related-designs:
  - DESIGN_Fire_Control_Training.md — EXTENDS the engagement family (AimedShot, EngagementFigure rows, FigurePlane, EngagementEvidence) to vehicle figures and a fire-control device; writes TrackingError once for M-7 to reuse
  - DESIGN_Drone_Operator_Training.md — the second training domain built on the same template (areas, levels, measures, a debrief controller of its own)
  - ../../DESIGN_Node_Roles_And_Policies.md — §3.0b states §26's rule per role (training logic on the Brain, never on MuscleGround)
  - ../brain-split/BS-1-DESIGN.md — §3 principle 6: the same rule as a principle of the brain / muscle split
  - ../DESIGN_Scenario_Regression.md — §11.6 the multi-process tier (`LiveVerifyDriver`, `scripts/cluster-verify-split.py`) that judges §25 across CGF + SimHost
  - PLAN_Training_Build.md — stage 10: the tracked items CE-4798…CE-4810 and the scenarios that prove each
  - DESIGN_Training_Stations_And_Equipment.md — the trainee checked in with his replica, outfitted on his lane (kit, rifle device, the replica's adapter)
  - DESIGN_Trainee_Training_And_Assessment.md — OWNS training MANAGEMENT for every type: trainees, plans, attempts, the service, the station flow, the debrief FRAME, the HUD bars; THIS document is one training TYPE's detail
  - ../devices/DESIGN_Simulated_Devices.md — OWNS the RIFLE DEVICE (§3.13g, SD-S7, D-185–D-192) this type aims with
  - ../weapons/DESIGN_Bows_And_Crossbows.md — OWNS the archery target (BW-11) that §2.1's scoring face generalises
  - ../../DESIGN_Player_HUD_And_Debrief.md — OWNS the trainee debrief (TraineeDebrief, PH-6) the debrief frame builds on
  - ../../DESIGN_Terrain_Combat_Tuning.md — OWNS the shot traces (ShotLog, ShotTraces, FireTraceGizmo) §4's gizmo mirrors
  - ../mgmt-1/DESIGN.md — OWNS EPISODES (§10 Stories: start / stop / replay / forget, the episode tag, its recording, isolation, an evaluation scope): §13 runs each course as an episode
  - ../../DESIGN_Scenario_Macros.md — OWNS macros, their anchor and relocation (SR-127, SR-152–SR-157) and InsertMacro (§16): §8's courses are macros, the lane their instance
  - ../hit-location/DESIGN_Body_Parts_And_Hit_Location.md — OWNS HitMarks (part + point in the part, HL-8): §9 draws them on a standard figure
  - ../../DESIGN_Add_Entity_Picker.md — OWNS the entity thumbnail atlas (§2j) §5 reuses for the target list
-->

# DESIGN — MARKSMANSHIP training *(one training type; decision ids kept from the training design)*

## 0. Why a document of its own *(🔒 user, `2026-11-28`)*

> *"I see we have gone very wide with the features and maybe we should separate the training plan design from the marksmanship details (yes they are related
> but we will have many more training types and cant be all detailed in one single document together with training management...)"*

| this document owns | the training design owns |
|---|---|
| the targets, their scoring faces, the levels and courses of marksmanship, the per-shot record, the marksmanship debrief BODY, its replay gizmo, its mockups T9–T10 | trainees, plans, attempts, the service, the station flow, the debrief FRAME and its selection by type, the HUD bars, the indicator catalogue, mockups T1–T8 |

⭐ **The pattern every future training type follows** (observation, drone, driving …): a design of its own named `DESIGN_<Type>_Training.md` beside this one, owning
its targets / tasks, its per-event detail records, its debrief body and its gizmos. It plugs into the training design's seams: the scenario's `assessment.area`, the
debrief body registry (T-30), and aggregates-only into the attempt (T-36).

## 1. The weapon — the rifle device

⭐ The trainee aims and fires through the RIFLE DEVICE, [`DESIGN_Simulated_Devices.md` §3.13g](../devices/DESIGN_Simulated_Devices.md) (SD-S7, D-185–D-192):
one fire path through the man's `OperateWeapon`; the crosshair adapter for tests and the replica adapter; a human-aimed shot without the simulated aim error;
steadiness from the device's own pose.

## 2. Targets, scoring, levels and courses *(moved from the training design §17, round 3 — 🔒 user, `2026-11-28`)*

> *"marksmanship is a good area to start with. we might be missing a lot of stuff for that - like a personal weapon device … We might be also missing the
> scoring of hits to a paper target and different paper target types we can place in the scene. Such targets has different scoring zones (round target, human
> silhouette target...) … HUD indicators could be as simple as a few small progress bars (stacked vertically) showing the amount of the variable (like weapon
> stability), color coded to indicate good/intermediate/bad values by color (rainbow style - going from green on the good side via orange in the middle to red
> on the bad side). validity periods - infinite for the slice 1 · level names - no idea; not even an idea of what the scenarios might look like to train
> different aspects of the marksmanship; i guess your general military knowledge would help here"*

⭐ **The weapon** the trainee aims is the RIFLE DEVICE: [`DESIGN_Simulated_Devices.md` §3.13g](../devices/DESIGN_Simulated_Devices.md) (SD-S7, D-185–D-192). It covers the
crosshair adapter for tests, the replica adapter, one fire path, and a human-aimed shot without the simulated aim error. **This section owns the TARGETS, their
SCORING and the LADDER; the HUD bars are every type's (training design §17.4).**

**INVENTORY (§2):**
- `search_graph .*(Target|Silhouette|Bullseye|ScoringZone|Ring|PaperTarget|Popup|PopUp).*` (Class) found `ArcheryScoring`, `ArcheryTargetDto`. Nothing else
  scores a target.
- `search_code` found the users: `ArcheryScoreBehavior`, `UrbanCombatTkbCatalog.ArcheryTarget` (2015, hidden from the palette for want of a 3-D look),
  `bw-archery-contest`.
- Read: `ArcheryTargetDto.cs`, `ArcheryScoring.cs`, `ArcheryScoreBehavior.cs`, `DetonationNotification.cs` (`HitResolutionSystem.cs:174` publishes a bullet's
  strike point too), `BodyPartComponents.cs:49-110` (`HitMarks`).
- Coverage could not be checked.

| the decisions rest on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a SCORED TARGET exists: a prop type with a scoring face (10 concentric rings); the ring of a strike is the hit's offset in the face's plane; a measure sums the rings of the subject's arrows | ✅ `ArcheryTargetDto.cs`, `ArcheryScoring.RingAt`, `ArcheryScoreBehavior.cs` | ✅ `DESIGN_Bows_And_Crossbows.md` BW-11 |
| a BULLET's strike on a prop is published with its point, as an arrow's is | ✅ `HitResolutionSystem.cs:174` → `DetonationNotification` (`HitX/Y/Z`) | ✅ (the combat events) |
| the HOLES in the paper exist: `HitMarks`, a replicated ring of 24 marks in the struck body's frame, which the viewer draws | ✅ `BodyPartComponents.cs:59-110`; drawn in `EntityBodyLayer3D` | ✅ HL-8 (CE-3210), BW-11 |
| ⚠ `ArcheryScore` counts only ARROWS (a round whose look sticks) and only RINGS | ✅ `ArcheryScoreBehavior.cs` summary | ✅ BW-11 (archery only) |
| the proven solution: a range scores a hit by the ZONE of the target face it lands in; round faces use concentric rings, silhouettes use shaped zones; field fire uses pop-up targets for a timed exposure, and advanced courses use movers and no-shoot targets. We ADOPT it: it is what an instructor expects to see, and the zone test is a point-in-shape check in the face's own plane, which `RingAt` already does for circles | — | ⭐ general range practice; ⛔ no design in `docs/` / `.dev/` for zone shapes |

### 2.1 The scoring face — one model for every paper target

```mermaid
classDiagram
  direction LR
  class ScoringFaceDto { <<TKB Body.ScoringFace — generalises ArcheryTargetDto>> FaceCentreZ · Width · Height · Zones (inner first) · NoShoot }
  class ScoringZone { Name · Shape (Circle · Ellipse · Rect · Polygon, face metres) · Points · Required }
  class TargetScoring { <<generalises ArcheryScoring>> ZoneAt(world, target, hit, travel) → zone, face x / y }
  class TargetMechanism { <<new component>> Static · PopUp(up s, down s, falls when hit) · Mover(path, speed) }
  class HitMarks { <<EXISTS>> the holes }
  class TargetScore { <<new measure — ArcheryScore routes here>> Σ points · hits · zone counts · per shooter }
  class Dispersion { <<new measure>> group size · mean point of impact vs aim point }
  class MissBias { <<new measure>> }
  ScoringFaceDto *-- ScoringZone
  TargetScoring ..> ScoringFaceDto
  TargetScore --> TargetScoring
  Dispersion --> TargetScoring
  MissBias --> TargetScoring
  TargetScoring ..> HitMarks : the same strike
```

*What the picture shows that prose hid: the archery target becomes ONE instance of the general face (ten circular zones), so there is one scoring routine. The
holes are the existing `HitMarks`, and grouping and bias read the same face coordinates the score does.*

| # | decision | why |
|---|---|---|
| T-18 | ⭐⭐ **`ScoringFaceDto` replaces `ArcheryTargetDto`'s fields** (the archery target becomes ten circular zones). `ArcheryScoring` routes to `TargetScoring`; `ArcheryScore` stays as a name that routes to `TargetScore` filtered to arrows. | ruling 9 (one implementation); "no rush removals" — the archery contest keeps working unchanged |
| T-19 | ⭐⭐ **the first target types** (TKB props, a paper face on a stand or a frame): **round 10-ring** (precision and grouping), **full silhouette** (a standing figure: head, centre chest, torso, outer), **half silhouette** (kneeling or in a trench: head + chest), **head target**, **no-shoot silhouette** (a civilian figure: any hit is a penalty and a required failure). Sizes and zone shapes are TKB data. | 🔒 user (*"round target, human silhouette target"*); the common range set |
| T-20 | ⭐ **target mechanisms**: `Static`, `PopUp` (rises for an exposure, falls when hit or when the time is up; the scenario schedules it), `Mover` (along a path at a speed, walking or running). | the field-fire and advanced courses (§2.3) |
| T-21 | ⭐ **every hit is kept in face coordinates** (zone, x / y, the shooter, the time) by the scoring measure, and the holes are `HitMarks`. The debrief shows each target's face with its holes, numbered in order, so the trainee SEES his group, his bias and his flinch. | ⭐ the most useful feedback a range gives; the debrief view is a ui item |
| T-22 | ⭐ **a scoring face is placed from Add Entity ▸ Targets** once it has a 3-D look (a ui item, like the archery target today) | the user's "place in the scene" |

### 2.2 Levels — one scale *(🔒 user: "level names — no idea … your general military knowledge would help")*

| level | name | what he can do | ranges · positions | the check (rehearsal) |
|---|---|---|---|---|
| 1 | **Basic** | handle the weapon safely, hold it steady and press the trigger without disturbing the aim; fire a tight group | 25 m (grouping), 100 m (known distance) · prone supported | grouping: 5 rounds within an authored circle, twice |
| 2 | **Qualified** | hit single targets that appear at unknown ranges for a short time, from the standard positions | 50–300 m pop-ups · prone supported, prone, kneeling, standing | the qualification course: an authored hit count of N exposures. ⭐ Optional GRADES by score band within the level (*marksman · sharpshooter · expert*, as many armies award) |
| 3 | **Advanced** | engage moving targets, tell hostile from no-shoot, engage several targets quickly, use cover | 50–200 m movers, mixed pop-ups · positions and changes between them | moving + shoot / no-shoot, timed, zero no-shoot hits required |
| 4 | **Expert** | the same under stress and movement: short sprints between positions, reloads, limited ammunition | mixed, 25–300 m · moving between positions | the stress course: hits, time, no-shoot and muzzle safety required, heart rate recorded |

⭐ Validity: **infinite for slice 1** (🔒 user). The model keeps the field (training design §6) with "never".

### 2.3 The scenarios of slice 1 — training (T) and rehearsal (R), each in its own folder (T-11)

| # | level | kind | what happens | indicators (training design §9, §13) |
|---|---|---|---|---|
| M-1 | 1 | T | **Grouping 25 m**: three strings of 5 at a round target, prone supported, no time limit; after each string he sees his group | `Dispersion` (group size), `MissBias`, `Steadiness`, rounds |
| M-2 | 1 | T | **Known distance 100 m**: 10 rounds at a round 10-ring face | `TargetScore` (rings), `Dispersion`, `Steadiness` |
| M-3 | 1 | R | **Basic check**: two strings of 5 at 25 m; GO when both groups are within the authored size | `Dispersion` (required) |
| M-4 | 2 | T | **Field fire**: single full silhouettes pop up at 50, 100, 150, 200, 250, 300 m for 5–10 s, in a random order, prone | hit ratio per range, `ReactionTime`, `Steadiness` |
| M-5 | 2 | T | **Positions**: as M-4 at 50–150 m, a block from each of prone, kneeling and standing, on cue | hit ratio per position, `Steadiness` per position |
| M-6 | 2 | R | **Qualification**: N exposures 50–300 m across the positions, one round each, with ammunition counted; GO at the authored hit count, grade by band | hits (required), rounds per hit |
| M-7 | 3 | T | **Movers**: silhouettes walking, then running, across at 50–150 m | `TrackingError`, `MissBias` (lead), hit ratio |
| M-8 | 3 | T | **Shoot / no-shoot**: hostile and civilian silhouettes pop up together or in turn | hostile hits, no-shoot hits (required 0), `ReactionTime` |
| M-9 | 3 | R | **Advanced check**: movers + shoot / no-shoot, timed | hits, no-shoot (required 0), time |
| M-10 | 4 | T | **Stress course**: sprint between three positions, engage two or three targets at each, reload on the move, limited rounds | hits, time, `MuzzleSafety`, `HeartRate` (a sensor or a fake device), rounds per hit |
| M-11 | 4 | R | **Combat check**: as M-10 with an authored time and a required zero for no-shoot and muzzle-safety failures | the same, required |

⭐ Slice 1 builds **M-1 … M-6** (levels 1–2: static and pop-up targets, the crosshair adapter, the scoring faces). M-7 … M-11 follow with the movers, the
no-shoot target and the sensors.

### 2.4 Slices

| slice | what | proof (scenarios) | lane |
|---|---|---|---|
| **TR-S1a** | the rifle device + the crosshair adapter + one fire path + the human-aimed shot (devices §3.13g D-185–D-188, D-190; as revised by 3.13g-R) | `dv-rifle-crosshair` | ⭐ **backend** (R-4307; CE-4783 R-1, CE-4784 R-2 ballistics, CE-4785 R-3 magazine) |
| **TR-S1b** | the scoring face (T-18, archery routed), the five target types, `TargetScore` / `Dispersion` / `MissBias`, hits in face coordinates | `mk-grouping-25` (M-1), `mk-kd-100` (M-2), `bw-archery-contest` unchanged | coordinator |
| **TR-S1c** | pop-up targets, `ReactionTime`; the courses M-3 … M-6 | `mk-field-fire` (M-4), `mk-qualification` (M-6) | coordinator |
| **TR-S1d** | the targets' 3-D looks, the Targets group in Add Entity, the HUD bars, the debrief target view with numbered holes | frame rails per mockup | ui |
| **TR-S2** *(training design)* | the training service core + JSON store + log-in + the attempt writer, embedded (training design §15) | a run of M-1 records an attempt; progress derived | coordinator |
| **TR-S3** *(training design)* | the HTTP host + the web app + the remote client; the contract suite on both | the contract suite | coordinator |
| **TR-S4** *(training design)* | the trainee station screens (log-in · area · offered scenarios · briefing · debrief · progress) | frame rails per mockup | ui |
| later | the replica adapter (D-187, D-189) with a recorded tracker stream; movers, no-shoot, the sensors; bullet drop and wind (D-191) | `dv-rifle-replica`, M-7 … M-11 | |


## 3. The per-shot record — `AimedShot` entities, with the aim trace *(moved from the training design §20.3)*

```mermaid
classDiagram
  direction LR
  class AimHistory { <<on the rifle device — TRANSIENT, not recorded>> ring: the last 1.0 s of bore rays at the trace rate (8 samples) · written by the device's own tick }
  class AimedShot { <<entity, unmanaged, RECORDED, NoScenario — ~100 B>> Seq · Shooter · Device · Weapon · FiredAt · Origin · BoreDir · Target · Outcome Hit / Miss · Hit x,y (int16 mm, face-relative) · Zone · Points · Trace[15] (int16 mm, face-relative; −1 s…+1 s, the shot = point 8) · Steadiness · ReactionTime · Open }
  class AimedShotSystem { <<serial, the training pack>> reads the fire and strike events + AimHistory → creates / fills / closes AimedShots }
  class ScoringFaceDto { <<§2.1>> }
  class TargetScore { <<measure>> }
  class Dispersion { <<measure>> }
  class ReactionTime { <<measure>> }
  class MarksmanshipDebrief
  class AimedShotGizmo { <<3-D layer>> }
  class AttemptBuilder { aggregates only → ITrainingService }
  AimedShotSystem ..> AimHistory : copies the 1 s before
  AimedShotSystem --> AimedShot : one per shot
  AimedShotSystem ..> ScoringFaceDto : zone + projection
  TargetScore ..> AimedShot
  Dispersion ..> AimedShot
  ReactionTime ..> AimedShot
  MarksmanshipDebrief ..> AimedShot
  AimedShotGizmo ..> AimedShot
  AttemptBuilder ..> TargetScore : the measures' values
```

*What the picture shows that prose hid: ONE record per shot feeds everything that is about shots: the measures (and so the indicators and the verdict), the
debrief and the replay gizmo, while the run is still loaded.
The trace buffer that close shots SHARE is the device's transient ring; each shot COPIES its own window out of it.*

```mermaid
sequenceDiagram
  participant Dev as rifle device (tick)
  participant H as AimHistory (on the device)
  participant F as FireProcessingSystem
  participant S as AimedShotSystem (serial)
  participant T as target (ScoringFace)
  participant D as debrief / measures
  participant Sv as ITrainingService
  loop every tick
    Dev->>H: push the bore ray (its own entity)
  end
  F-->>S: WeaponFireNotification (shooter = a trainee, the device's mount)
  S->>S: new AimedShot (Open), pick the TARGET — struck, else the face the bore line passes closest to
  S->>H: copy the last 1 s (8 points) → Trace (projected onto that face)
  T-->>S: DetonationNotification — the hole: face x,y, zone, points (or none: a miss keeps the closest point)
  loop the next 1 s (7 points)
    S->>H: append samples to the Trace
  end
  S->>S: close the AimedShot (Steadiness from the trace before the shot)
  D->>D: the run ends — the measures and the debrief read the AimedShots
  D->>Sv: on closing the debrief: the attempt = indicators + a SUMMARY, never the shots
```

| # | decision | why |
|---|---|---|
| T-31 | ⭐⭐⭐ **one `AimedShot` entity per shot of an ASSESSED shooter** (a man whose rifle device is operated by a trainee). Unmanaged and RECORDED (the run's own replay shows it); `NoScenario`. It holds the shot, the target, the hole (or the miss's closest point), the zone and points, and the AIM TRACE: **15 points** from 1 s before to 1 s after (≈ 7.5 Hz; the shot is point 8), each the bore line's point on that target's face. ⭐ Every face point is an **int16 in mm RELATIVE TO THE FACE CENTRE** (±32 m, ample for a face and its surroundings), so a shot is about 100 B and a 40-shot course about 4 KB. ⚠ An 8-bit form scaled to the face's size was considered: it gives ~4 mm steps on a 1 m face, too coarse for a 25 m group of 2–3 cm, so int16 it is. | 🔒 user (*"15 is enough … quantization … keeping the unmanaged component at reasonable size"*); the recorded-unmanaged rule |
| T-32 | ⛔ **AMENDED by R-3123 (§16 AS BUILT): `AimHistory` IS RECORDED** — ⭐⭐ **the shared buffer is the device's `AimHistory`**: a fixed ring of the last 1 s of bore rays at the trace rate (8 samples), written by the device's OWN tick (the per-entity rule), `Transient` (not recorded: `DevicePose` already is). Shots in close succession each copy their own window from it. ⭐ **Steadiness is NOT computed from these 15 points**: the device computes it from its full-rate pose (devices D-190), and the `AimedShot` copies the device's value at the shot. | 🔒 user (*"some singleton (not saved to recording) based storage per weapon device"*) |
| T-33 | ⭐⭐ **`AimedShotSystem` is ONE serial system of the training pack**: it reads the recorded fire and strike events (the facts, `ShotLog` is a debug ring) and the device's ring, and it creates, fills and closes the records. It runs only where the training pack is composed and only for assessed shooters, so the military simulation is untouched (R-4104). | ⭐ serial ⇒ no cross-entity write in a parallel phase; one writer per record |
| T-34 | ⭐ **the TARGET of a miss** is the scoring face whose centre the bore line passes closest to (angularly), within the lane. The trace is projected onto that face. ⚠ The second before the shot is projected onto the face's pose at the shot, moved back by its velocity: exact for a static or steady mover, approximate for a mover that turns. | 🔒 user (*"the one that we were shooting closest around"*) |
| T-35 | ⭐⭐ **the measures read the `AimedShot`s** (`TargetScore`, `Dispersion`, `MissBias`, `ReactionTime`, `TrackingError`, `Steadiness`), so the indicators, the verdict, the debrief and the gizmo cannot disagree. ⇒ the per-target hits the debrief shows are the `AimedShot`s filtered by target, and `HitMarks` stays the drawn hole only. | one fact, many readers |
| T-36 | ⭐⭐ **the debrief reads the RUN's own data, immediately after the run, while it is still loaded; the service gets AGGREGATES**: per indicator its value, plus a small summary (per target: hits / points; the group size and the mean point of impact; reaction min / mean / max; hits per range and per position). ⛔ Never the shots. ⭐ **The recording link is OPTIONAL per skill area** (`keepRecording`): off for marksmanship, whose recordings are short-lived and deleted soon after the session; on for areas that archive the run and link it from the performance record. ⛔ **No debrief rebuilt from a recording in slice 1** (not needed). | 🔒 user (*"we likely do not want to store every shot"* · *"rebuilding debrief from a recording is not necessary … but this is not general rule, some kind of trainings might want to keep the recording archived and linked"*) |

## 4. Replay gizmos — the aim traces and the holes, in 3-D *(moved from the training design §20.4)*

| # | decision | why |
|---|---|---|
| T-37 | ⭐⭐ **`AimedShotGizmo`, a 3-D layer that reads the `AimedShot`s** (as `FireTraceGizmo` reads `ShotTraces`): for each shot up to the current time, it draws the trace on the target's face as a polyline coloured by time (before → the shot → after), the hole with its number, and the bore line from the muzzle to the face. Hovering a hole shows its zone, points, steadiness and reaction time. A layer bit (`Training`) toggles it. ⭐ It also draws each rifle device's CURRENT bore line from the recorded `DevicePose`. | 🔒 user; ⭐ the precedent draws recorded data, so live, replay and the API agree |
| T-38 | ⭐ **hidden from the trainee during a live run** (it would coach him); shown in replay, in the debrief's Watch replay, and to an instructor live | an assessment must not show the answer |


## 5. The marksmanship debrief body, and the targets' REAL faces *(round 7 — 🔒 user, `2026-11-28`)*

> *"for the target images shown in the debriefing we could reuse the thumbnail of the target entity type i guess, so the debriefing will show real target
> shape, not a generic one"*

**INVENTORY (§5):** `scripts/thumbnails.py` (lines 41, 120, 183–199: every entity thumbnail is a PERSPECTIVE shot, 45° field, fitted from a yaw / pitch around
the body's bounding circle) · `DESIGN_Add_Entity_Picker.md` §2j (the atlas embedded in the executable; R-4117 — the only committed images are the atlas pages,
scenario previews and terrain previews) · `ArcheryTargetDto` (the face's centre, ring width, ring count).

| the decision rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a type's thumbnail is a 3/4 PERSPECTIVE view of its whole body (the stand included), fitted to a 16:9 tile ⇒ a point on the face does not map linearly onto it | ✅ `thumbnails.py:41, :120, :193-199` | ✅ Add Entity §2i / §2j |
| the face's geometry is DATA: its centre, size and zones (§2.1 `ScoringFaceDto`) | ✅ (archery today: `ArcheryTargetDto`) | ✅ §2.1 T-18 |
| the 3-D look of a paper target is a ui item not yet built (TR-S1d); its printed face is the picture the trainee aims at | ⛔ not built | ✅ §2.4 TR-S1d |

| # | decision | why |
|---|---|---|
| T-42 | ⭐⭐ **the debrief shows the target's REAL face**: the SAME face picture the 3-D target prints on its paper (the type's face texture, made with its look in TR-S1d), drawn exactly over the face's `Width × Height`, so every hole and trace point lands where it was. Where a type has no face picture yet, the zones are drawn from its `ScoringFaceDto`. | 🔒 user (*"show real target shape, not a generic one"*); ⚠ the entity thumbnail itself is a perspective shot of the whole stand (claim row 1), so holes could not be placed on it |
| T-43 | ⭐ **the entity THUMBNAIL is used where a picture names the target**: the ◀ ▶ target strip and the per-target list of the debrief, beside its range and score | 🔒 user; the atlas exists (Add Entity §2j) |
| T-44 | ⭐⭐ **the marksmanship debrief BODY** (the training design's frame around it, T-30): the indicator table · results by range and by position · per target its REAL face (T-42) with the holes numbered in firing order, the group circle and centre, the miss bias, and **Show aim** (each `AimedShot`'s trace, T-31) · the selected shot's card · ◀ ▶ through targets, shots and strings. Mockups: T6's right half (the training design) and **T9** here | 🔒 user (round 5) |
| T-45 | ⭐ **every replay from the debrief is the cluster's DURING ACTION REVIEW** (the training design §21, T-46): *Watch replay* and a shot's *seek* enter DAR at that shot; the gizmo (§4, T10) draws in it; leaving DAR returns to the same debrief | 🔒 user (*"replay in the whole-cluster meaning as we know it now, not a next artificial new replay"*) |

📄 Mockups: [`mockups/marksmanship-debrief.svg`](mockups/marksmanship-debrief.svg) (generator `scripts/gen-training-mockups.py`): **T9** the target view with
*Show aim* (zoomed to the group) · **T10** the AimedShot gizmo in replay (DAR).

### 5a. The marksmanship DEBRIEF CONTROLLER *(training design T-50, 🔒 user `2026-11-28`)*

```mermaid
stateDiagram-v2
  [*] --> Overview : Begin — verdict, indicators, by range / position, the target strip
  Overview --> TargetView : a target (the strip, or a row)
  TargetView --> TargetView : ◀ ▶ target · string · Show aim · Group circle
  TargetView --> ShotCard : a hole
  ShotCard --> TargetView : close
  ShotCard --> Review : seek to this shot (DAR, the gizmo on)
  TargetView --> Review : Watch this target's string (DAR)
  Overview --> Review : Watch replay (DAR, from the start)
  Review --> TargetView : leave DAR — back where he was
  Review --> Overview
  Overview --> [*] : Repeat · Next · Back — IsDone
```

*What the picture shows that prose hid: every replay leaves from a precise place (the whole run, a target's string, one shot) and returns to the same place.
The controller remembers where he was, while DAR restores the live world.*

| # | decision | why |
|---|---|---|
| T-53 | ⭐⭐ **`MarksmanshipDebriefController`** implements `IDebriefController` with the states above. It reads only the run's `AimedShot`s and the measures' statuses; it draws T6 / T9 with the shared `DebriefParts`; each replay enters DAR at a time the shot records carry (the string's first shot, or a shot's `FiredAt` − 2 s) with the `AimedShotGizmo` layer on. | training design T-50; §3 T-35 (one record, many readers); T-45 (DAR) |
| T-54 | ⭐ **its `Summary()`** is the type's aggregates for the attempt: per target hits and points, group size and mean point of impact per string, reaction min / mean / max, hits per range and per position, steadiness mean (T-36) | T-36 |

### 5b. U-1 — the TARGETS in 3-D, AS TO BE BUILT *(ui, CE-4806, `2026-12-02`; handoff [`HANDOFF_Coordinator_To_UI_Marksmanship_Views.md`](../../blueprints/batches/HANDOFF_Coordinator_To_UI_Marksmanship_Views.md))*

**INVENTORY (§5b):**
- grep:
  - The one target type today: `UrbanCombatTkbCatalog.ArcheryTarget` (2015): a 0.3 × 1.2 × 1.4 m oriented box, `ArcheryTargetDto`, **`HideFromPalette = true` "until ui gives it a 3-D look"** (`UrbanCombatTkbCatalog.cs:485-497`). The rail that enforces it: `Map3DTests.S1_EveryPlaceableBuiltInType_HasAFamily_UnitsExcepted` (`:433`).
  - Backend's five types and `ScoringFaceDto` are DESIGNED, not built (§15 on `backend`, B-2 / CE-4798).
  - The precedent for a family of props with their own kits: `VisualFamily.Device` (`VisualFamily.cs:155` `DeviceLooks.IsDevice`) + `DeviceKits.For(kind)` (`DeviceKits.cs:77`) + the body layer's family switch (`EntityBodyLayer3D.cs:2265`).
  - ⛔ NO textured prop is drawn anywhere in the 3-D map. The ONE textured-quad precedent in 3-D is `CloudDeckRenderer` (`Fdp.Presentation/Vis3D/CloudDeckRenderer.cs:171-244`: an `Image` → `LoadTextureFromImage` once, `Rlgl.SetTexture` + `Begin(Quads)` per draw).
  - Thumbnails: `Hrot.Presentation/Thumbnails/ThumbnailAtlas.cs`, packed by `scripts/thumbnails.py` (Add Entity §2j).
- graph: not covering these (§19a of the trainee design measured `Hrot.Editor*`); grep only.
- Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class VisualFamily { <<existing enum>> +Target (APPENDED) }
  class VisualFamilies { <<existing>> Of(type): a type with a scoring face ⇒ Target }
  class TargetKits { <<NEW, Hrot.Presentation/Map3D — as DeviceKits>> For(type) ShapeKit: two legs + a frame (stand) sized from the face }
  class TargetFacePictures { <<NEW, Hrot.Presentation — the ONE face picture, T-42>> PictureOf(type) Image (a committed texture when the type has one, else drawn from its zones), cached · TextureOf(type) for raylib · the same Image for the debrief (ImGui) }
  class TargetFaceDraw { <<NEW, in EntityBodyLayer3D's 3-D pass>> one textured quad per target on its face plane (B2-1: front +X, Depth behind) · thermal pass: the stand's °C, no texture }
  class ScoringFaceDto { <<backend B-2, CE-4798>> Width · Height · FaceCentreZ · Depth · Zones }
  class AddEntityPalette { <<existing>> the Targets group: every type with a scoring face, HideFromPalette lifted }
  VisualFamilies ..> ScoringFaceDto : has one?
  TargetKits ..> ScoringFaceDto : the stand's size
  TargetFacePictures ..> ScoringFaceDto : the zones
  TargetFaceDraw ..> TargetFacePictures
  TargetFaceDraw ..> ScoringFaceDto : the plane
```
*What the picture shows that the prose hid:* every new box reads the face from backend's `ScoringFaceDto`, and nothing reads `ArcheryTargetDto`. The
archery type reaches ui through `ScoringFace.FromArchery` (B2-4), so there is no second face reader, and U-1's face-dependent half waits for H-1.
The picture class is shared by the 3-D quad and the debrief, so the two cannot show different faces (T-42).

| # | decision | why |
|---|---|---|
| U1-1 | ⭐ a new `VisualFamily.Target` (appended), its kit from `TargetKits` (a frame and two legs around the face, the paper a thin box) | the `Device` family is the measured precedent |
| U1-2 | ⭐ the face is ONE picture per type, `TargetFacePictures`: a committed texture when the type names one (Q-34), else DRAWN FROM ITS ZONES (T-42's fallback: white paper, the zones' outlines, the scoring rings' numbers); generated once per type, cached | T-42 already decides the fallback; the art textures can come per type later with no code change |
| U1-3 | ⭐ the face is a textured quad on the face plane (B2-1), drawn in the body layer's 3-D pass in the `CloudDeckRenderer` way (one texture per type, `Rlgl` quads); in the THERMAL pass the face is the stand's °C, untextured | the only textured-3-D precedent; a hole or trace point later lands on the same plane |
| U1-4 | ⭐ the Targets group in Add Entity = every type with a scoring face; `HideFromPalette` is lifted on those types (a cross-lane edit of backend's catalogue rows, said); thumbnails through `scripts/thumbnails.py` (R-4117) | T-22 / T-43 |
| U1-5 | ⭐ ORDER while waiting for H-1: `VisualFamily.Target` + `TargetKits` + the face-quad DRAWER (given a picture), the zone-drawing of a picture over a small zone shape of our own **only inside the rails**, the Targets group, `mk-targets-placed` authored. The face-reading half (`VisualFamilies.Of`, the plane, the picture's zones) waits for B-2's `ScoringFaceDto` | ⛔ no second face reader, and no throw-away `ArcheryTargetDto` path (ruling 9) |

**The proof:** `mk-targets-placed` (windowed `ui` rows: each type placed from Add Entity ▸ Targets ⇒ one entity per type, its face texture loaded) ·
frame rails per mockup (`marksmanship-debrief.svg` T9 / T10 for the face, the stand) under `xvfb-run -a`.

### 5c. U-4 — WATCH REPLAY from the debrief, AS TO BE BUILT *(ui, CE-4808, `2026-12-02`; T-45; trainee design §19a.1b left it disabled)*

**INVENTORY (§5c):**
- grep:
  - The ONE review entry: `ITimeTransportFacade.EnterReview(at)` / `ExitReview()` / `Seek(t)` / `Mode` (`Hrot.Presentation/Facades/ITimeTransportFacade.cs:69-80`; ⭐ a DAR always has an explicit start, CE-4100 ③), implemented by `ClusterTimeTransportAdapter` (`:229`) over `ClusterReplayControls`. The editor holds one, `EditorSubsystem._timeTransport` (`:581`).
  - The flow is DEAF while the world shows a recording (CE-4746 B-1, `TrainingFlow.Tick`), so it waits in `Debriefing` during a review.
  - The run's recording file is known to the flow (`TrainingFlowEnv.RecordingFile`, `EditorSubsystem.cs:500`).
- Coverage could not be checked.

```mermaid
sequenceDiagram
  participant P as T6 page (TrainingStationScreens)
  participant S as ITrainingStation (EditorTrainingStation)
  participant T as ITimeTransportFacade (the editor's)
  participant F as TrainingFlow (Debriefing, deaf in the review)
  P->>S: WatchReplay(at)  — the run's start, or a shot's FiredAt − 2 s (U-2)
  S->>T: EnterReview(at)
  Note over F: the world shows the recording ⇒ the flow is deaf, stays Debriefing
  Note over P: Mode == Review ⇒ the station page yields: the 3-D view + the review's own UI (and the AimedShotGizmo, U-3)
  P->>S: BackToDebrief()
  S->>T: ExitReview()
  Note over P: Mode == Live ⇒ the T6 page returns where it was (the controller remembers, §5a)
```
*What the picture shows that the prose hid:* the station never builds a replay of its own (T-45: the cluster's DAR). The flow does not move during the review
because it is deaf to recordings, so the debrief is still there when the review ends.

| # | decision | why |
|---|---|---|
| U4-1 | ⭐ the port gains `bool CanWatchReplay`, `string? WatchReplay(double at)`, `string? BackToDebrief()` and `bool InReview`; the editor adapter is given the editor's `ITimeTransportFacade` (passed where the station is built, never looked up) | the silent-default rule: the caller that HAS the transport passes it |
| U4-2 | ⭐ `CanWatchReplay` = the run was recorded (the flow's recording file is non-empty) and the transport is not already reviewing; otherwise the button stays disabled with its reason | the T6 tooltip names the reason |
| U4-3 | ⭐ while `InReview` the T6 page does not draw; a small "Back to the debrief" bar is drawn instead (the review's own transport is unchanged, R-4151) | the mockup draws the review as the normal DAR |
| U4-4 | ⭐ the run-level "Watch replay" (from the run's start) is built NOW on the navigation step; the shot-level entry (shot n ⇒ `FiredAt − 2 s`) is added by U-2 when `AimedShot` exists | not blocked by H-1 |

**The proof:** ✅ `tr-mk-watch-replay` (M-2, built task 18: Seek on shot 3's card ⇒ the review opens at its `FiredAt` − 2 s, the cue `flow(1).review.at`; Back returns to the same card); and the navigation scenario `tr-watch-replay` (windowed: run N-1, give up, T6 Watch replay ⇒
the transport is in Review at the run's start ± 1 frame; Back to the debrief ⇒ Live again and T6 shown). Frame rail: T6 in review draws the bar only.

### 5d. U-3 — the `AimedShotGizmo`, AS TO BE BUILT *(ui, CE-4807, `2026-12-02`; T-37, T-38; the record is §16, backend B-3 `d0a2aa86a8`)*

**INVENTORY (§5d):**
- grep:
  - The precedent: `FireTraceGizmo` (`Hrot.Presentation/ScenarioEditor/Gizmos/FireTraceGizmo.cs`): a `[GizmoProjector]` `IGlobalStatelessGizmo` drawing the RECORDED `ShotTraces` singleton (so a replay seek shows them), aged by `DebugTraceClock`, on debug layer 3 set by the layer control (`LayerControlGizmo.cs:177`, `LayerControlDto.FireTraces` `:267`).
  - The record: `FDP/Toolkits/Fdp.Toolkits/Combat/AimedShot.cs` `AimedShot` (one recorded entity per round at a face: `Man`, `Device`, `Target`, `FiredAt`, `Start`, `Outcome`, `FaceX/Y` mm, `Zone`, `Score`, `Steadiness`, `ReactionTime`, `Trace[15]` mm on the face, `OffFace` bits, `Points`). The face plane: `TargetScoring.FaceOf` (§15).
- Coverage could not be checked.

```mermaid
classDiagram
  direction LR
  class AimedShotGizmo { <<NEW, [GizmoProjector] IGlobalStatelessGizmo, as FireTraceGizmo>> per AimedShot with FiredAt ≤ now: the trace (15 points on the face, coloured before → shot → after), the hole + its number, the bore line Start → hole · layer TrainingAim }
  class AimedShot { <<backend §16, recorded>> }
  class TargetScoring { <<§15>> FaceOf — the plane a face x/y lives on }
  class LayerControlGizmo { <<existing>> the mask: + TrainingAim bit = the user's toggle AND NOT AimGate.HiddenForTrainee(world) }
  class AimGate { <<NEW, the ONE rule of T-38>> HiddenForTrainee(world): this node's station drives a man with TraineeOf AND the cluster is Live (not reviewing, not replaying) }
  AimedShotGizmo ..> AimedShot
  AimedShotGizmo ..> TargetScoring
  LayerControlGizmo ..> AimGate
```
*What the picture shows that the prose hid:* the gizmo itself has NO host check (uniform membership, as `FireTraceGizmo`). "Hidden from a live trainee" is
ONE rule at the one place the layer mask is built. So the same gizmo shows in DAR, in a replay and to an instructor without a second code path.

| # | decision | why |
|---|---|---|
| U3-1 | ⭐ a new layer bit `TrainingAim` beside `FireTraces`, ON by default for an instructor / editor view | T-37 "a layer bit toggles it" |
| U3-2 | ⭐ the hole number = the shot's order among the same `Man`'s records on that `Target` (by `FiredAt`); the hover card (zone, points, steadiness, reaction) is LATER (it needs picking; the debrief's shot card covers it, U-2) | the card has a home in U-2 |
| U3-3 | ⭐ the device's CURRENT bore line (T-37's last sentence) is OUT of this slice: the debrief and DAR need the shot's line, which the record carries | demand-driven |
| U3-4 | ⭐ allocation-free per frame: a reused list of records, index loops | the hot path |

**The proof:** `mk-gizmo-visibility`. A live run with a trainee station fires 3 rounds at a face: the trainee's view draws NO gizmo primitive
(the `hud`-style count read of the gizmo run on the station view = 0). In a `review` run of it, one trace + one hole per shot (count = 3 holes). Plus frame rails:
a recorded `AimedShot` on a 2023 face ⇒ the hole at its face x / y on screen.

**✅ AS BUILT `2026-12-02` (ui, CE-4807; `AimedShotGizmo`, `AimGate`, layer bit 34 `TrainingAim`, rails `AimedShotGizmoRail`, `LayerControlGizmoTests.U3_*`, scenario `mk-gizmo-visibility`):**

| as built | deviation from §5d, and why |
|---|---|
| `Hrot.Presentation/ScenarioEditor/Gizmos/AimedShotGizmo.cs` — `[GizmoProjector]` `IGlobalStatelessGizmo`, no host check, a cached query + reused entity buffer (0 B); trace blue (before) → yellow (at the shot) → orange (after); hole = a filled sphere (r 15 mm) at (`FaceX`, `FaceY`) on the face plane (`TargetScoring.PlaneOf`), bore line `Start` → hole | the hole NUMBER is drawn as seven-segment digits ON the face plane: the text primitive has x, y only and sits on the ground in 3-D |
| the trace's shot point is `AimedShot.ShotIndex` (backend `1d01fc6307`: the round's start-line point, 7 with a full history, smaller right after the device came up, 0 for a strike with no fire event), clamped to the trace's last point; the gizmo and the debrief's Show aim (`DebriefShot.ShotPoint`) read the SAME field — ⛔ SUPERSEDED (task 17): the earlier inference (point 7, or the last point of a trace of ≤ 8) and the `AimedShotGizmo.ShotIndex` constant are gone. Rail: `AimedShotGizmoRail.TheShotPointIsTheRecordsShotIndex_NotAnInference` | — |
| `AimGate.HiddenForTrainee(world, man)` takes the MAN this node's station drives (`PossessionStation.Unit`: a held body or a cabin seat, following the replicated `PossessedBy`) — the one place a node knows him; true when he carries `TraineeOf` and `ReplayState.IsActive(world)` is false | §5d wrote `HiddenForTrainee(world)`; the man is a parameter so the rule is testable without a host. Wired ONCE in `MapInteractionPack.AttachMapLayers` (`LayerControlGizmo.HideTrainingAim`), so every map host has it |
| the layer bit: `Fire.TrainingAim` (ON by default, "Training aim" in the layer panel), `DebugTraceLayers.TrainingAim` = 34, `FirstUntoggledLayer` 34 → 35; the mask handed to the buffer and the renderers = the user's set with the bit cleared while the gate is true (the user's own set is untouched) | — |
| the proof: `mk-gizmo-visibility` — three holes drawn before the trainee (positive control), the layer's bit OFF in the mask while he runs the step, ON again in the Watch replay; the review's holes + numbers + traces are proved by the primitive rail `AimedShotGizmoRail` | ✅ **the review's holes ARE now shown by `tr-mk-debrief` (task 18: Watch replay ⇒ `TrainingAim.Sphere` 10 and `.active` 1 in the review)**; ⚠ (was) **the review's holes could not be shown in the scenario**: starting the step loads the step's own scenario (the Observer, the face and the records are gone), and the only content the station flow offers (nav N-1) has no face and no shooter — a marksmanship step (M-2) closes it. A scripted check-in has no debrief (`WaitingLive`) |
| a `gizmo` cue (`TrainingAim.Sphere`, `.active`, `inReview`) reads the published gizmo frame | `DESIGN_Scenario_Regression.md` cue table |

### 5e. U-2 — the marksmanship DEBRIEF, AS TO BE BUILT *(ui, CE-4805, `2026-12-02`; T-42–T-45, T-50, T-53, T-54; the frame is CE-4754's T6)*

**INVENTORY (§5e):**
- Graph queries:
  - `search_graph name_pattern ".*Debrief.*"` for `Class`, total 9: `TraineeDebrief`, `TraineeDebriefData`, `DebriefMan`, `DebriefInputs`, `TraineeDebriefProbe`, `TraineeDebriefViewModel`, `TraineeDebriefWindow`, plus two test classes.
  - The same query for `Interface`, total 0.
- grep:
  - `IDebriefController` and `DebriefParts` have 0 hits in code (trainee §19a.0 measured the same).
  - `ScenarioTraining.Debrief` exists (`Hrot.Training/TrainingBlocks.cs:10`); every navigation scenario writes it as `null`.
  - T6's body slot is `TrainingStationRun.cs:244-247`, wired by `EditorSubsystem.cs:6268` (`_rulesBundle?.TraineeDebrief`). The "Your hits" line comes right after it (`:249`).
  - An ImGui draw of a raylib texture has a precedent: `dl.AddImage((IntPtr)tex.Id, …)` (`TerrainOsm/OsmMapView.cs:261`). The face picture is `TargetFacePictures.TextureOf(type, face)` (U-1, `Map3D/TargetFacePictures.cs:49`).
- Coverage could not be checked.

| the decision rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the T6 frame (verdict, proficiency, What next, Repeat · Watch replay · Done · Next) is built and gated by `TrainingStationScreensFrameRail` | ✅ `TrainingStationRun.cs:207-281` | ✅ trainee §19a SS-5 |
| a debrief controller is chosen per training type, generic by default | ⛔ not built | ✅ trainee T-50 (`training.debrief`, else the area) |
| every replay is a DAR entry and returns to the same place | ✅ the port's `WatchReplay(at)` / `BackToDebrief()` (§5c) | ✅ T-45 |
| the indicator values come from the measures | ⛔ CE-4800 not merged (H-3) | ✅ T-44 |

```mermaid
classDiagram
  direction LR
  class ITrainingStation { <<existing port>> + Debrief : IDebriefController? (NEW, null outside Debriefing / Saving) }
  class IDebriefController { <<NEW>> Kind · Begin(DebriefRun) · Draw(size) · TakeReplay() double? · Summary() DebriefSummary · ShowsHits }
  class DebriefRun { <<NEW record>> World · Man (Entity, may be None) · RunStartSim · Area }
  class DebriefControllers { <<NEW registry>> Register(kind, factory) · For(debrief ?? area) → generic when unknown }
  class GenericDebriefController { <<NEW>> draws the existing TraineeDebriefWindow.DrawContent — today's body, moved }
  class MarksmanshipDebriefController { <<NEW>> states Overview · TargetView · ShotCard (§5a) over one MarksmanshipDebrief }
  class MarksmanshipDebrief { <<NEW, pure>> Build(world, man, since) — per target: face, shots in firing order, hits, points, group mm, centre, miss bias · totals }
  class TrainingStationScreens { <<existing T6 frame>> the body child draws station.Debrief · a TakeReplay() → WatchReplay(at) }
  class EditorTrainingStation { <<existing adapter>> picks + Begins the controller on entering Debriefing, keeps it through the review }
  class TargetFacePictures { <<existing U-1>> TextureOf(type, face) }
  class AimedShot { <<backend §16, recorded>> }
  ITrainingStation --> IDebriefController
  EditorTrainingStation ..|> ITrainingStation
  EditorTrainingStation ..> DebriefControllers
  GenericDebriefController ..|> IDebriefController
  MarksmanshipDebriefController ..|> IDebriefController
  MarksmanshipDebriefController --> MarksmanshipDebrief
  MarksmanshipDebrief ..> AimedShot
  MarksmanshipDebriefController ..> TargetFacePictures
  TrainingStationScreens ..> ITrainingStation
```

*The diagram shows what prose hid: the controller is owned by the ADAPTER, not the screen. So one instance survives the review: the screen yields to the review bar, and `BackToDebrief` finds the same controller in the same state (T-45's "back where he was").*

```mermaid
sequenceDiagram
  participant F as TrainingFlow
  participant A as EditorTrainingStation
  participant R as DebriefControllers
  participant C as MarksmanshipDebriefController
  participant S as T6 frame
  F->>A: State = Debriefing (seen by Observe)
  A->>R: For(training.debrief ?? training.area)
  R-->>A: a new controller
  A->>C: Begin(world, man, RunStartSim, area) → MarksmanshipDebrief.Build, once
  loop every frame
    S->>A: Debrief
    S->>C: Draw(body size)
    S->>C: TakeReplay()
    C-->>S: FiredAt − 2 s (a shot) / the string's first shot − 2 s / null
    S->>A: WatchReplay(at) when one was asked
  end
  Note over S,C: in review the frame draws its review bar, and BackToDebrief returns to the same controller state
  F->>A: State leaves Debriefing / Saving
  A->>A: drops the controller
```

```mermaid
graph TD
  ES[EditorSubsystem — wires the adapter with the world and the registry] --> A[EditorTrainingStation]
  ES --> REG[DebriefControllers: generic + marksmanship registered once]
  A -->|each frame via the port| S[TrainingStationScreens T6]
  S -->|draws| C[the controller]
  NODE[cluster nodes without a station]:::dead -.->|never| C
  classDef dead stroke:#c33,stroke-dasharray:4
```

*Only a node with a station screen ever builds a debrief (the editor today). A cluster node never ticks one, which is right: the controller reads the replicated `AimedShot`s and writes nothing.*

| # | decision | why |
|---|---|---|
| U2-1 | ⭐⭐ The T6 frame built in CE-4754 IS the shared `DebriefParts`. The controller owns only the BODY and its states. `IsDone` is dropped: Done / Repeat / Next stay the frame's verbs. | ⚠ a deviation from T-50's member list. The frame already holds every shared widget and its rail, so a second set would be a duplicate (ruling 9) |
| U2-2 | ⭐ The controller is chosen by `training.debrief`, else `training.area`, else generic. It is held by the adapter from entering Debriefing until the flow leaves Saving. | T-50. The review must not lose the state (T-45) |
| U2-3 | ⭐⭐ `MarksmanshipDebrief.Build` reads the run's `AimedShot`s once: `FiredAt ≥ RunStartSim`, filtered to `Man` when known, else every record of the run (a lane has one shooter). It groups them by `Target`, in firing order. | §3 T-35: one record, many readers. Built once on a user action, so allocation is fine; `Draw` allocates nothing (the hot-path rule) |
| U2-4 | ⭐ Per target: hits = the records with `Outcome == Hit`, points = Σ `Score`. Group = the largest distance between two hits, in mm. Centre = the mean of the hits. Miss bias = the centre's direction and distance from the face centre. | T-44, T-54 |
| U2-5 | ⭐⭐ The target view draws `TargetFacePictures.TextureOf` over the face's `Width × Height`, scaled to fit. The holes are numbered in firing order and lie at `FaceX/FaceY` (± 2 px, `tr-mk-debrief-holes`); the group circle and its centre are drawn over them. **Show aim** draws each record's trace. | T-42. U-1 built the picture (§5b) |
| U2-6 | ⭐ Replays: **Watch replay** in the frame runs the whole run (§5c, unchanged). **Watch this string** in the target view starts at the target's first shot − 2 s. **Seek** on a shot card starts at its `FiredAt` − 2 s. Each goes through `TakeReplay()` and then the port's `WatchReplay(at)`. | T-45, §5c's U-4b |
| U2-7 | ✅ CODE `2026-12-02` (task 17; ⚠ not yet proved by a scenario — see §5e.1): the overview's INDICATOR table is read once at `Begin` from the world's measure entities the way the HUD reads them — `RulesReader.Read` + `IndicatorMarks.For` (the subject = the trainee's man, else every marked measure), shown as icon (`IndicatorIcons` colour) · name · `IndicatorBars.ValueText` · `IndicatorBars.Of` bar; cues `flow(n).debrief.indicator(<id>).value` / `.text`, `…target(i).holeError` (px) / `.zoomed`; holes are also items `##mk_hole<k>` (a ui row can open a card). No second reader | the handoff: build what does not wait |
| §5e.1 | ✅ **RESOLVED `2026-12-02` (task 18) — a self-training trainee holds what he ticks on T1** (it was: no rifle, measured in probe `/tmp/claude-0/probe1`): the RACK PICK of [trainee §19a.3](DESIGN_Trainee_Training_And_Assessment.md) — T1 lists the station's rack (`##ts_rack_<id>`), the self check-in carries the ticks, `DevicesOf(_checkIn ?? _selfCheckInInfo)` gives the man the replica's device and weapon. The three scenarios below take that path | — |
| §5e.2 | ✅ **PROVED BY SCENARIOS `2026-12-02`:** `tr-mk-debrief` (M-2: one target, ten rounds, 87 points, `target(1).points` = the indicator `score`, `target(1).holes` 10, the indicator table's `score` / `group` shown = the saved ones, the group inside 291–297 mm; the target view → a hole's card → Close → Overview step through the states; Watch replay shows the ten holes in the gizmo cue (`TrainingAim.Sphere` 10, `.active`) and Back returns to the same debrief state) · `tr-mk-debrief-holes` (M-1, 15 rounds: `holeError` ≤ 2 px in the zoomed AND the whole-face view) · `tr-mk-watch-replay` (M-2: shot 3's card → Seek → `flow(1).review.at` 23.40–23.50 = shot 3's `FiredAt` − 2 s; Back to the debrief returns to the same card). ⚠ one target ⇒ NEXT / PREVIOUS targets wrap onto the same target, so the scenario steps through the SHOTS on the card instead | the cue paths are in `DESIGN_Scenario_Regression.md` |
| U2-8 | ⭐ The controller exposes a probe (per target: points, holes, group mm, each hole's pixel). A `debrief` training cue reads it, so `tr-mk-debrief` / `-holes` are judged by machine. | R-4277: a cue the grammar cannot say ⇒ extend the grammar |

**✅ AS BUILT `2026-12-02` (ui, CE-4805; `Panels/Training/Debrief/*`, rails `MarksmanshipDebriefTests`, `MarksmanshipDebriefFrameRail`, `TheTrainingFlowTests.Station_*`, the `flow(n).debrief.*` cue):**

| as built | deviation from §5e, and why |
|---|---|
| `IDebriefController` (Kind · Begin · Draw · TakeReplay · Summary · ShowsHits), `DebriefRun`, `DebriefSummary`, `DebriefControllers` (`For(debrief, area)`, generic fallback), `GenericDebriefController` (today's body, moved), `MarksmanshipDebrief` (pure), `MarksmanshipDebriefController` (Overview · TargetView · ShotCard) | — |
| the port gets `ITrainingStation.Debrief` (a default `null` member); `EditorTrainingStation` makes and `Begin`s the controller on entering Debriefing (not again after Saving), keeps it through the review (the state stays Debriefing) and drops it when the flow leaves Debriefing / Saving; the screen's body child draws it, hands its `TakeReplay()` to `WatchReplay(at)`, and leaves out the "no targets" note (and its separator) when `ShowsHits` — the body then takes that block's room | `EditorSubsystem` passes the adapter the world (`_world`, the UI's — the one the gizmos draw) and the registry (rail `Station_TheEditorsPort_IsGivenTheWorldAndTheDebriefControllers`) |
| **the man**: `TrainingFlow.ManNetId` resolved through `NetworkIdResolver` at `Begin`; when the man is already gone (`Entity.Null`) the model takes every record of the run (U2-3) | the kind comes from `TrainingFlow.ScenarioTrainingBlock` (new, read-only: the loaded step's `scenario.json` header `training.debrief` ?? `training.area`, read once per path; null ⇒ generic) |
| **the view (T9's default): a FIT ON THE GROUP** — the holes' bounding box (plus every trace point while Show aim is on) with a 25 % margin each side, never less than 0.10 m of face (`MinViewM`), the face picture's matching sub-rectangle shown through the UVs of `AddImage`, the window clipped; the **Whole face** toggle returns to the fit-the-face view. `Show aim` draws each round's trace in the gizmo's colours with a legend; `Group circle` is drawn UNDER the holes (two of them lie ON it); the shot card has ◀ ▶ through the target's shots, `Seek to this shot` (FiredAt − 2 s, never before the run's start), the zone's name and points, and opens on the side AWAY from the hole clicked (its buttons wait one frame: the click that opened it is not a click on them); amber number on the selected hole. **Icons in the colour of their meaning (R-4139)** from `IndicatorIcons`, drawn with the page's Fa font: bullseye (red) on the totals' points and the card's title, circle-dot (green) on the hits, stopwatch (amber) on the reaction row, hand (teal) on the steadiness row | scroll to zoom and drag to pan are NOT built (optional); the target view draws a SHARP face picture: `TargetFacePictures.DebriefTextureOf` runs the SAME `Draw(face, ppm)` routine at 1600 px/m (longer side capped at 2048 px) with coverage-anti-aliased zone edges and outlines, cached by type, uploaded on first target view and unloaded by `Reset()`; the 3-D layer and the overview strip keep the 400 px/m `TextureOf` (bytes unchanged); the card's "pulled right after the press" prose is not generated (the numbers are shown); text uses ASCII separators (the rail font lacks `·` `—`) |
| the probe: `DebriefProbe` (per target points, holes, hits, group, each hole's pixel centre and the face rectangle) and the cue paths `flow(n).debrief.state\|targets\|rounds\|hits\|points` and `.target(<i>).points\|holes\|hits\|group` (`DESIGN_Scenario_Regression.md` cue table) | `tr-mk-debrief` / `-holes` wait for H-3 (the measures), as agreed |

📄 Mockups: T6's right half (`mockups/training-self-training.svg`) and **T9** (`mockups/marksmanship-debrief.svg`) are the acceptance spec (R-4138). Only the BODY is in scope; the T6 frame is unchanged (R-4151).

## 6. Questions

| # | question | lean |
|---|---|---|
| ~~Q-34~~ ✅ | **the face picture's source** | ⭐ the texture the 3-D target prints (one picture for the 3-D look and the debrief), made with the target looks in TR-S1d; committed with the target type's assets like the other textures |

## 7. The independent review, folded in *(round 9 — 🔒 user, `2026-11-28`: "yes fold into the design")*

⭐ An independent reviewer read this design and the rifle device against the code: **3 blocking, 10 important, 4 minor**. The rifle-device answers (no added
spread, true ballistics, the shot origin, the selector, the crosshair as a weapon mode, parallel reads) are in the device design **§3.13g-R, D-193–D-199**.
Everything else is answered here. **This section WINS** wherever an earlier one disagrees (STATUS `known-rot`).

| finding | verified at | |
|---|---|---|
| a strike carries no round id | `HitResolutionSystem.cs:174-189` (`DetonationNotification` without `Round`) | ✅ |
| `HitMarks` are written only for a body PART; a target prop has none | `HitResolutionSystem.cs:194`; `ArcheryScoring.cs:12` (*"not a `HitMarks` entry"*) | ✅ ⇒ ⛔ §2's claim row 3, T-21's and T-35's `HitMarks` are WRONG |
| the archery face has no plane; `RingAt` measures across the round's travel; the prop is a 0.3 m box | `ArcheryTargetDto.cs`, `ArcheryScoring.RingAt`, `UrbanCombatTkbCatalog.cs:472` | ✅ |
| `ShotLog` is a managed per-round ring (256, not recorded) keyed by bullet | `ShotLog.cs:17-84` | ✅ |

```mermaid
classDiagram
  direction LR
  class DetonationNotification { <<EXISTS>> + Round «APPENDED, set by HitResolutionSystem» }
  class ScoringFaceDto { Centre · Width · Height · Zones · Depth «face behind the prop's front» · the face's axes from the target's rotation }
  class TargetScoring { StrikeOnFace(round line, face) → face x,y — the line ∩ the face plane · ZoneAt(x,y, bullet radius) }
  class AimedShot { «one per ROUND fired at or striking a scoring face — EVERY shooter» Round · Shooter · Lane · String · Exposure · Stance · FiredAtUtc+Sim · Target · Outcome · Hit x,y · Zone · Points · Trace[15] (int16 mm, OffFace bits) «only with an AimHistory» · Steadiness · ReactionTime · Open }
  class AimHistory { <<on a rifle device>> }
  class AimedShotSystem { <<serial, training pack, never in DAR>> keyed by WeaponFireNotification.Round }
  class TargetMechanism { <<new component on a target, unmanaged, recorded>> Kind Static / PopUp / Mover · Up · Path · Speed · ExposureSeq }
  class TargetMechanismSystem { <<serial, training pack>> raises / lowers / moves each target from the scenario's schedule · a lowered target is not hittable }
  class Lane { «scenario data» Id · FiringPoint · Targets · Schedule (seeded random order) }
  class Measures { TargetScore · Dispersion · MissBias · ReactionTime · TrackingError — read AimedShots ONLY }
  AimedShotSystem --> AimedShot
  AimedShotSystem ..> DetonationNotification
  AimedShotSystem ..> AimHistory
  AimedShotSystem ..> TargetScoring
  TargetScoring ..> ScoringFaceDto
  TargetMechanismSystem --> TargetMechanism
  Lane ..> TargetMechanism
  Measures ..> AimedShot
```

*What the picture shows that prose hid: ONE record per round for EVERY shooter at a scoring face (an AI archer too), so every measure has a single source. The
trace is the only part that needs a rifle device. Hits are placed by cutting the round's line with the face's own plane, not by the strike point on the box.*

| # | finding | decision | why |
|---|---|---|---|
| T-74 | B1 strike ↔ shot | ⭐⭐ `DetonationNotification` gains `Round` (APPENDED), set by `HitResolutionSystem`; an `AimedShot` is keyed by `WeaponFireNotification.Round` | an exact join, even in auto fire |
| T-75 | B2 the holes | ⭐⭐ **the holes are drawn from `AimedShot` hit x / y** (the debrief and `AimedShotGizmo` draw them in 3-D on the face). ⛔ No `HitMarks` on targets. ⛔ SUPERSEDES §2 claim row 3, T-21's and T-35's `HitMarks` | `HitMarks` is a body-part ring of 24 (`BodyPartComponents.cs:72`) |
| T-76 | I6 the face plane | ⭐⭐ `ScoringFaceDto` gains the face's DEPTH behind the prop's front and its axes (from the target's rotation); the hit = the round's line (strike point − travel) ∩ that plane; a zone is hit when the bullet's edge touches it (the line-cutter rule, bullet radius from the ammo) | silhouettes and angled faces score right; the range convention |
| T-77 | I8 one source | ⭐⭐ **an `AimedShot` for EVERY round fired at or striking a scoring face**, whoever shot; the trace only where the shooter's device keeps an `AimHistory`. All measures read `AimedShot`s only, so `ArcheryScore` (→ `TargetScore`) reads the same records. ⛔ SUPERSEDES §2.1's "measures from the strikes" | one fact, one reader path |
| T-78 | I7 fields | ⭐ `AimedShot` gains `Lane`, `String` (strings are delimited by the scenario: a string = a numbered block of the lane schedule, or a pause ≥ the scenario's string gap), `Exposure` (the pop-up's sequence), `Stance` (the man's at the shot). **Point 8 is the EXACT pose used for the shot**; the 7 before are the ring's samples, the 7 after are sampled from the shot time; ≈ 150 B a shot. 15 points over 2 s ≈ 7 Hz (not 7.5) | the courses' "per string", "per position", reaction |
| T-79 | I11 trace overflow | ⭐ each point is clamped to int16 mm with an **OffFace** bit (one 16-bit mask) when it falls outside ±32 m or the line is near-parallel to or behind the face plane; the debrief draws an off-face point at the view's edge | a swing between targets |
| T-80 | I9 movers and pop-ups | ⭐⭐ **`TargetMechanism` (a recorded unmanaged component) driven by ONE serial `TargetMechanismSystem` of the training pack** from the lane's schedule (a SEEDED random order; the seed recorded with the attempt): PopUp raises the face for its exposure, lowers it when hit or when the time is up, and a lowered target is not hittable (its collision is off); Mover follows its path at its speed. ⚠ The scenario grammar has no schedule today: the lane schedule is scenario DATA read by this system (owned here), not new rule verbs. | props have no brain or locomotion |
| T-81 | I10 lanes, reaction, trainee | ⭐ a **`Lane`** (scenario data: id, firing point, its targets, its schedule); a shooter's lane is his seat's; the miss's "closest target" is searched among his lane's targets only. **ReactionTime** starts when the pop-up is fully up and ends at the shot. A shooter is ASSESSED when his avatar is the scenario's trainee role (training design T-66). | definitions a builder needs |
| T-82 | I13 testability | ⭐⭐ `ScriptedStation`'s `control` grammar gains an aim SWAY (amplitude, frequency, seeded) and a **recorded tracker stream** player (a JSON / CSV of poses + presses) as a test adapter; expect rows read the measures' statuses (`TargetScore`, `Dispersion` …), never the `AimedShot` entities; `dv-rifle-crosshair` gains a frame rail through the real station path (D-197) | the scenarios can only judge what they can produce |
| T-83 | m16 cluster | ⭐ slice 1 is an OwnCluster lane on ONE node (training T-29), so the device's ring and the hit resolution are in one process. The cluster tier is later and must carry the trace window with the shot. `AimedShotSystem` never runs in DAR, and closes every open record at the run's end | stated, not hidden |
| T-84 | m15 ShotLog | ⭐ `ShotLog` stays the debug ring (managed, not recorded, 256); `AimedShot` is the recorded training record built from the SAME events | different jobs, one source of truth (the events) |
| T-85 | m17 assorted | ⭐ **group size** = the extreme spread (largest centre-to-centre distance) in mm and in mils, plus the mean radius · zeroing (sight clicks) is a later course, ⛔ not M-1 · `MagRelease` dropped (device D-196) · the §3 duplicated sentence removed · T10 draws the bore line of the HOVERED shot only (T-37 amended) | — |

| # | question | lean |
|---|---|---|
| ~~Q-36~~ ✅ | **every small-arms round on the true ballistics (D-199)** | ✅ **NO** — 🔒 user `2026-11-29`: *"if AI rounds can stay simplified (straight linear for small arms) lets keep it, there could be thousands AI shooters and true ballistics adds nothing but consistency; performance wins here"* ⇒ AI small-arms rounds stay straight for good; only human-aimed rounds integrate drag (devices D-199) |

## 8. Lanes and courses — targets placed RELATIVE to the lane, as MACROS *(round 10 — 🔒 user, `2026-11-29`)*

> *"It would be nice if we could place them relatively to the shooting lane. Position and orientation in the virtual world. Meaning that we can use the same
> scenario for targets for any shooting lane anywhere in the world. The question is how we define the lane origin and orientation in the world, possibly a
> special lane entity which could serve also as spawn point for the trainee avatar. the scenario defining the target behavior then can be written in lane
> relative manner. maybe those targets entities and their behavior might be implemented as macros, so they are reusable, inserted at lane origin and direction
> in the world. The target behaviors might be defined by some managed record in the scenario, similarly to how mission plans are defined, need some investigation."*

**INVENTORY (§8):**
- `search_graph .*(Macro|Prefab|Insert|Anchor|SpawnArea|SpawnPoint|LocalFrame|RelativeTo|Origin).*` (Class) found the macro machinery: `MacroAnchor`, `MacroExpander`, `MacroExpansionSystem`, `MacroInstance` / `EntityMacroOrigin` (replicated), `InsertMacroParams`, `FileMacroLibrary`, `MacroBirth` (Add Entity).
- `search_graph .*(MissionPlan|Mission|PlanStep|Waypoint).*` found `DomainMissionPlan` / `DomainMissionTask` / `ActiveMissionPlan`.
- The scenario verbs (`[SharedAiAction]` in `Verbs/`) are AddToCounter, BeginPhase, EndExercise, HeadOut, InsertMacro, Message, MissionCommand, Order, SetAmbience, SetObjectiveActive, SetResolutionPolicy, SetSkillAmplifier, SetVehicleLights.
- Read: `DESIGN_Scenario_Macros.md` §0, §10.3, §16.1; `ScenarioHeader.cs:119-120`; `MacroVerbs.cs:15-29`; `BehaviorNames.cs:400-402` (the Trigger).
- Coverage could not be checked.

| the decisions rest on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a MACRO is a scenario-shaped file inserted as ONE instance entity (`MacroInstance` + its `SimTransform` = the instance anchor); the expander creates its entities as transient children | ✅ `MacroExpander`, `MacroExpansionSystem` | ✅ Macros §0, SR-144 (core infrastructure) |
| **relocation is built**: the macro records its AUTHORED anchor (position + heading); placing an instance applies authored → instance (translate, rotate by the heading difference) to every literal point, rotation, bearing, waypoint and area; nested macros compose; moving an instance reconciles its children | ✅ `MacroAnchor(WorldPoint, Bearing)` (`ScenarioHeader.cs:120`) | ✅ SR-127, SR-152–SR-157 |
| a running rule can insert a macro: `InsertMacro {macro, at: coordinates or "@Key", heading, params}` | ✅ `MacroVerbs.cs:15-29` | ✅ Macros §16 (B1) |
| a macro is CLOSED: its objectives and measures go with it | ✅ | ✅ SR-58, SR-60 |
| the scenario's own timing tool is the TRIGGER (when a condition rises: hold, wait, act, cool down): good for cues, verbose for a 40-exposure schedule; there is no pop-up / raise / lower verb | ✅ `BehaviorNames.Trigger` (§10.11) | ✅ Scenario Rules §10.11 |
| a "plan" as one ordered record + an active pointer already exists for missions | ✅ `DomainMissionPlan` ("ordered task list + active task pointer") | ✅ Mission Plan Editor |
| the proven solution on a real range: each LANE has a firing point and a fixed target layout; a COURSE OF FIRE is a timed table of exposures run identically on every lane. We ADOPT it: the course = a macro (layout + table) and the lane = its anchor | — | ⭐ range practice |

```mermaid
classDiagram
  direction LR
  class ShootingLane { <<new TKB entity type>> SimTransform = the FIRING POINT + down-range heading · Width · Length · TraineeSeat (the avatar spawns here, facing down-range) · MacroInstance course + args }
  class CourseMacro { <<a macro file — macros/courses/…>> anchor = the firing point, heading 0 = down-range · target entities · mover paths · the course's measures · CourseSchedule }
  class CourseSchedule { <<unmanaged, recorded, fixed 64 rows>> Exposure rows: Target «a key inside the macro» · Start (after the previous / at t) · UpSeconds · FallsWhenHit · Group · Repeat · Shuffle groups (seed recorded) · ActiveRow · State }
  class TargetMechanism { <<§7 T-80>> on each target }
  class TargetMechanismSystem { <<§7 T-80>> runs every lane's CourseSchedule }
  class MacroExpander { <<EXISTS>> relocates authored → lane }
  class Trigger { <<EXISTS>> cues only: "Load", "Fire", end of course }
  ShootingLane --> CourseMacro : is the instance of
  MacroExpander ..> ShootingLane : anchor
  CourseMacro *-- CourseSchedule
  CourseMacro *-- TargetMechanism : its targets
  TargetMechanismSystem ..> CourseSchedule
  TargetMechanismSystem --> TargetMechanism
  CourseMacro ..> Trigger : may carry
```

*What the picture shows that prose hid: the lane IS the macro instance, so its position and heading are the anchor, and the existing expander does all the
relocation. The same course file runs on any lane anywhere, and moving or turning a lane moves its whole course, schedule and scoring with it.*

| # | decision | why |
|---|---|---|
| T-86 | ⛔ **REVISED by stations §6 E-11** (the lane IS a spawn area; its trainee seat is the deploy server's spawn) — ⭐⭐⭐ **a `ShootingLane` entity type**: its transform is the FIRING POINT and the DOWN-RANGE heading; it carries the lane's width and length, the TRAINEE SEAT (the trainee's avatar spawns there facing down-range; the training flow possesses it, training T-66), and it **IS the `MacroInstance` of its course** (`{course, args}`). | 🔒 user (*"a special lane entity which could serve also as spawn point for the trainee avatar"*); ⭐ the anchor already exists (SR-152) |
| T-87 | ⭐⭐⭐ **a COURSE is a MACRO authored around a firing point** (anchor = the firing point, heading 0 = down-range): its target entities, mover paths, `CourseSchedule` and measures. The expander relocates everything to the lane (SR-127, SR-154), so **the same course runs on any lane anywhere in the world**; a course may nest smaller macros (a target bank). Courses live in `macros/courses/` and are seeded like every macro. | 🔒 user (*"the same scenario for targets for any shooting lane anywhere … implemented as macros"*) |
| T-88 | ⛔ **REVISED by T-101** (definition managed, progress unmanaged — the mission plan's own split) — ⭐⭐ **the target BEHAVIOUR is one ordered record** (like a mission plan): rows of exposures (which target, when it starts, how long it stays up, falls when hit, group, repeat), groups SHUFFLED by a seed recorded with the attempt, run by `TargetMechanismSystem` (T-80). | 🔒 user (*"defined by some managed record … similarly to how mission plans"*) |
| T-89 | ⭐ **triggers stay for CUES**, not for the schedule: "Load", "Fire", "Cease fire" messages and the end of the course (`EndExercise` when the schedule is done), written in the same macro. | the trigger's own job (§10.11) |
| T-90 | ⭐ the miss's "closest target" (T-34) and the lane of a shot (T-81) are **the course's own targets**, the lane's macro children: exact by construction, no geometric lane test | the macro scope (SR-58) |
| T-91 | ⛔ **REVISED by T-102** — ⭐ a lane's course can be changed in a running world (LATER). | the instructor's "next course" |

| # | question | lean |
|---|---|---|
| ~~Q-38~~ ✅ | the course schedule's EDITOR | ⭐ JSON in the macro file first; a table editor (rows of exposures, a preview that plays the course on the lane) later, beside the mission plan editor |
| ~~Q-39~~ ✅ | one ShootingLane per station in the OwnCluster mode | ⭐ the range scene holds N lanes; a station's config names its lane, and the scenario loaded for it uses only that lane (its course is set per attempt from the plan step) |

## 9. Shooting at SOLDIERS — the ENGAGEMENT debrief *(round 10 — 🔒 user, `2026-11-29`)*

> *"in the scenarios where the trainee is shooting at enemy soldiers, this likely might need to be treated differently than shooting at targets, because in the
> debriefing we cannot easily show the hit at the target, because the target is not a flat static texture but animated figure, and we do not know what exact pose
> the enemy soldier was at when the bullet hit him. So this is likely different type of scenario which requires different type of debriefing, likely only the
> during action review one in full 3D."*

**INVENTORY (§9):** `BodyPartComponents.cs:59-110` (`HitMarks`) · `BodyParts.cs:19` (the person's ten part ids) · `PersonBody.Tables.g.cs` (the part boxes per
stance) · `DESIGN_Body_Parts_And_Hit_Location.md` HL-3, HL-8.

| the decision rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a hit on a man is recorded **per BODY PART, as a point INSIDE that part's own unit box** (part 0–9: thighs, shins, torso, head, upper arms, forearms), with the face it entered: independent of his pose. Up to 24 per man, written by the node that resolves the hit, replicated, recorded | ✅ `HitMarks` (`BodyPartComponents.cs:59-110`, `NoScenario`) | ✅ HL-8 (CE-3210) |
| the part boxes of a STANDING man are table data | ✅ `PersonBody.Tables.g.cs` | ✅ HL-3 |
| his pose and aspect at the moment of the hit exist only in the recording | ✅ the recorded pose | ✅ |

⭐ ⇒ **Half of the premise holds and half does not.** We cannot show the hit on the figure *as he stood* without the 3-D replay. But WHERE he was hit is exact
and pose-free (part + point in the part), so it CAN be drawn on a standard standing figure, a "paper doll", without any replay.

| # | decision | why |
|---|---|---|
| T-96 | ⭐⭐ **a second marksmanship scenario family: ENGAGEMENT** (live figures: enemy soldiers, civilians, moving people), its own debrief controller **`EngagementDebriefController`** (chosen by the scenario's `debrief: engagement`, training T-50). Same skill area (marksmanship); the Advanced and Expert courses (M-10, M-11 and the engagement drills) use it. | 🔒 user (*"different type of scenario which requires different type of debriefing"*) |
| T-97 | ⭐⭐ **its debrief**: per ENEMY a card: a **standard standing figure with his hits drawn on it** (each `HitMarks` point mapped from its part's unit box onto the standing figure's same part: exact WHERE, pose-free), the outcome (unhurt · hit · down), the time from his first exposure to the first hit, the rounds fired at him, the range, and which shots missed him. Per civilian (no-shoot): any hit in red. | ⭐ the data already exists and is pose-independent |
| T-98 | ⭐⭐ **the 3-D truth is During Action Review**: every card and every shot seeks into DAR at that shot, with the `AimedShotGizmo` drawing the bore line, the trace and the strike on the man as he actually stood. | 🔒 user (*"the during action review one in full 3D"*); T-45 |
| T-99 | ⭐ **the `AimedShot` for a figure**: its target is the man (struck, or the one the bore line passed closest to); its trace is projected onto the plane through his torso centre facing the shooter at the shot (an approximation: it shows "how the aim moved relative to him", not a silhouette hit). Hit x / y is left empty and the hit is the `HitMarks` entry (part + point). Zone points come from a per-part table in the scenario (head, torso, limb) | ⚠ stated as an approximation |
| T-100 | ⭐ **its indicators**: hits per enemy, first-round hit ratio, time to the first hit, rounds per enemy down, the share of torso / head hits, no-shoot hits (required 0), exposure time (§13) | the engagement skills |

| # | question | lean |
|---|---|---|
| ~~Q-40~~ ✅ | a mockup of the engagement debrief (the enemy cards with the standing figure) | ⭐ yes, before TR-S1d, with the target-course debrief's |

### 9a. D-1 / D-2 — the ENGAGEMENT debrief, AS TO BE BUILT *(ui, CE-4817, `2026-12-03`; [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md); T-96…T-98; mockups T11 / T12; build-state: READY-TO-BUILD)*

**INVENTORY (§9a):**
- Graph queries:
  - `search_graph name_pattern ".*(Figure|Mannequin|Silhouette|PaperDoll|BodyDiagram).*"` for `Class`, total 12. Only the 3-D `BlockFigure*` / `ShapeKit.BlockFigure` and the Stride mannequin binder came back, so there is NO 2-D figure drawer.
- grep (`scripts/find.sh HitMarks`):
  - The only non-test reader outside Fdp is the replication translator. ⇒ the card is the FIRST 2-D reader of `HitMarks`.
  - The debrief seam: `IDebriefController`, `DebriefControllers.Register`, `DebriefRun` and `DebriefSummary` (`Panels/Training/Debrief/DebriefTypes.cs:12-75`). Marksmanship is registered at `:75`.
  - The man's part boxes: `PersonBody.Boxes(PersonPose.CivilianStanding)` (`PersonBody.Tables.g.cs:102`, arms down, the mockup's figure; frame X forward · Y left · Z up). A mark is a point in its part's unit box (−0.5…0.5) (`BodyPartComponents.cs:70-110`), and its face is `Facing` (`ArmorModel.cs:13`).
- Coverage could not be checked.

| the decision rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| one debrief frame, a second controller | ✅ `DebriefControllers.Register` (`DebriefTypes.cs:59`) | ✅ handoff "Decided"; T-50 |
| a mark maps onto the standing figure exactly (part + point in the part's box) | ✅ `HitMarks.TryGet` · `PersonBody.Boxes` | ✅ T-97, HL-8 |
| per round: which mark, the range, the figures, his exposure, who is no-shoot | ⛔ not in `AimedShot` (`AimedShot.cs:50-76`) | ⏳ asked of E-1 / E-2: [NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_Engagement_Record_Needs.md) ①–⑤ |
| the proven solution for "where was he hit" in debriefs is a body diagram (a paper doll / a casualty card) | — | ⭐ adopted; it is T-97. Drawing it FROM the hit tables (not a picture) makes figure and marks agree by construction |

```mermaid
classDiagram
  direction LR
  class IDebriefController { <<EXISTS>> Kind · Begin · Draw · TakeReplay · Summary · ShowsHits }
  class DebriefControllers { <<EXISTS>> Register(kind, factory) · For(debrief, area) }
  class EngagementDebriefController { <<NEW>> Kind "engagement" · states Overview (T11) · Figure(i) (T12) }
  class EngagementDebrief { <<NEW, pure>> Build(rows, figures) · FromWorld(world, man, since) «after H-E1: AimedShot + EngagementFigure ROWS only, never a figure entity (STEER S-4)» · Figures[] · Verdict line }
  class EngagementFigure { <<NEW record>> Entity · Name · NoShoot · Outcome (Down · Hit · Unhurt) · RangeM · ExposedAt · Rounds · Hits · Marks[] · Shots[] }
  class StandardFigure { <<NEW, static>> the CivilianStanding boxes projected once (front · back) · Place(part, local, face) → (view, point) · Draw(dl, rect, view) }
  class PersonBody { <<EXISTS>> Boxes(CivilianStanding) }
  class EngagementFigureRecord { <<backend S-2, recorded>> one per figure, written by the course's CLOSE: name · NoShoot · FirstExposedAt · Down · Hits · Rounds }
  class AimedShot { <<EXISTS + E-1>> Target = the man · HitPart · HitX/Y/Z · HitFace «the mark COPIED, S-1» · Range }
  class DebriefSummary { <<EXISTS>> + Figures : DebriefFigureSummary[] «APPENDED, null for marksmanship» }
  EngagementDebriefController ..|> IDebriefController
  DebriefControllers --> EngagementDebriefController : registered beside marksmanship
  EngagementDebriefController --> EngagementDebrief
  EngagementDebrief --> EngagementFigure
  EngagementDebrief ..> AimedShot
  EngagementDebrief ..> EngagementFigureRecord
  EngagementDebriefController ..> StandardFigure
  StandardFigure ..> PersonBody
  EngagementDebriefController ..> DebriefSummary
```

*What the picture shows that prose hid: the figure is drawn from the SAME `PersonBody` table that hit resolution uses, so a mark can only land on the part
that recorded it. The model is pure and built from rows, so the skeleton and its rails run before backend's E-1. Only `FromWorld` waits for H-E1.*

```mermaid
stateDiagram-v2
  [*] --> Overview : Begin — verdict (a no-shoot failure first) · one card per figure · indicators
  Overview --> Figure : a card
  Figure --> Overview : Back to enemies
  Overview --> Review : a card's Watch — his first round − 2 s
  Figure --> Review : a round's row — its FiredAt − 2 s · Watch from exposure — his ExposedAt
  Review --> Overview
  Review --> Figure : back where he was (the controller keeps its state, §5c)
```

| # | decision | why |
|---|---|---|
| E9-1 | ⭐⭐ `StandardFigure` projects each `CivilianStanding` box's 8 corners ONCE (static) into a FRONT view (screen x = +Y: facing him, his LEFT is on the viewer's right) and a BACK view (x = −Y: behind him, his RIGHT is on the viewer's right) — ⛔ SUPERSEDED: the first text said front x = −Y, which drew a mirror image; caught in review, rail `TheViewsAreSeenAsAPersonSeesHim_…`. Each part is drawn as the rounded rectangle of its projection. A mark = the box centre + rotation × (local × 2 × half), projected the same way | T-97 "exact WHERE, pose-free"; true by construction |
| E9-2 | ⭐ a mark's face picks the view: `Rear` ⇒ back, every other face ⇒ front; numbered by firing order (the order of the rounds whose `MarkSeq` it is); a no-shoot figure's marks in red, an enemy's in white (T11) | mockup T11 / T12 |
| E9-3 | ⭐ outcome chip: Down (green, the existing incapacitation) · Hit (amber) · Unhurt (no chip colour) · a no-shoot figure: "no-shoot" red when hit, else grey | mockup T11 |
| E9-4 | ⭐ replays through the existing `TakeReplay()` (§5c): a card's watch = his first round − 2 s; a row = its `FiredAt` − 2 s; "Watch from exposure" = `ExposedAt`; never before the run's start | T-98; the marksmanship rule (U2-6) |
| E9-5 | ⭐ the probe: `DebriefSummary.Figures` (APPENDED, null for marksmanship): per figure name · noShoot · outcome · rounds · hits · marks · `MarkErrorPx` (the largest distance between a drawn mark and `StandardFigure.Place`) ⇒ the cue `flow(n).debrief.figure(i).*` (Scenario Regression cue table) | R-4277: `tr-mk-engage-debrief` is judged by machine |
| E9-6 | ⭐ `Draw` allocates nothing: the figure's projection is static, the cards' text is built at `Begin` | the hot-path rule |
| E9-8 | ⭐⭐ **[STEER](../../blueprints/batches/STEER_Coordinator_To_Backend_And_Ui_Engagement_Records_Outlive_The_Course.md) S-4 (`2026-12-03`)**: the debrief opens AFTER the course's stop has removed its figures (data-and-rules EP-21 / EP-22), so `FromWorld` reads ONLY the `AimedShot` rows (the mark copied onto each, S-1) and backend's per-figure `EngagementFigure` records (S-2, written at the close) — ⛔ never `HitMarks`, a figure entity or `world.IsAlive(figure)`. The card and E-2's indicators read the SAME rows (S-3) ⇒ the card cannot disagree with the verdict. ⛔ SUPERSEDED: the first §9a read the mark through `HitMarks.TryGet(MarkSeq)` and the man's live state | 🔒 coordinator steer; a live read would make every card empty in the real flow |
| E9-9 | ⭐⭐ **the review's `AimedShotGizmo` on a MAN (T-98)**, a second branch beside the face plane (`TargetScoring.PlaneOf` fails for a man ⇒ today the record is SKIPPED, `AimedShotGizmo.cs:72`): the TRACE on backend's figure plane at the record's `PlaneOrigin` (normal = level toward `Start`, right = up × normal — ⭐ ONE basis: `FigurePlane.Of`'s maths split into `FigurePlane.Basis(centre, start)`, both call it); the STRIKE (a hit) at `FigurePlane.PartPoint(world, man, HitPart, local)` — ⭐ ONE composition (pose box → the part's point → scale → his transform): lifted out of `FigurePlane.TorsoCentre`, which becomes `PartPoint(…, Torso, 0)`; the bore line `Start` → the strike (a miss: → the trace's start-line point); the number as on a face. A man gone in the review (removed) ⇒ trace + bore line only. The stain on him is the body layer's (it already draws `HitMarks`) — not redrawn. 0 B per frame. Both FDP edits are cross-lane (backend's `Engagement.cs`), said | T-98 "the strike on the man as he actually stood"; the reuse avoids a second plane basis and a second part-to-world composition |
| E9-7 | ⭐ ORDER: the skeleton (`StandardFigure`, `EngagementDebrief.Build` over hand-made rows, the controller, the registration, the frame rails per T11 / T12) NOW; `FromWorld`, `tr-mk-engage-debrief` and `tr-mk-engage-watch` after H-E1 | the handoff's order |

**✅ SKELETON AS BUILT `2026-12-03` (ui, CE-4817; `82f59a0501` + review fix `960034beab`; `Panels/Training/Debrief/{StandardFigure,EngagementDebrief,EngagementDebriefController}.cs`; rails `StandardFigureTests`, `EngagementDebriefTests`, `EngagementDebriefFrameRail` (xvfb), `ScenarioChecksTests.E9_TheEngagementFigureCue_*`):**

| as built | deviation from §9a, and why |
|---|---|
| E9-1…E9-6 as written; the model is `EngagementDebrief.Build(rows, figures, runStart)` over plain rows; `EngagementDebriefController.Load(model, runStart)` is the entry the rails (and later `FromWorld`) use; `Begin(run)` loads an empty model until H-E1 | `FromWorld` not built (E9-7) |
| ⭐ the review found the figure MIRRORED (E9-1's own first text): fixed to front x = +Y, back x = −Y; rail `TheViewsAreSeenAsAPersonSeesHim_…` pins the absolute handedness (the old rails only checked the views mirror EACH OTHER); the T11 / T12 mockup carried the same error and is regenerated | — |
| the overview card draws FRONT marks only (as the mockup); a Rear mark shows in T12 only; `MarkErrorPx` covers the marks drawn | the mockup's card is front-only |
| ⭐ the indicator line (task 29, `ecd0281475`, after backend's E-2 `f8610eca6b`): `Begin(run)` reads the world's MARKED measures through ONE shared reader, `DebriefIndicators.Read(world, man)` (lifted out of `MarksmanshipDebrief`, which now calls it; RulesReader + IndicatorMarks + IndicatorBars), and builds `Indicators: <name> <ValueText> · …` once; without a world or a marked measure the model-derived line stays (the rails' hand-made path). Rail `TheIndicatorLine_ListsTheMarkedMeasuresOfTheWorld_AtBegin` (synthetic marked measures, not the E-2 behaviours run) | ⛔ SUPERSEDED: the first skeleton computed three stand-ins from the model |
| T12 timings: "exposed at" is from the run's start; "first shot" / "down at" from his exposure; "down at" = his last hit (until E-1 / the incapacitation read) | stand-in |
| the card strip scrolls with the wheel; no scrollbar | — |
| frame rails: `MarkErrorPx` ≤ 2 px (T11, T12), mark colours white / red, cards one height at one y, chip fills per outcome, 0 B per steady frame, no decimal comma under cs-CZ | — |
| ⭐ **`FromWorld` BUILT** (task 31, `7dc28a7e0c`, on backend §24 `12733b562`): every `EngagementFigure` row (enemies first, then no-shoot, each by name) + the decided `AimedShot` records with `Target` == the row's figure, `FiredAt` ≥ the run's start, the trainee's man when known — backend's `EngagementEvidence.Compute` counting rule, so the card and the verdict agree; marks from the COPIED strike (`HitPart`, `HitX/Y/Z`, `HitFace`); a miss reads *"passed 0.3 m left / right"* from the trace's start-line point (T-99); range = his first decided record's `Range`. ⛔ no live read (rail `EngagementDebriefFromWorldTests` destroys the figures first). `Begin(run)` loads it | ⚠ no run scope: ALL rows are taken, as the measures do — asked of backend ([NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_Engagement_Rows_Need_A_Run_Scope.md)) |
| ⭐ **E9-9 BUILT** (task 32, `6ee8ad4754`): `FigurePlane.Basis` / `FigurePlane.PartPoint` lifted in backend's `Engagement.cs` (cross-lane, said; `Of` and `TorsoCentre` now call them, behaviour unchanged — `Fdp.Toolkits.Tests` 26/0, `ScenarioRulesTests` 208/0); `AimedShotGizmo` draws a man's record on the plane at `PlaneOrigin`: trace, bore line, the strike at `PartPoint(HitPart)` while he lives, else the trace's start-line point; number; 0 B. Rails `AimedShotGizmoRail` (+3) and a `FigurePlane` rail in `AimedShotSystemTests` | the figure-plane rail sits in backend's existing suite (it already holds the FigurePlane helpers) |
| ⭐ **the RUN scope** (task 38, `e2f1d385e4`, after backend §25 BR-7 `e015dcd31a`): `DebriefRun.Episode` (the flow's started episode; empty on the scenario path) ⇒ `FromWorld` takes only rows / records with that `Episode`, the set backend's measures take — a second course on one site no longer shows the first's figures. Rail `TwoEpisodesOnOneSite_EachCardTakesOnlyItsOwnRun` | ⛔ SUPERSEDED: *"ALL rows are taken"* (task 31's stand-in until the scope existed) |

## 10. Round 11 — the course's DEFINITION and PROGRESS split as the mission plan's; swapping a course *(🔒 user, `2026-11-29`)*

> *"isn't it that the existing mission plans definitions are managed (not recorded) and only the plan progress (recorded) is unmanaged? I remember that the
> behaviors use json parameters so the mission plan definition can not be strictly unmanaged. · Pls explain "Swapping a course in a running world needs a small
> extension". · ok to your leans on open questions"* ⇒ Q-38, Q-39, Q-40 ✅.

| the decisions rest on | code — how it IS |
|---|---|
| the mission plan DEFINITION is a managed, immutable record: `ActiveMissionPlan` (a `sealed record`, changed only by a new value + Set) holding `DomainMissionPlan` → tasks, each with a behaviour name and **JSON `BehaviorParams`** and triggers with JSON `Params`. ⚠ It IS recorded and saved (`DataPolicy.NoPreview` only: *"world state … recorded and saved"*), but it changes RARELY, so a recording holds it at keyframes only | ✅ `DomainMissionPlan.cs:13-70` |
| the mission PROGRESS is unmanaged: `MissionPlanQueue` (up to 16 phases inline, each phase's state; `NoScenario`), the part that changes as the plan runs | ✅ `MissionComponents.cs:131-155` |
| ⇒ the user's memory is right about the SPLIT; the one nuance is that the definition is recorded too, which is fine BECAUSE it changes rarely (CLAUDE.md "NEW COMPONENTS": a recorded managed component must change rarely) | |
| `InsertMacro` creates a NEW, transient instance entity at a point and a heading: `at` (coordinates, or `"@Key"` resolved to that entity's POSITION only, the bug of §16.1 fixed with rail `InsertMacro_AtAKey_StandsAtThatEntity`) and `heading`, a plain number that defaults to 0 = north | ✅ `MacroVerbs.cs:21-27`, `MacroInsertion.cs:23-45` |

```mermaid
classDiagram
  direction LR
  class CourseDefinition { <<managed sealed record, immutable — recorded at keyframes only>> Rows: Target key · Start · UpSeconds · FallsWhenHit · Group · Repeat · Params JSON «per-row options, e.g. a mover's gait» · Shuffle groups }
  class CourseProgress { <<unmanaged, NoScenario, recorded — changes every exposure>> Seed · Order[64] «row indices after the shuffle» · ActiveRow · RowState[64] (waiting / up / hit / done) · UpSince }
  class ActiveMissionPlan { <<EXISTS — the precedent>> managed definition }
  class MissionPlanQueue { <<EXISTS — the precedent>> unmanaged progress }
  class TargetMechanismSystem { reads the definition · writes ONLY the progress and each target's TargetMechanism }
  ActiveMissionPlan .. CourseDefinition : same split
  MissionPlanQueue .. CourseProgress : same split
  TargetMechanismSystem ..> CourseDefinition
  TargetMechanismSystem --> CourseProgress
```

*What the picture shows that prose hid: exactly the mission plan's division. The definition may carry JSON and any number of rows because it is written
once; what moves every exposure is a small fixed unmanaged block, so the recording copies bytes and never allocates.*

| # | decision | why |
|---|---|---|
| T-101 | ⭐⭐ **the course's DEFINITION is a managed immutable record (`CourseDefinition`, JSON row options allowed), its PROGRESS an unmanaged fixed block (`CourseProgress`: the shuffled order, the active row, each row's state)** — the mission plan's split (`ActiveMissionPlan` + `MissionPlanQueue`). The definition is set once when the course is expanded and never mutated; only the progress changes. The progress caps a course at 64 exposures. ⛔ SUPERSEDES T-88's "unmanaged fixed 64-row record". | 🔒 user (the mission plan precedent, verified); CLAUDE.md "NEW COMPONENTS" |
| T-102 | ⛔ **SUPERSEDED by §12** (the swap is IN slice 1, through the lane's own record; the heading default is not needed for it) — ⭐ **swapping a course at run time** (LATER, not slice 1) is two missing pieces, stated plainly: ① `InsertMacro` places a NEW instance at a point, so `at: "@Lane3"` puts it at the lane's firing POINT but turned to the number in `heading` (default 0 = north), NOT down the lane ⇒ the extension: *when `heading` is omitted and `at` names an entity, take that entity's heading*. ② the lane's OLD course is not removed by inserting a new one ⇒ the swap is **change the lane's `MacroInstance` macro / args and let the expander reconcile** (remove the old children, expand the new) — whether reconcile handles a changed MACRO (it handles a moved anchor, SR-157) is ⛔ not measured. | the user asked what "small extension" meant |

## 11. Mockups T11–T14 — the engagement debrief and the shooting lane *(🔒 user, `2026-11-29`: "draw the missing mockups like the engagement debrief")*

📄 [`mockups/marksmanship-engagement-lanes.svg`](mockups/marksmanship-engagement-lanes.svg) (generator `scripts/gen-training-mockups.py`):

| panel | what it fixes |
|---|---|
| **T11** the engagement debrief | the verdict (a required no-shoot failure first); one CARD per enemy and per civilian: the outcome chip (down · hit · no-shoot), the STANDARD standing figure with his hits numbered in firing order (a civilian's in red), range, hits / rounds at him, time to the first hit, Watch (DAR); the engagement indicators (T-97, T-100) |
| **T12** one enemy opened | the figure FRONT and BACK (a mark's face picks the view; the back view is mirrored), every round fired at him (time since his exposure, where it struck or how it missed, a DAR seek per row), his timings and steadiness (T-97–T-99) |
| **T13** lanes in the editor | each ShootingLane as its footprint from the firing point down-range, the trainee's spawn, its course's targets and mover path where the expander put them; a second lane running the SAME course turned 32° (T-86, T-87) |
| **T14** the Lane form | firing point, down-range, footprint · the course macro (a combo of `macros/courses/`), its exposures and shuffle, its arguments as ordinary rows · the trainee seat and the station that owns the lane · Preview the course / Open the course macro |

## 12. Swapping a course in a running world — IN slice 1 *(🔒 user, `2026-11-29`: "let's plan the extension for swapping a course in a running world for slice (do not defer)")*

**INVENTORY (§12):** `MacroExpansionSystem.cs:340-400` (`MaybeReconcile`) · `SliceExpander.cs:74` (`ChildGuid`) · `DESIGN_Scenario_Macros.md` SR-150, SR-157 ·
`MacroInsertion.cs:23-45`.

| the plan rests on | code — how it IS | design |
|---|---|---|
| an instance whose `MacroInstance` record changes **re-expands from the files and reconciles**: the record compares by VALUE, macro AND args (`MaybeReconcile`, *"the record compares by value (args + macro)"*), so a changed macro already triggers a re-expansion at the instance's anchor | ✅ `MacroExpansionSystem.cs:358-360` | ✅ SR-150, SR-157 |
| reconcile is BY CHILD GUID: a child whose GUID persists keeps its entity and gets ONLY `SimTransform` and `EntityInfo` re-applied; a changed behaviour param reaches NEW children only | ✅ `MacroExpansionSystem.cs:343-348` | ✅ SR-150 |
| a child's GUID = Derive(instance GUID, prefix + the child's GUID INSIDE the macro file) ⇒ ⚠ a course made by COPYING another course file shares those inner GUIDs, so swapping between them would KEEP the shared targets with their old state | ✅ `SliceExpander.cs:74` | ⛔ no design covers a macro change |
| `InsertMacro` creates a NEW instance; its heading is a number defaulting to 0 | ✅ `MacroInsertion.cs` | Macros §16 |

```mermaid
sequenceDiagram
  participant W as who swaps (the training flow · the instructor · a rule)
  participant L as LaneCourse.Set (Hrot.Common)
  participant E as the edit framework
  participant X as MacroExpansionSystem (the lane's owner)
  participant C as the new course's children
  W->>L: Set(lane, "courses/field-fire-50-300", args)
  L->>L: refuse unless the lane's course is IDLE (no exposure up) — or Force (the instructor)
  L->>E: EditOp.Write — the lane's MacroInstance := {new macro, args}
  E->>X: the record changed (macro differs)
  X->>X: MACRO changed ⇒ FULL REPLACE: destroy every child of the old expansion
  X->>C: expand the new course at the lane's anchor (its position + heading)
  C-->>W: MacroExpansionStatus Done — the new course controller starts its progress at row 0
```

*What the picture shows that prose hid: the lane IS the anchor, so a swap is one edit of the lane's own record, and the existing expander does the rest. The
`InsertMacro` heading problem never arises. The one new rule sits in the expander: a different MACRO replaces everything, never reconciles by GUID.*

| # | decision | why |
|---|---|---|
| T-103 | ⛔ **SUPERSEDED by §13 T-113 / T-117** (the swap is StopEpisode + StartEpisode) — ⭐⭐⭐ **a course swap = changing the lane's `MacroInstance` {course, args}**, through ONE API `LaneCourse.Set(world, lane, course, args, force)` in `Hrot.Common` (an `EditOp.Write` on the lane through the edit framework, like `DeviceEquip`), plus a rule verb **`SetCourse {lane: "@Key", course, params}`** for scenarios. The training flow, the instructor (Details ▸ Lane form, T14, live) and a rule all use it. ⛔ No `InsertMacro` of a second instance. | 🔒 user (*"do not defer"*); ⭐ the anchor is the lane, so its heading is right by construction |
| T-104 | ⭐⭐⭐ **a changed MACRO is a FULL REPLACE in `MaybeReconcile`**: when the expanded-with macro differs from the instance's macro, every child of the old expansion is destroyed and the new course expanded fresh. An ARGS-only change keeps today's reconcile by GUID. | ⚠ claim row 3: copied course files share inner GUIDs, and reconcile would keep a stale target re-applying only its transform and name |
| T-105 | ⭐⭐ **the course's DEFINITION and PROGRESS (T-101) live on a COURSE CONTROLLER entity inside the macro**, not on the lane, so a swap replaces them with the course and the progress always starts at row 0 with a new seed | one owner, cleaned up by the swap itself |
| T-106 | ⛔ **SUPERSEDED by §13 T-113 / T-117** (the swap is StopEpisode + StartEpisode) — ⭐⭐ **when a swap is allowed**: when the course is IDLE (no exposure up, no round in flight at its targets); otherwise it is refused with the reason, unless `force` (the instructor), which first ends the running attempt as **Aborted** through the training flow. The avatar stays where he stands; the new course's `Load` cue (T-89) tells him the course changed. | the debrief must never mix two courses |
| T-107 | ⛔ **SUPERSEDED by §13 T-113 / T-117** (the swap is StopEpisode + StartEpisode) — ⭐ **the training flow uses the swap for a plan step that chains courses in ONE run** (for example M-1's three strings as three short courses) and for the instructor's "next course". *Repeat* and *Next* to another step still RELOAD (training T-69), so every attempt starts from the authored world. | a clean attempt stays the default |

| proof | |
|---|---|
| rails | the swap destroys EVERY old child (including two course files that share inner GUIDs) and creates the new course at the lane's anchor and heading · an args-only edit still reconciles by GUID (unchanged) · refused while an exposure is up; forced ⇒ the attempt Aborted · the progress restarts at row 0 · the lane turned 90° ⇒ the swapped course faces down the lane |
| scenario `mk-course-swap` | a lane with course A; a rule `SetCourse` to course B at t = 20 s; expect rows: A's targets gone, B's targets at their relocated positions, B's first exposure up at its schedule time, A's measures closed |

⭐ **Slice: TR-S1e (course swap)** joins slice 1, after TR-S1c (pop-ups, lanes, courses). The `InsertMacro` heading default (T-102 ①) is NOT needed for this path;
it stays an independent small improvement for other macros.

## 13. A course run IS an EPISODE — the episode gives the lifecycle, the isolation and the evaluation scope; the macro gives the content *(🔒 user, `2026-11-29`)*

> *"Shouldn't this have its own evaluation? Did you mean that we can have different courses and just dynamically instantiate them on the lane by expanding their
> macros? How could we evaluate such a dynamically instantiated stuff? Isn't this exactly what the episodes are all about? Could you please read their owning
> design and try to match it with what we are trying to achieve in the marksmanship? I guess the episodes are exactly those little scenarios or macros, whatever
> we implement them, but the important part is that they might have some evaluation defined."*

**INVENTORY (§13):**
- Read `docs/designs/mgmt-1/DESIGN.md` §10 "Stories — Multi-Tenant Micro-Scenarios" (§10.0–§10.6) end to end.
- `DESIGN_Scenario_Rules.md:58, :1079` (*"Stories (per-trainee micro-exercises, evaluation filtered by story) — designed, NOT built … a story = one more evaluation scope (later)"*).
- grep `EpisodeTag` found its users: `Fdp.Core/EpisodeTag.cs`, `ScenarioSerializer.cs:409, :537`, `ReferenceEpisodeLoadHandler.cs`, `CgfEpisodeLoadHandler.cs:17-29, :95-118`, `StagingEntityExtractor`, `EpisodeRecorderModule.cs`, `RecordingConfiguration.cs:24`, `EcsRecordReplayController`.
- ⛔ None in `Hrot.Common/Macros`, `Combat`, `ScenarioRules` or the objective behaviours.
- `EpisodeReplayTag.cs` exists; no playback class.
- Coverage could not be checked.

| the match rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| an EPISODE (the design's *Story*) is an isolated micro-scenario run INSIDE the live world while the cluster stays Live: started, stopped, replayed for immediate feedback, then forgotten | ⚠ half built (below) | ✅ mgmt-1 §10.0, §10.6 |
| **built**: `StartEpisode` loads a scenario FILE as an episode and stamps every entity it creates with `EpisodeTag {EpisodeId}`; `StopEpisode` destroys every entity carrying that tag (through the lifecycle, not a raw destroy); a per-episode RECORDING (`EpisodeRecorderModule`, filtered by the tag) | ✅ `CgfEpisodeLoadHandler.cs`, `ScenarioSerializer.cs:537`, `EpisodeRecorderModule`, `RecordingConfiguration.cs:24` | ✅ §10.1, §10.3, §10.6 |
| **designed, NOT built**: tag INHERITANCE (*"systems that spawn child entities must propagate the parent's StoryTag"*, e.g. a fired round); EVENT ISOLATION (*"evaluator and scoring modules validate this ID … preventing cross-story scoring contamination"*); the episode as an EVALUATION SCOPE; GHOST replay beside the live world | ⛔ no `EpisodeTag` in macros, combat, rules; no playback | ✅ §10.1, §10.4–§10.5; Scenario Rules :1079 |
| ⛔ an episode today is placed where its file was authored: **no relocation** (an episode file is a whole scenario at its own coordinates) | ✅ `PrepareStartEpisode` extracts the file as-is | mgmt-1 §10.0 (*"non-overlapping zones"*) |
| a MACRO is relocatable content (anchor → instance, params, nesting, closed objectives) but has NO lifecycle, isolation or own recording of its own | ✅ Macros §0, §10 | ✅ SR-127, SR-58 |

⇒ ⭐ **The user is right, and the two concepts are COMPLEMENTARY, not rivals.** An episode answers *"a bounded run inside a live world: start it, stop it,
record it, replay it, and score it in isolation"*. A macro answers *"put this authored content HERE, turned THIS way, with THESE params"*. A course run on a lane
needs both.

```mermaid
classDiagram
  direction LR
  class Episode { <<EXISTS, half built>> EpisodeId · StartEpisode / StopEpisode / ReplayEpisode / ForgetEpisode · EpisodeTag on every entity · its own recording }
  class CourseMacro { <<macros/courses/…>> targets · CourseSchedule · the course's OWN objectives (root = verdict + indicators) · params: trainee, lane }
  class ShootingLane { <<§8>> the anchor (firing point + heading) · the trainee start }
  class Trainee { the spawned man · TraineeOf attemptId, episodeId }
  class Attempt { 1 attempt = 1 episode }
  Episode *-- CourseMacro : its content, instanced AT the lane
  CourseMacro ..> ShootingLane : relocated to
  CourseMacro ..> Trainee : objectives' subject = the trainee arg
  Attempt --> Episode
  Episode ..> Trainee : scores only HIS rounds at ITS targets
```

*What the picture shows that prose hid: the trainee and the lane live in the scenario, and the COURSE comes and goes as an episode. Its objectives are inside
it and are bound to the trainee when it starts, so the late-binding problem disappears: he already exists before the course begins. Stopping the episode
removes every target, schedule and objective by its tag, so the next course starts clean without reloading the world.*

| # | decision | why |
|---|---|---|
| T-113 | ⭐⭐⭐ **a course run on a lane = an EPISODE whose content is the course MACRO instanced at the lane's anchor**: `StartEpisode {episodeId, course, args, lane, trainee, attemptId}` creates ONE macro instance at the lane, tagged with the episode, and the expander relocates and creates its children, every one tagged too; `StopEpisode` removes them all by the tag. ⛔ SUPERSEDES §12's swap through the lane's `MacroInstance` (T-103 / T-106 / T-107): **a swap is StopEpisode + StartEpisode**. T-104 (a changed macro is a full replace) stays as a general guard for macros | 🔒 user (*"isn't this exactly what the episodes are all about?"*); ⭐ the built half of episodes (start, stop by tag, a recording) is exactly the lifecycle a course needs |
| T-114 | ⛔ **REVISED by stations §6 E-16** (a per-trainee MemberEvaluation over the lane's trainees, bound late) — ⭐⭐⭐ **the course carries its OWN EVALUATION**: its objectives are inside the course macro (closed, SR-58): ONE root composite (the attempt's verdict) and the indicator objectives under it, with the course macro's header listing them (`training.root`, `training.indicators`, the shape of training data-and-rules §10 G-5c). Their subject is the macro's `trainee` param, bound at `StartEpisode` to the man already on the lane | 🔒 user (*"they might have some evaluation defined"*); the trainee exists before the course, so no late binding is needed |
| T-115 | ⭐⭐ **the episode is the evaluation SCOPE**: the course's measures count only what belongs to the episode: an `AimedShot` carries the shooter's `EpisodeId` (from his `TraineeOf {attemptId, episodeId}`) and a target carries the episode's tag; a measure reads only shots and targets of its own episode. This is the designed *"event isolation … preventing cross-story scoring contamination"* (mgmt-1 §10.1), made concrete for marksmanship | ⭐ two lanes side by side (the shared world, training T-39) can never score each other's rounds |
| T-116 | ⭐⭐ **tag inheritance, the designed rule, implemented where marksmanship needs it**: ① the macro expander copies the instance's `EpisodeTag` to every child (and to nested instances); ② `AimedShot` takes the episode from the shooter's `TraineeOf`. ⚠ A fired ROUND itself need not be tagged (rounds live < 2 s and are scored through their `AimedShot`) | the minimum of mgmt-1 §10.1's inheritance that scoring needs |
| T-117 | ⛔ **REVISED by stations §6 E-14 / E-17** (episodes are independent of players; an attempt = one participation) — ⭐⭐ **1 attempt = 1 episode** for course training: the training flow starts an episode per attempt on the trainee's lane; *Repeat* and *Next* are StopEpisode + StartEpisode, with NO world reload; the trainee is reset at the lane's start (position, stance, ammunition from the course's loadout) by the flow. The attempt's verdict is the episode's root. ⛔ SUPERSEDES training T-69's "Repeat reloads" FOR COURSE TRAINING (a whole-scenario type like navigation still reloads) | faster, and clean by construction (destroy by tag) |
| T-118 | ⭐ **two attempt scopes, ONE attempt shape**: a SCENARIO attempt (navigation: the whole run; verdict = his `MemberEvaluation` member root, data-and-rules §10) and an EPISODE attempt (marksmanship courses: verdict = the episode's root). Both fill the same `AttemptDraft`; the scenario's `training` block says which (`"scope": "scenario" \| "episode"`) | one record, one service, two ways to bound a run |
| T-119 | ⭐ **the replay**: slice 1 (one lane per cluster) uses the cluster's DAR (T-46); the episode's own RECORDING (built) is the source for the designed GHOST replay later, which the shared-world mode needs (DAR would pause every lane) | stated: DAR first, ghosts when lanes share a world |

| what episodes still need, for this | where it is designed | in which slice |
|---|---|---|
| `StartEpisode` with a RELOCATABLE content (a macro + args + an anchor entity) instead of a whole scenario file | ⛔ new (an extension of mgmt-1 §10.6's payload) | TR-S1e (replaces §12's swap) |
| tag inheritance through the macro expander | mgmt-1 §10.1 (the rule) | TR-S1e |
| objectives scoped to an episode (the course's measures read only its shots and targets) | Scenario Rules :1079 (*"one more evaluation scope"*) | TR-S1b / S1c |
| the trainee's `TraineeOf` carrying the episode | this §, T-115 | TR-S1e |
| ghost replay of an episode beside the live world | mgmt-1 §10.4–§10.5 | later (shared-world lanes) |

| # | question | lean |
|---|---|---|
| Q-42 | **does navigation (training management's first type) move to episodes too?** | ⭐ not now: navigation is a whole-scenario run (`scope: scenario`), which tests management with no episode work at all; episodes arrive with marksmanship, and a later navigation course can use them unchanged |

## 14. B-1 — the TEST AIM: an offset on the face and a seeded sway *(backend, `2026-12-02`, CE-4801; T-82; build-state: READY-TO-BUILD)*

**INVENTORY** *(at `backend@c3ada0c3f`; grep + reads)*: the aim is ONE place — `ScriptedStation.LookFrom` (`ScriptedStation.cs:357-375`): the device's
world position looks at `_aimPoint` or the `_aimAt` unit's centre + `AimHeight`; the parser `ScenarioChecks.cs:1012-1020` takes `control.aim` as a unit's name
or a point. A shot row already carries its strike point (`CombatReport.cs:46`, `"end"`) and a `where` filter compares any field path (`ScenarioVerification.cs:1134`).
⛔ No sway, no offset, no group measure exists (the measures are CE-4800, coordinator). ⭐ The proven practice: a test fixture aims by an offset on the target and a
bounded, seeded oscillation — a deterministic function of time, so a run is repeatable at every thread count.

```mermaid
classDiagram
  direction LR
  class StationAction { <<existing, + 2 fields>> AimAt · AimPoint · + AimOffsetMm (x right, y up) · + Sway (amplitudeMil, hz, seed) or null }
  class ScenarioChecks { <<existing parser>> control.aim : name · point · + object (at, offsetMm) · + control.sway : object (amplitudeMil, hz, seed) or null }
  class ScriptedStation { <<existing>> LookFrom(device): the aim point + the offset on the plane facing the shooter, then the sway's yaw / pitch }
  class TestSway { <<NEW static, pure>> Angles(rel, amplitudeMil, hz, seed) → (yaw, pitch) mrad · bounded by the amplitude }
  ScenarioChecks --> StationAction
  ScriptedStation ..> StationAction
  ScriptedStation ..> TestSway
```

*What the picture shows that prose hid:* the whole feature is two numbers added to ONE look the station already computes — nothing reaches the device, the fire
path or the ballistics; the sway is a pure function of the scenario's time, so the same run gives the same rounds.

```mermaid
sequenceDiagram
  participant J as checks.json do-row
  participant S as ScriptedStation (each frame)
  participant D as rifle device (DevicePose)
  participant W as the man's weapon (fire path, B2 flight)
  J->>S: control {aim: {at: "Face 25", offsetMm: [50, -20]}, sway: {amplitudeMil: 2, hz: 0.7, seed: 3}}
  S->>S: P = the aim point + right·0.050 + up·(−0.020)  (right / up of the line device → aim point)
  S->>S: look at P, then + TestSway.Angles(rel) (yaw, pitch)
  S->>D: the look frame (as today)
  J->>S: control {press TRIGGER}
  D->>W: the shot along the bore (unchanged)
```

| # | decision | rejected — one line |
|---|---|---|
| B1-1 | `control.aim` gains an OBJECT form `{at: <name or point>, offsetMm: [x, y]}`; the string / point forms stay. The offset lies on the plane facing the shooter at the aim point: **x = right, y = up as he sees it** (up = the world up made perpendicular to the line) | an offset in world axes: it would depend on where the shooter stands |
| B1-2 | `control.sway: {amplitudeMil, hz, seed}` (milliradians; `seed` default 1) adds `yaw = A·sin(2π·hz·t + φ₁)`, `pitch = A·sin(2π·hz·1.37·t + φ₂)`, φ from the seed; **t = the scenario's relative SIM time** (`rel`, the time every `at` uses); `sway: null` or amplitude 0 stops it; it persists across later `control` rows like the aim | a random walk: unbounded, so no band could be asserted · wall time: not repeatable |
| B1-3 | the impact band the sway predicts at range R: **each axis within offset ± A·R mm** (1 mrad = 1 mm per m) | — |
| B1-4 | ⛔ nothing below the look changes: the device, the brain, the fire path and B2's flight see an ordinary look | a sway inside the device: the replica already brings its own (steadiness) |

**Proof — `mk-sway`** (an Observer + rifle + M4A1 as `dv-rifle-crosshair`, a face 25 m out): ① 5 rounds, sway 0, offset [0, 0] ⇒ every `end` inside a box of
±2.5 mm per axis (group < 5 mm) · ② offsets [+100, 0], [0, +100], [−100, −100] ⇒ each `end` within 2 mm of the sway-0 impact moved by its offset · ③ sway
A = 2 mrad, 1 Hz, 5 rounds ⇒ every `end` within offset ± 50 mm + 2 mm, and NOT all inside ① 's box (the sway is real) · the golden unmoved at 1 / 4 / 8 threads.
Expect rows use the existing `shot` cue with `where` on `end.*` — ⛔ no new cue.

**✅ AS BUILT `2026-12-02` (`42f4b3602`, CE-4801)** — as designed (`TestSway.cs`, `ScriptedStation.LookFrom`, the parser in `ScenarioChecks`; rails `ScenarioChecksTests.B1_*`;
`mk-sway` passes, the golden the same at 1 / 4 / 8 threads and under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; `dv-rifle-crosshair` unmoved). Deviations:
⚠ **the phase rows aim at a POINT on the face's front**, not at the target unit: the face stands 24.4 m from the shooter, so an offset aimed at the unit's centre
(25 m) lands ×0.976 on the face — the offset is exact only at the plane it is applied on (B-2's face plane makes this the face itself) · a band "inside ±X" is
written as `never` rows on each side of each axis (`where` takes one condition per field) · "outside ①'s box" uses a 10 mm margin on one side per axis.

## 15. B-2 — the SCORING FACE built: one face model, five target types, the archery target routed *(backend, `2026-12-02`, CE-4798; T-18, T-19, T-76; build-state: READY-TO-BUILD)*

**INVENTORY** *(at `backend@cd8c199a3`)*: `scripts/cbm.sh search_graph '.*(Archery|ScoringFace|TargetScor|Silhouette|Bullseye).*' label Class` → 0 (the DTO is a
`record`; grep is the inventory here — ⚠ coverage not checkable). grep `ArcheryTargetDto` / `ArcheryScoring`: the DTO (`ArcheryTargetDto.cs`, centre Z, ring width,
rings) · the ONE rule `ArcheryScoring.RingAt` (offset across the travel from a centre POINT — no plane) · its readers: `ArcheryScoreBehavior.Add` (the measure, arrows
only), `CombatReport.cs:53` (the shot row's `ring`), `HitResolutionSystemDetonationTests.cs:219` · the one type `UrbanCombatTkbCatalog.ArcheryTarget` (2015: a 0.3 × 1.2
× 1.4 m oriented box, front along its local +X) · `bw-archery-contest` and the `dv-rifle-*` scenarios read `ring`.

```mermaid
classDiagram
  direction LR
  class ScoringFaceDto { <<NEW TKB Body.ScoringFace>> FaceCentreZ · Width · Height · Depth (behind the front) · NoShoot · Zones (inner first) }
  class ScoringZone { Name · Shape Circle / Ellipse / Rect / Polygon · CentreX · CentreY · SizeX · SizeY · Points[] (polygon) · Score · Required }
  class TargetScoring { <<NEW static, the ONE rule>> FaceOf(world, target) · StrikeOnFace(target, hit, travel) → face x,y · ZoneAt(face, x, y, radius) → zone, score · ScoreAt(world, target, hit, travel, radius) }
  class ArcheryTargetDto { <<existing, kept as authoring SHORTHAND>> ⇒ ScoringFace.FromArchery: 10 circles }
  class ArcheryScoring { <<existing>> RingAt ⇒ routes to TargetScoring }
  class CombatReport { <<existing shot row>> ring (kept) · + zone · + score · + faceX · + faceY (mm) }
  class TargetCatalog { <<UrbanCombatTkbCatalog>> 2015 archery (ScoringFaceDto) · + round 10-ring · full / half silhouette · head · no-shoot }
  ScoringFaceDto *-- ScoringZone
  TargetScoring ..> ScoringFaceDto
  TargetScoring ..> ArcheryTargetDto : FromArchery, cached per type
  ArcheryScoring ..> TargetScoring
  CombatReport ..> TargetScoring
  TargetCatalog ..> ScoringFaceDto
```

*What the picture shows that prose hid:* ONE scoring routine; the archery DTO survives only as a shorthand that BECOMES ten circular zones, so a saved archery
target still loads and scores by the same code as a silhouette.

| # | decision | rejected — one line |
|---|---|---|
| B2-1 | **the face plane**: the prop's front is its local +X at `BodyGeometry.Length/2`; the face lies `Depth` behind it; its centre `FaceCentreZ` up; **face x = right as the SHOOTER facing it sees (= world `cross(up, n)`), y = up** | measuring from a centre point (today): a silhouette's head is not round about it |
| B2-2 | **the strike on the face** = the round's line (strike point − travel) ∩ the face plane; no travel ⇒ the strike projected onto the plane | the strike point on the box: it sits on the front, `Depth` away |
| B2-3 | **the line-cutter rule**: a zone is hit when the bullet's EDGE touches it — each shape tested grown by the round's radius (half its calibre, from the ammo TKB; 0 when unknown); the first zone in order (inner first) wins; outside every zone but on the face ⇒ zone "" score 0; off the face ⇒ none | the centre only: ranges score by the edge |
| B2-4 | `ArcheryTargetDto` stays as the authored SHORTHAND, turned into a `ScoringFaceDto` (10 circles, score 10…1) once per type; `ArcheryScoring.RingAt` returns `TargetScoring`'s score for it. ⚠ **`bw-archery-contest`'s golden must not move**: if the edge rule changes an arrow's ring there, that is a FINDING to report, not a reason to keep two rules | two rules side by side: ruling 9 |
| B2-5 | **the five types (T-19)** as TKB props in the backend's free ids beside 2015, each the archery prop's shape with its own face (starter numbers, tuning is data): **round 10-ring** (1.0 m face, rings every 5 cm) · **full silhouette** (0.5 × 1.5 m: head ellipse, centre-chest circle, torso rect, outer rect) · **half silhouette** (0.5 × 0.65 m: head + chest) · **head target** (0.25 × 0.30 m) · **no-shoot silhouette** (`NoShoot`: every zone scores −1 and is `Required` = 0 hits). Hidden from the palette until ui's looks (as 2015) | waiting for ui's looks: the scoring does not need them |
| B2-6 | the shot row gains **`zone`, `score`, `faceX`, `faceY`** (mm, invariant) beside `ring` — the scenarios judge by them until B-3 moves `where` onto the `AimedShot` record | a new cue: `where` already filters a shot row |

**Proof — `mk-face-zones`** (the test aim of §14, a face of each type 25 m out): per type one round at the centre · just inside and just outside one zone line
(± the radius + 3 mm) · the rim · off the face ⇒ each row's `zone` / `score` the authored one, the off-face round `zone` null · **`bw-archery-contest` passes with
its golden unmoved** · rails: `ZoneAt` per shape with the edge rule, `StrikeOnFace` on a turned target, `FromArchery` equals the old `RingOf` on a sweep of
distances, 0 B per call.

**✅ AS BUILT `2026-12-02` (`6edf766f1`, CE-4798)** — as designed: `TargetScoring` (the one rule), `ScoringFaceDto` + `ScoringZone`, `ArcheryScoring` routed, types
**2023 round 10-ring · 2024 full silhouette · 2025 half silhouette · 2026 head · 2027 no-shoot** (`UrbanCombatTkbCatalog`), the shot row's `zone` / `score` /
`faceX` / `faceY`; `mk-face-zones` (30 rounds, 6 faces) passes, golden the same at 1 / 4 / 8 threads and under the parallel env; **`bw-archery-contest` GOLDEN
same** (no arrow's ring moved); 0 B per `ScoreAt`. Deviations: ⚠ **the bullet radius** — the munition TKB has no calibre: half the round's look `Diameter`
when it has one (arrow, tracer), else the reference library's calibre by template name (5.56 ball 2.78 mm), else 0; cached per ammo · `ShotRecord` gains `Ammo`
(set in `FireProcessingSystem`) so the row knows the round · **the archery SHORTHAND's plane passes through the prop's ORIGIN** (as the old rule measured), so oblique
arrows score as before; the 3-argument `RingAt` (no travel) keeps the old straight distance · two ArcheryScore rails moved their INPUTS: an arrow exactly on the
ring 8/7 line (18 cm) now touches ring 8 by its 4 mm edge (moved to 19 cm), and the depth case's target now faces the arrow (a plane needs a facing) · `zone` is
`""` on the face outside every zone, null off it.

## 16. B-3 — the per-shot RECORD built: `AimedShot` *(backend, `2026-12-02`, CE-4799; T-31…T-34, T-74, T-77…T-79, T-83, T-84; build-state: READY-TO-BUILD)*

**INVENTORY** *(at `backend@d6dd59730`; grep + reads)*: the PRECEDENT is `CombatTraceSystem` (`CombatModule.cs:47`, PostSimulation, serial) mirroring `ShotLog` into
the RECORDED unmanaged `ShotTraces` singleton (`CombatTraces.cs:54-75`, `NoScenario`) that `FireTraceGizmo` draws · the post-spawn fire event
`WeaponFireNotification` already carries `Round`, `FiredAt`, `Shooter` (= the carried weapon, §22) (`WeaponFireEvents.cs:118-155`); the INTENT carries `Device`,
`DeviceSeq`, `Human` (`:97-101`) · `DetonationNotification.Round` EXISTS (`DetonationNotification.cs:77`) but `HitResolutionSystem`'s bullet strike does not set it
(`HitResolutionSystem.cs:174-189`) · the device's `WeaponDeviceAim` has `Steadiness`, `ShotSteadiness`, `SightHeightM` (`WeaponDeviceAim.cs:22-42`) · a scenario's
`review: {at}` re-runs a live run through the master (`ScenarioChecks.cs:359`) · ⛔ there is NO training pack: training's systems are behaviours, so T-33's "the
training pack" is read as **the combat module, beside `CombatTraceSystem`**, gated so it costs nothing where no scoring face exists.

```mermaid
classDiagram
  direction LR
  class AimHistory { <<NEW on the rifle device, unmanaged, NOT recorded>> 8 samples (t, origin, dir) at 7 Hz · Head · written by RifleBehavior's own tick }
  class ScoringTarget { <<NEW tag, unmanaged>> set at creation on a type with a ScoringFaceDto (a TKB translator) — the faces to search }
  class AimedShot { <<NEW entity, unmanaged, RECORDED, NoScenario, ~150 B>> Round · Shooter · Weapon · Device · FiredAt · Target · Outcome · FaceX · FaceY (int16 mm) · Zone · Score · Trace[15] (int16 x,y mm) · OffFace (16 bits) · Steadiness · Points · Open }
  class AimedShotSystem { <<NEW, serial, CombatModule PostSimulation, after CombatTraceSystem>> fire ⇒ open · strike / end ⇒ place · samples ⇒ trace · close · skips while replaying }
  class TargetScoring { <<§15>> StrikeOnFace · ZoneAt }
  class HitResolutionSystem { <<existing>> + DetonationNotification.Round = the bullet }
  class CombatReport { <<existing shot row>> zone / score / faceX / faceY READ FROM the record when one exists · + trace count }
  AimedShotSystem --> AimedShot : creates, fills, closes
  AimedShotSystem ..> AimHistory : copies 7 before + 7 after
  AimedShotSystem ..> ScoringTarget : the miss's closest face
  AimedShotSystem ..> TargetScoring
  AimedShotSystem ..> HitResolutionSystem : the strike by Round
  CombatReport ..> AimedShot
```

*What the picture shows that prose hid:* every reader of a shot (the shot row the scenarios judge, later the measures, the debrief and the gizmo) reads ONE record
filled by ONE serial writer from events that already exist — the fire path is not touched, and the device only keeps its own ring.

```mermaid
sequenceDiagram
  participant Dev as RifleBehavior (device tick)
  participant F as FireProcessingSystem
  participant H as HitResolutionSystem
  participant S as AimedShotSystem (serial)
  loop every device tick
    Dev->>Dev: AimHistory sample when 1/7 s passed (its own entity)
  end
  F-->>S: WeaponFireNotification {Round, Shooter=weapon, FiredAt}
  S->>S: open AimedShot (Round), the man = the weapon's controller, device = his rifle, trace 1–7 = the ring's last 7, point 8 = the round's start line
  H-->>S: DetonationNotification {Round, hit, travel} on a ScoringTarget
  S->>S: FaceX/Y, Zone, Score = TargetScoring (§15), Outcome Hit
  Note over S: no strike on a face by the round's end ⇒ Miss: the face the bore line passes closest to (angle), the line ∩ its plane
  loop the next 1 s
    S->>S: append each new AimHistory sample (8–15), projected on the record's face
  end
  S->>S: close (also every open one at the run's end)
```

| # | decision | rejected — one line |
|---|---|---|
| B3-1 | **one `AimedShot` ENTITY per round fired at or striking a scoring face**, any shooter (T-77); created LOCALLY by the serial system, as a bullet is (single node, T-83) | a recorded singleton ring like `ShotTraces`: every shot would re-record the whole ring |
| B3-2 | **"fired at a face"** = the round strikes a `ScoringTarget`, or its start line passes within **3° of a face centre** (a miss); otherwise no record — so the military simulation's rounds cost one event read and nothing else | records for every round: thousands of AI rounds |
| B3-3 | `HitResolutionSystem` **sets `DetonationNotification.Round`** (the field exists, unset for a bullet strike) — the exact join, even in AUTO | joining by time / shooter: wrong in a burst |
| B3-4 | **`AimHistory` is the device's own transient ring** (written in `RifleBehavior.Tick`, the parallel rule's own-entity write; `[DataPolicy(NoRecord)]`-equivalent — check the attribute); 8 samples, one each 1/7 s of sim time; the record COPIES out of it | a shared buffer: a cross-entity write |
| B3-5 | **trace points are int16 mm on the record's face plane with one OffFace bit each** (T-79); point 8 = the round's start line on that face; a shooter without an `AimHistory` gets point 8 only (T-77) | — |
| B3-6 | `Steadiness` = the device's `ShotSteadiness` at the shot (T-32) | from the 15 points: too coarse |
| B3-7 | ⭐⭐⭐ **only a HUMAN's round is recorded** *(CE-3425, `2026-12-27`)* — the man who fired it (the weapon's controller, or the operator of the console commanding it) is held by a station (`PossessedBy`, any mode); an AI man's round opens no record, searches no face or figure, and its strike gives birth to none. 🔒 User, verbatim: *"Aimedshot is only usefull for marksmanship training when human trainee is shooting, by no means it is a generaic feature and not at all for game ai entities"*. ⛔ SUPERSEDES B3-1's / T-77's *"any shooter … an AI archer too"*. 📐 Why it was found: at 1 000 AI men (`perf-stress`, Windows Release) E-1's site-0 figures made **7 758 records in 86 s**, replicated to every node, and `AimedShotSystem` cost the CGF **77 ms a frame** — B3-2's promise (*"the military simulation's rounds cost one event read"*) had been lost when §22 made every person a figure. As built: `AimedShotSystem.Recorded` (production constructor gates; the rails' stand-in constructor takes `humanOnly`), rail `AimedShotSystemTests.CE3425_OnlyAHumansRound_IsRecorded_NeverAnAiMans` | recording every round and capping / expiring records: the replication and the per-fire figure walk stay; scoping figures by site only: a held man outside a course (`mk-engage-record`) records too |
| B3-7 | the system **does nothing while the cluster is replaying** (`ClusterStates.IsReplaying`) and closes every open record when the run ends (T-83) | — |
| B3-8 | the shot row (`CombatReport`) takes `zone` / `score` / `faceX` / `faceY` FROM the record when one exists (§15 B2-6 computed them; now ONE source) and gains `trace` (points filled) and `closest` (a miss's face) — the scenarios judge by them | a new cue |

**Measured before building (step 0 of the worker):** ① the recorder keeps a locally created entity's unmanaged component and a seek restores it (the bullets' precedent) · ② the free component ids (`GlobalComponentIds`, the backend's block) · ③ which attribute marks a component not recorded.

**Proof — `mk-shot-record`** (the test aim, a round face 25 m out, 5 aimed hits at offsets + 1 round aimed 1 m off the face): 6 shot rows with a record · each hit's
`faceX/faceY` within 5 mm of its offset from the centre impact · the miss's `closest` = the face · every record's `trace` = 15 · with `review: {at}` the review
re-reads the same 6 · under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` · rails: the ring's 0 B steady frame, `AimedShotSystem` 0 B when no round flies, the int16 /
OffFace clamp, the 3° rule. ⚠ `stepped-hash.py --threads 1,4,8` cannot exercise a scripted rifle (≥ 6 networked entities, no press rows — the rifle report's G-3):
the golden at 1 / 4 / 8 threads stands in, as there.

**✅ AS BUILT `2026-12-02` (`d0a2aa86a`, CE-4799)** — components **`AimHistory` (id 9) · `ScoringTarget` (10) · `AimedShot` (11)** (`GlobalComponentIds`; the backend
block 434–449 is full, 9–19 are free); `AimedShotSystem` serial after `CombatTraceSystem`; `ScoringTargetTkbTranslator` tags a faced prop; `HitResolutionSystem` sets
`DetonationNotification.Round`; the shot row reads `zone / score / faceX / faceY` from the record and gains `trace` / `closest`. `mk-shot-record` and its live twin
`mk-shot-record-review` (`review` cannot share a run with a golden) pass, golden the same at 1 / 4 / 8 threads and under the parallel env; no other golden moved.
Step 0: a LOCALLY created entity's unmanaged component IS recorded and restored (the bullets' precedent; `DESIGN_Replay_Census_H0.md:148`). Deviations:
⚠⚠ **`AimHistory` is RECORDED (`NoScenario` only), against T-32's "not saved to recording"** — with `NoReplay` the review's RETURN drops the ring and the
review check (H5) reports "return differs, after different" (the first second of traces after a seek differs). Cost: 8 samples × 28 B per rifle device, changed
~7 × a second. ✅ **RULED `2026-12-02` (R-3123): KEEP IT RECORDED** — 🔒 user: *"keep the AimHistory recorded, if those rifle devices are created only for live trainees they are not numerous and the 1.5KB/sec is nothing"* (only a rifle DEVICE carries it — `DeviceTkbTranslator` adds it for `WeaponDevice` types — so AI shooters never do). ⚠ Kept because it is CHEAP, not because a live return NEEDS it: 🔒 *"returning to live with a physical device does not need restoring the aiming trajectory, but as it costs very litle we can afford it"* · the replay guard is
`ReplayState.IsActive` (what `CombatTraceSystem` uses) · a history sample's ORIGIN is the device's own position, and the trace anchors each sample's line at the round's
start (the parallel rule: the device's tick may not read the carrier's eye) · the trace's after-window is up to 1.5 s (a 60 Hz frame cannot land on 1/7 s: ~6.67 Hz)
· `Zone` −1 = on the face in no zone, −2 = off the face · `AimedShotSystem` takes an internal device lookup for its rail; the real chain is proven in
`RifleDeviceTests` · found: `dv-rifle-window` flaky AT BASE ([CE-3514](../../blueprints/Blueprint_Issues_Tracker.md)).

## 17. B-4 — POP-UP targets built: `TargetMechanism` and one system *(backend, `2026-12-02`, CE-4802; T-20, T-80, T-81; build-state: READY-TO-BUILD)*

**INVENTORY** *(at `backend@382926fa4`; grep + reads)*: ⛔ nothing raises or lowers a prop today · ⭐ the ONE "can it be found, targeted or hit?" rule is
`PhysicalPresence.IsHidden` (`Perception/PhysicalPresence.cs:8-30`), called by every door that gathers candidates — the collider hash (bullets), the perception grid,
EQS, the blast, the line-of-sight lists · the strike reaches a serial system as `DetonationNotification` (§16) · ⛔ no lane schedule exists yet (CE-4803 is the
coordinator's, H-2) ⇒ the schedule is AUTHORED on the target now and WRITTEN by the course later — the same fields.

```mermaid
classDiagram
  direction LR
  class TargetMechanism { <<NEW component, unmanaged, RECORDED>> Kind Static / PopUp · Up · UpSince · Exposure (seq) · FallsWhenHit · Count · Rise[8] · Hold[8] (s) · DownReason Hit / Timeout }
  class TargetMechanismSystem { <<NEW, serial, CombatModule PostSimulation>> at Rise[i] ⇒ Up, UpSince, Exposure++ · a strike by a round ⇒ down (FallsWhenHit) · Hold over ⇒ down }
  class PhysicalPresence { <<existing, + 1 case>> IsHidden: a PopUp that is down }
  class AimedShot { <<§16, + 2 fields>> + Exposure · + ReactionTime = FiredAt − UpSince }
  class CourseSchedule { <<coordinator CE-4803, LATER>> writes Rise / Hold }
  TargetMechanismSystem --> TargetMechanism
  PhysicalPresence ..> TargetMechanism : down ⇒ hidden
  AimedShot ..> TargetMechanism : at the shot
  CourseSchedule ..> TargetMechanism
```

*What the picture shows that prose hid:* "a lowered target is not hittable" is one new case in the rule every hit already asks — no second filter in the ballistics;
and the course (later) only WRITES the schedule fields a scenario can author today.

| # | decision | rejected — one line |
|---|---|---|
| B4-1 | **`TargetMechanism` is authored on the target** (scenario component data): `Kind PopUp`, up to 8 exposures `Rise[i]` (sim s from the run's start) and `Hold[i]` (s up), `FallsWhenHit`; recorded, so a review restores the pose state | rule verbs per pop-up: the schedule is data (T-80) |
| B4-2 | **`TargetMechanismSystem`, serial, in the combat module's PostSimulation after `AimedShotSystem`**: raises at `Rise[i]` (instant — the raise animation is ui's), lowers on a strike by any round (`DetonationNotification.Target`) or when `Hold[i]` is over; `UpSince` and `Exposure` record the exposure | a behaviour on the prop: props have no brain |
| B4-3 | **a PopUp that is down is HIDDEN** (`PhysicalPresence.IsHidden` + one case) ⇒ no round can hit it and no AI sees it | a collision flag: a second half of the rule (the file's own warning) |
| B4-4 | **`ReactionTime` = the shot's `FiredAt` − the target's `UpSince`**, on the `AimedShot` (§16 + `Exposure`, `ReactionTime`) | from the strike: the flight time is not the shooter's |
| B4-5 | ⛔ movers (T-20 `Mover`) are NOT in this slice (M-7, later) — the `Kind` leaves room | — |

**Proof — `mk-popup`** (the test aim, one full silhouette 50 m out, `Rise [3, 10]`, `Hold 5`): never `Up` before 3 s · a press 1.2 s after the rise ⇒ the target
down within 0.2 s of the strike and the record's `reaction` 1.2 ± 0.05 s · the second exposure not shot ⇒ down at 15 s (`DownReason Timeout`) · a round fired while
it is down passes through (no hit on it) · `review: {at}` restores `Up` · under the parallel env. **`mk-field-fire` (M-4)** is authored here on the coordinator's
course and passes once H-2 lands.

**✅ AS BUILT `2026-12-02` (`5d7233e05`, CE-4802)** — `TargetMechanism` (component **12**, `DataPolicy.Default`: saved with the scenario AND recorded; authored
`{"Kind":1,"FallsWhenHit":1,"Count":2,"Rise":[…8],"Hold":[…8]}`), `TargetMechanismSystem` after `AimedShotSystem`, `PhysicalPresence.IsLoweredPopUp` (0 B),
`AimedShot.Exposure` / `ReactionTime`, the shot row's `reaction` / `exposure`; `mk-popup` and `mk-popup-review` pass (1 / 4 / 8 threads, parallel env, review "return
exact"); a serial AI sweep of 10 scenarios gives the same verdicts and golden statuses at `d0a2aa86a` and after. Deviations: ⚠ **`Rise[i]` counts from the
mechanism's FIRST TICK** (stored as `Origin`) — the editor's run-start is not in the world; ⇒ **for H-2 the course that writes the schedule writes it relative to
the moment it writes it** (or sets `Origin`) · the scenario's "down within 0.2 s" is judged in a 0.6 s window (the field cue samples every 0.25 s); the rail pins the
same-frame lowering · a LOWERED face is skipped by the miss search, so a round fired at it makes no record.

## 18. CH-1 — the MEASURES over `AimedShot` *(backend, `2026-12-02`, CE-4800; T-35, T-77, T-85; build-state: BUILT — §18.1)*

**INVENTORY** *(at `backend@5a11aa6ee`; an `Explore` sweep + reads; ⚠ coverage not checkable)*: a measure is a behaviour on an objective entity
(`ObjectiveHost.Enter(..., ObjectiveRole.Measure)`, `ObjectiveStatus.Value / Target / Score`; the template `ArcheryScoreBehavior.cs`, the event-based `HitRatio`
`Measures.cs:34-78` with `MeasuresEvidence.cs:69-129`) · its Score = `ObjectiveRules.Score` (`Value/Target`, or `Target/Value` when lower is better,
`ObjectiveRules.cs:204-232`) · an attempt's indicators: `TrainingFlow.BuildDraft` → `ReadIndicators` (`TrainingFlow.cs:603-648`) copies `Value / Score / State`
of the entity the evaluation MACRO's `header.Training.indicators[]` row names by `@RefKey` (`TrainingBlocks.cs:65-86`) — id, skill, unit, good / bad are the
macro's (`HeaderStepCatalog.cs:53`; good / bad are display only, `IndicatorBars.cs:32-37`) · the skill must be in `training/areas.json` (`Proficiency.cs:38`) ·
the scenario's `training.evaluation` names a `MemberEvaluation` whose `library` is the macro (`nav-n1-three-checkpoints/scenario.json:11-21, 78-87`) · the check
grammar reads `lastAttempt.indicator(<id>).score` only (`TrainingCue.cs:108, 216-219`) — ⛔ no `.value` · cross-entity reads in the brain phase are declared
(`AiBrainReads.cs:24-65`, `BrainReads.cs`); `AimedShot` is written only by the serial `AimedShotSystem` (PostSimulation) ⇒ a STABLE read in the brain phase.

```mermaid
classDiagram
  direction LR
  class AimedShot { <<§16 entity>> Man · Target · FiredAt · Outcome · FaceX / FaceY · Score · ReactionTime · Start }
  class MarksmanshipEvidence { <<NEW static, the ONE reader>> ForEach(world, subject, since, last N, face?) over AimedShot — his men only (ObjectiveCensus.MenOf) }
  class TargetScore { <<NEW measure>> Value = Σ Score of his shots }
  class Dispersion { <<NEW measure, lower is better>> Value = the extreme spread of his hits on one face — mm (or MOA by the range) }
  class MissBias { <<NEW measure>> axis right / up · Value = the mean point of impact from the face centre (mm, signed) · Score: |v| within Target ⇒ 1 }
  class ReactionTime { <<NEW measure, lower is better>> Value = the mean ReactionTime of his pop-up shots (s) }
  class EvaluationMacro { <<NEW macros/evaluation/marksmanship/Default>> Training.indicators: score · group · bias-x · bias-y · reaction ⇒ the measures by RefKey }
  class TrainingCue { <<existing, + 2 paths>> lastAttempt.indicator(id).value · .state }
  MarksmanshipEvidence ..> AimedShot : a declared stable read
  TargetScore ..> MarksmanshipEvidence
  Dispersion ..> MarksmanshipEvidence
  MissBias ..> MarksmanshipEvidence
  ReactionTime ..> MarksmanshipEvidence
  EvaluationMacro ..> TargetScore
  EvaluationMacro ..> Dispersion
```

*What the picture shows that prose hid:* four measures, ONE reader of the shot records — the measures, the indicators, the debrief and the gizmo all read the same
`AimedShot` entities (T-35), and nothing reads an event a second time.

```mermaid
sequenceDiagram
  participant S as AimedShotSystem (serial)
  participant M as a measure (brain phase, its objective entity)
  participant E as MarksmanshipEvidence
  participant F as TrainingFlow (end of run)
  S->>S: records closed for his rounds
  loop each evaluation tick
    M->>E: ForEach(subject, since = its run start, last N, face)
    E-->>M: his records (stable read)
    M->>M: Value → ObjectiveStatus, Score by ObjectiveRules
  end
  F->>F: BuildDraft → ReadIndicators: Value / Score / State by the macro's @RefKey
```

| # | decision | rejected — one line |
|---|---|---|
| CH1-1 | **ONE reader `MarksmanshipEvidence`** over `AimedShot` entities: his men's records (`Man` ∈ `ObjectiveCensus.MenOf(subject)`), fired at or after the measure's run start (`since`), optionally the last N (a string) and one face; a query walk, 0 B; `AimedShot` declared a stable brain read | events (`HitRatio`'s way): a second shot source (T-77) |
| CH1-2 | **`TargetScore`** — Σ `Score` (misses 0); Target authored (default 50) | — |
| CH1-3 | **`Dispersion`** — the EXTREME SPREAD (largest centre-to-centre distance, T-85) of his HITS on one face (the `face` param, else the face of his first hit), in mm, or MOA with `unit: "moa"` (by the range from `Start` to the face); lower is better | the mean radius: the range's convention is the extreme spread |
| CH1-4 | **`MissBias`** — `axis: right | up`; the mean `FaceX` (or `FaceY`) of his hits, signed mm; Score 1 while |Value| ≤ Target, else Target / |Value| | one 2-D measure: an indicator holds ONE value |
| CH1-5 | **`ReactionTime`** — the mean `ReactionTime` of his records that have one (≥ 0); lower is better; default Target 2 s | — |
| CH1-6 | **the evaluation macro `macros/evaluation/marksmanship/Default`** with `Training.indicators` (score / group / bias-x / bias-y / reaction; skills `marksmanship.accuracy`, `.grouping`, `.speed`) and **the area `marksmanship`** in `training/areas.json` (levels 1–2) — the minimum the station flow needs; the PLAN is CH-3's | — |
| CH1-7 | the check grammar gains **`trainee(<key>).lastAttempt.indicator(<id>).value`** (and `.state`) — the record already holds `Value` (`Records.cs:41-49`) | judging the score only: a group of 57 mm cannot be read from a ratio |

**Proof — `mk-measures`** (the station flow: a trainee with the rifle replica, a round 10-ring at 25 m, two strings of 5 by the test aim at offsets whose extreme
spread is 57 mm and whose mean point is 30 mm right, 0 up) ⇒ `indicator(group).value` 57 ± 2 · `bias-x` +30 ± 2 · `bias-y` 0 ± 2 · `score` = the authored rings ·
the run also under cs-CZ · rails per measure on fixed record sets, 0 B per tick, the declared read under `HROT_READ_CHECK=1`.

### 18.1 AS BUILT *(`2026-12-02`, `0b5be3195`)*

| | as built | deviation / note |
|---|---|---|
| reader | `Hrot.AI.Behaviors/Brains/Objectives/MarksmanshipEvidence.cs` — `Collect(world, subject, since, lastN, face)` → oldest-first span of copied `Shot`s (per-thread buffers, ≤ `MaxShots` 256); `ExtremeSpreadMm` (all pairs) | ⚠ the span is the thread's scratch: valid until the next `Collect` on that thread |
| measures | `MarksmanshipMeasures.cs` — `TargetScore` · `Dispersion` (`unit: moa` by the HORIZONTAL range `Start` → the face's `SimTransform`) · `MissBias` · `ReactionTime`; no evidence ⇒ Score 0 | the reason string is rebuilt only when the number changes; the 0 B rail covers the reader + spread, not the whole measure tick |
| declared read | `AimedShot` a stable brain read (`BrainReads.cs`) | — |
| macro / area / plan | `macros/evaluation/marksmanship/Default` (no `face` ⇒ any face) · area `marksmanship` · test plan `training/plans/mk-test.json` (step MK-1, in `dev-trainee-1`) | the test plan is a fixture; CH-3 owns the real plan |
| grammar | `trainee(<key>).lastAttempt.indicator(<id>).value` / `.state` (`TrainingCue`, `TrainingPath.Forms`; `DESIGN_Scenario_Regression.md`) | — |
| proof | `mk-measures` (`basic-desert` at (80,100); written by `scripts/gen-marksmanship-scenarios.py`; LIVE, no golden, `closeDebrief` at 37 s — the attempt is saved on the close): group 57.0 · bias-x +30.0 · bias-y 0.0 · score 99 (the 59 mm round cuts ring 9 by the bullet's edge) — PASS, also under cs-CZ · rails `ScenarioRulesTests.Marksmanship.cs` 6/6 under the parallel checks, red-proved | ⚠ the shot row cannot name `by` (unit names only — ui grammar gap, as `tr-device-magazine`) |

### 18.2 AS BUILT — CH-3a, M-1 / M-2 *(`2026-12-02`, `a84d98bc0`; part of CE-4804)*

| | as built | note |
|---|---|---|
| scenarios | `scenarios/training/marksmanship/mk-grouping-25` (M-1: 3 strings of 5 at a round 10-ring, 25 m) · `…/mk-kd-100` (M-2: 10 rounds, 100 m) — T-11's training folder; each a real plan step (MK-1, MK-2 in `training/plans/mk-test.json`, MK-0 = `mk-measures`), saved through `closeDebrief`; written by `scripts/gen-marksmanship-scenarios.py` | the plan is still the TEST plan; CH-3b writes the marksmanship plan |
| evaluation | per-step macros `macros/evaluation/marksmanship-m1`, `-m2`; M-1's group / bias over all 15 rounds (the debrief shows each string's own group) | — |
| new measure | **`RoundsFired`** — the number of his `AimedShot` records (hit or miss) since the run start; the `rounds` indicator, and a `Trigger` on it ends the step 1.5 s after the last round | ⭐ `Count` of shots cannot serve a trainee: the shooter of a fire intent is his CARRIED weapon (§22), not his man ⇒ the records are the one source (T-77) |
| proof | M-1: rounds 15 · group 55..59 · bias-x −22..−18 · bias-y 8..12; M-2: rounds 10 · score **87** (rings 10 10 10 9 9 9 8 8 7 7, each ≥ 10 mm off a boundary) · group 291..297 — PASS plain, `cs-CZ`, and under the parallel checks | — |
| ⚠ found | a 100 m round aimed at the centre strikes ~2.5 mm high (the test aim compensates, z 0.9975) · ⛔ a shot cue's `faceX`/`faceY` holds the START line's place on the face until the strike overwrites it ⇒ a `never faceY > v` row sees both — judge the indicator, not the shot row | — |

## 19. CH-2 — LANES and COURSES as macros run as EPISODES, built on what exists *(backend, `2026-12-02`, CE-4803; T-87, T-89, T-101, T-113, T-115, T-116; build-state: BUILT — §19.1)*

**INVENTORY** *(at `backend@50355d37d`; grep + reads)*: ⭐ the episode machinery is BUILT — `StartEpisode {course macro, at: "@Site"}` and its two-step stop
(data-and-rules §42; `scenarios/tests/tr-episode-course`), the expander copies `EpisodeTag` to every child (CE-4740, `MacroExpansionSystem.cs:146-148`), the tag
carries `SiteNetworkId`, `members: "site"` evaluates the trainees whose `TraineeOf.Site` is the episode's site, and the flow runs one ATTEMPT per episode on a site
with no reload (§43; `TraineeOf {TraineeKey, CheckIn, Site, RunId}`); course macros with an episode `training` block exist (`macros/test/tr-episode-*-course`,
`"scope": "episode"`) · the definition / progress split's precedent is `ActiveMissionPlan` (a managed sealed record) + `MissionPlanQueue` (unmanaged)
(`DomainMissionPlan.cs:63`) · `TargetMechanism` (§17) already holds 8 exposures and counts `Rise` from its `Origin` (B-4 as built) · ⛔ nothing writes a
`TargetMechanism` from a schedule · ⛔ `AimedShotSystem`'s miss search and CH-1's evidence know nothing of episodes.

```mermaid
classDiagram
  direction LR
  class CourseMacro { <<macros/courses/name>> anchor = the firing point · targets (2023-2027, TargetMechanism) · a course controller · the site MemberEvaluation (scope episode) }
  class CourseDefinition { <<NEW managed sealed record, set once, recorded at keyframes>> Rows: target @Key · Start (s after the previous, or at t) · Up (s) · FallsWhenHit · Group · Shuffle · Seed }
  class CourseProgress { <<NEW unmanaged, recorded>> Origin · Order[64] · ActiveRow · RowState[64] · Done }
  class CourseSystem { <<NEW serial, CombatModule, before TargetMechanismSystem>> starts each row in order: writes the target's TargetMechanism (Origin = now, one exposure) · marks Done after the last }
  class TargetMechanism { <<§17>> one exposure written per row }
  class EpisodeTag { <<EXISTS>> EpisodeId · SiteNetworkId on every course child }
  class MarksmanshipEvidence { <<§18, + scope>> a measure WITH an EpisodeTag reads only records whose target carries the same EpisodeId }
  class AimedShotSystem { <<§16, + scope>> the miss's closest face: only faces whose EpisodeTag.SiteNetworkId = the man's TraineeOf.Site (any face when he has none) }
  CourseMacro *-- CourseDefinition
  CourseMacro *-- CourseProgress
  CourseSystem ..> CourseDefinition
  CourseSystem --> CourseProgress
  CourseSystem --> TargetMechanism
  MarksmanshipEvidence ..> EpisodeTag
  AimedShotSystem ..> EpisodeTag
```

*What the picture shows that prose hid:* the course adds ONE controller and ONE system; the lane, the episode's lifecycle, the tag on every target and measure,
the site's members and the attempt per episode are all the existing machinery. Isolation between lanes is two filters on the ONE tag every course child already has.

```mermaid
sequenceDiagram
  participant F as flow / scenario (episode start)
  participant X as MacroExpander
  participant C as CourseSystem (serial)
  participant T as TargetMechanismSystem
  participant E as site MemberEvaluation (episode)
  F->>X: StartEpisode {course, at: "@Lane1"}
  X->>X: targets, controller, evaluation — every one tagged EpisodeId + SiteNetworkId
  loop each row (shuffled by Seed)
    C->>T: target.TargetMechanism = one exposure from now (Origin = now)
    T->>T: up · down on a hit or at Up
  end
  C->>C: Done after the last row
  E->>E: the course's objectives close on Done (their "course over" step) → the member instance Ended → the flow records the attempt (§43)
```

| # | decision | rejected — one line |
|---|---|---|
| CH2-1 | **`CourseDefinition` (managed, immutable, authored in the course macro as the controller's component JSON) + `CourseProgress` (unmanaged)** on one controller entity of the course — T-101's split, the mission plan's precedent | the whole schedule unmanaged: rows with options do not fit a fixed block (T-101) |
| CH2-2 | **`CourseSystem` (serial, combat module, before `TargetMechanismSystem`)** writes ONE exposure into the row's target's `TargetMechanism` when the row starts (`Origin` = now — B-4's as-built rule) and advances on the target going down; the shuffle (groups) by the recorded `Seed`; `Done` after the last | the course writing all exposures at once: a target appearing twice and a "start after the previous falls" rule cannot be precomputed |
| CH2-3 | **the course ENDS through its own evaluation**: a "course over" step on `CourseProgress.Done` (a field condition) closes the course's root; the episode's member instance then Ends and the flow records the attempt (§42 / §43) — ⚠ the worker confirms which existing condition reads a component field (the precedent: `macros/test/tr-episode-ended-course`) | a new "end episode" verb: the evaluation already ends it |
| CH2-4 | **isolation = two filters on the existing tag** (T-115): a measure carrying an `EpisodeTag` reads only records whose TARGET carries the same `EpisodeId`; the miss's closest face is searched among faces whose `SiteNetworkId` is the shooter's `TraineeOf.Site` | an `EpisodeId` on `AimedShot`: the target already says which episode it belongs to |
| CH2-5 | courses live in **`macros/courses/`** (seeded like every macro): `mk-field-fire` (M-4), `mk-qualification` (M-6) now; the rest with CH-3 | — |

**Proof**: `mk-field-fire` (M-4) · `mk-qualification` (M-6) on one lane · **`mk-two-lanes`** (the same course on two sites as two episodes, two trainees; each
attempt's `score` counts only its own rounds — B's shots at A's faces score nothing in A) · **`mk-course-swap`** (course 1 stopped, course 2 started on the lane;
each attempt counts only its own shots) · `stepped-hash.py --verify mk-qualification --threads 1,4,8` (R-4309) · rails: `CourseSystem` (order, shuffle by seed,
"after the previous falls", Done), the two filters, 0 B per tick.

### 19.1 AS BUILT *(`2026-12-02`, `3f252b2a7` · `24ff34a27` · `2c75a1ab6`)*

| | as built | deviation / note |
|---|---|---|
| components | `CourseDefinition` id **174** (managed sealed record: `Rows`, `Shuffle`, `Seed`; authored in the macro through the new `CourseDefinitionTranslator`, registered in `HrotScenarioSerializerFactory`) · `CourseProgress` id **175** (unmanaged, recorded, 64-slot arrays; `NextRise`) | ⚠ the auto-serializer cannot read a managed component ⇒ the translator. The controller needs a TKB type (0 is refused at spawn): 8803 |
| `CourseSystem` | serial, PostSimulation, before `TargetMechanismSystem`; one exposure per row (`Origin` = now), advances on the target down, groups shuffled by a xorshift32 on the recorded `Seed`; `Done` after the last; 0 B steady | logs once per course built and per skipped row |
| CH2-3 course end | ⭐ **DEVIATED**: the course macro's trigger "Course over" on `CourseProgress.Done` runs the new verb **`CloseInstance`** (`ScenarioVerbs`; issues the BUILT `RuleRequest.Close`, origin Rule, to the trigger itself — data-and-rules §42 "the course-authored end-me verb"). ⭐ Closing a COURSE instance (tagged, not a member) also closes the episode's MEMBER instances — they are not nested in it (CE-4776); closing ONE member closes only that member | the design said "the evaluation ends it" — true, but no `do` verb reached `RuleRequest.Close` and a course close missed the members. ⭐ One shared lookup: `TraineeEvaluation.IsMemberInstance` / `EpisodeMembers` / `CloseEpisodeMembers`, now used by the stop (`CgfEpisodeLoadHandler.CloseThenRemove`), `EpisodeRemovalSystem`, `FindCourseInstance` — the handler's private copy deleted |
| CH2-4 isolation | (a) `MarksmanshipEvidence.Collect(…, measure)`: a measure with an `EpisodeTag` reads only records whose target has the same `EpisodeId` · (b) `AimedShotSystem.ClosestFace`: faces whose `SiteNetworkId` = the shooter's `TraineeOf.Site` | proved: both filters off ⇒ `mk-two-lanes` red on all three B rows |
| declared reads | `EpisodeTag`, `CourseProgress` stable brain reads (`BrainReads`) | `CourseProgress` was found by `HROT_READ_CHECK=1` once the trigger read it (exit 134) |
| measure | **`Hits`** — on-face hits from the records (beside `RoundsFired`) | M-4's per-range hit ratio is the debrief's (the records carry the range) |
| courses | `macros/courses/mk-field-fire` (six full silhouettes 50–300 m, shuffled, seed 7, 8 s) · `mk-qualification` (8 exposures, 6 s, GO at 6 hits, root pass 0.75); evaluations `marksmanship-m4` / `-m6`; test plan `mk-courses` | kind `training` for now — M-6 as `rehearsal` is CH-3b's |
| fixtures | a second rifle replica `R-V03` (desk-02's rack) + desk-02's spawn `@Start2` | one replica serves one trainee |
| proof | `mk-field-fire` (6 rounds, 4 hits, each silhouette exposed once) · `mk-qualification` (8 / 7, GO) · `mk-two-lanes` (A 8 / 7 GO; B 8 / 5 NO-GO — his stray round at A's face counts in neither) · `mk-course-swap` (course 2: 8 rounds, not 11) — each `episode(c).phase == Ended`; PASS plain and under the parallel checks | ⛔ R-4309 1/4/8 on `mk-qualification` NOT equal — pre-existing for live episodes (`tr-episode-late-join` at 4,4), filed CE-3516 |
| ⚠ authoring traps | a macro is authored heading 0 = north (lane entities at identity are heading 90) · the placement solver pushes two silhouettes at one spot apart · `basic-desert` has a wall at x 380–440, y 100–160 · aim at chest (z 1.10) | — |


## 20. CH-3b — the M-3…M-6 scenarios and the MARKSMANSHIP PLAN *(backend, `2026-12-02`, CE-4804; §2.3; build-state: BUILT — as built §20.1)*

**INVENTORY** *(at `backend@931bc58ff`; reads + grep)*: the plan shape is `training/plans/nav-basic.json` (parts = levels, `unlock: levelHeld`, a rehearsal step
unlocked by `proficiency {skillsOf, atLeast: ready}` or `released`) · a course step is `run: {episode: "courses/<name>", host: "<scenario>"}` (`mk-courses.json`,
CH-2) · a plain step is `run: {scenario}` (`mk-test.json`, CH-3a) · rehearsals live in `scenarios/rehearsal/<area>/` (`nav-n2`, `nav-n4`) · the dev trainees list
their plans in `training/trainees/dev-trainee-*.json` (`nav-basic`) and `ContentSeed` copies `training/plans/**` · the retraining gate's proof shape is
`tr-nav-retraining-gate` / `tr-nav-nogo-cooldown` / `tr-nav-level-unlock` (injected history, then the flow) · the measures `Dispersion` (with `face`),
`RoundsFired`, `Hits`, `TargetScore`, `MissBias`, `ReactionTime` (§18, §19) · ⚠ the carrier has a STANCE the device reads (`RifleBehavior.cs:191`); whether a
scripted station can set it on cue is NOT measured — the M-5 build measures it first.

```mermaid
classDiagram
  direction LR
  class MkBasicPlan { <<plan mk-basic>> area marksmanship }
  class Level1 { <<part p1 always open>> M-1 mk-grouping-25 training · M-2 mk-kd-100 training after M-1 · M-3 mk-basic-check rehearsal }
  class Level2 { <<part p2 levelHeld 1>> M-4 mk-field-fire course · M-5 mk-positions course · M-6 mk-qualification rehearsal course }
  class TrainingScenario { <<scenarios training marksmanship>> }
  class RehearsalScenario { <<scenarios rehearsal marksmanship>> a GO and a NO-GO run }
  class CourseMacro { <<macros courses>> the CH-2 machinery }
  MkBasicPlan *-- Level1
  MkBasicPlan *-- Level2
  Level1 ..> TrainingScenario : M-1 M-2
  Level1 ..> RehearsalScenario : M-3
  Level2 ..> CourseMacro : M-4 M-5 M-6 as episodes
```

*What the picture shows that prose hid:* nothing new is built — the plan is DATA over machinery that exists (the nav plan's unlocks, CH-2's course episodes,
CH-1's measures); the only open mechanism is M-5's stance cue.

```mermaid
sequenceDiagram
  participant T as trainee (station flow)
  participant S as training service
  T->>S: M-1 GO
  S-->>T: M-2 offered (unlocked)
  T->>S: M-3 GO (rehearsal)
  S-->>T: level 1 held ⇒ level 2 (M-4…M-6) open
  T->>S: M-3 NO-GO (second trainee)
  S-->>T: M-3 refused: cool-down, then the owed training runs (tr-nav-retraining-gate's rule)
```

| # | decision | rejected — one line |
|---|---|---|
| CH3-1 | **the plan `mk-basic`** in `training/plans/`, two parts (levels 1–2) as `nav-basic`; M-2 unlocks on M-1's GO (`proficiency {skillsOf M-1}` or a `completed`-style rule the schema has — measure which says "after a GO"); listed in the dev trainees' plans; `mk-test` / `mk-courses` stay as test plans | a separate plan per level: the nav precedent is one plan with parts |
| CH3-2 | **M-3 `mk-basic-check`** (rehearsal, 25 m): the two strings at TWO faces, one string each, so each string's group is `Dispersion {face}` (required, `target` = the authored size); GO = both within; a GO run and a NO-GO run | one face with "the first N": no measure takes the first N, and two faces is how a range does it |
| CH3-3 | **M-5 `mk-positions`** (training course, 50–150 m): three blocks (prone, kneeling, standing), each block's faces its own group, a cue `Message` at each block's start; hits per block = `Hits {face…}` per block. ⭐ The STANCE is set on cue IF the scripted station can set it (measure first); if not, the blocks still run, the stance is noted as not set, and per-position `Steadiness` waits — reported, not invented | per-position measures from a new stance record: no such record exists; a measure over the records' faces needs none |
| CH3-4 | **M-6 `mk-qualification`** becomes a REHEARSAL (kind `rehearsal`, host in `scenarios/rehearsal/marksmanship/`); a GO run and a NO-GO run; CH-2's `scenarios/training/marksmanship/mk-qualification` moves there (its references follow) | keeping it training: §2.3 says R |
| CH3-5 | **`tr-mk-plan`** through the station flow, the nav plan tests' shape: M-1 GO ⇒ M-2 offered · M-3 GO ⇒ level 2 open · M-3 NO-GO ⇒ refused until the cool-down and the owed training runs (as `tr-nav-retraining-gate`) | — |

**Proof**: `mk-basic-check` GO + NO-GO · `mk-positions` · `mk-qualification` GO + NO-GO · `mk-grouping-25`, `mk-kd-100`, `mk-field-fire` still pass · `tr-mk-plan` ·
every `tr-nav-*` and `tr-episode-*` still pass · plain and under the parallel checks.

### 20.1 CH-3b as built *(backend `c87467ad9`, `2026-12-02`; built by the Sonnet worker, reviewed)*

| decision | as built | deviation and why |
|---|---|---|
| CH3-1 the plan | `training/plans/mk-basic.json`: p1 (always) M-1, M-2, M-3 · p2 (`levelHeld` marksmanship 1) M-4, M-5, M-6 as episodes; listed for dev-trainee-1/2/3 | M-2 unlocks by `stepPassed: M-1` (`UnlockEvaluator.cs:21`, `ctx.Passed`) — M-1 is a scored step that reaches GO, so "passed" means its GO; M-3 / M-6 by `anyOf [proficiency of M-2 / M-5 ready, released]` (nav's N-2 form) |
| CH3-2 M-3 | `rehearsal/marksmanship/mk-basic-check`, 25 m, faces A and B, one string of 5 each, `Dispersion {face}` per string (target 40 mm); evaluation macro `macros/evaluation/marksmanship-m3` | ① scored measures under root `passScore` 0.95, not `required` (a measure never reaches Achieved, so `required` blocks the verdict) · ② the host faces enter the macro as params `^faceA` / `^faceB` (a macro's `@Key` resolves only in its own scenario) · ③ the GO run injects an instructor release at 0.2 s (the plan locks the rehearsal until M-2 is ready) · ④ the NO-GO twin `mk-basic-check-nogo` is step `MK-3` of the `mk-test` fixture (a rehearsal host records an attempt only as a plan step) |
| CH3-3 M-5 | `courses/mk-positions` + host `training/marksmanship/mk-positions`: prone 150 m, kneeling 100 m, standing 50 m, a cue `Message` at each block's start, `Hits {face}` per block | ⭐ **stance, measured:** the scripted station sets the carrier's stance with a `set` row on `StanceIntent {TargetStance, Version}`; `StanceStatus.CurrentStance` follows within ~0.5 s. `StanceId` has Standing / Crouched / Prone only ⇒ kneeling = Crouched. No new mechanism. ⛔ per-position Steadiness left out (no stance record feeds it) · `Hits` takes one face ⇒ one silhouette per block · the run injects a plan copy with an M-3 GO so level 2 is open |
| CH3-4 M-6 | kind `rehearsal`; host moved to `scenarios/rehearsal/marksmanship/mk-qualification` (plans and generator follow; `mk-two-lanes`, `mk-course-swap` still pass); NO-GO twin `mk-qualification-nogo` (4 hits of 8) | — |
| ⭐ CH3-4 M-6 CORRECTION *(backend, `2026-12-03`, found by E-3)* | **SUPERSEDED: the row above authored M-6 (the course macro, both rehearsal hosts) at `level` 1** — a mistake: the step table (§2.3, line 126) gives M-6 level 2, R. `Levels.Held` grants a level only from a counted rehearsal GO's OWN `Level`, so an M-6 GO held level 1 and level 2 could never be held through the plan. E-3 found it: `p3` (M-7, `levelHeld` 2) stayed locked after an M-6 GO in the history. Now `courses/mk-qualification`, `mk-qualification` and `mk-qualification-nogo` are `level` 2 (generator `level=2`); `tr-mk-plan-unlock`'s level-1 rows still hold (M-3 GO ⇒ level 1) | `mk-engage-patrol` |
| CH3-5 | `tests/tr-mk-plan-unlock` (M-1 GO ⇒ M-2 open; M-2 locked with no GO; the station briefs M-2; M-3 GO ⇒ level 1, M-4 / M-5 open) · `tr-mk-plan-retraining` (M-3 NO-GO 25 h ago: refused `rehearsalGated` with 1 run owed, accepted after it) · `tr-mk-plan-nogo-cooldown` (2 h ago: "rehearsal opens in 22 h · 2 more training runs") | ⚠ authoring trap: a cue name ending in "-N" (`choose M-2`) breaks the checks parser ⇒ prose names |

⚠ **Seeding:** `ContentSeed` does not overwrite an existing `data/shared/training/trainees/` (gitignored) — a dev machine that has one copies the three trainee files by hand (CE-4797).
⚠ **R-4309 (1 / 4 / 8 threads):** not claimed for the live-episode scenarios — CE-3516 (pre-existing, §19.1).


## 21. P-6 — the STANCE on each shot, and STEADINESS per position *(backend, `2026-12-02`, CE-4813; M-5; build-state: BUILT — §21.1)*

**INVENTORY** *(at `backend@12981af21`; grep + reads)*: `AimedShot.Steadiness` exists (float, mil) — `AimedShotSystem.cs:71` copies the rifle device's
`WeaponDeviceAim.ShotSteadiness` (`RifleBehavior.cs:164`, the aim spread over the last second) · the debrief already shows it (`MarksmanshipDebrief.cs:95, :158`) ·
NO measure reads it (`MarksmanshipMeasures.cs`: TargetScore, Dispersion, MissBias, ReactionTime, RoundsFired, Hits) · the man's logical stance:
`StanceStatus.CurrentStance` (`StanceComponents.cs:58`; Standing / Crouched / Prone) · M-5 sets each block's stance with a `StanceIntent` row (§20.1).

```mermaid
classDiagram
  direction LR
  class AimedShot { <<existing, unmanaged, recorded>> … Steadiness · + Stance : byte (StanceId, appended) }
  class AimedShotSystem { <<existing>> opens the record: + Stance = the Man's StanceStatus.CurrentStance }
  class MarksmanshipEvidence { <<existing — the ONE reader>> Collect(world, subject, since, lastN, face) + stance filter }
  class SteadinessBehavior { <<NEW measure>> mean Steadiness of the subject's closed shots · optional face, stance · lower is better }
  AimedShotSystem --> AimedShot
  SteadinessBehavior ..> MarksmanshipEvidence
  MarksmanshipEvidence ..> AimedShot
```

```mermaid
sequenceDiagram
  participant M as the trainee's man
  participant A as AimedShotSystem
  participant R as AimedShot
  participant S as SteadinessBehavior (evaluation)
  M->>A: a round leaves his weapon
  A->>R: open the record · Steadiness = the device's ShotSteadiness · Stance = his CurrentStance
  S->>R: Collect(subject, face, stance) — closed shots only
  S-->>S: value = mean Steadiness (mil) · state vs the target (lower is better)
```

| # | decision | rejected — one line |
|---|---|---|
| P6-1 | ⭐ **`AimedShot.Stance` (byte, appended)** — the man's `StanceStatus.CurrentStance` when the record opens; a shot with no man ⇒ Standing (0) | reading the stance at debrief time: the man has moved on |
| P6-2 | ⭐ **`SteadinessBehavior`** beside the others, through `MarksmanshipEvidence.Collect` (one reader) — mean `Steadiness` over the subject's CLOSED shots, filtered by `face` and `stance` (`prone` / `crouched` / `standing`); lower is better | a stance filter only in the macro: each block's face already separates them, but a course with one face per range needs the stance |
| P6-3 | `mk-positions` gains a scripted sway per block (`control.sway`, CE-4801) — larger standing than prone — and rows: each block's shots carry that block's stance; `Steadiness {stance: prone}` < `Steadiness {stance: standing}` | — |

**Proof:** `mk-positions` (the rows above, plain + the parallel checks + cs-CZ) · rails: the record's stance (both ways), the measure (face / stance filters, an
empty set ⇒ no value), 0 B per steady frame.

### 21.1 AS BUILT *(backend, `2026-12-02`, CE-4813)* — build-state: BUILT

⭐ **Measured first (the question asked):** the debrief's per-shot steadiness DOES have a value in a scripted run — `WeaponDeviceAim.ShotSteadiness` is filled by the rifle device the scripted trainee holds. In `mk-positions`, with the scripted sway of `control.sway {hz 1.5}` per block, the Steadiness measure read **prone ≈ 0.4–0.7 mil (sway 0.3) · kneeling ≈ 1.5–2 (sway 1.0) · standing ≈ 3–4 (sway 2.5)** (bisected by threshold rows on the three indicators) — nonzero and ordered by position.

| piece | as built | deviation / note |
|---|---|---|
| P6-1 | `AimedShot.Stance` (byte, **appended at the end of the struct**, after `Trace`: every older field keeps its offset); `AimedShotSystem.OnFire` writes the man's `StanceStatus.CurrentStance` (0 Standing · 1 Crouched · 2 Prone) when the record opens; no man / no component ⇒ 0. The shot row of `/combat/shots` gains `stance` and `steadiness` | ⚠ `StanceStatus` lives in the namespace `Hrot.MuscleCharacter.Animation.Components` (its file is under `Fdp.Toolkits/Tkb/Domain`). ⚠ `CurrentStance` is the ACTUAL stance: a round fired mid-transition reads the old one (the spread model, `HitModel`, uses the brain's LOGICAL stance); the course takes the stance 1.7 s before each block, so the scenario never shoots mid-transition |
| P6-2 | `SteadinessBehavior` + `SteadinessParamsJsonDto` + `BehaviorNames.Steadiness` in `MarksmanshipMeasures.cs`: the mean `Steadiness` of the subject's men's CLOSED records, `face` and `stance` (`standing` / `crouched` · `kneeling` / `prone`) filters through `MarksmanshipEvidence.Collect(…, stance)` (the one reader; `Shot` gains `Steadiness`, `Stance`, `Open`); lower is better, default target 2 mil; no closed shot ⇒ Value 0, Score 0 | **no new `BrainReads` entry**: the measure reads only `AimedShot`, declared by CH-1 (the new byte is in the same record) |
| P6-3 | `mk-positions` (generator `scripts/gen-marksmanship-scenarios.py`, macro `macros/evaluation/marksmanship-m5` + its `data/shared/` copy, CE-4797): a `control.sway` row per block (0.3 / 1.0 / 2.5 mil), three Steadiness measures + indicators `steadiness-prone / -kneeling / -standing` (never scored), rows: each block's two shots carry the block's stance (`shot` cue `where {stance}`; ⚠ `n` counts the rounds whose row MATCHES the `where`, so `n` 1 and 2 are the block's) and steadiness bands prone [0.2, 1.0) · kneeling [1.0, 2.5) · standing [2.5, 6.0) | "prone < standing" is the bands above: a `training` cue compares a value with a constant, not two values — the bands do not overlap, so the order holds by construction |

*Rails:* `AimedShotSystemTests.TheRecord_CarriesTheMansStance_AtTheShot` (prone / crouched / none; kept after he stands up) · `ScenarioRulesTests.P6_Steadiness_IsTheMeanOfTheClosedShots_FilteredByStance` (stance filter, open / other man's / earlier ignored, empty ⇒ no value, decimal point under cs-CZ) — each red-proved by a compiling mutation. Gates: `mk-positions` plain · parallel checks · and the other marksmanship scenarios (see the report). ⚠ cs-CZ: the cloud VM has no `cs_CZ` locale installed, so the scenario run under `LC_ALL=cs_CZ.UTF-8` ran in the invariant culture; the unit rail sets `CurrentCulture = cs-CZ` itself.

## 22. E-1 — the `AimedShot` for a FIGURE *(backend, `2026-12-03`, CE-4809 E-1; T-99; ui's NOTE `NOTE_Ui_To_Backend_Engagement_Record_Needs.md` ①–⑤ folded in; build-state: BUILT)*

> ⛔ **PARTLY SUPERSEDED by §24 (`2026-12-03`, the coordinator's steer):** EF-3 `MarkSeq` is replaced by the mark COPIED onto the record (§24 EO-1); the debrief reads nothing live of the man.

**INVENTORY** *(at `backend@f5f44d189`; grep + reads)*: `AimedShotSystem` (PostSimulation, `AimedShotSystem.cs:23`) opens a record when a round's start line passes within
`MissConeDegrees` of a `ScoringTarget` face of the shooter's SITE (`ClosestFace`, `:110-128`, the `EpisodeTag.SiteNetworkId` filter `:117`) and closes it on the round's
`DetonationNotification` (`Target` = the struck entity, `:136-160`) or at `TraceSeconds` (a miss) · the trace is re-sampled against the face's plane each tick
(`TargetScoring.PlaneOf`, `:171`) · a hit on a MAN is `HitMarks` (`Physics/BodyParts/BodyPartComponents.cs:70-110`: ring of 24, running `NextSeq`, `TryGet(seq, …)`),
written by `HitResolutionSystem` (`:195-198`) BEFORE PostSimulation · no-shoot today has two spellings (`CivilianFearSystem.cs:282` `CivilianState ∥
Armament.IsCivilianClass`, `Armament.cs:201` `IsCivilianClass` alone) · `AimedShot` fields: `AimedShot.cs:48-76` (P-6's `Stance` appended last).

```mermaid
classDiagram
  direction LR
  class AimedShot { <<existing, unmanaged, recorded>> Target = the FACE or the MAN · FaceX/FaceY (faces only) · Zone/Score · + MarkSeq : ushort (0xFFFF none) · + Range : float m — both APPENDED }
  class AimedShotSystem { <<existing>> OnFire: ClosestFace OR ClosestFigure, the smaller angle wins · OnStrike: a man struck ⇒ MarkSeq, Zone/Score by his part · trace on the FIGURE plane }
  class FigurePlane { <<NEW static>> Of(world, man, shooterStart) ⇒ centre = his torso centre, normal toward the shooter, right = up × normal }
  class FigureScoring { <<NEW unmanaged, scenario-authored singleton>> Head · Torso · Limb points (default 5 · 4 · 2) }
  class Engagement { <<NEW static — ONE reader>> Figures(world, site) = the men of the course run · IsNoShoot(world, man) — the ONE predicate }
  class HitMarks { <<existing>> NextSeq · TryGet(seq) }
  AimedShotSystem ..> FigurePlane
  AimedShotSystem ..> FigureScoring
  AimedShotSystem ..> Engagement : Figures
  AimedShotSystem ..> HitMarks : MarkSeq
```

```mermaid
sequenceDiagram
  participant W as weapon (fire)
  participant H as HitResolutionSystem (Simulation)
  participant A as AimedShotSystem (PostSimulation)
  participant R as AimedShot record
  W->>A: WeaponFireNotification (origin, velocity)
  A->>A: ClosestFace and ClosestFigure (Engagement.Figures of his site, not himself) — the smaller angle within MissConeDegrees
  A->>R: open: Target = the man · Range = |Start → his torso centre| · trace on FigurePlane (re-computed each tick: he moves)
  H->>H: the round strikes the man ⇒ HitMarks.Add (part, point, face)
  A->>R: DetonationNotification.Target == the man ⇒ Hit · MarkSeq = his HitMarks.NextSeq − 1 · Zone = head / torso / limb · Score = FigureScoring
  A->>R: no strike on him within TraceSeconds ⇒ Miss (Target stays the man the line passed closest to)
```

*What the pictures show that prose hid:* a figure is just a second kind of target in the SAME system — open by the closest line, close by the strike — so the
trace, the stance, the steadiness and the site isolation the faces have come for free; the only new reads are the figure's plane and the mark the strike wrote.

| # | decision | rejected — one line |
|---|---|---|
| EF-1 | ⭐⭐ **one system, two target kinds**: `ClosestFigure` beside `ClosestFace`; the smaller angle wins | a second system for figures: two copies of the open / trace / close path (ruling 9) |
| EF-2 | ⭐⭐ **the figure's plane** through his torso centre facing the shooter's `Start`, re-computed each tick (T-99 — an APPROXIMATION, labelled so) | his body's real surface: needs the pose — the review's job (T-98) |
| EF-3 | ⭐⭐ **`MarkSeq`** (ui ①) = `HitMarks.NextSeq − 1` read on the strike tick — ⚠ two rounds striking the same man in ONE tick: each takes the mark whose part matches its detonation point, else the newest; FaceX/FaceY stay empty for a figure | a round id on `HitMarks`: changes a recorded combat component for one reader |
| EF-4 | ⭐ **`Range`** (ui ②, appended) = `Start` → his torso centre at the shot | derived later: he has moved |
| EF-5 | ⭐ **`Zone` = part class** (0 head · 1 torso · 2 limb; −1 a miss) and **`Score` from `FigureScoring`** (scenario-authored; default 5 / 4 / 2) | a scoring face on a man: he is not paper |
| EF-6 | ⭐⭐ **`Engagement.Figures(world, site)`** (ui ③) — the men of the course run (persons with `EpisodeTag.SiteNetworkId == site`; site 0 = every person but the shooter) — the ONE read the debrief, E-2's indicators and `ClosestFigure` use | each reader its own scan |
| EF-7 | ⭐⭐ **`Engagement.IsNoShoot(world, man)`** (ui ⑤) = `CivilianState ∥ Armament.IsCivilianClass` — ONE predicate for E-2's no-shoot indicator and the card; `CivilianFearSystem` routed to it | two spellings: the card could be red where the verdict is not |
| EF-8 | ui ④ (first exposure) is **E-2's** — the indicator computes it per man and ui reads the indicator (one source); E-1 leaves `Exposure` / `ReactionTime` unset for a figure | — |

**Proof:** `mk-engage-record` — a scripted trainee fires at a standing enemy: a head hit, a torso hit, a miss ⇒ three records naming him; the hits' `MarkSeq` resolve to
the head and the torso part; the miss's `Target` is him; `Range` within 0.1 m of the authored distance · rails: `ClosestFigure` (site filter, the shooter excluded),

**AS BUILT** *(backend, `2026-12-03`, CE-4809 E-1 — built as drawn; deviations named)*: `Engagement`, `FigureScoring` and `FigurePlane` live in `Fdp.Toolkits/Combat/Engagement.cs`; `AimedShot` gained `MarkSeq` (ushort, `NoMark` = 0xFFFF) and `Range` (float), APPENDED after `Stance` (no size or golden rail pins the layout —
`mk-face-zones`, `mk-popup`, `mk-shot-record`, `mk-sway` goldens read *same*). `AimedShotSystem.OnFire` runs `ClosestFace` and `ClosestFigure` and the larger cosine (smaller angle) wins, a tie to the face; the trace is re-planed each tick (`PlaneFor`: the face's plane, or `FigurePlane.Of` for a man — it follows him);
`OnStrike` hands a strike on a man to `OnFigureStrike`. `FigureScoring` has component id **106** (`GlobalComponentIds`; the catalogue test lists it free, its only other user is the engine fixture `DynCompGamma` in `Fdp.ModuleHost.Tests`, which registers no production component); it is authored on any entity, read at a strike,
default 5 · 4 · 2. `CivilianFearSystem.IsAfraidKind` now asks `Engagement.IsNoShoot` (the other two `IsCivilianClass` readers — `Armament.IsCombatant`, `BatonChargeBehavior` — answer different questions and stay). The shot row (`GET /combat/shots`, the scenarios' `shot` cue) carries, for a figure record: `zone` (`head` · `torso` · `limb`), `score`,
`markSeq`, `markPart` (`HitMarks.TryGet` resolved), `figureRange`, and for a miss `closest` = the man; `faceX` / `faceY` null.
Deviations: ① **`figureRange`, not `range`** — the row already has `range` (muzzle → aim at launch, CE-10002). ② **The part comes from the strike itself** (`DetonationNotification.BodyPart`), not only from the mark: `MarkSeq` is the newest `HitMarks` entry of THAT part not already taken by another record this tick (two rounds on one man in one tick — rail), else the newest. ③ **A "figure" is a live pedestrian**
(`VehicleParams.Class == Pedestrian`, the one person test `PhysicsColliderReaders.IsPerson`, health > 0, never a `ScoringTarget`); a strike on a man uses `IsMan` (no health test: the round that kills him arrives before he is judged dead). ④ **A strike with no open record on a man of the shooter's site makes a record at the strike** (a leg shot from the hip falls outside the 3° cone of the torso centre; its `Range` is from the
weapon's position). ⑤ `Engagement.Figures(world, site, except, into)` takes the buffer (the caller's one reusable `List`). ⑥ `mk-engage-record` is in `scenarios/tests/` (the shape of `mk-shot-record`: an Observer, a rifle device, an M4A1), not `training/marksmanship/` — it has no training header and no station flow.
⑦ **Range is NOT the authored 25 m**: it is the round's start → his torso centre = the eye (z 1.7) + `MuzzleOffsetMeters` (1.0 m along the aim; the M4A1 mount states no barrel offset) → the pose's torso box 1.18 m up ⇒ **24.006 m**; the scenario asserts the two hits within 0.1 m of that (23.9–24.1). ✅ **`CE-3520` RESOLVED `2026-12-05` — the product was right.** 📐 Measured (a temporary probe in `OnFire`, per round: origin, his torso centre, his transform, pose): rounds 1-2 start at `(-449, -80, 1.70)` and his centre is `(-425, -80, 1.18)` ⇒ **24.006 / 24.005 m**; at round 3 (`t = 6.55 s`) he stands at `(-425.169, -80.053)`, turned 17.4° (yaw 270° → 252.6°), centre `(-425.148, -80.046, 1.18)`, and the record's Range is **23.859 m** = `|(-449.001, -79.960, 1.681) → centre|` exactly. The cause is NOT the record: his *idle life* (`Restlessness`, CE-2368 — a still man with no order shifts a 0.5-2 m step `StillSeconds = 6 s` after he settled) walked him 0.17 m toward the shooter by the third round (a per-tick log shows the turn at `t = 6.22` and the walk from there). `Range` is read AT the shot from where his torso centre is on that tick (EF-4), which is the design. ⇒ Fixed in the SCENARIO, not the code: the man now carries `Behavior: PersonHold` (an ordered hold — `RestlessHolds`), so the derivation (24.006 m, 23.9-24.1) holds for **all three rounds**, and the checks name the premise (a `never` row: his X never moves past -425.05). `Range` following a man who DOES move is proved by the unit rail `TheRange_IsReadAtTheShot_AManWhoSteppedNearerBetweenTwoRoundsGivesTheSecondHisNewDistance` (`AimedShotSystemTests`; red-proved: a Range fixed at his first position ⇒ red).
🔴 Exposure / reaction time stay unset for a figure (EF-8: E-2's indicator).
⭐ *(backend `2026-12-26`, CE-13207 / CE-3883)*: the scenario now fires the MISS FIRST — a man hit in the head and torso collapses, and a round aimed beside a man lying down passes 3.53° from his torso centre, outside the 3° cone (measured); the design's proof is a miss beside a STANDING enemy. Proof as built: `mk-engage-record` passes (head → zone head, 5, `markPart` Head · torso → torso, 4, Torso · the miss names him, no zone / score / mark · no face x / y), plain and under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, with every `mk-*` and `tr-mk-*` (26 of 26 both ways, goldens unchanged); rails in `AimedShotSystemTests`
(ClosestFigure opens a record naming him, with `Range`; a miss keeps him; a strike → zone class, score, `MarkSeq` resolving to the part; the authored `FigureScoring`; two strikes one tick; the site / shooter / face / dead filters; `IsNoShoot`; `FigurePlane`; a strike with no record; 0 B on a quiet tick with figures standing).

`FigurePlane`, `MarkSeq` (two strikes one tick), `IsNoShoot`, 0 B per steady frame · every `mk-*` / `tr-mk-*` unchanged.

## 23. E-2 the ENGAGEMENT INDICATORS and E-3 the scenario FAMILY *(backend, `2026-12-03`, CE-4809 E-2 / E-3; T-96, T-100; ui ④ folded in; build-state: BUILT — E-2 and E-3 as built below)*

> ⛔ **PARTLY SUPERSEDED by §24:** `FigureExposure` / `FigureExposureSystem` are replaced by the `EngagementFigure` row and its writer (EO-3, EO-4); the measures read rows + records only (EO-7).

**INVENTORY** *(at `backend@69cc2951f`; grep + reads)*: the measures are behaviours over `MarksmanshipEvidence.Collect` (`Brains/Objectives/MarksmanshipMeasures.cs`; CH-1, P-6) · sight now:
`SightNow.Sees(view, self, target)` — the AI's own rule (a Visual track this frame); a unit with NO sight model answers TRUE (`Perception/ThreatDanger.cs:340-358`) ·
"down" = no longer a fighter: `Injury.IsIncapacitated` / dead (`Combat/Injury.cs:56-63`) · the figure set and the no-shoot predicate are E-1's `Engagement.Figures` /
`IsNoShoot` (§22 EF-6, EF-7) · a scenario names its debrief in its training block (`TrainingBlocks.cs:36`); the controller registry picks by that kind
(`DebriefTypes.cs:65`) · course macros run as episodes on a lane (§19, CH-2).

```mermaid
classDiagram
  direction LR
  class FigureExposure { <<NEW unmanaged, recorded, on the FIGURE>> FirstSeenAt : SimInstant (none = never) }
  class FigureExposureSystem { <<NEW, serial, PostSimulation>> each figure of a lane not yet seen: SightNow.Sees(the lane's trainee man, figure) ⇒ stamp FirstSeenAt }
  class EngagementMeasures { <<NEW measures, beside CH-1's>> HitsPerEnemy · FirstRoundHitRatio · TimeToFirstHit · RoundsPerDown · TorsoHeadShare · NoShootHits · ExposureTime }
  class Engagement { <<E-1 — the ONE reader>> Figures(world, site) · IsNoShoot(world, man) }
  class MarksmanshipEvidence { <<existing>> Collect(... target man) }
  FigureExposureSystem --> FigureExposure
  FigureExposureSystem ..> Engagement
  EngagementMeasures ..> Engagement
  EngagementMeasures ..> MarksmanshipEvidence
  EngagementMeasures ..> FigureExposure
```

```mermaid
sequenceDiagram
  participant FX as FigureExposureSystem (each tick)
  participant F as figure (enemy / civilian)
  participant R as AimedShot records (E-1)
  participant M as engagement measures (evaluation)
  FX->>F: first tick the lane's trainee SEES him ⇒ FigureExposure.FirstSeenAt
  R-->>M: closed shots naming each figure (Target, Outcome, Zone, FiredAt)
  M->>M: per enemy: hits · first round a hit? · first hit − FirstSeenAt · rounds fired until down · head / torso share
  M->>M: civilians (IsNoShoot): hits — required 0 ⇒ else NO-GO naming him
```

| # | decision | rejected — one line |
|---|---|---|
| EE-1 | ⭐⭐ **exposure = the AI's own sight rule** (`SightNow.Sees` from the lane's trainee man), stamped ONCE on the figure (`FigureExposure`, unmanaged, recorded); no sight model ⇒ seen from his first tick — said in the indicator's label | the figure's spawn time: an enemy behind a wall is not exposed |
| EE-2 | ⭐⭐ **ui ④ reads `FigureExposure`** — the card's "exposed at" and `TimeToFirstHit` are ONE value | the card computing its own |
| EE-3 | ⭐ **the seven indicators are measures** over E-1's records + `Engagement.Figures`, per course run (the episode's site): HitsPerEnemy (mean), FirstRoundHitRatio, TimeToFirstHit (mean over enemies hit), RoundsPerDown, TorsoHeadShare, NoShootHits (`required`, target 0), ExposureTime (mean, first seen → down or the run's end) | per-enemy values as separate measures: the card reads the records itself |
| EE-4 | ⭐ **"down" = no longer a fighter** (`Injury`: incapacitated or dead) | a new down flag |
| ES-1 | ⭐⭐ **E-3 the family**: the training block's `debrief: "engagement"` (the existing field); an engagement COURSE MACRO (`courses/mk-engage-patrol`) whose figures use EXISTING behaviours (advance, take cover — ⛔ no new AI), run as an episode on a lane; a level-3 part in `mk-basic` (unlock `levelHeld` marksmanship 2) | a new scenario kind: the field and the registry exist |

**Proof:** `mk-engage-patrol` (three enemies advancing + one civilian; scripted shots ⇒ every indicator as authored; civilian hits 0 ⇒ GO) · `mk-engage-civilian-hit` (one
civilian hit ⇒ NO-GO naming him) · both through the station flow · `tr-mk-plan-unlock` and every `mk-*` unchanged · rails: `FigureExposureSystem` (sight on / off, stamped
once, 0 B steady), each measure (an empty set ⇒ no value), under the parallel checks.

**AS BUILT — E-2 (backend, `2026-12-03`, `f8610eca6`).** Built as drawn; deviations and facts the diagram does not carry:
- ⛔ **SUPERSEDED by §24 (the row replaces it; id 105 RETIRED):** `FigureExposure { SimInstant FirstSeenAt }` was **component id 105** (`GlobalComponentIds`, next to `FigureScoring` 106), `DataPolicy.NoScenario`, **presence = seen** (no "none" value). `FigureExposureSystem` is serial, `PostSimulation`, registered in `CombatModule` right after `AimedShotSystem`; it skips while a replay is active, skips figures already stamped or carrying `TraineeOf`, and allocates 0 B in a quiet tick (rail). `BrainReads` declares `FigureExposure` as an unmanaged parallel read (`CivilianState` / `TraineeOf` are presence-only reads, not declared).
- `Engagement.Figures(..., includeDown)` now runs on a thread-static cached query; with `includeDown` it lists every man (`IsMan`), so an enemy is still counted after he fell.
- The seven measures are behaviours in `Brains/Objectives/EngagementMeasures.cs` (`HitsPerEnemy`, `FirstRoundHitRatio`, `TimeToFirstHit`, `RoundsPerDown`, `TorsoHeadShare`, `NoShootHits`, `ExposureTime`; DTOs in `ObjectiveParamsJsonDtos.cs`), all over ONE pass, `EngagementEvidence.Compute`. Defaults: 1 hit · 0.5 · 3 s (lower) · 3 rounds (lower) · 0.7 · 0 (lower, value 0 is a pass) · 8 s (lower). An empty set gives Value 0 and Score 0 with a "no … yet" reason (never a pass), except `NoShootHits`. `NoShootHits`' reason names the first civilian hit by his `EntityInfo.Name`.
- Definitions fixed by the build: enemy = a lane figure that is not no-shoot, not the subject's man, not of his side; only DECIDED records count; down = `!Injury.IsInTheFight`, its time = `Health.StateSince`; `TimeToFirstHit` uses the record's `FiredAt` (not the hit's flight); `ExposureTime` runs first seen → down, or the evaluation's now for a man still up.
- Rails: `FigureExposureSystemTests` (3, `Fdp.Toolkits.Tests`) and `ScenarioRulesTests.Engagement.cs` (`E2_*`, 8, `Hrot.SimHost.Tests`; sight on / off, empty set, parallel checks). Red-proof (compiling): `r.Zone is 0 or 1` → `r.Zone is 0` turns the share rail red (1/3 vs 2/3).

**AS BUILT — E-3 (backend, `2026-12-03`, CE-4809).** Content only (no engine change); generator `scripts/gen-marksmanship-scenarios.py` (`engage_*`).
- `macros/courses/mk-engage-patrol` (level 3, episode scope): three unarmed hostile men (TKB 2017, 100 HP) appear 60 m ahead at lateral 0 / 6 m / -6 m and ADVANCE at 3 m/s with the existing `MoveToLocation` mission (a person takes a `MissionPlan`; an entity-level `Behavior` on a man is refused as a Sop assignment), stopping at 30 / 40 / 50 m (`arrivalRadius` 0.05); a civilian (TKB 1101, `Idle`, 35 m ahead, 12 m right) is the no-shoot figure. The course has NO end of its own (a `ScenarioTime` trigger is absolute, not relative to the instance): the instructor, or the host's `episode.stop`, ends it. Evaluation `macros/evaluation/marksmanship-engage`: the seven indicators, hits per enemy and no-shoot hits scored, no-shoot hits `required`, root pass 0.5.
- Plan `mk-basic` part `p3` "Level 3" (`levelHeld` marksmanship 2) step M-7; `training/areas.json` gains level 3 "Engagement" for `marksmanship`. The hosts `scenarios/training/marksmanship/mk-engage-patrol` and `mk-engage-civilian-hit` set `debrief: "engagement"`: ⚠ **no controller is registered for that kind** (ui's D-1 `EngagementDebriefController` owns it); recording is NOT blocked by it (the same run with `debrief` null behaved identically).
- ⚠ **Found by E-3 and fixed (CE-3521):** M-6 was authored level 1 — see §20.1 CH3-4 M-6 CORRECTION. ⚠ **Why the first runs recorded no attempt:** the hosts had no `history` row, so the trainee held no level, `p3` was locked and M-7 was never offered (a locked step is correctly never started or refused); the history is `mk-basic` + a GO on M-3 and M-6.
- **Aims** are `control.aim {at: <unit>, offsetMm}` (the unit's live position + 1.0 m, so no arrival precision is needed): torso +180 mm, head +600 mm, thigh [-110, -320] mm (the `CivilianStanding` boxes of `PersonBody`: torso 1.18 m, head 1.60 m, ThighR centre 0.68 m at body-frame y -0.11; the men face -x, so that is the shooter's left), a miss [1200, 180] mm. ⚠ **MEASURED: any aim at a man AFTER a round passed beside him missed** (a head twice, then a torso; the same head aim as a first round hit; standing / prone sway was not the cause — a prone run read the same). So each man gets ONE kind of round: Enemy 2 a head hit, Enemy 1 a thigh hit, Enemy 3 only the near miss (he stays up). A round at a man who is down leaves no record (the record covers men still in the fight).
- ⚠ **Observed `FigureExposure.FirstSeenAt`** (EE-1; all three men were stamped): Enemy 1 in [8.2, 8.3) s, Enemy 2 in [22.0, 22.2) s, Enemy 3 in [28.0, 28.2) s — i.e. the first tick the scripted aim LOOKED at each (22.0 / 28.0 s), not the course start. Reason (read in `VisualPerception.cs:70-75`; the rest inferred from the values): with the rifle aimed the sensor uses the scope's narrow field of view and longer range, so a man off the line of sight is not a Visual track until the aim turns to him; Enemy 1 is straight ahead. So `TimeToFirstHit` and `ExposureTime` are SHORTER than a course-start derivation; the rows therefore bound them (above 0, at most the course-start derivation + 3 sim ticks of 1/64 s) and bound each hit man's `FirstSeenAt` (at or after 8.2 s, before the round that hit him) instead of fitting a value.
- Rails: `mk-engage-patrol` (hits per enemy 2/3, first-round 2/3, rounds per down 1.0, head and torso 1/2, `no-shoot hits` 0, GO) and `mk-engage-civilian-hit` (one round into the civilian: `no-shoot hits` 1, NO-GO — ⚠ the NAMING of him is not assertable through the grammar: the attempt record stores no verdict reason; the reason text is proven by `E2_NoShootHits`, the debrief owns showing it). `tr-mk-plan-unlock` gains "M-7 locked at level 1 held". Run plain and with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; the 26 `mk-*` / `tr-mk-*` scenarios all pass in parallel.

## 24. The engagement records OUTLIVE the course *(backend, `2026-12-03`, CE-4809; the coordinator's [STEER](../../blueprints/batches/STEER_Coordinator_To_Backend_And_Ui_Engagement_Records_Outlive_The_Course.md) S-1 / S-2 / S-3 + ui's [gizmo NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_Gizmo_Reads_For_A_Figure.md) `PlaneOrigin`; build-state: BUILT — as built at the end of this section)*

**Why:** a course STOP closes, then REMOVES its tagged entities (data-and-rules EP-21 / EP-22, `EpisodeRemovalSystem.cs:74-83`), and the debrief opens after it. ⇒ §22 EF-3 `MarkSeq` (a pointer into the dead man's `HitMarks` ring), §23 `FigureExposure` (a component ON the figure) and every live read of the man (`Engagement.Figures`, `IsNoShoot`, `Injury`, his name) are gone when the card is drawn. ⭐ `AimedShot` records survive: untagged entities of their own (`AimedShotSystem.cs:80`, `:189`, `:217`).

**INVENTORY** *(grep at `backend@9f8fea444`)*: `MarkSeq` — readers: `AimedShotSystem` (write) and `AimedShotSystemTests` only (ui confirms it builds nothing on it) · `FigureExposure` — writer `FigureExposureSystem` (`CombatModule.cs:49`), reader `EngagementMeasures.cs:105-107`, registry `HrotSharedComponentRegistry.cs:296`, rails `ScenarioRulesTests.Engagement.cs` · the trace is projected each tick onto the plane re-computed for THAT tick (`AimedShotSystem.cs:280-291`) · a killed man stays an entity with `Injury` until the course removes him (E-2's `RoundsPerDown` reads it at the close and passes).

```mermaid
classDiagram
  direction LR
  class AimedShot { <<existing, recorded — APPENDED>> HitPart : byte · HitX HitY HitZ : short (HitMarks.Quantise, the part's unit box) · HitFace : byte · PlaneOrigin : Vector3 ⛔ MarkSeq REMOVED }
  class EngagementFigure { <<NEW unmanaged, recorded, its OWN entity, untagged>> Figure : Entity · Name : FixedString32 · Site : int · NoShoot : byte · FirstSeenAt : SimInstant (none = never) · DownAt : SimInstant (none = up) }
  class EngagementFigureSystem { <<REPLACES FigureExposureSystem — serial, PostSimulation>> per trainee lane: a row for each figure met · FirstSeenAt by SightNow.Sees · DownAt when he stops being a fighter }
  class EngagementMeasures { <<existing — re-pointed>> rows + AimedShot records only }
  class FigureExposure { <<⛔ RETIRED — its value moves to the row>> }
  EngagementFigureSystem --> EngagementFigure : creates once, stamps
  EngagementFigureSystem ..> Engagement : Figures · IsNoShoot (while he lives)
  EngagementMeasures ..> EngagementFigure
  EngagementMeasures ..> AimedShot : counts by Target
  AimedShotSystem --> AimedShot : copies the mark on the strike tick
```

*The picture shows what prose hid: after the stop, only the two record kinds on the right of each arrow still exist — and every reader reads only them.*

```mermaid
sequenceDiagram
  participant EF as EngagementFigureSystem (each tick)
  participant AS as AimedShotSystem
  participant R as EngagementFigure rows
  participant ER as EpisodeRemovalSystem
  participant M as EngagementMeasures / ui card
  EF->>R: first tick a figure of the lane is met ⇒ row (name, NoShoot, site)
  EF->>R: first tick the trainee SEES him ⇒ FirstSeenAt
  AS->>AS: strike ⇒ HitMarks entry ⇒ COPIED onto the AimedShot (part, point, face) + PlaneOrigin
  EF->>R: first tick he is no longer a fighter ⇒ DownAt
  Note over ER: STOP ⇒ close ⇒ Ended ⇒ figures destroyed
  M->>R: rows + AimedShot records (the man is gone) ⇒ indicators / cards
```

| # | decision | rejected — one line |
|---|---|---|
| EO-1 | ⭐⭐ **S-1 as steered:** the strike COPIES its `HitMarks` entry (picked by EF-3's same-tick rule) onto the record — `HitPart`, `HitX/Y/Z`, `HitFace`, appended. ⛔ `MarkSeq` and `NoMark` are REMOVED (born the same day, no reader outside the rail) | keeping `MarkSeq` beside the copy: two sources for one mark |
| EO-2 | ⭐ **`PlaneOrigin`** (ui's ask) = the figure plane's centre (his torso centre) on the tick the record CLOSES; each trace point was projected on its own tick's plane ⇒ the gizmo draws the trace on the closing tick's plane, the stated approximation (T-99) | recording one origin per trace point: 15 × 12 B per record for a sub-decimetre drift |
| EO-3 | ⭐⭐ **S-2, deviated: the row is written LIVE, not at the close.** Created the first tick the lane's census (`Engagement.Figures`) meets the figure — name, `NoShoot` (EF-7's ONE predicate, while he lives), site — then stamped. ⭐ It exists before any close, so it cannot race the removal two pre-passes later (EP-22) and needs no close hook | written by the close: an ordering between `ClosePhaseIndex`, the evaluation and `EpisodeRemovalSystem` that every host must keep |
| EO-4 | ⭐⭐ **the row REPLACES `FigureExposure`** — `FirstSeenAt` moves onto it (E-2's rule unchanged); `FigureExposureSystem` becomes `EngagementFigureSystem`, the ONE writer of both. `FigureExposure`'s id is retired, never reused | the component on the figure: it dies with him |
| EO-5 | ⭐ **`DownAt`** = the first tick the figure is alive and `!Injury.IsInTheFight` (E-2 EE-4's "down"); a figure that is GONE with no `DownAt` was removed, not downed | `Down` as a flag: `ExposureTime` needs the time |
| EO-6 | ⭐⭐ **S-2's `Hits` / `Rounds` are NOT stored** — derived from the `AimedShot` records (`Target` == the row's `Figure`; an `Entity` value keeps its generation, so a dead id cannot alias) | a count on the row: a second source beside the records the card also draws |
| EO-7 | ⭐ **S-3: `EngagementMeasures` reads only rows + records** — the indicators and ui's card cannot disagree | live reads of the man |

**Proof:** rails — a strike on a figure copies part / point / face equal to his `HitMarks` entry, and `PlaneOrigin` is his torso centre on that tick; a row is created once per figure with name + `NoShoot`, stamped seen / down once, and SURVIVES the figure's destroy; each measure computed from rows + records after the figures are destroyed; 0 B steady tick; parallel checks. Scenarios — `mk-engage-record` gains a STOP: after the removal, every hit's `HitPart` as authored and the row of the man with his name; `mk-engage-patrol` reads its rows after the removal (four rows, `NoShoot` on Civilian Novak only, `FirstSeenAt` in E-3's bounds, `DownAt` on the men who fell).

**AS BUILT — §24 (backend, `2026-12-03`, CE-4809).** Built as drawn (EO-1 … EO-7); what the diagrams do not carry:
- **EO-1 / EO-2** — `AimedShot` gains `HitPart` (`PersonPart`, **`NoPart` = 0xFF** for a miss / a face / no mark), `HitX/Y/Z` (`HitMarks.Quantise`), `HitFace` and `PlaneOrigin` (his torso centre, written every tick the record is open, so the last write is the closing tick's; zero for a face); `MarkSeq` / `NoMark` are gone. `AimedShotSystem.CopyMark` is EF-3's same-tick pick, unchanged, copying instead of pointing. `/combat/shots` rows carry `hitPart` / `hitX/Y/Z` / `markPart` (the old `markSeq` is gone).
- **EO-3 … EO-5** — `EngagementFigure` is **component id 104** (a free id whose only other user is an engine fixture); the id of `FigureExposure` is kept as the named constant `RetiredFigureExposure = 105` in `GlobalComponentIds` (⛔ never reuse it). `EngagementFigureSystem` (serial, PostSimulation, in `CombatModule`) is the one writer: a row is created the first tick the lane's census meets a figure and, when he is already seen, stamped on that tick; `Name` is his `EntityInfo.Name` (32 bytes). ⚠ **No row is made for a trainee's own man or for a man of his own SIDE** (they are no one's target; this is how the indicators keep E-2's "not his own side" rule without a live read). ⚠ **`DownAt` is the TIME OF THE CHANGE** (`Health.StateSince`, else the tick it is seen), not the tick it is noticed: E-2's rule, ≤ 1 frame different from "the first tick he is not a fighter".
- **EO-5 "down" settled by measuring** (`mk-engage-patrol`): down = `!Injury.IsInTheFight` = incapacitated or DEAD (EE-4), unchanged. It is **not** false from birth. A **head round downed Enemy 2** (100 HP); a **thigh round did NOT down Enemy 1** (an unarmed man with no `InjuryThresholds` is only down at Health ≤ 0; the leg is wounded, not out), so his row has no `DownAt` and `down` false. ⚠ **Measured lag, press to `DownAt`: 0.19 to 0.25 s** (press 23.05 s, `DownAt` in [23.24, 23.3) s) — no stated delay: the damage lands over the round's flight and the combat chain, and `HealthStateSinceSystem` stamps the state the frame it is SEEN to change (`HealthStateSinceSystem.cs`, ≤ 1 frame late). So the scenario bounds `downAt` by construction (at or after the press, before the close), never by a fitted slack. ⚠ E-3's earlier derivation that both hit men fell was wrong (its loose exposure bounds hid it): corrected.
- **EO-6 / EO-7** — `EngagementEvidence.Compute` reads only the rows and the records (hits and rounds by `Target` == the row's `Figure`); the first no-shoot hit's NAME comes from his row, so the verdict still names him after he is gone.
- **Scenario grammar (the one extension):** a row is NOT a unit (no `EntityInfo` + `NetworkIdentity`, so the `field` cue cannot name it) — a new state cue **`figure`** (`who` = the figure's name, `path` ∈ name · site · noShoot · seen · down · seenAt · downAt · alive · figure · count) reads `CombatReport.FigureRows`, the `figures` array of the `/combat/shots` reply (`IVerifyWorld.Figures()`, a default member); documented in `DESIGN_Scenario_Regression.md`.
- ⚠ **A premise that failed — `mk-engage-record` cannot carry the stop + row proof:** it is a plain scenario with an Observer and no trainee (`TraineeOf`), so no lane exists and no row is ever made; it also has no episode to stop. Its mark rows are re-pointed to `hitPart` (the copy). The after-removal proof is in `mk-engage-patrol` (an episode): after `c1 halt` the three men are gone (`alive` false) and **four rows** remain (the three men + Civilian Novak), `noShoot` is 1 on Novak only, each hit man's `seenAt` is at or after the course start and before his round, Enemy 2's `downAt` is set and Enemy 1 / Enemy 3 are not down, and the shot rows keep the hit parts (Head, ThighR) the aims named.
- Rails: `EngagementFigureSystemTests` (5: one row per figure with name / site / `NoShoot`, none for the trainee / another lane / the dead / his own side; the row survives `DestroyEntity` of the figure and is not made again; `DownAt` once; sight on / off; 0 B steady), `AimedShotSystemTests` (the copy equals his `HitMarks` entry, `PlaneOrigin` is his torso centre, two same-tick strikes copy their own part), `ScenarioRulesTests.E2_TheMeasures_GiveTheSameValues_AfterTheFiguresAreDestroyed`. 🔴 Red-proof (compiles): the `_known` once-per-figure guard dropped ⇒ two rails red, restored ⇒ green.

## 25. The marksmanship records and the pop-up state on the BRAIN node *(⛔ PLACEMENT SUPERSEDED `2026-12-04` by §26 — records, rows and the course are now MADE on the brain; the wire shapes below stay where §26 D-6 keeps them; backend, `2026-12-03`; `unreal-ig`'s [HANDOFF](../../blueprints/batches/HANDOFF_UiIntegration_To_Backend_Marksmanship_On_The_Brain.md): CE-3519, CE-11088; ui's [run-scope NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_Engagement_Rows_Need_A_Run_Scope.md); build-state: BUILT — as built at the end of this section; the cluster gate is a finding there)*

🔒 User (gateway R-165): *"It needs to work on the brain node And in the editor … only the muscle would be on different node if we use CGF and SimHost cluster."* · (R-164) *"Holes as state."*

**INVENTORY** *(grep at `backend@39282f7dd`)*: on a CGF + SimHost cluster the Muscle composes `CombatModule` (`SimHostCoreLogicPack.cs:118` via `MuscleRoleInputs.cs:68`) — `AimedShotSystem`, `EngagementFigureSystem`, `CourseSystem`, `TargetMechanismSystem` (`CombatModule.cs:48-51`) — and the sensors (`EqsModule.ForTerrainHost`, `SimHostCapabilities.cs:79`), so `SightNow` has its tracks there. The brain runs the objectives (`MarksmanshipEvidence`, `EngagementMeasures`) and the gateway. ⭐ Precedents: per-entity component replication `EntityHitMarksEgressTranslator` (`EntityBodyPartTranslators.cs:89-104`, `dtHitMarks`, its ownership group `HrotOwnershipGroups.cs:156`); a keyed STATE topic that a late joiner still receives: `[DdsQos(Reliable, TransientLocal, KeepLast 1, AutodisposeUnregisteredInstances = false)]` (`BrainIntentMessages.cs:17`, `MapDescriptors.cs:25`). ⛔ Event topics (`CycloneNativeEventTranslator`, `FireInteractionEventTranslator`) are transient — a late or restarted brain loses them; rejected for "holes as state".

```mermaid
graph TD
  subgraph Muscle["SimHost (Muscle) — CombatModule, PostSimulation, every frame"]
    AS[AimedShotSystem] --> R1[(AimedShot records)]
    EF[EngagementFigureSystem] --> R2[(EngagementFigure rows)]
    TM[TargetMechanismSystem] --> C1[(TargetMechanism on the target)]
    E1[AimedShotRecordEgress]:::new -.reads closed.-> R1
    E2[EngagementFigureRowEgress]:::new -.reads changed.-> R2
    E3[TargetMechanismEgress dtTargetMechanism]:::new -.reads changed.-> C1
  end
  subgraph Brain["CGF / editor (Brain) — ingress, serial, before the brains"]
    I1[AimedShotRecordIngress]:::new --> B1[(local COPY records)]
    I2[EngagementFigureRowIngress]:::new --> B2[(local COPY rows)]
    I3[TargetMechanismIngress]:::new --> B3[(TargetMechanism on the brain's target)]
    B1 --> M[MarksmanshipEvidence · EngagementMeasures · gateway TargetHoles]
    B2 --> M
    B3 --> P[PhysicalPresence.IsLoweredPopUp · gateway TargetState]
  end
  E1 == "keyed state, TransientLocal" ==> I1
  E2 == "keyed state, TransientLocal" ==> I2
  E3 == "per-entity descriptor" ==> I3
  classDef new fill:#fde68a,stroke:#b45309
```

*What the picture shows that prose hid: on a split cluster nothing the brain's evaluation reads is made on the brain — every arrow into M crosses the wire; on the editor (all-in-one) the same systems write the brain's world directly and the ingress must not make a second copy.*

```mermaid
classDiagram
  direction LR
  class AimedShotRecordWire { <<NEW DDS, keyed, TransientLocal KeepLast 1>> key: OriginNode + RecordSeq · the CLOSED record's fields · Target / Man / Shooter / Device as network ids (0 = none) · Trace · the §24 copied mark + PlaneOrigin · Episode }
  class EngagementFigureRowWire { <<NEW DDS, keyed, TransientLocal KeepLast 1>> key: OriginNode + RowSeq · Figure (network id) · Name · Site · NoShoot · FirstSeenAt · DownAt · Episode }
  class EngagementFigure { <<existing — APPENDED>> Episode : EpisodeId (the run scope) }
  class AimedShot { <<existing — APPENDED>> OriginNode · RecordSeq (0 = made here) }
  class TargetMechanism { <<existing component 12>> replicated: Up · UpSince · Exposure · DownReason · Origin ; schedule stays scenario data }
  AimedShotRecordWire ..> AimedShot : ingress makes / updates the COPY by key
  EngagementFigureRowWire ..> EngagementFigure : ingress makes / updates the COPY by key
```

| # | decision | rejected — one line |
|---|---|---|
| BR-1 | ⭐⭐ **records and rows travel as KEYED STATE** (key = origin node + a per-node sequence), TransientLocal KeepLast 1, AutodisposeUnregisteredInstances off — a late or restarted brain gets every closed record ("holes as state", R-164) | an event topic: lost by a late joiner · making each record a network ENTITY: an entity lifecycle per round |
| BR-2 | ⭐⭐ **a record is sent ONCE, when it CLOSES** (CE-3519's lean); a row is sent on CHANGE (created, seen, down) | the open record per tick: the trace is a window that is complete only at the close |
| BR-3 | ⭐⭐ **the brain's copy is a COPY** — the ingress writes it, never a second `AimedShotSystem` / `EngagementFigureSystem` (R-157 / ruling 9); idempotent by key; serial (an ingress pre-pass, never inside a parallel phase) | — |
| BR-4 | ⭐ **references travel as network ids** and resolve on the brain; ⚠ **premise to measure first: is the scoring FACE (`AimedShot.Target`) a network entity?** If not, the wire carries the target's network id + the face's index on it | — |
| BR-5 | ⭐ **one node, no copy**: an ingress ignores samples whose `OriginNode` is its own — the editor and `--mode all` keep today's path unchanged | a second record beside the original |
| BR-6 ⛔ SUPERSEDED by BR-6′ below | ⭐⭐ **`TargetMechanism` replicates as a per-entity descriptor** (`dtTargetMechanism`), the `HitMarks` precedent: its CHANGING fields, from the owner of a new ownership-group entry for the Muscle; the authored schedule stays scenario data | a keyed topic: it IS per-entity state |
| BR-7 | ⭐⭐ **the run scope (ui's note):** `EngagementFigure` gains `Episode` (the figure's `EpisodeTag` episode, stamped at creation); `EngagementMeasures` takes only rows of its own measure's episode; the record keeps its episode for the same filter. ⛔ A time filter is not enough (an enemy never seen in this run is still one of its enemies) | — |
| BR-8 | ⚠ **replay**: the copies are recorded like any entity; an ingress does nothing while a replay is shown (the replay restores the copies) | — |

**Proof:** rails — a closed record round-trips the wire unchanged (every field, the trace, the references resolved); a row is created / updated by key, idempotent on a repeated sample, ignored from its own node; `TargetMechanism` replicated within a frame; `EngagementMeasures` ignores a previous episode's rows on the same site; 0 B steady (egress scans only closed / changed); parallel checks. Cluster (R-4277, row 8): `scripts/tr-cgf-self-training.py`-style two-process runs (CGF + SimHost) of `mk-grouping-25` and `mk-popup`: the brain holds the same closed records as the all-in-one run (count, `Target`, `Outcome`, `FaceX`/`FaceY`, `Zone`, `Score`, `Man`, `FiredAt`) and the same indicators; the brain's `TargetMechanism` / `IsLoweredPopUp` follow SimHost's at every exposure; `mk-engage-patrol` on the cluster: the same four rows. Editor regressions: every `mk-*` / `tr-mk-*`.

**AS BUILT — §25 (backend, `2026-12-03`, CE-3519, CE-11088; slices `e015dcd31` BR-7 · `230901715` BR-6 · `f97079a53` BR-1..BR-5).** Built as drawn; what the diagrams do not carry:

| | as built |
|---|---|
| BR-7 | `EngagementFigure.Episode` and `AimedShot.Episode`, stamped from the figure's `EpisodeTag`; `EngagementMeasures` / `MarksmanshipEvidence` filter rows AND records by it (a record keeps its run after the course removes the figures) · ⭐ **CE-4822 (`2026-12-04`): the FILTER is what BR-7 meant** — the record's own run, stamped when it is made (`AimedShotSystem.Maintain`), so it survives the target's removal; the two CH-2 rails (`CH2_AMeasureInAnEpisode_ReadsOnlyTheRecordsAtThatEpisodesFaces`, `CH2_TheTaggedEvidenceReader_AllocatesNothing_InASteadyTick`) built records with no `Episode`, so their fixture (`ShotRecordOf`) now stamps it from the face's `EpisodeTag` as production does |
| BR-6 (as first built, ⛔ INCOMPLETE — see BR-6′) | `dtTargetMechanism` = 250, `EntityTargetMechanism` (Up, DownReason, Armed, Exposure, UpSince, Origin); owned by the Muscle (`HrotOwnershipGroups`, `NedOwnershipGroupBinding`); the ingress keeps the authored schedule and applies only the changing fields |
| BR-1..BR-5 | two keyed state topics, `AimedShotRecordWire` = 251 (keys OriginNode, RecordSeq) and `EngagementFigureRowWire` = 252 (keys OriginNode, RowSeq), BrainIntent QoS; `Hrot.Network.NED/MarksmanshipWire.cs`, `Replication/Map/MarksmanshipTranslators.cs`. Egress: a record once when it closes (never a copy, never an open one), a row when seen / down / figure id changes; ingress: ignores its own node and replay, ALWAYS builds the copy by key — an unresolved reference stays `Entity.Null`, the origin ids (`ShooterNet`/`ManNet`/`DeviceNet`/`TargetNet`, `FigureNet`) are stored on the copy and the measures match by them (rail `E2_ACopyWhoseFigureIsGone_StillCountsByTheOriginNetworkId`, `ARepeatedSample_…_AnUnresolvedTargetIsStillBuilt_WithItsOriginIds`) |
| ⭐ BR-4 measured | **the scoring face IS the entity**: `ScoringTarget` is a tag on the prop (`ScoringTargetTkbTranslator`, `TkbTranslatorSet.cs:109`), so `AimedShot.Target` is a network entity and `TargetNet` alone carries it — no face index on the wire |
| ⭐ CE-6514 — ONE target match (`2026-12-10`, ui) | `Fdp.Toolkit.Combat.EngagementFigure.Names(target, targetNet, figure, figureNet)`: a record is AT a figure when its `Target` is the figure's entity, or — on a copy whose figure does not resolve — its `TargetNet` is the row's `FigureNet`. The measures (`EngagementEvidence.OfFigure`), the engagement card (`EngagementDebrief.FromWorld`) and the fire-control card (`FireControlDebrief`) all call it; a card carries `Net`. Rail `EngagementDebriefFromWorldTests.CE6514_*` (red-proved) |
| steady state | 0 B in two back-to-back 1000-tick windows after warm-up (rails in `MarksmanshipReplicationTests`, `EngagementFigureSystemTests`); two allocations found and fixed on the way (a row sample built every tick; a closure captured at method entry) |
| goldens | composition goldens recaptured twice: slice 2 with every moved row attributed to an intended commit, slice 3 purely additive — the four new 251/252 translator rows on cgf / player / server-fused / simhost / traffic plus the count integers |
| ⭐ BR-6′ — the CORRECTION (`1a4af144a`) | ⛔ **found by the first two-process run:** the authored schedule is scenario data loaded on the brain, and no translator carried it, so SimHost's Popup had NO `TargetMechanism` — it scored every round and the brain's copy never moved. The slice-2 rails missed it because they built both worlds WITH the component. ⭐ Fix: `dtTargetSchedule` = 253, published by the CREATOR (the brain; the `dtEntityInfo` creator-group shape), carries `Kind`, `FallsWhenHit`, `Count`, `Rise[8]`, `Hold[8]`; the muscle's ingress ADDS `TargetMechanism` once (`Up` 0), waits for an entity not yet built, never overwrites a running one. 250 now also carries the schedule fields, so the brain sees course-written exposures. Rails build a REAL split (the muscle starts without the component) |
| ⭐ BR-7′ — the run on a split (`b903e8fc1`) | `EpisodeTag` is brain-only (the episode load adds it, removal reads it, no translator carries it — and must not, EP-21…23), so a muscle stamps an EMPTY `Episode`. Both ingresses take the brain's own `EpisodeTag` on the resolved target / figure at receive time when the wire value is empty; a non-empty one is kept. ⚠ Known limit: a late-joining brain whose target is already gone gets no `Episode` (a live evaluation never needs that copy; the gateway's holes do not filter by run). ⚠ `mk-grouping-25` (MK-1) is not an episode run at all — the stamp is for episode runs |
| ⭐ cluster gate (handoff row 8) | judged by the multi-process tier ([Scenario_Regression §11.6](../../DESIGN_Scenario_Regression.md), `scripts/cluster-verify-split.py`): **`mk-popup` 18/18** in every run (the pop-up rises 3.29 s / 10.29 s, falls on the hit, times out; the round at a down target passes; A holds B's closed record, `originNode` 1); **`mk-grouping-25` 9/9** in every run that did not lose the muscle to CE-5050 (15 records on B, 15 copies on A; rounds 15, group 57 mm, bias — the editor's bands). ⛔ `mk-engage-patrol` BLOCKED: courses cannot run on a split (**CE-3526**: `CourseDefinition` / `CourseProgress` are brain-authored and never replicated — the BR-6′ shape, its own item) |
| ⚠ found on the way | **CE-5050** the muscle's `QueryCandidateIndex.Build` crash, set off by the brain polling `/combat/shots` (reproducer in the row) · **CE-3524** the `--mode all` tier's pre-load throw (an empty muscle answer; done) · **CE-3527** MK-1's parent evaluation reads 0.00 of 0.60 beside a Go verdict — the same on the editor, not §25 · **CE-3523** six Network.NED reds predating §25 |


### 25.1 BR-9 — a COURSE on the split *(⛔ SUPERSEDED `2026-12-04` by §26 D-4 / D-5: the course runs on the BRAIN, 254 / 255 retired · was: backend, CE-3526; [HANDOFF](../../blueprints/batches/HANDOFF_Coordinator_To_Backend_Courses_On_The_Split.md) C-1)*

**INVENTORY** *(grep at `backend@a6b4b5570`; ⚠ the codebase graph was RE-INDEXING when this was written — grep only, re-checked before the build is called done)*: `CourseDefinition` (174, managed, immutable) and `CourseProgress` (175) are touched by `CourseDefinition.cs`, `CourseDefinitionTranslator.cs` (scenario load), `CourseSystem.cs` (the ONE runner, `CombatModule.cs:50` ⇒ the MUSCLE), `HrotSharedComponentRegistry.cs:300`, `BrainReads.cs:50`; authored on the course controller (a TacGraphic_Area 8803) in `macros/courses/*`; read on the BRAIN by the course's `Trigger` (`CourseProgress.Done` ⇒ CloseInstance) and the scenarios' `CourseProgress.Done` rows. ⛔ No translator, no descriptor, no ownership entry for either (grep `Hrot.Network.NED`: none). ⭐ The precedent is §25's own BR-6′: `dtTargetSchedule` 253 (authored, creator → muscle once) + `dtTargetMechanism` 250 (running, Muscle group → every node).

```mermaid
graph TD
  subgraph Brain["CGF (Brain) — loads the course macro"]
    CD[(CourseDefinition on the controller — authored)]
    CPb[(CourseProgress — the brain's COPY)]
    TR[Trigger 'Course over' · checks CourseProgress.Done]
    E1[CourseDefinitionEgress dtCourseDefinition 254]:::new -.creator, once.-> CD
    I2[CourseProgressIngress]:::new --> CPb
    CPb --> TR
  end
  subgraph Muscle["SimHost (Muscle) — CombatModule"]
    I1[CourseDefinitionIngress]:::new --> CDm[(CourseDefinition + an empty CourseProgress, added ONCE)]
    CS[CourseSystem — the ONE runner] --> CPm[(CourseProgress — owned here)]
    CS --> TM[(TargetMechanism on each row's target)]
    E2[CourseProgressEgress dtCourseProgress 255]:::new -.Muscle group, on change.-> CPm
    E3[TargetMechanismEgress dtTargetMechanism 250 — exists] -.-> TM
  end
  E1 == "keyed by the controller, Reliable + TransientLocal KeepLast 1 (a late / restarted SimHost still gets it)" ==> I1
  E2 == "keyed by the controller, on change" ==> I2
  classDef new fill:#fde68a,stroke:#b45309
```
*What the picture shows that prose hid: the course's OUTPUT to the targets already crosses (250 carries the exposures `CourseSystem` writes into each target's mechanism) — only the controller's own two components were missing, and they go opposite ways: the definition (authored, the creator's) down, the progress (running, the muscle's) up. On one node (editor, `--mode all` in one world) the ingresses see their own node's samples and do nothing, as BR-5.*

| # | decision | rejected — one line |
|---|---|---|
| BR-9a | ⭐⭐ **`dtCourseDefinition` = 254, the CREATOR's** (no ownership entry — the `dtTargetSchedule` / `dtEntityInfo` creator shape): rows as a sequence `{TargetNet, Start, Up, FallsWhenHit, Group}` (the row's `EntityLink` is a network id after the spawn's remap), `Shuffle`, `Seed`; published when the controller is first seen and again only if its (immutable) record is REPLACED; the muscle's ingress waits for the controller to be built, then ADDS `CourseDefinition` + an empty `CourseProgress` once and never overwrites a running one | a second `CourseSystem` on the brain: two runners (ruling 9, §25's rule for `AimedShot`) · the scenario's JSON on the muscle: the muscle loads no scenario |
| BR-9b | ⭐⭐ **`dtCourseProgress` = 255, the MUSCLE's** (`HrotOwnershipGroups` muscle bit for 175 + `NedOwnershipGroupBinding` mapping, as 250): every field, the 64-slot `Order` / `State` packed into 8 + 8 `ulong`s (0 B on the wire path — no list per sample); sent on change; the brain's ingress overwrites its copy unless it is the recorded owner. ⛔⛔ **PREMISE MEASURED FALSE `2026-12-04` (CE-3530):** the Muscle group is GRANTED only to a template that `HasKinematics` (`HrotOwnershipGroups.cs` — vehicle / flight / weapon-system descriptors); the controller is a `TacGraphic_Area` 8803 with none ⇒ no grant (the brain logged `DeferredTakeOwnership` for the targets only), the brain stays the owner of 175, the muscle's egress never sends and the brain's copy stays zero (`mk-field-fire` on the split: the muscle's Done = 1, the brain's 0, 7 of 21 rows red). The mapping above is right; the controller needs a type the Muscle group applies to — CE-3530. ⭐ **As built (user-approved `2026-12-04`):** the controller is TKB **`Course` 8870** (the training block 8870–8879), a positionless template carrying `CourseDto`, which `HrotOwnershipGroups.HasKinematics` accepts ⇒ the creator grants it to the Muscle at spawn with the targets; the three `macros/courses/*` controllers moved from 8803. ⚠ With two Muscles the controller and its targets could be granted to different nodes — not met on the split (one SimHost) | a list of slots: an allocation per sample |
| BR-9c | ⭐ **replay**: as BR-8 — the copies are recorded, the ingresses do nothing while a replay is shown | — |
| ⚠ premise | **the controller (8803, no position) EXISTS on the muscle** — ⛔ not yet measured; measured by `cluster-verify-split.py mk-field-fire --scan …` before the build is judged | if it does not: the definition would need its own spawn path — a design change, reported, not improvised |

**Proof:** rails (a real split: the muscle world starts WITHOUT the course components) — the definition round-trips (rows, targets as network ids, shuffle, seed) and is added once, never over a running progress; a sample before the controller exists waits; the progress round-trips every field and is ignored by its owner; 0 B steady on both egresses. Cluster (the handoff's gate): `cluster-verify-split.py` on `mk-field-fire`, `mk-positions`, `mk-qualification`, `mk-engage-patrol` — every row of each scenario's own `checks.json`, judged on the brain; the same scenarios unchanged in the editor.

## 26. TRAINING LOGIC LIVES ON THE BRAIN — the muscle reports what PHYSICALLY happened *(backend, `2026-12-04`; 🔒 user; CE-3533 · supersedes the §16 / §19 / §23 / §25 PLACEMENT; build-state: BUILT — S1…S3 + D-8, split gate passed `2026-12-04`)*

> 🔒 **User, verbatim (`2026-12-04`):** *"the training logic moves to CGF — for sure yes, it should have never leaked to muscle node · does not
> matter how big blast radius it has, it is plain wrong so it needs to be fixed"* · on a proposed fire-request field: *"SimHost is 'dumb' muscle, it
> just fires in given direction … why would we extend generic fire request? it could lead to extending it by any measured variable later."*

**INVENTORY** *(grep + `search_code` at `backend@8c810fca4`)*: `CombatModule` (`Hrot.SimHost/Modules/CombatModule.cs:34-57`) is composed by **`SimHostCoreLogicPack` only** (`SimHostCoreLogicPack.cs:118`; ⚠ its class comment *"present on all node roles"* is stale). Of its 15 systems, 12 are the round path / actuation (turret tasks, fire, raycast, hit resolution, countermeasures, guided rounds, ballistics, traces, laser spot, guided flight, `TargetMechanismSystem`). **Three are training logic:** `AimedShotSystem` (§16, §22, §24), `EngagementFigureSystem` (§23 EO-3…5), `CourseSystem` (§19). The editor composes `CgfLogicPack` AND `SimHostCoreLogicPack` in ONE world (`EditorNodeBootstrapper.cs:286`) ⇒ a system moved between them still runs exactly once there.

*What the picture shows that the prose hid: every split defect of `2026-12-04` (CE-3530, CE-3531, CE-3532, the course-over race) is an edge that only exists because a training system sits on the muscle — the brain's facts go down to it, its results come back up.*

```mermaid
graph TD
  subgraph Brain["CGF (Brain) — CgfLogicPack"]
    RB[RifleBehavior — steadiness, AimHistory]
    TO[(TraineeOf — DeployProcessorSystem)]
    H[(Health / Injury — applied here)]
    CS2[CourseSystem]:::moved
    EF2[EngagementFigureSystem]:::moved
    AS2[AimedShotSystem]:::moved
    M[MarksmanshipEvidence / measures]
    TR[Trigger 'Course over']
  end
  subgraph Muscle["SimHost (Muscle) — CombatModule"]
    FP[FireProcessing · Ballistics · HitResolution]
    TM[TargetMechanismSystem — rises / falls / times out]
  end
  CS2 -- "the target's PLAN: dtTargetSchedule 253 (on change)" --> TM
  TM -- "the target's STATE: dtTargetMechanism 250 (exists)" --> CS2
  FP -- "WeaponFire 81 (exists: round, origin, velocity, RequestId)" --> AS2
  FP -- "MunitionDetonation 82 (+ round, + body part)" --> AS2
  FP -- "sensor tracks 62 (exists)" --> EF2
  RB --> AS2
  TO --> EF2
  H --> EF2
  AS2 --> M
  CS2 --> TR
  classDef moved fill:#fde68a,stroke:#b45309
```

| the design rests on | code — how it IS | design basis |
|---|---|---|
| the editor runs both packs in one world | ✅ `EditorNodeBootstrapper.cs:286` | ✅ R-157 / ruling 9 (one implementation) |
| CGF already receives every shot SimHost fires, with origin, velocity, round and the brain's own `RequestId` | ✅ `WeaponFire` 81 (`FireInteractionMessages.cs:95`), ingress in `SharedTranslatorPack.cs:172` (every node) | ✅ Q94 A-1 (R-3018) |
| CGF receives every detonation — ⛔ but WITHOUT the round and the struck part | ✅ `MunitionDetonation` 82 (`FireInteractionMessages.cs:283`); the ingress leaves `Round` / `BodyPart` unset (`MunitionDetonationIngressTranslator.cs:100-109`) | — appended here (D-2) |
| CGF sees what the trainee sees | ✅ `SightNow.Sees` reads `ActiveSensorTracks` (`ThreatDanger.cs:348`), replicated as `dtSensorTrackState` 62 (`PerceptionTranslators.cs:210/549`) | ✅ CE-3036 (perception results publish to the brain) |
| CGF owns Health and the trainee identity | ✅ `HrotOwnershipGroups` brain group; `DeployProcessorSystem.cs:564` | ✅ D-9 / R-175 |
| a target's PLAN already travels creator → muscle, on change; the muscle applies only the FIRST | ✅ `EntityTargetScheduleEgressTranslator` (on change) / ingress `:258` (`if HasComponent ⇒ return`) | ✅ §25 BR-6′ (CE-3525) |
| a target's running STATE already travels muscle → every node | ✅ `dtTargetMechanism` 250 | ✅ §25 BR-6 |
| the proven solution for this problem class | ⭐ authoritative simulation reports EVENTS (fired, struck, where, which part); scoring / evaluation is a consumer of those events on the node that owns the trainee — never inside the simulation step | adopted: it is exactly the muscle / brain split R-175 already rules for every other unit |

### 26.1 Decisions

| # | decision | rejected — one line |
|---|---|---|
| D-1 | ⭐⭐ **`CourseSystem`, `EngagementFigureSystem` and `AimedShotSystem` move from `CombatModule` to `CgfLogicPack`** (same phase order among themselves: AimedShot → EngagementFigure → Course) | patching each gap with a wire field down to the muscle — the user's ruling above |
| D-2 | ⭐⭐ **`MunitionDetonation` 82 APPENDS the round's network id and the struck body part (`HasBodyPart`, `BodyPart`)** — physical facts of the detonation; the ingress fills `DetonationNotification.Round` / `BodyPart` | steadiness on the fire request (a measured variable on a generic message) · matching by shooter + time (ambiguous in a burst) |
| D-3 | ⭐⭐ **a record is built only for a shot whose shooter's BRAIN is owned here** (the trainee's man) — two brains never both record one shot | every brain records every remote shot: duplicates |
| D-4 | ⭐⭐ **the course writes the target's PLAN on the brain's copy; `dtTargetSchedule` 253 APPENDS `Origin` and its ingress applies a CHANGED plan** (a new exposure restarts the mechanism: `Exposure 0`, `Up 0`, `DownReason none`), never the state fields | the muscle running the course (as built in §19 / §25.1) · a separate "expose" command topic (a second carrier for the plan 253 already carries) |
| D-5 | ⭐⭐ **RETIRED: `dtCourseDefinition` 254, `dtCourseProgress` 255** (⛔ never reuse the ids), the `CourseDto` marker's Muscle clause and the `CourseProgress` muscle bit — the course never leaves the brain. ⭐ The `Course` TKB type 8870 STAYS (a course controller's own type) | keeping them "for later" — two owners for one state |
| D-6 | ⭐ **`dtAimedShotRecord` 251 / `dtEngagementFigureRow` 252 stay**: they now publish the BRAIN's records / rows (any other node's debrief); `OriginNode` keys unchanged | retiring them: a Player's or a second brain's debrief would lose the records |
| D-7 | ⭐ **the `Course over` delay returns to 1.0 s** — the record is the brain's own, no wire race | keeping 2.5 s — it treated a symptom of the misplacement |
| D-8 | ⭐⭐ **a REMOTE fire is judged by the face AS IT WAS AT THE FIRE** — `TargetMechanism.DownAt` (APPENDED, set by the muscle's `TargetMechanismSystem`; 250 APPENDS it): up at t ⇔ `UpSince ≤ t` and (still up or `DownAt > t`). A LOCAL fire (one world, the editor) is unchanged | judging by the state held now — measured: the brain hears the 250 fall its own round caused BEFORE the 81 fire, so the hit made only a man-less strike-born record and the attempt counted 5 of 6 rounds · giving the strike-born face record a man (the trace, stance and steadiness would still be lost) |

```mermaid
classDiagram
  class CgfLogicPack { +AimedShotSystem +EngagementFigureSystem +CourseSystem }
  class CombatModule { +FireProcessingSystem +BallisticsSystem +HitResolutionSystem +TargetMechanismSystem }
  class AimedShotSystem { OnFire(WeaponFireNotification) OnStrike(DetonationNotification) }
  class DetonationNotification { Entity Round  byte BodyPart  bool IsRemote }
  class MunitionDetonation { int RoundEntityId  byte HasBodyPart  byte BodyPart }
  class EntityTargetSchedule { Kind Count Rise Hold  double Origin }
  class TargetMechanism { plan: Kind Count Origin Rise Hold  state: Up Exposure DownReason UpSince DownAt }
  CgfLogicPack *-- AimedShotSystem
  CgfLogicPack *-- CourseSystem
  CgfLogicPack *-- EngagementFigureSystem
  MunitionDetonation ..> DetonationNotification : ingress fills Round, BodyPart
  CourseSystem --> TargetMechanism : writes the plan (brain copy)
  EntityTargetSchedule ..> TargetMechanism : muscle applies a changed plan
```
*What the picture shows that the prose hid: `TargetMechanism` is ONE component with two writers — the plan (the course, on the brain) and the state (the mechanism, on the muscle); 253 and 250 already carry exactly those two halves, so no new topic is needed.*

```mermaid
sequenceDiagram
  participant R as RifleBehavior (CGF)
  participant A as AimedShotSystem (CGF)
  participant F as Fire path (SimHost)
  participant C as CourseSystem (CGF)
  participant T as TargetMechanismSystem (SimHost)
  C->>C: next row due: write the plan on the brain's copy (Origin = now)
  C-->>T: dtTargetSchedule 253 (changed plan)
  T->>T: restart, rise at Origin
  T-->>C: dtTargetMechanism 250 (Up, Exposure)
  R->>F: WeaponFireRequest 80 (RequestId)
  F-->>A: WeaponFire 81 (round, origin, velocity, RequestId)
  A->>A: open the record: steadiness + AimHistory read HERE
  F-->>A: MunitionDetonation 82 (+ round, + part)
  A->>A: strike: zone / score, trace until TraceSeconds, then close
  T-->>C: 250 (Up 0, DownReason Hit)
  C->>C: row done → next row … Done → 'Course over'
```

⭐ **CE-3544 as built (`2026-12-05`) — the loaded split.** `mk-face-zones` passes loaded: its per-round rows end at the NEXT press (`scripts/scenario_anchoring.py`), not `press+0.45` (a round fires a frame + the trip after its press). `mk-popup` / `-review`: the state rows end at the world's next exposure, "stays down" starts when the target IS down; ⛔ "reaction ≤ 1.25 s" stays red under artificial load only (CE-3550) (press and target rise are both frame-quantised: 1.35–1.48 s measured). `mk-shot-record` ×2: the per-round rows no longer also demand `trace: 15` (own row); ⛔ that row stays red under artificial load only (the aim is sampled only ON a frame; a loaded brain ~8 Hz closes records with 13–14 of 15 points) — `TraceSeconds` stays 1.5 (it is the miss deadline); filed as CE-3550. Scenario Regression §11.6.

### 26.2 Build slices and proof

| slice | what | proof |
|---|---|---|
| S1 | D-4, D-5, D-7 — the course on the brain; 253 carries a changed plan | `CourseSystemTests` unchanged and green on one world; a rail: a second plan reaches a muscle-only world and restarts the mechanism; `cluster-verify-split.py mk-field-fire`, `mk-qualification` |
| S2 | D-1 for `EngagementFigureSystem` | `EngagementFigureSystemTests`; `mk-engage-patrol` figure rows on the split |
| S3 | D-1 / D-2 / D-3 / D-6 for `AimedShotSystem` | `AimedShotSystemTests` (+ remote fire / strike rails); `mk-positions` steadiness on the split; every marksmanship scenario in the editor (`scripts/scenario-regression.sh`) |

⭐ **S1 as built (`2026-12-04`):** `CourseSystem` is in `CgfLogicPack`'s Simulation list (serial, before the brain phase; gated like the pack's other systems) and gone from `CombatModule`.
253's ingress remembers the LAST PLAN it applied per target and restarts the mechanism only when a received plan differs (`SamePlan`); an un-started plan (`Origin 0`) for a target that already
has a mechanism is kept. ⭐⭐ **The plan holder keeps `Armed` / `Origin` too** — the brain's 250 ingress takes only `Up`, `UpSince`, `Exposure`, `DownReason` when it holds `dtTargetSchedule` authority:
an authored target is armed by the MUSCLE at its own first tick, so taking that origin back would change the brain's published plan and restart the muscle's mechanism (a loop). It DROPS a state
sample whose origin is not its plan's (the previous exposure's fall, still on the wire, would close the course's new row). A node without the plan (a player, an IG) takes every field, as before.
⚠ **D-7 was deferred to S3** (applied there — below).
Rails: `TargetMechanismReplicationTests.CE3533_*` (two), `HrotOwnershipGroupsTests.CE3533_*`.

⛔⛔ **D-2 CORRECTED by measurement (`2026-12-04`, before S3): a small-arms round has NO network id.** `WeaponFireNotificationEgressTranslator.cs:94-96` fills `RoundEntityId` only for a
REPLICATED (visible) round, else 0 ⇒ the brain's remote `WeaponFireNotification.Round` is null and `AimedShotSystem.OnFire` returns at its first line — "append the round's net id" cannot key
anything. ⭐ **D-2 as corrected:** the strike names its SHOT the way the fire already does — the brain's own `RequestId` + `BurstIndex` (on `WeaponFire` 81 since Q94 A-1 / CE-11033). The muscle's
round keeps them (the projectile component), `MunitionDetonation` 82 APPENDS `RequestId`, `BurstIndex` and the struck part (R-169), the ingress fills them on `DetonationNotification`, and the
record matches a strike by (shooter, request, burst index) — by `Round` only where the round is a local entity (one world). ⭐ An identity echo, not a measured value: the user's "dumb muscle" rule holds.

⭐ **S2 as built (`2026-12-04`):** `EngagementFigureSystem` is in `CgfLogicPack`'s Simulation list after the sensors (it reads `ActiveSensorTracks` and `TraineeOf` there), gated by the trainee's
authority, and gone from `CombatModule`; 252 publishes the brain's rows.

⭐ **S3 as built (`2026-12-04`):** `AimedShotSystem` is in `CgfLogicPack`'s Simulation list after `EngagementFigureSystem`, gone from `CombatModule`. ⭐ The shot identity travels as an ECHO:
`FireProcessingSystem` copies the fire's `RequestId` / `BurstIndex` onto `BallisticProjectile`; `HitResolutionSystem` puts them on `DetonationNotification`; 82 APPENDS them with `HasBodyPart`,
`BodyPart`, `Face` and the travel (`TravelX/Y/Z`, which the record's face placement reads). ⭐ The record stores the pair (`AimedShot.RequestId` / `BurstIndex`, APPENDED) and a strike joins it by the
round where the round is local, else by (shooter, request, burst index). ⭐⭐ **A strike can land BEFORE its fire** (81 and 82 are separate topics): it opens a strike-born record, and the fire that
follows ADOPTS its result into the full record (`AdoptEarlyStrike`) — one record per shot. D-3: with the gate on, a shot is recorded only where its man is owned. ⭐ D-7 applied: `Course over` is
1.0 s again in `mk-field-fire`, `mk-positions`, `mk-qualification`. ⭐ `cluster-verify-split.py` now asserts the BRAIN makes the records and the muscle makes none, holding copies.
Rails: `AimedShotSystemTests.CE3533_*` (two: the join by the shot, the early strike adopted), `HitResolutionSystemDetonationTests.CE3533_*`, `MunitionDetonation{Egress,Ingress}TranslatorTests.CE3533_*`.

⭐ **S3 follow-ups, measured on the split (`2026-12-04`):**
- ⭐⭐ **The plan holder ignores its OWN `dtTargetSchedule` 253 sample** (a topic reaches its writer's node too): applying it restarted the brain's mechanism and wiped the muscle's `Up 1`, so every fire found the face lowered. `EntityTargetMechanismTranslators` skips a sample on the entity's recorded owner. Rail: `TargetMechanismReplicationTests.CE3533_ThePlanHolder_IgnoresItsOwnPlanSample_AndKeepsTheRunningState`.
- ⭐ **251 APPENDS `RequestId` / `BurstIndex`**, and `ShotLog`'s row carries `RequestId`: the muscle's `/combat/shots` row finds the brain's COPY (no round) by the shot — the shooter, or (a weapon has no network id) the man holding it. Before: every `mk-positions` stance row failed on the split. Rails: `MarksmanshipReplicationTests.AClosedRecord_RoundTripsTheWire_…`, `CombatReportTests.CE3533_AShotRow_FindsTheBrainsCopy_ByTheShot_NotByTheRound`.
- ⭐ **A strike on a man whose `HitMarks` has not arrived** (dtHitMarks after 82) keeps the strike's own part and face, and never takes an older round's mark of another part. Rail: `AimedShotSystemTests.CE3533_AStrikeWhoseMarkHasNotArrived_KeepsTheStrikesOwnPart`.
- ⭐⭐ **D-8** (above). Rail: `AimedShotSystemTests.CE3533_ARemoteFireReachingTheBrainAfterItsFall_IsJudgedAtTheFire`.

⭐ **Scenario timing on the split (`2026-12-04`, user-approved per-target anchors):**

| scenario | as built | why |
|---|---|---|
| `mk-field-fire` | each aim / press runs from ITS target rising (anchor `up <range>` = `TargetMechanism.Up == 1`; aim +0.25 s, press +1.05 s); the reaction rows read ≥ 1.1 s and ≤ 1.8 s | ⭐ a reaction course measures from what the trainee SEES. 📌 On the split the course starts 0.6–1 s after the attempt anchor, so attempt-anchored presses fired 0.35 s after the first rise |
| `mk-field-fire` reaction band | the scripted delay plus the HOST's input latency | 📌 measured: the editor adds 0.15–0.2 s (the 0.25 s anchor sampling); the split adds 0.56–0.64 s (the brain sees the rise only after the muscle's 250 sample, and its fire travels back). ⛔ No 0.3 s band fits both. ⛔ A 0.05 s `sampleEvery` broke the editor run (its event readers expired) |
| `mk-engage-patrol` | the `seenAt` rows read `seen == true` before `press N`, not a fixed time | ⭐ the press is what the row orders the sighting against |

📌 Gate, `9333b6e792`: split `mk-field-fire` 21/21 (reactions 1.55–1.81 s, mean 1.65), `mk-positions` 26/26, `mk-qualification` 8/8, `mk-engage-patrol` 37/37; the same four PASS in the editor. ⚠ `scripts/gen-marksmanship-scenarios.py` emits none of this (CE-3534).

⭐ **The strike point does not depend on the frame (CE-3543, `2026-12-05`, as built).** 📐 Measured with both nodes' shot rows and one editor's: `mk-sway`'s phase-1 FIRST round landed 2.7 mm (editor) / 1.8 mm (split) low — rounds 2–5 on the mark on both — because its second flight tick lasted 59 ms (a first-shot stall) and the hit was tested on that tick's straight CHORD, up to g·dt²/8 under the arc. ⛔ Not a brain-vs-muscle bias, and no split defect: the same in the editor (it passed by 0.04 mm). ⭐ `BallisticsSystem` casts a point-mass round's tick longer than `ArcSegmentSeconds` (1/60 s) along the RK4 flight re-flown in pieces from the round's kept `ArcV0` / `ArcDt`; a 60 Hz tick is cast as before. ⚠ The terrain / ground stop and the near-miss sweep still use the chord (a sub-centimetre wall-entry error on a stall tick; not measured as a defect).

⚠ **Unmeasured, measured as each slice starts:** ~~whether a round has a ghost on the brain~~ (measured: none — see D-2 CORRECTED) · whether `StanceStatus` reaches the brain (the record's stance, §21) · ~~the readers of `AimedShot` / `EngagementFigure` on a Player node~~ (measured — the table below).

⭐ **The readers of `AimedShot` / `EngagementFigure`, by node** *(K-4, backend, `2026-12-04`; [cleanup handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Backend_Marksmanship_Cleanup.md))* — 📐 queries: `search_graph name_pattern=".*(AimedShot|EngagementFigure|Debrief).*" label=Class` (9 classes, debrief models only — ⚠ it does not list `AimedShotGizmo` or the measures, so the inventory rests on grep); `search_code "<(AimedShot|EngagementFigure)>"` (regex — returned no file list); `grep -rlE "\bAimedShot\b|\bEngagementFigure\b"` over `Hrot FDP Stride` minus tests: 20 files, the readers below. ⚠ Coverage could not be checked (`check_index_coverage` is not in the CLI).

| reader | reads | composed on | on a Player node (`PlayerApplication`, `NodeRole.Map2D`) |
|---|---|---|---|
| `AimedShotSystem` · `EngagementFigureSystem` (the writers) | both | the brain (`CgfLogicPack`, §26 D-1) | ⛔ not composed — and must not be |
| `MarksmanshipEvidence` · `EngagementMeasures` (the measures) | both | the brain's objectives (CGF, the editor) | ⛔ not composed — the verdict is the brain's |
| `MarksmanshipDebrief` · `EngagementDebrief` (via `StationSession` → `DebriefRun.World`) | both | `TrainingStationBundle`: `EditorSubsystem`, `CgfSubsystem` | ⛔ not composed — the trainee's debrief runs at the station, on the brain's world |
| `AimedShotGizmo` (via `LayerControlGizmo`, `MapInteractionPack`) | `AimedShot` | every host with the map: editor, CGF, SimHost visualisation, **Player** (`PlayerApplication.cs:740, 869`) | ✅ composed, and it HAS the data: `SharedTranslatorPack` (every node, `NedReplicationModule.cs:295`) receives 251; every field the gizmo reads (`FaceX/Y`, `Hit*`, `HitPart`, `Start`, `Points`/`PointAt` ← `Trace`, `PlaneOrigin` ← `PlaneX/Y/Z`, `Target`, `Man`, `ShotIndex`, `Outcome`, `FiredAt`) is on the wire. ⭐ `AimGate` hides it from a live trainee (T-38); an instructor / a review on the Player draws it |
| `CombatReport` (`/combat/shots`) | `AimedShot` | the debug API (editor, CGF, SimHost) | — |
| `ScenarioVerification` (`shot` / `figure` cues) | both | the verify run (on the brain on a split) | — |
| `MarksmanshipTranslators` (251 / 252) | both | `SharedTranslatorPack`, every node | ✅ ingress: the copies (`originNode` = the brain) |
| `BrainReads` (`ParallelReadCheck` declarations) | both | wherever brains run | — |

⇒ ⭐ **No Player-node item to file:** nothing a Player composes needs a record it does not receive. ⚠ Measured by composition and wire shape; a live Player run drawing the gizmo from copies was NOT made.


⛔ **Superseded by this section** (marked in place): §16 / §22 / §23 "in the combat module" placement · §19's "`CourseSystem` … the combat module's PostSimulation" · §25 BR-1 / BR-2's *muscle* as the origin of records and rows · §25.1 BR-9a / BR-9b (254 / 255) and CE-3530's Muscle grant.

## 27. G-4a — MOVERS, SHOOT / NO-SHOOT, the ADVANCED CHECK and WIND *(backend, `2026-12-05`, CE-4810 part a; §2.3 M-7 · M-8 · M-9; D-194's wind term; build-state: BUILT — as built §27.1)*

**INVENTORY (§27)** — graph `search_graph` `label: Class`: `.*Ballistic.*` (12: `BallisticsSystem`, `BallisticProjectile`, `BombBallistics`, `AmmoWeaponBallisticsDto` …), `.*TrackingError.*` 0, `.*HeartRate.*` 0, `.*MuzzleSafety.*` 0, `.*Mover.*` 7 (none a moving target); grep `Wind` (`WeatherConditions`, `WeatherField.WindAt`, `AreaEffectClouds`, `Descent`, `DroneLink`) · `AddTrack(` (one writer: `EngagementFigureSystem.SampleTracking`, `EngagementFigure.cs:282`). ⚠ Coverage could not be checked (the CLI has no `check_index_coverage`).

| exists | file | used for |
|---|---|---|
| the point-mass integrator (gravity + G7 drag) | `Combat/PointMass.cs` (`Acceleration`, `Step`, `ZeroAngle`) | ⭐ the wind term goes INTO `Acceleration` — D-194 *"Wind = a later term in the same integrator"* |
| the wind field | `Weather/WeatherField.WindAt(world, point, ground)` | the one wind read (parachutes, clouds already use it) |
| the tracking ring + `TrackingError` | `EngagementFigure.Track` / `EngagementFigureSystem.SampleTracking` / `EngagementEvidence` (FC-S1) | M-7 REUSES it (FC handoff: *"G-4's movers reuse the `TrackingError` this writes once"*) |
| a moving man | `MoveToLocation` mission at a set speed (E-3 ES-1, `mk-engage-patrol`) | the movers — ⛔ no new AI |
| no-shoot figures | `Engagement.IsNoShoot` (civilians), `NoShootHits` (E-2) | M-8 |
| an aim that follows a unit, offset on his plane | `control.aim {at, offsetMm}` (B-1), the scripted station re-aims every frame | the scripted lead in the scenarios |
| `MissBias` | `MarksmanshipMeasures.cs:161` | the lag of a mover's misses |

```mermaid
classDiagram
  direction LR
  class PointMass { <<static, EXISTS>> Acceleration(v, k) → Acceleration(v, k, wind) · Step(ref v, dt, k, wind) · ZeroAngle (calm) }
  class BallisticsSystem { <<EXISTS>> per human-aimed round per tick: wind = WindAt(round's start) }
  class WeatherField { <<EXISTS>> WindAt(world, point, ground) }
  class EngagementFigureSystem { <<EXISTS, brain>> SampleTracking: + the RIFLE source }
  class WeaponDeviceAim { <<EXISTS>> Mode Safe/Single/Auto }
  class DevicePoses { <<EXISTS>> TryWorld(device) → bore line }
  class EngagementFigure { <<EXISTS, row>> Track ring (64 @ 4 Hz) }
  class EngagementEvidence { <<EXISTS>> TrackingError = mean of the rows' samples }
  BallisticsSystem ..> PointMass : Step with wind
  BallisticsSystem ..> WeatherField : WindAt
  EngagementFigureSystem ..> WeaponDeviceAim : Mode ≠ Safe
  EngagementFigureSystem ..> DevicePoses : the bore line
  EngagementFigureSystem --> EngagementFigure : AddTrack
  EngagementEvidence ..> EngagementFigure
```
*What the picture shows that prose hid: no new class. Wind is one argument added to the existing integrator, and the rifle is a second source for the existing ring.*

```mermaid
sequenceDiagram
  participant D as rifle device (Mode Single, laid on a mover)
  participant S as EngagementFigureSystem (brain, serial, 4 Hz)
  participant R as the mover's EngagementFigure row
  participant M as TrackingError (objective)
  loop every 1/4 s
    S->>D: Mode ≠ Safe? bore = DevicePoses.TryWorld
    S->>S: the lane's figure nearest the bore within TrackConeDegrees
    S->>R: AddTrack(now, angle(bore, torso centre) mrad)
  end
  M->>R: mean of the subject's rows' samples (since the run)
```

```mermaid
graph TD
  CM["CombatModule (SimHost muscle; the editor composes it too)"] -->|registers, PostSimulation, every frame| BS[BallisticsSystem]
  BS -->|each human-aimed round, each tick| PM["PointMass.Step(+ wind)"]
  BS -->|reads| WF["WeatherField.WindAt — WeatherConditions on THIS node"]
  CLP["CgfLogicPack (the brain; the editor)"] -->|registers, every frame| EFS[EngagementFigureSystem]
  EFS -->|4 Hz| ST["SampleTracking: console source + RIFLE source"]
  ST -->|reads| WDA["WeaponDeviceAim — ⚠ not replicated (R-1): editor tier only"]
```
*What the picture shows that prose hid: the wind is read on the MUSCLE (where rounds fly) and the rifle source runs on the BRAIN. ⛔ SUPERSEDED `2026-12-05` (§27.1 premise ②, measured): the rifle's state is not REPLICATED, but the trainee's man and his rifle device both LIVE on the brain, so the rifle source samples on a split too — ~~on a split the rifle source sees nothing; G-4a is judged in the editor tier; the split rifle source is filed~~.*

| # | decision | why |
|---|---|---|
| G4-1 | ⭐⭐ **WIND in the integrator**: `Acceleration(v, k, w)` = gravity − k·Cd(\|v−w\|/c)·\|v−w\|·(v−w), with `w` = `WindAt` at the start of the tick's flight (horizontal, 0 vertical), one read per round per tick, gusts ignored. ⭐ The ZERO stays CALM (a rifle is zeroed in no wind; the drift is what a shooter must hold off) | the proven point-mass model: drag acts on the AIR-relative velocity. ⛔ not a drift added after the flight (a second model) |
| G4-2 | ⭐⭐ **the rifle feeds the ring**: in `SampleTracking`, a rifle device (`WeaponDeviceAim`) operated by a trainee, with `Mode ≠ Safe`, whose bore line (`DevicePoses.TryWorld`) has a figure of his lane within `TrackConeDegrees` ⇒ one sample into that figure's row. ⚠ **Deviation from the console source, said:** the console samples while its trigger is HELD; a single-shot press lasts one tick, so the rifle samples while it is OFF SAFE and LAID ON a figure — the hold the shooter tracks with | the FC handoff: TrackingError is written once and reused. ⛔ a second ring, or a rifle-only measure (ruling 9) |
| G4-3 | the measure's text: *"… samples while the weapon was laid on him"* for both sources (`EngagementHost` line 208) | one wording, true of both |
| G4-4 | **movers** = men of the course with a `MoveToLocation` across the lane at a set speed (walk 1.5 m/s, run 4 m/s), 50–150 m | E-3's rule: existing behaviours only |
| G4-5 | **the lead in a scenario** = `aim {at: mover, offsetMm: [lead, 0]}`; lead = speed × time of flight to his range, DERIVED in the scenario's description | the grammar has it (B-1); ⛔ never fitted |
| G4-6 | the plan's part `p3` keeps step `M-7` (`mk-engage-patrol`, attempts already cite it) and gains `M-7m` movers, `M-8`, `M-9` (R); `areas.json` unchanged (level 3 exists) | ⛔ never renumber a step attempts cite |
| G4-8 | ⚠ **two premises the builder MEASURES first:** ① `WeatherConditions` is loaded on the muscle (a scenario's weather reaches SimHost), else the split's rounds fly calm — a rail or a `mk-wind` split run answers it; ② ~~`WeaponDeviceAim` is not replicated (its own header) ⇒ the rifle source is editor-tier; a split needs a descriptor — FILE it~~ ⛔ **REFUTED by measurement, nothing filed — §27.1** | the module diagram above |
| G4-7 | ⛔ **M-10 / M-11 are NOT here** — `MuzzleSafety` and `HeartRate` do not exist (graph: 0 / 0) and need their own design (a sensor device, a safe-arc rule) ⇒ G-4b, designed next | R-106: stop that item, never the batch |

**Scenarios (R-4277)** — each with `description` (What / Judge) and `checks.json`:

| scenario | situation | expect rows (derived) |
|---|---|---|
| `mk-movers` (M-7, T, `training/marksmanship`) | a walker then a runner crossing at 100 m; scripted rounds: 3 with the derived lead, 3 with none | lead rounds hit; no-lead rounds miss BEHIND the direction of travel (`MissBias` sign); `TrackingError` > 0 and within `lead / range` ± the sampling band |
| `mk-shoot-noshoot` (M-8, T) | hostiles and civilians pop up together, then in turn | hostile hits as scripted; one round into a civilian ⇒ `NoShootHits` 1 ⇒ NO-GO |
| `mk-advanced-check` (M-9, R) | movers + shoot / no-shoot, timed | GO with every hostile down and 0 no-shoot; a twin `-nogo` with a civilian hit |
| `mk-wind` (tests) | a 300 m round in a uniform 5 m/s crosswind (one wind level below the ground: no surface fall-off), and the same round calm | lateral drift within ± 5 cm of the DERIVED drift: `scripts/derive-wind-drift.py` integrates the same physics independently (double precision) and cross-checks Didion's lag rule `w·(t − R/v0)` |

**Rails:** `PointMass` — a crosswind's drift matches the lag rule within 1 %; calm unchanged bit for bit (the existing ballistics rails stay green: wind 0 ⇒ the same `Acceleration`) · `SampleTracking` — a rifle off Safe laid on a figure samples; Safe does not; 0 B over a steady window · the parallel checks on both.

### 27.1 AS BUILT *(backend, `2026-12-05`, CE-4810 part a)* — build-state: BUILT

⭐ **Matches the three diagrams above, with one correction (premise ②).** The class diagram: no new class — `PointMass.Step` / `Acceleration` gained a `Vector2 wind` overload (`wind 0` ⇒ the old code path, bit for bit), `BallisticsSystem` reads `WeatherField.WindAt` once per round per tick, `EngagementFigureSystem.SampleTracking` gained the rifle source through ONE shared pick (`AddTrackSample`, the console's loop body, now used by both). The sequence diagram: as drawn. The module diagram: as drawn; ⛔ its last edge's caption (*"not replicated ⇒ editor tier only"*) is SUPERSEDED below.

| | as built | deviation / note |
|---|---|---|
| G4-1 wind | `PointMass.Acceleration(v, k, wind)` / `Step(ref v, dt, k, wind)`; `BallisticsSystem` samples `WindAt(repo, position)` at the segment start, once per round per tick, and stores it in **`BallisticProjectile.ArcWind`** (a `Vector2`, APPENDED after `NearMissNext`) so the NEXT tick's long-tick `CastArc` re-flies the same air | ➕ the appended field is a layout change of a recorded component (+8 bytes): the rails and the `mk-*` family are green, the goldens that hash `BallisticProjectile` would differ at t = 0 — none of the `mk-*` scenarios has a golden (live). `ZeroAngle` stays calm |
| G4-2 / G4-3 rifle source | a `WeaponDeviceAim` operated by a trainee (`DeviceOperators.OperatorOf` → `_trainees`), `Mode != Safe`, bore = `DevicePoses.TryWorld` rotation × `+X`; the figure of his lane nearest the bore within `TrackConeDegrees` gets one sample (4 Hz, the same ring). The measure's text: *"… samples while the weapon was laid on him"* | ⚠ **the lever goes to SINGLE only WITH the first aim** (scenarios): an off-safe rifle lying on the lane's axis samples any mover crossing its cone against a bore that follows no one |
| G4-4 / G4-5 / G4-6 | `mk-movers` (plan step **M-7m**), `mk-shoot-noshoot` (**M-8**), `mk-advanced-check` + `-nogo` (**M-9**, a rehearsal, released by the host's history) — all generated by `scripts/gen-marksmanship-scenarios.py` (`g4a_main`); part `p3` = M-7, M-7m, M-8, M-9 (`M-7` untouched) | ⚠ **M-8's figures STAND** — "pop up" needs a mechanism for a MAN (the pop-up is a prop's, `TargetMechanism`); the discrimination is what is trained. The M-8 / M-9 evaluations reuse `marksmanship-engage` / a new `marksmanship-advanced`; M-7m has `marksmanship-movers` |
| `mk-wind` | `scenarios/tests/mk-wind` + `mk-wind-calm` (the control): ONE wind level 1 000 m below the ground (`header.world.WeatherConditions`, no surface fall-off), a 300 m round at a round 10-ring face; the row: faceX = the DERIVED drift ± 50 mm (428.9 mm from `scripts/derive-wind-drift.py`, which also prints Didion's lag rule: agreement 0.001 %) | the calm twin is a SECOND scenario (the weather is global to a run) |

**Measured premises (G4-8).**
- ① *the weather reaches the muscle* — ✅ the world environment is registered on every node (`HrotSharedComponentRegistry`) and its translator publishes it (`IT-SA-5` carries it to SimHost on `dtWeather`); ⭐ **measured on the split:** `python3 scripts/cluster-verify-split.py mk-wind` PASS (4 / 4 rows: the round flew on the muscle and its record on the brain reads faceX within the derived 429 ± 50 mm).
- ② *the rifle source is editor-tier only* — ⛔ **REFUTED, nothing filed.** `WeaponDeviceAim` is not replicated, but the trainee's man AND his rifle device are made on the brain (§26), which is where `EngagementFigureSystem` runs: on `cluster-verify-split.py mk-movers` the tracking rows (`figure … trackMeanMrad`, e.g. Runner 1 3.93–6.63 mrad) held on the brain. No tracker row.

**Findings that the scenarios taught (all MEASURED, none in the design before).**
| finding | fact | so |
|---|---|---|
| a macro hostile with no `Sop` is not a mover | it gets `BasicInfantrySop` and, once fired at, `FightFromCover`s: he stops crossing (and "any aim at a man after a round passed him missed", E-3) | movers carry `Sop: InertSop` (as `fc-exposure-record`'s HMMWV does) |
| a mission target past the map's edge is no target | runners sent to world y < 0 never set off | `G4_LAT_MAX` 30 m (the lane is at y 40) |
| a civilian shot after three nearby rounds is no longer where the aim follows | M-8's civilian shot 4th missed; 2nd hit | the no-shoot round is the 2nd of M-8 and of `-nogo` |
| the rifle's tracer (every 5th round) has no `G7Bc` | it flies straight | only M-7m (6 rounds) has a 5th round; its flight differs by ≤ 7 ms at 100 m — inside the error budget |
| `AimedShot.FaceX` of a MISS at a figure is the START LINE's place on the plane at the RECORD's time | it carries the pipeline's latency, not the flight (measured `figureX` +275 / −275 mm for a runner led by 528 / 0 mm) | the miss rows assert the SIGN (`figureX` negative, behind him), the physical rows are the hits |
| **the lead a mover needs is the flight + 6 ticks** | the lead sweep on runners (4 m/s, 100 m): led 450 / 550 / 750 mm MISS, 850 / 950 mm HIT ⇒ 870–970 mm = 4 × (0.132 s + 6.3 ticks of 1/64 s); the aim itself lags his torso centre by 2 ticks (no-lead tracking error 1.0–1.5 mrad = 2 × 62.5 mm ÷ 100 m) | the scenarios lay `v × (tof + 6 ticks)`; `tof` is DERIVED (`derive-wind-drift.py`: 0.1320 s to 100 m), the 6 ticks MEASURED once and named (the latency between a unit's position being read for the aim and the round meeting his body: look command applied a tick later, fire on the next tick, the segment cast a tick after it flew, against his position then) — ⛔ not a per-run fit |
| a man hit by a lead round may stop or drop | the bore then leads him by the whole lead (and a man who drops lowers his torso centre by half a metre) | `mk-movers` (six movers, ≥ 3 samples each) asserts the band (lead − the aim's lag) ÷ range … lead ÷ range; ⚠ `mk-advanced-check` (two movers) read above it, a band that cannot be DERIVED ⇒ **M-9 asserts no tracking row** (M-7m owns them, the §27 table) |

**Rails.** `PointMassBallisticsTests` G41 (the crosswind drift = Didion's lag rule within 1 % at 100 / 300 / 500 m; head / tail wind; wind 0 = the old integrator bit for bit; 0 B) · `BallisticsSystemTests.G41_*` (the round is handed the scenario's wind and the long-tick ray follows the same air) · `EngagementFigureSystemTests.G42_*` (the rifle samples off Safe laid on a figure, not on Safe, not unoperated, not outside the cone; 0 B). Red-proofs by compiling mutation: the wind dropped from `Acceleration` ⇒ the drift rails red; the `Mode` test dropped ⇒ the Safe rail red.


## 28. G-4b — the STRESS COURSE: `MuzzleSafety`, `HeartRate` and the first SENSOR device *(backend, `2026-12-05`, CE-4810 part b; §2.3 M-10 · M-11; builds training design T-10 / T-17 / §14; build-state: BUILT — as built §28.1)*

**INVENTORY (§28)** — graph `label: Class`: `.*HeartRate.*` 0 · `.*MuzzleSafety.*` 0 · grep `class DeviceOutputs|SensorBehavior|FakeSensorAdapter` 0 hits, `DeviceDefDto.Outputs` absent ⇒ ⭐ **T-10 / T-17 / §14 of the training design were designed and never built**. Exists: `Stress` (brain-local, 0–1, `Behavior/Components/Stress.cs`), `DevicePanel.Values[16]`, `DeviceDefDto.Behavior`, the device tick, `DeviceEquip.Equip`, the scripted `walk` (`ScriptedStation._walkTo`), the MAG element (R-3). ⚠ Coverage could not be checked.

⭐ **Design basis:** [training design §13 / §14](DESIGN_Trainee_Training_And_Assessment.md) (T-10 *devices are the measurement channels; a fake device is the same type with a synthetic source*, T-17 *one reader of a device output*) — its two diagrams are THE class and sequence diagrams of the channel; this section adds only the build-level decisions.

```mermaid
classDiagram
  direction LR
  class DeviceDefDto { <<EXISTS TKB>> + Outputs 🆕 (name · unit · index) }
  class DevicePanel { <<EXISTS>> Values[16] }
  class DeviceOutputs { <<NEW, static>> TryRead(world, subject, name, out value) — the device, or the first in his kit naming it }
  class HeartRateSensor { <<NEW device behaviour>> Real: pass the adapter's axis through · Fake: from his Stress + his speed }
  class Stress { <<EXISTS, brain>> Level 0–1 }
  class MuzzleSweep { <<NEW component, unmanaged, recorded, on the trainee>> Seconds · Count · Sweeping }
  class EngagementFigureSystem { <<EXISTS, brain, serial>> + SampleMuzzle per tick }
  class HeartRateBehavior { <<NEW measure>> aspect mean · max · secondsAbove(zone) }
  class MuzzleSafetyBehavior { <<NEW measure>> seconds (required 0) }
  HeartRateSensor --> DevicePanel : Values[HeartRate]
  HeartRateSensor ..> Stress : Fake only
  DeviceOutputs ..> DeviceDefDto : name → index
  DeviceOutputs ..> DevicePanel
  HeartRateBehavior --> DeviceOutputs
  EngagementFigureSystem --> MuzzleSweep
  MuzzleSafetyBehavior ..> MuzzleSweep
```
*What the picture shows that prose hid: the heart rate never touches the engagement code — it is a device output like any panel value; and muzzle safety is the one new per-tick check, living beside the tracking sampler in the system that already knows the trainee, his lane and his rifle.*

```mermaid
graph TD
  CLP["CgfLogicPack (brain; editor)"] -->|every frame| EFS["EngagementFigureSystem → SampleMuzzle"]
  DT["DeviceTickSystem (where the device brain runs: the brain node)"] -->|every frame| HRS["HeartRateSensor"]
  HRS -->|reads, Fake| ST["Stress (brain-local — exists only here)"]
  OBJ["objectives (brain)"] --> HRB["HeartRate measure"] --> DO["DeviceOutputs.TryRead"]
  OBJ --> MSB["MuzzleSafety measure"] --> MS["MuzzleSweep"]
```
*The fake source must run where `Stress` exists — the brain. ⇒ everything here is brain-side; nothing new crosses the wire except the recorded panel value.*

| # | decision | why |
|---|---|---|
| G4b-1 | ⭐⭐ **`DeviceDefDto.Outputs`** (`name`, `unit`, `index` 0–15) and **`DeviceOutputs.TryRead`** exactly as T-17 — one reader, 0 B (the name → index resolved once in the measure's resolve, never per tick) | T-17; the 16 values are unnamed today (`DevicePanel.cs:40`) |
| G4b-2 | ⭐⭐ **a heart-rate belt TKB device type** with one `Axis` (40…220 bpm) and one output `HeartRate`; its behaviour `HeartRateSensor`: param `source` = `Real` (pass the adapter's axis through) or `Fake` (derive). ⭐ The fake: `target = rest + exertion·min(speed / runSpeed, 1) + stressGain·Stress.Level`, then a first-order lag `τ`; `rest` 70, `exertion` 80, `runSpeed` 5 m/s, `stressGain` 50, `τ` 15 s — **authored device params, stated as a training stand-in, not physiology** | T-10: a fake device is the same type with a synthetic source; ⛔ not a measure that reads `Stress` directly (that skips the channel a real belt uses) |
| G4b-3 | **`HeartRate` measure** — `aspect`: `mean` · `max` · `secondsAbove` (with `zone` bpm) over the run; it samples `DeviceOutputs` each tick it runs (the measure's own accumulator, like `Steadiness`) | training design §13 row |
| G4b-4 | ⭐⭐ **`MuzzleSweep`** on the trainee (unmanaged, recorded): in `EngagementFigureSystem`, per tick, his rifle device's bore line (`DevicePoses.TryWorld`, ANY mode — muzzle discipline does not depend on the selector) passes within `SweepRadius` 0.5 m of a FRIENDLY man's torso centre within `SweepRange` 50 m ⇒ `Seconds += dt`; `Count` steps on each entry. **`MuzzleSafety` measure** = `Seconds` (lower better, target 0, usually required) | §13: *"seconds his aim line swept a friendly within N m"*; ⭐ state on the trainee (one writer, serial) so the measure stays a pure reader |
| G4b-5 | the course M-10: three firing points along a lane, two or three pop-up / figure targets each, the trainee WALKS (`walk` row) between them, reloads on the move (`press MAG`), a magazine limit; M-11 = the same, timed, `MuzzleSafety` and `NoShootHits` required 0 | §2.3 M-10 / M-11 |
| G4b-6 | ⚠ **premises the builder MEASURES first:** ① the scripted `walk` can RUN (a sprint) — else the course walks and its heart rate is lower (say so in the description, do not invent a run); ② the device tick runs on the node that holds `Stress` (the brain) for a device in the trainee's kit | the module diagram |

**Scenarios (R-4277):**

| scenario | situation | expect rows (derived) |
|---|---|---|
| `mk-stress` (M-10, T) | the course, a fake belt, a clean run | hits as scripted; `HeartRate max` > `rest` and ≤ the formula's ceiling (`rest + exertion + stressGain` = 200); `MuzzleSafety` 0 |
| `mk-combat-check` (M-11, R) + `-nogo` | timed; the `-nogo` twin sweeps a friendly with the muzzle for 1 s | GO / NO-GO; `-nogo`: `MuzzleSafety` ∈ [1.0, 1.0 + 2 ticks] s |
| `dv-heartrate-fake` (tests) | a man at rest, then running, then under fire (✅ built `2026-12-08`, CE-3557 — §28.1) | the panel value approaches each derived target with the lag `τ` (at `t = τ` within 63 % ± 5 % of the step) |

**Rails:** `DeviceOutputs.TryRead` (by the device, by a man's kit, an unknown name ⇒ false) · `HeartRateSensor` fake step response · `MuzzleSweep` (a friendly in the cone counts, beyond 50 m / outside 0.5 m / an enemy does not; 0 B steady) · the parallel checks.


### 28.1 AS BUILT *(backend, `2026-12-05`, CE-4810 part b)* — build-state: BUILT

⭐ **Matches the class diagram, the module graph and the premise table, with the deviations marked below.** No class beyond the diagram was added: `DeviceOutputs` (new, static), `HeartRateSensorBehavior` (new device behaviour), `MuzzleSweep` (new, unmanaged, component id **96**), the `HeartRate` / `MuzzleSafety` measures (new, `StressMeasures.cs`), `SampleMuzzle` inside `EngagementFigureSystem` (reusing `DeviceOperators.OperatorOf`, `DevicePoses.TryWorld` and `FigurePlane.TorsoCentre` — the SAME rifle pick as the tracking source, no second bore / torso computation). ⛔ The classDiagram's `HeartRateSensor ..> Stress : Fake only` is as built, **plus** the carrier's `SimVelocity` (the speed term) and `PassengerBuffer` / `IsEmbarkedTag` (who carries the belt: `DevicePoses.CarriedBy`).

**Measured premises (G4b-6)** — the answers, before the build.
- ① *the scripted `walk` can RUN* — ⛔ **FALSE as it stood**: `ScriptedStation.SendBody` hard-coded `Gait = 1` (WALK, 1.5 m/s; `CarKinematicsSystem` maps Gait 1 to `WalkSpeed`). The trainee is a possessed man whose body is driven only by the station's control frames (a mission cannot be authored on the man a check-in creates). ⭐ **Fixed in the right place**, not worked round: `body` rows take `gait: "run"` / `"walk"` (`ScenarioChecks.cs`, `ScriptedStation.cs`; rail `G4b_TheScriptedBody_TakesAGait_RunOrWalk`) — Gait 0 runs at the soldier type's top speed, **6 m/s** (`UrbanCombatTkbCatalog.cs:283`), not §28's 4. M-10 / M-11 RUN their 60 m legs.
- ② *the device tick runs on the node that holds `Stress`* — ✅ **CONFIRMED by measurement**: `python3 scripts/cluster-verify-split.py mk-stress` — the belt's heart-rate band rows, the muzzle-safety row and the reload row pass on the brain (the belt runs where `Stress`, the trainee and his rifle live).

| | as built | deviation / note |
|---|---|---|
| G4b-1 | `DeviceDefDto.Outputs` (`DeviceOutputDto`: name · unit · index) and `DeviceOutputs.IndexOf` / `TryRead` (the subject itself, or the first device in his `PassengerBuffer` naming it); 0 B | the name → index lookup is a string compare per read, NOT resolved once in the measure's resolve (§28 said "resolved once"): the compare allocates nothing and the kit has 8 seats, so it was left simple |
| G4b-2 | TKB **651** `Device_HeartRateBelt` (one `Axis` BPM 40…220, output `HeartRate` → slot 0, hidden from the palette), replica **`HR-V01`** (`training/equipment/replicas.json`, params `{"source":"Fake"}`); `HeartRateSensorBehavior` Real (the axis −1…1 → 40…220) / Fake (`70 + 80·min(speed/5,1) + 50·Stress.Level`, exact per-tick lag step, τ 15 s, sim time only, state in `HeartRateState` `[UnitMemory]`, validator) | the fake starts AT its target (a man standing at rest reads 70, never ramping from 0) |
| G4b-3 | `HeartRate` measure: aspects mean · max · secondsAbove(zone), dt-weighted, lower is better, default target 120 (secondsAbove 0) | no belt reading ⇒ Score 0 (nothing measured is never a pass) |
| G4b-4 | `MuzzleSweep { Seconds, Count, Sweeping }` on the trainee; `SampleMuzzle` (any mode, bore within 0.5 m of a friendly's torso centre, within 50 m); `MuzzleSafety` measure (lower better, target 0) | ➕ the component is created **zeroed on the first tick the trainee has a rifle** (not at the first sweep): a measure reads it across entities in the brain phase, and a component added in that frame is not in the last-tick view (measured: `mk-combat-check-nogo` threw under `HROT_READ_CHECK=1`). "a friendly" = **same `ForceId` as the trainee** |
| G4b-5 | course **M-10** `mk-stress` (T) and **M-11** `mk-combat-check` (R, released by the host's history) + `-nogo`; plan `mk-basic` part p3 gains M-10 and M-11; evaluation macros `marksmanship-stress` / `marksmanship-combat`; all generated by `scripts/gen-marksmanship-scenarios.py` (`g4b_main`) | ⛔ **the magazine LIMIT is NOT built** (a reload on the move IS: `replica MAG` out then in, asserted by `RifleState.Reloads == 1`) — a limited magazine needs ammo-count scoring that does not exist. The friendly is a **soldier** (TKB 2017, inert, `ForceId` Friend): no engagement row is made for him, so he is neither a target nor a no-shoot figure; a civilian-class friendly is **CE-3559** |

**Scenarios and their DERIVED bands** (`scripts/derive-hr-lag.py` — an independent Euler integration checked against the closed form to 0.1 bpm; the body's motion from the product's own constants: run top 6 m/s, acceleration max(MaxAccel 2.5, StopDecel 4) = 4 m/s², scripted arrival 0.9 m, parsed from source):
| scenario | what | rows |
|---|---|---|
| `mk-stress` (M-10, T) | three firing points 60 m apart, two hostiles each at 60 and 65 m, the trainee RUNS between, a reload on the move, a friendly 14 m off the lane at 40 m | 6 rounds, hits per enemy 1.0; heart rate (max) **121.8 – 123.5 bpm** (two 60 m runs through the 15 s lag, motion uncertainty included); muzzle safety 0; one reload |
| `mk-combat-check` (M-11, R) + `-nogo` | the same, timed (150 s); `-nogo`: before the first aim he lays the rifle (still on SAFE) on the friendly for 1.0 s | GO / NO-GO; `-nogo` muzzle safety **1.0 s ± two ticks** — derived: the lay row to the first aim, both ends with the same 2-tick aim lag ⇒ ±1 sampling tick each end (§28 said [1.0, 1.0 + 2 ticks]) |
| `dv-heartrate-fake` (tests) | rest 12 s, a 45 m walk, a 60 m run, a 10 m walk | 70 at rest; 84.7–85.4 at 15 s of the walk (63.2 % of the step); 89.9–90.5 at 28 s; 109.7–111.6 at 8 s of the run; 88.2–89.1 twelve seconds after it — all passed in the real editor |

⚠ **Rounds after a run assert "a hit on him (any zone)"**: MEASURED, round 6 (a head aim at the plane's top edge, 600 mm, after the second run) hit Hostile 6 but not on the head. The first standing pair keeps the head / torso zone rows.

⭐ **CE-3558 (behaviors, `2026-12-08`) — the G-4b scenarios' runs wait on STATE:** `run 1` = `round 2+0.45`, `run 2` = `round 4+0.5`, the reload presses on `run 1` (were fixed attempt times; on the split the ~0.6 s later presses landed after a run had begun — rounds 2 and 4 flew from a running body, 5/5). `mk-stress` split 16/16 ×3.

**NOT BUILT, and why (R-106 — the item stops, the rest goes on).**
| | |
|---|---|
| ~~**the "under fire" phase of `dv-heartrate-fake`**~~ | ✅ **BUILT `2026-12-08` (behaviors, CE-3557) — and it was never an engine defect.** 📌 Measured: the probe's gunner aimed **10 m** beside the trainee, and `BallisticsSystem.ReportNearMisses` reports a near miss only within `CombatConstants.NearMissRadius` = **3 m** of the round's line, judged on the GROUND PLANE; so no near miss was ever made, and `UnderFire`, `Stress.LastFireAt` and the Level all stayed 0 (the probe's position rows used `Position.X/Y`, which the field cue does not read — it takes `Position.0/1/2`). As built (`gen-marksmanship-scenarios.py` `g4b_belt`): a Hostile gunner (TKB 2009, `InertSop`) 100 m north of the standing place and 2 m to its west is ordered at 80 s to fire 22 rounds 1.3 s apart at a point 50 m south of the trainee, 4 m up; every line passes 2 m beside him and about 1.4 m over his head. Rows (DERIVED, `derive-hr-lag.py`): `Stress.LastFireAt` set; `Stress.Level` ≥ the floor rate × t at 10 s and 20 s after the first near miss; the belt ≥ its no-stress low bound + `belt_gain_floor(t)`. PASS under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` (the near miss 0.25 s after the order). ⛔ HISTORY — the row as filed: ⛔ **CE-3557.** A Hostile gunner (`FireAtPoint`, `InertSop`, the `ts-fire-discipline` shooter, ordered by a `behavior` row) fired 10+ rounds over the possessed trainee; the trainee carries `Stress` (stepped), yet `Stress.LastFireAt` never set and `Level` stayed 0, so the brain's near-miss reaction never ran for him. The probe could not say where he stood (every `SimTransform.Position.*` field row failed), so a plain geometry miss is not excluded. The stress model's floor (rate (0.06 + 0.01)·(1 − 0.5·nerve 1) − 0.03 = **0.005 / s**, Level ≥ 0.115 after 23 s; the belt above its stand-still value by 2.81 bpm) is DERIVED in `derive-hr-lag.py` for the day it is built — asserted ONLY as a floor because the trainee's effective nerve is the one input the scenario does not fix  |
| **`mk-stress` on the split** | 🔎 **CE-3558** (one observation): round 4 left no hit record on the split; 14 / 16 rows ok, the belt and muzzle rows among them |

**Read-check findings** (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`): the stress courses found four undeclared cross-entity reads, declared in `BrainReads.cs` (a behaviors-lane file — [NOTE_Backend_To_Behaviors_ScenarioClock_BrainRead.md](../../blueprints/batches/NOTE_Backend_To_Behaviors_ScenarioClock_BrainRead.md) has each writer and its phase): `ScenarioClock` and `WeatherConditions` (stable: only attribute handlers / ingress / `SystemPhase.Input` / the editor UI write them), `DevicePanel` (a last-tick read: a device's own logic writes it in the device tick) and `MuzzleSweep` (written by the serial `SampleMuzzle`). A fifth — a civilian's `Demeanour` added in the frame it is read — is behaviors code and filed as **CE-3559**, not fixed. The nine `CE-3556` face-measure scenarios are red under the checks at base and are untouched.

**Rails** (each key one red-proved by a compiling mutation, then touch + rebuild): `HeartRateDeviceTests` (the type names its output; `DeviceOutputs` by the device, by a man's kit, an unknown name ⇒ false; the fake's step response vs the derived curve; a pause stands still; the ceiling 200; Real passes the axis; 0 B; the params check) · `ScenarioRulesTests.G4b_HeartRate_…` / `G4b_MuzzleSafety_…` · `EngagementFigureSystemTests.G4b_MuzzleSweep_…` (a friend in the line counts on SAFE; an enemy, a friend beyond 50 m, one outside 0.5 m do not; 0 B) · `ScenarioChecksTests.G4b_TheScriptedBody_…`. Red-proofs: the lag factor replaced by 1 ⇒ the step-response rail; `b.Max` never updated ⇒ the max-aspect rail; the kit walk disabled ⇒ the `DeviceOutputs` rail; `SameSide` dropped ⇒ the MuzzleSweep rail; the `gait` parse ignored ⇒ the gait rail.
