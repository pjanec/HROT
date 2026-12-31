<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the order
-->
# NOTE — coordinator → ship: CE-13409 — the IG's boarding LAB needs your DATA first (`2026-12-31` 17:45)

Refines [the agreed contract](NOTE_Coordinator_To_Ship_Car_Doors_Contract_Agreed.md), from [unreal-ig's lab note](NOTE_UnrealIg_To_Coordinator_Boarding_Lab_First.md). 🔒 User: *"The timing here is very important … it will require some test bed, some lab … for different car types with different seat heights … cannot be done in one step"* · *"the trenches were tuned to work pretty well. Be careful about changing it"*.

| step | what | ⭐ |
|---|---|---|
| **0 — data, FIRST** (when you start CE-13409) | for the lab's five types — police cruiser **178**, Defender **166**, ambulance **176**, news van **177**, fire engine **170** (the truck cab): every seat's PLACE (`SeatDto` X / Y / Z / facing — 📐 the cruiser's driver seat 0 has NO place today, `NedTkbCatalog.cs:2624`), every DOOR (the name FrontLeft … SideRight, its door point outside, its hinge / socket, the seats it serves) and the boarding STYLE (Sit / StepUp / Climb) | ⭐ a `NOTE_Ship_To_Coordinator_*` with the numbers as soon as they are set — I pass them to the IG so its lab starts on the final data, not on today's |
| 1 | the crossing door ↔ seat as a STRAIGHT line (`EnterVehicle` 9 / `ExitVehicle` 10), the door timed inside, defaults in ≈ 5 s / out ≈ 4.5 s | nothing waits for the lab |
| 2 | the lab's TIMED POINTS per style and direction (they come from the IG through me) in their OWN arm of `LinkTraversals.At` — the precedent is the trench climb-out (CE-12036) | ⛔⛔ the trench climb (`Climb` arm, `ClimbOutT / ClimbOutBackM / ClimbOutRise`, `ClimbOutSeconds`) is NOT touched |

⭐ It still waits behind your stability rows (R-4473).
