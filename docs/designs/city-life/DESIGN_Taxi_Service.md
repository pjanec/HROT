<!--STATUS
state: LIVE
updated: 2027-01-01 (coordinator — T-9 set by the user: SUMO drives every road leg; the switch's look is the IG's) · 2027-01-01 (first draft; leans T-1…T-10 await the user)
build-state: READY-TO-BUILD (approved by the user `2027-01-01`; drone)
current-answer: §8 shared with the household car trips · §3 the picture · §4 decisions with leans · §5 claim table · §6 scenarios · §7 stages
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_City_Director.md — §9 OWNS the architecture across the city planners (brain, muscle, data, scale) this design's TaxiDispatch is one row of
  - DESIGN_City_Pattern_Of_Life.md — OWNS what a calm civilian does (routine, activity spots PL-1/PL-2, benches §11, the witness call §9) and the car trip model §8.2 (SUMO on the net, ours off it); a taxi ride is one more thing a calm civilian does
  - ../urban-incident/DESIGN_Urban_Incident_Response.md — OWNS stations, their fleets and launch (§19), the dispatch HQ (`SupportCommand`) and the patrol car (§24 `CityPatrol`) this design reuses; a fare is NOT an incident (T-3)
  - DESIGN_Living_City_Everyday_Calls.md — OWNS the traffic stop's kerb stop (§E17) the taxi's pick-up stop reuses
  - ../vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS the doors (§6h) and the vehicle lights; the taxi sign is one more light kind here
  - ../IG/DRAFT_Unreal_Image_Generator.md — OWNS the IG's kits: the taxi is the cruiser's body with a taxi livery and a roof sign (U-93 gives the plain rear-seat clip)
  - ../../blueprints/Architect_Question_93_Sumo_Traffic_Node.md — OWNS the SUMO node, its walkers, and the conversion of a walker into our civilian (§15); T-6 uses it in phase 2
  - DESIGN_City_Director.md — OWNS which incidents start on their own; taxis are life, not incidents, but the director may later pace them
-->

# Taxi service — a civilian phones a taxi, it picks him up and drops him somewhere else

> 🔒 **User, `2027-01-01`, verbatim:** *"I would like to implement taxi service in the city, meaning I would like the walkers, civilians in the city to be able
> to call a taxi, and the taxi will come and pick them up. They will sit to the rear door and drive to some random location when they will go out. And keep
> walking randomly, or go to a cafeteria or something. And for that taxi, the Unreal IG will reuse the same shape of the cruiser car, just it will provide
> another texture, so it's a different TKB type. Not having police beacon, but instead having the taxi sign. … I think we can reuse the proven concept of having
> a stack of cars either driving in the city or being created in the garage of the taxi station and the HQ, playing the dispatch role for them."*

## 1. INVENTORY *(`2027-01-01`, coordinator; graph AND grep — ⚠ `check_index_coverage` is not available through the CLI, so no absence below is proven complete)*

| query | result |
|---|---|
| grep `taxi` over `Hrot/ FDP/Toolkits docs` | ⛔ nothing — no taxi exists |
| grep `taxi\|ride` over SumoSharp | ⛔ no SUMO taxi / ride device in SumoSharp |
| `search_graph` `.*Patrol.*` Class | `CityPatrolBehavior` / `CityPatrolParams` / `CityPatrolState` (`Brains/CityPatrolBehavior.cs`) — the car that cruises its district, road point to road point, in traffic, until dispatch gives it a new order (§24.2: answering is not a second behaviour) |
| `search_graph` `.*(Station\|Depot).*` Class | `StationDto` (`Tkb/Domain/EmergencyServiceDtos.cs`, `Gen.Station`: service, bay point, fleet via `DroneStockDto`) · `StationLaunchBehavior` + `StationLaunchPlan` (launch N of a type from the bay / garage, then a behaviour for the group, e.g. `CityPatrol`) · `StationBirth` (UI) |
| `search_graph` `.*(Dispatch\|Callout\|Witness).*` Class | `EmergencyDispatch` (`Brains/EmergencyDispatch.cs`): `HqFor` = the nearest entity running `SupportCommand`; `Call` = a `CommandReport` Request injected to it after the phase (`ReportInjection`, `RuleAfterPhase`) |
| `search_graph` `.*Routine.*` Class | `CivilianBehavior.RoutineState` — a calm civilian wanders round his `Home` centre with pauses; `BenchState` (§11), talk (§10) hang off it |
| grep `TryEmbark` | `Embarkation.TryEmbark` (seat by role) · `EmbarkationSystem` (the command) · `BoardingDoors.TryEnter` (the door crossing, CE-13409/13420) · a walking hurt man walks to the ambulance and boards (`MedicalResponseBehavior`, CE-15056) |
| TKB | `Car_PoliceCruiser` (178): four doors with Unreal's lab numbers (CE-13418), seats 0 driver · 1–3 rear; `VehicleLightsDto.LightKind` 0…9 (9 = `EmergencyBeacon`); `EmergencyService` enum Police / Fire / Ambulance / News / ArmedResponse |
| SumoSharp | `PedPoiKind` BuildingEntrance / Venue / DwellSpot / TransitStop / ParkingAccess — the activity-spot vocabulary (Pattern of Life §2) |

## 2. The proven solution, and what we take *(CLAUDE.md "start from the proven solution")*

Ride-hailing dispatch (and SUMO's own `device.taxi`, which SumoSharp does not have) is: **a request queue at a dispatcher; each request goes to the nearest IDLE
vehicle by travel time (greedy); the vehicle drives to the pick-up, waits, drives to the drop-off, then is idle again (cruising or at a rank).** City games add
street hails (a raised hand to a passing free taxi) and the lit roof sign meaning "free".

| piece | ⭐ we… | why here |
|---|---|---|
| a dispatcher with a request queue, greedy nearest-idle | ✅ adopt | one HQ, tens of taxis: greedy is optimal enough and deterministic; batch optimisation buys nothing at this scale |
| idle taxis cruise, or wait in the garage | ✅ adopt — the user's *"stack of cars driving in the city or created in the garage"* | both halves exist: `CityPatrol` cruising, `StationLaunch` from the garage |
| the roof sign lit = free | ✅ adopt | one light group on the type, switched by the driver's state — the same light rule as the beacon |
| street hail | ⏳ phase 2 | needs the driver to see a raised hand; the phone call comes first |
| distance by road travel time | ⚠ adapt — straight-line distance first, road distance if measured wrong | the road graph is read-only in the phase; straight-line is what `HqFor` / patrol already use |

## 3. The picture

```mermaid
classDiagram
  class StationDto { <<existing, TKB Gen.Station>> Service · bay point · fleet (DroneStockDto) }
  class EmergencyService { <<existing enum, APPEND>> Police · Fire · Ambulance · News · ArmedResponse · Taxi (NEW) }
  class StationLaunchBehavior { <<existing>> launch N of a type from the bay / garage; the group then takes a behaviour }
  class CityPatrolBehavior { <<existing>> cruise legs: EQS road point round the station, in traffic }
  class CruiseLegs { <<SHARED, extracted from CityPatrol>> the leg ask + arrival; one implementation for patrol and taxi }
  class TaxiDispatch { <<NEW behaviour on the taxi station>> fare queue (unmanaged buffer) · greedy nearest free taxi · sends the fare order }
  class TaxiDriver { <<NEW behaviour on each taxi>> Cruise · ToPickup · Wait · ToDropoff · Drop · back to Cruise or home }
  class CivilianBehavior { <<existing>> Routine · Alarmed · Panic · Call(PL-8) · Bench · Talk }
  class RideState { <<NEW state in CivilianBehavior>> Want · Phone · WaitAtKerb · Board · Ride · Alight · then Routine round the drop-off }
  class EmergencyDispatch { <<existing>> HqFor(self) nearest SupportCommand · Call = CommandReport via ReportInjection }
  class HqLookup { <<GENERALISED from HqFor>> nearest HQ running behaviour B }
  class Embarkation { <<existing>> TryEmbark seat by role · BoardingDoors.TryEnter the door crossing }
  class CarTaxi { <<NEW TKB type>> the cruiser's body, doors, seats · taxi livery · LightKind.TaxiSign (NEW, 10) · driver preset }
  class StationTaxi { <<NEW TKB type>> StationDto Service=Taxi · fleet (CarTaxi, N) }
  StationTaxi --> StationDto
  StationDto --> EmergencyService
  StationTaxi ..> StationLaunchBehavior : launches taxis from its garage
  CityPatrolBehavior --> CruiseLegs
  TaxiDriver --> CruiseLegs
  TaxiDispatch ..> TaxiDriver : fare order (after the phase)
  CivilianBehavior --> RideState
  RideState ..> HqLookup : which taxi HQ
  EmergencyDispatch --> HqLookup
  RideState ..> TaxiDispatch : fare request = CommandReport Request(Taxi)
  RideState ..> Embarkation : rear door, rear seat
  TaxiDriver --> CarTaxi
```
*What the picture shows that prose hid: only three boxes are new behaviour (TaxiDispatch, TaxiDriver, RideState); the station, the launch, the cruising, the
HQ lookup, the call and the boarding all exist — two of them are GENERALISED (CruiseLegs out of CityPatrol, HqLookup out of HqFor) so the taxi and the police
share one implementation each (ruling 9).*

```mermaid
sequenceDiagram
  participant C as Civilian (RideState)
  participant H as Taxi station (TaxiDispatch)
  participant T as Taxi (TaxiDriver)
  participant E as Embarkation / BoardingDoors
  C->>C: Want (routine leg far, or authored share) -> pick drop-off (EQS: a Venue / entrance 300-1500 m away)
  C->>H: Phone gesture -> CommandReport Request(Taxi, at kerb point, to drop-off) (after the phase)
  H->>H: queue, greedy: nearest FREE taxi (cruising or parked), none free -> launch one from the garage (StationLaunch)
  H->>T: fare order (pick-up, drop-off, customer) (after the phase)
  T->>T: sign OFF, ToPickup: handed to SUMO (Priority false), SUMO drives it
  C->>C: WaitAtKerb at the kerb road point, facing the road
  T->>T: SUMO shadow arrives at his kerb point and ends, the taxi stands (ours) beside him
  T-->>C: arrived (his taxi, read from the order on the taxi)
  C->>E: walk to a rear door -> TryEnter -> seat 1..3 (U-93 plain rear clip)
  T->>T: ToDropoff: handed to SUMO again
  T->>T: shadow arrives at the drop-off kerb, the taxi stands
  C->>E: TryExit by his door -> walks away
  C->>C: Routine round the drop-off (Home anchor moved) or walk into the Venue
  T->>T: sign ON, Cruise (or home to the garage and removed there, §8.2)
```
*What the sequence shows: every hand-over between entities is a report / order applied after the phase (R-4212), never a direct write; the civilian learns his
taxi has come by READING the order the taxi carries, not by being written to.*

```mermaid
graph TD
  TKB["TKB: Station_Taxi, Car_Taxi, LightKind.TaxiSign"] --> LAUNCH["StationLaunch (existing)"]
  MACRO["LC macro: taxi station + TaxiDispatch SOP (authored in the scenario)"] --> DISP["TaxiDispatch — brain phase, per entity (the station)"]
  BRAIN["Brain phase (parallel, every node with brains)"] --> DISP
  BRAIN --> DRV["TaxiDriver — per taxi"]
  BRAIN --> CIV["CivilianBehavior.RideState — per civilian"]
  DRV --> LOCO["LocomotionMoveTo in traffic -> TrafficHandover to SUMO (existing)"]
  CIV --> EMB["EmbarkationSystem (existing, serial)"]
  AFTER["RuleAfterPhase / ReportInjection (existing)"] --> DISP
  LIGHT["LightRuleSystem (existing): TaxiSign lit while the driver is free"] --> IG["Gateway -> Unreal: taxi kit + sign"]
```
*What the module view shows: every new piece runs in the brain phase that already exists on every brain node, and reaches the world through systems that already
tick there (locomotion → traffic hand-over, embarkation, the light rule) — nothing new has to be registered on a host to run, so no host can lack it.*

## 4. Decisions — leans for the user

| # | question | ⭐ lean | rejected — one line |
|---|---|---|---|
| **T-1** | who calls a taxi | ⭐ OUR civilians (the calm `CivilianBehavior` ones), by an authored share per type and when his next errand is far; phase 2: a SUMO walker near our bodies is converted to our civilian when he calls (AQ93 §15) | every SUMO walker — SUMO has no rides; converting all of them breaks the 300-civilian ceiling |
| **T-2** | the dispatcher | ⭐ a NEW small `TaxiDispatch` behaviour on the taxi station (queue + greedy nearest free) | extend `SupportCommand` — it is the incident machine (cordon, triage, several services) and terrain is rebuilding it right now (CE-13432): a collision and a mis-fit |
| **T-3** | share with the police | ⭐ share the STATION (`StationDto` Service=Taxi), the LAUNCH, the HQ LOOKUP (generalised) and the CRUISING legs (extracted from `CityPatrol`) | a copy of CityPatrol for taxis — two implementations of one concept |
| **T-4** | the fleet | ⭐ both, as the user said: N taxis start cruising (authored), more are launched from the garage when none is free, and a taxi with nothing to do for long goes home and is removed in the garage (Pattern of Life §8.2) | all permanent — invisible idle entities |
| **T-5** | the destination | ⭐ the civilian picks it at the call: an activity spot (Venue = café, BuildingEntrance) 300–1500 m away by an EQS ask on the muscle; none ⇒ a random road point that far; after drop-off he walks to it, then resumes his routine round it (his wander anchor moves there) | a random point with nothing there — he would stand in the street |
| **T-6** | which seat | ⭐ rear seats 1–3, by the rear door on the kerb side; the front passenger seat only when the rear is full | the front seat first — not how a taxi is ridden |
| **T-7** | the roof sign | ⭐ a new `LightKind.TaxiSign` (10) on the type; the light rule lights it while the driver is FREE (Cruise, going home), off while hired | a second `Emergency` bit — a taxi is not an emergency vehicle |
| **T-8** | the taxi type | ⭐ `Car_Taxi`: the cruiser's body, doors, seats and Unreal's lab numbers copied by reference (one definition, two types), its own livery, a civilian driver preset, no beacon; traffic weight 0 (SUMO never spawns it) | a cruiser with a flag — the IG draws by type, and police rules key on the type |
| **T-9** | how it drives | ⭐ **SUMO drives it on every road leg** (user `2027-01-01`: *"the taxi should be run by Sumo when taking the people somewhere else … Driving by Sumo ensures they are following the traffic rules and behave well on crossroads … taxis are used in a high density traffic"*): the taxi is handed to SUMO by the EXISTING hand-over (`TrafficHandover`, AQ93 §14 — a SUMO shadow `hrot:<id>` drives under SUMO's rules, the taxi follows it, `TrafficShadowFollowSystem`), with **`Priority = false`** — ordinary traffic rules, never the police's priority run. At the kerb point the shadow ARRIVES and ends; the taxi stands as ours while the passenger gets in or out (SUMO sees it as a lane obstacle, `TrafficBodies`, and drives round it), then the next leg is handed over again. ⭐ The look across the switch is the IG's (user: unreal-ig is building the seamless SUMO ↔ HROT switch, U-92). ⏳ Phase 2, only if measured better: a SUMO kerb / parking-area STOP (SumoSharp has `StopRuntime` with lane position, duration and parking areas — not exposed to HROT today) so the taxi never leaves SUMO at all | a taxi driven by HROT's own driving model in town — it would have to re-learn junctions and right of way that SUMO already does |
| **T-10** | who builds | ⭐ ONE lane end to end (drone — built the witness call PL-8 and the walking hurt man's boarding; or ui after CE-13441, which touches the cruiser) | split over three lanes — the three new pieces are one conversation |

## 5. Claim table — what the leans rest on

| claim | code — how it IS | design — how it was MEANT |
|---|---|---|
| a station launches N of a type and gives the group a behaviour | ✅ `StationLaunchBehavior.cs:13-28`, `StationLaunchPlan.cs:21` | ✅ Urban Incident §19 |
| a patrol cruises and answering is a new order, not a second behaviour | ✅ `CityPatrolBehavior.cs:55-62` | ✅ Urban Incident §24.2 |
| a civilian's call reaches the nearest HQ after the phase | ✅ `EmergencyDispatch.cs:25-36` (`HqFor` by behaviour hash, `ReportInjection` via `RuleAfterPhase`) | ✅ Pattern of Life §9 |
| a walking civilian boards a vehicle by its door | ✅ `Embarkation.TryEmbark` + `BoardingDoors.TryEnter`; CE-15056's walking hurt man | ✅ Vehicle Appearance §6h |
| the cruiser has four doors, rear seats, lab numbers | ✅ `NedTkbCatalog.cs:2648-2676` | ✅ CE-13418 |
| a light group can be added by kind without a wire change | ✅ `VehicleLights.OnMask` is a generic bit mask; `LightKind` is a TKB enum | ⛔ searched, no design says the IG reads a new kind without a change ⇒ **unreal-ig must map `TaxiSign`** |
| an HROT car on the road is DRIVEN BY SUMO (its shadow) under SUMO's rules, priority only when asked | ✅ `TrafficHandover.cs` (record has `Priority`), `TrafficShadowFollowSystem.cs` (the body follows `hrot:<id>`; the shadow gone near the destination ⇒ arrived) | ✅ AQ93 §14 G2–G5 |
| SUMO can stop a vehicle at a kerb / parking area | ✅ SumoSharp `Sim.Core/StopRuntime.cs` (lane, position, duration, `IsParking`, `ParkingAreaId`); ⛔ no HROT call site (grep) | ⏳ phase 2 of T-9 |
| the calm routine wanders round `Home` | ✅ `CivilianBehavior.cs:597-623` | ✅ Civilians §5 |
| activity spots (Venue) are usable as HROT destinations today | ⚠ SumoSharp has `PedPoiKind`; ⛔ not measured whether HROT's EQS can ask for them yet (PL-1 / PL-2 approved, build state per Pattern of Life) | Pattern of Life PL-1 / PL-2 ⇒ **T-5's fallback (a road point) covers it** |
| SUMO has no ride / taxi | ✅ grep over SumoSharp `src` | — |

The proven solution for this problem class is greedy nearest-idle ride-hailing dispatch; we adopt it (T-2) because one HQ and tens of taxis make anything
cleverer pointless, and it is deterministic at any thread count.

## 6. Scenarios *(R-4277 — each states its expectation in its `description` (What · Judge) AND as `checks.json` rows + a golden; feature tests on `living-town` (small data), the showcase on `demo-city-green` (R-4477); realism rows strict (R-3130), timings are bands; ⚠ a row the grammar cannot say ⇒ extend the grammar, never judge it by eye)*

| scenario | the story (authored in the scenario, ⛔ not `do` rows — CE-2618) | machine rows — ALL must pass |
|---|---|---|
| **`tx-call-ride`** | one calm civilian C whose next errand is 600 m away phones a taxi; the station's garage holds one taxi, none cruising | ① C shows the phone gesture, then a fare request reaches the taxi station · ② a taxi is made INSIDE the station garage with the door SHUT, the door opens, it drives out, the door shuts behind it · ③ the taxi's sign is OFF from its fare order until C is out, ON otherwise · ④ the taxi stops (speed < 0.3 m/s) with its centre ≤ 4 m from C's kerb point · ⑤ C boards by a REAR door (2 or 3) into a rear seat (1–3) within 30 s of the stop · ⑥ the taxi moves off only after C is seated · ⑦ each road leg is driven by SUMO (the taxi in traffic mode, its shadow present), never priority, beacon never lit · ⑧ C is aboard (never on foot) the whole ride · ⑨ the taxi stops ≤ 15 m from the drop-off kerb; C gets out by the door he took within 20 s · ⑩ C then walks ≥ 10 m off the carriageway within 30 s and on to his spot · ⑪ nobody hurt, no vehicle contact · ⑫ the whole fare done by 300 s |
| **`tx-nearest-free`** | taxis A (free, ~150 m from the caller), B (free, ~400 m) and H (hired, ~80 m) all in the town; one civilian calls | ① A gets the fare order · ② B keeps cruising, its sign on · ③ H keeps its own fare and is never given the new one · ④ C is picked up by A |
| **`tx-queue`** | a fleet of ONE taxi; three civilians call within 10 s of each other | ① the fares are served in call order · ② each of the three is picked up and dropped · ③ no caller waits longer than 360 s from his call to his pick-up · ④ no fare is lost or served twice |
| **`tx-cruise`** | two free taxis launched to cruise | ① each drives road point to road point in its district (within its radius), in SUMO traffic · ② sign on throughout · ③ never stays standing in a junction (30 s; a left turn waiting for its gap took 22 s) · ④ no contact with any vehicle |
| **`tx-go-home`** | a free taxi with nothing to do past its idle time | ① it drives back into its station garage through the opened door · ② the door shuts behind it · ③ the taxi and its driver are removed only AFTER the door is shut (the removal frame reads the door closed) · ④ never removed in view |
| **`tx-regression`** *(the shared extractions)* | the existing `ir-patrol`, `pl-witness` and `CityPatrolTests` | unchanged and green — `CruiseLegs` out of `CityPatrol` and the generalised `HqFor` change nothing for the police or the witness |
| **`lc-showcase-taxi`** *(demo-city-green)* | the nice city at its business: taxis cruising among the traffic, civilians calling them over 10 min | ① every fare started is completed (pick-up and drop-off) · ② nobody run over, no taxi in contact with another vehicle · ③ no passenger on foot on a carriageway > 5 s · ④ the sign always matches free / hired |
| *(parallel safety — NOT part of a scenario's verdict)* | `tx-call-ride` under `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`, and `scripts/stepped-hash.py --threads 1,4,8` | no undeclared cross-entity read; the same world at 1, 4 and 8 threads |

## 7. Stages *(one lane, in order; each ends with its rows green)*

| stage | what | proof |
|---|---|---|
| **1** | TKB: `EmergencyService.Taxi`, `Station_Taxi`, `Car_Taxi` (cruiser body by reference, livery colour, `LightKind.TaxiSign`), traffic weight 0 · unreal-ig note: the kit and the sign | rails on the types; the IG's answer |
| **2** | extract `CruiseLegs` from `CityPatrol` (the police rails unchanged) · generalise `HqFor` to a behaviour hash · `TaxiDriver` Cruise + sign rule | `tx-regression`, `tx-cruise` |
| **3** | `TaxiDispatch` (queue, greedy, launch when none free) · `TaxiDriver` fare legs with the kerb stop | `tx-nearest-free`, `tx-queue` |
| **4** | `CivilianBehavior.RideState` (want, phone, wait, board, ride, alight, resume round the drop-off) | `tx-call-ride` |
| **5** | go home + remove in the garage; the showcase | `tx-go-home`, `lc-showcase-taxi`; `scripts/scenario-regression.sh --smoke` once before the hand-back |

## 8. Shared with the household car trips — Pattern of Life §8.1 / §8.2 / PL-18 *(`2027-01-01`; the user: "check if there are any similarity, or if planning this together with the taxis brings some advantage")*

📐 **Measured:** the household trip (a civilian drives his own car from home to work or the shops, PL-18, §8.1 / §8.2) is DESIGNED, not built — no
`TripGenerator` / `CarTrip` in code (grep); only §8.1's G1 drive-on to the road is built (CE-13309). ⇒ the taxi is the first of the two to be built, so
it builds the shared pieces in their SHARED home, and the household trip reuses them.

| piece | taxi | household trip | ⭐ one implementation, built by |
|---|---|---|---|
| **where to go** — an activity spot (café, shop, work entrance), found from the map | T-5 | PL-1 / PL-2 / PL-3 (schedule: work, shop) | ⭐ ONE spot query on the muscle (EQS over SumoSharp's `PedPoiKind` vocabulary, PL-1); the taxi builds its first slice (Venue, BuildingEntrance + the road-point fallback) |
| **SUMO drives the road legs** | T-9 (hand-over) | §8.1 (hand-over, G1 built) / §8.2 C-2 (a plain SUMO vehicle) | ⭐ SUMO in both; see the one necessary difference below |
| **a person gets out by his door and walks on to a spot; gets in by a door** | RideState Board / Alight | the driver at a visible open lot (§8.2 C-6), and getting in for the return | ⭐ ONE civilian step (walk to a door → `BoardingDoors` → seat; out by the door → walk to the spot); the taxi builds it |
| **a car made / removed out of sight** | T-4 (taxi goes home) | §8.2 hidden places | ⭐ §8.2's hidden-place rule; the taxi uses the station garage (the rule already exists for stations); the door-shut helper G5 is shared |
| **the look across the SUMO ↔ HROT switch** | — | §8.2's "measure the blink first" | ⭐ the IG's (U-92, the user) — ⇒ §8.2's open measurement is no longer a blocker |
| **demand by the hour** | phase 2: taxi calls follow PL-5's hourly profile | PL-5 | ⭐ one profile; a trip's MODE — walk / own car / taxi — is chosen per trip (a civilian with no car or a long trip takes a taxi) |

⭐ **The one necessary difference, stated:** a TAXI must take a new order at any moment and be found by the dispatcher ⇒ it stays an entity with a brain while
SUMO drives it (the hand-over). A HOUSEHOLD car takes no order on the road and there are hundreds ⇒ §8.2 C-2's plain SUMO vehicle is cheaper (no entity
unless near our bodies). Both are "SUMO drives it"; they differ only in whether an entity exists during the road leg — ⛔ not two driving models.
⚠ §8.2's SUMO → ours switch at the far end reuses AQ93's hit-car path (`TrafficPanic.RequestCar`) — the path that drops the paint today (**CE-13442**):
fixing that fixes it for the household cars too.

⭐ **Build order:** taxi first (approved), building the spot query, the person in/out-and-walk-on step and the kerb stop in shared places; the household trip
(PL-18 with §8.1's G2 / G4 / G5 and §8.2) follows and reuses them. ⭐ Later the trip MODE joins them: one schedule produces trips, a trip picks walk / own
car / taxi.

## 9. As built

⭐ Order changed by the coordinator's [steer](../../blueprints/batches/STEER_Coordinator_To_Drone_Taxi_Shared_Pieces_First.md) *(user: the shared parts first)*: S-1, S-2, S-3, then the taxi's own stages.

### 9.1 S-1 — where to go *(`2027-01-01`, BUILT)*

```mermaid
classDiagram
  class TripSpots { <<static, SHARED>> Find(world, roads, from, nearest, farthest, kinds, seed, into) · TryKerb() }
  class TripSpot { Kind · At · Kerb }
  class TripSpotsGenerator { <<IEqsGenerator>> }
  class FindTripSpots { <<EqsTemplate>> }
  class ActivitySpots { <<existing, CE-13406>> KindOf(poi) }
  class EnterableDoorGenerator { <<existing, CE-2236>> TryInside(door) }
  class RoadWalk { <<existing>> }
  class TripGenerator { <<household, backend>> }
  class RideState { <<taxi passenger>> }
  TripSpots --> TripSpot
  TripSpots --> ActivitySpots : marked places
  TripSpots --> EnterableDoorGenerator : front doors
  TripSpots --> RoadWalk : the kerb
  TripSpotsGenerator --> TripSpots
  FindTripSpots --> TripSpotsGenerator
  TripGenerator ..> TripSpots : on the terrain's node
  RideState ..> FindTripSpots : through EQS
```
*What the picture shows: one search with two doors into it; the brain asks by EQS, the node that owns the terrain calls it.*

| | |
|---|---|
| ⚠ **T-5's "café first" cannot hold on today's maps** | 📐 `demo-city-green` has 169 buildings and NO marked venue, `living-town` one café. So FRONT DOORS are a kind of their own, equal in the draw; a road point only when there is neither |
| each spot carries its KERB | the taxi's and the household car's stop is found in the same search; a place no road reaches within 60 m is never offered |
| a draw, not the nearest | everybody in one street would go to the same café |

### 9.2 Stage 1 — the types *(`2027-01-01`, BUILT; its pictures follow)*

`Car_Taxi` (181): ONE `CityCar` body shared with the police cruiser; seats 1–3 in the back, 4 the driver, 0 beside him. `Station_Taxi` (664), four taxis. `LightKind.TaxiSign` (10, socket `light_taxi`). ⛔ The taxi carries NO `EmergencyServiceDto`
(no beacon, siren or priority): `EmergencyService.Taxi` (5) names the STATION only. To SUMO it is a `passenger` car (SumoSharp knows no `taxi` class), weight 0.

### 9.3 S-2 — the garage end *(`2027-01-01`, BUILT; `tx-garage-end`)*

```mermaid
sequenceDiagram
  participant C as the car's brain (GarageNodes)
  participant T as the terrain's node (FindGarageEnd)
  participant M as the mover (DoorPassageSystem, existing)
  participant D as the door's owner
  Note over C: OUT, made behind the shut door, facing it
  C->>T: this garage, for this car?
  T-->>C: the door, a place inside, a place outside
  C->>M: drive to the place outside
  M->>D: open (it holds the car until the door is open)
  C->>D: its tail 0.4 m clear of the door line: shut
  Note over C: IN
  C->>M: to the place outside, then straight in
  M->>D: open
  C->>D: the whole car past the door line: shut, and again every 3 s while it is not
  D-->>C: DoorState Closed
  C->>C: after the phase: driver, riders and car gone, a station has its car back
```
*What the picture shows: nobody waits on a timer. The car leaves the world on the door's own STATE, so it never vanishes in view.*

| | |
|---|---|
| any car, any garage | a garage is named by a POINT in it. `GarageEnds.TryFind(world, garage, carLength)` for the node that owns the terrain (a car to be MADE: at `Inside`, facing `Out`); the EQS template `FindGarageEnd` for a brain |
| the nodes | `GarageNodes.Out` / `GarageNodes.In` over one `GarageState`; also two library behaviours, `LeaveGarage` and `EnterGarage { garage }` (an operator, a mission plan) |
| G5 | `GarageNodes.Shut` is the one "shut it behind you"; the station's bay door (`ShipToShore.ShutBayDoorWhenAnswered`) uses it, and `ShipToShore.RemoveWithRiders` is the one removal of a vehicle with its people |
| ⏳ | the stations of the other services still take a car back at a bay point BEFORE the door (CE-13295); only the taxi's bay is inside (stage 5) |

### 9.4 S-3 — the person step *(`2027-01-01`, BUILT; `tx-person-ride`)*

```mermaid
sequenceDiagram
  participant P as the person's brain (RideNodes)
  participant E as EmbarkNodes (existing)
  participant V as the vehicle's owner
  participant L as his legs (LocomotionMoveTo)
  Note over P: GetIn(vehicle, role)
  P->>E: Embark: to the door of the seat he gets, in through it
  E->>V: may he board? (one boarding system, unchanged)
  V-->>P: he is seated: Success
  Note over P: GetOutAndWalkOn(spot)
  P->>E: Disembark by his own door (refused while it moves: asked again)
  V-->>P: let go, he steps out
  Note over P: no walk while he is still crossing the door
  P->>L: walk to the spot
  L-->>P: there: Success
```
*What the picture shows: nothing here boards or unboards anybody. The step only orders the existing nodes, so a taxi's fare and a household's driver cannot get in differently.*

| | |
|---|---|
| T-6, a fare sits in the back | the taxi's front seat has the role Commander, so no PASSENGER seat is beside the driver; the first free one is the kerb side (rear right). The seat's place and door are unchanged |
| as an order | getting in is the existing `Embark`; out and on is the library behaviour `AlightAndWalk { spot }` |
| retries | a refusal (door in use, way blocked) is asked again, 4 times for the way in and for the walk; getting OUT is asked for as long as it takes |

### 9.5 Stage 2 — cruising and the sign *(`2027-01-01`, BUILT; `tx-cruise`)*

| | |
|---|---|
| `CruiseLegs` | the police car's legs, moved out of `CityPatrolBehavior` (one implementation, T-3). ⭐ Changed for both: a leg is over when its MOVE is over. 📐 `tx-cruise`: SUMO ends a leg whose goal lies in a junction 14 m short of it, and a leg can fail as blocked; the car then waited to be within 12 m and stood there for good |
| `TaxiJob` (502) | on the taxi, written by its brain and by the fare order: customer, station, kerb points, fare number, phase |
| the sign (T-7) | `LightRuleSystem` lights `LightKind.TaxiSign` while the job is free (Free, GoingHome): derived, no switch to forget |

### 9.6 Stages 3–5 — the call, the fare, home *(`2027-01-01`, BUILT; `tx-call-ride`, `tx-nearest-free`, `tx-queue`, `tx-go-home`)*

```mermaid
classDiagram
  class TaxiCall { <<on the caller, id 503>> Station Pickup Dropoff Since }
  class TaxiJob { <<on the taxi, id 502>> Customer Station Pickup Dropoff Fare Phase }
  class TaxiDispatchBehavior { <<the station type's SOP>> oldest caller · nearest free taxi · launch }
  class TaxiDriverBehavior { <<the taxi type's default task>> the phases }
  class TaxiRide { <<state "Taxi" of CivilianHsm>> Due Ride Done }
  class CruiseLegs { <<shared with CityPatrol>> Next() }
  class GarageNodes { <<S-2>> Out() In() }
  class RideNodes { <<S-3>> GetIn() GetOutAndWalkOn() }
  class EmergencyDispatch { <<existing>> HqFor(self, behaviour) }
  TaxiRide --> TaxiCall : writes his own
  TaxiRide ..> TaxiJob : reads whether his taxi has come
  TaxiRide --> RideNodes
  TaxiRide ..> EmergencyDispatch : which station
  TaxiDispatchBehavior ..> TaxiCall : reads
  TaxiDispatchBehavior ..> TaxiJob : reads, orders after the phase
  TaxiDriverBehavior --> TaxiJob : writes its own
  TaxiDriverBehavior --> CruiseLegs
  TaxiDriverBehavior --> GarageNodes
```
*What the picture shows: nobody writes anybody else in the phase. The two records are the whole conversation.*

```mermaid
stateDiagram-v2
  [*] --> Free : on duty, or out of the garage it was made in
  Free --> ToPickup : a fare order
  GoingHome --> ToPickup : a fare order
  ToPickup --> Waiting : stands at his kerb (SUMO ends its shadow)
  ToPickup --> Free : he no longer calls
  Waiting --> ToDropoff : he sits and his door is shut
  Waiting --> Free : he does not come in 120 s
  ToDropoff --> Dropping : stands at the other kerb
  Dropping --> Free : he is out, 2 s later
  Free --> GoingHome : 600 s with no fare (authored)
  GoingHome --> Parking : in the street before its garage
  Parking --> [*] : inside, the door shut, one more in stock
```

| deviation from §3 / §4 | why |
|---|---|
| no queue at the station, no `CommandReport`: the caller carries his own call (`TaxiCall`) | the claim pattern (`CasualtyClaim`): nothing to lose, nothing to serve twice, it goes with the man who made it. ⚠ So a taxi call is not in the HQ's report list |
| a taxi is launched ALONE, with no crew group | a group is for the HQ's orders; `StationLaunch` of a taxi goes the same way (one per order: the garage holds one) |
| the dispatcher is the station type's SOP, the driving the taxi type's default task | placed in a city, both work with nothing authored. ⭐ An SOP is ticked now and then (it decides); what a unit DOES all the time is its default task: 📐 as an SOP the taxi never left the garage |
| `HqFor` also finds a station dispatching by its SOP | 📐 it read only the ordered slot, so nobody found the taxi station |
| a waiting man is not drawn off by what is merely interesting (a crowd, something to watch) | fear, a wound, a weapon, a policeman's warning still end it; seated, he keeps his taxi and goes on with the ride when calm |
| the drop-off is 100–300 m off in the feature tests | `living-town` is 200 m across (the default stays 300–1500 m) |
| a taxi station's bay is INSIDE its garage (`taxi-station.building.json`, 16 × 12 m) | T-4, the user's garage end |

**Authoring:** `TaxiShare` on a civilian (0 = never, per half minute he stands about), `TaxiMinMetres`, `TaxiMaxMetres`; `homeAfterSeconds` on `TaxiDriver`.

### 9.7 Which side of the street *(`2027-01-01`, BUILT; `StreetSide`, `Hrot.Traffic`)*

📐 `lc-showcase-taxi`: a taxi 120 m from its caller took over three minutes. SUMO snaps a destination to the nearest lane; a road-graph point lies on the street's middle line, so the tie fell on the far side half the time, and with no U-turn
that is a drive round the edge of the city (80 s against 14 s on one street).

⭐ **A destination in the middle of the street is reached on the quicker side** (`TrafficSession.ApplyHandovers` → `StreetSide.Quicker`, once per hand-over): every direction whose lane is as near as the nearest (0.75 m) is compared by free-flow
time. A destination nearer to one direction stays there, and so does a PRIORITY vehicle's.

⚠ **It is the traffic layer's rule, not the taxi's:** the police patrol's legs and a convoy's unhurried lead get it too. They drive the same places by a shorter way.

📐 **Where he waits** (the same run): a fixed 5.5 m from the middle line stood people IN the outer lane of the city's four-lane streets; the cars queued behind them and SUMO sent everybody round the ring road (a pick-up in 500 s, the free way is 81 s).
⇒ the waiting place is the terrain's answer (`TripSpots.WaitingPlace`, the last result of `FindTripSpots`): on his side, 1.2 m beyond the road's own edge.

⭐ **Whose side** (the same showcase): reached on the quicker side, a taxi stood across the street and its fare walked over four lanes of traffic. ⇒ a place a person goes to or waits at names ITS side (`TripSpots.KerbSide`, the kerb of every
`FindTripSpots` answer): the taxi comes up that side, and if that means round the block, it drives round the block. The quicker side is for a point of the road itself: a cruising leg, a patrol's.

### 9.8 A car whose drive has ended is an obstacle again *(`2027-01-01`, BUILT; `TrafficSession.SetBodies`)*

📐 `lc-showcase-taxi`: a taxi stood at the lights for a minute after SUMO had ended its drive, and another taxi drove into it (0.9 m apart, centre to centre). SUMO's own copy was gone, and the body feed still left it out as *"SUMO drives it"* until its
next order. ⇒ the feed hands over where our handed-over vehicles stand, and the session, which alone knows, tells SUMO of those whose drive it has ended or refused. Every vehicle of ours in traffic: a police car, an ambulance.

### 9.9 A new order keeps the same car in the traffic *(CE-15058, `2027-01-01`, BUILT, in HROT after the SumoSharp sync; `TrafficSession.ApplyHandovers`, SumoSharp `RetargetExternalVehicle`)*

📐 `tx-cruise` 283–286 s: a taxi 5 m before a junction got its next leg. The SUMO car was taken out and spawned anew, so for one step nobody saw it: the taxi waiting for it pulled out, and they touched. Our body stood for half a second and hopped 5 m.
⇒ SUMO re-aims the SAME car. Taken out and spawned stays where re-aiming is not possible: its priority or type changed, it is inside a junction, or our body is more than 20 m from it (it was moved).

```mermaid
sequenceDiagram
  participant H as TrafficHandoverSystem (each frame)
  participant S as TrafficSession (stepping thread)
  participant L as LiveCitySim
  H->>S: handover, intent N+1
  S->>L: RetargetExternalVehicle(id, where our body is, destination)
  alt same priority and type, within 20 m, a route from here
    L-->>S: true: the same car, same place, same speed
  else
    S->>L: DespawnExternalVehicle, SpawnExternalVehicle
  end
```
*What the prose cannot show: re-aiming is tried first, inside one step, so no step runs without the car.*

