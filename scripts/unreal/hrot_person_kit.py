"""hrot_person_kit.py — CE-4651 (U-18d): builds a UHrotPersonKit (a person body as one asset) from what hrot_person MEASURES, run in
the full Unreal EDITOR (-ExecutePythonScript; it spawns throwaway bodies to measure them).

    HROT_PERSON_KIT_JOB = { "body": "US_Soldier", "asset": "/Game/Hrot/People/DA_Person_USSoldier", "out": <json> }
                        or { "kits": [{"body", "asset"}, ...], "out" }   (U-18i: several in one run — the civilians' crowd bodies)

The kit holds: the body (Blueprint or mesh), its leader mesh's yaw and height on the actor (PersonKit.body_offsets), the components to
hide (its own gun), the rifle and where the hand holds it (PersonKit.weapon_at_hand — the grip through the shared aim pose), the two
sides' camouflage, and the CLIP TABLE by role (the role names are HrotDpsPeople's: "<Rifle|Unarmed>.<Stand|Crouch|Prone>.<Idle|Walk|Run>",
"Upper.Ready", "Upper.Aimed", "Death.<Stand|Crouch|Prone>", "Dying", "Transition.CrouchToProne", "Phone", "Gesture.Wave",
"Gesture.Throw", "Action.Fire" (additive), "Hit.Front"). A role whose clip the body lacks is left out — the run time falls back (HrotDpsPeople::Fallback).
"""
import json, os, sys, time, traceback
import unreal

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hrot_person

JOB = json.load(open(os.environ["HROT_PERSON_KIT_JOB"], encoding="utf-8-sig"))
R = {"log": []}

# the shoulder tube (the vehicle lab's, scratchpad unreal/rpg/job.json "launcher": the Fab RPG-7, measured there by eye on a soldier)
LAUNCHER = {"mesh": "/Game/Fab/RPG7/rpg7/StaticMeshes/rpg7.rpg7", "scale": 1.5, "back": 70, "up": 8}
# role → clip name (regex, full match, in the body's clip folder) — the body's clips are retargeted copies (retarget.py)
PISTOL = "/Game/Hrot/Weapons/Pistol9mm/SM_Pistol9mm_Pistol"   # U-77
UNARMED_WALK = 1.55   # U-79: m/s, the Mixamo walk's own pace (150 cm per 0.967 s cycle); 0 = WalkSpeed
ROLES = {
    "Rifle.Stand.Idle": "MM_Rifle_Idle_Hipfire", "Rifle.Stand.Walk": "MF_Rifle_Walk_Fwd", "Rifle.Stand.Run": "MF_Rifle_Jog_Fwd",
    "Rifle.Crouch.Idle": "MM_Rifle_Crouch_Idle", "Rifle.Crouch.Walk": "MM_Rifle_Crouch_Walk_Fwd",
    "Rifle.Prone.Idle": "RTG_Prone_Idle.*", "Rifle.Prone.Walk": "RTG_Prone_Forward.*",
    "Unarmed.Stand.Idle": "RTG_Neutral_Idle.*", "Unarmed.Stand.Walk": "RTG_Civilian_Walking.*",   # U-79: the Mixamo "Walking" (Y Bot, with skin) - Lyra's looked like a zombie
    "Unarmed.Stand.Run": "MM_Unarmed_Jog_Fwd",
    "Unarmed.Crouch.Idle": "MM_Unarmed_Crouch_Idle", "Unarmed.Crouch.Walk": "MM_Unarmed_Crouch_Walk_Fwd",
    "Unarmed.Prone.Idle": "RTG_Prone_Idle.*", "Unarmed.Prone.Walk": "RTG_Prone_Forward.*",
    "Upper.Ready": "MM_Rifle_Idle_Hipfire", "Upper.Aimed": "MM_Rifle_Idle_ADS",
    "Death.Stand": "RTG_Death_From_The_Front.*", "Death.Crouch": "RTG_Crouch_Death.*", "Death.Prone": "RTG_Prone_Death.*",
    "Dying": "RTG_Dying.*", "Transition.CrouchToProne": "RTG_Crouch_To_Prone.*",
    "Phone": "RTG_Talking_On_Phone.*", "Phone.1": "RTG_Phone_Talking.*", "Phone.Pace": "RTG_Phone_Pacing.*", "Gesture.Cuffed": "RTG_Cuffed_Standing.*", "Gesture.Punch": "RTG_Punching.*", "Hit.Punch": "RTG_Hit_By_Punch.*",  # U-82
    "Gesture.Wave": "RTG_Waving.*", "Gesture.Throw": "RTG_Throw.*",
    # U-83 (user 2026-12-31: "emotive gestures for civilians and crowd"): yelling, the shaken fist, cheering, two waves, the angry point, four
    # talks, arguing; and the walk with a shopping bag in the right hand (HeldItem Bag)
    "Gesture.Yell": "RTG_Yelling_Out.*", "Gesture.YellAngry": "RTG_Yelling_Angry.*", "Gesture.ShakeFist": "RTG_Shake_Fist.*", "Gesture.Cheer": "RTG_Cheering.*",
    "Gesture.Wave.1": "RTG_Wave_One.*", "Gesture.WaveBoth": "RTG_Wave_Both.*", "Gesture.Point": "RTG_Angry_Point.*", "Gesture.Argue": "RTG_Arguing.*",
    "Talk.0": "RTG_Talking_1.*", "Talk.1": "RTG_Talking_2.*", "Talk.2": "RTG_Talking_3.*", "Talk.3": "RTG_Talking_4.*", "Bag.Walk": "RTG_Bag_Walking.*",
    "Gesture.PointBack": "RTG_Point_Back.*", "Gesture.PointForward": "RTG_Point_Forward.*", "Talk.4": "RTG_Agreeing.*", "Medic.Cpr": "RTG_Cpr.*",   # U-84
    "Gesture.PickThrow": "RTG_Pick_And_Throw.*",
    # ⚠ 2027-01-01: "RTG_Car_Enter.*" took the first name in sorted order - RTG_Car_Enter_AmbPass_... once the variants existed (U-89)
    "Car.Enter": "RTG_Car_Enter(_mixamo_com)?", "Car.Exit": "RTG_Car_Exit(_mixamo_com)?", "Car.RemoveDriver": "RTG_Car_Remove_Driver.*", "Hit.Punch.1": "RTG_Hit_Reaction_Punch2.*",   # U-86
    # U-89: the boarding lab's variant clips (hrot_lowcar.py bakes them per vehicle; hrot_board_table.py names them per door)
    **{f"Board.{d}.{v}": f"RTG_Car_{d}_{v}_mixamo_com" for d in ("Enter", "Exit")
       for v in ("Low", "LowPass", "Rear", "RearCuffed", "StepUp", "StepUpPass", "HMMWV", "HMMWVPass", "HMMWVRear", "Amb", "AmbPass", "Climb")},
    "Gesture.HandsUp": "RTG_Wave_Both.*",   # U-86 (user: "for surrender ... cut just that part with hands up, not waving"): ONE frame of it, held (HrotDpsPeople::HandsUpFrame)   # U-85: a rioter picks a stone off the ground and throws it
    "Action.Fire": "MM_Rifle_Fire", "Hit.Front": "MM_HitReact_Front_Hvy_01",   # U-18e: the kick (an ADDITIVE clip) and the flinch
    # U-42 (DD-045): the user's Mixamo climbs, picked from the contact sheet (animlab --only climb-*): up / down a ladder (down = reversed);
    # OUT of a trench = "Climbing (2)" - leaning onto the hands and swinging a leg over (user: "crawl over the rim ... ideal for climbing out of
    # trenches and holes"); IN = "Climbing Down" - lowered from a crouch on the lip; the SLIDE = "Climbing Down (1)" - the body stretched out
    # flat (user: "sliding down good for going down steep hills": no HROT state for it yet)
    "Cross.Ladder": "RTG_Climbing_Ladder_mixamo.*", "Cross.ClimbOut": "RTG_Climbing_2_mixamo.*", "Cross.ClimbIn": "RTG_Climbing_Down_mixamo.*",
    "Cross.Slide": "RTG_Climbing_Down_1_mixamo.*",
    # U-46 (user 2026-12-22: "play step out of a trench.fbx ... it ends just before the crawling over the lip, where it could blend into the prone
    # posture on the top"): the climb OUT of a trench - feet on the wall, hands on the lip, pulling up to the rim
    "Cross.TrenchOut": "RTG_Step_Out_Of_Trench.*",
    # U-46 (user 2026-12-22: "took the animation from frame 46 ... raised hands to shoulder level ... the final left-leg-up-over-the-rim ... for the
    # last phase of up climbing on the ladder when almost on the top"): the leg over the rim - it ends with the standing foot still below
    "Cross.RimStep": "RTG_Step_Over_The_Rim.*",
    # U-46 (user 2026-12-22: "final-phase-of-climb-up-over-rim-to-crouch.fbx is even better - ends up in crouch which looks realistic - might be
    # used for the trench climb"): up over the rim and into a crouch on the top
    "Cross.RimCrouch": "RTG_Rim_To_Crouch.*",
    # U-43: swimming (HROT DESIGN_Water_And_Boats §5 - not on the wire yet): moving, and treading water in place
    "Swim.Move": "RTG_Swimming.*", "Swim.Tread": "RTG_Treading_Water.*",
    # U-49 (DD-047; the user's Mixamo clips 2026-12-22, "hanging-parachuting and hanging-rope animation"): under a canopy (hands up on the risers),
    # sliding down a fast rope; the ejected pilot SITS - one held frame of Sitting Idle ("he does not steer his parachute")
    "Descent.Hang": "RTG_Hanging-parachute.*",
    # the free-fall ARCH (user 2026-12-22: "the same animation as for the dead soldier who is laying on the ground face down"): the prone death, held lying
    "Descent.Arch": "RTG_Prone_Death.*", "Descent.Rope": "RTG_Hanging-rope.*", "Descent.Seated": "RTG_Sitting-Idle.*",
    # U-69 (user 2026-12-29: "animations laying for wounded people" · "usable as a medic treating the wounded lying patient" · "the Laying Sleeping
    # might fit also the laying on the medical stretcher"): the user's Mixamo set. A man DOWN but alive (HROT Incapacitated) lies in one of the six
    # Wounded.Lying.<k> loops, picked by his entity id so a group of casualties does not move in step
    "Wounded.Lying.0": "RTG_Laying_Breathless.*", "Wounded.Lying.1": "RTG_Laying_Nodding.*", "Wounded.Lying.2": "RTG_Laying_Moaning.*",
    "Wounded.Lying.3": "RTG_Writhing_In_Pain.*", "Wounded.Lying.4": "RTG_Picking_At_Shirt.*", "Wounded.Lying.5": "RTG_Laying_Idle.*",
    "Wounded.Seizure": "RTG_Tonic_Seizure.*", "Wounded.Dying": "RTG_Dying_Lying.*", "Wounded.Unconscious": "RTG_Sleeping_Idle.*",
    "Wounded.Stretcher": "RTG_Laying_Sleeping.*",   # lying on a stretcher (HROT CarryMode Stretcher)
    "Medic.Treat": "RTG_Medic_Treating.*",          # kneeling over a casualty (a tree-planting clip) - HROT's Treating gesture, when it exists
    # U-70 (user 2026-12-29: shocked people walking out of a blast scene before they drop; falling; face down; lying; injured walking; a second
    # treating clip). Shock.Walk.<id % 3> = a civilian CASUALTY on his feet; Fall.Trip = down while moving, then Wounded.FaceDown;
    # Transition.LieDown = Idle To Situp played BACKWARDS (a casualty standing still lowers himself onto his back)
    "Shock.Walk.0": "RTG_Walking-uncontrolled.*", "Shock.Walk.1": "RTG_Drunk_Walking_Turn.*", "Shock.Walk.2": "RTG_Walking-drunk-2.*",
    "Fall.Trip": "RTG_Tripping.*", "Wounded.FaceDown": "RTG_lying-face-down.*", "Wounded.Lying.6": "RTG_Laying-head-tilted-up.*",
    "Transition.LieDown": "RTG_Idle_To_Situp.*", "Wounded.Walk": "RTG_Walking-broken-leg.*", "Medic.Treat.1": "RTG_Working_On_Device.*",
    # U-75 (user 2026-12-30: "HROT supports a man carrying another man ... a man who carries someone on both hands and walking, and the guy being
    # carried" - a Mixamo pair, one take): Carry.Walk = the carrier (HROT CarryRole Carrying), Carry.Carried = the casualty in his arms, then (its
    # second part) laid down - the client plays its parts by time (HrotDpsPeople)
    "Carry.Walk": "RTG_Carry_Walking.*", "Carry.Stand": "RTG_Carry_Standing.*", "Carry.Carried": "RTG_Being_Carried.*",
    "Carry.PutDown": "RTG_Placement_Carrier.*", "Carry.LaidDown": "RTG_Placement_Carried.*",   # U-75: the matched put-down pair (Mixamo Tender Placement)
    "Carry.PickUp": "RTG_Lifting_Object.*",   # U-75: the carrier lifts him (the casualty plays Carry.LaidDown backwards)
    "GetUp.Shocked": "RTG_Getting_Up_Shocked.*",   # U-75: back on his feet after being knocked down (HROT EffectState.KnockedDownUntil)
    # U-76 (user 2026-12-30: "now we play just smooth heading change with frozen posture which looks weird"): turning on the spot with the weapon
    # aimed, per stance and side - looped while HROT turns him (HrotDpsPeople: the yaw rate)
    "Rifle.Stand.TurnL": "RTG_Turn_Stand_Left.*", "Rifle.Stand.TurnR": "RTG_Turn_Stand_Right.*",
    "Rifle.Crouch.TurnL": "RTG_Turn_Crouch_Left.*", "Rifle.Crouch.TurnR": "RTG_Turn_Crouch_Right.*",
    "Rifle.Prone.TurnL": "RTG_Turn_Prone_Left.*", "Rifle.Prone.TurnR": "RTG_Turn_Prone_Right.*",
    # U-77 (user 2026-12-30: "do we have a way how to render the police officer with pistol?"): HROT's PersonState.HeldLook = Pistol - Lyra's pistol set
    # (hip, aimed, crouched, jog, fire) and the user's Mixamo "Pistol - lowered" (its first frame: the police low ready) and "Pistol kneeling aim";
    # walking with it lowered = the plain walk, the pistol in one hand (no two-handed walk found)
    "Pistol.Stand.Idle": "MM_Pistol_Idle_Hipfire", "Pistol.Stand.Aimed": "MM_Pistol_Idle_ADS",
    "Pistol.Stand.Lowered": "RTG_Pistol_Lowered.*", "Pistol.Stand.Draw": "RTG_Drawing_Gun.*", "Pistol.Crouch.Aimed": "RTG_Pistol_Kneeling_Aim.*",
    "Pistol.Stand.Walk": "RTG_Civilian_Walking.*", "Pistol.Stand.Run": "MM_Pistol_Jog_Fwd",
    "Pistol.Crouch.Idle": "MM_Pistol_Crouch_Idle", "Pistol.Crouch.Walk": "MM_Pistol_Crouch_Walk_Fwd",
    "Pistol.Fire": "MM_Pistol_Fire",
}


def log(m):
    m = f"{m}"; unreal.log_warning(f"[HROT-PKIT] {m}"); R["log"].append(m)


def build(body, path):
    kit_tools = hrot_person.PersonKit(log)
    EAL = unreal.EditorAssetLibrary
    folder, name = path.rsplit("/", 1)
    # every property is set below, so the kit is defined HERE, never by a stale value. ⚠ measured: deleting the existing asset failed
    # silently (it is loaded) and create_asset then returned None — so an existing kit is updated in place
    kit = unreal.load_asset(path) if EAL.does_asset_exist(path) else \
        unreal.AssetToolsHelpers.get_asset_tools().create_asset(name, folder, unreal.HrotPersonKit, unreal.DataAssetFactory())
    if kit is None: raise RuntimeError("cannot create or load " + path)

    # the body and its placement on the actor
    if body in hrot_person.BODY_MESHES:
        mesh = unreal.load_asset(hrot_person.BODY_MESHES[body][0])
        kit.set_editor_property("body_mesh", mesh)
        yaw_off, dz = hrot_person.BODY_MESHES[body][2], 0.0
        probe = hrot_person.spawn(unreal.SkeletalMeshActor, (0, 0, -40000)); probe.skeletal_mesh_component.set_skeletal_mesh_asset(mesh)
        leader = probe.skeletal_mesh_component
    else:
        cls = EAL.load_blueprint_class(hrot_person.body_of(body)[0])
        kit.set_editor_property("body_class", cls)
        yaw_off, dz = kit_tools.body_offsets(cls)
        probe = hrot_person.spawn(cls, (0, 0, -40000)); leader = hrot_person.body_component(probe)
    kit.set_editor_property("yaw_offset", float(yaw_off)); kit.set_editor_property("z_offset", float(dz))
    kit.set_editor_property("hide_components", [unreal.Name(n) for n in hrot_person.BODY_HIDE.get(body, [])])

    # the rifle in the hand: the same rule as PersonKit.set_weapon (Lyra's yaw −90, the grip moved through the shared aim pose)
    turn = unreal.Transform(rotation=unreal.Rotator(roll=0, pitch=0, yaw=-90))
    if body is None and leader.does_socket_exist("weapon_r"): sock, off = "weapon_r", turn
    else: sock, off = hrot_person.HAND.get(body, "hand_r"), turn * kit_tools.weapon_at_hand(leader, body)
    probe.destroy_actor()
    kit.set_editor_property("rifle", unreal.load_asset(hrot_person.HELD["rifle"]))
    kit.set_editor_property("weapon_socket", unreal.Name(sock)); kit.set_editor_property("weapon_offset", off)
    # U-79: the civilians' walk (Mixamo "Walking", Unarmed.Stand.Walk) moves 150 cm per 0.967 s cycle = 1.55 m/s (measured on the mannequin's copy: its
    # hips' travel; a body's copy carries it on its root or not at all - so it is set here, not by hrot_kit_speeds' root travel)
    kit.set_editor_property("unarmed_walk_speed", UNARMED_WALK)
    # U-77 — the PISTOL (HROT HeldLook Pistol): the 9mm C10 (TORI106, CC-BY; 19 cm, its barrel +X, grip under it) put into Lyra's pistol frame
    # (SK_Pistol: barrel +Y, the hand's Grip socket at its origin) - turned 90 deg, its palm point (x -5, z 4 cm: measured on the mesh) onto that
    # origin - then held on the SAME weapon_r rule as the rifle (Lyra's two guns share it)
    pist = unreal.load_asset(PISTOL)
    if pist:
        fit = unreal.Transform(location=unreal.Vector(0, 5, -4), rotation=unreal.Rotator(roll=0, pitch=0, yaw=90))
        kit.set_editor_property("pistol", pist); kit.set_editor_property("pistol_offset", fit * off)
    # U-18f — the shoulder TUBE: the vehicle lab's shoulder_launcher rule, measured once here instead of on a posed soldier — the tube along
    # the rifle's barrel line (its Y axis onto the barrel), its middle `back` cm behind the rifle's muzzle and `up` cm above the barrel, in
    # the RIFLE's frame (the muzzle socket is the rifle mesh's own: independent of the pose), then composed with the rifle's grip
    L = LAUNCHER
    probe = hrot_person.spawn(unreal.SkeletalMeshActor, (0, 0, -45000)); rc = probe.skeletal_mesh_component
    rc.set_skeletal_mesh_asset(unreal.load_asset(hrot_person.HELD["rifle"]))
    M = rc.get_socket_transform("Muzzle", unreal.RelativeTransformSpace.RTS_COMPONENT); probe.destroy_actor()
    fwd = M.rotation.get_axis_x(); up = M.rotation.get_axis_z(); fwd.normalize(); up.normalize()
    k = float(L["scale"]); sm = unreal.load_asset(L["mesh"]); b = sm.get_bounds()
    rot = unreal.MathLibrary.make_rot_from_yz(fwd, up)
    centre = M.translation - fwd * float(L["back"]) + up * float(L["up"])
    loc = centre - rot.quaternion().rotate_vector(b.origin * k)
    in_rifle = unreal.Transform(location=loc, rotation=rot, scale=unreal.Vector(k, k, k))
    kit.set_editor_property("launcher", sm); kit.set_editor_property("launcher_offset", unreal.MathLibrary.compose_transforms(in_rifle, off))
    log(f"tube {sm.get_name()} on the shoulder: {L['back']} cm behind the rifle's muzzle, {L['up']} cm above, x{k}")
    log(f"{body}: yaw offset {yaw_off:.1f}, z offset {dz:.1f}, rifle at {sock}")

    # the sides' camouflage
    slots = hrot_person.SIDE_SLOTS.get(body, [])
    if slots:
        kit.set_editor_property("side_materials", {s: kit_tools.side_material(s) for s in ("A", "B")})
        kit.set_editor_property("side_slots", [unreal.Name(s) for s in slots])

    # the clip table
    clips, missing = {}, []
    for role, rx in ROLES.items():
        n, a = kit_tools.resolve(rx, body)
        if a: clips[unreal.Name(role)] = a
        else: missing.append(role)
    kit.set_editor_property("clips", clips)
    R.setdefault("kits", {})[path] = {"roles": len(clips), "missing": missing}
    R["roles"] = {str(k): v.get_name() for k, v in clips.items()}; R["missing"] = missing
    log(f"{len(clips)} roles, missing {missing}")
    EAL.save_loaded_asset(kit, False)
    R["asset"] = path


S = {"done": False, "handle": None}


def tick(dt):
    if S["done"]: return
    S["done"] = True
    try:
        unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).new_level("/Game/Maps/PersonKitTmp") if not unreal.EditorAssetLibrary.does_asset_exist("/Game/Maps/PersonKitTmp") else None
        for k in (JOB.get("kits") or [JOB]): build(k["body"], k["asset"])   # U-18i: several kits in one editor run
        R["ok"] = True
    except Exception:
        R["ok"] = False; R["why"] = traceback.format_exc()
    json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
    unreal.unregister_slate_post_tick_callback(S["handle"])
    unreal.SystemLibrary.quit_editor()


S["handle"] = unreal.register_slate_post_tick_callback(tick)
unreal.EditorPythonScripting.set_keep_python_script_alive(True)
