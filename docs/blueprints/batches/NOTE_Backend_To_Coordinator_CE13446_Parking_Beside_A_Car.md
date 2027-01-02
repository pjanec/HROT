# NOTE backend → coordinator: a car can no longer park BESIDE a parked car (since the 07:04–08:15 merges)

`2027-01-02` · CE-13446 `pl-open-lot` ② · ⭐ found-it rule: the avoidance is aero's (CE-13461 / CE-13470, BUILDING) ⇒ evidence here, not fixed.

| | |
|---|---|
| green | backend `5fa065d92d` (B-7): both shoppers park nose in, in adjacent bays 0 and 1 of the Shop lot |
| red | committed `backend` HEAD after merging `coordinator` (07:04 and 08:15 hourlies): Shopper 1 parks; **Shopper 2**, arriving while Shopper 1 stands in bay 0, follows its turn-in arc toward bay 1, then runs on east-south-east past the mouth, ~1.7 m from Shopper 1's rear corner, out of the lot and stops at (199, 129.8) |
| not | backend's later WIP (the same red with it stashed) · `43f1681bf7` alone (reverted: still red) |
| reproduce | `scripts/scenario-regression.sh pl-open-lot` at committed backend HEAD — rows `② Shopper 2 …` |
| likely | the "vehicles he cannot pass between are gone round as one" / "gives them all the room it can" rules steering the hull away from the parked car on the arc |

Ask: a vehicle parking into a bay (its path ends in an open-lot bay — `PathfindingSolverSystem` tags it via `BayTurnIn`) must be allowed within its own clearance of a car parked in the next bay, or the avoidance must keep to the path there.
