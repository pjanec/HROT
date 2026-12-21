<!--STATUS
state: LIVE
updated: 2026-12-20
build-state: DESIGN — NV-1…NV-14 APPROVED by the user's answers (R-4426); tasks CE-13092…CE-13104 filed (§9); W1 (the bed, the surface function, the test terrain `coast`) → the TERRAIN lane (user `2026-12-20`); not dispatched beyond the handoffs named there
current-answer: §2 the picture (classes, modules) · §3 decisions · §4 the water surface and the hull · §5 swimming · §6 sinking · §7 the landing craft and ship to shore · §8 scenarios · §9 stages and tasks
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 OWNS moving buildings (frames, decks, the carry, rooms in a frame, a frame in a frame) — a ship and a landing craft ARE framed buildings; this design adds what moves them on water
  - ../motion-models/DESIGN_Link_Traversal.md — OWNS ladders, climbs and ramps as links (LT-4 template ladders) — a swimmer climbs a ship's side ladder and a landing craft's ramp is a link through it
  - ../engineering/DESIGN_Bridge_Laying.md — OWNS laid / floating bridges and the "nothing swims in v1" rule (Q-3) this design retires (NV-1)
  - ../../DESIGN_Terrain_Import_UTM.md — OWNS the terrain import whose OSM water polygons become this design's water bodies
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — a boat is one more vehicle target for drones (and a launch platform, DW-31)
-->
# Water and boats — lakes, rivers, the sea; boats, sinking, swimming, landing on a shore

🔒 **User, `2026-12-20`:** *"how to model the water bodies like lakes, rivers, and sea, so that our movement model can move ships there simulate sinking a
ship by moving it down to the bottom, and to allow landing the ship on the bank of the river or on the shore of the sea or lake … especially for the
smaller boats. That are used to transport people and vehicles from bigger ships to the land. This would need to utilize both the embarkation and
disembarkation, as well as the movable platforms. And it should support disembarking of both people and vehicles when the boat lands on the beach."*
· on the leans: *"The swim is a normal kind of movement of a human in a water … slowly swimming to the nearby bank is just an application of this
movement"* · *"maybe we could allow climbing a swimming guy on board of a ship using a ladder which is located on the side of the ship, which is
basically a floating building, and buildings can have ladders on their sides"* · *"we should count with some wave function for later to move
everything on the water up and down — so the movement model can ask at any time what is the height of the water surface at given point, and use
that height in a similar manner like ground clamping for ground vehicles … the minimalistic implementation of the wave simulation that we need from
the start"* · *"river currents later"* · *"in cluster set up all the movement, including the waves, and everything happens on sim host, which is a
different node than the brain"* · *"Yes, please write a design."*

## 1. INVENTORY — what exists *(queries run `2026-12-20`)*

| query | total | what it found |
|---|---|---|
| grep `(class\|struct\|record\|enum) \w*(Water\|River\|Lake\|Shore\|Coast\|Ship\|Boat\|Vessel\|Buoy\|Ford\|Wade\|Amphib\|Naval\|Marine)` over `Hrot/`, `FDP/` | 6 water, 0 vessel | ⭐ `TerrainWater` — the ONE "is this point under water?" answer and the water LEVEL (flat at the lowest bank − 0.15 m, CE-4695 / CE-11074); `WaterRules` (OSM import); `WaterField` (synth terrain); `WaterLevel` (random terrain); `WaterFallSystem` (a man / vehicle on a falling bridge dies — "there is no water model, nothing swims in v1"); ⛔ no boat, ship or swimmer |
| `search_graph` `.*(Embark\|Dismount\|Disembark\|Passenger\|Seat\|Cargo).*` Class | 47+ | `Embarkation`, `EmbarkEntityCommand`, `DisembarkEntityCommand`, `EjectPassengersCommand`, `CarrierSeats`, `PassengerBuffer`, `IsEmbarkedTag`, `EmbarkBehaviors` — seats and getting in / out are built |
| `search_graph` `.*(Frame\|MovingBuilding\|Carry\|Aboard\|Platform\|Rider).*` Class + the underground design §7 | — | ⭐ moving buildings (frames, decks, `Aboard`, ONE carry) — being built, stage C (CE-3605…CE-3608); a ship is stage E (`mb-ship-deck`) |
| grep `Naval` | 5 | `MotionDomain.Naval` (`Locomotion.cs:17`, "later"); a `Naval` navmesh layer (`RecastNavmeshBaker.cs:94`: radius 1 m, slope 5°) — ⛔ no motion model |
| the link traversal design | 1 | LT-4: a template lists `ladders: [{bottom, top}]`, baked as links open to every man — the ship's side ladder |
| `CarKinematicsSystem.cs:1103` | 1 | nothing on the ground wades into water from dry ground (a man, an animal, a hull) — the rule a swimmer and a boat change |
| `TerrainWorld.GroundHeightAt` + `TerrainWater` comment | — | ⚠ the ground under a water polygon is "cut out" and the level sits just under the lowest bank ⇒ **no real depth is modelled** (read from the code comment, ⛔ not measured) |

⚠ `check_index_coverage` is not available through the CLI — the absence rows are graph + grep, coverage unchecked.

## 2. The picture

```mermaid
classDiagram
  class TerrainWater { <<existing, extended>> IsWater · LevelOf · +BedAt · +DepthAt }
  class WaterSurface { <<NEW, pure, shared code>> HeightAt(x, y, t) · NormalAt · level + wave(t) }
  class SeaState { <<NEW scenario setting>> 0 = flat · amplitude · period · direction }
  class NavalMotionModel { <<NEW IMotionModel>> throttle, heading, turn rate, draught - stays afloat }
  class HullFloat { <<NEW, shared>> place a hull from 4 surface samples - z, pitch, roll }
  class HullState { <<NEW unmanaged, recorded>> Afloat · Aground · Beached · Flooding · OnTheBed }
  class SwimMotion { <<NEW human locomotion mode>> slow, head out, no weapon }
  class FramedBuilding { <<existing - stage C>> decks, rooms, doors on a moving entity }
  class LinkTraversal { <<existing design>> Ladder, Climb, Ramp links }
  class Embarkation { <<existing>> seats, get in, get out }
  class BoatCrew { <<NEW behaviours>> MoveBoat · Beach · PullBack · Launch · Recover }
  class AmphibiousLanding { <<NEW ISquadPlay>> embark, run in, beach, disembark, assault }
  WaterSurface ..> TerrainWater : still level
  WaterSurface ..> SeaState : wave term
  NavalMotionModel ..> HullFloat : every tick
  HullFloat ..> WaterSurface : 4 samples
  NavalMotionModel ..> TerrainWater : depth vs draught
  NavalMotionModel --> HullState
  SwimMotion ..> WaterSurface : head at the surface
  FramedBuilding ..> NavalMotionModel : a ship / landing craft is moved by it
  SwimMotion ..> LinkTraversal : out of the water - a bank climb or a side ladder
  AmphibiousLanding ..> BoatCrew
  AmphibiousLanding ..> Embarkation
  BoatCrew ..> NavalMotionModel : orders
```

*What the picture shows that prose hid: ONE function — `WaterSurface.HeightAt` — is what every floating thing and every swimmer is placed by, the
way the ground places a vehicle; everything else is an existing seam (the frame, the link, the seats) or a behaviour.*

```mermaid
graph TD
  subgraph BRAIN[brain node - CGF]
    BC[BoatCrew, AmphibiousLanding, swim-to-bank reaction] -->|orders: move boat to, beach at, swim to| CMD[commands]
  end
  subgraph SIM[SimHost - the muscle, every frame]
    CMD --> NM[NavalMotionModel - Air/Ground motion module sibling]
    NM --> HF[HullFloat]
    HF --> WS[WaterSurface.HeightAt x,y,t]
    SM[SwimMotion - human motion] --> WS
    NM --> CA[the ONE carry - frames, seats, riders]
    FL[Flooding / sinking step] --> NM
  end
  SIM -->|replicated transforms, HullState| BRAIN
```

*What it shows: the water surface, the waves, buoyancy, sinking and swimming all run on the SimHost (user: "everything happens on sim host"); the
brain only orders and reads replicated state — it never evaluates the water (R-2037: the brain reads no terrain). Every node that DRAWS water (the
editor, the IG through the gateway) evaluates the same pure function with the same sea state, so they agree by construction.*

## 3. Decisions — ✅ NV-1…NV-14 (R-4426)

| # | decision | why | rejected |
|---|---|---|---|
| **NV-1** | **swimming is a normal human locomotion**: in water deeper than wading depth (~1.2 m) a man SWIMS — slow (~0.7 m/s), head at the surface, no weapon; "swim to the nearest bank" is just a move order in that mode; ⛔ retires "nothing swims in v1" (Bridge_Laying Q-3) | user: "the swim is a normal kind of movement" | a special "survivor" state · death in water |
| **NV-2** | **out of the water by the links that exist**: a low bank is walked out; a steep bank or a ship's side is a CLIMB or a LADDER link (LT-4: a template's `ladders`) — the bottom of a ship's side ladder sits at its waterline, in the ship's frame, so it rides with the ship and the waves | user: "climbing a swimming guy on board … using a ladder" | a separate boarding mechanic |
| **NV-3** | ⭐ **ONE water surface function**: `WaterSurface.HeightAt(x, y, t)` = the body's still level (`TerrainWater.LevelOf`) + a wave term from the scenario's `SeaState` (0 = flat — the default) | user: "ask at any time what is the height of the water surface at a given point" | per-body heights in each mover · stored wave state |
| **NV-4** | the wave term is a **pure function of position and sim time** (a sum of a few sines along the sea state's direction) — no state, deterministic, the same answer on every node and in replay | user: "count with some wave function for later" | a simulated wave field |
| **NV-5** | **every floating thing is placed like a ground vehicle is clamped**: `HullFloat` samples the surface at bow, stern, port and starboard ⇒ z, pitch, roll each tick; a swimmer's head at the surface; ⚠ the motion model MUST call it — never a fixed z | the ground-clamp precedent | a per-model buoyancy integration |
| **NV-6** | **depth is modelled**: a water body gets a BED — an authored depth (or a default per kind: river from its width, lake, a sea shelf falling from the coastline) carves the bed under the water like a ground shape; `TerrainWater.DepthAt = level − bed` | today there is no depth (§1) — boats, wading and sinking all need one | a depth-less flat water |
| **NV-7** | **the sea**: a coastal terrain carries a sea level and the coastline polygon (OSM) — the sea is one more water body | one water concept | a separate ocean system |
| **NV-8** | **`NavalMotionModel`** (`MotionDomain.Naval`): throttle, heading, top speed, turn rate, acceleration, DRAUGHT; it goes only where depth ≥ draught (the `Naval` navmesh layer baked per draught class); a hull meeting the bed ⇒ Aground (stops); it is a ground-module sibling, on the SimHost | the domain and the layer exist | a boat as a slow car on a water navmesh |
| **NV-9** | **beaching** is the same contact made on purpose: a craft ordered to BEACH runs at a gentle shore at low speed until its bow meets the bed ⇒ Beached (held, bow on the bed, stern afloat) | it falls out of NV-5 + NV-6 | a scripted snap to the shore |
| **NV-10** | **sinking**: damage floods a hull (`Flooding` 0…1); flooded ⇒ it settles to the BED at a sink rate, listing; its frame (decks, men, vehicles aboard) goes with it; men on deck end up SWIMMING (NV-1); a vehicle in deep water is lost (as today); the wreck rests on the bed — an obstacle to boats | user: "sinking a ship by moving it down to the bottom" | removing the ship · a fall to the bed in one frame |
| **NV-11** | **the landing craft is a framed building** (underground §7) on a naval body, with a BOW RAMP — a door whose open state makes a ramp link from the deck to the ground ahead (LT); men walk off, vehicles drive off the deck over it; embark / disembark are the existing ones | the frame, the decks, the links and the seats exist | a landing-craft class |
| **NV-12** | **ship to shore**: boats are carried aboard a ship (a frame in a frame, underground §7.9), LAUNCHED by lowering them to the water at a launch point and RECOVERED the reverse way; troops embark on the ship's deck | the nesting is designed | boats spawned beside the ship |
| **NV-13** | **behaviours**: `BoatCrew` (MoveBoat, Beach, PullBack, Launch, Recover) for the craft's crew; `AmphibiousLanding` — a play on `SquadManeuverRunner` (embark, run in, beach, disembark, assault); a man in the water picks the nearest way out (an EQS ask the muscle answers) | the runner and EQS exist | a scripted landing |
| **NV-14** | ⏭ **later**: river currents (a drift per water body, inside `NavalMotionModel`), a real sea-state wave spectrum, amphibious vehicles, swimmers' exhaustion; the IG's waves follow `SeaState` through the gateway | the user: currents later; waves need the function now, the spectrum later | — |

## 4. The water surface and the hull

```mermaid
sequenceDiagram
  participant B as Brain - BoatCrew
  participant N as NavalMotionModel - SimHost
  participant F as HullFloat
  participant W as WaterSurface
  participant T as TerrainWater
  B->>N: move to P (an order, replicated)
  loop every frame
    N->>N: heading, speed from throttle and turn rate
    N->>T: DepthAt(next) vs draught
    T-->>N: deep enough - or the bed is met
    N->>F: place the hull at x, y
    F->>W: HeightAt bow, stern, port, starboard (t)
    W-->>F: four heights
    F-->>N: z, pitch, roll
  end
  N-->>B: arrived - or Aground / Beached (HullState)
```

```mermaid
stateDiagram-v2
  [*] --> Afloat
  Afloat --> Underway : an order
  Underway --> Afloat : arrived
  Underway --> Aground : the hull meets the bed (not ordered)
  Underway --> Beached : ordered to beach - the bow meets the bed
  Beached --> Underway : pull back
  Aground --> Underway : backed off (if the bed allows)
  Afloat --> Flooding : holed
  Underway --> Flooding : holed
  Beached --> Flooding : holed
  Flooding --> Sinking : flooded
  Sinking --> OnTheBed : the hull meets the bed
  OnTheBed --> [*]
```

*What it shows: aground, beached and sunk are all ONE contact (the hull meets the bed) reached three ways — nothing scripts the shore.*

## 5. Swimming

| | |
|---|---|
| enters | a man steps (or falls, or is thrown off a sinking deck) where depth > ~1.2 m ⇒ the Swim mode; ⭐ the CE-4695 "never wades in" rule stays for a deliberate step from dry ground unless he is ORDERED to swim |
| moves | ~0.7 m/s, head on `WaterSurface.HeightAt`, no weapon, exposure = his head only |
| leaves | where depth ≤ ~1.2 m he wades and walks out; a steep bank or a hull side ⇒ a climb / ladder link (LT) |
| the brain | a man in water asks "the nearest way out" (EQS, the muscle answers: a shallow bank, a ladder, a beached craft's ramp) and moves there |

## 6. Sinking

`Flooding` rises with hull damage (a per-type rate); at 1 the hull loses buoyancy: z falls at a sink rate toward `TerrainWater.BedAt`, a list
grows to a type angle; the frame's decks go down with it (everything standing on them is carried — the ONE carry) until the deck is under the
surface ⇒ men on it SWIM (NV-1), vehicles on it are lost. On the bed: `OnTheBed`, an obstacle to boats, drawn as a wreck.

## 7. The landing craft, and ship to shore

```mermaid
sequenceDiagram
  participant P as AmphibiousLanding - squad play
  participant C as BoatCrew - the craft
  participant N as NavalMotionModel
  participant R as the bow ramp - a door and a link
  participant S as the squad and a jeep aboard
  P->>S: embark the craft (on the ship's deck or at a quay)
  P->>C: run in, beach at the landing point
  C->>N: beach at P
  N-->>C: Beached - bow on the bed
  C->>R: open the ramp
  R-->>S: a ramp link deck to shore
  P->>S: disembark - men walk off, the jeep drives off
  S-->>P: all ashore
  P->>C: pull back
  P->>S: assault the objective
```

Ship to shore: the craft rides in the ship's frame (a frame in a frame); LAUNCH lowers it to the surface at the launch point and hands it to
`NavalMotionModel`; RECOVER is the reverse; troops embark on the ship's deck.

## 8. Feature scenarios *(scenarios/demos/naval/…; rows in the checks grammar — ⚠ = a cue to add)*

| scenario | what | machine-checked rows |
|---|---|---|
| `nv-boat-river` | a patrol boat ordered 1 km along a river | F `near` the point before T · R `never` over land (⚠ an "on water" cue, or `field HullState`) · R `never` Aground |
| `nv-boat-aground` | a boat ordered across a shallow bar | F `field` HullState == Aground before T · R `never` beyond the bar |
| `nv-landing-craft-beach` | a landing craft with a squad and a jeep beaches on a sea shore | F Beached before T1 · F all men `near` the beach (on land) before T1 + 60 s · F the jeep on land and moving before T1 + 90 s · R `never` a man swimming |
| `nv-sink` | a boat destroyed in deep water | F its z within 0.5 m of the bed before T · F its crew swimming, then `near` the bank before T2 · R `never` the hull under the bed |
| `nv-swim-to-bank` | a man in the middle of a river | F `near` a bank point on land before T · R `never` a `shot` by him while swimming |
| `nv-ladder-aboard` | a swimmer beside a moored ship with a side ladder | F on the deck (`near`, in the frame) before T — through the ladder link |
| `nv-ship-to-shore` | a ship launches 2 craft; a squad embarks each on the deck; both beach and land | F both launched (afloat) · F both Beached · F both squads ashore |
| `nv-waves` | a moored boat with SeaState 2; then 0 | F its z rises and falls with the wave function's period (⚠ a "z within band" cue over time) · F flat at sea state 0 · F the same on a `--mode all` cluster (SimHost moves it; the editor's drawn water agrees) |

## 9. Stages and tasks

| stage | id | lane | what | needs |
|---|---|---|---|---|
| **W1 water** | **CE-13092** | ⭐ **terrain** (moved from backend `2026-12-20`, user) | NV-6 / NV-7 the bed and depth (authored / default per kind), the sea level and coastline; `TerrainWater.BedAt` / `DepthAt`; the Naval layer baked per draught class | — |
| | **CE-13093** | ⭐ **terrain** | NV-3 / NV-4 `WaterSurface.HeightAt(x, y, t)` + `SeaState` (flat default, a sine sum) — shared code; rails: deterministic, the same on two nodes | — |
| **W1 the test ground** | **CE-13104** | ⭐ **terrain** | a COASTAL TEST TERRAIN `coast`: the sea, a gentle sandy beach (beaching), a steep / rocky shore (no beaching — aground), a river flowing into the sea with banks and a ford, a quay / harbour wall with a ladder; the bed carved under all of it (CE-13092); every §8 scenario runs on it | CE-13092 |
| **W2 boats** | **CE-13094** | backend | NV-5 / NV-8 / NV-9 `NavalMotionModel` + `HullFloat` + `HullState` (afloat, aground, beached) on the SimHost; boat TKB types (a patrol boat, a landing craft) with DIS surface codes | CE-13092, CE-13093 |
| **W3 swimming** | **CE-13095** | backend | NV-1 / NV-2 the Swim mode; out by walking, climbing or a ladder link (LT-4) | CE-13093, link traversal (CE-3720…) |
| **W4 sinking** | **CE-13096** | backend | NV-10 flooding, the settle to the bed, the carry down, men to the water | CE-13094, CE-13095 |
| **W5 landing craft** | **CE-13097** | backend | NV-11 a framed landing craft with a bow ramp (a door + a ramp link); a vehicle drives off a deck over it | CE-13094, underground stage C/E, link traversal |
| **W6 ship to shore** | **CE-13098** | backend | NV-12 launch / recover a craft from a ship's frame | CE-13097, underground §7.9 |
| **W7 behaviours** | **CE-13099** | behaviors | NV-13 `BoatCrew` (MoveBoat, Beach, PullBack, Launch, Recover) | CE-13094 |
| | **CE-13100** | behaviors | NV-13 `AmphibiousLanding` play; a man in the water goes to the nearest way out | CE-13097, CE-13099, CE-13095 |
| **render** | **CE-13101** | unreal-ig | boats and the landing craft (ramp state), a sunk wreck, swimmers; waves from the same `SeaState` (the gateway sends it) | CE-13093, CE-13094 |
| | **CE-13102** | ui | the editor: water bodies' depth and kind, the sea state, placing boats and launch points | CE-13092, CE-13093 |
| **scenarios** | **CE-13103** | behaviors (+ coordinator for the rows) | the eight scenarios of §8 | the stage each needs |
