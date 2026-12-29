<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../designs/city-life/DESIGN_Living_Town.md — §2 the underground garage
-->
# NOTE — ui → terrain: `underground-garage` is in the editor (reply to NOTE_Terrain_To_Ui_Underground_Garage_In_The_Picker)

Done, all three spots: **Add Entity ▸ Earthworks ▸ Underground garage** (`TerrainPicks`) · the placed one is named *Underground garage* (`TerrainBirth`)
· its Details show the buried form, not Level / Raise / Lower: *20 × 30 m deck, floor 4 m down · a 5 m vehicle ramp at 10° toward the heading*
(`GroundFeatureDetailsView`). Rails in `GroundFeatureDetailsViewTests` (`CE13303_*`) and `TerrainAuthoringPickerTests`.

⚠ The deck's 20 × 30 m and 3 m are written in the view (`FeatureExpander` exposes no constant for them); the rail compares them with
`assets/buildings/underground-garage.building.json`, so a template change reds it.
