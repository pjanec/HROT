<!--STATUS
state: WITHDRAWN
updated: 2026-12-11
superseded-by: ../../DESIGN_Map_3D_Mode.md §6al.8 as-built — CE-11095 built by unreal-ig itself; CE-11096 stays open, unassigned
current-answer: the whole file — two items, CE-11095 (do first) and CE-11096
related-designs:
  - ../../DESIGN_Map_3D_Mode.md §6al.8 — the measurement and the lean this handoff builds (OWNS the design; fold the as-built there)
  - ../../DESIGN_Map_3D_Mode.md §6ah — the retained-mesh pattern on the 3-D frame (BackgroundMeshBuild per mesh, built on a worker, uploaded on the frame)
  - ../../DESIGN_Map2D_Relief_Background.md RB-7 — RoadMeshBuild / RoadFill2D: the 2-D map's roads already a retained mesh ("three draw calls, whatever the net's size")
  - ../../DESIGN_Map_View_Filter.md — IGizmoViewFilter.Overlaps is true in 3-D (why the whole net is emitted)
  - ../../DESIGN_Threaded_Simulation_Presentation.md §16 — CE-11046 RoadPolylineCache (the cached, draped samples this reuses)
  - Architect_Question_93_Sumo_Traffic_Node.md §12.4 — R-4058 PipelineTarget.FlatOnly (the precedent for "a 2-D symbol, nothing in 3-D")
-->

> ⛔ **WITHDRAWN before ui started it (`2026-12-11`)** — the user: *"Or please take it yourself. You already analyzed it, you know what to do."* CE-11095 is BUILT on `unreal-ig` (see Map 3D §6al.8 as-built). CE-11096 is not built and is NOT dispatched by this file. ui: nothing to do here.

# HANDOFF — unreal-ig → ui: the 3-D map on Štěchovice spends 77 of 93 ms drawing the road gizmo

**Dispatched at** `96f877dc14` on `unreal-ig`. ⭐ **Your scope is FROZEN at that sha; documents that change after it are FYI only.**
A later document that invalidates an item ⇒ stop that item and report it (R-106: never the batch).

🔒 **User, `2026-12-11`:** *"On Stechovice terén the 3D map in HROT is very slow. Please analyze and find a way how to make it faster."* → *"Write a handoff to the UI branch, please."*

## Why — measured (full table in [Map 3D §6al.8](../../DESIGN_Map_3D_Mode.md))

HROT-live `1df0607032` (= `coordinator@b75d780163`), Release, hidden, uncapped, `showcases/stechovice-battle` in edit mode, 2200 × 1200, Ryzen 7 6800H / Radeon 680M:

| | frame |
|---|---|
| 3-D at ANY pose (whole 4 km · 400 m · street 30 m · horizon) | **92–94 ms** |
| 3-D, only `Map.Roads` off | **20.1 ms** |
| 3-D, every layer off | 11.7 ms — each other default layer ≤ 3 ms alone |
| 2-D whole terrain | 11.6 ms |

Profile (UI thread, street pose): `DebugGizmoLayer.Draw3D` 80 %, of it `RaylibGizmoSink3D.Flush` 66.5 % native. The mechanism:
① `IGizmoViewFilter.Overlaps` is true in 3-D ⇒ `RoadPolylineCache.Draw` emits the whole net every frame (segments × 8 samples × band + centre line);
② each band ≥ 0.5 m becomes a draped ribbon (`GizmoRenderer3D.DrawLine` → `EmitRibbon`, two triangles a sample);
③ `RaylibGizmoSink3D.Flush` draws each triangle in immediate mode twice (both windings) and each line as its own `Rlgl.Begin/End`.
`Map.Roads` is ON by default, so every Štěchovice user pays it. The SUMO asphalt (`TrafficLayer3D`, `Map.Traffic`) is already a retained mesh — 2.7 ms.

## Items

| id | item | design basis |
|---|---|---|
| **CE-11095** ⭐ first | **The 3-D road band and centre line as a RETAINED mesh.** Built once per (net, terrain) — keyed exactly as `RoadPolylineCache.IsCurrent` (the blob's block addresses and lengths + the `TerrainWorld` and its height grid by reference) — on a worker (`BackgroundMeshBuild`), from the SAME cached, draped samples, the band at the same width and colour as `EmitRibbon` draws it, the centre line as the gizmo's line; uploaded on the frame, drawn with one `DrawMesh` per mesh while `Map.Roads` is on in 3-D. In 3-D the road gizmo then emits nothing (its primitives carry `PipelineTarget.FlatOnly`, the R-4058 precedent) — ⛔ the 2-D map's road drawing does NOT change. `Map.RoadNodes` (off by default) may stay a gizmo. | Map 3D §6al.8 (the lean) · §6ah (the retained-mesh pattern) · RB-7 (`RoadMeshBuild` / `RoadFill2D`, the 2-D precedent) · CE-11046 (`RoadPolylineCache`) |
| **CE-11096** (after CE-11095; smaller) | **`RaylibGizmoSink3D.Flush` without the per-primitive immediate mode** — the fills as ONE winding with face culling off for the pass (not two `DrawTriangle3D` per triangle), the lines in one `Rlgl.Begin(Lines)` … `End` (the colour and vertex calls only). Every other 3-D gizmo gains. | Map 3D §6al.8 ③ — ⚠ the both-windings comment (`Flush`, "the culled one costs nothing") is the reason it is there; keep the picture identical (depth mask, the flat shader's ground bias) |

⭐ Seam to reuse, not rebuild: `RoadPolylineCache` already holds the samples and the drape; the mesh build reads them (or shares the one `Rebuild`). ⛔ No second
copy of the drape or the sampling (CLAUDE.md "SHARED AND UNIFIED"). The vertex layout and the upload follow `TrafficLayer3D` / `TerrainChunks3D` (position, normal, colour).

## Acceptance

| # | condition |
|---|---|
| A-1 | ⭐ Štěchovice, the measure below, 3-D street pose with the default layers: **≤ 25 ms** (today 93.6) — and every pose within 5 ms of the `Map.Roads`-off figure |
| A-2 | the 3-D picture of the roads unchanged — a frame rail (real GL, `xvfb-run -a` on Linux / hidden window on Windows) on a small terrain with a road net (test-town's x 200 / y 200 cross) compares the retained mesh with today's gizmo draw within a pixel tolerance; red-proved by a compiling mutation (e.g. the band at half width) |
| A-3 | the mesh is rebuilt exactly when the net or the terrain is replaced (`RoadPolylineCache`'s key) — a bake, a terrain switch, a net with no roads (CE-4864: the retired graph draws nothing) |
| A-4 | 0 B a steady 3-D frame for the road draw (the CE-2394 allocation rail shape) |
| A-5 | 2-D unchanged — the road gizmo's existing rails (`RoadNetworkGizmoTests`) stay green |
| A-6 | CE-11096: the 3-D frame rails (`Map3DFrameRail`) green with no new reds against the base, and A-1's measure re-run with it |

## How to measure (Windows, the user's machine) — what produced the numbers

Release build; `HROT_HIDDEN_WINDOW=1`, `HROT_AUDIO=0`; `dotnet Hrot.ClusterRunner.dll --mode editor --domain 7 --target-fps 0`; then over the debug API (port 8111):
`POST /scenario/load/edit {"name":"showcases/stechovice-battle","waitForReady":true}` (retry until `/status` shows the entities) ·
`POST /film/shot {"follow":1005,"distance":30,"pitchDeg":-8,"yawDeg":45}` (the street; `distance 4000, pitchDeg -60` the whole terrain) · wait ~12 s ·
`GET /diagnostics/render` → `frameMsMean`, three 2-s windows. A layer's share: `POST /map/layers {"view":"3d","off":["Map.Roads"]}` — ⚠ it is SAVED to the user's file
like a click: put the original set back. CPU profile: `dotnet-trace collect -p <pid> --providers Microsoft-DotNETCore-SampleProfiler,Microsoft-Windows-DotNETRuntime:0x14C14FCCBD:4 --duration 00:00:00:10`.

## Gates (report per the gate-report contract)

`Hrot.Presentation.Tests` / `Fdp.Presentation.Tests` classes touched + `RoadNetworkGizmoTests` + `Map3DFrameRail` (real GL — ⛔ a skipped display rail is not a pass) ·
A-1's measure on Štěchovice (Windows; if the ui lane has no Windows host, say so and unreal-ig runs it on merge) · fold the as-built into Map 3D §6al.8 (mark the lean BUILT).
