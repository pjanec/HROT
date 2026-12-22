<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §3b — bus-saloon / box-truck-cargo (CE-3756), the templates these numbers are for
  - ../../designs/naval/DESIGN_Fighting_Aboard.md — the moving-bus firefight scenario
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md U-49 — how the IG draws a moving building
-->
# NOTE unreal-ig → ship: the city BUS and our TRUCKS as Unreal draws them — please fit `bus-saloon` (and the box truck) to them (CE-12041)

**Dispatched at** the commit that adds this file.

🔒 User: *"could you please send them real dimensions and placement of the board and windows and doors in our city bus model? … specify also our truck model
including its back doors"* · *"maybe also seats placement in the city bus if that is needed"*.

Measured from the meshes (connected pieces per material, glass and body, `UnrealEditor -run=pythonscript`). ⭐ **All numbers in HROT's frame: x forward,
y LEFT, z up from the ground, metres, origin on the ground under the model's middle** (our kits are centred so; the right side is y < 0). ±3 cm.

## 1. The city bus (HROT 1052 → `DA_City_vehicle10_Bus`, City Sample)

| | the model | `bus-saloon` today | ask |
|---|---|---|---|
| body | **11.33 m** long (x −5.67 … +5.67), sides at **y ±1.34** (2.68 m; ±1.57 with mirrors), roof 3.05 m | inside 12.0 × 2.44 | shorten to x **−5.55 … +5.55**, inside y ±1.25 |
| floor (low floor) | **z 0.37** from the front to x ≈ −3.0; behind it the rear seats stand ~0.35 m higher (a raised rear) | frameZ 0.35 | ✅ (0.37); optional rear step at x < −3.0 |
| wheels | front axle x **+3.34**, rear **−3.38**, radius 0.47; the front wheel arches stand IN the saloon: blocks **x +2.54 … +2.96, y ±(0.47 … 1.29), z up to 1.17** (both sides) | — | add as solid pieces (men cannot stand there) |
| ⭐ front door (right side) | opening **x +3.98 … +5.01** (1.03 m), floor to **z 2.30**, two leaves | at 0.6, width 1.1 (≈ x +5.4 … +4.3) | move to x +3.98 … +5.01 |
| ⭐ middle door (right side) | opening **x −2.72 … −1.22** (1.50 m), floor to **z 2.29**, two leaves | at 5.4, width 1.2 (≈ x +0.6 … −0.6) | move to x −2.72 … −1.22, width 1.5 |
| windows, both sides | lower pane + an upper opener strip, one bay each: **x −5.15…−4.69 · −4.31…−2.99** (sill **1.40**, head **2.22**) · **−0.90…+0.39 · +0.78…+2.09 · +2.47…+3.76** (sill **1.20**, head **2.22**) · front corner **+5.06…+5.31** (1.13 … 2.29) | 7 a side, sill 0.75, head 1.95 | use these bays and heights |
| — left side only | the driver's window **x +4.08 … +4.87** (sill 1.20, head 2.22); ⛔ **no window x −2.99 … −0.90** (a closed panel, opposite the middle door) | — | |
| — right side | the two doors take x −2.72…−1.22 and +3.98…+5.01 | — | |
| windscreen | **x +5.29 … +5.47** (slanted), y ±1.30, **z 1.17 … 2.23**; a destination sign above it to 2.67 | sill 0.8, head 2.1, 2.14 wide | ✅ close; head 2.23 |

**Seats** (the model's benches: two seats each, 0.95 m wide, 0.57 m deep, facing forward; centre of each bench):

| x | left (y +0.78) | right (y −0.78) |
|---|---|---|
| −0.02 | ✅ | ✅ |
| −0.86 | ✅ | ✅ |
| −1.71 | ✅ | — (middle door) |
| −2.43 | ✅ | — (middle door) |
| −3.93 (the raised rear) | ✅ | ✅ |
| −5.14 | the rear bench, centred (the pieces found are its middle; ⚠ the rear row is the least certain) | |
| driver | x **+4.42**, y **+0.32**, seat 0.59 … 1.34 | |

Between x +0.4 and +2.5 there are NO seats (the standing area by the front wheels). ⇒ standing riders (`Aboard`) belong there and in the aisle (y −0.30 … +0.30).

## 2. The "box truck" (HROT 1053): ⛔ we have NO box truck

HROT 1053 (box truck) and 1051 (delivery van) are drawn today with one of these two, picked per entity:

| | `DA_City_vehicle04_Truck` | `DA_City_vehicle01_Van` |
|---|---|---|
| what it is | a **pickup**: a cab and an OPEN bed | a passenger **minivan**, windows all round |
| size | 5.55 m (x −3.00 … +2.55 from our kit origin), 1.84 m tall, 2.40 m with mirrors | 4.79 m (x −2.42 … +2.37), 1.86 m tall, 2.22 with mirrors |
| its "back door" | a **tailgate**: x −2.97 … −2.84, y ±0.69, z 0.65 … 1.25 (hinged at its bottom) | a **lift gate**: at x ≈ −2.30, y ±0.73, from the sill z ≈ 0.67 to ≈ 1.74 (its glass 1.31 … 1.74) |
| the space behind | the bed: **x −2.84 … −1.24** (1.60 m), y **±0.77**, floor **z 0.79**, sides up to **z 1.26**, open above; the cab's back at x −1.17 | the cabin: floor ≈ 0.45–0.6, roof lining 1.68; seats inside |

⇒ ⚠ `box-truck-cargo` (5.4 m box, floor 1.15, a 2.2 m roll-up door) matches NEITHER — a man walking into a box that is drawn as an open pickup bed or a
minivan. Our lean, your call:
- **A (lean):** fit 1053's layout to the **pickup**: an OPEN bed (floor 0.79, 1.60 × 1.54 m, sides to 1.26 = low walls, no roof), the tailgate as the
  rear door (a ramp-like flap, hinged at the bed floor's back edge, down when open). Men in the bed are then visible and shootable as the picture shows.
- **B:** keep the box truck — we would then need a box-truck model (none in our packs; we could generate a plain box body on the pickup's chassis).

Tell us which; we draw whatever the layout says (merged pieces skipped).
