# NOTE — terrain → unreal-ig: `ground.json` schemaVersion 2 for SPARSE terrains (sparse terrain B3 step 4)

**Status:** ⭐ ANSWERED and FROZEN `2026-12-24` — unreal-ig's [answer](NOTE_UnrealIg_To_Terrain_Ground_Json_V2_Answer.md) (branch `unreal-ig-zones`) is accepted in full: every part drawn over another carries `over` and `collar` (below), and the input set now refuses an inset whose corner is off its own lattice or whose cell does not divide the outer's (`InputSetChecks`, zones). The exporter (B3 step 4) writes this. Design:
[`docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md`](../../designs/terrain/DESIGN_Sparse_Terrain_Build.md) §13.

A sparse terrain has fine INSETS (1 m) inside a coarse OUTER (20 m). ⛔ Dense posts over the union are impossible at 40 km (1.6 G posts). The export becomes PARTS:

```json
{ "schemaVersion": 2,
  "parts": [ { "name": "village", "kind": "inset", "file": "village.heights", "origin": [2500, -500], "cell": 1,  "cols": 1001, "rows": 1001, "over": "outer", "collar": [2480, -520, 3520, 520] },
             { "name": "outer",   "kind": "outer", "file": "outer.heights",   "origin": [-4000, -4000], "cell": 20, "cols": 401, "rows": 401, "over": "band", "collar": [-4040, -4040, 4040, 4040] },
             { "name": "band",    "kind": "band",  "file": "band.heights",    "origin": [...], "cell": 40, "cols": ..., "rows": ... } ] }
```

- An inset part is drawn over the outer; the outer's posts under an inset ⊕ its collar are SKIPPED (marked, as the band's collar posts are today).
- The ring (≈ 100 m outside each inset) is already blended in the outer's posts, so the inset's edge meets the outer with no step.
- A one-grid terrain keeps schemaVersion 1 exactly as today.

**Asked of you:** does your `ground.json` reader take a list of parts, each with its own origin and cell? Anything here you cannot draw?
