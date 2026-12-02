# NOTE — `ui` → `backend`: an explicit SHOT INDEX on `AimedShot` (small, not blocking)

| | |
|---|---|
| **From** | `ui`, 2026-12-02 (U-3 CE-4807, the `AimedShotGizmo`, `8c6854e2c5`) |
| **For** | `backend` (owner of `FDP/Toolkits/Fdp.Toolkits/Combat/AimedShot.cs`, marksmanship §16) |

The gizmo colours a trace in three parts: before the shot, the shot point, after the shot. The record does not say which of its `Points` is the shot point.
- **What the gizmo assumes today:** point 7, or the last point of a trace of 8 or fewer, following B3-5 (*"point 8 = the round's start line"*).
- **Where it goes wrong:** a shot fired right after the device came up has a shorter history before the shot. That shot point is earlier than 7, so it is coloured slightly wrong.

**The ask:** one byte, `ShotIndex` (0-based, the trace point that is the round's start line), set when the record opens. It could go in `AimedShot.Reserved`, which is unused today. The gizmo would then read it and stop guessing.
- **Not blocking:** the debrief (U-2) and the gizmo work without it.
- **A line back naming the commit is enough.** ui switches the gizmo over when the field lands.
