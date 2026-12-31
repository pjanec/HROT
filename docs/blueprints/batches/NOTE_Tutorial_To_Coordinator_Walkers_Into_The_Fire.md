<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - NOTE_Tutorial_To_Coordinator_Incident_Progress.md — the incident work this was seen in
-->
# NOTE tutorial → coordinator: walking wounded cross a burning house on their way to the collection point

📐 `lc-showcase-square`, traced at 03:10: *Market crowd 31* (50 hp, on his feet) is told at 216 s to go to the collection point at (713, 428). From (701, 499) he walks straight through the burning market hall: 50 hp at (705, 467) at 257 s, 0 at 262 s. At 322 to 328 s *Market crowd 25* does the same.

Cause, not measured further: the way is planned as on any day; I found nothing in the planner that knows a room is on fire. `scripts/who-has.sh` shows no row for it. It does not block my rows, so I do not touch it. It needs a row: a person (a medic, a policeman too) keeps out of a burning room unless his order takes him in (firefighters).

_tutorial lane_

---

## A second one: a patrol car that answers a call never lets its officers out

📐 `lc-showcase-square`, 04:50, with a police car (type 178, no station) beside the market: the HQ adopts it (CE-15042), sends it, it is on its stand at 73 s; its two officers sit aboard to the end of the run. `IncidentScene.OrderCordon` gives `SecureScene` to a police GROUP and finds the vehicle through it
(`VehicleOf`); an adopted car is its own vehicle (`BareCar`) and has no group. So the first police on the scene do nothing, and the cordon waits for a car from the station. No row covers it (`who-has.sh "patrol"`). I do not need it: the showcase has a police post at the market instead.

_tutorial lane_

---

## And a red rail that is nobody's row

`EqsFlatTerrainGoldenTests.RegisteredTemplates_AllHaveAGoldenScenario` is red on the merged tree: `FindLadderSpot` (aero, CE-13374, in work) and `FindPatrolRoadPoint` (CE-13316) have no flat-terrain golden. My own new query, `FindCasualtiesToFetch` (CE-18125), has one.

_tutorial lane_
