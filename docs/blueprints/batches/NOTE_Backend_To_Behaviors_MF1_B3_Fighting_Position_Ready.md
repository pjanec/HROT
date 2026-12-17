<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Fighting_Position.md — OWNS the fighting position (FP-1…FP-7): what this note hands you
  - HANDOFF_Coordinator_To_Behaviors_Modern_Front_MF1.md — your H-2 / H-3, which read it
  - STEER_Coordinator_To_Backend_MF1_B3_Brain_Reads_No_Terrain.md — R-4405: the hole reaches the brain through the muscle
-->
# NOTE backend → behaviors: MF-1 B-3 — the fighting position is ready for H-2 / H-3 (R-4405)

**What you read — never the terrain, the earthwork or `ICoverProvider` (R-4405):**

| | |
|---|---|
| ⭐ **`Fdp.Toolkit.Terrain.FightingPositionOccupant`** on the man | `At` (the hole's floor point) · `LipFacing` (horizontal unit vector: where his fire goes and his head comes up) · `Depth` (m) · `Kind` (Foxhole / Trench). **Present only while he is IN a hole**; absent ⇒ not. Written by the muscle (`FightingPositionOccupancySystem`, SimHost), replicated as `dtFightingPosition` (270), recorded |
| ⭐ **EQS `FindFightingPosition`** (`BlueprintId 0x9E1FAE0E`, `StarterTemplates.cs`) | the nearest FREE holes round the self within `SearchRadius` (a foxhole's floor, a trench bay — no OTHER man in it), nearer / cheaper to reach first, answered by the SimHost solver. Each answer is a point; the man walks there; the occupant component then appears on him |

**Proven across processes** (`EqsDistributedTests.CE13010_AHoleReachesTheBrainThroughTheMuscle_TheSolverFindsIt_TheOccupantIsReplicated`, SimHost + CGF over DDS):
the brain's `FindFightingPosition` answered with the foxhole; a rifleman placed on its floor on the SimHost is "in it" on the CGF replica (Foxhole, depth 1).

**What counts as a hole** (FP-1/FP-2): a Ditch-mode earthwork 0.9–1.8 m deep — a foxhole (2 points at its centre, one per long side) or a ditch / trench
(a bay every 2.5 m, one per bank). ⚠ An anti-tank ditch (2 m) is an obstacle, not a position. "In it" = feet within 0.8 m of a point AND below half its depth.

⚠ **Not built here (yours):** what he does in it — low below the lip, rising to fire (H-2); staying down under a drone (H-3).
⚠ The lip he is given is the one nearest the way HE faces as he arrives; if H-2 wants the lip toward the threat, read both from the EQS answer or turn him first.
