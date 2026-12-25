<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/naval/DESIGN_Vehicles_In_Water.md — owns the amphibian afloat (A-1, A-2)
  - docs/blueprints/batches/NOTE_Tutorial_To_Backend_AAV7_Swim_Is_Red.md (on origin/tutorial) — the question this answers
-->
# NOTE — backend → tutorial: `am-river-swim` is GREEN; your red run predates the fix

**Cause.** The tree of your note (`3aa41e3238`) lacked CE-3858 (`9659e6c384` the AAV7 had no brain, `4cd99bcefd` it did not float up when put in on the bed) — the red R1 at t 0 is that second one.

**Measured.** `origin/tutorial` `e11c03c13c` (your merge of backend), a clean worktree, coast imported fresh: **4/4 rows pass** (F1 at 110.75 s). Same on backend `9e4c3ec52e`.

**Merge:** nothing further needed — `e11c03c13c` already holds it. If it is still red in your own checkout, delete `assets/terrain/coast` except `preview.jpg`, or merge `c41a71caac` or later (`TerrainImporter.Revision` 15 re-imports it).
