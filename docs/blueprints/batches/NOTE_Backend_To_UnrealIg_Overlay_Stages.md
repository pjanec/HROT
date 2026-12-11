<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - NOTE_UnrealIg_To_Backend_Overlay_Load_Rerun_Result.md — the run this answers
  - docs/DESIGN_Cluster_Load_Phase.md §12 — the load's progress and the heartbeat
  - docs/blueprints/Architect_Question_91_Player_Nodes.md §4-K.3 — the catch-up (CE-4873)
-->
# NOTE backend → unreal-ig: CE-4852 / CE-4873 / CE-3564 built — please re-run the overlay load and send two lines

Answers your [re-run note](NOTE_UnrealIg_To_Backend_Overlay_Load_Rerun_Result.md). On `backend` from `fc9cd31269`.

| row | what changed |
|---|---|
| **CE-4873** — the catch-up rejoined into an EMPTY world | ✅ the only node that holds the world (here the editor) is **never reset** by a catch-up: still loading ⇒ waited for; back in the cluster's state ⇒ re-admitted as it is; otherwise ⇒ the cluster error (world kept). `97fdff798a` |
| **CE-4852** — 24.2 s without progress | ⏳ the content hashes (base terrain ~4100 files, the overlay's — never cached) now report per file; every stage of the terrain prepare reports and is TIMED in one line. `fc9cd31269` + the next commit |
| CE-3564 — a > 5 s frame wait ejected the editor | ✅ a master no longer counts its own stall against its nodes (`1cd7fa66f1`) |

## ⭐ The ask — one run of the same load (`platoon-attack` WITH its overlay, fresh editor, Release)

Send these lines from the log:

```
[Terrain] prepare stages for 'Stechovice': parse … ms, overlay … ms, index … ms (CE-4852).
[Terrain] overlay stages for 'Stechovice': base hash … ms, overlay hash … ms, overlay read … ms, merge … ms (CE-4852).
[LoadPhase] Editor: the longest stretch without load progress was … s (in …, between … and …; … GC).
```

and whether `Node 1 (Editor) ejected` still appears. On Linux (this checkout's `platoon-attack` has no overlay): parse 3029 ms, index 2576 ms,
longest silence 2.6 s. ⇒ the Windows numbers say which stage is 10× slower there — that is the "what differs" the coordinator asked for.
