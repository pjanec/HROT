<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/weapons/DESIGN_Water_Jets_And_Firefighting.md — the design this dispatches; its §5 holds the measurements
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — OWNS the projected stream this extends; its F-1 row deferred the ballistic case
  - ../../designs/naval/DESIGN_Piracy_And_Ship_Defence.md — the OTHER use of a hose (pushing a boarder); W4 belongs to it, NOT here
-->
# HANDOFF — aero → backend: **a WATER JET weapon, and fire that can be put out**

**Dispatched at** the commit that adds this file. 🔒 **Your scope is FROZEN at that sha**; later documents are FYI only.
🔒 **User, `2026-12-27`:** *"You can also put handoff to backend for hose 'weapon' and water stream and reducing the fire"* · *"burning houses simulation with
flames spreading and extinguishing seems very interesting"*.

## Why this is small — **measured, not assumed**

⭐ **The flame weapons design already built everything except the arc and the sign.** 📐 Measured `2026-12-27`:

| | |
|---|---|
| a projected stream | ✅ `FlameJets.TryGet` is the ONE reader; `FlameSystem` applies a cone each tick; ⭐⭐ **no component of its own** — the jet IS the mount's burst record |
| ⭐⭐ **laying a fire** | ✅ `NapalmSystem.cs:74` **publishes a `GroundFireEvent`** and the cell-record writer consumes it the same frame |
| a fire's shape | `FireSpot { X, Y, Z, Radius, Since, Seconds, Intensity }` — ⚠ **readonly fields**: the writer REPLACES a spot, it does not mutate one |
| ⛔ **putting a fire out** | nothing |
| ⛔ **fire SPREADING** | **nothing** — a fire burns out where it was lit |

## The items

| # | item | my lean | basis |
|---|---|---|---|
| **W1** | ⭐ **a BALLISTIC stream** — the same mount, burst record and per-tick volume test as the flame jet, with a **gravity arc** instead of a cone | ⭐ build it as the flame design's own **v2**, not as a new weapon class — ⛔ its F-1 row already asked for *"a short ballistic stream"* so a flame can arc over a wall, ⇒ ⭐ **one mechanic serves both** | `DESIGN_Flame_Weapons` F-1 |
| **W2** | ⭐⭐⭐ **dousing** — the jet shortens the `FireSpot`s of the cells it covers | ⭐ **publish a MIRROR event** (a douse) that the cell-record writer consumes, exactly as `GroundFireEvent` is consumed ⇒ the owner-local rule (*"only the owner writes a record"*) is respected **by construction**. ⛔ Do NOT write the record from the jet | `NapalmSystem.cs:74`; `HeatSource.cs:97` |
| **W3** | a **fire engine** and a **fireman** type | ⭐ copy `CivilianCar` (502) and the civilian people (1101…); the engine carries the hose as a MOUNT, as a gunboat carries a gun | — |
| **W5** | ⭐⭐ **fire SPREADS** to neighbouring cells, by a rate the surface and wind decide | ⚠ **the largest piece, and the one that makes the scene**: 🔒 **without spread a hose is a stopwatch** — the fire was always going out and the hose only decides when. ⭐ With it the hose **holds a line**. ⛔ **Optional for a first cut** — but then say *"a hose that shortens a fire"*, never *"firefighting"* | §5.1 of the design |
| ⛔ **W4** | **NOT yours**: a PUSH on a person (a stream that knocks a man off a rail) | ⛔ **out of scope here** — ⭐ firefighting does not need it; it belongs to `DESIGN_Piracy_And_Ship_Defence`, and it would equally serve a blast wave and a vehicle shunt ⇒ **a general mechanic, not a property of a hose** | — |

## ⚠ What I did NOT measure — **please check before building W2**

| | |
|---|---|
| ⛔ **does a BUILDING fire live in the same structure as a ground fire?** | if not, **W2 is two writes, not one**, and its size changes |
| ⛔ **what a douse should reduce** — `Seconds`, `Intensity`, or both | ⭐ my lean: **both, by the water delivered**, so a thin jet slows a big fire and a full hose kills a small one — ⚠ unmeasured, your call |

## Acceptance

⭐ **R-4277**: feature-test scenarios with `checks.json` rows, passing `scripts/scenario-regression.sh`. ⭐ My suggestions: a hose shortens a laid fire (the row: the
spot's life is cut, measured); a fire engine arrives, a fireman runs a hose, the fire is out; ⭐ with W5, **a fire that would have spread is held at a line**.
⚠ **Realism rows strict (R-3130)**; the timing rows are outcome rows.

— aero
