"""hrot_vehicle_kit.py — runs in the Unreal editor COMMANDLET (CE-4651, U-17): a vehicle KIT (UHrotVehicleKit) from a vendor's parts.

    UnrealEditor-Cmd <project> -run=pythonscript -script=<this> -nullrhi      HROT_KIT_JOB = { "kit", "probe", "turret", "gun", "skip",
                                                                                                "actor", "meshes": [{"mesh", "loc" | "ground": true, "rot" (yaw: the nose onto +X), "scale",
                                                                                                  "parent": HULL | TURRET | GUN | WING_LEFT | WING_RIGHT}],
                                                                                                "turretParts", "gunParts", "muzzle",
                                                                                                "engineDeck", "flashSize", "flame": {"loc", "rot", "size"},
                                                                                                "wingLeft", "wingRight" (pivots), "flapAmplitude", "flapRate",
                                                                                                "seats", "lights", "skinned": {"mesh", "loc", "rot", "scale"}, "out" }
    probe        hrot_level_probe.py's result for the vendor's showcase map (every part placed: the hull frame = the map origin)
    turret, gun  the pivots: the turret ring centre (hull space) and the trunnion (hull space) — here: where the vendor placed the
                 turret and the gun meshes (their pivots are the ring and the trunnion)
    turretParts / gunParts   regexes over the MESH names riding on the turret / the gun; skip = not built (interiors)
    muzzle       the bore's end in the gun's space (cm); engineDeck (hull space)
"""
import json, math, os, re, traceback
import unreal

JOB = json.load(open(os.environ["HROT_KIT_JOB"], encoding="utf-8"))
R = {"log": []}
EAL = unreal.EditorAssetLibrary


def log(m):
    unreal.log_warning(f"[HROT-KIT] {m}"); R["log"].append(m)


def T(loc, rot=(0, 0, 0)):
    return unreal.Transform(location=unreal.Vector(*loc), rotation=unreal.Rotator(pitch=rot[0], yaw=rot[1], roll=rot[2]))


def seats_of(J):
    """JOB "seats": [{"name", "bone", "loc", "rot", "pose"}] -> FHrotSeat list (U-17j: riders)"""
    out = []
    for d in J.get("seats") or []:
        s = unreal.HrotSeat()
        s.set_editor_property("name", d.get("name", "seat"))
        if d.get("bone"): s.set_editor_property("bone", d["bone"])
        r = d.get("rot", (0, 0, 0))
        s.set_editor_property("offset", unreal.Transform(location=unreal.Vector(*d.get("loc", (0, 0, 0))), rotation=unreal.Rotator(pitch=r[0], yaw=r[1], roll=r[2])))
        if d.get("pose"):
            a = unreal.load_asset(d["pose"])
            if a is None: raise RuntimeError("no seat pose " + d["pose"])
            s.set_editor_property("pose", a)
        out.append(s)
    return out


def main(JOB):
    probe = json.load(open(JOB["probe"], encoding="utf-8")) if JOB.get("probe") else {"actors": []}
    tp, gp = unreal.Vector(*JOB.get("turret", (0, 0, 0))), unreal.Vector(*JOB.get("gun", (0, 0, 0)))   # none: a car, an aircraft
    rx = lambda key: re.compile(JOB.get(key) or "^$")
    skip, on_turret, on_gun = rx("skip"), rx("turretParts"), rx("gunParts")
    parts = []
    for a in probe["actors"]:
        if JOB.get("actor") and a["label"] != JOB["actor"]: continue   # one vehicle out of a multi-vehicle probe
        for c in a["comps"]:
            if not c["mesh"]: continue
            name = c["mesh"].rsplit(".", 1)[-1]
            if skip.search(name): continue
            if not isinstance(unreal.load_asset(c["mesh"]), unreal.StaticMesh): continue   # a kit holds static parts (not a vendor's skeletal proxy)
            w = c["world"]; loc = unreal.Vector(*w["loc"]); rot = w["rot"]
            if on_gun.search(name): parent, base, rot = unreal.HrotVehicleParent.GUN, gp, (0, 0, 0)   # the vendor showed it elevated
            elif on_turret.search(name): parent, base = unreal.HrotVehicleParent.TURRET, tp
            else: parent, base = unreal.HrotVehicleParent.HULL, unreal.Vector(0, 0, 0)
            d = loc - base
            p = unreal.HrotVehiclePart()
            p.set_editor_property("mesh", unreal.load_asset(c["mesh"]))
            p.set_editor_property("parent", parent)
            p.set_editor_property("transform", T((d.x, d.y, d.z), rot))
            parts.append(p)
            log(f"{name:20} {str(parent).split('.')[-1]:7} at {d.x:.1f}, {d.y:.1f}, {d.z:.1f} rot {rot}")
    for m in JOB.get("meshes") or []:   # parts given directly: {"mesh", "loc", "rot", "scale"} (no probe needed)
        p = unreal.HrotVehiclePart()
        sm = unreal.load_asset(m["mesh"])
        p.set_editor_property("mesh", sm)
        loc = m.get("loc", (0, 0, 0))
        if m.get("ground"):   # no measured offset: centre it over the origin, its lowest point on the ground (scale 1)
            b = sm.get_bounds(); o, x = b.origin, b.box_extent
            yaw = math.radians(m.get("rot", (0, 0, 0))[1])   # turned (the nose onto +X): the centring offset turns with it
            k = float(m.get("scale", 1))   # scaled (the dragon ×6): so is the offset
            loc = (-k * (o.x * math.cos(yaw) - o.y * math.sin(yaw)), -k * (o.x * math.sin(yaw) + o.y * math.cos(yaw)), k * (x.z - o.z))
            log(f"{sm.get_name()}: grounded at {loc[0]:.1f}, {loc[1]:.1f}, {loc[2]:.1f} (size {2*x.x:.0f} x {2*x.y:.0f} x {2*x.z:.0f} cm)")
        if m.get("ground") and m.get("lift"):   # U-39: a boat — "lift" cm on top of grounding (negative: the keel under z 0 = the waterline)
            loc = (loc[0], loc[1], loc[2] + float(m["lift"]))
        rot = list(m.get("rot", (0, 0, 0)))
        par = m.get("parent", "HULL")   # a wing's part rides on its pivot: its place relative to that pivot (U-17i)
        if par in ("WING_LEFT", "WING_RIGHT", "TURRET", "GUN"):   # a part riding on a pivot: its place relative to that pivot
            pv = JOB[{"WING_LEFT": "wingLeft", "WING_RIGHT": "wingRight", "TURRET": "turret", "GUN": "gun"}[par]]
            if par in ("TURRET", "GUN") and JOB.get("turretTurn"):   # U-39: a turret modelled facing aft - turned about the ring, kit pose = forward
                tp_ = JOB["turret"]; a_ = math.radians(float(JOB["turretTurn"]))
                dx, dy = loc[0] - tp_[0], loc[1] - tp_[1]
                loc = (tp_[0] + dx * math.cos(a_) - dy * math.sin(a_), tp_[1] + dx * math.sin(a_) + dy * math.cos(a_), loc[2])
                rot[1] += float(JOB["turretTurn"])
                if par == "GUN":   # the trunnion turned with it
                    gx, gy = pv[0] - tp_[0], pv[1] - tp_[1]
                    pv = (tp_[0] + gx * math.cos(a_) - gy * math.sin(a_), tp_[1] + gx * math.sin(a_) + gy * math.cos(a_), pv[2])
            loc = (loc[0] - pv[0], loc[1] - pv[1], loc[2] - pv[2])
        p.set_editor_property("parent", getattr(unreal.HrotVehicleParent, par))
        if par in ("MAIN_ROTOR", "TAIL_ROTOR"):   # U-50: a rotor part keeps its HULL-space transform - the vehicle actor places it about the hub itself
            p.set_editor_property("transform", T(loc, list(m.get("rot", (0, 0, 0))))); parts.append(p); log(f"{sm.get_name():20} {par} (hull space)"); continue
        if "aimSeat" in m:   # CE-12010 / U-39: a gun part its gunner seat aims (pivot in the part MESH's coordinates; its barrel = the mesh +Y)
            p.set_editor_property("aim_seat", int(m["aimSeat"]))
            p.set_editor_property("aim_pivot", unreal.Vector(*m.get("aimPivot", (0, 0, 0))))
            if m.get("aimYaw"): p.set_editor_property("aim_yaw_limits", unreal.Vector2D(*m["aimYaw"]))
            if m.get("aimPitch"): p.set_editor_property("aim_pitch_limits", unreal.Vector2D(*m["aimPitch"]))
            if m.get("aimBarrel"): p.set_editor_property("aim_barrel", unreal.Vector(*m["aimBarrel"]))
        if m.get("openAngle"):   # U-39: a hinged part (a bow ramp): its pin in the part MESH's coordinates, the axis in the hull's frame
            p.set_editor_property("open_angle", float(m["openAngle"]))
            p.set_editor_property("hinge_pivot", unreal.Vector(*m.get("hingePivot", (0, 0, 0))))
            p.set_editor_property("hinge_axis", unreal.Vector(*m.get("hingeAxis", (0, 1, 0))))
        if m.get("gear"): p.set_editor_property("gear", True)   # U-49 / CE-13145: landing gear, hidden while the vehicle flies
        if "opening" in m: p.set_editor_property("opening", int(m["opening"]))   # U-68: which HROT opening (OpeningId) turns this hinged part
        if m.get("lightKind"):   # U-68: a glowing lens (the beacon's): lit while HROT's light group of that kind is on, flashing
            p.set_editor_property("light_kind", m["lightKind"])
            p.set_editor_property("glow_colour", unreal.LinearColor(*m.get("glowColour", (0, 0.2, 1)), 1))
            p.set_editor_property("flash_hz", float(m.get("flashHz", 0))); p.set_editor_property("flash_phase", float(m.get("flashPhase", 0)))
        t = T(loc, rot)
        if m.get("scale"): t.scale3d = unreal.Vector(m["scale"], m["scale"], m["scale"])
        if m.get("scale3"): t.scale3d = unreal.Vector(*m["scale3"])   # U-39: a vendor Blueprint's mirrored part (scale -1 on one axis)
        p.set_editor_property("transform", t)
        if m.get("materials"):   # U-18k: a livery — material overrides by slot index (null = the mesh's own)
            p.set_editor_property("materials", [unreal.load_asset(x) if x else None for x in m["materials"]])
        parts.append(p)
    path = JOB["kit"]
    folder, name = path.rsplit("/", 1)
    if EAL.does_asset_exist(path):   # ⚠ measured: a lab map that references a kit blocks deleting it — update it in place
        kit = unreal.load_asset(path)
    else:
        f = unreal.DataAssetFactory(); f.set_editor_property("data_asset_class", unreal.HrotVehicleKit)
        kit = unreal.AssetToolsHelpers.get_asset_tools().create_asset(name, folder, unreal.HrotVehicleKit, f)
    if kit is None: raise RuntimeError("cannot create or load " + path)
    kit.set_editor_property("parts", parts)
    kit.set_editor_property("turret_pivot", T(JOB.get("turret", (0, 0, 0))))
    for key, prop, rate in (("mainRotor", "main_rotor_pivot", "main_rotor_rate"), ("tailRotor", "tail_rotor_pivot", "tail_rotor_rate")):   # U-50
        if JOB.get(key):
            kit.set_editor_property(prop, T(JOB[key]["loc"], JOB[key].get("rot", (0, 0, 0)))); kit.set_editor_property(rate, float(JOB[key].get("rate", 430 if key == "mainRotor" else 1500)))
    if JOB.get("rotorRadius"): kit.set_editor_property("rotor_radius", float(JOB["rotorRadius"]))
    g = gp - tp
    if JOB.get("turretTurn"):   # U-39: the trunnion turned with the turret (above)
        a_ = math.radians(float(JOB["turretTurn"])); g = unreal.Vector(g.x * math.cos(a_) - g.y * math.sin(a_), g.x * math.sin(a_) + g.y * math.cos(a_), g.z)
    kit.set_editor_property("gun_pivot", T((g.x, g.y, g.z)))
    kit.set_editor_property("muzzle", unreal.Vector(*JOB.get("muzzle", (0, 0, 0))))
    kit.set_editor_property("engine_deck", unreal.Vector(*JOB.get("engineDeck", (0, 0, 100))))
    kit.set_editor_property("flash_size", float(JOB.get("flashSize", 8)))
    if "smokeNozzle" in JOB: kit.set_editor_property("smoke_nozzle", unreal.Vector(*JOB["smokeNozzle"]))   # CE-11136: the display smoke's nozzle (hull space, cm)
    kit.set_editor_property("damage_fx_scale", float(JOB.get("damageFxScale", 1)))
    kit.set_editor_property("flash_life", float(JOB.get("flashLife", 0.15)))
    for side in ("wingLeft", "wingRight"):   # wings that beat (the dragon): the shoulder pivots (hull space), the beat
        if JOB.get(side): kit.set_editor_property("wing_left_pivot" if side == "wingLeft" else "wing_right_pivot", T(JOB[side]))
    if "flapAmplitude" in JOB: kit.set_editor_property("flap_amplitude", float(JOB["flapAmplitude"]))
    if "flapRate" in JOB: kit.set_editor_property("flap_rate", float(JOB["flapRate"]))
    if "flapBob" in JOB: kit.set_editor_property("flap_bob", float(JOB["flapBob"]))
    if "seats" in JOB: kit.set_editor_property("seats", seats_of(JOB))
    if "lights" in JOB:   # U-52b: lights inside (the Cinderella's garage) - [{"at": [x, y, z] hull cm, "intensity" cd, "radius" cm, "colour": [r, g, b]}]
        Ls = []
        for d in JOB["lights"]:
            L = unreal.HrotVehicleLight(); L.set_editor_property("at", unreal.Vector(*d["at"]))
            L.set_editor_property("intensity", float(d.get("intensity", 5000))); L.set_editor_property("radius", float(d.get("radius", 2500)))
            if d.get("colour"): L.set_editor_property("colour", unreal.LinearColor(*d["colour"], 1))
            if d.get("lightKind"):   # U-68: switched by HROT (the beacon), flashing
                L.set_editor_property("light_kind", d["lightKind"]); L.set_editor_property("flash_hz", float(d.get("flashHz", 0)))
                L.set_editor_property("flash_phase", float(d.get("flashPhase", 0)))
            Ls.append(L)
        kit.set_editor_property("lights", Ls)
    sk = JOB.get("skinned")   # a skinned body (U-17l: the motorcycle): {"mesh", "loc", "rot", "scale"}
    if sk:
        kit.set_editor_property("skinned_body", unreal.load_asset(sk["mesh"]))
        t = T(sk.get("loc", (0, 0, 0)), sk.get("rot", (0, 0, 0)))
        if sk.get("scale"): t.scale3d = unreal.Vector(sk["scale"], sk["scale"], sk["scale"])
        kit.set_editor_property("skinned_transform", t)
    fl = JOB.get("flame")   # a flamethrower: {"loc", "rot", "size"} in hull space (X = the stream)
    kit.set_editor_property("flamethrower", bool(fl))
    if fl:
        kit.set_editor_property("flame_mount", T(fl.get("loc", (0, 0, 0)), fl.get("rot", (0, 0, 0))))
        kit.set_editor_property("flame_size", float(fl.get("size", 1)))
    EAL.save_loaded_asset(kit, False)
    R["parts"] = len(parts)
    log(f"{path}: {len(parts)} parts")


try:
    for J in (JOB["kits"] if "kits" in JOB else [JOB]):   # one kit, or several in one run: {"kits": [...], "out"}
        main(J)
    R["ok"] = True
except Exception:
    R["ok"] = False; R["why"] = traceback.format_exc()
json.dump(R, open(JOB["out"], "w", encoding="utf-8"), indent=1)
