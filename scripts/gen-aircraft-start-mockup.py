#!/usr/bin/env python3
"""Mockup for docs/UX/DESIGN_Initial_State.md 4.4 - how an aircraft starts (CE-18066, CE-18067; R-4138 / R-4143).

    python3 scripts/gen-aircraft-start-mockup.py      # -> docs/blueprints/img/aircraft-start-rows.svg

SCOPE (R-4151): SPECIFIES the Height above ground and Pilot rows. CONTEXT, unchanged: every other row.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C
s = Svg(900, 270, "How an aircraft starts (CE-18066, CE-18067)", "Full colour = SPECIFIED: Height above ground, Pilot. Grey = unchanged.")
for x, name, height, pilot in ((20, "F-16C Fighting Falcon 1", "2000 m", "Veteran"), (460, "C-130H Hercules 1", "300 m", None)):
    s.window(x, 80, 420, 146, "Details"); s.tabs(x + 6, 106, 408, [("Unit", None, None)], 0)
    s.text(x + 14, 148, "Fuel (%)", C.DIS); s.text(x + 164, 148, "100 %", C.DIS)
    s.text(x + 14, 176, "Height above ground", C.TXT); s.field(x + 164, 160, 230, height)
    if pilot: s.text(x + 14, 204, "Pilot", C.TXT); s.combo(x + 164, 188, 230, pilot)
s.text(20, 250, "Pilot: Rookie, Veteran, Ace. Only a fighter has one; anything that flies has a height.", C.SUB, 11.5)
s.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "blueprints", "img", "aircraft-start-rows.svg"))
