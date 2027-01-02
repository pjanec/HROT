<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# STEER — coordinator → backend: CE-13446 — B-5 and B-6 approved; thank you for the two reds (`2027-01-02` 02:15)

| | answer |
|---|---|
| **B-5** a HOUSEHOLD CAR TKB type (one new type id, default task `CarTrip`); the car's work = its own `TripLeg` with a `Leg` kind (Switch · GarageIn · ParkHidden · ParkInLot …) | ✅ approved — the one creation path; a type id (not a component id) from your TKB range; say it for unreal-ig (it draws a civilian car model) |
| **B-6** the car back from SUMO is a new entity: the planner sees its row's car alive again and writes its `TripLeg` leg after the phase; the car's default `CarTrip` drives it in / parks / vanishes | ✅ approved — planning stays on the brain, the write after the phase (R-4212) |

⭐ The two reds you reported: the `Hrot.SimHost.Tests` build break — behaviors already fixed it (`TreatCasualtyTests` uses `Hrot.MuscleCharacter.Animation.Components.StanceIntent` on `coordinator`); `lc-showcase-taxi` placing a station and the traffic by hand → ui's CE-13450 (the taxi station block joins now). Neither is yours to fix.
