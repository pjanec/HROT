<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Fire_Control_Training.md — §7 / §7a (F7-1…F7-7), the as-built folded there
  - HANDOFF_Coordinator_To_UI_Fire_Control_Debrief.md — the dispatch (CE-4825, `d9a3b4ed3f`)
  - NOTE_Ui_To_Backend_FireControl_Debrief_Needs_Kind_Plane_Path.md — the two record gaps still open (kind + plane size; the path)
-->
# REPORT ui → coordinator: CE-4825 FC-S2, the fire-control debrief — BUILT; U-2's recorded-run proof waits on FC-S3

Scope frozen at `d9a3b4ed3f`; built on backend FC-S1 (merged at `d96917dd3a`).

**Commits:**

| commit | what |
|---|---|
| `08379093b2` | the shared grading rules (F7-3) |
| `00979492b8` | the model, the controller and the cues |
| `7250e5c7a5` | fidelity round 2 |

## 1. The items

| # | done when (handoff) | as built |
|---|---|---|
| U-1 | a frame rail measures F1's layout | ✅ `FireControlDebriefFrameRail`. It measures the indicator rows (21 px pitch, one right edge for the target column, ✓/✗ by colour), the range map (574 × 320 at the mockup's offset), the cards (one y, height, width and gap) and the timeline lanes (one x, width and height, 22 px pitch). `firecontrol` is registered in `DebriefControllers.Standard()` |
| U-2 | F2 has a frame rail on a recorded run | ⚠ The frame rail places hits and misses at pixels computed independently from `FaceX/Y`, and covers the tracking chart (band, ticks, "pass ≤ 15") and the burst table. ⛔ It runs on hand-built records shaped as FC-S1 built them, **not on a recorded run**: no scenario yet puts a `firecontrol` station debrief on a real course. That is FC-S3 (CE-4826), whose rows can read the cues ui added: `flow(n).debrief.figure(i).bursts · .trackMeanMrad · .windows · .exposureUsed` |
| U-3 | the reuse is named | ✅ The cards come from `EngagementDebrief.FromWorld`, and the record filter is now ONE rule both debriefs call (`EngagementDebrief.TakesRecord`). The rest is reused as named: `DebriefIndicators.Read` (extended with `Target` / `Met` / `TargetText` from `ObjectiveStatus`, which improves the marksmanship and engagement debriefs too), `MalfunctionCards`, the one `TakeReplay` (time − 2 s, never before the run's start), and `FireControlRules` (below). ⛔ No copy |

⭐ **F7-3, done by ui:** `Fdp.Toolkits` `Combat/FireControlRules.cs` holds `BurstGapSeconds`, `SameWeapon`, `OpensBurst` and `WindowUsed`. `FireControlEvidence` / `EngagementEvidence.Compute` call them (a cross-lane edit, backend's `EngagementMeasures.cs`, 5 lines). In the model tests the debrief's numbers EQUAL the measures': 10 rounds in 7 bursts, exposure used 0.58333, tracking mean 32 mrad, the same derived values as backend's `FC6_` / `FC7_` rails.

## 2. Gates (rule 8)

| gate | command | result |
|---|---|---|
| debrief classes, under Xvfb | `xvfb-run -a dotnet test Hrot/Engine/Hrot.Presentation.Tests --no-build --filter "FireControlDebrief\|EngagementDebrief\|MarksmanshipDebrief\|StandardFigure\|AimedShotGizmoRail"` | 41 / 0 / 0 skipped |
| the cue edit | `dotnet test Hrot/Subsystems/Hrot.Editor.Tests --no-build --filter ScenarioChecksTests` | 97 / 0 |
| the routed measures | `dotnet test Hrot/Subsystems/Hrot.SimHost.Tests --no-build --filter "ScenarioRulesTests&(FC6_\|FC7_\|FC8_\|FC9_)"` | 5 / 0 |
| build | the touched test projects | 0 errors |
| 0 B per steady `Draw` | F1, F2, the man view | ✅ in the rail |

**Red-proofs:**
- `OpensBurst`'s gap check dropped ⇒ the burst rails fail.
- The outline's y sign flipped ⇒ the F2 rail fails. The first version checked with the drawing's own map and missed it; it was rewritten.
- `Met` forced true ⇒ the indicator rail fails.

All restored, touched and rebuilt before the final green.

## 3. Fidelity (R-4146) — what differs from the mockup, and why

| deviation | why |
|---|---|
| ~~no path line on the range map; misses labelled over / short / left / right, never behind / ahead~~ | ✅ fixed (CE-4828): paths drawn solid / dotted, misses behind / ahead |
| ~~a target never fired at is not on the map~~ | ✅ fixed (CE-4828): its position is its path |
| ~~the target's kind is inferred and the plane size may be unknown~~ | ✅ fixed (CE-4828): the row's `Kind`, the record's `PlaneW/H`; the labelled default box remains only for a 0 × 0 (old) record |
| no procedure row on the timeline | the procedure's steps are fixed and only their result is recorded, not each step's time (backend §3) |
| no stoppage band in a render | it is wired to `MalfunctionCards`; the sample world has no stoppage |
| no buildings on the map; no selected-card highlight; ids are positional (T1…, N1…) | cosmetic: buildings are not in the records, and the course names no ids |
| the station's buttons (Repeat / Watch replay / Next) | ⛔ out of scope: R-4151, the station frame is context |

**Side by side:** rendered by `FireControlDebriefFrameRail` (`HROT_RAIL_SHOTS=<dir>`); shown in chat, not committed.

## 4. Found

**CE-6514** (filed): a debrief card matches a record to its target by entity only, while the measures also match by origin network id. On a station that holds copied records, a card could show 0 rounds while the indicator counts them. Unmeasured.
