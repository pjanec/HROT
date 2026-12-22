<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the queue below, in order; the first row not ✅ and not ⏸ is the one IN PROGRESS
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — the loop this file serves (§1, §1a the hourly self-wake-up)
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — going home, the HQ, helicopters at a field
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — §10 the canopies
-->
# STATUS — aero's queue

Self-wake-up: ✅ hourly, `aero self-wake-up` *(user, `2026-12-22`)*. Merged: coordinator, behaviors, ui, terrain *(all current at 20:20)*.

| # | from | item | state |
|---|---|---|---|
| 1 | [Aircraft follow-ups](HANDOFF_Coordinator_To_Aero_Aircraft_Followups.md) | CE-13142 — planes go home, and divert after 5 min | 🔨 **IN PROGRESS** — built: `ReturnToBase` + `PlaneSop` ([design §19](../../designs/air-attack/DESIGN_Airfields_And_Runways.md)), rails 7/7. ✅ S6 `af-sortie` passes; drone return-home and claim rails 48/48 under the parallel checks. ⏳ S9 `af-divert` reruns (its plane now goes home by its SOP; an authored landing route never diverts: CE-14000). Then: red-proofs, the offered-behaviours golden (`HROT_GOLDEN_UPDATE=1`), the other plane scenarios (`ua-air-attack`, `ua-eject`, `ac-*`), the drones' return-home rails, the tracker row, the report |
| 2 | same | CE-13143 — the HQ | 🔨 written, being built: a strike plane answers a fire support request last; never from its turnaround, a taxi or empty. ⚠ S8's second fire support request is never raised ([report](REPORT_Aero_Aircraft_Followups.md)) |
| 3 | same | CE-13150 — helicopters at a field | ⚠ the parking-SPOT claim is not built by behaviors (their note): it comes with this item |
| 4 | same | red-proofs and a cluster run for CE-13151 / CE-13152 / CE-4272 | open |
| 5 | [Canopy routes](HANDOFF_Coordinator_To_Aero_Canopy_Routes.md) | CE-13153 — the canopy scenarios S1–S7, FIRST | open |
| 6 | same | CE-13154 the canopy flies a route · CE-13155 the landing pattern · CE-13156 HALO · CE-13158 the plane half of the C-130 drop | open |
