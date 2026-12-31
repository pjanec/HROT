<!--STATUS
state: LIVE
updated: 2026-12-28 (§8 car parks, underground garages, house garages; vehicles through garage doors as planned work, PL-13…PL-20) · 2026-12-28 (first version — coordinator; user: "write the pattern of life design, we will get to it later or together with the incidents")
build-state: S2 rows APPROVED (R-4455: PL-1…PL-5, PL-12, PL-18, PL-19) — READY-TO-BUILD once §8.1's gaps are in the S2 handoffs; PL-6…PL-11, PL-20 await the user
current-answer: §2 the proven solution · §3 the picture (diagrams) · §4 the parts · §5 decisions with leans · §6 scenarios · §7 stages · §8 car parks, underground garages, house garages
stale-below: nothing
known-rot: none
known-conflict: DESIGN_Civilians_And_Crowd_Control.md §5d rejected "authored routine points" as "a later round-out" — PL-2 here supersedes that with spots FOUND from the map, never authored (asks the user)
related-designs:
  - DESIGN_Living_City_Everyday_Calls.md — S6: everyday calls and situations that reuse this at a smaller scale or stand alone (a UAV watches); ⭐ §17 there: the background crimes, the first part of this design's life that runs
  - ../../DESIGN_Scenario_Macros.md — §19.3: the protest and market-day macros (LC-3, LC-4) this design's crowds use
  - PLAN_Living_City.md — OWNS the staged build plan (S0…S6) of the Living City programme this design is part of
  - ../../DESIGN_Terrain_From_OSM.md — §16 OWNS the OSM import of the activity spots (the `poi` features in world.geojson) and of a garage with a Garage door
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
| **PL-1** | activity spots | derived at terrain load from OSM + entrances + composed POIs; one vocabulary = SumoSharp's `PedPoiKind` extended | a second spot list for civilians — duplicate |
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
| **G5** | ⚠ only the station recovery shuts its bay door (`ShipToShore.CloseBayDoor`, `:296`) | that helper moves to one shared place; the trip brain and the station recovery both call it — a car that opened a Garage door shuts it behind | a second close-door rule for houses — duplicate |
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

