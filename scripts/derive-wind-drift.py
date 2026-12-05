#!/usr/bin/env python3
"""derive-wind-drift.py - the DERIVED numbers behind the G-4a scenarios (docs/designs/training/DESIGN_Marksmanship_Training.md §27, CE-4810 part a).

An INDEPENDENT point-mass integration, in double precision, of the round a trainee's M4A1 fires (the same PHYSICS as FDP/Toolkits/Fdp.Toolkits/Combat/PointMass.cs,
re-written here, not translated): gravity plus drag from the G7 reference curve acting on the AIR-RELATIVE velocity v - w, RK4 at 1/2400 s. The only things read from the
product are DATA, never code: the G7 curve (the table in PointMass.cs, parsed), the round's G7 ballistic coefficient (MunitionTkbCatalog, the 5.56 ball) and the muzzle
velocity of the M4A1 mount (NedTkbCatalog). A number the scenarios need is printed here and nowhere else; the generator (gen-marksmanship-scenarios.py) imports it.

    python3 scripts/derive-wind-drift.py            # the table: time of flight at 100 / 300 m, the 5 m/s crosswind drift and Didion's lag rule

Didion's lag rule: a crosswind w moves the round by  w * (t - R / v0)  - the wind's push is only the time the round takes OVER the vacuum time R / v0. With |v - w| ~ |v|
(w << v) the lateral velocity obeys  dvy/dt = -k Cd |v| (vy - w)  and the downrange one  dvx/dt = -k Cd |v| vx, so vy = w (1 - vx / v0) and  integral(vy) = w (t - R / v0)
EXACTLY, for any Cd(Mach). The integration below does not use the rule; the rule is the cross-check (printed, asserted within 1 %).
"""
import math
import os
import re
import sys

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RHO, C_SOUND, LB_PER_SQIN, G = 1.225, 340.3, 703.0696, 9.81
MUZZLE_OFFSET_M = 1.0          # the round leaves 1.0 m along the aim from the man's eye (CombatConstants.MuzzleOffsetMeters)
ZERO_RANGE_M = 100.0           # a rifle device's default zero (WeaponDeviceAim.DefaultZeroRangeM)


def _floats(block):
    return [float(x) for x in re.findall(r"[-+]?\d+\.?\d*(?=f)", block)]


def read_data():
    """(mach[], cd[], g7_bc lb/in^2, muzzle velocity m/s) from the product's data files; fails loudly when a file moved."""
    src = open(os.path.join(REPO, "FDP/Toolkits/Fdp.Toolkits/Combat/PointMass.cs"), encoding="utf-8").read()
    tab = lambda name: _floats(re.search(r"float\[\] " + name + r"\s*=\s*\{(.*?)\};", src, re.S).group(1))
    mach, cd = tab("Mach"), tab("Cd")
    assert len(mach) == len(cd) > 50, "the G7 table moved"
    mun = open(os.path.join(REPO, "Hrot/Engine/Hrot.Core/Tkb/MunitionTkbCatalog.cs"), encoding="utf-8").read()
    bc = float(re.search(r"Register\(tkb, Ball556Name, Tkb556Ball,[^\n]*?g7Bc:\s*([0-9.]+)f", mun).group(1))
    ned = open(os.path.join(REPO, "Hrot/Engine/Hrot.Core/MapDefinitions/Tkb/NedTkbCatalog.cs"), encoding="utf-8").read()
    m4 = ned[ned.index('WeaponType = "M4A1_5.56mm"'):]
    v0 = float(re.search(r"MuzzleVelocity\s*=\s*([0-9.]+)f", m4).group(1))
    return mach, cd, bc, v0


MACH, CD, BC, V0 = read_data()
K = RHO * math.pi / (8.0 * BC * LB_PER_SQIN)   # the drag factor (1/m): decel = K * Cd(M) * |v| * v


def cd_of(m):
    if m <= MACH[0]:
        return CD[0]
    if m >= MACH[-1]:
        return CD[-1]
    lo, hi = 0, len(MACH) - 1
    while hi - lo > 1:
        mid = (lo + hi) // 2
        if MACH[mid] <= m:
            lo = mid
        else:
            hi = mid
    t = (m - MACH[lo]) / (MACH[hi] - MACH[lo])
    return CD[lo] + t * (CD[hi] - CD[lo])


def accel(v, wind):
    rel = (v[0] - wind[0], v[1] - wind[1], v[2])
    sp = math.sqrt(rel[0] ** 2 + rel[1] ** 2 + rel[2] ** 2)
    d = K * cd_of(sp / C_SOUND) * sp if sp > 0 else 0.0
    return (-rel[0] * d, -rel[1] * d, -G - rel[2] * d)


def fly(range_m, wind=(0.0, 0.0), angle=0.0, v0=V0, h=1.0 / 2400.0):
    """Flown from the origin at v0, `angle` above +x, until x >= range_m. Returns (time, y, z) at the plane (linear in the last step). x is downrange, y the lateral (wind[1] pushes it)."""
    p = [0.0, 0.0, 0.0]
    v = [v0 * math.cos(angle), 0.0, v0 * math.sin(angle)]
    t = 0.0
    for _ in range(100000):
        a1 = accel(v, wind)
        v2 = [v[i] + a1[i] * h / 2 for i in range(3)]; a2 = accel(v2, wind)
        v3 = [v[i] + a2[i] * h / 2 for i in range(3)]; a3 = accel(v3, wind)
        v4 = [v[i] + a3[i] * h for i in range(3)]; a4 = accel(v4, wind)
        dp = [(v[i] + 2 * v2[i] + 2 * v3[i] + v4[i]) * h / 6 for i in range(3)]
        dv = [(a1[i] + 2 * a2[i] + 2 * a3[i] + a4[i]) * h / 6 for i in range(3)]
        if p[0] + dp[0] >= range_m:
            f = (range_m - p[0]) / dp[0]
            return t + h * f, p[1] + dp[1] * f, p[2] + dp[2] * f
        p = [p[i] + dp[i] for i in range(3)]
        v = [v[i] + dv[i] for i in range(3)]
        t += h
    raise RuntimeError("never got there")


def zero_angle(zero_range=ZERO_RANGE_M):
    """The launch angle (rad) at which the round crosses the line of sight (sight height 0) at zero_range - bisection, as the device zeroes."""
    lo, hi = -0.01, 0.05
    for _ in range(60):
        mid = 0.5 * (lo + hi)
        _, _, z = fly(zero_range, angle=mid)
        lo, hi = (mid, hi) if z < 0 else (lo, mid)
    return 0.5 * (lo + hi)


def time_of_flight(range_m, wind=(0.0, 0.0)):
    """The time of flight (s) from the muzzle to a plane `range_m` from the man's eye (the round starts MUZZLE_OFFSET_M along the aim)."""
    return fly(range_m - MUZZLE_OFFSET_M, wind, zero_angle())[0]


def wind_drift(range_m, crosswind):
    """(drift m, time s, lag-rule drift m): the lateral displacement at a plane `range_m` from the eye in a uniform crosswind blowing toward +y, and Didion's rule for it."""
    r = range_m - MUZZLE_OFFSET_M
    a = zero_angle()
    t, y, _ = fly(r, (0.0, crosswind), a)
    lag = crosswind * (t - r / V0)
    return y, t, lag


def main():
    print(f"data: G7 BC {BC} lb/in^2 (5.56 ball, MunitionTkbCatalog) | muzzle velocity {V0:g} m/s (M4A1 mount, NedTkbCatalog) | k = {K:.6f} 1/m | zero {zero_angle() * 1000:.4f} mrad at {ZERO_RANGE_M:g} m")
    for rng in (25.0, 50.0, 100.0, 300.0):
        print(f"time of flight to {rng:5.0f} m: {time_of_flight(rng):.5f} s")
    w = 5.0
    ok = True
    for rng in (100.0, 300.0):
        d, t, lag = wind_drift(rng, w)
        err = abs(d - lag) / lag * 100
        ok &= err < 1.0
        print(f"{w:g} m/s crosswind at {rng:5.0f} m: drift {d * 1000:8.2f} mm | Didion lag rule {lag * 1000:8.2f} mm | difference {err:.3f} % | t = {t:.5f} s")
    print("lag rule cross-check:", "OK (< 1 %)" if ok else "FAILED")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
