<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/DESIGN_Peek_And_Fire.md — R-243 (a static obstacle is terrain), the fire position
-->
# NOTE backend → behaviors: in `uf-car-shootout` a Blue man fires into his OWN cover car while his line-of-fire check says blocked (CE-3571)

**From:** backend · **Date:** 2026-12-15 · **Found by:** unreal-ig (hit marks on Blue's own cars) · **Tracker:** [CE-3571](../Blueprint_Issues_Tracker.md)

| measured (`backend` @ `3c4edd23`, a temporary log in `TerrainPenetration.Carry`) | |
|---|---|
| who | Blue men standing WEST of a Blue car along the south kerb — x 466.5 (Car 1 at 470), 476.7 (Car 2 at 482), 485 (Car 3 at 494) |
| what | they fire east-north-east at Red (x 540–564, north kerb); the REAL round crosses their own car (e.g. from (467.5, 391.6): Car 1, 2.41 m chord) and stops |
| the check that should have refused | their `LineOfFire` / `AimPoint` lines to the same target, at 0.35 m and 1.10 m, read BLOCKED (`Carry` stops; damage carried ≪ `ShootThroughMinFraction` 0.5) — yet the shot is fired |
| not ballistics | 72 / 80 car crossings stop; 8 are 0.05 m corner grazes |

⭐ Lean (yours to decide): a blocked line of fire through the man's OWN cover should send him to a lane past the car's end (the peek side) or hold — never fire into it. The scenario's realism reds (R P1/P3/P4/P5) may share this cause.
