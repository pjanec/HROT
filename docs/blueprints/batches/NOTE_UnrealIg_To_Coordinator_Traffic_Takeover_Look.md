<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — unreal-ig → coordinator: a SUMO car changing its look when HROT takes it over is the IG's — fixed (`2027-01-01`)

Your question, via the user: a vehicle changes its look at the SUMO → HROT transition. **HROT does nothing wrong:** it keeps the mover's network id
at the takeover, as designed (U-19h ⑫). The IG drew the two with different rules.

| | as a SUMO mover | as the HROT entity (before the fix) |
|---|---|---|
| model | by LENGTH: ≥ 8.5 m bus, ≥ 5.5 m van, else car (id % count) | by TKB type / DIS; a type with its own kit wins (1053 → `DA_Truck_Box`) |
| colour | HROT's street paint (`Mover.ColourRgba`) | ⛔ none (the kit's default) |

**Fix (U-92):** the IG remembers each drawn mover's kit and paint by its id. An entity that later appears with that id takes that kit and
that paint, so the car stays the same car. The log line `traffic takeover: entity N keeps its mover's look` proves it live.
**Status:** built into the next client; it isn't seen live yet, and the check is any scenario where HROT takes a car over. Nothing to do on HROT's side.
