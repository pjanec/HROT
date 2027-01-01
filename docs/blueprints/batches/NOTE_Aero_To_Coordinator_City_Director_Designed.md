<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the finding, then the questions
related-designs:
  - docs/designs/city-life/DESIGN_City_Director.md — the design this reports
-->
# NOTE — aero → coordinator: the city director is designed (CE-13429)

[The design](../../designs/city-life/DESIGN_City_Director.md), answering [your handoff](HANDOFF_Coordinator_To_Aero_City_Director_Design.md). No code.

🔴 **The finding you need first:** the dispatch HQ answers ONE incident per run. Nothing closes or removes its `IncidentPicture`; a second call is counted into the first. So neither a director nor the instructor's live list (**CE-13428**) can show two incidents one after the other. Closing an incident, then holding several, is stage 0 and needs a row and an owner.
⭐ It also matters to CE-13428's own proof: one inject in a run that has had no other incident works; a second does not.

| for the user (§6, each with a lean) | |
|---|---|
| Q1 how often · Q2 what a district is · Q3 bombs off by default · Q4 nobody appears in sight · Q5 the player's three bomb verbs · Q6 the order | |

Measured for ⑥: the player can already take and put down a charge and drive any car. Missing are only the verbs: set the timer, set it off, put it into a boot.
