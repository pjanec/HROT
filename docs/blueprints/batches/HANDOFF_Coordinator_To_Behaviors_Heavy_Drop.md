<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order
stale-below: nothing
related-designs:
  - docs/designs/airborne/DESIGN_Airborne_Insertion.md — ⭐ §11 OWNS this work; §11.8 (the review's corrections and R-1…R-3) OVERRIDES §11.3–§11.7; §11.9 the tasks; §11.6 the scenario's rows
  - docs/designs/air-attack/DESIGN_Air_Operations.md — §8a the bomb release this mirrors; §9c the AirAttack run-in to reuse
-->
# HANDOFF coordinator → behaviors — the heavy drop: the squad's side and the ground plan

**Dispatched at `149f01f36a` + the commit that adds this file** (coordinator). A NEW batch. Your scope is FROZEN at that sha; later documents are FYI. A later
document that invalidates an item ⇒ stop that item and report it; never the batch (R-106). **Merge first:** `coordinator`.

🔒 User, `2026-12-22`: *"a flying C-130 drops not just paratroopers but also a vehicle on its own parachute"* · *"the scenario contain the full cycle"* ·
*"minimize the de-rig time to 30 seconds"* · *"Approve and dispatch"* (R-4433).

⭐ The scenario FIRST (R-4277); DONE = `scripts/scenario-regression.sh ab-c130-heavy-drop-raid` passes; realism rows strict, the house's outcome a band.
Run new behaviour rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`. **Report**: the gate contract (CLAUDE.md rule 8), the ids you allocated; fold the
as-built into Airborne §11.

| # | item |
|---|---|
| 1 | **CE-13163 (the squad half)** — `SquadAirborneExit` reduced to the squad's side; men by the para doors ≥ 8 s after the last platform; `ua-airborne-drop` stays green |
| 2 | **CE-13164** — `AirborneJump` (waits until all landed), rally at the named vehicles, de-rig counted on `CargoRig` |
| 3 | **CE-13165** — the plan on a platoon HQ above squad Alpha; boarding by fire team with driver / gunner roles and a give-up; the drive by `PlatoonConvoy` |

⭐ **Depends on aero** ([its handoff](HANDOFF_Coordinator_To_Aero_Heavy_Drop.md)): the C-130 (CE-13159), the cargo descent and rig (CE-13161), the release (CE-13162, CE-13163). Aero writes the scenario. ⚠ The squad's "riding" reaction pauses a squad-level plan while everyone is aboard (`BasicSquadSop.cs`) — that is why the plan sits on the platoon HQ (§11.8 R-1). Queue after your running work. ⚠ CE-13158 is ABSORBED — [STEER](STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md).
