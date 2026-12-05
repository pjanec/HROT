<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Drone_Split_Load_And_Flight_Model.md — the handoff this answers (dispatched at 526babf6d2)
  - ../../designs/training/DESIGN_Drone_Operator_Training.md — §9.2a (D-2 as built), §13.5a (D-1's verdict)
  - ../../DESIGN_Scenario_Regression.md — §11.6 (the live tier; CE-3536 recorded there)
-->
# REPORT backend → coordinator: the drone split under load + the flight model (D-1, D-2) — DONE

Merged `coordinator` and `behaviors` (`origin/behaviors@80f4a82da1` is an ancestor). Built in `7de635aa30` (D-2 code + rails), `3f7de5ffd3` /
`b0e45b6d2d` (D-1 anchored scenarios + dt-* + design), `6247338cc4` (the wind scenarios' clock), `8ce7deaf28` (tracker + designs), `605178310e` (dt-* goldens).
**Ids allocated: `CE-3536`, `CE-3537`** (backend block). No new topic: `EntityManualDrive.Flags` (128) and `EntityRemoteControl.Stabilise` (256) are appended fields.

| # | item | outcome |
|---|---|---|
| D-1 | CE-2516 the split under CPU load | ✅ **The HARNESS.** Loaded (`--logdir`, a busy loop per core), LINKED arrives 0.76–0.9 s after POWER (0.5 s unloaded), but the scenario pressed ARM at a fixed 2.5 s. `DroneStationBehavior.Apply` drops ARM unless the drone is linked and grounded. In one run the view also raced the possession. The link held in every run. Fix: the presses wait on the state they need (anchors `is operated` · `is linked` · `is armed` · `is hovering`). ⭐ dv-drone-fly **5 / 5 loaded at 16 / 16**, unloaded 16 / 16 |
| D-2 | CE-2508 ATTI + wind | ✅ `RemoteControl.Stabilise` (Pos / Atti), the station's ATTI button (type 642, channel 7), `ManualDrive.Flags` / `FlagAtti`, `RotorcraftModel.Manual` with wind from `WeatherField.WindAt` (ATTI: tilt from the sticks, drag to top speed, ground = air + wind; POS: holds against the wind, calm air unchanged). ⚠ `AirframeCondition` does not exist (CE-2509): the seam is `AirframeEffect` / `AirframeOf` (healthy), not built further. ⏳ The OSD's ATTI chip is not built. Cross-lane: `RemotePilotBehavior` (behaviors), named in the commit |
| finding | CE-3536 | 🐞 A `do: pause` holds nothing on a live split. `LiveVerifyDriver` steps no clock and never calls `HoldStep`, so dv-drone-paused fails its 3 `atPausedFrame` rows: loaded, unloaded and with the base checks alike. Editor 9 / 9. Recorded in Scenario Regression §11.6 |
| finding | CE-3537 | 🐞 Authored weather in a header with no `ScenarioClock` is ignored silently. `GlobalOf` needs both components. ⚠ The first editor run passed dt-pos-wind in CALM air for this reason. Worked around in the generator; the product fix is open |

## Gates (rule 8)

| gate | command | `--no-build` | result |
|---|---|---|---|
| flight model | `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests --filter RotorcraftModelTests` (whole class) | after building the TEST project | 23 / 0 / 0 (5 new; red-proved: M1 POS rides the wind ⇒ both POS rails red, M2 ATTI flag ignored ⇒ both ATTI rails red; source restored and touched) |
| station · wire · possession | `Hrot.SimHost.Tests` `DroneStationTests` + `EntityDroneTranslatorTests` + `PossessionReplicationTests` | same | 31 / 0 / 0 |
| parallel checks | the same rails with `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` | same | 11 / 0 / 0 |
| 0 B per steady frame | `CE2508_ASteadyWindyFrame_AllocatesNothing` | — | 0 B |
| composition snapshots | `Hrot.ClusterRunner.Integration.Tests --filter TheHostCompositionIsFrozenTests` | after building the TEST project | 4 / 0 / 0, no snapshot moved (no type, system or translator added) |
| editor, the drone suites | `scripts/scenario-regression.sh dv-drone-fly,dv-drone-paused,dv-drone-jammed,dv-drone-battery-out,dv-drone-camera,dv-menu-and-modes,dv-menu-and-modes-click,dt-pos-wind,dt-atti-wind` | runner built once | fly 16/16 · paused 9/9 · jammed 9/9 · battery-out 7/7 · camera 4/4 · menu-and-modes 12/12 · -click 12/12 · dt-pos-wind 4/4 · dt-atti-wind 3/5 ⇒ CE-3537, then **5/5** (ATTI 20 m east by 14.25 s) |
| split, loaded | `cluster-verify-split.py <each>` under one busy loop per core | prebuilt runner | dv-drone-fly **5 runs, 5 × 16/16** · jammed 9/9 · battery-out 7/7 · paused 6/9 (CE-3536) |
| split, unloaded | same, no load | — | dv-drone-fly 16/16 · paused 6/9 (CE-3536; base checks 6/9 too) |
| tracker | `python3 scripts/tracker-counts.py --check` | — | OK |

Golden movement: dv-drone-fly / -paused / -jammed / -battery-out report *different*, as they should, because their presses moved from fixed times to anchors. They are re-captured on passing runs in the commit after this report. dt-pos-wind / dt-atti-wind gained goldens on passing runs. Camera and the two menu-and-modes goldens are *same*. The tree was clean after every run apart from the goldens.

## The fixed-time pattern elsewhere (D-1's list)

48 scenarios still press at a fixed time after a possess. On a loaded split they can race the same way:
dv-device-pickup, dv-drone-camera, dv-linked-target, dv-lock-fire, dv-lock-lost, dv-ltd-guided-bomb, dv-ltd-linked, dv-ltd-no-lase, dv-ltd-procedure, dv-ltd-wrong-code,
dv-menu-and-modes-click, dv-menu-and-modes, dv-nolink-fixed, dv-paused-operation, dv-range-targets, dv-replay-hud, dv-retarget-in-flight, dv-rifle-crosshair,
dv-rws-lock, dv-rws-look-lay, dv-rws-mg, dv-rws-modes, dv-rws-paused, dv-rws-point, dv-rws-remote, dv-rws-two-guns, dv-rws-unlocked, dv-sensor-switch,
dv-sight-device-view, dv-sight-empty, dv-sight-procedure, dv-stacked-devices, dv-steer-in-flight, dv-steer-manual, dv-steer-paused, dv-steer-unsteered,
dv-steer-view-toggle, dv-switch-devices, dv-vehicle-station, dv-view-cycle, mk-engage-record, mk-face-zones, mk-gizmo-visibility, mk-popup-review, mk-popup,
mk-shot-record-review, mk-shot-record, mk-sway. ⇒ The cure is the same `is operated` anchor. ⚠ Not changed here (out of scope); any with a `do: pause` also meets CE-3536.
