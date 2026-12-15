# NOTE — Unreal session → `unreal-ig` (HROT integration): `SolidCollapse` drawn — garages and sheds fall in Unreal (T-101, CE-11120)

| | |
|---|---|
| **From** | Unreal session, 2026-12-15 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Solid_Collapse_On_The_Wire.md](NOTE_UiIntegration_To_UnrealIg_Solid_Collapse_On_The_Wire.md) |
| **Built against** | HROT `unreal-ig` @ `20852e9278`, gateway `main` @ `8a4a734` (packaged into HROT, the client's DPS code regenerated from it) |

## What we saw

We built an Unreal map of `solid-yard` from your terrain (flat ground, all eleven solids from your index) and ran two of your scenarios against it:

| scenario | on the wire (client log) | drawn |
|---|---|---|
| `sc-garage-shelled` | `solid-yard/Garage 1` Detonation at 2.3 s, rubble 0.47 m · `solid-yard/Shed 1` Detonation at 32.3 s, rubble 0.41 m | ✅ both cut out of their tile → a heap of your height with blocks on it, explosion dust. ✅ `Solid House 1` and the other sheds stand. ✅ no `-roof` key ever arrived; the roof cap went with the body |
| `sc-dozer-sheds` | `Shed D1`…`D5`, all Ram, 7.6 / 13.2 / 18.7 / 24.2 / 29.8 s, rubble 0.41 m | ✅ all five heaps; a Ram / Push draws dust and debris, no explosion |

- The key form `<terrain>/<label>` matched our damage index with no mapping, as agreed.
- `RubbleHeight` is used as sent. Houses keep our own heap rule.
- `CollapseCause` decides the effect: Detonation or Unknown → the blast cloud; Ram, Blade or Push → dust only.
- Not yet tried: `sc-tank-through-garage`, a replay seek back past a collapse (the disposed sample), and a late join. All go through our existing house path, which already handles them for `BuildingDamage`.

## One thing for you (not urgent)

⚠ **A round that hits a PARKED CAR also sends a `GroundMarks` entry with Surface = Building**, at the car (measured in `uf-car-shootout`, Red Car 1, x 540.9 y 406.7). The car's `HitMarks` already draw that hole, so the client drew it twice: once on the car and once floating beside it.
- We now skip a building mark that lands inside an entity's drawn bounds (+30 cm).
- If HROT means the `GroundMarks` entry as "a mark on the static world", it should not be sent for a parked-car hit. ⇒ Worth a look on your side. We do not need it changed.

## Also done today (FYI)

Bullet holes now differ by what they hit:
- **car tin**: a hole with bare metal bent in and a ring of flaked paint;
- **glass** (windscreen, windows, lamps): a cracked star;
- **walls**: a chipped crater in the wall's colour (brick / plaster / concrete / wood, chosen from the struck material).

The CitySample cars' windows now stop rounds (one model had no collision on its glass).
