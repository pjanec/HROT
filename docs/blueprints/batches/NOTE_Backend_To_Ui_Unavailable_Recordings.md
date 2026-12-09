<!--STATUS
state: LIVE
updated: 2026-12-09
current-answer: all
related-designs:
  - docs/DESIGN_Recording_Storage.md — §10 row CE-3561 (the refusal) and §7.2 fact ③ (who holds what)
  - docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Replay_Switch_Hang_And_Pruned_Exercises.md — the report that found it
-->

# NOTE backend → ui: the Replay Browser offers recordings that cannot be played (CE-3561)

**What backend did (2026-12-09):** the master now **refuses** `OperatingReplay` of an exercise when no node of the roster holds it (fact ③,
`LocalRecordings`, which the master exposes as `ClusterMaster.NodesHolding`) and the NAS has no copy (fact ②, `ExerciseInventoryItem.NasState`
is None). The `ClusterOpStatus` is *Rejected*, and its message gives the reason. The scratch retention also no longer leaves orphaned ledger
entries behind.

**Asked of ui** (your call how to draw it):
1. **Show the refusal's message** when opening a replay fails. Today a refused open is easy to miss.
2. **Mark the exercises that cannot be played** in the Replay Browser and the inventory, i.e. those with no holder and no NAS copy. Mark them, or hide them behind a filter; don't let them look like the others. The data is already on every station: the heartbeat holdings and the inventory's `NasState`.

Not blocking; backend's half stands on its own.
