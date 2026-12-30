<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §12 FR-1…FR-5 (R-4456)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §11 C1–C8 (the coordination rules), §12 the fire role, §16a your EmergencyRun
  - docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md — the built Firefight / Extinguish / callout (CE-2615) this play orders
-->
# HANDOFF — coordinator → ship: Living City S4's fire response, in parallel (`2026-12-29`, R-4456)

Dispatched at `ce0bd161b4`. 🔒 User, `2026-12-29`: *"Merge lanes, ship is idle"*. Your emergency run is done (CE-13324 / CE-13325) — thank you.

**What it is:** the fire service at an incident — rescue first, carry casualties out of the fire's danger, water where it saves most — as a `FireResponse` play
that ORDERS the firefighting already built (CE-2615's `Firefight` / `Extinguish`, backend's `FindEngineStand`, your `EmergencyRun` to get there). Started by a
Trigger now; behaviors' dispatch HQ (CE-13315) orders it later.

## How to run it

As for your emergency-run batch — autonomous under the protocol, frozen scope, a started commit, design first (Urban Incident gets a section with its diagrams),
the parallel checks, `living-town`, realism rows first. Cross-lane edits into behaviors' fire code are allowed and named. Defaults:
[PLAN_Living_City §12](../../designs/city-life/PLAN_Living_City.md) FR-1…FR-5. ⚠ Canaries: your own scenarios per row; `--smoke` ONCE, in the background,
before you report — never as a wait.

## The rows

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13331** | `FireResponse` (FR-1, FR-4, FR-5): the engine to `FindEngineStand`, crews out, the water order | `ir-blast-fire` (the response half) |
| 2 | **CE-13332** | rescue first and carry from danger (FR-2, FR-3) | `ir-fire-rescue` |

## The scenarios — on `living-town`

| scenario | expect rows (realism first) |
|---|---|
| `ir-blast-fire` (response half) | the engine stops on its stand (never over a lying man, never on the ambulance lane) · ⭐ water goes first on the burning room nearest a casualty · the fire is out room by room |
| `ir-fire-rescue` | a casualty lies inside a burning room · ⭐ a fire crew goes in before the scene is declared Working and carries him to the CCS · ⭐ no medic enters the fire's danger radius · a casualty within 15 m of a fire is carried out by firefighters |
