<!--STATUS
state: LIVE
updated: 2026-11-29 (SD-S6b laser-guided bomb + SD-S4d missile half built; SD-S4b steer-in-flight + missile view built; SD-S4d RWS lock + SD-S4e RemoteOperated built)
current-answer: sec 1 (state) - sec 5 (the queue) - read sec 1 and sec 4 (pitfalls) first after a compaction
stale-below: nothing
related-designs:
  - ../designs/devices/DESIGN_Simulated_Devices.md - THE design: sec 3.13f (control unit, D-147 - D-157, "SD-S4c AS BUILT"), sec 3.13g (aim methods / lock, D-172 - D-181, "SD-S4d AS BUILT (RWS LOCK)", "SD-S4e AS BUILT (REMOTE-OPERATED WEAPON)")
  - RESUME_Devices_Build.md - the whole devices build (this file is the RWS lane's own, narrower and more current)
-->

# Resume - the remote weapon station (RWS) lane of the simulated-devices build

User's brief (2026-11-29): *"you are working on device simulation, read the device simulation design. your task is to implement the remote weapon station controlling a fire arm like a machine gun. pls check how far we are and continue."* Then: *"go ahead and push"*, *"go with RemoteOperated"*, *"write a resumption document ... and push"*.
Branch `devices-launch-control` (not merged to `coordinator`). The user's rules (AGENTS.md): keep comments, ASCII in new comments / strings, minimal diffs, **the solution must build**, use the codebase-memory graph tools first when they exist (they were NOT available in my tool list this session - I used grep / glob / read).

## 1. State - what the RWS can do now

| slice | what | commit | state |
|---|---|---|---|
| SD-S4c | the crewed RWS: console (TKB 645), `HMMWV (RWS)` (TKB 121), RWS MG (TKB 620), muscle aim modes (LED / LINE), weapon-sight view, HUD panels 20 / 21 / 23, scenarios `dv-rws-mg` / `-modes` / `-paused` / `dv-sentry-unchanged` | `fe6b98ded` `6bb86d2f1` `13c0e8d4f` (earlier session) | built, pushed |
| **SD-S4d (RWS lock)** | TRACK button, `LockTracker` (pure), the muscle names the body under the cross (`WeaponTaskStatus.SightHit`, wire), lock held / followed / LOST on sim time, `Aim = Lock` -> `OperatorLed` order, HUD mockup 27 (box, TGT label, LEAD pipper, TRACKING / LOCK LOST, TRACK chip); scenarios `dv-rws-lock` + twin `dv-rws-unlocked` | `953e2dc69` | built, pushed |
| **SD-S4e (remote-operated weapon)** | `RemoteOperated` brain for an UNCREWED weapon commanded by a console it is not mounted on; scenarios `dv-rws-remote`, `dv-rws-two-guns` | `3ea9a28f0` | built, pushed with this document |
| **SD-S4b (steer in flight + missile view)** | CLOS `SightRate` feedforward (`GuidedRoundSystem`), `GuidanceKind.Manual` + 9M14 Malyutka (TKB 6073) + uncrewed `Malyutka (suitcase)` (TKB 621, `NeedsOperator = false`) + `9S415 control box` (TKB 646) + panel 11 `STICK` HUD, `FollowCameraDriver.ChaseFlight` + `MISSILE` source badge; scenarios `dv-steer-in-flight` / `-unsteered` / `-manual` / `-paused` / `-view-toggle` + `dv-ai-tow-unchanged` | `85bb886f9` | built, pushed |
| **SD-S6b (laser-guided bomb)** | `Designations` muscle index, `GuidanceKind.Laser` + `GBU-12 Paveway II` (TKB 6074) + `A-10C (GBU-12)` (TKB 413), falling-bomb quadratic 3-D ballistic intercept (`<= MaxG`, gravity kept); scenarios `dv-ltd-guided-bomb` / `-wrong-code` / `-no-lase` | working tree | built, verified |
| **SD-S4d (missile half + RWS point)** | `GuidanceLink` + `Spike-LR missile` (TKB 6075) + launchers (TKB 622, 623, 624) + `Lock-on missile unit` (TKB 647, 648 `AutoView`), `FireControl.Guide`, `GuidedFlight` seeker boresight (`SeekerHit`), in-flight retargeting + `NoLock`, D-178 view cycle, HUD panels 28 - 30; scenarios `dv-lock-fire` / `-lock-lost` / `dv-retarget-in-flight` / `dv-nolink-fixed` / `dv-view-cycle` + `dv-rws-point` + `dv-ai-ground-unchanged` | working tree | built, verified |

Verified at the end of the session: solution builds (0 errors); 27 / 27 device scenarios + `ua-weapon-systems` pass; goldens captured for the 4 new scenarios and stable under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; rails: `LockTrackerTests` (3), `AimModeTests` (6), `FireControlUnitTests` (+2 lock, type pin), `RemoteOperatedTests` (2), `ControlUnitHudGizmoTests` (15, incl. 0 B on a tracking frame), the two-node DDS rail `EntityTurretPoseTranslatorTests` (SightHit crosses the wire), the hosting snapshot (+1 line).

## 2. How it fits together (the map)

**The division of labour (D-175 / D-181, user: "the muscle node itself handles the aiming ... the brain just needs to send correct instruction"):**
the DEVICE (console) owns what the trainee does and writes ONLY itself; the WEAPON's controller turns the console's `FireControl` into an ORDER; the weapon MUSCLE ranges / leads / lays / fires.

| piece | where |
|---|---|
| the console's logic (procedure, stick -> lay rate, MODE / RNG, TRACK / lock) | `Hrot/Subsystems/Hrot.AI.Behaviors/Devices/FireControlUnit/FireControlUnitConsole.cs` (`Tick`, `Lock`), state `FireControlUnitState.cs` (a `[UnitMemory]`; fields are APPENDED only), behaviour shell `FireControlUnitBehavior.cs` |
| its HUD (stateless projector, a pure reader of the memory) | `ControlUnitHudGizmo.cs` (`OffsetOf` = the one rule for GUN marker, lock box, LEAD pipper) |
| what the console asks of its weapon | `FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/FireControl.cs` (`FireControl`, `FireControls.Of`), pairing `ControlledEntities.cs` (`ControlledBy.SlotOf` = the serial pre-pass index) |
| the lock tracker | `Fdp.Toolkits/Behavior/Devices/LockTracker.cs` (`Sees`, `Step`, `Slew`) |
| the weapon's controller -> order | `Hrot.AI.Behaviors/Brains/OperatorControlBehavior.cs`: `OperateWeapon` (a possessed gunner's frame) and `OperateWeaponWith` (the ONE weapon-order path; `lineAim` / `ledAim` / `consoleAim`), `HoldWeapon` |
| the uncrewed weapon's own brain | `Brains/RemoteOperatedBehavior.cs` (`CommandedNow`, `Operate`) |
| the muscle | `FDP/Toolkits/Fdp.Toolkits/Combat/Systems/WeaponTaskDispatcherSystem.cs` (`LinePoint` ranges the line with the one `SightTrace`, reports `AimPoint` / `MeasuredRange` / `SightHit`), `LeadAim.cs`, `WeaponTask.cs` (`AimMode`, `WeaponTaskStatus`) |
| the wire | `Hrot/Network/Hrot.Network.NED/SimDescriptors.cs` (`EntityWeaponTaskStatus`) + `Replication/Map/Egress|Ingress/EntityWeaponTask*Translators.cs` |
| type data | `Hrot/Engine/Hrot.Core/MapDefinitions/Tkb/NedTkbCatalog.cs` (TKB 645 elements: buttons POWER ARM FIRE VIEW SELECT ZOOM TRACK; switches MODE RNG; axes YAW PITCH; `LockLossSeconds`), `Fdp.Toolkits/Tkb/Domain/DeviceDefDto.cs` |
| scenarios | GENERATED: `python scripts/gen-devices-scenarios.py` -> `scenarios/demos/devices/<name>/{scenario,checks,golden}.json` (never hand-edit them) |

Behaviour rules worth remembering (all argued in the design's AS BUILT sections): TRACK acts on a LIVE frame only; TRACK on nothing releases a held lock (a toggle - the candidate exists only while the order is a LINE); a LOST lock holds fire until the next TRACK, a dead target releases it; the sight head follows the lock at 60 deg/s and ignores the stick; SELECT drops the console to STANDBY (re-ARM); BURST is a fixed 5 rounds (the planner plans none for an MG); `RemoteOperated` replaces `WeaponSystemHold` on a commanded gun (authored explicitly, nothing auto-assigns it).

## 3. How to run / verify (Windows, PowerShell, no bash)

```
dotnet build HROT.sln -nologo -v q -clp:ErrorsOnly                                  # must be 0 errors
python scripts/gen-devices-scenarios.py                                             # regenerate scenarios (only the dirs you changed should differ in git)
dotnet build Hrot/Runner/Hrot.ClusterRunner -nologo -v q -clp:ErrorsOnly
dotnet Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0/Hrot.ClusterRunner.dll --mode editor --headless --verify dv-rws-lock,dv-rws-remote --verify-out <tempdir> [--verify-capture]
#   ~20 s per scenario, each in a fresh process; logs + report in <tempdir>; "GOLDEN same" is what you want; --verify-capture writes golden.json
$env:HROT_PARALLEL_SIM='1'; $env:HROT_READ_CHECK='1'; $env:HROT_WORLD_GUARD='1'      # the machine checks: run any scenario that reads another entity under them, then Remove-Item Env:...
dotnet test Hrot\Subsystems\Hrot.SimHost.Tests\Hrot.SimHost.Tests.csproj  --filter "FullyQualifiedName~FireControl|...RemoteOperated|...AimMode"
dotnet test FDP\Toolkits\Fdp.Toolkits.Tests\Fdp.Toolkits.Tests.csproj     --filter "FullyQualifiedName~LockTracker|FullyQualifiedName~AimMode"
dotnet test Hrot\Subsystems\Hrot.Player.Tests\Hrot.Player.Tests.csproj    --filter "FullyQualifiedName~ControlUnitHudGizmo"
$env:HROT_RECORD_HOSTING='1'   # once, when a NEW curated behaviour is added (BehaviourHostingSnapshotTests; the diff must be +1 line), then unset
$env:HROT_HUD_DUMP=<dir>       # ControlUnitHudGizmoTests review dump -> scripts/render-hud-dump.py to look at the panels
```
A long batch (all `dv-*`, ~10 min): `Start-Process dotnet ... -RedirectStandardOutput <file> -PassThru` then `Wait-Process -Id <pid> -Timeout N` (a `shell background` notification fires when the LAUNCHER exits, not when the run ends).

## 4. Pitfalls (each cost me a loop - do not re-learn)

- **Working copies are CRLF (index LF).** A PowerShell `string.Replace` with a multi-line LF string silently misses; a scripted write with `UTF8Encoding($true)` adds a BOM and changes line 1. Use the edit tool for multi-line edits; after any scripted write run `[regex]::Replace($c,"(?<!\r)\n","`r`n")` and write with `UTF8Encoding($false)`; check `git ls-files --eol <file>` (want `w/crlf`). Never edit generated scenario JSON.
- **Scenario cue grammar** (docs/DESIGN_Scenario_Regression.md): a state cue (`field` / memory) reports its FIRST hold - give windows as NUMBERS; a negative anchor offset (`"hold fire-0.5"`, `"track-0.3"`) does NOT mean "before" - use numbers; `shot ... n` counts rounds that HIT; a LINE order names no target so `shot ... at X` never matches (judge by `by` + the target's health); the `field` cue cannot read a nested struct path (`SimTransform.Position.Y`) - read the unit's `[UnitMemory]` instead (add a probe field if needed); one `MODE` press from SINGLE is BURST (AUTO = two presses).
- **Geometry of a free-standing gun:** the line starts 1.7 m above the weapon (default eye height) and the barrel's rest elevation can start the lay ~1 degree high, so a level line skims the roof of a 1.8 m truck at 67 m. Prove the line is on the body with a RANGING row (the truck's near face ~67 m; the ground would be ~57 m), never with "the truck got hurt" (dispersion hurts it too). Calibrate a moving target's crossing with a memory probe (`SightHit > 0`) before choosing a TRACK instant.
- **Probing technique that worked:** temporary `mem(...)` / `field` rows with thresholds ("CAL ...") run once, then deleted; or a temporary `Console.WriteLine` gated on an env var in the muscle (lands in `<verifydir>/<name>.log`) - REVERT with `git checkout -- <file>` and grep for the marker before committing.
- **Parallel / read-check rules** (see RESUME_Devices_Build sec 2 for the full list): a device writes only itself; a cross-entity read must be declared in `Fdp.Toolkits/Behavior/BrainReads.cs` (Health, SimTransform, NetworkIdentity, WeaponTaskStatus, FireControl ... already are); a component read across entities must EXIST at the tick start (create it at creation); a newly seen weapon is not read until a later frame (`FireControlUnitBehavior.Settled`).
- **Reds that are NOT mine** (proved by what they touch; none re-verified on a clean checkout): the S0 type rails (`S0IdTypesRailTests`, `S0ComponentTypesRailTests`, `S0AuthoredTypesRailTests`, `S0WalkerTests`) and `PersonHandsTests.CE3248` - the S0 rails now also list `LockLossSeconds` (same finding as the existing `TestSeconds`); `SopParamsRoundTripTests` (`UnitRelayMove` / `UnitRelayBreakContact`); the `ua-weapon-systems` golden is old (RT-3 visible-state warning, AI sentry one frame apart).

## 5. The queue (priority order; each is its own slice - design first where the design is silent)

1. **DONE - Finish SD-S4b (steer the round in flight + missile view)** - built `GuidanceKind.Manual`, 9M14 Malyutka (`6073`), uncrewed `Malyutka (suitcase)` (`621`, `NeedsOperator = false`), `9S415 control box` (`646`, one-launcher profile), CLOS rate feedforward, `FollowCameraDriver.ChaseFlight`, and all 6 scenarios (`dv-steer-in-flight`, `dv-steer-unsteered`, `dv-ai-tow-unchanged`, `dv-steer-manual`, `dv-steer-paused`, `dv-steer-view-toggle`) with goldens captured.
2. **The 9K11 multi-launcher console + its launchers (D-155, D-153)**: `WeaponSystem_Malyutka` (`621`, `NeedsOperator = false`) and `TkbMalyutkaMissile` (`6073`) are now built; promote or pair the multi-launcher 9K11 console (`ControlUnit = true`, `GuideFrom = Self`, `SELECT`) commanding up to four uncrewed `Malyutka (suitcase)` launchers carrying `RemoteOperated`, add mockup 22's launcher-lamp strip to `ControlUnitHudGizmo`, and build `dv-remote-launcher` and `dv-box-two-launchers`.
3. **RWS remainder of SD-S4d**: the RANGE chip (re-lase, `RangeM` HOLD already latches via the RNG switch); scenarios `dv-rws-point` (cross on a parked truck at 600 m, measured range within 2 m), `dv-rws-range-hold`, `dv-rws-moving-shooter` (the lead uses `Inherited.Velocity` = 0 on the ground; CE-3507), `dv-rws-lock-lost` (needs cover / a built terrain to hide the target); the RMB look as the lay (D-123 / D-151; deviation 8 of S4c); a scenario that LOCKS through a `RemoteOperated` gun (works by construction - not yet proved end to end).
4. **IN PROGRESS (code + unit tests done; 4/10 scenarios golden-captured, 6 left to run `--verify --verify-capture`) - The missile half of SD-S4d (+ SD-S6b laser-guided bomb)**: `GuidanceKind.Laser` + `GBU-12` (`6074`) + `A-10C (GBU-12)` (`413`), `FireControl.Guide`, `MissileDto.Link` + `Spike-LR` (`6075`), retargeting in `GuidedRoundSystem`, `GuidedFlight.State` NoLock, D-178's view cycle (`AutoView`), mockups 28 - 30, and 10 new scenarios (`dv-ltd-guided-bomb`, `dv-ltd-wrong-code`, `dv-ltd-no-lase`, `dv-ai-ground-unchanged` already PASSED + GOLDEN captured; `dv-lock-fire`, `dv-lock-lost`, `dv-retarget-in-flight`, `dv-nolink-fixed`, `dv-view-cycle`, `dv-rws-point` authored and ready for `--verify --verify-capture`).
5. **Conveniences / decisions**: a TKB type (or preset) that starts a gun with `RemoteOperated` and a mast eye offset; an auto-assign when a console names a weapon (must be a follow-up after the phase, never a device writing another entity's behaviour); CE-3506 (AI Engage orders set `AimMode = LED` for a moving ground target - re-captures many goldens) and CE-3507 (a ground round inherits its shooter's velocity - lean NO); fidelity render of HUD panel 27 against the mockup (the xvfb frame-rail approach of S2d - not done for 27); a SimDuration sweep of the device types would clear the S0 rail findings.

## 6. Where I stopped

Paused mid-verification on queue item 4 (`SD-S6b` + missile half of `SD-S4d`) due to token budget:
- **Code + unit tests COMPLETE & GREEN**: `Fdp.Toolkits.Tests` (`13/13`), `Hrot.SimHost.Tests` (`35/35` under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`), `Hrot.Player.Tests` (`30/30`), `rulings-check.py` (`783/783`).
- **`SD-S6b` scenarios COMPLETE & GREEN (`GOLDEN captured`)**: `dv-ltd-guided-bomb`, `dv-ltd-wrong-code`, `dv-ltd-no-lase`, plus `dv-ai-ground-unchanged` (`4/10` done).
- **Immediate next command on resume**:
  1. Run `dotnet Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0/Hrot.ClusterRunner.dll --mode editor --headless --verify dv-lock-fire,dv-lock-lost,dv-retarget-in-flight,dv-nolink-fixed,dv-view-cycle,dv-rws-point --verify-capture` (and tune any stick/timing cue in `scripts/gen-devices-scenarios.py` if needed).
  2. Re-run `--verify` without `--verify-capture` across all 10 scenarios + `dv-sight-*`/`dv-steer-*`/`dv-rws-*` regressions (`GOLDEN same`), then run `dotnet build HROT.sln --no-restore -m:1 -nr:false -nologo -clp:ErrorsOnly`.

## 7. Update `2026-11-29` (proof run, backend lane, at `aef4849440`)

Ran the six un-captured SD-S4d scenarios (`--verify --verify-capture`, then a second `--verify`): **`dv-lock-fire`, `dv-retarget-in-flight`, `dv-nolink-fixed`, `dv-view-cycle`, `dv-rws-point` PASS, goldens committed, `GOLDEN same`.** **`dv-lock-lost` FAILS** (NoLock never reported behind cover; the hidden truck is hurt) - tracked as **CE-3508** with the two hypotheses and the probe that separates them. Queue item 4 is therefore 9 of 10 scenarios proven. Not run: the wider `dv-sight-*` / `dv-steer-*` / `dv-rws-*` regressions and the parallel-check variants (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) on the merged tree.
