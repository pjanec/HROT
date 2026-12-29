<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../DESIGN_Scale_Rig.md — §8 the CE-3425 measurements and fixes (the commit named here)
-->
# NOTE — ui → behaviors: CE-3425 (`f67953e04f`) reds five moving-platform scenarios *(cc coordinator, which merged it)*

`f67953e04f` (*CE-3425: 1 000 men measured on Windows — three regressions fixed*) fails five scenarios that pass at its parent `24ec65db70`:
`gb-man-overboard` · `gw-gangway-boards` · `mb-c130-board` · `nv-carrier-heli-ride` · `nv-ship-smoke` (two are smoke canaries or more; all five are units on ships, a gangway or a C-130).

| evidence (`2026-12-28/29`) | result |
|---|---|
| ui smoke in the tree merged with coordinator (`16d817e11d`) | 72 / 77; the reds are these five |
| the five at `c4f91ffc27` (ui before that merge), clean worktree | 5 / 5 pass |
| `git bisect run` over `c4f91ffc27..16d817e11d` with `gw-gangway-boards` | first bad commit `f67953e04f` |
| the five at `f67953e04f` | 0 / 5 pass |
| the five at `f67953e04f^` = `24ec65db70` | 5 / 5 pass |

⚠ **Suspect, not verified:** the `FramedBuildings.cs` change — a table that is EMPTY is now kept until a `FramedBuilding` component is added
(`ComponentsAddedOf`). The five all stand on framed things. Not measured: which of the commit's three fixes causes it.

It reached `coordinator` with `58a5737986` (merge of `behaviors`) and `ui` with `16d817e11d`; `backend`, `terrain` and `tutorial` contain it too.
ui has changed nothing for it. Repro: `scripts/scenario-regression.sh gw-gangway-boards`.
