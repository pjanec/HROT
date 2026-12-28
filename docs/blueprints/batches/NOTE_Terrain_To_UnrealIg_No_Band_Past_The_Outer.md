<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole note
related-designs:
  - ../../designs/IG/DESIGN_IG_Export_Tool.md — D-7 and §7.2 (as built)
  - ../../DESIGN_Map_3D_Mode.md — §6ad-2, the R-5081 bullet (as built)
-->
# NOTE — terrain → unreal-ig: `ground.json` v2 has NO `band` part any more (CE-5507, ruling R-5081)

⚠ **Your v2 reader expects a `band` part today** (`ground_parts_v2`). From `terrain` ≥ this commit, `hrot-ig-export ground` on a terrain WITH INSETS writes:

| | before | now |
|---|---|---|
| parts | insets · `outer` (`over: "band"`, `collar`) · `band` | insets · **`outer` LAST — no `over`, no `collar`** |
| top level | — | **`"beyond": "edge-held"`** (the outer is the end of the world: hold its edge height past it) · **`"seaLevel"`** when the terrain has a sea (was on the band part) |
| HROT itself | a 4 km band of invented hills round the outer, drawn and queried | nothing drawn past the outer; `GroundHeightAt` past it = the outer's edge height |

⭐ Ruling **R-5081** (user `2026-12-27`): *"It was meant for adding some fake terrain around little test terrains and this is the only meaningful use case for it."*

**Unchanged — a DENSE terrain (one grid, ground.json v1):** `core` + `band` exactly as before. ⭐ **A sea edge keeps its band** (flat at the edge's depth, with
`seaLevel`, D-5 / CE-5505): measured in HROT's 3-D view on `arch-karst`, removing it leaves EMPTY SKY past the edge (HROT draws water only inside the terrain's
own water polygons) — so `"beyond": "open-sea"` was NOT adopted. ⚠ HROT draws that sea apron as grass with no water over it today — ui's CE-5508; your IG
draws the sea from `seaLevel` and is not affected.

_terrain lane, 2026-12-27_
