<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
supersedes: NOTE_Coordinator_To_Terrain_Archipelago.md (the 10 × 10 km ask) — this frame replaces it
related-designs:
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — the coarse outer + fine insets this builds on (sparse-sea-mini is already 20 × 20 km; opensea 40 km, three insets)
  - ../../designs/naval/DESIGN_Water_And_Boats.md · ../../designs/undersea/DESIGN_Undersea_Warfare.md · ../../designs/naval/DESIGN_Shipboard_Aviation.md — what will sail, dive and land on it
  - NOTE_UnrealIg_To_Coordinator_Surfaced_Submarines_And_Archipelago.md — unreal-ig's wishes (on `unreal-ig`) and its warning: a 20 km sea cost ~100 M water cells (U-55)
-->
# HANDOFF coordinator → terrain: the ARCHIPELAGO showcase terrain — a FRAME; you design the details as step 1

Dispatched at `1dcb1c6b7f`. Scope frozen at the dispatch sha. 🔒 User, `2026-12-26`: *"Can the archipelago be much bigger, like 20x20km of coarse open sea terrain with
island insets, some [close] to each other like in Phang Nga Bay for impressive speed boat runs and chasing and beaches, but also where boats can land and land attack/defend
operations can [run] and where we can do some helicopter duels or other impressive civil and military like actions, including those with submarine, ferry, harbor attack etc.
I need a nice environment with green islands and sea to demonstrate various features of hrot engine in all in one terrain combining maritime with land and visually attractive stuff."*

⭐ **Goal:** ONE showcase terrain — green islands in a blue sea — on which every maritime + land feature can be shown together. ⚠ It is a SHOWCASE (R-4442: showcases are
never regression tests; CLAUDE.md "develop on minimal data" still holds for FEATURE work) ⇒ deliver also the small cuts below.

## Key decisions — leans (design them, measure, say where you deviate)

| # | decision | ⭐ lean | why |
|---|---|---|---|
| A | the build | a new TerrainSynth preset `archipelago` on the SPARSE model (§2): coarse outer 20 × 20 km at 50 m, the islands' fine parts as 1 m insets | the model and the IG drawing (U-55) exist; `sparse-sea-mini` already proves 20 km |
| B | ⭐ the karst cluster (Phang Nga) | 15–30 limestone TOWERS in a ~4 × 3 km inset: sheer sides (near-vertical, no overhangs — a height field), green tops, 30–200 m channels between them, a few sea caves left out | the speed-boat runs and chases; steep sides need the heights at 1 m and the water polygon cut round each (`SeaIslands`, CE-5104) |
| C | the islands | **one large island** (~5 × 3 km: a harbour town with quay, ferry berth and a gangway-capable ship berth, roads, a village inland, a helipad, a defensive position on a ridge) · **two or three medium** (landing beaches, a jetty, a resort cove) · **the karst cluster** · many rocks / skerries in the coarse outer | landings, attack / defend, the harbour attack, civil life, the ferry |
| D | ⭐ water depth | a DEEP channel ≥ 30 m (the submarine dives — Type 209 draws 5.5 m and needs room to hide, TKB 167) · channels 10–25 m between islands · shallows and reefs too shallow for a surfaced Type 209 (routing matters) · open sea 40–100 m | the submarine, the ferry route, boats that must find their way |
| E | ⭐ green and sandy | vegetation COVER data on every island (jungle / forest on the towers and hills, palms at beaches), sand cover on beaches | unreal-ig's ask: harbour-yard / beach-yard have no cover, so they draw plain grass |
| F | the ferry | a route between the harbour town and a medium island, deep enough for the car ferry (CE-5121's LCT / the Cinderella) | the ferry features (drive-on, sail, berth astern) |
| G | ⭐ the small cuts (minimal data) | `archipelago-karst-mini` (one 2 × 2 km cut of the towers + channel) and `archipelago-beach-mini` (a landing beach + village) | feature scenarios run on these, never on the 20 km terrain |

## Fences

⛔ No new terrain MODEL — the sparse build as it is (insets, the outer bake, the water hand-over). ⛔ No overhangs or caves (height field). ⛔ The shared terrains stay unchanged.
⚠ Check the IG cost WITH unreal-ig before choosing the outer cell size (its 20 km sea cost ~100 M water cells, U-55) — NOTE them your plan first.

## Acceptance

① the design (diagram first — the island map as an SVG, the inset table, the depth bands) in `docs/designs/terrain/` · ② the preset builds and loads within the sparse budget
measured for `sparse-sea-mini` / `bigland` · ③ scenarios on the **cuts**: a speedboat run between towers (no grounding, never through a cliff) · a submarine dives in the deep
channel and is refused the shallows · a landing on the beach and an attack inland · ④ a picture: the terrain's `preview.jpg` · ⑤ unreal-ig NOTEd when it lands in `assets/terrain/`.
