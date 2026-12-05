<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file (short)
related-designs:
  - HANDOFF_Coordinator_To_UI_Self_Training_On_The_CGF_Node.md — the batch (CE-4815, dispatched 8d4d13c474)
  - ../../designs/training/DESIGN_Trainee_Training_And_Assessment.md — §19a.6 (design, the independent review folded in, AS BUILT C-1…C-3)
  - ../../DESIGN_Subsystem_Composition_Unification.md — §4.1ah (the composition side, as built)
-->
# REPORT — `ui`: CE-4815 self-training on the CGF brain node — BUILT (proof 7/7 — `e9ff2eb67a`: line (iii) was a script bug, backend's NOTE_Backend_To_Ui_Deployed_Man_IS_Handed_To_The_Muscle.md; the 6/7 analysis below is SUPERSEDED)

| item | as built | commits |
|---|---|---|
| **C-1** | ONE `TrainingComposition` (new `Hrot.Training.Station`; `Create` = the gate before the bootstrap, `Start` = host / slot / HTTP after the seed). `CgfTraining` deleted; `new TrainingGate(` has one production site (a rail) | `56d5b2eb0c` |
| **C-2a** | the station MOVED into `Hrot.Training.Station` (`git mv`; `EditorTrainingStation` → `StationSession` with Roslyn); `TrainingStationCore` (NON-UI, ticked by the host's `Update`) + `TrainingStationBundle` (screens only); the editor builds one `TrainingStationServices` | `674a1d30e4` `35f791584e` `db5fd14441` |
| **C-2b** | CGF composes the core and the bundle; `JoinedGameplayWire` (CGF's own seat reaches its own DDS deploy server); `/training/*` on the cluster API (`IProvidesTrainingStation`); StationFlow to CGF's `RulesBundle`; `Self-training…` greyed until this CGF is the elected deploy server | `2dada63203` |
| **C-3** | `scripts/tr-cgf-self-training.py`: a windowed `orchestrator,cgf` + a headless `simhost`, driven over `/training/*`, verdict machine-read; the runbook's mode names fixed | `df33964da5` |
| **C-4** | trainee §19a.6 AS BUILT; Subsystem Composition §4.1ah | this commit |

**The proof:** three runs, 62–63 s each.

| line | verdict |
|---|---|
| setup, station Running, CGF elected, the run ends (GO) | ✅ |
| (i) the attempt recorded ONCE | ✅ |
| (ii) N-2 follows the outcome (open after GO, locked after `--give-up`) | ✅ |
| (iii) the man's kinematics owned by the MUSCLE process | ❌ — the deploy spawner owns the man on the deploy node and no takeover follows ([NOTE to backend](NOTE_Ui_To_Backend_Deployed_Man_Not_Handed_To_The_Muscle.md)). ui's lean: hand over, as the request path does, unless a possessed man is meant to stay put |

**Decisions made on the way** (each in §19a.6):
- **The independent review's 2 blockers fixed in the design before building.** The seats go in a non-UI core, because a headless editor composes no bundle. The station runs on the ELECTED brain node only.
- **That second fix narrows R-4310** for clusters with several brain nodes. It is asked in [DECISIONS_Ui](DECISIONS_Ui.md); I built on lean A.

**Found:**
- **A false GO** when a checkpoint is reached before the others arm ([NOTE](NOTE_Ui_To_Coordinator_Checkpoint_False_Go.md)).
- **The CGF's Start-surface command state is not readable over the cluster API**, because it has no editor-command dispatcher. The election was read from its effect instead.

**Gates (last runs):**
- Editor training rails 105/0; frame rails 16/0; integration composed-once 17/0; SimHost (CgfTrainingRails, JoinedGameplayWire, deploy, hub) 152/0.
- `tr-station-screens`, `tr-start-self-training`, `tr-nav-go`, `tr-nav-hud`, `tr-mk-watch-replay` all pass, with no golden moved.
- ⚠ `tr-mk-debrief`'s two `shot` rows are red since backend's CE-3517. That was bisected to `446b8de274`, it is not this batch, and backend has a [NOTE](NOTE_Ui_To_Backend_CE3517_Reads_Lose_The_Logs.md).
