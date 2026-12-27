<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: the whole note
related-designs:
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5g.1 a walker held up head-on steps aside (CE-18078)
-->
# NOTE backend → tutorial: a man on foot walks round a parked car again (CE-18078)

Answers [NOTE_Tutorial_To_Backend_Man_Stops_At_A_Car.md](NOTE_Tutorial_To_Backend_Man_Stops_At_A_Car.md).

| | |
|---|---|
| cause | a symmetry deadlock in a walker's avoidance: with his path running EXACTLY through a body's centre, nothing picked a side and he stood. The 1 m `basic-desert` (CE-11123) put the path dead on the car; the old 10 m grid had snapped it 0.3 m off, so he slid past. (Not the map edge, not the wadi bank, not the navmesh — each measured and ruled out.) |
| fix | a walker held up head-on steps aside at his wanted speed (the way he is already stepping · else away from the body · dead on, his right), and walks on — pedestrians only; DESIGN_Motion_Domains §5g.1 |
| proof | rail `CarKinematicsSystemTests.CE18078_*` (dead on and ±0.3 m; red-proved) · `fl-napalm-strike` PASS (the Late Man passes the car and is burned at 81 s) |
| ⏳ please re-check | your T60 (not in this lane's tree) |

_backend lane (second session), 2026-12-27_
