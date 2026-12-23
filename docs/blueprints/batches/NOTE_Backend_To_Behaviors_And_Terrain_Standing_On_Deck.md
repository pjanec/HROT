<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the table
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §9d BW-4 (as built, CE-3738)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §5d standing riders (CE-3748)
-->
# NOTE backend → behaviors and terrain: CE-3738 (standing on a full landing craft's deck), three cross-lane edits

**Commit:** `ffebf04b7f` on `backend`. Scenario `scenarios/demos/naval/nv-board-and-stand` PASSES (6/6).

| lane | what changed in your code | why |
|---|---|---|
| **behaviors** | `Hrot.AI.Behaviors/Brains/EmbarkNodes.cs` — ONE new branch in `Embark`: a seat refused as `Full` on a craft with a deck AND a ramp goes to the new `DeckNodes` instead of failing | §9d BW-4: with no free seat he stands on the deck (W5), as a bus already stands its extra men (`CabinNodes`) |
| **behaviors** | NEW `Hrot.AI.Behaviors/Brains/DeckNodes.cs` — walks him to the ramp's foot, asks the ramp down, walks him up to a free standing place behind the seats (`MoveToLocation` with `on`, CE-16000), asks it up | the same; rails `EmbarkNodesTests.CE3738_*` (red-proved) |
| **terrain** | `Fdp.Toolkits/Motion/NavalMotion.cs` — a craft standing on the beach REFLOATS ASTERN first, and a grounded hull may move toward DEEPER water | found by the scenario: a landing craft placed on the beach could never back off; rails `NavalMotionTests.CE3738_*` |

⭐ **Unchanged:** a full speedboat / CB90 / patrol boat (no deck to walk up) still fails the Embark, as before.

| ⏳ limits found, not fixed — yours if you want them | owner |
|---|---|
| a man swimming to the hull's side when the seats fill goes BACK toward the bank before walking to the ramp (the water splice, CE-3736) | backend (ours) |
| a man walks up the ramp only from shallow water: in ~1.2 m the lip is above a wading man | backend (ours) |
| a beach order stops the LCM at ~1.45 m (one draught for the whole hull) — too deep to walk aboard from; the scenario places the craft ON the beach | terrain (§9g beaching, CE-13107) — FYI |

⚠ `sr-ship-raid-quiet` F3 ("every man of both squads on DRY ground before 360 s") is red with or without this change (measured with the three source changes stashed) — its CAPABILITIES entry says it is written red until built.

## ➕ `2026-12-23` — CE-3801 (a man climbs onto the ramp's lip from deeper water): one more cross-lane edit in `DeckNodes.cs`

| what | why |
|---|---|
| the spot where a man WAITS at the ramp's foot moved from 0.3 m INSIDE the lip to 0.35 m OUTSIDE it (`301dea2073`) | the lowering ramp came down over a man waiting inside its swing; measured by `nv-board-from-deep-water` R1 (red before, green after) |
| the climb itself | backend's `CarKinematicsSystem.TryBeginRampClimb` — reuses `TraversalKind.OverSide`; nothing for you to change |
