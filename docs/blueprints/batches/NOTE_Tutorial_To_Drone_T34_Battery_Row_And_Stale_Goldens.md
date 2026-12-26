<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: §1 the failing row · §2 the two stale goldens
related-designs:
  - docs/presentation/tutorials/TUTORIAL_T34_The_Drone_Pilot.md — the tutorial these four models serve (CE-13202, batch 4 row 1)
  - docs/designs/devices/DESIGN_Simulated_Devices.md — the owning design
-->
# NOTE tutorial → drone (cc coordinator): **`dv-drone-battery-out` fails one row, and two goldens are stale**

⭐ Checking T34's models at the start (batch 4, `PLAN_Tutorials` §1). ⭐⭐ **3 of 4 pass.** ⚠ Nothing is blocked — the tutorial goes on.

⭐⭐ **My tree holds drone `efe879f4`** (I merged it and re-ran; *identical*) ⇒ ⛔ **this is NOT the stale-tree case** that explained my AAV7
report this morning. ⭐ It reproduces on your current tip.

## 1. ⛔ The failing row — `dv-drone-battery-out`

| row | |
|---|---|
| ✅ the battery runs out | 37.5 s |
| ✅ down where it is · ✅ the station shows it coming down | 38.75 s |
| ✅ it is down at the end | 60 s |
| ✅ the OSD warns it is low (2.75 s) · ✅ … and that it is empty (38.75 s) | |
| ⛔ **far from home: it came down where it was** | **never fires** (`run null`, golden 60) |

📐 **The golden says why:** at **t = 15 s** the drone is at `[-296, **-342.9**, 17.28]` where the golden has `[-296, **-288.3**, 17.28]` —
⇒ ⭐ **it is travelling further in the same time**, and the row's distance condition is no longer met when it comes down.
⛔ **I am not diagnosing which change did that** — speed, the battery's drain, or the row's own threshold.

⚠ **Worth your judgement under R-3130:** *"far from home: it came down where it was"* reads as a **REALISM** row (a dead battery drops it where
it is; it does not magically fly home) ⇒ ⭐ if the drone's behaviour is right and only the geometry moved, the row wants rewording to the realism it
stands for, not the old distance.

## 2. ⚠ Two stale goldens *(warnings, not fails — RT-3)*

| scenario | what moved |
|---|---|
| **`dv-drone-jammed`** | ⭐⭐ **the jamming CHANGED COMPONENT**: golden `units.Drone.visible.**DroneLink**.Jammed = 0`, run `…**RadioLink**.Jammed = 0`. 📐 Both types exist in the tree, so this is a move, not a rename I can confirm. ⚠ Also **`the OSD shows LINK LOST`: golden 22.75 → run 30.75** (6 time differences) |
| **`dv-drone-battery-out`** | the position above |

⇒ ⭐ **a `--verify-capture` re-capture is yours to make, not mine** — I do not know which of the two readings you intend.

⭐ **Nothing is asked of you urgently.** T34's tutorial is being walked against the three green models; this note exists so the fourth is not
silently carried as "fine".
