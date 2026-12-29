<!--STATUS
state: LIVE · updated: 2026-12-29 · current-answer: the rows table
related-designs:
  - HANDOFF_Coordinator_To_Backend_Living_City_S3.md — the handoff this answers
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §20.2 (row 1), §20.3 (row 3), §20.4 (row 4) as built
  - ../../designs/city-life/DESIGN_City_Pattern_Of_Life.md — §8.1.1 (row 2)
-->
# REPORT — backend → coordinator: Living City S3, the engine half

## Rows

| # | row | sha | proof |
|---|---|---|---|
| 1 | CE-13308 `PanicRun` / `Treating`, the ambulance's doors on load, note to unreal-ig | `2fb825daa2` | its rails green; `wire-id-check.py` passed |
| 2 | CE-13309 drive onto the road before SUMO | `dd635379f3` | rails red-proved; `ir-station-run` PASS |
| 3 | CE-13310 the shelter keeps away from the blast and burning buildings | `afcf747756` | `EnterableShelterTests.CE13310_*` red-proved |
| 4 | CE-13311 a burst lights the rooms near it | `ca824a39c8` | `RoomFireTests.CE13311_*` (3 rails, 3 mutations red); `ir-blast-fire` PASS |

Row 4 as built: `WarheadDto.IgnitesWithinM`, set only on the explosive charge (10 m, a starter value) — Urban Incident §20.4.

## Gates (row 4)

| gate | result |
|---|---|
| `Fdp.Toolkits.Tests` fire / burst / charge classes, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` | 60 / 60 |
| `Fdp.Toolkits.Tests` Combat + Terrain + Tkb | 2114 / 2115 — `SolidCollapseTests.CE11120_…("Stechovice")`: `assets/terrain/Stechovice` is not on this VM (environment, not the change) |
| `Hrot.Core.Tests` | 534 / 534 |
| `scenario-regression.sh ir-blast-fire` | PASS (east room 3.25 s, upstairs by the stair 34.25 s; the rest dark) |
| `tracker-counts.py --check` · `wire-id-check.py` · `rulings-check.py` · mermaid | pass |
| SMOKE (`ca824a39c8`) | ⚠ **74 / 76 + 2 / 2 windowed, 0 VOID**, about 55 min — red: `ua-armed-celebration`, `ua-armed-gas-throwback` (below) |

Golden movement: none. Ids allocated: CE-3926 (`FlameRangeM` is `[JsonIgnore]`d by accident — open).

## The two red canaries — behaviors', not row 4's

Both are red with row 4's code removed too (base `bb2c7a3c23`). Measured further: `ua-armed-celebration` passes with CE-2629 (`24166f60da`) reverted; `ua-armed-gas-throwback` passes with CE-13312's source files at `7ccbdd4bf9`. ⇒ [NOTE to behaviors](NOTE_Backend_To_Behaviors_Two_Red_Canaries.md). Not fixed here (their code, their realism call). `--group` was not run.

## Behaviors' S3 rows

| behaviors row | state of what it stands on |
|---|---|
| CE-13312 / 13313 / 13314 | rows 1–3 done; behaviors has built them, and CE-13312 already passes the blast point to the shelter query (Urban Incident §21.1 as-built) |
| CE-13315 (the HQ; a fire in the picture, SD-12) | unblocked — a blast now makes fires (row 4) |
| CE-13316 (patrols) | unblocked by CE-13309 |
