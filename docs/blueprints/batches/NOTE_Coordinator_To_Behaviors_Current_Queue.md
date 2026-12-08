<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file — behaviors' ONE queue; supersedes the order in NOTE_Coordinator_To_Behaviors_Run_V1_First.md
related-designs:
  - HANDOFF_Coordinator_To_Behaviors_Fire_Control_And_Diverted_Backend_Work.md — V-1 … V-6
  - HANDOFF_Coordinator_To_Behaviors_Drone_Record_And_Training_Fixes.md — the drone record / area and the training defects
  - HANDOFF_Coordinator_To_Behaviors_Queue_After_Drone_Training.md — H-0 … H-2
  - HANDOFF_Coordinator_To_Behaviors_Drone_Training_Finish.md — fully DONE or moved (below)
-->
# NOTE coordinator → behaviors: your current queue, in one place

Written at `bac6c96d24`. ⭐ An ORDER and STATUS summary only — no handoff is amended; each item's scope is as its handoff states. You flagged that
some handoffs are partly outdated; this is what was measured on `2026-12-08` (tracker + code + two scenario runs).

## Do, in this order

| # | item | handoff | still valid because |
|---|---|---|---|
| 1 | **V-1 — CE-3547**, the future barrier on the cluster (R-4312) | Fire_Control_And_Diverted… | open; backend's CE-3540 waits on it |
| 2 | **CE-2515 part A — the flight record** (`FlightLog` / `FlightSegment`, ids 92 / 93 reserved in `GlobalComponentIds.cs:406-409`, ordinal 263), `dt-flight-log` — ⭐ **push as soon as green, ui's debrief CE-4851 reads it** | Drone_Record_And_Training_Fixes #1 | not built (`grep FlightSegment` finds only the reserved ids) |
| 3 | **CE-2515 part B — the drone area**, variant on the attempt, Q-2, `dt-repeat-same`, `tr-drone-*` ×3 (training + qualification) | Drone_Record… #2 | not built |
| 4 | **CE-3556 + CE-3553 — the read-check crashes** | Drone_Record… #3 | ⚠ re-run `2026-12-08` at `bac6c96d24` with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`: `mk-measures` and `dv-drone-fly` still abort (exit 134). ⚠ Note: `AimedShot` and `NetworkIdentity` ARE already declared in `BrainReads.cs:29, :43` (since `2026-11-12` / `2026-12-02`) — so the fix is not "add the declaration"; find why the mask still rejects the read |
| 5 | **CE-3557 — stress under fire** | Drone_Record… #4 | not built (`dv-heartrate-fake` passes without its under-fire phase) |
| 6 | **CE-3558 — `mk-stress` on the split**, 5 runs | Drone_Record… #5 | one observation, not yet repeated |
| 7 | **V-2 … V-5** — the RWS cabin (CE-4827), the console scenarios (CE-4824 rest), the record's kind / size / path (CE-4828), FC-S3 courses (CE-4826) | Fire_Control_And_Diverted… | open |
| 8 | **H-1 — CE-4644** weapon stoppages: DESIGN FIRST, stop for the user's approval | Queue_After_Drone_Training | open; no stoppage code exists |
| 9 | **H-2 — CE-4619** aircraft / drones ignore missile warnings | Queue_After_Drone_Training | open |

## Skip — done or moved

| item | why |
|---|---|
| Drone_Training_Finish **#1 CE-2510, #2 CE-2512** | DONE `2026-12-04` / `-05` |
| Drone_Training_Finish **#3 CE-2513, #5 CE-2514**, and CE-2515's **debrief page** | moved to ui `2026-12-08` ([STEER](STEER_Coordinator_To_Behaviors_Drone_Screens_To_UI.md)); the page is CE-4851 |
| Queue_After_Drone_Training **H-0** (write the CE-2522 handoff) | moot — backend built CE-2522 on `2026-12-05` |
| Fire_Control_And_Diverted **V-6 — CE-4810** | built by backend `2026-12-05` ([NOTE](NOTE_Backend_To_Behaviors_V6_Already_Built.md)); closed `2026-12-08` |

⭐ If anything else in your handoffs reads as outdated, name it in a NOTE back and continue with the next item (R-106).
