#!/usr/bin/env python3
"""Mockup of the Scenario tab's TRAINING COURSE section (DESIGN_Training_Data_And_Rules.md §51, CE-13208 walk).
Scope: ONLY the new section between the weather rows and Parameters; everything above and below is drawn for context and unchanged.
    python3 scripts/gen-training-course-editor-mockup.py
"""
import os
from mockup_kit import Svg, C, FA

CAP = 0xf19d  # GraduationCap
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
W, H = 1120, 666
s = Svg(W, H, "Scenario tab - Training course (new section)", "Only the Training course section is new. Grey rows are the existing Scenario tab, unchanged.")


def panel(x, title, on, status, sok):
    s.text(x, 70, title, C.SUB, 12)
    s.window(x, 80, 520, 556, "Details", None)
    y = 106
    s.tabs(x + 4, y, 512, [("Scenario", FA.EARTH, C.BLUE)])
    y += 30
    s.text(x + 10, y + 12, "... Scenario time, Terrain, Drones, weather, wind, clouds (unchanged)", C.NOTE, 11.5)
    y += 24
    s.header(x + 6, y, 508, "Training course", CAP, C.BLUE, True)
    y += 27
    lx, cx, cw = x + 16, x + 150, 250
    s.checkbox(cx, y, on); s.text(lx, y + 14, "Training course")
    y += 24
    if on:
        for label, ctl, val in [("Area", "combo", "marksmanship"), ("Level", "field", "1"), ("Kind", "combo", "rehearsal"), ("Time limit", "field", "1800 s")]:
            s.text(lx, y + 14, label)
            getattr(s, ctl)(cx, y, cw, val); y += 24
        s.separator_text(lx, y, "Trainee", x + 500); y += 24
        s.text(lx, y + 14, "Role"); s.combo(cx, y, cw, "Trainee"); y += 24
        s.text(lx + 16, y + 14, "Role name"); s.field(cx, y, cw, "Trainee"); y += 24
        s.text(lx + 16, y + 14, "Person"); s.combo(cx, y, cw, "Rifleman"); y += 24
        # CE-13216: up to three extra kits (a name and a person), then "+ Add kit"
        s.text(lx + 16, y + 14, "Kit 1"); s.field(cx, y, 96, "Grenadier"); s.combo(cx + 104, y, cw - 104, "Grenadier"); y += 24
        s.text(cx, y + 14, "+ Add kit", C.BLUE); y += 22
        s.text(lx, y + 14, "Starts at"); s.combo(cx, y, cw, "Firing point"); y += 24
        s.text(lx, y + 14, "Scored by"); s.combo(cx, y, cw, "Trainee evaluation"); y += 28
    if on:
        colour = C.OK if sok else C.AMBER
        s.glyph(FA.CIRCLE_CHECK if sok else FA.WARNING, lx, y + 2, colour, 13)
        s.text(lx + 20, y + 13, status, colour)
        y += 30
    else:
        s.text(lx, y + 13, status, C.DIS)
        y += 30
    s.header(x + 6, y, 508, "Parameters", 0xf1de, C.BLUE, False)


panel(20, "State 1 - ready", True, "A check-in can run this course", True)
panel(570, "State 2 - a plain scenario (default)", False, "Tick to let a trainee check in and be scored", False)
s.text(20, 654, "State 3 (not drawn): something missing - the status line says it, amber: \"Pick where the trainee starts\" / \"The role has no person\".", C.NOTE, 11.5)
s.save(os.path.join(ROOT, "docs/designs/training/mockups/training-course-editor.svg"))
