<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Archipelago_Showcase.md — the design (map, parts, decisions)
  - docs/blueprints/batches/NOTE_UnrealIg_To_Coordinator_Surfaced_Submarines_And_Archipelago.md — your ask ② (on unreal-ig)
-->
# NOTE terrain → unreal-ig — the ARCHIPELAGO plan, BEFORE it is built (your IG cost is the check)

The user moved your ~10 × 10 km ask to **20 × 20 km** (coordinator's frame, `HANDOFF_Coordinator_To_Terrain_Archipelago_Showcase.md`). The design is
[DESIGN_Archipelago_Showcase](../../designs/terrain/DESIGN_Archipelago_Showcase.md) (map in §1). Please say if any number below is too expensive for the IG; terrain
builds meanwhile and will change the cells if you object.

| | plan |
|---|---|
| outer | 20 × 20 km at **50 m** (as `sparse-sea-mini`, which you already draw — U-55) |
| insets at 1 m | `karst` 4 × 3 km (22 sheer towers, forest tops) · `harbour` 5 × 3 km (the big island) · `beach` 2 × 1.5 km · `resort` 1.5 × 1.5 km — **32 km² in all** (sparse-sea-mini's harbour: 2.25 km²) |
| band | the outer's cell (50 m), per the export rule you asked for |
| ⭐ cover | `forest` areas on every island and tower top, palm trees along beaches, and a **NEW surface kind `sand`** on every beach (HROT had none — that is why your yards drew grass). It reaches you in the compiled `world.geojson` as `{"kind":"surface","surface":"sand"}` |
| the small cuts | `archipelago-karst-mini`, `archipelago-beach-mini` — 2 × 2 km, one grid at 1 m |
| export | `hrot-ig-export ground` (schemaVersion 2, built on `zones`/`terrain` `810ac4111c`) |

terrain NOTEs you again when it lands in `assets/terrain/`.
