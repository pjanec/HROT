<!--STATUS
state: LIVE
updated: 2026-12-25
build-state: BUILDING (approved by the user 2026-12-25, surface missiles on the V7 included; three lanes: acro, drone, unreal-ig)
current-answer: §1 the scope · §3 what is missing, by lane · §3a how the FPVs come out of the boat · §3b who commands whom, and when · §4 the pictures · §5 the scene · §6 what is checked
stale-below: nothing
known-rot: none
known-conflict: none — this is a CUT of DESIGN_Harbour_Raid_And_Ship_Defence (its HR-1 and HR-3 without the net, the raid brain, the guard); what is built here stays there
related-designs:
  - DESIGN_Gangway.md — OWNS the narrow ramp at a ship's side: men from a quay onto a deck, to a place, a seat or a gun aboard (DESIGN, 2026-12-25)
  - DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS the full raid (net, roles, guard) and ship defence; this is its first, smaller demonstration
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — OWNS launch platforms and the autonomous swarm (DW-25, DW-30, DW-31), reused whole
  - ../vehicle-tactics/DESIGN_Missiles_And_Ammo.md — OWNS the guided round the boat fires
  - ../../blueprints/batches/NOTE_Acro_To_UnrealIg_Magura_Types.md — the types' numbers and DIS, sent to unreal-ig
  - ../../blueprints/batches/NOTE_UnrealIg_To_Backend_Magura_V7_And_Fpv_Bay.md — OWNS the numbers of both Maguras: hatch, rails, water lines
  - DESIGN_Water_And_Boats.md — OWNS boat motion, the `coast` map with its quay (W1), and flooding (what a hit does to a ship)
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS mission plans, "when another unit's task is finished", "give up after"
  - ../../presentation/tutorials/TUTORIAL_T55_The_Harbour_Attack.md — OWNS the takes: this show built by a person in the editor
  - ../modern-front/DESIGN_Combat_Ugv.md — OWNS the crewless vehicle on land; these boats follow it
-->
# DESIGN — DEMO: SEA DRONES ATTACK A HARBOUR

🔒 **User, `2026-12-24`:** *"i want to demonstrate the USV firing missiles and releasing FPV drones, best against some land target like a harbor with a ship parked there"*. 🔒 **`2026-12-25`:** *"plan the demo with the RAM boat finale … the demo should end with just telling the drones to start the attack,
but not trying to do any check if that was successful. It should be left to the HROT engine without any investigation by the ai model. Same applies to the missile attack. The missile shall be fired, and that's it."* · *"break this down into a set of trackable items that we might give to … just 2 lanes"*.

## 1. The scope

| part | the demo gives | ⛔ outside this work, both lanes |
|---|---|---|
| **FPVs** | the boat stops, they are released, their existing behaviour is started with an area | how they fly, find, choose or strike anything: not read, not changed, not tuned, not tested, not judged. ✅ Inside: creating them, the hatch, coming out one by one, climbing clear of the boat |
| **missiles** | the boat's existing fire order is given, two rounds | how they fly and what they do to the ship: the same |
| **ram boat** | the plan drives it to a fixed point at the moored ship's side; there its charge is set off | no pursuit, no aiming: the ship does not move |
| **the result** | whatever the engine makes of it, watched by a person | no row, probe or test asks whether an attack succeeded |

⚠ **Said openly, so nobody is surprised:** the FPVs may pick the ship instead of the guns, the missiles may miss, and the ship may stay afloat. If the show then looks wrong, a PERSON decides what to do.

## 2. What is seen *(about three minutes)*

| time | |
|---|---|
| 0:00 | Morning. A support ship (the Damen LSV) lies at the quay, her gangway down. One gun on her deck and two on the quay stand unmanned; a radar truck and four sentries. Three small boats with nobody aboard come in |
| 0:20 | The first, a Magura V5, stops 450 m out. The two leaves of its foredeck hatch lift; four FPVs come out one after another; each pair flies off to its own area as soon as both are clear; the hatch shuts |
| 0:53 | The second, a blue-grey Magura V7, 400 m out, fires its two missiles. The first turns away |
| 0:58 | **The alarm.** Three gunners at the back of the apron run: two to the quay's guns, one up the gangway to the deck gun, ducking when a drone comes over |
| 1:44 | The third runs in at full speed and bursts at the ship's side |
| 1:50 | The missile boat turns away |
| 1:53 | The deck gun is ready and opens fire at it |

## 3. What is missing — by lane

**Already there** *(⭐ since `2026-12-24`, CE-13187)*: three crewless boats, Magura V5 (144), Magura V3 (145), Sea Baby (146), each with a charge in its hold and a look in Unreal · launching FPVs from a stock · the fire order and a missile · an explosive charge as cargo · plans with timers · the `coast` map with its quay · guns, crews, ship · the speedboat in Unreal.

| task | lane | item | done when |
|---|---|---|---|
| **CE-19026** | **acro** | the merged code compiled; naval, type-catalogue and scenario-loading tests run | green, or each red known from before |
| **CE-19027** | **acro** | two new types *(numbers from [unreal-ig's note](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Magura_V7_And_Fpv_Bay.md), `2026-12-25`)*: **Magura V5 drone carrier** (the V5's hull, the bay hatch, four FPVs) · **Magura V7** (7.20 × 2.10 m, 3 400 kg, draught 0.48, two missiles on the raised rails). The ram boat is the existing **Magura V5** (144), charge inside | ✅ **built** `2026-12-25`: types **161** and **162**, in the picker; `usv-boats-sail` passes |
| **CE-19028** | **drone** *(user, `2026-12-25`; [handoff](../../blueprints/batches/HANDOFF_Acro_To_Drone_Hatch_Release.md))* | ⭐ the release, §3a: hatch open, one FPV every 2 s, both clear ⇒ they get their area and fly off, hatch shut; two per launch; the order is "done" only then | `usv-hatch-release` |
| **CE-19029** | **acro** | orders offered to boats: move, fire at a target, set off the charge (today a MAN's order) | each order is accepted by a boat |
| **CE-19030** | **acro** | the scene, the three plans of §3b `usv-harbour-attack`; four cameras | `usv-plans-wait`; it plays from Play, in the editor and on a cluster |
| **CE-19031** | **unreal-ig** | ✅ **done** (its U-53): the V5 with a two-leaf bay hatch turned by HROT's ONE opening; the V7 with two missiles on its rails | ⏳ needs only the DIS numbers from CE-19027 |
| **CE-19032** | **unreal-ig** | ✅ **done**: hatch at (+1.25, 0, +0.42), clear 0.80 × 0.64 m; rails at (−0.80, ±0.36, +1.06), 8° up; water lines 0.28 and 0.48 | its note |
| **CE-19033** | **unreal-ig** | the burst at the water line: a column of water, spray, smoke | seen on the charge's burst beside a hull |
| **CE-19034** | **unreal-ig** | a damaged ship at her berth: smoke; settling and listing as HROT states it | follows the ship's own state, nothing invented |
| **CE-19035** | **unreal-ig** | the show run on Windows and filmed | a person has seen it |

**Nothing blocks acro now.** ⚠ Two things the note says, kept in sight: no source describes how a real V5 releases drones, the hatch is an invention; and a fired missile stays drawn on its rail, since HROT sends no count of rounds left. ⏸ Nothing is sent to unreal-ig until the user says so.

⚠ **The V7's real missiles are anti-AIRCRAFT ones** (AIM-9 / R-73). HROT's refuse a ship as a target, rightly. ⭐ Lean: in the demo the V7 carries two of the existing surface missiles on the same rails, said openly in the scenario's text. ⭐ As built (CE-19027): the Javelin's round (6014), fire-and-forget, so the boat may turn away at once; range 2 500 m, ±30° off the bow, two and no reload. The true V7, shooting at a helicopter, is a scenario of its own later: the same hull with the existing heat-seeking round.

### 3a. How the FPVs come out *(🔒 user, `2026-12-25`: hidden inside, a hatch that opens first, "certain that not all at once take off", "created on the fly … similarly to the drone post")*

**Prior art, measured:**

| question | the drone post, the truck, the helicopter | for the boat |
|---|---|---|
| are the drones carried as entities? | ✅ **no.** The post holds a COUNT (`DroneStock`). On an order it asks for one group and N drones; the count falls at once (`DroneStrikeGroups.Request`, DW-28) | ✅ the same |
| do they leave one by one? | ⛔ **no.** All N appear in the same moment, side by side, 1.5 m apart, beside the post (a helicopter: 5 m under it) | ⛔ not good enough: new |
| when do they start? | the group gets its behaviour once ALL its drones exist; after 20 s without, the missing ones return to the count | ✅ kept: the pair starts together, the moment its last drone is clear. ⚠ the 20 s must count from the LAST drone asked for |
| does the swarm's behaviour include coming out? | ⛔ no: it begins with drones already in the air | new, and it ends before the swarm's begins |
| does anything open a door first? | ✅ the paratroop drop: the ramp is asked open, then men leave one after another, 1 s apart (`AirDropBehavior`) | ✅ the pattern to copy |
| can a crewless boat open its own hatch? | ⛔ an opening is asked for by a MAN aboard or beside it (`VehicleOpeningsSystem`) | a vehicle without seats for people may ask for itself |

**The release:**

| step | first value *(⚠ design values)* |
|---|---|
| nearly stopped, then the hatch is asked open | under 1 m/s; 3 s to open |
| fully open ⇒ the first drone is created IN the hatch (+1.25, 0, +0.42), rising, at the boat's speed; the count falls by one | climbs 3 m/s |
| the next when the last is clear | every 2 s and at least 3 m above |
| a drone that is out keeps climbing until its pair is complete; ⛔ no gathering, no hovering *(user, `2026-12-25`: "once they fly out they get their assignment and they can fly away")* | a few seconds |
| the last of the launch is 3 m clear ⇒ the group gets its behaviour and flies off, the hatch shuts: ⛔ **this work ends here** | about 6 s for a pair, plus the hatch |
| the boat is sunk or moves off halfway ⇒ what is out starts, the rest is lost with it | |

⭐ Two at a time or a different pause is one number on the type. Four FPVs is unreal-ig's lean for the size of the bay (0.80 × 0.64 × 0.40 m, 7-inch drones). The post, the truck and the helicopter stay as they are; they may take the same release later.

```mermaid
stateDiagram-v2
  [*] --> Stopping
  Stopping --> Opening : nearly stopped
  Opening --> Releasing : hatch fully open
  Releasing --> Releasing : every 2 s, the last one clear
  Releasing --> HandedOver : the launch's last one is clear
  HandedOver --> [*] : hatch shuts, the engine's own behaviour starts
  Releasing --> HandedOver : boat lost - those out start
```
*What it shows: the release is a stage of the BOAT, not of the swarm.*

#### 3a-1. AS BUILT — CE-19028 *(drone lane, `2026-12-25`)*

```mermaid
classDiagram
  class DroneHqDto { <<existing, extended>> ReleaseOpening (-1 = none) · PerLaunch · ReleaseGapSeconds }
  class PendingStrikeGroup { <<existing, extended>> Release : HatchRelease? }
  class HatchRelease { <<NEW record>> Stage (Stopping · Opening · Releasing · AllOut · HandedOver) · Since · Asked · Rising · LastAskedAt }
  class HatchReleases { <<NEW static, behaviors>> Begin · Step · UnderWay }
  class DroneStrikeGroupSystem { <<existing>> Settle: steps a release, then gives the group its play as ever }
  class DroneLaunchSwarmBehavior { <<existing, extended>> out of a hatch: Running until the hand-over }
  class VehicleOpeningsSystem { <<existing, extended>> a vehicle with no seat for a person asks for itself }
  class DroneImpactSystem { <<existing, extended>> a drone does not hit the carrier whose hatch it leaves }
  DroneLaunchSwarmBehavior ..> HatchReleases : Begin, UnderWay
  DroneStrikeGroupSystem --> HatchReleases : Step
  HatchReleases --> PendingStrikeGroup : replaces it whole
  PendingStrikeGroup *-- HatchRelease
  HatchReleases ..> VehicleOpeningsSystem : OpeningRequestEvent
  HatchReleases ..> DroneHqDto
```
*What it shows that the prose hid: a carrier with no hatch never meets a new class; the hand-over is the ONE that already existed.*

| decided | built | why |
|---|---|---|
| the release's state is a new unmanaged component | ⭐ `Release` on the pending group the carrier already remembers (`PendingStrikeGroups`: brain-local, not recorded, replaced a handful of times per launch) | "asked for, not handed over yet" already had one owner; a component would be the second, and take an id |
| the drone rises | born at 3 m/s; once here it is given an ordinary move straight up, which its group's play then replaces | no new flight mode |
| the hatch's place | that opening's hinge point in the boat's frame | the opening already carries it |
| — | a drone is not stopped by its own carrier's hull (`DroneImpactSystem`) | ⛔ it is born INSIDE it: the hull's circle would have burst it at once |
| the boat is lost halfway | those out are the group; the rest stay in the count with the boat | as decided |
| — | an order given while a launch is still coming out waits for it | one hatch |
| the order is done when the pair has its assignment | done once the group RUNS it (at most 2 s after it was sent). 📐 The cluster run was right to be red: done when it was SENT, the order ended a frame (0.1 s) before the group had anything, on both launches | a plan waiting for this order would have moved early |
| — | type 161 carries an EMPTY `CarrierDefDto` | ⛔ with none a vehicle has no passenger list, and the owner of that list is who works its openings: the hatch would never open. Any other seatless type with an opening needs the same |

📐 Measured (`usv-hatch-release`, editor): ordered at 2 s ⇒ first drone 5.25 s, second 7.25 s, their orders 8 s; the second launch the same after 30 s.
Rails: `DroneStrikeGroupsTests.CE19028_*` (2) · `VehicleOpeningsTests.CE19028_*` · `DroneImpactSystemTests.CE19028_*`, twelve mutations red.

⭐ **Beside the C-130's drop** *(🔒 user, `2026-12-25`: "pretty similar to dropping cars … maybe we can use the same control mechanism or something similar")*: the pattern IS the same — open the
way out, let one go, pause, the next, done at the last — and so is the part that opens it (`OpeningRequestEvent` → `VehicleOpeningsSystem`). `AirDropBehavior` itself is not used: it decides each
release by the aircraft's place on its run and lets go of vehicles and men that already stand in the hold; these drones are created as they leave, and each waits for the one before to be clear.

### 3b. Who commands whom, and when *(🔒 user, `2026-12-25`: "how can we coordinate the whole scenario … something needs to take the control of the drone swarm … possibly not all the same [target]")*

**Prior art, measured:**

| need | what exists | example |
|---|---|---|
| one unit does things in order | ✅ its **mission plan**: up to 8 tasks, each with a *then* and a *give up after* (Mission_Plan_Editor §5, D3 / D4) | about 330 plan steps in the scenarios; most go on *when done* |
| one unit waits for ANOTHER | ✅ the condition **"a task finished"** of a named unit and task number (CE-4298, D6) | `tut-30-shaping-the-ground`: a squad holds until the engineer's task 1 is over |
| nobody waits for ever | ✅ *give up after* a time ends the task as failed, and the plan goes on | — |
| who commands the drones | ✅ **a group made at launch.** It is a unit of its own; the launch order gives it its behaviour and its area. The boat stays its base and does not fly them (DW-28) | the drone post and the launcher truck |
| several targets | ✅ **one group per order**: two orders make two groups side by side, each with its own area (DW-28; tested) ⚠ a launcher today sends its WHOLE stock with the first order | planned `front-two-strikes`, no scenario yet |
| a commander who decides by himself | ✅ the kill chain: a squad reports, the HQ waits its delay, then tasks the drone post on the reported point (CE-13023) | `front-seen-then-struck`, `tut-m2-kill-chain` |

⭐ **Lean for the demo: plans that wait for each other, two groups of two.** No commander: the show must run the same every time. The kill chain is the natural next version, when a scout finds the targets.

| unit | task 1 | task 2 | task 3 | task 4 |
|---|---|---|---|---|
| **V5 carrier** | sail to the release point · *when done* | launch two, area WEST · *when done* | launch two, area EAST · *when done* | sail away |
| **V7** | hold · *when the carrier's task 3 is finished*; give up after 90 s | sail to the firing point | fire two at the ship · *when done*; give up after 40 s | sail away |
| **V5, explosive** | hold · *when the missile boat's task 3 is finished*; give up after 150 s | full speed to the ship's side | set off the charge | — |

- **"Launch" is finished when the drones are handed over**, not when they are asked for. Today's launch says "done" at once; the hatch release (§3a) changes that for the boat, and the whole chain hangs on it.
- **Two per launch** is one number on the carrier's type. ⛔ Not a new field on the general Defend order: every other unit would have to ignore it.
- **An area, not a named target:** what is struck inside it is the drones' own choice (§1). The two areas are 60 m apart on the apron, so the groups do not mix. Naming a target is possible with the existing strike order, for a post only today.
- **A sunk boat:** the waiting ones go on after their *give up*, so the show never hangs.
- **A new group cannot have tasks in the scenario file:** it does not exist until launch. What it should do must travel in the launch order, as it does.

#### 3b-1. AS BUILT — CE-19029, CE-19030 *(acro, `2026-12-25`)*

| | built | why |
|---|---|---|
| the boats' orders | `MoveToLocation` is offered to every surface platform, `FireAtTarget` and `DetonateCharge` to the crewless ones (class `Usv`) | 📐 all three already ran on a boat; a charge in a boat's hold is found as a man's vest is. ▶ `usv-orders` |
| "hold until another has finished" | the task `Idle` with a *then* = "that unit's task N finished" and a *give up after* | nothing new in the engine. ▶ `usv-plans-wait` |
| the ram boat waits for | the missile boat's task 3, as planned; in `usv-plans-wait` simply the task before it | — |
| the charge | 250 kg, a type of its own (629, round 6076), in the three strike boats | the user, `2026-12-25`; it was 8 kg |
| ⭐ the finale *(🔒 user: "guns unmanned at first")* | the guns stand unmanned; the gunners' plans wait for the missile boat's third task, and so does a trigger that sounds the alarm (`SetAmbience`, `alarm.airraid`) | manned from the start they sank the ram boat 100 m short. 📐 Now she is struck at 104 s and the first gun fires at 113 s (cluster: 110 s and 123 s) |
| the gunners | riflemen (type 200), told to stay on their task (`Roe` `StayOnTask`) | 📐 the insurgent type sees 150 m, so at his gun he never saw a boat 400 m out; without `StayOnTask` the burst sent them behind the radar truck |
| the missile boat leaves | about 5 s after the ram boat has struck, not at once | or nobody is left to fire at. It withdraws at 4 m/s, straight out from the deck gun, so it stays in its sector (between the crane and the step of the forecastle) and in the gunner's sight |
| the ram boat | 800 of health, for this scenario only | 📐 on a cluster the sentries' rifles killed it in its last 50 m in one run and not in another |

## 4. The pictures

```mermaid
graph LR
  subgraph acro
    A26["19026 compile, test"] --> A27["19027 two types"]
    A27 --> A29["19029 orders for boats"] --> A30["19030 scene and plans"]
  end
  subgraph drone
    D28["19028 hatch and release"]
  end
  subgraph unreal-ig
    U31["19031, 19032 models - done"]
    U33["19033 water burst"]
    U34["19034 damaged ship"]
    U35["19035 filmed run"]
  end
  A27 --> D28 --> A30
  A30 --> U35
  U31 --> U35
  U33 --> U35
  U34 --> U35
```
*What it shows: drone waits only for the type; the scene waits only for the release.*

```mermaid
graph TD
  PLAN["three mission plans<br/>waiting for each other"] -->|move| NAV["NavalMotionSystem - existing"]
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
  class Usv_MaguraV5 { <<existing type 144>> charge in the hold }
  class Usv_MaguraV5_Carrier { <<type 161, built>> hatch id 1 ; stock of four ; no seat }
  class Usv_MaguraV7 { <<type 162, built>> two rounds }
  class DroneHqDto { <<existing, grows>> Release hatch id, how many per launch, pause ; zero = all at once as today }
  class DroneStock { <<existing>> a count, no entities }
  class HatchReleaseState { <<NEW component, unmanaged>> Stage ; Left ; NextAt ; GroupNumber }
  class VehicleOpeningsDto { <<existing>> one Hatch }
  class VehicleOpenings { <<existing, replicated>> }
  class PendingStrikeGroup { <<existing, grows>> last asked at }
  class WeaponMount { <<existing>> }
  Usv_MaguraV5_Carrier *-- DroneHqDto
  Usv_MaguraV5_Carrier *-- DroneStock
  Usv_MaguraV5_Carrier *-- VehicleOpeningsDto
  Usv_MaguraV7 *-- WeaponMount
  HatchReleaseState ..> VehicleOpenings : waits for open
  HatchReleaseState ..> DroneStock : takes one
  HatchReleaseState --> PendingStrikeGroup : names each drone
```
*What it shows: one new component. The hatch already reaches every node, Unreal included.*

```mermaid
sequenceDiagram
  participant C as V5 carrier
  participant W as group WEST
  participant E as group EAST
  participant M as V7
  participant R as V5 explosive
  Note over M,R: both hold, watching another's task
  C->>C: 1 sail, stop
  C->>W: 2 two out by the hatch, clear, given area WEST
  Note over W: from here the engine alone
  C->>E: 3 two out, clear, given area EAST
  Note over E: from here the engine alone
  C-->>M: task 3 finished - or 90 s
  C->>C: 4 sail away
  M->>M: 2 sail - 3 fire two
  Note over M: the missiles - the engine alone
  M-->>R: task 3 finished - or 150 s
  M->>M: 4 sail away
  R->>R: 2 full speed - 3 set off the charge
```
*What it shows: solid arrows are a unit's own tasks; the two dashed ones are the whole coordination.*

## 4a. Which map *(🔒 user's rule, `2026-12-25`: develop on the smallest terrain that has what the feature needs)*

| map | for |
|---|---|
| **`sparse-sea-tiny`** (4 × 4 km of sea, 0.7 MB of input) | `usv-boats-sail`, `usv-plans-wait`, `usv-hatch-release`: they need only water |
| **`coast`** (2 × 2 km, 4 MB) | only `usv-harbour-attack`: it is the smallest map with a quay a 3 m ship can lie at |

## 5. The scene *(`coast`; the sea is south of the wall at y 820)*

| who | where |
|---|---|
| support ship *(Red, the Damen LSV, 163)* | (1525, 811.9), along the wall, bow east, port side to it, 3 m off; no orders; her gangway goes down by itself |
| deck gun, a heavy machine gun | on her deck, 16 m ahead of her middle |
| the three gunners | (1524, 880), (1470, 880) and (1525, 860): the back of the apron, which is flat only from x 1460 to 1600 and up to y 885 |
| ZU-23 and heavy machine gun, unmanned | (1470, 828) and (1580, 828): beyond the ship's ends |
| radar truck, four riflemen | the apron |
| carrier *(Blue)* | (1480, 150) → (1480, 370) |
| missile boat *(Blue)* | (1600, 100) → (1580, 415) |
| ram boat *(Blue)* | (1540, 60) → (1535, 807) |
| cameras | behind the carrier · on the quay · beside the ram boat's way in · high over all |

## 6. What is checked, and what is not

| scenario | machine rows |
|---|---|
| `usv-boats-sail` | F each of the three arrives · R none aground |
| `usv-plans-wait` | F the missile boat leaves its hold only after the carrier's task 3 · F with the carrier removed, it leaves after its give-up |
| `usv-hatch-release` | R no drone exists before the hatch is fully open · R never two created within 1.5 s · R none under water, none inside another · F after each launch its pair HAS its assignment, and the launch order is done only then · F both pairs leave the boat, each towards its own point · F the count is 0 and the hatch shuts · ⛔ the run ends there. ⭐ **The assignment:** the same launch order as in the demo, with two small areas over empty water, 300 m off to the west and to the east; with no enemy on the map the drones just fly there. No new order is needed |
| `usv-harbour-attack` | F the carrier has stopped before the release · F four drones exist · F the two launches and the charge's order are GIVEN · F the carrier and the missile boat turn away · F the alarm sounds, a quay gunner reaches his gun, a gun fires · R nobody runs before the missiles are away · R no gunner in the water · ⛔ **no row on any hit, any target or the ship's fate** |

⚠ This departs from R-4277 (a feature is proven by its scenario) on purpose and only here: the user has put the attacks' results outside the work.

## 7. Decisions taken and dropped

| | |
|---|---|
| **taken** | three boats, each with one job, two of them new · drones from inside through a hatch, one by one · an existing missile, no new one · three plans that wait for each other, no commander, no raid brain · early morning · the ram boat as finale |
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
| a plan can wait for another unit | ✅ `TaskFinishedPredicateDto` reads that unit's replicated outcome (`PredicateCompiler.Level.cs:204`); a DEAD unit answers "not finished", hence *give up* | ✅ Mission_Plan_Editor D4, D6 |
