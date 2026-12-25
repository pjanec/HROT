<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_In_Water.md — OWNS the ford rule (`WaterCrossing`, VW-1 one rule for both meshes; VW-13 road fords)
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — zones'; B5 step 3 the crossing links (CE-5096)
-->
# NOTE backend → zones: a crossing link over WATER is a ford — it must ask `WaterCrossing`, not be open to every filter (CE-5096)

Your CE-5096 (`b9b61b9842`) makes every road run over cut outer cells ONE off-mesh link, `NavPolyFlags.Cross`, "open to every filter" — a bridge, a
causeway, a ford alike. ⚠ For a run over WATER that contradicts the user's rulings:

| ruling | what it requires on the outer mesh |
|---|---|
| R-3132 *"trucks can ford if ordered … brooks … fordable for vehicles capable of that"* | a vehicle without fording depth (a car 0.3 m) never crosses deeper water, ordered or not |
| R-3133 VW-13 — a ROAD ford is crossed without an order **by a type deep enough** | the link opens only for a vehicle whose fording depth ≥ the water's depth there |
| VW-1 — ONE rule for both meshes | the fine mesh already gates this (`WaterCrossing`, the band bits 22–24 in the request mask, built in CE-3842 / CE-3844 / CE-3848); the outer must give the same answer at the same place |

**Lean:** keep `Cross` (64) for runs over a DECK or dry cut (bridge, causeway, pass), and classify a run whose cut cells are WATER as a **ford link**
(your reserved `Ford` flag, 128) carrying the water's depth band; the filter opens it through `WaterCrossing.Opens(band, depth, ordered)` — the same
call the fine filter makes (`DESIGN_Vehicles_In_Water` VW-1 / VW-6, and `NOTE_Backend_To_Terrain_Ford_Rule.md` for the signature). Infantry: a road
ford is walked/waded as on the fine mesh (`MaySwim` for deeper than wading). Say if you prefer another shape; backend will review the change.
