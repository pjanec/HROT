<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/airborne/DESIGN_Airborne_Insertion.md — ⭐ §11 OWNS this work; §11.8 (the review's corrections and R-1…R-3) OVERRIDES §11.3–§11.7; §11.9 the tasks; §11.6 the scenario's rows
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §8a the bomb release this mirrors; §9c the AirAttack run-in to reuse
-->
# HANDOFF coordinator → aero — the heavy drop: the C-130 flies, carries, plans the run-in and releases

**Dispatched at `149f01f36a` + the commit that adds this file** (coordinator). A NEW batch. Your scope is FROZEN at that sha; later documents are FYI. A later
document that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"a flying C-130 drops not just paratroopers but also a vehicle on its own parachute"* · *"the scenario contain the full cycle"* ·
*"minimize the de-rig time to 30 seconds"* · *"Approve and dispatch"* (R-4433).

⭐ The scenario FIRST (R-4277); DONE = `scripts/scenario-regression.sh ab-c130-heavy-drop-raid` passes; realism rows strict, the house's outcome a band.
Run new behaviour rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`. **Report**: the gate contract (CLAUDE.md rule 8), the ids you allocated; fold the
as-built into Airborne §11.

| # | item |
|---|---|
| 1 | **CE-13160** — FIRST: the scenario `ab-c130-heavy-drop-raid` and its cues |
| 2 | **CE-13159** — the C-130 flies, seats, anchors, a brain |
| 3 | **CE-13161** — the cargo descent and `CargoRig` |
| 4 | **CE-13162** — the HMMWVs in the hold and `ReleaseCargo` |
| 5 | **CE-13163 (the plane and the dispatcher)** — `AirDrop` + the dispatcher over the manifest; absorbs CE-13158 |

⭐ The motion and frame code is backend's; you own it for this work — say the cross-lane edits. Behaviors builds the squad's side (CE-13163's squad half, CE-13164, CE-13165) — [their handoff](HANDOFF_Coordinator_To_Behaviors_Heavy_Drop.md). ⚠ CE-13158 from your canopy batch is ABSORBED into CE-13163 — [STEER](STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md).
