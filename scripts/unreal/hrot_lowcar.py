"""hrot_lowcar.py - U-87b: a car clip for a LOW seat, baked in the editor (-ExecutePythonScript; the editor quits when it ends).

    HROT_LOWCAR_JOB = { "folder": "/Game/Hrot/People/Anims_PoliceOfficer",
        "pose": "RTG_Driving_mixamo_com", "poseAt": 0.0,          # the seated driving pose: its LEGS are the target
        "clips": [{"src": "RTG_Car_Enter_mixamo_com", "dst": "RTG_Car_Enter_Low_mixamo_com",
                   "ramp": [[t_s, w], ...],                       # the legs' weight toward the pose (0 = the clip, 1 = the pose), linear between keys
                   "seatedAt": t_s}],                             # where the measurement is taken (the seated frame)
        "seat": {"pelvisZ": 60, "floorZ": 36, "tiltDeg": 15},     # the car the lab measured (hrot_boardlab: the cruiser's cushion, its footwell floor)
        "out": <json> }

The user (2026-12-31, the boarding lab): "the legs go through the car floor, the rest looks good" - the Mixamo car clips sit at an SUV's height
(the feet 85 cm under the hips). A low car keeps the clip's hips, spine, arms and head and takes the seated DRIVING pose's legs (forward into the
footwell): each leg bone's LOCAL rotation slerps from the clip's to the pose's by the ramp's weight. The clip's translations are kept.
Measured on the result: the feet's height in the car (the hips at the seat's pelvis height, the lab's lean back) against the floor.
"""
import json, math, os, traceback
import unreal

JOB = json.load(open(os.environ["HROT_LOWCAR_JOB"], encoding="utf-8-sig"))
R = {"log": [], "clips": {}}
AP = unreal.AnimPoseExtensions
EAL = unreal.EditorAssetLibrary
LEGS = [("LeftUpLeg", "thigh_l"), ("LeftLeg", "calf_l"), ("LeftFoot", "foot_l"), ("LeftToeBase", "ball_l"),
        ("RightUpLeg", "thigh_r"), ("RightLeg", "calf_r"), ("RightFoot", "foot_r"), ("RightToeBase", "ball_r")]


def log(m):
    unreal.log_warning(f"[HROT-LOWCAR] {m}"); R["log"].append(m)


def pose(anim, t):
    return AP.get_anim_pose_at_time(anim, t, unreal.AnimPoseEvaluationOptions())


def weight(ramp, t):
    if t <= ramp[0][0]: return ramp[0][1]
    for (t0, w0), (t1, w1) in zip(ramp, ramp[1:]):
        if t <= t1: return w0 + (w1 - w0) * (t - t0) / max(t1 - t0, 1e-6)
    return ramp[-1][1]


def slerp(a, b, w):
    """quaternions as unreal.Quat - the short way round"""
    ax, ay, az, aw = a.x, a.y, a.z, a.w; bx, by, bz, bw = b.x, b.y, b.z, b.w
    d = ax * bx + ay * by + az * bz + aw * bw
    if d < 0: bx, by, bz, bw, d = -bx, -by, -bz, -bw, -d
    if d > 0.9995:
        q = [ax + (bx - ax) * w, ay + (by - ay) * w, az + (bz - az) * w, aw + (bw - aw) * w]
    else:
        th = math.acos(d); s = math.sin(th)
        k0, k1 = math.sin((1 - w) * th) / s, math.sin(w * th) / s
        q = [ax * k0 + bx * k1, ay * k0 + by * k1, az * k0 + bz * k1, aw * k0 + bw * k1]
    n = math.sqrt(sum(c * c for c in q))
    return unreal.Quat(q[0] / n, q[1] / n, q[2] / n, q[3] / n)


# --- quaternions as (x, y, z, w) tuples, Unreal's convention: mul(a, b) applies b first, then a ---
def qt(q): return (q.x, q.y, q.z, q.w)
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx,
            aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)
def qinv(a): return (-a[0], -a[1], -a[2], a[3])
def qrot(q, v):
    r = qmul(qmul(q, (v[0], v[1], v[2], 0.0)), qinv(q)); return (r[0], r[1], r[2])
def vsub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def vadd(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def vmul(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def vdot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]
def vcross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def vlen(a): return math.sqrt(vdot(a, a))
def vnorm(a): n = vlen(a) or 1e-9; return (a[0] / n, a[1] / n, a[2] / n)
def qbetween(a, b):
    a, b = vnorm(a), vnorm(b); c = vcross(a, b); d = vdot(a, b)
    if d < -0.999999: return (0.0, 0.0, 1.0, 0.0)
    q = (c[0], c[1], c[2], 1.0 + d); n = math.sqrt(sum(x * x for x in q)); return tuple(x / n for x in q)
def V(v): return (v.x, v.y, v.z)


def two_bone(H, K, A, T, pole):
    """the knee for a hip H, knee K, ankle A reaching the target T (clamped to the leg's reach), bent toward the pole"""
    a, b = vlen(vsub(K, H)), vlen(vsub(A, K))
    d = min(vlen(vsub(T, H)), (a + b) * 0.999); u = vnorm(vsub(T, H)); T = vadd(H, vmul(u, d))
    p = vsub(pole, vmul(u, vdot(pole, u))); p = vnorm(p)
    ca = max(-1.0, min(1.0, (a * a + d * d - b * b) / (2 * a * d)))
    K2 = vadd(H, vadd(vmul(u, a * ca), vmul(p, a * math.sqrt(1 - ca * ca))))
    return K2, T


def measure(anim, t, names):
    """the feet against the car: the hips at the seat's pelvis height, leaning back by the lab's tilt about the lateral axis"""
    p = pose(anim, t)
    g = lambda b: AP.get_bone_pose(p, b, unreal.AnimPoseSpaces.WORLD).translation
    pick = lambda *c: next((n for n in c if n in names), None)
    pel = g(pick("Hips", "pelvis"))
    fl, fr = pick("LeftFoot", "foot_l"), pick("RightFoot", "foot_r")
    bl, br = pick("LeftToeBase", "ball_l"), pick("RightToeBase", "ball_r")
    f = (g(bl) - g(fl)) + (g(br) - g(fr)); n = math.hypot(f.x, f.y); fx, fy = f.x / n, f.y / n
    s = JOB["seat"]; th = math.radians(s.get("tiltDeg", 0.0))
    out = {}
    for b in (fl, fr, bl, br):
        v = g(b) - pel
        d = v.x * fx + v.y * fy                      # forward of the hips
        z = v.z * math.cos(th) + d * math.sin(th)    # leaning back raises what lies forward
        out[b] = {"fwdCm": round(d * math.cos(th) - v.z * math.sin(th)), "zInCarCm": round(s["pelvisZ"] + z), "overFloorCm": round(s["pelvisZ"] + z - s["floorZ"])}
    return out


def ik_keys(c, frames, names):
    """U-87b: two-bone leg IK on the seated frames. The car frame is the seated reference frame's: forward = the feet's mean direction there,
    leaning back by the seat's tilt (as measure()). Each ankle goes to the pelvis + ik.fwd forward + (floor + ik.ankleUp - pelvisZ) up in the
    car, keeping its own sideways offset; the knee bends toward the car's up + forward. The weight ramp blends the clip's local rotations to
    the IK ones; the foot keeps its component-space rotation (flat as the clip had it). Translations are the clip's"""
    pick = lambda *cand: next((n for n in cand if n in names), None)
    pel = pick("Hips", "pelvis")
    legs = [(pick("LeftUpLeg", "thigh_l"), pick("LeftLeg", "calf_l"), pick("LeftFoot", "foot_l")),
            (pick("RightUpLeg", "thigh_r"), pick("RightLeg", "calf_r"), pick("RightFoot", "foot_r"))]
    ik = c["ik"]; seat = JOB["seat"]; th = math.radians(seat.get("tiltDeg", 0.0))
    ref = pose(unreal.load_asset(f"{JOB['folder']}/{c['src']}"), float(c["seatedAt"]))
    g = lambda p, b: V(AP.get_bone_pose(p, b, unreal.AnimPoseSpaces.WORLD).translation)
    bl, br = pick("LeftToeBase", "ball_l"), pick("RightToeBase", "ball_r")
    f = vadd(vsub(g(ref, bl), g(ref, legs[0][2])), vsub(g(ref, br), g(ref, legs[1][2]))); F = vnorm((f[0], f[1], 0.0)); U = (0.0, 0.0, 1.0)
    LAT = vcross(U, F)
    car_fwd = vsub(vmul(F, math.cos(th)), vmul(U, math.sin(th))); car_up = vadd(vmul(U, math.cos(th)), vmul(F, math.sin(th)))
    up = seat["floorZ"] + ik.get("ankleUp", 8.0) - seat["pelvisZ"]
    pole = vnorm(vadd(car_up, vmul(car_fwd, 0.5)))
    out = {}
    for hip, knee, foot in legs:
        for b in (hip, knee, foot): out[b] = ([], [], [])
    for t, fp in frames:
        w = weight(c["ramp"], t)
        P = g(fp, pel)
        for hip, knee, foot in legs:
            Hl = AP.get_bone_pose(fp, hip, unreal.AnimPoseSpaces.LOCAL); Kl = AP.get_bone_pose(fp, knee, unreal.AnimPoseSpaces.LOCAL); Fl = AP.get_bone_pose(fp, foot, unreal.AnimPoseSpaces.LOCAL)
            if w <= 0.0:
                for b, l in ((hip, Hl), (knee, Kl), (foot, Fl)): out[b][0].append(l.translation); out[b][1].append(l.rotation); out[b][2].append(l.scale3d)
                continue
            Hw = AP.get_bone_pose(fp, hip, unreal.AnimPoseSpaces.WORLD); Kw = AP.get_bone_pose(fp, knee, unreal.AnimPoseSpaces.WORLD); Aw = AP.get_bone_pose(fp, foot, unreal.AnimPoseSpaces.WORLD)
            H, K, A = V(Hw.translation), V(Kw.translation), V(Aw.translation)
            side = vdot(vsub(A, P), LAT)
            T = vadd(P, vadd(vadd(vmul(car_fwd, ik.get("fwd", 70.0)), vmul(car_up, up)), vmul(LAT, side)))
            K2, T2 = two_bone(H, K, A, T, pole)
            qH = qmul(qbetween(vsub(K, H), vsub(K2, H)), qt(Hw.rotation))            # the thigh turned onto the new knee
            Kr = qmul(qbetween(vsub(K, H), vsub(K2, H)), qt(Kw.rotation))
            qK = qmul(qbetween(qrot(qbetween(vsub(K, H), vsub(K2, H)), vsub(A, K)), vsub(T2, K2)), Kr)   # the shin onto the target
            qF = qt(Aw.rotation)                                                        # the foot keeps its component rotation
            # the thigh's parent may not be the pelvis bone itself (Mixamo: Hips) - take its real parent's rotation: thigh world * inverse(thigh local)
            parent = qmul(qt(Hw.rotation), qinv(qt(Hl.rotation)))
            lH = qmul(qinv(parent), qH); lK = qmul(qinv(qH), qK); lF = qmul(qinv(qK), qF)
            for b, l, q in ((hip, Hl, lH), (knee, Kl, lK), (foot, Fl, lF)):
                out[b][0].append(l.translation); out[b][1].append(slerp(l.rotation, unreal.Quat(*q), w)); out[b][2].append(l.scale3d)
    return out


try:
    folder = JOB["folder"]
    src_pose = unreal.load_asset(f"{folder}/{JOB['pose']}")
    P = pose(src_pose, float(JOB.get("poseAt", 0.0)))
    names = [str(n) for n in AP.get_bone_names(P)]
    bones = [a if a in names else b for a, b in LEGS if a in names or b in names]
    target = {b: AP.get_bone_pose(P, b, unreal.AnimPoseSpaces.LOCAL).rotation for b in bones}
    log(f"pose {JOB['pose']}: legs {bones}")
    for c in JOB["clips"]:
        src = f"{folder}/{c['src']}"; dst = f"{folder}/{c['dst']}"
        if EAL.does_asset_exist(dst): EAL.delete_asset(dst)
        anim = EAL.duplicate_asset(src, dst)
        if not anim: raise RuntimeError(f"duplicate {src} -> {dst} failed")
        nf = unreal.AnimationLibrary.get_num_frames(anim)
        L = anim.get_play_length()
        ctrl = anim.get_editor_property("controller")
        orig = unreal.load_asset(src)
        frames = [(min(L, L * f / nf), pose(orig, min(L, L * f / nf))) for f in range(nf + 1)]   # read from the untouched original
        ctrl.open_bracket("HROT low car", False)
        if c.get("ik"):
            keys = ik_keys(c, frames, names)
            for b, (pos, rot, scl) in keys.items(): ctrl.set_bone_track_keys(b, pos, rot, scl, False)
        else:
          for b in bones:
            pos, rot, scl = [], [], []
            for t, fp in frames:
                lp = AP.get_bone_pose(fp, b, unreal.AnimPoseSpaces.LOCAL)
                w = weight(c["ramp"], t)
                pos.append(lp.translation); rot.append(slerp(lp.rotation, target[b], w)); scl.append(lp.scale3d)
            ctrl.set_bone_track_keys(b, pos, rot, scl, False)
        ctrl.close_bracket(False)
        EAL.save_loaded_asset(anim, False)
        R["clips"][c["dst"]] = {"frames": nf, "len": round(L, 2), "seated": measure(anim, float(c["seatedAt"]), names),
                                "seatedOriginal": measure(unreal.load_asset(src), float(c["seatedAt"]), names)}
        log(f"{c['dst']}: {R['clips'][c['dst']]}")
    R["ok"] = True
except Exception:
    R["ok"] = False; R["why"] = traceback.format_exc(); log(R["why"])
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
