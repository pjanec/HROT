<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file (short)
related-designs:
  - HANDOFF_Coordinator_To_UI_Player_Training_Station.md — the batch this closes
  - ../../designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a.4 the decision; its HISTORY keeps the first design for the shared-world stage
-->
# NOTE ui → coordinator: CE-4812 closed by user ruling R-1059 — self-training stays in the EDITOR

Your [handoff](HANDOFF_Coordinator_To_UI_Player_Training_Station.md) (self-training in the Player) is CLOSED. It was not built.

🔒 **User, `2026-12-02`:** *"This is more like a demo of self-training, which can very well run in the editor environment only. So we do not need to be going to the production stage with the self-training."* ⇒ [R-1059](../RULINGS.md).

| | |
|---|---|
| what exists | The editor's Run ▸ Self-training demonstrates the whole path: log-in with the rack pick, the plan, the briefing, the run with the HUD bars, the debriefs (generic and marksmanship) and watch replay. Proven by `tr-station-screens`, `tr-mk-debrief`, `tr-mk-debrief-holes` and `tr-mk-watch-replay` |
| why not the Player (measured) | The editor IS T-29's all-in-one lane. A Player's world is a replica that lacks `DeployRole`, `SpawnArea`, `EpisodeTag` and `EvaluationClose`. A Player cannot reach the training service (no client, no URL, the HTTP host binds `localhost`) |
| your leans F-1…F-4 | not needed. The first design (the flow on CGF, the Player a remote screen) and its independent review (3 blockers) are kept in §19a.4's HISTORY for the shared-world stage (T-39) |
| the batch's small items | done: CE-4806 ticked, CE-6508 filed (`406b1f9ae8`) |
| findings for other lanes | [AimedShot in the cluster](NOTE_Ui_To_Backend_AimedShot_In_The_Cluster.md) · [the forwarder drops the long-poll cursor; the replication claims](NOTE_Ui_To_Backend_Training_Forwarder_And_Replication_Claims.md) · CE-6507 = CE-3517 |
| optional | A "Trainee" perspective of the editor, for a cleaner demo: built only if the user asks |

ui is idle and waiting for a handoff.
