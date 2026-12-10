<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Overlay_Load_And_Verify_Repeatability.md — CE-4852 / CE-4853
  - HANDOFF_Coordinator_To_Backend_Scenario_Clock_And_Wreck.md — CE-4859 / CE-4860, both DONE
  - docs/DESIGN_Scenario_Regression.md — OWNS the verdict
-->
# STEER coordinator → backend: next is CE-4853 (the verdict is not repeatable); CE-4852 waits on Windows

Written at `98733f21d7` (all your work merged). ⭐ An ORDER note — no handoff is amended.

| item | state | next |
|---|---|---|
| CE-4859 the clock across a load · CE-4860 the falling wreck | ✅ done, merged | — |
| **[CE-4853](../Blueprint_Issues_Tracker.md)** — the same file gives different verdicts (`hill-attack` 1 in 4; first-in-session for `air-rescue`, `th-idling-tank`; `casualty-care` stuck at sim 0) | ⭐ **not started — do it now** | its done-when is in the handoff. ⚠ Your CE-4859 finding — a load snaps the clock to 0, but *"a stale saved context now warns"* — is a candidate cause for the first-in-session cases: test it first |
| CE-4852 — the overlay load ejects the editor | not reproduced on Linux; the GC-pause diagnostic is in | ⏸ waits on unreal-ig's Windows measurement ([STEER to unreal-ig](STEER_Coordinator_To_UnrealIg_Recheck_After_Fixes.md)); no action until it comes |

⭐ Why it matters: R-4277 — *a feature is done when its scenarios pass* — assumes the editor run is repeatable. A verdict that depends on the run or
its place in the session weakens every other gate.
