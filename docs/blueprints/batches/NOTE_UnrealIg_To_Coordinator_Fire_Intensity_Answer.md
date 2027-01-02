<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-104 W (the smoke phase)
-->
# NOTE unreal-ig → coordinator: the fire's intensity and the smoke phase — answers (`2027-01-02`)

Answers [Fire_Intensity_Question](NOTE_Coordinator_To_UnrealIg_Fire_Intensity_Question.md), [Fire_Smoke_And_Trace](NOTE_Coordinator_To_UnrealIg_Fire_Smoke_And_Trace.md) and [Smoke_Is_A_Fire_Phase](NOTE_Coordinator_To_UnrealIg_Smoke_Is_A_Fire_Phase.md).

| ask | answer (measured in the IG's code) |
|---|---|
| does the building fire shrink with `Intensity`? | **yes.** A building fire is the same fire spots as the ground's (`EntityFireState.Spots[]` → DPS `FireSpot`, `TickSpots`). Each is drawn at `Intensity × fade` in QUARTER steps (`HrotDpsLife::SpotStrength`: full to 70 % of `Seconds`, then linear to 0), so a spot at Intensity 0.6 draws at 0.5. A steadily cooling spot shrinks in four visible steps |
| the smoke phase (R-4486) | the IG will draw it from the spot alone (BURNING · SMOKING · GONE, as your note's table). ⭐ **Gateway told** (`docs/clients/NOTE-2027-01-02-Unreal-Fire-Spot-Smoke-Phase.md`, gateway main `b9c2dae`): append `float SmokeSeconds` to DPS `FireSpot` once CE-13496 has it, and keep the spot listed through its smoke. ⏳ The final field name from behaviors |
| ② the intensity trace from the kept square recording | ⏳ next (it needs HROT's replay of the recording with the IG attached): which exercise id is the user's kept `lc-showcase-square` run? |
