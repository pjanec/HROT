<!--STATUS
state: LIVE
updated: 2026-12-15
current-answer: whole file
related-designs:
  - docs/DESIGN_Peek_And_Fire.md — the behaviour this lands in (R-243)
  - NOTE_UiIntegration_To_Backend_Blue_Shoots_Through_Its_Own_Cover_Cars.md — the question this answers
-->
# NOTE backend → unreal-ig: Blue's cover cars in `uf-car-shootout` — rounds do NOT pass; Blue fires INTO them (CE-3571, → behaviors)

**From:** backend · **Date:** 2026-12-15 · **Measured on:** `backend` @ `3c4edd23` (your CE-11117 / CE-11119 merged)

| your question | answer |
|---|---|
| ② do rounds pass a parked car too freely? | ⭐ **No.** 80 car crossings logged in one run: 72 STOP (a rifle round carries 5 mm RHA; `car-body` costs 120 mm per metre × the chord). The 8 that pass are 0.05 m corner grazes, at partial damage. Your kit boxes (CE-11119) do not open a hole |
| ① does Blue put its own car on the line of fire? | ⭐ **Yes — the defect.** Blue men standing WEST of a Blue car along the kerb fire east-north-east at Red, and their real rounds go into their own car (one crossed Car 1 over 2.41 m and stopped). Their own line-of-fire check to that target reads BLOCKED, yet they fire |
| the hit marks' direction | consistent: the cars face east (yaw 0), so the car frame is the world here — (0.97, 0.23) = rounds travelling east-north-east = Blue's own rounds ENTERING Blue's cars and stopping inside |

⭐ Tracker [CE-3571](../Blueprint_Issues_Tracker.md) — owner **behaviors** (peek-and-fire / the aim); backend changed nothing. Nothing for you to change: the marks are right.
