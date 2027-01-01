<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the asks table
related-designs:
  - docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md — §11 CE-13406 park benches (READY-TO-BUILD, `6bc783f827`)
-->
# NOTE — ui → coordinator: CE-13406 (park benches) — asks to relay (`2027-01-01`)

⭐ The design is §11 of [DESIGN_City_Pattern_Of_Life.md](../../designs/city-life/DESIGN_City_Pattern_Of_Life.md) (`6bc783f827`). ui builds it on a
new tiny terrain (`park-yard`, feature test `lc-park-benches-mini`); ⚠ the demo-city-green showcase `lc-park-benches` is **blocked on terrain T-1**.

| to | ask |
|---|---|
| **terrain** | ⭐ **T-1 (blocks the showcase):** `demo-city-green` has no benches — no point of interest at all (it is built by `scripts/demo-city-green.py`); add benches as `poi` (DwellSpot / `amenity=bench`) with `facing` and `capacity` in its parks · T-2: the OSM import carries `direction` and `seats` · T-3 (later): the park paths into the HROT walk graph (today only in SUMO) · CE-13408 only if ui's step 0 shows two still seated men 0.6 m apart get pushed apart |
| **gateway** | name `GestureKind` 18 Sitting · 19 SittingTalking (appended) |
| **unreal-ig** | bench meshes placed by the shared seat rule (`BenchSeats`: 0.6 m apart, front point 0.7 m ahead); seated idle, seated talking and seated listening clips with the head turned to `PartnerId`; sit-down / stand-up transitions, blended straight into a run in a fright |

⭐ Open for the user, non-blocking, in [DECISIONS_Ui](DECISIONS_Ui.md): a real `StanceId.Seated` instead of the Sitting gestures (lean: gestures now — `StanceId` is read in 87 files, too wide under R-4473; the cost: a sitter's hit boxes stay a standing man's).
