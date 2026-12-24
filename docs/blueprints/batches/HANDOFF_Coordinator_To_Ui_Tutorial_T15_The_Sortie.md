<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R5 (this tutorial)
  - docs/designs/air-attack/DESIGN_Airfields_And_Runways.md — aero OWNS the runway, the HQ sortie and the divert (R-4431)
-->
# HANDOFF coordinator → ui: reserve tutorial R5 — T15 The sortie (CE-13186)

Dispatched at `b8e0062a7e` on `coordinator`. 🔒 User, `2026-12-24`: *"ui and tutorial seems idle"*. ui's queue is done (T5 ✅ 4/4); R5 is the last
reserve row not yet handed out (R6 T16 is the tutorial lane's, after T11). Scope frozen at the dispatch sha.

| | |
|---|---|
| **teaches (edited in the UI)** | a runway drawn as a terrain feature; aircraft parked on it; an HQ that sends a sortie at a target; the field closed mid-mission so it DIVERTS to a second field and lands there — the runway tool, the aircraft forms, the HQ's order, closing the field |
| **model scenarios** (`scenarios/demos/air/`; check them green at the start, PLAN §1) | `af-hq-sortie` · `af-divert` (also `af-sortie`, `af-takeoff`, `af-landing` if a stage is easier to copy from them) |
| **answer key** | `tut-15-the-sortie` |
| **done** | PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/TUTORIAL_T15_The_Sortie.md`, every editor gap filed AND resolved by you (R-4436), the key passes `scripts/scenario-regression.sh` |

⛔ The flight model, the HQ and the divert are aero's — a red model is a NOTE to aero. ⭐ After T15: re-run queue A's three ⚠ (M1 CE-6595, T9
CE-13017, T12 CE-6603) at your head and record what moved; the reserve is then empty — say so in your status and the coordinator will propose more.
