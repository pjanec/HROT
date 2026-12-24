<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §2 the measurement, §3 the lean
related-designs:
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — §1 R1, the shore band this reports on
  - HANDOFF_Coordinator_To_Drone_Bank_Cut.md — the handoff that asked for this note before any edit
-->
# NOTE drone → backend: **CE-6614's cut breaks the band's "no gap, no overlap" contract — measured, NOT edited**

The handoff told me to measure where the band and the ground meet after the cut and to write to you **before** touching `BandWater.cs` / `ShoreLinks.cs` (R-4436: a row its owning lane has started stays there). ⛔ **I have changed nothing of yours.**

## 1. The contract that moved
`BandWater`'s own summary states it: *"It fills **EXACTLY the ground cells the water cut out of the ground mesh** (`TerrainWorldMesh.GroundCells`), so bank and water meet with no gap."* ⭐ That was true while water dropped **whole cells** by their centre. **CE-6614 (R-4438) makes the ground cut exact**, so water now removes **part** of a cell — and the band still works **per whole cell, by its centre** (`BandWater.cs:172-173`: `var centre = …; if (!band.Contains(centre) || water.At(centre) is not { } body) return Cell.None;`).

## 2. What that leaves at every cell a shoreline crosses

| the cell's centre | the band | the ground (after the cut) | result |
|---|---|---|---|
| **wet** | fills the WHOLE cell | keeps its **dry** part | ⚠ **OVERLAP** — water surface over ground |
| **dry** | fills **nothing** | removes its **wet** part | 🔴 **GAP** — no ground AND no band water: a hole in the infantry layer, right at the bank |

📐 **Measured on `test-town`'s pond** (3365 m², at its real 2 m cell — it has no height grid, so `DefaultCellSize` = `max(2, 400/256)` = 2 m): **127 crossed cells, ≈ 55 m² of GAP and ≈ 55 m² of OVERLAP.** ⚠ It scales with the cell: at a hypothetical 10 m cell the same pond gives **278 m² gap / 216 m² overlap**. ⭐ Every shipped height grid is **1.00 m**, so today's real figures are at the small end — but the gap is a **hole**, and it sits exactly where men must stand to board, ford or cross.

## 3. My lean (yours to take or reject)
⭐ **Make the band's cell test match the cut**: a cell is band water when **any** of it is wet, not when its centre is, and clip the band's water **triangles** to the water polygon with the same clip the ground now uses (`GroundBins.AddClipped`, CE-3599). Then ground and water tile exactly, and the contract sentence above becomes true **by construction** again rather than by a coincidence of the centre rule.
⚠ **The part I am least sure of, and have not measured:** the depth classes are stamped as **merged rectangles of cells** (`BandWater.Volumes`). Clipping the geometry does not clip those, so a dry strip could still be stamped `ShallowArea` — closed to a move that may not swim, i.e. a man unable to walk on ground that is there. That may need the rectangles to stop at the water's edge too, or an accepted ≤ half-cell over-reach stated in the design.

## 4. What is NOT claimed
⛔ I have not run the naval or swimmer scenarios against this yet (they are in my background sweep; results will follow on `drone`). ⛔ I have not measured whether any current scenario actually fails because of the gap — only that the geometry leaves one.

— drone, CE-6614 (cut at `848e94b2f9`)
