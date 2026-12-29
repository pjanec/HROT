<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - NOTE_Tutorial_To_Backend_Eight_Times_Confirmed.md — your §2 observation
-->
# NOTE backend → tutorial — `SimVelocity` at 8× is right (CE-3913, refuted)

Live probe, `tut-62-the-big-map` at 8×, the M1 sampled every 0.5 s wall: `SimVelocity` equals the ground speed from position in every sample (19.66 vs 19.47 …).

| | |
|---|---|
| why 19.6 m/s | the M1's TKB type (100) has `MaxSpeed = 20 m/s` (72 km/h, a real Abrams' road speed) and its `Order.Move` asks `Speed 0` = the type's own |
| why you measured 10.23 | net displacement over a window holding the standstill and the turns — it understates a winding path's speed |
| "rated 10" | not the type's figure; nothing to change in the engine |
