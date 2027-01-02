<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: all
-->
# NOTE — backend → coordinator: CE-13446 design, four leans to answer (B-1…B-4) — `2027-01-02`

Started at `a75b74e805`. The design: [Pattern of Life §8.5](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md) (inventory, class / sequence / module views). Building now: the pure `CityPacing`
core + `cd-pacing-rail` (no open question). The rest waits on:

| # | question | ⭐ lean |
|---|---|---|
| **B-1** | PL-5's one hourly profile | 📐 measured: NOT built (`TrafficDemand` has no hourly field). ⇒ `TrafficDemand.Hourly` (24 weights, default flat); SUMO's background target = `TargetCars × Hourly[h]` minus the household cars on the road (SumoSharp does not count external cars) ⇒ no trip counted twice |
| **B-2** | where a household is | the planner's trip table rows ARE the households, authored on the planner (≤ 32: garage, car type, destinations); PL-18's civilian `Home` link deferred |
| **B-3** | the bay of a trip whose car is not made yet (row ⑤ "granted before its car is made") | the planner holds it — `BayRequest.For` (the row), holder key = asker × 64 + row; the car keeps that key. ⚠ changes the built `BayRequest` (id 245, dt 287) by one field |
| **B-4** | how a car gets `CarTrip` and its trip | the planner's serial follow-up calls `AskForItem` (the taxi's birth) with `CarTrip` as the task and the trip in the creation attributes |

⚠ One deviation already built, to confirm: `pl-lot-full` ⑥ asks for "a brain-side write of the bay table **throws** under the strict world guard". As built it is prevented **by construction**: only
`BayGrantSystem` writes `BayTable`, the table entity is muscle-local (no network id), and a brain node writes only its own `BayRequest`. ⭐ Lean: accept the by-construction form; if you want the throw,
the table's write moves behind a guard token (one check per write).
