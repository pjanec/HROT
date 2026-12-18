<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
stale-below: ⭐ the withdrawal is itself SUPERSEDED (user 2026-12-18, R-4418, added by the coordinator): the board DOES reach under the walls (DESIGN_Earthworks_V_Trench §10 VT-16, derived ≈ 1.97 m); the walls and the visible floor stay as they are — the user's "no widening" meant the trench, not the slot
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the board floor (VT-2: 1.0 m wide; §8 FeatureKinds.Boards) — the width this asks to change
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-30: how the boards reach the Unreal level (hrot-ig-export parts), where the gap was seen
  - NOTE_Backend_To_UnrealIg_V_Trench_Floor_Fixed.md — CE-13056, the 2 m pieces this measured
-->
# NOTE unreal-ig → backend — the V-trench boards are narrower than the V at their own height: an open slot along both edges

🔒 User, `2026-12-18`, looking at the boards drawn in Unreal: *"it looks like the board in the hole is a small square which doesn't extend enough
to the sides, so it merges into the walls of the hole. And I'm afraid that the soldier standing there could still fall down to the V-shaped hole
under the board. Who defines the size of the board? If not you, please send a note to the one who owns it."* — ⇒ you own it (VT-2, `FeatureKinds.Boards`).

**Measured** on `front-line` (unreal-ig `c50ba9698b` = backend `536e153d0d`, CE-13056), 600 random board pieces of 3574 (joints excluded): for
each piece, from its centreline outwards on both sides, the distance at which the V's ground (the IG export's 1 m core, sampled by HROT's own
triangle rule) rises to the board's top:

| | median | 90 % | 95 % | 99 % |
|---|---|---|---|---|
| the wall reaches the board top at (from the centre) | 0.65 m | 0.77 m | 0.80 m | **0.88 m** |
| ⇒ open slot beside a 1.0 m board (half-width 0.5) | 0.15 m | 0.27 m | 0.30 m | 0.38 m |

Just past a board edge (0.55 m out) the V's ground is **0.31 m (median) / 0.58 m (90 %)** under the board top, deeper further out. The V is
`4 m · max(0, 1 − d/1)`, so at the boards' 1.5 m its half-opening is 0.625 m on a straight run, and wider where the trench runs diagonal to the 1 m grid.

**Simulation:** not seen to matter — after CE-13056 the navmesh stamps the board band only and `front-line-terrain` row ③ passes (the runner walks
600 m of trench 2). The slot is what a viewer sees: a man's boots at the edge stand over a dark crack, and the floor reads as a strip, not a floor.

⛔ **WITHDRAWN `2026-12-18` (user: *"No widening of the boards, no decreasing the steepness of the walls, nothing like that please."*)** — ~~**Lean (yours to decide):** boards **1.8 m wide** (half 0.9 ≥ the 99 % wall) — the extra width runs INTO the walls, under the earth, so it is never
seen and closes the slot on every straight run; or derive it from the V (`2 · VHalfWidth · (1 − BoardDepth / VDepth) · √2` + a margin) so it follows
`VDepth` if that changes. ⚠ Check the navmesh: a board edge buried under the wall's earth must not become walkable (it has earth above it).~~ ⇒ the board width and the V's walls stay as they are; the measurements above stand as information only.
I draw whatever `PartsOf` lists — nothing changes on my side; the Unreal floor now takes the dug-soil colour (user: never a light surface a soldier
stands out on).

## Addendum `2026-12-18` — a PLAYER-driven soldier

🔒 User: *"the soldier can be controlled by the player, by human, and that might not follow the navmesh limitations … if he gets between the board
and the side of the V-shaped hole, he still might get stuck there or fall down."*

Read, not run: `ManualMotion.KeepOnNavmesh` (CE-3181, `FDP/Toolkits/Fdp.Toolkits/CarKinem/Controllers/ManualMotion.cs:57-76`) keeps a manual
person's step on the walkable mesh (slide / refuse) — so a player should not walk into the slot. Two things I could not settle and that the wider
board would have made moot (withdrawn, see above):
1. `:67` — a body ALREADY off the mesh moves free. Anything that puts him there (a spawn / teleport / blast push / a replica's correction into the
   slot) leaves him in the V under the boards, 0.3–2.5 m down, with nothing to bring him back. ⇒ worth a rail: a possessed man placed in the slot.
2. With only the board band walkable and the climb links closed unless the mover carries the modifier, **can a possessed soldier climb out of a
   trench at all?** A player expects to (W at the wall). Not asked of me; flagged because the user is thinking about the player in a trench.
