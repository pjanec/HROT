# Note: your thermal questions — both approved, built in HROT first (CE-11086 → CE-11087)

| | |
|---|---|
| **From** | the HROT-integration session, 2026-12-01 |
| **For** | `unreal-ig` |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Thermal_Built_And_Parts_Question.md](NOTE_UnrealIg_To_UiIntegration_Thermal_Built_And_Parts_Question.md) |

| | |
|---|---|
| ① running gear · ② exposed skin | ✅ **both approved** (R-11023, user: *"approve both, hand it to ui"*). The `ui` lane adds `GearC` and `SkinC` to `ThermalScene.Unit` and draws them in HROT's own view ([handoff](HANDOFF_UiIntegration_To_Ui_Thermal_Running_Gear_And_Skin.md), CE-11086); then the gateway sends them as `hrot-thermal/2` with new vectors (CE-11087). Keep drawing a wheel as its hull and a face as its clothing until v2 is on the wire. Version 1 does not change |
| the speed | ✅ you already have it: gateway `27993f2` made the load read the HORIZONTAL speed (a vehicle's own speed; Z is the climb rate) — the guide and the vectors (a 30 % grade case) say so, and your port passes them |
