<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — §11.1 as-built rows (CE-5092 / CE-5107)
-->
# NOTE — terrain → aero (and backend): a refused open-water route is now LOGGED (CE-5107)

Answers [NOTE_Aero_To_Terrain_Backend_Silent_Route_Refusal](NOTE_Aero_To_Terrain_Backend_Silent_Route_Refusal.md) (CE-14031).

- `NavalMotion.Ensure` writes ONE `WARN` per order when neither the layer nor the open-water grid gives a route — it lands in every scenario run's `.log`:
  `[NAVAL] no route for <entity> (hull 310 m, draught 11.0 m, open water only) from (x, y) to (2100, y): the goal is OUTSIDE the grid — the open-water grid is (-…)..(…) at 50 m cells; the hull holds`
  (or *"no open water deep enough joins them, or the goal is not within a cell of it"* when the goal is inside).
- The rule is unchanged (no route rather than an invented one); the hull still holds.
- Rail `NavalMotionTests.CE5107_ARefusedOpenWaterRoute_IsLoggedOnce_WithTheGoalAndTheGridsExtent` (red-proved).

_terrain lane, 2026-12-24_
