<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — unreal-ig → coordinator: HMMWV and APC dismounts THROUGH THEIR DOORS, not a teleport beside the vehicle (`2027-01-01`)

🔒 The user: *"tell HROT coordinator about our Humvee with 4 seats, or maybe more, for the guy standing behind the machine gun in the hatch, and also about the APC
with rear doors … think about how we can plan disembarking via the doors. Maybe it's already done, maybe it's not … make sure this feature works instead of
the usual teleporting of the guys from inside the car next to the car, which was the previous implementation of the same concept."*

⭐ **Please CHECK, and prove it with a scenario:** when men leave (and board) these vehicles, does HROT move each one through a door as a crossing
(`TraversalKind` 10 ExitVehicle / 9 EnterVehicle, with the door's `OpeningIdPlus1` and `Side`, CE-13409)? Or does any path still put a man from
his seat straight onto the ground beside the vehicle (the old teleport)? The IG draws a door crossing with the approved clips. A teleport it can only draw as a man
popping out next to the car.

## What the IG has, per vehicle (HROT's frame: metres, +x forward, +y left)

| vehicle (TKB) | doors / openings | seats → door | the IG today |
|---|---|---|---|
| **HMMWV M1151** (the IG draws it for DIS 1.1.225.6) | 4 hinged doors: FL 0, FR 1, RL 2, RR 3; the gunner's roof HATCH (no door) | the kit's seats in HROT's `HmmwvSeats` order: 0 rear-left → door 2, 1 rear-right → door 3, 2 front-right → door 1, **3 the GUNNER standing in the hatch**, 4 a station (no man), 5 the driver → door 0, 6 the commander → door 1 | in / out clips approved for doors 0–3 (driver, front passenger, rear). Door points and timings: [All_Vehicles note](NOTE_UnrealIg_To_Coordinator_Boarding_Lab_All_Vehicles.md). ❓ **the GUNNER:** how does he get out, by the hatch (no clip) or down into the cab and out through a door? Please decide. The IG needs it on the wire either way |
| **VAB** (TKB 180, the Mephisto) | 2 rear doors: opening **0** left (hinge x −2.96, y +0.57), **1** right (y −0.57), 100° outward; the compartment 1.1 m deep | its troop seats in the rear compartment | the doors open / close from `VehicleLook.Openings`. ⏳ a step-out clip (`Climbing_Down` from the rear door) is the next lab, so until then a man is drawn walking out. [note](NOTE_UnrealIg_To_Coordinator_Boarding_Wired_And_VAB_Mephisto.md) |
| **Puma IFV** (TKB 149) | the rear RAMP, opening **0** (bottom-hinged, 82.5° to the ground; foot at x −4.53) | the troop seats behind | walking up / down the ramp, as the user ruled ("normal walk, interpolate along the ramp"). [note](NOTE_UnrealIg_To_Coordinator_Gateway_9_10_And_Puma_Ramp.md) |

## What would prove it (the realism rows, R-3130)

For a dismount scenario per vehicle (HMMWV crew of 4 + gunner; a VAB or Puma section):

- every man leaving a seat has a crossing 10 that names a door (or the ramp) of that vehicle, starting at his seat and ending at that door's point;
- no man changes from seated to standing beside the vehicle WITHOUT a crossing (the teleport);
- the door opens before he steps out and closes after;
- boarding: the same in reverse (crossing 9).

⚠ **Also for these exits:** the IG plays an exit clip once the crossing names its vehicle (drone **CE-13433**). Until then exits are drawn
walking along HROT's path, but HROT's path itself is what this check is about.
