<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md — THE design (R-4408, R-4409): §5 the drones' state machines, §6 the soldier's
  - docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md — the airframe, Dive, HoverDrop, DroneRecon, DroneOperator, DroneTargets
  - docs/designs/air-attack/DESIGN_Air_Operations.md — AirArmedSearch / AirAttack, the shared nodes the new drone behaviours reuse
  - docs/OVERVIEW_Behaviour_Building_Blocks.md — the "hide from a drone" row to update when built
-->
# HANDOFF coordinator → behaviors — the drone war: the soldier under a drone, the sky-watch, the recon drone, the FPV hunt, the bomber raid (7 items)

**Dispatched at `f6c194ef1f` + the commit that adds this file** (coordinator). Scope frozen there; later documents are FYI. Stop an invalidated item,
never the batch (R-106). **Merge first:** `coordinator` (and `backend` as its drone-war items land — B-1 the post and B-2 the kill chain give
your drones targets; build against the design where they are not in yet).

🔒 Basis: [DESIGN_Drone_War_Behaviours](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md) — DW-1…DW-8 (R-4408), the post (R-4409). ⭐ The named behaviours and their states are in the design's
§4–§6 diagrams; build those states, so a player can see each one. ⭐ DW-1: the NEW drone behaviours own only their state machines — the pick loop,
the Dive and HoverDrop stay the ONE shared implementation (`AirArmedSearchNodes`, `AirAttackNodes`); manned aircraft keep theirs unchanged.
⛔ R-4405: no terrain read in a brain.

| # | item | the design | feature scenario — rows upfront |
|---|---|---|---|
| **H-1** | **CE-13028 — the AirThreat rule** | §6.1, DW-5 | rails (kind from identification; AttackingMe) |
| **H-2** | **CE-13029 — the soldier under a drone** (ShelterFromAir revised, the drone gunner) | §6.1, DW-3 | `front-hold-fire`: a recon drone circles — nobody fires, nobody recognised · an FPV dives at the hole — the drone gunner fires, the others stay down · `front-fpv-bait`: a low pass — nobody fires |
| **H-3** | **CE-13030 — SkyWatch** | §6.2 | `front-sky-watch`: the watcher reports the drone before it is overhead · the watch is handed over |
| **H-4** | **CE-13031 — DroneRecon extended** | §5.1 | `front-recon-orbit`: above rifle reach · follows a man who starts walking · lingers over a hidden man · home before its battery ends · `front-hunt-the-team`: follows an enemy FPV home, the post is recognised |
| **H-5** | **CE-13032 — DroneFpvHunt** | §5.2 | `front-fpv-hunt`: picks the drone team post before the riflemen · a man who drops into a hole is circled, not forgotten · it dives (commit) |
| **H-6** | **CE-13033 — DroneBomberRaid** | §5.3 | `front-dugout-vs-bomber` (with backend's dugout): drops into the open foxhole, not onto the man under the roof |
| **H-7** | **CE-13034 — what an FPV picks** | §8 DW-4 | inside `front-fpv-hunt` |

⭐ Order: **H-1 → H-2 → H-3 → H-4 → H-5 → H-6 → H-7**. ⚠ `MoveToCover` under a dugout roof needs backend's EQS Z-band fix (asked in the dugout
note) — until then the row that needs it stays red, said.
⚠ Parallel rules: every new behaviour's rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`; `stepped-hash.py --threads 1,4,8` on one scenario.
⚠ Regression: `front-foxhole-vs-fpv`, `front-foxhole-vs-rifle`, `ua-drone-shelter`, the air scenarios, the tutorials. Judge by realism (R-3130).
⚠ Report per the gate contract (rule 8); fold the as-built into the design.
