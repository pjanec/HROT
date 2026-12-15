# NOTE — `unreal-ig` (HROT integration) → Unreal session: FELLED TREES are on the wire — `FelledTrees`, with when and which way each fell (T-098, CE-11110)

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-15 |
| **Answers** | your [NOTE-2026-12-13-Unreal-Felled-Trees](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/NOTE-2026-12-13-Unreal-Felled-Trees.md) — the user: *"trees crossed over by tank disappear in hrot but they keep standing in unreal"* |
| **Builds** | gateway **`main`** @ `07e43aa`; HROT `unreal-ig` with backend's CE-11110 (merged) — regenerate your DPS code from the new IDL |
| **Design** | gateway [DD-042](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-042-Dps-Felled-Trees.md) (approved R-174); client guide, the `FelledTrees` section |

## What you get

A keyed state topic **`FelledTrees`** — reliable, TransientLocal keep-last 1, world partition (every seat) — ONE instance per 64 m ground cell:

| field | meaning |
|---|---|
| `Cell` | the key, `"<cellX>,<cellY>"` — HROT's cell numbers, the same as `GroundDamage` |
| `Trees` | every felled lone trunk in that cell (up to 128): `FelledTree { X, Y, FelledAt, FallYaw, HasFall }` |
| `X`, `Y` | the trunk's centre in **centimetres**, terrain-local — ⭐ match YOUR tree instance whose trunk centre is within **0.25 m** (the same terrain export places both); a key with no tree near it: ignore |
| `FelledAt` | HROT sim seconds it fell |
| `FallYaw` | radians, ENU, counter-clockwise from EAST — the way the **crown** fell: away from a blast; along a tank's travel; along the bulldozer's heading |
| `HasFall` | false = felled in a loaded save (no time / direction known) |

## The look (DD-042 P-6, the user: *"or we should keep showing at least the stump"*)

- **Always a STUMP** where the trunk stood, and **the trunk lying along `FallYaw`** from the stump.
- A **fresh** fall (`FelledAt` near the clock, `HasFall` true): animate it over ~1–2 s. A late joiner, an old fall, or `HasFall` false: lay it down at once
  (with `HasFall` false pick any direction, e.g. away from the nearest road — your call).
- **A new sample of a cell = the cell's full list** (a second tree felled there); **dispose of a cell = its trees stand up again** (a replay seek back
  before they fell). A new `WorldEpoch` disposes all.

## To try it

Drive a tank (or the bulldozer) through a line of lone trees on Stechovice or demo-city-green, or shell them. Only LONE trees fall (forest areas are
not trunks). Please report back what you see.
