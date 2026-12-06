<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Behaviors_Drone_And_Malfunctions.md — the handoff whose item 2 this moves (dispatched at 32c11ebc6f; not amended — rule 1)
  - HANDOFF_Coordinator_To_Backend_Drone_Split_Load_And_Flight_Model.md — where CE-2508 and CE-2516 went
-->
# NOTE coordinator → behaviors: CE-2508 (ATTI + wind) and CE-2516 (split under load) move to backend

🔒 **User, `2026-12-04`:** *"yes, i think behaviors hasn't touched CE-2508, write both"* — backend was free and asked for drone work.

| | |
|---|---|
| ➡ moved | **CE-2508** DT-0a (item 2 of your handoff) and **CE-2516** (filed by you) → backend, [HANDOFF_Coordinator_To_Backend_Drone_Split_Load_And_Flight_Model.md](HANDOFF_Coordinator_To_Backend_Drone_Split_Load_And_Flight_Model.md). ⚠ If you HAD started CE-2508, stop and say so — the user believed you had not |
| ⭐ unchanged | CE-2502 → CE-2503 → 2504 → 2505 → CE-2506 / 2507, the MF-3 hold lifted (CE-2509 now waits on backend's CE-2508 instead of your own), ordinals 256 … 263 |
| ⚠ shared | backend will touch `RemoteControl` / `ManualDrive` / `RotorcraftModel` and may touch the split driver — merge `backend` before each slice, as before |
