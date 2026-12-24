<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means (walked through the UI only, takes, gaps resolved by the walker R-4436, answer key) · §2e R1
-->
# HANDOFF coordinator → drone: reserve tutorial R1 — M3 Soldiers vs drones in a trench (CE-13181)

Dispatched at `3cbada2fc6` on `coordinator`. 🔒 User, `2026-12-24`: *"check lanes maybe something … unblocks something else"* — you are free, and this tutorial is
your own ground. ⭐ **Start it after CE-6614** (your bank-cut sweep and its notes are finished first).

| | |
|---|---|
| **teaches (edited in the UI)** | the drone threat placed over a defended trench (a recon drone overhead, an FPV at the machine gunner); the sky-watcher, who may fire at what (R-4420), the hand jammer |
| **model scenarios** (copy the stage; check them green at the start, PLAN §1) | `front-hold-fire` · `front-trench-assault-under-drone` · `front-jammer-burst` (and the M-series shape, `TUTORIAL_Modern_Front.md` §1) |
| **answer key** | `tut-m3-soldiers-vs-drones` |
| **done** | PLAN_Tutorials §1 ①–⑥ — walked through the editor UI only (`/ui/input`, 3-D map first; ⛔ no scenario-file edits, no authoring routes), takes in `docs/presentation/tutorials/TUTORIAL_M3_Soldiers_Vs_Drones.md`, every gap filed (your block) AND resolved by you (R-4436 — ⚠ an EDITOR gap: check ui's and tutorial's STATUS first, they walk the same editor; a row they started stays theirs), the key passes `scripts/scenario-regression.sh` |

⭐ The walk recipe that works (ui's and tutorial's lessons): `docs/presentation/tutorials/` takes files · `/ui/probe` lists a panel's clickables by name
(CE-18012) · the map's right-click *Add Entity ▸ Friendly…* places a unit WITH its men (the Entity Spawner does not) · a drawn route ends with ENTER ·
a window that opens too small clips its controls and they ignore clicks (CE-18018). Set PLAN_Tutorials §2e R1's *dispatched* cell to 🔨 when you start,
✅ with the sha when done.
