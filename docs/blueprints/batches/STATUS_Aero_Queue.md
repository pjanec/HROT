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

Self-wake-up: ✅ hourly, `aero self-wake-up` *(user, `2026-12-22`)*. Merged: coordinator, behaviors, ui, terrain *(all current at 23:43)*.

**idle — waiting for a handoff** *(`2026-12-23` 10:05 UTC)*. All rows done. Open and mine to raise: the user's ruling on the parachute stack (AB-5) · CE-14000 an authored landing route never diverts · CE-14001 cluster sampling · CE-14002 air defence on a cluster · CE-14003 a run that rarely does not repeat.

| # | from | item | state |
|---|---|---|---|
| 1 | [Aircraft follow-ups](HANDOFF_Coordinator_To_Aero_Aircraft_Followups.md) | CE-13142 — planes go home, and divert after 5 min | ✅ **DONE** — [as-built §19a](../../designs/air-attack/DESIGN_Airfields_And_Runways.md). S6 `af-sortie` 5/5, S9 `af-divert` 3/3, red-proofs 4/4, 12 of 13 plane scenarios pass (`ac-sam-dodge` is CE-3784, red before). ⚠ `ac-winchester` and `ua-air-strike` pass but differ from their goldens; `ac-winchester` differs the same way without this work |
| 2 | same | CE-13143 — the HQ | ✅ **DONE** — S8 `af-hq-sortie` 13/13 |
| 3 | same | CE-13150 — helicopters at a field | ✅ **DONE** — `af-heli-park` 7/7 |
| 4 | same | red-proofs and a cluster run for CE-13151 / CE-13152 / CE-4272 | ✅ red-proofs done (CE-4272, CE-13152; CE-13151's rail not re-proved); cluster run done: the ejection works; the jet is hit in 2 of 4 runs (CE-14002) |
| 5 | [Canopy routes](HANDOFF_Coordinator_To_Aero_Canopy_Routes.md) | CE-13153 — the canopy scenarios S1–S7, FIRST | ✅ **DONE** — S1–S7 pass. ⚠ the stack is 45 m above and 30 m beside, not AB-5's 15 / 30: the user's call |
| 6 | same | CE-13154 the canopy flies a route · CE-13155 the landing pattern · CE-13156 HALO *(⛔ CE-13158 withdrawn into CE-13163, [STEER](STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md))* | ✅ **DONE** |
| 7 | [Heavy drop](HANDOFF_Coordinator_To_Aero_Heavy_Drop.md) (R-4433; scope frozen at `5e5890461b`) | CE-13160 — `ab-c130-heavy-drop-raid`, FIRST | ✅ **DONE** — passes every row, drop to house |
| 8 | same | CE-13159 — the C-130 flies, seats, anchors, a brain | ✅ **DONE** (para doors provisional) |
| 9 | same | CE-13161 — the cargo descent and `CargoRig` (ui's CE-13166 waits for it) | ✅ **DONE** |
| 10 | same | CE-13162 — the HMMWVs in the hold, `ReleaseCargo` | ✅ **DONE** |
| 11 | same | CE-13163, the plane and the dispatcher — `AirDrop` over the manifest | ✅ **DONE** |
