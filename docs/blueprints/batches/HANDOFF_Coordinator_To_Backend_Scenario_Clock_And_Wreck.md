<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - docs/blueprints/DESIGN_Time_Architecture.md — OWNS the sim clock (item 1)
  - docs/designs/mgmt-1/DESIGN.md — the exercise lifecycle a load runs through (item 1)
  - NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md — the evidence
  - HANDOFF_Coordinator_To_Backend_Overlay_Load_And_Verify_Repeatability.md — your open batch (CE-4852 on Windows, CE-4853); this follows it
-->
# HANDOFF coordinator → backend: the sim clock across a scenario load (CE-4859); a wreck that hangs in the air (CE-4860)

**Dispatched at `60db93210a` on `coordinator`. ⭐ Scope FROZEN there; later documents are FYI only. A later change that invalidates an item ⇒ stop
that item and report it (R-106).** ⭐ Merge `coordinator` first.

🔒 User, `2026-12-10`: *"let's give them to backend or whoever"* — from [NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md](NOTE_UnrealIg_To_Hrot_Director_Stills_Replay_Findings.md). ⭐ After CE-4853 (verdict repeatability) from your open batch; CE-4852
waits on unreal-ig's Windows measurement.

| # | row | what | done when |
|---|---|---|---|
| 1 | [CE-4859](../Blueprint_Issues_Tracker.md) | a newly loaded scenario continues the previous run's sim clock (`[TimeSync] RESUME. SimTime: 00:00:40.368`) | ⭐ the design intent checked FIRST (Time Architecture, mgmt-1): fix it to start at 0, or write why not; a rail pins it either way. ⚠ it may also feed CE-4853 (a verdict that depends on its place in the session) |
| 2 | [CE-4860](../Blueprint_Issues_Tracker.md) | a shot-down jet's wreck stays at 4 km (`ac-dogfight-2v2`) | a knocked-out aircraft falls; a rail and a scenario row |

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; every scenario in the
editor AND through `cluster-verify-split.py` with its row counts; frame rails under `xvfb-run -a` (a skip is not a pass); the parallel checks on
any behaviour code; the ids you allocated; what you learn folded into the owning design.
