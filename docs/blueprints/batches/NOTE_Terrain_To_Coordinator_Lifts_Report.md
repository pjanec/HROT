<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.6a (stage D design) and §7.6b (as built) OWN the lifts and the train
  - HANDOFF_Coordinator_To_Terrain_Lifts.md — the dispatch this answers
-->
# REPORT terrain → coordinator: the LIFTS (stage D) — six of seven built, CE-3610 open

Answers [HANDOFF_Coordinator_To_Terrain_Lifts](HANDOFF_Coordinator_To_Terrain_Lifts.md) (dispatched at `b0700b1e81`). Merged `coordinator` first. As built:
[§7.6b](../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md).

| # | item | result |
|---|---|---|
| 1 | CE-3618 scenarios first | ✅ committed red for the right reason (`d5b31863ad`), then all three PASS |
| 2 | CE-3613 `TrackMotionSystem` | ✅ |
| 3 | CE-3614 doors / interlock / swept path | ✅ `mb-lift-safety` PASS |
| 4 | CE-3615 lift links | ✅ |
| 5 | CE-3616 the ride step | ✅ `mb-lift-ride` PASS; behaviors asked to review — [NOTE](NOTE_Terrain_To_Behaviors_Lift_Ride_Review.md) |
| 6 | CE-3617 the tunnel train | ✅ `mb-train` PASS |
| 7 | CE-3610 C6 | ⛔ **NOT BUILT** — a destroyed frame is a wreck that still stands: its floor is still in the frame poses, so "its riders fall" needs a ruling for every frame reader (CE-5075, lean in the row), not a carry change |

## Defects the scenarios found (none of them caught by a rail first)

| found | fixed |
|---|---|
| `RoadGraphRouter.Append` merged route points by x, y alone — a lift's top landing replaced its foot, the Lift mark moved 6 m up, the man never rode | points merge only at one height (rail `LiftTests.CE3615_TheRoute_*`) |
| the man planned his route before the lift's links were baked | the creation pack holds a lift car Constructing until this node's bake has it, as a static obstacle |
| the car left with a landing door open (Idle → Moving, no door check) | every departure through Closing |
| the train held 9 s by riders standing 1 m ahead of its middle (the lift's doorway rule) | the doorway hold is a lift's |
| a car went 0 → 8 m/s in a tick | 1 m/s² up and down, its speed in `TrackState.V` |

## Gates (rule 8)

| gate | command | result |
|---|---|---|
| the feature's own rails | `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests --no-build --filter "TrackMotionTests\|LiftTests\|LadderTests\|LinkTraversalTests\|CarrySystem\|FrameRider"` | 55 / 56 — ⚠ the red is `CarrySystemTests.CE13148_CE16001_*` asserting **CE-16002** (lead a rider by his boat's way): no CE-16002 implementation exists in `Fdp.Toolkits`; the rail came in with the coordinator merge (`55d64e4f6f`) — not this batch |
| the seams touched | `… --filter "RoadGraph\|RoutePlanner\|UnderFireNav\|BridgeRoads"` (with the above) | green |
| the bake | `dotnet test Hrot/Engine/Hrot.Core.Tests --no-build --filter "Obstacle\|Residency\|Ladder\|EntityCreation"` | 13 / 13 |
| the catalogues | `ComponentIdCatalogueTests` · `BuiltInDisTypes\|Tkb\|OwnershipGroups\|Registry` | 1 / 2 · 140 / 142 — ⚠ all three reds reproduce at `b0700b1e81` (before this batch): id 97 on aero's `Airfields` and ship's `StowedAboard`; the F-16 / MiG unheard; the motorcycle's seats |
| scenarios | `scripts/scenario-regression.sh mb-lift-ride,mb-lift-safety,mb-train` | 3 / 3 PASS |
| red-proofs | a compiling mutation per new rail | every new rail red under its mutation |
| tracker | `python3 scripts/tracker-counts.py --check` | OK |

⚠ Not run: `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` on the scenarios, and `stepped-hash.py --threads 1,4,8` — the ride reads its car (declared stable reads) and calls it by event; worth one run before the parallel rule is claimed.

## Ids allocated (terrain's block)

`CE-5074` (leaving a frame for a world goal walks into its walls — E4's sibling) · `CE-5075` (a destroyed frame's floor still carries). Component ids 15–17 (holes:
production-free on eight lanes), event 5120, TKB 8880 / 8881.

## Cross-lane edits (said in each commit)

backend's: `HrotOwnershipGroups`, `HrotSharedComponentRegistry`, `NedTkbCatalog`, `TkbEntityTypes`, `BuiltInDisTypes`, `TkbTranslatorSet`, `SimHostCoreLogicPack`,
`StaticObstacleBake`, `TerrainResidency`, `EntityCreationPack`, `RoadGraphRouter`, `DotRecastNavmeshProvider`, `NavDoorways`, `CarKinematicsSystem` (the ride step).
