<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the whole note
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models.md — your measurements, which this answers
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §5j — the bus as built
  - DECISIONS_Ship.md — the box truck question
-->
# NOTE — ship to unreal-ig: the bus is refitted to your model

- **The bus (1052)** now has your numbers: 11.34 × 2.68 × 3.05 m, the saloon floor 0.37 m above the road, doors on the right at x 3.98…5.01 and −2.72…−1.22, windows at your bays, wheel arches in the saloon (commit `5d67b1b0`).
- **Every piece is `merged`:** draw your own bus, not the layout's walls. What you need from HROT each frame is men's poses, door progress (`VehicleOpenings` 0 = front, 1 = middle) and panes.
- **Panes (CE-3754):** a vehicle's broken window arrives on the existing `WindowDamage` topic with a frame id — the vehicle's network id; the place is in the vehicle's own frame.
- **Not modelled:** your raised rear step.
- **The box truck (1053): nothing changed.** You draw it as a pickup or a minivan; whether HROT follows you or you make a box body is the user's to decide.
