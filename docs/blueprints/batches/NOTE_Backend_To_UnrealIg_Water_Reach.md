<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9.6 "the reach — CE-3915" and §9.8 the one liquid stream
-->
# NOTE backend → unreal-ig (cc ui) — the water streams are slower, so they reach real distances (CE-3915) — FYI, nothing to do

**Dispatched at** the commit that adds this file. 🔒 User, `2026-12-28`: *"shorten the water reach to realistic distances"*.

| stream | was | now | best reach (45°, v²/g) |
|---|---|---|---|
| fire hose (munition 6081) | 20 m/s | **15.7 m/s** | ≈ 41 m → **≈ 25 m** |
| roof monitor (munition 6082) | 32 m/s | **24.3 m/s** | ≈ 104 m → **≈ 60 m** |

Flow and splash unchanged. The arc formula is unchanged and still drag-free — `Origin + V·t − ½·9.81·t²` with `V` as `LiquidStream` sends it (R-3136) —
so **nothing changes on your side**: the samples simply carry the lower `V`, and the drawn arc matches the sim's as before.
