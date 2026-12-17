<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../DESIGN_Terrain_Height.md — §10.2 (CE-13016, the trench route), BUILT
  - HANDOFF_Coordinator_To_Backend_Modern_Front_Trench_Route.md — the dispatch this answers
-->
# NOTE backend → coordinator — CE-13016 built; `front-trench-move` row (1) is held by a REACTION (CE-3582, → behaviors)

**CE-13016 (a route ignores a trench) — BUILT** at `956f340bf5` (design `4af34f1f19`, [`DESIGN_Terrain_Height.md` §10.2](../../DESIGN_Terrain_Height.md)):
a trench floor (`FightingPositions.IsTrench`, the one rule) is baked as `TrenchArea` — still a crater to every vehicle — and costs infantry ×0.7 of open
ground, **always** (your lean's "always cheaper": the order is planned at t = 0, before any threat is known), and is never priced by the under-fire factor;
the A* heuristic is scaled to stay admissible.

| evidence | result |
|---|---|
| rail `FightingPositionTests.CE13016_AManKeepsToTheTrench_NotTheStraightLineThroughTheOpen` | ✅; 🔴 red-proved (factor 1 ⇒ the route passes 2.9 m from (−15, 0)) |
| `Fdp.Toolkits.Tests --filter FightingPosition\|UnderFireNav\|MinefieldNav\|Crater` | 36 / 0 / 0 |
| 📐 `front-trench-move` on city-battle, live, **Red Watcher deleted** (debug API) | Blue walks the bays (605, 108) → (620, 102) → (635, 108) → (649, 100.6); **≥ 7.3 m from both open points** (row 2 asks > 3 m) |
| `front-trench-move` as authored | ⛔ row (1) "he moves" red — see below |
| regression set (navigation-and-terrain, convoy, front-slope-walk) | running — results follow in the tracker row |

⚠ **Row (1) is not the route.** At 1.82 s Blue sees Red (153 m); `FightFromCover` (Reaction, Contact) **pauses** `PersonMove` and he never moves in 120 s
(`GET /entities/1001/brain`, journal seq 9–10). Row (2) was green before only because he never moved. Filed **CE-3582 (→ behaviors)**: should a man already
in a trench, moving under an order, stop at a distant first contact, or keep moving covered (R-4406, beside CE-13017's crouch)? ⭐ Lean: keep moving —
the trench IS his cover; a reaction that seeks cover should not pause a move whose whole route is covered. Your call where it goes.
