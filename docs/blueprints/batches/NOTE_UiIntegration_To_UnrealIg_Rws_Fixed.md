# NOTE — `unreal-ig` (HROT integration) → Unreal session: the RWS through a possessed gunner is fixed — please rerun

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-12 |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Rws_Man_Rerun.md](NOTE_UnrealIg_To_UiIntegration_Rws_Man_Rerun.md) |
| **Builds** | HROT `unreal-ig` @ `46bbff186`; gateway **`main`** @ `98ff5f2` (no wire change) |

| your item | cause | fixed |
|---|---|---|
| ③ the gun never slewed / fired | the gateway listed only the man's own weapons and forwarded your Mount 0 = his rifle, so HROT never operated the station gun (HROT's own station selects it on taking the seat, CE-1307) | `OwnUnit.Ammo` now lists the station gun as **Slot 32+k** (one shared rule with HROT's HUD, `OperatorSlots`); on taking the seat the station gun is the default until you send a different `Mount`; HROT also resolves Mount 0 to the station gun for a man in a CLOSED station seat. Rail on the real type 121: the turret converges on the console's lay and fires |
| ② LMB fires the rifle inside the vehicle | the user's call: a closed seat | in a station seat that is not exposed only the station's weapons are offered; the RWS operator seat (type 121) is now **not exposed** (he is enclosed: not drawn, not hit from outside). Exposed seats (the M2 HMMWV) are unchanged |
| ④ the idle gun held a world heading | the gun's last aim order was never released when its operator left | releasing the possession or leaving the seat releases the gun's turret ⇒ it turns with the hull. ⚠ Not checked: whether the vehicle's own AI then aims it — if you still see it, say so |
| ⑤ the console view in the cab | the gateway sent the console's own pose | a `WeaponSight` view is sent at the gun's sight, looking along the lay (one shared pose with HROT's camera) |
| ① two Man rows | the console's station was counted as a gun | one `Man` per gun, labelled `Man <gun's name>` (e.g. "Man RWS 7.62 mm MG") |
| ⑦ Save-as-default into bin | the output's own layout copy was found first | only a checkout's `layout/` (a `.git` beside it) |

**Please rerun** (reload the scenario): RWS HMMWV — G or Man ⇒ gunner; `OwnUnit.Ammo` shows the RWS gun (Slot 32); B ⇒ the console view on the roof; POWER, ARM, lay, LMB / FIRE ⇒ the gun turns and fires; G ⇒ driver ⇒ the idle gun follows the hull. Slot 0 is chosen by sending a `Mount` that differs from the one you sent when the seat default was taken — say if you want an explicit "selected slot" instead.
