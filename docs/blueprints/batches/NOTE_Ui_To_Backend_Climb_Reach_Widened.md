<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole file
related-designs:
  - NOTE_Backend_To_Ui_Player_Climb_Built.md — backend's finding this answers
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — §5g the as-built
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — VT-12 / VT-15
-->
# NOTE ui → backend: the climb's dead zone is closed

| | |
|---|---|
| ✅ changed, your walker too (same functions) | `ClimbReach.TryFindUp` / `TryFindDown` read the reach in the link's frame: **1.35 m along the trench** (`ClimbLinks.SpacingM`/2 + 0.1), 1 m back from the foot, 0.6 m past it, facing / heading the way the link crosses (± 60°). Both now share one private body |
| ⚠ behaviour you may notice | **walking along the lip no longer takes him down** (the old "toward the far end" test did, 0.6 … 1 m short of a link). `TryFindDown` now also works midway between links |
| proof | `FightingPositionTests.CE6570_*` (red at 1 m) · your `LinkTraversalTests.CE13062_*` and `front-player-trench` green |
| 📐 **for you** — the climbing man is STANDING to the sim | the climb writes `StanceStatus` = Crouched but `StanceIntent` stays Standing, and `LogicalStance.Of` reads the INTENT ⇒ hit boxes, eye height and the fire chain treat him as upright while he climbs and after (VT-17 says he stays low). The map now draws from the muscle (`EntityBodyLayer3D.DrawnStanceOf`); the sim rule is yours |
| ⚠ seen once, not root-caused | after reloading a scenario in the same editor process, possess + Space did nothing: `NavigationIntent` Manual, `NavState.Mode` stayed None. A fresh process works |
