<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Archipelago_Showcase.md — §0 v2 (real islands composed), the map in §1 drawn from OSM
  - docs/blueprints/batches/NOTE_Terrain_To_UnrealIg_Archipelago_Plan.md — the first plan; its shapes are SUPERSEDED by this note
  - docs/blueprints/batches/NOTE_Terrain_To_UnrealIg_Archipelago_Runways.md — the runways; the main one is now Peleliu's real runway
-->
# NOTE terrain → unreal-ig — the archipelago is now REAL ISLANDS, composed (supersedes the synthetic shapes of the plan note)

🔒 User, `2026-12-26`: *"take inspiration from real world island shapes and roads … not fully synthetic"* · *"combine real islands from different parts of the world placed
closer together"* · *"Real including vegetation, hauses, roads"* · *"tell unreal-ig about the real islands"*.

Each island is a REAL place, moved (translation only — no rotation, no scale) into the same 20 × 20 km sea. Map: [design §1](../../designs/terrain/DESIGN_Archipelago_Showcase.md) (drawn from OSM).

| island | real place | what comes with it (OSM, measured) | placed at (input frame m) |
|---|---|---|---|
| Peleliu | Palau | its real **1 829 m runway (04/22)** — the main runway now (replaces the 2 km one of the runways note); the WWII landing beaches; 223 buildings, 119 roads | (3000, −3300) |
| the karst cluster | Phang Nga Bay, Thailand | 36 islet outlines — James Bond Island, Ko Khao Phing Kan …, Ko Panyi; 18 buildings, 59 roads | (−5000, 3000) |
| Ko Lipe | Thailand | **991 buildings**, 163 roads, its beaches and resorts | (5500, 5000) |

| for the IG | |
|---|---|
| unchanged from the plan | outer 50 m, the islands as 1 m insets, the band at 50 m, export `ground.json` v2, the `sand` surface kind |
| ⭐ new | heights are the real Copernicus GLO-30 (karst cliffs steepened inside each islet's outline); vegetation is real (OSM woods / trees, gaps from ESA WorldCover 10 m); **houses are real OSM footprints** — many more than a synthetic set (Ko Lipe alone ~1 000) |
| ⚠ designed, not real | the sea bed between the islands (the deep channel, the reef, the ferry depths) |
| ⚠ inset area | Peleliu ~5 × 4 km is the largest; the total is measured when it imports and you get the number in the landed note |
| licences | OSM (ODbL), Copernicus, ESA WorldCover (CC-BY 4.0) — credited in the terrain's manifest; please carry the credits into the level |

terrain NOTEs you again when it lands in `assets/terrain/`.
