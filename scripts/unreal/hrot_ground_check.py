"""hrot_ground_check.py - U-21: HROT's reshaped ground (HeightPatch) and craters (GroundDamage) drawn on the Landscape.

    HROT_GROUND_JOB = { "domain", "partition", "map", "out" (result json), "shots" (dir), "ready" (written once joined),
                        "go" (the orchestrator writes it once the scenario plays), "settle" (s to wait after go, default 20), "spec" (a file with probes / acts),
                        "probes": [ {"name", "x", "y"} ]   HROT m - the drawn change / soil there, and the landscape under it,
                        "acts":   [ {"name", "eye": [x, y, z], "look": [x, y, z], "aboveGround", "atEntity": id, "cvars": [console commands], "frameSec": s of frame timing } ]   HROT m, a picture each (z above the ground with aboveGround; with atEntity "eye" is the offset from that entity)
                                  or {"name", "holes": true, "dist": m, "max": n}: one picture per vehicle hole drawn (CE-11113), from dist m out along its normal
                                  ("fell": [x, y, yaw rad] first fells the tree nearest x, y as HROT would - U-27; "next": s before the next act) }

The editor plays (PIE, AHrotDpsGameMode) the live station's map and joins; after "go" + settle it reads, per probe, the texture's change (m)
and soil (0..1), the landscape's own height (a trace) and the drawn ground (the two added); per HROT entity, its actor's Z and the drawn
ground under it. Then the pictures. Facts only, no verdict.
"""
import json, math, os, time, traceback
import unreal

JOB = json.load(open(os.environ["HROT_GROUND_JOB"], encoding="utf-8-sig"))
if JOB.get("spec"): JOB.update(json.load(open(JOB["spec"], encoding="utf-8-sig")))   # probes / acts from their own file
R = {"log": [], "probes": [], "entities": []}
S = {"handle": None, "phase": "level", "busy": False, "t": 0}
LES = lambda: unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
UES = lambda: unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
T0 = time.time()


def log(m):
    m = f"{time.time() - T0:7.1f}s {m}"; unreal.log_warning(f"[HROT-GROUND] {m}"); R["log"].append(m)


def finish(why):
    log(f"finish: {why}")
    R["why"] = why
    json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
    if S["handle"] is not None: unreal.unregister_slate_post_tick_callback(S["handle"]); S["handle"] = None
    unreal.SystemLibrary.quit_editor()


def gw(): return UES().get_game_world()


def ue(p): return S["w"].enu_m_to_unreal(unreal.Vector(*p))


def shot(name):
    path = os.path.join(JOB["shots"], name + ".png").replace("\\", "/")
    if os.path.exists(path): os.remove(path)
    unreal.SystemLibrary.execute_console_command(gw(), f'HighResShot 1 filename="{path}"')


def landscape_z(x, y):
    """the Landscape's own height (its collision - the material's change is not in it), Unreal cm"""
    p = ue((x, y, 0))
    hit = unreal.SystemLibrary.line_trace_single(gw(), unreal.Vector(p.x, p.y, p.z + 50000), unreal.Vector(p.x, p.y, p.z - 50000),
                                                 unreal.TraceTypeQuery.TRACE_TYPE_QUERY1, False, [], unreal.DrawDebugTrace.NONE, True)
    if not hit: return None
    t = hit.to_tuple()
    actor = t[9] if len(t) > 9 else None
    return t[4].z, (actor.get_class().get_name() if actor else "-")


def level():
    if not LES().load_level(JOB["map"]): raise RuntimeError("load_level failed: " + JOB["map"])
    for c in ("t.IdleWhenNotForeground 0", "r.VSync 0"): unreal.SystemLibrary.execute_console_command(None, c)
    LES().editor_set_viewport_realtime(True)
    unreal.EditorLevelLibrary.get_editor_world().get_world_settings().set_editor_property("default_game_mode", unreal.HrotDpsGameMode.static_class())
    LES().editor_request_begin_play()
    S.update(phase="join", t=time.time() + 8)


def join():
    if gw() is None: raise RuntimeError("PIE did not start")
    w = unreal.HrotDpsWorld.for_world(gw())
    if not w.start(int(JOB["domain"]), JOB["partition"]): raise RuntimeError("DPS start failed")
    open(JOB["ready"], "w").write("ready")
    S.update(w=w, phase="wait_go", t=time.time() + 1)
    log("joined; ready")


def measure():
    w = S["w"]; g = w.ground()
    log(f"ground: {g.patch_count()} patches, {g.crater_count()} craters, {g.texels_written()} texels written")
    R.update(patches=g.patch_count(), craters=g.crater_count(), texels=g.texels_written())
    for p in JOB.get("probes", []):
        cs = g.sample_at(p["x"], p["y"]); lz = landscape_z(p["x"], p["y"])
        o = {"name": p["name"], "x": p["x"], "y": p["y"], "changeM": round(cs.x, 3), "soil": round(cs.y, 3)}
        if lz:
            o["landscapeZm"] = round(w.unreal_to_enu_m(unreal.Vector(0, 0, lz[0])).z, 3); o["drawnZm"] = round(o["landscapeZm"] + cs.x, 3); o["hit"] = lz[1]
        R["probes"].append(o); log(json.dumps(o))
    for i in w.entity_ids():
        a = w.actor_of(i)
        if not a: continue
        loc = a.get_actor_location(); e = w.unreal_to_enu_m(loc)
        cs = g.sample_at(e.x, e.y); lz = landscape_z(e.x, e.y)
        o = {"id": i, "actor": a.get_name(), "x": round(e.x, 2), "y": round(e.y, 2), "actorZm": round(e.z, 3), "changeM": round(cs.x, 3), "soil": round(cs.y, 3)}
        if lz: o["drawnGroundZm"] = round(w.unreal_to_enu_m(unreal.Vector(0, 0, lz[0])).z + cs.x, 3); o["hit"] = lz[1]
        R["entities"].append(o); log(json.dumps(o))


def expand_holes():
    """CE-11113: a "holes" act becomes one act per drawn vehicle hole (UHrotDpsHitMarks.hole_poses: point, normal pairs, world cm)"""
    hm = unreal.HrotDpsHitMarks.get_hit_marks(gw()); out = []
    for i in (hm.marked_ids() if hm else []): log("marks on %d: %s" % (i, hm.describe(i)[:300]))
    for act in JOB.get("acts", []):
        if not act.get("holes"): out.append(act); continue
        n, d = 0, float(act.get("dist", 1.5)) * 100.0
        for i in (hm.marked_ids() if hm else []):
            ps = hm.hole_poses(i)
            for k in range(0, len(ps), 2):
                if n >= int(act.get("max", 8)): break
                p, nn = ps[k], ps[k + 1]
                eye = unreal.Vector(p.x + nn.x * d, p.y + nn.y * d, p.z + nn.z * d + 30.0)
                out.append({"name": "%s_%d_%d" % (act["name"], i, k // 2), "ueEye": eye, "ueLook": p}); n += 1
                log("hole view %s_%d_%d: entity %d %s" % (act["name"], i, k // 2, i, hm.describe(i)[:160]))
    JOB["acts"] = out
    expand_wall_marks()
    expand_craters()


def expand_craters():
    """U-21 (2026-12-15): a "craters" act becomes views of the crater bowls drawn (actors with an HrotCraterBowl component), each from "dist" m
    out and "up" m above, looking into the bowl; the largest first"""
    bowls = []
    for a in unreal.GameplayStatics.get_all_actors_of_class(gw(), unreal.Actor):
        c = a.get_editor_property("root_component")
        if c and c.get_name().startswith("HrotCraterBowl"):
            o, ext = a.get_actor_bounds(False)[0], a.get_actor_bounds(False)[1]
            bowls.append((max(ext.x, ext.y), a.get_actor_location()))
    log("crater bowls drawn: %d" % len(bowls)); R["craterBowls"] = len(bowls)
    bowls.sort(key=lambda b: -b[0])
    out = []
    for act in JOB["acts"]:
        if not act.get("craters"): out.append(act); continue
        for k, (r, p) in enumerate(bowls[:int(act.get("max", 4))]):
            d = max(float(act.get("dist", 2.5)) * 100.0, r * 2.2); up = max(float(act.get("up", 1.6)) * 100.0, r * 1.2)
            out.append({"name": "%s_%d" % (act["name"], k), "ueEye": unreal.Vector(p.x - d * 0.7, p.y - d * 0.7, p.z + up), "ueLook": p})
            log("crater view %s_%d: radius %.0f cm at %s" % (act["name"], k, r, p))
    JOB["acts"] = out


def expand_wall_marks():
    """U-26: a "wallMarks" act becomes views of the wall marks shown (HrotDpsWorld.wall_mark_poses: point, normal pairs, world cm) - first the
    busiest patch of wall from "far" m, then the newest marks from "dist" m"""
    w = S["w"]; ps = w.wall_mark_poses(); marks = [(ps[k], ps[k + 1]) for k in range(0, len(ps), 2)]
    log("wall marks shown: %d" % len(marks)); R["wallMarks"] = len(marks)
    out = []
    for act in JOB["acts"]:
        if not act.get("wallMarks"): out.append(act); continue
        if not marks: log("no wall marks to frame"); continue
        def view(name, p, nn, d):
            eye = unreal.Vector(p.x + nn.x * d, p.y + nn.y * d, p.z + nn.z * d + 0.15 * d)
            out.append({"name": name, "ueEye": eye, "ueLook": p}); log("wall view %s at %s" % (name, p))
        busiest = max(marks, key=lambda m: sum(1 for o in marks if (o[0] - m[0]).length() < 500.0))
        view(act["name"] + "_wall", busiest[0], busiest[1], float(act.get("far", 7)) * 100.0)
        for k, (p, nn) in enumerate(reversed(marks[-int(act.get("max", 3)):])):
            view("%s_%d" % (act["name"], k), p, nn, float(act.get("dist", 1.5)) * 100.0)
    JOB["acts"] = out


def aim(act):
    if "ueEye" in act:   # world cm already (a hole view)
        e, l = act["ueEye"], act["ueLook"]
        rot = unreal.MathLibrary.find_look_at_rotation(e, l)
        unreal.GameplayStatics.get_player_pawn(gw(), 0).place_at_rotator(e, rot, 50.0); return
    if act.get("atEntity") is not None:   # the camera "eye" metres off the entity's actor (east, north, up), looking at it
        w = S["w"]; act_ = w.actor_of(int(act["atEntity"]))
        if act_:
            c = w.unreal_to_enu_m(act_.get_actor_location()); off = act.get("eye", [-4, -4, 2])
            act = dict(act, eye=[c.x + off[0], c.y + off[1], c.z + off[2]], look=[c.x, c.y, c.z - 0.3])
            log("%s: at entity %s (%.1f, %.1f, %.2f)" % (act["name"], act["atEntity"], c.x, c.y, c.z))
    e, l = list(act["eye"]), list(act["look"])
    if act.get("aboveGround"):   # z given above the ground at that x, y (a terrain whose heights we do not know by heart)
        for p in (e, l):
            g = landscape_z(p[0], p[1])
            if g: p[2] += S["w"].unreal_to_enu_m(unreal.Vector(0, 0, g[0])).z
    dx, dy, dz = l[0] - e[0], l[1] - e[1], l[2] - e[2]
    yaw = math.degrees(math.atan2(-dy, dx)); pitch = math.degrees(math.atan2(dz, math.hypot(dx, dy)))
    cam = unreal.GameplayStatics.get_player_pawn(gw(), 0)
    cam.place_at_rotator(ue(e), unreal.Rotator(0, pitch, yaw), 70.0)


def run():
    ph, now = S["phase"], time.time()
    if ph == "wait_go":
        if not os.path.exists(JOB["go"]): return
        S.update(phase="settle", t=now + float(JOB.get("settle", 20)))
    elif ph == "settle":
        measure(); expand_holes(); S.update(phase="act", i=0, t=now + 0.5)
    elif ph == "act":
        acts = JOB.get("acts", [])
        if S["i"] >= len(acts): S.update(phase="end", t=now + 3); return
        if acts[S["i"]].get("fell"):   # U-27: fell the tree nearest [x, y] (HROT m) along yaw (rad, ENU) as if HROT had sent it, fresh
            f = acts[S["i"]]["fell"]; tr = unreal.HrotDpsWorld.for_world(gw()).trees()
            log(f"fell at {f}: {tr.test_fell(f[0], f[1], f[2], True)} ({tr.tree_instance_count()} tree instances)")
        for c in acts[S["i"]].get("cvars", []):   # console variables set before this act's picture (they stay set for later acts)
            unreal.SystemLibrary.execute_console_command(gw(), c); log(f"{acts[S['i']]['name']}: {c}")
        aim(acts[S["i"]]); S.update(phase="act_shot", t=now + float(acts[S["i"]].get("wait", 2.5)))   # "wait": s for textures to stream in
        if acts[S["i"]].get("frameSec"):   # U-29: frame time at this camera - frames counted for frameSec s after the wait, then the picture
            t0 = S["t"]; S["fr"] = {"t0": t0, "n": 0, "max": 0.0, "sum": 0.0}; S["t"] = t0 + float(acts[S["i"]]["frameSec"])
    elif ph == "act_shot":
        a = JOB["acts"][S["i"]]
        if a.get("onTracer"):   # U-25: hold the shot until the client draws a tracer streak (or the act's "timeout" s pass)
            S.setdefault("tr_since", now)
            w = unreal.HrotDpsWorld.for_world(gw())
            if (not w or w.get_editor_property("tracers_this_frame") == 0) and now - S["tr_since"] < float(a.get("timeout", 60)): return
            log(f"{a['name']}: {'a tracer on screen' if w and w.get_editor_property('tracers_this_frame') else 'no tracer before the timeout'}"
                f" ({w.get_editor_property('tracer_rounds_seen') if w else 0} tracer rounds so far)")
            S.pop("tr_since", None)
        fr = S.pop("fr", None)
        if fr and fr["n"]:
            log("%s: frames %d, mean %.1f ms, worst %.1f ms" % (a["name"], fr["n"], fr["sum"] / fr["n"] * 1000.0, fr["max"] * 1000.0))
        shot(a["name"]); S.update(phase="act", i=S["i"] + 1, t=now + float(a.get("next", 1.5)))   # "next": s before the next act
    elif ph == "end":
        finish("done")


def tick(dt):
    fr = S.get("fr")
    if fr and time.time() >= fr["t0"]: fr["n"] += 1; fr["sum"] += dt; fr["max"] = max(fr["max"], dt)
    if S["busy"]: return
    S["busy"] = True
    try:
        if time.time() < S.get("t", 0): return
        ph = S["phase"]
        if ph != S.get("logged"): S["logged"] = ph; log(f"phase {ph}")
        if ph == "level": level()
        elif ph == "join": join()
        else: run()
        if time.time() - T0 > 900: finish("timeout")
    except Exception:
        log(traceback.format_exc()); finish("exception")
    finally:
        S["busy"] = False


S["handle"] = unreal.register_slate_post_tick_callback(tick)
unreal.EditorPythonScripting.set_keep_python_script_alive(True)
