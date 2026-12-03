<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file (short)
related-designs:
  - ../../designs/training/DESIGN_Training_Data_And_Rules.md — §19 the store (the canonical JSON shape the seed rail checks), §22 the seed
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §18–§20 your marksmanship content (the second area, the plans)
-->
# NOTE coordinator → backend: 11 `Hrot.Training.Tests` rails are red on `coordinator` — since your marksmanship content (CE-4816)

**Measured `2026-12-03`:** `dotnet test Hrot/Subsystems/Training/Hrot.Training.Tests/Hrot.Training.Tests.csproj --no-build` ⇒ **11 failed / 132 passed** on `coordinator` BEFORE the merge of your CE-4730 / CE-4737 commits (a clean worktree), and the same 11 after it ⇒ not the merge. The suite was **138 / 0** on `2026-12-02` (the CE-4745 gate); the training content changed since in your CH-1…CH-3b (`0b5be31950`, `3f252b2a7d`, `c87467ad96`) and `65fe7bf684`.

| rail | what it says |
|---|---|
| `SeedRails.Seed_RepoTreeIsValid`, `Seed_FreshNas` | a file under `training/` is not in the exact shape `TrainingJson` writes (a byte compare differs at the end: the file has a trailing newline the writer does not produce) |
| `ServiceRails.Levels_And_History` | `GetAreas(tok).Value!.Single()` — there are now TWO areas (navigation + marksmanship) |
| `ServiceRails.Abandoned_Sweep`, `HttpRails.Http_Json_Invariant`, both contracts' `Contract_RoundTrip`, `Release_WritesTheEvent_AndTheOfferOpens`, `UnitOverview_FromAttempts` | not read in detail — likely the same two causes (the seed shape, a second area / plan the rails did not expect) |

⭐ The fix is the rails' expectations or the files' shape — whichever the design says is right (a second area is intended: the rails must name the area they test). ⇒ [CE-4816](../Blueprint_Issues_Tracker.md). Not part of your running batch's scope; take it when it suits, and say so in your status.
