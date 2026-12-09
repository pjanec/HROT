<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Drone_Operator_Training.md — OWNS the drone items: §9.5 (CE-2515's success and scenarios), §9.6 the flight history
  - docs/designs/training/DESIGN_Marksmanship_Training.md — OWNS the marksmanship items: §26 (the split rule), §28.1 (the stress course as built, its NOT BUILT list)
  - STEER_Coordinator_To_Behaviors_Drone_Screens_To_UI.md — what moved to ui and why
  - HANDOFF_Coordinator_To_UI_Drone_Screens_And_Debrief.md — ui's half; its debrief page reads your item 1
  - NOTE_Coordinator_To_Behaviors_Run_V1_First.md — the queue order this slots into
-->
# HANDOFF coordinator → behaviors: the drone flight record and training area (CE-2515), and four training defects (CE-3553, CE-3556, CE-3557, CE-3558)

**Dispatched at `b318baa08b` on `coordinator`. ⭐ Scope FROZEN there; later documents are FYI only. A later change that invalidates an item ⇒ stop
that item and report it (R-106).**

🔒 User, `2026-12-08`: *"What is remaining from marksmanship training and drone operator training? I would like to continue in that until fully done,
including the debriefing."* · *"Yes, split approved. Please write handoffs."*

⭐ **Where it sits in your queue:** after **V-1 (CE-3547)**, before the rest of the fire-control batch (V-2 … V-5) —
[NOTE_Coordinator_To_Behaviors_Run_V1_First.md](NOTE_Coordinator_To_Behaviors_Run_V1_First.md). Your old drone handoff's items 3 and 5 and CE-2515's
debrief page went to ui — [STEER](STEER_Coordinator_To_Behaviors_Drone_Screens_To_UI.md).

⭐ **Before starting: merge `coordinator`** (it carries backend's G-4 marksmanship courses, ui's 2-D map and the VS 2026 build fix `b318baa08b`).

## The order — each DONE only when its scenarios pass (R-4277)

| # | item | design basis | done when |
|---|---|---|---|
| **1** | **[CE-2515](../Blueprint_Issues_Tracker.md) part A — the FLIGHT HISTORY**: `FlightLog` on the drone (64 points), the serial seal into an immutable `FlightSegment` record entity, `dtFlightSegment` (ordinal **263**, keyed, once) | drone §9.6 — classes, sequence and the rule table there; copies `AimedShot`'s record shape (marksmanship §16, §26 as built) | §9.6's six SUCCESS points; `dt-flight-log` passes in the editor and through `cluster-verify-split.py`. ⭐⭐ **PUSH as soon as it is green** — ui's debrief page (CE-4851) reads these records |
| **2** | **CE-2515 part B — the AREA**: the drone skill area (levels 0–2, level 0 a guided run), the run variant passed on the load and recorded on the attempt (`AttemptDraft` / `AttemptRecord` gain `Variant`), Q-2 in the plan | drone §3, §9.5 (the CE-2515 row) | `dt-repeat-same` (the second attempt's variant equals the first's; the same kinds start at the same delays) · `tr-drone-basic`, `tr-drone-route`, `tr-drone-emergency`, each as training AND as qualification, each with its What / Judge description and expect rows; a qualification with a kind he never met in training is not offered |
| **3** | **[CE-3556](../Blueprint_Issues_Tracker.md) + [CE-3553](../Blueprint_Issues_Tracker.md) — the PARALLEL READ CHECK** on nine marksmanship scenarios (`MarksmanshipEvidence.Collect` reads `AimedShot` undeclared) and on `dv-drone-*` (`DroneStationBehavior.DroneOf` reads the drone's `NetworkIdentity` undeclared) | CLAUDE.md "behaviour code runs in parallel" (declare the read — served from the tick-start view); both rows carry the stack and a lean | the nine `mk-*` scenarios of CE-3556 and `dv-drone-fly` / `dv-drone-battery-out` pass under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`, and still pass plain |
| **4** | **[CE-3557](../Blueprint_Issues_Tracker.md) — STRESS UNDER FIRE**: a gunner firing over a possessed trainee never sets his `Stress.LastFireAt` | marksmanship §28.1 (NOT BUILT list); the row has the four measured probe runs | `dv-heartrate-fake`'s "under fire" phase built and passing; `mk-stress` still passes |
| **5** | **[CE-3558](../Blueprint_Issues_Tracker.md) — `mk-stress` on the split** (one run lost round 4's hit record) | marksmanship §28.1 | run `cluster-verify-split.py mk-stress` 5 times: reproduced ⇒ root-cause and fix; not reproduced ⇒ close the row as not reproduced, with the 5 results |

## Guardrails

| | |
|---|---|
| ⭐ ordinal 263 | the last of your reservation (256 … 263); a further topic ⇒ the first free above backend's (re-measure `AllDescriptors.cs`) and say so |
| ⭐ the record type is YOURS | ui builds the page against your `FlightSegment` / `FlightLog` — ⛔ ui does not define them. Say in the commit which fields the page should read |
| ⭐ new scenarios wait on STATE | never a fixed press time after a possess (drone §13.5a) |
| ⛔ not yours any more | CE-2513, CE-2514, the debrief page CE-4851 — ui's |

## Rules that bind it

The parallel rule (every rail under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) · training logic on the brain (marksmanship §26) ·
hot path 0 B · recorded components unmanaged · ids from your block · fold the as-built into drone §9 / marksmanship §28.

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; every scenario in the
editor AND through `cluster-verify-split.py` with its row counts; the ordinals and ids you allocated.
