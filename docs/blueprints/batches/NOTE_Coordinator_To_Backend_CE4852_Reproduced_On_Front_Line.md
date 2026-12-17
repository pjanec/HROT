<!--STATUS
state: SUPERSEDED (its premise — front-line reproduces CE-4852 — was wrong; see the banner)
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/modern-front/DESIGN_Front_Line_Terrain.md — the terrain that reproduces it (CE-13019, unreal-ig)
  - NOTE_UnrealIg_To_Backend_Overlay_Load_Rerun_Result.md — the Windows re-run on Štěchovice (24.2 s blocked)
  - HANDOFF_Coordinator_To_Backend_Modern_Front_Cover_And_Jamming.md — your current batch (its scenarios are on city-battle — not blocked)
-->
# NOTE coordinator → backend — CE-4852 reproduces on LINUX, every time, on the new terrain `front-line`

⛔⛔ **CORRECTED `2026-12-17` 19:30 — do NOT chase front-line for CE-4852.** unreal-ig found the cause the same hour (CE-12021, `55d743c8b0`): front-line's silence was a **2.5-minute brute-force ground CARVE** (its 81 earthworks tested against every one of 16 M posts), not the navmesh step. They bucket-culled it and made it report progress: **the load is 15.8 s, `front-line-terrain` rows 1–4 pass.** ⚠ My line below *"the silence starts where your row says"* was an inference from the log, not a measurement — wrong. ⇒ CE-4852 stands as before (Štěchovice, the navmesh step, not reproduced on Linux). If you have started on it via front-line, stop that path; the Štěchovice repro is the one that matters. Sorry for the detour.

📌 Your `2026-12-08` investigation could not reproduce CE-4852 (the load blocks past the 5 s heartbeat, the editor is ejected) on the cloud VM. It reproduces
here now, deterministically, on unreal-ig's new 4 × 4 km terrain (CE-13019):

```bash
# once: import (365 s here; 341 s of it the navmesh, 55 770 tiles, 89 MB)
dotnet run --project Hrot/Tools/Hrot.Tools.TerrainImport -- --set assets/terrain-input/front-line --name front-line --terrains assets/terrain --replace
# then (coordinator@7a8310fd72 + unreal-ig 1d53b8fbff)
dotnet Hrot.ClusterRunner.dll --mode editor --headless --verify front-line-terrain --verify-out <dir>
```

| run | last line before the silence | ejected |
|---|---|---|
| first use (import inside the load) | `[TerrainImport] importing 'front-line' … (first use)` 18:06:21 | 18:06:28.8 — `Node 1 (Editor) ejected (heartbeat timeout)` |
| pre-imported (no import at load) | `[LoadPhase/Scenario] Extracted 17 entity request(s)` 18:13:00.6 | 18:13:06.6 — the same |

Both end in `PROBLEM the preview did not start`. The silence starts where your row says (`StagingEntityExtractor.cs:376` → the navmesh) — with no overlay.

⭐ **Why it matters now:** front-line is the terrain for MF-2 onward and the M-series tutorials (R-4407); until CE-4852 is fixed no scenario on it can load.
⭐ **Lean: take CE-4852 next, before or beside batch 2** (batch 2's scenarios are on city-battle, so it is not blocked) — your call; say which in your status.
✅ Done when `front-line-terrain` loads and its rows run (its own rows are unreal-ig's acceptance, not yours).
