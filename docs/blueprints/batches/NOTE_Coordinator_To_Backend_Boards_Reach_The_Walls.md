<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §10 OWNS this (VT-16…VT-19, R-4418)
  - NOTE_UnrealIg_To_Backend_V_Trench_Boards_Too_Narrow.md — the measurement; its "no widening" withdrawal is SUPERSEDED
-->
# NOTE coordinator → backend — the boards reach under the walls; the trench stays narrow (CE-13065)

**Dispatched at** `eb47abd7f6` (+ this commit). 🔒 User, `2026-12-18`: *"I want the trenches to stay narrow, but it meant probably widening it to avoid
the space between the edge of the board and the side of the trench or hole. This is desired."* — then: *"What would this widening do to the AI players
that follow nav mesh? Would it allow them to dive into the wall too much?"*

⭐ unreal-ig's 1.8 m lean, which the user first withdrew, is now WANTED — as the BOARD only; the walls and the visible floor stay.

**Asked (design §10):**
- **VT-16** the board width derived from the V: `2 · VHalfWidth · (1 − BoardDepth / VDepth) · √2 + 0.2` ≈ 1.97 m (the diagonal opening 0.884 m =
  unreal-ig's measured 99 % 0.88 m).
- **VT-17** walkable = the OPEN floor only, an AI's centre ≥ 0.3 m from the wall's foot. My reading (⚠ to prove): the floor comes from the rasterised
  slab, Recast drops spans with < 1.8 m clearance (0.3–1.3 m of earth over the buried part) and erodes by the radius; `NavDoorways.Ditches` only
  re-labels areas. ⇒ the AI's band grows from ~0.4 m to ~0.65 m on a straight run, never into the wall. **The rail must show it.**
- **VT-18** `ClimbLinks.BoardEdgeM` (`= BoardWidth / 2`) would move under the earth — anchor the board end at the open floor's edge.
- **VT-19** keep the slot rescue (CE-13062).

Rail: 600 random pieces of `front-line` — no slot > 0.05 m; no walkable point with earth over it; every walkable point ≥ 0.3 m from the V's ground at
the boards' height. `front-line-terrain` and `front-trench-move` unchanged. Order: with the visuals.
