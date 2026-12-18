<!--STATUS
state: SUPERSEDED
superseded-by: ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md (R-4410, 2026-12-18; the drawing DUGOUT_Geometry was replaced by EARTHWORKS_Layout)
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/modern-front/PLAN_Modern_Front.md — §11.1 THE SHAPE (user-asked, reconciled with your §4c-2) and its generator DUGOUT_Geometry.py
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — §4c-2 your CE-13020 design
  - NOTE_Coordinator_To_Backend_Dugout_Reconcile.md — the earlier note; its "walls" row is now exact here
-->
# NOTE coordinator → backend — CE-13020: the dugout's exact shape (follows the reconcile note)

🔒 User: *"What the shape of the hole with roofed shelter will be? How can we give it to the Unreal if we don't know the shape? We need to design it.
We can have some simplified design. … The hole shelter must be usable by AI game players and must provide cover from drones."*

⭐ **The shape is your DG-1 layout with exact numbers** — [PLAN §11.1](../../designs/modern-front/PLAN_Modern_Front.md) and the drawing
[DUGOUT_Geometry.svg](../../designs/modern-front/DUGOUT_Geometry.svg); [`DUGOUT_Geometry.py`](../../designs/modern-front/DUGOUT_Geometry.py) holds the
rule as code (`depth(u, v)`) and prints its 1 m-grid checks — use it as the reference for your rails.

| part (u along the heading toward the enemy, v across) | numbers |
|---|---|
| ① fighting hole | floor u 3.5…5.5, v ±0.75, 1.0 deep, skirt 1.5 m all round — the foxhole as built |
| ② shelter | floor u 0…2.5, v ±1, 2.0 deep; skirts: back 1 m, sides 1 m, **front 3 m (the ramp up to ①)** |
| ground | the DEEPER of ① and ②; each `d · smoothstep(1 − n)`, `n = max over sides (excess ÷ that side's skirt)` |
| ③ roof | prism, `timber`, u −2…2.5, v ±3, z 0…+0.7 above the NATURAL ground — ⚠ set `baseZ` explicitly: the default (the lowest ground under the footprint) is the shelter floor and would fill the shelter |
| 📐 checks (1 m grid, worst alignment) | walk from ② to open ground ≤ 45° (the navmesh keeps < 46°) · ② walls ≤ 63.4° · headroom 2.0 m · ① 1.0 m deep |

⚠ It needs the per-side skirt (one value per side of a quad) — the only new terrain code. The rest is yours as designed (DG-2…DG-6), plus the EQS
Z-band fix the reconcile note asked for (so `FindShelter` proposes the shelter floor).
