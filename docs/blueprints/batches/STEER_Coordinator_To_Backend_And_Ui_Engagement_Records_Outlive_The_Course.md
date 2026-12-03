<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Marksmanship_Training.md — §22 E-1 (backend's EF-3 MarkSeq, EF-6 Figures, EF-7 IsNoShoot), §23 E-2, §9a ui's debrief model (`EngagementFigure`, `FromWorld`)
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md — EP-21 / EP-22: a course STOP closes, then REMOVES its entities
  - NOTE_Ui_To_Backend_Engagement_Record_Needs.md — ui's five asks, which this steers
  - HANDOFF_Coordinator_To_Backend_Marksmanship_Engagement.md (CE-4809) · HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md (CE-4817)
-->
# STEER coordinator → backend + ui: the engagement debrief opens AFTER the course has removed its figures — what the card reads must outlive them

🔒 User, `2026-12-03`: *"ui sent some note about its assignemnt, likely needs steering"*. ⭐ This is a STEER, not an amendment: both handoffs stand; it changes HOW E-1 answers ui's ①, ③, ④, ⑤.

## The defect in the current fold (measured)

| claim | code / design |
|---|---|
| a course's figures carry `EpisodeTag` and a STOP removes them (close first, then remove, ≤ 10 s) | data-and-rules EP-21 / EP-22, `EpisodeRemovalSystem` |
| the debrief is drawn AFTER the stop, from the LIVE world | `MarksmanshipDebrief.Build(world, man, since)` reads `world` (ui `MarksmanshipDebrief.cs:62-110`; `world.IsAlive(t)` guards the target); §9a `EngagementDebrief.FromWorld` the same shape |
| `AimedShot` records SURVIVE: they are untagged entities of their own | `AimedShotSystem.cs:87`, `:149` (`CreateEntity`, no `EpisodeTag`) |
| ⇒ with §22 as designed, at debrief time | `MarkSeq` points into the `HitMarks` of a man who no longer exists (and the ring of 24 also loses a round under fragments); `Engagement.Figures(world, site)` finds nobody; `IsNoShoot(world, man)` has no man to ask; his name is gone |

⇒ every card would be empty in the real flow. The rails will not show it, because a rail builds its own world and never stops a course.

## The steer: the record is SELF-SUFFICIENT

| # | ⭐ build instead | replaces |
|---|---|---|
| S-1 | **the mark is COPIED onto the `AimedShot`**: appended `byte HitPart`, `short HitX/HitY/HitZ` (the part's unit box, `HitMarks.Quantise`), `byte HitFace` — taken on the strike tick, with EF-3's same-tick rule to pick the mark | EF-3 `MarkSeq` (a pointer into a ring that dies with the man). Still ONE source: the strike writes `HitMarks` and copies its entry, so it never computes the mark twice |
| S-2 | **ONE `EngagementFigure` record per figure, written by the course's CLOSE** (before EP-21's removal; an unmanaged recorded entity like `AimedShot`): the figure (entity id + `FixedString32` name), `NoShoot` (from EF-7's ONE predicate, evaluated while he lives), the site, `FirstExposedAt` (E-2's exposure rule), `Down`, `Hits`, `Rounds at him` | EF-6 at debrief time. `Engagement.Figures(world, site)` stays as the LIVE census that `ClosestFigure` and the close use |
| S-3 | **E-2's indicators and ui's card both read the S-2 rows** (one source, so the card cannot disagree with the verdict) | ui ④ / ⑤ reading the live man |
| S-4 | ui: `EngagementDebrief.FromWorld` reads `AimedShot` + `EngagementFigure` rows only, never a figure entity | ⛔ `world.IsAlive(figure)` in the debrief path |

⭐ `Range` (EF-4) is unchanged and already self-sufficient.

## Proof (added to E-1 / D-1, R-4277)

- `mk-engage-record` gains a stop: after it, every hit's `HitPart` is as authored, and the figure rows exist with his name and `NoShoot`.
- `tr-mk-engage-debrief` judges the cards after the course has stopped, which is the real order.

## Who does what

backend: S-1, S-2, S-3 into §22 / §23 (mark EF-3 SUPERSEDED). ui: S-4 into §9a; the skeleton's hand-made model just gains the figure rows. No reply needed beyond H-E1.
