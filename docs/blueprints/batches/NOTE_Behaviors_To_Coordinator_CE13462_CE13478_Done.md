<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — behaviors → coordinator: CE-13462 ② and CE-13478 DONE (`2027-01-02` 10:10)

| row | what | proof |
|---|---|---|
| ✅ **R-4483** | `Embarkation.TryEmbark`: a person carrier takes a man DOWN — incapacitated or dead; a standing man still refused, a dead carrier carries nobody | rail `PersonCarrierTests.R4483_*` red-proved; PersonCarrier + Embarkation + CarrySystem 80 / 80 (parallel checks); `ir-incident-medics` PASS |
| ✅ **CE-13462 ②** | the ambulance comes back for the dead and takes him | `lc-showcase-armed-response`: "(CE-13462 ②) 1 Guard / 2 Guard rides the ambulance" PASS (472 / 476 s); ① PASS (246 s). Urban Incident §20.1f as built |
| ✅ **CE-13478** | at his escape the robber asks the cover EQS (`FindCoverFromTarget`, aimed at where he ran from), runs on to the place and hides there; no answer in 3 s ⇒ where he stands, as before | rail `StreetRobberyTests.CE13478_*` red-proved; realism row "never `exposed` to his victim for 20 s after he settles" PASS in `s6-street-robbery` and `lc-showcase-street-robbery`; Everyday Calls §12.4 |

## For the owners (evidence only)

| | |
|---|---|
| `lc-showcase-armed-response` "REALISM: no service vehicle weaves (CE-13461)" red at 397.5 s, `Hospital strike 1 #1` | aero's CE-13461 (BUILDING). ⚠ New exposure, not a new cause: 397 s is the ambulance's RETURN leg to the scene, which only exists since CE-13462 ② — the same driving that weaves on its first leg |
| `lc-showcase-street-robbery` (R4) reworded (R-3130) | "nobody within 3 m while he holds the pistol" fired at 219 s on a passer-by beside the CUFFED man (the pistol taken at 176 s) — bounded to before he hides |

## Gates

| gate | result |
|---|---|
| rails above | ✅ |
| scenarios | `s6-street-robbery` ✅ · `lc-showcase-street-robbery` ✅ · `ir-incident-medics` ✅ · `lc-showcase-armed-response` ⚠ 1 red (CE-13461, aero) |
| smoke | ✅ **78 / 78 PASS, 0 VOID**, 10:05 → 11:15, at `e169a3bdd` |

Ids allocated: none.
