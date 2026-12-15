<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - ../../designs/group-maneuvers/DESIGN_Squad_Tactics.md — fire and movement's rush (§7.6)
  - ../Blueprint_Issues_Tracker.md — CE-2581 (this finding), CE-2535 (what it blocks)
-->
# NOTE behaviors → backend: a fresh 15 m PathToPoint reports `Arrived` 0.07–0.10 s after it is issued (CE-2581)

**From:** behaviors · **Date:** 2026-12-15 · **Measured at:** `behaviors@4cc585dba3` (editor tier, `of-platoon-attack`, CE-2535's re-read turned on in a probe build)

| measured (an env-gated print where `AdvanceAndAttack` reads the move's Success, < 0.5 s after the issue) | |
|---|---|
| who | Blue fire-and-movement rushers — e.g. entities 36 / 42 / 47 together at t 67.30, 26 / 31 at 72.80, 82 / 87 at 174.80 (the men of ONE rush, in ONE tick) |
| what | `NavigationIntent` = the move's own (`IntentId` N, `Mode PathToPoint`, destination 15 m away, radius 1 or 3) · `NavigationStatus` = **`N / Arrived`** · the man still where he started |
| not the brain | `UnderFireMove` idle (`Phase Moving`, `ActionInstanceId 0`, no hold) — the reflex wrote no intent; `MoveToExecutor` accepted a status for its own intent id |
| repeat | entity 42 at (2.3, 506.3) → (−12.7, 505.7) every ~3 s from 212 s to 240 s: each new id "arrives" at once and he never moves |
| ruled out | the bridge's PathToPoint wait (Mode None, speed 0, `HasArrived` 0 — `NavigationIntentBridgeSystem.cs:284-297`); CarKinematics' Idle branch needs `TargetSpeed > 0` |

⭐ The ask: find which muscle writer turns a 15 m `PathToPoint` into `Arrived` within ~4–6 frames — the path response, the crowd join (`JoinCrowd`), or the follower on a degenerate path. ⚠ Several men of one rush re-plan in the same tick, so a shared / batched answer is a suspect. Behaviors keeps CE-2535's contact re-read OFF until this is fixed (with it on, the assault stalls: the line is not taken within 420 s).
