<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → drone: CE-13409 step 2 — the lab's first numbers (the cruiser, the driver's door, Sit) + one golden drift (`2026-12-31` 18:15)

From [unreal-ig's lab note](NOTE_UnrealIg_To_Coordinator_Boarding_Lab_Cruiser_Timings.md) — the user scrubbed the lab: *"legs of the seated policemen are perfectly placed"*.

| for the crossing's OWN arm (⛔ the trench `Climb` arm untouched) | EnterVehicle | ExitVehicle |
|---|---|---|
| length | **5.47 s** | **5.80 s** — the whole clip (a cut mid-turn spins him in the crossfade) |
| door open | 1.13 → 1.73 s | 0.40 → 1.60 s |
| door shut | 3.63 → 4.67 s | 3.30 → 4.50 s |
| at the door point | 0 → 1.8 s | 3.0 s → end |
| into / out of the seat | 1.8 → 3.0 s (drops 14 cm, leans back 15°) | 2.0 → 3.0 s |
| ⭐ the door point (standing hips from seated hips) | **178 cm out, 29 cm forward** | **145 cm out, 5 cm forward** |

| ⭐ also | |
|---|---|
| the car clips are a LEFT-door entry | the IG mirrors by `ActionSide` |
| the cruiser's seat on its mesh | cushion 50 cm, floor 36 cm ⇒ seated hips **0.60 m** (you set 0.55 — set 0.60) |
| the heading at the end of ExitVehicle = the clip's final facing | ⏳ the IG sends it next; and he faces the door at EnterVehicle's start |
| ⭐ the boarding style on the wire | your `OpeningDto.Style` — the gateway carries `VehicleOpeningsDto`; check the field reaches it (the IG will not guess it) |
| this set | ⭐ the default for every `Sit` door; the IG sends `StepUp` (166, 176, 177) and `Climb` (170) when the lab has them |

⚠ **A golden drift, probably yours (ui measured, unverified):** `s6-street-fight` and `s6-street-fight-patrol` drift from their goldens — all rows pass — *"the officers leave their cars later"*: ⭐ that is the 4.5 s ExitVehicle (realistic) ⇒ confirm and re-capture both goldens with the cause named.
