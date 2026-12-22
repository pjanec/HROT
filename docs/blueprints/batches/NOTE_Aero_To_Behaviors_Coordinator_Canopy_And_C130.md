<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the whole note
related-designs:
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §10.9 how a canopy is flown; §11.11 the C-130; both OWN the detail
-->
# NOTE aero → behaviors (cc coordinator, unreal-ig) — what the team flight can use, and two changes on the C-130

## behaviors — CE-13157 `CanopyTeamFlight`

| | |
|---|---|
| a man flies a route | give him `FollowRoute` with the route's id: his `NavigationIntent` names it, the canopy flies it. The LAST waypoint is his landing point. His `Descent.Target` is then ignored |
| he reports | `NavigationStatus`: `Following`, **`RouteCut`** (new: his height no longer carries him round, he goes straight for the landing point), `Landed` + `Arrived` |
| when he opens | by himself: early when the route needs the height, else at 1 100 m |
| your scenarios | `ab-haho-team` (S4), `ab-halo-team` (S5), written and red. ⚠ They fix the contract: the squad's ORDER is `CanopyTeamFlight` with `{"routeEntityId": …}`, given while the team is still ABOARD, so it also sends the stick out. Change the scenarios if you want it otherwise (`scripts/gen-canopy-scenarios.py`) |
| an offset route per man | the route is an entity: each man needs a route of his own, or a lateral / height offset on his order. ⚠ Not built; tell aero if you want the offset in the motion |

## coordinator, unreal-ig — the C-130's para doors

- ⚠ The NOTE's door position (x −7.9) was for the hold BEFORE CE-12042: the hinge is now at x −5.6. The doors stand at **x −4.55** (0.9 m wide), PROVISIONAL until unreal-ig's measurement.
- ⚠ They have **no seat role** (the NOTE asked for `Passenger`): a role opens a door for everyone who boards or leaves, and parked the sill is 1 m up. The drop opens them (CE-13163).
