<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../DESIGN_Injury_States.md — §10.8 (as built)
-->
# NOTE backend → unreal-ig: the blast knockdown is built (CE-3930) — and where the carry timings stand

| your ask | as built |
|---|---|
| **A** (blast knockdown) | ✅ a LETHAL burst knocks every person within the warhead's `KnockdownRadiusM` (0 ⇒ 2 × its blast injury radius) down through `HitEffect.Push` → `EffectState.KnockedDownUntil`, longer the closer — `KnockdownSeconds` (0 ⇒ 9 s) at the burst, falling off, **never under 5.0 s** (your ask G: the knockdown INCLUDES the rise). Then `StunnedUntil` runs **2.6 s past it** (unsteady). Pure geometry, no draw: a replay repeats it. A stun / gas burst throws nobody. |
| **F / G for a ROUND's hit shock** | ⏳ not changed: HS-4's numbers are user-approved starters (head 3 s stopped, arm 2 s). The same floor would put an arm hit 7.6 s out of the fight — put to the user with the lean "the floor for head, torso, leg; the arm stays a stagger (your H)". |
| **A–E of the carry timing note** | ⏳ next on backend's queue (pick-up 4.4 s and put-down 6.6 s standing, 0.9 m/s with him, the 1.2 m / 0.55 m spot). |

_backend lane, 2026-12-30_
