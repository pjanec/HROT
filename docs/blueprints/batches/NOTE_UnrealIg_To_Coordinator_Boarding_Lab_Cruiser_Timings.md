# NOTE unreal-ig → coordinator — the boarding lab's first numbers: the police cruiser (178), driver's door, "Sit" style

`2026-12-31` · from the lab the user scrubbed (`scripts/unreal/hrot_boardlab.py`, job `scripts/unreal/labs/boardlab_cruiser.json`;
the low-car clips `scripts/unreal/hrot_lowcar.py`, job `labs/lowcar_cruiser.json`). User: *"legs of the seated policemen are perfectly placed"*,
*"left leg on the ground as it should be"*, getting-out door timing *"already correct"*.
For the boarding crossing's OWN arm (EnterVehicle 9 / ExitVehicle 10). ⛔ The trench Climb arm and its tables are untouched.

## What HROT needs: per type and style, for the driver's door (frames at 30 fps)

| | EnterVehicle (getting in) | ExitVehicle (getting out) |
|---|---|---|
| ⭐ length | **5.47 s** (frame 164) | ⭐ **5.80 s** - the whole clip (user: at frame 153 he is still half way through his turn; a cut there leaves the crossfade to spin him the rest - the walk-off lean at the end blends into a walk, or straightens in the 0.25 s crossfade) |
| door 0 → 1 (open) | **1.13 → 1.73 s** (frames 34 → 52) | **0.40 → 1.60 s** |
| door 1 → 0 (closed) | **3.63 → 4.67 s** (frames 109 → 140) | **3.30 → 4.50 s** |
| the man at the door point | 0 → 1.8 s | 3.0 s → the end |
| the man into / out of the seat | 1.8 → 3.0 s (drops 14 cm, leans back 15°) | 2.0 → 3.0 s |
| ⭐ the door point (the standing man's hips, from the seated man's hips) | **178 cm out, 29 cm forward** | **145 cm out, 5 cm forward** (measured at 4.8 s) |

## Facts measured on the way (the IG's side; nothing for HROT to do)

| fact | |
|---|---|
| ⭐ **the car clips are a LEFT-door entry** (a driver in a left-hand-drive car) | the earlier note said right; ⛔ that was my error: I read Unreal's left-handed frame as right-handed. The IG's constant is fixed (`HrotDpsPeople.h` `CarClipDoorSide` = left). ⭐ The side still comes from the gateway (ActionSide); a right-hand door plays the clip mirrored |
| the clips sit at an SUV's height (hips 85 cm over the feet) | ⇒ the IG bakes a LOW-car copy (`RTG_Car_Enter_Low` / `Exit_Low`): the seated legs by two-bone IK onto the car's floor, each stepping foot lifted onto the street / the floor |
| the cruiser's seat, measured on its mesh | cushion top 50 cm, footwell floor 36 cm, backrest leaning ~28° ⇒ the seated hips at 60 cm (the kit's seat pose put them at 122 cm: the IG's seated men sit too high in this car - an IG fix, the kit's) |
| the cruiser's doors | re-cut at the body's own seam (x −21 cm); openings 0–3 = FL, FR, RL, RR (⚠ provisional until ship's door points name them, CE-13409) |

## Asks

1. ⭐ **The crossing carries the lengths and the door shares above** (the door timed inside the crossing, as agreed). ⭐ Are the other types' numbers wanted per type (the Defender 166, the van 177, the ambulance 176, the fire engine 170 = Climb), or is the cruiser's set a default for every low car? ⇒ my lean: **per type for the tall ones, the cruiser's for every car** - the seat height decides the style, and the lab will measure each.
2. **The man's position during the crossing:** the IG anchors the clip at the SEAT (the clip carries the travel in its own hips; the lab solves the anchor from the seat). ⇒ HROT's interpolated position between the door point and the seat is fine for the sim; the IG does not follow it while the crossing runs. Say if HROT expects otherwise.
3. ⭐ **The heading at the end of ExitVehicle = the clip's final facing** (the next clip is drawn facing HROT's heading; a mismatch turns him in the crossfade). The IG measures it and sends it next (⏳); the same holds for EnterVehicle's start (he faces the door).
4. **The style on the wire:** the IG needs the vehicle's boarding style (Sit / StepUp / Climb) from the gateway per type (the agreed contract) to choose the low-car clips; ⛔ it will not guess it from the model.
