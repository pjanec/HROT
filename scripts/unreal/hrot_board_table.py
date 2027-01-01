"""hrot_board_table.py - U-89: the IG's boarding table, GENERATED from the boarding lab (hrot_boardlab.py) - what the user approved there is what
the IG plays. No Unreal.

    python scripts/unreal/hrot_board_table.py [--labs scripts/unreal/labs] [--ends <dir with ends_<job>.json>] [--out <.inl>]

For every approved sequence (PAIRS below: a job file + the lab's ends_<job>.json): the vehicle kit, the opening HROT names (the lab's door), in or
out, the person-kit ROLE of its clip ("Board.Enter.Low" = RTG_Car_Enter_Low_mixamo_com), its length, and the man's two transforms in the vehicle's
frame (Unreal cm / degrees: standing = feet on the ground, seated = hips on the cushion) with the lab's blend keys [t, w] between them, mirrored
or not. A door the lab did not tune gets the mirror TWIN of the one opposite (FL 0 <-> FR 1, RL 2 <-> RR 3: the kits are symmetric). The seated
hips in HROT's frame (m, +y left) let the IG check the vehicle: HROT's seat point must lie there.
"""
import argparse, json, os, re

# job file -> the lab's ends file (S/board/ends_<job>.json), and the sequences that were APPROVED (the user, 2026-12-31 / 2027-01-01)
PAIRS = {
    "job3.json": ["LS_BoardInLow", "LS_BoardOutLow", "LS_BoardInPass", "LS_BoardOutPass", "LS_BoardInRearCuffed", "LS_BoardOutRearCuffed",
                  "LS_BoardInRear", "LS_BoardOutRear"],   # U-93: the plain rear seat (the user: "the passenger animation is pretty generic")
    "def_job2.json": ["LS_Def_InDriver", "LS_Def_OutDriver", "LS_Def_InPass", "LS_Def_OutPass"],
    "hmv_job4.json": ["LS_Hmv_InDriver", "LS_Hmv_OutDriver", "LS_Hmv_InPass", "LS_Hmv_OutPass", "LS_Hmv_InRear", "LS_Hmv_OutRear",
                      "LS_Hmv_InRearR", "LS_Hmv_OutRearR"],
    "amb_job2.json": ["LS_Amb_InDriver", "LS_Amb_OutDriver", "LS_Amb_InPass", "LS_Amb_OutPass"],
    "ural_job5.json": ["LS_Ural_InDriver", "LS_Ural_OutDriver"],
}
TWIN = {0: 1, 1: 0, 2: 3, 3: 2}
# U-94: kits that board exactly as another (the same meshes, doors and seats): the taxi is the cruiser repainted (hrot_taxi_kit.py)
ALIAS = {"DA_Car_Taxi": "DA_Car_PoliceCruiser"}


def role(clip):
    m = re.fullmatch(r"RTG_Car_(Enter|Exit)_(\w+?)_mixamo_com", clip)
    if not m: raise SystemExit(f"not a variant clip: {clip}")
    return f"Board.{m.group(1)}.{m.group(2)}"


def rows(labs, ends_dir):
    out = []
    for job, names in PAIRS.items():
        J = json.load(open(os.path.join(labs, job), encoding="utf-8"))
        E = json.load(open(os.path.join(ends_dir, "ends_" + job), encoding="utf-8"))["sequences"]
        kit = J["kit"].rsplit("/", 1)[1]
        seqs = {s["name"]: s for s in J["sequences"]}
        for n in names:
            s, e = seqs[n], E[n]
            enter = "_Enter_" in s["clip"]   # ⚠ the Ural's placed parts keep w 1 throughout (seatedAt says nothing there): the clip decides
            sp = s.get("seatPelvis", J.get("seatPelvis"))   # the lab's target for the seated hips (Unreal cm, y = -HROT's)
            hips = {"xM": sp[0] / 100, "yM": -sp[1] / 100, "hipsZM": sp[2] / 100}
            out.append(dict(kit=kit, opening=e["door"]["opening"], enter=enter, cuffed="Cuffed" in s["clip"], role=role(s["clip"]), len=e["len"],
                            mirror=e["mirrored"], stand=e["standAt"], standYaw=e["actorYaw"], seated=e["seatedAt"], seatedRot=e["seatedRot"],
                            blend=s.get("blend", [[0, 0]]), hips=[hips["xM"], hips["yM"], hips["hipsZM"]], side=e["doorSide"], seq=n))
    have = {(r["kit"], r["opening"], r["enter"], r["cuffed"]) for r in out}
    for r in list(out):
        t = TWIN.get(r["opening"])
        if t is None or (r["kit"], t, r["enter"], r["cuffed"]) in have: continue
        if r["kit"] == "DA_Truck_FireUral" and r["opening"] == 0: t = 1   # its cab doors are 0 / 1 (the crew doors 2 / 3 are not tuned)
        w = dict(r, opening=t, mirror=not r["mirror"], stand=[r["stand"][0], -r["stand"][1], r["stand"][2]], standYaw=-r["standYaw"],
                 seated=[r["seated"][0], -r["seated"][1], r["seated"][2]], seatedRot=[-r["seatedRot"][0], r["seatedRot"][1], -r["seatedRot"][2]],
                 hips=[r["hips"][0], -r["hips"][1], r["hips"][2]], side="right" if r["side"] == "left" else "left", seq=r["seq"] + " (twin)")
        out.append(w); have.add((w["kit"], w["opening"], w["enter"], w["cuffed"]))
    for alias, kit in ALIAS.items():
        out += [dict(r, kit=alias, seq=r["seq"] + f" (as {kit})") for r in list(out) if r["kit"] == kit]
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--labs", default=os.path.join(os.path.dirname(__file__), "labs"))
    ap.add_argument("--ends", default=os.path.join(os.path.dirname(__file__), "labs"))   # the lab writes ends_<job>.json; the approved ones are kept there
    ap.add_argument("--out", default=os.path.join(os.path.dirname(__file__), "../../tools/unreal/HrotTerrain/Source/HrotDps/Private/HrotBoardClips.gen.inl"))
    a = ap.parse_args()
    R = rows(a.labs, a.ends)
    f3 = lambda v: "{ %s }" % ", ".join(f"{float(x):.3f}" for x in v)
    with open(a.out, "w", encoding="ascii", newline="\n") as o:
        o.write("// GENERATED by scripts/unreal/hrot_board_table.py from the boarding lab (hrot_boardlab.py) - do not edit; re-run it after a lab change\n")
        o.write("// { kit, opening, enter, cuffed, role, length s, mirrored, stand cm, stand yaw, seated cm, seated roll/pitch/yaw, key count, keys [t, w] x 4,\n")
        o.write("//   seated hips in HROT's vehicle frame (m, +y left), door side (1 left, 2 right) }   // the lab sequence\n")
        for r in sorted(R, key=lambda r: (r["kit"], r["opening"], not r["enter"], r["cuffed"])):
            keys = (r["blend"] + [r["blend"][-1]] * 4)[:4]
            o.write(f'{{ TEXT("{r["kit"]}"), {r["opening"]}, {str(r["enter"]).lower()}, {str(r["cuffed"]).lower()}, TEXT("{r["role"]}"), {r["len"]:.3f}f, '
                    f'{str(r["mirror"]).lower()}, {f3(r["stand"])}, {r["standYaw"]:.1f}f, {f3(r["seated"])}, {f3(r["seatedRot"])}, {len(r["blend"])}, '
                    f'{{ {", ".join(f"{{ {t:.3f}f, {w:.3f}f }}" for t, w in keys)} }}, {f3(r["hips"])}, {1 if r["side"] == "left" else 2} }},   // {r["seq"]}\n')
    print(f"{len(R)} rows -> {os.path.normpath(a.out)}")
    for r in R: print(f'  {r["kit"]:24s} opening {r["opening"]} {"in " if r["enter"] else "out"} {"cuffed" if r["cuffed"] else "      "} {r["role"]:26s} {r["side"]}')


if __name__ == "__main__":
    main()
