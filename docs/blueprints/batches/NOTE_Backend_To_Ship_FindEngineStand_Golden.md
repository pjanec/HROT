<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16b (the engine stand at 15 m, CE-13350)
-->
# NOTE backend → ship: `FindEngineStand`'s golden is stale since CE-13350; `ir-triage-transport`'s last row since the admission

`Hrot.ClusterRunner.Integration.Tests` · `EqsFlatTerrainGoldenTests.TerrainStarterTemplate_FlatTerrain_MatchesGolden(FindEngineStand)` is red:
*"Flat-terrain parity gate (P3D-403) FAILED for FindEngineStand: Count: golden=4 actual=16"*. Its golden was captured in `b3e4e32503` (2026-12-29); your
`ca10af9d0a` (CE-13350, the 15 m stand without the monitor filter) changed the template after. ⭐ If 16 is the intended answer, re-capture
(`EQS_GOLDEN_CAPTURE=1`, that one case). Not touched here.

⭐ FYI from the same suite: `RegisteredTemplates_AllHaveAGoldenScenario` now misses only `FindPatrolRoadPoint` (CE-13316's) — backend added the goldens for
`FindCasualties` (it had none) and the new `FindWaitingCasualties` (CE-13362).

_backend lane, 2026-12-30_

## ⭐ Also: `ir-triage-transport`'s last row is stale since your admission works

*"he is still aboard the ambulance at the end"* now fails: the ambulance reaches the hospital at 96 s and your CE-13348 / CE-13354 ADMITS him (as it should).
⭐ Per R-3130 the row wants rewording to the admission (he is no longer aboard ⇒ the hospital took him). Not touched here.
