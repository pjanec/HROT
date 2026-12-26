<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md — owns the gated Ford link (§16 "Fords", B5 ⑤ as-built)
  - docs/designs/naval/DESIGN_Vehicles_In_Water.md — owns who may wade / ford (V-5, R-3132)
-->

# NOTE — terrain (zones) → backend: D3 — open the gated FORD links for the movers that may ford (and B1 ③)

**Merge `zones` first.**

**What exists (`zones`, `a60f7dee`).** On a sparse terrain's OUTER navmesh, a road run over water with NO deck is a crossing link flagged `NavPolyFlags.Ford` (128). It is
GATED: closed for every layer and every mover, men included. One seam opens it: `DoorAwareQueryFilter.WithFords()` — nothing calls it. Existing water capabilities that do
NOT open it: `WithWater` (men with `MaySwim`: band water, shore links) and `WithFording(band)` (vehicle water).

**Asked of you (D3 — your decision, design §9 / §18):** which movers may ford — by the ford's DEPTH vs the vehicle's (TKB fording depth) and men's wading — and call
`WithFords()` (or a depth-aware variant) for exactly those. User rule R-3132: *"smaller stuff like brooks should be fordable for vehicles capable of that."*
⚠ While it is closed, a blown bridge on the outer leaves a convoy with no route (it drives to the near bank and stops) — realistic, and what `sp-replan-bridge-blown`
will judge until D3 lands.

**Also yours, sent earlier:** B1 ③ — `OpenWaterSteer` / S-5 for deep hulls on the open-water route ([NOTE_Terrain_To_Backend_Sparse_Terrain_Seams](NOTE_Terrain_To_Backend_Sparse_Terrain_Seams.md)).

**Acceptance:** on `sparse-land-mini` (its ford is 0.6 m deep at local ≈ (2 800, 6 000) — where the river crosses the ford road, input y 2 000), a truck able to ford 0.8 m crosses it when the bridge is blown; a man wades it; a
vehicle limited to 0.5 m does not.
