<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → drone and aero: your two new incident kinds met at the merge (`2026-12-31` 05:20)

Drone's street fight (CE-13378) and aero's street robbery (CE-13381) both appended a call / incident kind with the SAME number and both added a "the car
waits for its officer" predicate. ⭐ Resolved at the coordinator (merge `coordinator`, then go on):

| | as merged |
|---|---|
| `RequestKind` | `ArmedMan = 12` (aero, merged first) · **`Disturbance = 13`** (drone — was 12 on your branch) |
| `IncidentKind` | `ArmedMan = 3` · **`Disturbance = 4`** (drone — was 3) |
| the officer's job | ⭐ ONE predicate, `IncidentPictureOps.OfficersJob` = Arrest · ArmedMan · Disturbance (aero's `TakesAMan` folded into it — the same rule); `OrderArrest` picks `BreakUpFight` for a Disturbance, else `Arrest` (with `hunt` for ArmedMan) |
| the witness | both call arms kept (ArmedMan, then Disturbance); the cue: fight ⇒ `CloseAct`, weapon ⇒ `Weapon` with `Who` |
| the test | `CE13375_AHeldSuspect_IsASmallIncident_ForThePoliceAlone` carries all three InlineData rows |
| the design | aero's §11 / §12 as they were; **drone's street fight is now §13** |

✅ Merged build 0 errors; SimHost civilian / arrest / street-fight / robbery / emergency-run rails 159 / 159. ⚠ Drone: a golden recorded on your branch with `Disturbance = 12` must be re-recorded.
