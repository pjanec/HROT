<!--STATUS
state: LIVE
updated: 2026-12-25
build-state: DESIGN (scope and finale set by the user 2026-12-25, §1; the lane split awaits a yes; nothing built)
current-answer: §1 the scope · §3 what is missing, by lane · §4 the pictures · §5 the scene · §6 what is checked
stale-below: nothing
known-rot: none
known-conflict: none — this is a CUT of DESIGN_Harbour_Raid_And_Ship_Defence (its HR-1 and HR-3 without the net, the raid brain, the guard); what is built here stays there
related-designs:
  - DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS the full raid (net, roles, guard) and ship defence; this is its first, smaller demonstration
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — OWNS launch platforms and the autonomous swarm (DW-25, DW-30, DW-31), reused whole
  - ../vehicle-tactics/DESIGN_Missiles_And_Ammo.md — OWNS the guided round the boat fires
  - DESIGN_Water_And_Boats.md — OWNS boat motion, the `coast` map with its quay (W1), and flooding (what a hit does to a ship)
  - ../modern-front/DESIGN_Combat_Ugv.md — OWNS the crewless vehicle on land; these boats follow it
-->
# DESIGN — DEMO: SEA DRONES ATTACK A HARBOUR

🔒 **User, `2026-12-24`:** *"i want to demonstrate the USV firing missiles and releasing FPV drones, best against some land target like a harbor with a ship parked there"*. 🔒 **`2026-12-25`:** *"plan the demo with the RAM boat finale … the demo should end with just telling the drones to start the attack,
but not trying to do any check if that was successful. It should be left to the HROT engine without any investigation by the ai model. Same applies to the missile attack. The missile shall be fired, and that's it."* · *"break this down into a set of trackable items that we might give to … just 2 lanes"*.

## 1. The scope

| part | the demo gives | ⛔ outside this work, both lanes |
|---|---|---|
| **FPVs** | the boat stops, they are released, their existing behaviour is started with an area | how they fly, find, choose or strike anything: not read, not changed, not tuned, not tested, not judged |
| **missiles** | the boat's existing fire order is given, four rounds | how they fly and what they do to the ship: the same |
| **ram boat** | the plan drives it to a fixed point at the moored ship's side; there its charge is set off | no pursuit, no aiming: the ship does not move |
| **the result** | whatever the engine makes of it, watched by a person | no row, probe or test asks whether an attack succeeded |

⚠ **Said openly, so nobody is surprised:** the FPVs may pick the ship instead of the guns, the missiles may miss, and the ship may stay afloat. If the show then looks wrong, a PERSON decides what to do.

## 2. What is seen *(about three minutes)*

| time | |
|---|---|
| 0:00 | Morning. A patrol ship lies at the quay, two guns and a radar truck beside her. Three small boats with nobody aboard come in |
| 0:20 | The first stops 450 m out; six FPVs rise from its deck and are told to start |
| 1:15 | The second runs in to 400 m and fires four missiles |
| 2:00 | The third runs in at full speed and bursts at the ship's side |
| 2:15 | The first two turn away |

## 3. What is missing — two lanes

**Already there:** boats that sail without a crew · launching FPVs from a stock · the fire order and a missile · an explosive charge as cargo · plans with timers · the `coast` map with its quay · guns, crews, ship · the speedboat in Unreal.

| task | lane | item | done when |
|---|---|---|---|
| **CE-19026** | **acro** | the merged code compiled; naval, type-catalogue and scenario-loading tests run | green, or each red known from before |
| **CE-19027** | **acro** | three boat types on the speedboat's hull, no seats: **144** carrier (six FPVs) · **145** missile boat (four rounds) · **146** ram boat (charge in its hold) | they appear in the picker and sail |
| **CE-19028** | **acro** | releasing from a boat: a start height above the deck, only while nearly stopped; the launch order offered to boats | six drones exist above the deck, the boat is slow |
| **CE-19029** | **acro** | orders offered to boats: move, fire at a target, set off the charge (today a MAN's order) | each order is accepted by a boat |
| **CE-19030** | **acro** | the scene and its plan `usv-harbour-attack`; four cameras | it plays from Play, in the editor and on a cluster |
| **CE-19031** | **unreal-ig** | looks for 144 / 145 / 146: the speedboat without seats, a flat deck, a rail with four tubes, a covered bow | all three told apart at 300 m |
| **CE-19032** | **unreal-ig** | the boat's stock seen: FPVs on the deck, tubes full, both empty after | the count follows the boat's own stock |
| **CE-19033** | **unreal-ig** | the burst at the water line: a column of water, spray, smoke | seen on the charge's burst beside a hull |
| **CE-19034** | **unreal-ig** | a damaged ship at her berth: smoke; settling and listing as HROT states it | follows the ship's own state, nothing invented |
| **CE-19035** | **unreal-ig** | the show run on Windows and filmed | a person has seen it |

**The lanes do not wait for each other:** the three type numbers, the hull (6.7 × 2.1 m, the speedboat's) and the point the FPVs rise from (1 m above the deck, amidships) are fixed here. Until CE-19031 the speedboat stands in. Only CE-19035 needs everything.

## 4. The pictures

```mermaid
graph LR
  subgraph acro
    A26["19026 compile, test"] --> A27["19027 three types"]
    A27 --> A28["19028 release from deck"]
    A27 --> A29["19029 orders for boats"]
    A28 --> A30["19030 scene and plan"]
    A29 --> A30
  end
  subgraph unreal-ig
    U31["19031 boat looks"] --> U32["19032 stock seen"]
    U33["19033 water burst"]
    U34["19034 damaged ship"]
    U35["19035 filmed run"]
  end
  A30 --> U35
  U32 --> U35
  U33 --> U35
  U34 --> U35
```
*What it shows: one meeting point, at the very end.*

```mermaid
graph TD
  PLAN["the scenario's plan<br/>timers only"] -->|move| NAV["NavalMotionSystem - existing"]
  PLAN -->|start| L["DroneLaunchSwarm - existing, + boats"] --> R["DroneStrikeGroups - existing, + from a deck"]
  R -->|handed over| E1["the FPVs' own behaviour<br/>untouched"]:::out
  PLAN -->|fire| F["FireAtTarget - existing, + boats"] -->|handed over| E2["the missile's own flight<br/>untouched"]:::out
  PLAN -->|set off| D["DetonateCharge - existing, + boats"] --> E3["blast, damage, flooding<br/>untouched"]:::out
  classDef out fill:#eee,stroke:#888
```
*What it shows: where this work ends. The grey boxes are the engine's and stay closed; no new system runs each frame.*

```mermaid
classDiagram
  class Boat_Speed { <<existing type 127>> hull, engine sound }
  class Usv_DroneCarrier { <<NEW type 144>> stock of six }
  class Usv_Missile { <<NEW type 145>> four rounds }
  class Usv_Ram { <<NEW type 146>> charge in the hold }
  class DroneHqDto { <<existing, grows>> LaunchForwardM ; LaunchAboveM ; MaxLaunchMps }
  class DroneStockDto { <<existing>> }
  class WeaponMount { <<existing>> }
  class ExplosiveCharge { <<existing>> }
  Boat_Speed <|-- Usv_DroneCarrier : hull numbers
  Boat_Speed <|-- Usv_Missile : hull numbers
  Boat_Speed <|-- Usv_Ram : hull numbers
  Usv_DroneCarrier *-- DroneHqDto
  Usv_DroneCarrier *-- DroneStockDto
  Usv_Missile *-- WeaponMount
  Usv_Ram *-- ExplosiveCharge
```

```mermaid
sequenceDiagram
  participant P as plan
  participant C as carrier 144
  participant M as missile boat 145
  participant R as ram boat 146
  P->>C: sail to 450 m, stop
  P->>C: release, start - an area
  Note over C: from here the engine alone
  P->>M: at 60 s - sail to 400 m, fire four
  Note over M: from here the engine alone
  P->>R: at 105 s - full speed to the point at the ship's side
  P->>R: set off the charge
  P->>C: at 135 s - leave
  P->>M: at 135 s - leave
```

## 5. The scene *(`coast`; the sea is south of the wall at y 820)*

| who | where |
|---|---|
| patrol ship *(Red)* | (1525, 813), along the wall, bow east, no orders |
| ZU-23 and heavy machine gun, crews | (1470, 828) and (1580, 828): beyond the ship's ends, she is 60 m long and 16 m high |
| radar truck, four riflemen | the apron |
| carrier *(Blue)* | (1480, 150) → (1480, 370) |
| missile boat *(Blue)* | (1600, 100) → (1580, 415) |
| ram boat *(Blue)* | (1540, 60) → (1535, 807) |
| cameras | behind the carrier · on the quay · beside the ram boat's way in · high over all |

## 6. What is checked, and what is not

| scenario | machine rows |
|---|---|
| `usv-boats-sail` | F each of the three arrives · R none aground |
| `usv-harbour-attack` | F the carrier has stopped before the release · F six drones exist · R none appears under water · F the four launches and the charge's order are GIVEN · F the carrier and the missile boat leave, if afloat · ⛔ **no row on any hit, any target or the ship's fate** |

⚠ This departs from R-4277 (a feature is proven by its scenario) on purpose and only here: the user has put the attacks' results outside the work.

## 7. Decisions taken and dropped

| | |
|---|---|
| **taken** | three boats, each with one job · an existing missile, no new one · a scripted plan, no raid brain · early morning · the ram boat as finale |
| **dropped** `2026-12-25` | the correction of how FPVs rank targets, and every scenario that judged a dive or a hit |
| **why a small missile does not sink her, a burst at the water line may** | [ship defence §6](DESIGN_Harbour_Raid_And_Ship_Defence.md) |

## 8. INVENTORY *(`2026-12-24`)*

`search_graph`, label Class, over an index of the C# files made before the last coordinator merge; coverage cannot be checked from the command line:

| `name_pattern` | total | says |
|---|---|---|
| `.*(Usv\|Unmanned\|Uncrewed\|DroneHq\|DroneLauncher\|DroneLaunch\|LaunchPlatform).*` | 8 | ✅ one launch path · ⛔ no unmanned boat |
| `.*(RamTarget\|FireAtTarget\|DetonateCharge\|ExplosiveCharge\|DroneTargets).*` | 20 | ✅ the fire order, the charge and its order |
| `.*(Moor\|Berth\|Quay\|Dock).*` | 6 | ⛔ no berth in the code: the ship stands at the wall |

| the plan rests on | how it IS | how it was MEANT |
|---|---|---|
| a crewless boat sails | ✅ no crew, driver or seat test in `NavalMotion.cs`; ⚠ not yet run | ✅ Combat_Ugv: a crewless vehicle has a brain and no seats |
| a boat may release drones | ⛔ `DroneLaunchSwarm` is offered to land, air and buildings; the start point is at the water line | ✅ Drone_War DW-31: "any platform launches … later a ship" |
| a boat may set off its charge | ⛔ `DetonateCharge` is offered to people; ⚠ whether it works from a boat's hold is the first thing CE-19029 measures | ✅ the charge "rides its cargo station, as a car bomb's" (CE-13067) |
| timers can run the show | ✅ `MissionPlan` tasks with `TimerElapsed` in existing scenarios | ✅ mission plans |
