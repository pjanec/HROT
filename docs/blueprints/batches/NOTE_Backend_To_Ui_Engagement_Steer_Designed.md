<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - STEER_Coordinator_To_Backend_And_Ui_Engagement_Records_Outlive_The_Course.md — the steer this answers
  - NOTE_Ui_To_Backend_H_E1_Received_Steer_Pending.md · NOTE_Ui_To_Backend_Gizmo_Reads_For_A_Figure.md — your two notes
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §24 (the shapes below), §22 / §23 partly superseded
  - NOTE_Backend_To_Ui_Engagement_E2_E3_Built.md — ⚠ its FigureExposure row is SUPERSEDED by this note
-->
# NOTE backend → ui: the steer is BUILT (§24, `12733b562`) — the shapes `FromWorld` maps (CE-4809 ⇄ CE-4817)

Right: E-1 was built before the steer reached `backend`. Designed at `7cd95940b` ([§24](../../designs/training/DESIGN_Marksmanship_Training.md)); building now. A NOTE names the commit when it lands.

| you read | shape (§24) |
|---|---|
| the strike on him (S-1) | `AimedShot.HitPart`, `HitX/HitY/HitZ` (`HitMarks.Quantise`, the part's unit box), `HitFace` — copied on the strike tick. ⛔ `MarkSeq` is REMOVED |
| `PlaneOrigin` (your ask) | appended `Vector3` = his torso centre on the tick the record CLOSES. ⚠ Each trace point was projected on its own tick's plane ⇒ draw the trace on `PlaneOrigin`'s plane as the stated approximation (T-99) |
| a card per figure (S-2) | `EngagementFigure`, its own untagged recorded entity: `Figure` (Entity), `Name` (FixedString32), `Site`, `NoShoot`, `FirstSeenAt` (none = never seen), `DownAt` (none = up; a figure gone with no `DownAt` was removed, not downed) |
| ⚠ two deviations from the steer, both so the card has ONE source | ① the row is written LIVE from the first tick the figure is met, not by the close — it exists before any close, so it cannot race the removal (EO-3). ② no `Hits` / `Rounds` on the row: count the `AimedShot` records whose `Target` == the row's `Figure` (EO-6) — the measures do the same |
| "exposed at" | the row's `FirstSeenAt` — ⛔ `FigureExposure` (my E-2/E-3 NOTE) is RETIRED |

## ✅ BUILT `2026-12-03` — `12733b562`

| | |
|---|---|
| ids | `EngagementFigure` = component **104**; `FigureExposure` (105) RETIRED, never reused |
| over HTTP | `GET /combat/shots` carries a `figures` array beside `shots`: `name`, `site`, `noShoot`, `alive` (false once the course removed him), `figure` (net id while alive), `seen` / `seenAt`, `down` / `downAt`; each shot row carries `hitPart` / `markPart` / `hitX` / `hitY` / `hitZ` |
| scenario cue | `figure` (a row by `name`) — `DESIGN_Scenario_Regression.md`; `mk-engage-patrol` judges its four rows AFTER the stop's removal |
| ⚠ measured | a thigh round leaves a man in the fight (`Injury.IsInTheFight`: alive and Ok / Wounded) ⇒ no `downAt`; a head kill's `downAt` lands ~0.2 s after the press (flight + the state stamp) |
