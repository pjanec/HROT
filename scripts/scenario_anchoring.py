"""The press-timing rule for scenarios whose trainee POSSESSES a man and then works his devices (CE-2516 / handoff E-3).

⭐ Wait on STATE, never on wall time (DESIGN_Drone_Operator_Training.md §13.5a, DESIGN_Scenario_Regression.md §11.6). A `possess` lands on the
brain a variable time after it is asked — under CPU load on the brain / muscle split, later than the 0.5 s the scenarios assumed — and the
first `view` / `body` row that follows needs the man to be possessed already ("device … is not operated by this station's man").

`anchor_on_possession(checks)` rewrites ONE checks dict in place, mechanically:
  - adds the anchor `is operated`: the possessed man's `PossessedBy.Mode != None` (the possession has landed on this node);
  - the first row after the possess lands at `is operated+0.25`;
  - every LATER fixed time keeps its spacing to that row, relative to the anchor — the do-rows' `at`, and the expect rows' numeric
    `after` / `before` windows at or after it (an earlier window, e.g. "before 0.5", is about the start and stays as is);
  - `runFor` gains 1 s of slack for the shift.
A checks dict with no fixed-time possess followed by a fixed-time row is returned unchanged (already anchored, or no possess).

Used by scripts/gen-devices-scenarios.py at write time; applied ONCE to the hand-authored mk-* checks that have no generator.
"""

ANCHOR = "is operated"
LEAD = 0.25
SLACK = 1.0


def _num(v):
    return isinstance(v, (int, float)) and not isinstance(v, bool)


def _rel(t, base):
    return f"{ANCHOR}+{round(t - base + LEAD, 3):g}"


def anchor_on_possession(checks):
    do = checks.get("do") or []
    p = next((i for i, a in enumerate(do) if "possess" in a), None)
    if p is None or not _num(do[p].get("at")) or p + 1 >= len(do) or not _num(do[p + 1].get("at")):
        return checks
    who = do[p]["possess"]["who"]
    base = do[p + 1]["at"]
    for a in do[p + 1:]:
        if _num(a.get("at")) and a["at"] >= base:
            a["at"] = _rel(a["at"], base)
    for e in checks.get("expect", []):
        for k in ("after", "before"):
            if _num(e.get(k)) and e[k] >= base:
                e[k] = _rel(e[k], base)
    anchors = checks.setdefault("anchors", {})
    anchors[ANCHOR] = {"on": "field", "who": who, "path": "PossessedBy.Mode", "op": "!=", "value": "None"}
    if _num(checks.get("runFor")):
        r = round(checks["runFor"] + SLACK, 3)
        checks["runFor"] = int(r) if r == int(r) else r
    return checks
