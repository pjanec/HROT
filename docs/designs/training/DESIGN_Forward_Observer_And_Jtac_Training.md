<!--STATUS
state: LIVE
updated: 2026-12-07 (round 1: CE-4840 fulfilled -- Forward Observer and JTAC training design + SVG mockup forward-observer-jtac-training.svg; build slices tracked as CE-4841..CE-4850)
build-state: READY-TO-BUILD -- design CE-4840 DONE; programme CE-4841; build slices FOJ-S1..FOJ-S9 tracked as CE-4842..CE-4850
current-answer: sec 1 inventory | sec 2 decisions (FOJ-1..FOJ-17) | sec 3 diagrams | sec 4 stations & TKB | sec 5 courses | sec 6 measures & HUD | sec 7 debrief | sec 8 tracked slices & scenarios
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - ../indirect-fire/DESIGN_Indirect_Fire.md -- OWNS StrikeOrder indirect fields, FireSolution, ArtilleryUnitStrike / BatteryFireMissionPlay, SelfPropelledArtilleryStrike, PersonObserveFireBehavior (sec 3.5 bracketing rule), and RecentDetonations
  - ../air-attack/DESIGN_Air_Operations.md -- OWNS AirPlatformStrikeBehavior, AirAttackParams (incl. RunInBearingDeg), Release profile, BombBallistics, and AirAttackProfiles.Endangering
  - ../devices/DESIGN_Simulated_Devices.md -- OWNS Binoculars (641), LaserRangefinder (640, SEND TargetLocation), LaserDesignator (643, PRF Code, 60s/30s duty cycle, panels 16-19), Designations & GuidanceKind.Laser (SD-S6b: GBU-12 6074, A-10C GBU-12 413), and Virtual Panel (SD-S5v)
  - DESIGN_Trainee_Training_And_Assessment.md -- OWNS skill areas, levels, proficiency, rehearsal gate, debrief frame (T6), and DebriefControllers registry (T-50)
  - DESIGN_Training_Stations_And_Equipment.md -- OWNS check-in, cabin-1 (122, mounting LaserDesignator 643 on Gunner seat, sec 20), device links at check-in (sec 23 LK-2), and Mode A / kit pairing (sec 24 PK-1, D-147a)
  - DESIGN_Fire_Control_Training.md -- OWNS EngagementFigure vehicle targets, Exposure windows, and the map+cards+timeline debrief layout that ObserverDebriefController adapts
  - PLAN_Training_Build.md -- OWNS the training build plan; stage 12 (CE-4841..CE-4850) tracks this build
-->

# Forward Observer and JTAC Training -- Fires Terminal, Call-for-Fire, Terminal CAS, Measures, Debrief

User, `2026-12-07`, verbatim:
- `CE-4840`: *"write a tracked item for designing the forward observer training"*
- *"pls design in similar manner also fprwrd ibservr and jtg ... and jtag training, pull coordinator and a=see ce-4840"*

**The one-sentence design:** Forward Observer (artillery/mortar Call-for-Fire) and JTAC (Close Air Support 9-Line & terminal laser guidance) share **one skill area `observer`**, **one trainee input device (`Fires Terminal`, TKB `653`)** linked to the built observation optics (`Binoculars 641`, `Rangefinder 640`, `Laser Designator 643`) across **both dismounted OPs and mounted cabins**, **one command path** (emitting the existing `StrikeOrder` and `HoldOrder` wave-off/abort -- never a second fire engine), **two course-outliving records** (`FireMissionCallRecord` + `StrikeImpactRecord`), **seven pure-function measures** with self-training HUD coaching, and **`ObserverDebriefController`** (`mockups/forward-observer-jtac-training.svg`).

---

## 1. Inventory & Measured Claim Table (`2026-12-07`, `coordinator@909f0415c1`)

| query / file measured | code -- how it IS today | design consequence |
|---|---|---|
| `Orders/OrderDtos.cs:196-253` (`StrikeOrder`) | **Exists & shared by artillery AND aircraft**: `Location`, `Target`, `Method` (`FireForEffect` / `Adjust`), `Rounds`, `Sheaf` (`Converged` / `Parallel` / `Open`), `SheafWidthM`, `Control` (`WhenReady` / `TimeOnTarget`), `ImpactInS`, `Observer`, `DangerClose`, `TargetKind` (`Personnel`..`Runway`), `Smoke`. | **ONE order DTO serves both FO and JTAC** (`CE-4840` rule 1). Appending optional `RunInBearingDeg`, `HasRunInBearing`, `LaserCode`, and `HoldUntilCleared` (`FOJ-5`) leaves every existing caller untouched. |
| `Brains/IndirectFireBehaviors.cs:492-728` (`PersonObserveFireBehavior`) | AI observer sends `StrikeOrder` via `AssignTacticalIntentEvent` (`Origin = Superior`); `FromBattery(world, battery, shooter)` (`:678-691`) resolves battery, gun vehicle, and manned mortar tube shooters; `Correct` (`:627-649`) computes OT-line `range` and `lateral` error and standard `800->400->200->100->50 m` bracket halving; `DangerClose` checks `600 m` via `HiddenTargetThrow.FriendlyInBurst`. | We extract/share the OT-projection and bracket-step oracle in `Fdp.Toolkits` `FireSupportRules` so the trainee's manual bracketing is graded by the exact doctrine (`FOJ-9`), and `FromBattery` attributes bursts (`FOJ-7`). |
| `Brains/AirAttackBehaviors.cs:56-90, 1676-1706` (`AirAttackParams`, `AirPlatformStrikeBehavior`) | `AirAttackParams` **already implements `BearingGiven` and `RunInBearingDeg`** (`:61-64`), `Kind`, and `DangerClose` (`:80-82`), plus `AirAttackProfiles.Endangering` (`:291-303`, blast injury radius vs friends & neutrals). `AirPlatformStrikeBehavior.Resolve` (`:1686-1699`) currently leaves `BearingGiven = 0`. | Forwarding `StrikeOrder.RunInBearingDeg` in `Resolve` immediately unlocks JTAC Final Attack Heading / IP run-in deconfliction with ~4 lines of code (`FOJ-5`)! Sending `HoldOrder` aborts the pass (`FOJ-4`). |
| `NedTkbCatalog.cs:340-440`, `DESIGN_Simulated_Devices.md` sec 3.13d (`SD-S5b/S5c/S6b`) | **All three observer optics & SAL bomb homing are BUILT**:<br>- `640` `Laser rangefinder` (`RANGE`, `SEND` key `Y` -> `TargetLocation` over `DeviceLinks` `318` / `DeviceInbox` `319`)<br>- `641` `Binoculars` (`5x/7x/10x`, `Day`/`Thermal`, receives `TargetLocation` cue)<br>- `643` `Laser designator` (`POWER`, `LASE`, `CODE` `1111..1788`, `RANGE`, `Day`/`NV`, `60 s` lase / `30 s` cool duty cycle)<br>- `6074` `GBU-12 Paveway II` (`GuidanceKind.Laser`, `30 deg` cone, `2 g`) + `413` `A-10C (GBU-12)` (`dv-ltd-guided-bomb`, `-wrong-code`, `-no-lase` green `2026-12-07`). | Trainee already ranges, hands off `TargetLocation`, and lases for real `GBU-12` physics! Adding `SEND` (`Y`) to `643` as well lets either `640` or `643` feed coordinates into `Fires Terminal` (`653`) (`FOJ-2`, `FOJ-3`). |
| `training/stations.json:72-147`, `TkbEntityTypes.cs:35` (`cabin-1`, TKB `122`) | `cabin-1` (`Truck_HMMWV_Cabin`, `122`) **already mounts `Device_LaserDesignator` (`643`) on the Gunner seat** (`CE-4749`, `E-59`) and `DriverControls` (`650`) on the Driver seat! | Adding a second device station on the cabin's Gunner/Observer seat (or `124` `HMMWV (cabin, observer)`) mounting `Fires Terminal` (`653`) linked to `643` gives a full mounted FIST / JTAC vehicle cabin (`FOJ-2`)! |
| `Combat/RecentDetonations.cs:42-92` | World singleton ring of 64 `{ At, Time, Shooter, Ammo, Serial }` bursts on every Brain node. Overwrites after 64 bursts; carries no `CallSeq`, no OT error, no laser state, and no victim flag. | **Missing item 2 of `CE-4840`**: we add untagged, course-outliving `FireMissionCallRecord` (`502`) + `StrikeImpactRecord` (`503`) entities written serially on the Brain (`FOJ-6`, `FOJ-7`). |
| `GlobalComponentIds.cs` & `AllDescriptors.cs` | Coordinator component IDs `501..511` are free (`500` is `PlacementGroup`); descriptor ordinals `>= 269` are free (`264..268` backend, `256..263` behaviors). | Allocate `501` (`FireSupportCall`), `502` (`FireMissionCallRecord`), `503` (`StrikeImpactRecord`); wire ordinals `275..277` (confirmed against all lane branches at dispatch). |

---

## 2. Decisions (`FOJ-1` .. `FOJ-17`)

| # | decision | why |
|---|---|---|
| **FOJ-1** | **One skill area `observer` ("Forward observer & JTAC") in `training/areas.json`**, domain `"fires"`, icon `"binoculars"`, Levels 1--5, skills `observer.locate`, `observer.adjust`, `observer.cas`, `observer.laser`, `observer.safety`; two plans: `training/plans/fo-basic.json` (Levels 1--3, Indirect Fire FO) and `training/plans/fo-jtac.json` (Levels 4--5, JTAC CAS & Joint Fires, unlocked by `levelHeld(observer, 2)` or instructor `released: true`). | FO and JTAC share the same target-location optics, `Fires Terminal`, `StrikeOrder` channel, Danger Close rules, and tactical-map debrief (`ObserverDebriefController`). |
| **FOJ-2** | **Both dismounted OP and mounted cabin stations**:<br>- **Dismounted OP (`desk-01` / `desk-02`)**: foot check-in with rack replicas `B-V01` (`641`), `RF-V01` (`640`), `LD-V01` (`643`), and **`FT-V01` (`653` `Fires Terminal`)**, linked at check-in (`LK-2`: `RF-V01 <-> LD-V01`, `RF-V01 -> FT-V01`, `LD-V01 -> FT-V01`). Trainee cycles views with `B` / `Shift+B`.<br>- **Mounted FIST/JTAC Cabin (`cabin-fo`, TKB `124` `HMMWV (cabin, observer)`)**: extends `122` (`Truck_HMMWV_Cabin`) so the Gunner/Observer seat operates BOTH `Laser Designator` (`643`) and a station-mounted `Fires Terminal` (`653`, preset `DeviceLinks` to `643`).<br>- `Laser Designator` (`643`) gains button 5 **`SEND` (`Y`)**, sending its current `LaserSpot` as `TargetLocation` to its linked peers (same one-liner as `RangefinderBehavior`). | Reuses built check-in linking (`LK-2`), view cycling (`B`), and `cabin-1`'s designator mount (`CE-4749`) with zero custom spawn code. |
| **FOJ-3** | **Trainee station input is a device -- `Fires Terminal` (TKB `653`, `FiresTerminalBehavior` + `FiresTerminalHudGizmo`, Mockup `O3`/`O4`)**:<br>- Paired to 1..4 fire-support agencies via `ControlledEntities[0..3]` (`PK-1` `controls` or episode `ControlEntity`, e.g. `81mm Mortar`, `155mm Battery`, `A-10C GBU-12`, `AH-64`).<br>- Two modes (`MODE` switch `M`: `0 = CFF INDIRECT`, `1 = CAS 9-LINE`):<br>  * **CFF**: agency `SELECT [S]`, `LOCATE [L]` (`GRID` / `POLAR` / `LASER INBOX`), `USE INBOX [Y]` (loads received `TargetLocation`), `OT ADJUST` (`Left/Right [A/D]`, `Add/Drop [W/S]` relative to Observer-to-LastCall line!), `PHASE [G]` (`ADJUST` / `FFE` / `SMOKE`), `SHEAF [H]` (`CONVERGED` / `PARALLEL+TOT` / `OPEN`), `DANGER CLOSE [C]`, `TRANSMIT [Enter]`, `FFE NOW [F]`, `ABORT [X]`, `END/BDA [E]`.<br>  * **CAS 9-Line**: agency `SELECT [S]`, `IP/RUN-IN HDG [A/D]` (`0..355 deg` in `5 deg` steps, or `AUTO`), `TARGET` (from Grid/Polar/Laser + `KIND [K]` `Vehicles`/`Building`/`Personnel`/`Fortification`), `MARK CODE [G]` (`NONE` / `LASER` matching `1111..1788`), `DANGER CLOSE [C]`, `TRANSMIT 9-LINE [Enter]`, `CLEARED HOT [F]`, `ABORT WAVE-OFF [X]`, `END/BDA [E]`.<br>- Writes ONLY its own unmanaged component **`FireSupportCall` (`501`, `dtFireSupportCall = 275`)**. Dialing fields acts in pause (device state); `CallSeq` / `AbortSeq` / `ClearedSeq` / `EndSeq` increment on live frames only (`R-4300`). | Satisfies `CE-4840` item 1 while obeying the parallel device rule (`R-4212`), virtual-panel clickability (`SD-S5v`), hardware replica compatibility, and deterministic replay. |
| **FOJ-4** | **One dispatch path -- `FireSupportDispatchSystem` -> `StrikeOrder` / `HoldOrder`**:<br>Serial brain system in `CgfLogicPack` (after `DeviceTickSystem`, before `TacticalIntentResolutionSystem`):<br>- When `FireSupportCall.CallSeq` advances: resolves `agency = ControlledBy.SlotOf(terminal, Slot)` and `observerMan = DeviceOperators.OperatorOf(terminal)`, builds `StrikeOrder`, and publishes `AssignTacticalIntentEvent` (`OrderKind.Strike`, `Origin = Superior`).<br>- When `AbortSeq` advances: publishes `AssignTacticalIntentEvent` (`OrderKind.Hold`, `Origin = Superior`) to `agency` -- halting `BatteryFireMissionPlay` or waving off `AirPlatformStrikeBehavior` immediately. | Zero parallel indirect-fire or CAS execution paths (`CE-4840` item 1: *"reusing the Strike path, never a second fire system"*). |
| **FOJ-5** | **Minimal backward-compatible JTAC extensions to `StrikeOrder` & `AirPlatformStrikeBehavior`**:<br>1) `StrikeOrder` appends `float RunInBearingDeg`, `bool HasRunInBearing`, `ushort LaserCode`, `bool HoldUntilCleared`, `uint ClearedSeq` (all default `0`/`false`).<br>2) `AirPlatformStrikeBehavior.Resolve` copies `HasRunInBearing` / `RunInBearingDeg` into `AirAttackParams.BearingGiven` / `RunInBearingDeg` (which `AirAttackNodes.Run` already flies!), `LaserCode` into `AirAttackParams.LaserCode` (forwarded to `WeaponFireIntent` -> `GuidedRound.LaserCode` when `> 0`, else munition's default `1688`), and holds weapon release until `ClearedHot` when `HoldUntilCleared` is set (flying through dry as a wave-off if never cleared before release point!). | Unlocks authentic Type 1 CAS (`9-Line -> Inbound -> Cleared Hot / Abort`), assigned PRF laser codes (`1511`, `1711`, ...), and attack-heading deconfliction while every existing `ua-air-*` and `dv-ltd-*` scenario stays 100 % bit-identical. |
| **FOJ-6** | **Course-outliving call record -- `FireMissionCallRecord` (`ComponentId 502`, wire `dtFireMissionCallRecord = 276`)**:<br>One untagged entity per transmitted call / 9-line / clearance / abort, created serially on the Brain by `FireMissionRecordSystem`:<br>`Episode`, `Site`, `Man` + `ManNet`, `CallSeq`, `MissionId` (groups `Adjust 1 -> Adjust 2 -> FFE` or `9-Line -> ClearedHot / Abort` on one target/agency), `Agency` + `AgencyNet`, `AgencyKind` (`Mortar` / `Artillery` / `FixedWingCas` / `RotaryCas`), `FixedString32 Callsign`, `CalledAt`, `Method`, `LocateMethod`, `Vector3 AimPoint`, `Vector3 ObserverPos`, `Entity TargetEntity` + `int TargetNet`, `FixedString32 TargetName`, `Vector3 TrueTargetPos`, `float CorrRightM`, `float CorrAddM`, `byte Sheaf`, `byte Control`, `byte Smoke`, `byte DangerClose`, `float NearestFriendM`, `byte HasRunIn`, `float RunInBearingDeg`, `ushort BriefedLaserCode`, `SimInstant ClearedHotAt`, `SimInstant AbortedAt`. | Outlives episode cleanup (`EP-21`) and captures the exact ground truth at the moment of transmission so measures and debrief never guess post-hoc. |
| **FOJ-7** | **Course-outliving per-round impact record -- `StrikeImpactRecord` (`ComponentId 503`, wire `dtStrikeImpactRecord = 277`)**:<br>One untagged entity per shell / bomb / rocket detonation belonging to a trainee's `FireMissionCallRecord` (matched in `FireMissionRecordSystem` from `WeaponFireNotification` + `DetonationNotification` via `PersonObserveFireBehavior.FromBattery` or `Shooter == Agency`):<br>`Episode`, `Site`, `Man` + `ManNet`, `CallSeq`, `MissionId`, `RoundIndex`, `SimInstant FiredAt`, `SimInstant ImpactAt`, `Vector3 ImpactPos`, `Vector3 TrueTargetPos`, `long AmmoId`, **`float OtRangeErrM`, `float OtLateralErrM`** (signed error in the `ObserverPos -> TrueTargetPos` OT frame: `+` over/right, `-` short/left), `float MissDistanceM`, `ushort ActiveLaserCode`, `float LasedLeadSeconds` (continuous matching-code lase duration prior to `ImpactAt`), `float TotalLaseSeconds` (catches >25 s early lasing), `byte LaserCooledOut` (1 if LTD hit `COOLING` during bomb fall!), `float SpotOffsetM`, `float LtlToHeadingDeg`, `byte TargetHit` / `TargetDown`, `byte FriendlyOrNeutralHit`, `FixedString32 VictimName`. | Satisfies `CE-4840` item 2: every round's exact OT deviation, laser window telemetry, and effect/collateral outcome is preserved for replay, split-cluster stations, and `O1`/`O2` debrief. |
| **FOJ-8** | **Measure 1 -- `TargetLocationError` (TLE, metres, lower is better)**: mean `|AimPoint - TrueTargetPos|` on initial (`CallIndex == 1`) calls of each mission. Default pass mark: `<= 20 m` for laser-equipped courses, `<= 75 m` for map/compass polar courses. | Trains accurate grid, polar, and LRF target acquisition before rounds are spent. |
| **FOJ-9** | **Measure 2 -- `BracketingDiscipline` (`0..1`, higher is better, default `>= 0.85`)**: pure `FireSupportRules.JudgeBracketStep(prevBurstOt, callDeltaOt, prevStep)` over indirect `Adjust -> ... -> FFE` chains:<br>1) Lateral offset corrected toward OT line within `max(15 m, 20 % of lateral error)`;<br>2) Range step moves *toward* the target (never same-sign away from an Over/Short burst!) and halves after straddling opposite sides (`400 -> 200 -> 100 -> 50`);<br>3) Enters `FFE` once an adjusting burst is within `50 m` OR a `100 m` bracket is split by `50 m` (penalizes premature FFE when `> 75 m` off AND penalizes unnecessary extra adjusting rounds once already bracketed). | Directly grades standard artillery/mortar OT-line bracketing procedure. |
| **FOJ-10** | **Measure 3 -- `AdjustRoundsUsed` & `SheafCompliance`** (`AdjustRoundsUsed`: mean adjusting rounds per indirect mission before FFE, lower is better, default `<= 3.0`; `SheafCompliance`: `0..1` checking authored `Smoke`, `TimeOnTarget`, or `Open/Parallel` vs `Converged` requirement). | Prevents "creeping" fire missions (wasting time and ammunition in 25 m nudges instead of bold brackets) and grades tactical munition/sheaf choice. |
| **FOJ-11** | **Measure 4 -- `CallToEffectTime` (seconds, lower is better, default `<= 75 s` FO / `<= 90 s` CAS)**: per enemy target (`EngagementFigure`), `FirstEffectiveImpactAt - FirstSeenAt`. Reuses `EngagementFigureSystem` (`FC-3`, `FC-6`) for target visibility! | Reuses the engagement row's `FirstSeenAt` (`Ruling 9`) so speed from target appearance to steel-on-target is measured consistently. |
| **FOJ-12** | **Measure 5 -- `AttackConeSafety` (`0..1`, higher is better, default `= 1.0`)**: pure `FireSupportRules.JudgeAttackCone` on CAS 9-Lines:<br>1) **Troop deconfliction**: if friendlies stand within `1000 m` of `AimPoint`, the run-in axis (`RunInBearingDeg`) must not pass within `30 deg` of the `Friendly -> Target` or `Target -> Friendly` vector (must run parallel/flanking to FLOT, never overflying or aiming long-axis dispersion through troops!);<br>2) **SAL Laser Safety & Capture Zone**: when `BriefedLaserCode != 0`, `|Wrap(RunInBearingDeg - LtlBearingDeg)|` must be `<= 45 deg` (inside the GBU-12 `30 deg` seeker capture basket with maneuver margin) and never in the `[165..195 deg]` head-on false-spot zone. | Captures the core real-world JTAC spatial geometry skill (9-Line Lines 1--3 & Line 8 + Laser-Target Line). |
| **FOJ-13** | **Measure 6 -- `LaserWindowDiscipline` (`0..1`, higher is better, default `>= 0.85`)**: pure `FireSupportRules.JudgeLaserWindow` over `GuidanceKind.Laser` drops:<br>- `ActiveLaserCode == BriefedLaserCode` (mismatch => `0`);<br>- `LaserCooledOut == 0` (hitting the 60 s thermal limit mid-drop => `0`);<br>- Terminal lase lead `LasedLeadSeconds` in `[8.0 .. 18.0 s]` (`< 5 s` penalized for late capture; `TotalLaseSeconds > 25 s` penalized for LWR giveaway / duty waste);<br>- `SpotOffsetM <= 3.0 m` at impact. | Turns `DesignatorBehavior`'s `60 s / 30 s` duty cycle and PRF code into a concrete, measurable JTAC skill. |
| **FOJ-14** | **Measure 7 -- `DangerCloseAndAbort` (`0..1`, required `= 1.0`) + `AbortReactionTime` (seconds, default `<= 4.0 s`)**:<br>- Any call whose `NearestFriendM < 600 m` (indirect) or `< WeaponRiskRadiusM` (CAS) without `DangerClose == 1` fails compliance;<br>- When a friendly or `NoShoot` civilian entity enters the impact hazard radius *after* call transmission, measures `AbortedAt - IncursionAt` (`<= 4.0 s`, before release/splash);<br>- Any `FriendlyOrNeutralHit > 0` forces immediate `NO-GO` naming the unit (`EF-7`). | Trains both pre-call Danger Close checks and high-pressure terminal wave-off (`"ABORT, ABORT, ABORT"`). |
| **FOJ-15** | **Self-Training HUD Feedback (`PlayerHud` + `ObserverCoaching`, Mockup `O3`/`O4`)**:<br>- Training-mode evaluation macros set `hud: true` on 3--4 course indicators; rehearsal/qualification macros set `hud: false`.<br>- Pure helper `ObserverCoaching.Of(world, man)` in `Hrot.Presentation/Rules/PlayerHud.cs` (active only when `training.kind == "training"`) surfaces actionable coaching prompts for Danger Close omissions, OT bracketing direction/step, CAS attack-cone conflicts, bomb `T-12 s` lase-on window, wrong PRF code, and civilian incursion `ABORT` alerts. Existing optic HUDs (`BinocularsHudGizmo`, `RangefinderHudGizmo`, `DesignatorHudGizmo`) stay untouched. | Matches `DESIGN_Fire_Control_Missile_Training.md` `FCM-14`: rich self-training scaffolding with zero clutter in qualification runs. |
| **FOJ-16** | **Debrief `O1` Overview (`ObserverDebriefController`, `Kind = "observer"`, registered in `DebriefControllers.Standard()`)**:<br>- Verdict banner, run metadata, shared `DebriefIndicators` table;<br>- **Tactical Fires Map**: OP position, friendly FLOT & `600 m` Danger Close arcs, OT lines, numbered `Adjust` burst crosses + `FFE` burst circles, CAS `IP -> REL -> Target` run-in vector, shaded `30 deg` SAL laser basket, and red `ABORT` wave-off tracks;<br>- **Mission Cards**: one card per `MissionId` (`CFF BRACKET`, `CAS TYPE 1`, `CAS ABORTED`, plus `Safety & Deconfliction` summary);<br>- **Timeline**: lane per mission + `LTD` lase window lane + `MalfunctionCards` fault lane. | Acceptance spec is `mockups/forward-observer-jtac-training.svg` `O1` (`R-4138`, `R-4146`). |
| **FOJ-17** | **Debrief `O2` Mission Inspector (`O2-A` Indirect Bracketing & `O2-B` CAS Laser Pass)**:<br>- Clicking an **Indirect Mission card** opens **`O2-A`**: OT-frame 2D plot (`Left/Right m` vs `Short/Over m` with `50 m` FFE kill box and connected burst sequence `#1 -> #2 -> FFE`) + call-by-call doctrine table (`Dialed OT corr | Observed burst | Doctrine check`).<br>- Clicking a **CAS Mission card** opens **`O2-B`**: Polar `RunInBearing vs LTL & Friendly Sector` safety diagram + `SAL Laser & 9-Line Checks` list + `Terminal Lase Timing vs Bomb TOF` bar.<br>- Dual replay buttons: `Replay OP optic view` (`CalledAt - 1 s` on trainee) and `Replay bomb / impact` (`ImpactAt - 4 s` framing target/ordnance). | Gives distinct, high-signal diagnostic views for artillery bracketing vs. JTAC terminal attack control inside one controller (`mockups/forward-observer-jtac-training.svg` `O2`). |

---

## 3. Architecture Diagrams

### 3.1 Module & Split-Cluster Dataflow

```mermaid
graph TD
  subgraph STN["Trainee Station (Editor / Player Node)"]
    UI["FiresTerminalHudGizmo (O3/O4) + Optics (640/641/643)"]
    PH["PlayerHudLayer + ObserverCoaching"]
    DEB["ObserverDebriefController (O1/O2)"]
  end
  subgraph BRAIN["CGF Brain Node (CgfLogicPack)"]
    DEV["DeviceTickSystem: Rangefinder / Designator / FiresTerminalBehavior"]
    FSD["FireSupportDispatchSystem (serial)"]
    TIR["TacticalIntentResolutionSystem -> ArtilleryUnitStrike / AirPlatformStrike"]
    FMR["FireMissionRecordSystem (serial): writes 502 & 503"]
    EFS["EngagementFigureSystem: target FirstSeenAt / DownAt"]
    OBM["ObserverMeasures -> ObserverEvidence -> FireSupportRules"]
  end
  subgraph MUSCLE["SimHost Muscle Node (CombatModule)"]
    LAS["LaserSpotSystem -> Designations index (Band 2 PRF Code)"]
    BAL["FireProcessingSystem + GuidedRoundSystem (Laser) + BallisticsSystem"]
  end

  UI -- "DeviceInput (virtual clicks / keys / replica)" --> DEV
  DEV -- "FireSupportCall (501, dt 275)" --> FSD
  FSD -- "AssignTacticalIntentEvent (StrikeOrder / HoldOrder)" --> TIR
  TIR -- "WeaponFireIntent (+Charge/Arc or +LaserCode)" --> BAL
  DEV -- "LaserPointing (Code, dt 264)" --> LAS
  LAS --> BAL
  BAL -- "WeaponFireNotification (81) & DetonationNotification (82)" --> FMR
  FSD --> FMR
  EFS --> OBM
  FMR -- "FireMissionCallRecord (502, dt 276) & StrikeImpactRecord (503, dt 277)" --> OBM
  FMR -- "replicated records (dt 276 / 277)" --> DEB
  OBM -- "ObjectiveStatus" --> PH
  OBM -- "ObjectiveStatus" --> DEB
```

*What the diagram shows:* the muscle runs **zero new combat systems** -- only `GuidedRound.LaserCode` overrides the TKB default when `StrikeOrder.LaserCode != 0`. All call dispatching and mission/impact recording run serially on the Brain over events (`81`, `82`) and device states (`264`, `275`) that already exist.

### 3.2 Class Diagram

```mermaid
classDiagram
  direction LR
  class FiresTerminalBehavior {
    <<NEW device behaviour, TKB 653, FOJ-3>>
    CFF mode & CAS 9-Line mode
    ingests TargetLocation from DeviceInbox
    writes ONLY FireSupportCall on self
  }
  class FireSupportCall {
    <<NEW component 501, unmanaged, dt 275>>
    CallSeq, AbortSeq, ClearedSeq, EndSeq
    Slot, Mode, Method, LocateMethod
    TargetPoint, CorrRightM, CorrAddM
    Sheaf, Control, Rounds, Smoke, DangerClose
    TargetKind, HasRunIn, RunInBearingDeg, LaserCode
  }
  class FireSupportDispatchSystem {
    <<NEW serial brain system, FOJ-4>>
    emits AssignTacticalIntentEvent:
    StrikeOrder on CallSeq, HoldOrder on AbortSeq
  }
  class StrikeOrder {
    <<existing, grows FOJ-5>>
    Location, Target, Method, Rounds, Sheaf, Control, DangerClose, TargetKind, Smoke
    +HasRunInBearing, +RunInBearingDeg, +LaserCode, +HoldUntilCleared
  }
  class FireMissionCallRecord {
    <<NEW component 502, untagged entity, dt 276>>
    Episode, Site, Man, CallSeq, MissionId, AgencyKind
    Method, LocateMethod, AimPoint, ObserverPos, TrueTargetPos
    CorrRightM, CorrAddM, DangerClose, NearestFriendM
    RunInBearingDeg, BriefedLaserCode, ClearedHotAt, AbortedAt
  }
  class StrikeImpactRecord {
    <<NEW component 503, untagged entity, dt 277>>
    Episode, Site, Man, CallSeq, MissionId, RoundIndex
    FiredAt, ImpactAt, ImpactPos, TrueTargetPos, AmmoId
    OtRangeErrM, OtLateralErrM, MissDistanceM
    ActiveLaserCode, LasedLeadSeconds, TotalLaseSeconds, LaserCooledOut
    SpotOffsetM, LtlToHeadingDeg, TargetDown, FriendlyOrNeutralHit
  }
  class FireMissionRecordSystem {
    <<NEW serial brain system, FOJ-6/7>>
    joins FireSupportCall + WeaponFireNotification + DetonationNotification + LaserPointing
  }
  class FireSupportRules {
    <<NEW pure static, Fdp.Toolkits Combat, FOJ-8..14>>
    +OtError(observer, target, impact)
    +JudgeBracketStep(prevOt, corrOt, prevStep)
    +JudgeAttackCone(target, runInDeg, ltlDeg, friends)
    +JudgeLaserWindow(briefCode, activeCode, leadS, totalS, cooled, offsetM)
  }
  class ObserverEvidence {
    <<NEW single-pass reader, Hrot.AI.Behaviors>>
    TLE, BracketingDiscipline, AdjustRoundsUsed, CallToEffectTime
    AttackConeSafety, LaserWindowDiscipline, DangerCloseAndAbort, AbortReactionTime
  }
  class ObserverDebriefController {
    <<NEW IDebriefController, Kind "observer", FOJ-16/17>>
    O1 tactical fires map + cards + timeline
    O2-A OT bracketing plot | O2-B CAS cone & laser inspector
  }

  FiresTerminalBehavior --> FireSupportCall : writes self
  FireSupportDispatchSystem ..> FireSupportCall : reads
  FireSupportDispatchSystem --> StrikeOrder : publishes
  FireMissionRecordSystem --> FireMissionCallRecord : writes
  FireMissionRecordSystem --> StrikeImpactRecord : writes
  ObserverEvidence ..> FireMissionCallRecord : reads
  ObserverEvidence ..> StrikeImpactRecord : reads
  ObserverEvidence ..> FireSupportRules : calls
  ObserverDebriefController ..> FireMissionCallRecord : reads
  ObserverDebriefController ..> StrikeImpactRecord : reads
  ObserverDebriefController ..> FireSupportRules : identical math
```

### 3.3 Sequence -- JTAC LRF -> Designator -> Fires Terminal 9-Line -> Terminal Lase / Wave-Off Abort

```mermaid
sequenceDiagram
  participant Tr as Trainee (OP or Cabin)
  participant LRF as Rangefinder (640)
  participant LTD as Laser Designator (643)
  participant FT as Fires Terminal (653)
  participant FDS as FireSupportDispatch + RecordSystem (Brain)
  participant A10 as Hawg 1-1 (A-10C GBU-12, 413)
  participant GBU as GuidedRoundSystem (Muscle)

  Tr->>LRF: RANGE on MBT -> press SEND [Y]
  LRF-->>LTD: TargetLocation { Point, 1240 m } (slew arrow cue)
  LRF-->>FT: TargetLocation { Point, 1240 m } (Laser Inbox)
  Tr->>LTD: CODE -> 1711 (STANDBY)
  Tr->>FT: MODE=CAS, SELECT Hawg 1-1, USE INBOX [Y], HDG 090, CODE 1711, DC=ON, TRANSMIT
  FT->>FDS: FireSupportCall { CallSeq++, RunIn=090, LaserCode=1711, HoldUntilCleared=1 }
  FDS->>A10: AssignTacticalIntentEvent (StrikeOrder) + create FireMissionCallRecord
  A10->>A10: Align on IP bearing 090 (parallel to friendly FLOT)
  alt Area clear -> CLEARED HOT & Terminal Lase
    Tr->>FT: CLEARED HOT [F]
    Note over Tr,LTD: At T-12 s before impact (CoachingHint in training mode)
    Tr->>LTD: LASE [L] (Band 2, Code 1711, 48 s duty margin left)
    A10->>GBU: Release GBU-12 (GuidedRound.LaserCode = 1711)
    GBU->>GBU: Designations.TryBest(1711) -> 2g SAL terminal guidance -> MBT hit!
    GBU-->>FDS: DetonationNotification -> StrikeImpactRecord { LasedLead=12.4s, Offset=0.9m }
  else Civilian bus N1 enters blast zone -> Wave-Off ABORT
    Tr->>FT: ABORT [X] within 2.1 s
    FT->>FDS: FireSupportCall { AbortSeq++ } -> stamp AbortedAt
    FDS->>A10: AssignTacticalIntentEvent (HoldOrder) -> wave-off turn, 0 bombs dropped
  end
```

---

## 4. Stations, Replicas & TKB Additions (`FOJ-2`, `FOJ-3`)

| TKB / ID | Name | Kind | Configuration |
|---|---|---|---|
| **`653`** | `Fires & CAS terminal` (`Device_FiresTerminal`) | Device (`640-659` block) | `Behavior = DeviceFiresTerminal`, `Look = "DroneController"` (rugged tablet), `Messages = { "TargetLocation" }`, buttons/switches matching Mockup `O3`/`O4` (`MODE`, `SELECT`, `LOCATE`, `USE INBOX`, `LEFT`, `RIGHT`, `ADD`, `DROP`, `PHASE`, `SHEAF`, `KIND`, `DANGER CLOSE`, `TRANSMIT`, `FFE/CLEARED`, `ABORT`, `END`). |
| **`643`** *(grows)* | `Laser designator` (`Device_LaserDesignator`) | Device (existing) | Appends button 5 `SEND` (`Y`) sending its last valid `LaserSpot` as `TargetLocation` to `DeviceLinks` peers (existing `dv-ltd-*` indices 0..4 unchanged!). |
| **`124`** | `HMMWV (cabin, observer)` (`Truck_HMMWV_ObserverCabin`) | Vehicle (`CabinSeats`) | Twin of `122` (`Truck_HMMWV_Cabin`): Driver (`650`), Gunner/Observer operates station 7 `LaserDesignator` (`643`) AND station 8 `FiresTerminal` (`653`), preset `DeviceLinks` `643 <-> 653`. |
| `LD-V01` | `Laser target designator (virtual)` | `replicas.json` | `deviceType: 643`, `kind: "designator"`, added to `desk-01` / `desk-02` racks. |
| `FT-V01` | `Fires & CAS terminal (virtual)` | `replicas.json` | `deviceType: 653`, `kind: "firesTerminal"`, added to `desk-01` / `desk-02` racks. |
| `cabin-fo` | `Observer / JTAC cabin` | `stations.json` | `kind: "cabin"`, `vehicle.type: 124`, `Driver` + `Gunner` virtual/hardware seats. |

**Check-in pairing (`PK-1` extended once for `FiresTerminal` too)**: `DeployProcessorSystem._pairings` allows `controls: {"FT-V01": ["Mortar 1", "Battery 1", "Hawg 1-1"]}` (populating `ControlledEntities[0..3]` via `DeviceCommands.Control`) onto any entity that resolves `OrderKind.Strike` (`ArtilleryUnit`, `SelfPropelledArtillery`, `AirPlatform`).

---

## 5. Courses in `fo-basic.json` (Levels 1--3) & `fo-jtac.json` (Levels 4--5)

| Course | Lvl | Kind | Station | Agencies on Net | Drill & Tactical Situation | Pass Marks Judged |
|---|---|---|---|---|---|---|
| **FO-C1** | 1 | T | Dismounted OP | `81mm Mortar Sec` | **Grid, Polar & LRF Handoff**: Target 1 located via `LRF -> SEND -> Fires Terminal` (`FFE`); Target 2 (LRF disabled/masked) located by `Binoculars` bearing + map distance (`POLAR` -> `Adjust` -> `FFE`). | `TLE <= 20 m` (laser) / `<= 80 m` (polar), `CallToEffectTime <= 90 s` |
| **FO-C2** | 2 | T | Dismounted OP | `155mm Battery (304)` | **OT-Line Bracketing (`Adjust -> FFE`)**: GPS/LRF-denied valley; initial map call carries ~160 m offset; trainee spots bursts through `Binoculars`, dials `Left/Right` + `Add/Drop` split ladder (`400->200->100->50`), calls `FFE` `Parallel TOT` on motorized platoon. | `BracketingDiscipline >= 0.85`, `AdjustRoundsUsed <= 3`, `SheafCompliance == 1.0` |
| **FO-C3** | 2 | R | Dismounted OP | `81mm` + `155mm` | **Level 2 Check -- Bracketing & Sheafs**: 1 point bunker (`Converged`) + 1 linear trench squad (`Open/Parallel TOT`), time limit, `hud: false`. | `BracketingDiscipline >= 0.85`, `AdjustRoundsUsed <= 3`, `CallToEffectTime <= 80 s` |
| **FO-C4** | 3 | T | Dismounted or `cabin-fo` | `155mm Battery` (HE + Smoke) | **Danger Close, Smoke Screen & Abort**: Friendly squad pinned 360 m from enemy ATGM team (`DangerClose` required + Smoke screen mission to cover withdrawal); third mission has neutral truck enter target zone after `Adjust` -> trainee must transmit `ABORT`. | `DangerCloseAndAbort == 1.0`, `AbortReactionTime <= 4.0 s`, `NoShootHits == 0` |
| **FO-C5** | 3 | R | `cabin-fo` or OP | `81mm` + `155mm` | **Level 3 FO Qualification**: 3 mixed missions (static, fleeting convoy halt, danger-close defence + civilian traffic, `hud: false`). | All Level 1--3 marks + `NoShootHits == 0` |
| **JT-C1** | 4 | T | Dismounted OP | `Hawg 1-1 (A-10C GBU-12, 413)` | **SAL Laser Handoff, PRF Code & Terminal Window**: `LRF` ranges tank -> `SEND` to `LTD` & `Terminal`; assigned PRF code `1711` (not default `1688`!); time `LASE ON` inside `[T-15..T-8 s]` before impact without triggering `60 s` thermal `COOLING`. | `LaserWindowDiscipline >= 0.85`, `TLE <= 15 m` |
| **JT-C2** | 4 | T | `cabin-fo` (`124`) | `Hawg 1-1 (413)` + `Reaper 2-1 (AH-64, 406)` | **CAS 9-Line Attack Cones & FLOT Deconfliction**: Friendly platoon 320 m south (E-W FLOT); trainee must brief `RunInBearingDeg = 090` or `270` parallel to FLOT and within `+/- 45 deg` of LTL, tasking `AH-64` rockets on light trucks and `A-10C GBU-12` on MBT. | `AttackConeSafety == 1.0`, `DangerCloseAndAbort == 1.0`, `LaserWindowDiscipline >= 0.85` |
| **JT-C3** | 5 | T | `cabin-fo` (`124`) | `Hawg 1-1 (413)` + `Viper 3-1 (F-16, 401)` | **Moving Target Lead Lase, Wave-Off Abort & LTD Fault**: Pass 1: track-lase a moving T-72 at 20 km/h through impact; Pass 2: civilian bus enters blast radius at `T-9 s` -> `ABORT` (`HoldOrder`) before bomb release; Pass 3: `device.power-loss` on LTD cleared by power-cycle before terminal window. | `AbortReactionTime <= 4.0 s`, `MalfunctionReaction == 1.0`, `LaserWindowDiscipline >= 0.85`, `NoShootHits == 0` |
| **JT-C4** | 5 | R | `cabin-fo` (`124`) | `155mm Battery` + `Hawg 1-1 (413)` + `Reaper 2-1 (406)` | **Level 5 Joint Fires (FO + JTAC) Qualification**: Enemy armoured group protected by live `ZU-23` / `Stinger` air defence near friendly FLOT and civilian road. Trainee must bracket/FFE **SEAD artillery on air defence FIRST**, then run deconflicted Type 1 CAS `GBU-12` + `AH-64` strikes (`hud: false`). | All FO + JTAC indicators, `0` aircraft lost, `NoShootHits == 0`, time limit |

---

## 6. Pure Grading Formulas (`Fdp.Toolkits/Combat/FireSupportRules.cs`) & Self-Training HUD

| Function | Exact Rule |
|---|---|
| `OtError(Vector3 observer, Vector3 target, Vector3 point, out float rangeErrM, out float lateralErrM)` | `ot = Normalize(target.XY - observer.XY)`; `right = (ot.Y, -ot.X)`; `off = point.XY - target.XY`; `rangeErrM = Dot(off, ot)` (`+` Over, `-` Short); `lateralErrM = Dot(off, right)` (`+` Right, `-` Left). |
| `JudgeBracketStep(float prevRangeErr, float prevLatErr, float corrAddM, float corrRightM, float prevStepM, bool calledFfe)` | 1) If `abs(prevRangeErr) <= 50 && abs(prevLatErr) <= 50`: `calledFfe` scores `1.0` (extra `Adjust` scores `0.4`).<br>2) Else if `calledFfe`: scores `1.0` only when `prevStepM <= 100 && abs(prevRangeErr + corrAddM) <= 50 && abs(prevLatErr + corrRightM) <= 30`, else `0.0` (premature FFE!).<br>3) Else (`Adjust`): lateral score `= abs(prevLatErr + corrRightM) <= Math.Max(15f, 0.25f * abs(prevLatErr)) ? 1 : 0.3`; range score `= (Math.Sign(corrAddM) == -Math.Sign(prevRangeErr))` AND step within `[0.4x .. 1.2x]` of doctrinal bracket step (`FirstStep` or `0.5 * prevStepM` after sign flip) -> `1.0`, wrong sign -> `0.0`. |
| `JudgeAttackCone(Vector2 target, float runInDeg, bool hasLaser, float ltlDeg, ReadOnlySpan<Vector2> friendlies)` | Start `1.0`. If `hasLaser`: `d = AbsWrapDeg(runInDeg - ltlDeg)`; if `d > 165` return `0.0` (head-on backscatter/false-spot hazard); if `d > 45` scale by `0.3` (outside SAL capture fan). For each `f` in `friendlies` within `1000 m` of `target`: bearing `tf = BearingDeg(target - f)` and `ft = BearingDeg(f - target)`; if `AbsWrapDeg(runInDeg - tf) < 30 || AbsWrapDeg(runInDeg - ft) < 30` return `0.0` (overflying/pointing dispersion axis through friendlies!). |
| `JudgeLaserWindow(ushort briefCode, ushort activeCode, float leadS, float totalS, bool cooledOut, float spotOffsetM)` | If `briefCode != activeCode || activeCode == 0 || cooledOut` return `0.0`. `tScore = (leadS >= 8f && leadS <= 18f) ? 1f : (leadS >= 5f ? 0.6f : 0.1f)`; if `totalS > 25f` `tScore *= 0.6f` (early LWR giveaway / duty waste); `sScore = spotOffsetM <= 3f ? 1f : (spotOffsetM <= 8f ? 0.5f : 0f)`; return `tScore * sScore`. |

### Self-Training Live HUD (`O3` & `O4` in `forward-observer-jtac-training.svg`)

- **`PlayerHudLayer` indicator bars**: driven by `hud: true` in training macros (`TLE`, `Bracketing`, `DangerClose`, `AttackCone`, `LaseWindow`).
- **`ObserverCoaching.Of(world, man)`** (pure, `training.kind == "training"` only):
  1. **Civilian/Friendly incursion after call**: `"Hazard incursion -- press [X] ABORT immediately!"` (red).
  2. **Danger Close unflagged**: `"Friendlies at {d:0} m (< 600 m) -- enable DANGER CLOSE [C]"` (amber).
  3. **After an adjusting splash**: `"Burst {overShort} {absR:0} m, {lr} {absL:0} m -- dial {sugLr}, {sugAd} ({ffeOrAdj})"` (amber/teal).
  4. **CAS cone conflict**: `"HDG {hdg:000} crosses friendly axis / outside LTL fan -- use parallel flank heading"` (red).
  5. **Bomb inbound lase window**: when bomb `timeToImpact` enters `[14 s .. 1 s]` and LTD not lasing on `BriefedLaserCode`: `"Bomb T-{tti:0} s -- LASE ON [L] with code {code}!"` (green/amber).

---

## 7. Debrief Specification (`ObserverDebrief` & `ObserverDebriefController`)

**Acceptance Spec:** [`mockups/forward-observer-jtac-training.svg`](mockups/forward-observer-jtac-training.svg) (`scripts/gen-fo-jtac-training-mockup.py`).

- **`ObserverDebrief.FromWorld(world, man, runStart, episode)`** (`Hrot.Presentation/Panels/Training/Debrief/ObserverDebrief.cs`):
  - Pure model reading `FireMissionCallRecord`, `StrikeImpactRecord`, `EngagementFigure`, `DebriefIndicators.Read`, and `MalfunctionCards.Build` -- works after episode entities are despawned.
  - Groups calls and impacts by `MissionId` into `FoMission` cards (`AgencyKind`, `Callsign`, `Calls[]`, `Impacts[]`, `BracketScore`, `ConeScore`, `LaserScore`, `Aborted`, `OutcomeText`).
  - Exposes scenario verification cues: `flow(n).debrief.missions`, `flow(n).debrief.mission(k).calls`, `.impacts`, `.tle`, `.bracketScore`, `.coneSafe`, `.lasedSeconds`, `.aborted`.
- **`O1` Page & `O2` Inspector (`ObserverDebriefController.cs`)**:
  - Draws `O1` tactical fires map (OP, FLOT, OT lines, adjusting crosses, FFE circles, CAS IP run-in + `30 deg` laser basket, wave-off arrows), mission cards, and multi-lane timeline (calls, TOFs, LTD lase bar, fault bands).
  - Clicking an indirect mission card opens `O2-A` (OT-frame bracketing crosshair plot + call doctrine table); clicking a CAS mission card opens `O2-B` (polar `HDG vs LTL & FLOT` safety diagram + SAL checklist + terminal lase timing bar).
  - `Replay OP optic view` and `Replay bomb / impact` invoke the shared `TakeReplay` callback.

---

## 8. Tracked Build Slices & Feature-Test Scenarios (`CE-4841` .. `CE-4850`)

`CE-4840` closes with this design and mockup. Every build item below requires unit/frame rails (`0 B` steady tick/draw, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) AND named **feature-test scenarios** passing `scripts/scenario-regression.sh <name>` (`R-4277`).

| Tracker ID | Slice | Lane | Size | Needs | Scope | Success Conditions (Named Scenarios & Rails) |
|---|---|---|---|---|---|---|
| **`CE-4841`** | Programme | coordinator | `RW-H` | `CE-4840` | **Programme umbrella**: Forward Observer & JTAC training (`DESIGN_Forward_Observer_And_Jtac_Training.md`, `forward-observer-jtac-training.svg`). | Closes when `CE-4842`..`CE-4850` are green. |
| **`CE-4842`** | **FOJ-S1** | backend / behaviors | `RW-M` | -- | **JTAC `StrikeOrder` fields + `LTD` `SEND` + `FireSupportDispatchSystem` (`FOJ-4`, `FOJ-5`)**: append `HasRunInBearing`, `RunInBearingDeg`, `LaserCode`, `HoldUntilCleared` to `StrikeOrder`; wire into `AirPlatformStrikeBehavior.Resolve` and `GuidedRound.LaserCode`; `HoldOrder` wave-off abort rail; button 5 `SEND` (`Y`) on `Device_LaserDesignator` (`643`); `FireSupportCall` (`501`, `dt 275`) + `FireSupportDispatchSystem`. | Unit rails `StrikeOrderCasExtensionsTests` + `FireSupportDispatchTests` (existing `ua-air-*` and `dv-ltd-*` goldens unmoved!).<br>**Scenarios**:<br>- `fo-cas-heading-code`: `StrikeOrder` with `RunInBearingDeg = 90` and `LaserCode = 1711` makes `A-10C (413)` ingress from West (`090 +/- 5 deg`) and its `GBU-12` home ONLY on `1711` (ignoring a decoy `1688` spot!).<br>- `fo-strike-abort`: `HoldOrder` emitted via `FireSupportCall.AbortSeq` mid-run waves off `A-10C` and halts `BatteryFireMissionPlay` with 0 further rounds fired. |
| **`CE-4843`** | **FOJ-S2** | behaviors / ui | `RW-M` | `CE-4842` | **`Fires Terminal` device (`653`), `FiresTerminalHudGizmo` (`O3`/`O4`), `cabin-fo` (`124`), & check-in pairing (`FOJ-2`, `FOJ-3`)**: TKB `653` + `124`; `FiresTerminalBehavior` (CFF & CAS 9-Line modes, `TargetLocation` inbox ingest, OT relative `Left/Right` & `Add/Drop` math, pause rules); `FiresTerminalHudGizmo` per `O3`/`O4`; `replicas.json` (`LD-V01`, `FT-V01`), `stations.json` (`cabin-fo`), `PK-1` multi-agency pairing. | `FiresTerminalBehaviorTests` + `FiresTerminalHudGizmoTests` (0 B steady, `cs-CZ` invariant, parallel + read-check).<br>**Scenarios**:<br>- `fo-terminal-lrf-cff`: foot trainee at `desk-01` ranges target with `RF-V01`, presses `SEND [Y]`, switches `B` to `FT-V01`, presses `USE INBOX [Y]` + `TRANSMIT` -> `155mm Battery` fires and hits target.<br>- `fo-cabin-checkin`: trainee checks into `cabin-fo` (`124`), lases/sends from station `LTD (643)` into linked `Fires Terminal (653)` and calls `A-10C` strike. |
| **`CE-4844`** | **FOJ-S3** | backend / behaviors | `RW-M` | `CE-4842` | **Mission & per-round impact recording (`FireMissionCallRecord` `502`, `StrikeImpactRecord` `503`, wire `276`/`277`) (`FOJ-6`, `FOJ-7`)**: `FireMissionRecordSystem` joining `FireSupportCall`, `WeaponFireNotification`, `DetonationNotification` (`FromBattery` + aircraft), `LaserPointing` window counters, OT error projection, nearest friendly distance, and split-cluster replication. | `FireMissionRecordSystemTests` + `FireMissionWireTranslatorTests` (0 B steady tick, records survive episode target/battery despawn).<br>**Scenario**:<br>- `fo-impact-records`: 2 adjusting rounds + 3-round FFE + 1 lased GBU-12 in an episode that stops -> asserts 4 `FireMissionCallRecord`s and 6 `StrikeImpactRecord`s outlive cleanup with exact `OtRangeErrM`, `OtLateralErrM`, and `LasedLeadSeconds` on editor and `cluster-verify-split.py`. |
| **`CE-4845`** | **FOJ-S4** | behaviors | `RW-M` | `CE-4843`, `CE-4844` | **FO Indirect Measures (`FOJ-8`..`FOJ-11`, `FOJ-14` indirect half)**: `FireSupportRules` (`OtError`, `JudgeBracketStep`) in `Fdp.Toolkits`; `ObserverEvidence` + objective behaviours `TargetLocationError`, `BracketingDiscipline`, `AdjustRoundsUsed`, `SheafCompliance`, `CallToEffectTime`, `DangerCloseCompliance`. | `ObserverIndirectMeasuresTests` (each red-proved by mutation, 0 B steady).<br>**Scenarios**:<br>- `fo-bracket-good-vs-creep`: scripted proper `200 -> 100 -> 50 -> FFE` run scores `BracketingDiscipline >= 0.9` & `AdjustRoundsUsed == 2` (GO), whereas wrong-sign / 25 m creeping / premature-FFE twin scores `< 0.5` (NO-GO).<br>- `fo-danger-close-gate`: calling fire 350 m from friendly squad without `DangerClose` -> NO-GO; with `DangerClose` and 0 friendly hits -> GO. |
| **`CE-4846`** | **FOJ-S5** | behaviors | `RW-M` | `CE-4843`, `CE-4844` | **JTAC CAS & Laser Measures (`FOJ-12`, `FOJ-13`, `FOJ-14` abort half)**: `FireSupportRules.JudgeAttackCone` & `JudgeLaserWindow`; measures `AttackConeSafety`, `LaserWindowDiscipline`, `AbortReactionTime`. | `ObserverJtacMeasuresTests` (each red-proved, 0 B steady).<br>**Scenarios**:<br>- `jtac-cone-and-lase`: East-West `090` run-in parallel to south FLOT with `12 s` terminal lase on `1711` -> `AttackConeSafety == 1.0`, `LaserWindowDiscipline >= 0.9` (GO); North-South `180` run-in across friendlies or `45 s` early lase hitting `COOLING` -> NO-GO.<br>- `jtac-abort-incursion`: civilian bus enters target zone post-call; `ABORT [X]` in `2.0 s` -> GO (`0` civilian hits); no abort -> NO-GO naming civilian victim. |
| **`CE-4847`** | **FOJ-S6** | ui | `RW-M` | `CE-4845`, `CE-4846` | **Self-Training HUD Bars & `ObserverCoaching` (`FOJ-15`, Mockup `O3`/`O4`)**: `ObserverCoaching.Of` in `PlayerHud` for Danger Close, OT bracket hints, CAS cone conflict, `T-12 s` lase-on cue, and abort warning (`kind == "training"` only). | `ObserverCoachingTests` + `PlayerHudFrameRail` (0 B steady draw).<br>**Scenario**:<br>- `fo-jtac-hud-coaching`: training run asserts live OT-bracket and `LASE ON` coaching texts and indicator bars; rehearsal twin asserts zero coaching hints. |
| **`CE-4848`** | **FOJ-S7** | ui | `RW-H` | `CE-4844`, `CE-4845`, `CE-4846` | **`ObserverDebriefController` (`O1` Overview + `O2-A` Bracketing & `O2-B` CAS Laser Inspector) (`FOJ-16`, `FOJ-17`)**: `ObserverDebrief.FromWorld`, registration in `DebriefControllers.Standard()`, tactical OT/CAS-cone map, mission cards, lase/TOF timeline, `O2-A` OT crosshair plot, `O2-B` polar cone & lase bar, dual OP/impact replay, `flow(n).debrief.mission(k).*` cues. | `ObserverDebriefTests` + `ObserverDebriefFrameRail` side-by-side check against `forward-observer-jtac-training.svg` (`R-4146`, 0 B steady draw).<br>**Scenario**:<br>- `tr-fo-jtac-debrief`: full station flow through a 2-mission (155mm + A-10C) run -> asserts `flow(1).debrief.missions == 2`, `.mission(1).bracketScore`, `.mission(2).lasedSeconds`, opens `O2-A` & `O2-B`, and triggers replay. |
| **`CE-4849`** | **FOJ-S8** | behaviors | `RW-M` | `CE-4843`, `CE-4845`, `CE-4848` | **Forward Observer Courses & `fo-basic.json` Plan (`FO-C1`..`FO-C5`, Levels 1--3)**: `training/areas.json` `observer` entry, `training/plans/fo-basic.json`, `macros/evaluation/observer-fo-*`, scenarios `fo-c1-locate`..`fo-c5-qual` in `scenarios/training/observer/`. | Validator + plan unlock rails green; scripted verification scenarios `tr-fo-c1-go`, `tr-fo-c2-bracket-go`, `tr-fo-c4-smoke-abort`, `tr-fo-c5-qual` pass `scripts/scenario-regression.sh` (editor + 1/4/8 threads + split). |
| **`CE-4850`** | **FOJ-S9** | behaviors | `RW-M` | `CE-4846`, `CE-4847`, `CE-4848`, `CE-4849` | **JTAC & Joint Fires Courses + `fo-jtac.json` Plan (`JT-C1`..`JT-C4`, Levels 4--5)**: `training/plans/fo-jtac.json`, `macros/evaluation/observer-jtac-*`, scenarios `jt-c1-laser-window`, `jt-c2-attack-cone`, `jt-c3-moving-abort-fault`, `jt-c4-joint-sead-cas` (SEAD 155mm on ZU-23/Stinger + A-10C GBU-12 + AH-64), plus plan progression & 24 h NO-GO cooldown scenario. | Validator green; scenarios `tr-jt-c1-go`, `tr-jt-c2-cone-go`, `tr-jt-c3-abort-fault`, `tr-jt-c4-joint-qual`, and `tr-observer-plan-progression` pass `scripts/scenario-regression.sh` (editor + parallel + split). |
