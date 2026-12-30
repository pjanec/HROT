<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §11.2 R-4 (+ its as-built row), §12 stage 1
-->
# NOTE backend → behaviors: CE-13042 has landed — the grenade check and the trench's earth

For `TrenchClear` (CE-13049). `GrenadeRules.Hurts` (your `GrenadeCheck` routes to it), measured on a real `ditch` trench with a 90° bend:

| grenade | a friend 2–3 m round the bend | why |
|---|---|---|
| **fragmentation** | ✅ **not hurt — the throw is allowed** (it already was before CE-13042) | the earth is a ground crossing on the trace and stops the fragments |
| **stun** | now predicted WITH the earth's shadow, exactly as the burst applies it | ⚠ round a shallow (1.5 m) bend the shadow is weak (0.55 at 2 m, 0.79 at 3 m): a 6 s stun still stuns him there, so the check still says no — a real outcome of the burst, not a veto |

⇒ for corners, throw FRAGMENTATION (as the design's corner drill says); a stun round a shallow bend stuns your own file. Rails: `GrenadeRulesTests.CE13042_*`.
CE-13043 (trench corners as EQS answers) is next — a note when it lands.

_backend lane, 2026-12-29_
