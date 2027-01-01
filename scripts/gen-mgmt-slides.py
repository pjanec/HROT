#!/usr/bin/env python3
"""The HROT management deck: 12 overview infographics, the README told visually (16:9 SVG).

    python3 scripts/gen-mgmt-slides.py            # -> docs/presentation/mgmt/*.svg

Reuses the drawing helpers of scripts/gen-pitch-diagrams.py (the technical deck). Every claim comes from README.md;
the capability map shows the README's status marks.
"""
import importlib.util
import math
import os

_here = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("pitch", os.path.join(_here, "gen-pitch-diagrams.py"))
P = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(P)
P.OUT = os.path.join(_here, "..", "docs", "presentation", "mgmt")
Svg, INK, SUB, MUTED, LINE = P.Svg, P.INK, P.SUB, P.MUTED, P.LINE
BLUE, BLUE_BG, ORANGE, ORANGE_BG = P.BRAIN, P.BRAIN_BG, P.MUSCLE, P.MUSCLE_BG
GREEN, GREEN_BG, PURPLE, PURPLE_BG, GREY, GREY_BG = P.GOOD, P.GOOD_BG, P.CUST, P.CUST_BG, P.WIRE, P.WIRE_BG
AMBER = "#D9A21B"


def icon(s, cx, cy, r, glyph, c, bg):
    s.raw(f"<circle cx='{cx}' cy='{cy}' r='{r}' fill='{bg}' stroke='{c}' stroke-width='2.5'/>")
    s.text(cx, cy + r * 0.36, glyph, INK, int(r * 1.0), "middle")


def lines(s, x, y, text, c=SUB, sz=17, lead=25, anchor="start", weight="normal"):
    for j, ln in enumerate(text.split("\n")):
        s.text(x, y + j * lead, ln, c, sz, anchor, weight=weight)


# ── 1. HROT in one line ───────────────────────────────────────────────────────────────────────────────
def m01_title():
    s = Svg("HROT — in one line")
    s.text(800, 215, "HROT", INK, 120, "middle", weight="bold")
    s.text(800, 270, "High-Realism Operations Technology — a simulation engine for military training and analysis", SUB, 24, "middle")
    s.text(800, 360, "Forces that think.  A world that breaks.  Every run on the record.", BLUE, 36, "middle", weight="bold")
    pillars = [("🎖️", "Forces that think", "soldiers that react to fire,\ncover and stress — rifleman\nto battalion", BLUE, BLUE_BG),
               ("🧱", "A world that breaks", "breaches, craters, burning\nhouses, bridges laid and\nblown — at runtime", ORANGE, ORANGE_BG),
               ("🎮", "People in the loop", "trainees play any soldier,\ncrew or vehicle beside\nand against the AI", PURPLE, PURPLE_BG),
               ("🎞️", "Every run on record", "review during the action,\ndebrief after it, go live\nagain from any moment", GREEN, GREEN_BG)]
    for i, (g, t, d, c, bg) in enumerate(pillars):
        x = 60 + i * 375
        s.box(x, 440, 355, 330, "#FFFFFF", c, rx=16)
        icon(s, x + 177, 520, 46, g, c, bg)
        s.text(x + 177, 615, t, c, 24, "middle", weight="bold")
        lines(s, x + 177, 655, d, SUB, 18, 27, "middle")
    s.footer("Proven, not promised — every capability ships with scenarios the machine judges")
    s.save("01-hrot-in-one-line.svg")


# ── 2. what it is ─────────────────────────────────────────────────────────────────────────────────────
def m02_what_it_is():
    s = Svg("HROT — what it is")
    s.header("One simulation at the centre of the exercise", "Everything shares one world, one clock and one record")
    cx, cy = 800, 490
    spokes = [("🎖️", "AI forces", "from a rifleman\nto a battalion", BLUE, BLUE_BG),
              ("🗺️", "The world", "real terrain, weather,\ndamage that stays", ORANGE, ORANGE_BG),
              ("🎮", "Trainees", "play any unit, or train\nalone at a station", PURPLE, PURPLE_BG),
              ("🧑‍🏫", "The instructor", "control, injects,\nreview and scoring", GREEN, GREEN_BG),
              ("🖥️", "Your image generator", "any engine that reads DDS;\nDIS and HLA too", GREY, GREY_BG),
              ("🎞️", "The record", "every run, replayable\nand resumable", GREEN, GREEN_BG)]
    Rx, Ry = 520, 260
    for i, (g, t, d, c, bg) in enumerate(spokes):
        a = -math.pi / 2 + 2 * math.pi * i / len(spokes)
        x, y = cx + Rx * math.cos(a), cy + Ry * math.sin(a)
        s.raw(f"<line x1='{cx}' y1='{cy}' x2='{x:.0f}' y2='{y:.0f}' stroke='{c}' stroke-width='3' opacity='0.5'/>")
        s.box(x - 150, y - 62, 300, 124, "#FFFFFF", c, rx=14)
        icon(s, x - 105, y, 30, g, c, bg)
        s.text(x - 62, y - 14, t, c, 19, weight="bold")
        lines(s, x - 62, y + 12, d, SUB, 14, 20)
    s.raw(f"<circle cx='{cx}' cy='{cy}' r='118' fill='{BLUE}'/>")
    s.text(cx, cy - 12, "ONE", "#FFFFFF", 30, "middle", weight="bold")
    s.text(cx, cy + 26, "SIMULATION", "#FFFFFF", 30, "middle", weight="bold")
    s.footer("All in one process on a laptop, or spread over a cluster of machines — the same software either way")
    s.save("02-what-it-is.svg")


# ── 3. why it stands out ──────────────────────────────────────────────────────────────────────────────
def m03_why():
    s = Svg("HROT — why it stands out")
    s.header("Why HROT stands out", "Ten reasons, from the README")
    tiles = [("📚", "Ready-made behaviours", "about 190, battlefield and city —\nassign, no programming", BLUE, BLUE_BG),
             ("🤝", "Groups that act together", "squads, staffs, and police,\nmedics, firefighters at one scene", BLUE, BLUE_BG),
             ("🎖️", "AI that fights like soldiers", "driven by what each man\nsees and his stress — not scripts", BLUE, BLUE_BG),
             ("🧱", "A world that changes", "breaches, craters, bridges —\nevery station sees it at once", ORANGE, ORANGE_BG),
             ("🗺️", "Real places on demand", "OpenStreetMap or your terrain,\nevery house enterable", ORANGE, ORANGE_BG),
             ("🎮", "Trainees in the loop", "play any soldier, crew or\nvehicle beside the AI", PURPLE, PURPLE_BG),
             ("⏪", "Review without stopping", "rewind, show, resume live —\nbranch a what-if from any moment", GREEN, GREEN_BG),
             ("🪖", "Team to battalion", "whole units fought as numbers,\nsplit into soldiers on contact", BLUE, BLUE_BG),
             ("🎯", "Objective scoring", "measurable standards, each\ntraced to the moment that earned it", GREEN, GREEN_BG),
             ("🔌", "Fits your systems", "your image generator, DIS, HLA —\neven your own sensors and physics", GREY, GREY_BG)]
    for i, (g, t, d, c, bg) in enumerate(tiles):
        col, row = i % 5, i // 5
        x, y = 60 + col * 300, 150 + row * 320
        s.box(x, y, 285, 295, "#FFFFFF", c, rx=16)
        icon(s, x + 142, y + 75, 44, g, c, bg)
        s.text(x + 142, y + 165, t, c, 19, "middle", weight="bold")
        lines(s, x + 142, y + 205, d, SUB, 15, 24, "middle")
    s.footer("README.md — 'Why HROT stands out'")
    s.save("03-why-it-stands-out.svg")


# ── 4. what it covers ─────────────────────────────────────────────────────────────────────────────────
def m04_coverage():
    s = Svg("HROT — what it covers")
    s.header("Most of it built and proven — and every line says which", "Each capability of the README by its status mark: ✅ built and proven by its scenarios · 🚧 in development · 🧪 experimental")
    groups = [("THE FIGHT", BLUE, [("Individual soldier", 7, 0, 0), ("Squad and platoon", 6, 0, 0), ("Built-up areas", 6, 1, 0),
                                   ("Vehicles and armour", 8, 0, 0), ("Air and air defence", 7, 0, 0), ("Fires and obstacles", 6, 0, 0),
                                   ("Civilians", 5, 0, 0), ("Sensors and environment", 5, 0, 0), ("Aggregated units", 0, 0, 3), ("Sea and rivers", 11, 4, 0),
                                   ("Modern front", 6, 1, 0), ("Living City", 15, 2, 0)]),
              ("THE EXERCISE", GREEN, [("Running an exercise", 8, 0, 0), ("Mission planning", 6, 1, 0), ("Evaluation and scoring", 5, 1, 0),
                                      ("Authoring", 6, 0, 0)]),
              ("PEOPLE", PURPLE, [("Serious gaming", 10, 0, 0), ("Individual training", 12, 4, 0)]),
              ("PLATFORM", GREY, [("Integration", 8, 0, 0), ("Scale and determinism", 3, 0, 0), ("Quality", 5, 0, 0),
                                  ("LLM commanders", 0, 0, 9)])]
    y = 160
    for g, c, areas in groups:
        s.text(60, y + 26, g, c, 17, weight="bold")
        for i, (n, ok, dev, exp) in enumerate(areas):
            col, row = i % 5, i // 5
            x, yy = 230 + col * 266, y + row * 88
            s.box(x, yy, 250, 78, "#FFFFFF", c, rx=10, shadow=False)
            s.text(x + 14, yy + 28, n, INK, 15, weight="bold")
            bx = x + 14
            for k, col_ in ((ok, GREEN), (dev, AMBER), (exp, PURPLE)):
                for _ in range(k):
                    s.raw(f"<rect x='{bx}' y='{yy + 44}' width='9' height='22' rx='2' fill='{col_}'/>"); bx += 12
        y += ((len(areas) - 1) // 5 + 1) * 88 + 22
    for i, (lab, col_) in enumerate((("built and proven", GREEN), ("in development", AMBER), ("experimental", PURPLE))):
        x = 230 + i * 330
        s.raw(f"<rect x='{x}' y='{y + 4}' width='14' height='22' rx='2' fill='{col_}'/>")
        s.text(x + 24, y + 22, lab, INK, 18, weight="bold")
    s.footer("Itemised, with the proving scenario for every line: docs/CAPABILITIES.md")
    s.save("04-what-it-covers.svg")


# ── 4b. land, sea and air ─────────────────────────────────────────────────────────────────────────────
def m04b_land_sea_air():
    s = Svg("HROT — land, sea and air")
    s.header("Land, sea and air — in one world", "Boats, aircraft, drones and soldiers aboard moving vehicles share the same terrain, damage, sight and fire")
    tiles = [("⚓", "Sea and rivers", "boats find their way over sea,\nrivers and lakes; they fight,\nsink and land troops on a beach", "✅ navigation · damage · landings\n🚧 raids from a ship · gunboat duels", BLUE, BLUE_BG),
             ("✈️", "Airfields", "draw a runway; aircraft taxi,\ntake off, fly the task, land,\ngo round and park — no tower", "✅ take-off · landing · go-around\n🚧 return home · HQ sorties", ORANGE, ORANGE_BG),
             ("🚌", "Aboard", "troops ride and fight inside\na landing craft, on a boat's deck,\nin a bus or a transport aircraft", "✅ ride · walk · fire from inside\n🚧 a firefight on a moving bus", PURPLE, PURPLE_BG),
             ("📡", "The drone war", "soldiers hide and watch the sky;\nrecon, FPV and bomber drones;\njammers; drones in buildings", "✅ kill chain · jammers · drones in houses\n🚧 coordinated strikes · swarms", GREEN, GREEN_BG)]
    for i, (g, t, d, st, c, bg) in enumerate(tiles):
        x, y = 60 + i * 375, 150
        s.box(x, y, 355, 520, "#FFFFFF", c, rx=16)
        icon(s, x + 177, y + 85, 48, g, c, bg)
        s.text(x + 177, y + 185, t, c, 24, "middle", weight="bold")
        lines(s, x + 177, y + 235, d, SUB, 17, 27, "middle")
        lines(s, x + 177, y + 360, st, INK, 15.5, 26, "middle", weight="bold")
    s.box(60, 700, 1480, 80, GREEN_BG, GREEN, rx=12, shadow=False)
    s.text(800, 748, "One simulation: a boat's gun, a plane's bomb, a drone's burst and a rifleman's round all meet the same walls, armour and people", INK, 17, "middle", weight="bold")
    s.footer("README.md — 'Land, sea and air in one world' · every ✅ line proven by a scenario: docs/CAPABILITIES.md §2c, §2e, §10 · 🚧 in development")
    s.save("04b-land-sea-and-air.svg")


# ── 5. an exercise, end to end ────────────────────────────────────────────────────────────────────────
def m06_exercise():
    s = Svg("HROT — an exercise, end to end")
    s.header("An exercise, end to end — one continuous record", "Nothing is lost between the steps, and any moment can become a new start")
    steps = [("📝", "Plan", "missions per unit,\norders on the map", BLUE, BLUE_BG), ("🧪", "Rehearse", "a dry run;\njump to any time", BLUE, BLUE_BG),
             ("▶️", "Live", "recorded; injects\nand game master", ORANGE, ORANGE_BG), ("⏸️", "Review during", "pause, rewind,\nresume live", GREEN, GREEN_BG),
             ("🎞️", "Debrief", "any viewpoint,\ntimeline, scores", GREEN, GREEN_BG), ("🌿", "Branch", "what if he had\nturned left?", PURPLE, PURPLE_BG)]
    for i, (g, t, d, c, bg) in enumerate(steps):
        x = 60 + i * 247
        pts = f"{x},230 {x + 205},230 {x + 235},310 {x + 205},390 {x},390 {x + 30},310" if i else f"{x},230 {x + 205},230 {x + 235},310 {x + 205},390 {x},390"
        s.raw(f"<polygon points='{pts}' fill='{bg}' stroke='{c}' stroke-width='2.5'/>")
        s.text(x + 120, 295, g, INK, 34, "middle")
        s.text(x + 120, 345, t, c, 20, "middle", weight="bold")
        lines(s, x + 120, 450, d, SUB, 17, 26, "middle")
    s.raw(f"<path d='M 1355 515 C 1355 630, 700 640, 620 560' fill='none' stroke='{PURPLE}' stroke-width='3' stroke-dasharray='8 6' marker-end='url(#arP)'/>")
    s.text(1000, 668, "a branch is a new live exercise — the original record stays untouched", PURPLE, 18, "middle")
    s.box(60, 710, 1480, 80, GREEN_BG, GREEN, rx=12, shadow=False)
    s.text(800, 758, "Preview · Live · Review — armed once for the whole cluster and shown on every station", INK, 20, "middle", weight="bold")
    s.footer("README.md — 'Running an exercise', 'Mission planning'")
    s.save("05-an-exercise-end-to-end.svg")


# ── 6. people in the loop ─────────────────────────────────────────────────────────────────────────────
def m07_people():
    s = Svg("HROT — people in the loop")
    s.header("People in the loop — in the exercise, or alone at a station", "The same world, the same rules, the same record")
    s.box(60, 145, 700, 470, "#FFFFFF", PURPLE, rx=16)
    icon(s, 120, 205, 34, "🎮", PURPLE, PURPLE_BG)
    s.text(170, 215, "SERIOUS GAMING", PURPLE, 22, weight="bold")
    P.bullets(s, 95, 290, ["join a running exercise, pick a side and a unit", "fight in first person or over the shoulder",
                           "drive, gun, lead an AI squad from an order wheel", "the AI takes the unit back when he leaves",
                           "same physics, damage and rules as the AI", "one record for all — replayed from his own view"], INK, 19, 50, PURPLE)
    s.box(800, 145, 740, 470, "#FFFFFF", GREEN, rx=16)
    icon(s, 860, 205, 34, "🎯", GREEN, GREEN_BG)
    s.text(910, 215, "SELF-TRAINING, MANAGED", GREEN, 22, weight="bold")
    cyc = ["Plan", "Brief", "Run", "Judge", "Debrief", "Next step"]
    cx, cy, R = 1170, 400, 118
    for i, t in enumerate(cyc):
        a = -math.pi / 2 + 2 * math.pi * i / len(cyc)
        x, y = cx + R * 1.35 * math.cos(a), cy + R * math.sin(a)
        s.raw(f"<rect x='{x - 66:.0f}' y='{y - 24:.0f}' width='132' height='48' rx='24' fill='{GREEN_BG}' stroke='{GREEN}' stroke-width='2'/>")
        s.text(x, y + 7, t, GREEN, 18, "middle", weight="bold")
    s.text(cx, cy - 6, "at a station, with", SUB, 15, "middle"); s.text(cx, cy + 16, "real weapon replicas", SUB, 15, "middle")
    s.text(830, 600, "proficiency fades with time — the weakest skill comes next", SUB, 16)
    s.text(60, 665, "COURSES", INK, 18, weight="bold")
    built = ["marksmanship", "observation and designation", "land navigation", "drone operator", "emergency procedures", "crew cabins"]
    x = 180
    for b in built:
        w = s.pill(x, 645, "✅ " + b, GREEN, GREEN_BG, 14, mono=False) if False else None
        wd = len(b) * 8.6 + 54
        s.raw(f"<rect x='{x}' y='{645}' width='{wd:.0f}' height='30' rx='15' fill='{GREEN_BG}' stroke='{GREEN}'/>")
        s.text(x + 14, 666, "✅ " + b, INK, 15); x += wd + 12
    x = 180
    for b in ["drone flying course", "remote weapon station", "guided missile firing", "forward observer"]:
        wd = len(b) * 8.6 + 54
        s.raw(f"<rect x='{x}' y='{690}' width='{wd:.0f}' height='30' rx='15' fill='#FBF3DC' stroke='{AMBER}'/>")
        s.text(x + 14, 711, "🚧 " + b, INK, 15); x += wd + 12
    s.box(60, 740, 1480, 55, GREY_BG, GREY, rx=10, shadow=False)
    s.text(800, 775, "Instructors follow trainees, plans and progress in a web app", INK, 18, "middle", weight="bold")
    s.footer("README.md — 'Serious gaming', 'Individual training and self-training'")
    s.save("06-people-in-the-loop.svg")


# ── 7. your world, your systems ───────────────────────────────────────────────────────────────────────
def m08_your_world():
    s = Svg("HROT — your world, your systems")
    s.header("Your world, your systems", "HROT fits into what you already run — it does not ask you to replace it")
    cols = [("🗺️", "Your area", "from OpenStreetMap\nin minutes — or\nanother simulator's\nterrain, imported", "a town imports\nin seconds", ORANGE, ORANGE_BG),
            ("🖥️", "Your image generator", "Unreal is the first\nclient; any engine\nthat reads DDS can\nfollow the guide", "a seat per trainee", GREY, GREY_BG),
            ("🌐", "Your federation", "DIS 7 and HLA RPR\nfrom the same\ngateway: entities,\nfire, detonations", "one translation\nfor every protocol", BLUE, BLUE_BG),
            ("🧩", "Your models", "perception, motion and\nnavigation are\nreplaceable — HROT's\nare references", "keep your physics,\ntake our tactics", PURPLE, PURPLE_BG)]
    for i, (g, t, d, k, c, bg) in enumerate(cols):
        x = 60 + i * 375
        s.box(x, 150, 355, 560, "#FFFFFF", c, rx=16)
        icon(s, x + 177, 235, 50, g, c, bg)
        s.text(x + 177, 335, t, c, 22, "middle", weight="bold")
        lines(s, x + 177, 385, d, INK, 18, 28, "middle")
        s.raw(f"<line x1='{x + 40}' y1='560' x2='{x + 315}' y2='560' stroke='{LINE}' stroke-width='1.5'/>")
        lines(s, x + 177, 605, k, c, 18, 28, "middle", weight="bold")
    s.box(60, 730, 1480, 60, GREEN_BG, GREEN, rx=12, shadow=False)
    s.text(800, 768, "And every node answers an HTTP API — test harnesses and AI agents drive the real product", INK, 19, "middle", weight="bold")
    s.footer("README.md — 'Integration' · the SimNetGateway client guide and IDL make another engine a client")
    s.save("07-your-world-your-systems.svg")


# ── 8. scale, and a thinking enemy ────────────────────────────────────────────────────────────────────
def m09_scale_and_llm():
    s = Svg("HROT — from squad to battalion, and a thinking enemy")
    s.header("From squad to battalion — and an enemy that thinks", "Two experimental capabilities 🧪 that change what a small team can run")
    s.box(60, 150, 720, 640, "#FFFFFF", BLUE, rx=16)
    icon(s, 120, 210, 34, "🪖", BLUE, BLUE_BG)
    s.text(170, 220, "WHOLE UNITS, FOUGHT AS NUMBERS", BLUE, 21, weight="bold")
    stages = [("one entity", "per platoon, company\nor battalion"), ("on contact", "splits into its real\nsoldiers and vehicles"), ("later", "merges back —\nevery identity kept")]
    for i, (t, d) in enumerate(stages):
        x = 95 + i * 225
        n = [1, 9, 1][i]
        for k in range(n):
            px = x + 95 + (k % 3 - 1) * 34 if n > 1 else x + 95
            py = 330 + (k // 3 - 1) * 34 if n > 1 else 330
            r = 14 if n > 1 else 46
            s.raw(f"<circle cx='{px}' cy='{py}' r='{r}' fill='{BLUE}' opacity='{0.85 if n > 1 else 0.25}' stroke='{BLUE}' stroke-width='2'/>")
        if i < 2: s.arrow(x + 165, 330, x + 215, 330, BLUE, 3, "arB")
        s.text(x + 95, 440, t, INK, 18, "middle", weight="bold")
        lines(s, x + 95, 470, d, SUB, 15, 22, "middle")
    P.bullets(s, 95, 580, ["movement, detection and combat by probability", "killer–victim tables from the real weapon models",
                           "the same orders and reports as physical units", "at a fraction of the cost of individual units"], INK, 17, 44, BLUE)
    s.box(820, 150, 720, 640, "#FFFFFF", PURPLE, rx=16)
    icon(s, 880, 210, 34, "🧠", PURPLE, PURPLE_BG)
    s.text(930, 220, "AN LLM IN THE COMMANDER'S SEAT", PURPLE, 21, weight="bold")
    lv = [("Language model", "plans, adapts, explains", PURPLE, PURPLE_BG), ("Platoon and squads", "HROT's drills and SOPs", BLUE, BLUE_BG),
          ("Soldiers", "cover, fire, stress", BLUE, BLUE_BG)]
    for i, (t, d, c, bg) in enumerate(lv):
        y = 280 + i * 100
        s.box(880 + i * 25, y, 600 - i * 50, 76, bg, c, rx=12, shadow=False, dash="8 5" if i == 0 else None)
        s.text(905 + i * 25, y + 32, t, c, 19, weight="bold"); s.text(905 + i * 25, y + 58, d, SUB, 15)
    P.bullets(s, 855, 620, ["it knows only what its units report", "local — on the exercise's own hardware",
                            "an OPFOR that adapts to what the trainees do", "every decision explained for the debrief"], INK, 17, 40, PURPLE)
    s.footer("README.md — 'Higher echelons — aggregated units', 'A thinking opposing force'")
    s.save("08-scale-and-a-thinking-enemy.svg")


# ── 9. proven, not promised ──────────────────────────────────────────────────────────────────────────
def m10_proven():
    s = Svg("HROT — proven, not promised")
    s.header("Proven, not promised", "Every capability ships with scenarios the machine judges, run as regression tests")
    nums = [("1 000+", "scenarios judged\nby machine", GREEN), ("25 000+", "automated\ntests", ORANGE), ("1 · 4 · 8", "threads — the\nsame result", BLUE),
            ("100+", "capabilities built\nand proven", PURPLE)]
    for i, (n, t, c) in enumerate(nums):
        x = 60 + i * 375
        s.box(x, 160, 355, 330, "#FFFFFF", c, rx=16)
        s.text(x + 177, 320, n, c, 66, "middle", weight="bold")
        lines(s, x + 177, 380, t, INK, 21, 30, "middle")
    rows = [("🎯", "a scenario states what must happen — the machine checks it, every night"),
            ("🎞️", "a misbehaving run is a recording anyone can open and replay — no cluster needed"),
            ("🤖", "built to be driven by AI agents: design, build, test and judge over one API")]
    for i, (g, t) in enumerate(rows):
        y = 560 + i * 68
        icon(s, 100, y, 24, g, GREEN, GREEN_BG)
        s.text(145, y + 8, t, INK, 21)
    s.footer("lower bounds — they only grow · .NET on Windows and Linux · docs/CAPABILITIES.md")
    s.save("09-proven-not-promised.svg")


# ── 10. built for development with AI agents ─────────────────────────────────────────────────────────
def m11_ai_dev():
    s = Svg("HROT — built for development with AI agents")
    s.header("Built for development with AI agents", "Every new feature is checked against everything that already works — nothing breaks unnoticed")
    # the loop: an agent adds a feature -> its own tests -> the whole suite -> merged
    steps = [("🤖", "An AI agent adds\na feature or behaviour", BLUE, BLUE_BG),
             ("🧪", "It ships its own\nunit tests + scenarios", ORANGE, ORANGE_BG),
             ("🛡️", "The whole suite runs:\nevery old scenario too", PURPLE, PURPLE_BG),
             ("✅", "Green: merged.\nRed: caught at once", GREEN, GREEN_BG)]
    for i, (g, t, c, bg) in enumerate(steps):
        x = 60 + i * 375
        s.box(x, 150, 315, 250, "#FFFFFF", c, rx=16)
        icon(s, x + 157, 215, 40, g, c, bg)
        lines(s, x + 157, 300, t, INK, 19, 28, "middle", weight="bold")
        if i < 3:
            s.arrow(x + 320, 275, x + 370, 275, c=INK, sw=3)
    s.text(800, 450, "⇒  the machine judges each scenario by its checks — never a person reading a log", SUB, 19, "middle")
    tiles = [("🧩", "Easy and safe to extend", "a change that breaks an old\nfeature turns its scenarios red", BLUE, BLUE_BG),
             ("💶", "Cheap to maintain", "1 000+ feature scenarios and\n25 000+ tests guard every change", GREEN, GREEN_BG),
             ("⚡", "Fast to integrate", "new features and behaviours\nland in days, not months", ORANGE, ORANGE_BG)]
    for i, (g, t, d, c, bg) in enumerate(tiles):
        x = 60 + i * 500
        s.box(x, 500, 480, 300, "#FFFFFF", c, rx=16)
        icon(s, x + 240, 565, 40, g, c, bg)
        s.text(x + 240, 650, t, c, 23, "middle", weight="bold")
        lines(s, x + 240, 695, d, SUB, 18, 27, "middle")
    s.footer("README.md — 'Built for development with AI agents' · docs/DESIGN_Scenario_Regression.md")
    s.save("10-built-for-ai-agents.svg")


# ── 10b. features and fixes, almost autonomously — the agent team ──────────────────────────────────────────────────
def m12_live_to_fix():
    s = Svg("HROT — features and fixes, almost autonomously")
    s.header("Features and fixes — almost autonomously", "A team of AI agents builds HROT; a coordinating agent runs the team, people decide")
    steps = [("💬", "A person says what\nthey want — or\nwhat looks wrong", BLUE, BLUE_BG),
             ("🧭", "The coordinator turns\nit into tasks for\nfree lanes", ORANGE, ORANGE_BG),
             ("🛠️", "Each lane designs,\nbuilds and proves it\nwith scenarios", PURPLE, PURPLE_BG),
             ("🔁", "Merged every hour;\na recording explains\nwhat went wrong", GREEN, GREEN_BG)]
    for i, (g, t, c, bg) in enumerate(steps):
        x = 60 + i * 375
        s.box(x, 150, 315, 250, "#FFFFFF", c, rx=16)
        icon(s, x + 157, 210, 38, g, c, bg)
        lines(s, x + 157, 285, t, INK, 18, 27, "middle", weight="bold")
        if i < 3:
            s.arrow(x + 320, 275, x + 370, 275, c=INK, sw=3)
    s.text(800, 450, "⇒  every run records every unit at every frame — a bug is measured from the recording, no re-run, no added logging", SUB, 18, "middle")
    tiles = [("🤝", "A team of agents", "about ten lanes build in parallel;\nthe coordinator assigns, merges hourly\nand prevents duplicated work", BLUE, BLUE_BG),
             ("🌙", "Overnight, not months", "doors on every vehicle: asked at 00:30,\nbuilt across four lanes by morning;\n7 live problems routed within the hour", ORANGE, ORANGE_BG),
             ("🧑‍✈️", "People stay in charge", "they say what they want, decide the\nforks and correct; the agents design,\nbuild, prove — the machine judges", GREEN, GREEN_BG)]
    for i, (g, t, d, c, bg) in enumerate(tiles):
        x = 60 + i * 500
        s.box(x, 500, 480, 300, "#FFFFFF", c, rx=16)
        icon(s, x + 240, 565, 40, g, c, bg)
        s.text(x + 240, 650, t, c, 23, "middle", weight="bold")
        lines(s, x + 240, 695, d, SUB, 17, 26, "middle")
    s.footer("docs/CAPABILITIES.md §1f · docs/USAGES.md U-32 / U-33 · README.md 'Built for development with AI agents'")
    s.save("10b-live-look-to-a-fix.svg")


if __name__ == "__main__":
    m01_title(); m02_what_it_is(); m03_why(); m04_coverage()
    m04b_land_sea_air(); m06_exercise(); m07_people(); m08_your_world(); m09_scale_and_llm(); m10_proven(); m11_ai_dev(); m12_live_to_fix()
