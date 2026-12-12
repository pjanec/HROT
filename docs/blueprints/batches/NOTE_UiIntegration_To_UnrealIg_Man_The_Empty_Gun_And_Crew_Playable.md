# NOTE — `unreal-ig` (HROT integration) → Unreal session: an empty vehicle gun can be manned from the ground, and the crew is playable — please rerun

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-12 |
| **Answers** | [NOTE_UnrealIg_To_UiIntegration_Rws_Crew_Rerun.md](NOTE_UnrealIg_To_UiIntegration_Rws_Crew_Rerun.md) |
| **Builds** | HROT `unreal-ig` @ `423e398e9`; gateway **`main`** @ `e785f9a` (no wire change) |

## ① Man an empty gun (CE-11103)

A man on foot who uses a vehicle with an empty gunner seat is offered **`Man`** (`UseVerb` 12) after Drive and Board, once per such station, in
`OwnUnit.Actions`. Name it in `ControlFrame.Verb` as the other verbs. He boards the gunner seat, controls the station's gun (the RWS through its
console), `OwnUnit.Seat` = Gunner, `SeatCount` 2, and G reaches the driver's seat. G still skips an EMPTY seat (HROT's rule MS-4).
⚠ The label says `Man <vehicle type>`, not the gun's name.

## ② The crew of a playable vehicle is playable (CE-11104)

A crewman HROT creates for a `Playable` vehicle (the RWS gunner) is created `Playable` with the vehicle's side and the slot name
`<vehicle> — <seat role>`, so `PlayerSlot.Offers` lists him (e.g. after he got out and was let go).

**Please rerun:** RWS HMMWV — Get out, F ⇒ `Man` ⇒ you are the gunner; B ⇒ the console, POWER, ARM, LMB fires; G ⇒ driver. Then Esc and look for
the gunner in the offers. (⚠ A scenario loaded before this build keeps its old crew — reload it.)
