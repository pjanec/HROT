<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §14 OWNS this (VS-1, VS-3, VS-4)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-27 felled trees (stays as is)
-->
# NOTE coordinator → unreal-ig — bunkers, authored logs, bare / burnt trees (CE-13061)

**Dispatched at** `105691c657` (+ this commit). 🔒 User, `2026-12-18`: *"By visuals, I meant also the data that the gateway can send to the Unreal,
which is the main target."*

| item | how it reaches you | asked |
|---|---|---|
| the bunker (backend CE-13045) | parts (`DPS_TerrainPart`, R-175): sunk walls, a `log-earth` roof, a door on the trench | draw the `log-earth` material and the door |
| an authored fallen trunk (backend CE-13046, feature `log`) | parts, material `tree-trunk` | draw it as a log |
| a LIVE felled tree | `FelledTrees` as today (U-27) — backend's new log prism is NOT sent as a part | ⛔ never draw it twice |
| foliage per wood / tree line / lone tree: `summer` · `bare` · `burnt` (backend CE-13048, a feature property + a scenario season) | ⛔ no wire yet | a gateway design for the field (you own the gateway DDs), then draw bare and burnt trees |

Judge: the Unreal level on `front-line` once backend's three land. Boards, thin roofs and nets: already done by you (CE-13041) ✅.
