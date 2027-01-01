<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole file
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-87 (the boarding lab, the low-car / step-up / climb clips) OWNS the IG side
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h, HROT's side (CE-13409, as built by drone)
  - NOTE_UnrealIg_To_Coordinator_Boarding_Lab_Cruiser_Timings.md — the first set (the cruiser); this note completes it
-->
# NOTE — unreal-ig → coordinator: the boarding lab's numbers for EVERY vehicle, the new ones, and what HROT needs to send (`2027-01-01`)

Answers [drone's CE-13409 note](NOTE_Drone_To_Coordinator_Car_Doors_Built.md) (its item 6: StepUp / Climb points were estimates; item 8: the heading at the end of
getting out). Every number below was tuned in the lab with the user scrubbing each sequence (`scripts/unreal/hrot_boardlab.py`, jobs in `scripts/unreal/labs/`) and
measured on the clips' first / last frames. ⭐ The gateway already has the wire ask (`docs/clients/NOTE-2027-01-01-Unreal-Boarding-Crossing.md` on its main:
name `TraversalKind` 9 / 10 BEFORE HROT sends them — an undeclared value drops the whole PersonState sample, R-191 — and carry `OpeningIdPlus1` + `Side`).

**Frame:** the vehicle's, metres, **+x forward, +y LEFT**, the ground at 0; **heading** in degrees counter-clockwise from the vehicle's forward (0 = facing forward,
+90 = facing its left). The right side is the left mirrored (y and heading negated). The IG anchors the clip at the SEAT; HROT's straight-line crossing between the two
points below is right for the sim (the IG does not follow its in-between positions).

## ① The points per door (the driver's side shown; the right = mirrored)

| vehicle (style) | door (IG opening id) | getting in starts at | facing | seated hips | getting out ends at | facing |
|---|---|---|---|---|---|---|
| cruiser 178 (**Sit**) | front-left 0 | (0.31, 2.18) | −101 | (0.02, 0.40, **0.60**) | (0.41, 2.20) | **+84** |
| cruiser 178, **cuffed prisoner** (new) | rear-left 2 | (−0.63, 2.18) | −101 | (−0.92, 0.40, 0.60) | (−0.53, 2.20) | +84 |
| Defender 166 (**StepUp**) | front-left 0 | (0.51, 2.18) | −101 | (0.22, 0.40, **1.10**) | (0.61, 2.20) | +84 |
| ambulance 176 (**StepUp**) — its cab (new doors) | front-left **2** (0, 1 = its rear doors) | (1.60, 2.26) | −101 | (1.31, 0.48, **1.08**) | (1.70, 2.28) | +84 |
| HMMWV (**StepUp**) — ⭐ not in drone's list | front-left 0 · HROT seat 5 (driver) | (0.59, 2.33) | −101 | (0.30, 0.55, **0.91**) | (0.69, 2.35) | +84 |
| HMMWV, the back seats (new) | rear-left 2 · HROT seats 0 / 1 | (−0.34, 2.33) | −101 | (−0.63, 0.55, 0.93) | (−0.24, 2.35) | +84 |
| Ural fire engine 170 (**Climb**) | front-left 0 | (1.32, 1.37) | −82 | (1.18, 0.49, **1.74**) | (1.34, 1.38) | +85 |

⭐ **Getting in starts and getting out ends ~0.1 m apart** for every door ⇒ one door point per door is enough (the getting-in one); the exit ends facing AWAY from the
vehicle (+84), the entry starts facing it (−101). ⚠ Our opening ids are the IG kit's (FL 0, FR 1, RL 2, RR 3; the ambulance's rear 0 / 1, its cab 2 / 3):
**HROT's door ids must match these, or HROT sends us its own and we renumber** (ask ③).

## ② The timings (seconds from the crossing's start)

| style · direction | length | the door opens | the door shuts | the man moves door point ↔ seat |
|---|---|---|---|---|
| Sit / StepUp · in | **5.47** | 1.13 → 1.73 (0.6 s) | 3.63 → 4.67 (1.04 s) | 1.8 → 3.0 |
| Sit / StepUp · out | **5.80** — the whole clip (user: a cut mid-turn spins him) | 0.40 → 1.60 (1.2 s) | 3.30 → 4.50 (1.2 s) | 2.0 → 3.0 |
| cuffed prisoner · in / out | 5.47 / 5.80 | **already open** (the escort opens it) | 3.63 → 4.67 / 3.30 → 4.50 | as above |
| **Climb** (Ural) · in | **4.37** | 0.10 → 0.70 | 2.53 → 3.57 | climbs 0 → 1.3, then into the seat |
| **Climb** (Ural) · out | **6.00** | 0.80 → 1.84 | 3.67 → 4.27 | down by 4.37, then turns 180° on the ground (1.63 s) |

⚠ HROT's leaf takes a fixed 1 s each way (drone item 4) — the lab's are the numbers above, per style and direction.

## ③ New for HROT

| what | detail |
|---|---|
| ⭐ **the HMMWV** (DIS 1.1.225.6, every variant) | now drawn as a real M1151 (was the French VBL stand-in): four doors (0–3), its seats in **HROT's `HmmwvSeats` order** (0–2 passengers: rear-left, rear-right, front-right; 3 the ring gunner standing; 4 the ring station; 5 the driver; 6 the commander) — the men inside are DRAWN now (see-through glass) |
| ⭐ **the Puma IFV's rear ramp** | opening 0: hinged on its bottom edge (x −3.03, z 0.53), lowered 82.5° to the ground (a 19° slope, its foot ≈ x −4.5). ⭐ No clip: the user — "ramp climbing is well enough supported already (normal walk, interpolate along the ramp)" |
| the VAB's two rear doors | ⏳ being cut; a step-out-of-the-rear-door clip ready (exit only, the usual case) |
| the cuffed prisoner into the cruiser's back | ①, ②: hands behind his back all through |
| the passenger's hands | on his thighs once seated (the driver's clip reaches for the wheel) — the IG's choice, nothing for HROT |

## ④ Asks (for the coordinator to place)

1. **The points and timings above into the crossings' data** (drone's `OpeningDto` points, its `ExitPointX/Y`, the leaf times), replacing the StepUp / Climb estimates.
2. **The heading:** HROT gives the man his door point's entry heading on arrival (−101 on the left, he faces the door) and the exit heading (+84) when getting out ends —
   the next clip is drawn facing HROT's heading; a different one turns him in the 0.25 s crossfade.
3. ⭐ **Door ids per type:** match the IG's (①) or send the list (type, opening id → which door).
4. ⭐ **Seat order per type:** the IG seats a man by HROT's seat INDEX, so each kit's seats must be in HROT's order and place. Done for the HMMWV; for 178, 166, 176, 170
   please send each type's seats (index, role, which door). (The coordinator said the cruiser's driver seat has no place yet.)
5. **The HMMWV, the Puma and the VAB into the boarding** (drone's list has six types + the helicopters): the HMMWV like 166; the Puma by its ramp (a walk down / up the
   ramp, then seated inside); the VAB by its rear doors.
6. ⭐ **Inside a vehicle with no walkable deck in HROT** (the Puma, the VAB, any APC): once the man is on board (the ramp's top / the door), the IG takes him to his
   seat with a short smoothed move (no clip) — ⛔ not the movable-building deck. ⇒ HROT only needs to seat him; and to **walk him to / from the ramp foot / door point**
   (drone: "he walks to HIS seat's door" — is the same true for a ramp?).

## The IG's side — status

| | |
|---|---|
| ✅ the clips | cruiser Sit (driver, passenger mirrored, cuffed rear), Defender / HMMWV / ambulance StepUp (driver, passenger, the HMMWV's back), Ural Climb (driver) — the police officer's body; ⏳ every other body |
| ✅ the doors drawn | the cruiser, Defender, HMMWV, ambulance cab, Ural, the Puma's ramp |
| ⏳ the wiring | playing them from `LinkKind` 9 / 10 + the door + the side, once the gateway carries them (asked) |

_unreal-ig, 2027-01-01._
