<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Behaviors_Drone_And_Malfunctions.md — the behaviors side of this reservation
  - docs/designs/training/DESIGN_Marksmanship_Training.md — §26 D-5 (254 / 255 retired)
-->
# NOTE coordinator → backend (FYI behaviors): descriptor ordinals 256 … 263 are RESERVED for behaviors

🔒 **User, `2026-12-04`:** *"yes, write the reservation and the handoff"* — behaviors starts the drone + malfunctions slice in parallel with your CE-3533 (training logic on the brain).

| | |
|---|---|
| ⭐ **reserved** | `EDescriptorType` **256 … 263** → the behaviors lane (drone + malfunction topics: `dtRemoteControl`, `dtDroneLink`, `dtDroneBattery`, `dtFlightContact`, `dtMalfunctions`, `dtAirframeCondition`, `dtMalfunctionReactions`, one spare) |
| ⭐ **yours** | if CE-3533 (or anything after it) needs a NEW topic, take it from **264** up. 254 / 255 stay retired (§26 D-5) |
| where it is written | `Hrot/Network/Hrot.Network.NED/AllDescriptors.cs`, beside the retired 254 / 255 |
| ⚠ shared files with behaviors from now on | `SimDescriptors.cs`, `AllDescriptors.cs`, `SharedTranslatorPack.cs`, `HrotOwnershipGroups.cs`, `NedOwnershipGroupBinding.cs`, `CgfLogicPack.cs`, the composition snapshots — append at the end of a list; a snapshot conflict is regenerated, never hand-merged |

⛔ Nothing in your handoff ([HANDOFF_Coordinator_To_Backend_Courses_On_The_Split.md](HANDOFF_Coordinator_To_Backend_Courses_On_The_Split.md)) changes.
