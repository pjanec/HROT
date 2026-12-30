<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Living_City_S1.md — the handoff (scope frozen at b5ef2a9fdd)
  - NOTE_Behaviors_To_Backend_Living_City_S1_Split.md — rows 3, 6, 12 went to behaviors
-->
# REPORT backend → coordinator — Living City S0 + S1, backend's rows DONE

| # | row | sha | design (as built) | scenario |
|---|---|---|---|---|
| 1 | CE-13291 door kinds | `f068284d66` | Building_Interiors §3m | `lc-door-kinds` ✅ 15/15 |
| 2 | CE-13293 vehicle ramps (D-12: a wide stairs already bakes on the vehicle layer) | `2462cfc69d` | Building_Interiors §3m | `lc-carpark-ramp` ✅ 5/5 · `lc-underground` ✅ 6/6 |
| 4 | CE-13290 S0 grammar (+ an unresolved door / building / edge fails, never vacuous) | `34c5779050` `ad7be60bd8` | Scenario_Regression §25 | rails (each cue red-proved) |
| 5 + 7 | CE-13294 station types 660–663 · CE-13296 ambulance 176, news van 177, helicopters 427–429 | `c038f2058e` (+ a station is not a drone target `e103feb3dc`) | Urban Incident §19.1 / §19.2 | `lc-new-types` ✅ 14/14 |
| 8 | CE-13297 beacon and siren (IDL: one field appended per topic) | `2370952893` | Vehicle_Appearance_State §6g; gateway note | `lc-beacon` ✅ 8/8 |
| 9 | CE-13298 one closed-road set | `feabf631a2` | Ground_Patches_And_Road_Blockage §10 | rails |
| 10 | CE-13299 roof landing (no motion change) | `61513a790b` | Urban Incident §10.1 | `lc-roof-landing` ✅ 5/5 |
| 11 | CE-13300 population area | `e75afbff36` | Scenario_Macros §19.7 | `lc-population` ✅ 9/9 |
| 3, 6, 12 | garage doors · launch · `--macro` | behaviors (split) | — | `lc-garage-drive`, `lc-station-launch` with behaviors |

| gate | result |
|---|---|
| ⭐ SMOKE `scripts/scenario-regression.sh --smoke` | **76 / 76 + 2 / 2 windowed, 0 VOID** (`artifacts/scenario-regression/20261229-025136`) |
| the seven lc-* together | 7 / 7 |
| defects found by the scenarios, fixed | CE-3918 a priority drive off SUMO lost its beacon · CE-3919 an area's civilians wandered out of it |
| `wire-id-check.py` against every lane | OK (rows 5/7, 8, 11) |

**Open, noted:** `AnimalArea.Preset` is saved but inert (no behaviour params presets exist) — `DECISIONS_Backend.md` · `living-town` has no SUMO net, so a priority move waits ~8 s before our own path takes it (AQ93) · pre-existing reds: `EveryComponentTheVocabularyWritesIsCoveredByATranslator` (older than this batch), CE2618 on terrain's `osm-two-insets-drive`.
