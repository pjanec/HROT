<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole handoff
stale-below: nothing
related-designs:
  - ../../designs/naval/DESIGN_Gangway.md — what a gangway is in HROT (§1), its numbers on the patrol ship (G-2), who measures (G-9)
  - NOTE_UnrealIg_To_Backend_Ferries_And_Cutter.md — your ferry ramps: the same kind of answer, the same frame
  - NOTE_Backend_To_UnrealIg_Small_Ship_Decks.md — the small ship's decks, which are ours
-->
# HANDOFF acro → unreal-ig: measure where the gangway goes on each ship

**Dispatched at** the commit that adds this file. Scope frozen there; later documents are FYI.

🔒 **User, `2026-12-25`:** *"tell unreal to measure the gangways please and give their parameters that you need - where on the ship, height above water line etc"*.

A gangway in HROT is your ferries' ramp again: ONE opening, turned about a hinge by its progress 0 … 1, but narrow and at the ship's SIDE. Men walk on it, so your picture and our numbers must agree to a few centimetres.

**Frame**, as in your boat notes: x **forward** · y **LEFT** · z up · metres; origin mid-length, on the centre line, **on the water line** at the draught we use.

## The numbers, for each ship

| # | what | how |
|---|---|---|
| 1 | **where it hinges: x, y, z** | the middle of its inner end, at the deck's edge. **z is the deck's height over the water line** at that spot |
| 2 | **which side** | left (port) if the model leaves the choice: HROT opens one gangway a ship. Say so if it can only be on the right |
| 3 | **its length** | hinge to outer end |
| 4 | **its width** | the part a man can walk on; 1.5 m if free to choose |
| 5 | **the gap in the rail** | from x to x, and the rail's height |
| 6 | **the deck behind it** | how far inboard it is free to walk, and what stands there. The deck's outline near it, if easy |
| 7 | **how it is stowed** | raised upright (as HROT holds it) or otherwise, and the angle from there to level |
| 8 | **is it in the model?** | already modelled · to be added by you · no sensible place: then say so and why |

**How far it must reach.** Our quays stand **2.0 m** over the water, and a ship lies with her side 1 to 3 m off the wall. The outer end should come at least 1 m past the wall. Steeper than about 30° is not walkable: ⭐ if the deck is too high for that, tell us its height and look for a lower door in the hull (a side port) instead.

## The ships

| ship | HROT type | your kit | note |
|---|---|---|---|
| LCT car ferry | 158 | `Boats/DA_Ship_FerryLCT` | has its bow ramp; the gangway is for people |
| Cinderella | 159 | `Boats/DA_Ship_FerryCinderella` | has her stern ramp; probably a side port |
| Coast guard cutter | 160 | `Boats/DA_Ship_Cutter` | |
| Frigate FFG-7 | 147 | `Boats/DA_Ship_FFG7` | |
| Frigate Type 054A | 148 | `Boats/DA_Ship_Type054A` | |
| Aircraft carrier CVN-65 | 139 | `Boats/DA_Ship_CVN65` | the flight deck is 19.5 m up: a side port or an aircraft lift's opening |
| **Small ship** (patrol) | **132** | *none found; its model is CE-13119* | ⭐ the other way round: please use OURS, below |

**The small ship, given by HROT** *(proposed; its design is not approved yet)*: hinge **(−10.0, +4.75, +2.70)**, left side, **4.0 m** long, **1.5 m** wide, stowed upright, 100° down to a 2 m quay, 5 s. The gap in her 1.0 m rail: x −10.75 … −9.25. Her decks: [NOTE_Backend_To_UnrealIg_Small_Ship_Decks](NOTE_Backend_To_UnrealIg_Small_Ship_Decks.md).

## Done when
- A note `NOTE_UnrealIg_To_Acro_Gangways.md`: one row a ship with numbers 1 to 8, and which kit version they were measured on.
- ⏸ Do not animate anything yet. HROT has no gangway opening so far; we answer with each opening's id when it has.
