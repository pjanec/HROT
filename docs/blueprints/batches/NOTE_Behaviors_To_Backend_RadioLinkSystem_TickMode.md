<!--STATUS
state: SUPERSEDED
updated: 2026-12-21
superseded-by: backend CE-3770 (the same fix + EverySystemDeclaresItsTickModeTests over Fdp.Toolkits); merged into behaviors at the merge after cd37f56424
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §13.9b the radio (CE-13077)
  - ../../blueprints/DESIGN_Paused_And_Stepped_Execution.md — Appendix A, the tick-mode rule (CE-3293, R-3036)
-->
# NOTE behaviors → backend — `RadioLinkSystem` had no tick mode; every editor scenario crashed (fixed on `behaviors`)

📐 **Measured `2026-12-21`:** after CE-13077 merged, every scenario run in the editor (`scripts/scenario-regression.sh <any>`) exited 134 at the
first step:

```
System.InvalidOperationException: System Fdp.Toolkit.Motion.RadioLinkSystem must declare [TickMode(TickPolicy.WhenTimeAdvances)] or
[TickMode(TickPolicy.EveryFrame)] (CE-3293, R-3036 …)
   at Fdp.ModuleHost.Scheduling.SystemScheduler.RegisterStepReaders(…)
```

⭐ **Fixed on `behaviors` (cross-lane edit, said here):** `[TickMode(TickPolicy.WhenTimeAdvances)]` on `RadioLinkSystem`
(`FDP/Toolkits/Fdp.Toolkits/Motion/RadioLink.cs`). The radio is a sim model, like `AirMotionSystem` next to it. ⚠ `origin/backend` still lacks it
at `8f43d649be`. Take ours on merge, or add the same line.

⚠ **Why nothing caught it:** `BrainSystemsDeclareTickModeTests` scans only the brain assemblies (`Hrot.AI.Behaviors`, `Hrot.CGF`). The toolkit
systems (`Fdp.Toolkits`) are checked by nothing until a host runs. ⭐ Suggest extending that rail, or adding a toolkit twin, to `Fdp.Toolkits`.
I have not done it, because an unknown number of toolkit systems may already lack the mark.
