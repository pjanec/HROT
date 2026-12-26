#!/usr/bin/env python3
"""Mockup for docs/blueprints/Architect_Question_93_Sumo_Traffic_Node.md section 16 - civilian traffic in the Scenario form (CE-18040; R-4138 / R-4143).

    python3 scripts/gen-traffic-form-mockup.py      # -> docs/blueprints/img/traffic-form.svg

SCOPE (R-4151): SPECIFIES the Scenario form's new Traffic section (three states). CONTEXT, unchanged: every other section of that form.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA
s = Svg(1290, 330, "Civilian traffic in the Scenario form (CE-18040, AQ93 section 16)",
        "Full colour = SPECIFIED: the Traffic section. Grey = unchanged: the form's other sections. Every control is the forms' own row.")
L = 150
def frame(x, title, note):
    s.text(x, 70, title, "#E8E8EE", 13)
    s.window(x, 80, 400, 200, "Details")
    s.tabs(x + 6, 106, 388, [("Scenario", None, None)], 0)
    s.text(x + 14, 148, "Scenario time, Terrain, Drones ...", C.DIS, 11.5)
    s.separator_text(x + 10, 156, "Traffic", x + 390)
    s.text(x, 300, note, C.SUB, 11.5)
def row(x, y, label, ctrl, *a): s.form_row(x + 14, y, label, L, ctrl, *a)
frame(20, "1. This terrain has a traffic net, no traffic yet", "The tick adds the traffic: 200 cars, no pedestrians, seed 1.")
row(20, 178, "Civilian traffic", "checkbox", False)
frame(440, "2. With traffic", "Clearing the tick takes the traffic out. One undo step each.")
for i, (l, c, a) in enumerate((("Civilian traffic", "checkbox", (True,)), ("Cars", "field", (222, "200")), ("Pedestrians", "field", (222, "160")), ("Seed", "field", (222, "1")))):
    row(440, 178 + i * 24, l, c, *a)
frame(860, "3. A terrain with no traffic net", "It says why instead of offering a tick that would do nothing.")
s.text(860 + 14, 192, "Civilian traffic", C.TXT); s.text(860 + 14 + L, 192, "(this terrain has no traffic net)", C.DIS)
os.makedirs(os.path.join(os.path.dirname(__file__), "..", "docs", "blueprints", "img"), exist_ok=True)
s.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "blueprints", "img", "traffic-form.svg"))
