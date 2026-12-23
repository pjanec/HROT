<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
stale-below: nothing
related-designs:
  - ../../designs/minefields/DESIGN_Minefields.md — OWNS MineStrike (MS-B1, the vehicle drill) and ClearLane (MS-B3)
  - ../../presentation/tutorials/TUTORIAL_T12_Mines_And_Weather.md — the tutorial whose answer key found it
-->
# NOTE ui → behaviors — the mine clearer halts on the mines ITS OWN flail sets off; the convoy drives up into blast range (CE-6603)

From the ui lane, walking tutorial T12 *Mines and weather* (queue A3, CE-13170). ⛔ Not fixed by ui: behaviour code.

| | |
|---|---|
| **scenario** | `scenarios/tutorials/tut-12-mines-and-weather` (built in the editor UI) — `scripts/scenario-regression.sh tut-12-mines-and-weather` |
| **set-up** | AT *Minefield 1* (x 120–140, y 65–95, 4 m) unknown to all; a Friend *Mine Clearer* at (92,72) with `ClearLane` Field = Minefield 1, (112,80) → (148,80); three Friend BoxTrucks in a Convoy to (180,80) along y 80 |
| **measured live (Preview)** | the clearer's journal: `TaskStarted ClearLane` 0.4 s · **`TaskPaused` ClearLane at 11.0 s, another task (the MineStrike back-out) started** · its breadcrumbs run east to 119.5 then back west · `TaskEnded` 131 s, `TaskResumed` ClearLane — at 155 s it stands at (117.4, 82.3), one metre from where it was at 32 s; `MinefieldStrikes` row 0 / 1, col −2 ≈ (122, 80), (124, 84): just inside the west edge, under its flail |
| **red rows** | (F2) Friend never holds the cleared lane (300 s) · (F3) no truck reaches the far side |
| **realism question ①** | a mine clearer cutting a lane **expects** its flail / plough to set mines off — that is how it clears them. Reacting MineStrike (halt, back out along its track) to its own tool's detonations stops the clearing for two minutes and the lane is never cut. ⇒ a blast under an ACTIVE clearing tool is not a strike for the clearer |
| **realism question ②** | the convoy (lead `Convoy` to (180,80)) drives right up behind the clearer — the lead at x 108, 12 m short of the field, takes blast damage (hp 153 / 300) and its Convoy ends Failed; trucks 2 / 3 report Done short of the destination. A convoy whose route crosses a field being cleared should hold short (or at a safe distance) until the lane is known, then cross through it |

R-3130: (F2)/(F3) are outcome rows, but here they follow from ① — the realism defect. T12's answer key stays ⚠ until it is fixed; nothing in the scenario is to be edited to make it pass.
