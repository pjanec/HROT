"""hrot_clip_turn.py - U-42 (CE-12031): turn a clip's whole body about the vertical by its ROOT track (a Mixamo clip authored facing away).

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      HROT_CLIP_TURN = { "clips": [asset paths], "bone": "root", "yaw": 180, "out" }

📐 measured (user: "his back facing the ladder"): Mixamo's "Climbing Ladder" retargeted onto the US soldier has its root at yaw -177 at t = 0, every other
clip (Climbing To Top, the swims, Neutral Idle, Driving, Lyra's rifle idle) 3..30 - the clip itself turns the man away from the rungs. The root key of
every frame is pre-rotated by `yaw` about the vertical (positions turned with it), so the clip faces like the others; run ONCE per clip (it is not
idempotent - the result logs the root yaw before and after).
"""
import json, os, traceback
import unreal

JOB = json.load(open(os.environ["HROT_CLIP_TURN"], encoding="utf-8"))
R = {"log": []}
AL = unreal.AnimationLibrary


def log(m):
    unreal.log_warning(f"[HROT-TURN] {m}"); R["log"].append(m)


def turn(path, bone, yaw):
    a = unreal.load_asset(path)
    if a is None: raise RuntimeError("no clip " + path)
    n = AL.get_num_frames(a)
    q = unreal.Quat(); q = unreal.Rotator(roll=0, pitch=0, yaw=yaw).quaternion()
    before = AL.get_bone_pose_for_frame(a, bone, 0, False).rotation.rotator().yaw
    pos, rot, scl = [], [], []
    for f in range(n + 1):
        t = AL.get_bone_pose_for_frame(a, bone, f, False)
        pos.append(q.rotate_vector(t.translation)); rot.append(q * t.rotation); scl.append(t.scale3d)
    ctrl = a.get_editor_property("controller") if hasattr(a, "get_editor_property") else None
    ctrl = ctrl or a.controller
    ctrl.set_bone_track_keys(unreal.Name(bone), pos, rot, scl, True)
    after = AL.get_bone_pose_for_frame(a, bone, 0, False).rotation.rotator().yaw
    ok = unreal.EditorAssetLibrary.save_loaded_asset(a, False)
    log(f"{path}: {n + 1} keys, root yaw {before:.0f} -> {after:.0f}, saved {ok}")


try:
    for c in JOB["clips"]: turn(c, JOB.get("bone", "root"), float(JOB.get("yaw", 180)))
    R["ok"] = True
except Exception:
    R["ok"] = False; R["why"] = traceback.format_exc()
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
