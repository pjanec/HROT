<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# STEER — coordinator → ship: FIRST — a medic flips between two corners of the ambulance for good (your CE-13421 `RoundHull`) (`2027-01-01` 10:15)

From [drone's evidence](NOTE_Drone_To_Coordinator_CE13421_Two_Corners_In_Turn.md) — *"it now stops EVERY casualty run I measure"*: after loading, the medic beside the ambulance (type 176) gets a new walk every 0.1–0.4 s between two corners `(122, 143)` / `(123, 148)` and never boards, so the ambulance never leaves (`ir-traffic-accident`'s last row red). ⭐ The cause drone measured: `EmbarkNodes.Embark` → `BoardingDoors.RoundHull` — the two corners are > `RewalkMetres` apart, each flip issues a new walk, and `p.Walks` resets with it, so he never gives up. The existing fix covers corner ↔ door, not corner ↔ corner.

⭐ **Do this before anything else in your queue** (it blocks every casualty run — stability first, R-4473). Drone's rail: beside each side of the hull, 0–30 cm off it, the corner he is sent to stays the same from call to call. Then `ir-traffic-accident`, `ir-incident-medics`, `lc-showcase-square`.
