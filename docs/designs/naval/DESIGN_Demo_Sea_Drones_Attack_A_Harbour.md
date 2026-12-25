<!--STATUS
state: LIVE
updated: 2026-12-25
build-state: DESIGN (scope and finale set by the user 2026-12-25, §1; the lane split awaits a yes; nothing built)
current-answer: §1 the scope · §3 what is missing, by lane · §3a how the FPVs come out of the boat · §4 the pictures · §5 the scene · §6 what is checked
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
| **FPVs** | the boat stops, they are released, their existing behaviour is started with an area | how they fly, find, choose or strike anything: not read, not changed, not tuned, not tested, not judged. ✅ Inside: creating them, the hatch, coming out one by one, gathering above the boat |
| **missiles** | the boat's existing fire order is given, four rounds | how they fly and what they do to the ship: the same |
| **ram boat** | the plan drives it to a fixed point at the moored ship's side; there its charge is set off | no pursuit, no aiming: the ship does not move |
| **the result** | whatever the engine makes of it, watched by a person | no row, probe or test asks whether an attack succeeded |

⚠ **Said openly, so nobody is surprised:** the FPVs may pick the ship instead of the guns, the missiles may miss, and the ship may stay afloat. If the show then looks wrong, a PERSON decides what to do.

## 2. What is seen *(about three minutes)*

| time | |
|---|---|
| 0:00 | Morning. A patrol ship lies at the quay, two guns and a radar truck beside her. Three small boats with nobody aboard come in |
| 0:20 | The first, a Magura V7, stops 450 m out. Its hatch opens; six FPVs come out one after another, gather above it and are told to start; the hatch shuts |
| 1:15 | The second runs in to 400 m and fires four missiles |
| 2:00 | The third runs in at full speed and bursts at the ship's side |
| 2:15 | The first two turn away |

## 3. What is missing — two lanes

**Already there** *(⭐ since `2026-12-24`, CE-13187)*: three crewless boats, Magura V5 (144), Magura V3 (145), Sea Baby (146), each with a charge in its hold and a look in Unreal · launching FPVs from a stock · the fire order and a missile · an explosive charge as cargo · plans with timers · the `coast` map with its quay · guns, crews, ship · the speedboat in Unreal.

| task | lane | item | done when |
|---|---|---|---|
| **CE-19026** | **acro** | the merged code compiled; naval, type-catalogue and scenario-loading tests run | green, or each red known from before |
| **CE-19027** | **acro** | two types on the Magura V7's hull (7.2 m, 3 400 kg: [Euromaidan Press](https://euromaidanpress.com/2025/05/15/ukraine-unveils-new-magura-v7-naval-drone-used-to-shoot-down-two-russian-su-30-jets/)): a **drone carrier** with a hatch and six FPVs, a **missile boat** with four rounds. The ram boat is the existing Sea Baby | in the picker, and they sail. ⚠ type numbers: the first free ones at build (158–160 are taken on other lanes) |
| **CE-19028** | **acro** | ⭐ the release, §3a: hatch open, one FPV every 2 s, gather, hatch shut, start | `usv-hatch-release` |
| **CE-19029** | **acro** | orders offered to boats: move, fire at a target, set off the charge (today a MAN's order) | each order is accepted by a boat |
| **CE-19030** | **acro** | the scene and its plan `usv-harbour-attack`; four cameras | it plays from Play, in the editor and on a cluster |
| **CE-19031** | **unreal-ig** | the Magura V7 model, hatch as a moving part, following HROT's opening state (as a ramp or a cabin door does); a version with missile rails | the hatch moves with HROT's `VehicleOpenings` |
| **CE-19032** | **unreal-ig** | numbers to acro: the hatch's place, size and way of opening, the water line. ⛔ No FPVs drawn on deck: they are inside, and exist only once released | a note with the numbers |
| **CE-19033** | **unreal-ig** | the burst at the water line: a column of water, spray, smoke | seen on the charge's burst beside a hull |
| **CE-19034** | **unreal-ig** | a damaged ship at her berth: smoke; settling and listing as HROT states it | follows the ship's own state, nothing invented |
| **CE-19035** | **unreal-ig** | the show run on Windows and filmed | a person has seen it |

**The lanes do not wait for each other:** until the V7 model and its numbers come, acro uses the Magura V5's look and an assumed hatch amidships, 0.6 × 0.6 m. Only CE-19035 needs everything.

### 3a. How the FPVs come out *(🔒 user, `2026-12-25`: hidden inside, a hatch that opens first, "certain that not all at once take off", "created on the fly … similarly to the drone post")*

**Prior art, measured:**

| question | the drone post, the truck, the helicopter | for the boat |
|---|---|---|
| are the drones carried as entities? | ✅ **no.** The post holds a COUNT (`DroneStock`). On an order it asks for one group and N drones; the count falls at once (`DroneStrikeGroups.Request`, DW-28) | ✅ the same |
| do they leave one by one? | ⛔ **no.** All N appear in the same moment, side by side, 1.5 m apart, beside the post (a helicopter: 5 m under it) | ⛔ not good enough: new |
| when do they start? | the group gets its behaviour once ALL its drones exist; after 20 s without, the missing ones return to the count | ✅ kept: this is what lets them gather first. ⚠ the 20 s must count from the LAST drone asked for |
| does the swarm's behaviour include coming out? | ⛔ no: it begins with drones already in the air | new, and it ends before the swarm's begins |
| does anything open a door first? | ✅ the paratroop drop: the ramp is asked open, then men leave one after another, 1 s apart (`AirDropBehavior`) | ✅ the pattern to copy |
| can a crewless boat open its own hatch? | ⛔ an opening is asked for by a MAN aboard or beside it (`VehicleOpeningsSystem`) | a vehicle without seats for people may ask for itself |

**The release:**

| step | first value *(⚠ design values)* |
|---|---|
| nearly stopped, then the hatch is asked open | under 1 m/s; 3 s to open |
| fully open ⇒ the first drone is created IN the hatch, rising, at the boat's speed; the count falls by one | climbs 3 m/s |
| the next when the last is clear | every 2 s and at least 3 m above |
| each goes to its own place on a ring above the boat and hovers | 15 m up, 6 m radius |
| the last is out ⇒ the hatch shuts, the group gets its behaviour: ⛔ **this work ends here** | about 16 s in all |
| the boat is sunk or moves off halfway ⇒ what is out starts, the rest is lost with it | |

⭐ Two at a time or a different pause is one number on the type. No published description of the V7's real hatch or pace was found: one source speaks of [compartments along the hull](https://en.clickpetroleoegas.com.br/ukraine-converts-magura-v7-robotic-boats-into-drone-carriers-now-launching-fpvs-and-thermobaric-rockets-from-the-black-sea-unmanned-davila/). The post, the truck and the helicopter stay as they are; they may take the same release later.

```mermaid
stateDiagram-v2
  [*] --> Stopping
  Stopping --> Opening : nearly stopped
  Opening --> Releasing : hatch fully open
  Releasing --> Releasing : every 2 s, the last one clear
  Releasing --> Gathering : count empty or enough
  Gathering --> HandedOver : all above the boat
  HandedOver --> [*] : hatch shuts, the engine's own behaviour starts
  Releasing --> HandedOver : boat lost - those out start
```
*What it shows: the release is a stage of the BOAT, not of the swarm.*

## 4. The pictures

```mermaid
graph LR
  subgraph acro
    A26["19026 compile, test"] --> A27["19027 two V7 types"]
    A27 --> A28["19028 hatch and release"]
    A27 --> A29["19029 orders for boats"]
    A28 --> A30["19030 scene and plan"]
    A29 --> A30
  end
  subgraph unreal-ig
    U32["19032 hatch numbers"] --> U31["19031 V7 model, hatch moves"]
    U33["19033 water burst"]
    U34["19034 damaged ship"]
    U35["19035 filmed run"]
  end
  A30 --> U35
  U31 --> U35
  U33 --> U35
  U34 --> U35
```
*What it shows: one meeting point, at the very end.*

```mermaid
graph TD
  PLAN["the scenario's plan<br/>timers only"] -->|move| NAV["NavalMotionSystem - existing"]
  PLAN -->|start| L["DroneLaunchSwarm - existing, + boats"] --> R["HatchRelease - NEW, on the boat"]
  R -->|asks| V["VehicleOpeningsSystem - existing, + a boat for itself"]
  R -->|one drone at a time| G["DroneStrikeGroups - existing"]
  G -->|handed over| E1["the FPVs' own behaviour<br/>untouched"]:::out
  PLAN -->|fire| F["FireAtTarget - existing, + boats"] -->|handed over| E2["the missile's own flight<br/>untouched"]:::out
  PLAN -->|set off| D["DetonateCharge - existing, + boats"] --> E3["blast, damage, flooding<br/>untouched"]:::out
  classDef out fill:#eee,stroke:#888
```
*What it shows: where this work ends. The grey boxes are the engine's and stay closed; one small new stage on the boat, the rest exists.*

```mermaid
classDiagram
  class Usv_SeaBaby { <<existing type 146>> charge in the hold }
  class Usv_MaguraV7_Carrier { <<NEW type>> hatch ; stock of six }
  class Usv_MaguraV7_Missile { <<NEW type>> four rounds }
  class DroneHqDto { <<existing, grows>> Release hatch id, pause, gather height ; zero = all at once as today }
  class DroneStock { <<existing>> a count, no entities }
  class HatchReleaseState { <<NEW component, unmanaged>> Stage ; Left ; NextAt ; GroupNumber }
  class VehicleOpeningsDto { <<existing>> one Hatch }
  class VehicleOpenings { <<existing, replicated>> }
  class PendingStrikeGroup { <<existing, grows>> last asked at }
  class WeaponMount { <<existing>> }
  Usv_MaguraV7_Carrier *-- DroneHqDto
  Usv_MaguraV7_Carrier *-- DroneStock
  Usv_MaguraV7_Carrier *-- VehicleOpeningsDto
  Usv_MaguraV7_Missile *-- WeaponMount
  HatchReleaseState ..> VehicleOpenings : waits for open
  HatchReleaseState ..> DroneStock : takes one
  HatchReleaseState --> PendingStrikeGroup : names each drone
```
*What it shows: one new component. The hatch already reaches every node, Unreal included.*

```mermaid
sequenceDiagram
  participant P as plan
  participant C as V7 carrier
  participant M as V7 missile boat
  participant R as Sea Baby
  P->>C: sail to 450 m, stop
  P->>C: launch - an area
  C->>C: hatch opens - six out, one by one - gather - hatch shuts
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
| `usv-hatch-release` | R no drone exists before the hatch is fully open · R never two created within 1.5 s · R none under water, none inside another · F six hover above the boat · F the count is 0 and the hatch shuts · ⛔ the run ends there |
| `usv-harbour-attack` | F the carrier has stopped before the release · F six drones exist · F the four launches and the charge's order are GIVEN · F the carrier and the missile boat leave, if afloat · ⛔ **no row on any hit, any target or the ship's fate** |

⚠ This departs from R-4277 (a feature is proven by its scenario) on purpose and only here: the user has put the attacks' results outside the work.

## 7. Decisions taken and dropped

| | |
|---|---|
| **taken** | three boats, each with one job, two of them new · drones from inside through a hatch, one by one · an existing missile, no new one · a scripted plan, no raid brain · early morning · the ram boat as finale |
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
| a boat may release drones | ⛔ `DroneLaunchSwarm` is offered to land, air and buildings; all drones at once (`DroneStrikeGroups.Launch`) | ✅ Drone_War DW-31: "any platform launches … later a ship" |
| a boat may set off its charge | ⛔ `DetonateCharge` is offered to people; ⚠ whether it works from a boat's hold is the first thing CE-19029 measures | ✅ the charge "rides its cargo station, as a car bomb's" (CE-13067) |
| timers can run the show | ✅ `MissionPlan` tasks with `TimerElapsed` in existing scenarios | ✅ mission plans |
