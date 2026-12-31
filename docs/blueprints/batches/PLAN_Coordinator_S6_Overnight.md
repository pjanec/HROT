<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: §1 who takes what, in what order · §2 how each row is done
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6: the calls (§3), the shared pieces (§4), the risks (§5), the order (§6), the human player (§8)
  - docs/blueprints/batches/PLAN_Coordinator_Incident_Finish.md — the incident finish: it comes FIRST for every lane still on a piece of it
-->
# PLAN — coordinator → ship, aero, ui, terrain, drone, tutorial: LIVING CITY S6, OVERNIGHT (`2026-12-31`)

🔒 User, `2026-12-31`: *"And what happened to the S6? If the incident combined scenario, the tutorial lane is working on, is done and working and passing, feel free
to continue with the other things overnight."*

⭐ **The incident finish ([plan](PLAN_Coordinator_Incident_Finish.md)) comes first** — a lane still on a piece of it finishes that piece, then takes its row
here. ⭐ Each row is a tracker row (R-4470): mark it `🟡 BUILDING <date> (<lane>)` and push before the first line of code; `scripts/who-has.sh` before
touching anything outside it. ⭐ Step 1 of every row: design the details in the S6 design (an `INVENTORY`, the UML for what is built — a frame-handoff, the
receiver designs) and measure the row's risk if it has one. ⛔ No lane touches submarines. ⛔ Develop on minimal data (`living-town` or a new small terrain).

⭐ **Each lane's rows are also in a handoff ADDRESSED TO IT** (`HANDOFF_Coordinator_To_<Lane>_S6_*.md`) so its self-wake-up finds them (user, `2026-12-31`).

## 1. Who takes what, in what order

| row | what (S6 design §) | lane | starts | ⚠ collision note |
|---|---|---|---|---|
| **CE-13372** | **NOTICING — the civilians' side** (§4 row 1): cues per situation (sound / sight / a close act), a civilian who notices may call after a delay, the caller reports only what he perceived; the blast becomes one cue among many | **ship** | now (idle) | `CivilianBehavior` (the witness), `EmergencyDispatch` |
| **CE-13373** | **NOTICING — the HQ's side**: several calls about one thing join ONE incident; a patrolling policeman notices by the same piece and reports it himself | **ship** | after CE-13372 AND tutorial's CE-13371 has merged | `SupportCommandBehavior` / `IncidentScene` / `IncidentPicture` — tutorial is in them for CE-13371 |
| **CE-13374** | **risk 1 + E2 the window rescue by ladder**: can a ladder raised at runtime be climbed (`LadderLinks` are baked at load)? then the rescue play — raise, climb, in, out, down — over the existing ladders and `FireResponse` (rescue first) | **aero** | now (its incident pieces are built) | `LadderLinks`, the ladder entity, `FireResponseBehavior` — ⛔ not `FireDousing.cs` (tutorial's CE-18120) |
| **CE-13375** | **the ARREST** (§4): cover · the order · `Surrender` · `Custody` · escort to the car · the back seat · the drive to the police station · the hand-over; + **E9 the shoplifter** (its smallest user) | **ui** | now (idle) | `Custody`, `SurrenderBehavior`, police car seats |
| **CE-13376** | **risk 2 + E7 the crowd panic**: do 300 civilians fleeing through one 3 m gate queue and press (SimHost persons move by `HumanGait`; dtCrowd was Stride-only)? then a small walled square / stadium terrain and the panic as a standing situation (R-4467: no response needed) | **terrain** | now (idle) | civilian movement / avoidance, a new small terrain |
| **CE-13377** | **risks 4, 6, 7 — measure only**: civilians fighting each other (melee civilian vs civilian) · do civilians already react to a visible weapon · which acts can a possessed body do (fire, take a parked car, melee, the incendiary) and do civilians react to them as to an AI man | **drone** | after it closes CE-13364 | probes only — a NOTE with the measurements; no code |
| **CE-13378** | **E3 the street fight + "a patrol sees it"** (§3): anger boils over, onlookers film, a witness calls or a passing patrol stops, the arrest | **drone** | after CE-13375 (the arrest) and CE-13377 | `CivilianBehavior` (the fight), the patrol |
| **CE-13379** | **E5 a dog attacking people + E6 an escaped buffalo** (§3): a stray's attack, the police play against an animal; a BUFFALO species (Unreal has the model) | **tutorial** | after the showcase passes 21 / 21 and CE-13352 is closed | `AnimalBehavior`, `AnimalTkbCatalog` |

⭐ After these: E15 / E16 armed crime (on the arrest and the police use of force), E17 the traffic stop, E18 background crimes, the human player's crime
acts (§8) — the coordinator dispatches them as lanes finish. ⭐ `backend` (the window duel) and `behaviors` (TrenchDefend) keep their own work.

## 2. How each row is done

| | |
|---|---|
| a scenario per situation, its `description` (What / Judge) and `checks.json` realism rows (R-4277, R-3130) | ⛔ an outcome is never the pass |
| gated only at the incident / situation (the S6 design §4, R-4466's scope rule): a behaviour starts from the situation's own objects, never from "someone is hurt / angry" | ⭐ a rail per gate with no situation ⇒ nothing happens |
| the parallel checks (`HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`) on every new behaviour; the S6 design updated to the as-built | — |
| a `NOTE_<Lane>_To_Coordinator_*` per finished row, with the gate contract (CLAUDE.md) and the SMOKE row once at the end of the lane's rows | ⛔ never to another lane |
