<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §2 the intended sequence (HQ ->> Amb: MedicalResponse) · §16b the fire play · §16c admission · §21.4–§21.8 the HQ, medics, stretchers · §23 helicopters · C4 transport
  - docs/designs/city-life/PLAN_Living_City.md — §7 SD-12 (a fire in the picture ⇒ the HQ raises it) · §8 PD-1…PD-3 (the helicopters)
  - docs/blueprints/batches/NOTE_Tutorial_To_Coordinator_Incident_Missing_Links.md — the six links, measured by the tutorial lane
-->
# HANDOFF — coordinator → backend: the HQ starts every service, not only the police (`2026-12-30`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only.

⭐ The tutorial lane measured it, and the coordinator confirmed it in code: after an attack the dispatch HQ by itself sends police, orders the cordon (your CE-3928)
and calls the ambulances in. ⛔ **Nothing outside the scenarios assigns `MedicalResponse`, `StretcherToVehicle`, `FireResponse` or `WatchOrbit`**. The HQ's `FireService`
(`SupportCommandBehavior.cs:250`) gives a placed engine `Firefight` and never launches one, and the HQ's run leaves `WaitsForCasualty` unset (`EmergencyRunBehavior.cs:163`).
⇒ every scenario that shows those services orders them itself, and the showcase (CE-13352) cannot. ⭐ **One lane, one place:** `SupportCommandBehavior` / `IncidentScene`,
beside `OrderCordon` and `CallIn`. Cross-lane edits into behaviors' and aero's files are allowed; say them in each commit. ⛔ No new plays: the four exist and are proven.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13355** — medics and stretchers (links 4 + 5) | ⭐ an ambulance the HQ sends gets `WaitsForCasualty` on its run, and its crew gets `MedicalResponse` at the scene (§2: *HQ ->> Amb: MedicalResponse*); the crew stretcher the casualties they triaged to their own ambulance (`StretcherToVehicle`, §21.8); the run leaves when a casualty is aboard and goes to the hospital (§16c) | `ir-dispatch` extended (or a new `ir-incident-medics`) with NO authored medic, stretcher or wait: a casualty is treated, carried, aboard and admitted; `ir-medics-treat`, `ir-triage-transport` still pass |
| 2 | **CE-13356** — the fire service (links 1 + 2 + 3; ⭐ takes over CE-13315's open part: SD-12 and the fire-station fallback, behaviors being on the trench) | ⭐ a fire in the incident picture ⇒ the HQ raises `FireService` itself (SD-12); with no free engine it orders a **fire station** to launch one (`Emergency()`, as for ambulance and police, §21.4); the engine's commander gets **`FireResponse`** (rescue first, the 15 m stand, R-4459 / R-4460), ⛔ not `Firefight` | the blast-and-fire scenario with NO placed engine and NO authored play: the station launches, the engine stands 15 m off, the fire is knocked down; `ir-fire-response`, `ir-blast-fire` still pass |
| 3 | **CE-13357** — the helicopters (link 6) | ⭐ the police HQ sends its helicopter to `WatchOrbit` over the incident; a News station sends its helicopter when the incident opens (PD-1…PD-3); the air ambulance by C4 (a P1 and the hospital's road time over the threshold, or P1s outnumbering the ambulances) | `ir-helicopters` and `ir-air-ambulance` passing with the orbit, the route and the trigger NOT authored (or new variants that say so) |

⭐ Order: 1, 2, 3 (without 1 nobody is treated or moved; without 2 the building burns out; the scene works without 3). ⭐ Each row: rails red-proved, the parallel
checks (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`), the design §21 updated to the as-built. Report with the gate contract (CLAUDE.md) and the SMOKE row.
