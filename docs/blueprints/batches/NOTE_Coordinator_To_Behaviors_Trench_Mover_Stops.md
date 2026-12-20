<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Fighting_Position.md — the CE-3586 rule added there (a man in a hole who knows an enemy keeps fighting)
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — `front-trench-move` (§6)
-->
# NOTE coordinator → behaviors — `front-trench-move` row 1 RED since your group-A merge: the ordered mover never moves (CE-13074)

**Dispatched at** `bf80638220` (+ this commit). A REALISM regression (R-3130): a soldier ordered to move along a trench stands still.

📐 **Measured** (editor `--verify front-trench-move`, each commit built clean in its own worktree):

| commit | row (1) "he moves > 10 m within 30 s" | rows 2–4 |
|---|---|---|
| `ae309c209b` (before your merge) | ✅ | ✅ |
| `dfac64c651` (merge of `behaviors` @ `2e57d0779a`: CE-13057 ① + CE-3586) | ❌ | ✅ |
| `coordinator` HEAD, twice | ❌ ❌ | ✅ |

⚠ **My lean on the cause (not measured — please confirm):** CE-3586 made `FightFromCover` never end "quiet" while the man is in a hole knowing an
enemy (`FightFromCoverBehavior`, `CoverFightConditions.InAHoleKnowingAnEnemy`). `Blue Mover` stands in the trench (a fighting position) with an enemy
in sight; a contact reaction starts `FightFromCover`, and it now never ends ⇒ his Move task never resumes. Before, it ended after 8 s quiet and the
task resumed. ⇒ the "never quiet" rule should hold only for a man with NO task (the SOP row's own `NoTask`) — a man with a task resumes it.

**Asked:** the fix in your lane (CE-13074), with `front-trench-move` and `front-foxhole-vs-rifle` both green, plus `front-trench-assault-under-drone`
rows 1 / 2 / 4 still green.
