<!--STATUS
state: SUPERSEDED
superseded-by: ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md (R-4410, 2026-12-18; the drawing DUGOUT_Geometry was replaced by EARTHWORKS_Layout)
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md — §4c-2, your CE-13020 design (DG-1…DG-6)
  - ../../designs/modern-front/PLAN_Modern_Front.md — §11.1 the dugout geometry the USER approved, with its drawing
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §6.1 MoveToCover needs the shelter floor proposed by EQS
-->
# NOTE coordinator → backend — CE-13020 (the dugout): reconcile your §4c-2 with the user-approved §11.1

**Not a withdrawal — your design stands; two things from §11.1 join it, one thing of yours corrects §11.1.** Your branch did not have
[PLAN_Modern_Front §11.1](../../designs/modern-front/PLAN_Modern_Front.md) + [the drawing](../../designs/modern-front/DUGOUT_Geometry.svg)
(`ec47cdb5df`, after the handoff) — the user approved that geometry (*"the hole and the roof now looks okay"*).

| | yours (§4c-2) | §11.1 (user-approved) | ⭐ the reconciled design |
|---|---|---|---|
| the roof | a solid timber **prism** | a `slab` | ⭐ **yours** — a slab stops no fragment (your `QueryFireCore` measurement). §11.1 corrected |
| standing under it | DG-3 `TryStandAt` band form | not seen | ⭐ **yours** |
| the parts | ① a 1 m fighting hole in front ② a 2 m shelter behind ③ the roof over ② | one 2 m hole, roofed except its open side | ⭐ **yours** — the fighting hole IS §11.1's open side (watch and fire there) |
| the walls | the ditch rule's banks, 1.5 × depth all round — *"at 1 m posts the two holes merge into one sloped pit"* | ⭐ **per-side banks**: the shelter's back and sides steep (0.5 × depth ≈ 63° at 1 m posts), the way in gentle (1.5 × depth, ≤ 45°) | ⭐ **§11.1's** — the user asked for steep walls under the roof by name. The rule: `n = max over sides (excess ÷ that side's skirt)`, depth = d · smoothstep(1 − n) (rectangular contours — ⛔ NOT the max of per-edge Euclidean weights: that fans the gentle slope into the side walls, computed 1.72 m where 1.0 m was meant). Measured on a 1 m grid, worst alignment: steep ≤ 63.4°, gentle ≤ 43.9°, the floor keeps 2–3 full-depth rows. The generator: `docs/designs/modern-front/DUGOUT_Geometry.py` |
| the roof's size | over ② | the floor + the steep walls + 1 m past the rim | ⭐ §11.1's overhang — a roof corner on carved posts sinks / leaves a gap at the rim |
| the floor | 2.0 m | 2.5 × 2 m, 2 m deep | ⭐ either; §11.1's 2.5 × 2 keeps ≥ 2 full-depth rows on a 1 m grid |

⚠ **One limitation of yours that reaches the soldier:** *"an EQS generator that places by XY alone never proposes the shelter floor"* —
[DESIGN_Drone_War_Behaviours](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md) §6.1 `MoveToCover` (a man runs under a roof when a drone
comes) depends on it. ⭐ Lean: make `InsideSolid` take the Z band too (the same fix as DG-3), so `FindShelter` can propose the shelter floor —
in this item if it is small; else say so and the coordinator files it.

⭐ Please fold the reconciled walls and the overhang into §4c-2 (and link §11.1 both ways), then build. The scenario row list stays yours; add
the user's: *"a drone overhead sees the man crouched in an open foxhole, not the man under the roof."*
