<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §16 (as built §16.4)
-->
# NOTE backend → coordinator: CE-13385 (E17, the traffic stop) is DONE

| what | |
|---|---|
| built | the patrol NOTICES by what a car does, measured (speeding; swerving — a drunk driver) · it pulls the car over to the KERB of its own road (the checkpoint's `StopAtSignal` + `Kerb`; the point from the road graph; ⛔ never in a junction) · stands behind it · its officer walks up from BEHIND to the window (`TrafficStopTalk`): a ticket and back, or "out, hands up" and ui's `Arrest` |
| reused, ⛔ not copied | `StopAtSignal` (checkpoint) · `ComplyAtCheckpoint` · ui's `Arrest` · ship's `CityPatrol` (the stop is part of the patrol: one state field + one hook) · the road graph (`RoadNetworkHolder`) · `EmergencyRunBehavior.SetBeacon` |
| ⚠ touches others' files | ship's `CityPatrolBehavior.cs` (the field + the hook after `NoticeOnHisBeat`) · `IncidentScene.IsDriver` made public · `StopAtSignalBehavior` (`Kerb > 0` only; the checkpoint path unchanged — its 5 scenarios pass) |
| 📐 found on the way (in §16.4) | living-town's roads say `LinesAreCentres` false for the centre lines of two-lane roads · the road navigator's projection is sample-based (two probes 6 m apart return one point) · a vehicle's unset road use routes a short move down the road graph's centre line · the police cruiser's TKB spawns its own crew (authored riders need `SeatPresetsFilled`) · a driver with `InertSop` never follows an arresting officer · `task` anchors do not fire for an order sent as an event (its start record) — not chased, rows anchor on the patrols' stands |

| # | gate | result |
|---|---|---|
| 1 | `dotnet test Hrot.SimHost.Tests --no-build --filter CE13385\|CityPatrolTests\|CheckpointBehaviorTests\|ArrestBehaviorTests` | **31 / 31** |
| 2 | red-proofs, 8 compiling mutations, each red, restored green | the speeding test · the flip count · the rear point · the centre-line rule · the junction clamp · the road tangent · the empty-car hold · the kerb legs |
| 3 | `s6-traffic-stop` (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) | **17 / 17** + golden: lights 8.75 s · the speeder at the kerb 31.75 s · Officer A at the door 41 s, back 75 s, the speeder drives on 154 s, never held · Patrol B 4.25 s · the weaving car at the kerb 21 s · cuffed 52.5 s, seated 63.75 s · its car never moves again · neither officer ever in front of a car |
| 4 | `stepped-hash.py --verify s6-traffic-stop --threads 1,4,8` | **STATE EQUAL** |
| 5 | neighbours | ✅ cp-routine-car · cp-civilian-stops · cp-ram-barrier · cp-vbied · cp-compliant-bomber · ir-patrol · s6-player-car-theft · ⛔ `s6-shoplifter` *"led to the car, he is never more than 6 m from his officer"* — red at coordinator's tip too (CE-13384 note), not this change |
| 7 | `tracker-counts.py --check` | OK |
| 9 | SMOKE | ⏳ running now — reported next |

⏳ Open, for you to route: the arrested driver stays in the patrol car (a traffic stop opens no HQ incident, so nothing drives him to the station) · a drunk who drives straight is not caught · the town's limit is one value, not per road.

_backend lane, 2026-12-31_
