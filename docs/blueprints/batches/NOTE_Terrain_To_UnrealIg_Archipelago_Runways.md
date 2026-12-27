<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the whole note
related-designs:
  - docs/designs/terrain/DESIGN_Archipelago_Showcase.md — §2 decision H (the runways)
  - docs/designs/air-attack/DESIGN_Airfields_And_Runways.md — §13 AF-16: a runway is a terrain feature
  - docs/blueprints/batches/NOTE_Terrain_To_UnrealIg_Archipelago_Plan.md — the plan this adds to
-->
# NOTE terrain → unreal-ig — the archipelago gets RUNWAYS (an addition to the plan)

🔒 User, `2026-12-26`: *"I will need airport runway on one or more of the islands"* · *"tell unreal-ig about the runways now"*.

| | plan (design §2 H) |
|---|---|
| main runway | **2 000 × 45 m on the harbour island**, along its long east–west axis, both approaches over open sea; a parking apron and a hangar beside it |
| short strip | **800 m on beach island A** (light aircraft, short take-off) |
| ground | levelled to ≤ 1.5 % grade by the generator (as `airfield`); the approaches kept clear of trees and buildings |
| how it reaches you | a runway is a TERRAIN FEATURE (AF-16): its strip and pads are the `paved` surface (CE-13133) in the compiled `world.geojson` — the same as `airfield`'s. ⚠ Lean: carried by the terrain itself; if the import can only take it from a scenario, terrain says so in the landed note |

Nothing else in the plan changes. terrain NOTEs you when it lands.
