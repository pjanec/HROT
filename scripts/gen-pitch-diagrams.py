#!/usr/bin/env python3
"""The HROT pitch diagrams (docs/presentation/PITCH_HROT.md): 16:9 SVGs for slides and the video.

    python3 scripts/gen-pitch-diagrams.py            # -> docs/presentation/diagrams/*.svg

Every type and topic name drawn here is a real one (measured 2026-12-11):
  components  FDP/Toolkits/Fdp.Toolkits/Navigation/NavigationComponents.cs (NavigationIntent / NavigationStatus),
              Tkb/Domain/StanceComponents.cs, Spatial/Eqs/EqsComponents.cs (EqsResult), Combat/Components/WeaponTask.cs
  topics      Hrot/Network/Hrot.Network.NED/AllDescriptors.cs (dtNavigationIntent, dtEqsResult, dtPathRequestBatch ...)
  seams       World/IWorldQuery.cs, Physics/IRaycastBackend.cs, Navigation/INavmeshProvider.cs, Motion/IMotionModel.cs
  2nd backend: StrideRaycastBackend (the same raycast seam on another engine's physics) - built, retired with Stride 2026-12-17 (git history)
"""
import os
from html import escape

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "presentation", "diagrams")
W, H = 1600, 900
INK, SUB, MUTED, LINE, BG = "#1B2430", "#4A5566", "#8A94A6", "#C9D1DD", "#FFFFFF"
BRAIN, BRAIN_BG = "#2F6FDB", "#EAF1FD"
MUSCLE, MUSCLE_BG = "#E07A1F", "#FDF1E6"
WIRE, WIRE_BG = "#5B6B82", "#F2F4F8"
GOOD, GOOD_BG = "#1E9E6A", "#E7F6EF"
CUST, CUST_BG = "#8E44AD", "#F4ECF8"
FONT = "Inter, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif"
MONO = "'JetBrains Mono', Consolas, 'DejaVu Sans Mono', monospace"


class Svg:
    def __init__(self, title):
        self.o = [f"<svg xmlns='http://www.w3.org/2000/svg' width='{W}' height='{H}' viewBox='0 0 {W} {H}' font-family=\"{FONT}\">",
                  f"<title>{escape(title)}</title>",
                  "<defs>"
                  f"<marker id='ar' markerWidth='10' markerHeight='10' refX='8' refY='5' orient='auto'><path d='M0,0 L10,5 L0,10 z' fill='{WIRE}'/></marker>"
                  f"<marker id='arB' markerWidth='10' markerHeight='10' refX='8' refY='5' orient='auto'><path d='M0,0 L10,5 L0,10 z' fill='{BRAIN}'/></marker>"
                  f"<marker id='arM' markerWidth='10' markerHeight='10' refX='8' refY='5' orient='auto'><path d='M0,0 L10,5 L0,10 z' fill='{MUSCLE}'/></marker>"
                  f"<marker id='arP' markerWidth='10' markerHeight='10' refX='8' refY='5' orient='auto'><path d='M0,0 L10,5 L0,10 z' fill='{CUST}'/></marker>"
                  f"<marker id='arG' markerWidth='10' markerHeight='10' refX='8' refY='5' orient='auto'><path d='M0,0 L10,5 L0,10 z' fill='{GOOD}'/></marker>"
                  "<filter id='sh' x='-5%' y='-5%' width='110%' height='120%'><feDropShadow dx='0' dy='2' stdDeviation='3' flood-opacity='0.12'/></filter>"
                  "</defs>",
                  f"<rect width='{W}' height='{H}' fill='{BG}'/>"]

    def raw(self, s): self.o.append(s)

    def text(self, x, y, s, c=INK, sz=20, anchor="start", weight="normal", mono=False, op=1):
        f = f" font-family=\"{MONO}\"" if mono else ""
        self.o.append(f"<text x='{x}' y='{y}' fill='{c}' font-size='{sz}' text-anchor='{anchor}' font-weight='{weight}' opacity='{op}'{f}>{escape(s)}</text>")

    def box(self, x, y, w, h, fill, stroke, rx=14, sw=2, dash=None, shadow=True):
        d = f" stroke-dasharray='{dash}'" if dash else ""
        f = " filter='url(#sh)'" if shadow else ""
        self.o.append(f"<rect x='{x}' y='{y}' width='{w}' height='{h}' rx='{rx}' fill='{fill}' stroke='{stroke}' stroke-width='{sw}'{d}{f}/>")

    def arrow(self, x1, y1, x2, y2, c=WIRE, sw=2.5, marker="ar", dash=None):
        d = f" stroke-dasharray='{dash}'" if dash else ""
        self.o.append(f"<line x1='{x1}' y1='{y1}' x2='{x2}' y2='{y2}' stroke='{c}' stroke-width='{sw}' marker-end='url(#{marker})'{d}/>")

    def pill(self, x, y, label, c, bg, sz=15, mono=True):
        w = len(label) * (sz * 0.62) + 24
        self.o.append(f"<rect x='{x}' y='{y}' width='{w}' height='{sz + 14}' rx='{(sz + 14) / 2}' fill='{bg}' stroke='{c}' stroke-width='1.5'/>")
        self.text(x + 12, y + sz + 3, label, c, sz, mono=mono)
        return w

    def header(self, title, sub):
        self.text(60, 72, title, INK, 40, weight="bold")
        self.text(60, 110, sub, SUB, 21)

    def footer(self, s):
        self.raw(f"<line x1='60' y1='{H - 62}' x2='{W - 60}' y2='{H - 62}' stroke='{LINE}'/>")
        self.text(60, H - 28, s, MUTED, 17)

    def save(self, name):
        """Writes the light slide to OUT and its dark twin to OUT + '-dark' (black background) — one source, two themes."""
        svg = "\n".join(self.o + ["</svg>"])
        for folder, body in ((OUT, svg), (OUT + "-dark", dark(svg))):
            os.makedirs(folder, exist_ok=True)
            p = os.path.join(folder, name)
            with open(p, "w", encoding="utf-8") as f:
                f.write(body)
        print(os.path.abspath(os.path.join(OUT, name)))


# ── the dark theme: a black page, dark cards, brighter accents (applied to the finished SVG) ──────────
DARK = {"#1B2430": "#E8ECF2", "#4A5566": "#A9B3C2", "#8A94A6": "#7F8A9C", "#C9D1DD": "#2C3442",                       # ink, sub, muted, line
        "#2F6FDB": "#5B95F5", "#E07A1F": "#F0954A", "#5B6B82": "#8C9AB0", "#1E9E6A": "#38C48D", "#8E44AD": "#B77BD8",  # accents
        "#D9A21B": "#E8B53A", "#F2B233": "#F2B233",
        "#EAF1FD": "#0E1C33", "#FDF1E6": "#27180A", "#F2F4F8": "#141A22", "#E7F6EF": "#0B2218", "#F4ECF8": "#1F122C",  # tints
        "#EEF1F6": "#1A2029", "#FBF3DC": "#29210B", "#E9EEE4": "#1C2218", "#B9C4AE": "#55604A", "#B08A55": "#8A6A3E",
        "#9AA3AE": "#5E6773"}
CARD = "#12161D"


def dark(svg):
    import re
    if "<!--RAW-->" in svg:   # an embedded design mockup keeps its own colours
        parts = re.split(r"(<!--RAW-->.*?<!--/RAW-->)", svg, flags=re.S)
        return "".join(p if p.startswith("<!--RAW-->") else dark(p) for p in parts)
    svg = svg.replace(f"<rect width='{W}' height='{H}' fill='#FFFFFF'/>", f"<rect width='{W}' height='{H}' fill='#000000'/>", 1)
    # white stays white on text (it sits on a coloured shape); every other white surface becomes a dark card
    svg = re.sub(r"<(?!text)[^>]*>", lambda m: m.group(0).replace("'#FFFFFF'", f"'{CARD}'"), svg)
    svg = svg.replace("flood-opacity='0.12'", "flood-opacity='0'")
    return re.sub(r"#[0-9A-Fa-f]{6}", lambda m: DARK.get(m.group(0).upper(), m.group(0)), svg)


def bullets(s, x, y, items, c=INK, sz=19, lead=31, dot=None):
    for it in items:
        s.raw(f"<circle cx='{x + 5}' cy='{y - 6}' r='4' fill='{dot or c}'/>")
        s.text(x + 20, y, it, c, sz)
        y += lead
    return y


# ── 1. the contract: intent out, status back ──────────────────────────────────────────────────────────
def brain_muscle():
    s = Svg("HROT — brain and muscle: the contract")
    s.header("Brain and muscle — two jobs, one contract",
             "The brain decides. The muscle acts and reports. They talk only through replicated components.")
    # brain
    s.box(60, 150, 400, 640, BRAIN_BG, BRAIN)
    s.text(90, 200, "BRAIN", BRAIN, 30, weight="bold")
    s.text(90, 230, "decides", SUB, 19)
    bullets(s, 90, 285, ["behaviour trees", "state machines (HSM)", "blueprint visual scripts", "utility decisions",
                         "orders and the command chain", "memory of the enemy", "rules of engagement"], INK, 19, 40, BRAIN)
    s.text(90, 765, "never touches physics", BRAIN, 17, weight="bold")
    # muscle
    s.box(1140, 150, 400, 640, MUSCLE_BG, MUSCLE)
    s.text(1170, 200, "MUSCLE", MUSCLE, 30, weight="bold")
    s.text(1170, 230, "acts, and reports what happened", SUB, 19)
    bullets(s, 1170, 285, ["movement and vehicle physics", "posture and look direction", "weapons and ballistics", "damage and effects",
                           "sensors: sight, hearing, thermal", "spatial queries (EQS)", "pathfinding"], INK, 19, 40, MUSCLE)
    s.text(1170, 765, "never decides what to do", MUSCLE, 17, weight="bold")
    # the wire
    s.box(500, 150, 600, 640, WIRE_BG, LINE, shadow=False)
    s.text(800, 186, "replicated components  (one writer each)", SUB, 18, "middle")
    rows = [("NavigationIntent", "NavigationStatus", "move there, this way · progress, arrived"),
            ("StanceIntent", "StanceStatus", "stand, crouch, prone · current stance"),
            ("LookAtChannelIntent", "LookAtChannelStatus", "look here · where the head points"),
            ("WeaponFireRequest", "WeaponTaskStatus", "engage that · rounds, hits, done"),
            ("EqsSensorConfig", "EqsResult", "find me cover · ranked candidates"),
            ("SensorConfig", "SensorTrackState", "watch this sector · what is seen, heard"),
            ("PathRequestBatch", "PathResponseBatch", "a route to there · the route")]
    y = 208
    for intent, status, gloss in rows:
        s.text(520, y + 18, intent, BRAIN, 17, mono=True, weight="bold")
        s.arrow(520, y + 27, 1080, y + 27, BRAIN, 2.5, "arB")
        s.text(800, y + 46, gloss, MUTED, 14, "middle")
        s.text(1080, y + 64, status, MUSCLE, 17, "end", mono=True, weight="bold")
        s.arrow(1080, y + 72, 520, y + 72, MUSCLE, 2.5, "arM")
        y += 80
    s.footer("Same contract in one process (the editor) or across machines (a cluster over DDS) · names are the real component and topic types")
    s.save("01-brain-muscle-contract.svg")


# ── 2. one process or a cluster ───────────────────────────────────────────────────────────────────────
def deployment():
    s = Svg("HROT — one process or a cluster")
    s.header("One process, or spread across machines",
             "The same nodes and the same scenario — composed in one editor process, or distributed over DDS. Same results.")
    # left: one process
    s.box(60, 160, 560, 600, WIRE_BG, LINE)
    s.text(90, 205, "One process — the editor, a laptop", INK, 24, weight="bold")
    roles = [("Brain", BRAIN, BRAIN_BG), ("Muscle", MUSCLE, MUSCLE_BG), ("Perception", MUSCLE, MUSCLE_BG),
             ("Navigation", MUSCLE, MUSCLE_BG), ("2-D / 3-D map", WIRE, "#FFFFFF"), ("Instructor tools", WIRE, "#FFFFFF")]
    for i, (r, c, bg) in enumerate(roles):
        x = 95 + (i % 2) * 255; y = 240 + (i // 2) * 110
        s.box(x, y, 235, 80, bg, c, rx=10)
        s.text(x + 117, y + 48, r, c, 21, "middle", weight="bold")
    s.text(90, 610, "author, run, pause, step, review", SUB, 19)
    s.text(90, 642, "in one window — no cluster to set up", SUB, 19)
    s.text(90, 700, "every node in the same frame loop", MUTED, 16)
    # right: cluster
    s.box(660, 160, 880, 600, "#FFFFFF", LINE)
    s.text(690, 205, "A cluster — each role on its own node", INK, 24, weight="bold")
    s.raw(f"<rect x='690' y='455' width='820' height='34' rx='17' fill='{WIRE}'/>")
    s.text(1100, 478, "DDS publish / subscribe — no broker, nodes find each other", "#FFFFFF", 17, "middle", weight="bold")
    top = [("Brain (CGF)", BRAIN, BRAIN_BG), ("Brain (CGF)", BRAIN, BRAIN_BG), ("Orchestrator", WIRE, "#FFFFFF"), ("Instructor", WIRE, "#FFFFFF")]
    bot = [("SimHost — muscle", MUSCLE, MUSCLE_BG), ("Perception", MUSCLE, MUSCLE_BG), ("Navigation", MUSCLE, MUSCLE_BG), ("SimNetGateway", GOOD, GOOD_BG)]
    for i, (r, c, bg) in enumerate(top):
        x = 700 + i * 205; s.box(x, 260, 185, 120, bg, c, rx=10)
        s.text(x + 92, 312, r, c, 19, "middle", weight="bold"); s.text(x + 92, 340, "machine " + "ABCD"[i], MUTED, 15, "middle")
        s.arrow(x + 92, 380, x + 92, 452, c, 2)
    for i, (r, c, bg) in enumerate(bot):
        x = 700 + i * 205; s.box(x, 560, 185, 120, bg, c, rx=10)
        s.text(x + 92, 612, r, c, 18, "middle", weight="bold"); s.text(x + 92, 640, "machine " + "EFGH"[i], MUTED, 15, "middle")
        s.arrow(x + 92, 492, x + 92, 557, c, 2)
    s.text(1100, 720, "a node can join mid-exercise and catch up · ownership can be handed over live", SUB, 17, "middle")
    s.footer("Deterministic: the same scenario gives the same result at 1, 4 or 8 threads — checked by scripts/stepped-hash.py")
    s.save("02-one-process-or-cluster.svg")


# ── 3. the APIs the brain uses ────────────────────────────────────────────────────────────────────────
def apis():
    s = Svg("HROT — the brain's four seams")
    s.header("Four seams — everything the brain needs from the world",
             "Perception, spatial queries, navigation and motion. Each is a small, documented contract.")
    s.box(60, 145, 1480, 95, BRAIN_BG, BRAIN)
    s.text(800, 188, "BRAIN — behaviours, orders, memory", BRAIN, 26, "middle", weight="bold")
    s.text(800, 220, "asks through components · never calls the implementation", SUB, 18, "middle")
    cols = [("Perception", "what can I see and hear?",
             ["SensorConfig → SensorTrackState", "TargetMemory per unit", "sight · hearing · thermal · radar"],
             "IWorldQuery", ["line traces: sight, penetration, sound", "GroundHeightAt · SurfaceZ"]),
            ("Spatial queries (EQS)", "find me a good place",
             ["EqsSensorConfig → EqsResult", "ranked candidates", "cover · firing post · flank"],
             "IRaycastBackend", ["line of sight for each candidate", "batched raycasts"]),
            ("Navigation", "how do I get there?",
             ["NavigationIntent → NavigationStatus", "PathRequest → PathResponse", "roads, doors, crowds"],
             "INavmeshProvider", ["IsWalkable · ProjectToNavmesh", "PathExists (doors open / shut)"]),
            ("Motion", "move me, this way",
             ["StanceIntent → StanceStatus", "LookAt · WeaponFireRequest", "men, wheels, tracks, rotors, jets"],
             "IMotionModel", ["Autonomous(frame, intent, dt)", "Manual(frame, drive, dt)"])]
    for i, (name, q, comps, iface, methods) in enumerate(cols):
        x = 60 + i * 375; w = 355
        s.arrow(x + w / 2, 242, x + w / 2, 285, BRAIN, 2.5, "arB")
        s.box(x, 290, w, 440, "#FFFFFF", MUSCLE)
        s.text(x + 22, 334, name, MUSCLE, 24, weight="bold")
        s.text(x + 22, 364, q, SUB, 18)
        s.text(x + 22, 408, "components", MUTED, 14, weight="bold")
        y = 436
        for c in comps: s.text(x + 22, y, c, INK, 15, mono=True); y += 28
        s.raw(f"<line x1='{x + 22}' y1='{y + 4}' x2='{x + w - 22}' y2='{y + 4}' stroke='{LINE}'/>")
        s.text(x + 22, y + 36, "the seam an implementation fills", MUTED, 14, weight="bold")
        s.pill(x + 22, y + 50, iface, MUSCLE, MUSCLE_BG, 16)
        yy = y + 112
        for m in methods: s.text(x + 22, yy, m, SUB, 15); yy += 26
    s.footer("Reference implementations ship for all four (navmesh, physics raycasts, terrain, vehicle and body models) — each one replaceable")
    s.save("03-four-seams.svg")


# ── 4. the muscle is replaceable ──────────────────────────────────────────────────────────────────────
def replaceable():
    s = Svg("HROT — bring your own muscle")
    s.header("Bring your own environment — keep the HROT brain",
             "The muscle is a reference implementation. Replace it with yours; the behaviours run unchanged.")
    s.box(450, 150, 700, 150, BRAIN_BG, BRAIN)
    s.text(800, 205, "HROT BRAIN", BRAIN, 30, "middle", weight="bold")
    s.text(800, 240, "the behaviour library · the command chain · orders · memory", SUB, 19, "middle")
    s.text(800, 270, "unchanged", BRAIN, 18, "middle", weight="bold")
    s.raw(f"<rect x='160' y='345' width='1280' height='60' rx='30' fill='{WIRE}'/>")
    s.text(800, 383, "the contract — intent / status components, the four seams", "#FFFFFF", 21, "middle", weight="bold")
    s.arrow(800, 302, 800, 342, BRAIN, 3, "arB")
    # two plugs
    s.box(160, 470, 580, 300, MUSCLE_BG, MUSCLE)
    s.text(190, 520, "HROT reference muscle", MUSCLE, 26, weight="bold")
    bullets(s, 190, 565, ["OpenStreetMap / imported terrain, town scale", "navigation meshes and road networks",
                          "vehicle, body and flight models", "line of sight, penetration, sound"], INK, 18, 34, MUSCLE)
    s.text(190, 745, "ships with HROT — for development and demos", SUB, 17)
    s.box(860, 470, 580, 300, CUST_BG, CUST, dash="10 6")
    s.text(890, 520, "Your simulation host", CUST, 26, weight="bold")
    bullets(s, 890, 565, ["your terrain service, any scale", "your physics and pathfinding",
                          "your sensor models", "implements the same contract"], INK, 18, 34, CUST)
    s.text(890, 745, "your environment, HROT's behaviour", SUB, 17)
    s.arrow(450, 408, 450, 466, MUSCLE, 3, "arM")
    s.arrow(1150, 408, 1150, 466, CUST, 3, "ar", dash="8 5")
    s.text(800, 450, "either one", MUTED, 18, "middle")
    s.footer("Proof in history: the raycast seam had a second backend on another engine's physics (StrideRaycastBackend, retired 2026-12-17)")
    s.save("04-bring-your-own-muscle.svg")


# ── 5. middleware: any image generator ────────────────────────────────────────────────────────────────
def middleware():
    s = Svg("HROT — middleware for any image generator")
    s.header("Middleware — the pictures come from your image generator",
             "HROT runs the forces and the exercise. The SimNetGateway connects any image generator; Unreal is proven.")
    s.box(60, 170, 520, 560, BRAIN_BG, BRAIN)
    s.text(90, 220, "HROT cluster", BRAIN, 28, weight="bold")
    bullets(s, 90, 270, ["forces, AI, physics, effects", "the exercise: start, pause, review", "the flight recorder",
                         "every component replicated over DDS"], INK, 19, 40, BRAIN)
    s.box(90, 470, 460, 220, "#FFFFFF", LINE, dash="8 5", shadow=False)
    s.text(115, 512, "HROT's own 2-D and 3-D maps", SUB, 20, weight="bold")
    bullets(s, 115, 552, ["engineering and instructor views", "build and debug a scenario fast,", "no image generator needed"], SUB, 17, 32, WIRE)
    s.box(650, 330, 300, 240, GOOD_BG, GOOD)
    s.text(800, 395, "SimNetGateway", GOOD, 26, "middle", weight="bold")
    s.text(800, 432, "DDS · DIS 7 · HLA RPR", SUB, 18, "middle")
    s.text(800, 462, "a client guide", SUB, 18, "middle")
    s.text(800, 492, "many player seats per node", SUB, 18, "middle")
    s.arrow(582, 450, 646, 450, WIRE, 3)
    igs = [("Unreal Engine image generator", "proven: stations, films, stills", GOOD), ("Your image generator", "through the client guide", CUST),
           ("DIS / HLA federation", "entities, fire, detonation", WIRE)]
    for i, (t, sub, c) in enumerate(igs):
        y = 190 + i * 185
        s.box(1030, y, 510, 150, "#FFFFFF", c)
        s.text(1060, y + 62, t, c, 24, weight="bold"); s.text(1060, y + 100, sub, SUB, 18)
        s.arrow(952, 450, 1026, y + 75, c, 2.5)
    s.footer("Trainee stations, instructor views and director films are rendered by the image generator, from the same replicated state")
    s.save("05-middleware-any-ig.svg")


# ── 6. animated: one intent, one status ───────────────────────────────────────────────────────────────
def animated_loop():
    """SMIL animation, 10 s loop — open in a browser and screen-record it, or render frames (see the storyboard)."""
    T = 10
    s = Svg("HROT — an intent goes out, a status comes back (animated)")
    s.header("An order, end to end", "The brain writes an intent · the muscle moves the unit and writes the status · the behaviour reads it")
    s.box(60, 160, 430, 560, BRAIN_BG, BRAIN)
    s.text(90, 210, "BRAIN", BRAIN, 30, weight="bold")
    # a tiny behaviour tree
    nodes = [(275, 280, "Sequence"), (165, 400, "Pick cover (EQS)"), (380, 400, "Move to cover")]
    for x, y, t in nodes:
        s.raw(f"<rect x='{x - 100}' y='{y - 28}' width='200' height='56' rx='10' fill='#FFFFFF' stroke='{BRAIN}' stroke-width='2'/>")
        s.text(x, y + 6, t, INK, 17, "middle", weight="bold")
    s.raw(f"<line x1='275' y1='308' x2='165' y2='372' stroke='{BRAIN}' stroke-width='2'/><line x1='275' y1='308' x2='380' y2='372' stroke='{BRAIN}' stroke-width='2'/>")
    # the move node lights: running (amber) then success (green)
    s.raw(f"<rect x='280' y='372' width='200' height='56' rx='10' fill='none' stroke='#F2B233' stroke-width='5' opacity='0'>"
          f"<animate attributeName='opacity' values='0;0;1;1;0;0' keyTimes='0;0.12;0.15;0.78;0.80;1' dur='{T}s' repeatCount='indefinite'/></rect>")
    s.raw(f"<rect x='280' y='372' width='200' height='56' rx='10' fill='none' stroke='{GOOD}' stroke-width='5' opacity='0'>"
          f"<animate attributeName='opacity' values='0;0;1;1;0' keyTimes='0;0.80;0.82;0.97;1' dur='{T}s' repeatCount='indefinite'/></rect>")
    s.text(275, 520, "status", MUTED, 16, "middle")
    s.raw(f"<text x='275' y='560' font-size='24' text-anchor='middle' font-weight='bold' fill='#F2B233' opacity='0'>Running"
          f"<animate attributeName='opacity' values='0;0;1;1;0;0' keyTimes='0;0.12;0.15;0.78;0.80;1' dur='{T}s' repeatCount='indefinite'/></text>")
    s.raw(f"<text x='275' y='560' font-size='24' text-anchor='middle' font-weight='bold' fill='{GOOD}' opacity='0'>Success"
          f"<animate attributeName='opacity' values='0;0;1;1;0' keyTimes='0;0.80;0.82;0.97;1' dur='{T}s' repeatCount='indefinite'/></text>")
    # muscle with a small map
    s.box(1110, 160, 430, 560, MUSCLE_BG, MUSCLE)
    s.text(1140, 210, "MUSCLE", MUSCLE, 30, weight="bold")
    s.raw("<rect x='1150' y='250' width='350' height='360' rx='8' fill='#E9EEE4' stroke='#B9C4AE'/>")
    s.raw("<rect x='1380' y='300' width='80' height='60' fill='#9AA3AE'/><rect x='1180' y='470' width='70' height='90' fill='#9AA3AE'/>")
    s.raw("<path d='M 1215 440 C 1260 380, 1330 380, 1365 345' fill='none' stroke='#B08A55' stroke-width='3' stroke-dasharray='6 5'/>")
    s.raw(f"<circle r='11' fill='{MUSCLE}' stroke='#FFFFFF' stroke-width='3'>"
          "<animateMotion dur='10s' repeatCount='indefinite' keyPoints='0;0;1;1' keyTimes='0;0.32;0.70;1' calcMode='linear' "
          "path='M 1215 440 C 1260 380, 1330 380, 1365 345'/></circle>")
    s.text(1325, 650, "moves the unit · physics · navmesh", SUB, 17, "middle")
    s.text(1325, 680, "writes progress as it goes", SUB, 17, "middle")
    # the wire
    s.box(530, 160, 540, 560, WIRE_BG, LINE, shadow=False)
    s.text(800, 200, "replicated components", SUB, 18, "middle")
    # intent packet: 0.15 → 0.32 travels right
    s.raw(f"<g opacity='0'><animate attributeName='opacity' values='0;0;1;1;0;0' keyTimes='0;0.14;0.15;0.32;0.34;1' dur='{T}s' repeatCount='indefinite'/>"
          f"<animateTransform attributeName='transform' type='translate' values='0 0;0 0;440 0;440 0' keyTimes='0;0.15;0.32;1' dur='{T}s' repeatCount='indefinite'/>"
          f"<rect x='545' y='300' width='250' height='96' rx='10' fill='#FFFFFF' stroke='{BRAIN}' stroke-width='2.5'/>"
          f"<text x='560' y='330' font-size='17' font-weight='bold' fill='{BRAIN}' font-family=\"{MONO}\">NavigationIntent</text>"
          f"<text x='560' y='357' font-size='14' fill='{INK}' font-family=\"{MONO}\">Mode  PathToPoint</text>"
          f"<text x='560' y='380' font-size='14' fill='{INK}' font-family=\"{MONO}\">FinalDestination …</text></g>")
    s.arrow(560, 430, 1050, 430, BRAIN, 2.5, "arB")
    s.text(800, 455, "intent → written by the brain only", BRAIN, 15, "middle")
    # status packet: progress during 0.34–0.70, then Arrived 0.70–0.80 travelling left
    s.arrow(1050, 560, 560, 560, MUSCLE, 2.5, "arM")
    s.text(800, 585, "← status written by the muscle only", MUSCLE, 15, "middle")
    s.raw(f"<g opacity='0'><animate attributeName='opacity' values='0;0;1;1;0;0' keyTimes='0;0.34;0.36;0.70;0.71;1' dur='{T}s' repeatCount='indefinite'/>"
          f"<rect x='805' y='610' width='250' height='86' rx='10' fill='#FFFFFF' stroke='{MUSCLE}' stroke-width='2.5'/>"
          f"<text x='820' y='640' font-size='17' font-weight='bold' fill='{MUSCLE}' font-family=\"{MONO}\">NavigationStatus</text>"
          f"<text x='820' y='668' font-size='14' fill='{INK}' font-family=\"{MONO}\">Result InProgress</text></g>")
    s.raw(f"<g opacity='0'><animate attributeName='opacity' values='0;0;1;1;0' keyTimes='0;0.70;0.71;0.80;0.82' dur='{T}s' repeatCount='indefinite'/>"
          f"<animateTransform attributeName='transform' type='translate' values='0 0;0 0;-260 0;-260 0' keyTimes='0;0.71;0.80;1' dur='{T}s' repeatCount='indefinite'/>"
          f"<rect x='805' y='610' width='250' height='86' rx='10' fill='#FFFFFF' stroke='{GOOD}' stroke-width='2.5'/>"
          f"<text x='820' y='640' font-size='17' font-weight='bold' fill='{GOOD}' font-family=\"{MONO}\">NavigationStatus</text>"
          f"<text x='820' y='668' font-size='14' fill='{INK}' font-family=\"{MONO}\">Result Arrived</text></g>")
    s.footer("10 s loop · the same exchange whether brain and muscle share a process or sit on two machines")
    s.save("06-intent-status-animated.svg")


# ── 7. capabilities at a glance ───────────────────────────────────────────────────────────────────────
def capabilities():
    s = Svg("HROT — capabilities at a glance")
    s.header("What it simulates — at a glance", "Every item below is proven by a scenario the machine judges")
    cards = [("The soldier", BRAIN, ["senses: sight, hearing, thermal", "cover found by query", "stress — breaks or holds", "wounds, care, evacuation"]),
             ("Squad and platoon", BRAIN, ["react to contact, bounding", "attack, defend, consolidate", "reports up, orders down", "the HQ answers"]),
             ("Built-up areas", BRAIN, ["house clearing room by room", "doors, windows, glass", "blast inside buildings", "fighting from a building"]),
             ("Vehicles", MUSCLE, ["3-D armour, damage states", "the round chosen per target", "convoys and checkpoints", "breaching walls"]),
             ("Air and air defence", MUSCLE, ["helicopters, jets, dogfights", "missiles that can be beaten", "radar SAM, AA guns", "FPV drones"]),
             ("Fires and effects", MUSCLE, ["indirect fire, adjust, sheaf", "minefields, gap crossing", "smoke, fire, craters", "terrain that changes"]),
             ("Civilians", GOOD, ["pattern of life", "crowds, riots, police", "hostile intent judged", "regional dress"]),
             ("Training", GOOD, ["plans, levels, proficiency", "check-in with real kit", "marksmanship, drone, navigation", "faults injected, reaction judged"]),
             ("The exercise", GOOD, ["edit, live, review", "record, rewind, go live", "objectives scored", "one process or a cluster"])]
    for i, (t, c, items) in enumerate(cards):
        x = 60 + (i % 3) * 500; y = 145 + (i // 3) * 225
        s.box(x, y, 470, 205, "#FFFFFF", c)
        s.raw(f"<rect x='{x}' y='{y}' width='10' height='205' rx='5' fill='{c}'/>")
        s.text(x + 30, y + 42, t, c, 24, weight="bold")
        bullets(s, x + 30, y + 82, items, INK, 17, 30, c)
    s.footer("Details and the scenario behind each: docs/CAPABILITIES.md")
    s.save("07-capabilities-at-a-glance.svg")


# ── 8. the command chain ──────────────────────────────────────────────────────────────────────────────
def command_chain():
    s = Svg("HROT — the command chain")
    s.header("A real command chain", "Commanders command through orders. Reports travel up. Nobody acts on what was not reported.")
    lv = [("Battalion HQ", "air, artillery, reserve"), ("Company", "phases, the reserve"), ("Platoon", "base of fire, assault"),
          ("Squad", "fire teams, drills"), ("Soldier", "posture, fire, cover")]
    for i, (t, sub) in enumerate(lv):
        y = 150 + i * 128; x = 520 + i * 0
        s.box(560, y, 480, 92, BRAIN_BG, BRAIN, rx=12)
        s.text(800, y + 42, t, BRAIN, 25, "middle", weight="bold"); s.text(800, y + 72, sub, SUB, 17, "middle")
        if i < 4:
            s.arrow(600, y + 94, 600, y + 126, BRAIN, 3, "arB")
            s.arrow(1000, y + 126, 1000, y + 96, MUSCLE, 3, "arM")
    s.text(470, 400, "ORDERS", BRAIN, 30, "end", weight="bold")
    bullets(s, 150, 450, ["attack, defend, bound", "move to, hold, support", "control measures, phases"], INK, 19, 34, BRAIN)
    s.text(1130, 400, "REPORTS", MUSCLE, 30, weight="bold")
    bullets(s, 1130, 450, ["contact, SPOT, SITREP", "request fire, reinforcement", "casualties, ammunition"], INK, 19, 34, MUSCLE)
    s.text(800, 810, "a fallen leader hands over command · the HQ answers a request with the right asset", SUB, 18, "middle")
    s.footer("Demos: uc-request-chain-dry · cc-battalion · ua-casualty-care-leader")
    s.save("08-command-chain.svg")


# ── 9. record, review, branch ─────────────────────────────────────────────────────────────────────────
def review():
    s = Svg("HROT — record, review, branch")
    s.header("Every run is recorded", "Review during the action, after it — or start a new exercise from any moment")
    y = 420
    s.raw(f"<line x1='120' y1='{y}' x2='1480' y2='{y}' stroke='{LINE}' stroke-width='10' stroke-linecap='round'/>")
    s.raw(f"<line x1='120' y1='{y}' x2='900' y2='{y}' stroke='{BRAIN}' stroke-width='10' stroke-linecap='round'/>")
    s.raw(f"<line x1='900' y1='{y}' x2='1480' y2='{y}' stroke='{BRAIN}' stroke-width='10' stroke-dasharray='2 18' stroke-linecap='round'/>")
    s.text(120, y - 30, "LIVE", BRAIN, 22, weight="bold")
    # DAR: pause at 900, rewind to 600
    s.raw(f"<circle cx='900' cy='{y}' r='16' fill='#FFFFFF' stroke='{BRAIN}' stroke-width='4'/>")
    s.text(926, y - 16, "pause", INK, 19, weight="bold")
    s.raw(f"<path d='M 890 {y + 40} C 820 {y + 110}, 680 {y + 110}, 610 {y + 40}' fill='none' stroke='{MUSCLE}' stroke-width='4' marker-end='url(#arM)'/>")
    s.text(750, y + 140, "rewind and show what happened", MUSCLE, 20, "middle", weight="bold")
    s.text(750, y + 168, "(review during the action)", SUB, 17, "middle")
    s.raw(f"<path d='M 610 {y - 40} C 680 {y - 130}, 830 {y - 130}, 888 {y - 26}' fill='none' stroke='{GOOD}' stroke-width='4' marker-end='url(#arG)'/>")
    s.text(760, y - 150, "resume live where it paused", GOOD, 20, "middle", weight="bold")
    # branch
    s.raw(f"<path d='M 450 {y} C 520 {y + 160}, 700 {y + 260}, 1000 {y + 270}' fill='none' stroke='{CUST}' stroke-width='5' stroke-dasharray='12 8'/>")
    s.text(1010, y + 278, "a new live exercise from any recorded moment", CUST, 20, weight="bold")
    s.box(1080, 170, 420, 150, "#FFFFFF", LINE)
    s.text(1105, 210, "After the exercise", INK, 22, weight="bold")
    bullets(s, 1105, 250, ["open the recording years later", "seek, step, watch any unit"], SUB, 18, 32, WIRE)
    s.footer("The flight recorder copies component data as bytes — replay shows exactly what ran")
    s.save("09-record-review-branch.svg")


# ── 10. three ways to write behaviour ─────────────────────────────────────────────────────────────────
def authoring():
    s = Svg("HROT — three ways to write behaviour")
    s.header("Behaviour as graphs — three forms, one runtime", "Edited graphically, compiled to native code, swapped into a running exercise")
    forms = [("Behaviour tree", "sequences, selectors, decorators", "what to do next"),
             ("State machine (HSM)", "nested states, transitions", "which mode am I in"),
             ("Blueprint", "visual data flow", "compute and decide")]
    for i, (t, sub, use) in enumerate(forms):
        x = 60 + i * 500
        s.box(x, 150, 470, 380, "#FFFFFF", BRAIN)
        s.text(x + 235, 200, t, BRAIN, 26, "middle", weight="bold")
        s.text(x + 235, 232, sub, SUB, 18, "middle")
        cx = x + 235
        if i == 0:
            for (nx, ny) in ((cx, 290), (cx - 120, 380), (cx, 380), (cx + 120, 380)):
                s.raw(f"<rect x='{nx - 50}' y='{ny - 22}' width='100' height='44' rx='8' fill='{BRAIN_BG}' stroke='{BRAIN}' stroke-width='2'/>")
            for nx in (cx - 120, cx, cx + 120): s.raw(f"<line x1='{cx}' y1='312' x2='{nx}' y2='358' stroke='{BRAIN}' stroke-width='2'/>")
        elif i == 1:
            s.raw(f"<rect x='{cx - 180}' y='270' width='360' height='160' rx='16' fill='{BRAIN_BG}' stroke='{BRAIN}' stroke-width='2'/>")
            for (nx, ny) in ((cx - 90, 330), (cx + 90, 330), (cx, 395)):
                s.raw(f"<rect x='{nx - 55}' y='{ny - 20}' width='110' height='40' rx='20' fill='#FFFFFF' stroke='{BRAIN}' stroke-width='2'/>")
            s.arrow(cx - 34, 330, cx + 30, 330, BRAIN, 2, "arB"); s.arrow(cx + 70, 352, cx + 30, 378, BRAIN, 2, "arB")
        else:
            for (nx, ny) in ((cx - 130, 300), (cx - 130, 390), (cx + 10, 345), (cx + 140, 345)):
                s.raw(f"<rect x='{nx - 55}' y='{ny - 24}' width='110' height='48' rx='6' fill='{BRAIN_BG}' stroke='{BRAIN}' stroke-width='2'/>")
            for (a, b) in (((cx - 75, 300), (cx - 45, 340)), ((cx - 75, 390), (cx - 45, 350)), ((cx + 65, 345), (cx + 85, 345))):
                s.raw(f"<path d='M {a[0]} {a[1]} C {a[0] + 20} {a[1]}, {b[0] - 20} {b[1]}, {b[0]} {b[1]}' fill='none' stroke='{MUSCLE}' stroke-width='3'/>")
        s.text(cx, 490, use, INK, 20, "middle", weight="bold")
    s.box(60, 580, 1480, 160, GOOD_BG, GOOD)
    bullets(s, 100, 630, ["combine them: a tree calls a state machine calls a blueprint", "utility decisions score the choices — inputs you can see and tune",
                          "edit while it runs — the new behaviour takes over without a restart", "inspect live: the current node, its inputs, the history of choices"], INK, 19, 30, GOOD)
    s.footer("A library of tested behaviours ships ready: infantry, vehicles, aircraft, air defence, civilians, house clearing and defence")
    s.save("10-three-ways-to-author.svg")


# ── 11. the editor: monitor and edit ──────────────────────────────────────────────────────────────────
def editor_modes():
    s = Svg("HROT — one editor, three modes")
    s.header("One editor — build, run, review", "The same surface authors a scenario, steers a live exercise and reviews a recording")
    modes = [("EDIT", "build the scenario", BRAIN, BRAIN_BG, ["place units, macros, terrain features", "missions, orders, control measures", "rules: when … do …", "behaviours as graphs"]),
             ("LIVE", "monitor and steer", MUSCLE, MUSCLE_BG, ["play, pause, step, time scale", "add units into the running exercise", "inject: orders, faults, events", "see why: a unit's decision, live"]),
             ("REVIEW", "understand what happened", GOOD, GOOD_BG, ["seek, step, follow any unit", "objectives and evidence", "rewind during the run, resume", "go live from any moment"])]
    for i, (t, sub, c, bg, items) in enumerate(modes):
        x = 60 + i * 500
        s.box(x, 150, 470, 560, bg, c)
        s.text(x + 235, 215, t, c, 40, "middle", weight="bold")
        s.text(x + 235, 252, sub, SUB, 20, "middle")
        bullets(s, x + 35, 320, items, INK, 19, 48, c)
        s.text(x + 235, 680, ["offline", "editor or a live cluster", "a run's own recording"][i], c, 18, "middle", weight="bold")
    s.footer("2-D map, 3-D map, ORBAT, Details, timeline — the same panels in every mode")
    s.save("11-editor-three-modes.svg")


# ── 12. trust, in numbers ─────────────────────────────────────────────────────────────────────────────
def numbers():
    s = Svg("HROT — trust, in numbers")
    s.header("Proven, not promised", "What stays true as the code grows")
    nums = [("1 · 4 · 8", "threads — the same result", BRAIN), ("25 000+", "automated tests", MUSCLE), ("500+", "scenarios judged by machine", GOOD),
            ("0 B", "allocated per steady frame", CUST)]
    for i, (n, t, c) in enumerate(nums):
        x = 60 + i * 375
        s.box(x, 220, 355, 380, "#FFFFFF", c)
        s.text(x + 177, 400, n, c, 64, "middle", weight="bold")
        s.text(x + 177, 460, t, INK, 21, "middle")
    s.text(800, 690, "every scenario states what must happen — and the machine checks it", SUB, 22, "middle")
    s.text(800, 726, "an HTTP API on every node lets an AI agent author, run and verify", SUB, 22, "middle")
    s.footer("scripts/stepped-hash.py · scripts/scenario-regression.sh · GET /help on any node")
    s.save("12-numbers.svg")


# ── 13. centralized mode: one server, many player stations ────────────────────────────────────────────
def centralized():
    s = Svg("HROT — centralized mode: one server, many player stations")
    s.header("Centralized mode — one server, interactive player stations",
             "For simple deployments: the editor is the server; trainees join from player stations over DPS (DDS Player Station)")
    # the server
    s.box(60, 160, 560, 600, BRAIN_BG, BRAIN)
    s.text(90, 210, "ONE SERVER — the HROT editor", BRAIN, 26, weight="bold")
    s.text(90, 242, "one process, one machine, nothing else to install", SUB, 18)
    parts = [("Simulation + AI", "brain and muscle in one process", BRAIN), ("Deploy server", "sides, units, seats", BRAIN),
             ("Instructor", "monitor, steer, inject, review", BRAIN), ("Flight recorder", "every run recorded", BRAIN),
             ("SimNetGateway", "a node extension — speaks DPS", GOOD)]
    for i, (t, sub, c) in enumerate(parts):
        y = 275 + i * 92
        bg = GOOD_BG if c == GOOD else "#FFFFFF"
        s.box(90, y, 500, 76, bg, c, rx=10, shadow=False)
        s.text(112, y + 33, t, c, 21, weight="bold"); s.text(112, y + 60, sub, SUB, 16)
    # the wire
    s.raw(f"<rect x='655' y='160' width='150' height='600' rx='16' fill='{WIRE_BG}' stroke='{LINE}'/>")
    s.text(730, 200, "DPS", WIRE, 26, "middle", weight="bold")
    s.text(730, 226, "over DDS", SUB, 16, "middle")
    s.arrow(668, 330, 792, 330, BRAIN, 3, "arB"); s.text(730, 362, "the world", BRAIN, 16, "middle", weight="bold")
    s.text(730, 384, "to draw", BRAIN, 16, "middle", weight="bold")
    s.arrow(792, 470, 668, 470, MUSCLE, 3, "arM"); s.text(730, 502, "controls", MUSCLE, 16, "middle", weight="bold")
    s.text(730, 524, "back", MUSCLE, 16, "middle", weight="bold")
    s.text(730, 618, "a DDS partition", SUB, 15, "middle"); s.text(730, 640, "per seat", SUB, 15, "middle"); s.text(730, 676, "no handshake", SUB, 15, "middle"); s.text(730, 698, "late join catches up", SUB, 14, "middle")
    # the stations
    s.text(850, 195, "PLAYER STATIONS — one seat each, as many as configured", MUSCLE, 22, weight="bold")
    for i in range(4):
        y = 220 + i * 105
        s.box(850, y, 330, 88, MUSCLE_BG, MUSCLE, rx=10)
        s.text(872, y + 36, f"Trainee seat {i + 1}" if i < 3 else "… seat N", MUSCLE, 20, weight="bold")
        s.text(872, y + 64, "image generator + controls", SUB, 15)
    s.box(1210, 220, 330, 403, "#FFFFFF", MUSCLE)
    s.text(1235, 258, "each seat is fully interactive", INK, 19, weight="bold")
    bullets(s, 1235, 300, ["join, pick a side and a unit", "deploy, possess, leave", "drive, aim, fire", "work a device's view and HUD",
                           "marksmanship lane station", "recorded with everyone else"], INK, 17, 40, MUSCLE)
    # comparison strip
    s.box(850, 650, 690, 110, WIRE_BG, LINE, shadow=False)
    s.text(875, 688, "Centralized", INK, 19, weight="bold"); s.text(1015, 688, "one server + thin player stations · simplest to deploy and maintain", SUB, 16)
    s.text(875, 728, "Distributed", INK, 19, weight="bold"); s.text(1015, 728, "roles on many machines · for scale and your own muscle", SUB, 16)
    s.footer("Proven: the editor as server, Unreal seats live · seats set by the gateway's dps.seats (DD-023) · the world written once for all seats")
    s.save("13-centralized-player-stations.svg")


# ── 14. flexible deployment: thin seats, full nodes, or both ──────────────────────────────────────────
def flexible():
    s = Svg("HROT — flexible deployment: thin seats, full nodes, or both")
    s.header("Flexible deployment — mix thin seats and full nodes",
             "A station is either a thin DPS seat of one server, or a full HROT node sharing the replicated world. Combine them freely.")
    def node(x, y, w, t, sub, c, bg, h=70):
        s.box(x, y, w, h, bg, c, rx=10, shadow=False)
        s.text(x + w / 2, y + 30, t, c, 18, "middle", weight="bold"); s.text(x + w / 2, y + 54, sub, SUB, 14, "middle")
    def seat(x, y, w=150):
        s.box(x, y, w, 52, "#FFFFFF", MUSCLE, rx=26, shadow=False); s.text(x + w / 2, y + 32, "DPS seat", MUSCLE, 16, "middle", weight="bold")
    titles = [("A · Centralized", "one server, thin seats", GOOD), ("B · Distributed", "every station a full node", BRAIN), ("C · Combined", "both at once", CUST)]
    for i, (t, sub, c) in enumerate(titles):
        x = 60 + i * 500
        s.box(x, 140, 470, 520, "#FFFFFF", c)
        s.text(x + 25, 182, t, c, 25, weight="bold"); s.text(x + 25, 210, sub, SUB, 17)
    # A
    node(85, 240, 420, "HROT editor — the server", "sim, AI, deploy, instructor, recorder", BRAIN, BRAIN_BG, 80)
    for j in range(3):
        seat(95 + j * 140, 400, 128); s.arrow(159 + j * 140, 396, 159 + j * 140, 324, WIRE, 2)
    s.text(295, 500, "trainees at image generators", SUB, 16, "middle")
    s.text(295, 600, "simplest: one machine to run", GOOD, 17, "middle", weight="bold")
    # B
    s.raw(f"<rect x='585' y='390' width='420' height='26' rx='13' fill='{WIRE}'/>")
    s.text(795, 408, "DDS — the replicated ECS world", "#FFFFFF", 14, "middle", weight="bold")
    for j, (t, sub, c, bg) in enumerate([("Brain", "AI", BRAIN, BRAIN_BG), ("Muscle", "sim host", MUSCLE, MUSCLE_BG)]):
        node(600 + j * 205, 250, 190, t, sub, c, bg); s.arrow(695 + j * 205, 322, 695 + j * 205, 386, c, 2)
    for j, (t, sub) in enumerate([("Instructor", "full node"), ("Player", "full node ⚠")]):
        node(600 + j * 205, 460, 190, t, sub, BRAIN, "#FFFFFF"); s.arrow(695 + j * 205, 456, 695 + j * 205, 420, BRAIN, 2)
    s.text(795, 600, "full access: every detail, live", BRAIN, 17, "middle", weight="bold")
    # C
    s.raw(f"<rect x='1085' y='330' width='420' height='26' rx='13' fill='{WIRE}'/>")
    s.text(1295, 348, "DDS — the replicated ECS world", "#FFFFFF", 14, "middle", weight="bold")
    node(1095, 240, 190, "Brain + muscle", "cluster nodes", MUSCLE, MUSCLE_BG); s.arrow(1190, 312, 1190, 326, MUSCLE, 2)
    node(1305, 240, 190, "Instructor", "full node", BRAIN, "#FFFFFF"); s.arrow(1400, 312, 1400, 326, BRAIN, 2)
    node(1095, 390, 400, "a node with the SimNetGateway", "serves thin seats", GOOD, GOOD_BG); s.arrow(1295, 360, 1295, 386, GOOD, 2)
    for j in range(3):
        seat(1105 + j * 135, 510, 120); s.arrow(1165 + j * 135, 506, 1165 + j * 135, 464, WIRE, 2)
    s.text(1295, 600, "scale where needed, thin where enough", CUST, 17, "middle", weight="bold")
    # comparison
    s.box(60, 685, 1480, 120, WIRE_BG, LINE, shadow=False)
    s.text(90, 722, "Thin DPS seat", MUSCLE, 19, weight="bold")
    s.text(290, 722, "any image generator · its own unit, view and HUD · nothing of HROT installed · for trainees", SUB, 17)
    s.text(90, 772, "Full HROT node", BRAIN, 19, weight="bold")
    s.text(290, 772, "holds the whole replicated world · inspect any unit, see why, review · for instructors, analysts, power users", SUB, 17)
    s.footer("Same scenarios in every layout · ⚠ a player as a full node: built, its acceptance run still open · thin seats: two Unreal seats proven live")
    s.save("14-flexible-deployment.svg")


# ── 15. the cluster network is a plug-in ──────────────────────────────────────────────────────────────
def network_plugin():
    s = Svg("HROT — the cluster network is a plug-in")
    s.header("The cluster network is a plug-in — replaceable, and absent when not needed",
             "HROT's internals never see a wire type. Translators convert at the edge, behind one interface.")
    # internals
    s.box(60, 140, 1480, 150, BRAIN_BG, BRAIN)
    s.text(90, 185, "HROT INTERNALS", BRAIN, 26, weight="bold")
    s.text(90, 217, "ECS components and systems · behaviours · physics — no network types anywhere", SUB, 18)
    s.pill(90, 238, "NavigationIntent", BRAIN, "#FFFFFF", 16); s.pill(330, 238, "StanceStatus", BRAIN, "#FFFFFF", 16)
    s.pill(530, 238, "EqsResult", BRAIN, "#FFFFFF", 16); s.text(700, 258, "… internal components", MUTED, 16)
    # seam
    s.raw(f"<rect x='60' y='320' width='1480' height='120' rx='14' fill='{GOOD_BG}' stroke='{GOOD}' stroke-width='2'/>")
    s.text(90, 362, "THE SEAM — INetworkFactory + translators", GOOD, 24, weight="bold")
    s.text(90, 394, "one translator per replicated component: internal ⇄ wire, ingress and egress", SUB, 18)
    s.text(90, 422, "a machine check keeps internal types off the wire", GOOD, 17, weight="bold")
    s.arrow(800, 292, 800, 318, BRAIN, 3, "arB")
    # three implementations
    impls = [("DDS cluster network", "Hrot.Network.NED · CycloneDDS", ["its own wire types and enums", "dtNavigationIntent, dtEqsResult …", "per-topic QoS, late join"], MUSCLE, MUSCLE_BG, None),
             ("No network at all", "OfflineNetworkFactory · the all-in-one editor", ["one process: nothing to send", "no DDS allocated", "the same simulation, the same results"], GOOD, "#FFFFFF", None),
             ("Your transport", "a different INetworkFactory", ["your middleware, your wire", "write the translators", "the internals do not change"], CUST, CUST_BG, "10 6")]
    for i, (t, sub, items, c, bg, dash) in enumerate(impls):
        x = 60 + i * 500
        s.arrow(x + 235, 442, x + 235, 492, c, 3, "arP" if c == CUST else ("arM" if c == MUSCLE else "arG"), dash="8 5" if dash else None)
        s.box(x, 496, 470, 270, bg, c, dash=dash)
        s.text(x + 30, 542, t, c, 25, weight="bold"); s.text(x + 30, 572, sub, SUB, 16, mono=False)
        bullets(s, x + 30, 620, items, INK, 18, 38, c)
    s.footer("Separate again from the SimNetGateway's outward protocols (DPS, DIS, HLA) — those translate the world for image generators and federations")
    s.save("15-network-is-a-plugin.svg")


# ── 16. the behaviour library — not a shell ───────────────────────────────────────────────────────────
def library_overview():
    s = Svg("HROT — the behaviour library")
    s.header("Not a shell — a library of ready-to-use behaviours",
             "Registered by name, tested by scenarios, ready to assign in the editor")
    s.box(60, 150, 400, 610, BRAIN_BG, BRAIN)
    s.text(260, 330, "100+", BRAIN, 110, "middle", weight="bold")
    s.text(260, 385, "behaviours, plays", INK, 24, "middle")
    s.text(260, 417, "and standing orders", INK, 24, "middle")
    s.raw(f"<line x1='110' y1='460' x2='410' y2='460' stroke='{LINE}'/>")
    s.text(260, 510, "+ training measures", SUB, 20, "middle")
    s.text(260, 545, "+ simulated devices", SUB, 20, "middle")
    s.text(260, 700, "all registered by name", BRAIN, 18, "middle", weight="bold")
    groups = [("Combat", 38, BRAIN), ("Orders", 29, BRAIN), ("Movement", 15, BRAIN), ("Weapons and vehicles", 14, MUSCLE),
              ("Reactions", 12, BRAIN), ("Standing orders (SOP)", 9, GOOD), ("Casualties and engineering", 9, MUSCLE),
              ("Engineers", 9, MUSCLE), ("Irregular forces", 6, CUST), ("Crowds and surrender", 4, CUST), ("Civilians", 2, CUST),
              ("Security", 1, CUST), ("Animals", 1, CUST)]
    mx = 38
    for i, (g, n, c) in enumerate(groups):
        y = 160 + i * 46
        s.text(500, y + 26, g, INK, 19)
        w = 700 * n / mx
        s.raw(f"<rect x='800' y='{y + 6}' width='{w}' height='28' rx='6' fill='{c}' opacity='0.85'/>")
    s.footer("Bar length shows the relative size of each group · groups as the code declares them (Group = \"Library/…\") · Hrot/Engine/Hrot.Core/MapDefinitions/Behavior/BehaviorNames.cs")
    s.save("16-behaviour-library.svg")


# ── 17. the catalogue, by domain ──────────────────────────────────────────────────────────────────────
def library_catalogue():
    s = Svg("HROT — the behaviour catalogue")
    s.header("The catalogue — from one soldier to aircraft and crowds", "A selection of the registered behaviours, by domain (✓ = proven by a passing scenario)")
    cols = [("Soldier", BRAIN, ["CombatPosture ✓", "TakeCover", "Flank ✓", "FightFromCover ✓", "FallBack", "DangerCrossing ✓", "Sentry ✓", "EvadeGrenade", "Break"]),
            ("Squad", BRAIN, ["ReactToContact ✓", "BoundingOverwatch ✓", "FireAndMovement ✓", "SuppressAndManeuver", "BreakContact", "SquadMarch ✓", "SupportByFire", "CasualtyCare ✓", "SquadDangerCrossing ✓"]),
            ("Platoon · company · HQ", BRAIN, ["PlatoonAttack ✓", "PlatoonDefend ✓", "PlatoonBound ✓", "PlatoonConvoy", "CompanyAttack", "CompanyDefend", "SupportCommand ✓", "UrbanMovement", "HoldTheLine"]),
            ("Buildings", BRAIN, ["ClearBuilding ✓", "ClearRoom", "ClearArea", "BreachDoor", "DoorLocksmith ✓", "ReactToFireFromBuilding", "FireFromSeat", "SquadFastRope ✓"]),
            ("Vehicles", MUSCLE, ["VehicleFightFromCover ✓", "LandPlatformAttack", "VehicleSupportByFire", "ShelterFromAir ✓", "PushThrough", "SquadEmbark ✓", "SquadDismount ✓", "ClearObstacle"]),
            ("Air · air defence", MUSCLE, ["AirPlatformStrike ✓", "AirPlatformAttack ✓", "AirArmedSearch", "DroneRecon", "DroneTeam", "EngageAircraft", "RadarSamEngage ✓", "Eject · EvadeAndSignal"]),
            ("Fires · engineers", MUSCLE, ["ArtilleryUnitStrike ✓", "PersonObserveFire", "SetUpWeapon ✓", "ManWeapon ✓", "ReconMinefield ✓", "ClearLane", "BackOut", "AssaultBridgeLayer…"]),
            ("Population", CUST, ["CivilianHsm ✓", "CivilianReact ✓", "Surrender ✓", "BatonCharge ✓", "Checkpoint ✓", "ComplyAtCheckpoint", "SwarmRaid ✓", "AnimalHsm ✓"])]
    for i, (t, c, names) in enumerate(cols):
        x = 60 + (i % 4) * 372; y = 140 + (i // 4) * 340
        s.box(x, y, 352, 320, "#FFFFFF", c)
        s.raw(f"<rect x='{x}' y='{y}' width='352' height='48' rx='14' fill='{c}'/><rect x='{x}' y='{y + 30}' width='352' height='18' fill='{c}'/>")
        s.text(x + 20, y + 33, t, "#FFFFFF", 21, weight="bold")
        for j, n in enumerate(names):
            s.text(x + 22, y + 82 + j * 27, n, INK, 15, mono=True)
    s.footer("Plus standing orders per kind of unit (BasicInfantrySop, BasicSquadSop, BasicPlatoonSop, BasicVehicleSop, CivilianSop, PilotSop …)")
    s.save("17-behaviour-catalogue.svg")


# ── 18. dynamic terrain ───────────────────────────────────────────────────────────────────────────────
def dynamic_terrain():
    s = Svg("HROT — the world changes while the simulation runs")
    s.header("A world that changes — while the simulation runs",
             "Every change reaches every node at once: sight, fire, movement, pathfinding and traffic follow it in the same step")
    s.box(60, 145, 940, 520, MUSCLE_BG, MUSCLE)
    s.text(90, 192, "DURING THE RUN", MUSCLE, 26, weight="bold"); s.text(330, 192, "caused by the simulation", SUB, 19)
    items = [("Windows break", "glass cracks, shatters, opens a line of fire"), ("Walls are breached", "by a charge, a tank or a bulldozer — a gap the AI uses"),
             ("Craters", "a shell or a bomb leaves a hole; roads block for everyone"), ("Trees fall", "felled by a blast, a tank or a bulldozer"),
             ("Buildings collapse", "and the rubble changes sight and movement"), ("Bridges are laid — and blown", "engineers lay and recover them; a blast drops them"),
             ("The bulldozer clears", "a roadblock, a wall or a tree, on order")]
    for i, (t, sub) in enumerate(items):
        y = 240 + i * 58
        s.raw(f"<circle cx='100' cy='{y - 7}' r='9' fill='{MUSCLE}'/>")
        s.text(122, y, t, INK, 21, weight="bold"); s.text(470, y, sub, SUB, 17)
    s.box(1040, 145, 500, 520, BRAIN_BG, BRAIN)
    s.text(1070, 192, "SHAPED BY THE AUTHOR", BRAIN, 24, weight="bold")
    s.text(1070, 222, "in the editor, before the run", SUB, 18)
    bullets(s, 1070, 280, ["place houses — level pads on slopes", "build walls, sandbags, barriers", "dig ditches and foxholes", "raise, lower, level the ground",
                           "from real maps: OpenStreetMap"], INK, 19, 50, BRAIN)
    s.text(1070, 630, "all breachable and destructible in the run", BRAIN, 17, weight="bold")
    s.box(60, 690, 1480, 110, GOOD_BG, GOOD, shadow=False)
    bullets(s, 90, 735, ["replicated to every node · recorded · rewound exactly on a seek and in replay", "the AI re-plans at once: a breach is a new way in, a crater a new obstacle, a felled tree a new cover"],
            INK, 19, 40, GOOD)
    s.footer("Demos: gw-shoot-the-window · va-dozer-breach-wall · bl-river-crossing · mf-engineers-answer")
    s.save("18-dynamic-terrain.svg")


# ── 19. tune a unit with sliders ──────────────────────────────────────────────────────────────────────
def sliders():
    s = Svg("HROT — tune a unit without programming")
    s.header("Tune a unit — with five sliders, no programming",
             "Per unit, in the editor's Brain tab: temperament and combat skill. Every behaviour reads them.")
    def slider(x, y, w, name, val, desc, effect, c, ticks=None):
        s.text(x, y, name, INK, 24, weight="bold")
        s.text(x + w, y, f"{val:.2f}", c, 22, "end", weight="bold")
        s.raw(f"<rect x='{x}' y='{y + 18}' width='{w}' height='10' rx='5' fill='{LINE}'/>")
        s.raw(f"<rect x='{x}' y='{y + 18}' width='{w * val}' height='10' rx='5' fill='{c}'/>")
        s.raw(f"<circle cx='{x + w * val}' cy='{y + 23}' r='13' fill='#FFFFFF' stroke='{c}' stroke-width='4'/>")
        if ticks:
            for tv, tn in ticks:
                s.raw(f"<line x1='{x + w * tv}' y1='{y + 34}' x2='{x + w * tv}' y2='{y + 44}' stroke='{MUTED}' stroke-width='2'/>")
                s.text(x + w * tv, y + 62, tn, MUTED, 14, "middle")
        dy = 84 if ticks else 52
        s.text(x, y + dy, desc, SUB, 17)
        s.text(x, y + dy + 24, effect, c, 16)
    s.box(60, 145, 900, 520, "#FFFFFF", BRAIN)
    s.text(90, 190, "TEMPERAMENT", BRAIN, 22, weight="bold")
    rows = [("Bravery", 0.5, "how much exposure he accepts on his own initiative", "→ advances more · takes cover, goes prone and flees less"),
            ("Obedience", 0.8, "how far he follows an order that exposes him", "→ holds his men to the trained standard"),
            ("Nerve", 0.5, "how much danger before he goes to ground or breaks", "→ stress builds slower · breaks later"),
            ("Resolve", 0.5, "how unwilling he is to give up", "→ 0 surrenders at once · 1 fights to the end")]
    for i, (n, v, d, e) in enumerate(rows):
        slider(90, 238 + i * 112, 830, n, v, d, e, BRAIN)
    s.box(1000, 145, 540, 520, "#FFFFFF", MUSCLE)
    s.text(1030, 190, "COMBAT SKILL", MUSCLE, 22, weight="bold")
    slider(1030, 260, 480, "Proficiency", 0.6, "how well he fights", "→ spread, bursts, reaction time", MUSCLE,
           [(0.1, "Untrained"), (0.35, "Militia"), (0.6, "Regular"), (0.8, "Veteran"), (0.95, "Elite")])
    bullets(s, 1030, 430, ["how fast he spots and identifies", "how he shoots from cover", "regulars under orders do not flee"], INK, 17, 32, MUSCLE)
    s.text(1030, 620, "each slider shows the type's value · reset", SUB, 16)
    s.box(60, 690, 1480, 110, GOOD_BG, GOOD, shadow=False)
    s.text(90, 735, "The same behaviour, different soldiers:", INK, 20, weight="bold")
    s.text(90, 770, "militia break and run · regulars hold · a fanatic never surrenders — demo ts-fire-discipline, ts-house-defenders", SUB, 18)
    s.footer("Hrot/Editor/Hrot.Editor.AiShared/Shell/BrainSettings.cs · the traits feed the utility decisions and the stress model")
    s.save("19-tune-with-sliders.svg")


# ── 20. standing operating procedures ─────────────────────────────────────────────────────────────────
def sop():
    s = Svg("HROT — standing operating procedures")
    s.header("Standing orders — what a unit does when nobody tells it",
             "Four sources start a behaviour; one gate ranks them. The SOP fills every gap — so units are never brain-dead.")
    # left: who decides
    s.box(60, 145, 560, 640, "#FFFFFF", BRAIN)
    s.text(90, 190, "WHO DECIDES", BRAIN, 22, weight="bold")
    layers = [("Operator order", "the instructor or a player", BRAIN), ("Superior's order", "down the command chain", BRAIN),
              ("Standing orders (SOP)", "the unit's own default", GOOD)]
    for i, (t, sub, c) in enumerate(layers):
        y = 220 + i * 92
        s.box(90, y, 500, 74, BRAIN_BG if c == BRAIN else GOOD_BG, c, rx=10, shadow=False)
        s.text(112, y + 32, t, c, 20, weight="bold"); s.text(112, y + 58, sub, SUB, 16)
    s.text(590, 190, "highest first", MUTED, 15, "end")
    s.text(90, 530, "REACTIONS interrupt any of them", MUSCLE, 18, weight="bold")
    lad = ["Alert", "Contact", "Under fire", "Hit", "Grenade", "Break"]
    for i, t in enumerate(lad):
        x = 90 + i * 84
        h = 22 + i * 12
        s.raw(f"<rect x='{x}' y='{640 - h}' width='78' height='{h}' rx='6' fill='{MUSCLE}' opacity='{0.35 + i * 0.12}'/>")
        s.text(x + 39, 660, t, INK, 13, "middle")
    s.text(90, 692, "more urgent replaces less urgent", SUB, 16)
    s.text(90, 718, "the task pauses — and resumes after", SUB, 16)
    s.text(90, 746, "+ rules of engagement per unit: hold fire · return fire · fire at will", BRAIN, 15, weight="bold")
    # right: the SOP table
    s.box(660, 145, 880, 640, GOOD_BG, GOOD)
    s.text(690, 190, "EXAMPLE — BasicInfantrySop", GOOD, 22, weight="bold")
    s.text(690, 220, "rows in order · the first true row wins · each row a condition and a reaction", SUB, 17)
    rows = [("under a live commander, or aboard", "nothing — his leader or vehicle decides"),
            ("hit (fresh)", "FightFromCover — urgency Hit"),
            ("a near miss", "FightFromCover — urgency Under fire"),
            ("first threat, and rules say hold fire", "FallBack — withdraw"),
            ("first threat", "FightFromCover — urgency Contact"),
            ("nothing happening", "Idle")]
    s.text(700, 262, "WHEN", MUTED, 14, weight="bold"); s.text(1155, 262, "DO", MUTED, 14, weight="bold")
    for i, (w, d) in enumerate(rows):
        y = 280 + i * 76
        s.raw(f"<rect x='690' y='{y}' width='820' height='64' rx='10' fill='#FFFFFF' stroke='{LINE}'/>")
        s.raw(f"<circle cx='718' cy='{y + 32}' r='15' fill='{GOOD}'/>")
        s.text(718, y + 38, str(i + 1), "#FFFFFF", 16, "middle", weight="bold")
        s.text(745, y + 38, w, INK, 17)
        s.arrow(1120, y + 32, 1145, y + 32, GOOD, 2.5)
        s.text(1155, y + 38, d, GOOD, 16, weight="bold")
    s.text(690, 765, "also: BasicSquadSop · BasicPlatoonSop · BasicVehicleSop · CivilianSop · PilotSop · InertSop", SUB, 16)
    s.footer("An SOP is itself a behaviour tree — edited like any other · Hrot/Subsystems/Hrot.AI.Behaviors/Brains/BasicInfantrySop.cs")
    s.save("20-standing-orders.svg")


# ── 21. utility decisions ─────────────────────────────────────────────────────────────────────────────
def utility():
    s = Svg("HROT — utility decisions")
    s.header("Utility decisions — scored, not scripted",
             "Each option is scored from what the soldier knows; the best wins. Tuned by curves and weights you can see.")
    # pipeline
    steps = [("Inputs", "0..1 values he knows:\nhealth, ammo, enemy strength,\nunder fire, best cover found", BRAIN),
             ("Curves", "each input through a curve:\nlinear, threshold, logistic,\nbell, step, quadratic …", MUSCLE),
             ("Score", "weighted product per option,\ndamped by temperament\nand stress", GOOD),
             ("Choose", "highest score wins;\na small bonus for the current\nwinner stops flip-flopping", CUST)]
    for i, (t, sub, c) in enumerate(steps):
        x = 60 + i * 375
        s.box(x, 145, 340, 200, "#FFFFFF", c)
        s.text(x + 22, 188, f"{i + 1}  {t}", c, 24, weight="bold")
        for j, ln in enumerate(sub.split("\n")): s.text(x + 22, 228 + j * 28, ln, SUB, 17)
        if i < 3: s.arrow(x + 342, 245, x + 372, 245, WIRE, 3)
    # example
    s.box(60, 375, 1000, 420, "#FFFFFF", BRAIN)
    s.text(90, 418, "EXAMPLE — CombatPostureDecision, re-scored continuously", BRAIN, 21, weight="bold")
    opts = [("Advance and attack", "health · ammo · enemy weaker", 0.32, "damped by caution, stress"),
            ("Take cover", "hurt or under fire · good cover found · enemy stronger", 0.81, "damped by boldness"),
            ("Suppress", "ammo · live target · health · not pinned", 0.55, "damped by stress"),
            ("Flee", "health low · safe retreat found · enemy much stronger", 0.12, "damped by boldness, orders"),
            ("Hold", "baseline", 0.22, "")]
    for i, (n, inp, sc, damp) in enumerate(opts):
        y = 450 + i * 66
        win = sc == max(o[2] for o in opts)
        s.text(90, y + 22, n, GOOD if win else INK, 19, weight="bold")
        s.text(90, y + 46, inp, SUB, 14)
        s.raw(f"<rect x='560' y='{y + 8}' width='300' height='22' rx='5' fill='{LINE}'/>")
        s.raw(f"<rect x='560' y='{y + 8}' width='{300 * sc}' height='22' rx='5' fill='{GOOD if win else BRAIN}'/>")
        s.text(870, y + 25, f"{sc:.2f}", GOOD if win else INK, 17, weight="bold")
        if damp: s.text(560, y + 50, damp, MUTED, 13)
        if win: s.text(935, y + 25, "◀ wins", GOOD, 17, weight="bold")
    s.text(90, 785, "scores illustrative — one moment of one soldier under fire", MUTED, 14)
    s.box(1100, 375, 440, 420, GOOD_BG, GOOD)
    s.text(1125, 418, "SEE WHY — live", GOOD, 21, weight="bold")
    bullets(s, 1125, 465, ["the Brain tab shows every decision", "its winner and the margin", "how often it switched", "each input's live value",
                           "the history in replay"], INK, 17, 38, GOOD)
    s.text(1125, 690, "shipped decisions: posture, attack", SUB, 15)
    s.text(1125, 714, "approach, threat ranking, weapon", SUB, 15)
    s.text(1125, 738, "choice, squad contact, crossing …", SUB, 15)
    s.footer("FDP/Toolkits/Fdp.Toolkits/Utility/StarterPack/CombatPostureDecision.cs · usable from behaviour trees, state machines and blueprints")
    s.save("21-utility-decisions.svg")


# ── 22. combined forms, down the command chain ────────────────────────────────────────────────────────
def combinations():
    s = Svg("HROT — behaviours composed down the chain")
    s.header("Composed, not monolithic — the forms work together",
             "A company attack in the shipped library: state machines command, trees execute, a utility decision chooses")
    chain = [("CompanyAttack", "state machine (HSM)", "phases: approach, assault, reserve", BRAIN, "orders each platoon"),
             ("PlatoonAttack", "state machine (HSM)", "base of fire, flank, assault, consolidate", BRAIN, "orders each squad"),
             ("BoundingOverwatch", "behaviour tree", "one element moves, one covers", MUSCLE, "each soldier, under fire"),
             ("CombatPosture", "behaviour tree + utility decision", "advance · cover · suppress · flee · hold", GOOD, "nests AttackApproachDecision")]
    for i, (n, kind, what, c, nxt) in enumerate(chain):
        y = 150 + i * 152
        s.box(60, y, 760, 118, "#FFFFFF", c)
        s.text(90, y + 45, n, c, 26, weight="bold", mono=True); s.pill(500, y + 18, kind, c, BRAIN_BG if c == BRAIN else (MUSCLE_BG if c == MUSCLE else GOOD_BG), 14, mono=False)
        s.text(90, y + 88, what, SUB, 18)
        if i < 3:
            s.arrow(200, y + 120, 200, y + 150, c, 3, "arB" if c == BRAIN else "arM")
            s.text(222, y + 141, nxt, MUTED, 15)
    s.box(870, 150, 670, 300, CUST_BG, CUST)
    s.text(900, 195, "MORE COMBINATIONS IN USE", CUST, 21, weight="bold")
    bullets(s, 900, 245, ["CivilianSop (tree) runs CivilianHsm and", "CivilianReact (state machines)",
                          "a mission blueprint runs library trees as", "tasks: MoveToLocation, FireAtTarget",
                          "a blueprint can be a tree's action node"], INK, 17, 38, CUST)
    s.box(870, 480, 670, 300, GOOD_BG, GOOD)
    s.text(900, 525, "ONE MECHANISM", GOOD, 21, weight="bold")
    bullets(s, 900, 575, ["any form hosts any other as a child", "they share the same C# nodes", "a utility decision plugs into each:",
                          "  tree · state machine · blueprint", "edit one level without touching the rest"], INK, 17, 38, GOOD)
    s.footer("CompanyBehaviors.cs · PlatoonAttackBehavior.cs · BoundingOverwatchBehavior.cs · CombatPostureBehavior.cs · HostedSubtree.cs")
    s.save("22-composed-behaviours.svg")


# ── 23. aggregated (stochastic) units ─────────────────────────────────────────────────────────────────
def aggregated():
    s = Svg("HROT — aggregated units")
    s.header("Aggregated units — whole units fought as numbers",
             "A whole platoon, company or battalion as ONE entity, fought as numbers — split into real units when the fight comes close")
    # the unit
    s.box(60, 145, 450, 330, BRAIN_BG, BRAIN)
    s.text(90, 188, "ONE ENTITY, MANY SLOTS", BRAIN, 21, weight="bold")
    s.text(90, 216, "a platoon, company or battalion", SUB, 17)
    for i in range(3):
        for j in range(8):
            x = 92 + j * 48; y = 238 + i * 46
            col = MUSCLE if (i == 2 and j > 5) else BRAIN
            s.raw(f"<rect x='{x}' y='{y}' width='40' height='36' rx='6' fill='#FFFFFF' stroke='{col}' stroke-width='2'/>")
            s.raw(f"<rect x='{x + 4}' y='{y + 26}' width='{32 * (0.4 + 0.6 * ((i * 8 + j) % 5) / 4)}' height='5' rx='2' fill='{GOOD}'/>")
    s.text(90, 400, "each man or vehicle a slot: health, ammunition, stress", SUB, 16)
    s.text(90, 428, "the same orders, reports and SITREPs as real units", BRAIN, 16, weight="bold")
    s.text(90, 456, "the NATO symbol shows what it is made of", SUB, 16)
    # move / sense / fight
    cols = [("MOVE", "as a shape on the map", ["route on roads and terrain", "the slowest member's pace", "× terrain × posture × suppression", "a column or a line, with depth"], MUSCLE),
            ("SENSE", "detection as a chance", ["range, line of sight, signature", "moving or firing is seen sooner", "chances accumulate into a contact", "the same SPOT reports up the chain"], MUSCLE),
            ("FIGHT", "attrition as numbers", ["killer–victim tables generated", "from the real weapon and armour", "suppression and morale per slot", "seeded dice: deterministic runs"], MUSCLE)]
    for i, (t, sub, items, c) in enumerate(cols):
        x = 540 + i * 340
        s.box(x, 145, 320, 330, MUSCLE_BG, c)
        s.text(x + 22, 188, t, c, 24, weight="bold"); s.text(x + 22, 216, sub, SUB, 16)
        bullets(s, x + 22, 262, items, INK, 16, 38, c)
    # resolution ladder
    s.box(60, 505, 1480, 290, "#FFFFFF", GOOD)
    s.text(90, 548, "CHANGING RESOLUTION — one level at a time, before contact", GOOD, 21, weight="bold")
    lv = [("Stochastic company", "numbers"), ("Stochastic platoons", "numbers"), ("Squads", "real units"), ("Soldiers and vehicles", "every man")]
    for i, (t, sub) in enumerate(lv):
        x = 90 + i * 360
        fill = CUST_BG if i < 2 else BRAIN_BG; c = CUST if i < 2 else BRAIN
        s.box(x, 575, 300, 80, fill, c, rx=10, shadow=False)
        s.text(x + 150, 610, t, c, 19, "middle", weight="bold"); s.text(x + 150, 636, sub, SUB, 15, "middle")
        if i < 3:
            s.arrow(x + 302, 600, x + 356, 600, GOOD, 3, "arG"); s.arrow(x + 356, 632, x + 302, 632, MUTED, 2, "ar")
    s.text(90, 690, "split ▶", GOOD, 17, weight="bold")
    s.text(160, 690, "the fight comes near (a predictive radius): plan top-down, create units bottom-up, hand over in ONE tick", SUB, 16)
    s.text(90, 722, "◀ merge", MUTED, 17, weight="bold")
    s.text(175, 722, "out of contact for a while (hysteresis): sum the slots back, smallest units first", SUB, 16)
    s.text(90, 760, "every identity kept — the same units, orders, reports and recording across every switch", GOOD, 17, weight="bold")
    s.footer("🧪 experimental, merged · docs/designs/aggregate-units/DESIGN_Stochastic_Units_And_Resolution.md · the standard multi-resolution approach")
    s.save("23-aggregated-units.svg")


# ── 24. the AI agent's full loop over HTTP ────────────────────────────────────────────────────────────
def agent_loop():
    s = Svg("HROT — an AI agent can run the whole loop")
    s.header("Built to be driven by an AI agent — the whole loop, over HTTP",
             "Every node serves a documented debug API — hundreds of routes, self-describing at GET /help — plus an MCP server")
    import math
    cx, cy, R, Rx, Ry = 520, 500, 250, 330, 250
    steps = [("Design", "reads the design docs,\nwrites the plan", BRAIN), ("Implement", "code + behaviour assets;\nhot-reloaded, no restart", BRAIN),
             ("Author a scenario", "units, orders, rules —\nover /scenario, /entities", MUSCLE), ("State the goal", "checks.json: what must\nhappen, by when", MUSCLE),
             ("Run and judge", "/director/verify: every\nrow PASS or FAIL", GOOD), ("Snapshot", "/director/stills: pictures\nof the moments that matter", GOOD),
             ("Regression", "the scenario joins the\nnightly suite + a golden", CUST)]
    n = len(steps)
    s.raw(f"<ellipse cx='{cx}' cy='{cy}' rx='{Rx}' ry='{Ry}' fill='none' stroke='{LINE}' stroke-width='3' stroke-dasharray='10 8'/>")
    s.text(cx, cy - 10, "the agent", INK, 26, "middle", weight="bold")
    s.text(cx, cy + 22, "from requirement", SUB, 18, "middle"); s.text(cx, cy + 46, "to a proven feature", SUB, 18, "middle")
    for i, (t, sub, c) in enumerate(steps):
        a = -math.pi / 2 + 2 * math.pi * i / n
        x = cx + Rx * math.cos(a); y = cy + Ry * math.sin(a)
        s.box(x - 110, y - 50, 220, 100, "#FFFFFF", c, rx=12)
        s.text(x, y - 18, f"{i + 1} {t}", c, 18, "middle", weight="bold")
        for j, ln in enumerate(sub.split("\n")): s.text(x, y + 8 + j * 21, ln, SUB, 14, "middle")
    # right: the API surface
    s.box(1000, 145, 540, 650, "#FFFFFF", WIRE)
    s.text(1030, 190, "THE API SURFACE (bar = share of routes)", INK, 21, weight="bold")
    areas = [("entities", 45, "spawn, inspect, command"), ("director", 24, "verify, stills, films"), ("assets", 17, "behaviour trees, HSMs, blueprints"),
             ("training", 15, "plans, trainees, attempts"), ("ui", 13, "drive the real UI, hidden window"), ("replay", 11, "open, seek, review"),
             ("scenario", 8, "load, save, paste"), ("sim", 7, "play, pause, step"), ("commanders", 7, "orders down the chain"), ("breakpoints", 6, "stop when a rule fires")]
    for i, (a, k, g) in enumerate(areas):
        y = 232 + i * 52
        s.text(1030, y, "/" + a, BRAIN, 17, mono=True, weight="bold")
        s.raw(f"<rect x='1200' y='{y - 14}' width='{k * 4}' height='16' rx='4' fill='{BRAIN}' opacity='0.8'/>")
        s.text(1030, y + 22, g, SUB, 14)
    s.text(1030, 768, "+ diagnostics, trace, cluster, exercises …", MUTED, 15)
    s.footer("Hrot/Subsystems/Hrot.Editor/DebugApi/DebugApiRouteDocs.cs · scripts/scenario-regression.sh · this codebase is itself developed this way")
    s.save("24-ai-agent-loop.svg")


# ── 25. objectives, measures, evaluation ──────────────────────────────────────────────────────────────
def objectives():
    s = Svg("HROT — objectives, measures, evaluation")
    s.header("Judged by measurable conditions — not by impression",
             "The same machinery scores an exercise, a trainee, and the engine's own test scenarios")
    s.box(60, 145, 470, 470, BRAIN_BG, BRAIN)
    s.text(90, 188, "OBJECTIVES", BRAIN, 23, weight="bold")
    s.text(90, 216, "what must happen", SUB, 17)
    bullets(s, 90, 262, ["take an area", "hold it until a deadline", "keep a minimum of men", "destroy the targets", "composites: all of · any of · weighted"],
            INK, 18, 40, BRAIN)
    s.text(90, 540, "tracked live → the exercise result", BRAIN, 17, weight="bold")
    s.box(565, 145, 470, 470, MUSCLE_BG, MUSCLE)
    s.text(595, 188, "MEASURES", MUSCLE, 23, weight="bold")
    s.text(595, 216, "how well — from a library of measures", SUB, 17)
    for i, m in enumerate(["HitRatio", "FirstRoundHitRatio", "TimeToFirstHit", "ReactionTime", "BurstDiscipline", "RouteAdherence", "MuzzleSafety", "HoldArea · ReachArea"]):
        s.text(595, 262 + i * 38, m, INK, 17, mono=True)
    s.text(595, 580, "a standard per measure: GO / NO-GO", MUSCLE, 17, weight="bold")
    s.box(1070, 145, 470, 470, GOOD_BG, GOOD)
    s.text(1100, 188, "RULES THAT REACT", GOOD, 23, weight="bold")
    s.text(1100, 216, "when … then …", SUB, 17)
    s.raw(f"<rect x='1100' y='240' width='410' height='92' rx='10' fill='#FFFFFF' stroke='{GOOD}'/>")
    s.text(1120, 272, "WHEN Blue reaches the bridge", INK, 16, weight="bold")
    s.text(1120, 298, "  hold 10 s · delay · cooldown · repeat", SUB, 14)
    s.text(1120, 320, "THEN send the reserve · message · score", INK, 16, weight="bold")
    bullets(s, 1100, 380, ["drive the exercise and the scoring", "the instructor sees every rule live", "each trainee's display reads the same data"], INK, 17, 38, GOOD)
    s.box(60, 640, 1480, 155, "#FFFFFF", WIRE)
    s.text(90, 682, "EVIDENCE FOR EVERY JUDGEMENT", INK, 21, weight="bold")
    s.text(90, 716, "the timeline indexes every shot, hit, casualty, order, report and decision — click a score, jump to the moment that earned it", SUB, 17)
    s.text(90, 750, "deterministic runs: the same plan scores the same — a different result means different decisions", SUB, 17)
    s.footer("Library/Objectives in the behaviour registry · the scenario checks (checks.json) use the same conditions")
    s.save("25-objectives-and-evaluation.svg")


# ── 26. self-training and training management ─────────────────────────────────────────────────────────
def self_training():
    s = Svg("HROT — self-training and training management")
    s.header("Self-training — a station, a plan, and a record that remembers",
             "A trainee trains on his own; the system keeps his plan, his progress and the evidence of every attempt")
    flow = [("Check in", "with his real equipment\n(rifle, binoculars replica)", BRAIN), ("Choose", "the next step of his plan,\nor the recommended one", BRAIN),
            ("Briefing", "the task, the standard,\nthe conditions", MUSCLE), ("Run", "judged live; HUD bars\nshow his measures", MUSCLE),
            ("Debrief", "verdict, indicators, cards,\nreplay of any moment", GOOD), ("Progress", "proficiency per skill,\nover the weeks", GOOD)]
    for i, (t, sub, c) in enumerate(flow):
        x = 60 + i * 250
        s.box(x, 150, 225, 160, "#FFFFFF", c)
        s.raw(f"<circle cx='{x + 30}' cy='{185}' r='17' fill='{c}'/>")
        s.text(x + 30, 191, str(i + 1), "#FFFFFF", 17, "middle", weight="bold")
        s.text(x + 56, 192, t, c, 20, weight="bold")
        for j, ln in enumerate(sub.split("\n")): s.text(x + 18, 240 + j * 26, ln, SUB, 15)
        if i < 5: s.arrow(x + 226, 230, x + 248, 230, WIRE, 2.5)
    s.box(60, 345, 720, 450, BRAIN_BG, BRAIN)
    s.text(90, 390, "TRAINING MANAGEMENT", BRAIN, 22, weight="bold")
    bullets(s, 90, 440, ["plans with levels, per skill", "a step unlocks by level, a step passed, proficiency or release",
                         "rehearsals are earned: after a NO-GO, cool-down and re-training", "proficiency fades with time; the weakest skill is recommended",
                         "the instructor's web app: trainees, plans, progress, releases", "nothing is lost: every attempt recorded with its evidence"],
            INK, 17, 50, BRAIN)
    s.box(820, 345, 720, 450, GOOD_BG, GOOD)
    s.text(850, 390, "TRAINING TYPES TODAY", GOOD, 22, weight="bold")
    types = [("✓", "Land navigation", "checkpoints, forbidden areas, time limits"), ("✓", "Marksmanship", "scored faces, pop-ups, aim traces, M-1 … M-11"),
             ("✓", "Drone operator", "flying, faults injected, reactions judged"), ("✓", "Observation and designation", "range, hand over, lase on code"),
             ("✓", "Emergency procedures", "device faults, the reaction judged"), ("✓", "Crew cabins", "driver and gunner together"),
             ("…", "in progress", "drone course · fire control · more")]
    for i, (mk, t, sub) in enumerate(types):
        y = 438 + i * 50
        s.text(850, y, mk, GOOD, 20, weight="bold"); s.text(880, y, t, INK, 18, weight="bold"); s.text(880, y + 22, sub, SUB, 14)
    s.footer("The same objectives and standards as an exercise · started from the editor's Start screen or a CGF node with its UI")
    s.save("26-self-training.svg")


# ── 27. LLM commanders over game AI ───────────────────────────────────────────────────────────────────
def llm_commander():
    s = Svg("HROT — an LLM commands, the game AI executes")
    s.header("An LLM in the commander's seat — the game AI does the fighting",
             "The model decides at platoon or company level; squads and soldiers run HROT's tested behaviours. It can run locally.")
    # levels
    lv = [("LLM COMMANDER", "platoon or company · a local model or an outside agent", CUST, CUST_BG),
          ("Platoon plays", "attack, defend, bound — game AI", BRAIN, BRAIN_BG), ("Squads", "drills, SOPs, reactions — game AI", BRAIN, BRAIN_BG),
          ("Soldiers", "posture, cover, fire, stress — game AI", BRAIN, BRAIN_BG)]
    for i, (t, sub, c, bg) in enumerate(lv):
        y = 150 + i * 92; w = 470 - i * 30; x = 60 + i * 15
        s.box(x, y, w, 74, bg, c, rx=10, dash="8 5" if i == 0 else None)
        s.text(x + 20, y + 32, t, c, 19, weight="bold"); s.text(x + 20, y + 58, sub, SUB, 14)
    s.text(70, 535, "only what was REPORTED — never ground truth", CUST, 16, weight="bold")
    # IN
    s.box(560, 145, 470, 470, "#FFFFFF", BRAIN)
    s.text(585, 188, "IN — the briefing (text)", BRAIN, 21, weight="bold")
    blocks = [("Stable prefix", "role, rules, tools, order of battle,\nnamed places + terrain facts: seen from,\ncover, vehicle access, travel minutes"),
              ("Snapshot", "each squad: strength, ammo, task, place,\nlast report age · objectives · orders in force"),
              ("Radio log", "\"14:02:10 ALPHA: contact, 3 enemy,\nhouse 2, 120 m NE of the church, engaging\""),
              ("His estimate", "his own short running notes")]
    y = 220
    for t, sub in blocks:
        s.text(585, y, t, INK, 17, weight="bold")
        for j, ln in enumerate(sub.split("\n")): s.text(585, y + 24 + j * 22, ln, SUB, 14)
        y += 30 + 22 * len(sub.split("\n")) + 14
    # OUT
    s.box(1070, 145, 470, 470, "#FFFFFF", CUST)
    s.text(1095, 188, "OUT — one decision (JSON schema)", CUST, 21, weight="bold")
    js = ['{ "assessment": { situation, enemy_likely_coa,', '                  main_risk },', '  "intent": { main_effort, scheme, end_state },',
          '  "orders": [ { unit, task, objective, via,', '             start, complete_when, abort_when,', '             purpose } ],',
          '  "contingencies": [ { trigger, orders } ],', '  "next_decision": { not_later_than, wake_on } }']
    for j, ln in enumerate(js): s.text(1095, 228 + j * 26, ln, INK, 13.5, mono=True)
    s.text(1095, 456, "task = an order kind or a library play, or CONTINUE", SUB, 15)
    s.text(1095, 482, "conditions: at time · unit at · task done · contact ·", SUB, 15)
    s.text(1095, 504, "strength below · enemy seen at", SUB, 15)
    s.text(1095, 556, "checked: an illegal order is refused", CUST, 16, weight="bold")
    s.text(1095, 582, "with its reason, and the mind is woken to correct it", SUB, 15)
    s.arrow(1032, 380, 1068, 380, WIRE, 3)
    # bottom
    s.box(60, 640, 1480, 155, GOOD_BG, GOOD, shadow=False)
    s.text(90, 680, "THEN HROT CARRIES IT", GOOD, 20, weight="bold")
    bullets(s, 90, 718, ["issued as ordinary orders down the chain — SOPs and reactions unchanged, all recorded",
                         "a watcher runs each order's timing and the contingencies between calls — no model call needed"], INK, 17, 34, GOOD)
    bullets(s, 900, 718, ["minds: scripted · an agent over HTTP · a local model", "every call and verdict kept in the model log"], INK, 17, 34, GOOD)
    s.footer("🧪 experimental · proven: llm-platoon-attack, llm-platoon-duel, a company over aggregated platoons · docs/designs/llm-commander/DESIGN_LLM_Commander.md")
    s.save("27-llm-commander.svg")


# ── 28. built to be watched: monitoring, debugging, live editing — for a person and for an agent ─────
def observability():
    s = Svg("HROT — every value visible, every value editable")
    s.header("Built to be watched — every value visible, every value editable",
             "Monitoring and debugging were designed in from the start, and each tool has two front ends: a window and an HTTP route")
    tiles = [("Entity dump", "every component of any entity —\nnested structs, fixed arrays, events", "Entity Inspector", "GET /entities/{id} · /field", BRAIN),
             ("Live ECS editing", "change any field of any component\nwhile the exercise runs", "Inspector, per field", "POST /entities/{id}/component", BRAIN),
             ("Data breakpoints", "stop when a value, a birth or death,\nan area entered, a tree or HSM step\nor a task's end matches — on its N-th hit", "Data Breakpoint Manager", "/breakpoints · step · continue", MUSCLE),
             ("Blackboard watch", "behaviour variables live, by name;\nstage a write into a running unit", "Watch panel · Details", "/entities/{id}/variables", MUSCLE),
             ("Why it did that", "doing and why, utility scores, memory,\nits journal; stop when it changes\nits mind; behaviour traces", "Details ▸ Brain", "/brain · /memory · /journal/break", GOOD),
             ("Every run on record", "step, scrub, search by condition,\ncompare components across stations", "Replay Browser", "/replay/* · /director/stills", GOOD),
             ("The real UI, driven", "keys, mouse, HUD buttons by name —\nwindow hidden; the last minutes of\ninput saved for a bug report", "a saved input file, replayed", "/ui/* · /ui/input/record", CUST),
             ("The wire, seen", "per-translator sent / received counts;\na capture of what crossed DDS;\na diagnostic dump per node", "ddsmonitor · ExCon", "/diagnostics · /cluster/…/dump", CUST)]
    for i, (t, d, ui, api, c) in enumerate(tiles):
        col, row = i % 4, i // 4
        x = 60 + col * 375; y = 140 + row * 300
        s.box(x, y, 355, 280, "#FFFFFF", c, rx=12)
        s.text(x + 20, y + 38, t, c, 20, weight="bold")
        for j, ln in enumerate(d.split("\n")): s.text(x + 20, y + 72 + j * 22, ln, SUB, 15)
        s.raw(f"<line x1='{x + 20}' y1='{y + 180}' x2='{x + 335}' y2='{y + 180}' stroke='{LINE}' stroke-width='1.5'/>")
        s.text(x + 20, y + 210, "👤", INK, 17); s.text(x + 50, y + 210, ui, INK, 15, weight="bold")
        s.text(x + 20, y + 248, "🤖", INK, 17); s.text(x + 50, y + 248, api, BRAIN, 13.5, mono=True)
    s.box(60, 745, 1480, 60, GOOD_BG, GOOD, shadow=False, rx=10)
    s.text(90, 783, "Free when off:", GOOD, 18, weight="bold")
    s.text(235, 783, "breakpoint snapshots only while one is armed · traces only for the units observed · the input recorder allocates nothing per frame",
           INK, 16)
    s.footer("👤 the developer in the editor · 🤖 an AI agent or a test over HTTP / MCP — the same seam behind both · with slide 24, the agent's whole loop")
    s.save("28-observability.svg")


# ── 29. terrain from OpenStreetMap ────────────────────────────────────────────────────────────────────
def terrain_osm():
    s = Svg("HROT — a terrain from any place on OpenStreetMap")
    s.header("Your area of operations in minutes — from OpenStreetMap",
             "File ▸ New ▸ Terrain from OpenStreetMap… — or the same pipeline as a command-line tool")
    steps = [("1 Search", "a place by name"), ("2 Draw", "the area — a town\nand its surroundings,\nanywhere"), ("3 Preview", "buildings, woods, water,\nroads — counts and a\nload verdict"),
             ("4 Import", "OSM features +\nCopernicus heights +\na SUMO road network"), ("5 Fight", "open it in a new\nscenario")]
    for i, (t, d) in enumerate(steps):
        x = 60 + i * 300
        s.box(x, 145, 260, 150, BRAIN_BG, BRAIN, rx=12)
        s.text(x + 20, 185, t, BRAIN, 21, weight="bold")
        for j, ln in enumerate(d.split("\n")): s.text(x + 20, 218 + j * 22, ln, SUB, 15)
        if i < 4: s.arrow(x + 262, 220, x + 296, 220, BRAIN, 3, "arB")
    s.text(60, 352, "WHAT EACH MAP FEATURE BECOMES", INK, 20, weight="bold")
    rows = [("building", "an ENTERABLE house: storeys from its tags, doors at its entrances or facing the road,"),
            ("", "windows on every storey, a pitched or flat roof, no openings on a shared wall"),
            ("road", "a SUMO road network that carries our heights, levelled across its width"),
            ("bridge", "a deck from bank to bank — crossed by men, vehicles and traffic, and it can be blown"),
            ("wood · tree", "wooded areas by density, lone trees and tree rows — cover and concealment"),
            ("wall · fence · hedge", "obstacles with their heights"),
            ("water", "rivers and lakes, impassable on foot")]
    for i, (k, v) in enumerate(rows):
        y = 395 + i * 38
        if k: s.pill(60, y - 24, k, MUSCLE, MUSCLE_BG, 14)
        s.text(300, y, v, INK, 17)
    s.box(1080, 340, 460, 300, "#FFFFFF", GOOD, rx=12)
    s.text(1105, 380, "SIZED FOR WHAT HROT RUNS", GOOD, 19, weight="bold")
    for k, lines in enumerate([["an area too heavy is refused", "before any import work"], ["tuned for town-sized areas", "and battalion-size forces"], ["the navmesh is baked at", "import — opening is quick"]]):
        y0 = 430 + k * 70
        s.raw(f"<circle cx='1110' cy='{y0 - 6}' r='4' fill='{GOOD}'/>")
        for j, ln in enumerate(lines): s.text(1125, y0 + j * 26, ln, INK, 17)
    s.box(60, 670, 1480, 120, WIRE_BG, WIRE, shadow=False, rx=12)
    s.text(90, 708, "OR BRING YOUR OWN", INK, 19, weight="bold")
    s.text(90, 742, "import a terrain made for another simulator — heights, every building with its storeys, doors and windows, trees, roads:", INK, 16)
    s.text(90, 770, "a town-sized terrain imports and loads in seconds · on the UTM grid · the area changes at runtime afterwards (slide 18)", INK, 16)
    s.footer("✅ live on Windows · data © OpenStreetMap contributors, Copernicus GLO-30 · docs/DESIGN_Terrain_From_OSM.md · docs/DESIGN_Terrain_Import_UTM.md")
    s.save("29-terrain-from-osm.svg")


# ── 30. SUMO ground traffic ───────────────────────────────────────────────────────────────────────────
def sumo_traffic():
    s = Svg("HROT — living roads: SUMO traffic in the battle")
    s.header("Living roads — SUMO traffic that reacts to the fight",
             "Eclipse SUMO, the open-source traffic simulator, drives the background cars and pedestrians on the terrain's own road network")
    # left: architecture
    s.box(60, 145, 420, 150, MUSCLE_BG, MUSCLE, rx=12)
    s.text(85, 185, "TRAFFIC NODE", MUSCLE, 20, weight="bold")
    for j, ln in enumerate(["SUMO: hundreds of cars and", "pedestrians, traffic lights —", "its own node, or inside the editor"]): s.text(85, 215 + j * 24, ln, SUB, 16)
    s.arrow(270, 298, 270, 345, WIRE, 3)
    s.text(300, 328, "only the motion, over DDS", WIRE, 15)
    s.box(60, 350, 420, 140, BRAIN_BG, BRAIN, rx=12)
    s.text(85, 390, "EVERY NODE", BRAIN, 20, weight="bold")
    for j, ln in enumerate(["follows each car along its lane", "(dead reckoning) and draws the", "roads and lights — 2-D and 3-D"]): s.text(85, 420 + j * 24, ln, SUB, 16)
    s.box(60, 515, 420, 200, GOOD_BG, GOOD, rx=12)
    s.text(85, 555, "REAL WHERE IT MATTERS", GOOD, 20, weight="bold")
    for j, ln in enumerate(["near any HROT unit a car", "is a full entity: sensors, line of", "sight, bullets and blasts see it,", "our vehicles avoid it — elsewhere", "it is drawn only, even off the map"]):
        s.text(85, 585 + j * 24, ln, INK, 16)
    # right: interactions
    s.box(520, 145, 1020, 570, "#FFFFFF", WIRE, rx=12)
    s.text(550, 188, "HOW TRAFFIC AND THE FIGHT MEET", INK, 21, weight="bold")
    rows = [("a shot or a blast nearby", "pedestrians panic and become HROT civilians for good — they flee and shelter"),
            ("a car or a person is hit", "it leaves SUMO and becomes our wounded civilian or damaged car, same id"),
            ("our vehicle on the road", "cars brake, queue and swerve round it; soldiers are obstacles too"),
            ("a roadblock, wreck or crater", "cars swerve round it or re-route — the same on every node"),
            ("our vehicle handed to traffic", "it drives in the flow and stops at red; taken back at any time"),
            ("an escort with beacon and siren", "the head of the column ignores red lights; a queue still holds"),
            ("the traffic node stops", "traffic stops — nothing else breaks; converted civilians stay")]
    for i, (k, v) in enumerate(rows):
        y = 238 + i * 66
        s.text(550, y, k, MUSCLE, 17, weight="bold")
        s.text(550, y + 27, v, INK, 16)
        if i < len(rows) - 1: s.raw(f"<line x1='550' y1='{y + 44}' x2='1510' y2='{y + 44}' stroke='{LINE}' stroke-width='1'/>")
    s.box(60, 740, 1480, 60, WIRE_BG, WIRE, shadow=False, rx=10)
    s.text(90, 778, "A terrain imported from OpenStreetMap brings its SUMO road network with it — traffic on day one, anywhere.", INK, 17, weight="bold")
    s.footer("✅ built and run live on a cluster · ▶ demo-city · cv-blocked-road · docs/blueprints/Architect_Question_93_Sumo_Traffic_Node.md")
    s.save("30-sumo-traffic.svg")


# ── 31. the component catalogue ───────────────────────────────────────────────────────────────────────
def component_catalogue():
    s = Svg("HROT — the entity components, by family")
    s.header("Hundreds of component types, in families — the data every system shares",
             "All declared in one id catalogue (FDP/Engine/Fdp.Core/GlobalComponentIds.cs) · bar length shows each family's relative size")
    fam = [("Movement & navigation", 61, "SimTransform · NavigationIntent / Status\nFormationFollower · FlightState\nPassengerBuffer · TrafficCar", BRAIN),
           ("Scenario, rules & missions", 57, "ScenarioClock · ObjectiveStatus\nRuleControl · MacroInstance\nInitialRouteIntent · ExerciseResult", GOOD),
           ("Training, devices & players", 48, "DeviceInput · LaserSpot · DroneLink\nCourseProgress · FigureScoring\nPossessedBy · TraineeOf", CUST),
           ("Terrain, world & weather", 45, "TerrainWorld · DoorState\nBuildingDamage · Minefield\nWeatherConditions · Wind", MUSCLE),
           ("Perception & knowledge", 37, "TargetMemory · SensorContactList\nUnderFire · HostileAct\nEqsResultPool · RadarSignature", BRAIN),
           ("Weapons, damage & air combat", 37, "WeaponTask / Status · AmmoLoadout\nPartDamage · MobilityKill\nGuidedRound · Countermeasure…", MUSCLE),
           ("AI: brains, squads, command", 35, "BehaviorState · SopState · Roe\nSquadLeadership · SubordinateOrders\nStress · BlueprintBlackboard…", BRAIN),
           ("Network & replication", 33, "NetworkIdentity · NetworkOwnership\nNetworkTransform · GhostStateTracker\nDescriptorOwnership · ReplicaOf", WIRE),
           ("Debug & traces", 24, "BrainJournal · UtilityDecisionLog\nBTreeTraceWorkingMemory\nShotTraces · PathTrace", CUST),
           ("Map & presentation", 24, "EntityAppearance · VehicleLights\nEffectState · HitMarks\nSelectionState · MapOverlayStyle", WIRE),
           ("Civilians, crowds & animals", 14, "CivilianState · Crowd · Demeanour\nFear · HerdState · FlockState", GOOD),
           ("Aggregate units", 13, "AggregateUnit · UnitSlotTable\nUnitHoldings · FireAllocation\nUnitDetections · AggregateChild", MUSCLE),
           ("Animation & posture", 13, "StanceIntent / Status\nLookAtChannel · AnimationChannel\nLean · TurretPose", GOOD)]
    W_, H_ = 355, 156
    for i, (t, n, ex, c) in enumerate(fam):
        col, row = i % 4, i // 4
        x = 60 + col * 375; y = 136 + row * 170
        s.box(x, y, W_, H_, "#FFFFFF", c, rx=12)
        s.text(x + 18, y + 34, t, c, 17, weight="bold")
        s.raw(f"<rect x='{x + 18}' y='{y + 48}' width='{n * 4.8:.0f}' height='7' rx='3' fill='{c}' opacity='0.55'/>")
        for j, ln in enumerate(ex.split("\n")): s.text(x + 18, y + 84 + j * 24, ln, INK, 13, mono=True)
    x, y = 60 + 375, 136 + 3 * 170
    s.box(x, y, 1105, H_, GOOD_BG, GOOD, rx=12, shadow=False)
    s.text(x + 25, y + 40, "WHAT A FAMILY BUYS YOU", GOOD, 18, weight="bold")
    bullets(s, x + 25, y + 78, ["every type is inspected, edited, recorded and breakpointed by the same generic tools — no per-type code",
                                "a new type is a struct, an id and one registration line — the editor, recorder and debug API pick it up",
                                "explicit ids, the same in every process, recording and save — no load-order surprises"], INK, 15, 30, GOOD)
    s.footer("names are the real type names · the full list: GET /components on any node (with field schemas)")
    s.save("31-component-catalogue.svg")


# ── 32. how a component lives ─────────────────────────────────────────────────────────────────────────
def component_model():
    s = Svg("HROT — how a component is stored and used")
    s.header("Our own ECS — built for simulation",
             "Each entity carries just what it needs; recording, replay, replication and inspection come with every type")
    # storage
    s.box(60, 140, 480, 650, "#FFFFFF", BRAIN, rx=12)
    s.text(85, 182, "STORAGE", BRAIN, 20, weight="bold")
    # little picture: entity rows x type columns
    for r in range(6):
        for c in range(7):
            on = (r * 3 + c * 5) % 4 != 0
            s.raw(f"<rect x='{90 + c * 40}' y='{205 + r * 26}' width='34' height='20' rx='3' fill='{BRAIN if on else '#EEF1F6'}' opacity='{0.75 if on else 1}'/>")
    s.text(385, 230, "← types", SUB, 14); s.text(385, 254, "↓ entities", SUB, 14)
    lines = [("a table per type, indexed by entity —", "O(1) read and write"),
             ("64 KB chunks of reserved virtual memory,", "committed only when touched"),
             ("each entity carries its own set: a soldier,", "a tank and a door simply differ"),
             ("an entity's set of types is one bit mask —", "checked in a single cache line"),
             ("ids fixed in ONE file — the same in", "every process, recording and save")]
    y = 395
    for a, b in lines:
        s.raw(f"<circle cx='90' cy='{y - 6}' r='4' fill='{BRAIN}'/>")
        s.text(105, y, a, INK, 16); s.text(105, y + 24, b, INK, 16); y += 74
    # two kinds + policies
    s.box(570, 140, 470, 310, "#FFFFFF", MUSCLE, rx=12)
    s.text(595, 182, "TWO KINDS, ONE RULE", MUSCLE, 20, weight="bold")
    s.text(595, 220, "unmanaged struct — the default", INK, 17, weight="bold")
    for j, ln in enumerate(["plain value fields (FixedString32, EntityRef);", "recorded as raw bytes, zero allocation"]): s.text(595, 246 + j * 24, ln, SUB, 15)
    s.text(595, 320, "managed record — the exception", INK, 17, weight="bold")
    for j, ln in enumerate(["only when a struct cannot hold it;", "immutable, replaced whole — never edited", "in place, so every change is recorded"]): s.text(595, 346 + j * 24, ln, SUB, 15)
    s.box(570, 470, 470, 320, "#FFFFFF", GOOD, rx=12)
    s.text(595, 512, "A DATA POLICY ON EVERY TYPE", GOOD, 20, weight="bold")
    pol = [("Default", "saved, recorded, snapshotted"), ("NoScenario", "live state — kept out of a save"), ("NoReplay", "derivable — rebuilt, not recorded"),
           ("Transient", "this frame only"), ("NodeLocal", "never leaves its node"), ("SnapshotViaClone", "deep-copied for background reads")]
    for i, (k, v) in enumerate(pol):
        yy = 552 + i * 38
        s.text(595, yy, k, GOOD, 15, mono=True, weight="bold"); s.text(775, yy, v, INK, 15)
    # patterns
    s.box(1070, 140, 470, 650, "#FFFFFF", CUST, rx=12)
    s.text(1095, 182, "PATTERNS YOU WILL SEE", CUST, 20, weight="bold")
    pats = [("Intent → Status pairs", "NavigationIntent / NavigationStatus,\nStanceIntent / StanceStatus — the brain\nasks, the muscle answers (slide 1)"),
            ("Initial…Intent", "what the author placed, resolved into\nlive components when the unit spawns"),
            ("Services as singletons", "INavmeshProvider, ICoverProvider,\nITkbDatabase — the seams, as data"),
            ("Blackboard tiers", "a behaviour's memory in blocks,\nsized per behaviour"),
            ("Tags", "IsEmbarkedTag, InFormationTag —\nno data, found by the type mask")]
    y = 225
    for t, d in pats:
        s.text(1095, y, t, INK, 17, weight="bold")
        for j, ln in enumerate(d.split("\n")): s.text(1095, y + 26 + j * 22, ln, SUB, 15)
        y += 32 + 22 * len(d.split("\n")) + 22
    s.footer("FDP/Engine/Fdp.Core: FdpConfig.cs · NativeChunkTable.cs · BitMask512.cs · GlobalComponentIds.cs · DataPolicyAttribute.cs")
    s.save("32-component-model.svg")


# ── embedding a panel of a design mockup (vector, cropped — never a raster) ──────────────────────────
def embed_mockup(s, path, crop, x, y, w, tag):
    """Draws the region crop = (cx, cy, cw, ch) of the mockup SVG at `path` into the slide at (x, y), w wide; ids get `tag`."""
    import re
    src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", path), encoding="utf-8").read()
    body = src[src.index(">", src.index("<svg")) + 1: src.rindex("</svg>")]
    # the mockup's own design annotations are not part of the screen: drop the "unchanged — …" context labels, their grey
    # dashed context frames and the in-picture design notes, so the panel reads as the real overlay
    body = re.sub(r"<text[^>]*>[^<]*(unchanged|world effect|SD-S\d|RMB hold|cursor is captured|hudIndicators|as the marksmanship)[^<]*</text>", "", body)
    body = re.sub(r"<rect[^>]*fill='none'[^>]*stroke='#8A8A96'[^>]*stroke-dasharray[^>]*/>", "", body)
    body = re.sub(r"id='([^']+)'", lambda m: f"id='{tag}{m.group(1)}'", body)
    body = re.sub(r"url\(#([^)]+)\)", lambda m: f"url(#{tag}{m.group(1)})", body)
    cx, cy, cw, ch = crop
    h = w * ch / cw
    s.raw(f"<!--RAW--><svg x='{x}' y='{y}' width='{w}' height='{h:.1f}' viewBox='{cx} {cy} {cw} {ch}' overflow='hidden'>{body}</svg><!--/RAW-->")
    s.raw(f"<rect x='{x}' y='{y}' width='{w}' height='{h:.1f}' fill='none' stroke='{LINE}' stroke-width='1.5' rx='4'/>")
    return h


# ── 33. simulated devices and their overlays ──────────────────────────────────────────────────────────
def devices():
    s = Svg("HROT — simulated devices and their overlays")
    s.header("Simulated devices — the trainee's own equipment, with its own screen",
             "Each device is an entity with its own logic, display and controls — the overlays as designed")
    m = "docs/designs/devices/mockups/"
    panels = [(m + "devices-hud.svg", (30, 182, 460, 259), "Binoculars — reticle and zoom steps", "a"),
              (m + "devices-hud.svg", (1010, 182, 460, 259), "Laser rangefinder — a target ranged", "b"),
              (m + "devices-hud-designator.svg", (750, 150, 640, 360), "Laser target designator — lasing, with its timer", "c"),
              (m + "devices-hud-drone.svg", (30, 150, 640, 360), "Drone ground station — flying by hand", "d"),
              (m + "devices-hud-drone.svg", (30, 706, 640, 360), "Link jammed — the failsafe takes over", "e"),
              (m + "devices-hud-control.svg", (30, 218, 640, 360), "Remote weapon station — the console", "f")]
    for i, (pth, crop, cap, tag) in enumerate(panels):
        x, y = 60 + (i % 3) * 505, 140 + (i // 3) * 308
        h = embed_mockup(s, pth, crop, x, y, 470, tag)
        s.text(x, y + h + 24, cap, INK, 16, weight="bold")
    s.box(60, 760, 1480, 52, CUST_BG, CUST, rx=10, shadow=False)
    s.text(80, 793, "own logic · worked like the real one — HUD, keys, gamepad or a replica panel · works while paused · linked and stacked"
                    " · breakable by the instructor · replayed in the debrief", INK, 15.5, weight="bold")
    s.footer("Overlays from the design mockups (docs/designs/devices/mockups) — the built HUD is checked against them frame by frame · DESIGN_Simulated_Devices.md")
    s.save("33-simulated-devices.svg")


# ── 34. the debriefs ──────────────────────────────────────────────────────────────────────────────────
def debriefs():
    s = Svg("HROT — debriefs for every kind of training")
    s.header("Every run ends in a debrief — a verdict, the evidence, what to train next",
             "The trainee station's debrief pages for different kinds of training, as designed (✅ built · 🚧 being built)")
    t = "docs/designs/training/mockups/"
    cells = [(t + "training-self-training.svg", (750, 1265.5, 680, 400), 60, 140, 490, "✅ Marksmanship — result, indicators, the hits", "a"),
             (t + "marksmanship-debrief.svg", (30, 105.5, 680, 400), 60, 497, 490, "✅ Marksmanship — every shot's aim trace", "b"),
             (t + "drone-training.svg", (30, 784, 680, 590), 570, 140, 450, "✅ Drone operator — the flight, each fault handled", "c"),
             (t + "fire-control-debrief.svg", (30, 129, 960, 940), 1040, 140, 500, "🚧 Remote weapon station — targets, bursts, timeline", "d")]
    for pth, crop, x, y, w, cap, tag in cells:
        h = embed_mockup(s, pth, crop, x, y, w, tag)
        s.text(x, y + h + 24, cap, INK, 16, weight="bold")
    s.box(570, 600, 450, 210, GOOD_BG, GOOD, rx=12, shadow=False)
    s.text(595, 638, "EVERY DEBRIEF HAS", GOOD, 18, weight="bold")
    bullets(s, 595, 674, ["GO / NO-GO, with the reason", "indicators against their pass marks", "where each shot or fault happened",
                          "a replay from that moment", "repeat, or the next step of the plan"], INK, 15.5, 27, GOOD)
    s.box(1040, 680, 500, 130, "#FFFFFF", LINE, rx=12, shadow=False)
    bullets(s, 1065, 718, ["one debrief frame, a body per kind of training", "every attempt a recorded run to watch again",
                           "each attempt kept in the trainee's progress"], INK, 15.5, 30, CUST)
    s.footer("Debrief pages from the design mockups (docs/designs/training/mockups) · names and numbers in them are invented examples")
    s.save("34-debriefs.svg")


# ── 35. sea and rivers ────────────────────────────────────────────────────────────────────────────────
def card_list(s, x, y, w, h, title, c, bg, items, sz=16.5, lead=31):
    s.box(x, y, w, h, bg, c)
    s.text(x + 24, y + 40, title, c, 21, weight="bold")
    for i, it in enumerate(items):
        s.text(x + 24, y + 80 + i * lead, it, INK, sz)


def sea_and_rivers():
    s = Svg("HROT — sea, rivers and the shore")
    s.header("Sea, rivers and the shore — boats that fight, land troops and find their way",
             "The water is part of the same world: one sea, river and lake network, the same damage, the same soldiers in and out of it")
    card_list(s, 60, 140, 470, 330, "BOATS", MUSCLE, MUSCLE_BG,
              ["✅ patrol boat — two .50 machine guns", "✅ combat boat — 120 mm mortar turret", "✅ landing craft — a bow ramp, 11 troops",
               "✅ speedboat · assault RHIB · small ship", "✅ float and ride the waves", "✅ hull hits, engine kills, sinking to the bed"])
    card_list(s, 565, 140, 470, 330, "FINDING THE WAY", BRAIN, BRAIN_BG,
              ["✅ routes over sea, river and lake as one", "✅ only where deep enough for the hull", "✅ a ship refused a shallow river",
               "✅ round islands, along winding rivers", "✅ beaching on a sandy shore", "✅ under bridges, between the piers"])
    card_list(s, 1070, 140, 470, 330, "PEOPLE AND WATER", GOOD, GOOD_BG,
              ["✅ swim out of their depth, wade in it", "✅ over the side and ashore", "✅ standing in a moving landing craft",
               "✅ fighting from its well", "✅ a sinking boat's men swim off", "✅ aboard again from the water"])
    s.box(60, 500, 1480, 200, "#FFFFFF", CUST)
    s.text(90, 545, "🚧 SHIP TO SHORE — a small ship, boats with one squad each, a gunboat covering them", CUST, 21, weight="bold")
    bullets(s, 90, 590, ["the HQ's plan: waves by time or on call, beach lanes, an exit line; the ship answers as a support asset",
                         "boats and their squads created beside the ship — no soldiers stored on board; the boats go back to the stock",
                         "the gunboat: overwatch from the water, fire that shifts as the boats close, a firing pass, drive through an ambush",
                         "the same plan scales to a large landing"], INK, 17.5, 30, CUST)
    s.box(60, 725, 1480, 75, GOOD_BG, GOOD, shadow=False)
    s.text(90, 770, "Proven by scenarios the machine judges: nav-sea-to-lake (also on a cluster) · nav-ship-too-deep · nav-beach · nv-deck-ride · nv-well-firefight · nv-boat-sinks · br-boat-under-bridge",
           INK, 15.5, weight="bold")
    s.footer("DESIGN_Water_And_Boats · DESIGN_Small_Boat_Raids · docs/CAPABILITIES.md §2e · ✅ built (scenario or rails) · 🚧 in development · 📋 designed")
    s.save("35-sea-and-rivers.svg")


# ── 36. riding and fighting aboard ────────────────────────────────────────────────────────────────────
def fighting_aboard():
    s = Svg("HROT — riding and fighting aboard")
    s.header("Aboard a moving vehicle — a building that moves",
             "A bus, a boat's deck, a landing craft, a transport aircraft: one concept — a building attached to a vehicle, carried with it")
    s.box(60, 140, 700, 400, WIRE_BG, WIRE)
    s.text(90, 185, "ONE CONCEPT", WIRE, 22, weight="bold")
    s.box(110, 240, 600, 170, "#FFFFFF", MUSCLE, rx=40)
    s.text(410, 228, "the vehicle moves it", MUSCLE, 16, anchor="middle", weight="bold")
    for x in (200, 330, 460, 590):
        s.box(x, 270, 70, 50, BRAIN_BG, BRAIN, rx=6, shadow=False)
    s.text(410, 350, "floors · walls · windows · doors — the building inside", INK, 16, anchor="middle")
    s.text(410, 380, "its outside drawn by the vehicle's own model", SUB, 15, anchor="middle")
    for i, (x, y) in enumerate(((240, 302), (360, 300), (500, 304))):
        s.raw(f"<circle cx='{x}' cy='{y}' r='9' fill='{GOOD}'/>")
    bullets(s, 90, 450, ["people walk on it on its own navmesh, and are carried", "sight and fire pass its windows and doors, stop at its walls",
                         "a hit through the hull is a hit on the vehicle"], INK, 16.5, 28, WIRE)
    card_list(s, 800, 140, 740, 400, "WHAT IT GIVES", GOOD, GOOD_BG,
              ["✅ a landing craft: troops stand in the well, ride, fight", "✅ a patrol boat's deck: men walk it while it turns",
               "✅ a transport aircraft's hold and upper deck", "✅ a vehicle's doors, breaches and inner walls hit-tested",
               "✅ a bus carries its saloon — 12 seats, the rest stand", "🚧 a bus firefight on the move: in, ride, fire out, hit",
               "🚧 a boat duel — two gunboats, two guns each", "📋 lifts and a tunnel train — the same concept"], 17, 40)
    s.box(60, 565, 1480, 120, BRAIN_BG, BRAIN, shadow=False)
    bullets(s, 90, 610, ["one implementation for every moving building — no bus class, ship class or aircraft class: a template and a vehicle",
                         "frames nest: a jeep in an aircraft, a man in the jeep — carried in order, deterministic at any thread count"], INK, 18, 38, BRAIN)
    s.box(60, 710, 1480, 75, GOOD_BG, GOOD, shadow=False)
    s.text(90, 755, "Proven by: nv-deck-ride · nv-well-firefight · gb-deck-walk · the frame rails (sight, fire, doors, breaches, the carry)", INK, 16, weight="bold")
    s.footer("DESIGN_Buried_Buildings_And_Moving_Rooms §7 · DESIGN_Vehicles_With_Decks · DESIGN_Fighting_Aboard · ✅ built (scenario or rails) · 🚧 in development · 📋 designed")
    s.save("36-riding-and-fighting-aboard.svg")


# ── 37. airfields and runways ─────────────────────────────────────────────────────────────────────────
def airfields():
    s = Svg("HROT — airfields and runways")
    s.header("Airfields — planes that taxi, take off, land and park on their own",
             "Draw a runway; the aircraft use it — no tower, no parking spots and no scripts to author")
    s.box(60, 140, 900, 330, "#FFFFFF", LINE)
    s.raw(f"<rect x='140' y='300' width='700' height='46' rx='4' fill='#5B6370'/>")
    for x in range(170, 820, 60):
        s.raw(f"<rect x='{x}' y='320' width='30' height='5' fill='#FFFFFF'/>")
    for x in (95, 860):
        s.raw(f"<rect x='{x}' y='360' width='60' height='40' rx='4' fill='{GOOD_BG}' stroke='{GOOD}'/>")
    s.text(125, 420, "pad", GOOD, 14, anchor="middle"); s.text(890, 420, "pad", GOOD, 14, anchor="middle")
    s.raw(f"<path d='M 840 320 Q 900 250 940 170' stroke='{BRAIN}' stroke-width='3' fill='none' stroke-dasharray='8 6'/>")
    s.text(905, 160, "climb-out", BRAIN, 15, anchor="middle")
    s.raw(f"<path d='M 90 200 L 140 300' stroke='{MUSCLE}' stroke-width='3' fill='none' stroke-dasharray='8 6'/>")
    s.text(80, 188, "3° approach", MUSCLE, 15)
    s.text(490, 290, "the runway — a drawn line and a width; graded and paved", INK, 16, anchor="middle", weight="bold")
    s.text(490, 245, "take-off and landing into the wind — the end picked by the aircraft", SUB, 15, anchor="middle")
    card_list(s, 990, 140, 550, 330, "WHAT THE AIRCRAFT DO", GOOD, GOOD_BG,
              ["✅ taxi to the runway, take off into the wind", "✅ fly the task, return on a 3° approach", "✅ go round if the strip is blocked",
               "✅ land, brake, taxi to a free spot, park", "✅ one runway, many aircraft — no tower", "🚧 go home by themselves; the HQ's sorties",
               "🚧 helicopters at the field; runways from maps"], 16.5, 31)
    s.box(60, 500, 1480, 170, BRAIN_BG, BRAIN, shadow=False)
    s.text(90, 545, "THE SPLIT", BRAIN, 21, weight="bold")
    bullets(s, 90, 585, ["the motion model flies every manoeuvre — taxi, roll, rotate, approach, flare, touchdown, go-around",
                         "the aircraft's brain only decides: which end, which spot, whose turn — first claim wins, landing before take-off",
                         "the HQ only tasks: \"strike X\" launches a parked plane, and it comes back by itself"], INK, 17.5, 30, BRAIN)
    s.box(60, 695, 1480, 75, GOOD_BG, GOOD, shadow=False)
    s.text(90, 740, "Proven by: af-takeoff · af-landing (both also on a cluster) · af-go-around · af-wind-east · af-wind-west · af-ground", INK, 16, weight="bold")
    s.footer("DESIGN_Airfields_And_Runways · docs/CAPABILITIES.md §10 · ✅ built (scenario or rails) · 🚧 in development · 📋 designed")
    s.save("37-airfields-and-runways.svg")


# ── 38. the drone war ─────────────────────────────────────────────────────────────────────────────────
def drone_war():
    s = Svg("HROT — the drone war")
    s.header("The drone war — the sky over today's front",
             "Recon, FPV and bomber drones; soldiers who hide, watch the sky and only fire when it pays; drones as a stock")
    card_list(s, 60, 140, 470, 400, "THE SOLDIER", GOOD, GOOD_BG,
              ["✅ hides, freezes, reports a drone", "✅ only the drone gunner fires — inside 100 m",
               "✅ a sky watcher in each fireteam", "✅ a hand jammer for a closing FPV", "✅ dugouts, roofs, nets over roads",
               "✅ a still, hidden man is found later", "✅ fires at a drone only when it attacks"], 16.5, 40)
    card_list(s, 565, 140, 470, 400, "THE DRONES", MUSCLE, MUSCLE_BG,
              ["✅ FPV with the operator's delay", "🚧 recon: follow, linger, report", "✅ bomber: drops into an open hole",
               "✅ fibre or radio — jammers matter", "✅ into a house, room by room", "✅ the HQ's strike after a sighting",
               "✅ a drone team's hidden post"], 16.5, 40)
    card_list(s, 1070, 140, 470, 400, "COMING", CUST, CUST_BG,
              ["🚧 strikes: stop by the tracks, then finish", "🚧 several drones converging at once", "🚧 drones as a stock at a post",
               "🚧 launched from a truck or a helicopter", "🚧 autonomous swarms defending an area", "🚧 the same code, other data"], 16.5, 40)
    s.box(60, 565, 1480, 110, BRAIN_BG, BRAIN, shadow=False)
    bullets(s, 90, 610, ["piloted today, autonomous tomorrow: the mode is data — the same strike, the same drones, another control model",
                         "every drone is a real entity: perceived, heard, shot at, jammed, recorded and replayed"], INK, 18, 38, BRAIN)
    s.box(60, 700, 1480, 75, GOOD_BG, GOOD, shadow=False)
    s.text(90, 745, "Proven by: front-dugout-vs-bomber · front-still-vs-recon · front-fibre-vs-jammer · front-jammer-burst · front-drone-house-strike · ua-drone-shelter",
           INK, 15.5, weight="bold")
    s.footer("DESIGN_Drone_War_Behaviours · docs/CAPABILITIES.md §2c, §10 · ✅ built (scenario or rails) · 🚧 in development · 📋 designed")
    s.save("38-the-drone-war.svg")


# ── 39. the Living City — the emergency services at an incident ───────────────────────────────────────
def living_city():
    s = Svg("HROT — the Living City")
    s.header("The Living City — a town and its emergency services at an incident",
             "One call, one HQ: police, medics, firefighters and helicopters arrive through live traffic and do their jobs")
    card_list(s, 60, 140, 360, 400, "THE INCIDENT", MUSCLE, MUSCLE_BG,
              ["✅ car ram · bomb · car bomb", "✅ people drop, freeze, run", "✅ shelter away from the fire",
               "✅ the wounded walk to the CCS", "✅ a witness phones it in", "✅ one HQ, one incident picture",
               "✅ beacon, siren, traffic yields"], 16.5, 40)
    card_list(s, 440, 140, 340, 400, "POLICE", BRAIN, BRAIN_BG,
              ["✅ a post on every road in", "✅ the inside warned, cleared", "✅ no traffic through it",
               "✅ patrols in their district", "✅ the nearest car answers", "✅ the police take the lead", "✅ helicopters circle the scene"], 16.5, 40)
    card_list(s, 800, 140, 360, 400, "MEDICS", GOOD, GOOD_BG,
              ["✅ triage: most urgent first", "✅ treated where he lies", "✅ stretcher to the ambulance",
               "✅ it waits until he is aboard", "✅ the air ambulance — roof pad", "🚧 the hospital admits him"], 16.5, 40)
    card_list(s, 1180, 140, 360, 400, "FIREFIGHTERS", CUST, CUST_BG,
              ["✅ the engine to its stand", "✅ crews room by room", "✅ no water while a man is inside",
               "🚧 a firefighter carries him out", "🚧 water anywhere knocks it down"], 16.5, 40)
    s.box(60, 565, 1480, 110, BRAIN_BG, BRAIN, shadow=False)
    bullets(s, 90, 610, ["nothing scripted: the HQ, the cordon, triage and the fire play are behaviours — place a bomb anywhere in town and they respond",
                         "every vehicle and person is a real entity — seen, recorded, replayed, and drawn by your image generator"], INK, 18, 38, BRAIN)
    s.box(60, 700, 1480, 75, GOOD_BG, GOOD, shadow=False)
    s.text(90, 745, "Proven by: ir-dispatch · ir-blast-civilians · ir-police-cordon · ir-patrol · ir-medics-treat · ir-triage-transport · ir-blast-fire · ir-air-ambulance · pl-witness",
           INK, 15, weight="bold")
    s.footer("PLAN_Living_City · DESIGN_Urban_Incident_Response · docs/CAPABILITIES.md §12e · ✅ built (scenario) · 🚧 in development")
    s.save("39-the-living-city.svg")

if __name__ == "__main__":
    brain_muscle(); deployment(); apis(); replaceable(); middleware(); animated_loop()
    capabilities(); command_chain(); review(); authoring(); editor_modes(); numbers(); centralized(); flexible(); network_plugin()
    library_overview(); library_catalogue(); dynamic_terrain()
    sliders(); sop(); utility(); combinations(); aggregated()
    agent_loop(); objectives(); self_training(); llm_commander()
    observability(); terrain_osm(); sumo_traffic()
    component_catalogue(); component_model()
    devices(); debriefs()
    sea_and_rivers(); fighting_aboard(); airfields(); drone_war(); living_city()
