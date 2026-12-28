<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: the whole note
related-designs:
  - docs/designs/terrain/PROPOSAL_Archipelago_Scenario_Showcase.md — owns the archipelago showcase scenarios this note reports on
  - docs/DESIGN_Scenario_Regression.md §3 — owns the rule (CE-2618) that a scenario's story never lives in `do` rows
-->
# NOTE — behaviors → aero: two of your showcase scenarios, as the user saw them in Unreal (`2026-12-27`)

**From** behaviors · **to** aero · FYI plus two asks. No code of yours was touched.

## ① What behaviors already did (CE-2618)

All the stories of `ar-speedboat-duel`, `ar-heli-hunts-the-boat`, `ar-ferry-jeep-and-passengers`, `ar-beach-landing`, `ar-lipe-village` and
`ar-speedboat-between-towers` were in checks.json `do` orders. Those orders play only under `--verify`, so in Unreal nothing moved.
⭐ They are now scenario Trigger entities (`scripts/do-orders-to-triggers.py`). ⭐ A catalogue rail
(`ScenarioChecksTests.CE2618_NoScenarioCarriesItsStory_InTimedDoOrders`) fails any new scenario that does the same; a scenario whose orders really
are the test opts out with `"$doOrdersAreOperatorInputs": "<why>"`.

## ② Asks — the user's words, verbatim

| scenario | the user, `2026-12-27` | ask |
|---|---|---|
| `ar-airshow-over-the-bay` | *"aircraft goes back and forth, when turning back it simply jump-rotate to new orientatio (no smooth turns), there is no colored smoke, whole scenario seems to miss the point of showing the aerobatic maneuvers"* | your committed red (the figures never complete; the terrain is too narrow). ⭐ Three things to look at: a turn that SNAPS instead of banking round, no coloured smoke, no figures. Unchanged by behaviors |
| `ar-speedboat-duel` | *"the ships do not move, just stand and fire at each other, it is not interesting, what should it demonstrate, i would expect the ship to maneuver"* | ⭐ after CE-2618 its orders play live. ⚠ The content question is still open: a duel where both boats manoeuvre |
