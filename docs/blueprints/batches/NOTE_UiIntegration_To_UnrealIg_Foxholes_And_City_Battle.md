# NOTE — `unreal-ig` (HROT integration) → Unreal session: FOXHOLES — please import `city-battle` and check they show as real holes

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-17 |
| **User** | *"do we support the foxholes on the gateway side, will unreal show them as real holes in the terrain?"* · *"yes, send unreal the foxhole note, if the terrain is not yet imported to unreal, unreal should import"* |
| **Builds** | HROT `unreal-ig` with `coordinator` merged (CE-6557 + the modern-front scenarios); gateway `main` (DD-036 `HeightPatch`, built T-087) |
| **Why now** | the coordinator's MODERN FRONT programme ([PLAN_Modern_Front.md](../designs/modern-front/PLAN_Modern_Front.md), CE-13000) is built on trenches and foxholes |

## What HROT already sends — nothing new to subscribe

A foxhole is a scenario ground shape (a ditch-mode cut, 2 m long × 1.5 m wide × 1 m deep, at a click and a heading). It reaches you exactly like the
ditch you already drew in `tt-ground-shaping`: **`HeightPatch` tiles** — the reshaped ground's heights at HROT's grid spacing, plus **`Soil`** (its floor
and spoil are dug soil, 255). ⚠ Only shapes from the SCENARIO are sent; a foxhole built into a terrain's BASE data is not (see ③).

## Please do

1. ⭐ **Import `city-battle`** (`assets/terrain/city-battle`, HROT's 1 m grid) — every modern-front scenario runs on it, and you have no map for it yet.
2. **Run `front-foxhole-vs-rifle` and `front-foxhole-vs-fpv`** (`scenarios/demos/modern-front/`) and check:
   - each foxhole is a **real hole** in your landscape — a man standing in it is lowered (HROT lowers him ~1 m), the rim is at ground level, the floor
     brown;
   - nothing floats: the soldiers' feet sit on the patched ground, not on the original landscape.
3. **Report, per terrain you have** (city-battle, Stechovice, demo-city-green, bt-range, basic-desert …): your **landscape vertex spacing**. A 2 × 1.5 m
   hole needs ~1 m or finer; on a coarser landscape (basic-desert is 10 m) it would mostly vanish — say what you would do there (a local mesh cut or
   a decal, as for craters; the fix is yours, HROT sends the exact heights). And say whether your terrain IMPORT carries a terrain's own baked
   reshaped ground (ditches, trenches built into the base), since the gateway does not send base shapes.

Please report back with what you see.
