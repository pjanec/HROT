<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — the incident response the showcase shows
-->
# HANDOFF — coordinator → aero: a live finding of `lc-showcase-square` — CE-13434 (`2027-01-01`)

Dispatched at `66dd5be46e`. Your scope is FROZEN at that sha. ⭐ Start: **now (you are idle — thank you for CE-13422)**. From [unreal-ig's live run](NOTE_UnrealIg_To_Coordinator_Lc_Showcase_Square_Live_Findings.md), the user watching; the user's recording is on the NAS, and the IG's log has the stances and beacons as received. ⭐ The showcase passes 25 / 25 by the machine — these are REALISM defects (R-3130): fix the behaviour, ⛔ never bend a row.

| row | what |
|---|---|
| **CE-13434** | THE EMERGENCY VEHICLES PILE UP AT ONE SPOT, CRASH INTO EACH OTHER AND NEVER GET FREE: the user — *"recovery from mutual block mechanism might be missing?"* ⇒ ① find from the recording (R-4475) why they converge on about the same point (the stands? one shared rendezvous?) and why none backs off or takes another way; ② a realistic recovery: stands spread per vehicle, a blocked vehicle yields / reverses / re-routes, nobody drives into another. Done: a realism row in `lc-showcase-square` (no two emergency vehicles in contact; none stuck longer than N s), the incident groups, the parallel checks, smoke. |

⭐ Neighbours: aero CE-13434 (the pile-up) · behaviors CE-13435 (medics) · tutorial CE-13436 (firefighters, ram car, the realism rows) · backend CE-3936 (the beacon / siren flicker) · terrain CE-13432 (several incidents — in the HQ incident code; say before editing it). ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
