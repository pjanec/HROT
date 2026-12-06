<!--STATUS
state: LIVE
updated: 2026-12-06 (round 1: user lifted FQ-1 / R-4302 for guided-missile fire-control training, R-4315; approved single firecontrol area + fc-missiles plan, both cabin-mounted and dismounted tripod stations, separate appendix design + SVG mockups, and tracked items CE-4830..CE-4839)
build-state: READY-TO-BUILD -- programme CE-4830; slices FCM-S1..FCM-S8 tracked as CE-4831..CE-4839
current-answer: sec 2 decisions (FCM-1..FCM-16) | sec 3 diagrams | sec 4 stations & TKB | sec 5 courses | sec 6 measures & HUD | sec 7 debrief | sec 8 scenarios & tracked slices
stale-below: nothing
known-rot: none
known-conflict: none (R-4302 superseded for guided fire-control training by user decision R-4315, 2026-12-06)
related-designs:
  - DESIGN_Fire_Control_Training.md -- PARENT DESIGN: owns the firecontrol skill area, AimedShot + EngagementFigure vehicle extensions (FC-1..FC-13), FireControlEvidence, and FireControlDebriefController; this appendix extends them to guided missiles (MCLOS, SACLOS, LOBL F&F, MITL retargeting)
  - ../devices/DESIGN_Simulated_Devices.md -- OWNS FireControlUnitBehavior (sec 3.13b SD-S4/S4b, sec 3.13f SD-S4c, sec 3.13g SD-S4d: 9S415 MCLOS, TOW sight, RWS console, Javelin/Spike CLU, GuidanceLink, LockTracker, ViewFromRound)
  - ../vehicle-tactics/DESIGN_Missiles_And_Ammo.md -- OWNS MissileDto, GuidedRound, GuidedRoundSystem, TopAttackFits, Overfly (NLAW), MunitionCostDto, and Armour Hit Model integration
  - DESIGN_Training_Stations_And_Equipment.md -- OWNS check-in, cabin stations (sec 17-21), replica weapons (sec 22), and Mode A / kit pairing (sec 24 PK-1, D-147a)
  - PLAN_Training_Build.md -- OWNS the training build stages; stage 12 (CE-4830..CE-4839) tracks this extension
-->

# Appendix: Fire-Control Guided-Missile Training -- MCLOS, SACLOS, Fire-and-Forget, Man-in-the-Loop

User, `2026-12-06`, verbatim:
- *"Now i want to include also the training means for guided missile training - for stupid manually steered ones throught more automatic like TOW till thise like javelin or spike. I need additional training scenario focused on these missile ones with missile-training specialized objectives and extensions of debrifing screen for missile training."*
- *"1. yes, according to your lean [keep one firecontrol area + fc-missiles.json plan]  2. both cabin mouted launcher as well as dismounted tripods  3. yes, mockup and design, best if the missile extesions are written in separate design file, as appendix to the DESIGN_Fire_Control_Training  4. once design is done, i would like you to break the new stuff into tracked tasks with clear success consitions each; usually specialized feature test scenario with own objectives is testing each feature"* (`R-4315`, lifting `R-4302` / `FQ-1` for guided-missile training).

**The one-sentence design:** guided-missile training stays inside the `firecontrol` area, reuses the built `FireControlUnit` profiles (`9S415`, `TOW sight`, `Lock-on CLU`, `RWS+ATGM console`) across **both cabin-mounted pods and dismounted `RemoteOperated` tripods**, keeps `AimedShot` open for the missile's full flight with a compact 32-point `GuidedFlightTrace`, adds six missile-diagnostic measures plus self-training HUD coaching, and extends `FireControlDebriefController` to draw 2D/vertical trajectories, guidance-mode timelines, and armour-aspect outcomes.

---

## 1. Inventory & Measured Claim Table (`2026-12-06`, `coordinator@5d40ec69c0`)

| what we rely on or extend | code -- how it IS today | consequence for missile training |
|---|---|---|
| All four missile tiers & devices exist under ONE `FireControlUnitBehavior` | `NedTkbCatalog.cs:493-586`, `TkbEntityTypes.cs:114-157`:<br>- **MCLOS**: `9M14 Malyutka` (`6073`, `Manual`), `Malyutka (suitcase)` (`621`, uncrewed), `9S415 box` (`646`)<br>- **SACLOS**: `TOW-2` (`6008`, `Command`), `TOW (tripod, sight)` (`619`), `Launcher sight` (`644`)<br>- **LOBL F&F (unlinked)**: `Javelin` (`6014`, `Link=None`, top-attack >= 150 m, min 65 m), `NLAW` (`6013`, overfly), `NoLinkLauncher` (`623`), `LockMissileUnit` (`647`)<br>- **MITL / Retargetable (`Link=Wire`)**: `Spike-LR` (`6075`), `LockLauncher` (`622` / `624` auto-view), `LockMissileUnit` (`647` / `648`) | Zero new guidance physics or sight HUD gizmos needed; all four operator workflows (`STICK`, `LINE`, `TRACK`, `GUIDE: SEEKER <-> STICK`, `VIEW: SIGHT <-> MISSILE`, `SENSOR: DAY/NV/THERMAL`) are built and railed (`SD-S4..S4d`). |
| `AimedShotSystem` closes open shots after `TraceSeconds = 1.5 s` | `AimedShotSystem.cs:33, 337, 357-363`: `age >= 1.5` closes a pending `AimedShot` as `Miss` and drops it from `_open`. When a 10 s missile hits later, `OnFigureStrike` (`:263-273`) spawns a SECOND orphan `Hit` record (`Device = Null`, `FiredAt = impactTime`). | **BROKEN for missiles** -- must hold `AimedShot` open while its missile flies (`FCM-3`). |
| `AimedShotSystem.OnFire` requires initial velocity within `MissConeDegrees = 3 deg` of a figure | `AimedShotSystem.cs:88-92, 198-215`: off-axis `Malyutka` suitcases, steep top-attack climbs, LOAL launches, and mid-flight retargets (`Target A -> Target B`) either miss the 3 deg launch cone or strike a different target than launched at. | **BROKEN for missiles** -- a device-claimed `GuidedFlight` launch always opens an `AimedShot` and updates `Target` (preserving `InitialTarget`) on retarget/strike (`FCM-3`, `FCM-4`). |
| Off-target terrain / obstacle detonations already cross the wire | `BallisticsSystem.cs:500-526`, `DetonationNotification.cs:24-65`: `Detonate` publishes `DetonationNotification { Target = Null, HitX/Y/Z, TravelX/Y/Z, Ammo, Penetration, Damage, Round, RequestId, BurstIndex }`. | `AimedShotSystem.OnStrike` already receives exact world coordinates and arrival vectors for terrain/building misses as well as hull/roof hits (`FCM-3`). |
| `EngagementFigureSystem.SampleTracking` requires `FireControl.Trigger == 1` | `EngagementFigure.cs:298`, `FireControlUnitConsole.cs:463`: `FiresPerPress` missile units keep `Trigger = 0` throughout flight. | **BROKEN for missiles** -- must sample during active `GuidedFlight.Live != 0` (`FCM-6`). |
| Foot check-in cannot board a crewed tripod (`619`/`622`/`623`) | Measured in parent design sec 11.4 (`FC-Q10`): `DeployProcessor` only seats trainees via `CabinPlace` (`stations.json` cabin) or spawns foot trainees who command uncrewed entities via `ControlledEntities` (`PK-1` / `ControlEntity`, stations sec 24). | Both requested modes map cleanly onto existing machinery (`FCM-2`):<br>1) **Cabin** (`cabin-fc-atgm`, vehicle `123`)<br>2) **Dismounted tripods** = uncrewed `RemoteOperated` tripod variants (`628`..`630`, beside `621`) paired to the foot trainee's kit sight replica! |
| Self-training HUD bars & coaching already render over device views | `PlayerHud.cs:64-150`, `PossessionStation.cs:661`: `PlayerHudLayer` draws `hud.own-evaluation` (`hud: true` indicator bars) and `CoachingHint` (`hud.coaching`) for the possessed man even while looking through a device sight or missile chase camera. | Reused directly (`FCM-14`); qualification runs set `hud: false`. |

---

## 2. Decisions (`FCM-1` .. `FCM-16`)

| # | decision | why |
|---|---|---|
| **FCM-1** | **One skill area `firecontrol`, two plans**: `training/areas.json` `firecontrol` grows Levels 4 (Guided Fundamentals: MCLOS & SACLOS) and 5 (Advanced Guided & Combined Qualification: LOBL, MITL, RWS+ATGM). Plan `training/plans/fc-missiles.json` sequences courses `FM-C1..FM-C7`. Policy `R-4302` / `FQ-1` is lifted (`R-4315`). | User answer #1: keeps one `FireControlDebriefController` (`Kind = "firecontrol"`) and unified operator proficiency. |
| **FCM-2** | **Both station setups (`cabin` + dismounted `tripod/box`)**:<br>- **Cabin (`cabin-fc-atgm`)**: new vehicle TKB **`123` `HMMWV (cabin, RWS + ATGM)`** -- `CabinSeats` (Driver + Gunner), roof `RWS 7.62 mm MG` (`620`, slot 0) + uncrewed **`RWS ATGM Pod`** (`627`, slot 1, `Loadout` configurable to TOW `6008` or Spike-LR `6075`), commanded by **`RWS + ATGM Console`** (`652`, `ControlUnit` profile with `SELECT`, `MODE`, `RNG`, `TRACK`, `GUIDE`, `VIEW`, `ZOOM`, `SENSOR`).<br>- **Dismounted tripods (`desk-01` / foot lanes)**: uncrewed `RemoteOperated` launcher variants **`628` `TOW (tripod, remote)`**, **`629` `Javelin (tripod, remote)`**, **`630` `Spike-LR (tripod, remote)`** (plus existing **`621` `Malyutka (suitcase)`**), paired at course start / check-in (`ControlEntity` verb or `PK-1` `controls` generalized to `GuidedFlight` weapons) to rack replicas `MC-V01` (`646`), `TS-V01` (`644` with `ControlUnit = false` slot-0 walk already in `FireControlUnitBehavior.WeaponOf`), `CLU-V01` (`647`), `CLU-V02` (`648`). Crewed `619`/`622`/`623` stay untouched so no `dv-*` scenario moves. | User answer #2 + `FC-Q10` measurement: zero boarding hacks, works identically in single-node editor, parallel sim, and multi-node split cluster. |
| **FCM-3** | **Flight-aware `AimedShot` lifecycle (no sibling shot record)**:<br>1) `OnFire`: when `f.Shooter` has a `FireControl` device (`FireControls.Of`) and `WeaponBrainProfiles.FiresPerPress` / `MissileDto.Guidance != Unguided` holds, `AimedShotSystem` ALWAYS opens an `AimedShot` even if the launch velocity is outside `3 deg` of any figure; `Target` (and `InitialTarget`) starts as `FireControl.Target` if valid, else `ClosestFigure` along `GuideDir`/`LayDir` within `15 deg`, else `Entity.Null`.<br>2) `Maintain`: a missile record stays `Open = 1` while its round flies (`!s.Round.IsNull && repo.IsAlive(s.Round)` or the shooter's `GuidedFlight.Live != 0 && LaunchSeq == s.RequestSeq`, capped at `MaxFlightSeconds + 2.0 s`, max `35 s`).<br>3) `OnStrike`: matches both target strikes (`d.Target != Null`) and terrain/obstacle bursts (`d.Target == Null`), updating `s.Target` when retargeted onto a lane figure, recording `ImpactAt`, `ImpactPos`, `Travel` dive/arrival face, and closing the record once. | Eliminates the 1.5 s premature `Miss` + orphan `Hit` bug while keeping Ruling 9 (one shot record `AimedShot` for bullets and missiles). |
| **FCM-4** | **Appended fields on `AimedShot` + wire topic 251 (`AimedShotRecordWire`)**:<br>- `SimInstant ImpactAt` (`FiredAt` for instant rounds)<br>- `Vector3 ImpactPos` (world strike or terrain detonation point)<br>- `Entity InitialTarget` + `int InitialTargetNet` (detects `Target != InitialTarget` retarget)<br>- `long AmmoId` (`DetonationNotification.Ammo` / launch munition TKB id)<br>- `byte MissileFlags` (`Bit0 Guided`, `Bit1 UsedSeeker`, `Bit2 UsedLine`, `Bit3 UsedStick`, `Bit4 HadNoLock`, `Bit5 TopAttack`, `Bit6 Retargeted`, `Bit7 Penetrated`)<br>- `short ArrivalDeg10` (elevation arrival angle in `0.1 deg`, positive = downward dive)<br>- `float RecoverySeconds` (`-1` if never `NoLock`; else time from `NoLock` onset to `Stick` takeover or new `Seeker` lock) | Appended fields preserve all existing offsets and tests; debrief and measures read exact flight timing, retargeting, dive angle, and armour defeat after cleanup. |
| **FCM-5** | **Compact 3D flight trace `GuidedFlightTrace` on the `AimedShot` entity**:<br>Added ONLY to `AimedShot` entities with `MissileFlags.Guided != 0` (bullets allocate 0 B). Fixed unmanaged inline buffer of **`32` samples** (`GuidedTraceSample { float T, X, Y, Z; byte State; sbyte StickX, StickY; short ErrMrad10 }`, 24 B x 32 = 768 B per missile shot). Sampled on the Brain in `AimedShotSystem.Maintain` at `2 Hz` (`0.5 s`); if flight exceeds `16 s`, the ring compacts even indices (`dt -> 1.0 s`, covering `32 s` full flight without dropping the launch half!). Replicated on topic 251 when `Guided != 0`. | Gives `F1` RangeMap its 2D state-coloured path, `F2` its `Range vs Altitude` profile, and `F2` / measures their continuous `Stick` + `ErrMrad` series across target switches. |
| **FCM-6** | **In-flight guidance sampling (`EngagementFigureSystem` + `AimedShotSystem`)**:<br>- While `GuidedFlight.Live != 0` and `State == Line` (SACLOS), `EngagementFigureSystem.SampleTracking` also samples the angle between `FireControl.GuideDir` and the target's centre at `4 Hz` into `EngagementFigure.Track` (sharing `Track` with RWS gunnery).<br>- `GuidedFlightTrace` records `State`, quantized `Stick0/1` (`sbyte -100..+100`), and `ErrMrad10` (`AimBearing/Elevation` or `TargetBearing/Elevation` norm) on every sample for MCLOS, SACLOS, LOBL, and MITL alike. | One `Track` ring for target-centric error, plus full per-missile flight telemetry even when no target was locked at launch or target changed mid-flight. |
| **FCM-7** | **Measure 1 -- `MissilesPerKill`** (`EngagementIndicator.MissilesPerKill`, lower is better, default `<= 1.5`): decided guided rounds fired / armoured/assigned missile targets downed (`null` when 0 downed and 0 fired; `Fired` penalty when > 0 fired and 0 downed). Launcher mounts (`FiresPerPress`) are excluded from `BurstDiscipline` so single-shot missiles never skew gun burst counts in combined courses. | Replaces gun burst length with ATGM one-shot-one-kill lethality. |
| **FCM-8** | **Measure 2 -- `GuidanceHoldError`** (`EngagementIndicator.GuidanceHoldError`, lower is better, default `<= 2.5 mrad`): mean angular error (`mrad`) over `GuidedFlightState.Line` samples across the trainee's missile flights; each preventable LOS break (`State -> NoLock` while target exposure window is still open) adds a `5.0 mrad` penalty term or fails a strict `SightContinuity` check. | Scores SACLOS crosshair steadiness (TOW) throughout the 5--20 s flight. |
| **FCM-9** | **Measure 3 -- `SteerSmoothness`** (`EngagementIndicator.SteerSmoothness`, higher is better, `0..1`, default `>= 0.75`): computed in `FireControlRules.SmoothnessOf(trace)` over `State == Stick` samples as `1 / (1 + 0.5 * reversalsPerSecond)`, where a reversal is a sign flip in `d(StickX)` or `d(StickY)` exceeding deadband `0.08`. | Directly detects MCLOS pilot-induced oscillation (PIO / "sawtooth" stick jerking), giving trainees actionable self-training feedback even when a jagged flight barely clips a stationary hull. |
| **FCM-10** | **Measure 4 -- `LaunchWindowMargin`** (`EngagementIndicator.LaunchWindowMargin`, higher is better, default `>= +0.5 s`): for each guided launch at a target that closes an exposure window during or shortly after flight, `Window.To - ImpactAt` (if hit before cover) or `Window.To - (FiredAt + Range / SpeedMps)` (if target entered cover mid-flight causing `NoLock` / terrain miss). Unwindowed static targets are not averaged. | Trains the critical ATGM skill of judging *time-of-flight vs. remaining exposure window* before pulling the trigger. |
| **FCM-11** | **Measure 5 -- `EnvelopeAndLock`** (`EngagementIndicator.EnvelopeAndLock`, higher is better, `0..1`, default `1.0`): share of guided launches + refused fire presses that respected (a) `Range >= MinRangeM`, (b) `LockState == Tracking` when `RequiresLock`, and (c) top-attack clearance (`Range >= TopAttackMinRangeM` when frontal armour exceeds direct penetration). | Trains Javelin / NLAW / Spike engagement-envelope discipline and armour-aspect awareness. |
| **FCM-12** | **Measure 6 -- `MidFlightRecovery` & `AmmoEconomy`** (`EngagementIndicator.MidFlightRecovery`, lower is better, default `<= 2.5 s`; `EngagementIndicator.AmmoEconomy`, higher is better, `0..1`, default `>= 0.9`):<br>- `MidFlightRecovery`: mean `AimedShot.RecoverySeconds` across linked flights that entered `NoLock` (or required an abort away from a `NoShoot` incursion).<br>- `AmmoEconomy`: `1 - (overkillMissiles + ineffectiveGunBurstsOnHeavyArmour) / engagements`, using `MunitionCostDto.RelativeCost` (`>= 100` ATGM on unarmoured target when console also has a sufficient MG mount = overkill).<br>- **Collateral blast on `NoShootHits`**: `AimedShotSystem` / `EngagementEvidence` also counts a `NoShoot` figure damaged by an explosive round's `AreaEffect` warhead radius as a `NoShootHit`! | Covers Spike man-in-the-loop recovery/abort drills and combined RWS+ATGM weapon-selection discipline. |
| **FCM-13** | **`ProcedureOrder` extended to multi-launcher & CLU profiles**: `ProcedureOrderHost` reads `DeviceTypes.Of` (`RequiresLock`, `ControlUnit`):<br>- Sight / MCLOS (`644`/`646`): `POWER -> (TEST) -> ARM -> FIRE`.<br>- CLU (`647`/`648`): requires `LockState == Tracking` (`TRACK`) before `FIRE`; pressing `FIRE` while `SEARCH`/`LOST` or inside `MinRangeM` counts as a procedure error.<br>- Multi-slot console (`645`/`652`): `SELECT` drops to `STANDBY` (built in `SD-S4e`); pressing `FIRE` before re-pressing `ARM` after `SELECT` counts as an order error. | One `ProcedureOrder` measure covers all four device profiles with zero new components. |
| **FCM-14** | **Self-Training HUD Feedback (`PlayerHud` + `CoachingHint`)**:<br>- Training-mode evaluation macros mark up to 4 course-relevant missile measures `hud: true` (rendered top-left by `PlayerHudLayer`, mockup panels `M3`/`M4`); rehearsal/qualification macros set `hud: false`.<br>- `CoachingHint` (`PlayerHud.cs`) gains a pure helper `FireControlCoaching.Of(world, man)` (active only in `kind: "training"`, level <= 4 or familiarisation) emitting concise live hints from replicated `FireControl` + `GuidedFlight` + `GuidedFlightTrace`: MCLOS PIO warning, LOBL `< MinRangeM` / `< TopAttackMinRangeM` cue, and MITL `NoLock -> press [G] STICK or [T] TRACK` prompt. Existing sight gizmos (`FireControlUnitHudGizmo`, `ControlUnitHudGizmo`) remain 100 % unchanged. | Gives immediate self-training feedback without polluting authentic replica reticles or giving away qualification answers. |
| **FCM-15** | **Debrief `F1` (`M1`) extensions in `FireControlDebriefController`**:<br>- `RangeMap`: draws `MinRangeM` (red shaded) and `TopAttackMinRangeM` (amber dashed) arcs when the run used a guided weapon; draws each `GuidedFlightTrace` polyline coloured per segment by `GuidedFlightState` (`Seeker` green, `Line` gold, `Stick` violet, `NoLock` red dashed) with pins `!` (`NoLock`), `M` (`Stick` override), `R` (`Retargeted`).<br>- `TargetCard`: adds guidance badge (`MCLOS`, `SACLOS`, `F&F TOP`, `MITL RETARGET`, `RWS MG`), `TOF`, and struck armour face + penetration outcome.<br>- `Timeline`: draws missile flights as horizontal bars `[FiredAt .. ImpactAt]` segmented by `GuidedFlightState` on the target's lane (connecting across lanes with a dashed vertical jump on mid-flight retarget!), plus `TRACK` / `STICK` / `RETARGET` / `SELECT` pins on the procedure lane. | One debrief screen handles gun-only, missile-only, and combined RWS+ATGM runs seamlessly (`mockups/fire-control-missile-training.svg` `M1`). |
| **FCM-16** | **Debrief `F2` (`M2`) Missile Flight Inspector in `FireControlDebriefController`**:<br>When a clicked target card has guided flights (or a flight row is selected), `F2` shows four panels per mockup `M2`:<br>1) **Arrival Aspect & Armour Box**: side silhouette + arrival dive vector (`ArrivalDeg10`), face (`ROOF` / `FRONT` / `SIDE` / `OVERFLY`) & penetration vs RHA (or miss cause: `Ground short`, `Occluded`, `Diverted`).<br>2) **Vertical Flight Profile (`Range vs Altitude`)**: plots `(horizontal distance from Start, Z)` from `GuidedFlightTrace` with apex label.<br>3) **In-Flight Guidance & Stick Telemetry**: state background bands + `ErrMrad` curve (teal) + `Stick` magnitude/deflection curve (violet dashed) + `hold <= target` line.<br>4) **Flights Table + Dual Replay**: `# | launch | TOF | range | mode/events | outcome` + `Replay sight view` and `Replay missile view` (`TakeReplay` at `FiredAt - 1 s` with camera follow hint). | Acceptance spec is `mockups/fire-control-missile-training.svg` `M2` (fidelity verified by `FireControlDebriefFrameRail`, `R-4146`). |

---

## 3. Architecture Diagrams

### 3.1 Class & Component Extensions

```mermaid
classDiagram
  direction LR
  class AimedShot {
    <<existing, grows FCM-4>>
    Round, Shooter, Man, Device, Target, FiredAt
    +ImpactAt, +ImpactPos, +InitialTarget, +InitialTargetNet
    +AmmoId, +MissileFlags, +ArrivalDeg10, +RecoverySeconds
  }
  class GuidedFlightTrace {
    <<NEW component on AimedShot entity, FCM-5>>
    Count : byte
    Stride : byte
    Samples[32] : T, X, Y, Z, State, StickX, StickY, ErrMrad10
  }
  class AimedShotSystem {
    <<existing, grows FCM-3/5>>
    holds guided AimedShot open while missile flies
    samples GuidedFlightTrace at 2 Hz from LightweightRound + GuidedFlight + FireControl
    closes on target OR terrain DetonationNotification
  }
  class EngagementFigureSystem {
    <<existing, grows FCM-6>>
    SampleTracking: Trigger==1 OR GuidedFlight.State==Line
  }
  class FireControlRules {
    <<existing in Fdp.Toolkits, grows FCM-7..12>>
    +SmoothnessOf(trace)
    +HoldErrorOf(trace)
    +WindowMarginOf(window, firedAt, impactAt, expectedTof)
    +IsAmmoOverkill(cost, targetArmour, hasGunMount)
  }
  class EngagementEvidence {
    <<existing, grows FCM-7..12>>
    +MissilesPerKill, +GuidanceHoldError, +SteerSmoothness
    +LaunchWindowMargin, +EnvelopeAndLock, +MidFlightRecovery, +AmmoEconomy
  }
  class FireControlCoaching {
    <<NEW pure helper, Hrot.Presentation, FCM-14>>
    Of(world, man) -> CoachingHint string in training runs
  }
  class FireControlDebriefController {
    <<existing, grows FCM-15/16>>
    M1: 2D flight paths + min-range arcs + flight timeline bars
    M2: arrival aspect + vertical profile + stick/error chart + flights table
  }
  AimedShotSystem --> AimedShot : writes
  AimedShotSystem --> GuidedFlightTrace : attaches for guided rounds
  EngagementFigureSystem ..> FireControl : reads GuideDir / Trigger
  EngagementEvidence ..> AimedShot : reads
  EngagementEvidence ..> GuidedFlightTrace : reads
  EngagementEvidence ..> FireControlRules : calls pure math
  FireControlDebriefController ..> GuidedFlightTrace : draws M1/M2
  FireControlDebriefController ..> FireControlRules : identical numbers
  FireControlCoaching ..> FireControl : reads live state
```

*What the diagram shows:* **zero duplicate logic** between evaluation measures and UI debrief -- `FireControlRules` in `Fdp.Toolkits` owns every formula (`SmoothnessOf`, `HoldErrorOf`, `WindowMarginOf`, `IsAmmoOverkill`), while `GuidedFlightTrace` sits only on missile `AimedShot` entities so rifle/MG bursts stay lightweight.

### 3.2 Sequence -- MITL Launch, Cover Loss, Manual Override, Retarget & Debrief

```mermaid
sequenceDiagram
  participant Op as Trainee (Cabin or Tripod Station)
  participant FCU as FireControlUnit (Brain)
  participant Muscle as GuidedRoundSystem + Ballistics (Muscle)
  participant AS as AimedShotSystem (Brain)
  participant HUD as PlayerHud + FireControlCoaching
  participant Deb as FireControlDebriefController

  Op->>FCU: POWER -> TEST -> TRACK(T3) -> ARM -> FIRE
  FCU->>Muscle: LaunchSeq++, Target=T3, Guide=Seeker
  Muscle-->>AS: WeaponFireNotification + GuidedFlight { Live=1, State=Seeker }
  AS->>AS: Open AimedShot { InitialTarget=T3, Guided=1 } + GuidedFlightTrace
  loop Every 0.5 s while GuidedFlight.Live == 1
    AS->>AS: Append GuidedTraceSample { Pos, State, Stick, ErrMrad }
    HUD->>Op: Live bars (SteerSmoothness / WinMargin) + CoachingHint (training only)
  end
  Note over Muscle: T3 drives behind B1 -> Seeker sight blocked
  Muscle-->>FCU: GuidedFlight.State = NoLock
  HUD->>Op: CoachingHint "Lock lost -- [G] STICK or [T] TRACK"
  Op->>FCU: VIEW (Missile) -> GUIDE = STICK -> steer over ridge -> TRACK(T4) -> GUIDE = SEEKER
  FCU->>Muscle: Target=T4, TargetSeq++, Guide=Seeker
  Muscle-->>AS: DetonationNotification { Target=T4, Face=Top, Travel=58 deg down }
  AS->>AS: Stamp ImpactAt, Target=T4, Flags|=Retargeted|TopAttack|Penetrated, RecoverySeconds, Close
  Deb->>Deb: Render M1 (segmented flight track T3->T4) & M2 (58 deg dive, alt profile, telemetry)
```

---

## 4. Stations, Launches & TKB Additions (`FCM-2`)

### 4.1 New TKB Entities (Measured Free IDs Across All Lanes)

| TKB ID | Name | Kind | Configuration |
|---|---|---|---|
| **`123`** | `HMMWV (cabin, RWS + ATGM)` | Vehicle (`CabinSeats`) | Extends `CE-4827`'s RWS cabin: Driver (`DriveControl` `650`), Gunner (`Device_AtgmRwsConsole` `652`), roof slot 0 = `WeaponSystem_RwsMg` (`620`), roof slot 1 = `WeaponSystem_RwsAtgmPod` (`627`). |
| **`627`** | `RWS ATGM Pod (2x Spike/TOW)` | WeaponSystem (`NeedsOperator=false`) | Roof/mast pod, `Loadout` defaulting to 2x `Spike-LR` (`6075`) + option for `TOW-2` (`6008`), `RemoteOperatedBehavior`. |
| **`628`** | `TOW-2 (tripod, remote)` | WeaponSystem (`NeedsOperator=false`) | Uncrewed training twin of `619` (`TOW-2` `6008`, 4 rounds, `RemoteOperatedBehavior`) for foot check-in pairing. |
| **`629`** | `Javelin (tripod, remote)` | WeaponSystem (`NeedsOperator=false`) | Uncrewed training twin of `623` (`Javelin` `6014`, `Link=None`, 3 rounds, `RemoteOperatedBehavior`). |
| **`630`** | `Spike-LR (tripod, remote)` | WeaponSystem (`NeedsOperator=false`) | Uncrewed training twin of `622` (`Spike-LR` `6075`, `Link=Wire`, 3 rounds, `RemoteOperatedBehavior`). |
| **`652`** | `RWS + ATGM Console` | Device (`640-659` block) | `ControlUnit = true`, combines `645` (`SELECT`, `MODE`, `RNG`) + `647` (`GUIDE`, `TRACK`, `VIEW`, `SENSOR` Day/NV/Thermal, `4x/8x/16x`). |

### 4.2 `training/equipment/replicas.json` & `training/stations.json` Additions

- **Dismounted replicas** added to `desk-01` / `desk-02` racks in `replicas.json`:
  - `MC-V01`: `9S415 control box (virtual)` (`deviceType: 646`, `kind: "fireControl"`)
  - `TS-V01`: `TOW launcher sight (virtual)` (`deviceType: 644`, `kind: "fireControl"`)
  - `CLU-V01`: `Lock-on missile CLU (virtual)` (`deviceType: 647`, `kind: "fireControl"`)
  - `CLU-V02`: `Lock-on missile CLU auto-view (virtual)` (`deviceType: 648`, `kind: "fireControl"`)
- **Pairing rule (`PK-1` generalized)**: `DeployProcessorSystem._pairings` (`DESIGN_Training_Stations_And_Equipment.md` sec 24) accepts `GuidedFlight` / `RemoteOperated` launchers in addition to `DroneLink` drones (`controls: {"MC-V01": ["Suitcase 1", "Suitcase 2"]}` up to 4 slots of `ControlledEntities`, or `-1` for the lane's single launcher), and episode kit macros can also bind via `ControlEntity` (`D-147a`).
- **Cabin station** `cabin-fc-atgm` added to `training/stations.json` (`vehicle.type: 123`, `Driver` + `Gunner` virtual/hardware positions).

---

## 5. Courses in `training/plans/fc-missiles.json` (`firecontrol` Area, Levels 4--5)

| Course ID | Level | Kind | Station Mode | Launcher / Missile | Targets & Tactical Drill | Judged Indicators |
|---|---|---|---|---|---|---|
| **FM-C1** | 4 | T | Dismounted (`MC-V01`) | `9S415` + 3x off-axis `Malyutka` suitcases (`621`) | **MCLOS Gathering & Smooth Steer**: suitcases offset 15 m laterally; parked APC at 700 m, slow tank (15 km/h) at 1100 m; requires `SELECT` + re-`ARM` for 2nd launcher | `ProcedureOrder`, `SteerSmoothness >= 0.70`, `MissilesPerKill <= 1.5` |
| **FM-C2** | 4 | T | Dismounted (`TS-V01`) or Cabin | `TOW-2` (`628` or `123`) | **SACLOS Tracking & Window Timing**: crossing IFV (25 km/h) at 900 m + shoot-and-scoot tank moving between two buildings (must fire early in window so TOF arrives before cover!) | `GuidanceHoldError <= 2.5 mrad`, `LaunchWindowMargin >= +0.5 s`, `MissilesPerKill <= 1.5` |
| **FM-C3** | 4 | R | Dismounted / Cabin | `Malyutka` + `TOW-2` | **Level 4 Check (Command & Manual)**: mixed static, crossing, and fleeting armour + 1 neutral truck (`NoShoot`) under time limit (`hud: false`) | All Level 4 marks + `NoShootHits == 0` |
| **FM-C4** | 5 | T | Dismounted (`CLU-V01`) | `Javelin` (`629`, `Link=None`) + `NLAW` | **LOBL Envelope & Top-Attack**: thermal target search in haze (`SENSOR -> THERMAL`), close pop-up APC at 95 m (direct mode, `< 150 m`), hull-down MBT at 1200 m (requires roof top-attack), decoy inside `< 65 m` dead zone (must hold fire) | `EnvelopeAndLock == 1.0`, `TimeToFirstHit`, `ProcedureOrder` |
| **FM-C5** | 5 | T | Dismounted (`CLU-V02`) or Cabin | `Spike-LR` (`630` / `123`, `Link=Wire`) | **MITL Override, Cover Recovery & Abort**: 1) Target hides behind building mid-flight -> `STICK` override -> `TRACK` high-value MBT behind ridge -> `SEEKER` hit; 2) Civilian van enters near second target mid-flight -> manual `STICK` safe ground abort | `MidFlightRecovery <= 2.5 s`, `NoShootHits == 0`, `MissilesPerKill` |
| **FM-C6** | 5 | T | Cabin (`cabin-fc-atgm`) | `HMMWV (cabin, RWS + ATGM)` (`123`: MG + Spike/TOW) | **Combined Arms & Ammo Economy**: unarmoured pickups, infantry in building windows (`ScoringTarget`), crossing APC, frontal-ERA MBT | `AmmoEconomy >= 0.90`, `TrackingError`, `MissilesPerKill <= 1.5`, `ExposureUsed` |
| **FM-C7** | 5 | R | Cabin (`cabin-fc-atgm`) | `HMMWV (cabin, RWS + ATGM)` (`123`) | **Level 5 Guided Qualification**: full combined table (movers, fleeting MBT, MITL retarget opportunity, soft targets, civilian traffic, 1 device/gun fault, `hud: false`) | All Level 5 indicators, `NoShootHits == 0`, time limit |

---

## 6. Measures, Pure Grading Rules & Self-Training HUD

### 6.1 Pure Grading Formulas (`Fdp.Toolkits/Combat/FireControlRules.cs`)

| Function | Formula | Edge Cases |
|---|---|---|
| `SmoothnessOf(ReadOnlySpan<GuidedTraceSample>)` | Count sign reversals of `d(StickX)` and `d(StickY)` where `abs(delta) >= 8` (`0.08` stick) across `State == Stick` samples over `durationS >= 1.0 s`; `rate = reversals / durationS`; return `1f / (1f + 0.5f * rate)`. | `< 3` `Stick` samples -> returns `-1f` (`null` in `Stats`, indicator `NotObserved` / unjudged). |
| `HoldErrorOf(ReadOnlySpan<GuidedTraceSample>, int losLosses)` | Mean `ErrMrad10 / 10f` over `State == Line` samples `+ 5.0f * losLosses`. | `0` `Line` samples -> `-1f` (`null`). |
| `WindowMarginOf(ExposureWindow win, double firedAt, double impactAt, double expectedTof, bool hit)` | If `hit`: `win.To.Seconds - impactAt`; if missed due to cover (`firedAt >= win.From && firedAt < win.To && win.To < firedAt + expectedTof`): `win.To.Seconds - (firedAt + expectedTof)`. | Open window (`win.To < 0`) -> unjudged until closed. |
| `IsAmmoOverkill(float munitionCost, float targetMaxArmourMm, bool shooterHasSufficientCheapMount)` | `munitionCost >= 100f && targetMaxArmourMm <= 15f && shooterHasSufficientCheapMount` | Single-weapon ATGM tripods have `shooterHasSufficientCheapMount = false` -> never penalized for engaging assigned targets. |

### 6.2 Self-Training Live HUD (`M3` & `M4` in `fire-control-missile-training.svg`)

- **Indicator bars (`PlayerHudLayer`)**: driven automatically by `IndicatorMark { Hud = true }` in the course's evaluation macro (`macros/evaluation/firecontrol-mclos`, `-saclos`, `-lobl`, `-mitl`, `-combined`). Rehearsal/qualification macros set `hud: false`.
- **`FireControlCoaching` (`PlayerHud.cs`)**: pure reader invoked only when the scenario's training header has `kind == "training"`:
  1. `GuidedFlight.State == NoLock && HasLink`: `"Lock lost -- press [G] STICK to steer or [T] TRACK new target"` (red).
  2. `GuidedFlight.State == Stick` and rolling 2 s `SmoothnessOf < 0.65`: `"Over-correcting -- return stick to neutral after turn"` (amber).
  3. `RequiresLock && Phase == Armed && LockState != Tracking`: `"Acquire TRACK [T] on target before firing"` (amber).
  4. `LockState == Tracking && TargetRange < MinRangeM`: `"Inside minimum range -- hold fire"` (red); `TopAttack && TargetRange < TopAttackMinRangeM`: `"Below top-attack range (150 m) -- missile will fly direct"` (amber).

---

## 7. Debrief Extensions (`FireControlDebrief` & `FireControlDebriefController`)

**Acceptance Spec:** [`mockups/fire-control-missile-training.svg`](mockups/fire-control-missile-training.svg) (`scripts/gen-fire-control-missile-training-mockup.py`).

1. **`FireControlDebrief` pure model (`FireControlDebrief.cs`)**:
   - Adds `FcFlight` record: `(int Index, double FiredAt, double ImpactAt, float RangeM, Entity InitialTarget, Entity FinalTarget, byte MissileFlags, float ArrivalDeg, float RecoveryS, float Smoothness, float HoldMrad, float WindowMarginS, Vector3 ImpactPos, GuidedTraceSample[] Trace)`.
   - Populates `Targets[i].Flights` alongside `Targets[i].Bursts` (a combined target can have both!).
   - Exposes scenario-check cues: `flow(n).debrief.flights`, `flow(n).debrief.flight(k).tof`, `.mode`, `.retargeted`, `.topAttack`, `.smoothness`, `.windowMargin`, `.recovery`.
2. **`F1` Overview (`M1`)**:
   - `RangeMap`: draws shaded `MinRangeM` and dashed `TopAttackMinRangeM` arcs from the weapon's `MissileDto`; draws `FcFlight.Trace` segments coloured by `GuidedFlightState` (`Seeker`, `Line`, `Stick`, `NoLock`) and pins `!` / `M` / `R`.
   - `TargetCard`: draws guidance mode pill, `TOF`, and armour face/penetration line when `Flights.Length > 0`.
   - `Timeline`: draws `[FiredAt .. ImpactAt]` multi-segment flight bars on the target lane (with dashed vertical connector when `InitialTarget != FinalTarget`).
3. **`F2` Target / Flight Detail (`M2`)**:
   - Automatically switches to the 4-section Missile Flight Inspector (`Arrival Aspect`, `Vertical Range-vs-Altitude Profile`, `Guidance/Stick Telemetry`, `Flights Table`) when the opened target has `Flights.Length > 0` (with a toggle chip `Flights | MG Bursts` if a target received both).
   - `Replay sight view` calls `TakeReplay(FiredAt - 1.0)`; `Replay missile view` calls `TakeReplay(FiredAt + 0.2, followRound: true)`.

---

## 8. Tracked Tasks & Feature-Test Scenarios (`CE-4830` .. `CE-4839`)

Every task has explicit unit/frame rails AND named **feature-test scenarios** (`checks.json` expect rows) that MUST pass `scripts/scenario-regression.sh <name>` in editor, parallel (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`), and split-cluster modes (`R-4277`).

| Tracker ID | Slice | Lane | Size | Needs | Scope | Success Conditions (Scenarios & Rails) |
|---|---|---|---|---|---|---|
| **`CE-4830`** | Programme | coordinator | `RW-H` | -- | **Programme umbrella**: Guided-missile fire-control training (`DESIGN_Fire_Control_Missile_Training.md`, `fire-control-missile-training.svg`, `R-4315`). | Closes when `CE-4831`..`CE-4839` are green. |
| **`CE-4831`** | **FCM-S1** | backend / behaviors | `RW-M` | -- | **Flight-aware `AimedShot` + `GuidedFlightTrace` + wire topic 251**: `FCM-3`, `FCM-4`, `FCM-5`, `FCM-6` (`AimedShot` stays open during missile flight, off-axis launch capture, retarget target update, terrain-miss `ImpactPos`, 32-sample `GuidedFlightTrace`, SACLOS `SampleTracking`, collateral `AreaEffect` `NoShoot` hit). | Unit rails `AimedShotMissileTests` (no 1.5 s premature miss; >16 s decimation; split wire round-trip; 0 B steady tick).<br>**Scenarios**:<br>- `fc-msl-flight-record`: TOW fired at tank 1200 m away (~4.3 s TOF) + 1 terrain miss -> **one** `AimedShot` per launch (`Outcome == Hit` with `ImpactAt - FiredAt > 4.0`, terrain miss records `ImpactPos`), `GuidedFlightTrace.Count >= 8`.<br>- `fc-msl-collateral-nofire`: missile warhead blast damages adjacent Neutral vehicle -> `NoShootHits == 1`. |
| **`CE-4832`** | **FCM-S2** | behaviors / backend | `RW-M` | `CE-4827` | **Stations, TKB launchers & multi-slot check-in pairing (`FCM-2`)**: TKB `123` (`HMMWV cabin RWS + ATGM`), `627` (`RWS ATGM Pod`), `628`..`630` (remote TOW / Javelin / Spike tripods), `652` (`RWS + ATGM Console`); `replicas.json` (`MC-V01`, `TS-V01`, `CLU-V01`, `CLU-V02`); `stations.json` (`cabin-fc-atgm`); `PK-1` generalized to `GuidedFlight` launchers (1..4 slots). | Unit rails `TkbMissileTrainingTests` + `DeployPairingMissileTests`.<br>**Scenarios**:<br>- `fc-msl-tripod-checkin`: foot trainee checks in at `desk-01` with `MC-V01` paired to two `621` Malyutka suitcases, fires slot 0, `SELECT`s slot 1, re-arms, fires slot 1.<br>- `fc-msl-cabin-checkin`: gunner checks in at `cabin-fc-atgm` (`123`), fires MG (slot 0), `SELECT`s ATGM pod (slot 1), arms, launches missile. |
| **`CE-4833`** | **FCM-S3** | behaviors | `RW-M` | `CE-4831`, `CE-4832` | **MCLOS & SACLOS measures (`FCM-7`, `FCM-8`, `FCM-9`, `FCM-10`, `FCM-13`)**: `FireControlRules` (`SmoothnessOf`, `HoldErrorOf`, `WindowMarginOf`), `MissilesPerKill`, `GuidanceHoldError`, `SteerSmoothness`, `LaunchWindowMargin`, extended `ProcedureOrder`, and `BurstDiscipline` exclusion for `FiresPerPress`. | Unit rails `FireControlMissileMeasuresTests` (each red-proved by mutation, 0 B steady tick).<br>**Scenarios**:<br>- `fc-msl-mclos-smooth`: two scripted MCLOS runs on `621` -- smooth turn (`SteerSmoothness > 0.85`, GO) vs sawtooth +/-0.8 oscillation (`SteerSmoothness < 0.55`, NO-GO).<br>- `fc-msl-saclos-window`: TOW at fleeting tank -- early launch hits with `LaunchWindowMargin > 1.0 s` (GO); late launch loses LOS behind wall with `LaunchWindowMargin < 0` and `GuidanceHoldError` penalizing the break (NO-GO). |
| **`CE-4834`** | **FCM-S4** | behaviors | `RW-M` | `CE-4831`, `CE-4832` | **LOBL, MITL Recovery & Ammo Economy measures (`FCM-11`, `FCM-12`)**: `EnvelopeAndLock`, `MidFlightRecovery`, `AmmoEconomy` (`IsAmmoOverkill` via `MunitionCostDto`). | Unit rails `MissileEnvelopeAndEconomyTests` (red-proved).<br>**Scenarios**:<br>- `fc-msl-lobl-envelope`: Javelin CLU (`629`) -- refused press at 50 m (`< 65 m`) penalizes `EnvelopeAndLock`; clean lock + launch at 900 m hits `Top` face (`ArrivalDeg > 45`, `EnvelopeAndLock == 1.0`).<br>- `fc-msl-mitl-retarget`: Spike-LR (`630`) launched at T1; T1 ducks behind building (`NoLock`); scripted operator switches `GUIDE = STICK` within `1.2 s`, locks T2 (`TRACK`), switches `GUIDE = SEEKER`, kills T2 -> `AimedShot.Retargeted == 1`, `MidFlightRecovery < 2.0 s`, GO.<br>- `fc-msl-ammo-economy`: Cabin `123` -- firing Spike at unarmoured pickup when MG is loaded drops `AmmoEconomy < 1.0`; engaging pickup with MG and tank with Spike scores `AmmoEconomy == 1.0`. |
| **`CE-4835`** | **FCM-S5** | ui | `RW-M` | `CE-4831`, `CE-4833`, `CE-4834` | **Self-Training Live HUD Bars & `FireControlCoaching` (`FCM-14`)**: `FireControlCoaching.Of` in `PlayerHud`, frame rails against mockup panels `M3` / `M4`, hidden automatically when `kind != "training"`. | `PlayerHudFrameRail` + `FireControlCoachingTests` (0 B steady draw).<br>**Scenarios**:<br>- `fc-msl-hud-coaching`: training run triggers MCLOS PIO hint and MITL `NoLock` hint on HUD (`hud` cue asserts text & indicator bars); rehearsal twin asserts zero coaching hints. |
| **`CE-4836`** | **FCM-S6** | ui | `RW-H` | `CE-4831`, `CE-4833`, `CE-4834` | **Debrief Extensions `M1` (`F1`) & `M2` (`F2`) in `FireControlDebriefController` (`FCM-15`, `FCM-16`)**: `FcFlight` model, 2D state-coloured trajectories + pins + min-range arcs on `RangeMap`, mode/TOF/armour on cards, `[FiredAt..ImpactAt]` timeline flight bars, 4-panel `F2` Flight Inspector, `Replay sight view` / `Replay missile view`, debrief scenario cues. | `FireControlDebriefTests` + `FireControlDebriefFrameRail` side-by-side check against `fire-control-missile-training.svg` (`R-4146`), 0 B steady `Draw`.<br>**Scenario**:<br>- `tr-fc-msl-debrief`: full station flow run through `FM-C5` / `FM-C6` opening debrief -> asserts `flow(1).debrief.flights`, `.flight(1).retargeted == true`, `.flight(1).topAttack`, and opens `F2` + missile-chase replay. |
| **`CE-4837`** | **FCM-S7** | behaviors | `RW-M` | `CE-4832`, `CE-4833` | **Level 4 Courses & Evaluation Macros (`FM-C1`, `FM-C2`, `FM-C3`)**: `training/areas.json` Level 4, `macros/evaluation/firecontrol-mclos` & `-saclos`, scenarios `fm-c1-mclos`, `fm-c2-saclos`, `fm-c3-check` in `scenarios/training/firecontrol/`. | Validator green; scripted GO and NO-GO runs pass `scripts/scenario-regression.sh` (`tr-fm-c1-go`, `tr-fm-c2-go`, `tr-fm-c3-qual`) at 1/4/8 threads + split cluster. |
| **`CE-4838`** | **FCM-S8** | behaviors | `RW-M` | `CE-4834`, `CE-4835`, `CE-4836`, `CE-4837` | **Level 5 Courses, Combined Qualification & `fc-missiles.json` Plan (`FM-C4`..`FM-C7`)**: `training/areas.json` Level 5, `training/plans/fc-missiles.json`, `macros/evaluation/firecontrol-lobl`, `-mitl`, `-combined`, scenarios `fm-c4-lobl`, `fm-c5-mitl-abort` (including civilian incursion safe-ground abort!), `fm-c6-combined`, `fm-c7-qual`. | Validator + plan unlock/proficiency rails green; scenarios `tr-fm-c4-go`, `tr-fm-c5-abort`, `tr-fm-c6-combined`, `tr-fm-c7-qual` pass `scripts/scenario-regression.sh` (editor + parallel + split). |
| **`CE-4839`** | **FCM-S9** | behaviors / coordinator | `RW-S` | `CE-4837`, `CE-4838` | **End-to-end progression & cooldown gate on `fc-missiles.json`**: proves Level 4 -> Level 5 unlock, rehearsal NO-GO 24 h cooldown + 2 retraining runs, and proficiency fade on `firecontrol` guided courses. | Scenario `tr-fc-msl-plan-progression` passes `scripts/scenario-regression.sh`. |
