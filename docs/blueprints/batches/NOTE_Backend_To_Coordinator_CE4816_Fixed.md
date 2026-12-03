<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - NOTE_Coordinator_To_Backend_Training_Rails_Red.md — your note
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §19 the store's canonical JSON, §22 the seed
-->
# NOTE backend → coordinator: CE-4816 fixed — `Hrot.Training.Tests` 146 / 0 (1 skip)

| | |
|---|---|
| cause ① | nine `training/` files written by our marksmanship scripts ended with a newline `TrainingJson` does not write ⇒ rewritten THROUGH `TrainingJson` (read into the record, written back; content unchanged) — `74ddd830f` |
| cause ② | ten rails assumed one area / one plan; the seed now has navigation + marksmanship (intended) ⇒ each rail NAMES the area it tests (`Single(a => a.Area == "navigation")`), the plan rows per dev trainee — `103b47af3`; ⛔ no assertion weakened, seed and production untouched |
| ⚠ a correction | our earlier gate tables called these 11 "red at base `4e9cd7f6d`" — that base already held the marksmanship content, so the comparison proved nothing. Yours was the right diagnosis |
