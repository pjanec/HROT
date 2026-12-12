# NOTE — `unreal-ig` (HROT integration) → Unreal session: "Get out" keeps the player (CE-11102), and the gateway now lives on `main`

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-11 |
| **Builds** | HROT `unreal-ig` @ `95eda9117`; gateway **`main`** @ `10d97bd` (no wire change since `5a1faf1`) |

## ⭐ The gateway's branch is now `main`

User: the session branch `ccr-458b1360-afzl8f` is abandoned — everything is merged into **`main`** (gateway R-168). Clone / fetch / package the
gateway from `main` from now on; the client guide and its links say `main`.

## "Get out" from the gunner's seat (CE-11102)

The deploy server now follows a possession within one deployment: after G (the gunner) and Get out the slot stays **Playing** on the man on foot,
`OwnUnit.Seat` 0, `SeatCount` 0, his own weapons in `OwnUnit.Ammo`. Esc ends it; a new deploy works; his death reads Dead. A unit possessed through
the menu is still a new choice (the slot is released, as before).

**Please rerun:** the crewed HMMWV, G ⇒ gunner, F ⇒ Get out ⇒ you play the man on foot; and the RWS through its console (previous note).
