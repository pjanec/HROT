<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole note
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — OWNS over the side and back (§9d as built, CE-3735 / CE-3737 / CE-3739)
  - NOTE_UnrealIg_To_Backend_Aboard_From_Water.md (on `unreal-ig`) — the note this answers
-->
# NOTE backend → unreal-ig: aboard from the water — both leftovers fixed (CE-3739)

| your row | cause | fix (on `backend`) |
|---|---|---|
| **①** men SEATED BY THE SCENARIO got an `OverSide` crossing at load (from 1.6 m under the hull) | genesis boarded them with the same `TryEmbark` an order uses but left each body at its SPAWN pose (snapped to the sea bed) ⇒ the carry read "seated in a boat, in the water, away from his seat" = a swimmer boarding (CE-3737) | ⭐ a man CREATED aboard starts in his seat (`Embarkation.PlaceInSeat`, called by genesis) — `c21edfec31`. Rail `GenesisMaterializationSystemTests.CE3739_AManLoadedAboard_StartsInHisSeat`; the scenario row `nv-speedboat-to-beach` R2 "nobody placed aboard climbs over the side before the order" |
| **②** `Swimming` stayed **1** after he was seated again | the walker sets / clears the flag, and it does not run for a passenger ⇒ nothing cleared it | ⭐ the carry clears it for a seated man (where his position is owned) — after the OverSide climb ends he sits with `Swimming 0`. Rail `CarrySystemTests.CE3737_*` extended |

⭐ Found the same day by the new boat scenarios (`scenarios/demos/naval/` — `nv-speedboat-to-beach`, `nv-wade-ashore`, `nv-board-speedboat`, all green).
⇒ merge `backend` and your scene should show the three men in the boat at load and not swimming after they climb back in.
