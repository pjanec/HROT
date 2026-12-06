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

⭐ TWO CLOCKS. A scenario whose WORLD runs a schedule of its own (a pop-up's exposures) must keep the rows that meet that schedule on sim time —
the presses aimed at an exposure and the windows that judge it. `until=<s>` anchors only the trainee's set-up rows (do-rows whose fixed time is
before `<s>`), leaves every later row and every expect window as it was, and adds no slack (nothing late moves). Measured on mk-popup-review
(loaded split, 2026-12-04): anchoring its exposure windows moved "never up before 3 s" past the target's real 3 s exposure.

Used by scripts/gen-devices-scenarios.py at write time; applied ONCE to the hand-authored mk-* checks that have no generator.
"""

ANCHOR = "is operated"
LEAD = 0.25
SLACK = 1.0


def _num(v):
    return isinstance(v, (int, float)) and not isinstance(v, bool)


def _rel(t, base):
    return f"{ANCHOR}+{round(t - base + LEAD, 3):g}"


def anchor_on_possession(checks, until=None):
    do = checks.get("do") or []
    p = next((i for i, a in enumerate(do) if "possess" in a), None)
    if p is None or not _num(do[p].get("at")) or p + 1 >= len(do) or not _num(do[p + 1].get("at")):
        return checks
    who = do[p]["possess"]["who"]
    base = do[p + 1]["at"]
    for a in do[p + 1:]:
        if _num(a.get("at")) and a["at"] >= base and (until is None or a["at"] < until):
            a["at"] = _rel(a["at"], base)
    anchors = checks.setdefault("anchors", {})
    anchors[ANCHOR] = {"on": "field", "who": who, "path": "PossessedBy.Mode", "op": "!=", "value": "None"}
    if until is not None:
        return checks
    for e in checks.get("expect", []):
        for k in ("after", "before"):
            if _num(e.get(k)) and e[k] >= base:
                e[k] = _rel(e[k], base)
    if _num(checks.get("runFor")):
        r = round(checks["runFor"] + SLACK, 3)
        checks["runFor"] = int(r) if r == int(r) else r
    return checks


# ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
# ⭐ CE-3544 (split-reds F-5, DESIGN_Scenario_Regression.md §11.6) — the SECOND half of the rule: a row that judges what ONE press caused
# must end at the NEXT press, never at a fixed `press+0.45`.
#
# A shot row's time is the round's `firedAt` on the MUSCLE: press + the frame the press landed on + the trip to the muscle (and, on a split
# under load, the join of the brain's record). Measured on a loaded split (2026-12-05, mk-shot-record): the press lands up to a brain frame
# late (0.1-0.3 s) and the round fires 0.1-0.2 s after that — a window of 0.45 s is met unloaded and missed loaded. What the row judges is
# "the round THIS press fired"; the state that ends its window is the next press (the next round) — or nothing, for the last.
# ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
import re as _re

_WINDOW = _re.compile(r"^(?P<base>.+?)\+(?P<off>\d+(?:\.\d+)?)$")


def _is_trigger(a):
    c = a.get("control") or {}
    return c.get("press") == "TRIGGER"


def bound_rows_by_next_press(checks, window=0.45):
    """Rewrites every expect row whose `before` is `<press>+<window>` to end at the NEXT trigger press (the next round), or to be open-ended for the last.
    Returns the number of rows changed. Idempotent: a rewritten row no longer matches."""
    do = checks.get("do") or []
    presses = [a["name"] for a in do if _is_trigger(a) and a.get("name")]
    changed = 0
    for e in checks.get("expect", []):
        b = e.get("before")
        m = _WINDOW.match(b) if isinstance(b, str) else None
        if not m or abs(float(m["off"]) - window) > 1e-9 or m["base"] not in presses:
            continue
        i = presses.index(m["base"])
        if i + 1 < len(presses):
            e["before"] = presses[i + 1]
        else:
            del e["before"]
        changed += 1
    return changed


STRUCK_OLD = "struck: down within 0.6 s of the press (the round flies ~0.2 s; the field cue samples each 0.25 s)"
STRUCK = "struck: down after the press"


def popup_state_waits(checks, second_exposure=9.9):
    """mk-popup / mk-popup-review (CE-3544) — the rows after the two presses. The WORLD's schedule (the target's exposures, 3 / 10 / 15 s) stays on sim time; what is
    judged AFTER a press waits on the state that press causes: the round row ends at the next press (`p1` -> `p2`, `p2` -> open), the target's state rows (down, DownReason Hit)
    end at the next EXPOSURE (the world's own clock, `second_exposure`), and "stays down" starts when the target IS down — not at a fixed `p1+0.5` (measured on the loaded split:
    the strike lands 0.1-0.4 s after the press, a frame later when the brain is slow, and `p1+0.5` still saw the target up). Returns the number of rows changed. Idempotent."""
    changed = 0
    for e in checks.get("expect", []):
        b = e.get("before")
        if isinstance(b, str) and (m := _WINDOW.match(b)) and m["base"] in ("p1", "p2") and e.get("after") == m["base"]:
            is_shot = (e.get("on") == "shot") or ((e.get("never") or {}).get("on") == "shot")
            if m["base"] == "p2":
                del e["before"]
            else:
                e["before"] = "p2" if is_shot else second_exposure
            changed += 1
        if e.get("name") == STRUCK_OLD:
            e["name"] = STRUCK
            changed += 1
    for e in checks.get("expect", []):
        if e.get("name") == "stays down until the second exposure" and e.get("after") == "p1+0.5":
            e["after"] = STRUCK
            changed += 1
    return changed


def decouple_trace_from_records(checks):
    """mk-shot-record / -review (CE-3544) — the per-round rows judge ONE thing each. Their `where` also demanded `trace: 15`, which is a second claim
    (the trace is FULL) already judged by its own row, "every round has a full trace of 15 points". Measured on the loaded split (2026-12-05): the brain
    samples the aim at 7 Hz of sim time but only on a frame, and a loaded brain runs ~8 Hz, so a record closes at its 1.5 s limit with 13-14 points; each
    "one hit with a record" row then failed for the trace count, not for the record. Now they judge the record (zone / the miss's closest face) and the
    trace has its own row. Returns the number of rows changed. Idempotent."""
    changed = 0
    for e in checks.get("expect", []):
        w = e.get("where")
        if isinstance(w, dict) and w.get("trace") == 15 and (e.get("name", "").endswith(": one hit with a record") or e.get("name", "").startswith("the miss:")):
            del w["trace"]
            changed += 1
    return changed


# ──────────────────────────────────────────────────────────────────
# ⭐ CE-3522 (backend, 2026-12-05) — a windowed aim-and-press series is sequenced on STATE, not on the clock.
#
# 📐 Measured (tr-mk-debrief, windowed editor, probes in AimedShotSystem; holes read at the strike): a hole's place is a function of the aim the device holds
# when the round leaves — the rows are `aim k` at t, `press k` at t + 1.05, `aim k+1` at t + 1.5: the round leaves ~0.5 s after its press, so the NEXT aim is due
# ~0.4 s after the round. A windowed editor draws on a software rasteriser: under load a UI frame spans 0.2-0.7 s of sim time, and every row due inside it runs in
# the same pass — `press k` and `aim k+1` land together, the round leaves with the NEXT aim, one hole moves by its offset (20-100 mm) and the score / group leave their band.
# What the rows mean: "aim k, then fire at that aim, then (once it has gone) the next aim". So: `press k` waits on `aim k` having been SENT (+1.05 s, the lay time), and
# `aim k+1` waits on `round k` having LEFT (a `shot` anchor, +0.25 s). The rows after the last press keep their spacing to it (the debrief is up when the series ends,
# not at a fixed second). Idempotent: an already-sequenced checks dict is returned unchanged.
# ──────────────────────────────────────────────────────────────────
ROUND_LEAD = 0.25


def sequence_rounds_on_state(checks, weapon="trainee:flow(1)/weapon", lead=ROUND_LEAD, slack=6.0):
    """Returns the number of rows rewritten (0 = nothing to do / already sequenced)."""
    do = checks.get("do") or []
    pairs = []   # (aim row, press row)
    for i, a in enumerate(do):
        c = a.get("control") or {}
        if "aim" in c and _num(a.get("at")) and i + 1 < len(do):
            for b in do[i + 1:]:
                bc = b.get("control") or {}
                if bc.get("press") == "TRIGGER":
                    if _num(b.get("at")):
                        pairs.append((a, b))
                    break
                if "aim" in bc:
                    break
    if len(pairs) < 2:
        return 0
    anchors = checks.setdefault("anchors", {})
    changed = 0
    last_press = pairs[-1][1]
    last_t = last_press["at"]
    prev_press_t = 0.0
    for k, (aim, press) in enumerate(pairs, start=1):
        if not aim.get("name") or not press.get("name"):
            raise ValueError("every aim / press row of a sequenced series is named")
        gap = round(press["at"] - aim["at"], 3)
        if k > 1:
            # a deliberate pause between strings (the original aim waited longer than the usual 0.45 s after the last press) is kept, on top of the lead
            pause = max(0.0, round(aim["at"] - prev_press_t - 0.45, 3))
            anchors.setdefault(f"round {k - 1}", {"on": "shot", "by": weapon, "n": k - 1})
            aim["at"] = f"round {k - 1}+{round(lead + pause, 3):g}"
            changed += 1
        prev_press_t = press["at"]
        press["at"] = f"{aim['name']}+{gap:g}"
        changed += 1
    after = [a for a in do if _num(a.get("at")) and a["at"] > last_t]
    for a in after:
        a["at"] = f"{last_press['name']}+{round(a['at'] - last_t, 3):g}"
        changed += 1
    for e in checks.get("expect", []):
        for key in ("after", "before"):
            if _num(e.get(key)) and e[key] > last_t:
                e[key] = f"{last_press['name']}+{round(e[key] - last_t, 3):g}"
                changed += 1
    if _num(checks.get("runFor")) and changed:
        r = round(checks["runFor"] + slack, 3)
        checks["runFor"] = int(r) if r == int(r) else r
    return changed


if __name__ == "__main__":
    # python3 scripts/scenario_anchoring.py <scenario dir>...   — applies bound_rows_by_next_press to each dir's checks.json (the mk-* have no generator)
    import json, sys
    for d in sys.argv[1:]:
        path = d.rstrip("/") + "/checks.json"
        with open(path, encoding="utf-8") as f:
            ch = json.load(f)
        n = bound_rows_by_next_press(ch) + (popup_state_waits(ch) if "popup" in d else 0) + (decouple_trace_from_records(ch) if "shot-record" in d else 0) + (sequence_rounds_on_state(ch) if ch.get("windowed") is True else 0)
        if n:
            with open(path, "w", encoding="utf-8") as f:
                json.dump(ch, f, indent=2, ensure_ascii=False)
                f.write("\n")
        print(f"{path}: {n} row(s) rewritten (bound by the next press / state waits / trace decoupled)")
