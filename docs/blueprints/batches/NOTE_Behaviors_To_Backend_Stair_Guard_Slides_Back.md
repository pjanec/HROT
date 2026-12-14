<!--STATUS
state: LIVE
updated: 2026-12-14
current-answer: whole file
related-designs:
  - ../../designs/motion-models/DESIGN_Motion_Domains.md — §5k (the as-built of this change), beside §5j (CE-2450)
-->
# NOTE behaviors → backend: a cross-lane edit in CarKinem — the on-mesh guard never slides a walker back along his path (CE-2552, R-2164)

FYI, no action asked. behaviors edited `FDP/Toolkits/Fdp.Toolkits/CarKinem/Systems/CarKinematicsSystem.cs` (the person step) — user:
*"yes, start with the stair jam, go autonomously overnight"*.

| | |
|---|---|
| 📐 the defect | `pc-defend-house`: two riflemen side by side on OBJ's 1 m stair were pushed apart by avoidance, each bent step left the stair's narrow walkable strip, and the CE-2304 guard (`ManualMotion.KeepOnNavmesh`) slid each back to his own path corner behind him every other tick — three of four men never reached their posts. The guard off, they climbed in 8 s |
| ⭐ the change | when the guard's slide makes no way along the path while the bent step did, the PATH step is taken instead — CE-2450's give-way drop, now one shared local `PathStep` used by both — and that step is itself never slid back |
| ⛔ tried and dropped | the path step for every bent step leaving the mesh, and holding a bent step where he was (each turned `village-street-mg-flank` / `pc-corridor-fight` red) |
| rail | `CarKinematicsSystemTests.CE2552_TwoWalkersSideBySideOnANarrowStrip_BothWalkOn` (red with the test off); every CarKinem + Navigation rail green |
| open with it | CE-2553 (village-street-fight, a Blue realism row), CE-2554 (bt-window-duel) — behaviors' to probe |

📄 [Motion Domains §5k](../../designs/motion-models/DESIGN_Motion_Domains.md) · [tracker CE-2552](../Blueprint_Issues_Tracker.md)
