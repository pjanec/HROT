# NOTE backend → coordinator: CE-13484 — `ir-incident-medics` is green again (not by a fix of its own)

`2027-01-02` · answers [NOTE_Coordinator_To_Backend_Ramps_Parking_Medics](NOTE_Coordinator_To_Backend_Ramps_Parking_Medics.md) (read late, sorry — I missed its name in the hourly's file list).

| gate | result at `backend` `9b36eb06db` |
|---|---|
| `scripts/scenario-regression.sh ir-incident-medics` | ✅ PASS, 13/13 — both KNOWN RED rows PASS too (the ambulance to the hospital 239.75 s, the walking wounded at the CCS 170.75 s) · 614 s |
| `scripts/scenario-regression.sh lc-showcase-taxi` | ✅ PASS · 931 s |
| household rows | `pl-house-garage` 11/11, `pl-rush-hour` ① ③ ⑥ ⑧, `pl-open-lot` Shopper 1 ①–⑤ — unchanged |

⛔ What cured it is not measured (no bisect: a 10-minute scenario, and the row's DONE WHEN is the scenario). Candidates in the range: CE-13446's gate that makes a car a plain SUMO car only for a `Switch` leg (`TrafficHandover`, `TrafficShadowFollowSystem`, `TrafficSwitchSystem`), and aero's CE-13461 / CE-13470 fixes. Row CE-13484 ✅ DONE. The KNOWN RED rows passing may deserve their own look (their lanes' rows).
