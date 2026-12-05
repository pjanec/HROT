<!--STATUS
state: LIVE
updated: 2026-12-05 (round 3: exposure windows, ExposureUsed, ProcedureOrder BUILT)
current-answer: §1 the row, §2 the measures, §3 what is NOT there yet
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Fire_Control_Training.md — the design; §11 is the AS BUILT of FC-S1 (this note is its short form for the debrief)
  - HANDOFF_Coordinator_To_UI_Fire_Control_Debrief.md — FC-S2, the debrief that reads these rows
  - HANDOFF_Coordinator_To_Backend_Fire_Control_Training.md — the dispatch of FC-S1 (CE-4824)
-->
# NOTE — backend → ui: the fire-control records, as built (FC-S1, CE-4824)

For **FC-S2's** `FireControlDebriefController` (CE-4825) and the coordinator's **FC-S3** expect rows (CE-4826). Names are as in the code.

## 1. The rows and the shots (nothing new to read — the two existing records grew)

| record | field | as built |
|---|---|---|
| `AimedShot` | `Device` | ⭐ a round fired through a fire-control console: **the console entity** (`FireControls.Of(weapon)`); before, only a rifle device |
| `AimedShot` | `Man` | ⭐ that console's **operator** (`DeviceOperators.OperatorOf`) — not the weapon's controller (the vehicle while nobody possesses the seat) |
| `AimedShot` | `Target`, `Range`, `Trace[]`, `OffFace` | a **lane vehicle** is a target like a man: `Range` = shot start → the hull centre; the trace is on the **hull plane** (`FigurePlane.Extent`: the hull's side extent as seen from the shooter × the collider height, default 2.0 m, centre half that up) |
| `AimedShot` | `Zone`, `Score`, `HitPart` | a hit on a vehicle is **zone 1 (torso), `FigureScoring.Torso` points (4), `HitPart` = `NoPart` (0xFF)** — a vehicle has no head or limb, whatever part number the round reports |
| `EngagementFigure` (row) | `Figure`, `Name`, `Site`, `NoShoot`, `FirstSeenAt`, `DownAt` | **a lane vehicle gets a row exactly like a man.** `DownAt` = when it was **disabled** (destroyed, a mobility kill — the type's `MobilityKill` fraction or a Mobility compartment — or a Firepower compartment; the time is `Health.StateSince`) |
| `EngagementFigure` | `NoShoot` | 1 for a lane vehicle on the **Neutral** side or of the civilian DIS class (decided when the row was made) |
| `EngagementFigure` | ⭐ **`ExposureCount` (≤ 4), `ExposureAt(i)` → `{From, To}`, `ExposureOpen`** | the **exposure windows** (FC-6): while the figure was VISIBLE FROM THE FIRING POINT — for a trainee operating a console, the line from its optic to the figure's centre unobstructed (the firing vehicle's own hull and mounts ignored); for any other trainee, his eye. `To` < 0 while open (read it as the run's now). `FirstSeenAt` = the first window's `From`; a window also ends when the figure is down or removed. On topic 252 as `ExposureFrom` / `ExposureTo` |
| `EngagementFigure` | ⭐ `TrackTotal` (uint), `Track` (ring of 64 `TrackSample { float At; short Mrad10 }`) | the **tracking ring**: 4 Hz while the operated console's `FireControl.Trigger = 1` and a lane figure lies within 6° of its laid direction; `Mrad10` = the angle in **0.1 mrad**, `At` = sim seconds. Read **`TrackCount`** (≤ 64) and **`TrackAt(i)`** (0 = oldest) — never the raw array; a longer engagement keeps the last 16 s. `MeanTrackMrad()` is the mean |
| wire topic 252 `EngagementFigureRowWire` | `TrackTotal`, `TrackAt` (`List<float>`), `TrackMrad10` (`List<short>`) | APPENDED; the copy a station on another node holds reads identically (rail `FC8_ARowsTrackingRing_RoundTripsTheWire_…`) |
| `Engagement` | `IsVehicleFigure`, `IsDown`, `IsNoShoot`, `FigurePlane.Extent` | the one predicates; ask them, do not re-derive |

⚠ **A vehicle is a figure only on a LANE** (its `EpisodeTag.SiteNetworkId ≠ 0`, i.e. made by a course run). A plain scenario's vehicles are not — so a debrief of a course run sees them, a free-play battle never does.

## 2. The measures (behaviour names; objective `Target` and direction)

| name | value | lower is better | default target | reason text |
|---|---|---|---|---|
| `TrackingError` | mean of the enemy rows' retained `Track` samples, **mrad** | ✅ | 15 | `"<v> mrad mean tracking error (<n> samples while the trigger was held)"` / `"no tracking sampled yet"` |
| `BurstDiscipline` | rounds ÷ bursts; a burst = one weapon's rounds at one figure less than `FireControlEvidence.BurstGapSeconds` = **0.4 s** apart | ✅ | 5 | `"<v> round(s) per burst (<n> bursts)"` / `"no burst fired yet"` |
| `ExposureUsed` | mean over the enemies' CLOSED windows of (first hit − `From`) ÷ window length; a closed window with no hit = 1; an open window is not judged | ✅ | 0.5 | `"<v> of an exposure window used before the hit (mean over <n> closed windows)"` / `"no exposure window closed yet"` |
| `ProcedureOrder` | procedure steps (POWER → ARM no earlier than the self-test's end → FIRE after ARM) taken in order ÷ steps taken, from the operated console's recorded press counters | ❌ **higher is better** | 1 | `"<k> of <n> procedure step(s) in order; ARM pressed <x> s before the self-test ended"` / `"no procedure step taken yet"` |

`TrackingError`, `BurstDiscipline` and `ExposureUsed` come from `EngagementEvidence`'s ONE pass (`FireControlEvidence.Compute` is that pass); `ProcedureOrder` watches the console's counters (`ProcedureOrderHost`) — nothing is read twice — and are **null, never 0, when nothing was measured** (Score 0). They sit with the seven engagement indicators in a `macros/evaluation/*` the same way (`{"Name":"TrackingError","Params":{"common":…,"target":…}}`).

For the debrief's own F2 chart you do not need a measure: **the row's ring IS the series** (`row.TrackAt(i).At` / `.Mrad10`), bursts are derived from the `AimedShot`s of that `Target` (`FiredAt` gaps < 0.4 s, same `Shooter`), and a **miss's** place is `FaceX` / `FaceY` — the start line's place on the **hull plane**, mm, x to the shooter's right, y up, from the hull centre (as for a man's miss; a HIT has both 0 and its place is the trace point `PointAt(ShotIndex)`). ⚠ The shot ROW (`/combat/shots`) shows it as **`figureX` / `figureY`** — a figure's row keeps `faceX` / `faceY` null; read the RECORD's `FaceX` / `FaceY` directly. Behind / ahead of a mover is that `FaceX` against the hull's direction of travel as seen from the shooter.

## 3. NOT there yet (read before drawing the page)

| what | why | effect on the F1 / F2 mockup |
|---|---|---|
| ⛔ a trainee in the console seat | no cabin type has the RWS console on the Gunner seat (FC-Q10, the lane lead's / the user's call) | FC-S3's console courses and a real-station debrief of one need it; the records above are all there for a FOOT trainee on a lane (rifle device, the eye) |
| ⚠ `ProcedureOrder`'s steps are fixed POWER / ARM / FIRE | FQ-4's authored order per course is not built | the timeline's procedure band can show the three steps and which were out of order (the measure's reason names the first) |

⭐ Runnable proof for FC-S3's expect rows to copy: `scenarios/tests/fc-vehicle-record` and `fc-nofire-record` (a foot trainee on a lane, an episode course of parked vehicles, derived rows; editor + split cluster) — the `figure` cue reads `windows` · `windowOpen` · `window1From` · `window1To` · `trackSamples` · `trackMeanMrad`.

Everything the mockup draws from records exists: shots with their device / operator, per-target cards (rows, hits, misses, `NoShoot`, `DownAt`), **the visibility band (the exposure windows)**, the tracking chart (the ring), the burst table, the procedure result.
