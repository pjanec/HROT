#!/usr/bin/env python3
"""Mockup for docs/designs/malfunctions/DESIGN_Malfunctions.md §5a (MF-2, CE-2506) — what a device's view shows under the four generic device malfunctions.
R-4138 / R-4143. Built on scripts/mockup_kit.py, in the house style of the device sheets (the NO SIGNAL banner, devices-hud-nosignal.svg).

    python3 scripts/gen-malfunctions-device-mockup.py      # -> docs/designs/malfunctions/mockups/malfunctions-device.svg

SCOPE (R-4151):
  SPECIFIES  D1 video loss: a black frame and the NO VIDEO banner (the NO SIGNAL box, its size and colours); D2 power loss and D3 display fault: NO HUD at all;
             D4 input fault: the HUD unchanged (presses do nothing).
  CONTEXT    grey dashed, tagged "unchanged": the device's own HUD (the laser rangefinder's) and the scene.
  PROPOSAL   the banner's wording NO VIDEO and the full black frame behind it.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C

W, H = 1400, 1010
PW, PH = 640, 360
AMBER, WHITE, GREY = "#F2C033", "#FFFFFF", "#A0A0AA"
s = Svg(W, H, "Malfunctions — what a device's view shows  (MF-2, CE-2506, DESIGN_Malfunctions §5a)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · the scene is illustrative · one rule for EVERY device type.")


def esc(t): return str(t).replace("&", "&amp;").replace("<", "&lt;")


def ht(x, y, t, c=WHITE, sz=12, anchor="start", weight="normal", op=1):
    s.raw(f"<text x='{x}' y='{y}' fill='{c}' font-size='{sz}' font-family='Roboto, Segoe UI, Arial, sans-serif' text-anchor='{anchor}' font-weight='{weight}' "
          f"stroke='#000' stroke-width='2.2' stroke-opacity='0.6' paint-order='stroke' opacity='{op}' xml:space='preserve'>{esc(t)}</text>")


def scene(x, y):
    s.raw(f"<rect x='{x}' y='{y}' width='{PW}' height='{PH * 0.55}' fill='#7F9BB0'/>")
    s.raw(f"<rect x='{x}' y='{y + PH * 0.55}' width='{PW}' height='{PH * 0.45}' fill='#5E7A4E'/>")
    s.rect(x, y, PW, PH, "none", stroke=C.BORDER)


def context_hud(x, y):
    """The rangefinder's own HUD — CONTEXT (unchanged)."""
    m = 26
    s.rect(x + m, y + m, PW - 2 * m, PH - 2 * m, "none", stroke="#8A8A96", dash="5 4")
    ht(x + 40, y + 50, "SINGLE", GREY, 12, weight="bold", op=0.8)
    ht(x + 40, y + 70, "452 m", GREY, 11, op=0.8)
    cx, cy = x + PW / 2, y + PH / 2
    for sx, sy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
        s.line(cx + sx * 10, cy + sy * 10, cx + sx * 46, cy + sy * 46, "#C8C8D0", 1.2, dash="4 3")
    for i, label in enumerate(("RANGE", "MODE", "MENU", "SELECT")):
        s.rect(x + 150 + i * 88, y + PH - 56, 78, 24, "none", stroke="#8A8A96", rx=4, dash="4 3")
        ht(x + 189 + i * 88, y + PH - 40, label, GREY, 10.5, "middle", op=0.8)
    s.text(x + PW - 8, y + PH - 8, "the device's own HUD — unchanged (context)", C.NOTE, 10, anchor="end")


def no_video(x, y):
    """SPECIFIED — a black frame (the HUD layer, full canvas) and the NO VIDEO banner: the NO SIGNAL box, top centre."""
    s.raw(f"<rect x='{x}' y='{y}' width='{PW}' height='{PH}' fill='#000000'/>")
    bx, by, bw, bh = x + PW / 2 - 120, y + 22, 240, 46
    s.rect(bx, by, bw, bh, "#000000", stroke=AMBER, sw=2, rx=4, op=0.7)
    s.rect(bx, by, bw, bh, "none", stroke=AMBER, sw=2, rx=4)
    ht(x + PW / 2, by + 29, "NO VIDEO", AMBER, 17, "middle", "bold")


panels = [
    (30, 110, "D1 · device.video-loss — a black frame and NO VIDEO; the device's own HUD hidden", lambda x, y: (scene(x, y), no_video(x, y))),
    (730, 110, "D2 · device.power-loss — dark: no HUD at all (only POWER still acts)", lambda x, y: scene(x, y)),
    (30, 560, "D3 · device.display-fault — no HUD at all (presses still act)", lambda x, y: scene(x, y)),
    (730, 560, "D4 · device.input-fault — the HUD unchanged; presses do nothing", lambda x, y: (scene(x, y), context_hud(x, y))),
]
for x, y, title, draw in panels:
    s.text(x, y - 14, title, C.TXT, 13, weight="bold")
    draw(x, y)

s.note(30, 560 + PH + 26, [
    "SPECIFIED D1: a black rect over the whole view (the HUD layer), then the NO SIGNAL box (240 × 46 mockup px, top centre, y 22, black 70 % + amber rim 2) with 'NO VIDEO' bold 17 amber.",
    "SPECIFIED D2 / D3: the device's HUD projector draws nothing (DeviceHuds.IsVisible is false) — the hud cue's count is 0. D4: the HUD as it is; DevicePressReader drops the presses.",
    "Precedence: power loss hides everything (no banner) · video loss beats a display fault. Judged by mf-power-cycle, mf-device-video-loss, mf-input-fault.",
])

os.makedirs("docs/designs/malfunctions/mockups", exist_ok=True)
s.save("docs/designs/malfunctions/mockups/malfunctions-device.svg")
print("wrote docs/designs/malfunctions/mockups/malfunctions-device.svg")
