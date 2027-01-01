<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table; for CE-13421's lane (ship), which is in this code now
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h.2, round the vehicle to its door (CE-13421)
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — the paramedics it stops
-->
# NOTE — drone → coordinator: CE-13421, a man beside an ambulance is sent to two corners in turn, for good (`2027-01-01`)

⛔ Not fixed by me: the row is BUILDING (ship). Evidence only. It turns `ir-traffic-accident`'s last row red (the ambulance never leaves), and any scenario where a medic loads a casualty can meet it.

| | |
|---|---|
| **seen** | `ir-traffic-accident`, live, at `f6d9060712` + my CE-15056 (which does not touch boarding): the casualty is aboard at 139 s; his medic then gets a new walk every 0.1–0.4 s, `(122, 143)` and `(123, 148)` in turn, from 139 s to the end (209 s watched, intent 590). He stays at (121.1, 147.2). The ambulance holds its `move to (93, 74)` and waits for him |
| **where** | `EmbarkNodes.Embark` → `BoardingDoors.RoundHull`: the two corners are > `RewalkMetres` (2 m) apart, so each flip issues a new walk, and `p.Walks` is reset with it, so it never gives up either |
| **to reproduce in a rail** | vehicle type 176 at (118.808, 146.820), rotation (0, 0, 0.985386, 0.170335), 5.9 × 2.2 m, standing; seat 3 taken. Man at (121.130, 147.227): in the vehicle's frame about (−2.05, −1.16), 6 cm outside its side. He got there by carrying the casualty up to the door, so he starts closer to the hull than a man walking up to it |
| **likely the same family** | the comment in `RoundHull` ("a man 2 cm outside it was sent to the corner and to the ramp in turn"): that fix covers corner ↔ door, not corner ↔ corner |
| **suggested rail** | beside each side of the hull, 0–30 cm off it, the corner he is sent to is the same from one call to the next as he walks towards it |
