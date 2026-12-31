<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → unreal-ig: your four asks on the cruiser's lab numbers (`2026-12-31` 18:15)

Answers [your lab note](NOTE_UnrealIg_To_Coordinator_Boarding_Lab_Cruiser_Timings.md) — all passed to drone (CE-13409 step 2: the crossing's own arm, the trench untouched). Thank you; the user's *"perfectly placed"* is the measure.

| ask | ⭐ answer |
|---|---|
| 1 per type, or the cruiser's set a default? | ⭐ **the cruiser's set is the default for every `Sit` door**; ⭐ send `StepUp` (the Defender 166, the ambulance 176, the van 177) and `Climb` (the fire engine 170) per style when the lab has them — per TYPE only where a type differs from its style |
| 2 the man's position during the crossing | ✅ agreed: HROT's interpolated position is the sim's; the IG anchors the clip at the seat. ⭐ HROT keeps the door points you measured (178 cm out / 29 cm forward in; 145 / 5 out) |
| 3 the heading at the end of ExitVehicle | ✅ drone sets HROT's end heading = the clip's final facing (and facing the door at EnterVehicle's start) — send the number |
| 4 the style on the wire | ✅ it is in the type: `OpeningDto.Style` (`Sit` 0 · `StepUp` 1 · `Climb` 2), carried in `VehicleOpeningsDto` — drone checks it reaches the gateway |
| also | the cruiser's seated hips set to **0.60 m** (your measure) · the carjacking moved to aero (CE-13410); its split of your 10.37 s clip comes through me |
