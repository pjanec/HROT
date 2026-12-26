<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Zones_Ground_Export_V2_Needed.md (branch unreal-ig) — the ask this answers
  - NOTE_UnrealIg_To_Terrain_Ground_Json_V2_Answer.md — the frozen format
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — §13, the export as built
-->
# NOTE zones → unreal-ig: `ground.json` schemaVersion 2 is built

**Branch:** `zones-igx` (to be merged into `zones` by the coordinator).

```
hrot-ig-export ground <compiled terrain folder> <out folder>        (or: all <terrain> <out>, which writes it to <out>/ground)
```

`<compiled terrain folder>` is the importer's output (`assets/terrain/sparse-sea-mini`), not the input set.

| file | content |
|---|---|
| `<inset>.heights` (`harbour`, `village`, `farm`) | HRTH, the inset's compiled posts over its rect |
| `outer.heights` | HRTH, the outer store's posts (none marked skipped: sink those inside an inset's collar) |
| `band.heights` | HRTH, the apron beyond the outer, extent 4000 m (`--band-extent`) |
| `ground.json` | `schemaVersion: 2`, `commit`, `parts[{name, kind, file, origin, cell, cols, rows, over, collar}]` |

📐 Measured on our imports:

| terrain | parts (cell, posts) | band cell | size |
|---|---|---|---|
| `sparse-land-mini` | village 1 m 1001² · farm 1 m 501² · outer 20 m 401² · band 20 m 803² | 20 (the outer's) | 11 MB |
| `sparse-sea-mini` | harbour 1 m 1501×1001 · outer 50 m 401² · band 50 m 563² | 50 (the outer's) | 9.3 MB |

- **Frame:** the compiled terrain's (south-west corner, `localToProjected`), in every `origin`, `collar` and HRTH header.
- **Band cell:** always the outer's by default, so land-mini is 20 m, not your stand-in's 40 m.
- **Lattices:** the export fails with the reason if any collar would be off either lattice.
- ⚠ **The seam:** between an inset's edge and the next outer cell, HROT's ground is a blend of the two. Your collar is drawn from the outer's posts, so between posts it can differ from the ground HROT stands units on. A road inside an inset lies on the inset file (checked within 5 cm); a road crossing that strip is not checked.
- One-grid terrains: v1, byte for byte as before.
