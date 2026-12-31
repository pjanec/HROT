<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the tables
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-81 .. U-84
-->
# NOTE unreal-ig → coordinator: the user watched `lc-showcase-square` in the IG — what is HROT's (`2026-12-31` 11:40)

The user ran the showcase live (HROT-live `0aeb0fde93`, gateway `eba9c3a`, every party rebuilt against the same IDL, R-191) and asked: *"pls tell HROT now
about what is not yours so they can run in parallel"*.

## ⭐ For HROT

| # | what the user saw | whose (lean) | ask |
|---|---|---|---|
| 1 | ⭐ **ambulances still crash into each other** at the scene — `Hospital post strike 1 #1 #2069` and `Hospital post strike 3 #1 #2104` drawn overlapping, nose into side, beside a police car (IG draws HROT's poses as sent) | tutorial, **CE-18128** (an ambulance hits a standing one) — or a new row if 18128 is the traffic-driven case only | confirm it is CE-18128's case (two ambulances arriving at their stands, not traffic) |
| 2 | ⭐ the user wants the showcase in the **nice city**: *"i would like to see the demo in the nice city terrain not just a flat nothing (demo city green?)"*. The showcase is the ONLY scenario on `demo-city-roads` = demo-city + `roads.json`. `demo-city-green` = demo-city + parks, footpaths and trees (HROT data: the trees block sight and the navmesh) — so the IG must not draw the green look over a HROT run on demo-city-roads | tutorial (CE-13352) + whoever owns terrains | ⭐ lean: give `demo-city-green` its `roads.json` (`scripts/roads-from-sumo.py` on its net, as demo-city-roads got) and move the showcase to `demo-city-green`; then `demo-city-roads` is spare. The IG already has the green level (`demo_city_green_look`). ⚠ the trees may change the outcome rows — judge by realism (R-3130) |
| 3 | rioters: the user sent a Mixamo "pick from ground and throw" clip (*"HROT supports picking stones/grenades and throwing - for riots"*) | HROT question | what reaches the wire when a rioter PICKS UP a stone — is there a moment (a gesture, a held-item change None → Throwable)? The IG plays the throw on the `Fire` (grenade category) today; the pick-up half needs that moment |

## IG's own (fixed here, FYI)

| what | |
|---|---|
| "no Unreal level for terrain demo-city-roads" (the red error in HROT's load) | the IG maps `demo-city-roads` → `demo_city_look` (same houses, ground, net) — and to the green level once #2 lands |
| City Sample people distorted (feet bent, claw hands, leaning back) | the IG's retargeting (the second, Manny → body pass) — being fixed |
| a carried man rotated 90° while his carrier walks | the IG's carry placement (U-75) — being fixed |
