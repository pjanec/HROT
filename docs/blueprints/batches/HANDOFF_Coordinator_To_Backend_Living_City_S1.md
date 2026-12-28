<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §2 S0 / S1, ⭐ §6 the build defaults D-1…D-25, the lane order, file ownership
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16–§19 (stations, doors, the station as terrain building + station entity)
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §8 (car parks, garages, vehicle ramps, PL-13…PL-17)
  - docs/DESIGN_Scenario_Macros.md — §19.5 / §19.6 (the population area ML-G4, the --macro tier ML-G5; Repeat dropped)
-->
# HANDOFF coordinator → backend: Living City S0 + S1 — the infrastructure, overnight

Dispatched at `<DISPATCH>` on `coordinator`. 🔒 User, `2026-12-28`: *"approved. please give it one more independent review. i would like then to implement s0
and s1 autonomously overnight so we need to cover the various edge cases to avoid question blockage in the overnight run"* (R-4453) · *"yes, drop repeat and
write the S0 and S1 handoffs"*. Three independent reviews shaped this; their resolutions are the designs' §18 / §19 / §19.5 and the plan's §6.
⭐ You are the FIRST-HOUR lane: rows 1–2 (doorKind + the export, the vehicleRamps schema) unblock terrain and unreal-ig — push them before anything else.

## How to run this overnight *(read once, before row 1)*

| ⭐ | |
|---|---|
| **autonomous** | you run under [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md): ⭐ create your hourly self-wake-up first (§1a — never delete it), commit + push after EVERY row, rewrite your status file at every push, merge `origin/coordinator` and the lanes you depend on after every row (then `dotnet restore` the test projects you run) |
| **scope** | frozen at the dispatch sha; documents that change after it are FYI. A later document that invalidates a row ⇒ STOP that row and report it, never adapt silently |
| **started** | push an empty `chore: started Living City S1 at <sha>` commit right after your first merge (rule 1b) |
| ⭐⭐ **the defaults** | [PLAN_Living_City §6](../../designs/city-life/PLAN_Living_City.md) D-1…D-25 are DECISIONS already made — follow them. A premise that measures FALSE ⇒ write it to `DECISIONS_<Lane>.md` with your lean and skip that row (protocol §3, R-106); build every part that does not need it; ⛔ never guess, never wait |
| **design first** | step 1 of each row: the owning design's section for it WITH its class / sequence diagram (the row names the design), `build-state` → READY-TO-BUILD citing R-4453; fold the as-built back before you close the row (CLAUDE.md obligation ⑤) |
| **proof** | a row is done when its scenarios pass (`scripts/scenario-regression.sh <name>`, R-4277) and its rails are green; each new rail red-proved by a compiling mutation; ⭐ proof proportionate to risk (a look change: one key rail) |
| **minimal data** | every S1 scenario on the new small terrain `living-town` (D-14, terrain builds it) — ⛔ never edit `test-town` |
| **parallel rules** | behaviour code: its rails with `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`; no cross-entity writes (follow-ups, requests) |
| **gates, every push** | build the TEST project (never only the production one) · `wire-id-check.py` · `tracker-counts.py --check` · `rulings-check.py` if a doc with a ruling changed · display rails under `xvfb-run -a` · `touch` the sources after a mutation batch · mermaid-check on every design you edit |
| **before handing back** | `scripts/scenario-regression.sh --smoke` once (R-4443) — its SMOKE row in your report with pass / total and wall time; a red canary ⇒ its `--group`, and whether it is older than your change |
| **ids** | the rows below are yours for the batch (rule 6). NEW rows you file: your own block, the next id by the measured maximum (D-19) |

## The rows — in this order

| # | row | what | design | proves it |
|---|---|---|---|---|
| 1 | **CE-13291** door kinds | `doorKind: Single / Double / Garage` (D-5) parsed by the expander, the size warnings (D-6), drawn in the editor (D-10), ⭐ exported in `BuildingPanelDump` (D-11) — **push within the first hour** | Building_Interiors (new section), Urban Incident §17 | `lc-door-kinds` · expander + export rails |
| 2 | **CE-13293** vehicle ramps | FIRST measure whether a wide stairs entry already bakes on the vehicle layer (D-12); then `vehicleRamps` with the stairs' exact shape and its validation (D-13) — ⭐ **push the schema with row 1** so terrain can author | Building_Interiors; City PL-15 | `lc-carpark-ramp` · a bake rail: the vehicle layer climbs the ramp to the upper deck |
| 3 | **CE-13292** ⚠ vehicles through an open Garage door — the RISK row | D-7 (the filter's door → kind map, Open / Closed-with-cost / Locked, `DoorPassageSystem` for vehicles), D-8 (no re-bake — verify), D-9 (stop this row only if red) | Building_Interiors (the door rule N2 changes — say so); City PL-17; Urban Incident §18.4 | `lc-garage-drive` · a path rail: a vehicle path through an open Garage door, refused through a Single one and through a Locked Garage |
| 4 | **CE-13290** S0 the grammar | expect-row cues for: `near @Name` (any named entity — markers are Point 8816, D-15) · a share of units of a type within a radius of a point / `@Name` · a distance growing between two times · inside a building · facing away from a point · a SUMO edge's state · an ordering ("all A before any B") · a door's state (if no door row exists yet — grep the doors scenarios first); each red-proved; an `after` window wherever a row is true at t = 0 | DESIGN_Scenario_Regression (new section) | `ScenarioChecksTests` rails |
| 5 | **CE-13294** station types | one station TKB type per service (hospital, fire, police, news) carrying `StationDto` + the stock + `HospitalDto` (D-2); the link by `@Key` = the building's `label` (D-3); new type ids measured free on every lane (D-18) | Urban Incident §19 | a rail: a station entity resolves its building by label |
| 6 | **CE-13295** the stock: launch and recovery | the drone stock generalised IN PLACE (D-16, no rename of persisted names); a station launches a vehicle WITH its crew in ONE request (the ShipToShore precedent) from its bay (`DroneHqDto` launch offsets + a height for a roof pad); the station opens its Garage door for it; the group subordinated to the station (D-25); recovery removes the vehicle AND its crew once it is inside the bay behind the shut door (a helicopter: landed on its pad); the drone rule unchanged | Urban Incident §16, §18 | `lc-station-launch` |
| 7 | **CE-13296** new types | ambulance, air ambulance, police helicopter, news helicopter, news van (ids measured free, D-18); `EmergencyServiceDto` on these + police car 166 + fire engine 170 (D-15); SUMO traffic entries for 166 / 170 / the ambulance (`TrafficVehicleDto { Weight: 0, VClass: "emergency" }`) | Urban Incident §17, IR-22, IR-30 | `lc-new-types` |
| 8 | **CE-13297** beacon and siren | D-20 (the `Emergency` byte appended, `LightKind.EmergencyBeacon = 9`, socket `light_emergency`, the request event, `LightRuleSystem` the one writer, lit while driving `InTrafficPriority` or switched on); a per-vehicle siren sound; D-21 (the protocol doc's two rows + a NOTE for the gateway); IDL regenerated, `wire-id-check.py --ref` every lane | Vehicle_Appearance_State; NED_DDS_Protocol | `lc-beacon` |
| 9 | **CE-13298** one closed-road set | D-22 (`IRoadClosureSource`, the composition, the snap skipping closed edges, one test source) | Urban Incident §18 (IR-38); Ground_Patches_And_Road_Blockage | rails: a source closes edges without overwriting a blockage; the snap skips a closed edge |
| 10 | **CE-13299** a helicopter lands on a roof | D-23 (measure first; the pad a Point marker on a flat roof) | Urban Incident §10; Shipboard_Aviation | `lc-roof-landing` |
| 11 | **CE-13300** the population area (ML-G4) | D-24 (`AnimalArea` extended in place, ONE populating system, civilians inside the outline, one total cap) | Scenario_Macros §19.5; DESIGN_Animals | `lc-population` |
| 12 | **CE-13301** the `--macro` regression tier (ML-G5) | `scripts/scenario-regression.sh --macro <name>` runs every scenario that uses a macro (by its path in `scenario.json`); listed in the script's tier help | Scenario_Macros §19.5; DESIGN_Scenario_Regression | the tier lists `forces/red-qrf`'s 4 users |

## The scenarios — all on `living-town` (terrain, CE-13302; until it lands write the rails first)

⭐ Each states its expectation twice — the description (*What* · *Judge*) and `checks.json` rows. ⭐ An operator input is a `do` row ONLY with
`"$doOrdersAreOperatorInputs": "<why>"` (CE-2618).

| scenario | expect rows |
|---|---|
| `lc-door-kinds` | a Single, a Double and a Garage door each Closed at start, Open after the operator's door command, Closed after the second (the door row — S0 row 4 if none exists) |
| `lc-garage-drive` | a car inside the house garage, door shut; ordered (operator) to a point 30 m out: the door opens · the car `near` the point within 60 s; ordered back: the car inside the bay within 60 s · **never** the car through a Single door |
| `lc-carpark-ramp` | a car ordered to a bay on the upper deck: `near` the bay within 60 s · its height above 2.5 m (the deck) |
| `lc-underground` | a car on the underground level ordered to a street point: `near` it within 90 s · its height went from below ground to ground level |
| `lc-station-launch` | operator: the hospital launches one ambulance — the hospital's `DroneStock.Count0` falls by 1 · an ambulance `exists` near `@hospital-bay` · 2 crew `aboard` it · the hospital's Garage door opens · the ambulance `near` its street point (its authored mission plan) · after the plan's return leg: the ambulance no longer exists · the count is back |
| `lc-new-types` | each new type `exists` after load · the ambulance and the news van reach a point · each helicopter reaches a point at altitude |
| `lc-beacon` | a police car switched on (operator): `VehicleLights.Emergency` beacon bit set · siren bit set while it drives with priority · siren bit clear once it stops |
| `lc-roof-landing` | the medical helicopter given a `Ground` stop at `@hospital-pad`: its height within 0.5 m of the roof · it lifts off again to its next point |
| `lc-population` | a population area of 30 civilians of two types on `CivilianHsm`: 30 civilians inside the area after load (S0 share row) · **never** one outside it in the first 10 s |

## Gate report (rule 8) — rows 1–9 of the contract, plus

the S0 cues each red-proved · the door rule change stated in Building_Interiors · the IDL diff for topic 244 as a DIFF SHAPE (one field appended, nothing
reordered) · `wire-id-check.py` against every lane · the SMOKE row.
