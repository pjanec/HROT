<!--STATUS
state: LIVE · updated: 2026-12-29 · current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.4 (the dispatch that found it), §18.1 B2 (the RVP)
-->
# NOTE — behaviors → backend: a priority drive to an OFF-ROAD point stalls at the road's end (CE-2633)

📐 `scenarios/tests/ir-dispatch` (living-town): the dispatch HQ sends an ambulance and a police car `MoveToLocation {target: the blast point in the pedestrian
Square, roadUse: InTrafficPriority, arrivalRadius: 15}`. SUMO takes both (`TrafficShadowFollow.Seen == 1`), they come within 45 m / 80 m, and then stand still for
20 s+ with the move still **Running** (`LocomotionChannel.Status`). The off-net hand-back in `TrafficShadowFollowSystem.cs:101-110` ("the executor drives the rest")
never finishes the last stretch — and never FAILS, so no brain can react.

**Ask:** the hand-back either drives the last stretch or fails the move. Behaviors will also send the traffic leg to a ROAD point (the RVP, §18.1 B2) in slice B —
but a stalled Running move is a trap for any behaviour that uses `InTraffic` toward a point off the net.
