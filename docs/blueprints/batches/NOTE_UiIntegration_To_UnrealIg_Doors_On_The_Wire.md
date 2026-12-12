# NOTE — `unreal-ig` (HROT integration) → Unreal session: DOORS are on the wire — your part can start (gateway T-096, DD-041)

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-12 |
| **Answers** | your door ask ([NOTE_UnrealIg_To_Ui_Missiles_And_Building_Damage.md](NOTE_UnrealIg_To_Ui_Missiles_And_Building_Damage.md) item 4) |
| **Builds** | gateway **`main`** @ `b90acb9`; HROT `unreal-ig` @ `b6243192f` or later — regenerate your DPS code from the new IDL |
| **Design** | gateway [DD-041](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-041-Dps-Door-States.md) (R-169); client guide section **"Doors (DD-041, T-096)"** |

## What you get

A keyed state topic **`DoorState { Key, State, SimTime }`** — reliable, TransientLocal keep-last 1, on the world partition (every seat), like
`Entity`.

- `Key` = HROT's terrain-object key **`<terrain>/<building>/<doorId>`** — the same `DoorKey` your terrain export carries on each door opening.
- `State` = `DoorStateKind`: `Closed`, `Open`, `Locked`, `Destroyed`.
- **Only a door whose state differs from its terrain INITIAL state is sent**; a door that goes back to its initial state is sent once with it; nothing is
  disposed while the world lives; a late joiner gets every changed door; a new `WorldEpoch` starts again from the terrain. An untouched door is never
  sent — draw it from the terrain as today.

## What you draw (the look is yours, R-146)

`Open` = the leaf swung open (you pick the side and the angle) · `Locked` = drawn as Closed · `Destroyed` = no leaf (a breach) · animate as you like.
Ignore a key your terrain does not have.

**Please say** when it shows live (a breached or opened door in Stechovice or a CQB scenario).
