#!/usr/bin/env python3
"""CE-3525 — judge a scenario's checks.json ON THE BRAIN of a TWO-PROCESS cluster (docs/DESIGN_Scenario_Regression.md §11.6; marksmanship §25).

    process A: --mode orchestrator,cgf --no-wait  WINDOWED (under Xvfb)  — the brain: the station, the training service, the objectives; runs LiveVerifyDriver
    process B: --mode simhost --headless --no-wait               — the muscle: owns the bodies, fires the rounds, runs the pop-up targets
    both: ONE fresh FDP_STAGING_ROOT, ONE private DDS domain.   (Same boot as scripts/tr-cgf-self-training.py, whose helpers this imports; that script is not edited.)

    python3 scripts/cluster-verify-split.py mk-popup
    python3 scripts/cluster-verify-split.py mk-grouping-25 --compare artifacts/.../mk-grouping-25.json     # an all-in-one editor report: the verdicts must agree

Flow: POST /scenario/load/live on A -> POST /verify/live {scenario} -> POST /sim/play -> poll GET /verify/live until done -> print every verdict, then read /combat/shots on BOTH nodes: A (the
brain) makes the closed shot records, B holds COPIES of them and makes none of its own (CE-3533, marksmanship §26 D-1). Exit 0 only when the run PASSED (and, with --compare, agrees with the reference).
"""
import argparse, importlib.util, json, os, random, shutil, sys, tempfile, time, types

spec = importlib.util.spec_from_file_location("trcgf", os.path.join(os.path.dirname(os.path.abspath(__file__)), "tr-cgf-self-training.py"))
t = importlib.util.module_from_spec(spec); spec.loader.exec_module(t)


def scan_nodes(spec, A, B, when, a_values=False):
    """Which entities carry these components (name prefixes) on each node — what reached the muscle, what the brain holds."""
    names = [x for x in spec.split(",") if x]
    for nm, port in (("A (brain)", A), ("B (muscle)", B)):
        found = {}
        for e in t.http(port, "GET", "/entities").get("data") or []:
            nid = e.get("networkId")
            if not nid: continue
            comps = t.data_of(t.http(port, "GET", f"/entities/{nid}")).get("Components", {})
            for k in comps:
                if any(k.startswith(x) for x in names): found.setdefault(k, []).append(nid if not a_values else {str(nid): json.dumps(comps[k])[:400] if not os.environ.get("HROT_SCAN_OUT") else json.dumps(comps[k])})
        t.measure(f"scan {nm} @{when}", json.dumps(found) if found else "none of " + ",".join(names))
        if os.environ.get("HROT_SCAN_OUT"):   # the measure line is truncated; the whole scan goes here
            os.makedirs(os.environ["HROT_SCAN_OUT"], exist_ok=True)
            with open(os.path.join(os.environ["HROT_SCAN_OUT"], f"scan-{nm.split()[0]}-{str(when).replace(' ', '_')}.json"), "w") as f: json.dump(found, f, indent=1)


def run(a):
    A, B = a.port_a, a.port_b
    t.start("A", ["-m", "orchestrator,cgf", "--no-wait"], A, a)
    if not t.wait_for(lambda: t.alive("A") and not t.http(A, "GET", "/status").get("error"), a.boot_timeout, 2): return t.verdict("setup", False, "A never answered /status")
    t.start("B", ["-m", "simhost", "--headless", "--no-wait"], B, a)
    if not t.wait_for(lambda: t.alive("B") and not t.http(B, "GET", "/status").get("error"), a.boot_timeout, 2): return t.verdict("setup", False, "B never answered /status")
    if not t.wait_for(lambda: t.data_of(t.http(A, "GET", "/status")).get("canOperate"), a.boot_timeout, 2): return t.verdict("setup", False, "A never reported canOperate")
    node_b = t.data_of(t.http(B, "GET", "/status")).get("nodeId") or t.find_key(t.data_of(t.http(B, "GET", "/status")), ("nodeId", "NodeId", "localNodeId"))
    t.verdict("setup", True, f"A and B answer, canOperate; B's node id {node_b}")
    r = t.http(A, "POST", "/scenario/load/live", {"name": a.scenario, "waitForReady": True}, timeout=300)
    if r.get("error") or not r.get("ok", True): return t.verdict("load", False, f"load refused: {json.dumps(r)[:300]}")
    if not t.wait_for(lambda: t.data_of(t.http(A, "GET", "/status")).get("clusterState") == "OperatingLive", 180, 2): return t.verdict("load", False, "A never reached OperatingLive")
    t.verdict("load", True, f"{a.scenario} loaded live on A")
    r = t.http(A, "POST", "/verify/live", ({"scenario": a.scenario} if a.no_muscle else {"scenario": a.scenario, "muscle": B}), timeout=60)
    if r.get("error") or not r.get("ok", True): return t.verdict("verify start", False, f"POST /verify/live refused: {json.dumps(r)[:400]}")
    t.http(A, "POST", "/sim/play", {})
    st = lambda: t.data_of(t.http(A, "GET", "/verify/live"))
    first = st(); run_for = first.get("runFor") or 60
    # poll; a run whose sim clock stands still for 40 s is stuck — say WHERE (the node's status and the station flow) instead of waiting out the wall limit
    scanned = False; resumed = False; end = time.time() + (a.run_timeout or 120 + 8 * run_for); last_rel = None; last_move = time.time(); done = False
    while time.time() < end:
        cur = st()
        if cur.get("state") == "done": done = True; break
        rel = cur.get("rel")
        if a.scan_at is not None and not scanned and rel is not None and rel >= a.scan_at:
            scanned = True; scan_nodes(a.scan or "EpisodeTag,TraineeOf", A, B, f"sim {rel}", a.scan_values)
            t.measure("A /objectives @mid", json.dumps(t.http(A, "GET", "/objectives"))[:2500])
            t.measure("A /training/state @mid", json.dumps(t.data_of(t.http(A, "GET", "/training/state?station=1")))[:500])
        if rel != last_rel: last_rel, last_move = rel, time.time()
        elif time.time() - last_move > 40:
            t.measure("STUCK", f"sim rel {rel} of {run_for} has not moved for 40 s; A /status {json.dumps(t.data_of(t.http(A, 'GET', '/status')))[:500]}; A /training/state {json.dumps(t.data_of(t.http(A, 'GET', '/training/state?station=1')))[:500]}")
            break
        time.sleep(2)
    res = st()
    if not done: return t.verdict("verify run", False, f"the run never finished: state {res.get('state')} rel {res.get('rel')} of {run_for}")
    verdicts = res.get("verdicts") or []
    bad = [v for v in verdicts if not v.get("ok")]
    for v in verdicts: print(f"  {'ok  ' if v.get('ok') else 'FAIL'} {v.get('name')}  (t={v.get('t')})", flush=True)
    for p in res.get("problems") or []: print(f"  PROBLEM {p}", flush=True)
    t.verdict("verify run", bool(res.get("passed")), f"{len(verdicts) - len(bad)}/{len(verdicts)} verdict rows ok, {len(res.get('problems') or [])} problem(s), sim {res.get('rel')} s")
    t.measure("A station flow", json.dumps(t.data_of(t.http(A, "GET", "/training/state?station=1")))[:600])
    # who made the records, who holds them
    sa, sb = t.data_of(t.http(A, "GET", "/combat/shots?last=100000")), t.data_of(t.http(B, "GET", "/combat/shots?last=100000"))
    ra, rb = sa.get("records") or [], sb.get("records") or []
    if a.dump_shots:   # the raw shot rows of both nodes (muzzle, aim, end, outcome) — to compare where each node fired from
        os.makedirs(a.dump_shots, exist_ok=True)
        for nm, d in (("A", sa), ("B", sb)): json.dump(d, open(os.path.join(a.dump_shots, f"shots-{nm}.json"), "w"), indent=1)
    t.measure("B (muscle)", f"{len(sb.get('shots') or [])} shot rows, {len(rb)} closed records (originNode {sorted({r.get('originNode') for r in rb})}), {len(sb.get('figures') or [])} figure rows")
    t.measure("A (brain)", f"{len(sa.get('shots') or [])} shot rows, {len(ra)} closed records (originNode {sorted({r.get('originNode') for r in ra})}), {len(sa.get('figures') or [])} figure rows")
    t.measure("episodes of B's records", json.dumps(sorted({r.get("episode") for r in rb}))); t.measure("episodes of A's copies", json.dumps(sorted({r.get("episode") for r in ra})))
    # ⭐ CE-3533 (marksmanship §26 D-1, S3) — the BRAIN makes the shot records (the device's aim trace and steadiness are there); the muscle holds COPIES (dtAimedShot 251).
    # (the target is left out: a figure the course removed reads null on one node and its id on the other, per when each removed it)
    key = lambda r: (r.get("outcome"), r.get("zone"), r.get("score"), r.get("faceX"), r.get("faceY"), r.get("shotIndex"), round(r.get("firedAt") or 0, 2))
    made_b = [r for r in rb if not r.get("copy")]
    t.verdict("the muscle makes no shot record", not made_b, f"B made {len(made_b)} record(s) of its own")
    mine = sorted(key(r) for r in ra if not r.get("copy")); origins = sorted({r.get("originNode") for r in rb if r.get("copy")})
    if mine:
        theirs = sorted(key(r) for r in rb if r.get("copy"))
        t.verdict("B holds A's closed records", mine == theirs, f"A made {len(mine)}; B holds {len(theirs)} copies (originNode {origins})" + ("" if mine == theirs else f"; differ: A-only {[x for x in mine if x not in theirs][:3]} B-only {[x for x in theirs if x not in mine][:3]}"))
    else:
        t.measure("records", "A made no record in this scenario (nothing to compare)")
    if a.scan: scan_nodes(a.scan, A, B, 'end', a.scan_values)
    for path in a.get or []: t.measure(f"A GET {path}", json.dumps(t.data_of(t.http(A, "GET", path)))[:4000])
    if a.compare:
        ref = json.load(open(a.compare)); rv = {v["name"]: bool(v.get("ok")) for v in (ref.get("verdicts") or [])}
        mine = {v["name"]: bool(v.get("ok")) for v in verdicts}
        diff = [(n, rv[n], mine.get(n)) for n in rv if mine.get(n) != rv[n]]
        t.verdict("agrees with the all-in-one run", not diff, f"{len(rv)} reference rows, {len(diff)} differ" + ("" if not diff else ": " + "; ".join(f"{n!r} reference ok={r} split ok={m}" for n, r, m in diff[:12])))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("scenario")
    ap.add_argument("--compare", help="an all-in-one editor report (<scenario>.json from scenario-regression.sh): every verdict row must agree")
    ap.add_argument("--scan", help="comma list of component-name prefixes to look for on every entity of both nodes after the run (e.g. Course,TargetMechanism)")
    ap.add_argument("--dump-shots", metavar="DIR", help="write both nodes' /combat/shots rows to DIR/shots-A.json and shots-B.json")
    ap.add_argument("--scan-values", action="store_true", help="with --scan: print each found component's value (truncated), not only who carries it")
    ap.add_argument("--scan-at", type=float, help="also run the --scan once when the run reaches this sim second (the entities are gone by the end)")
    ap.add_argument("--get", action="append", metavar="PATH", help="after the run, print GET PATH on A (the brain), e.g. /training/store/trainee?key=dev-trainee-1; repeatable")
    ap.add_argument("--no-muscle", action="store_true", help="do NOT read shot / blast rows from the muscle's HTTP (isolates that polling; shot rows then read empty on the brain)")
    ap.add_argument("--runner-dll"); ap.add_argument("--domain", type=int, default=random.randint(150, 215))
    ap.add_argument("--port-a", type=int, default=0); ap.add_argument("--port-b", type=int, default=0)
    ap.add_argument("--staging"); ap.add_argument("--logdir")
    ap.add_argument("--boot-timeout", type=int, default=300); ap.add_argument("--run-timeout", type=int, default=0)
    a = ap.parse_args()
    a.port_a = a.port_a or t.free_port(); a.port_b = a.port_b or t.free_port()
    own = not a.staging
    if own: a.staging = tempfile.mkdtemp(prefix="hrot-cvs-")
    a.logdir = a.logdir or tempfile.mkdtemp(prefix="hrot-cvs-logs-"); os.makedirs(a.logdir, exist_ok=True)
    print(f"cluster-verify-split {a.scenario}: domain {a.domain}, ports A={a.port_a} B={a.port_b}, logs {a.logdir}", flush=True)
    try: run(a)
    except KeyboardInterrupt: t.verdict("interrupted", False, "KeyboardInterrupt")
    except Exception as e:  # noqa: BLE001
        import traceback; traceback.print_exc(); t.verdict("script error", False, repr(e))
    finally:
        t.stop_all()
        if own: shutil.rmtree(a.staging, ignore_errors=True)
    bad = [r for r in t.RESULTS if not r[1]]
    print(f"\n{'PASS' if t.RESULTS and not bad else 'FAIL'}: {len(t.RESULTS) - len(bad)}/{len(t.RESULTS)} verdict lines passed in {time.time() - t.T0:.0f}s wall", flush=True)
    sys.exit(0 if t.RESULTS and not bad else 1)


if __name__ == "__main__":
    main()
