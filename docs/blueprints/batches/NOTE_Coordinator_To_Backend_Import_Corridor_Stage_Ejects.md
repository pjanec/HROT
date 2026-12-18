<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - ../../DESIGN_Load_GeoReference_From_Nodes.md — §9 OWNS CE-5060's heartbeat-by-progress; known-rot now names this gap
  - ../../designs/modern-front/DESIGN_Front_Line_Terrain.md — the terrain it was measured on
-->
# NOTE coordinator → backend — a first-use import ejects the editor: the corridor stage is silent 18.6 s (CE-13059)

**What:** `--verify front-line-terrain` with a stale import (after unreal-ig changed the input set) fails 2 / 2 with *"the preview did not start"*:
`[TerrainImport] importing 'front-line' …` → `Node 1 (Editor) ejected (heartbeat timeout)` ~9 s later.

**Measured:** the CLI on the same input — `seconds per stage: … corridors 18.6, … navmesh 113.0`; the navmesh reports every ~9 s, the corridor stage
not at all. `TerrainImporter.cs:113-118` reports `levelling 0.2` before `Corridors.Apply` and `0.4` after; `Corridors.cs` has no progress hook ⇒
CE-5060's `LoadProgress.ReportDetail` heartbeat never fires inside it. After a manual `hrot-terrain-import` the scenario passes all 13 rows.

**Asked:** per-corridor (or per-N-posts) progress in `Corridors.Apply`, and a look for any other stage that can exceed the heartbeat window on a
4 × 4 km set. Judge: the scenario from a stale import.
