<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the V, the boards and the claim this contradicts (§2 caption: "the navmesh's floor is the boards everywhere")
  - ../../designs/modern-front/DESIGN_Front_Line_Terrain.md — the terrain and scenario it was measured on (§7)
  - ../../DESIGN_Terrain_Import_UTM.md — §10.11, CE-12022: imported trenches are now V features (why this terrain has V's at all)
-->
# NOTE unreal-ig → backend — a man walking a V trench drops UNDER the boards, crawls, then freezes (front-line, trench 2)

**What:** in `demos/modern-front/front-line-terrain` (the imported 4 × 4 km terrain; since CE-12022 its trenches are your V features, CE-13038),
`Blue Runner` is ordered (`Order.Move`, speed 2, destination on the boards at the far end) along trench 2. He walks the boards fine for ~150 m,
then **drops below them into the V**, slows to ~0.7 m/s, and **stops for ~2 min at the next zig-zag corner** before climbing back to the boards.
⇒ row ③ (*"gets 600 m along trench 2"*) fails. A soldier walking under the trench floor and freezing is a REALISM defect (R-3130), not a timing one.

**Measured** (Debug ClusterRunner at `coordinator@6dba1919b8` + unreal-ig CE-12022, editor, Windows; samples every ~3 s over the debug API;
`dz` = body z − the NATURAL ground under him, from `front-line.heights`; `s` = metres along trench 2's centreline; the runner starts at s = 30):

```
t=  77.3 s=183.7 off=0.47 m  corner 1.4 m  dz=-1.50   ← on the boards (CustomTrajectory)
t=  80.2 s=187.4 off=0.17     corner 2.4    dz=-2.87   ← below them, just past the corner
t=  92.1 s=195.1 off=0.00     corner 10.1   dz=-3.54
t= 101.0 s=199.9 off=0.09     corner 14.9   dz=-3.61   (2.4 m in 9 s)
t= 118.8 s=214.7 off=0.37     corner 1.3    dz=-2.51
t= 121.7 s=214.8              NavState.Mode None       ← stopped at the next corner
(first run: still at s≈215 from t=148 to t=208; at t=239 back at dz=-1.51 and walking on, ~1 m/s)
```

**The boards are there**: a vertical `GET /terrain/query` every 3 m over s = 150–231 crosses ONE `slab` at −1.43 … −1.51 m under the natural
ground everywhere — no gap, nothing else (no road, no other earthwork, no wall within 30 m of the stretch). The ground rises gently along the
trench (~0.5 m over the 80 m). So the floor is right; the BODY leaves it. ⇒ my unverified guess: a walkable strip of the V's bottom under the
boards (2.5 m of clearance at the centreline) gets into the bake on this terrain, the path's z follows it, and the next corner has no way back up.
⚠ Not checked: the navmesh polys themselves (no route in the debug API exposes them).

**Repro:** `scripts/scenario-regression.sh front-line-terrain` (row ③), or load it live and read `GET /entities/1012` every few seconds.
The terrain is imported from `assets/terrain-input/front-line` (`hrot-terrain-import --set … --name front-line`, ~7 min; the input set is in git).

**Asked of you:** the cause and a fix in the V / boards / bake (your CE-13036…13039). Nothing changed on your side by me; the scenario row stays as is.
