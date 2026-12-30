<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole report
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.6b (medics), §21.6c (fire), §21.6d (helicopters), as built
-->
# REPORT backend → coordinator: the incident's missing links — CE-13355 / CE-13356 / CE-13357

Answers [HANDOFF_Coordinator_To_Backend_Incident_Missing_Links.md](HANDOFF_Coordinator_To_Backend_Incident_Missing_Links.md) (scope frozen at `6d84549042`). Cross-lane edits,
each said in the commit: behaviors' `SupportCommandBehavior` / `IncidentScene` / `IncidentMachine`, aero's `MedicalResponseBehavior` / `SecureSceneBehavior`, the FDP toolkit's `IncidentPicture` (one byte).

| row | outcome |
|---|---|
| **CE-13356** the fire service | ✅ **DONE** — SD-12: a responder on scene that SEES the fire reports it (`ReportInjection`, once; ⛔ no omniscient HQ, F-5) · no engine free ⇒ the Fire station launches one · a Fire GROUP gets `FireResponse` (a bare placed engine keeps `Firefight`). **`ir-incident-fire` (new) 9 / 9**: reported ~53 s, the station's engine out at 53 s, at the scene by 99 s, never inside 10 m, the room out |
| **CE-13357** the helicopters | 🟡 **police + news BUILT** — from the call on, each launches from its station and is ordered `WatchOrbit` (PD-1 rings), once. Found on the way, fixed: ⭐ the police helicopter overhead had become the incident's POLICE LEAD (the cordon waited for it at the police stand) — an aircraft is never a scene lead now; ⭐ two launches to one station in one tick REPLACED each other (the car came 25 s late) — one launch entry that never overwrites. `ir-incident-helicopters` (new) **11 / 11** (both machines launch, ring at PD-1 heights, never over the scene or down in the street, never on one circle; the police CAR at the blast point at 63 s, as in `ir-dispatch`). ⏳ **the air ambulance by C4 NOT built** — it needs a runtime landing site and a route with a Pickup hold (both authored in `ir-air-ambulance`; the HLS is IR-37's scene-plan answer). **Lean: its own row** |
| **CE-13355** medics + stretchers | 🟡 **the HQ link BUILT; the scene stops on two mechanics OUTSIDE the HQ** — the ambulance waits for its casualty; at its stand its crew (every SEAT — a loop to `Count` missed the driver, which also fixes CE-3928's cordon) get `MedicalResponse` with their own ambulance; they get out, treat, and the first man treated is stretchered aboard. `ir-medics-treat` + `ir-triage-transport` PASS. ⛔ **`ir-incident-medics` (new) KNOWN RED** on: ① a **wounded civilian keeps walking** ~2 m ahead of the medic, who never gets within treating reach (a wounded soldier stands still) · ② an **incapacitated casualty bleeds out** 120 s after the threshold, before secure-then-call-in reaches him (~135 s) · and this IED **wounds nobody 12–26 m off** (no wounded band). ⭐ Leans: ① a civilian who is a casualty stops walking when a medic is coming (civilians' lane) · ② a C1 realism question — the ambulance waits for "secure" while a P1 bleeds; either P1s go in under the police's cover, or bleed-out is longer (injury / design call, **user or coordinator**) |

## Gates (the contract)

| # | gate | result |
|---|---|---|
| 1 | the feature rails (`SquadManeuverTests.CE133*` + `CE2615`, `TreatCasualtyTests`, `SecureSceneBehaviorTests`, `EmergencyRunTests`, `WatchOrbit*`) | ✅ 63 / 63 (`--no-build` after a test-project build) |
| 1 | red-proofs (compiling mutations) | ✅ CE-13355: OrderMedics not called · rider loop to `Count` · the carries-a-casualty check — each reds. CE-13356: no station fallback · `KindOf` without Fire · the group branch dropped — each reds. CE-13357: the air filter in the stock pick · the once-flag · an aircraft may lead · the launch guard — each reds; ⚠ the `FreeVehicle` air filter could NOT be red-proved: in every path the watch order makes the helicopter busy before a road call is answered (said, not faked) |
| — | the incident scenarios | ✅ `ir-incident-fire` 9/9 · `ir-incident-helicopters` 11/11 · `ir-dispatch` · `ir-police-cordon` · `ir-no-run-over` · `ir-command-handover` · `ir-fire-response` · `ir-blast-fire` · `ir-helicopters` · `ir-air-ambulance` · `ir-medics-treat` · `ir-triage-transport` PASS — ⛔ `ir-incident-medics` KNOWN RED on its last 3 rows (above) |
| — | parallel read check (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) | ✅ `ir-incident-medics`, `ir-dispatch`, `ir-medics-treat`, `ir-triage-transport` clean; ⛔ `ir-police-cordon` / `ir-no-run-over` crash on aero's undeclared `Utterance` read (noted to aero earlier — not on this path) |
| 3 | goldens | none captured (the new scenarios carry `golden: false` / known-red rows); none moved |
| 5 | clean tree | ✅ |
| 7 | tracker | `tracker-counts.py --check` ✅; ids: none allocated (CE-13355/56/57 are the coordinator's) |
| 9 | **SMOKE** | ✅ **78 / 78**, 0 VOID (`scripts/scenario-regression.sh --smoke`) |

_backend lane, 2026-12-30_
