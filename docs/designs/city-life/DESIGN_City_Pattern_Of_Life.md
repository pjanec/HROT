<!--STATUS
state: LIVE
updated: 2026-12-31 (§10 CE-13405 people talk and argue — READY-TO-BUILD, ui) · 2026-12-28 (§8 car parks, underground garages, house garages; vehicles through garage doors as planned work, PL-13…PL-20) · 2026-12-28 (first version — coordinator; user: "write the pattern of life design, we will get to it later or together with the incidents")
build-state: §10 (CE-13405 talk and argue) BUILT (ui; as built §10.12) · S2 rows APPROVED (R-4455: PL-1…PL-5, PL-12, PL-18, PL-19) — READY-TO-BUILD once §8.1's gaps are in the S2 handoffs; PL-6…PL-11, PL-20 await the user
current-answer: §10 CE-13405 people talk and argue, with §10.12 as built (ui) · §2 the proven solution · §3 the picture (diagrams) · §4 the parts · §5 decisions with leans · §6 scenarios · §7 stages · §8 car parks, underground garages, house garages
stale-below: nothing
known-rot: none
known-conflict: DESIGN_Civilians_And_Crowd_Control.md §5d rejected "authored routine points" as "a later round-out" — PL-2 here supersedes that with spots FOUND from the map, never authored (asks the user)
related-designs:
  - DESIGN_City_Director.md — OWNS which incidents start on their own in this town, and how often (CE-13429)
  - DESIGN_Living_City_Everyday_Calls.md — S6: everyday calls and situations that reuse this at a smaller scale or stand alone (a UAV watches); ⭐ §18 there: the background crimes, the first part of this design's life that runs
  - DESIGN_Living_City_Everyday_Calls.md §13 — OWNS the street fight (StreetFight, CE-13378); §10 here adds its Quarrel front phase (the argument)
  - ../../DESIGN_People_Display.md — OWNS how a person is drawn and the gesture vocabulary's meaning; §10 here appends Talking / Pointing / Yelling and the Partner
  - ../IG/DRAFT_Unreal_Image_Generator.md — OWNS the IG's clips (U-83 / U-84 today guess talk from the mood); §10.8 lists what it needs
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
