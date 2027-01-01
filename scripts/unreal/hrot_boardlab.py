"""hrot_boardlab.py - U-87: the BOARDING LAB, runs INSIDE the Unreal editor and leaves it open for the user (no HROT).

    UnrealEditor.exe <project> -ExecutePythonScript=<this>        HROT_BOARDLAB_JOB = {
        "level": "/Game/Maps/BoardLab",
        "kit": "/Game/Hrot/Vehicles/DA_Car_PoliceCruiser",     # its parts drawn as plain actors: each hinged door on its own PIVOT (keyable)
        "body": "PoliceOfficer",                               # hrot_person.BODY_MESHES: the clips come from its Anims_<body> folder
        "seat": 0,                                             # the kit's seat; its door is the one on the seat's side
        "seatPose": "RTG_Driving_mixamo_com",                  # the seated target (the IG's seat pose): a reference man, hidden in the editor
        "sequences": [{"name": "LS_BoardIn", "clip": "RTG_Car_Enter_mixamo_com", "seatedAt": "end",
                       "door": [[t_s, progress 0..1], ...],    # the door's swing, keyed on its pivot's yaw (progress x the kit's OpenAngle)
                       "keys": [[t_s, fwd_cm, left_cm, up_cm], ...]}],   # the man's offset from the solved stand, in the CAR's frame
        "out": <json> }

The user's ask (2026-12-31, "Agreed with the lab" / "i scrub it myself, like trenches"): the trench lab's way (hrot_trenchlab.py, U-46) for
getting into a car - the car, the man, and a Level Sequence per direction that the user scrubs in the open editor. What is tuned here is
handed to HROT as the boarding crossing's timed points (EnterVehicle 9 / ExitVehicle 10, its own arm - the trench Climb arm is untouched).

The stand is SOLVED, never assumed (the clip has no root motion: its travel is in the pelvis): the actor is turned and moved so the clip's
SEATED pelvis lands on the seat pose's pelvis, facing the car's way. The door side the clip was made for is then MEASURED (where its standing
pelvis lands, left or right of the car); a door on the other side plays the clip MIRRORED (a negative lateral scale, as the IG does).
"""
import json, math, os, sys, traceback
import unreal
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from hrot_person import BODY_MESHES

JOB = json.load(open(os.environ["HROT_BOARDLAB_JOB"], encoding="utf-8-sig"))
R = {"log": [], "sequences": {}}
EAS = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
LES = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
EAL = unreal.EditorAssetLibrary
AT = unreal.AssetToolsHelpers.get_asset_tools()
AP = unreal.AnimPoseExtensions
FPS = 30


def log(m):
    unreal.log_warning(f"[HROT-BOARDLAB] {m}"); R["log"].append(m)


def spawn(cls, loc, rot=(0, 0, 0), label=None):
    a = EAS.spawn_actor_from_class(cls, unreal.Vector(*loc), unreal.Rotator(roll=rot[2], pitch=rot[0], yaw=rot[1]))
    if label: a.set_actor_label(label)
    return a


def colour_material(rgb):
    path = f"/Game/Hrot/Labs/MI_Lab_{int(rgb[0]*255):02x}{int(rgb[1]*255):02x}{int(rgb[2]*255):02x}"
    if EAL.does_asset_exist(path): return unreal.load_asset(path)
    mi = AT.create_asset(path.rsplit("/", 1)[1], "/Game/Hrot/Labs", unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
    mi.set_editor_property("parent", unreal.load_asset("/Engine/BasicShapes/BasicShapeMaterial"))
    unreal.MaterialEditingLibrary.set_material_instance_vector_parameter_value(mi, "Color", unreal.LinearColor(rgb[0], rgb[1], rgb[2], 1))
    unreal.MaterialEditingLibrary.update_material_instance(mi)
    return mi


def mesh_actor(label, mesh, loc, rot=(0, 0, 0), mats=None):
    a = spawn(unreal.StaticMeshActor, loc, rot, label)
    c = a.static_mesh_component
    c.set_mobility(unreal.ComponentMobility.MOVABLE)
    if mesh: c.set_static_mesh(mesh)
    for i, m in enumerate(mats or []):
        if m: c.set_material(i, m)
    return a


def level():
    if EAL.does_asset_exist(JOB["level"]):
        if not LES.load_level(JOB["level"]): raise RuntimeError("load_level failed")
        for a in EAS.get_all_level_actors():
            if a.get_actor_label().startswith("Lab_"): EAS.destroy_actor(a)
    elif not LES.new_level(JOB["level"]): raise RuntimeError("new_level failed")
    spawn(unreal.DirectionalLight, (0, 0, 2000), (-40, 35, 0), "Lab_Sun")
    spawn(unreal.SkyLight, (0, 0, 1000), label="Lab_SkyLight")
    spawn(unreal.SkyAtmosphere, (0, 0, 0), label="Lab_Sky")
    spawn(unreal.ExponentialHeightFog, (0, 0, 0), label="Lab_Fog")
    g = mesh_actor("Lab_Ground", unreal.load_asset("/Engine/BasicShapes/Cube"), (0, 0, -5), mats=[colour_material((0.30, 0.30, 0.30))])
    g.set_actor_scale3d(unreal.Vector(30, 30, 0.1))


def car():
    """the kit's hull parts at their kit transforms (the car at the origin, facing +X); a hinged part sits under a PIVOT actor at its hinge
    pin, so its swing is one keyable yaw. Returns {opening id: (pivot, open angle)}"""
    kit = unreal.load_asset(JOB["kit"])
    doors = {}
    for i, p in enumerate(kit.get_editor_property("parts")):
        mesh = p.get_editor_property("mesh")
        if not mesh: continue
        x = p.get_editor_property("transform")
        loc, rot = x.translation, x.rotation.rotator()
        mats = list(p.get_editor_property("materials"))
        ang = p.get_editor_property("open_angle")
        name = mesh.get_name().replace("SM_", "")
        if not ang:
            mesh_actor(f"Lab_Car_{name}", mesh, (loc.x, loc.y, loc.z), (rot.pitch, rot.yaw, rot.roll), mats)
            continue
        axis = p.get_editor_property("hinge_axis")
        if abs(axis.z) < 0.99: log(f"{name}: hinge axis {axis} is not vertical - the lab keys yaw only, skipped"); continue
        pin = x.transform_location(p.get_editor_property("hinge_pivot"))   # the hinge pin: the part mesh's coordinates -> the hull's
        pivot = mesh_actor(f"Lab_Hinge_{name}", None, (pin.x, pin.y, pin.z))
        door = mesh_actor(f"Lab_Car_{name}", mesh, (loc.x, loc.y, loc.z), (rot.pitch, rot.yaw, rot.roll), mats)
        door.attach_to_actor(pivot, "", unreal.AttachmentRule.KEEP_WORLD, unreal.AttachmentRule.KEEP_WORLD, unreal.AttachmentRule.KEEP_WORLD)
        doors[p.get_editor_property("opening")] = (pivot, ang * (1 if axis.z > 0 else -1), pin)
    log(f"car {kit.get_name()}: {len(doors)} hinged doors, openings {sorted(doors)}")
    return kit, doors


def pose(anim, t):
    o = unreal.AnimPoseEvaluationOptions()
    return AP.get_anim_pose_at_time(anim, t, o)


def pelvis_and_facing(p):
    """component space: the pelvis, and the facing = the mean foot direction (ball - foot), horizontal (crowdfix/carside.py)"""
    g = lambda b: AP.get_bone_pose(p, b, unreal.AnimPoseSpaces.WORLD).translation
    names = [str(n) for n in AP.get_bone_names(p)]
    pick = lambda *c: next((n for n in c if n in names), None)
    pel = pick("pelvis", "Hips")
    fl, fr = pick("foot_l", "LeftFoot"), pick("foot_r", "RightFoot")
    bl, br = pick("ball_l", "LeftToeBase"), pick("ball_r", "RightToeBase")
    f = (g(bl) - g(fl)) + (g(br) - g(fr))
    yaw = math.degrees(math.atan2(f.y, f.x))
    return g(pel), yaw


def rot2(v, deg):
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return (v[0] * c - v[1] * s, v[0] * s + v[1] * c, v[2])


def solve(clip, seated_t, standing_t, seat_pelvis, mirror, tilt=0.0):
    """the actor's SEATED transform: the clip's seated pelvis on the seat's, facing +X (the car's way), leaning back by tilt degrees (about the
    car's lateral axis, world Y: + pitch tips the head toward -X); and its STANDING transform: the same yaw, no tilt, the seated xy, the feet on the
    ground (z 0). Unreal is left-handed: +Y is the car's RIGHT. A mirror flips the actor's own Y (its lateral axis) before it turns"""
    sp, syaw = pelvis_and_facing(pose(clip, seated_t))
    if mirror: sp = unreal.Vector(sp.x, -sp.y, sp.z); syaw = -syaw
    yaw = -syaw
    rot = unreal.MathLibrary.compose_rotators(unreal.Rotator(roll=0, pitch=0, yaw=yaw), unreal.Rotator(roll=0, pitch=tilt, yaw=0))
    r = rot.quaternion().rotate_vector(sp)
    at = (seat_pelvis[0] - r.x, seat_pelvis[1] - r.y, seat_pelvis[2] - r.z)
    r0 = rot2((sp.x, sp.y, sp.z), yaw)
    at0 = (seat_pelvis[0] - r0[0], seat_pelvis[1] - r0[1], seat_pelvis[2] - r0[2])
    stand = (at0[0], at0[1], 0.0)
    op, _ = pelvis_and_facing(pose(clip, standing_t))
    o = rot2((op.x, -op.y if mirror else op.y, op.z), yaw)
    ow = (stand[0] + o[0], stand[1] + o[1], stand[2] + o[2])
    return yaw, rot, at, stand, ow


def run():
    level()
    kit, doors = car()
    body = JOB.get("body", "PoliceOfficer")
    mesh_path, folder, _ = BODY_MESHES[body]
    sk = unreal.load_asset(mesh_path)
    clip_of = lambda n: unreal.load_asset(f"{folder}/{n}")
    seats = list(kit.get_editor_property("seats"))
    man = spawn(unreal.SkeletalMeshActor, (0, 0, 0), label="Lab_Man")
    mc = man.skeletal_mesh_component; mc.set_skinned_asset_and_update(sk)
    mc.set_animation_mode(unreal.AnimationMode.ANIMATION_SINGLE_NODE)
    cams = {}
    first = None
    for sq in JOB["sequences"]:
        # U-87c: each sequence its own SEAT (the job's "seat" / "seatPelvis" / "seatedTiltDeg" the defaults): the passenger's (mirrored), a rear one
        si = int(sq.get("seat", JOB.get("seat", 0)))
        seat = seats[si]; seat_at = seat.get_editor_property("offset").translation
        door_side = "left" if seat_at.y < 0 else "right"
        # the seated TARGET (user 2026-12-31: the seat pose put him "way too high" - the clip is an SUV's): "seatPelvis" [x, y, z] cm, measured
        # on the car (scripts/unreal/obj_raycast.py: the cushion + the hips' height over it); else the seat pose's pelvis at the seat (SitOn)
        sp = sq.get("seatPelvis", JOB.get("seatPelvis"))
        if sp:
            seat_pelvis = tuple(float(v) for v in sp)
        else:
            sp_pel, sp_yaw = pelvis_and_facing(pose(clip_of(JOB.get("seatPose", "RTG_Driving_mixamo_com")), 0.0))
            r = rot2((sp_pel.x, sp_pel.y, sp_pel.z), -sp_yaw)
            seat_pelvis = (seat_at.x + r[0], seat_at.y + r[1], seat_at.z + r[2])
        tilt = float(sq.get("seatedTiltDeg", JOB.get("seatedTiltDeg", 0.0)))
        # the camera: off the door's side, ahead of the door, looking at it - one per side and row
        key = (door_side, si in (0, 1))
        if key not in cams:
            sgn = -1 if door_side == "left" else 1
            cam_at = (seat_at.x + 340.0, sgn * 430.0, 175.0); look = (seat_at.x, sgn * 70.0, 95.0)
            d = (look[0] - cam_at[0], look[1] - cam_at[1], look[2] - cam_at[2])
            cam_rot = (math.degrees(math.atan2(d[2], math.hypot(d[0], d[1]))), math.degrees(math.atan2(d[1], d[0])), 0)
            cams[key] = spawn(unreal.CineCameraActor, cam_at, cam_rot, f"Lab_Camera_{door_side}_{'front' if key[1] else 'rear'}")
        cam = cams[key]
        clip = clip_of(sq["clip"])
        if not clip: log(f"MISSING {folder}/{sq['clip']}"); continue
        sclip = clip_of(sq.get("solveClip", sq["clip"]))   # the hips are the source clip's in a baked copy: either solves the same
        L = clip.get_play_length()
        # ⚠ live 2026-12-31 (the Ural's composed climb, 4.37 s, solved at its own end): the seated / standing times are the SOLVING clip's
        Ls = sclip.get_play_length()
        seated_t, standing_t = (Ls, 0.0) if sq.get("seatedAt", "end") == "end" else (0.0, float(sq.get("standingAt", 0.83 * Ls)))
        ow0 = solve(sclip, seated_t, standing_t, seat_pelvis, False)[4]
        clip_side = "left" if ow0[1] < seat_pelvis[1] else "right"
        mirror = clip_side != door_side
        yaw, rot, at, stand, ow = solve(sclip, seated_t, standing_t, seat_pelvis, mirror, tilt)
        info = {"clip": sq["clip"], "seat": si, "len": round(L, 2), "clipDoorSide": clip_side, "doorSide": door_side, "mirrored": mirror,
                "actorYaw": round(yaw, 1), "seatedAt": [round(v) for v in at], "seatedRot": [round(rot.roll, 1), round(rot.pitch, 1), round(rot.yaw, 1)],
                "standAt": [round(v) for v in stand], "seatedDropCm": round(stand[2] - at[2]), "standingPelvis": [round(v) for v in ow],
                "standingFromSeat": {"fwd": round(ow[0] - seat_pelvis[0]), "out": round(abs(ow[1] - seat_pelvis[1])), "up": round(ow[2] - seat_pelvis[2])}}
        # U-87k (for HROT's crossings): where the man STANDS and FACES at the sequence's start and end - the actor as keyed then (the blend's first /
        # last weight), the played clip's hips and feet. In HROT's vehicle frame: metres, +x forward, +y LEFT, heading CCW from forward (Unreal's
        # y and yaw negated)
        bl = sq.get("blend", [[0, 0]])
        def ends(t, w):
            loc = [stand[k] + (at[k] - stand[k]) * w for k in range(3)]
            rr = unreal.Rotator(roll=rot.roll * w, pitch=rot.pitch * w, yaw=yaw + (rot.yaw - yaw) * w)
            X = unreal.Transform(unreal.Vector(*loc), rr, unreal.Vector(1, -1 if mirror else 1, 1))
            p = pose(clip, t)
            g = lambda b: AP.get_bone_pose(p, b, unreal.AnimPoseSpaces.WORLD).translation
            names = [str(n) for n in AP.get_bone_names(p)]
            pk = lambda *c: next((n for n in c if n in names), None)
            pel = X.transform_location(g(pk("Hips", "pelvis")))
            fa = X.transform_location(g(pk("LeftToeBase", "ball_l"))) - X.transform_location(g(pk("LeftFoot", "foot_l")))
            fb = X.transform_location(g(pk("RightToeBase", "ball_r"))) - X.transform_location(g(pk("RightFoot", "foot_r")))
            f = fa + fb
            return {"xM": round(pel.x / 100, 2), "yM": round(-pel.y / 100, 2), "hipsZM": round(pel.z / 100, 2),
                    "headingDeg": round(-math.degrees(math.atan2(f.y, f.x)))}
        info["startPose"] = ends(0.0, bl[0][1]); info["endPose"] = ends(L, bl[-1][1])
        R["sequences"][sq["name"]] = info
        log(f"{sq['name']}: {info}")
        seq = sequence(sq, clip, L, man, mc, (yaw, stand), (rot, at), mirror, doors, cam, seat_at.y, si, seat_at.x)
        first = first or seq
        if first is seq:   # the editor shows the first sequence's start
            st = stand if sq.get("seatedAt", "end") == "end" else at
            man.set_actor_location_and_rotation(unreal.Vector(*st), unreal.Rotator(roll=0, pitch=0, yaw=yaw) if st is stand else rot, False, False)
            man.set_actor_scale3d(unreal.Vector(1, -1 if mirror else 1, 1))
            mc.set_animation(clip); mc.set_position(0.0, False); mc.stop()
    return first


def sequence(sq, clip, L, man, mc, standing, seated, mirror, doors, cam, seat_y, si, seat_x=0.0):
    path = JOB.get("folder", "/Game/Hrot/Labs") + "/" + sq["name"]
    # ⚠ live 2026-12-31: deleting a sequence the editor has loaded fails and create_asset then ASKS to overwrite - an existing one is EMPTIED
    if EAL.does_asset_exist(path):
        seq = unreal.load_asset(path)
        for b in list(seq.get_bindings()): b.remove()
        for t in list(seq.get_tracks()): seq.remove_track(t)
    else:
        seq = AT.create_asset(sq["name"], path.rsplit("/", 1)[0], unreal.LevelSequence, unreal.LevelSequenceFactoryNew())
    seq.set_display_rate(unreal.FrameRate(FPS, 1))
    fr = lambda t: unreal.FrameNumber(int(round(t * FPS)))
    ab = seq.add_possessable(man)
    cb = seq.add_possessable(mc)
    track = cb.add_track(unreal.MovieSceneSkeletalAnimationTrack)
    s = track.add_section()
    p = s.get_editor_property("params"); p.set_editor_property("animation", clip); s.set_editor_property("params", p)
    s.set_start_frame_seconds(0.0); s.set_end_frame_seconds(L)
    # the man: "blend" keys [[t, w]] between his STANDING transform (w 0: feet on the ground, upright) and his SEATED one (w 1: hips on the
    # cushion, leaning back) - the crossing's rise and tilt, what the user tunes; no root motion in the clips, so nothing else moves him
    (yaw, stand), (rot, at) = standing, seated
    tt = ab.add_track(unreal.MovieScene3DTransformTrack)
    ts = tt.add_section(); ts.set_start_frame_seconds(0.0); ts.set_end_frame_seconds(L)
    ch = ts.get_all_channels()   # Location X Y Z, Rotation X(roll) Y(pitch) Z(yaw), Scale X Y Z
    lerp = lambda a, b, w: a + (b - a) * w
    for t, w in sq.get("blend", [[0, 0]]):
        for k in range(3): ch[k].add_key(fr(t), lerp(stand[k], at[k], w))
        ch[3].add_key(fr(t), lerp(0.0, rot.roll, w)); ch[4].add_key(fr(t), lerp(0.0, rot.pitch, w)); ch[5].add_key(fr(t), lerp(yaw, rot.yaw, w))
    for k in (6, 7, 8): ch[k].add_key(fr(0), -1.0 if (mirror and k == 7) else 1.0)
    # the door on the seat's side: its pivot's yaw = progress x open angle
    # ⚠ provisional: the door is the one on the seat's side, front for the front row (seats 0, 1), else the rear - HROT's door points name it later
    side = [kv for kv in doors.items() if (kv[1][2].y < 0) == (seat_y < 0)]
    # the seat's door: the job's "opening", else the first door hinged AHEAD of the seat (front-hinged doors: the cruiser, the Defender, the HMMWV,
    # the ambulance's cab, the Ural - ⚠ live 2026-12-31: "front row = seats 0, 1" picked the Ural's crew door for its driver, seat 4)
    ahead = [kv for kv in side if kv[1][2].x >= seat_x]
    pick = [kv for kv in side if kv[0] == sq["opening"]] if "opening" in sq else ([min(ahead, key=lambda kv: kv[1][2].x)] if ahead else [])
    if pick:
        oid, (pivot, ang, pin) = pick[0]
        pb = seq.add_possessable(pivot)
        dt = pb.add_track(unreal.MovieScene3DTransformTrack)
        ds = dt.add_section(); ds.set_start_frame_seconds(0.0); ds.set_end_frame_seconds(L)
        dc = ds.get_all_channels()
        dc[0].add_key(fr(0), pin.x); dc[1].add_key(fr(0), pin.y); dc[2].add_key(fr(0), pin.z)
        for t, prog in sq.get("door", [[0, 0]]): dc[5].add_key(fr(t), ang * prog)
        R["sequences"][sq["name"]]["door"] = {"opening": oid, "openAngle": ang, "hinge": [round(pin.x), round(pin.y)]}
    camb = seq.add_possessable(cam)
    cut = seq.add_track(unreal.MovieSceneCameraCutTrack); cs = cut.add_section(); cs.set_start_frame_seconds(0.0); cs.set_end_frame_seconds(L)
    cs.set_camera_binding_id(seq.get_binding_id(camb))
    seq.set_playback_start_seconds(0.0); seq.set_playback_end_seconds(L)
    EAL.save_loaded_asset(seq, False)
    return seq


try:
    first = run()
    LES.save_current_level()
    unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
    if first: unreal.LevelSequenceEditorBlueprintLibrary.open_level_sequence(first)
    R["ok"] = True
except Exception:
    R["ok"] = False; R["why"] = traceback.format_exc(); log(R["why"])
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
