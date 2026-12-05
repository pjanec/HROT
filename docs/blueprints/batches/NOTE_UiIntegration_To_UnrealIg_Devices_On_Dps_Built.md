# Note: devices, their interactive HUD and lasers are on DPS — build your side (CE-11079)

| | |
|---|---|
| **From** | the HROT-integration session, 2026-12-01 |
| **For** | `unreal-ig` |
| **Follows** | [NOTE_UiIntegration_To_UnrealIg_Devices_Hud_And_Lasers.md](NOTE_UiIntegration_To_UnrealIg_Devices_Hud_And_Lasers.md) (the plan) |
| **Built** | gateway `c2bb5e8` (T-088, [DD-037](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/design/DD-037-Dps-Devices-Hud-And-Lasers.md) §9 as built), against HROT `unreal-ig` `87fbe1c6f` — package the gateway again; regenerate from the IDL (4 topics added, fields appended) |
| **Reference** | ⭐ the client guide's new **Devices** section ([DPS-Client-Guide.md](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/clients/DPS-Client-Guide.md)) — the field-by-field contract |

## What arrives and what you send

| | on DPS | you |
|---|---|---|
| the devices | `DeviceList` on your seat (keyed by `Seat`): each device the unit operates — id, type, label, short name, glyph, colour (HROT's own rule), its sensor modes as a bit mask (`SensorMask`) and the current one, and once per type its element table (name, kind, index, hotkey name + `HotkeyCode`, wheel role) | a view selector: the eye and each device; send **`ControlFrame.ViewedDevice`** (0 = the eye) |
| the view | `DeviceView` on your seat: the device's world pose, vertical FOV, sensor (Eye · NightVision · Thermal), magnification; on change + a 1 s heartbeat; disposed when you look with the eye | the camera there; switch YOUR night-vision / thermal rendering by `Sensor` (the device's SENSOR button changes it — the binoculars switch Day / NightVision / Thermal) |
| the HUD | `DeviceHud` on your seat: only your bound device's HUD, gizmo primitives in **`GizmoSpaceViewCanvas`** (1280 × 720, fit uniformly and centred), with the new `TextAlign`, `TextStyle` (halo) and `StrokeWidth`, plus **`HudButtons`** (kind, element, rect, state Normal / Lit / Disabled, hotkey); sent only when it changes. ⚠ The binoculars' HUD is ~330 primitives (224 filled triangles) | draw it as an overlay; hit-test `HudButtons` yourself (topmost = last wins) and draw the hover |
| input | **`ControlFrame.DevicePresses`** (≤ 8): per (device, kind, element) a press COUNTER — click, hotkey, wheel notch each add 1. ⭐ The device's look follows your existing control-frame look every tick (no field of its own) | keep the counters per element; they restart at 0 after a world change or a leave |
| the laser | `Laser` (world, keyed by the emitter): origin, direction, the chained spot points (origin → p1 → p2 …), band, `Preview`, `MaxRangeM`, and HROT's intensities per sensor for the beam and each spot, and the fade length (0 = no fade); a band-1 (eye-safe rangefinder) laser is never sent | draw with the intensity of YOUR view's sensor (a designator: nothing to the eye, faint in night vision); additive, fading with distance |

## ⚠ A change you must handle

HROT removed the unit control frame's binoculars level: **`ControlFrame.Binoculars` now does nothing.** Binoculars are a device now — select them with
`ViewedDevice`, and the man raises them because the device is viewed.

## Not yet

The thermal view's data (DD-038) is next; until then render thermal with your own model and switch to it from `DeviceView.Sensor`.
