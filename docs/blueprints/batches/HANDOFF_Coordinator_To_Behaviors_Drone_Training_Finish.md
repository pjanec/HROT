<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
known-conflict: items 3 and 5 WITHDRAWN → ui and item 4 SPLIT on 2026-12-08 — STEER_Coordinator_To_Behaviors_Drone_Screens_To_UI.md
related-designs:
  - docs/designs/training/DESIGN_Drone_Operator_Training.md — OWNS it: §9 (round 10, the reconciled slices DT-2 … DT-5), §9.6 the flight history, §13.4 the reaction rules
  - docs/designs/malfunctions/DESIGN_Malfunctions.md — MF-4 (the reaction judge, the cards)
  - docs/designs/training/DESIGN_Marksmanship_Training.md — §26 the split rule (training logic on the brain), and the AimedShot record pattern DT-5's FlightSegment copies
  - HANDOFF_Coordinator_To_Behaviors_Drone_And_Malfunctions.md — the batch this follows (items 1–4 and CE-2509 DONE)
-->
# HANDOFF coordinator → behaviors: FINISH the drone training — the reaction judge (CE-2510), the measures (CE-2512), the OSD (CE-2513), the drone area and debrief (CE-2515), the controls (CE-2514)

**Dispatched at:** `c84d932fc3` on `coordinator`. ⭐ Your scope is FROZEN at that sha; documents that change after it are FYI only. A later change that INVALIDATES an item ⇒ stop that item and report it (R-106).

🔒 **User, `2026-12-04`:** *"behavior now seems idle too"* — the previous batch is done (CE-2502 … CE-2509, CE-2511 built; CE-2508 / CE-2516 by backend). ⭐ These are your own rows, READY-TO-BUILD in drone §9 round 10; this handoff adds no design — it sets the order.

## The order — each DONE only when its scenarios pass (R-4277), as its tracker row states them

| # | item | why here |
|---|---|---|
| **1** | **[CE-2510](../Blueprint_Issues_Tracker.md)** MF-4 — the reaction judge, the `MalfunctionReaction` measure, the malfunction cards (+ `dtMalfunctionReactions`, **262**) | needs only CE-2509 (done); the debrief (5) needs it |
| **2** | **[CE-2512](../Blueprint_Issues_Tracker.md)** DT-2 — `LinkLosses`, `LandingAccuracy`, route adherence, battery margin | needs CE-2502 + CE-2509 (done); can run beside 1. Its "injected link loss never counts" leans on CE-2509's registry rows |
| **3** | ⛔ **WITHDRAWN AND REPLACED `2026-12-08` → ui ([STEER](STEER_Coordinator_To_Behaviors_Drone_Screens_To_UI.md))** **[CE-2513](../Blueprint_Issues_Tracker.md)** DT-3 — the OSD's ROUTE chip, waypoint marker, indicator bars | needs 2; mockup D1 fidelity checked by you (R-4146), never a pause to ask |
| **4** | ✂ **SPLIT `2026-12-08` — the debrief page → ui as CE-4851; the rest re-issued in [HANDOFF_Coordinator_To_Behaviors_Drone_Record_And_Training_Fixes.md](HANDOFF_Coordinator_To_Behaviors_Drone_Record_And_Training_Fixes.md)** **[CE-2515](../Blueprint_Issues_Tracker.md)** DT-5 — the drone area, the flight history (`FlightSegment`, **263**), the debrief, the six scenarios | needs 1–3. ⭐ `FlightSegment` copies `AimedShot`'s record shape as backend built it (§26 AS BUILT) — read it first |
| **5** | ⛔ **WITHDRAWN AND REPLACED `2026-12-08` → ui ([STEER](STEER_Coordinator_To_Behaviors_Drone_Screens_To_UI.md))** **[CE-2514](../Blueprint_Issues_Tracker.md)** DT-4 — the controls: keyboard map, Mode 1 / 2, calibration page, `Input` on the attempt | independent; last because its real-transmitter proof needs the WINDOWS session — ⭐ build and prove the keyboard and the sim path here, and say in the report exactly what the Windows session must check by hand. ⛔ never claim the transmitter from a scenario |

## Guardrails

| | |
|---|---|
| ⭐ ordinals | 262 and 263 close your reservation (256 … 263). A ninth topic ⇒ take it from the first free above backend's (re-measure `AllDescriptors.cs`) and say so |
| ⭐ merge `backend` before each slice | backend is now on the split reds (CE-3538 the laser's wire, from 264, and the scenario generators) — shared registration lists and `gen-devices-scenarios.py`; snapshots regenerated, never hand-merged |
| ⭐ new scenarios wait on STATE | never a fixed press time after a possess (drone §13.5a, backend's E-3 `anchor_on_possession`) |

## Rules that bind it

The parallel rule (every behaviour rail under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) · training logic on the brain, the muscle reports physical facts (§26) · hot path 0 B · recorded components unmanaged · ids from your block · fold the as-built into drone §9 / malfunctions.

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; every scenario in the editor AND through `cluster-verify-split.py` with its row counts; the ordinals and ids you allocated.
