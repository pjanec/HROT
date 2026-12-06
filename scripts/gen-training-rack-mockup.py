#!/usr/bin/env python3
"""Mockup for docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md §19a.3 — the RACK PICK of the self-training log-in (T1b) and the briefing's
weapon line (T4), DESIGN_Training_Stations_And_Equipment.md:63 ("the T1 screen: PIN + pick the replica from the station's rack").
Built on scripts/mockup_kit.py (the ImGui house style; icons are FontAwesome glyphs in the colour of their meaning — R-4139).

    python3 scripts/gen-training-rack-mockup.py   # -> docs/designs/training/mockups/training-rack-pick.svg

SCOPE (R-4151):
  SPECIFIES  T1b the rack list under the PIN (one row per replica of the station's rack: tick · kind icon · name · id; none ticked by default) ·
             T4 the "Your weapon" line in its two states (a picked replica / none ⇒ the crosshair).
  CONTEXT    grey dashed + "unchanged": the rest of T1 (id, PIN, Log in, the error box) and the rest of T4 (title, indicators, rules, Start).
  PROPOSAL   wording; the trainee and the replica names are the repo's dev examples (desk-01's rack).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA

ID_CARD = 0xf2c2; KEY = 0xf084; ARROW_R = 0xf061; PISTOL = 0xe19b; PLAY = 0xf04b

W, H = 1460, 680
s = Svg(W, H, "Trainee station — the RACK PICK at log-in (T1b) and the weapon line (T4)  (trainee §19a.3; stations design :63, §10.3)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · desk-01's rack from training/stations.json, names from equipment/replicas.json.")

# the kind → icon and colour (ONE table in the code: IndicatorIcons, extended by the kinds)
KIND = {"rifle": (FA.PERSON_RIFLE, C.RED), "pistol": (PISTOL, C.ORANGE), "binoculars": (FA.BINOCULARS, C.TEAL)}
RACK = [("binoculars", "Binoculars (virtual)", "B-V01"), ("binoculars", "Binoculars 2 (virtual, preset 10x)", "B-V02"),
        ("binoculars", "Binoculars 3 (virtual, preset 10x)", "B-V03"), ("rifle", "Rifle (virtual)", "R-V01"), ("pistol", "Pistol (virtual)", "R-V02")]


def ctx(x, y, w, h, tag):
    s.rect(x, y, w, h, "none", stroke="#8A8A96", dash="4 3")
    s.text(x + w - 3, y - 3, tag, "#8A8A96", 9.5, "end")


def screen(x, y, w, h):
    s.rect(x, y, w, h, C.BG, stroke=C.BORDER)
    s.rect(x, y, w, 26, C.TITLE)
    s.glyph(FA.PERSON_RIFLE, x + 8, y + 6, C.TXT, 13); s.text(x + 28, y + 18, "HROT · Trainee station", C.TXT, 12.5)
    return y + 26


# ── T1b · log in + the rack ────────────────────────────────────────────────────────────────────────────────
x, y, SW, SH = 30, 70, 680, 520
s.text(x, y, "T1b · LOG IN — military id + PIN + WHAT YOU HOLD (the station's rack)", "#E8E8EE", 13.5, weight="bold")
s.text(x, y + 18, "Scope: the rack list under the PIN, only. Everything above it is T1 as built (CE-4754), unchanged.", C.NOTE, 11)
top = screen(x, y + 30, SW, SH)
cx = x + SW / 2; fx = cx - 160
ctx(fx - 10, top + 14, 340, 196, "unchanged (T1)")
s.glyph(FA.PERSON_RIFLE, cx - 16, top + 24, C.BLUE, 32)
s.text(cx, top + 82, "Self-training", C.TXT, 18, "middle")
s.glyph(ID_CARD, fx, top + 98, C.BLUE, 13); s.text(fx + 20, top + 110, "Military id", C.TXT, 12.5)
s.field(fx, top + 118, 320, "DEV-001")
s.glyph(KEY, fx, top + 150, C.AMBER, 13); s.text(fx + 20, top + 162, "PIN", C.TXT, 12.5)
s.field(fx, top + 170, 320, "• • • • • •")
# the rack
ry = top + 228
s.text(fx, ry, "What you hold — desk-01's rack", C.TXT, 12.5); s.text(fx + 320, ry + 14, "tick what is in your hands", C.SUB, 10.5, "end")
s.line(fx, ry + 20, fx + 320, ry + 20)
ry += 28
for i, (kind, name, rid) in enumerate(RACK):
    g, gc = KIND[kind]; on = rid == "R-V01"
    if on: s.rect(fx - 4, ry - 2, 328, 26, C.BTNSEL, rx=3, op=0.35)
    s.checkbox(fx, ry + 2, on)
    s.glyph(g, fx + 28, ry + 5, gc, 13)
    s.text(fx + 50, ry + 17, name, C.TXT, 12)
    s.text(fx + 320, ry + 17, rid, C.SUB, 11, "end")
    ry += 28
s.rect(fx, ry + 10, 320, 30, C.BTNSEL, rx=4); s.glyph(ARROW_R, cx - 34, ry + 18, C.TXT, 13); s.text(cx - 14, ry + 30, "Log in", C.TXT, 13)
s.text(fx, ry + 62, "None ticked ⇒ you hold no device; the briefing (T4) warns.", C.NOTE, 11)
# ⭐ CE-4814 (§19a.5 ST-6) — the way back: close the station, back to the editor's Start surface
s.rect(x + 14, top + SH - 46, 170, 28, C.BTN, rx=4); s.glyph(0xf2f5, x + 26, top + SH - 39, C.GREY, 12); s.text(x + 46, top + SH - 27, "Close the station", C.TXT, 12.5)
s.rect(x + 11, top + SH - 49, 176, 34, "none", stroke=C.GREEN, rx=5, sw=1.5)
s.text(x + 196, top + SH - 27, "⇒ back to the Start screen (the editor)", C.NOTE, 11)
ly = y + 30 + SH + 22
s.text(x, ly, "SPECIFIES", C.GREEN, 10.5, weight="bold")
s.text(x + 66, ly, "one row per rack replica: tick · kind icon in its colour · name · id · none ticked by default · Log in sends the ticked ids · Close the station (bottom-left) ⇒ the Start screen", C.SUB, 11)
s.text(x, ly + 16, "⭐ The ticks are kept for the session: every Start's self check-in carries them (TrainingFlow, CheckInMode.SelfTraining).", C.NOTE, 10.5)

# ── T4 · the weapon line ───────────────────────────────────────────────────────────────────────────────────
x, y = 750, 70
s.text(x, y, "T4 · BRIEFING — the \"Your weapon\" line, its two states", "#E8E8EE", 13.5, weight="bold")
s.text(x, y + 18, "Scope: the one line under Rules. The rest of T4 is as built, unchanged.", C.NOTE, 11)
for k, (picked, label) in enumerate([(True, "a replica ticked at log-in"), (False, "nothing ticked")]):
    top = screen(x, y + 30 + k * 250, SW, 220)
    ctx(x + 14, top + 12, SW - 28, 96, "unchanged (T4)")
    s.text(x + 24, top + 34, "M-2 · Known distance, 100 m", C.TXT, 15)
    s.text(x + 24, top + 58, "Rules", C.TXT, 12.5)
    s.text(x + 24, top + 80, "10 rounds · no time limit · safety on until the range is clear", C.SUB, 11.5)
    if picked:
        s.glyph(FA.PERSON_RIFLE, x + 24, top + 120, C.RED, 13)
        s.text(x + 44, top + 132, "Your weapon: Rifle (virtual) · R-V01", C.TXT, 12)
        s.text(x + 44, top + 150, "not connected yet ⇒ the crosshair aims it until the replica is heard", C.NOTE, 10.5)
    else:
        s.glyph(FA.WARNING, x + 24, top + 120, C.AMBER, 13)
        s.text(x + 44, top + 132, "Your weapon: none — tick it on the log-in screen", C.TXT, 12)
        s.text(x + 44, top + 150, "log out and back in to pick a replica from the rack", C.NOTE, 10.5)
    s.rect(x + SW - 150, top + 172, 130, 30, C.BTNSEL, rx=4); s.glyph(PLAY, x + SW - 118, top + 180, C.TXT, 13); s.text(x + SW - 98, top + 192, "Start", C.TXT, 13)
    s.text(x + 24, top + 196, "state: " + label, C.SUB, 10.5)
s.text(x, y + 30 + 2 * 250 + 4, "SPECIFIES", C.GREEN, 10.5, weight="bold")
s.text(x + 66, y + 30 + 2 * 250 + 4, "the picked replica's kind icon · name · id (+ the crosshair fallback note), or a NONE warning", C.SUB, 11)

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "designs", "training", "mockups", "training-rack-pick.svg")
s.save(OUT)
print(os.path.normpath(OUT))
