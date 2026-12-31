"""hrot_mixamo.py — runs in the Unreal editor COMMANDLET (CE-4651, U-16): Mixamo animations onto the UE5 mannequin.

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      HROT_MIXAMO_JOB = { "folder", "out" [, "mesh": an existing Mixamo mesh (a later batch), "retargetedDest": its own folder] }

1. imports every Mixamo FBX of `folder` (downloaded WITH skin): the first one with its mesh (the Mixamo skeleton, /Game/Mixamo/Mesh),
   every one as an animation on that skeleton (/Game/Mixamo/Anims) — the legacy FBX importer (Interchange off for the run)
2. an IK Rig for the Mixamo mesh, its retarget chains auto-generated (IKRigController.apply_auto_generated_retarget_definition)
3. a retargeter Mixamo → Lyra's IK_Mannequin (chains auto-mapped, both retarget poses auto-aligned)
4. every animation retargeted onto SKM_Manny (IKRetargetBatchOperation) → /Game/Mixamo/Anims/RTG_<name>
"""
import glob, json, math, os, traceback
import unreal

JOB = json.load(open(os.environ["HROT_MIXAMO_JOB"], encoding="utf-8"))
R = {"log": []}
AT = unreal.AssetToolsHelpers.get_asset_tools()
EAL = unreal.EditorAssetLibrary


def log(m):
    unreal.log_warning(f"[HROT-MIXAMO] {m}"); R["log"].append(m)


def import_fbx(path, dest, mesh, skeleton=None):
    ui = unreal.FbxImportUI()
    ui.set_editor_property("import_mesh", mesh)
    ui.set_editor_property("import_as_skeletal", True)
    ui.set_editor_property("import_animations", True)
    ui.set_editor_property("import_materials", mesh)
    ui.set_editor_property("import_textures", mesh)
    ui.set_editor_property("create_physics_asset", False)
    ui.set_editor_property("automated_import_should_detect_type", False)
    ui.set_editor_property("mesh_type_to_import", unreal.FBXImportType.FBXIT_SKELETAL_MESH if mesh else unreal.FBXImportType.FBXIT_ANIMATION)
    if skeleton: ui.set_editor_property("skeleton", skeleton)
    ad = ui.get_editor_property("anim_sequence_import_data")
    ad.set_editor_property("import_bone_tracks", True)
    t = unreal.AssetImportTask()
    t.set_editor_property("filename", path); t.set_editor_property("destination_path", dest)
    t.set_editor_property("automated", True); t.set_editor_property("replace_existing", True); t.set_editor_property("save", True)
    t.set_editor_property("options", ui)
    AT.import_asset_tasks([t])
    return list(t.get_editor_property("imported_object_paths") or [])


def keep_name(path):
    """⭐ A REBUILD keeps the clip's name: the batch's folder may already hold RTG_<name> under an older naming (with or without the
    importer's take suffix "_mixamo_com") - the bodies and the kits look the clips up by those names. The import is renamed to match."""
    dest = JOB.get("retargetedDest", "/Game/Mixamo/Retargeted")
    folder, n = path.rsplit("/", 1); n = n.split(".")[0]
    base = n[:-len("_mixamo_com")] if n.endswith("_mixamo_com") else n
    for want in (n, base, base + "_mixamo_com"):
        if EAL.does_asset_exist(f"{dest}/RTG_{want}"):
            if want != n:
                if EAL.does_asset_exist(f"{folder}/{want}"): EAL.delete_asset(f"{folder}/{want}")
                EAL.rename_asset(f"{folder}/{n}", f"{folder}/{want}"); log(f"renamed {n} -> {want} (the name in {dest})")
            return f"{folder}/{want}"
    return f"{folder}/{n}"


def main():
    unreal.SystemLibrary.execute_console_command(None, "Interchange.FeatureFlags.Import.FBX false")   # the legacy importer's options
    files = sorted(glob.glob(os.path.join(JOB["folder"], "*.fbx")))
    if not files: raise RuntimeError("no FBX in " + JOB["folder"])
    # 1. the mesh + skeleton from the first file - or (U-42) a later batch onto the EXISTING Mixamo mesh (JOB "mesh"): nothing re-imported
    if JOB.get("mesh"):
        mesh = unreal.load_asset(JOB["mesh"]); log(f"mesh: the existing {JOB['mesh']}")
    else:
        first = import_fbx(files[0], "/Game/Mixamo/Mesh", True)
        log(f"mesh import: {first}")
        mesh = next((unreal.load_asset(p) for p in first if isinstance(unreal.load_asset(p), unreal.SkeletalMesh)), None)
    if mesh is None: raise RuntimeError("no skeletal mesh imported from " + files[0])
    skel = mesh.get_editor_property("skeleton")
    anims = []
    for f in files:
        paths = import_fbx(f, "/Game/Mixamo/Anims", False, skel)
        got = [p for p in paths if isinstance(unreal.load_asset(p), unreal.AnimSequence)]
        got = [keep_name(p) for p in got]
        anims += got
        log(f"{os.path.basename(f)} -> {[p.rsplit('/', 1)[-1] for p in got]}")
    R["anims"] = anims
    # 2. the Mixamo IK rig
    rig_path = "/Game/Mixamo/IK_Mixamo"   # a rerun reuses the assets (the retargeter references the rig: no delete)
    rig = unreal.load_asset(rig_path) if EAL.does_asset_exist(rig_path) else         AT.create_asset("IK_Mixamo", "/Game/Mixamo", unreal.IKRigDefinition, unreal.IKRigDefinitionFactory())
    rc = unreal.IKRigController.get_controller(rig)
    rc.set_skeletal_mesh(mesh)
    ok = rc.apply_auto_generated_retarget_definition()
    chains = [str(c.get_editor_property("chain_name")) for c in rc.get_retarget_chains()]
    log(f"IK_Mixamo: auto retarget definition {ok}; root {rc.get_retarget_root()}; {len(chains)} chains {chains}")
    # 3. the retargeter Mixamo -> Lyra mannequin
    target_rig = unreal.load_asset("/Game/Characters/Heroes/Mannequin/Rig/IK_Mannequin")
    manny = unreal.load_asset("/Game/Characters/Heroes/Mannequin/Meshes/SKM_Manny")
    rtg_path = "/Game/Mixamo/RTG_Mixamo_To_Manny"
    rtg = unreal.load_asset(rtg_path) if EAL.does_asset_exist(rtg_path) else         AT.create_asset("RTG_Mixamo_To_Manny", "/Game/Mixamo", unreal.IKRetargeter, unreal.IKRetargetFactory())
    xc = unreal.IKRetargeterController.get_controller(rtg)
    xc.set_ik_rig(unreal.RetargetSourceOrTarget.SOURCE, rig)
    xc.set_ik_rig(unreal.RetargetSourceOrTarget.TARGET, target_rig)
    # ⭐ ONE op stack: a rerun REUSES the retargeter, and add_default_ops APPENDS a full set (Pelvis, FK, IK, Root) — measured 2026-12-31: 85 ops
    # after ~20 batches, the leg IK solved ~20 times over ⇒ bent knees, the body tilted back, the feet lifted (the 'zombie' walk). Clear first.
    try: xc.remove_all_ops()
    except Exception as e: log(f"remove_all_ops: {e}")
    try: xc.add_default_ops()
    except Exception as e: log(f"add_default_ops: {e}")
    try: xc.assign_ik_rig_to_all_ops(unreal.RetargetSourceOrTarget.TARGET, target_rig)
    except Exception as e: log(f"assign target rig to ops: {e}")
    try: xc.assign_ik_rig_to_all_ops(unreal.RetargetSourceOrTarget.SOURCE, rig)
    except Exception as e: log(f"assign source rig to ops: {e}")
    try: xc.auto_map_chains(unreal.AutoMapChainType.FUZZY, True)
    except Exception as e: log(f"auto_map_chains: {e}")
    # T-pose (Mixamo) vs A-pose (Manny): ONLY the ARMS are aligned (the mannequin's arm bones onto Mixamo's). ⚠ Measured:
    # auto_align_all_bones on both sides also re-aimed the feet — every Mixamo clip came out on the mannequin with pointed toes.
    for side in (unreal.RetargetSourceOrTarget.SOURCE, unreal.RetargetSourceOrTarget.TARGET):
        try: xc.reset_retarget_pose(xc.get_current_retarget_pose_name(side), [], side)
        except Exception as e: log(f"reset_retarget_pose {side}: {e}")
    arms = [f"{b}_{s}" for s in ("l", "r") for b in ("clavicle", "upperarm", "lowerarm", "hand")]
    try: xc.auto_align_bones(arms, unreal.RetargetAutoAlignMethod.CHAIN_TO_CHAIN, unreal.RetargetSourceOrTarget.TARGET)
    except Exception as e: log(f"auto_align_bones arms: {e}")
    # U-84 (lab S/crowdfix/mx, 2026-12-31: the Mixamo idle on the mannequin leans back, knees bent - its own Lyra idle stands straight): the job may
    # align MORE target bones onto the T-pose ("alignExtra": spine / legs, never the feet - see above)
    # U-84 MEASURED (S/crowdfix/posture.py, 2026-12-31): every Mixamo clip came out on the mannequin tipped BACK as a whole about the pelvis - the
    # trunk -10.6 deg and the shins -5.8 deg off vertical, where Lyra's own idle stands at +5.4 / +5.3 and the knee bend matches it (18 vs 20.5) - the
    # City Sample people's "tilted backwards, feet bent". The target pelvis is pitched FORWARD in the retarget pose by "pelvisLean" deg (about the
    # mannequin's lateral axis, world X; it faces +Y), so every clip stands as it was taken
    lean = float(JOB.get("pelvisLean", 10.0))   # measured default for Mixamo onto the mannequin
    if lean:
        try:
            T = unreal.RetargetSourceOrTarget.TARGET
            ref = unreal.AnimPoseExtensions.get_reference_pose(manny.get_editor_property("skeleton"))
            rp = unreal.AnimPoseExtensions.get_bone_pose(ref, "pelvis", unreal.AnimPoseSpaces.WORLD).rotation
            h = math.radians(-lean) / 2; qw = unreal.Quat(math.sin(h), 0.0, 0.0, math.cos(h))   # about world X: +Z toward +Y = forward
            ML = unreal.MathLibrary
            inv = getattr(rp, "inversed", None); inv = inv() if inv else ML.quat_inversed(rp)
            mul = getattr(ML, "multiply_quat_quat", None) or (lambda x, y: x * y)
            local = mul(mul(inv, qw), rp)
            old = xc.get_rotation_offset_for_retarget_pose_bone("pelvis", T)
            xc.set_rotation_offset_for_retarget_pose_bone("pelvis", mul(local, old), T); log(f"pelvis leaned {lean} deg forward")
        except Exception as e: log(f"pelvisLean: {e}")
    if JOB.get("alignExtra"):
        try: xc.auto_align_bones(JOB["alignExtra"], getattr(unreal.RetargetAutoAlignMethod, JOB.get("alignMethod", "CHAIN_TO_CHAIN")), unreal.RetargetSourceOrTarget.TARGET); log(f"aligned {JOB['alignExtra']}")
        except Exception as e: log(f"auto_align_bones extra: {e}")
    # ⭐ "Run IK Rig" OFF by default (2026-12-31, the "zombie" civilians): its foot goals pulled the mannequin's feet up toward the Mixamo
    # pelvis — measured on the Mixamo "Walking": the knee bent 53° at mid-stride against 31° in the clip itself (FK only: 29°, the feet on
    # the ground within 1-3 cm). Mixamo and the mannequin share proportions closely enough for FK alone. JOB "disableOps" overrides the list.
    for i in range(xc.get_num_retarget_ops()):
        xc.set_retarget_op_enabled(i, str(xc.get_op_name(i)) not in JOB.get("disableOps", ["Run IK Rig"]))
    log(f"RTG_Mixamo_To_Manny: {xc.get_num_retarget_ops()} ops {[xc.get_op_name(i) for i in range(xc.get_num_retarget_ops())]}")
    EAL.save_loaded_asset(rig); EAL.save_loaded_asset(rtg)
    # 4. retarget every animation onto SKM_Manny
    dest = JOB.get("retargetedDest", "/Game/Mixamo/Retargeted")   # U-42: a later batch into its own folder - the earlier clips stay
    if not JOB.get("retargetedDest") and EAL.does_directory_exist(dest):   # regenerate (the batch retarget does not overwrite)
        EAL.delete_directory(dest)
    for p in anims:   # a rebuild REPLACES the batch's copies (the batch retarget never overwrites: it would add suffixed copies)
        old = f"{dest}/RTG_{p.rsplit('/', 1)[-1]}"
        if EAL.does_asset_exist(old): EAL.delete_asset(old); log(f"replacing {old}")
    data = [unreal.EditorAssetLibrary.find_asset_data(p) for p in anims]
    try:
        res = unreal.IKRetargetBatchOperation.duplicate_and_retarget(
            assets_to_retarget=data, source_mesh=mesh, target_mesh=manny, ik_retarget_asset=rtg, search="", replace="",
            prefix="RTG_", suffix="", target_path=dest, include_referenced_assets=False)
    except TypeError:
        log("duplicate_and_retarget signature: " + (unreal.IKRetargetBatchOperation.duplicate_and_retarget.__doc__ or "?"))
        raise
    out = [str(a.get_editor_property("package_name")) for a in res]
    for p in out: EAL.save_asset(p, False)
    R["retargeted"] = out
    log(f"retargeted {len(out)} animations onto SKM_Manny")


try:
    main(); R["ok"] = True
except Exception:
    R["ok"] = False; R["why"] = traceback.format_exc()
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
