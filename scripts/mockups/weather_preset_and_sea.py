"""CE-18107 - the weather PRESET picker and the SEA section on the Scenario details form.

Context (the weather rows, the wind-levels table) is drawn from a MEASURED live frame:
panel x1790-2171, 24 px rows, Global weather at y350-542 (sparse-sea-tiny, 2026-12-28).
Run: python3 scripts/mockups/weather_preset_and_sea.py
"""
import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from mockup_kit import Svg, C, FA

W, H = 1010, 900
s = Svg(W, H, "Scenario details - the weather PRESET and the SEA  (CE-18107)")
x0, lab, ctl, cw, panel_w = 40, 58, 300, 290, 548

s.window(x0, 54, panel_w + 12, H - 130, "Details", chip=("Scenario", "#CFE3FF", "#2A4A72"))
s.tabs(x0 + 8, 88, panel_w, [("Scenario", FA.MAP, "#7FB4E8"), ("Zones", FA.POLYGON, "#9FD08A")], selected=0)


def row(y, label, value, combo=False, glyph=None, gc=None, dis=False):
    s.text(lab, y + 14, label, C.DIS if dis else C.SUB)
    if combo:
        s.combo(ctl, y, cw, value, dis=dis, glyph=glyph, gc=gc)
    else:
        s.field(ctl, y, cw, value, dis=dis)


y = 124
s.separator_text(lab, y, "Scenario time", x0 + panel_w); y += 26
row(y, "Start", "2026-06-01  06:00"); y += 24
row(y, "Local time offset", "+120"); y += 34
s.separator_text(lab, y, "Terrain", x0 + panel_w); y += 26
row(y, "Terrain", "sparse-sea-tiny", dis=True); y += 34

s.separator_text(lab, y, "Global weather", x0 + panel_w); y += 26
s.rect(lab - 10, y - 5, panel_w - 4, 29, "#17293D", rx=3, stroke="#6FCF7F", sw=1.2)
row(y, "Preset", "Fresh breeze", combo=True, glyph=FA.WAND, gc="#7FB4E8")
s.text(ctl + cw + 10, y + 14, "NEW", "#6FCF7F", 11, weight="bold"); y += 30
s.text(lab, y + 10, "writes EVERY row below in one edit - the scalars, the sea,", C.NOTE, 11); y += 15
s.text(lab, y + 10, "the wind levels and the cloud layers. Each stays editable", C.NOTE, 11); y += 15
s.text(lab, y + 10, "afterwards: a starting point, not a mode.", C.NOTE, 11); y += 24

for n, v, cb in (("Temperature", "14.5", 0), ("Pressure", "1013.25", 0), ("Humidity", "0.60", 0),
                 ("Visibility", "12000", 0), ("Precipitation", "None", 1), ("Rate", "0", 0)):
    row(y, n, v, combo=bool(cb)); y += 24
s.text(lab, y + 12, "... Fog top | Fog visibility | Edge fade | Lapse rate unchanged", C.NOTE, 11); y += 30

s.separator_text(lab, y, "Sea", x0 + panel_w)
s.text(lab + 34, y + 12, "NEW", "#6FCF7F", 11, weight="bold"); y += 26
for n, v in (("Wave height", "1.25"), ("Wave period", "6.0"), ("Waves from", "215")):
    row(y, n, v); y += 24
s.text(lab, y + 12, "shown only when the terrain has water - the same gating", C.NOTE, 11); y += 15
s.text(lab, y + 12, "idea as the Unit form's Resolution section (Has = ...)", C.NOTE, 11); y += 26

s.separator_text(lab, y, "Wind levels", x0 + panel_w); y += 22
s.text(lab, y + 10, "existing (CE-4346) - UNCHANGED, drawn as measured context", C.NOTE, 11); y += 18
s.rect(lab, y, panel_w - 24, 20, C.HDR, rx=2)
for i, h in enumerate(("Altitude", "From", "Speed", "Gust")):
    s.text(lab + 8 + i * 104, y + 14, h, C.SUB, 12)
y += 22
for cells in (("0", "215", "8.0", "11.0"), ("500", "220", "12.0", "16.0")):
    for i, v in enumerate(cells):
        s.text(lab + 8 + i * 104, y + 14, v, C.TXT, 12)
    s.glyph(FA.XMARK, lab + 8 + 4 * 104, y + 3, C.DIS, 11)
    y += 22
s.button(lab, y + 4, 56, "Add"); y += 30
s.text(lab, y + 10, "cloud layers follow, unchanged", C.NOTE, 11)

s.text(x0, H - 26,
       "SCOPE: the Preset combo and the Sea section ONLY. Wind levels and cloud layers are measured context, NOT changed (R-4151).",
       C.NOTE, 12)
s.save("docs/designs/weather/weather-preset-and-sea.svg")
print("written")
