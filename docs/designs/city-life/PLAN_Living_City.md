<!--STATUS
state: LIVE
updated: 2026-12-28 (§5 revised after the macro review: crowds = population area ML-G4, ML-G5, LC preconditions) · 2026-12-28 (§5 the programme's macros; S1 gains ML-G1 the Repeat block) · 2026-12-28 (renamed Live City → Living City — "Live" is the engine's run mode; user: "or 'living city', whether name fits better") · 2026-12-28 (first version — coordinator; user: "make a plan for implementing this 'live city' programme, multiple stages, starting with the infrastructure")
build-state: PLAN — stages S0…S6; no tracker rows and no handoffs until the user approves the plan and the decisions each stage needs (§3)
current-answer: §1 the stages at a glance · §2 each stage · §3 the decisions each stage needs · §4 how a stage is done · §5 the programme's macros (LC-1…LC-5, ML-G1)
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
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
| S2 | PL-1…PL-5, PL-12, PL-18, PL-19 · IR-26 | — |
| S3 | IR-17, IR-20, IR-24 (as revised in §18.2) | IR-1…IR-16 (R-4452) |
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
| **LC-4** `civilians/market-day` | stalls (`Repeat` on a line), vendors, shoppers as a population area (ML-G4), for opening hours | **S5** | a `pl-market` scenario |
| **LC-5** `evaluation/incident-response` | the objectives that score a response | **S4 / S6** | `ir-cafe-bomb` scored by it |
| **ML-G1** the `Repeat` block | repeated groups and props on a line / ring / grid (⛔ not crowds, not squads) | **S1** (backend) | `mc-repeat` |
| **ML-G4** the population area (`AnimalArea` generalised to civilians) | crowds: protest, shoppers | **S1** (backend) | `mc-population` |
| **ML-G3** a unit with its men inside a macro | squads in macros without hand-authored men | backlog (not needed by the programme) | — |
| **ML-G5** `--macro <name>` regression tier | every user of a macro run on its edit | **S1** (backend) | the tier lists the users |

⭐ The general library (training station, squads, fire-support cell, checkpoint team, IED cell, police line, drone post, convoy …, ML-1…ML-10) is NOT part
of this programme — it is its own backlog for new scenarios (DESIGN_Scenario_Macros §19.2, ML-D).
