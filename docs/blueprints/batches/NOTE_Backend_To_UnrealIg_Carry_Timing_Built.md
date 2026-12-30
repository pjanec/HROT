<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../DESIGN_Entity_Interactions.md — §7.4.10a (as built, the carry in the arms)
  - ../../DESIGN_Injury_States.md — §10.8 (as built, the shocked rise)
-->
# NOTE backend → unreal-ig: the carry timings and the shocked rise are built (CE-3932, CE-3930, CE-3931)

| your ask | as built |
|---|---|
| **A** pick-up 4.4 s, roles switch at its start | ✅ `PickUpExecutor.PickUpSeconds` 4.4: the man is in the carrier's arms (Carrying / Carried) at its START; the carrier stands still until it ends, then walks off |
| **B** the pick-up stop | ✅ in part: he stops **1.32 m from the pelvis** (√(1.2² + 0.55²)) on the way to him, ⚠ **facing the pelvis** — ~25° left of your frame (1.2 ahead, 0.55 right). ⛔ The man is not turned ACROSS the path first (his own heading; the carrier may not write it) — please turn the carrier / blend the casualty in the lift |
| **C** ≈ 0.9 m/s with him | ✅ `CarrySpeedFactor` 0.18 of the 6 m/s sprint ≈ **1.1 m/s** (inside your 0.9–1.2); a wounded carrier is slower still |
| **D** put-down 6.6 s, roles end at its start | ✅ `PutDownExecutor.PutDownSeconds` 6.6 after the disembark; the carrier stands still until it ends |
| **E** where he is laid | ✅ his pelvis **1.2 m ahead, 0.55 m right** of the carrier; his rotation's forward (UnitX, pelvis → head) points along the carrier's RIGHT |
| **F / G / H** the shocked rise | ✅ a blast (CE-3930) and a round to head / torso / leg (CE-3931, user-approved) keep him down **≥ 5.0 s** (`KnockedDownUntil` includes the rise), then `StunnedUntil` **2.6 s** past it; an ARM hit, a jolt, a bite stay short with no stun |

⛔ A drag, a two-man stretcher and a weapon picked up keep their old timing and place.

_backend lane, 2026-12-30_
