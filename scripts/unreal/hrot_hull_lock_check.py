"""hrot_hull_lock_check.py - U-19j: V locks the possessed vehicle's view to its nose (yaw AND pitch); the mouse looks off it; V again frees it.

    HROT_HULL_JOB = { "domain", "partition", "map", "out" (result json), "shots" (dir), "ready" (written once joined),
                      "go" (the orchestrator writes it once the scenario plays), "unit" (the vehicle / flyer's id) }

The editor plays (PIE, AHrotDpsGameMode) the live station's map and joins; once "go" exists it possesses the unit and samples, each phase, the
view's yaw / pitch against the drawn hull's (the actor's rotation, Unreal frame): free look 40 deg off; V -> locked (must be ~0 off);
turning with A for 4 s while locked (must stay ~0 off - the view follows the nose); a 20 deg mouse look while locked (20 off); V -> free;
turning again (the view stays, the hull turns away). Pictures at the free look, locked behind, locked at his eyes. Facts only, no verdict.
"""
import json, math, os, time, traceback
import unreal

JOB = json.load(open(os.environ["HROT_HULL_JOB"], encoding="utf-8-sig"))
R = {"log": [], "samples": []}
S = {"handle": None, "phase": "level", "busy": False}
LES = lambda: unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
UES = lambda: unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
T0 = time.time()
UNIT = int(JOB["unit"])


def log(m):
    m = f"{time.time() - T0:7.1f}s {m}"; unreal.log_warning(f"[HROT-HULL] {m}"); R["log"].append(m)


def finish(why):
    log(f"finish: {why}")
    R["why"] = why
    json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
    if S["handle"] is not None: unreal.unregister_slate_post_tick_callback(S["handle"]); S["handle"] = None
    unreal.SystemLibrary.quit_editor()


def gw(): return UES().get_game_world()
def cam(): return unreal.GameplayStatics.get_player_pawn(gw(), 0)
def station(): return unreal.HrotDpsStation.for_world(gw())


def shot(name):
    path = os.path.join(JOB["shots"], name + ".png").replace("\\", "/")
    if os.path.exists(path): os.remove(path)
    unreal.SystemLibrary.execute_console_command(gw(), f'HighResShot 1 filename="{path}"')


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


def off():
    """the view's yaw / pitch minus the drawn hull's, degrees (Unreal frame)"""
    a = S["w"].actor_of(UNIT)
    if not a: return None
    v, h = cam().view_rotation(), a.get_actor_rotation()
    return round((v.yaw - h.yaw + 540.0) % 360.0 - 180.0, 2), round(v.pitch - h.pitch, 2), round(h.yaw, 1), round(h.pitch, 1)


def sample(tag):
    o = off()
    s = {"t": round(time.time() - T0, 1), "tag": tag, "locked": cam().is_hull_locked()}
    if o: s.update(yawOff=o[0], pitchOff=o[1], hullYaw=o[2], hullPitch=o[3])
    R["samples"].append(s); log(json.dumps(s))
    return s


def at(ph, secs, **kw): S.update(phase=ph, t=time.time() + secs, **kw)


def run():
    ph, c, now = S["phase"], cam(), time.time()
    if ph == "wait_go":
        if not os.path.exists(JOB["go"]): return
        c.possess(UNIT); at("possess", 0, until=now + 40)
    elif ph == "possess":
        st = station()
        if st and st.is_playing() and st.played_unit() == UNIT:
            sample("possessed"); S["n"] = 0; at("look40", 0.5)
        elif now > S["until"]: finish(f"possession not granted: {st.slot_state() if st else '-'} {st.slot_reason() if st else ''}")
    elif ph == "look40":   # 40 deg of mouse look, 4 ticks of 10
        c.player_look(10.0, -3.0); S["n"] += 1
        if S["n"] >= 4: at("free_sample", 1.0)
    elif ph == "free_sample":
        sample("free look, 40 deg off"); shot("hull_free"); at("lock", 2.0)
    elif ph == "lock":
        c.player_toggle_hull_lock(); at("locked_sample", 1.0)
    elif ph == "locked_sample":
        sample("V pressed - locked"); shot("hull_locked_behind"); at("turn", 2.0, until=now + 6.0, worst=0.0)
    elif ph == "turn":   # A held + some W: the hull turns, the view must follow
        c.player_move(0.6, 1.0)
        o = off()
        if o: S["worst"] = max(S["worst"], abs(o[0]), abs(o[1]))
        if now > S["until"]:
            c.player_move(0.0, 0.0); s = sample("locked, after 4 s turning"); s["worstOffWhileTurning"] = round(S["worst"], 2)
            log(f"worst view-off-the-nose while turning: {S['worst']:.2f} deg"); at("eyes", 1.0)
    elif ph == "eyes":
        c.set_player_distance(0.0); at("eyes_shot", 1.5)
    elif ph == "eyes_shot":
        sample("locked, at his eyes"); shot("hull_locked_eyes"); c.set_player_distance(24.0); S["n"] = 0; at("look20", 1.0)
    elif ph == "look20":
        c.player_look(10.0, 0.0); S["n"] += 1
        if S["n"] >= 2: at("look20_sample", 1.0)
    elif ph == "look20_sample":
        sample("locked, 20 deg mouse look off the nose"); at("unlock", 0.5)
    elif ph == "unlock":
        c.player_toggle_hull_lock(); at("unlocked_sample", 1.0)
    elif ph == "unlocked_sample":
        sample("V again - free"); at("turn_free", 0.5, until=now + 5.0)
    elif ph == "turn_free":
        c.player_move(0.6, 1.0)
        if now > S["until"]: c.player_move(0.0, 0.0); sample("free, after 4 s turning"); at("end", 2.0)
    elif ph == "end":
        c.let_go(); finish("done")


def tick(dt):
    if S["busy"]: return
    S["busy"] = True
    try:
        if time.time() < S.get("t", 0): return
        ph = S["phase"]
        if ph != S.get("logged"): S["logged"] = ph; log(f"phase {ph}")
        if ph == "level": level()
        elif ph == "join": join()
        else: run()
        if time.time() - T0 > 600: finish("timeout")
    except Exception:
        log(traceback.format_exc()); finish("exception")
    finally:
        S["busy"] = False


S["handle"] = unreal.register_slate_post_tick_callback(tick)
unreal.EditorPythonScripting.set_keep_python_script_alive(True)
