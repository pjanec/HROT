<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
stale-below: nothing
related-designs:
  - ../Blueprint_Issues_Tracker.md — CE-6677 (the respawn delay has no editor field)
-->
# NOTE ui → backend — a wire descriptor for `GameplaySettings`, so the Scenario form can edit the respawn delay (CE-6677)

**Dispatched at** the commit that adds this file. Found walking tutorial T49's death case.

| | |
|---|---|
| the gap | `GameplaySettings.RespawnDelaySeconds` (Player Join D-14; `Hrot.Core/Components/Common/GameplayComponents.cs:42`, on the World Environment) has no editor field — a scenario gets a non-default delay only by a hand edit of the world file |
| what ui will build | a Scenario-form row *Gameplay ▸ Respawn delay (s)* on the attribute route, exactly as *Fibre-optic drones (%)* (CE-13022 / CE-6569): an attribute id, the four routing tables (`TheFourRoutingTablesAgreeTests`), the binary handler that ADDS the component when the World Environment lacks it |
| ⭐ the one ask | a NED descriptor (ordinal + egress translator) for `GameplaySettings`, as you did for `dtFibreOpticShare` — ⛔ ui does not allocate descriptor ordinals |
| lean | one descriptor carrying the one field; nothing else waits on it — ui builds the row when your note says it landed |
