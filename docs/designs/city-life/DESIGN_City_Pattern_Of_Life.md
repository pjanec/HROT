<!--STATUS
state: LIVE
updated: 2027-01-02 (§11.12 CE-13480 benches and venues on demo-city-green, ui) · 2027-01-01 (§11 CE-13406 park benches — READY-TO-BUILD, ui) · 2026-12-31 (§10 CE-13405 people talk and argue — READY-TO-BUILD, ui) · 2026-12-28 (§8 car parks, underground garages, house garages; vehicles through garage doors as planned work, PL-13…PL-20) · 2026-12-28 (first version — coordinator; user: "write the pattern of life design, we will get to it later or together with the incidents")
build-state: §11 (CE-13406 park benches) READY-TO-BUILD (ui) · §10 (CE-13405 talk and argue) BUILT (ui; as built §10.12) · S2 rows APPROVED (R-4455: PL-1…PL-5, PL-12, PL-18, PL-19) — READY-TO-BUILD once §8.1's gaps are in the S2 handoffs; PL-6…PL-11, PL-20 await the user
current-answer: §11 CE-13406 park benches (ui) · §10 CE-13405 people talk and argue, with §10.12 as built (ui) · §2 the proven solution · §3 the picture (diagrams) · §4 the parts · §5 decisions with leans · §6 scenarios · §7 stages · §8 car parks, underground garages, house garages
stale-below: nothing
known-rot: none
known-conflict: DESIGN_Civilians_And_Crowd_Control.md §5d rejected "authored routine points" as "a later round-out" — PL-2 here supersedes that with spots FOUND from the map, never authored (asks the user)
related-designs:
  - DESIGN_City_Director.md — §9 OWNS the architecture across the city planners; it proposes splitting §8.2's TripGenerator (planning on the brain, bays and queries on the muscle)
  - DESIGN_City_Director.md — OWNS which incidents start on their own in this town, and how often (CE-13429)
  - DESIGN_Taxi_Service.md — OWNS the taxi service: a calm civilian phones a taxi, rides and gets out elsewhere (TaxiDispatch, TaxiDriver, RideState)
  - DESIGN_Living_City_Everyday_Calls.md — S6: everyday calls and situations that reuse this at a smaller scale or stand alone (a UAV watches); ⭐ §18 there: the background crimes, the first part of this design's life that runs
  - DESIGN_Living_City_Everyday_Calls.md §13 — OWNS the street fight (StreetFight, CE-13378); §10 here adds its Quarrel front phase (the argument)
  - ../../DESIGN_People_Display.md — OWNS how a person is drawn and the gesture vocabulary's meaning; §10 here appends Talking / Pointing / Yelling and the Partner; §11 appends Sitting / SittingTalking
  - ../IG/DRAFT_Unreal_Image_Generator.md — OWNS the IG's clips (U-83 / U-84 today guess talk from the mood); §10.8 lists what it needs
  - ../../DESIGN_Scenario_Macros.md — §19.3: the protest and market-day macros (LC-3, LC-4) this design's crowds use
  - PLAN_Living_City.md — OWNS the staged build plan (S0…S6) of the Living City programme this design is part of
  - ../../DESIGN_Terrain_From_OSM.md — §16 OWNS the OSM import of the activity spots (the `poi` features in world.geojson) and of a garage with a Garage door; §11 here adds a spot's `facing` / `capacity` and asks it to import them (T-2)
  - ../../DESIGN_Peek_And_Fire.md — §10.7 OWNS `CoverClaim` and the "first claim wins" order; §11 here appends `ClaimUse.Seat` for a bench's seat place
  - DESIGN_Living_Town.md — OWNS the S1 templates that build §8's car parks and garages, and the living-town terrain
  - ../../DESIGN_Civilians_And_Crowd_Control.md — OWNS the civilian state machine (Routine, fear, panic, shelter, onlookers, watch, protest, riot) and the 300-civilian ceiling (R-3029); this design adds what a CALM civilian does
  - ../../blueprints/Architect_Question_93_Sumo_Traffic_Node.md — OWNS the SUMO node, its walkers and cars, the conversion of frightened walkers into civilians (§15) and panicking cars (P8, not built); this design adds time-of-day demand and the calm hand-back
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — OWNS the incident and the response; a witness's call (PL-8) starts it from the city, and patrolling police (§16 IR-26) are one of this design's jobs
  - ../audio/DESIGN_Ambience.md — OWNS positional sound beds; PL-11 adds city beds
  - ../animals/DESIGN_Animals.md — OWNS dogs, birds, cats, herds; PL-10 adds strays
  - ../weather/DESIGN_Weather_And_Time.md — OWNS the clock, the sun and weather regions the schedules and the rain response read
  - ../sensor-view/DESIGN_Sensor_View.md — OWNS light sources (§9); PL-9 adds street lights and lit windows
  - ../vehicle-tactics/DESIGN_Road_Convoy.md — OWNS priority driving and cars pulling over (C-1…C-3); PL-7 uses it
  - ../underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS buried buildings, tunnels (tunnel-vehicle) and lifts (TR-1, TR-7); §8 builds underground garages and car-park lifts on them
  - ../../DESIGN_Building_Interiors.md — OWNS the building format and the vehicle layer's door rule (N2); §8 adds VehicleRamp and PL-17 the garage-door passage
  - ../group-maneuvers/DESIGN_City_Battle_Showcase.md — OWNS the watchers and filmers (§3c) and a city scene's civilian budget
  - ../group-maneuvers/DESIGN_Demo_City_Showcase.md — OWNS demo-city, the SUMO recipe scene this design's traffic items extend
-->
# DESIGN — a living city: what calm civilians and traffic do, by time of day

> 🔒 **User, `2026-12-28`, verbatim:** *"What kind of civil city behaviors we might need to simulate to give the impression of a pattern of life in a city? We
> can take some inspiration from GTA 5 or 6 game series. Of course, just something that fits the engine"* · *"yes, write the pattern of life design, we will
> get to it later or together with the incidents."*

## 1. INVENTORY *(2026-12-28 — one read-only sweep, design docs first, then code)*

Queries run: `scripts/cbm.sh search_graph` `label: Class` with `.*(Civilian|Routine|Schedule|Pedestrian|Traffic|Ambience|Restless|Idle|Crowd|Animal|Dress|Wardrobe).*`;
`search_code` and grep over `docs/` and `.dev/` for pattern of life, routine, schedule, idle, restless, demand, POI, dwell, bench, queue, vendor, patrol.
⚠ `check_index_coverage` is not available through the CLI — absences are "not found", not proven.

| area | ✅ built (where, scenario) | ⛔ missing |
|---|---|---|
| calm civilians | Routine: wanders within 12 m of his `Home`, lingers 3–10 s (`CivilianBehavior.cs:354`; `Home` in `Creatures/CreatureComponents.cs:51`) — `ua-civ-routine-alarm` · idle moods smoking / shifting / stretching / looking about (`RestlessSystem.cs:460`, `Gestures.cs:26-32`) — `il-idle-life` · phone out in 30 % of pauses (`CivilianBehavior.cs:84,364`) | schedules by time of day · going into a building by choice · work · shopping · bags · talking · benches · queues |
| reactions | fear, panic, shelter, cower, contagion, onlookers, watchers who film, protest, riot, police line (Civilians §5c–§5m) — `ua-civ-*` | a watcher turning to face the fight · witnesses calling the police |
| SUMO walkers | targets 160 walkers / 200 cars in demo-city (`Traffic/TrafficDemand.cs:22-64`); random sidewalk endpoints, a 2–6 s pause, signalled crossings (`LiveCitySim.cs:316-341`, `PedDemand.cs:1421`); ⭐ **SumoSharp already has activity points** — `PedPoiKind` BuildingEntrance · Venue · DwellSpot · TransitStop · ParkingAccess (`Sim.Pedestrians/PedPoi.cs:14`) — read only by its own viewers | time-of-day demand · bus stops · parking · taxis · the calm hand-back (a civilian back to SUMO) |
| SUMO cars | car mix from TKB types incl. city bus, delivery van, box truck (`UrbanCombatTkbCatalog.cs:192-198`); a hit car becomes ours; a driver within 25 m of a shot abandons the car (`TrafficPanic.cs:135`) | panicking cars (AQ93 P8) · honking · pulling over for a siren (Road Convoy C-1…C-3, ready to build) |
| jobs | police and security squads, checkpoint searches, firefighters | vendors, shopkeepers, cleaners, guards, taxis; police patrols (designed: Urban Incident §16 IR-26) |
| animals | guard dogs, birds that flush and give an ambush away, cats, herds (DESIGN_Animals) — `tut-70b`, `ua-animal-flock-flush` | stray dogs |
| time and light | the clock and sun drive light and perception (Weather_And_Time §6.1, §8.5) | street lights · lit windows (the only light sources are vehicle lamps, fires, blasts — Sensor_View §9) · a rain response |
| sound | the "Town" hum grows with buildings, drops under fire (`Presentation/Audio/SoundSources.cs:44,702`); ambience kinds battle / event / alarm / naval (Ambience §3) | street, market, traffic, prayer-call beds |
| scale | 300 civilians at ≤ 100 ms per frame per node (R-3029); at 500 measured CGF 338 ms (Civilians §5f.1, §7.4a); SUMO far walkers on a cheap model, HROT replicas only near units (AQ93 §15.8) | — |
| dress | outfits by type and region (Person_Outfits, building) | — |

## 2. The proven solution, and what we take *(CLAUDE.md "start from the proven solution")*

Open-world city games (the GTA series and its kin) give a living city with four techniques. Each is measured against the engine:

| technique | what it is | ⭐ we… | why here |
|---|---|---|---|
| **population by zone and time** | a table per district type: who is about, how many, at what hour | ✅ adopt — per civilian TYPE a daily schedule, per district its mix | the scenario clock and sun exist; nothing uses them for people |
| **activity spots ("scenario points")** | benches, smoking corners, bus stops, shop fronts, cafés, ATMs — a passer-by walks to one, does its activity, moves on | ✅ adopt — and ⭐ ONE vocabulary for SUMO walkers AND our civilians (SumoSharp's `PedPoiKind` already has it) | the most "alive" for the least cost; already half-built in SumoSharp |
| **cheap far, detailed near** | ambient agents near the player only, others crude or absent | ✅ adopt as built — SUMO far, full civilians near — and add the HAND-BACK of calm civilians | the 300-civilian ceiling |
| **events that propagate** | witnesses react, others notice, someone calls the police | ✅ adopt — a witness's call starts the incident response | ties the city to the incident design |
| "wanted levels", police chasing the player | a game mechanic | ⛔ reject | not a training concept |
| spawning ambient people right behind the camera | a game trick | ⛔ reject | many viewers (instructors, IG, replay) — people come from buildings, the map edge or SUMO, never from thin air in view |

## 3. The picture

```mermaid
classDiagram
  class ActivitySpot { <<NEW, derived at load>> Kind · Point · Facing · Capacity · Hours }
  class PedPoiKind { <<existing SumoSharp>> BuildingEntrance · Venue · DwellSpot · TransitStop · ParkingAccess }
  class SpotKind { <<NEW, extends PedPoiKind>> Bench · SmokingCorner · ShopFront · CafeTable · Kiosk · Doorway · WorkPost }
  class SpotSource { <<NEW, at terrain load>> OSM amenity / shop / bench / bus stop · building entrances · the composed demo-city POIs }
  class CivilianSchedule { <<NEW TKB descriptor per civilian type>> hour bands to activity weights }
  class CivilianHsm { <<existing>> Routine gains GoToSpot · DoActivity · EnterBuilding NEW }
  class Home { <<existing component>> Centre · Radius }
  class TrafficDemand { <<existing>> cars · walkers · gains an hourly profile NEW }
  class CalmHandBack { <<NEW, CGF>> a calm civilian far from units returns to SUMO }
  class TrafficPanic { <<existing>> frightened walkers become civilians }
  class WitnessCall { <<NEW>> a witness raises the incident call (Urban Incident IR-3 verb) }
  SpotSource ..> ActivitySpot
  ActivitySpot --> SpotKind
  SpotKind --|> PedPoiKind : one vocabulary
  CivilianHsm ..> ActivitySpot : picks by schedule
  CivilianHsm ..> CivilianSchedule
  CivilianHsm ..> Home
  CalmHandBack ..> TrafficPanic : the reverse way
  CivilianHsm ..> WitnessCall : on a crime or blast seen
```
*What the picture shows: the activity spots are ONE list both SUMO's walkers and our civilians use — SumoSharp's `PedPoiKind` extended, never a second
vocabulary; spots are DERIVED from the map at load, so no scenario authors them; the hand-back is the existing conversion run the other way.*

```mermaid
stateDiagram-v2
  [*] --> Wander
  Wander --> GoToSpot : the schedule picks an activity and a free spot
  GoToSpot --> DoActivity : arrived
  DoActivity --> Wander : done, or the spot's hours end
  Wander --> EnterBuilding : the schedule says home, work or shop
  EnterBuilding --> Indoors
  Indoors --> Wander : the schedule says out
  Wander --> Alarmed : fear (existing)
  DoActivity --> Alarmed : fear (existing)
```
*What the picture shows: everything new sits INSIDE today's Routine state; every fear edge stays exactly where it is, so the reactive half is untouched. Indoors
a civilian is gone from the street (no rendering cost) and may be handed back to SUMO.*

```mermaid
graph TD
  Load[terrain load, every node] --> SS[SpotSource: spots from OSM and entrances]
  BP[BrainPhase on CGF] --> Civ[Civilian HSM: schedule, spots]
  CGF[CGF node] --> HB[CalmHandBack]
  TN[traffic node, where SUMO runs] --> TD[TrafficDemand hourly profile]
  TN --> TP[TrafficPanic conversion]
  HB -->|hand-back request| TN
  Civ -->|follow-up| WC[WitnessCall -> incident dispatch]
```
*What the picture shows: spots are computed once per node at load (deterministic, no wire traffic); the schedule runs in the parallel brain phase like all
civilian logic; demand and the two conversions live on the traffic node, where SUMO runs.*

## 4. The parts — WHY each is shaped as it is *(the WHAT is in §3)*

1. **Activity spots** — derived at terrain load from OSM (`amenity=bench`, `cafe`, `shop=*`, `highway=bus_stop`, …) and building entrances, plus the composed
   demo-city POIs; each has a kind, a facing, a capacity and opening hours. ⭐ WHY: "incident can happen anywhere" applies to the city too (R-4452) — nothing is
   authored per scenario. ⚠ The OSM importer reads neither `amenity` nor `shop` today (Urban Incident §1) — the terrain lane adds them.
2. **Schedules** — a TKB descriptor per civilian type (worker, shopper, student, elderly, vendor): hour bands → activity weights (home, work, shop, leisure,
   transit). The district mix comes from the land use around the spot. ⭐ WHY: the clock already drives light and perception; one table per type, never per
   scenario.
3. **Activities** — sit (bench, café), smoke, phone, browse a shop front, wait at a stop, queue at a kiosk, chat in a pair or three (a standing ring, like the
   gather ring), work at a post. New gestures only where the IG needs one (sitting, browsing); the rest reuse the idle gestures.
4. **Traffic by time** — `TrafficDemand` gains an hourly profile (cars, walkers); buses stop at `TransitStop`s, delivery vans double-park, cars park at
   `ParkingAccess` and leave. ⭐ WHY: the SumoSharp points exist and are unread.
5. **Groups** — pairs and threes walk together (a leader and followers on one path), stop to talk; speech bubbles and waving (designed: CE-2249, CE-2255).
6. **Jobs** — a vendor at a stall, a shopkeeper in his doorway, a cleaner, a guard, a taxi at a rank; police patrols are Urban Incident §16's `CityPatrol`.
7. **Reacting traffic** — cars pull over for a siren (Road Convoy C-1…C-3), honk in a jam (a sound), and panic after a blast (AQ93 P8).
8. **Witness calls** — a civilian who sees a crime or a blast raises the incident call (the incident design's `RaiseRequest` path), so the response can start
   from the city with no Trigger. ⭐ WHY: "events that propagate".
9. **Night** — street lights and lit windows as light sources (Sensor_View §9's model), fewer people, more near bars and cafés by schedule.
10. **Animals** — stray dogs roaming a district, pigeons on squares (DESIGN_Animals' herds and flocks, given a district instead of a pen).
11. **Sound beds** — street, market, traffic, a call to prayer where regional (new Ambience kinds).
12. **The calm hand-back** — a civilian far from every unit, calm, and between spots is handed back to SUMO as a walker (the reverse of `TrafficPanic`), so the
    300-civilian ceiling holds over a long run.

## 5. Decisions — leans for the user

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
| **PL-1** | activity spots | derived at terrain load from OSM + entrances + composed POIs; one vocabulary = SumoSharp's `PedPoiKind` extended. ⭐ First slice BUILT `2027-01-01` (CE-13444 S-1): `TripSpots.Find`, [Taxi Service §9.1](DESIGN_Taxi_Service.md) | a second spot list for civilians — duplicate |
| **PL-2** | ⚠ supersedes Civilians §5d "authored routine points later" | spots found from the map, never authored | authored per scenario — the user: "incident can happen anywhere" |
| **PL-3** | schedules | per civilian TYPE in the TKB, hour bands → activity weights | per scenario — scripted |
| **PL-4** | where new activities live | inside the Routine state; fear edges unchanged | a new behaviour — a second civilian machine (CE-2322 already keeps two in step) |
| **PL-5** | traffic by time | an hourly profile on `TrafficDemand`; buses, parking, delivery from SumoSharp's points | constant density — no rush hour |
| **PL-6** | groups | a pair or three walking one path, a leader and followers | every civilian alone — reads as a crowd of strangers |
| **PL-7** | traffic reactions | pull over (C-1…C-3), honk, panic (P8) | none — a siren no one yields to |
| **PL-8** | witness calls | a witness raises the incident call | Triggers only — the city never reacts by itself |
| **PL-9** | night | street lights and lit windows as light sources, schedules thin the streets | none — a dark city at night with daytime crowds |
| **PL-10** | animals | stray dogs and pigeons given a district | pets only |
| **PL-11** | sound | street, market, traffic, regional prayer-call beds | the town hum only |
| **PL-12** | scale | the calm hand-back to SUMO | more civilians — past the measured ceiling |

## 6. Scenarios *(R-4277; realism rows where a cue exists; prefix `pl-`; ⚠ rows marked (G) need the grammar stage the incident design also needs)*

| scenario | what happens | expect rows |
|---|---|---|
| `pl-spots` | a small town at noon | civilians sit on benches, wait at stops, stand at shop fronts **(G — at a spot of a kind)** · **never** two on one single seat |
| `pl-schedule` | the same town at 07:00, 12:00, 22:00 | street counts rise for the commute, peak at midday, fall at night **(G — count by hour)** |
| `pl-bus` | a bus route with two stops | the bus stops at each stop · walkers board and leave |
| `pl-groups` | a pedestrian street | pairs walk together within 2 m · a group stops to talk |
| `pl-witness` | a shot in a street | a witness raises the call · the dispatch answers (the incident design) |
| `pl-handback` | a long run | the civilian count stays under the ceiling · calm far civilians return to SUMO |
| `pl-night` | 22:00 | street lights on · windows lit · fewer walkers |

## 7. Stages *(parked — the user: "we will get to it later or together with the incidents")*

| stage | lane | parts | depends on |
|---|---|---|---|
| **A** | terrain | OSM `amenity` / `shop` / bench / bus stop read at import; entrances kept (shared with the incident design's stage J) | — |
| **B** | backend | `ActivitySpot` + `SpotSource` (one vocabulary with SumoSharp); `TrafficDemand` hourly profile; buses, parking, delivery; the calm hand-back | A |
| **C** | behaviors | schedules, spots and activities inside Routine (both civilian behaviours); groups; jobs; witness calls | B |
| **D** | behaviors + backend | traffic reactions (C-1…C-3, honk, P8) | — |
| **E** | backend + unreal-ig | street lights, lit windows, the sitting / browsing gestures, sound beds, strays | C |

## 8. Car parks, underground garages and house garages — cars made and removed out of sight *(2026-12-28)*

> 🔒 **User, `2026-12-28`, verbatim:** *"underground garages and above-the ground packing houses? they can have inner ramps and they have no doors; they are
> still buildings with multiple floors including ramps wide enough for a vehicle (so they might count to the road net); they can also have elevators for both
> people and for vehicles; the underground floor might remove the need to go through a door that closes behind a vehicle. These places are very well suited for
> automatic car creation and removal to add to the relaism of the pattern of life; but the garages with door are almost essential for the family house garages to
> create some vehicke-based pattern of life (to create a car for a persong going to the work of for shopping or to remove a car for those coming home - that
> would fill the living wuarters with some life at certain time of days"* · *"the door is a problem that we want to solve anyway, there should be no principial
> blocker in it, just fixing some not yet handled cases"*

**Prior art (measured — one read-only sweep, design docs first):**

| piece | ✅ built (where) | ⏳ designed / ⛔ missing |
|---|---|---|
| vehicle decks on several levels | slabs + ramps baked as their own triangles (`TerrainWorldMesh.cs:17`); `SurfaceZ` / `HullSurfaceZ` keep a unit on its deck (`TerrainWorld.cs:744-760`); the vehicle navmesh layer climbs 20° (`RecastNavmeshBaker.cs:40`); ⭐ `test-town` already has a car-park deck at z 3 with a 10 m × 20 m ramp (`test-town.world.geojson:361,400`) | ⛔ no rail drives a vehicle up that ramp · ⛔ the building format has no VEHICLE ramp (stairs become people ramps, `TerrainBuildingExpander.cs:153-172`) |
| underground | buried buildings and the ground rule; `tunnel-vehicle` 4.2 × 3.5 m, the vehicle layer routes through it (`TunnelTests.cs:73`) | ⏳ D-3 "a house which is underground, including ramps" (Buried_Buildings) · ⛔ no underground garage template |
| lifts | people lifts BUILT: `Lift Car` 8880 on `TrackMotionSystem`, `LiftRide` — `mb-lift-ride`, `mb-lift-safety`, `tut-80c-the-lift` (Buried_Buildings §7.6b; ⚠ the README's 🚧 on lifts is out of date) | ⏳ a vehicle lift — TR-7 "later" |
| road levels | road nodes keep a height above ground, a point snaps to a deck or ramp (`Navigation/RoadHeights.cs`); OSM bridges become decks | ⛔ a car-park ramp / deck as part of the road net |
| SUMO parking | `ParkingArea` (`Sim.Ingest/ParkingArea.cs:10`) and `ParkingController` (travel → manoeuvre → parked → depart, `Sim.Pedestrians/Parking/ParkingController.cs:35-52`); `PedPoiKind.ParkingAccess` / `ParkingLot` | ⛔ nothing outside SumoSharp's Parking folder calls them; the composed POIs' `polygon`, `lane_seam`, `boardable_car` are read but unused |
| house garages | OSM `building=garage` is a solid prism (`BuildingRules.cs:16`) | ⛔ no garage door kind (designed: Urban Incident §17 `doorKind`), no car owned by a household |
| out-of-sight creation | a civilian who goes indoors deletes himself (`CivilianBehavior.cs:508-531`); SUMO removes a car at its trip's end (`CommandBuffer.cs:140`) | — |

```mermaid
classDiagram
  class CarParkTemplate { <<NEW building template>> decks + inner vehicle ramps · no doors · people lift / stairs · an entrance link to the road }
  class UndergroundGarage { <<NEW template, buried building>> a ramp down · one or more levels }
  class HouseGarage { <<NEW, in house templates and for OSM garages>> a Garage-kind door }
  class VehicleRamp { <<NEW building-format element>> width and slope the vehicle layer accepts }
  class GarageDoorPassage { <<NEW, shared with Urban Incident §17>> the vehicle layer passes an OPEN Garage-kind door }
  class Household { <<NEW on the civilian's Home>> its garage · its car type · who drives }
  class ParkingSpot { <<NEW, derived at load>> a car park's bays · a garage's bay · SUMO ParkingArea }
  class CarLifecycle { <<NEW>> create inside, drive out, drive in, remove inside }
  class SumoParking { <<existing, unused>> ParkingArea · ParkingController }
  CarParkTemplate *-- VehicleRamp
  UndergroundGarage *-- VehicleRamp
  HouseGarage ..> GarageDoorPassage
  Household --> HouseGarage
  CarLifecycle ..> ParkingSpot
  ParkingSpot ..> SumoParking : the same bays for SUMO cars
```
*What the picture shows: three places, ONE lifecycle — a car is created inside (a car park's upper or underground level, or a house garage behind its door),
drives out, and is removed inside again; the bays are ONE list SUMO's own parking uses too. The only door work is ONE fix shared with the stations.*

```mermaid
sequenceDiagram
  participant R as resident (schedule)
  participant G as house garage
  participant C as his car
  participant S as SUMO
  participant P as car park near work
  R->>G: 07:40 leaves for work, walks to the garage
  G->>C: created inside, behind the shut door, the resident aboard
  G->>G: the door opens
  C->>S: drives out, then MoveTo InTraffic to the car park
  S->>P: route ends at the car park entrance
  C->>P: our own path up the ramp to a free bay
  P->>P: car and driver removed on the upper deck (out of sight)
  Note over P,G: 17:30, the reverse — created on the deck, driven home, the door opens, it drives in, the door shuts, removed
```
*What the picture shows: every appearance and disappearance happens where no viewer can see it — behind a shut garage door or on an upper / underground deck;
the street only ever sees cars driving. SUMO drives the long middle; our own path does the ramp and the garage.*

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
| **PL-13** | car parks | a building template of decks with inner VEHICLE ramps and no doors, a people lift or stairs, an entrance linked to the road; bays derived at load | free slabs authored per terrain (test-town's way) — not reusable |
| **PL-14** | underground garages | a buried building (Buried_Buildings D-3) with a ramp down; the same bays and lifecycle | none — an underground floor needs no door at all, the cheapest hidden creation point |
| **PL-15** | the building format | gains a `VehicleRamp` (width and slope the vehicle layer accepts) | reuse stair ramps — they are people-sized |
| **PL-16** | house garages | a Garage-kind door in house templates; an OSM `building=garage` becomes a garage with that door instead of a solid prism | keep prisms — no car can come out |
| **PL-17** | ⭐ vehicles through a garage door (the user: "no principal blocker … just fixing not yet handled cases") | the vehicle layer passes an OPEN Garage-kind door (the door-aware filter people already use, given to the vehicle layer for Garage-kind doors wide enough) — ONE fix serving house garages and station bays | design around it — the user rejected that |
| **PL-18** | households and cars | a household on the civilian's `Home`: its garage, its car type, who drives; a schedule's "work" / "shop" trip makes the car (car + driver, one request), the return trip removes it | SUMO-only cars — no car ever leaves a house |
| **PL-19** | SUMO parking | car parks' bays become SUMO `ParkingArea`s; SUMO's background cars park and leave there (`ParkingController`, today unused) | our own parking for SUMO cars — a duplicate |
| **PL-20** | vehicle lifts | ⏳ later (Buried_Buildings TR-7) — ramps first | now — a car park works with ramps |

### 8.1 The car trip end to end — house garage → SUMO → car park, and back *(2026-12-29, R-4455; measured)*

> 🔒 **User, `2026-12-29`:** *"is that already clear how to hand the car create in family house garage to SUMO and drive it to a shopping mall and then park it in
> shopping mall parking lot or underground garage (might need special parking brain - HROT car maybe) and than the reverse operation"*

**Measured — what carries the middle today:** a move with `RoadUse.InTraffic` asks `NavigationMode.Traffic` (`MoveToExecutor.cs:63`); every such body becomes a
hand-over and SUMO spawns its shadow AT THE BODY'S POSITION (`TrafficHandover.cs` `Gather`); a destination off the net is sent as the nearest road point
(`TrafficRoadPoint.Near`, CE-9020), and at that point the move is rewritten as our own path to the real destination (`MoveToExecutor.TryDriveOn`, `:186`/`:223`).
SUMO runs only when the scenario has `TrafficDemand` (AQ93; CE-5524). ⇒ **the long middle and the far end's drive-on are BUILT; the near end is not.**

```mermaid
sequenceDiagram
  participant H as household (on Home)
  participant T as CarTrip brain (NEW, behaviors)
  participant M as MoveToExecutor (existing)
  participant S as SUMO (existing)
  participant B as BayRegistry (NEW, backend)
  H->>T: 09:10 shop trip - car and driver made in the garage bay, door shut
  T->>M: leg 1 own path to the road point at the driveway (NEW drive-on, G1)
  M->>M: Garage door opens (CE-13292), drives out
  T->>T: shuts the door behind (G5, the station rule shared)
  T->>B: reserve a free bay in the mall car park
  T->>M: leg 2 MoveTo InTraffic to the car park ENTRANCE road point (G2)
  M->>S: hand-over, SUMO drives the city
  S-->>M: arrival at the entrance, TryDriveOn (existing)
  T->>M: leg 3 own path up the ramp to the bay approach, then straight in (G4)
  T->>H: parked - car and driver removed on the deck, household records car at bay N (G6)
  Note over H,B: 11:40 the reverse - made at bay N, own path down to the entrance, InTraffic to the driveway road point, own path to the door, door opens, in, door shuts, removed
```
*What the picture shows: SUMO only ever drives road to road; every metre off the road (driveway, ramp, deck, bay) is our own path, and the hand-overs sit at named road
points, never wherever the car happens to stand. Each appearance and removal is behind a shut door or on a deck.*

| # | gap (measured) | ⭐ lean | rejected — one line |
|---|---|---|---|
| **G1** | ⛔ a car starting OFF the road (a garage, a deck) is handed to SUMO where it stands; SUMO refuses beyond its snap radius, the body holds 8 s (`TrafficShadowFollowSystem.RefusedHoldSeconds`) and then drives the WHOLE move on our own path — never in SUMO | the near-end mirror of `TryDriveOn` in `MoveToExecutor`: an in-traffic move whose start is off the net first drives our own path to the start's road point (`TrafficRoadPoint.Near` on the start), then hands over — generic, so a convoy leaving a yard gets it too | the trip brain issuing a separate first leg — every other in-traffic mover would still be refused |
| **G2** | ⛔ the far-end road point is the road nearest the DESTINATION — for a bay on an upper deck that may be the wrong street, not the car park's entrance | a building with a vehicle entrance records it (the car-park / underground templates mark the ramp foot's road point; a house garage its driveway); a destination inside it snaps to that entrance | nearest road to the bay — measured wrong-side risk |
| **G3** *(⛔ superseded by §8.2: only open lots get a bay table)* | ⛔ bays are not data (the car-park template has decks and ramps, no bay list) and nothing owns occupancy | ONE `BayRegistry` derived at load per car park / underground garage / house garage: bays with their approach point and axis; reserve / release; HROT cars use it. SUMO's own parking (PL-19) stays on ROAD-LEVEL `ParkingArea`s (street and surface lots) — SUMO does not model decks — so no bay has two owners | SUMO `ParkingArea`s on the decks too — two owners of one bay |
| **G4** | ⛔ `NavigationIntent` has no final heading — a car "arrives" at a bay in any heading | the park move: path to the bay's approach point, then a straight leg along the bay axis (the `DeckApproach` shape, `Navigation/DeckApproach.cs`), reverse-in allowed by `ReverseAllowed`; the reverse is the same out | a free-form manoeuvre planner — not needed for straight bays |
| **G5** | ⚠ only the station recovery shuts its bay door (`ShipToShore.CloseBayDoor`, `:296`) | that helper moves to one shared place; the trip brain and the station recovery both call it — a car that opened a Garage door shuts it behind | a second close-door rule for houses — duplicate · ⭐ BUILT `2027-01-01` (CE-13444 S-2): `GarageNodes`, [Taxi Service §9.3](DESIGN_Taxi_Service.md) |
| **G6** *(⛔ superseded by §8.2 C-3: no per-car memory)* | ⛔ no record of where a household's car is | an UNMANAGED component on the Home (recorded): state (home / out / parked), the car park and bay, since when; the trip brain reads and writes it | keep the parked car as an entity — a car park full of entities the trainee never sees |
| **G7** *(⛔ superseded by §8.2: the driver is removed with the car in a hidden place)* | the driver at the mall | v1: removed with the car on the deck, made again with it for the return; a pedestrian at the car park's people exit only near the trainee (PL-12's radius) | always a walker — past the measured civilian ceiling |

⭐ **The "special parking brain" is the CarTrip brain (behaviors) on an ordinary HROT car**, orchestrating the legs above with the existing MoveTo; the engine gains
three generic pieces (backend: G1 drive-on, G2 entrance snap, G3 bay registry) and one shared helper (G5). ⚠ A scenario with no `TrafficDemand` still works: the
whole trip is our own path (AQ93's rule), just without SUMO's traffic.

#### 8.1.1 G1 built — the drive-on to the road *(backend, `2026-12-29`; CE-13309; build-state: BUILT — R-4456, SD-8)*

**Proven solution** (car navigation): a route that starts off the road network has a short access leg to the nearest road before the road engine takes over.
Adopted as that leg; the leg is our own planner's (one planner per mover, CE-9020).

**INVENTORY** *(grep; `check_index_coverage` not available through the CLI)*: `TrafficRoadPoint.Near` / `OffNet` (where SUMO can take a point — lives in
`Hrot.Traffic`, which `Fdp.Toolkits` cannot reference) · `MoveToExecutor.TryDriveOn` (the far-end mirror, CE-9020) · `TerrainWorld.AttachBeyond`
(the net loader already hands the terrain a SUMO-derived capability, forwarded by the three world copiers) · no road-net query exists in FDP.

```mermaid
classDiagram
  class IRoadNetSnap { <<NEW, Fdp.Toolkit.Terrain>> +TryRoadStart(at, toward, out road, out snapMetres) bool }
  class TrafficRoadSnap { <<NEW, Hrot.Traffic>> model, placement }
  class TrafficRoadPoint { <<existing>> +Near() +NearestOnNet() +SnapRadius }
  class TerrainWorld { <<existing>> +RoadNet IRoadNetSnap? +AttachRoadNet() — NEW, forwarded by merge / derive / removal }
  class SumoNetTerrainLoader { <<existing>> Prepare attaches the snap }
  class MoveToExecutor { <<existing>> WriteIntent: drive-on · Execute: then hand over }
  IRoadNetSnap <|.. TrafficRoadSnap
  TrafficRoadSnap ..> TrafficRoadPoint
  TerrainWorld o-- IRoadNetSnap
  SumoNetTerrainLoader ..> TrafficRoadSnap : attaches
  MoveToExecutor ..> TerrainWorld : reads RoadNet
```
*The one new seam is the interface: the executor (FDP) asks the terrain, and the SUMO answer comes from the loader that already owns the net.*

```mermaid
sequenceDiagram
  participant B as brain (MoveTo, InTraffic)
  participant M as MoveToExecutor
  participant W as TerrainWorld.RoadNet
  participant N as our planner / CarKinematics
  participant S as SUMO
  B->>M: OnEnter
  M->>W: TryRoadStart(position, destination)
  alt off the net
    W-->>M: road point
    M->>N: intent PathToPoint to the road point (arrival within snap/2)
    N-->>M: Arrived (or a failed path)
    M->>M: intent Traffic to the real destination, no second snap
  else on the net, or no net
    M->>S: intent Traffic (as before)
  end
  M->>S: TrafficHandoverSystem spawns the shadow on a lane, no 8 s hold
```
*The picture shows what prose hid: the second write is the same `WriteIntent`, so the arrival test is "the intent's destination differs from the move's" — no new state.*

| decision | rejected — one line |
|---|---|
| the leg is detected by `intent.FinalDestination != MoveToParams.Destination` on an in-traffic move | a component flag — a second source of the same fact, and recorded |
| the road point prefers the carriageway heading toward the destination (`NearestOnNet` with that heading) | the nearest lane — can be the opposite carriageway (CE-9020 measured) |
| the far end's drive-on never snaps again (`WriteIntent(driveOn: false)`) | snapping there too — a priority move off the net would loop |
| a failed access leg hands over where the body stands (the behaviour before this) | failing the move — the hand-over's own 8 s fallback still drives it |
| closed edges are not known to the snap | the executor's node may not run SUMO (CE-13298 knows them only there) |

**As built** (no deviation from the diagrams; `IRoadNetSnap.cs`, `TrafficRoadSnap` in `TrafficRoadPoint.cs`, `MoveToExecutor.TryHandOver`). The access leg's
arrival radius is the move's own when it is smaller than half the snap radius. Scenario `ir-station-run`: the ambulance reaches the road point at 12.25 s and SUMO
holds it at 14.75 s; with the drive-on off, the road point is reached at 20 s and SUMO only at 22.75 s. Rails:
`MoveToExecutorTests.CE13309_…`, `AHandedOverVehicleFollowsItsShadowTests.CE13309_…`.

### 8.2 Cars made on demand; only VISIBLE parking is allocated *(2026-12-29; the user's model — SUPERSEDES §8.1 G3, G6, G7)*

⭐ **`2027-01-01` — planned together with the taxi** ([DESIGN_Taxi_Service §8](DESIGN_Taxi_Service.md)): the taxi is built first and builds the shared pieces this trip reuses — the spot query (PL-1), the person in / out by the door and walking on to a spot, the station-garage birth and removal; the blink measurement below is now the IG's (U-92, the user). The one difference kept: a household car is a plain SUMO vehicle on the net (C-2), a taxi stays an entity (it takes orders on the road).

⭐ **`2027-01-01` — the house garage end, restated by the user, and where it stands:** 🔒 *"The personal cars need to go into the garages of their family houses, which might be what Sumo is not able to do. So Sumo can drive the car in front of the garage, but I guess the HROT needs to take over, drive the car into the garage, and remove the car after the garage door has closed, so that removal is not visually distracting, and the reverse operation when we are creating the car."*

| step | state |
|---|---|
| made INSIDE the garage with the door shut; the door opens; our own path out to the road | ✅ the path through an open Garage door, out and back: CE-13292 (`lc-garage-drive` 5/5) · ✅ our path to the road point, then SUMO: G1, CE-13309 · ⛔ the birth inside and the trip that asks for it (the `TripGenerator`, C-1) — not built |
| SUMO drives the city | ✅ AQ93 |
| SUMO brings it to the road point IN FRONT OF THIS GARAGE | ⛔ G2 — today the far end is the road nearest the destination, which may be the wrong street; the house garage records its driveway road point |
| HROT takes over there and drives in through the opened door | ✅ the drive-on from the road point (`MoveToExecutor.TryDriveOn`, CE-9020) and the path through the door (CE-13292) · ⛔ under C-2 the switch from a plain SUMO vehicle to ours at that point (AQ93's hit-car path, whose paint fix is CE-13442) |
| the door closes behind it; the car (and driver) removed only once it is shut | ⛔ G5 — the close-behind helper is the station recovery's (`ShipToShore.CloseBayDoor`), to be moved to one shared place · ⛔ the removal behind the shut door (§8.2's hidden-place rule) |

> 🔒 **User, `2026-12-29`, verbatim:** *"cars for pattern of life especially those in garages should not stay there idle - that would increase the number of
> invisible and uninteresting entities - they need to be created on demand and removed when back home or in invisible place like garage bay behind a garage door.
> moreover the scenario is not defining all cars up front - they need to be added on demand depending on the rush hours etc. underground garages can be fake
> unlimited capacity place for parking there - not seen from outside, good place to born/remove cars. what needs allocation is open city mall parking lots and
> other open city parking places so that we do not plan a trip to an already occupied parking lot"* · *"note the car allocation and query resolution should be
> handled by muscle who knows the terrain. i do not understand C2 observer - car is SUMO as long as it drives on the road network (so the traffic rule applies at
> little cost) and stops being SUMO when it needs to do stuff SUMO cant - drive to off road place (incident scene etc), parking to garage etc."*

⛔ **Superseded:** my lean of the same day — every household car a permanent entity, a household record of where it is (G6), a bay table in every car park (G3).

| place | seen from outside? | role | allocation |
|---|---|---|---|
| a house garage, behind its shut Garage door | no | ⭐ a car is BORN here for an outbound trip and REMOVED here after a home trip (door shut first) | none — at most one outbound car per garage at a time (the generator's own count) |
| an underground garage; a covered car-park level | no | ⭐ FAKE UNLIMITED: born and removed at will | none |
| an OPEN lot (a mall's surface lot, other open parking) and a car park's open roof deck | **yes** | a car that parks here STAYS as an entity (no brain running, its departure time on itself) until it leaves | ⭐ **a bay table — the only thing allocated** |
| roadside parking | yes | SUMO's own (PL-19 `ParkingArea`) for SUMO's background cars | SUMO's own capacity — HROT cars never use it, so no place has two owners |

```mermaid
classDiagram
  class TripGenerator { <<NEW, the MUSCLE, serial step>> the SAME hourly profile as TrafficDemand · seeded · per-garage cars out · the trip table by car id }
  class HiddenPlace { <<derived at load, muscle>> house garages, underground garages, covered levels · born and removed here }
  class OpenLot { <<NEW entity linked to its terrain lot, owned by the muscle>> bays derived at load · BayTable unmanaged, recorded }
  class OurCar { <<an ordinary HROT car, OFF the net only>> CarTrip brain · departure time while parked }
  class SumoCar { <<existing>> a plain SUMO vehicle ON the net · drawn always · an entity only near our bodies (TrafficReplicas, R-4041) }
  class Switch { <<the two switches, SAME id>> ours to SUMO at the start road point · SUMO to ours at the end road point (AQ93's hit-car path) }
  class CarTrip { <<NEW, behaviors>> the off-net legs: out of the garage, park move (G4), door behind (G5); asks the muscle, never reads terrain }
  TripGenerator ..> HiddenPlace : origin or end
  TripGenerator ..> OpenLot : reserve a bay
  OurCar --> CarTrip
  OurCar ..> Switch
  Switch ..> SumoCar
  CarTrip ..> TripGenerator : asks - where to, which bay (EQS on the SimHost, R-3151)
```
*What the picture shows: one car, two forms — SUMO's while it drives the road net (traffic rules at SUMO's cost, an entity only near our bodies), ours only where SUMO
cannot go (a garage, a ramp, a lot, an incident scene); the muscle owns the trips, the bays and every answer about the terrain.**What the picture shows: cars exist only while they move or stand where someone can see them; every birth and removal is in a hidden place; the ONE allocated
resource is a visible bay, owned by its lot.*

| # | rule | ⭐ lean | rejected — one line |
|---|---|---|---|
| **C-1** | who makes trips | ⭐ the MUSCLE (the node that owns the terrain): a `TripGenerator` driven by the SAME hourly demand as SUMO's (PL-5) draws trips (origin hidden place or open lot → destination spot from PL-1), resolves every terrain question itself and asks for car + driver through the existing creation path (transient, seeded GUID) | the scenario lists the cars — the user: "the scenario is not defining all cars up front" · extending `AnimalArea` — it fills an outline ONCE at load · a brain-side planner — the brain never reads terrain (R-2037 / R-3151) |
| ⚠ **C-1 SUPERSEDED `2027-01-01`** | ⇒ [City Director §9](DESIGN_City_Director.md) (user: *"Yes, approved."*): the PLANNING is a brain behaviour (`HouseholdPlanner` on a control marker, the shared `CityPacing` core); the muscle keeps the terrain answers (EQS) and the bay table with its reserve → grant channel — the user's *"car allocation and query resolution should be handled by muscle"* stands | |
| **C-2** | ⭐ SUMO on the net, ours off it *(user)* | the car is a PLAIN SUMO VEHICLE while it drives the road net and OURS only for what SUMO cannot do (out of a garage, a ramp, a lot, an incident scene). Two switches keep ONE id: ours → SUMO at the start's road point (our entity removed, SUMO inserts the vehicle with the trip's destination road point); SUMO → ours at the end's road point (SUMO retires it, our car is made with the SAME id and pose — AQ93's hit-car path, built). Near our bodies a SUMO car is an entity anyway (`TrafficReplicas`, R-4041) | ⛔ my "observer" rule — withdrawn · `TrafficHandover`'s shadow (an entity kept the whole drive) — stays for units that must stay ours on the road (convoys, escorts), not for pattern-of-life cars |
| **C-3** | the return | evening home trips are drawn from the profile, born in a hidden place near a destination (or the parked car leaves its open lot) — no per-car memory | remembering each morning car — invisible state for nothing |
| **C-4** | allocation | ⭐ by the MUSCLE: a trip's lot and bay are chosen when the muscle resolves the trip (the free-bay query is its own); the OpenLot's bay table is written only by the muscle's serial step, grants in a fixed order (entity id); a full lot ⇒ the next lot with free bays near the destination, else the nearest hidden place; the parked car's release is a command to it. Same shape as a station's stock: only the owner writes it (`StationLaunchBehavior.cs:62`) | a car or a brain writing the bay table — breaks the parallel rule and R-3151 · bays in hidden places — the user: fake unlimited |
| **C-5** | the muscle's trip state | unmanaged, recorded, on one generator entity: its seed position, per-garage cars out, and the TRIP TABLE by car id (where it is going, what it does at the end) — so the SUMO → ours switch knows how the trip goes on | static fields — breaks replay and the parallel rule |
| **C-6** | a parked visible car | an entity with no brain running and its departure time on itself; at that time its CarTrip wakes and drives to a hidden place | removed and re-made — a lot would empty in front of the trainee |

⚠ **Still measured first in the S2 handoff:** that SUMO's demand and the generator share ONE profile without counting a trip twice; the cost of the two switches
(how long a car is gone between our entity's removal and SUMO's insertion, so nothing blinks); and a cap on cars that are OURS at once (off-net legs only).

**Scenarios added:** `pl-carpark-ramp` (a car drives up the inner ramp to an upper bay and is removed there — the rail test-town never had) ·
`pl-underground` (a car created on an underground level drives out up the ramp) · `pl-house-garage` (at 07:40 a car leaves a house garage — the door opens,
the car drives out, the door shuts; at 17:30 it returns and is removed inside) · `pl-sumo-parks` (SUMO cars park in a car park and leave).
**Stages added:** **B** (backend) — `VehicleRamp` in the building format, the car-park and underground-garage templates, bays, SUMO `ParkingArea` wiring;
**B′** (backend, shared with Urban Incident §17) — ⭐ PL-17 the vehicle layer through an open Garage-kind door; **C** (behaviors) — households and the car
lifecycle; **A** (terrain) — OSM garages as garages with doors.

### 8.3 The household trip — the build split, the module view and the scenarios *(coordinator, `2027-01-01`; the user: "dispatch the household trips … pick your implementation order"; rows CE-13445 / CE-13446)*

⭐ **The order:** ① **backend — the engine half (CE-13445)**, after its CE-3936 and CE-13442 (CE-13442 fixes the one SUMO → ours conversion path this half reuses): the
driveway road point (G2), the two switches keeping one id (C-2), the hidden places and the open lots' bay table derived at load (§8.2, C-4), the `TripGenerator`
on the muscle (C-1, C-5, PL-5's one hourly profile). It touches `Hrot.Traffic` and the terrain load, ⛔ none of the taxi's files, so it runs in parallel with
the taxi. ② **drone — the behaviour half (CE-13446)**, after the taxi (CE-13444), because it REUSES what the taxi builds in shared places
([Taxi §8](DESIGN_Taxi_Service.md)): the garage end (drive in, close behind — G5 moved to one place —, remove behind the shut door, and the reverse), the person
out by his door walking on to a spot, the spot query (PL-1). It builds the `CarTrip` brain: the off-net legs, the park move into a bay (G4), the household on
`Home` (PL-18). ③ later, **terrain — OSM house garages with doors (PL-16)**, so the nice city (`demo-city-green`) has them for the showcase; the feature tests
run on `living-town`, which has garages today.

```mermaid
graph TD
  LOAD["terrain load (muscle)"] --> HP["hidden places + open lots with bays + each garage's driveway road point (NEW, backend)"]
  MUSCLE["muscle serial step (SimHost / the node that owns the terrain)"] --> TG["TripGenerator (NEW, backend): PL-5 hourly profile, seeded, trip table (unmanaged, recorded)"]
  TG -->|"car + driver, one creation request, inside the garage, door shut"| CAR["our car + driver: CarTrip brain (NEW, drone)"]
  BRAIN["brain phase (parallel, every brain node)"] --> CAR
  CAR -->|"garage door open, own path out (CE-13292)"| SW1["switch ours -> SUMO at the driveway road point, SAME id (NEW, backend)"]
  SW1 --> SUMO["SUMO drives the city (existing, AQ93)"]
  SUMO --> SW2["switch SUMO -> ours at the destination's road point, SAME id, type + paint kept (AQ93 hit-car path + CE-13442)"]
  SW2 --> CAR2["our car: own path in, door closes behind (shared helper, G5), removed once shut (built with the taxi)"]
  SW2 --> LOT["or: own path to a reserved bay in an open lot (G4); driver out by his door, walks to his spot (taxi's person step)"]
```
*What the module view shows that prose hid: the trip generator is a MUSCLE step (it needs the terrain) and the car's brain runs in the brain phase; the two meet
only through the creation request and the trip table — and every off-road metre is ours while every road metre is SUMO's, with the switches at named road points.*

**Scenarios** *(R-4277; `living-town`; each states its expectation in its `description` and as `checks.json` rows + a golden; realism rows strict (R-3130),
timings are bands; the story authored in the scenario — ⛔ no `do` rows (CE-2618); a cue the grammar cannot say ⇒ extend the grammar)*

| scenario | the story | machine rows — ALL must pass |
|---|---|---|
| **`pl-house-garage`** | at 07:40 a household's car leaves its house garage for work; at 17:30 a car comes home | ① the car and its driver are made INSIDE the garage with the door SHUT (the birth frame reads the door closed) · ② the door opens, the car drives out on our own path to the driveway road point · ③ the door closes behind it · ④ it switches to SUMO there with the SAME network id (no second entity, no gap > 1 s with neither) · ⑤ SUMO drives it (in traffic, never priority) · ⑥ coming home it leaves SUMO at THIS garage's driveway road point (≤ 5 m), same id, same type and paint · ⑦ the door opens, it drives in, the door closes · ⑧ car and driver removed only AFTER the door is shut, never in view · ⑨ no contact with any vehicle or person |
| **`pl-underground`** | a car is made on an underground level, drives up the ramp and away; another comes in and is removed below | ① made and removed only on the underground level (never seen from the street) · ② up / down the ramp on our own path · ③ switches at the entrance road point, same id · ④ no contact |
| **`pl-carpark-ramp`** | a car drives into a car park, up the inner ramp to an upper deck (a covered level) and is removed there | ① up the ramp on our own path · ② removed only on a covered level · ③ never through a wall or a closed door |
| **`pl-open-lot`** | a shopper's car parks in a mall's open surface lot; later it leaves | ① a bay is RESERVED before the car sets off (the trip's lot and bay) and never given to a second car · ② the car stops IN its bay (≤ 0.5 m from the bay centre, heading along the bay axis ± 10°) · ③ the driver gets out by his door and walks to the mall's entrance · ④ the car stays (an entity, no brain running) until its departure time · ⑤ the driver walks back, gets in, the car leaves and the bay is freed · ⑥ a full lot sends the next car to the next lot with a free bay |
| **`pl-rush-hour`** *(drone — the `HouseholdPlanner` + `CityPacing`)* | the town from 06:00 to 10:00, households on `Home`, one planner marker | ① the trips follow the hourly profile (the 07:00–09:00 count above the 06:00 count, in the authored ratio band) · ② SUMO's background demand and the household trips share ONE profile — no trip counted twice · ③ cars ours at once stay under the cap (off-road legs only) · ④ no household starts a trip while its car is already out · ⑤ every trip to an open lot has its bay GRANTED before its car is made · ⑥ the planner decides on the BRAIN only (its trip table on the planner marker; nothing planned on the muscle — a rail asserts the muscle holds no planner state) · ⑦ the same seed gives the same trips (kind, household, destination, minute) on a second run, and after a replay seek back to 07:00 · ⑧ the same world at 1, 4 and 8 threads (parallel safety — not the verdict) |
| **`pl-lot-full`** *(backend — the bay reserve request → grant)* | a mall lot of 4 open bays; 6 cars asked for it within one minute (a stub planner) | ① each request gets exactly one answer (granted bay N, or refused) · ② at most 4 granted, never one bay to two cars · ③ grants in a fixed order (entity id), identical on a second run · ④ a refused car is sent to the next lot with a free bay (or the nearest hidden place) · ⑤ a bay is freed when its car leaves and can be granted again · ⑥ the grants are made only in the muscle's serial step (a rail: a brain-side write of the bay table throws under the strict world guard) |
| **`cd-pacing-rail`** *(drone — `CityPacing`, a rail, not a scenario)* | the pure core on its own | ① the same (seed, count of picks, hour) gives the same draw in any call order · ② the hourly curve scales the rate as authored · ③ a cooldown holds a kind out for its time · ④ a cap refuses past its count · ⑤ no allocation in a steady draw (`GC.GetAllocatedBytesForCurrentThread` == 0) |
| **`pl-regression`** | `lc-garage-drive`, `lc-underground`, `lc-carpark-ramp` and the taxi's `tx-go-home` | unchanged and green — the shared garage end, the switches and the bays change nothing they prove |

### 8.4 CE-13445 — the engine half, as designed *(backend, `2027-01-01`; build-state: BUILDING — G2 BUILT; Q1–Q5 approved)*

**Proven solution** (mixed traffic co-simulation — SUMO's TraCI co-sim, CARLA–SUMO): a vehicle lives in ONE simulator at a time; a hand-off removes it from one
and inserts it into the other at the same pose under the same id, and the far end is a named road point, never "the road nearest the goal". Adopted; adapted: the
id is our network id, which SUMO already carries as the vehicle's name (`TrafficMirror.cs:75` parses the name back to the id).

**INVENTORY** *(grep only — the graph index was not ready in this VM, `scripts/cbm.sh search_code` returned 0; `check_index_coverage` not in the CLI)*:
`TrafficHandover.Gather` (`:72-74`, the SUMO destination = `TrafficRoadPoint.Near(dest)`) · `TrafficShadowFollowSystem` (`:102-137`, the arrival test against the
same `dest`) · `TrafficSession.ApplyHandovers` (`:247`, `SpawnExternalVehicle(id, …)` — an external vehicle ARRIVES and leaves the sim at its destination,
`LiveCitySim.cs:1490`) · `TrafficSession.ConvertHit` + `TrafficPanic.RequestCar` (SUMO → ours, same id, type + paint — CE-13442) · `GarageEnds.TryFind`
(drone, S-2: a garage's door, inside and OUTSIDE points) · `TripSpots.Find` / `FindTripSpots` (drone, S-1) · `IRoadNetSnap` / `TrafficRoadSnap` (G1, §8.1.1) ·
vehicle ramps are Ramp walkables from `vehicleRamps` (`TerrainBuildingExpander.cs:237`), the underground garage's ramp `UndergroundFeatures.cs:415` ·
⛔ searched, none found: a vehicle-entrance record, a bay table, a switch that removes our entity for a plain SUMO vehicle.

```mermaid
classDiagram
  class VehicleEntrance { <<NEW, Fdp.Toolkit.Terrain>> +Of(world, dest) Vector2 — a garage's apron, a ramp's foot, else dest }
  class GarageEnds { <<existing, drone S-2>> +TryFind() Outside }
  class TrafficHandover { <<existing>> Gather: dest = VehicleEntrance.Of, then TrafficRoadPoint.Near }
  class TrafficShadowFollowSystem { <<existing>> arrival: the SAME VehicleEntrance.Of }
  class TrafficSwitch { <<NEW, Hrot.Traffic, muscle serial step>> ours to SUMO: remove entity, SpawnExternalVehicle named by the id · SUMO to ours: the arrival, then RequestCar }
  class TripLeg { <<NEW, unmanaged, recorded, on the traffic node>> network id · end kind (garage / bay / hidden) · end point · type }
  class OpenLot { <<NEW entity, muscle-owned>> BayTable unmanaged, recorded }
  class BayRequest { <<NEW, brain group>> lot · asker }
  class BayGrant { <<NEW, muscle group>> asker · bay or refused }
  VehicleEntrance ..> GarageEnds
  TrafficHandover ..> VehicleEntrance
  TrafficShadowFollowSystem ..> VehicleEntrance
  TrafficSwitch --> TripLeg
  TrafficSwitch ..> TrafficPanic : RequestCar (CE-13442)
  BayRequest ..> OpenLot
  OpenLot ..> BayGrant
```
*What the class view shows that prose hid: both sides of a hand-over read the end through ONE function (agreement by construction), and the switch keeps the trip's
end in a recorded row on the node that owns SUMO — the only place that sees the car while it is a plain SUMO vehicle.*

```mermaid
sequenceDiagram
  participant C as our car (CarTrip brain, drone)
  participant X as TrafficSwitch (muscle)
  participant S as SUMO
  participant P as TrafficPanic.RequestCar
  C->>X: at the driveway road point, InTraffic to the end (a garage or a lot)
  X->>X: TripLeg row written (id, end kind, end point, type)
  X->>S: SpawnExternalVehicle(name = network id, dest = VehicleEntrance.Of(end) road point)
  X->>C: our entity removed (the same frame SUMO has it)
  S-->>X: arrived - the vehicle leaves the sim at the end road point
  X->>P: RequestCar(same id, pose, type + paint) with the TripLeg end
  P-->>C: our car again, CarTrip drives on through the door or to the bay
```
*The picture shows the one gap a frame could open: removal and insertion happen in the same serial step, so no frame has neither form.*

```mermaid
graph TD
  SER["muscle serial step (the node that owns the terrain and SUMO)"] --> X["TrafficSwitch (NEW)"]
  SER --> G["BayTable grants, entity-id order (NEW)"]
  BR["brain phase (parallel, every brain node)"] --> CT["CarTrip / HouseholdPlanner (drone, CE-13446)"]
  CT -->|"BayRequest (brain group)"| G
  G -->|"BayGrant (muscle group)"| CT
  LOAD["terrain load"] --> VE["VehicleEntrance / hidden places / open lots (NEW, derived)"]
  HO["TrafficHandover.Gather, each SUMO step"] --> VE
  SF["TrafficShadowFollowSystem, each frame"] --> VE
```
*Who calls each piece each frame: the switch and the grants only in the muscle's serial step; the brain only writes requests.*

⭐ **Q1–Q5 answered `2027-01-01` 17:15** ([steer](../../blueprints/batches/STEER_Coordinator_To_Backend_CE13445_Q1_Q5.md)): all five leans ✅. **Q2's limit:** the `TripLeg` holds ONLY what the muscle needs to hand the car
back — the destination road point, type + paint, and WHICH brain entity takes it over; ⛔ the trip's meaning (why, what next) stays in the planner's table on the brain (City Director §9).
**Q5:** one open lot is added to `living-town` (for `pl-open-lot` / `pl-lot-full`).

**Q4 detailed `2027-01-01` (measured before building)** — the cross-node pattern is EQS's and the animation channel's: a brain-group request + a status in the muscle group, each a
`GlobalComponentIds` entry, a group bit (`HrotOwnershipGroups.cs:182` precedent) and a NED descriptor (`AllDescriptors.cs` dt 101 precedent). ⇒ **`BayRequest`** (brain group, on the
asker: `Seq`, `Lot`, `Op` Reserve / Release, `Bay`) and **`BayGrant`** (muscle group, on the asker: the answered `Seq`, `Lot`, `Bay` or −1, `Result`, `NextLot`). ⭐ **A lot needs NO entity**
(deviation from §8.2's `OpenLot` entity, marked here): it is static terrain (R-3151), so its index in `OpenLots.Of(world)` names it the same on every node. The **`BayTable`** (occupant id per
lot × bay, unmanaged, recorded) is muscle-LOCAL — the brain learns only its own grant, and "a lot with a free bay" is an EQS answer solved on the muscle (R-3151). Written only by the
`BayGrantSystem` in the muscle's serial step, requests taken in entity-id order.

**Q1–Q3 detailed `2027-01-01` (measured before building)** — ⛔ the switch cannot be a new `RoadUse` (the 3-bit field is full: `NavmeshFirst` = 7, `NavigationConstants.cs:131`) nor a
flag bit (`NavigationIntent.Flags` bits 0–4 taken). ⇒ **the brain asks for the switch with a `TripLeg` on its OWN car** (the brain group, `dtTripLeg` **289** — measured free on every branch):
the end point, and WHICH brain entity takes the car back (Q2's limit — nothing of the trip's meaning). The traffic node, on the car's in-traffic hand-over (`TrafficHandover.Gather`), instead of a
shadow: copies the row — type + paint read from the car — onto a traffic-local record entity (the same component type, recorded, no network id), spawns a PLAIN external vehicle named by the
network id to `VehicleEntrances.Of(end)`'s road point, and ends our car through the one teardown path (`DestroyEntityCommand` — forwarded to its owner, CE-2247). On that vehicle's
arrival (it vanishes from SUMO's frame at its end road point) the row's car is made again by `TrafficPanic.RequestCar` (same id, pose, type + paint — CE-13442) and the row is dropped;
the taker (the planner, drone's CE-13446) gives the new car its next leg.

**Q1–Q3 as built `2027-01-01`** — `TripLeg` (`FDP/Toolkits/Fdp.Toolkits/Traffic/TripLeg.cs`, id 248; `dtTripLeg` 289, the Brain group), `TrafficHandover.Plain` (the gather marks a
car carrying a `TripLeg`), `TrafficSession`: a plain hand-over is spawned ONCE under the car's own id (never a shadow, never taken back), `TryTakeSwitched` / `ForgetSwitched`;
`TrafficSwitchSystem` (`Hrot.Traffic`, in `TrafficPack` after the panic system): the record (type, paint, last pose) + our car ended through `NetworkEntityDestroy`; on the plain car's vanishing
`TrafficPanicSystem.PublishCar` — the car half split out of K7's `RequestCar` (one request for both; the panicking driver stays K7's). `TrafficShadowFollowSystem` skips a switched car.
Rails: `AVehicleHandedToSumoArrivesTests.CE13445_APlainHandover_…` (the session; red-proved: no plain branch ⇒ red), `PedestriansPanicIntoCiviliansTests.CE13445_OurCarBecomesSumos_…`
(end to end: ours ended, SUMO drives it under OUR id, back at its end with the same id, type and paint, no driver; red-proved: the paint not passed). Traffic 132/132, the wiring rails
505/505. ⏳ The brain's side (a node that puts the `TripLeg` on its car and drives it in traffic) and the garage / ramp scenarios are next.

**The brain's switch + `pl-house-garage` ④ ⑥ as built `2027-01-01`** — `TripNodes.AskTheSwitch` + the curated `TripBySumo` (ask the switch, then the order move in traffic; the stub
planner). Measured on the way, both fixed where they live: ① a garage apron lies INSIDE SUMO's 10 m snap radius, so it was sent as-is and SUMO took the FAR carriageway (a U-turn it
refuses, every step) ⇒ `TrafficRoadPoint.Near(byDirection)` — an entrance's road point is always the lane the car approaches on (the hand-over and the return both); ② the returning car was
silently dropped by `NetworkSpawningSystem`'s duplicate guard — the id still mapped to OUR dead car (its entry not yet pruned) ⇒ a mapping to a DEAD entity is freed (logged), a live one still
blocks. The returning car is made AT its end road point (SUMO's last frame saw it up to a step short). ⚠ The checks grammar's `near` takes one unit by exact name or network id, not a wildcard —
row ⑥ names the id `1001` (which also proves "the same id"). `pl-house-garage` PASS 4/4 + golden, stepped-hash 1/4/8 STATE EQUAL (read check + world guard). Rails:
`SpawnSystemTests.CE13445_AnIdWhoseEntityIsDead_…` (red-proved); traffic 132/132.

**`pl-underground` as built `2027-01-01`** — measured: an in-traffic move from the UNDERGROUND deck took the road nearest the car (246.8, 80 — straight through the ground), its path blocked
mid-ramp, and G1's fallback handed it over there (> 10 m from a lane: SUMO refused). ⇒ `MoveToExecutor.TryRoadStart`: a start on a deck or below ground gets onto the road from its ramp's
ground foot (`VehicleEntrances.TryRampFoot`) — ⛔ not a ground-level garage (its apron is inside the snap radius: the car would skip its drive out — measured red on `pl-house-garage` and
`ir-station-run`, so the rule is off-ground only). The access leg now logs its road point and how it ended (`[Nav]`, once per move). `pl-underground` PASS 6/6 + golden, stepped-hash
1/4/8 STATE EQUAL; `pl-house-garage`, `ir-station-run`, `tx-go-home`, `lc-garage-drive`, `lc-underground`, `lc-carpark-ramp` green; `MoveToExecutorTests` 17/17.

**③ hidden places + `pl-carpark-ramp` as built `2027-01-01`** — `HiddenPlaces.IsHidden` (`FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/HiddenPlaces.cs`): below the ground · a deck above the ground
under its building's top level (`StoreyZ`, ⛔ an open roof is seen) · a garage behind its SHUT door (the door entity's `DoorState`). The muscle answers (`IsHiddenPlace` EQS template,
`0xC4A6C793`); the brain asks (`HiddenPlaceNodes.VanishWhereHidden`, R-3151) and is put away through the one removal (`GarageNodes.PutAway`, after the phase). Curated `ParkHidden`
(move, then vanish) is the stub. Not derived at load as a list (§8.2 said "derived at load"): the test is asked of the terrain where the car stands — nothing to keep in step. `pl-carpark-ramp`
8/8 + golden (a REALISM car told the same on the open street stays — red-proved: the check dropped ⇒ it vanishes in sight), stepped-hash 1/4/8 STATE EQUAL. ⚠ Grammar gap: no cue for "a
car never passes through a building wall" (`throughwall` is a person in a vehicle's layout) — the ramp row stands in for it.

**`pl-open-lot` ① ⑥ as built `2027-01-01`** — a second lot, **"Corner lot"** (226–238 × 133–144, 4 bays), so a full lot can send a car on: `pl-lot-full` ⑥ now grants the two refused
cars bays 0 and 1 of the Corner lot (their second request). Curated **`ParkInLot`** (reserve FIRST, then the order move — never set off for a lot with no bay: the user's *"so that we do not plan a
trip to an already occupied parking lot"*). `pl-open-lot` 6/6 + golden (each shopper granted while still where it started, different bays, then at the lot), stepped-hash 1/4/8 STATE EQUAL.
⏳ Rows ②–⑤ (the park move into the bay, the driver out, the stay, the leave) are drone's CE-13446.

**Q4 as built `2027-01-01`** — ids **245–248** (R-4479), descriptors **287 `dtBayRequest` · 288 `dtBayGrant`**. `BayRequest` / `BayGrant` / `BayTable` / `BayGrantSystem`
(`FDP/Toolkits/Fdp.Toolkits/Terrain/OpenLotBays.cs`; the system in `SimHostCoreLogicPack`'s simulation list — the muscle's serial step), the brain's node `BayNodes.ReserveBay` and the
curated behaviour `ReserveBay` (`Hrot.AI.Behaviors/Brains/ReserveBayBehavior.cs`), the wire pair `EntityBayTranslators.cs` (the VehicleLights shape). A holder is keyed by its network id
(else its entity). ⚠ Deviations: **"a brain-side write throws"** is by construction, not a throw — only `BayGrantSystem` (Fdp.Toolkits) writes the table, a brain node writes only its own
`BayRequest`; and the entity-id sort cannot be red-proved today (📐 the query already walks by index, even across archetypes) — it stays as the guarantee. ⏳ Not built: an EQS
"nearest lot with a free bay" — a refusal names the next lot instead (`NextLot`). Rails: `BayGrantSystemTests` (① one answer each · ② ≤ 4 granted, one bay each · ③ id order, same on a
rerun · ④ refused ⇒ the next lot · ⑤ a release frees · a vanished holder frees; the held-bay rule red-proved), `TheDescriptorMapIsWiredTests`, `HrotOwnershipGroupsTests`,
`ComponentIdCatalogueTests`. Scenario `pl-lot-full`.

**Q5 as built `2027-01-01`** — `TerrainSurface.Tag` (the world file's `tag`, as a POI's) and `OpenLots.Of(world)` (`FDP/Toolkits/Fdp.Toolkits/Terrain/OpenLots.cs`; derived once per
world, cached): `TerrainOpenLot` (surface, label, centre, `TerrainBay[]` — centre, nose-in axis, aisle approach; the bay number is the index). Rows run from the longest edge as bay · aisle · bay;
a row with no room for its aisle is left out. `living-town` gains **"Shop lot"** (200–212 × 133–144, across the y 150 road from shop-b): 4 bays. Rail
`LivingCityTemplatesTests.CE13445_AnOsmParkingSurface_…` (red-proved: the tag not read ⇒ no lot). ⚠ For terrain: `demo-city-green`'s parking needs the `amenity=parking` tag on its surfaces.

**G2 as built `2027-01-01`** — `VehicleEntrances.Of` (`FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/VehicleEntrances.cs`), no deviation from the class view. A garage is "in" when the point is
behind the door plane AND inside the door's building footprint; a deck's ramp is its own building's, else (the underground garage's shaft is a separate building) the
nearest ramp within 80 m whose far end is at the destination's level. Called by `TrafficHandover.Gather` and `TrafficShadowFollowSystem` (the arrival). Rails:
`GarageEndsTests.CE13445_…` (house garage, car-park deck, street point unchanged), `LivingCityTemplatesTests.CE13445_…` (underground deck; red-proved); traffic 129/129.

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
| **G2** | where a trip to a garage / car park ends | `VehicleEntrance.Of(world, dest)`: a destination in a garage (`GarageEnds`, the car deeper than the door) ⇒ its apron (`Outside`); on a deck / below ground with a vehicle ramp ⇒ the ramp's ground foot; else `dest` — called by BOTH the hand-over and the arrival test | a stored per-building record — derived from the door / ramp the terrain already has |
| **Q1** | the switch ours → SUMO | remove our entity and `SpawnExternalVehicle` a PLAIN vehicle named by the network id in the same serial step (the user's C-2) | keep the shadow hand-over — the body stays an entity all trip, which C-2 rejects |
| **Q2** | where the trip's end lives while SUMO drives | a recorded `TripLeg` row on the traffic node, keyed by the id | on the SUMO vehicle — SUMO keeps no payload and a replay would lose it |
| **Q3** | SUMO → ours | the external vehicle's arrival (it leaves the sim at its end) ⇒ `RequestCar` with the same id, pose, type + paint (CE-13442), the brain named by the `TripLeg` | a second conversion path — ruling 9 |
| **Q4** | the bay channel | `BayRequest` in the brain group, `BayGrant` in the muscle group (R-180), grants in entity-id order in the serial step; a brain-side write of the table throws | the brain writes the table — C-4 |
| **Q5** | where an open lot and its bays come from — ⛔ measured `2027-01-01`: NONE exist (living-town's only `surface` is the paved square; `SpotKind.ParkingLot` has no reader; no bay data anywhere) | a `surface` polygon tagged `amenity=parking` (OSM's own tag) is an open lot; its bays are DERIVED at load — rows of 2.5 × 5 m along its longest edge with a 6 m aisle, each bay its centre + axis; ⭐ living-town gets one lot (4 bays, for `pl-lot-full`) next to the shops | bays authored one by one — every map would need them · OSM `parking_space` ways only — most maps lack them (a later override, not the base) |

### 8.5 CE-13446 — the behaviour half *(backend, `2027-01-02`, moved from drone; build-state: DESIGN — `CityPacing` BUILDING, the rest waits on §8.5 B-1…B-4)*

**Proven solution** (activity-based travel demand — MATSim, SUMO's `activitygen`): each household has a day plan (home → work/shop → home); trips are drawn from a time-of-day
departure curve, seeded; the plan, not the vehicle, is the persistent record. Adopted; adapted: the plan is the planner's blackboard (City Director §9), the car exists only while it moves
or stands where it is seen (§8.2).

**INVENTORY** *(grep; the graph index not ready in this VM)*: `TrafficDemand` (`FDP/Toolkits/Fdp.Toolkits/Traffic/TrafficDemand.cs` — ⛔ NO hourly field: PL-5 is not built) ·
`ScenarioClock.StartUtcTicks` (the scenario's time of day) · `Home` (`Creatures/CreatureComponents.cs:54` — a civilian's home point) · drone's S-1 `TripSpots.Find` / `FindTripSpots`,
S-2 `GarageNodes.Out / In / PutAway`, S-3 `RideNodes.GetIn / GetOutAndWalkOn` · the taxi's birth `DroneStrikeGroups.AskForItem` (car + crew, the type's default task; `TaxiDispatchBehavior.Launch`)
· backend's engine half (§8.4): `TripNodes.AskTheSwitch`, `BayNodes.ReserveBay`, `HiddenPlaceNodes.VanishWhereHidden`, `VehicleEntrances`, the switches · ⛔ searched, none found: a pacing
core, an hourly curve, a household record, a park move into a bay (G4).

```mermaid
classDiagram
  class CityPacing { <<NEW pure, Fdp.Toolkits/CityLife>> +Draw(seed, picks, hour) · +Due(rate, curve, hour) · cooldowns · caps }
  class HourlyCurve { <<NEW, InlineArray 24>> weight per hour }
  class TrafficDemand { <<existing + Hourly>> PL-5: the ONE profile SUMO and the planner read }
  class HouseholdPlanner { <<NEW behaviour, control marker 8862>> blackboard: seed, picks, the trip table (≤ 32 rows) }
  class CarTrip { <<NEW behaviour, on the car>> legs: garage out, switch, park or garage in, vanish }
  class GarageNodes { <<existing, drone S-2>> Out In PutAway }
  class RideNodes { <<existing, drone S-3>> GetIn GetOutAndWalkOn }
  class MyBayPoints { <<NEW, backend B-7>> EQS: the asker's granted bay, approach + centre }
  class BayTurnIn { <<NEW, backend B-7>> Plan Apply: lead, one arc, straight in (the solver, beside DeckApproach) }
  class TripNodes { <<built §8.4>> AskTheSwitch }
  class BayNodes { <<built §8.4>> ReserveBay }
  class HiddenPlaceNodes { <<built §8.4>> VanishWhereHidden }
  HouseholdPlanner --> CityPacing
  CityPacing ..> HourlyCurve
  HouseholdPlanner ..> TrafficDemand : reads Hourly
  HouseholdPlanner ..> BayNodes : reserves before the car is made
  HouseholdPlanner ..> CarTrip : the car is made with it (AskForItem)
  CarTrip --> GarageNodes
  CarTrip --> TripNodes
  CarTrip --> RideNodes
  CarTrip --> HiddenPlaceNodes
```
*What the class view shows: the behaviour half adds only the pacing core, the planner and the car's brain; every step a car takes is a node that already exists.*

```mermaid
sequenceDiagram
  participant P as HouseholdPlanner (marker brain)
  participant M as muscle (EQS, bays, creation)
  participant C as CarTrip (the car's brain)
  P->>P: due? CityPacing.Due(rate x Hourly[h]) - draw a household (seed + picks)
  P->>M: EQS - its garage, a destination spot (S-1) / a lot
  P->>M: BayRequest (a lot trip) - BayGrant before the car is made
  P->>M: AskForItem - car + driver INSIDE the garage, door shut, CarTrip with the trip
  C->>M: GarageNodes.Out - door opens, out, door shuts behind
  C->>M: TripNodes.AskTheSwitch, then the move in traffic - SUMO's, then ours again
  C->>M: park in the bay (G4) or GarageNodes.In / VanishWhereHidden
  C-->>P: the trip row closes (read by the planner next tick)
```
*The picture shows the one order that matters: a lot trip's bay is granted BEFORE its car exists, and the planner never touches the car — it reads its row back.*

```mermaid
graph TD
  BR["brain phase (parallel)"] --> HP["HouseholdPlanner - the marker's BT"]
  BR --> CT["CarTrip - each car's BT"]
  HP -->|"follow-up, serial"| AFI["AskForItem (creation)"]
  SER["muscle serial step"] --> BG["BayGrantSystem (built)"]
  SER --> SW["TrafficSwitchSystem (built)"]
  EQS["EqsModule 10 Hz"] --> ANS["garage / spots / hidden answers (built)"]
  TN["traffic node"] --> DEM["demand target x Hourly[h] minus household cars on the road (NEW)"]
```
*Who runs each frame: the planner and the cars in the brain phase; creation only as a serial follow-up; SUMO's background target read from the same curve on the traffic node.*

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
**`CityPacing` as built `2027-01-02`** — `FDP/Toolkits/Fdp.Toolkits/CityLife/CityPacing.cs`: `HourlyCurve` (InlineArray 24), `Draw` / `Unit` / `Pick` (a function of seed, picks and hour only),
`RateAt`, `NextDue` (the hour's mean interval jittered 0.5–1.5 by the draw), `Cooled`, `UnderCap`, `HourOf` (the scenario clock's local hour). No state, no allocation. Rail `CityPacingTests`
(`cd-pacing-rail` ①–⑤ + the hour; red-proved: the hour out of the draw · the cooldown flipped · the cap off by one).

⭐ **B-1…B-4 approved `2027-01-02`** ([steer](../../blueprints/batches/STEER_Coordinator_To_Backend_CE13446_B1_B4.md)); `pl-lot-full` ⑥ accepted BY CONSTRUCTION (the table's one writer). PL-18's civilian
`Home` link is a LATER step (B-2). **B-1 as built:** `TrafficDemand.Hourly` (`HourlyCurve`, appended; all 0 = flat, `HourWeight`), on the wire as three packed words (a byte per hour in tenths);
`TrafficSwitchSystem.BackgroundTarget` = `TargetCars × HourWeight(h)` − the switched household cars, handed to the session (`TrafficRuntime.SetCarTarget` → `SetCarDensity` between steps, only when
it changes). Rails: `EntityTrafficDemandWireTests.CE13446_…`, `PedestriansPanicIntoCiviliansTests.CE13446_TheBackgroundTarget_…` (red-proved: the household cars not taken off).
**B-3 as built:** `BayRequest.For` (the row) + `.OnBehalfOf` (whose row — a car for its planner), appended, on the wire; the holder key = owner × 64 + row (`long`; `BayTable` 96 bays, 768 B); a bay
is freed when RELEASED or when its holder ENTITY is gone (⚠ SUPERSEDES Q4's "a bay whose holder no longer asks is freed" — a planner asks for one row at a time and holds many). Rails:
`BayGrantSystemTests.CE13446_APlannerHoldsABayPerTripRow_…` (red-proved: the row out of the key), `…CE13445_TheBayTable_HasNoWriterButTheGrantSystem` (`pl-lot-full` ⑥ by construction — a source
scan; red-proved: a stray mention). `pl-lot-full`, `pl-open-lot` PASS.

| **B-1** | where PL-5's profile lives | `TrafficDemand.Hourly` (24 weights, authored in the scenario; default flat); SUMO's background target = `TargetCars × Hourly[h]` **minus the household cars on the road as plain SUMO cars** (the switched ones — SumoSharp does not count external cars, `LiveCitySim.cs:1500`) ⇒ no trip counted twice | a second curve on the planner — two profiles drift |
| **B-2** | where a household is | the trip table rows ARE the households: authored on the planner (≤ 32: its garage point, car type, the destinations) — PL-18's "household on the civilian's `Home`" deferred (no civilian need exist for a car to leave a garage) | one entity per household — hundreds of idle entities (the user: not idle) |
| **B-3** | the bay held for a trip that has no car yet | the planner holds it: `BayRequest` asked by the planner for the row, the grant copied into the row; the CAR inherits it by keeping the same holder key (the planner's id + the row) — needs `BayRequest.For` (the row) and the holder key = asker × 64 + row | the car reserves once made — row ⑤ ("granted before its car is made") fails |
| **B-4** | how a car gets its brain and its trip | the planner's follow-up calls `AskForItem` with `CarTrip` as the task and the trip in the creation attributes (garage, destination, lot/bay, taker = the planner) | a TKB default task on the car type — every civilian car would start a trip |
**The paced planner + `pl-rush-hour` as built `2027-01-02`** — `HouseholdPlannerBehavior.Pace` (authored `rate` > 0 ⇒ the rows are HOUSEHOLDS): `CityPacing.NextDue` at the rate × the
scenario's ONE profile (`TrafficDemand.Hourly`, B-1 — read at a draw only; flat when not authored), one household AT HOME drawn by `CityPacing.Pick` (seed + count of draws), none while
the cars ours at once are at `cap`; 8 rows; the planner's state in ONE blackboard field (⚠ 📐 a tree selector must name one field — `bb => bb` threw at build). The checks grammar's
`exists` gained `"ever": true` (every distinct entity since the start, sampled every frame like a heading cue — trips whose cars left the world). ⛔ **Deviation:** the scenario runs
06:50–07:10 (the 07:00 step), not 06:00–10:00 — the same step for a twelfth of the run (R-4277 minimal data; 455 s wall). 📐 the first draw at 706 s (hour 6's rate 7.2/h), five draws in
07:00–07:10. ✅ ① (≤ 1 trip before 07:00, ≥ 4 by 07:10 — this seed's expectation, R-3130) · ③ (never > 4 ours) PASS + golden. ② by the B-1 rail; ④ by construction (`Pace` draws only a
waiting row); ✅ ⑥ rail `CE13446_ThePlannersState_LivesOnTheBrainOnly` (a source scan; red-proved) · ✅ ⑧ stepped-hash 1/4/8 STATE EQUAL · ⑦ a second run: the three stepped-hash runs of one seed
are STATE EQUAL (⏳ the replay seek).
**⑤ lot trips as built `2027-01-02`** — a row `"end": "lot"` (+ `"lot"`): the planner's row goes `Reserving` first (its OWN `BayRequest` with `For` = the row — B-3; one request at a time;
refused ⇒ the next lot with a free bay, else the car is never made), then the car; the car's last leg is `TripLegKind.ParkInLot` (+ `TripLeg.Lot`, appended, on the wire): `CarTrip`
reserves UNDER THE PLANNER'S KEY (`ReserveBayParams.For` / `OnBehalfOf` ⇒ the grant system's `HeldIn` hands it the same bay), parks (the turn-in), writes its own leg `Done` and STAYS
(📐 returning Success, the transient car was cleared from its bay); `Done` closes the row (the cap counts it no more). 📐 The car SUMO hands back keeps id, type and paint but NOT the
planner's name ⇒ rows after the switch judge it by network id. `BayTurnIn` takes its approach side from the car's position relative to the bay (📐 a lead beyond the bay made it turn
about in the aisle). ⚠ **Limit (measured):** a car that leaves SUMO WITHIN the turn-in's reach (2r + depth, ~15 m) of its bay gets a hairpin it cannot make (it parked 20–45° off) —
the lot trip's SUMO end is authored upstream along the aisle (`pl-rush-hour`: (185, 141)); ⏭ a loop or reverse-in for the close start is a manoeuvre planner (G4 rejected it). 🔴 **OPEN `2027-01-02`:** with the SUMO end upstream (the car leaves SUMO at (177.2, 148.3), the lead at (184.7, 141.4) — the right side) the lot car still ends 0.4–0.6 m from its
bay centre but **more than 40° off its axis** (probes 15–40° all red), while the SAME bay from the SAME side parks at 182° in `pl-open-lot` (the car there starts still, in the lot's
approach). ⇒ what differs is the car arriving straight off its SUMO leg; not yet found. `pl-rush-hour` ⑤'s heading row stays strict (red); ① ③ ⑤ made / granted-before / in-the-bay PASS.

**G4 the park move — as built `2027-01-02` (WIP), premise FAILED (R-106: this item stops, the batch goes on)** — `MyBayPoints` (EQS, R-3151: the asker's own granted bay as two points —
its approach in the aisle and its centre; `BayPointsGenerator` resolves the asker through `EqsContext.Self`, ⚠ 📐 a child sensor's observer is the sensor) · `ParkInBayNodes.ParkInBay` (ask → order
move to the approach, radius 1.5 → straight to the centre, radius 0.4; the channel released between legs, the `DoorNodes` rule) · `ParkInLot` = reserve → park (📐 its old first leg to the authored
lot point never ended: the cars crept 3.07 m from it, radius 3). The check grammar's `heading` cue gained an ABSOLUTE form (`"yaw"`, compass) for "nose in ± 10°". 📐 **Measured:** Shopper 2
stops 0.05 m from its bay centre but **60–90° off the bay's axis** (along the aisle); Shopper 1 tangles with it in the aisle and never parks. ⛔ **G4's premise fails:** the design assumed the car
reaches the approach point ALIGNED with the bay; it arrives along the aisle, and the approach is only 5.5 m out (half a bay + half an aisle) — less than a car needs to turn 90°. ⇒ **B-7 asked**
([note](../../blueprints/batches/NOTE_Backend_To_Coordinator_CE13446_B7_Park_Move.md)).

**B-7 as built `2027-01-02`** — ✅ lean A ([steer](../../blueprints/batches/STEER_Coordinator_To_Backend_CE13446_B7.md)). ⭐ **Where:** the solver, beside `DeckApproach` (the same
kind of fix — a vehicle's path reshaped for its hull at the one choke point every ground path passes), NOT the brain: a vehicle's path (turn radius > 0) that ENDS within 0.6 m of an
open-lot bay's centre gets its last stretch from `BayTurnIn.Apply` (`Navigation/BayTurnIn.cs`, pure): the far path kept → a LEAD point 2r + 2 m upstream along the aisle → ONE
quarter arc (centre `O = mouth − r·a`, r = 1.25 × the hull's turn radius, capped 1 m inside the aisle) → the mouth → the centre. The corner INTO the aisle is rounded
(`CornerRounding` on the path up to the arc's start only); the arc is kept as drawn (after the solver's own corner rounding). The brain's `ParkInBay` is one move to the
centre (radius 0.4, 1.5 m/s). 📐 Each piece measured (live `PathTrace` + pose samples): rounding the whole path erased the arc (a 2 m curve at the mouth); no lead ⇒ the car met
the aisle beside the arc and looped; a square corner into the aisle ⇒ 3.6 m overshoot, progress jumped onto the arc, 135° into the bay; the minimum radius ⇒ the lookahead cut it
(40° off). As built: both shoppers in their bays, nose in (one alone: heading 182°). ⛔ Reverse-in not built (every derived bay has a full aisle before it). Rails
`BayTurnInTests` (2, red-proved: the arc's centre on the wrong side). `pl-open-lot` ① ② PASS + golden, stepped-hash 1/4/8 STATE EQUAL; `pl-lot-full` PASS. ⏳ ③–⑤ (driver out,
the stay, the leave) next.

**③–⑤ the visit — WIP `2027-01-02`** — `ParkInBayNodes.Visit` after the park: the driver (`TrafficStopTalkBehavior.DriverOf`) is told `AlightAndWalk` to the authored `walkTo` (the
shop's front, `shop-b` (220, 154.5)); the stay starts when he is THERE (📐 counted from his getting out, a 20 s stay turned him back half-way); then `Embark` back, `BayNodes.ReleaseBay`
(new: the car's own `BayRequest` with `Op = Release`), and a move to `leave`. Orders to the driver after the phase (R-4212). The shoppers are household cars (1057: a real driver; the
1002 civilian car's driver is abstract). `LocomotionMoveTo.Stop` holds the car once parked. 📐 **Measured:** ③ a driver gets out and reaches the shop ✅ · ② 🔴 Shopper 1 stops
0.54 m past its centre (row ≤ 0.5; it passes the centre at 0.23 m and rolls on — arrival at 0.15 m made it hunt for 40 s) · ② 🔴 Shopper 2, parking BESIDE a parked car, is pushed
off its arc past the mouth and out of the lot — ⛔ NOT backend's: committed `5fa065d92d` passed both; after the `07:04`–`08:15` merges committed HEAD fails Shopper 2 alone (aero's
CE-13461 / CE-13470 avoidance; `43f1681bf7` reverted alone does not fix it) — [note](../../blueprints/batches/NOTE_Backend_To_Coordinator_CE13446_Parking_Beside_A_Car.md) ·
④⑤ — **as built (same day):** after he is aboard, `SettleSeconds` 4 (📐 driving at once, the car was held with him in its door and the move failed blocked in 1.5 s), then it
BACKS OUT 5.5 m along its own heading (`LocomotionMoveTo.Issue(reverseAllowed)`; 📐 nose in against the lot's edge, a forward leave failed blocked), gives its bay back, and drives to `leave`;
a held leg is tried twice more. The turn-in's path ends 0.35 m short of the centre (`BayStopShortM`, the hull's roll after arrival: 📐 0.54 m past without it). ✅ **Shopper 1: ① ② ③ ④ ⑤ all
PASS** (at the shop 58 s, back in 89 s, home, bay Released — the freed row red-proved: the release skipped). 🔴 Shopper 2's rows wait on the parking-beside-a-car regression (reported).

**B-5 / B-6 + the planner as built `2027-01-02` (WIP)** — ✅ approved ([steer](../../blueprints/batches/STEER_Coordinator_To_Backend_CE13446_B5_B6.md)). `Urban_HouseholdCar` **1057** (TKB, `CityCar`, a civilian
at the wheel, default task `CarTrip`; DIS as the civilian car; ⛔ not 1003, retired) · `TripLeg.Leg` (`TripLegKind` Awaiting / Switch / GarageIn / ParkHidden) + `Row`, on the wire · `CarTripBehavior`
(one node over `GarageNodes.Out / In`, the order move, `VanishWhereHidden`) · `HouseholdPlannerBehavior` (≤ 4 authored rows on the marker's blackboard; the scenario clock's minute; the car made
through the one creation request after the phase; its id learnt from its leg; ⚠ 📐 the resolver can hand back the DEAD car until the returning one takes the id — a phase moves on "no live car
still carrying the switch leg", never "no entity"; the returned car's last leg written after the phase) · `CityPacing.MinuteOfDay`. `pl-house-garage` (the planner, 07:40 / 07:41): ①②③④⑤⑥⑦⑧
and the door shut at the end PASS; 🔴 OPEN: the morning car, back from SUMO at the car park's entrance, never climbs to the covered deck (it stays at ground level inside the car park —
`pl-carpark-ramp`, starting still on the same ground, climbs) — next, from the recording. 🔴 OPEN: a move DOWN to the underground deck (260, 80, −4) ends on the ground above it in the live
scenario (`HiddenPlaceNodes`: "(260, 81.9, 0) is not a hidden place"). 📐 Narrowed `2027-01-02`: the move DOES aim at (260, 80, **−4**) (`MoveToExecutor` now logs a
move off the ground, once per move), the live world query reads the current (merged) terrain, and the navmesh's nearest-poly search favours the polygon nearest in height (±4 m) — yet the car drives
to the ground over the deck and "arrives" there (a move's arrival is judged flat). ⇒ the muscle's path to a point UNDER another drivable surface ends on the upper one. ⏭ Next: from the recording
(`POST /replay/search` for the car's intent, `/entities/{id}` for its path), not more reading. `pl-underground`'s second half needs it. ⛔ searched `who-has.sh underground deck vehicle path`: nobody on it.

| **B-5** *(measured `2027-01-02`)* | ⚠ B-4's `AskForItem` carries NO task (`DroneStrikeGroups.cs:196` — a car runs its TYPE's default task); the taxi is told its work by a record the station writes after the phase (`TaxiJob` 502, `TaxiDispatchBehavior.cs:89`) | ⭐ the same shape: a **household car** TKB type whose default task is `CarTrip`; the car's work is its own `TripLeg` with a `Leg` kind (`Switch` to SUMO · `GarageIn` · `ParkHidden` · `ParkInLot`) and the target — ONE component (id 248, dtTripLeg, brain group), no new id | a new `CarJob` component — an id from the nearly empty space (R-4480) |
| **B-6** | who gives the car that comes BACK from SUMO its last leg (a NEW entity, no brain state — §8.4 Q3) | ⭐ the taker (the planner, Q2): it sees its row's car id alive again and writes its `TripLeg { Leg = GarageIn / ParkHidden / ParkInLot }` after the phase (`RuleAfterPhase.Run`, the taxi's pattern); the car's default `CarTrip` does it | the traffic node restoring the leg — Q2's limit (no trip meaning on the muscle) |

## 9. PL-8 — the witness call: the city reports its own incident *(drone, `2026-12-29`; R-4456; [the handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Drone_Living_City_S5_Witness_Calls.md); PLAN_Living_City §13 WC-1…WC-5)*

### 9.1 INVENTORY — measured `2026-12-29` *(⚠ grep + call-site reads; the codebase-memory graph was not consulted — coverage is NOT graph-confirmed)*

| asked | found — ⭐ every piece already exists |
|---|---|
| "he heard a blast" | ⭐⭐ **`CivilianBehavior.BlastFright:1095`** — `Fear.LastClass == SoundSourceClass.Explosion && HeardAt` fresh. Written by **`CivilianFearSystem:91-95`**. ⇒ the witness test is this one, widened by a distance |
| the call itself | ⭐⭐ **`ReportInjection.InjectTo`** — *"the ONE report path"*, used by `ServiceVerbs.RaiseRequest` (CE-13314) to put a `CommandReport{Kind=Request}` into the HQ's `CommandPicture.Requests`. ⛔ No second call mechanism |
| the request kinds | `RequestKind.Casevac` · `FireService` · `Police` (`RaiseRequestKinds`), already parsed and already crossing the wire |
| the civilian machine | ⭐ **`CivilianHsm`** (`CivilianBehavior.cs`, 1 250 lines) — an `HsmBuilder` graph: Routine · Alarmed · Drop · Cower · Panic · Shelter · Watch · Casualty · Surrender …, transitions `On(0).GoTo(x).Guard(…).Polled()` |
| the gesture | `GestureKind` (`Combat/Gestures.cs`) ends at **`Treating = 12`** ⇒ `PhoneCall = 13`, appended. ⚠ On the wire (`EntityDemeanour.Kind`) — `wire-id-check.py` |
| "not incapacitated" | `Injury.IsIncapacitated` — the same test the carry rules use |
| the HQ | LC-1's macro `services/emergency-services` (PLAN §5, SD-9) |

### 9.2 The shape — ⭐ ONE new state in the machine that already exists

```mermaid
stateDiagram-v2
    [*] --> Routine
    Routine --> Alarmed: Frightened
    Routine --> Drop: BlastFright
    Drop --> Alarmed: DroppedAlarmed
    Alarmed --> Calling: WitnessDue
    Cower --> Calling: WitnessDue
    Watch --> Calling: WitnessDue
    Calling --> Alarmed: Called
    note right of Calling
        NEW (CE-13333): he stands still,
        PhoneCall gesture, and injects the
        request once. Everything else exists.
    end note
```
*What the picture shows that prose hid: the call is a STATE beside the others, not a step inside panic — so a man who has already dropped, cowered or stayed to watch can still be the one who phones, and a man in Panic or Casualty never does.*

```mermaid
sequenceDiagram
    participant B as the blast
    participant F as CivilianFearSystem
    participant C as CivilianHsm (the witness)
    participant R as ReportInjection.InjectTo
    participant H as the dispatch HQ
    B->>F: an Explosion-class sound
    F->>C: Fear.LastClass = Explosion · HeardAt · FrightFrom
    C->>C: seeded 20–90 s (shock first) — per man, no time in the seed
    C->>C: Calling: stand still, GestureKind.PhoneCall
    C->>R: CommandReport{Request, Casevac, At = FrightFrom, Wia}
    R->>H: into CommandPicture.Requests
    H->>H: its stations answer (an ambulance, a police car)
    C->>C: Called ⇒ back to Alarmed
```
*What the picture shows: the call carries the place HE knows — the sound's source, not the true blast point — so a wrong-ish place is correct behaviour, not a defect.*

### 9.3 The numbers *(WC-1…WC-5; every one an authored param with PLAN §13's default)*

| | |
|---|---|
| who | heard an Explosion within **150 m**, or sees a casualty / a fire; ⛔ never `Incapacitated`, never already calling |
| when | a **seeded 20–90 s** after the fright — shock first; the seed is the man (`SimRng.FromSim(self.Index, …)`, no time in it), as `Frozen` already does |
| what | `Casevac` when he knows of wounded, else `Police`; the place is `Fear.FrightFrom`; `Wia` = the casualties he can see |
| he calls ONCE | per incident — a second blast within the window does not re-call |
| WC-5 | the LC-2 attack macros gain `call: auto \| none` (default `auto`, as built); `none` leaves the call to the witnesses — ⛔ never a second macro |

⚠ **WC-3's dedupe (one incident for many calls) is behaviors' CE-13315 slice B** — this design does not build it; the scenario's five-caller row waits on it.

### 9.4 As-built *(drone, `2026-12-29`; CE-13333 — `build-state: BUILT` for the behaviour half)*

| the design said | ⭐ as built |
|---|---|
| ONE new state in the existing machine | ⭐ exactly that: `Calling` + `CallState` + the `WitnessDue` / `Called` guards + `EmergencyDispatch`. No new call mechanism — the report goes through `ReportInjection.InjectTo`, the one `RaiseRequest` uses |
| he calls from his alarm, his cower or his watching | ⚠ **AND FROM SHELTER — a correction measured while building:** a man 20 m from a blast PANICS and runs first, so with only those three **nobody phones in a bombed street at all**. The states he calls from are the ones where he has STOPPED: Alarmed · Cower · Watch · Shelter. ⛔ Still never from Panic (running), Casualty (down), Surrender or Riot |
| the HQ | ⭐ RECOGNISED, not linked: the LC-1 macro gives its HQ the `SupportCommand` SOP, so an entity running that behaviour IS a dispatch HQ; the nearest wins. ⚠ Scanned per CALL (once in a man's life), never per frame; the query is per thread |
| the gesture | `GestureKind.PhoneCall = 13`, appended after `Treating`; `wire-id-check` OK. ⏭ a NOTE to unreal-ig for the clip |
| the rails | 5 in `CivilianHsmTests` (the feature's own suite), red-proved by 3 COMPILING mutations: drop the down-man rule · ignore the radius · let him call twice — each reds exactly its own rail. Suite 46/46, and 46/46 under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` |
| ⚠ **a weak rail caught and replaced** | the first *"an incapacitated man never calls"* rail drove the whole machine — and **passed with the rule deleted**, because the machine takes a downed man to `Casualty` anyway. It now asserts `WitnessDue` DIRECTLY, and the mutation reds it |
| ⭐ **he is ON THE PHONE for 8 s** | 📐 the first build sent the call and returned Success on the SAME tick, so the gesture lived one frame and no map or IG could ever show it. `CallSecondsDefault = 8` |
| ⭐ **ONE call, the two requests a bombing brings** | Police always, plus Casevac when he can see hurt people — 📐 the LC-2 bomb macro's own scripted trigger raises exactly that pair; a witness is not more use than that |
| ⭐ **he calls from Routine too** | 📐 measured live: a civilian 10 m from a blast is calm again by ~120 s and back in his routine ⇒ without a Routine edge the capability can never fire for a man who simply calmed down |
| ⛔ **not built here** | `CivilianReact` (a civilian under orders) gets no call: his reaction ends when he is calm and his task restarts, so a call there needs its own decision about interrupting an order. Named, not silently skipped |

### 9.5 ⛔ HISTORY — what was not proved, and how it was found *(drone, `2026-12-29`; `CE-15037`, FIXED)*

⛔⛔ **The rails pass and the live capability does NOT fire.** 📐 On `living-town`, with a real charge and three bystanders 65–75 m off: they hear it
(`Fear.LastClass == 6`, `HasFrightFrom == 1`), they are alive and unhurt — and **not one reaches `Calling`**; no `Demeanour` is written for any of them.

⚠⚠ **And the scenario meant to prove it would have been a FALSE GREEN.** Its *"the HQ receives a Request"* row **passes with the witness switched off**
(`WitnessHeardWithinM = 0`): exactly two requests arrive either way, at the same instant, from the staff Casevac / the HQ's own sensing. ⇒ 🔒 **a bare
`report` row cannot prove a witness call — the row must be pinned to a NAMED caller** (`report` `by`, or his phone gesture).

⇒ `pl-witness` is **deliberately not committed**: a scenario that passes without the feature is worse than no scenario. 📄 `CE-15037` carries the next step
(instrument which arm of the guard fails live), and the scenario is written and held beside it.

### 9.6 ⭐⭐ THE DIAGNOSIS — why it cannot work from a guard *(drone, `2026-12-29`; `CE-15037`)*

📐 **Instrumented live** (the guard printing every arm, every 30 s, on `living-town`): **five civilians DO hear the blast** — `class=6`, `hasFrom=1`,
2–69 m away, none incapacitated, radius 150 — so **every input holds**, and the call still never fires.

| ⛔ the two causes, both measured | |
|---|---|
| ⭐⭐⭐ **an HSM GUARD IS READ-ONLY** | its state is handed to it **by value**, so `ws.Due` / `ws.HasFrom` written in `WitnessDue` are thrown away — and a component **added** from a guard is dropped as well. ⇒ a witness can remember **nothing** from inside the guard. 📌 The telltale was `HASFROM=1` never once appearing in 854 instrumented lines |
| ⭐⭐ **his FEAR FORGETS** | `Fear.LastClass` falls back to **0** as he calms, long before a 20–90 s shock is over, so the guard cannot re-read the fear later either. ⚠ `HeardAt` and `HasFrightFrom` DO survive — only the class is lost |

⇒ ⭐ **The shape that must work:** an **ACTIVITY** captures the blast (activities' writes persist, as `CivilianMind.SetMode` already relies on) into a
component; the guard only **reads** it. `GlobalComponentIds.WitnessCall = 487` is reserved for it.
⚠ **A first attempt at exactly that broke five unrelated civilian rails and was reverted** — the behaviour is back at 47/47 green. The next round redoes
the capture and must first check whether `WitnessCall` is readable by a `field` check at all (`[DataPolicy(NoScenario)]` may keep it out of the dump; if so
the scenario observes the **phone gesture** instead).

⭐ **Also learned, and kept:** the civilians nearest the bomb are killed or left incapacitated, and an incapacitated man never calls — so a witness scenario
needs bystanders at a distance **by construction**.

### 9.7 ✅ FIXED — the shape that works *(drone, `2026-12-29`; `CE-15037`; `pl-witness` 8/8)*

| ⭐ the three pieces | |
|---|---|
| **an ACTIVITY remembers** | `RememberBlast`, called from `Drop` (the state a blast always puts him in), writes a `WitnessCall` component: WHERE he heard it and WHEN his shock ends. ⚠ It cannot be done in the guard — a guard is read-only (§9.6) |
| **the guard only READS** | `WitnessDue` = he remembers a blast · he has not called · he is not down · his shock is over |
| **ONE GLOBAL transition** | beside Casualty's, at `Priority(1)` (Casualty keeps 2, so a man who is DOWN still never phones): wherever he is, a due call is made. ⛔ Per-STATE edges never fire — 📐 he leaves every state that carries one long before 20–90 s are up |

⭐ **Proved, not assumed:** `pl-witness` passes **8/8**, and with the witness switched off (`WitnessHeardWithinM: -1`) **six rows fail**, the two station rows included.
📌 The stations now answer at **53.75 s — the exact moment the first bystander calls** (before the fix they answered at 48 s whatever the civilians did, which is what made the first scenario a false green).

| ⚠ two traps worth keeping | |
|---|---|
| **the id** | `WitnessCall` first took **487** — which is `HeatSource`, declared `public const int HeatSource = 487, FireState = 488;` on ONE line, so a `= 487;` scan missed it and the collision only appeared at run time (*"Component ID collision"*). ⭐ Now **500**; 📐 the whole 476–495 block is exhausted |
| **the one-frame phone** | the `Called` guard fired on the SAME tick the call was sent, so the machine left `Calling` at once and the gesture lasted one frame. ⭐ The hang-up time (`Until`) lives on the component, and the guard waits for it |


## 10. CE-13405 — PEOPLE TALK AND ARGUE *(ui, `2026-12-31`; [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Ui_Talk_Argue_And_Park_Benches.md) frozen at `cd8632a5fa`; [steer R-4473](../../blueprints/batches/STEER_Coordinator_To_Ui_Incident_And_Stability_First.md); build-state: **BUILT** `2026-12-31` — ⭐ read §10.12 (as built) with it: it supersedes TA-7 and part of §10.7)*

> 🔒 User, `2026-12-31` (via the handoff): the Unreal IG has clips for *"emotional discussion between people standing on the street, like angrily pointing at
> someone or yelling at someone … talking to other person standing … So please make sure HROT supports those."*

**Done when:** `lc-street-talk` on `living-town` — pairs and a trio chat (they face each other, one talks at a time), one argument heats up to yelling and pointing
and they part; `lc-street-argument` — an argument that grows into drone's street fight (CE-13378). Rails red-proved. Civilians only; nothing changes for anyone
who is not given `talkShare` or a quarrel (R-4473: stability first).

### 10.1 INVENTORY *(`2026-12-31`, at `86a765c825`; graph AND grep; ⚠ `check_index_coverage` is not available through the CLI — absences are "not found", not proven)*

Queries: `scripts/cbm.sh search_graph` `label: Class`, `name_pattern` `.*(Gesture|Demeanour|Conversation|Talk|Argu|StreetFight|Partner|Civilian).*` → **45**
(no `Conversation`, `Talk`, `Argu…` or `Partner` class) and `.*(Fight|Speech|Callout|Bubble|Facing|Chat|Gather|Ring|Mood|Anger).*` → 396 (noise; the hits
that matter: `CalloutState`, `Callouts`); `search_code` `StreetFight` → 3; `PhoneCall` → 22; grep over `Hrot/`, `FDP/`, `tools/unreal/`, `docs/`.

| need | ⭐ what exists (measured) |
|---|---|
| what he says, TO WHOM, on the wire | ⭐⭐ **`Utterance {Kind, Target, Until}`** (`Civilians/Speech.cs:66`), replicated as `dtUtterance` with the target as a network id (`EntityUtteranceTranslators.cs:56`, `:121`); `UtteranceKind.Talk` (quiet) and `Insult` (shouted, `IsShouted`); readers `Of` · `Addressed` · `HeardWithin`. ⚠ It holds a SPEAKER only, while he speaks — a listener has none |
| the gesture | `GestureKind` 0–14 (`Combat/Gestures.cs:12`, `Cuffed = 14` last), one door `Gestures.Set`; on the wire as `EntityDemeanour.Kind` |
| the mood | `Demeanour {Kind, Mode, Fear, Anger}` (`CreatureComponents.cs:106`) — mood written by the serial `CrowdSystem.WriteMoods` (`CrowdSystem.cs:198`) from `CivilianState.Anger`; anger fades 0.02/s (`:59`, `:530`) |
| the calm civilian | `CivilianHsm` `Routine` (`CivilianBehavior.cs:504`): walk within 12 m of `Home`, pause 3–10 s, phone in 30 % of pauses |
| the argument | ⭐ **`StreetFightBehavior`** (CE-13378, `StreetFightBehavior.cs`): `Meet → Argue (fists raised, Insult) → Fight ⇄ Breather → Part`, an ORDER to each man naming the other (`inject/street-fight`). Mode `Brawl` from 3 m (`:104`) |
| `Brawl` side effects | an incident for the crowd (`CrowdSystem.cs:284` → onlookers, `FocusFight`, the witness's call), no walk avoidance between two brawlers (`CarKinematicsSystem.cs:2998`), no fear from a blow (`CivilianFearSystem.cs:117`) |
| facing a standing man | ⛔ **none**: *"there is no facing request for a standing man"* (`CivilianBehavior.cs:1008`, Civilians §5f ③); `MoveToParams` is full (`LocomotionMoveTo.cs:115`) |
| idle life over a talker | `RestlessSystem` leaves a behaviour's gesture alone (`RestlessSystem.cs:348`) but steps an idle man about unless he is Busy (`:100`: Treating · PhoneCall · HandsUp) |
| cross-entity reads in the brain phase | `Utterance` and `Demeanour` are declared stable reads (`BrainReads.cs:120`, `:145`) |
| the IG today | it GUESSES: FistRaised + anger → yell / shake fist; Gather / Watch → `Talk.N` clips; anger ≥ 2 in Routine → `Argue` (`HrotDpsPeople.cpp:203-214`; `TalkClips = 5`, `HrotDpsPeople.h`). ⚠ An undeclared enum value makes an older IG build drop the whole `PersonState` sample (`NOTE_UiIntegration_To_UnrealIg_Strike_Cuffed_Bag.md`) |
| golden cost of a field | `Demeanour` is in **123 of 369** goldens (9 smoke canaries), hashed per component and compared in full (Scenario_Regression §4, *"nothing masked"*) |

### 10.2 The proven solution, and what we take *(CLAUDE.md "start from the proven solution")*

| piece | what it is | ⭐ we… | why here |
|---|---|---|---|
| **F-formation** (Kendon) | a standing group shares an O-space: members stand on a ring and face its centre; a pair face each other | ✅ adopt — 2 face each other, 3 on a ring | it is what the IG's clips assume; a ring is the Gather ring's shape (`RingPoint`) |
| **turn-taking** (conversation analysis) | one speaker at a time; the next takes the floor after a short gap at the end of a turn | ✅ adopt — by construction, from the speakers' own `Utterance.Until` | no messages between brains: the rule reads what is already replicated |
| **ambient conversation points** (open-world games) | two pedestrians stop and "talk" (clip + head turn), no dialogue | ✅ adopt — HROT says WHO and WHEN; the IG plays the clip | sound and lips stay the IG's (DESIGN_IG_Squad_Radio: HROT is the trigger) |
| dialogue trees, lip sync, topics | content | ⛔ reject | nothing in training reads what they say |

### 10.3 The picture

```mermaid
classDiagram
  class CivilianHsm { <<existing>> Routine · Alarmed · Gather · Watch · ... · Talk NEW state, declared LAST }
  class TalkState { <<NEW blackboard slice, appended at the END>> Share · Phase · Anchor · Until · LastEnded }
  class Conversation { <<NEW static, Hrot.AI.Behaviors>> PickPartner · Ring · FloorDue · RingPoint }
  class StreetFightBehavior { <<existing>> Meet · Quarrel NEW · Argue · Fight · Breather · Part }
  class StreetFightState { <<existing>> + QuarrelSeconds · NoBlows · NextBeatAt APPENDED at its end }
  class Partner { <<NEW component, unmanaged, recorded, NoScenario>> Other : Entity · Seeking : byte }
  class Partners { <<NEW door>> Seek · Set · Clear · Of }
  class Utterance { <<existing>> Kind Talk or Insult · Target · Until }
  class Gestures { <<existing door>> + Talking 15 · Pointing 16 · Yelling 17 APPENDED }
  class Demeanour { <<existing, unchanged>> Kind · Mode · Fear · Anger }
  class CrowdSystem { <<existing, unchanged>> WriteMoods from CivilianState.Anger }
  class RestlessSystem { <<existing>> Busy += in a conversation }
  class BrainReads { <<existing>> + Partner declared }
  class EntityPartner { <<NEW topic dtPartner>> EntityId · PartnerId }
  class SimNetGateway { <<external repo>> PersonState.Gesture names · PartnerId ASK }
  CivilianHsm --> TalkState
  CivilianHsm ..> Conversation
  StreetFightBehavior --> StreetFightState
  Conversation ..> Partner : reads the ring
  Conversation ..> Utterance : reads the floor
  CivilianHsm --> Partners : own entity
  StreetFightBehavior --> Partners : own entity
  CivilianHsm --> Gestures
  StreetFightBehavior --> Gestures
  CivilianHsm --> Utterance : Talk to him
  StreetFightBehavior --> Utterance : Insult to him
  Partners --> Partner
  Gestures --> Demeanour : Kind
  CrowdSystem --> Demeanour : mood
  RestlessSystem ..> Partner
  Partner ..> EntityPartner : egress, Utterance-shaped
  EntityPartner ..> SimNetGateway
```
*What the picture shows that prose hid: ONE new component (`Partner`, only on people who talk or argue) and no new field on any component an existing scenario
carries — so no existing golden moves. Speech stays `Utterance` (heard), the arms stay `Gestures` (seen); the partner is the only new fact on the wire.*

```mermaid
sequenceDiagram
  participant A as civilian A (lower index)
  participant B as civilian B
  participant V as tick-start view
  Note over A,B: both in Routine, pausing, each drew Share under talkShare
  A->>A: Talk state: Partner.Seeking = 1
  B->>B: Talk state: Partner.Seeking = 1
  A->>V: next tick: nearest seeker within 6 m is B
  B->>V: next tick: nearest seeker within 6 m is A
  A->>A: mutual: Partner.Other = B, he stays (anchor), turn-step
  B->>B: mutual: Partner.Other = A, two-leg walk to 1.7 m, ends facing A
  A->>A: floor: A's last turn is oldest, so A: Talking + Utterance Talk to B, 3 to 8 s
  B->>V: reads A's Utterance.Until
  B->>B: listening: no gesture, Partner = A
  B->>B: at A's Until + seeded gap: Talking + Utterance Talk to A
  A->>A: his own end, 40 to 120 s: Waving 1.5 s, Partner cleared
  B->>V: A's Partner no longer names B
  B->>B: Waving 1.5 s, Partner cleared, back to Routine
```
*What the picture shows: nobody writes anybody else. Pairing is MUTUAL-NEAREST over the same tick-start view, so both decide the same tick; the floor goes to
the member whose last turn ended earliest (tie: the lower index), so two never start together — one talks at a time BY CONSTRUCTION, not by luck.*

```mermaid
stateDiagram-v2
  [*] --> Meet
  Meet --> Quarrel : quarrel over 0, within 1.7 m
  Meet --> Argue : quarrel 0, as today
  Quarrel --> Argue : quarrel over, blows on
  Quarrel --> Part : quarrel over, blows off
  Argue --> Fight
  Fight --> Breather
  Breather --> Fight
  Fight --> Part : enough, too long, or warned
  Part --> [*]
  note right of Quarrel
    NEW: anger 0.3 to 1.0, Talking then Yelling and Pointing,
    Insult to him on each yell. Mode NOT Brawl:
    no crowd incident, no police call
  end note
```
*What the picture shows: the argument is the street fight's FRONT, not a second behaviour; with `quarrel` 0 (every existing scenario) the machine is today's.*

```mermaid
graph TD
  subgraph CGF["CGF node, every frame"]
    FS[CivilianFearSystem, serial] --> CR[CrowdSystem, serial: WriteMoods]
    CR --> BP[BrainPhase, PARALLEL per entity]
    BP --> T[CivilianHsm Talk state]
    BP --> Q[StreetFight Quarrel phase]
    BP --> RS[RestlessSystem, serial, gateOnAuthority]
  end
  T -->|own Partner, Utterance, gesture| EG[egress on the brain owner: dtPartner NEW, dtUtterance, dtDemeanour]
  Q -->|own Partner, Utterance, gesture, CivilianState.Anger| EG
  EG --> IN[ingress on every other node]
  IN --> GW[SimNetGateway extension in a HROT node: DPS PersonState]
  GW --> UE[Unreal IG: the clip, the head turned to PartnerId]
  CRA[CivilianReact: a civilian under an order] -.->|never enters Talk| T
  style CRA fill:#fdd,stroke:#c00,stroke-dasharray: 5 5
```
*What the picture shows: every writer is inside the brain phase on the node that owns the brain (`CgfLogicPack.cs:252`, `:257`, `:370`); the IG learns
the partner only through the gateway (an ASK, §10.8). Dead edge, red: `CivilianReact` (a civilian whose task is an order) never talks — named, not silently
skipped (as §9.4 names it for the call).*

### 10.4 Decisions *(leans; each rests on the claim table §10.5)*

| # | decision | ⭐ lean | rejected — one line each |
|---|---|---|---|
| **TA-1** | where the conversation lives | a **`Talk` state of `CivilianHsm`**, entered from `Routine` by a read-only guard (`TalkDue`: `talkShare` > 0, he stands, his per-man draw for this 20 s slot, 60 s since his last talk), with **every edge `Routine` has** (fear, Watch, Gather, Casualty, Calling, Drop, Surrender, Dispersing); declared LAST so no state id moves | a step inside the `Routine` activity — it cannot read the new params without shifting the blackboard (goldens) · a new behaviour — a second civilian machine (PL-4) |
| **TA-2** | who pairs with whom | **mutual nearest seeker within 6 m**, read from `Partner.Seeking` on the tick-start view; a third joins a standing pair within 5 m when no lower-index seeker joins the same tick; a ring of 4 sheds its highest index | the serial `CrowdSystem` as matchmaker — it would need ring fields on `CivilianState` (123 goldens move) · an invitation by `Utterance` — O(all speakers) per brain and three-way races broken by time-outs |
| **TA-3** | turn-taking | the member whose **last `Utterance` ended earliest** takes the floor at `max(Until) + gap` (gap 0.3–1.5 s seeded by the ring and that time); a turn is 3–8 s; tie → lower index | fixed slots — mechanical, never a short reply · each man at random — two talk at once |
| **TA-4** | ⭐ **how the partner travels** | **a NEW component `Partner {Other, Seeking}`** (12 B, unmanaged, recorded, `NoScenario`), added WITH its value the first time he seeks or quarrels; replicated as `dtPartner` / `EntityPartner {EntityId, PartnerId}` (8 B, on change) by translators shaped exactly like `EntityUtteranceTranslators` (`TryGetNetworkId` / `TryGetEntity`). 📐 Wire: a pair publishes ~2 samples per conversation (+1 per turn in a trio, the listeners re-aim); recording: 12 B per talker, only on change | ⭐ **a field on `Demeanour`** — measured: it moves **123 of 369 goldens (9 smoke canaries)**, a wide blast radius under R-4473 · `Utterance.Target` alone — a listener has no utterance, and DPS `Utterance` is an event without a duration · a field on `CivilianState` — brain-local, and the same golden churn |
| **TA-5** | what `Partner.Other` names | **whom he attends to now**: the speaker his addressee (in a trio, a seeded pick of the two), a listener the speaker; in a quarrel, his opponent | a fixed ring id — the IG would still need the face/head target |
| **TA-6** | the gestures | **`Talking = 15`, `Pointing = 16`, `Yelling = 17` APPENDED** (merge `coordinator` right before; `wire-id-check`); a yell always ALSO says `Insult` to him (shouted — heard by `HeardWithin` and acoustic perception), as `StreetFight` already does; calm talk says `Talk` (quiet) | speech as a gesture only — Civilians §5o rejected it (*"a man can shout AND raise his fist"*): the voice stays `Utterance` · no gestures, the IG infers from `Partner` + mood — the guessing the user wants gone |
| **TA-7** ⛔ SUPERSEDED, §10.12 | facing | **by the approach**: the comer walks to a point 1 m beyond his ring point, then to it (arrival 0.3 m) and ends facing the centre; the anchor makes a 0.5 m turn-step out and back; the IG turns the head / upper body to `PartnerId` | a facing request on the locomotion channel — `MoveToParams` is full and it touches every mover (R-4473) |
| **TA-8** | spacing | **1.7 m** for a pair (a trio on a 1.0 m ring, 1.73 m apart) — just outside the walk's 1.6 m avoidance, inside the 2 m of Civilians §5o; ⭐ the closer, realistic 1.0–1.3 m is an **ASK to terrain's CE-13408** (§10.8), never decided here | 1.2 m now — the walk's avoidance pushes them round each other (📐 drone measured the circling in CE-13378) |
| **TA-9** | ⭐ **the gate — "a situation"** | conversation: only a calm `Routine` civilian with **`talkShare` > 0 — default 0**, so no existing scenario changes; argument: **only an order** (`StreetFight` with `quarrel` > 0, macro `inject/street-fight` params `quarrel`, `blows`) — never emergent | talk on by default — every town scenario's civilians start chatting (asked: [DECISIONS_Ui](../../blueprints/batches/DECISIONS_Ui.md)) · an emergent argument — a cause would have to be invented |
| **TA-10** | the argument's shape | `StreetFight` gains a **`Quarrel`** phase before `Argue`: stands at 1.7 m, anger 0.3 → 1.0 over `quarrel` s, each man's own beat 2–4 s: anger < 0.45 `Talking`, < 0.7 `Yelling`, then `Pointing` / `Yelling`; `Partner = opponent`; then `Argue` (blows on, the default) or `Part` (blows off). **Mode stays Routine in Quarrel** | a separate `Argue` behaviour — a second walk-up / part, and an order hand-over between two behaviours · `Brawl` in Quarrel — an argument would draw a crowd and a police call |
| **TA-11** | no golden moves | the new params and state go at the **END** of their blackboards (`TalkState` after `Drop`; the quarrel fields at the end of `StreetFightState`, the last member), zero when unused | params in `CivilianParams` / `StreetFightParams` — shifts every later byte: all `CivilianHsm` goldens, and the street fights' |
| **TA-12** | idle life | `RestlessSystem` holds a man **Busy** while `Partner.Other` is set or his gesture is Talking / Pointing / Yelling | a listener idling off his ring point every 6 s (the CE-18132 trap) |

### 10.5 Claim table — what the leans rest on

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the proven solution is the F-formation + one-speaker turn-taking; adopted, not dialogue | — | §10.2 (literature; open-world "scenario points") |
| `Utterance` carries a target across the wire, as a net id | ✅ `EntityUtteranceTranslators.cs:56`, `:121` | ✅ People_Display §8 G1; Civilians §5o (CE-2249: *"talk — two civilians standing in Routine / Gather within 2 m"*) |
| a field on `Demeanour` moves 123 / 369 goldens | ✅ measured: `grep -l '"Demeanour"' scenarios/**/golden.json`; 9 in `docs/smoke.json` | ✅ Scenario_Regression §4: every component hashed, *"nothing masked"* |
| an HSM guard cannot write | ✅ §9.6 here (measured, CE-15037) | ✅ §9.7 |
| no facing request for a standing man | ✅ `CivilianBehavior.cs:1008`; `LocomotionMoveTo.cs:115` (`MoveToParams` full) | ✅ Civilians §5f ③ |
| `Brawl` makes an incident and drops avoidance | ✅ `CrowdSystem.cs:284`; `CarKinematicsSystem.cs:2998` | ✅ Everyday_Calls §13.5 |
| `Partner` / `Utterance` / `Demeanour` are legal cross reads | ✅ `BrainReads.cs:120`, `:145` (Partner: added in step ②) | ✅ CLAUDE.md parallel table, row 2 |
| the IG guesses from the mood today | ✅ `HrotDpsPeople.cpp:203-214` | ✅ DRAFT_Unreal_Image_Generator U-83 / U-84 |
| blackboard bytes after the old end are zero ⇒ same hash | ⛔ **assumed — step ⓪ measures it**; if false, TA-11 costs a golden re-record and goes to the user before step ③ | ⛔ searched Scenario_Regression, none found |
| a man keeps his arrival heading while standing | ⛔ **assumed — step ⓪ measures it**; if false, TA-7 falls back to the IG turning him (no HROT heading claim, the `bearing` rows dropped) | ⛔ searched Civilians §5f, Person locomotion docs: none found |
| appending a state last keeps every state id | ⛔ **assumed — step ③'s zero-churn gate proves it** | ⛔ searched, none found |

**Step ⓪ measured** *(`2026-12-31`, at `91d81b1600`)*:

| assumption | result |
|---|---|
| appending fields at the end of `CivilianBlackboard` (480 B) and `StreetFightState` (blackboard 88 B) moves no golden | ✅ with 16 B appended to each, `s6-street-fight`, `ua-civ-routine-alarm` and `pl-witness` give the same results and the same golden diff as without |
| a standing man keeps his arrival heading | ✅ in `CarKinematicsSystem` (a walk to a point, rotation unchanged 6 → 20 s); the live check is scenario row 6 |
| a state declared last keeps every state id | ✅ by construction: `HsmNormalizer` numbers breadth-first in declaration order and every `CivilianHsm` state is top-level (`Fetch`, CE-13395, was appended the same way) |
| ids | component ids 161 and 165 free on every pushed lane; descriptor ordinal **286** free (highest anywhere is 285) |

⚠ **The baseline is not clean**: on this head, before any CE-13405 change, `s6-street-fight` and `ua-civ-routine-alarm` already differ from their committed
goldens, and `pl-witness` fails *"a second witness calls too, in his own time"*. So step ③'s zero-churn gate is judged as **the same golden diff as this
baseline**, not as *matches the committed golden*.

### 10.6 The parallel rule, per new step *(CLAUDE.md "BEHAVIOUR CODE RUNS IN PARALLEL")*

| step | reads (other entities — from the tick-start view) | writes (own entity only) | rule it meets |
|---|---|---|---|
| seek | — | `Partner{Seeking=1}` via `Partners.Seek` — ADDED with its value when missing | add WITH the final value (D-31) |
| pair / join | others' `Partner`, `SimTransform`, `Demeanour.Mode` (declared) | `Partner.Other` | no write to another; a mutual rule both sides evaluate alike |
| approach | the anchor's `SimTransform` | own `LocomotionMoveTo` | — |
| floor / talk | ring members' `Utterance.Until`, `Partner` (declared) | own `Utterance` (`Say`), own gesture (`Gestures.Set`), `Partner.Other` | no follow-up needed: nothing is addressed to another entity's components |
| leave | ring members' `Partner` | own `Partner` cleared (component kept), `Waving` | no structural change mid-phase |
| quarrel | the opponent's `SimTransform` (as today) | own `CivilianState.Anger`, gesture, `Utterance Insult`, `Partner` | the mood half of `Demeanour` stays the serial `CrowdSystem`'s |
| seeds | — | — | `SimRng.FromSim(self.Index, …)` / the ring's lowest index; no `static` mutable state, no wall clock, no lock |

⭐ Hot path (R-2084): the ring scan is a `for` over the query of `Partner` holders (only people who ever sought), no LINQ, no allocation; the scan runs only
in the `Talk` state, once per tick. Proved by `GC.GetAllocatedBytesForCurrentThread()` == 0 over a steady talk tick (a rail in step ④).

### 10.7 Scenarios *(R-4277; `living-town`, small data; realism rows R-3130)*

**`lc-street-talk`** (`scenarios/tests/`, runFor 240) — *What:* on a pavement two pairs (`Talker A1/A2`, `Talker B1/B2`) and a trio (`Talker C1/C2/C3`)
stand chatting (CivilianHsm, `talkShare: 1`, homes 1.5 m apart); four passers-by walk past (`talkShare` 0); one ARGUMENT (`inject/street-fight`,
`quarrel: 60`, `blows: false`, `stubborn: false` → `Arguer A/B`) heats up from talk to yelling and pointing, then they part. *Judge:* they face each other, one
talks at a time, nobody talks to empty air, the argument never comes to blows, nobody without a situation yells.

| # | row | checks.json |
|---|---|---|
| 1 | a pair talks | `{"on":"gesture","who":"Talker A1","is":"Talking"}` |
| 2 | the other answers | `{"on":"gesture","who":"Talker A2","is":"Talking","after":"a pair talks"}` |
| 3 | turns come back | `{"on":"gesture","who":"Talker A1","is":"Talking","after":"the other answers"}` |
| 4 | each of the trio speaks | `{"on":"gesture","who":"Talker C*","is":"Talking","quantifier":"all"}` |
| 5 | **REALISM** one talks at a time (pair) | `{"never":{"on":"gesture","who":"Talker A*","is":"Talking","quantifier":"atLeast:2"}}` — same for `Talker B*`, `Talker C*` |
| 6 | **REALISM** he faces the one he talks to | `{"never":{"on":"bearing","who":"Talker A1","of":"Talker A2","min":60,"max":180},"while":{"on":"gesture","who":"Talker A1","is":"Talking"}}` (and A2→A1) |
| 7 | **REALISM** nobody talks to empty air | `{"never":{"on":"gesture","who":"Talker A1","is":"Talking"},"while":{"on":"far","who":"Talker A1","from":"Talker A2","m":3}}` (per pair) |
| 8 | **REALISM** a talking distance, no body overlap | `{"on":"close","who":"Talker A1","from":"Talker A2","m":2.5}` · `{"never":{"on":"close","who":"Talker A1","from":"Talker A2","m":0.6}}` |
| 9 | **REALISM** no argument without a situation | `{"never":{"on":"gesture","who":"Talker*","is":"Yelling"}}` · same for `Pointing`, and for `*Passer-by` |
| 10 | the gate: a passer-by with no `talkShare` never talks | `{"never":{"on":"gesture","who":"*Passer-by","is":"Talking"}}` |
| 11 | the argument heats up | `{"on":"gesture","who":"Arguer A","is":"Yelling"}` |
| 12 | … and he points at him | `{"on":"gesture","who":"Arguer A","is":"Pointing","after":"the argument heats up"}` |
| 13 | his anger shows | `{"on":"field","who":"Arguer A","path":"Demeanour.Anger","op":">=","value":3,"after":"the argument heats up"}` |
| 14 | **REALISM** an argument is not a fight | `{"never":{"on":"field","who":"Arguer *","path":"Health.Current","op":"<","value":100}}` |
| 15 | they part | `{"on":"far","who":"Arguer B","from":"Arguer A","m":12,"after":"… and he points at him"}` |
| 16 | a goodbye | `{"on":"gesture","who":"Talker A1","is":"Waving","after":"turns come back"}` |

**`lc-street-argument`** (runFor 300) — *What:* `inject/street-fight` with `quarrel: 30`, `blows: true`, `stubborn: false`; six passers-by; no HQ (a situation
stands alone, R-4467). The argument grows into the street fight; people gather once fists are up; it blows over.

| # | row | checks.json |
|---|---|---|
| 1 | the quarrel first | `{"on":"gesture","who":"Arguer A","is":"Yelling"}` |
| 2 | **REALISM** no blow before the words | `{"never":{"on":"field","who":"Arguer *","path":"Health.Current","op":"<","value":100},"before":"the quarrel first"}` |
| 3 | it grows: fists | `{"on":"gesture","who":"Arguer A","is":"FistRaised","after":"the quarrel first"}` |
| 4 | blows | `{"on":"field","who":"Arguer B","path":"Health.Current","op":"<","value":100,"after":"it grows: fists"}` |
| 5 | people look on | `{"on":"field","who":"*Passer-by","path":"CivilianState.Mode","op":"==","value":"Gather","after":"it grows: fists"}` |
| 6 | (rule TA-10) a mere argument draws no crowd | `{"never":{"on":"field","who":"*Passer-by","path":"CivilianState.Mode","op":"==","value":"Gather"},"before":"it grows: fists"}` |
| 7 | it blows over | `{"on":"far","who":"Arguer B","from":"Arguer A","m":12,"atEnd":true}` |

⚠ Rows 6 / 13 depend on the IG-independent HROT fields only. ⚠ If step ⓪ finds the arrival heading is not kept, row 6 of `lc-street-talk` is dropped (TA-7's
fallback), never loosened to pass.

### 10.8 What is asked of others *(through the coordinator — R-4469)*

| to | ask |
|---|---|
| **gateway** (SimNetGateway repo, `DpsTypes.idl`) | ① name `GestureKind` **15 Talking · 16 Pointing · 17 Yelling** (an older build drops the whole `PersonState` on an undeclared value — the gateway's R-191: rebuild all parties); ② **`PersonState.PartnerId`** from HROT's `Partner.Other` (entity → DPS id; 0 = none or not a person); ③ confirm DPS `Utterance` carries `TargetId` (the suggested shape in `NOTE_UnrealIg_To_Hrot_Squad_Voice.md` §3) |
| **unreal-ig** | ① `Talking` → the `Talk.N` clips; partner set + no gesture → LISTENING (idle facing him, `Agreeing` now and then); `Yelling` → `Gesture.Yell` / `YellAngry` by anger; `Pointing` → `Gesture.Point` aimed at the partner; ② turn the head / upper body to `PartnerId` (HROT turns the body only by the approach, TA-7); ③ stop guessing talk / argue from the mood when `PartnerId` is set (keep the mood fallback when it is not); `Waving` is the goodbye; ④ later, CE-13406: the same with a SITTING posture |
| **terrain — CE-13408** (personal space by mode) | partners whose `Partner.Other` name each other stand at a conversation distance **1.0–1.3 m** (arguers 1.0–1.2 m) without the walk's avoidance pushing them apart; until then this row uses 1.7 m (TA-8). ⛔ Not decided here |
| **coordinator** | CE-2249's *"talk in Routine"* half is delivered by this row (its `Talk` utterance) — update that row's text; `DECISIONS_Ui` row: talk on by default? |

### 10.9 Rails and the gate *(each red-proved by a compiling mutation; each with its no-situation case)*

| suite (the feature's own — T-1) | rails |
|---|---|
| `CivilianHsmTests` (+ a `Town` fixture of 2–4 men) | two seekers pair, a lone seeker does not · `talkShare` 0 never enters Talk (the gate) · mutual-nearest picks the same pair from both sides · a trio forms, a fourth is shed · one floor at a time over 120 s (two never Talking) · the floor alternates in a pair · `Talk` carries every edge `Routine` has (enumerated from the built HSM) · a fright ends the talk and clears `Partner` · a partner who leaves ends it for the other · zero allocation over a steady tick |
| `StreetFightTests` | `quarrel` 0 = today's phases exactly · Quarrel: Talking → Yelling → Pointing as anger rises, an `Insult` per yell, Mode not `Brawl` · blows off ⇒ they part, no `Melee.Strike` · blows on ⇒ `Argue` after the quarrel · `Partner` = opponent and cleared at the end |
| `GestureTests` · `PeopleDisplayWireTests` (NED) | 15 / 16 / 17 pinned and no earlier value moved · `EntityPartner` round trip; an unknown partner → `Entity.Null` |
| `RestlessSystem` rails (`TacticsTreesTests` `CE2368_…`) | a man in a conversation is Busy |
| gate | all of the above also under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` · `scripts/scenario-regression.sh lc-street-talk lc-street-argument` · `python3 scripts/stepped-hash.py --threads 1,4,8` on `lc-street-talk` · ⭐ **zero churn**: `s6-street-fight`, `ua-civ-routine-alarm`, `pl-witness` goldens UNCHANGED · `wire-id-check.py` · `--smoke` once before hand-back |

### 10.10 Build order — one step at a time *(each a Sonnet brief; success = its rails green + red-proved)*

| step | do | seam (file:line) | success |
|---|---|---|---|
| ⓪ | MEASURE, no code: `Unsafe.SizeOf<CivilianBlackboard>()` / `<StreetFightBlackboard>()` vs their blackboard block (256 / 1024) and that the block's tail is zero; does a standing man keep his arrival heading (a 2-leg MoveTo in a test world, read `SimTransform.Rotation` 10 s later); a free component id (`ComponentIdCatalogueTests`; freed 161 / 165 / 262–269, R-4451) and descriptor ordinal (after `dtGameplaySettings = 285`) on every pushed lane | `CivilianBehavior.cs:249`, `StreetFightBehavior.cs:59`, `AllDescriptors.cs:328` | numbers in the report; a false premise ⇒ STOP that item and tell the coordinator (R-106) |
| ① | merge `coordinator`; append `Talking = 15, Pointing = 16, Yelling = 17`; `RestlessHolds` Busy for them | `Gestures.cs:43`; `RestlessSystem.cs:100` | `GestureTests`, the Busy rail; `wire-id-check` |
| ② | `Partner` component + `Partners` door beside `Utterance`; register; declare the read; `EntityPartner` + `dtPartner` + translators copied from the Utterance pair; ownership mapping; the pack | `Speech.cs:66`; `HrotSharedComponentRegistry.cs:132`; `BrainReads.cs:120`; `SimDescriptors.cs:1559`; `EntityUtteranceTranslators.cs`; `NedOwnershipGroupBinding.cs:176`; `SharedTranslatorPack.cs:236`; `RoleGroupOwnershipStrategyTests.cs:45` | round-trip rail; unknown partner → Null |
| ③ | `TalkState` appended LAST to `CivilianBlackboard`; `talkShare` on `CivilianParamsJsonDto` + `Resolve`; the `Talk` state declared LAST with Routine's edges; guard `TalkDue` (read-only), `TalkOver` | `CivilianBehavior.cs:261`, `:278`, `:320-411`; `CivilianParamsJsonDto.cs` | the gate rail, the every-edge rail; ⭐ the three zero-churn goldens unchanged |
| ④ | `Conversation` (pure static, unit-tested): pick, ring, join / shed, ring point + two-leg approach, floor, leave; the `Talk` activity calling it | new `Hrot.AI.Behaviors/Brains/Conversation.cs` | the `CivilianHsmTests` rails of §10.9, zero allocation |
| ⑤ | `StreetFight` Quarrel: fields at the end of `StreetFightState`; `quarrel` / `blows` on the DTO + `Resolve`; `Meet` stops at 1.7 m when quarrelling; `Brawl` only from `Argue`; `End` clears `Partner` only if it names the opponent | `StreetFightBehavior.cs:50`, `:62`, `:104`, `:119`, `:185`; `StreetFightParamsJsonDto.cs:18` | `StreetFightTests` rails; `s6-street-fight` golden unchanged |
| ⑥ | macro params `quarrel` (0), `blows` (true) + bindings; the two scenarios with §10.7's rows; goldens; stepped hash | `macros/inject/street-fight/scenario.json` | both scenarios pass; 1 / 4 / 8 threads agree |
| ⑦ | fold the as-built into §10; `CAPABILITIES.md`; the NOTE to the coordinator with §10.8; `--smoke` | this file | the gate table, SMOKE row |

### 10.12 As built *(`2026-12-31`)* — what differs from §10.3–§10.10

| designed | ⭐ built, and why |
|---|---|
| ⛔ TA-7: *no facing request for a standing man*; he ends facing by a two-leg walk / a turn-step | ⭐ **there is one**: `LookRequest.AtEntity` — a standing person turns head AND body to his look (`CarKinematicsSystem`, the looking-person gait). 📐 The turn-step turned nobody: a move under 1.5 m never turns the body (`HumanGait.ShortStepMetres`, CE-2528). The comer walks to his place; then each looks at whom he attends to. `TalkPhase`: Start · Seek · Over · Out · Chat · Goodbye |
| the floor alone decides who speaks | he also speaks only once the man he addresses is in front of him (within 45°), when he can turn at all |
| TA-12: Busy by gesture or partner | both: `RestlessHolds` — 📐 without the partner half a listener stepped away and the talk drifted apart |
| pairing: mutual nearest seeker | also: a man who already attends to me is taken (`Conversation.ChosenBy`) — so a serial run, where reads are live, pairs like a parallel one |
| `StreetFight` unchanged apart from the new phase | a man talking, yelling or pointing counts as still at it (`InTheFight`), else the first fists up saw the other "out" and parted |
| §10.7 scenario names `Arguer A/B` | the macro's own `Fighter A/B` |
| §10.7 row 4 *each of the trio speaks* (`quantifier: all`) | three rows, one per man — `all` asks for them at the same moment, which the one-at-a-time rule forbids |
| argument row 6 *no crowd before the fists* | *no crowd while he yells* — the crowd gathers in the very sample the fists go up |
| argument row 7 *it blows over* at the end | after the blows — a man who has left the fight goes home indoors and is gone by the end |
| two scenario names with `*` suffixes | the grammar matches `*text` as "name contains" |

Classes: `Conversation` (static, `Brains/Conversation.cs`), `Partner` / `Partners` (`Civilians/Speech.cs`), `dtPartner` 286, component 161.
Proof: `CivilianHsmTests.CE13405_*`, `StreetFightTests.CE13405_*`, `PeopleDisplayWireTests.CE13405_*`, `Map3DTests.CE13405_*`, `TacticsTreesTests`
(`CE18132` rows, `CE13405_AListener_*`); scenarios `lc-street-talk`, `lc-street-argument`; 1 / 4 / 8 threads state equal on `lc-street-talk`.
Known limits: facing is proved by the scenario's rows only (the unit world has no look channel); a man in `CivilianReact` never talks.

### 10.11 CE-13406 — park benches, how they reuse this *(a sketch, not designed)*

A bench is a PL-1 activity spot (`SpotKind.Bench`, R-4455) with N seat places facing one way. A walker strolling a park path takes a free seat (a SITTING
posture on the wire — CE-13406 decides its form), stays a while, and stands and runs on a fright. Two seated on one bench within 1.5 m use **this same
`Talk` state and `Conversation`**: pairing (mutual nearest seeker, now among the seated), the floor rule, `Partner`, the gestures and the goodbye are
unchanged; only the APPROACH step is replaced by "already seated" (no walk, no turn-step — the bench gives the facing, the IG turns the head to `PartnerId`).
⇒ step ④ writes the approach as one replaceable step, so CE-13406 adds a seat strategy, never a second conversation.

⭐ **Designed in §11** (`2027-01-01`) — the sketch above holds, with one correction: as built (§10.12) the floor rule also turns the speaker's BODY to the one he
addresses (`Conversation.Speak` → `LookRequest`), which a seated man must not do — §11 PB-6 adds the seated variant.

## 11. CE-13406 — PARK BENCHES *(ui, `2027-01-01`; [handoff](../../blueprints/batches/HANDOFF_Coordinator_To_Ui_Talk_Argue_And_Park_Benches.md) frozen at `cd8632a5fa`; [steer R-4473](../../blueprints/batches/STEER_Coordinator_To_Ui_Incident_And_Stability_First.md); [tracker CE-13406](../../blueprints/Blueprint_Issues_Tracker.md); build-state: **BUILT** except step ⑧, blocked on terrain T-1 — as-built §11.11)*

> 🔒 User, `2026-12-31` (via the handoff): *"sitting. So for city parks with benches, we can simulate the people walking in park and sitting on benches. And also
> talking when sitting. So please make sure HROT supports those."*

**Done when:** `lc-park-benches-mini` (feature test, minimal terrain) and `lc-park-benches` (on `demo-city-green`) pass — walkers stroll, take a FREE seat,
sit a while, two on one bench talk seated, they get up and walk on; a fright ⇒ everyone seated stands and runs. Realism rows: one person per seat place,
nobody stays sitting in a fright, a seated body does not spin. Civilians only; `benchShare` and `talkShare` default **0** ⇒ no existing scenario changes (R-4473).

### 11.1 INVENTORY *(`2027-01-01`, at `08b442ef98`; graph AND grep; ⚠ `check_index_coverage` is not available through the CLI — absences are "not found", not proven)*

Graph queries (`scripts/cbm.sh search_graph`): `^(TerrainPoi|PedPoi|PedPoiKind|ActivitySpot|SpotKind|SpotSource|PoiFeature|PoiRules)$` → **2** (`PedPoi`,
`PedPoiKind` — ⚠ the record `TerrainPoi` is NOT in the graph; grep found it) · `.*(BodyStance|Posture|StanceKind|Seated|Sitting|SitDown).*` → 55 (design
sections; no seated posture in code) · `.*(SeatClaim|SeatPlace|Bench).*` → 80 (all benchmarks — **no bench code**) · `.*(Eqs|EQS).*(Runway|Pad|Spot|Poi|Station|Hole|Query)s?$`
`label: Class` → 1 (`EqsRunway`) · `.*Claims?$` `label: Class` → 2 (`RunwayClaims`, `StationClaims`) · `.*Seats?$` `label: Class` → 4 (vehicle / cabin / training
seats) · `^(Conversation|Partners|Partner|Gestures|RestlessHolds|LookRequest|BlockFigure)$` → 8 (⚠ `Conversation`, `Partners`, `LookRequest` missing from the
graph — grep found them). `scripts/find.sh TerrainPoi` (graph 2 files, grep 3). Grep: `\.Pois\b`, `StanceId` (87 non-test files, 79 `StanceId.Prone` sites),
`Seated|Sitting`, `CoverClaim` readers, `PersonState` in `tools/unreal`; the terrain data read with a script (`kind` counts per `world.geojson`).

| need | ⭐ what exists (measured) |
|---|---|
| benches in the terrain | ⭐ **`TerrainWorld.Pois`** (`TerrainWorld.cs:513`) of **`TerrainPoi(Kind, At, Tag, Name, Entrance)`** (`TerrainPoi.cs:8`), parsed from `poi` features (`TerrainWorldParser.cs:438-446`), carried by the overlay merge and the obstacle bake; the OSM import maps `amenity=bench` → `DwellSpot` (Terrain_From_OSM §16). ⛔ **no facing, no seat count**; ⛔ **nothing reads `Pois`** (only merge / bake copy them) |
| SumoSharp's spot vocabulary | `PedPoiKind` BuildingEntrance · Venue · DwellSpot · TransitStop · ParkingAccess · ParkingLot · Park, and ⭐ **`PedPoi.Facing` (Vec2?) and `Capacity` (int?)** (`PedPoi.cs:14-41`) — the names PL-1's one vocabulary takes |
| ⛔ **demo-city-green's benches** | ⛔ **none**: its world is 169 buildings · 76 surfaces · 1369 trees · **0 `poi`**. It is NOT an OSM import — `scripts/demo-city-green.py` builds parks, lawns, a pond, trees; its **park paths are SUMO-only pedestrian edges** (`demo-city-green.py:10`), not in the HROT walk graph (`roads.json` leaves footways out — its `terrain.json` CE-13397 comment). `living-town` has one `poi` (a café) |
| a terrain fact reaching the brain | ⭐ an EQS query solved on the SimHost — **R-3151 / R-2037**; precedent for a terrain TABLE read by a generator and answered as PAIRS of results: `RunwayEndsGenerator` / `EqsRunway.TryReadPair` (`Runways.cs:16-63`, R-4431); a civilian's EQS: `PostureNodes.Keep(…, FindEnterableShelter.BlueprintId …)` + `EqsCognitiveBuffer` (`CivilianBehavior.cs:964-978`) |
| "first claim wins" between brains, deterministic | ⭐ **`CoverClaim`** (`CoverClaim.cs:20`: `Hide`, `Peek`, `Until`, `Since`, `Use`) with F-9's total order (older `Since`, then lower index — `PeekAndFireNodes.cs:1514`, `RunwayClaims.cs:16`); `ClaimUse` Cover 0 · Parked 1 · TakeOff 2 · Landing 3; brain-local, `NoScenario`, declared cross read (`BrainReads.cs:35`). Readers: PeekAndFire (force filter, **no `Use` filter**, `:1521-1527`), ReturnToBase / AirfieldUse / RunwayClaims (filter by `Use`) |
| a sitting posture on the wire | ⛔ **none outside a vehicle**: DPS `PersonState` carries `Stance` Standing · Crouched · Prone and `Gesture` (`HrotDpsPeople.h:16, 45-48`); `bInSeat` comes only from `SeatVehicleId` (`HrotDpsWorld.cpp:1714`). HROT `StanceId` has 3 values (`StanceId.cs:17`), read in 87 files |
| the conversation | ⭐ `Conversation` (CE-13405, `Conversation.cs`): `MutualSeeker` / `ChosenBy` / `PairToJoin` over `Partner.Seeking` within 6 m, `Ring`, `Speak` (Talking gesture, turns to the addressee by `LookRequest` first) — §10.12 |
| facing without walking | `LookRequest.AtPoint` / `AtEntity` / `Release` (`LookRequest.cs:22-62`) — turns a standing man's head AND body (§10.12) |
| idle life over a sitter | `RestlessHolds` Busy for Treating · PhoneCall · HandsUp · Talking · Pointing · Yelling, or a `Partner` (`RestlessSystem.cs:100-102`) |
| the 3-D map | `ShapeKits.Seated(legsOut, soldier)` (`ShapeKit.cs:2032`, a vehicle rider today); `Gestured` draws a gesture only for a FREE carriage (`EntityBodyLayer3D.cs:1064-1076`) |
| the gate / golden cost | `talkShare` 0 gates CE-13405; step ⓪ of §10.5 measured that fields appended at the END of `CivilianBlackboard` and a state declared LAST move no golden |

### 11.2 The proven solution, and what we take *(CLAUDE.md "start from the proven solution")*

| piece | what it is (open-world "scenario points" / smart objects) | ⭐ we… | why here |
|---|---|---|---|
| **a seat SLOT per place, reserved** | a bench is N slots; a ped reserves one before walking; a reserved slot is skipped by others | ✅ adopt — a seat claim per place, the F-9 total order breaks a same-tick tie | two walkers for one seat is the classic race; a reservation read a tick late plus a total order is deterministic at any thread count |
| **an entry point in front, aligned by the slot's facing** | the ped walks to the slot's entry, then plays the sit clip aligned to the slot | ✅ adopt — a FRONT point 0.7 m ahead, a short step onto the place, the body turned to the facing | the clip alignment is the IG's; HROT owns where he is and which way he faces |
| **interrupt ⇒ quick exit** | panic aborts the activity at once, exit clip blended into the run | ✅ adopt — a fright leaves the Bench state by the edges Routine has; the stand-up clip is the IG's | R-4473: the fear machine is untouched |
| smart-object layer on the navmesh | slots live in the nav data | ⛔ reject | HROT has no smart-object layer; an EQS answer is the equivalent, and R-3151 says so |
| per-slot animation / IK in the sim | — | ⛔ reject | nothing in training reads it; HROT is the trigger (DESIGN_IG_Squad_Radio) |

### 11.3 The picture

```mermaid
classDiagram
  class TerrainPoi { <<existing record>> Kind · At · Tag · Name · Entrance · Facing NEW · Capacity NEW }
  class PedPoi { <<existing SumoSharp>> Kind · Pos · Facing · Capacity }
  class SpotKind { <<NEW enum, Fdp.Toolkit.Terrain>> PedPoiKind names · Bench APPENDED }
  class ActivitySpots { <<NEW static>> KindOf(poi) : SpotKind }
  class BenchSeats { <<NEW static, ONE rule>> Count · Place(poi, i) · Front(poi, i) }
  class BenchSeatsGenerator { <<NEW IEqsGenerator>> seat + front PAIRS, nearest first }
  class FindBenchSeats { <<NEW EqsTemplate>> reachable, nearest }
  class EqsBench { <<NEW static>> Seat · Front flags · TryReadSeat }
  class EqsRunway { <<existing>> the pair pattern }
  class CivilianHsm { <<existing>> Routine · ... · Talk · Bench NEW, declared LAST }
  class BenchState { <<NEW blackboard slice, after Talk>> Share · TalkShare · Phase · Sensor · Seat · Front · SitUntil · LastEnded · talk fields }
  class SeatClaims { <<NEW static, shaped as RunwayClaims>> Taken · LostTie · Claim · Refresh · Release }
  class CoverClaim { <<existing component>> + ClaimUse.Seat = 4 APPENDED }
  class Conversation { <<existing>> seated filter NEW · Speak seated NEW · Chat extracted }
  class Gestures { <<existing door>> + Sitting 18 · SittingTalking 19 APPENDED }
  class RestlessHolds { <<existing>> Busy += Sitting, SittingTalking }
  class EntityBodyLayer3D { <<existing, ui>> bench box · seated civilian }
  TerrainPoi ..> PedPoi : same field names
  ActivitySpots ..> TerrainPoi
  ActivitySpots ..> SpotKind
  BenchSeats ..> TerrainPoi
  BenchSeatsGenerator ..> ActivitySpots
  BenchSeatsGenerator ..> BenchSeats
  FindBenchSeats --> BenchSeatsGenerator
  EqsBench ..> EqsRunway : same shape
  CivilianHsm --> BenchState
  CivilianHsm ..> FindBenchSeats : asks
  CivilianHsm ..> EqsBench : reads the answer
  CivilianHsm ..> SeatClaims
  SeatClaims --> CoverClaim : own entity only
  CivilianHsm ..> Conversation : seated talk
  CivilianHsm --> Gestures
  EntityBodyLayer3D ..> BenchSeats
  EntityBodyLayer3D ..> Gestures
```
*What the picture shows that prose hid: NO new component and NO new wire topic — the bench is terrain data (two optional fields named as SumoSharp names them),
the seat place comes from ONE rule every reader shares (the EQS, the 3-D map, the IG), the reservation is the existing claim with one appended `Use`, and the
posture is two appended gestures.*

```mermaid
sequenceDiagram
  participant A as walker A (index 7)
  participant B as walker B (index 9)
  participant V as tick-start view
  participant M as SimHost EQS
  A->>M: FindBenchSeats around me
  B->>M: FindBenchSeats around me
  M-->>A: seat pairs, nearest first
  M-->>B: seat pairs, nearest first
  Note over A,B: tick t: both see seat S free in the view
  A->>A: CoverClaim Seat on S, Since t
  B->>B: CoverClaim Seat on S, Since t
  Note over A,B: tick t+1: both read each other's claim
  A->>V: LostTie on S? B is as old, index 9 > 7: no
  B->>V: LostTie on S? A is as old, index 7 < 9: yes
  B->>B: release, next free seat S2 (skips S: a live claim)
  A->>A: walks to S's front point, steps on, faces the bench's facing
  A->>V: still holds S? yes
  A->>A: gesture Sitting, sits 60 to 240 s, refreshes the lease
```
*What the picture shows: nobody writes anybody else, and the winner is decided by a TOTAL order on what both read — so two people can never sit on one seat
place, at any thread count: the loser finds out one tick later, seconds before he could arrive, and a man sits only while he still holds the claim.*

```mermaid
stateDiagram-v2
  [*] --> Ask
  Ask --> Walk : a free seat in the answer, claimed
  Ask --> Over : no answer in 5 s, or no free seat
  Walk --> Walk : lost the tie, claims the next free seat
  Walk --> Settle : at the front point, stepped onto the seat place
  Walk --> Over : no seat left, or the way fails
  Settle --> Sit : facing the bench's facing, gesture Sitting
  Sit --> Rise : his time is up
  Rise --> Over : goodbye said if in a talk, gesture None, claim released
  Over --> [*]
  note right of Sit
    seated talk: the same Conversation,
    seated seekers within 1.5 m only,
    SittingTalking on his turn, no body turn
  end note
```
*What the picture shows: the bench is ONE state with its own phases; a fright is not drawn here because it is not a phase — every edge `Routine` has leaves
`Bench` from any phase, and `Deactivate_Bench` stands him up (gesture cleared, claim and partner released).*

```mermaid
graph TD
  subgraph ALL["every node, at terrain load"]
    TL[TerrainWorldParser: poi with facing, capacity] --> TP[TerrainWorld.Pois]
  end
  subgraph SH["SimHost, every frame"]
    EQ[EQS solve: BenchSeatsGenerator reads TerrainWorld.Pois via ActivitySpots and BenchSeats]
  end
  subgraph CGF["CGF node, every frame"]
    FS[CivilianFearSystem, serial] --> CR[CrowdSystem, serial]
    CR --> BP[BrainPhase, PARALLEL per entity]
    BP --> BS[CivilianHsm Bench state]
    BP --> RS[RestlessSystem, serial: Busy while seated]
  end
  TP --> EQ
  BS -->|EqsSensor request| EQ
  EQ -->|EqsCognitiveBuffer answer| BS
  BS -->|own CoverClaim Seat, own gesture, own Partner, own Utterance| EG[egress: dtDemeanour gesture, dtPartner, dtUtterance]
  EG --> GW[SimNetGateway: PersonState Gesture 18 and 19]
  GW --> UE[Unreal IG: bench mesh, sit clips, head to PartnerId]
  TP -.->|Map3D reads the same rule| M3[EntityBodyLayer3D: bench box, seated figure]
  SW[SUMO walkers] -.->|never sit: not HROT civilians| BS
  CRA[CivilianReact: a civilian under an order] -.->|never enters Bench| BS
  style SW fill:#fdd,stroke:#c00,stroke-dasharray: 5 5
  style CRA fill:#fdd,stroke:#c00,stroke-dasharray: 5 5
```
*What the picture shows: the brain never reads the terrain — it ASKS the SimHost (R-3151) and decides over the answer; the seat claim never leaves the CGF node
(it needs no wire: every civilian brain is there — step ⓪ measures it); the only wire change is two gesture values. Dead edges, red: SUMO's walkers (they
dwell only inside SumoSharp) and `CivilianReact` never sit — named, not silently skipped.*

### 11.4 Decisions *(leans; each rests on the claim table §11.5)*

| # | decision | ⭐ lean | rejected — one line each |
|---|---|---|---|
| **PB-1** | where the sitting lives | a **`Bench` state of `CivilianHsm`**, declared LAST (after `Talk`), entered from `Routine` by a read-only guard `BenchDue` (`benchShare` > 0, standing, rested `BenchCooldownSeconds` 120 s, his per-man draw per 30 s slot), with **every edge `Talk` has** (fear, Watch, Gather, Fetch, Protest, Casualty, Calling, Surrender, Dispersing); `BenchState` appended LAST to `CivilianBlackboard` | inside `Talk` — a talk walks and faces, a sit does neither · inside the `Routine` activity — new params shift the blackboard (goldens) · a new behaviour — a second civilian machine (PL-4) |
| **PB-2** | how benches reach the brain | an **EQS template `FindBenchSeats`**: `BenchSeatsGenerator` emits each seat as a PAIR (seat place, front point) nearest first, `NavmeshReachableTest`, `DistanceScoreTest`; read by `EqsBench.TryReadSeat` — the runway pattern (`EqsRunway`) | the brain reads `TerrainWorld.Pois` — R-2037 / R-3151 · a bench ENTITY with carrier seats — static terrain made replicated entities, and the embark machinery stops a walker · a component the muscle precomputes — R-3151 |
| **PB-3** | bench data | `TerrainPoi` gains optional **`Facing` (Vector2?) and `Capacity` (int?)** — SumoSharp `PedPoi`'s own names (PL-1 one vocabulary), read from the `poi` feature's `facing` [x, y] and `capacity`; **`SpotKind`** = `PedPoiKind`'s names in its order + `Bench` appended, refined by `ActivitySpots.KindOf` (DwellSpot + `amenity=bench` ⇒ Bench); ⛔ no facing ⇒ not a bench spot (never guessed at load); capacity default 3; **seat places by ONE rule `BenchSeats`**: 0.6 m apart along the bench, centred on `At`, the front point 0.7 m ahead | the facing packed into `Tag` — a second parser of a string · guessing the facing at load on every node — derived once, at import (terrain ask) |
| **PB-4** | ⭐ **the seat claim** | **`CoverClaim` with `ClaimUse.Seat = 4` APPENDED**: `Hide` = seat place, `Peek` = front, `Since` = first claim, `Until` = a 10 s lease renewed when < 5 s is left (a write every 5 s, not every tick). A pick SKIPS any live Seat claim within 0.3 m; **`LostTie`**: another live Seat claim on my seat that is older, or as old with a lower index ⇒ release and re-pick; he **sits only while he holds it** (checked again at Settle) | a new `SeatClaim` component — a second "first claim wins" for one concept (ruling 9) · the EQS filtering taken seats — the muscle cannot see brain-local claims, and the decision is the brain's · a serial matchmaker / a lock — the parallel table forbids both |
| **PB-5** | ⭐ **sitting on the wire** | **`GestureKind.Sitting = 18`, `SittingTalking = 19` APPENDED** (merge `coordinator` right before; `wire-id-check`); held the whole time he sits; `SittingTalking` on his turn in a seated talk | ⭐ `StanceId.Seated` — the right concept but 87 files, the muscle's stance transitions, the hit tables and the IG's stance enum: a wide blast radius under R-4473 (asked: [DECISIONS_Ui](../../blueprints/batches/DECISIONS_Ui.md)) · a new `Seated` component + topic — more wire than a gesture for the same fact · a seat flag in `Partner` — not what `Partner` means |
| **PB-6** | seated talk | **the same `Conversation`**: a seated seeker pairs only with a seated seeker within **1.5 m**, a standing one only with standing ones (`NearestSeeker` / `PairToJoin` filter on the other's gesture — `Demeanour` is a declared stable read); `Speak(…, seated: true)` says `SittingTalking` / drops back to `Sitting` and **never turns the body** (no `LookRequest` while seated — the IG turns the head to `PartnerId`); the Chat tick is extracted as `Conversation.Chat`, used by `Talk` and `Bench` | a second conversation — ruling 9 · sending a seated man into `Talk` — `Talk` walks and faces |
| **PB-7** | facing | he walks to the FRONT point, steps onto the seat place (a move under 1.5 m never turns the body, CE-2528), then **`LookRequest.AtPoint(front + 5 m)`** until within 15° (or 3 s), then `Release` — a standing man keeps his heading (§10.5 step ⓪) | a heading request on the locomotion channel — `MoveToParams` is full, every mover (R-4473) |
| **PB-8** | a fright | `Bench` carries every way out `Routine` has; **`Deactivate_Bench`** clears `Sitting` / `SittingTalking` / `Waving`, releases the claim, the partner and the look, drops the EQS sensor ⇒ the next state runs him upright; the stand-up clip is the IG's (ask) | a stand-up delay in HROT — a frightened man gets up at once; the fear machine stays as it is (R-4473) |
| **PB-9** | strolling | his `Home` in the park (authored centre, `WanderRadius` over the park) and Routine's wander; benches on the path side make bench-to-bench walks follow the paths; **walker paths in the HROT walk graph are a terrain ask** (§11.8) — until then a stroll may cross a lawn | the brain steering along path geometry — R-2037 · SUMO walkers dwelling at SumoSharp's spots — not HROT civilians (no fear, no posture path); PL-1 stage B |
| **PB-10** | the gate | `benchShare` **default 0**, `talkShare` default 0 unchanged ⇒ no existing scenario changes | a default share — every town scenario's civilians start sitting (the CE-13405 DECISIONS row's reasoning) |
| **PB-11** | the 3-D map (ui) | a bench box at every bench spot (`BenchSeats`), a civilian with `Sitting*` drawn by `ShapeKits.Seated` at seat height 0.45 m, facing his body's yaw | nothing drawn — a man sitting on air |
| **PB-12** | known limit, named | the hit model keeps a sitter's STANDING boxes (`PersonPose` follows `StanceId`); his perceived height too | fixing it needs PB-5's stance alternative |

### 11.5 Claim table — what the leans rest on

| the lean rests on | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the proven solution is a reserved slot per seat, an entry point, a quick panic exit | — | §11.2 (open-world scenario points); PL-1 §2 here |
| benches reach `TerrainWorld.Pois` on every node; nothing reads them | ✅ `TerrainWorldParser.cs:438-446`, `TerrainPoi.cs:8`; `.Pois` readers: merge / bake only | ✅ Terrain_From_OSM §16, §16.1 |
| `demo-city-green` has no bench and is not an OSM import | ✅ measured: 0 `poi` of 1614 features; `scripts/demo-city-green.py` | ✅ its docstring: parks, paths, trees, lawns, a pond |
| park paths are SUMO-only | ✅ `demo-city-green.py:10`; `terrain.json` CE-13397 comment | ✅ same |
| a terrain fact reaches the brain by EQS, answered as pairs | ✅ `Runways.cs:16-63`, `EnterableShelter.cs:160` | ✅ R-2037, R-3151, R-4431 |
| SumoSharp's spot has `Facing` and `Capacity` | ✅ `PedPoi.cs:31-41` | ✅ PL-1 "one vocabulary" |
| "first claim wins" has a total order that is deterministic at any thread count | ✅ `CoverClaim.cs:28-31` (F-9), `PeekAndFireNodes.cs:1514-1531`, `RunwayClaims.cs:33-41` | ✅ Peek_And_Fire §10.7; Airfields AF-13 extended `Use` the same way |
| `CoverClaim` is a declared cross read | ✅ `BrainReads.cs:35` | ✅ CLAUDE.md parallel table row 2 |
| a Seat claim bothers no cover picker | ✅ PeekAndFire counts only its OWN force's claims (`:1521-1527`); civilians are Neutral; ReturnToBase / Airfield / Runway readers filter `Use` | ⛔ searched Peek_And_Fire §10.7: no rule for other uses — ⚠ a Neutral-force unit fighting from cover within 3 m of a seat would skip that point (named, harmless) |
| every civilian brain runs on the CGF node (a claim is brain-local) | ⛔ **assumed — step ⓪ measures it** (`CgfLogicPack.cs:250-257` registers the civilian systems; where `CivilianHsm` brains live in the cluster); if false ⇒ STOP, the claim must travel (coordinator) | ⛔ searched Civilians §5d–§5f: not found |
| no seated posture on the wire today; a stance value is wide | ✅ `HrotDpsPeople.h:16, 45-55`, `HrotDpsWorld.cpp:1714`; `StanceId` in 87 files | ✅ DRAFT_Unreal_IG U-17j (vehicle / animal seats only); STEER R-4473 |
| the conversation pairs any seeker within 6 m and turns the body | ✅ `Conversation.cs:32-62`, `:159-197` | ✅ §10.4 TA-2, §10.12 |
| the 3-D map has a seated figure | ✅ `ShapeKit.cs:2032`; `EntityBodyLayer3D.cs:1064` | ✅ Map_3D §6m |
| a standing man keeps his heading after `AtPoint` + `Release` | ✅ arrival heading kept (§10.5 step ⓪); ⛔ **after a released look: assumed — step ⓪** (fallback: keep the look at the front point while seated, head and body) | ⛔ searched Look_Direction: not found |
| two still men 0.6 m apart are not pushed apart | ⛔ **assumed — step ⓪** (if false: an ask to terrain's CE-13408, personal space by mode) | ✅ CE-13408 owns personal space |
| appending `BenchState` and a LAST state moves no golden | ✅ the same mechanism §10.5 step ⓪ measured — re-proved by the zero-churn gate | ⛔ searched Scenario_Regression: none |

### 11.6 The parallel rule, per new step *(CLAUDE.md "BEHAVIOUR CODE RUNS IN PARALLEL")*

| step | reads (other entities — tick-start view) | writes (own entity only) | rule it meets |
|---|---|---|---|
| ask | — | own EQS sensor (`PostureNodes.Keep`, the shelter's path) | the existing sensor door |
| pick / claim | others' `CoverClaim` (declared) | own `CoverClaim {Use Seat}` — ADDED with its final value when missing | add WITH the value (D-31); no write to another |
| ⭐ tie | others' `CoverClaim` on my seat | own claim released (`Until` = now), re-pick | ⭐ total order (Since, then index) on last tick's claims: the same winner at 1 / 4 / 8 threads; the loser learns it one tick later, seconds before arrival; he sits only while holding |
| walk / settle | — | own `LocomotionMoveTo`, own `LookRequest` | — |
| sit | — | own gesture (`Gestures.Set`), claim lease every 5 s | a recorded write only on change |
| seated talk | ring members' `Partner`, `Utterance`, `Demeanour` (declared) | own `Partner`, `Utterance`, gesture | as §10.6 |
| rise / fright | — | own gesture None, own claim released, own `Partner` cleared (component kept) | no structural change mid-phase |
| seeds | — | — | `SimRng.FromSim(self.Index, 0x134060 + …)`; no `static` mutable state, no wall clock, no lock |

⚠ Serial (`-m all`, live reads) the second claimant sees the first claim the same tick and picks another seat at once; parallel he finds it a tick later — the
seated result is the same, one tick apart. `stepped-hash.py --threads 1,4,8` compares parallel runs and is unaffected. ⭐ Hot path (R-2084): the claim scan is a
`for` over the `CoverClaim` query (only claimants), the answer a `ReadOnlySpan`; zero allocation over a steady seated tick is a rail (step ④).

### 11.7 Scenarios *(R-4277; realism rows R-3130; feature test on MINIMAL data, showcase on demo-city-green)*

**`lc-park-benches-mini`** (`scenarios/tests/`, terrain **`park-yard`** — NEW, minimal: a 120 × 80 m lawn, a few trees, **Bench 1** (capacity 2) and **Bench 2**
(capacity 3) facing each other 6 m apart, `terrain.json` + `park-yard.world.geojson` only, as `solid-yard`; runFor 240). *What:* six walkers
(`Park walker A…F`, `CivilianHsm`, `BenchShare: 1`, `BenchMinSeconds: 40`, `BenchMaxSeconds: 90`, E and F also `TalkShare: 1`, `Home` the lawn's centre,
`WanderRadius: 25`) stroll; five seats for six people, so they compete; two passers-by (`benchShare` 0); at 180 s a `Rifleman` fires at a `Target`
(authored in the scenario — a Trigger, never a `do` row, CE-2618). *Judge:* they sit on free seats only, never two on one place, E and F talk seated one at a
time, nobody sits forever, everybody seated stands and runs at the shot.

| # | row | checks.json |
|---|---|---|
| a | anchor | `"anchors": {"first shot": {"on": "shot", "by": "Rifleman"}}` |
| 1 | someone sits | `{"on":"gesture","who":"*Park walker","is":"Sitting"}` |
| 2 | the benches fill | `{"on":"gesture","who":"*Park walker","is":"Sitting","quantifier":"atLeast:3","before":"first shot"}` |
| 3 | E talks seated | `{"on":"gesture","who":"Park walker E","is":"SittingTalking"}` |
| 4 | F answers | `{"on":"gesture","who":"Park walker F","is":"SittingTalking","after":"E talks seated"}` |
| 5 | **REALISM** one talks at a time, seated | `{"never":{"on":"gesture","who":"*Park walker","is":"SittingTalking","quantifier":"atLeast:2"}}` |
| 6 | **REALISM** one person per seat place — one row per place (5) | `{"never":{"on":"near","who":"*Park walker","point":[x,y],"within":0.35,"quantifier":"atLeast:2"}}` — `[x,y]` = `BenchSeats.Place(bench, i)` |
| 7 | **REALISM** a seated body does not spin | `{"never":{"on":"flicker","who":"*Park walker","what":"heading","changes":4,"over":10}}` |
| 8 | **REALISM** nobody sits forever | `{"never":{"on":"still","who":"*Park walker","m":1,"for":150},"before":"first shot"}` |
| 9 | the gate: a passer-by never sits | `{"never":{"on":"gesture","who":"*Passer-by","is":"Sitting"}}` |
| 10 | the fright reaches them | `{"on":"field","who":"*Park walker","path":"CivilianState.Mode","op":"in","value":["Alarmed","Panic","Shelter","Cower"],"quantifier":"all","after":"first shot","before":"first shot+3"}` |
| 11 | **REALISM** nobody stays sitting in a fright | `{"never":{"on":"gesture","who":"*Park walker","is":"Sitting"},"after":"first shot+2","before":"first shot+40"}` · same for `SittingTalking` |
| 12 | they run from the benches | `{"on":"grows","who":"*Park walker","from":[cx,cy],"since":"first shot","by":8,"quantifier":"atLeast:3"}` — `[cx,cy]` the benches' middle |

**`lc-park-benches`** (the handoff's Done-when; `scenarios/demos/living-city/`, `demo-city-green`, runFor 300; ⏳ needs the terrain ask T-1) — *What:* 16
walkers in `park-west` (the landscape park with the pond), `Home` its centre, `WanderRadius` over the park, `BenchShare: 0.6`, four with `TalkShare: 1`;
six passers-by; at 220 s a blast on the street east of the park (`inject/incident-bomb`, far enough to frighten, not to hurt — the build measures its
parameters). Rows: 1, 2 (`atLeast:6`), 3–5 with the talkers' names, 6 per seat place of the park's benches (generated from `BenchSeats`), 7, 8, 9, 10–12 with
`"first shot"` replaced by a `blast` anchor; a golden and a preview. ⭐ The same story as the mini, no new behaviour (the CE-13424 rule).

### 11.8 What is asked of others *(through the coordinator — R-4469)*

| to | ask |
|---|---|
| **terrain — T-1** (`scripts/demo-city-green.py`) | emit benches as `poi` features: `{"kind":"poi","poiKind":"DwellSpot","tag":"amenity=bench","facing":[fx,fy],"capacity":3}` (unit facing = the sitter's view, terrain-local); placement: along each park's perimeter walk and round its central round every 35–50 m, set back 1.0 m from the path edge and FACING the path; at the landscape park's pond a few facing the water; ≥ 2 m from a trunk, clear of a path; ~6–10 per park |
| **terrain — T-2** (OSM `PoiRules`) | carry `facing` from OSM `direction` (degrees or a cardinal, the viewing direction) and `capacity` from `seats`; a bench with no `direction`: face the nearest `highway=footway/path` within 5 m (derived once at import), else leave `facing` out (then it is no bench spot) |
| **terrain — T-3** (later, not blocking) | the park paths as walkers' ways in the HROT walk graph, so a stroll keeps to the paths (PB-9) |
| **terrain — CE-13408** | only if step ⓪ shows it: two seated neighbours 0.6 m apart are not pushed apart by personal space |
| **gateway** (SimNetGateway, `DpsTypes.idl`) | name `GestureKind` **18 Sitting · 19 SittingTalking** (an older build drops the whole `PersonState` on an undeclared value — R-191: rebuild all parties) |
| **unreal-ig** | ① a bench mesh at every `poi` with `tag: amenity=bench`, by **the one seat rule**: centred on its point, its front = `facing`, length `capacity` × 0.6 m, seat height 0.45 m (via `hrot-ig-export`); ② `Sitting` ⇒ the seated idle clip, hips over the person's position, body yaw = HROT's; `SittingTalking` ⇒ the seated talking clip; `Sitting` with `PartnerId` ⇒ seated listening, the head to the partner, the body still; ③ a sit-down transition when `Sitting` starts, a stand-up when it ends — in a fright blended straight into the run |
| **coordinator** | the DECISIONS_Ui row (sitting as gestures, not a stance); CE-13424 reuses `lc-park-benches`' story |

### 11.9 Rails and the gate *(each red-proved by a compiling mutation; each with its no-situation case)*

| suite (the feature's own — T-1) | rails |
|---|---|
| `TerrainWorldParserTests` · NEW `BenchSeatsTests` (Fdp.Toolkits.Tests) | `facing` / `capacity` read; absent ⇒ null; a poi without facing is no bench; places 0.6 m apart, centred, the front 0.7 m ahead; `SpotKind` mirrors `PedPoiKind` by name and order |
| NEW `BenchSeatsGeneratorTests` | pairs nearest first within the radius; `TryReadSeat` refuses a split pair; no terrain / no bench ⇒ empty; the template's `BlueprintId` pinned |
| NEW `SeatClaimsTests` (Hrot.SimHost.Tests, beside the runway rails) | the order is total (exactly one of Beats(x,y) / Beats(y,x)); a same-tick race ⇒ exactly one keeps the seat; an expired lease frees it; a Cover claim never counts as a seat |
| `CivilianHsmTests` (+ a park fixture of 2–6 men, a fake answer) | `benchShare` 0 never enters Bench · two walkers, one seat ⇒ one sits, the other takes another or leaves · nobody sits without holding · sits facing the facing (within 15°) · gets up at `SitUntil` · a fright from every phase ⇒ gesture cleared, claim released · `Bench` carries every edge `Talk` has (enumerated from the built HSM) · seated pair talk, one at a time, never pairs with a standing seeker, body rotation unchanged · zero allocation over a steady seated tick · ⭐ under `HROT_PARALLEL_SIM=1` with 1 / 4 / 8 threads: the same seat owners |
| `GestureTests` · `PeopleDisplayWireTests` | 18 / 19 pinned, no earlier value moved |
| `TacticsTreesTests` (RestlessSystem) | a seated man is Busy |
| `Map3DTests` (xvfb) | one key rail: a Sitting civilian is drawn seated at 0.45 m on a bench box (proportionate: visual) |
| gate | the above under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` · `scripts/scenario-regression.sh lc-park-benches-mini lc-park-benches` · `python3 scripts/stepped-hash.py --threads 1,4,8` on the mini · ⭐ **zero churn**: `lc-street-talk`, `lc-street-argument`, `ua-civ-routine-alarm`, `pl-witness` — the same golden diff as the baseline · `wire-id-check.py` · `--smoke` once before hand-back |

### 11.10 Build order — one step at a time *(each a Sonnet brief; success = its rails green + red-proved)*

| step | do | seam (file:line) | success |
|---|---|---|---|
| ⓪ | MEASURE, no code: `BenchState` fits `CivilianBlackboard`'s block; where `CivilianHsm` brains live in a cluster (one node?); two still men 0.6 m apart stay put 60 s; heading kept after `LookRequest.AtPoint` + `Release`; EQS flag bits `1 << 13`, `1 << 14` free; `GestureKind` 18 / 19 and `ClaimUse` 4 free on every pushed lane (`git show origin/<lane>:…`); the zero-churn set's baseline diff | `CivilianBehavior.cs:277`; `CgfLogicPack.cs:250`; `LookRequest.cs:22-62`; `Runways.cs:21`; `Gestures.cs:49`; `CoverClaim.cs:61` | numbers in the report; a false premise ⇒ STOP that item, tell the coordinator (R-106) |
| ① | `TerrainPoi` + `Facing`, `Capacity` (optional, defaults null); parse `facing` / `capacity`; `SpotKind`, `ActivitySpots.KindOf`, `BenchSeats` beside `TerrainPoi` | `TerrainPoi.cs:8`; `TerrainWorldParser.cs:438-446` | parser + `BenchSeatsTests` |
| ② | `BenchSeatsGenerator` + `FindBenchSeats` + `EqsBench`, shaped as `RunwayEndsGenerator` / `FindRunways` / `EqsRunway` | new `FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/BenchSeats.cs`; `Runways.cs:16-63`, `:282` | `BenchSeatsGeneratorTests` |
| ③ | merge `coordinator`; append `Sitting = 18`, `SittingTalking = 19`; `RestlessHolds` Busy; append `ClaimUse.Seat = 4`; `SeatClaims` (Taken · LostTie · Claim · Refresh · Release) | `Gestures.cs:49`; `RestlessSystem.cs:100`; `CoverClaim.cs:61`; new `Hrot.AI.Behaviors/Brains/SeatClaims.cs` (shape: `RunwayClaims.cs`) | `GestureTests`, `SeatClaimsTests`, the Busy rail; `wire-id-check` |
| ④ | `BenchState` LAST in `CivilianBlackboard`; DTO `BenchShare` / `BenchMinSeconds` / `BenchMaxSeconds` / `BenchSearchM` + `Resolve` (copies `TalkShare` into `BenchState`); `Bench` state declared LAST with `Talk`'s edges; `BenchDue`, `BenchOver`; phases Ask · Walk · Settle · Sit · Rise; `Deactivate_Bench` | `CivilianBehavior.cs:291`, `:338`, `:383-446`; `CivilianParamsJsonDto.cs:96` | the `CivilianHsmTests` CE13406 rails (no talk yet); ⭐ the zero-churn goldens |
| ⑤ | seated talk: the seated filter in `NearestSeeker` / `PairToJoin`; `Speak(…, seated)`; extract `Conversation.Chat`, used by `Talk` and `Bench` | `Conversation.cs:32-103`, `:159-197`; `CivilianBehavior.cs:678-691` | the seated talk rails; `lc-street-talk` golden unchanged |
| ⑥ | the 3-D map: bench boxes, the seated civilian | `EntityBodyLayer3D.cs:1064`; `ShapeKit.cs:2032` | one `Map3DTests` rail (xvfb) |
| ⑦ | terrain `park-yard` (new folder; preview by `scripts/thumbnails.py`) + `lc-park-benches-mini` with §11.7's rows + golden; stepped hash 1 / 4 / 8 | new `assets/terrain/park-yard/`, `scenarios/tests/lc-park-benches-mini/` | the scenario passes; 1 / 4 / 8 agree |
| ⑧ | once T-1 is in: `lc-park-benches` on `demo-city-green` + golden + preview | `scenarios/demos/living-city/lc-park-benches/` | the scenario passes |
| ⑨ | fold the as-built into §11; `CAPABILITIES.md`; the NOTE to the coordinator with §11.8; `--smoke` | this file | the gate table with its SMOKE row |

### 11.11 As built *(`2027-01-01`, ui; steps ⓪–⑦ and ⑨)*

| where the design said | what was built, and why |
|---|---|
| step ⓪ (three assumptions) | civilian brains run on one node (`CognitiveRuntimeModule` in the CGF pack) — ⚠ **with two CGF nodes a seat claim would not cross the wire** (the crowds' accepted limit, Civilians §5d ②) · a standing man keeps his heading after a released look · ⛔ **FALSE: two still civilians 0.6 m apart were pushed to 2.75 m** ⇒ next row |
| *(new)* | ⚠ **cross-lane, terrain's CE-13408:** a pedestrian with a `Sitting*` gesture skips his own avoidance (`CarKinematicsSystem`, beside the waiting wounded); others still walk round him |
| `FindBenchSeats` | no `DistanceScoreTest` — it would sort a seat and its front apart; the generator already emits nearest first |
| `Bench` in the HSM | declared last; its `routine → Bench` edge is declared BEFORE `routine → Talk` (a man who wants to sit sits first and talks there) |
| `BenchState` | also holds the seated talk (`Talking`, `TalkUntil`, `TalkShare`); phases `Ask · Walk · Settle · Sit · Over` |
| 3-D map | `EntityBodyLayer3D.Benches.cs`: plank and back by `BenchSeats`, built once per terrain; `BlockFigure.Seated(…, talking)` lifts one hand; `Gestured` leaves a seated figure alone |
| §11.7 rows | any walker may talk (rows "someone talks seated", one at a time); the shot is a `FireAtPoint` burst of 30 rounds from 14 m (a neutral target is not fired at, and one pistol-distance shot did not make them run); "a seated body does not spin" is one row per walker, `while` he sits (a walk round the sitters legitimately turns) |
| gate | `lc-park-benches-mini` all rows + golden; stepped hash STATE EQUAL at 1 / 4 / 8 threads |

### 11.12 As built — benches and venues in the nice city *(CE-13480, ui, `2027-01-02`; closes the asks T-1 and T-2 of §11.8)*

| built | where |
|---|---|
| 83 benches (`DwellSpot`, `amenity=bench`, `facing`, 3 places) along each park walk, round the three central rounds and by the pond; added after the greenery, so no tree moved | `scripts/demo-city-green.py` `benches()` |
| 12 `Venue` points (cafés, shops) on the street side of houses, at least 100 m apart | `scripts/demo-city-green.py` `venues()` |
| OSM: a bench's `direction` (degrees or cardinal) is `facing`, else the footway within 5 m, else none (then nobody sits on it); `capacity` from `capacity`, else `seats` | `PoiRules`, `PoiFeature`, `GeoJsonWriter`, `InputSetReader`, `TerrainFolderWriter` |
| ⚠ cross-lane (terrain): a civilian taking the last step onto an exact place (a move with arrival radius ≤ 0.2 m, within 1.2 m of it) steers for it alone. 📐 beside a seated neighbour the avoidance walked him round and he sat up to 1 m off the bench, then slid on to it seated | `CarKinematicsSystem` |
| the walk to the front point ends within 0.25 m (was 0.4); the step on waits until he is within 0.2 m (at most 8 s), the move is stopped, and he gives the seat up if still more than 0.35 m off | `CivilianBehavior.Bench` |
| showcase `lc-park-benches` (eight walkers round the landscape park's middle, two passers-by) + golden | `scenarios/demos/living-city/lc-park-benches/` |

⚠ Open: `lc-park-benches-mini` is red at the base before this change (rows "one person per seat place" — a walker passing behind a bench counts as on it — and "they run from the benches").

