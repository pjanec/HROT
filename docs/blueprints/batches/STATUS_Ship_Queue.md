<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 — the live queue, newest first
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — OWNS IR-28 / IR-29 and the station recovery; §18.2 carries the REVISED leans
  - ../../designs/city-life/PLAN_Living_City.md — §10 ER-1…ER-4, the defaults this batch follows
  - HANDOFF_Coordinator_To_Ship_Living_City_S4_Emergency_Run.md — the dispatch
-->
# STATUS — ship lane queue

## 1. Now

**Batch: Living City S4's FIRE RESPONSE** (`R-4456`), dispatched at `ce0bd161b4`, started at `325249cc21`.

| row | state |
|---|---|
| **CE-13331** — `FireResponse`: the engine to `FindEngineStand`, crews out, the water order | ✅ **DONE** — `ir-blast-fire` 9/9 |
| **CE-13332** — rescue first and carry from danger | 🟡 **4 of 5 rows**, FR-2's core realism row among them (the engine is NOT set to work while a man is in the fire). ⛔ One red: the crewman does not take up the carry — [DECISIONS_Ship §3](DECISIONS_Ship.md) says what is ruled out and what to measure next |
| **CE-13349** — a small incendiary, so a fire-rescue scenario can exist | ✅ **DONE** (`002cf984ec`, rail `ab03278718`) — the room is alight at t 3.25 s and **the man 6.5 m away LIVES**; `Hrot.Core.Tests` 535/535 |
| **CE-13348** — hospital admission | 🟡 code rail-proved 6/6; its scenario not green — [DECISIONS_Ship §2](DECISIONS_Ship.md), incl. the grammar finding that `exists` / `health` DO NOT SEE A PASSENGER |

⭐ Scenarios: `ir-blast-fire` (response half), `ir-fire-rescue`.

⚠ **I OVERSTATED `CE-15035` and have corrected it** (§16b): I called the handoff's premise false because the tracker row reads REFUTED. ⭐ Both sources agree on the only fact this row needs — **a Trigger-ordered carry WORKS** — so the handoff is not wrong about anything that matters, and the carry needs nothing from me.

⭐⭐ **`CE-2633`** *(a priority drive to an off-road point stalls at the road's end — **backend's**, open, ⛔ never rebuilt here)*: the coordinator marks it critical path for the emergency run. 📐 It did not bite `ir-priority-run` **by construction** — §16a gives every leg inside the cordon `RoadUse.Never`. ⚠ A later change that lets a traffic leg target the stand would walk into it.

## 2. Previous batch — DONE

**Batch: Living City S4's emergency run** (`R-4456`), dispatched at `cc86b933b8`, merged and started at `6e5dc6b7a7`. Scope FROZEN at the dispatch sha.

| row | state |
|---|---|
| **CE-13324** — `EmergencyRun` | ✅ **DONE** — §16a designed first, built, rails 11/11 (4 mutations red-proved), parallel checks 11/11, **`ir-staging` 6/6** |
| **CE-13325** — the way home | ✅ **DONE** — priority only with a casualty, chosen once on leaving; **`ir-priority-run` 4/4** |

⭐ **Scenarios:** `ir-priority-run`, `ir-staging`, both on `living-town`. ⚠ aero owns the **cordon** (`CE-13320`) that keeps traffic out of the inner leg — coordinated with, never rebuilt.

### What the inventory established before any code

| ✅ already built, to be REUSED | where |
|---|---|
| the beacon and siren, with the siren gated on speed | `VehicleLights` + `LightRuleSystem` (`CE-13297`) |
| the drivable road net a move asks | `TerrainWorld.RoadNet` / `IRoadNetSnap` (`CE-13309`) |
| which building a station is | `StationSites` (`CE-13295`) |

⚠ **The design's own STATUS block marks parts of §16 and IR-28 SUPERSEDED** — the live leans are in **§18.2**: SUMO legs to the RVP and from the exit crossing, **priority only while carrying a P1 / P2**, home = behind a shut bay door. ⛔ §16's sequence (no RVP) and IR-28's "priority both ways" must not be quoted.

### ⚠ What the scenarios caught that the rails could not

| | |
|---|---|
| ⛔ **my `never` rows were inverted** | the cue goes INSIDE `never`, not the other way round — the grammar gate refused the file before any sim ran |
| ⛔ **`docType` must be `Hrot.Scenario`** | I wrote `Fdp.Scenario`; the loader then reported *"no scenario file found"*, which reads like a deployment fault, not a typo |
| 🔴 **the home row passed at `t 60 s` — before the ambulance had reached the incident at `t 91.5 s`** | it SPAWNS 25 m from its station, so a loose window held where it stood. ⭐ Tightened to `after 150`, `m 15`, with the reason in the scenario's `$doc` — **the same §3a trap as `pc-side-climb`'s companion row** |

## 3. Parked — my own rows, not abandoned

| row | where it stands |
|---|---|
| `CE-16038` | the freeboard gate let a man onto a 2.13 m deck; my hypothesis was MEASURED and falsified (the probe answers her roof, 10.99 m); cause unknown |
| `CE-16039` | the 16 m / 80 m flight to a seat far along a long hull; two fixes tried, **both reverted**; established that a swimmer cannot reach an arbitrary point beside a long hull — next measure WHY (water polygon / swim navmesh / `TryInterceptAim`) |
| `CE-16028` · `CE-16029` · `CE-16030` | open for the user |

⭐ **Shipped and closed before parking:** `CE-16032` (the side climb), `CE-16037` (the brain's fall-through), `CE-16040` (the steep climb), `CE-16041` (the reach on the ladder), `CE-16042` (the climb starts at her side).
