#!/usr/bin/env python3
"""Write docs/presentation/PRESENTATION.md: the slides as one GitHub-viewable page (SVGs embedded, in show order).

    python3 scripts/gen-presentation-md.py

Part 1 is the management deck (docs/presentation/mgmt/), Part 2 the detailed deck (docs/presentation/diagrams/) in the
screenplay's order. Edit the captions here; edit a slide in its generator (gen-mgmt-slides.py / gen-pitch-diagrams.py).
"""
import os

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
OUT = os.path.join(ROOT, "docs", "presentation", "PRESENTATION.md")

OVERVIEW = [
    ("01-hrot-in-one-line", "HROT in one line", "Forces that think, a world that breaks, every run on the record."),
    ("02-what-it-is", "What it is", "One simulation at the centre — the AI forces, the world, trainees, the instructor, your image generator and the record share it."),
    ("03-why-it-stands-out", "Why it stands out", "Ten reasons, each a capability that can be demonstrated — first, about 190 ready-made behaviours for the battlefield and the city, and groups that act together."),
    ("04-what-it-covers", "What it covers", "Most of it built and proven by scenarios the machine judges — and every line says whether it is built, in development or experimental."),
    ("04b-land-sea-and-air", "Land, sea and air — in one world", "Boats, airfields, soldiers aboard moving vehicles and the drone war — the same world, the same damage."),
    ("05-an-exercise-end-to-end", "An exercise, end to end", "From the plan to the debrief on one continuous record — and any moment can become a new start."),
    ("06-people-in-the-loop", "People in the loop", "Trainees fight beside the AI, or train alone at a managed station."),
    ("07-your-world-your-systems", "Your world, your systems", "It fits what you already run: terrain, image generator, DIS / HLA, your own models."),
    ("08-scale-and-a-thinking-enemy", "From squad to battalion — and an enemy that thinks", "Two experimental capabilities that change what a small team can run."),
    ("09-proven-not-promised", "Proven, not promised", "What stays true as the code grows — every claim has a scenario the machine judges."),
    ("10-built-for-ai-agents", "Built for development with AI agents", "Every new feature is checked against everything that already works — easy and safe to extend, cheap to maintain, fast to integrate."),
    ("10b-live-look-to-a-fix", "Features and fixes — almost autonomously", "A team of AI agents builds HROT: a person says what they want or what looks wrong, the coordinating agent turns it into tasks for free lanes, each lane designs, builds and proves it with scenarios — and a recording explains anything that goes wrong."),
]

DEEP = [
    ("Architecture — the brain and the muscle", [
        ("07-capabilities-at-a-glance", "Capabilities at a glance", "What the engine does, by domain."),
        ("01-brain-muscle-contract", "The contract", "The brain decides and sends intents; the muscle executes and reports status — through replicated components."),
        ("06-intent-status-animated", "An intent goes out, a status comes back", "The same contract, animated."),
        ("03-four-seams", "The brain's four seams", "World queries, raycasts, the navmesh and motion are interfaces — each with a reference implementation."),
        ("04-bring-your-own-muscle", "Bring your own muscle", "Keep your environment's sensors, physics and pathfinding; run HROT's tactics on top."),
        ("02-one-process-or-cluster", "One process or a cluster", "The same software all in one process, or spread over machines."),
        ("13-centralized-player-stations", "Centralized mode", "One server — the editor — and player stations that join over DPS, a seat each."),
        ("14-flexible-deployment", "Flexible deployment", "Thin seats, full nodes, or both in one exercise."),
        ("15-network-is-a-plugin", "The network is a plug-in", "Translators between the wire and the ECS; in one process the network is not used at all."),
    ]),
    ("The data model", [
        ("31-component-catalogue", "Hundreds of component types, in families", "The data every system shares — inspected, edited, recorded and breakpointed by the same tools."),
        ("32-component-model", "Our own ECS — built for simulation", "Each entity carries just what it needs; recording, replay, replication and inspection come with every type."),
    ]),
    ("Middleware — your image generator", [
        ("05-middleware-any-ig", "Middleware for any image generator", "The SimNetGateway publishes the world to Unreal or any DDS client — and speaks DIS and HLA."),
    ]),
    ("The editor — monitor, edit, author", [
        ("11-editor-three-modes", "One editor, three modes", "Edit, run live, review — in one tool."),
        ("10-three-ways-to-author", "Three ways to write behaviour", "Behaviour trees, state machines and visual blueprints — changed in a running exercise."),
        ("09-record-review-branch", "Record, review, branch", "Every run recorded; rewind during the action; branch a what-if from any moment."),
    ]),
    ("The behaviour library", [
        ("16-behaviour-library", "The behaviour library", "About 190 ready-to-use behaviours, plays and standing orders — the battlefield and the city, from the rifleman to the firefighter."),
        ("17-behaviour-catalogue", "The catalogue", "From a single soldier to aircraft and crowds; ✓ = proven by a passing scenario."),
        ("19-tune-with-sliders", "Tune a unit without programming", "Temperament and proficiency sliders change how the same order is carried out."),
        ("20-standing-orders", "Standing operating procedures", "What a unit does on its own when nobody orders it — a ladder of reactions."),
        ("21-utility-decisions", "Utility decisions", "Options scored by curves over what the unit knows, with hysteresis — and the scores shown."),
        ("22-composed-behaviours", "Behaviours composed down the chain", "Company → platoon → squad → soldier, each level its own behaviour."),
        ("23-aggregated-units", "Aggregated units 🧪", "Whole units fought as numbers; split into soldiers on contact; merged back."),
        ("27-llm-commander", "An LLM in the commander's seat 🧪", "The model commands; HROT's game AI fights. What it reads, and the decision it returns."),
    ]),
    ("Training and evaluation", [
        ("25-objectives-and-evaluation", "Objectives, measures, evaluation", "The exercise judged by measurable conditions, each traced to its moment."),
        ("33-simulated-devices", "Simulated devices and their overlays", "Binoculars, laser rangefinder, laser target designator, drone ground station, remote weapon station — each with its own logic, screen and controls; shown as designed."),
        ("34-debriefs", "Debriefs for every kind of training", "A verdict with its reason, indicators against pass marks, where each shot or fault happened, a replay from that moment — shown as designed."),
        ("26-self-training", "Self-training and training management", "Plans, briefing, the run, the judgement, the debrief — and the next step."),
        ("08-command-chain", "The command chain", "Orders go down, reports come up — for AI and trainees alike."),
    ]),
    ("A world that changes, on real ground", [
        ("18-dynamic-terrain", "The world changes while the simulation runs", "Breaches, craters, bridges laid and blown — at runtime, the same on every node."),
        ("29-terrain-from-osm", "A terrain from OpenStreetMap", "Search, draw, preview, import — every house enterable."),
        ("30-sumo-traffic", "Living roads", "SUMO traffic that reacts to the fight."),
    ]),
    ("Land, sea and air", [
        ("35-sea-and-rivers", "Sea, rivers and the shore", "Boats that fight, find their way over connected water and land troops."),
        ("36-riding-and-fighting-aboard", "Aboard a moving vehicle", "A bus, a boat's deck, a landing craft, a transport aircraft — one concept."),
        ("37-airfields-and-runways", "Airfields", "Draw a runway; aircraft taxi, take off, land and park on their own."),
        ("38-the-drone-war", "The drone war", "Soldiers under drones, the drones themselves, and the strikes and swarms coming next."),
        ("39-the-living-city", "The Living City", "A town and its emergency services: one call, and police, medics, firefighters and helicopters respond — nothing scripted."),
    ]),
    ("Trust — proven, watched, automated", [
        ("12-numbers", "Trust, in numbers", "The same result at 1, 4 or 8 threads; tests and machine-judged scenarios."),
        ("24-ai-agent-loop", "An AI agent can run the whole loop", "Design, build, author a scenario, judge it, keep it as a regression test — over HTTP."),
        ("28-observability", "Built to be watched", "Every value visible and editable — for the developer and for an AI agent alike."),
    ]),
]


def pic(folder, f, t):
    """The slide in the dark theme (the default look, user 2026-12-11); the light twin stays in <folder>/."""
    return f'<img alt="{t}" src="{folder}-dark/{f}.svg" width="100%">\n'


def anchor(s):
    return "".join(c for c in s.lower().replace(" ", "-") if c.isalnum() or c == "-")


def main():
    o = []
    o.append("<!--STATUS\nstate: LIVE\nupdated: 2026-12-11\ncurrent-answer: the whole file — GENERATED by scripts/gen-presentation-md.py; edit there\n"
             "stale-below: none\nrelated-designs:\n  - README.md — the index of the materials (screenplay, sources, rendering)\n"
             "  - SCREENPLAY_HROT.md — the video, take by take\n-->\n")
    o.append("# HROT — the presentation\n")
    o.append("**HROT (High-Realism Operations Technology)** is a simulation engine for military training and analysis: forces that think, "
             "a world that breaks, and every run on the record. This page is the presentation, viewable right here — "
             "**Part 1** is a short overview, **Part 2** the deep dive for engineers.\n")
    o.append("> Status marks: ✅ built and proven by its scenarios · 🚧 in development · 🧪 experimental. "
             "Every capability with its proving scenario: [CAPABILITIES.md](../CAPABILITIES.md). "
             "Slides are shown in the dark theme; a light version of every slide is in [`mgmt/`](mgmt/) and [`diagrams/`](diagrams/). The video screenplay: [SCREENPLAY_HROT.md](SCREENPLAY_HROT.md). All materials: [README.md](README.md).\n")
    o.append("## Contents\n")
    o.append(f"- [Part 1 — Overview](#part-1--overview) ({len(OVERVIEW)} slides)")
    n_deep = sum(len(s) for _, s in DEEP)
    o.append(f"- [Part 2 — The deep dive](#part-2--the-deep-dive) ({n_deep} slides)")
    for title, _ in DEEP:
        o.append(f"  - [{title}](#{anchor(title)})")
    o.append("\n---\n")
    o.append("## Part 1 — Overview\n")
    for i, (f, t, c) in enumerate(OVERVIEW, 1):
        o.append(f"### {i}. {t}\n")
        o.append(pic("mgmt", f, t))
        o.append(f"*{c}*\n")
    o.append("[↑ contents](#contents)\n\n---\n")
    o.append("## Part 2 — The deep dive\n")
    k = 0
    for title, slides in DEEP:
        o.append(f"## {title}\n")
        for f, t, c in slides:
            k += 1
            o.append(f"### {k}. {t}\n")
            o.append(pic("diagrams", f, t))
            o.append(f"*{c}*\n")
        o.append("[↑ contents](#contents)\n")
    o.append("\n---\n\n*Generated by [`scripts/gen-presentation-md.py`](../../scripts/gen-presentation-md.py) from the slide sources in "
             "[`mgmt/`](mgmt/) and [`diagrams/`](diagrams/).*\n")
    with open(OUT, "w", encoding="utf-8") as fh:
        fh.write("\n".join(o))
    used = {f for f, _, _ in OVERVIEW} | {f for _, s in DEEP for f, _, _ in s}
    missing = [x[:-4] for d in ("mgmt", "diagrams") for x in os.listdir(os.path.join(ROOT, "docs", "presentation", d))
               if x.endswith(".svg") and x[:-4] not in used]
    print(os.path.abspath(OUT), "| slides:", len(used), "| not placed:", missing or "none")


if __name__ == "__main__":
    main()
