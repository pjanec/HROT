<!--STATUS
state: LIVE
updated: 2026-12-24
build-state: DESIGN (decisions USV-1…USV-8 await the user; nothing built)
current-answer: §1 what is seen · §3 the decisions · §4 the pictures · §5 the scene · §7 the scenarios · §8 the build order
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

🔒 **User, `2026-12-24`:** *"i want to demonstrate the USV firing missiles and releasing FPV drones, best against some land target like a harbor with a ship parked there"* · *"let's' pls focus on the demo 1 only, please write a design for it"*.

## 1. What is seen *(about three minutes)*

| time | |
|---|---|
| 0:00 | Morning. A patrol ship lies at the quay. Two guns and a radar truck guard it. Two small boats with nobody aboard come in from the sea |
| 0:20 | The first boat stops 450 m out. Six FPVs lift off its deck one after another |
| 0:45 | The FPVs circle the quay, then dive: the radar truck, one gun, the other gun. The guns fire back at drones and boats |
| 1:15 | The second boat runs in to 400 m and fires four missiles at the ship, a few seconds apart. Each hits |
| 2:00 | Smoke over the quay, the ship damaged at her berth. Both boats turn and leave |

## 2. INVENTORY *(`2026-12-24`)*

`search_graph`, label Class, over an index of the C# files made before the last coordinator merge; coverage cannot be checked from the command line, grep agrees:

| `name_pattern` | total | says |
|---|---|---|
| `.*(Usv\|Unmanned\|Uncrewed\|DroneHq\|DroneLauncher\|DroneLaunch\|LaunchPlatform).*` | 8 | ✅ one launch path: `DroneHqDto`, `DroneLaunchSwarmBehavior`; ⛔ no unmanned boat |
| `.*(RamTarget\|FireAtTarget\|DetonateCharge\|ExplosiveCharge\|DroneTargets).*` | 20 | ✅ `FireAtTarget`, `DroneTargets`; ✅ ram + charge for land vehicles |
| `.*(Moor\|Berth\|Quay\|Dock).*` | 6 | ⛔ no berth in the code (all editor windows): the ship simply stands at the wall |

| need | what exists *(measured)* | gap |
|---|---|---|
| a boat with nobody aboard | ✅ the naval mover asks for no crew; every boat has its own brain | two types |
| release FPVs | ✅ `Defend` order ⇒ `DroneLaunchSwarm` ⇒ `DroneStrikeGroups.Request` | ⛔ allowed for land, air and buildings, not boats; the launch point is at the water line |
| FPVs that find targets themselves | ✅ `SwarmDefendArea`: circle, pick what a camera sees in the area, strike until destroyed | ⚠ below |
| ⚠ **the FPVs may waste themselves on the ship** | `DroneTargets.IsDroneCell` = "its type has `DroneHqDto`", weight ×3. The patrol ship has it, for its four BOATS | the rule must ask for drones in the stock |
| fire a missile | ✅ `FireAtTarget`; ✅ a fire-and-forget missile (`Spike`: 140 m/s, 100 m … 3.5 km, damage 1500) | the behaviour is not offered to boats; no boat has a launcher |
| the harbour | ✅ `coast`: a straight wall 150 m long (x 1450–1600, y 820), an apron 2 m up, 4.5 m of water; the ship draws 3 m | the scene |
| ⚠ **what a missile does to the ship** | a hit above the water line counts a TENTH (`Flooding.Share`): 150 of 6 000 health | she survives four hits with 90 % (USV-5) |
| defenders | ✅ HMG, ZU-23 with crews, the radar truck | — |

## 3. Decisions — ✋ for the user, each with my lean

| # | question | ⭐ lean | rejected |
|---|---|---|---|
| **USV-1** | the boats | ⭐ two types on the speedboat's hull, no seats, own brain: **carrier** (six FPVs) and **missile boat** (four missiles on a fixed rail) | one boat with both: one hit ends the demo, and the two weapons are harder to tell apart |
| **USV-2** | how FPVs leave a boat | ⭐ from 1 m above its deck, in the air at once, only while slower than 5 m/s, half a second apart | placing them beside it, as at a truck: that is in the water |
| **USV-3** | which missile | ⭐ the existing one; no new round | a new anti-ship missile: demo 2's work |
| **USV-4** | who commands the boats | ⭐ the scenario's plan: move, launch, wait, move, fire, leave. The missile boat goes when both guns are silent, or after 75 s | a raid brain: the full design's `SeaDroneRaid`, later |
| **USV-5** | does the ship sink? | ⭐ **no.** She is hit four times, smokes and is damaged. Four small missiles do not sink a 60 m ship, and the flooding rule serves other scenarios too | raising the share for missiles: changes every boat fight already accepted |
| **USV-6** | a sinking as the finale? | ⭐ optional, last slice: a third boat packed with explosive rams her at the water line. It exists for cars and needs the boat's side | leaving it out: also fine, the demo stands without it |
| **USV-7** | when | ⭐ early morning, so everything is seen. A night version is the same scene with another clock | night only: sight falls to a quarter, viewers see little |
| **USV-8** | which targets do the FPVs get | ⭐ a circle round the apron only, and the "drone cell" rule corrected | telling each FPV its target: loses the point, that they choose |

**What would flip a lean:** USV-1, if you want one boat type that does everything · USV-5, if the ship must be seen sinking: then USV-6 becomes part of the demo.

### 3a. Claim table

| the lean rests on | how it IS | how it was MEANT |
|---|---|---|
| a crewless boat moves | ✅ no crew, driver or seat test in `NavalMotion.cs` | ✅ Combat_Ugv: a crewless vehicle has a brain and no seats. ⚠ not yet run with a boat: the first proof |
| a drone starts in the air | ✅ `Flight.cs:112` gives every new flyer `Airborne = 1`; a flying platform's drones get its speed (`DroneStrikeGroups`) | ✅ DW-31: "any platform launches … later a ship" |
| FPVs fly over water | ⚠ their ground is the sea BED (`AirMotionSystem.cs:307`), 4–12 m lower | ⛔ searched, no record. The circle over the quay has an absolute height, so it is right; one shot down sinks to the bed, which looks right |
| the swarm needs no radio | ✅ `DroneControlDto` Autonomous, `OnLinkLost = Continue` on the launcher type | ✅ DW-25 |
| the boat's own mount fires | ✅ `FireAtTarget` writes the shooter's own weapon channel, as an IFV's TOW | ✅ Weapon systems: a built-in mount is its host's |
| the boat sees the ship | ⚠ `FireAtTarget` stops when the target is not in its memory; a boat's eye is 1.4 m up, range 1 500 m by day | ✅ no fire at what is not seen |

## 4. The pictures

```mermaid
graph TD
  PLAN["the scenario's plan"] -->|"Defend: the apron"| LAUNCH
  PLAN -->|"FireAtTarget: the ship"| FIRE
  PLAN -->|move| NAV
  subgraph Brain node
    LAUNCH["DroneLaunchSwarm<br/>existing, + boats"]
    REQ["DroneStrikeGroups<br/>existing, + from a deck"]
    SWARM["SwarmDefendArea<br/>existing"]
    PICK["DroneTargets<br/>existing, rule corrected"]
    FIRE["FireAtTarget<br/>existing, + boats"]
  end
  subgraph Motion node
    NAV["NavalMotionSystem - existing"]
    AIR["AirMotionSystem, DroneImpactSystem - existing"]
    GR["GuidedRoundSystem - existing"]
  end
  LAUNCH --> REQ -->|creates six FPVs| SWARM --> AIR
  PICK --> SWARM
  FIRE --> GR -->|hits| SHIP["the ship"]
  AIR -->|dives| GUNS["guns, radar truck"]
```
*What it shows: no new system runs each frame. Three existing pieces learn about boats, one rule is corrected.*

```mermaid
classDiagram
  class Boat_Speed { <<existing type>> hull, sound }
  class Usv_DroneCarrier { <<NEW type>> no seats ; six FPVs ; launches a swarm }
  class Usv_Missile { <<NEW type>> no seats ; four missiles }
  class DroneHqDto { <<existing, grows>> LaunchForwardM ; LaunchAboveM ; MaxLaunchMps }
  class DroneStockDto { <<existing>> }
  class DroneControlDto { <<existing>> Autonomous }
  class DroneTargets { <<existing, corrected>> IsDroneCell }
  class WeaponMount { <<existing>> the missile rail }
  class SpikeMissile { <<existing munition>> }
  Boat_Speed <|-- Usv_DroneCarrier : same hull numbers
  Boat_Speed <|-- Usv_Missile : same hull numbers
  Usv_DroneCarrier *-- DroneHqDto
  Usv_DroneCarrier *-- DroneStockDto
  Usv_DroneCarrier *-- DroneControlDto
  Usv_Missile *-- WeaponMount
  WeaponMount --> SpikeMissile
  DroneTargets ..> DroneStockDto : a cell only with drones in it
```
*What it shows: two new types and two new numbers; no new component, nothing new on the network.*

```mermaid
sequenceDiagram
  participant P as plan
  participant C as carrier boat
  participant D as six FPVs
  participant G as guns and radar
  participant M as missile boat
  participant S as ship
  P->>C: go to 450 m, stop
  P->>C: Defend the apron
  C->>D: up from the deck, one after another
  D->>D: circle, look
  G->>D: fire
  D->>G: dive - radar, gun, gun
  P->>M: guns silent, or 75 s - go to 400 m
  M->>S: four missiles
  P->>C: leave
  P->>M: leave
```

## 5. The scene *(`coast`; the sea is south of the wall)*

| who | where |
|---|---|
| patrol ship *(Red)* | (1525, 813), along the wall, bow east, no orders |
| ZU-23 with crew | (1470, 828): west of the ship's bow line |
| heavy machine gun with crew | (1580, 828): east of it. ⚠ The ship is 60 m long and 16 m high: a gun behind her sees no sea, so both stand at the quay's ends |
| radar truck | (1525, 850), a target, not a working radar here |
| four riflemen | on the apron |
| carrier boat *(Blue)* | from (1480, 150) to (1480, 370) |
| missile boat *(Blue)* | from (1600, 100), waits, then to (1580, 415): it must see past the bow to the ship's side |
| the FPVs' circle | centre (1525, 840), 90 m. ⚠ The ship's centre lies inside it, so the corrected rule is needed, not only the circle |
| cameras | one behind the carrier at launch, one on the quay, one behind a missile, one high over all |

**Balance, so that the show does not depend on luck:** the boats wait beyond the machine gun's good range until the FPVs are down; the ZU-23 is the FPVs' first worry and may stop some of the six; two would still do. If the missile boat is sunk on its way in, that is the defenders' success and the run says so.

**Why four missiles do not sink her:** the round is an ANTI-TANK missile (the whole Spike-LR weighs [about 13 kg](https://en.wikipedia.org/wiki/Spike_(missile))), a small hole in a 60 m hull. A real anti-ship missile weighs hundreds of kg, bursts inside and burns; how that is modelled: [ship defence §6](DESIGN_Harbour_Raid_And_Ship_Defence.md).

## 6. For other lanes
- **Unreal:** boats without crew, FPVs rising from a deck, four launches from a boat, a damaged ship at a quay. Until there is a model, the speedboat stands in. ⏭ a note goes out with slice 2.
- **Drone lane:** the corrected `IsDroneCell` and the two launch numbers are in its files: said in the commit and by note.

## 7. Scenarios *(R-4277: written first; R = realism, strict · F = feature · O = outcome, never blocks)*

| scenario | shows | machine rows |
|---|---|---|
| `usv-usv-moves` | a boat with nobody aboard goes, turns, stops | F arrives · R never aground |
| `usv-fpv-from-boat` | the launch alone, no defenders | F six FPVs exist · R each is above the water from its first moment · R the boat is slower than 5 m/s at every launch · F they reach the quay |
| `usv-missiles-at-ship` | the missile boat alone | F four shots · F at least three hit the ship · R none fired unseen |
| `usv-fpv-not-the-ship` | an FPV with a gun and the ship both in view | R never dives on the ship while a gun or the truck stands |
| ⭐ `usv-harbour-attack` | the whole demo | F launch before the first dive, dive before the first missile · F the radar truck is hit · F the ship is hit · R the missile boat does not go in before the guns are silent or 75 s · F both living boats leave · O both guns silent · O no boat lost |
| `usv-harbour-sunk` *(USV-6)* | with the third boat | F it bursts against the ship · F she settles |

## 8. Build order

| slice | task | delivers | judged by |
|---|---|---|---|
| **0** | CE-19026 | the merged code compiled and the naval and drone tests run; the scenarios with their rows, red for the right reason | they load |
| **1** | CE-19027 | the carrier boat, launch from a deck, the corrected rule | `usv-usv-moves`, `usv-fpv-from-boat`, `usv-fpv-not-the-ship` |
| **2** | CE-19028 | the missile boat; the whole demo with its cameras; notes to unreal-ig and drone | `usv-missiles-at-ship`, `usv-harbour-attack` |
| **3** | CE-19029 | *optional* the ram boat (USV-6) | `usv-harbour-sunk` |

Each slice in the editor, on a cluster, and at 1, 4 and 8 threads. ⭐ Nothing here is thrown away: the two types, the launch and the rule are parts of [the full raid](DESIGN_Harbour_Raid_And_Ship_Defence.md) (its CE-19008 and CE-19019).
