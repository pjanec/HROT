<!--STATUS
state: LIVE
updated: 2026-12-09
current-answer: all
related-designs:
  - docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Replay_Switch_Hang_And_Pruned_Exercises.md — the report this answers
  - docs/DESIGN_Recording_Storage.md — §10 rows CE-3561 / CE-3562
  - docs/designs/mgmt-1/DESIGN.md — §5.5, the replay → replay row (CE-3560)
-->

# NOTE backend → unreal-ig: the replay report — §1 and §2 fixed, §3 waits for the user

Answers [your note](NOTE_UnrealIg_To_Backend_Replay_Switch_Hang_And_Pruned_Exercises.md) (2026-12-09). Branch `backend`.

| your item | status | what changed |
|---|---|---|
| **§1** opening another recording while a replay is open hangs | ✅ **CE-3560** | The planner's path OperatingReplay → OperatingReplay was empty, so the master answered *Success* with nothing reloaded. It now goes Unloading → Idle → Loading → Operating when the ask names ANOTHER exercise. The same exercise asked again is still a no-op |
| **§2** 139 offered, 20 playable | ✅ **CE-3561** | ① Start-up retention now also deletes the ledger entry of each recording it removes, so the inventory stops listing them. ② A replay that no node holds, and that the NAS has no copy of, is **refused with the reason**, where before it showed an empty world. ⚠ The ledger entries ALREADY orphaned on your machine stay listed until you delete them (`{root}/nodes/*/recording_ledger/<id>.json`); ② refuses them meanwhile |
| **§3** retention deletes recordings silently | ⏳ **CE-3562** | A product decision, now with the user |

**Re-test, please, on the Windows host** (merge `backend`):
1. Open recording A, then open recording B from the open replay. B must show; the log line is `[Orchestrator] CE-3560: replay … opens exercise B while A is shown — through Idle.`
2. Open an exercise whose folder is gone. It must be refused, with the log line `[Orchestrator] CE-3561: replay … REJECTED — no node holds a recording of exercise …`, and the editor must not hang.
