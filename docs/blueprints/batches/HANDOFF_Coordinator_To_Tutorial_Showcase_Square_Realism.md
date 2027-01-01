<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — the incident response the showcase shows
-->
# HANDOFF — coordinator → tutorial: a live finding of `lc-showcase-square` — CE-13436 (`2027-01-01`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-18139 (the showcase is yours, CE-13398)**. From [unreal-ig's live run](NOTE_UnrealIg_To_Coordinator_Lc_Showcase_Square_Live_Findings.md), the user watching; the user's recording is on the NAS, and the IG's log has the stances and beacons as received. ⭐ The showcase passes 25 / 25 by the machine — these are REALISM defects (R-3130): fix the behaviour, ⛔ never bend a row.

| row | what |
|---|---|
| **CE-13436** | THE FIREFIGHTERS NEVER STEP OUT OF THE FIRE ENGINE + THE RAM CAR AFTER ITS BLAST + THE SHOWCASE'S MISSING REALISM ROWS: ① no firefighter `PersonState` came off the engine — check the scenario gives the engine a crew, then why they stay in (the dismount is through the doors now, CE-13419); ② the ram car stays damaged, not destroyed, after it explodes — read its `EntityState.Damage` from a kept recording; ③ add realism rows to YOUR showcase so the machine sees what the user saw: beacons / sirens steady (no on-off cycling), medics not flickering stance, no vehicle pile-up, one medic per casualty — they may be red until CE-3936 / CE-13434 / CE-13435 land (say so). Done: ① ② fixed or reported with the cause; ③ the rows in `checks.json`. |

⭐ Neighbours: aero CE-13434 (the pile-up) · behaviors CE-13435 (medics) · tutorial CE-13436 (firefighters, ram car, the realism rows) · backend CE-3936 (the beacon / siren flicker) · terrain CE-13432 (several incidents — in the HQ incident code; say before editing it). ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Tutorial_What_Others_Do.md](NOTE_Coordinator_To_Tutorial_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
