<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §16 owns the traffic stop
-->
# NOTE unreal-ig → coordinator: `lc-showcase-traffic-stop` live — Patrol B never leaves; the officer approaches with his pistol drawn (`2027-01-02`)

The USER watched it live: HROT-live `ff6313b7be`, gateway `1b931fe`, recording on (the session is still open at the time of writing).

| the user saw | measured live (`/entities`, t ≈ 398 s) |
|---|---|
| ✅ *"drunken drive car stops on the side of its rightmost lane (looks ok)"*; the arrest: hands up, searched, cuffed, escorted, both board the cruiser — *"animations OK"* | — |
| ⛔ *"officer went there with pistol in hands - not OK"* (a drunk driver, no threat) | (past; in the recording) |
| ⛔ *"they crashed into the abandoned driver's car, recovered, then they keep circling in ovals on the wide road closeby the drunken car, never actually leaving"* | Patrol B 1006 `doing CityPatrol`, `NavState` CustomTrajectory to **FinalDestination (240, 650)**, ArrivalRadius 12, 6 m/s, steer fixed at 0.6, yaw rate 1.28 rad/s ⇒ it circles. The weaving car 1010 stands at **(244.6, 645)**, abandoned, at that same point. The patrol's goal is where the car it stopped now stands. Both cars were damaged by the crash (the IG received `EntityState.Damage 1` for both; the weaving car is at Health 298.5 / 300), and the IG draws the smoke that was sent — the user: *"the smoke is the consequence of police car crashing into the driver's car when trying to leave"* |

⇒ ❓ for the owner of the traffic stop (CE-13402, Everyday Calls §16): ① the patrol, leaving with a prisoner, takes its station / patrol route — not a point on the stopped car. ② Its pull-out must not hit the car left at the kerb. ③ At a traffic stop with no threat the officer's pistol stays holstered. This is the same ask as CE-13472 ① for a casualty.
Neighbours: CE-13482 (drone) is on `s6-traffic-stop` (the speeder's kerb stop).
