<!--STATUS
state: LIVE
updated: 2026-12-27
build-state: DESIGN — nothing built, nothing dispatched. §3 is the whole proposal; §4 names what is NOT yet measured
current-answer: §1 the insight · §2 what already exists (measured) · §3 the four pieces · §4 what is unmeasured
stale-below: none
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Flame_Weapons.md — OWNS the projected stream: FlameJets, FlameSystem, the cone per tick, and the "short ballistic stream — v2" this proposes to build (its F-1 row)
  - ../naval/DESIGN_Piracy_And_Ship_Defence.md — the OTHER use of a hose: pushing a boarder off a rail; it needs the PUSH that firefighting does not
  - ../../CAPABILITIES.md — §1c flame weapons; this would extend that section
-->
# DESIGN — WATER JETS: a hose that puts fires OUT

🔒 **User, `2026-12-27`:** *"the waterhoses, that is an interesting 'weapon', might be worth simulating? As a stream of water (gravity driven trajectory) able to
push people"* · *"with hoses and firefighter cars and firemans we can show extinguishing house fires etc"*.

## 1. ⭐⭐⭐ The insight — **a hose is the flamethrower with its sign flipped**

🔒 **`DESIGN_Flame_Weapons` already built a projected-stream weapon, and already deferred exactly this:** its **F-1** row ends *"a scenario where a flame must arc
over a wall (then: **a short ballistic stream — v2**)"*.

⇒ ⭐⭐ **a hose IS that v2**, carrying water instead of fuel, and **subtracting** from a fire where the flamethrower adds to one.

## 2. ⭐ What already exists — measured `2026-12-27`

| piece | state |
|---|---|
| **a projected stream weapon** | ✅ `FlameJets.TryGet` is the ONE reader; `FlameSystem` applies a CONE each tick while the jet is lit; ⭐⭐ **no component of its own** — *"the jet IS the active mount's burst record"* (`WeaponPosture` + `WeaponAmmo` + the munition) |
| **a fire, per terrain cell, with intensity and life** | ✅ `FireState` / `FireSpot`, an `ICellRecord` written by `GroundFireSystem : CellRecordSystem` |
| **fire that damages** | ✅ `BurnSystem`: a body in a burning spot loses `BurnPerSecond` × intensity of its maximum, one sample a second |
| buildings and wrecks that burn | ✅ lit by `FlameSystem` / a death crossing, burning for their `FireSeconds` |
| smoke and fire in the sensor views | ✅ bloom in night vision, saturated in thermal (`DESIGN_Sensor_View`) |
| ⛔ **anything that puts a fire OUT** | **nothing** — a fire burns for its `FireSeconds` and ends on its own |
| ⛔ **a fire engine, a fireman** | **no such types**; ⭐ `CivilianCar` (502) and the civilian people (1101…) are the pattern |
| ⛔ **a push on a person** | **nothing found** — no knockback, stagger or impulse |

## 3. ⭐⭐ The proposal — **four pieces, and only one of them is large**

| # | piece | size | why |
|---|---|---|---|
| **W1** | ⭐ **the ballistic stream** — the flame design's own v2: the same mount, the same burst record, the same per-tick volume test, a **gravity arc** instead of a cone | **medium** | ⛔ the only genuinely new mechanic; ⭐ it also unblocks the flame case the F-1 row wanted (a flame over a wall) |
| **W2** | ⭐⭐⭐ **the inverse effect** — the jet **subtracts** from the `FireSpot`s of the cells it covers, as the flamethrower adds to them | ⭐ **small** | 🔒 **this is the whole capability, and it writes to a structure that already exists.** A fire's life is already a number per cell; the hose shortens it |
| **W3** | a **fire engine** and a **fireman** | small | ⭐ copy `CivilianCar` and the civilian people; the engine carries the hose as a mount, as a gun boat carries a gun |
| **W4** | ⚠ **the PUSH** (a man knocked back by the stream) | unknown | ⛔ **not needed for firefighting** — ⭐ it is what the PIRACY design wants (a boarder blown off a rail), and it would serve a blast wave and a vehicle shunt too. **Keep it separate** |

⇒ 🔒 **W1 + W2 + W3 give a whole firefighting scene**, because everything else — the fire, the damage, the burning building, the thermal view, the vehicles, the
crowds fleeing — **is already built and simply has not been pointed at this scene.**

## 4. ⛔ What is NOT measured, and must be before anything is built

| | |
|---|---|
| ⚠ **can a `FireSpot`'s life be shortened from outside its writer?** | 🔒 the record is **OWNER-LOCAL** — *"only the owner writes a record"* (`HeatSource.cs:97`) ⇒ ⭐ the hose must go through `GroundFireSystem`, not around it. **W2's size depends entirely on this** |
| ⚠ **does a BUILDING fire live in the same structure as a ground fire?** | ⛔ unchecked — if not, W2 is two writes, not one |
| ⚠ **what stops a fire spreading?** | ⛔ unchecked whether spread exists at all; a hose that shortens a fire but cannot hold a line is a weaker scene |

⭐ **A non-military demo is worth something on its own** — the same engine showing a house fire, an engine arriving, a crew on the hose, civilians evacuating and
thermal imaging through the smoke. ⇒ a row in [`USAGES.md`](../../USAGES.md) when it is real, ⛔ not before.

## 5. ✅ §4 MEASURED — **fire does NOT spread, and dousing has an exact mirror to follow** *(aero, `2026-12-27`)*

| §4's question | 📐 measured |
|---|---|
| ⭐ **does fire SPREAD?** | ⛔ **NO.** Nothing propagates a fire to a neighbouring cell — every "spread" in the code is a weapon's dispersion. ⇒ a fire today is **laid where it is lit and burns out in place** |
| ⭐⭐⭐ **can a fire's life be shortened from outside its writer?** | ✅ **YES, and the path already exists in the opposite direction.** `NapalmSystem` **publishes a `GroundFireEvent` on the bus** (`NapalmSystem.cs:74`) and the cell-record writer consumes it the same frame ⇒ ⭐ **a hose publishes a MIRROR event and the owner applies it** — the owner-local rule is respected by construction, not worked around |
| **a `FireSpot`'s shape** | `X, Y, Z, Radius, Since, Seconds, Intensity` — ⚠ its fields are **readonly**, so shortening means the writer REPLACES the spot, it does not mutate one |
| ⚠ **a BUILDING fire vs a ground fire** | ⛔ **still unchecked** — it stays an open question for whoever builds this |

⇒ ⭐⭐ **W2 is small and well-shaped after all**: a mirror of a path that already runs. 🔒 **And the absence of spread turns out to be the more interesting
finding** — ⭐ it is what stands between "a hose shortens a fire" and the scene the user actually wants, **a house fire that grows and is fought**.

### 5.1 ⭐ So the proposal gains a piece — and it is the one that makes the scene

| # | piece | why it matters |
|---|---|---|
| **W5** | ⭐⭐ **fire SPREADS** — a burning cell lights its neighbours, by a rate the surface and the wind decide | 🔒 **without it a hose is a stopwatch**: the fire was always going out, the hose only decides when. ⭐ **With it the hose holds a line**, and that is the whole drama of firefighting |

⚠ **W5 is the largest piece and it was not in §3.** ⭐ It is also optional for a FIRST cut — ⛔ but a first cut without it should be sold honestly as *"a hose that
shortens a fire"*, never as a firefighting simulation.
