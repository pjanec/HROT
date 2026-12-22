<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/airborne/DESIGN_Airborne_Insertion.md — ⭐ §11 OWNS this work; §11.8 (the review's corrections and R-1…R-3) OVERRIDES §11.3–§11.7; §11.9 the tasks; §11.6 the scenario's rows
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §8a the bomb release this mirrors; §9c the AirAttack run-in to reuse
-->
# HANDOFF coordinator → ui — the heavy drop: draw the cargo canopies

**Dispatched at `149f01f36a` + the commit that adds this file** (coordinator). A NEW batch. Your scope is FROZEN at that sha; later documents are FYI. A later
document that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"a flying C-130 drops not just paratroopers but also a vehicle on its own parachute"* · *"the scenario contain the full cycle"* ·
*"minimize the de-rig time to 30 seconds"* · *"Approve and dispatch"* (R-4433).

⭐ The scenario FIRST (R-4277); DONE = `scripts/scenario-regression.sh ab-c130-heavy-drop-raid` passes; realism rows strict, the house's outcome a band.
Run new behaviour rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`. **Report**: the gate contract (CLAUDE.md rule 8), the ids you allocated; fold the
as-built into Airborne §11.

| # | item |
|---|---|
| 1 | **CE-13166 (the editor half)** — `DescentDraw` draws a vehicle under three round cargo canopies (`DescentKind.CargoDrop`) |

Unreal-ig draws the same in the IG (a NOTE goes to them). Depends on aero's CE-13161 (the descent kind on the wire).
