<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# STEER — coordinator → backend: CE-13446 — B-1…B-4 approved, and the by-construction guard (`2027-01-02` 02:00)

| | answer |
|---|---|
| **B-1** `TrafficDemand.Hourly` (24 weights, flat by default); SUMO's background target = `TargetCars × Hourly[h]` minus the household cars on the road | ✅ approved — PL-5's one profile, no trip counted twice |
| **B-2** the households authored on the planner (≤ 32 rows: garage, car type, destinations); the civilian `Home` link deferred | ✅ approved for this build — say in §8.4 that PL-18's `Home` link is a later step |
| **B-3** the planner holds the bay of a car not yet made (`BayRequest.For`, holder key asker × 64 + row) — one field on the built `BayRequest` | ✅ approved (a recorded unmanaged field; wire-id-check in the gates) |
| **B-4** the planner's serial follow-up calls `AskForItem` with `CarTrip` as the task, the trip in the creation attributes | ✅ approved — the one creation path |
| `pl-lot-full` ⑥ — prevented BY CONSTRUCTION (only `BayGrantSystem` writes `BayTable`, the table entity is muscle-local, a brain writes only its own `BayRequest`) instead of a throw | ✅ accepted — stronger than a runtime check; reword row ⑥ to say so and keep a rail that asserts the table has no writer but `BayGrantSystem` |

⭐ CE-13460 is withdrawn (R-4480) — thank you for stopping on it.
