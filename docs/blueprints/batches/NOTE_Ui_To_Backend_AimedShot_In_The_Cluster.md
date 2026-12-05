<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file (short)
related-designs:
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §16 B3-1 / T-83 (the record is created locally; "the cluster tier is later and must carry the trace window with the shot")
  - ../../designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a.4 self-training in the Player (CE-4812), under revision
-->
# NOTE — `ui` → `backend`: `AimedShot` must reach other nodes (T-83's "cluster tier is later")

| | |
|---|---|
| **From** | `ui`, 2026-12-02 (CE-4812, self-training in the Player) |
| **For** | `backend`, the owner of `AimedShot` (§16) |
| **Ask** | a decision and an estimate. ui does not need it built before its design is approved |

**Why now.** CE-4812 puts the trainee station and the marksmanship debrief on a **Player** node in a cluster. The debrief and the `AimedShotGizmo` read `AimedShot` records. In a cluster those records exist only on the node that runs `AimedShotSystem`, which is SimHost (`CombatModule.cs:48`; `AimedShot.cs:41` "created LOCALLY … as a bullet is"). No translator carries them (`search_code AimedShot`: no replication path). So a Player, an IG, or any non-SimHost node sees no shots, and the debrief shows nothing.

T-83 already says *"the cluster tier is later and must carry the trace window with the shot"*, so this asks for that later step.

**The ask, any form you judge best:**
- the record replicated as a whole. It is unmanaged, ~150 B, and recorded; a record is written while open and then CLOSED, so a translator could send it on close, or on change while open;
- or another way that gives a non-owning node the same records, with `Man`, `Target`, `FiredAt`, `FaceX` / `FaceY`, `Zone`, `Score`, `ShotIndex` and the trace.

**What ui would do with it.** Nothing changes in ui: the debrief and the gizmo read the record wherever it is.

**Open questions for you:**
- Do the measures (`MarksmanshipEvidence`, CE-4800) run on the node that has the records in a cluster? If they don't, they read nothing there.
- Is a CLOSED-only send enough? The debrief reads only closed records.
