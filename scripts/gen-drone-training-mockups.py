#!/usr/bin/env python3
"""Mockups for docs/designs/training/DESIGN_Drone_Operator_Training.md §8 — drone operator training, slice 1 (multirotor):
D1 the run (the training additions over the ground station's OSD) · D2 a malfunction during the run · D3 the drone debrief · D4 the controls setup ·
D5 the scenario's malfunction pool in the editor · D6 the malfunction catalogue (what each shows, the standard reaction, what is measured).
Built on scripts/mockup_kit.py; the OSD is drawn by the SAME helpers as devices-hud-drone.svg (scripts/mockup_hud.py, drone_*).

    python3 scripts/gen-drone-training-mockups.py      # -> docs/designs/training/mockups/drone-training.svg

SCOPE (R-4151):
  SPECIFIES  D1 the indicator bars, the next-waypoint marker, the route chip · D2 the GPS status and the GPS LOST warning (an OSD ADDITION the
             malfunction needs) · D3 the whole drone debrief page · D4 the controls setup page · D5 the Malfunctions form · D6 the catalogue table.
  CONTEXT    dashed / grey, tagged "unchanged": the ground station's OSD as built (devices-hud-drone.svg panels 12-15), the unit lines, the station's top
             bar, the editor's Details window frame.
  PROPOSAL   every layout and wording; the people, ids and numbers are invented examples.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width
import mockup_hud as hud
from mockup_hud import (drone_camera, drone_mode_chip, drone_battery, drone_link, drone_heading_tape, drone_gimbal, drone_centre, drone_readouts,
                        drone_commands, drone_view_label, unit_lines, ht, PW, PH, GOLD, WHITE)

# icons not in the kit's table (FontAwesome 6 solid)
BATT = 0xf240; SATELLITE = 0xf7bf; SIGNAL = 0xf012; WIND = 0xf72e; FAN = 0xf863; ROUTE = 0xf4d7; STOPWATCH = 0xf2f2; LAND = 0xf5af
REPEAT = 0xf363; DICE = 0xf522; ARROW_R = 0xf061; LOGOUT = 0xf2f5; COMPASS = 0xf14e; CAMERA = 0xf030; SLIDERS = 0xf1de
DEV = "#A0A0AA"
W, H = 1460, 2140
s = Svg(W, H, "Drone operator training — slice 1, multirotor  (DESIGN_Drone_Operator_Training §8)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · people, ids and numbers are invented examples.")
hud.bind(s); hud.drone_defs()

# the slice-1 indicators: key -> (name, icon, colour)
IND = {"batt": ("Battery at landing", BATT, C.GREEN), "route": ("Route kept", ROUTE, C.BLUE), "link": ("Link losses", SIGNAL, C.TEAL),
       "land": ("Landing accuracy", LAND, C.VIOLET), "react": ("Reaction time", STOPWATCH, C.AMBER), "view": ("Target in view", CAMERA, C.PINK)}


def ramp(t):
    """The training bar colour rule (trainee design §17.4, T8): 0 = at the GOOD mark … 1 = at the BAD mark."""
    def mix(a, b, k):
        a = [int(a[i:i + 2], 16) for i in (1, 3, 5)]; b = [int(b[i:i + 2], 16) for i in (1, 3, 5)]
        return "#" + "".join(f"{round(a[i] + (b[i] - a[i]) * k):02X}" for i in range(3))
    t = max(0.0, min(1.0, t))
    return mix(C.GREEN, C.ORANGE, t * 2) if t < 0.5 else mix(C.ORANGE, C.RED, (t - 0.5) * 2)


def para(x, y, t, c, sz=11, w=650, lead=13.5):
    cur = ""
    for word in t.split(" "):
        trial = (cur + " " + word).strip()
        if cur and text_width(trial, sz) > w: s.text(x, y, cur, c, sz); y += lead; cur = word
        else: cur = trial
    s.text(x, y, cur, c, sz)
    return y + lead


def head(x, y, title, scope):
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    return para(x, y + 18, scope, C.NOTE, 11, 660) + 4


def legend(x, y, specs, notes=()):
    s.text(x, y, "SPECIFIES", C.GREEN, 10.5, weight="bold"); y = para(x + 66, y, specs, C.SUB, 11, 600)
    for n in notes: y = para(x, y + 2, n, C.PEND if n.startswith("PROPOSAL") else C.NOTE, 10.5, 660)
    return y


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def bar(x, y, w, key, value_txt, t_bad, fill_good):
    """One HUD indicator, as the marksmanship bars (T5): ICON · name · bar toward GOOD in the ramp colour · value."""
    name, g, gc = IND[key]; hh = 16
    s.rect(x, y, w, hh + 6, "#0B0B0E", rx=3, op=0.78)
    s.glyph(g, x + 5, y + 4, gc, 12)
    s.text(x + 22, y + hh - 2, name, C.TXT, 10.5)
    bx = x + 128; bw = w - 128 - 44
    s.rect(bx, y + 4, bw, hh - 2, "#26262E", rx=2); s.rect(bx, y + 4, bw * fill_good, hh - 2, ramp(t_bad), rx=2)
    s.text(x + w - 5, y + hh - 2, value_txt, C.TXT, 10.5, "end")


def bar_built(x, y, w, key, value_txt, t_bad, fill_good):
    """⭐ CE-2513 — one indicator row as the BUILT column draws it (PlayerHudLayer.DrawIndicatorBars: 300 × 26 px = 150 × 13 mockup px; icon · name · bar toward GOOD · value)."""
    name, g, gc = IND[key]; hh = 13
    s.rect(x, y, w, hh, "#0B0B0E", rx=2, op=0.78)
    s.glyph(g, x + 3, y + 2.5, gc, 8)
    s.text(x + 14, y + hh - 3.5, name, C.TXT, 7.5)
    bx = x + 75; bw = w - 75 - 31
    s.rect(bx, y + 3, bw, hh - 6, "#26262E", rx=1); s.rect(bx, y + 3, bw * fill_good, hh - 6, ramp(t_bad), rx=1)
    s.text(x + w - 3, y + hh - 3.5, value_txt, C.TXT, 7.5, "end")


def gps(x, y, sats, c):
    """OSD ADDITION (D2): the GPS status beside the link bars."""
    t = f"GPS {sats}" if sats else "NO GPS"
    gx = x + PW - 14 - text_width(t, 12) - 20
    s.glyph(SATELLITE, gx, y + 74, c, 13)
    ht(x + PW - 14, y + 86, t, c, 12, "end", "bold")


def osd(x, y, mode="POS", mode_c=C.GREEN, batt=71, bars=4, hdg=24, alt=40, spd=6.2, home=240, sats=14, gps_c=C.GREEN):
    """The ground station's OSD as built (context) + the GPS status addition."""
    drone_camera(x, y); drone_heading_tape(x, y, hdg); drone_mode_chip(x, y, mode, c=mode_c); drone_battery(x, y, batt, C.GREEN if batt > 30 else C.AMBER)
    drone_link(x, y, bars, C.GREEN if bars > 1 else C.RED); drone_view_label(x, y); drone_gimbal(x, y, -30); drone_centre(x, y)
    drone_readouts(x, y, alt, spd, home); drone_commands(x, y); unit_lines(x, y); gps(x, y, sats, gps_c)
    ctx(x + 4, y + 4, PW - 8, PH - 8, "unchanged — the ground station's OSD (devices-hud-drone.svg 12-15)")


def screen(x, y, w, h):
    """The station's full screen: the top bar (the logged-in trainee) over the page — as T1-T7."""
    s.rect(x, y, w, h, C.BG, stroke=C.BORDER)
    s.rect(x, y, w, 26, C.TITLE)
    s.glyph(FA.HELICOPTER, x + 8, y + 6, C.TXT, 13); s.text(x + 28, y + 18, "HROT · Trainee station", C.TXT, 12.5)
    s.glyph(FA.USER, x + w - 250, y + 7, C.BLUE, 12); s.text(x + w - 232, y + 18, "Pvt. Eva Horáková · UAS Pl.", C.SUB, 12)
    s.glyph(LOGOUT, x + w - 22, y + 7, C.GREY, 12)
    ctx(x + 2, y + 2, w - 4, 24, "unchanged — the station's top bar")
    return y + 26


def btn(x, y, w, label, g=None, gc=None, primary=False, h=28):
    s.rect(x, y, w, h, C.BTNSEL if primary else C.BTN, rx=4)
    tw = text_width(label, 13) + (20 if g else 0); tx = x + (w - tw) / 2
    if g: s.glyph(g, tx, y + (h - 13) / 2, gc, 13); tx += 20
    s.text(tx, y + h / 2 + 5, label, C.TXT, 13)


COL = (30, 750)
SW, SH = 680, 400
s.text(30, 80, "The OSD under D1 / D2 is the ground station's as built — only the parts in full colour OUTSIDE the dashed frame's tags are new. Layout is PROPOSAL.", C.PEND, 11)

# ── D1 · the run ───────────────────────────────────────────────────────────────────────────────────────────
x, y = COL[0], 110
y = head(x, y, "D1 · THE RUN — the training additions over the ground station's OSD",
         "Scope: the indicator bars (top-left), the next waypoint marked in the picture, the route chip. Everything else is the OSD as built.")
osd(x, y)
# ⭐ CE-2513 (DT-3) AS BUILT — the bars are PlayerHudLayer's own column, top-left UNDER the OSD's mode chip (x 14, y 42; 300 × 26 px rows = 150 × 13 here, 3 rows end at y 85,
#   above the gimbal scale's 0° at y 92), placed by PossessionStation.IndicatorBarsAt through the OSD's canvas fit
for i, (k, v, tb, fg) in enumerate((("batt", "71 %", 0.15, 0.80), ("route", "97 %", 0.1, 0.92), ("link", "0", 0.0, 1.0))):
    bar_built(x + 14, y + 42 + i * 15, 150, k, v, tb, fg)
wx, wy = x + 300, y + 196                                                     # the next waypoint, drawn where it is in the picture
s.raw(f"<polygon points='{wx},{wy - 11} {wx + 11},{wy} {wx},{wy + 11} {wx - 11},{wy}' fill='none' stroke='{GOLD}' stroke-width='2'/>")
ht(wx + 16, wy - 2, "WP 3", GOLD, 12, weight="bold"); ht(wx + 16, wy + 13, "240 m", GOLD, 11)
s.rect(x + PW / 2 - 52, y + 64, 104, 20, "#0B2A14", rx=10, op=0.85, stroke=C.GREEN, sw=1.2)
s.glyph(ROUTE, x + PW / 2 - 44, y + 68, C.GREEN, 11); ht(x + PW / 2 + 6, y + 78.5, "ON ROUTE", C.GREEN, 10.5, "middle", "bold")
s.callout(x + 100, y + 76, x + 470, y + 222, ["the scenario's hudIndicators,", "as the marksmanship bars (T5)", "top-left, under the mode chip"])
y = legend(x, y + PH + 14, "the indicator bars top-left under the mode chip, above the gimbal scale (icon · name · bar toward GOOD in the ramp colour · value) · the next waypoint as a gold diamond "
           "where it is in the picture, its name and distance · the ROUTE chip under the heading tape: ON ROUTE (green) / OFF ROUTE 18 m (amber, beyond the corridor); no route found ⇒ no chip, no marker · the GPS status under the VIEW label (D2)",
           ["⭐ Only the scenario's hudIndicators show, and only while the instructor has them on; a qualification run shows none (as marksmanship).",
            "⭐ No indicator ever hints that a malfunction is coming or how long the trainee has to react — the reaction time is shown in the debrief only.",
            "⭐ AS BUILT (CE-2513): the bars top-left under the mode chip (a frame rail measures them clear of the chip, ARMED and the gimbal scale); the ROUTE chip under the heading tape; the marker hides off the picture (no edge arrow)."])

# ── D2 · a malfunction ─────────────────────────────────────────────────────────────────────────────────────
x, y = COL[1], 110
y = head(x, y, "D2 · A MALFUNCTION — GPS lost mid-route, as a real station shows it",
         "Scope: the GPS status going red, the warning banner, the mode chip falling to ATTI (no position hold), the drift cue. No exercise marking.")
osd(x, y, mode="ATTI", mode_c=C.AMBER, batt=58, hdg=118, alt=41, spd=3.1, home=520, sats=0, gps_c=C.RED)
bx = x + PW - 252
for i, (k, v, tb, fg) in enumerate((("batt", "58 %", 0.3, 0.64), ("route", "95 %", 0.12, 0.90), ("link", "0", 0.0, 1.0))):
    bar(bx, y + 96 + i * 24, 238, k, v, tb, fg)
s.rect(x + PW / 2 - 175, y + 180, 350, 48, "#3A2A10", rx=4, op=0.88, stroke=C.AMBER, sw=1.4)
s.glyph(FA.WARNING, x + PW / 2 - 162, y + 188, C.AMBER, 15)
ht(x + PW / 2 + 10, y + 200, "GPS LOST — ATTI MODE", C.AMBER, 13, "middle", "bold")
ht(x + PW / 2 + 10, y + 218, "no position hold · the drone drifts with the wind", "#E0E0E8", 11, "middle")
cx, cy = x + PW / 2, y + PH / 2 + 62
s.raw(f"<path d='M{cx - 40} {cy + 30} L{cx + 30} {cy + 30}' stroke='{C.AMBER}' stroke-width='2.4' stroke-dasharray='5 4'/>")
s.raw(f"<polygon points='{cx + 30},{cy + 24} {cx + 42},{cy + 30} {cx + 30},{cy + 36}' fill='{C.AMBER}'/>")
s.glyph(WIND, cx - 66, cy + 22, C.AMBER, 15); ht(cx + 48, cy + 34, "drift 1.8 m/s", C.AMBER, 11)
s.callout(x + PW - 60, y + 90, x + 470, y + 250, ["NEW: GPS status", "(GPS n / NO GPS)"])
y = legend(x, y + PH + 14, "the GPS status under the VIEW label: GPS n satellites (green) / NO GPS (red) · the banner GPS LOST — ATTI MODE with its consequence line · the mode chip ATTI (amber) "
           "· the drift cue (dashed arrow with the wind glyph and the drift speed) while no position is held",
           ["⭐ The malfunction looks exactly as the real one would: no 'exercise' tag, no countdown. The reaction is measured silently from the fault's start (§4).",
            "⭐ Each malfunction kind has ITS OSD cue (D6); GPS status and the drift cue are OSD ADDITIONS — they belong to the device design (SD-S2) as well.",
            "PROPOSAL: the banner text and the drift cue's look."])

# ── D3 · the drone debrief ─────────────────────────────────────────────────────────────────────────────────
x, y = COL[0], 735
SH3 = 590
y = head(x, y, "D3 · DEBRIEF — result, indicators, the flight, each malfunction",
         "Scope: the drone domain's debrief body (trainee design T-30: the area's domain selects it) in the station's debrief frame (T6).")
top = screen(x, y, SW, SH3)
s.rect(x + 16, top + 12, 210, 56, "#1E3A24", rx=5); s.glyph(FA.CIRCLE_CHECK, x + 28, top + 26, C.GREEN, 26)
s.text(x + 64, top + 36, "GO", C.GREEN, 20, weight="bold"); s.text(x + 64, top + 56, "2 faults handled", C.SUB, 11.5)
s.text(x + 244, top + 32, "Emergencies 1 · Qualification · attempt 2", C.TXT, 13)
s.text(x + 244, top + 52, "Level 2 Qualified — passed · run variant 4711 (recorded)", C.SUB, 12)
s.separator_text(x + 16, top + 80, "Indicators", x + 330)
rows = [("batt", "24 %", "≥ 20 %", 0.4, 0.55, True), ("route", "96 %", "≥ 90 %", 0.15, 0.90, True), ("land", "1.4 m", "≤ 3 m", 0.25, 0.80, True),
        ("link", "1", "—", 0.4, 0.70, None), ("react", "6 s · 9 s", "≤ 15 s", 0.35, 0.65, True)]
iy = top + 100
for k, v, p, tb, fg, ok in rows:
    name, g, gc = IND[k]
    s.glyph(g, x + 22, iy, gc, 12); s.text(x + 40, iy + 11, name, C.TXT, 11.5)
    s.rect(x + 160, iy + 2, 70, 10, "#26262E", rx=2); s.rect(x + 160, iy + 2, 70 * fg, 10, ramp(tb), rx=2)
    s.text(x + 236, iy + 11, v, C.TXT, 11.5)
    if p != "—": s.text(x + 318, iy + 11, p, C.NOTE, 10, "end")
    if ok: s.glyph(FA.CHECK, x + 320, iy, C.GREEN, 10)
    iy += 21
# the map: route corridor, the flown path, the malfunctions where they struck
mx, my, mw, mh = x + 344, top + 80, 320, 200
s.separator_text(mx, my - 2, "Your flight", mx + mw)
s.rect(mx, my + 10, mw, mh - 10, "#2E3A26", rx=3, stroke=C.BORDER)
for i in range(6): s.line(mx, my + 10 + i * 32, mx + mw, my + 10 + i * 32, "#3A4630", 0.6)
route = [(mx + 30, my + 170), (mx + 110, my + 60), (mx + 230, my + 50), (mx + 290, my + 150)]
pts = " ".join(f"{a},{b}" for a, b in route)
s.raw(f"<polyline points='{pts}' fill='none' stroke='{C.BLUE}' stroke-opacity='0.22' stroke-width='22' stroke-linejoin='round'/>")
s.raw(f"<polyline points='{pts}' fill='none' stroke='{C.BLUE}' stroke-width='1' stroke-dasharray='4 3'/>")
flown = f"{mx + 30},{my + 170} {mx + 70},{my + 116} {mx + 112},{my + 62} {mx + 160},{my + 58} {mx + 176},{my + 70} {mx + 168},{my + 52} {mx + 230},{my + 52} {mx + 262},{my + 104} {mx + 268},{my + 88} {mx + 288},{my + 150}"
s.raw(f"<polyline points='{flown}' fill='none' stroke='{WHITE}' stroke-width='2'/>")
s.glyph(FA.HOUSE, mx + 22, my + 164, C.GREEN, 13); s.text(mx + 22, my + 192, "home", C.SUB, 9.5)
s.raw(f"<circle cx='{mx + 288}' cy='{my + 150}' r='5' fill='none' stroke='{C.VIOLET}' stroke-width='2'/>"); s.text(mx + 296, my + 166, "landed 1.4 m", C.VIOLET, 9.5)
for n, (fx, fy, col) in enumerate(((mx + 168, my + 62, C.AMBER), (mx + 262, my + 100, C.RED)), 1):
    s.raw(f"<circle cx='{fx}' cy='{fy}' r='9' fill='{col}' stroke='#000' stroke-width='1'/>"); s.text(fx, fy + 4, str(n), "#000", 11, "middle", "bold")
for k, (a, b) in enumerate(route[1:], 1):
    s.text(a, b - 14, f"WP {k}", C.INFO, 9.5, "middle")
# the timeline: battery and link over the run, the malfunction bands, the reactions
tx0, ty0, tw = x + 16, top + 300, SW - 32
s.separator_text(tx0, ty0 - 4, "Battery and link over the run", tx0 + tw)
s.rect(tx0, ty0 + 6, tw, 58, "#16161B", rx=3, stroke=C.BORDER)
for (a0, a1, col) in ((0.42, 0.50, C.AMBER), (0.70, 0.76, C.RED)):
    s.rect(tx0 + tw * a0, ty0 + 6, tw * (a1 - a0), 58, col, op=0.18)
bpts = " ".join(f"{tx0 + tw * i / 20},{ty0 + 14 + (1 - (1 - 0.76 * i / 20)) * 44}" for i in range(21))
s.raw(f"<polyline points='{bpts}' fill='none' stroke='{C.GREEN}' stroke-width='1.8'/>")
s.raw(f"<polyline points='{tx0},{ty0 + 22} {tx0 + tw * 0.70},{ty0 + 22} {tx0 + tw * 0.70},{ty0 + 56} {tx0 + tw * 0.76},{ty0 + 56} {tx0 + tw * 0.76},{ty0 + 22} {tx0 + tw},{ty0 + 22}' fill='none' stroke='{C.TEAL}' stroke-width='1.4'/>")
for (a, col, lab) in ((0.42 + 0.03, C.AMBER, "6 s"), (0.70 + 0.045, C.RED, "9 s")):
    s.line(tx0 + tw * a, ty0 + 6, tx0 + tw * a, ty0 + 64, col, 1.6); s.text(tx0 + tw * a + 3, ty0 + 76, lab, col, 9.5)
s.text(tx0 + 4, ty0 + 76, "0:00", C.NOTE, 9); s.text(tx0 + tw - 4, ty0 + 76, "6:10", C.NOTE, 9, "end")
s.glyph(BATT, tx0 + tw - 120, ty0 + 12, C.GREEN, 10); s.text(tx0 + tw - 104, ty0 + 21, "battery", C.SUB, 9.5)
s.glyph(SIGNAL, tx0 + tw - 56, ty0 + 12, C.TEAL, 10); s.text(tx0 + tw - 40, ty0 + 21, "link", C.SUB, 9.5)
# the malfunctions
my2 = ty0 + 92
s.separator_text(x + 16, my2, "Malfunctions", x + SW - 16)
for i, (col, title, std, you) in enumerate(((C.AMBER, "① GPS LOST · 2:34 · near WP 2", "expected: fly in ATTI by eye and land within 60 s (no RTH without GPS)", "you: steadied in 6 s, flew on in ATTI, landed at home ✓"),
                                             (C.RED, "② LINK LOST · 4:19 · beyond WP 3, 12 s", "expected: let the failsafe work, no stick fight; re-take control within 15 s of the link back", "you: re-took control 9 s after the link came back ✓"))):
    ry = my2 + 12 + i * 54
    s.rect(x + 16, ry, SW - 32, 50, "#1A1A20", rx=3, stroke=col, sw=1)
    s.text(x + 26, ry + 15, title, col, 11.5, weight="bold")
    s.text(x + 26, ry + 30, std, C.NOTE, 10.5)
    s.text(x + 26, ry + 44, you, C.SUB, 10.5)
    s.glyph(FA.VIDEO, x + SW - 40, ry + 17, C.TEAL, 14)
btn(x + 16, top + SH3 - 62, 170, "Repeat — new faults", DICE, C.BLUE)
btn(x + 196, top + SH3 - 62, 150, "Repeat — same", REPEAT, C.BLUE)
btn(x + 356, top + SH3 - 62, 130, "Watch replay", FA.VIDEO, C.TEAL)
btn(x + SW - 186, top + SH3 - 62, 170, "Next: Observation", ARROW_R, C.TXT, primary=True)
y = legend(x, y + SH3 + 14, "the verdict (GO / NO-GO / Aborted) with a one-line reason · the attempt, the level decided, the RUN VARIANT (DR-1) · the indicator table (as T6) · YOUR FLIGHT: the route "
           "corridor, the flown path, home, the landing point with its error, each malfunction numbered where it struck · the BATTERY and LINK lines over the run, each "
           "malfunction a coloured band, the reaction a tick with its time · a card per malfunction: when, where, the standard, what you did, ✓ / ✗, a camera glyph that "
           "opens the replay at that moment · Repeat with new faults (a new variant) / Repeat the same (the same variant) / Watch replay / Next",
           ["⭐ NO-GO puts the failed malfunction card first, in red, with the standard it missed.",
            "⭐ 'Repeat — same' re-runs the recorded variant: the same faults at the same moments (lean Q-1: an instructor may also fix it for a re-test).",
            "PROPOSAL: the map is a schematic top view of the run's area, not the 3-D map; the timeline spans the whole flight."])

# ── D4 · the controls ──────────────────────────────────────────────────────────────────────────────────────
x, y = COL[1], 735
y = head(x, y, "D4 · CONTROLS — the transmitter check; keyboard and mouse",
         "Scope: a station page before the first run (and from the briefing's ⚙): which input is used, the sticks live, the switches, calibration.")
top = screen(x, y, SW, SH3)
s.text(x + 16, top + 26, "Input", C.SUB, 12)
s.chip(x + 70, top + 12, "Radio transmitter (USB)", FA.GAMEPAD, C.GREEN, arrow=True)
s.glyph(FA.CIRCLE_CHECK, x + 290, top + 14, C.GREEN, 13); s.text(x + 308, top + 26, "connected · calibrated 3 days ago", C.SUB, 11.5)
s.text(x + 16, top + 54, "Stick mode", C.SUB, 12)
s.chip(x + 100, top + 40, "Mode 2 — throttle left", arrow=True)
for i, (lab, axes, (dx, dy)) in enumerate((("LEFT · throttle / yaw", ("yaw", "throttle"), (-0.25, 0.55)), ("RIGHT · pitch / roll", ("roll", "pitch"), (0.35, -0.2)))):
    gx = x + 60 + i * 230; gy = top + 84
    s.rect(gx, gy, 150, 150, "#16161B", rx=6, stroke=C.BORDER)
    s.line(gx + 75, gy + 8, gx + 75, gy + 142, "#3A3A44", 1); s.line(gx + 8, gy + 75, gx + 142, gy + 75, "#3A3A44", 1)
    s.raw(f"<circle cx='{gx + 75 + dx * 65}' cy='{gy + 75 - dy * 65}' r='9' fill='{C.BLUE}' stroke='#FFF' stroke-width='1.4'/>")
    s.text(gx + 75, gy + 166, lab, C.TXT, 11.5, "middle")
    s.text(gx + 75, gy + 182, f"{axes[0]} {dx:+.2f} · {axes[1]} {dy:+.2f}", C.NOTE, 10.5, "middle")
# AS BUILT (CE-2514 DT-4) - under each stick: the hardware axis each direction reads (click = next axis) and its reversal
for i in range(2):
    gx = x + 60 + i * 230; gy = top + 84
    for a_, (lab, idx, rev) in enumerate((("X", 2 * i, False), ("Y", 2 * i + 1, True))):
        bx_ = gx + 8 + a_ * 72; by_ = gy + 190
        s.text(bx_, by_ + 12, f"{lab} #{idx}", C.SUB, 10)
        s.rect(bx_ + 36, by_ + 2, 12, 12, "#16161B", stroke=C.SUB, rx=2)
        if rev: s.glyph(FA.CHECK, bx_ + 38, by_ + 3, C.GREEN, 9)
        s.text(bx_ + 50, by_ + 12, "rev", C.NOTE, 9.5)
sx0 = x + 520
s.separator_text(sx0 - 4, top + 84, "Switches", x + SW - 16)
for i, (sw, pos) in enumerate((("ARM", "B · 1"), ("TAKEOFF", "X · 2 · T"), ("LAND", "Y · 3 · L"), ("RTH", "LB · H"))):
    ry = top + 98 + i * 22
    s.text(sx0, ry + 12, sw, C.SUB, 11); s.text(x + SW - 20, ry + 12, pos, C.TXT, 11, "end")
btn(sx0, top + 190, 140, "Calibrate", SLIDERS, C.AMBER)
s.rect(sx0, top + 256, 80, 16, "#26262E", rx=2); s.text(sx0 + 40, top + 268, "dz 0.15", C.TXT, 10, "middle"); s.text(sx0 + 88, top + 268, "deadzone", C.NOTE, 10)
s.separator_text(x + 16, top + 300, "Keyboard and mouse — the simplified adapter", x + SW - 16)
keys = (("W / S", "forward / back"), ("A / D", "left / right"), ("Q / E", "turn"), ("R / F", "climb / descend"), ("1 2 3", "modes"), ("H", "return home"),
        ("mouse", "camera tilt / pan"), ("click", "OSD buttons"))
for i, (k, d) in enumerate(keys):
    kx = x + 26 + (i % 2) * 320; ky = top + 320 + (i // 2) * 26
    w_ = text_width(k, 11.5) + 14
    s.rect(kx, ky, w_, 20, "#2A2A33", rx=3, stroke="#55555F"); s.text(kx + w_ / 2, ky + 14, k, C.TXT, 11.5, "middle")
    s.text(kx + w_ + 10, ky + 14, d, C.SUB, 11)
s.rect(x + 16, top + 432, SW - 32, 30, C.PENDROW, rx=3, stroke=C.PEND)
s.glyph(FA.INFO, x + 26, top + 440, C.PEND, 13)
s.text(x + 46, top + 452, "Keyboard and mouse fly the ASSISTED modes only — up to Level 2 (assisted); the manual rows need sticks.", C.PEND, 11)
btn(x + SW - 136, top + 476, 120, "Done", FA.CHECK, C.GREEN, primary=True)
y = legend(x, y + SH3 + 14, "the input chosen (radio transmitter / gamepad / keyboard and mouse) with its state · the stick mode (Mode 2 default, Mode 1) · both sticks LIVE with their axis "
           "values · the switch assignments and their current positions · Calibrate (centre, the ends, the switches) · the keyboard-and-mouse map · the level cap notice",
           ["⭐ The station opens this page by itself when the transmitter is new or not calibrated; otherwise it is one click from the briefing.",
            "⭐ The input used is recorded on the attempt: a qualification for the manual rows is refused for a keyboard run (§3).",
            "AS BUILT (CE-2514): the switches list the station buttons with their pad / key; the level-cap notice shows only while keyboard and mouse is the input in use; under each stick the axis it reads and its reversal; one deadzone slider."])

# ── D5 · the scenario's malfunction pool ───────────────────────────────────────────────────────────────────
x, y = COL[0], 1580
SH5 = 360
y = head(x, y, "D5 · EDITOR — the scenario's MALFUNCTIONS pool",
         "Scope: a Details section on the trainee's drone (DR-2); the window frame and the other sections are the editor as built.")
s.rect(x, y, SW, SH5, C.BG, stroke=C.BORDER); s.rect(x, y, SW, 24, C.TITLE); s.text(x + 10, y + 16, "Details — Trainee drone (Quad-1)", C.TXT, 12)
ctx(x + 2, y + 2, SW - 4, 22, "unchanged — the Details window")
s.header(x + 8, y + 32, SW - 16, "Malfunctions", FA.WARNING, C.AMBER)
s.text(x + 20, y + 72, "Per run", C.SUB, 11.5); s.chip(x + 80, y + 58, "pick 2", arrow=True); s.text(x + 150, y + 72, "of the enabled rows, by weight", C.NOTE, 11)
s.glyph(DICE, x + 384, y + 61, C.BLUE, 12); s.text(x + 402, y + 72, "drawn from the run's variant", C.NOTE, 11)
btn(x + 570, y + 56, 94, "Preview", DICE, C.BLUE, h=22)
cols = (("", 20), ("kind", 110), ("weight", 50), ("when", 140), ("where", 90), ("severity", 110), ("standard", 120))
hx = x + 14; hy = y + 92
s.rect(x + 8, hy, SW - 16, 20, C.HDR)
cx_ = hx
for name, w_ in cols:
    s.text(cx_ + 4, hy + 14, name, C.SUB, 10.5); cx_ += w_
rws = ((True, FA.LINK, C.TEAL, "Link loss", "2", "120–300 s after take-off", "beyond WP 2", "5–30 s", "failsafe, ≤ 15 s"),
       (True, SATELLITE, C.AMBER, "GPS loss", "2", "on the route", "anywhere", "lost", "land, ≤ 60 s"),
       (True, BATT, C.GREEN, "Fast drain", "1", "after WP 1", "anywhere", "−25 % / 60 s", "RTH, ≤ 20 s"),
       (False, FAN, C.RED, "Motor failure", "1", "60–240 s", "open ground", "one motor", "land, ≤ 10 s"),
       (True, WIND, C.BLUE, "Wind gust", "1", "any time airborne", "anywhere", "8–12 m/s", "hold, ≤ 5 s"))
for i, (on, g, gc, kind, wt, when, where, sev, std) in enumerate(rws):
    ry = hy + 22 + i * 24
    if i == 1: s.rect(x + 8, ry - 2, SW - 16, 22, C.NEUTRALSEL)
    s.checkbox(hx + 2, ry + 3, on)
    cx_ = hx + 20
    s.glyph(g, cx_ + 2, ry + 3, gc if on else C.DIS, 12); s.text(cx_ + 20, ry + 14, kind, C.TXT if on else C.DIS, 11); cx_ += 110
    for val, w_ in ((wt, 50), (when, 140), (where, 90), (sev, 110), (std, 120)):
        s.text(cx_ + 4, ry + 14, val, C.SUB if on else C.DIS, 10.5); cx_ += w_
s.text(x + 20, y + 252, "+ Add a malfunction", C.INFO, 11.5)
s.rect(x + 14, y + 268, SW - 28, 80, "#16161B", rx=3, stroke=C.BORDER)
s.glyph(DICE, x + 24, y + 278, C.BLUE, 12); s.text(x + 42, y + 289, "Preview draw (variant 9182) — what one run would get:", C.SUB, 11)
s.text(x + 42, y + 309, "① Link loss at 3:41 near (512, 288), for 18 s", C.TXT, 11)
s.text(x + 42, y + 327, "② Wind gust at 1:12, 10 m/s from 250°", C.TXT, 11)
s.text(x + 42, y + 343, "the variant is drawn at every live start and recorded; variant 0 = the first rows at their window start", C.NOTE, 10)
y = legend(x, y + SH5 + 14, "the drone's Malfunctions section (DR-2): how many per run (pick N), Preview · one row per malfunction: enabled, kind (icon), weight, "
           "WHEN (a time window, or a flight phase: on the route, after WP n, any time airborne), WHERE (anywhere, a zone, beyond a waypoint), severity, the standard "
           "(the expected reaction and its time limit) · the preview draw",
           ["⭐ The standard on the row is the pass mark the debrief judges (D3); its default comes from the kind (D6), the author may tighten it.",
            "⭐ A qualification scenario only offers kinds its area's training scenarios contain (lean Q-2) — the editor warns otherwise.",
            "PROPOSAL: a section of the drone's Details, not a separate window; 'where' picks a zone drawn on the map as the existing zones."])

# ── D6 · the catalogue ─────────────────────────────────────────────────────────────────────────────────────
x, y = COL[1], 1580
y = head(x, y, "D6 · THE MALFUNCTION CATALOGUE — slice 1 defaults",
         "Scope: the defaults behind D5's rows and D3's cards. Reactions are the generic operator drill; the author tightens them per scenario.")
s.rect(x, y, SW, SH5, C.BG, stroke=C.BORDER)
hdr = (("kind", 112), ("the OSD shows", 168), ("the drone does", 150), ("standard reaction", 150), ("measured", 100))
s.rect(x + 4, y + 6, SW - 8, 22, C.HDR)
cx_ = x + 10
for name, w_ in hdr:
    s.text(cx_, y + 21, name, C.SUB, 10.5, weight="bold"); cx_ += w_
cat = ((FA.LINK, C.TEAL, "Link loss", ["LINK LOST + reason,", "last picture dark"], ["failsafe: hover,", "then RTH, land"], ["no stick fight; re-take", "control on link back"], ["re-take time"]),
       (SATELLITE, C.AMBER, "GPS loss", ["NO GPS, GPS LOST —", "ATTI, drift cue"], ["no position hold,", "drifts; no RTH"], ["fly in ATTI by eye;", "land"], ["time to land,", "landed where"]),
       (BATT, C.GREEN, "Fast drain", ["battery falls fast,", "BATTERY LOW"], ["flies on; at 0 %", "comes down"], ["return home / land", "at once"], ["time to RTH,", "battery left"]),
       (FAN, C.RED, "Motor failure", ["MOTOR FAILURE,", "the attitude wobbles"], ["descends, yaws;", "limited control"], ["land now, clear of", "people and roads"], ["time to land,", "where"]),
       (WIND, C.BLUE, "Wind gust", ["WIND warning,", "speed and drift"], ["pushed off line"], ["hold position /", "line, keep height"], ["deviation,", "recovery time"]))
for i, (g, gc, kind, osdt, does, std, meas) in enumerate(cat):
    ry = y + 34 + i * 64
    if i % 2: s.rect(x + 4, ry - 4, SW - 8, 62, "#16161B")
    s.glyph(g, x + 10, ry + 2, gc, 13); s.text(x + 30, ry + 13, kind, C.TXT, 11.5, weight="bold")
    cx_ = x + 10 + 112
    for lines, w_ in ((osdt, 168), (does, 150), (std, 150), (meas, 100)):
        for k, l in enumerate(lines): s.text(cx_, ry + 13 + k * 15, l, C.SUB, 10.5)
        cx_ += w_
y = legend(x, y + SH5 + 14, "per kind: its icon and colour (used in D3 and D5), the OSD cue, the simulated effect on the drone, the default standard reaction, what the debrief measures",
           ["⭐ The OSD cue of every kind must exist on the ground station's OSD (SD-S2) — link loss and low battery do (devices-hud-drone.svg 13, 14); GPS, motor failure and wind are additions.",
            "PROPOSAL: the default reaction times (D5) are examples to be set with an instructor; slice 2 adds compass error and camera fault."])

os.makedirs("docs/designs/training/mockups", exist_ok=True)
s.save("docs/designs/training/mockups/drone-training.svg")
print("wrote docs/designs/training/mockups/drone-training.svg")
