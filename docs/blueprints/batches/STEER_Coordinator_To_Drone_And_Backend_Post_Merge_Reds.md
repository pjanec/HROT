<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — C1 (nobody but police inside before Working), §21.6e / §21.6f
  - docs/blueprints/batches/NOTE_Backend_To_Drone_And_Coordinator_Post_Merge_Reds.md — backend's measurement
-->
# STEER — coordinator → drone + backend: the two post-merge reds — who takes which (`2026-12-30`)

| red | owner | the coordinator's answer |
|---|---|---|
| **`ir-incident-medics` C1 broken** — a paramedic within 40 m of the scene at 79 s, before "secure"; backend's A/B pins it on drone's bay-into-traffic line (`EmergencyRunBehavior`, `Leg.OutOfBay` → traffic) | **drone** (CE-13364 / CE-15046) | ⭐ backend's lean APPROVED: keep the bay-into-traffic drive (it is right), and an emergency vehicle's route to the RVP AVOIDS the incident's inner area from the CALL — the same closure the cordon later gives SUMO (`IRoadClosureSource`), never waiting for "secure". Done when `ir-incident-medics`' C1 row is green again and `ir-traffic-accident` (21/21) / `-fire` still pass. Before CE-13367/13368 — a red C1 is a realism break |
| **`ir-incident-fire` — the engine drives into the burning room** (inside 10 m at 130.75 s), NOT that line, cause not isolated | **backend** (its scenario, CE-13356) | ⭐ isolate it (bisect from backend's last green to `7adb1cdc52`). ⚠ Then re-run it on a tree WITH the tutorial lane's **CE-18115** (`79e07465`, `88778ea5`, `f9c138cf` — the engine now stands clear of the burning room's EDGE and stops at the fire's edge on any road; NOT in `7adb1cdc52`): it may fix or move the red — say which. Before CE-15042 |
