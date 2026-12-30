<!--STATUS
state: LIVE
updated: 2026-12-26 (§10.12 a landing force authored in the editor, CE-13114) · 2026-12-24 (§3c brooks — streams as reaches with drivable banks, CE-5105: DESIGN, terrain) · 2026-12-22 (§9g boats find their way — paths, draught classes, beaching: DESIGN, terrain) · 2026-12-22 (§10 ship to shore as a landing plan — NV-15…NV-23 approved, R-4428; tests first, §10.6a)
build-state: §3c BUILT (CE-5105 + CE-5106 + CE-5108, terrain — §3c.1 / §3c.2 / §3c.3 as built) · §10 READY-TO-BUILD (CE-13107…CE-13114, the scenarios FIRST — CE-13113); W1 BUILT (terrain, §3a / §3b); W2 part 1 BUILT (backend, §9a: the four boat TYPES); W2 part 2 BUILT (backend, §9b: the boats move and float — HullState / the Naval path not yet); W3 part 1 BUILT (backend, §9c: swimming and wading) — NV-1…NV-14 APPROVED by the user's answers (R-4426); tasks CE-13092…CE-13104 filed (§9); W1 (the bed, the surface function, the test terrain `coast`) → the TERRAIN lane (user `2026-12-20`); not dispatched beyond the handoffs named there
current-answer: ⭐ §10 ship to shore as a LANDING PLAN (NV-15…NV-23, supersedes NV-12) — ⭐ §10.9 the review's corrections OVERRIDE §10.1–§10.7 where they differ; R-1…R-7 accepted · the RAID scale is built first: DESIGN_Small_Boat_Raids.md · §9d the approved plan for boarding from / leaving to the water (CE-3735…CE-3739) · §9c swimming and wading as built (CE-13095) · §9b the as-built motion (CE-13094 part 2) · §2 the picture (classes, modules) · §3 decisions · §4 the water surface and the hull · §5 swimming · §6 sinking · §7 the landing craft and ship to shore · §8 scenarios · §9 stages and tasks
stale-below: nothing
known-rot: NV-12 (boats carried aboard and lowered) and §7's "Ship to shore" paragraph are SUPERSEDED by §10 NV-15 (user 2026-12-22): boats are created beside the ship; the lowering is a later realism step
known-conflict: NV-11, §7's sequence and R-4426 say "a door + a ramp link" — ⭐ SUPERSEDED by DESIGN_Vehicles_With_Decks.md D-1 (approved 2026-12-21): the ramp is the vehicle's OPENING with a shape (a baked link cannot reach a moving frame); NV-2's ship-side ladder likewise becomes a crossing toward a moving target (its §7.2); the text below is amended when CE-3746 / CE-3749 land
related-designs:
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — §16 creates emergency vehicles with their crew aboard in one request, as NV-15 creates boats with squads
  - ../IG/DESIGN_Unreal_Ig_Models_To_Types.md — §3: the five IG ships (two tankers, a feeder, two patrol boats, CE-3908) registered on this hull model
  - DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — OWNS crewless boats and the attack on `coast`'s quay (DESIGN, 2026-12-24)
  - DESIGN_Harbour_Raid_And_Ship_Defence.md — OWNS attack boats without a crew, and a net that stops a hull (DESIGN, 2026-12-24)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS what is BELOW the surface: diving, the dry hull (the exception to §9f "a man under the surface swims"), sonar, torpedoes, sea mines (DESIGN, 2026-12-24)
  - DESIGN_Vehicles_In_Water.md — OWNS vehicles in water: fords and brooks on the vehicle mesh (R-3132) and amphibians (NV-14's "later", CE-3815) — reuses `HullFloat` for an amphibian afloat
  - DESIGN_Open_Sea_Navigation.md — OWNS open-sea SHIPS (deeper than the Ship class): no navmesh, a deep-water grid, berths as route waypoints (Moor); answers CE-3820
  - DESIGN_Swimmers_On_The_Navmesh.md — OWNS how a swimmer finds his way: the shore band in the infantry mesh, slow hulls carved, open sea by steering (replaces §9d's splice in the band)
  - ../airborne/DESIGN_Airborne_Insertion.md — §11 the same shape from the air: a squad's plan on its unit, the jump as its first task, then the ground tasks
  - ../../DESIGN_Terrain_OSM_Bridges.md — §9 OWNS bridge PIERS; its P-5 drops the boats' layer cells under any solid standing in the water
  - DESIGN_Fighting_Aboard.md — the Swift's walkable deck, manning its two guns, the boat-versus-boat duel
  - DESIGN_Small_Boat_Raids.md — OWNS the RAID scale of §10 (a small ship, RHIBs with one squad each, the gunboat's fire support, boat PATHS on the Naval layer) — the first build of §10
  - DESIGN_Vehicles_With_Decks.md — OWNS how a boat carries men / a jeep on a DECK and its ramp as a shaped opening (CE-13097 W5 detail; measured seams, leans D-1…D-5)
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 OWNS moving buildings (frames, decks, the carry, rooms in a frame, a frame in a frame) — a ship and a landing craft ARE framed buildings; this design adds what moves them on water
  - ../motion-models/DESIGN_Link_Traversal.md — OWNS ladders, climbs and ramps as links (LT-4 template ladders) — a swimmer climbs a ship's side ladder and a landing craft's ramp is a link through it
  - ../engineering/DESIGN_Bridge_Laying.md — OWNS laid / floating bridges and the "nothing swims in v1" rule (Q-3) this design retires (NV-1)
  - ../../DESIGN_Terrain_Import_UTM.md — OWNS the terrain import whose OSM water polygons become this design's water bodies
  - ../../DESIGN_Terrain_From_OSM.md — OWNS the OSM rules (§5.6, F-5); §3c here says what a stream line becomes (brook reaches)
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
| **NV-12** | ⛔ **SUPERSEDED `2026-12-22` by §10 NV-15** (boats created beside the ship per wave) — was: **ship to shore**: boats are carried aboard a ship (a frame in a frame, underground §7.9), LAUNCHED by lowering them to the water at a launch point and RECOVERED the reverse way; troops embark on the ship's deck | the nesting is designed | boats spawned beside the ship |
| **NV-13** | **behaviours**: `BoatCrew` (MoveBoat, Beach, PullBack, Launch, Recover) for the craft's crew; `AmphibiousLanding` — a play on `SquadManeuverRunner` (embark, run in, beach, disembark, assault); a man in the water picks the nearest way out (an EQS ask the muscle answers) | the runner and EQS exist | a scripted landing |
| **NV-14** | ⏭ **later**: river currents (a drift per water body, inside `NavalMotionModel`), a real sea-state wave spectrum, amphibious vehicles, swimmers' exhaustion; the IG's waves follow `SeaState` through the gateway | the user: currents later; waves need the function now, the spectrum later | — |

## 3a. W1 — the bed, the depth and the surface, as designed by the terrain lane *(CE-13092 / CE-13093, `2026-12-20`)*

🔒 User, `2026-12-20` (the two leans): *"go ahead with both leans"* — ① the bed is CARVED INTO THE GROUND HEIGHTS AT IMPORT, ② the test terrain
`coast` is SYNTHESIZED (CE-13104).

📐 **Measured first (the handoff's "measure first"):** inside every water polygon of `Stechovice` and `front-line` the ground sits ABOVE the water
level — mean 0.4…2.1 m, up to 29 m (the DEM is the water's surface, the level is the lowest bank − 0.15 m) ⇒ `level − ground` is negative
almost everywhere: there is NO depth, not even a wrong one. The drawn ground hides it (`TerrainWorldMesh` cuts the cells under water) and the
navmesh is baked from that cut mesh, so nothing walks there.

```mermaid
classDiagram
  class TerrainSurface { <<existing, extended>> Type · Polygon · +WaterKind · +WaterLevel · +WaterDepth · +WaterSlope }
  class TerrainWater { <<existing, extended>> Contains · LevelOf - the stored level, else the old bank rule · +At(p) · +LevelAt · +BedAt · +DepthAt }
  class WaterBed { <<NEW, shared - Fdp.Toolkits>> Defaults(kind) · DepthAt(kind, depth, slope, distanceToShore) }
  class WaterBedCarver { <<NEW - Hrot.Terrain.Import>> per water polygon: the level, a distance-to-shore raster, the posts lowered to the bed }
  class TerrainImporter { <<existing>> heights · roads · corridors · pads · +water bed · store · net · write }
  class TerrainFolderWriter { <<existing>> the water feature gets water, level (+ depth, slope when authored) }
  class WaterSurface { <<NEW, pure, shared - Fdp.Toolkits>> HeightAt(world, sea, x, y, t) · WaveAt(sea, depth, x, y, t) }
  class SeaState { <<NEW readonly struct>> height m · period s · from deg · Of(WeatherConditions) }
  class WeatherConditions { <<existing, APPENDED>> +WaveHeightM · +WavePeriodS · +WaveFromDeg }
  class EntityWeather { <<existing wire, APPENDED>> +WaveHeight · +WavePeriod · +WaveFrom - radians }
  TerrainImporter --> WaterBedCarver
  WaterBedCarver ..> WaterBed : the profile
  TerrainImporter --> TerrainFolderWriter
  TerrainWater ..> TerrainSurface
  TerrainWater ..> WaterBed : no - the bed IS the carved ground
  WaterSurface ..> TerrainWater : the still level, the depth
  WaterSurface ..> SeaState
  SeaState ..> WeatherConditions
  EntityWeather ..> WeatherConditions : the weather translators
```

*What the picture shows that prose hid: the bed has no runtime representation of its own — after the import it IS the ground (`GroundHeightAt`
inside the polygon), so every reader (movement, sight, the gateway, the editor) sees one bed; and the sea state rides the weather that already
replicates to every node, so the SimHost, the editor and the IG evaluate the same pure function.*

```mermaid
sequenceDiagram
  participant I as TerrainImporter
  participant C as WaterBedCarver
  participant B as WaterBed
  participant W as TerrainFolderWriter
  I->>I: heights, roads, corridors, pads (the final dry ground)
  I->>C: carve(posts, water polygons with kind / authored depth, slope, level)
  loop each water polygon
    C->>C: level = authored, else the lowest bank post - 0.15 m (the old rule, on the final ground)
    C->>C: distance to shore per post inside (a two-pass chamfer over the polygon's box)
    C->>B: depth(kind, depth, slope, distance)
    C->>C: post = min(post, level - depth) - a road post (a ford) is kept
  end
  C-->>I: the levels
  I->>W: the water features with water, level (+ depth, slope)
```

| rule | value / why |
|---|---|
| **the profile** | `depth(d) = min(maxDepth, slope × d)` — `d` the distance to the shore; a bank falls at `slope`, the middle is flat at `maxDepth` |
| **the defaults per kind** (`WaterBed.Defaults`) | river 1 : 3, max 3 m · lake 1 : 8, max 8 m · pond 1 : 3, max 1.5 m · sea 1 : 40 (a beach), max 30 m · unknown = river. ⭐ An input feature's `depth` / `slope` override them (the coast's ford, its deep reach) |
| **the level** | an input feature's `level` (the sea: its sea level), else the CE-11074 rule — the lowest bank post − 0.15 m — taken ONCE at import, on the final ground BEFORE the carve, and stored; `TerrainWater.LevelOf` reads the stored level (the old computation stays for a world file that has none) |
| ⭐ **wet or bank** (CE-5069, unreal-ig) | OSM's area is often WIDER than the wet water (the bank up to a road inside it) and the DEM's water surface stands 0.2…1.1 m above the level (📐 Štěchovice). A post is WET when it stands at most the body's threshold above the level — the interior's (≥ 25 m in) p90 + 0.3 m, or a narrow body's median + 0.5 m, clamped 0.5…2 m; the sea (⭐ CE-5104): a post above the level is an ISLAND — never carved, and cut out of the sea's polygon (`SeaIslands`); a post deeper than level − 0.5 m is real BATHYMETRY — kept; only a post the DEM shows AT the surface takes the profile (⛔ SUPERSEDES "the sea: every post"). Only wet posts get the bed (its distance measured from the bank or the edge); a BANK post is cut, never raised, to a 1 : 1 slope up from the nearest wet post. ⛔ Carving every post inside made a 4–5 m wall along the Vltava's west bank |
| ⭐ **no step at the edge** (CE-5069) | no post inside falls steeper than 1 : 1 below the ground just OUTSIDE the polygon (the outside is never carved) — a lake whose level sits at its lowest rim no longer gets a 1–2 m vertical step round the rest of it |
| ⭐ **one water, one body** (CE-5069) | bodies whose polygons overlap (> 1 m²) are UNIONED before any level is taken (the largest's kind and authored values); when the union is not one simple ring, the largest keeps its shape, the others lose the overlap, and all share the largest's LEVEL. 📐 Štěchovice: the Vltava's reservoir area, riverbank area and lower lake are one level, 198.51 m (were two sheets 22 cm apart) |
| **a road crossing water** | its locked posts are not carved — a ford; a bridged edge is not levelled (G-22), so the bed runs under a bridge |
| **a bridge over the bed** (CE-12038, `2026-12-22`) | the OSM deck's parts are built AFTER the carve: their corners are stored as ground + above, so `above` is measured on the CARVED ground — measured before it, the deck sagged by the bed's depth mid-river (📄 [DESIGN_Terrain_OSM_Bridges §3.2](../../DESIGN_Terrain_OSM_Bridges.md)); importer revision 9 |
| **the kind at runtime** | the world feature's `water` (`river` · `lake` · `pond` · `sea`); a file without it falls back to the label's first word (`"river 3"`) |
| **the progress** | the carve reports per row (the CE-5066 lesson: a load's import must move the count) |
| **⚠ cost** | the importer's `Revision` moves ⇒ every imported terrain re-imports on its next use (Stechovice ~4 min, once) |
| **the waves** (`WaterSurface`) | still level + `Σ aᵢ sin(kᵢ (dᵢ·p) − ωᵢ t + φᵢ)` — three trains (from + 180°, ±25°), periods `T`, `0.75 T`, `1.3 T`, amplitudes `0.6 / 0.25 / 0.15 × H/2`, deep-water `k = ω² / g`; only on `sea` and `lake`; damped to 0 in the last 3 m of depth (a wave dies on a beach); sea state 0 ⇒ the still level exactly |
| **the boats' layer** (NV-8, as built) | `NavLayerMask.Naval` is baked from the WATER's SURFACE (`WaterTileTriangles`: a 2 m grid, each wet cell a quad at its body's level, kept where the depth ≥ `RecastNavmeshFactory.NavalDraughtM`, 1 m), never from the ground (which cuts the water out); the factory bakes it whenever the world has water. ONE draught class for now (patrol boats, landing craft) — a deeper hull checks `TerrainWater.DepthAt` itself, and beaching (NV-9) runs the last metres off the mesh; ⏭ more classes need more `NavLayerMask` bits (an IDL enum on the wire) | ⭐ **SUPERSEDED `2026-12-22` by §9g (CE-13128): two draught classes — `Naval` ≥ 1.5 m and `Ship` ≥ 4 m, eroded by half a beam (2.5 / 6 m), a 1.5 m step between bodies.**
| **the sea from OSM** (NV-7, as built) | `CoastlineRules`: `natural=coastline` ways chained end to start (node ids), clipped to the area, each piece closed along the edge CLOCKWISE (OSM: the land on the LEFT ⇒ the sea on the right), closed coastline rings inside = islands cut out; the sea is a `sea` water body (level 0 m) like any other |

## 3b. The coastal test terrain `coast` — synthesized *(CE-13104, terrain, `2026-12-20`)*

🔒 User, `2026-12-20`: *"creating a terrain that contains the sea, the shore, and the river flowing into the sea. Where we can test all the stuff"* ·
the lean approved: *"go ahead with both leans"* — SYNTHESIZED (a real coast's DEM has no bathymetry, and every feature must sit where the §8
scenarios need it). ⭐ A real coast can follow as a second terrain once the OSM `natural=coastline` assembly lands (CE-13092's next step).

```mermaid
graph TD
  G["CoastSynth - Hrot.Terrain.Synth (a designed layout, no seed)"] --> W["the shared writers: HeightsWriter · GeoJsonWriter · TreesCsv · SumoWriter + netconvert · Manifest"]
  W --> S["assets/terrain-input/coast (committed, 4 MB)"]
  S --> I["TerrainImporter on first use - the bed carved (CE-13092)"]
  I --> T["assets/terrain/coast - the world every node loads"]
  T --> R["CoastTerrainTests - every feature measured through the real importer"]
```

*What it shows: `coast` is an ordinary input set — the same files a real import reads, through the same writers — so nothing downstream knows it
is synthetic; the generator is the source (`hrot-terrain-synth --preset coast --out assets/terrain-input/coast`).*

| feature (input frame, the set spans ±1000 m) | the numbers (`CoastSynth` constants) | for (§8) |
|---|---|---|
| the SEA, south | level 0 m; one `sea` body | everything afloat |
| a SANDY BEACH, west | shore near y −300; land 1 : 25 up from 0.4 m; the bed 1 : 40 (≈ 1 m deep 40 m out) | `nv-landing-craft-beach`, `nv-ship-to-shore` |
| a ROCKY SHORE, east | a cliff to 16 m within 17 m; the bed −2 m at once, falling to 25 m | `nv-boat-aground`, a man climbing out |
| a QUAY, x 450…600 | its wall along y −180; the apron 2 m up; 4.5 m of water at its foot, the bed beyond deepening as along the rest of the shore (`2026-12-24`, CE-5104 — it was capped at 8 m out to the map edge, a strip the old sea carve hid and a carrier could not cross); the LADDER spot (525, −180) facing south — ⏳ a template / placed ladder once link traversal's LT-4 is built (CE-3720…) | `nv-ladder-aboard`, a moored boat |
| a RIVER into the sea | 30 m wide in a flat valley (floor 1.2 m, banks 1 : 4 beyond 20 m); its water at sea level (an estuary); a DEEP reach (the river's 3 m), a FORD between y −120 and −90 (an authored 0.6 m), the upper river | `nv-boat-river`, `nv-swim-to-bank`, wading |
| ROADS | a tertiary road behind the beach (y −150, west of the river), a lane down to the beach, a lane to the quay | vehicles ashore |
| trees | lone trees on a lattice on the hills | cover, looks |
| ⚠ the river's MOUTH | where the river meets the sea, both bodies' beds rise to their shores ⇒ a shallow BAR at the mouth (a real river has one) | ✅ `nv-boat-aground` can use it; ⚠ a boat entering the river must cross it |
| the COVE, east of the quay (CE-13123; behaviors, reviewed by terrain `2026-12-23`) | a spit (x 620–900), a basin, a headland (x ≥ 950) and a dog-leg passage (x 900–950): the gunboat's firing-pass ground (Small Boat Raids SR-10). **Property:** a man at `CoveTarget`, even standing, is seen from no water 300 m or more away, and is seen from the basin; a small craft paths in from the open sea. The spit's root runs on up into the cliff (without it a notch at the shoreline showed him 532 m west). Rails: `CoastTerrainTests.CE13123_TheCovesBack_IsSeenFromNoWater300mAway_OnlyFromInTheCove`, `…CE13123_ASmallCraft_PathsFromTheOpenSea_ThroughThePassage_IntoTheCove`. ⚠ Gotcha: a point given to the station EQS UNDER the ground makes the sight trace ignore the line — every station then looks clear | `sr-gun-run` |

## 3c. Brooks — streams imported as REACHES with drivable banks *(CE-5105, terrain, `2026-12-24` — V-5 of [DESIGN_Vehicles_In_Water](DESIGN_Vehicles_In_Water.md))*

🔒 User, `2026-12-24` (R-3132): *"smaller stuff like brooks shoudl be fordable for vehicles capable of that."* · (CE-3839) *"agreed, record it and
continue fording. and tell terrain lane to check for brook imports."* · the ask: [NOTE_Backend_To_Terrain_Brook_Import](../../blueprints/batches/NOTE_Backend_To_Terrain_Brook_Import.md).

**INVENTORY** *(grep + graph `2026-12-24` — ⚠ `check_index_coverage` is not available through the CLI, so absence claims are "not found by these queries + grep")*

| query | found |
|---|---|
| grep `waterway` over `*.cs` | `WaterRules.Apply` (`Hrot.Terrain.Osm/Rules/AreaRules.cs:119-159`): water POLYGONS; `waterway=river\|canal` LINES buffered (10 / 8 m); ⛔ **`stream` / `ditch` / `drain` dropped** — no terrain holds a brook (confirms VW-7a) |
| grep `class WaterBedCarver`, `WaterBed` | the carve (`Hrot.Terrain.Import/WaterBedCarver.cs`): ONE still level per body (authored, else lowest ring vertex − 0.15 m), the bed `WaterBed.DepthAt`, the bank cut at a FIXED `BankSlope = 1` (1 : 1, `:36`, used `:184` and `:187`); kinds `river / lake / pond / sea` (`Fdp.Toolkits/Terrain/WaterBed.cs:14`), an unknown kind written as no kind (`TerrainFolderWriter.cs:86`) |
| grep `WaterKind` readers | `WaterSurface.cs:109` (waves on sea / lake only) — no other reader keys on the kind |
| grep `Corridors` | the importer's road corridors (`Hrot.Terrain.Import/Corridors.cs`): every on-ground net edge → a corridor (half the lanes + the shoulder); OffGround (a bridge / tunnel) skipped; `roadLock` keeps a road post out of the carve |
| the coast | `CoastSynth.Water()` (`Hrot.Terrain.Synth/CoastSynth.cs:152`) authors its bodies; the tertiary road at y −150 from x −990 to −580 (`:297`); landing scenarios use the beach at x −700 |
| backend's V-0b (an authored per-body bank in the carver) | ⏳ NOT built (`3f45149c09` only decided it) ⇒ this section builds that ONE seam; V-0b then authors a value |
| graph `search_graph name_pattern .*(Water\|Brook\|Culvert\|Corridor).* label Class` (36, production subset) | `WaterRules` · `WaterBed` · `WaterBedCarver` / `WorldWater` · `TerrainWater` · `WaterSurface` · `WaterField` (synth) · `WaterCrossing` (backend V-1, the rule half) · `BandWater` / `WaterTileTriangles` (Recast) · `Corridors` / `RoadCorridor(s)` / `CorridorReport` · `OnWaterTest`, `WaterFallSystem` — ⭐ no brook / stream / culvert mechanism existed (`BrookReaches`, `BrookCulverts` in the list are this build's) |
| graph `search_code waterway` (27 matches) | `WaterRules.Apply` / `Brooks`, `OverpassSource.BuildQuery` (fetches `waterway`) and tests only |

```mermaid
classDiagram
  class BrookReaches { <<NEW, pure - Hrot.Terrain.InputSet>> +ReachMetres 20 · +Split(line, width) rings - butt-ended pieces, the cuts off the vertices }
  class WaterRules { <<existing, extended - Hrot.Terrain.Osm>> +stream / ditch / drain LINES → BrookReaches, kind stream, width tag else 3 / 1.5 / 1.5 m · ⛔ tunnel=culvert skipped · each reach its OWN area, never unioned }
  class CoastSynth { <<existing, extended>> +one brook, x −900, 5 m, 0.4 m deep, across the tertiary road }
  class AreaFeature { <<existing, extended>> Depth · Slope · Level · +Bank }
  class WaterBed { <<existing, extended - Fdp.Toolkits>> +Stream · Defaults(stream) 0.5 m, 1 : 3 · +BankOf(kind) - stream 1 : 3, else 1 : 1 }
  class WorldWater { <<existing, extended>> Ring · Kind · Level · Depth · Slope · +Bank }
  class BrookCulverts { <<NEW - Hrot.Terrain.Import>> +Cut(water, road outlines) - a stream body minus every on-ground road corridor }
  class WaterBedCarver { <<existing, extended>> the bank cut at the BODY's bank, not the fixed 1 : 1 }
  class Corridors { <<existing, extended>> +Outlines(net) - on-ground corridor polygons, the corridors' own line and half }
  WaterRules ..> BrookReaches
  CoastSynth ..> BrookReaches
  BrookReaches ..> AreaFeature : rings, kind stream
  BrookCulverts ..> Corridors : Outlines
  WaterBedCarver ..> WaterBed : DepthAt · BankOf
  WaterBedCarver ..> WorldWater
```

*What the picture shows that prose hid: ONE splitter for both producers of an input set (the OSM import and the synth), and ONE bank seam in the carver that
backend's V-0b (the coast ford's authored gentler bank) reuses instead of adding a second — the reach split itself needs no change to the carver, whose
CE-13127 rule already lets water continue across an edge two bodies share.*

```mermaid
sequenceDiagram
  participant O as WaterRules (OSM) / CoastSynth
  participant R as BrookReaches
  participant S as input set (water.geojson)
  participant I as TerrainImporter
  participant U as BrookCulverts
  participant C as WaterBedCarver
  O->>R: a stream line, its width
  R-->>O: reach rings, ~20 m each, butt ends shared
  O->>S: one area per reach: kind stream (+ depth / bank when authored)
  I->>I: heights, roads (corridors, roadLock), pads
  I->>U: the water bodies, the on-ground road outlines
  U-->>I: each stream body minus the roads (a culvert: the road stays dry)
  I->>C: carve
  loop each body (a reach is a body)
    C->>C: level = its lowest ring vertex − 0.15 m (a reach's own)
    C->>C: bed = level − WaterBed.DepthAt(stream: 0.5 m, 1 : 3)
    C->>C: bank cut at the body's bank (stream 1 : 3 - drivable)
  end
```

*What the picture shows that prose hid: a stream runs DOWNHILL while a body has ONE still level — so the split into reaches is what lets a brook
exist along its whole length; and the culvert cut happens where the road net is known (the importer), not in the OSM rule, which has no roads yet.*

```mermaid
graph TD
  OSM["hrot-terrain-osm (WaterRules)"] -->|once, at the OSM import| SET["input set water.geojson"]
  SYN["hrot-terrain-synth --preset coast"] -->|once, regenerated + committed| SET
  SET -->|TerrainImporter.ImportAsync - at load when the input changed| CUT["BrookCulverts.Cut"]
  CUT --> CARVE["WaterBedCarver.Carve"]
  CARVE --> WORLD["world: carved ground + one water feature per reach"]
  WORLD -.->|backend V-2: WaterBodies at load, reach groups| VW7["VW-7 brook test: width < 8 m, depth ≤ 0.75 m"]
```

*What the picture shows that prose hid: nothing here runs per frame — every step is import-time; the runtime reader of a brook is backend's
`WaterBodies` (V-2, not built), which groups touching reaches back into one brook (VW-7).*

| decision | value | why |
|---|---|---|
| **B-1** a brook is a chain of **reaches**, each its own water body — ⛔ ~~20 m~~ ⭐ **7 m** (CE-5106, measured §3c.2) | `BrookReaches.ReachMetres = 7` | one body = one still level; a reach on a slope s drops 20·s — fully WET while that stays within the narrow-body wet threshold (median + 0.5 m ⇒ ≤ ~1 m, slopes to ~5 %). VW-7 measures width and depth over the touching group, so the split is invisible to the brook test |
| **B-2** reaches meet on a SHARED edge: cut on a segment ≥ the width from any vertex (square to it), ⭐ or (CE-5106) ON a vertex along its bisector where the mitre is not clamped — cuts ≥ the width apart | — | an overlap > 1 m² would make `Merge` union them back into one level (CE-5069); a shared edge keeps them apart and CE-13127 lets the water continue across it |
| **B-3** kind `stream`: default 0.5 m deep, ⛔ ~~bed 1 : 3; bank 1 : 3~~ ⭐ **bed and bank 1 : 5** (CE-5108, §3c.3) | `WaterBed.StreamBank` → `Defaults` / `BankOf` | ⛔ 1 : 3 (18° nominal) bakes at 19.8–21° on the 1 m grid — over the vehicle navmesh's 20° — so no vehicle crossed (backend CE-3854); 1 : 5 ≈ 11°. Every other kind keeps 1 : 1 (CE-3839: the river banks stay) |
| **B-4** an AUTHORED bank per body (`bank` in the input set) | `AreaFeature.Bank`, `WorldWater.Bank` | the one seam V-0b needs for the coast ford — built once, here |
| **B-5** a brook never crosses a road: the on-ground road corridors are cut out of every stream body | `BrookCulverts.Cut` | OSM rarely tags the culvert at a crossing; a brook polygon over a road would make every car route along it a ford (VW-13). A road on a bridge (OffGround) is not cut — the brook runs under it |
| **B-6** OSM: `stream` 3 m, `ditch` / `drain` 1.5 m (`width` tag wins); `tunnel=*` pieces skipped | — | the note's defaults; a piped stretch is underground |
| **B-7** no importer version bump | — | only an input set that HOLDS a stream body imports differently, and that input set's own change (coast's manifest) already re-imports it |

**Rejected** — one long body per stream: its level is its lowest point, so all but the last metres stand above it, dry · a per-post brook level (a
sloped surface): every water reader assumes one still level per body (`TerrainWater`, `WaterSurface`, the boats) · cutting culverts in the OSM rule:
the roads are not built yet there · a Clipper buffer in the synth: `Hrot.Terrain.Synth` references no Clipper; the splitter is plain geometry.

**Known limits** — a brook steeper than ~5 % has dry patches at each reach's upper end (a carved channel, no water); a stream crossing a road
that is NOT in the net (a track OSM did not route) is not cut; existing OSM input sets (`Stechovice`, `front-line`, `village-street`) gain brooks only
when their OSM import is run again.

**Acceptance (rails, terrain's)** — `BrookReaches`: reach lengths, shared ends, no overlap > 1 m²; `WaterRules`: a stream line → stream reaches, a
culvert piece dropped, a ditch 1.5 m; the carver: a stream body's bank never steeper than 1 : 3, a river's still 1 : 1, an authored bank wins;
`BrookCulverts`: a stream across a road is split, the road posts dry; `CoastTerrainTests`: coast's brook imports as `stream` reaches, ≤ 8 m wide and
≤ 0.75 m deep (VW-7), water both sides of the road and none on it.

### 3c.1 ✅ AS BUILT `2026-12-24` (CE-5105, `8e6a9ee318` + `f3b7d77d69`) — what matched and what the build measured

| design | as built |
|---|---|
| `BrookReaches` (InputSet, pure) | ✅ as drawn: cuts ≥ the width from any vertex and ≥ the width apart, butt ends shared, mitres clamped at 2 half-widths, a leftover < 10 m joins the reach before |
| `WaterRules` | ✅ `stream` 3 m, `ditch` / `drain` 1.5 m (`width` wins), `tunnel` ≠ `no` dropped; each reach cleaned by a one-ring union, ≥ 4 m², NEVER unioned with another (the OSM fixture's stream now makes 6 reaches — two `PipelineTests` counts moved 2 → 8 for exactly that) |
| `WaterBed.Stream`, `BankOf` | ✅; ⚠ deviation: `WaterBedCarver.BankSlope` is gone — the one default is `WaterBed.DefaultBank` (1), the same value for every other kind |
| `WorldWater.Bank`, `AreaFeature.Bank` (`bank` in `water.geojson`) | ✅ the seam backend's V-0b authors for the coast ford |
| `BrookCulverts.Cut` + `Corridors.Outlines` | ✅ on-ground corridors grown by half the lanes + the shoulder + 0.5 m, round ends; `ImportReport.BrookCulverts` counts the cut bodies |
| the coast brook | ⚠ RE-ROUTED: the straight line at x −900 held water on only 66 % (its middle falls 11–13 %). ⭐ `CoastSynth.BrookLine()`: 340 m, 5 m wide, 0.4 m deep, 17 reaches — from (−800, −126) just north of the road, across it at a slant near x −840 (the ground north of the road falls 10–12 %: no straight-south line works), an S down the western beach slope to (−968, −213) and back, ending at (−848, the shore + 10 m); every point at x ≤ −800, clear of the landing beach (x −700). 📐 water over 93.7 % of its length off the road (269 / 287 m), the largest 20 m drop 0.66 m, never rising downstream. ⚠ only ~30 m of it lies north of the road |

⛔ **B-1's "~5 %" was too optimistic — measured** *(at 20 m reaches; ⭐ fixed by §3c.2)*. A reach has ONE still level (its lowest ring vertex − 0.15 m), and a 5 m brook's banks cut only ~0.85 m deep at 1 : 3 — so a reach stays wet only while it drops ≲ 0.5 m: **≲ 2.5 % at 20 m reaches**. Routes that met the design's own "≤ 0.8 m per 20 m" held water on only 75–89 %. ⇒ on hilly OSM terrain (Štěchovice's side valleys) an imported brook is a carved channel with water in its flatter stretches. The lever is the reach length (CE-5106).

**Rails** *(all red-proved by one mutation each)* — `BrookReachesTests` (lengths, the leftover rule, shared cut edges, no overlap, cuts off the vertices) · `AreaRulesTests.CE5105_*` (stream → reaches, a tunnel dropped, a ditch 1.5 m, a width tag) · `WaterBedImportTests.CE5105_*` (a stream's banks ≤ 1 : 3, a river's still 1 : 1, an authored bank wins, a stream across a road split and the road posts dry) · `CoastTerrainTests` (the brook imports as `stream`, ≤ 8 m wide away from its bends, ≤ 0.75 m deep, ≥ 90 % wet off the road, water both sides of the road, none on it, clear of x −700).
**Gates** — `Hrot.Terrain.InputSet.Tests` 22/0/0 · `Hrot.Terrain.Osm.Tests` 136/0/1 · `Hrot.Terrain.Import.Tests` 118/0/0 · `Hrot.Tools.TerrainSynth.Tests` 88/0/0 · `Fdp.Toolkits.Tests` `~Terrain` 968/2/0 — both reds (`CE11120_…("Stechovice")`, `CE3754_ABusWindow_…`) red on the base `c37e3275b1` in a clean worktree.
**Not done** — `Stechovice`, `front-line`, `village-street` keep their input sets until their OSM import is re-run (Overpass); a densely-digitised OSM stream (nodes closer than twice its width) gets long reaches, so more of it is dry — not measured on real data.

### 3c.2 ✅ AS BUILT `2026-12-24` (CE-5106, `1949e9899b`) — 7 m reaches, cuts on gentle vertices

📐 **Measured** on coast through the real importer (a 5 m brook, off the road band, carved water ≥ 0.1 m; Overpass was not reachable here, so the
hillside test line stands in for Štěchovice's side valleys):

| route | 20 m | 10 m | 9 m | 8 m | ⭐ 7 m |
|---|---|---|---|---|---|
| the old straight line, x −900 (up to 13 %) — wet · bodies | 65.6 % · 21 | 83.7 % · 41 | 86.5 % · 45 | 90.6 % · 50 | **95.2 % · 58** |
| `BrookLine()` (the coast brook) — wet · bodies | 93.4 % · 16 | 95.1 % · 30 | 95.1 % · 33 | 97.2 % · 37 | **96.9 % · 42** |

Import time unchanged (0.38–0.49 s at every length). ⇒ ⭐ **7 m**: the shortest of the lengths that keeps the 13 % hillside line ≥ 85 % wet — a reach
holds water to ~7 % — at ~2.8× the bodies of 20 m (water lookups are spatially binned). ⭐ **Vertex cuts**: a densely-digitised OSM line (a node
every 2 m) used to get no cut at all (a mid-segment cut needs a segment ≥ twice the width); it is now cut on its vertices along the bisector — both
reaches take the mitre points, so they share the edge exactly; a sharp vertex (a clamped mitre) is never cut on.
**Rails** — `BrookReachesTests`: a 2 m-node line is cut into reaches; vertex-cut reaches share their edge, no overlap; a sharp vertex is never cut —
red with the vertex cuts removed. OSM counts moved with the length (a 200 m stream 10 → 29 reaches). `CoastTerrainTests`' ≥ 90 % rail: at 7 m even the
old route passes, so its red-proof is now a 60 m reach (178 / 287 m). **Gates** — InputSet 34/0/0 · Osm 136/0/1 · Import 125/1/0 (the red,
`SparseTerrainFixtureTests.CE5095_TheLandMiniSet_…` "1 bridge, got 0", is red on the base `6b4b0c784a` in a clean worktree — likely no netconvert
on this machine, not verified) · TerrainSynth 88/0/0. Coast's input set regenerated: only `water.geojson` + manifest; the 7 non-stream bodies
identical, the brook 17 → 47 reaches.
**Still open** — the real Štěchovice measurement (needs Overpass); a brook steeper than ~7 % still has dry patches.

### 3c.3 ✅ AS BUILT `2026-12-24` (CE-5108) — the stream's banks 1 : 5, so vehicles cross

📐 **Backend measured it** (CE-3854, NOTE_Backend_To_Terrain_Brook_Banks_Vs_The_Vehicle_Grade): a 1 : 3 bank, 18.4° nominal, bakes at **19.8–21°** on the 1 m grid where
the brook runs ~18° off the grid — over `VehicleGrade.WheeledLayerDegrees` (20°), so the vehicle layer erodes the brook shut and `vf-tank-brook-car-round` sticks on the
banks; 1 : 4 still leaves one bank gapped; **1 : 5 is continuous** (tank and pickup plan straight across). ⇒ R-3132 (a brook its depth allows is crossed without an order)
needs 1 : 5. ⛔ Raising the vehicles' 20° was rejected by backend (every vehicle's path everywhere).
📐 **The water it costs**, coast's brook through the importer (7 m reaches, CE-5106): 1 : 3 **97 %** wet · 1 : 4 94 % · **1 : 5 87 %** · 1 : 6 72 %; the short north arm
(10–12 % slope) keeps ~6 m of water at 1 : 5 (22 m at 1 : 3). ⇒ ⭐ **1 : 5**: a crossable brook with a few dry patches on the steep arm beats a wet brook no vehicle can cross.
**Rails** — `WaterBedImportTests` (a stream's bank never steeper than `WaterBed.StreamBank`; red-proved: `BankOf` back at 1 : 3 ⇒ red) · `CoastTerrainTests.CE5105_…` now
asks ≥ 85 % wet and ≥ 4 m north of the road (it measured 87 % / 6 m). The vehicle crossing itself is backend's `vf-tank-brook-car-round` (backend re-runs it on this change).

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

## 9a. AS BUILT — W2 part 1: the four boat TYPES (CE-13094, backend `2026-12-21`)

🔒 User, `2026-12-21`: *"pls check unreal-ig branch for description of boat models available and add them to HROT's TKB including their weapons. also the landing
craft needs movable ramp so we might need some flag saying the ramp should open; the same might be useful for APC to open their ramp/door."*
⭐ The numbers are unreal-ig's kits ([NOTE_UnrealIg_To_Backend_Boat_Models](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Boat_Models.md)), so HROT and the picture agree.

| type | id · DIS (SISO surface table, read from open-dis7's generated source) | what |
|---|---|---|
| Swift boat (PCF) | 124 · 1.3.225.**7** (Light/Patrol Craft) | crew 3; seat 1's twin .50 in the tub (yaw ±150° from the bow) and seat 2's .50 aft (±150° from astern = 30°…330°) — **M2 weapon-system stations operated by their gunner seats**, the UH-60 door-gun pattern (one M2 stands for the twin mount ⚠) |
| CB90 | 125 · 1.3.**205** (Sweden).7 | driver + commander enclosed; **turret 0** (ring −0.99 / 1.51, all round, −5…85°) with a 120 mm mortar mount (AMOS-like, the library's 120 mm HE, ⚠ magazine / reload design values) — the M109's pattern |
| Landing craft (LCM) | 126 · 1.3.225.**11** (Landing Craft) | coxswain + **11 troops** standing in the well (⚠ the passenger buffer holds 12 — the IG offers 24, the LCM carries ~60: widening is a recorded-state change, asked in DECISIONS_Backend) · **the BOW RAMP = a `Ramp` opening** (below) |
| Speedboat | 127 · 1.3.0.**84**.1 (Private Motorboat · small) | driver + 4 seated; Neutral |

| | as built |
|---|---|
| the frame | reference point = the centre in plan AT THE WATER LINE (the IG's origin; `ReferencePointKind.GroundCentre` with the water line as its "ground"); the hull box from the draft to the top; the IG's Y negated (its Y is starboard, HROT's is left) |
| locomotion | `Surface` (the naval domain) — ⛔ no ground physics. ⛔ SUPERSEDED by part 2 (§9b): `NedTkbBuilder.WithHull` states the class AND `Gen.Hull`, and `NavalMotionModel` moves it |
| ⭐ **the ramp flag — NOT new** | the vehicle OPENINGS (CE-4670, `VehicleOpenings` + `Gen.Openings`, replicated as `dtVehicleOpenings` 243, progress 0…1) already carry a `Ramp` kind: the landing craft declares opening 0 `Ramp` (passengers, 8 s ⚠, socket `Ramp`); 📐 the **APC already has one** — the `Afv` body profile's opening 1 `Ramp` (passengers) in `bodies.json`. Opened by a passenger boarding / leaving, or an `OpeningRequestEvent` (5018). ⇒ ⛔ no `ArticulationKind.Ramp`, no new state |
| sound / armour | ⚠ design values; a boat's motor is heard as the `WheeledEngine` class (600 m; the speedboat 400 m) — no boat sound class exists |
| picker | a **Boats** group (`assets/thumbnails/groups.json`, mask `1.3`) — before, they fell into Other |
| rails | `NedTkbBuilderCombatTests.CE13094_*` (red-proved: the ramp not added ⇒ red); the indirect-fire rail's list gains the CB90 |
| ✅ part 2 | `NavalMotionModel` + `HullFloat` — §9b (`HullState` deferred there, with the reason) |

## 9b. AS BUILT — W2 part 2: the boats MOVE and FLOAT (CE-13094, backend `2026-12-21`)

```mermaid
classDiagram
  class IMotionModel { <<existing, MD-C>> Autonomous · Manual }
  class MotionModelTable { <<existing>> +Surface row }
  class MotionFrame { <<existing ref struct>> +Water TerrainWorld · +Sea SeaState · +Time }
  class NavalMotionSystem { <<NEW, PostSimulation, owned SimTransform>> }
  class NavalMotionModule { <<NEW>> beside Ground and Air }
  class NavalMotionModel { <<NEW IMotionModel, Surface>> rudder · accel · arrive · aground }
  class HullFloat { <<NEW static, pure>> Place - 4 samples - z, pitch, roll }
  class WaterSurface { <<existing, terrain CE-13093>> HeightAt }
  class TerrainWater { <<existing>> Contains · DepthAt }
  class HullParamsDto { <<NEW TKB Gen.Hull>> speed · turn · accel · draught }
  class HullTkbTranslator { <<NEW>> NavigationIntent + NavigationStatus }
  class HrotOwnershipGroups { <<existing>> HasKinematics +Gen.Hull }
  IMotionModel <|.. NavalMotionModel
  MotionModelTable ..> NavalMotionModel
  NavalMotionModule --> NavalMotionSystem
  NavalMotionSystem ..> MotionModelTable
  NavalMotionSystem ..> MotionFrame
  NavalMotionModel ..> HullFloat : every tick
  NavalMotionModel ..> TerrainWater : bow depth vs draught
  HullFloat ..> WaterSurface
  NavalMotionModel ..> HullParamsDto : from the TKB
  HullTkbTranslator ..> HullParamsDto
  HrotOwnershipGroups ..> HullParamsDto : the Muscle owns the position
```

*What it shows that prose hid: the boat is ONE new model behind the existing seam — the module, the table row and the frame are the air domain's shape,
so a behaviour's `MoveTo` and an operator's `ManualDrive` reach a boat unchanged; nothing is added to the wire except one appended phase value.*

```mermaid
graph TD
  P["SimHostCoreLogicPack (SimHost, the editor's Muscle)"] -->|registers| NM["NavalMotionModule"]
  NM --> NS["NavalMotionSystem - PostSimulation, after the air module, every advancing tick"]
  NS -->|"each owned Surface body"| MD["NavalMotionModel"]
  B["Brain: MoveTo / Order.Move"] -->|"NavigationIntent (replicated)"| NS
  MD -->|"NavigationStatus: Arrived / FailedBlocked + Aground"| B
```

*Who calls it each frame: the Muscle pack — the SimHost on a cluster, the editor's Muscle alone. Gated `WithOwned<SimTransform>`, so on a split cluster
only the node owning the boat's position (the one Muscle role, R-3005 — `Gen.Hull` joins `HasKinematics`) moves it.*

| design said | built | why |
|---|---|---|
| `HullState` — a NEW unmanaged, recorded component (Afloat · Aground · Beached · Flooding · OnTheBed) | ⏭ **not yet**: aground is reported on the existing `NavigationStatus` — `FailedBlocked` + a new appended `NavigationPhase.Aground` (12) | 📐 the production component-id space is FULL (0–495: the free-id scan of every lane found no id, `2026-12-21`) — ⚠ re-measured the same day on `backend` (CE-13044): `ComponentIdCatalogueTests` prints **26 FREE** (8, 15–19, 97–102, 242, 243, 245–250, 252–255, 280, 458); check them on every lane before taking one; aground needs no state the status cannot carry until BEACHING (W5) and SINKING (W4) do — they decide the id (or widen the space) |
| `NavalMotionModel` parameters | the TKB's `Gen.Hull` (`HullParamsDto`: top speed, rudder rate, acceleration, draught) + the body's length / beam, **read from the template** each tick — no params component | the same id shortage; the template read is allocation-free (rail) |
| NV-8 "goes only where depth ≥ draught (the `Naval` navmesh layer)" | ✅ the **bow** (half a length ahead, astern when going astern) and the centre must float (`TerrainWater` depth ≥ draught); otherwise the boat stops — AGROUND, the order fails blocked. ⏭ **No path**: a boat steers STRAIGHT at its point (a rudder-limited turn) — the Naval-layer path is the next slice | the stop is the contact NV-9's beaching reuses; a path needs the layer baked per draught class (terrain CE-13092's step) |
| NV-5 `HullFloat` | ✅ bow / stern / port / starboard of `WaterSurface.HeightAt` ⇒ z (the mean), pitch, roll; a sample over dry land takes the centre's water | — |
| turning | the rudder rate falls below 2 m/s (no turning on the spot); the speed eases at the type's acceleration and brakes for the point (√(2·a·d)); default arrival 12 m | ⚠ design values |
| the manual drive | `Forward` = throttle (astern to −0.3), `Yaw` = rudder | the station's scheme for a boat is ui's (not built) |
| boat values | Swift 13 m/s · 12°/s; CB90 20 m/s · 25°/s; LCM 5 m/s · 8°/s; speedboat 18 m/s · 30°/s; draughts = the IG kits' | ⚠ design values |

✅ Rails: `NavalMotionTests` (sails to its point at its rudder's rate and arrives on the water line · ordered onto land stops aground at the shore · rides a 2 m
sea, pitching and rolling · a steady frame allocates nothing · the table row) · `HrotOwnershipGroupsTests.CE13094_*` (the Muscle owns a boat) ·
`NedTkbBuilderCombatTests.CE13094_*` (each boat's hull, its draught = the body's) · `SimHostCoreLogicPackTests` (the module is in the pack).

## 9c. AS BUILT — W3 part 1: a man out of his depth SWIMS, up to it he WADES (CE-13095, backend `2026-12-21`)

🔒 User, `2026-12-21`: *"read unreal-ig notes and add swimming support for the soldiers"* · *"When soldier jumps out of a boat landing on the shore he should not
switch to swimming when the depth is low. You should be wading. To the beach. Same when he is swimming to the beach. He should stand up when the depth allows
for it and be wading."* · unreal-ig asked ([NOTE](https://github.com/pjanec/HROT/blob/unreal-ig/docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Swimming_And_Boats.md)):
the swim on `PersonState`, z = the water's surface, wading = nothing new.

```mermaid
stateDiagram-v2
  [*] --> Walking
  Walking --> Wading : depth over 0.5 m (from a boat, or walking in where he may)
  Wading --> Swimming : depth over 1.2 m
  Swimming --> Wading : depth 1.2 m or less - he stands up
  Wading --> Walking : depth 0.5 m or less
```

*What it shows: ONE depth rule (`Swim`) decides the three ways a man moves in water, in both directions — so a man off a beached craft wades ashore and a
swimmer stands up as soon as he can, with no extra state.*

| | as built |
|---|---|
| the rule | `Fdp.Toolkit.Terrain.Swim`: depth (`TerrainWater.DepthAt`) > **1.2 m** ⇒ swims; > **0.5 m** ⇒ wades; else walks |
| where | the walker's step (`CarKinematicsSystem.FinishMove` — AI and possessed alike): a swimmer's step ≤ **0.7 m/s**, his z = `WaterSurface.HeightAt` (the waves too); a wader stays on the bed, ≤ **1.0 m/s** |
| the flag | `StanceStatus.Swimming` (a padding byte — the component keeps its size), written by the step, sent in `DdsStanceStatus.Swimming` (the former `Pad1`'s other byte — the message keeps its size) ⇒ the gateway's `PersonState` |
| no weapon | `LinkTraversals.HandsFree` (the ladder's gate) is false while he swims ⇒ his carried weapons hold (`WeaponHold.HandsBusy`) |
| ⛔ entering | unchanged: CE-4695 keeps a WALKER from wading in from dry ground; a man is in the water where he was put, off a boat, or (later) off a sinking deck. ⏭ "ordered to swim" (§5) and the way out (EQS, CE-13100) are next |
| ⚠ not yet | the navmesh has no water cells: a swimmer's path is the order's straight line; a swimmer's exposure (his head only) is not modelled — the body is the target |

✅ Rail `CarKinematicsSystemTests.CE13095_AManOutOfHisDepth_Swims_…` (swims on the surface ≤ 0.7 m/s, marked, no fire · stands up in the 0.9 m shallows and wades on
the bed ≤ 1 m/s · walks out unmarked).

## 9d. PLAN — over the side and back: a small boat's men into the water, to the beach, and aboard from the water *(✅ APPROVED, user `2026-12-21`)*

🔒 User, `2026-12-21`: *"how can we implement the jumping out of a speedboat to the water and going to the beach? And maybe the reverse, like going from the beach
to the water and climbing to the speedboat and becoming a passenger or the one who is on the deck"* → *"the speedboat boarding from the water and disembarking to
the water and coming to the beach accepted, pls add to your plan including feature test scenarios with success conditions - create tracked items"*.

```mermaid
sequenceDiagram
  participant B as Brain - the man's order
  participant E as Embarkation (existing)
  participant L as LinkTraversal (existing crossings)
  participant W as Walker step - Swim rule (CE-13095)
  Note over B,W: OUT - off a boat to the beach
  B->>E: Disembark (from a Surface vessel)
  E->>L: OverSide down - from his seat over the gunwale to the water beside the hull, the shore side
  L->>W: in the water - deep: swims · shallow: stands and wades
  W->>W: straight to the nearest walkable bank, then the ground path
  Note over B,W: IN - from the beach into the boat
  B->>W: Embark on a Surface vessel - he may enter the water (the order says so)
  W->>W: wades, then swims, to the hull's side
  W->>L: OverSide up - over the gunwale, ~3 s, hands busy
  L->>E: TryEmbark - a seat (passenger) · or the deck (a framed vessel, W5)
```

*What it shows: every step is an existing seam — the get-out, the crossings, the swim rule, the get-in; the new pieces are ONE crossing kind (over the side)
and TWO permissions (a boat's exit may be the water; an Embark order may enter it).*

| # | decision | why | rejected |
|---|---|---|---|
| **BW-1** | **one new crossing kind, `OverSide`** (`TraversalKind`, appended): from a seat over the gunwale to the water beside the hull (down ~1.5 s) and back (up ~3 s), hands busy, carried by the boat's motion — the ladder / trench-climb profile shape | LT's crossings already time, place and replicate a man (DD-045's `LinkKind` reaches the IG) | a teleport to the seat / beside the hull (today's get-in / get-out) |
| **BW-2** | **a Surface vessel's exit is the water**: `Disembark` from a boat drops him over the SHORE side (the side nearer the order's point, else the nearer bank) — never inside the hull's footprint | the column beside a car's hull (CE-321) is the land rule | a beach landing point |
| **BW-3** | **an Embark order on a Surface vessel may ENTER the water** (the one exception to CE-4695's "never wades in from dry ground"); a man ordered to a LAND point from the water moves straight to the nearest walkable bank point, then the navmesh path | §5 "unless he is ORDERED to swim"; the ground mesh has no water cells | water cells in the ground navmesh |
| **BW-4** | **passenger or deck**: a free seat ⇒ `TryEmbark` (a passenger); a framed vessel's deck (W5, CE-13097) ⇒ he stands aboard, carried — no seat limit | the seats and the carry exist | a boat-only passenger list |

⭐ **AS BUILT — CE-3735 (backend `2026-12-21`):** `TraversalKind.OverSide` (8, appended) with its profile in `LinkTraversals` (down 1.5 s, up 3 s, crouched, no fire);
`Embarkation.Disembark` from a boat (`Embarkation.IsBoat` = a `Surface` locomotion) leaves him at his SEAT and starts the crossing to `Embarkation.WaterSide` — the
CE-321 column's point (`DismountPoint`, now with a side) on the side toward the disembark's `target` (none ⇒ the right side), at the boat's water line (⭐ CE-3737: ⛔ was
`WaterSurface.HeightAt` — a terrain read on the carrier's owner, which may be the brain, R-2037; the boat's z IS the water line, the muscle floats it); the
walker's step plays it (`StepClimb`), then the swim rule (§9c) decides swim or wade. ⚠ As `Leave` does, the crossing starts only where his position is owned (the
carrier's owner = the Muscle on a cluster, the same node). ⚠ Not yet: the crossing is not carried with a boat that MOVES during its 1.5 s (a stopped boat is the case);
the "nearer bank" when no target is given (BW-2) — the right side instead. ✅ Rail `CarKinematicsSystemTests.CE3735_OutOfABoat_HeGoesOverTheSide_…`.

⭐ **AS BUILT — CE-3736 (backend `2026-12-21`):** the ONE ground solve (`PathfindingSolverSystem.SolveGround`) splices the water for an INFANTRY request: a start in
the water is planned from the nearest walkable point within `BankSearchM` (150 m, `INavmeshProvider.ProjectNear`) and the man's own point is prepended; an end in
the water is planned to the bank nearest it and the end is appended — so a swimmer ordered ashore goes straight to the nearest bank, then on the path, and a man
ordered to a point in the water (to swim, or to a boat) walks to the bank and in. The walker's CE-4695 rule keeps its meaning except for a man whose move ENDS in
the water (`nav.FinalDestination` under water) — he wades in. A vehicle's request is not spliced. ⚠ The bank is the NEAREST walkable point — it may be a steep
shore the man cannot climb out on (a climb link is LT's later work); the "nearest way out" by EQS (CE-13100) stays behaviors'. ✅ Rails
`PathfindingSolverSystemTests.CE3736_…` (begin / end in the water, a vehicle unspliced) and `CarKinematicsSystemTests.CE3736_…` (ordered in, he swims to his point).

⚠ **CE-3800 — "swim straight, not by the bank": TRIED AND REVERTED `2026-12-23` (backend); the splice is as above.** A straight two-point leg for water-to-water
requests passed its rails and broke scenarios that pass without it. What was measured, so the next attempt starts from it:
① the bank legs are also what takes a man ROUND the craft: nothing in the ground solve knows a hull or a lowered ramp (it has only the `lcm-well` box), so a straight
line from the hull's side runs into the ramp's side (`nv-board-and-stand` F2 / R1 / R2); ② swimming straight where no bank is found (open sea) moves men who stand
still today (`nv-boat-sinks` R1); ③ keeping the straight leg 2 m clear of every frame box turned F2 / R1 / R2 green, but R3 (`throughwall`) went red at 62.75 s
(Boarder 2, who then swims the last 3.5 m to the ramp's foot straight) — cause not established.
📋 **Open question (lean):** who knows the way round a craft in the water? Lean: `DeckNodes` (it knows the ramp) sends a man first to a point beyond the lip, then to
the foot; the solver's straight swim only where clear of hulls by the vehicle's own length and width. The alternative — hull + ramp as water obstacles in the solver —
is wider.

⭐ **AS BUILT — CE-3737 (backend `2026-12-21`):** boarding a boat from the water: `Embarkation.TryEmbark` seats him as always (⛔ it reads no terrain: it runs on the carrier's
owner, which may be the brain — R-2037, user `2026-12-21`: *"brain needs to ask the muscle about any terrain or cover or point on an entity"*); the MUSCLE's carry
(`CarrySystem.SeatOne`, only where his position is owned) sees a man just seated in a boat who is still in the water more than `BoardFromWaterM` (1 m) from his seat and
starts the `OverSide` crossing from there to the seat; it plays it with the ONE crossing step (`LinkTraversals.Advance`), retargeted to the seat each tick (the boat may
move), then removes it and he sits. ✅ Rail `CarrySystemTests.CE3737_AboardFromTheWater_…` (red with the carry's water test dropped).

⭐ **AS BUILT — CE-3738 (backend `2026-12-23`, the `Embark` node is behaviors' — cross-lane):** an `Embark` order with no free passenger seat on a craft with a deck
and a RAMP (the landing craft; also any other ramp carrier) no longer fails: `DeckNodes` (from `EmbarkNodes.Embark`, one branch) walks him to the ramp's foot,
asks the ramp down, walks him up it in the craft's frame (CE-16000) to his own place behind the seats, asks it up; he is `Aboard` (standing, carried), never
seated. ⛔ A craft with NO ramp (speedboat, CB90, patrol boat) still fails on full seats — there is nothing to walk up (over the side is a seat crossing). ⛔ ~~The
ramp's lip must be near the bed: in 1.2 m of water a wading man does not step onto it.~~ **SUPERSEDED by CE-3801 (below): he climbs onto it.** ⚠ Men whose way to the foot starts in the water are planned by way of the
nearest bank (CE-3736's splice), so a man who was swimming to the hull's side when the seats filled goes back toward the beach first.
⭐ **AS BUILT — CE-3801 (backend `2026-12-23`): from the water ONTO the lowered ramp.** The one place is the muscle's walker step (`CarKinematicsSystem.TryBeginRampClimb`,
beside the ramp's way-off leg `RampLeg`): a man NOT aboard, in the water, within reach in FRONT of a lowered ramp's lip (from 0.15 m inside it to `StartReachM` beyond), heading inward
up it, whose lip is more than a step (`TerrainWorld.StepHeight` 0.6 m) above his feet, or who is out of his depth, starts the **`OverSide`** crossing (BW-1's kind, not a new one —
same motion: up from the water over an edge, crouched, hands busy, 3 s) to a point 0.45 m in from the lip on the ramp; the walker then walks up. The lip is at the water line (hinge +0.27 m, 95°),
so he walks up unaided only to ≈ 0.55 m of water; nothing changes there or on dry ground. He is `Aboard` the SAME tick the climb ends. ⭐ Found by the scenario and fixed with it:
the arbiter (`VehicleOpeningsSystem`) counts a man mid-climb as on the ramp (no raise, and a ramp that began closing under him goes down again); `DeckNodes`' ramp foot moved from
0.3 m INSIDE the lip to 0.35 m outside it (cross-lane, behaviors' file) — the ramp lowering came down over a waiting man. ✅ Rails `FrameReaderTests.CE3801_…` (0.3 … 1.4 m),
`VehicleOpeningsTests.CE3801_…`; scenario `demos/naval/nv-board-from-deep-water` (4 rows pass `2026-12-23`; the other 17 `nv-*` scenarios pass too). ⚠ Not covered: the crossing is not carried with a craft that moves during its 3 s; a man already UNDER the
lip does not climb (he would rise through the slab). ⚠ The men still come by way of the beach (CE-3800). ~~An idle SOP move from aboard could walk one off again~~ — fixed, CE-3812 (below).

⭐ **AS BUILT — CE-3812 (backend `2026-12-23`): a move wholly aboard stays aboard.** The frame planner (`PathfindingSolverSystem.SolveOnFrame`) took a world move only when
both ends lay within 0.35 m of the deck MESH, which is eroded by a man's radius: a man against a gunwale is off it, so his 0.75 m step was planned by the world, spliced through
the bank (CE-3736) and he swam ashore. Now both ends on that frame's own FLOOR is enough (Detour snaps them onto the mesh); a goal past the open bow is still not the frame's
(CE-3785). ② A man aboard whose move nobody ORDERED (a SOP's or a reaction's — `PathfindingRequestEvent.KeepAboard`, set by `PathRequests` from `Aboard` + the behaviour's
origin) is never taken overboard: a goal in the water on no deck is unreachable and he stays; ashore or an order into the water (BW-3) unchanged. 📐 `nv-well-firefight`: a trooper's
point 4 m beside the well went through the bank and into the sea. ~~Not carried on the scale-out `DdsPathRequest`~~ — **CE-3813 (`2026-12-23`)**: carried (`DdsPathRequest.KeepAboard`, appended; egress writes, solver
ingress reads) and the solver no longer needs vehicle poses to apply it (a node without them refuses every marked water goal that is on no deck it knows). ~~CE-3814: a muscle with no `BehaviorState` marks ordered moves too~~.
⭐ **AS BUILT — CE-3814 (`2026-12-23`): the BRAIN marks the move.** `NavigationIntent.OrderedOffDeck` (1 = ordered by a superior or an operator), written by `MoveToExecutor.WriteIntent`
(the one rule `OrderedOffDeckOf`; `ApproachDoorExecutor` uses it, `FleeExecutor` clears it), replicated (appended to the DDS descriptor; in the component's padding, size
unchanged). `PathRequests` sets `KeepAboard` = `Aboard` and not marked — ⛔ no `BehaviorState` read where the request is built (SUPERSEDES the CE-3812 wording above). An
intent nothing marks (an outside DDS writer) keeps him aboard. ⚠ An under-fire side step inside an ORDERED move carries the order's mark. A new byte and not a bit: `Flags` is
full, and a `LayerMask` bit would turn "0 = the man's own layers" into a mask with no layer. Scenario goldens leave the field out of the component hash (it follows from
`BehaviorState.Origin`). ✅ Rail `PathfindingSolverSystemTests.CE3812_…`;
`nv-board-from-deep-water` R3–R5 (never in the water after boarding), 220 s.

⭐ Found by its scenario and fixed (`NavalMotion`): a hull PUT on a beach (bow on the bed, never run there by an order) could not back off — it now starts such an
order by refloating astern, and a hull already on the bed may always move toward deeper water. ⚠ A beach ORDER still stops with the bow at draught depth
(≈ 1.45 m for the LCM), deeper than men can walk aboard from — the hull has one draught, no shallow bow.
✅ Rails `EmbarkNodesTests.CE3738_…`, `NavalMotionTests.CE3738_…`; scenario `nv-board-and-stand` (nine seats taken, five ordered: two sit, three stand, the craft
backs off with all five).

**Feature scenarios** *(`scenarios/demos/naval/…`, on `coast`'s sandy beach — the bed 1 : 40, ≈ 1.2 m deep 48 m out; rows in the checks grammar, ⚠ = a cue to add)*

| scenario | the scene | success — machine-checked rows |
|---|---|---|
| **`nv-speedboat-to-beach`** | a speedboat stopped 70 m off the beach (≈ 1.75 m deep), 4 soldiers aboard; at 5 s all ordered to disembark and move to a point 20 m up the beach | F each man `field LinkTraversal.Kind == OverSide` before 10 s (over the side, not teleported) · F each man `field StanceStatus.Swimming == 1` before 20 s (out of his depth) · F all four `near` the beach point (on land, `within 3`) before 150 s · R `never` a man `field StanceStatus.Swimming == 1` once `near` the waterline (⚠ a depth cue: "swimming where depth ≤ 1.2 m") · R `never` a `shot` by a man while swimming (⚠ a "while field" qualifier) |
| **`nv-wade-ashore`** *(the user's point)* | the same boat 25 m off (≈ 0.6 m deep) | F all four `near` the beach point before 60 s · R `never` any man `field StanceStatus.Swimming == 1` (he lands in his depth and wades) · R `never` a man `slow`er than walking for more than his wade (⚠) |
| **`nv-board-speedboat`** | 4 soldiers on the beach; a speedboat 50 m off (≈ 1.25 m deep); at 5 s all ordered to embark it | F each man `field StanceStatus.Swimming == 1` before 60 s (he went in) · F each man `field LinkTraversal.Kind == OverSide` before 120 s (climbed the side) · F the boat's `PassengerBuffer.Count == 5` before 150 s (driver + 4) · R `never` a man embarked while more than 3 m from the hull (⚠ a distance-at-event cue) |
| **`nv-board-and-stand`** *(with W5)* | the landing craft 40 m off; 15 men ordered aboard | F 11 seated (`PassengerBuffer`) and the rest `field Aboard` the craft's frame before 240 s · R `never` a man inside the hull's walls (the frame's guard) |

⭐ **AS BUILT (CE-3739, `2026-12-21`) — three of the four, green** (`scenarios/demos/naval/`; the table above is the plan, these are the rows that run):

| scenario | as built | the rows (all PASS) |
|---|---|---|
| `nv-speedboat-to-beach` | boat at (300, 640) ≈ 1.75 m; Disembark at 3 s, MoveToLocation (300, 735) at 7 s | F OverSide after 3 s · F swims (4.75 s) · F all four within 4 m of the beach point (86 s) · R never under the bed · ⭐ R never OverSide before 2.9 s |
| `nv-wade-ashore` | boat at y 686 ≈ 0.6 m | F all ashore (31.75 s) · R never swims |
| `nv-board-speedboat` | 4 men on the sand; the boat moved to (300, 640) ≈ 1.75 m — ⚠ at the planned 1.25 m the hull's shore side is in a man's depth, so he WADES up (a swim row cannot hold there) | F swims (50 s) · F OverSide (75 s) · F 4 aboard (77 s) — no driver authored, so 4 not 5 |

⛔ **Found by the first run, fixed:** a man CREATED aboard (genesis — a scenario's or a save's boarding) kept his SPAWN pose; in a boat the carry then
read him as a man boarding from the water (CE-3737) and every boat's men climbed over its side at t 0. ⇒ genesis seats him (`Embarkation.PlaceInSeat`,
the one seat formula, only where his position is owned); rail `GenesisMaterializationSystemTests.CE3739_AManLoadedAboard_StartsInHisSeat`; the
realism row R2 above keeps it. ⭐ And a SEATED man is not swimming: the walker that sets `StanceStatus.Swimming` does not run for a passenger, so after the climb back in it stayed 1 for the whole ride (unreal-ig measured it) ⇒ the carry clears it (rail `CarrySystemTests.CE3737_*`). ⏳ The ⚠ cues (depth, "while field", distance-at-event) are not built; their rows wait.

## 9e. AS BUILT — rounds and blasts into water (CE-3769, backend `2026-12-21`)

🔒 Via unreal-ig ([NOTE](../../blueprints/batches/NOTE_UnrealIg_To_Backend_Rounds_Into_Water.md)), user: *"splash particle effect when a bullet hits the water surface?"*

| | as built |
|---|---|
| where a line meets the water | `WaterSurface.Entry(world, sea, t, from, to)` — the segment going DOWN through `HeightAt` (the waves included), sampled every metre then bisected — the ground entry's method |
| a round | `BallisticsSystem` 2a″: after the walls and the earth, a round whose segment enters the water splashes AT the surface (an Entry `RoundImpact`, `ImpactMaterial.Water`, normal up) and stops `WaterStopM` (1 m, ⚠ design value) further on — a swimmer at the surface can still be struck; ⛔ never the bed (and no Soil stop there) |
| a warhead | an impact-fuzed round meets the surface BEFORE the bed under it ⇒ it stops (and bursts) there |
| the IG's effect | `EffectRules`: an impact of material Water ⇒ `EffectSurface.Water` (a splash); a burst within `WaterBurstBandM` (1 m) of a water body's still level ⇒ Water (a column), no mark on the bed |
| rails | `BallisticsSystemTests.CE3769_ARoundIntoALake_…` · `EffectRulesTests.CE3769_…` (red-proved) |

## 9f. DESIGN + AS BUILT — W4 sinking (CE-13096, NV-10) and men off a sunk deck (CE-3762) *(backend `2026-12-22`)*

**INVENTORY** (`search_graph` `.*Flood.*` / `.*Sink.*` / `.*HullState.*` + grep `Flooding`, `HullState`, `sink`): nothing floods or sinks a hull today; §5's
`HullState` (Afloat · Aground · Beached · Flooding · OnTheBed) is "not yet" (line 376). The seams it builds on: `NavalMotionModel.Move` places a hull ON the
water (`HullFloat.Place`); `Health` (the combat platform's) is what damage lowers, now also through the hull's walls (CE-3750); the carry moves the frame's
riders with it (`CarrySystem`); a man swims only on the bed (CE-3747's floor test).

```mermaid
classDiagram
    class HullFlooding {
      <<component, unmanaged, recorded, id 98>>
      float Flooding  0..1
      float Settled  m below the water line
    }
    class HullParamsDto {
      <<TKB Gen.Hull>>
      float FloodSeconds
      float FreeboardM
      float SinkRateMps
      float ListDegrees
    }
    class NavalMotionModel {
      Move(frame) : places the hull, now Settled below the surface, listing
      Flood(frame, dt) : NEW
    }
    class Health { <<existing>> }
    class CarrySystem { <<existing: riders follow the frame>> }
    class CarKinematicsSystem { <<existing walker>> FinishMove : swims when the floor is under water }
    NavalMotionModel --> HullFlooding : writes (owner)
    NavalMotionModel ..> Health : reads
    NavalMotionModel ..> HullParamsDto : reads
    CarrySystem ..> NavalMotionModel : runs after (H-9)
```

*What the picture shows that prose hid: flooding is the NAVAL MOVER's own state (one writer, the hull's owner) — no new system, no wire (the position is what
replicates); the walker's swim rule is the only other reader-side change.*

```mermaid
sequenceDiagram
    participant D as damage (rounds, blasts)
    participant N as NavalMotionModel (owner, each tick)
    participant C as CarrySystem
    participant W as the walker (a man on deck)
    D->>N: Health falls (CE-3750: through the hull)
    N->>N: Flooding += (1 - Health/Max) / FloodSeconds · dt
    N->>N: Settled → Flooding·Freeboard (lower, slower), at Flooding 1 → the bed, at SinkRateMps, listing to ListDegrees
    N->>C: the hull's pose (z = surface - Settled)
    C->>W: riders carried down with the deck
    W->>W: the deck more than DeepM under the surface ⇒ he SWIMS (at the surface) ⇒ his Aboard ends (no floor under him)
```

```mermaid
graph TD
    SH[SimHostCoreLogicPack] -->|registers| NM[NavalMotionModule: NavalMotionSystem]
    NM -->|calls each tick| MM[NavalMotionModel.Move + Flood]
    MM -->|writes| HF[HullFlooding]
    GK[GroundKinematicsModule: CarKinematicsSystem] -->|reads the water + frames| SW[the swim rule]
```

*Who calls it each frame: the naval module on the hull's owner (SimHost / the editor's Muscle) — the same caller that already floats it.*

| rule | lean (built) | why |
|---|---|---|
| **what floods** | a hull below full Health takes water at `(1 − Health/Max) / FloodSeconds` per second — a wreck (Health 0) floods in `FloodSeconds`; a scratched one slowly | damage is the hull's holes; no repair yet ⇒ flooding never falls |
| **while flooding** | it rides `Flooding × FreeboardM` lower and its top speed falls by `(1 − Flooding)` (⭐ CE-16004: a CAP — as built first it multiplied the fed-back speed every tick and 1 % of water all but stopped the boat) | a waterlogged hull sits low and slow (NV-10 "flooded ⇒ settles") |
| **flooded (1)** | it settles to the BED at `SinkRateMps`, listing to `ListDegrees`; on the bed it stays (a wreck) | user: *"sinking a ship by moving it down to the bottom"* — never removed, never a fall in one frame |
| **men aboard** (CE-3762) | a man whose floor is more than `Swim.DeepM` under the water's surface SWIMS (at the surface); off the floor his `Aboard` ends; a man in a SEAT that is 0.3 m under leaves it the same way (CE-16005) — ⛔ never inside a VOLUME (a tunnel under a river stays dry, CE-3595) | NV-10 "men on deck end up swimming"; ⛔ CE-3747's on-the-bed test alone would keep him standing under water |
| ⏭ not here | a wreck as an obstacle to boats · steeper-than-walkable decks (capsizing) · repair / pumps | NV-10's later halves |
| ✅ the scenario | **`nv-boat-sinks`** PASS `2026-12-22` — a wrecked LCM goes down, its four standing troopers swim off as the deck goes under, none carried down | `scripts/scenario-regression.sh nv-boat-sinks` |

## 9g. DESIGN — boats find their way: the paths, the draught classes, following, beaching *(terrain, `2026-12-22`; CE-13126…CE-13130, CE-13107 — SR-5 / SR-6)*

📄 Dispatch: [HANDOFF_Coordinator_To_Terrain_Boat_Navigation](../../blueprints/batches/HANDOFF_Coordinator_To_Terrain_Boat_Navigation.md). 🔒 User: *"the motion navigation
for ships … (sea, rivers, lakes, all those connectable)"* · *"terrain lane can do it all … including testing scenarios"*. ⭐ The motion model is backend's code
(§9b); terrain owns it for this work (a cross-lane edit, named in each commit).

**INVENTORY** *(`2026-12-22`; ⚠ the re-indexed graph still holds no `NavalMotion*` / `TerrainWater` / `WaterSurface` class — those rows are grep-only; coverage could not be checked: `check_index_coverage` is not in the CLI)*

| query | found |
|---|---|
| `search_graph .*(AirPath\|AirFollower\|IndoorFlight\|RoutePlanner\|CornerRounding\|NavLayerSelection).*` | `RoutePlanner` (the ONE route planner, CE-3128) · `CornerRounding` (CE-3029) · `NavLayerSelection` (the ONE layer rule) |
| grep `class NavalMotion\|NavLayerMask.Naval\|NavalDraughtM` (12 files) | `NavalMotionModel` / `NavalMotionSystem` (`Motion/NavalMotion.cs`, backend §9b) · the Naval bake (`RecastNavmeshFactory.cs:221`, `WaterTileTriangles`, CE-13092) · `S10_NavalLayerRoutingTests` (the fake provider routes a Naval mask) |
| grep `AirPath`, `AirFollower`, `AirRoute.Compile`, `EnsureIndoor` | ⭐ the air domain's per-order path on the MOTION node: `AirMotionSystem.EnsureIndoor` plans once per `IntentId` (`IndoorFlight.Plan`) into `AirPath` (managed, immutable: points, s, speed, curvature) + `AirFollower` (unmanaged cursor); `AirRoute.Compile` rounds and densifies, `Sample` / `MaxCurvature` read it |
| grep `Locomotion … Air or … Naval` in `NavigationIntentBridgeSystem.cs:234-236` | ⭐ the ground bridge SKIPS the air and naval domains — a boat's `PathToPoint` (written by `MoveToExecutor`) is the naval motion node's alone |
| `INavmeshProvider` singleton (`repo.GetSingletonManaged<INavmeshProvider>()`) | every node's baked mesh, incl. the Naval layer — `PlanPath`, `ProjectNear`, `PathExists` |
| the boats' draughts (`NedTkbCatalog.cs:2423-2523`) | speedboat **0.4** · CB90 **0.9** · Swift **1.25** · LCM **1.45** m — ⚠ two of four deeper than today's 1 m layer |

```mermaid
classDiagram
  class NavalMotionSystem { <<changed>> +EnsurePlan per IntentId }
  class NavalMotionModel { <<changed>> follows the path · beach leg · refloat }
  class NavalClasses { <<NEW static>> SmallCraftDraughtM 1.5 · ShipDraughtM 4.0 · LayerFor(draught) }
  class RoutePlanner { <<existing CE-3128>> Plan(q, roads, navmesh) }
  class INavmeshProvider { <<existing>> PlanPath · ProjectNear }
  class AirRoute { <<existing, extended>> Compile(+navmesh, layer) · Sample · MaxCurvature }
  class AirPath { <<existing, reused>> IntentId · Points · S · Curvature }
  class AirFollower { <<existing, reused>> Stage +Beached · Progress · SpeedNow }
  class NavLayerMask { <<changed wire enum>> +Ship = 16 }
  class RecastNavmeshFactory { <<changed>> NavalDraughtM 1.5 · +ShipDraughtM 4.0 }
  class RecastNavmeshBaker { <<changed>> Naval radius 2.5 · +Ship radius 6 }
  class WaterTileTriangles { <<existing CE-13092>> wet cells deeper than a draught }
  NavalMotionSystem ..> RoutePlanner : RoadUse.Never, layer of the hull
  RoutePlanner ..> INavmeshProvider
  NavalMotionSystem ..> AirRoute : round + densify
  AirRoute --> AirPath
  NavalMotionModel ..> AirPath : Sample ahead, curvature ahead
  NavalMotionModel --> AirFollower : progress, speed, stage
  NavalMotionSystem ..> NavalClasses : the hull's draught
  NavalClasses ..> NavLayerMask
  RecastNavmeshFactory ..> WaterTileTriangles : once per class
  RecastNavmeshFactory ..> RecastNavmeshBaker
```

*What it shows that prose hid: nothing new carries a path — the boat plans with the ground's planner and keeps it in the air domain's path pair; the only new
types are a 20-line class table and one layer bit.*

```mermaid
sequenceDiagram
  participant B as Brain - MoveTo
  participant S as NavalMotionSystem (SimHost)
  participant P as RoutePlanner + navmesh
  participant M as NavalMotionModel
  B->>S: NavigationIntent PathToPoint (new IntentId)
  S->>S: layer = NavalClasses.LayerFor(hull draught)
  alt the point floats on the layer
    S->>P: Plan(at, point, Never, layer)
  else the point is ashore within BeachReachM
    S->>P: ProjectNear(point, BeachReachM) then Plan to that water point
    S->>S: + a straight BEACH leg to the point
  end
  P-->>S: points, or none
  S->>S: AirRoute.Compile(points, turn radius) - AirPath + AirFollower.Start
  loop every tick
    M->>M: carrot = Sample(progress + lookahead) - speed = min(top, w over max curvature ahead, brake to end)
    M-->>B: Following / Arrived / FailedUnreachable (empty path) / FailedBlocked + Aground
  end
  M->>M: beach leg - bow meets the bed ⇒ Beached: Arrived + Unloading, held
  B->>S: a later move from Beached ⇒ astern until afloat on the layer, then the path
```

*What it shows that prose hid: beaching is the SAME move order to a point ashore (NV-9: "the same contact made on purpose") — no new order kind on the wire;
the brain's `Beach` (behaviors, CE-13099) is a move to the landing point.*

```mermaid
graph TD
  P["SimHostCoreLogicPack (SimHost / the editor's Muscle)"] -->|registers| NM["NavalMotionModule"]
  NM --> NS["NavalMotionSystem - PostSimulation, every advancing tick, WithOwned SimTransform"]
  NS -->|"plans once per IntentId"| RP["RoutePlanner (its own instance)"]
  RP -->|"reads"| NV["INavmeshProvider singleton - Naval + Ship layers"]
  F["RecastNavmeshFactory - every node that bakes"] -->|"bakes per class from the water"| NV
  BR["NavigationIntentBridgeSystem"] -.->|"SKIPS the Naval domain (:234)"| NS
```

*Who calls it each frame: the Muscle pack's naval module on the node owning the boat's position — the SimHost on a cluster; the path query reads the layer
that node bakes. The dotted edge is the one that never fires for a boat.*

| # | decision | lean ⭐ / why | rejected — one line each |
|---|---|---|---|
| **NB-1** | **where a boat's path is made** | ⭐ the naval motion node, once per `IntentId`, as `EnsureIndoor` does for a drone; through the ONE `RoutePlanner` (`RoadUse.Never`, the hull's layer) | the bridge's `PathRequest` — skips the naval domain by design (`:234`) and lands on `NavState`, which a boat has not |
| **NB-2** | **where it is kept** | ⭐ the air domain's `AirPath` + `AirFollower` — the Muscle's per-order compiled path and cursor; `AirRoute.Compile` rounds and densifies it (gains an optional navmesh + layer for the shift-out room check) | a new `NavalPath` — the production component-id space is FULL (§9b, measured `2026-12-21`), and it would be a second copy of the same concept |
| **NB-3** | **the draught classes** (SR-6) | ⭐ **two layers: `Naval` = small craft ≤ 1.5 m** (was 1.0) **and `Ship` (new bit 16) ≤ 4.0 m**; a hull plans on the shallowest class its draught fits. ⚠ Deviation from SR-6's "1.0 m": the Swift (1.25) and the LCM (1.45) would plan through water their bow check refuses | one layer per type (SR-6 rejected it) · keep 1.0 m (two of four boats run aground on their own path) |
| **NB-4** | **the bank margin** | ⭐ by construction: each class is baked eroded by half its widest beam — Naval **2.5 m** (LCM 4.9 m), Ship **6 m** | a margin in the follower — every path would still graze the bank and the follower would fight it |
| **NB-5** | **following** | ⭐ pure pursuit on the compiled path (a carrot `max(length, 1.5 s × speed)` ahead); corners rounded to `R = clamp(1.5 × length, 10, 40)` m; speed `≤ ω / |κ|` over the braking distance ahead — slower in tight bends; the existing bow check stays the last guard | steer at each corner — overshoots a river bend at speed |
| **NB-6** | **no path** | ⭐ an EMPTY `AirPath` ⇒ `FailedUnreachable`, the boat holds (as an indoor drone) | the straight line (today's) — a boat runs aground on the first bank |
| **NB-7** | **beaching** (NV-9, CE-13107) | ⭐ a move to a point **ashore within `BeachReachM` = 60 m of the layer**: the path to the layer point nearest it, then a straight BEACH leg at `BeachSpeedMps` = 1.5 until the bow meets the bed ⇒ `Arrived` + `Unloading`, held (`AirStage.Beached`). A later move: **astern** until the centre is on the layer, then its path | a new order kind / intent flag — the brain's Beach is a move to the landing point; a flag would be one more thing a scenario and a behaviour must set |
| **NB-8** | **the test ground** | ⭐ `coast` gains a LAGOON joined to the river's deep reach by a 2.5 m channel (sea → river → lake; an ISLAND in it) and a TARN on the hill (joined to nothing); the real case is Štěchovice's Vltava → reservoir (bodies 10/12/13 → 0/1 touch, measured) | a hole in the sea for an island — the input set's water areas have no holes (`AreaFeature` is one ring) |

**Scenarios (CE-13126, `scenarios/demos/naval/nav-*`, rows in the checks grammar):** `nav-sea-to-lake` (coast: a speedboat from the sea, up the river,
through the channel into the lagoon — F `near` the lagoon point · R never aground · R never on land) · `nav-river-to-reservoir` (the Vltava → the
reservoir, on `vltava-reach` — a light cut of Štěchovice) · `nav-river-bends` (a Swift up the river's deep reach — F arrives · R never aground · R never beyond the banks) · `nav-around-island` (lagoon,
west of the island to east of it — F arrives · R never inside the island) · `nav-unreachable` (lagoon → the tarn — F `NavigationStatus.Result` =
FailedUnreachable · R it never moves 20 m) · `nav-ship-too-deep` (the LCM reaches the lagoon; ⏳ a ship refused at the channel waits for CE-13116 — no deep hull
exists, and a draught is TKB data a scenario cannot raise) · `nav-beach` (an LCM 300 m out runs onto the beach — F Beached (`Unloading`) · R its bow
never more than 3 m up the beach · then a pull-back afloat).

### 9g.1 AS BUILT *(terrain, `2026-12-22`)* — what the build changed, and what it measured

| design said | built | why (measured) |
|---|---|---|
| NB-8 the lagoon WEST of the river | ⭐ **EAST of it** (input centre −350, −230, 100 × 40 m; the channel leaves the river's EAST bank) | ⛔ west of it the lagoon lay behind the landing beach (x −700): the landing scenarios' men walk to (300, 735–740) — inside it — and a beach order's nearest water was the lagoon behind the sand, not the sea |
| *(added `2026-12-23`, behaviors, CE-13123 — a cross-lane edit; [note](../../blueprints/batches/NOTE_Behaviors_To_Terrain_Coast_Cove.md))* — | ⭐ **a COVE on the rocky shore east of the quay** (input x 620 – 1000): a SPIT joined to the shore encloses a BASIN, a HEADLAND closes the passage's sightline — a target at its back (`CoastSynth.CoveTarget`, world (1700, 813, 3.1)) is seen from NO water ≥ 300 m away, only from inside the cove: the test ground for the gunboat's FIRING PASS (Small Boat Raids SR-10). The sea ring (`SeaRing`) goes ROUND the spit and the headland (one ring, no holes — the rule above) | ⛔ land inside the sea ring: the import carves the sea's bed under the whole ring and the spit came out 2 m under water. 📐 `BoatSupportByFire` on the cove's target fails at once (no station); before the cove it found one at (1778, 523) |
| — | ⭐ **CE-13127: the carve measures depth to the LAND** — one mask of every water body; a post of another body counts as water for the shore distance and the 1 : 1 edge limit (importer revision 10) | 📐 each body's depth ran to its OWN edge: a bar at every seam — 0.7 m between a 2.5 m channel and a 3 m river, 1.3 m at the river's mouth; no boat path left the sea |
| — | ⭐ **the coast's ESTUARY**: the river's channel runs on 3 m deep through the beach (`CoastSynth.EstuaryDepth`) | 📐 the 1 : 40 beach left 0.4 m in front of the mouth. ⚠ An OSM coast has the same shape: a river mouth on a gentle beach is shallow (no bathymetry) — not modelled |
| NB-3 two classes | ✅ as designed — **`NavalClasses`** (the one table the bake and the planner read); `NavLayerMask.Ship = 16` (a wire enum value — the IDL regenerates) | — |
| — | ⭐ **NB-9: a 1.5 m step between bodies** (`NavalClasses.BodyStepM`, both boat layers) | 📐 Štěchovice: each reach is flat at ITS level — the Vltava steps 0.78 m and 1.08 m at its seams; the old 0.05 m step split the layer at every seam. A dam (metres) still blocks |
| NB-1 `RoutePlanner` once per order | ⭐ **DEVIATION: `NavalPlanner` (`Motion/NavalMotion.cs`) asks the navmesh's own `PlanPath` and CHAINS its legs (up to 8)** — ⛔ not `RoutePlanner` | 📐 the navmesh corridor is capped at 256 polygons (`DotRecastNavmeshProvider.cs:204`): one query of Štěchovice's river → reservoir came back 543 m short — and `RoutePlanner` asks `PathCost` first, which is `MaxValue` past the cap ⇒ "unreachable" for any mover but a vehicle (`RoutePlanner.cs:157-163`): the route was refused outright. Its roads, doors and vehicle fallbacks do not apply to water. ⚠ **Finding for the ground**: a person's route longer than one corridor is refused the same way — not changed here (rail `CE13129_ARouteLongerThanTheNavmeshCorridor_IsPlannedWhole` covers the boats) |
| NB-1 "the nearest water" | ⭐ **`NavalPlanner.Nearest` widens in steps** (3, 6, 12 … m, the first hit) | one wide `ProjectNear` is not the nearest when water lies on two sides of the point |
| NB-5 corners `R = clamp(1.5 × length, 10, 40)` | ⭐ **R = 1.2 × the hull's TIGHTEST circle** (`FullRudderMps / ω`; the Swift ~11 m); the bend speed down to `FullRudderMps`; the carrot `max(4 m, min(0.75 L, 1 s))` | 📐 the Swift's 23 m fillet cut 9.5 m inside a 90° turn into the channel: its centre ran aground in the inside corner (depth 1.25 = its draught). Now it slows to 2 m/s, swings wide and turns in |
| — | ⭐ **slow while far off course** (> 60° ⇒ `≤ 1.5 × FullRudderMps`) | a hard turn is a slow one — after backing off a beach, the bow first swings to the course |
| NB-7 `BeachReachM` 60 m | ⭐ **150 m** | the 1 : 40 beach: the small craft's layer ends ~65 m out — a run-in of 100 m is normal for a landing craft |
| NB-7 refloat "until on the layer" | ⭐ **astern 1.5 hull lengths with the bow afloat** (`AirFollower.HoldLeft` counts the metres) | 📐 backed off only until afloat, the LCM set off still facing the shore and its bow met it again |
| NB-2 `AirPath` + `AirFollower` | ✅ — `AirPath.Goal` (the order's point: a re-sent move keeps the path), `AirStage.Beached` / `Refloating` appended; `AirRoute.Compile` takes an optional navmesh + layer (corners shifted out where the water has room; flyers unchanged) | — |

| — | ⭐ **the real-terrain scenario on a LIGHT cut**: `vltava-reach` (1.53 × 1.53 km of Štěchovice's heights and OSM water, no buildings or roads — `TerrainCrop`, `hrot-terrain-synth --crop`) | 🔒 user: *"stechovice is one the heaviest showcase terrain. for feature tests i suggest using much lighter ones"* — 📐 on the whole Štěchovice the same route ran 2 192 s |

**Known limits** *(filed in the report, not built)*: ① one flat level per water body — a river split into reaches steps; where a reach's polygon reaches up its valley past its level the seam is DRY (📐 Štěchovice x ≈ 2650: the upper Vltava is cut off) — a sloped river surface is a model change (bed, swimming, the IG); ② no ship type yet (CE-13116) — the Ship layer is baked and railed, no hull plans on it; ③ a boat's path is not compiled on a paused frame for the map (the air domain's `AirRouteCompileSystem` does) — it appears when time runs; ④ `coast`'s `preview.jpg` predates the lagoon.

## 9. Stages and tasks

| stage | id | lane | what | needs |
|---|---|---|---|---|
| **W1 water** | **CE-13092** | ⭐ **terrain** (moved from backend `2026-12-20`, user) | NV-6 / NV-7 the bed and depth (authored / default per kind), the sea level and coastline; `TerrainWater.BedAt` / `DepthAt`; the Naval layer baked per draught class | — |
| | **CE-13093** | ⭐ **terrain** | NV-3 / NV-4 `WaterSurface.HeightAt(x, y, t)` + `SeaState` (flat default, a sine sum) — shared code; rails: deterministic, the same on two nodes | — |
| **W1 the test ground** | **CE-13104** | ⭐ **terrain** | a COASTAL TEST TERRAIN `coast`: the sea, a gentle sandy beach (beaching), a steep / rocky shore (no beaching — aground), a river flowing into the sea with banks and a ford, a quay / harbour wall with a ladder; the bed carved under all of it (CE-13092); every §8 scenario runs on it | CE-13092 |
| **W2 boats** | **CE-13094** | backend | NV-5 / NV-8 / NV-9 `NavalMotionModel` + `HullFloat` + `HullState` (afloat, aground, beached) on the SimHost; boat TKB types (a patrol boat, a landing craft) with DIS surface codes | CE-13092, CE-13093 |
| **W3 swimming** | **CE-13095** | backend | NV-1 / NV-2 the Swim mode; out by walking, climbing or a ladder link (LT-4) | CE-13093, link traversal (CE-3720…) |
| **W3b over the side** | **CE-3735** | backend | BW-1 / BW-2 the `OverSide` crossing (down) and a Surface vessel's exit into the water, shore side | CE-13095 |
| | **CE-3736** | backend | BW-3 an Embark order on a vessel may enter the water; from the water to a land point: straight to the nearest walkable bank, then the path | CE-13095 |
| | **CE-3737** | backend | BW-1 / BW-4 aboard from the water: to the hull's side, `OverSide` up, a seat | CE-3735, CE-3736 |
| | **CE-3738** | backend | BW-4 the deck: aboard a framed vessel standing (with W5) | CE-3737, CE-3747 (the deck) |
| | **CE-3739** | backend | the four §9d scenarios and their cues (⚠ rows) | the stage each needs |
| **W4 sinking** | **CE-13096** | backend | NV-10 flooding, the settle to the bed, the carry down, men to the water | CE-13094, CE-13095 |
| **W5 landing craft** | **CE-13097** → ⭐ broken down into **CE-3745…CE-3761** ([DESIGN_Vehicles_With_Decks](DESIGN_Vehicles_With_Decks.md) §5) | backend | NV-11 the landing craft as a VEHICLE WITH A DECK (a ship is still a ship): the deck layout, riders, the ramp as a shaped opening, hits on the merged shell, damage inside by parts, the magazine, a jeep off | CE-13094 |
| **W6 ship to shore** | **CE-13098** | backend | NV-12 launch / recover a craft from a ship's frame | CE-13097, underground §7.9 |
| **W7 behaviours** | **CE-13099** | behaviors | NV-13 `BoatCrew` (MoveBoat, Beach, PullBack, Launch, Recover) | CE-13094 |
| | **CE-13100** | behaviors | NV-13 `AmphibiousLanding` play; a man in the water goes to the nearest way out | CE-13097, CE-13099, CE-13095 |
| **render** | **CE-13101** | unreal-ig | boats and the landing craft (ramp state), a sunk wreck, swimmers; waves from the same `SeaState` (the gateway sends it) | CE-13093, CE-13094 |
| | **CE-13102** | ui | the editor: water bodies' depth and kind, the sea state, placing boats and launch points | CE-13092, CE-13093 |
| **scenarios** | **CE-13103** | behaviors (+ coordinator for the rows) | the eight scenarios of §8 | the stage each needs |

## 10. Ship to shore as a LANDING PLAN — waves created beside the ship, the landing force commanded by its own HQ *(`2026-12-22`)*

🔒 **User, `2026-12-22`:** *"Should let the big ship … create a small boat and move the soldiers from the big boat to those small boats … the ship can somehow play
the role of the headquarters … creating the smaller boats on demand next to the big ship … The soldiers likely do not need to exist as individual entities on
the big ship. They might be created together with the small boats, because the goal is to simulate how they move over the water to the land"* · on the leans:
*"Write it up with those leans"* · *"After the landing, how can they continue? Who will give them the plan? They still need the HQ to command them. So I guess
the plan needs to be for the HQ, correct? And what happens on the ground is unrelated to how the landing procedure works"*.

⭐ **The proven solution** *(amphibious doctrine — the ship-to-shore movement plan)*: the NAVY moves the force (boats, waves, a rendezvous area, a line of
departure, H-hour, scheduled and on-call waves, a boat lane per beach); the LANDING FORCE owns the scheme of manoeuvre ashore and the LANDING TABLE (which
unit goes in which wave to which beach), and the landing plan is planned BACKWARD from the objectives ashore. ⭐ **Adopted:** the same split, mapped onto
HROT's existing pieces below. ⛔ **Not adopted (yet):** control craft, beachmasters, the wave guide — their job is done by the wave play's timing.

### 10.1 Decisions

| # | decision | status |
|---|---|---|
| **NV-15** | ⭐ **boats are CREATED beside the ship per wave** (the drone-stock pattern, R-4424 / Drone War §14.10: an `EntityCreationRequest`, asynchronous, the `OneManCommand` shape), at the ship's launch point; ⛔ **supersedes NV-12** — the frame-in-frame launch (underground §7.9) becomes a later realism step, not a prerequisite | ✅ user `2026-12-22` |
| **NV-16** | ⭐ **ONE generic STOCK** for everything a carrier hands out — drones (today's `DroneStock`), boats, and later anything similar: a TKB `…StockDto` (type ⇒ count) + one unmanaged recorded live-count component; the drone code moves onto it | ✅ user `2026-12-22` (lean 2) |
| **NV-17** | a WAVE starts at a TIME (from the plan's H-hour) **or** after an earlier wave has BEACHED — scheduled and on-call waves | ✅ user (lean 3) |
| **NV-18** | an empty boat PULLS BACK, returns to the ship and goes back into the stock (the entity removed, the count +1) — the unused-drone rule; a sunk boat is gone; men lost are gone | ✅ user (lean 4, boats) |
| **NV-19** | the men are CREATED WITH THEIR BOAT, already aboard (`InitialPassengersIntent`, the genesis path) — they never exist on the ship | ✅ user |
| **NV-20** | ⭐ **the landing force is an AUTHORED ORBAT whose men are not yet placed**: its company / platoon / squad UNIT entities are authored as today (abstract units, TKB 302 squad / 305 platoon …, `UnitSubordinate` chains), each squad marked **stowed aboard the ship** with its COMPOSITION (the squad's members by type); the men are created from it when the squad's boat is created and join that squad (`UnitSubordinate` → the squad) — so every man has his chain of command the moment he exists. ⭐ A created man gets a DETERMINISTIC name — `<squad name> <slot name>` from the composition (e.g. *Alpha 1 Rifleman 2*) — so a scenario's checks can name him, and the same run names him the same on every node and in replay. ⚠ refines lean 4 for TROOPS: they are not a count in the stock but authored units, because they must be commanded ashore | ✅ user `2026-12-22` (R-4428) |
| **NV-21** | ⭐ **the PLAN belongs to the landing force's TOP commander** (the company — CC rule §7b: *"Mission plans stay the OPERATOR's surface, on the TOP commander"*): task 1 is **`AmphibiousAssault`** (the landing table: which squads in which wave, which beach lane, H-hour), then the ground tasks (move to an assembly area, `CompanyAttack` the houses …) advanced by the plan's existing `finished` trigger. ⛔ **the ship has no plan of its own** — it ANSWERS the company's requests, as the drone HQ answers strike requests | ✅ user `2026-12-22` (R-4428) |
| **NV-22** | **the boundary**: `AmphibiousAssault` FINISHES when every squad of its landing table is ashore, out of its boat and re-formed at the beach (a short `Consolidate` — LACE, 360) — what happens next is ordinary ground behaviour, untouched by anything naval | ✅ user `2026-12-22` (R-4428) |
| **NV-23** | a squad gets OUT by its own SOP when its boat is BEACHED and its ramp OPEN (the air-assault pattern, `ua-air-assault`: *"dismounts on landing"*); from a speedboat over the side (§9d, built) — no new troop behaviour | ✅ user `2026-12-22` (R-4428) |

### 10.2 Classes

```mermaid
classDiagram
  class Ship { <<existing vehicle type>> launch point }
  class CarrierStock { <<NEW, unmanaged, recorded>> live counts per type }
  class CarrierStockDto { <<NEW TKB, generalises DroneStockDto>> type to count }
  class ShipToShore { <<NEW play on the ship>> answers wave requests }
  class Company { <<existing unit>> top commander of the landing force }
  class MissionPlanQueue { <<existing>> AmphibiousAssault then ground tasks }
  class AmphibiousAssault { <<NEW company play>> owns the landing table }
  class LandingTable { <<NEW params>> beach lanes, H-hour, waves }
  class Squad { <<existing unit>> }
  class StowedAboard { <<NEW authored component>> the ship, the composition }
  class WaveGroup { <<runtime unit>> created per wave, dissolved after }
  class BoatWave { <<NEW play>> rendezvous, line of departure, run in, beach, pull back }
  class BoatCrew { <<NEW steps, CE-13099>> MoveBoat Beach PullBack Return }
  class NavalMotionModel { <<existing>> + Beach NV-9 }
  class VehicleOpenings { <<existing>> the ramp }
  class EntityCreationRequest { <<existing>> the one creation path }
  class InitialPassengersIntent { <<existing>> men created aboard }
  class SquadSop { <<existing>> + get out when beached and ramp open }
  class CompanyAttack { <<existing>> objectives, base of fire, assault }
  Ship --> CarrierStock
  Ship --> CarrierStockDto : its type
  Ship --> ShipToShore : runs
  Company --> MissionPlanQueue
  MissionPlanQueue --> AmphibiousAssault : task 1
  MissionPlanQueue --> CompanyAttack : a later task
  AmphibiousAssault --> LandingTable
  AmphibiousAssault ..> ShipToShore : requests a wave
  Squad --> StowedAboard : until landed
  ShipToShore ..> EntityCreationRequest : boats and men
  EntityCreationRequest ..> InitialPassengersIntent
  ShipToShore --> WaveGroup : creates
  WaveGroup --> BoatWave : runs
  BoatWave --> BoatCrew
  BoatCrew --> NavalMotionModel
  BoatCrew --> VehicleOpenings
  Squad --> SquadSop
```

*What the picture shows that prose hid:* the ship and the company are two TOP commanders with one request between them — the ship owns HOW (boats), the
company owns WHO and WHERE (the landing table) and everything after; the only new pieces are three plays, one generalised stock, one authored marker and
the beach step — the creation path, the passengers, the ramp, the dismount and the attack all exist.

### 10.3 Sequence — one wave, then the attack

```mermaid
sequenceDiagram
  participant O as the operator's plan
  participant C as Company - AmphibiousAssault
  participant S as Ship - ShipToShore
  participant G as genesis - creation
  participant W as WaveGroup - BoatWave
  participant N as NavalMotionModel
  participant Q as the squads - SOP
  O->>C: task 1 AmphibiousAssault with the landing table
  C->>S: request wave 1 - squads A and B, lane 1
  S->>G: create 2 landing craft with crews, A and B aboard
  S->>S: stock minus 2
  G-->>S: boats and men exist
  S->>W: a WaveGroup runs BoatWave
  W->>N: rendezvous, cross the line of departure, run in
  W->>N: beach on lane 1
  N-->>W: Beached
  W->>W: open the ramps
  Q->>Q: beached and ramp open - get out
  Q-->>C: ashore - staff reports
  W->>N: pull back, return to the ship
  W-->>S: boats back into the stock
  C->>S: request wave 2 - after wave 1 beached
  C->>C: all squads ashore - consolidate at the beach
  C-->>O: task finished
  O->>C: task 2 move to the assembly area, task 3 CompanyAttack the houses
```

### 10.4 Who runs what each frame

```mermaid
graph TD
  subgraph CGF["CGF brain node"]
    MD["MissionDirectorSystem - advances the company plan"]
    CP["company play AmphibiousAssault, later CompanyAttack"]
    SP["ship play ShipToShore"]
    WP["WaveGroup play BoatWave"]
    SQ["squad SOP and plays"]
    GEN["GenesisMaterializationSystem - creation, passengers"]
  end
  subgraph SIM["SimHost"]
    NM["NavalMotionModel + HullFloat - beach NV-9"]
    OP["vehicle openings - the ramp"]
  end
  MD --> CP
  CP --> SP
  SP --> GEN
  SP --> WP
  WP --> NM
  WP --> OP
  SQ --> OP
```

*Caption:* every brain piece runs on the CGF node and every motion piece on the SimHost — the same split as every vehicle today; nothing new is scheduled
anywhere, the new plays run inside the existing play runner.

### 10.5 In a scenario — what the author writes

| what | how |
|---|---|
| the ship | one entity of a ship type; its type's stock gives the boats (e.g. landing craft × 4, speedboat × 2), the scenario may override the counts; its launch point is on the type (or authored) |
| the landing force | the company → platoons → squads as UNIT entities, as today (no men); each squad gets `StowedAboard { ship, composition }` (⏳ NV-20) |
| the company's plan | ① `AmphibiousAssault` { H-hour, lanes (beach points), waves: [{ when: time \| after wave k beached, boat type, squads, lane }] } ② `Move` to the assembly area ③ `CompanyAttack` { objectives = the houses } — each advanced by `finished` |
| the enemy | defenders in the houses, as in any attack scenario (`SquadDefend`, window posts) |

### 10.6 Feature scenarios *(`scenarios/demos/naval/`, `coast`; R = realism, F = feature)*

| scenario | what | machine rows |
|---|---|---|
| `nv-wave-landing` | one wave: 2 landing craft, 2 squads, lane 1 | F 2 boats exist beside the ship before 10 s · F both Beached before T · F every man of both squads on land before T + 60 s · R never a man out of a boat afloat · F both boats back at the ship and removed (stock +2) before T2 |
| `nv-two-waves` | wave 2 starts after wave 1 beached | F wave 2's boats created only after wave 1's first Beached · F all 4 squads ashore |
| `nv-speedboat-wave` | speedboats, no ramp | F the men leave over the side and wade ashore · R never a man swimming in water deeper than he can wade by choice |
| `nv-landing-then-attack` | a company lands in two waves, moves to an assembly area, attacks two defended houses | F the company's plan reaches `CompanyAttack` · F the assembly area reached · realism rows from the realism pack (no man upright in the open in an enemy's sight …) · outcome band, never blocking (R-3130) |

### 10.6a The rows, written FIRST *(the checks grammar; ⚠ = a cue CE-13113 adds; names per NV-20)*

`nv-wave-landing` — the ship *LHD*, company *Alpha* → squads *Alpha 1*, *Alpha 2* stowed aboard; wave 1 = 2 × LCM, lane 1 at the beach point B:

| # | row | kind |
|---|---|---|
| 1 | ⚠ `count` of LCM-type entities ≥ 2 within 10 s, both `near` the ship's launch point (≤ 60 m) | F |
| 2 | `field` *Alpha 1 Rifleman 1* exists and `embark` is true (aboard) at its first frame — never on the ship, never in the water | F |
| 3 | `never` `embark` false for any *Alpha** man while his craft's `HullState` ≠ Beached | R (strict) |
| 4 | `field` both crafts `HullState` == Beached, `near` B ≤ 40 m, before T | F |
| 5 | every *Alpha 1* / *Alpha 2* man `embark` false, `near` B ≤ 60 m, on land (⚠ an "on land" cue), before T + 60 s | F |
| 6 | `never` a man `Swim` | R |
| 7 | both crafts gone (⚠ `exists` false) and the ship's stock back at its start (⚠ `field` on `CarrierStock`) before T2 | F |
| 8 | the company's plan reaches task 2 (⚠ `field` on `MissionPlanQueue` current index) before T + 120 s | F |

`nv-two-waves` — rows 1–5 per wave + ⚠ wave 2's first craft created only AFTER wave 1's first Beached (an `after` anchor). `nv-speedboat-wave` — rows 1–6 with speedboats; row 5 via `OverSide` + wading; R `never` a man swimming where the depth exceeds wading (⚠). `nv-landing-then-attack` — rows 1–8, then F the assembly area reached, F the company's plan at `CompanyAttack`, the realism pack rows (strict), the attack's outcome as a band (never blocking, R-3130).

### 10.7 Work *(filed `2026-12-22`; ⭐ order: the scenarios FIRST — user: "Maybe make the tests first")*

| id | lane | what | needs |
|---|---|---|---|
| ⭐ **CE-13113** | behaviors (+ coordinator rows) | **FIRST**: the four §10.6 scenarios and their `checks.json`, from the §10.6a rows — authored before the code, red until it lands; each lane's acceptance | `coast` (CE-13104) |
| **CE-13107** | backend | NV-9 `Beach` + `HullState` Beached (bow on the bed, held); a beached craft pulls back on order | CE-13094 |
| **CE-13108** | backend | a vehicle CREATED MID-RUN with men aboard (`InitialPassengersIntent` on a runtime `EntityCreationRequest` — one rail); a boat returned into a stock (the entity removed) | — |
| **CE-13109** | behaviors | NV-16 the ONE generic carrier stock (`CarrierStockDto` + `CarrierStock`); the drone code moved onto it (its rails unchanged) | — |
| **CE-13110** | behaviors | NV-20 `StowedAboard { ship, composition }` on an authored squad; its men created into the squad, deterministically named; the ship's stock of troops is the set of squads stowed aboard it | CE-13108 |
| **CE-13111** | behaviors | `ShipToShore` (ship) + `BoatWave` (wave group) + the `BoatCrew` steps — re-scopes **CE-13099** | CE-13107, CE-13108, CE-13109 |
| **CE-13112** | behaviors | `AmphibiousAssault` + the landing table (company) + NV-23 the SOP's beached-and-ramp-open trigger — re-scopes **CE-13100** | CE-13110, CE-13111 |
| **CE-13114** | ui | the editor: a squad's *Stowed aboard* field and the landing table form on the company's plan task | CE-13110, CE-13112 |
| *CE-13098* | backend | NV-12's lowering — ⏭ later realism, not on this path | — |

### 10.8 Claim table *(what the leans rest on)*

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| a commander creates a unit at run time, then gives it a play | ✅ `OneManCommand.cs:37-54`, `DroneStrikeGroups.cs` | ✅ R-4424, Drone War §14.10 DW-28 |
| a vehicle can be created with men aboard | ✅ `GenesisMaterializationSystem.cs:71-101` (`InitialPassengersIntent`, any entity carrying it) · ⚠ proven at LOAD only — a mid-run creation needs one rail | ⛔ searched `docs/`: no design for a mid-run creation with passengers |
| a squad gets out by itself when its transport lands | ✅ `ua-air-assault` passes | ✅ Air Ops (CAPABILITIES "Air assault") |
| squads and platoons are abstract unit entities, men join by `UnitSubordinate` | ✅ `of-platoon-attack` (TKB 305 / 302 units without bodies) | ✅ Command Chain §1a |
| a mission plan lives on the TOP commander and advances by `finished` | ✅ `MissionPlanQueue`, `MissionTriggerHelper.ResolveTrigger` | ✅ Command Chain §7b |
| a company attacks up to 4 objectives with fires and a base of fire | ✅ `CompanyBehaviors.cs:28-67` (`CompanyAttackPlan`, `MaxObjectives = 4`) | ✅ City Battle §6 |
| beaching | ⛔ not built (no `Beached` in code) | ✅ NV-9 |
| a squad authored with no men yet, created later into it | ⛔ not built — NV-20 is new | ⛔ searched: none (aggregated units materialise men, but split one level at a time on contact — a different trigger) |

### 10.9 Independent review `2026-12-22` — findings and what changed *(a read-only reviewer; spot-checked by the coordinator: `AirHolds.cs:101`, `CombatEffective.cs:58-60`, `CompositeMembers.cs` confirmed)*

**Folded — corrections inside the approved idea (they override §10.1–§10.7 where they differ):**

| # | finding | ⭐ the design now says |
|---|---|---|
| A1 | `AirHolds.OnTheGround` is true for anything not flying (`AirHolds.cs:101`) ⇒ the SOP's under-fire dismount (`SquadDismountBehavior.cs:154, :330-342`) puts a squad out of a stopped boat into deep water — ⚠ also live today for §9d's boats | a hull AFLOAT is not "on the ground" — only Beached / Aground; a rail: an afloat LCM's squad under fire stays aboard. ⇒ **CE-13115** (now, independent of §10) |
| A3 | "men created aboard" via two requests cannot work — `InitialPassengersIntent` needs the men's ids and runtime creation returns none (`DroneStrikeGroups.cs:23`) | ⭐ **ONE boat request carries its load**: the creating system spawns the boat's men in the same request, seated by the boat's pre-allocated id (the seat-preset precedent, `CreateEntityRequestSystem.cs:444-494`) and subordinated to their squad. CE-13108 re-scoped to that |
| A4 | a squad with no men reads as WIPED OUT (`CombatEffective.cs:58-60`) ⇒ stowed units go Black, the centroid breaks | a stowed unit is neither in the fight nor destroyed: `CombatEffective` and `UnitCentroidSystem` skip a unit marked stowed (CE-13110) |
| A5 | `AmphibiousAssault` never finishes if a boat sinks or stock runs short | done when every squad of the table is ashore **or out of the fight**; Succeeded when ≥ the table's `minLanded`, else Failed (the plan's existing Failed path, `MissionDirectorSystem.cs:122-147`); a give-up time; short stock ⇒ the wave WAITS for returning boats |
| A6 | a mid-run save writes the created men AND the stowed marker ⇒ a reload creates the squad twice | `StowedAboard` is removed the moment the squad's men are requested; a save-mid-run-and-reload rail |
| A7 | `StowedAboard { ship, composition }` would be managed (a recorded-component rule breach) | unmanaged `StowedAboard { EntityLink Ship }`; the composition is the squad's TKB composition |
| B1 | NV-20's naming is not new: `CompositeMembers.Of` already creates a unit's men named `<unit> [A\|B ]<role> n` | ⭐ REUSE `CompositeMembers` / `SpawnMembers` with a "seated in a host" variant — ⛔ no third naming scheme (ruling 9). Names follow it (e.g. *Alpha 1 A Rifleman 2*) |
| B2 | "the ship — an existing vehicle type" is false: only the four boats exist | a SHIP type (TKB, launch point BESIDE the hull, a picture for the IG) ⇒ **CE-13116** backend, + unreal-ig's model |
| B3 | NV-23's new SOP trigger duplicates built behaviour: the SOP dismounts on the carrier's `Unloading` phase (`SquadDismountBehavior.cs:164`), a ramp disembark waits for the ramp (CE-3746) | ⛔ no new trigger: a beached craft holds `NavigationPhase.Unloading` (CE-13107) |
| B5 | parallel safety unstated; the copied name lookup builds a query per call (`DroneStrikeGroups.cs:281`) | the ship's creation and the company's stock read are follow-ups / declared reads; the query built once (no per-frame allocation) |
| B6 | NV-16 renames a REPLICATED, recorded component (`dtDroneStock 274`, 4 slots) | ⭐ EXTEND the existing component (its slots to 8, its drone counters kept, a boat type allowed) — ⛔ no rename; the wire / recording change is stated in CE-13109 |
| C | rows not expressible: no `count` / `exists` cue, boats unnamed, created units not in `later`, row 3 a cross-unit condition, row 3 wrong for speedboats, `*Alpha 1` matches too much | boats named `<ship> W<wave> <type> <n>` (e.g. *LHD W1 LCM 2*); created entities listed in `later`; cues to add: `exists`, a carrier's hull state (the CE-3746 cue); row 3 does not apply to speedboats; name patterns with the `fighting` filter; row 8 uses the existing `task` cue |

**✅ The reviewer's design-level points — ACCEPTED as leaned by the user `2026-12-22` (*"Accepted"*, R-4429):**

| # | point | lean |
|---|---|---|
| R-1 (A2) | two TOP commanders cannot talk: staff requests only go UP the chain (Command Chain §8d); "nothing reads another brain" (`CompanyBehaviors.cs:83`) | ⭐ the ship is a SUPPORT ASSET of the landing force: a new `RequestKind.Lift` answered by the ship's `SupportCommand`-style staff (the drone HQ's own route, Drone War §14.10a); the wave group REPORTS beached / landed to the company |
| R-2 (B4) | the company reaches past its platoons: the table names squads, but `CompanyAttack` orders platoons | ⭐ the landing table is per PLATOON (its boat teams); a platoon task `Land` reports to the company |
| R-3 (D) | waves only "after wave k beached" leave long gaps; doctrine runs scheduled waves at fixed intervals | ⭐ a wave starts at H + offset (scheduled) **or** on call; "after k beached" stays as on-call |
| R-4 (D) | a 360 at the waterline is backwards: first waves push INLAND to clear the beach | ⭐ "ashore" = past a BEACH EXIT line the table names; the platoon consolidates there, not at the water |
| R-5 (D) | boats: capacity (LCM 11 troops vs a 9-man squad; a speedboat 4) | ⭐ one squad per LCM; on speedboats a squad splits by fire team (2–3 boats), its leader with team A |
| R-6 (D) | realism left out: pre-landing fires and smoke, escorts (the Swift / CB90 exist), evasive run-in, an abort for a damaged craft, a launch rate (N boats at once), a damaged boat returning repaired | ⭐ later — each a separate row; the first slice keeps a launch rate (one boat per 20 s, spaced) and a damaged boat stays out of the stock |
| R-7 (D) | the company HQ is body-less and sits at its units' centroid — at sea while aboard | ⭐ accept: the centroid counts only landed units; a physical company HQ (a commander man) is later |
| ⚠ | not verified by the reviewer: that a runtime-created boat's motion is owned by the SimHost; that `NavalMotionModel` publishes `NavigationStatus` | one rail each before CE-13111 |

**CE-13108 AS BUILT — proved across nodes** *(backend, `2026-12-22`)*. One request with a `CarriedLoad` made on the brain seats its men in the boat's
free passenger seats on EVERY node: brain, muscle and player each see the boat, the three men in its list and tagged with it, their names from the load
and their squad. Rail `WeaponSystemsAcrossNodesTests.CE13108_ABoatAskedForWithItsMen_…` (red with the load ignored by the creation). ⚠ The load's
squad id is the squad's RUNTIME network id (`NetworkIdResolver.RuntimeNetworkIdOf`) — a scenario file's id is renumbered at load and names nobody.
The boat's return into the stock is behaviors' (`ShipToShoreTests`).

### 10.10 CE-13110 — the STOWED squad: the readers *(behaviors `2026-12-22`; build-state: BUILT (marker + readers) — removal on request with CE-13111)*

📐 **INVENTORY** (`2026-12-22`): `search_graph` `.*(Stowed|CombatEffective|UnitCentroid|CompositeMembers).*` Class → 2 (`CombatEffective`, `UnitCentroidSystem`);
`CompositeMembers` found by text (`Hrot.Core/MapDefinitions/Tkb/CompositeMembers.cs`); `grep CombatEffective.IsInTheFight` → **52 callers**. ⚠ Coverage could not be
checked (CLI). ⭐ A squad with NO men already reads **not in the fight** (`CombatEffective.cs:58-60`: an emptied roster) — right for every caller that asks *"may it
fight / be ordered?"*. ⛔ Wrong only for the readers that take *"not in the fight"* to mean **DESTROYED** — those are A4's three:

| reader | today, for a squad with no men | stowed ⇒ |
|---|---|---|
| `UnitStrength.ColourOf` (`UnitStrength.cs:38`) | **Black** | ⭐ **Green** — its men exist only on paper: the squad is at its authorised strength |
| `CommanderFeedSystem` (`:557`, `:581`, `:671`) | reports *"out of the fight"* (`combat-ineffective`), drops it from the force | ⭐ silent; kept in the force |
| `UnitCentroidSystem` (`:73`) | skipped by the parent (not in the fight); its own centroid kept (no live man) | ⭐ unchanged for the parent; ⭐ its own position follows its SHIP (so a map symbol sits on the ship) |

```mermaid
classDiagram
  class StowedAboard { <<NEW unmanaged, recorded, scenario-authored>> EntityLink Ship }
  class CombatEffective { <<existing, FDP Squad>> IsInTheFight() unchanged · +IsStowed(view, unit) }
  class UnitStrength { <<existing>> ColourOf(): stowed => Green }
  class CommanderFeedSystem { <<existing, CGF>> out-of-the-fight event: skips a stowed squad }
  class UnitCentroidSystem { <<existing>> a stowed squad's own position = its ship's }
  class ShipToShore { <<CE-13111>> a wave's request: removes StowedAboard, asks CE-13108 for the boat + its men }
  CombatEffective ..> StowedAboard : reads
  UnitStrength ..> CombatEffective : IsStowed
  CommanderFeedSystem ..> CombatEffective : IsStowed
  UnitCentroidSystem ..> StowedAboard : the ship
  ShipToShore --> StowedAboard : removes it as the men are requested - A6
```
*What the picture shows that the prose hid: ONE question (`IsStowed`) and three readers — not a fourth meaning of "in the fight". `IsInTheFight` stays as it is,
so the 49 callers that ask "may it fight?" need no change.*

| ⭐ rule | why |
|---|---|
| `StowedAboard` crosses the wire by the `PlaceRequest` recipe (descriptor · translators · pack · descriptor map · ownership bit — the Brain group) | the commander's feed and the strength colour are read on other nodes than the squad's brain |
| removed in the SAME step that requests the men (A6) | a save between them would hold neither twice |
| ⛔ no men, no `UnitRoster` members, authored | the composition is the squad's TKB composition (A7) — never stored twice |

**AS BUILT** *(`2026-12-22`)*

| piece | where |
|---|---|
| `StowedAboard { EntityLink Ship }`, component **102** (⛔ was 97 — aero's RunwayLog took 97 first; moved `2026-12-22`) (max + 1 = 500 is the test-only range), recorded + scenario-saved | `Fdp.Toolkits/Squad/Components/StowedAboard.cs`; registered in `HrotSharedComponentRegistry` |
| wire: `dtStowedAboard` **278**, `EntityStowedAboard { EntityId, ShipNetworkId }`, Brain group; the translator pair reuses the drone-state base (the `DroneHqLink` shape) | `EntityStowedAboardTranslators.cs`, `SharedTranslatorPack` |
| `CombatEffective.IsStowed` (`IsInTheFight` unchanged) | `CombatEffective.cs` |
| Green | `UnitStrength.ColourOf`, and `StaffComposerSystem.StrengthOf` (its no-roster guard returned *unknown* before reaching `ColourOf`) |
| the commander's feed: no *out of the fight* event, `inFight` on the board, order kept in force | `CommanderFeedSystem` |
| a stowed squad stands at its ship, placed BEFORE the roster pass so a platoon over it reads this frame's position | `UnitCentroidSystem` |

⚠ **SUPERSEDED premise** (the table and prose above): an authored squad with no men has **no `UnitRoster` at all** (one is added when the first man joins), so
today it reads **in the fight** (`CombatEffective.cs`, *composition unknown*), colour *unknown*; *"not in the fight"* holds only for an EMPTIED roster.
`IsStowed` covers both. The parent platoon therefore does **not** skip a roster-less stowed squad: it counts it (its centroid follows the ship; its strength
counts it as one man).

⚠ **Open for CE-13111**

| gap | |
|---|---|
| removing `StowedAboard` does **not** replicate — neither `DroneHqLink` nor `AirWatch` carries a removal. The in-repo pattern that does is `EntityAboard`'s `Active = 0` sample | a remote node would keep the squad Green / on the ship |
| between the removal and the men arriving, a squad with an emptied roster reads *out of the fight*, and the feed's event latches (`SeatRuntime.OutOfFight`) | remove the mark when the men are there, or not before |
| a platoon whose squads all have EMPTIED rosters and are stowed is not itself marked: it sums 0 authorized → Black / out of the fight | mark the platoon, or make `IsStowed` answer for it |
| the save-mid-run-and-reload rail (A6) needs the removal — only the authored mark's scenario round trip is railed now | |

### 10.11 CE-13111 / CE-13112 — how the landing force's request reaches the ship *(behaviors `2026-12-22`; build-state: READY-TO-BUILD — D-1 and D-2 ✅ APPROVED by the user `2026-12-22`: "approved")*

⭐ **CE-19048 (aero, `2026-12-26`):** a submarine uses this path too, surfaced only; a squad takes as many boats as it needs; it leaves the beach in line ([DESIGN_Undersea_Warfare §10.7](../undersea/DESIGN_Undersea_Warfare.md)).

📐 **INVENTORY** (`2026-12-22`): `search_graph` `.*(DroneStrikeGroup|SupportCommand|RequestKind|StrikeRequest).*` Class ⇒ 5 (`SupportCommandBehavior` + its
params/state/DTO); ⚠ the graph predates `DroneStrikeGroups` (grep: `Brains/DroneStrikeGroups.cs`, `DroneStrikeGroupSystem`, `PendingStrikeGroups`). grep:
`RequestKind` (`Squad/Command/CommandReports.cs:59` — Casevac … Engineers, no `Lift`), `CarriedLoad` (`EntityCreation/SeatPresets.cs:96`, consumed in
`CreateEntityRequestSystem.cs:255, :357, :489`). Coverage could not be checked (CLI).

**What the code allows** — three facts that decide the route:

| fact | where |
|---|---|
| a staff request travels only UP its unit's chain; the answering HQ's `SupportCommand` reads it from ITS picture | `CommandPictureOps.FirstRequest` (`SupportCommandBehavior.cs:111`); Command Chain §8d |
| in `sr-ship-raid-quiet` the Raid Platoon is the TOP commander and the ship is in nobody's chain | the scenario |
| the drone HQ answers a strike by writing its OWN stock and asking creation — `DroneStrikeGroups.Request(world, hq, …)` called on the HQ's own tick | `DroneStrikeGroups.cs:39` |
| a carried load's men are named after their TYPE (`presetTemplate.Name`, "Rifleman") — not `<squad> <role>`; F3's `*Raid ` cannot match them | `CreateEntityRequestSystem.cs:475` |

| ✅ decision (approved) | ⭐ the answer | rejected — one line each |
|---|---|---|
| **D-1 the route of the Lift** (R-1 says "`RequestKind.Lift` answered by the ship's `SupportCommand`-style staff") | ⭐ **the ship is the landing force's SUPPORT HQ in the ORBAT**: the scenario subordinates the landing force's top unit (here the platoon) to the ship (`UnitSubordinate` → the ship), so the platoon's `Lift` request travels UP to it by the built route and the ship's `ShipToShore` task answers it from its own picture — writing its own stock, asking the creation, exactly as the drone HQ does. Ashore nothing changes: the platoon still runs its own plan (it is the top of its plan, CC §7b) | a direct call from the platoon's play into the ship (a cross-entity write; "nothing reads another brain") · a sideways staff route (a new mechanism for one case) |
| **D-2 the created men's names** | ⭐ `CarriedLoad` gains the men's NAMES (`<squad> <slot>`, `CompositeMembers`' scheme, B1) — a cross-lane edit in backend's `SeatPresets.cs` / `CreateEntityRequestSystem.cs:475` | a rename after creation (two writes) |

**The build (first slice — `sr-ship-raid-quiet`):**

```mermaid
classDiagram
  class AmphibiousAssault { <<NEW platoon behaviour>> Lane, GiveUpSeconds ; raises ONE Lift, Running until every squad is ashore }
  class ReportQueue { <<existing>> Enqueue a staff report up the chain }
  class RequestKind { <<existing enum>> + Lift = 7 appended }
  class CommandPicture { <<existing>> Requests, folded by StaffInboxSystem }
  class ShipToShoreSystem { <<NEW serial system, CGF pack>> answers Lift, settles waves, recovers boats }
  class DroneStock { <<existing, CE-13109>> boat types and counts }
  class StowedAboard { <<existing, CE-13110>> removed when the squad is launched }
  class PendingWaves { <<NEW managed, brain-local, NoReplay>> boat names, lane, asked at }
  class CarriedLoad { <<existing, CE-13108>> + Names (D-2) }
  class CompositeMembers { <<existing>> the squad's men and their names }
  class CommandOrders { <<existing>> Order Move }
  AmphibiousAssault ..> ReportQueue : Lift at the lane
  ReportQueue ..> CommandPicture : the ship's (D-1)
  ShipToShoreSystem --> CommandPicture : reads, Answered
  ShipToShoreSystem --> DroneStock : take, put back
  ShipToShoreSystem --> StowedAboard : remove
  ShipToShoreSystem ..> CarriedLoad : one boat request per squad
  CarriedLoad ..> CompositeMembers : types and names
  ShipToShoreSystem --> PendingWaves
  ShipToShoreSystem ..> CommandOrders : each boat Move to the lane, then home
```
*What the picture shows: ONE new behaviour (the platoon's) and ONE new system (the ship's side); the request, the picture, the stock, the stowed marker,
the creation with men aboard, the names and the move order all exist. The disembark is the squads' own SOP on a beached craft (B3, `Unloading`).*

```mermaid
sequenceDiagram
  participant P as Raid Platoon - AmphibiousAssault
  participant S as the ship - ShipToShoreSystem
  participant G as creation - CreateEntityRequestSystem
  participant B as each RHIB
  participant Q as each squad - SOP
  P->>S: Lift at the lane (staff report, up the chain - D-1)
  S->>S: per stowed squad of the requester: stock minus 1, StowedAboard removed
  S->>G: RHIB named ship W1 RHIB n, its CarriedLoad - the squad's men, named (D-2)
  G-->>S: boat and men exist (found by name, as the strike groups)
  S->>B: Order Move to the lane point
  B->>B: beach (CE-13107) - phase Unloading
  Q->>Q: out over the ramp or the side - their SOP
  S->>B: nobody aboard - Order Move to the launch point
  S->>S: near the ship - boat removed, stock plus 1
  P->>P: every squad out and on land - Success
```

```mermaid
graph TD
  CGF["CgfLogicPack - the brain node"] -->|registers, serial, after the staff inbox| SS[ShipToShoreSystem]
  CGF -->|the brain phase| AA[AmphibiousAssault on the platoon]
  AA -->|ReportQueue| INBOX[StaffInboxSystem folds into the ship's picture]
  INBOX --> SS
  SS -->|EntityCreationRequest| GEN["CreateEntityRequestSystem - the creating node"]
  SS -->|Order Move| BOAT["the RHIB's brain - its move order"]
  BOAT --> NAV["NavalMotionModel - SimHost (beaching, CE-13107)"]
```
*Who runs it each frame: the CGF pack on the brain node — the ship needs no task of its own (the system answers for every ship with a boat stock whose brain is
here); the boats' motion is the SimHost's, as for every boat.*

| rule | value |
|---|---|
| one boat per squad (R-5: an RHIB seats a squad); the boat's type = the first boat type in the ship's stock | ⏳ speedboats split by fire team — later |
| the boat's name `<ship> W<wave> <type name> <n>` (NV-20, C); the wave counter = the ship's launches | the `later` names in the scenario |
| launch spacing: boats beside the launch point 15 m apart, one request each, all at once | ⏳ the 20 s launch rate (R-6) — later |
| short stock ⇒ the squads without a boat stay stowed; the request stays until a boat returns | A5 |
| a boat goes home when no live man rides as a passenger; back within 60 m of the launch point ⇒ removed, stock + 1; a damaged boat is not taken back | NV-18, R-6 |
| `AmphibiousAssault` ⇒ Success when every subordinate squad is launched and no man of it is embarked; Failure after `GiveUpSeconds` (600) | A5 (first slice: no beach-exit line yet, R-4 ⏳) |
| ⛔ parallel | the system is serial; the platoon's play writes only its own report queue |

🔨 **As built (`2026-12-22`, `c8aec79b70` + the beach exit)** — where it differs from the table above, and why:
- **the ship's side is a SYSTEM, not a task** (`ShipToShoreSystem`, CGF, serial): every ship with a carrier stock and a picture answers its Lifts — no task to author on
  the ship; the writes (its stock, its picture, the squads' marker, the creation) are serial ones.
- **one launch path**: `DroneStrikeGroups.Launch` (split out of `Request`, the drone path unchanged) creates the wave group and its boats; the group's settle, give-up and
  dissolve are the strike groups' (`DroneStrikeGroupSystem`; `IsWaveName` beside `IsStrikeGroupName`).
- **the wave's number** is the ship's launch count + 1 (unique and the same on every node; not consecutive per wave).
- **the launch point** is 45 m AHEAD of the ship (`DroneHqDto.LaunchForwardM`); ⏳ beside the hull (B2).
- **`CarriedLoad` lives in `Hrot.Core`** (same namespace) — behaviors does not reference `Hrot.Common`.
- ⭐ **OFF THE BEACH (R-4, first slice)**: 📐 the first run of `sr-ship-raid-quiet` — F1 F2 R1 F4 passed, but every man got out and STOOD IN THE SHALLOWS at the
  waterline, his brain doing nothing. ⇒ `AmphibiousAssault` sends each squad that is out of its boat to its BEACH EXIT — 40 m past the lane along the run-in (ship →
  lane), the squads 15 m apart — and is done when every squad is there.

### 10.12 CE-13114 — a landing force authored in the editor *(drone, `2026-12-26`, found walking tutorial T65, R-4436; the squad half BUILT, the landing-table form ⏳ ui)*

```mermaid
classDiagram
  class LandingForce { <<NEW static, Hrot.Presentation/Forms>> CarriesBoats · IsSquad · ShipOf · Fill · Stow · TakeOff }
  class HrotForms { <<existing>> Unit lists: + Stowed aboard }
  class UnitFacts { <<existing, extended>> TakesMembers : a unit, or a ship that CarriesBoats }
  class StowedAboard { <<existing, CE-13110>> Ship }
  class DroneStock { <<existing>> the ship's boats }
  class EditSteps { <<existing>> one undo step, on the owning world }
  class ShipToShore { <<existing>> reads the marker, launches, removes it }
  HrotForms ..> LandingForce
  UnitFacts ..> LandingForce : may this ship command
  LandingForce ..> DroneStock : a stock that holds a type moving on the water
  LandingForce ..> EditSteps : Stow, TakeOff
  EditSteps ..> StowedAboard : writes, removes
  ShipToShore ..> StowedAboard
```
*What it shows: nothing new reaches the simulation — the editor writes the marker CE-13110 already reads.*

```mermaid
sequenceDiagram
  participant A as author
  participant F as Unit form of the squad
  participant L as LandingForce
  A->>F: Stow aboard... picks the ship
  F->>L: Stow(squad, ship)
  alt no landing boats · other side · its men already on the map
    L-->>F: the reason, nothing written
  else
    L->>L: StowedAboard on the owning world, one undo step
    F-->>A: Ship - Submarine · its men appear when the ship launches its boats
  end
```

| decided | why |
|---|---|
| the row is one more `FormList` of the Unit form, beside *Commander* | the same shape as *Commander…* / *Carried by…*; no new widget, so no mockup of its own ([details forms](../../UX/DESIGN_Details_Forms.md)) |
| "a ship that can" = its stock holds a type with `LocomotionClass.Surface` | a drone carrier has a stock too, of drones |
| a squad with men on the map is refused | the wave CREATES its men: they would exist twice |
| `UnitFacts.TakesMembers` says yes to such a ship | D-1 puts the force's top unit under its ship; the ORBAT drop and *Commander…* ask this one test. ⛔ Before, both refused a ship |

Rails: `LandingForceTests.CE13114_*`.

