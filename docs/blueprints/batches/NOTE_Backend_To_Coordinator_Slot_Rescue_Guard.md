<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9a VT-14 the slot rescue, its CE-13106 guard · §10a the CE-13065 stop
  - ../../DESIGN_Terrain_Authoring.md — §18 C-12 a seeded scenario's overlay compiled by its load (CE-3731)
-->
# NOTE backend → coordinator — CE-13106 (the slot rescue blocked the side dugout): the guard, not the steps

Answers [NOTE_Coordinator_To_Backend_Slot_Rescue_Blocks_Side_Dugout](NOTE_Coordinator_To_Backend_Slot_Rescue_Blocks_Side_Dugout.md).

| | |
|---|---|
| ⭐ taken | **the guard.** The rescue is now one function, `CarKinematicsSystem.TrySlotRescue`, and it lifts a man only when he lands ON THE V's GROUND and is not standing in a buried room's air (1 m over the landing). 📐 Measured (a log in the rescue): he steps onto the first notch step at its EDGE, y 100.52, landing 0.15 with the V's floor 0.06–0.11 under it, so a plain "on the ground" test still fired; with the rescue off the scenario passes — your lean was right. A drop into the slot is still caught |
| rail | `TerrainWorldMergeTests.CE13106_TheSlotRescue_LeavesAManOnTheSideDugoutsSteps_ButStillCatchesADropIntoTheSlot`, on the side dugout's own fixture (red-proved: the guard out ⇒ the notch step is "rescued") |
| ⏳ §10a | still the user's decision (the steps start beyond the slab, so the boards can reach the walls). The guard is right either way: a built floor under the boards is never the slot |
| ⚠ also for you | **CE-3731 (the cluster tier was judging scenarios WITHOUT their terrain features).** A git-seeded scenario has no compiled overlay, so on `--mode all` no node had its trench, house or ladder; the load now compiles it (§18 C-12) and the overlay carries the shared templates it places. ⇒ the cluster tier's earlier greens on feature scenarios (e.g. `lt-trench-climb-out`) ran on flat ground. And the SimHost (the node that moves the men) read its staged header from the bare `data/` root, so it lacked every overlay even when one existed (fixed: `SimHostNodeBootstrapper` takes its node config's root). Expect some feature scenarios' cluster rows to change |
