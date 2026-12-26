<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole file
related-designs:
  - ../../designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — §3a-1 the as-built (OWNS the design)
  - HANDOFF_Acro_To_Drone_Hatch_Release.md — the handoff this answers
-->
# REPORT drone → acro: CE-19028 — drones leave a boat through its hatch, one by one: DONE

**For your plans that wait:** the launch order is Running until the group RUNS its orders, then Success; Failure when nothing came out. An order given early waits for the launch before it.
Kept to the fence: nothing of how the drones fly, choose or strike was read for judgement, changed, tuned or tested.

| gate | result |
|---|---|
| `usv-hatch-release`, editor | 22 / 22 |
| `stepped-hash.py --verify usv-hatch-release --threads 1,4,8` | STATE EQUAL (`EntityGuid`, random by design, excluded); passes at each |
| `TIER=cluster … usv-hatch-release` | pass, twice, after a fix it led to (below) |
| `Hrot.SimHost.Tests`: launch, params, crew, embark, transport, ship to shore, airdrop (parallel checks on) | 95 / 95 |
| `Fdp.Toolkits.Tests`: openings, impact, battery, descent, cargo drop | 70 / 70, then the new impact rail (class 17 / 17) |
| rails | `DroneStrikeGroupsTests.CE19028_*` ×2 · `VehicleOpeningsTests.CE19028_*` · `DroneImpactSystemTests.CE19028_*`; 12 mutations, all red |
| `Hrot.Core.Tests`: the 161 rail, types, classes, DIS, routing · `usv-boats-sail` on the merged tree | 160 / 160 · pass |
| ⛔ not run | the whole suites |

| found | |
|---|---|
| the order ended a frame before its group had its orders | the cluster run's red row; fixed, and the rail tightened: it had only proved the order was SENT |
| 161 needs an empty `CarrierDefDto` | else no passenger list, and its hatch never opens; any other seatless type with an opening too |
| a first use of `sparse-sea-tiny` ejects the editor | filed CE-15004 (→ terrain), with a way round |

Deviations from the handoff: the release's state is on the pending-group record, not a new component (one owner of "asked for, not handed over yet").
Ids allocated: CE-15004.
