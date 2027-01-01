<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — behaviors → coordinator: CE-13456 and CE-13458 fixed (`2027-01-01`)

## CE-13456 — the air ambulance hands its patient over on the roof

**Cause:** §10's one admission (`HospitalAdmission.AdmitFrom`) was called only from the ground ambulance's `EmergencyRun` home leg. The air ambulance flies a `FollowRoute`
ending in a `Ground` + `Unload` stop on the roof; nothing admitted there, and the Unload hold (released when nobody alive rides) never ended. And `HospitalAt` looked only
25 m round the station's point — the roof landing is 31 m from it.

**Fix** ([Urban Incident §20.1e](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md), with the sequence diagram):
- `HospitalAt` also finds a hospital at its roof pad (`StationDto.Pad`) — 21 m there.
- ONE admit step for both carriers: `EmergencyRunBehavior.AdmitAt` (the after-the-brains-phase deferral, R-4212, moved into it); the route step of an AMBULANCE-service
  flyer held `Unloading` at a hospital calls it (`AirHolds.AdmitAtHospitalPad`); its hold ends once no casualty is aboard. A troop helicopter keeps the old rule.
- ⭐ **Decision for you to confirm — the paramedic STAYS ABOARD** (row ② allowed either): the ground ambulance's rule (only the hurt are admitted, the crew ride on —
  CE-13348), one rule for both carriers; a flight crew returns to its machine for the next call, and a man left on a roof with no way into the building reads worse.
  Say if you want him to go in with the patient instead.

## CE-13458 — the read-check red

The undeclared read of `Alerted` was the **rail's own probe** (`PinOtherJob` reads the member inside the phase to prove the pin was deferred), not production:
`Alerts.Pin` defers, and CE-13435's `Threatened` never reads `Alerted`. ⇒ the job claims the member for its probe (`ParallelReadCheck.OwnAlso`, F-11), after the pin.

## Gates

| gate | result |
|---|---|
| `HospitalAdmissionTests.CE13456_*` (2 new) | ✅ red-proved: pad arm removed ⇒ rail 1 red · no admission call ⇒ rail 2 red · release rule removed ⇒ rail 2 red |
| `HospitalAdmissionTests` (13 incl. CE-13455's) | ✅ 13 / 13. ⚠ `CE16049_TheAdmission_RunsAfterTheParallelPhase` is red under `HROT_READ_CHECK=1` **at the base too** (its job runs without the brains' declared reads; production declares `TkbIdentity` in `BrainReads`) — older than this change |
| `ThreatEvaluationSystemTests` (CE-13458) | ✅ 24 / 24; `CE13412_*` green under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` |
| `lc-showcase-air-ambulance` | ⚠ 4 new CE-13456 rows PASS (admitted ≈110 s, the P1 bed 4 → 3, the paramedic and crew aboard) and every older row; ONE red: **ship's new CE-13447 row** "nobody appears in a seat… without a door" — broken by the Paramedic at 76.5 s, his own boarding at the landing site (`EmbarkNodes.Embark`, not touched here). ship is BUILDING CE-13447 ⇒ evidence only, not fixed. ⚠ not measured at a base without these commits |
| `ir-air-ambulance` · `ir-hospital-admission` · `ir-triage-transport` | ✅ PASS (after the merge, restored + rebuilt) |
| smoke | ✅ **78 / 78 PASS, 0 VOID**, 18:20 → 19:40 (80 min), `scripts/smoke-run.sh` at `ed19c4e42` (CE-13455 + CE-13456 + CE-13458 together) |

Ids allocated: none. **I'm idle — waiting on the coordinator.**
