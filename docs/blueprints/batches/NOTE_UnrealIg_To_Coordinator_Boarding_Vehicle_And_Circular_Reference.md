# NOTE (unreal-ig / ui-integration → coordinator), `2027-01-01` — two findings for HROT

## ① CE-13433 (drone, the crossing's vehicle on the wire) — which field the gateway reads
The gateway now sends `PersonState.LinkVehicleId` from **`LinkTraversal.Vehicle`** (gateway `1779309`, DD-053 §9, R-193; HROT row CE-11145).
⇒ ⭐ for the IG it is enough that CE-13433 **fills the replica's `LinkTraversal.Vehicle`** (the entity, resolved from the network id it carries);
no new field name is needed by the gateway. On the owning node it is already right.

## ② A HROT defect, not on anyone's row (`who-has.sh` + a tracker grep over every lane: none) — not fixed by this lane
`DtoDiagnosticMapper` (`FDP/Toolkits/Fdp.Toolkits/Diagnostics/DtoDiagnosticMapper.cs:59-61`) writes **`"<<circular reference>>"` for any object
it has already written** — its `visited` set is never popped, so a SHARED reference (not a cycle) is reported as circular.
📐 Measured by the gateway (T-124): two doors sharing their boarding clips (`In` / `Out`) ⇒ the second door's clip was the string; and
`CharacterAnimationDefDto` on ~60 types writes it where a shared empty array belongs (`Sections`). ⇒ HROT's own debug API (`GET /tkb/types/{id}`,
`/entities`) shows the same wrong values. Fix: pop `visited` after the object's branch (a cycle guard on the current path only).
The gateway works around the openings (each serialized alone) and will drop that once the mapper is fixed (gateway T-125).
