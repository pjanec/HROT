<!--STATUS
state: LIVE
updated: 2026-12-29 (DCP-8: a review / replay holds the device clock — CE-3907)
build-state: BUILT — DCP-S1 and DCP-S2 (user, `2026-11-30`: "approved … yes write as a design" — R-3120)
current-answer: §2 (the diagrams) · §3 (the decisions DCP-1 … DCP-8) · §5 (the slices and their scenarios)
stale-below: nothing yet
known-rot: none
known-conflict: AMENDS `DESIGN_Simulated_Devices.md` D-115 (LASE in pause was QUEUED; now it lights a Preview at once — DCP-2) and its R6-4 line "the device ticks on SIM time" (the INPUT timers move to the device clock — DCP-4); that doc carries a pointer here
related-designs:
  - ../../DESIGN_Simulated_User_Input.md — §8 TI-1 moves scripted / replica input into the presentation world A; its step 0 asks which world's device clock those timers read
  - DESIGN_Simulated_Devices.md — OWNS the devices, the device tick (§3.5), R6-4 / R-4300 (pause = observation), D-78 (no launch in pause), D-115 (no designation in pause), the laser spot and its Preview (§3.8); THIS owns the device clock and how a device behaves in a pause
  - ../training/DESIGN_Training_Stations_And_Equipment.md — OWNS the replica feed and its "no signal" (TST-16, `DeviceInputBinding`); its 2 s signal window moves to the device clock here
  - ../../DESIGN_Scenario_Regression.md — OWNS the verifier, `atPausedFrame` and the scripted station; a verify run fixes the paused step (DCP-5)
  - ../../DESIGN_Unit_Intent.md — OWNS R-3114 (nothing the AI does takes effect in pause) and R-3116 (no general edit queue); a device's pause queue is its OWN, never a general one (DCP-3)
  - ../../DESIGN_Replay_Time_Axis_And_Review.md — OWNS the two replay axes; a pause on the wall-clock axis is where the device clock's paused seconds show
-->

# The device clock and the pause

> 🔒 **User, `2026-11-30`, verbatim:** *"the observation features of the devices should still work also in pause so that instructor can pause and
> trainees can observe the frozen world (no ammo can be fired - or these request could come as buffered event message that will execute on sim time
> resume, but laser beam and spots should work and camera turning and zooming and thermal/night vision switching and observation device switching
> should still work also in pause - basically the device should be ticked in pause as well (while knowing the sim dt=0 during pause)"* — then:
> *"approved. LASE should turn the beam and spot straight away if possible easily, these are non-destructive visual effects not affecting the scene,
> live devices in pause use the wall clock and in non-pause they use simulation time (might be at different rate than realtime) as you suggest. the
> device logic mostly work in pause and should be aware of the paused state, so it either avoids sending changes (refuses) or send them as change
> request which are then buffered by the system as usual."* ⇒ **R-3120**.

## 1. INVENTORY *(the queries run, `2026-11-30`)*

| query | result |
|---|---|
| `scripts/cbm.sh search_graph '{"name_pattern":".*(DeviceInput\|DeviceTick\|Clock).*","label":"Class"}'` | 37, `has_more:false` — clocks: `SimClock`, `WorldSimClock`, `ScenarioClockEdit`, `SilenceClock` (traffic), test doubles. ⛔ **no device clock exists** |
| grep `Stopwatch\|Clock` in `Fdp.Toolkits/Behavior/Devices` | `DeviceInputEncoder.Clock` (`:65`, wall), `DeviceInputMerge.Clock` (`DeviceInput.cs:159`, wall) — the only two device-side clocks |
| grep `new DeviceInputEncoder(\|new HandlesLookAdapter(\|Merge.Clock =` | production: `VirtualPanelAdapter.cs:57`, `HandlesLookAdapter.cs:25`, `ScriptedStation.cs:37,259`; rails set `Clock = () => Now` / `0d` |
| grep `TimeAdvances` in `Hrot.AI.Behaviors/Devices` | every behaviour that gates a world effect: `DesignatorBehavior` (⑥ queue), `FireControlUnitBehavior` (D-78 refuse), `DroneStationBehavior` (mode queue), the HUD gizmos |
| grep `UnscaledDeltaTime =` | `SteppingTimeController.cs:107` / `MasterSyncController` — ⚠ **0 on a paused frame**: `GlobalTime` carries NO wall delta in pause |
| `LaserSpotSystem.cs:52-65` · `Designations.cs:99` | the spot is traced every frame; `Preview = dt <= 0`; `Designations` skips a Preview spot |
| `DESIGN_Simulated_Devices.md` D-78 / D-83 / D-115 · R6-4 · R-4300 · `RULINGS.md` R-3114 / R-3116 | read; see `related-designs` |

## 2. The diagrams

```mermaid
classDiagram
    class DeviceTickSystem {
      <<existing, EveryFrame>>
      +Merge : DeviceInputMerge
      +Clock : DeviceClock  «new»
      BeforeDeviceTick() advances Clock first
    }
    class DeviceClock {
      <<new — ONE per device tick>>
      +double Now  «volatile, published once per frame»
      +double? FixedPauseStep  «a verify run: 1/60»
      +double Rate  «sim rate, 1 in pause»
      Advance(GlobalTime) 
    }
    class DeviceInputMerge {
      <<existing>>
      +Func~double~ Clock  «→ DeviceClock.Now»
      SignalSeconds = 2 (× Rate)
      HoldSeconds = 0.5
    }
    class DeviceInputEncoder {
      <<existing, station side>>
      +Func~double~ Clock  «in-process → DeviceClock.Now; remote hardware → wall»
      HealSeconds = 1
    }
    class GlobalTime {
      <<existing singleton>>
      TotalTime  «sim, frozen in pause»
      DeltaTime  «0 in pause»
      TimeScale
    }
    class DesignatorBehavior {
      <<existing — ⑥ changes>>
      LASE in pause ⇒ StartLase (Preview)
    }
    class LaserSpotSystem {
      <<existing, unchanged>>
      Preview = dt ≤ 0
    }
    DeviceTickSystem *-- DeviceClock
    DeviceTickSystem *-- DeviceInputMerge
    class ReplayState {
      <<existing world flag + DCP-8>>
      IsActive(world)
      ExpectReturn(world, L)  «review handler»
      LastReturn(world)
    }
    class LivePointGate {
      <<existing rule, shared with the recorder>>
      Arrived(TotalTime, L)  «3 frames at L, bounded»
    }
    DeviceClock ..> GlobalTime : reads TotalTime, DeltaTime, TimeScale
    DeviceClock ..> ReplayState : holds
    DeviceClock *-- LivePointGate
    DeviceInputMerge ..> DeviceClock
    DeviceInputEncoder ..> DeviceClock : same process only
    DesignatorBehavior ..> GlobalTime : sim time (duty cycle)
    LaserSpotSystem ..> DesignatorBehavior : LaserPointing
```
*What the picture shows that prose hid: there are TWO clocks a device sees, and they are not interchangeable — sim time (`GlobalTime`, the duty cycle,
the battery) and the device clock (the input timers). Only the device tick owns the second; the encoders borrow it.*

```mermaid
sequenceDiagram
    participant K as kernel (frame)
    participant T as DeviceTickSystem pre-pass
    participant C as DeviceClock
    participant M as DeviceInputMerge
    participant D as DesignatorBehavior
    participant S as LaserSpotSystem
    K->>T: frame (paused: DeltaTime = 0)
    T->>C: Advance(GlobalTime)
    Note over C: running: Now = TotalTime + PausedSum<br/>paused: PausedSum += wall Δ (live) | FixedPauseStep (verify)
    T->>M: Apply(events) stamped with C.Now
    T->>M: Heard(e, C.Now) — window SignalSeconds × Rate
    T->>D: tick (live = DeltaTime > 0)
    D->>D: LASE pressed → StartLase (paused too) — LaseFrom = TotalTime (frozen)
    D-->>S: LaserPointing On
    S->>S: trace → LaserSpot, Preview = 1 (paused)
    Note over D: Designating = live ∧ ¬Preview ⇒ 0 in pause<br/>duty: TotalTime − LaseFrom stands still
    K->>T: first live frame
    S->>S: Preview = 0 ⇒ Designations includes it
```
*What it shows: the pause changes nothing in the device's SIM bookkeeping — the beam lights because the spot system already traces every frame; only
the input timers needed a clock that keeps running.*

```mermaid
graph TD
    subgraph node["the node that runs the device (editor / BDC / training host)"]
      K[ModuleHost kernel] -->|every frame, paused too| DT[DeviceTickSystem · Simulation · EveryFrame]
      DT --> CL[DeviceClock.Advance — FIRST]
      DT --> MG[DeviceInputMerge]
      DT --> BH[device behaviours]
      K -->|every frame| LS[LaserSpotSystem · PostSimulation · EveryFrame]
    end
    subgraph station["station (same process)"]
      SS[ScriptedStation] -->|Clock = DeviceClock.Now| EN[DeviceInputEncoder]
      VP[VirtualPanelAdapter] -->|Clock = DeviceClock.Now| EN
    end
    subgraph remote["replica hardware (another process)"]
      RE[encoder on WALL] -. DDS .-> MG
    end
    VR[ScenarioVerification] -->|FixedPauseStep = 1/60| CL
    classDef dead stroke:#c33,stroke-width:2px,stroke-dasharray:4;
    class RE dead
```
*Caption: who calls what each frame. ⚠ The red dashed box is the one clock this design CANNOT reach — a remote replica's encoder heals on its own
wall clock; DCP-6 makes the merge's window wall-equivalent so it stays heard at any sim rate.*

## 3. The decisions *(R-3120)*

| id | decision | why |
|---|---|---|
| **DCP-1** | ⭐ **two clocks, never mixed:** SIM time (`GlobalTime.TotalTime`, dt = 0 in pause) for everything that SIMULATES — a duty cycle, a battery, a drone, a lock-loss timer, a test phase; the **device clock** for the device's INPUT timers (the merge's 0.5 s field hold, the 2 s signal window, the encoder's 1 s heal) | R-4300 stands (*"drone battery must freeze"*); the user's *"live devices in pause use the wall clock"* is about what must keep working in pause — input |
| **DCP-2** | ⭐ **LASE in pause lights the beam and spot AT ONCE** — `StartLase` on a paused frame too; the spot is a `Preview` (the spot system already writes it, `LaserSpotSystem.cs:52`), nothing homes on it (`Designations.cs:99`), `Designating` stays 0 (needs `live`), the duty timer stands (sim time). The first live frame designates with no new press. `Queued` is retired | 🔒 user: *"LASE should turn the beam and spot straight away … non-destructive visual effects"*. AMENDS D-115 |
| **DCP-3** | ⭐ **a device's world effect in pause is REFUSED or QUEUED IN THE DEVICE** — the behaviour reads `live` (`FormAttributes.TimeAdvances`) and either refuses (FIRE, D-78) or keeps the request in its OWN state for the first live frame (the drone's mode presses). ⛔ never a general edit queue (R-3116) | 🔒 user: *"either avoids sending changes (refuses) or send them as change request which are then buffered"* — the two shapes already built; this names them as THE rule for every new device |
| **DCP-4** | ⭐ **the device clock:** `Now = TotalTime + PausedSum`; on a paused frame `PausedSum += step`. Running ⇒ it moves with SIM time at the sim rate; paused ⇒ with the wall. Monotone across pause / resume | 🔒 user: *"in non-pause they use simulation time (might be at different rate than realtime)"* |
| **DCP-5** | ⭐ **the paused step:** live = the wall delta since the last frame (`Stopwatch`, capped 0.25 s); a VERIFY run = 1/60 s per paused frame on EVERY device clock of the process (`DeviceClock.RunPausedStep`, set by `ScenarioVerification` at its first frame, cleared at `Finish`; a clock's own `FixedPauseStep` — a rail's — wins). ⚠ AS BUILT: first set per world (the input world only) — 📌 coordinator `e1dede9f5` measured that with input entering the presentation world A the node's merge then stepped on the wall in a pause (`tr-device-replica-drop` red); one process-wide value makes the worlds agree by construction | ⚠ measured: `GlobalTime.UnscaledDeltaTime` is **0 in pause** (`SteppingTimeController.cs:107`) — no wall delta exists in the world. A fixed step makes `atPausedFrame: N` = N/60 device seconds, reproducible |
| **DCP-6** | ⭐ **the signal window is wall-equivalent:** `SignalSeconds × Rate`, `Rate = TimeScale` while advancing (≥ 1), 1 in pause | a REMOTE encoder heals every 1 s of WALL; at 4× sim, 2 sim seconds = 0.5 wall s ⇒ a healthy replica would flicker "no signal" |
| **DCP-7** | ⭐ **ONE owner, ONE advancer:** `DeviceClock.Of(world)`; the world's device tick advances it (`Advance(w, this, deviceTick: true)` — always takes it over); a world with NO device tick (the editor of a `--mode all` run: the devices tick on another node) is advanced by the first station host that asks (the verifier, else a scripted station), once per frame — any other caller is a no-op. In-process encoders (`ScriptedStation`, `ReplicaFeeds`) read it by default; the merge is bound to it by the device tick unless a rail set its own clock. A backwards jump (load / seek) ⇒ `Merge.ForgetAll`, and an encoder whose clock went back heals at once | *"one owner per piece of state"*. ⚠ AS BUILT: the advancer rule was added after 📌 the live `tr-device-replica-drop` failed — the editor's clock stood at 0 in a cluster run, so the fake replica's encoder never healed |
| **DCP-8** | ⭐ **a review / replay HOLDS the device clock** (`CE-3907`, `2026-12-29`; agreed with ui): `DeviceClock` itself (so the device tick and the verify driver get it by construction) does not move while `ReplayState.IsActive`, and after a review not until the sim time has STOOD at the live point (`ReplayState.ExpectReturn`, set by `ReferenceReviewHandler` before the replay is torn down; `LivePointGate`, the recorder's own rule). Then it resumes from the held value. A load / seek is neither ⇒ still reports going back ⇒ `ForgetAll`. The controller sets the flag BEFORE it installs the replay module | the flag alone is not enough: it clears at `FinalizeReview`, and the master snaps the clock back to L only after Commit (📌 CE-3329: the first frame after the return carries L, the next ones the review's clock) ⇒ backwards ⇒ every hearing stamp forgotten |

**Rejected:** sim time for the input timers — a held field never lets go in pause, a dropped replica never reads no signal · wall everywhere — a
verify run is not reproducible and the timers ignore the sim rate · keeping LASE queued — the user ruled the beam lights · a general pause queue for
device requests — R-3116.

| the lean rests on | code — how it IS | design — how it was MEANT |
|---|---|---|
| the spot already traces in pause as Preview | ✅ `LaserSpotSystem.cs:52-65` (`EveryFrame`) | ✅ D-115, R5-10 |
| a Preview spot designates nothing | ✅ `Designations.cs:99` | ✅ D-116 |
| `GlobalTime` has no wall delta in pause | ✅ `SteppingTimeController.cs:107` | ⛔ searched `docs/`, none says otherwise |
| the duty cycle stands in pause | ✅ `DesignatorBehavior.cs:113` (sim `now`) | ✅ D-115 |
| a remote encoder heals on wall | ✅ `DeviceInputEncoder.cs:65` default | ✅ TST-16 |
| the proven solution | ⭐ engines run input / UI on an UNSCALED clock and simulation on the scaled one (Unity `unscaledTime`); adopted for input, adapted: running, the input clock follows the SIM rate (user ruling), so a 4× run's held field lasts 0.5 s of sim, not wall | |

## 4. What changes

| file | change |
|---|---|
| `Fdp.Toolkits/Behavior/Devices/DeviceClock.cs` *(new)* | DCP-4 / DCP-5 / DCP-6 |
| `DeviceTickSystem.cs` | owns `Clock`; `BeforeDeviceTick` advances it first; `Merge.Clock = () => Clock.Now` |
| `DeviceInput.cs` (`DeviceInputMerge`) | the window × `Rate`; `ForgetAll` on a backwards `Now` |
| `DeviceInputEncoder.cs` | ✅ AS BUILT, added: a due HEAL always sends — an empty heartbeat when the source owns nothing to repeat. 📌 Measured: a press-only fake replica read no signal 2 s after its last press once the window ran on the device clock; it had passed only while the window was wall time and the run stepped faster than the wall. "Heard" is liveness (TST-16: a quiet live replica stays heard) |
| `DesignatorBehavior.cs` ⑥ | ✅ `StartLase` on any frame; `DesignatorState.Queued` removed, and the HUD's `queued` tag; mockup panel 19 is now *paused, lasing* (`scripts/gen-devices-designator-mockup.py`), rails `DCP2_*` (`DesignatorBehaviorTests`, `DesignatorHudGizmoTests`), frame rail panel `19-paused-lasing` |
| `ScriptedStation.cs` · `VirtualPanelAdapter` host | the encoder's clock from the device tick |
| `ScenarioVerification.cs` | `FixedPauseStep = 1/60` for the run |

## 5. Slices and their scenarios *(R-4277 — the expect rows, upfront)*

| slice | scenario | expect rows |
|---|---|---|
| **DCP-S1** LASE in pause ✅ BUILT `2026-11-30` | `dv-ltd-procedure` (amended, generator `scripts/gen-devices-scenarios.py`) | paused frame 60: `Phase = Lasing`, `RangePreview = 1` (its spot a Preview), `Designating = 0`; never designated on a paused frame; first sample after the pause: still `Lasing` (the timer stood), `RangePreview = 0`, designating; the HUD says LASING at paused frame 60 |
| | ⛔ ~~`dv-ltd-lase-in-pause`~~ — **folded into `dv-ltd-procedure` as built** | the procedure already presses LASE in a 120-frame pause and judges the frames after it; a second scenario would repeat it |
| **DCP-S2** the device clock ✅ BUILT `2026-11-30` | `tr-device-replica-drop` (amended: dropped at 5.9 s, a 180-frame pause at 6 s) | still heard on paused frame 1; no signal by paused frame 150; back and reported after the pause (a LIVE run — its device clock in the pause is the node's wall) |
| | ⛔ ~~`dv-held-look-in-pause`~~ — **not built** | the field hold runs on the same clock the drop scenario proves; the hold's own timing stays with the merge's rails (`DeviceOperatorTests`) |
| rails | `DeviceInputBindingTests` `DCP4_*` · `DCP5_*` · `DCP6_*` | DCP4: sim time running, wall (capped) / fixed step paused, monotone, reports going back · DCP5: a drop in a pause ⇒ no signal at paused frame 120–122 (🔴 paused step 0 ⇒ red) · DCP6: at 4× a replica healing every wall second stays heard (🔴 the window without the rate ⇒ red) |

⚠ **Goldens:** DCP-S1 moves `dv-ltd-procedure`'s golden (the queued rows go); DCP-S2 moves the paused frames of `dv-*` goldens that hold input
across a pause — the build reports the diff shape per golden before regenerating.
