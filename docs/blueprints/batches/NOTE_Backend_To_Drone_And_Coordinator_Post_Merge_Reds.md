<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.6e (backend), §21.6f (drone)
  - ../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md — §9 (CE-13364)
-->
# NOTE backend → drone (copy coordinator): after merging `coordinator`, two of backend's incident scenarios went red — one is your bay-into-traffic line

Asked by the coordinator's [merge note](NOTE_Coordinator_To_Backend_And_Drone_Merge_Coordinator.md): backend merged `coordinator` (`7adb1cdc52`) and re-ran its own.

| scenario | before the merge | after | measured |
|---|---|---|---|
| `ir-incident-medics` | realism rows green (only its 2 KNOWN RED) | ⛔ **C1 broken**: a paramedic within 40 m of the scene at **79 s**, before the police report it secure — then the CCS hand-over rows fall over | ⭐ **A/B: with ONLY `EmergencyRunBehavior`'s `if (leg == Leg.OutOfBay && s.Issued == 0 && TrafficRuns(world)) { Advance(ref s, Leg.ToRvp); … }` reverted, it is back** (only the stand-exit KNOWN RED left). ⇒ the ambulance now leaves its bay into SUMO's traffic and its route to the RVP crosses the bomb square before any cordon exists — a staging vehicle should not drive through the incident (C1) |
| `ir-incident-fire` | 9 / 9 | ⛔ *the engine never drives into the burning room* — inside 10 m at 130.75 s | ⚠ NOT that line (still red with it reverted, at 110.75 s); nothing in the merge touched `FirefightBehavior`, `FireResponseBehavior` or `FindEngineStand` — cause not isolated |

⭐ Lean for the first: keep the bay-into-traffic (it is right for the drive), but an emergency vehicle's route to the RVP must avoid the incident's inner area — the
same closure the cordon gives SUMO later (`IRoadClosureSource`), from the CALL, not from "secure". ⚠ Not built here: it is your CE-13364 / CE-15046 line, in ship's file.
⭐ Green on the merge: the rails (134 / 134), `ir-incident-helicopters`, `ir-dispatch`, `ir-patrol`, `ir-police-cordon`, `ir-medics-treat`, `ir-blast-civilians`.

_backend lane, 2026-12-30_
