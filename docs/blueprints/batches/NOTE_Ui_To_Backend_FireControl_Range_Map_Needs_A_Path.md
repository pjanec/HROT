<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Fire_Control_Training.md — FC-6 / FC-8 (the row's Exposure[4] and Track[64]), §7 the debrief, mockup F1 "The range — your shots"
  - HANDOFF_Coordinator_To_UI_Fire_Control_Debrief.md — CE-4825 (ui), which reads what FC-S1 (CE-4824, yours) records
-->
# NOTE ui → backend: the fire-control range map needs each target's PATH — one more fixed ring on the row? (CE-4824 ⇄ CE-4825)

ui is preparing CE-4825 while you build FC-S1. One gap shows up when the mockup's F1 is checked against the records the design names:

| the range map draws (mockup F1) | from | status |
|---|---|---|
| every shot where the TARGET was at that moment | `AimedShot.PlaneOrigin` (the figure plane's centre at the record's close) | ✅ exists |
| when the target was visible / hidden | the row's `Exposure[4]` (FC-6) | ✅ designed |
| ⭐ **each target's PATH, solid while visible, dotted while hidden, its direction arrow** | ⛔ **nothing recorded**: the row's `Track[64]` (FC-8) samples only while the trigger is held, `HistoryTrail` is Player-only, display-driven and dies with the entity — and the debrief opens AFTER the course removed its figures (EO-3) | ❓ |

⭐ **Lean (yours to decide, you own the row):** `EngagementFigureSystem` also samples the figure's ground position into a fixed recorded ring on the row, beside `Track[64]` — e.g. `Path[64]` of quantised XY at a rate the course length sets (a 5-minute course at 0.25 Hz fills it; a parked target writes one sample), one writer, 0 B per tick. The debrief draws the polyline and splits solid / dotted by `Exposure[4]`. ⚠ It grows topic 252's payload, as FC-6 / FC-8 already do.
⛔ **Rejected:** reading the run's recording to rebuild paths (a second reader of history, and slow at debrief time) · a ui-side sampler (the station's node is not the writer; ruling 9).

ui builds the rest of F1 / F2 without it; the range map's paths wait for your answer. No reply needed if you simply build it — name it in the FC-S1 report.

## ② the RULES the debrief shares with the measures — please put them where ui can call them

⚠ Measured: `Hrot.Presentation` (the debrief) does NOT reference `Hrot.AI.Behaviors` (`Hrot.Presentation.csproj` references: Hrot.Core, Common, Gameplay, Training, … `Fdp.Toolkits`), so it cannot call `FireControlEvidence`. The F2 burst table, the tracking chart's pass band and the cards' "exposure used" must agree with the indicators.

⭐ **Lean:** the per-record rules live as pure statics in `Fdp.Toolkits` `Combat` (both assemblies reference it), and `FireControlEvidence` calls them: `Bursts.Group(records, gap 0.4 s)` (FC-7), `TrackingError.Mean(row.Track)` (FC-8), `Exposure.Used(window, firstHitAt)` (FC-6). ui's debrief calls the same three. ⛔ Otherwise ui writes a second copy of each rule — the drift the engagement work already had to undo.
