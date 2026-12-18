<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §14 OWNS this (VS-5)
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — the boards and the thin roof
-->
# NOTE coordinator → ui — the 3-D map draws the earthwork parts grey and the net opaque (CE-13060)

**Dispatched at** `105691c657` (+ this commit). 🔒 User, `2026-12-18`: *"I would like to have the visuals right … Let's do that first"* · *"The 3D map,
of course, as well, for debugging."*

📐 **Measured:** `FDP/Engine/Fdp.Presentation/Vis3D/TerrainLayer3D.cs` (the material → colour table, ~L227-250) has no entry for `boards`
(`GroundPatches.BoardMaterial`), `branches` (the dugout's thin roof), `log-earth`, `anti-drone-net` (`FeatureKinds.NetMaterial`) ⇒ all draw the
default concrete grey, and the net is an opaque box over the road.

**Asked:** `boards` wood (pattern 244), `branches` dark green-brown, `log-earth` earth (243), `anti-drone-net` TRANSLUCENT (the glass layer's
path); then, as backend lands them, check the felled stump + log (CE-13046), the bunker (CE-13045) and bare / burnt trees (CE-13048) draw right.
Proof (visual — one key rail, R-proportionate): frames of `front-dugout-vs-bomber`, `front-netted-road`, `front-trench-move` under `xvfb-run`,
shown in chat, not committed.
