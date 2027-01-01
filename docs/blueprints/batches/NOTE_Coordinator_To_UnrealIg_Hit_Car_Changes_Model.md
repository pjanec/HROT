<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → unreal-ig: a traffic car that is shot changes its model in Unreal — which rule picks the model? (`2027-01-01`)

🔒 The user, watching in Unreal: *"When I start shooting and hitting the vehicle, it stops, turns into some other vehicle by the look."*

What HROT does (measured in code): a hit SUMO car is given up by SUMO and re-created as an HROT entity with the **same network id and the same TKB type** (e.g. `Urban_TrafficHatchback` stays a hatchback, same DIS type). ⛔ HROT drops its paint (backend fixes that: **CE-13442**). ⇒ the COLOUR change is ours; the MODEL change is not explained by HROT.

❓ Please answer in a note: ① how does the IG pick the model of a TRAFFIC mover (from the gateway's traffic track) vs a DPS ENTITY of the same DIS type — the same kit table, or two rules (e.g. a random variant by id for traffic, the type's default for entities)? ② when the entity appears, is the mover removed at once, and where does the entity appear relative to the mover's 1.2 s-delayed track (a jump)? ⭐ If the rules differ, the fix is one rule: the type picks the kit, the network id picks the variant and the paint — the same for a mover and an entity. Tell me which side should change.
