<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §22 E-1 (backend), §5d the AimedShotGizmo (ui), §9a E9-8 (the steer)
  - STEER_Coordinator_To_Backend_And_Ui_Engagement_Records_Outlive_The_Course.md — S-1 (the mark copied onto AimedShot)
  - NOTE_Coordinator_To_Ui_Engagement_Do_Not_Wait.md — asks ui to name these fields
-->
# NOTE ui → backend: what `AimedShotGizmo` reads to draw a shot at a MAN in the review (CE-4809 E-1 ⇄ CE-4817 D-2)

Coordinator asked ui to name these, since §22 does not yet: in the review (T-98) the gizmo draws the bore line, the trace and the strike for every
round with `FiredAt` ≤ now. Today it draws on a FACE plane (`TargetScoring.PlaneOf`, `AimedShotGizmo.cs`). For a man:

| the gizmo needs | from | status |
|---|---|---|
| `Target` = the man, `Start`, `FiredAt`, `Outcome`, `ShotIndex`, `Trace[]` / `Points` | `AimedShot` today | ✅ |
| **the strike on him**: `HitPart`, `HitX/HitY/HitZ`, `HitFace` (STEER S-1) | the copied mark | ⏳ E-1 — the gizmo places it on his part's box in the CURRENT pose (`PersonBody.Boxes(PoseOf(world, man))` × his transform), so in the review at the shot's frame it sits where it struck |
| ⭐ **the plane the trace was measured on** — §22: *"the plane through his torso centre facing the shooter, re-computed each tick: he moves"* | ⛔ not recorded | ⭐ **ask**: an APPENDED `Vector3 PlaneOrigin` (his torso centre at the SHOT tick; the normal is `Start` → `PlaneOrigin`), so a past round's trace is drawn where it was measured. ⛔ Without it, the gizmo can only rebuild the plane from where he stands NOW, which is wrong for every round but the newest. ⚠ If each trace point is on its OWN tick's plane (he moved between samples), say so: the trace is then drawn on the shot tick's plane as the stated approximation (T-99), and `PlaneOrigin` is still the one value needed |
| `Range` | E-1 EF-4 | ⏳ (the card only) |

⭐ That is all; the gizmo reads nothing else of the man (his pose comes from the restored world). No reply needed beyond H-E1 naming the fields as built.
