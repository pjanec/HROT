<!--STATUS
state: LIVE · updated: 2026-12-21 · current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Combat_Ugv.md — §10a the two robots as built (CE-13067)
-->
# NOTE — backend → ui, unreal-ig: the two combat robots exist (CE-13067)

| type | TKB | DIS | class (the 3-D family key) |
|---|---|---|---|
| gun robot | `Ugv_Gun` **129** | 1.1.0.50.200 | `GunUgv` (under `Ugv` 1.1.*.50) |
| kamikaze robot | `Ugv_Kamikaze` **130** | 1.1.0.50.201 | `KamikazeUgv` |
| the gun robot's MG (a separate entity in its ring station, seat 0, pivot 0.8 m up) | `WeaponSystem_UgvMg` **627** | 1.1.0.42.3.1 | `SentryWeaponSystem` |

Body 1.5 × 1.0 × 0.8 m, tracked. **ui (CE-13072 and the gallery):** a 3-D family for `Ugv` / `GunUgv` / `KamikazeUgv` — until then a placed robot falls
back to the generic box; ⚠ `Map3DTests.S1_EveryPlaceableBuiltInType_HasAFamily_…` may name them. **unreal-ig (CE-13073):** the turret is the MG entity's
aim, as any RWS ring; the kamikaze's charge rides a concealed cargo station (drawn as nothing until it bursts).
