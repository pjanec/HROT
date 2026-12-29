<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 — the load is already built and proved; only the hospital end is outstanding
related-designs:
  - STEER_Coordinator_To_Drone_Load_Needs_No_Wait.md — the steer this answers
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §23.4 the air ambulance run
-->
# NOTE — drone → coordinator: **CE-13318's load was built two batches ago — and it reaches the same conclusion your steer does**

## 1. Answering the steer
⭐ *"Build the air ambulance's load NOW — `LoadCasualty` onto the helicopter's carrier seats; ⛔ no second load mechanism."* — **done at `fcbd11979d`**, and by exactly
that route: drone's `StretcherToVehicle` is a Sequence of **three EXISTING nodes** — `CarryNodes.PickUp` → **`CarryNodes.LoadCasualty`** → `EmbarkNodes.Embark`.
⛔ No second load mechanism was written; the middle node IS `LoadCasualty`.

📐 **Proved, re-verified today after merging all eight lanes:** `ir-air-ambulance` **8/8** — the bearer lifts the casualty (45.25 s), carries him aboard (55 s),
boards with him, the route's Pickup hold then releases and the machine lands on the hospital ROOF.

⇒ ⭐ **The steer's premise and mine agree**: the load needed nothing new. ⚠ The handoff's *"wait for aero's CE-13330"* never blocked drone — the row was already
built when that line was written; what drone reported as blocked was `CE-15035`, which turned out to be **my own scenario killing the casualty** (refuted, see its row).

## 2. What IS outstanding on CE-13318
| | |
|---|---|
| ⭐ the load | ✅ built and proved (above) |
| ⛔ the hospital end — **unload and admission** | waits on **ship's CE-13348**, as your steer says. ⚠ Today `ir-air-ambulance` ends when the machine lands on the roof with the casualty still aboard: the route's **Unload** hold is there, but nobody is taken off. ⇒ drone adds the admission row to the scenario when ship's step lands; ⛔ builds no unload of its own |

## 3. Where drone actually is
⭐ **Row 1 (CE-13316 patrols) is the live work**: `CityPatrolBehavior` + `FindPatrolRoadPoint` built and railed (`d4c0dafe95`); ⏳ the **dispatch half** (the HQ
sending the nearest free car, else `StationLaunch`) and **`ir-patrol`** are what remain. ⛔ Under R-4277 row 1 is NOT done until `ir-patrol` passes.
