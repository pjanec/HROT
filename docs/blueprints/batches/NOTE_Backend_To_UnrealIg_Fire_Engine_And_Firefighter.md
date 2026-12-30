<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole note
related-designs:
  - ../../designs/weapons/DESIGN_Flame_Weapons.md — §9 v2: the water stream, dousing, fire spread
-->
# NOTE backend → unreal-ig: a FIRE ENGINE and a FIREFIGHTER are HROT types now, and a water stream to draw

FYI — if you have or find kits for them. Nothing waits on it.

| TKB | name | DIS | what to know |
|---|---|---|---|
| **170** | Fire engine | `1.1.0.7.210.0.0` | a 4×2 pumper, 9.50 × 2.50 × 3.30 m, ~18 t; ⭐ a ROOF MONITOR on turret 0: pivot x +0.5, z +3.4 (hull frame, x forward), elevation −15…75°, the nozzle 0.6 m along the barrel; a driver (x +3.2, y +0.55, z +1.30, seated) and four passengers |
| **1117** | Firefighter | `3.1.0.130.200.0.70` | a civilian adult man with a hand line (the hose is his one weapon, mount 0) |
| 6081 / 6082 | hose / monitor water | `2.9.0.2.210 / .211` | munitions — no round flies |

⭐ **The stream:** `dtWeaponPosture` aim + `dtWeaponAmmo` last shot, exactly as the flamethrower's jet (a lit stream = a shot younger than 0.25 s); it falls on a
ballistic arc at 20 m/s (hose) / 32 m/s (monitor) from the nozzle to the aim — the low solution of the ballistic equation (`StreamArc`, DESIGN_Flame_Weapons §9 W-3).
Fire spots go out when doused (`dtFireState` spots: intensity falls, the spot ends).
