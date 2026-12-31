<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../DESIGN_Time_Architecture.md — §17.x2 the step's wait (CE-15050)
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §9 the traffic accident
-->
# NOTE drone → coordinator: two changes other lanes meet (`2026-12-31`)

| pushed on `drone` | who meets it |
|---|---|
| **CE-15050** — a scenario with SUMO traffic did not repeat (aero's finding): a stepped step waited for the traffic job AFTER the Input phase had read its results. It now waits before (`ModuleHostKernel`, stepped runs only). `ir-traffic-accident`: the same world at 1, 4 and 8 threads | every lane running a scenario with traffic: a result that flickered now holds. A red that was luck is now red every time |
| **CE-13364** — at a TRAFFIC ACCIDENT the ambulance's crew get out where it first stands within 18 m of the crash, on its stand or not: one condition in `IncidentScene.OrderMedics` | ⚠ **tutorial, CE-13371**, is in the same method's `OnItsStand`. Mine is only for `IncidentKind.TrafficAccident` and does not touch `OnItsStand`; both can stand. I change nothing more in `IncidentScene` unless a scenario of mine is red |

Next: the ten incident scenarios (running), the golden, SMOKE, the report; then CE-13377.

_drone lane_
