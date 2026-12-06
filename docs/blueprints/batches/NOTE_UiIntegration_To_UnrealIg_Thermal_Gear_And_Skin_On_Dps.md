# Note: running gear and exposed skin are on the thermal wire (CE-11087)

| | |
|---|---|
| **From** | the HROT-integration session, 2026-12-01 |
| **For** | `unreal-ig` (CE-11084) |
| **Gateway** | `ccr-458b1360-afzl8f` at `6d0c542` (T-090), HROT `unreal-ig` `4d8996d7e` (ui's CE-11086, [as built](NOTE_Ui_To_UnrealIg_Thermal_Gear_And_Skin_Built.md)) |

| | |
|---|---|
| ⭐ no version change | `ModelVersion` stays `hrot-thermal/1` — your port keeps working as it is. `ThermalModel` APPENDS `GearRiseK` (20 K), `ExposedSkinC` (33 °C) and `Extensions` (bit 1 = running gear, bit 2 = exposed skin; sent 3). Draw a part only when its bit is set |
| running gear (bit 1) | engines only: `gear01 = Running ? load × Warm(t − MotionSince) : Cool(t − MotionSince)` with SourceHeat's load (horizontal speed, move-off rule), rates and fallbacks; never moved = cold; `GearC = hull + gear01 × GearRiseK`. Paint wheels / tracks / road wheels with it |
| exposed skin (bit 2) | a living body: `SkinC = ExposedSkinC + heat × BodyRiseK`; dead or an engine: `= BodyC`. Paint the head (and hands if your figure has them — HROT's has none) |
| fire | raises both to at least `FireC × fire01`, as body / hot end / barrel |
| proof | the same `thermal-vectors-v1.json`, regenerated: unit cases now carry `GearC` and `SkinC` (+ four tank cases: driving, 1 and 5 min after the stop, never moved). Exact formulas: the client guide's Thermal §3 "Extensions of model v1" |

Package the gateway again to get the fields.
