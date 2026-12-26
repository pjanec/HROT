#!/usr/bin/env python3
"""Mockup for docs/DESIGN_Entity_Interactions.md "A fire team in the editor" (CE-18047; R-4138 / R-4143).

    python3 scripts/gen-fire-team-mockup.py      # -> docs/blueprints/img/fire-team-rows.svg

SCOPE (R-4151): SPECIFIES the two fire-team rows of the entity list. CONTEXT, unchanged: the list itself and the Crew & cargo tab.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C
s = Svg(860, 330, "A fire team in From the ORBAT... (CE-18047)", "Full colour = SPECIFIED: the two team rows. Grey = unchanged: the list, the Crew & cargo tab.")
s.window(20, 80, 380, 200, "Details"); s.tabs(26, 106, 368, [("Unit", None, None), ("Crew & cargo", None, None)], 1)
s.text(34, 150, "Seats", C.DIS); s.text(34, 172, "6 seats free", C.DIS, 11.5)
s.button(34, 184, 110, "Put aboard..."); s.button(150, 184, 140, "From the ORBAT...")
s.window(440, 80, 400, 200, "Choose an entity")
for i, (name, sub, new) in enumerate((("Infantry Squad 1", "#1010", 0), ("Infantry Squad 1 (A Team)", "4 men", 1), ("Infantry Squad 1 (B Team)", "4 men", 1),
                                      ("Infantry Squad 1 A Automatic Rifleman", "#1013", 0), ("Infantry Squad 1 A Grenadier", "#1014", 0), ("...", "", 0))):
    s.text(456, 124 + i * 24, name, C.TXT if new else C.DIS); s.text(826, 124 + i * 24, sub, C.TXT if new else C.DIS, 11.5, anchor="end")
s.text(440, 304, "A team loads its men only. Too few seats: refused, with the count.", C.SUB, 11.5)
s.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "blueprints", "img", "fire-team-rows.svg"))
