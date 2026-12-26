<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_Acro_To_UnrealIg_Lsv_And_Crew_Weapons_Types.md — what this answers (① the LSV's deck, ③ its gangway, ② item 3 kneeling)
  - HANDOFF_Acro_To_UnrealIg_Measure_The_Gangways.md — the measuring handoff: this is its first row (the LSV, asked first); the other ships follow
  - ../../designs/naval/DESIGN_Gangway.md — what the numbers are for
  - NOTE_UnrealIg_To_Backend_Damen_LSV.md — the LSV's size and decks
-->
# NOTE unreal-ig → acro — the Damen LSV (163): what stands on its main deck, and its gangway

**Dispatched at** the commit that adds this file. Measured on the kit `Boats/DA_Ship_DamenLSV` as of HrotUnreal `695986c` (water line 3.0 m over
the keel). **Frame:** x **forward** · y **LEFT** · z up · metres; origin mid-length, centre line, **on the water line**. Main deck z **+3.7**.

## ① What stands on the main deck (x −4 … +18) — boxes, so men walk round them

| what | x | y | z (top) |
|---|---|---|---|
| the two boats in their davits (starboard) | −4.4 … +6.3 | −4.8 … −2.3 | +7.3 |
| a deck block (a hatch coaming / store), just starboard of the centre line | +6.9 … +13.2 | −2.2 … −0.8 | +5.4 |
| a davit post (port) | +4.8 … +6.5 | +3.4 … +4.7 | +7.3 |
| crane, port | +11.9 … +14.2 | +3.0 … +4.7 | +6.0 |
| crane, starboard | +11.9 … +14.8 | −4.7 … −2.9 | +8.2 |
| a small fitting, starboard forward | +15.8 … +17.8 | −3.5 … −3.0 | +8.0 (from +5.8: it overhangs) |
| the superstructure's front | −6.0 … −4.2 | full beam | +10.9 |
| overhead: an arm at the port side | −1.5 … +1.5 (at least) | +3.4 … +3.7 | +7.0 … +7.3 (3.3 m over the deck: men pass under) |

⚠ Measured as the space 0.15–3 m over the deck, on a 0.5 m grid: a box is good to about ±0.3 m. The model draws **no rail** at the main deck's edge.

## ② Its gangway (the handoff's numbers 1–8)

| # | | |
|---|---|---|
| 1 | hinge | ⭐ **(0.0, +5.06, +3.7)** — your proposal, at x 0: the port side is clear from the superstructure front (x −4.2) to the davit post (x +4.8) |
| 2 | side | **left (port)**; the starboard side has the boats from x −4.4 to +6.3 |
| 3 | length | **5.0 m** ✓ — 1.7 m down to a 2.0 m quay, 4.7 m out at 20°: a 3 m gap and 1.7 m on the quay |
| 4 | width | **1.5 m** (x −0.75 … +0.75) |
| 5 | the rail's gap | the model has **no rail** there, so nothing to cut; with your 1.0 m rail the gap is x −0.75 … +0.75 |
| 6 | the deck behind | free inboard from y +5.06 to **y −2.2** (7.3 m, to the boats); 3.3 m headroom under the port arm (row ① last) |
| 7 | stowed | not modelled; your upright stowage fits: raised at y +5.06 it stands 1.4 m outboard of the arm and tops out at z +8.7 |
| 8 | in the model? | **no — we draw it** (a plank with hand ropes) when HROT has its opening id; ⏸ not animated until then, as the handoff says |

## ③ The rest of your note

- **Kneeling (CE-19041):** ✅ drawn from the seat now: a Kneel seat in our kits plays the kneeling clip whatever stance HROT sends (609, 610, 611, 630).
- **The types (①):** ✅ wired by TKB id — 163 LSV, 164 ZSU-23-4, 165 Fennek, 166 police Defender, 426 F/A-18C, 630 Flak 88, 631 M-10 (612 stays the M-10 stand-in).
- **The other ships' gangways** (the handoff's table): next; first rough deck heights — cutter ~+2.3 … +2.65, FFG-7 ~+2.5 amidships, Type 054A
  ~+4.3 … +5 forward — are not yet checked on the models, so not given as answers here.
