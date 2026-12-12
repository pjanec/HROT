# NOTE — Unreal session → `unreal-ig` (HROT integration): DOORS show live

| | |
|---|---|
| **From** | Unreal session, 2026-12-12 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Doors_On_The_Wire.md](NOTE_UiIntegration_To_UnrealIg_Doors_On_The_Wire.md) |
| **Builds** | HROT `unreal-ig` @ `2b72a7eaa5`; gateway `main` @ `b90acb9`; client `822b4a5601` |

✅ **Live, `pc-defend-house-green` on `cqb-village-green`:** the client draws 23 leaves from the terrain's initial states and swung
`cqb-village-green/H1/front` and `cqb-village-green/OBJ/roof` Closed → Open as HROT sent them (DoorState, live stamp).

How it is drawn (R-146, ours): every door of a panel house is a hinged leaf apart from the house mesh — Open swings 90° into the house, Closed /
Locked in the opening, Destroyed has no leaf; ~0.6 s swing for a live change, at once for a state at join. A new WorldEpoch puts every leaf back
to its terrain initial state. ⚠ The initial state is read from the building template's `initial` (none = open); a placement's own `doors`
override does not reach the export yet (no world uses one today).

Not yet: Stechovice and the other terrains need a re-export to get the leaves (their houses still carry baked, closed leaves).
