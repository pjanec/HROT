"""hrot_taxi_kit.py - U-94 (user 2027-01-01: "the taxi is something pretty easy to do, like recoloring the car into a yellow color, removing the police
labels ... so that we can reuse the same model with the same doors, with the same fine-tuned animations"): the TAXI kit made from the police cruiser -
the SAME meshes, door cuts, hinges and seats (so the boarding lab's cruiser rows fit it: hrot_board_table.py ALIAS), the livery texture repainted
(the cruiser's Mat3: its black / white panels and every POLICE label) and the roof beacons left out. Commandlet:

    HROT_TAXI_JOB = {"yellow": <png: the repainted livery>, "out": <json>}
    UnrealEditor-Cmd <project> -run=pythonscript -script=scripts/unreal/hrot_taxi_kit.py -nullrhi -unattended
"""
import json, os, traceback
import unreal

JOB = json.load(open(os.environ["HROT_TAXI_JOB"], encoding="utf-8-sig"))
EAL = unreal.EditorAssetLibrary
R = {"log": []}
SRC_KIT, DST_KIT = "/Game/Hrot/Vehicles/DA_Car_PoliceCruiser", "/Game/Hrot/Vehicles/DA_Car_Taxi"
DEST = "/Game/Hrot/Vehicles/Taxi"


def log(m):
    unreal.log_warning(f"[HROT-TAXI] {m}"); R["log"].append(m)


try:
    # 1. the yellow livery as the taxi's own texture
    task = unreal.AssetImportTask()
    task.filename = JOB["yellow"]; task.destination_path = DEST; task.destination_name = "T_Taxi_Livery"
    task.automated = True; task.replace_existing = True; task.save = True
    unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])
    tex = unreal.load_asset(f"{DEST}/T_Taxi_Livery")
    if not tex: raise RuntimeError("the livery texture did not import")
    src = unreal.load_asset(SRC_KIT)
    # 2. the cruiser's livery material: the instance whose texture is the cruiser's Mat3
    swap = {}
    for part in src.get_editor_property("parts"):
        mesh = part.get_editor_property("mesh")
        mats = list(part.get_editor_property("materials")) or ([mesh.get_material(i) for i in range(len(mesh.get_editor_property("static_materials")))] if mesh else [])
        for m in mats:
            if not isinstance(m, unreal.MaterialInstanceConstant) or m.get_path_name() in swap: continue
            for tp in m.get_editor_property("texture_parameter_values"):
                t = tp.get_editor_property("parameter_value")
                if t and t.get_name().endswith("_Mat3"):
                    name = "MI_Taxi_Livery"
                    path = f"{DEST}/{name}"
                    if EAL.does_asset_exist(path): mi = unreal.load_asset(path)
                    else: mi = EAL.duplicate_asset(m.get_path_name(), path)
                    unreal.MaterialEditingLibrary.set_material_instance_texture_parameter_value(mi, tp.get_editor_property("parameter_info").get_editor_property("name"), tex)
                    EAL.save_loaded_asset(mi, False)
                    swap[m.get_path_name()] = mi
                    log(f"livery {m.get_name()} ({t.get_name()}) -> {name}")
    if not swap: raise RuntimeError("no livery material (a Mat3 texture) on the cruiser's parts")
    # 3. the kit: the cruiser's, beacons out, the livery swapped on every part that uses it
    # ⚠ measured: deleting a kit that is loaded fails and duplicate_asset then returns None - an existing taxi kit is REFILLED from the cruiser
    kit = unreal.load_asset(DST_KIT) if EAL.does_asset_exist(DST_KIT) else EAL.duplicate_asset(SRC_KIT, DST_KIT)
    if EAL.does_asset_exist(DST_KIT):
        for prop in ("parts", "lights", "seats", "flash_size", "damage_fx_scale"):
            try: kit.set_editor_property(prop, src.get_editor_property(prop))
            except Exception as e: log(f"copy {prop}: {e}")
    parts, dropped = [], []
    for part in kit.get_editor_property("parts"):
        if str(part.get_editor_property("light_kind")) == "Beacon": dropped.append(part.get_editor_property("mesh").get_name()); continue
        mesh = part.get_editor_property("mesh")
        mats = list(part.get_editor_property("materials")) or ([mesh.get_material(i) for i in range(len(mesh.get_editor_property("static_materials")))] if mesh else [])
        if any(m and m.get_path_name() in swap for m in mats):
            part.set_editor_property("materials", [swap.get(m.get_path_name(), m) if m else m for m in mats])
        parts.append(part)
    # U-94 b (user: "yes" to the sign and the push bar): the taxi's OWN body (the cruiser's without its push bar, its own materials, the livery
    # yellow - hrot_kit_assets from the export) and the roof sign: a box lit as HROT's TaxiSign light kind (10, DESIGN_Taxi_Service) + its text plates
    body = unreal.load_asset(f"{DEST}/SM_Taxi_Body")
    if body:
        for part in parts:
            m = part.get_editor_property("mesh")
            if m and m.get_name().endswith("_Body"): part.set_editor_property("mesh", body); part.set_editor_property("materials", [])
        log("the body: SM_Taxi_Body (no push bar)")
    box, text = unreal.load_asset(f"{DEST}/SM_Taxi_SignBox"), unreal.load_asset(f"{DEST}/SM_Taxi_SignText")
    if box:
        sign = unreal.HrotVehiclePart(); sign.set_editor_property("mesh", box)
        sign.set_editor_property("light_kind", "TaxiSign"); sign.set_editor_property("glow_colour", unreal.LinearColor(0.55, 0.40, 0.08, 1.0))
        parts.append(sign); log("the roof sign: lit as TaxiSign")
    if text:
        t = unreal.HrotVehiclePart(); t.set_editor_property("mesh", text); parts.append(t)
    kit.set_editor_property("parts", parts)
    lights = list(kit.get_editor_property("lights"))   # its point lights: the beacon's go with the beacons
    kept = [l for l in lights if str(l.get_editor_property("light_kind")) != "Beacon"]
    kit.set_editor_property("lights", kept)
    log(f"lights: {len(kept)} of {len(lights)} kept")
    EAL.save_loaded_asset(kit, False)
    log(f"{DST_KIT}: {len(parts)} parts, beacons left out {dropped}")
    R["ok"] = True
except Exception:
    R["ok"] = False; R["why"] = traceback.format_exc(); log(R["why"])
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
