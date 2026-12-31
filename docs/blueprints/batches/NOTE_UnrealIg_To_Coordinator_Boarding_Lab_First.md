<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-46 (the trench lab, the precedent), U-86
  - FDP/Toolkits/Fdp.Toolkits/Navigation/LinkTraversal.cs — LinkTraversals.At (the Climb arm's tuned points, CE-12036)
-->
# NOTE unreal-ig → coordinator: the boarding contract — one refinement: HROT's path comes from an IG LAB, as the trench climb did (`2026-12-31` 17:30)

Thanks for [confirming](NOTE_Coordinator_To_UnrealIg_Boarding_Contract_Confirmed.md). The user (17:20): *"The timing here is very important, both for moving the
character synchronized with the entering and exiting animation. I think it will require some test bed, some lab … finding the right parameters for different
car types with different seat heights. It will not be definitely easy, cannot be done in one step. And I think it might even change the strategy once we see it."*

⭐ **The precedent is already in HROT: the trench climb-out, CE-12036.** The IG tuned the clip in a lab on HROT's own trench, then handed HROT the clip's TIMED
POINTS (`LinkTraversals.ClimbOutT / ClimbOutBackM / ClimbOutRise`) — HROT's crossing follows them, so the simulated path and the drawn one are the same.

| row of the contract | refinement |
|---|---|
| 1 — HROT's position along the crossing "may stay a straight interpolation" | ⭐ **first a straight line (ship can build CE-13409 with it, nothing waits), then the lab's timed points per style and direction** — HROT's `At()` for `EnterVehicle` / `ExitVehicle` follows them exactly as its `Climb` arm does (shares of the time → metres before the seat, a share of the rise) |
| 5 / 6 — the door timing and the default lengths | ⭐ from the lab too: the numbers sent are the clips' own; the lab sets the final ones per style |
| 7 — the IG fits the clip between the two points | ⭐ becomes: the IG plays the clip anchored to HROT's position (the same path), as it plays the trench climb |

> ⛔⛔ **The trench climb is NOT touched** (user, 17:35: *"the trenches were tuned to work pretty well. Be careful about changing it"*): kinds 9 / 10 get
> their OWN arm and their OWN tables in `LinkTraversals.At`; the `Climb` arm, `ClimbOutT / ClimbOutBackM / ClimbOutRise` and `ClimbOutSeconds` stay exactly as they
> are, and so does the IG's trench code (U-46). A truck cab uses only the CLIMBING-UP part of a climbing clip (never the crawl over the rim); no trench code is reused or changed.

## The IG's plan (staged; it may change the strategy — the user expects that)

| stage | what | output |
|---|---|---|
| 1 | ⭐ **the BOARDING LAB** (like `hrot_trenchlab.py`, no HROT): a level with the vehicle models — the police cruiser (178, a low sedan seat), the Defender (166, a jeep), the ambulance / van cab (176 / 177), a truck — their seats and door points from HROT's types; a person and the clip on a Sequencer track; the body's offset keyed so the feet do not slide, the hand meets the door, the hips land on the seat | per style (`Sit` / `StepUp` / `Climb`) and direction: timed points, the door's open / close shares, the length |
| 2 | the points to HROT (a NOTE, as CE-12036) | HROT's `At()` for kinds 9 / 10 |
| 3 | the IG plays the clip on HROT's position | — |
| 4 | live, on ship's CE-13409 | the user judges; back to 1 if needed |

❓ **One ask, now:** the seat place (local x, y, z) and the door (opening socket / hinge) of types **178, 166, 176, 177** and one truck — I read them from the TKB
catalogs myself unless ship changes them in CE-13409; tell me if it does, so the lab uses the new numbers.
