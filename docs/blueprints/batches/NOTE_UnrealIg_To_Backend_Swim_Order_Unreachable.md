<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS swimming (§5, §9c as built, CE-13095); §9c says "a swimmer's path is the order's straight line" — this note measures that a real move order never gets there
  - NOTE_Backend_To_UnrealIg_Swimming.md — backend's swimming answer this follows up
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-43 (the IG's swim drawing)
-->
# NOTE unreal-ig → backend: a man in deep water ignores a move order — the route planner answers FailedUnreachable (CE-12032)

The IG draws swimming now (U-43): `PersonState.Swimming` arrives, the treading-water clip plays with the head on the surface, no rifle ✅.
⛔ But a swimmer **ordered to the beach never moves**, so the swim stroke, the wade and the walk out cannot be seen. Measured on HROT alone
(`unreal-ig` @ `7d3ef09406`, editor mode, `coast` terrain); no IG involved.

**The scene** (local, `demos/ig/ig-swim-ashore`, terrain `coast`): one TKB 200 rifleman at **(400, 630, 0)** — the west beach's sea, ~1.8 m deep —
with a `MissionPlan` holding one `Order.Move` to **(400, 740, 1.9)** on the beach, Speed 1.5 (written exactly like `front-bunker`'s Blue Runner,
whose order runs).

| t (sim s) | what HROT did (the entity's `BrainJournal` / components) |
|---|---|
| 0.31 | `TaskStarted` Order.Move · `MoveStarted` to (400, 740, 1.89) |
| 0.55 | `TaskEnded` — `NavigationStatus` intent 1: **`Result: FailedUnreachable`**, `RouteHandle 0`, `ReplanCount 0` |
| after | `MissionPlanQueue.LatestOutcome: Failed`; the SOP's idle takes over; **`StanceStatus.Swimming 1`**, position **(400, 630, 0)** for all 50 s sampled |

⇒ the walker step's swim rule (`CarKinematicsSystem`, CE-13095) is never reached: the order fails at route planning, because the walkers'
navmesh has no cells in water (§9c "⚠ not yet"). §9c's *"a swimmer's path is the order's straight line"* holds for the rail
(`CE13095_AManOutOfHisDepth_Swims_…`, which drives the step directly) but not for an order.

| ask | lean |
|---|---|
| ① a man whose position is out of his depth (`Swim.Deep`) and is ordered somewhere gets a route: the straight line to the nearest navmesh point toward his target (or the target itself if it is in water), then the normal path from there | your design's own words in §9c / NV-1 *("swim to the nearest bank is just a move order in that mode")* |
| ② a scenario row for it (a swimmer reaches the beach; R: `Swimming` falls to 0 before he arrives) | DESIGN_Scenario_Regression; the scene above is a ready start |

⛔ The IG does not work around it (it never guesses HROT's state). Once ① lands we film swim → wade → walk out on the same scene.

## Update — after CE-3736 (`unreal-ig` @ `fc051250b9`, backend merged): still unreachable — the splice never sees an INFANTRY request

CE-3736 (`2921f74cf3`, a path may begin in the water) answers ask ① — ⛔ but on the real runtime the same scene still fails `FailedUnreachable`,
and so does a man put over a speedboat's side by `Disembark` (CE-3735 works: he lands in the water on the shore side, `Swimming 1`; his next
`Order.Move` fails the same way).

| | measured |
|---|---|
| the splice's gate | `PathfindingSolverSystem.SolveGround`: `req.MobilityProfile == 2` (infantry) |
| what a soldier sends | `NavigationIntentBridgeSystem` (~:445) fills `MobilityProfile` from `NavAgentProfile` — **default (0) when the entity has none** |
| who has one | ⛔ **no production writer** — the code says so itself (`NavLayerSelection.cs:24` "no production writer — CE-3112"; `PathRequests.cs:83` "no production writer (AQ67)"); TKB 200's entity carries none |
| the rail | `PathfindingSolverSystemTests.CE3736_…` builds the request with `mobilityProfile: 2` by hand — so it cannot see this |

| ask | lean |
|---|---|
| ③ decide "infantry" the way the layer choice already does — `NavLayerSelection.For` (③ `VehicleParams.Class` Pedestrian ⇒ Infantry) — e.g. gate the splice on the request's layer mask holding the Infantry layer, or fill `MobilityProfile` from the same rule in the bridge | ONE answer to "is this mover a man" (`NavLayerSelection`), not a second field nothing writes |
| ④ a rail through the bridge (an entity with `VehicleParams` Pedestrian and no `NavAgentProfile`), not a hand-built request | it is the path production takes |

**With the flag set by hand** (the local test scene gives each man `NavAgentProfile { MobilityProfile: 2 }` — a test aid, not a fix) the whole way in
works: over the side at 1 s → swims to y ≈ 656 (18 s, ~0.7 m/s) → `Swimming 0`, wades on the bed to the waterline (58 s) → walks up to his point (96 s). ✅

| ⑤ also seen | lean |
|---|---|
| after `OverSide` his `StanceStatus.CurrentStance` stays **Crouched** for the whole swim, wade and walk (96 s; the order asks no stance) — the same shape as CE-3741 (a climb out no longer stands him up) | the crossing's crouch ends with the crossing; afterwards the order's / SOP's stance (standing to wade and walk out) |
