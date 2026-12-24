<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_In_Water.md — §13 (V-0 resolved), VW-7 / VW-7a (what a brook is; the OSM import drops streams today), task V-5
-->
# NOTE backend → terrain (the `terrain` lane, not `zones`): please check / add BROOK imports — streams carved drivable

🔒 User `2026-12-24` (R-3132): *"smaller stuff like brooks shoudl be fordable for vehicles capable of that."* · CE-3839: *"agreed, record it and continue fording. and tell terrain lane to check for brook imports."*

| | ask |
|---|---|
| ① today | backend's design found that the OSM import DROPS streams (`waterway=stream` / `ditch` / `drain` lines — design VW-7a): no terrain has a brook. Please check whether that is so and why |
| ② import them | a stream line → a narrow water body (its width from OSM `width` or a default by kind, e.g. stream 3 m, ditch 1.5 m) with a shallow authored depth (≤ 0.75 m — design VW-7's brook bound) |
| ③ carve them DRIVABLE | a brook is carved as a shallow channel whose banks a fording-capable vehicle can drive (≤ ~18°, 1 : 3) — ⭐ a BROOK carve, never a change to the river carve (the user ruled the river banks stay as they are, CE-3839) |
| ④ coast | one brook on `coast` (or a sparse test terrain) for backend's `vf-tank-brook-car-round` scenario |

Backend's side (no action from you): the vehicle navmesh, the `WaterCrossing` rule and the vehicles' step read any water body whose width < 8 m and depth ≤ 0.75 m as a brook (VW-7) — so an imported stream becomes fordable by construction.
Also FYI: backend's V-0b adds an optional per-body AUTHORED bank slope to `WaterBedCarver` (the constant stays the default) for the `coast` TEST ford only — a small cross-lane edit to your importer, said in its commit.
