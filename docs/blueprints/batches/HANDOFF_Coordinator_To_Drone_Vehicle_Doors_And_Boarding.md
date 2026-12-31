<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the steps table
related-designs:
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS VehicleOpenings (§6a, built: component 290, on demand, the wire 243) and VehicleLights (244)
  - docs/DESIGN_Entity_Interactions.md — §7.4 embarkation, the seats, the boarding arbiter
-->
# HANDOFF — coordinator → drone: vehicle doors and getting in / out (CE-13409) — moved to you for speed (`2026-12-31`)

Dispatched at `77e3d2cf24`. Your scope is FROZEN at that sha. ⭐ Start: **right after you close CE-13395** (droppable bags and pistols) — BEFORE your showcases (CE-13399 moves after this). Moved from ship (unstarted there; ship is deep in CE-13394) because the user asked for quick delivery: *"Are you sure ship lane is the right one, which is occupied with something else while drone and aero is idle? Is that a good approach to quick delivery?"*

🔒 User, `2026-12-31`: *"Unreal now has animation for entering the car … opening and getting inside to the seat. The same for exiting"* · *"cooperation between the character and the vehicle, so that the vehicle can open the doors"* · *"the ambulance, the rear one … an helicopter, the side ones … front left, front right, rear left, rear right"* · *"a component that will be added to the car whenever we need to control the doors"* · *"The timing here is very important … it will require some test bed, some lab … cannot be done in one step"* · *"the trenches were tuned to work pretty well. Be careful about changing it"*.

📄 Read, in order: the tracker row **CE-13409** (the whole contract) · [the agreed motion contract](NOTE_Coordinator_To_Ship_Car_Doors_Contract_Agreed.md) · [the lab, data first](NOTE_Coordinator_To_Ship_Car_Doors_Lab_Data_First.md) · [the gateway's need](NOTE_Coordinator_To_Ship_Car_Doors_Gateway_Needs.md) (written to ship before the move — they are yours now) · unreal-ig's [contract](NOTE_UnrealIg_To_Coordinator_Getting_In_Contract_Final.md) and [lab](NOTE_UnrealIg_To_Coordinator_Boarding_Lab_First.md) notes · design §6a.

| step | what | done when |
|---|---|---|
| **0 — data, FIRST** | for the IG lab's five types — police cruiser **178** (📐 its driver seat 0 has NO place: `NedTkbCatalog.cs:2624`), Defender **166**, ambulance **176**, news van **177**, fire engine **170**: every seat's place (`SeatDto` X / Y / Z / facing), every DOOR (name FrontLeft · FrontRight · RearLeft · RearRight · Rear · SideLeft · SideRight, its door point outside, hinge / socket, the seats it serves) on the existing `VehicleOpeningsDto` (class templates + the type's override), and the boarding STYLE (Sit / StepUp / Climb) | ⭐ a `NOTE_Drone_To_Coordinator_*` with the numbers AS SOON AS they are set — I pass them to the IG's lab at once |
| **1** | the door opens BEFORE he sits: he walks to his seat's door, asks (`OpeningRequestEvent`, a new verb), the vehicle's owner opens it (`VehicleOpenings` — ⛔ no new component), then a CROSSING door point ↔ seat (`LinkTraversal`, `TraversalKind` **EnterVehicle 9 / ExitVehicle 10**, APPENDED after merging `coordinator`) as a STRAIGHT line, the door leaf timed inside it, in ≈ 5 s / out ≈ 4.5 s; his record names the opening + side (`ActionOpeningId` / `ActionSide`); the other requesters: the stretcher → the ambulance's rear doors, a prisoner → the police car's back door, a helicopter's side doors | rails; `lc-car-doors` on `living-town` (a driver through FrontLeft: open, enter, close; passengers out the far side); the ambulance's rear doors for the stretcher (`ir-incident-medics`); `uc-convoy-hit`, `ir-dispatch`, `s6-shoplifter` still pass; design §6a to the as-built |
| **2 — later** | the lab's timed points per style and direction (from the IG through me) in their OWN arm of `LinkTraversals.At` (the trench climb-out precedent, CE-12036) | ⛔⛔ the trench climb (`Climb` arm, `ClimbOutT / ClimbOutBackM / ClimbOutRise`, `ClimbOutSeconds`) is NOT touched |

⭐ **Neighbours**: backend CE-13410 (pulling the driver out — on your doors and crossings, after you) · aero CE-13411 (the helicopter searchlight, `VehicleLights`) · ship CE-13394 (the engine-wide replan — touches movement; if your crossing meets it, tell me). ⭐ Current rows: [NOTE_Coordinator_To_Drone_What_Others_Do.md](NOTE_Coordinator_To_Drone_What_Others_Do.md).

⭐ **How**: mark the row `🟡 BUILDING` and push before code (R-4470) · the `INVENTORY` (graph + grep: `VehicleOpenings*`, `Embarkation`, `EmbarkExecutor`, `LinkTraversal`) and the UML in design §6a · the parallel checks · report `NOTE_Drone_To_Coordinator_*` with the gate contract. ⛔ No submarines.
