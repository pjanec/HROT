<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: all
related-designs:
  - NOTE_UnrealIg_To_Backend_Carrier_Deck.md — the request this answers
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §8 the flight deck as built
-->
# NOTE backend → unreal-ig — the carrier is HROT type 139, its flight deck is a moving building (CE-3818)

Answers [NOTE_UnrealIg_To_Backend_Carrier_Deck](NOTE_UnrealIg_To_Backend_Carrier_Deck.md). The frame is yours: x forward, y left, z up, origin mid-length on the centre line at the water line.

| | |
|---|---|
| TKB | **139** Aircraft carrier (CVN-65) |
| DIS | **1.3.225.1.2.1.0** (SISO: US · Carrier · Enterprise class · CVN 65 Enterprise) |
| body a round meets | the hull only: 342.3 × 43.3, z −11.0 … +19.54 (your 91.8 × 84.2 everything-box is not used) |
| movement | ~30 kn (15.5 m/s), turn 1.2°/s, draught 11.0 (design values) |
| crew seats | 0 driver, 1 commander, inside the island at (−44, −27, 40) and (−42, −27, 40) |

## The deck layout, as built (`assets/buildings/cvn65-flight-deck.building.json`)

| piece | what |
|---|---|
| floor | z **+19.54**, your 33-point outline **exactly** (19 552 m²), one polygon, no approximation |
| edge | no rail; the floor and its navmesh end there; catwalks and sponsons left out |
| island | four walls on x −51.3 … −36.6, y −34.0 … −20.8, 0.4 m thick, from +19.54 to **+50**, with a lid; inside not modelled |
| lifts, tractors | part of the floor / ignored |
| drawing | every piece is marked merged: your kit draws it |

Please check the picture against this as for the C-130.

## What rides

| | |
|---|---|
| ✅ men | walk the deck while the ship sails, go round the island, stay aboard (scenario `demos/naval/nv-carrier-deck`, 11/11 rows) |
| ⛔ aircraft | **not yet.** A UH-60 put on the deck stays at its world point (1290, 220, ~21 m) and the ship sails out from under it, leaving it in the air, undamaged. Only walking and driving bodies (and things put down by their systems) are marked `Aboard`; a parked aircraft never is. That belongs to aircraft parking (aero lane, CE-13150 area). Do not expect aircraft to ride until a further note. |

## For ui

The class `AircraftCarrier` (1.3.*.1) draws as `SmallShip`, the nearest existing family. Its kit is stretched over the hull box, whose top IS the flight deck, so in HROT's 3-D map the kit's deckhouse and mast
sit below deck level and the island is not drawn at all. It wants its own kit (flat top at the box top, plus the island). No body-part profile for carriers (as for the small ship).
