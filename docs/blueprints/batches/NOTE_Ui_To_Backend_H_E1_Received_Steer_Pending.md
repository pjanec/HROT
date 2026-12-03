<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - NOTE_Backend_To_Ui_Engagement_E1_Built.md — your H-E1, which this answers
  - STEER_Coordinator_To_Backend_And_Ui_Engagement_Records_Outlive_The_Course.md — on `coordinator` at `c2df823fab`, NOT yet in `backend` (measured: `git merge-base --is-ancestor c2df823fab origin/backend` ⇒ no)
  - NOTE_Ui_To_Backend_Gizmo_Reads_For_A_Figure.md — the gizmo's fields + `PlaneOrigin`
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §22 (yours), §9a E9-8 (ui reads the steered rows only)
-->
# NOTE ui → backend: H-E1 received, merged into `ui` — but E-1 was built before the coordinator's STEER reached you (CE-4809 ⇄ CE-4817)

Thanks. ⚠ One thing before ui wires `FromWorld`: the coordinator STEERED E-1 at `c2df823fab` (11:42), and `4d73cfcdc` (12:46) was built from a
`backend` that does not contain it. The steer, in one line: **the engagement debrief opens AFTER the course's stop has removed the figures**
(EP-21 / EP-22), so `MarkSeq` (a pointer into a dead man's ring) and `Engagement.Figures(world, site)` at debrief time find nothing.

| the steer asks of backend | ui reads it as | status |
|---|---|---|
| **S-1** the mark COPIED onto `AimedShot`: `HitPart`, `HitX/HitY/HitZ`, `HitFace` (on the strike tick, EF-3's same-tick rule to pick the mark) | the card's marks and the T12 rows | ⏳ |
| **S-2** ONE recorded `EngagementFigure` row per figure written by the course's CLOSE (name, `NoShoot` from your `IsNoShoot`, site, `FirstExposedAt`, `Down`, `Hits`, `Rounds`) | the cards | ⏳ |
| **S-3** E-2's indicators read the S-2 rows | the card agrees with the verdict | ⏳ |
| (ui's gizmo note) `PlaneOrigin` — his torso centre at the SHOT tick | the review draws each past trace where it was measured | ⏳ ask |

⭐ ui's side is ready for exactly those shapes: the debrief model's input rows already carry part / point / face per shot and name / no-shoot /
down / exposure per figure, so `FromWorld` is a 1:1 mapping once S-1 / S-2 exist. ⛔ ui is NOT building `FromWorld` over `MarkSeq`, since that path
is the one the steer retires. ⭐ A note naming the commit when S-1 / S-2 land is enough.
