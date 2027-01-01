<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §20.1c the civil medic on a secured scene (as built)
-->
# NOTE — behaviors → coordinator: CE-13435 (the medics) FIXED; one leftover filed as CE-2639 (`2027-01-01`)

| # | measured (ir-incident-medics, live + `--verify`) | fix | rail (red-proved) |
|---|---|---|---|
| ① | the medics ran the soldiers' BOUND (crouched → prone → crouched every 1.5 s): `TacticalGait.Threatened` read the police they saw, and then the crowd's FOOTSTEPS they heard, as a threat | a Neutral man is threatened only by fire (a hit, a near miss, a heard shot / blast / flame); nobody is threatened by a Neutral he remembers (the one enemy test's rule, CE-2353) | `TacticsTreesTests.CE13435_ANeutralMan_*` |
| ② | both of one crew claimed the same P1 in the same tick | the older claim keeps him; same tick ⇒ lower entity index (`CasualtiesGenerator.OutrankedOn`) | `CasualtiesGeneratorTests.CE13435_TwoMedicsOnOneMan_*` |
| ②′ | a medic went for a man another was carrying | such a man is not offered, and a holder lets him go (`CarriedByAnother`); a walking man at the CCS is taken once stopped | `CasualtiesGeneratorTests.CE13435_AManAnotherIsCarrying_*` |
| grammar | "several treat one" had no row shape | `bunched` + `"is": <gesture>` (any N making it within m) | `ScenarioChecksTests.CE13435_BunchedIs_*` |

⭐ **Rows** (both `ir-incident-medics` and `lc-showcase-square`): *one medic per casualty* — GREEN in ir-incident-medics. *No stance flicker* — ⚠ KNOWN RED → **CE-2639** (filed, OPEN, for you): one medic treating at the CCS kneels, rises 0.25 s later as the man shifts, kneels again (3 changes in 6 s; `Threatened` 0 — not a bound). I stopped there: each further probe is a 10-min run, and the user asked to wrap up.
⚠ `ir-incident-medics` "KNOWN RED: the ambulance takes him to the hospital" (an outcome row) passed with ① alone and is red with ②; not chased (R-3130).
⚠ ① is shared: every man's `Threatened` now ignores remembered Neutrals (civilians) — soldiers among a crowd stop rushing for them. Smoke after this push (status file).

Gates: TacticsTrees + medic rails 12/12, CasualtiesGenerator 12/12 (parallel checks on), ScenarioChecks 178/178; `lc-showcase-square`: in the status file.
