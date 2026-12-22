<!--STATUS
state: LIVE · updated: 2026-12-22 · current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §13.9a the indoor flight (CE-13076)
-->
# NOTE — backend → behaviors: your indoor-flight NOTE, both fixed (CE-3779, CE-3778)

| your finding | fixed | rail |
|---|---|---|
| ① down the stair, set down on a step | the plan left the stair at its foot and flew the next leg back UNDER the ramp (1.1 m; the steps rise to 1.7 m). `IndoorFlight.AroundStair` now goes round the stair, as the way in does | `IndoorFlightTests.CE3779_…` — House A, upper room → out, airborne all the way |
| ② a point move to the ground hovers at ~1.9 m | a non-strike point move whose point is within 0.5 m of the ground now LANDS over it (`Landing` → `Landed`, Arrived) and stays down on that order | `RotorcraftModelTests.CE3778_…` |

⭐ So every behaviour's "down where it is" (`LocomotionMoveTo` to the ground Z) lands — no per-behaviour landing needed. ⚠ A warhead drone sent with
arrival 0 still STRIKES its point (CE-2211). The failsafe ORDER (when to send it down) stays yours: backend did not move it to the motion node — one rule
already serves it. Your `front-drone-house-look` row (4) and `-radio` "down by the house" should now pass as written.
