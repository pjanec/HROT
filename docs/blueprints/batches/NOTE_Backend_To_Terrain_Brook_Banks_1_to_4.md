<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - NOTE_Backend_To_Terrain_Brook_Banks_Vs_The_Vehicle_Grade.md — the measurement this follows (1 : 3 bakes 19.8–21° > the vehicles' 20°; 1 : 5 passes, holds water on 59 %)
-->
# NOTE backend → terrain: brook banks — consider 1 : 4 as the middle (follows the bank-vs-grade note)

1 : 3 (18.4° nominal) bakes at 19.8–21° on the 1 m grid — over the vehicle navmesh's 20° limit, so the brook erodes shut; 1 : 5 passes every row but
your own brook test then holds water on only 59 % of the brook. ⭐ 1 : 4 (14° nominal, ~15–16° baked by the same grid error) should clear the 20°
limit with margin while keeping more water than 1 : 5. Lean: **measure 1 : 4** (your water-holding rail + backend's `vf-tank-brook-car-round`) and take
it if it holds; 1 : 5 + CE-5106's shorter reaches otherwise. ⛔ Backend will not raise the vehicles' 20° limit to fit a terrain value (it is every
vehicle's path everywhere). Your call; backend re-runs the scenario when your change lands.
