<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §11 MD-1…MD-4 (R-4456)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §3.2 the medic, §20 the measurement, §20.1 the shared treating step, §23.4 the air ambulance's StretcherToVehicle
  - docs/blueprints/batches/STEER_Coordinator_To_Drone_CE15035_Before_The_Flight_Reds.md — CE-15035, which row 3 waits on
-->
# HANDOFF — coordinator → aero: Living City S4's medics, in parallel (`2026-12-29`, R-4456)

Dispatched at `<DISPATCH>`. 🔒 User, `2026-12-29`: *"Chexk lanes some are idle , many just running canaries and doing nothing, slowing down the progress"*.
Your cordon is done (CE-13319, CE-13320, CE-14040) — thank you.

**What it is:** the paramedics at a scene — they search, triage, kneel and treat (Unreal's kneel-and-treat clips play on HROT's `Treating` gesture), and later
stretcher the worst to the ambulance. Started by a Trigger now; behaviors' dispatch HQ (CE-13315) orders it later. ⭐ Every piece reuses: `Treating`
(CE-13308), revive / Stabilise (Injury §9), `CasualtyCare`, the two-man stretcher, `LoadCasualty`, drone's `StretcherToVehicle`.

## How to run it

As for your cordon batch — autonomous under the protocol, frozen scope, a started commit, design first (Urban Incident §20.1 becomes the as-built, with its
diagrams), the parallel checks, `living-town`, realism rows first. Defaults: [PLAN_Living_City §11](../../designs/city-life/PLAN_Living_City.md) MD-1…MD-4.
⚠ **Canaries:** your own scenarios while building; `--smoke` ONCE, in the BACKGROUND, before you report — never between rows, never as a wait.

## The rows

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13328** | `TreatCasualty` (MD-1) and the squad medic using it (MD-3) | a rail per step, red-proved; the squad medic treats before he carries |
| 2 | **CE-13329** | `MedicalResponse` search → triage → treat (MD-2) | `ir-medics-treat` |
| 3 | **CE-13330** | stretcher to the ambulance and the hand-over at the hospital (MD-4) — ⏳ waits on CE-15035 (drone); build rows 1–2 first | `ir-triage-transport` |

## The scenarios — on `living-town`

| scenario | expect rows (realism first) |
|---|---|
| `ir-medics-treat` | two paramedics reach `@Scene` · ⭐ the incapacitated are treated first, then the wounded, nearest first · the dead are passed by · ⭐ each medic crouches beside his casualty with `Treating` for the treatment time · every treated casualty is Stabilised · no medic walks within 15 m of a fire |
| `ir-triage-transport` | the worst casualty is stretchered by two medics to the ambulance · its rear doors open, he is loaded, they shut · it drives to the hospital with priority (ship's `EmergencyRun`) · he is unloaded there |
