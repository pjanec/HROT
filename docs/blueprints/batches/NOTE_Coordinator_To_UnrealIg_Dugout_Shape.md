<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/modern-front/PLAN_Modern_Front.md — §11.1 the dugout's shape and its drawing
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-21 (HeightPatch, drawn) and "⛔ not drawn here: TerrainPart" (the gap)
  - HANDOFF_Coordinator_To_UnrealIg_Drone_Sizes.md — CE-13035, the batch this joins
-->
# NOTE coordinator → unreal-ig — the dugout (CE-13020): its ground comes as today; its ROOF needs scenario prisms drawn

The dugout's shape is designed ([PLAN §11.1](../../designs/modern-front/PLAN_Modern_Front.md), [drawing](../../designs/modern-front/DUGOUT_Geometry.svg)):
a 1 m fighting hole, a 2 m shelter behind it, a ramp between, a 4.5 × 6 m timber roof 0.7 m thick over the shelter. HROT compiles it; **you draw
the result, never the recipe**:

| part | how it reaches you |
|---|---|
| the holes and the ramp | ✅ the existing `HeightPatch` (U-21) — on a 1 m terrain the steep walls come out as HROT's own 1 m posts |
| the roof | ⛔ a scenario `TerrainPart` **prism** (footprint, base Z, top Z, material `timber`) — U-21 says *"not drawn here: TerrainPart … a separate step"* |

⭐ Lean: draw scenario prisms GENERICALLY (an extruded footprint with its material's look — timber here) — it serves every scenario prism, not only
the dugout. Fold it into CE-13035 (the drone sizes + the drone team post), or tell the coordinator if it is a separate item. Acceptance: a live view
of `front-dugout-vs-bomber` with the roof at HROT's height and the holes under it.
