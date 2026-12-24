<!--STATUS
state: LIVE
updated: 2026-12-20
build-state: READY-TO-BUILD — UG-1…UG-12 approved by the user 2026-12-19 (R-4419: "Yes to both" — the kamikaze robot and possession through the remote console; "Also the game ai for drones looking for those ugv and attacking them")
current-answer: §1 goal · §2 how they are used (sourced) · §3 module diagram · §4 classes · §5 the robot's state machines · §6 the robot cell · §7 drones hunting robots · §8 decisions · §9 scenarios · §10 tasks
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - ../naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — OWNS the crewless vehicle on WATER (DESIGN, 2026-12-24)
  - DESIGN_Drone_War_Behaviours.md — OWNS the kill chain (§7), DroneRecon / DroneFpvHunt (§5), DroneTargets' priority (DW-4) and the drone team post (R-4409) — §7 here EXTENDS them with the robot as a target, never a second chain
  - DESIGN_Trench_Fighting.md — the trench a robot post covers; the direction finding a jammer pays for (§6, R-4415) — the same rule prices a robot's control link
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the drone airframe, jamming (§5a, DroneJamming) and the operator (§5b); the remote link a robot shares
  - ../devices/DESIGN_Simulated_Devices.md — §3.13c OWNS the ground station (RemoteControl, D-104), the remote pilot (RemotePilotBehavior) and the link failsafe (D-107) a robot is driven through
  - ../vehicle-tactics/DESIGN_Checkpoint_And_Ramming.md — OWNS RamTarget (CE-4622) the kamikaze robot drives with
  - ../../DESIGN_Civilians_And_Crowd_Control.md — §5l OWNS DetonateCharge / Charges (the carried charge) the kamikaze robot fires
  - ../../RESEARCH_Modern_Battlefield.md — UGVs carry the last kilometres of logistics; availability and attrition (L112-L118, L219)
  - PLAN_Modern_Front.md — the programme
-->
# Combat ground robots (UGV) — the gun robot, the kamikaze robot, the robot cell, and the drones that hunt them

## 1. Goal

🔒 User, `2026-12-19`: *"How could we create a robot for fighting, meaning a really small vehicle which is carrying a machine gun?"* (to unreal-ig) ·
*"I would like to think about the game AI behaviors for such a UGV."* · *"I assume there will be multiple of them used at once for effectivity,
because they are cheap, lightweight"* · *"Yes to both. Also the game ai for drones looking for those ugv and attacking them (reckon tells hq to send
attack drone at last known location or something like that)"*

A light Ukrainian-class combat robot (Lyut: a small wheeled body, a 7.62 mm machine gun in a 360° remote turret, ~700 rounds, ~800 m —
unreal-ig's [NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Light_Combat_Ugv.md)) and a kamikaze robot of the same body; game AI for one
robot, for several robots of one cell, and for the enemy drones that hunt them. ⭐ Players can possess a robot through the remote console.

## 2. How they are used in Ukraine *(sources at the end; mostly unit-reported — ⚠ treat outcomes with caution)*

| pattern | what happened | what the AI takes from it |
|---|---|---|
| **a robot holds a post** | a Droid TW (12.7 mm) held a crossroads ~45 days instead of a squad; soldiers drove it in each morning and out each evening; the operator ~10 km back confirmed targets with an overhead drone before firing; the enemy did not notice there was no squad | UgvPost: still, concealed, fires only at a CONFIRMED target; a daily window; ammunition and battery end it |
| **robots + drones assault, no infantry** | Khartiia, Dec 2024 near Lyptsi: gun turrets, kamikaze and mine-laying robots with FPVs and bombers, run from overhead drones; 3rd Assault Brigade, Jul 2025: robots and FPVs made a bunker surrender | the robot assault: a drone fixes, guns suppress, kamikaze robots go to the door, FPVs strike |
| **several at once** | units use several armed robots at once; the largest reported: 28 robots, 8 rigged to explode — seen from far off and stopped by FPVs | a cell of 3–6; ⚠ a massed daylight advance FAILS — staggered routes, night or fog |
| **the weaknesses** | FPVs hunt them; "4 of 5 fail to arrive" under drones on rough ground; the radio link is jammed (fibre in testing, snags on debris); daytime movement avoided | the drones hunt them (§7); link loss (UG-6); the cell moves at night |
| **mostly logistics** | some units went back from gun robots to cargo | (out of scope here — a cargo robot is a later item) |

## 3. Who runs what (module diagram)

```mermaid
graph TD
  subgraph Brain["brain node (behaviours)"]
    RC["RobotCell play (NEW) — the cell's operators"]
    UP["UgvPost (NEW)"]
    US["UgvSupportFire (NEW)"]
    UK["UgvKamikaze (NEW) = RamTarget + DetonateCharge"]
    RP["RemotePilotBehavior (existing, widened to ground)"]
    DR["DroneRecon / DroneFpvHunt (existing, + the robot as a target)"]
    AT["AirThreat (existing rule, CE-13028)"]
  end
  subgraph Muscle["sim host"]
    CK["CarKinematicsSystem (skid-steer hull, existing)"]
    WS["WeaponSystems: a self-operated mount (CE-8333, existing)"]
    DJ["DroneJamming (existing, widened to ground robots)"]
    EL["EmitterLocatingSystem (existing): the control link fixes the cell"]
  end
  RC --> UP
  RC --> US
  RC --> UK
  UP --> WS
  US --> WS
  RP --> CK
  UP --> AT
  DJ -.->|"link lost"| RP
  EL -->|"SPOT on the cell"| DR
  DR -->|"robot seen: SPOT, then the kill chain"| DR
```
*What it shows: the only NEW boxes are the robot's three behaviours and the cell's play; driving, the gun, jamming, the link failsafe, direction
finding and the hunting drones are existing machinery widened from flying drones to ground robots (UG-4).*

## 4. Classes

```mermaid
classDiagram
  class TkbUgvGun { <<NEW TKB type>> ~1.5 x 1.0 x 0.8 m · skid-steer · 10-12 km/h · fragment armour · battery }
  class TkbUgvKamikaze { <<NEW TKB type>> same body · a carried charge, no gun }
  class SelfOperatedMount { <<existing, CE-8333>> 7.62 MG · yaw 360 · pitch -10..+75 · 700 rds }
  class RemoteControl { <<existing, widened>> ground mode: drive · hold · return }
  class DroneLink { <<existing, widened>> link state · failsafe hold then return }
  class Charges { <<existing, BM>> a carried charge · Ask }
  class UgvPost { <<NEW behaviour>> Hide · Watch · Confirm · Burst · Shift · GoHome }
  class UgvSupportFire { <<NEW behaviour>> Bound · Position · Suppress · Pull back }
  class UgvKamikaze { <<NEW behaviour>> Approach · Dash · Detonate }
  class RobotCell { <<NEW play>> robots · operators · a watching drone · line or assault }
  class DroneTargets { <<existing, extended>> + robot kind in the priority (UG-10) }
  TkbUgvGun --> SelfOperatedMount
  TkbUgvKamikaze --> Charges
  TkbUgvGun --> RemoteControl
  RemoteControl --> DroneLink
  UgvPost ..> SelfOperatedMount
  UgvKamikaze ..> Charges
  RobotCell "1" o-- "3..6" UgvPost
  RobotCell o-- UgvSupportFire
  RobotCell o-- UgvKamikaze
```
*What it shows: a robot is a vehicle with no crew whose own brain works its gun — the CE-8333 self-operated station mount — so no crew seat and
no new weapon path; the kamikaze robot is the car-bomb pair (RamTarget + DetonateCharge) on a small body.*

## 5. One robot — the state machines

### 5.1 UgvPost (the 45-day post)

```mermaid
stateDiagram-v2
  [*] --> Hide
  Hide --> Watch : in its firing spot, still (concealed)
  Watch --> Confirm : a contact in its sector
  Confirm --> Burst : identified as enemy AND confirmed (its own optic in range, or the cell's drone sees it)
  Confirm --> Watch : not confirmed in 10 s
  Burst --> Shift : fired (it is revealed)
  Shift --> Watch : at an alternate spot 20-50 m off
  Watch --> GoHome : ammunition < 15 % · battery at reserve · the window ends
  Watch --> Freeze : a drone sensed, not attacking it
  Freeze --> Watch : 10 s clear
  Watch --> Dash : a drone ATTACKING it (AttackingMe)
  Dash --> Watch : under overhead cover, or the drone gone
  GoHome --> [*]
```
*What it shows: the robot obeys the same concealment rule as a soldier (stillness hides, firing reveals) and fires only at a CONFIRMED target —
the human-in-the-loop every source describes, played by the cell (UG-3).*

### 5.2 UgvSupportFire and UgvKamikaze

```mermaid
stateDiagram-v2
  state SupportFire {
    [*] --> Bound
    Bound --> Position : at the next covered spot (EQS cover for a hull)
    Position --> Suppress : the target in reach
    Suppress --> Bound : ordered forward
    Suppress --> PullBack : ammunition out / hit
  }
  state Kamikaze {
    [*] --> Approach
    Approach --> Dash : within 50 m of the door / corner, its route clear
    Dash --> Detonate : at the target (RamTarget's contact) or stopped within 3 m
    Detonate --> [*]
  }
```
*What it shows: neither needs a new mover — Bound is the existing cover-to-cover hull move, Dash is RamTarget, Detonate is DetonateCharge.*

### 5.3 The link (all robots)

| link state | the robot | basis |
|---|---|---|
| up | as ordered | — |
| ⭐ lost (jammed, out of range, the cell destroyed) | **holds still** `FailsafeSeconds` (scenario, default 60 s), then **backs along its route** to where the link last worked | the drone's D-107 failsafe, the ground mode (UG-6) |
| fibre (a scenario option) | never jammed; its cable snags (a later item) | research |

## 6. Several robots — the robot cell

```mermaid
sequenceDiagram
  participant C as RobotCell (operators in the post)
  participant D as cell's recon drone
  participant G as gun robots (UgvSupportFire)
  participant K as kamikaze robots
  participant F as friendly FPVs (SupportCommand)
  C->>C: waits for night or fog (UG-8), staggered routes
  C->>D: launch over the objective
  D-->>C: the objective's men and doors (contacts)
  C->>G: bound to support positions, two routes
  G->>G: suppress the trench / bunker (confirmed targets only)
  C->>F: FireSupport on the defenders who show (existing request)
  C->>K: go to the door / trench corner, one after another
  K->>K: Dash, Detonate
  C->>G: pull back when ammunition or the window ends
```
*What it shows: the cell is a commander's play over existing pieces — the only robot-specific rule is WHO confirms a target (the drone) and WHEN
it moves (night, fog, staggered).*

| cell mode | what | basis |
|---|---|---|
| **line** (defence) | 3–4 UgvPosts whose sectors cross on the approach routes and cover each other's dead ground; brought in and out daily | the 45-day post, scaled |
| **assault** | the sequence above | Khartiia / 3rd Assault |
| the cell itself | the drone team post (R-4409, CE-13027): ONE bunker entity — operators, antennas; destroyed ⇒ every robot's link is lost | one entity for a remote cell |

## 7. Drones hunting robots — the kill chain, extended *(user: "recon tells hq to send attack drone at last known location")*

```mermaid
sequenceDiagram
  participant R as DroneRecon
  participant H as SupportCommand (HQ)
  participant T as DroneTeam
  participant F as DroneFpvHunt
  participant E as EmitterLocatingSystem
  R->>R: Orbit — a robot moving (Follow) or still (Linger: concealment)
  R->>H: SPOT "robot" at its last known location (existing report)
  H->>T: strike order on the point (existing, DW-2)
  T->>F: launch on the point (after the strike delay)
  F->>F: Search round the point - robot first in its priority (UG-10)
  F->>F: Pursue, Dive - or Loiter at the last spot, then report it
  E->>H: the robot's CONTROL LINK fixed after 30 s on (R-4415's rule) ⇒ SPOT on the CELL
  H->>T: strike the cell (the post: highest priority — DW-4)
```
*What it shows: nothing new in the chain — the robot is one more target kind; the decisive counter is the SECOND arrow: its control link is an
emitter like a jammer, so a robot driven for long reveals its operators, and killing the cell blinds every robot at once.*

## 8. Decisions — ✅ approved (R-4419, user `2026-12-19`: *"Yes to both"* + the drone hunt)

| # | decision | why | rejected |
|---|---|---|---|
| **UG-1** | two TKB types on one body: **gun robot** (7.62 mm MG, remote turret 360° / −10…+75°, ~700 rounds, ~800 m) and **kamikaze robot** (a carried charge, no gun); ⭐ **DIS (R-4421): gun robot `1.1.0.50.200.0.0`, kamikaze robot `1.1.0.50.201.0.0`** — SISO land 50 *Unmanned* (`DisCodes.LandCategory.Unmanned`, `DisCodes.cs:80`), country 0, HROT subcategories from 200 as the air drones (`BuiltInDisTypes.cs:74-79`); the IG keeps land 50 as the shared body and tells the two apart by the subcategory | the Lyut class (sourced); the kamikaze makes the assault work (user: yes) | a 12.7 mm class (heavier, later) |
| **UG-2** | the gun is a **self-operated mount** worked by the robot's own brain (CE-8333's station mount) | one weapon path; no fake crew | a crew seat with a hidden gunner |
| **UG-3** | a robot **fires only at a CONFIRMED enemy**: its own optic within its range, or the cell's drone sees it | every source: a human confirms, usually by drone | autonomous fire at any contact |
| **UG-4** | remote control, link and failsafe, battery and jamming are the **drone's**, widened from "unmanned air" to "unmanned" | one implementation (`RemoteControl`, `DroneLink`, `IsUnmannedAir`, `DroneJamming`) | a robot-only copy |
| **UG-5** | ⭐ **a player can possess a robot through the remote console** (the ground station's view and sticks, as a drone) | user: yes | a direct possession that skips the console |
| **UG-6** | **link lost** ⇒ hold `FailsafeSeconds`, then back along the route to the last good spot | the drone's D-107, ground mode | drive on blind |
| **UG-7** | **UgvPost obeys the soldier's concealment rule** — still hides, firing reveals, then it shifts 20–50 m | the drone war's DW-8 rule, one rule | a robot that is never revealed |
| **UG-8** | the cell **moves at night or in fog by default** and on **staggered routes**; a daylight mass advance only when ordered | the 28-robot attack seen from afar | free daylight movement |
| **UG-9** | the **robot cell is the drone team post** (one bunker entity); destroyed ⇒ all its robots lose the link | R-4409; one remote-cell model | a cell as loose soldiers |
| **UG-10** | **drones hunt robots** by the existing kill chain; `DroneTargets` ranks a robot with the vehicles, a MOVING one above a still one | user: "recon tells hq …"; DW-4 | a separate hunt behaviour |
| **UG-11** | a robot's **control link is an emitter**: driven continuously 30 s it is fixed, and the fix names the CELL (R-4415's rule, `EmitterLocatingSystem`) | the real counter: find the operators | the link invisible to direction finding |
| **UG-12** | **kamikaze = RamTarget + DetonateCharge** on the robot body | the car bomb's pair exists | a new kamikaze mover |

## 9. Scenarios *(R-4277 — written before the feature; realism rows strict, outcomes not judged, R-3130)*

| scenario | what | rows |
|---|---|---|
| `front-ugv-post` | a gun robot posted at a crossroads; a Red patrol approaches; a Red recon drone later | it fires only after the patrol is identified · it shifts after firing · it never fires at the drone · under the drone it is still until it is attacked |
| `front-ugv-confirm` | the same, the cell's drone grounded and the patrol beyond the robot's optic | ⭐ it does NOT fire (no confirmation) · it fires within 10 s once the drone sees the patrol |
| `front-ugv-link` | a jammer switched on near a moving robot | it stops within 1 s · after the failsafe it backs to its last good spot · a fibre robot drives on |
| `front-ugv-assault` | a cell of 2 gun + 2 kamikaze robots at night against a bunker | the guns reach support positions on two routes · they suppress before a kamikaze reaches the door · each kamikaze detonates within 3 m of the door or its target |
| `front-ugv-hunted` | a gun robot moving in daylight; Red recon + drone team | the recon SPOTs it · an FPV is launched on its last known location · ⭐ a robot that stays still under cover is not found within the loiter budget |
| `front-ugv-cell-fixed` | a robot driven continuously for minutes | its cell is fixed after ~30 s · a strike is ordered on the CELL · the cell destroyed ⇒ every robot holds (link lost) |
| `front-ugv-possessed` | a player possesses a robot through the console | the console drives it and fires its gun · link loss shows on the console and the robot holds |

## 10. Tasks

| # | task | lane | what | needs |
|---|---|---|---|---|
| 1 | **CE-13067** | backend | UG-1 the two TKB types (body, self-operated MG mount, carried charge); UG-2; the IG's DIS | — |
| 2 | **CE-13068** | backend | UG-4 widen remote control / link / failsafe (UG-6 ground mode) / battery / jamming from "unmanned air" to "unmanned"; UG-11 the control link as an emitter | CE-13067 |
| 3 | **CE-13069** | behaviors | UgvPost (UG-3, UG-7), UgvSupportFire, UgvKamikaze (UG-12); link loss in `RemotePilotBehavior` | CE-13067, CE-13068, CE-13028 |
| 4 | **CE-13070** | behaviors | the RobotCell play (line, assault; UG-8, UG-9) | CE-13069, CE-13027 |
| 5 | **CE-13071** | behaviors | UG-10 the robot in `DroneTargets` and DroneRecon's Follow / Linger (extends CE-13034 / CE-13031) | CE-13067 |
| 6 | **CE-13072** | ui | UG-5 the remote console for a ground robot (drive, gun, link state) | CE-13068 |
| 7 | **CE-13073** | unreal-ig | the gun robot's turret driven by HROT's aim, the kamikaze body, the burst | CE-13067 |

### 10b AS BUILT — CE-13072 the console for a robot, the ui half *(ui `2026-12-22`)*

| design said | built | rail (red-proved) |
|---|---|---|
| UG-5 possession THROUGH the console — the ground station's view and sticks, as a drone | ⭐ the station / `RemoteControl` / link / battery are the drone's, widened by backend (CE-13068, UG-4): ui adds only what the OSD showed wrongly — `DroneStationHudGizmo.Telemetry.Ground` (the controlled machine's class chain names `Ugv`, the ONE class table): the readout row's ALT slot says **UGV** (a robot has no altitude), speed / home / link / battery / failsafe are the drone's own rows. ⚠ **DEVIATION:** no new console panel and no mockup — nothing else differs on screen; the gun is the console's existing weapon control (UG-2: the robot's own brain works the station mount) — ⚠ `front-ugv-possessed` was NOT run here (it needs a launched cluster) | `DroneStationHudGizmoTests.CE13072_…` (gun / kamikaze robot ⇒ `UGV`, no `ALT`; a drone ⇒ `ALT`) |

### 10a AS BUILT — CE-13067 the two robots *(backend `2026-12-21`)*

| design said | built | why |
|---|---|---|
| two TKB types on one body | `Ugv_Gun` **129**, `Ugv_Kamikaze` **130** — ONE helper `NedTkbCatalog.Ugv`: 1.5 × 1.0 × 0.8 m, tracked (skid-steer), 3.2 m/s (~11.5 km/h), turns on the spot, 700 kg, armour 6 / 5 / 5 / 3 mm (fragments), health 200, a camera at 0.7 m seeing 800 m, an electric drive heard 100 m, a brain | one body, the difference is the station |
| the gun: a self-operated MG mount (UG-2, CE-8333) | `WeaponSystem_UgvMg` **627** (the RWS 7.62 with a 700-round belt, 800 m, its ring −10…+75° all round) in the robot's ONLY seat, a ring station started `RemoteOperated`, `OperatesItself` — its own controller, `CanShoot` kept (rail: the CE-8333 theory's third row) | no crew seat, no hidden gunner |
| the kamikaze: a carried charge (UG-12) | its ONLY seat a stowed, concealed CARGO station starting with `WeaponSystem_ExplosiveCharge` — the car bomb's boot | `RamTarget` + `DetonateCharge` find it as they find a car's |
| DIS (R-4421) | 1.1.0.50.200 / 1.1.0.50.201 (`BuiltInDisTypes`); the class table gains `Ugv` (1.1.*.50), `GunUgv` (…50.200), `KamikazeUgv` (…50.201); the MG 1.1.0.42.3.1 (a sentry-class gun) | the IG keeps land 50 as the shared body ([NOTE](../../blueprints/batches/NOTE_Backend_To_Ui_UnrealIg_Robots_Built.md)) |
| ⏭ the remote control, link, failsafe, battery, jamming | not yet — CE-13068 widens the drone's | the robot has no battery today |

Rails: `NedTkbBuilderCombatTests.CE13067_TheTwoRobots_…`, `CreateEntityRequestSystemTests.CE8333_…` (the gun robot's ring row).

### 10b AS BUILT — CE-13068 slice 1, the robot's battery and radio *(backend `2026-12-22`)*

| design said (UG-4) | built | why |
|---|---|---|
| the battery and the link are the drone's, widened to "unmanned" | a NON-flying type with `Gen.Battery` (`BatteryDto.EnduranceSeconds`) gets `DroneBattery`, `RadioLink` and (with `RemoteLinkDto`) `DroneLink` at creation — `GroundBatteryTkbTranslator`, beside `FlightTkbTranslator` | `RadioLinkSystem` keys on the battery ⇒ the station rule, the walls, the ground, the JAMMER and the control model reach the robot unchanged |
| its battery | drained by the SAME `DroneBatterySystem`: a flyer in the air by its flight's endurance; a ground robot on TIME while it stands (its drive, gun and radio run whether it moves or not) | ⚠ design value: 4 h |
| the robots | both: `RemoteLinkDto` 3 km, failsafe 5 s; `Gen.Battery` 4 h | ⚠ design values |
| ✅ UG-11 the control link as an emitter *(slice 2, `2026-12-22`)* | `ControlLinkEmissionSystem` (the CGF pack, beside the jammer's): while a RADIO robot (not fibre — `DroneJamming.IsFibre`, the frame prepared by the system itself) is DRIVEN — moving > 0.5 m/s with its link up — its STATION (`DroneHqs.StationOf`: the device flying it, else its HQ — the cell) radiates `RadarEmission{Link, ControlLink}` (no radar, jams nothing; a station's own radar / jammer never overwritten); stopped ⇒ quiet, its clock restarts. The ONE `EmitterLocatingSystem` fixes it after 30 s as a contact naming no equipment (`EquipmentOf`, shared with the jammer). ⚠ "driven" = moving with a live link until UG-6's ground mode gives an explicit one | `AirAttackNodesTests.CE13068_ADrivenRobotsControlLink_…` (red-proved: no station; the class rule) |
| ⏭ the ground mode (UG-6) — and with it the robot scenario | behaviors' `RemotePilot` (CE-13069) | — |

Rails: `DroneBatterySystemTests.CE13068_AGroundRobot_…` (red-proved), `NedTkbBuilderCombatTests.CE13067_…` (battery + link rows).

⚠ Order: after the visuals and behaviors' group A (user `2026-12-18`) — backend after CE-13048 / CE-3588; behaviors after its modern-front queue's
group C (the drone rules it reuses).

## INVENTORY *(queries run `2026-12-19`)*

| query | found |
|---|---|
| `search_graph .*(RemoteControl\|DroneOperator\|DroneLink\|LinkLoss\|Overwatch\|Ambush\|VehicleSop\|HullDown\|Unmanned\|Robot\|Ugv).*` Class | `RemoteControl`, `DroneLink`, `DroneOperatorBehavior`, `BasicVehicleSop`, `HullDownAttack*`, `BoundingOverwatch*`, `TravellingOverwatchManeuver`, `Ambush` — ⛔ no UGV / robot |
| `search_graph .*(Vbied\|CarBomb\|Detonat\|SelfDestruct\|GroundStation\|RemotePilot).*` Class | `DetonateChargeBehavior`, `RemotePilotBehavior`/`RemotePilotState`, the detonation family |
| grep `IsUnmanned` | `DroneBattery.IsUnmannedAir` only (`DroneBattery.cs:33`) ⇒ every remote rule is air-only today (UG-4) |
| grep self-operated weapon | `WeaponSystems.cs:51` (CE-8333: a station whose weapon operates itself) |
| grep VBIED | `RamTargetBehavior` (CE-4622), `DetonateChargeBehavior` |
| ⚠ not measured | whether `DroneJamming` already reaches a ground entity |

Sources: [Euromaidan Press — 45 days](https://euromaidanpress.com/2025/12/23/ukrainian-ground-robot-takes-over-trench-duty-holds-line-for-45-days-straight-video/) ·
[Euromaidan Press — 28 robots](https://euromaidanpress.com/2026/11/06/28-ugv-assault/) · [Euromaidan Press — Kharkiv, Dec 2024](https://euromaidanpress.com/2024/12/17/ukraine-military-deploys-dozens-of-ground-robots-uavs-fpv-drones-in-historic-combat-operation-in-kharkiv-oblast/?swcfpc=1) ·
[Ukrainska Pravda — Jul 2025](https://www.pravda.com.ua/eng/news/2025/07/09/7520954/) · [Forbes](https://www.forbes.com/sites/davidkirichenko/2026/06/30/ukraine-wants-robots-to-fight-its-ground-war/) ·
[Defence Ukraine](https://www.defenceukraine.com/en/insights/ugvs-ukraine-eastern-front/) · [IEEE Spectrum](https://spectrum.ieee.org/ukraine-ground-drones) ·
[MWI West Point](https://mwi.westpoint.edu/networked-for-war-lessons-from-ukraines-ground-robots/) · [TWZ — fibre robots](https://www.twz.com/land/unmanned-ground-vehicles-controlled-via-fiber-optic-cables-being-tested-by-ukraine) ·
unreal-ig's sources in its NOTE (MoD of Ukraine, Defence Blog, Ukrainska Pravda 2026-02).
