#!/usr/bin/env python3
"""Mockup for docs/designs/devices/DESIGN_Simulated_Devices.md D-108 - a drone's battery, a plane's fuel on the Unit form (CE-18051; R-4138 / R-4143).

    python3 scripts/gen-energy-row-mockup.py      # -> docs/blueprints/img/drone-battery-row.svg

SCOPE (R-4151): SPECIFIES the Battery / Fuel row. CONTEXT, unchanged: every other row.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C
s = Svg(860, 250, "What an aircraft has left to fly on (CE-18051)", "Full colour = SPECIFIED: the Battery / Fuel row. Grey = unchanged.")
for x, name, strength, label, value in ((20, "Recon drone 1", "20 / 20", "Battery (%)", 0.03), (440, "A-10C Thunderbolt II 1", "600 / 600", "Fuel (%)", 1.0)):
    s.window(x, 80, 400, 120, "Details"); s.tabs(x + 6, 106, 388, [("Unit", None, None)], 0)
    s.text(x + 14, 148, "Strength", C.DIS); s.text(x + 134, 148, strength, C.DIS)
    s.text(x + 14, 176, label, C.TXT); s.slider(x + 134, 160, 240, value, "%d %%" % round(value * 100))
s.text(20, 226, "One state, named by what it is on this aircraft. A man or a car has no such row.", C.SUB, 11.5)
s.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "blueprints", "img", "drone-battery-row.svg"))
