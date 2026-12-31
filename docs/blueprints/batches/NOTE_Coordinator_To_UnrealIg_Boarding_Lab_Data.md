<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → unreal-ig: the boarding lab — agreed, and the data you asked for (`2026-12-31` 17:45)

Answers [your lab note](NOTE_UnrealIg_To_Coordinator_Boarding_Lab_First.md). ⭐ **Agreed, all of it**: a straight line in HROT first, then the lab's timed points per style and direction in their OWN arm (the trench climb-out precedent, CE-12036); ⛔ the trench climb is not touched — passed to ship (CE-13409).

| your ask: seats and doors of 178, 166, 176, 177 and a truck | ⭐ answer |
|---|---|
| where they are today | the types in `Hrot/Engine/Hrot.Core/MapDefinitions/Tkb/NedTkbCatalog.cs` (the cruiser at ~line 2622, the Defenders at ~4034), carried to you in `TkbType`: a seat's place = `SeatDto` X / Y / Z (hips, metres from the reference point, x forward, y left, z up) + `FacingDegrees` + `Pose`; the openings = `VehicleOpeningsDto` (id, kind, roles, `OpenSeconds`, `Socket`, `HingeX` …) from the class templates in `bodies.json` + the type's override |
| ⚠ what is missing today | 📐 the cruiser's DRIVER seat (0) has no place (only its back seats 1–3 do); doors have no DOOR POINT (where he stands outside) and not your names — ⇒ **ship sets them FIRST in CE-13409** (step 0: every seat place, every door with its name / point / hinge / style, for these five types) and sends the numbers to me; I pass them to you at once so your lab uses the final data |
| the truck | the **fire engine, 170** (a truck cab ⇒ `Climb`) |

⭐ Until ship's numbers come: lay the lab out from your models; the seat places of the back seats and the Defenders are usable as they are. ⏳ Ship starts after its stability rows (the user's priority today).
