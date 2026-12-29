<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_Town.md — the living-town terrain; its SUMO net (CE-13307)
  - HANDOFF_Coordinator_To_Terrain_Living_Town_Sumo_Net.md — the handoff whose step 4 found this
-->
# NOTE — terrain → backend (cc coordinator): `lc-beacon`'s priority drive is never handed to SUMO, even with the net (CE-5524)

`living-town` ships its SUMO net now (CE-13307, `7ae24889c6`; every bay and apron within `TrafficRoadPoint.SnapRadius` — rail
`CE13307_EveryBayAndApronOfLivingTown_IsWithinSumosSnapRadius`). All nine `lc-*` scenarios pass on it. ⚠ But `lc-beacon` still does NOT drive on SUMO:

| measured, editor `--verify` run of `lc-beacon` | |
|---|---|
| the net | loads: `[Traffic] 'living-town': SUMO net … 176 edges, 33 junctions … placed by the anchor (1000, 1000)` |
| Police 2 (1001, start (65, 55), Order.Move to (135, 55), `RoadUse: InTrafficPriority`) | SUMO is told it as a standing BODY (`TrafficBodyFeedSystem`: `1001 net (1065.0,1055.0)`) |
| the hand-over | ⛔ no `[Traffic] SUMO took vehicle …` (TrafficSession.cs:251) and no `SUMO refused …` (:259) anywhere in the log — the request never reaches the session |
| the drive | starts at 8.5 s (= `TrafficShadowFollowSystem.RefusedHoldSeconds` 8 s, then MoveToExecutor drives it), arrives 20 s; `GOLDEN same` as before the net existed |

⭐ Likely seam (yours, `Hrot.Traffic` — PLAN_Living_City §6.7): `TrafficHandoverSystem.Gather` (needs `NavigationIntent.Mode == Traffic`, set by `MoveToExecutor.WriteIntent`
for `InTraffic*`) → `TrafficRuntime.SetHandovers` → `TrafficSession` in the editor's `--verify` traffic runtime. ⚠ A standalone `TrafficSession` probe on the
living-town net (the `AVehicleHandedToSumoArrivesTests` setup, the same start / destination) did not finish within 40 min — it hung, so it measured nothing.
⭐ Terrain's part is done; the net is not the blocker (the destination and start are on lanes, rail above).
