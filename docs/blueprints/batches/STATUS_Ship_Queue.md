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

**Batch: Living City S4's emergency run** (`R-4456`), dispatched at `cc86b933b8`, merged and started at `6e5dc6b7a7`. Scope FROZEN at the dispatch sha.

| row | state |
|---|---|
| **CE-13324** — `EmergencyRun`: bay → SUMO priority → RVP wait → called in → own path to the stand → back out | 🔵 **IN PROGRESS** — step 1, the design section (`DESIGN_Urban_Incident_Response`) with its class / sequence diagrams |
| **CE-13325** — the way home: priority only with a P1 / P2 aboard, else in traffic beacon off, into its own bay | ⏳ queued |

⭐ **Scenarios:** `ir-priority-run`, `ir-staging`, both on `living-town`. ⚠ aero owns the **cordon** (`CE-13320`) that keeps traffic out of the inner leg — coordinated with, never rebuilt.

### What the inventory established before any code

| ✅ already built, to be REUSED | where |
|---|---|
| the beacon and siren, with the siren gated on speed | `VehicleLights` + `LightRuleSystem` (`CE-13297`) |
| the drivable road net a move asks | `TerrainWorld.RoadNet` / `IRoadNetSnap` (`CE-13309`) |
| which building a station is | `StationSites` (`CE-13295`) |

⚠ **The design's own STATUS block marks parts of §16 and IR-28 SUPERSEDED** — the live leans are in **§18.2**: SUMO legs to the RVP and from the exit crossing, **priority only while carrying a P1 / P2**, home = behind a shut bay door. ⛔ §16's sequence (no RVP) and IR-28's "priority both ways" must not be quoted.

## 2. Parked — my own rows, not abandoned

| row | where it stands |
|---|---|
| `CE-16038` | the freeboard gate let a man onto a 2.13 m deck; my hypothesis was MEASURED and falsified (the probe answers her roof, 10.99 m); cause unknown |
| `CE-16039` | the 16 m / 80 m flight to a seat far along a long hull; two fixes tried, **both reverted**; established that a swimmer cannot reach an arbitrary point beside a long hull — next measure WHY (water polygon / swim navmesh / `TryInterceptAim`) |
| `CE-16028` · `CE-16029` · `CE-16030` | open for the user |

⭐ **Shipped and closed before parking:** `CE-16032` (the side climb), `CE-16037` (the brain's fall-through), `CE-16040` (the steep climb), `CE-16041` (the reach on the ladder), `CE-16042` (the climb starts at her side).
