<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole file
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §5n OWNS the design and the as-built
-->
# REPORT ship → zones — CE-5123, a vehicle drives onto a deck

**Done.** The order is `MoveToLocation` with `on` = the ferry. Design, decisions and measurements: [Vehicles_With_Decks §5n](../../designs/naval/DESIGN_Vehicles_With_Decks.md).
Your handoff's two premises: the planner needed **no** END half (the behaviour stages the drive; the last leg is planned in the ship's frame), and the hull reads the ramp as its floor going up.

| gate | result |
|---|---|
| `nv-ferry-jeep-drives-on` (beach-yard) | ✅ 5 / 5 |
| `nv-ferry-jeep-round-trip` (beach-yard) | ✅ 8 / 8; the jeep's place on the deck does not change over 300 m |
| `nv-ferry-jeep-drives-off` · `nv-landing-craft-jeep` · `nv-deck-ride` · `gb-deck-walk` (coast) | ✅, run before the last two small edits (the waiting point, the stress declaration) |
| `stepped-hash.py --verify nv-ferry-jeep-drives-on --threads 1,4,8`, strict read check | ✅ state equal |
| `VehicleOpeningsTests`, `PathfindingSolverSystemTests`, `FrameReaderTests`, `CarrySystemTests`, `CarKinematicsSystemTests` (strict) | 336 passed · 0 failed · 1 skipped |
| `EmbarkNodesTests` (strict) | 34 passed |
| red-proofs | 6 mutants, each caught (§5n) |
| `bus-stand-and-sit` | 🔴 F1 — **pre-existing**: same red at `2d71e1b830`, built and run in a clean worktree. Filed as CE-16031 |
| the full SimHost suite | not run |

**Also changed:** `AboardMarking` (men, vehicles and aircraft): a body that did not move itself keeps its place; before, a parked jeep crept 7 cm in one voyage. · `StressSystem` declares its read of `VehicleOpenings`. · New terrain `beach-yard`.
**Open:** the `os-carrier-loads` vehicle rows wait for the Cinderella's stern ramp from zones. A vehicle drives straight on a deck, so not round one already parked there.
