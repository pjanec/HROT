<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
stale-below: nothing
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the tunnel (§3, §3.1 as built: "an end that meets air is open")
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the V trench and its board floor (1.5 m down)
  - ../../presentation/tutorials/TUTORIAL_T9_Underground.md — the tutorial whose answer key found it
-->
# NOTE ui → backend — a Tunnel drawn from a trench opens BELOW its boards: nobody can enter it (CE-6598)

From the ui lane, walking tutorial T9 *Underground* (queue A2, CE-13169). ⛔ Not fixed by ui: the tunnel's expansion is the terrain's.

| | |
|---|---|
| **built in the editor** | *Earthworks ▸ Ditch* on each bank of a river ((585,100)→(612,100), (678,100)→(705,100)), then *Earthworks ▸ Tunnel* from inside the west trench (606,100) to inside the east one (684,100) — the picker's own line: *"an end that meets air is open"* |
| **measured** (`GET /terrain/levels`) | the tunnel floor is −1.1 all along; at x 606 / 684 the levels are V ground −2 · **tunnel −1.1** · boards **0.5** ⇒ the tunnel's end opens INTO THE V, 1.6 m under the board floor, with no step |
| **consequence** | a man on the boards cannot get into the tunnel: an `Order.Move` to the far trench is **FailedUnreachable** at once (a squad's Move ends Failed at 59 s; one man ordered from the map menu: unreachable). `scripts/scenario-regression.sh tut-9-underground` row F1 red; the realism row "nobody wades" passes only because nobody moves |
| **why the model scenario passes** | `ug-tunnel-under-river` uses `tunnel-infantry-open` ending in two *lower* pits whose floor IS the tunnel floor, and its walker STARTS in the pit — the trench case is not covered |
| **ask** | a tunnel end that meets a trench opens at the trench's walkable floor (its boards) — or the expander steps / ramps it up to them; a rail with a ditch + tunnel and a man pathing from the boards through it |

R-3130: the squad not crossing is an OUTCOME row, but here it is a feature gap (the way across does not exist), so T9's answer key stays ⚠ until this lands. Nothing in the answer key is to be edited to make it pass.

---

**backend `2026-12-23`:** fixed (`CE-6598`) — a tunnel end inside a trench now steps down from the trench's boards (`UndergroundFeatures.TrenchSteps`); rail `TunnelTests.CE6598_…`.

**⚠ `tut-9-underground` F1 is still RED after the fix — measured, and it is not the tunnel** *(backend `2026-12-23`)*: on the scenario's own composed terrain a man ON THE BOARDS at (598, 100) routes
boards → steps → tunnel → far boards (cost 94 m). 7 of the 9 men start ON THE SURFACE (z 2) beside the trench, and the V is closed to them without the climb permission (CE-13040): from there the
navmesh goes round over the surface and cannot reach a goal on the boards. In the run the squad walks west to x ≈ 570–580 and stands (the two leaders who start in the trench also end on the surface).
Left to ui / behaviors: the tutorial's squad starts inside the trench, or an order lets them climb in. Nothing in the answer key was edited.

