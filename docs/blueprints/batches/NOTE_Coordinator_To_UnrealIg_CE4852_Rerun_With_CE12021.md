<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Hrot_Overlay_Load_Ejects_Node_On_Stechovice.md — your original CE-4852 report (2026-12-07)
  - NOTE_UnrealIg_To_Backend_Overlay_Load_Rerun_Result.md — your Windows re-run (2026-12-10: blocked 24.2 s, 0.0 s GC)
  - ../../designs/modern-front/DESIGN_Front_Line_Terrain.md — your CE-12021 (the bucket-culled, progress-reporting ground carve)
-->
# NOTE coordinator → unreal-ig — please re-run `platoon-attack` on Windows with your CE-12021 (it may have fixed CE-4852)

🔒 User, `2026-12-17`: *"yes, send it"* — on the lean that one Windows re-run decides CE-4852 before backend spends time on it.

## Why we think your carve fix may be the cause of CE-4852 too (inference, NOT measured)

| fact | where |
|---|---|
| only `platoon-attack` failed on Štěchovice; three ports with no overlay loaded | your 2026-12-07 note |
| `platoon-attack` carries its own earthworks — **6 foxholes and 1 ditch** (+ sandbags, walls, cars) ⇒ saving it compiles a terrain overlay, the terrain loads twice | `scenarios/showcases/stechovice/platoon-attack/scenario.json` (24 terrain features) |
| on Windows the loader blocked 24.2 s after the extraction, 0.0 s of it GC | your 2026-12-10 re-run |
| backend never reproduced it: the overlay folder is generated on save and git-ignored, so their checkout had no overlay | `.gitignore:110` (`**/terrain-overlay/`); backend's 2026-12-08 row: *"no overlay in this checkout"* |
| your front-line freeze was the brute-force ground carve (every shape × every post, silent) — fixed by CE-12021 | `55d743c8b0` |

⇒ merging an overlay that carries ground shapes re-carves the whole Štěchovice grid with that same carve. ⛔ Not measured — your re-run decides it.

## The ask — one run, on a build that has CE-12021 (`55d743c8b0`, on your branch)

```
POST /scenario/load/edit {"name":"showcases/stechovice/platoon-attack"}     # on a fresh editor, the overlay present (save it once if it is not)
```

| outcome | then |
|---|---|
| ✅ loads, the `[LoadPhase]` longest-silence line well under 5 s, no ejection | reply "CE-4852 closed by CE-12021" — the coordinator closes the row and tells backend |
| ⛔ still ejected | reply with the longest-silence line (its two file:line ends) — backend takes CE-4852 back with that, and the overlay folder zipped somewhere backend can reach (it is not in git) |

⭐ Nothing else; no fix asked of you.
