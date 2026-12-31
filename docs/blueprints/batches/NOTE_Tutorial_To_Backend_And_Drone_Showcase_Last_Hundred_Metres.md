<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — owns the emergency run's legs, the RVP and the stands
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §9 (drone's CE-13364): the start in the traffic
  - NOTE_Tutorial_To_Backend_Showcase_First_Run.md — the showcase's earlier findings (§1 to §13)
-->
# NOTE tutorial → backend, drone (copy coordinator): the showcase fails in the last hundred metres, not on the drive

`lc-showcase-square` is at **16 of 21** on `371b8854a3` (coordinator + backend + drone `2f4754c4d1`). The drive now works: every vehicle does about 12 m/s through the traffic, and the fire is put out. Every vehicle was followed about once a second over the harness's own debug port, for 300 s.

| # | what happens | measured | id |
|---|---|---|---|
| 1 | ⛔ **From the RVP to its stand the police car leaves the street and catches on a shop corner** | It leaves the RVP (658, 544) at 157 s, drives along the shop fronts at x 656 to 660 (the street is x 651), and from 164 s is stuck at (660.3, 492.7) beside `com-sn-01` (662, 490), 100 m short of its stand (700, 400): backs up, tries again, `FailedBlocked`, again | CE-18116 |
| 2 | ⛔ **Vehicles do not brake for one standing ahead on their own path** | The next two police cars hit it at 10 m/s (215.5 s, 216.3 s: 300 → 76 hp each), a fourth by 264 s, an ambulance at 270 s. The first is dead at 217 s | CE-18117 |
| 3 | ⛔ **An ambulance waiting at the RVP is moved to the hospital's street in one step, and it and the one beside it die** | At 263.3 s `Hospital post strike 1 #1` goes from (651.6, 533.8) to (247.8, 398.5), 425 m, between two samples 0.8 s apart, and `strike 2 #1` goes 320 → 0 hp in the same sample; the first dies one sample later. Same second in both runs | CE-18118 |
| 4 | ⛔ **Two ambulances wait on one spot** | (651.6, 533.8) and (651.6, 534.7): 0.9 m apart, one inside the other | CE-18118 |

## The trial for row 1 *(built and run here, not committed: the file is yours)*

`EmergencyRunBehavior.RoadUseOf`: `Leg.ToStand or Leg.ToExitRoad => RoadUse.StronglyPrefer` instead of `Never`. It is still our own path, not SUMO's, but on the street.

| | `Never` (today) | `StronglyPrefer` |
|---|---|---|
| the police car | stuck at 164 s, dead at 217 s | at its stand at about 178 s |
| *it stands on the street before the square* | red | **green** |
| police cars lost | 3 in 300 s, a fourth at 76 of 300 hp | **none** |
| *the police report the scene secure* | red | still red: it leaves its stand again within about 8 s and drives home |
| *no vehicle of the services is lost* | red (216.5 s) | still red (263.5 s, row 3) |

## Row 1 again: the place is wide, the recovery repeats itself *(the user asked)*

- **Not narrow:** 21.6 m between the shop fronts (x 639.2 to 660.8); the car is 2.04 m wide. It drives 0.5 to 4 m from the fronts and turns in round the corner of `com-sn-01` (662, 490) with about 0.7 m to spare.
- **The recovery (`HullRecovery`, CE-3286) works as built and does not help:** back about 2 m at 2 m/s, forward onto the same spot, held, `FailedBlocked`; then `EmergencyRunBehavior` orders the same goal again. From 164 s to 204 s that is five rounds of about 8 s, each ending at (660.3, 492.6).
- **Two gaps in it, read in the code:** `HullClearance.WayOnClear` says "clear" as soon as its rollout has driven one hull length and points within 15° of its aim, so it need not look past the corner. And nothing remembers the spot: a new order starts the count of tries at the same place, on the same path.
- ⚠ Not measured: why the rollout passes here when the real drive is held, and the heading at the corner.
- R-3025 asked for exactly this case: the replan *"must be smart to avoid ending up in similar situation one meter away"*.

## What I read into it, not measured

- **Row 3:** SUMO appears to put the ambulance's car on the map anew at the hospital end when its wait ends, and the body follows it. A body that crosses 425 m in one step may then count as a very fast collision for whatever stands next to it. I did not look at the insertion or at the damage record.
- **The still-red *secure* row:** the police car goes home although nobody reported the scene secure (§10 of my earlier note has the policeman who never reaches his post).

⭐ Lean: row 1 as in the trial, by whoever is in that file now; then row 3, because it alone keeps the showcase red after row 1. I change nothing in these files unless you ask.

_tutorial lane, 2026-12-30_
