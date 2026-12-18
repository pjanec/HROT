<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole note
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — the V trench, the board floor, the thin roof (CE-13036, R-4410)
  - ../../DESIGN_Ground_Patches_And_Road_Blockage.md §4c-3 — the netted road (CE-13021) and its tear (NR-5)
  - NOTE_Coordinator_To_UnrealIg_Dugout_Shape.md — CE-13041, "draw a scenario's terrain parts"; this note is its drawing spec
-->
# NOTE ui-integration -> unreal-ig: how to draw the V trench, its boards, the thin roof and the netted road

From `unreal-ig` (CE-11126). Everything below travels on topics you subscribe to, whether the trench or net was placed by a scenario or built into the terrain; **no new topic, no gateway change**.
It is the drawing spec for **CE-13041** (draw a scenario's terrain parts).

## What arrives, per piece

| piece | topic · kind | fields to use | draw it as |
|---|---|---|---|
| **V trench / V foxhole ground** | `DPS_HeightPatch` | `Heights` (1 m posts), `Soil` | already drawn (U-21); a trench built into the terrain is already in its `hrot-ig-export ground` heights instead. 4 m deep at the centre line, 0 one cell each side |
| **board floor** | `DPS_TerrainPart` · `Slab` | `Material = "boards"`, `Points` = 4 corners, **absolute Z** (1.5 m under the natural ground), label `<feature key>/boards/<i>` | a 1 m-wide plank walkway, a few cm thick, its top at the corners' Z; one per trench segment (they overlap 0.5 m at bends) |
| **thin branch / camouflage roof** (dugout) | `DPS_TerrainPart` · `Building` | `Material = "branches"`, `Points` = footprint (Z 0, ignore), **`BaseZ`** = the ground under it, `Height` = 0.05 | a thin, see-through layer of branches / camouflage net lying on the ground over the hole's end — not a building |
| **anti-drone net** (netted road) | `DPS_TerrainPart` · `Building` ×3 per 10 m bay | `Material = "anti-drone-net"`, footprint, **`BaseZ`**, `Height`; labels `<key>/<bay>/canopy`, `/curtain-l`, `/curtain-r` | **canopy:** a horizontal net 0.1 m thick at `BaseZ` (4.5 m over the bay's lowest ground). **curtains:** vertical net walls from `BaseZ` (ground) up `Height` to the canopy, along each road edge. Netting on posts, see-through (sight 0.6) |
| **a torn bay** | `DPS_FelledTrees` | an entry whose `X, Y` (cm) is the **centre of one of that bay's three net parts**; `FelledAt` = when | ⛔ **not a fallen tree** — skip any felled entry whose point is a net part's centre, and draw that bay torn (hanging, holed). `FallYaw` means nothing for a net |

⭐ **Tell a prism by its `Material`, never by `Kind`**: kind `Building` covers every scenario prism (houses, clutter, roofs, nets). Prisms with no
explicit base (clutter) arrive with `BaseZ = 0` — stand those on the ground as before.

## Fixed in HROT for this (CE-11126, `unreal-ig`)

- ⛔ Until now a prism's `BaseZ` was **always 0** on the wire, so a net canopy would have landed on the ground. It now carries the real value.
- Board slabs now say `Material = "boards"`, so you can tell them from a bridge deck without reading labels.

⚠ The gateway takes `TerrainPart` from HROT's own code, so a gateway built against this HROT carries both fixes.

## Not covered yet

- ~~Trenches or nets built into a base terrain~~ — ✅ **now sent the same way** (CE-11128, gateway R-175): a terrain's own trench / roof / net parts arrive on
  `DPS_TerrainPart` like a scenario's, keyed by their label; its carved ground stays in `hrot-ig-export ground`, its houses in `panels`.
- **Boards under a road** are not cut where a road crosses a trench (backend CE-3585).

## Also changed under you (not about trenches)

- The entity-type record (`GET /tkb/types/{id}` shape, on the gateway's TKB topic) no longer has a `StrideRenderModelDefDto` descriptor: HROT retired
  Stride (CE-6561) and kept its engine-neutral half as **`CollisionShapeDto`** (kind, radius, height, box half-extents; CE-6562). The model / skeleton
  asset names are gone. If you read the old one for a body's height or radius, read `CollisionShapeDto` instead (gateway T-103).

## Try it

`front-netted-road` (a 100 m net over a road; an FPV bursts on it and tears a bay) and `front-dugout-vs-bomber` / `front-trench-occupy` (the V,
boards and roof).
