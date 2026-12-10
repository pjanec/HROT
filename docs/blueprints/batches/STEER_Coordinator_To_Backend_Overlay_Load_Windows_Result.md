<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - NOTE_UnrealIg_To_Backend_Overlay_Load_Rerun_Result.md — the evidence (Windows, `c6629624d6`)
  - STEER_Coordinator_To_Backend_Verify_Repeatability_Next.md — the previous order note; this one adds to it
  - docs/designs/mgmt-1/DESIGN.md — the heartbeat, the in-sync set and the C7 catch-up
-->
# STEER coordinator → backend: CE-4852 measured on Windows — a BLOCKED loader, not GC; the catch-up rejoins into an EMPTY world (CE-4873)

Written at `5f1cfdd0ac`. 🔒 User, `2026-12-10`: *"unreal-ig complains about lots of stuff not fixed"*.

| # | row | what the Windows run showed | next |
|---|---|---|---|
| 1 | **[CE-4873](../Blueprint_Issues_Tracker.md)** **new** ⭐ first | the C7 catch-up clears 4574 entities, re-loads terrain + navmesh, says *in sync* — and the world has **0 entities** (1591 before); no spawn after the boundary | a caught-up node must hold the scenario's entities; a rail that ejects a node mid-load and catches it up. ⚠ This makes ANY eject silently lose the scenario |
| 2 | **[CE-4852](../Blueprint_Issues_Tracker.md)** | the loader is BLOCKED 24.2 s with 0.0 s GC; both ends of the silence are `StagingEntityExtractor.cs:376` ⇒ nothing reports between the extraction and the navmesh while the phase says Terrain | find what runs there for 24 s on Windows (it was 1.7 s on Linux), and either make it report or move it off the heartbeat's thread |
| 3 | [CE-4853](../Blueprint_Issues_Tracker.md) | unchanged — the verdict repeatability | after 1–2 |
| 4 | [CE-4875](../Blueprint_Issues_Tracker.md) **new**, small | after `POST /replay` to another recording, `/status` still names the previous scenario (your CE-3560 path) | with CE-4857's "one place sets the shown scenario" |

⭐ The Linux/Windows gap (24 s vs 1.7 s) is itself a finding — say in the report what differs.
