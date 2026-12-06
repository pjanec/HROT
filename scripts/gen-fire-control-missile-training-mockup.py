#!/usr/bin/env python3
"""Mockup for the fire-control guided-missile training extension (DESIGN_Fire_Control_Missile_Training.md):
M1 (F1 extended) debrief overview with 2D flight trajectories, min-range arcs, armour-outcome cards, and flight-duration timeline bars
M2 (F2 extended) opened target / missile flight inspector (arrival aspect, vertical climb/dive profile, guidance/stick telemetry, flights table)
M3 & M4 self-training live HUD indicator bars and coaching hints over MCLOS (9S415) and MITL (Spike missile chase view).
Built on scripts/mockup_kit.py and scripts/mockup_hud.py (R-174, R-4143).

    python scripts/gen-fire-control-missile-training-mockup.py   # -> docs/designs/training/mockups/fire-control-missile-training.svg

SCOPE (R-4151):
  SPECIFIES  M1 & M2 missile extensions in FireControlDebriefController; M3 & M4 self-training indicator bars + coaching strip.
  CONTEXT    dashed / grey, tagged "unchanged": station top bar, debrief frame (T6), existing FireControlUnit / ControlUnit optic HUDs.
  PROPOSAL   layout, colours, and invented sample run numbers.
"""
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
TRUCK = 0xf0d1
ROCKET = 0xf135
GAUGE = 0xf624

W, H_SVG = 1540, 1660
s = Svg(
    W,
    H_SVG,
    "Fire-control guided-missile training -- debrief extensions & self-training HUD  (DESIGN_Fire_Control_Missile_Training)",
    "Full colour = SPECIFIED  |  grey dashed + 'unchanged' = CONTEXT  |  people, ids and numbers are invented examples.",
)
H.bind(s)
H.defs()

# Guidance-mode palette (consistent across map, timeline, F2 chart)
G_SEEK = C.GREEN       # Seeker homing
G_LINE = "#FFD700"     # SACLOS sight line (gold, matches device reticle)
G_STICK = C.VIOLET     # MCLOS / manual stick override
G_LOST = C.RED         # NoLock / sight blocked

IND = {
    "eff": ("Missiles / kill", ROCKET, C.GREEN),
    "hold": ("Guidance hold", FA.CROSSHAIRS, C.TEAL),
    "smooth": ("Steer smoothness", GAUGE, C.VIOLET),
    "win": ("Launch margin", FA.HOURGLASS, C.ORANGE),
    "lock": ("Lock & envelope", FA.LOCK, C.BLUE),
    "econ": ("Ammo economy", FA.SCALE, C.AMBER),
    "nofire": ("No-fire & blast", FA.SHIELD, C.GREY),
    "proc": ("Procedure order", FA.LIST_CHECK, C.VIOLET),
}

TCOL = {
    "T1": C.GREEN,
    "T2": "#FFD700",
    "T3": C.ORANGE,
    "T4": C.VIOLET,
    "T5": C.BLUE,
    "N1": C.GREY,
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
    s.glyph(FA.CROSSHAIRS, x + 8, y + 6, C.TXT, 13)
    s.text(x + 28, y + 18, "HROT - Trainee station", C.TXT, 12.5)
    s.glyph(FA.USER, x + w - 250, y + 7, C.BLUE, 12)
    s.text(x + w - 232, y + 18, "Cpl. Jan Novotny - ATGM Pl.", C.SUB, 12)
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


def pin(cx, cy, ch, col):
    s.raw(f"<circle cx='{cx}' cy='{cy}' r='6.5' fill='#101015' stroke='{col}' stroke-width='1.4'/>")
    s.text(cx, cy + 3, ch, col, 8, "middle", "bold")


def tank_outline(x, y, w, h, col):
    """Side silhouette of an armoured target (hull + turret + gun + roadwheels)."""
    s.rect(x, y + h * 0.42, w * 0.90, h * 0.34, "#2A2A32", stroke=col, rx=3)
    s.rect(x + w * 0.24, y + h * 0.16, w * 0.40, h * 0.28, "#2A2A32", stroke=col, rx=3)
    s.line(x + w * 0.64, y + h * 0.28, x + w * 0.98, y + h * 0.25, col, 2.0)
    for k in range(5):
        s.raw(f"<circle cx='{x + w * (0.12 + k * 0.165)}' cy='{y + h * 0.82}' r='{h * 0.10}' fill='#1A1A20' stroke='{col}'/>")


def hit_mark(x, y, ok=True):
    if ok:
        s.raw(f"<circle cx='{x}' cy='{y}' r='3.5' fill='{C.GREEN}' stroke='#000' stroke-width='0.8'/>")
    else:
        s.line(x - 3.2, y - 3.2, x + 3.2, y + 3.2, C.RED, 1.7)
        s.line(x - 3.2, y + 3.2, x + 3.2, y - 3.2, C.RED, 1.7)


# ==============================================================================
# M1 - F1 DEBRIEF OVERVIEW (MISSILE & COMBINED-ARMS EXTENSION)
# ==============================================================================
x, y = 24, 72
SW, SH = 980, 965
y = head(
    x,
    y,
    "M1 - F1 DEBRIEF EXTENDED -- 2D missile trajectories, envelope arcs, armour-outcome cards, flight-duration timeline",
    "Scope: FireControlDebriefController (same controller as gun courses) showing FM-5 Combined Cabin Qualification (RWS MG + ATGM pod). "
    "Shows 3 missile flights (top-attack F&F, SACLOS line, MITL retarget after cover) + 1 MG engagement + 1 no-fire vehicle.",
    SW,
)
top = screen(x, y, SW, SH)
s.rect(x + 2, top + 2, SW - 4, SH - 30, "none", stroke="#8A8A96", dash="4 3")
s.text(x + SW - 6, top + SH - 32, "station debrief frame (T6) - unchanged", "#8A8A96", 9.5, "end")

# Verdict banner
s.rect(x + 16, top + 12, 224, 56, "#1E3A24", rx=5)
s.glyph(FA.CIRCLE_CHECK, x + 28, top + 26, C.GREEN, 26)
s.text(x + 64, top + 36, "GO", C.GREEN, 20, weight="bold")
s.text(x + 64, top + 55, "4 / 4 armour & soft down, 0 no-fire", C.SUB, 11)
s.text(x + 254, top + 32, "FM-5 Combined Cabin Qual - attempt 2 - Cabin RWS + Spike/TOW pod", C.TXT, 12.5)
s.text(x + 254, top + 52, "Level 5 Guided Qualified - passed - 3 missiles fired (3 kills) + 14 MG rds - 3:48", C.SUB, 11.5)

# Left: Missile + Combined Indicators
s.separator_text(x + 16, top + 84, "Indicators (missile + combined)", x + 356)
rows = [
    ("eff", "1.00 / kill", "<= 1.5", 0.15, 0.85, True),
    ("hold", "1.6 mrad", "<= 2.5", 0.30, 0.65, True),
    ("smooth", "0.86 idx", ">= 0.75", 0.20, 0.86, True),
    ("win", "+2.4 s", ">= +0.5 s", 0.22, 0.78, True),
    ("lock", "100 %", "= 100 %", 0.05, 1.00, True),
    ("econ", "100 %", ">= 90 %", 0.10, 1.00, True),
    ("nofire", "0", "= 0", 0.00, 1.00, True),
    ("proc", "6 / 6", "= 6 / 6", 0.05, 1.00, True),
]
iy = top + 102
for k, v, p, tb, fg, ok in rows:
    name, g, gc = IND[k]
    s.glyph(g, x + 20, iy, gc, 11.5)
    s.text(x + 38, iy + 11, name, C.TXT, 11.5)
    s.rect(x + 152, iy + 2, 66, 10, "#26262E", rx=2)
    s.rect(x + 152, iy + 2, 66 * fg, 10, ramp(tb), rx=2)
    s.text(x + 224, iy + 11, v, C.TXT, 11)
    s.text(x + 334, iy + 11, p, C.NOTE, 10, "end")
    s.glyph(FA.CHECK if ok else FA.XMARK, x + 340, iy, C.GREEN if ok else C.RED, 10)
    iy += 21

s.text(x + 20, iy + 12, "Flight F3 lost seeker on T3 behind B1 (1:54);", C.AMBER, 10)
s.text(x + 20, iy + 25, "recovered in STICK (1.1 s) and retargeted T4.", C.NOTE, 10)
s.text(x + 20, iy + 41, "Soft target T5 engaged with 7.62 MG (ATGM saved).", C.GREEN, 10)

# Right: Range map with 2D flight trajectories & min-range arcs
mx, my, mw, mh = x + 372, top + 84, 592, 336
s.separator_text(mx, my - 2, "The range -- missile flights, envelope arcs & shots", mx + mw)
s.rect(mx, my + 10, mw, mh - 10, "#283322", rx=3, stroke=C.BORDER)
fx, fy = mx + mw / 2, my + mh - 16

# Shaded MinRange (65 m) and TopAttackMin (150 m) dead-zone arcs
s.raw(f"<path d='M {fx - 34} {fy - 6} A 35 35 0 0 1 {fx + 34} {fy - 6} L {fx} {fy} Z' fill='{C.RED}' fill-opacity='0.22'/>")
s.raw(f"<path d='M {fx - 34} {fy - 6} A 35 35 0 0 1 {fx + 34} {fy - 6}' fill='none' stroke='{C.RED}' stroke-dasharray='3 2'/>")
s.text(fx - 38, fy - 10, "min 65m", C.RED, 8.5, "end")

s.raw(f"<path d='M {fx - 66} {fy - 12} A 68 68 0 0 1 {fx + 66} {fy - 12}' fill='none' stroke='{C.AMBER}' stroke-dasharray='3 3'/>")
s.text(fx + 70, fy - 12, "top-atk 150m", C.AMBER, 8.5)

for r, lab in ((115, "500 m"), (195, "1000 m"), (275, "1500 m")):
    s.raw(f"<path d='M {fx - r * 0.96} {fy - r * 0.22} A {r} {r} 0 0 1 {fx + r * 0.96} {fy - r * 0.22}' fill='none' stroke='#4A5A3E' stroke-dasharray='4 4'/>")
    s.text(fx + r * 0.96 - 4, fy - r * 0.22 - 4, lab, "#9AAA8A", 8.5, "end")

# Firing point
s.raw(f"<polygon points='{fx},{fy - 9} {fx + 8},{fy + 5} {fx - 8},{fy + 5}' fill='{C.GREEN}' stroke='#000'/>")
s.text(fx + 11, fy + 4, "cabin-fc", C.GREEN, 9)

# Buildings B1, B2
s.rect(mx + 145, my + 145, 58, 28, "#55555F", stroke="#888")
s.text(mx + 174, my + 163, "B1", "#DDD", 9, "middle")
s.rect(mx + 410, my + 118, 52, 26, "#55555F", stroke="#888")
s.text(mx + 436, my + 135, "B2", "#DDD", 9, "middle")

# Flight 1 -> T1 (Static MBT at 1350 m, F&F Top-Attack, green Seeker path)
t1x, t1y = mx + 470, my + 58
s.raw(f"<path d='M {fx} {fy - 8} Q {fx + 110} {fy - 140}, {t1x} {t1y}' fill='none' stroke='{G_SEEK}' stroke-width='2.2'/>")
badge(t1x + 16, t1y - 4, "T1", TCOL["T1"])
s.text(t1x + 28, t1y, "MBT 1350m (ROOF)", C.GREEN, 8.5)
hit_mark(t1x, t1y, True)

# Flight 2 -> T2 (Crossing APC 25 km/h, SACLOS gold Line path curving with lead)
s.raw(f"<line x1='{mx + 48}' y1='{my + 225}' x2='{mx + 255}' y2='{my + 225}' stroke='{TCOL['T2']}' stroke-width='1.5'/>")
badge(mx + 48, my + 225, "T2", TCOL["T2"])
s.text(mx + 60, my + 217, "APC 25 km/h", TCOL["T2"], 8.5)
t2hx, t2hy = mx + 212, my + 225
s.raw(f"<path d='M {fx} {fy - 8} Q {fx - 40} {fy - 62}, {t2hx} {t2hy}' fill='none' stroke='{G_LINE}' stroke-width='2.2'/>")
hit_mark(t2hx, t2hy, True)

# Flight 3 -> launched at T3 (fleeting behind B1) -> NoLock -> Stick override -> Retarget onto T4 (MBT behind ridge)
# T3 path: visible -> hides behind B1
s.raw(f"<line x1='{mx + 85}' y1='{my + 158}' x2='{mx + 142}' y2='{my + 158}' stroke='{TCOL['T3']}' stroke-width='2'/>")
s.raw(f"<line x1='{mx + 142}' y1='{my + 158}' x2='{mx + 205}' y2='{my + 158}' stroke='{TCOL['T3']}' stroke-width='1.2' stroke-dasharray='2 3'/>")
badge(mx + 78, my + 158, "T3", TCOL["T3"])
s.text(mx + 72, my + 174, "hid behind B1", C.ORANGE, 8.5)

# Flight 3 segments: Seeker -> NoLock -> Stick -> Seeker onto T4
p_l = (fx, fy - 8)
p_lost = (mx + 242, my + 210)
p_stick = (mx + 226, my + 145)
p_relock = (mx + 238, my + 98)
t4x, t4y = mx + 275, my + 48
s.raw(f"<line x1='{p_l[0]}' y1='{p_l[1]}' x2='{p_lost[0]}' y2='{p_lost[1]}' stroke='{G_SEEK}' stroke-width='2.2'/>")
s.raw(f"<line x1='{p_lost[0]}' y1='{p_lost[1]}' x2='{p_stick[0]}' y2='{p_stick[1]}' stroke='{G_LOST}' stroke-width='2.0' stroke-dasharray='4 3'/>")
s.raw(f"<path d='M {p_stick[0]} {p_stick[1]} Q {mx + 218} {my + 118}, {p_relock[0]} {p_relock[1]}' fill='none' stroke='{G_STICK}' stroke-width='2.4'/>")
s.raw(f"<line x1='{p_relock[0]}' y1='{p_relock[1]}' x2='{t4x}' y2='{t4y}' stroke='{G_SEEK}' stroke-width='2.2'/>")
pin(p_lost[0], p_lost[1], "!", G_LOST)
pin(p_stick[0], p_stick[1], "M", G_STICK)
pin(p_relock[0], p_relock[1], "R", C.TEAL)
badge(t4x - 16, t4y, "T4", TCOL["T4"])
s.text(t4x + 8, t4y + 3, "HVT Tank (retargeted)", C.VIOLET, 8.5)
hit_mark(t4x, t4y, True)

# T5 soft pickup at 350 m engaged by MG bursts (blue)
t5x, t5y = fx + 92, fy - 76
badge(t5x - 14, t5y, "T5", TCOL["T5"])
s.text(t5x + 6, t5y + 4, "Pickup (MG)", C.BLUE, 8.5)
hit_mark(t5x + 2, t5y - 8, True)
hit_mark(t5x + 8, t5y - 5, False)
hit_mark(t5x + 5, t5y - 2, True)

# N1 civilian truck (no-fire)
badge(mx + 355, my + 195, "N1", TCOL["N1"])
s.text(mx + 355, my + 212, "civilian (safe)", C.GREY, 8.5, "middle")

# Range map legend
lx, ly = mx + 8, my + mh - 5
s.line(lx, ly - 4, lx + 18, ly - 4, G_SEEK, 2.2)
s.text(lx + 22, ly, "seeker", C.SUB, 9)
s.line(lx + 66, ly - 4, lx + 84, ly - 4, G_LINE, 2.2)
s.text(lx + 88, ly, "SACLOS line", C.SUB, 9)
s.line(lx + 158, ly - 4, lx + 176, ly - 4, G_STICK, 2.2)
s.text(lx + 180, ly, "MCLOS / stick", C.SUB, 9)
s.line(lx + 258, ly - 4, lx + 276, ly - 4, G_LOST, 2.0, dash="4 2")
s.text(lx + 280, ly, "no lock", C.SUB, 9)
s.text(lx + 332, ly, "[!] lost  [M] stick  [R] retarget", C.NOTE, 9)

# Target Cards (6 cards across 948 px)
cy0 = top + 436
s.separator_text(x + 16, cy0, "Targets & weapon engagements -- click a card to inspect flight / bursts (M2)", x + SW - 16)
cards = [
    ("T1", "MBT - 1350 m", "F&F TOP", C.GREEN, "ROOF 760>60mm", "TOF 9.6 s", "K-kill (1 msl)", False),
    ("T2", "APC - 25 km/h", "SACLOS", "#FFD700", "SIDE 800>80mm", "TOF 3.4 s", "K-kill | +2.4s win", False),
    ("T3", "Tank - fleeting", "OCCLUDED", C.ORANGE, "Hid behind B1", "lost T+4.2s", "Diverted -> T4", False),
    ("T4", "Command MBT", "MITL RETARGET", C.VIOLET, "ROOF 700>55mm", "TOF 11.2 s", "Retarget kill", True),
    ("T5", "Soft pickup", "RWS 7.62 MG", C.BLUE, "3 bursts (14 rds)", "TTFH 2.9 s", "Disabled (ATGM saved)", False),
    ("N1", "Civilian truck", "NO-FIRE", C.GREY, "0 hits | clear", "--", "Safe separation", False),
]
cw, ch = 152, 152
for i, (tid, sub, mode, mcol, arm, tof, res, sel) in enumerate(cards):
    cx = x + 16 + i * (cw + 7)
    cy = cy0 + 14
    s.rect(cx, cy, cw, ch, "#1A1A20", rx=4, stroke=C.ACC if sel else C.BORDER, sw=2 if sel else 1)
    badge(cx + 14, cy + 14, tid, TCOL[tid])
    # Mode pill
    mw_p = text_width(mode, 8.5) + 10
    s.rect(cx + cw - mw_p - 6, cy + 5, mw_p, 16, "#101015", rx=3, stroke=mcol, sw=1)
    s.text(cx + cw - mw_p / 2 - 6, cy + 16, mode, mcol, 8.5, "middle", "bold")
    s.text(cx + 8, cy + 36, sub, C.SUB, 10)
    tank_outline(cx + 22, cy + 44, 104, 42, TCOL[tid])
    if tid in ("T1", "T4"):
        # top-attack downward arrow on roof
        s.line(cx + 72, cy + 40, cx + 72, cy + 54, C.GREEN, 1.8)
        hit_mark(cx + 72, cy + 55, True)
    elif tid == "T2":
        hit_mark(cx + 68, cy + 68, True)
    elif tid == "T5":
        hit_mark(cx + 58, cy + 66, True)
        hit_mark(cx + 76, cy + 68, True)
    s.text(cx + 8, cy + 104, arm, C.TXT, 10, weight="bold")
    s.text(cx + 8, cy + 120, tof, C.AMBER, 9.5)
    s.text(cx + 8, cy + 136, res, C.GREEN if tid != "T3" else C.NOTE, 9.5)
    s.glyph(FA.VIDEO, cx + cw - 18, cy + ch - 18, C.TEAL, 11)

# Timeline with horizontal missile flight bars [FiredAt -> ImpactAt]
tx0, ty0, tw = x + 16, top + 612, SW - 32
s.separator_text(tx0, ty0, "Timeline -- exposure windows, missile flight bars [launch -> impact] by guidance state & MG bursts", tx0 + tw)
lanes = ["T1", "T2", "T3", "T4", "T5", "N1"]
vis = {
    "T1": [(0.04, 0.34)],
    "T2": [(0.26, 0.50)],
    "T3": [(0.46, 0.56), (0.76, 0.84)],
    "T4": [(0.54, 0.75)],
    "T5": [(0.74, 0.94)],
    "N1": [(0.15, 0.90)],
}
lx0 = tx0 + 42
lw = tw - 42
for j, tid in enumerate(lanes):
    ly = ty0 + 18 + j * 22
    badge(tx0 + 14, ly + 8, tid, TCOL[tid], 8)
    s.rect(lx0, ly + 1, lw, 15, "#16161B", rx=2)
    for a, b in vis[tid]:
        s.rect(lx0 + lw * a, ly + 1, lw * (b - a), 15, TCOL[tid], rx=2, op=0.25)

# Flight 1 on T1: [0.09 -> 0.21] Seeker -> Roof hit
ly1 = ty0 + 18 + 0 * 22
s.rect(lx0 + lw * 0.09, ly1 + 3, lw * 0.12, 11, G_SEEK, rx=2)
s.text(lx0 + lw * 0.22, ly1 + 12, "F1 Seeker 9.6s -> ROOF HIT", C.GREEN, 9)

# Flight 2 on T2: [0.33 -> 0.41] SACLOS Line -> Side hit (+2.4 s before window end 0.50)
ly2 = ty0 + 18 + 1 * 22
s.rect(lx0 + lw * 0.33, ly2 + 3, lw * 0.08, 11, G_LINE, rx=2)
s.text(lx0 + lw * 0.42, ly2 + 12, "F2 SACLOS 3.4s (+2.4s margin)", "#FFD700", 9)

# Flight 3: launched on T3 [0.51 -> 0.56 Seeker], T3 hides at 0.56 -> [0.56 -> 0.58 NoLock], overrides to Stick & retargets T4 [0.58 -> 0.63 Stick, 0.63 -> 0.69 Seeker]
ly3 = ty0 + 18 + 2 * 22
ly4 = ty0 + 18 + 3 * 22
s.rect(lx0 + lw * 0.51, ly3 + 3, lw * 0.05, 11, G_SEEK, rx=1)
s.rect(lx0 + lw * 0.56, ly3 + 3, lw * 0.025, 11, G_LOST, rx=1)
s.line(lx0 + lw * 0.585, ly3 + 14, lx0 + lw * 0.585, ly4 + 4, G_STICK, 1.5, dash="2 2")
s.rect(lx0 + lw * 0.585, ly4 + 3, lw * 0.05, 11, G_STICK, rx=1)
s.rect(lx0 + lw * 0.635, ly4 + 3, lw * 0.055, 11, G_SEEK, rx=1)
s.text(lx0 + lw * 0.70, ly4 + 12, "F3 Stick -> Retarget T4 -> HIT", C.VIOLET, 9)

# T5 MG bursts
ly5 = ty0 + 18 + 4 * 22
for bt, ok in ((0.79, False), (0.82, True), (0.85, True)):
    s.rect(lx0 + lw * bt - 2, ly5 + 3, 5, 11, C.GREEN if ok else C.RED, rx=1)
s.text(lx0 + lw * 0.87, ly5 + 12, "MG bursts (3)", C.BLUE, 9)

# Procedure & In-Flight Mode Events lane
py = ty0 + 18 + len(lanes) * 22 + 4
s.glyph(FA.LIST_CHECK, tx0 + 7, py + 1, C.VIOLET, 11)
s.rect(lx0, py + 1, lw, 15, "#16161B", rx=2)
proc_pts = [
    (0.01, C.VIOLET),
    (0.03, C.VIOLET),
    (0.07, C.BLUE),
    (0.09, C.GREEN),
    (0.56, C.RED),
    (0.585, G_STICK),
    (0.635, C.TEAL),
    (0.76, C.BLUE),
]
for pt, pcol in proc_pts:
    s.raw(f"<circle cx='{lx0 + lw * pt}' cy='{py + 8.5}' r='3.8' fill='{pcol}'/>")
s.text(lx0 + 18, py + 12, "PWR - TEST - TRACK - FIRE(F1) ... NO LOCK - GUIDE:STICK - RETARGET(T4) - SELECT(MG)", C.SUB, 9)

# Timeline axis + legend
lgy = py + 32
s.text(lx0, lgy, "0:00", C.NOTE, 9)
s.text(lx0 + lw, lgy, "3:48", C.NOTE, 9, "end")
s.rect(lx0 + 70, lgy - 9, 18, 9, G_SEEK, rx=1)
s.text(lx0 + 94, lgy, "seeker flight", C.SUB, 9)
s.rect(lx0 + 175, lgy - 9, 18, 9, G_LINE, rx=1)
s.text(lx0 + 199, lgy, "SACLOS flight", C.SUB, 9)
s.rect(lx0 + 290, lgy - 9, 18, 9, G_STICK, rx=1)
s.text(lx0 + 314, lgy, "MCLOS / stick", C.SUB, 9)
s.rect(lx0 + 402, lgy - 9, 14, 9, G_LOST, rx=1)
s.text(lx0 + 420, lgy, "no lock", C.SUB, 9)
s.rect(lx0 + 478, lgy - 9, 5, 9, C.GREEN, rx=1)
s.text(lx0 + 488, lgy, "MG burst", C.SUB, 9)

btn(x + 16, top + SH - 66, 172, "Repeat - new layout", DICE, C.BLUE)
btn(x + 198, top + SH - 66, 148, "Repeat - same", REPEAT, C.BLUE)
btn(x + 356, top + SH - 66, 144, "Watch replay", FA.VIDEO, C.TEAL)
btn(x + SW - 206, top + SH - 66, 190, "Next: MCLOS Multi-Box", ARROW_R, C.TXT, primary=True)


# ==============================================================================
# M2 - F2 MISSILE FLIGHT & TARGET INSPECTOR
# ==============================================================================
x2, y2 = 1030, 72
PW2, PH2 = 486, 965
y2 = head(
    x2,
    y2,
    "M2 - F2 MISSILE FLIGHT INSPECTOR (card T4 opened)",
    "Scope: opened when clicking a missile-engaged card in F1. Replaces gun burst widgets with arrival aspect, vertical profile, guidance/stick telemetry, and flights table.",
    PW2,
)
s.rect(x2, y2, PW2, PH2, C.BG, stroke=C.BORDER)
s.rect(x2, y2, PW2, 30, C.HDR)
badge(x2 + 16, y2 + 15, "T4", TCOL["T4"])
s.text(x2 + 32, y2 + 20, "Command MBT - 1420 m - Spike-LR (MITL retarget)", C.TXT, 11.5)
s.text(x2 + PW2 - 10, y2 + 20, "< Back", C.INFO, 12, "end")

# 1. Hit & Arrival Aspect (Side + Dive Vector + Armour Penetration)
s.separator_text(x2 + 12, y2 + 44, "1. Arrival aspect & armour penetration", x2 + PW2 - 12)
s.rect(x2 + 12, y2 + 62, PW2 - 24, 138, "#16161B", rx=3, stroke=C.BORDER)
tank_outline(x2 + 130, y2 + 96, 210, 76, TCOL["T4"])
# Incoming 58-deg dive vector onto turret roof
s.line(x2 + 165, y2 + 68, x2 + 218, y2 + 112, G_SEEK, 2.4)
hit_mark(x2 + 218, y2 + 112, True)
s.text(x2 + 148, y2 + 80, "58 deg dive (SEEKER)", G_SEEK, 9.5, "end", "bold")
s.text(x2 + 24, y2 + 188, "Struck: TOP ROOF  |  Tandem 700 mm > 55 mm RHA  |  Catastrophic kill", C.GREEN, 10.5, weight="bold")

# 2. Vertical Flight Profile (Range vs Altitude)
vy0 = y2 + 214
s.separator_text(x2 + 12, vy0, "2. Vertical flight profile (range vs altitude)", x2 + PW2 - 12)
vx, vy, vw, vh = x2 + 42, vy0 + 20, PW2 - 58, 150
s.rect(vx, vy, vw, vh, "#16161B", rx=3, stroke=C.BORDER)
# Ground & ridge / building B1
gy = vy + vh - 18
s.line(vx, gy, vx + vw, gy, "#5C6B4E", 2)
# Building B1 obstacle at ~650 m
b1x = vx + vw * 0.44
s.rect(b1x - 12, gy - 26, 24, 26, "#55555F", stroke="#888")
s.text(b1x, gy - 30, "B1", "#DDD", 8.5, "middle")
# Altitude grid
for alt, frac in (("150 m", 0.16), ("75 m", 0.52), ("0 m", 0.88)):
    ay = vy + vh * frac
    s.line(vx, ay, vx + vw, ay, "#2A2A34", 1, dash="3 3")
    s.text(vx - 5, ay + 3, alt, C.NOTE, 8.5, "end")

# Trajectory in vertical plane: Climb (Seeker) -> NoLock at B1 -> Stick climb over ridge -> Seeker dive onto T4
p0 = (vx + 6, gy - 4)
p1 = (vx + vw * 0.42, vy + vh * 0.36)
p2 = (vx + vw * 0.50, vy + vh * 0.34)
p3 = (vx + vw * 0.68, vy + vh * 0.20)
p4 = (vx + vw * 0.94, gy - 6)
s.raw(f"<path d='M {p0[0]} {p0[1]} Q {vx + vw * 0.20} {vy + vh * 0.38}, {p1[0]} {p1[1]}' fill='none' stroke='{G_SEEK}' stroke-width='2.2'/>")
s.raw(f"<line x1='{p1[0]}' y1='{p1[1]}' x2='{p2[0]}' y2='{p2[1]}' stroke='{G_LOST}' stroke-width='2.0' stroke-dasharray='4 2'/>")
s.raw(f"<path d='M {p2[0]} {p2[1]} Q {vx + vw * 0.58} {vy + vh * 0.18}, {p3[0]} {p3[1]}' fill='none' stroke='{G_STICK}' stroke-width='2.2'/>")
s.raw(f"<path d='M {p3[0]} {p3[1]} Q {vx + vw * 0.84} {vy + vh * 0.22}, {p4[0]} {p4[1]}' fill='none' stroke='{G_SEEK}' stroke-width='2.2'/>")
pin(p1[0], p1[1], "!", G_LOST)
pin(p2[0], p2[1], "M", G_STICK)
pin(p3[0], p3[1], "R", C.TEAL)
hit_mark(p4[0], p4[1], True)
s.text(vx, vy + vh + 13, "0 m (launch)", C.NOTE, 8.5)
s.text(vx + vw * 0.5, vy + vh + 13, "apex 138 m", C.SUB, 8.5, "middle")
s.text(vx + vw, vy + vh + 13, "1420 m (T4)", C.NOTE, 8.5, "end")

# 3. In-Flight Guidance & Stick Telemetry Chart
ty2 = vy + vh + 32
s.separator_text(x2 + 12, ty2, "3. In-flight guidance error (mrad) & stick deflection (-1..+1)", x2 + PW2 - 12)
cx2, cyc, cw2, chh = x2 + 42, ty2 + 20, PW2 - 58, 165
s.rect(cx2, cyc, cw2, chh, "#16161B", rx=3, stroke=C.BORDER)
# State bands across flight time 0..11.2 s
s.rect(cx2, cyc, cw2 * 0.38, chh, G_SEEK, op=0.07)
s.rect(cx2 + cw2 * 0.38, cyc, cw2 * 0.10, chh, G_LOST, op=0.14)
s.rect(cx2 + cw2 * 0.48, cyc, cw2 * 0.24, chh, G_STICK, op=0.10)
s.rect(cx2 + cw2 * 0.72, cyc, cw2 * 0.28, chh, G_SEEK, op=0.07)

s.text(cx2 + cw2 * 0.19, cyc + 13, "SEEKER (T3)", G_SEEK, 8.5, "middle")
s.text(cx2 + cw2 * 0.43, cyc + 13, "LOST", G_LOST, 8.5, "middle")
s.text(cx2 + cw2 * 0.60, cyc + 13, "STICK", G_STICK, 8.5, "middle")
s.text(cx2 + cw2 * 0.86, cyc + 13, "SEEKER (T4)", G_SEEK, 8.5, "middle")

# Pass threshold line (2.5 mrad)
py_pass = cyc + chh * 0.58
s.line(cx2, py_pass, cx2 + cw2, py_pass, C.GREEN, 1, dash="4 3")
s.text(cx2 + cw2 - 4, py_pass - 4, "hold <= 2.5 mrad", C.GREEN, 8.5, "end")

# Error curve (teal) + Stick command curve during manual override (violet)
err_vals = [0.72, 0.75, 0.78, 0.80, 0.76, 0.74, 0.45, 0.32, 0.38, 0.52, 0.64, 0.74, 0.82, 0.88, 0.91]
err_pts = " ".join(f"{cx2 + cw2 * i / (len(err_vals) - 1)},{cyc + chh * v}" for i, v in enumerate(err_vals))
s.raw(f"<polyline points='{err_pts}' fill='none' stroke='{C.TEAL}' stroke-width='1.8'/>")

stick_pts = [
    (0.48, 0.50),
    (0.52, 0.30),
    (0.56, 0.42),
    (0.60, 0.35),
    (0.65, 0.48),
    (0.72, 0.50),
]
st_poly = " ".join(f"{cx2 + cw2 * a},{cyc + chh * b}" for a, b in stick_pts)
s.raw(f"<polyline points='{st_poly}' fill='none' stroke='{G_STICK}' stroke-width='1.8' stroke-dasharray='3 2'/>")
for lbl, fy_l in (("6", 0.22), ("3", 0.55), ("0", 0.90)):
    s.text(cx2 - 5, cyc + chh * fy_l, lbl, C.NOTE, 8.5, "end")
s.text(cx2, cyc + chh + 13, "launch 0.0 s", C.NOTE, 8.5)
s.text(cx2 + cw2 * 0.48, cyc + chh + 13, "recovery 1.1 s (pass <= 2.5 s)", C.AMBER, 8.5, "middle")
s.text(cx2 + cw2, cyc + chh + 13, "impact 11.2 s", C.NOTE, 8.5, "end")

# 4. Flights Table
fy0 = cyc + chh + 30
s.separator_text(x2 + 12, fy0, "4. Missile flights in this run", x2 + PW2 - 12)
s.text(x2 + 16, fy0 + 26, "#", C.NOTE, 9.5)
s.text(x2 + 36, fy0 + 26, "launch", C.NOTE, 9.5)
s.text(x2 + 86, fy0 + 26, "TOF", C.NOTE, 9.5)
s.text(x2 + 132, fy0 + 26, "range", C.NOTE, 9.5)
s.text(x2 + 184, fy0 + 26, "mode / events", C.NOTE, 9.5)
s.text(x2 + 320, fy0 + 26, "outcome", C.NOTE, 9.5)

flights = [
    ("F1", "0:21", "9.6 s", "1350 m", "Seeker (Top)", "T1 Roof K-kill", True, False),
    ("F2", "1:15", "3.4 s", "940 m", "SACLOS (1.6 mrad)", "T2 Side K-kill", True, False),
    ("F3", "1:49", "11.2 s", "1420 m", "Seek->Lost->Stick->Seek", "T4 Roof K-kill", True, True),
]
for idx, (fid, lt, tof, rg, md, outc, ok, cur) in enumerate(flights):
    ry = fy0 + 45 + idx * 22
    if cur:
        s.rect(x2 + 12, ry - 13, PW2 - 24, 19, "#242432", rx=2)
    s.text(x2 + 16, ry, fid, C.TXT, 10, weight="bold" if cur else "normal")
    s.text(x2 + 36, ry, lt, C.TXT, 10)
    s.text(x2 + 86, ry, tof, C.TXT, 10)
    s.text(x2 + 132, ry, rg, C.TXT, 10)
    s.text(x2 + 184, ry, md, C.VIOLET if cur else C.SUB, 9.5)
    s.text(x2 + 320, ry, outc, C.GREEN if ok else C.RED, 9.5)
    s.glyph(FA.VIDEO, x2 + PW2 - 28, ry - 11, C.TEAL, 11)

para(
    x2 + 14,
    fy0 + 118,
    "MCLOS courses replace Seeker bands with continuous Stick X/Y vs bearing offset and show stick-reversal rate (smoothness index 0..1).",
    C.NOTE,
    9.5,
    PW2 - 28,
)

btn(x2 + 12, y2 + PH2 - 44, 176, "Replay sight view", FA.VIDEO, C.TEAL)
btn(x2 + 196, y2 + PH2 - 44, 184, "Replay missile view", ROCKET, C.VIOLET)
btn(x2 + PW2 - 96, y2 + PH2 - 44, 84, "< Back")


# ==============================================================================
# M3 & M4 - SELF-TRAINING LIVE HUD INDICATORS & COACHING OVERLAYS
# ==============================================================================
def hud_indicator_panel(x, y, rows_hud, coaching_txt, coaching_col=C.AMBER):
    """SPECIFIED: top-left PlayerHudLayer indicator bars (hud: true) + CoachingHint banner during self-training."""
    bx, by = x + 14, y + 14
    pw, ph = 242, 18 + len(rows_hud) * 20
    s.rect(bx, by, pw, ph, "#0E1016", rx=4, op=0.84, stroke=C.ACC, sw=1.2)
    s.text(bx + 8, by + 13, "SELF-TRAINING FEEDBACK (hud.own-evaluation)", C.INFO, 8.5, weight="bold")
    ry = by + 20
    for icon, ic, label, val_txt, fill, r_t in rows_hud:
        s.glyph(icon, bx + 8, ry + 1, ic, 10)
        s.text(bx + 24, ry + 10, label, C.TXT, 10)
        s.rect(bx + 122, ry + 2, 54, 8, "#26262E", rx=2)
        s.rect(bx + 122, ry + 2, 54 * fill, 8, ramp(r_t), rx=2)
        s.text(bx + pw - 7, ry + 10, val_txt, C.TXT, 9.5, "end", "bold")
        ry += 19

    # Coaching strip (top-centre, hud.coaching)
    cw_b = text_width(coaching_txt, 10.5) + 34
    cx_b = x + H.PW / 2 - cw_b / 2
    cy_b = y + 14
    s.rect(cx_b, cy_b, cw_b, 22, "#14120A", rx=4, op=0.88, stroke=coaching_col, sw=1.3)
    s.glyph(FA.INFO, cx_b + 8, cy_b + 5, coaching_col, 11)
    s.text(cx_b + 24, cy_b + 15, coaching_txt, coaching_col, 10.5, weight="bold")


hy0 = 1135
s.line(24, hy0 - 16, W - 24, hy0 - 16, C.SEP, 1)

# M3: MCLOS 9S415 Self-Training HUD
mx3, my3 = 24, hy0
my3_top = head(
    mx3,
    my3,
    "M3 - SELF-TRAINING HUD OVER MCLOS (9S415 control box, course FM-1)",
    "SPECIFIES the top-left PlayerHud indicator bars (hud: true) and top-centre CoachingHint banner; "
    "the 9S415 optic, reticle, launcher lamps and stick gauge are existing device HUD context (unchanged).",
    720,
)
H.scene(mx3, my3_top, 2.0, target="tank", at=(18, -4))
H.optic(mx3, my3_top)
H.reticle(mx3, my3_top, mil_px=3.5)
# Missile flare in sight
s.raw(f"<circle cx='{mx3 + H.PW / 2 - 22}' cy='{my3_top + H.PH / 2 + 12}' r='5' fill='#FF9E2C' opacity='0.75'/>")
s.raw(f"<circle cx='{mx3 + H.PW / 2 - 22}' cy='{my3_top + H.PH / 2 + 12}' r='2.2' fill='#FFF6D0'/>")
# Context box around existing device HUD elements
H.status(mx3, my3_top + 96, "9S415 BOX", "GUIDING", [("FLIGHT", "T+ 5.2 s", "#FFD700"), ("MISSILES", "2 / 3", C.GREEN)])
# Stick gauge (bottom-left context)
gx, gy = mx3 + 42, my3_top + H.PH - 88
s.rect(gx, gy, 54, 54, "#000", rx=3, op=0.65, stroke="#8A8A96")
s.line(gx + 27, gy + 4, gx + 27, gy + 50, "#555", 1)
s.line(gx + 4, gy + 27, gx + 50, gy + 27, "#555", 1)
s.raw(f"<circle cx='{gx + 41}' cy='{gy + 19}' r='4.5' fill='{G_STICK}'/>")
H.ht(gx + 62, gy + 32, "STICK X +0.52  Y +0.28", "#C8C8D0", 10)
H.chips(mx3, my3_top, [("POWER", "on"), ("SELECT", "off"), ("ARM", "on"), ("FIRE", "off"), ("VIEW", "ready")])
ctx(mx3 + 34, my3_top + 132, 165, 195, "unchanged - 9S415 HUD")

hud_indicator_panel(
    mx3,
    my3_top,
    [
        (GAUGE, C.VIOLET, "Steer smooth", "0.58 !", 0.58, 0.72),
        (FA.CROSSHAIRS, C.TEAL, "Closure err", "4.2 mrad", 0.45, 0.55),
        (ROCKET, C.GREEN, "Missiles/kill", "1.0", 0.90, 0.10),
        (FA.LIST_CHECK, C.VIOLET, "Procedure", "4 / 4", 1.00, 0.05),
    ],
    "Over-correcting yaw -- return stick to neutral after turn",
    C.AMBER,
)

# M4: MITL Spike-LR Self-Training HUD in Missile Chase View
mx4, my4 = 800, hy0
my4_top = head(
    mx4,
    my4,
    "M4 - SELF-TRAINING HUD OVER MITL SEEKER VIEW (Spike-LR, course FM-4)",
    "SPECIFIES live Launch-Margin, Recovery-Time, and Economy bars + actionable CoachingHint when seeker loses lock behind cover. "
    "Hidden automatically in Rehearsal / Qualification runs (hud: true in training mode only).",
    710,
)
H.scene(mx4, my4_top, 1.3, target="wall", at=(-12, 8), second=("tank", 92, -16))
H.brackets(mx4, my4_top)
# Seeker dashed ring & LOST red box (context from panel 29)
cx4, cy4 = mx4 + H.PW / 2, my4_top + H.PH / 2
s.raw(f"<circle cx='{cx4}' cy='{cy4}' r='68' fill='none' stroke='#C8C8D0' stroke-width='1.2' stroke-dasharray='5 4'/>")
s.rect(cx4 - 28, cy4 - 10, 32, 22, "none", stroke=C.RED, sw=1.8, dash="4 2")
H.ht(cx4 - 12, cy4 - 14, "LOST (B1)", C.RED, 9.5, "middle", "bold")
# Candidate tank B visible to right
s.rect(cx4 + 74, cy4 - 25, 36, 18, "none", stroke=C.TEAL, sw=1.2, dash="2 2")
H.ht(cx4 + 92, cy4 - 29, "T4", C.TEAL, 9.5, "middle", "bold")

H.lamp(mx4, my4_top + 18, True, "NO LOCK", C.AMBER)
H.view_label(mx4, my4_top + 18, "MISSILE (1x)", "chase seeker camera")
H.status(mx4, my4_top + 96, "LOCK MISSILE UNIT", "GUIDING", [("GUIDE", "SEEKER -> STICK", C.AMBER), ("TOF", "T+ 4.6 s", "#FFD700")])
H.chips(mx4, my4_top, [("POWER", "on"), ("ARM", "on"), ("FIRE", "off"), ("ZOOM", "ready"), ("TRACK", "ready"), ("VIEW", "on")])
ctx(mx4 + 34, my4_top + 132, 195, 115, "unchanged - CLU HUD (panel 29)")

hud_indicator_panel(
    mx4,
    my4_top,
    [
        (FA.HOURGLASS, C.ORANGE, "Win margin", "-1.8 s X", 0.25, 0.90),
        (STOPWATCH, C.AMBER, "Recovery", "0.9 s", 0.82, 0.20),
        (FA.LOCK, C.BLUE, "Envelope", "100 %", 1.00, 0.05),
        (FA.SCALE, C.AMBER, "Economy", "100 %", 1.00, 0.05),
    ],
    "Lock lost behind B1 -- press [G] STICK to steer over or [T] TRACK on T4",
    C.RED,
)

# Footer specification summary
fy_bot = my4_top + H.PH + 24
s.text(24, fy_bot, "SPECIFIES", C.GREEN, 10.5, weight="bold")
para(
    94,
    fy_bot,
    "1) F1 Range Map: 2D missile trajectories coloured by GuidedFlightState (Seeker / Line / Stick / NoLock), event pins (!, M, R), and MinRange / TopAttackMin arcs. "
    "2) F1 Target Cards & Timeline: guidance mode badge, TOF, struck armour face vs penetration, and horizontal flight bars [FiredAt..ImpactAt] overlaid on exposure windows. "
    "3) F2 Flight Inspector: arrival dive/aspect diagram, Range-vs-Altitude profile, Guidance/Stick telemetry chart, Flights table + Sight/Missile replay buttons. "
    "4) M3/M4 Self-Training HUD: top-left live indicator bars (SteerSmoothness, GuidanceHold, LaunchWindowMargin, MidFlightRecovery, AmmoEconomy) + CoachingHint banner.",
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
        "fire-control-missile-training.svg",
    )
    s.save(out)
    print(os.path.abspath(out))
    if len(sys.argv) > 1:
        render(out, sys.argv[1], W, H_SVG)
