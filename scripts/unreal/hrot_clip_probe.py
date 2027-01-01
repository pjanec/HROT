"""hrot_clip_probe.py - U-90: every body's COPY of a clip, measured on its own skeleton - no HROT, no level (a commandlet run).

    HROT_CLIP_PROBE = {"clips": ["RTG_Civilian_Walking_mixamo_com", ...], "folders": [...] (default: every /Game/Hrot/People/Anims*),
                       "times": [0.0, 0.25, 0.5, 0.75] (fractions of the clip), "out": <json>}
    UnrealEditor-Cmd <project> -run=pythonscript -script=scripts/unreal/hrot_clip_probe.py -nullrhi -unattended

Per (folder, clip, time): the hands' height against the neck and their spread (a T-pose: both at the neck, 1.2 m+ apart - the live pose
check's rule, U-90), the trunk's tilt from vertical (pelvis -> head) and the lowest foot's height. ⚠ component space of the clip's own
skeleton - the same numbers the live check reads off the drawn leader, minus the actor.
"""
import json, math, os, traceback
import unreal

JOB = json.load(open(os.environ["HROT_CLIP_PROBE"], encoding="utf-8-sig"))
AP = unreal.AnimPoseExtensions
EAL = unreal.EditorAssetLibrary
R = {"rows": []}
PICK = {"pelvis": ("pelvis", "Hips"), "head": ("head", "Head"), "neck": ("neck_01", "Neck"), "hand_l": ("hand_l", "LeftHand"),
        "hand_r": ("hand_r", "RightHand"), "foot_l": ("foot_l", "LeftFoot"), "foot_r": ("foot_r", "RightFoot")}
try:
    folders = JOB.get("folders") or sorted({p.rsplit("/", 1)[0] for p in EAL.list_assets("/Game/Hrot/People", True, False)
                                            if "/Anims" in p and p.rsplit("/", 1)[1].startswith("RTG_")})
    for folder in folders:
        for cn in JOB["clips"]:
            path = f"{folder}/{cn}"
            if not EAL.does_asset_exist(path): R["rows"].append({"folder": folder, "clip": cn, "missing": True}); continue
            a = unreal.load_asset(path); L = a.get_play_length()
            for f in JOB.get("times", [0.0, 0.25, 0.5, 0.75]):
                p = AP.get_anim_pose_at_time(a, min(f * L, L), unreal.AnimPoseEvaluationOptions())
                names = [str(n) for n in AP.get_bone_names(p)]
                b = {}
                for k, cand in PICK.items():
                    n = next((c for c in cand if c in names), None) or next((m for m in names for c in cand if m.endswith(":" + c)), None)   # mixamorig:Hips
                    if n: b[k] = AP.get_bone_pose(p, n, unreal.AnimPoseSpaces.WORLD).translation
                if len(b) < len(PICK): R["rows"].append({"folder": folder, "clip": cn, "t": round(f * L, 2), "bones": sorted(b)}); continue
                up = b["head"] - b["pelvis"]; n_ = math.sqrt(up.x ** 2 + up.y ** 2 + up.z ** 2) or 1
                tilt = math.degrees(math.acos(max(-1, min(1, up.z / n_))))
                spread = math.hypot(b["hand_l"].x - b["hand_r"].x, b["hand_l"].y - b["hand_r"].y)
                hz = (b["hand_l"].z - b["neck"].z, b["hand_r"].z - b["neck"].z)
                t_pose = abs(hz[0]) < 30 and abs(hz[1]) < 30 and spread > 120
                R["rows"].append({"folder": folder.rsplit("/", 1)[1], "clip": cn, "t": round(f * L, 2), "T": t_pose, "spread": round(spread),
                                  "handsFromNeck": [round(hz[0]), round(hz[1])], "tilt": round(tilt, 1), "footZ": round(min(b["foot_l"].z, b["foot_r"].z))})
    R["ok"] = True
except Exception:
    R["ok"] = False; R["why"] = traceback.format_exc()
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
