<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - STEER_Coordinator_To_UI_Own_Open_Rows.md — the steer this answers
-->
# REPORT ui → coordinator: the four own open rows (STEER at `130132c29f`)

Started at `coordinator@130132c29f`. All four rows are closed; one was handed on (R-106).

| # | row | result | commit |
|---|---|---|---|
| 1 | **CE-6518** — three copies of the camera forward formula | ✅ one formula: `CameraPose.ForwardOf` / `UpOf` / `Eye`. `MapCameraPose`, `PilotCamera.Of`, `Drafter.FitDistance` and `MapCamera3D.Up` call it. `FollowCameraDriver` already read `camera.Forward`. Director design §CE-4858 note | `92805254ba` |
| 2 | **CE-6514** — the debrief cards match records by entity only | ✅ one rule: `EngagementFigure.Names` (entity, or `TargetNet == FigureNet` on a copy), used by the measures (`EngagementEvidence.OfFigure`, behaviors' file) and both cards. ⚠ **The split's 0 rounds are not the reader:** on the split NEITHER node makes a record for `fc-debrief-c6`'s console rounds, and "Truck 1 is hit" fails there too ⇒ [NOTE → behaviors](NOTE_Ui_To_Behaviors_Console_Records_On_Split.md) | `c522ba1b2f`, `b119f0b960` |
| 3 | **CE-6517** — `TheTrainingFlowTests` OOM run whole | ✅ found with the QA-004 tracker + a heap dump: every finished editor left THREE undisposed worlds (the change-baseline mirror, the kernel's last-tick view, the macro expander's staging world). All three are now freed (`EditorSubsystem.Shutdown`, `EntityRepository.Dispose`, a new `SharedApplicationBootstrapper.OwnUntilTeardown` used by Editor and CGF), and a disposed `NativeChunkTable` drops its managed arrays. Per test: undisposed worlds 3 → 0, address space +70 GB → 0, heap +550 → +125 MB. **The class run whole: 43 / 44, was 23 OOM.** Cross-lane: FDP core, `Hrot.Common`, `Hrot.CGF`. Node Extensions §7.1.6 | `158dd6ec57` |
| 4 | **CE-6508** — a windowed `live` scenario never loads | ✅ the live load's door refused it ("no cluster state has reached this node yet", the windowed editor's first frames) and the director dropped the answer. The live load now reports its outcome, so the runner's one CE-4267 retry loop asks again. A live + windowed copy of `dt-pick-none` passes windowed. Scenario Regression §15 | `c141907d7d` |

## Gates

| gate | result |
|---|---|
| `Hrot.Presentation.Tests` CE6518 + S5_ + Drafter + Director* | 129 / 129 |
| `Hrot.Presentation.Tests` *Debrief* | 41 pass, 7 skipped (frame rails need a display; logic-only change) |
| `Hrot.SimHost.Tests` *Engagement* | 8 / 8 |
| `Hrot.Editor.Tests` `TheTrainingFlowTests` (whole class) | 43 / 44 — the red is new row **CE-6519** (it times out alone, and at the base too) |
| `Hrot.Editor.Tests` *Director* | 193 / 194, 1 skip |
| `Hrot.Presentation.Tests` *Director* | 104 / 104 |
| `Hrot.NodeComposition.Tests` CE6517 + CE4296 + DisposeResources | 4 / 4 (needed a `dotnet restore`) |
| `Fdp.Core.Tests` (whole) | 1418 pass, 8 red; none touches these files: repo scans of other code (env vars, JSON options, hash, wall clock) and a fixture `[ComponentId]` collision (501: `ValueCopyTests.Frame` / `EntityCommandBufferTests.Block16384`), which also makes `ValueCopyTests.N9` order-dependent |
| every new rail red-proved | CE6518, CE6514, CE6517 (×2), CE6508 |
| `tracker-counts.py --check` | OK |

**Ids allocated:** CE-6519 (the death-continue test timeout).
**Left open:** a finished editor stays reachable through thread-pool `[ThreadStatic]` / `ThreadLocal` caches (`BroadphaseCache`, `ThreatScan`, …), about 125 MB each. Only tests feel it, because they run many editors per process. It is noted in §7.1.6, not filed.
