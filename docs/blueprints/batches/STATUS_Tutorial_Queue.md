<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the INCIDENT PLAN section; below it is history
-->
# STATUS — tutorial lane queue

## ⭐⭐⭐ THE INCIDENT PLAN *(taken `2026-12-30` 23:07 from [PLAN_Coordinator_Incident_Finish](PLAN_Coordinator_Incident_Finish.md); the user: autonomously overnight)*

| # | row | state |
|---|---|---|
| 1 | score the showcase with CE-18119 | ✅ **18 / 21** on `tutorial` 22:39 (merged tree, before ship's brake and aero's jump) |
| 2 | **CE-13369** go round a standing vehicle | ✅ BUILT, red-proved six ways; rails also green with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`. ⏳ `ir-dispatch` and `ir-incident-medics` running on it |
| 3 | score again after each landing; each red row to its owner | IN PROGRESS. ⭐ **`lc-showcase-square` 20 / 21** (`2026-12-31` 00:15, everything merged as of 23:51); red: *a casualty is taken aboard an ambulance*. ✅ `ir-traffic-accident`, `ir-police-cordon`, `ua-technical-scoot`, `ua-tank-corner`. ⛔ `ir-dispatch` (the ambulance's stand; the junction is full of abandoned cars), `ir-incident-medics` (4 rows, the ambulance never gets to the CCS). Running again with the tight way round and CE-18120 |
| 3a | **CE-18120** the monitor's water reaches every burning room of the storey (aero's `ir-incident-fire` note) | ✅ BUILT, red-proved; the fire scenarios are running |
| 4 | finish CE-13352: `preview.jpg`, smoke once, report | TODO, after the last merge |

**Notes sent:** to ship: [the cow nudge](NOTE_Tutorial_To_Ship_The_Cow_Nudge_Now_Applies_To_Parked_Cars.md) (settled here with CE-13369) · [the brake stops for standing men](NOTE_Tutorial_To_Ship_Your_Brake_Stops_For_Standing_Men.md) (✅ fixed by ship 23:47).

**The 22:39 run.** `lc-showcase-square`: *the police report the scene secure* is green at 212.25 s (CE-18119). Red: *no vehicle or man of the services is lost* (212.25 s, `Hospital post strike 2 #1`), *it goes in to its stand*, *a casualty is taken aboard*: all
three are the jump, now at 212 s, the second the ambulances are called in (**aero**, CE-18118). `ir-police-cordon` and `ir-command-handover` pass. `ir-incident-medics` red, 4 rows, 2 of them its known reds (**aero** CE-18118 / **ship** CE-18117, as drone traced).


## ⭐ BATCH 3 (from drone) — T89–T92 · **IN FLIGHT**

Dispatched at `fbda9ba9ad`; drone never started it. Started marker `a551f2fa3`.

| row | design | models | walk |
|---|---|---|---|
| **T89** Pilots and radars | ✅ | ⚠ **3/4** — the drone never climbs back after the warning clears *(noted to `aero`)* | ✅ takes 89.1–89.3 |
| **T90** Damage at sea | ✅ | ✅ **4/4, 25 rows** | ⏳ |
| **T91** Loading, recovering and range | ✅ | ✅ **5/5, 32 rows** | ✅ takes 91.1–91.2 |
| **T92** Rams and crushes | ✅ | ✅ **4/4, 16 rows** | ⏳ |

⭐ **Models: 16 of 17, 73 green rows.**

## ⭐⭐ Built this batch — **three harness gaps found by walking, all fixed**

| | |
|---|---|
| ✅ **CE-18105** *(part)* | the **Home runway** details view publishes — ⛔ it had been NULL, which blocked T91's central lesson |
| ✅ **CE-18110** | a **tool strip** publishes its tiles, its ▾ bar's rect, its open family's rows and **`anyToolArmed`** — built in the BASE class so every strip gains it |
| ⭐ **CE-18109** *(generalised)* | the recipe that beats an ImGui combo: ⛔ do not instrument the popup — ⭐ **publish the row rects the view already computes** |

⇒ ⭐⭐ **T91's chain is walkable end to end**: draw a runway from the Earthworks palette, and the F-16 takes `Runway · 09/27 (900 m)` as home.

## ⏳ Next

1. **T92's walk** *(`bt-range`, the fastest terrain)*, then **T90's** *(`coast`)*.
2. Report batch 3 with its gate table.

## ⚠ Waiting on others — ⛔ never blocking

`aero` (T89's recovery) · `behaviors` (three outcome reds) · `coordinator` (is `hill-attack` right for T105?) · `agg-ui` (T96) · `terrain` (`osm-two-insets-drive`).
