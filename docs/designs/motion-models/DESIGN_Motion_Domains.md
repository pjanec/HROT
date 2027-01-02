<!--STATUS
state: LIVE
updated: 2027-01-02 (§5o CE-13468 a person walks believably — civilians: human turn rate, standing is standing, eased avoidance; design, terrain) · 2027-01-01 (§5n CE-16047 a walker goes round a vehicle that stands — design; ship) · 2026-12-27 (§5m CE-18079 a long tick is integrated in substeps of at most 0.1 s — no weave at a speed-up; backend) · 2026-12-15 (§5h.2 CE-3573 / CE-3574 a dead body is no obstacle; a possessed man down ignores the operator; backend) · 2026-12-14 (§5k CE-2557 a path step held where the path leaves the mesh is taken · §5k CE-2552 the on-mesh guard never slides a walker back; behaviors, cross-lane) · 2026-11-23 (§5f CE-5052 the hull's edges are traced too; terrain, cross-lane) · 2026-11-18 (§5j CE-2450 a walker's bent step at a wall takes the path's step; backend) · 2026-11-08 (§5i CE-4345 the turn falls with speed — one steer limit, possessed and AI; backend) · 2026-10-22 (§5f.1 a corner's rise is from its own ground — the hill attack's ramp, CE-4041; behaviors, cross-lane) · 2026-10-21 (§5h.1 AQ99 C — a man down is stepped over where there is no way round; behaviors, cross-lane) · 2026-10-20 (§5h CE-2321 a man down is never pushed nor turned, R-3027 · §5g CE-3287 a wreck / a parked vehicle is never pushed · §5f CE-3286 decided and designed: the hull guard + the backing recovery, R-3025 · §5e measured) · 2026-10-16 (§5c CE-2206 a point inside the turning circle is reached · §5d CE-2211/CE-2213 the rotorcraft strike mode)
build-state: BUILT (§5f, live 2026-10-20) · BUILT (v1) — 🔒 user, 2026-10-14: "MD-A to MD-H approved"; MD-B's ownership half AMENDED the same day (R-3005, CE-3199): ONE Muscle role, MuscleGround, owns every body's position (§5a)
current-answer: ⭐ §5o (CE-13468, BUILT: the civilian gait WB-1, WB-3…WB-5, R-4485 the stander's side-step (WB-2 SUPERSEDED), the W2 wait, as built §5o.1; the flee is CE-13483) · §5m (CE-18079: a long tick — a speed-up, a slow frame — is cut into substeps of at most 0.1 s, at most 8; a structural change ends the tick's substeps) · §5h.2 (CE-3573/CE-3574: a dead body is no obstacle to a walker; a possessed man down ignores the operator, R-3128) · §5k (CE-2552: the on-mesh guard never slides a walker back along his path — the path's step) · §5j (CE-2450: a walker's give-way never walks him into a wall — the path's step) · §5i (CE-4345: a vehicle turns wider at speed) · §5h (CE-2321: a man down lies where he fell, R-3027; §5h.1 stepped over where there is no way round, AQ99 C, R-2065) · §5g (CE-3287: a wreck never moves, a vehicle not driving is never pushed, R-3026) · §5f (CE-3286: a hull never enters a building and backs out of a wall, R-3025) · §5e (its measurement) · §3 (the proposal), §4 (decisions), §5 (as-built), §5a (the ownership decision, R-3005) and §5b (the ground model's arrival and walls, CE-2198) — §1 measured ground, §2 the requirement. · §5c (a point inside the turning circle, CE-2206) · §5d (the rotorcraft strike mode, CE-2211)
stale-below: nothing.
known-rot: §5l's separate `NavLayerMask.Amphibious` layer is SUPERSEDED by ../naval/DESIGN_Vehicles_In_Water.md VW-11 (2026-12-24): an amphibian plans on the vehicle layer, which now holds the band's water; §5l's tasks A-1…A-3 are replaced by that design's §9.
  · §4 MD-B's "one ownership role per domain" is SUPERSEDED by R-3005 (one Muscle role) — the module-per-domain half stands.
  · §5f's premise "the path is kept; it was never wrong — the hull's heading was" is observed FAILING (user, 2026-11-23, CE-5048): a hull recovers, then drives almost the same way back into the building — the path itself can be the problem; an investigation is filed (CE-5048). 📐 MEASURED 2026-11-23 (terrain, CE-5052): in the Stechovice wedge the path was clear — the GUARD leaked: a recovery reversing while turning swung the long side onto a house's convex corner, which `StepBarrier` (centre, 4 corners, nose / tail) never traces; the premise stands for that case, ⇒ ✅ BUILT the same day: the guard also traces the hull's four EDGES at the new pose (§5f table, the CE-5052 row).
known-conflict: docs/designs/navig-2/Navigation_Design_v2_0.md §7.1 routes Naval / Flying as extra KinematicsMode values INSIDE CarKinematics ("impl TBD", never built); this proposal gives each domain its own module instead (MD-B) — reconcile on approval.
related-designs:
  - ../group-maneuvers/DESIGN_Combat_Realism_Pack.md — §4a OWNS the walking pack (W1–W4) that measures §5o
  - ../city-life/DESIGN_Living_City_Everyday_Calls.md — §5.3 OWNS the civilian contact rule (R-5088) §5o leaves overlap to
  - ../vehicle-tactics/DESIGN_Road_Convoy.md — OWNS the lane our own routes drive in (S-4) and how two lanes are joined at a crossing (CE-13461, §5c.1)
  - ../naval/DESIGN_Vehicles_In_Water.md — OWNS how an amphibian PLANS (on the VEHICLE layer, VW-11 — supersedes §5l's separate layer) and how MD-F is composed (CarKinematics + `HullFloat`, VW-10); and vehicle fords / brooks (CE-3837, CE-3815)
  - ../naval/DESIGN_Swimmers_On_The_Navmesh.md — the SAME principle for a man in the water (one mover size, one mesh, water a priced area); §5l here applies it to amphibians
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 OWNS moving buildings carried by a body of any domain, and the rider carry that runs after every motion module (CE-3592)
  - ../../DESIGN_Vehicle_Breaching.md — OWNS what happens at the hull guard's refusal for a PLAYER's heavy vehicle (break through weak barriers) and §7 V-1 (R-4237): the guard is blind to free walls / fences / hedges today (a panel with no building is not a closed barrier) — a HULL trace purpose makes every panel block a hull, AI included; a panel top is never a hull surface (R-4239); building breaches never open for a hull (R-3025 kept)
  - docs/blueprints/Architect_Question_99_Clearing_Demos_Person_Spacing_And_Losses.md — (behaviors) RULES §5h.1 (C: step over a man down where there is no way round) and a person's avoidance radius per type (A) — R-2065
  - docs/designs/airborne/DESIGN_Airborne_Insertion.md — OWNS two new air classes (Rope, Parachute), their models (RopeSlideModel, ParachuteModel) and the replicated Descent component that makes a Pedestrian TYPE an air body for a descent (D-1…D-3)
  - docs/designs/air-attack/DESIGN_Air_Operations.md — OWNS the aircraft route follower (AirRoute / AirPath), FixedWingModel (this file's MD-H row, now designed) and RotorcraftModel's route, tilt, take-off and landing (R-2015)
  - docs/designs/navig-2/Navigation_Design_v2_0.md — OWNS NavigationIntent, the bridge, the path providers (ground navmesh, volumetric) and layer selection; this file decides which MOTION MODEL consumes the intent
  - docs/DESIGN_Entity_Control.md — OWNS possession and manual drive (R-270, R-271 (backend): ManualDrive, KinematicsMode.Manual, FPS = possession by one station); this file makes manual drive per locomotion class (MD-D)
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h.2: round the vehicle he BOARDS (CE-13421), folded into §5n here when it is built
  - ../naval/DESIGN_Swimmers_On_The_Navmesh.md — OWNS the ships cut from the walking mesh (`HullCarveSystem`) and the swimmers' detour; §5n says why land vehicles are not cut
  - docs/DESIGN_Body_Geometry_And_Ground_Contact.md — OWNS body geometry, resting pose and the future "flight / parked motion model" (§3.1, §5); MD-G uses it
  - docs/DESIGN_Ownership_Groups_And_Grants.md — OWNS ownership groups per ROLE (R-172) and the kinematic group (R-170); R-3005: a flyer joins that one MuscleGround group (no per-domain role)
  - docs/DESIGN_World_Query_Seam.md — OWNS "every engine capability behind an interface" (R-250, R-252; §4a: controllers "are motion models — exactly what the production engine will supply"); the motion-model interface is that seam for motion
  - docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md — the first consumer: a rotorcraft on the Air domain, AI-flown and possessable
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — V5 (AI reverse) is a fix inside the ground domain's wheeled / tracked models
-->

# Motion domains — one extendable architecture for people, vehicles, aircraft, boats and amphibians

## 2. The requirement

🔒 User, `2026-10-14`: *"We will need aircraft and boats and amphibious vehicles so we should design for that early, no ad hoc exceptions,
rather initially limited but extendable architecture. Motion needs to stay on muscle node."* · *"Drone will need to be controllable also
from FPS possess mode as any possessable movable entity."* · *"We can ignore stride completely."*

🔒 User, earlier (`.dev/_DONE/modularizing/design-talk.md:171`): *"I want to have different nodes playing the Sim's role, each taking care
of different kind of entities (like aircraft flight model Sim, ground vehicle Sim, human motion Sim etc.) Actually, i want these to be
separated on a ModuleHost's Module level."* — only `GroundKinematicsModule` and `NodeRole.MuscleGround` were ever built.

## 1. What exists — measured `2026-10-14`

| fact | where |
|---|---|
| routing to motion is by COMPONENT, no motion-model seam: `VehicleState + VehicleParams + NavState` ⇒ `CarKinematicsSystem`; `CrowdAgent` ⇒ crowd; else `SimTransform + SimVelocity` ⇒ `LinearKinematicsSystem` (today: projectiles) | `CarKinematicsSystem.cs:80-90`, `LinearKinematicsSystem.cs:91-111` |
| inside CarKinematics the model is an `if`: `Pedestrian ? HumanGait : BicycleModel`, and the same `if` picks `ManualMotion.Person / .Vehicle`; 2.5-D (yaw only, no vertical control) | `CarKinematicsSystem.cs:165-195,339-389,434-436` |
| `TerrainMobility { Tracked, Wheeled, Infantry, Air, Naval }` collapses to `VehicleClass` — **Air and Naval become PersonalCar** | `SimVehicleDef.cs:3-10`, `NedTkbBuilder.cs:431-439` |
| `KinematicsMode.Crowd / Naval / Flying`, `NavAgentProfile.MobilityProfile`, `NavLayerMask.Naval / Air`: declared, never read or written in production; SimHost composes no volumetric provider | `NavigationEnums.cs:13-27`, `PathfindingSolverSystem.cs:185-192`, `SimHostNodeBootstrapper.cs:319` |
| commands Brain → Muscle: `NavigationIntent` (autonomous, Vector3 destination) and `ManualDrive { Forward, Lateral, Steer, Yaw, Gait, Seq }` (manual) — both Brain group, replicated | `NavigationComponents.cs:230-333`, `ManualDrive.cs`, `HrotOwnershipGroups.cs:45,70` |
| possession: station → `OperatorControlFrameEvent` → `PossessionSystem` (Brain) → `OperatorControl` behaviour → `NavigationIntent.Mode = Manual` + `ManualDrive` → the Muscle's Manual branch; the station knows only person vs vehicle (`FpsCameraDriver.IsVehicle`); "possessable" is no marker — any addressable, live unit | `Possession.cs:117-234`, `OperatorControlBehavior.cs:53-82`, `PossessionStation.cs:194` |
| ownership: one motion role, `MuscleGround` (kinematic group: `SimTransform, SimVelocity, VehicleState, VehicleParams, NavState, NavigationStatus, …`), granted when the template has `VehicleParametersDto` | `HrotOwnershipGroups.cs:78-123`, `NodeRole.cs:89` |
| no naval / boat / amphibious / flight code anywhere | graph + grep |

### INVENTORY — the queries run

| query | total | the set |
|---|---|---|
| `search_graph .*Kinematic.*` (Class) + grep `SimTransform` writers | 6 movers | CarKinematics (+HumanGait, BicycleModel, ManualMotion), CrowdAgentUpdate, LinearKinematics, Ballistics (gravity), EmbarkedState (passengers), DeadReckoningSync (ghosts) |
| `search_graph .*Naval.*\|.*Boat.*\|.*Ship.*\|.*Amphib.*\|.*Flight.*` (Class) | 0 | — |

## 3. The proposal

```mermaid
graph TD
  TKB["TKB: Gen.Locomotion { Class }<br/>Pedestrian · Wheeled · Tracked · Rotorcraft · FixedWing · Surface · Amphibious"]
  subgraph BRAIN["Brain (CGF) — unchanged"]
    NI["NavigationIntent (autonomous)"]
    MD["ManualDrive (possession) + Vertical axis"]
  end
  subgraph MUSCLE["Muscle node(s) — one module per DOMAIN, ONE ownership role: MuscleGround (R-3005)"]
    G["GroundMotionModule<br/>Pedestrian · Wheeled · Tracked · Amphibious"]
    A["AirMotionModule (new)<br/>Rotorcraft (v1) · FixedWing (later)"]
    N["NavalMotionModule (new, later)<br/>Surface"]
  end
  TKB -->|"which domain owns the entity"| G
  TKB --> A
  TKB --> N
  NI --> G
  NI --> A
  NI --> N
  MD --> G
  MD --> A
  MD --> N
  classDef later fill:#fff3cd,stroke:#c90
  class N later
```

*What the picture shows that prose hid: the Brain side does not change at all — one autonomous command and one manual command for every
kind of mover; the domains differ only on the Muscle, each in its own module with its own ownership role, so one SimHost can hold all
three (the default) or three nodes can each hold one — the earlier requirement.*

```mermaid
classDiagram
  class IMotionModel {
    <<new interface, Fdp.Toolkits Motion>>
    +Class : LocomotionClass
    +Autonomous(ref MotionFrame, in NavigationIntent, dt)
    +Manual(ref MotionFrame, in ManualDrive, dt)
  }
  class MotionFrame {
    <<ref struct>>
    ref SimTransform · ref SimVelocity
    the domain's state + params
    IWorldQuery world
  }
  class LocomotionDto { <<new TKB descriptor "Gen.Locomotion">> Class }
  class LocomotionClass { <<enum>> Pedestrian · Wheeled · Tracked · Rotorcraft · FixedWing · Surface · Amphibious }
  class MotionModelTable { <<new static>> Model(LocomotionClass) IMotionModel }
  class GroundMotionModule { <<existing GroundKinematicsModule, grows>> }
  class AirMotionModule { <<new>> AirMotionSystem }
  class NavalMotionModule { <<new, later>> }
  class RotorcraftModel { <<new: point mass, climb, hover, yaw>> }
  class HumanGaitModel { <<wraps HumanGait + ManualMotion.Person>> }
  class BicycleVehicleModel { <<wraps BicycleModel + ManualMotion.Vehicle>> }
  class AmphibiousModel { <<later: Bicycle on land, Boat on water, by SurfaceTypeAt>> }
  class FlightState { <<new component, MuscleGround group>> }
  class FlightParams { <<new component, from TKB>> }
  IMotionModel <|.. HumanGaitModel
  IMotionModel <|.. BicycleVehicleModel
  IMotionModel <|.. RotorcraftModel
  IMotionModel <|.. AmphibiousModel
  MotionModelTable ..> IMotionModel
  GroundMotionModule ..> MotionModelTable
  AirMotionModule ..> MotionModelTable
  NavalMotionModule ..> MotionModelTable
  RotorcraftModel ..> FlightState
  RotorcraftModel ..> FlightParams
  LocomotionDto ..> LocomotionClass
```

*What the picture shows: one interface, one table from class to model; a module per domain only SCHEDULES its classes' models. A new mover
is a new model + a table row, never a branch in someone else's system. Ground's existing `if Pedestrian` becomes two table rows.*

```mermaid
sequenceDiagram
  participant ST as FPS station
  participant PS as PossessionSystem (Brain)
  participant OC as OperatorControl behaviour (Brain)
  participant AM as AirMotionSystem (Muscle, MuscleGround owner)
  participant RM as RotorcraftModel
  ST->>PS: OperatorControlFrameEvent (the drone's control scheme: throttle, yaw, climb)
  PS->>OC: assign OperatorControl (origin Possession, the AI task pauses)
  OC->>AM: NavigationIntent.Mode = Manual + ManualDrive { Forward, Lateral, Yaw, Vertical }
  AM->>RM: Manual(frame, drive, dt)
  RM-->>AM: SimTransform, SimVelocity
  Note over AM,RM: release ⇒ Mode back to the AI's intent ⇒ Autonomous(frame, intent, dt)
```

*Possession of a drone is the existing chain; only the axes and the model differ — the same holds for a boat later.*

## 4. Decisions — 🔒 APPROVED `2026-10-14` ("MD-A to MD-H approved")

| id | question | lean | blast radius / what would change it |
|---|---|---|---|
| **MD-A** | how a type says how it moves | a TKB `Gen.Locomotion { Class }` with the 7 classes; `VehicleClass` stays as the ground preset key; the lossy `Air/Naval → PersonalCar` mapping ends | TKB data + one translator; every existing type maps 1:1 (Infantry→Pedestrian, Wheeled, Tracked) |
| **MD-B** | where each domain runs | **one module per domain** (Ground = the existing module, Air new, Naval later). ⛔ ~~and one ownership role per domain (`MuscleGround`, `MuscleAir`, `MuscleNaval`) with its own kinematic group~~ — ⭐ **AMENDED `2026-10-14` (R-3005, CE-3199): ONE Muscle role, `MuscleGround` (name kept), owns every body's position;** the domain modules all run on the node holding it (§5a) | the earlier requirement; ownership groups + node plans; ⚠ supersedes Navigation v2 §7.1's "modes inside CarKinematics" |
| **MD-C** | the seam | `IMotionModel { Autonomous, Manual }` + a class → model table; new domains use it from day one; ground's two branches become `HumanGaitModel` / `BicycleVehicleModel` in its own slice (behaviour-identical, its rails unchanged) | R-250 (engine capability behind an interface); ground refactor is a slice of its own, not a prerequisite for Air |
| **MD-D** | commands and possession | the SAME two commands for every domain: `NavigationIntent` (autonomous, already 3-D) and `ManualDrive` + a `Vertical` axis (climb / dive); the FPS station picks a control scheme by locomotion class instead of `IsVehicle`; any unit with a motion model is possessable — no marker | one wire field; R-270 unchanged |
| **MD-E** | navigation per domain | ground: the navmesh layers (as today); air: the volumetric provider (v1 straight legs between waypoints, obstacles later); naval: the `Naval` navmesh layer (already in the bake parameters); layer selection by locomotion class | Navigation v2 owns the providers |
| **MD-F** | amphibious | ONE model in the Ground domain composing the wheeled and boat integrators, regime chosen each frame by the surface below (`SurfaceTypeAt`); the entity never changes domain on entering water (no ownership move) | needs the boat integrator (Naval) first |
| **MD-G** | grounding (R-249) | each model owns its Z: ground classes clamp to the surface, air never (it lands by `BodyGeometry.RestingPose`), surface rides the water level | ⚠ measured: `GroundClampingConfig` is registered only on IG, so SimHost clamps everything today (assumed, not run) |
| **MD-H** | v1 scope ("initially limited but extendable") | the interface + table, `Gen.Locomotion`, the Air module and role, `RotorcraftModel` (the drone: point mass, hover, climb, yaw, autonomous + manual), the station's air scheme; FixedWing / Surface / Amphibious are enum values and table rows that fail loudly until built | the drone needs exactly this; nothing ground changes in v1 |

⛔ **Rejected:**
- *More `KinematicsMode` values inside CarKinematics* (Navigation v2 §7.1) — every new mover becomes a branch in a ground system, and a
  per-domain node split becomes impossible.
- *The drone's own `PointMassFlightSystem`* (FPV design, first draft) — a one-off mover beside the architecture; it becomes
  `RotorcraftModel` in the Air module.
- *Flyers on `LinearKinematicsSystem`* — that is a projectile integrator with no control, manual or autonomous.

## 5. As-built `2026-10-14` (backend, handoff B10) — and the one decision it needs

The design carries **11 classes** (§3 class diagram), **1 sequence** (possession of a drone) and the domain graph. Built: `LocomotionClass`
+ `LocomotionDto` (`Gen.Locomotion`), the `Locomotion` component (id 375) and `LocomotionTkbTranslator`, `MotionDomain` + `Locomotions`,
`IMotionModel` + `MotionFrame` + `MotionModelTable`, `AirMotionSystem` + `AirMotionModule` (SimHost and the editor's Muscle, through
`SimHostCoreLogicPack`), `RotorcraftModel` (the drone's, B11), `ManualDrive.Vertical` end to end, the station's control scheme by class.
Not built: `GroundMotionModule`'s two-model refactor (MD-H: a later slice), `NavalMotionModule`, `AmphibiousModel` (table rows that fail loudly).

| design said | built | why |
|---|---|---|
| MD-B: ~~role `MuscleAir` with its own kinematic group~~ | ✅ **as decided by R-3005: the ONE `MuscleGround` group** — `HrotOwnershipGroups.HasKinematics` also applies to a template with `Gen.Flight` (`FlightParamsDto`), and `FlightParams` / `FlightState` sit in the group beside `VehicleParams` / `VehicleState`; rail `HrotOwnershipGroupsTests.CE3199_AFlyerIsMovedByTheOneMuscleRole_…` | 📐 before: the drone had no `VehicleParametersDto`, so no group applied and its position stayed with its creator — the SimHost's air module (gated `WithOwned<SimTransform>`) would not have moved it on a split cluster. `Locomotion` stays in no group: TKB classification, provisioned on every node, never written after spawn (like identity, Ownership §1.3) |
| the station picks a scheme by locomotion class | ✅ `ControlScheme { Person, Vehicle, Rotorcraft }` from `Locomotions.Of`; rotorcraft: W/S forward, A/D sideways, mouse yaw, Space / C vertical, the camera on the body | — |
| "one wire field" (`ManualDrive.Vertical`) | ✅ on `EntityManualDrive` **and** on `ControlFrameInteractionPayload` (appended) | ⚠ the station's frame reaches the brain through the interaction union, not the ManualDrive topic — the climb axis must ride both or it never reaches the `OperatorControl` behaviour. Same field, same feature |
| `MotionModelTable` (static) | ✅ a static switch: Rotorcraft → `RotorcraftModel`; ground classes → null (CarKinematics in v1); FixedWing / Surface / Amphibious → `NotSupportedException` | MD-H's "fail loudly" |
| — | `LinearKinematicsSystem` skips a body with a `Locomotion` | it integrated EVERY `SimTransform + SimVelocity` body without `VehicleState` — a drone would have moved twice |
| — | `NedTkbBuilder.WithPhysics` states `Gen.Locomotion` (Tracked / Wheeled / Pedestrian) and — B8 (M6) — the hull's `Body.Geometry`; `MapMobility(Air / Naval)` throws; `WithFlight` states an air type | MD-A: the lossy Air / Naval → PersonalCar mapping ends |

> ⭐ **`2026-10-14` (Air Ops slice 2):** `RotorcraftModel` grew a route follower (take-off, landing on the gear, holds, eased speed,
> pitch and roll) and `MotionFrame` carries the terrain; `AirMotionSystem.RouteSource` compiles the body's `AirPath`. 📄
> `docs/designs/air-attack/DESIGN_Air_Operations.md` §5b.

> ⭐ **`2026-10-14` (Air Ops slice 4):** MD-H's **FixedWing row is built** — `FixedWingModel` (kinematic `AirPath` follower ≥ stall,
> banked from the curvature, circles at the end); `MotionModelTable.Model(FixedWing)` no longer throws (Surface / Amphibious still do).
> 📄 `docs/designs/air-attack/DESIGN_Air_Operations.md` §6a.
>
> ⭐ **`2026-10-14` (Air Ops slice 6, backend half):** the manual side of both air models. `FixedWingModel.Manual` is the mouse-aim pilot
> on the same `ManualDrive` axes: `Yaw` = the look, `Vertical` = the climb angle, `Forward` = throttle. It makes a coordinated, self-banking
> turn and cannot stall. `RotorcraftModel.Manual` keeps its direct axes and gains the route's tilt and an explicit hover hold. No wire change.
> 📄 Air Ops §6b.
>
> ⭐ **`2026-10-14` (R-3007):** `Gen.Flight` + `AccelMps2` (per type; 0 ⇒ the model's own: rotorcraft 3, plane 5) and `DetonatesOnImpact`
> (only a munition-flyer bursts on impact). Manual rotorcraft flight now eases to the axes' velocity at that rate; the plane's throttle is held.

> ⭐ **`2026-12-21` (CE-13094 part 2, backend):** MD-H's **Surface row is built** — `NavalMotionModule` / `NavalMotionSystem` / `NavalMotionModel`
> beside the air module in `SimHostCoreLogicPack`; `MotionFrame` carries the water (`Water`, `Sea`, `Time`); a `Gen.Hull` type joins the one Muscle
> role (`HasKinematics`). Only Amphibious still throws. 📄 `docs/designs/naval/DESIGN_Water_And_Boats.md` §9b.

### 5a. The ownership decision — CE-3199 ✅ DECIDED `2026-10-14` (R-3005): option (A), one Muscle role

🔒 User, `2026-10-14`: *"lets drop the whole MuscleXXX (ground, air...) and use one single Muscle role, so all positions are owned by it,
as now."* · *"keep MuscleGround so we do not need to rename"*

| option | what it is | outcome |
|---|---|---|
| ✅ **(A) one kinematic group for every mover** | `MuscleGround` is "the Muscle" (name kept); `HasKinematics` also applies to a flyer; every domain module runs on the node holding it | **chosen** — one line in the table + two members; no wire, no rename |
| (B) domain-exclusive groups (my lean) | a component in several groups whose `AppliesTo` never both hold; `MuscleAir`, `MuscleNaval` | ⛔ rejected — the per-domain node split it kept is not wanted |
| (C) an air position descriptor | a separate dtAirPos | ⛔ a new wire descriptor |

⚠ What (A) gives up, stated so nobody rebuilds it by accident: a split deployment can no longer put the air module on a node of its own —
the earlier *"different nodes … aircraft flight model Sim, ground vehicle Sim"* requirement (§2) is withdrawn for ownership. The
module-per-domain structure (MD-B's first half, MD-C's table) stands.

## 5b. The ground model: a short move ARRIVES, a hull never enters a building — `CE-2198` (`2026-10-16`, backend)

📐 Measured live (`ua-tank-corner`, behaviors' handoff): an M1 sent 37 m at its top speed ran 9 m, then 26 m past its point, into a 4-storey
block, and was lifted onto its 15 m roof. Reproduced in `CarKinematicsSystemTests.CE2198_*`: the path mode drove **440 m** on a 37 m path.

```mermaid
sequenceDiagram
    participant K as CarKinematicsSystem (the ground model)
    participant C as SpeedController (proportional, AccelGain)
    participant W as IWorldQuery
    K->>K: target speed ≤ StoppingSpeed(d) = sqrt(2 · MaxDecel · (d − v / AccelGain)) — the envelope LESS the controller's lag
    K->>C: the target speed
    C-->>K: the acceleration (it follows a braking ramp late — hence the lag term)
    K->>K: arrived (inside ArrivalRadius) ⇒ LATCHED: the end-homing never re-engages
    K->>K: homing on an end BEHIND the hull (progress ran ahead) ⇒ the crawl speed while it turns
    K->>W: the step's hull-height line (0.5 m up): Trace(Fire) — any ClosedBarrier? / a rise steeper than 1 and taller than 0.5 m?
    W-->>K: a wall ⇒ the step is not taken (speed 0)
```

*Caption:* what the picture shows that the code comments hid — the overshoot was a FEEDBACK loop, not a braking constant: the controller's lag
carried the hull past the radius, the CE-2059 end-homing re-targeted a point now behind it at a speed capped only by DISTANCE, the hull could not
turn at speed, so the distance grew and the cap rose. Three cuts, one each; and the building is a wall to the MOVER (a ground vehicle), while
the surface sampler keeps its "a unit spawned inside a footprint stands on the roof" rule for spawns.

| decision (built) | where | rejected — one line each |
|---|---|---|
| one `StoppingSpeed(params, d, v)` for the three envelopes (direct, path end, end-homing), less the lag `v / AccelGain` | `CarKinematicsSystem` | a stronger gain — changes every vehicle's feel; a fixed margin — wrong at every speed but one |
| the arrival LATCHES the end-homing (`HasArrived == 0` to home) | `SampleCustomTrajectory` | re-homing after arrival — the runaway |
| a ground vehicle never takes a step through a `ClosedBarrier` or up a wall | the write-back (beside CE-3145's "a person never steps off a ledge") | the sampler refusing the roof — it would break a unit spawned inside a footprint; static colliders for buildings — a second geometry of the same walls |

## 5c. The ground model: a point inside the turning circle is REACHED, never orbited — `CE-2206` (`2026-10-16`, backend)

📐 Measured live (`ua-javelin-lock`, behaviors' handoff): an M1 sent
2.3 m to a cover point drove a ~5 m circle round it for 60 s; the move never ended.

```mermaid
graph LR
  H["homing on the point<br/>(direct, or a path's end)"] --> Q{"the point inside<br/>a turning circle?<br/>R = WheelBase / sin MaxSteer"}
  Q -- yes --> S["drive on STRAIGHT<br/>at TurnClearanceSpeed (2 m/s)"]
  S --> Q
  Q -- no --> A["one arc of radius ≥ R<br/>reaches it — pure pursuit"]
  A --> Z["arrived"]
```

*Caption:* what the picture shows that the code hid — pure pursuit at full lock traces the hull's SMALLEST circle; a point inside it is never
on that circle, so the follower orbits for ever. Driving straight moves both circles off the point (a driver's U-turn), after which a single
arc reaches it. Neither reversing nor a looser arrival is needed.

| decision (built) | where | rejected — one line each |
|---|---|---|
| `InsideTurningCircle(params, pos, fwd, point)`: inside either circle of radius `WheelBase / sin MaxSteerAngle` (the bicycle model's, as the cornering limit uses) ⇒ head straight on at `TurnClearanceSpeed` until it is not | `CarKinematicsSystem` — Direct mode and a path's end-homing | reversing onto it — the circles mirror, a point to the side stays inside; success "as close as the circle allows" — a 2.3 m move could end ~7 m off; a loop detector — state, and it still circles once |

⭐ Rail: `CarKinematicsSystemTests.CE2206_AHullSentToAPointInsideItsTurningCircle_Arrives` (an M1 sent 2.3 m to its left, both modes:
arrives within 2.5 m, the excursion bounded) — red-proofed. Behaviors' CE-2205 (the cycle's 4 m arrival) stays: it serves that caller.

### 5c.1 Amended — the same rule for the MIDDLE of a path — `CE-13461` (`2027-01-01`, aero; the user, watching `lc-showcase-armed-response`; build-state: BUILT)

🔒 The user: *"instead of turning right on a crossroad the ambulance made 270 left turn around the center of the same crossroad (still within it)"*.

| 📐 measured (the run traced at 0.15 s) | |
|---|---|
| whose driving | HROT's own (`NavigationIntent.Mode` = `PathToPoint`), just after SUMO handed the ambulance over askew, 5 m from its lane |
| what it did | full left lock for 360° and more, progress on the path standing still (5.4 m) — five times in one run; the weaving is the same circle cut short |
| why | the path's next point lay INSIDE the hull's smallest turning circle; pure pursuit circles such a point. §5c covered only a path's end and a direct move |

| rule (`HullClearance.PastTheUnreachable`, asked by the follower AND by the rehearsal `WayOnClear`) | |
|---|---|
| when | the aim is more than 60° off the nose and inside the turning circle — ⛔ not in a tight curve being followed |
| then | follow on from the first later point of the path ONE turn reaches, within 4 turning radii, entered along the path's way |
| the way starts BEHIND it | it turns to the side the way GOES, not to the one its first metre lies on (📐 facing south, bound west: 257° to the left for 100° to the right) |
| ⛔ never passed over | a wall or water on the straight way there; a leg of the path in water or over a link (📐 `CE-3867`'s 2 m shallow strip); ⭐ anything near a RAMP (the path's own grade over 8%, from 6 m behind to 15 m past what is looked at — the farther aim off the path is off there too: a mouth is met straight) and a path on another level (1 m) — 📐 `CE-3947`: an underground garage's ramp mouth was passed over and the car drove beside it, or stuck half-way up ⇒ as before |

⭐ The second cause, the PATH itself: at a crossing our lane route ran up to the middle of the junction and back — [Road Convoy S-4](../vehicle-tactics/DESIGN_Road_Convoy.md), `RoadGraphRouter.JoinLanes`.

⭐⭐ The third, the WEAVING (*"trying to avoid something what was not standing in its way"*): the avoidance kept 2 × `AvoidanceRadius` (6 m) from the CENTRE of whatever stood near, so every service vehicle swung 5 m out at 41° round a patrol car parked in the next lane. ⇒ a vehicle's avoidance passes over what STANDS beside its way with 0.5 m to spare (a vehicle, as it is turned) or 0.7 m (a person) — `StandsBesideTheWay`, CE-6014's rule for a man down made general. What stands IN its way is braked for and gone round as before (§5f.3). ⭐ Round what stands in its way the avoidance swings it no farther than clears that (`NoWiderThanNeeded`, from 2.5 m/s on: creeping among people it gives them all the room it can; beside parked vehicles at any speed — 📐 `CE-13485`, `pl-open-lot`: a car turning into its bay was pushed off it by the one in the next): 📐 an officer 0.8 m into the lane threw the armed team's car 39° and 3.5 m out. ⚠ The spatial grid holds the ASKER too: a moving vehicle met itself among its neighbours and this limit never applied in a real run until it skipped itself — a vehicle under test needs a body (`PhysicsCollider`), as every real one has. A person WALKING (≤ 3 m/s) is passed the same way, with what he walks across the way in a second added. A vehicle COMING THE OTHER WAY on its own side is passed straight too; one that cuts across needs the room it crosses in a second (📐 1643 at 317 s swerved 4 m for a car 1 m clear in the opposite lane). ⭐ That car stood, waiting 8 s for SUMO to take it, with the 6 m/s it last had: a waiting vehicle is now at rest (`TrafficShadowFollowSystem`).

⭐⭐⭐ People standing or walking on its line are passed on ONE side by shifting the line it follows (`AsideOfPeople`), from 18 m off, smoothly, chosen by where the first stands from the PATH; the avoidance decided afresh each tick and threw the wheel from lock to lock. ⛔ Not for one who crosses BEFORE it (> 0.5 m/s across: he is waited for, CE-18127; one crossing beside it is still passed), nor where a wall, water or a standing vehicle leaves no room (the brake, as before), nor more than 3.5 m.

⭐⭐ For a BEACON people make way as it comes: civilians on their feet within 14 m of its nose and in its way step off it at once (CE-13434's 3 s of waiting is for a vehicle with none), and one who walks AWAY from its way needs no room. 📐 `tut-119`: two onlookers stood in the one free lane beside the wrecks; the ambulance braked, stood, and took that for its stand 18 m short — the medic could not get the man aboard.

⭐⭐ Off its path a vehicle aims FARTHER ahead on it (`LookaheadOffPath`: more than 1 m beside it ⇒ at least the full lookahead and 2.5 × the distance; on it the chord cap rules, CE-3029). 📐 2.5 m beside its path after going round a parked ambulance, the cap let it aim 1.5 m ahead: a point no hull turns to, and a full circle about it. ⭐ Counted from the point of the path it is BESIDE (`PathProgress.NearestAhead`), not from its progress: cutting inside a bend the progress falls behind (📐 7 m in the hospital's yard: the aim slid back, it dived at its path, over it and back, 57° and 58°; rail `CE13461_InsideTheBend_…`). ⛔ Tried and dropped: driving straight on until something is within reach — a wide slow loop. And going round somebody it is never FASTER than asked (10.5 m/s for 10).

Rails `CarKinematicsSystemTests.CE13461_*` (4 rows, 430–490° without the rule). Scenario rows: `lc-showcase-armed-response` — no circle in a junction (`flicker what: turn`), no weaving.

## 5d. The rotorcraft: a flyer that IS its warhead strikes its point — never brakes, never arrives — `CE-2211` (`2026-10-16`, behaviors, cross-lane)

📐 Measured on behaviors' rail `AirAttackNodesTests.S6e_ADroneDivesOnAFleeingTank_LeadsIt_AndHitsItFromAbove`: `RotorcraftModel`'s point move
brakes as √(2ad) and caps the descent at `ClimbMps` — right for a helicopter settling on a point, wrong for an FPV drone diving on a tank,
which slowed over a target that kept going and trailed it at 14 m height.

```mermaid
graph LR
  P["point move<br/>(NavigationIntent, a 3-D point)"] --> Q{"FlightParams.DetonatesOnImpact<br/>AND ArrivalRadius ≤ 0?"}
  Q -- "no (every other flyer)" --> B["brake √(2ad) · descent ≤ ClimbMps<br/>⇒ Arrived inside the radius"]
  Q -- "yes — strike" --> S["full speed along the line · descent up to MaxSpeedMps<br/>never Arrived: the flight ends in DroneImpactSystem's meeting"]
```

*Caption:* what the picture shows that the code hid — the drone and the helicopter share one point move, and the difference is not a
speed but whether the move is allowed to END. A radius of 0 already says "there is no arrival"; the warhead flag says "so do not slow for it".

| decision (built) | where | rejected — one line each |
|---|---|---|
| strike = `DetonatesOnImpact != 0 && ArrivalRadius <= 0` ⇒ no arrival test, no √(2ad) braking; ⭐ **CE-2213: it flies the STRAIGHT LINE to the point at its speed** — horizontal = speed × flat / distance, vertical = speed × dz / distance (clamped `−MaxSpeed … +ClimbMps`), each eased at the type's acceleration. ⛔ SUPERSEDED (CE-2211 as first built): *"full horizontal speed, vertical up to −MaxSpeed independently"* — measured live and on the real model in the rails: over an evading tank the drone could not shed its horizontal speed, overshot by 10 m and looped into the ground | `RotorcraftModel.Autonomous`, the point move | a dive-speed field on the intent — the braking was the defect, not the speed; a separate drone model — R-3005's one rotorcraft model; strike on the flag alone — a drone sent to a waypoint (radius > 0) must still arrive |

⭐ Rails: `RotorcraftModelTests.CE2211_AFlyerThatIsItsWarhead_StrikesItsPoint_ItDoesNotBrakeOrArrive` (a drone at 60 m sent to a ground point
40 m off reaches it within 4 s — the 72 m line from rest — and is not Arrived; the same body with radius 2 is still above 30 m) — red-proofed (strike off) · ⭐ `CE2213_AStrike_FliesTheLineToItsPoint_NotLevelThenDown` (at 30 m/s and 60 m, a ground point 30 m ahead: over it at 38.5 m — down the line — where CE-2211's rule is still at 52.9 m) — red-proofed (CE-2211's full horizontal). ⚠ Against a FIXED point neither rule overshoots (the one-frame cap stops the horizontal); the overshoot needs a MOVING point, which `AirAttackNodesTests`' evading and fleeing rails (on this model) red-prove. The
behaviour half: [Air Ops §9i](../air-attack/DESIGN_Air_Operations.md) D-3.

## 5e. MEASURED — a hull half inside a building, with no way out — `CE-2198`'s guard is the centre only (`CE-3286`, `2026-10-20`, backend)

📐 Measured live `2026-10-20` (`ua-tank-corner`, `ua-technical-scoot`, a 0.5 s trace of each vehicle's pose and move orders; test-town's
footprints from `test-town.world.geojson`):

```mermaid
sequenceDiagram
    participant N as VehicleFightFromCover (CGF)
    participant E as EQS FindVehicleHide
    participant K as CarKinematicsSystem (SimHost)
    N->>E: a hide near me
    E-->>N: a point width/2 + 0.5 m off the wall (VehicleFootprint: the hull parked SIDE-ON)
    N->>K: MoveTo(hide), no reverse
    K->>K: the hull arrives NOSE-FIRST — its front is half a length ahead of the centre
    K->>K: the wall guard traces the CENTRE line only ⇒ the nose enters the building, the centre stops ON the wall line
    N->>K: MoveTo(the next point — to the side or behind)
    loop every tick
      K->>K: steering turns only while moving forward (BicycleModel) ⇒ the step goes into the wall ⇒ refused, speed 0
      K->>K: the heading creeps ~1°/s (one tick's accel × dt) — the only motion left
    end
    K->>K: the watchdog replans after 2 s ⇒ a path from the same spot, again forward ⇒ held again
```

*Caption:* what the picture shows that the code hid — three separate rules each look right alone: the hide's clearance box assumes a
hull parked ALONG the wall, the follower drives to it nose-first, and the wall guard watches only the centre. Together they put the front
half of the hull inside the building, and a vehicle that can turn only while driving forward has no way out except reverse, which only the
cycle's withdrawal asks for.

| run | what the trace shows |
|---|---|
| `ua-tank-corner` (M1 preset 7.0 × 3.5 m, turn radius ~6.3 m) | hide answered at (251.2, 107.7), **2.25 m** off the L-Block's south wall (y 110); the tank drove north to it, its nose 0.2 m into the block; the next move (west, along the wall) turned it into the wall — **centre ON the wall line (249.8, 110.0), front half inside, held 37 s** (t 17–54) while four more moves were issued and one failed; freed only when the heading creep reached ~180° (parallel to the wall) |
| `ua-technical-scoot` (HMG technical) | at its hide (281.9, 227.3), 2.7 m off Block C's south face (y 230), facing NE; a scoot to (250.9, 219.9) — behind-left — turned it into the wall: **centre ON the wall (284.3, 230.0), front half inside, held 207 s to the end of the run**; the cycle then took its next hide (283.8, 228.6) as REACHED (inside the 4 m arrival radius) and sat "hidden" half inside the block |
| both | **no move asked for reverse** (the cycle allows it only on the withdrawal to the same hide, Exposure Cycle §4); the move status stayed `Running` most of the time |

| cause (measured) | where |
|---|---|
| the wall guard traces only the hull's centre at 0.5 m ⇒ the hull may stand with its centre on the wall line | `CarKinematicsSystem.cs:533-556` |
| a stopped hull cannot turn: yaw rate = speed / wheelbase × tan(steer); the guard zeroes the speed each tick | `BicycleModel.cs` |
| the hide's stand-off is width/2 + 0.5 m and its box lies length ALONG the wall — a side-on park the follower never makes | `VehicleFootprint.StandOff` / `Clear`, Exposure Cycle §3 |
| the firing-point query has no clearance check at all (a donut of points, path cost reachable within the navmesh's 2 m snap) | `VehicleTemplates.FindVehicleFiringPoint`, `DotRecastNavmeshProvider.cs:44` |
| the watchdog's replan starts from the held spot, forward again | `NavigationExecutionSystem` frustration guard |

✅ **Decided `2026-10-20` — A + B, the recovery made smart (R-3025): designed and built in §5f.**

## 5f. A hull never enters a building, and one held at a wall BACKS OUT until its way on is clear — `CE-3286` (`2026-10-20`, backend; R-3025)

🔒 User, `2026-10-20`: *"just stopping the vehicle is good but not enough, vehicle it needs to recover, so a+b, and the replan must be smart to avoid ending up in similar situation one meter away"*

### INVENTORY — the queries run

| query | total | the set |
|---|---|---|
| `search_graph` `.*(Unstick\|Recover\|KTurn\|ThreePoint\|BackUp\|Reverse\|Stuck\|Frustration\|HullClear\|Footprint\|Rollout\|Feasib).*` over `CarKinem`, `Navigation`, `Spatial`, `AI.Behaviors.Brains` | 34 | no motion-side recovery or hull clearance exists. Reused: `FrustrationTicks` (the watchdog's never-sent muscle state), `NavigationExecutionSystem`'s `IsBlocked` skip, `NavState.ReverseAllowed` / V5 reverse, `PathLookahead` + `CapLookaheadByChord`, `TrajectoryPoolManager.SampleTrajectory`. ⛔ Not reused: `VehicleFootprint` (EQS — a box at a candidate POINT, not a moving hull), `PeekAndFireNodes.Recover` (a behaviour's retry, not motion) |

```mermaid
classDiagram
  class CarKinematicsSystem {
    <<existing, grows>>
    UpdateVehicle()  «a recovering hull drives the recovery, not the path»
    FinishMove()  «the guard: HullClearance.StepBlocked, refused ⇒ pose AND heading kept»
  }
  class HullClearance {
    <<new static, CarKinem/Controllers>>
    +StepBlocked(world, from, fromFwd, to, toFwd, z, length, width, moving) bool
    +WayOnClear(world, pool, nav, params, pos, fwd, z) bool  «the rollout»
    EnterEpsilon = 1e-3
    RolloutStepM = 0.5
  }
  class HullRecovery {
    <<new static, CarKinem/Controllers>>
    +Tick(ref FrustrationTicks, ref NavState, …) RecoveryCommand
    HoldSeconds = 0.5
    SpeedMps = 2
    MaxHullLengths = 2
    MaxRecoveries = 3
  }
  class FrustrationTicks {
    <<existing, grows — appended, never sent>>
    WallHeldSeconds : float
    RecoverMetres : float
    CheckedTrajectoryId : int
    RecoverDir : sbyte  «0 · −1 back · +1 forward»
    RecoverSteer : sbyte
    Recoveries : byte
  }
  class NavigationExecutionSystem {
    <<existing, grows>>
    the watchdog skips a recovering hull «as IsBlocked»
  }
  class IWorldQuery { <<existing>> Trace(Fire) }
  class TrajectoryPoolManager { <<existing>> SampleTrajectory }
  CarKinematicsSystem ..> HullClearance
  CarKinematicsSystem ..> HullRecovery
  HullRecovery ..> HullClearance : the exit test
  HullRecovery --> FrustrationTicks : its state
  NavigationExecutionSystem ..> FrustrationTicks : RecoverDir
  HullClearance ..> IWorldQuery
  HullClearance ..> TrajectoryPoolManager
```

*Caption:* two small static helpers and six appended fields on the watchdog's own component — no new component, id or wire field. The
recovery is the watchdog's remedy for a held hull, so it lives beside the watchdog's counts.

```mermaid
sequenceDiagram
    participant W as NavigationExecutionSystem (watchdog)
    participant K as CarKinematicsSystem
    participant R as HullRecovery
    participant C as HullClearance
    K->>C: StepBlocked(this step) — the two LEADING corners and the centre, at 0.5 m
    C-->>K: a corner ENTERS a closed barrier ⇒ refused: pose and heading kept, speed 0
    K->>R: held this tick (WallHeldSeconds += dt)
    alt held ≥ 0.5 s, or a standing start whose way on is not clear
      R->>R: RecoverDir = against the held motion · RecoverSteer = the nose toward the path's aim point
      loop each tick while recovering
        K->>K: drive RecoverDir at 2 m/s on full lock (guarded the same way)
        K->>C: WayOnClear(pose) — roll the follower out along the path: pure pursuit, 0.5 m steps, the hull traced at each
        C-->>K: clear for a quarter turn + one hull length, or to the path's end ⇒ recovery ends, the path is driven on
      end
      R->>R: blocked behind, or 2 hull lengths backed ⇒ the next try steers the other way (≤ 3 tries a move)
    end
    W->>W: no counting while RecoverDir ≠ 0 · after 3 tries the held hull is the watchdog's again: replan, then FailedBlocked
    K->>K: held FORWARD with the path's end within half a hull + its radius ahead ⇒ ARRIVED (the nose is at the wall)
```

*Caption:* what the picture shows that the prose would hide — "smart" is the EXIT TEST, not the replan: the hull stops backing only when
a rollout of the very follower that will drive it (pure pursuit on the same path, the same hull, the same guard) clears the wall, so it
cannot end "in a similar situation one metre away". The path is kept; it was never wrong — the hull's heading was.

```mermaid
graph TD
  GKM["GroundKinematicsModule (SimHost, the MuscleGround owner)"]
  GKM -->|SimulationSystems, every frame| NES["NavigationExecutionSystem — the watchdog"]
  GKM -->|PostSimulationSystems, every frame, after it| CKS["CarKinematicsSystem — guard + recovery"]
  CKS --> HC["HullClearance (static)"]
  CKS --> HR["HullRecovery (static)"]
  NES -. reads RecoverDir .-> FT["FrustrationTicks (owned, never sent)"]
  HR --> FT
  CGF["CGF brain (VehicleFightFromCover, any MoveTo)"] -. NavigationIntent only — unchanged .-> NES
```

*Caption:* who runs it each frame — only the owner of the hull's position (MuscleGround, R-3005) runs both systems; a brain sends the same
`NavigationIntent` as before and never sees the recovery except as a move that arrives.

| rule | why |
|---|---|
| ⭐ the guard traces the FOUR corners and the centre, each with CE-2198's two tests: the surface under the point RISES like a wall, or its line ENTERS a closed barrier (`T > EnterEpsilon`); a point whose surface had already risen, or that started inside, may move ⭐ *(CE-3471, `2026-11-18`: OUT, never DEEPER — `HullClearance.Deepens`: a crossing at T ≤ `EnterEpsilon` blocks when the middle of the step's part inside the piece lies farther from its outline than the start. 📐 A mover held at a wall restarts from rest, its steps shrink, and a float32 coordinate lands EXACTLY on the face — the old rule read that T = 0 crossing as "already inside" and let a farm-under-fire pig walk through its 0.25 m brick wall; a point can now never pass a wall's middle)* | A: the nose stops at the wall. A hull spawned or left half inside can still leave. ⚠ AS-BUILT `2026-10-20` — deviates from the first draft ("the LEADING corners · a closed barrier", ⛔ SUPERSEDED): all four, because a tight turn swings the TAIL into a wall; and the RISE test, because the stand-in's solid block is NOT a closed barrier (`TerrainWorldQuery.IsClosedBarrier` — a blast meaning, W-7′: "a free-standing wall or a solid block is not one"). 📐 Measured: with the barrier test alone the rails' tank stood 3.5 m inside a block — the live centre was only ever stopped by CE-2198's rise test |
| ⭐ **CE-5052** (`2026-11-23`, terrain, cross-lane; user-approved) — and the hull's four EDGES at the new pose (both long sides front → rear, the nose and the tail left → right): an edge that crosses a wall panel, a closed door or a solid block taller than `VehicleMaxStepM` at `to` and did not at `from` refuses the step; an edge already crossing may move (`HullClearance.EdgeCrossesWall`, `StepBarrier`). Ramps and slabs stay the corner traces' (a 7.9 m chord over a ramp's crest would dip into it) | 📐 Live (Stechovice): a recovery reversing while turning swung an M1's long side onto a house's convex corner — ~1 m inside its left-rear quarter, between the traced corners — and held it there both ways for good (3 recoveries, `FailedBlocked`). The point traces cannot meet a corner that enters an edge between them. Rail `CE5052_APivotBesideACorner_IsRefused_ATurnBackOut_IsNot` (a block and a wall's end) |
| a refused step keeps the HEADING too | ⛔ the heading creep (~1°/s) swept corners in |
| recovery starts after **0.5 s** held, or AT ONCE on a standing start (a new path) whose way on is not clear | the second is the "smart" half: a hull parked nose to a wall backs out before it touches it |
| recovery drives against the held motion at **2 m/s** (capped by `MaxSpeedRev` when it has one) on FULL LOCK, the nose swinging toward the path's aim point | the reverse leg of a three-point turn |
| it ends when `WayOnClear` holds — a rollout of the path follower (pure pursuit at the path lookahead, 0.5 m steps, horizon a quarter turn at full lock + one hull length, or the path's end) whose every step passes the guard | ⛔ a fixed back-up distance: one metre is the "similar situation one metre away" |
| blocked behind, or **2 hull lengths** backed, ends a try; the next try steers the other way; **3 tries** a move | bounded — a box with no way out fails the move as before (`FailedBlocked`), and the behaviour chooses again |
| the watchdog does not count while `RecoverDir ≠ 0` | a recovery is not being stuck |
| held FORWARD with the path's end ahead within `Length / 2 + ArrivalRadius` ⇒ arrived | a point beside a wall is reached when the nose meets the wall (the hide at 2.25 m off a wall is 1.25 m short of a 7 m hull's centre) |
| persons are untouched | a walker has CE-2304's rule |
| ⚠ the system's shared `_crossings` list was used from `ForEachParallel` | made per-thread with the new traces (a latent race since CE-2198) |

⭐ **Live `2026-10-20` — both shoot-and-scoot demos, before and after** (a 0.5 s trace of each vehicle's pose; the hull's corners against
test-town's footprints; hulls from the live `VehicleParams`: M1 7.93 × 3.66 m, the technical 5.3 × 1.9 m):

| demo · vehicle | before (`18bd6ed48`) | after (`3fc536e33`) |
|---|---|---|
| `ua-tank-corner` · M1 | front 3.98 m inside the L-Block, stuck 13 s and 10.5 s, never reversed, 70 m driven | 0.00 m inside, never stuck, reversed on 5 samples, 67 m driven over 5 moves |
| `ua-technical-scoot` · HMG technical | 2.83 m inside Block C, held to the end of the run, 59 m driven | 0.00 m inside, never stuck, reversed on 5 samples, **158 m** driven over 15 moves — it kept shooting and scooting |
| `ua-technical-scoot` · M1, ATGM technical | — | 0.00 m inside; the ATGM technical killed early in both, as before (the demo's design ending) |

⚠ A first `ua-tank-corner` run after the fix proved nothing: a Javelin hit the tank 7 s in on its first drive (3000 → 1800), a mobility
kill (CE-2197), so it never reached the wall. The runs vary; the table's tank run is the second.

| rejected | the one fact |
|---|---|
| replan from the held pose (the watchdog's remedy) | the path from the same pose starts forward again — measured live (§5e) |
| a fixed back-up distance | the room a hull needs is its turn — a tank needs ~6.3 m of radius, a pickup less |
| a hull-sized navmesh | the navmesh is a disc (1.8 m); a 7 m box's corners are the problem |
| reverse on every behaviour move | a motion fault fixed in every behaviour |

### 5f.1 Amended — a corner's rise is from its OWN ground, never the centre's height (`CE-4041`, `2026-10-22`, behaviors — cross-lane)

📌 **Measured on `ua-hill-attack`, editor and `--mode all` alike:** every tank was HELD at the ridge's foot (y ≈ 166, slope ~0.1 m/m, a 9.8 m hull), its wall-hold timer ran, the recovery backed it out ~4.5 m and it drove into the same hold again — for minutes, no round fired. `/terrain/query` crossed nothing and `/terrain/levels` showed a smooth ramp (≤ 0.31 m/m, far under `VehicleMaxClimbSlope` 1.0). ⭐ The cause: `HullClearance.Enters` measured each CORNER's rise against the hull **centre's** height. On a slope a corner half a hull ahead stands L/2 × slope above the centre, so the moment that passed `VehicleMaxStepM` (0.5 m) the corner "rose like a wall".

| ⭐ as built | why |
|---|---|
| the rise test is `SurfaceZ(b) − SurfaceZ(a)` — the point's own ground step; the "already above" clause is gone | a corner stepping onto a solid block still rises by the block's height (⑤ in §5f holds); one already on it rises 0 and may move out (`CE3286_AHullLeftHalfInsideABlock_CanDriveOut` green) |
| the barrier trace runs at each point's OWN ground + `HullProbeM`, not the centre's height + it | at the centre's height a front corner's line on a slope runs under the slope's surface; measured on a slab ramp (a corner a step up the slab held the hull at its foot even with the rise fixed) |
| ⛔ rejected: a slope allowance on the centre-relative test | a tolerance would only move the false wall up the slope |

✅ Rail `CarKinematicsSystemTests.CE4041_AHullDrivesUpARampItCanClimb_NeverHeld` (a tank up a HEIGHT-GRID hillside, flat then 0.3 m/m — the ridge's own ground model), red with the centre-relative rise; `CarKinem` + `Terrain` rails 537/537. ⚠ On a SLAB ramp (a prism over flat ground) `SurfaceZ` hinted with the centre's height returns the ground UNDER the slab once a corner is a step above it — a hull on a built ramp steeper than StepHeight ÷ (L/2) is still not covered; the terrain uses height grids, and no scenario has such a ramp.

### 5f.2 Amended — the PATH can be wrong too: a held hull swings wide (`CE-18116`, `2026-12-30`, tutorial — cross-lane, user)

🔒 User: *"maybe the car stuck recovery code is too dumb?"* · *"fix both here"*

📌 **Measured:** `lc-showcase-square`, a police car (4.6 × 2.04 m) in a street 21.6 m wide: held at one shop corner five times in 40 s, each round about 8 s, always at (660.3, 492.6). Rebuilt as a rail: a path
0.2 to 0.8 m clear of a building's corner that turns up to 1 m early; 6 of 32 variants stood for good. ⛔ §5f's caption *"the path is kept; it was never wrong"* is SUPERSEDED for this case: the navmesh keeps a disc clear, not a hull.

```mermaid
sequenceDiagram
    participant K as CarKinematicsSystem
    participant R as HullRecovery
    participant C as HullClearance
    K->>R: held 0.5 s ⇒ Begin (full lock, or STRAIGHT when the last full-lock try was held within 0.5 m)
    loop every 0.25 m backed
      K->>R: Rewound(nav): the path progress goes back with the hull
      K->>R: FindWayOn
      R->>C: Touches (hull + 0.1 m a side)? ⇒ back further
      R->>C: WayOnClear, 3 hull lengths past the held spot: the path, then the path shifted 0.5 … 3 m to either side
      C-->>R: the least shift that is clear ⇒ WideM, until 2 hull lengths past the spot
    end
    K->>K: drives on: its aim point is shifted by WideAt until WideUntilS, then the path itself
```

*Caption:* the exit test now has a CHOICE of ways on, and judges each from where the hull really stands; before, it could only say yes or no to the one path.

| rule | why |
|---|---|
| the way on must be clear for the metres backed + **3 hull lengths** | it stopped after one aligned hull length, before the corner |
| a hull (+ 0.1 m a side) still **touching** the wall is not clear | the step guard lets a touching hull move, so the rehearsal passed through the wall it was held at |
| the **path progress goes back** by the metres backed, the watchdog's best progress with it | after 8 m of backing it aimed past the corner and cut it again |
| the rehearsal starts **from rest** | a slow hull looks nearer and steers harder than one at full speed |
| a full-lock try held within **0.5 m** does not count; the next goes **straight** and always counts | beside a wall full lock swings the hull's end into it, to either side: three tries were gone in 0.2 s |
| the shift is bound to the trajectory it was chosen on | a replanned path starts unshifted |

⚠ Not built: nothing remembers the spot across a NEW order. A box with no way out is still given up after 3 counted tries, and a behaviour that orders the same goal again starts afresh.

✅ Rail `CarKinematicsSystemTests.CE18116_ACarOnAPathTooCloseRoundACorner_SwingsWide_AndArrives` (the six that stood), red-proved: no shift ⇒ 6 of 6 red · progress not taken back ⇒ 5 · a try held at once counted ⇒ 2.

### 5f.3 Going round a parked vehicle — `CE-13369` (`2026-12-31`, tutorial; R-4465's second half, after ship's brake CE-18117)

📌 **Measured:** `ir-dispatch`: with the brake alone the called-in ambulance stops behind the police car on its stand at 146 s and stands there for good. In the open the cow nudge (CE-18059) took it on after 8 s and avoidance happened to bend it round; between house fronts nothing did.

**Reused:** the brake's scan (CE-18117), the recovery and its rehearsal (§5f, §5f.2), the sideways shift. **New:** the rehearsal sees standing vehicles, and *parked* is told from *waiting*.

```mermaid
stateDiagram-v2
    Driving --> Behind : the brake holds it behind a standing vehicle
    Behind --> Driving : the one ahead drives on
    Behind --> Behind : it is on its own drive (a queue, a barrier)
    Behind --> Search : 3 s behind a PARKED one
    Search --> Passing : a way on is clear from here
    Search --> BackingOut : none from here
    BackingOut --> Passing : clear, asked every 0.25 m
    BackingOut --> Behind : a wall or a vehicle behind it, or 2 hull lengths
    Passing --> Driving : past the parked one, tail and all
    Passing --> Behind : something new stands in the way
```

*Caption:* the one state a brain never sees is `Passing`: its move is still the same move on the same path, only shifted. After three counted tries `Behind` is final for this move.

| rule | why |
|---|---|
| **parked** = standing, and its `NavigationIntent` is none or its `NavigationStatus` is no longer in progress (or it stands for THIS vehicle: `CE-13434` below) | a car in a queue will drive on; overtaking it is wrong |
| the way on must clear the walls AND every vehicle standing within 30 m, with 0.2 m kept round each beside the hull's own 0.1 m, to where the hull is past the parked one, tail and all, and no farther | what stands beyond is met when it is met: 📌 `ir-dispatch`'s junction is full of abandoned cars, and asked for the way beyond as well the ambulance never passed the first |
| it backs **straight** first | on full lock its tail met the house front of a 10 m street and every try was spent |
| it backs into no vehicle | the wall guard knows only walls |
| while `Passing` avoidance is off, and the brake judges the two hulls as they stand (a crawl of 1 m/s while turning out, a stop when they all but touch) | bent off the rehearsed way it met what it had cleared; the lane's 1.4 m margin would hold it beside the car for good |
| the shift is up to **7 m** off the path (a wall's: 4 m) | a parked vehicle need not stand ON the path: 📌 `ir-dispatch`'s path runs in the middle of the street, the police car 2.8 m beside it, the free side 5.5 m off |
| the comfortable way (half a hull more, the way back into the lane too) first; the **tight** one only when there is no more room to back | with the tight one first it set off in a 10 m street and ended against a house |
| from the first parked vehicle on, no step of this move puts the hull into a vehicle about it, side and tail too (`Bumps`) | turning back into the lane its tail swept the parked one; the brake looks only ahead |
| the same guard for ANY vehicle steering more than 0.08 rad below 6 m/s; held so, it pulls **straight on** until its tail is clear, then turns; the next try is straight back | 📐 `ir-incident-medics`: the ambulance set off 20 cm beside an abandoned car, its tail swung into it at 3 m/s and the knock killed the man aboard. Backing does not help one that close beside |
| one ordered to ram (`RamOrder`) is not held | it is meant to touch |
| ⭐ `CE-18128`: a slower vehicle ahead, driving the same way, is followed (`FollowSpeed`) | the brake of CE-18117 saw standing vehicles only: two ambulances called in together, the second drove into the first |
| ⭐⭐ `CE-18128`: a standing vehicle is in the lane as far as its BODY reaches, turned as it stands (`ReachesAside`: its half-extent across the line + 0.2 m, never under 1.4 m) | 📐 `lc-showcase-square` in the nice city, 365 s: one stood at 45°, its centre 3.1 m off the line, its tail a metre in the lane; judged by its centre alone it was "beside the lane" and an ambulance leaving hit it at 10 m/s, 320 hp to 42, both |
| ⭐ `CE-18128`: a civilian vehicle that stands lets one coming past pass before it pulls out (`PassesFirst`) | 📐 `ir-dispatch`: the waiting ambulance pulled out in front of the second |
| ⭐⭐ `CE-18128`: the speed the give-way allows also caps the avoidance's answer (`yieldCap`) | 📐 `ir-dispatch`, 102 s: ordered to brake, the ambulance sped up from 3 to 5 m/s into the one ahead: the avoidance's push is a speed of its own. ⛔ A rule for two ways running together was built and dropped: it changed nothing in 64 geometries |
| ⭐ `CE-18128`: after 4 s of giving way it edges on at 0.5 m/s (`PatienceSeconds`, `EdgeOnMps`), slow enough that the others brake for it | 📐 `lc-showcase-square`: a police car stood 25 s at a corner for a stream of people and cars |
| ⭐⭐ `CE-18130`: a turn whose tail would swing into the wall beside the vehicle is taken gentler (half the steer, a quarter, straight on), never at a person before its nose | 📐 `lc-showcase-square`: a police car 20 cm beside a shop front stood 100 s with the street ahead of it free: every turn out and every try back ran its tail into the wall |
| ⭐⭐ `CE-18137`: a CIVILIAN vehicle that stands does not set off while somebody on his feet, not aboard, stands within its outline (`SomeoneAtIt`, 0.2 m more); a man down there does not hold it | 📐 `lc-showcase-square`: the ambulance had its casualty and drove off that instant over the paramedic at its rear doors |
| ⭐⭐ `CE-18137`: a CIVILIAN vehicle's slow turn whose side or tail would swing over a living person (0.35 m kept) is taken gentler too, as beside a wall (`SwingsOverSomeone`); no free step: it stands | 📐 the same place, 322 s: he had stepped out of the outline, the ambulance turned hard away and its tail swung over him |
| ⭐ `CE-18127`: a CIVILIAN vehicle stands for a man walking into its lane (`PersonCrossing`); one who stands is steered round as before; a combat vehicle keeps its own rule | 📐 an ambulance ran over a paramedic crossing the street |
| ⭐⭐⭐ `CE-13434`: one coming the OTHER way with its body in this lane is braked for: each stops in its half of the room (`MeetSpeed`; an overlap under 0.3 m is steered past) | nothing braked for it. 📐 the rail: two cars at 8 m/s in one lane clipped each other |
| ⭐⭐⭐ `CE-13434`: two nose to nose are no queue (`MutualBlock`): the one created later treats the other as parked and goes round; the other keeps its place (`LeavesItRoom`) and tries itself after 20 s | each was "on its own drive", so both waited for good (📌 the user: *"never get free"*). 📐 in a 10 m street the one that waited crept after the other and took its room |
| ⭐⭐ `CE-13434`: a DAMAGED vehicle with nobody aboard is parked, whatever order it still holds (`LeftDamaged`) | 📐 `tut-119` (drone's note): the pickup that had rammed the other car, its driver out, still held its move; the loaded ambulance waited behind it as behind a queue, for good. ⛔ Not empty seats alone: most vehicles carry no modelled crew |
| ⭐⭐⭐ `CE-13438`: a try to back out (or pull out) stands for a living person within 2.5 m in its way, no enemy, and is given up after 8 s; on the way round a parked one it stops short of a man who stands there (`StandsInTheWay`) | 📐 the user's run, 357–360 s: an ambulance backing at 2 m/s killed the paramedic who followed it. The tries looked at walls and vehicles only, and `Passing` has no avoidance |
| ⭐⭐⭐ `CE-13454`: a CIVILIAN vehicle slows for a living person who stands or lies in its path too, arriving as well as backing (`StandsInTheWay`): slow enough for the avoidance to take it round him; no room: it stands 3 m short, after 4 s edges on, never nearer than 0.8 m | 📐 ship's `pl-witness`, 105 s: an emergency vehicle driving in ran over an onlooker; the rail: in an 8 m street at 10 m/s the avoidance alone drove over him |
| ⭐⭐⭐ `CE-13434`: a civilian vehicle held 6 s by PEOPLE standing in its way goes round them as round a parked car (they are boxes in the rehearsal), backing out first if it must; a turn that can only swing over somebody is backed out of too | 📐 drone's T119: a house on its right, onlookers about it, the goal behind on the left: the way out is backwards first, and it never tried |
| ⭐⭐⭐ `CE-13434`: after 3 s a CIVILIAN who stands within 1.6 m beside or 5 m before such a waiting vehicle steps straight aside (`StepsAside`, 1.2 m/s); not one who treats somebody, phones, has his hands up, sits, is down or wounded; no soldier | people who never move box it in for good |
| ⭐⭐ `CE-13434`: one that has used up its three tries and stood 20 s since reports `FailedBlocked` (`HasTriedItAll`), so the run or the HQ learns of it; one that only waits has tried nothing and waits on | 📐 T119: 100 s at speed 0, its move "in progress" |
| the nudge is for **animals only** | a car is not pushed aside |
| no way: it stays behind the parked one | ⛔ never a push |

⚠ Not covered: the traffic simulation's own cars carry no `VehicleParams`, so neither the brake nor this sees them; a parked vehicle standing on the move's end point is never passed (there is nothing past it to reach).

✅ Rails `CarKinematicsSystemTests.CE13369_*` (11): setting off beside a parked car, six streets from 24 m down to 8 m, one with no room, one queue, one shut farther on, and `ir-dispatch` as it stood; nine red-proofs.

## 5g. A wreck never moves, and a vehicle that is not driving is never pushed — `CE-3287` (`2026-10-20`, backend; R-3026)

🔒 User, `2026-10-20`: *"I have seen destroyed vehicle still moving, maybe being pushed by people coming close"* · *"parked vehicles should not be pushed either"*

📐 Measured (rail `CE3287_*`, red before): one man standing 4 m from a destroyed M1 with no move pushed it **~10 m**. `RVOAvoidance.ApplyAvoidance`
returns the wanted velocity PLUS a push — a separation inside 2 × `AvoidanceRadius` (10 m for the tank) and a repulsion from anyone closing — and
`CarKinematicsSystem` applied it with a wanted velocity of zero; nothing in the ground model read `Health`. The route is not the cause: a running move
is ended at death on the brain (CE-3091, `LocomotionDispatcherSystem` ⇒ `OnExit` ⇒ intent `None`).

```mermaid
sequenceDiagram
    participant K as CarKinematicsSystem (a vehicle's tick)
    participant L as CombatLife
    participant A as RVOAvoidance
    K->>L: IsDestroyed(hull)? (Health ≤ 0, read where Health is registered)
    alt a wreck
      K->>K: wanted speed 0 · no recovery (§5f) · no avoidance — it brakes and stays
    else wanted speed 0 (parked, arrived, held)
      K->>K: no avoidance — it stays where it is
    else driving
      K->>A: ApplyAvoidance(wanted velocity, neighbours) — it steers round others, as before
    end
```

*Caption:* what the picture shows — avoidance is a DRIVER's act: it bends a vehicle's own motion round others. A vehicle with no motion of its own has
nothing to bend, and a person walks round it (a person's avoidance is untouched — it sees the vehicle as a neighbour).

| rule | why |
|---|---|
| a destroyed hull (`CombatLife.IsDestroyed`) is driven at speed 0 and takes no recovery try | a wreck has no driver; belt and braces with CE-3091 (a move the brain has not ended yet) |
| a vehicle whose wanted speed is 0 gets no avoidance push | 🔒 "parked vehicles should not be pushed either" |
| a driving vehicle avoids as before | `System_AvoidanceMovesVehicle`, the RVO rails |
| persons unchanged | crowds still part; a person steps round a vehicle — ⚠ except a man DOWN, §5h (CE-2321) |

| rejected | the one fact |
|---|---|
| strip the push inside `RVOAvoidance` | it is shared by persons, who must keep parting |
| read `CanMove` instead of `Health` | `ActorCapabilityState` is the brain's group (`HrotOwnershipGroups.cs:54`); `Health` is the one the presentation already reads for a wreck (`IsDestroyed`) |

### 5g.1 A walker held up HEAD-ON steps aside — `CE-18078` (`2026-12-27`, backend; as-built)

⚠ The row above (*"a person steps round a vehicle"*) was **false head-on**: `RVOAvoidance` bends the wanted velocity by a lateral bias SCALED BY HIS OWN SPEED, and
its time-to-collision test reads that speed too — held up dead on a body, both fall to zero, the repulsion cancels his drive, nothing chooses a side, and he stands.
📌 `fl-napalm-strike` on the 1 m terrain (CE-11123): his path ran exactly through a parked car's centre and he stood at it for 90 s; on the old 10 m grid his path was
snapped 0.3 m off the line and he slid past (the probe: 0.3 m off ⇒ passes, dead on ⇒ stalls 1.45 m short).

| rule (`RVOAvoidance.ApplyAvoidance`, `byIntent` — set for a **Pedestrian** only) | why |
|---|---|
| when almost nothing of the result is left along the way he WANTS to go (< ¼ of his wanted speed) and a body is ahead, he steps SIDEWAYS at his wanted speed; his path takes him on once clear | a man walks round what blocks him; vehicles as before |
| the side: the way he is already stepping (> `SideStepKeepMps` 0.2 m/s) · else away from the body · dead on (≤ `HeadOnDeadBandM` 5 cm) his right | a side re-chosen from his position flipped each time he crossed the line — he wobbled ±0.2 m for 10 s; deterministic |

| rejected | the one fact |
|---|---|
| judge the time-to-collision by his WANTED velocity | the repulsion then always fires and outweighs the bias: the 0.3 m-off cases stalled too |
| a 0.5 m dead band (always right) | a file of men 0.45 m to his right — he stepped INTO them (`CE2304_*` went red) |
| move the scenario's car off his line | the defect is the walker's: any path through a body's centre stalls |

✅ Rail `CarKinematicsSystemTests.CE18078_AWalkerWalksRoundAParkedCar_EvenDeadOnHisLine` (dead on, ±0.3 m; red-proved) · `fl-napalm-strike` PASS (burned at 81 s).

## 5h. A man down lies where he fell — `CE-2321` (`2026-10-20`, backend; R-3027)

🔒 User, live, `2026-10-20`: *"Lying incapacitated one should stay on the ground until dragged by someone, and not turning."* · 🔒 *"fix CE-2321 the
same way"* (as §5g).

📐 The same cause as §5g, on a person: `RVOAvoidance` adds a push to a body with a wanted velocity of zero, and `HumanGait.Integrate` turns him to
face that push — so a lying body slid and turned away from whoever came close. `Injury.cs` assumed a stripped `CanMove` stops him: it stops his
BRAIN, not the ground model.

```mermaid
sequenceDiagram
    participant K as CarKinematicsSystem (a person's tick)
    participant I as Injury
    participant A as RVOAvoidance
    K->>I: IsInTheFight(man)? (dead or incapacitated ⇒ no · read where Health is registered)
    alt down
      K->>K: wanted speed 0 · no aim or look turn · no avoidance — no push, so no turn
    else in the fight
      K->>A: ApplyAvoidance — he steps aside as before
    end
    Note over K: carried or dragged he is embarked (IsEmbarkedTag) — not driven here at all
```

*Caption:* what the picture shows — the man down is skipped as a MOVER only; as a NEIGHBOUR he stays in the grid, so others still walk round him,
and the only way he moves is the carry (`CE-2152`), which this system never drives.

| rule | rail (`CarKinematicsSystemTests`) |
|---|---|
| a man dead or incapacitated (`!Injury.IsInTheFight`) is neither pushed nor turned; the same man fit is (the control) | `CE2321_AManDown_IsNotPushedNorTurned_ByAManBesideHim` |
| he does not walk a move his brain has not ended yet (CE-3091's belt and braces) | `CE2321_AManDown_DoesNotWalkTheMoveHeStillHas` |
| a walker still steps round him, and does not push him | `CE2321_AWalker_StillStepsRoundAManDown` |

| rejected | the one fact |
|---|---|
| take him out of the spatial grid | then walkers would walk over him |
| strip the push inside `RVOAvoidance` | shared with every standing person, who must keep parting |
| ⏭ an operator possessing a man down (`KinematicsMode.Manual`) | not changed here — the possession path reads its own drive; not reported |

### 5h.1 …and is stepped over where there is no way round him — AQ99 C (`2026-10-21`, behaviors — cross-lane; R-2065)

🔒 User, `2026-10-21`: *"Aq99 Approved. You build it."* — AQ99 C: *a man down is walked round where there is room (R-3027) and stepped
over where there is not.* 📐 `bc-room-clear`: one body 0.9 m inside room A's door walled it off for every man behind him.

```mermaid
sequenceDiagram
    participant K as CarKinematicsSystem (a walker's tick)
    participant A as ApplyCollisionAvoidance
    participant N as INavmeshProvider (ManualMotion.IsOnMesh)
    K->>A: neighbours in reach
    loop each neighbour
      alt a PERSON, not in the fight (Injury.IsInTheFight false)
        A->>N: NoWayRound — the strip beside him, across the walker's way: ±½ shell and ±1 shell on the mesh?
        alt neither side holds it (a doorway, a narrow corridor)
          A->>A: skip him — stepped over
        else a side holds it (or no navmesh on this host)
          A->>A: keep him — walked round (R-3027)
        end
      else anyone else
        A->>A: keep (as before)
      end
    end
```

*Caption:* what the picture shows — the man down stays a NEIGHBOUR by default (§5h's rule is untouched); only the geometry around HIM,
read on the walker's own layer, can take him out of one walker's avoidance, and a host with no navmesh never does.

| rule | rail (`CarKinematicsSystemTests`) |
|---|---|
| a corridor whose walkable strip (±0.3 m) cannot hold a soldier's shell (0.6 m) beside the body: the walker steps over him and passes | `AQ99C_AManDown_IsSteppedOver_OnlyWhereThereIsNoWayRound(0.3, over)` |
| a 4 m corridor: he still walks round (never within 0.3 m), the body never pushed | `AQ99C_…(2.0, round)` · `CE2321_AWalker_StillStepsRoundAManDown` (no navmesh) unchanged |

| rejected | the one fact |
|---|---|
| skip every man down as a neighbour (built once, reverted) | contradicts R-3027 — in the open he is walked round |
| step over when the bent step leaves the mesh (`KeepOnNavmesh` clamped) | a body ahead mostly repels the walker BACKWARDS, on the mesh — the clamp never fires and he stalls |



### 5h.2 A DEAD body is no obstacle; a man down ignores the operator — `CE-3573` · `CE-3574` (`2026-12-15`, backend; R-3128)

🔒 User, `2026-12-15`: *"the dead bodies should not be considered movement obstacles, they are now blocking the movement of soldiers, in narrow places this creates congestion; also a dead body can stioll moved when possessed by player"*.

| | as built |
|---|---|
| ⭐ a walker and a DEAD body | `ApplyCollisionAvoidance` skips a dead PERSON (`Injury.StateOf == Dead`) as a walker's neighbour — he walks straight over it, room or not. ⛔ SUPERSEDED for the dead: §5h's "others still walk round him" and §5h.1's "walked round where there is room". ⭐ A man down and ALIVE (incapacitated) keeps §5h / §5h.1. Vehicles keep CE-6014 (swerve only when he lies in the hull's way); an animal's body is not a person and is unchanged |
| ⭐ a POSSESSED man down | the Manual branch now applies §5h's rule first: a person or an animal down (dead or incapacitated) ignores the operator's axes — no move, no turn. 📌 The branch ran before the down test, so a player could walk a dead man |
| rails | `CarKinematicsSystemTests.CE3573_AWalker_WalksStraightOverADeadBody` · `CE3574_APossessedManDown_IgnoresTheOperator` (dead / incapacitated / fit control) — both red-proved; `CE2321_AWalker_StillStepsRoundAManDown` and `AQ99C_…` now use an incapacitated man |

## 5i. A vehicle turns WIDER at speed — one steer limit, possessed and AI alike — `CE-4345` (`2026-11-08`, backend)

🔒 User report `2026-11-08`: a possessed technical / tank turned as tightly at speed as at a crawl.

```mermaid
graph TD
  MM["ManualMotion.Vehicle (possessed: wheel slew + throttle)"] --> BI["BicycleModel.Integrate (THE ground integrator)"]
  AI["CarKinematicsSystem.UpdateVehicle (pure pursuit + cornering speed)"] --> BI
  RC["CarKinematicsSystem.DriveRecovery (CE-3286)"] --> BI
  BI --> SL["BicycleModel.SteerLimit(v, L, a_lat, δmax) = min(δmax, atan(a·L / v²))"]
  AI --> CS["BicycleModel.MaxCorneringSpeed(δ, L, a_lat) = √(a·L / |tan δ|) — the inverse"]
```
*What it shows:* the possessed drive had its OWN copy of the integrator (no lateral limit); the AI capped only its target SPEED from the
wheel angle, so it slewed to full lock at speed and braked afterwards. Now all three go through one integrator that clamps the wheel.

| decision | why |
|---|---|
| the wheel held to `SteerLimit` at the step's speed ⇒ radius `L / tan δ ≥ v² / MaxLatAccel` | the type's existing `MaxLatAccel` (TKB / presets) is the grip; 0 = no limit (old behaviour) |
| `ManualMotion.Vehicle` integrates through `BicycleModel.Integrate` | one motion model — the duplicate yaw/position step is gone (same speed clamp, same order) |
| the AI's cornering cap uses the same relation (`tan`, it used `sin`) | the AI's target speed and the integrator's wheel limit agree, so the AI's equilibrium is not clipped |

Rails: `CarKinematicsSystemTests.CE4345_APossessedVehicle_TurnsWiderAtSpeed_*` and `CE4345_AnAiVehicle_TurnsWiderAtSpeed_*` (red with the
limit disabled). ⚠ A TRACKED hull (a tank) still uses the bicycle geometry; a pivot turn at standstill is not modelled — not asked.


## 5j. A walker's give-way never walks him into a wall — he takes his path's step — `CE-2450` (`2026-11-18`, backend)

📌 Behaviors' note (`NOTE_Behaviors_To_Backend_Person_Held_On_A_Short_Path`, measured in `pc-defend-house`): a rifleman 0.38 m off his planned path, beside
a wall, stood still for minutes — `VehicleState.Speed` 0 with acceleration asked on every sample, turning on the spot, `FailedBlocked` every ~4 s and the
posture re-sending the move — while his neighbour walked 14 m through the same house.

```mermaid
sequenceDiagram
  participant K as CarKinematicsSystem (a person's tick)
  participant A as avoidance
  participant T as terrain trace (closed barriers)
  K->>A: desired = the path's velocity
  A-->>K: bent (a neighbour pushes him toward the wall)
  K->>K: step from the BENT velocity (HumanGait)
  K->>T: does the bent step cross a closed barrier?
  alt it does (CE-2450)
    K->>K: step again from the PATH's velocity · the step is no longer "bent"
  end
  K->>K: FinishMove — a still-bent step is traced again (CE-2304 N3) and refused at a wall
```

*Caption:* what the picture shows that the prose hid — ⛔ before, the ONLY answer to a bent step at a wall was the refusal (`FinishMove`), so a neighbour
that kept pushing kept him standing; ⭐ now the path's step comes first, as CE-6014 already does for a hull (`docs/DESIGN_Vehicle_Breaching.md` §7.8).

| rule | why |
|---|---|
| ⭐ a person's bent step that crosses a closed barrier is replaced by the path's step for that tick | the hull's rule (CE-6014), one shape for both movers; ⛔ the give-way is dropped only when it would walk him into a wall |
| ⭐ ONE barrier trace (`CrossesClosedBarrier`) serves the retry and the final refusal | ⛔ not a second copy of the trace |
| the final refusal stays (a path step that itself crosses is still held) | CE-2304 N3's guarantee is untouched: a walker is never pushed through a wall |
| ⭐ CE-13469 (`2027-01-02`) — a man with NO path of his own has no path step: his fallback was the nudge's speed running out, and the final refusal did not see it (`bent` was already false) | 📐 `lc-showcase-dog-attack`: a passer-by standing in a shop, nudged by another, braked 1.1 → 0.3 m/s OUT through the side wall. Now he stops at it (`CE13469_AStandingManNudgedAtAWall_NeverCoastsThroughIt`) |

Rail: `CarKinematicsSystemTests.CE2450_AWalkerAvoidanceBendsIntoAWall_TakesHisPathsStep_AndWalksOn` (📐 red before: −0.23 m along his path after 10 s;
CE-2304's two wall rails unchanged).

## 5k. The on-mesh guard never slides a walker back along his path — he takes his path's step — `CE-2552` (`2026-12-14`, behaviors, cross-lane)

📌 Measured in `pc-defend-house` (behaviors, a debug-API probe every 0.25 s plus a temporary trace in the person step): three of Red Squad 1's four men
never reached their posts upstairs in OBJ. Two riflemen walking up its 1 m stair side by side (0.3 m apart, mirror-image about its centre line) were
pushed apart by avoidance, each bent step left the stair's narrow walkable strip, and the on-mesh guard (CE-2304, `ManualMotion.KeepOnNavmesh`) SLID each
back to the mesh's nearest point — their own path corner behind them, (117.15, 156.90) and its mirror — every other tick, for the whole run; the third
queued behind them. With the guard off, all three climbed in 8 s.

```mermaid
sequenceDiagram
  participant K as CarKinematicsSystem (a person's tick)
  participant A as avoidance
  participant G as on-mesh guard (KeepOnNavmesh)
  K->>A: desired = the path's velocity
  A-->>K: bent (a neighbour beside him)
  K->>K: step from the BENT velocity
  K->>G: is the bent step on the walkable mesh?
  G-->>K: off it - slid to the mesh's nearest point
  alt the slide makes no way along his path, the bent step did (CE-2552)
    K->>K: step again from the PATH's velocity (PathStep, CE-2450's rule)
    K->>G: the path step too
    G-->>K: kept, unless that would slide it back as well
    alt held, and his path's target is off the mesh at his height (CE-2557)
      K->>K: the path step as it is (the path leaves the query's floor)
    end
  end
```

*Caption:* what the picture shows that the prose hid — on a narrow strip the guard's "slide" is not sideways but BACK to the path's last corner, so the
guard itself undid every step; ⭐ the path step is the same give-way drop CE-2450 makes for a wall (one `PathStep`, shared).

| rule | why |
|---|---|
| ⭐ only when the guard's slide makes NO WAY along the path while the bent step did | ⛔ tried and dropped: the path step for EVERY bent step leaving the mesh, and holding a bent step where he was — each turned `village-street-mg-flank` / `pc-corridor-fight` red (squads in the open walk differently) |
| ⭐ ONE `PathStep` serves CE-2450 and CE-2552 | ⛔ not a second copy of the path-step integration |
| the path step is guarded too, but never slid back | it follows the corridor; a slide back is the failure being fixed |
| ⭐ CE-2557 — a path step the guard would HOLD (no slide in reach) is taken as it is only when his path's TARGET point is off the mesh at his height | 📐 `bt-window-duel`: House A's path leaves the stair over its SIDE at (108.3, 101.85, z 0.6) onto the floor 0.4 m below; the query at z 0.57 finds no floor there, so every step was held and the window man stood at speed 3 for the rest of the run (at base, before CE-2552, at the stair's top corner). ⛔ any held path step (tried): on CE-2552's strip it walked the men off it, out to y ±0.8 |

Rail: `CarKinematicsSystemTests.CE2552_TwoWalkersSideBySideOnANarrowStrip_BothWalkOn` (🔴 red with the slid-back test off: 0.12 m along the path in 10 s;
CE-2304's and CE-2450's rails unchanged). 📐 `pc-defend-house`: all four of Red Squad 1 at their posts by ~20 s (the Leader and two riflemen on the roof, one
on the first floor). ⭐ CE-2557 rail: `CarKinematicsSystemTests.CE2557_AWalkerWhosePathLeavesTheMesh_WalksOnWhileBent` (🔴 red with CE-2552's `< 0`: stops at 2.00 m, where
the mesh ends).

## 5l. Planning an AMPHIBIAN's way — one mesh over ground and water *(DESIGN, `2026-12-23`, backend; CE-3815)*

⛔ **SUPERSEDED `2026-12-24` by [DESIGN_Vehicles_In_Water.md](../naval/DESIGN_Vehicles_In_Water.md)** (VW-10, VW-11, §9): the principle stands (one mesh, the water a priced area),
but the mesh is the existing VEHICLE layer once it holds the band's water (fords, CE-3837) — no `Amphibious` layer; the motion is CarKinematics + `HullFloat`.
The text below is the earlier proposal — do not build from it.

🔒 User, `2026-12-23`: *"one more case, amphibious vehicle. How can we handle that? What nav mesh will this use?"* · *"yes, file it so it is part of some described
design"*. ⭐ MD-F above owns how it MOVES (one Ground-domain model, wheeled on land, boat afloat, by `SurfaceTypeAt`); this section owns how it PLANS.

| ⭐ the decision | |
|---|---|
| ONE layer, `NavLayerMask.Amphibious` (new), baked with the vehicle's mover size (radius ≈ 2.5 m — the larger of vehicle 1.8 / small craft 2.5; a vehicle's slope) over the GROUND **and** the WATER together | an amphibian is one mover with one size ⇒ one mesh (a Recast mesh is one mover size: `RecastNavmeshBaker.cs:60-112`) |
| the water is an AREA priced by how much slower it is afloat (≈ ×3–5, from its TKB land vs water speeds) | the existing per-area pricing (`DoorAwareQueryFilter`, `NavDoorways.cs:505-560`: woods, trenches, minefields) — ONE search picks where to enter and leave the water |
| the banks: a steep bank is cut by the bake's slope limit ⇒ the search finds the gentle places to drive in / out; water too shallow to float is just ground to it | the real crossing behaviour, free from the bake |
| baked ONLY when the scenario holds an amphibious type (as `Naval` / `Ship` are baked only where there is water) | one more full layer is not free |

```mermaid
graph TD
    RF[RecastNavmeshFactory] -->|today| INF[Infantry]
    RF -->|today| VEH[Vehicle r 1.8]
    RF -->|today| NAV[Naval r 2.5 / Ship r 6.0]
    RF -->|NEW, only with an amphibious type| AMP[Amphibious r 2.5: ground + water area]
    PS[PathfindingSolverSystem] -->|NavLayerSelection: Amphibious class| AMP
    AMP -.->|motion| MDF[MD-F model: wheeled on land, boat afloat]
    classDef new fill:#dfd,stroke:#090
    AMP:::new
```
*What the picture shows that prose hid: no seam — the amphibian never plans on two meshes; the motion model's land/water switch (MD-F) is separate from
the plan and needs nothing from it but the path.*

Rejected — one line each: **vehicle + naval meshes joined at the bank** — the swimmer's blind seam again (DESIGN_Swimmers §1), crossing points found by
hand · **the naval layer alone** — it has no ground: the amphibian could never leave the water.

| ⛔ open before READY-TO-BUILD | |
|---|---|
| ⛔ the water-to-bank step inside the bake's climb limit (the water SURFACE vs the bank's ground) — not measured | decides whether ANY bank is drivable |
| ⛔ the TKB land / water speeds of the amphibious types we ship (which types are `Amphibious` at all) | sets the area price |
| ⛔ MD-F's motion model — not built (`IMotionModel.cs:64-88` fails loudly) | the plan is useless until it moves |

| tasks *(to be broken out into tracked items)* | proof |
|---|---|
| A-1 the `Amphibious` layer bake (gated on the scenario's types) + `NavLayerSelection` for the class | rail: a path road → river → far bank in ONE query, entering and leaving at the gentle banks |
| A-2 MD-F's motion model | rail: it floats and drives by the surface below |
| A-3 a scenario `amph-river-crossing` | F: across the river and up the far bank; R: never up a cliff bank, never sinks in water it can float on |

## 5m. A long tick is integrated in SUBSTEPS — a body keeps its line and its speed at any speed-up — `CE-18079` (`2026-12-27`, backend)

📌 Tutorial T62 (`tut-62-the-big-map`, [NOTE](../../blueprints/batches/NOTE_Tutorial_To_Backend_Slow_At_Eight_Times.md)): at 8× a tank made 5.3 m/s of 10 with ±3 m/s
sideways, a man 3.4 of 6; boats were unaffected.

```mermaid
sequenceDiagram
    participant C as MasterSyncController
    participant K as CarKinematicsSystem
    participant U as UpdateVehicle (per body)
    participant O as UpdateVehicleOnce / Core
    C->>K: Execute(dt = wall frame x time scale, uncapped)
    K->>U: each body (serial, or ParallelEntities MoveJob)
    U->>U: n = MotionSubsteps(dt) = ceil(dt / 0.1), at most 8, 1 in a crossing
    loop i < n
        U->>O: step h = dt / n (pursuit, aim, avoidance, integrate, FinishMove)
        O-->>U: t_lastSubstep set? (crossing begun, aboard changed, momentum dropped, contact breach)
        U->>U: set: stop, the change lands after the phase
    end
```
*What the picture shows that prose hid: the step every follower is tuned for is now bounded inside the motion model, while the SIM step stays dynamic
(the user's no-fixed-step rule, D-3); and the one exit from the loop — a structural change the body cannot see until the phase ends.*

```mermaid
classDiagram
    class CarKinematicsSystem {
        +MaxMotionStepSeconds = 0.1
        +MaxMotionSubsteps = 8
        +MotionSubsteps(dt) int
        -t_lastSubstep [ThreadStatic]
        -UpdateVehicle(dt)
        -UpdateVehicleOnce(h)
        -UpdateVehicleCore(h)
    }
    class PointMass {
        +MaxSubstep = 1/240
        +Step(dt)
    }
    note for PointMass "EXISTING precedent: RK4 in fixed substeps over any dynamic dt"
```
*The same pattern as the existing `PointMass` (devices B2-2): fixed substeps inside a model over the dynamic tick, never a second integrator.*

| claim the design rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| the sim step at 8× is the wall frame × 8, uncapped | ✅ `MasterSyncController.cs:223` (`elapsedSeconds * _timeScale`, `UpdateContinuous` adds it as is) | ✅ `DESIGN_Threaded_Work_Inventory.md` D-3 withdrawn: a dynamic step, never a fixed one |
| the followers weave from a 0.4 s step | ✅ measured (rail before the fix): tank 3 m off its path 10 → 5.49 m/s at 0.4 s, 4.57 at 0.8 s; man 6 → 5.43, 2.24; on the path itself no error at any step | ⛔ searched `docs/`, no design names a step bound for the ground followers |
| ≤ 0.2 s is stable | ✅ measured: both hold speed and line at 0.1 and 0.2 s ⇒ 0.1 s is half the stable step | — |
| the proven solution | substeps inside the model — the physics-engine pattern; here `PointMass.cs:20` (1/240 s RK4) | ✅ devices B2-2; `UX/Design_Question_30` C: *"a large dt is a classic source of integrator/nav breakage"* |
| the regression runs are unchanged | ✅ they step 1/60 (`DESIGN_Scenario_Regression` §RH-3, `StepBy(1/60)`) ⇒ n = 1, byte-identical | — |
| substeps are parallel-safe | ✅ a body writes only itself; neighbours are read from the tick-start view (N-15); structural writes are deferred, so `t_lastSubstep` ends the loop at the first | ✅ CLAUDE.md per-entity rule |

| rejected | the one fact |
|---|---|
| a look-ahead that grows with dt | two followers (pursuit, a walker's `HumanGait.Aim`) plus the door funnel and avoidance each need their own rule, and the turn-first speed factor still slows a man — four tunings that drift |
| a fixed sim step / capping dt | ⛔ the user's D-3: it spirals or falls behind real time under overload |
| substep only the integrator | the aim and the cornering speed are computed from the tick-start pose — the overshoot is in the aim, not the integration |

**Bounds.** At most 8 substeps: a tick longer than 0.8 s takes longer substeps (cost bounded, never a spiral). A body in a crossing (climb, ladder, lift) keeps one
step — its own model owns its pace. A substep that begins a crossing, boards or leaves a frame, drops `FrameMomentum` or breaches on contact ends the tick's
substeps (the rest of that tick's motion is skipped; the next tick carries on). Rails: `CarKinematicsSystemTests.CE18079_*` (red-proved: no substeps ⇒ the
measured weave; 0 extra allocation per frame).

## 5n. A walker goes round a vehicle that stands — `CE-16047` (`2027-01-01`, ship; build-state: BUILT)

📐 **Measured** (`hv-squad-rear-ramp`, live): a squad ordered on past the Puma it got out of 30 s before walks through the hull (132 s, 140 s). A live vehicle is not in the walking mesh (`StaticObstacleBake` cuts placed
obstacle entities only), and a walker's avoidance keeps off its MIDDLE (`ApplyCollisionAvoidance`: a point), so along a 7 m hull he cuts the corners or crosses it.

**INVENTORY** (`search_graph` Class `.*(Obstacle|Avoidance|Detour|Clearance|PersonalSpace).*` and `.*(Carv|VesselBox|SlowHull|ParkedVehicle).*`, then grep; coverage cannot be checked through the CLI):

| exists | what it does | here |
|---|---|---|
| `CarKinematicsSystem.Vessels` (`VesselBoxes`) | ship outlines, filled once per tick in the serial pre-pass, read by every swimmer | ⭐ the same table type, a second one: standing land vehicles |
| `BoardingDoors.NextRound` (CE-13421) | the shortest way round one box; keeps itself, remembers nothing | ⭐ the steer |
| `EmbarkNodes` → `BoardingDoors.RoundHull` | the same, for the one vehicle he boards | ⭐ retired: the walker does it for every vehicle (one implementation, ruling 9) |
| `HullCarveSystem` | slow SHIPS cut from the infantry mesh every 20 s, about 40 ms and 34 MB a refresh | ⛔ not for land (WR-1) |
| `NoWayRound` | is there walkable mesh beside an obstacle | ⭐ which way round is open |

```mermaid
classDiagram
  class CarKinematicsSystem { <<exists>> +Vessels : VesselBoxes ; +Standing : VesselBoxes  NEW }
  class VesselBoxes { <<exists>> +Fill(water) ; +FillStanding(world)  NEW }
  class HullRound { <<NEW, from BoardingDoors>> +Steer(boxes, here, z, path, ground) bool ; +Next(from, goal, half, corners, shut) Vector2 }
  class BoardingDoors { <<exists>> -RoundHull  retired }
  CarKinematicsSystem --> VesselBoxes : fills once per tick, serial
  CarKinematicsSystem --> HullRound : each walker, each tick
  BoardingDoors ..> HullRound : moved there
```
*What the picture shows: one table, one steer, one caller; boarding loses its own.*

```mermaid
sequenceDiagram
  participant P as pre-pass (serial)
  participant W as a walker's step (parallel)
  participant H as HullRound
  P->>P: Standing = land vehicles under 0.6 m/s, with no deck
  W->>W: the next corner of his path (HumanGait.Aim)
  loop the nearest box across that leg
    W->>H: Steer(standing hulls, here, his path's next 30 m)
    H-->>W: that corner, or the hull's corner to go by
  end
  W->>W: heading there, then avoidance as today
```
*What the picture shows: his path stays what it was; only the point he heads for now moves aside.*

```mermaid
graph TD
  G[GroundKinematicsModule] --> C[CarKinematicsSystem, Simulation, every node that moves people]
  C --> A[pre-pass: Vessels, Standing]
  A --> B[per-entity phase: walkers read Standing]
  E[EmbarkNodes, the brain] -. no longer steers .-> B
  classDef dead stroke-dasharray: 4 4
```
*What the picture shows: it runs where people are moved, so a host cannot lack it.*

| id | decision | rejected: the one fact against it |
|---|---|---|
| **WR-1** | steer him at the walker, from a table of standing hulls | cutting them from the mesh: 20 s late for a car that just parked, and a city's standing traffic changes the cut at every refresh |
| **WR-2** | a hull counts while it stands (under 0.6 m/s, `VehicleStandingMps`); a moving one stays avoidance's | sweeping moving hulls: a walker would turn back from every passing car |
| **WR-3** | ⛔ not a vehicle with a deck or a cabin men walk in (its walls and its way aboard are its own, CE-3607), nor the one that carries him | its outline covers the ramp he is to walk up |
| **WR-4** | a goal INSIDE the outline (a door, a seat, a body under it) is walked to as today | he would circle it |
| **WR-5** | each side of the hull is walked 1.05 m off where that is open (walkable, no other hull within 0.25 m), 0.45 m off where it is not (between two parked cars), and is shut where a wall stands up to it; every way shut ⇒ as today | he would press against a wall for good (a car parked at a house) |
| **WR-7** | he turns off when his path enters the hull within 6 m, and aims past it at the path's own next corner, never at the spot where the line leaves the hull | that spot moves with a man who has no path but a line: he would change sides |
| **WR-8** | a squad's place (wedge, line) inside a standing hull files its man on the lead's trail, as one in the water does (CE-6617) | 📐 a section formed up behind its Puma: two places lay in the hull and two men walked into it |
| **WR-9** | each walker looks at the hulls within 25 m only | 📐 300 walkers among 200 cars, Debug, one thread: over the whole table 12.4 ms a tick, over these 4.0, with no hull 2.5; at 30 m spacing 2.6 against 1.4; 0 B |
| **WR-10** | an aircraft ON THE GROUND too, by its BODY: as wide as its wheels or skids, from the tail to 1.5 m ahead of the foremost one; not one with a ramp or a deck | its type's width: a rotor disc of 10 m, and its doors lie inside |
| **WR-11** *(CE-13470, `2027-01-02`)* | hulls a man cannot pass between (each grown by 0.25 m they overlap: a crash, a bumper-to-bumper queue; at most 6) are ONE obstacle: the shortest way over the corners of all of them (`HullRound.RoundGroup`) | 📐 `lc-showcase-traffic-accident`: round one the short way led into the other and back: two bearers with a dying man stood 200 s where the two wrecks touch |
| **WR-6** | ⛔ personal space, the frustration watchdog and `AllowReplan` untouched (R-4473) | |

⚠ **Blast radius: every walker near a parked vehicle** — boarding, cover behind cars, crowds, patrols. ⇒ acceptance: `hv-squad-rear-ramp`'s hull rows to the end of the run · NEW `wk-round-parked-cars` (a man past one car, a squad past a
truck, a car at a wall with one way closed, a car with both) · the 3 boarding scenarios of CE-13421 · `uf-car-shootout`, `fl-napalm-strike`, `s6-*`, `lc-showcase-square` · strict parallel, threads 1 / 4 / 8 · **0 B and its time per
tick measured with the city's walkers** · smoke.


## 5o. A person walks believably — standing is standing, a walker turns at a human rate, avoidance bends his way and never spins him — `CE-13468` (`2027-01-02`, terrain; build-state: BUILT)

📐 **Measured** — the user watching `lc-showcase-city-life` / `lc-showcase-crowd-panic` live (*"overall the civilian movement is looking quite bad and unbelievable"*); unreal-ig on the wire: of 360 steps of 24 park people, 14 move > 120° off their heading, 47 creep at 0.02–0.3 m/s, 54 swing 25–90° in 0.5 s, 24 jump > 90° in 0.5 s. ⭐ The instrument — the walking realism pack W1–W4 (`"realism": "walking"`, [Combat_Realism_Pack §4a](../group-maneuvers/DESIGN_Combat_Realism_Pack.md)) — is red on all four rows in both showcases (first breaks: W1 2 s, W2 8.5 s, W3 2.25 s, W4 2.75 s). A per-tick trace (`HROT_GAIT_TRACE`, temporary) of the four first breakers names each cause:

| row | the trace (`lc-showcase-city-life`) | cause | code |
|---|---|---|---|
| W1 backwards | Park crowd 10: heading −65°, moving along (−1, 0.3) — 135° off — at 0.8 → 0.4 m/s, flag `SHORT` | a CIVILIAN's move ending within 1.5 m takes the soldier's step-into-cover gait (W-14f, CE-2528): facing kept, he backs | `CarKinematicsSystem` `shortStep` |
| W2 creep | Park crowd 5: target 0, speed 0.22 → 0.01 m/s over 2 s; an avoidance blip (4.9 m/s for one tick) kicks it to 0.35 again | stopping is the PROPORTIONAL controller's exponential tail (`SpeedController`); re-kicked by avoidance on a standing man | `SpeedController.CalculateAcceleration` with target 0 |
| W3 snap | Park crowd 13: walking 1.4 m/s, avoidance's result jumps from (−0.8, −1.2) to (3.5, 4.9) in one tick; he turns 6° a tick → 110° in 0.5 s | `RVOAvoidance` has no memory (a repulsion 10 / (d + 0.1) — 6 m/s at 1.5 m — switched on and off by a time-to-collision test) and the gait turns at 360°/s | `RVOAvoidance.ApplyAvoidance`, `HumanGait.TurnRate` |
| W4 spin | Park crowd 28: target 0, avoidance (1.2, 4.7) every other tick; heading 178° → 88° in 0.5 s | a STANDING man is steered by another's approach and turns to face the push (Motion_Domains 5g: kept "so standing people keep parting") | `ApplyCollisionAvoidance` for a person with no wanted speed |

**INVENTORY** (`search_graph` Class `.*(Rvo|Orca|Avoid|Steer|Crowd|NavAgent|Locomot|Pedestrian).*` → 76: the walker's avoidance is `RVOAvoidance` (CarKinem); `DotRecastDtCrowdProvider` / `CrowdAgentUpdateSystem` are constructed by tests only (no Hrot registration — grep `new CarKinematicsSystem` / `CrowdAgentUpdateSystem(`); `OrcaCrowd` lives in SumoSharp only; `CrowdSystem` is the civilian BRAIN's crowd, not motion). Every AI walker moves in `CarKinematicsSystem.UpdateVehicleCore` (the trace: 4 788 person ticks, none through the manual path). Coverage cannot be checked through the CLI.

**Claim table**

| claim | code (how it is) | design (how it was meant) |
|---|---|---|
| the proven solution is crowd steering with a turn-rate limit, smoothed steering and stop hysteresis (Reynolds' steering behaviours; ORCA / social forces with a velocity filter; DetourCrowd's `dtCrowdAgent` integrates a smoothed `dvel` and clamps acceleration) — we ADAPT it: keep `RVOAvoidance` (soldiers, vehicles, every rail built on it), and for a CIVILIAN add the filter, the limit and the hysteresis around it | `RVOAvoidance.cs:1-152` (a force sum, no state) | ⛔ searched Motion_Domains / Civilians / Everyday_Calls: no threshold, hysteresis or human turn limit is designed (the numbers are the handoff's) |
| a person turns at 360°/s | `HumanGait.cs:25` `TurnRate = 2π` | R-247; W-14c "an about-face in 0.5 s" — ⭐ kept for soldiers (ruled); a civilian turns at `CivilianTurnRate` |
| a short move is backed into | `CarKinematicsSystem.cs` `shortStep` (CE-2528) | W-14f: a step into cover keeps the facing — a SOLDIER's rule; ⛔ searched: no civilian design asks for it |
| a standing man is pushed by avoidance | `CarKinematicsSystem.cs` `avoidanceVelocity = … ApplyCollisionAvoidance(…)` for every person | 5g: kept "shared with every standing person, who must keep parting" — ⭐ for a civilian the CONTACT rule now keeps bodies apart (R-5088, Everyday_Calls §5.3) |
| stopping decays proportionally | `SpeedController` (gain × error, clamped) | "he stops within a step" (`HumanGait.StopDecel` doc) — not met by the tail |

**Decisions (civilians only — a body with `CivilianState`; soldiers keep today's gait, R-247 / W-14 untouched):**

| # | rule | value | why |
|---|---|---|---|
| WB-1 | a civilian turns at most `HumanGait.CivilianTurnRate` — walking or standing | 150°/s | ≤ 75° in 0.5 s (W3 < 90°), ≤ 180°/s standing (W4); a human's relaxed turn is ~90–180°/s |
| ~~WB-2~~ | ⛔ SUPERSEDED by R-4485 (§5o.1): a standing civilian side-steps out of a comer's line, facing kept | — | was: not steered by avoidance |
| WB-3 | a civilian stopping stops: target 0 and speed under `StopSnapMps` ⇒ 0 | 0.3 m/s | the controller's tail is creep (W2) |
| WB-4 | a walking civilian's avoided velocity is never faster than his wanted speed, and eases toward the new one (`AvoidEaseSeconds`) from the velocity he had | τ 0.3 s | a 6 m/s kick is not a human dodge; the ease is the filter every crowd steerer has (W3) |
| WB-5 | a civilian's short move more than 90° behind him is turned into and walked, not backed | 90° | the soldier's step into cover is not a civilian's shuffle (W1) |
| WB-6 | the panic flee (row ⑤) | measured after WB-1…5 | the milling may be the avoidance above; the flee goal is the brain's (Civilians §5e) |

```mermaid
classDiagram
  class CarKinematicsSystem { <<exists, CarKinem/Systems>> -UpdateVehicleCore() ; -ApplyCollisionAvoidance() ; civilian gates WB-4 WB-5, R-4485 Coming / AcrossTheComer NEW }
  class HumanGait { <<exists, CarKinem/Controllers>> +TurnRate 2pi ; +CivilianTurnRate NEW ; +StopSnapMps NEW ; +AvoidEaseSeconds NEW ; +Integrate(…, turnRate) CHANGED }
  class RVOAvoidance { <<exists, CarKinem/Avoidance>> +ApplyAvoidance() unchanged }
  class CivilianState { <<exists, Civilians>> the marker }
  CarKinematicsSystem --> HumanGait : person step
  CarKinematicsSystem --> RVOAvoidance : walking only, civilian eased
  CarKinematicsSystem ..> CivilianState : who is a civilian
```
*What the picture shows: nothing new is a component or a system — four constants and three gates in the one walker step; `RVOAvoidance` stays as every other caller has it.*

```mermaid
sequenceDiagram
  participant K as CarKinematicsSystem (per walker, parallel)
  participant A as RVOAvoidance
  participant G as HumanGait
  K->>K: targetSpeed, desired (path, short step WB-5)
  alt civilian and targetSpeed == 0 (R-4485, was WB-2)
    K->>A: ApplyAvoidance(0, only COMERS)
    A-->>K: dodge
    K->>K: dodge and not 0.7 m off the comer's line: side-step across it, 0.8 m/s, facing gait (AcrossTheComer)
  else walking
    K->>A: ApplyAvoidance(desired, neighbours)
    A-->>K: avoided
    K->>K: civilian: cap at wanted speed, ease from last velocity (WB-4)
  end
  K->>G: Integrate(turnRate = civilian ? CivilianTurnRate : TurnRate)
  K->>K: civilian, target 0, speed < StopSnapMps ⇒ 0 (WB-3)
  K->>K: contact push (R-5088), FinishMove
```
*What the picture shows: the order of the gates inside one step — the ease uses the velocity he left the last tick with (the tick-start view), so the parallel step reads nothing another writes.*

```mermaid
flowchart LR
  GKM[GroundKinematicsModule registers CarKinematicsSystem] -->|PostSimulation, every tick| CKS[CarKinematicsSystem.Execute]
  CKS -->|ParallelEntities MoveJob| UV[UpdateVehicleCore per walker]
  UV --> HG[HumanGait.Integrate]
  UV --> RVO[RVOAvoidance.ApplyAvoidance]
  CDT[DotRecastDtCrowdProvider / CrowdAgentUpdateSystem]:::dead
  classDef dead stroke:#c00,stroke-dasharray:4
```
*What the picture shows: who calls the walker step each frame; the dtCrowd path (red, dashed) is built but no host registers it — not this fix's seam.*

### 5o.1 As built — `CE-13468` (`2027-01-02`, terrain) — WB-1…WB-5; WB-6 not built

| rule | as built | rail (`CarKinematicsSystemTests`) |
|---|---|---|
| WB-1 | as designed: `HumanGait.CivilianTurnRate`, a `turnRate` parameter on `Integrate` / `FacingTurn` / `IntegrateFacing`. ⚠ **except while he steps out of a vehicle's way** (`CE-13434` step-aside): the full `TurnRate` — with 150°/s and WB-3 the ambulance passed 4 cm from an onlooker (`CE13434_BoxedIn`, floor 5 cm, kept) | `CE13468_ACivilianTurnsAtAHumanRate…`; `CE13434_BoxedIn` |
| ~~WB-2~~ | ⛔ **SUPERSEDED by R-4485** (the user, `2027-01-02`: *"People are not static pillars … The erratic turning was wrong, not avoidance"*) — was: a standing civilian ignores other people. **Now:** he yields to whoever is COMING at him (`Coming`: a person or animal above `StopSnapMps`, a vehicle above 0.1 m/s; never one who only stands — bodies are the contact rule's) by a SIDE-STEP across the nearest comer's line (`AcrossTheComer`), at `StandAsideMps` 0.8 m/s in the facing gait (no turn), until he stands `ClearOfLineM` 0.7 m off that line — one step per pass; the comer gone, the avoidance's time-to-collision gate ends the step and WB-3 stands him. A vehicle that waited for him keeps CE-13434's step-aside. | `R4485_AManStandingInAPassage…` (the 1.5 m passage, DONE WHEN ⑥) — red with the side-step off (1.94 m, pushed) |
| WB-3 | as designed (`StopSnapMps`) | `CE13468_ACivilianStopping…` |
| WB-4 | as designed (cap, ease τ 0.3 s), plus: on an eased tick the speed follows the eased velocity within his accel limits, not through the proportional controller — the two lags in series made a ~7 s one | `CE13468_AWalkingCivilian…` |
| WB-5 | as designed (the short step only within 90° of his facing) | `CE13468_ACivilianDoesNotBack…` |

⭐ A consequence of WB-2 (and of R-4485: only a COMER moves a stander): two standing strangers do not push apart; `CE13408`'s stranger control is a man walking past.

⭐ **The coordinator's answers (`STEER_Coordinator_To_Terrain_CE13468_Answers`, built `8fa1e9cc98`):** W2 counts only a walker FREE to stand — the gait cue's word `"free": true` (nobody within `ContactDistanceM`); a person in a crush may shuffle. A civilian whose dodge the on-mesh guard turned into a slide along a wall turns to the slide at his rate (no rail: a rail world cannot hold him on the mesh — the guard checks only BENT steps, so an unbent step toward the wall leaves it and he is never guarded again; ⛔ a finding, reported). A stopped walker starts from the raw dodge, his accel the ramp (`5cd33977da`).

Diagrams: the module diagram matches; the class and sequence diagrams match but for the two ⚠ rows (`ApplyCollisionAvoidance` is still called for a standing civilian, with the filter).

**Scenarios (`2027-01-02`, on the as-built):**

| scenario | result |
|---|---|
| `lc-showcase-city-life` | W1 W3 W4 pass · ⛔ **W2 red** (13.5 s, Park crowd 5) — every other row passes |
| `lc-showcase-crowd-panic` | W1 W3 W4 pass · ⛔ **W2 red** (4.25 s, Concertgoer 58) — every other row passes |
| `lc-street-talk`, `lc-street-argument`, `s6-street-fight`, `s6-street-fight-patrol`, `s6-crowd-panic` | pass (`s6-crowd-at-a-gate` does not exist) |
| `lc-park-benches-mini` | ⛔ **2 rows red, pass at base `c819639089`**: "one person on place 1 of the bench at y=43" (22 s) and "they run from the benches" — not attributed to one rule (below) |

⭐ **W2 — the WAIT (as built `321c57bc1c`, terrain):** the creep was not the raw dodge but the EASE averaging a dodge that flips ±1 m/s sideways every tick into a ~0.2 m/s press into bodies (📐 rail: a 0.9 m gap between standers, 0.19 m/s for 7 s). Walking (his last velocity ≥ `StopSnapMps`), he stops when the eased dodge falls under `StopSnapMps`; stopped, he sets off straight on when the dodge's forward part reaches it, else toward the un-eased dodge, which the gait turns him to first — a flipping dodge never stays within 30° of him, so he stands. Rail `CE13468_AWalkerWhoseWayIsShut_Waits_NeverCreeps` (shut: waits; one man ahead: walks round) — red with the wait off (6.17 s of creep).

**Scenarios after the wait (`2027-01-02`):**

| scenario | W1 | W2 | W3 | W4 | other |
|---|---|---|---|---|---|
| `lc-showcase-city-life` | ✅ | ⛔ 31.75 s (was 13.5 s), Park crowd 4 | ✅ | ✅ | ✅ |
| `lc-showcase-crowd-panic` | ⛔ 88.5 s, Concertgoer 128 | ⛔ 13.25 s, Concertgoer 195 | ✅ | ✅ | ⛔ R5 |
| `lc-park-benches-mini` | — | — | — | — | ⛔ place 1 at y=43 (20.5 s), one talks at a time (19.75 s), they run from the benches |

⛔ **OPEN — what is left, each traced (`HROT_GAIT_TRACE`):**
- **W2 on a SHORT step among others** (city-life Park crowd 4, crowd-panic Concertgoer 195 in the east-gate jam): the short step (under 1.5 m, the facing gait — no turn-first) with a flipping dodge shuffles at 0.05–0.08 m/s. In the crowd-panic jam this is the JAM R2 asks for: a real crush at a gate shuffles. ⇒ a question: does W2 hold inside a crush (a person with others in body contact), or only for a person free to stand?
- **W1 on a KEPT step** (Concertgoer 128, 88.5 s): the dodge bends him into a wall (heading −133°); the navmesh guard slides the step east along it (CE-2450 / CE-2557) and the written velocity is the slide — he slides sideways, facing the wall. ⇒ a question: a civilian whose dodge would walk him into a wall turns to the slide, or stands?
- **R5 (the flee)**: reworded to SD-3's own measure (clear of the blast, 55 m of the 60 m goal; "+50 m" fails a man who started 17 m from it and obeyed SD-3) — still red; the panic brain (`CivilianBehavior` Flee / `ClearOfBlast`, not this gait) is where it is decided. Bench walkers after a shot: target 3.5 m/s, moved 0 m, then walk off at 1 m/s — at base too.
- **bench place 1**: Park walker E side-steps ALONG the bench line through B seated on place 1 (0.31 m apart; the contact push, 0.4 m, does not part them) — the seat approach (CE-13406), not the gait.

The W rows were not re-run at base: this section's measurement (above) had them red there.
