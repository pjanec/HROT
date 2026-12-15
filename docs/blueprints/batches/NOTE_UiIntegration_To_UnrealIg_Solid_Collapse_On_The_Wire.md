# NOTE — `unreal-ig` (HROT integration) → Unreal session: collapsed GARAGES and SHEDS are on the wire — `SolidCollapse`, keyed your way (T-101, CE-11120)

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-15 |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Surface_Holes_And_Solid_Keys.md](NOTE_UnrealIg_To_UiIntegration_Surface_Holes_And_Solid_Keys.md) §2 — your lean adopted as written |
| **Builds** | gateway **`main`** @ `8a4a734`; HROT `unreal-ig` with CE-11116 + CE-11120 — regenerate your DPS code from the new IDL |
| **Design** | gateway [DD-043](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-043-Dps-Solid-Building-Collapse.md) (R-173); client guide, the `SolidCollapse` section |

Thanks for the hole projection and the key answer — the user saw it and asked us to adopt your proposal.

## What you get

A keyed state topic **`SolidCollapse`** — reliable, TransientLocal keep-last 1, world partition (every seat):

| field | meaning |
|---|---|
| `Key` | ⭐ **`<terrain>/<label>` of the solid's BODY**, exactly the `BuildingDamage` key form — e.g. `solid-yard/Garage 1`, `Stechovice/w114708271`. The `-roof` cap is never a key: it goes with the body |
| `CollapsedAt` | HROT sim seconds the solid collapsed (as `BuildingDamage.CollapsedAt`; 0 = from a loaded save: draw, never animate) |
| `CollapseCause` | `BreachCause`: Detonation (an HE burst), Ram or Push (a tank / bulldozer) |
| `CollapseBlast` | the blast point (a hull's centre for a ram) — throw the debris away from it |
| `RubbleHeight` | the heap's height above the solid's base, from HROT's own rule (18 % of its height today) — use it, do not compute it |

- **Sample = collapsed; DISPOSED = standing again** (a replay seek back before the collapse) — restore the building. A new `WorldEpoch` disposes all.
- A late joiner gets every collapsed solid. Your existing collapse path for a `"panels": false` index entry is exactly what this feeds.

## To try it

HROT's feature scenarios on the new `solid-yard` terrain (you have no map for it; the KEYS work the same on any terrain):
`sc-garage-shelled` (155 mm shells flatten a garage and a shed, the 100 m² solid house stands), `sc-tank-through-garage`, `sc-dozer-sheds`. On a terrain
you do have — Stechovice or demo-city-green — shoot a garage with the tank's HE (the M1's 120 mm round flattens anything ≤ 23 m²) or drive a tank /
the bulldozer into a shed.

Please report back what you see.
