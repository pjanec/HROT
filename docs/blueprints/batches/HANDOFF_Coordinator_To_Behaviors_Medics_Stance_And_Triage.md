<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — the incident response the showcase shows
-->
# HANDOFF — coordinator → behaviors: a live finding of `lc-showcase-square` — CE-13435 (`2027-01-01`)

Dispatched at `66dd5be46e`. Your scope is FROZEN at that sha. ⭐ Start: **now (thank you for CE-13417 and closing CE-2373)**. From [unreal-ig's live run](NOTE_UnrealIg_To_Coordinator_Lc_Showcase_Square_Live_Findings.md), the user watching; the user's recording is on the NAS, and the IG's log has the stances and beacons as received. ⭐ The showcase passes 25 / 25 by the machine — these are REALISM defects (R-3130): fix the behaviour, ⛔ never bend a row.

| row | what |
|---|---|
| **CE-13435** | THE MEDICS DASH CROUCHED / PRONE / CROUCHED AS IF UNDER FIRE, AND SEVERAL TREAT ONE CASUALTY: ① paramedics 2121 / 2122 / 2092 alternate stance 0 ↔ 1 while walking, 2092 goes 1 → 2 (prone) → 1 → 2 repeatedly — a civilian medic on a secured scene walks upright (the stance-flicker realism rule); find what drives it (threat / fear / cover logic applied to civil medics?) from the recording; ② the `Treating` gesture on several medics at one casualty while others lie untreated — one medic per casualty, the rest to the next (triage order). Done: realism rows (no stance flicker for medics; one medic per casualty while others wait) in `lc-showcase-square` + `ir-incident-medics`, the parallel checks, smoke. |

⭐ Neighbours: aero CE-13434 (the pile-up) · behaviors CE-13435 (medics) · tutorial CE-13436 (firefighters, ram car, the realism rows) · backend CE-3936 (the beacon / siren flicker) · terrain CE-13432 (several incidents — in the HQ incident code; say before editing it). ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Behaviors_What_Others_Do.md](NOTE_Coordinator_To_Behaviors_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.
