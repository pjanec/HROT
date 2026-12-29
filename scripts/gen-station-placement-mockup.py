# Generates docs/designs/add-entity-picker/station-placement.svg - CE-13305 (docs/DESIGN_Add_Entity_Picker.md §2l): Living City S1.
# Regenerate: python3 scripts/gen-station-placement-mockup.py docs/designs/add-entity-picker/station-placement.svg  (needs fonttools)
# Scope: ONLY (A) the Stations group, the Population area tile and the hospital ghost, (B) the Station section of Details,
# (C) the population area form. The gallery frame (§2h) and the Details form around them are CONTEXT, unchanged.
import sys
from mockup_kit import Svg, C, FA

W, H = 1500, 960
s = Svg(W, H, title="Stations and population areas — CE-13305 (Living City S1)",
        subtitle="Scope: the green frames. Everything else is the existing Add Entity gallery and Details form, unchanged. Grey = annotation. Values are illustrative.")

def green(x, y, w, h): s.rect(x, y, w, h, "none", stroke=C.OK, sw=1.6, rx=3)
def note(x, y, lines):
    for i, l in enumerate(lines): s.text(x, y + i * 16, l, C.SUB, 11.5)

# ── A: Add Entity gallery + the ghost ────────────────────────────────────────────────────────────────────────────
s.text(20, 72, "A · Add Entity ▸ Friendly… ▸ Stations, then the hospital's ghost on the map", "#E8E8EE", 13)
x, y, w, h = 20, 84, 860, 470
s.window(x, y, w, h, "Add Friendly Entity")
s.field(x + 8, y + 26, w - 130, "search…", hint=True); s.button(x + w - 114, y + 25, 50, "List"); s.button(x + w - 60, y + 25, 52, "Tiles", fill=C.BTNSEL)
groups = [("Soldiers", FA.PERSON_RIFLE, C.SUB), ("Civilians", FA.USERS, C.TEAL), ("Ground vehicles", FA.VAN, C.ORANGE), ("Aircraft", FA.PLANE, C.BLUE),
          ("Stations", FA.HOUSE, C.GREEN), ("Units", FA.SITEMAP, C.BLUE), ("Areas & routes", FA.POLYGON, C.VIOLET), ("Props", FA.CUBES, C.GREY)]
for i, (g, gl, gc) in enumerate(groups):
    gy = y + 52 + i * 24
    if g == "Stations": s.rect(x + 6, gy, 150, 22, C.NEUTRALSEL, rx=3)
    s.glyph(gl, x + 12, gy + 4, gc, 12.5); s.text(x + 32, gy + 15, g)
    if g == "Stations": s.text(x + 150, gy + 15, "4", C.DIS, 12, "end")
green(x + 4, y + 52 + 4 * 24 - 2, 154, 26)
tiles = [("Hospital", "beds · air amb.", C.RED), ("Fire station", "fire engines", C.ORANGE), ("Police station", "patrol · heli", C.BLUE), ("News station", "van · heli", C.VIOLET)]
for i, (n, line, gc) in enumerate(tiles):
    tx = x + 170 + i * 112; ty = y + 56
    s.rect(tx, ty, 104, 108, C.NEUTRALSEL if i == 0 else C.NEUTRAL, stroke="#C8C8D4" if i == 0 else "#56627A", rx=4)
    s.glyph(FA.HOUSE, tx + 39, ty + 22, gc, 26)
    s.text(tx + 52, ty + 78, n, anchor="middle", sz=12); s.text(tx + 52, ty + 96, line, C.DIS, 10, "middle")
green(x + 166, y + 52, 452, 116)
px = x + 630; py = y + 56
s.line(px - 8, y + 50, px - 8, y + h - 44)
s.text(px, py + 14, "Hospital", "#E8E8EE", 13.5, weight="bold")
for i, (k, v) in enumerate([("Placed as", "Friendly"), ("Building", "house:hospital"), ("Places", "building + station"), ("Stock", "ambulance 3 · helicopter 1")]):
    s.text(px, py + 40 + i * 20, k, C.DIS, 12); s.text(px + 72, py + 40 + i * 20, v, sz=12)
s.text(px, py + 130, "One click, one undo step.", C.DIS, 12)
# Population area tile lives in Areas & routes
s.text(x + 170, y + 208, "Areas & routes (the existing group)", C.NOTE, 11.5)
for i, (n, gl) in enumerate([("Area", FA.POLYGON), ("Route", FA.ROUTE), ("Population area", FA.USERS)]):
    tx = x + 170 + i * 112; ty = y + 216
    s.rect(tx, ty, 104, 96, C.NEUTRAL, stroke="#56627A", rx=4); s.glyph(gl, tx + 39, ty + 20, C.VIOLET if i < 2 else C.GREEN, 26)
    s.text(tx + 52, ty + 76, n, anchor="middle", sz=12)
green(x + 170 + 2 * 112 - 4, y + 212, 112, 104)
s.button(x + w - 140, y + h - 34, 126, "Place on map"); s.button(x + w - 220, y + h - 34, 70, "Cancel")

# the map with the ghost
mx, my, mw, mh = 900, 84, 580, 470
s.rect(mx, my, mw, mh, "#20261B", stroke=C.BORDER)
s.line(mx, my + 330, mx + mw, my + 330, "#4A4A48", 34); s.line(mx + 90, my, mx + 90, my + mh, "#4A4A48", 34)
s.rect(mx + 190, my + 110, 230, 160, C.GREEN, stroke=C.GREEN, sw=1.6, dash="7 4", op=0.18)
s.rect(mx + 190, my + 110, 230, 160, "none", stroke=C.GREEN, sw=1.6, dash="7 4")
s.rect(mx + 205, my + 222, 80, 46, "none", stroke=C.GREEN, sw=1.2); s.text(mx + 245, my + 250, "bay", C.GREEN, 11.5, "middle")
s.rect(mx + 340, my + 126, 64, 64, "none", stroke=C.GREEN, sw=1.2, dash="3 3"); s.text(mx + 372, my + 163, "H", C.GREEN, 20, "middle")
s.glyph(FA.LOCATION, mx + 238, my + 196, "#5AA9FF", 16)
s.text(mx + 305, my + 100, "hospital-1", C.TXT, 12, "middle")
green(mx + 186, my + 86, 238, 190)
note(mx + 12, my + 388, ["The ghost is the building template, as for a house (TerrainGhost);",
                         "turning it turns the bay point with it.",
                         "Click: the building (label hospital-1) and the station entity",
                         "(key hospital-1) at the bay. Deleting or moving the building",
                         "takes the station with it, in the same undo step."])

# ── B: Details of a placed hospital ──────────────────────────────────────────────────────────────────────────────
s.text(20, 586, "B · Details of a placed hospital: the new Station section", "#E8E8EE", 13)
x, y, w = 20, 598, 440
s.window(x, y, w, 344, "Details")
s.text(x + 10, y + 38, "hospital-1", "#E8E8EE", 13.5, weight="bold")
s.header(x + 6, y + 48, w - 12, "Identity", glyph=FA.INFO, gc=C.INFO, open_=False)
s.separator_text(x + 10, y + 74, "Station", x + w - 10)
s.text(x + 10, y + 108, "Service"); s.field(x + 150, y + 94, 276, "Hospital (medical)", dis=True)
s.text(x + 10, y + 134, "Stock")
for i, (n, c) in enumerate([("Ambulance", "3"), ("Air ambulance", "1")]):
    ry = y + 122 + i * 24
    s.text(x + 150, ry + 14, n); s.field(x + 320, ry, 58, c); s.button(x + 382, ry, 20, "-"); s.button(x + 406, ry, 20, "+")
s.text(x + 10, y + 188, "Beds"); s.text(x + 150, y + 188, "by priority", C.DIS, 12)
for i, (n, c, col) in enumerate([("P1 immediate", "4", C.RED), ("P2 urgent", "8", C.AMBER), ("P3 delayed", "20", C.GREEN)]):
    ry = y + 196 + i * 24
    s.rect(x + 150, ry + 5, 9, 9, col, rx=2); s.text(x + 165, ry + 14, n); s.field(x + 320, ry, 58, c); s.button(x + 382, ry, 20, "-"); s.button(x + 406, ry, 20, "+")
green(x + 6, y + 72, w - 12, 200)
s.header(x + 6, y + 280, w - 12, "Parameters", glyph=FA.SLIDERS, gc=C.GREY, open_=False)
note(x + 10, y + 322, ["Service is read-only. A station without beds has no Beds rows."])

# ── C: population area form ─────────────────────────────────────────────────────────────────────────────────────
s.text(480, 586, "C · Population area form (the animal area's form, generalised)", "#E8E8EE", 13)
def form(x, y, civil):
    w = 500
    s.window(x, y, w, 344, "Details — Population area")
    lx, vx = x + 10, x + 120
    def row(r, label): s.text(lx, y + 28 + r * 28 + 14, label); return y + 28 + r * 28
    ry = row(0, "Kind")
    s.button(vx, ry, 90, "Animals", fill=C.BTN if civil else C.BTNSEL); s.button(vx + 92, ry, 90, "Civilians", fill=C.BTNSEL if civil else C.BTN)
    if not civil: return
    ry = row(1, "Types")
    for i, t in enumerate(["Man", "Woman", "Elderly man"]):
        cy = ry + i * 24
        s.combo(vx, cy, 300, t, glyph=FA.USER, gc=C.TEAL); s.button(vx + 304, cy, 20, "×")
    s.button(vx, ry + 72, 110, "Add type", glyph=FA.PLUS, gc=C.GREEN); s.text(vx + 118, ry + 86, "up to 4", C.DIS, 12)
    ry += 98
    s.text(lx, ry + 14, "Count"); s.field(vx, ry, 262, "30"); s.button(vx + 266, ry, 20, "-"); s.button(vx + 290, ry, 20, "+")
    ry += 28
    s.text(lx, ry + 14, "Behaviour"); s.combo(vx, ry, 324, "Wander", glyph=FA.BRAIN, gc=C.PINK)
    ry += 28
    s.separator_text(lx, ry - 2, "Wander parameters", x + w - 10); ry += 22
    s.text(lx + 12, ry + 14, "Radius (m)"); s.field(vx, ry, 100, "40")
    ry += 28
    s.text(lx, ry + 14, "Seed"); s.field(vx, ry, 286, "1"); s.glyph(0xf522, vx + 298, ry + 3, C.ORANGE, 13)

form(480, 598, True)
green(486, 622, 488, 316)
# the animals half: unchanged form
x, y = 1000, 598
s.window(x, y, 480, 344, "Details — Population area")
s.text(x + 10, y + 42, "Kind"); s.button(x + 120, y + 28, 90, "Animals", fill=C.BTNSEL); s.button(x + 212, y + 28, 90, "Civilians")
s.text(x + 10, y + 70, "Species"); s.combo(x + 120, y + 56, 324, "Pigs")
s.text(x + 10, y + 98, "Count"); s.field(x + 120, y + 84, 262, "12"); s.button(x + 386, y + 84, 20, "-"); s.button(x + 410, y + 84, 20, "+")
s.text(x + 10, y + 126, "Seed"); s.field(x + 120, y + 112, 286, "1"); s.glyph(0xf522, x + 418, y + 115, C.ORANGE, 13)
s.text(x + 10, y + 154, "Enclosed"); s.checkbox(x + 120, y + 140, True); s.text(x + 146, y + 154, "never leave (on for pigs and goats by default)", C.DIS)
green(x + 116, y + 26, 190, 24)
note(x + 10, y + 190, ["Kind = Animals: today's animal form, unchanged but for the Kind row.",
                       "Every field edit is one undo step.",
                       "Outline drawn first with the existing area tool; the form follows."])

s.save(sys.argv[1] if len(sys.argv) > 1 else "docs/designs/add-entity-picker/station-placement.svg")
