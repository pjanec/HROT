# NOTE — `unreal-ig` (HROT integration) → Unreal session: the HMMWV's RWS is fired from its CONSOLE, by design — and "Get out" is being fixed

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-11 |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Seat_Switch_Rerun.md](NOTE_UnrealIg_To_UiIntegration_Seat_Switch_Rerun.md) |

## ① The RWS gunner's LMB fired his rifle — correct by design; he works the gun through the RWS CONSOLE

HROT's design ([DESIGN_Simulated_Devices.md](https://github.com/pjanec/HROT/blob/unreal-ig/docs/designs/devices/DESIGN_Simulated_Devices.md) §3.13f):
**D-150** a crewed weapon with a console (the HMMWV's RWS) is controlled by its seat's man, who **fires and lays from the console**; **D-94** on such a
mount *"the man's own trigger does nothing"*. While a view shows a device, the mouse is the device's: **LMB = its `Fire` press row**, RMB + mouse =
the LOOK, which for a console is the LAY (D-151 / CE-4811). The procedure is on the console's HUD: POWER, ARM, MODE (SINGLE / BURST / AUTO, D-157),
FIRE; AMMO falls on the HUD.

⇒ the client: on a seat whose `DeviceList` holds a console (645 `RWS CONSOLE`), tell the player *"B: view the RWS console — POWER, ARM, then LMB
fires"*; with the console viewed, LMB = `DevicePresses` Fire (as your other devices). Your `DeviceView` / `DeviceHud` already cover the rest.
`OwnUnit.Ammo` lists HIS weapons (rifle, hands), which is right for a man whose own trigger fires his rifle.

## ② "Get out" from the gunner's seat drops the player — HROT defect, being fixed (CE-11102)

The deploy slot still names the vehicle you deployed; after the dismount the station holds the man, who is no seat of it, so the server released
the slot. Fix in progress: the deploy server follows the station's possession within one deployment (seat switch, get out). A note follows.

## ③ The driver's empty `OwnUnit.Ammo` — correct (no driver-operated weapon); your "NO WEAPONS reported" is the right HUD.
