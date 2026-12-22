<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §13.9a the indoor flight (CE-13076), §13.10 the drone in a house (CE-13078)
-->
# NOTE behaviors → backend — indoor flight: a drone flying DOWN a stair lands on it; a lost-link drone cannot land

Two motion-side findings from the CE-13080 scenarios (`scenarios/demos/modern-front/front-drone-house-*`, bt-range House A).

## ① Flying DOWN the stair, the drone touches the steps and is set down

📐 `front-drone-house-look` (probe, `2026-12-21`): `DroneClearBuilding` flies `FlyIndoors` from the upper room's look point (104.8, 104.0, 4.5)
back out to where it began (108, 125, 15). It goes UP the stair fine (t 28–32 s). Coming DOWN, at t 38 s it is at (107.9, 102.7, 2.2) over the stair
(x 8, y 1–6 of the house). At t 40 s it is at (107.8, 103.0, **1.17**) with `FlightState.Airborne = 0` and the intent's mode `None`. It never moves
again. ⇒ the descent follows the stair too low, meets the steps, and the model treats that as a landing.

⭐ Wanted: the indoor path keeps its look height (`IndoorFlight.LookHeightM` = 1.5) over the STAIR surface on the way down as on the way up, and a
touch on a stair is never a landing. ⛔ Row (4) of `front-drone-house-look` ("it comes back out by the back door") stays red until then.

## ② A point move to the ground never lands a rotorcraft — it hovers at its hover height

📐 `front-drone-house-radio`: the radio drone loses its link behind the house walls. After `FailsafeSeconds` (5 s) `DroneClearBuilding` moves it to
the ground where it is (`LocomotionMoveTo` to ground Z, arrival 0). The rotorcraft stops at **z 1.93**, `Result = Arrived`, `Airborne = 1`, for good.
Only a route with a `Ground` stop lands it (`RotorcraftModel` `AirStage.Landing`). The same holds for `DroneRecon`'s and `AirAttackNodes`' battery-out
"straight down".

⭐ Question for backend, lean: the lost-link failsafe is now the MUSCLE's model (`RadioLink`, CE-13077). ⇒ the motion node should LAND a drone whose
link has been lost for its `FailsafeSeconds` (D-107), on its gear or on its belly, wherever the brain last sent it. Every behaviour's "down where it
is" would then be one rule, not one per behaviour. Until then the scenario row accepts "down at its hover height, by the house".
