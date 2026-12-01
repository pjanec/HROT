# HANDOFF — `unreal-ig` → `ui`: two new parts in HROT's thermal model — running gear and exposed skin (CE-11086)

| | |
|---|---|
| **From** | the HROT-integration session (`unreal-ig`), 2026-12-01 |
| **For** | `ui` (the thermal view's owner — [DESIGN_Sensor_View.md](../../designs/sensor-view/DESIGN_Sensor_View.md) §5) |
| **Dispatched at** | `unreal-ig` @ `84de12a76` + the commit adding this file |
| **User, verbatim** | *"approve both, hand it to ui"* — on Unreal's question [NOTE_UnrealIg_To_UiIntegration_Thermal_Built_And_Parts_Question.md](NOTE_UnrealIg_To_UiIntegration_Thermal_Built_And_Parts_Question.md) §2 (R-11023) |
| **Why here** | Unreal runs HROT's model from data (gateway DD-038, R-161) and invents nothing; one rule per fact (R-157) ⇒ the physics goes into HROT's model FIRST, HROT's own sensor view draws it, then the gateway sends the new constants as `hrot-thermal/2` (CE-11087, `unreal-ig`) |
| **Scope** | frozen at the dispatch sha; a later document that invalidates an item ⇒ STOP that item and report it |

## The items

| | what | where (measured) | ⭐ lean (yours to tune) | accept |
|---|---|---|---|---|
| ① **running gear** | wheels / tracks / road wheels warm while driving and cool after the stop | `ThermalScene.Unit` (`Fdp.Toolkits/Perception/Signatures/ThermalScene.cs:245`) returns `BodyC`, `HotEndC`, `BarrelC` only; HROT draws a vehicle's gear separately (`EntityBodyLayer3D.DrawGear`, `:1918`) but at the hull's °C | `UnitHeat` gains `GearC` = hull + `gear01 × GearRiseK` (a named constant, ~20 K), `gear01` a closed form over the drivers already replicated — the motion part of `ThermalDriversOps.SourceHeat` (Moving: `load × Warm(motion)`; Standing / Idle / Off after a drive: `Cool(motion)` from the drive's level); no new component, no per-frame state; a body (person, animal) keeps `GearC = BodyC` | `DrawGear` draws at `GearC` in the thermal pass; a rail: a tank after 5 min driving has `GearC` > hull and cools toward it after the stop; 0 B |
| ② **exposed skin** | face and hands ~33 °C against clothing 28 °C | `ThermalScene.ClothingC 28`, `BodyRiseK 6`, `CoreC 34` (`:238`); a man is drawn at one °C | `UnitHeat` gains `SkinC` = a named `SkinC` constant (~33 °C) + `heat × BodyRiseK` for a living body; a dead one cools as the corpse does (from `CoreC` toward the air); an engine's `SkinC = BodyC` | HROT draws a figure's head / hands at `SkinC` in the thermal pass; a rail: a living man's `SkinC` > `BodyC`, a dead one's falls to the air; 0 B |

⭐ Both are named constants in `ThermalScene` and outputs of the ONE `ThermalScene.Unit` the AI and the view already share (D-7). Fold the
as-built into `DESIGN_Sensor_View.md` §5b / §5d. **Report** the constants, the two closed forms verbatim and the commit, so the gateway (CE-11087)
can add them to `ThermalModel`, the reference port and the vectors (`hrot-thermal/2`, version 1 unchanged).
