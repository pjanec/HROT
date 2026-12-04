#!/usr/bin/env python3
"""Mockup for docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c — the ON-SCREEN DISPLAY of the drone ground station (SD-S2, D-111;
R-4138 / R-4143). Built on scripts/mockup_kit.py, in the house style of scripts/gen-devices-hud-mockup.py (panels 1–6).

    python3 scripts/gen-devices-drone-mockup.py      # -> docs/designs/devices/mockups/devices-hud-drone.svg

SCOPE (R-4151, what this picture specifies and what it does not):
  SPECIFIES  what the ground station's HUD projector (DroneStationHudGizmo) draws in a view bound to the ground-station device, while the view
             rides the drone's camera (DeviceView, D-109): the mode chip, battery, link bars, altitude, speed, distance home, the heading tape,
             the gimbal pitch scale, the centre mark, the command line, the warnings (battery low, LINK LOST + failsafe) and the VIEW label.
  CONTEXT    drawn dashed / greyed and tagged "unchanged": the operator's own unit lines (Hud.Lines) and the toolbar's run controls (panel 15).
             The camera picture behind is illustrative only.
  PROPOSAL   every layout position is a proposal where the design is silent (the design names WHAT the OSD shows, not WHERE).
Panel numbers continue devices-hud.svg (1–6); 7–11 (the launcher sight unit) are a separate sheet.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width

# FontAwesome 6 solid code points this sheet adds (the app's IconsFontAwesome6 carries them)
BATTERY_FULL, BATTERY_QUARTER, SIGNAL, HOUSE, VIDEO, VIDEO_SLASH, PLAY = 0xf240, 0xf243, 0xf012, 0xf015, 0xf03d, 0xf4e2, 0xf04b
W, H = 1460, 1250
PW, PH = 640, 360                     # one view frame (16:9)
GOLD, WHITE, OK, WARN, BAD = "#FFD700", "#FFFFFF", C.GREEN, C.AMBER, C.RED
s = Svg(W, H, "Simulated devices — the drone ground station's on-screen display  (SD-S2, DESIGN_Simulated_Devices §3.13c, D-111)",
        "Full colour = SPECIFIED by this mockup · grey dashed + 'unchanged' = CONTEXT, not specified · the camera picture behind is illustrative.")


def esc(t): return str(t).replace("&", "&amp;").replace("<", "&lt;")


def hline(x1, y1, x2, y2, c=WHITE, sw=1.2):
    s.line(x1, y1, x2, y2, "#000", sw + 2.2); s.line(x1, y1, x2, y2, c, sw)


import mockup_hud as hud
from mockup_hud import (drone_camera as camera, unit_lines, drone_mode_chip as mode_chip, drone_battery as battery, drone_link as link,
                        drone_heading_tape as heading_tape, drone_gimbal as gimbal, drone_centre as centre, drone_readouts as readouts,
                        drone_commands as commands, drone_view_label as view_label, ht)
hud.bind(s)


# ── page ───────────────────────────────────────────────────────────────────────────────────────────────
hud.drone_defs()
COLX = [30, 750]
ROWY = [112, 668]


def wrap(t, w, sz):
    out, cur = [], ""
    for word in t.split(" "):
        trial = (cur + " " + word).strip()
        if cur and text_width(trial, sz) > w: out.append(cur); cur = word
        else: cur = trial
    return out + [cur]


def para(x, y, t, c, sz=10.5, w=630, lead=13):
    for l in wrap(t, w, sz): s.text(x, y, l, c, sz); y += lead
    return y


def head(i, title, scope):
    x, y = COLX[i % 2], ROWY[i // 2]
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    para(x, y + 16, scope, C.NOTE, 11, 630)
    return x, y + 38


def legend(x, y, specs, ctx, notes=(), dy=0):
    yy = y + PH + 16 + dy
    s.text(x, yy, "SPECIFIES", C.GREEN, 10.5, weight="bold"); yy = para(x + 66, yy, specs, C.SUB, 11, 560, 13.5)
    s.text(x, yy + 2, "CONTEXT", "#8A8A96", 10.5, weight="bold"); yy = para(x + 66, yy + 2, ctx, C.NOTE, 11, 560, 13.5)
    yy += 4
    for n in notes: yy = para(x, yy, n, C.PEND if n.startswith("PROPOSAL") else C.NOTE, 10.5, 630) + 2
    return yy


s.rect(30, 56, 12, 12, "#000", stroke=WHITE, sw=1); s.text(48, 66, "specified OSD element (full colour, dark halo — the station's HudText over the view)", C.SUB, 11)
s.rect(600, 56, 12, 12, "none", stroke="#8A8A96", dash="4 3"); s.text(618, 66, "context — unchanged, not specified here", C.SUB, 11)
s.text(30, 88, "Frames are 640 × 360 (16:9), the view riding the drone's camera (DeviceView, D-109). Layout positions are PROPOSALS where the design is silent.", C.PEND, 11)

# ── 12 · flying ────────────────────────────────────────────────────────────────────────────────────────
x, y = head(0, "12 · DRONE STATION, flying by hand — the OSD over the drone's camera (dv-drone-fly)",
            "Scope: the mode chip, armed state, battery, link bars, the heading tape, the gimbal scale, the centre mark, altitude · speed · distance home, the command line, the VIEW label.")
camera(x, y); heading_tape(x, y); mode_chip(x, y, "MANUAL"); battery(x, y, 78, OK); link(x, y, 4, OK); view_label(x, y)
gimbal(x, y, -30); centre(x, y); readouts(x, y); commands(x, y); unit_lines(x, y)
legend(x, y, "MANUAL chip (green: the link is good) + ARMED · battery 78 % (green > 30 %, amber ≤ 30 %, red ≤ 15 %) · link bars 4/4 · heading tape with the heading under the gold caret · "
             "gimbal pitch −30° on the left scale · centre mark · ALT (above ground) · SPD · ⌂ distance home · TAKEOFF / LAND / RTH, the active one lit · VIEW ▸ DRONE STATION",
       "the operator's unit lines · the camera picture",
       ["The station's compass strip is NOT drawn while the view rides the drone: the OSD's heading tape is the drone's heading (the compass is the man's).",
        "PROPOSAL: the mode chip top-left, battery and link top-right, readouts bottom-centre, commands bottom-right (as the rangefinder's menu line)."])

# ── 13 · battery low ───────────────────────────────────────────────────────────────────────────────────
x, y = head(1, "13 · BATTERY LOW — the warning, and the drone flying home (dv-drone-battery-out)",
            "Scope: the battery in red, the warning banner, the RTH command lit (the operator pressed it, or the type returns on its own — the design leaves that to the GCS's mode).")
camera(x, y); heading_tape(x, y, 204); mode_chip(x, y, "RTH", c=WARN); battery(x, y, 12, BAD); link(x, y, 3, OK); view_label(x, y)
gimbal(x, y, -30); centre(x, y); readouts(x, y, 38, 11.2, 640); commands(x, y, active="RTH"); unit_lines(x, y)
s.rect(x + PW / 2 - 150, y + 86, 300, 30, "#3A1A1A", rx=4, op=0.85, stroke=BAD, sw=1.4)
s.glyph(FA.WARNING, x + PW / 2 - 136, y + 93, BAD, 15); ht(x + PW / 2 + 10, y + 107, "BATTERY LOW — RETURN HOME", BAD, 13, "middle", "bold")
legend(x, y, "battery 12 % in red (blinks by frame count) · the BATTERY LOW banner with the warning glyph · the RTH chip (amber) and the RTH command lit · distance home counting down",
       "the operator's unit lines · the camera picture",
       ["At 0 % the drone comes down where it is (D-107, the existing rule) — the banner then reads BATTERY EMPTY.",
        "PROPOSAL: the warning threshold (15 %) and the banner under the heading tape are mine; the design names a battery warning, not its look."])

# ── 14 · link lost ─────────────────────────────────────────────────────────────────────────────────────
x, y = head(2, "14 · LINK LOST — jammed: the failsafe hovers, then flies home (dv-drone-jammed)",
            "Scope: the darkened last picture, LINK LOST, the reason (JAMMED or out of range), the failsafe's countdown and next step, the link bars at zero.")
camera(x, y, dark=0.62); heading_tape(x, y, 312); mode_chip(x, y, "FAILSAFE", c=BAD); battery(x, y, 64, OK); link(x, y, 0, BAD); view_label(x, y)
readouts(x, y, 51, 0.0, 1240, c="#A0A0AA"); unit_lines(x, y)
cx, cy = x + PW / 2, y + PH / 2
s.glyph(VIDEO_SLASH, cx - 16, cy - 62, BAD, 30)
ht(cx, cy - 4, "LINK LOST", BAD, 26, "middle", "bold")
ht(cx, cy + 20, "JAMMED", WARN, 13, "middle", "bold")
ht(cx, cy + 44, "FAILSAFE: hover 3 s  ▸  return home  ▸  land", "#E0E0E8", 12, "middle")
legend(x, y, "the last picture held and darkened · LINK LOST (red) with the glyph · the reason: JAMMED (DroneLink.Jammed) or OUT OF RANGE · the failsafe's countdown and its next steps · "
             "FAILSAFE chip (red) · link bars 0 (red) · readouts greyed (the last values the link carried)",
       "the operator's unit lines",
       ["Sticks do nothing while the link is lost (D-107); the commands are hidden. The link back ⇒ the GCS's mode again and the live picture.",
        "PROPOSAL: holding the last picture darkened (rather than black or 'snow') is mine — it keeps the operator oriented; the design names LINK LOST and the failsafe, not the look."])

# ── 15 · paused ────────────────────────────────────────────────────────────────────────────────────────
x, y = head(3, "15 · PAUSED — the OSD still answers, nothing moves (dv-drone-paused)",
            "Scope: the same OSD in pause with the command menu opened by a press; the battery and the drone hold still. The toolbar's paused state is context.")
camera(x, y); heading_tape(x, y); mode_chip(x, y, "MANUAL"); battery(x, y, 78, OK); link(x, y, 4, OK); view_label(x, y)
gimbal(x, y, -45); centre(x, y); readouts(x, y, 42, 0.0, 180); commands(x, y, active="LAND", opened=True); unit_lines(x, y)
px0, py0 = x + PW - 254, y + PH - 166
s.rect(px0, py0, 240, 92, "#000", rx=3, op=0.82, stroke="#8A8A96", sw=1)
ht(px0 + 8, py0 + 15, "COMMAND", "#C8C8D0", 10.5, weight="bold"); s.line(px0 + 6, py0 + 21, px0 + 234, py0 + 21, "#8A8A96", 0.8)
for i, (nm, cur, note) in enumerate((("LAND", True, "queued — runs when time does"), ("RTH", False, ""), ("HOVER", False, ""))):
    ry = py0 + 26 + i * 21
    if cur: s.rect(px0 + 4, ry, 232, 20, "#3369AD", rx=3)
    s.text(px0 + 12, ry + 14.5, nm, WHITE, 12, weight="bold" if cur else "normal")
    if note: s.text(px0 + 228, ry + 14.5, note, GOLD, 9.5, "end")
ty = y + PH + 8
s.rect(x, ty, 300, 24, C.PAGE, stroke="#8A8A96", dash="4 3", rx=3)
s.glyph(0xf111, x + 8, ty + 5, "#E63838", 13); s.glyph(PLAY, x + 40, ty + 5, "#E63838", 13)
s.text(x + 64, ty + 16, "toolbar, paused: ▶ shown (context)", C.NOTE, 10.5)
legend(x, y, "the OSD answering in pause: the command menu opens, LAND chosen and shown QUEUED (R-4300: a mode press is a world effect — it runs on the first live frame) · "
             "CAM DOWN works (gimbal −45°, the view tilts — observation) · SPD 0.0 · the battery holds at 78 %",
       "the toolbar's run controls (paused) · the operator's unit lines · the picture",
       ["No in-view PAUSED banner (as panel 5): the toolbar is the pause cue. Judged by dv-drone-paused: position and DroneBattery unchanged at paused frames 10 and 100.",
        "PROPOSAL: the 'queued' note in the menu row is mine; the design says the press waits for the first live frame, not how the OSD shows it."], dy=34)

os.makedirs("docs/designs/devices/mockups", exist_ok=True)
s.save("docs/designs/devices/mockups/devices-hud-drone.svg")
print("wrote docs/designs/devices/mockups/devices-hud-drone.svg")
