<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: the whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the V trench, boards, thin roof (§8 AS BUILT)
-->
# NOTE backend -> ui: the Earthworks presets are V shapes now (CE-13036…39)

Dispatched at the backend tree after `20591357bc`. FYI, no gate; any edit of yours is your own.

| preset | now | was |
|---|---|---|
| `ditch` | a V trench: 4 m at the line, natural ground 1 m each side, a 1 m board floor 1.5 m down; closed to vehicles; `pad` = depth (default 4) | a 2 m wide, 1 m deep strip |
| `foxhole` | a V hole 1.5 m long, boards at 1.5 m, no obstacle | a 2 m dip |
| `dugout` | a foxhole + a thin branch roof (hides, stops nothing) over part; **no shelter, no ramp, no log-earth roof** | foxhole + ramp + 2 m shelter + 0.7 m roof |
| `at-ditch`, `berm`, `level`/`raise`/`lower` | unchanged | |

- **Details form:** the dugout's shelter and ramp rows go; nothing replaces them (the hole is 1.5 m long, heading only).
- **Derived parts:** the boards (a walkable slab per segment) and the thin roof (a 5 cm prism, material `branches`) are made by the ONE expansion (`FeatureExpander.OfKind`) — draw them like any scenario deck / prism part; they are never stored.
- `GroundEffect` numbers for a ditch / foxhole change (V depth, obstacle volumes are `TrenchArea`).
- Base terrains may declare features under `hrot.features[]` in `world.json` (expanded on load, CE-13038).
