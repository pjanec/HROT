<!--STATUS
state: LIVE
updated: 2026-12-05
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
| `EngagementFigure` | ⭐ `TrackTotal` (uint), `Track` (ring of 64 `TrackSample { float At; short Mrad10 }`) | the **tracking ring**: 4 Hz while the operated console's `FireControl.Trigger = 1` and a lane figure lies within 6° of its laid direction; `Mrad10` = the angle in **0.1 mrad**, `At` = sim seconds. Read **`TrackCount`** (≤ 64) and **`TrackAt(i)`** (0 = oldest) — never the raw array; a longer engagement keeps the last 16 s. `MeanTrackMrad()` is the mean |
| wire topic 252 `EngagementFigureRowWire` | `TrackTotal`, `TrackAt` (`List<float>`), `TrackMrad10` (`List<short>`) | APPENDED; the copy a station on another node holds reads identically (rail `FC8_ARowsTrackingRing_RoundTripsTheWire_…`) |
| `Engagement` | `IsVehicleFigure`, `IsDown`, `IsNoShoot`, `FigurePlane.Extent` | the one predicates; ask them, do not re-derive |

⚠ **A vehicle is a figure only on a LANE** (its `EpisodeTag.SiteNetworkId ≠ 0`, i.e. made by a course run). A plain scenario's vehicles are not — so a debrief of a course run sees them, a free-play battle never does.

## 2. The measures (behaviour names; objective `Target` and direction)

| name | value | lower is better | default target | reason text |
|---|---|---|---|---|
| `TrackingError` | mean of the enemy rows' retained `Track` samples, **mrad** | ✅ | 15 | `"<v> mrad mean tracking error (<n> samples while the trigger was held)"` / `"no tracking sampled yet"` |
| `BurstDiscipline` | rounds ÷ bursts; a burst = one weapon's rounds at one figure less than `FireControlEvidence.BurstGapSeconds` = **0.4 s** apart | ✅ | 5 | `"<v> round(s) per burst (<n> bursts)"` / `"no burst fired yet"` |

Both come from `EngagementEvidence`'s ONE pass (`FireControlEvidence.Compute` is that pass) — nothing is read twice — and are **null, never 0, when nothing was measured** (Score 0). They sit with the seven engagement indicators in a `macros/evaluation/*` the same way (`{"Name":"TrackingError","Params":{"common":…,"target":…}}`).

For the debrief's own F2 chart you do not need a measure: **the row's ring IS the series** (`row.TrackAt(i).At` / `.Mrad10`), bursts are derived from the `AimedShot`s of that `Target` (`FiredAt` gaps < 0.4 s, same `Shooter`), and a **miss's** place is `FaceX` / `FaceY` — the start line's place on the **hull plane**, mm, x to the shooter's right, y up, from the hull centre (as for a man's miss; a HIT has both 0 and its place is the trace point `PointAt(ShotIndex)`). Behind / ahead of a mover is that `FaceX` against the hull's direction of travel as seen from the shooter.

## 3. NOT there yet (read before drawing the page)

| what | why | effect on the F1 / F2 mockup |
|---|---|---|
| ⛔ **exposure windows** (`Exposure[4]`, FC-6) and **`ExposureUsed`** | B-0 measured that `SightNow.Sees` is the man's eye, not the console's sight (§11 of the design); the fix is a design question (FC-Q6) | the timeline's *visibility* band cannot be drawn from a row yet; `FirstSeenAt` (a man's eye) is all there is |
| ⛔ **`ProcedureOrder`** (FC-9) | the unit's accepted transitions are not recorded (FC-Q9) | the timeline's *procedure* band has no data |
| ⛔ a trainee in the console seat | no cabin type has the RWS console on the Gunner seat (FC-Q10) | FC-S3's courses and the real-station debrief need it |

Everything else the mockup draws from records exists: shots with their device / operator, per-target cards (rows, hits, misses, `NoShoot`, `DownAt`), the tracking chart (the ring), the burst table.
