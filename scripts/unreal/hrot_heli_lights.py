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
        # U-104 (live 2027-01-02, the air ambulance at night: "position/ac lights and beacons are too strong" - 800 cd over 6 m painted the ground red / green):
        # a lamp is seen, its light on the ground a small glow
        dict(kind="Nav", at=(stab_x, -stab_y, stab_z), c=RED, lens=14, cd=12, r=120),
        dict(kind="Nav", at=(stab_x, stab_y, stab_z), c=GREEN, lens=14, cd=12, r=120),
        # anti-collision: red flashing on the fin top and the belly, alternating
        dict(kind="AntiCollision", at=fin, c=RED, lens=16, cd=120, r=300, hz=1.0, ph=0.0),
        dict(kind="AntiCollision", at=belly, c=RED, lens=16, cd=120, r=300, hz=1.0, ph=0.5),
        # landing light under the nose (steady; measured: 30 000 cd washed the lab's ground white in daylight)
        dict(kind="Landing", at=landing, c=WHITE, lens=18, cd=2000, r=1500),
        # the emergency beacon (HROT's Beacon group): blue flashing on the tail boom's top
        dict(kind="Beacon", at=beacon, c=BLUE, lens=16, cd=120, r=300, hz=1.5, ph=0.0),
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
    # U-104 (live 2027-01-02: "the firetruck is coming to the fire without beacons" - HROT had its Beacon group on, mask 0x10): two blue flashing
    # lenses on the cab roof's front corners, placed from the body's bounds ("auto"); the truck's own head / tail / brake lights are kept
    # the user (2027-01-02, the lab picture): "the fire truck actually has the beacons behind the crew compartment on the roof. The blue beacons, one
    # on each side" - measured on the kit's doors (front x 103..179, rear x 1..77, tops z 244; y +-90): the crew cab's roof ends at x ~0, z ~255; the
    # model's own dark-blue beacon domes sit ~35 cm ahead of that (the lab picture) - the lit lenses go ON them
    "/Game/Hrot/Vehicles/DA_Truck_FireUral.DA_Truck_FireUral": dict(lights=[
        dict(kind="Beacon", at=(30, -80, 255), c=BLUE, lens=14, cd=120, r=300, hz=1.5, ph=0.0),
        dict(kind="Beacon", at=(30, 80, 255), c=BLUE, lens=14, cd=120, r=300, hz=1.5, ph=0.5)], keep_lights=True),
}

def auto_roof_beacons(kit):
    # the cab roof = the body mesh's front 25 % - its highest vertex there is not known to Python, so the box top of the front part is taken from the
    # part's bounds; checked in the lab (the IG's light log and a picture)
    body = kit.get_editor_property("parts")[0]
    b = body.get_editor_property("mesh").get_bounds()
    t = body.get_editor_property("transform")
    o, e, sc = b.origin, b.box_extent, t.scale3d
    fx = (o.x + e.x * 0.70) * sc.x + t.translation.x   # measured (the lab): at 0.80 they floated ahead of the windscreen top
    top = (o.z + e.z) * sc.z + t.translation.z - 60.0   # measured (the lab, 2027-01-02): the box top is the body behind the cab - the cab roof is ~45 cm lower
    y = e.y * 0.55 * sc.y
    unreal.log_warning(f"heli lights: roof beacons of {kit.get_name()} at x {fx:.0f} y +-{y:.0f} z {top:.0f} (the body's box)")
    return [dict(kind="Beacon", at=(fx, -y, top), c=BLUE, lens=14, cd=120, r=300, hz=1.5, ph=0.0),
            dict(kind="Beacon", at=(fx, y, top), c=BLUE, lens=14, cd=120, r=300, hz=1.5, ph=0.5)]

GLASS = unreal.load_asset("/Game/Hrot/M_HrotVehicleGlass")
sphere = unreal.load_asset(SPHERE)
for path, job in JOBS.items():
    kit = unreal.load_asset(path)
    if not kit:
        unreal.log_warning(f"heli lights: {path} missing"); continue
    parts = [p for p in kit.get_editor_property("parts") if str(p.get_editor_property("light_kind")) in ("", "None")]   # a rerun drops its own lenses
    if job["lights"] == "auto_roof_beacons": job = dict(job, lights=auto_roof_beacons(kit))
    kinds = {d["kind"] for d in job["lights"]}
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
    if job.get("keep_lights"):   # a vehicle's own lamps (head, tail, brake) stay; only the kinds this job adds are replaced
        lights = [L for L in kit.get_editor_property("lights") if str(L.get_editor_property("light_kind")) not in kinds] + lights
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
