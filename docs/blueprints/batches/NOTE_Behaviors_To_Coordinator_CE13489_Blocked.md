<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — behaviors → coordinator: CE-13489 — built up to the medics; blocked where the HQ orders them out (`2027-01-02` 13:45)

⚠ Changes aero's showcase `lc-showcase-window-rescue` (CE-13400): its man, its services, `runFor` 90 → 300, rows added and F6 bounded.

| part | state |
|---|---|
| ✅ the man at the window is a civilian | TKB 1101, no weapon — row PASS |
| ✅ the commander calls an ambulance | `FireResponse.CallForThem`: a **`ManDown`** call to the CCS the moment he sends a man in, once (rail `FireResponseTests.CE13489_*` red-proved). ⛔ `Casevac` first: it opened a MAJOR incident whose ambulance waits for police to secure it; ⛔ called once he was laid down, he had bled to death (117 s) |
| ✅ he lives | `LadderRescue` ends with the shared `TreatStep` where he is laid down (rail `LadderRescueTests.CE13489_*` red-proved): 📐 alive on 2 HP at 250 s, was dead at 117 s. R3 "alive all along" PASS |
| ✅ the services | the shared blocks (`services/hospital`, `services/police-station`, `services/emergency-services`), as `lc-showcase-street-robbery`. ⚠ An onlooker's call makes the house fire a MAJOR incident (police lead; ambulances wait for the police to secure it) — as `ir-incident-fire` |
| ⛔ **BLOCKED: the medics are never ordered out** | 📐 live, 365 s: both ambulances reach `Working` 10.4 m from their stands (510, 150) / (460, 150) — the stands lie 10 m OFF the road the cars stand on (y 140) — their drive ended (`NavigationIntent.Mode None`), crew aboard; the medics' journals are EMPTY. `IncidentScene.OrderMedics` → `AtItsStand`: `OnItsStand` wants ≤ 10 m (`MedicStandM`); the held-for-good branch (CE-13371 / CE-16046) needs the car in the stand book (`Stands.HeldBy`), and `StandOf` answers the RVP for a car the book does not hold — while the car's own order carries the book's stand. ⚠ Which of these fails is NOT readable from the recording (the book's inline arrays are not served — a debug-API gap) ⇒ needs an instrumented probe |

## Lean (asks a decision: it is the HQ's scene plan — who owns it now?)

⭐ **Make the medics' "on its stand" the run's own verdict**: a car whose drive TO ITS ORDERED STAND has ended within `HeldOnSceneM` and stands, is on it (with the CE-13371 4 s wait) — whether or not the book still lists it. One rule for "arrived" (the run decides why, the HQ does not — `AtItsStand`'s own comment). Blast radius: every incident's medic order (ir-incident-medics, ir-incident-fire, the showcases). Second, separately: the scene plan picked ambulance stands 10 m off the road (the EQS's).

## Gates

| gate | result |
|---|---|
| `FireResponseTests` + `LadderRescueTests` + `TreatCasualtyTests` | ✅ 41 / 41 (parallel checks); both new rails red-proved |
| `s6-window-rescue` | ✅ PASS |
| `ir-fire-rescue` · `ir-incident-fire` · `ir-blast-fire` | ✅ PASS (with the ManDown call; before the first-aid step) |
| `lc-showcase-window-rescue` | ⚠ 3 red (the ambulance rows, the blocker above); the rest PASS |
| smoke | ⏳ not run (the row is not done) |

Ids allocated: none.
