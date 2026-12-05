"""hrot_marksmanship_check.py - CE-11089 (gateway T-091, DD-039): marksmanship LIVE in the Unreal client - the target faces, pop-ups and holes.

    HROT_MK_JOB = { "domain", "partition", "map", "out", "ready", "go", "shots", "seconds", "every" }
    the go file (written by the run script once HROT plays): { "targets": [ids], "shooter": id, "device": the rifle device's id,
                                                                     "aims": [[target id, face centre z (m), rounds], ...] }

The editor plays (PIE, AHrotDpsGameMode) the live station's map and joins; once "go" exists: with a shooter it possesses him (a playable unit) and,
as HROT's own mk-face-zones rows do, views through his RIFLE DEVICE, presses MODE (single) and per aim turns the look at the face centre (from the
device view's own position, HROT's frame) and presses TRIGGER - the holes are made the real way, by the player; then it lets go and the free camera stands 2.5 m in front of the first target, looking at its face, and every `every` seconds for
`seconds` logs what the client holds for each target (UHrotDpsWorld.Describe + UHrotDpsTargets.Describe) and takes a screenshot.
"""
import json, math, os, time, traceback
import unreal

JOB = json.load(open(os.environ["HROT_MK_JOB"], encoding="utf-8-sig"))
R = {"log": [], "samples": []}
S = {"handle": None, "phase": "level", "busy": False}
LES = lambda: unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
UES = lambda: unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
T0 = time.time()


def log(m):
    m = f"{time.time() - T0:7.1f}s {m}"; unreal.log_warning(f"[HROT-MK] {m}"); R["log"].append(m)


def finish(why):
    log(f"finish: {why}")
    R["why"] = why
    json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
    if S["handle"] is not None: unreal.unregister_slate_post_tick_callback(S["handle"]); S["handle"] = None
    unreal.SystemLibrary.quit_editor()


def gw(): return UES().get_game_world()
def cam(): return unreal.GameplayStatics.get_player_pawn(gw(), 0)
def cmd(c): unreal.SystemLibrary.execute_console_command(gw(), c)


def targets_text(w, ids):
    out = {}
    for i in ids:
        t = {"world": w.describe(i)}
        try:
            mk = unreal.HrotDpsTargets.get_targets(gw())
            if mk: t["targets"] = mk.describe(i)
        except Exception as e: t["targets"] = str(e)
        out[str(i)] = t
    return out


def shot(tag):
    d = JOB["shots"]; os.makedirs(d, exist_ok=True)
    f = os.path.join(d, f"{S.get('n', 0):02d}-{tag}.png"); S["n"] = S.get("n", 0) + 1
    cmd(f'HighResShot 1280x720 filename="{f}"')
    log(f"shot {tag} -> {f}")


def place(w, tid):
    r = w.pose_now(tid)   # UE python: a bool UFUNCTION with out params returns its outs (None when false)
    if not r: return False
    p, q, dom = r
    fwd = q.rotate_vector(unreal.Vector(1, 0, 0)); fwd.z = 0
    n = math.hypot(fwd.x, fwd.y) or 1.0; fx, fy = fwd.x / n, fwd.y / n
    # HROT's face: front = the prop's +X; stand 2.5 m out along it, 0.6 m to the side, eye 1.3 m up; look back at the face
    eye = unreal.Vector(p.x + fx * 2.5 - fy * 0.6, p.y + fy * 2.5 + fx * 0.6, p.z + 1.3)
    look = unreal.Vector(p.x - eye.x, p.y - eye.y, p.z + 1.1 - eye.z)
    at = w.enu_m_to_unreal(eye)
    yaw = math.degrees(math.atan2(-look.y, look.x))   # ENU -> Unreal: y flips
    pitch = math.degrees(math.atan2(look.z, math.hypot(look.x, look.y)))
    cam().place_at_rotator(at, unreal.Rotator(0, pitch, yaw), 60.0)
    return True


def tick(dt):
    if S["busy"]: return
    S["busy"] = True
    try:
        now = time.time()
        if now < S.get("t", 0): return
        ph = S["phase"]
        if ph != S.get("logged"): S["logged"] = ph; log(f"phase {ph}")
        if ph == "level":
            if not LES().load_level(JOB["map"]): raise RuntimeError("load_level failed: " + JOB["map"])
            for c in ("t.IdleWhenNotForeground 0", "r.VSync 0"): unreal.SystemLibrary.execute_console_command(None, c)
            LES().editor_set_viewport_realtime(True)
            unreal.EditorLevelLibrary.get_editor_world().get_world_settings().set_editor_property("default_game_mode", unreal.HrotDpsGameMode.static_class())
            LES().editor_request_begin_play(); S.update(phase="join", t=now + 8)
        elif ph == "join":
            w = unreal.HrotDpsWorld.for_world(gw())
            if not w.start(int(JOB["domain"]), JOB["partition"]): raise RuntimeError("DPS start failed")
            open(JOB["ready"], "w").write("ready"); S.update(w=w, phase="wait_go"); log("joined; ready")
        elif ph == "wait_go":
            if not os.path.exists(JOB["go"]): return
            try: go = json.load(open(JOB["go"], encoding="utf-8-sig"))
            except Exception: return   # still being written
            log(f"go {go}")
            if go.get("shooter"):
                cam().possess(int(go["shooter"])); S.update(go=go, phase="possess", until=now + 30)
            else: S.update(go=go, phase="watch", start=now, next=now + 4)
        elif ph == "possess":
            st = unreal.HrotDpsStation.for_world(gw())
            if st.is_playing() and st.played_unit() == int(S["go"]["shooter"]):
                cam().set_player_distance(0.0); log(f"possessed; devices {list(st.device_ids())}"); S.update(phase="device", tries=0, t=now + 2)
            elif now > S["until"]: log(f"possession not granted: {st.slot_state()} {st.slot_reason()}"); S.update(phase="watch", start=now, next=now + 4)
        elif ph == "device":
            st = unreal.HrotDpsStation.for_world(gw()); dev = int(S["go"].get("device") or 0)
            if st.viewed_device() != dev and S["tries"] < 6:
                cam().player_next_device(1); S["tries"] += 1; S["t"] = now + 1.0; return
            els = {e.split(":")[2]: (int(e.split(":")[0]), int(e.split(":")[1])) for e in st.device_elements(st.viewed_device())}
            log(f"through device {st.viewed_device()} (wanted {dev}); elements {list(els)}")
            S.update(els=els)
            if "MODE" in els: cam().player_press_device(*els["MODE"]); log("pressed MODE")
            S.update(phase="fire", aims=list(S["go"].get("aims", [])), shot_n=0, t=now + 1.5)
        elif ph == "fire":
            if not S["aims"]:
                shot("shooter-view"); cam().let_go(); S.update(phase="watch", start=now, next=now + 3, t=now + 2); return
            tid, cz, rounds = S["aims"][0]
            w = unreal.HrotDpsWorld.for_world(gw())
            r = w.pose_now(int(tid))
            if not r: log(f"no pose for {tid}"); S["aims"].pop(0); return
            p, q, dom = r
            eye = w.unreal_to_enu_m(cam().camera_transform().translation)
            dx, dy, dz = p.x - eye.x, p.y - eye.y, p.z + float(cz) - eye.z
            yaw, pitch = math.degrees(math.atan2(dy, dx)), math.degrees(math.atan2(dz, math.hypot(dx, dy)))
            cam().player_set_look(yaw, pitch)
            if not S.get("aimed"): S["aimed"] = True; S["t"] = now + 0.8; return   # the view answers a tick late
            if "TRIGGER" not in S.get("els", {}): log("the device has no TRIGGER - nothing fired"); S["aims"] = []; return
            cam().player_press_device(*S["els"]["TRIGGER"])
            if S["shot_n"] == 0: log(f"firing {rounds} at {tid}: yaw {yaw:.2f} pitch {pitch:.2f} from {eye.x:.1f},{eye.y:.1f},{eye.z:.2f}")
            S["shot_n"] += 1; S["t"] = now + 1.2
            if S["shot_n"] >= int(rounds): S["aims"].pop(0); S["shot_n"] = 0; S["aimed"] = False; S["t"] = now + 1.5
        elif ph == "watch":
            S["w"] = unreal.HrotDpsWorld.for_world(gw())   # fresh every tick: a stale world reference throws (measured 2026-12-01)
            w, ids = S["w"], [i for i in S["go"].get("targets", []) if i]
            if ids: place(w, int(ids[0]))
            if now >= S["next"]:
                S["next"] = now + float(JOB.get("every", 5))
                s = {"t": round(now - S["start"], 1), "sim": round(w.sim_now(), 2), "targets": targets_text(w, ids)}
                R["samples"].append(s); log(json.dumps(s)[:900]); shot(f"t{int(now - S['start']):03d}")
            if now - S["start"] > float(JOB.get("seconds", 60)): finish("done")
        if now - T0 > 900: finish("timeout")
    except Exception:
        log(traceback.format_exc()); finish("exception")
    finally:
        S["busy"] = False


S["handle"] = unreal.register_slate_post_tick_callback(tick)
unreal.EditorPythonScripting.set_keep_python_script_alive(True)
