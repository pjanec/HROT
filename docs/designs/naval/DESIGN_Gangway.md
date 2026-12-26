<!--STATUS
state: LIVE
updated: 2026-12-25
build-state: BUILT 2026-12-25 on the Damen LSV (acro; G-1…G-9 approved by the user the same day: "Approve gangway design")
current-answer: ⭐⭐ §1b as built · §1a the first ship is the Damen LSV · §1 the answer · §2 the decisions · §3 the pictures · §4 what is missing, as items · §5 what is checked
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Vehicles_With_Decks.md — OWNS decks, the ramp as an opening with a shape (H-7, §5e), men and vehicles going aboard over it (§5m, §5n); a gangway is that ramp, narrow and at the side
  - DESIGN_Open_Sea_Navigation.md — OWNS the berth: the Moor waypoint, `Moored`, ramps shut before she leaves (OS-R5…R7)
  - DESIGN_Swimmers_On_The_Navmesh.md — OWNS why a man never swims to a hull he cannot board (CE-3875)
  - DESIGN_Fighting_Aboard.md — OWNS the guns and gunners on a deck
  - DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — the first user of it, later: gunners running aboard the patrol ship
  - ../../blueprints/batches/HANDOFF_Acro_To_UnrealIg_Measure_The_Gangways.md — the measurements asked of unreal-ig for every other ship (G-9)
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS `VehicleOpenings`, the state every node and Unreal read
-->
# DESIGN — A GANGWAY: from the quay onto a ship's deck

🔒 **User, `2026-12-25`:** *"how the gunners get from the quay to the ship, is there any navigation working when a ship is moored at quay, doesn't it need some ramp"* · *"pls write the gangway design now; it should be mostly already done (zones lane, ship lane...) for loading vehicles into ferry ships etc"*.

## 1. The answer: it is a ramp, 1.5 m wide, at the side

⭐ The ship lane finished the machinery `2026-12-25`: the Cinderella berths, lowers her stern ramp on a 2 m quay, four marines and a jeep go aboard, she sails (`os-carrier-loads`, CE-5112 / CE-5132). **No new component, no wire change, no planner.** A gangway is a third set of numbers for the same ramp, plus two gaps in who may use it.

📐 **The patrol ship (type 132) at `coast`'s quay:** deck 2.7 m over the water, quay 2.0 m, so 0.7 m down. Her side stands 2.25 m off the wall in the harbour scene. A 4 m gangway reaches 1.7 m past the wall at a slope of 10°.

### 1a. ⭐ The first ship: the Damen LSV *(user, `2026-12-25`: "unreal is just importing Damen LSV ship")*

Type **163** (CE-19040), 68.7 × 10.2 m, draught 3.0 m, so it lies at `coast`'s quay (4.5 m of water); it has an Unreal model, which the small ship (132) has not. ⇒ wherever §2 to §5 say type 132 or "the patrol ship", read the LSV; the way it works is the same.

| | small ship 132 *(§2 G-2)* | **LSV 163** |
|---|---|---|
| deck over the water | 2.7 m | **3.7 m**, x −4 … +18, side at ±5.1 |
| down to a 2.0 m quay | 0.7 m | **1.7 m** |
| gangway | 4.0 × 1.5 m, 10° | **5.0 × 1.5 m, 20°**, reaching 4.7 m out |
| hinge | (−10, +4.75, +2.7) | ✅ **(0.0, +5.06, +3.7)**, port side: [measured by unreal-ig](../../blueprints/batches/NOTE_UnrealIg_To_Acro_Lsv_Deck_And_Gangway.md) |
| gap in the rail | 1.5 m | x −0.75 … +0.75; their model has no rail, so only ours is cut |
| deck behind it | — | 7.3 m clear inboard; an arm 3.3 m over it, men pass under |
| raised | upright at the rail | the same, top at z +8.7, clear of the arm |

Unreal draws it as a plank with hand ropes: opening id 0. What stands on the deck (two boats, two cranes, a deck block, a davit post) is in `damen-lsv-deck` (CE-19040).

⚠ 20° is steeper than the ferry's ramps men walk today: the first thing CE-19038 measures.

### 1b. ⭐⭐ As built *(`2026-12-25`, CE-19038, CE-19039)*: what differs from §2 to §5

| | the design said | built | why |
|---|---|---|---|
| who asks it down (G-4, §3) | the first man ashore | **she lowers it herself** after lying still for 3 s with its foot ashore and no order to sail (`Gangways.MayBeDown`, `VehicleOpeningsSystem`) | men already ABOARD could never go ashore: nobody on the quay would have asked. A man may still ask, and is heard at once |
| leaving (G-5) | `Moored` waits for it shut | a ship that does not moor waits too: `NavalMotionSystem` holds her while `Gangways.IsOut` | the LSV draws 3 m, so she is no open-sea hull and has no `Moored` |
| going up (G-6) | `DeckNodes.Stand` grows | a new `DeckNodes.GoAboard`, used by the move to a place aboard, by `Embark` for every seat, and for a gun standing on her deck | one way up for every purpose; each then does its own thing on the deck |
| going down | already there (`RampLeg`) | he keeps to its middle as far as the foot, and **waits inside it while it is up** | 📐 the first run: two of three walked at the rail beside it and gave up |
| the rail (G-3) | steel | **open** (`fence-chainlink`): holds a man, not sight or a round | 📐 a tripod gun's muzzle is lower than a 1 m rail, so the deck gun never fired; unreal-ig's model draws no rail |
| angle (G-2) | 110° | 112° at most; it stops on the quay as before | a little to spare on a 2.0 m quay |
| where it is checked (§5) | `coast` | **`harbour-yard`** | the same 2 m quay on a far smaller map |

📐 **The two worries of §4:** six men went up 1.5 m of plank at 20° in single file, all on deck 22 s after the order, nobody off its edge. No side rails were needed.

📐 **Found on the way:** a man at a gun on its tripod fired his own rifle; fixed (CE-19043, DESIGN_Weapon_Systems §4b).

⚠ **Not done:** type 132 and the other ships (each needs its numbers and a gap in its rail); a man leaving a SEAT still steps out beside the hull (`Disembark`), as on every ship. ✅ On a cluster the three scenarios' men board, man the gun and go ashore too; ⚠ the "through her side" rows are not judged there (CE-19045).

## 2. Decisions *(approved `2026-12-25`)*

| # | decision | why | rejected |
|---|---|---|---|
| **G-1** | an `OpeningDto` of kind `Ramp`, `FacingDegrees` 90 (to port), on the ship's type | every reader takes the facing as a number (`FramedBuildings.cs:480`, `VehicleOpeningsSystem.cs:143`, `DeckNodes.Foot`): the pose, the floor, the walk, the arbiter, Unreal's progress | a separate gangway entity on the quay: a second way to go aboard, which must find its ship |
| **G-2** | type 132: hinge (−10, +4.75, +2.7), 4 m × 1.5 m, down 110° from vertical, 5 s | 110° is the lowest it may go; it stops where its lip meets the quay (`PoseRamp`, C-5), so any quay 0.7 to 1.4 m under the deck works. x −10 is clear of the deckhouse | 100°, exact for a 2 m quay only |
| **G-3** | a 1.5 m gap in the port gunwale there; the raised gangway stands in it as the gate | the landing craft's bow is made the same way | climbing a 1 m rail |
| **G-4** | one new flag on the opening, `Gangway`: it goes down only when the ship stands still and its foot lies ashore | today only hulls deeper than 4 m wait for a berth (`Moored.MayOpenRamps`); the patrol ship draws 3.0 m and would lower it at sea | a new opening kind: about twenty places ask for `Ramp`, and each would have to learn it |
| **G-5** | it stays down while she lies there, and comes up before she sails | people come and go; and a man ordered ASHORE does not ask for a ramp himself, he only uses one that is down (`RampLeg`) | shutting after each man, as the landing craft does |
| **G-6** | a man ashore ordered to a place ON the ship, or to a seat or gun aboard, goes by the gangway first | ⛔ today only a VEHICLE does (`DeckNodes.DrivesOn`) and a PASSENGER (`DeckNodes.Stand`). A man sent to a deck place or a gunner's seat is sent straight at it, over the water | teaching the planner: it cannot see a ramp or wait for it (§5n's reason) |
| **G-7** | port side only, one per ship | the pose takes the FIRST shaped ramp of a type (`PoseRamp`); the author berths her port side to | both sides: needs several ramps per ship, worth it when a ship needs it |
| **G-8** | the patrol ship first; the cutter and the frigates when they get decks | they have no deck layout yet, so there is nowhere to walk | — |
| **G-9** | **where it is on each ship** is five numbers on the ship's TYPE: the hinge (x, y, z in the ship's frame), its length, its width; every ship of that type has it there. ⭐ A ship with an Unreal model: unreal-ig measures them on the model and sends them, as it did for the ferries' ramps and the Magura's hatch. The patrol ship (132): ours, G-2, and the model follows, because its model is still to be made (CE-13119 open) | the picture and the walkway must agree to a few centimetres, or men walk on air; so exactly one side measures, the one that has the ship first | the scenario author placing it by hand on every ship |

## 3. The pictures

```mermaid
classDiagram
  class OpeningDto { <<existing, grows>> Kind Ramp, hinge, length, width, FacingDegrees ; + Gangway }
  class VehicleOpenings { <<existing, replicated>> state and progress }
  class VehicleOpeningsSystem { <<existing, grows>> down only standing and with the foot ashore ; stays down }
  class FramePose { <<existing>> the gangway as a floor men walk on }
  class DeckNodes { <<existing, grows>> GoAboard - any man, over the gangway }
  class Gangways { <<new>> MayBeDown, IsOut, FootAshore }
  class EmbarkNodes { <<existing, grows>> every seat role goes by the gangway }
  class MoveToLocation { <<existing, grows>> on the ship, from ashore, on foot }
  class Moored { <<existing>> ramps shut before she leaves }
  class SmallShipDecks { <<existing data, changed>> a gap in the port rail }
  OpeningDto --> VehicleOpenings
  VehicleOpenings --> FramePose
  VehicleOpeningsSystem --> VehicleOpenings : the only writer
  VehicleOpeningsSystem --> Gangways
  DeckNodes --> Gangways
  EmbarkNodes --> DeckNodes
  MoveToLocation --> DeckNodes
  DeckNodes ..> VehicleOpeningsSystem : asks it down
  Moored ..> VehicleOpenings : waits for it shut
  SmallShipDecks -- FramePose
```
*What it shows: one new class, the rule for when it is down, which the arbiter, the ship's motion and the men all read. Two growing boxes are about WHO goes aboard, one about WHEN it goes down.*

```mermaid
sequenceDiagram
  participant S as the ship, standing at the quay
  participant V as VehicleOpeningsSystem
  participant G as the gunner ashore
  G->>G: ordered to man the deck gun
  V->>S: 3 s after she lies still: opening, 5 s - it stops on the quay
  G->>G: run to the gangway's foot, an ordinary path on land, wait if it is not down
  G->>S: walk up in the ship's frame, carried from here
  G->>G: over the deck to the gun, take the seat
  Note over V: it stays down
  S->>V: ordered to sail
  V->>S: shut once nobody is on it
  S->>S: leave
```
*What it shows: nobody has to ask for it.*

```mermaid
graph TD
  subgraph brain["brain node, each brain tick"]
    M["MoveToLocation / ManWeapon / Embark"] --> D["DeckNodes.Stand"]
  end
  subgraph sim["SimHost, each tick"]
    O["VehicleOpeningsSystem"] --> F["FramePoses: the gangway's floor"] --> W["CarKinematics: the walk"] --> C["CarrySystem"]
    N["NavalMotion"] -->|waits until shut| O
  end
  D -->|request event, optional| O
  D --> W
  O -->|replicated state| U["Unreal turns its piece"]
```
*What it shows: every box already runs each tick; nothing new is scheduled.*

## 4. Items

| task | item | done when |
|---|---|---|
| **CE-19038** | G-1 … G-5, G-7: the opening, the flag, the gap in the rail | `gw-gangway-boards`; the small ship's own scenarios unchanged |
| **CE-19039** | G-6: a man ashore to a place, a seat or a gun aboard, and ashore again | `gw-gunner-runs-aboard`, `gw-ashore-again` |
| *(unreal-ig)* | with its model of type 132 (CE-13119): the gangway at G-2's place, the gap in the rail, turned by the opening's progress. For every other ship that gets one: the five numbers of G-9 and the deck's height there | ✅ the numbers were asked for `2026-12-25` (user), the drawing not yet |

⚠ To measure first, in CE-19038: ① two men meeting on 1.5 m: does avoidance push one over the edge? If so, low rails at its sides. ② does a walker take a 10° slab 1.5 m wide from the quay as he takes the ferry's 19 m one?

## 5. What is checked *(on `coast`, the smallest map whose quay a 3 m ship can lie at)*

| scenario | rows |
|---|---|
| `gw-gangway-boards` | F six men ordered aboard stand on the deck · R none is ever in the water · R none passes the hull · R nobody aboard before the gangway is down |
| `gw-gunner-runs-aboard` | F a gunner 60 m inland mans a gun on the deck and it fires · R never in the water |
| `gw-ashore-again` | F three men aboard walk ashore · F ordered to sail, she leaves only with it shut · R it never opens at sea |

## 6. INVENTORY *(`2026-12-25`)*

`search_graph`, label Class: `.*(Ramp|Gangway|Moor|Berth|OpeningDto).*` total 4; `.*(Deck|Aboard|Embark).*` 60 shown, more exist. ⚠ That index is older than the merge of the ship lane; what the ship lane built was read in its files and in its own inventories (Vehicles_With_Decks §5n, Open_Sea_Navigation OS-R5a). Text search for `gangway`: only the train's plates between cars (CE-3617). Coverage cannot be checked from the command line.

| the design rests on | how it IS | how it was MEANT |
|---|---|---|
| a ramp may open to the side | ✅ facing is read as an angle at every site above; ⚠ no type uses 90 yet, not run | ✅ `VehicleOpeningsDto`: "0 = forward, 180 = aft, 90 = left" |
| men walk up a ramp from a quay | ✅ `os-carrier-loads` (ship lane's run) | ✅ Open_Sea_Navigation OS-R6: "board by the ramp onto the quay" |
| a passenger with no seat walks onto the deck | ✅ `DeckNodes.Applies` → `Stand`; the patrol ship has two crew seats and no passenger seat | ✅ Water_And_Boats §9d BW-4 |
| a man on foot to a deck place from ashore | ⛔ `CgfNodes.ToAPlaceAboard` calls `WalkAboard` at once; only `DrivesOn` (vehicles) goes by the ramp | ⛔ searched §5n and Fighting_Aboard: men from ashore are not mentioned |
| other roles by the ramp | ⛔ `EmbarkNodes`: both ramp branches ask `Role == Passenger` | ⛔ not mentioned |
