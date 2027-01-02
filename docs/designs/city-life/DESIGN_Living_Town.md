<!--STATUS
state: LIVE
build-state: BUILT (§5 as built) — R-4453 (Living City S0 + S1 approved for the overnight build); CE-13303 (templates), CE-13302 (the living-town terrain)
updated: 2027-01-01
current-answer: the whole file, with §5 (as built) winning where it differs · §6 the city building blocks (macros) — BUILT, ui (as built in §6a)
stale-below: the ⚠ D-12 fallback text in §2 and the "no vehicleRamps key until backend's parser lands" row in §1 — superseded by §5
known-rot: none
known-conflict: none
related-designs:
  - PLAN_Living_City.md — OWNS the stage plan; §6 D-1…D-25 are the defaults this design follows (D-1 a station is a terrain placement, D-6 the bay sizes, D-13 the vehicleRamps schema, D-14 living-town)
  - DESIGN_City_Pattern_Of_Life.md — OWNS what car parks / garages are FOR (§8, PL-13…PL-17); this design only builds them
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — OWNS the stations' roles (§16–§19: the bay, the stock, the roof pad); this design builds their buildings
  - ../../DESIGN_Building_Interiors.md — OWNS the template format; §3m (backend) adds doorKind and vehicleRamps, which these templates use
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS buried buildings and the underground-post / tunnel features; §2 here adds one more such feature
  - ../../DESIGN_Terrain_From_OSM.md — §16 imports OSM garages with the same Garage door
-->

# DESIGN — Living Town: the S1 buildings and the small terrain they stand on

🔒 User, `2026-12-28` (R-4453): *"i would like then to implement s0 and s1 autonomously overnight"*. Handoff: [HANDOFF_Coordinator_To_Terrain_Living_City_S1](../../blueprints/batches/HANDOFF_Coordinator_To_Terrain_Living_City_S1.md) rows 2–3.

## INVENTORY *(2026-12-28)*

| query | result |
|---|---|
| `ls assets/buildings` | 28 templates; ⛔ none is a car park, garage, hospital or station (`cinderella-garage` is a SHIP's vehicle deck) |
| `grep "tunnel-vehicle\|underground-post" FeatureKinds.cs` | the ground features dispatch at `FeatureKinds.cs:72-75` → `UndergroundFeatures.UndergroundPost` (a buried template + an inline ENTRANCE building with a stair shaft, `UndergroundFeatures.cs:286`) and `Tunnel` (a LEVEL corridor) |
| `TunnelTests.CE3601_AVehicleTunnel…` | a vehicle route through `tunnel-vehicle` into a pit — the vehicle layer passes a buried corridor |
| `assets/terrain/test-town` | the hand-authored precedent: `terrain.json` + a flat `world.geojson` (groundZ 0, no height file) + an `Fdp.RoadNetwork` `roads.json`; ⛔ never edited (116 scenarios) |
| template format | `house-2f` (storeys, walls with openings `{kind, at, width, doorId}`, `stairs {from,to,width}`, upper `floor` rings leaving the stairwell open) |

## 1. The templates *(`assets/buildings/`, written by ONE generator `scripts/gen-living-city-buildings.py` so every size below is a constant in one place)*

```mermaid
classDiagram
  class Generator { <<NEW scripts/gen-living-city-buildings.py>> one function per template · the D-6 constants }
  class Template { <<existing format>> footprint · storeys[walls, openings, stairs, floor] · roof }
  class GarageBay { <<a part, not a type>> inside ≥ 5.5 × 7 m · a Garage door 4.8 × 2.4 · storey ≥ 3.0 m }
  class VehicleRamp { <<D-13>> stairs shape · width 5 · slope ≤ 12° · the deck hole as floor rings }
  class CarPark { car-park: 2 decks · no doors · gaps · inner ramp · people stairs }
  class HouseGarage { house-garage: a 1-storey house + one bay }
  class Station { hospital · fire-station · police-station · news-station }
  Generator ..> Template : writes
  CarPark ..> VehicleRamp
  HouseGarage ..> GarageBay
  Station ..> GarageBay : 1 or 2 bays
  Template <|-- CarPark
  Template <|-- HouseGarage
  Template <|-- Station
```
*What the picture shows: nothing here is a new TYPE — every template is the existing format; the "bay" and the "ramp" are generator helpers, so the D-6
numbers live in one place and every station gets the same bay.*

| template | footprint (m) | storeys | the vehicle part | the people part |
|---|---|---|---|---|
| `car-park` | 32 × 40 | 2 decks, 3.0 m each, flat roof | ground: two 6 m `gap`s in the south wall (in / out); a ramp ground → deck 1 along the east side: width 5, run 20 (rise 3.0 ⇒ 8.5°), the hole in deck 1 authored as floor rings | a 1.2 m stair in the NW corner, both decks |
| `house-garage` | 16 × 9 | 1 storey 3.0 m | a bay 6.4 × 9 (inside 6.1 × 8.7) on the east end, a **Garage** door 4.8 in the south wall | the house 9.6 × 9 west of a dividing wall with a Single door into the bay; a Single front door |
| `hospital` | 34 × 22 | 2 × 3.5 m, flat roof (34 × 22 ≥ 15 × 15 pad) | an ambulance bay 6.4 × 9 on the SE corner, Garage door south | a **Double** main door (1.8) south; inner walls; a 1.4 m stair to storey 2 |
| `fire-station` | 26 × 16 | ground 4.0 m, upper 3.0 m | TWO bays 6.4 × 12 side by side, two Garage doors south | crew room west; Single doors; stair to the upper dorm |
| `police-station` | 24 × 18 | 2 × 3.5 m, flat roof (24 × 18 ≥ 15 × 15 pad) | one bay 6.4 × 9, Garage door south | Double main door; stair |
| `news-station` | 18 × 14 | 2 × 3.2 m, flat roof | one bay 6.4 × 9 (the van), Garage door south | Double main door; stair |

| rule | why |
|---|---|
| every Garage door: `doorKind: "Garage"`, width 4.8, `doorId` `bay` / `bay-1` / `bay-2`, `initial` `closed` | D-5 / D-6; the stations' launch opens it (backend, `DoorPassageSystem`) |
| doors face SOUTH (local −y); the placement rotates the building | one convention ⇒ the terrain places each with its bay toward a street and an 8 m straight drive (D-6) |
| ⛔ no `vehicleRamps` key until backend's parser lands (`git fetch origin backend`, grep `vehicleRamps` in `TerrainBuildingExpander`) — the car park's ramp is written as `stairs` of width 5 FIRST | D-12: a wide stairs entry may already bake on the vehicle layer; when the parser lands, the generator writes the SAME ramp under `vehicleRamps` (one flag) |
| ⛔ no roof access, no lift | S1 lands a helicopter on the roof surface (backend 1.12); a man reaching the roof is not asked for |

## 2. The underground garage — a GROUND FEATURE `underground-garage`

```mermaid
sequenceDiagram
  participant W as world / overlay (a Ground feature, template "underground-garage")
  participant F as FeatureKinds.OfKind
  participant U as UndergroundFeatures.UndergroundGarage NEW
  participant T as template "underground-garage" (one buried deck 20 × 30, 3.0 m)
  F->>U: at, heading
  U->>T: LoadTemplate, footprint
  U-->>F: ① the buried deck (kind building, buried, baseZ = lowest ground − 1.0 earth − 3.0)
  U-->>F: ② the RAMP SHAFT: an inline building against the deck's entrance wall — two side walls, open at the top end, its ramp from the deck floor up to the ground (width 5, ≤ 12°: run = rise / tan 10°)
```
*What the picture shows: the same composition `UndergroundPost` already makes (a buried template + an inline entrance building, `UndergroundFeatures.cs:286`),
with a vehicle ramp where the post has a stair — no new mechanism.*

| | |
|---|---|
| the deck | `assets/buildings/underground-garage.building.json`: 20 × 30, one storey 3.0 m, roof none (the earth is the lid), a 6 m `gap` in its +x wall (the ramp), a 1.2 m door in the far wall + a people stair shaft is ⛔ out of S1 |
| the ramp shaft | rise = ground − deck floor (≈ 4.0 m on flat ground) ⇒ run ≈ 22.7 m at 10°, width 5 + 2 × 0.3 walls; open at its top (no hut) |
| ⚠ D-12 fallback | if the wide-stair ramp does NOT bake on the vehicle layer, the shaft is replaced by a graded open cut (ground shape `grade`, CE-13133) + a short `tunnel-vehicle` from the cut's floor into the deck (the route `TunnelTests` proves) — measured first, the result recorded here |

## 3. The `living-town` terrain *(D-14; `assets/terrain/living-town/`, hand-authored like `test-town`)*

```mermaid
graph TD
  TJ[terrain.json: origin, roads.json, world] --> WG[living-town.world.geojson: flat, groundZ 0, bounds 300 × 300]
  TJ --> RJ[roads.json: Fdp.RoadNetwork]
  WG --> SQ[the square 40 × 40 at 150,150 · a cafe POI]
  WG --> B[Point buildings: hospital, fire-station, police-station, news-station, car-park, house-garage ×2, plain houses]
  WG --> UG[a FREE LOT x 215-290, y 70-135: a scenario places the underground-garage feature there]
  WG --> MK[no markers: @hospital-bay etc. are SCENARIO Point entities 8816]
```
*What the picture shows: the terrain is one small flat file set with no import step; the named points the handoff lists live in the scenarios that use them
(markers are entities, D-15) — the terrain gives the buildings their labels so a scenario can find them.*

| | |
|---|---|
| streets | a cross (x 150 and y 150, edge to edge) + a loop at ~95 m from the centre ⇒ the 60 m ring round the square crosses the cross 4 times (≥ 3, D-14); 7 m wide |
| placements | each station on a street, bay toward it, ≥ 8 m of straight drive; labels `hospital`, `fire-station`, `police-station`, `news-station`, `car-park`, `house-garage-1`, `house-garage-2` (D-3: a station entity's `@Key` = the label) |
| the café | a `poi` feature (§16 of the OSM design: `poiKind Venue`, `tag amenity=cafe`) on the square |
| ⚠ the underground garage | a ground feature is a SCENARIO entity (`TerrainFeature`, type 8818 — as `ug-underground-post` places its post); a terrain world has no ground features ⇒ D-14's "an underground garage" is met by a reserved lot, not by the terrain file (measured 2026-12-28: `grep underground-post assets/terrain` = 0, three scenarios place it) |
| filler | 7 plain houses (`house-2f`, `shop-2f`) so the streets read as a town |
| preview | `preview.jpg` by `scripts/thumbnails.py --terrains` (the one allowed image) |

## 4. Proof

| rail / check | |
|---|---|
| ⭐ each template EXPANDS and bakes (an expander rail per template: panel count > 0, every Garage door carries `doorKind`, width 4.8) | CE-13303 |
| ⭐ the vehicle layer covers each bay floor, both car-park decks (a route ground → deck 1 up the ramp) and the underground deck (a route from the street down the ramp) | CE-13303 — the route THROUGH a closed Garage door is backend's 1.2 rail |
| the generator | `scripts/gen-living-town.py` — asserts no building on a street, the square or the lot, no two overlapping, each 8 m off its kerb |
| ⭐ `living-town` loads in seconds and a vehicle routes from the square to every station's bay apron | CE-13302 |
| backend's `lc-*` scenarios load on it | CE-13302, when they exist |

## 5. ✅ AS BUILT *(terrain, `2026-12-29`; CE-13303, CE-13302)*

| this design said | as built |
|---|---|
| §1: the car park's ramp as width-5 `stairs` until the parser lands (D-12) | the parser is on `terrain` (behaviors `dd1cd94d6f`) and the car park uses **`vehicleRamps`**, which BAKES: a vehicle route street → deck 1 (rail). ⛔ The `--stairs-ramp` fallback was not needed and not measured |
| §2: a 6 m gap, a 5 m ramp with 2 × 0.3 walls | the shaft is the GAP's width (6 m, 5.7 m inside), the ramp 5 m at 10° with a 1 m landing at its foot |
| §2 open at its top | the shaft is a buried volume reaching 0.1 m over the highest ground under it, so the ground over it is AIR (the open cut), and one mouth covering the whole shaft waives the earth cover. No roof, no hut |
| §2 ⚠ graded-cut fallback | not needed — the wide ramp bakes on the vehicle layer |
| §4 bay-floor rail | each bay floor is on the vehicle mesh 4 m inside its door (a route THROUGH the closed door stays behaviors' CE-13292) |
| §4 `living-town` loads in seconds | world 0.07 s; with every navmesh layer 1.45 s (no tile cache); a vehicle drives from the square to the apron 8 m before every station's bay |

⚠ **Not built (UI, not in this design):** the editor's palette (`TerrainPicks`), the details view's underground list (`GroundFeatureDetailsView.IsUnderground` /
`UndergroundFacts`) and the name in `TerrainBirth` do not know `underground-garage` yet — a placed one would show the SHAPING form and the name "Raised ground".
A scenario file places it today.

Rails: `LivingCityTemplatesTests` (15 cases); red-proved: no vehicle ramp in the car park / in the shaft, and the terrain's `poi` feature refused.

## 6. City building blocks — macros a new city scenario is assembled from *(coordinator, `2027-01-01`; CE-13450 → aero, then ui; build-state: BUILT — as built §6a)*

> 🔒 **User, `2027-01-01`:** *"I need to make sure we can assemble new city scenarios from building blocks to avoid duplicating the same boilerplate scenario content,
> likely using macros … the director and all the HQs and dispatchers. As well as some police stations, hospitals and so on."* · *"yes, write it into the design and give it to aero."*

**INVENTORY** *(measured `2027-01-01`; grep + scenario reads; ⚠ `check_index_coverage` is not available through the CLI)*: city macros today — `services/emergency-services`
(ONE entity, the dispatch HQ), `services/background-crimes` (one marker), `macros/inject/` (six incidents). ⛔ No station macro: a police station is placed BY HAND in
28 `scenarios/demos/living-city/*` files, and most `lc-showcase-*` carry their own `Station_Hospital` (660) + `Station_Police` (662), their `TrafficDemand`
(8850), population / animal areas and patrol cars. ✅ Macros take `Args` (the header's `Args` list) and NEST (`city-battle/defender-company` holds three
`city-battle/militia-platoon` instances). ⭐ A station belongs to a building of ONE terrain: its scenario `@Key` equals the building placement's `label`
(`StationSites.cs`, D-3).

**The proven solution:** prefabs — a reusable piece placed with a few overrides, pieces nested into bigger pieces, and a level = a few prefabs + what is unique to it.
Adopted as MACROS (which are our prefabs: args, nesting, derived ids that repeat on replay). ⛔ Not a new "kit" file format — one mechanism (ruling 9).

```mermaid
classDiagram
  class MacroInstance { <<existing entity>> Macro path · Args }
  class StationBlock { <<NEW macros services/*>> police-station · hospital · fire-station · news-station · taxi-station }
  class TownServicesKit { <<NEW macros towns/NAME/services>> the dispatch HQ + every station at its own building }
  class TownLifeKit { <<NEW macros towns/NAME/life>> TrafficDemand · population areas · animal areas · background crimes · later director + household planner markers }
  class EmergencyServices { <<existing services/emergency-services>> the dispatch HQ }
  class BackgroundCrimes { <<existing services/background-crimes>> }
  class Scenario { a new city scenario = two kit instances + its own story }
  StationBlock : Args fleet counts, patrol on/off, patrol radius, building label
  TownServicesKit o-- EmergencyServices
  TownServicesKit o-- "4..5" StationBlock
  TownLifeKit o-- BackgroundCrimes
  Scenario o-- TownServicesKit
  Scenario o-- TownLifeKit
  MacroInstance ..> StationBlock : expands
```
*What the picture shows that prose hid: the only new thing is macro FILES; the town kits are nests of blocks, and a station block stays generic because the building
link is an argument, not a baked position.*

```mermaid
sequenceDiagram
  participant S as scenario load
  participant X as macro expansion (existing)
  participant K as towns/demo-city-green/services
  participant B as services/police-station
  participant T as StationSites (existing)
  S->>X: MacroInstance towns/demo-city-green/services
  X->>K: expand: the HQ + one MacroInstance per station
  K->>X: nested: services/police-station (Args building = its label, cars 4, patrol on)
  X->>B: expand: the station post with @Key = the building label, its stock
  B->>T: the launch asks TryBuildingOf(station) -> the building by label
  T-->>B: found -> cars appear at that building's bay
```
*What the sequence shows: the station finds its building only through its `@Key`; whether that key survives a NESTED expansion is step ① below — measured before
anything is built on it.*

| # | rule | ⭐ lean | rejected — one line |
|---|---|---|---|
| **BB-1** | the blocks | one macro per station kind under `services/`, args: cars of each type, patrol on / off and radius (police), `building` = the label of the building it stands at | one "all stations" macro — cannot be dropped into a town with a different set |
| **BB-2** | the kits | per terrain, `towns/<terrain>/services` and `towns/<terrain>/life`, anchored at the terrain's origin; first `demo-city-green` and `living-town` | kits without a terrain — the buildings and districts are the terrain's |
| **BB-3** | the building link | the station's `@Key` = the `building` arg; ⚠ if a nested expansion scopes or rewrites keys, the block writes the key from the arg after expansion — measure first (step ①) | baking positions into the block — it would fit one terrain only |
| **BB-4** | adoption | the existing Living City scenarios move onto the kits; a scenario keeps by hand only what is unique to its story | new scenarios only — the 28 copies would stay and drift |
| **BB-5** | later pieces | the taxi station block (with drone's CE-13444), the city director and household planner markers (when built) join the blocks / the life kit | — |

**Steps** *(one lane, in order)*: ① measure: a station inside a macro inside a macro still finds its building (its `@Key` after nested expansion) — a rail; ② the
station blocks; ③ the two kits for `living-town`, then `demo-city-green`; ④ move the Living City scenarios onto them; ⑤ a short authoring page: "a new city
scenario in two macros" (in `docs/`).

**Scenarios and success conditions** *(R-4277; the same check rows before and after — a golden may change only in ids and entity order, and the report says which)*

| scenario / rail | what it proves | machine rows — ALL must pass |
|---|---|---|
| **`bb-nested-station`** *(rail + feature test, `living-town`)* | a station two macro levels deep finds its building | ① the station's `@Key` after expansion equals its `building` arg · ② `StationSites.TryBuildingOf` finds that building · ③ its launch puts the vehicle at that building's bay (≤ 2 m), facing out · ④ a replay / second load gives the same entity ids |
| **`bb-town-kit-living-town`** | a scenario with ONLY the two living-town kits | ① every station of the kit stands at its own building · ② the dispatch HQ takes every station under it · ③ traffic runs (SUMO cars present), the population areas fill · ④ a witness call is answered by the nearest car of the right station (inject `traffic-accident`) · ⑤ no entity from the kit stands inside a building wall or on a carriageway |
| **`bb-town-kit-demo-city-green`** | the same on the nice city | rows ① – ⑤ as above |
| **`bb-args`** | a block's args are honoured | a police-station block with `cars: 2, patrol: on, radius: 300`: ① exactly two police cars in its stock · ② they patrol within 300 m · with `patrol: off` ③ none leaves until called |
| **the migrated scenarios** | the duplication removed | ① every `scenarios/demos/living-city/*` (and `lc-showcase-*`) that placed a station, the HQ or the traffic by hand now uses the kits — a rail counts hand-placed `Station_*` (660–664) and `TrafficDemand` (8850) entities in those folders: **0**, except where a scenario's story needs its own (named in the scenario's description) · ② every check row of each migrated scenario green before AND after, the same rows · ③ goldens: changed only in ids / entity order, said per scenario |
| **the smoke** | nothing else broken | `scripts/scenario-regression.sh --smoke` once before the hand-back |

### 6a. ✅ As built *(ui, `2027-01-01`; CE-13450; how to use it: [GUIDE_City_Scenario_In_Two_Macros](../../GUIDE_City_Scenario_In_Two_Macros.md))*

| the design above said | as built |
|---|---|
| BB-1 patrol on / off on the police block | `patrol` is a macro name: `services/police-patrol` (two CityPatrol cars on the street beside the post, `radius`) or `services/none` (default). A macro arg cannot switch an entity off, so "off" is the empty macro `services/none`; the same value leaves a station or a life part out of a kit |
| BB-2 `towns/<terrain>/services` | plus `towns/<terrain>/crowd` (the square's crowd, one area) so the life kit can leave it out. `demo-city-green` bakes no station buildings: its services kit places the four (`TerrainFeature`) with the posts |
| BB-3 | measured by aero: a nested station keeps its building's label as its `@Key` |
| BB-4 "kits" | the migrated scenarios use the BLOCKS (their posts stand where they stood; the kits' posts stand at the buildings' bays, which moves them). Labels kept as before (`police`, `news` — not living-town's building labels) |
| not in the design | **macro placement moved every station post about 2 m** (a post inside a building was "freed" from it). A station post, a control marker, a building and an area now stand where authored (`MacroExpansionSystem.LayerOf` / `BuildPlacement`) |
| the life kit's later pieces | the taxi block exists (`services/taxi-station`) and is not in a kit; director and household-planner markers join when built |

