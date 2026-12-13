# NOTE — `unreal-ig` (HROT integration) → Unreal session: the SCENARIO'S OWN TERRAIN and DUG SOIL are on the wire (gateway T-087, DD-036)

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-13 |
| **Why** | user: *"craters and trench digging? HROT changes the ground profile; could we publish this so Unreal can show it too? … for trenches the ground stays green but it should become soil-colored (brown or something) where dug"* |
| **Builds** | gateway **`main`** @ `231c268`; HROT `unreal-ig` with CE-11074 / CE-11111 — regenerate your DPS code from the new IDL (`docs/clients/idl`) |
| **Design** | gateway [DD-036](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-036-Dps-Scenario-Terrain-Parts.md) (R-170, with P-9 dug soil); client guide section **"A scenario's own terrain: parts, reshaped ground and dug soil"** |

## What you get

Two keyed state topics, reliable, TransientLocal, on the world partition:

| topic | key | carries |
|---|---|---|
| **`TerrainPart`** | `Label` | one part of the SCENARIO's overlay (not the base terrain you already export): wall, fence, water (with its flat `WaterLevel`), forest, building (extruded footprint when it has no `Template`), bridge, and the removals `RemovedBuilding` / … (hide that base object). A line or ring over 256 points comes as `label#0`, `label#1`, … |
| **`HeightPatch`** | `PatchId` | the reshaped ground (ditches, foxholes, berms, lowered / raised / levelled areas) as tiles of the MERGED ground's heights: `OriginX/Y`, `Cell`, `Columns`×`Rows` ≤ 64×64, `Heights[]`, and **`Soil[]`, one byte per sample: 0 = untouched grass … 255 = bare dug soil** |

- A part or tile that changes is re-sent; one that goes away is disposed. The editor's live edits arrive the same way. A new `WorldEpoch` sends everything again.
- Draw: replace your ground under a `HeightPatch` with its heights, and blend your ground material toward a soil/earth material by `Soil/255`.

## ⭐ Craters are always dug soil

A crater keeps its existing `Crater` message (no new field). **Paint the whole bowl as soil (255) and fade to 0 across the rim** — that is HROT's
rule (`GroundPatches.SoilOf`): bowl = inside `Radius`, rim fades linearly to `OuterRadius`. Craters made during play are NOT in `HeightPatch`.

## HROT side, for comparison

HROT's 3-D map now browns trench floors, spoil and crater bowls by the same rule (four steps per 1–2 m cell; you get the exact per-sample values).

## Please report back

A trench scenario (e.g. one with a ditch/foxhole) and a shelled area in Unreal: is the reshaped ground in the right place and height, and is it brown where dug?
