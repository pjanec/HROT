#!/usr/bin/env python3
"""Mockup for CE-4814 S-1 (trainee design T-28 / §19a.5) — START SELF-TRAINING from the editor's idle Start surface.
Built on scripts/mockup_kit.py (the ImGui house style; icons are FontAwesome glyphs in the colour of their meaning — R-4139).

    python3 scripts/gen-training-start-mockup.py   # -> docs/designs/training/mockups/training-start-self-training.svg

SCOPE (R-4151):
  SPECIFIES  the ONE new action button "Self-training…" in the Start surface's action column (its icon, place, tooltip, and its greyed state).
  CONTEXT    grey dashed + "unchanged": every other part of the Start surface, redrawn from the MEASURED frame of the real editor
             (Hrot.Editor.Tests TheStartScreenOnTheRealEditorTests, u1-start-real-editor-x1.0.png, 2026-12-02): the title, the other actions, Recent.
  PROPOSAL   the wording; the desk is desk-01 of training/stations.json.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA

FOLDER = 0xf07c; PLUS = 0xf067; FLAG = 0xf024; CLOCK_BACK = 0xf1da; CLOSE = 0xf2f5; XM = 0xf00d; INFO = 0xf05a; DOT = 0xf111; PEN = 0xf304; PLAY = 0xf04b

W, H = 1460, 560
s = Svg(W, H, "Editor ▸ Start surface — START SELF-TRAINING (CE-4814 S-1; trainee T-28 / §19a.5)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT, redrawn from the measured frame of the real editor.")


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def action(x, y, w, label, g, gc, dim=False, sel=False):
    s.rect(x, y, w, 22, C.BTNSEL if sel else C.BTN, rx=2, op=0.55 if dim else 1)
    s.glyph(g, x + 8, y + 5, gc, 11, op=0.5 if dim else 1)
    s.text(x + 26, y + 15.5, label, C.SUB if dim else C.TXT, 12)


def surface(x, y, state):
    """One Start surface panel (the band and its two columns); state: 'on' | 'off'."""
    pw, ph = 690, 290
    s.rect(x, y, pw, ph, "#101010", rx=8, op=0.92)
    s.text(x + pw / 2, y + 30, "HROT", C.TXT, 20, "middle")
    ax, ay, aw = x + 28, y + 48, 160
    ctx(ax - 6, ay - 6, aw + 12, 106, "unchanged")
    action(ax, ay, aw, "Open scenario…", FOLDER, C.BLUE)
    action(ax, ay + 27, aw, "New scenario…", PLUS, C.GREY)
    action(ax, ay + 54, aw, "Load checkpoint…", FLAG, C.GREY)
    action(ax, ay + 81, aw, "Open recording…", CLOCK_BACK, C.GREY)
    # ⭐ the NEW button
    on = state == "on"
    action(ax, ay + 108, aw, "Self-training…", FA.PERSON_RIFLE, C.BLUE if on else C.GREY, dim=not on, sel=on)
    s.rect(ax - 3, ay + 105, aw + 6, 28, "none", stroke=C.GREEN, rx=3, sw=1.5)
    s.rect(ax - 6, ay + 135, aw + 12, 85, "none", stroke="#8A8A96", dash="4 3"); s.text(ax + aw + 6, ay + 232, "unchanged", "#8A8A96", 9.5, "end")
    action(ax, ay + 138, aw, "Close", CLOSE, C.TXT, sel=True)
    action(ax, ay + 165, aw, "Exit", XM, C.TXT, sel=True)
    action(ax, ay + 192, aw, "About", INFO, C.TXT, sel=True)
    # Recent (context)
    rx, ry = x + 210, y + 48
    ctx(rx - 6, ry - 6, 462, 160, "unchanged")
    s.text(rx, ry + 8, "Recent  -  Live · Edit (author seat only) · AAR of the latest run", C.SUB, 11)
    for k, (nm, sub) in enumerate([("Night attack", "Live · just now · exercise 3"), ("Bridgehead", "edited yesterday · never run")]):
        yy = ry + 20 + k * 56
        s.rect(rx, yy, 450, 44, "#2A2A30", rx=4)
        s.text(rx + 12, yy + 18, nm, C.TXT, 12); s.text(rx + 12, yy + 34, sub, C.SUB, 10.5)
        for j, (lab, g, gc) in enumerate([("Live", DOT, C.RED), ("Edit", PEN, C.AMBER), ("AAR", PLAY, C.BLUE)]):
            bx = rx + 280 + j * 56
            s.rect(bx, yy + 11, 52, 22, C.BTN, rx=2); s.glyph(g, bx + 6, yy + 16, gc, 11); s.text(bx + 22, yy + 26, lab, C.TXT, 11.5)
    return ax, ay + 108


# ── left: enabled, with its tooltip ──────────────────────────────────────────────────────────────────────────
x, y = 30, 70
s.text(x, y, "S-1 · the Start surface with SELF-TRAINING… (a training host exists)", "#E8E8EE", 13.5, weight="bold")
s.text(x, y + 18, "Scope: the one new button and its tooltip. Everything else is the real Start surface, unchanged.", C.NOTE, 11)
bx, by = surface(x, y + 34, "on")
tx, ty = bx + 168, by + 2
s.rect(tx, ty, 300, 44, "#202024", stroke=C.BORDER, rx=3)
s.text(tx + 8, ty + 17, "Start a self-training at desk-01", C.TXT, 11.5)
s.text(tx + 8, ty + 34, "Training room — desk 1 (training/stations.json)", C.SUB, 10.5)
s.text(x, y + 350, "SPECIFIES", C.GREEN, 10.5, weight="bold")
s.text(x + 66, y + 350, "after Open recording… · the person-rifle icon in blue (as T1) · tooltip names the desk · click ⇒ the station's log-in page (T1b)", C.SUB, 11)
s.text(x, y + 368, "⭐ The desk: the self-training desk whose node is this editor's, else the first one (desk-01). No chooser.", C.NOTE, 10.5)

# ── right: greyed, with its reason ───────────────────────────────────────────────────────────────────────────
x = 750
s.text(x, y, "S-1 · greyed — no training host on this editor", "#E8E8EE", 13.5, weight="bold")
s.text(x, y + 18, "Scope: the disabled state only (the reason in the tooltip, as Load / New scenario… do).", C.NOTE, 11)
bx, by = surface(x, y + 34, "off")
tx, ty = bx + 168, by + 2
s.rect(tx, ty, 300, 30, "#202024", stroke=C.BORDER, rx=3)
s.glyph(FA.WARNING, tx + 8, ty + 9, C.AMBER, 11); s.text(tx + 26, ty + 20, "no training host (no NAS training store)", C.TXT, 11)
s.text(x, y + 350, "SPECIFIES", C.GREEN, 10.5, weight="bold")
s.text(x + 66, y + 350, "greyed, plain label, the reason in the tooltip", C.SUB, 11)

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "designs", "training", "mockups", "training-start-self-training.svg")
s.save(OUT)
print(os.path.normpath(OUT))
