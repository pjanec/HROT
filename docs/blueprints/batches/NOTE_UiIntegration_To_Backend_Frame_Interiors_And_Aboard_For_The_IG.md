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

## ⭐ Addendum `2026-12-22` — rule 2 CHANGED by the user: send EVERY frame, each piece marked "merged with the hull"

🔒 User: *"Our vehicles are usually modelled without the interior so sending the inner walls and floors and openings might make sense for rendering
them. most cases are just that the moving building in a vehicle has no inner walls or floors/roofs as they are merged with vehicle's hull (bus, smaller
ships, truck). so unreal must know what walls/floors/roofs are merged to avoid rendering them"*

| was (above) | ⭐ now |
|---|---|
| send only a template with "an interior to draw"; leave out the `drawnByEntity` pieces; the LCM sends nothing | **send the layout of EVERY framed vehicle** (bus, truck, LCM, ship, C-130) as its `BuildingRecord`s in the vehicle's frame, **every piece included** |
| — | ⭐ **each panel and each walkable (floor, roof, stair, ramp) carries `Merged`** = the template's `drawnByEntity` mark (the piece IS the hull: the vehicle's model draws it — the IG must NOT render it). A bus's layout is then mostly `Merged` (its sides, floor and roof are the body); what is not merged (an inner wall, a deck, a stair) the IG draws |
| — | openings stay on their panels whether merged or not (a merged wall's door is the vehicle's own opening — `VehicleOpenings` — and the IG keeps drawing it from its model) |

⇒ ⚠ **this supersedes the Decks design's H-13** ("the layout is never sent as a building") for the IG's sake — the simulation side of H-13 is unchanged
(the layout still has no health and takes no damage, D-2). Please fold it into `DESIGN_Vehicles_With_Decks.md` H-13 (and §7.8 of the underground design)
when you build rule 2. ⭐ The `Merged` mark must be TRUE for the vehicles the IG already draws whole: the success condition becomes ④ every piece of
the LCM's layout that its model draws is `Merged`, and a bus's sides / floor / roof are `Merged` while its seats' deck is not (if it has one).

## ⭐ Correction `2026-12-22` — rule 2 is a FUNCTION over the TYPE's template; nobody in HROT "sends" anything

🔒 User: *"wait what do you mean the backend has to send? why would it send the layout, to who, isn't the layout based on some template mentioned in TKB?"*
— right: the wording above ("send the layout of every framed vehicle") was wrong. What we ask for is **code, not a transmission**:

| | |
|---|---|
| ⭐ the ask | a pure function **`(template | TKB type) → IReadOnlyList<BuildingRecord>`** in the vehicle's own frame, every piece with `Merged` (= `drawnByEntity`) — the same `BuildingRecords` walker over `FramePieces`. Computed ONCE per template (frames are rigid; H-1: the layout comes from the TYPE, D-4) |
| who calls it | the **gateway** (a HROT node): it publishes the result on DPS **once per vehicle TYPE** (keyed by the TKB type id) — every bus on the map shares it; Unreal attaches it under each vehicle of that type |
| per vehicle | only what differs per entity: its door states (already door entities, `frame/<id>/<index>`) and who stands aboard (rule 1, `Aboard`) |
| why not let the IG expand the template itself | the expansion (wall splits, openings, stairs, the `drawnByEntity` marks) is HROT's rule — a second copy in the IG would drift (gateway R-157) |

The success conditions stand, except ③ becomes: the function's result for a template is the same on every call and every node (no per-entity input).
