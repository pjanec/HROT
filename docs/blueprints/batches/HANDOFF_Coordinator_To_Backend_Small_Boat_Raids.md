<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/naval/DESIGN_Small_Boat_Raids.md — SR-2, SR-4, SR-5, SR-6 (types and paths), §10 the claim table
  - docs/designs/naval/DESIGN_Water_And_Boats.md — §9b the as-built motion you extend; §10 + ⭐ §10.9 the landing plan's backend half
  - HANDOFF_Coordinator_To_Behaviors_Small_Boat_Raids.md — the behaviour half (its items 5–11 wait on yours)
-->
# HANDOFF coordinator → backend — small-boat raids: the RHIB and the small ship, boats created with men aboard

**Dispatched at `95c8fd028c` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"i will need the motion navigation for ships if not yet existing (sea, rivers, lakes, all those connectable)"* · *"smaller ship
and up to a few speed boats, one soldier squad each"* · *"the speedboat with a machine gun"* (R-4429).

⭐ The scenarios are written first by behaviors (CE-13125) and terrain (CE-13126).

| # | item | design | done when |
|---|---|---|---|
| ~~1~~ | ⛔ **MOVED to terrain** (CE-13117 → CE-13126…CE-13130) | — | — |
| **2** | **CE-13118 — the Assault RHIB** (bow MG station on the gunner's seat, 9 troop seats) and **CE-13116 — the small ship** (~60 m, draught ~3 m, a stock of RHIBs, the launch point beside the hull) | Raids SR-2, SR-4 | TKB rails as CE-13094's; picker group Boats; tell unreal-ig (CE-13119) the sizes and seats |
| ~~3~~ | ⛔ **MOVED to terrain** (CE-13107 beaching) | — | — |
| **4** | **CE-13108 — ONE boat request carries its men** (spawned in the same request, seated by the boat's pre-allocated id — the seat-preset precedent, `CreateEntityRequestSystem.cs:444-494` — and subordinated to their squad); a boat returned into a stock | W&B §10.9 A3 | a rail: a boat created mid-run with 9 men aboard, on a `--mode all` cluster the SimHost moves it |

**Report**: the gate contract (CLAUDE.md rule 8) and the ids you allocated.
