<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the row
-->
# HANDOFF — coordinator → backend: CE-13446 (`2027-01-02`)

Dispatched at `a75b74e805`. Your scope is FROZEN at `a75b74e805`; documents that change after it are FYI only. ⭐ Start: **now**. MOVED from drone (busy with the buffalo): you built the engine half, so the brain half joins it. ⭐ It includes the `HouseholdPlanner` and the shared `CityPacing` core ([the steer to drone](STEER_Coordinator_To_Drone_CE13446_Planner_And_Pacing.md), [its scenario note](NOTE_Coordinator_To_Drone_CE13446_Scenarios.md) — both now yours). It reuses drone's shared pieces: `TripSpots` (S-1), the garage end (S-2), the person step (S-3).

## The scenarios and their success conditions *(Pattern of Life §8.3)*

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

| row | what (the row carries its DONE WHEN) |
|---|---|
| **CE-13446** | HOUSEHOLD TRIPS, THE BEHAVIOUR HALF ([Pattern of Life §8.1–§8.3](../designs/city-life/DESIGN_City_Pattern_Of_Life.md); §8.3): the `CarTrip` brain on our car — the off-net legs: out of the garage (made inside with the door shut, door opens, own path to the driveway road point, door closes behind) and home (in through the opened door, closes behind, car and driver removed once SHUT) using the garage end built ONCE with the taxi (T-4, G5) · the park move into a reserved open-lot bay (G4: the bay's approach point, then straight along its axis) · the driver out by his door walking to his spot (the taxi's person step) and back for the return · the household on `Home` (PL-18: its garage, car type, who drives; a schedule's work / shop trip). Done: `pl-house-garage` and `pl-open-lot` green (§8.3 rows), `pl-regression` green; the parallel checks; the smoke. ⭐ **`2027-01-01` 14:10 — grows:** + the `HouseholdPlanner` (brain, control marker) on a shared pure `CityPacing` core the City Director reuses; `pl-rush-hour` moves here ([steer](batches/STEER_Coordinator_To_Drone_CE13446_Planner_And_Pacing.md)). ✅ **DONE WHEN (after the 14:10 split — supersedes the Done above)** (full rows: [Pattern of Life §8.3](../designs/city-life/DESIGN_City_Pattern_Of_Life.md)): `pl-rush-hour` — trips follow the hourly profile (07–09 above 06, in the ratio band), ONE profile with SUMO (no trip twice), under the cap, no trip while the car is out, every open-lot trip's bay granted before the car is made, planned on the brain only (no planner state on the muscle), same seed ⇒ same trips on a rerun and after a replay seek, same world at 1 / 4 / 8 threads · `cd-pacing-rail` — same (seed, picks, hour) ⇒ same draw in any order, the hourly curve scales the rate, cooldown holds, cap refuses, zero allocation in a steady draw · `pl-house-garage` whole — made inside with the door shut, out on our path, door shuts behind, SUMO with the same id, home at THIS driveway, in, door shuts, removed only after it is shut, no contact · `pl-open-lot` whole — stops in its bay (≤ 0.5 m, ± 10°), driver out by his door to the entrance, car stays until its time, driver back, leaves, bay freed · `pl-regression` unchanged · the parallel checks · the smoke. |

⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first.
