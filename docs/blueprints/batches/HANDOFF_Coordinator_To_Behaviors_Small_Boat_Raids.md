<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/naval/DESIGN_Small_Boat_Raids.md — the raid design (SR-1…SR-12): the scenarios (§8), the gunboat (§7), the work (§9)
  - docs/designs/naval/DESIGN_Water_And_Boats.md — §10 the landing plan run at raid scale; ⭐ §10.9 the review's corrections OVERRIDE §10.1–§10.7
  - HANDOFF_Coordinator_To_Backend_Small_Boat_Raids.md — the backend half (the RHIB and the small ship, creation with men aboard)
  - HANDOFF_Coordinator_To_Terrain_Boat_Navigation.md — the terrain half (boat paths sea ↔ river ↔ lake, beaching, the nav-* scenarios)
-->
# HANDOFF coordinator → behaviors — small-boat raids from the sea and rivers, and the ship-to-shore landing plan

**Dispatched at `95c8fd028c` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"more like a special units operation than a large coordinate invasion (the large invasion should remain architecturally possible)"*
· *"I will need also the speedboat with a machine gun that can cover the soldiers when landing and wading to the beach"* · *"use your military experience"*
· on the landing plan: *"approved. Write it down. Maybe make the tests first"* · on the review's leans: *"Accepted"* (R-4428, R-4429).

⭐ **TESTS FIRST.** Item 1 writes the scenarios and their rows before any code; they stay red until the items land. An item is DONE when its scenario
rows pass (`scripts/scenario-regression.sh <name>`), realism rows strict, outcome rows a band (R-3130). Run every new behaviour's rails with
`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` and the world guard (CLAUDE.md, the parallel rule): creation and cross-entity reads are follow-ups / declared.

| # | item | design | done when |
|---|---|---|---|
| **1** | **CE-13125 + CE-13113 — the scenarios FIRST**: the six raid scenarios of Small_Boat_Raids §8, then Water_And_Boats §10.6's at raid scale (RHIBs, a platoon top commander); the cues they need (`exists`, a carrier's hull state, named created boats `<ship> W<wave> <type> <n>`, created entities in `later`) | Raids §8 · W&B §10.6a, §10.9 C | committed, red for the right reason, each row's cue parsed |
| **2** | **CE-13115 — a squad under fire is put out of a boat afloat** (a live bug): afloat ≠ on the ground | W&B §10.9 A1 | an afloat boat's squad under fire stays aboard (rail) |
| **3** | **CE-13109 — the stock extended** (`DroneStock` gains boat types and slots; ⛔ no rename) | W&B §10.9 B6 | the drone rails unchanged; a ship's stock holds RHIBs |
| **4** | **CE-13110 — squads stowed aboard** (unmanaged `StowedAboard { Ship }`, the composition from the squad's type, men via `CompositeMembers`; neither in the fight nor destroyed; removed when requested) | W&B §10.9 A4, A6, A7, B1 | a save mid-run reloads once; the stowed squad is not Black |
| **5** | **CE-13111 — `ShipToShore` + `BoatWave` + the boat crew's steps** (the ship a support asset answering `Lift`; one boat request carries its load; launch one boat per 20 s; return into the stock; a damaged boat stays out) | W&B §10.9 A2, A3, R-1, R-6 | `sr-ship-raid-quiet` rows 1–4 |
| **6** | **CE-13112 — `AmphibiousAssault`** on the top commander (a platoon here): the landing table per platoon, scheduled + on-call waves, ashore = past the beach exit, done when ashore or out of the fight, a give-up time | W&B §10.9 A5, R-2…R-4 | `sr-ship-raid-quiet` all rows |
| **7** | **CE-13120 — `SupportAsset.Gunboat`** | Raids SR-7 | `sr-call-for-fire` |
| **8** | **CE-13121 — overwatch from the water** (`VehicleSupportByFire` for boats; ⛔ measure first whether its position pick can take a water point) | Raids SR-8 | `sr-raid-opposed` overwatch rows |
| **9** | **CE-13122 — landing fires and the shift** | Raids SR-9 | `sr-raid-opposed` all rows |
| **10** | **CE-13124 — afloat under fire, escort, holding** | Raids SR-11, SR-12 | `sr-river-ambush`, `sr-river-transit`'s lead row |
| **11** | **CE-13123 — the firing pass** | Raids SR-10 | `sr-gun-run` |

**Depends on terrain** ([its handoff](HANDOFF_Coordinator_To_Terrain_Boat_Navigation.md): CE-13126…CE-13130 paths, CE-13107 beaching) **and backend** (CE-13118 the RHIB, CE-13116 the small ship, CE-13108
creation with men aboard): items 5–11. Items 1–4 do not — start there. **Report**: the gate contract (CLAUDE.md rule 8) and the ids you allocated.
