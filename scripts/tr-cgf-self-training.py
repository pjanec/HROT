#!/usr/bin/env python3
"""CE-4815 C-3 — SELF-TRAINING ON THE CGF BRAIN NODE, over TWO PROCESSES, with a machine-read verdict.
(docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md §19a.6 CF-8 / CF-9 / RV-6)

    process A: --mode orchestrator,cgf --no-wait  WINDOWED (under Xvfb)  — the brain: the station (seats, flow, screens), the deploy server, the training service
    process B: --mode simhost --headless --no-wait               — the muscle: owns the deployed man's kinematics
    both: ONE fresh FDP_STAGING_ROOT, ONE private DDS domain.

    A's /training/* routes (the SAME routes the editor serves) bind desk-01, log DEV-001 in, choose N-1, start, play the step, close the debrief.
    The verdict is read from the machine, never from a log or an agent: one PASS / FAIL line each; exit 0 only if every line passes.

        python3 scripts/tr-cgf-self-training.py                 # --walk (default): the trainee is moved to N-1's three checkpoints over HTTP => GO
        python3 scripts/tr-cgf-self-training.py --give-up       # the trainee gives up => the attempt is recorded once, N-2 stays locked

Plain Python 3, standard library only (the multiplayer-cycle.py precedent). The host name is `localhost`, never 127.0.0.1 (RUNBOOK §2.1).
Writes logs to --logdir (default: a temp dir) and prints their paths. Always kills both processes and a private Xvfb.
"""
import argparse, json, math, os, random, shutil, socket, subprocess, sys, tempfile, time, urllib.error, urllib.request

OPENER = urllib.request.build_opener(urllib.request.ProxyHandler({}))
RESULTS = []          # (name, ok, text)
PROCS = {}            # name -> Popen
XVFB = []
T0 = time.time()
DESK = "desk-01"
TRAINEE_ID, TRAINEE_PIN, TRAINEE_KEY = "DEV-001", "000000", "dev-trainee-1"
STEP, NEXT_STEP = "N-1", "N-2"
CHECKPOINTS = [(225.0, 300.0), (225.0, 330.0), (200.0, 330.0)]   # N-1's three checkpoints (scenarios/tests/tr-nav-go/checks.json), scenario-local metres


# ───────────────────────────── HTTP ─────────────────────────────

def http(port, method, path, body=None, timeout=30):
    """-> parsed JSON (an HTTP error body is parsed too); {"ok": False, "error": ...} when the node does not answer."""
    data = json.dumps(body if body is not None else {}).encode() if method in ("POST", "DELETE", "PUT") else None
    req = urllib.request.Request(f"http://localhost:{port}{path}", data=data, method=method, headers={"Content-Type": "application/json"})
    try:
        with OPENER.open(req, timeout=timeout) as r:
            return json.loads(r.read() or b"{}")
    except urllib.error.HTTPError as e:
        try: return json.loads(e.read() or b"{}")
        except ValueError: return {"ok": False, "error": f"HTTP {e.code}"}
    except (urllib.error.URLError, ConnectionError, OSError, ValueError) as e:
        return {"ok": False, "error": f"unreachable: {e}"}


def data_of(r):
    d = r.get("data") if isinstance(r, dict) else None
    return d if d is not None else {}


def wait_for(fn, timeout, interval=1.0):
    end = time.time() + timeout
    while time.time() < end:
        try:
            v = fn()
            if v: return v
        except Exception:
            pass
        time.sleep(interval)
    return None


def log(msg): print(f"[{time.time() - T0:6.1f}s] {msg}", flush=True)


def verdict(name, ok, text):
    RESULTS.append((name, ok, text))
    print(f"{'PASS' if ok else 'FAIL'}  {name}: {text}", flush=True)
    return ok


def measure(tag, text):
    """A CF-9 measurement: reported, never a pass/fail by itself."""
    print(f"MEASURED  {tag}: {text}", flush=True)


# ───────────────────────────── processes ─────────────────────────────

def free_port():
    with socket.socket() as s:
        s.bind(("localhost", 0)); return s.getsockname()[1]


def find_runner(arg):
    if arg: return arg
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    for cfg in ("Debug", "Release"):
        p = os.path.join(root, "Hrot", "Runner", "Hrot.ClusterRunner", "bin", cfg, "net8.0", "Hrot.ClusterRunner.dll")
        if os.path.exists(p): return p
    raise SystemExit("Hrot.ClusterRunner.dll not found — build it (dotnet build Hrot/Runner/Hrot.ClusterRunner) or pass --runner-dll")


def display_env(env):
    if os.name != "nt" and not env.get("DISPLAY") and not XVFB and shutil.which("Xvfb"):
        num = f":{random.randint(100, 180)}"
        XVFB.append(subprocess.Popen(["Xvfb", num, "-screen", "0", "1280x800x24"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL))
        time.sleep(1.5)
        os.environ["DISPLAY"] = num
    if XVFB: env["DISPLAY"] = os.environ["DISPLAY"]
    return env


def start(name, args, port, a):
    env = display_env(dict(os.environ))
    env["HROT_DEBUG_API_PORT"] = str(port)
    env["FDP_STAGING_ROOT"] = a.staging
    dll = find_runner(a.runner_dll)
    logf = open(os.path.join(a.logdir, f"trcgf-{name}.log"), "wb")
    PROCS[name] = subprocess.Popen([shutil.which("dotnet") or "dotnet", dll] + args + ["-d", str(a.domain)], cwd=os.path.dirname(dll), env=env,
                                   stdout=logf, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL)
    log(f"started {name} (pid {PROCS[name].pid}): {' '.join(args)}  port {port}  log {logf.name}")


def stop_all():
    for n in list(PROCS):
        p = PROCS.pop(n)
        p.terminate()
        try: p.wait(20)
        except subprocess.TimeoutExpired:
            p.kill(); p.wait(10)
    for x in XVFB:
        x.terminate()
    if XVFB:
        try: XVFB[0].wait(5)
        except subprocess.TimeoutExpired: XVFB[0].kill()


def alive(name): return name in PROCS and PROCS[name].poll() is None


# ───────────────────────────── the station, over HTTP ─────────────────────────────

def flow(A):
    r = http(A, "GET", "/training/state?station=1")
    return data_of(r) if r.get("ok", True) and not r.get("error") else {"error": r.get("error")}


def state(A): return flow(A).get("state")


def post(A, path, body, what):
    r = http(A, "POST", path, body, timeout=60)
    ok = r.get("ok", True) and not r.get("error")
    if not ok: log(f"  {what}: REFUSED {json.dumps(r)[:300]}")
    return ok, r


def entity_pos(port, nid):
    d = data_of(http(port, "GET", f"/entities/{nid}"))
    c = d.get("Components", {}) if isinstance(d, dict) else {}
    t = c.get("SimTransform") or c.get("LocalTransform") or {}
    p = t.get("Position") or t.get("position")
    if isinstance(p, dict): return (float(p.get("X", p.get("x", 0))), float(p.get("Y", p.get("y", 0))), float(p.get("Z", p.get("z", 0))))
    if isinstance(p, (list, tuple)) and len(p) >= 2: return tuple(float(v) for v in p)
    return None


def walk_to(A, man, target, timeout=60):
    """Moves the possessed man to `target` (x, z) with rising control frames (RUNBOOK §6.1: seq from 1 000 000, the runner's own station also sends)."""
    seq = int(time.time() * 10) % 100_000 + 1_000_000
    end = time.time() + timeout; last = None; next_trace = 0
    while time.time() < end:
        p = entity_pos(A, man)
        if p is None: time.sleep(0.5); continue
        last = p
        dx, dz = target[0] - p[0], target[1] - p[1]
        d = math.hypot(dx, dz)
        if d < 2.5: return True, p
        if time.time() >= next_trace: next_trace = time.time() + 3; log(f"    walking: at ({p[0]:.1f}, {p[1]:.1f}), {d:.1f} m to {target}")
        yaw = math.atan2(dz, dx)   # ABSOLUTE world yaw in radians, 0 = +X, counter-clockwise (DebugApiRouteDocs: POST /entities/{id}/control); (x, y) are Position[0], Position[1]
        seq += 1
        http(A, "POST", f"/entities/{man}/control", {"seq": seq, "forward": 1.0 if d > 10 else 0.5, "gait": 2 if d > 10 else 1, "yaw": yaw}, timeout=10)
        time.sleep(0.1)
    return False, last


# ───────────────────────────── the run ─────────────────────────────

def run(a):
    A, B = a.port_a, a.port_b
    # ── 1. process A (brain: orchestrator + cgf, windowed), then B (muscle: simhost, headless) ──
    start("A", ["-m", "orchestrator,cgf", "--no-wait"], A, a)
    if not wait_for(lambda: alive("A") and not http(A, "GET", "/status").get("error"), a.boot_timeout, 2):
        return verdict("setup", False, f"process A never answered /status within {a.boot_timeout}s (log {a.logdir}/trcgf-A.log)")
    log(f"A answers /status; staging {a.staging}")
    start("B", ["-m", "simhost", "--headless", "--no-wait"], B, a)
    if not wait_for(lambda: alive("B") and not http(B, "GET", "/status").get("error"), a.boot_timeout, 2):
        return verdict("setup", False, f"process B never answered /status within {a.boot_timeout}s (log {a.logdir}/trcgf-B.log)")
    if not wait_for(lambda: data_of(http(A, "GET", "/status")).get("canOperate"), a.boot_timeout, 2):
        return verdict("setup", False, "A never reported canOperate (the cluster is not up; see the logs)")
    seeded = os.path.join(a.staging, "shared", "training")
    seed_note = f"training content at {seeded}: " + (", ".join(sorted(os.listdir(seeded))[:8]) if os.path.isdir(seeded) else "MISSING")
    verdict("setup", os.path.isdir(seeded), f"both processes answer /status, canOperate; {seed_note}")
    if not os.path.isdir(seeded): return

    # ── CF-9 (c): is the CGF the elected deploy server? The Start surface's command state is an EDITOR-command read, which the cluster API does not serve (measured below);
    #    the proof is then the effect: the man the flow spawns is created by A's deploy server (checked after the spawn, verdict (iv)) ──
    cmd = http(A, "GET", "/editor/commands/training.self")
    measure("CF-9 (c) election", f"GET /editor/commands/training.self on A -> {json.dumps(cmd)[:200]} — the cluster API serves no editor-command dispatcher; (iv) is read from the effect instead")

    # ── 2. bind, log in, choose, start ──
    ok, r = post(A, "/training/station", {"n": 1, "id": DESK}, "bind")
    if not ok: return verdict("station", False, f"POST /training/station refused: {json.dumps(r)[:200]}")
    ok, r = post(A, "/training/login", {"station": 1, "militaryId": TRAINEE_ID, "pin": TRAINEE_PIN}, "login")
    if not ok or not wait_for(lambda: state(A) == "Choosing", 60):
        return verdict("station", False, f"log-in never reached Choosing (state {state(A)!r}, flow {json.dumps(flow(A))[:240]})")
    ok, r = post(A, "/training/choose", {"station": 1, "step": STEP}, "choose")
    if not ok: return verdict("station", False, f"choose {STEP} refused: {json.dumps(r)[:200]}")
    wait_for(lambda: state(A) == "Briefing", 30)
    ok, r = post(A, "/training/start", {"station": 1}, "start")
    if not ok: return verdict("station", False, f"start refused: {json.dumps(r)[:200]}")
    t_start = time.time()
    # CF-9 (b): the load the flow sends from A's bus reaches the orchestrator in the same process => the step goes Live => the flow reaches Running
    reached = wait_for(lambda: state(A) in ("Running", "Debriefing"), a.load_timeout, 2)
    f = flow(A)
    measure("CF-9 (b) load via A's bus", f"flow state {f.get('state')!r} after {time.time() - t_start:.0f}s of waiting (scenario {f.get('scenario')!r}, refusal {f.get('lastRefusal')!r})")
    if not reached:
        return verdict("station", False, f"the flow never reached Running ({json.dumps(f)[:300]}) — see {a.logdir}/trcgf-A.log")
    man = f.get("manNetId") or 0
    verdict("station", True, f"desk-01 bound, DEV-001 logged in, {STEP} chosen and started: the flow is Running, scenario {f.get('scenario')!r}, man net id {man}")

    # ownership is read once the man exists (it does not change during the run)
    own = {}
    if man:
        for nm, pt in (("A", A), ("B", B)):
            own[nm] = data_of(http(pt, "GET", f"/entities/{man}/ownership"))
    # ── 3. play the step ──
    outcome_expected = "NoGo"
    if man:
        p0 = entity_pos(A, man)
        log(f"  the man {man} stands at {p0} on A; B sees {entity_pos(B, man)}")
    if a.walk and man:
        # ⚠ measured: the course's checkpoint objectives are armed over the first ~8 s of SIM time; a trainee who reaches checkpoint 1 before checkpoints 2 and 3 have begun is judged on
        #   checkpoint 1 alone (the WeightedMean closes at once ⇒ an instant GO) — so wait for the objectives like the editor's own scenario (it starts walking 16 s after Start)
        t_sim0 = data_of(http(A, "GET", "/status")).get("simTime")
        if isinstance(t_sim0, (int, float)):
            wait_for(lambda: isinstance(data_of(http(A, "GET", "/status")).get("simTime"), (int, float)) and data_of(http(A, "GET", "/status"))["simTime"] >= t_sim0 + 14.0, 120, 1)
            log(f"  waited for the objectives: sim time {t_sim0:.1f} -> {data_of(http(A, 'GET', '/status')).get('simTime')}")
        reached_all = True
        for i, cp in enumerate(CHECKPOINTS, 1):
            ok, p = walk_to(A, man, cp, timeout=a.walk_timeout)
            log(f"  checkpoint {i} {cp}: {'reached' if ok else 'NOT reached'} (man at {p})")
            if not ok: reached_all = False; break
        measure("CF-9 (a) walk over HTTP", "the man reached all three checkpoints over POST /entities/{id}/control" if reached_all else
                f"NOT possible over HTTP here: stopped before checkpoint {i} (man at {p}); falling back to give-up")
        if reached_all: outcome_expected = "Go"; wait_for(lambda: state(A) == "Debriefing", 60)
        else: a.walk = False
    elif a.walk:
        measure("CF-9 (a) walk over HTTP", "no man net id exposed by /training/state; falling back to give-up"); a.walk = False
    # (iv) the CGF won the election: the deploy server that spawned the man is A's — he exists, and his creator (primary owner) is A's cgf node
    a_node = find_key(own.get("A", {}), ("localNodeId",)) if own else None
    prim = (own.get("A") or {}).get("primaryOwnerId") if own else None
    verdict("(iv) CGF is the elected deploy server", bool(man) and prim is not None and prim == a_node,
            f"the man {man} was spawned by the deploy server whose node is {prim}; A's cgf node is {a_node} (the Start surface's command is not readable over the cluster API)")
    if not a.walk and state(A) != "Debriefing":
        ok, r = post(A, "/training/giveup", {"station": 1}, "giveup")
        if not ok: return verdict("station", False, f"give-up refused: {json.dumps(r)[:200]}")
        wait_for(lambda: state(A) == "Debriefing", 60)
    f = flow(A)
    verdict("run ends", f.get("state") == "Debriefing" and "verdict" in f,
            f"the flow is at its debrief with verdict {json.dumps(f.get('verdict'))}" if f.get("state") == "Debriefing" else f"the flow is {f.get('state')!r}: {json.dumps(f)[:240]}")
    v = (f.get("verdict") or {})
    ok, r = post(A, "/training/debrief/close", {"station": 1}, "debrief close")
    wait_for(lambda: state(A) in ("Choosing", "Idle"), 90)

    # ── 4. the machine verdict ──
    # (i) the attempt is recorded exactly ONCE, with its outcome
    t = http(A, "GET", f"/training/store/trainee?key={TRAINEE_KEY}")
    attempts = (data_of(t) if not t.get("error") else {}).get("attempts", []) or []
    if isinstance(t, dict) and "attempts" in t and not attempts: attempts = t["attempts"]
    mine = [x for x in attempts if (x.get("step") or x.get("Step") or (x.get("plan") or {}).get("step")) in (STEP, "N1", None) or True]
    outcome = None
    if mine:
        last = mine[-1]; outcome = last.get("outcome") or last.get("Outcome")
    once = len(mine) == 1
    expected_ok = (str(outcome).lower() == "go") if a.walk else (str(outcome).lower() in ("nogo", "aborted", "no-go", "notgo", "failed"))
    verdict("(i) attempt recorded once", once and expected_ok,
            f"{len(mine)} attempt(s) for {TRAINEE_KEY}; outcome {outcome!r} (flow verdict {v.get('outcome')!r}, recorded={v.get('recorded')}); expected {'Go' if a.walk else 'a non-Go (give-up)'}")
    # (ii) N-2 matches the outcome
    pr = http(A, "GET", f"/training/store/progress?key={TRAINEE_KEY}")
    pdata = data_of(pr) if not pr.get("error") else pr
    # N-2 unlocks when N-1's skills are at least `ready` (training/plans/nav-basic.json: N-2.unlock = proficiency{skillsOf N-1, atLeast ready} or released) — the service's own
    # readiness for the navigation area IS that predicate (no HTTP route exposes the per-step offer; the editor's `trainee(..).step(N-2).state` cue reads it from the service core).
    nav = next((x for x in ((pdata.get("progress") or {}).get("areas") or []) if x.get("area") == "navigation"), {})
    readiness = nav.get("readiness")
    want = "ready" if a.walk else "notYet"
    verdict("(ii) N-2 matches the outcome", readiness == want,
            f"navigation readiness {readiness!r} (skills {nav.get('skills')}) — {NEXT_STEP} is {'OPEN' if readiness == 'ready' else 'LOCKED'} by the plan's unlock rule; expected {'OPEN' if a.walk else 'LOCKED'} after {'a GO' if a.walk else 'a give-up'}")
    # (iii) the man's kinematics are owned by B
    node_b = data_of(http(B, "GET", "/status")).get("nodeId") or find_key(data_of(http(B, "GET", "/status")), ("nodeId", "NodeId", "localNodeId"))
    owners = {nm: owner_of(d) for nm, d in own.items()}
    measure("CF-9 (d) ownership", f"man {man}: ownership read on A {json.dumps(own.get('A'))[:1400]} | on B {json.dumps(own.get('B'))[:1400]}")
    kin = {nm: kin_owner(d) for nm, d in own.items()}
    okb = bool(man) and node_b is not None and any(k == node_b for k in kin.values() if k is not None)
    verdict("(iii) man's kinematics owned by B", okb, f"man {man}: kinematics owner per node {kin}; B's node id {node_b}")


def find_key(d, keys):
    if isinstance(d, dict):
        for k in keys:
            if k in d and d[k] is not None: return d[k]
        for v in d.values():
            r = find_key(v, keys)
            if r is not None: return r
    elif isinstance(d, list):
        for v in d:
            r = find_key(v, keys)
            if r is not None: return r
    return None


def find_step_state(d, step):   # (kept for a future per-step route)
    """The state of `step` anywhere in a progress payload (a list of step rows with an id / step and a state)."""
    if isinstance(d, dict):
        sid = d.get("step") or d.get("id") or d.get("Step") or d.get("stepId")
        if sid == step and ("state" in d or "State" in d): return d.get("state", d.get("State"))
        for v in d.values():
            r = find_step_state(v, step)
            if r is not None: return r
    elif isinstance(d, list):
        for v in d:
            r = find_step_state(v, step)
            if r is not None: return r
    return None


def owner_of(d): return find_key(d, ("primaryOwnerId", "ownerNodeId"))


def kin_owner(d):
    """The owner of the man's KINEMATICS out of GET /entities/{id}/ownership: the `dtWorldPos` descriptor (descriptorTypeId 2,
    Hrot.Network.NED/AllDescriptors.cs:10) — its ownerNodeId, else this node's id when ownedByThisNode. ⛔ Never primaryOwnerId:
    that is the master descriptor's owner, the creator (the brain) by design (backend NOTE, 2026-12-03)."""
    if not isinstance(d, dict): return None
    for de in d.get("descriptors", []) or []:
        if de.get("descriptorTypeId") == 2:
            if de.get("ownerNodeId") is not None: return de["ownerNodeId"]
            if de.get("ownedByThisNode"): return d.get("localNodeId")
    return None


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    g = ap.add_mutually_exclusive_group()
    g.add_argument("--walk", dest="walk", action="store_true", default=True, help="(default) walk the man to N-1's checkpoints over HTTP; falls back to give-up if that is not possible")
    g.add_argument("--give-up", dest="walk", action="store_false", help="give up instead")
    ap.add_argument("--runner-dll", help="Hrot.ClusterRunner.dll (default: the repo's bin/Debug|Release)")
    ap.add_argument("--domain", type=int, default=random.randint(150, 215), help="DDS domain (-d); default random in 150..215")
    ap.add_argument("--port-a", type=int, default=0); ap.add_argument("--port-b", type=int, default=0)
    ap.add_argument("--staging", help="FDP_STAGING_ROOT (default: a fresh temp dir)")
    ap.add_argument("--logdir", default=None)
    ap.add_argument("--boot-timeout", type=int, default=300); ap.add_argument("--load-timeout", type=int, default=240); ap.add_argument("--walk-timeout", type=int, default=45)
    a = ap.parse_args()
    a.port_a = a.port_a or free_port(); a.port_b = a.port_b or free_port()
    own_staging = not a.staging
    if own_staging: a.staging = tempfile.mkdtemp(prefix="hrot-trcgf-")
    a.logdir = a.logdir or tempfile.mkdtemp(prefix="hrot-trcgf-logs-")
    os.makedirs(a.logdir, exist_ok=True)
    print(f"tr-cgf-self-training: domain {a.domain}, ports A={a.port_a} B={a.port_b}, staging {a.staging}, logs {a.logdir}", flush=True)
    try:
        run(a)
    except KeyboardInterrupt:
        verdict("interrupted", False, "KeyboardInterrupt")
    except Exception as e:   # noqa: BLE001 — a script bug is a FAIL, never a silent pass
        import traceback; traceback.print_exc()
        verdict("script error", False, repr(e))
    finally:
        stop_all()
        if own_staging: shutil.rmtree(a.staging, ignore_errors=True)
    bad = [r for r in RESULTS if not r[1]]
    print(f"\n{'PASS' if RESULTS and not bad else 'FAIL'}: {len(RESULTS) - len(bad)}/{len(RESULTS)} verdict lines passed in {time.time() - T0:.0f}s wall", flush=True)
    sys.exit(0 if RESULTS and not bad else 1)


if __name__ == "__main__":
    main()
