#!/usr/bin/env python3
"""Mockup for docs/designs/training/DESIGN_Training_Data_And_Rules.md §50 — PLANS MAINTAINED IN THE WEB APP (CE-3567, R-3125).

    python3 scripts/gen-training-plans-mockup.py     # -> docs/designs/training/mockups/training-web-plans.svg

SCOPE (R-4151):
  SPECIFIES  W9 a trainee's plan progress and release-a-step · W10 the Audit page.
             W5 the Plans list · W6 the plan editor (settings, parts and steps, the step form with the unlock rule form, draft / publish, problems)
             · W7 the step picker (training scenarios and courses from the content) · W8 the trainee page's Plans card and the Scenarios page's pickers.
  CONTEXT    the app bar and the navigation drawer as built (§37, W1-W4) - unchanged except that Plans is now enabled.
  PROPOSAL   every layout and wording; the people and plan contents are invented examples (drawn after the seeded nav-basic and dr-basic).
Drawn in the web app's DARK palette (CE-6523, MainLayout.razor: the HROT UI colours), the same helpers as W1-W4 (scripts/gen-training-mockups.py).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mockup_kit import Svg, C, FA, text_width

GRAD = 0xf19d; CLIP = 0xf46c; CHEVRON_R = 0xf054; GRIP = 0xf58e; UPLOAD = 0xf093; FILE_IMPORT = 0xf56f; BOX_ARCHIVE = 0xf187
MP = "#5AA9FF"; MBAR = "#294A7A"; MBG = "#0F0F0F"; MCARD = "#1A1A1E"; MDRAWER = "#141416"; MSEL = "#20263A"; MTX = "#FFFFFF"; MSUB = "#C8C8D0"; MLINE = "#3A3A44"   # CE-6523 dark palette
GOOD = "#43A047"; WARN = "#FB8C00"; BAD = "#E53935"; INFOC = "#1E88E5"

W, H = 1460, 2220
s = Svg(W, H, "Training web app — PLANS: list, edit, publish, assign  (DESIGN_Training_Data_And_Rules §50, CE-3567, R-3125)",
        "Dark palette as built (CE-6523) · full colour = SPECIFIED · the app bar and drawer are CONTEXT, unchanged except Plans enabled · people and plan contents are invented examples.")
COL = (30, 750)


def para(x, y, t, c, sz=11, w=650, lead=13.5):
    words, line = t.split(), ""
    for wd in words:
        if text_width(line + " " + wd, sz) > w and line:
            s.text(x, y, line, c, sz); y += lead; line = wd
        else:
            line = (line + " " + wd).strip()
    if line: s.text(x, y, line, c, sz); y += lead
    return y


def head(x, y, title, scope):
    s.text(x, y, title, "#E8E8EE", 13.5, weight="bold")
    return para(x, y + 18, scope, C.NOTE, 11, 660) + 4


def legend(x, y, specs, notes=()):
    s.text(x, y, "SPECIFIES", C.GREEN, 10.5, weight="bold"); y = para(x + 66, y, specs, C.SUB, 11, 600)
    for n in notes: y = para(x, y + 2, n, C.PEND if n.startswith("PROPOSAL") else C.NOTE, 10.5, 660)
    return y


def mpage(x, y, w, h, title, active, who="Maj. Jana Horáková · Admin"):
    s.rect(x, y, w, h, MBG, stroke="#3A3A44")
    s.rect(x, y, w, 40, MBAR); s.glyph(GRAD, x + 14, y + 12, "#FFFFFF", 16); s.text(x + 40, y + 26, "HROT Training", "#FFFFFF", 14, weight="bold")
    s.text(x + w - 16, y + 26, who, "#FFFFFF", 12, "end")
    s.rect(x, y + 40, 150, h - 40, MDRAWER, stroke=MLINE)
    for i, (nm, g) in enumerate((("Units", FA.USERS), ("Trainees", FA.USER), ("Scenarios", FA.TARGET), ("Plans", FA.LIST_CHECK), ("Audit", CLIP))):
        yy = y + 54 + i * 34
        if nm == active: s.rect(x + 6, yy - 6, 138, 28, MSEL, rx=4)
        dis = False
        s.glyph(g, x + 16, yy, MP if nm == active else ("#BDBDBD" if dis else MSUB), 13)
        s.text(x + 38, yy + 12, nm, MP if nm == active else ("#BDBDBD" if dis else MTX), 12.5)
    s.text(x + 168, y + 66, title, MTX, 17)
    return x + 168, y + 80


def mcard(x, y, w, h, title=None):
    s.rect(x + 1, y + 2, w, h, "#000000", rx=4); s.rect(x, y, w, h, MCARD, rx=4)
    if title: s.text(x + 14, y + 22, title, MTX, 13, weight="bold")


def mchip(x, y, label, fg, bg, g=None):
    w = text_width(label, 11) + 16 + (14 if g else 0); s.rect(x, y, w, 18, bg, rx=9)
    if g: s.glyph(g, x + 7, y + 4, fg, 10)
    s.text(x + w / 2 + (7 if g else 0), y + 13, label, fg, 11, "middle"); return w


def mbtn(x, y, w, label, primary=True, g=None, col=MP, dis=False):
    col = "#BDBDBD" if dis else col
    s.rect(x, y, w, 30, col if primary else MCARD, rx=4, stroke=None if primary else col)
    fg = "#FFFFFF" if primary else col
    if g: s.glyph(g, x + 10, y + 9, fg, 12)
    s.text(x + w / 2 + (8 if g else 0), y + 20, label.upper(), fg, 11.5, "middle", "bold")


def mselect(x, y, w, label, value):
    s.text(x, y, label, MSUB, 10.5); s.line(x, y + 24, x + w, y + 24, "#6E6E80", 1.2); s.text(x, y + 19, value, MTX, 12)
    s.raw(f"<path d='M{x + w - 12} {y + 12} l5 5 l5 -5' stroke='{MSUB}' stroke-width='1.5' fill='none'/>")


def mcheck(x, y, on, label):
    s.rect(x, y, 14, 14, MP if on else MCARD, rx=2, stroke=MP if on else "#757575")
    if on: s.raw(f"<path d='M{x + 3} {y + 7} l3 3 l6 -6' stroke='#FFFFFF' stroke-width='2' fill='none'/>")
    s.text(x + 22, y + 12, label, MTX, 12)


PW, PH = 680, 560
# ── W5 · the Plans list ─────────────────────────────────────────────────────────────────────────────────
x, y = COL[0], 70
y = head(x, y, "W5 · PLANS — every plan, its version, who is on it, and what needs attention",
         "Scope: the list (a MudDataGrid). Everyone signed in sees it; only an Admin sees New plan and the row actions.")
cx, cy = mpage(x, y, PW, PH, "Plans", "Plans")
mbtn(cx + 352, cy - 36, 124, "New plan", g=FA.PLUS)
mcard(cx, cy, 476, 330)
for nm, dx in [("Plan", 0), ("Ver.", 196), ("Steps", 236), ("Trainees", 282), ("Status", 342)]: s.text(cx + 14 + dx, cy + 24, nm, MSUB, 11.5, weight="bold")
s.line(cx + 8, cy + 32, cx + 468, cy + 32, MLINE)
rows = [("Checkpoint navigation — basic", "nav-basic", 3, 4, 18, [("draft", WARN, FA.PEN)]),
        ("Marksmanship — rifle, basic", "mk-basic", 2, 12, 27, []),
        ("Drone operator — basic", "dr-basic", 1, 6, 4, [("2 problems", BAD, FA.WARNING)]),
        ("Fire control — courses", "fc-courses", 1, 9, 0, [("newer installed", INFOC, FILE_IMPORT)]),
        ("Marksmanship — test lane", "mk-test", 4, 4, 0, [("retired", "#757575", BOX_ARCHIVE)])]
ry = cy + 52
for nm, pid, v, st, tr, chips in rows:
    s.text(cx + 14, ry, nm, MTX if chips[:1] != [("retired", "#757575", BOX_ARCHIVE)] else MSUB, 12); s.text(cx + 14, ry + 15, pid, MSUB, 10.5)
    s.text(cx + 210, ry, f"v{v}", MTX, 12); s.text(cx + 250, ry, str(st), MTX, 12); s.text(cx + 296, ry, str(tr), MTX, 12)
    xx = cx + 356
    for lab, col, g in chips: xx += mchip(xx, ry - 12, lab, "#FFFFFF", col, g) + 4
    s.glyph(CHEVRON_R, cx + 456, ry - 9, MSUB, 11)
    s.line(cx + 8, ry + 24, cx + 468, ry + 24, MLINE); ry += 52
mcheck(cx + 14, cy + 304, False, "Show retired plans")
s.text(cx + 462, cy + 316, "5 plans", MSUB, 11, "end")
mcard(cx, cy + 342, 476, 96, "New plan")
mselect(cx + 14, cy + 376, 140, "Id (fixed once created)", "nav-adv")
mselect(cx + 170, cy + 376, 200, "Name", "Checkpoint navigation — advanced")
mbtn(cx + 386, cy + 388, 76, "Create")
y = legend(x, y + PH + 14, "the plan GRID: name and id, the published version, its step count, how many trainees have it assigned, and status chips — DRAFT (an unpublished edit exists), N PROBLEMS (the published plan fails the checks: a hand-edited or seeded file, PE-4), NEWER INSTALLED (the installed copy from the release differs, PE-6), RETIRED (hidden unless asked) · NEW PLAN: id (safe characters, unique, fixed) and name — it creates an empty DRAFT, nothing a trainee sees",
           ["⭐ A row opens W6. An Instructor sees the same grid read-only (no New plan, W6 without Save / Publish).",
            "PROPOSAL: the New plan form is a MudDialog; drawn inline here to show its two fields."])

# ── W6 · the plan editor ─────────────────────────────────────────────────────────────────────────────────
x, y = COL[1], 70
y = head(x, y, "W6 · PLANS ▸ nav-basic — the editor: settings, parts and steps, a step's form, draft and publish",
         "Scope: one plan. Edits go to the DRAFT (Save draft); trainees keep the published version until Publish (PE-3).")
cx, cy = mpage(x, y, PW, PH + 160, "Checkpoint navigation — basic", "Plans")
mchip(cx + 300, cy - 30, "v3 published", "#FFFFFF", GOOD); mchip(cx + 388, cy - 30, "draft · 14:02", "#FFFFFF", WARN)
mbtn(cx + 0, cy + 2, 110, "Save draft", False, g=FA.PEN); mbtn(cx + 118, cy + 2, 104, "Publish", g=UPLOAD); mbtn(cx + 230, cy + 2, 96, "Discard", False, col=BAD)
mbtn(cx + 334, cy + 2, 142, "Retire plan", False, g=BOX_ARCHIVE, col="#757575")
cy += 44
mcard(cx, cy, 476, 86, "Settings")
mselect(cx + 14, cy + 34, 110, "Recommend", "in order")
mselect(cx + 136, cy + 34, 96, "Rehearsal when", "ready")
mselect(cx + 244, cy + 34, 60, "Suggest", "3")
mselect(cx + 316, cy + 34, 60, "Stale days", "21")
mcheck(cx + 390, cy + 48, False, "Guided")
cy += 98
# parts and steps (left) + the step form (right)
mcard(cx, cy, 196, 330, "Parts and steps")
items = [(0, "Level 1", "always"), (1, "N-1 three checkpoints", "always"), (1, "N-2 qualification", "any of 2"),
         (0, "Level 2", "level 1 held"), (1, "N-3 five checkpoints", "always"), (1, "N-4 qualification", "any of 2"), (1, "N-5 night (new)", "step passed")]
iy = cy + 44
for depth, lab, sub in items:
    sel = lab.startswith("N-4")
    if sel: s.rect(cx + 6, iy - 14, 184, 34, MSEL, rx=4)
    s.glyph(GRIP, cx + 12 + depth * 14, iy - 9, "#BDBDBD", 10)
    s.text(cx + 26 + depth * 14, iy, lab, MP if sel else MTX, 11.5 if depth else 12, weight="normal" if depth else "bold")
    s.text(cx + 26 + depth * 14, iy + 13, sub, MSUB, 10)
    iy += 38
s.glyph(FA.PLUS, cx + 14, cy + 306, MP, 11); s.text(cx + 30, cy + 316, "PART", MP, 11, weight="bold")
s.glyph(FA.PLUS, cx + 86, cy + 306, MP, 11); s.text(cx + 102, cy + 316, "STEP", MP, 11, weight="bold")
fx = cx + 206
mcard(fx, cy, 270, 330, "Step N-4")
s.glyph(FA.LOCK, fx + 76, cy + 10, MSUB, 11); s.text(fx + 92, cy + 21, "id fixed: it has 31 attempts", MSUB, 10)
s.text(fx + 14, cy + 46, "Runs", MSUB, 10.5)
s.raw(f"<circle cx='{fx + 22}' cy='{cy + 62}' r='6' fill='none' stroke='{MP}' stroke-width='2'/><circle cx='{fx + 22}' cy='{cy + 62}' r='3' fill='{MP}'/>")
s.text(fx + 34, cy + 66, "Scenario", MTX, 12)
s.raw(f"<circle cx='{fx + 112}' cy='{cy + 62}' r='6' fill='none' stroke='#757575' stroke-width='2'/>"); s.text(fx + 124, cy + 66, "Course (episode)", MTX, 12)
s.rect(fx + 14, cy + 78, 242, 46, "#141418", rx=4, stroke=MLINE)
s.text(fx + 22, cy + 96, "N-4 Five checkpoints — qualif.", MTX, 11.5)
s.text(fx + 22, cy + 114, "navigation · level 2 · rehearsal · 3 skills", MSUB, 10.5)
s.text(fx + 248, cy + 96, "CHANGE", MP, 10.5, "end", "bold")
s.text(fx + 14, cy + 146, "Unlocks when", MSUB, 10.5)
mselect(fx + 96, cy + 132, 84, "", "any of")
rules = [("Proficiency", "skills of N-3 ≥ ready"), ("Released", "by an instructor")]
ry = cy + 176
for kind, val in rules:
    s.rect(fx + 14, ry - 14, 242, 30, "#141418", rx=4, stroke=MLINE)
    s.text(fx + 22, ry + 5, kind, MTX, 11.5, weight="bold"); s.text(fx + 104, ry + 5, val, MTX, 11.5)
    s.glyph(FA.XMARK, fx + 240, ry - 4, MSUB, 11); ry += 36
s.glyph(FA.PLUS, fx + 16, ry - 8, MP, 11); s.text(fx + 32, ry + 2, "RULE", MP, 11, weight="bold")
s.text(fx + 100, ry + 2, "{ } EDIT AS JSON", MSUB, 10.5, weight="bold")
mcheck(fx + 14, cy + 270, False, "Needs sticks (a pad)")
s.text(fx + 14, cy + 312, "⭐ a rehearsal also waits for its cool-down (§5.4)", MSUB, 10)
cy += 342
mcard(cx, cy, 476, 104, "Problems in the draft")
probs = [(BAD, FA.CIRCLE_XMARK, "N-5: scenario training/navigation/nav-n5-night was not found"),
         (BAD, FA.CIRCLE_XMARK, "N-5 unlock: stepPassed names N-9, which is not in this plan"),
         (WARN, FA.WARNING, "Removing N-2 drops 12 attempts of 9 trainees from their progress")]
py = cy + 46
for col, g, t in probs:
    s.glyph(g, cx + 16, py - 11, col, 12); s.text(cx + 36, py, t, MTX, 11.5); py += 20
s.text(cx + 462, cy + 22, "Publish needs no errors", MSUB, 10.5, "end")
y = legend(x, y + PH + 160 + 14, "the version chips (published vN · draft and when saved) · SAVE DRAFT, PUBLISH (makes vN+1, refused while errors remain), DISCARD (the draft), RETIRE · SETTINGS: the recommender's policy and knobs and Guided (§13) · PARTS AND STEPS: a tree with drag handles, each row with its unlock in words, + PART / + STEP · the STEP FORM: id (fixed once it has attempts), Scenario or Course, the picked content as a card (title, area, level, kind, skill count) with CHANGE (W7), the UNLOCK RULE as any-of / all-of over rule rows (Always · Step passed · Proficiency · Level held · Part complete · Released · Met malfunctions), EDIT AS JSON for anything deeper, Needs sticks · PROBLEMS: errors block Publish, warnings do not",
           ["⭐ Every problem comes from ONE check in the service (PE-4) — the same check marks the list's N PROBLEMS chip.",
            "PROPOSAL: a course step's form shows Course + Host (W7 picks both); Args stay EDIT AS JSON."])

# ── W7 · the step picker ─────────────────────────────────────────────────────────────────────────────────
x, y = COL[0], 840
y = head(x, y, "W7 · PLANS ▸ nav-basic ▸ N-5 ▸ Change — pick a training scenario or a course from the content",
         "Scope: the picker dialog. It lists what the content holds (PE-5), so a step can never name a path that is not there.")
cx, cy = mpage(x, y, PW, 520, "Checkpoint navigation — basic", "Plans")
s.rect(cx - 10, cy - 40, 496, 470, "#000000", op=0.18)
mcard(cx, cy - 26, 476, 446, "Pick what the step runs")
s.rect(cx + 14, cy + 10, 448, 30, "#141418", rx=4, stroke=MLINE); s.glyph(FA.SEARCH, cx + 24, cy + 19, MSUB, 12); s.text(cx + 44, cy + 30, "night", MTX, 12)
mselect(cx + 14, cy + 50, 120, "Kind", "Scenarios"); mselect(cx + 150, cy + 50, 120, "Area", "navigation"); mselect(cx + 286, cy + 50, 80, "Level", "any")
for nm, dx in [("Title", 0), ("Area · level", 236), ("Kind", 330), ("Skills", 396)]: s.text(cx + 14 + dx, cy + 110, nm, MSUB, 11.5, weight="bold")
s.line(cx + 8, cy + 118, cx + 468, cy + 118, MLINE)
picks = [("N-5 Night navigation", "training/navigation/nav-n5-night-3cp", "nav · 2", "training", "3", True),
         ("N-6 Night — qualification", "rehearsal/navigation/nav-n6-night-3cp", "nav · 2", "rehearsal", "3", False),
         ("N-1 Three checkpoints", "training/navigation/nav-n1-three-checkpoints", "nav · 1", "training", "2", False)]
py = cy + 140
for t, p, al, k, sk, sel in picks:
    if sel: s.rect(cx + 8, py - 16, 460, 40, MSEL, rx=4)
    s.text(cx + 14, py, t, MP if sel else MTX, 12); s.text(cx + 14, py + 15, p, MSUB, 10)
    s.text(cx + 250, py, al, MTX, 11.5); s.text(cx + 344, py, k, MTX, 11.5); s.text(cx + 410, py, sk, MTX, 11.5); py += 46
s.rect(cx + 14, cy + 282, 448, 80, "#141418", rx=4, stroke=MLINE)
s.text(cx + 24, cy + 302, "N-5 Night navigation", MTX, 12, weight="bold")
s.text(cx + 24, cy + 320, "What: three checkpoints after dusk, NVG allowed", MSUB, 11)
s.text(cx + 24, cy + 338, "Skills: nav.route · nav.pace · nav.map-read", MSUB, 11)
s.text(cx + 24, cy + 356, "Judge: all three checkpoints in 25 minutes", MSUB, 11)
mbtn(cx + 278, cy + 380, 86, "Cancel", False); mbtn(cx + 372, cy + 380, 90, "Pick")
y = legend(x, y + 520 + 14, "a SEARCH box and KIND (Scenarios · Courses), AREA and LEVEL filters · the CONTENT GRID: title and path, area and level, kind (training / rehearsal / course), skill count · the selected entry's What / Skills / Judge from its header (§27) · PICK writes the step's scenario, or for a course its episode + host",
           ["⭐ The list comes from the service (ListContentAsync), read from the same headers the station resolves — one catalogue (HeaderStepCatalog).",
            "PROPOSAL: a course's host is preselected as the one scenario that names the course; else a second pick from the host scenarios."])

# ── W8 · assignment and the Scenarios pickers ───────────────────────────────────────────────────────────
x, y = COL[1], 840 + 160
y = head(x, y, "W8 · TRAINEES ▸ Plans card · SCENARIOS ▸ the plan and step pickers",
         "Scope: two small changes to built pages (W2, W4): assign plans on the trainee page; pick a plan and step instead of typing ids.")
cx, cy = mpage(x, y, PW, 360, "Pvt. Adam Král · CZ-104-88213 · 2nd Coy", "Trainees", who="Sgt. Petr Novák · Instructor")
s.rect(cx, cy, 476, 40, MCARD, stroke="#3A3A44", dash="4 3"); s.text(cx + 238, cy + 25, "levels · proficiency · rehearsal cards (W2, unchanged)", "#9E9E9E", 11, "middle")
mcard(cx, cy + 52, 476, 100, "Plans")
xx = cx + 14
for lab in ("Checkpoint navigation — basic", "Marksmanship — rifle, basic"):
    w = mchip(xx, cy + 84, lab + "   ✕", "#FFFFFF", MP); xx += w + 6
mselect(cx + 14, cy + 112, 280, "Add a plan", "Drone operator — basic")
mbtn(cx + 306, cy + 118, 76, "Add")
mcard(cx, cy + 164, 476, 104, "Scenario statistics")
mselect(cx + 14, cy + 196, 210, "Plan", "Marksmanship — rifle, basic")
mselect(cx + 240, cy + 196, 150, "Step", "M-6 Qualification")
mbtn(cx + 400, cy + 202, 62, "Open")
s.text(cx + 14, cy + 252, "(drawn here for space: it is the Scenarios page, W4's entry)", MSUB, 10.5)
y = legend(x, y + 360 + 14, "the TRAINEE PAGE gains a PLANS card: a chip per assigned plan with ✕ to unassign, and ADD from the not-retired plans (AssignPlanAsync, already built; each writes planAssign / planUnassign, T-57) · NEW TRAINEE (W3) gains the same plan multi-select (NewTrainee.Plans, already in the contract) · the SCENARIOS page's two typed fields become a PLAN select and a STEP select",
           ["⭐ Both are scoped as today: an Instructor assigns within his units; any signed-in instructor may assign (PE-8)."])


# ── W9 · a trainee's plan progress, release a step ─────────────────────────────────────────────────────────
x, y = COL[0], 1540
y = head(x, y, "W9 · TRAINEES ▸ Pvt. Adam Král ▸ Plans — where he is in each plan, why a step is shut, and release it",
         "Scope: a tab on the trainee page (W2): the SAME offer the station shows him (§13), read by the instructor; RELEASE on a step or a level.")
cx, cy = mpage(x, y, PW, 600, "Pvt. Adam Král · CZ-104-88213 · 2nd Coy", "Trainees", who="Sgt. Petr Novák · Instructor")
for i, (lab, on) in enumerate((("Overview", False), ("Plans", True), ("Attempts", False))):
    s.text(cx + 14 + i * 96, cy + 4, lab.upper(), MP if on else MSUB, 11.5, weight="bold")
    if on: s.rect(cx + 8 + i * 96, cy + 12, 70, 2, MP)
mcard(cx, cy + 26, 476, 324, "Checkpoint navigation — basic · v3")
s.text(cx + 462, cy + 48, "recommended next: N-4", MP, 11, "end")
states = [("N-1 three checkpoints", "passed · 3 GO", GOOD, FA.CIRCLE_CHECK, None),
          ("N-2 qualification", "passed · GO 14 Nov", GOOD, FA.CIRCLE_CHECK, None),
          ("N-3 five checkpoints", "open · proficiency 0.71", INFOC, FA.CIRCLE, None),
          ("N-4 qualification", "locked · skills of N-3 below ready (0.71 < 0.80)", WARN, FA.LOCK, "Release step"),
          ("N-5 night", "locked · needs N-4 passed", "#757575", FA.LOCK, "Release step")]
sy = cy + 78
for nm, st, col, g, act in states:
    s.glyph(g, cx + 16, sy - 11, col, 13); s.text(cx + 38, sy, nm, MTX, 12); s.text(cx + 38, sy + 15, st, MSUB, 10.5)
    if act: s.rect(cx + 368, sy - 14, 94, 26, MCARD, rx=4, stroke=MP); s.text(cx + 415, sy + 3, act.upper(), MP, 10, "middle", "bold")
    s.line(cx + 8, sy + 26, cx + 468, sy + 26, MLINE); sy += 48
s.text(cx + 14, cy + 338, "Level 2 held: no — ", MSUB, 11); s.text(cx + 120, cy + 338, "RELEASE LEVEL 2", MP, 11, weight="bold")
mcard(cx, cy + 362, 476, 130, "Release N-4 — Pvt. Adam Král")
s.text(cx + 14, cy + 410, "Reason (required)", MSUB, 10.5); s.line(cx + 14, cy + 434, cx + 460, cy + 434, MP, 1.4)
s.text(cx + 14, cy + 430, "passed the same course on the live range 9 Dec", MTX, 12)
s.text(cx + 14, cy + 456, "Opens N-4 now; recorded as a release event (Audit).", MSUB, 10.5)
mbtn(cx + 278, cy + 452, 86, "Cancel", False); mbtn(cx + 372, cy + 452, 90, "Release")
y = legend(x, y + 600 + 14, "a PLANS tab on the trainee page: per assigned plan its version and the recommended next step, then every step with its STATE as the station computes it — passed (how), open (proficiency), locked or gated WITH THE REASON (the unlock evaluator's own sentence) — and RELEASE STEP on a shut step, RELEASE LEVEL for the part's level · the release dialog: a required reason; it writes a release event naming the PLAN and STEP",
           ["⭐ No second computation: the tab is the trainee's own offer (OffersOf) read through IInstructorService (PE-14).",
            "PROPOSAL: a rehearsal step gated by its cool-down (§5.4) shows the time left; a release opens it at once, cool-down included (RE-5, §23)."])

# ── W10 · the Audit page ───────────────────────────────────────────────────────────────────────────────────
x, y = COL[1], 1540
y = head(x, y, "W10 · AUDIT — who did what, when, to whom (every instructor action is an event, T-57)",
         "Scope: the Audit page (the drawer item, enabled): the events across the instructor's scope, filtered; read-only.")
cx, cy = mpage(x, y, PW, 600, "Audit", "Audit", who="Maj. Jana Horáková · Admin")
mselect(cx, cy + 6, 110, "From", "1 Dec 2026"); mselect(cx + 124, cy + 6, 110, "To", "12 Dec 2026")
mselect(cx + 248, cy + 6, 110, "Kind", "all"); mselect(cx + 372, cy + 6, 104, "By", "anyone")
mcard(cx, cy + 40, 476, 340)
for nm, dx in [("When", 0), ("By", 90), ("Action", 190), ("Subject", 300)]: s.text(cx + 14 + dx, cy + 64, nm, MSUB, 11.5, weight="bold")
s.line(cx + 8, cy + 72, cx + 468, cy + 72, MLINE)
ev = [("12 Dec 14:05", "J. Horáková", "plan published", "nav-basic v4", MP),
      ("12 Dec 11:40", "P. Novák", "step released", "A. Král · N-4", GOOD),
      ("11 Dec 09:12", "P. Novák", "PIN reset", "T. Šimek", WARN),
      ("10 Dec 16:30", "P. Novák", "plan assigned", "O. Veselý · dr-basic", INFOC),
      ("10 Dec 16:29", "P. Novák", "trainee created", "O. Veselý", INFOC),
      ("9 Dec 08:02", "J. Horáková", "plan retired", "mk-test v5", "#757575")]
ey = cy + 96
for w, b, a, sb, col in ev:
    s.text(cx + 14, ey, w, MTX, 11.5); s.text(cx + 104, ey, b, MTX, 11.5)
    mchip(cx + 204, ey - 13, a, "#FFFFFF", col); s.text(cx + 314, ey, sb, MTX, 11.5)
    s.line(cx + 8, ey + 14, cx + 468, ey + 14, MLINE); ey += 40
s.text(cx + 14, cy + 352, "a row with a reason shows it on hover: \"passed the same course on the live range 9 Dec\"", MSUB, 10.5)
y = legend(x, y + 600 + 14, "FROM / TO, KIND and BY filters · the EVENT GRID: when, by whom, the action as a coloured chip, the subject (trainee, plan, step) · a reason (release, level set) on hover",
           ["⭐ The rows are the store's ProgressEvents (trainee events and the plan events of PE-13); scope as everywhere: an Instructor sees his units' trainees and every plan event (PE-15).",
            "PROPOSAL: export to CSV later; not in this slice."])

OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "designs", "training", "mockups")
s.save(os.path.join(OUT_DIR, "training-web-plans.svg"))
print(os.path.join(OUT_DIR, "training-web-plans.svg"))
