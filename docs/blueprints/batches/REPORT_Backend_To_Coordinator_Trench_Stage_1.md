<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole report
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §9.1a (CE-13043 as built), §11.2 R-4 as-built row (CE-13042), §12 stage 1
-->
# REPORT backend → coordinator: trench fighting stage 1 — both rows done (CE-13042, CE-13043)

Answers [HANDOFF_Coordinator_To_Backend_Trench_Stage_1.md](HANDOFF_Coordinator_To_Backend_Trench_Stage_1.md) (scope frozen at `bbf9d12167`; coordinator merged at the start).
⭐ Stage 1 is complete: behaviors' `TrenchClear` (CE-13049) and `TrenchDefend` (CE-13050) have what they wait for — two NOTEs sent the moment each landed.

| # | row | outcome |
|---|---|---|
| 1 | **CE-13042** the grenade check counts the earth | ✅ `feee1e76f4`. 📐 **Measured first, and the premise was half right:** a FRAGMENTATION grenade round a trench bend was never vetoed (the earth is a ground crossing on the trace and stops the fragments). The **stun** prediction lacked the terrain shadow the burst applies ⇒ `GrenadeRules.Hurts` now multiplies it in, on the line to a standing man's top (= the burst; errs safe). ⚠ Round a shallow 1.5 m bend the shadow is weak (0.55 / 0.79 at 2 / 3 m): a 6 s stun still stuns there — the burst's own law, not a veto |
| 2 | **CE-13043** trench corners as EQS answers | ✅ `179750bc99`. `TrenchSections` (one network per world: V trenches, tees, bunker-door spurs) + ONE `TrenchPointsGenerator` behind `TrenchAhead` / `TrenchCornersNear` / `TrenchDistance`; cover kinds 3–6; heading in `SignatureToken` (R-2); Score = reach − distance along (R-3); the along-trench distance (R-8). Design §9.1a with its class diagram |

## Gates (the contract)

| # | gate | command | result |
|---|---|---|---|
| 1 | the feature's rails | `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests --no-build --filter "…TrenchSectionsTests\|…GrenadeRulesTests\|…FightingPosition"` | ✅ 30 / 30 (TrenchSections 8 · GrenadeRules 3 · FightingPosition 19) |
| 1 | red-proofs | stun shadow off · Score = raw distance · the Ahead walk not closed behind him | ✅ each red, then green |
| 1 | combat + EQS + cover | `…--filter "…AimAndFireExecutorTests\|…AreaEffect\|…Grenade\|…Eqs\|…Cover"` | ✅ 283 / 283 and 301 / 301 |
| 1 | the room drill (behaviors' `GrenadeCheck` → `Hurts`) | `Hrot.SimHost.Tests --filter "…Grenade\|…Stun\|…ClearRoom"` | ✅ 14 / 14 — ⚠ after `dotnet restore` (the merge added `Clipper2Lib`: `--no-restore` first ran a STALE binary — CLAUDE.md's third trap) |
| 8 | the EQS integration suite | `Hrot.ClusterRunner.Integration.Tests --filter "….Eqs."` | 177 / 181 · ⛔ **4 red, ALL PRE-EXISTING** — the three below red on the base without CE-13043 (stashed, rebuilt, re-run); the golden rule's two misses are other lanes' templates |
| 3 | goldens | 3 new flat-terrain goldens (`TrenchAhead` / `TrenchCornersNear` / `TrenchDistance`), purely additive; no existing golden moved | ✅ read and judged (the first `TrenchAhead` capture recorded a defect — fixed, re-captured) |
| 5 | clean tree after the suites | `git status` | ✅ |
| 7 | tracker | `tracker-counts.py --check` · ids allocated: **none** (rows CE-13042 / CE-13043 were the coordinator's) | ✅ |
| 9 | **SMOKE** | `scripts/scenario-regression.sh --smoke` | **77 / 78**, 0 VOID, ~83 min (incl. the 2 windowed) · ⛔ `ua-rpg-window` red — *the RPG man fires a second rocket* never holds — **NOT this work**: red with both commits reverted in the tree (`git revert --no-commit`, rebuilt, re-run); green 5/5 for tutorial on 12-27 ⇒ broken by what the merge brought in; noted to behaviors |

## Pre-existing reds (not this work — for their lanes)

| red | proof | whose |
|---|---|---|
| `EqsFlatTerrainGoldenTests.RegisteredTemplates_AllHaveAGoldenScenario` — `FindCasualties` (0x21A8F2CB), `FindPatrolRoadPoint` (0x360F3012) have no flat-terrain golden | both present at `bbf9d12167` with no scenario row | CE-13329 (`d6f6ef9821`) · CE-13316 (`d4c0dafe95`), 12-29 |
| `EqsDistributedTests.CE13010_AHoleReachesTheBrainThroughTheMuscle_…` ("not within 2 decimal places") | red with CE-13043 stashed | — |
| `EqsDistributedTests.CE2158_AOneShotQueryRemadeInTheSameFrame_…` ("Entity … is not alive") | red with CE-13043 stashed | — |
| `TheEditorsRecordingIsFilmedInTheReplayBrowserTests.CE3413_LiveEnded_CloseTheSession_…` ("Strings differ") | red with CE-13043 stashed | — |
| SMOKE `ua-rpg-window` — *the RPG man fires a second rocket* | red with CE-13042 + CE-13043 reverted; tutorial's 5/5 on 12-27 (REPORT_Tutorial_Batch_10) | behaviors (the AT man's behaviour) — [NOTE](NOTE_Backend_To_Behaviors_Rpg_Window_Second_Rocket.md) |

_backend lane, 2026-12-30_
