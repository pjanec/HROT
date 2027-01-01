"""hrot_lowcar.py - U-87b: a car clip for a LOW seat, baked in the editor (-ExecutePythonScript; the editor quits when it ends).

    HROT_LOWCAR_JOB = { "folder": "/Game/Hrot/People/Anims_PoliceOfficer",
        "pose": "RTG_Driving_mixamo_com", "poseAt": 0.0,          # the seated driving pose: its LEGS are the target
        "clips": [{"src": "RTG_Car_Enter_mixamo_com", "dst": "RTG_Car_Enter_Low_mixamo_com",
                   "ramp": [[t_s, w], ...],                       # the legs' weight toward the pose (0 = the clip, 1 = the pose), linear between keys
                   "seatedAt": t_s}],                             # where the measurement is taken (the seated frame)
        "seat": {"pelvisZ": 60, "floorZ": 36, "tiltDeg": 15},     # the car the lab measured (a clip may give its own "seat": the rear one)
        # a clip's "arms": {"pose": "RTG_Cuffed_Standing_mixamo_com", "at": t} = a cuffed man's arms, held all through (U-87c);
        #   "ramp": [[t, w]] blends the clip's arms to the pose's (U-87d: a passenger's hands on his thighs, "RTG_Sitting-Idle_mixamo_com") (hrot_boardlab: the cruiser's cushion, its footwell floor)
        "out": <json> }

The user (2026-12-31, the boarding lab): "the legs go through the car floor, the rest looks good" - the Mixamo car clips sit at an SUV's height
(the feet 85 cm under the hips). A low car keeps the clip's hips, spine, arms and head and takes the seated DRIVING pose's legs (forward into the
footwell): each leg bone's LOCAL rotation slerps from the clip's to the pose's by the ramp's weight. The clip's translations are kept.
Measured on the result: the feet's height in the car (the hips at the seat's pelvis height, the lab's lean back) against the floor.
"""
import json, math, os, re, traceback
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


def measure(anim, t, names, seat=None):
    """the feet against the car: the hips at the seat's pelvis height, leaning back by the lab's tilt about the lateral axis"""
    p = pose(anim, t)
    g = lambda b: AP.get_bone_pose(p, b, unreal.AnimPoseSpaces.WORLD).translation
    pick = lambda *c: next((n for n in c if n in names), None)
    pel = g(pick("Hips", "pelvis"))
    fl, fr = pick("LeftFoot", "foot_l"), pick("RightFoot", "foot_r")
    bl, br = pick("LeftToeBase", "ball_l"), pick("RightToeBase", "ball_r")
    f = (g(bl) - g(fl)) + (g(br) - g(fr)); n = math.hypot(f.x, f.y); fx, fy = f.x / n, f.y / n
    s = seat or JOB["seat"]; th = math.radians(s.get("tiltDeg", 0.0))
    out = {}
    for b in (fl, fr, bl, br):
        v = g(b) - pel
        d = v.x * fx + v.y * fy                      # forward of the hips
        z = v.z * math.cos(th) + d * math.sin(th)    # leaning back raises what lies forward
        out[b] = {"fwdCm": round(d * math.cos(th) - v.z * math.sin(th)), "zInCarCm": round(s["pelvisZ"] + z), "overFloorCm": round(s["pelvisZ"] + z - s["floorZ"])}
    return out


def smooth_weight(keys, t):
    """the lab's actor blend as Sequencer plays it: auto-tangent keys between flat holds ~ a smoothstep per segment"""
    if t <= keys[0][0]: return keys[0][1]
    for (t0, w0), (t1, w1) in zip(keys, keys[1:]):
        if t <= t1:
            u = (t - t0) / max(t1 - t0, 1e-6); u = u * u * (3 - 2 * u); return w0 + (w1 - w0) * u
    return keys[-1][1]


def car_xform(car, t):
    """the lab's actor at time t (hrot_boardlab: standing <-> seated, each channel blended): component space -> the car's"""
    w = smooth_weight(car["blend"], t)
    sa, za = car["standAt"], car["seatAt"]; sr = car["seatRot"]   # [roll, pitch, yaw]
    loc = tuple(sa[i] + (za[i] - sa[i]) * w for i in range(3))
    rot = unreal.Rotator(roll=sr[0] * w, pitch=sr[1] * w, yaw=car["standYaw"] + (sr[2] - car["standYaw"]) * w)
    return loc, qt(rot.quaternion())


def surface(car, p):
    """what the foot stands on: the car's floor inside its footprint, else the street (z 0)"""
    f = car.get("floor", {"z": 36, "x": [-130, 105], "halfY": 75})
    return f["z"] if f["x"][0] < p[0] < f["x"][1] and abs(p[1]) < f["halfY"] else 0.0


def ik_keys(c, frames, names):
    """U-87b: the legs of a low-car clip, per frame, both passes on the same FK chain:
    (1) SEATED - two-bone IK onto the car's footwell (pelvis + ik.fwd forward, the ankle ik.ankleUp over the floor, its own sideways offset),
        blended in by the ramp (local rotations slerped) - user: "legs of the seated policemen are perfectly placed";
    (2) GROUND - every frame, the ankle in the CAR's frame (the lab's actor at that time, c.car); one under the surface under it (the street
        outside, the floor inside) + ik.ankleUp is lifted onto it, the knee bending in the leg's own plane - user: "he steps out and dives into
        the ground with his left leg". The foot keeps its component rotation; translations are the clip's"""
    pick = lambda *cand: next((n for n in cand if n in names), None)
    pel = pick("Hips", "pelvis")
    legs = [(pick("LeftUpLeg", "thigh_l"), pick("LeftLeg", "calf_l"), pick("LeftFoot", "foot_l")),
            (pick("RightUpLeg", "thigh_r"), pick("RightLeg", "calf_r"), pick("RightFoot", "foot_r"))]
    ik = c["ik"]; seat = c.get("seat", JOB["seat"]); th = math.radians(seat.get("tiltDeg", 0.0)); car = c.get("car")
    ref = pose(unreal.load_asset(f"{JOB['folder']}/{c['src']}"), float(c["seatedAt"]))
    g = lambda p, b: V(AP.get_bone_pose(p, b, unreal.AnimPoseSpaces.WORLD).translation)
    bl, br = pick("LeftToeBase", "ball_l"), pick("RightToeBase", "ball_r")
    f = vadd(vsub(g(ref, bl), g(ref, legs[0][2])), vsub(g(ref, br), g(ref, legs[1][2]))); F = vnorm((f[0], f[1], 0.0)); U = (0.0, 0.0, 1.0)
    LAT = vcross(U, F)
    car_fwd = vsub(vmul(F, math.cos(th)), vmul(U, math.sin(th))); car_up = vadd(vmul(U, math.cos(th)), vmul(F, math.sin(th)))
    up = seat["floorZ"] + ik.get("ankleUp", 8.0) - seat["pelvisZ"]
    pole = vnorm(vadd(car_up, vmul(car_fwd, 0.5)))
    out = {}; lifted = {}
    for hip, knee, foot in legs:
        for b in (hip, knee, foot): out[b] = ([], [], [])
    for t, fp in frames:
        w = weight(c["ramp"], t)
        P = g(fp, pel)
        X = car_xform(car, t) if car else None
        for hip, knee, foot in legs:
            Hl = AP.get_bone_pose(fp, hip, unreal.AnimPoseSpaces.LOCAL); Kl = AP.get_bone_pose(fp, knee, unreal.AnimPoseSpaces.LOCAL); Fl = AP.get_bone_pose(fp, foot, unreal.AnimPoseSpaces.LOCAL)
            Hw = AP.get_bone_pose(fp, hip, unreal.AnimPoseSpaces.WORLD); Kw = AP.get_bone_pose(fp, knee, unreal.AnimPoseSpaces.WORLD); Aw = AP.get_bone_pose(fp, foot, unreal.AnimPoseSpaces.WORLD)
            H, K, A = V(Hw.translation), V(Kw.translation), V(Aw.translation)
            parent = qmul(qt(Hw.rotation), qinv(qt(Hl.rotation)))
            lH, lK, lF = qt(Hl.rotation), qt(Kl.rotation), qt(Fl.rotation)
            if w > 0.0:   # (1) seated
                side = vdot(vsub(A, P), LAT)
                T = vadd(P, vadd(vadd(vmul(car_fwd, ik.get("fwd", 70.0)), vmul(car_up, up)), vmul(LAT, side)))
                K2, T2 = two_bone(H, K, A, T, pole)
                R1 = qbetween(vsub(K, H), vsub(K2, H))
                qH = qmul(R1, qt(Hw.rotation)); qK = qmul(qbetween(qrot(R1, vsub(A, K)), vsub(T2, K2)), qmul(R1, qt(Kw.rotation)))
                iH, iK, iF = qmul(qinv(parent), qH), qmul(qinv(qH), qK), qmul(qinv(qK), qt(Aw.rotation))
                lH, lK, lF = (qt(slerp(unreal.Quat(*l), unreal.Quat(*i), w)) for l, i in ((lH, iH), (lK, iK), (lF, iF)))
            # the FK of the (blended) leg - the hip's position is the clip's (the upper body is untouched)
            wH = qmul(parent, lH); Kb = vadd(H, qrot(wH, V(Kl.translation)))
            wK = qmul(wH, lK); Ab = vadd(Kb, qrot(wK, V(Fl.translation))); wF = qmul(wK, lF)
            if X:   # (2) ground
                loc, q = X
                Ac = vadd(loc, qrot(q, Ab))
                need = surface(car, Ac) + ik.get("groundUp", ik.get("ankleUp", 8.0)) - Ac[2]
                if need > 0.0:
                    T = qrot(qinv(q), vsub(vadd(Ac, (0.0, 0.0, need)), loc))
                    mid = vmul(vadd(H, Ab), 0.5); kp = vsub(Kb, mid)
                    K3, T3 = two_bone(H, Kb, Ab, T, kp if vlen(kp) > 1e-3 else pole)
                    R1 = qbetween(vsub(Kb, H), vsub(K3, H))
                    wH2 = qmul(R1, wH); wK2 = qmul(qbetween(qrot(R1, vsub(Ab, Kb)), vsub(T3, K3)), qmul(R1, wK))
                    lH, lK, lF = qmul(qinv(parent), wH2), qmul(qinv(wH2), wK2), qmul(qinv(wK2), wF)
                    lifted.setdefault(foot, []).append((round(t, 2), round(need)))
            for b, l, q in ((hip, Hl, lH), (knee, Kl, lK), (foot, Fl, lF)):
                out[b][0].append(l.translation); out[b][1].append(unreal.Quat(*q)); out[b][2].append(l.scale3d)
    for b, L in lifted.items(): log(f"{c['dst']}: {b} lifted on {len(L)} frames, {L[0][0]}..{L[-1][0]} s, most {max(n for _, n in L)} cm")
    R["clips"].setdefault(c["dst"], {})["lifted"] = {b: [L[0][0], L[-1][0], max(n for _, n in L)] for b, L in lifted.items()}
    return out


def compose(c, folder, names):
    """U-87g: the CLIMB style (the agreed boarding contract: "the climbing-up part of an existing climbing clip plus Entering Car's seated part",
    user 2026-12-31: never the crawl over the rim). Clip A's [a0, a1] (Climbing_To_Top's grab and two steps: the feet at 85 / 116 cm), placed by
    A.place (yaw, at - the man facing the cab's side at the door, cm in the car's frame), then clip B from B.from (Car_Enter's stepping-in part) in
    B's SEATED frame (the lab's solve, c.car), the last `blend` seconds of A crossfaded into B. Every bone's LOCAL rotation is slerped; the hips
    (A's moved into B's frame by XB^-1 . XA) carry the travel. The result is written over a copy of B, its length A's part + B's rest"""
    # U-87h: either part is PLACED ("place": the man at the cab) or in the SEATED frame (no "place"; its clip defaults to the job's src) - the
    # climb in is placed + seated, the climb down seated + placed
    CA, CB = c["compose"]["A"], c["compose"]["B"]
    A = unreal.load_asset(f"{folder}/{CA.get('clip', c['src'])}"); B = unreal.load_asset(f"{folder}/{CB.get('clip', c['src'])}")
    # ⚠ live 2027-01-01 (the Ural's exit began OUTSIDE the cab): a composed clip's length is its keys' (4.367 s for a "4.37"), and a pose sampled past
    # a clip's end is not its last frame ⇒ both parts' ends are clamped to their clips' real lengths
    a0, a1 = float(CA["from"]), min(float(CA["to"]), A.get_play_length()); bw = float(c["compose"].get("blend", 0.5))
    b0 = float(CB["from"]); LB = min(float(CB.get("to", B.get_play_length())), B.get_play_length())
    car = c["car"]; sr = car["seatRot"]
    XS = unreal.Transform(unreal.Vector(*car["seatAt"]), unreal.Rotator(roll=sr[0], pitch=sr[1], yaw=sr[2]), unreal.Vector(1, 1, 1))
    def to_seated(part):
        if not part.get("place"): return None
        pl = part["place"]
        X = unreal.Transform(unreal.Vector(*pl["at"]), unreal.Rotator(roll=0, pitch=0, yaw=float(pl.get("yaw", 0.0))), unreal.Vector(1, 1, 1))
        return unreal.MathLibrary.compose_transforms(X, unreal.MathLibrary.invert_transform(XS))
    XA, XB = to_seated(CA), to_seated(CB)
    pick = lambda *cand: next((n for n in cand if n in names), None)
    hips = pick("Hips", "pelvis")
    # U-87h: B may "repeat" (a turn clip stepped twice) and "addYaw" degrees to its hips, linearly over its whole run (the stand-turn clips step in
    # place without turning - measured: their feet face the same way at the end)
    rep = int(CB.get("repeat", 1)); per = LB - b0; add_yaw = float(CB.get("addYaw", 0.0))
    lenA = a1 - a0; N = int(round((lenA + per * rep) * 30)) + 1
    keys = {n: ([], [], []) for n in names}
    for k in range(N):
        t = k / 30.0
        if t < lenA - bw: wa, ta, tb = 0.0, a0 + t, None
        elif t < lenA: wa, ta, tb = (t - (lenA - bw)) / bw, a0 + t, max(b0, b0 - lenA + t)   # ⚠ never before B's start: an EMPTY pose there
        else:
            u = t - lenA
            wa, ta, tb = 1.0, None, (LB if u >= per * rep - 1e-6 else b0 + (u % per))
        # U-87h (user 2026-12-31: "play the getting-in sequence backwards, leaving the character facing the vehicle and then turning him"):
        # a part with "reverse" plays from its "to" back to its "from"
        if ta is not None and CA.get("reverse"): ta = a1 - (ta - a0)
        if tb is not None and CB.get("reverse"): tb = (b0 + LB) - tb
        pa = pose(A, ta) if ta is not None else None
        pb = pose(B, tb) if tb is not None else None
        for n in names:
            la = AP.get_bone_pose(pa, n, unreal.AnimPoseSpaces.LOCAL) if pa else None
            lb = AP.get_bone_pose(pb, n, unreal.AnimPoseSpaces.LOCAL) if pb else None
            if n == hips:   # the hips carry the travel: a placed part's moved into the seated frame (its parent: the static root)
                ref = pb or pa
                hw = AP.get_bone_pose(ref, n, unreal.AnimPoseSpaces.WORLD); hl = AP.get_bone_pose(ref, n, unreal.AnimPoseSpaces.LOCAL)
                parent = unreal.MathLibrary.compose_transforms(unreal.MathLibrary.invert_transform(hl), hw)   # world = local . parent
                yaw_b = add_yaw * min(1.0, max(0.0, (t - lenA) / (per * rep))) if add_yaw else 0.0
                for which, p_, X in (("a", pa, XA), ("b", pb, XB)):
                    if p_ and X:
                        hw_ = AP.get_bone_pose(p_, n, unreal.AnimPoseSpaces.WORLD)
                        if which == "b" and yaw_b:   # the added turn: about the clip's own vertical axis, before it is placed
                            hw_ = unreal.MathLibrary.compose_transforms(hw_, unreal.Transform(unreal.Vector(0, 0, 0), unreal.Rotator(roll=0, pitch=0, yaw=yaw_b), unreal.Vector(1, 1, 1)))
                        w_ = unreal.MathLibrary.compose_transforms(hw_, X)
                        l_ = unreal.MathLibrary.compose_transforms(w_, unreal.MathLibrary.invert_transform(parent))
                        if which == "a": la = l_
                        else: lb = l_
            if la and lb:
                pos = la.translation + (lb.translation - la.translation) * wa
                rot = slerp(la.rotation, lb.rotation, wa); scl = lb.scale3d
            else:
                l = la or lb; pos, rot, scl = l.translation, l.rotation, l.scale3d
            keys[n][0].append(pos); keys[n][1].append(rot); keys[n][2].append(scl)
    dst = f"{folder}/{c['dst']}"
    if EAL.does_asset_exist(dst): EAL.delete_asset(dst)
    anim = EAL.duplicate_asset(f"{folder}/{c['src']}", dst)
    ctrl = anim.get_editor_property("controller")
    ctrl.open_bracket("HROT compose", False)
    # ⚠ live 2026-12-31: Car_Exit is stored at ~210 fps (Car_Enter at 30) - the keys are written at 30, so the rate is SET first (a 4.63 s
    # climb down came out 0.66 s long)
    ctrl.set_frame_rate(unreal.FrameRate(30, 1), False)
    ctrl.set_number_of_frames(unreal.FrameNumber(N - 1), False)
    for n, (p, r, sc) in keys.items(): ctrl.set_bone_track_keys(n, p, r, sc, False)
    ctrl.close_bracket(False)
    EAL.save_loaded_asset(anim, False)
    log(f"{c['dst']}: composed {A.get_name()} {a0}..{a1} s + {B.get_name()} {b0}..{LB} s (blend {bw} s) = {anim.get_play_length():.2f} s, {N} keys")
    R["clips"][c["dst"]] = {"len": round(anim.get_play_length(), 2), "aPart": round(lenA, 2)}


try:
    folder = JOB["folder"]
    src_pose = unreal.load_asset(f"{folder}/{JOB['pose']}")
    P = pose(src_pose, float(JOB.get("poseAt", 0.0)))
    names = [str(n) for n in AP.get_bone_names(P)]
    bones = [a if a in names else b for a, b in LEGS if a in names or b in names]
    target = {b: AP.get_bone_pose(P, b, unreal.AnimPoseSpaces.LOCAL).rotation for b in bones}
    log(f"pose {JOB['pose']}: legs {bones}")
    for c in JOB["clips"]:
        if c.get("compose"):
            compose(c, folder, names); continue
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
        if c.get("arms"):   # U-87c: a CUFFED man - the arms (shoulders down to the fingers) hold a pose's local rotations, every frame
            # ⚠ live 2026-12-31 (user: "the guy has his hands up instead of behind his back"): the cuffed clip is ONE held frame (0.033 s) and a
            # pose sampled past a clip's end is EMPTY (identity rotations = the rest pose, arms up) ⇒ the time is clamped to the clip
            aclip = unreal.load_asset(f"{folder}/{c['arms']['pose']}")
            ap = pose(aclip, min(float(c["arms"].get("at", 0.0)), aclip.get_play_length()))
            arm_re = re.compile(r"^(Left|Right)(Shoulder|Arm|ForeArm|Hand)|^(clavicle|upperarm|lowerarm|hand|thumb|index|middle|ring|pinky)_")
            arms = [n for n in names if arm_re.match(n)]
            for b in arms:
                q = AP.get_bone_pose(ap, b, unreal.AnimPoseSpaces.LOCAL).rotation
                pos, rot, scl = [], [], []
                ramp = c["arms"].get("ramp", [[0, 1]])   # U-87d: the passenger's hands - the clip's arms, blended to the pose (hands on the thighs)
                for t, fp in frames:
                    lp = AP.get_bone_pose(fp, b, unreal.AnimPoseSpaces.LOCAL)
                    w = weight(ramp, t)
                    pos.append(lp.translation); rot.append(q if w >= 1.0 else slerp(lp.rotation, q, w) if w > 0.0 else lp.rotation); scl.append(lp.scale3d)
                ctrl.set_bone_track_keys(b, pos, rot, scl, False)
            log(f"{c['dst']}: arms from {c['arms']['pose']} on {len(arms)} bones")
        ctrl.close_bracket(False)
        EAL.save_loaded_asset(anim, False)
        R["clips"].setdefault(c["dst"], {}).update({"frames": nf, "len": round(L, 2), "seated": measure(anim, float(c["seatedAt"]), names, c.get("seat")),
                                "seatedOriginal": measure(unreal.load_asset(src), float(c["seatedAt"]), names, c.get("seat"))})
        log(f"{c['dst']}: {R['clips'][c['dst']]}")
    R["ok"] = True
except Exception:
    R["ok"] = False; R["why"] = traceback.format_exc(); log(R["why"])
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
