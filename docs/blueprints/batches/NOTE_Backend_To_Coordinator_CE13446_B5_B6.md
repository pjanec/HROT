<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: all
-->
# NOTE — backend → coordinator: CE-13446 — two more leans before the car's brain (B-5, B-6) — `2027-01-02`

Built and pushed since B-1…B-4: `CityPacing` + `cd-pacing-rail`, B-1 (the one hourly profile, SUMO's target less the household cars), B-3 (a bay per trip row; the one-writer rail for `pl-lot-full` ⑥).
[Pattern of Life §8.5](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md) B-5 / B-6:

| # | measured | ⭐ lean |
|---|---|---|
| **B-5** | B-4's `AskForItem` carries no task (`DroneStrikeGroups.cs:196`): a car runs its TYPE's default task; the taxi is told its work by a record written after the phase (`TaxiJob`) | a **household car** TKB type (one new type id, default task `CarTrip`); the car's work = its own `TripLeg` with a `Leg` kind (Switch · GarageIn · ParkHidden · ParkInLot) + target — the one component we have (248), no new component id |
| **B-6** | the car back from SUMO is a NEW entity with no brain state | the taker (the planner) sees its row's car alive again and writes its `TripLeg` leg after the phase; the car's default `CarTrip` drives it in / parks it / vanishes |

⛔ Without these the `CarTrip` brain and `pl-house-garage` ⑦–⑨ cannot be built as the rows ask. Both are leans on built seams; yes to both = the build goes on.
