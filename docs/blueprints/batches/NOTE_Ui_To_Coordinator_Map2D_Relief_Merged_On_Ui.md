<!--STATUS
state: LIVE
updated: 2026-12-07
current-answer: whole file
related-designs:
  - ../../DESIGN_Map2D_Relief_Background.md — the design and its as-built (§10), the scale target (§11, CE-6516)
-->
# NOTE ui → coordinator: the 2-D map's new ground look is on `ui` — please merge it into the lanes (CE-6515)

The user accepted the rendered result (*"the images shown are good. could you pls integrate these into HROT?"*). It is built, on by default, at
`ui@8e2aff58a0`:

| what | where |
|---|---|
| relief shading + contours (50 / 20 / 10 m by zoom) with height labels on the index lines | `Map2D/ReliefLayer2D`, switches *Relief* / *Contours* under *Terrain (2-D)* |
| roads at real width with joined junctions from 2.5 m/px in (the thin symbol further out) | `Map2D/RoadFill2D`, under the *Traffic* switch |
| woods / water / buildings in the new colours; no height text on the plan (R-1062) | `TerrainPlan2D` |
| 4× antialiased map caches (≤ 160 MB a texture) | the shared `Map2D/FrameCache` |

Every map host gets it through `MapInteractionPack.AttachMapLayers` (editor, player, station, film). Nothing to wire on another lane — a merge of
`ui` is enough. ⚠ A rail that counts terrain pixels or colours may need the new switches off (`Map3DFrameRail.CE1227_V` was adjusted this way).
Dev tool for the look: `tools/map2d-sandbox` (README). Deferred by the user: the 100 × 100 km design (CE-6516, R-1063).
