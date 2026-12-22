"""hrot_boat_jobs.py - U-39 (CE-12028): writes the cut / paint / kit jobs for the four boat kits AND the table sent to HROT
(docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Boat_Models.md) from ONE set of numbers.  python -I hrot_boat_jobs.py <dir>
<dir> must hold probe.json (the vendor Blueprints' components: the landing craft's parts). Then run hrot_mesh_cut.py (cutjob.json),
hrot_paint.py (paintjob.json), hrot_vehicle_kit.py (kitjob.json)."""
import json, math, sys
OUT = sys.argv[1]
V = "/Game/Hrot/Vehicles/Boats"
SIT = "/Game/Hrot/People/Anims_USSoldier/RTG_Driving_mixamo_com.RTG_Driving_mixamo_com"
HIP_STAND, HIP_SIT = 95.0, 12.0   # a person actor's origin (hips) above the floor standing / above the cushion seated (real cm)

# per boat: bounds (MODEL cm, as the vendor ships it), the yaw that turns the bow onto +X, the scale, the WATERLINE (MODEL z)
B = {
    "swift":  dict(o=(2, 1, 442), e=(940, 273, 524), yaw=180, k=0.82, wl=70,
                   real="Swift Boat (US Navy PCF Mk I, Vietnam): 15.6 m, 2 x .50 cal MG positions"),
    "sweden": dict(o=(1, -4, 400), e=(340, 1218, 400), yaw=-90, k=0.65, wl=140,
                   real="CB90-class fast combat boat with a twin 120 mm mortar turret (AMOS): ~15.9 m"),
    "lc":     dict(o=(37, 0, 218), e=(805, 245, 253), yaw=0, k=1.0, wl=110,
                   real="LCM-class landing craft (bow ramp): ~16 m, twin screws"),
    "speed":  dict(o=(21, 0, -18), e=(337, 106, 72), yaw=180, k=1.0, wl=-50,
                   real="open speedboat, ~6.7 m, driver + 4 passengers"),
}


def kit_pt(n, p):
    """a MODEL point -> the kit frame: turned (yaw), scaled about the plan centre, z from the waterline"""
    b = B[n]; k = b["k"]; a = math.radians(b["yaw"]); o = b["o"]
    dx, dy = p[0] - o[0], p[1] - o[1]
    return (round(k * (dx * math.cos(a) - dy * math.sin(a)), 1), round(k * (dx * math.sin(a) + dy * math.cos(a)), 1), round(k * (p[2] - b["wl"]), 1))


def size(n):
    b = B[n]; a = math.radians(b["yaw"]); ex, ey = b["e"][0], b["e"][1]
    L = abs(ex * math.cos(a)) + abs(ey * math.sin(a)); W = abs(ex * math.sin(a)) + abs(ey * math.cos(a))
    return round(2 * L * b["k"]), round(2 * W * b["k"]), round(2 * b["e"][2] * b["k"])


def lowest(n): return B[n]["o"][2] - B[n]["e"][2]
def lift(n): return round(-B[n]["k"] * (B[n]["wl"] - lowest(n)), 1)


def gpart(n, mesh, **kw):   # a part cut out of the boat's one mesh: placed the way the whole boat is ("ground" + "lift")
    b = B[n]; k = b["k"]; a = math.radians(b["yaw"]); o = b["o"]   # the WHOLE boat's placement (a part's own bounds would centre the part)
    loc = [round(-k * (o[0] * math.cos(a) - o[1] * math.sin(a)), 1), round(-k * (o[0] * math.sin(a) + o[1] * math.cos(a)), 1), round(-k * b["wl"], 1)]
    d = {"mesh": mesh, "loc": loc, "rot": [0, b["yaw"], 0], "scale": k}
    d.update(kw); return d


def seat(n, name, model_floor_pt, yaw=0, sit=False):
    """a seat on a MODEL floor point: the rider's hips above it (real cm), facing `yaw` in the kit frame"""
    x, y, z = kit_pt(n, model_floor_pt)
    s = {"name": name, "loc": [x, y, round(z + (HIP_SIT if sit else HIP_STAND), 1)], "rot": [0, yaw, 0]}
    if sit: s["pose"] = SIT
    return s


# ---------------- the cuts (MODEL coordinates of the vendor mesh) ----------------
SW_FWD = {"box": [[-570, -125, 495], [-300, 125, 600]], "materials": [0, 5]}   # the twin MG + its cradle (Gun, Assets_003), not the tub ring
SW_AFT = {"box": [[530, -60, 284], [740, 60, 360]], "materials": [0, 1]}       # the MG + its cradle above the pedestal (Gun, Assets_002)
SE_TUR = [[-235, -432, 372], [235, 132, 600]]                                   # the turret house
SE_GUN = [[-60, -870, 430], [60, -432, 570]]                                    # the twin barrels
CUT = {"jobs": [
    {"mesh": "/Game/Fab/Swift_Boat/swift_boat_001", "parts": [
        {"to": f"{V}/SM_Swift_GunFwd", "boxes": [SW_FWD]}, {"to": f"{V}/SM_Swift_GunAft", "boxes": [SW_AFT]},
        {"to": f"{V}/SM_Swift_Body", "boxes": [SW_FWD, SW_AFT], "invert": True}]},
    {"mesh": "/Game/Fab/Sweeden_Military_Boat/sweedenmilitaryboat", "parts": [
        {"to": f"{V}/SM_CB90_Turret", "boxes": [SE_TUR]}, {"to": f"{V}/SM_CB90_Gun", "boxes": [SE_GUN]},
        {"to": f"{V}/SM_CB90_Body", "boxes": [SE_TUR, SE_GUN], "invert": True}]}],
    "out": OUT + "/cut.json"}

# ---------------- the paint (both packs ship NO textures: flat FBX colours / white) ----------------
PAINT = {"paints": {
    "NavyGrey": {"color": [0.20, 0.22, 0.24], "roughness": 0.7, "metallic": 0.1, "specular": 0.4},
    "DeckGrey": {"color": [0.08, 0.09, 0.09], "roughness": 0.85, "metallic": 0.0, "specular": 0.3},
    "HullBlack": {"color": [0.02, 0.02, 0.02], "roughness": 0.7, "metallic": 0.0, "specular": 0.4},
    "GunMetal": {"color": [0.03, 0.03, 0.03], "roughness": 0.45, "metallic": 0.7, "specular": 0.5},
    "BoatGlass": {"color": [0.02, 0.03, 0.04], "roughness": 0.05, "metallic": 0.0, "specular": 0.9},
    "BoatMetal": {"color": [0.35, 0.35, 0.35], "roughness": 0.4, "metallic": 0.9, "specular": 0.5},
    "Cb90Green": {"color": [0.045, 0.06, 0.045], "roughness": 0.75, "metallic": 0.05, "specular": 0.35},
    "OliveBox": {"color": [0.05, 0.06, 0.03], "roughness": 0.85, "metallic": 0.0, "specular": 0.3}},
    "rules": [["SW_Gun", "GunMetal"], ["Glasses", "BoatGlass"], ["MetalPipes", "BoatMetal"], ["Antena", "NavyGrey"],
              ["Body_004", "HullBlack"], ["Body_005", "DeckGrey"], ["Assets_00[1-4]", "OliveBox"]],
    "meshes": [{"mesh": f"{V}/SM_Swift_Body", "body": "NavyGrey"}, {"mesh": f"{V}/SM_Swift_GunFwd", "body": "GunMetal"},
               {"mesh": f"{V}/SM_Swift_GunAft", "body": "GunMetal"},
               {"mesh": f"{V}/SM_CB90_Body", "body": "Cb90Green"}, {"mesh": f"{V}/SM_CB90_Turret", "body": "Cb90Green"},
               {"mesh": f"{V}/SM_CB90_Gun", "body": "Cb90Green"}],
    "out": OUT + "/paint.json"}

# ---------------- the weapons (MODEL coordinates) ----------------
W = {
    "swift_fwd": dict(boat="swift", pivot=(-401, 0, 505), muzzle=(-508, 0, 557), barrel=(-1, 0, 0), yaw=(-150, 150), pitch=(-10, 60),
                      what="twin .50 cal MG in the tub on the pilot house (a gunner stands in the tub)"),
    "swift_aft": dict(boat="swift", pivot=(600, 0, 290), muzzle=(728, 0, 334), barrel=(1, 0, 0), yaw=(-150, 150), pitch=(-10, 60),
                      what=".50 cal MG on a pedestal on the after deck, pointing aft (a gunner stands behind it)"),
}
SE_RING, SE_TRUN, SE_MUZ = (-3, -156, 372), (0, -420, 455), (0, -850, 506)   # the turret ring, the trunnion, the twin muzzles' centre

KITS = {"kits": [
    {"kit": f"{V}/DA_Boat_Swift", "damageFxScale": 0.8, "engineDeck": list(kit_pt("swift", (700, 0, 200))),
     "meshes": [gpart("swift", f"{V}/SM_Swift_Body"),
                gpart("swift", f"{V}/SM_Swift_GunFwd", aimSeat=1, aimPivot=list(W["swift_fwd"]["pivot"]), aimBarrel=[-1, 0, 0],
                      aimYaw=list(W["swift_fwd"]["yaw"]), aimPitch=list(W["swift_fwd"]["pitch"])),
                gpart("swift", f"{V}/SM_Swift_GunAft", aimSeat=2, aimPivot=list(W["swift_aft"]["pivot"]), aimBarrel=[1, 0, 0],
                      aimYaw=list(W["swift_aft"]["yaw"]), aimPitch=list(W["swift_aft"]["pitch"]))],
     "seats": [seat("swift", "driver", (-560, 0, 140)),
               seat("swift", "gunner fwd", (-330, 0, 420)),
               seat("swift", "gunner aft", (540, 0, 190), yaw=180),
               # HROT CE-13094: the M2 STATIONS operated from seats 1 / 2 (the UH-60 door-gun mechanism) - "station" seats seat no man
               {"name": "station fwd", "loc": list(kit_pt("swift", W["swift_fwd"]["pivot"])), "rot": [0, 0, 0]},
               {"name": "station aft", "loc": list(kit_pt("swift", W["swift_aft"]["pivot"])), "rot": [0, 180, 0]}]},
    {"kit": f"{V}/DA_Boat_CB90", "damageFxScale": 0.8, "engineDeck": list(kit_pt("sweden", (0, -1000, 360))),
     "turret": list(kit_pt("sweden", SE_RING)), "gun": list(kit_pt("sweden", SE_TRUN)), "turretTurn": 180,
     "muzzle": [round(0.65 * 430, 1), 0, round(0.65 * 51, 1)], "flashSize": 10,
     "meshes": [gpart("sweden", f"{V}/SM_CB90_Body"), gpart("sweden", f"{V}/SM_CB90_Turret", parent="TURRET"),
                gpart("sweden", f"{V}/SM_CB90_Gun", parent="GUN")],
     "seats": [seat("sweden", "driver", (60, 420, 230)), seat("sweden", "commander", (-60, 420, 230))]},
    {"kit": f"{V}/DA_Boat_LandingCraft", "damageFxScale": 1.0, "engineDeck": [-650, 0, 200],
     # the vendor's Blueprint parts, as placed there (all at yaw 180 / mirrored), z moved so the waterline is 0, x so the hull is centred
     "meshes": "LC_PARTS",
     "seats": [{"name": "coxswain", "loc": [-560 - 37, 0, 280 - 110 + HIP_STAND], "rot": [0, 0, 0]}] +
              [{"name": f"troop {i}", "loc": [x - 37, y, 137 - 110 + HIP_STAND], "rot": [0, 0, 0]}
               for i, (x, y) in enumerate((x, y) for x in (550, 400, 250, 100, -50, -200) for y in (-120, -40, 40, 120))]},
    {"kit": f"{V}/DA_Boat_Speed", "damageFxScale": 0.5, "engineDeck": list(kit_pt("speed", (300, 0, -20))),
     "meshes": [gpart("speed", "/Game/ShipAndSea/Meshes/SM_SpeedBoat")],
     "seats": [seat("speed", "driver", (-40, -40, -30), sit=True), seat("speed", "passenger 1", (-40, 40, -30), sit=True),
               seat("speed", "passenger 2", (230, -50, -30), sit=True), seat("speed", "passenger 3", (230, 0, -30), sit=True),
               seat("speed", "passenger 4", (230, 50, -30), sit=True)]}],
    "out": OUT + "/kits.json"}


def lc_parts(probe):
    """the landing craft from its Blueprint's components (probe.json): every static mesh part at its place; the door hinged"""
    comps = probe["/Game/Landing_Craft_2/Blueprints/BP_Landing_Craft_2.BP_Landing_Craft_2"]["comps"]
    seen, out = set(), []
    for c in comps:
        if not c.get("mesh") or c["name"] in seen: continue
        seen.add(c["name"])
        m = {"mesh": c["mesh"].split(".")[0], "loc": [c["loc"][0] - 37, c["loc"][1], c["loc"][2] - 110],
             "rot": [c["rot"][0], c["rot"][1], c["rot"][2]]}
        if c["scale"] != [1.0, 1.0, 1.0]: m["scale3"] = c["scale"]
        if "SM_Door" in c["mesh"]: m.update(openAngle=95, hingePivot=[0, 0, 0], hingeAxis=[0, 1, 0])
        out.append(m)
    return out


if __name__ == "__main__":
    probe = json.load(open(OUT + "/probe.json"))
    for k in KITS["kits"]:
        if k["meshes"] == "LC_PARTS": k["meshes"] = lc_parts(probe)
    json.dump(CUT, open(OUT + "/cutjob.json", "w"), indent=1)
    json.dump(PAINT, open(OUT + "/paintjob.json", "w"), indent=1)
    json.dump(KITS, open(OUT + "/kitjob.json", "w"), indent=1)
    T = {n: {"real": B[n]["real"], "size_LxWxH_cm": size(n), "keel_below_waterline_cm": round(B[n]["k"] * (B[n]["wl"] - lowest(n))),
             "top_above_waterline_cm": round(B[n]["k"] * (B[n]["o"][2] + B[n]["e"][2] - B[n]["wl"]))} for n in B}
    for wn, w in W.items():
        T[w["boat"]].setdefault("weapons", {})[wn] = {"what": w["what"], "pivot": kit_pt(w["boat"], w["pivot"]), "muzzle": kit_pt(w["boat"], w["muzzle"]),
                                                      "yaw_limits": w["yaw"], "pitch_limits": w["pitch"]}
    r, t = kit_pt("sweden", SE_RING), kit_pt("sweden", SE_TRUN)
    t = (round(2 * r[0] - t[0], 1), round(2 * r[1] - t[1], 1), t[2])   # the kit pose: the turret turned to face the bow (turretTurn 180)
    T["sweden"]["weapons"] = {"turret": {"what": "twin 120 mm mortar turret (AMOS-like), turret yaw 360, barrels elevate", "ring": r,
                                         "trunnion": t, "muzzle_at_yaw0_pitch0": (round(t[0] + 0.65 * 430, 1), t[1], round(t[2] + 0.65 * 51, 1))}}
    for kk in KITS["kits"]:
        T[{"DA_Boat_Swift": "swift", "DA_Boat_CB90": "sweden", "DA_Boat_LandingCraft": "lc", "DA_Boat_Speed": "speed"}[kk["kit"].rsplit("/", 1)[1]]]["seats"] = \
            [[s["name"], s["loc"]] for s in kk["seats"]]
    json.dump(T, open(OUT + "/hrot_table.json", "w"), indent=1)
    print(json.dumps(T, indent=1))
