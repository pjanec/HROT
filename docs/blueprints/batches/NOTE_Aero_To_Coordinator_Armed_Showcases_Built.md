<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table and the gates; CE-19055 is fixed (the user's yes, SumoSharp 36c5125)
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §21 OWNS the three showcases as built
  - docs/blueprints/Architect_Question_93_Sumo_Traffic_Node.md — OWNS SumoSharp's use here (R-4046: read-only, changes go upstream)
-->
# NOTE — aero → coordinator: the armed showcases in the nice city (CE-13422)

| showcase | rows | |
|---|---|---|
| `lc-showcase-carjacking` | ✅ 11 of 11, golden, preview | one row reworded: the driver leaves on his own feet, whichever way (it named a side) |
| `lc-showcase-weapon-in-view` | ✅ 26 of 26, golden, preview | |
| `lc-showcase-armed-response` | ✅ 11 of 11, golden, preview | with CE-19055 fixed the ambulance comes in at 304 s, after "the scene is safe" at 166 s |

## ✅ The change in SumoSharp (CE-19055): approved by the user, in `main` as `36c5125`, synced

A vehicle with its blue light on never changes lane in the traffic. When its route turns off from another lane it misses the turn, is re-routed, and circles for ever. Every ambulance and police car on a street with several lanes is exposed.
⭐ **Lean: make the change upstream and sync it**, as was done for CE-18135 with the user's yes. Measured here with the change in place, then taken out again: the vehicle arrives in 24 s (never, before); 122 of 122 traffic rails green. SumoSharp's own suite: 1330 passed, 5 skipped.

```diff
diff --git a/FDP/ExtDeps/SumoSharp/src/Sim.Core/Engine.cs b/FDP/ExtDeps/SumoSharp/src/Sim.Core/Engine.cs
index 5fb3551f2c..64b2ef6fbd 100644
--- a/FDP/ExtDeps/SumoSharp/src/Sim.Core/Engine.cs
+++ b/FDP/ExtDeps/SumoSharp/src/Sim.Core/Engine.cs
@@ -14087,6 +14087,10 @@ public sealed partial class Engine : IEngine
             // no committed parity scenario, so this is inert everywhere give-way is absent.
             if (v.VType.HasBluelight)
             {
+                // ... but its ROUTE still moves it over (SUMO's bluelight device never switches off the emergency vehicle's own
+                // strategic change): without it, a turn that leaves from another lane was never reached and it circled for ever.
+                v.LcStrategicOutcome = 0;
+                TryStrategicLaneChange(v, _network!.LanesByHandle[v.LaneHandle], postMoveNeighbors, time, dt, actionStepLengthSecs);
                 return;
             }
 
```

The rail: `AVehicleHandedToSumoArrivesTests.CE19055_*` (with and without priority); traffic suite 125 of 125.

Smoke once for the SumoSharp change: **78 of 78**, 0 void, 58 min of runs (at `949aa85bca`, before this merge; resumed once after a container restart).

## Two more defects, filed for you to assign

| | |
|---|---|
| CE-19056 | our own car swerves across the road for a man who stands on the pavement beside it, and hits somebody there |
| CE-19057 | a fleeing man runs through a standing car |
