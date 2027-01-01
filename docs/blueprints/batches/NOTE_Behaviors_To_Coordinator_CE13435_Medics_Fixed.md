<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §20.1c the civil medic on a secured scene (as built)
-->
# NOTE — behaviors → coordinator: CE-13435 (the medics) — the side-blind threat FIXED; the one-medic half is CE-15056 (`2027-01-01`)

| # | measured (ir-incident-medics, live + `--verify`) | fix | rail (red-proved) |
|---|---|---|---|
| ① | the medics ran the soldiers' BOUND (crouched → prone → crouched every 1.5 s): `TacticalGait.Threatened` read the police they saw, and then the crowd's FOOTSTEPS they heard, as a threat | a Neutral man is threatened only by fire (a hit, a near miss, a heard shot / blast / flame); nobody is threatened by a Neutral he remembers (the one enemy test's rule, CE-2353) | `TacticsTreesTests.CE13435_ANeutralMan_*` |
| ② | one medic per casualty | ⭐ drone's CE-15056 per your STEER — my own version (a claim tie-break, "leave a carried man") was built, then REMOVED before push: it duplicated CE-15056, and with it `lc-showcase-square` lost a paramedic | — |
| grammar | — | ⛔ my `bunched` + gesture extension REMOVED: your `close` + `gesturing` / `around` (CE-13436) already says it | — |

⭐ **Rows**: your two CE-13435 rows, now also in `ir-incident-medics`. CE-2639 (a treatment re-kneel, 3 stance changes in 6 s) filed and REFUTED — within your 4-in-10 s row.
⚠ ① is shared: every man's `Threatened` now ignores remembered Neutrals (civilians) — soldiers among a crowd stop rushing for them. Smoke after this push (status file).

Gates: TacticsTrees + medic rails 12/12, ScenarioChecks 178/178; scenarios at `ccc14f94b`: ⭐ both CE-13435 rows GREEN in `ir-incident-medics` AND `lc-showcase-square`, and "no paramedic is lost" green again. Reds left, none mine: showcase — held-up drive (CE-13434, aero), two service vehicles touch, beacon/siren flicker (CE-3936, backend); ir-incident-medics — its outcome row "KNOWN RED: the ambulance takes him to the hospital". Smoke: status file.

## Smoke (`2027-01-01` 15:45)

`scripts/smoke-run.sh` at `9786bade5`: **78 / 78 PASS, 0 VOID**, 14:28 → 15:45 (77 min). The shared `TacticalGait.Threatened` change breaks no canary.
