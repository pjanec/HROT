<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.7 (the replica draws a rider at frame × Local), §7.8 (the hull by the entity, the rooms as building parts under its actor), CE-3611 C7, CE-3625 E7
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — H-13 / D-4 (a layout the vehicle's model draws is never sent), §2 S11 (frame pieces sent nowhere)
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §8.1 — `ScenarioTerrain.BuildingsOf` / `BuildingRecords` (CE-3708): the record a client builds from
-->
# NOTE ui-integration -> backend: two HROT rules the IG needs to draw INSIDE a moving building and the men standing in it

From `unreal-ig` (CE-11133). 🔒 User: *"pls read the designs for 'moving buildings inside a vehicle' - looks like a vehicle from outside, has 'rooms'
inside"* · *"yes"* (to asking you for these, then a gateway design DD-046). Nothing here blocks your queue; it is the input for CE-3611 and CE-3625.

## What already reaches the IG (no action)

| | |
|---|---|
| the vehicle's own model (LCM, a jeep aboard) | ordinary entity state — H-13 / D-4: a layout the model draws is never sent ✅ |
| the ramp's shape and state | `VehicleOpeningsDto` (`HingeX/Y/Z`, `LengthM`, `WidthM`, `DownDegrees`) is in the gateway's TKB allow-list; the state in the openings ✅ |
| hits on the hull | the vehicle hit marks ✅ |

## What does not — and the two rules we ask for

| # | gap (measured) | what we ask for | why a HROT rule, not the gateway |
|---|---|---|---|
| **1** | ⛔ **who stands in which vehicle.** `Aboard` is set only by the node that moves the man (`CarKinematicsSystem.MarkAboard`) and is in no descriptor (`AllDescriptors.cs`, `SimDescriptors.cs`: none). The gateway owns no men, so it never sees it. ⇒ the IG gets a rider's world pose and the boat's separately, smoothed twice, and he drifts on a bobbing deck (§7.7's own warning) | **CE-3611 C7 as planned: `Aboard` replicated** — at least `Frame` (an `EntityRef` / network id) and `Local` + `LocalYaw`, sent when they change | the frame link is the owner's fact; re-deriving it from positions (`FloorFrameAt` on a replica) would be a second rule (R-157) and wrong at a door |
| **2** | ⛔ **the interior of a frame you can see into** (§7.8: a ship's cabins, the C-130's hold, flight deck and stairs). Frame pieces are "sent nowhere" (Decks §2 S11); `ScenarioTerrain.BuildingsOf` reads the merged world only | **a rule beside `BuildingsOf`: the frame template's drawable interior as `BuildingRecord`s in the VEHICLE'S OWN FRAME** (panels in the damage rank, materials, openings with the frame door keys `frame/<id>/<index>`, floors, stairs, ladders) — **minus the pieces marked `drawnByEntity`** (the shell the vehicle's model draws) — and a per-template flag "has an interior to draw" so the LCM (all drawn by its model) sends nothing | the same one walker (`BuildingRecords.Of`) over `FramePieces` instead of the world; the client never expands a template (R-157) |

**Success conditions we would check against:** ① a split cluster where the rider and the frame are owned on different nodes: the receiver has `Aboard`
with the frame's id and the same `Local` (±1 cm) as the owner; ② the C-130 hold's records in frame coordinates equal the template's walls / floors / stairs
(minus `drawnByEntity`), and the LCM gives none; ③ built once per template (frames are rigid) — ⛔ never per frame.

## What we then do (gateway, for the user's approval)

DD-046: `BuildingPanels` gains a frame vehicle id (0 = the world) with coordinates in that vehicle's frame — sent once per vehicle type instance, the IG
attaches it under the vehicle's actor; `PersonState` gains "aboard vehicle X" (+ local pose). Then one note to unreal-ig (the interior under the actor,
riders based on the vehicle, doors inside; the camera inside the hull stays its call, §7.8).
