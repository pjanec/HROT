<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: §1 the items
stale-below: none
related-designs:
  - ../../designs/training/DESIGN_Fire_Control_Training.md — THE design this builds (FC-S1), approved R-4311
  - ../../designs/training/DESIGN_Marksmanship_Training.md — owns AimedShot and the engagement family this extends
-->
# Backend — FC-S1: fire-control training, the records and the measures (CE-4824)

**Dispatched at `d9a3b4ed3f`. Scope FROZEN there; later documents are FYI only.** A later document that invalidates an item ⇒ stop that item and report.

⭐ **When:** after your current split-reds batch, and in your queue ([HANDOFF_Coordinator_To_Backend_Queue_After_Split_Reds.md](HANDOFF_Coordinator_To_Backend_Queue_After_Split_Reds.md)) **after G-3 and before G-4** — G-4's movers (M-7) reuse the `TrackingError` this writes once.
⭐ **Design:** [DESIGN_Fire_Control_Training.md](../../designs/training/DESIGN_Fire_Control_Training.md) — build §3 FC-2 … FC-10 against §4's three diagrams; report what matches and what deviates, and fold the as-built back into the design.

## 1. The items

| # | design | what | done when |
|---|---|---|---|
| B-0 | §2 the ⛔-assumed row | ⭐ FIRST: does `SightNow.Sees` see through a console's sight (the trainee in the RWS operating seat)? | a rail answers it; if NO, stop B-3 and report the fix you propose |
| B-1 | FC-3, FC-5 | `Engagement.Figures` / `IsMan` / `IsFigure` / `IsNoShoot` grow a VEHICLE arm; `FigurePlane` sizes from the entity (a vehicle's hull side extent and height) | rails: a lane vehicle is a figure, the shooter's own is not; a person's plane unchanged (0.8 × 2.0) |
| B-2 | FC-2 | a round fired through a fire-control device records `Device` = the console, `Man` = its operator | a rail on a console shot at a vehicle |
| B-3 | FC-4, FC-6 | the row: vehicle `DownAt` (disabled), up to 4 exposure windows `(From, To)` | rails incl. a vehicle seen twice |
| B-4 | FC-8 | the tracking ring: 64 samples at 4 Hz while `FireControl.Trigger = 1`, declared read of the console | rail + the parallel checks |
| B-5 | FC-7, FC-9, FC-10 | `FireControlEvidence` (on `EngagementEvidence`, 0 B per steady tick) and the measures `TrackingError`, `BurstDiscipline`, `ExposureUsed`, `ProcedureOrder` | measure rails; `GC.GetAllocatedBytesForCurrentThread` = 0 over a steady frame |
| B-6 | §4 module diagram | the row's growth on topic 252 (`dtEngagementFigureRow`) | a split-tier rail: a station on another node reads the same row |

⛔ FC-14 / R-4302: no guided round in anything you build here. ⛔ No new record type (FC-2).

## 2. Scenarios
The §8 scenarios are FC-S3's (coordinator, CE-4826) and need these measures — ⭐ report the measure names and the row fields as built, so the expect rows match.

## 3. Gates
The gate report contract (CLAUDE.md rule 8), with row 8: the engagement family's own suites (marksmanship engagement rails, `mk-engage-*` scenarios) must stay green — they are this change's integration suite. Parallel checks on B-4 / B-5.
