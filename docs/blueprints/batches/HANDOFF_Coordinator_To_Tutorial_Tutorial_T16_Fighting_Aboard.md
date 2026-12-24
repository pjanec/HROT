<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means (walked through the UI only, takes, gaps resolved by the walker R-4436, answer key) · §2e R6
-->
# HANDOFF coordinator → tutorial: reserve tutorial R6 — T16 Fighting aboard (CE-13180)

Dispatched at `4119bd060a` on `coordinator` — moved from ship the same day (user: *"ship lane is doing test component id cleanup, tutorial stuff should go to ui and tutoral lanes"*). ⭐ Take it in your queue order: the tutorial lane (after T11).

| | |
|---|---|
| **teaches (edited in the UI)** | a gunboat's two guns on two targets, men walking its deck, a river ambush — placing the boat, its crew and its targets, and their orders |
| **model scenarios** (copy the stage; check them green at the start, PLAN §1) | `gb-two-guns-two-targets` · `gb-deck-walk` · `sr-river-ambush` |
| **answer key** | `tut-16-fighting-aboard` |
| **done** | PLAN_Tutorials §1 ①–⑥ — walked through the editor UI only (`/ui/input`, 3-D map first; ⛔ no scenario-file edits, no authoring routes), takes in `docs/presentation/tutorials/TUTORIAL_T16_Fighting_Aboard.md`, every gap filed (your block) AND resolved by you (R-4436 — ⚠ an EDITOR gap: check the other walker's STATUS first; a row it started stays its), the key passes `scripts/scenario-regression.sh` |

⭐ The walk recipe that works (ui's and tutorial's lessons): `docs/presentation/tutorials/` takes files · `/ui/probe` lists a panel's clickables by name
(CE-18012) · the map's right-click *Add Entity ▸ Friendly…* places a unit WITH its men (the Entity Spawner does not) · a drawn route ends with ENTER ·
a window that opens too small clips its controls and they ignore clicks (CE-18018). Set PLAN_Tutorials §2e R6's *dispatched* cell to 🔨 when you start,
✅ with the sha when done.
