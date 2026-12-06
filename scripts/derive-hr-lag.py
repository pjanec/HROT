#!/usr/bin/env python3
"""derive-hr-lag.py - the DERIVED numbers behind the G-4b heart-rate scenarios (docs/designs/training/DESIGN_Marksmanship_Training.md §28, CE-4810 part b).

The fake belt (Hrot/Subsystems/Hrot.AI.Behaviors/Devices/HeartRate/HeartRateSensorBehavior.cs) answers  target = rest + exertion * min(speed / runSpeed, 1) + stressGain * stress  through a
first-order lag of tau seconds on SIM time. This script integrates  d(bpm)/dt = (target - bpm) / tau  by an INDEPENDENT explicit scheme (Euler, 1/2400 s, double precision - the product
uses the exact per-tick exponential step instead) and checks it against the closed form  bpm(t) = target + (bpm0 - target) * exp(-t / tau)  within 0.1 bpm. The DATA it reads from the product
(the defaults, the walking speed) are parsed from source, never copied: a moved default fails loudly. The generator (gen-marksmanship-scenarios.py) imports `bpm_at`, `walk_target`.

    python3 scripts/derive-hr-lag.py       # the table: the resting value, the walking target, the curve at 5 / 10 / 15 / 30 / 60 s and the time to a given zone
"""
import math
import os
import re

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def read_data():
    """(rest, exertion, run_speed, stress_gain, tau, walk_speed) from the product's own constants."""
    src = open(os.path.join(REPO, "Hrot/Engine/Hrot.Core/MapDefinitions/Behavior/HeartRateParamsJsonDto.cs"), encoding="utf-8").read()
    m = re.search(r"DefaultRest = ([0-9.]+)f, DefaultExertion = ([0-9.]+)f, DefaultRunSpeed = ([0-9.]+)f, DefaultStressGain = ([0-9.]+)f, DefaultTauSeconds = ([0-9.]+)f", src)
    rest, exertion, run_speed, stress_gain, tau = (float(x) for x in m.groups())
    lb = open(os.path.join(REPO, "FDP/Toolkits/Fdp.Toolkits/Animation/LocomotionBlend.cs"), encoding="utf-8").read()
    walk = float(re.search(r"public const float WalkSpeed = ([0-9.]+)f", lb).group(1))
    return rest, exertion, run_speed, stress_gain, tau, walk


REST, EXERTION, RUN_SPEED, STRESS_GAIN, TAU, WALK_SPEED = read_data()


def target(speed, stress=0.0):
    return REST + EXERTION * min(max(speed, 0.0) / RUN_SPEED, 1.0) + STRESS_GAIN * min(max(stress, 0.0), 1.0)


def walk_target(stress=0.0):
    """The scripted `walk` is Gait 1 = WalkSpeed (premise (a): the scripted station cannot make a man RUN)."""
    return target(WALK_SPEED, stress)


def bpm_at(t, bpm0, tgt, tau=None):
    """The closed form."""
    tau = TAU if tau is None else tau
    return tgt + (bpm0 - tgt) * math.exp(-t / tau)


def euler_at(t, bpm0, tgt, tau=None, dt=1.0 / 2400.0):
    tau = TAU if tau is None else tau
    b = bpm0
    for _ in range(int(round(t / dt))):
        b += (tgt - b) / tau * dt
    return b


def time_to(level, bpm0, tgt, tau=None):
    """Seconds for the lag to reach `level` (between bpm0 and tgt); None when it never does."""
    tau = TAU if tau is None else tau
    if not (min(bpm0, tgt) < level < max(bpm0, tgt)):
        return None
    return -tau * math.log((tgt - level) / (tgt - bpm0))


def read_motion():
    """(run top speed, accel, arrive m) from the product: the soldier type's MaxSpeedFwd / MaxAccel (UrbanCombatTkbCatalog, the line that says 'a person can RUN'), HumanGait.StopDecel (the person's velocity approaches
    the wanted one at max(MaxAccel, StopDecel), ManualMotion.Person) and the scripted station's ArriveM."""
    cat = open(os.path.join(REPO, "Hrot/Engine/Hrot.Core/Tkb/UrbanCombatTkbCatalog.cs"), encoding="utf-8").read()
    m = re.search(r"AvoidanceRadius = VehicleParametersDto\.CloseOrderAvoidanceRadius, Length = 0\.6f, Width = 0\.4f, MaxSpeedFwd = ([0-9.]+)f, MaxAccel = ([0-9.]+)f", cat)
    top, acc = float(m.group(1)), float(m.group(2))
    hg = open(os.path.join(REPO, "FDP/Toolkits/Fdp.Toolkits/CarKinem/Controllers/HumanGait.cs"), encoding="utf-8").read()
    dec = float(re.search(r"StopDecel = ([0-9.]+)f", hg).group(1))
    ss = open(os.path.join(REPO, "Hrot/Subsystems/Hrot.Editor/Director/ScriptedStation.cs"), encoding="utf-8").read()
    arrive = float(re.search(r"ArriveM = ([0-9.]+)f", ss).group(1))
    return top, max(acc, dec), arrive


RUN_TOP, MOTION_ACCEL, ARRIVE_M = read_motion()


def trace(moves, t_end, y0=0.0, dt=1.0 / 64.0, accel=None, arrive=None):
    """The scripted body's speed over time: `moves` = [(t, "walk" | "run", y_dest)] along ONE axis. From t he is sent forward (top = WalkSpeed or RUN_TOP) until within ARRIVE_M of the destination, then forward 0; his
    velocity approaches the wanted one at the person's acceleration (ManualMotion.Person). Returns [(t, speed)]."""
    accel = MOTION_ACCEL if accel is None else accel
    arrive = ARRIVE_M if arrive is None else arrive
    y, v, out, t, k, cur = y0, 0.0, [], 0.0, 0, None
    while t <= t_end + 1e-9:
        while k < len(moves) and moves[k][0] <= t:
            cur = moves[k]; k += 1
        wanted = 0.0
        if cur is not None and cur[2] - y > arrive:
            wanted = WALK_SPEED if cur[1] == "walk" else RUN_TOP
        out.append((t, v))
        v = wanted if abs(wanted - v) <= accel * dt else v + math.copysign(accel * dt, wanted - v)
        y += v * dt
        t += dt
    return out


def belt_over(speeds, stress=0.0, dt=1.0 / 64.0):
    """The belt's value for a speed trace (the product's exact per-tick step), from REST at t = 0."""
    b, out = REST, []
    for t, v in speeds:
        out.append((t, b))
        b = target(v, stress) + (b - target(v, stress)) * math.exp(-dt / TAU)
    return out


def belt_band(moves, t, y0=0.0, t_end=None):
    """(low, high) of the belt at time t over the product's motion uncertainty: acceleration 3-5 m/s^2 and the arrival 0.5-1.3 m, +/- 0.3 bpm for the tick quantisation."""
    lo, hi = 1e9, -1e9
    for acc in (MOTION_ACCEL - 1.0, MOTION_ACCEL, MOTION_ACCEL + 1.0):
        for arr in (ARRIVE_M - 0.4, ARRIVE_M + 0.4):
            tr = trace(moves, t + 1.0 if t_end is None else t_end, y0, accel=acc, arrive=arr)
            vals = [b for tt, b in belt_over(tr) if abs(tt - t) < 1.0 / 64.0 + 1e-9]
            lo, hi = min(lo, vals[0]), max(hi, vals[0])
    return lo - 0.3, hi + 0.3


def belt_max(moves, t_end, y0=0.0):
    """(low, high) of the belt's HIGHEST value over the run, over the same motion uncertainty."""
    lo, hi = 1e9, -1e9
    for acc in (MOTION_ACCEL - 1.0, MOTION_ACCEL, MOTION_ACCEL + 1.0):
        for arr in (ARRIVE_M - 0.4, ARRIVE_M + 0.4):
            m = max(b for _, b in belt_over(trace(moves, t_end, y0, accel=acc, arrive=arr)))
            lo, hi = min(lo, m), max(hi, m)
    return lo - 0.3, hi + 0.3


def read_stress():
    """The stress model's constants, parsed from Hrot/Subsystems/Hrot.AI.Behaviors/Brains/StressSystem.cs (StressModel, CE-2470 / Temperament section 7.8: incoming fire is a RATE while it goes on, never a count per round)."""
    src = open(os.path.join(REPO, "Hrot/Subsystems/Hrot.AI.Behaviors/Brains/StressSystem.cs"), encoding="utf-8").read()
    f = lambda name: float(re.search(name + r"\s*=\s*([0-9.]+)", src).group(1))
    return {"fire": f("FirePerSecond"), "alone": f("AlonePerSecond"), "outnumbered": f("OutnumberedPerSecond"), "calm": f("CalmPerSecond"),
            "shield": f("NerveShield"), "holds": f("FireHoldsSeconds")}


STRESS = read_stress()


def stress_rate(nerve, alone=True, outnumbered=False):
    """d(Level)/dt while the fire goes on, in the open, no leader near, not yet quiet (StressModel.StepCore):  (FirePerSecond + AlonePerSecond [no friend within 20 m] + OutnumberedPerSecond [enemy share > 0.6]) x (1 - NerveShield x nerve) - CalmPerSecond.
    The effective nerve (TemperamentOf.Effective, obedience-tempered) is the one input the scenario does not fix - hence a range, not a number."""
    up = STRESS["fire"] + (STRESS["alone"] if alone else 0.0) + (STRESS["outnumbered"] if outnumbered else 0.0)
    return up * (1.0 - STRESS["shield"] * nerve) - STRESS["calm"]


def stress_floor_rate():
    """The slowest the Level can rise under continuous fire, whatever the temperament: the most shielded man (nerve 1), alone, not outnumbered. Positive only because the trainee is ALONE (0.06 x 0.5 - 0.03 = 0 with a friend near)."""
    return stress_rate(1.0, alone=True, outnumbered=False)


def fire_is_continuous(gap_seconds):
    """Rounds `gap_seconds` apart keep the 'fire goes on' window open (a round within FireHoldsSeconds): the gunner's 1.3 s cooldown < 2.0 s."""
    return gap_seconds <= STRESS["holds"]


def level_floor(t_since_first_report):
    return max(0.0, stress_floor_rate() * t_since_first_report)


def belt_gain_floor(t_since_first_report, rate=None):
    """The belt's rise over its stand-still value at that time, for a Level that ramps at `rate` from the first report: 50 x rate x (t - tau (1 - e^(-t/tau))) - the stress term (stressGain x Level) through the 15 s lag (a ramp's response)."""
    rate = stress_floor_rate() if rate is None else rate
    t = t_since_first_report
    return STRESS_GAIN * rate * (t - TAU * (1.0 - math.exp(-t / TAU)))


def walk_profile(segments, t_end, stress=0.0, dt=0.05):
    """The belt's value over a timeline: `segments` = [(t0, t1)] the intervals the man WALKS at WalkSpeed (he stands otherwise), the belt at rest (REST) at t = 0. Piecewise exact
    (the target is constant within a step): returns [(t, bpm)] every `dt`."""
    b, out, t = REST, [], 0.0
    while t <= t_end + 1e-9:
        moving = any(a <= t < z for a, z in segments)
        tgt = target(WALK_SPEED if moving else 0.0, stress)
        out.append((t, b))
        b = tgt + (b - tgt) * math.exp(-dt / TAU)
        t += dt
    return out


def max_over(segments, t_end, ramp=0.0):
    """The highest value of the walk timeline; `ramp` shifts every walk interval later by that many seconds (the man's start-up) - the band between ramp 0 and a ramp is the tolerance."""
    shifted = [(a + ramp, z + ramp) for a, z in segments]
    return max(b for _, b in walk_profile(shifted, t_end))


if __name__ == "__main__":
    print(f"stress: fire {STRESS['fire']}/s, alone {STRESS['alone']}/s, calm {STRESS['calm']}/s, nerve shield {STRESS['shield']}, the fire goes on while a round passed within {STRESS['holds']} s")
    print(f"  rate under fire (alone, open): nerve 0 {stress_rate(0.0):.4f}/s . default nerve 0.5 {stress_rate(0.5):.4f}/s . nerve 1 {stress_rate(1.0):.4f}/s  (the floor asserted)")
    print(f"  after 23 s of fire: Level >= {level_floor(23.0):.3f}, belt >= stand-still + {belt_gain_floor(23.0):.2f} bpm  (default nerve: {belt_gain_floor(23.0, stress_rate(0.5)):.1f} bpm - printed, not asserted)")
    print(f"soldier run top {RUN_TOP} m/s, acceleration {MOTION_ACCEL} m/s^2, scripted arrival {ARRIVE_M} m")
    print(f"rest {REST}  exertion {EXERTION}  runSpeed {RUN_SPEED}  stressGain {STRESS_GAIN}  tau {TAU} s  walkSpeed {WALK_SPEED} m/s")
    tgt = walk_target()
    print(f"walking target {tgt:.2f} bpm  (stress 1: {walk_target(1.0):.2f})")
    for t in (5, 10, 15, 30, 60):
        c, e = bpm_at(t, REST, tgt), euler_at(t, REST, tgt)
        assert abs(c - e) < 0.1, (t, c, e)
        print(f"  t {t:>2} s: {c:7.2f} bpm  (Euler {e:7.2f})")
    for z in (80, 90, 92):
        print(f"  reaches {z} bpm after {time_to(z, REST, tgt):.1f} s")
