#!/usr/bin/env python3
"""Mockup for docs/DESIGN_Entity_Interactions.md "A fire team in the editor" (CE-18047; R-4138 / R-4143).

    python3 scripts/gen-fire-team-mockup.py      # -> docs/blueprints/img/fire-team-rows.svg

SCOPE (R-4151): SPECIFIES the two fire-team rows of the entity list and the Fire team row of the Unit form (CE-18048). CONTEXT, unchanged: everything grey.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C
s = Svg(1280, 330, "Fire teams in the editor (CE-18047, CE-18048)", "Full colour = SPECIFIED: the two team rows and the Fire team row. Grey = unchanged.")
s.window(20, 80, 380, 200, "Details"); s.tabs(26, 106, 368, [("Unit", None, None), ("Crew & cargo", None, None)], 1)
s.text(34, 150, "Seats", C.DIS); s.text(34, 172, "6 seats free", C.DIS, 11.5)
s.button(34, 184, 110, "Put aboard..."); s.button(150, 184, 140, "From the ORBAT...")
s.window(440, 80, 400, 200, "Choose an entity")
for i, (name, sub, new) in enumerate((("Infantry Squad 1", "#1010", 0), ("Infantry Squad 1 (A Team)", "4 men", 1), ("Infantry Squad 1 (B Team)", "4 men", 1),
                                      ("Infantry Squad 1 A Automatic Rifleman", "#1013", 0), ("Infantry Squad 1 A Grenadier", "#1014", 0), ("...", "", 0))):
    s.text(456, 124 + i * 24, name, C.TXT if new else C.DIS); s.text(826, 124 + i * 24, sub, C.TXT if new else C.DIS, 11.5, anchor="end")
s.text(440, 304, "A team loads its men only. Too few seats: refused, with the count.", C.SUB, 11.5)
s.window(860, 80, 400, 200, "Details"); s.tabs(866, 106, 388, [("Unit", None, None)], 0)
s.text(874, 150, "Commander", C.DIS); s.text(990, 150, "Infantry Squad 1", C.DIS)
s.text(874, 176, "Role", C.DIS); s.combo(990, 160, 200, "Grenadier", dis=True)
s.text(874, 202, "Fire team", C.TXT); s.combo(990, 186, 200, "A")
s.text(860, 304, "None, A, B, C or D; for a man in a unit. His role stays as it is.", C.SUB, 11.5)
s.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "blueprints", "img", "fire-team-rows.svg"))
