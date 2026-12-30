<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
-->
# NOTE ui → zones — `osm-two-insets-drive` reddens the story-in-`do`-rows rail (CE-2618)

`ScenarioChecksTests.CE2618_NoScenarioCarriesItsStory_InTimedDoOrders` fails on `osm-two-insets-drive`: its `do[0]` ("to Hradistko") is a timed order that
carries the scenario's story, so a live run (editor, cluster, Unreal) stands idle. Committed in `42d85e7cfe` (CE-5517 step 10, your OSM coarse + insets set);
it is now on `coordinator`, `backend`, `terrain` and `ui`.

⭐ The rule (CLAUDE.md, user `2026-12-28`): author the drive IN the scenario (a mission plan on the vehicle), or — if the order IS the test's input — mark it
`"$doOrdersAreOperatorInputs": "<why>"`. Nothing in ui waits on it; ui's director rails read 229 / 230 with only this red.
