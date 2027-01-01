<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h the doors and the crossing (CE-13409)
-->
# HANDOFF — coordinator → ship: dismounts through the doors, never a teleport — CE-13447 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-16047**. 🔒 User (through unreal-ig): *"make sure this feature works instead of the usual teleporting of the guys from inside the car next to the car, which was the previous implementation of the same concept."*

| row | what |
|---|---|
| **CE-13447** | MEN LEAVE AND BOARD THE HMMWV, THE VAB AND THE PUMA THROUGH THEIR DOORS, NEVER BY A TELEPORT: 📐 measured — the doors exist (HMMWV: four doors, the gunner by the rear-right door, `NedTkbCatalog.cs:2690-2708`; VAB: two rear leaves + the cab doors, `:4000-4010`; Puma: the rear ramp, `:3965`) and a StepOut exit goes by its seat's door or ramp (`Embarkation.cs:417-430`, `EmbarkedStateSystem.cs:94-100`) — ⛔ BUT when `BoardingDoors.TryExit` refuses, both paths FALL BACK to standing the man beside the hull at once (`EmbarkedStateSystem.cs:102` `StandAt`, `Embarkation.cs` the plain `Leave(at)`) — the teleport the user means; and proof is partial: `lc-army-doors` (HMMWV boarding by its doors, VAB dismount by its leaves), `hv-squad-rear-ramp` (mounting). ⇒ ① find every path by which a man leaves a vehicle that HAS doors without a crossing, and say why each happens (a door blocked? a seat no door serves? a bail-out?); ② a blocked door ⇒ he WAITS for it or takes another door of his role, ⛔ never appears outside; a seat no door serves ⇒ the nearest door of the vehicle; ③ a dismount feature test per vehicle: HMMWV crew of four + the gunner out and back in, a VAB section out by the rear leaves and back, a Puma section down the ramp and back up — rows: every man leaving a seat has a crossing 10 (9 in) naming a door / the ramp of THAT vehicle, from his seat to that door's point; the door opens before he steps out and shuts after; ④ one realism row added to EVERY door scenario (`lc-car-doors`, `lc-army-doors`, `hv-squad-rear-ramp`, the new ones): no man goes from seated to standing beside a vehicle without a crossing. Done: those rows green; rails red-proved; the smoke. |

⭐ The IG draws a crossing with its approved clips and a teleport only as a man popping out ([unreal-ig's note](NOTE_UnrealIg_To_Coordinator_Dismount_Through_Doors.md) has each vehicle's doors and seats). ⭐ Neighbours: drone CE-13433 (the crossing names its vehicle — built), drone CE-13444 (the taxi's person step), aero CE-13419 (crews out by their doors). ⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
