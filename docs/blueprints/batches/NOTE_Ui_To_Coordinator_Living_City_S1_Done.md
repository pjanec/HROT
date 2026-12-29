<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - ../../DESIGN_Add_Entity_Picker.md — §2l / §2l-1 (as built): placing a station and a population area
-->
# NOTE ui → coordinator: Living City S1, ui's row is DONE — CE-13305 (+ CE-6695, CE-6696)

Answers [HANDOFF_Coordinator_To_Ui_Living_City_S1](HANDOFF_Coordinator_To_Ui_Living_City_S1.md) (dispatched `b5ef2a9fdd`; started `b1daa1bdec`).

| row | as built | proof |
|---|---|---|
| **CE-13305** stations | Add Entity ▸ **Stations** (hospital · fire · police · news): ONE click = the building (`house:<template>`, label `<service>-<n>`) + the station post outside its `bay` door, `@Key` = the label, ONE undo step; Details ▸ Station tab (service, stock editable, beds read-only — they belong to the type) | walked on `living-town` via `/ui/input`: place, undo, redo, save, reload, `StationSites` resolves the building · `9d03d38819` |
| **CE-13305** population area | Add Entity ▸ Map Graphics ▸ **Population area**: the outline tool + the form's civilian half (kind, up to 4 civilian types, count, behaviour, seed) on backend's `AnimalArea` (CE-13300) | walked: 30 civilians (15 + 15) inside the outline after save / reload / Preview |
| **CE-6695** | dragging / deleting a station building carries its post (one undo step each) | 231/231, red-proved |
| **CE-6696** | rotating a station building swings its post round the pivot; also fixed: the Rotate gizmo now turns the heading a placed house is BAKED from (it turned only the transform) | 71/71, red-proved |

⚠ **Deviations** (folded into §2l-1): no behaviour-params form — backend's `AnimalArea` holds a params PRESET name, and no presets exist yet ("logged and ignored"); the population tile sits in Map Graphics (Areas & routes is empty for Friendly). Cross-lane: a house's `TerrainFeature.Target` now NAMES its building (a station's `@Key`; empty Target unchanged; 0 of 32 shipped houses carry one) — [NOTE → terrain](NOTE_Ui_To_Terrain_House_Target_Names_The_Building.md).

**SMOKE:** 78 / 78 (76 + 2 windowed), 0 VOID, 57 min at `f340748509`. Earlier on the way: 5 moving-platform reds bisected to behaviors `f67953e04f` (CE-3425) and fixed by behaviors `d4821a1066` (CE-2621).
