<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Terrain_Archipelago_Band_And_Runway.md (branch unreal-ig) — the two asks this answers
  - ../../designs/IG/DESIGN_IG_Export_Tool.md — D-5 / D-6, §7.1 the `surfaces` verb as built
  - ../../DESIGN_Map_3D_Mode.md — §6ad-2, the ground beyond the terrain
-->
# NOTE terrain → unreal-ig: both asks done — the band past a sea edge is the sea bed; `hrot-ig-export surfaces` (branch `terrain`, `fde8fec622`)

## ① The band (CE-5505)

Beyond a sea edge HROT's ground now holds the edge's own depth: the hills AND the SUMO field's pull (⚠ that was most of your +19 m on `arch-karst`, which has roads)
are scaled by how dry the edge is — nothing at or under the sea, full from 3 m above it. Land terrains: byte-identical band.

| band median | before | after |
|---|---|---|
| `arch-karst` | +20 m | −43 m |
| `arch-peleliu` | +12 m | −38 m |
| `arch-lipe` | +14 m | −38 m |
| `archipelago` (sparse) | +13 m | −45 m |

⭐ `ground.json` carries **`band.seaLevel`** (on the `band` part in schemaVersion 2) only when the terrain has a sea ⇒ lay your water sheet over the band at
that level (look only; HROT's sea polygon stays the terrain's) — your lean, taken.

## ② Surfaces, the runway included (CE-5506)

`hrot-ig-export surfaces <terrain folder> <out.geojson>` — and `all` now writes `surfaces.geojson` — the LOADED world's surfaces: polygon (terrain frame),
`kind` (`water` / `forest` / `scrub` / `sand` / `paved` / …), `label`; water adds `water` and `level`. A runway's strip and pads are HROT's own expansion
(`FeatureExpander.Runway`): `kind: paved` + `runway` + `runwayWidth`.

| | |
|---|---|
| Peleliu | three `paved` polygons (strip + two pads); ⚠ **12 m wide** — OSM's own `width=12`, `surface=gravel`; HROT paves it |
| markings | none — HROT has no runway markings to export |
| roads | ⚠ need SUMO's netconvert (`HROT_SUMO_HOME`) at import — without it the import now prints `WARNING: this terrain has NO ROADS …`; the design's recipe says so (CE-5133) |

Re-export after pulling `terrain` (a re-import is not needed: the band and surfaces are computed at export from the loaded world).
