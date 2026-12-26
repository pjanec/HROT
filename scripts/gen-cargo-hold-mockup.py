#!/usr/bin/env python3
"""Mockup for docs/designs/airborne/DESIGN_Airborne_Insertion.md §11.15 - loading a vehicle for an airdrop in the editor (CE-18061; R-4138 / R-4143).

    python3 scripts/gen-cargo-hold-mockup.py      # -> docs/blueprints/img/cargo-hold.svg

SCOPE (R-4151): SPECIFIES the Cargo hold list on an aircraft and the "Time to free it" row on a loaded vehicle. CONTEXT, unchanged: Seats, every other row.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C
s = Svg(980, 330, "Loading a vehicle for the drop (CE-18061)", "Full colour = SPECIFIED: Cargo hold, Time to free it. Grey = unchanged.")
s.window(20, 80, 480, 200, "Details"); s.tabs(26, 106, 468, [("Unit", None, None), ("Crew & cargo", None, None), ("Orders", None, None)], 1)
s.text(34, 148, "Seats", C.DIS); s.text(120, 148, "5 aboard", C.DIS)
s.text(34, 178, "Cargo hold", C.TXT); s.text(120, 178, "Rigged", C.SUB); s.text(180, 178, "HMMWV (M2, no crew) 1", C.TXT); s.button(400, 163, 70, "Unload")
s.text(120, 204, "4.7 m of the floor free", C.SUB)
s.button(120, 216, 130, "Load a vehicle..."); s.button(258, 216, 130, "From the ORBAT...")
s.text(34, 266, "No room, too wide, not a ground vehicle: refused in words, nothing changes.", C.SUB, 11.5)
s.window(530, 80, 420, 120, "Details"); s.tabs(536, 106, 408, [("Unit", None, None)], 0)
s.text(544, 148, "Strength", C.DIS); s.text(680, 148, "350 / 350", C.DIS)
s.text(544, 176, "Time to free it", C.TXT); s.field(680, 160, 240, "30 s")
s.text(530, 226, "Only on a vehicle that is rigged. Two men beside it free it", C.SUB, 11.5); s.text(530, 242, "in this time; until then it cannot move.", C.SUB, 11.5)
s.save(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "blueprints", "img", "cargo-hold.svg"))
