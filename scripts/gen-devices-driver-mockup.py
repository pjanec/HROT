#!/usr/bin/env python3
"""Mockup for docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §21 (CE-4748) — the HUD of the DRIVER CONTROLS device (TKB 650) in a view
bound to it: what a keyboard / virtual-panel trainee sees while driving the cabin vehicle. R-4138 / R-4143. Built on scripts/mockup_kit.py, in the house
style of the device sheets (devices-hud-designator.svg).

    python3 scripts/gen-devices-driver-mockup.py      # -> docs/designs/devices/mockups/devices-hud-driver.svg

SCOPE (R-4151):
  SPECIFIES  what DriverControlsHudGizmo draws: the status block (ENGINE, LIGHTS), SPEED, the THROTTLE and BRAKE bars, the GEAR strip, the STEER marker and the
             chips ENGINE · LIGHTS · HORN through HudPanel (lit = on / held).
  CONTEXT    grey dashed, tagged "unchanged": the scene (the view through the windscreen) — illustrative.
  PROPOSAL   the whole layout: §21 named the HUD and left its content to this sheet.
Panel numbers continue the device sheets (… 20–21).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C

W, H = 1400, 960
PW, PH = 640, 360
GOLD, WHITE, GREEN, RED, GREY, LABEL, TITLE = "#FFD700", "#FFFFFF", "#5BD06A", "#FF3B30", "#8A8A96", "#A0A0AA", "#C8C8D0"
LIT, CHIP = "#2C5D8F", "#1F1F27"
GEARS = ["D", "R", "N", "1", "2", "3"]
s = Svg(W, H, "Training stations — the DRIVER CONTROLS HUD  (CE-4748, DESIGN_Training_Stations_And_Equipment §21)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · the scene is illustrative · the chips are CLICKABLE (D-122) and carry their hotkey (D-124).")


def esc(t): return str(t).replace("&", "&amp;").replace("<", "&lt;")


def ht(x, y, t, c=WHITE, sz=12, anchor="start", weight="normal", op=1):
    s.raw(f"<text x='{x}' y='{y}' fill='{c}' font-size='{sz}' font-family='Roboto, Segoe UI, Arial, sans-serif' text-anchor='{anchor}' font-weight='{weight}' "
          f"stroke='#000' stroke-width='2.2' stroke-opacity='0.6' paint-order='stroke' opacity='{op}' xml:space='preserve'>{esc(t)}</text>")


def scene(x, y):
    s.raw(f"<rect x='{x}' y='{y}' width='{PW}' height='{PH * 0.5}' fill='#8FA9BE'/>")
    s.raw(f"<rect x='{x}' y='{y + PH * 0.5}' width='{PW}' height='{PH * 0.5}' fill='#6B7F55'/>")
    s.raw(f"<polygon points='{x + PW / 2 - 18},{y + PH * 0.5} {x + PW / 2 + 18},{y + PH * 0.5} {x + PW / 2 + 190},{y + PH} {x + PW / 2 - 190},{y + PH}' fill='#77746C'/>")
    s.rect(x, y, PW, PH, "none", stroke=C.BORDER)
    s.text(x + PW - 8, y + PH - 6, "the view (illustrative — context)", C.NOTE, 9.5, anchor="end")


def bar(x, y, w, share, fill, label, dim=False):
    ht(x, y - 6, label, LABEL, 11)
    s.rect(x, y, w, 8, "#000000", stroke="#8A8A96", sw=1, op=0.6)
    if share > 0: s.rect(x + 1, y + 1, (w - 2) * share, 6, GREY if dim else fill)


def gear_strip(x, y, current, dim=False):
    ht(x, y - 6, "GEAR", LABEL, 11)
    for i, g in enumerate(GEARS):
        bx = x + i * 28
        on = i == current and not dim
        s.rect(bx, y, 24, 22, GOLD if on else "#000000", stroke=GOLD if on else "#8A8A96", rx=3, op=1 if on else 0.6)
        ht(bx + 12, y + 16, g, "#000000" if on else (GREY if dim else WHITE), 12, "middle", "bold")


def steer(x, y, value):
    cx = x + PW / 2
    s.line(cx - 80, y, cx + 80, y, WHITE, 1.4)
    s.line(cx, y - 5, cx, y + 5, WHITE, 1.4)
    mx = cx - value * 80   # + left
    s.rect(mx - 4, y + 4, 8, 7, GOLD, stroke="#000000")   # as built: a small square (the view canvas has no triangle primitive)


def chips(x, y, lit):
    names, keys = ["ENGINE", "LIGHTS", "HORN"], ["I", "L", "H"]
    widths = [len(n) * 7.6 + 34 for n in names]
    xx = x + PW - 34
    for i in range(2, -1, -1):
        xx -= widths[i]
        on = names[i] in lit
        s.rect(xx, y + PH - 64, widths[i], 22, LIT if on else CHIP, stroke=None if on else "#8A8A96", rx=4)
        ht(xx + 7, y + PH - 64 + 15, names[i], WHITE, 10.5)
        s.rect(xx + widths[i] - 20, y + PH - 64 + 4, 14, 14, "none", stroke="#C8C8D0", rx=2)
        ht(xx + widths[i] - 13, y + PH - 64 + 15, keys[i], "#C8C8D0", 9.5, "middle")
        xx -= 6


def hud(x, y, *, engine, lights, speed, throttle, brake, gear, steer_v, lit):
    ht(x + 40, y + 50, "DRIVER CONTROLS", TITLE, 12, weight="bold")
    ht(x + 40, y + 70, "ENGINE", LABEL, 11); ht(x + 100, y + 70, "ON" if engine else "OFF", GREEN if engine else GREY, 13, weight="bold")
    ht(x + 40, y + 89, "LIGHTS", LABEL, 11); ht(x + 100, y + 89, "ON" if lights else "OFF", GOLD if lights else GREY, 13, weight="bold")
    ht(x + PW - 40, y + 50, "SPEED", LABEL, 11, "end")
    ht(x + PW - 40, y + 78, speed, GOLD, 24, "end", "bold")
    bar(x + 40, y + 238, 150, throttle, GREEN, "THROTTLE", dim=not engine)
    bar(x + 40, y + 262, 150, brake, RED, "BRAKE")
    gear_strip(x + 40, y + 296, gear, dim=not engine)
    steer(x, y + 336, steer_v)
    chips(x, y, lit)


def panel(x, y, title, **k):
    s.text(x, y - 14, title, C.TXT, 13, weight="bold")
    scene(x, y)
    hud(x, y, **k)


panel(30, 110, "22 · driving in D, engine on, lights on — throttle 60 %, steering a little left",
      engine=True, lights=True, speed="42 km/h", throttle=0.6, brake=0.0, gear=0, steer_v=0.25, lit={"ENGINE", "LIGHTS"})
panel(730, 110, "23 · engine off — the throttle and the gear strip greyed, 0 km/h",
      engine=False, lights=False, speed="0 km/h", throttle=0.0, brake=0.0, gear=0, steer_v=0.0, lit=set())
panel(30, 560, "24 · reversing: gear R, braking 80 %, the horn held",
      engine=True, lights=False, speed="6 km/h", throttle=0.0, brake=0.8, gear=1, steer_v=-0.4, lit={"ENGINE", "HORN"})

s.note(730, 580, [
    "SPECIFIED (mockup px, a 640 × 360 frame):",
    "  status: 'DRIVER CONTROLS' (40, 50) bold 12 #C8C8D0;",
    "    ENGINE (40, 70) ON green / OFF grey at x 100;",
    "    LIGHTS (40, 89) ON gold / OFF grey at x 100",
    "  SPEED: label and '<n> km/h' bold 24 gold, right-aligned",
    "    at x 600, y 50 / 78 — the host vehicle's ground speed",
    "  THROTTLE bar (40, 238) 150 × 8, green share = Throttle (≥ 0)",
    "  BRAKE bar (40, 262), red share = Brake",
    "  GEAR: six boxes 24 × 22 from (40, 296), 28 apart, D R N 1 2 3,",
    "    the current one gold with a black letter",
    "  STEER: a 160-px track centred at y 336, a gold 8 × 7 square",
    "    at −Steer × 80 (+ left ⇒ left of centre), below the track",
    "  chips ENGINE · LIGHTS · HORN through HudPanel, right-aligned",
    "    at x 606, y 296 (the designator's row): lit = on / held",
    "  engine off ⇒ the throttle bar and the gear strip grey",
    "",
    "PROPOSAL: the whole layout (§21 named this HUD; its content is",
    "  this sheet's). Reads DriveControl on the device and the host",
    "  vehicle's SimVelocity; writes nothing. One projector on the",
    "  BRAIN, keyed by the device type (DeviceHuds.IsVisible).",
])

os.makedirs("docs/designs/devices/mockups", exist_ok=True)
s.save("docs/designs/devices/mockups/devices-hud-driver.svg")
print("wrote docs/designs/devices/mockups/devices-hud-driver.svg")
