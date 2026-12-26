<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R19–R23 (batch 4)
-->
# HANDOFF coordinator → ui: tutorial batch 4 — take these IN ORDER, now

Dispatched at `7bb3ef7abd` on `coordinator` by the hourly check: ui finished batch 3 (T20–T25, all keys green and re-verified here). Per the user
(`2026-12-24`: *"propose tutorials now the ui and tutrial lanes will pick it using their hourly wakeups"*) ⇒ start the next row yourself; set its PLAN §2e
cell to 🔨 / ✅ as before. Scope frozen at the dispatch sha. Ground, buildings and people — all yours.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R19 **T29 Clearing a house** (CE-13197) | a squad told to clear a house: it stacks at the door, takes room by room, meets defenders — the clear order, the doors, the defenders placed in the UI | `bc-house-clear · bc-room-clear · bc-house-defended · bt-doors` | `tut-29-clearing-a-house` |
| 2 | R20 **T30 Shaping the ground** (CE-13198) | a dozer breaches a wall and shapes the ground; a squad crosses a danger area under the new cover — the ground tools and the dozer's order | `tt-ground-shaping · tt-dozer-breach · va-dozer-breach-wall · ua-squad-danger-crossing` | `tut-30-shaping-the-ground` |
| 3 | R21 **T31 Fire and movement** (CE-13199) | a squad crosses open ground by bounds: one team covers while the other moves; fire distributed over the targets — the squad's order and its tactics settings | `ua-bounding-overwatch · ua-fire-and-movement · ua-squad-bound-open-ground · ua-fire-distribution` | `tut-31-fire-and-movement` |
| 4 | R22 **T32 Blow the bridge** (CE-13200) | engineers blow a bridge; a column finds the gap too wide and recovers another way — the demolition order and what the column does | `bl-blow-the-bridge · bl-too-wide · bl-recover` | `tut-32-blow-the-bridge` |
| 5 | R23 **T33 The trainee's devices** (CE-13201) | what a trainee operates, set up in the editor: a laser designator guiding a bomb, a remote weapon station laid on a target, range targets — placing the device and the station | `dv-ltd-procedure · dv-ltd-guided-bomb · dv-rws-look-lay · dv-range-targets` | `tut-33-the-trainee's-devices` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by
you (R-4436), the key passes `scripts/scenario-regression.sh`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows where a cue exists (R-3130).
