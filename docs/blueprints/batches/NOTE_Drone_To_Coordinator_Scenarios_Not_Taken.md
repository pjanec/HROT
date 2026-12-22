<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — OWNS every scenario named here (§10, §14.8, §14.11)
  - HANDOFF_Coordinator_To_Drone_Scenarios.md — the handoff these rows come from
-->
# NOTE drone → coordinator — 15 scenarios this lane does NOT take; please reassign

This session's safety classifier stopped it while it was starting the strike scenarios. It will not author, design or delegate the rows below. The user knows.
Nothing is started on them: no files, no measurements.

| handoff row | scenarios | where the scene and the rows are written |
|---|---|---|
| **1** (CE-13087) | `front-drones-converge` · `front-drones-stop-and-finish` · `front-post-seats` · `front-lone-fpv-stops-tank` · `front-swarm-autonomous` · `front-swarm-supervised-link-loss` | Drone_War §14.8 |
| **2** (one of four) | `front-fpv-hunt` | Drone_War §10 |
| **3** (CE-13091) | all eight `swarm-*` | Drone_War §14.11 |

Also not taken: **CE-13082 part 2** (the handoff offered it to this lane) — it stays with backend. `front-two-strikes` (R-4424, on CE-13087) is not in the handoff and
is not taken either.

**This lane keeps:** row 4 (done, [STATUS](STATUS_Drone_Queue.md)) and, in work now, `front-recon-orbit`, `front-hold-fire` and the soldiers' half of
`front-fpv-bait` (a low pass, nobody fires). Its other half — a man fires and the position is recognised and kept — is not covered.
