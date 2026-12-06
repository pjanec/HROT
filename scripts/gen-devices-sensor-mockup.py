#!/usr/bin/env python3
"""Mockup for docs/designs/devices/DESIGN_Simulated_Devices.md D-71 (user 2026-11-30: "add the option (switching button) of the night vision to the laser target
designator" · "add the option of night vision and thermal view to the remote weapon station and to fire control unit head up displays" · the binoculars and
the thermal binoculars merged into one) — THE SENSOR SWITCH on the device HUDs, panels 33-36. Built on scripts/mockup_hud.py (R-4138 / R-4143).

    python3 scripts/gen-devices-sensor-mockup.py      # -> docs/designs/devices/mockups/devices-hud-sensor.svg

SCOPE (R-4151, what this picture specifies and what it does not):
  SPECIFIES  ① the SENSOR chip: a HudPanel button (D-122) with its hotkey badge O (D-124), APPENDED at the END (right) of each device HUD's own chip row — lit (blue)
             while the optic is not in DAY, pressable otherwise; the binoculars, which have no chip row, get it alone at the bottom right. ② the MODE WORD in the
             station's shared VIEW label, after the device's name: NV (green) or THERMAL (warm white); nothing in DAY. ③ the view itself follows the device's mode
             (D-71's view half): night vision or thermal while the view looks through the device.
  CONTEXT    each HUD's existing chips and readouts are drawn as they are and are UNCHANGED (their own sheets: 1-6, 16-19, 20-23, 7-11); the scene is
             illustrative (the real picture is SensorView's post-process).
  PROPOSAL   the mode word's place (inside the shared VIEW label) and its colours are mine; the design says the device decides the view's mode.
Panel numbers continue the device sheets (... 27-32).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width
import mockup_hud as HUD
from mockup_hud import PW, PH, WHITE, ht, scene, reticle, optic, brackets, compass_ctx, unit_lines, status, para, head, legend

W, H = 1460, 1200
s = Svg(W, H, "Simulated devices — the SENSOR switch: day · night vision · thermal on the device HUDs  (D-71, DESIGN_Simulated_Devices §3.10b)",
        "Full colour = SPECIFIED by this mockup · the other chips and readouts = CONTEXT, unchanged (their own sheets) · the scene is illustrative.")
HUD.bind(s)
HUD.defs()
HUD.layout([30, 750], [130, 680])

NV, THERMAL = "#9CFF6A", "#FFE8C8"
KEYS = dict(HUD.KEYS, LASE="L", CODE="C", SENSOR="O")
# the two sensor looks of the illustrative scene (the real picture is SensorView's post-process: P43 green, white-hot)
s.raw("<defs><filter id='nv'><feColorMatrix type='matrix' values='0.25 0.55 0.1 0 0  0.45 0.85 0.2 0 0.05  0.1 0.25 0.05 0 0  0 0 0 1 0'/></filter>"
      "<filter id='th'><feColorMatrix type='matrix' values='0.33 0.33 0.33 0 0  0.33 0.33 0.33 0 0  0.33 0.33 0.33 0 0  0 0 0 1 0'/></filter></defs>")

s.rect(30, 56, 12, 12, "#3369AD", rx=2); s.text(48, 66, "specified: the SENSOR chip (lit = the optic is not in DAY) and the mode word in the VIEW label", C.SUB, 11)
s.rect(640, 56, 12, 12, "none", stroke="#8A8A96", dash="4 3"); s.text(658, 66, "context — the HUD's own chips and readouts, unchanged", C.SUB, 11)
s.text(30, 88, "One button, one meaning on every device: SENSOR (key O) steps the optic's modes in the type's order — binoculars DAY ⇄ THERMAL · designator DAY ⇄ NV · RWS console and the missile sights DAY → NV → THERMAL.", C.NOTE, 11)
s.text(30, 104, "The view follows the device (D-71): while you look through it, the device's mode is the view's mode; looking away returns the map's own setting (F4).", C.NOTE, 11)


def tinted(x, y, k, mode, target="truck"):
    if mode == "DAY": scene(x, y, k, target=target); return
    s.raw(f"<g filter='url(#{'nv' if mode == 'NV' else 'th'})'>"); scene(x, y, k, target=target); s.raw("</g>")
    if mode == "THERMAL":                                                                          # white-hot: the target's warm engine end
        s.raw(f"<ellipse cx='{x + PW / 2 + 6}' cy='{y + PH / 2 + 2}' rx='11' ry='6' fill='#FFFFFF' opacity='0.85'/>")


def view_label(x, y, name, mode):
    """The station's shared VIEW label (S1d-3, DrawViewSource) — ② the mode word after the name: NV green, THERMAL warm white; none in DAY."""
    word = {"NV": ("NV", NV), "THERMAL": ("THERMAL", THERMAL)}.get(mode)
    extra = text_width("  " + word[0], 11) + 6 if word else 0
    lw = text_width("VIEW  " + name, 11) + 34 + extra
    lx = x + PW - 14 - lw
    s.rect(lx, y + 94, lw, 20, "#000", rx=3, op=0.7); s.glyph(FA.GAMEPAD, lx + 6, y + 97, C.VIOLET, 13)
    s.text(lx + 24, y + 108.5, "VIEW", "#A0A0AA", 10.5); s.text(lx + 56, y + 108.5, name, WHITE, 11, weight="bold")
    if word:
        wx = lx + 56 + text_width(name, 11) + 8
        s.text(wx, y + 108.5, "·", "#A0A0AA", 11); s.text(wx + 8, y + 108.5, word[0], word[1], 11, weight="bold")


def chips(x, y, names, mode, sensor_only=False):
    """The HUD's chip row, right-aligned, ① SENSOR appended LAST: lit while the mode is not DAY. The other chips are context (dashed rim)."""
    row = [] if sensor_only else list(names)
    row.append("SENSOR")
    xx = x + PW - 14
    for nm in reversed(row):
        w = text_width(nm, 11) + 27; xx -= w
        if nm == "SENSOR":
            if mode != "DAY": s.rect(xx, y + PH - 50, w, 24, "#3369AD", rx=3, op=0.95)
            else: s.rect(xx, y + PH - 50, w, 24, "#000", rx=3, op=0.6, stroke="#8A8A96", sw=1)
            tc = WHITE if mode != "DAY" else "#E0E0E8"
        else:
            s.rect(xx, y + PH - 50, w, 24, "#000", rx=3, op=0.45, stroke="#8A8A96", dash="3 2", sw=0.8); tc = "#8A8A96"
        s.text(xx + 7, y + PH - 33, nm, tc, 11, weight="bold" if nm == "SENSOR" and mode != "DAY" else "normal")
        s.rect(xx + w - 16, y + PH - 44, 11, 13, "none", stroke="#C8C8D0" if nm == "SENSOR" else "#6A6A74", rx=2, sw=0.9)
        s.text(xx + w - 10.5, y + PH - 34, KEYS[nm], "#C8C8D0" if nm == "SENSOR" else "#6A6A74", 9, "middle", "bold")
        xx -= 3


def eyepieces(x, y):
    """The binoculars' two eyepiece circles over a dark frame (their own sheet, panel 1 — context)."""
    HUD._n[0] += 1; mid = f"eye{HUD._n[0]}"
    s.raw(f"<mask id='{mid}'><rect x='{x}' y='{y}' width='{PW}' height='{PH}' fill='white'/>"
          f"<circle cx='{x + PW / 2 - 64}' cy='{y + PH / 2}' r='118' fill='black'/><circle cx='{x + PW / 2 + 64}' cy='{y + PH / 2}' r='118' fill='black'/></mask>")
    s.raw(f"<rect x='{x}' y='{y}' width='{PW}' height='{PH}' fill='#000' opacity='0.92' mask='url(#{mid})'/>")


# ── 33 · the binoculars, THERMAL ───────────────────────────────────────────────────────────────────────
x, y = head(0, "33 · BINOCULARS, THERMAL — one binoculars with a thermal channel (the thermal binoculars merged in)",
            "Scope: ① the lone SENSOR chip bottom-right (lit), ② THERMAL in the VIEW label, ③ the view in thermal (white-hot). The eyepieces and the zoom are context.")
tinted(x, y, 2.2, "THERMAL"); eyepieces(x, y); view_label(x, y, "BINOCULARS", "THERMAL"); chips(x, y, (), "THERMAL", sensor_only=True)
ht(x + PW / 2, y + PH - 22, "7×", "#8A8A96", 12, "middle")
legend(x, y, "the SENSOR chip alone at the bottom right — the binoculars have no other chip (their zoom is the wheel) — lit: the optic is in THERMAL · the VIEW label's mode word THERMAL · the view white-hot (the warm engine end white)",
       "the eyepieces · the zoom step · the scene",
       ["SENSOR steps DAY ⇄ THERMAL (`Sensors = Day, Thermal` on type 641; the thermal binoculars, 651, are gone — one device). A press while paused still steps it: the mode is the device's own state."])

# ── 34 · the designator, NV ────────────────────────────────────────────────────────────────────────────
x, y = head(1, "34 · LASER DESIGNATOR, NIGHT VISION — SENSOR after POWER · LASE · CODE · RANGE",
            "Scope: ① SENSOR appended at the end of the chip row (lit), ② NV in the VIEW label, ③ the view in night vision. The other chips and the readouts are context.")
tinted(x, y, 2.6, "NV"); brackets(x, y); reticle(x, y); compass_ctx(x, y)
view_label(x, y, "LASER DESIGNATOR", "NV"); chips(x, y, ("POWER", "LASE", "CODE", "RANGE"), "NV")
legend(x, y, "SENSOR the fifth chip, after RANGE, lit: the optic is in NV · the VIEW label's mode word NV (green) · the view in night vision (the tube's green)",
       "POWER · LASE · CODE · RANGE and every readout of panels 16–19 · the scene",
       ["SENSOR steps DAY ⇄ NV (`Sensors = Day, NightVision` on 643). Its own 1 064 nm spot shows faintly under NV (D-159) — the laser rule is unchanged."])

# ── 35 · the RWS console, THERMAL ──────────────────────────────────────────────────────────────────────
x, y = head(2, "35 · RWS CONSOLE, THERMAL — SENSOR after the six command chips",
            "Scope: ① SENSOR appended at the end of the command row (lit), ② THERMAL in the VIEW label, ③ the view in thermal. The status, the switches and the aim row are context.")
tinted(x, y, 2.4, "THERMAL"); brackets(x, y); reticle(x, y); compass_ctx(x, y); unit_lines(x, y)
status(x, y, "RWS CONSOLE", "ARMED")
view_label(x, y, "RWS CONSOLE", "THERMAL"); chips(x, y, ("POWER", "SELECT", "ARM", "FIRE", "ZOOM", "VIEW"), "THERMAL")
legend(x, y, "SENSOR the seventh chip of the command row, lit: the camera is in THERMAL · the VIEW label's mode word THERMAL · the view white-hot",
       "the status, the switches, the aim row (TRACK · RANGE) and every readout of panels 20–23 · the scene",
       ["SENSOR steps DAY → NV → THERMAL → DAY (`Sensors = Day, NightVision, Thermal` on 645, and on the lock-on missile units 647 / 648 that share this HUD). The 9K11 box (646) has none — a 1960s manual-guidance box has no night channel."])

# ── 36 · the ATGM sight, DAY ───────────────────────────────────────────────────────────────────────────
x, y = head(3, "36 · ATGM SIGHT, DAY — SENSOR pressable, no mode word",
            "Scope: ① SENSOR appended after VIEW, NOT lit (DAY), ② no mode word in the VIEW label, ③ the day view. The status and the other chips are context.")
tinted(x, y, 3.0, "DAY", target="tank"); optic(x, y); reticle(x, y); compass_ctx(x, y); unit_lines(x, y)
status(x, y, "ATGM SIGHT", "STANDBY")
view_label(x, y, "ATGM SIGHT", "DAY"); chips(x, y, ("POWER", "ARM", "FIRE", "VIEW"), "DAY")
legend(x, y, "SENSOR the fifth chip, after VIEW, pressable and not lit: the optic is in DAY · the VIEW label with NO mode word · the day view",
       "POWER · ARM · FIRE · VIEW and every readout of panels 7–11 · the scene",
       ["SENSOR steps DAY → NV → THERMAL (`Sensors = Day, NightVision, Thermal` on 644). DAY is every device's first mode: a device nobody switches records nothing new."])

os.makedirs("docs/designs/devices/mockups", exist_ok=True)
s.save("docs/designs/devices/mockups/devices-hud-sensor.svg")
print("wrote docs/designs/devices/mockups/devices-hud-sensor.svg")
