<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
-->
# HANDOFF — coordinator → backend: a hit SUMO car keeps its look when it becomes ours — CE-13442 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **right after CE-3936**. 🔒 User (watching in Unreal): *"When I start shooting and hitting the vehicle, it stops, turns into some other vehicle by the look."*

| row | what |
|---|---|
| **CE-13442** | A HIT SUMO CAR MUST KEEP ITS LOOK WHEN IT BECOMES OURS: 📐 measured in code — a hit car is given up by SUMO (`TrafficSession.ConvertHit`, K7) and RE-CREATED as a new HROT entity (`TrafficPanic.RequestCar`) with the same network id and its TKB type (`ExternalType`, falling back to `Urban_CivilianCar` when 0); ⛔ its PAINT is dropped — while a traffic car its colour is `TrafficPaint.Of(id, type)` (or SUMO's) carried as `EntityAppearance` on the replica (`TrafficMirror.cs:77`, `TrafficReplicas.Create`), but `RequestCar` adds NO `EntityAppearance`, so the new car shows its type's default colour. ⚠ The MODEL change seen in Unreal is not explained by HROT (the TKB type is kept) ⇒ most likely Unreal picks a traffic mover's model and an entity's model by different rules — unreal-ig is asked ([note](batches/NOTE_Coordinator_To_UnrealIg_Hit_Car_Changes_Model.md)). ⇒ ① the converted car carries the SAME `EntityAppearance` it had (the same paint function, so every node agrees), through the creation path that survives forwarding; ② check the `ExternalType == 0` fallback never fires on a TKB-mapped demand (a car that was a hatchback must not come back as `Urban_CivilianCar`); ③ measure the position handover: Unreal shows traffic 1.2 s delayed (the gateway's mover track) — say whether the entity appears where the car was drawn or jumps, and fix it on HROT's side if it is ours; ④ if unreal-ig confirms its model rules differ, agree one rule with it (the TKB type → one model, the network id → one variant) so a car keeps its body. Done: a rail (a hit traffic car's entity has the replica's type and paint); a feature scenario / realism row (a car shot in traffic keeps its type and colour); the smoke. |

⭐ Neighbours: unreal-ig (the model rule), drone CE-13433 (crossing names its vehicle), aero CE-13419 (the driver in his seat at conversion — keep it). ⭐ Debug from the recording first (R-4475). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
