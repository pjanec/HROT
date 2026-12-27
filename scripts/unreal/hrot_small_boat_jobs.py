"""hrot_small_boat_jobs.py - U-50: the kit jobs (hrot_vehicle_kit.py) for the four Sketchfab small boats AND the table sent to HROT
(docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Small_Boats.md) from ONE set of numbers.   python hrot_small_boat_jobs.py <dir>

The meshes come from hrot_gltf_kit.py (bow on +X, the lowest point at z 0) + hrot_kit_assets.py: /Game/Hrot/Vehicles/<Name>/SM_<Name>_Body.
Every number here is in HROT's boat frame: x FORWARD, y LEFT (port), z UP, metres, origin mid-length / mid-beam ON THE WATER LINE.
A seat's z is the rider's HIPS (HROT's seat point, as the IG's other boats): standing = floor + 0.95, seated = cushion / tube top + 0.12.
The kit wants Unreal cm with y = -HROT y."""
import json, os, sys

SIT = "/Game/Hrot/People/Anims_USSoldier/RTG_Driving_mixamo_com.RTG_Driving_mixamo_com"
HIP_STAND, HIP_SIT = 0.95, 0.12
# ⭐ the seat is the rider ACTOR's place: the live soldier kit's origin is his hips, he faces +X at seat yaw 0 (as the stag's, the speedboat's).
# ⚠ picture it in hrot_vehiclelab.py with the person body "US_Soldier" (the same actor); the default mannequin is spawned feet-first, facing +Y.

# per boat: the mesh name, the WATER LINE above the mesh's lowest point (m), the measured box (water-line frame) and the seats
# seat: (name, x, y, surface z, "stand" | "sit")  - surface = the floor a man stands on / the cushion or tube top he sits on
BOATS = {
    "RHIB7": dict(
        real="US Navy 7 m RHIB (a DDG-51's boat): GRP hull, inflatable collar, centre console, inboard diesel + stern drive",
        credit='"navy Boat v2" by PVE-visp, CC-BY 4.0', role="the ASSAULT RHIB (TKB 131): a coxswain, a bow MG and its gunner, a squad of 9",
        wl=0.55, box=dict(L=7.87, B=2.68, keel=-0.55, hull=-0.39, top=2.08, console=1.51), floor=0.13,
        seats=[("coxswain (driver), behind the console", -1.25, 0.0, 0.13, "stand"),
               ("bow gunner, behind the MG", 2.05, 0.0, 0.13, "stand"),
               ("STATION: the bow MG's mount (seat 1 works it)", 2.70, 0.0, None, "station"),
               ("troop", 1.60, 1.00, 0.83, "sit"), ("troop", 1.60, -1.00, 0.83, "sit"),
               ("troop", 0.60, 1.00, 0.83, "sit"), ("troop", 0.60, -1.00, 0.83, "sit"),
               ("troop", -0.40, 1.00, 0.83, "sit"), ("troop", -0.40, -1.00, 0.83, "sit"),
               ("troop", -1.40, 1.00, 0.83, "sit"), ("troop", -1.40, -1.00, 0.83, "sit"),
               ("troop, on the engine-box cushion", -2.35, 0.0, 0.68, "sit")],
        station_z=1.05),   # the pintle's mount on the bow step (0.6) + its post; the gun's pivot 0.3 above (HROT WeaponPivotZ)
    "Inflatable": dict(
        real="4.9 m inflatable dinghy (red tubes, two thwarts, an outboard on the transom) - a rescue boat",
        credit='"Inflatable Boat 3" by emelyarules, CC-BY 4.0', role="a RESCUE inflatable (new type): a helmsman at the tiller + 7",
        wl=0.60, box=dict(L=4.90, B=2.42, keel=-0.60, hull=-0.18, top=0.98, console=None), floor=-0.10,
        seats=[("helmsman, on the starboard tube by the tiller", -1.35, -0.93, 0.43, "sit"),
               ("on the port tube aft", -1.35, 0.93, 0.43, "sit"),
               ("aft thwart", -0.62, 0.35, 0.20, "sit"), ("aft thwart", -0.62, -0.35, 0.20, "sit"),
               ("forward thwart", 0.75, 0.35, 0.20, "sit"), ("forward thwart", 0.75, -0.35, 0.20, "sit"),
               ("on the port tube, amidships", 0.05, 0.93, 0.43, "sit"), ("on the starboard tube, amidships", 0.05, -0.93, 0.43, "sit")]),
    "AssaultBoat": dict(
        real="4.0 m combat rubber raiding craft (CRRC, an F470 class): slatted floor, an outboard",
        credit='"Assault Boat" by tnnv, CC-BY 4.0', role="a CRRC (new type): a coxswain + 7 on the tubes - a team's raid craft",
        wl=0.28, box=dict(L=4.02, B=1.80, keel=-0.28, hull=-0.27, top=0.58, console=None), floor=0.01,
        seats=[("coxswain, on the starboard tube by the outboard", -1.25, -0.68, 0.29, "sit"),
               ("on the port tube aft", -1.25, 0.68, 0.29, "sit"),
               ("tube", -0.40, 0.68, 0.29, "sit"), ("tube", -0.40, -0.68, 0.29, "sit"),
               ("tube", 0.45, 0.68, 0.29, "sit"), ("tube", 0.45, -0.68, 0.29, "sit"),
               ("tube, forward", 1.25, 0.62, 0.33, "sit"), ("tube, forward", 1.25, -0.62, 0.33, "sit")]),
    "Zodiac": dict(
        real="4.7 m RIB (twin outboards, centre console, two jockey seats, a radar arch)",
        credit='"Zodiac" by DenisGLabrecque, CC-BY 4.0', role="a fast RIB (new type, or a 2nd look for the CRRC): a driver + 6",
        wl=0.65, box=dict(L=4.66, B=1.68, keel=-0.33, hull=-0.20, top=1.18, console=0.87), floor=0.05,
        seats=[("driver, behind the console", -0.95, 0.0, 0.05, "stand"),
               ("jockey seat, aft", 0.20, 0.0, 0.48, "sit"), ("jockey seat, forward", 0.75, 0.0, 0.48, "sit"),
               ("stern bench", -1.45, 0.25, 0.32, "sit"), ("stern bench", -1.45, -0.25, 0.32, "sit"),
               ("on the port tube, forward", 1.40, 0.62, 0.45, "sit"), ("on the starboard tube, forward", 1.40, -0.62, 0.45, "sit")]),
    "JetSki": dict(   # 2026-12-27 (user: "pls import ... and tell hrot the parameters where is waterline and the driving seat")
        real="3-seat personal watercraft (a Kawasaki Ultra 310-class jet ski: 3.40 x 1.31 m, ~480 kg dry), a jet pump, no rudder",
        credit='"Jet Ski (RWB)" by KnightOwl, CC-BY 4.0', role="a jet ski (new type): a driver astride the saddle + 2 behind him",
        # water line: the hull's underside RASTERISED per 2 cm cell (every triangle sampled; the lowest z per cell) vs the displaced sea water of
        # 630 kg (480 dry + 60 fuel + a 90 kg rider) = 0.271 above the keel (720 kg, two riders: 0.297). Above the keel: saddle top on the centre line
        # 0.86..1.05, footwells 0.43, the bars' grips x +0.35 z 1.24
        wl=0.27, box=dict(L=3.40, B=1.31, keel=-0.27, hull=0.16, top=0.98, console=0.97), floor=0.16,
        seats=[("driver, astride the saddle behind the bars", -0.35, 0.0, 0.66, "sit"),
               ("passenger, astride", -0.75, 0.0, 0.71, "sit"),
               ("passenger, astride, on the raised rear seat", -1.05, 0.0, 0.78, "sit")]),
    "JetSki2": dict(   # 2026-12-27 (user: "This one too")
        real="3-seat personal watercraft (a Sea-Doo GTI-class jet ski: 3.30 x 1.24 m, ~360 kg dry), a jet pump, a swim platform aft",
        credit='"Jet-ski" by COCO-3001, CC-BY 4.0', role="a jet ski (new type, or a 2nd look): a driver astride the saddle + 2 behind him",
        # water line as above: 500 kg (360 dry + 50 fuel + a 90 kg rider) = 0.264 above the keel (590 kg, two riders: 0.295). Above the keel: saddle
        # top 0.87..0.95 (x -0.2..-1.1), footwells ~0.40, swim platform 0.47 (x -1.2..-1.6), bars x +0.40 z 1.12
        wl=0.26, box=dict(L=3.30, B=1.24, keel=-0.26, hull=0.14, top=0.86, console=0.86), floor=0.14,
        seats=[("driver, astride the saddle behind the bars", -0.35, 0.0, 0.63, "sit"),
               ("passenger, astride", -0.70, 0.0, 0.66, "sit"),
               ("passenger, astride, at the saddle's back", -1.00, 0.0, 0.69, "sit")]),
}


def hips(s, b):
    name, x, y, z, pose = s
    if pose == "station": return (x, y, b["station_z"])
    return (x, y, round(z + (HIP_STAND if pose == "stand" else HIP_SIT), 2))


def kit_job(n, b, out):
    seats = []
    for s in b["seats"]:
        x, y, z = hips(s, b)
        d = {"name": s[0].split(",")[0], "loc": [round(x * 100, 1), round(-y * 100, 1), round(z * 100, 1)], "rot": [0, 0, 0]}
        if s[4] == "sit": d["pose"] = SIT
        seats.append(d)
    return {"kit": f"/Game/Hrot/Vehicles/Boats/DA_Boat_{n}", "out": out, "flashSize": 2, "damageFxScale": 0.6,
            "engineDeck": [round(-b["box"]["L"] * 40, 1), 0, round(b["floor"] * 100 + 30, 1)],
            "meshes": [{"mesh": f"/Game/Hrot/Vehicles/{n}/SM_{n}_Body", "loc": [0, 0, round(-b["wl"] * 100, 1)], "rot": [0, 0, 0]}],
            "seats": seats}


if __name__ == "__main__":
    OUT = sys.argv[1]
    dirs = {"RHIB7": "rhib", "Inflatable": "infl", "AssaultBoat": "assault", "Zodiac": "zodiac", "JetSki": "jetski", "JetSki2": "jetski2"}
    table = {}
    for n, b in BOATS.items():
        d = f"{OUT}/{dirs[n]}"; os.makedirs(d, exist_ok=True)
        json.dump(kit_job(n, b, d + "/kit-out.json"), open(d + "/kit.json", "w"), indent=1)
        table[n] = {"real": b["real"], "credit": b["credit"], "role": b["role"], "box": b["box"], "floor": b["floor"],
                    "seats": [[i, s[0], s[4], *hips(s, b)] for i, s in enumerate(b["seats"])]}
    json.dump(table, open(OUT + "/small_boats_table.json", "w"), indent=1)
    for n, t in table.items():
        print(n, t["box"]); [print("  ", r) for r in t["seats"]]
