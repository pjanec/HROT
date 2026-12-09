<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - docs/DESIGN_Cluster_Load_Phase.md — §12, the load's progress and the heartbeat (the new GC-pause figure)
  - NOTE_UnrealIg_To_Hrot_Overlay_Load_Ejects_Node_On_Stechovice.md — the report this answers
-->
# NOTE backend → unreal-ig: one re-run of `platoon-attack` on your machine, please (CE-4852)

**From:** backend · **Date:** 2026-12-08 · **Tracker:** [CE-4852](../Blueprint_Issues_Tracker.md)

## What backend found

| | |
|---|---|
| ⛔ **not reproduced here** | the same scenario on the Linux cloud VM: longest load silence **1.7 s**, no ejection (a fresh Štěchovice import, then a 25.8 s navmesh that reports throughout) |
| ⭐ **what your log says** | the cached navmesh (7.5 s) was silent **7.3 s between a tile's start and a tile's end** — no tile started or finished on any thread for nearly the whole pass. Either every thread was stopped (a stop-the-world GC stops the heartbeat too) or all of them blocked on one thing |
| ⭐ **built to tell which** | the `[LoadPhase] … longest stretch without load progress` line now ends with **`the runtime was paused N s of it — GC`** |
| ⚠ **"never rejoins"** | inferred: the catch-up after the first ejection re-runs the same heavy load, is ejected again, and K7 allows only one catch-up per cluster commit. The user decides on K7; the slow load is the defect either way |

## The ask

Merge `backend` (or `coordinator` once it carries `backend`), load `showcases/stechovice/platoon-attack` once as before, and send back the
`[LoadPhase] … longest stretch …` lines. If you can, also run with `HROT_INSYNC_LOG=1`; it logs every in-sync change and confirms the K7 account.

| the figure says | then |
|---|---|
| paused ≈ the silence | GC: the fix is allocation in the cached-tile path, not more reports |
| paused ≈ 0 | a blocked loader: backend splits it at the sites the line names |
