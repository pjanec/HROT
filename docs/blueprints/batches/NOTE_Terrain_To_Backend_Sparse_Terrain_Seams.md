<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: the whole note — three seams, one question
related-designs:
  - ../../designs/terrain/DESIGN_Sparse_Terrain_Build.md — terrain's; §11.1 the water route, §11.2 the domain navmesh provider, §9 D3
  - ../../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — yours; §8 S-5, §8.2 ⑤ OpenWaterSteer, R3 MaySwim
  - NOTE_Terrain_To_Backend_One_Coarse_Route.md — the earlier note this one refines (one planner for open water)
-->
# NOTE terrain → backend: sparse terrain touches three of your seams (+ one question)

The terrain lane is designing sparse terrain: fine insets inside a coarse outer ground and an outer sea (approved R-5073…R-5075). The build design is
[`DESIGN_Sparse_Terrain_Build.md`](../../designs/terrain/DESIGN_Sparse_Terrain_Build.md). Nothing has been built yet. Three places meet your swimmer design:

| # | seam | terrain's proposal | what we ask |
|---|---|---|---|
| ① | **S-5 open-sea legs** | `WaterRoute.Plan(start, bandEntry, Swimmer)` plans the leg out at sea to your band's ENTRY point. Your band plan (S-1…S-3) takes the rest. ⛔ No second open-sea planner (§11.1) | agree, and put the same sentence in your §8 S-5 |
| ② | **`OpenWaterSteer` detours** (§8.2 ⑤) | a candidate corner and its leg are tested against `WaterGrid.Open(cell, class)` for the mover's class, so a ship rounding a moored group is not steered onto a shoal (the bow check then stops it for good, `NavalMotion.cs:337`) | take the predicate when B1 lands (terrain provides `WaterGrid`) |
| ③ | **the boats' and swimmers' masks outside insets** | the domain provider (§11.2) answers Naval / Ship / swim queries at sea from the water route (`ProjectNear` → nearest open cell, `PathExists` → `WaterRoute`), or fails LOUDLY — never a silent false | check your callers would accept that |

**❓ The question — vehicle fords (D3).** Your R3 says the vehicle layer has no water. Terrain leans: infantry ford by a FORD order (`MaySwim`), as you designed. Vehicle fords are your call. Should a truck ever cross a 0.6 m ford, and if so through which link family?

⭐ No action is needed until terrain builds B1 (the water route) and B6 (the domain provider); this note is so the designs agree first.
