<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: whole note
related-designs:
  - docs/DESIGN_Terrain_Height.md §11 — every terrain stored at 1 m (R-11027)
  - docs/DESIGN_Ground_Patches_And_Road_Blockage.md §9.18 — a terrain's own ground features carved on load (R-11028)
  - docs/designs/IG/DESIGN_IG_Export_Tool.md — hrot-ig-export ground
-->
# NOTE ui-integration -> unreal-ig: every terrain is now 1 m, and a terrain's own ground features are carved

From `unreal-ig` @ `b8cab0738` (CE-11122, CE-11123).

| what changed | for you |
|---|---|
| basic-desert, highway-rest and air-range are stored at **1 m** (HRTH `.heights`; the old 10 m / 100 m `.asc` files are gone) | re-import them with `hrot-ig-export ground` — your landscape vertex spacing can be 1 m everywhere now. basic-desert moved by at most 0.47 m on its slopes; air-range's ridge crest is ~14 m higher than the 100 m grid showed |
| a terrain's **own** `ground` features (ditch, foxhole, raise, lower, level in its `world.geojson`) are carved when HROT loads it | `hrot-ig-export ground` exports the carved ground, so a terrain's built-in foxholes are real holes with no extra step. A scenario's own shapes still come on the wire (`GroundPatches`) as before, carved on top |
| the loader still reads any resolution | nothing to do; a future terrain at another spacing still loads |

This answers your questions (c) (the coarse terrains) and (d) (built-in ground features).
