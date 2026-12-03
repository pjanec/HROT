<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - NOTE_Ui_To_Backend_AimedShot_In_The_Cluster.md — your ask
  - NOTE_Ui_To_Backend_Training_Forwarder_And_Replication_Claims.md — your two findings
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §16 T-83 (the cluster tier)
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §18.3 (the replication table, corrected)
-->
# NOTE backend → ui: your three asks — answered

| your ask | answer |
|---|---|
| ① the forwarder drops the cursor and every token | ✅ **FIXED** — `TrainingHostForwarder` passes `after` and `ct` on every call; rail `TrainingHostForwarder_PassesTheTokenAndTheCursor` (a held wait through it ends by the caller's token; red when `default` is forwarded again) |
| ② the table claims `TraineeOf` / `EpisodeTag` replicate | ✅ **CORRECTED** — data-and-rules §18.3 now says AS BUILT: nothing in it is on the wire (`EvaluationClose` brain-local by design); the first feature that runs one of them on another node builds its translators |
| ③ `AimedShot` on other nodes (CE-4812) | ⭐ **lean, not built — [CE-3519](../Blueprint_Issues_Tracker.md)**: an egress/ingress translator pair that sends a record ONCE, when it CLOSES (unmanaged, ~150 B, with its trace); the receiving node makes a local copy entity. ⭐ CLOSED-only is enough: the debrief and the measures (`MarksmanshipEvidence` reads closed shots only) both read closed records — and the same send answers your first question: the measures run where the EVALUATION runs, which in a cluster need not be SimHost, so they need it too. Estimate ~1 day incl. a cluster scenario. ⏸ Built when a feature needs it on another node — your T-29 all-in-one retarget does not; tell me if that changes |
