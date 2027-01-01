#!/usr/bin/env python3
"""Living City S1 (R-4453, CE-13303) — writes the S1 building templates into assets/buildings/.

📄 docs/designs/city-life/DESIGN_Living_Town.md §1–§2 (the sizes, the conventions) · PLAN_Living_City §6 D-5 / D-6 / D-12 / D-13.
Every vehicle size lives HERE, once: the Garage door (D-6: ≥ 4.8 m wide, head ≥ 2.4 m), the bay (inside ≥ 5.5 × 7 m), the ramp (width ≥ 4.5, ≤ 12°).
Conventions: local metres, origin = the south-west corner, every Garage door in the SOUTH wall (local −y) — the placement rotates the building.

Usage: python3 scripts/gen-living-city-buildings.py [--stairs-ramp]
  --stairs-ramp  write the car park's ramp as a width-5 "stairs" entry (the D-12 fallback) instead of "vehicleRamps"
"""
import json
import math
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "assets", "buildings")

WALL = 0.3          # exterior walls
INNER = 0.15        # inner walls
GARAGE_DOOR_W = 4.8  # D-6
GARAGE_HEAD = 2.4    # D-6
BAY_W = 6.4          # inside 6.1 (≥ 5.5, D-6) with the walls
BAY_D = 9.0          # inside ≥ 7 (D-6)
DOUBLE_W = 1.8
SINGLE_W = 1.0
WINDOW_W = 1.2
RAMP_W = 5.0         # ≥ 4.5 (D-13)
RAMP_MAX_DEG = 12.0  # D-13: Recast keeps only slopes strictly below the layer's limit

VEHICLE_RAMPS = "--stairs-ramp" not in sys.argv   # vehicleRamps parsed since behaviors@dd1cd94d6f; --stairs-ramp writes the D-12 fallback


def r(v):
    return round(v, 3)


def P(x, y):
    return [r(x), r(y)]


def box(x0, y0, x1, y1):
    return [P(x0, y0), P(x1, y0), P(x1, y1), P(x0, y1)]


def wall(a, b, openings=None, thickness=WALL, material=None):
    w = {"from": P(*a), "to": P(*b), "thickness": thickness}
    if material:
        w["material"] = material
    if openings:
        w["openings"] = sorted(openings, key=lambda o: o["at"])
    return w


def door(at, door_id, width=SINGLE_W, initial=None):
    d = {"kind": "door", "at": r(at), "width": width, "doorId": door_id}
    if initial:
        d["initial"] = initial
    return d


def double_door(at, door_id):
    return {"kind": "door", "doorKind": "Double", "at": r(at), "width": DOUBLE_W, "doorId": door_id}


def garage_door(at, door_id):
    return {"kind": "door", "doorKind": "Garage", "at": r(at), "width": GARAGE_DOOR_W, "headZ": GARAGE_HEAD, "doorId": door_id, "initial": "closed"}


def window(at):
    return {"kind": "window", "at": r(at), "width": WINDOW_W}


def gap(at, width):
    return {"kind": "gap", "at": r(at), "width": width}


def windows_along(length, taken, every=4.0, margin=1.0):
    """Windows every `every` m along a wall of `length`, skipping any that would overlap a [start, end] in `taken`."""
    out = []
    x = margin
    while x + WINDOW_W <= length - margin + 1e-6:
        if all(x + WINDOW_W + 0.3 <= s or x >= e + 0.3 for s, e in taken):
            out.append(window(x))
        x += every
    return out


def floor_with_holes(W, D, holes):
    """The floor of an upper storey: the W × D rectangle minus axis-aligned holes, as rectangles (a grid cut at every hole edge)."""
    xs = sorted({0.0, W, *[h[0] for h in holes], *[h[2] for h in holes]})
    ys = sorted({0.0, D, *[h[1] for h in holes], *[h[3] for h in holes]})
    rings = []
    for j in range(len(ys) - 1):
        # merge runs along x on one row so the ring count stays small
        run = None
        for i in range(len(xs) - 1):
            cx, cy = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
            inside = any(h[0] <= cx <= h[2] and h[1] <= cy <= h[3] for h in holes)
            if not inside:
                run = (run[0] if run else xs[i], xs[i + 1])
            elif run:
                rings.append(box(run[0], ys[j], run[1], ys[j + 1]))
                run = None
        if run:
            rings.append(box(run[0], ys[j], run[1], ys[j + 1]))
    return rings


def stair(x, y0, y1, width):
    return {"from": P(x, y0), "to": P(x, y1), "width": width}


def stair_hole(x, y0, y1, width):
    return (x - width / 2, y0, x + width / 2, y1)


def write(name, doc):
    path = os.path.join(OUT, name + ".building.json")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(doc, f, indent=1, ensure_ascii=False)
        f.write("\n")
    print("wrote", os.path.relpath(path, ROOT))


# ---------------------------------------------------------------- the car park (PL-13 / PL-15)

def car_park():
    W, D, H = 32.0, 40.0, 3.0
    run = 20.0
    assert math.degrees(math.atan(H / run)) <= RAMP_MAX_DEG - 2, "the car-park ramp is too steep"
    rx, ry0, ry1 = W - WALL / 2 - 0.3 - RAMP_W / 2, 8.0, 8.0 + run   # along the east wall
    sx, sy0, sy1, sw = 1.5, 32.0, 38.0, 1.2                           # the people's stair, NW corner
    ramp = {"from": P(rx, ry0), "to": P(rx, ry1), "width": RAMP_W}
    ground = {
        "height": H,
        "walls": [
            wall((0, 0), (W, 0), [gap(4.0, 6.0), gap(14.0, 6.0)]),
            wall((W, 0), (W, D)),
            wall((W, D), (0, D)),
            wall((0, D), (0, 0)),
        ],
        "stairs": [stair(sx, sy0, sy1, sw)],
    }
    if VEHICLE_RAMPS:
        ground["vehicleRamps"] = [ramp]
    else:
        ground["stairs"].append(ramp)   # D-12: a wide stairs entry first; --vehicle-ramps once backend's parser lands
    deck = {
        "height": H,
        "floor": floor_with_holes(W, D, [(rx - RAMP_W / 2, ry0, rx + RAMP_W / 2, ry1), stair_hole(sx, sy0, sy1, sw)]),
        "walls": [
            wall((0, 0), (W, 0), windows_along(W, [], every=5.0)),
            wall((W, 0), (W, D)),
            wall((W, D), (0, D), windows_along(W, [], every=5.0)),
            wall((0, D), (0, 0)),
        ],
    }
    return {
        "$comment": "CE-13303 (Living City S1; docs/designs/city-life/DESIGN_Living_Town.md §1, PL-13 / PL-15) — a CAR PARK, 32 × 40 m, two decks 3.0 m: two 6 m gaps in the south wall (in / out), a 5 m ramp along the east wall from the ground up to deck 1 (run 20 m, 8.5°; the hole in deck 1 is floor rings), a 1.2 m people stair in the NW corner. No doors. Generated by scripts/gen-living-city-buildings.py — edit the script, not this file.",
        "name": "car-park", "pathsAboard": True, "material": "concrete",
        "footprint": box(0, 0, W, D), "storeys": [ground, deck], "roof": "flat",
    }


# ---------------------------------------------------------------- the house with a garage (PL-16)

def house_garage():
    W, D, H = 16.0, 9.0, 3.0
    bx = W - BAY_W   # the bay on the east end
    south = [door(3.0, "front"), window(6.0), garage_door(bx + (BAY_W - GARAGE_DOOR_W) / 2, "bay")]
    return {
        "$comment": "CE-13303 (Living City S1; DESIGN_Living_Town.md §1, PL-16) — a one-storey HOUSE WITH A GARAGE, 16 × 9 m: the house 9.6 × 9 m west, a garage bay 6.4 × 9 m east (inside 6.1 × 8.7) behind a Garage door 4.8 × 2.4 m in the south wall (D-6), a door from the bay into the house. Generated by scripts/gen-living-city-buildings.py.",
        "name": "house-garage", "pathsAboard": True, "material": "brick",
        "footprint": box(0, 0, W, D),
        "storeys": [{
            "height": H,
            "walls": [
                wall((0, 0), (W, 0), south),
                wall((W, 0), (W, D)),
                wall((W, D), (0, D), [window(2.0), window(5.5), door(8.0 - SINGLE_W, "back")]),
                wall((0, D), (0, 0), [window(3.5)]),
                wall((bx, 0), (bx, D), [door(6.0, "house-bay")], thickness=INNER, material="concrete"),
            ],
        }],
        "roof": "flat",
    }


# ---------------------------------------------------------------- the stations (Urban Incident §17 / §19)

def station(name, comment, W, D, heights, bays, main_at, stair_xy, material="concrete", bay_depth=BAY_D):
    """bays: the x of each bay's west wall (bays sit side by side against the south wall); main_at: the Double door's start on the south wall;
    stair_xy: (x, y0) of the stair to storey 2 (run = 1.75 × rise)."""
    sw = 1.4
    if stair_xy:   # one storey: none
        sx, sy0 = stair_xy
        sy1 = sy0 + round(1.75 * heights[0], 1)
    south_ground = [double_door(main_at, "main")]
    taken = [(main_at, main_at + DOUBLE_W)]
    inner = []
    for k, x0 in enumerate(bays):
        did = "bay" if len(bays) == 1 else f"bay-{k + 1}"
        at = x0 + (BAY_W - GARAGE_DOOR_W) / 2
        south_ground.append(garage_door(at, did))
        taken.append((at, at + GARAGE_DOOR_W))
        x1 = x0 + BAY_W
        if x0 > 0.01 and not any(abs(x0 - (b + BAY_W)) < 0.01 for b in bays):
            inner.append(wall((x0, 0), (x0, bay_depth), thickness=INNER))
        if x1 < W - 0.01:
            inner.append(wall((x1, 0), (x1, bay_depth), thickness=INNER))
        inner.append(wall((x0, bay_depth), (x1, bay_depth), [door(2.5, f"{did}-in")], thickness=INNER))
    south_ground += [w for w in windows_along(W, taken)]
    storeys = [{
        "height": heights[0],
        "walls": [
            wall((0, 0), (W, 0), south_ground),
            wall((W, 0), (W, D), windows_along(D, [(0, bay_depth)] if bays and bays[-1] + BAY_W >= W - 0.01 else [])),
            wall((W, D), (0, D), windows_along(W, [])),
            wall((0, D), (0, 0), windows_along(D, [(0, bay_depth)] if bays and bays[0] <= 0.01 else [])),
            *inner,
        ],
        **({"stairs": [stair(sx, sy0, sy1, sw)]} if stair_xy else {}),
    }]
    for h in heights[1:]:
        storeys.append({
            "height": h,
            "floor": floor_with_holes(W, D, [stair_hole(sx, sy0, sy1, sw)]),
            "walls": [
                wall((0, 0), (W, 0), windows_along(W, [])),
                wall((W, 0), (W, D), windows_along(D, [])),
                wall((W, D), (0, D), windows_along(W, [])),
                wall((0, D), (0, 0), windows_along(D, [])),
            ],
        })
    return {
        "$comment": comment + " Generated by scripts/gen-living-city-buildings.py — edit the script, not this file.",
        "name": name, "pathsAboard": True, "material": material,
        "footprint": box(0, 0, W, D), "storeys": storeys, "roof": "flat",
    }


def stations():
    yield station("hospital",
                  "CE-13303 (Living City S1; DESIGN_Living_Town.md §1, Urban Incident §17 / §19) — a HOSPITAL, 34 × 22 m, two storeys 3.5 m, a flat roof 34 × 22 m (≥ 15 × 15 for a helicopter pad): an ambulance bay 6.4 × 9 m at the south-east corner behind a Garage door 4.8 × 2.4 m (D-6), a Double main door, a stair to the upper storey.",
                  34.0, 22.0, [3.5, 3.5], bays=[34.0 - BAY_W], main_at=12.0, stair_xy=(3.0, 13.0))
    yield station("fire-station",
                  "CE-13303 (Living City S1; DESIGN_Living_Town.md §1, Urban Incident §17 / §19) — a FIRE STATION, 26 × 16 m, the ground storey 4.0 m (two engine bays 6.4 × 12 m side by side behind two Garage doors 4.8 × 2.4 m, D-6), the crew room west with a Double door, a stair to the upper dormitory (3.0 m).",
                  26.0, 16.0, [4.0, 3.0], bays=[26.0 - 2 * BAY_W, 26.0 - BAY_W], main_at=3.0, stair_xy=(1.5, 4.0), bay_depth=12.0)
    yield station("police-station",
                  "CE-13303 (Living City S1; DESIGN_Living_Town.md §1, Urban Incident §17 / §19) — a POLICE STATION, 24 × 18 m, two storeys 3.5 m, a flat roof 24 × 18 m (≥ 15 × 15 for a helicopter pad): a car bay 6.4 × 9 m at the south-east corner behind a Garage door 4.8 × 2.4 m (D-6), a Double main door, a stair.",
                  24.0, 18.0, [3.5, 3.5], bays=[24.0 - BAY_W], main_at=8.0, stair_xy=(2.0, 10.0))
    yield station("news-station",
                  "CE-13303 (Living City S1; DESIGN_Living_Town.md §1, Urban Incident §17 / §19) — a NEWS STATION, 18 × 14 m, two storeys 3.2 m, flat roof: a van bay 6.4 × 9 m at the south-east corner behind a Garage door 4.8 × 2.4 m (D-6), a Double main door, a stair.",
                  18.0, 14.0, [3.2, 3.2], bays=[18.0 - BAY_W], main_at=4.0, stair_xy=(2.0, 6.0))
    yield station("taxi-station",
                  "CE-13444 (docs/designs/city-life/DESIGN_Taxi_Service.md §9.6) — a TAXI STATION, 16 × 12 m, one storey 3.2 m, flat roof: a car bay 6.4 × 9 m at the south-east corner behind a Garage door 4.8 × 2.4 m (D-6) — its taxis are made and put away INSIDE it — and an office with a Double door.",
                  16.0, 12.0, [3.2], bays=[16.0 - BAY_W], main_at=3.0, stair_xy=None)


# ---------------------------------------------------------------- the underground garage's deck (§2; the feature adds the ramp shaft)

def underground_garage():
    W, D, H = 20.0, 30.0, 3.0
    return {
        "$comment": "CE-13303 (Living City S1; DESIGN_Living_Town.md §2, PL-14) — the UNDERGROUND GARAGE's buried deck, 20 × 30 m, one storey 3.0 m, placed by the Ground feature 'underground-garage' (UndergroundFeatures.UndergroundGarage), which adds the vehicle ramp shaft against the +x wall's 6 m gap. No roof: the earth is the lid. Generated by scripts/gen-living-city-buildings.py.",
        "name": "underground-garage", "material": "concrete", "roof": "none",
        "footprint": box(0, 0, W, D),
        "storeys": [{
            "height": H,
            "walls": [
                wall((0, 0), (W, 0)),
                wall((W, 0), (W, D), [gap(12.0, 6.0)]),
                wall((W, D), (0, D)),
                wall((0, D), (0, 0)),
            ],
        }],
    }


def main():
    write("car-park", car_park())
    write("house-garage", house_garage())
    for s in stations():
        write(s["name"], s)
    write("underground-garage", underground_garage())


if __name__ == "__main__":
    main()
