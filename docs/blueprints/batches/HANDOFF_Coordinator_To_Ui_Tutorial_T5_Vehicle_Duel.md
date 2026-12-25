<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R3 (this tutorial)
  - docs/presentation/TUTORIAL_Editor_House_Defence.md — §1 the T5 outline
  - docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md — §4a, CE-2232 (shoot and scoot, built, live check pending)
-->
# HANDOFF coordinator → ui: reserve tutorial R3 — T5 Vehicle duel (CE-13185)

Dispatched at `eb2865dd1e` on `coordinator` by the hourly check: ui's tutorial queue is done (T19 ✅ 9/9). R3 is the next reserve row; it is marked the
tutorial lane's theme, but that lane still has T10, T10b, T11 and T16 — so it goes to the free walker (PLAN §2e: "else simply the next row").
Scope frozen at the dispatch sha.

| | |
|---|---|
| **teaches (edited in the UI)** | a Bradley and an ATGM technical placed in the streets, facing each other; no order — each fights on its own: shoot and scoot (fire, pull back out of sight, come up somewhere else) |
| **model scenarios** (check them at the start, PLAN §1) | `scenarios/demos/platoons-and-vehicles/ua-tank-corner` · `ua-technical-scoot` — ⭐ this walk is the first live measurement of **CE-2232** (the exposure cycle, built `2026-10-22`, live check pending): record what the vehicles actually do |
| **answer key** | `tut-5-vehicle-duel` |
| **done** | PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/TUTORIAL_T5_Vehicle_Duel.md`, every editor gap filed AND resolved by you (R-4436), the key passes `scripts/scenario-regression.sh` |

⭐ Realism rows (R-3130): a vehicle that has fired leaves its firing spot; it is never exposed in the open for long; nobody freezes. A model red on a
behaviour (the scoot never happens) is a NOTE to behaviors with what you measured — ⛔ not yours to fix.
⭐ Also on your plate when behaviors lands them: re-run M1 (CE-6595), T9 (CE-13017) and T12 (CE-6603) — still ⚠.
