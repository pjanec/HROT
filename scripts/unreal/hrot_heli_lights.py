# U-96 (user, 2027-01-01, lc-showcase-air-ambulance live): "helicopters (police, rescue, newspaper) have no position light/flashing beacon visible"
# · "if the ADAC helicopter has interior, it would be nice to make its glass transparent" · "adac heli has weird location & orientation of seats".
# Edits the three helicopter kits IN PLACE (their parts stay): drops the lights / glowing lenses of an earlier run of this script, then adds
# HROT's light groups by KIND (DPS_TkbType: Nav, AntiCollision, Landing, Searchlight, Beacon) as glowing lenses + point lights; optionally swaps a
# body material slot for glass and rewrites seats. Positions measured on the hull meshes (cm, kit frame: x forward, +y RIGHT, z up from the skids).
# Run: UnrealEditor-Cmd <uproject> -run=pythonscript -script=scripts/unreal/hrot_heli_lights.py -nullrhi -unattended   (clear read-only first)
import unreal

SPHERE = "/Engine/BasicShapes/Sphere.Sphere"   # 100 cm across
RED, GREEN, WHITE, BLUE = (1, 0.02, 0.01), (0.05, 1, 0.1), (1, 1, 0.95), (0.05, 0.2, 1)

def heli(stab_x, stab_y, stab_z, fin, belly, landing, beacon):
    return [
        # position lights on the horizontal stabiliser's tips: red left, green right (steady)
        dict(kind="Nav", at=(stab_x, -stab_y, stab_z), c=RED, lens=14, cd=80, r=250),
        dict(kind="Nav", at=(stab_x, stab_y, stab_z), c=GREEN, lens=14, cd=80, r=250),
        # anti-collision: red flashing on the fin top and the belly, alternating
        dict(kind="AntiCollision", at=fin, c=RED, lens=16, cd=800, r=600, hz=1.0, ph=0.0),
        dict(kind="AntiCollision", at=belly, c=RED, lens=16, cd=800, r=600, hz=1.0, ph=0.5),
        # landing light under the nose (steady; measured: 30 000 cd washed the lab's ground white in daylight)
        dict(kind="Landing", at=landing, c=WHITE, lens=18, cd=2000, r=1500),
        # the emergency beacon (HROT's Beacon group): blue flashing on the tail boom's top
        dict(kind="Beacon", at=beacon, c=BLUE, lens=16, cd=800, r=600, hz=1.5, ph=0.0),
    ]

JOBS = {
    "/Game/Hrot/Vehicles/DA_Air_EC135.DA_Air_EC135": dict(
        lights=heli(-288, 142, 136, (-436, 0, 399), (150, 0, 88), (380, 0, 88), (-200, 0, 204)),
        glass_slot="Mat1Mat",   # the windows: an opaque paint coloured light blue
        # seats 0 / 1 the modelled pilots (user: "please keep the original pilots in the ec135"); 2 / 3 the cabin, hips at ~150 cm (measured
        # in the seat lab: the old z 75 sat everyone at the skids)
        seats=[dict(at=(365, 45, 160), modelled=True), dict(at=(365, -45, 160), modelled=True),
               dict(at=(150, -50, 150)), dict(at=(150, 50, 150))]),
    "/Game/Hrot/Vehicles/DA_Air_PoliceHeli.DA_Air_PoliceHeli": dict(
        lights=heli(-279, 156, 169, (-470, 1, 380), (250, 0, 60), (430, 0, 48), (-150, 0, 206))),
    "/Game/Hrot/Vehicles/Standard/DA_Air_NewsHeli.DA_Air_NewsHeli": dict(
        lights=heli(-250, 129, 171, (-460, 0, 334), (250, 0, 44), (400, 0, 44), (-150, 0, 203))),
}

GLASS = unreal.load_asset("/Game/Hrot/M_HrotVehicleGlass")
sphere = unreal.load_asset(SPHERE)
for path, job in JOBS.items():
    kit = unreal.load_asset(path)
    if not kit:
        unreal.log_warning(f"heli lights: {path} missing"); continue
    parts = [p for p in kit.get_editor_property("parts") if str(p.get_editor_property("light_kind")) in ("", "None")]   # a rerun drops its own lenses
    lights = [l for l in kit.get_editor_property("lights") if str(l.get_editor_property("light_kind")) in ("", "None")]
    for d in job["lights"]:
        p = unreal.HrotVehiclePart()
        p.set_editor_property("mesh", sphere)
        s = d["lens"] / 100.0
        p.set_editor_property("transform", unreal.Transform(unreal.Vector(*d["at"]), unreal.Rotator(0, 0, 0), unreal.Vector(s, s, s)))
        p.set_editor_property("light_kind", d["kind"])
        p.set_editor_property("glow_colour", unreal.LinearColor(*d["c"], 1))
        p.set_editor_property("flash_hz", float(d.get("hz", 0))); p.set_editor_property("flash_phase", float(d.get("ph", 0)))
        parts.append(p)
        L = unreal.HrotVehicleLight()
        L.set_editor_property("at", unreal.Vector(*d["at"]))
        L.set_editor_property("intensity", float(d["cd"])); L.set_editor_property("radius", float(d["r"]))
        L.set_editor_property("colour", unreal.LinearColor(*d["c"], 1))
        L.set_editor_property("light_kind", d["kind"])
        L.set_editor_property("flash_hz", float(d.get("hz", 0))); L.set_editor_property("flash_phase", float(d.get("ph", 0)))
        lights.append(L)
    if job.get("glass_slot") and GLASS:
        body = parts[0]
        mesh = body.get_editor_property("mesh")
        names = [str(m.material_slot_name) for m in mesh.static_materials]
        i = names.index(job["glass_slot"])
        mats = list(body.get_editor_property("materials"))
        while len(mats) <= i: mats.append(mesh.static_materials[len(mats)].material_interface)   # the slots before it keep their own
        mats[i] = GLASS
        body.set_editor_property("materials", mats)
        parts[0] = body
    kit.set_editor_property("parts", parts)
    kit.set_editor_property("lights", lights)
    if "seats" in job:
        seats = list(kit.get_editor_property("seats"))
        for i, d in enumerate(job["seats"]):
            st = seats[i]
            st.set_editor_property("offset", unreal.Transform(unreal.Vector(*d["at"]), unreal.Rotator(0, 0, 0), unreal.Vector(1, 1, 1)))
            st.set_editor_property("modelled", bool(d.get("modelled", False)))
            seats[i] = st
        kit.set_editor_property("seats", seats)
    ok = unreal.EditorAssetLibrary.save_loaded_asset(kit, False)
    unreal.log(f"heli lights: {path}: {len(job['lights'])} lights, glass {job.get('glass_slot')}, seats {len(job.get('seats', []))}, saved {ok}")
