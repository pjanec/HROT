<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — §3a the release (the design you build), §3b why "done" matters, §6 the rows
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — your launch path (DW-27…DW-31)
  - NOTE_UnrealIg_To_Backend_Magura_V7_And_Fpv_Bay.md — the bay's and the hatch's numbers
-->
# HANDOFF acro → drone: CE-19028 — FPVs leave a boat through its hatch, one by one

⏸ **DRAFT, NOT DISPATCHED: do not start; it waits for the user's go.** To be dispatched on `acro` *(contains coordinator `2026-12-25` and unreal-ig's Magura note)*. Scope freezes at the dispatch sha, stamped here then. Later documents: FYI only.

🔒 **User, `2026-12-25`:** *"FPV drones are not sitting on the surface of the USV … hidden inside … an openable hatch that will open before the drones will be released … I am certain that not all at once take off … these drone entities are created on the fly … Similarly to the drone post"* ·
*"The drone lane is actually free, so it can take part of this effort."*

## The goal
A stopped Magura V5 drone carrier is ordered to launch: its hatch opens, two FPVs are created in the hatch one after the other, climb clear of the boat, the group gets its existing behaviour at once and flies off, the hatch shuts. No gathering, no hovering. The same order again releases the next two as a second group.

## ⛔ The fence *(the user's, binding)*
The work ENDS when the group is handed its existing behaviour. Do not read, change, tune, test or judge how the drones then fly to, find, choose or strike anything, and write no row about hits or targets. If something there looks wrong: leave it, one line in your report.

## Build — [the design](../../designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md) §3a
| # | what | where *(measured)* |
|---|---|---|
| 1 | three numbers on `DroneHqDto`: the hatch it releases through (none = today's behaviour, all at once), how many per launch, the pause | `FDP/Toolkits/Fdp.Toolkits/Tkb/Domain/DroneHqDto.cs` |
| 2 | the release as a stage of the BOAT: stopping, opening, releasing, handed over. An unmanaged component, written only by its owner | beside `DroneStrikeGroups.cs` |
| 3 | drones asked for one at a time; the group's 20 s wait counts from the LAST one asked for | `DroneStrikeGroups.Launch`, `DroneStrikeGroupSystem.Settle` |
| 4 | a vehicle with no seat for a person may ask for its OWN opening (today: a man aboard or beside it) | `VehicleOpeningsSystem.ApplyRequests` |
| 5 | the launch order is **done** when the drones are handed over, not when asked for: other boats' plans wait for it | `DroneLaunchSwarmBehavior.Launch` |

The numbers: hatch at (+1.25, 0, +0.42) in the boat's frame · opens in 3 s · a drone every 2 s, the last one 3 m clear · climbs 3 m/s · stock four, two per launch. ⚠ Design values, tune freely.
**The post, the truck, the helicopter and the ship's boat waves must behave exactly as today** (their existing tests).

## Who does what
| | |
|---|---|
| **acro** | the type `Usv_MaguraV5Carrier` **161** with its hatch and stock, and the row that sends it a launch order: pushed first, so you can start on it (until then any test type will do) |
| **drone** | everything above, and setting 161's release numbers |
| **acro, after** | boats' other orders, the plans that wait, the harbour scene |

## Done when
- `usv-hatch-release` passes, written FIRST, on **`sparse-sea-tiny`** (user's rule: the smallest map that will do): no drone before the hatch is fully open · never two created within 1.5 s · none under water or inside another · after each launch its pair has its assignment and the order is done only then · both pairs leave the boat, each towards its own point · the count is 0 · the hatch shuts. The run ends there.
  The assignment is the ordinary launch order with a small area over EMPTY water, 300 m west for the first pair and 300 m east for the second; with no enemy on the map they just fly there. The rows ask only that they set off the right way, not how they fly.
- Your launch tests, green; each new rail shown to fail when the code is broken.
- Identical at 1, 4 and 8 threads; one cluster run.
- §3a updated to what was built; CE-19028 ticked; ids only from your own block; a report naming what you ran.
