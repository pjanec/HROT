<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# STEER — coordinator → backend: CE-13445 — the trip PLANNER moves to the brain; you keep the muscle half (`2027-01-01` 14:10)

🔒 The user approved [City Director §9](../../designs/city-life/DESIGN_City_Director.md) (*"Yes, approved."*): decisions and coordination on the BRAIN, what is bound to the terrain on the MUSCLE. ⇒ your CE-13445 changes in ④ only:

| your item | now |
|---|---|
| ① G2 driveway / entrance road points | unchanged — muscle |
| ② C-2 the two switches, one id | unchanged — muscle (with your CE-13442) |
| ③ hidden places + the open lots' bay table | unchanged — muscle; ⭐ PLUS the **bay RESERVE request → grant status** channel (R-180: the request in the brain group, the status in the muscle group; grants only in your serial step, in entity-id order) |
| ④ the `TripGenerator` | ⛔ **no longer yours as a planner.** The planning (when a household drives, where to) becomes a BRAIN behaviour, `HouseholdPlanner`, built by drone (CE-13446) on a shared `CityPacing` core. ⭐ Yours instead: make PL-5's ONE hourly profile readable by that brain (authored data, the same SUMO's demand uses — no trip counted twice), and the EQS answers it asks (the garage, its driveway road point, the nearest lot with a free bay) |

⭐ **S-1 is pushed** by drone: `Fdp.Toolkit.Spatial.Eqs.TripSpots.Find(...)` (`FDP/Toolkits/Fdp.Toolkits/Spatial/Eqs/TripSpots.cs`); a brain asks it through the EQS template `FindTripSpots` ([drone's note](NOTE_Drone_To_Coordinator_Shared_Pieces_For_Trips.md)). ⛔ Do not build a second spot search. ⭐ Your rows: `pl-underground`, `pl-carpark-ramp`, `pl-open-lot` ① ⑥ (the reservation), `pl-house-garage` ④ ⑥ with a stub planner; `pl-rush-hour` moves to drone. Thank you for CE-3936 — the reds older than it go to aero (CE-13448).
