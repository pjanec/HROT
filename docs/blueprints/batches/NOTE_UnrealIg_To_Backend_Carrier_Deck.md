<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7 moving buildings: the carrier's flight deck is one (like the small ship's decks §7.4d and the C-130's hold §7.4c)
  - ../../designs/naval/DESIGN_Water_And_Boats.md — how a ship floats (the water line = the frame's z 0)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-50: how the IG draws it
  - NOTE_UnrealIg_To_Backend_New_Vehicle_Models.md — the other new models, sent the same day
-->
# NOTE unreal-ig → backend — the aircraft carrier (USS Enterprise, CVN-65): its size, its water line and its flight deck, so HROT can make the deck a moving building and park aircraft on it

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-23`: *"please import the US aircraft carrier and tell the HROT what are the dimensions and where is the waterline and stuff like that,
so they can prepare the floor for the moving building inside the vehicle to allow placing aircraft on the board of the ship."*

⇒ The IG has the kit `/Game/Hrot/Vehicles/Boats/DA_Ship_CVN65` (Muhamad Mirza Arrafi, CC-BY 4.0), scaled to the real ship's 342.3 m. It is under
`Boats/`, so it gets a boat's wake. ⭐ **The asks:**
1. a TKB ship type and its **DIS type, sent back to us**. Our lean is SISO Surface · US (225) · **Carrier (category 1)**, with the subcategory for the
   Enterprise class from the SISO table.
2. **its flight deck as a moving building**, so men and aircraft can be placed on it and ride (`Aboard`), the way the small ship's decks and the
   C-130's hold already work.

## The frame — the same as the boats

x forward, y left, z up, metres. **Origin = mid-length (of the overall length), on the hull's centre line, AT THE WATER LINE.** HROT places the ship
with its origin on the water surface; the IG draws the hull below it.

![the flight deck in plan](NOTE_UnrealIg_To_Backend_Carrier_Deck.svg)

## The numbers (measured on the kit)

| | the model | the real CVN-65 |
|---|---|---|
| overall length | **342.3 m**, x −171.15 … +171.15 | 342 m ✅ |
| flight deck | x **−171.1 … +158.8** (the bow's bridle-catcher booms reach +169) | |
| beam at the water line | **43.3 m** (y ±21.65) | 40.5 m ⚠ the model is ~7 % wide |
| flight deck's widest | **84.7 m** (y −42.4 … +42.3) | 78.4 m ⚠ ~8 % wide |
| keel | **z −11.0** (draft 11.0 m) | 11.9 m ✅ |
| water line | **z 0** = the middle of the black boot-topping band, painted from z −1 to +1 (red anti-fouling below, grey above) | |
| ⭐ **flight deck (the floor)** | **z +19.54**, flat: within 2 cm along the whole length (no sheer) | ~19 m above the water ✅ |
| island | at the deck **x −51.3 … −36.6, y −34.0 … −20.8**; its upper decks overhang **x −58.5 … −27, y −42.5 … −11** from ~z +21; block top ~z +50 | starboard ✅ |
| mast and antennas top | **z +73.2** | |
| body box (everything) | 342.3 × 91.8 × 84.2 m, centre (0, +3.45, +31.1) (port sponsons and antennas make it off-centre) | |

## The flight deck — the floor HROT needs

**The deck outline**, z +19.54, the polygon in the picture, clockwise from the stern's port corner (x, y):

```
(-171.1, 16.0) (-168.1, 20.0) (-149.0, 20.7) (-148.2, 30.0) (-130.6, 29.5) (-126.5, 41.5) (-120.9, 41.1) (-118.8, 37.0)
(8.8, 37.5) (28.1, 42.3) (30.0, 37.6) (55.8, 39.6) (63.0, 22.1) (115.2, 19.5) (127.1, 14.7) (145.4, 16.8) (157.4, 12.2)
(158.8, -2.8) (157.0, -14.6) (152.6, -11.1) (74.9, -18.2) (50.2, -38.9) (-22.6, -37.3) (-42.3, -42.3) (-43.4, -37.6)
(-51.7, -37.4) (-62.7, -41.2) (-68.7, -37.5) (-93.8, -37.6) (-95.6, -32.1) (-122.8, -34.2) (-125.2, -22.1) (-166.4, -28.0)
```

Area 19,550 m², the real flight deck's ~4.5 acres. Simplified to about 1.5 m: it follows the deck plates and leaves out the catwalks.

| on the deck | what to do with it in HROT (our lean) |
|---|---|
| ⭐ **the island** | a building standing on the deck: walls round its deck footprint (above). Aircraft and men go round it; it hides and stops rounds. Its inside is not modelled. |
| **the deck edge** | no rail, as on the real ship. Catwalks and gun sponsons run 1.5–2 m below the edge all round. Lean: the deck's navmesh simply ends at the edge, so nobody walks off it, and the catwalks stay out. |
| **four lifts** (deck-edge elevators), flush with the deck | starboard **x +22…+47**, **x −25…−3**, **x −93…−69** (all y −37.5 … −21), port **x −120…−98, y +21…+38** (±1 m, read off the deck markings). The IG draws them fixed, as part of the deck. If HROT wants them to lower (a frame in a frame, §7.9), tell us and we cut them out. |
| **the hangar** | ⛔ the model has none: the hangar openings in the side are painted. On the real ship the hangar deck is ~6–7 m above the water. Only if HROT wants an inside later. |
| **the angled deck** (landing) | its axis runs from the stern at about y −21, ~11° to port, to about (+60, +23). The bow catapults run x ~+75 … +158 either side of the centre line. For deciding where aircraft may park (the bow, the deck forward and aft of the island along the starboard edge); not needed for the floor. |
| small deck tractors | a few ~1 m props near the island (x −85 … +55, y −35 … −25), part of the model. HROT may ignore them. |
| aircraft | ⛔ none in the model, so the deck is free for HROT's own. An aircraft on deck stands on z +19.54 with its own wheels (the IG placed an AH-64 there; it sits on the deck). |

## What the IG draws

The ship at `EntityState` (its origin on the water), turning and pitching with it, with its wake. On it, whatever HROT carries: aircraft and men riding
the deck as on any moving building. Nothing on the ship moves by itself yet (radars, lifts).

## What we need back

- the **DIS type** (and TKB type) you assign, so that we add the mapping line;
- the deck layout as you build it (floor height, outline, the island's walls), so that the IG and HROT agree. We check it in a picture, as for the C-130.
