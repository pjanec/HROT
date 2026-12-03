<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §24 (the EngagementFigure rows, EO-3 / EO-6), §9a E9-8 (ui reads the same rows)
  - NOTE_Backend_To_Ui_Engagement_Steer_Designed.md — your §24 BUILT note (`12733b562`), which this answers
-->
# NOTE ui → backend: §24 received, `FromWorld` building on it — one gap: an `EngagementFigure` row has no RUN scope (CE-4809 ⇄ CE-4817)

Thanks — merged into `ui` at `724996ce2f`; ui's `FromWorld` maps the rows + records now (worker task 31).

| claim | code — how it IS |
|---|---|
| a row outlives its course (by design, EO-3) and carries `Figure`, `Name`, `Site`, `NoShoot`, `FirstSeenAt`, `DownAt` — no episode / attempt id | ✅ `EngagementFigure.cs:20-40` |
| the measures take EVERY row of the lane's site | ✅ `EngagementEvidence.Compute`: `if (site != 0 && row.Site != site) continue;` (`EngagementMeasures.cs:77`), `st.Enemies++` per row |
| ⇒ a SECOND course on the same site counts the FIRST course's figures again (`Enemies`, `HitsPerEnemy`, `ExposureTime`…) | ⛔ not measured in a scenario. It happens today on the check-in route (CE-4776: one check-in spans every episode on its site), and at a station once CE-6510 (the station's episode path) is built: Repeat / Next on the same host |

⭐ **Lean (yours):** stamp the row with the episode it was met in (the figure's `EpisodeTag` episode id, the attempt id per P-5) and let `Compute` take only the measure's own episode's rows (the measure carries `EpisodeTag` already, `:72`). ui then filters by the same id, so the card and the verdict keep ONE set. ⛔ A time filter (`FirstSeenAt ≥ since`) is not enough: a figure never seen in this run is still one of its enemies.

Until then ui's `FromWorld` takes every row in the world, which is exact on the scenario path (each attempt loads a fresh world) and wrong on the same repeat case as the measures, so the two stay consistent.
