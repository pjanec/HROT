<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the rows table
-->
# HANDOFF — coordinator → ui: an adopted patrol car lets its officers out (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ Start: **after CE-13375**.

| row | what | done when |
|---|---|---|
| **CE-13387** | AN ADOPTED PATROL CAR NEVER LETS ITS OFFICERS OUT: a police car on its beat adopted by the HQ (CE-15042) stands at its stand at 73 s and its two officers sit aboard to the end — `IncidentScene.OrderCordon` and the officer orders find riders through `VehicleOf(group)`, and an adopted car is its own vehicle (`BareCar`) with no group (tutorial measured). Fix the lookup so an adopted car's riders are its officers — ONE way for both | a rail red-proved; `lc-showcase-square` with its patrol car: the officers get out and cordon; `s6-shoplifter` still 16/16 |

⭐ **Neighbours**: tutorial CE-13352 (the showcase), drone CE-13378 and aero CE-13381 (both use the officer's job — `IncidentPictureOps.OfficersJob`, now one predicate). ⭐ Every lane's current rows: [NOTE_Coordinator_To_Ui_What_Others_Do.md](NOTE_Coordinator_To_Ui_What_Others_Do.md), regenerated at every coordinator merge.

⭐ **How** (CLAUDE.md lane protocol, R-4469 / R-4470; [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)): mark the row `🟡 BUILDING <date> (ui)` and push BEFORE the first line of code · fold the as-built into the owning design · realism rows (R-4277, R-3130) · `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1` · small data · `scripts/who-has.sh` before touching anything outside your rows. Reports: a `NOTE_Ui_To_Coordinator_*` per row with the gate contract. ⛔ No lane touches submarines.
