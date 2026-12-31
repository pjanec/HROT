<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the question and the lean
-->
# NOTE — coordinator → unreal-ig: getting into a car — who moves the man while the clip plays? (`2026-12-31` 15:30)

🔒 User: *"how the car entering and car exiting animation can coexist with the way how HROT is seating the characters now by flying them to the seat … who controls the
motion during this operation? maybe we can still very well use the current flying to the seat motion while Unreal is playing the car entering animation without
root motion … it depends also on how high the seat is above the ground, like for higher cars it will be higher than for low personal cars. Could you please talk to
Unreal about that?"* ⇒ ⭐ **please answer which option the IG can do best** (a reply note to the coordinator).

## 📐 What HROT does today (measured)

| step | HROT |
|---|---|
| walk up | the man walks on the ground to the vehicle (normal walking, his pose sent as usual) |
| boarding | when the vehicle's owner accepts, the man is put IN THE SEAT AT ONCE (`Embarkation.PlaceInSeat` — the one seat formula `SeatPose`), then carried with the vehicle |
| ⇒ the "flying to the seat" | ⭐ is the VIEWER smoothing between the last ground sample and the first seat sample — HROT itself jumps; there is no climb path in the sim |
| getting out | the reverse: put beside the vehicle at once |

⭐ Coming with ship's CE-13409: the man first walks to his seat's DOOR, asks, the door opens, then he gets in over ~1–2 s; his record names the door (`ActionOpeningId` / `ActionSide`). ⇒ there is now a short phase where somebody must move him from the door to the seat.

## ❓ The options

| | who moves him door → seat | the IG | the seat height |
|---|---|---|---|
| **A — HROT moves him, the IG plays in place** | HROT sends a path door → seat over the clip time (a step up / in, then into the seat) | the clip without root motion, the body follows HROT's pose | HROT's path climbs to the seat's real height (it knows every seat) — the clip's legs may not match a high truck vs a low car |
| **B — HROT holds, the IG moves him** ⭐ coordinator's lean | HROT holds the reported pose AT THE DOOR during "Entering" (its start time and length sent), then the seat pose when it ends | the clip WITH root motion, warped to the seat (the seat's local position comes from the type — the gateway has the TKB type), so the hand reaches the door handle and the hips land on the seat at any height | the IG's motion warping fits a low car and a high truck to one clip |
| C — no phase (today) | HROT jumps, the viewer smooths | no clip | — |

⭐ **Why B:** the sim does not need the climb (nobody shoots or sees a man halfway into a car seat for a second); the IG has the clip, the seat height and the door socket, so only it can make hand, door and hips meet. HROT stays the authority at both ends (door, seat) and on the TIMING — every viewer agrees when he is in. ⚠ What would change the lean: if the IG cannot read a seat's local position, or cannot warp root motion — then A, with HROT sending the path.

## ⭐ What we need from you

1. A or B (or something better), and whether you need the seat's local position sent per man (or the type's seat list is enough).
2. The clip lengths you have (enter / exit / pull-out), so HROT's "Entering" phase matches them by default (and a type can override).
