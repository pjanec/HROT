"""hrot_trenchlab.py - U-46: the TRENCH LAB, runs INSIDE the Unreal editor and leaves it open for the user (no HROT).

    UnrealEditor.exe <project> -ExecutePythonScript=<this>        HROT_TRENCHLAB_JOB = {
        "level": "/Game/Maps/TrenchLab", "sequence": "/Game/Hrot/Labs/LS_TrenchOut",
        "trench": {"floorCm": 50, "groundCm": 200, "halfWidthCm": 90, "lengthCm": 4000},
        "stand": {"backCm": 85},                            # the soldier's root this far short of the wall he climbs
        "clips": [{"anim": "/Game/Hrot/People/Anims_USSoldier/<clip>", "start": 0.0, "end": <s, optional>}],   # one after the other
        "keys": [[t_seconds, forward_cm, up_cm], ...],       # the root's offset from the stand, the user tunes them in Sequencer
        "out": <json> }

The user's ask (2026-12-22): "show just the trench model and animation completely without HROT - much easier to iterate" - a level with
HROT's trench (a 1.5 m wall, the floor at 0.5 m, the ground at 2.0 m: lt-trench-climb-out's numbers), the US soldier at the wall, and a
Level Sequence: the clips on his animation track one after the other, his root on a transform track. The sequence is the AUTHORING tool -
what is tuned there is later exported as timed trajectory points for HROT's climb (DESIGN_Link_Traversal LinkTraversals.At).
"""
import json, os, sys, traceback
import unreal
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from hrot_person import body_component, hold_still

JOB = json.load(open(os.environ["HROT_TRENCHLAB_JOB"], encoding="utf-8-sig"))
R = {"log": []}
EAS = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
LES = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
EAL = unreal.EditorAssetLibrary
AT = unreal.AssetToolsHelpers.get_asset_tools()
FPS = 30


def log(m):
    unreal.log_warning(f"[HROT-TRENCHLAB] {m}"); R["log"].append(m)


def spawn(cls, loc, rot=(0, 0, 0), label=None):
    a = EAS.spawn_actor_from_class(cls, unreal.Vector(*loc), unreal.Rotator(roll=rot[2], pitch=rot[0], yaw=rot[1]))
    if label: a.set_actor_label(label)
    return a


def box(label, cx, cy, cz, sx, sy, sz, color):
    """a slab of engine cube (100 cm) centred at (cx, cy, cz) cm, sized (sx, sy, sz) cm, in a flat colour"""
    a = spawn(unreal.StaticMeshActor, (cx, cy, cz), label=label)
    c = a.static_mesh_component
    c.set_static_mesh(unreal.load_asset("/Engine/BasicShapes/Cube"))
    a.set_actor_scale3d(unreal.Vector(sx / 100.0, sy / 100.0, sz / 100.0))
    m = colour_material(color)
    if m: c.set_material(0, m)
    return a


def colour_material(rgb):
    path = f"/Game/Hrot/Labs/MI_Lab_{int(rgb[0]*255):02x}{int(rgb[1]*255):02x}{int(rgb[2]*255):02x}"
    if EAL.does_asset_exist(path): return unreal.load_asset(path)
    parent = unreal.load_asset("/Engine/BasicShapes/BasicShapeMaterial")
    mi = AT.create_asset(path.rsplit("/", 1)[1], "/Game/Hrot/Labs", unreal.MaterialInstanceConstant, unreal.MaterialInstanceConstantFactoryNew())
    mi.set_editor_property("parent", parent)
    unreal.MaterialEditingLibrary.set_material_instance_vector_parameter_value(mi, "Color", unreal.LinearColor(rgb[0], rgb[1], rgb[2], 1))
    unreal.MaterialEditingLibrary.update_material_instance(mi)
    return mi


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
    t = JOB["trench"]; f, g, w, L = t["floorCm"], t["groundCm"], t["halfWidthCm"], t["lengthCm"]
    foot = t.get("footHalfCm", w)   # ⭐ HROT's V (DESIGN_Earthworks_V_Trench VT-1/VT-2): 4 m deep at the line, 0 at 1 m each side, the boards 1.5 m down => the wall from 0.625 m at the floor to 1.0 m at the top (~76 deg)
    # ⚠ live 2026-12-22 (user: "the trench walls in the lab are vertical while HROT's are steep tilted"): the trench is ONE mesh of HROT's cross-section, extruded
    # along x (HrotTerrain.BuildMesh, the water tiles' format), each triangle both ways round (seen from either side)
    prof = [(-1500.0, g, 0), (-w, g, 1), (-foot, f, 2), (foot, f, 1), (w, g, 0), (1500.0, g, -1)]   # (y, z, slot of the strip TO the next point)
    V, T, S = [], [], []
    for k in range(len(prof) - 1):
        (y0, z0, sl), (y1, z1, _) = prof[k], prof[k + 1]
        b = len(V)
        V += [(-L / 2, y0, z0), (L / 2, y0, z0), (L / 2, y1, z1), (-L / 2, y1, z1)]
        for tri in ((b, b + 1, b + 2), (b, b + 2, b + 3), (b, b + 2, b + 1), (b, b + 3, b + 2)): T.append(tri); S.append(sl)
    import struct, tempfile
    path = os.path.join(tempfile.gettempdir(), "hrot_trenchlab_trench.bin")
    with open(path, "wb") as fh:
        fh.write(struct.pack("<ii", len(V), len(T)))
        for v in V: fh.write(struct.pack("<fff", *v))
        for tri in T: fh.write(struct.pack("<iii", *tri))
        fh.write(bytes(S))
    mats = [colour_material((0.20, 0.32, 0.12)), colour_material((0.36, 0.24, 0.14)), colour_material((0.30, 0.20, 0.12))]
    if EAL.does_asset_exist("/Game/Hrot/Labs/SM_Lab_Trench"): EAL.delete_asset("/Game/Hrot/Labs/SM_Lab_Trench")
    unreal.HrotTerrainLibrary.build_mesh(path.replace("\\", "/"), "/Game/Hrot/Labs/SM_Lab_Trench", mats, unreal.Vector(0, 0, 0), "Lab_Trench")
    log(f"trench: floor {f} cm, ground {g} cm, {2 * w:.0f} cm wide at the top, {2 * foot:.0f} cm at the floor, {L:.0f} cm long")


def soldier():
    t = JOB["trench"]; back = JOB["stand"]["backCm"]
    at = (0, t["halfWidthCm"] - back, t["floorCm"])
    a = spawn(unreal.load_class(None, "/Game/US_Soldier/Blueprint/US_Soldier.US_Soldier_C"), at, (0, 90, 0), "Lab_Soldier")
    # ⚠ live 2026-12-22 (user pressed Play in editor: "the guy dropped down"): a Character falls under its own gravity - the lab holds him.
    # FIRST: changing its movement re-runs the Blueprint's construction, which replaces the components (a mesh picked before it is TRASH)
    hold_still(a)
    for c in a.get_components_by_class(unreal.StaticMeshComponent) + a.get_components_by_class(unreal.SkeletalMeshComponent):
        if c.get_name() == "Gun": c.set_visibility(False)
    # the LEADER the body and the outfit parts copy (the ONE rule, hrot_person.body_component) - ⚠ live: driving CharacterMesh0 moved nothing
    lead = body_component(a)
    # ⚠ live 2026-12-22 (user: "whole clip the soldier stay as at the beginning no movement"): the body's own animation Blueprint took the pose -
    # Sequencer's clip plays only through a slot it lacks. ⇒ the mesh plays the clip DIRECTLY (single node), Sequencer drives that; with the
    # sequence closed it shows the clip's first frame, never the rest pose inside the wall
    first = unreal.load_asset(JOB["clips"][0]["anim"]) if JOB.get("clips") else None
    lead.set_animation_mode(unreal.AnimationMode.ANIMATION_SINGLE_NODE)
    if first:
        lead.set_animation(first); lead.set_position(0.0, False); lead.stop()
    names = sorted({c.get_name() for c in a.get_components_by_class(unreal.SceneComponent)})
    for c in a.get_components_by_class(unreal.PrimitiveComponent):
        if "gun" in c.get_name().lower() or "rifle" in c.get_name().lower() or "weapon" in c.get_name().lower(): c.set_visibility(False, True); c.set_hidden_in_game(True)
    log(f"soldier components: {names}")
    rel = lead.get_editor_property("relative_location"); rr = lead.get_editor_property("relative_rotation")
    loc = a.get_actor_location(); dz = lead.get_world_location().z - loc.z   # the leader's origin (his feet) under the actor - ⚠ nested meshes: measured, not one relative offset
    a.set_actor_location(unreal.Vector(loc.x, loc.y, at[2] + JOB.get("up0Cm", 0.0) - dz), False, False)   # a Character: its actor is the capsule's centre - the FEET go on the floor
    log(f"soldier: feet at {at} + {JOB.get('up0Cm', 0.0)} cm, facing the +y wall; animated component {lead.get_name()} (feet {dz:.0f} cm under the actor, mesh yaw {rr.yaw:.0f}; feet now at z {lead.get_world_location().z:.0f})")
    return a, lead


def sequence(actor, lead):
    path = JOB["sequence"]; name = path.rsplit("/", 1)[1]; folder = path.rsplit("/", 1)[0]
    if EAL.does_asset_exist(path): EAL.delete_asset(path)
    seq = AT.create_asset(name, folder, unreal.LevelSequence, unreal.LevelSequenceFactoryNew())
    seq.set_display_rate(unreal.FrameRate(FPS, 1))
    total = 0.0
    ab = seq.add_possessable(actor)
    cb = seq.add_possessable(lead)
    track = cb.add_track(unreal.MovieSceneSkeletalAnimationTrack)
    for c in JOB["clips"]:
        anim = unreal.load_asset(c["anim"])
        if not anim: log(f"MISSING {c['anim']}"); continue
        s0 = float(c.get("start", 0.0)); s1 = float(c.get("end", anim.get_play_length()))
        sec = track.add_section()
        p = sec.get_editor_property("params"); p.set_editor_property("animation", anim)
        p.set_editor_property("first_loop_start_frame_offset", unreal.FrameNumber(0))
        sec.set_editor_property("params", p)
        sec.set_start_frame_seconds(total); sec.set_end_frame_seconds(total + (s1 - s0))
        log(f"clip {anim.get_name()} {s0:.2f}..{s1:.2f} s at {total:.2f} s")
        total += s1 - s0
    tt = ab.add_track(unreal.MovieScene3DTransformTrack)
    ts = tt.add_section(); ts.set_start_frame_seconds(0.0); ts.set_end_frame_seconds(total)
    ch = ts.get_all_channels()   # Location.X, .Y, .Z, Rotation..., Scale...
    base = actor.get_actor_location(); base = unreal.Vector(base.x, base.y, base.z - JOB.get("up0Cm", 0.0))   # the keys are offsets from the stand
    for t, fwd, up in JOB.get("keys", [[0, 0, 0]]):
        fr = unreal.FrameNumber(int(round(t * FPS)))
        ch[0].add_key(fr, base.x); ch[1].add_key(fr, base.y + fwd); ch[2].add_key(fr, base.z + up)
    ch[5].add_key(unreal.FrameNumber(0), 90.0)   # yaw: facing the wall
    seq.set_playback_start_seconds(0.0); seq.set_playback_end_seconds(total)
    # a camera in the trench behind him, along it (the user's stills), on a camera-cut track
    cam = spawn(unreal.CineCameraActor, (-420, -20, 170), (-8, 12, 0), "Lab_Camera")
    camb = seq.add_possessable(cam)
    cut = seq.add_track(unreal.MovieSceneCameraCutTrack); cs = cut.add_section(); cs.set_start_frame_seconds(0.0); cs.set_end_frame_seconds(total)
    cs.set_camera_binding_id(seq.get_binding_id(camb))
    EAL.save_loaded_asset(seq, False)
    log(f"sequence {path}: {total:.2f} s at {FPS} fps")
    return seq


try:
    level()
    a, lead = soldier()
    seq = sequence(a, lead)
    LES.save_current_level()
    unreal.EditorLoadingAndSavingUtils.save_dirty_packages(True, True)
    unreal.LevelSequenceEditorBlueprintLibrary.open_level_sequence(seq)
    R["ok"] = True
except Exception:
    R["ok"] = False; R["why"] = traceback.format_exc(); log(R["why"])
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
