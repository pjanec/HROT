#!/usr/bin/env python3
"""Mockup for docs/designs/devices/DESIGN_Simulated_Devices.md §3v-B (SD-S8, CE-4786; D-66 / D-68 / D-69 / D-70; R-4138 / R-4143) — the view's SOURCE
switching to the WEAPON SIGHT when the possessed man aims with the camera at his eyes, and the cockpit as a source. Panels 33-37.

    python3 scripts/gen-devices-weapon-sight-mockup.py   # -> docs/designs/devices/mockups/devices-hud-weapon-sight.svg

SCOPE (R-4151, what this picture specifies and what it does not):
  SPECIFIES  the WEAPON-SIGHT HUD a view bound to a weapon sight draws: the source label (SIGHT ▸ <weapon> · IRON / SCOPE n×), the reticle
             (iron: front post in the rear aperture · scope: duplex crosshair inside the scope's circle), the rounds in the magazine and the
             magazines left, the fire mode; that the station's own crosshair and spread ring are NOT drawn while the sight is the source.
  CONTEXT    grey dashed + 'unchanged': the station's unit lines, compass and the over-the-shoulder crosshair (panel 33), a sight DEVICE's own HUD
             (devices-hud-sight.svg, panel 36) and the fighter HUD's content (air-combat-hud.svg, panel 37) — those move unchanged.
  PROPOSAL   every layout position where the design is silent.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width

W, H = 1460, 1120
PW, PH = 640, 360
GOLD, WHITE, RED = "#FFD700", "#FFFFFF", "#FF3B30"
GREY = "#8A8A96"
s = Svg(W, H, "Simulated devices — the WEAPON SIGHT and the COCKPIT as view sources  (SD-S8, DESIGN_Simulated_Devices §3v-B, D-66 / D-68 / D-69)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · the scene is illustrative · RMB = aim (zoom) · the wheel brings the camera to the eyes.")


def esc(t): return str(t).replace("&", "&amp;").replace("<", "&lt;")


def ht(x, y, t, c=WHITE, sz=12, anchor="start", weight="normal", op=1):
    s.raw(f"<text x='{x}' y='{y}' fill='{c}' font-size='{sz}' font-family='Roboto, Segoe UI, Arial, sans-serif' text-anchor='{anchor}' font-weight='{weight}' "
          f"stroke='#000' stroke-width='2.2' stroke-opacity='0.6' paint-order='stroke' opacity='{op}' xml:space='preserve'>{esc(t)}</text>")


def hline(x1, y1, x2, y2, c=WHITE, sw=1.2, op=1, dash=None):
    d = f" stroke-dasharray='{dash}'" if dash else ""
    s.raw(f"<g opacity='{op}'><line x1='{x1}' y1='{y1}' x2='{x2}' y2='{y2}' stroke='#000' stroke-width='{sw + 2.2}'{d}/>"
          f"<line x1='{x1}' y1='{y1}' x2='{x2}' y2='{y2}' stroke='{c}' stroke-width='{sw}'{d}/></g>")


_n = [0]


def scene(x, y, zoom=1.0, vignette=False):
    """A range (illustrative): sky, a berm, a silhouette target at the centre, scaled by the zoom."""
    _n[0] += 1; cid = f"c{_n[0]}"
    s.raw(f"<clipPath id='{cid}'><rect x='{x}' y='{y}' width='{PW}' height='{PH}'/></clipPath><g clip-path='url(#{cid})'>")
    s.raw(f"<rect x='{x}' y='{y}' width='{PW}' height='{PH}' fill='#7E9C6A'/>")
    s.raw(f"<rect x='{x}' y='{y}' width='{PW}' height='{PH * 0.5}' fill='#A9C7E0'/>")
    hz = y + PH * 0.5
    s.raw(f"<polygon points='{x},{hz} {x + 200},{hz - 18 * zoom} {x + 460},{hz - 22 * zoom} {x + PW},{hz - 6} {x + PW},{hz}' fill='#7A6A4E'/>")
    cx, cy = x + PW / 2, y + PH / 2
    h = 26 * zoom; w = 10 * zoom
    s.raw(f"<rect x='{cx - w / 2}' y='{cy - h * 0.35}' width='{w}' height='{h}' fill='#4E5A3A' stroke='#222' stroke-width='0.6'/>")
    s.raw(f"<circle cx='{cx}' cy='{cy - h * 0.5}' r='{w * 0.42}' fill='#4E5A3A' stroke='#222' stroke-width='0.6'/>")
    if vignette:
        r = PH * 0.46
        s.raw(f"<path d='M{x},{y} h{PW} v{PH} h-{PW} z M{cx - r},{cy} a{r},{r} 0 1,0 {2 * r},0 a{r},{r} 0 1,0 -{2 * r},0 z' fill='#000' fill-rule='evenodd' opacity='0.92'/>")
        s.raw(f"<circle cx='{cx}' cy='{cy}' r='{r}' fill='none' stroke='#111' stroke-width='3'/>")
    s.raw("</g>")
    s.rect(x, y, PW, PH, "none", stroke=C.BORDER)


def context_lines(x, y):
    """The station's unit lines (bottom left) and compass (top) — CONTEXT, unchanged."""
    s.rect(x + 14, y + PH - 92, 210, 78, "none", stroke=GREY, rx=3, sw=1, dash="4 3")
    for i, t in enumerate(("Rifleman 2  ▮▮▮▮▯ 82%", "M4A1  27/30  ×4", "Prone · walk", "LMB fire · RMB aim · T orders")):
        ht(x + 22, y + PH - 72 + i * 16, t, "#B0B0B8", 10.5)
    ht(x + 230, y + PH - 18, "unchanged", GREY, 9.5)
    s.rect(x + PW / 2 - 120, y + 8, 240, 20, "none", stroke=GREY, rx=3, sw=1, dash="4 3")
    ht(x + PW / 2, y + 22, "NW   ·   N   ·   NE", "#B0B0B8", 10.5, "middle")


def source_label(x, y, text, colour=GOLD):
    w = text_width(text, 11.5) + 40
    s.rect(x + PW - 20 - w, y + 34, w, 24, "#000", rx=3, op=0.62, stroke=colour, sw=1.2)
    s.glyph(0xf06e, x + PW - 20 - w + 8, y + 39, colour, 13)
    ht(x + PW - 20 - w + 28, y + 50.5, text, colour, 11.5, weight="bold")


def ammo_mode(x, y, rounds, mags, mode):
    bx, by = x + PW - 160, y + PH - 70
    s.rect(bx, by, 140, 50, "#000", rx=3, op=0.55, stroke=GREY, sw=0.8)
    ht(bx + 10, by + 20, "RDS", "#A0A0AA", 10.5); ht(bx + 44, by + 21, f"{rounds}", GOLD, 15, weight="bold"); ht(bx + 72, by + 21, f"/ {mags} mag", "#C8C8D0", 11)
    ht(bx + 10, by + 40, "MODE", "#A0A0AA", 10.5); ht(bx + 52, by + 41, mode, C.GREEN if mode == "SINGLE" else RED, 12.5, weight="bold")


def caption(x, y, num, title, lines):
    ht(x, y - 12, f"{num}  {title}", "#E8E8EC", 14, weight="bold")
    for i, t in enumerate(lines):
        s.text(x, y + PH + 20 + i * 16, t, C.NOTE if i else C.PEND, 11)


# ── panel 33: over the shoulder, not aimed — the plain eye (CONTEXT) ──────────────────────────────────────────────────────────────────────────
x, y = 40, 140
scene(x, y)
cx, cy = x + PW / 2, y + PH / 2
for sx, sy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
    hline(cx + sx * 3, cy + sy * 3, cx + sx * 10, cy + sy * 10, "#D0D0D0", 1.2, 0.8, "3 2")
s.raw(f"<circle cx='{cx}' cy='{cy}' r='16' fill='none' stroke='#D0D0D0' stroke-width='1' stroke-dasharray='3 3' opacity='0.7'/>")
ht(cx + 22, cy - 18, "station crosshair + spread ring — unchanged", GREY, 9.5)
context_lines(x, y)
caption(x, y, "33", "Not aimed (over the shoulder) — the plain EYE is the source",
        ["Source: Eye. The station draws its own crosshair and spread ring, as today (context).",
         "RMB alone zooms (CE-1211); the SIGHT is the source only with the camera at the eyes (wheel fully in) — D-68."])

# ── panel 34: aimed at the eyes, iron sights ───────────────────────────────────────────────────────────────────────────────────────────────
x, y = 780, 140
scene(x, y, zoom=1.6)
cx, cy = x + PW / 2, y + PH / 2
s.raw(f"<circle cx='{cx}' cy='{cy}' r='70' fill='none' stroke='#111' stroke-width='26' opacity='0.85'/>")   # the rear aperture
s.raw(f"<polygon points='{cx - 6},{cy + 160} {cx - 6},{cy + 2} {cx - 2},{cy - 4} {cx + 2},{cy - 4} {cx + 6},{cy + 2} {cx + 6},{cy + 160}' fill='#111'/>")   # the front post
source_label(x, y, "SIGHT ▸ M4A1 · IRON")
ammo_mode(x, y, 27, 4, "SINGLE")
context_lines(x, y)
caption(x, y, "34", "Aimed at the eyes — the WEAPON SIGHT (iron): the post in the aperture",
        ["Source: WeaponSight(M4A1). FOV = the type's iron-sight FOV (FpsZoom: 30°). Post tip centred in the aperture.",
         "No station crosshair / spread ring (the sight's projector draws the reticle).",
         "RDS = rounds in the magazine · / n mag = magazines left · MODE = the selector."])

# ── panel 35: aimed at the eyes, a scoped weapon ───────────────────────────────────────────────────────────────────────────────────────────
x, y = 40, 640
scene(x, y, zoom=4.0, vignette=True)
cx, cy = x + PW / 2, y + PH / 2
hline(cx - 150, cy, cx - 8, cy, "#111", 1.0); hline(cx + 8, cy, cx + 150, cy, "#111", 1.0)
hline(cx, cy - 150, cx, cy - 8, "#111", 1.0); hline(cx, cy + 8, cx, cy + 150, "#111", 1.0)
s.rect(cx - 160, cy - 2, 70, 4, "#111"); s.rect(cx + 90, cy - 2, 70, 4, "#111"); s.rect(cx - 2, cy + 90, 4, 70, "#111")
source_label(x, y, "SIGHT ▸ DMR · SCOPE 4×")
ammo_mode(x, y, 9, 3, "SINGLE")
caption(x, y, "35", "Aimed at the eyes — a SCOPED weapon: duplex crosshair in the scope's circle",
        ["Scoped = the type's ScopeMagnification > 1. FOV = its ScopeFovDegrees (else 6°).",
         "The sim's scope rule (HeldItems.ScopeUp) sees the same magnification.",
         "The unit lines and compass hide behind the scope's black (a proposal: the sight fills the view)."])

# ── panel 36 + 37 (context): a sight DEVICE, the cockpit ───────────────────────────────────────────────────────────────────────────────────
x, y = 780, 640
s.rect(x, y, PW, PH / 2 - 8, "#1B1E24", stroke=C.BORDER)
s.rect(x + 20, y + 20, PW - 40, PH / 2 - 48, "none", stroke=GREY, rx=4, sw=1, dash="5 4")
ht(x + PW / 2, y + 72, "the sight DEVICE's own HUD — devices-hud-sight.svg panels 7–11 (unchanged)", GREY, 12, "middle")
ht(x + PW / 2, y + 96, "VIEW ▸ CLU", GOLD, 13, "middle", "bold")
ht(x, y - 12, "36 / 37  A sight DEVICE on the weapon · the COCKPIT", "#E8E8EC", 14, weight="bold")
y2 = y + PH / 2 + 8
s.rect(x, y2, PW, PH / 2 - 8, "#1B2A3A", stroke=C.BORDER)
s.rect(x + 20, y2 + 20, PW - 40, PH / 2 - 48, "none", stroke=GREY, rx=4, sw=1, dash="5 4")
ht(x + PW / 2, y2 + 64, "the fighter HUD's content — air-combat-hud.svg (unchanged)", GREY, 12, "middle")
ht(x + PW / 2, y2 + 88, "now drawn by the COCKPIT projector, bound by the view", "#C8C8D0", 11.5, "middle")
source_label(x, y2 - 20, "COCKPIT ▸ F-16", C.BLUE)
s.text(x, y + PH + 20, "36: aimed at the eyes with a launcher CARRYING a sight device ⇒ that DEVICE is the source (D-67 / D-68).", C.PEND, 11)
s.text(x, y + PH + 36, "37: a possessed aircraft's first-person view ⇒ Cockpit; FighterHud moves into a projector (D-69), its rail kept.", C.NOTE, 11)
s.text(x, y + PH + 52, "Both specify only the SOURCE switch and its label; the HUDs themselves are unchanged.", C.NOTE, 11)

s.text(40, H - 40, "Panels 1–32: devices-hud*.svg. Layout positions are PROPOSALS where the design is silent (it names what each HUD shows, not where).", C.PEND, 11)
s.save("docs/designs/devices/mockups/devices-hud-weapon-sight.svg")
