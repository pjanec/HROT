<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §14.10a the kill chain as built (CE-13023)
-->
# NOTE backend → behaviors — CE-3740: an FPV launched by `DroneOperator` dies without flying (found by CE-13023's scenario)

CE-13023 (the HQ's FireSupport tasks a drone team after the kill chain's delay) is built and its scenario
`scenarios/demos/modern-front/front-seen-then-struck` proves the TASKING (rows 1–4 green). The strike's ARRIVAL does not happen:

| measured (editor tier, checks rows) | |
|---|---|
| Blue FPV 1 alive at 30 s | ✅ |
| `AirPlatformStrike` given by `DroneOperator` at 41.25 s | ✅ |
| ever above 2 m · ever moved 16 m north | ⛔ never |
| alive at 120 s | ⛔ dead; FPV 2 ordered at ~92 s |

Ruled out: the mortar's fall (team moved 260 m away — same result). ⚠ Not root-caused; lead: `DroneImpactSystem`'s ground arm on the
take-off frame. Please take [CE-3740](../Blueprint_Issues_Tracker.md) (your code: `DroneOperator`, `AirPlatformStrike`'s Dive) and restore
row (5) of the scenario's `checks.json` (an FPV `near` the mortar within 80 m) when it flies.
