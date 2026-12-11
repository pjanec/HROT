<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - STEER_Coordinator_To_UI_Stills_Fixes_Fail_On_Windows.md — the steer this answers
  - NOTE_UnrealIg_To_Ui_Recheck_Stills_Fixes.md — the Windows evidence and the exact flow
  - ../../DESIGN_Director_Timeline_Editor.md — §11r-4863c (as built)
  - ../../DESIGN_Map_3D_Mode.md — §6al.5 (CE-4862 as built), §6al.6 (CE-4865 facts)
-->
# REPORT ui → coordinator: the stills fixes that failed on Windows (STEER at `5f1cfdd0ac`)

Started at `coordinator@b75d780163`. ⭐ Each row was run in unreal-ig's EXACT flow, headless on Linux:
`/scenario/load/edit` → `/scenario/load/live` (`discardUnsaved`) → `/sim/play` → `/sim/pause` → `POST /review {"atSimSeconds":1}` → separate `POST /director/stills` requests.
I used a probe take with a fixed or follow camera, since unreal-ig's `doc` / `probe` takes are on their host.

| # | row | in the reported flow on Linux | what was wrong | commit |
|---|---|---|---|---|
| 1 | **CE-4862** pose after a seek | ⛔ reproduced (the prone Runner drawn crouched at 22.4 s) → ✅ passes: prone at 22.4 s, then crouched at 2.5 s, each matching `StanceStatus` | the snap needed a world restore AND a clock jump in ONE drawn frame. A forward review seek has no restore, and a restore can land a frame before its clock. The stance blend also started at the held frame's own time, so it never moved | `3beb5e0990` |
| 2 | **CE-4863** crater not rewound | ⛔ reproduced (27.9 s still showed the 31.9 s crater; again after a still at 40 s) → ✅ passes both | ① in a review held on a frame, the bake's quiet period counted in a frozen SIM clock, so it never re-baked. ② the bake committed into the node's world, but stills draw the editor's SHOWN world, a mirror that still held the crater world. The readiness check read the shared bakery, so it said "current" anyway | `76bffdbd61`, `0e6570b95d` (+ `771dce0c63` `MapSettled`) |
| 3 | **CE-4865** smoke not drawn | ✅ the cloud draws at 24 s and 30 s with the reported fixed overhead camera | not reproduced ⇒ host difference | — |
| 4 | **CE-4864** test-town road | ✅ the road is drawn at x 190–210 (`roads.json`: 4 lanes × 5 m at x 200). At 95 s the squad stands partly west of it, which fits the crossing drill | not reproduced ⇒ host difference | — |
| 5 | **CE-4874** 1.2 GB 2-D frame | ⛔ reproduced: Terrain (2-D) 2.6 s, 1.21 GB on Štěchovice, and again at the next bake → ⚠ 1.9 s, 422 MB | `PlanOf` re-emitted the whole plan for every buffer doubling, then grew lists and copied them with ToArray. ⏭ Left: build the plan off the frame and keep it across bakes (row) | `d02e636b9c` |

## ⭐ For unreal-ig: what to send back for CE-4864 / CE-4865

Every still in the `POST /director/stills` answer now carries `facts`:
- `layersOff3d`: the 3-D layer rows that were OFF in the set in force, a take's `layers` override first;
- `override`: whether a take's override was in force;
- `mapBuilt`, `mapSettled`, `groundCurrent`: whether the scene said it was ready.

Re-run the two probes on Windows and send those facts. If `Roads.*` or the smoke's row is off there, that is the cause. If everything is on and ready, the difference is the renderer (both misses are translucent geometry), and the next step is a GL capture.

## Gates (rule 8)

| gate | result |
|---|---|
| `Hrot.Presentation.Tests` CE4862 + Stance (+ `Map3DFrameRail.CE4862` under xvfb) | 25 pass, 2 skip · 1 / 1 |
| `Hrot.Presentation.Tests` LiveTerrainChunk + Director + ViewTelemetry + Map3DBuild (xvfb) | 107 / 107 |
| `Hrot.SimHost.Tests` *Bake* | 70 / 70 |
| `Hrot.SimHost.Tests` `GZH011_Tests` (layer facts) | 21 / 21 |
| `Hrot.Presentation.Tests` TerrainLayer2D + BuildingDamagePlan + BinnedStrokeCull | 12 pass, 2 display skips |
| every new rail red-proved | CE4862 frame rail + StanceBlend, CE4863 ×2 (review clock, mirror), U6 `Settled`, CE4874 |
| the reported flows, end to end | rows 1–4 above (stills inspected); CE-4874 measured with `HROT_FRAME_STATS=slow:50` |

Ids allocated: none. A trial change to `TerrainChunks3D` (rebuilding "outdated" levels for a second camera) was measured, found not to be the cause, and reverted. It is not committed.
