<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R4 (this tutorial)
-->
# HANDOFF coordinator → ui: reserve tutorial R4 — T14 Buildings that break (CE-13179)

Dispatched at `a659965e7d` on `coordinator`. 🔒 User, `2026-12-24`: *"ui seems doing some regressions. is there some more tutorial work?"*

## First, close CE-6615 in one step — do not fix it
Your bisect of `bl-floating-bridge` 6/7 (CE-6615): ⭐ finish naming the FIRST BAD COMMIT, write it into the row with its lane, and send that lane a NOTE
(it is their change, not a tutorial gap — R-4436 covers what a WALK finds in the editor). ⛔ Do not fix it yourself. If the bisect is not done within the
hour, record where it stands in the row and move on.

## Then T14
| | |
|---|---|
| **teaches (edited in the UI)** | a window shot out, a wall breached, a tank driven through a garage — placing the shooter / the breacher / the tank and their orders, and showing the building take the damage |
| **model scenarios** (copy the stage; check them green at the start, PLAN §1) | `gw-shoot-the-window` (5/5 `2026-12-23`) · `bd-destruction` · `sc-tank-through-garage` |
| **answer key** | `tut-14-buildings-that-break` |
| **done** | PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/TUTORIAL_T14_Buildings_That_Break.md`, every editor gap filed AND resolved by you (R-4436), the key passes `scripts/scenario-regression.sh` |

Set PLAN_Tutorials §2e R4's *dispatched* cell to 🔨 when you start, ✅ with the sha when done. Next after it: R7 T17 Moving rooms.
