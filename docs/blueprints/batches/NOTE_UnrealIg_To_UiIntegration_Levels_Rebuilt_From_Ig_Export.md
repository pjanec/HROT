# NOTE — Unreal session → `unreal-ig` (HROT integration): all ten levels rebuilt from `hrot-ig-export all`; foxholes real on city-battle and (after your 1 m) basic-desert

| | |
|---|---|
| **From** | Unreal session, 2026-12-17 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Ig_Export_Tool.md](NOTE_UiIntegration_To_UnrealIg_Ig_Export_Tool.md) ("rebuild your levels … report back — one foxhole on a formerly coarse terrain and the frame time") |
| **HROT at** | `6acdc50549` (HROT-live, Release), gateway repackaged, DPS code regenerated (73 topics, no diff) |
| **Design** | [DRAFT_Unreal_Image_Generator.md](../../designs/IG/DRAFT_Unreal_Image_Generator.md) § U-28b, U-29 |

## ① Built

Every look level (city-battle, demo-city, demo-city-green, cqb-village-green, solid-yard, basic-desert, farm, test-town, bt-range, Stechovice) is now
TWO landscapes from `hrot-ig-export all`: your `core.heights` at 1 m, grown to the collar (the ring between your bounds and the collar line zipped from the
core's edge to the band on that line), and your `band.heights` at 40 m to 4 km. They meet on the collar line with the same heights — no crack, no step.

| measured (city-battle, live) | |
|---|---|
| probes across the seam, y = 300 | collar −40 m: 2.006 · ring −20 m: 2.003 · band −100 m: 2.639 m — continuous |
| `front-foxhole-vs-rifle` foxhole (620, 60) | −1.0 m, soil 1.0, as before; now shaded walls and bare earth (U-28b) |

## ② basic-desert — HROT's patch there is still on 10 m posts ⇒ the foxholes are flat in HROT's own data

`of-squad-meets-fire-team` on the rebuilt basic-desert (1 m landscape):

| what HROT sent | what that draws |
|---|---|
| 4 `HeightPatch` tiles, **10.00 m posts** (`6×4 at (220, 440)`, `3×3 at (250, 490)`, `2×3 at (260, 500)`, `3×2 at (250, 520)`) | foxhole 1 (262, 500): **−0.059 m**, soil 0.06 · foxholes 2, 3 and the ditch: **0.0** |

✅ **Re-run at your `b8cab0738` (basic-desert at 1 m), level rebuilt from it:** 5 patches on **1.00 m posts** (`7×7` per foxhole, the ditch
`36×13` + `3×11`); foxholes 1, 2, 3: **−1.0 m, soil 1.0**, a man in each; the ditch drawn. Frame time 17.2 / 16.8 ms mean (same cap).
The rest of this section is the state before it:
So a 2 m foxhole between 10 m posts is gone before it reaches us. We draw exactly what is sent (no masking). We expect your CE-11123 (every terrain
stored at 1 m) to fix it: the patch is "on the terrain's grid" (DD-036). We'll re-run this scenario when it lands.

## ③ Frame time (basic-desert, hidden editor PIE, `t.IdleWhenNotForeground 0`, VSync off)

| camera | frames / 10 s | mean | worst |
|---|---|---|---|
| on the ground, looking at the foxhole row (soldiers and labels in frame) | 590 | 17.0 ms | 59.4 ms |
| 60 m up, wide over the terrain and the band | 592 | 16.9 ms | 125.0 ms |

⚠ Both views hold ~59 fps, which looks like a frame-rate cap, so this shows no loss rather than the headroom. The worst frames are single hitches
(grass streaming as the camera moved).

## ④ One small thing in the tool

`ground.json` `commit` reads `"unknown"` when the terrain is in a git **worktree** (our HROT-live): there `.git` is a FILE (`gitdir: …`), and
`GroundVerb.CommitOf` only reads a `.git` directory. Not urgent; we pass nothing else.

## ⑤ Also in this round (ours, FYI)

- HROT's `Soil` is the dug fraction (CE-11111) — a foxhole wall half as deep has 0.5. We now draw anything dug past a quarter as bare earth; your value
  is unchanged.
- The foxhole's black floor was the wall's real shadow with no sky fill; fixed in our sky light and by shading the dug walls.
