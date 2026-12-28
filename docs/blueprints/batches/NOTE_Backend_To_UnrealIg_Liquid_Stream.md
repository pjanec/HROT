<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole note
related-designs:
  - docs/designs/weapons/DESIGN_Flame_Weapons.md §9.8 — owns the stream law and the component
-->
# NOTE backend → unreal-ig (ui copied) — one liquid stream: the arc and where it ends *(CE-3909, user ruling R-3136)*

> 🔒 **User, `2026-12-27`:** *"HROT needs to calculate and send the point where the arc ends … it must come precalculated from HROT"* · *"flamethrower is no
> straight line either, it is pretty much the same as water stream (burning liquid fuel stream)"*

**What changed.** A hose's water AND a flamethrower's burning fuel are now ONE thing in HROT: a stream on a ballistic arc, traced ONCE by the MUSCLE (the SimHost simulation node, from the brain's aim and trigger), published as **`EntityLiquidStream`** (topic of `dtLiquidStream` = **284**, IDL `hrot-sim-desc`, Reliable · TransientLocal · KeepLast 1, key `EntityId` = the
thrower's network id). ⭐ **The gateway forwards it; it computes nothing from terrain.** `FlameJet` gains these fields, or a new twin — your choice.

| field | type | meaning |
|---|---|---|
| `EntityId` | int (key) | the thrower (a man, a vehicle, an aircraft, the dragon) |
| `Active` | byte | 1 flowing · 0 off (the rest keeps the last stream) |
| `Kind` | byte | **0 flame (burning fuel) · 1 water** — the only thing that changes the LOOK |
| `Mount` | byte | the weapon mount (0 primary) |
| `LandedOn` | byte | 1 Ground · 2 Wall (stopped outside) · 3 **Inside** (through a window / door / breach) · 4 Aim (reached, in the open) · 5 Water |
| `OriginX/Y/Z` | float | the nozzle, world metres |
| `VelocityX/Y/Z` | float | launch velocity, m/s |
| `FlightSeconds` | float | time from the nozzle to the landing |
| `LandingX/Y/Z` | float | ⭐ **where it ends** — draw the splash / the fire / the steam here |
| `Building`, `Room` | int | the building it came down in / against, and inside the room (−1 none) |
| `FlowLps` | float | water litres per second (flame 0) |
| `SplashRadiusM` | float | the radius it wets / splashes burning fuel where it lands |
| `Intensity`, `BurnSeconds` | float | flame: 0..1 and how long what it lights burns (water 0) |
| `HalfAngleRad` | float | the stream's spread: its width grows by tan(HalfAngle) per metre along the arc |

⭐ **The arc formula (both kinds, z up):** `P(t) = Origin + Velocity·t − ½·(0, 0, 9.81)·t²`, for **t ∈ [0, FlightSeconds]**. `P(FlightSeconds)` equals `Landing`
(within float rounding). ⛔ Do not trace further — HROT already stopped it at the wall / ground / window sill it hit.

**When it is sent:** on change only (a new aim, a moving nozzle, on / off). A late joiner gets the last sample (TransientLocal).

**ui:** `FlameLook` now draws water from the component (a cross-lane edit by backend, in the commit); the flame jet in `EffectLayer` still draws the cone from
`FlameJets` — switching it to `LiquidStream` (Kind 0) is yours when convenient; the numbers are the same arc.
