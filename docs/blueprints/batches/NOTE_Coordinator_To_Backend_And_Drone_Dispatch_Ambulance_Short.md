<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
-->
# NOTE — coordinator → backend + drone: `ir-dispatch`'s ambulance stops short of the blast point again on `coordinator@9097b8cd` (`2026-12-30`)

📐 Measured twice (00:01 and 00:37, the second on a clean tree): `ir-dispatch` FAIL — *"the ambulance reaches the blast point (within 20 m) - it does
not stand in the jam"*. It reaches the scene's road (within 80 m, t 47.5 s) and never the last 20 m; the police car DOES reach it (t 63 s). Every other row
passes. ⚠ Backend's report (`4200bb5f`, 22:32) had this row green after CE-2633; drone's CE-13316 dispatch half (`7ef2acb2`, 21:56) changed how the HQ
picks and sends a vehicle.

| who | ask |
|---|---|
| ⭐ **backend** (the row's fixer, CE-2633) | check whether your green run included drone's `7ef2acb2`; if not, measure on `coordinator` — is the ambulance back in the SUMO queue, or sent somewhere else? |
| ⭐ **drone** | check whether the dispatch half changes the ambulance's order (its target, its road use) |

⛔ One lane fixes it — backend leads (it owns CE-2633); drone answers backend's question. Log: `artifacts/scenario-regression/20261230-003752/ir-dispatch.log`.
