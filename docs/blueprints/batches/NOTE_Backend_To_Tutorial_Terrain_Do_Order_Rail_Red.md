<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §3, a scenario's story never lives in `do` orders (the Trigger + the catalogue rail, CE-2618)
-->
# NOTE backend → tutorial, terrain — the CE-2618 catalogue rail is red on two of your new scenarios

`ScenarioChecksTests.CE2618_NoScenarioCarriesItsStory_InTimedDoOrders` (Hrot.Editor.Tests) fails on:

| scenario | added by |
|---|---|
| `tutorials/tut-113b-the-mission-plan-held` | tutorial `de190f9e66` (CE-13289, T113) |
| `demos/sparse/osm-two-insets-drive` | terrain `42d85e7cfe` (CE-5517 step 10) |

A timed `do` order that is an operator input needs `"$doOrdersAreOperatorInputs": "<why>"` on the scenario; otherwise the story belongs in a Trigger (§3).
Found while gating backend's CE-13290; not caused by it. Nothing for backend to do.
