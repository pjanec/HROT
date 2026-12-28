#!/usr/bin/env python3
"""Mockup for docs/designs/devices/DESIGN_Simulated_Devices.md §3.10c — CE-6672: a PLACED device's own parameters on its Device tab (R-4138 / R-4143).
Built on scripts/mockup_kit.py (the ImGui house style of the Details forms).

    python3 scripts/gen-device-params-mockup.py      # -> docs/designs/devices/mockups/device-params.svg

SCOPE (R-4151):
  SPECIFIES  32 the Device form's new PARAMETERS section in Edit (the device behaviour's params fields, Apply, Revert, a refused Apply) ·
             33 the same section in a live run (read-only, the reason line).
  CONTEXT    dashed / grey, tagged "unchanged": the Device form's rows above it (Type, Where, Link, Stacking, Controls — panel 30 of devices-equip.svg).
  PROPOSAL   positions where the design is silent; every control is an existing kit helper (one ImGui call each, Details forms §6.2).
Panel numbers continue the device sheets (… 27–31 the equip sheet).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width

W, H = 1460, 680
s = Svg(W, H, "Simulated devices — a PLACED device's own PARAMETERS on its Device tab  (CE-6672, DESIGN_Simulated_Devices §3.10c)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · every control is one existing ImGui call (the Details forms' kit).")


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def para(x, y, t, c, sz=11, w=640, lead=13.5):
    words, cur = t.split(" "), ""
    for word in words:
        trial = (cur + " " + word).strip()
        if cur and text_width(trial, sz) > w: s.text(x, y, cur, c, sz); y += lead; cur = word
        else: cur = trial
    s.text(x, y, cur, c, sz)
    return y + lead


def head(x, y, title, scope):
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    return para(x, y + 18, scope, C.NOTE, 11, 650) + 4


def legend(x, y, specs, ctxs, notes=()):
    s.text(x, y, "SPECIFIES", C.GREEN, 10.5, weight="bold"); y = para(x + 66, y, specs, C.SUB, 11, 580)
    s.text(x, y + 2, "CONTEXT", "#8A8A96", 10.5, weight="bold"); y = para(x + 66, y + 2, ctxs, C.NOTE, 11, 580)
    for n in notes: y = para(x, y + 2, n, C.PEND if n.startswith("PROPOSAL") else C.NOTE, 10.5, 650)
    return y


def device_form(x, y, live):
    s.window(x, y, 650, 350, "Details — Binoculars (Rifleman 2, Kit 2)" + ("   ● LIVE" if live else ""))
    s.tabs(x + 6, y + 26, 638, [("Device", FA.BINOCULARS, C.TEAL), ("Components", FA.CODE, C.GREY)], 0)
    lw = 130
    s.form_row(x + 16, y + 58, "Type", lw, "field", 300, "Binoculars  (TKB 641)", dis=True)
    s.form_row(x + 16, y + 82, "Where", lw, "field", 300, "Rifleman 2 — Kit 2", dis=True)
    ctx(x + 12, y + 108, 626, 70, "unchanged — Link · Stacking · Controls (panel 30)")
    s.text(x + 24, y + 140, "Link  ·  Stacking  ·  Controls", "#8A8A96", 11.5)
    py = y + 194
    s.separator_text(x + 16, py, "Parameters", x + 630)
    s.glyph(FA.SLIDERS, x + 16 + 88, py + 3, C.ORANGE, 11.5)
    s.form_row(x + 16, py + 22, "Zoom", lw, "field", 120, "7", dis=live)
    s.text(x + 16 + lw + 128, py + 36, "×", C.SUB, 12)
    s.form_row(x + 16, py + 46, "Sensors", lw, "combo", 200, "Day + thermal", dis=live)
    return py, lw


# ── 32 · Edit ─────────────────────────────────────────────────────────────────────────────────────────────
x, y = 30, 70
y = head(x, y, "32 · DETAILS ▸ Device ▸ the new PARAMETERS section — in EDIT",
         "Scope: the params of the device's behaviour (its TKB type names it), drawn by the ONE params form (BehaviorParamsForm) and saved with the scenario as DeviceParams.")
py, lw = device_form(x, y, live=False)
s.button(x + 16 + lw, py + 84, 80, "Apply", glyph=FA.CHECK, gc=C.GREEN)
s.button(x + 16 + lw + 88, py + 84, 80, "Revert", glyph=FA.ROTATE_LEFT, gc=C.GREY)
s.text(x + 16 + lw + 182, py + 98, "Applied - the device restarts with zoom 7.", C.GREEN, 11.5)
s.note(x + 16, py + 124, ["'From type' / 0 = the device type's own value (the params DTO's default)."], C.NOTE, 11)
s.note(x + 16, py + 142, ["Refused example:  'zoom 6 is not one of the binoculars' magnifications: 5, 7, 10'  — red, nothing written."], C.RED, 11)
y = legend(x, y + 364, "a Parameters section under Controls: one row per field of the device behaviour's params DTO (a named set such as Sensors is a drop-down) (the same rows, units and checks as a unit's task params) · Apply writes the whole params object (one edit, undoable); Revert re-reads what is saved · a refused Apply names the problem in red and writes nothing · a behaviour with no params shows '(this device has no parameters)'",
           "Type, Where, Link, Stacking, Controls (unchanged — panel 30)",
           ["⭐ Saved as the device's DeviceParams (DeviceParamsTranslator), the top layer above the type; checked by the same validator the device tick runs (BehaviorParamsValidation).",
            "PROPOSAL: the section's orange sliders glyph; the status line beside the buttons."])

# ── 33 · Live ─────────────────────────────────────────────────────────────────────────────────────────────
x, y = 750, 70
y = head(x, y, "33 · the same section in a LIVE run — READ-ONLY",
         "Scope: the user's call (CE-6672): a live edit does not restart the device's behaviour, so the rows show what it runs with and cannot be changed.")
py, lw = device_form(x, y, live=True)
s.text(x + 16 + lw, py + 98, "Read-only while running — the device started with these. Change them in Edit.", C.NOTE, 11.5)
y = legend(x, y + 364, "the same rows drawn disabled · no Apply / Revert · one grey line saying why and where to change them",
           "Type, Where, Link, Stacking, Controls (unchanged — panel 30)",
           ["⭐ No behaviour restart (decided 2026-12-27); a trainee's replica params (check-in layers) are not this section — they belong to the training station.",
            "PROPOSAL: the reason line's wording."])

os.makedirs("docs/designs/devices/mockups", exist_ok=True)
s.save("docs/designs/devices/mockups/device-params.svg")
print("wrote docs/designs/devices/mockups/device-params.svg")
