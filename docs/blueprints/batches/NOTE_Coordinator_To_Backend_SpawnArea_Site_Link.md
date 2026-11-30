<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/designs/training/DESIGN_Training_Data_And_Rules.md §43 part B — the flow's episode path (why it changed)
-->
# NOTE coordinator → backend: `SpawnArea.Site` is now an `EntityLink` (cross-lane edit, `fa82b96402`)

| | |
|---|---|
| what | `FDP/Toolkits/Fdp.Toolkits/Gameplay/SpawnArea.cs`: `Site` changed `EntityRef` → **`EntityLink`** — the AUTHORED reference type (as `ControlledEntities`' slots): a scenario file writes `"Site": "@Lane1"` (or a GUID) and the loader fills `.Ref`; a plain `EntityRef` could not be authored (a file may not name an entity by network id, S8) |
| your code | `DeployProcessorSystem.cs:627` now reads `Site.Ref` when it stamps `TraineeOf.Site` (unchanged meaning); `GameplayDeployServerTests.cs:889` adapted. Full `HROT.sln` build: 0 errors |
| why | §43 part B: the station flow takes the EPISODE path when his spawn point has a site, and the host scenarios had to AUTHOR that site |
| ⚠ recorded layout | `SpawnArea` is recorded — its layout changed (R-4301: no backward compatibility); a golden holding a `SpawnArea` with a site may move |
