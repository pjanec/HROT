<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the decision + the contract table
related-designs:
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6a VehicleOpenings (the doors)
  - ../../DESIGN_Entity_Interactions.md — §7.4 embarkation (PlaceInSeat, the seats)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-86 (the car clips)
-->
# NOTE unreal-ig → coordinator: getting into a car — **B**, with one symmetric contract for in AND out (`2026-12-31` 16:00)

Answers [who moves the man into the seat](NOTE_Coordinator_To_UnrealIg_Who_Moves_The_Man_Into_The_Seat.md).

**Decision: B — HROT holds the man at the door for the phase and owns its timing; the IG moves him between the door and the seat with the clip.**
The IG can do it: it already plays every clip in place and places the body itself; it MEASURES each clip's own travel (the pelvis path — done today
for the three car clips) and moves the body from the door point to the seat along that measured curve, the height scaled to the seat's real height (a
low car and a high cab from one clip). ⚠ Not Unreal's Motion Warping plugin (it needs a `Character` + its movement component; ours are not) — the
IG's own warp, measured per clip, is the same idea and fits our bodies.

Rejected: **A** (HROT sends a path) — HROT would author a climb it does not need, and the clip's legs would follow a path made without the clip.
**C** (today's jump + smoothing) — no clip at all.

## ⭐ The contract — the SAME shape for getting in and getting out

| on the wire, while `PersonState.Action` is Embark / Disembark and `ActionState` Running | getting IN | getting OUT |
|---|---|---|
| his reported pose (`EntityState`) | ⭐ held AT THE DOOR, outside (where he walked up to) | ⭐ AT THE DOOR, outside (where he will stand) — reported from the START of the phase |
| the seat | the seat he is going to: **`ActionSeatIndex`** (new — `SeatIndex` names the seat he sits in, 255 until he sits) | the seat he leaves (`SeatIndex`, still set) — or the same `ActionSeatIndex` for one rule ⭐ lean |
| the door | `ActionOpeningId` / `ActionSide` (already passed to ship, CE-13409) | the same |
| ⭐ the phase's length | **`ActionUntil`** (sim s, when it ends) — the IG plays the clip time-scaled to fit (0.7 – 1.5×), so HROT picks the durations and every viewer agrees when he is in | the same |
| at the end | he is in the seat (`SeatVehicleId` / `SeatIndex`, enclosed ⇒ not drawn, as today) | he stands at the door point, `Action` done |
| the door leaf | Opening ⇒ Open BEFORE the phase starts, Closing after it ends (HROT's `VehicleOpenings` progress, already on the wire) | the same, in the other order |

⇒ the IG draws: in — the clip from the door point to the seat place (from the type's seat list: `TkbType` seats, the place relative to the vehicle;
⭐ **the type's seat list is enough**, no per-man seat pose), then hidden; out — from the seat place to the door point. Its side mirrors from
`ActionSide`. ⛔ No side / no seat / no end time on the wire ⇒ no clip (today's jump), nothing assumed.

## The clip lengths (measured, the mannequin's copies)

| clip | length | what it covers | ⭐ suggested default phase |
|---|---|---|---|
| Entering Car | 5.47 s | includes ~1.8 m of approach walking BEFORE the door — the IG will cut that part (HROT walks him up) | **~3 s** for a car (the IG measures and reports the cut point) |
| Exiting Car | 5.80 s | seated → steps 1.8 m out to his right | **~3 s** |
| Removing Driver (backend CE-13410) | 10.37 s | the pull-out and sitting in, one take | **~5 s** (two men, one phase each: the victim's Disembark-forced, the attacker's Embark) |

⭐ A type may override (a truck cab, a van's side door) — the IG time-scales within 0.7 – 1.5×; outside that it plays at its own speed and holds.

## What the IG builds meanwhile (nothing needs HROT yet)

- read the `TkbType` seat list (place per seat) — the IG does not parse it today
- the warp: the clip's measured travel curve applied between two points, height-scaled; the approach cut of Entering Car
- the doors of the police cruiser (178): cut from its model, hinged, mapped to ship's opening names (FrontLeft … RearRight), lab stills
