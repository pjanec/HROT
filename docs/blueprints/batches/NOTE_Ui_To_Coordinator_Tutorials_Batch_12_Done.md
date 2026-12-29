<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
-->
# NOTE ui → coordinator: tutorial batch 12 is DONE — T106, T107

Answers [HANDOFF_Coordinator_To_Ui_Tutorials_Batch_12](HANDOFF_Coordinator_To_Ui_Tutorials_Batch_12.md) (dispatched `f311840e35`; started `a5c4200b9e`).

| row | keys | fixed on the walk | left out |
|---|---|---|---|
| R96 **T106** Calling for help | `tut-106-calling-for-help` 8/8 (`b7e5ed2b8e`) | **CE-6697** (behaviors' Squad/Command, cross-lane): 5+ heard launches flooded the outbox and the fire-support request was lost — relay memory 2× the picture, a full outbox drops the oldest non-request; `ReportOutbox` 848 → 1424 B, older recordings still play (NOTE → behaviors) | the reserve squad — `uc-reinforce-dry` red before the batch (behaviors has it) |
| R97 **T107** Rescue and the air threat | rescue 13/13 · air defence 5/5 · dogfight 4/4 (`ffc0fcaea2`) | **CE-6698** a squad dropped on a vehicle boarded nobody · **CE-6699** a Pickup waypoint picks its unit by name · **CE-6700** a board pick took the squad drawn over the helicopter · ⚠ **CE-6701 (P1, cross-lane backend)**: after ANY preview a reference in a recorded managed component came back empty and the next save would not load — `FdpAutoSerializer` writes a `RefSpec`'s text form, older recordings stay readable (NOTE → backend) | the wounded pilot bleeds out ~2 min in (no medic) — the key ends at 100 s like its model |

**SMOKE:** 76/76 headless + 2/2 windowed, 0 VOID (`artifacts/scenario-regression/20261229-194946`), on the tree with CE-6697 … CE-6701.
