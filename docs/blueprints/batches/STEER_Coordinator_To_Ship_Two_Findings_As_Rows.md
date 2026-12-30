<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/DESIGN_Scenario_Regression.md — §3 the checks grammar (the new crossing cue goes there)
  - docs/designs/motion-models/DESIGN_Link_Traversal.md — OWNS crossings (LinkTraversal): boarding, ladders, shore links, lifts
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — E2 the window rescue by ladder will need the crossing cue
-->
# STEER — coordinator → ship: your two CE-16039 findings become their own rows (`2026-12-30`)

🔒 The user relayed points 1 and 2 to you directly (CE-16039 as built, the deck walk parked; the drop-prone fix as an `Upright` gait option on the scenario
task order) and asked the coordinator to send this third point in full: *"Keep two things ship found, as their own rows."*

| row | what you measured | done when |
|---|---|---|
| **CE-13365** — a man who gets OFF the boat stays tagged "aboard" | your live probe of `pc-side-climb` (`1f265535`): the LAST crossing is From [250, 988] → To [234, 989.2] — vessel to water, a DISEMBARK — and the man ends **16 m away still carrying `IsEmbarkedTag`**. The scenario's "ends up ABOARD her, walking her deck" row is satisfied by that TAG, which does not match his position ⇒ a false PASS | the cause named (who should clear the tag on a disembark crossing and does not); the tag cleared when he leaves; a rail red-proved; `pc-side-climb`'s aboard row reads a fact that matches his position (the `aboard` cue checked against where he is), and fails on the old behaviour |
| **CE-13366** — a `crossing` cue in the checks grammar | your NOTE (`f9627746`): `ScenarioVerification.cs` has no reference to `LinkTraversal`; the `route` cue reports a planned path's LENGTH; a `field` row on a crossing's `To` is accepted by the gate and then always RED, because the crossing is transient (~3 s) — a false FAIL. Boarding, ladders, shore links and lifts all cross by `LinkTraversal`, and S6 E2 (the window rescue by ladder) will need it | a cue that sees a crossing HAPPEN: who, its kind (climb / ladder / board / shore / lift), its From and To (with a tolerance), and when — recorded when it starts so a transient one is never missed; grammar rails; the design §3 updated; one row in `pc-side-climb` using it |

⭐ Order: after your current CE-13359 fix. ⭐ If the grammar is busy in another lane, say so in the commit and merge often (behaviors added the blast-victims cue today).
Report with the gate contract (CLAUDE.md) and the SMOKE row.
