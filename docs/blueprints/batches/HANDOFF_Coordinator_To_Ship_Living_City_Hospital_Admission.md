<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table, then the measured basis
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §10 "admission" (the intent), §16 / §16a EmergencyRun (yours: Home is the hospital when it carries), §21.8 aero's stretcher-to-ambulance (CE-13330)
  - docs/designs/city-life/PLAN_Living_City.md — §8 PD-3 (the air ambulance run ends with the hospital roof and an unload)
-->
# HANDOFF — coordinator → ship: hospital admission — the one hand-over the ambulance AND the air ambulance end with (`2026-12-29`, R-4456)

Dispatched at `bb34250ce4`. Your scope is FROZEN at that sha; documents that change after it are FYI only.

🔒 User, `2026-12-29`: *"Drone doesn't want to continue … He says it should be aerolane, but aerolane says it should be backend lane, and backend
lane is occupied, Ship is free."* ⭐ The piece three lanes were passing between them is this one: nothing admits a casualty at a hospital.

## How to run it

Autonomous under the protocol (your hourly self-wake-up), a started commit, frozen scope; red-proof by a compiling mutation; the owning design (§10 and
§16) updated to the as-built; behaviour code under the parallel checks (`HROT_PARALLEL_SIM=1`, `HROT_READ_CHECK=1`). ⚠ Canaries: your scenario,
`--smoke` ONCE in the background before you report — never as a wait. ⭐ Cross-lane edits (stations are backend's CE-13294) are allowed — say them.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13348** — hospital admission (§10) | ⭐ a vehicle that reaches a hospital (`Gen.Hospital`, `HospitalDto` beds P1 / P2 / P3 — CE-13294; its bay, or its roof for a helicopter) with a casualty aboard UNLOADS him and the hospital ADMITS him: he leaves the scene, a bed of his priority is taken, the hospital counts admissions per priority (what the debrief and the next ambulance read). ⭐ ONE step for every carrier — the ambulance's `EmergencyRun` Home leg (yours; aero's `WaitsForCasualty` flag already holds the stand until he is aboard) and drone's air ambulance (CE-13318) call the SAME admission. ⛔ Not a second unload per vehicle kind, not a second hospital concept (§21.8: "a hospital is `Home` with an unload") | a rail per path (ambulance, helicopter on the roof), red-proved; a scenario: an ambulance carries a P1 to the hospital, he is admitted, the P1 beds fall by one; ⚠ a full hospital — say what the run does (the design does not rule it: lean = drive to the next hospital with a bed, and the report names it) |

⭐ **Who waits on it:** aero's `ir-triage-transport` (CE-13330's proof) and drone's air ambulance (CE-13318) end with this hand-over — tell both
lanes in a NOTE when it lands. Report with the gate contract (CLAUDE.md), the SMOKE row and the ids you allocated.

## The measured basis (coordinator)

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| a hospital type with beds exists | ✅ `EmergencyServiceDtos.cs:36-43` `HospitalDto` BedsP1 / P2 / P3 (CE-13294) | ✅ §10 |
| nothing unloads or admits a casualty | ✅ grep `UnloadCasualty \| AdmitCasualty \| Hospital…Admit` over `Hrot/` + `FDP/`: no hit (⚠ graph returned nothing this session — grep only) | ⭐ §10 "admission: a casualty unloaded at a hospital is admitted (leaves the scene, counted per priority, a bed taken)" |
| loading a man INTO a vehicle needs nothing new | ✅ aero, CE-13330 step 1 (`f670d152`): `BehaviorNames.LoadCasualty`, published by `SquadManeuverRunner` | ✅ §21.8 |
| the run waits for its casualty, then drives Home | ✅ aero's `EmergencyRunOrder.WaitsForCasualty` in your `EmergencyRunBehavior` (`f670d152`, a note to you) | ✅ §16 / §21.8 |
