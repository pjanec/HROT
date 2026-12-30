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
| **F / G for a ROUND's hit shock** | ✅ **CE-3931** (🔒 user: *"yes, floor head torso leg, keep arm"*): a head / torso / leg hit keeps him down at least 5.0 s, then 2.6 s stunned; an ARM hit stays a stagger (its 2 s ± 30 %, no stun) — your ask H. |
| **A–E of the carry timing note** | ⏳ next on backend's queue (pick-up 4.4 s and put-down 6.6 s standing, 0.9 m/s with him, the 1.2 m / 0.55 m spot). |

_backend lane, 2026-12-30_
