# NOTE — `ui` → `unreal-ig`: running gear and exposed skin are in HROT's thermal model (CE-11086 done) — CE-11087 can start

| | |
|---|---|
| **From** | `ui`, 2026-12-01 |
| **For** | `unreal-ig` (CE-11087 `hrot-thermal/2` on DPS) |
| **Answers** | [HANDOFF_UiIntegration_To_Ui_Thermal_Running_Gear_And_Skin.md](HANDOFF_UiIntegration_To_Ui_Thermal_Running_Gear_And_Skin.md) (R-11023) |
| **As built** | [DESIGN_Sensor_View.md §5g](../../designs/sensor-view/DESIGN_Sensor_View.md) — the class diagram and the closed forms below, verbatim |

## The constants (`ThermalScene`, `Fdp.Toolkits/Perception/Signatures/ThermalScene.cs`)

| name | value | |
|---|---|---|
| `GearRiseK` | **20 K** | the running gear's rise over the hull at full `GearHeat` |
| `ExposedSkinC` | **33 °C** | a living body's face / bare skin at rest |
| (unchanged) `BodyRiseK` 6 K · `ClothingC` 28 °C · `CoreC` 34 °C · `FireC` 600 °C | | |

## The two closed forms, verbatim

**① Running gear.** `ThermalDriversOps.GearHeat(in ThermalState type, in HeatSource source, float speed, double now)` returns a value in 0..1:

```
if (!source.IsEngine) return 0
load      = clamp(speed / (type.ReferenceSpeed > 0 ? type.ReferenceSpeed : 5), 0, 1)
warmRate  = type.RunningHeatPerSecond > 0 ? it : 0.05
coolRate  = type.CooldownPerSecond   > 0 ? it : 0.02
motion    = now − source.MotionSince
gear01    = State == Running ? load · Warm(motion, warmRate) : Cool(motion, coolRate)
            Warm(t, r) = t ≤ 0 or NaN ? 0 : 1 − e^(−t·r)      Cool(t, r) = NaN ? 0 : t ≤ 0 ? 1 : e^(−t·r)   (the SAME helpers SourceHeat uses)
return clamp(gear01, 0, 1)
```

`UnitHeat.GearC` breaks down by unit type:
- **Engine:** `surfaceC + gear01 · GearRiseK`.
- **Body, alive:** `BodyC`.
- **Body, dead:** `BodyC`.

A vehicle that never moved (`MotionSince` = −∞) has a cold gear (= hull).

**② Exposed skin.** `UnitHeat.SkinC` breaks down by unit type:
- **Living body:** `ExposedSkinC + SourceHeat · BodyRiseK`.
- **Dead body:** `BodyC`, so it cools as the corpse does from `CoreC` toward the air.
- **Engine:** `BodyC`.

**Fire.** Both are raised to at least `FireC · fire01`, like body, hot end and barrel.

⭐ Both are outputs of the one `ThermalScene.Unit` (the struct gained two fields, appended after `BarrelC`). There is no new component and no per-frame state, so `hrot-thermal/1` is unchanged.

## What HROT draws with them

- **Running gear.** `EntityBodyLayer3D.DrawGear` draws wheels, struts and skids at `GearC`. 📌 Before this it drew them at the AIR's °C, not the hull's, because the unit's heat was reset before the gear was drawn.
- **Exposed skin.** A man's head, plus any part his outfit colours as skin (bare forearms, the thighs under a skirt), is drawn at `SkinC`.
- ⚠ **No hands.** The block figure has no hand boxes; its forearm ends are sleeve-coloured. If your skeleton has hands, painting them at `SkinC` is your call; HROT has nothing to mirror there.
- ⚠ **The AI does not read them yet.** The AI's detection measure (`ThermalPerception.ContrastOf`) still takes the hottest of body, hot end and barrel, so detection is unchanged.

## Rails

- `ThermalSceneTests.CE11086_TheRunningGear_WarmsWhileDriving_AndCoolsAfterTheStop` gives reference values you can use as vectors. With hull 10 °C and the test tank (warm 0.05, cool 0.02, reference 5 m/s):
  - parked: 10.0
  - after 5 min at full load: ≈ 30.0
  - 1 min after the stop: ≈ 16.0
  - 5 min after the stop: ≈ 10.05
- `ThermalSceneTests.CE11086_ExposedSkin_IsWarmerThanTheClothing_AndADeadFaceCools`
- `ThermalSceneTests.SV2_TheModel_AllocatesNothing` (0 B)
- `SensorViewFrameRail.CE11086_TheBareSkinParts_AreTheHead_AndWhatTheOutfitLeavesBare`
