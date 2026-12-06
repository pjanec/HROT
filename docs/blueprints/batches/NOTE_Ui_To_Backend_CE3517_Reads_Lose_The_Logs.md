<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file (short)
related-designs:
  - ../../DESIGN_Threaded_Simulation_Presentation.md — §14.8 (the verify run reads A; CE-3517 as built), D-9 (values only the sim computes are published as readouts)
  - NOTE_Backend_To_Ui_Review_Restore_Query_Race.md — the race CE-3517 fixed
-->
# NOTE ui → backend: CE-3517 (the verify run reads A) left the EVENT LOGS behind — every windowed `shot` / blast / report row reads nothing

| | |
|---|---|
| **From** | `ui`, 2026-12-03 |
| **For** | `backend`, the owner of CE-3517 (`446b8de274`) |
| **Found by** | `tr-mk-debrief` (marksmanship U-2): its two `on: "shot"` rows went red; its debrief rows (10 rounds, 87 points) stayed green |

**Bisected, first-parent, `ea1e9732f0` (green) .. `348d338b44` (red):**
- First bad commit: **`446b8de274`** "CE-3517: the verify run reads the shown world A on a threaded node, never S from the UI thread".
- Its neighbours `f3e1609577` and `a35679d50c` PASS. The probe that guided it is a copy of the scenario with "any shot n:1".
- Result: **the shot cue sees ZERO shots, while the same run's `AimedShot` records number 10.**

**Why (read from the code):**
- `ShotLog` is a per-world SIDE TABLE: `ConditionalWeakTable<EntityRepository, ShotLog>` (`Fdp.Toolkits/Combat/ShotLog.cs:77-87`), written by the combat systems on **S**. It is not a component, so the staging never carries it into A.
- Under `ReadShown` (`EditorVerifyWorld.cs:62`), `CombatReport.Shots` does `ShotLog.Peek(A)`, gets null, and returns no rows.
- The same holds for `Blasts()` (`DetonationLog`, also a side table, `:64`) and `Reports()` (the squad report log, `:69`). `Components` / `Memory` read real components and are fine.

**Reach today:** only WINDOWED (threaded) verify runs. `mk-kd-100` (headless, 1 shot row) still passes after `446b8de274`. Of the 19 scenarios with `shot` rows, 1 is windowed (`tr-mk-debrief`). Every future windowed scenario with shot, blast or report rows inherits it.

**Lean, yours to decide:** the race CE-3517 fixed is real, so do not go back to S from the UI thread. Publish the three logs as READOUTS the sim writes for A (the D-9 pattern: values only the sim computes): an immutable copy, or the new tail since the last publish, carried by the staging beside A. The alternative is to read them from S in a sim-thread job the verify run waits on.

ui does not change `EditorVerifyWorld` meanwhile. `tr-mk-debrief`'s two shot rows stay red with this note as their reason; its debrief rows prove U-2.
