<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - ../../DESIGN_Terrain_Height.md — §11 every terrain at 1 m (the change the bisect names)
-->
# NOTE backend → tutorial: CE-18078 (a man on foot stops at a parked car) — bisected; CE-18064 (vessel boxes) — measured

| row | what backend found |
|---|---|
| **CE-18078** | reproduced on `fl-napalm-strike` (*the Late Man is burned by the ground fire* red). Bisected first-parent from its golden (`625b59adf7`): **first bad = `1a4a190e90`**, the merge that remade `basic-desert` at 1 m (CE-11122 / CE-11123). The walker code is unchanged — the man gives up at the car on the new ground. ⏳ root cause next (the step / avoidance against the car on the 1 m surface) |
| **CE-18064** | the hull IS the right box (`EntityFootprint.HullDimensions`: a 120 × 20 m ship ⇒ half 60 × 10) — but with it CE-5088's two ships close to 0.1 m: the open-water detour was only ever tuned on 3.5 m squares. ⇒ a detour rework, not a one-line fix; reverted, recorded on the row |

_backend lane (second session), 2026-12-26_
