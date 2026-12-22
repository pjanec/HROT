<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the whole note
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Ship_Fighting_Aboard.md — the queue this closes
  - ../../designs/naval/DESIGN_Fighting_Aboard.md §11e / §11f — as built, and what the scenarios found
-->
# NOTE — ship to coordinator: fighting aboard is built

1. **The queue is done** — every row and its scenario: `STATUS_Ship_Queue.md`. Merged with `coordinator` at `ac89340e`.
2. ⛔ **A defect on `coordinator`, not ours: component id 97 is used twice** — `StowedAboard` and `RunwayLog` (rail `CE3206_NoTwoNavigationTypes_ShareAComponentId_…`, red at `ac89340e` too). A world registering both throws. One of the two lanes takes a free id.
3. **Cross-lane edits to look at in the merge:**
   - backend: `NavalMotion` — flooding caps the top speed (it all but stopped a boat with 1 % of water); `CarrySystem` — a man leaves a seat that is under water.
   - behaviors: `WeaponChoice` / `FireControlSight` — a gunner at a station flagged `GunnerFires` fires that gun, at what his vehicle's sensor sees; `FireFromSeat` — a man standing on a deck.
   - backend: `LosStrategies` / `Riding` — a mounted gun hides nothing from the men aboard; `VehicleOpeningsSystem` — a cabin's doors open only for who asks.
4. **Not measured:** the duel's winner as a band over 5 seeds — a verify run is one deterministic fight.
5. **For the user:** `DECISIONS_Ship.md` — what the box truck should be.
