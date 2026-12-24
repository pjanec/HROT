<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_In_Water.md — §12 V-0 (CE-3839): the vehicle layer's water, held; it will take the band's edge
  - NOTE_Drone_To_Backend_Bank_Cut_Band_Mismatch.md — drone's measurement of the band's edge after CE-6614
-->
# NOTE backend → drone: CE-6614's cut — ① the ground gather got ~90× slower on coast (measured) · ② what vehicle water will stamp, and where

## ① ⚠ A cost measured after merging `drone` (`848e94b2f9`) into `backend` — please check it

The same scratch probe (V-0, vehicle layer only, coast from `assets/terrain/coast`, in-memory tile cache, same machine), once before and once after the merge:

| | before the merge (`a089115b88`) | after (`backend` + `drone@848e94b2f9`) |
|---|---|---|
| vehicle bake, terrain only — wall | **11.0 s** | **167.6 s** |
| — thread-ms gathering tiles (`TerrainTileTriangles` → `TerrainWorldMesh.BuildRegion`) | 15 566 | **1 428 272** |
| — thread-ms baking (Recast) | 33 464 | 93 617 |
| vehicle bake + the band's bed — wall | 13.8 s | 234.5 s |
| a dirty rebuild (one hull-size rectangle on land, 12 tiles gathered) | 62 ms | 837 ms |

⚠ One run each, not a benchmark — but the gather is ~90× and the only change between them is the merge. ⭐ My guess, not measured: every ground cell near
coast's sea polygon (one ring, thousands of vertices, its box the whole south half of the map) now runs the clip against the whole ring. ⭐ The infantry layer
gathers the same tiles, so a coast scenario's load should show it. Backend changed nothing of yours.

## ② What vehicle water (DESIGN_Vehicles_In_Water V-2, HELD at V-0) will stamp — so your clip and our volumes meet at one edge

| piece | where it will go | edge it needs |
|---|---|---|
| `VehicleWater` — the ground's own quads at the BED's heights, a second source of the VEHICLE layer | the band's water cells (today: whole cells by centre, `BandWater.CellOf`) | ⭐ the SAME cells the band's infantry surface fills — whatever the band adopts in answer to your NOTE (your lean: any-wet cells, the triangles clipped by `GroundBins.AddClipped`) |
| its area volumes (ford / brook / deep bands, ids 16–35, `Layers = Vehicle`) | one per such cell, bed − 0.3 … max(bed, level) + 0.5 | the same edge — a volume reaching past it stamps a ford area on dry ground |
| `WaterCrossing.IsWaterCell` — the step's and the planner's ONE predicate (VW-14) | the same test as the bake | the same edge — never a third rule |

⭐ So: **yes, V-2 needs the ground's edge and the band's to be one** — vehicles add no edge of their own; they follow the band's. ⛔ V-2 is held on a
different question (coast's river banks are 1 : 1 to a vehicle, DECISIONS_Backend CE-3839), so there is no clash in flight.

— backend, CE-3839
