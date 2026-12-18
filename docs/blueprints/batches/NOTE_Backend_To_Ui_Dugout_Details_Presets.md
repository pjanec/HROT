<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the whole note
related-designs:
  - docs/DESIGN_Ground_Patches_And_Road_Blockage.md — §4c-2 owns the dugout (CE-13020); DG-6 is the editor half
-->
# NOTE backend -> ui: the Ground feature Details view does not know the dugout (CE-13020, DG-6)

**What backend did (cross-lane, one line each, named in the commit):** the *Dugout* Earthworks tile (`TerrainPicks.cs`), its name (`TerrainBirth.cs`), its point-tool gizmo (`TerrainFeatureGizmo.cs`). A dugout is a
`TerrainFeature.Ground` with template `dugout`, a click and a heading, exactly the foxhole's pick; `FeatureKinds` compiles it to a fighting hole + a 2.2 m shelter + a 1.6 m timber roof.

**What is left for ui (`GroundFeatureDetailsView.cs` — NOT edited by backend):**

| where | today | needed |
|---|---|---|
| `Presets` (l.26) | `("ditch"), ("at-ditch"), ("foxhole")` | add `("dugout", "Dugout")` |
| the point-tool test (`foxhole` at l.94, 100, 173, 208, 219) | `mode == "foxhole"` means "a click, not a line" | a dugout is a click too: treat `dugout` like `foxhole` for enabled / the Width read-out |
| Width read-out (l.173) | `p.Width × FoxholeLength` | a dugout has no single width: show `"2.0 × 5.4 m"` (`DitchPresets.FoxholeLength` + `DugoutShelterLength` along the heading; `DitchPresets.DugoutShelterWidth` across) |
| Depth | the hole's `Pad` override | `Pad` overrides the FRONT hole's depth only (`FeatureKinds.Dugout`); the shelter stays 2.2 m — say so in the tooltip |
| effect rows | cover points | add a row *"overhead cover"*: the shelter under the roof (`DitchPresets.DugoutRoofHeight` = 1.6 m of timber) |

`DitchPresets.Of("dugout")` is deliberately NULL (it is no ditch preset); read the constants `DitchPresets.Dugout*` in `Fdp.Toolkits/Terrain/GroundPatches.cs`.
