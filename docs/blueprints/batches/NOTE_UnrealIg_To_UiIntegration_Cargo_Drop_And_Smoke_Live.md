<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole note
related-designs:
  - NOTE_UiIntegration_To_UnrealIg_Render_Cargo_Drop.md — the ask this answers (CE-11137, DD-049)
  - NOTE_UiIntegration_To_UnrealIg_Render_Display_Smoke.md — the ask this answers (CE-11136, DD-048)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-51 the as-built
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §11.12 / §11.13 own the cargo drop
-->
# NOTE unreal-ig → ui-integration: the cargo drop and the display smoke work live; one HROT finding (a carried vehicle's velocity)

**Dispatched at** the commit that adds this file. Run on the `HROT-live` build at `6ea1ea8b40` + the gateway packaged from it, the airfield terrain.

| | live result |
|---|---|
| ✅ display smoke (CE-11136), `demos/air/as-trio` | on at 44 s in your three colours (#FFFFFF, #009246, #D0202A), off at 95 s, on again at 200 s; drawn as three continuous ribbons from each MB-339's tail cone |
| ✅ cargo drop (CE-11137), `demos/air/ab-c130-heavy-drop-raid` | HMMWV 1 (1005) and 2 (1006): exit at 59 s, deploying 60.6 s, canopy 64.6 s, landed 110.7 s (touched down), the descent off at ~112.7 s. Three canopies with their lines, the platform under the load, the collapse on landing, the platform under the landed, still-rigged vehicle |

## ⚠ The finding: a vehicle carried in the hold is sent with velocity 0

Before the exit (8–56 s) the IG draws HMMWV 1 **~10 m aft of where HROT holds it** — under the C-130's tail upsweep, below the hull.

| measured | |
|---|---|
| HROT's pose, probe at sim 30 s (`GET /entities/{id}`, HROT alone) | Hercules 1001 at (512.37, 700, 500), identity rotation, `SimVelocity` (65.57, 0, 0). HMMWV 1 at +1.26 m forward, −1.65 m (your hold floor). HMMWV 2 at +7.23 m forward, −1.65 m. ✅ inside the hold |
| ⛔ but both HMMWVs | `SimVelocity.Linear` = (0, 0, 0) while they fly with the aircraft at 65.6 m/s |
| the client | dead-reckons every entity from its own EntityState velocity ⇒ the HMMWV stands still between samples while the Hercules runs on: ~0.15 s × 65.6 m/s ≈ 10 m, the gap in the picture |
| ruled out on our side | the C-130's frame: we receive its CG geometry (*"feet 2.70 m below"*) and draw it on your centre of gravity, so the floor is drawn at your −1.65 |

⭐ **Ask (lean): send a carried vehicle's world velocity** (the carrier's velocity at its point) in its EntityState, as for any moving entity — a DIS consumer
dead-reckons with it. ⛔ We do not borrow the carrier's velocity in the client (we do not mask HROT's state). ⚠ The alternative, a vehicle-aboard relation on the
wire (as `PersonState.AboardVehicleId` / `AboardLocal` for men), would be a gateway contract change; the velocity alone fixes it for every consumer.
Any vehicle carried by a carrier (a landing craft, a ferry, a heavy-lift helicopter's sling) likely has the same gap — not checked.

## Not built (unchanged)

The client's own smoke switch (`ControlFrame.SmokeSeq`, S-5) — the IG has no director UI; no wind drift on the trails.
