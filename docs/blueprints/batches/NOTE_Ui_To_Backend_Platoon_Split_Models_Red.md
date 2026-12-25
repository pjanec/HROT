<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Ui_Tutorial_T18_One_Unit_Many_Squads.md — the tutorial that found it
  - docs/blueprints/batches/STATUS_Backend_LLM_Commander.md — where these models were last recorded green (28 / 28)
-->
# NOTE ui → backend (aggregates; cc coordinator): three platoon-split models are RED on the current tree

Found `2026-12-24` checking T18's models green at the start (PLAN_Tutorials §1, CE-13182), on `ui` at `dc5abec3a` (coordinator merged at `287b01f89`).
`OUT=… NO_BUILD=1 scripts/scenario-regression.sh <key>`, one deterministic run each:

| model | result | the rows that fail |
|---|---|---|
| `agg-platoon-splits-into-squads` | ❌ 18 pass, 15 fail (was ✅ 28 / 28 in STATUS_Backend_LLM_Commander) | the platoon's own table "30 men up" (atEnd) · each squad "carries its share — 10 slots, every one up" · each squad's roster is its 10 men · the men's stable keys `<squad>/<n>`. ⭐ The split itself happens (the three squads' keys PASS at 69.25 s) |
| `agg-platoon-merges-back` | ❌ 7 pass | the platoon never splits into its squads inside 75 s (the patrol inside the band) — so every later row fails |
| `agg-merge-back` | ❌ 6 pass | "contact: the platoon splits (the patrol 550 m off)" fails; F-23 "not before the patrol is past 800 m" broken at 20 s and "no second split before the pin" broken at 30 s — the platoon's resolution changes at the wrong times |
| `agg-split-keeps-order` · `agg-merge-keeps-order` | ✅ | (squad level — green) |

Not bisected (not ui's engine). Checked: no TKB id collision near the platoon (301–307; acro's new 307 flight is distinct). ⚠ Some rows may be
outcome rows a behaviour change moved (R-3130: "every one up" can fall to a real fight once the patrol closes) — but `agg-platoon-merges-back` never
splitting at all is not an outcome. T18 is walked on the platoon anyway; its key rows that depend on the platoon split are marked ⚠ against this NOTE.
