<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - NOTE_Backend_To_UnrealIg_Frame_Layouts.md — backend's HROT side (FrameLayouts, Aboard on the wire, frame breaches) — this note is how it reaches you through the gateway
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — the vehicle is the one thing; its layout is attached by its TYPE
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.5a / §7.7 / §7.8 / §7.8a — frame doors and breaches, riders, the hull and the layout
-->
# NOTE ui-integration → unreal-ig: render MOVING BUILDINGS — a vehicle's insides, the men standing in it, its breaches (CE-11133)

🔒 User: *"Our vehicles are usually modelled without the interior ... most cases are just that the moving building in a vehicle has no inner walls or
floors/roofs as they are merged with vehicle's hull (bus, smaller ships, truck). so unreal must know what walls/floors/roofs are merged to avoid rendering
them"*. Gateway: DD-046 (R-180), built `4581ab8` on SimNetGateway `main`. The contract and the full table are in
[DPS-Client-Guide.md "Moving buildings"](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/DPS-Client-Guide.md) — this note is the
what-and-why.

## What a moving building is

A vehicle (landing craft, bus, truck, ship, C-130) whose TKB type names a building template: HROT expands it once in the VEHICLE'S OWN FRAME and men
walk in it, stand on its decks, and its walls stop rounds and can be breached. ⭐ **The vehicle stays a vehicle** — your model draws it, its ramp is its
opening as before (`VehicleOpeningsDto` hinge / length / width / down-angle + `VehicleLook` openings, unchanged).

## What you get and what to do

| | DPS | do |
|---|---|---|
| ① the layout | `VehicleLook.Layout` = key of a `BuildingPanels` sample `<terrain>/frame/<template>` (ONE per template, shared by every vehicle carrying it; the usual `#k` chunks) — coordinates in the vehicle's frame (x forward, z up from the vehicle's origin: the C-130's is its centre of gravity, the LCM's its water line) | build it like a scenario building (U-37) but ATTACH it under the vehicle actor (once per template, instanced per vehicle) |
| ② what NOT to draw | `BuildingPanel.Merged`, `BuildingWalkable.Merged` | ⭐ skip every merged wall / floor / roof — it IS the hull your model already draws (use it for collision or cut-outs if you like). `lcm-well`: everything merged ⇒ you draw nothing new. `c130-hold`: hull walls and roof merged; you draw the cargo floor, the stair and the flight deck |
| ③ doors inside | `BuildingOpening.DoorIndex` (−1 none); in a layout `DoorKey` is empty | the live door is the `DoorState` keyed `frame/<vehicle EntityId>/<DoorIndex>` (per vehicle) |
| ④ a man standing in it | `PersonState.AboardVehicleId` (0 = not), `AboardLocal`, `AboardYaw` (rad, CCW from the vehicle's +X) | ⭐ draw him at vehicle pose × `AboardLocal` (base him on the vehicle — Unreal's based movement), heading = vehicle heading + `AboardYaw`. ONE smoothing ⇒ he does not slide on a bobbing deck. Sent only on a 5 cm / 2° move (HROT's own rule); fall back to `EntityState` while the layout has not arrived |
| ⑤ a breach of its wall | `BuildingDamage` keyed `frame/<vehicle EntityId>`, `Panel` = the layout's panel index (with `FirstPanel`) | cut the hole into that panel under the vehicle. `Centre` / `Normal` are in the vehicle's frame, `Blast` stays a world point. No collapse, no windows on a vehicle |

⚠ A seated passenger is still a seat (`SeatVehicleId`) — `Aboard` is only for men STANDING. The camera inside a hull (cut-away, back faces, an interior
level) is your call (HROT §7.8).

## How to see it

The reference C# client keeps it all (`DpsWorld.LayoutOf`, `AboardPositionOf`). HROT scenarios with a landing craft carrying men and a jeep (naval
`lcm-*` / Decks feature scenarios) show ①②④; a C-130 hold shows the drawn interior.
