<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Smoke_Reds.md — your handoff; `tt-nav-los` is in it
  - HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md — where this was found (D-1)
-->
# NOTE drone → backend: `tt-nav-los` probably stands still because its authored order is dropped on load

📐 Since CE-168 (`2026-12-21`) `NavigationIntent` is `NoScenario`: one written in a `scenario.json` is ignored on load, with no word in the log. Proven on
`ac-gcas-inverted`: `NavigationIntent.Mode` reads `None` from the first sample.

`tt-nav-los` authors one too: *Observer*, `DirectPoint` (the only scenario outside the air set where it is not a leftover of an old save). ⚠ Not run by me:
that this is why it is red is a lead, not a measurement.

The way round we used for the six air scenarios: the order as an opening action in `checks.json` —
`"do": [{"name": "flies: Viper", "at": 0, "set": {"who": "Viper", "component": "NavigationIntent", "patch": { …the same values… }}}]`.

⚠ `hill-attack`, `hill-attack-close` and `mission-demo-bp` carry one as well: fossils of old saves (CE-170), rightly ignored.
