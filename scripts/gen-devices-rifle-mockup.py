#!/usr/bin/env python3
"""Mockup for docs/designs/devices/DESIGN_Simulated_Devices.md §3.13g SD-S7 / §3.13g-B R-1 (CE-4783) — the RIFLE DEVICE's view and its WEAPON MODE on
the existing virtual panel (D-197): in weapon mode LMB is the device's TRIGGER (no HUD clicking), the MODE lever (Safe · Single · Auto, D-196) and the device's
own STEADINESS (D-190); P returns to POINT mode, where the chips are clickable as on every device. R-4143 (no UI built without a mockup) / R-4138 (fidelity).
Built on scripts/mockup_kit.py, in the house style of the other device sheets.

    python3 scripts/gen-devices-rifle-mockup.py      # -> docs/designs/devices/mockups/devices-hud-rifle.svg

SCOPE (R-4151):
  SPECIFIES  what the rifle device's HUD draws in a view bound to it (the bore-line crosshair, the RIFLE title, the MODE readout, STEADINESS, the shot count,
             the chips TRIGGER · MODE through HudPanel) and what the station's VirtualPanelAdapter draws over it in each mode (the WEAPON / POINT banner, the
             cursor or none, the hover frame only in POINT mode).
  CONTEXT    dashed / grey, tagged "unchanged": the compass strip, the operator's unit lines, the toolbar's run controls. The range and the paper target are
             illustrative (the target face is the marksmanship design's, TR-S1b).
  PROPOSAL   every position, and the keys P (point / weapon mode) and Y (the MODE lever), are proposals where the design is silent.
Panel numbers continue the device sheets (… 27–32).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width

PLAY, POINTER, HAND = 0xf04b, 0xf245, 0xf256
W, H = 1460, 1330
PW, PH = 640, 360
GOLD, WHITE, RED = "#FFD700", "#FFFFFF", "#FF3B30"
s = Svg(W, H, "Simulated devices — the RIFLE DEVICE and its WEAPON MODE  (SD-S7 R-1, DESIGN_Simulated_Devices §3.13g D-190 / D-196 / D-197)",
        "Full colour = SPECIFIED · grey dashed + 'unchanged' = CONTEXT · the range is illustrative · WEAPON mode: LMB is the TRIGGER, nothing on the HUD is clickable.")


def esc(t): return str(t).replace("&", "&amp;").replace("<", "&lt;")


def ht(x, y, t, c=WHITE, sz=12, anchor="start", weight="normal", op=1):
    s.raw(f"<text x='{x}' y='{y}' fill='{c}' font-size='{sz}' font-family='Roboto, Segoe UI, Arial, sans-serif' text-anchor='{anchor}' font-weight='{weight}' "
          f"stroke='#000' stroke-width='2.2' stroke-opacity='0.6' paint-order='stroke' opacity='{op}' xml:space='preserve'>{esc(t)}</text>")


def hline(x1, y1, x2, y2, c=WHITE, sw=1.2, op=1):
    s.raw(f"<g opacity='{op}'>"); s.line(x1, y1, x2, y2, "#000", sw + 2.2); s.line(x1, y1, x2, y2, c, sw); s.raw("</g>")


_n = [0]


def scene(x, y, holes=()):
    """The firing range (illustrative): grass, a berm, a target stand at 100 m with a scored face; holes = (dx, dy) strikes on the face."""
    _n[0] += 1; cid = f"z{_n[0]}"
    s.raw(f"<clipPath id='{cid}'><rect x='{x}' y='{y}' width='{PW}' height='{PH}'/></clipPath><g clip-path='url(#{cid})'>")
    s.raw(f"<rect x='{x}' y='{y}' width='{PW}' height='{PH * 0.52}' fill='url(#sky)'/>")
    hz = y + PH * 0.52
    s.raw(f"<polygon points='{x},{hz} {x + 170},{hz - 26} {x + 470},{hz - 30} {x + PW},{hz - 8} {x + PW},{hz} ' fill='#7A6A4E'/>")
    s.raw(f"<rect x='{x}' y='{hz}' width='{PW}' height='{PH}' fill='url(#grass)'/>")
    cx, cy = x + PW / 2, y + PH / 2
    s.rect(cx - 2, cy + 22, 4, 38, "#5A4632"); s.rect(cx - 26, cy - 26, 52, 52, "#E8E2D0", stroke="#3A3A3A", sw=1)
    for r, c in ((22, "#E8E2D0"), (17, "#E8E2D0"), (12, "#2A2A2A"), (7, "#2A2A2A"), (3, "#E8E2D0")):
        s.raw(f"<circle cx='{cx}' cy='{cy}' r='{r}' fill='{c}' stroke='#3A3A3A' stroke-width='0.8'/>")
    for dx, dy in holes: s.raw(f"<circle cx='{cx + dx}' cy='{cy + dy}' r='1.6' fill='#000' stroke='#FFF' stroke-width='0.6'/>")
    s.raw("</g>")
    s.rect(x, y, PW, PH, "none", stroke=C.BORDER)


def crosshair(x, y, mode):
    """The bore line at the view's centre: white in SAFE, red when it would fire (SINGLE / AUTO); dimmed in POINT mode."""
    cx, cy = x + PW / 2, y + PH / 2
    c = WHITE if mode in ("SAFE", "POINT") else RED
    op = 0.45 if mode == "POINT" else 1
    for sx, sy in ((-1, 0), (1, 0), (0, 1)):
        hline(cx + sx * 34, cy + sy * 34, cx + sx * 80, cy + sy * 80, c, 1.6, op)
    hline(cx - 6, cy, cx + 6, cy, c, 1.2, op); hline(cx, cy - 6, cx, cy + 6, c, 1.2, op)


MODE_C = {"SAFE": C.AMBER, "SINGLE": C.GREEN, "AUTO": RED}


def status(x, y, mode, shots):
    ht(x + 40, y + 46, "RIFLE  M4-class  5.56", "#C8C8D0", 12, weight="bold")
    ht(x + 40, y + 66, "MODE", "#A0A0AA", 11); ht(x + 92, y + 66, mode, MODE_C[mode], 13, weight="bold")
    ht(x + 40, y + 85, "SHOTS", "#A0A0AA", 11); ht(x + 92, y + 85, str(shots), GOLD, 13, weight="bold")


def steadiness(x, y, mils, frac):
    """STEADINESS (D-190): the bore line's angular spread over the last second, in mils; the bar fills as it worsens (green → amber → red)."""
    bx, by, bw = x + 40, y + 100, 150
    c = C.GREEN if frac < 0.34 else C.AMBER if frac < 0.67 else RED
    ht(bx, by + 10, "STEADY", "#A0A0AA", 10.5)
    s.rect(bx + 52, by + 2, bw, 9, "#000", rx=2, op=0.6, stroke="#8A8A96", sw=0.8); s.rect(bx + 53, by + 3, (bw - 2) * frac, 7, c, rx=2)
    ht(bx + 58 + bw, by + 11, f"{mils:.1f} mil", c, 11, weight="bold")


def banner(x, y, weapon):
    """The station adapter's mode banner (top right): WEAPON (LMB fires) or POINT (LMB clicks the HUD); P switches."""
    t = "WEAPON — LMB fires" if weapon else "POINT — LMB clicks the HUD"
    w = text_width(t, 11.5) + 62
    bx, by = x + PW - 30 - w, y + 34
    s.rect(bx, by, w, 24, "#000", rx=3, op=0.62, stroke=GOLD if weapon else "#8A8A96", sw=1.2)
    s.glyph(0xf05b if weapon else POINTER, bx + 8, by + 5, GOLD if weapon else "#C8C8D0", 13)
    ht(bx + 28, by + 16.5, t, GOLD if weapon else WHITE, 11.5, weight="bold")
    s.rect(bx + w - 22, by + 5, 14, 14, "none", stroke="#C8C8D0", rx=2, sw=1); ht(bx + w - 15, by + 15.5, "P", "#C8C8D0", 9.5, "middle", "bold")


def chips(x, y, weapon, lit=None, hover=None):
    """The chip row through HudPanel.Button: TRIGGER (no key: LMB in weapon mode) · MODE (Y). In WEAPON mode no chip takes the hover frame or a click."""
    items = (("TRIGGER", "LMB"), ("MODE", "Y"))
    xx = x + PW - 34
    rects = {}
    for nm, key in reversed(items):
        kw = text_width(key, 9.5) + 8
        w = text_width(nm, 11.5) + 22 + kw; xx -= w
        on = nm == lit
        s.rect(xx, y + PH - 66, w, 26, "#3369AD" if on else "#000", rx=3, op=0.85 if on else 0.62, stroke=None if on else "#8A8A96", sw=1)
        ht(xx + 8, y + PH - 48.5, nm, WHITE, 11.5, weight="bold" if on else "normal")
        s.rect(xx + w - kw - 6, y + PH - 60, kw, 14, "none", stroke="#C8C8D0", rx=2, sw=1)
        ht(xx + w - 6 - kw / 2, y + PH - 49.5, key, "#C8C8D0", 9.5, "middle", "bold")
        if nm == hover and not weapon:
            s.rect(xx - 3, y + PH - 69, w + 6, 32, "none", stroke=GOLD, rx=4, sw=2)
        rects[nm] = (xx, y + PH - 66, w)
        xx -= 6
    return rects


def cursor(cx, cy, kind="pointer"):
    s.glyph(HAND if kind == "hand" else POINTER, cx, cy, WHITE, 18)


def compass_ctx(x, y):
    s.rect(x + PW / 2 - 110, y + 4, 220, 18, "none", stroke="#8A8A96", dash="4 3"); s.text(x + PW / 2 + 110, y + 1, "unchanged — compass", "#8A8A96", 9, "end")


def unit_lines(x, y):
    bx, by = x + 34, y + PH - 92
    s.rect(bx, by, 120, 40, "none", stroke="#8A8A96", dash="4 3"); s.text(bx + 120, by - 3, "unchanged — unit lines", "#8A8A96", 9, "end")
    for i in range(3): s.rect(bx + 8, by + 8 + i * 10, 90 - i * 18, 4, "#8A8A96", op=0.7)


def toolbar_paused(x, y):
    ty = y + PH + 8
    s.rect(x, ty, 300, 24, C.PAGE, stroke="#8A8A96", dash="4 3", rx=3)
    s.glyph(0xf111, x + 8, ty + 5, "#E63838", 13); s.glyph(PLAY, x + 40, ty + 5, "#E63838", 13)
    s.text(x + 64, ty + 16, "toolbar, paused: ▶ shown (context)", C.NOTE, 10.5)


# ── page ───────────────────────────────────────────────────────────────────────────────────────────────
s.raw("<defs><linearGradient id='sky' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#5B87B8'/><stop offset='1' stop-color='#BFD3E3'/></linearGradient>"
      "<linearGradient id='grass' x1='0' y1='0' x2='0' y2='1'><stop offset='0' stop-color='#6B7E4A'/><stop offset='1' stop-color='#4A5A33'/></linearGradient></defs>")
COLX = [30, 750]
ROWY = [112, 714]


def wrap(t, w, sz):
    out, cur = [], ""
    for word in t.split(" "):
        trial = (cur + " " + word).strip()
        if cur and text_width(trial, sz) > w: out.append(cur); cur = word
        else: cur = trial
    return out + [cur]


def para(x, y, t, c, sz=10.5, w=630, lead=13):
    for l in wrap(t, w, sz): s.text(x, y, l, c, sz); y += lead
    return y


def head(i, title, scope):
    x, y = COLX[i % 2], ROWY[i // 2]
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    para(x, y + 16, scope, C.NOTE, 11, 630)
    return x, y + 38


def legend(x, y, specs, ctx, notes=(), dy=0):
    yy = y + PH + 16 + dy
    s.text(x, yy, "SPECIFIES", C.GREEN, 10.5, weight="bold"); yy = para(x + 66, yy, specs, C.SUB, 11, 560, 13.5)
    s.text(x, yy + 2, "CONTEXT", "#8A8A96", 10.5, weight="bold"); yy = para(x + 66, yy + 2, ctx, C.NOTE, 11, 560, 13.5)
    yy += 4
    for n in notes: yy = para(x, yy, n, C.PEND if n.startswith("PROPOSAL") else C.NOTE, 10.5, 630) + 2
    return yy


s.rect(30, 56, 12, 12, "#000", stroke=WHITE, sw=1); s.text(48, 66, "specified HUD element (dark halo) — chips carry their key in a key box", C.SUB, 11)
s.rect(560, 56, 12, 12, "none", stroke=GOLD, sw=2); s.text(578, 66, "the station adapter (the mode banner; the hover frame only in POINT)", C.SUB, 11)
s.rect(1040, 56, 12, 12, "none", stroke="#8A8A96", dash="4 3"); s.text(1058, 66, "context — unchanged", C.SUB, 11)
s.text(30, 88, "Frames are 640 × 360, the view bound to the rifle device (the bore line from the man's eye). WEAPON is the mode a bound rifle opens in; P toggles POINT. Positions and keys are PROPOSALS.", C.PEND, 11)

# ── 33 · weapon mode, SAFE ─────────────────────────────────────────────────────────────────────────────
x, y = head(0, "33 · WEAPON mode, the lever on SAFE — LMB presses the trigger, nothing fires",
            "Scope: the bore-line crosshair (white: safe), RIFLE, MODE SAFE, SHOTS, STEADY, the chips TRIGGER (LMB) and MODE (Y), the WEAPON banner. No cursor: the mouse aims.")
scene(x, y); crosshair(x, y, "SAFE"); status(x, y, "SAFE", 0); steadiness(x, y, 0.6, 0.2); banner(x, y, True)
chips(x, y, True, lit="TRIGGER"); compass_ctx(x, y); unit_lines(x, y)
legend(x, y, "WEAPON banner (gold, its key P) · the crosshair is the BORE LINE (the device's world pose, D-195), white while SAFE · MODE SAFE (amber) · SHOTS 0 · "
             "STEADY 0.6 mil (green bar: the line's spread over the last second, D-190) · TRIGGER lit while LMB is held — the device takes the press, MODE SAFE fires nothing (D-196)",
       "compass · unit lines · the range (illustrative)",
       ["Judged by dv-rifle-crosshair: 'safety on ⇒ nothing fires' (no WeaponFireIntent, SHOTS stays 0).",
        "PROPOSAL: no cursor at all in WEAPON mode (the mouse turns the look and the bore with it); the banner names how to leave it."])

# ── 34 · weapon mode, SINGLE, one press = one shot ─────────────────────────────────────────────────────
x, y = head(1, "34 · WEAPON mode, SINGLE — one press, one shot (D-196); the strike on the face",
            "Scope: the crosshair red (it fires), MODE SINGLE, SHOTS 1, STEADY just before the press, the strike on the paper face (the world, not the HUD).")
scene(x, y, holes=((3, -2),)); crosshair(x, y, "SINGLE"); status(x, y, "SINGLE", 1); steadiness(x, y, 0.4, 0.13); banner(x, y, True)
chips(x, y, True); compass_ctx(x, y); unit_lines(x, y)
legend(x, y, "the crosshair RED (the lever would fire) · MODE SINGLE (green) · SHOTS 1 (the device's own count of what it fired) · STEADY 0.4 mil · TRIGGER not lit (released: "
             "a held SINGLE fires once, the next shot needs a new press)",
       "compass · unit lines · the strike on the face is the WORLD (the round through the whole chain: device → his brain → the one fire path)",
       ["Judged by dv-rifle-crosshair: the hit and its zone (ArcheryScoring on the face), and 'Single ⇒ one shot per press'.",
        "No spread is added: the round leaves along the bore line (D-193); the trainee's hold is the only error."])

# ── 35 · weapon mode, AUTO held ────────────────────────────────────────────────────────────────────────
x, y = head(2, "35 · WEAPON mode, AUTO — the trigger held, rounds while it is held; STEADY worsens",
            "Scope: the crosshair red, MODE AUTO (red), SHOTS counting, STEADY in the red (the recoil climbs the line), TRIGGER lit.")
scene(x, y, holes=((2, 1), (-4, -6), (6, -11), (-1, -15))); crosshair(x, y, "AUTO"); status(x, y, "AUTO", 7); steadiness(x, y, 2.3, 0.8); banner(x, y, True)
chips(x, y, True, lit="TRIGGER"); compass_ctx(x, y); unit_lines(x, y)
legend(x, y, "MODE AUTO (red) · SHOTS 7 · STEADY 2.3 mil, the bar red · TRIGGER lit while held — the rounds go while it is held (his brain fires the weapon's own rate)",
       "compass · unit lines · the climbing group on the face (the world)",
       ["PROPOSAL: the bar's bands — green < 1 mil, amber < 2, red above (one mil ≈ 10 cm at 100 m)."])

# ── 36 · POINT mode ────────────────────────────────────────────────────────────────────────────────────
x, y = head(3, "36 · POINT mode (P) — the HUD is clickable again; LMB on MODE steps the lever",
            "Scope: the POINT banner, the cursor free, the hover frame on MODE, the crosshair dimmed — the rifle does not fire from this mode. Paused here: the lever still steps (device-local).")
scene(x, y, holes=((3, -2),)); crosshair(x, y, "POINT"); status(x, y, "SINGLE", 1); steadiness(x, y, 0.5, 0.17); banner(x, y, False)
r = chips(x, y, False, hover="MODE"); compass_ctx(x, y); unit_lines(x, y)
cx_, cy_, w_ = r["MODE"]; cursor(cx_ + w_ - 10, cy_ + 16, "hand")
toolbar_paused(x, y)
legend(x, y, "the POINT banner (white) · the cursor free with the hand on MODE and its hover frame (gold) · the crosshair dimmed · a click on MODE steps SAFE → SINGLE → AUTO → SAFE, "
             "exactly the press the key Y or a replica's lever makes; in a PAUSE it still steps (device state), and a trigger press in a pause is refused (DCP-3: a world effect)",
       "the toolbar's run controls (paused) · compass · unit lines",
       ["The same PanelButtons and hover as every device (D-122); only WEAPON mode turns them off and gives LMB to the trigger (D-197).",
        "PROPOSAL: a rifle view opens in WEAPON mode; P toggles, the mode is the station's (local), never the device's."], dy=34)

os.makedirs("docs/designs/devices/mockups", exist_ok=True)
s.save("docs/designs/devices/mockups/devices-hud-rifle.svg")
print("wrote docs/designs/devices/mockups/devices-hud-rifle.svg")
