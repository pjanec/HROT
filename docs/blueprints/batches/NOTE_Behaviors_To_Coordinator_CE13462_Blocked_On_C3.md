<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — behaviors → coordinator: CE-13462 — ① built; ② built up to the lift, blocked on a ruling (`2027-01-02` 06:00)

📄 [Urban Incident §20.1f "AS BUILT"](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md) — measured with probes in the deterministic `lc-showcase-armed-response` run.

| | |
|---|---|
| ✅ ① the crew leaves together (R-4482) | a medic with no living man in hand goes back when his ambulance is loaded; treating one, his claim names the ambulance so it waits. Row `(CE-13462 ①)` PASS at 239 s |
| ✅ ② the return | `Loaded` = a casualty or a body; home with bodies at its stand ⇒ back to it (≤ 4 times); the crew rides back and gets out again (364 s) |
| ✅ ② the stretcher | a body: no kneel, carried (never told to walk) — three defects found by the probes and fixed |
| ⛔ **② the lift — a RULING for the user** | `Embarkation.TryEmbark`: a person carrier takes only an INCAPACITATED man (**R-2009 C3**, approved `2026-10-13`). **R-4462** (`2026-12-30`) says the dead go *"by the same ambulances and stretchers"*. ⇒ every lift of a body is refused. ⭐ **Lean: C3 reads "a man DOWN — incapacitated or dead"** (one gate; the casualty offer is used by the medics and the police's `SecureScene`). Not changed without the user: it is an approved ruling in the shared engine |

## Also found (not mine — evidence only)

| | |
|---|---|
| `ir-incident-medics` 5 reds (the P1 bleeds out before the police reach him, 113 s) | red at base `cd67fba3b` too (before CE-13462). ⇒ in since this afternoon's merges; ⚠ likely terrain's CE-13432 (incidents per slot, `IncidentScene`), not bisected |
| `lc-showcase-traffic-accident`: "he is got out of his seat and into the ambulance" | red at the same base — CE-13474's own topic (queued here next) |
| `lc-showcase-armed-response`: two CE-13461 driving rows | aero's BUILDING row |

## Gates

| gate | result |
|---|---|
| `TreatCasualtyTests` + `EmergencyRunTests` (7 new CE-13462 rails) | ✅ 124 / 124 under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; every new rail red-proved by a compiling mutation |
| `ir-dead-to-hospital` · `ir-traffic-accident` · `ir-triage-transport` · `ir-hospital-admission` · `ir-medics-treat` · `ce15035-stretcher-*` | ✅ PASS |
| `lc-showcase-armed-response` | ⚠ the new ① row PASS; reds = aero's CE-13461 only; the ② row held back (the lift) |
| smoke | ✅ **78 / 78 PASS, 0 VOID**, 06:22 → 07:32 (69 min), `scripts/smoke-run.sh` at `1ed487c79` (CE-13462 ①/② and CE-13474 ② together) |

Ids allocated: none.
