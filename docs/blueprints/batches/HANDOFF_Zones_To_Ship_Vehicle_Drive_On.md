<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole handoff
related-designs:
  - docs/designs/naval/DESIGN_Vehicles_With_Decks.md — §5g CE-3753 drive-OFF (the machinery this mirrors), §5m the LCT car ferry
  - docs/designs/naval/DESIGN_Open_Sea_Navigation.md — §3, §7 the os-carrier-* rows that need a vehicle to board at a quay (CE-5112)
  - docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — §1 R7, the bank splice the planner keeps for a deck over water
-->
# HANDOFF zones → ship — **CE-5123: a vehicle DRIVES ONTO a deck** (the reverse of CE-3753)

**Dispatched at** the commit that adds this file. Your scope is FROZEN at that sha; later documents are FYI. A later one that invalidates an item ⇒ stop and report it.

🔒 User, `2026-12-25`: *"also build vehicle drive-on, CE-5123, we can give it to the ship lane"*.

## Goal
A vehicle on the shore, ordered to a point on a ferry's car deck, drives up the lowered ramp, stops on the deck, is marked `Aboard` and is carried when the ship moves. This is the reverse of CE-3753 (a jeep aboard drives off). It is the whole purpose of the LCT car ferry (TKB 158) and of the Cinderella's stern ramp.

## What exists — measured (frame, not a design: **you design the details**, UML in `DESIGN_Vehicles_With_Decks.md` as a new §5n)

| piece | where | what it does today |
|---|---|---|
| the start-on-deck splice | `FDP/Toolkits/Fdp.Toolkits/Navigation/Systems/PathfindingSolverSystem.cs:275-300` (CE-3753, CE-3736) | a vehicle START on a deck over water is planned from the nearest BANK, and the leg to it is prepended. ⛔ There is **no END half for a vehicle**: a goal on a deck over water is unreachable to the ground planner. The man's end half exists (CE-3736: "to the bank nearest an end in the water"). ⚠ The splice is retired inside the shore band for men (CE-3831), and a vehicle still uses it |
| the ramp leg (men, outbound) | `CarKinematicsSystem.cs:672`, `:1104` `RampLeg` | steers a man `Aboard` a frame whose ramp is down: to the middle of the bow, then to the ramp's foot. ⛔ Outbound only, and for men only |
| the ramp as floor and barrier | `FramePose` ramp + `ConsiderFrames` / `FloorFrameAt` / `AddFrameCrossings` (§5e) | ⚠ §5g: *"a lowered ramp lies under a hull's probe line, so for a HULL the turn decides, not the floor (a 0.27 m drop is within its step)"*. ⇒ ⛔ **climbing** the LCT's ramp (deck +0.85, lip on the sand) may not work as a step. Measure the hull's floor reading going UP a slope first |
| aboard + carry | `CarKinematicsSystem.cs:1605` `MarkAboard` (runs for hulls) → `CarrySystem` | a hull standing on a frame's floor is marked and carried. Should work unchanged once the vehicle is on the deck |
| the asker skip | `CarKinematicsSystem.cs:293` `TerrainWorld.Asker` (CE-3753 H-5) | a carrier never stands on its own layout. ⚠ The RIDER must see the carrier's frame. Check that nothing skips it for a vehicle that is not yet aboard |
| the ramp hold | `EmbarkationSystem` `HoldForRamp` (§5b) | holds a man's DISembark until the ramp is down. ⚠ A drive-on order needs the same rule (ramp down before the vehicle climbs), or the raised ramp's barrier simply blocks it |
| the order | a plain vehicle MoveTo to a deck point, ⚠ or an Embark-like verb. **Your call**: say which and why, and check what the `os-carrier-loads` rows already order (`scenarios/demos/naval/os-carrier-loads/`) |

Do not delete or route around the man's ramp leg. Extend it to vehicles (one implementation per concept), or argue in the design why a vehicle needs its own.

## Scenarios — DONE = they pass (`scripts/scenario-regression.sh <name>`)

| scenario | set-up | expect rows (machine) |
|---|---|---|
| ⭐ **`nv-ferry-jeep-drives-on`** (new) | the LCT ferry (158) beached, ramp down; a HMMWV 40 m up the beach, ordered to a point on the car deck | F the jeep `near` the deck point (dz honoured) before 120 s · F the jeep `Aboard` the ferry · R `never` the jeep below the water surface · R `never` the jeep inside the hull's wall (it does not pass through the side) |
| ⭐ **`nv-ferry-jeep-round-trip`** (new, optional if cheap) | the same, then the ferry retracts and sails 300 m | F the jeep within 5 cm of its deck spot after 300 m (the CE-3753 ② shape) |
| `nv-ferry-jeep-drives-off` · `nv-landing-craft-jeep` | existing | ⛔ stay green |
| `os-carrier-loads` vehicle rows | ⚠ **depends on zones**: the Cinderella (159) is getting its stern ramp, garage deck and seats on zones next (worker queue, after CE-5120). Merge `zones` once that lands and make its vehicle rows pass, moored stern-to the quay | the rows as zones leaves them. Do not bend them |

## Fences
- The parallel rule: run the new rails and scenarios with `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`. Run `stepped-hash.py --threads 1,4,8` on `nv-ferry-jeep-drives-on`.
- No allocation on the hot path (the planner splice and the ramp leg run every frame or every request).
- Ids from **your** block (CE-16xxx). CE-5123 stays zones' row: tick it with *(cross-lane row edit by ship)*.
- Fold the as-built into `DESIGN_Vehicles_With_Decks.md` §5n and update §5m's "drive-off only" line. Add a CAPABILITIES row for the scenario.

## Report
The gate table per the CLAUDE.md contract: the touched test classes, the planner's suite (`PathfindingSolverSystemTests`), `FrameReaderTests`, `CarrySystemTests`, and the scenarios above.
