<!--STATUS
state: LIVE
updated: 2026-11-28 (devices SD-S2b: the battery is ONE DroneBattery, drained airborne, frozen in pause — §2 decisions, §6) · 2026-11-16
build-state: BUILT — the Muscle half (§6, backend B11; owned by MuscleGround, R-3005) and the Brain half as AirAttack's Dive profile (Air Operations §9i, 2026-10-16); realistic terminal guidance §5e (MC-4a, 2026-11-16)
current-answer: §2 classes, §3 sequences, §4 who runs it, §5 rails, §6 as-built — §1 is the measured ground.
stale-below: nothing.
known-rot: none (the first draft's PointMassFlightSystem and Stride registration are in §HISTORY).
known-conflict: none. ⚠ §2's FpvAttackNodes / FpvAttackParams / FpvAttackState are SUPERSEDED by B5 (R-2015): the drone's attack is AirAttack's Dive profile (DESIGN_Air_Operations.md §7); the phases and DroneTargetDecision carry over.
related-designs:
  - ../naval/DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS the attack boat: the same "body that is its warhead" on the water (DESIGN, 2026-12-24)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS the same "body that is its warhead" under water: a torpedo, an attack drone (DESIGN, 2026-12-24)
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — §14 (R-4423): the dive gains a bearing, an aim part and an arrival time; DroneAttackPlan chooses them (DW-19)
  - ../modern-front/DESIGN_Trench_Fighting.md — trench fighting: TrenchClear / TrenchDefend, the hand-held jammer and direction finding
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — §4c-3 the netted road (CE-13021): a terrain net the FPV's impact arm is caught by (`IWorldQuery.FlyerCaught`)
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — the drone war's named behaviours (DroneRecon / DroneFpvHunt / DroneBomberRaid, ShelterFromAir revised, SkyWatch, the kill chain); names the drones' behaviours over this file's airframe, Dive and HoverDrop
  - ../modern-front/PLAN_Modern_Front.md — the modern-front programme; MF-2's kill chain tasks this drone
  - ../training/DESIGN_Drone_Operator_Training.md — OWNS drone operator training: in-flight MALFUNCTIONS injected on the drone (DroneFaults, §10) and the ATTI mode + wind it needs (DT-0)
  - ../devices/DESIGN_Simulated_Devices.md — §3.13c (SD-S2, READY-TO-BUILD): ONE `DroneBattery` the AI timers read (D-108), `DroneLink` (range + this design's jamming), `RemotePilot` with a failsafe, and the trainee's ground station that flies a drone
  - docs/OVERVIEW_Rules_And_Demos.md — the INDEX of the rules and demos built across the behaviour designs (rule → what implements it → demo); this design OWNS the rows that cite it
  - docs/DESIGN_Map_3D_Mode.md — §6n draws the drone in the 3-D map: a quadcopter sized from its flight body, four rotors spinning
  - docs/designs/air-attack/DESIGN_Air_Operations.md — OWNS the drone's ATTACK now: AirAttack's Dive profile (B5, R-2015) replaces §2's FpvAttackNodes; this file keeps the Muscle half
  - docs/designs/motion-models/DESIGN_Motion_Domains.md — OWNS how the drone moves: RotorcraftModel in the AirMotionModule (on the MuscleGround node, R-3005), autonomous AND manual (FPS possession)
  - docs/designs/vehicle-tactics/DESIGN_Motorcycle.md — OWNS the bike's break against the drone (MC-4) and the dash (MC-3); its MV-1 asked for §5e
  - docs/designs/vehicle-tactics/DESIGN_Urban_Armour_Tactics.md — the PROGRAMME (item M7, decision D-E)
  - docs/DESIGN_Operations_Behaviour_Catalogue.md — OWNS R-263 D2 ("point-mass flight + acoustic signature + battery … follow a planned 3d path and … attack autonomously") and AIR-1…AIR-4; this file is AIR-2's first slice (FPV: search, select, pursue, dive)
  - docs/designs/vehicle-tactics/DESIGN_Armour_Hit_Model.md — the drone detonates through that chain; its dive arrives from above ⇒ the Top face
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — the target's reaction (AirThreat, ShelterFromAir) and the danger of a drone (§2)
  - docs/DESIGN_Thermal_And_Acoustic_Sensing.md — OWNS heard contacts and sound classes; §2 adds Rotor (7)
  - docs/designs/navig-2/Navigation_Design_v2_0.md — OWNS NavigationIntent and the volumetric path provider; v1 flies straight legs between waypoints, no 3-D path planning
-->

# FPV drone — a small attack copter that flies a 3-D route, finds a target, and dives on its roof

**Item:** M7. **Decision applied:** D-E (a minimal FPV drone in this programme). **Scope v1:** a scenario-placed drone with its own
behaviour: fly the route → search → select → pursue → dive → detonate. Reconnaissance drones, loitering munitions, launch from an operator,
jamming and the full 3-D route type are later (R-263, catalogue AIR-1…AIR-4).

## 1. What exists — measured `2026-10-14`

| fact | where |
|---|---|
| no drone in code; air types (UH-60 400, F-16 401, C-130 402) are data only, with no kinematics and no behaviour; air TKB ids 403–499 free | `NedTkbCatalog.cs:284-330`, `TkbEntityTypes.cs` |
| entity routing to motion is by COMPONENT today (no motion-model seam): `VehicleState + VehicleParams + NavState` ⇒ CarKinematics; `CrowdAgent` ⇒ crowd; else `SimTransform + SimVelocity` ⇒ `LinearKinematicsSystem` (projectiles) — the seam is Motion Domains (MD-C) | `LinearKinematicsSystem.cs:91-111`, `GroundKinematicsModule.cs:88-102` |
| `NavigationIntent { Mode, Flags, MaxReplans, ReverseAllowed, Vector3 FinalDestination (Z carried), TargetSpeed, … }` is replicated Brain → Muscle and written by `MoveToExecutor`; the bridge skips an entity with no `NavState` unless it is `PathToPoint` | `NavigationComponents.cs:230-260`, `NavigationIntentBridgeSystem.cs:134-169` |
| `KinematicsMode.Flying = 7` declared, read by nothing; a volumetric provider exists but SimHost never passes it | `NavigationEnums.cs:23`, `SimHostNodeBootstrapper.cs:319` |
| sight works in 3-D (`LosStrategies.cs:211-233`), but `VisionBroadphase.Select` drops a target at the observer's exact X/Y (2-D epsilon), so hearing drops it too | `VisionBroadphase.cs:86-87` |
| hearing is 3-D; a source slower than 0.5 m/s is silent (a hovering drone would be); no rotor class (class 7 free) | `SoundEmissionSystem.cs:24-69`, `SignaturesDto.cs:84-93` |
| `DetonationNotification` may be published by anything; `DamageCalculationSystem` (direct) and `AreaEffectSystem` (warhead area) consume it; a kill goes through `DamageAssessedEvent` → `HealthApplicationSystem` on the `Health` owner | `DetonationNotification.cs:24`, `HealthApplicationSystem.cs:88` |
| turret elevation limits are enforced (`OutOfArc`); hit spread is horizontal; a target with no collider is a 0.3 m circle | `TurretSlew.cs:23-25`, `HitModel.cs:29,75-80` |
| R-136: entity state has two legal sources, the TKB or a published TransientLocal descriptor | `RULINGS.md` R-136 |

### INVENTORY — the queries run

| query | total | the set |
|---|---|---|
| `search_graph .*Drone.*\|.*Uav.*\|.*Flight.*\|.*Flying.*` (Class) | 0 relevant (1 hit: `FlightRecorderExample`) | — |
| `search_code Drone` (docs + code) | design mentions only (catalogue, Add Entity Picker `AboveLevel`) | — |
| grep `KinematicsMode.Flying` readers | 0 | — |

⇒ nothing to reuse for flight itself; everything else (motion integration, the intent on the wire, sensing, the damage chain, the threat
ranking) exists and is reused.

## 2. Classes

```mermaid
classDiagram
  class LocomotionDto { <<new TKB "Gen.Locomotion" — Motion Domains MD-A>> Class = Rotorcraft }
  class FlightParamsDto {
    <<new TKB descriptor "Gen.Flight">>
    MaxSpeedMps = 30
    ClimbMps = 8
    TurnRateDeg = 120
    EnduranceSeconds = 600
    ContactRadiusM = 0.8
  }
  class FlightParams { <<new ECS component, from the TKB, every node>> copy of FlightParamsDto }
  class FlightState { <<new ECS component, MuscleGround group>> Airborne · VerticalSpeed }
  class IMotionModel { <<new interface — Motion Domains MD-C>> Autonomous(frame, intent, dt) · Manual(frame, drive, dt) }
  class RotorcraftModel {
    <<new IMotionModel — Motion Domains MD-H>>
    Autonomous: turn ≤ TurnRateDeg, climb ≤ ClimbMps toward FinalDestination
    Manual: ManualDrive Forward · Lateral · Yaw · Vertical
    hover · a dead rotorcraft falls
  }
  class AirMotionModule { <<new — on the MuscleGround node>> AirMotionSystem: MotionModelTable → RotorcraftModel }
  class DroneImpactSystem {
    <<new, Muscle, AirMotionModule, after AirMotionSystem>>
    swept segment vs terrain and colliders
    publishes DetonationNotification, then kills the drone
  }
  class FpvAttackNodes { <<new static, Hrot.AI.Behaviors/Brains>> +FpvAttack(ref Params, ref State, self, world) NodeStatus }
  class FpvAttackParams {
    <<new ParamsDto>>
    W1 · W2 · W3 · W4 : Vector3  «the route, v1»
    SearchCentre · SearchRadius
    CruiseAltitudeM = 60
    SearchSpeed = 15 · AttackSpeed = 30
    DiveAngleDeg = 60
  }
  class FpvAttackState {
    <<new working state>>
    Phase : Route | Search | Pursue | Dive | Spent
    int Leg
    Entity Target
    double FlightStartedAt  «the battery»
  }
  class DroneTargetDecision { <<new utility decision>> freshness × my warhead's effectiveness × IsVehicle }
  class LocomotionMoveTo { <<existing>> Issue a 3-D point }
  class VisionBroadphase { <<existing, grows>> 3-D epsilon }
  class SoundEmissionSystem { <<existing, grows>> a flyer is audible while airborne }
  IMotionModel <|.. RotorcraftModel
  AirMotionModule ..> RotorcraftModel
  RotorcraftModel ..> FlightParams
  RotorcraftModel ..> FlightState
  RotorcraftModel ..> NavigationIntent
  RotorcraftModel ..> ManualDrive
  LocomotionDto ..> AirMotionModule : Class selects the domain
  DroneImpactSystem --> DetonationNotification
  FpvAttackNodes ..> FpvAttackParams
  FpvAttackNodes ..> FpvAttackState
  FpvAttackNodes ..> LocomotionMoveTo
  FpvAttackNodes ..> DroneTargetDecision
```

*What the picture shows that prose hid: the drone adds no mover of its own — it is the first `RotorcraftModel` in the Air domain
(Motion Domains §3), driven by the SAME two commands every mover takes: `NavigationIntent` from its behaviour, `ManualDrive` from a
possessing operator. The kill is the existing damage chain.*

| rule | why |
|---|---|
| a drone is a TKB air type (DIS domain 2, id 403 "FPV drone"): `Gen.Locomotion = Rotorcraft`, `FlightParamsDto`, a collider (r 0.3 m, h 0.3 m), `Health` 10, a weapon mount = the warhead (munition 6016, range = `ContactRadiusM`), an acoustic signature (class `Rotor` = 7, ~300 m), a visual sensor (~1500 m) | R-263: point-mass + acoustic + battery; one entity like any other — seen, heard, ranked, shot, possessed |
| it is owned by the ONE Muscle role, **`MuscleGround`** (its group: `SimTransform, SimVelocity, FlightState`, …), and moved only on that node | R-3005 (amends MD-B); "motion needs to stay on muscle node" |
| **autonomous**: the behaviour issues `MoveTo` to 3-D points; `RotorcraftModel.Autonomous` turns ≤ `TurnRateDeg`, climbs ≤ `ClimbMps`, speed → min(`TargetSpeed`, `MaxSpeedMps`); arrival within 2 m sets `NavigationStatus`, so `LocomotionMoveTo.Status` works unchanged | MD-D, MD-E (straight legs, v1) |
| **manual (FPS possession)**: the station's rotorcraft scheme (W/S forward, A/D lateral, mouse yaw, Space / C vertical) → `OperatorControlFrameEvent` → `PossessionSystem` → `OperatorControl` → `ManualDrive { Forward, Lateral, Yaw, Vertical }` → `RotorcraftModel.Manual` | MD-D; the existing possession chain (Motion Domains §3 sequence) |
| the bridge skips an entity whose locomotion is not Ground-domain (no ground path request for a flyer) | §1 |
| ⛔ SUPERSEDED `2026-11-28` by devices SD-S2b (D-108): **the battery is ONE `DroneBattery { Remaining01 }`** on every drone type (DIS 1.2.*.50 with an endurance), drained by `DroneBatterySystem` only while airborne, `dt ÷ EnduranceSeconds`, frozen in pause; `AirAttackNodes.Dive` and `DroneReconBehavior` read it (empty ⇒ down where it is), so the operator's ground station and the OSD read the same state. ~~the battery is the behaviour's: `FlightStartedAt`; at `EnduranceSeconds` it dives …~~ | one owner per state (ruling 9); the user's *"drone battery must freeze"* |
| **impact**: each frame the swept segment `p → p + v·dt` against terrain (`IWorldQuery.SightBlocked`) and colliders within 10 m (circle + height band, M1); a contact publishes `DetonationNotification { Shooter = drone, Target, Hit, Penetration / Damage of the warhead mount, Ammo = 6016, Travel = v }` and a lethal `DamageAssessedEvent` on the drone | whoever flies it — AI or an operator; the rest is the existing chain (Top face by the dive, fragments, the wreck) |
| the overhead fix: `VisionBroadphase` skips only the observer itself (3-D epsilon); a flyer is audible while airborne at any speed | §1 |
| target choice: `DroneTargetDecision` = contact freshness × `WeaponEffectivenessVsTarget` (its warhead on the target's roof) × `IsVehicle` (vehicle 1, person 0.3) | R-263 "the existing sensor + threat ranking" |

## 3. Sequences

```mermaid
sequenceDiagram
  participant B as FpvAttack (CGF)
  participant N as NavigationIntent (wire)
  participant A as AirMotionSystem + RotorcraftModel (MuscleGround)
  participant S as Drone's own sensors
  participant I as DroneImpactSystem (MuscleGround)
  participant D as DamageCalculation / AreaEffect
  B->>N: MoveTo(W1 at CruiseAltitude, SearchSpeed)
  N->>A: FinalDestination (3-D), TargetSpeed
  A->>A: Autonomous: SimVelocity, SimTransform
  A-->>B: NavigationStatus arrived → next leg … then Search (circle the area)
  S-->>B: TargetMemory contacts
  B->>B: DroneTargetDecision → Target (vehicles first)
  B->>N: Pursue: a point above the target at CruiseAltitude
  B->>N: Dive: once horizontal distance ≤ altitude / tan(DiveAngle): the target's top, AttackSpeed
  I->>I: swept segment crosses the target's collider band
  I->>D: DetonationNotification { Target, Travel descending ≥ 45° }
  D->>D: Top face, shaped charge vs ArmorTopCe, fragments
  I->>I: DamageAssessedEvent on the drone (it is spent)
```

*Under possession the same picture holds with the first three rows replaced by the possession chain (Motion Domains §3) — the impact
and the damage are identical. The target's side: it hears the rotor (class 7), `AirThreat` fires, its SOP runs `ShelterFromAir`; under
the garage deck the dive meets the slab first (Exposure Cycle §8).*

## 4. Who runs it

```mermaid
graph TD
  subgraph CGF["CGF (Brain)"]
    FA["FpvAttack (BrainTickSystem) · DroneTargetDecision"]
    MT["MoveToExecutor → NavigationIntent"]
    PO["PossessionSystem → OperatorControl → ManualDrive"]
  end
  subgraph AIR["Muscle node holding MuscleGround (the SimHost)"]
    AM["AirMotionModule: AirMotionSystem (RotorcraftModel) → DroneImpactSystem"]
  end
  subgraph SIM["SimHost (Perception + damage)"]
    PER["visual + acoustic (Rotor) — targets hear and see the drone"]
    DMG["DamageCalculation · AreaEffect"]
  end
  subgraph ALL["every live node"]
    HA["HealthApplicationSystem"]
  end
  FA --> MT -->|NavigationIntent, replicated| AM
  PO -->|ManualDrive, replicated| AM
  AM -->|DetonationNotification| DMG -->|DamageAssessedEvent| HA
```

*What the picture shows: the drone's motion and impact live in the Air domain's module on the node holding the one Muscle role,
`MuscleGround` — the SimHost (R-3005: no dedicated air node).*

## 5. Rails — in the features' own suites

| rail | suite |
|---|---|
| `M7_ARotorcraft_FliesToA3DPoint_AndReportsArrival` · `M7_ARotorcraft_Hovers_ClimbsAndYaws_UnderManualDrive` · `M7_ADeadRotorcraft_Falls` | new `RotorcraftModelTests` |
| `M7_APossessedDrone_FollowsTheStation_AndTheAiResumesOnRelease` | `PossessionTests` (Entity Control's suite) |
| `M7_ADive_OnATank_HitsItsRoof_AndKillsTheDrone` · `M7_ADive_UnderADeck_MeetsTheSlab` | new `DroneImpactSystemTests` + `DamageCalculationSystemTests` |
| `M7_AHoveringDrone_IsHeard_AsRotor` · `M7_ADroneOverhead_IsInTheBroadphase` | `SoundEmissionSystemTests` · `VisionBroadphaseTests` |
| `M7_FpvAttack_FliesTheRoute_Searches_PicksTheTankOverTheRifleman_AndDives` · `M7_TheBattery_EndsTheFlight` | new `FpvAttackNodesTests` |
| `M7_TheBridge_SkipsAFlyer` | `NavigationIntentBridgeSystemTests` |
| `M7_TheAirModule_RunsOnTheMuscleNode` (SimHost, editor) | `SimHostCoreLogicPackTests` · `EditorCapabilitiesTests` |
| a TKB rail for type 403 | `NedTkbBuilderCombatTests` |
| demo `ua-drone-shelter` | `scripts/utility-demo-check.py` |

## 5a. Jamming — as built `2026-11-13` (showcase-brains, CE-7014 — obligation ⑤)

⭐ §1's *"jamming … later"* is built: a type whose TKB template carries `JammerDto { RadiusM }` jams the link of every drone of ANOTHER force inside
its bubble. `DroneJamming` (Fdp.Toolkits/Motion) rebuilds the live jammers' positions, radii and forces once a frame in the brains' serial pre-pass
(`BrainPhase.PrepareToolkitFrame`, beside `PartIndex`); the Dive profile reads it (`AirAttackNodes`, R-4212: no index built mid-phase) and, jammed,
takes the battery's path — straight down where it is (`AirAttackState.BatteryOut` = `BatteryOutJammed` 2). A dead jammer jams nothing; its own
side's drones fly through. The type: 113 `Ew_DroneJammer`, the crewed HMMWV with a 400 m bubble (lane default R-7006).

## 5b. The operator's launch — as built `2026-11-13` (showcase-brains, CE-7026 — obligation ⑤)

⭐ §1's *"launch from an operator … later"*: `DroneOperator` (Brains/DroneOperatorBehavior.cs) — his stock is up to four AUTHORED drones landed beside
him; he launches one at a time by ORDERING it (`AirPlatformStrike` on the area, `CommandOrders.Assign`), the next `IntervalSeconds` (20) after the last
is gone. ⚠ The FPV type now carries a `BodyGeometryDto` with four feet: `RotorcraftModel` takes off only a body with ground contacts, so before this a
landed FPV stayed down for good. ⛔ No runtime creation (lane default R-7007).

## 5c. The recon drone — as built `2026-11-13` (showcase-brains, CE-7028 — obligation ⑤)

⭐ §1's *"reconnaissance drones … later"*: type 407 `Drone_Recon` (this airframe with no warhead, `DetonatesOnImpact` false, a 30-minute battery, a
1 500 m camera, the same feet) and `DroneRecon` (Brains/DroneReconBehavior.cs): to the point, then the search orbit (the point 30° ahead on a 150 m
circle) at 80 m; its battery's end or an enemy jammer (§5a) ⇒ down where it is. ⭐ It joins the OBSERVER CHAIN by membership, not by code: a member
of its team's squad, its memory merges into the squad pool, which the staff SPOTs up (`StaffComposerSystem`). `DroneOperator` (§5b) sends an
unarmed stock drone to watch, an armed one to strike.

## 5d. The bomber drone — as built `2026-11-14` (showcase-brains, CE-7027 — obligation ⑤)

⭐ Type 408 `Drone_Bomber`: the quadcopter airframe (the ONE `QuadcopterBody()` the FPV, recon and bomber share) with a DROP RACK — a
`WeaponCategory.Bomb` mount of two M67s — a 20-minute battery, no burst on impact. ⭐ `AirAttackProfile.HoverDrop` (7): `AirAttackProfiles.Pick` gives
it to a rotorcraft whose only weapon is a drop rack (before it such an aircraft had NO profile and the strike failed). `AirAttackNodes.HoverDrop`:
straight to hover `DefaultDropHeightAgl` 30 m over the point (arrival radius 1 m); standing within 2 m of it, the one `FireAtPoint` (Rounds 1) — the
weapon brain holds the round for the release cue, which now has a HOVER branch (`BombBallistics.ReleaseNow`: under `HoverMps` 1.5 m/s there is no
pass to time, so it drops when the round would land within `HoverToleranceM` 2 m); dropped ⇒ fly back to where the strike began (`AirAttackState.Home`)
⇒ Success. ⭐ `DroneOperator` (§5b) now also counts a drone that ENDS its order alive as done (once it was seen running it), and sends it again while its
known type's rounds (`TemplateArms.Rounds`) exceed its sorties — two grenades, two sorties. ⚠ The munition is the M67 (a time-fuzed hand grenade; the
ballistics burst it on the ground) — an impact-fuzed VOG-class round is not built. ⚠ It does not land: it hovers at home until sent again.

## 5e. Realistic terminal guidance — as built `2026-11-16` (behaviors, CE-4621 MC-4a, R-2122 — obligation ⑤)

⭐ The drone used to re-aim every 0.2 s at the target's TRUE position and velocity — no break turn could beat it (Motorcycle MV-1: escape
~0.16 m). Now it flies the way its operator does:

```mermaid
sequenceDiagram
  participant C as camera (Run keeps p.Point on the target)
  participant T as AirAttackState track (Seen0..3)
  participant D as Dive
  participant L as LocomotionMoveTo
  loop every 0.2 s
    C->>T: See(position, t) — a sighting, no velocity
  end
  loop every tick in Pursue / Dive
    D->>T: Perceived(t): newest sighting at least 0.4 s old, velocity from it and the one before
    D->>D: lead twice (time to go to the LED point at top speed)
    alt time to go > 0.7 s
      D->>L: a look-ahead point down the 60 degree dive line (every 0.2 s)
    else commit
      D->>L: ONE line from the drone through the led target, 5 m into the ground
      Note over D: Committed = 1, nothing is re-aimed after it
    end
  end
```
*What the picture shows that prose hid: the drone NEVER reads the target's velocity, and everything it does inside the last
commit + delay = 1.1 s was decided from what it saw before that window.*

| piece | as built |
|---|---|
| the track | `AirAttackState.Seen0..Seen3` (xyz + seconds since the attack began), `SeenCount`, `NextSeen`; `AirAttackNodes.See` / `Perceived` |
| the delay | `OperatorDelaySeconds` 0.4 (the design's 0.3–0.5) |
| the commit | `CommitSeconds` 0.7 — checked every tick in the dive; the line is carried `CommitPastGroundM` 5 m under the ground (the drone never brakes short; a miss bursts on the ground through `DroneImpactSystem`) |
| the lead | iterated once: the time to go measured to the LED point (📐 one pass over-led a crossing 20 m/s bike by ~2 m) |
| the dive line | the point flown is a LOOK-AHEAD one commit's flight down the 60° line, not the point over the target at the drone's own height (📐 that made it fly level and curl down; the turn at the commit cost ~2 m) |

⭐⭐ **The expected miss of a break.** A target that accelerates sideways at *a* after the last sighting the drone acts on is missed by
**½·a·(commit + delay)² = ½·a·1.1²**: a bike on a road (~8 m/s²) **≈ 4.8 m**, off-road (0.45 g ≈ 4.4 m/s²) **≈ 2.7 m**; an instant swerve
of Δv misses by up to Δv·1.1. Against the warhead (PG-7 class: ~2 m lethal, ~5 m casualty, MV-1) a road break is at the casualty edge
and an off-road one inside it — the dash's survival is a SHARE, measured in Motorcycle M-4, never a certainty.

**Rails:** `AirAttackNodesTests.CE4621_MC4a_TheDrone_CommitsOnWhatItSawLate_ALateBreakIsMissed_AnEarlyOneIsHit` (no break: hit · a break
3 s out: hit · a break at time-to-go 1 s: missed by more than half the expected). Reconciled, not loosened: `S6e_AnFpvDrone_…` (every order
before the commit is on the dive line; the committed one runs into the ground) · `S6e_ADroneDivesOnAnEvadingTank_…` (a swerve seen before
the window is still hit < 1.5 m; one inside it misses by at most Δv·(commit + delay); at least 3 of the 6 hit). Mutants: no commit · no
delay ⇒ red.

## 5f. The fibre-optic share — a scenario setting decides which drones a jammer can down *(CE-13022; D-3 / R-4403; backend `2026-12-17`; build-state: BUILT)*

🔒 D-3 (R-4403, user-approved): *"the fibre-optic share becomes a scenario setting, default 100 %"*. It replaces A-6's global switch (R-2109: *"let's consider drones
be unjammable"*) — 100 % is exactly that ruling, now data. Handoff: `batches/HANDOFF_Coordinator_To_Backend_Modern_Front_Cover_And_Jamming.md` C-3.

**INVENTORY** (`search_graph name_pattern ".*(Jamm|Fibre|Fiber|Jammer).*"` → `DroneJamming` (Fdp.Toolkits/Motion) + this doc's §5a; grep `DronesUnjammable`, `DroneJamming.Jammed(`;
⚠ coverage cannot be checked through the CLI):

| what | where | role |
|---|---|---|
| the global switch `DronesUnjammable = true` (A-6) and `Jammed = !DronesUnjammable && InBubble(...)` | `DroneJamming.cs:72-76` | ⭐ replaced by the share — one place the rule lives stays one place |
| `InBubble` — a ground-station RADIO link (`RemoteLinkDto`) is cut whatever the switch says | `DroneJamming.cs:83`, `RemotePilot` | unchanged |
| the two AI callers: the dive (`AirAttackBehaviors.cs:725`) and the recon drone (`DroneReconBehavior.cs:77`), both in the brains' parallel phase | — | read the draw; ⛔ no cross-entity read mid-phase |
| the jammers are rebuilt once a frame in the brains' SERIAL pre-pass (`BrainPhase.PrepareToolkitFrame` → `DroneJamming.PrepareFrame`) | §5a | ⭐ the share is read there too |
| `Header.World` = one entry per component of the World Environment entity, by the auto-serializer; load injects the entity | `ScenarioWorldSection.cs:10-95` (SR-71) | ⭐ the setting is a component there — saved, loaded and merged with no new code |
| every FPV is AUTHORED (no runtime creation, R-7007) ⇒ it carries its `EntityGuid` | §5b, `EntityGuid.cs` | ⭐ the draw's stable key — the same on every node and every run |

```mermaid
classDiagram
  class FibreOpticShare { <<component NEW, unmanaged, recorded, brain-owned>> +float Share  (0..1) }
  class WorldEnvironment { <<entity, existing>> ScenarioClock · WeatherConditions · FibreOpticShare NEW }
  class DroneJamming { <<Fdp.Toolkits/Motion, existing>> +PrepareFrame(repo) reads the share NEW · +Jammed(repo, drone, at) = InBubble and IsRadio NEW · +IsFibre(repo, drone) NEW · ⛔ DronesUnjammable removed }
  class AirAttackNodes { <<behaviours, existing>> Dive: Jammed ⇒ BatteryOutJammed }
  class DroneReconBehavior { <<behaviours, existing>> Jammed ⇒ down }
  WorldEnvironment *-- FibreOpticShare
  DroneJamming ..> FibreOpticShare : serial pre-pass
  AirAttackNodes ..> DroneJamming
  DroneReconBehavior ..> DroneJamming
```

*What it shows:* the setting is one more World Environment component (no new file section), read where the jammers already are, so the parallel dive reads
nothing new; the two callers keep their one call.

```mermaid
sequenceDiagram
  participant L as scenario load
  participant P as BrainPhase serial pre-pass
  participant J as DroneJamming
  participant D as an FPV's dive (parallel)
  L->>L: Header.World.FibreOpticShare → the World Environment entity (absent ⇒ none ⇒ 1.0)
  P->>J: PrepareFrame — jammers' bubbles + the share
  D->>J: Jammed(self, at)
  J-->>D: InBubble(self, at) and not IsFibre(self)  — IsFibre = share ≥ 1, or share > 0 and Hash01(EntityGuid) < share
  D->>D: jammed ⇒ BatteryOut = BatteryOutJammed (comes down where it is)
```

| # | decision | why |
|---|---|---|
| FS-1 | ⭐⭐ `FibreOpticShare { Share }` — a World Environment component (`Header.World`), clamped 0–1; **absent ⇒ 1.0** (today) | 🔒 D-3; SR-71's one mechanism |
| FS-2 | ⭐⭐ a drone is FIBRE when `share ≥ 1`, RADIO when `share ≤ 0`, else when `Hash01(EntityGuid) < share` (a fixed integer hash of the GUID's bytes, no `Random`); a drone with no `EntityGuid` is fibre | deterministic on every node and run; the parallel rule's "a random seeded per entity" |
| FS-3 | ⭐ the share is read in `DroneJamming.PrepareFrame` (serial) and cached; `Jammed` reads only its own entity's GUID | R-4212: no cross-entity read in the parallel phase |
| FS-4 | ⛔ `DronesUnjammable` is REMOVED (its rails set the share instead) | one place the rule lives — the setting (A-6 becomes D-3's default) |
| FS-5 | ⭐ the editor: the World Environment form shows the new component's field (ui NOTE if the generic form does not) | the handoff's editor path |

**Rejected:** a per-drone authored flag — D-3 asks for a share, and 100 drones would need 100 edits · a `Random` draw at load — not the same on every node ·
keeping `DronesUnjammable` beside the share — two places for one rule.

**Done when:** rails `DroneJamming` (share 1 ⇒ never jammed; 0 ⇒ jammed in a bubble only; 0.5 ⇒ the draw is fixed per GUID and splits a set of drones near half;
no component ⇒ 1.0) red-proved; the feature scenarios `front-fibre-vs-jammer` (no setting: the FPV hits the jammer vehicle) and `front-radio-vs-jammer`
(share 0: the FPV is jammed — `BatteryOut == 2` — and never bursts within 10 m of it); regression: `scenarios/demos/air/*` incl. `ua-drone-shelter`, the
motorcycle swerve scenarios, `front-foxhole-vs-fpv`; parallel checks + stepped-hash 1/4/8 on `front-radio-vs-jammer`.


**AS BUILT `2026-12-17` (backend, CE-13022 - obligation 5):** built as drawn; deviations, all measured:
- **Component id 103** (`GlobalComponentIds.FibreOpticShare`): backend's 434-449 is full; `ComponentIdCatalogueTests` printed 34 free ids; 94-103 are used only by `Fdp.ModuleHost.Tests` fixtures (the `PlaceRequest` 94 precedent).
- **Read through its own query** in `DroneJamming.ReadShare` (the `LethalityScales` shape), not through `WeatherField.GlobalOf`; `Hash01` = FNV-1a over the GUID's 16 bytes plus an avalanche step (FNV's low bits are weak). No scenario-load default is needed (absent = 1.0).
- **No network descriptor** (unlike `WeatherConditions` / `LethalitySettings`): the share works wherever the drone's brain runs on the node that loaded the scenario (editor, `--mode all`); a cluster with brains elsewhere needs `dtFibreOpticShare` - follow-up. **FS-5:** the Scenario form is attribute-driven and has no row for it (nor for `LethalitySettings`) - [NOTE to ui](../../blueprints/batches/NOTE_Backend_To_Ui_Fibre_Optic_Share_Form.md).
- ⭐ **CE-6569 `2026-12-22` (ui): the descriptor is built** — `dtFibreOpticShare` = 277 (`EntityFibreOpticShare`: share + the deconflicted switch), the `LethalitySettings` pair's translators (`EntityFibreOpticShareTranslators.cs`, `SharedTranslatorPack`), bound to the Brain group in `NedOwnershipGroupBinding`; rails `EntityGroundDamageTranslatorTests.CE6569_*`, the descriptor-map rails. ⛔ SUPERSEDES *"No network descriptor"* above.
- **The scenarios' cues differ from "Done when":** `AirAttackState.BatteryOut` is dive NODE state, not a `[UnitMemory]` struct, so no `memory` row reads it; `front-radio-vs-jammer` judges its EFFECT (never within 300 m of the jammer; a burst beyond y=100; none south of it), the rail pins `BatteryOut == 2`. The jammer HMMWV drives off under the dive (measured ending near (950,15)), so `front-fibre-vs-jammer` judges the burst ON the jammer as a box of ~60 m round its start, not 10 m.

## 6. As-built `2026-10-14` (backend, handoff B11 — the Muscle half)

The design carries **15 classes** (§2) and **1 sequence** (§3); the Muscle half is built, the Brain half (`FpvAttackNodes`, `FpvAttackParams`,
`FpvAttackState`, `DroneTargetDecision`) is the behaviour lane's. Built: `FlightParamsDto` (`Gen.Flight`, + `BodyRadiusM` / `BodyHeightM`),
`FlightParams` (376), `FlightState` (377), `FlightTkbTranslator`, `RotorcraftModel` (autonomous + manual + a dead flyer falls),
`DroneImpactSystem`, TKB type **403 "FPV drone"**, `SoundSourceClass.Rotor = 7` + audible while airborne, the `VisionBroadphase` overhead fix,
the bridge skipping a non-ground mover. Deviations, argued:

| design said | built | why |
|---|---|---|
| owned by role ~~`MuscleAir`~~ | ✅ **owned by `MuscleGround`** — R-3005 (CE-3199, [Motion Domains §5a](../motion-models/DESIGN_Motion_Domains.md)): one Muscle role; `HasKinematics` applies to `Gen.Flight`; rail `HrotOwnershipGroupsTests.CE3199_…` | the user dropped per-domain roles |
| a collider r 0.3, h 0.3 | ✅ stamped by `FlightTkbTranslator` from `Gen.Flight`'s body size | no ground physics gives a flyer one |
| impact: terrain via `SightBlocked`, colliders within 10 m | ✅ + the ground under it (`GroundHeightAt`); a body's band grown by the contact radius; once met, `Airborne = 0` (spent: one detonation), the model then holds it still | a drone at speed would cross a hull in one frame; `Airborne` is the "spent" flag both systems read |
| a lethal `DamageAssessedEvent` on the drone | ✅ 10 × its max health | the existing chain kills it on its `Health` owner |
| the battery | not in the Muscle — ⭐ since SD-S2b (`2026-11-28`) a brain-group component, `DroneBattery`, its one writer `DroneBatterySystem` (devices §3.13c D-108) | ⛔ SUPERSEDED: the behaviour's clock |

Rails (§5): ✅ `RotorcraftModelTests.M7_ARotorcraft_FliesToA3DPoint_AndReportsArrival`, `M7_…_UnderManualDrive`, `M7_ADeadRotorcraft_Falls`,
`CE2168_OnlyAirBodies_…` · `DroneImpactSystemTests.M7_ADive_OnATank_HitsItsRoof_AndKillsTheDrone`, `M7_ADroneFlyingPastOrOver_MeetsNothing` ·
`SoundEmissionSystemTests.M7_AHoveringDrone_IsHeard_AsRotor` · `VisionBroadphaseTests.M7_ADroneOverhead_IsInTheBroadphase` ·
`NavigationIntentBridgeSystemTests.M7_TheBridge_SkipsAFlyer` · `SimHostCoreLogicPackTests` (air motion then impact in the pack) ·
`NedTkbBuilderCombatTests.M7_TheFpvDrone_…` · ✅ (backend, handoff 2 C2) `DroneImpactSystemTests.M7_ADive_UnderADeck_MeetsTheSlab` — a
walkable SLAB over a parked tank stops the dive (the warhead goes off on the deck, the tank untouched, the wreck rests on the deck); ⚠ as
built it was RED on a 0.1 s frame: bodies were tested before the terrain, so one segment crossing the deck AND entering the hull's band
behind it hit the hull ⇒ `DroneImpactSystem` now takes whichever is FIRST along the segment (the terrain's first blocked fraction,
bisected on `SightBlocked`; the ground contact; the body's entry) · ⭐ **CE-2214 (`2026-10-16`, behaviors, cross-lane): a body is met only when nothing solid lies between the segment's entry into its contact-grown band and the hull's own surface** (`DroneImpactSystem.MetThroughTerrain`) — ⛔ the C2 rail's 4.5 m deck hid it: under a LOW deck (test-town's garage, 3.0 m, over an M1's 2.44 m roof) the band grown by the drone's 0.8 m contact radius reaches 3.24 m, ABOVE the slab, so a drone coming down onto the slab's top "entered the hull" first and the tank under the deck took the full direct hit (live `ua-drone-shelter`: 3000 → 2550, the wreck resting on the slab at 3.2 m). Rail `DroneImpactSystemTests.CE2214_ADive_OntoALowDeck_JustAboveTheHull_MeetsTheSlab_NotTheTankUnderIt`, red-proved (the test dropped) · ✅ (handoff 2 C3) `EntityOrdersAcrossNodesTests.M7_APossessedDrone_FollowsTheStation_AcrossNodes`
— SimHost possesses a drone whose brain is on CGF; the frames' `Vertical` crosses as `ControlFrameInteractionPayload`, comes back as
dtManualDrive, and SimHost (the one Muscle role, R-3005) climbs it 20 → 22 m in 17 frames, then flies it forward; release resumes the
brain. ⭐ **The Brain half is BUILT `2026-10-16` as AirAttack's Dive profile** (B5) — [Air Operations §9i](../air-attack/DESIGN_Air_Operations.md): `AirAttackProfile.Dive`, the Search / Pursue / Dive stages, the battery, and `DroneTargets` (this file's `DroneTargetDecision`, a static scorer — §9i D-5 argues why not a catalogue decision). The demo `ua-drone-shelter` is authored (Urban Armour §8).

> ⭐ **`2026-10-14` (R-3007, `CE-3202` — 📄 `DESIGN_Air_Operations.md` §6b):** `DroneImpactSystem` bursts the first mount ONLY for a flyer
> whose `Gen.Flight DetonatesOnImpact` is set — this drone (type 403). Any other aircraft that meets something crashes: destroyed, at rest,
> no burst. The drone also states its own acceleration (`AccelMps2` 15 m/s²): its manual flight reaches what the axes ask at that rate
> and brakes to a hover when they are released.

> ⭐ **`2026-10-14` (Air Ops slice 2 — 📄 `DESIGN_Air_Operations.md` §5b):** `Airborne = 0` now has two meanings, told apart by GEAR:
> a body WITH ground contacts (`Body.Geometry`) is standing on them and takes off again; one WITHOUT (this drone) is spent and stays
> down. `DroneImpactSystem` skips a flyer whose `NavigationStatus.Phase` is TakingOff / Landing / Landed / Unloading / Loading — a
> helicopter's landing meets the ground on purpose.

> ⭐ **`2026-12-17` (CE-3579, backend; unreal-ig's note from `front-foxhole-vs-fpv`):** the spent drone's WRECK stays (the behaviour, the kill feed and the debrief
> read "the drone dead"), but it no longer hangs where it burst: a down flyer above the surface under it (`SurfaceZ` near its height) FALLS onto it and then stays
> (`RotorcraftModel.StaysDown`; ⛔ SUPERSEDED "the model then holds it still" — a burst on a man left it 1.3 m up). And it does not burn like an aircraft: the FPV
> states `Thermal = ThermalDefaults.SmallDrone with { FireSeconds = 0 }` (its warhead is its fire); the recon / bomber quadcopters `SmallDrone` (a 30 s battery
> fire) — ⛔ was the rotorcraft default's 900 s. ⚠ A burst on a tank's roof: the wreck falls to the ground inside the hull's footprint (a hull is no surface).

> ⭐ **`2026-12-17` (CE-3580, backend; user: *"shouldn't the drone after explosion (if it carries explosives) disappear?"* · *"yes build it like that"*):** a drone
> that IS its warhead (`DetonatesOnImpact`) is destroyed by its burst — **it disappears the frame after it** (`DroneImpactSystem` tears it down on its next pass, through
> the one network destroy), so the blast and damage events of its burst still resolve it as the shooter. ⛔ SUPERSEDED (the same day, CE-3579): "the spent drone's
> wreck stays". A shot-down drone (no burst) and any crashed aircraft keep their wreck: it falls to the surface under it (CE-3579) and burns its battery 30 s.

## ⛔ HISTORY

- *2026-10-14, first draft (superseded the same day):* the drone had its own `PointMassFlightSystem` integrating its position (because
  Stride's linear integration moves only projectiles) and was registered in both `GroundKinematicsModule` and `StrideKinematicsModule`.
  🔒 User: *"no ad hoc exceptions, rather initially limited but extendable architecture. Motion needs to stay on muscle node"* · *"Drone
  will need to be controllable also from FPS possess mode"* · *"We can ignore stride completely."* ⇒ replaced by `RotorcraftModel` in the
  Air domain (Motion Domains, MD-A…MD-H approved).
