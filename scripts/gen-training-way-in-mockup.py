#!/usr/bin/env python3
"""Mockup for CE-3566 (DESIGN_Training_Data_And_Rules §49 DM-1 / DM-2) — THE WAY IN FOR A TESTER.
Built on scripts/mockup_kit.py (the ImGui house style; icons are FontAwesome glyphs in the colour of their meaning — R-4139).

    python3 scripts/gen-training-way-in-mockup.py   # -> docs/designs/training/mockups/training-way-in.svg

SCOPE (R-4151):
  SPECIFIES  (left)  the ONE new Start-surface action "Training management…" right after Self-training… (the people icon in blue, its tooltip with the URL, its greyed state);
             (right) the ONE new T1 line: the dev accounts and their PIN, bottom centre on "Close the station"'s line (the info icon in blue, the text in the secondary colour).
  CONTEXT    grey dashed + "unchanged": every other part of the Start surface (as training-start-self-training.svg) and of T1 (as training-rack-pick.svg).
  PROPOSAL   the wording.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA

FOLDER = 0xf07c; PLUS = 0xf067; FLAG = 0xf024; CLOCK_BACK = 0xf1da; CLOSE = 0xf2f5; XM = 0xf00d; INFO = 0xf05a; ID_CARD = 0xf2c2; KEY = 0xf084; SIGN_OUT = 0xf08b

W, H = 1800, 600
s = Svg(W, H, "Start surface + T1 — THE WAY IN FOR A TESTER (CE-3566; training §49 DM-1 / DM-2)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT (the real Start surface and T1).")


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def action(x, y, w, label, g, gc, dim=False, sel=False):
    s.rect(x, y, w, 22, C.BTNSEL if sel else C.BTN, rx=2, op=0.55 if dim else 1)
    s.glyph(g, x + 8, y + 5, gc, 11, op=0.5 if dim else 1)
    s.text(x + 26, y + 15.5, label, C.SUB if dim else C.TXT, 12)


# ── left: the Start surface's action column ──────────────────────────────────────────────────────────────────
x, y = 30, 70
s.text(x, y, "DM-2 · the Start surface with TRAINING MANAGEMENT… (also File ▸ Training management…, in every state)", "#E8E8EE", 13.5, weight="bold")
s.text(x, y + 18, "Scope: the one new button and its tooltip. Everything else is the real Start surface, unchanged.", C.NOTE, 11)
px, py, pw, ph = x, y + 34, 690, 330
s.rect(px, py, pw, ph, "#101010", rx=8, op=0.92)
s.text(px + pw / 2, py + 30, "HROT", C.TXT, 20, "middle")
ax, ay, aw = px + 28, py + 48, 190
ctx(ax - 6, ay - 6, aw + 12, 133, "unchanged")
action(ax, ay, aw, "Open scenario…", FOLDER, C.BLUE)
action(ax, ay + 27, aw, "New scenario…", PLUS, C.GREY)
action(ax, ay + 54, aw, "Load checkpoint…", FLAG, C.GREY)
action(ax, ay + 81, aw, "Open recording…", CLOCK_BACK, C.GREY)
action(ax, ay + 108, aw, "Self-training…", FA.PERSON_RIFLE, C.BLUE, sel=True)
# ⭐ the NEW button
action(ax, ay + 135, aw, "Training management…", FA.USERS, C.BLUE, sel=True)
s.rect(ax - 3, ay + 132, aw + 6, 28, "none", stroke=C.GREEN, rx=3, sw=1.5)
s.rect(ax - 6, ay + 165, aw + 12, 85, "none", stroke="#8A8A96", dash="4 3"); s.text(ax + aw + 6, ay + 262, "unchanged", "#8A8A96", 9.5, "end")
action(ax, ay + 168, aw, "Close", CLOSE, C.TXT, sel=True)
action(ax, ay + 195, aw, "Exit", XM, C.TXT, sel=True)
action(ax, ay + 222, aw, "About", INFO, C.TXT, sel=True)
tx, ty = ax + aw + 14, ay + 132
s.rect(tx, ty, 330, 44, "#202024", stroke=C.BORDER, rx=3)
s.text(tx + 8, ty + 17, "Open the training web app at http://localhost:8180/", C.TXT, 11.5)
s.text(tx + 8, ty + 34, "starts the training backend if it is not running", C.SUB, 10.5)
gy = ty + 60
s.rect(tx, gy, 330, 30, "#202024", stroke=C.BORDER, rx=3)
s.glyph(FA.WARNING, tx + 8, gy + 9, C.AMBER, 11); s.text(tx + 26, gy + 20, "greyed: publishing the web app, first time — about a minute", C.TXT, 10.5)
s.text(x, y + 390, "SPECIFIES", C.GREEN, 10.5, weight="bold")
s.text(x + 66, y + 390, "after Self-training… · the people icon in blue · the tooltip names the URL · click ⇒ the backend starts", C.SUB, 11)
s.text(x + 66, y + 406, "(8180, or HROT_TRAINING_HTTP_PORT) and the browser opens · greyed with its reason · NOT run-gated", C.SUB, 11)

# ── right: T1 with the dev-account hint ──────────────────────────────────────────────────────────────────────
x = 760
s.text(x, y, "DM-1 · T1 (log in) with the DEV ACCOUNTS line", "#E8E8EE", 13.5, weight="bold")
s.text(x, y + 18, "Scope: the one new line. The page is the real T1, unchanged; the line shows only while the roster has dev trainees.", C.NOTE, 11)
px, py, pw, ph = x, y + 34, 1000, 330
s.rect(px, py, pw, ph, "#16161A", rx=4)
s.rect(px, py, pw, 24, "#202024")
s.glyph(FA.PERSON_RIFLE, px + 8, py + 6, C.TXT, 11); s.text(px + 26, py + 16, "HROT · Trainee station", C.TXT, 11.5)
cx = px + pw / 2
ctx(cx - 160, py + 36, 320, 196, "unchanged")
s.glyph(FA.PERSON_RIFLE, cx - 14, py + 46, C.BLUE, 28)
s.text(cx, py + 98, "Self-training", C.TXT, 16, "middle")
s.text(cx, py + 116, "Log in with your military id and PIN", C.SUB, 10.5, "middle")
fx = cx - 140
s.glyph(ID_CARD, fx, py + 128, C.BLUE, 11); s.text(fx + 18, py + 138, "Military id", C.TXT, 11)
s.rect(fx, py + 144, 280, 22, "#2A2A30", rx=2)
s.glyph(KEY, fx, py + 172, C.AMBER, 11); s.text(fx + 18, py + 182, "PIN", C.TXT, 11)
s.rect(fx, py + 188, 280, 22, "#2A2A30", rx=2)
s.rect(fx, py + 214, 280, 14, C.BLUE, rx=2, op=0.0)
s.rect(fx, py + 216, 280, 12, "none")
ctx(px + 8, py + ph - 42, 186, 34, "unchanged")
s.rect(px + 14, py + ph - 46 + 10, 170, 28, C.BTN, rx=2)
s.glyph(SIGN_OUT, px + 26, py + ph - 36 + 8, C.GREY, 11); s.text(px + 46, py + ph - 36 + 18, "Close the station", C.TXT, 11.5)
# ⭐ the NEW line — bottom centre, on Close the station's line
hint = "Development accounts: DEMO-001 · DEMO-002 · DEV-001 · DEV-002 — PIN 000000"
hy = py + ph - 36 + 18
s.glyph(INFO, cx - 232, hy - 10, C.BLUE, 11)
s.text(cx + 10, hy, hint, C.SUB, 11, "middle")
s.rect(cx - 228, hy - 14, 470, 20, "none", stroke=C.GREEN, rx=3, sw=1.5)
s.text(x, y + 390, "SPECIFIES", C.GREEN, 10.5, weight="bold")
s.text(x + 66, y + 390, "bottom centre, on Close the station's line (the form never moves) · the info icon in blue, the text in the secondary colour", C.SUB, 11)
s.text(x + 66, y + 406, "the ACTIVE, unlocked dev trainees by military id, then the dev PIN · absent when the roster has none (a real roster never prints)", C.SUB, 11)

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "designs", "training", "mockups", "training-way-in.svg")
s.save(OUT)
print(os.path.normpath(OUT))
