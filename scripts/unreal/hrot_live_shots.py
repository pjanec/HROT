"""hrot_live_shots.py - CE-4651 (U-19h): pictures of the LIVE client for a check a person reads (civilians up close, a street from above).

    HROT_SHOTS_JOB = { "domain", "partition", "map", "ready", "go", "out" (result json), "shots" (a folder, never in git),
                       "people": [ids], "settle" (seconds after go, default 30) }

The editor plays (PIE, AHrotDpsGameMode) the live station's map and joins; once "go" exists and `settle` seconds pass, for each person id:
a picture from 4.5 m in front at chest height (the whole body in frame) (the body as drawn: tilt, pose, a held weapon) and one from 25 m above (the street around him:
roads, cars). Bodies are forced to LOD 0 for the pictures (a far LOD collapses bones). The pictures are for the user (SendUserFile).
"""
import json, math, os, time, traceback
import unreal

JOB = json.load(open(os.environ["HROT_SHOTS_JOB"], encoding="utf-8-sig"))
R = {"log": [], "shots": []}
S = {"handle": None, "phase": "level", "busy": False, "queue": []}
LES = lambda: unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
UES = lambda: unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
T0 = time.time()


def log(m):
    m = f"{time.time() - T0:7.1f}s {m}"; unreal.log_warning(f"[HROT-SHOTS] {m}"); R["log"].append(m)


def finish(why):
    log(f"finish: {why}"); R["why"] = why
    json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
    if S["handle"] is not None: unreal.unregister_slate_post_tick_callback(S["handle"]); S["handle"] = None
    unreal.SystemLibrary.quit_editor()


def gw(): return UES().get_game_world()
def cam(): return unreal.GameplayStatics.get_player_pawn(gw(), 0)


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
    S.update(w=w, phase="wait_go", t=time.time() + 1); log("joined; ready")


def plan():
    w = S["w"]
    for pid in JOB["people"]:
        a = w.actor_of(int(pid))
        if not a: log(f"person {pid}: not drawn"); continue
        for c in a.get_components_by_class(unreal.SkeletalMeshComponent): c.set_forced_lod(1)   # 1 = LOD 0
        p, yaw = a.get_actor_location(), a.get_actor_rotation().yaw
        fwd = unreal.Vector(math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), 0)
        chest = p + unreal.Vector(0, 0, 120)
        S["queue"].append((f"person{pid}_front", chest + fwd * 450, unreal.Rotator(0, -6, yaw + 180), 60.0, w.person_look(int(pid))))
        S["queue"].append((f"person{pid}_side", chest + unreal.Vector(-fwd.y, fwd.x, 0) * 450, unreal.Rotator(0, -6, yaw - 90), 60.0, ""))
        S["queue"].append((f"street_above_{pid}", p + unreal.Vector(-1500, 0, 2500), unreal.Rotator(0, -58, 0), 75.0, ""))
        if JOB.get("wide"):   # U-33: 12 m to the side, 3 m up, level - what stands OVER the subject (a net's canopy, its curtains and poles)
            side = unreal.Vector(-fwd.y, fwd.x, 0)
            S["queue"].append((f"wide_{pid}", p + side * 1200 + unreal.Vector(0, 0, 300), unreal.Rotator(0, 4, yaw - 90), 75.0, ""))


def plan_fixed():
    """U-33: fixed cameras in HROT metres - JOB["fixed"] = [{name, eye: [x, y, z], at: [x, y, z]}] (a net, a roof: what has no person to follow);
    U-42: "after" = not before that many (real) seconds after the go - a crossing pictured as it happens"""
    w = S["w"]
    for v in JOB.get("fixed") or []:
        if v.get("whenLook"):   # U-49: a MOVING subject (a man under a canopy, on a rope) - the first person whose look contains the text; the camera
            # at his place + "offset" (m, world: x east, y north, z up), aimed at him + "aimUp" m, `after` s after his look turned; re-aimed at the shot
            S.setdefault("looks", []).append({"name": v["name"], "look": v["whenLook"], "offset": v.get("offset", [8, -8, 2]), "aimUp": float(v.get("aimUp", 1.0)),
                                              "fov": float(v.get("fov", 60.0)), "after": float(v.get("after", 0.5)), "pid": None, "at": None, "warm": float(v.get("warm", 2.5)),
                                              "nb": S["go_at"] + float(v.get("notBefore", 0))})
            continue
        eye, at = w.enu_m_to_unreal(unreal.Vector(*v["eye"])), w.enu_m_to_unreal(unreal.Vector(*v["at"]))
        if v.get("whenCross"):   # U-42: shot `after` s after person `whenCross` STARTS a crossing (his look turns Cross.*) - a 1-2.5 s climb has no fixed time
            S.setdefault("cross", []).append({"name": v["name"], "eye": eye, "rot": unreal.MathLibrary.find_look_at_rotation(eye, at), "fov": float(v.get("fov", 70.0)),
                                              "pid": int(v["whenCross"]), "after": float(v.get("after", 0.5)), "at": None,
                                              "nb": S["go_at"] + float(v.get("notBefore", 0))})   # U-43: a LATER crossing (aboard again after the first, over the side)
            continue
        S["queue"].append((v["name"], eye, unreal.MathLibrary.find_look_at_rotation(eye, at), float(v.get("fov", 70.0)), "", S["go_at"] + float(v.get("after", 0))))


def shoot_cross():
    """U-42: the crossing shots - the camera waits on its place; the shot is taken `after` s after the person's look turns Cross.*"""
    for c in list(S.get("cross") or []):
        if c["at"] is None:
            if time.time() >= c.get("nb", 0) and "Cross." in (S["w"].person_look(c["pid"]) or ""):
                c["at"] = time.time() + c["after"]; cam().place_at_rotator(c["eye"], c["rot"], c["fov"]); log(f"{c['name']}: person {c['pid']} crossing - shot in {c['after']} s")
            continue
        if time.time() < c["at"] or S.get("pending"): continue
        path = os.path.join(JOB["shots"], c["name"] + ".png").replace("\\", "/")
        if os.path.exists(path): os.remove(path)
        unreal.SystemLibrary.execute_console_command(gw(), f'HighResShot 1 filename="{path}"')
        S["pending"] = (path, time.time()); S["cross"].remove(c); log(f"{c['name']}: shot ({S['w'].person_look(c['pid'])[:80]})")
        return True
    return any(c["at"] is not None for c in S.get("cross") or [])   # only an ARMED crossing shot holds the timed ones back (a waiting one held "aboard" past the get-out)


def shoot_look():
    """U-49: the pose shots - wait for any person whose look contains the text, then picture him from an offset that follows him"""
    w = S["w"]
    for c in list(S.get("looks") or []):
        if c["pid"] is None:
            if time.time() < c["nb"]: continue
            for pid in w.entity_ids():
                if c["look"] in (w.person_look(pid) or ""): c["pid"] = pid; c["at"] = time.time() + c["after"]; log(f"{c['name']}: person {pid} is {c['look']} - shot in {c['after']} s"); break
            continue
        if S.get("pending"): continue
        a = w.actor_of(c["pid"])
        if not a: S["looks"].remove(c); log(f"{c['name']}: person {c['pid']} gone"); continue
        for k in a.get_components_by_class(unreal.SkeletalMeshComponent): k.set_forced_lod(1)
        p = a.get_actor_location(); o = c["offset"]
        eye = p + unreal.Vector(o[0] * 100, -o[1] * 100, o[2] * 100)
        # ⚠ measured 2026-12-22: a person's pose ticks only while he is RENDERED (OnlyTickPoseWhenRendered + URO) - a camera that jumps to him and
        # shoots at once pictures his stale pose (arms down under a canopy). So the camera FOLLOWS him from the trigger and shoots >= 2.5 s later
        cam().place_at_rotator(eye, unreal.MathLibrary.find_look_at_rotation(eye, p + unreal.Vector(0, 0, c["aimUp"] * 100)), c["fov"])
        c.setdefault("since", time.time())
        if time.time() < c["at"] or time.time() < c["since"] + c["warm"]: return True   # one armed shot drives the camera at a time
        path = os.path.join(JOB["shots"], c["name"] + ".png").replace("\\", "/")
        if os.path.exists(path): os.remove(path)
        unreal.SystemLibrary.execute_console_command(gw(), f'HighResShot 1 filename="{path}"')
        S["pending"] = (path, time.time()); S["looks"].remove(c); log(f"{c['name']}: shot ({(w.person_look(c['pid']) or '')[:80]})")
        return True
    return any(c["at"] is not None for c in S.get("looks") or [])


def shoot():
    if S.get("looks") and shoot_look() and not S.get("pending"): return
    if S.get("cross") and shoot_cross() and not S.get("pending"): return
    if S.get("pending"):
        path, t0 = S["pending"]
        if os.path.exists(path) and os.path.getsize(path) > 0: R["shots"].append(path); log(f"shot {os.path.basename(path)}"); S["pending"] = None
        elif time.time() - t0 > 60: log(f"shot timed out {path}"); S["pending"] = None
        return
    if not S["queue"]:
        if S.get("cross") and time.time() - max([S.get("go_at", 0) + 90] + [c.get("nb", 0) + 60 for c in S["cross"]]) < 0: return
        if S.get("looks") and time.time() - (S.get("go_at", 0) + float(JOB.get("lookWait", 120))) < 0: return   # U-49: still waiting for a pose   # U-42: still waiting for a crossing (U-43: a late one 60 s past its notBefore)
        finish("done"); return
    if time.time() < S.get("next", 0): return
    if not S.get("placed"):
        name, at, rot, fov, note = S["queue"][0][:5]
        if len(S["queue"][0]) > 5 and time.time() < S["queue"][0][5] - 3: return   # U-42: its time has not come (placed 3 s ahead)
        cam().place_at_rotator(at, rot, fov)
        if note: log(f"{name}: {note[:120]}")
        if len(S["queue"][0]) > 5: log(f"{name}: at {time.time() - S['go_at']:.1f} s after the go")
        S["placed"] = True; S["next"] = time.time() + 3; return
    name, *_ = S["queue"].pop(0); S["placed"] = False
    path = os.path.join(JOB["shots"], name + ".png").replace("\\", "/")
    if os.path.exists(path): os.remove(path)
    unreal.SystemLibrary.execute_console_command(gw(), f'HighResShot 1 filename="{path}"')
    S["pending"] = (path, time.time())


def run():
    if S["phase"] == "wait_go":
        if os.path.exists(JOB["go"]):
            S.update(phase="settle", until=time.time() + float(JOB.get("settle", 30)), go_at=time.time()); log("go")
            for b in JOB.get("buriedTest") or []:   # U-35: a test volume [x, y, size x, size y, floor z, ceiling z] in HROT metres, beside HROT's own
                S["w"].ground().test_buried(*[float(v) for v in b]); log(f"buried test volume {b}")
    elif S["phase"] == "settle":
        if time.time() > S["until"]: plan(); plan_fixed(); S["phase"] = "shoot"
    elif S["phase"] == "shoot":
        shoot()


def tick(dt):
    if S["busy"]: return
    S["busy"] = True
    try:
        if time.time() < S.get("t", 0): return
        ph = S["phase"]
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
