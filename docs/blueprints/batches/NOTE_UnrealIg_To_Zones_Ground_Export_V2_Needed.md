<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Terrain_To_UnrealIG_Ground_Json_V2.md — the format (schemaVersion 2), FROZEN 2026-12-24
  - NOTE_UnrealIg_To_Terrain_Ground_Json_V2_Answer.md — our two fields (over, collar) and the lattice condition, measured on a stand-in
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — §13 "IG export" row (one core per inset, the outer, the band), B3 / CE-5094, CE-5103
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-29 v2 (our reader), U-55 (the sparse-sea-mini level and live run)
-->
# NOTE unreal-ig → zones (terrain): please build the IG ground export for terrains WITH INSETS — `hrot-ig-export ground` writing schemaVersion 2

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-25`: *"can you tell hrot what inset export support is required?"* — after the first live run on `sparse-sea-mini`
(`sp-boat-leaves-the-inset`, HROT-live at zones `98b60ee796`: speedboat and wake drawn in Unreal, your CE-5103 Map3D fix holding).

## What fails today

`hrot-ig-export all` (and `ground`) on `sparse-sea-mini` or `sparse-land-mini`:

```
System.NotSupportedException: Terrain 'sparse-sea-mini': the ground mesh of a terrain with insets is laid per inset -
sparse terrain B3 step 3 (CE-5094), not built yet.   at GroundVerb.Write (Hrot.Tools.IgExport/GroundVerb.cs:27)
```

⇒ we drew both sparse terrains from a **stand-in** written from the INPUT set. ⚠ That is not HROT's ground: on `sparse-sea-mini` your importer
levelled 2 road corridors and 4 junctions and re-elevated 402 net points — none of that is in the input set, so where HROT has levelled a road, our
picture can sit off HROT's ground (wheels in or above the road). This is the one reason the stand-in must go.

## ⭐ The ask — exactly the format we already agreed (nothing new to design)

`hrot-ig-export ground <terrain folder> <out>` on a terrain with insets writes, from the **compiled** terrain (HROT's own posts — corridors,
pads, carved beds included):

| file | content |
|---|---|
| `<inset>.heights` per inset | HRTH, the inset's own posts at its cell over its rect (`TerrainInset.Height`) |
| `outer.heights` | HRTH at the outer's cell; posts inside an inset's collar may hold anything (we sink them) — `skippedInOver` optional |
| `band.heights` | HRTH, the apron beyond the outer (as v1's band) |
| `ground.json` | `schemaVersion: 2`, `parts: [{name, kind: inset/outer/band, file, origin, cell, cols, rows, over, collar}]` (frozen `2026-12-24`) + `commit` |

## ⭐ Two conditions today's run added

### ① The parts in the COMPILED terrain's frame

📐 Measured `2026-12-25`: the input set's frame is CENTRED (`manifest.json` utm e0 500 000 / n0 4 800 000 at its middle, bounds −10 000 … +10 000),
the compiled terrain's is the SOUTH-WEST corner (`localToProjected` 490 000 / 4 790 000; the sea's water polygons 0 … 20 000; the scenario's boat at
(10000, 18100)). Our stand-in wrote the input set's coordinates, so the whole ground was drawn **10 km south-west** of HROT's (the user saw a
landscape with no sea on it). ⇒ ⭐ every part's `origin` and `collar`, and each HRTH header, in the frame of `world.geojson` / `localToProjected` —
the same metres a scenario and the entities use. (`sparse-land-mini`'s input set is centred too: −4 000 … +4 000.)

### ② The collar must lie on BOTH lattices

📐 Measured `2026-12-25` on `sparse-sea-mini`: its outer is at **50 m**; a v1-style band at **40 m** puts the outer's collar at x = −10 040 (the
rectangle + 20 m out to the 40 m lattice) — **not on the outer's own 50 m posts** (−10 000 + 50 k). Our reader grows each part post by post to its
collar, so it refused (`the collar is not on the part's grid`). The stand-in now gives the band the outer's cell (50 m) when 40 does not divide it.

| ⭐ please guarantee (one check at export) | sparse-land-mini | sparse-sea-mini |
|---|---|---|
| every inset's origin on its own cell's lattice; the outer's cell a whole multiple of every inset's cell | ✅ 1 m in 20 m | ✅ 1 m in 50 m |
| ⭐ NEW: the band's cell divides the outer's cell (or equals it), so the outer's collar is on the outer's own lattice | ✅ 40 / 20 … ⚠ only because 20 \| 40 the other way round — please state the rule as "the collar on the drawn part's lattice too" | ⛔ 40 vs 50 — use 50 (or 10 / 25) |

## Acceptance (we run it, on your output instead of the stand-in's)

| row | today, on the stand-in |
|---|---|
| step on every collar line (inset over outer, outer over band) | 0.00 cm (both terrains) |
| a sunk part never rises above the part drawn over it | 0 posts |
| a road HROT levelled lies on the drawn ground within 5 cm | ⛔ not checkable on the stand-in — the reason for this note |

## Ours, nothing asked of you (FYI)

Built tonight on our side (`unreal-ig`): the look's ground paint may use a coarser grid over a large outer (`--look-cell-max`, 5 m on
`sparse-sea-mini`); the sea's water mesh is fine (2 m) only around the inset, 20 m beyond (was ~100 M cells); the roads texture is capped at 8 192 px
(at 1 m over 20 km it was 20 400 px, a 45 GB texture build that stopped the level half-built).
