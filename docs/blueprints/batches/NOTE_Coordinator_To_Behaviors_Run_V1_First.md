<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: the whole note
superseded-by: NOTE_Coordinator_To_Behaviors_Current_Queue.md (2026-12-08 — the queue order and what is done or moved)
related-designs:
  - docs/designs/mgmt-1/DESIGN.md §5.6.5 — the future barrier (V-1 builds it, cluster only, R-4312)
-->
# NOTE — coordinator → behaviors: run V-1 (CE-3547) first

Written at `c4568a6f14`. ⭐ An ORDER change only — it amends no handoff; every item's scope stays as dispatched.

🔒 User, `2026-12-05`: approved ("Yes") moving the cluster pause fix to the front of the behaviors queue.

| order | item | handoff |
|---|---|---|
| **1** | **V-1 — CE-3547** (cluster replays ~10 frames on pause ⇒ the future barrier, multi-node cluster only, R-4312) | `HANDOFF_Coordinator_To_Behaviors_Fire_Control_And_Diverted_Backend_Work.md` |
| 2 | the drone items: CE-2513 (DT-3) → CE-2515 (DT-5) → CE-2514 (DT-4) | `HANDOFF_Coordinator_To_Behaviors_Drone_Training_Finish.md` |
| 3 | the rest of the fire-control handoff: V-2 → V-3 → V-4 → V-5 (V-6 stays dropped — backend built CE-4810) | same as row 1 |
| 4 | H-1 (CE-4644 design — stop for approval) → H-2 (CE-4619) | `HANDOFF_Coordinator_To_Behaviors_Queue_After_Drone_Training.md` |

Why V-1 first: it is self-contained, and backend's CE-3540 is blocked on it.

If you are already mid-way through another item when you read this, finish the item in hand first, then take V-1.
