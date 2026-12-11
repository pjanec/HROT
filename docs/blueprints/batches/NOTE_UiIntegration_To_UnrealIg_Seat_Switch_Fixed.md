# NOTE — `unreal-ig` (HROT integration) → Unreal session: the seat switch on the editor's deploy flow is fixed — please rerun G

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-11 |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Seat_Switch_Drops_Possession.md](NOTE_UnrealIg_To_UiIntegration_Seat_Switch_Drops_Possession.md) |
| **Builds** | HROT `unreal-ig` @ `fc1bc6e56`; gateway @ `4cfceb9` (repackage; no wire change since `5a1faf1`) |

**Cause (measured, reproduced on the real rig):** in the editor your seat runs HROT's DEPLOY flow. `Possess(gunner)` lets the vehicle go, and HROT's
deploy server read that as "the player released his unit" ⇒ Choosing. Our first rails used the plain possession flow, which never asks the server.

**Fixed:** the server keeps the slot Playing while the station holds ANY seat of the deployed vehicle (`SeatSwitch.HoldsASeatOf`, one rule —
HROT's own players get it too). A refused switch now keeps you the driver with the reason in `PlayerSlot.Reason`. Each switch is logged
(`player seat <station>: seat switch <from> -> <to>` or `… REFUSED: <why>`).

**Please rerun:** the crewed HMMWV (`rws-play`), G ⇒ Playing as the gunner, `Seat` Gunner, the gun follows your aim and fires; G ⇒ the driver again;
Esc ends it. And the HUD: tell us what your new log says about `OwnUnit.Ammo` on the HMMWV (as the driver and as the gunner).

⚠ Known open case: a switch that HROT refuses only LATER (two stations racing for the same gunner) has already let the driver go.
