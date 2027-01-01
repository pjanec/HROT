<!--STATUS
state: LIVE
updated: 2026-12-21
build-state: BUILDING — 🔒 user, 2026-10-14: A1–A9 "Approved" (with the laser out of slice 1), B1–B11 "Approved" (R-2015). Backend slices 1, 2, 4, the backend half of 6 and 6a's F1–F4 (§7a) BUILT 2026-10-14 (as-built §5a, §5b, §6a, §6b, §8a); behaviors: slice 3's first half (SquadEmbark, LoadCasualty) and slice 5's order set (Strike, AirPlatformMove) BUILT (§9a), slice 5's LevelBomb strike (§9c) and slice 6's RocketRun / RunningFire (§9d, 2026-10-15) BUILT; the rest of 3, the ui half of 1, and slice 6c's AirPlatformAttack + GunRun + the lead (§9e, 2026-10-15) BUILT; slice 6d's DoorGunOrbit (§9f, 2026-10-15) BUILT; ua-air-attack LIVE (§9g, 2026-10-15); CE-2191's aircraft evasion BUILT (§7e, 2026-10-15) and its ground half BUILT (§7f); air defence framed (§7d, AD1–AD6 leans; the engine half dispatched to backend as CE-2187…CE-2190); PopUp, Dive and the battle position (W4) remain
current-answer: §2 the picture (modules), §3 classes, §4 sequences, §5 the aircraft route (as-built §5a slice 1, §5b slice 2), §6a the plane as built, §6b the pilots as built, §8a the bomb as built, §6 flight models, §7 orders and the one attack behaviour, §7b weapon choice (B12–B14 and W1–W4 approved), §7c what can hit an aircraft (measured; AT1–AT4 approved, with backend), §7d the air-defence frame, §7e the aircraft's evasion as built, §7f the ground engaging the aircraft, §8 the bomb, §9 the air assault and the rescue round trip (as-built §9a), the attack profiles as built (§9c LevelBomb, §9d RocketRun / RunningFire, §9e GunRun, §9f DoorGunOrbit), §9g the live showcase, §10 decisions, §11 slices and rails — §1 is the measured ground.
stale-below: nothing.
known-rot: none.
known-conflict: DESIGN_FPV_Drone.md §2 draws FpvAttackNodes as its own behaviour — SUPERSEDED by B5 (the FPV attack is AirAttack's Dive profile); its Muscle half stands.
related-designs:
  - ../air-show/DESIGN_Air_Show.md — OWNS the air show: aerobatic figures on a route waypoint, a display team in slots, coloured smoke (proposed, `2026-12-24`)
  - ../naval/DESIGN_Open_Sea_Navigation.md — open-sea ships follow the SAME route entity (RoutePlan) and smoother (AirRoute.Compile); adds RouteWaypointKind.Moor beside Ground
  - ../airborne/DESIGN_Airborne_Insertion.md — §10 a parachute canopy flies this route (AB-1) and the C-130 gets the Drop hold for planes (AB-7)
  - DESIGN_Airfields_And_Runways.md — OWNS runways, take-off / landing for PLANES, the simple uncontrolled field, parking and runway claims, return to base (lifts B9 once built)
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 OWNS a transport aircraft as a MOVING BUILDING (a framed template whose riders walk aboard, CE-3592)
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — the drone war's named behaviours (DroneRecon / DroneFpvHunt / DroneBomberRaid, ShelterFromAir revised, SkyWatch, the kill chain); DroneFpvHunt / DroneBomberRaid reuse AirArmedSearch's pick loop and AirAttack's profiles
  - DESIGN_Breath_Attack.md — two more attack profiles (BreathPass, BreathHover) for a rotorcraft with a flamethrower (CE-3490)
  - ../fun/DESIGN_Dragon.md — a dragon is one more rotorcraft type; adds the BreathPass attack profile for a flame-only rotorcraft (DR-8)
  - DESIGN_Air_Combat.md — OWNS air-to-air combat (jets, AAMs, guns), the ONE MissileDefence extracted from §7e (AC-9), GCAS and the cruise leg altitude that replaces §5's per-sample height for cruise (AC-1)
  - DESIGN_Radar_SAM.md — OWNS AD6 (the radar SAM: one vehicle, radar + missiles; R-4258), built on §7d–§7f
  - docs/designs/group-maneuvers/DESIGN_City_Battle_Showcase.md — the ~1 000-man city battle: uses the air assault, the air defence and the strike aircraft in its phase 3
  - ../../UX/DESIGN_Map_Interaction.md — E8: places a Mobility = Air type airborne at its route / hover height (SpawnHeight.AboveLevel); CE-4272
  - docs/OVERVIEW_Rules_And_Demos.md — the INDEX of the rules and demos built across the behaviour designs (rule → what implements it → demo); this design OWNS the rows that cite it
  - docs/designs/group-maneuvers/DESIGN_Command_Chain_Example.md — §8d OWNS the armed search (`AirArmedSearch`, HQ-9, `CE-2311`, built on this design's `AirAttackNodes.Run` and `FlyTo`) and the headquarters that sends aircraft on a report (`SupportCommand`, HQ-6…HQ-8)
  - docs/designs/airborne/DESIGN_Airborne_Insertion.md — OWNS fast-rope and parachute insertion from the helicopter (the Rope / Drop holds, Roping / Dropping phases, D-7) and slice 2's ejecting pilot (spawned before the kill, R-2021)
  - docs/designs/structure-damage/DESIGN_Structure_Damage.md — OWNS what a strike DOES to a building, bunker, bridge or runway (founded 2026-10-15, CE-2181); W1 here names the kind
  - docs/designs/vehicle-tactics/DESIGN_Armour_Hit_Model.md — §7 OWNS what a burst does to a vehicle (the §9c live miss: fragments and blast vs hulls)
  - docs/DESIGN_Dead_Reckoning.md — OWNS how a node knows another node's motion (R6: a brain reads ReplicatedMotion, never SimVelocity)
  - docs/designs/indirect-fire/DESIGN_Indirect_Fire.md — OWNS mortars and artillery: Strike fulfilled by a battery or a self-propelled gun (IF-D adds the fire-mission fields)
  - docs/designs/weapons/DESIGN_Weapon_Systems.md — OWNS the UH-60 (404) door stations and the minigun / door-gun weapon systems the DoorGunOrbit profile fires (R-2016)
  - docs/designs/motion-models/DESIGN_Motion_Domains.md — OWNS IMotionModel, MotionModelTable, the Air module and R-3005 (one Muscle role); this file adds FixedWingModel (MD-H's "fail loudly" row) and grows RotorcraftModel
  - docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the drone's Muscle half (impact, sound, broadphase); its Brain half becomes AirAttack's Dive profile here (B5)
  - docs/designs/vehicle-tactics/DESIGN_Missiles_And_Ammo.md — OWNS guided rounds (GuidedRoundSystem), loadouts and the weapon brain's ammo choice; this file adds the free-fall bomb and the Release profile beside them
  - docs/designs/routes-1/ROUTES1-DESIGN.md — OWNS RoutePlan / RouteWaypoint (Cartesian, ≤ 100 km) and their wire form MapRoute; this file adds waypoint kinds, height above ground and holds (§5)
  - docs/designs/navig-2/Navigation_Design_v2_0.md — OWNS NavigationIntent / NavigationStatus; this file adds the route reference on the intent (CE-2171) and air phases on the status
  - docs/DESIGN_Entity_Control.md — OWNS possession (R-270, R-271 (backend)); M-4 "pilot stick deferred" is answered here by the simple pilot models (§6)
  - docs/DESIGN_Orders_Params_Entity_Classes.md — OWNS orders and class resolution (R-273, R-278); this file adds the Strike order and the AirPlatform behaviours
  - docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md — OWNS SquadDismount (§5a) and the squad SOP; this file adds SquadEmbark and the carrier rows (§9)
  - docs/DESIGN_Entity_Interactions.md — OWNS embarkation, seats and the person carrier (§7); the doors-off UH-60 (404) is its carrier
  - docs/DESIGN_Body_Geometry_And_Ground_Contact.md — OWNS RestingPose (landing on the gear); the helicopter's touchdown uses it
  - docs/DESIGN_Terrain_World.md — §4.4 OWNS the collider grid's fit to the terrain: a unit standing outside it cannot be met by a round (§9g; CE-2193)
  - docs/DESIGN_Weapon_Layers.md — OWNS the three weapon layers (R-261); the bomb release is a weapon-brain profile
  - docs/DESIGN_Map_3D_Mode.md — §6m draws riders in the doors-off Black Hawk's doors and the jump down
  - docs/DESIGN_Operations_Behaviour_Catalogue.md — AIR-1 (precision strike) and AIR-2/3 are first built here
-->

# Air operations — aircraft routes, take-off and landing, one attack behaviour, the bomb, the air assault

🔒 **User, `2026-10-14`:** *"the motion model and behavior of aircraft, including some kind of air attacks … patterns … for airplanes and
also for helicopters … controllable from the first person shooter mode"* · *"JTAC instructed fighter drops a guided bomb on a given spot …
correct direction and correct speed"* → A1–A9 *"Approved"*, then: *"not necessary for the player to actively aim the laser … just about
showing the effect of aircraft incoming and dropping a bomb on given place"* · *"follow a predefined waypoint-based trajectory, something like
aircraft route"* · *"the motion dynamics might be faked just to look believable … AI driven aircraft might be simplified, not the same as what
the human pilot would use … controllable by non-expert person"* · *"different type of aircraft attacks … by parameters of one attack behavior
… for the real-time strategy mode, we need the order type of behavior to be the same for all the aircraft"* · *"automatic landing and takeoff
maneuvers for helicopters … part of the aircraft route"* · *"a helicopter incoming full of soldiers … land on a designated point … soldiers
disembark and … follow given orders"* · *"a rescue mission where the squad … returns back and embarks the helicopter, and the helicopter takes
off and flies away"* → B1–B11 *"Approved"*.

## 1. What exists — measured `2026-10-14`

| fact | code | design |
|---|---|---|
| a route is an entity (`RoutePlan`): waypoints with `Position` (Z carried), `TargetSpeed`, `ExtensionJson`; saved; on the wire as `MapRoute` (lat/lon/alt) | `RoutePlan.cs:14-87`, `MapDescriptors.cs:108-142`, `RoutePlanTranslator.cs:37-129` | Routes §113 (Cartesian, ≤ 100 km) |
| following a route = a LOCAL trajectory pool id the Brain waits for; the id never crosses the wire; the pool is built only on the Muscle | `CgfNodes.cs:318-331`, `SimHostCoreLogicPack.cs:121`, `SimDescriptors.cs` (no field) | — ⇒ **CE-2171** (confirmed on a split cluster `2026-10-14`, with a second cause: the route plan never reached SimHost — §5a) |
| the route draw tool writes altitude 0; the edit gizmo treats `Position.Z` as north | `ScenarioSpawnAdapter.cs:414`, `RouteWaypointGizmo.cs:19-21` | R-182 (Z-up) ⇒ **CE-2172** |
| `CornerRounding.Round` rounds a polyline to a turn radius (no navmesh ⇒ any shift allowed), XY arcs, Z interpolated | `CornerRounding.cs:40-70,161-163` | R-3006 |
| air motion: `RotorcraftModel` (point mass, instant velocity, straight at one 3-D point, Z-yaw only); `FixedWing` throws | `RotorcraftModel.cs:25-101`, `IMotionModel.cs:57-63` | Motion Domains MD-H |
| `NavigationStatus` (Muscle → Brain, on the wire) carries `Result`, `ProgressS`, a `Phase` byte | `SimDescriptors.cs:376-410` | Navigation v2 |
| `FlightState` (Airborne) is not replicated | none under `Hrot/Network` | — |
| every aircraft resolves orders through the class `AirPlatform` (helicopters, fighters, attack aircraft below it) | `EntityClassTable.cs:119-156` | R-278 (behaviors) |
| orders: Move (a point), Attack (an entity), Hold | `OrderKind.cs:9-17`, `OrderDtos.cs` | orders design D1 |
| rounds start at muzzle speed along the aim line — never the shooter's velocity; gravity only for Arc rounds; no drag | `FireProcessingSystem.cs:156`, `BallisticsSystem.cs:129-131` | — |
| the doors-off Black Hawk (404): `Gen.Carrier` Open, 8 door seats; the plain UH-60 (400) carries nobody | `NedTkbCatalog.cs:376-382`, `TkbEntityTypes.cs:56-57` | Map 3-D §6m (CE-1083) |
| a squad dismounts by `SquadDismount` (SOP row: under fire AND aboard); a reaction pauses the task, which resumes after it | `SquadDismountBehavior.cs`, `BasicInfantrySopTests` | Squad Tactics §5a |
| `CarryCasualty` takes ANY man who is down, by network id; `TryEmbark` seats an incapacitated man in a vehicle (no injury check for a vehicle) | `EmbarkBehaviors.cs:83-105`, `Embarkation.cs:99-122` | Entity Interactions §7.4 |
| a mission phase is `{ BehaviorId, Trigger, TriggerParam }` — no per-phase params | `MissionComponents.cs:42-60` | CE-456 |
| a BTree hosts library behaviours with their own params (hosted-subtree binding) | CE-439, S5a/S5b | Unified Behaviour Run |

### INVENTORY — the queries run

| query | total | the set |
|---|---|---|
| `search_graph .*(Rotorcraft\|FixedWing\|Aircraft\|Flight\|Airframe\|Helicopter\|AirMotion).*` (Class) | 16 (6 production) | `AirMotionSystem`, `AirMotionModule`, `FlightParams`, `FlightParamsDto`, `FlightState`, `FlightTkbTranslator`, `RotorcraftModel` (+ tests, flight recorder) |
| `search_graph .*(Ballistic\|Bomb\|Projectile\|Guided\|Missile\|Trajectory\|Release).*` (Class) | 51 | `BallisticAim`, `BallisticsSystem`, `BallisticProjectile`, `GuidedRound`, `GuidedRoundSystem`, `GuidedWeaponProfile`, `MissileDto`, `CustomTrajectory`, `TrajectoryPoolManager`, `RouteTrajectoryCache`, `RouteTrajectorySyncSystem` (rest: tests, examples, presentation) — **no bomb** |
| `search_graph .*(Jtac\|FireSupport\|CallForFire\|Strike\|Designation\|Laser\|Orbit\|Loiter).*` (Class) | 5 | order designations only (`OrderDesignations`, overlay, mapper) — **no strike, no air tasking** |
| corpus sweep (`docs/`, `.dev/`) for CAS / JTAC / bomb / strafe / gun run / helicopter attack / loiter | 0 designs | catalogue AIR-1…AIR-4 lines only |

⇒ reused: the route entity, corner rounding, `IMotionModel` + the Air module, the order resolver and the `AirPlatform` class, the weapon
brain, `BallisticsSystem`'s gravity, the warhead library, embarkation, `SquadDismount`, `CarryCasualty`, hosted behaviours. New: the items
drawn ★ below.

## 2. Who runs it

```mermaid
graph TD
  subgraph CGF["Brain — CGF (and the editor's CgfLogicPack)"]
    TIR["TacticalIntentResolutionSystem: Order.Strike / Attack / Move / Hold → AirPlatform* (class table)"]
    AA["BrainTickSystem: AirAttack ★ · FollowRoute (air hold release ★) · SquadEmbark ★ · squad SOP rows ★ · mission tree ★"]
    WB["WeaponDispatcherSystem: Release profile ★ (bomb cue)"]
  end
  subgraph WIRE["wire"]
    NI["NavigationIntent + RouteEntityId ★ + release bit ★"]
    NS["NavigationStatus.Phase: TakingOff · Landing · Landed · Unloading · Loading ★"]
    MR["MapRoute.Waypoint + Kind · HeightAgl · Hold ★ (appended)"]
    WF["WeaponFireRequest (AtPoint)"]
  end
  subgraph MUSCLE["Muscle — the MuscleGround node (SimHost / editor), R-3005"]
    AM["AirMotionModule: AirMotionSystem → RotorcraftModel (grows) · FixedWingModel ★ · AirRoute ★"]
    CB["CombatModule: FireProcessing (carrier velocity ★, bomb) → Ballistics (gravity) → HitResolution / AreaEffect"]
    RT["RouteTrajectorySyncSystem (ground pool, unchanged)"]
  end
  TIR --> AA
  AA --> NI --> AM
  AM --> NS --> AA
  MR --> AM
  AA --> WB --> WF --> CB
```

*What the picture shows that prose hid: the route is followed WHOLE on the Muscle (where the route entity, the terrain and the body are),
and only three things cross the wire — the route reference and a release bit going down, the air phase coming up. The Brain never
flies the aircraft point by point, so landing and take-off timing never depend on network latency. Every box marked ★ runs in a pack
that already executes each frame (`SimHostCoreLogicPack` registers `AirMotionModule` and `CombatModule`; `CgfLogicPack` runs the brain
and the weapon dispatcher) — no group that nobody ticks.*

## 3. Classes

```mermaid
classDiagram
  direction LR
  class RouteWaypoint { <<existing, grows>> Position · TargetSpeed · ExtensionJson · +Kind ★ · +HeightAgl ★ · +Hold ★ · +HoldSeconds ★ · +HoldUnit ★ }
  class RouteWaypointKind { <<★ enum>> Pass · Ground }
  class RouteHold { <<★ enum>> None · Seconds · Unload · Pickup }
  class RoutePlan { <<existing>> Waypoints · IsLoop · Version }
  class NavigationIntent { <<existing, grows>> Mode FollowRoute · +RouteEntityId ★ · Flags +ReleaseHold bit ★ }
  class NavigationPhase { <<existing enum, grows>> … +TakingOff · Landing · Landed · Unloading · Loading ★ }
  class AirRoute {
    <<★ static, Fdp.Toolkits Motion>>
    +Compile(RoutePlan, turnRadius, terrain) AirPath
    +Sample(AirPath, s) (point, tangent, curvature, waypointIndex)
  }
  class AirPath { <<★ Muscle-local component, NoScenario>> smoothed points · S · Waypoint · Phase · HoldUntil · Version }
  class CornerRounding { <<existing>> Round(points, radius, navmesh null) }
  class IMotionModel { <<existing>> Autonomous · Manual }
  class RotorcraftModel { <<existing, grows>> route follower · TakeOff / Approach / Hover / Descend / Landed · accel limit · tilt }
  class FixedWingModel { <<★ IMotionModel>> Autonomous: AirPath follower (kinematic) · Manual: mouse-aim, auto-bank, no stall · attitude from curvature }
  class FlightParamsDto { <<existing TKB, grows>> +StallSpeedMps · CruiseSpeedMps · MaxBankDeg · HoverHeightM ★ }
  class BodyGeometry { <<existing>> RestingPose (touchdown on the gear) }
  class StrikeOrder { <<★ order DTO>> Location (PickableGeoPoint, required) · Target (EntityRef) · Ingress · Egress (route refs) }
  class AirAttackBehavior { <<★ library>> AirPlatformAttack · AirPlatformStrike → AirAttack ; resolver picks the profile }
  class AirAttackProfiles { <<★ static table>> Pick(locomotion, chosen mount category, target kind) AirAttackProfile }
  class AirAttackProfile { <<★ enum>> LevelBomb · DiveBomb · GunRun · RocketRun · PopUp · RunningFire · DoorGunOrbit · Dive }
  class AirAttackParams { <<★ ParamsDto>> Profile · Point · Target · Ingress · Egress · RunInHeadingDeg · RunInDistanceM · AttackHeightAgl · Speed }
  class AirAttackNodes { <<★ static, Hrot.AI.Behaviors/Brains>> +AirAttack(ref Params, ref State, self, world) NodeStatus }
  class AirAttackState { <<★>> Phase: Ingress · ToStart · RunIn · Attack · Egress · Done ; Start ; Passes }
  class BombBallistics { <<★ static, Fdp.Toolkits Combat>> +Impact(p, v, groundZ, dt) · +TimeToFall · +Cue(p, v, target) (alongTrack, crossTrack, secondsToRelease) }
  class ReleaseProfile { <<★ weapon-brain profile, WeaponBrainProfiles>> grant when Cue ≤ tolerance }
  class FireProcessingSystem { <<existing, grows>> Air-domain shooter ⇒ launch velocity + carrier velocity ; Bomb ⇒ Arc + carrier velocity }
  class AmmoChoice { <<existing>> the mount / round for the target }
  class SquadEmbarkBehavior { <<★ library, Library/Squad>> SquadEmbarkPlay: members Embark(vehicle) · Success when all aboard }
  class SquadDismountBehavior { <<existing>> }
  class SquadSopConditions { <<existing, grows>> +CarrierUnloading ★ · +Aboard }
  class LoadCasualtyNode { <<★ CarryNodes>> put the carried man into a seat of a vehicle }
  RoutePlan *-- RouteWaypoint
  RouteWaypoint ..> RouteWaypointKind
  RouteWaypoint ..> RouteHold
  NavigationIntent ..> RoutePlan : RouteEntityId
  AirRoute ..> CornerRounding
  AirRoute --> AirPath
  IMotionModel <|.. RotorcraftModel
  IMotionModel <|.. FixedWingModel
  RotorcraftModel ..> AirRoute
  FixedWingModel ..> AirRoute
  RotorcraftModel ..> BodyGeometry
  RotorcraftModel ..> FlightParamsDto
  FixedWingModel ..> FlightParamsDto
  AirAttackBehavior ..> AirAttackProfiles
  AirAttackProfiles ..> AmmoChoice
  AirAttackBehavior ..> StrikeOrder
  AirAttackNodes ..> AirAttackParams
  AirAttackNodes ..> AirAttackState
  ReleaseProfile ..> BombBallistics
  AirAttackNodes ..> BombBallistics : plans the run-in
  SquadEmbarkBehavior ..> SquadDismountBehavior : mirror
  SquadSopConditions ..> NavigationPhase
```

*What the picture shows that prose hid: there is ONE path type (`AirPath`, compiled from the route entity by `AirRoute` reusing the
road-path `CornerRounding`) and BOTH flight models follow it — a helicopter and a plane differ only in their turning radius, their hover
and their attitude. The attack behaviour is one node whose PROFILE is picked by a table over things that already exist (the aircraft's
locomotion, the weapon `AmmoChoice` picks, the target), so the strategy-mode order stays the same for every aircraft.*

## 4. Sequences

### 4a. A strike on a point (slice 1: a plain bomb, released exactly)

```mermaid
sequenceDiagram
  participant OP as RTS / scenario
  participant TIR as TacticalIntentResolution (CGF)
  participant AA as AirAttack (CGF)
  participant WB as weapon brain · Release profile (CGF)
  participant AM as AirMotion · FixedWingModel (Muscle)
  participant FP as FireProcessing + Ballistics (Muscle)
  OP->>TIR: Order.Strike { Location, Ingress? }
  TIR->>AA: AirPlatformStrike → AirAttack { Profile = LevelBomb (table) }
  AA->>AM: FollowRoute(Ingress) — then MoveTo(start point = Location − RunInDistance along the heading)
  AM-->>AA: NavigationStatus arrived (start)
  AA->>AM: MoveTo(Location, AttackHeightAgl, Speed) — the run-in
  AA->>WB: AimAndFire { Point = Location, mount = the bomb }
  loop each frame on the run-in
    WB->>WB: BombBallistics.Cue(p, v, Location) — hold while secondsToRelease > 0 or |crossTrack| > tolerance
  end
  WB->>FP: WeaponFireRequest { AtPoint } (grant)
  FP->>FP: bomb = Arc round, velocity = the aircraft's velocity (+ ejection) — gravity until the ground
  FP-->>FP: impact ⇒ DetonationNotification ⇒ AreaEffect (the library warhead)
  AA->>AM: Egress route, or orbit (Hold)
```

*The AI's release is exact because the predictor steps the same gravity the flight uses (`BallisticsSystem`), so slice 1 needs no
guidance. A guided bomb arrives with the player's bombing (§8).*

### 4b. A helicopter route with a landing and a take-off

```mermaid
sequenceDiagram
  participant BR as FollowRoute (CGF, the helicopter's brain)
  participant AM as RotorcraftModel + AirPath (Muscle)
  participant NS as NavigationStatus (wire)
  BR->>AM: NavigationIntent { FollowRoute, RouteEntityId }
  AM->>AM: AirRoute.Compile (turn radius, height above ground)
  alt first waypoint is Ground and the body is landed
    AM->>NS: Phase TakingOff — lift to HoverHeight, then forward
  end
  AM->>AM: fly the smoothed path, nose tilt from acceleration, roll from curvature
  AM->>NS: before a Ground waypoint: Phase Landing — slow on the approach, hover over the point, descend
  AM->>AM: touchdown: Z = RestingPose on the gear, Airborne 0
  AM->>NS: Phase Landed (Seconds) · Unloading (Unload) · Loading (Pickup)
  BR->>BR: Unload: nobody aboard? · Pickup: the HoldUnit aboard? · Seconds: the Muscle times it
  BR->>AM: Flags.ReleaseHold (the Brain's condition met)
  AM->>NS: Phase TakingOff → the next waypoint
```

### 4c. The air assault and the rescue round trip

```mermaid
sequenceDiagram
  participant H as UH-60 doors off (404)
  participant SOP as squad SOP (commander, CGF)
  participant D as SquadDismount
  participant M as mission tree (the squad's task)
  participant E as SquadEmbark
  H->>H: route: in the air → LZ (Ground, Unload)
  Note over SOP: aboard ⇒ row "Ride" holds the task paused
  H-->>SOP: carrier Phase Unloading
  SOP->>D: row: aboard AND carrier Unloading ⇒ React SquadDismount
  D-->>SOP: nobody aboard ⇒ Success, the task resumes
  H->>H: empty ⇒ release, the route continues (or holds at a Pickup stop for the squad)
  M->>M: SquadMarch(objective) → recover (a member: CarryCasualty of the downed man) → SquadMarch(LZ)
  M->>E: SquadEmbark(H) — members Embark, the carrier does LoadCasualty into a seat
  E-->>M: all aboard ⇒ Success (mission done)
  H->>H: Loading and the squad aboard ⇒ release ⇒ take off, fly away
```

*Insert-only is the first five rows; the round trip adds the last five. The follow-up order is simply the squad's task — no special
air-assault order.*

## 5. The aircraft route (B1, B7)

| rule | why |
|---|---|
| the route is the existing `RoutePlan` entity; a waypoint gains `Kind { Pass, Ground }`, `HeightAgl` (> 0 ⇒ a flyer holds that height above the terrain; 0 ⇒ `Position.Z` as today), `Hold { None, Seconds, Unload, Pickup }`, `HoldSeconds`, `HoldUnit` (network id) | B1: one route type; a ground unit ignores the new fields |
| the wire: the fields are APPENDED to `MapRoute.Waypoint` (R-169, reported); the scenario save writes them (`RoutePlanTranslator`) | the route is already replicated; the Muscle must have the kinds to land |
| `NavigationIntent` gains `RouteEntityId` (the route's network id, appended); `FollowRoute` writes it; the Muscle compiles its own path (air) or pool id (ground) | ⭐ fixes CE-2171 for ground units too; the local pool id stays local |
| `AirRoute.Compile`: the waypoints → horizontal arcs of the aircraft's turn radius (`CornerRounding.Round`, navmesh null) → heights sampled above the terrain (`GroundHeightAt`) at each point, blended linearly along the path | B2: a smooth path the AI follows exactly; the existing rounding, no second smoother |
| a **Ground** waypoint: the helicopter lands on it (Landing → touchdown on `RestingPose` → Landed / Unloading / Loading) and takes off when the hold ends; a route that STARTS on a Ground waypoint with the body landed takes off first | B7: the user's "if it starts on the ground … take off; ends on the ground … land" |
| holds: **Seconds** is timed by the Muscle; **Unload** (nobody aboard) and **Pickup** (`HoldUnit`'s members aboard) are judged by the helicopter's Brain (it knows rosters), which sets `Flags.ReleaseHold` | the Muscle has no rosters; one bit on an existing field |
| a fixed-wing aircraft ignores Ground waypoints in v1 (warning) and orbits the last point (B9) ⛔ SUPERSEDED `2026-12-22` where the route ENDS on the ground by a runway: it lands ([Airfields §16c](DESIGN_Airfields_And_Runways.md)) | no runways yet |
| the editor (ui, CE-2172): the gizmo fixed to Z-up, plus per-waypoint height, kind and hold | the route tools cannot set a height today — ⭐ **BUILT `2026-10-14` (ui)**: CE-2172 Z-up in all three route gizmos ([DESIGN_Map_3D_Mode §6n](../../DESIGN_Map_3D_Mode.md)), CE-1096 the waypoint editor on every authoring host ([ROUTES1 §11.4](../routes-1/ROUTES1-DESIGN.md)) |

### 5a. As-built — slice 1 (E2, `2026-10-14`)

```mermaid
classDiagram
  direction LR
  class IRouteSource { <<★ Fdp.Toolkits Navigation>> TryGetTrajectory(repo, routeNetId, out poolId) · TryGetRoute(repo, routeNetId, waypoints, out loop, out version) }
  class NavRouteWaypoint { <<★ record struct>> Position · TargetSpeed · Kind · HeightAgl · Hold · HoldSeconds · HoldUnit }
  class HrotRouteSource { <<★ Hrot.Core Map>> network id → entity → RouteTrajectoryCache (current Version only) / RoutePlan }
  class NavigationIntentBridgeSystem { <<existing, grows>> +RouteSource · pending FollowRoute orders, retried each tick }
  class RouteTrajectoryCache { <<existing>> TrajectoryId · CompiledVersion }
  class RoutePlan { <<existing>> }
  class SharedTranslatorPack { <<existing, grows>> +MapRouteEgress · +MapRouteIngress }
  class KinematicTranslatorPack { <<existing, shrinks>> −MapRouteEgress }
  IRouteSource <|.. HrotRouteSource
  IRouteSource ..> NavRouteWaypoint
  NavigationIntentBridgeSystem --> IRouteSource
  HrotRouteSource ..> RouteTrajectoryCache
  HrotRouteSource ..> RoutePlan
  SharedTranslatorPack ..> RoutePlan : replicates
```

*What the picture shows that prose hid: the Muscle resolves the route through a seam, because `Fdp.Toolkits` (the bridge) cannot
reference `RoutePlan` (Hrot.Core) — and the plan only reaches the Muscle because the MapRoute pair now sits in the pack EVERY role runs.*

| as built | why / deviation |
|---|---|
| ⭐ **deviation:** the waypoint enums (`RouteWaypointKind`, `RouteHold`) and an `IRouteSource` seam live in `Fdp.Toolkits` (`Navigation/RouteSource.cs`); Hrot.Core implements it (`HrotRouteSource`), SimHost injects it (`SimHostCoreLogicPack`) | the bridge and the slice-2 air follower are in `Fdp.Toolkits`, which cannot see `RoutePlan`; the seam keeps the route model in Hrot.Core |
| the brain's `FollowRoute` writes `RouteEntityId` and no longer waits for a local pool id when it has one (`Action_WriteFollowRouteChannel`) | the pool id is LOCAL; an in-process host (no route network id) keeps the old path |
| the bridge uses ITS OWN pool id for `RouteEntityId`, only from a cache compiled at the plan's current `Version`; until then the order is PENDING and retried each tick (cleared on time travel) | the route can arrive after the order (separate topics) |
| ⭐⭐ **CE-2171 had a SECOND cause, confirmed on a split cluster:** `MapRouteEgressTranslator` was only in `KinematicTranslatorPack` (Muscle) — a scenario route is created and owned by CGF, so SimHost never got the plan. Both MapRoute translators moved into `SharedTranslatorPack` | 📄 ROUTES1 §6 always said "SimHost + IG"; the `MapVisualOverlay` pair made the same move |
| wire (R-169): `MapRoute.Waypoint` + `Kind`, `HeightAgl`, `Hold`, `HoldSeconds`, `HoldUnit` (appended); `NavigationIntent` + `RouteEntityId` (appended). The save writes the air fields only when set (enums as strings) | old scenarios and old samples read as Pass / no hold |
| rails: `RoutePlanTranslatorTests.B1_TheAirFields_RoundTrip_AndAPlainWaypointKeepsTheDefaults` · `MapRouteTranslatorTests.B1_TheAirFields_CrossTheWire_OutAndIn` · `NavigationIntentEgressTranslatorTests.CE2171_AFollowRoute_PublishesTheRouteEntity` · ⭐ `EntityOrdersAcrossNodesTests.CE2171_AFollowRoute_OnASplitCluster_DrivesTheRoute` (CGF brain, SimHost body, a scenario route) | the integration rail is the CE-2171 confirmation: red at the base, green after |

### 5b. As-built — slice 2, the helicopter (E3, `2026-10-14`)

```mermaid
stateDiagram-v2
  [*] --> Start
  Start --> TakingOff : on its gear
  Start --> Flying : airborne
  Start --> Holding : a stop at s 0, on the ground
  TakingOff --> Flying : at the path height
  Flying --> Landing : reached a Ground stop
  Flying --> Holding : reached a hold or the end
  Landing --> Holding : touchdown on the gear
  Holding --> TakingOff : released, on the ground
  Holding --> Flying : released, airborne
  Holding --> Done : released, last stop
  Done --> [*]
```

*What the picture shows that prose hid: there is ONE place a route stops (Holding) — a landing is only the way into it, and a take-off
only the way out. Every hold kind (Seconds, Unload, Pickup, none) leaves the same way, so the end of the route is just the last hold.*

| as built | why / deviation |
|---|---|
| `AirMotionSystem.RouteSource` (the E2 `IRouteSource`, one `HrotRouteSource` shared with the ground bridge in `SimHostCoreLogicPack`) compiles the body's `AirPath` (managed, `GlobalComponentIds.AirPath = 378`, Transient) when the order, the route or its version changes — from where the body is, with an approach leg when it is > 1 m from the first waypoint | the design drew `AirRoute.Compile(RoutePlan, …)`; `Fdp.Toolkits` cannot see `RoutePlan`, so it reads the seam's `NavRouteWaypoint`s |
| ⭐ **`2026-10-26` — CE-4046 ② (the replay census, [H0 §2](../../DESIGN_Replay_Census_H0.md)): `AirPath` is SPLIT.** ⛔ SUPERSEDES "managed, Transient" above and the class box's `Phase · HoldUntil`: `AirPath` is now an immutable `record` holding only the route identity + geometry (`Points`, `S`, `Speed`, `Curvature`, `Stops` as `ImmutableArray`), replaced whole when the route is recompiled; the follower — `Stage`, `Progress`, `SpeedNow`, `NextStop`, `HoldLeft`, `ReleaseArmed`, `Dropping`, `Pitch`, `Roll`, `OrbitCenter`, `OrbitAngle` — is the unmanaged **`AirFollower`** (`GlobalComponentIds.AirFollower = 476`), reset to `AirFollower.Start` (release armed) on each compile and passed `ref` to the models | ⛔ the managed path was mutated IN PLACE every step ⇒ a delta frame never carried it (LOSSY); a record per step would allocate per aircraft per frame. Both models' suites unchanged (108/108) |
| ⭐ **deviation:** `CornerRounding.Round(…, shiftOut: false)` — a plain fillet tangent to the original legs, passing a corner at R·(1/cos(φ/2) − 1) | the shift (C3) is a ground clearance rule, and with it the leg between two rounded corners KINKS (measured: curvature 0.0225 at a junction for R 60 m). Ground callers keep the default |
| ⭐ **deviation:** a Pass waypoint with `HeightAgl` 0 flies at `Position.Z` but never below the hover height over the ground; a Ground waypoint's approach is at the hover height | the draw tool writes Z 0 (CE-2172): "as today" would fly the route along the ground |
| straight legs sampled every 20 m so the height follows the terrain (`MotionFrame.Terrain`, `WorldQuery.Of`); the follower's climb is capped at `ClimbMps` | — |
| speed: ±3 m/s² along the path (braking ≤ 6), slowed to √(2·a·d) for the next stop and to √(g·tan 30° / κ) for the tightest curve within its braking distance | B2 "eased, no instant velocity" |
| attitude: pitch = −atan(a/g), roll = −atan(v²κ/g) (left turn ⇒ left side down), each ≤ 20° / 30°, eased at 40°/s, drawn through `BodyGeometry.Rotation` | B3 |
| touchdown: Z and attitude from `BodyGeometry.RestingPose` on the gear, `Airborne = 0`; a live body WITH gear on the ground takes off again (a point move climbs straight to the hover height first; manual takes off on Vertical > 0 and sets down on its gear); a body WITHOUT gear that is down stays down (the spent drone) | `Airborne` was the drone's "spent" flag; gear separates the two meanings |
| `DroneImpactSystem` skips a flyer in TakingOff / Landing / Landed / Unloading / Loading | a landing meets the ground and the men waiting beside it on purpose |
| `NavigationIntent.ReleaseHold` = `Flags` bit 2: a LEVEL, consumed once per hold — after a release the next hold needs the bit cleared and set again | the Brain may leave it set; a stale release must not skip the next pickup |
| `NavigationPhase` + `TakingOff 5 · Landing 6 · Landed 7 · Unloading 8 · Loading 9` (appended; the wire carries a byte) | the SOP rows (slice 3) read them |
| `FlightParamsDto` + `HoverHeightM` (30) · `TurnRadiusM` (0 ⇒ top speed / turn rate); the doors-off UH-60 (404): `Gen.Locomotion` Rotorcraft + `Gen.Flight` (70 m/s, climb 8, hover 30 m, turns 60 m) | ⭐ the plain UH-60 (400) too, as built `2027-01-01` (CE-18141, found walking T89). ⛔ SUPERSEDED: "stays a static body" — the picker offers it first, it has a brain and takes orders, and a *Move* to it stopped the whole program |
| rails: `RotorcraftModelTests.B7_ARouteFromTheGround_TakesOff_FliesAndLands_OnItsGear` · `B7_AGroundWaypoint_HoldsUntilReleased_ThenTakesOff` · `B2_TheSmoothedPath_PassesEveryWaypoint_WithinTheTurnRadius` (all three red with the follower off) · `NedTkbBuilderCombatTests.B7_TheDoorsOffBlackHawk_FliesRoutes_OnItsGear` | — |
| ⚠ not built here: a route change mid-flight restarts the follower from where the body is (the hold state is not carried over); the brain's release (slice 3, behaviors) | — |

### 5c. A point move clears what stands on its line (CE-3740, `2026-12-21`) — build-state: BUILT

📐 **Why:** an FPV cruising 60 m above the ground on its way to a mortar flew into a 73.5 m office tower (demo-city, `front-seen-then-struck`) —
a rotorcraft's point move held its height above the ground and saw no structure. The brain never reads the geometry (R-2037), so the clearance
is the motion's, as GCAS is the fixed-wing autopilot's (`DESIGN_Air_Combat.md` AC-4). User: *"yes, build the climb-over rule"*.

```mermaid
sequenceDiagram
    participant A as AirMotionSystem
    participant R as RotorcraftModel.Autonomous (point move)
    participant C as RotorcraftModel.ClearAhead
    participant W as IWorldQuery
    A->>R: the frame
    R->>R: heading, speed and climb toward the point (as before)
    R->>C: nose direction, flat distance to the point, speed, climb rate
    C->>W: SurfaceZ(here, top) above its height? (under a roof: no rule)
    loop every 4 m, up to 6 s ahead (30-250 m), never the last 20 m
        C->>W: SurfaceZ(x, y, top) — the roof, tower or hill there
    end
    C-->>R: climb to the highest top + its clearance, and the speed the climb makes in time
    R->>R: vz = max(vz, climb), along = min(along, that speed — braking at its acceleration)
```

*What the picture shows that prose hid: the rule sits AFTER the move's own height control, so it only ever raises the climb and lowers the speed —
the move is otherwise unchanged; and the last 20 m before the point are never looked at, so a strike onto a roof still lands.*

| rule | why |
|---|---|
| over what stands on its line it keeps the height it has above the ground here, at most 10 m (at least 1 m) | a drone 2 m above open ground stays there (and follows a rise 2 m over it); a 60 m cruise passes a 40 m roof untouched. ⛔ First build counted a top only when it reached the flyer's height less 3 m — over the roof it then stopped counting it and sank to 2.9 m above it (the rail caught it) |
| a flyer under a roof (indoors, a hangar) is left alone | the top there is its own ceiling |
| only the POINT move; the route (§5b) is unchanged, and it climbs OVER, never around | the measured case; flying around a tower is a route's business |
| allocation-free: `SurfaceZ` with a top hint, not `DescentRules.HighestSurface` (it allocates the surface list) | the hot path rule |

rails: `RotorcraftModelTests.CE3740_APointMove_ClimbsOverATowerOnItsLine_AndArrives` · `CE3740_ALowFlyerStaysLow_AndAStrikeStillComesDownOntoARoof`;
live: `front-seen-then-struck` row (5).

## 6. Flight models (A1, A8, A9, B2, B3)

| model | Autonomous (AI) — "faked to look believable" | Manual (player) — "controllable by a non-expert" |
|---|---|---|
| **RotorcraftModel** (grows) | follows `AirPath`; speed eases with an acceleration limit (no instant velocity); nose pitch ∝ −acceleration, roll ∝ curvature × speed²; the take-off / approach / hover / descend / touchdown phases (§5) | today's controls + hover hold when the keys are released + the same tilt drawn |
| **FixedWingModel** ★ | follows `AirPath` kinematically at `CruiseSpeed` (≥ stall); bank = atan(v²·κ / g) eased by a roll rate; pitch = the path's climb angle; overflies a point (never stops) | **mouse-aim**: the plane turns toward the camera's look — the model banks itself (coordinated), levels out when centred, cannot stall (speed ≥ `StallSpeed`), throttle on W/S; on the existing `ManualDrive` fields (Yaw = look heading, Vertical = desired pitch, Forward = throttle), no wire change |

| rule | why |
|---|---|
| the AI and the player use DIFFERENT controllers on one body state (`SimTransform`, `SimVelocity`, `FlightState`) | B2/B3: the user allowed them to differ; a hand-over (possess / release) keeps the pose |
| the attitude is in `SimTransform.Rotation` (yaw · pitch · roll) | the 3-D map and the IGs draw what the body says — a banking plane looks like one |
| turning radius: plane `v² / (g·tan MaxBank)` (150 m/s at 60° ≈ 1.3 km); helicopter a fixed `TurnRadiusM` (~60 m) | the route's arcs and the run-in geometry use the same number |
| the first plane type is an **attack aircraft** (A-10 / Su-25 class, ~150 m/s), not the F-16 | map scale: an F-16 needs several km to turn |
| the station: a `ControlScheme.FixedWing`; the camera follows the body's attitude (both flyers); the HUD per scheme (speed, height, heading; bomb cue later) | Entity Control M-4 answered; the camera today is yaw-only (`PossessionStation.cs:262-269`) |

### 6a. As-built — the plane (E4, `2026-10-14`)

| as built | why / deviation |
|---|---|
| `FixedWingModel` (MD-H's row in `MotionModelTable`, no longer "fail loudly"): a route = the SAME `AirPath` a helicopter flies, compiled at cruise² / (g·tan max bank) (`FlightParams.TurnRadius`), flown kinematically at the route's / the intent's / the cruise speed clamped to [stall, top] and eased ±5 m/s²; roll −atan(v²κ/g) ≤ max bank, eased at 60°/s; pitch = its climb (capped by `ClimbMps`) | A1 / B2 |
| the end of a route: a left-hand circle of the turn radius beside the last point, entered with the frame's leftover travel (Arrived, still flying) · a point (`MoveTo`): turn to it at the steepest bank, circle it once there · no order: straight and level | B9: planes never stop |
| a Ground waypoint or a hold on a plane's route is flown over / ignored, with a warning, when `AirMotionSystem` compiles the path ⛔ SUPERSEDED `2026-12-22` where the route ENDS on the ground by a runway: it lands ([Airfields §16c](DESIGN_Airfields_And_Runways.md)) | B9 (v1: no runways) |
| ~~`Manual` = straight and level at cruise until slice 6~~ ⛔ SUPERSEDED by §6b (E5 built the mouse-aim pilot) | — |
| `FlightParamsDto` + `StallSpeedMps` · `CruiseSpeedMps` · `MaxBankDeg`; the attack plane **405 "A-10C Thunderbolt II"**: FixedWing, cruise 150 / stall 60 / top 200 m/s, bank 60° (≈ 1.3 km turns), routes 300 m over the ground, 600 hp, four Mk-82 on a `Bomb` mount, gear for the 3-D map | §6 "an attack aircraft, not the F-16" |
| rails: `FixedWingModelTests.A1_APlane_FliesItsRoute_BanksInTheTurns_AndNeverStalls` · `B9_AGroundWaypoint_IsFlownOver_NotLandedOn` · `A1_APlane_ToldAPoint_TurnsToIt_AndCirclesIt` · `NedTkbBuilderCombatTests.A1_TheAttackPlane_IsAFixedWing_WithFourBombs`; `RotorcraftModelTests.CE2168_*` re-pinned (FixedWing is moved now, Surface still fails loudly) | ⚠ the speed floor is checked on displacement per frame to 1 %: a turning frame's chord across a 15°-sampled arc is that much shorter than the distance flown |

### 6b. As-built — the pilots, backend half of slice 6 (E5, `2026-10-14`)

| as built | why / deviation |
|---|---|
| `FixedWingModel.Manual` — **mouse-aim** on the existing `ManualDrive` axes (no wire change): `Yaw` = the absolute heading looked along · `Vertical` ∈ [−1, 1] × the climb angle (≤ 25°, and ≤ asin(climb rate / speed)), the nose eased at 20°/s · `Forward` = the throttle, **HELD** (R-3007): + speeds it up toward top, − slows it toward stall, at the type's acceleration × the push; 0 keeps the speed it has | B3: a non-expert flies the plane by looking where to go; ~~0 ⇒ cruise, ±1 ⇒ top / stall~~ ⛔ SUPERSEDED (three speeds only from W/S keys) |
| the turn is **coordinated**: the pilot asks for a turn rate of (heading error ÷ 1.5 s), up to the steepest bank; the bank is eased at 60°/s, and the yaw follows the bank (g·tan bank / v); the wings level as the error closes, and the yaw never passes the look | "the model banks itself, levels out when centred" |
| it cannot stall: the speed is clamped to [stall, top] whatever the throttle and the nose say | B3 |
| **a crash is not a warhead** (R-3007): `DroneImpactSystem` bursts mount 0 only for a flyer with `Gen.Flight DetonatesOnImpact` (the FPV drone); any other aircraft that meets the ground or a body is destroyed and comes to rest. No ground floor: a hand-flown plane can still fly into a hill | ~~the A-10 bursts its Mk-82 rack on a crash~~ ⛔ SUPERSEDED — found reporting E5, decided by the user |
| `RotorcraftModel.Manual` — today's direct axes (Forward / Lateral × top speed, `Yaw` absolute, `Vertical` × climb) **plus the tilt a route draws**: the nose down ∝ forward speed (≤ 20°), rolled ∝ strafe (≤ 30°) and into the turn (atan(v·ω/g)), eased at 40°/s, drawn from the body's actual speed. ⭐ **R-3007:** the axes ask for a velocity the body reaches at its type's `Gen.Flight AccelMps2` (FPV drone 15, UH-60 3; 0 ⇒ 3); keys released ⇒ it brakes to a hover and holds it there (no drift) and levels. The same rate eases a route's speed and a point move (braking √(2·a·d) for the point) | B3 "today's controls + hover hold + the same tilt"; ~~no acceleration limit (instant velocity)~~ ⛔ SUPERSEDED — a drone and a UH-60 cannot share one response |
| 🔒 **User, `2026-10-14`** on the E5 findings: *"Accepting your lean for the aircraft crash. Accepting adding the MK82 bomb."* — then, on the acceleration and the throttle: *"keep json, accel yes, throttle yes"* (R-3007, `CE-3202`) | the decisions folded into the rows above |
| `RotorcraftModel.TiltOf(q)` — the pitch and roll of a `BodyGeometry.Rotation`, shared with `FixedWingModel` (its roll reading is corrected for pitch: left.Z = sin roll · cos pitch) | one reader of the attitude |
| rails: `FixedWingModelTests.B3_TheMouseAimPilot_TurnsToTheLook_BanksItself_AndLevelsOut` · `B3_ThrottleBack_AndNoseUp_NeverStalls` · `RotorcraftModelTests.B3_AHelicopter_UnderManualDrive_TiltsAsItFlies_AndHoldsItsHover` · R-3007: `R3007_ADroneAndAHelicopter_ChangeSpeed_AtTheirOwnAcceleration` · `FixedWingModelTests.R3007_TheThrottle_IsHeld_AnySpeedBetweenStallAndTop` · `DroneImpactSystemTests.R3007_AnAircraftThatIsNotAMunition_Crashes_WithoutABurst` | the station half (`ControlScheme.FixedWing`, camera attitude, HUD) is ui's — ⭐ **BUILT `2026-10-14` (ui, CE-1095)**: [DESIGN_Entity_Control §8f](../../DESIGN_Entity_Control.md) (the view banks; its pitch stays the look's — argued there) |

## 7. Orders and the one attack behaviour (B4, B5)

| order (one set for every aircraft) | resolves to (`AirPlatform<Order>`, R-278) | what it does |
|---|---|---|
| **Move** (point) | `AirPlatformMove` | fly there ⭐ at the height the order gives when it is ≥ 30 m above the surface there (CE-15016, `2026-12-31`: `AirOrderNodes.OrderedAgl`, the one reading, `MoveToLocation` of a plane uses it too), else at the type's cruise height; ⭐ the surface is the ground or the WATER over it, never the sea bed; arrive = hold there (orbit / hover) |
| **Follow route** (existing `FollowRoute`) | unchanged name, air arm | §5 |
| **Hold** | `AirPlatformHold` | a plane orbits where it is; a helicopter hovers |
| **Attack** (entity) | `AirPlatformAttack` → `AirAttack` | the profile from the table, the target tracked |
| **Strike** ★ (point; optional target entity, ingress, egress) | `AirPlatformStrike` → `AirAttack` | the profile from the table, the point fixed |

`AirAttackProfiles.Pick(locomotion, the mount AmmoChoice picks for the target, target kind)`:

| aircraft | best mount for the target | profile |
|---|---|---|
| plane | Bomb | **LevelBomb** (slice 1) · DiveBomb (an unguided bomb vs a small target, later) |
| plane | Gun · Rockets | GunRun · **RocketRun** (slice 6, §9d) |
| helicopter | Atgm, target armour | PopUp (the V4 exposure cycle, vertical: hide low, climb to sight, fire, sink) |
| helicopter | Rockets · Gun (fixed) | **RunningFire** (slice 6, §9d — rockets, then the gun) |
| helicopter | a side-traversing turret | DoorGunOrbit |
| drone (FPV) | its warhead | Dive (FPV §3's sequence; B5) |

| rule | why |
|---|---|
| a params DTO (`AirAttackParams`) carries the profile and every number; an asset or a scenario overrides any of them, including the profile (R-3001); 0 / NaN = automatic | the user: "by parameters of one attack behavior"; RTS sends only the order |
| **Strike** is a new order kind (`OrderKind.Strike`, `[Order(Gesture = GroundClick)]`), the first after Move / Attack / Hold | Attack takes an entity (`OrderDtos.cs:46-54`); mortars / artillery can fulfil Strike later (catalogue AIR-1 / SQD-9) |
| the run-in: start point = the target − `RunInDistanceM` along `RunInHeadingDeg` (automatic: from the aircraft's bearing); `RunInDistanceM` ≥ 2 turn radii | A2: the heading comes from geometry, not from the movement order |
| weapons: the behaviour flies, the weapon brain fires (R-261) — the gun / rocket runs fire when the target is in the nose cone and in range; the bomb by the Release profile (§8) | one weapon path for the AI and the player |
| FPV §2's `FpvAttackNodes` / `FpvAttackState` are NOT built; the drone's attack is the Dive profile with the same phases (Route → Search → Pursue → Dive) and `DroneTargetDecision` as its target pick | B5: one air-attack loop |

### 7a. The air weapons — slice 6a (backend, handoff)

```mermaid
classDiagram
  class WeaponMountDto {
    <<existing TKB>>
    Category
    TurretIndex = -1 fixed
    Loadout
    +FixedConeDeg ★ 0 = no cone
  }
  class WeaponCategory {
    <<existing enum>>
    Autocannon = 3
    Bomb = 8
    +Rocket = 9 ★ appended
  }
  class BodyAim {
    <<existing>>
    HoldsFire(person twist)
    +OutsideFixedCone(world, unit, mount, point) ★
  }
  class AimAndFireExecutor {
    <<existing>>
    HoldOf() gains the cone ⇒ OutOfArc
  }
  class FireAtPointExecutor {
    <<existing>>
    ShootAtPoint() gains the cone when obeyArc
  }
  class FireProcessingSystem {
    <<existing, unchanged>>
    A4 Air-domain launch adds the carrier velocity
    unguided MissileDto flies straight
  }
  class MunitionTkbCatalog {
    <<existing>>
    +6023 GAU-8 HEI ★
    +6024 GAU-8 API ★
    +6025 Hydra-70 HE rocket ★
  }
  class NedTkbCatalog {
    <<existing>>
    405 A-10 + GAU-8 mount ★
    +406 AH-64 class ★ chin M134 turret, Hydra pod
  }
  AimAndFireExecutor ..> BodyAim : the cone
  FireAtPointExecutor ..> BodyAim : the cone
  NedTkbCatalog ..> WeaponMountDto : states FixedConeDeg
  NedTkbCatalog ..> MunitionTkbCatalog : AmmoTkb / Loadout
```

*What the picture shows that the prose hid: nothing new flies — the cone is a HOLD in the two executors the AI already fires through,
and the rocket and the shell ride the existing A4 launch (`FireProcessingSystem` is not touched).*

```mermaid
sequenceDiagram
  participant B as AirAttack GunRun / RocketRun (behaviors)
  participant AF as AimAndFireExecutor / FireAtPoint (brain)
  participant BA as BodyAim.OutsideFixedCone
  participant FP as FireProcessingSystem (muscle)
  B->>AF: fire mount m at the target (rounds = the ripple)
  loop each frame on the run-in
    AF->>BA: target inside the nose cone? (3-D: body forward incl. pitch)
    BA-->>AF: outside ⇒ OutOfArc (Running, nothing spent)
  end
  AF->>FP: WeaponFireIntent (inside the cone)
  FP->>FP: Air domain ⇒ v = muzzle / rocket speed along the aim + carrier v (A4)
```

| who calls it each frame | |
|---|---|
| `AimAndFireExecutor` / `FireAtPointExecutor` | the weapon channel's dispatcher on the **brain** (CGF; one world in `--mode editor`) — the same path every AI shot takes |
| `FireProcessingSystem` | the **muscle** (SimHost — the node whose role composes combat), from the replicated `WeaponFireIntent` |

| decision (backend, inside the approved slice 6a) | rejected — one line |
|---|---|
| **AW-1** a fixed mount's arc is `WeaponMountDto.FixedConeDeg` (0 = none): the half-angle around the **unit body's 3-D forward** (pitch included — a plane dives its gun onto the target); outside it the AI's aimed and at-point rounds are held `OutOfArc` (Running, nothing spent); the operator is never held (M-2: he points the aircraft) | a ±5° `TurretDto` — a part entity and a `WeaponTask` that slews a gun that cannot slew · `BodyAim.HoldsFire` widened to vehicles — its twist is a person's |
| **AW-2** the A-10's GAU-8 = ONE mount, `Autocannon`, a two-round loadout: **6023 HEI** (the library's `30mm HE` — area burst for soft targets) and **6024 API** (the library's `30mm APFSDS` — the nearest penetrator); `AmmoChoice` picks per target (M8) | two mounts (the brain would pick a gun, not a round) |
| **AW-3** `WeaponCategory.Rocket = 9`, appended: the per-shot profile; NOT fired per press — a held trigger keeps firing at the cooldown, so the player's ripple is the hold and the AI's is the action's round count | a rocket as `Autocannon` (no profile can tell a pod from a gun) · per press (one rocket per click) |
| **AW-4** **6025 Hydra-70 HE**: an unguided `MissileDto` (700 m/s, 6 s) with the warhead of a NEW library entry `70mm rocket HE` (he, 70 mm, 4.5 kg warhead, 1.04 kg explosive — public M151 figures); the scatter is the mount's `DispersionMils` | a hand-typed `WarheadDto` (a second source of blast / fragment numbers) — the Mk-82 precedent (CE-3201) |
| **AW-5** **406 AH-64-class** (`Heli_AH64`): DIS 1.2.225.20 (attack helicopter) so the air classes resolve; Rotorcraft flight like 404; mount 0 a chin **M134** on turret 0 (traverse ±110°, elevation −60…+11°), mount 1 the **Hydra pod** (fixed forward, cone 8°) | a 30 mm M230 chin gun — the handoff asks for the minigun the demo shows |
| **F4** ⭐ the passenger list widens to **12** seats (🔒 user, `2026-10-14`: *"extend the wire capacity … No problem extending"* — the list is sent only on change) so 404 keeps 8 riders and gains 2 door stations + 2 door gunners | ~~4 of the 8 seats become door stations~~ (404 would carry 4 riders) |

⭐ **`2026-11-18` (ui, CE-1960) — "the operator is never held" now means he points the AIRCRAFT, never the gun:** an operator's round at a point outside the cone goes ALONG THE BORE at the aim's distance (`BodyAim.IntoFixedCone`, applied in `FireAtPointExecutor.ShootAtPoint` when `obeyArc` is false). ⛔ Before, it flew straight to the point — 📐 measured in the editor: a possessed Viper aimed behind fired every M61 round toward its tail. Rail: the same `F1_…` (extended).

⭐ **As built (backend, `2026-10-14`) — AW-1…AW-5 exactly as above.** Rails: `AimAndFireExecutorTests.F1_AFixedForwardMount_FiresOnlyInsideItsNoseCone`
· `FireProcessingSystemTests.F3_FromTheAir_TheShellAndTheRocket_KeepTheCarriersVelocity_TheRocketFliesUnguided_ARippleScatters` ·
`NedTkbBuilderCombatTests.F1_TheAttackPlane_CarriesTheRackAndAFixedForwardGau8_HeiAndAPenetrator` · `…F2_TheAttackHelicopter_HasAChinMinigunTurret_AndAFixedRocketPod`
· `…F2_B7_TheAttackHelicopter_FliesARoute_FromItsGear_ToItsGear`. Also: the cone holds the AI's BLIND rounds too (`FireBlind`), and the
possession HUD names a `Bomb` and `Rocket` mount. The rack stays mount 0 of 405, so `AirAttackProfiles.Pick` (LevelBomb) is unchanged.
⭐ **F4 as built:** the passenger list is 12 wide ([Entity Interactions §7.4](../../DESIGN_Entity_Interactions.md)); 404's seats 8–11 are
per side a door gunner (rifleman) and a `Door` station with an M134 operated by him — the DoorGunOrbit profile's two guns; its 8 riders
are unchanged. Rail `CreateEntityRequestSystemTests.F4_APlacedDoorsOffBlackHawk_HoldsTwoM134s_AndTwoDoorGunners_ItsRidersSeatsStayFree`.
⚠ **`2026-10-15` (ui, CE-1106 — a cross-lane data edit):** the gunner's seat sat at |Y| 0.95, inside the drawn fuselage; it now sits in the
door like the riders (|Y| 1.05, `SitLegsOut`) and the station stands in front of him (|Y| 1.35, Z −1.1: the pintle pivot at his lap — ⭐ `2026-10-30` 40 cm lower than the first Z −0.7, user: at his chest the gun blocked a possessed gunner's view). Seat
indices, roles, presets and arcs unchanged ([DESIGN_Map_3D_Mode §6u](../../DESIGN_Map_3D_Mode.md)).

### 7b. Weapon choice, a moving target, how long an Attack lasts — 🔒 `2026-10-15` (R-2020)

🔒 **User, `2026-10-15`:** *"weapon selection depends on the target type. Point target usually cary a reason why to strike it - building
or bridge or bunker or runway or something - this should come together with the target coordinates. Entity target is covered already
(entities carry Dis entity type)."* · on B12: *"accepted … but not using non-reasonably strong or expensive ammo or weak or
collateral-damage sensitive targets"* · *"moving target accepted"* · *"attack duration - accepted"* → B12–B14 in §10 · *"w1-w4 accepted"* · *"support for firing flares/chaffs would be good"* · *"structure damage will come as another programme"* ([founded](../structure-damage/DESIGN_Structure_Damage.md), CE-2181; W1 chooses the weapon, nothing is damaged until it lands).

| 📐 measured `2026-10-15` | code | design |
|---|---|---|
| `StrikeOrder` carries a point and an optional entity — no target kind | `OrderDtos.cs:72-118` | — ⇒ W1 |
| `AmmoChoice.ValueOf` = expected damage ÷ max health — the STRONGEST round wins; no munition has a cost | `AmmoChoice.cs`; `Tkb/Domain/*.cs` (no cost field) | Missiles and Ammo §2 (D-I) ⇒ W2 |
| no collateral rule; the friend checks are `LineOfFire.BlockedByFriendly` (the line) and indirect fire's 600 m `DangerClose` (the point) | `FireAtPointExecutor.cs:163`, `IndirectFireBehaviors.cs:29` | Indirect Fire FM-5 ⇒ W3 |
| no structure is damaged by anything (no building / bridge / bunker damage) | search `BuildingDamage\|Destructible\|StructureDamage`: 0 | R-2019: *"destructible buildings later, backend's call"* |
| the unguided aim has no lead | `Fdp.Toolkits/Combat`: the only lead is the guided dive geometry | ⇒ B13 leads in the behaviour |

| 🔒 APPROVED `2026-10-15` (*"w1-w4 accepted"*) | decision | rejected — one line |
|---|---|---|
| **W1** a point target's kind | `StrikeOrder.TargetKind` (enum, appended): `Unspecified` · `Personnel` · `Vehicles` · `Building` · `Fortification` (bunker) · `Bridge` · `Runway`; `Unspecified` on a terrain building's footprint ⇒ `Building`; it picks the weapon class (W2) | a free-text reason (no rule can read it) · a DIS cultural-feature type (no TKB entry for a point) |
| **W2** enough, not most | per munition a relative **cost** (TKB, backend — CE-2186, handoff; one sufficiency rule in `AmmoChoice` the mount pick also calls); the choice = the CHEAPEST weapon whose expected effect on the target reaches the need (an entity: `ValueOf`; a point: the kind's weapon class), else the most effective | the strongest round always (a bomb on a rifleman) · cost only (a gun on a bunker) |
| **W3** collateral | a weapon is out when a friend or a `Neutral` stands within its warhead's injury radius of the aim point (Mk-82 ≈ 27 m), re-checked each pass; `DangerClose` on the order overrides, as for artillery | a target-kind flag (collateral is who is near NOW, not what the target is) |
| **W4** a helicopter's Attack | fire from a **battle position**: an EQS point that sees the target from beyond every known threat's reach (`BeyondThreatRange`, V3), reached low; unmask, fire, remask, move to another before firing again (A9's pop-up, for any weapon that outranges the threats); RunningFire only when no such point exists; never hover where it is | hover and shoot from where it is (today's `PlatformAttack` fallback — a stationary helicopter in RPG range) |

### 7c. Air targets — what can hit an aircraft today, measured `2026-10-15` (CE-2179)

🔒 **User, `2026-10-15`:** *"soldiers should be able to attack air targets, like the rpg to helicopters (can be from buildings for
example), bullets agains low flying aircraft and drones"* · *"measure the unknowns"*. 📐 Probe: every aircraft type through the production
translator set (`TkbTranslatorSet.Base()`, `HrotEnvironment.CreateTkb()`), its collider and health read back.

| type | collider layer · radius · height | health | a bullet ray can meet it |
|---|---|---|---|
| UH-60 (400) | **none** (no flight descriptor) | **none** | ⛔ |
| FPV drone (403) | 2 · 0.3 · 0.3 | 10 | ⛔ |
| doors-off UH-60 (404) | 0 · 1.5 · 3.5 | **none** | ⛔ |
| A-10 (405) | 2 · 2.0 · 4.5 | 600 | ⛔ |
| AH-64 class (406) | 2 · 1.2 · 3.0 | 800 | ⛔ |
| rifleman · M1 (for comparison) | 3 | 25 · 3000 | ✅ |

| finding | code | consequence |
|---|---|---|
| 🔴 **no bullet or unguided rocket can hit any aircraft.** A round's ray masks out `BulletCollisionLayer` = 2; `CombatTkbTranslator` ORs its combat layer — also **2** — onto the collider; a ground type also has the entity layer 1 (`VehicleKinematicsTkbTranslator`) and so stays hittable, a flyer (`FlightTkbTranslator`, layer 0) ends on 2 alone | `CombatConstants.cs:74`, `BallisticsSystem.cs:215`, `CombatTkbTranslator.cs:25,72`, `Flight.cs:90`, `RaycastSolverSystem.cs:153` | ⇒ **CE-2182** (backend). ⚠ the V8 counter-drone fire (Vehicle Exposure Cycle §8) has never been able to hit its drone |
| ✅ the hit test itself works in 3-D: a vehicle-class collider is met only inside its height band (feet … feet + height) | `RaycastSolverSystem.cs:158-165` (M1) | once the layer is fixed, a round at a flying hull hits it |
| ✅ blast and fragments DO reach an aircraft that has health: `AreaEffectSystem` walks every live `Health` entity, 3-D distance to its body points | `AreaEffectSystem.cs:101-113` | an air-burst or a near ground burst under a low helicopter hurts it; the two UH-60s (no health) are immune |
| ✅ soldiers see and remember aircraft, and their fire picks one: the threat ranking has no air filter; `PostureNodes.Fire` aims at the top threat; a person's aim has no elevation limit | `ThreatRankingDecision.cs`, `PostureNodes.cs:430-466`, `BodyAim.cs` | the targeting half of "soldiers attack air targets" exists |
| ⛔ no lead: a round is aimed where the target IS — a 60 m/s helicopter at 300 m is ~24 m on by the time a bullet arrives | `Fdp.Toolkits/Combat` (the only lead is guided dive geometry) | a soldier hits only a hovering or slow aircraft; the lead is the same led point as B13, in the aim path |
| ~~⛔ a killed aircraft does not fall~~ ⛔ **WRONG — SUPERSEDED by §7c-i (backend, `2026-10-15`)**: I read `RotorcraftModel.cs:53` (the hover with no intent) and missed the dead-body branch above it — a killed helicopter FALLS (`RotorcraftModel.Falling`), a plane falls ballistically (`FixedWingModel.Fall`), both since M7. The one real hole was `DroneImpactSystem`'s ground-phase skip (a death while landing fell through the ground) — fixed in AT3 | ~~`LocomotionDispatcherSystem.cs:56-71`, `RotorcraftModel.cs:53`, `FixedWingModel.cs:49`~~ | ⚠ a reading of the line nearest the question, not the whole method — the WHOLE-FIELD READ rule |
| ⚠ the plain UH-60 (400) has no flight model and no health; the doors-off UH-60 (404) flies but has no health | `NedTkbCatalog.cs` (`DefineAircraft` adds no combat platform) | both need a health and armour entry before anything can down them |

🔒 **APPROVED `2026-10-15` (R-2021)** — *"accepted you leans on 'What's missing' please record them and update the design. write handoffs."*
→ B15–B18 in §10, handed to backend: Air Targets handoff.

| # | decision | owner · row | rejected — one line |
|---|---|---|---|
| **AT1** | a round has its OWN collision bit (not 2): the combat layer then means "can be hit" — one constant; every combat-only body (flyers, and any other — weapon systems checked) becomes hittable | backend · CE-2182 | layer 1 in `FlightTkbTranslator` only (the shared bit bites the next type) |
| **AT2** | a direct-fire round at an AIRCRAFT is aimed at the LED point (target position + velocity × the round's flight time, solved twice); ground targets unchanged; one helper, `TargetLead.Point`, used by the aim path AND by `AirAttack` (B13) | backend (aim path) · CE-2183; the helper: behaviors, first step of B13 | lead for every target (moves every ground-combat number) · a lead inside each caller (two predictors) |
| **AT3** | a killed aircraft falls: no lift, its velocity kept, gravity; the existing `DroneImpactSystem` crashes it on the ground (destroyed, no burst unless it is a munition); its riders die with it (embarkation I-2c) | backend (Air module) · CE-2184 | hover / fly on (today) · delete it at death (no wreck, no crash, breaks `Health ≤ 0` = dead) |
| **AT4** | both UH-60s (400, 404) get a health and armour entry in the catalogue | backend (catalogue) · CE-2185 | — |

⚠ Also measured, NOT approved: the A-10 and the AH-64 have health but NO armour entry (every round penetrates once AT1 lands) — the
handoff asks backend for numbers; they come back to the user.

#### 7c-i. As-built — AT1, AT2, AT3, AT4 (backend, `2026-10-15`; handoff)

```mermaid
classDiagram
  class CombatConstants { <<existing>> +BulletCollisionLayer = 4 (was 2) · +CombatCollisionLayer = 2 «new public» }
  class CombatTkbTranslator { <<existing>> ORs CombatCollisionLayer onto a combat platform's collider · stamps one (2.5 m) when none exists }
  class FlightTkbTranslator { <<existing>> a flyer's collider, layer 0 }
  class FireProcessingSystem { <<existing>> a round's collider on BulletCollisionLayer }
  class BallisticsSystem { <<existing>> a round's ray: mask = ~BulletCollisionLayer }
  class RaycastSolverSystem { <<existing>> a round skips a static obstacle (R-243) · NEW skips a WeaponSystem (WeaponSystems.IsWeaponSystem) }
  class AirMotionSystem { <<existing>> a dead body: the model's fall (RotorcraftModel.Falling / FixedWingModel.Fall) }
  class DroneImpactSystem { <<existing>> a dead flyer that meets the ground rests there · NEW the ground-phase skip is for LIVE flyers only }
  CombatTkbTranslator ..> CombatConstants
  FireProcessingSystem ..> CombatConstants
  BallisticsSystem ..> CombatConstants
  FlightTkbTranslator ..> CombatTkbTranslator : the flyer's collider, then the combat bit
  BallisticsSystem ..> RaycastSolverSystem : bullet ray
  AirMotionSystem ..> DroneImpactSystem : same frame, after
```

*What the picture shows that prose hid: AT1 is ONE constant moving — the round leaves the combat layer's bit — and everything that
"can be hit" follows from the translators that already OR the combat bit; the only new rule is the weapon-system skip that keeps
today's behaviour for the 13 bodies the move would otherwise expose.*

```mermaid
sequenceDiagram
  participant H as HealthApplicationSystem (Brain)
  participant D as LocomotionDispatcher (Brain)
  participant A as AirMotionSystem (the node owning the position)
  participant I as DroneImpactSystem (same node)
  participant E as EmbarkedStateSystem
  H->>H: Health ≤ 0 (replicated to the Muscle)
  D->>D: CanMove lost ⇒ OnExit: NavigationIntent None (the reported phase is left as it was)
  E->>E: the vehicle's Health ≤ 0 ⇒ every rider killed (I-2c, R-271)
  loop each frame while airborne
    A->>A: dead ⇒ Falling: v.z −= g·dt (rotorcraft: the horizontal speed decays 0.5/s), p += v·dt
    I->>I: the swept segment meets the ground ⇒ Airborne 0, v 0, at rest (no burst unless a munition, R-3007)
  end
```

*What the picture shows that prose hid: nothing NEW was needed for the fall itself — the dead branches of both models and the rest-on-ground
already existed (`4e4cd78b3`, M7); the one hole was the impact's ground-phase skip, which a death in the Landing phase fell through.*

| AT | as built | deviation / finding |
|---|---|---|
| **AT1** (CE-2182) | `BulletCollisionLayer` = **4**; `CombatConstants.CombatCollisionLayer` = 2 (public, the translator's constant). Measured through the production translators (every TKB type): the FPV, A-10, AH-64 and (AT4) the doors-off UH-60 end on layer 2 and are met; soldiers and vehicles stay on 3 (unchanged) | ⚠ **13 more bodies sit on the combat layer alone — every weapon system (600–612: M2, DShK, M134, Javelin, NLAW, LAW, Kornet, TOW, sentry gun, three mortars, the 105 mm)** — with the 2.5 m fallback collider and NO height, standing at a host's seat or on a carrier (Weapon Systems §6). Made hittable they would take the rounds meant for the pickup or the man ⇒ ⭐ a round SKIPS a weapon system (`RaycastSolverSystem`, beside the obstacle skip) — today's behaviour kept; fragments and blast still break it (CE-3203). A real hit on a deployed weapon needs a real collider: proposal to the user, not built |
| **AT3** (CE-2184) | already built by M7: `RotorcraftModel.Falling` (gravity, horizontal decay 0.5/s), `FixedWingModel.Fall` (ballistic), `DroneImpactSystem` rests a dead flyer on the ground, `EmbarkedStateSystem` kills the riders (I-2c). ⭐ Fixed: `DroneImpactSystem` skipped every flyer in a ground phase (TakingOff … Loading), alive or dead — a helicopter killed on its way down kept `Landing` and fell through the ground; the skip is now for a LIVE flyer only | the handoff's "it hovers (`RotorcraftModel.cs:53`)" read the hover line under the fall check — measured: a killed helicopter falls (rails below) |
| **AT3** (CE-4860, `2026-12-10`, backend) | ⭐ A dead flyer falls THROUGH another aircraft in flight. Before, `DroneImpactSystem` stopped it at the first collider its fall entered, and an airborne jet's counted too. The winner chasing the wreck (R-10028's own note) put its collider on the wreck's path, so the wreck came to rest in mid-air (`Airborne` 0, velocity 0). unreal-ig saw a Fulcrum hang at 4 018 m in `ac-dogfight-2v2`. Now a dead flyer skips a body whose `FlightState.Airborne` is 1; a LIVE flyer still meets one (AC-13a). 📐 Measured `2026-12-10`: in a stepped preview and a live run, all four wrecks fell to the edge-clamped ground (839 m / 215 m; live 827 m / 816 m). The mid-air case needs the chase, so the rail builds it: `DroneImpactSystemTests.CE4860_AWreckFallsThroughAJetInFlight_ALiveJetStillCrashesIntoIt` (red-proved). Scenario row `ac-dogfight-2v2` *the wrecks come down*. |
| **AT2** (CE-2183) | `FireProcessingSystem.LedAtAircraft`: a STRAIGHT round (a bullet, a shell, an unguided rocket — not an indirect / bomb arc, not a guided missile) fired at a unit in the AIR domain is aimed at `TargetLead.Point` (behaviors' one predictor) from the round's origin at its speed (the rocket's own, else the mount's muzzle velocity), the shooter's velocity when it flies (A4) and the target's as this node knows it (`ReplicatedMotion`); a ground target is unchanged | ⚠ **deviation — the lead is on the MUSCLE, not in `AimAndFireExecutor`**: a shot at a UNIT is aimed by the firing node at fire time (`AimPoint.Middle` of the target, `FireProcessingSystem.cs:125`) — the Brain's aim point is never read for it, so leading it there would change nothing. The firing node also holds the aircraft's own motion. Rail in the fire path's suite (`FireProcessingSystemTests`), not `AimAndFireExecutorTests` |
| **AT4** (CE-2185) | both UH-60s (400, 404): `WithCombat` health **800**, blast susceptibility **0.8** (the AH-64 class's — no public damage model for a UH-60) **and `WithBehavior`** (a brain) | ⚠ the brain is REQUIRED, not optional: Health is in the Brain ownership group and only the Brain node applies damage — `HrotOwnershipGroupsTests.…_CE523` went red without it. ⚠ the static UH-60 (400) has no flight model ⇒ its collider is the 2.5 m fallback with no height (a circle at any altitude); harmless on the ground, noted |

**Rails** (the features' own suites): `RaycastSolverSystemTests.CE2182_ARoundFiredUpAtAnAircraft_MeetsIt` · `…_RoundsNeverMeetEachOther` ·
`…_AWeaponSystemOnItsCarrier_IsNotMet_TheManIs` · `NedTkbBuilderCombatTests.CE2182_AnAircraft_IsOnTheCombatLayer_SoARoundMeetsIt` (403, 405, 406,
404) · `…CE2185_ABlackHawk_CarriesHealth` (400, 404) · `RotorcraftModelTests.CE2184_AHelicopterKilledMidRoute_FallsToTheGround_InTheFreeFallTime_AndRestsThere`
· `…CE2184_AHelicopterKilledWhileLanding_DoesNotFallThroughTheGround` · `…CE2184_APlaneKilledAt300m_FallsAlongItsTrack` · `FireProcessingSystemTests.CE2183_ARoundAtACrossingHelicopter_IsLed_AGroundVehicleIsNot`. Riders: the existing
`EmbarkedStateSystemTests.CE3110_I2c_AVehicleDestroyed_KillsThePassengers_…`.

**Armour faces — ✅ APPROVED and BUILT `2026-10-21` (R-3028; 🔒 user: *"Those 3 approved"*; `CE-2185`)** (mm RHA-equivalent per face, the
`ArmorModel` columns; public figures, rounded, not verified against a primary source; rail `NedTkbBuilderCombatTests.CE2185_*`):

| type | front · side · rear · top | basis |
|---|---|---|
| A-10 (405) | 25 · 25 · 10 · 10 | USAF fact sheet: the titanium cockpit "bathtub" and flight-control armour survive direct hits up to 23 mm |
| AH-64 (406) | 20 · 15 · 8 · 8 | Boeing: crew armour against 12.7 mm, critical components tolerant to 23 mm |
| UH-60 (400, 404) | 8 · 6 · 4 · 4 | Sikorsky / US Army: the airframe and crew seats against 7.62 mm; rotor and drive tolerant to 23 mm |

📐 **What it means through the one rule** (`ArmorModel.PenetrationChance` = (pen/armour − 0.8) / 0.4, clamped): 5.56 mm ball (pen 5) never
defeats the A-10's or AH-64's faces, nor the UH-60's front (8) — 7 % on its side (6), always on its rear and top (4); 7.62 mm (pen 8) half
the time on the UH-60's front, always on its side; the 12.7 mm AP round (pen 25) the A-10 half the time, the AH-64 and UH-60 always; every
cannon passes all. ⚠ An earlier line here said rifle ball "would pass a UH-60's skin" — true of its rear and top only.


### 7d. Air defence — the frame (CE-2179; `2026-10-15`) — build-state: DESIGN (the engine half dispatched as a FRAME)

🔒 User: *"anti aircraft missile system as well so aircraft can be threatened and destroyed"* · *"support for firing flares/chaffs"* ·
*"soldiers should be able to attack air targets"* · *"include the threat avoiding/evasive action into the attack programmes"*. 📐 Searched
`docs/` + `.dev/` (MANPADS · Stinger · Igla · SAM · anti-aircraft · air defence · flare · chaff · countermeasure · decoy): no design;
code: no countermeasure or decoy anywhere, `GuidanceKind` = Unguided · Command · FireAndForget (`MissileDto.cs:8`).

```mermaid
graph TD
  subgraph SimHost["SimHost (Muscle) — backend, CE-2187…CE-2190"]
    GR["GuidedRoundSystem: + InfraRed seeker · + proximity fuze · + decoy seduction (SimRng)"]
    CM["CountermeasureState + decoys (DispenseCountermeasureIntent)"]
    MW["missile warning ⇒ the target's brain (a sensor change, cross-node)"]
  end
  subgraph CGF["CGF brain — behaviors, CE-2191"]
    AA["AirAttackNodes: warning ⇒ flares + break + abort and come round · battle position"]
    GD["MANPADS team · ZU-23 crew: the aimed path at an aircraft"]
  end
  GD -- "WeaponFireIntent (IR missile, 23 mm)" --> GR
  GR --> MW
  MW -- "warning" --> AA
  AA -- "DispenseCountermeasureIntent" --> CM
  CM -- "decoys in the seeker cone" --> GR
```

*What the picture shows that prose hid: the loop crosses nodes twice (the warning to the brain, the dispense back) — so both ends are
events, and the decision WHEN to dispense stays with the aircraft's brain while the physics of a seduced seeker stays on the SimHost.*

| # | decision | ⭐ lean | why |
|---|---|---|---|
| AD1 | the MANPADS | Stinger- and Igla-class munitions on a carried launcher weapon system (the Javelin pattern), a new `GuidanceKind.InfraRed`, `MissileDto.TargetDomain` (Air / Ground) | only an IR seeker can be decoyed by a flare; the domain keeps the weapon choice honest both ways |
| AD2 | how a SAM kills | a proximity fuze on the warhead (`ProximityFuzeM`) | a SAM rarely strikes the hull; AT1's hull hit stays for guns and rockets |
| AD3 | flares and chaff | dispensers on the aircraft type; the BRAIN raises the dispense; the SimHost spawns decoys and a homing round with the decoy in its cone re-targets by its seeker's rejection chance, drawn once per salvo (`SimRng`) | the decision is behaviour, the physics is the engine's; deterministic for replay |
| AD4 | the warning | a sensor change on the target's brain (bearing, seeker kind, time to impact), beside V8a's `AirThreat` | the reaction needs it on the BRAIN node; one sensor path |
| AD5 | the AA gun | a ZU-23-2 weapon system (Ground, Pintle), high elevation, fast traverse, no proximity fuze — AT2's lead does the work | the commonest light AA; it rides the technicals the demos already use |
| AD6 | the radar SAM | ✅ DESIGNED `2026-11-15` in [DESIGN_Radar_SAM.md](DESIGN_Radar_SAM.md) (R-4258, READY-TO-BUILD) — was: ⏸ later — tracked as **CE-7020** (parked, `2026-11-13`; the city battle's air threat) — a design question for the user once AD1–AD5 land; chaff is built to the decoy against a test radar round | keeps the batch to what the user asked for |

Dispatched: `HANDOFF_Behaviors_To_Backend_Air_Defence.md`
(CE-2187 MANPADS + IR · CE-2188 flares / chaff · CE-2189 warning · CE-2190 ZU-23-2); behaviors' half is CE-2191.

### 7e. Air defence, the behaviour half — the aircraft's answer to a missile (CE-2191, `2026-10-15`) — build-state: BUILT (evasion) · the ground half §7f

🔒 User: *"include the threat avoiding/evasive action into the attack programmes"* · *"work on the behaviors and demo scenarios
autonomously … take decision yourself"* (`2026-10-15`). Basis: §7d (AD1–AD5, the frame), backend's
[report](../../blueprints/batches/REPORT_Backend_Air_Defence.md) and BS-1 §5.4c (*the dispenser is a weapon*: a release is
`Countermeasures.Release`, one decoy per call — ⚠ the report's `DispenseCountermeasureIntent` was retired the same day).

```mermaid
classDiagram
  class AirAttackNodes { <<existing, grows>> +Run() · +DecoyFor(seeker) DecoyKind? · -NewWarning() · -BeginEvade() · -Evade() · +DecoySalvo 4 · +MinEvadeS 4 · +EvadeMarginS 2 · +EvadeHeightAglRotor 25 · +EvadeDragFraction 0.3 }
  class AirAttackState { <<existing, grows>> +WarnedAt · +EvadeUntil · +Decoys · +Resume }
  class MissileWarning { <<existing, backend CE-2189>> At · From · BearingDeg · Seeker · TimeToImpactS }
  class MissileWarningSensingSystem { <<existing, backend>> the warning event ⇒ MissileWarning on the brain }
  class Countermeasures { <<existing, backend BS-1 §5.4c>> +Release(world, unit, DecoyKind) bool · +Left() }
  class LocomotionMoveTo { <<existing>> +Issue() · +Status() }
  class CountermeasureSystem { <<existing, SimHost>> the dispenser's fire request ⇒ a decoy; seduction }
  MissileWarningSensingSystem --> MissileWarning : writes
  AirAttackNodes ..> MissileWarning : reads (a newer At = a new missile)
  AirAttackNodes ..> Countermeasures : one decoy per interval
  AirAttackNodes ..> LocomotionMoveTo : the break, then the come-round
  Countermeasures ..> CountermeasureSystem : WeaponFireIntent on the dispenser mount
```

*What the picture shows that prose hid: nothing new is wired — the behaviour reads backend's component and calls backend's one release
function; the only new thing is a stage inside the ONE attack node (B4), so every profile (bomb run, rockets, gun run, door-gun orbit)
gets the same answer for free.*

```mermaid
sequenceDiagram
  participant S as SimHost (GuidedRoundSystem)
  participant W as MissileWarningSensingSystem (CGF)
  participant A as AirAttackNodes.Run (CGF, the attacking aircraft)
  participant D as Countermeasures / CountermeasureSystem
  S->>W: MissileWarningEvent (launch: from, seeker, time to impact)
  W->>A: MissileWarning.At newer than WarnedAt
  A->>A: StopFire · Resume = orbit or run-in · EvadeUntil = At + max(TTI, 4 s) + 2 s
  A->>A: MoveTo the beam point (90° to the missile, 0.3 away, 1.5 km, a helicopter at 25 m)
  loop every frame until 4 decoys or EvadeUntil
    A->>D: Release(Flare | Chaff) — false inside the dispenser's interval
  end
  A->>A: now ≥ EvadeUntil ⇒ the orbit resumes · else ++Passes, Choose, a fresh run-in (StageToRunIn)
```

| decision — ⭐ taken autonomously (`2026-10-15`) | why | rejected — one line |
|---|---|---|
| **E1** a stage inside `AirAttackNodes.Run`, entered from ANY stage | the pass must resume; B4 says one attack behaviour | a separate evasion behaviour (the attack would lose its pass state) |
| **E2** the decoy follows the warned seeker: flares ⇐ infra-red, chaff ⇐ radar, none ⇐ command / fire-and-forget | only a matching decoy seduces (AD3); a SACLOS missile follows the gunner's sight | flares for everything |
| **E3** a salvo of 4, one per dispenser interval (120 rpm ⇒ 2 s), from the moment of the warning | a seeker takes a decoy only while it is in its cone — early is best; 4 of the AH-64's 60 | one flare (one 20–30 % draw) · all at once (one interval apart is the mount's rule) |
| **E4** the break puts the missile on the BEAM, 0.3 of it turning away, on the side nearer the heading; a helicopter dives to 25 m | the line-of-sight rate a 30°/s seeker cannot follow (backend's report §1); low hides it against the ground | turning straight away (a tail chase the missile wins) · into the missile |
| **E5** it holds until the time to impact + 2 s (at least 4 s); a newer warning re-breaks | the missile is past or spent; then the attack is worth flying again | a fixed time |
| **E6** then it comes round: the orbit resumes where it was (its turn kept); any other profile flies a fresh run-in and the aborted pass COUNTS (B14) | an attack that keeps meeting missiles ends after 3 passes, logged "driven off" | an uncounted pass (an AD site could hold it forever) |
| ⭐ **E6 as built `2026-12-11` (CE-2531) — a fixed-wing comes round on a run-in that CLEARS THE GROUND** | 📐 `ac-attack-evades`: after the break the A-10 was east of the truck, behind a 283 m ridge; the run-in from there at the gun run's 50 m met it and GCAS turned the pass away every time — no round, three passes, Failure. `AirAttackNodes.ClearRunIn` keeps the line from where it is when its last run-in metres stay above GCAS's floor for the attack height, else the last pass's line, else the first clear turn; none ⇒ as before. Fixed-wing only (a helicopter has no GCAS). Also the B14 come-round. Rail `AirAttackNodesTests.CE2531_*` |
| **E7** a warning older than its missile's flight is ignored | an attack that starts later must not break for a missile long gone | — |

⚠ **Not in this slice** (each a later row): an aircraft on a MOVE (not attacking) does not react · W4's battle position · the radar SAM (AD6).

| as built (`7579395cd`) | |
|---|---|
| ★ `AirAttackNodes`: `StageEvade` 5, `NewWarning`, `BeginEvade`, `Evade`, `DecoyFor`, the constants above · `AirAttackState.WarnedAt / EvadeUntil / Decoys / Resume` | as the class diagram |
| rails — `AirAttackNodesTests`: `S7e_AWarnedHelicopter_StopsFiring_DropsFlares_BreaksOntoTheMissilesBeam_ThenComesRound` (no round while it evades; exactly 4 flares inside 3 s, the chaff untouched; its track never closes on the missile — within 35° of square; at 25 m; the come-round pass ripples 8 rockets; Success) · `S7e_TheDecoyFollowsTheSeeker_ChaffForRadar_NoneForCommand_AStaleWarningIsIgnored` · `S7e_ADoorGunOrbitWarnedMidCircle_Breaks_ThenResumesTheSameOrbit` (the door gun silent while it breaks; the same orbit carries on; no pass counted; it fires again) | red-proved by 7 mutants: no evasion stage · chaff for IR · the break flown at the missile · no come-round · the orbit resumed as a run-in · flares for every seeker · a stale warning answered |

### 7f. Air defence, the behaviour half — the ground engages the aircraft (CE-2191, `2026-10-15`) — build-state: BUILT (rails) · live in `ua-air-defence`

⭐ **`2026-11-26` (CE-4699, backend): the aircraft ALREADY ENGAGED is kept while it is still seen and in the fight** (`AirSense.FireAt`) — the newest contact flipped between two aircraft seen on the same tick (equal `LastSeenTick`, memory order by score) and every flip restarted the aim. 📐 `ua-air-defence`: the Stinger's 6.33 s aim at the Apache reset to 0.05 s every tick from 36 s, the one missile went to the UH-60, the Apache was never warned; the row *"fires a missile"* passed on his RIFLE rounds — it now names the launcher and the Apache. Now PASS. Rail `AirDefenceNodesTests.CE4699_TwoAircraftInSight_TheEngagedOneIsKept_NotTheNewestEachFrame`.

📐 **Measured first** (live probes on `basic-desert`, `2026-10-15`): with an Apache flying a running-fire pass over them, a Stinger gunner
(202), an Igla gunner (203), two ZU-23 technicals (110) and a rifleman — with and without their default SOPs — **fired nothing at it**.
Two separate causes:

| | finding | where it went |
|---|---|---|
| ① | ⛔ `basic-desert` is a 600 m terrain (`bounds [0,0,600,600]`): the perception grid covers [0, 1000), so EVERY unit at x < 0 (where the first probe stood) is seen and heard by nobody — and nothing says so | a demo stands ON its terrain · ⇒ **CE-2194** (backend): the CE-2193 warning for the perception grid |
| ② | on the terrain, the units SEE the aircraft (visual sensor, memory) — but ⛔ no SOP row turns an air contact into fire: the infantry SOP has none, the vehicle SOP's is `ShelterFromAir` (drive under cover); and the threat ranking puts a ground contact first (0.34 against the Apache's 0.05) | ⇒ this section |

```mermaid
classDiagram
  class AirSense { <<new — extracted from ShelterFromAirNodes>> +Newest(world, self, now, ref airTick, ref lastAirAt, out at, out slot) Entity · +FireAt(world, self, ref EngageState, ref retryAt, air, now) }
  class AirDefenceNodes { <<new>> +CanEngageAir(ref EngageAircraftParams, self, world) bool «SOP condition» · +CanEngageAir(world, unit, minElevationDeg) bool · +EngageAircraft(ref EngageAircraftParams, ref EngageAircraftState, self, world) NodeStatus }
  class EngageAircraftBehavior { <<new library behaviour>> "EngageAircraft" — one stateful action }
  class ShelterFromAirNodes { <<existing>> SenseAir / FireAtDrone now call AirSense }
  class PostureNodes { <<existing>> +Fire(world, self, ref EngageState, cooldown, rounds, target) · +StopFiring() }
  class WeaponSystems { <<existing>> +Controlled() · +IsBroken() }
  class CombatTkb { <<existing>> +MountOf() · +TurretOf() · +MissileOf() }
  class BasicInfantrySop { <<existing asset, grows>> row 0: AirThreat ∧ CanEngageAir ⇒ React EngageAircraft }
  class BasicVehicleSop { <<existing asset, grows>> row 0: AirThreat ∧ CanEngageAir ⇒ React EngageAircraft (before ShelterFromAir) }
  AirDefenceNodes ..> AirSense
  ShelterFromAirNodes ..> AirSense
  AirSense ..> PostureNodes : aimed fire, the weapon brain picks the mount
  AirDefenceNodes ..> WeaponSystems : the carried launcher, the station gun
  AirDefenceNodes ..> CombatTkb
  EngageAircraftBehavior --> AirDefenceNodes
  BasicInfantrySop ..> AirDefenceNodes : condition
  BasicVehicleSop ..> AirDefenceNodes : condition
```

*What the picture shows that prose hid: there is still ONE "aircraft about" sense and ONE aimed fire at it (`AirSense`, extracted, not
copied) — the vehicle that shelters and the unit that stands differ only in what they do with their feet. And the weapon is never chosen
here: the weapon brain already picks the launcher at an aircraft and holds it at anything else (CE-2187's `TargetDomain`).*

```mermaid
sequenceDiagram
  participant P as Perception (CGF)
  participant S as the SOP (BasicInfantrySop / BasicVehicleSop)
  participant E as EngageAircraft (AirDefenceNodes)
  participant W as the weapon brain (AimAndFire, MountAuto)
  P->>S: SensorChange.AirThreat (an aircraft seen, rotors heard)
  S->>S: row 0 — SensedFresh(AirThreat) ∧ CanEngageAir (a SAM launcher, a gun ≥ 80°)
  S->>E: React EngageAircraft (UnderFire)
  loop each tick
    E->>E: AirSense.Newest — the newest air contact in memory
    E->>W: aimed fire at it while it is SEEN (the MANPADS locks on its 4 s aim)
  end
  E->>S: Success after 10 s with nothing in the air
```

| decision — ⭐ taken autonomously (`2026-10-15`) | why | rejected — one line |
|---|---|---|
| **G1** one library behaviour `EngageAircraft`: stand, fire at the NEWEST air contact while seen, never move; done after 10 s of a clear sky | an AA crew's job is the aircraft, not the ranking's top threat (a truck outranked the Apache 7 : 1) | firing at the top threat · `ShelterFromAir` for everyone (an AA gun that hides is no defence) |
| ⭐ **G1 as built `2026-12-11` (CE-2530) — the sky is clear only once no LIVE aircraft is remembered** | 📐 `ua-air-defence`: the ZU-23 lost sight of the UH-60 for 10 s, ended, and sat Idle 64 s with it 450 m off and seen again — the SOP's air row fires only when the COUNT of remembered air contacts rises, so a re-sighting never woke it. `EngageAircraft` now holds the clear-sky clock while `AirSense.Newest` finds a live air contact in memory (it still fires only while one is SEEN). Rail `AirDefenceNodesTests.CE2530_*` | publish `AirThreat` on a re-sighting (a perception change every SOP reads) · `ShelterFromAir` too (a hiding vehicle's job ends with the sensing) |
| ⭐ **G1 as built `2026-12-11` (CE-2529) — whether a unit may fire at an aircraft is ONE rule, `AirDefenceWeapons.MayFireAtAircraft`, asked by the brain AND the executor** | 📐 `ac-sam-dodge`: the Stinger left at tick 473 and the gunner's rifle fired at the F-16 662 m off at tick 475 — the aim-and-fire executor re-chooses a mount when the engaged one runs dry (WL-4 W-12a) and fell back to the rifle before the brain's air row (CE-4869) ran again. The rule (a real air-defence weapon with a round left, else the drone rule at that range) moved from `AirSense` to the toolkit; the executor's re-choice at an aircraft asks it and, refused, holds (`OutOfAmmo`). Rail `StarterPackIntegrationTests.CE2529_*` |
| **G2** the SOP row is gated by `CanEngageAir`: a SAM launcher whose missile may fire at the Air domain, or a gun whose turret elevates ≥ **80°** — on the unit or a weapon it controls (carried, station) | today: the MANPADS gunners and the ZU-23-2 (+90°) only | ≥ 60° — every M2 (70°) technical would stand instead of sheltering (changes V8) · any machine gun |
| **G3** the row goes FIRST in both SOPs, urgency `UnderFire` (as the drone row) | the aircraft is the threat that decides the next seconds | after the hit row (a shot-at AA crew would take cover from the aircraft it should fight) |
| **G4** a rifleman without AA keeps his old rows | a rifle at a helicopter is §7c's `PostureNodes.Fire` path when it is his top threat | a rifle-at-aircraft row (W4-adjacent; later) |
| **G5** the weapon is the weapon brain's choice (`MountAuto`) | CE-2187 already values a MANPADS at 0 against the ground and picks it against an aircraft | a mount named by the behaviour |

| as built | |
|---|---|
| ★ `AirSense` (extracted: `ShelterFromAirNodes.SenseAir` / `FireAtDrone` are one-line calls now) · `AirDefenceNodes.CanEngageAir` (×2) / `EngageAircraft` + deactivator · `EngageAircraftParams` (`ClearSeconds` 10, `MinElevationDeg` 80) · `EngageAircraftState` · `EngageAircraftBehavior` · `BehaviorNames.EngageAircraft` · row 0 in `BasicInfantrySop` / `BasicVehicleSop` (+ `airSense`, `airDefence` variables) | as the class diagram |
| rails — `AirDefenceNodesTests`: `CE2191_AMANPADSGunnerAndAZU23Technical_CanEngageAircraft_ARiflemanAnM2TechnicalAnATGMTechnicalCannot` (the REAL catalogue types, seat presets filled) · `CE2191_EngageAircraft_FiresAtTheAircraft_NotTheTopThreat_AndEndsWhenTheSkyIsClear` | |
| mutants — 6 / 6 red: any machine gun counts · the controlled weapons not walked · an ATGM launcher counted · fire at the top threat · never clear · a dead aircraft still about (entity liveness instead of Health) | ⚠ the Ground-domain SAM arm of `AirCapable` has no catalogue type to exercise it (no SAM launcher carries a Ground-only missile) — kept as the rule CE-2187's `TargetDomain` states |

## 8. The bomb (A3, A4, A6, B6)

| rule | why |
|---|---|
| a bomb is a munition (Mk-82 class, 500 lb, id 6022) whose warhead is `Indirect` + area (its own entry in the warhead library — as built §8a, `CE-3201`; ~~copied from the nearest entry~~) and a mount category `Bomb` | the Arc path already applies gravity and lands area warheads (`BallisticsSystem.cs:129-206`) |
| `FireProcessingSystem`: a shooter in the **Air domain** launches with its own velocity added (a bomb: the carrier's velocity + 1 m/s down; a gun / rocket: + its muzzle speed) | A4: ground shooters unchanged (no combat number moves) |
| `BombBallistics.Impact / Cue` step the SAME gravity at the SAME `dt` as `BallisticsSystem` (no drag) ⇒ the predicted impact is the real one | A3: one predictor; drag later keeps them identical |
| the weapon brain's **Release** profile: the grant waits while `secondsToRelease > 0` or the cross-track miss > the tolerance (10 m); then one bomb per pass | A6 / R-261: the behaviour flies, the weapon releases — the same for a player who holds the trigger |
| slice 1: unguided, exact AI release. Later: a GPS bomb = a new `GuidanceKind.Coordinate` in `GuidedRoundSystem` (predict the impact each frame, push sideways ≤ 1.5 g against the miss, gravity kept) — for the player's imprecise release; the laser (the designator as the round's "gunner") later still | the user: the laser is out of the first slice |

### 8a. As-built — the bomb and the release (E4, `2026-10-14`)

```mermaid
sequenceDiagram
  participant AF as AimAndFireExecutor (weapon brain)
  participant BB as BombBallistics
  participant FP as FireProcessingSystem
  participant BS as BallisticsSystem
  participant LK as LinearKinematicsSystem
  loop each frame on the run-in
    AF->>BB: ReleaseCue(body, velocity, target)
    BB-->>AF: impact reached the target? (seconds ≤ ½ dt, > −0.5 s, |cross| ≤ 10 m)
    AF-->>AF: no ⇒ AwaitingRelease (nothing spent)
  end
  AF->>FP: WeaponFireIntent (no sight, no aim clock)
  FP->>FP: Air-domain + Bomb ⇒ v = carrier + 1 m/s down, from the body, Arc
  loop the fall
    BS->>BS: v.Z −= g·dt
    LK->>LK: p += v·dt
  end
  BS->>BS: ground crossing ⇒ burst (Area)
```

*What the picture shows that prose hid: the predictor and the flight are the same two steps in the same order (gravity, then the move)
— that is the whole reason the predicted impact IS the flown one; and the release gate sits in the weapon brain, before the fire path
that every other weapon uses.*

| as built | why / deviation |
|---|---|
| `WeaponCategory.Bomb = 8`; munition **6022 "Mk-82 bomb"**: the library's own **`Mk-82 bomb`** entry (`ammo.json`: `he`, 273 mm, 227 kg, 94 kg TNT-equivalent, `indirect`) — blast lethal ≈ 9.1 m, injury ≈ 27 m, fragments reach ≈ 143 m | ~~the library's `120mm mortar HE` (3 kg)~~ ⛔ SUPERSEDED — `CE-3201`, R-3007 *"Accepting adding the MK82 bomb"*; the reference library stays embedded JSON (*"keep json"*) |
| `FireProcessingSystem`: an **Air-domain** shooter (`Locomotions.InAir`) — a Bomb leaves FROM THE BODY at the carrier's velocity + 1 m/s down (`BombBallistics.Launch`) and falls (Arc); any other round adds the carrier's velocity. A ground shooter is unchanged (A4, rail) | A4 |
| `BombBallistics.Impact / Cue / ReleaseNow` step gravity then the move at the sim's dt, exactly `BallisticsSystem` → `LinearKinematicsSystem` (the SimHost's order) | A3: rail flies a real bomb through `BallisticsSystem`: the burst lands within the burst stand-off of the prediction |
| the **Release** profile = the per-shot path (`WeaponBrainProfiles.For(Bomb)`), held by `AimAndFireExecutor.HoldOf` → `ActionReason.AwaitingRelease` (appended; aimed, not amber) until the cue; then released with no seen-now gate, no aim clock, no body twist, no friendly-line check. Release window: seconds ≤ ½ dt and > −0.5 s (a missed pass does not drop late), cross-track ≤ 10 m. One bomb per pass = the action's round count (or its cooldown). `FiresPerPress(Bomb)` = true | A6; ⚠ deviation: the window is half a second, not one frame, so a brain ticking slower than the sim still releases |
| rails: `BombBallisticsTests.A3_ThePredictedImpact_IsTheFlownImpact` (2 cases) · `A6_TheCue_SaysNow_WhenTheImpactReachesTheTarget` · `FireProcessingSystemTests.A4_AnAircraftsBomb_KeepsItsVelocity_AGroundShotDoesNot` · `AimAndFireExecutorTests.A6_TheReleaseProfile_WaitsForTheCue` | — |
| ⚠ not built here: `FireAtPointExecutor` (a strike on a POINT) has no release gate yet — the behaviour lane's `AirAttack` LevelBomb (slice 5) decides which executor it drives; the gate is one call (`ReleaseCue`'s `BombBallistics.ReleaseNow`) | reported to behaviors |

### 8b. As-built — the release crosses nodes with its time (`CE-2180`, `2026-10-15`)

⛔ **SUPERSEDES §8a's one-world picture for a split cluster.** §8a's sequence is one world: the cue and the fire are consecutive frames.
On a cluster the cue runs on the BRAIN node (CGF) and the bomb starts on the SimHost frames later — live, the Mk-82 burst 20.4 / 26.7 m
long at 150 m/s (§9c), i.e. 0.14–0.18 s of flight between them.

```mermaid
sequenceDiagram
  participant AF as AimAndFire / FireAtPoint (CGF, brain)
  participant EG as WeaponFireIntentEgressTranslator (CGF)
  participant IN as WeaponFireRequestIngressTranslator (SimHost)
  participant FP as FireProcessingSystem (SimHost, Input)
  participant BB as BombBallistics
  AF->>AF: ReleaseCue on ReplicatedMotion (the plane projected to simNow) says now
  AF->>AF: ReleaseAt = simNow + the cue's seconds (≤ 0 when the brain's tick noticed late)
  AF->>EG: WeaponFireIntent { RaisedAt = ReleaseAt }
  EG->>IN: WeaponFireRequest { …, RaisedAt } (DDS, frames later)
  IN->>FP: WeaponFireIntent { RaisedAt }
  FP->>BB: LateSteps(RaisedAt, now, frameDt) = n cue steps (1/60 s)
  FP->>FP: carrier stepped back n/60 s along its velocity (the release pose)
  FP->>BB: FlyFor(origin, Launch(v), n, 1/60) — gravity, then the move, n times
  FP->>FP: spawn the bomb there (Arc) — the path it would have flown from the release
```

*What the picture shows that prose hid: the time crosses, the pose does not — the SimHost owns the plane's motion, so it rebuilds the
release pose from its own state; and the catch-up is the flight's own two steps, so the bomb lands on the path the cue predicted.*

```mermaid
classDiagram
  class WeaponFireIntent { +double RaisedAt  "CE-2180, 0 = now" }
  class WeaponFireRequest { +double RaisedAt  "R-169 appended" }
  class BombBallistics {
    +LateSteps(raisedAt, now, frameDt, stepDt) int
    +FlyFor(ref p, ref v, steps, ground, dt) int
    +Impact() · Cue() · ReleaseNow()  "§8a, unchanged"
  }
  class ShotRecord { +RaisedAt · FiredAt · CaughtUpSeconds · OwedFrames · CaughtUpFrames · FrameDt }
  WeaponFireIntent ..> WeaponFireRequest : egress / ingress copy
  FireProcessingSystem ..> BombBallistics : a Bomb from an Air-domain shooter
  FireProcessingSystem ..> ShotRecord : GET /combat/shots
```

| as built | why |
|---|---|
| every brain-side producer stamps `RaisedAt = HitModel.Now` (synced sim time): `AimAndFireExecutor` ×2, `FireAtPointExecutor.ShootAtPoint`, `HiddenTargetThrow`; the muscle-side turret task leaves 0 (it fires where it is) | Dead Reckoning D4: what crosses nodes is stamped with synced sim time |
| ⭐ a **bomb's** stamp is the cue's own moment — `AimAndFireExecutor.ReleaseAt` = now + `Cue`'s seconds-to-release (clamped to the release window) — not the brain tick that noticed it | the brain sees "now" only on its tick; a slow brain releases up to one tick late (≈ 14 m at 10 Hz). The gate (`ReleaseCue`) is unchanged — the stamp decides nothing |
| `LateSteps = round((now − frameDt − RaisedAt) / (1/60))`, never < 0: a round started this frame starts from the carrier as of the previous frame (the motion has not stepped yet), so one world reads 0 — `B6`, `A3`, `A4` unchanged. ⭐ Counted and flown in the **cue's** step (`BombBallistics.DefaultDt`), not the frame's | 📐 live, the cloud SimHost ran **0.088 s** frames: whole frames left ±½ frame (±6.6 m) — the first cut (frame steps) burst 8.8 m short there. In the cue's step the bomb rejoins the exact predicted path; what remains is the slow frame's own integration of the rest of the fall |
| the carrier is stepped back along its **current** velocity, not carried on the wire | the SimHost owns the plane's motion; the run-in is a straight line (§9c freezes it 2.5 km out). ⛔ Rejected: the pose on the wire — the brain only has a projection of the SimHost's own state |
| `FlyFor` stops one step above the ground (`BallisticsSystem` bursts it next frame) | a very late intent on a low pass still bursts, never underground |
| only a **Bomb** from an Air-domain shooter is caught up | ⛔ Rejected: a fixed lead in the cue — it moves with the brain's period and the transport. A gun / rocket aims from where the SimHost has the shooter, so its trip moves nothing |
| `GET /combat/shots`: `raisedAt`, `firedAt`, `tripSeconds`, `caughtUpSeconds`, `owedFrames` / `caughtUpFrames` (cue steps), `frameDt` | the measurement, kept |
| 📐 **live `ua-air-strike` ① (`--mode all`, this cloud VM)**: before (behaviors' runs) 20.4 / 26.7 m long · frame-step catch-up: **3.0 m** (trip 0.362 s) and **8.8 m short** (trip 0.324 s, frames 0.088 s) · cue-step catch-up: **6.6 m long** (trip 0.285 s, frames 0.095 s — the brain's tick still late) · + the cue's own moment stamped (`ReleaseAt`): ✅ **3.9 m** (trip 0.237 s, 9 cue steps, frames 0.085 s; checks ①–⑤ all PASS) | ≤ 10 m acceptance ✅. ⚠ The cloud VM runs ~11 Hz frames; at 60 Hz the slow-frame integration term (what remains) is ≈ 6× smaller |
| rails: `BombBallisticsTests.CE2180_AnIntentReadNFramesLate_LandsWhereTheReleaseSaid` (n = 0, 9, 11, 40 — the burst where the raise predicted; ✅ red-proof: the catch-up off ⇒ 22.6 / 27.7 / 100.8 m long, n = 0 green) · `AimAndFireExecutorTests.CE2180_ASlowBrain_StampsTheCuesReleaseMoment_NotItsTick` (a 10 Hz brain) · `WeaponFireIntentEgressTranslatorTests.M8_TheLoadedRound_RoundTripsTheWire` (+`RaisedAt`) | — |

## 9. The air assault and the rescue round trip (B8, B10, B11)

| piece | rule | basis |
|---|---|---|
| the carrier | the doors-off UH-60 (404, 8 open seats) | built by ui (CE-1083) |
| riding | squad SOP row **Ride**: a member aboard ⇒ a reaction that holds (keeps the task paused); placed after the dismount row | the existing pause / resume of a reaction |
| getting out | squad SOP row: a member aboard AND the carrier's phase `Unloading` ⇒ React `SquadDismount` (existing) | Squad §5a; `Unloading`, not "landed", so a squad that has just boarded at a `Pickup` stop is not dismounted again |
| the follow-up | the squad's ordinary task (an order or the mission tree) resumes when the reaction ends | the user: "follow given orders … after disembarking" |
| boarding | ★ `SquadEmbark` (library, the mirror of `SquadDismount`): each member `Embark(vehicle)`; Success when all are aboard; Failure on a timeout. ⭐ CE-18062: an uncrewed vehicle's driver and gunner seats go to the squad (Airborne Insertion §11.14) | B10 |
| the casualty | a member carries the downed man (`CarryCasualty`, existing — any man down); at the vehicle ★ `LoadCasualty` puts him into a seat (`TryEmbark` seats an incapacitated man in a vehicle), so nobody boards while carrying | measured: a carrier boarding would nest the casualty |
| the mission | ★ an authored mission tree (BTree asset): Sequence { SquadMarch(objective) · SquadRecover(casualty) · SquadMarch(LZ) · SquadEmbark(helicopter) }, each step with its own params | B11: mission phases carry no per-step params (`MissionComponents.cs:42-60`) |
| the wait | the LZ waypoint: Hold `Pickup`, `HoldUnit` = the squad ⇒ the helicopter's brain releases when the squad's members (and the loaded casualty) are aboard | B10 |
| seats | 5 soldiers + 1 casualty ≤ 8 | the wire's 8 (`InteractionComponents.cs:16`) |

`SquadRecover` = the squad casualty-care play (Squad Tactics §7.4) pointed at a named casualty; ⚠ that the play accepts a non-member is
measured at build (the rule it calls, `CarryCasualty`, does).

### 9a. As-built `2026-10-14` — slice 3, first half (behaviors): `SquadEmbark` and `LoadCasualty`

| design said | built | why |
|---|---|---|
| ★ `SquadEmbark` (library, mirror of `SquadDismount`) | ✅ `SquadEmbarkBehavior` + `SquadEmbarkPlay` over `SquadEmbarkManeuver` (ManeuverKind **13**, one phase `In`, roles Boarding / Loading); `SquadEmbarkParamsJsonDto { vehicle, timeoutSeconds (0 ⇒ 60), speed }`; `MemberOrderKind.Embark = 6` with `MemberOrder.Target` = the vehicle; `SquadManeuverRunner.Board` | Success = every live member aboard THAT vehicle and carrying nobody (`AboardIt`; a unit member: all its members); Failure = the vehicle gone or the timeout |
| who gets what | a soldier → `Embark`; a soldier carrying a man → `LoadCasualty`; a unit member → `SquadEmbark` | the runner decides by `Embarkation.LoadOf`, so the play has one order kind |
| ★ `LoadCasualty` | ✅ the shared node `CarryNodes.LoadCasualty` (walk to the boarding point carrying → `PutDown` (action 10) → board HIM: action 1 with the new `EmbarkParams.Passenger`) + the library behaviour `LoadCasualty` = Sequence { `LoadCasualty`, `Embark` (self) } | ⚠ cross-lane, additive: `EmbarkParams.Passenger` (Fdp.Toolkits, appended; Null ⇒ the runner itself, so every existing caller is unchanged); the range is checked from the boarding man, the command names him |
| rails | `SquadManeuverTests.CE2173_SquadEmbark_EveryMemberIsToldToBoard_DoneWhenAllAreAboardThatVehicle` · `CE2173_SquadEmbark_ACarrierLoadsHisCasualtyFirst_AStragglerTimesOut_AGoneVehicleFails` · `EmbarkNodesTests.CE2173_LoadCasualty_PutsTheCarriedManDown_AndSeatsHimInTheVehicle` · `CuratedBehaviorRegistrarTests.SR_R2` (+2 names) | red-proved by 4 mutants: "aboard any vehicle", the carrier given plain Embark, the man not named as the passenger, the put-down skipped |

⭐ **Slice 5, first part — the order set (behaviors, `2026-10-14`):** `OrderKind.Strike = 4` + `StrikeOrder { Location (required), Target }`
(no RTS gesture — a ground click stays a Move); `AirPlatformMove` (every `AirPlatform`: the shared node `AirOrderNodes.FlyTo` issues ONE
3-D MoveTo to the point at `HeightAgl` above the ground — default 120 m — with a stated Z, then reports the move). 📐 Found: before it an
aircraft's Move resolved to `PlatformMove`, which moves ON THE SURFACE — a helicopter flew down to the ground point. Rails
`AirOrderNodesTests.B4_FlyTo_*`, `TacticalIntentResolutionSystemTests.B4_EveryAircraftsMove_*` (red before), `OrderVocabularyTests` (Strike
has one DTO), SR_R2 +1 — 3 mutants red. ⏸ `AirPlatformAttack` / `AirPlatformStrike` arrive with `AirAttack` (needs E4); a Strike to an
aircraft is refused until then. `AirPlatformHold` waits for the plane (a helicopter's `PlatformHold` already hovers).

### 9b. As-built `2026-10-14` — slice 3, second half (behaviors): riding, unloading, the hold release

```mermaid
sequenceDiagram
  participant SOP as BasicSquadSop (squad leader, CGF)
  participant HB as helicopter's FollowRoute node (CGF)
  participant FX as FollowRouteExecutor (CGF)
  participant RM as RotorcraftModel (Muscle)
  Note over SOP: every live member aboard ⇒ React SquadRide (Alert), the task waits
  RM-->>SOP: NavigationStatus.Phase = Unloading (the LZ)
  SOP->>SOP: row CarrierUnloading ⇒ React SquadDismount (Contact, replaces the ride)
  HB->>HB: AirHolds.ShouldRelease: Unloading and nobody alive aboard
  HB->>FX: FollowRouteParams.ReleaseHold = 1
  FX->>RM: NavigationIntent.ReleaseHold (a level, mirrored each tick)
  RM-->>HB: TakingOff, then the next waypoint
  Note over SOP: nobody aboard ⇒ SquadDismount Success ⇒ the squad's task resumes
```

*What the picture shows that prose hid: the release is decided by the HELICOPTER's brain from what it can see (its own passengers, the
route's `HoldUnit`), never by the squad — so the squad and the aircraft need no channel between them; and the bit is a LEVEL the executor
mirrors every tick, which is what lets the motion side re-arm for the next stop.*

| as built | why / deviation |
|---|---|
| ★ SOP rows (`BasicSquadSop`), in order: ① **`CarrierUnloading`** ⇒ React `SquadDismount` (Contact) · ② the existing under-fire-mounted row, now only for a carrier **on the ground and not at a Pickup** · ③ **`Riding`** ⇒ React ★ `SquadRide` (Alert) — then the old rows | ③ sits above the contact rows: a squad shot at in the air rides on. ② gated: 📐 before it the row dismounted a squad from a FLYING helicopter (`Embarkation.Disembark` has no airborne gate) |
| `Riding` = EVERY live member aboard a vehicle | ⛔ "any member" would pause the boarding when the first man is in |
| ★ `SquadRide` (library, Commander, no params): orders nobody, Running while `Riding`, Success the moment somebody is out | a reaction the task waits behind; the Unloading row (more urgent) replaces it |
| ★ `AirHolds` (`Hrot.AI.Behaviors`): `ShouldRelease` (Unloading ⇒ nobody alive aboard; Loading ⇒ every live member of the nearest Pickup waypoint's `HoldUnit` aboard THIS aircraft, `SquadEmbarkBehavior.AllAboard`; a Pickup naming no unit, or one this node cannot find, holds) · `OnTheGround` (a ground vehicle; an aircraft in `Landed` / `Unloading` / `Loading`, or within 1.5 m of the terrain with no landing phase) | the brain owns the rosters; the Muscle owns the landing |
| ⚠ cross-lane (`Fdp.Toolkits`, backend's E4 report left it to us): `FireAtPointExecutor` holds a BOMB for the release cue (`AimAndFireExecutor.ReleaseCue` gained a point overload) and skips the person's body-turn rule for it — a strike on a PLACE now releases as exactly as the aimed path | the `AirAttack` LevelBomb drives `FireAtPoint` |
| ⚠ cross-lane, additive (`Fdp.Toolkits`): `FollowRouteParams.ReleaseHold` (appended byte, 24 ≤ 32 bytes) · `FollowRouteExecutor` mirrors it onto `NavigationIntent.ReleaseHold` every tick (only a change is written) | the node writes the channel, the executor the intent (BS1-T020); no wire change — the bit is backend's E3 `Flags` bit 2 |
| rails: `SquadManeuverTests.CE2173_BasicSquadSop_ASquadInAFlyingHelicopter_RidesThroughFire_AndDismountsWhenItUnloads` · `CE2173_BasicSquadSop_BoardingIsNotPausedByTheFirstManIn_AndAtAPickupTheSquadStaysAboard` · `CE2173_TheHelicoptersBrain_ReleasesAnUnloadWhenEmpty_AndAPickupWhenItsUnitIsAboard` · `FollowRouteExecutorTests.CE2173_TheBrainsHoldRelease_ReachesTheIntent_AsALevel` · `BTreeCallShapeTests` (+2 NoParams rows) · `SR_R2` (+`SquadRide`) · and the bomb on a POINT: `AimAndFireExecutorTests.CE2173_ABombAtAPoint_WaitsForTheReleaseCue` | red-proved by 5 mutants: the dismount without the on-the-ground gate, Riding as "any member", a Pickup released on anybody aboard, the release mirrored only on entry, the FireAtPoint release gate off |

Still open in slice 3: `SquadRecover`, the rescue mission tree, and the two scenarios (`ua-air-assault`, `ua-air-rescue`).

### 9j. Slice 3c (behaviors) — the round trip: `SquadRecover` and the rescue mission — build-state: BUILT `2026-10-16` (both demos PASS live)

📐 INVENTORY (`2026-10-16`): `SquadCasualtyCarePlay` (`CasualtyCareBehavior.cs`) — the care play: coverers suppress, the medic
`CarryCasualty`s a ROSTER member (`CasualtyCare.Uncared` walks the roster only) to a cover point and puts him down; Done = he lies there ·
`CarryCasualtyBehavior` (`EmbarkBehaviors.cs`) = PickUp · MoveTo · PutDown · `SquadEmbarkPlay` gives a member CARRYING a man
`LoadCasualty` (seat him, then board) · `MissionPlan` (scenario, `Hrot.Core/Mission/MissionTypes.cs`) — ⭐ tasks carry their own
`behaviorParams` (the `ua-danger-crossing` Watcher runs Sentry ▸ MoveToLocation from one), so ⛔ the "mission tree (BTree asset)" of §9's
row is not needed: B11's "no per-phase params" is the toolkit `MissionPhase`, not the scenario plan.

```mermaid
classDiagram
    class SquadCasualtyCarePlay { <<existing ISquadPlay>> +Start() +PhaseComplete() +OrderFor() }
    class CasualtyCareParams { <<existing>> +Casualty +Medic +CasualtySlot ★+Destination ★+HasDestination ★+Keep }
    class SquadRecoverBehavior { <<NEW library, Commander>> +Resolve(SquadRecoverParamsJsonDto) +BuildTree() }
    class SquadRecoverParamsJsonDto { <<NEW>> +Casualty EntityRef +To +Speed }
    class MemberOrder { <<existing>> ★+Keep byte }
    class CarryCasualtyParamsJsonDto { <<existing>> ★+Keep bool }
    class CarryNodes_PutDown { <<existing node>> ★Skip when Keep }
    class SquadEmbarkPlay { <<existing>> carrying ⇒ LoadCasualty }
    SquadRecoverBehavior --> SquadCasualtyCarePlay : runs, external casualty, Destination = To, Keep
    SquadCasualtyCarePlay --> MemberOrder : CarryCasualty + Keep
    MemberOrder --> CarryCasualtyParamsJsonDto : SquadManeuverRunner.Carry
    CarryCasualtyParamsJsonDto --> CarryNodes_PutDown : Keep ⇒ skip
    SquadEmbarkPlay ..> CarryCasualtyParamsJsonDto : the man still carried ⇒ LoadCasualty
```

*What the picture shows that prose hid: no new play — ONE existing play gains a destination and a "keep him" end, and the hand-off to the
helicopter is the EXISTING `SquadEmbark` rule (a carrying member loads his man); the casualty need not be a member.*

```mermaid
sequenceDiagram
  participant H as UH-60 (FollowRoute)
  participant S as squad (MissionPlan + BasicSquadSop)
  participant M as medic
  H->>S: LZ, Unloading ⇒ SOP SquadDismount
  Note over S: aboard: SOP SquadRide pauses the mission task (re-asked every SOP tick)
  S->>S: task 1 SquadRecover(man, To = LZ): coverers suppress (or hold)
  S->>M: CarryCasualty(man, LZ, Keep)
  M->>M: PickUp · walk to the LZ carrying (no PutDown)
  S->>S: task 2 SquadEmbark(UH-60): the medic ⇒ LoadCasualty, the rest ⇒ Embark
  M->>H: LoadCasualty: PutDown beside it, then Embark(Passenger = man) — range from the MEDIC (CE-2225)
  H->>H: LZ Pickup stop, HoldUnit = squad (remapped on load, CE-2226) ⇒ release when all aboard
```

*As built `2026-10-16` — ⛔ SUPERSEDED: the four-task plan (SquadMarch ▸ SquadRecover ▸ SquadMarch ▸ SquadEmbark). Two tasks do it:
the carry already walks to `To`, and `SquadEmbark` walks every man to the boarding point.*

| rule | as designed |
|---|---|
| the casualty | `SquadRecover.Casualty` (any entity down — `Injury` incapacitated); a roster member works too (the slot is found); an outsider has slot 255 ⇒ no `MarkCaredFor`, no coverer mask bit |
| the medic | as the play picks (`MedicFor`): the designated Medic, else the nearest live member who is not the leader |
| where | `To` set ⇒ the carry goes THERE (no cover query); unset ⇒ the cover point as today |
| the end | `Keep` ⇒ Done when the medic CARRIES the man within `AtCoverMetres` of `To`; else Done when he LIES at the point (today) |
| the helicopter | route: LZ `Unload` ▸ LZ `Pickup` (`HoldUnit` = the squad) ▸ exit; `AirHolds.ShouldRelease` (built) releases the pickup when every live member is aboard — the loaded casualty is seated by `LoadCasualty` first |
| demos | `ua-air-assault` (insert only: land, dismount, the squad marches on) · `ua-air-rescue` (the round trip above) |

**Live, `2026-10-16`** (`scripts/utility-demo-check.py`, checks `run_air_assault` / `run_air_rescue`):

| | result |
|---|---|
| ⭐ `ua-air-assault` | ✅ **PASS 7/7** — lands at 32.9 s (Unloading), nobody out in the air, six out, lift-off after the last man, the squad's centre at the objective |
| ⭐ `ua-air-rescue` | ✅ **PASS 8/8** — lands 23.9 s, out 24.5 s, the Medic takes the pilot at 42.3 s, seated in the UH-60 at 59.4 s with all five aboard, lifts off at 69.0 s, the pilot alive (11.9 HP of 29) |
| 🔴 found and fixed on the way | ① **`CE-2225`** — `EmbarkExecutor` measured a loaded casualty's boarding range from HIM; PutDown lays him a body-length from his carrier, just outside it ⇒ `Running` for ever (the rail had moved him onto the boarding point by hand). Now the loader's range. ② **`CE-2226`** — the Pickup waypoint's `HoldUnit` kept its SAVED network id across the load's id re-allocation (the type plan cannot reach `RoutePlan.Waypoints`) ⇒ the hold never released; `StagingEntityExtractor` remaps it. ③ the checker compared `IsEmbarkedTag.Vehicle` (an entity ref, `"[0, v1]"`) to network ids |
| ⚠ the clock | the pilot bleeds out in ~108 s from 29 HP (incapacitated): the scenario puts him 22 m from the LZ and starts the UH-60 ~90 m out, so the round trip fits with ~40 s to spare |
| ⚠ not covered | contact during the rescue (the coverers suppress only when the squad has one — none in this scenario) |

### 9c. As-built `2026-10-14` — slice 5, the strike (behaviors): `AirAttack` LevelBomb and `AirPlatformStrike`

```mermaid
stateDiagram-v2
  [*] --> Start
  Start --> ToRunIn : a run-in bearing given
  Start --> RunIn : no bearing, straight at the point
  ToRunIn --> RunIn : at the run-in start
  RunIn --> Out : the bomb released on the cue
  RunIn --> ToRunIn : overflown with no release, turn back (3 passes at most)
  Out --> [*] : at the egress point
```

*What the picture shows that prose hid: the release is not a state of the attack — the run-in only keeps the plane on the line and keeps
the weapon's `FireAtPoint` asking; the weapon brain decides the moment (§8a). A missed pass is just a way back into the run-in.*

| as built | why / deviation |
|---|---|
| ★ `AirAttackNodes.Run` (`AirAttackParams` + `AirAttackState`, a stateful shared action) — one attack, the profile a parameter; only `LevelBomb` built | B4 / B5 |
| ~~★ `AirAttackProfiles.Pick`: a FixedWing with a `Bomb` mount ⇒ LevelBomb (that mount); anything else ⇒ no profile — the attack FAILS at once, logged~~ ⛔ SUPERSEDED by §9d (slice 6: RocketRun, RunningFire) | ⚠ deviation from "a helicopter gets PopUp / RunningFire": those profiles are slice 6; failing loudly beats flying somewhere and doing nothing |
| ⭐⭐ the run-in steers at a point **4 km BEYOND the target** on the line from the plane through it (re-aimed every 0.5 s until 2.5 km out, then frozen), at the pass height (300 m) above the ground at the target | 📐 measured on the as-built `FixedWingModel.ToPoint`: a point move counts as arrived within `max(arrival radius, turn radius)` and then CIRCLES — an A-10's turn radius (~1.3 km) is longer than its bomb's throw (~1.2 km from 300 m at 150 m/s), so steering AT the target would turn the plane before the release |
| the weapon is driven through `FireAtPointNodes.FireAtPoint` (one round, the bomb mount) — the release gate is in `FireAtPointExecutor` (§9b) | one weapon path for a point (A6, R-261) |
| ★ `AirPlatformStrike` (resolved from `StrikeOrder`: the `Target`'s position when it names a live entity, else the `Location` on the ground there) — every `AirPlatform` | B4, R-278 |
| ⏸ not built: `AirPlatformAttack` (Attack on an entity) — waits for the helicopter profiles (slice 6), or a helicopter's Attack would fail where today it fires · `AirPlatformHold` (a plane's orbit) | — |
| the demo **`ua-air-strike`** (`scenarios/demos/air/ua-air-strike`, check `run_air_strike` in `scripts/utility-demo-check.py`): an A-10 ordered `AirPlatformStrike` on a technical from 3.8 km — one bomb on it (≤ 25 m), a technical 125 m away untouched, the plane flies on out | ⏳ authored; the first live run FAILED, root-caused `2026-10-15` (next row) |
| ⛔→✅ **the first live run never released** (`2026-10-14`): the plane flew straight across the target at 300 m, its ammunition untouched. 📐 **Cause:** the release cue runs on the BRAIN node, and it read `SimVelocity`. There the plane's motion is SimHost's, so dead reckoning skips it (`DeadReckoningSyncSystem`: `driveFromNetwork = !roleHasMuscle && !roleHasBrain` ⇒ ghosts only) and the zero `SimVelocity` `SpatialCoreTkbTranslator` gives every entity is never refreshed; the live velocity arrives only in `NetworkVelocity` (`GeoSpatialIngressTranslator`). A standing plane has an infinite time to release ⇒ never. The unit rails missed it because a test world owns its motion. ⭐ **Fix:** `ReplicatedMotion.Of` — motion this node owns ⇒ `SimTransform` / `SimVelocity`; otherwise the newest network sample projected to now (`ReplicatedMotion.Project`, the one formula dead reckoning now also calls); `AimAndFireExecutor.ReleaseCue` reads it, so the aimed and the point bomb paths both release. Rail `AimAndFireExecutorTests.CE2173_TheReleaseCue_OnTheBrainNode_ReadsTheReplicatedMotion` (samples every 6th frame, a zero `SimVelocity`; red with the old cue). ⚠ Same shape elsewhere: `VehicleCover`'s *standing* test reads `SimVelocity` too — on a brain node every vehicle reads as standing (noted, not changed). | ✅ fixed in code (`676d3a84b`) |
| ⚠ **the live re-run `2026-10-15`**: ✅ released on the cue, ONE bomb, burst **20.4 m** from the target (≤ 25), the A-10 flies on out; ⛔ **the technical is not hurt** (Health 100). 📐 Measured (`GET /combat/detonations` on SimHost): the pickup's row has `fragmentArmourChance 0` at 15 m — the library's fragment is 0.5 g ⇒ a Mk-82 fragment penetrates ≈ 2.4 mm (Gurney v₀ ≈ 1760 m/s, `k·v₀·√m`), the pickup is 5 mm all round ⇒ chance 0; and blast is personnel-only (`AreaEffectSystem.cs:116`, Armour Hit Model §1). ⇒ as modelled no bomb short of a direct hit damages ANY vehicle. ⛔ Not a release defect — an effects-model gap, raised with the user — 🔒 *"A and B together"* (`2026-10-15`, R-2019): [Armour Hit Model §7](../vehicle-tactics/DESIGN_Armour_Hit_Model.md), handoff to backend (CE-2177) | ⏳ backend |
| ⚠ **the re-run after AE1–AE4** (`d6bfb4b4d`, `2026-10-15`): ✅ ③ the target destroyed (fragments 41 638 + blast 59 at 20 m), ② one bomb, ⑤ flies on out. 🔴 ④ the **Far Technical at 121.6 m is destroyed too** (fragment falloff 0.022 × armour chance 1 = 1 253) — a hull takes the personnel fragment sum anywhere inside the 143 m fragment radius ⇒ AE5 handoff. ⚠ ① the burst **26.7 m** off (20.4 m the run before, both along track, overshooting) — 0.14–0.18 s between the brain's cue and the bomb's start on the SimHost ⇒ handoff (CE-2180, the bomb starts from the release state) | ⏳ backend (AE5, CE-2180 ①) |
| ✅ **the live run `2026-10-15` on the merged tree** (behaviors `f789335dc`: CE-2180's release, CE-3203's one fragment law, slice 6c): **all five PASS** — the burst **2.7 m** from the target, ONE bomb, the target destroyed, the **Far Technical at 123 m Health 100**, the A-10 flies on out; the release raised 19.62 s on the brain, fired 19.80 s on the SimHost (trip 0.18 s, 7 of 7 cue steps caught up). ⚠ **A run of the same tree an hour earlier "failed" ④ on a STALE runner** (`bin` built 10:08, the fragment law merged 13:03): the detonation log had no `fragmentHits` field and the far pickup took the old person dose (1 080 at 123 m). ⇒ `utility-demo-check.py --launch` now refuses a runner older than any engine source (`newest_source_after`; `HROT_ALLOW_STALE_RUNNER=1` to override) | the demo's live rail; the stale-binary trap is CLAUDE.md's, at the cluster level |
| rails: `AirAttackNodesTests.B6_ALevelBombRun_HitsThePoint` (the plane flown by a stand-in, the real `FireAtPointExecutor`: one bomb, at 300 m, its predicted impact within 15 m of the point, then out) · `B4_TheProfile_IsPickedFromTheAircraftAndItsWeapons` · `TacticalIntentResolutionSystemTests.B4_EveryAircraftsStrike_ResolvesTo_AirPlatformStrike_ALandVehicleHasNone` · `SR_R2` (+`AirPlatformStrike`) | red-proved by 3 mutants: steering at the target, no profile picked, the behaviour not registered — ⚠ the first version of the bomb rail let "steer at the target" SURVIVE (its stand-in plane arrived at 20 m); the stand-in now flies a point as `FixedWingModel.ToPoint` does (arrived within the turn radius, then circles) |

### 9d. As-built `2026-10-15` — slice 6, the forward pass (behaviors): `AirAttack` RocketRun and RunningFire

```mermaid
stateDiagram-v2
  [*] --> Start
  Start --> ToRunIn : a run-in bearing given
  Start --> RunIn : no bearing, straight at the point
  ToRunIn --> RunIn : at the run-in start
  state RunIn {
    [*] --> Rockets
    Rockets --> Gun : the ripple is gone, or the pod fails
    Gun --> Done : the burst is gone, or the gun fails
    Rockets --> Done : a plane, no gun
  }
  RunIn --> Out : the break range, a helicopter turns right and a little back
  RunIn --> Out : the break range, a plane that fired flies through
  RunIn --> ToRunIn : a plane overflies with nothing fired (3 passes at most)
  Out --> RunIn : a helicopter at its break-away point with nothing fired (3 passes at most)
  Out --> [*] : at the egress point
```

*What the picture shows that prose hid: the WINDOW, not a timer, starts and ends each weapon — a weapon starts when the point is inside
its range (the rockets: min(fire range, the pod's range); the gun: 0.9 × its range) and the break range stops whatever is still on the
channel. A helicopter never reaches the point; a plane does, and a pass with nothing fired is a way back in, for either.*

| as built | why / deviation |
|---|---|
| ★ `AirAttackProfiles.Pick(world, aircraft, out mount, out gun)` — Air Ops §7's table: a plane with a bomb ⇒ LevelBomb; a plane with a rocket pod ⇒ **RocketRun**; a helicopter with rockets or a gun ⇒ **RunningFire** (the pod, the first machine gun / autocannon). A plane with only a gun ⇒ no profile (GunRun not built) | ⛔ SUPERSEDES §9c's "a helicopter fails at once" row; the mount scan is one helper (`Scan`) shared by Pick and `MountsFor` |
| ★ a GIVEN profile (`AirAttackParams.Profile ≠ Auto`) takes its mounts from `MountsFor`; an aircraft with no weapon for it ⇒ the attack fails at once, logged | before, a given profile still took Pick's mount — a RocketRun given to a bomber would have fired the bomb |
| the pass height by profile: LevelBomb 300 m, RocketRun 150 m, RunningFire 60 m above the point (`AttackHeightAgl` overrides) | low enough that the point stays inside an 8° fixed cone to ~430 m (helicopter) / ~1 070 m (plane) — `BodyAim.OutsideFixedCone` is a 3-D test on the body's nose |
| rockets: `FireAtPoint` with `Ripple` rounds (8) every 0.25 s; the gun: a 30-round burst every 0.1 s | ⚠ the TKB has a rate of fire only for the PRIMARY weapon (`WeaponCapabilitiesDto.RateOfFire`), not per mount ⇒ constants here; a per-mount rate is a TKB item if a type needs another |
| the break: a helicopter at `BreakRangeM` (400 m) hands the channel back (`StopFire`) and flies to 1 500 m to its right and 375 m back, at the pass height | 📐 measured on the rail: a forward-right break-away (750 m on, 1 500 m right) still closed to **357 m** — a break must never be a heading that closes on the point |
| a plane's rockets stop at 800 m (`DefaultPlaneBreakM`) and it flies through to the run-out point 4 km beyond (as LevelBomb) | the plane pulls out over the point |
| rails: `AirAttackNodesTests.S6_ARunningFire_RipplesTheRocketsThenTheGun_AndBreaksOffShort` (8 rockets in [400, 2 500] m, then 30 rounds in [400, 900] m, the rockets first, fired at 60 m, never nearer than the break, Success at the break-away) · `S6_ARocketRun_RipplesInsideTheWindow_AndFliesThrough` (8 rockets in [800, 2 500] m, fired at 150 m, overflies, Success) · `B4_TheProfile_IsPickedFromTheAircraftAndItsWeapons` (+ the helicopter, the rocket plane, the gun plane, a given profile with no weapon) — the helicopter's pod is a mount child, as `CombatTkbTranslator` spawns it | red-proved by 5 mutants: no helicopter break, the rocket window at the pod's 4 km range, the gun never started after the rockets, no profile for a rotorcraft, the rocket run flown at the bomb run's 300 m |
| ⏸ not built: `AirPlatformAttack` (Attack on an entity) — now unblocked: a helicopter has a profile · GunRun · PopUp · DoorGunOrbit · Dive · the `ua-air-attack` demo (slice 6b) | — |

#### 9d-1. As-built `2026-12-21` — the helicopter's rocket DIVE (CE-2597) — ⛔ SUPERSEDES the level 60 m rocket ripple from 2.5 km above

📐 **Why** (user, `2026-12-21`: *"an apache … attack … clicked a ground target, the helicopter turned back and flied away"*): flown level at
59 m, the Apache rippled from 2.24–2.13 km — a **1.6°** line to the point. Its pod's spread (10 mils, ×2 moving = 20 mrad) moved the bursts
from 670 m short to 2 km long; 3 of 7 never burst near anything, so the pass looked like nothing, and the break-away looked like leaving.

```mermaid
stateDiagram-v2
  [*] --> Low : the run-in, farther than 3.8 km
  Low --> Up : 3.8 km, climb to the dive's top (from the pod's TKB tilt and cone)
  Up --> Down : 1.5 km, down the line towards 30 m at its descent rate
  [*] --> LowRun : the pass begins inside 1.5 km, no room to climb
  LowRun --> Out : the 400 m break
  Down --> Down : the rockets from 1.1 km (AH-64 line about 11 degrees), then the gun
  Down --> Out : the 400 m break, as before (back to 60 m)
```

*What the picture shows that prose hid: each leg change re-aims the run-in ONCE even inside the 2.5 km steer freeze — before, an attack
ordered inside 2.5 km of a point issued no run-in move at all, and the helicopter flew on with whatever it had been doing.*

| as built | why / deviation |
|---|---|
| `AirAttackNodes.DivesForRockets(p, ws)`: a RunningFire with rockets still to fire and no `AttackHeightAgl` in its order | an ordered height means the author chose the pass; a gun-only pass stays low |
| legs `DiveLegAt(distance)` (`RunningFirePopUpM` 3 800, `RunningFireDiveStartM` 1 700) at `DiveLegHeight` 60 / 200 / 30 m, steered by `FlyRunIn`; `AirAttackState.DiveLeg` | the motion descends at its climb rate (AH-64 12 m/s ⇒ ~8.5° at 80 m/s) |
| the rocket window of a RunningFire is `RunningFireRocketM` 1 300 m (was `DefaultRocketFireM` 2 500) | ⚠ **the line stays ≤ ~7°**: the pod is FIXED with an 8° cone against the body's 3-D nose (`BodyAim.OutsideFixedCone`), and the rotorcraft flies its descent nose-level — a steeper dive would hold its rockets. A nose that follows the dive is a motion change, not made here |
| a pass that begins inside 1.7 km has no room to climb: it flies the LOW run (leg 3, 60 m), never down to the dive's 30 m floor; the leg resets at the break and after an escape (`ws.DiveLeg = 0`) | 📐 `sam-site`: from 1.1 km the first build dived to 30 m — under the SAM's lock floor, so the SAM never fired (a red the baseline does not have) |
| ✅ `2026-12-21` (user: *"remove the moving-factor doubling for the rocket pod"*): `HitModel.MadeToFireOnTheMove` — a Rocket mount that fires on the move (`CombatTkb.FiresOnTheMove`) keeps its rated spread on a moving carrier; the Hydra pod fires at 10 mils, not 20. Rail `HitModelTests.CE2597_ARocketPodMadeToFireOnTheMove_…` | `MovingFactor` is a man firing as he walks; a pod is made to fire from a flying aircraft |
| ✅ `2026-12-21` (user: *"turn the rockets pods down a bit (and the aiming cross … adjusted accordingly)"* · *"shouldn't the tilt be in TKB"*): **`WeaponMountDto.BoreDownDeg`** — TKB data per mount: how far below the nose a FIXED mount points (`SimCombatDef` → `NedTkbBuilder`); the AH-64's Hydra pod 6°. `BodyAim.Bore` is the ONE line the cone is measured round (`OutsideFixedCone`) and an off-cone round flies along (`IntoFixedCone`), so the AI, the operator's fire and the HUD agree by construction; the station's yellow ring (`PossessionStation.BarrelPoint` → `FixedMountPoint`) now shows a fixed mount's point too — the crosshair's point inside the cone, else on the lowered bore (before: a turret only). Rails `AimAndFireExecutorTests.F1_…` (extended), `PossessionStationTests.CE2597_ARocketPodsRing_…` | the player's nose pitches only with speed (≤ 20° at top speed), so the level-nose cone (±8°) missed anything nearer than ~430 m at 60 m up; lowered 6°, it reaches 2° above … 14° below the nose. ⚠ not built: an ARTICULATED pylon (aims within a range) — a fixed tilt is what was asked |
| ✅ `2026-12-21` (user: steepen the dive now the pods point down — *"ok"*) — **⛔ SUPERSEDES the fixed 200 m top, the 1.7 km dive start and the 1.3 km rocket range above**: `AirAttackNodes.DiveTop(world, self, mount, speed)` sets the top from the POD's TKB data — the line `BoreDownDeg + 0.6 × FixedConeDeg` (3°…20°) at `RunningFireRocketM` 1 100 m, reached by coming down from `RunningFireDiveStartM` 1 500 m at its climb rate over its speed; ≤ 400 m. AH-64: a 10.8° line, top ≈ 270 m | a 10 mrad pod's long/short scatter ≈ range × σ / tan(line): ~55 m at 1.1 km / 10.8°, where 1.3 km / 7° gave ~105. ⛔ not closer than 1.1 km: heavy-MG reach. A pod with no tilt dives at 4.8° by itself |
| rails: `AirAttackNodesTests.S6_ARunningFire_…` (rockets in [400, 1 300] m, the first on a line ≥ 5°) · `CE2597_ARunningFireOrderedClose_SteersAtThePointAtOnce`; the evasion rails `S7e_…`, `CE4617_…` fly the low run (`AttackHeightAgl` 60) | a pop-up costs time to get back down — realistic, not what those rails test |

### 9e. Slice 6c (behaviors) — `AirPlatformAttack` on an entity, GunRun, the lead, the weapon choice — BUILT `2026-10-15`

Builds B12–B14 (R-2020), W1 and W3 (§7b), B16's helper (§7c AT2). ⏸ Not here: W2's "enough, not most" waits for `AmmoChoice.Sufficient`
(CE-2186, backend) — until then the order below (gun, rockets, bomb) is the cheapest-first stand-in; W4's battle position waits for the
threat programme (CE-2179).

```mermaid
classDiagram
  direction LR
  class AttackOrder { <<existing>> Target (EntityRef, required) }
  class StrikeOrder { <<existing, grows>> Location · Target · … · +TargetKind ★ }
  class StrikeTargetKind { <<★ enum, Orders>> Unspecified · Personnel · Vehicles · Building · Fortification · Bridge · Runway }
  class AirPlatformAttackBehavior { <<★ library, AirPlatform>> Resolve(AttackOrder) ⇒ AirAttackParams with Target }
  class AirPlatformStrikeBehavior { <<existing, grows>> Resolve(StrikeOrder) ⇒ +Kind, +DangerClose }
  class AirAttackParams { <<existing, grows>> Point · Profile · … · +Target ★ · +Kind ★ · +DangerClose ★ }
  class AirAttackProfiles { <<existing, grows>> Pick(world, aircraft, out mount, out gun, attack: entity or point, kind) ; +GunRun ★ }
  class AirAttackNodes { <<existing, grows>> Run: aim point = led target · passes until dead (entity) · W3 per weapon }
  class TargetLead { <<★ static, Fdp.Toolkits Combat>> +Point(shooter, shooterV, roundSpeed, target, targetV) Vector3 }
  class ReplicatedMotion { <<existing>> Of(world, e, out p, out v) }
  class BombBallistics { <<existing>> Impact(p, v, ground) (point, seconds) }
  class HiddenTargetThrow { <<existing, grows>> FriendlyInBurst(world, unit, point, r, +neutralsToo) }
  class FireAtPointNodes { <<existing>> FireAtPoint ; the running action's Point is re-written in place (the executor reads it each tick) }
  AttackOrder ..> AirPlatformAttackBehavior
  StrikeOrder ..> AirPlatformStrikeBehavior
  StrikeOrder ..> StrikeTargetKind
  AirPlatformAttackBehavior ..> AirAttackParams
  AirPlatformStrikeBehavior ..> AirAttackParams
  AirAttackNodes ..> AirAttackProfiles
  AirAttackNodes ..> TargetLead : guns, rockets
  AirAttackNodes ..> BombBallistics : a bomb's fall time
  AirAttackNodes ..> ReplicatedMotion : self and target
  AirAttackNodes ..> HiddenTargetThrow : W3
  AirAttackNodes ..> FireAtPointNodes
```

*What the picture shows that prose hid: nothing new fires — an entity attack is the same `AirAttackNodes.Run` as a strike, with a TARGET
whose led position replaces the fixed point, and the one new toolkit piece is a pure function the aim path (CE-2183) will share.*

```mermaid
sequenceDiagram
  participant N as AirAttackNodes.Run (CGF brain)
  participant P as AirAttackProfiles.Pick
  participant C as HiddenTargetThrow.FriendlyInBurst
  participant L as TargetLead / BombBallistics
  participant F as FireAtPoint (weapon channel)
  N->>P: aircraft, entity or point, kind
  P-->>N: profile + mounts (entity: gun, rockets, bomb last · heavy kind: bomb, rockets, never the gun)
  loop each pass
    N->>C: friend or neutral within the weapon's injury radius of the aim? (skipped if DangerClose)
    C-->>N: yes ⇒ that weapon is out · none left ⇒ Failure, logged
    loop each frame of the run-in
      N->>L: self and target from ReplicatedMotion ⇒ the led aim point
      N->>F: start (in the window) or re-write the running action's point
    end
    N->>N: target dead ⇒ Success · out of the chosen ammunition ⇒ Failure · else come round (3 passes)
  end
```

*What the picture shows that prose hid: the collateral test runs at the START of every pass (who is near changes), the lead runs every
frame, and the decision to come round belongs to the attack, not the order.*

| rule | why |
|---|---|
| **Pick — an entity (Attack, B12)**: a plane: gun ⇒ **GunRun**, else rockets ⇒ RocketRun, else bomb ⇒ LevelBomb; a helicopter: RunningFire (rockets, then the gun) | B12: direct fire first, the bomb only if nothing else is aboard |
| **Pick — a point (Strike)**: `Building · Fortification · Bridge · Runway` ⇒ bomb, else rockets, never the gun; any other kind ⇒ bomb, rockets, gun | W1: the kind picks the weapon class |
| **W3**: a weapon is out when `FriendlyInBurst(…, neutralsToo: true)` within its round's `BlastInjuryRadiusM` (the warhead library; the largest over the mount's loadout) of the aim point, unless `DangerClose`; checked as each pass starts; the next weapon in the order is tried | W3; one friend test (`HiddenTargetThrow`), widened, not a second one |
| **the lead (B13)**: guns and rockets aim at `TargetLead.Point` — the target's position + (its velocity − the aircraft's) × t, t solved for the round's speed (the missile's, else the mount's muzzle velocity); a bomb aims at the target + its velocity × the fall time `BombBallistics.Impact` predicts; positions and velocities from `ReplicatedMotion` (§9c) | A4: an air-launched round carries the carrier's velocity, so the aircraft's own velocity comes off the lead |
| ⭐ **the lead at a POINT (CE-4867, behaviors, `2026-12-11`)**: an attack on a point (no target entity) is led too — `AirAttackNodes.AimPoint` aims a gun or a rocket at `TargetLead.Point(aircraft, its velocity, round speed, point, 0)`, i.e. the point minus the aircraft's drift over the flight; a bomb keeps its release cue. Rail `AirAttackNodesTests.CE4867_*`; `ua-air-attack` rows: an Apache burst on its point, never 100 m+ long | 🔴 it returned the bare point: with the carrier's velocity on top (A4) a rocket flew flatter and landed long — 📐 `ua-air-attack`: the Apache's 7 rockets (700 m/s, ~80 m/s along) burst 240–390 m beyond the Position Truck |
| a running fire action's point is re-written in place each frame (the executor re-reads its params every tick) | the ripple keeps tracking without a new action per frame |
| **passes (B14)**: an entity attack ends Success when the target is dead (`CombatLife.IsAlive`); at the end of a pass with it alive, it comes round (3 passes, then Failure); a weapon that runs dry moves to the next; none left ⇒ Failure. A strike keeps its one pass | B14 |
| **GunRun**: a plane's level pass at **50 m** above the target, the gun from 0.9 × its range, the break at **600 m**, then through and out (as RocketRun) | 📐 the GAU-8's nose cone is 5° (`NedTkbCatalog.cs:832`): at 50 m the target leaves the cone at 571 m, at 150 m already at 1 714 m — beyond the gun's 1 200 m; ⚠ a level pass stands for the shallow dive the model cannot fly |
| ⏸ an entity attack's gun keeps the LOADED round (HEI): `AmmoChoice` picks per target only on the aimed path, and `FireAtPoint` has no target | ⚠ known gap; closes with W2 / CE-2186 |
| ⏸ W1's "Unspecified on a terrain building ⇒ Building" is not built: the order states the kind | no point-in-building query in the toolkit yet |

| as built | why / deviation |
|---|---|
| ★ `TargetLead.Point` / `FlightTime` (`Fdp.Toolkits/Combat/TargetLead.cs`) — the closed-form intercept in the shooter's frame | the one predictor; CE-2183's aim-path lead calls it (backend) |
| ★ `AirAttackProfile.GunRun` · `AirAttackProfiles.Pick(…, entity, kind, excluded)` · `Heavy(kind)` · `Endangering(world, aircraft, aim)` · `AirAttackState.Spent` · `AirAttackParams.Target / Kind / DangerClose` · `AirAttackNodes.Attack` (fails, logged, with no target) · ★ `AirPlatformAttackBehavior` (resolved from `AttackOrder`) · `StrikeOrder.TargetKind` + ★ `StrikeTargetKind` | as §9e's class diagram |
| ⚠ cross-lane, additive (`Fdp.Toolkits`, backend's): `HiddenTargetThrow.FriendlyInBurst(…, neutralsToo)` — the old signature calls it with `false` (unchanged); new file `TargetLead.cs` | W3 widens the ONE friend test; B16's helper |
| ⚠ deviation: an ENTITY attack keeps re-aiming the run-in inside the 2.5 km freeze — while the target is still ahead (within 60°) and beyond the break | 📐 measured on the rail: with the line frozen at 2.5 km a technical driving across at 5 m/s ended ~10° off the nose at 1 km, outside the GAU-8's 5° cone, and the gun never fired |
| ⚠ the rail's world must ADVANCE `GlobalTime` — the run-in re-aims on sim time (every 0.5 s); a test that never sets it re-aims once | the earlier rails' targets stood still, so it never showed |
| an entity attack's Attack order to any aircraft now resolves to `AirPlatformAttack` — ⛔ SUPERSEDES the ground `PlatformAttack` fallback (a helicopter hovered where it was and fired) | B12, W4's "never hover where it is" |
| rails: `TargetLeadTests` (4: a still target, a crossing helicopter met exactly, the shooter's velocity off the lead, an uncatchable target) · `AirAttackNodesTests.S6c_TheWeaponFollowsTheTarget_DirectFireAtAnEntity_TheBombAtAPoint_NeverTheGunOnAHeavyPoint` · `S6c_AWeaponWhoseBurstReachesAFriendOrANeutral_IsPassedOver_UnlessDangerClose` · `S6c_AGunRunOnAMovingTechnical_LeadsIt_ComesRound_AndEndsWhenItIsDestroyed` (every round flown from the muzzle + the plane's velocity passes within 1.5 m) · `B4_TheProfile_IsPickedFromTheAircraftAndItsWeapons` (a gun plane ⇒ GunRun, SUPERSEDES "no profile") · `TacticalIntentResolutionSystemTests.S6c_EveryAircraftsAttack_ResolvesTo_AirPlatformAttack` · `CuratedBehaviorRegistrarTests` (+`AirPlatformAttack`) | red-proved by 9 mutants: no lead · one pass only · a cut-short burst not counted as fired (it surfaced the defect: a pass that fired turned back as if empty — `FireAtPointExecutor.RoundsFired` fixes it) · no "destroyed ⇒ Success" · the point order for an entity · the gun on a heavy point · W3 skipped · the behaviour removed · the lead keeping the shooter’s velocity (red only after a moving-shooter case was added) |

### 9f. Slice 6d (behaviors) — DoorGunOrbit: the doors-off UH-60 circles the target, its door gunners fire — BUILT `2026-10-15`

Builds §7's profile row *"helicopter · a side-traversing turret ⇒ DoorGunOrbit"* and slice 6b's vignette ⑤ (*"the doors-off UH-60 orbits a
target while its door gunners fire the M134s — a door gunner shot ⇒ his gun falls silent"*). B12–B14 hold as for every profile (direct
fire, led, until destroyed); W4's *"never hover in place"* is the reason it ORBITS.

📐 INVENTORY (`2026-10-15`): `search_graph name_pattern=.*Orbit.*` ⇒ 9 nodes, the only orbit is `FixedWingModel.Orbit` (a plane circling its
route's last point); `grep -rli "orbit|loiter"` over `Hrot/ FDP/` ⇒ the same plus tests. A helicopter's MoveTo ends in a HOVER
(`RotorcraftModel`), so the orbit is steered by the behaviour, point by point. The door guns already exist and fire through the
helicopter's own channel: `WeaponSystems.Controlled` lists them at mount `32 + k`, `FireAtPointExecutor` fires mount `32 + k` AS the M134
and holds (Running) while `SystemHold` (its gunner out of the fight, WS-3) or `InStationArc` says no (`FireAtPointExecutor.cs:68-84`).

```mermaid
classDiagram
  direction LR
  class AirAttackProfile { <<existing, grows>> … · +DoorGunOrbit = 5 ★ }
  class AirAttackProfiles { <<existing, grows>> Pick: a rotorcraft with no rockets and no gun of its own, but door guns ⇒ DoorGunOrbit ★ · +DoorGuns(world, aircraft, Span) ★ }
  class AirAttackParams { <<existing, grows>> … · +OrbitRadiusM ★ }
  class AirAttackState { <<existing, grows>> … · +Swept ★ · +LastBearing ★ · +Turn ★ · +DoorDry ★ }
  class AirAttackNodes { <<existing, grows>> Run: +Orbit(…) ★ — steer, sweep, fire the gun that bears, flip the turn }
  class WeaponSystems { <<existing>> Controlled · ControlledAt · CanFire · InStationArc }
  class FireAtPointNodes { <<existing>> FireAtPoint(mount 32+k) }
  class TargetLead { <<existing>> Point(shooter, shooterV, roundSpeed, target, targetV) }
  class FireProcessingSystem { <<existing, fixed>> A4: the carrier of an embarked weapon system is its host (HitModel.BodyOf) ★ }
  AirAttackNodes ..> AirAttackProfiles
  AirAttackNodes ..> WeaponSystems : which door gun bears, and may fire
  AirAttackNodes ..> FireAtPointNodes : mount 32+k
  AirAttackNodes ..> TargetLead : the round keeps the helicopter's velocity
  FireAtPointNodes ..> FireProcessingSystem : WeaponFireIntent (SimHost)
```

*What the picture shows that prose hid: nothing new fires — the orbit is a steering loop in the one attack node, and the door guns are the
controlled mounts the helicopter's channel already fires; the only engine change is that a door gun's round leaves with its HOST's
velocity (A4), which `FireProcessingSystem` read from the bare weapon entity (no locomotion ⇒ "not in the air").*

```mermaid
sequenceDiagram
  participant N as AirAttackNodes.Run (CGF brain)
  participant W as WeaponSystems
  participant F as FireAtPoint (weapon channel)
  participant M as MoveTo (RotorcraftModel)
  N->>W: Choose — door guns (32+k), each one's side, CanFire
  W-->>N: the turn: left gun able ⇒ counter-clockwise (target on the left) · else the right ⇒ clockwise · none ⇒ Failure, logged
  loop each frame
    N->>M: every 0.5 s — the point on the circle (R) 30° ahead of the helicopter's bearing from the target, at the orbit height
    N->>N: sweep += the bearing turned (inside 1.5 R)
    N->>W: the running burst's gun still CanFire? no ⇒ stop it
    N->>W: else a door gun that CanFire, in its station arc, in range, not dry
    N->>F: start a burst at the led point (32+k) or re-write the running one's point
    N->>N: no able gun on this side, one on the other ⇒ reverse the turn
    N->>N: target dead ⇒ Success · a point after one full turn with rounds out ⇒ Success · 3 turns ⇒ Failure, logged
  end
```

*What the picture shows that prose hid: the gun is picked EVERY frame (the arc changes as it circles, a gunner can fall at any moment), and
"his gun falls silent" needs no code of its own — `CanFire` already says so; the attack only has to stop waiting on it and turn the other
door to the target.*

| rule | why |
|---|---|
| **Pick**: a rotorcraft with rockets or a gun of its own ⇒ RunningFire (unchanged); else with door guns ⇒ **DoorGunOrbit**; a door gun = a controlled weapon system (`32 + k`) whose mount 0 is a machine gun or autocannon | 406 keeps RunningFire; 404 (no mounts of its own) had no profile |
| **the orbit**: radius `OrbitRadiusM` (0 ⇒ **400 m**, at least 2 turn radii, at most 0.8 × the gun's range) at **100 m** above the target; steered every 0.5 s at the point 30° ahead on the circle; counter-clockwise when the LEFT gun can fire (the target on the left door), else clockwise | W4: never hover; 📐 404's M134 range 1 000 m, turn radius 60 m, 70 m/s ⇒ a turn in ~36 s; at 400 m / 100 m the depression is 14°, inside the pintle's −60° |
| **the fire**: each frame the first door gun that `CanFire`, is not dry and has the led point in its station arc and in 0.9 × range fires a burst (30 rounds, 0.1 s) through `FireAtPoint(32 + k)`; a running burst's point is re-written each frame; a burst whose gun can no longer fire (its gunner hit) is stopped | one channel ⇒ one gun at a time, as one side faces the target anyway |
| **a door gunner shot**: his gun's `CanFire` is false (`NeedsGunner`, WS-3) ⇒ its burst stops; when no gun on the turning side can fire and one on the other can, the orbit **reverses** | vignette ⑤: *"a door gunner shot ⇒ his gun falls silent"* — and the other door takes over |
| **the end**: an entity dead ⇒ Success; a point ⇒ Success after one full turn with rounds out; every door gun silent or dry ⇒ Failure, logged; 3 turns with the target alive ⇒ Failure, logged | B14 (3 passes = 3 turns) |
| **the lead**: `TargetLead.Point` with the helicopter's velocity — a door gun's round keeps its HOST's velocity (A4 fixed in `FireProcessingSystem`: the carrier is `HitModel.BodyOf`) | ⚠ cross-lane (backend's `FireProcessingSystem`), one line; rail in its own suite |
| W3 (collateral): a door gun's 7.62 mm has no blast radius, so it never endangers by the warhead rule | the rule is unchanged |

| as built | why / deviation |
|---|---|
| ★ `AirAttackProfile.DoorGunOrbit` · `AirAttackProfiles.DoorGuns(world, aircraft, Span)` · `Pick` / `MountsFor` for it · `AirAttackParams.OrbitRadiusM` · `AirAttackState.Swept / LastBearing / Turn / DoorDry` · `AirAttackNodes.Orbit` (+ `Able`, `Side`, `OrbitRadius`, `MountDto`) · `DefaultOrbitRadiusM` 400, `DefaultOrbitHeightAgl` 100, `OrbitLeadRad` 30° | as §9f's class diagram |
| ⚠ cross-lane (backend's `FireProcessingSystem`, one line): A4's carrier is `HitModel.BodyOf(shooter)` — a door gun's round keeps the helicopter's velocity | 📐 rail first, red: the round left at 852.9 m/s relative to the carrier where 850 was expected — the carrier's 70 m/s was missing |
| ⚠ deviation: no separate "stop the burst whose gunner fell" — the turn's reversal stops it, and 404 has one gun a side | 📐 mutant-measured: removing that stop changed no rail; ⛔ deleted rather than kept untested. A type with two guns on one side would need it back, with a rail |
| ⚠ the turn is counted from the moment the helicopter is ON the circle (within 1.1 R), then on | 📐 the first build counted inside 1.5 R and the rail measured a point strike ending 5.89 rad into the circle — 23° short of a full turn |
| `RoundSpeed` and the range read a door gun's OWN mount (`MountDto`: mount `32 + k` ⇒ the weapon system's mount 0) | `CombatTkb.MountOf` reads only the aircraft's own suite |
| rails: `AirAttackNodesTests.S6d_TheDoorsOffHelicopter_OrbitsTheTarget_ItsLeftDoorGunFires_UntilTheTargetIsDown` (DoorGunOrbit picked; on a 300–500 m band; counter-clockwise past a full turn; never below 60 m/s; at 100 m; only the left M134 fires and every round flown from the aim at 850 m/s + the helicopter's velocity passes within 2 m of the target; Success the frame the target dies) · `S6d_ADoorGunnerShot_HisGunFallsSilent_TheOrbitTurnsTheOtherDoorIn` (the left gun silent after its gunner falls, the orbit clockwise, the right gun fires; both down ⇒ Failure, no round after) · `S6d_ADoorGunOrbitOnAPoint_EndsAfterOneFullTurn` (a full turn ON the circle) · `FireProcessingSystemTests.S6d_ADoorGunOnAFlyingHelicopter_ItsRoundKeepsTheHelicoptersVelocity` | red-proved by 8 mutants: the turn's sign · the lead without the helicopter's velocity · the orbit steered at the target (it hovers) · no reversal · no DoorGunOrbit pick · the point strike's end at two turns · the approach's turning counted as orbit (red only after the on-circle assertion) · A4 from the bare weapon |

### 9h. Live — `ua-air-defence` (`2026-10-15`, CE-2191 §7e + §7f)

`scenarios/demos/air/ua-air-defence` (basic-desert): an Apache on a running-fire attack and a door-gun UH-60 orbit against two pickups; a Stinger
gunner (202) and a ZU-23-2 technical (110) on their default SOPs. `python3 scripts/utility-demo-check.py --launch ua-air-defence`:
**PASS 4 / 4** (sim 58 s).

| check | measured |
|---|---|
| ① the gunner fires a Stinger | 1 missile from the launcher (his rifle fired 97 rounds at the aircraft too — §7c's path) |
| ① the Apache is warned | `MissileWarning` IR, 0.98 s to impact — then it breaks: 60 m → 25 m above the ground within 6 s (§7e E4) |
| ② the ZU-23 engages | 50 rounds; the UH-60 down to 350 / 800 |

⚠ **First run failed ①** — the gunner stood 78 m from the Apache's target and was killed before he could lock (aim 4 s). Moved 400 m
clear of both targets. ⛔ Not shown yet: the flares themselves (no live readout of a decoy), and the Apache's re-attack after the break.

### 9g. Live — `ua-air-attack`, the showcase (`2026-10-15`)

⭐ `python3 scripts/utility-demo-check.py --launch ua-air-attack` — `scenarios/demos/air/ua-air-attack`, four vignettes on `basic-desert`, every
target inside the collider grid (±750 m). ✅ **PASS, 15/15** (`6da086842`): ① the A-10's bomb bursts 3.0 m from the fortification
point · ② the A-10 gun run kills the lead pickup (39 rounds, the first hits `Hit`) · ③④ the Apache fires rockets AND its gun (mounts 0
and 1, 38 rounds) and breaks off 302 m short · ⑤ the UH-60 orbits (288…361 m, never below 21 m/s), its left door gun fires, the left
gunner is shot after a quarter turn, the right door takes over, the orbit reverses (+1.59 rad before, −2.80 after), 254 of 423
door-gun rounds hit (median 2.7 m), the truck dies.

| measured on the way — and where it went | |
|---|---|
| ⛔ a unit OUTSIDE the collider grid cannot be met by any round — `SpatialHashGrid.Add` drops it without a word (`SpatialHashGrid.cs:142`); the first layout (targets at ≥ 1 000 m) got 1 358 door-gun rounds, 0 hits | ⇒ **CE-2193** to backend (warn on a dropped unit; `DESIGN_Terrain_World.md` §4.4). ⚠ It also produced my **CE-2192** (*"a contact burst never strikes the unit"*) — **WITHDRAWN**, misdiagnosed |
| a gun's / rocket's aim on an entity is its MIDDLE (`AimPoint.Middle`), not its ground point | §9e's gun run aimed at the wheels and the shallow rounds went short |
| `RoundSpeed` mirrors `FireProcessingSystem:156-158` (missile speed · the mount's muzzle for index > 0 · the firer's `WeaponState` · the mount · 800) | the lead used 500 where the round flew 800 |
| ⚠ cross-lane (backend): `LedAtAircraft` reads the carrier (`HitModel.BodyOf`) like A4 does; `DroneImpactSystem` never meets a carrier's own riders (`LineOfFire.RidesWith`, internal now) | the UH-60 crashed into its own gunners in flight; railed in `FireProcessingSystemTests` / `DroneImpactSystemTests` |
| the Orbit Truck carries **8 000** health | ⭐ a demo setting, not a model: at 100 the run-in's first 30 rounds killed it before the orbit; at 3 000 it died before the gunner was shot |
| the reversal turn cuts inside the circle (224 m on ≈ 360 m) at ≥ 21 m/s | a 180° turn at speed; the check skips the 10 s after the gunner falls for the band, as for the turn sign. ⚠ The orbit settles ≈ 40 m inside `OrbitRadiusM` — the 30° lead point's chord |

### 9i. Slice 6e (behaviors) — Dive: the FPV drone searches, picks, pursues and dives on the roof — build-state: BUILT `2026-10-16` (rails; ✅ live PASS in `ua-drone-shelter`, two runs, after CE-2212/2213/2214)

Builds §7's row *"drone (FPV) · its warhead ⇒ Dive (FPV §3's sequence; B5)"* — the Brain half of [FPV Drone](../vehicle-tactics/DESIGN_FPV_Drone.md)
§2/§3, whose Muscle half (flight, impact, sound) backend built (FPV §6). It unblocks the demo `ua-drone-shelter`
([Urban Armour Tactics](../vehicle-tactics/DESIGN_Urban_Armour_Tactics.md) §8).

📐 INVENTORY (`2026-10-16`): `search_graph .*Dive.*|.*FpvAttack.*|.*DroneTarget.*` ⇒ nothing in the Brain (only `GuidedPhase.Dive`, a
missile's) — FPV §2's `FpvAttackNodes` / `DroneTargetDecision` were never built (B5 superseded them). Reused: `AirAttackNodes.Run`'s stage
loop · `LocomotionMoveTo.Issue` (a 3-D point; `RotorcraftModel` flies it) · `FlightParams` on every node (`DetonatesOnImpact`,
`EnduranceSeconds`, `MaxSpeedMps`) · `AmmoChoice.ExpectedDamage` (the one damage rule, R-212 A1 — what `WeaponEffectivenessVsTarget` reads) ·
`TargetMemory` (the drone's own sensors: 1500 m sight, freshness) · `ReplicatedMotion.Of` (where an entity is, on the brain node — B13) ·
`DroneImpactSystem` (the meeting and the burst — Muscle, built). The utility-decision catalogue was weighed for the target pick and not used
(below).

```mermaid
classDiagram
  direction LR
  class AirAttackProfile { <<existing, grows>> … · +Dive = 6 ★ }
  class AirAttackProfiles { <<existing, grows>> Pick: a flyer that DetonatesOnImpact ⇒ Dive, first ★ }
  class AirAttackParams { <<existing, grows>> … · +SearchRadiusM ★ · +DiveAngleDeg ★ }
  class AirAttackState { <<existing, grows>> … · +StartedAt ★ «the battery» }
  class AirAttackNodes { <<existing, grows>> Run: +Search ★ · +Pursue ★ · +Dive ★ — the stages of the Dive profile }
  class DroneTargets { <<★ new static>> +Pick(world, drone, centre, radius) Entity · +Score(world, drone, target, freshness) float }
  class AmmoChoice { <<existing>> ExpectedDamage(world, shooter, target, mount, ammo) }
  class TargetMemory { <<existing>> EntityIds · Freshness · Anonymous }
  class FlightParams { <<existing, every node>> DetonatesOnImpact · EnduranceSeconds · MaxSpeedMps }
  class LocomotionMoveTo { <<existing>> Issue(world, self, 3-D point, speed, radius) }
  class DroneImpactSystem { <<existing, Muscle>> the swept segment meets a hull or a slab ⇒ the burst, the drone spent }
  AirAttackNodes ..> AirAttackProfiles
  AirAttackNodes ..> DroneTargets : Search
  DroneTargets ..> TargetMemory
  DroneTargets ..> AmmoChoice : its warhead on the target
  AirAttackNodes ..> FlightParams
  AirAttackNodes ..> LocomotionMoveTo : Pursue · Dive
  LocomotionMoveTo ..> DroneImpactSystem : (Muscle) the flight ends in the meeting
```

*What the picture shows that prose hid: the drone adds ONE new class, and it is a scorer — the attack is three more stages of the one air
attack loop, the flight is a MoveTo, and the kill is the Muscle's existing impact. Nothing fires: the drone IS its warhead.*

```mermaid
sequenceDiagram
  participant N as AirAttackNodes.Run · Dive (CGF brain)
  participant T as DroneTargets
  participant M as MoveTo → RotorcraftModel (SimHost)
  participant I as DroneImpactSystem (SimHost)
  alt a Strike on a point (no target named)
    N->>M: Search — the point at the cruise height, then a circle of SearchRadiusM round it
    loop every 0.5 s
      N->>T: Pick(drone, the point, SearchRadiusM)
      T-->>N: the best remembered live entity in the area (freshness × warhead effect × vehicle 1 / person 0.3) — or none
    end
  end
  N->>M: Pursue — every 0.5 s, the point ABOVE the target at the cruise height, full speed
  N->>N: horizontal distance ≤ height / tan(DiveAngleDeg) ⇒ Dive
  loop every 0.2 s
    N->>M: Dive — a point on the dive line above the target's LED middle (its velocity × time to go), full speed, arrival radius 0 ⇒ RotorcraftModel's strike mode (CE-2211: no braking, no arrival, descends at full speed)
  end
  M->>I: the swept segment meets the hull (its Top face — the dive comes from above) or a deck above it
  I-->>N: the drone is spent (dead) · the target dead ⇒ Success
  N->>N: the battery (EnduranceSeconds since the attack began) ⇒ dive on whatever is below
```

*What the picture shows that prose hid: the dive is re-aimed every 0.2 s (a target that moves, or backs under a deck, is followed to the
end — and each re-aim is a new intent on the wire, so not every frame), and the attack never decides that it hit — the Muscle does; a
deck between the drone and the tank is met first (FPV §6, C2). Who runs it each frame is FPV §4's module graph, unchanged: the behaviour
on CGF, the flight and the impact on the SimHost.*

| rule | why | rejected |
|---|---|---|
| **D-1 Pick**: a flyer whose `FlightParams.DetonatesOnImpact` is set ⇒ **Dive**, before any other row; its mount is its warhead (mount 0) | the drone is the only flyer that IS its weapon (R-3007); the flag, not a mount category, says so | ⛔ a `WeaponCategory` for the warhead — the warhead's mount is a contact charge, not a weapon that fires |
| **D-2 cruise height**: `AttackHeightAgl` (0 ⇒ **60 m** above the target, FPV §2 `CruiseAltitudeM`); **dive angle** `DiveAngleDeg` (0 ⇒ **60°**): the dive starts at a horizontal distance ≤ height / tan(angle) — 35 m at 60 m | FPV §2's numbers; ≥ 45° gives the Top face (`ArmourHitModel` reads the travel) | ⛔ a dive from the start — a shallow approach meets the FRONT, not the roof |
| **D-3 the dive point** is the target's middle (`AimPoint.Middle`) **led** by its velocity × (distance / speed), lifted onto the dive line — `over = min(height, max(0, flat − DiveHitRadiusM 1 m) · tan(angle))` above it — re-issued every 0.2 s at full speed, arrival radius 0. ⭐ Arrival radius 0 on a flyer that `DetonatesOnImpact` is `RotorcraftModel`'s **strike mode** (CE-2211, built cross-lane in backend's model): no √(2ad) braking, no arrival, descent up to full speed — so the drone flies the 60° line into the roof | the meeting is the Muscle's swept segment against the hull's band; the middle is inside it from above. ⛔ SUPERSEDED `2026-10-16`: *"aim at the middle; the model caps the descent at `ClimbMps` and brakes, so the dive ends near-vertical"* — measured: a drone diving on a tank fleeing at 15 m/s braked over a target that kept moving and trailed it at 14 m height | ⛔ the ground point under the target — a deck between them is met anyway · ⛔ no lead — trails a moving target · ⛔ a separate dive speed field — the model's braking was the defect, not the speed |
| **D-4 search** (a Strike on a point, no target): fly to the point at the cruise height, then circle it (`SearchRadiusM`, 0 ⇒ **150 m**, steered 30° ahead, as the door-gun orbit); every 0.5 s `DroneTargets.Pick` over the drone's OWN memory inside the radius; an Attack on an entity skips the search | FPV §3 *"Search (circle the area) → DroneTargetDecision → Target"* | ⛔ the squad's shared contacts — the drone is not in a squad; its camera is its sensor |
| **D-5 the pick** = freshness × `AmmoChoice.ExpectedDamage(warhead, target) / target max health` × (a vehicle 1, a person 0.3); live, identified, hostile contacts only | FPV §2's three factors, through the ONE damage rule (R-212 A1) | ⛔ a `UtilityDecisionCatalog` entry — the catalogue scores a UNIT's options per tick over the brain's inputs; here one node ranks its own memory. A static scorer is the same arithmetic with no registry; ⚠ a deviation from FPV §2's *"utility decision"* name, argued here |
| **D-6 the battery**: ⭐ since `2026-11-28` (devices SD-S2b, D-108) the drone's ONE `DroneBattery` empty — drained only while airborne by `dt ÷ EnduranceSeconds`, frozen in pause (`DroneBatterySystem`); ⛔ SUPERSEDED: *`EnduranceSeconds` after the attack began* ⇒ the dive point becomes the ground straight below | FPV §2: *"at EnduranceSeconds it dives on whatever is below, or crashes"* | ⛔ a timer component — R-136, the behaviour's clock |
| **D-7 the end**: the target dead ⇒ Success · the drone dead (spent) ⇒ the behaviour ends with it · a search with nothing found by the battery ⇒ the battery's dive | B14 for an entity; a drone has one pass | ⛔ "come round" — a spent drone has no second pass |

Rails (`AirAttackNodesTests`, the same stand-in flight): ① an Attack on a tank — Dive picked, the pursuit at 60 m, the dive begun within
35 m (horizontal), every dive point the tank's middle, the last leg descending ≥ 45° · ② a Strike on a point with a tank and a rifleman
remembered — the circle, then the TANK picked (D-5), then the dive · ③ the battery — no contact, endurance out ⇒ the dive straight down ·
④ the target dead ⇒ Success · ⑤ a tank fleeing at 15 m/s — the drone leads it, comes within 1.5 m and descends steeper than 45° relative to it. `RotorcraftModelTests.CE2211_AFlyerThatIsItsWarhead_StrikesItsPoint_ItDoesNotBrakeOrArrive` pins the strike mode (the same body with arrival radius 2 still brakes). Demo: `ua-drone-shelter` (Urban Armour §8).

| as built | why / deviation |
|---|---|
| ★ `AirAttackProfile.Dive = 6` · `AirAttackProfiles.DetonatesOnImpact` (Pick's first row, MountsFor) · `AirAttackParams.SearchRadiusM / DiveAngleDeg` · `AirAttackState.StartedAt / BatteryOut` · `AirAttackNodes.Dive` (Search · Pursue · Dive · the battery) · `DefaultDiveHeightAgl` 60, `DefaultDiveAngleDeg` 60, `DefaultSearchRadiusM` 150, `DiveSteerPeriod` 0.2 s · ★ `DroneTargets.Pick / Score` | as the class diagram |
| the dive is re-aimed every 0.2 s, not every frame | each `LocomotionMoveTo.Issue` is a new intent on the wire |
| `DroneTargets.Hostile` = another force, not Neutral | perception remembers every other force, neutrals too |
| the dive flies the 60° line, led; ⭐ the strike's flight is the straight line to each dive point at full speed (CE-2213, `RotorcraftModel`) | ⛔ SUPERSEDED: *"ends near-vertical over the roof"* — the braking/descent cap was a defect for a flyer that is its warhead; CE-2211 strike mode in `RotorcraftModel` (D-3) |
| rails `AirAttackNodesTests.S6e_AnFpvDrone_PursuesATank_AndDivesOnItFromAbove_UntilItIsDestroyed` · `S6e_ADroneOnAPoint_SearchesIt_AndPicksTheEnemyTank_OverARiflemanAndItsOwnSide` · `S6e_ADroneFindingNothing_CirclesThePoint_ThenItsBatteryEndsInADiveStraightDown` · ⭐ `S6e_ADroneDivesOnAFleeingTank_LeadsIt_AndHitsItFromAbove` · `S6e_ADroneDivesOnAnEvadingTank_ZigZagLegs_AndStillHitsIt` — ⭐ **CE-2213: the drone is flown by the REAL `AirMotionSystem` / `RotorcraftModel` with the FPV type's catalogue data** (30 m/s, 120°/s, 15 m/s², its warhead). ⛔ SUPERSEDED: *"the stand-in flies as `RotorcraftModel`"* — it did not: it changed velocity instantly, hit an evading tank to 0.1 m while the live drone missed it by 5 m, and on the real model the evading rail went red (3 of 6, 2–17 m) until CE-2213's straight-line strike | red-proved by 9 mutants: no Dive pick · the dive never begun · the dive at the pursuit height · the person weight 1 · no force test · the circle steered at the point · no battery · no lead · strike mode off (model). `Hrot.SimHost.Tests` 1455 / 0 / 6 + the fleeing rail; `Fdp.Toolkits.Tests` Motion 17 / 0 |

## 10. Decisions — 🔒 APPROVED `2026-10-14` (R-2015)

| id | decision | rejected |
|---|---|---|
| **A1** | plane: a bank-to-turn point mass in the Air module | full flight dynamics · the helicopter model with a minimum speed |
| **A2** | the run-in heading is geometry the behaviour lays out | an arrival heading on the movement order |
| **A3** | bomb: gravity, no drag; one predictor stepping the flight's own gravity | a closed form that drifts once drag exists |
| **A4** | only Air-domain shooters add their velocity to a launch | every shooter (moves ground numbers) |
| **A5** | guided bombs are guidance kinds in `GuidedRoundSystem` (GPS slice later; laser later still) | a second steering system |
| **A6** | the weapon brain releases (Release profile), the same for AI and player | the behaviour releases (breaks R-261) |
| **A7** | JTAC: ⛔ **not in slice 1** (user) — later: a designator type, Strike with clearance, the laser as the round's "gunner" | — |
| **A8** | player plane: mouse-aim on the existing `ManualDrive` fields | new stick axes on the wire |
| **A9** | helicopter: acceleration and tilt; pop-up reuses the V4 exposure cycle | a separate helicopter combat behaviour |
| **B1** | the existing route entity + waypoint kinds + height above ground + holds; followed whole on the Muscle; the intent carries the route | the Brain feeding points one by one · a separate air-route type |
| **B2** | AI flight: follow the pre-smoothed path exactly; attitude derived from the curve | simulated dynamics for the AI |
| **B3** | player flight: simple — mouse-aim plane that cannot stall; helicopter + hover hold | stick-and-rudder |
| **B4** | one order set for every aircraft; one new **Strike** order; one `AirAttack` whose resolver picks the profile | a behaviour per pattern as orders · Attack taking a point |
| **B5** | the FPV attack is AirAttack's Dive profile | a separate drone attack behaviour |
| **B6** | the first bomb is unguided with an exact AI release | GPS guidance now |
| **B7** | take-off and landing by the motion model from the waypoint kinds, touchdown on the gear | the behaviour flies the landing |
| **B8** | the air assault is squad SOP rows (ride; dismount when the carrier is Unloading); the follow-up is the squad's task | the helicopter ejects everyone · a special air-assault order |
| **B9** ⛔ SUPERSEDED `2026-12-22` where the route ENDS on the ground by a runway: it lands ([Airfields §16c](DESIGN_Airfields_And_Runways.md)) | planes do not land in v1 (start airborne, orbit the route's end) | runways and taxiing |
| **B10** | `SquadEmbark` drill; the LZ holds until the named unit is aboard | the helicopter loads the squad · a timed hold |
| **B11** | the rescue is an authored mission tree | a hard-coded rescue behaviour |
| **B12** | 🔒 `2026-10-15` (R-2020, §7b) — Attack (an entity) prefers direct fire (gun, rockets); the bomb only if nothing else is aboard; Strike (a point) prefers the bomb — the weapon follows the target's kind, and never an unreasonably strong or expensive one, nor one that endangers others (W2, W3) | the bomb on everything |
| **B13** | 🔒 `2026-10-15` — a moving target: the attack re-reads its position (`ReplicatedMotion`) every 0.5 s until the run-in freezes, and aims at the LED point (velocity × the round's flight or fall time), handed to `FireAtPoint` — no executor change | aiming at where it is now |
| **B14** | 🔒 `2026-10-15` — an Attack flies passes until the target is destroyed, the chosen ammunition is gone, or 3 passes; a Strike is one pass | one pass for both |
| **B15** | 🔒 `2026-10-15` (R-2021, §7c AT1) — a round has its own collision bit, so the combat layer is hittable | patching the flight translator only |
| **B16** | 🔒 `2026-10-15` (§7c AT2) — rounds at an aircraft are led (`TargetLead.Point`, one helper for the aim path and B13); ground targets unchanged | lead for every target |
| **B17** | 🔒 `2026-10-15` (§7c AT3) — a killed aircraft falls and crashes through `DroneImpactSystem` | hover / fly on · delete at death |
| **B18** | 🔒 `2026-10-15` (§7c AT4) — both UH-60s get health and armour | — |

## 11. Slices and rails — in the features' own suites

| # | lane | slice | rails |
|---|---|---|---|
| **1** | backend | waypoint fields (ECS, save, wire) · `NavigationIntent.RouteEntityId` · ground `FollowRoute` resolves its pool on the Muscle (CE-2171) | `RoutePlanTranslatorTests` (the new fields round-trip) · `MapRoute*TranslatorTests` · a `--mode all` FollowRoute run (CE-2171 confirmed, then green) |
| **1** | ui | the route gizmo Z-up + height / kind / hold per waypoint (CE-2172) | the gizmo's own suite |
| **2** | backend | `AirRoute` + `AirPath`; `RotorcraftModel` route follower, acceleration, tilt, take-off / landing / holds, `NavigationPhase` air values, `ReleaseHold` | `RotorcraftModelTests`: `B7_ARouteFromTheGround_TakesOff_FliesAndLands_OnItsGear` · `B7_AGroundWaypoint_HoldsUntilReleased_ThenTakesOff` · `B2_TheSmoothedPath_PassesEveryWaypoint_WithinTheTurnRadius` |
| **3** | behaviors | squad SOP Ride / dismount-on-Unloading rows · `SquadEmbark` · `LoadCasualty` · the helicopter brain's hold release · scenarios **`ua-air-assault`** (insert) and **`ua-air-rescue`** (round trip) | `SquadManeuverTests` (embark drill, timeout) · `BasicSquadSopTests` (ride, dismount on Unloading, no re-dismount at a Pickup) · live in `SquadTacticsScenarioTests` |
| **4** | backend | `FixedWingModel` (Autonomous) + an attack-plane type · Air-domain launch velocity · the Mk-82 munition + `Bomb` category · `BombBallistics` · the Release profile | `FixedWingModelTests` · `FireProcessingSystemTests.A4_AnAircraftsBomb_KeepsItsVelocity_AGroundShotDoesNot` · `BombBallisticsTests.A3_ThePredictedImpact_IsTheFlownImpact` · `AimAndFireExecutorTests.A6_TheReleaseProfile_WaitsForTheCue` |
| **5** | behaviors | `OrderKind.Strike` + `StrikeOrder` · `AirPlatformMove / Hold / Attack / Strike` · `AirAttackProfiles` · `AirAttack` (LevelBomb first) · scenario **`ua-air-strike`** | `OrderVocabularyTests` (Strike has one DTO) · `TacticalIntentResolutionSystemTests.B4_EveryAircraft_ResolvesStrike_ToAirPlatformStrike` · `AirAttackNodesTests.B6_ALevelBombRun_HitsThePoint` |
| **6** | backend + ui · behaviors | the pilot models + `ControlScheme.FixedWing` + the camera attitude + HUD · then GunRun / RocketRun / PopUp / RunningFire / Dive (FPV) | per profile, in `AirAttackNodesTests`; possession in `PossessionTests` |
| **6a** | backend | 🔒 *"Approved"* (`2026-10-14`) — the air weapons the profiles need (handoff): a GAU-8-class 30 mm cannon on the A-10 (fixed forward) · an attack-helicopter type (AH-1 / AH-64 class) with a 70 mm rocket pod and a chin minigun · a Hydra-70-class UNGUIDED rocket · the doors-off UH-60's door stations start with an M134 and a door gunner (Weapon Systems W-I) | the catalogue suites; ⭐ `A4`'s Air-domain launch keeps the rocket's and the shell's carrier velocity |
| **6b** | behaviors | ★ the showcase demo **`ua-air-attack`**, five vignettes side by side: ① the A-10 level-bombs a point (slice 5) · ② the A-10 gun-runs a vehicle column · ③ the attack helicopter rocket-runs a position · ④ it fires its minigun on the move (RunningFire) · ⑤ the doors-off UH-60 orbits a target while its door gunners fire the M134s — a door gunner shot ⇒ his gun falls silent | the demo's live rail; `ua-air-strike` stays the small first proof of the bomb |

Slices 2 and 4 can run side by side on backend; slice 3 needs 1–2; slice 5 needs 4.

## ⭐ CE-14020 — **`MoveToLocation` is DESIGNED to be offered to aircraft, so it must WORK for one** *(aero, `2026-12-24`; INVENTORY + lean, not yet built)*

### 1. The defect

🔒 An aircraft given **`MoveToLocation`** *by name* — a scenario `do` row, or `POST /entities/{id}/order` with `kind: behavior` — **drives a GROUND move and flies into
the sea.** ⚠ Via an ORDER it is correct (`R-273` / `AQ90 A1`: orders publish KINDS and **the receiver picks** its own behaviour ⇒ an aircraft picks `AirPlatformMove`).

### 2. INVENTORY — the queries, and what they KILLED

| query | what it found |
|---|---|
| `scripts/find.sh MoveToLocation --glob '*.cs'` | **88 files, 238 lines** (graph 45 / grep 88) |
| `grep ClassesOf --include=*.cs` (production) | ⭐ **the seam is `Hrot.Core/Tkb/BehaviorFit.cs`** — `Fits` / `FitsAnyClass` / `ClassesOf` — with **ONE production adopter**, `ScenarioMissionService.cs:150` (the editor's offer list) |
| `DebugApiService.Orders.cs:123-127` | the `kind: behavior` branch checks the name **EXISTS** (`TryGetId`) and **never that it FITS** |
| the scenario corpus | **124 `MoveToLocation` rows across 60 files** — the blast radius of any refusal |
| `grep '\[Behavior(' … AirPlatform` | ⛔⛔ **only `MoveToLocation` and `DroneLaunchSwarm` declare `AirPlatform`** — and `FollowRoute`, its sibling, does **not** |

### 3. ⛔⛔ TWO fixes KILLED before building, each by one measurement

| ⛔ candidate | what killed it |
|---|---|
| **(a) adopt `BehaviorFit` at the order path and refuse a misfit** | 🔴 **`MoveToLocation` DECLARES `AirPlatform`** (`CgfNodes.cs:713`) ⇒ `Fits` returns **true** for an aircraft and the check **never fires.** The whole plan was inert |
| **(b) drop `"AirPlatform"` from its `Classes`** | 🔴 **the claim is DELIBERATE and golden-backed** — `docs/DESIGN_Orders_Params_Entity_Classes.md:2761`: *"`AirPlatform` because the category also meant military aircraft (`MoveToLocation`, `Idle` were offered to a helicopter before); **the golden showed them vanish without it**"*, and **:2778** records the 7 aircraft types **keeping `MoveToLocation`** ⇒ dropping it **reverts a measured decision** |

⇒ 🔒 **The design does not want `MoveToLocation` hidden from aircraft. It wants it to WORK on one.**

### 4. ⭐ The lean — **(c) resolve by class at the attach, the way an ORDER already does**

⭐ `R-273` / `AQ90 A1` already say **the receiver picks its own behaviour**; ⛔ the by-name path is the ONE place that bypasses it. ⇒ when `MoveToLocation` is attached
to an entity whose class chain is `AirPlatform`, **resolve it to `AirPlatformMove`** (this design's own behaviour, `R-2015`) instead of running the ground tree.

| ⭐ why (c) and not a refusal | |
|---|---|
| ⭐⭐ **it keeps every one of the 124 scenario rows working**, aircraft ones included — ⛔ a refusal breaks whichever of them name an aircraft | |
| ⭐⭐ **it is the SHARED rule, not a second one** — the same "the receiver picks" that orders already obey (CLAUDE.md: one implementation per concept) | |
| ⚠ **what would change the lean** | if resolution-at-attach turns out to belong to the registry rather than this behaviour, it moves there — the RULE is unchanged |

⭐ **As-built, part of it — CE-18071 (behaviors, `2026-12-27`, tutorial's proposal approved by the user):** `MoveToLocation`'s own channel write (`CgfNodes.Action_WriteMoveToChannel`)
now flies a FIXED-WING at the order's height when that is ≥ 30 m over the ground there (`FixedWingMinAglMetres`) ⭐ *(CE-15016: over the surface, by the shared `AirOrderNodes.OrderedAgl`)*, else at cruise (ground + `AirOrderNodes.DefaultCruiseHeightAgl`),
never to the surface; a helicopter still lands at the point (what `nv-carrier-heli-land` relies on). 📐 T52b's MiGs, ordered to 2 100 m, had come down to 643 m in 30 s. ⚠ This is the
minimal fix inside the ground tree, NOT lean (c): resolving `MoveToLocation` → `AirPlatformMove` at the attach stays open below.

⛔ **(c) not built.** ⚠ **Blast radius is 124 rows across 60 scenarios**, so it needs the naval + air scenario suites as its gate, and `TheOfferedBehavioursFitTheEntityTests`'s
golden re-read (⛔ never regenerated blind).

## ⭐⭐ CE-14020 RE-MEASURED — **the blast radius is ONE row, and the premise needs checking** *(aero, `2026-12-25`)*

### 1. The number I had been treating as the risk

📐 I recorded the blast radius as *"124 `MoveToLocation` rows across 60 scenarios"* and let it hold the row back. ⭐ **Measured properly** — every `do` row's
`who` resolved to its entity's TKB type:

```
MoveToLocation do-rows        119 total
   ground / ship              118
   AIRCRAFT                     1     ← nv-carrier-heli-land  (Helo, TKB 404)
```

🔒 **One aircraft row in the whole corpus, and it is aero's own.** ⇒ ⛔ the "124 rows" figure counted every use of the behaviour, **not the uses the fix would
change** — a classic over-count, and it had been deterring the work.

### 2. ⚠⚠ And it puts the ROW'S PREMISE in question

🔒 **`nv-carrier-heli-land` gives a helicopter `MoveToLocation` and PASSES** — it lands on the carrier. ⇒ ⛔ *"an aircraft given a ground move flies into the
sea"* is **not what happens every time**, and the row is worded as if it were.

| ⭐ what to establish before building | |
|---|---|
| **when does it actually fail?** | ⚠ the original report was a ground-move behaviour given **by name**; this passing case is the same shape ⇒ the difference is something else (the target's height? the aircraft being parked vs airborne?) |
| **does the fix change the passing case?** | ⭐ resolving to `AirPlatformMove` would reroute **exactly this one row** — ⇒ **its scenario is the whole gate**, which is a cheap gate, not a frightening one |

⇒ ⭐ **CE-14020 is much smaller than it looked, and less certain.** ⛔ Neither is a reason to build it blind: the next step is to find a case where it DOES fail,
since the one case in the corpus works.
