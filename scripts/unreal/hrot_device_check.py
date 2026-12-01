"""hrot_device_check.py - CE-11079: the devices on DPS (gateway DD-037) LIVE in the Unreal client - look through each device, press its elements,
see its HUD, the sensor switch and the laser.

    HROT_DEVICE_JOB = { "domain", "partition", "map", "out" (result json), "ready" (a file written once joined),
                        "go" (a file the orchestrator writes once the scenario plays - JSON, may carry "soldier" / "target"), "soldier" (id), "target" (id, optional),
                        "shots" (a folder for the screenshots) }

The editor plays (PIE, AHrotDpsGameMode) the live station's map; the client joins; once "go" exists it possesses the soldier, waits for his
DeviceList, then for EACH device: B (the next device), waits for its DeviceView and DeviceHud, a screenshot, then presses its elements by NAME
(SENSOR, POWER, LASE ...; whichever the type's element table offers) with a screenshot after each, and B back to the eye at the end.
Facts come from the client's log lines ("devices:", "view through device", "HROT device", "lasers on:", "[HROT-DEV]") and this script's
samples; no verdict is computed here - the run is a measurement for a note.
"""
import glob, json, math, os, shutil, time, traceback
import unreal

JOB = json.load(open(os.environ["HROT_DEVICE_JOB"], encoding="utf-8-sig"))
R = {"log": [], "samples": [], "shots": []}
S = {"handle": None, "phase": "level", "busy": False}
LES = lambda: unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
UES = lambda: unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem)
T0 = time.time()
# the elements pressed, in this order, when the bound device's type has them (HROT's names; the rest are left alone)
PRESS_ORDER = ["POWER", "SENSOR", "LASE", "SENSOR"]


def log(m):
    m = f"{time.time() - T0:7.1f}s {m}"; unreal.log_warning(f"[HROT-DEVCHECK] {m}"); R["log"].append(m)


def finish(why):
    log(f"finish: {why}")
    R["why"] = why
    json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
    if S["handle"] is not None: unreal.unregister_slate_post_tick_callback(S["handle"]); S["handle"] = None
    unreal.SystemLibrary.quit_editor()


def gw(): return UES().get_game_world()
def cam(): return unreal.GameplayStatics.get_player_pawn(gw(), 0)
def station(): return unreal.HrotDpsStation.for_world(gw())
def cmd(c): unreal.SystemLibrary.execute_console_command(gw(), c)


def level():
    if not LES().load_level(JOB["map"]): raise RuntimeError("load_level failed: " + JOB["map"])
    for c in ("t.IdleWhenNotForeground 0", "r.VSync 0"): unreal.SystemLibrary.execute_console_command(None, c)
    LES().editor_set_viewport_realtime(True)
    unreal.EditorLevelLibrary.get_editor_world().get_world_settings().set_editor_property("default_game_mode", unreal.HrotDpsGameMode.static_class())
    LES().editor_request_begin_play()
    S.update(phase="join", t=time.time() + 8)


def join():
    g = gw()
    if g is None: raise RuntimeError("PIE did not start")
    w = unreal.HrotDpsWorld.for_world(g)
    if not w.start(int(JOB["domain"]), JOB["partition"]): raise RuntimeError("DPS start failed")
    open(JOB["ready"], "w").write("ready")
    S.update(w=w, phase="wait_go", t=time.time() + 1)
    log("joined; ready")


def sample(tag):
    st = station()
    s = {"t": round(time.time() - T0, 1), "tag": tag, "slot": st.slot_state(), "played": st.played_unit(), "devices": list(st.device_ids()),
         "viewed": st.viewed_device(), "view": st.has_device_view(), "hud": st.device_hud_primitives(), "zones": st.device_hud_zones(),
         "sensor": st.device_sensor(), "lasers": st.laser_count()}
    R["samples"].append(s); log(json.dumps(s))
    return s


def shot(tag):
    """a screenshot WITH the HUD (Shot showui), copied out of Saved/Screenshots under a tag name"""
    S["shot_tag"] = tag; S["shot_before"] = set(glob.glob(os.path.join(unreal.Paths.project_saved_dir(), "Screenshots", "**", "*.png"), recursive=True))
    cmd("Shot showui")


def collect_shot():
    tag = S.pop("shot_tag", None)
    if not tag: return
    now = set(glob.glob(os.path.join(unreal.Paths.project_saved_dir(), "Screenshots", "**", "*.png"), recursive=True))
    new = sorted(now - S.get("shot_before", set()), key=os.path.getmtime)
    if not new: log(f"shot {tag}: no file"); return
    os.makedirs(JOB["shots"], exist_ok=True)
    dst = os.path.join(JOB["shots"], f"{len(R['shots']):02d}-{tag}.png")
    shutil.copy(new[-1], dst); R["shots"].append(dst); log(f"shot {tag} -> {dst}")


def look_at(eid):
    """turn the look toward an entity (a few degrees per tick: the view answers a tick late); a job's "look" [yaw, pitch] (HROT's frame,
    degrees CCW from east / up) sets it directly instead"""
    if JOB.get("look"):
        cam().player_set_look(float(JOB["look"][0]), float(JOB["look"][1])); return 0.0
    w = unreal.HrotDpsWorld.for_world(gw()); a = w.actor_of(eid) if w else None; c = cam()
    if not a or not c: return 999.0
    d = a.get_actor_location() + unreal.Vector(0, 0, 120) - c.get_actor_location()
    rot = c.view_rotation()
    dy = (math.degrees(math.atan2(d.y, d.x)) - rot.yaw + 540.0) % 360.0 - 180.0
    dp = math.degrees(math.atan2(d.z, math.hypot(d.x, d.y))) - rot.pitch
    c.player_look(max(-8.0, min(8.0, dy * 0.3)), max(-5.0, min(5.0, dp * 0.3)))
    return abs(dy) + abs(dp)


def elements(dev):
    """[(kind, index, name)] of the device's type"""
    out = []
    for e in station().device_elements(dev):
        k, i, n = e.split(":", 2); out.append((int(k), int(i), n))
    return out


def run():
    ph = S["phase"]; st = station(); now = time.time()
    collect_shot()
    if ph == "wait_go":
        if not os.path.exists(JOB["go"]): return
        try: go = json.load(open(JOB["go"], encoding="utf-8-sig"))   # the orchestrator names the ids once HROT has them
        except Exception: return   # still being written: the next tick
        JOB.update({k: v for k, v in go.items() if v})
        if not JOB.get("soldier"): return
        log(f"go; soldier {JOB.get('soldier')} target {JOB.get('target')}; offers {list(st.offer_ids())}")
        cam().possess(int(JOB["soldier"]))
        S.update(phase="possess", until=now + 30)
    elif ph == "possess":
        if st.is_playing() and st.played_unit() == int(JOB["soldier"]):
            sample("possessed"); cam().set_player_distance(0.0)
            S.update(phase="devices", until=now + 20)
        elif now > S["until"]: finish(f"possession not granted: {st.slot_state()} {st.slot_reason()}")
    elif ph == "devices":
        if JOB.get("target"): look_at(int(JOB["target"]))
        if len(st.device_ids()) > 0 and now > S["until"] - 15:
            sample("device list"); cmd("hrot.dev.state"); shot("eye")
            S.update(phase="next", queue=list(st.device_ids()), t=now + 1.5)
        elif now > S["until"]: sample("no devices"); finish("no DeviceList for the seat")
    elif ph == "next":
        if not S["queue"]:
            cam().player_next_device(1)   # the last device -> the eye
            S.update(phase="eye_again", t=now + 2); return
        dev = S["queue"].pop(0)
        cam().player_next_device(1)
        S.update(phase="bound", dev=dev, until=now + 10, presses=[], t=now + 0.5)
    elif ph == "bound":
        if JOB.get("target"): look_at(int(JOB["target"]))
        if st.viewed_device() == S["dev"] and st.has_device_view() and st.device_hud_primitives() > 0:
            sample(f"through {S['dev']}"); cmd("hrot.dev.state"); shot(f"dev{S['dev']}")
            els = elements(S["dev"]); log(f"device {S['dev']} elements {els}")
            todo = []
            for name in PRESS_ORDER:
                for k, i, n in els:
                    if n.upper() == name and k != 2: todo.append((k, i, n)); break
            S.update(phase="press", todo=todo, t=now + 1.5)
        elif now > S["until"]:
            sample(f"device {S['dev']} not bound"); S.update(phase="next", t=now + 0.5)
    elif ph == "press":
        if JOB.get("target"): look_at(int(JOB["target"]))
        if not S["todo"]:
            S.update(phase="next", t=now + 0.5); return
        k, i, n = S["todo"].pop(0)
        cam().player_press_device(k, i)
        log(f"device {S['dev']}: press {n} (kind {k}, element {i})")
        S.update(phase="after_press", name=n, t=now + (4.0 if n.upper() == "LASE" else 2.5))
    elif ph == "after_press":
        sample(f"after {S['name']}"); cmd("hrot.dev.state"); shot(f"dev{S['dev']}-{S['name'].lower()}")
        S.update(phase="press", t=now + 1.5)
    elif ph == "eye_again":
        sample("the eye again"); shot("eye-again")
        S.update(phase="done", t=now + 2)
    elif ph == "done":
        finish("done")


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
