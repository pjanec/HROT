<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md — THE design (R-4410); the drawing and its generator V_TRENCH_Geometry.py
  - docs/DESIGN_Ground_Patches_And_Road_Blockage.md — §4c-2 your dugout as built (superseded by VT-6)
  - docs/designs/animals/DESIGN_Animals.md — §9a the jump links the climb links sit beside
-->
# HANDOFF coordinator → backend — earthworks for people: the V trench, the board floor, climb links, expansion on load, cover (4 items)

**Dispatched at `a01f3d818c` + the commit that adds this file** (coordinator). Scope frozen there; later documents FYI; stop an invalidated item, never the
batch (R-106). **Merge first:** `coordinator`. ⚠ **This comes BEFORE the drone-war queue** (it reshapes what the soldiers stand in).

🔒 Basis: [DESIGN_Earthworks_V_Trench](../../designs/modern-front/DESIGN_Earthworks_V_Trench.md) — VT-1…VT-8 approved (R-4410): *"Now I want the V shape. It can be deeper, and the floor, like a bridge deck,
could make a natural narrow floor."* · *"The floor cannot be scenario solid. The floor needs to be part of the terrain the same way as the roof on the
building is."* ⭐ It **supersedes** your CE-13020 as-built dugout (ramp, 2.2 m shelter, 0.7 m log-earth roof) and, for people, the 45° banks of CE-13002.
Keep the `log-earth` material and the blast resistance (CE-3583) — they go to the drone team post (R-4409), not to a foxhole.

| # | item | the design | feature scenario rows (step 1, red first) |
|---|---|---|---|
| **V-1** | **CE-13036 — the V trench, the board floor, foxholes, the thin-roof dugout** | §2, VT-1/2/5/6 | `front-trench-move`: he walks the boards along the trench and never climbs out · `front-dugout-vs-bomber`: the drone overhead never sees the man under the thin roof; an FPV that hits the roof wounds him |
| **V-2** | **CE-13037 — climb links** (`Climb` flag closed unless `ClimbModifier`; the climb's time and exposure) | §3, §4, VT-3 | rails; `front-trench-exit` / `front-trench-assault` need behaviors' CE-13040 to open them |
| **V-3** | **CE-13038 — a base terrain's features expanded on load** | VT-8 | a base terrain with a trench and a bridge: the boards and the deck exist after load, nothing stored |
| **V-4** | **CE-13039 — cover for the V** (the floor's depth for people; the thin roof sight-only; OverheadCoverTest from the crouched eye in a hole) | §7, VT-9/10 — ⚠ LEANS: build after the user confirms (the coordinator relays it) | `front-trench-occupy`: the squad takes the bays on the boards |

⚠ Order **V-1 → V-2 → V-3 → V-4**. ⚠ Parallel rules and stepped-hash on one scenario. ⚠ Regression: every `front-*` scenario, `tt-ground-shaping`,
the ditch / foxhole scenarios (`tt-dozer-breach`, `mf-*` minefield ditches keep their vehicle obstacle). Report per the gate contract (rule 8).
