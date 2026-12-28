#!/usr/bin/env python3
"""Move a scenario's timed ORDERS out of checks.json `do` rows into scenario Trigger entities (CE-2618).

Why: a `do` row is a VERIFIER input — only `--verify` plays it. A demo whose every move, embark or duel lives in `do` rows does
nothing when it is simply loaded and played (editor, cluster, Unreal): the boats stand idle, the landing craft shut their ramps.
A Trigger entity (TKB 8861, behaviour `Trigger`, when = ScenarioTime >= t, do = [Order]) is PART OF THE SCENARIO, so every run
plays it — the verifier included, so the scenario's checks still judge the same orders.

Usage:  python3 scripts/do-orders-to-triggers.py <scenario-name> [...]   (names as `find scenarios -name <name>` finds them)

What it converts: `do` rows of the form {"name"?, "at": t, "order": {"who": <unit name>, "kind": "behavior", "behavior", "params"}}
and the operator's {"order": {"who", "kind": "move", "x", "y", "speed"?, "arrivalRadius"?, "roadUse"?}} (-> Order.Move).
`"unit:<name>"` inside params becomes that entity's scenario GUID (resolved at load, like any authored link). Every other `do` row
(set / report / possess / ui / an `after` anchor …) is left in checks.json untouched — it is a test input, not the scenario's story.
"""
import json, os, re, sys, uuid, subprocess

TRIGGER_TKB = 8861
OPT_OUT = "$doOrdersAreOperatorInputs"   # checks.json: "<why>" — the timed orders ARE the test (an operator's order), not the story
NS = uuid.UUID("c2618000-0000-4000-8000-000000000000")


def scenario_dir(name):
    out = subprocess.run(["find", "scenarios", "-type", "d", "-name", name], capture_output=True, text=True, check=True).stdout.split()
    if len(out) != 1:
        sys.exit(f"{name}: expected one folder, found {out}")
    return out[0]


def write_like(path, data):
    """Rewrite a JSON file in ITS OWN style — indent, escaping, final newline — so the diff is the change, not a reformat."""
    old = open(path, encoding="utf-8").read()
    indent = 2
    for line in old.splitlines()[1:]:
        stripped = line.lstrip(" \t")
        if stripped and len(stripped) < len(line):
            ws = line[: len(line) - len(stripped)]
            indent = ws if "\t" in ws else len(ws)
            break
    ascii_only = "\\u" in old or all(ord(c) < 128 for c in old)
    text = json.dumps(data, indent=indent, ensure_ascii=ascii_only)
    if old.endswith("\n"):
        text += "\n"
    open(path, "w", encoding="utf-8").write(text)


NAME_ONLY = ("since", "if")   # keys that must NAME an anchor / action / expectation — a number is refused there


def anchor_for(name):
    """⭐ The moment a moved row's Trigger fired — its own name, its ObjectiveStatus.FireCount above 0."""
    return {"on": "field", "who": "*" + name, "path": "ObjectiveStatus.FireCount", "op": ">", "value": 0}


def retime(node, times, need=None, key=None):
    """A moved row's NAME may be a time elsewhere in checks.json ("before": "emerges", "after": "emerges+5"). The row is gone, so the
    name becomes the row's own second (plus the offset) — except under a NAME-ONLY key (`since`, `if`), where the name stays and an
    anchor of that name (the trigger firing) is added to `need`."""
    if isinstance(node, dict):
        return {k: retime(v, times, need, k) for k, v in node.items()}
    if isinstance(node, list):
        return [retime(v, times, need, key) for v in node]
    if isinstance(node, str) and times:
        if key in NAME_ONLY:
            if node in times and need is not None:
                need.add(node)
            return node
        m = re.fullmatch(r"(.+?)([+-]\d+(?:\.\d+)?)?", node)
        if m and m.group(1) in times:
            t = times[m.group(1)] + (float(m.group(2)) if m.group(2) else 0)
            return int(t) if float(t).is_integer() else t
    return node


def star_patterns(node, out=None):
    """Every `who: "*X"` in checks.json — a CONTAINS match over entity names."""
    out = set() if out is None else out
    if isinstance(node, dict):
        for k, v in node.items():
            if k == "who" and isinstance(v, str) and v.startswith("*"):
                out.add(v[1:])
            star_patterns(v, out)
    elif isinstance(node, list):
        for v in node:
            star_patterns(v, out)
    return out


def rule_name(n, at, stars):
    """⭐ A converted trigger's ENTITY name holds no unit name: a check's `*Magura` (contains) must not reach the rule that orders the Magura
    (📌 usv-boats-sail F4, quantifier all). The story stays readable in the rule's common.title."""
    name = f"Rule {n} (t = {at:g} s)"
    if any(x and x in name for x in stars):
        name = f"#{n}"
    return name


def add_anchors(checks, need):
    if need:
        anchors = checks.setdefault("anchors", {})
        for n in sorted(need):
            anchors.setdefault(n, anchor_for(n))
    return checks


def is_story_order(r):
    """A timed order to a unit: {"at": <seconds>, "order": {"kind": "behavior"|"move"}} with no `after` anchor. ⭐ The same test as
    ScenarioDoOrdersTests (CE-2618) — the rail that keeps a scenario's story out of `do` rows."""
    o = r.get("order")
    return bool(o) and o.get("kind") in ("behavior", "move") and isinstance(r.get("at"), (int, float)) and "after" not in r


def convert(name):
    d = scenario_dir(name)
    sp, cp = os.path.join(d, "scenario.json"), os.path.join(d, "checks.json")
    scn, checks = json.load(open(sp)), json.load(open(cp))
    if OPT_OUT in checks:
        print(f"{name}: opted out ({checks[OPT_OUT]})")
        return
    key = "entities" if "entities" in scn else "Entities"
    ents = scn[key]
    by_name = {}
    for g, e in ents.items():
        n = (e.get("EntityInfo") or {}).get("Name")
        if n:
            by_name.setdefault(n, []).append(g)

    def guid_of(n):
        g = by_name.get(n, [])
        if len(g) != 1:
            sys.exit(f"{name}: unit '{n}' names {len(g)} entities")
        return g[0]

    def resolve(v):
        if isinstance(v, str) and v.startswith("unit:"):
            return guid_of(v[5:])
        if isinstance(v, dict):
            return {k: resolve(x) for k, x in v.items()}
        if isinstance(v, list):
            return [resolve(x) for x in v]
        return v

    kept, moved, times, names = [], 0, {}, {}
    stars = star_patterns(checks)
    for i, r in enumerate(checks.get("do", [])):
        o = r.get("order")
        if not is_story_order(r):
            kept.append(r)
            continue
        who = guid_of(o["who"])
        if o["kind"] == "move":   # the operator's Move (EntityOrders.Move): the MoveOrder DTO, local metres [x, y] — the unit picks how
            behavior, params = "Order.Move", {"Location": [o["x"], o["y"]]}
            for k, n in (("speed", "Speed"), ("arrivalRadius", "ArrivalRadius"), ("roadUse", "RoadUse")):
                if k in o:
                    params[n] = o[k]
        else:
            behavior, params = o["behavior"], resolve(o.get("params") or {})
        title = r.get("name") or f"{o['who']}: {behavior}"
        g = str(uuid.uuid5(NS, f"{name}/{i}/{title}"))
        ents[g] = {
            "TkbIdentity": {"TkbType": TRIGGER_TKB},
            "EntityInfo": {"Name": rule_name(moved + 1, r["at"], stars), "ForceId": "Neutral"},
            "Behavior": {"Name": "Trigger", "Origin": "Superior", "Params": {
                "common": {"title": title, "subject": who},
                "when": {"$type": "ScenarioTime", "fromSeconds": r["at"]},
                "do": [{"act": "Order", "args": {"target": who, "behavior": behavior, "params": params}}],
            }},
        }
        moved += 1
        if r.get("name"):
            times[r["name"]] = r["at"]
            names[r["name"]] = rule_name(moved, r["at"], stars)
    if moved == 0:
        print(f"{name}: no timed orders to move")
        return
    checks["do"] = kept
    need = set()
    checks = add_anchors(retime(checks, times, need), {names[n] for n in need})
    for n in need:   # a since/if keeps the ROW's name; the anchor of that name watches the rule entity
        checks["anchors"][n] = checks["anchors"].pop(names[n])
    if not kept:
        del checks["do"]
    write_like(sp, scn)
    write_like(cp, checks)
    print(f"{name}: {moved} orders moved into Trigger entities, {len(kept)} do rows kept")


if __name__ == "__main__":
    os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
    for n in sys.argv[1:]:
        convert(n)
