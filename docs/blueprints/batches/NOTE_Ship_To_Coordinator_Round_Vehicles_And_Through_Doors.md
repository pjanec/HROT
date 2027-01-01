<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: whole file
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
| over the Puma's ramp (⛔ corrected: NOT the Bradley's, the AAV7's or the demo APC's, TKB 2001: their ramps have no shape, their men still appear beside the hull, CE-16050) | a crossing 9 / 10 with the ramp's opening id, side 0, at a walk |
| the HMMWV's gunner, the cabin HMMWV's commander: no door named their seat | the back right door; the nearest |
| a helicopter took off as soon as the last man had his SEAT, he still at the door (found by the new check on `lc-showcase-air-ambulance`) | an aircraft on the ground waits for whoever is in its doorway |
| a wall or a parked hull in the door | another door; with a hull in every one he stays in |

⭐ New check for every lane: `{"never": {"on": "pops", "who": …}}` ([Scenario Regression](../../DESIGN_Scenario_Regression.md)).
⚠ Still at once: who boards from more than 2.5 m from his door, and one half in when the vehicle is driven off. `pops` sees both.

⭐ **For unreal-ig:** the gunner leaves and boards by door 3, the clip ends on the back right seat; the Puma's men cross with `OpeningIdPlus1` 1, `Side` 0, from the ramp's top (−3.03, 0, 0.53) to beside its foot.

## Cross-lane edits
`AirMotionSystem` (an aircraft waits at its doorway) · `SquadMarchBehavior` (a place inside a hull) · `ScenarioChecks` / `ScenarioVerification` (`pops`).

## Gates *(at `ffa9aeff09`)*
| gate | result |
|---|---|
| smoke | 78 / 78, no VOID (two lanes, 37 min) |
| CE-16047 | `wk-round-parked-cars` 29 / 29 (new) · `hv-squad-rear-ramp` 29 / 29 (its hull rows now cover the whole run) · `lc-showcase-air-ambulance` 21 / 21 |
| CE-13447 | `hv-hmmwv-doors` 22 / 22 (new) · `lc-army-doors` 18 / 18 · `lc-car-doors` 12 / 12 · `ir-air-ambulance` 8 / 8 |
| related, on earlier builds of these rows | with CE-16047: all 20 `s6-*`, 6 boarding scenarios, `ir-traffic-accident`; again with the doors: 3 `s6-*`, `hv-squad-boards-one`, `ir-traffic-accident`, `ir-incident-helicopters`, `ir-hospital-admission`, `lc-showcase-shoplifter`. `ir-incident-medics` 12 / 13, its KNOWN RED |
| strict parallel, threads 1 / 4 / 8 | clean and equal: `wk-round-parked-cars`, `hv-squad-rear-ramp`, `hv-hmmwv-doors`, `lc-showcase-air-ambulance` |
| rails | `StandingHullTests`, `VehicleOpeningsTests`, `RotorcraftModelTests`: every new rail red-proved but the gunner's door (a data rail) and the `pops` watcher's |
| reds in the rails, none from these rows | `CE13405_AThirdJoins…` (ui, CE-13453) and `CE13420_ThePlayerAtADoor…` (terrain, CE-13452), before your last merge; two `NavalLayerTests` whose terrains are not on this machine |

| still red | before these rows (`28a260fbe5`) |
|---|---|
| `uc-convoy-hit` 3 / 10 | 3 / 10: the APC is destroyed on the way (CE-16034) |
| `lc-showcase-square` 32 / 35 (not run again on the final build) | the same three rows at the same seconds |
| `uf-car-shootout` 17 / 22 | 18 / 22. The extra one: a crouched grenadier walks the same line at the same speed in both; whether an enemy sees him then differs |

Ids: CE-16050 (filed after, with CE-16034).
