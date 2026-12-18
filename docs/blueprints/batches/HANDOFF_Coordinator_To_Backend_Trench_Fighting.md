<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/DESIGN_Trench_Fighting.md — THE design (R-4412…R-4415); §12 the stages; §11 the independent review's corrections
  - docs/designs/air-attack/DESIGN_Radar_SAM.md — EmitterLocatingSystem (CE-4617), reused for the jammer
  - docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md — the drone team post (CE-13027) is a bunker (CE-13045)
-->
# HANDOFF coordinator → backend — trench fighting: the foundations, bunkers, the hand jammer, natural cover (7 items)

**Dispatched at `c8c7a4be5b` + the commit that adds this file** (coordinator). Scope frozen there; later documents FYI; stop an invalidated item, never the
batch (R-106). **Merge first:** `coordinator`.

🔒 Basis: [DESIGN_Trench_Fighting](../../designs/modern-front/DESIGN_Trench_Fighting.md) — every decision approved (R-4412…R-4415): *"U-1 and U-2 approved. pls break the work to stages and tasks"*.
⭐ Read §11 first: the independent review corrected three things this queue builds on (direction finding EXISTS — reuse `EmitterLocatingSystem`;
the trench heading goes in `SignatureToken`, never `Flags`; the grenade check must count the terrain shadow).

⭐ **Order — Stage 1 FIRST, it is all behaviors waits for:**

| # | item | stage | rows / rails |
|---|---|---|---|
| **T-1** | **CE-13042** — `GrenadeRules.Hurts` counts the terrain shadow | 1 | rail: a thrower 3 m from a bend may throw round it; the room-drill rails still pass |
| **T-2** | **CE-13043** — `TrenchSections`, cover kinds 3–6, EQS `TrenchAhead` / `TrenchCornersNear` / `TrenchDistance` | 1 | rails (one point per leg; nearest first; the heading in `SignatureToken`; a rail pins no other test in the trench templates) |
| **T-3** | **CE-13045** — bunkers (one room, sunk to the boards, door on the trench) | 3 | rails; then the drone team post (your CE-13027) is built AS a bunker |
| **T-4** | **CE-13044** — the hand jammer; the emission record on every jammer; on / off by command; friendly EW (U-1: downs its own side's radio drones unless the scenario says "coordinated"); located after 30 s (U-2) | 3 | `front-jammer-tracked`, `front-jammer-vs-fibre`; ⚠ re-check `front-fibre-vs-jammer` and every jammer scenario under U-1 (realism rows strict, outcome rows re-worded if needed — R-3130) |
| **T-5** | **CE-13046** — fallen trunks as logs + an authored fallen-trunk feature | 4 | rail + a tree-line scenario |
| **T-6** | **CE-13047** — the cover database refreshed per cell (copy, swap in the serial pre-pass) | 4 | rail (a new log's cover points appear; the EQS thread never sees a half-built cell) |
| **T-7** | **CE-13048** — the foliage factor (summer / bare / burnt) + a scenario season | 4 | a `front-line-terrain` variant: a man in a bare / burnt tree line is seen sooner |

⚠ Where this meets your queued drone-war items: do T-1 and T-2, then T-3 before the drone team post (CE-13027); T-4 may share work with CE-13024.
⚠ Parallel rules and stepped-hash on one scenario; R-4405 (no terrain read in a brain). Report per the gate contract (rule 8).
