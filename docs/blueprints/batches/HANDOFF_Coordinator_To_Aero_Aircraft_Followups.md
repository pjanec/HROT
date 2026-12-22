<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/air-attack/DESIGN_Airfields_And_Runways.md — §12a B1 / §12b R-4, R-5 (going home, the HQ, the divert), AF-12 (helicopters, OSM), §15 S8 / S9 the scenarios
  - docs/designs/air-attack/DESIGN_Air_Operations.md — the ejection, the helicopter's landing (§5b)
  - docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md — the drones' return home and endurance you EXTEND to planes (ruling 9: no second copy)
  - STEER_Coordinator_To_Behaviors_Airfields_Items_Moved.md — the note moving items 4–5 out of behaviors' handoff
-->
# HANDOFF coordinator → aero — aircraft follow-ups: going home, the HQ, helicopters at a field, the ejection demo, OSM runways

**Dispatched at `b0700b1e81` + the commit that adds this file** (coordinator). Your scope is FROZEN at that sha; later documents are FYI. A later document
that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"aero lane and terrain lane seems to be idle, what can we give them?"* · *"Dispatch both"*. CE-13142 / CE-13143 move to you from behaviors (not started there; behaviors keeps CE-13140 / CE-13141).

⭐ Scenarios FIRST where an item has one (R-4277): written before the code, red until it lands; DONE = `scripts/scenario-regression.sh <name>` passes;
realism rows strict, outcome rows bands (R-3130). Cross-lane code you change: say it in the commit. **Report**: the gate contract (CLAUDE.md rule 8),
the scenarios' results, the ids you allocated (your own block), the as-built folded into the owning design.

| # | item | done when |
|---|---|---|
| **1** | **CE-13142 — going home**: the drones' return home and endurance EXTENDED to planes; triggers: task done, ordnance spent, endurance; after 5 min held at the gate ⇒ divert to the nearest other runway. ⚠ It reads behaviors' claim and `HomeRunway` (CE-13140 / CE-13141, in work there) — merge `behaviors` first | `af-divert` (S9) passes; the drone return-home rails unchanged |
| **2** | **CE-13143 — the HQ**: the field stages and going home are BUSY; a plane with no ordnance is not free; rearmed after its turnaround parked | `af-hq-sortie` (S8) passes |
| **3** | **CE-13150 — helicopters at a field** (AF-12) | `af-heli-park` passes |
| **4** | **CE-13151 — `ua-shootdown-eject`** (the ejection is built, no scenario shows it) | the scenario passes |
| **5** | **CE-4272 — verify and close**: "an A-10 spawned on the ground crashes" — your on-the-ground model should have fixed it | a rail or a scenario row: a ground-spawned A-10 stays parked, whole, for 30 s |
| **6** | *(optional)* **CE-13152 — runways from OSM** (`aeroway=runway`) | its rail |
