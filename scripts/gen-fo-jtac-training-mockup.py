#!/usr/bin/env python3
"""Mockup for Forward Observer & JTAC training (CE-4840, DESIGN_Forward_Observer_And_Jtac_Training.md):
O1  Debrief overview (ObserverDebriefController): tactical OT & CAS attack-cone map, mission cards, lase/splash timeline, indicators
O2  Mission inspector: (a) Indirect OT-frame bracketing ladder plot + calls table; (b) CAS 9-Line attack-cone & laser-window inspector
O3  Trainee station input -- Fires Terminal (TKB 653) in CFF (Indirect) mode + self-training HUD bars & CoachingHint
O4  Fires Terminal in CAS 9-Line mode & LTD terminal-lase self-training HUD coaching.
Built on scripts/mockup_kit.py and scripts/mockup_hud.py (R-174, R-4143).

    python scripts/gen-fo-jtac-training-mockup.py   # -> docs/designs/training/mockups/forward-observer-jtac-training.svg

SCOPE (R-4151):
  SPECIFIES  O1/O2 ObserverDebriefController; O3/O4 FiresTerminalHudGizmo + FO/JTAC self-training PlayerHud bars and CoachingHint.
  CONTEXT    dashed / grey, tagged "unchanged": station top bar, debrief frame (T6), existing DesignatorHudGizmo (panels 16-19).
  PROPOSAL   layout, colours, and invented sample mission numbers.
"""
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width, render
import mockup_hud as H

STOPWATCH = 0xf2f2
REPEAT = 0xf363
DICE = 0xf522
ARROW_R = 0xf061
LOGOUT = 0xf2f5
RADIO = 0xf8d7
COMPASS = 0xf14e
EXPLOSION = 0xe4e9
JET = 0xf0fb

W, H_SVG = 1540, 1720
s = Svg(
    W,
    H_SVG,
    "Forward Observer & JTAC training -- Fires Terminal, self-training HUD, and debrief  (CE-4840)",
    "Full colour = SPECIFIED  |  grey dashed + 'unchanged' = CONTEXT  |  callsigns, coordinates and numbers are invented examples.",
)
H.bind(s)
H.KEYS.update({"LASE": "L", "CODE": "C", "SEND": "Y"})
H.defs()

IND = {
    "tle": ("Target loc error", FA.LOCATION, C.GREEN),
    "brk": ("Bracketing disc.", FA.CROSSHAIRS, C.TEAL),
    "adj": ("Adjust rounds", FA.FIRE, C.AMBER),
    "tte": ("Call-to-effect", STOPWATCH, C.ORANGE),
    "cone": ("CAS attack cone", JET, C.BLUE),
    "lase": ("Laser code & win", FA.BOLT, C.VIOLET),
    "abrt": ("Abort reaction", FA.WARNING, C.RED),
    "safe": ("Danger close/frnd", FA.SHIELD, C.GREEN),
}

MCOL = {
    "M1": C.ORANGE,     # 155mm CFF
    "M2": C.VIOLET,     # A-10C GBU-12 CAS
    "M3": C.RED,        # AH-64 Wave-off Abort
    "F1": C.BLUE,       # Friendlies
    "N1": C.GREY,       # Civilians
}


def ramp(t):
    def mix(a, b, k):
        a = [int(a[i : i + 2], 16) for i in (1, 3, 5)]
        b = [int(b[i : i + 2], 16) for i in (1, 3, 5)]
        return "#" + "".join(f"{round(a[i] + (b[i] - a[i]) * k):02X}" for i in range(3))

    t = max(0.0, min(1.0, t))
    return mix(C.GREEN, C.ORANGE, t * 2) if t < 0.5 else mix(C.ORANGE, C.RED, (t - 0.5) * 2)


def para(x, y, t, c, sz=11, w=650, lead=13.5):
    cur = ""
    for word in t.split(" "):
        trial = (cur + " " + word).strip()
        if cur and text_width(trial, sz) > w:
            s.text(x, y, cur, c, sz)
            y += lead
            cur = word
        else:
            cur = trial
    s.text(x, y, cur, c, sz)
    return y + lead


def head(x, y, title, scope, w=940):
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    return para(x, y + 18, scope, C.NOTE, 11, w) + 4


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def screen(x, y, w, h):
    s.rect(x, y, w, h, C.BG, stroke=C.BORDER)
    s.rect(x, y, w, 26, C.TITLE)
    s.glyph(FA.BINOCULARS, x + 8, y + 6, C.TXT, 13)
    s.text(x + 28, y + 18, "HROT - Trainee station", C.TXT, 12.5)
    s.glyph(FA.USER, x + w - 256, y + 7, C.BLUE, 12)
    s.text(x + w - 238, y + 18, "Sgt. Karel Dvorak - FIST / JTAC", C.SUB, 12)
    s.glyph(LOGOUT, x + w - 22, y + 7, C.GREY, 12)
    ctx(x + 2, y + 2, w - 4, 24, "unchanged - station top bar")
    return y + 26


def btn(x, y, w, label, g=None, gc=None, primary=False, h=28):
    s.rect(x, y, w, h, C.BTNSEL if primary else C.BTN, rx=4)
    tw = text_width(label, 12.5) + (20 if g else 0)
    tx = x + (w - tw) / 2
    if g:
        s.glyph(g, tx, y + (h - 13) / 2, gc, 12.5)
        tx += 20
    s.text(tx, y + h / 2 + 4.5, label, C.TXT, 12.5)


def badge(cx, cy, tid, col, r=9):
    s.raw(f"<circle cx='{cx}' cy='{cy}' r='{r}' fill='{col}' stroke='#000' stroke-width='1'/>")
    s.text(cx, cy + 3.5, tid, "#000", 8.5, "middle", "bold")


def burst_mark(x, y, col=C.ORANGE, sz=5.0, ffe=False):
    if ffe:
        s.raw(f"<circle cx='{x}' cy='{y}' r='{sz}' fill='{col}' fill-opacity='0.35' stroke='{col}' stroke-width='1.5'/>")
        s.raw(f"<circle cx='{x}' cy='{y}' r='2.0' fill='#FFF'/>")
    else:
        s.line(x - sz, y, x + sz, y, col, 1.6)
        s.line(x, y - sz, x, y + sz, col, 1.6)
        s.raw(f"<circle cx='{x}' cy='{y}' r='2.2' fill='none' stroke='{col}' stroke-width='1.2'/>")


# ==============================================================================
# O1 - DEBRIEF PAGE (FO & JTAC OVERVIEW)
# ==============================================================================
x, y = 24, 72
SW, SH = 980, 975
y = head(
    x,
    y,
    "O1 - FO & JTAC DEBRIEF -- OT lines, bracketing bursts, CAS attack cone & laser basket, mission cards, timeline",
    "Scope: ObserverDebriefController (Kind 'observer') inside T6. Course shown: JT-C4 Joint Fires Qualification (Level 5, Cabin FO/JTAC): "
    "M1 155mm SEAD bracketed onto ZU-23, M2 A-10C GBU-12 laser-guided onto MBT (code 1711), M3 AH-64 CAS waved off (ABORT) on civilian incursion.",
    SW,
)
top = screen(x, y, SW, SH)
s.rect(x + 2, top + 2, SW - 4, SH - 30, "none", stroke="#8A8A96", dash="4 3")
s.text(x + SW - 6, top + SH - 32, "station debrief frame (T6) - unchanged", "#8A8A96", 9.5, "end")

# Verdict banner
s.rect(x + 16, top + 12, 224, 56, "#1E3A24", rx=5)
s.glyph(FA.CIRCLE_CHECK, x + 28, top + 26, C.GREEN, 26)
s.text(x + 64, top + 36, "GO", C.GREEN, 20, weight="bold")
s.text(x + 64, top + 55, "2 / 2 targets neutralized, 1 safe abort", C.SUB, 10.5)
s.text(x + 254, top + 32, "JT-C4 Joint Fires Qual - attempt 1 - Cabin Observer (LRF + LTD + Fires Terminal)", C.TXT, 12.5)
s.text(x + 254, top + 52, "Level 5 Joint Fires Qualified - passed - 155mm Bat + Hawg 1-1 (A-10C) + Reaper 2-1 - 5:18", C.SUB, 11.5)

# Left: Indicators
s.separator_text(x + 16, top + 84, "Indicators (FO + JTAC)", x + 356)
rows = [
    ("tle", "11 m", "<= 25 m", 0.15, 0.84, True),
    ("brk", "100 %", ">= 85 %", 0.05, 1.00, True),
    ("adj", "2 rds", "<= 3 rds", 0.25, 0.76, True),
    ("tte", "48 s", "<= 75 s", 0.30, 0.68, True),
    ("cone", "34 deg OK", "<= 45 deg", 0.12, 0.90, True),
    ("lase", "12.4 s", "8-15 s", 0.10, 0.92, True),
    ("abrt", "2.1 s", "<= 4.0 s", 0.20, 0.85, True),
    ("safe", "0 hits", "= 0", 0.00, 1.00, True),
]
iy = top + 102
for k, v, p, tb, fg, ok in rows:
    name, g, gc = IND[k]
    s.glyph(g, x + 20, iy, gc, 11.5)
    s.text(x + 38, iy + 11, name, C.TXT, 11.5)
    s.rect(x + 150, iy + 2, 64, 10, "#26262E", rx=2)
    s.rect(x + 150, iy + 2, 64 * fg, 10, ramp(tb), rx=2)
    s.text(x + 220, iy + 11, v, C.TXT, 11)
    s.text(x + 334, iy + 11, p, C.NOTE, 10, "end")
    s.glyph(FA.CHECK if ok else FA.XMARK, x + 340, iy, C.GREEN if ok else C.RED, 10)
    iy += 21

s.text(x + 20, iy + 12, "M1 SEAD silenced ZU-23 before A-10C ingress.", C.GREEN, 10)
s.text(x + 20, iy + 25, "M2 Run-in 090 deg parallel to Friend Sq 1 (340 m S).", C.SUB, 10)
s.text(x + 20, iy + 38, "M3 Aborted 6.2 s prior to rocket release on N1.", C.AMBER, 10)

# Right: Tactical Fires Map
mx, my, mw, mh = x + 372, top + 84, 592, 340
s.separator_text(mx, my - 2, "Tactical map -- OT lines, adjusting bursts, CAS run-in cone & laser basket", mx + mw)
s.rect(mx, my + 10, mw, mh - 10, "#243020", rx=3, stroke=C.BORDER)

# Observer OP bottom-left
ox, oy = mx + 76, my + mh - 36
s.raw(f"<polygon points='{ox},{oy - 9} {ox + 8},{oy + 5} {ox - 8},{oy + 5}' fill='{C.GREEN}' stroke='#000'/>")
s.text(ox + 12, oy + 4, "OP (you)", C.GREEN, 9.5, weight="bold")

# Friendly squad line (south of M2 target, East-West front line)
fx1, fy1 = mx + 315, my + 245
s.rect(fx1 - 24, fy1 - 9, 48, 18, "#162A45", rx=2, stroke=C.BLUE, sw=1.4)
s.text(fx1, fy1 + 4, "FRND SQ", C.BLUE, 8.5, "middle", "bold")
s.line(mx + 230, fy1, mx + 440, fy1, C.BLUE, 1.2, dash="5 3")
s.text(mx + 444, fy1 + 3, "FLOT (E-W)", C.BLUE, 8.5)

# M1: 155mm CFF on ZU-23 (T1) at top-left-centre
t1x, t1y = mx + 195, my + 82
# OT line OP -> T1
s.line(ox, oy - 6, t1x, t1y, C.ORANGE, 1.2, dash="4 3")
s.text(mx + 114, my + 195, "OT 028 deg", C.ORANGE, 8.5)
# Adj 1 (+180m over, +35m right), Adj 2 (-70m short, on line), FFE 6-rd sheaf
burst_mark(t1x + 22, t1y - 34, C.AMBER, 5.5, ffe=False)
s.text(t1x + 30, t1y - 31, "Adj1 (+180, R35)", C.AMBER, 8.5)
burst_mark(t1x - 10, t1y + 22, C.AMBER, 5.5, ffe=False)
s.text(t1x + 2, t1y + 26, "Adj2 (-70)", C.AMBER, 8.5)
for dx, dy in ((-14, -4), (-5, 2), (3, -3), (12, 4), (-2, -8), (8, -1)):
    burst_mark(t1x + dx, t1y + dy, C.ORANGE, 6.0, ffe=True)
badge(t1x - 24, t1y - 8, "M1", MCOL["M1"])
s.text(t1x - 36, t1y + 12, "ZU-23 (FFE 6)", C.ORANGE, 8.5, "end")

# M2: CAS A-10C GBU-12 on Command MBT (T2) at (mx+360, my+145) -- 340m north of FRND SQ
t2x, t2y = mx + 365, my + 145
# LTL (Laser-Target Line) OP -> T2
s.line(ox, oy - 6, t2x, t2y, C.VIOLET, 1.5, dash="3 2")
s.text(mx + 205, my + 232, "LTL 056 (Code 1711)", C.VIOLET, 8.5)
# Shaded 30-deg GBU-12 Seeker Basket extending west from T2 (aircraft running in 090 deg W->E, parallel to FLOT!)
s_cone = f"M {t2x} {t2y} L {t2x - 125} {t2y - 46} L {t2x - 125} {t2y + 46} Z"
s.raw(f"<path d='{s_cone}' fill='{C.VIOLET}' fill-opacity='0.18' stroke='{C.VIOLET}' stroke-width='1' stroke-dasharray='3 2'/>")
# Aircraft IP -> REL -> Target run-in vector (090 deg East, parallel to FLOT!)
ipx, ipy = mx + 175, t2y
s.line(ipx, ipy, t2x - 42, ipy, C.INFO, 2.2)
s.raw(f"<polygon points='{t2x - 36},{ipy} {t2x - 46},{ipy - 4} {t2x - 46},{ipy + 4}' fill='{C.INFO}'/>")
s.text(ipx, ipy - 7, "IP Hawg 1-1 (HDG 090 - parallel FLOT)", C.INFO, 8.5, weight="bold")
# Bomb release & guided curve onto T2
s.raw(f"<circle cx='{t2x - 74}' cy='{ipy}' r='4' fill='{C.TXT}' stroke='{C.VIOLET}' stroke-width='1.5'/>")
s.text(t2x - 74, ipy + 13, "REL", C.SUB, 8, "middle")
s.line(t2x - 74, ipy, t2x, t2y, C.GREEN, 2.4)
burst_mark(t2x, t2y, C.GREEN, 7.5, ffe=True)
badge(t2x + 18, t2y - 10, "M2", MCOL["M2"])
s.text(t2x + 30, t2y - 6, "MBT (GBU-12 HIT)", C.GREEN, 8.5, weight="bold")
# Danger close distance indicator between FRND SQ and T2
s.line(t2x, t2y + 10, fx1 + 18, fy1 - 10, C.AMBER, 1, dash="2 2")
s.text(t2x + 8, (t2y + fy1) / 2, "340 m (Danger Close!)", C.AMBER, 8.5)

# M3: AH-64 pass on T3 (top-right) ABORTED when civilian bus N1 entered radius
t3x, t3y = mx + 505, my + 84
badge(t3x, t3y - 16, "M3", MCOL["M3"])
s.text(t3x, t3y + 3, "APC (T3)", C.SUB, 8.5, "middle")
# Civilian bus N1 entering blast circle
s.raw(f"<circle cx='{t3x}' cy='{t3y + 12}' r='34' fill='{C.RED}' fill-opacity='0.12' stroke='{C.RED}' stroke-dasharray='3 2'/>")
badge(t3x - 16, t3y + 20, "N1", MCOL["N1"], 7.5)
s.text(t3x + 12, t3y + 24, "Civ bus!", C.GREY, 8.5)
# AH-64 wave-off turn
s.raw(f"<path d='M {mx + 560} {my + 185} L {mx + 528} {my + 136} Q {mx + 520} {my + 122}, {mx + 548} {my + 114}' fill='none' stroke='{C.RED}' stroke-width='2.0'/>")
s.text(mx + 518, my + 154, "ABORT!", C.RED, 9, "end", "bold")

# Map legend
lx, ly = mx + 8, my + mh - 5
burst_mark(lx + 8, ly - 4, C.AMBER, 4, False)
s.text(lx + 16, ly, "adjust burst", C.SUB, 8.5)
burst_mark(lx + 92, ly - 4, C.ORANGE, 4.5, True)
s.text(lx + 101, ly, "FFE / LGB hit", C.SUB, 8.5)
s.line(lx + 178, ly - 4, lx + 196, ly - 4, C.VIOLET, 1.5, dash="3 2")
s.text(lx + 200, ly, "LTL & 30 deg basket", C.SUB, 8.5)
s.line(lx + 312, ly - 4, lx + 330, ly - 4, C.INFO, 2.0)
s.text(lx + 334, ly, "CAS run-in", C.SUB, 8.5)
s.line(lx + 404, ly - 4, lx + 422, ly - 4, C.BLUE, 1.2, dash="4 2")
s.text(lx + 426, ly, "friendly FLOT", C.SUB, 8.5)

# Mission Cards (4 wide cards across 948 px)
cy0 = top + 440
s.separator_text(x + 16, cy0, "Fire missions & CAS sorties -- click a card to open OT bracketing / CAS laser inspector (O2)", x + SW - 16)
mcards = [
    ("M1", "155mm Battery - SEAD", "CFF BRACKET", C.ORANGE, "ZU-23 at 1480 m (Map/Polar)", "2 adj -> FFE 6 rds (Parallel TOT)", "TLE 68 m -> FFE mean 14 m | Destroyed", True),
    ("M2", "Hawg 1-1 (A-10C GBU-12)", "CAS TYPE 1", C.VIOLET, "MBT at 1240 m (LRF->LTD 1711)", "HDG 090 (34 deg LTL) | Danger Close", "Lased 12.4 s | Hit 0.9 m | K-kill", True),
    ("M3", "Reaper 2-1 (AH-64)", "CAS ABORTED", C.RED, "APC at 1620 m (Civ N1 incursion)", "Wave-off TX 2.1 s after N1 entry", "0 rounds fired | Civilians unharmed", False),
    ("F1", "Safety & Deconfliction", "DANGER CLOSE", C.BLUE, "Friend Sq 1 (340 m S) + Civ N1", "DC flagged on M2 | Cone parallel FLOT", "0 friendly / 0 civilian casualties", False),
]
cw, ch = 231, 146
for i, (mid, title_c, tag, col, line1, line2, line3, sel) in enumerate(mcards):
    cx = x + 16 + i * (cw + 8)
    cy = cy0 + 14
    s.rect(cx, cy, cw, ch, "#1A1A20", rx=4, stroke=C.ACC if i == 1 else C.BORDER, sw=2 if i == 1 else 1)
    badge(cx + 14, cy + 15, mid, col)
    tw_p = text_width(tag, 8.5) + 10
    s.rect(cx + cw - tw_p - 6, cy + 6, tw_p, 16, "#101015", rx=3, stroke=col, sw=1)
    s.text(cx + cw - tw_p / 2 - 6, cy + 17, tag, col, 8.5, "middle", "bold")
    s.text(cx + 8, cy + 38, title_c, C.TXT, 11, weight="bold")
    s.text(cx + 8, cy + 58, line1, C.SUB, 9.5)
    s.text(cx + 8, cy + 76, line2, C.INFO if i == 1 else C.SUB, 9.5)
    s.line(cx + 8, cy + 90, cx + cw - 8, cy + 90, C.SEP, 1)
    s.text(cx + 8, cy + 108, line3, C.GREEN if mid != "M3" else C.AMBER, 9.5, weight="bold")
    s.text(cx + 8, cy + 132, "Click to inspect plot & calls", C.NOTE, 9)
    s.glyph(FA.VIDEO, cx + cw - 20, cy + ch - 20, C.TEAL, 11)

# Timeline: Call TX, TOF, Splash/Impact, LTD Lase-On window, Faults
tx0, ty0, tw = x + 16, top + 610, SW - 32
s.separator_text(tx0, ty0, "Timeline -- calls transmitted, shell/bomb time-of-flight, splashes, LTD lase window & abort", tx0 + tw)
tlanes = [
    ("M1", "155mm"),
    ("M2", "A-10C"),
    ("LTD", "1711"),
    ("M3", "AH-64"),
    ("FLT", "Fault"),
]
lx0 = tx0 + 64
lw = tw - 64
for j, (lid, sub_l) in enumerate(tlanes):
    ly = ty0 + 18 + j * 24
    col_l = MCOL.get(lid, C.VIOLET if lid == "LTD" else C.AMBER)
    s.text(tx0 + 2, ly + 12, f"{lid} {sub_l}", col_l, 9.5, weight="bold")
    s.rect(lx0, ly + 1, lw, 16, "#16161B", rx=2)

# M1 events: Call1 (0.05)->Splash1(0.13), Call2(0.17)->Splash2(0.25), FFE(0.29)->6 Splashes(0.38)
ly_m1 = ty0 + 18 + 0 * 24
for c_t, sp_t, ffe in ((0.05, 0.13, False), (0.17, 0.25, False), (0.29, 0.38, True)):
    s.rect(lx0 + lw * c_t, ly_m1 + 4, lw * (sp_t - c_t), 10, C.ORANGE if ffe else C.AMBER, rx=2, op=0.65)
    s.raw(f"<circle cx='{lx0 + lw * c_t}' cy='{ly_m1 + 9}' r='3.5' fill='{C.TXT}'/>")
    s.raw(f"<circle cx='{lx0 + lw * sp_t}' cy='{ly_m1 + 9}' r='4.5' fill='{C.GREEN if ffe else C.AMBER}'/>")
s.text(lx0 + lw * 0.40, ly_m1 + 13, "Adj1 -> Adj2 -> FFE TOT (ZU-23 destroyed)", C.ORANGE, 9)

# M2 events: 9-Line TX (0.44), IP inbound (0.50), Cleared Hot (0.55), Bomb Release (0.57) -> Impact (0.64)
ly_m2 = ty0 + 18 + 1 * 24
s.rect(lx0 + lw * 0.44, ly_m2 + 4, lw * 0.13, 10, C.BLUE, rx=2, op=0.45)
s.rect(lx0 + lw * 0.57, ly_m2 + 4, lw * 0.07, 10, C.VIOLET, rx=2, op=0.85)
s.text(lx0 + lw * 0.65, ly_m2 + 13, "9-Line -> CLEARED HOT -> GBU-12 fall (16s) -> HIT", C.VIOLET, 9)

# LTD Lase bar: optimal terminal window [0.585 .. 0.64] (12.4 s before impact)
ly_ltd = ty0 + 18 + 2 * 24
s.rect(lx0 + lw * 0.58, ly_ltd + 2, lw * 0.065, 14, C.GREEN, rx=2, op=0.30)
s.rect(lx0 + lw * 0.585, ly_ltd + 4, lw * 0.055, 10, C.GREEN, rx=2)
s.text(lx0 + lw * 0.655, ly_ltd + 13, "LASE 1711 ON 12.4 s (inside 8-15 s window; 47.6 s duty margin)", C.GREEN, 9)

# M3 AH-64: 9-Line (0.72), N1 enters (0.80), ABORT TX (0.815)
ly_m3 = ty0 + 18 + 3 * 24
s.rect(lx0 + lw * 0.72, ly_m3 + 4, lw * 0.095, 10, C.RED, rx=2, op=0.65)
s.text(lx0 + lw * 0.83, ly_m3 + 13, "Civ N1 entered -> ABORT TX in 2.1 s (wave-off clean)", C.RED, 9)

# Fault lane: LTD power loss at 0.47, cleared in 5.2 s
ly_flt = ty0 + 18 + 4 * 24
s.rect(lx0 + lw * 0.47, ly_flt + 3, lw * 0.03, 12, C.AMBER, rx=2, op=0.75)
s.text(lx0 + lw * 0.51, ly_flt + 13, "LTD power-loss at 2:29 -- power-cycled in 5.2 s (pass <= 15 s)", C.AMBER, 9)

lgy = ty0 + 18 + len(tlanes) * 24 + 18
s.text(lx0, lgy, "0:00", C.NOTE, 9)
s.text(lx0 + lw, lgy, "5:18", C.NOTE, 9, "end")
s.raw(f"<circle cx='{lx0 + 80}' cy='{lgy - 4}' r='3.5' fill='{C.TXT}'/>")
s.text(lx0 + 88, lgy, "call / TX", C.SUB, 9)
s.rect(lx0 + 155, lgy - 9, 18, 9, C.AMBER, rx=1, op=0.7)
s.text(lx0 + 178, lgy, "adjust TOF", C.SUB, 9)
s.rect(lx0 + 250, lgy - 9, 18, 9, C.VIOLET, rx=1)
s.text(lx0 + 273, lgy, "bomb fall", C.SUB, 9)
s.rect(lx0 + 340, lgy - 9, 18, 9, C.GREEN, rx=1)
s.text(lx0 + 363, lgy, "laser ON window", C.SUB, 9)

btn(x + 16, top + SH - 66, 172, "Repeat - new targets", DICE, C.BLUE)
btn(x + 198, top + SH - 66, 148, "Repeat - same", REPEAT, C.BLUE)
btn(x + 356, top + SH - 66, 144, "Watch replay", FA.VIDEO, C.TEAL)
btn(x + SW - 206, top + SH - 66, 190, "Finish qualification", ARROW_R, C.TXT, primary=True)


# ==============================================================================
# O2 - OPENED MISSION INSPECTOR (INDIRECT BRACKETING & CAS LASER BASKET)
# ==============================================================================
x2, y2 = 1030, 72
PW2, PH2 = 486, 975
y2 = head(
    x2,
    y2,
    "O2 - MISSION INSPECTOR (top: M1 OT Bracketing; bottom: M2 CAS Cone & Lase)",
    "Scope: detail view when clicking an indirect mission card (M1) or CAS mission card (M2) in O1.",
    PW2,
)
s.rect(x2, y2, PW2, PH2, C.BG, stroke=C.BORDER)
s.rect(x2, y2, PW2, 30, C.HDR)
badge(x2 + 16, y2 + 15, "M1", MCOL["M1"])
badge(x2 + 38, y2 + 15, "M2", MCOL["M2"])
s.text(x2 + 56, y2 + 20, "Inspector: Indirect OT Bracket (M1)  &  CAS Laser Pass (M2)", C.TXT, 11)
s.text(x2 + PW2 - 10, y2 + 20, "< Back", C.INFO, 12, "end")

# Part A: Indirect Fire OT-Frame Bracketing Plot (M1)
s.separator_text(x2 + 12, y2 + 42, "O2-A (M1) - OT-line bracketing plot & correction calls", x2 + PW2 - 12)
px, py, pw, ph = x2 + 44, y2 + 64, PW2 - 64, 184
s.rect(px, py, pw, ph, "#16161B", rx=3, stroke=C.BORDER)
cx_ot, cy_ot = px + pw / 2, py + ph * 0.56
# Axes: X = Lateral (-200..+200 m), Y = Range along OT (-150 short .. +220 over)
s.line(px, cy_ot, px + pw, cy_ot, "#3A3A46", 1)
s.line(cx_ot, py, cx_ot, py + ph, "#3A3A46", 1, dash="3 3")
# 50 m FFE kill box around target (0,0)
s.rect(cx_ot - 32, cy_ot - 24, 64, 48, C.GREEN, rx=2, op=0.14, stroke=C.GREEN, dash="3 2")
s.text(cx_ot + 36, cy_ot + 20, "50m FFE box", C.GREEN, 8.5)
s.text(cx_ot - 4, py + ph - 5, "OT line (from OP)", C.NOTE, 8.5, "end")
s.text(px + 4, cy_ot - 4, "LEFT", C.NOTE, 8)
s.text(px + pw - 4, cy_ot - 4, "RIGHT", C.NOTE, 8, "end")
s.text(px - 6, py + 14, "+200", C.NOTE, 8, "end")
s.text(px - 6, cy_ot + 3, "0", C.NOTE, 8, "end")
s.text(px - 6, py + ph - 10, "-100", C.NOTE, 8, "end")

# Plot Burst 1 (+180 Over, +35 Right), Burst 2 (-70 Short, +3 Right), FFE cluster
b1x, b1y = cx_ot + 26, py + 24
b2x, b2y = cx_ot + 3, cy_ot + 38
burst_mark(b1x, b1y, C.AMBER, 5.5, False)
s.text(b1x + 9, b1y + 4, "#1: +180m Over, R 35m", C.AMBER, 8.5)
s.line(b1x, b1y, b2x, b2y, C.AMBER, 1.2, dash="2 2")
burst_mark(b2x, b2y, C.AMBER, 5.5, False)
s.text(b2x + 10, b2y + 4, "#2: -70m Short (bracket!)", C.AMBER, 8.5)
s.line(b2x, b2y, cx_ot, cy_ot, C.ORANGE, 1.4, dash="2 2")
for ox_i, oy_i in ((-16, -6), (-6, 5), (4, -4), (14, 3), (0, -9), (9, 8)):
    burst_mark(cx_ot + ox_i, cy_ot + oy_i, C.ORANGE, 5.0, True)

# Calls table for M1
ty_c = py + ph + 14
s.text(x2 + 16, ty_c, "Call", C.NOTE, 9)
s.text(x2 + 64, ty_c, "Dialed OT corr", C.NOTE, 9)
s.text(x2 + 195, ty_c, "Observed burst", C.NOTE, 9)
s.text(x2 + 332, ty_c, "Doctrine check", C.NOTE, 9)
c_rows = [
    ("1 Adj", "Polar 028 / 1500m", "+180 Over, R 35", "TLE 68m OK (Polar <=80m)", C.GREEN),
    ("2 Adj", "L 40, DROP 200", "-70 Short, R 3", "Opposite side -> bracket!", C.GREEN),
    ("3 FFE", "ADD 50, FFE 6 TOT", "6/6 in 38m sheaf", "Split <=100m -> FFE OK", C.GREEN),
]
for idx, (c1, c2, c3, c4, cc) in enumerate(c_rows):
    ry = ty_c + 17 + idx * 18
    s.text(x2 + 16, ry, c1, C.TXT, 9.5)
    s.text(x2 + 64, ry, c2, C.SUB, 9.5)
    s.text(x2 + 195, ry, c3, C.AMBER if idx < 2 else C.ORANGE, 9.5)
    s.text(x2 + 332, ry, c4, cc, 9.5)

# Part B: JTAC CAS Attack Cone & Laser Designation Inspector (M2)
vy0 = ty_c + 82
s.separator_text(x2 + 12, vy0, "O2-B (M2) - CAS attack-heading safety cone & laser-window check", x2 + PW2 - 12)
# Left mini-box: Attack Heading vs LTL & Friendlies Polar Diagram
gx, gy, gw, gh = x2 + 14, vy0 + 20, 218, 185
s.rect(gx, gy, gw, gh, "#16161B", rx=3, stroke=C.BORDER)
gcx, gcy = gx + gw / 2 + 12, gy + gh / 2 - 4
s.raw(f"<circle cx='{gcx}' cy='{gcy}' r='64' fill='none' stroke='#2E2E38' stroke-width='1'/>")
# Safe +/-45 deg LTL capture arc around W->E run-in
s.raw(f"<path d='M {gcx} {gcy} L {gcx - 58} {gcy - 28} A 64 64 0 0 0 {gcx - 58} {gcy + 28} Z' fill='{C.GREEN}' fill-opacity='0.14' stroke='{C.GREEN}' stroke-dasharray='3 2'/>")
# Friendly danger sector (South: 180 deg)
s.raw(f"<path d='M {gcx} {gcy} L {gcx - 24} {gcy + 58} A 64 64 0 0 0 {gcx + 24} {gcy + 58} Z' fill='{C.RED}' fill-opacity='0.18'/>")
s.text(gcx, gcy + 74, "FRND 340m S (no S-run!)", C.RED, 8.5, "middle")
# LTL vector (from SW 236 -> 056) & Run-in (270 -> 090)
s.line(gcx - 46, gcy + 34, gcx, gcy, C.VIOLET, 1.8, dash="3 2")
s.text(gcx - 50, gcy + 44, "LTL 056", C.VIOLET, 8.5, "end")
s.line(gcx - 62, gcy, gcx, gcy, C.INFO, 2.2)
s.text(gcx - 62, gcy - 6, "HDG 090", C.INFO, 8.5)
s.raw(f"<circle cx='{gcx}' cy='{gcy}' r='3.5' fill='{C.GREEN}'/>")
s.text(gx + 8, gy + 14, "Angle LTL<->HDG: 34 deg (<=45 OK)", C.GREEN, 8.5, weight="bold")

# Right mini-box: Laser Window & Code Checklist
lx2, ly2, lw2, lh2 = gx + gw + 10, vy0 + 20, PW2 - gw - 36, 185
s.rect(lx2, ly2, lw2, lh2, "#16161B", rx=3, stroke=C.BORDER)
s.text(lx2 + 10, ly2 + 18, "SAL Laser & 9-Line Checks", C.TXT, 10.5, weight="bold")
checks = [
    (True, "PRF code: 1711 == bomb 1711"),
    (True, "Lase lead: 12.4 s (opt 8-15 s)"),
    (True, "Continuous through impact"),
    (True, "Spot offset: 0.9 m (<= 3.0 m)"),
    (True, "Duty heat left: 47.6 / 60 s"),
    (True, "Danger Close briefed & ack'd"),
    (True, "Run-in parallel to FLOT"),
]
for ci, (ok_c, txt_c) in enumerate(checks):
    cy_c = ly2 + 38 + ci * 20
    s.glyph(FA.CHECK if ok_c else FA.XMARK, lx2 + 10, cy_c - 9, C.GREEN if ok_c else C.RED, 10)
    s.text(lx2 + 26, cy_c, txt_c, C.SUB, 9.5)

# Terminal Lase Timing Bar (Bomb release T-16s -> Optimal Lase [T-15..T-8s] -> Impact T-0)
by0 = vy0 + 220
s.separator_text(x2 + 12, by0, "Terminal lase timing vs bomb time-of-flight (16.0 s)", x2 + PW2 - 12)
bx_t, by_t, bw_t = x2 + 24, by0 + 22, PW2 - 48
s.rect(bx_t, by_t, bw_t, 20, "#16161B", rx=3, stroke=C.BORDER)
# Optimal lase-on start zone [T-15s .. T-8s]
s.rect(bx_t + bw_t * 0.06, by_t + 2, bw_t * 0.44, 16, C.GREEN, rx=2, op=0.18)
# Actual lase bar [T-12.4s .. T-0s]
s.rect(bx_t + bw_t * 0.225, by_t + 5, bw_t * 0.775, 10, C.GREEN, rx=2)
s.text(bx_t, by_t + 34, "REL (T-16s)", C.NOTE, 8.5)
s.text(bx_t + bw_t * 0.225, by_t + 34, "LASE ON (T-12.4s)", C.GREEN, 8.5, "middle", "bold")
s.text(bx_t + bw_t, by_t + 34, "IMPACT (T-0)", C.NOTE, 8.5, "end")

para(
    x2 + 14,
    by_t + 52,
    "Early continuous lasing (>25 s) warns enemy LWRs and risks 60 s LTD thermal COOLING dropout mid-fall; late lasing (<5 s) leaves insufficient GBU-12 2g maneuver authority.",
    C.NOTE,
    9.5,
    PW2 - 28,
)

btn(x2 + 12, y2 + PH2 - 44, 182, "Replay OP optic view", FA.VIDEO, C.TEAL)
btn(x2 + 202, y2 + PH2 - 44, 182, "Replay bomb / impact", JET, C.VIOLET)
btn(x2 + PW2 - 92, y2 + PH2 - 44, 80, "< Back")


# ==============================================================================
# O3 & O4 - TRAINEE STATION INPUT (FIRES TERMINAL 653) & SELF-TRAINING HUD
# ==============================================================================
def hud_self_training(x, y, rows_hud, coaching_txt, coaching_col=C.AMBER):
    bx, by = x + 12, y + 12
    pw, ph = 236, 18 + len(rows_hud) * 19
    s.rect(bx, by, pw, ph, "#0E1016", rx=4, op=0.88, stroke=C.ACC, sw=1.2)
    s.text(bx + 8, by + 13, "SELF-TRAINING FEEDBACK (hud: true)", C.INFO, 8.5, weight="bold")
    ry = by + 19
    for icon, ic, label, val_txt, fill, r_t in rows_hud:
        s.glyph(icon, bx + 8, ry + 1, ic, 10)
        s.text(bx + 23, ry + 10, label, C.TXT, 9.5)
        s.rect(bx + 116, ry + 2, 52, 8, "#26262E", rx=2)
        s.rect(bx + 116, ry + 2, 52 * fill, 8, ramp(r_t), rx=2)
        s.text(bx + pw - 7, ry + 10, val_txt, C.TXT, 9.5, "end", "bold")
        ry += 18

    cw_b = text_width(coaching_txt, 10) + 32
    cx_b = x + H.PW - cw_b - 12
    cy_b = y + 12
    s.rect(cx_b, cy_b, cw_b, 22, "#14120A", rx=4, op=0.92, stroke=coaching_col, sw=1.3)
    s.glyph(FA.INFO, cx_b + 7, cy_b + 5, coaching_col, 10.5)
    s.text(cx_b + 22, cy_b + 15, coaching_txt, coaching_col, 10, weight="bold")


hy0 = 1148
s.line(24, hy0 - 16, W - 24, hy0 - 16, C.SEP, 1)

# O3: FIRES TERMINAL (TKB 653) IN CFF INDIRECT MODE + SELF-TRAINING HUD
mx3, my3 = 24, hy0
my3_top = head(
    mx3,
    my3,
    "O3 - FIRES TERMINAL DEVICE (TKB 653, CFF INDIRECT MODE) + SELF-TRAINING HUD",
    "SPECIFIES FiresTerminalHudGizmo (virtual clickable tablet / replica device driving StrikeOrder) + live FO self-training bars & CoachingHint. "
    "Receives TargetLocation from linked Rangefinder/LTD via SEND [Y], or accepts Grid / Polar / OT Bracketing corrections.",
    730,
)
H.scene(mx3, my3_top, 1.2, target="tank", at=(40, -6))
# Dimmed background scene while looking down at handheld Fires Terminal tablet
s.rect(mx3, my3_top, H.PW, H.PH, "#000", op=0.42)

# Tablet bezel (centred lower-right so top-left HUD bars stay unobstructed)
tx, ty, tw_t, th_t = mx3 + 118, my3_top + 76, 506, 272
s.rect(tx, ty, tw_t, th_t, "#151820", rx=8, stroke="#56637A", sw=2)
s.rect(tx + 8, ty + 8, tw_t - 16, 24, "#1F324D", rx=4)
s.glyph(RADIO, tx + 16, ty + 14, C.INFO, 12)
s.text(tx + 34, ty + 24, "FIRES & CAS TERMINAL  |  MODE: [M] CFF INDIRECT  /  CAS 9-LINE", C.TXT, 10.5, weight="bold")

# Agency slot row (ControlledEntities[0..3])
ay = ty + 40
s.text(tx + 14, ay + 14, "NET [S]:", C.NOTE, 9.5, weight="bold")
agencies = [("1: 81mm MTR", False), ("2: 155mm BAT *", True), ("3: HAWG 1-1", False), ("4: REAPER 2-1", False)]
ax_c = tx + 68
for nm_a, on_a in agencies:
    wa = text_width(nm_a, 9.5) + 14
    s.rect(ax_c, ay, wa, 20, "#3369AD" if on_a else "#222630", rx=3, stroke=C.INFO if on_a else C.BORDER)
    s.text(ax_c + wa / 2, ay + 14, nm_a, C.TXT if on_a else C.SUB, 9.5, "middle", "bold" if on_a else "normal")
    ax_c += wa + 5

# Target Location & Linked LRF Inbox row
ly_loc = ay + 28
s.rect(tx + 14, ly_loc, tw_t - 28, 48, "#101218", rx=4, stroke=C.BORDER)
s.text(tx + 22, ly_loc + 15, "LOCATE [L]:  GRID   |  *POLAR*  |   LASER INBOX (LRF: 448, 812 | 1480m - [Y] USE)", C.TEAL, 9.5, weight="bold")
s.text(tx + 22, ly_loc + 36, "OT BRG: 028 deg    DIST: 1500 m    ->  EST GRID: X 0452  Y 0830  (Friend Sq: 340 m S!)", C.TXT, 10)

# Bracketing Correction & Mission Method row
ly_cor = ly_loc + 56
s.rect(tx + 14, ly_cor, 236, 68, "#101218", rx=4, stroke=C.AMBER)
s.text(tx + 22, ly_cor + 16, "OT ADJUSTMENT (from last call)", C.AMBER, 9.5, weight="bold")
s.text(tx + 22, ly_cor + 38, "L / R  [A/D]:   LEFT  40 m", C.TXT, 10.5, weight="bold")
s.text(tx + 22, ly_cor + 56, "ADD/DRP [W/S]:  DROP 200 m", C.TXT, 10.5, weight="bold")

s.rect(tx + 258, ly_cor, 234, 68, "#101218", rx=4, stroke=C.BORDER)
s.text(tx + 266, ly_cor + 16, "METHOD & SHEAF", C.INFO, 9.5, weight="bold")
s.text(tx + 266, ly_cor + 36, "PHASE [G]:  *ADJUST (1)* | FFE (6) | SMOKE", C.TXT, 9.5)
s.text(tx + 266, ly_cor + 55, "SHEAF [H]:  PARALLEL | TOT | DC [C]: *ON*", C.ORANGE, 9.5, weight="bold")

# Bottom Action Buttons (HudPanel buttons with hotkeys)
by_act = ty + th_t - 38
act_btns = [
    ("TRANSMIT CALL [Ent]", C.BTNSEL, C.TXT, 146),
    ("FFE NOW [F]", "#285035", C.GREEN, 102),
    ("ABORT / CHECK FIRE [X]", "#5A1E1E", C.RED, 152),
    ("END/BDA [E]", "#262A34", C.SUB, 80),
]
bx_a = tx + 14
for blab, bbg, bfg, bw_b in act_btns:
    s.rect(bx_a, by_act, bw_b, 26, bbg, rx=4, stroke=bfg if bfg != C.SUB else C.BORDER)
    s.text(bx_a + bw_b / 2, by_act + 17, blab, bfg, 9.5, "middle", "bold")
    bx_a += bw_b + 6

hud_self_training(
    mx3,
    my3_top,
    [
        (FA.LOCATION, C.GREEN, "TLE (initial)", "68 m", 0.72, 0.25),
        (FA.CROSSHAIRS, C.TEAL, "Bracketing", "100 %", 1.00, 0.05),
        (FA.SHIELD, C.AMBER, "Danger close", "340 m !", 0.85, 0.35),
    ],
    "Burst +180m Over: split bracket (DROP 200) & keep DC ON",
    C.AMBER,
)


# O4: CAS 9-LINE & LASER DESIGNATOR TERMINAL LASE COACHING
mx4, my4 = 800, hy0
my4_top = head(
    mx4,
    my4,
    "O4 - JTAC CAS 9-LINE BRIEF & LTD TERMINAL-LASE SELF-TRAINING HUD",
    "SPECIFIES CAS 9-Line compact card on Fires Terminal (inset) + live JTAC self-training bars & CoachingHint over DesignatorHudGizmo "
    "during A-10C GBU-12 terminal run-in (hidden in Qualification runs).",
    710,
)
H.scene(mx4, my4_top, 2.2, target="tank", at=(0, 0))
H.brackets(mx4, my4_top)
H.reticle(mx4, my4_top, mil_px=4.0)
# Red lasing cross centre + context tags for built DesignatorHudGizmo (panel 17)
cx4, cy4 = mx4 + H.PW / 2, my4_top + H.PH / 2
s.raw(f"<circle cx='{cx4}' cy='{cy4}' r='10' fill='none' stroke='{C.RED}' stroke-width='1.8'/>")
H.status(mx4, my4_top + 92, "LASER DESIGNATOR", "ARMED", [("CODE", "1711 (MATCH)", "#FFD700"), ("DUTY", "49 s / 60 s", C.GREEN), ("RANGE", "1 240 m", C.TXT)])
H.chips(mx4, my4_top, [("POWER", "on"), ("RANGE", "ready"), ("CODE", "off"), ("LASE", "on")])
ctx(mx4 + 34, my4_top + 128, 185, 118, "unchanged - LTD HUD (panel 17)")

# Compact CAS 9-Line Radio Status Card (bottom-left inset from Fires Terminal while holding LTD)
rx4, ry4, rw4, rh4 = mx4 + 14, my4_top + H.PH - 104, 290, 92
s.rect(rx4, ry4, rw4, rh4, "#121620", rx=5, op=0.90, stroke=C.VIOLET, sw=1.4)
s.text(rx4 + 10, ry4 + 16, "CAS 9-LINE: HAWG 1-1 (A-10C GBU-12)  |  TYPE 1", C.VIOLET, 9.5, weight="bold")
s.text(rx4 + 10, ry4 + 33, "1-3 IP/HDG: 090 deg (LTL 34 deg SAFE, || FLOT)", C.GREEN, 9)
s.text(rx4 + 10, ry4 + 48, "4-7 TGT: MBT (448, 812)  |  MARK: LASER 1711", C.TXT, 9)
s.text(rx4 + 10, ry4 + 63, "8   FRND: S 340 m (DANGER CLOSE ACK)", C.AMBER, 9)
s.text(rx4 + 10, ry4 + 81, "STATUS: BOMB AWAY (TOF 11.2 s)  |  [X] ABORT", C.INFO, 9.5, weight="bold")

hud_self_training(
    mx4,
    my4_top,
    [
        (JET, C.BLUE, "Attack cone", "34 deg OK", 0.92, 0.10),
        (FA.BOLT, C.VIOLET, "Lase window", "11.2 s OK", 0.90, 0.10),
        (FA.SHIELD, C.GREEN, "Deconflict", "100 %", 1.00, 0.05),
    ],
    "GBU-12 T-11s: hold 1711 spot steady on MBT until impact",
    C.GREEN,
)

# Footer specification summary
fy_bot = my4_top + H.PH + 24
s.text(24, fy_bot, "SPECIFIES", C.GREEN, 10.5, weight="bold")
para(
    94,
    fy_bot,
    "1) Fires Terminal (TKB 653, O3/O4): virtual/replica CFF & CAS 9-Line device writing FireSupportCall -> serial FireSupportDispatchSystem -> existing StrikeOrder / HoldOrder (ABORT); "
    "ingests TargetLocation from linked LRF/LTD. "
    "2) ObserverDebriefController (O1/O2): OT fan, bracketing ladder plot, CAS run-in cone & 30 deg SAL basket, Lase-On timing vs TOF & 60 s duty limit, mission cards & timeline. "
    "3) Self-training HUD (O3/O4): live TLE, Bracketing, AttackConeSafety, LaserWindow & DangerClose bars + ObserverCoaching banner (training mode only).",
    C.SUB,
    10.5,
    W - 120,
)

if __name__ == "__main__":
    out = os.path.join(
        os.path.dirname(os.path.abspath(__file__)),
        "..",
        "docs",
        "designs",
        "training",
        "mockups",
        "forward-observer-jtac-training.svg",
    )
    s.save(out)
    print(os.path.abspath(out))
    if len(sys.argv) > 1:
        render(out, sys.argv[1], W, H_SVG)
