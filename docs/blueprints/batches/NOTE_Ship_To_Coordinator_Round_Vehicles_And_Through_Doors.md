<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: whole file (⏳ the gates at the end fill in when the smoke is through)
related-designs:
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5n: round a vehicle that stands
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h.3: through the doors
-->
# NOTE — ship → coordinator: people walk round vehicles (CE-16047), and use their doors (CE-13447) (`2027-01-01`)

## CE-16047
Every walker goes round a land vehicle that stands and (your 16:50 note) an aircraft on the ground, by its body; the bearer with his casualty walks by the same code. Boarding's own way round (CE-13421) is retired. A squad's place inside a parked vehicle files its man on the lead's trail. ⛔ Personal space, the watchdog and `AllowReplan` are untouched (R-4473).

📐 Cost (Debug, one thread, 300 walkers among 200 cars): 2.6 ms a tick against 1.4 at 30 m spacing, 4.0 against 2.5 packed at 9 m; 0 B.

## CE-13447
| they appeared beside it, or in it, when | now |
|---|---|
| it rolled | they wait until it stands; an order given up is not carried out at the next halt |
| "everyone out" with one who cannot walk: all of them | only he |
| over a ramp with no deck (Puma, Bradley, AAV7) | a crossing 9 / 10 with the ramp's opening id, side 0, at a walk |
| the HMMWV's gunner, the cabin HMMWV's commander: no door named their seat | the back right door; the nearest |
| a helicopter took off as soon as the last man had his SEAT, he still at the door (found by the new check on `lc-showcase-air-ambulance`) | an aircraft on the ground waits for whoever is in its doorway |
| a wall or a parked hull in the door | another door; with a hull in every one he stays in |

⭐ New check for every lane: `{"never": {"on": "pops", "who": …}}` ([Scenario Regression](../../DESIGN_Scenario_Regression.md)).
⚠ Still at once: who boards from more than 2.5 m from his door, and one half in when the vehicle is driven off. `pops` sees both.

⭐ **For unreal-ig:** the gunner leaves and boards by door 3, the clip ends on the back right seat; the Puma's men cross with `OpeningIdPlus1` 1, `Side` 0, from the ramp's top (−3.03, 0, 0.53) to beside its foot.

## Cross-lane edits
`AirMotionSystem` (an aircraft waits at its doorway) · `SquadMarchBehavior` (a place inside a hull) · `ScenarioChecks` / `ScenarioVerification` (`pops`).

## ⏳ Gates
