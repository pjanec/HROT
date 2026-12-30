<!--STATUS
state: LIVE
updated: 2026-12-28 (Repeat dropped — Scenario_Macros §19.6) · 2026-12-28 (§5 revised after the macro review: crowds = population area ML-G4, ML-G5, LC preconditions) · 2026-12-28 (§5 the programme's macros; S1 gains ML-G1 the Repeat block) · 2026-12-28 (renamed Live City → Living City — "Live" is the engine's run mode; user: "or 'living city', whether name fits better") · 2026-12-28 (first version — coordinator; user: "make a plan for implementing this 'live city' programme, multiple stages, starting with the infrastructure")
build-state: PLAN — S0 + S1 APPROVED and READY-TO-BUILD (R-4453), dispatched with §6's defaults; S2…S6 wait on their decisions (§3)
current-answer: §1 the stages at a glance · §2 each stage · §3 the decisions each stage needs · §4 how a stage is done · §5 the programme's macros · ⭐ §6 the S0 + S1 build defaults (D-1…D-25), the lane order and file ownership
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Living_City_Everyday_Calls.md — S6: everyday calls and situations that reuse this at a smaller scale or stand alone (a UAV watches)
  - DESIGN_Living_Town.md — OWNS the S1 building templates (car park, garages, the four stations, the underground garage) and the living-town terrain (D-14)
  - ../../DESIGN_Scenario_Macros.md — OWNS macros and the macro library (§19); the Living City macros LC-1…LC-5 are listed there, built here (§5)
  - DESIGN_City_Pattern_Of_Life.md — OWNS the living city (PL-1…PL-20): activity spots, schedules, groups, jobs, car parks, garages, households, the hand-back
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — OWNS the incident and the response (IR-1…IR-38): civilians after a blast, dispatch, stations, the scene plan, roles, helicopters, door kinds
  - ../../DESIGN_Building_Interiors.md — OWNS building templates, doors and the vehicle layer's door rule the infrastructure stage changes
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS buried buildings, tunnels and lifts the garages build on
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — OWNS the stock (DW-27…DW-29) the stations generalise
  - ../../DESIGN_Scenario_Regression.md — OWNS the checks.json grammar stage S0 extends
-->
# PLAN — the Living City programme

> 🔒 **User, `2026-12-28`, verbatim:** *"Lets make a plan for implementating this "live city" programme. multiple stages, starting with the infrastructure (like
> the garages, vehicle door, vehicle ramps, template buildings with roles etc) we can build on later the next parts like the incidents and patter of life."*

⭐ **One programme, two designs:** the **living city** ([DESIGN_City_Pattern_Of_Life](DESIGN_City_Pattern_Of_Life.md), PL-) and the **incident response**
([DESIGN_Urban_Incident_Response](../urban-incident/DESIGN_Urban_Incident_Response.md), IR-; its §18 overrides earlier sections). The shared ground both stand
on is built FIRST, so neither has to wait on the other or build its own copy.

## 1. The stages at a glance

```mermaid
graph TD
  S0[S0 grammar for the new expect rows]
  S1[S1 INFRASTRUCTURE: doors, vehicle ramps, garages, car parks, station buildings, stock, types, markers, beacons]
  S2[S2 the city moves: spots, schedules, household cars, parking, hourly traffic, patrols]
  S3[S3 civilians after a blast + the dispatch HQ and stations answering]
  S4[S4 the scene: plan, cordon, medics, fire, the emergency run]
  S5[S5 the air and the edges: helicopters, witness calls, night, sound, strays, groups, jobs]
  S6[S6 the showcase, the smoke canaries, tutorials]
  S0 --> S2
  S0 --> S3
  S1 --> S2
  S1 --> S3
  S3 --> S4
  S2 --> S5
  S4 --> S5
  S5 --> S6
```
*What the picture shows: S1 is the only stage everything waits on; after it the living city (S2) and the incident response (S3 → S4) run in PARALLEL on
different lanes and meet again in S5 (witness calls, patrols answering, helicopters).*

## 2. Each stage

⭐ Every item names its lane, its design section, and the scenarios that prove it (R-4277: a feature works only when its scenarios pass). ⭐ Minimal data: the
small `test-town` terrain, or a new small one — never a big city (CLAUDE.md).

### S0 — the grammar *(backend; small; first because S2–S4 rows need it)*

| item | design | proves it |
|---|---|---|
| expect rows for: a share of units within a radius of a point or marker · a distance growing between two times · inside a building · facing away from a point · a SUMO edge's state · a wire bit · an ordering ("all A before any B") · near `@Marker` | Urban Incident §5, §14, §18.3; City Pattern of Life §6 | rails in `ScenarioChecksTests`; each row red-proved |

### S1 — INFRASTRUCTURE *(the base; four lanes in parallel)*

| # | item | lane | design | proves it |
|---|---|---|---|---|
| 1.1 | ⭐ **door kinds** `doorKind: Single / Double / Garage` on a template door — width and drawing differ, one door model | backend | Urban Incident §17, IR-33 | `ir-door-kinds` |
| 1.2 | ⭐ **vehicles through an open Garage door** — the vehicle layer passes it (the door-aware filter people use); ⚠ the hardest item, measured first | backend | City PL-17 · Urban Incident §18.4 | `pl-house-garage` (door half), a rail: a car drives into a garage and out |
| 1.3 | **`VehicleRamp`** in the building format (width and slope the vehicle layer accepts) | backend | City PL-15 | `pl-carpark-ramp` |
| 1.4 | **templates**: a car park (decks + inner ramps, no doors, stairs / lift), an underground garage (a buried building with a ramp down), a house with a garage, and the four station buildings (hospital, fire station, police station, news station — a ground-floor garage bay, roof helipads on the hospital and police station) | terrain | City PL-13, PL-14, PL-16 · Urban Incident §17 | `pl-carpark-ramp`, `pl-underground`, `ir-station-launch` (the bay half) |
| 1.5 | **station types**: TKB types wearing their template (`DeckLayoutDto`) + `StationDto` + stock (+ `HospitalDto`); placed from Add Entity | backend + ui (the picker) | Urban Incident §17 IR-31, §10 IR-19 | placing a hospital places the building, bay and stock |
| 1.6 | **the stock generalised** — the drone stock, launch and recovery for vehicles and helicopters (a Roslyn rename, never text); recovery removes the crew too, "home" behind a shut door / on the pad | backend | Urban Incident §16, §18 (IR-25, IR-29) | `ir-station-launch` |
| 1.7 | **new types**: ambulance, air ambulance, police helicopter, news helicopter, news van; `EmergencyServiceDto` on all emergency types; SUMO traffic entries for police car, fire engine, ambulance | backend | Urban Incident §17, IR-22, IR-30 | each type spawns and drives / flies |
| 1.8 | **beacon and siren**: an `EmergencyBeacon` light kind and socket, a light-group switch request, a `Siren` flag on topic 244, the DIS bits checked; a per-vehicle siren sound | backend | Urban Incident §3.5, IR-10 | `ir-beacon-wire` |
| 1.9 | **marker entities** — light point entities a scene or a city places; EQS names them in its slots; every map draws them | backend | Urban Incident §18, IR-37 | a query naming two markers |
| 1.10 | **one closed-road composition** — `BridgeClosureSystem`'s set as blockages ∪ area sources (a cordon later); the SUMO destination snap skips closed edges | backend | Urban Incident §18, IR-38 | a rail: a source closes edges without overwriting a blockage |
| 1.11 | **OSM import**: `amenity` (hospital, cafe, bench …), `shop`, `highway=bus_stop`, `aeroway=helipad`, `building=garage` as a garage with a door | terrain | City §4.1, PL-16 · Urban Incident §10, IR-36 | a small import keeps them |
| 1.12 | **a helicopter lands on a roof** — the rail no one has (the motion model supports it by construction) | backend | Urban Incident §10 | `ir-heli-from-roof` (the landing half) |
| 1.13 | **Unreal**: Double and Garage doors (the Garage panel rolling up), the station buildings, beacons, the new vehicle and helicopter models | unreal-ig | Urban Incident §17 IR-33, IR-22 | the IG draws them on a frame |

### S2 — the city moves *(behaviors + backend; after S1, alongside S3)*

| item | lane | design | proves it |
|---|---|---|---|
| activity spots derived at load, ONE vocabulary with SumoSharp's `PedPoiKind` | backend | City PL-1, PL-2 | `pl-spots` |
| schedules per civilian type; activities inside the Routine state (both civilian behaviours) | behaviors | City PL-3, PL-4 | `pl-schedule` |
| households and the car lifecycle — a car made in the garage for a trip, removed in a car park, and back | behaviors | City PL-18 | `pl-house-garage` |
| SUMO parking in car parks (`ParkingArea`, `ParkingController`); hourly demand; buses at stops | backend | City PL-5, PL-19 | `pl-sumo-parks`, `pl-bus` |
| city patrol police cars | behaviors | Urban Incident §16 IR-26 | `ir-patrol-answers` (the patrol half) |
| the calm hand-back of far civilians to SUMO | backend | City PL-12 | `pl-handback` |

### S3 — civilians after a blast, and the services answering *(behaviors + backend; after S1, alongside S2)*

| item | lane | design | proves it |
|---|---|---|---|
| civilians after a blast: drop flat, freeze or flee away, shelter away from the blast, walking wounded to a collection point | behaviors | Urban Incident §3.1, IR-11, IR-14 | `ir-blast-civilians` |
| a burst ignites burnable rooms (TKB threshold on the warhead) | backend | §3.6, IR-6 | `ir-blast-fire` |
| the ram-then-detonate composition | behaviors | §3.9 | `ir-ram-then-blast` |
| the dispatch HQ: emergency asset kinds, `RaiseRequest` (+ Rules gallery entry), stations as roster members, the `IncidentPicture` and the incident machine with timeouts and handover | behaviors | §18.1, IR-1, IR-3, IR-17, IR-20, IR-24, IR-25 | `ir-dispatch`, `ir-command-handover` |
| the station launches from its stock and recovers; Water_Jets F-5 closed | behaviors | §16, §18 | `ir-station-launch` |

### S4 — the scene *(behaviors; after S3)*

| item | lane | design | proves it |
|---|---|---|---|
| the scene plan on the HQ's EQS sensors: hazard, cordon posts on road crossings, RVP, access / exit, CCS, loading point, HLS, vehicle stands — the EQS pieces (road points, road crossings, people clear, off lane, hazard) | backend (EQS) + behaviors (planner) | §9, §18 | `ir-scene-plan`, `ir-no-run-over` |
| the emergency run: SUMO priority to the RVP, called in, our own path inside, priority home only with a P1 / P2 | behaviors | §16, IR-28 | `ir-priority-run`, `ir-staging` |
| police: first on scene, the cordon, warnings, SUMO walkers at the cordon become civilians | behaviors | §12, IR-18, IR-38 | `ir-police-cordon` |
| ambulance and paramedics: search, triage, kneel and treat (Stabilise through the Health owner), stretcher, CCS, load, hospital admission by message | behaviors | §12, IR-8, IR-9, IR-15 | `ir-medics-treat`, `ir-triage-transport` |
| fire: `FindEngineStand`, rescue first (C2), carry from danger (C3), water order (C7) | behaviors | §11, §12 | `ir-blast-fire` (the response half) |

### S5 — the air and the edges *(after S2 and S4)*

| item | lane | design | proves it |
|---|---|---|---|
| the watch orbit over the existing `AirFollower` orbit; police and news helicopters; the air ambulance to the hospital roof | behaviors | §12, IR-21, IR-27 | `ir-helicopters`, `ir-air-ambulance` |
| witness calls start the response from the city | behaviors | City PL-8 | `pl-witness` |
| groups walking and talking; jobs (vendors, shopkeepers, taxis) | behaviors | City PL-6, §4.6 | `pl-groups` |
| night: street lights, lit windows; rain response; strays; city sound beds; traffic pulling over, honking, panicking | backend + behaviors + unreal-ig | City PL-7, PL-9…PL-11 | `pl-night` |

### S6 — the showcase *(behaviors, then ui / tutorial lanes)*

`ir-cafe-bomb` (the whole chain on one square, in a living town) · one smoke canary per feature in `docs/smoke.json` · `CAPABILITIES.md` /
`capabilities.json` rows · the Catalogue §3a medic correction · tutorials (ui and tutorial lanes, R-4439).

## 3. The decisions each stage needs before it starts

| stage | needs approved | already approved |
|---|---|---|
| S0 | — | — |
| S1 | PL-13, PL-14, PL-15, PL-16, PL-17 · IR-10, IR-19, IR-22, IR-25, IR-29, IR-30, IR-31, IR-32, IR-33, IR-34, IR-35, IR-36, IR-37, IR-38 | IR-10 (Part 1) |
| S2 | PL-1…PL-5, PL-12, PL-18, PL-19 · IR-26 | ✅ **all of them — S2's decisions approved `2026-12-29` (R-4455)**; the car trip's open ends in City §8.1 |
| S3 | IR-17, IR-20, IR-24 (as revised in §18.2) | IR-1…IR-16 (R-4452) · ✅ **S3, S4 and S5's decisions approved `2026-12-29` (R-4456)**; S3 also takes S2's G1 (drive onto the road first) and IR-26's patrol half |
| S4 | IR-18, IR-23, IR-27, IR-28 | IR-8, IR-9, IR-13…IR-15 |
| S5 | PL-6…PL-11 · IR-21 | — |

⭐ **My lean:** approve S1's set now (it is infrastructure every later stage uses, and each item is useful on its own — door kinds and car parks help any
urban scene), and decide the rest when its stage comes.

## 4. How a stage is done *(the house rules, so every handoff says the same)*

| ⭐ | |
|---|---|
| a handoff per lane per stage, citing the design sections — ⛔ never a design inside the handoff | CLAUDE.md "the diagrams live in the design" |
| ⚠ the RISK item of a stage first (S1: 1.2 vehicles through a door; S4: the scene plan's query chain) — a red there stops that item, not the stage (R-106) | |
| every item proven by its scenarios in the deterministic editor run; the smoke canaries once before handing back (R-4443) | R-4277, R-4443 |
| behaviour code runs in parallel: its own rails with `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`; no cross-entity writes (stock, Stabilise, admission, warnings are messages or follow-ups) | CLAUDE.md "behaviour code runs in parallel" |
| new recorded components are unmanaged (`Stabilised`, the live stock, `IncidentPicture`) | CLAUDE.md "new components" |
| the builder folds the as-built back into the owning design before the stage closes | CLAUDE.md obligation ⑤ |

## 5. The macros of the programme *(2026-12-28; 🔒 user: "yes, write the macro library and living city macros"; the library: [DESIGN_Scenario_Macros §19](../../DESIGN_Scenario_Macros.md))*

⭐ A city scenario should need almost no hand-authored services or crowds: its terrain carries the stations, the map gives the activity spots, and a few
macros placed once give the rest. Each macro is built at the stage whose behaviours it needs — never before (a macro of behaviours that do not exist is
a dead file).

| macro | what it brings | stage | proves it |
|---|---|---|---|
| **LC-1** `services/emergency-services` | the dispatch HQ (its SOP on the HQ's TKB type); stations attach whenever the HQ appears; patrol cars from police stock | **S3** | `ir-dispatch` uses the macro, no hand-made HQ |
| **LC-2** `inject/incident-bomb`, `-car-bomb`, `-ram-then-blast`, `-shooting` | the attack + its emergency call (`RaiseRequest`, S3), the HQ as an `EntityLink` parameter, places as local `@Key` markers — anywhere, insertable live | **S3** | `ir-blast-civilians`, `ir-ram-then-blast` use them |
| **LC-3** `civilians/protest` | a population area of `CivilianHsm` civilians with `Protest` + one instigator (ML-G4) | **S2** | a `pl-protest` scenario |
| **LC-4** `civilians/market-day` | stalls (authored children), vendors, shoppers as a population area (ML-G4), for opening hours | **S5** | a `pl-market` scenario |
| **LC-5** `evaluation/incident-response` | the objectives that score a response | **S4 / S6** | `ir-cafe-bomb` scored by it |
| **ML-G4** the population area (`AnimalArea` generalised to civilians) | crowds: protest, shoppers | **S1** (backend) | `mc-population` |
| **ML-G3** a unit with its men inside a macro | squads in macros without hand-authored men | backlog (not needed by the programme) | — |
| **ML-G5** `--macro <name>` regression tier | every user of a macro run on its edit | **S1** (backend) | the tier lists the users |

⭐ The general library (training station, squads, fire-support cell, checkpoint team, IED cell, police line, drone post, convoy …, ML-1…ML-10) is NOT part
of this programme — it is its own backlog for new scenarios (DESIGN_Scenario_Macros §19.2, ML-D).

## 6. S0 + S1 — the build defaults, so an overnight lane never has to ask *(2026-12-28; R-4453; from the S0/S1 overnight-readiness review, every load-bearing number measured)*

⭐ Each line is a DECISION already made. A lane follows it; a premise that measures FALSE is written to `DECISIONS_<Lane>.md` and that item skipped
(PROTOCOL_Autonomous_Lanes §3, R-106) — never guessed, never waited on.

### 6.1 The station (Urban Incident §19, IR-31 as revised)

| | default |
|---|---|
| D-1 | a station's BUILDING is an ordinary terrain placement (`house:<station-template>`, e.g. `house:hospital`) — ⛔ never a framed building (`DeckLayoutDto`): vehicles get no paths on frames (Buried_Buildings §7.4b E5) |
| D-2 | its ROLE is a small station ENTITY (a TKB type per service) at the bay, carrying `StationDto` (service, bay point, optional roof pad point with HEIGHT), the stock (the existing `DroneStockDto` / `DroneStock`, unchanged names) and, for a hospital, `HospitalDto` (beds by priority) |
| D-3 | the link: the station entity's `@Key` equals the building placement's `label` — ⛔ no new component |
| D-4 | the picker places building + station in ONE action, ONE undo step (ui) |

### 6.2 Doors and vehicles (Building_Interiors; Urban Incident §17, §18.4; City PL-17)

| | default |
|---|---|
| D-5 | the template door key is **`doorKind`**: `Single` (default) · `Double` · `Garage` — ⛔ never `kind` (a template opening already has `"kind": door / window / gap`, `TerrainBuildingExpander.cs:294`) |
| D-6 | measured: the vehicle navmesh layer is baked at radius **1.8 m**, height **2.0 m** (`NavmeshBakeSettings.cs`, CE-3027) ⇒ a **Garage door ≥ 4.8 m wide, head ≥ 2.4 m**; a garage BAY ≥ 5.5 m wide × 7 m deep inside, with a straight drive ≥ 8 m; the expander WARNS below these (as it warns for low doors, CE-3700) |
| D-7 | the vehicle passage: the door filter keeps a door → kind map; a vehicle passes ONLY Garage-kind doors — **Open** passes, **Closed** passes with a cost and the door is opened by `DoorPassageSystem` (which already opens doors for any mover with `NavState`), its reach for a vehicle = half the vehicle's length + 1 m; **Locked** = a wall; the gate is `NavDoorways.cs:937` (`if (!_canOpenDoors) return false;`) |
| D-8 | no re-bake on a door's state: verify the mesh is baked with every door open (the people's rule); if it is NOT, that premise goes to DECISIONS and item 1.2 stops (R-106) |
| D-9 | ⚠ 1.2 is the RISK item: measure it FIRST; red after a real attempt ⇒ stop 1.2 only — car parks and underground garages have NO doors and go ahead |
| D-10 | Double and Garage drawn in the EDITOR too (`DoorLeaf3D.cs`, `DoorLeafGizmo.cs`) — backend, its rails under `xvfb-run -a` |
| D-11 | the IG export: `doorKind` added to `BuildingPanelDump` (it exports width and `doorKey` today, `:77-91`) — backend, in its FIRST push, so unreal-ig can start |

### 6.3 Vehicle ramps (City PL-15)

| | default |
|---|---|
| D-12 | stairs are already ramps of any width — `{"from":[x,y], "to":[x,y], "width", "toStorey"?, "fromRise"?, "toRise"?}` (`TerrainBuildingExpander.cs:154-175`). FIRST measure whether a wide stairs entry already bakes on the vehicle layer |
| D-13 | the schema (frozen now, so terrain writes templates in parallel): a storey-level **`"vehicleRamps"`** array with the stairs' EXACT shape; validation: width ≥ 4.5 m, slope ≤ 12° (Recast keeps only slopes strictly below the layer's limit), headroom ≥ 2.4 m; the hole in the upper floor is authored as floor rings (as `underground-post` does) |

### 6.4 Data, ids and what is reused

| | default |
|---|---|
| D-14 | ⭐ ONE new small terrain **`living-town`** (~300 m, flat) for EVERY S1 scenario, made by terrain: streets with ≥ 3 road crossings of a 60 m ring round its square, a house with a garage, a car park (2 decks + an inner ramp), an underground garage, the four stations (the hospital and police station with flat roofs ≥ 15 × 15 m for a pad), a café on the square. ⛔ **never edit `test-town`** (116 scenarios bake from it) |
| D-15 | reuse, never rebuild: the police car **166** and fire engine **170** (only new: ambulance, air ambulance, police helicopter, news helicopter, news van); markers = **`TkbEntityTypes.Point` 8816** (drawn by `NamedPointGizmo`); the stock = `DroneStock` (behaviour generalised in place); stairs-as-ramps; `tunnel-vehicle` |
| D-16 | ⛔ **no rename of any persisted name** — `DroneStock`, `DroneStockDto`, `Gen.DroneStock`, `dtDroneStock` (274) are saved in scenarios and checks (`"DroneStock": {`, `"DroneStock.Count0"`); generalise in place; a non-persisted class may be renamed only through Roslyn over stdio (CLAUDE.md ②a) |
| D-17 | **zero new components in S1** (24 of 512 left, no lane blocks — R-4448); appending a FIELD to an existing component is allowed (`VehicleLights`, `AnimalArea`); if a component is truly unavoidable, measure with `ComponentIdCatalogueTests` + `wire-id-check.py` before pushing |
| D-18 | new TKB type ids are permanent wire values: measure them free on EVERY lane (`git fetch` all, grep `TkbEntityTypes.cs`) before taking one |
| D-19 | tracker ids for NEW rows a lane files: its OWN block, the next id by the MEASURED maximum (grep the tracker), never from the header table (it has duplicate rows with conflicting next-free values) |

### 6.5 Beacons, closures, landing, population (Urban Incident §3.5, §18; Scenario_Macros §19.5)

| | default |
|---|---|
| D-20 | the beacon: append a byte **`Emergency`** (bit 0 beacon, bit 1 siren) at the END of `VehicleLights` (extend, never reorder); `LightKind.EmergencyBeacon = 9`, socket `light_emergency` (⛔ `light_beacon` stays the aircraft anti-collision light); the switch is a request event to the vehicle's brain-group owner (as `LightsRequestEvent`); `LightRuleSystem` stays the ONE writer; regenerate the IDL; `wire-id-check.py --ref origin/<every lane>` |
| D-21 | ⚠ the DIS mapping lives in the gateway repo (pjanec/SimNetGateway), not here: S1 adds the two rows to `docs/reference/NED_DDS_Protocol.md`'s lights table and leaves a NOTE for the gateway; the S1 proof reads the HROT field, not a DIS bit |
| D-22 | closures: an `IRoadClosureSource` seam in `Hrot.Traffic`; `BridgeClosureSystem` composes its blockages ∪ every source into the ONE set it gives `TrafficRuntime.SetClosedEdges` (which REPLACES the set — never a second writer); the SUMO destination snap (`TrafficRoadPoint.Near`) skips closed edges; one test source |
| D-23 | the roof landing: first measure that a helicopter's `Ground` route stop lands on the roof's surface height (the roof is a walkable slab, `TerrainBuildingExpander.cs:194-205`); the pad = a Point marker on a flat roof ≥ 15 × 15 m |
| D-24 | the population area (ML-G4): extend `AnimalArea` IN PLACE with appended fields (a kind: animal / civilian; up to 4 civilian types; a behaviour + its params; the existing count and seed) and ONE populating system (`AnimalAreaSystem` generalised); civilians placed inside the outline, which is a hard constraint; one total cap against the node ceiling (R-3029) |
| D-25 | in S1 nothing orders a station (the dispatch HQ is S3): the station's launch is ordered by an operator `do` row with `"$doOrdersAreOperatorInputs": "the dispatch HQ is S3 (PLAN_Living_City)"` (CE-2618); the return leg is a mission plan authored in the scenario; the launched group is subordinated to the STATION in S1 (S3 re-points it to the HQ) |

### 6.6 Order between lanes overnight

```mermaid
graph TD
  B1[backend FIRST push within the first hour: doorKind 1.1 + the export D-11 + the vehicleRamps schema D-13]
  B1 --> T2[terrain: templates 1.4 + living-town D-14]
  B1 --> U2[unreal-ig: Double / Garage doors]
  T1[terrain FIRST: OSM keys 1.11 — needs nothing] --> T2
  UI1[unreal-ig FIRST: the new vehicle and helicopter models] --> U2
  B2[backend: 1.2 vehicles through doors RISK · S0 grammar · 1.5 station types · 1.6 stock · 1.7 types · 1.8 beacon · 1.10 closures · 1.12 roof landing · ML-G4 · ML-G5] --> UI2[ui: the picker places building + station D-4]
  T2 --> SC[the S1 scenarios on living-town]
  B2 --> SC
```
*What the picture shows: one early backend push (the format and the export) unblocks both terrain and unreal-ig; until it lands each of them has a
first item that needs nothing from anyone; the scenarios come last, once the terrain and the behaviours exist.*

### 6.7 File ownership

| files | lane |
|---|---|
| `TerrainBuildingExpander`, `NavDoorways`, `DoorPassageSystem`, `DoorLeaf3D` / `DoorLeafGizmo`, `BuildingPanelDump`, `NedTkbCatalog`, `TkbEntityTypes`, `VehicleLights`, `LightRuleSystem`, `AnimalArea` / `AnimalAreaSystem`, `Hrot.Traffic`, `DroneStock*`, the station behaviours, `ScenarioChecks` grammar, `scenario-regression.sh` | **backend** |
| `assets/buildings/*.building.json` (new templates), `UndergroundFeatures.cs`, the OSM importer (`Hrot.Terrain.Osm`), `assets/terrain/living-town` | **terrain** |
| the Add Entity picker, Details | **ui** |
| `tools/unreal` and the IG client | **unreal-ig** |

## 7. S3 — the build defaults *(2026-12-29; R-4456; from Urban Incident §20's measurement — so a lane never has to ask)*

⭐ Every number here is an SOP param on the service's or civilian's TKB type (IR-23) with this as its default — never a constant in code.

| # | default | basis |
|---|---|---|
| **SD-1** | the freeze share: 20 % of a civilian type freezes (held in `Alarmed` / `Cower`, crouched), drawn ONCE per man from his seeded RNG | IR-11; §20 "every man past panic runs" |
| **SD-2** | drop flat: an Explosion-class fright puts every civilian within its fear reach `Prone` for a seeded 2–4 s, then the freeze / flee choice | §3.1; §20 "no prone drop" |
| **SD-3** | clear of the blast: `ClearOfBlastMetres` = 60 m from `Fear.FrightFrom`; a fleeing man runs until past it (not the fixed `FleeMetres` step), then asks for shelter | §3.1; `CivilianBehavior.cs:848` |
| **SD-4** | the shelter query keeps away: buildings within `ClearOfBlastMetres` of the blast and any BURNING building are rejected; among the rest, farther from the blast scores higher. Solved on the SimHost (R-3151), the blast point given as the query's input | §3.1 WHY; §20 |
| **SD-5** | walking wounded: `InjuryState.Wounded` walks at 0.8 m/s to the nearest collection point within 300 m — a Point marker (TKB 8816) whose label starts `CCS` (S4's scene plan makes them, IR-37; an S3 scenario authors one) — and waits there sitting / crouched; none ⇒ he walks clear of the blast (SD-3) and waits. `Incapacitated` lies, as today | IR-14; `Injury.cs:8` |
| **SD-6** | gestures APPENDED to `GestureKind`: `PanicRun`, `Treating` (the next two values, measured; byte enum, append only — `wire-id-check.py`) | §20; unreal-ig's NOTE |
| **SD-7** | the ambulance (176) declares its two rear doors as openings 0 / 1 (unreal-ig U-68); loading a casualty opens them and the drive away shuts them (the station bay door's opening path, ⛔ no second door rule) | §20 |
| **SD-8** | G1 (City §8.1): an in-traffic move whose start is beyond SUMO's snap radius first drives our own path to `TrafficRoadPoint.Near(start)`, then hands over; within the radius it hands over at once. Generic in `MoveToExecutor` (the near-end mirror of `TryDriveOn`) | City §8.1 G1; `TrafficShadowFollowSystem.RefusedHoldSeconds` |
| **SD-9** | the dispatch HQ is LC-1's macro `services/emergency-services` (its SOP on the HQ's TKB type); stations are its roster members (IR-25); the attack macros (LC-2) raise the call with `RaiseRequest` to the HQ given as their `EntityLink` parameter — reports reach the DIRECT superior only (measured), so the HQ is the superior of every station and every group it launches (D-25) | §18.1, §19; IR-17 / IR-25 |
| **SD-10** | the `IncidentPicture` (IR-20): an UNMANAGED, recorded component on the HQ — an incident id (the HQ's own counter), counts by category (casualties by injury state, fires, hazards), up to 8 hazard points, the places as `EntityRef`s to markers (IR-37). Several incidents = several ids, one HQ | IR-20 as revised §18.2; CLAUDE.md "NEW COMPONENTS" |
| **SD-11** | the incident machine (IR-24): §11's state diagram as revised in §18.2 (no `Evacuating`), on the HQ, advanced ONLY by reports, each wait with a timeout (default 600 s ⇒ re-request); the first service on scene leads until police arrive, then the lead passes to police (`ir-command-handover`) | IR-17 / IR-24 as revised §18.2 |
| **SD-12** | a fire in the picture ⇒ the HQ raises the fire request — this is Water_Jets F-5's answer (who requests), closing its "first cut" | Water_Jets §F-5 |
| **SD-13** | patrol (IR-26): a police car's district = `PatrolRadiusMetres` 400 m round its station (the whole of `living-town`); each leg's road target from an EQS query solved on the SimHost (a road point in the district, not the last one), driven `InTraffic` (SD-8 gets it onto the road); the HQ sends the nearest FREE patrol car if it reaches the scene within `PatrolAnswerSeconds` 240 s, else the police station launches one | IR-26; R-3151 |
| **SD-14** | every S3 scenario on `living-town`; the attack and the call come from the LC-2 macros or Trigger entities — ⛔ never a timed `do` row (CE-2618); judged by realism rows first (R-3130) | R-4277, R-3130 |

## 8. S4 / S5 pieces built IN PARALLEL with S3 — drone and aero (the cordon re-dispatched from ship, user `2026-12-29`) *(2026-12-29; R-4456; user: "we have multiple lanes idle, if something can be done in paralles (maybe something from S4 or S5), feel free to give it to drone lane or ship lane")*

⭐ Each is a library behaviour that does NOT wait on S3's dispatch HQ: it is started by a Trigger entity / mission plan in its own scenario now, and the HQ
(CE-13315) orders it later through the same entry. ⛔ No timed `do` row carries the story (CE-2618).

| # | default | basis |
|---|---|---|
| **PD-1** | **the watch orbit** (IR-21): police and news helicopters orbit a point with the EXISTING `AirFollower` orbit (`Motion/AirRoute.cs:97`, `OrbitCenter` / `OrbitAngle`) — ⛔ no second orbit. Police: radius 400 m, 150 m above ground, over the scene; news: radius 600 m, 300 m, its centre stood off 300 m from the police orbit's (out of the police airspace). SOP params on the types (428 / 429) | IR-21 as revised §18.2; IR-23 |
| **PD-2** | **where helicopters come from** (IR-27): their station's pad (hospital roof, police station roof or pad — the S1 station launch, CE-13295 / CE-3921); news from a news station when the terrain has one; a service with no station on the map ENTERS FROM THE MAP EDGE nearest its real base (the type's base bearing, default north) and leaves the same way | IR-27 |
| **PD-3** | **the air ambulance run** (427): pad → the landing site (a Point marker 8816 labelled `HLS`; S4's scene plan makes it later, IR-37) → lands, rotors running → a casualty is loaded (`LoadCasualty`, the two-man stretcher `CarryMode.Stretcher`) → back to its hospital's roof pad (CE-13299 / CE-3921) → the casualty handed over (unloaded at the pad; admission by message is S4's). Never lands where people stand (the pad's people-clear test) | §12, IR-27; §20 |
| **PD-4** | **the cordon** (IR-18, §3.3): `SecureScene` on a police group — the INNER ring = max(hazard reach, the farthest casualty) + 10 m from the scene point; the OUTER = inner + 100 m; a post on EVERY road crossing of the outer ring (a road-crossings query solved on the SimHost, R-3151 — the cordon lane builds that generator, as behaviors built `FindBayDoor`) plus a covering post where two posts are > 60 m apart; each post `HoldTheLine`, facing OUT; the outer ring is an AREA entity with an ACCESS point on the road nearest the approach | IR-18, IR-13; §3.3 |
| **PD-5** | **inside the cordon**: SUMO closes every edge inside the outer ring through `IRoadClosureSource` (`Hrot.Traffic/IRoadClosureSource.cs`, CE-13298 — ⛔ never a second closure writer); a policeman WARNS anyone entering (the spoken warning escalation already speaks); a civilian who hears it disperses himself; a SUMO walker crossing the outer ring becomes our civilian with the SAME id (AQ93's path) and is warned | IR-38, §3.3; AQ93 l.614 |
| **PD-6** | **reporting**: when every post is held, the police group reports `scene secure` to its superior through the ordinary report path (`ReportInjection`, direct superior) — the HQ reads it once CE-13315 lands; with no superior, the report is logged | IR-24; §18 |
| **PD-7** | the scenarios on `living-town`; the scene point is a marker (`@Scene`); hazards and casualties are authored there (a burning room, lying civilians) until S3's blast makes them | SD-14 |

## 9. S4's scene-plan queries — backend, ahead of behaviors' planner *(2026-12-29; R-4456; user: "Backend seems finished, what next")*

⭐ The queries Urban Incident §9 names, built now so behaviors' planner (S4, after the HQ CE-13315) only composes them. Each returns POINTS; the planner turns
them into marker entities (IR-37). Every place is found from the incident point, the road net, the buildings, the people and the fires — never authored.

| # | default | basis |
|---|---|---|
| **SP-1** | ⛔ REUSE, never a second copy: aero's `RoadCrossingsGenerator` / `FindRoadCrossings` (CE-13319, `Spatial/Eqs/RoadCrossings.cs`), `OpenGroundTest`, `FindLandingZone` (`OpenGroundTest.cs:64`), `HullFitsTest`, `SpotClearTest` (`Runways.cs:216`), `StreamLandsInsideTest` / `FindHoseStand` (`HoseStand.cs`) | §9 classDiagram; CLAUDE.md "shared, never duplicated" |
| **SP-2** | NEW pieces: `RoadPointsGenerator` (points on road segments within a radius, every 10 m); `PeopleClearTest` (no person standing or lying within 3 m — `SpotClearTest`'s people half, shared, not copied); `OffLaneTest` (not within 4 m of the access → CCS → exit lane); `HazardTest` (outside the hazard radius and 15 m clear of every burning building) | §9 |
| **SP-3** | NEW templates: `FindRendezvous` (road points ≥ 50 m outside the outer ring, scored toward the nearest station, upwind, `HullFitsTest` for 3 vehicles) · `FindCasualtyClearingStation` (open ground inside the outer ring, outside the hazard, a road point within 30 m, people-clear, scored near the casualties' centre, upwind) · `FindVehicleStand(role)` (road points inside the outer ring, outside the hazard, hull fits, people-clear, off-lane) · `FindEngineStand` (⭐ REVISED `2026-12-29`, R-4459 + R-4460: a vehicle stand outside the 15 m hazard, within the crews' reach, from which the monitor REACHES the burning building — its water on the outside counts at half strength (R-4460); ⛔ no longer filtered on landing INSIDE the room, which left no stand on living-town; was: a vehicle stand + `StreamLandsInsideTest` at the monitor's reach).
⭐⭐ **AS BUILT `2026-12-29` (ship, `45ed4f53ec`)** — the stand is `RoadPointsGenerator` + `HazardTest` (15 m) + `PeopleClearTest` + `OffLaneTest`, scored
nearest the fire. ⚠ **DEVIATION, stated rather than hidden:** SP-3 says *"from which the monitor REACHES the burning building"*, and **no reach FILTER was
added.** 📐 Measured why: no EQS test expresses *"within the monitor's reach"* — `FiringReachTest` is a SCORER about a firing donut round a hide, not a
distance bound — so a filter would be new machinery, **and a new filter is exactly what emptied this query before** (the `StreamLandsInsideTest` bug).
⭐ Reach is instead satisfied BY CONSTRUCTION: `DistanceScoreTest { FromSlot = 1 }` picks the road point NEAREST the fire, and the monitor's reach is
≈ 60 m (24.3 m/s, v²/g). ⭐ The CHECK is behavioural, not structural: `ir-blast-fire`'s *"the house GOES OUT"* row fails if the engine ever stands out of
reach. ⇒ ⛔ a reach filter is to be added only if that row measures a real miss · `FindLandingZone` + `PeopleClearTest`, within 1 km, outside the outer ring when possible (closes CE-7016's "no people check") | §9 table |
| **SP-4** | the hazard radius: the charge's size from the warhead's TKB entry; the SECONDARY-device standoff as SOP params on the police type — person-borne 100 m, vehicle-borne 200 m, unknown 400 m; every fire + 15 m | §9; IR-23 |
| **SP-5** | wind: "upwind" reads the weather's wind (the existing weather state); no wind ⇒ the score term is 0, never a guess | §9 |
| **SP-6** | every new template gets its golden EQS scenario (the `EqsFlatTerrainGoldenTests` harness: `RegisteredTemplates_AllHaveAGoldenScenario`) | the harness |

## 10. Two more parallel pieces — ship and terrain *(2026-12-29; R-4456; user: "Ship lane and terrain lane are gree they could help with something")*

| # | default | basis |
|---|---|---|
| **ER-1** | **the emergency run** (IR-28 as revised §18.2): ONE shared `EmergencyRun` for ambulance, police car and fire engine — `InTrafficPriority` to the RVP (G1, CE-13309, gets it onto the road from its bay), WAIT at the RVP until called in (the HQ's order later; a Trigger now), our own path inside the cordon to its stand (a marker now; S4's `FindVehicleStand` later), its crew's work, our own path back to the exit crossing's road point, then home | IR-28; §16 |
| **ER-2** | priority home ONLY while carrying a P1 / P2: a passenger `Incapacitated` = P1, `Wounded` = P2 (`InjuryState`, IR-8: no colour tags) ⇒ `InTrafficPriority` to its hospital, beacon and siren on; else `InTraffic`, beacon OFF (CE-3918's priority rule) | IR-28 as revised |
| **ER-3** | the end of a run: into its own bay behind the door (the station recovery, CE-13295 — ⛔ never a second recovery); at a hospital, the casualty is unloaded at the hospital's bay (admission by message is the medics' row) | IR-29 |
| **ER-4** | ⛔ no right of way outside SUMO (rejected in IR-28): inside the cordon SUMO is closed (aero's CE-13320), so our own path meets no traffic | IR-28 |
| **NL-1** | **street lights** (PL-9): poles derived AT LOAD from the road net — every 30 m along a road, alternating sides, ⛔ none on a motorway link or a track; a light source in the ONE per-frame `SceneLights` list (Sensor_View §9, L-1 / L-3), radius 12 m, warm white, ON while the sun is below −4° (the weather's sun) | Sensor_View §9; Weather_And_Time |
| **NL-2** | **lit windows**: per building, a seeded share of its windows lit by hour — residential 18:00–23:00 rising to 60 %, then falling to 10 % by 02:00; shops and offices lit in their opening hours; emissive only (⛔ not 16 lights per building — L-3's budget), seen in every view (L-2) | PL-9; Sensor_View L-2 / L-3 |
| **NL-3** | the IG: both exported (pole positions + the lit-window schedule per building) with a NOTE to unreal-ig; ⛔ perception is unchanged in this row (local light does not yet change who sees whom — say so in the design) | PL-9 |

⛔ **§10 NL-1…NL-3 WITHDRAWN `2026-12-29`** — R-5085 (user, earlier): street lights and lit windows are UNREAL's picture; HROT builds none. The terrain lane
withdrew CE-13326 / CE-13327 correctly; the coordinator had missed the ruling. PL-9's night in HROT is only "schedules thin the streets" (S2).

## 11. S4's medics — aero, in parallel *(2026-12-29; R-4456; user: "Chexk lanes some are idle")*

| # | default | basis |
|---|---|---|
| **MD-1** | `TreatCasualty` — the ONE shared step of Urban Incident §20.1: to the casualty's side, facing him · `Crouched` + `GestureKind.Treating` (CE-13308) for the treatment time · the Stabilise interaction to his Health owner (the revive path, Injury §9; ⛔ the medic never writes his health) · gesture cleared. Treatment time SOP on the medic's type: P1 (`Incapacitated`) 60 s, P2 (`Wounded`) 30 s | §20.1; IR-9 |
| **MD-2** | `MedicalResponse` on a paramedic team: search the scene (inside the inner ring when the cordon's scene marker exists, else 40 m round `@Scene`), triage by IR-8 — `Incapacitated` first, then `Wounded`, nearest first, the walking wounded at the CCS last, the dead skipped — and treat each with `TreatCasualty`; keep 15 m from any fire (SP-2's hazard test) | §3.2; IR-8 / IR-9 |
| **MD-3** | the squad medic `CasualtyCare` calls `TreatCasualty` before its carry (§20.1) — ⛔ never a second treatment step | §20.1 |
| **MD-4** | the stretcher to the ambulance and the hospital hand-over (IR-15) WAIT on drone's CE-15035 (a carry ordered from a trigger never picks up); build them the moment it lands, with `StretcherToVehicle` (drone's, CE-13318) — ⛔ never a workaround | §3.2; IR-15 |

## 12. S4's fire response — ship, in parallel *(2026-12-29; R-4456; user: "Merge lanes, ship is idle")*

| # | default | basis |
|---|---|---|
| **FR-1** | ⛔ REUSE the built firefighting — `Firefight` (an engine drives up, crews out, plays its monitor) and `Extinguish` (room by room) from CE-2615 and the fire callout (Water_Jets); `FindEngineStand` (backend, CE-13322) chooses where the engine stands | Water_Jets; PLAN §9 SP-3 |
| **FR-2** | **rescue first** (C2): a burning building with a casualty inside ⇒ a crew goes in BEFORE the scene is Working (the one exception to C1), carries him out to the CCS (the carry, now trigger-orderable — CE-15035 fixed by behaviors) | §11 C2 |
| **FR-3** | **carry from danger** (C3): a casualty inside any fire's danger radius (SP-2: fire + 15 m) is carried OUT to the CCS by firefighters; medics never enter it | §11 C3 |
| **FR-4** | **the water order** (C7): water first on the room nearest a casualty, then a room on a spread path toward people, then the rest | §11 C7 |
| **FR-5** | a `FireResponse` play on the fire commander, started by a Trigger now and ordered by the HQ (CE-13315) later; ⛔ never a second firefight or extinguish behaviour — this play ORDERS the existing ones | §11, §12 |

## 13. S5's witness calls — drone, in parallel *(2026-12-29; R-4456 PL-8; user: "Drone idle")*

| # | default | basis |
|---|---|---|
| **WC-1** | a WITNESS: a civilian who heard an Explosion-class sound within 150 m (`Fear.FrightFrom`, `Fear.LastClass`) or SEES a casualty or a fire, and is not `Incapacitated`, calls after a seeded 20–90 s (shock first) — inside the ONE civilian machine (`CivilianBehavior`), never a second machine | PL-8; City §4 |
| **WC-2** | the call is `RaiseRequest` (behaviors' CE-13314 prerequisite) to the scenario's dispatch HQ (the LC-1 HQ; with several, the one whose stations are nearest), carrying what he knows: the place (the sound's source or the casualty / fire he sees), the kind (blast / fire / casualties), how many casualties he sees | §18.1; SD-9 |
| **WC-3** | the HQ opens ONE incident: a call within 100 m and 15 min of an open incident ADDS to its picture (a caller count, the largest casualty count) — never a second incident. ⚠ The picture is behaviors' CE-13315 slice B; until it lands, assert only that the FIRST call reaches the HQ and the stations answer (slice A, `ir-dispatch`) | IR-20, IR-24 |
| **WC-4** | while calling he stands still with a phone gesture — append `GestureKind.PhoneCall` (the next value; byte enum, append only, `wire-id-check.py`) and a NOTE to unreal-ig (a clip of a man on a phone) | SD-6's pattern |
| **WC-5** | the LC-2 attack macros get a parameter `call: auto | none` (default auto, as built); `none` leaves the call to the witnesses — ⛔ never a second macro | PLAN §5 LC-2 |
