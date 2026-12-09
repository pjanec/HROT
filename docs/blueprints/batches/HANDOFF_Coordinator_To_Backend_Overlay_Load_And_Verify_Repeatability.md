<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - docs/DESIGN_Scenario_Regression.md — OWNS the verdict and its repeatability (item 2)
  - docs/designs/mgmt-1/DESIGN.md — the cluster's heartbeat and in-sync set (item 1)
  - NOTE_UnrealIg_To_Hrot_Overlay_Load_Ejects_Node_On_Stechovice.md, NOTE_UnrealIg_To_Hrot_Hill_Attack_Verify_Not_Repeatable.md — the evidence
-->
# HANDOFF coordinator → backend: a terrain overlay load ejects the editor (CE-4852); verdicts that are not repeatable (CE-4853)

**Dispatched at `ba85bb775b` on `coordinator`. ⭐ Scope FROZEN there; later documents are FYI only. A later change that invalidates an item ⇒ stop that
item and report it (R-106).**

🔒 User, `2026-12-08`: *"yes pls write those handoffs"* — the unreal-ig lane's notes on HROT defects, found porting demo scenarios to Štěchovice
(the lane's own rule: *"If they are really HROT errors, we will fix it in HROT."*). ⭐ Merge `coordinator` first. Each row carries the
measurement, the file:line leads and its done-when; the note it cites has the full repro.

| # | item | done when |
|---|---|---|
| **1** | **[CE-4852](../Blueprint_Issues_Tracker.md)** — a scenario with a terrain overlay cannot load on Štěchovice: the Terrain step runs 7–9 s without reporting progress, past the 5 s heartbeat; the editor is ejected from its own cluster and never rejoins. Related: CE-4033 | `showcases/stechovice/platoon-attack` (committed by unreal-ig) loads and verifies in the editor; a rail on the load's progress cadence; say whether an ejected node can rejoin, and if not, why that is right |
| **2** | **[CE-4853](../Blueprint_Issues_Tracker.md)** — the same file gives different verdicts: `hill-attack` 1 fail in 4 fresh runs; `air-rescue`, `th-idling-tank` by their place in the session; `casualty-care` never leaves sim 0 as a session's first item | the cause(s) found and written into Scenario Regression; `hill-attack` one verdict in 10 fresh runs and the same first or later in a session. ⭐ First probe: `stepped-hash.py --threads 1,4,8` on it |

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; every scenario in the
editor AND through `cluster-verify-split.py` with its row counts; the parallel checks on any behaviour code; the ids you allocated; fold what you
learn into the owning design (CLAUDE.md "an investigation that learns something must update the owning design").
