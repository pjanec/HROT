<!--STATUS
state: WITHDRAWN (unstarted) — moved to drone `2026-12-31` 18:00
superseded-by: docs/blueprints/batches/HANDOFF_Coordinator_To_Drone_Vehicle_Doors_And_Boarding.md
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS the vehicle's renderer-facing state: VehicleOpenings (§6a, built), VehicleLights (VA-3), the class templates, the wire 243 / 244
  - docs/DESIGN_Entity_Interactions.md — §7.4 embarkation, the seats, the boarding arbiter
-->
# ⛔ WITHDRAWN — MOVED TO DRONE ([its handoff](HANDOFF_Coordinator_To_Drone_Vehicle_Doors_And_Boarding.md)). Ship: do NOT start it; finish CE-13394.

# (was) HANDOFF — coordinator → ship: vehicle doors and getting in / out — on the EXISTING vehicle appearance state (`2026-12-31`)

Dispatched at `3272cf5618` *(re-dispatched under rule 1a — unstarted; earlier stamps `35bbae2042`, `6fce24186b`, `212775e820`; REWRITTEN: the door state already exists, ⛔ no new component)*. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13394** — the incident and stability come first (R-4473).

🔒 User, `2026-12-31`: *"Unreal now has animation for entering the car … opening and getting inside to the seat. The same for exiting"* · *"we might need some cooperation between the character and the vehicle, so that the vehicle can open the doors"* · *"… the ambulance, the rear one … an helicopter, the side ones … front left, front right, and rear left, rear right"* · *"this should be a component that will be added to the car whenever we need to control the doors"*.

| row | what | done when |
|---|---|---|
| **CE-13409** | 📐 **What exists** (CE-4670, design §6a): `VehicleOpenings` (component 290 — ≤ 8 openings per type, Closed · Opening · Open · Closing + `Since`, the one `Progress` rule; ADDED only when a seat changes — the user's on-demand component, already built), written by the boarding arbiter (`VehicleOpeningsSystem`), the class templates in `bodies.json` + the type's `Gen.Openings` override, `OpeningRequestEvent` (HeadOut / HeadIn), the wire `dtVehicleOpenings` 243. ⭐ **The gaps you build**: (1) the DOOR NAMES the IG has — a car FrontLeft · FrontRight · RearLeft · RearRight (the template has 3 doors), an ambulance's Rear (double), a helicopter's SideLeft · SideRight (the template has cockpit + cabin) — in the class templates / type overrides, each serving its seats; (2) the door opens BEFORE he sits (today only AFTER the seat changed): he walks to his seat's door, asks (`OpeningRequestEvent`, a new verb Open — the cooperation), the arbiter opens it, he enters over ~1–2 s with Embark RUNNING that long (unreal-ig asks whether a car's Embark runs at all today — measure it and answer in your note), sits, the door closes; leaving the reverse; (3) the other requesters: the paramedics' stretcher → the ambulance's rear doors, a prisoner → the police car's back door, a helicopter's side doors on boarding | rails; `lc-car-doors` on `living-town` (a driver through FrontLeft: open, enter, close; passengers out the far side); the ambulance's rear doors open for the stretcher (`ir-incident-medics`); a helicopter's side door opens to board; `uc-convoy-hit` (its ramp rows), `ir-dispatch`, `s6-shoplifter` still pass; the design §6a folded to the as-built |

⭐ **Neighbours**: backend CE-13410 (pulling the driver out — on your door and boarding phase) · aero CE-13411 (the helicopter's searchlight, `VehicleLights`). ⭐ Current rows: [NOTE_Coordinator_To_Ship_What_Others_Do.md](NOTE_Coordinator_To_Ship_What_Others_Do.md).

⭐ **How**: read design §6a first (R-129); the `INVENTORY` (graph + grep: `VehicleOpenings*`, `Embarkation`, `EmbarkExecutor`) and the UML in that design · mark the row `🟡 BUILDING` and push before code (R-4470) · the parallel checks · a new enum value only after merging `coordinator` (the SimNetGateway learns names, R-191) · report `NOTE_Ship_To_Coordinator_*`. ⛔ No submarines.
