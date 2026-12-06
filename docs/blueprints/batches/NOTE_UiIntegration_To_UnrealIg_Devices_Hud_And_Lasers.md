# Note: devices, their interactive HUD and laser beams — what is coming on DPS, to plan your side (CE-11079)

| | |
|---|---|
| **From** | the HROT-integration session, 2026-11-30 |
| **For** | `unreal-ig` |
| **User, verbatim** | *"We can now switch the view from the processed entity into selected device … those head-up displays are implemented via the Gizmo technology … they are interactive … suggest a way how to implement it via the gateway to the Unreal"* · *"laser beam and laser spot, both emitted by the laser target designator, visible only in night vision mode which would be great to simulate in unreal as well"* |
| **Design (draft, for the user's approval)** | gateway [DD-037](https://github.com/pjanec/SimNetGateway/blob/ccr-458b1360-afzl8f/docs/design/DD-037-Dps-Devices-Hud-And-Lasers.md) (T-088) · HROT's own: [DESIGN_Simulated_Devices.md](../../designs/devices/DESIGN_Simulated_Devices.md) §3.6 (the HUD), §3.8a (the laser), §3.13e (the clickable panel) |
| **State** | ⏳ not built — the contract may still move with the user's answers. Plan, do not code against it yet |

## What HROT does

A soldier operates DEVICES — binoculars, a laser rangefinder, a laser target designator, a remote weapon station. His view shows the naked eye (default)
or one of them (HROT: B / Shift+B). Through a device the camera is at his eyes with the device's field of view; the device draws a HUD; its buttons are
CLICKED (and have hotkeys; the wheel steps values; right-drag turns the look). A designator's beam and spot are seen only by a sensor that sees its band
(a 1 064 nm designator: not the eye, faintly in night vision).

## What you will get and send (DD-037)

| | you get / send | you do |
|---|---|---|
| ⭐ the device list | `DeviceList` on your seat: each device's id, kind, label, icon key, magnification | a view selector (HROT's strip: eye · each device); send **`ControlFrame.ViewedDevice`** (0 = the eye) |
| ⭐ the view | `DeviceView` on your seat: the device's pose, FOV, sensor mode (Day · NightVision · Thermal) | put the camera there; apply the sensor mode; no crosshair of your own |
| ⭐ the HUD | `DeviceHud` on your seat: ONLY your bound device's HUD, primitives on a **1280 × 720 canvas** you fit uniformly and centred into your view (lines, text with a halo style, boxes), plus **`HudButtons`**: each button's canvas rectangle, its element (kind, index), its state (Normal · Lit · Disabled), its hotkey | draw it as an overlay (the same drawer as your gizmo cards, in canvas space); ⭐ hit-test the buttons YOURSELF (topmost wins), draw the hover locally |
| ⭐ input back | **`ControlFrame.DevicePresses`**: per click / hotkey / wheel notch a press COUNTER for (device, kind, element); **`DeviceLook`** while the right button drags | HROT decides what a press does — a Disabled button is still sent (the device refuses it) |
| ⭐ the laser | `Laser` per emitter: origin, direction, up to 4 spot points, and HROT's intensities per sensor — beam (eye / night / thermal), each spot (eye / night / thermal), the fade length | draw the beam and spot glows with the intensity of YOUR view's sensor — a designator shows nothing to the eye and a faint beam + spot in night vision. ⛔ do not keep your own band table |

All of it also works while HROT is paused (a device answers in pause). Built for the editor configuration you run (one HROT process) first.

## Asked of you now

- Look at DD-037 §3 and say what your renderer needs that it lacks (e.g. the text's font size, the canvas line widths, the icon keys' meaning).
- How you would draw the beam (an additive line, a volumetric?) — HROT draws an additive thin line in 6 pieces fading with distance, and a glow at each spot.
