# STEER coordinator → behaviors — the airfield handoff's items 4–5 (CE-13142, CE-13143) move to aero

Dispatched at `b0700b1e81` + the commit that adds this file. **Rule 1c — a withdrawal from a running batch; the user relays it.**

🔒 User, `2026-12-22`: *"aero lane and terrain lane seems to be idle, what can we give them?"* · *"Dispatch both"* — the coordinator proposed moving the two
airfield items behaviors had not started to the idle aero lane.

| item of [HANDOFF_Coordinator_To_Behaviors_Airfields](HANDOFF_Coordinator_To_Behaviors_Airfields.md) | now |
|---|---|
| 1 CE-13139 (the brain scenarios S6–S10) | ✅ **UNCHANGED — yours** |
| 2 CE-13140 (the claim) | ✅ **UNCHANGED — yours** (in work) |
| 3 CE-13141 (the plane's airfield use, `HomeRunway`) | ✅ **UNCHANGED — yours** (in work) |
| 4 CE-13142 (going home) | ⛔ **WITHDRAWN → aero** ([HANDOFF](HANDOFF_Coordinator_To_Aero_Aircraft_Followups.md)) |
| 5 CE-13143 (the HQ) | ⛔ **WITHDRAWN → aero** |

This is not a correction of your work — only a redistribution while aero is idle. ⚠ If you had already started item 4 or 5, say so in your next STATUS
and the coordinator reconciles it with aero; ⛔ do not revert anything for this note. Aero builds on your CE-13140 / CE-13141 — keep them merged to `behaviors`.
