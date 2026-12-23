<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: §2 the queue table
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Drone_Bug_Sweep.md — the handoff this answers
  - PROTOCOL_Autonomous_Lanes.md — the overnight rules
  - STATUS_Ship_Queue.md — the OTHER bug lane; the claim rule keeps us apart
-->
# STATUS — drone lane, the old-bug sweep (46 behaviour / scenario reds)

**Handoff**: [HANDOFF_Coordinator_To_Drone_Bug_Sweep](HANDOFF_Coordinator_To_Drone_Bug_Sweep.md), scope frozen at `6c4cbb7ec9` + `e76e738e1a`.
**Branch** `drone`. **Id block** `CE-15000`–`CE-15999` / `R-15000`–`R-15999`; next free **`CE-15002`**.
**Self-wake-up**: `drone self-wake-up`, hourly, `trig_01M9uuyi8oJ1wSZxQmxzXVv4` — ⛔ never delete (R-4292).

## 1. Where I am

| | |
|---|---|
| merged before start | `coordinator` `ship` `behaviors` `backend` `ui` `terrain` `aero` `unreal-ig` → pushed `c7076e5bf5` (two tracker conflicts, both sides kept) |
| all 46 rows CLAIMED | `🔨 IN WORK by drone 2026-12-22` in the tracker, pushed before any code (handoff rule ②) |
| in progress | **wave A — validity**: 31 scenarios running (`NO_BUILD=1 JOBS=3 OUT=artifacts/scenario-regression/drone-waveA scripts/scenario-regression.sh <31>`), ClusterRunner built green (0 errors, 2:56) |
| in progress | **wave B — rails**: a Sonnet worker is running the CE-2566 / CE-2561 / CE-8334 rails on the merged tree |
| no overlap with ship | ship's handoff names 81 ids, mine 46 — `comm -12` is EMPTY, so the two lanes cannot collide |
| graph | ⚠ indexing ABORTED TWICE — `aborted_previous_preserved`, *"files changed while the run was in flight"*: the lane merges, then the regression writing into `artifacts/` and my own commits. Third attempt runs against a QUIET detached worktree at `fc4146109b` (`/tmp/.../idx-tree`, 426 MB). Until it is up every claim here is grep + the design corpus, graph unconfirmed, and `check_index_coverage` is not available through the CLI at all |

## 2. The queue

Legend: ⏳ not started · 🔄 running · ✅ closed (passes — evidence) · ⚠ re-described · 🔨 fixed (sha) · ⛔ skipped (why) · 📝 decision written

| # | row | scenario / rail | state | evidence |
|---|---|---|---|---|
| 1 | CE-2564 | pc-defend-house | ⏳ | marked FIXED 2026-12-14 — verify then close |
| 2 | CE-2565 | pc-defend-house | ⏳ | marked FIXED 2026-12-14 — verify then close |
| 3 | CE-2566 | `HitModelTests.CE2566_*` | ✅ | **CLOSED** — 1 passed; fixed by `58111f39e0` |
| 4 | CE-2567 | pc-defend-house | ⏳ | marked FIXED 2026-12-14 — verify then close |
| 5 | CE-4630 | bt-doors (--mode all) | ⏳ | already "NOT REPRODUCED" |
| 6 | CE-4665 | pc-corridor-fight / uc-urban-battle | ⏳ | already "STILL NOT REPRODUCED" |
| 7 | CE-2160 | Roe-authoring scenario, cluster crash | ⏳ | |
| 8 | CE-2341 | bc-room-clear | 🔄 | green twice, but the row is **1 in 4** ⇒ repeats queued; ⛔ not closable on two greens either |
| 9 | CE-3477 | bc-room-clear | ✅ | **CLOSED** — 5/5 incl. *both insurgents are down*, twice |
| 10 | CE-2260 | BC-4 grenade before entry | ⏳ | live-blocked on backend |
| 11 | CE-2360 | AQ102 I-4 | ⏳ | |
| 12 | CE-2436 | cc-battalion | ⏳ | |
| 13 | CE-2451 | archer-ambush + 6 | ⏳ | |
| 14 | CE-2464 | ua-squad-danger-crossing-hold + 2 | ⏳ | |
| 15 | CE-2497 | uf-corner-fight | ⏳ | |
| 16 | CE-3449 | bt-grenade-posture / bt-mortar-roof / df-civilian-ordered / bc-house-clear | ⏳ | |
| 17 | CE-3478 | bt-doors | ✅ | **CLOSED** — 5/5, golden same, twice (pre-merge + merged) |
| 18 | CE-3479 | bt-window-duel | ✅ | **CLOSED** — 3/3, twice |
| 19 | CE-5036 | bt-doors | ✅ | **CLOSED** — same measurement as CE-3478 |
| 20 | CE-3514 | dv-rifle-window | ⏳ | |
| 21 | CE-3552 | tr-episode-death-continue | ⏳ | |
| 22 | CE-3554 | bulldozer-armour | ⏳ | |
| 23 | CE-3555 | ia-area-defend + 2 | ⏳ | |
| 24 | CE-3559 | parallel-safety, Demeanour | ⏳ | |
| 25 | CE-8340 | ten civilian demos, parallel flags | ⏳ | |
| 26 | CE-8332 | fc-console-exposure-record (split) | ⏳ | |
| 27 | CE-8334 | `AimAndFireExecutorTests.CE2166_*` | 🔨 | **FIXED `de42a8021f`** — the weapon phase declares the target `SimTransform` it reads; gate in §2b; design folded into `DESIGN_Parallel_Simulation` §18.2a |
| 28 | CE-8338 | fc-debrief-c6 | ⛔ | **SKIP (handoff rule ⑤)** — the row itself says *"⭐ ui's — the station session"* and the acceptance is a committed-RED ui scenario. Left for ui; said here, not worked |
| 29 | CE-8342 | ac-sam-dodge-route | ⏳ | |
| 30 | CE-2533 | farm-under-fire | ✅ | **CLOSED** — 9/9, twice |
| 31 | CE-2543 | ts-house-defenders | ⏳ | |
| 32 | CE-2546 | fc-debrief-c6 (split) | ⏳ | |
| 33 | CE-2547 | truck row, split | ⏳ | |
| 34 | CE-2553 | village-street-fight | ⏳ | |
| 35 | CE-2558 | village-street-fight | ⏳ | ⚠ NOT fixed by R-2164: `b8c3302357` measured it separately — *"the stall spots hug a tree and a building edge; short and self-clearing, not built"* |
| 36 | CE-2560 | pc-defend-house | ⏳ | |
| 37 | CE-2561 | `PersonHandsTests.CE3248_*` | ✅ | **CLOSED** — 1 passed |
| 38 | CE-2563 | pc-defend-house, MG gunner | ⏳ | fix landed `689bd7cace` (R-2168) — verify only |
| 39 | CE-13105 | bl-river-crossing | ⏳ | |
| 40 | CE-9023 | uc-urban-battle | ⏳ | |
| 41 | CE-4666 | pc-defend-house live | ⏳ | |
| 42 | CE-4668 ✅ **CLOSED** | `BrainTickSystemBTreeArmTests.CE4668_*`, `BehaviorIngressSystemTests.CE4668_*` | ⚠ | **looks already BUILT**: `BrainTickSystem.RetireTheDead` (`:194`, `:534`), `BehaviorIngressSystem.cs:342` refuses every assign to a dead unit, SOP skips him (`:619`), and OVERVIEW §8a records it as done. The tracker row is STALE — run the two rails, then close |
| 43 | CE-4669 | `LocomotionDispatcherTests.CE4669_*` | ⚠ | the stale-"moving" half looks BUILT (`LocomotionDispatcherSystem.cs:71` clears the row); the "squads sit idle with no behaviour" half is NOT obviously addressed — run the rail, then measure the idle half |
| 44 | CE-4854 | Štěchovice ear verdicts | ⏳ | |
| 45 | CE-11057 | napalm live-play | ⏳ | |
| 46 | CE-1133 | RTS right-click | ⏳ | ui's surface |

## 0. WHERE I AM — `2026-12-23T17:50Z`

| | count | rows |
|---|---|---|
| ✅ **closed** | **18** | CE-2160 · CE-2533 · CE-2560 · CE-2561 · CE-2563 · CE-2564 · CE-2565 · CE-2566 · CE-2567 · CE-3449 · CE-3477 · CE-3478 · CE-3479 · CE-3554 · CE-4630 · CE-4668 · CE-5036 · CE-9023 |
| 🔨 **fixed** | **2** | **CE-8334** (`de42a8021f`, the weapon phase declares its target `SimTransform`; gate §2b; folded into `DESIGN_Parallel_Simulation` §18.2a) · **CE-8340 part** (`ua-civ-routine-alarm`'s hearing premise, `875a974318`) |
| 📐 **re-described / root-caused from measurement** | **13** | CE-2341 · CE-2451 · CE-2464 · CE-2497 · CE-2553 · CE-2558 · CE-3514 · CE-3552 · CE-3555 · CE-4669 · CE-8340 · CE-8342 · CE-13105 |
| ⛔ **out of scope** | 2 | CE-2436 (a designed programme AU-1…AU-7) · CE-8338 (ui's, rule ⑤) |
| ⏳ **not yet worked** | 10 | CE-1133 · CE-2260 · CE-2360 · CE-2546 · CE-2547 · CE-4665 · CE-4666 · CE-4854 · CE-8332 · CE-11057 |

### The four decisions

| § | state |
|---|---|
| **§1** CE-3559 / CE-8340 aborts | ✅ **ANSWERED → ship** (R-4435, `HasComponent` follows the read's routing, CE-13176). ⛔ option A not built. **I owe ship a re-run of all ten civilian demos as its acceptance ③** |
| **§2** CE-3554 | ✅ **DONE** — row reworded to the realism + a non-vacuity guard; `bulldozer-armour` 6 / 6 |
| **§3** CE-2451 arrows | ✅ **MEASURED, verdict = DO NOT TUNE** — a man has 0 armour so `P = 1` and each applied hit does its full 45; ~4 of 6 recorded hits change no Health ⇒ the loss is in hit RESOLUTION. Handed to the hit model's owner |
| **§4** CE-8340 verdict reds | ◐ **HALF** — `ua-civ-routine-alarm` fixed; `ua-civ-contagion` blocked by `ContagionMetres = 20f` (not the map), candidate E awaiting a steer |

### What this sweep learned about the HARNESS (folded into `DESIGN_Scenario_Regression`)

| tier | repeats? | how a flaky row is judged |
|---|---|---|
| editor, **headless** | **bit-identical** (📐 `bc-room-clear` ×6 identical to the ms) | ⛔ repeats are ONE sample — use the cluster tier |
| editor, **windowed** (xvfb) | **varies** (📐 `dv-rifle-window` ×5 ⇒ 1 red; times differ) | ⭐ repeats DO carry information; one green proves nothing |
| cluster (`--mode all`) | varies | ⭐ the tier for stochastic rows (📐 `bc-room-clear` 1-in-4, matching CE-2341 exactly) |

⚠ My first version of that rule said "the editor tier" without the headless/windowed split — corrected `2026-12-23` after CE-3514.

### Traps found that would have cost the next lane a night

- **CE-13105's prescribed bisect is unrunnable** — two of its three shas (`7bef9b34b6`, `91bc2c16a4`) are *"Not a valid object name"* after a full fetch; and the editor tier is green at both ends, so it needs `TIER=cluster`.
- **`JOBS=2` on the cluster tier is void** — two whole clusters at once ⇒ *"never reached OperatingLive"* / *"no unit named Visitor"*. Those runs were discarded, not reported.
- **A golden captured with a BARE scenario name rewrites its `scenario` identity field** — that capture was discarded and redone with the full path.
- **`ua-civ-contagion`'s PASSING row is a false green** while every civilian hears the shot; deleting the failing row would bless it.

## 0a. NEXT UP, and the order is forced by a measured hazard

| row | plan |
|---|---|
| **CE-2160** (the `Roe` cluster GPF) · **CE-4630** (bt-doors in `--mode all`) | both rows describe `--mode all`, so both are being re-measured on the **CLUSTER tier** — `TIER=cluster … ua-universal-soldier,bt-doors`. ⛔ the editor tier cannot answer either |
| **CE-3449** (four goldens differ, every check passes) | ⏸ **WAITING FOR A QUIET MACHINE — deliberately.** The flow is `--verify <s> --verify-capture` in a fresh process, then verify twice (`DESIGN_Scenario_Regression` §7: *"two fresh-process runs must give the same golden before one is committed"*). ⚠ **CE-4044 records that `bt-grenade-posture` — one of these four — differs between two fresh runs ON A LOADED MACHINE** (`MapLayerAssignmentSystem` attaches on a stopwatch budget, i.e. wall clock), and **CE-4704** records `uc-convoy-hit-ifv` drifting when captured under `JOBS=2`. ⇒ capturing now, while the cluster run has the box busy, would bake that drift into a committed golden. Capture at `JOBS=1` once the machine is idle |
| **CE-3559 / CE-8340** | ⛔ SKIPPED — needs a decision, written up in [DECISIONS_Drone](DECISIONS_Drone.md) §1 with a lean |

## 1a. Lane check — self-wake-up `2026-12-23T00:45Z` (turn already in progress ⇒ steps 3–4 only)

| | |
|---|---|
| new work addressed to drone | **none** — the only `To_Drone` file is my own handoff, already taken. No new `STEER_*`, `NOTE_*_To_Drone_*` or `DECIDED` answer |
| lanes ahead of me | coordinator 2 · ship 30 · behaviors 4 · backend 10 · ui 13 · terrain 0 · aero 37 · unreal-ig 1 |
| ⭐ **did ship touch MY rows?** | **NO.** Its tracker diff names 36 of my 46 ids, but `git show origin/ship:…` shows the ORIGINAL, UNCLAIMED text for every one checked (CE-2564, CE-2451, CE-3477, CE-2560) — the diff hits are the pre-claim lines on their side (git also warns of multiple merge bases). ⇒ no double work; the claim rule held |
| other lanes on my ids | backend / ui / aero touch only `CE-11057` and `CE-13105` — both still mine, read their edits at the merge |
| ✅ **merge DONE `2026-12-23` after wave A** — all eight lanes, pushed `218cba49c2`; two tracker conflicts + one `NED_DDS_Protocol.md` wording conflict (row 275 `dtAboard`, took ship's). Tracker gate green, 43 live claims intact, CE-8334 fix intact, `dotnet restore` run. ⏸ *Was deferred, deliberately* | ship and aero change **45** and **51** files under `scenarios/` and `Hrot/Runner/`. Merging those under three IN-FLIGHT scenario shards would change the assets being judged mid-run and invalidate the wave's evidence. "Merge first, every item" is met by merging before the NEXT row, not by corrupting the running one |

## 2a. Wave A — first results (`artifacts/scenario-regression/drone-waveA`, 7 of 31 in)

| scenario | verdict | what it settles |
|---|---|---|
| `bt-doors` | ✅ **PASS 5/5, golden SAME** | the row *"the Visitor never walks through the locked front doorway"* is GREEN ⇒ **CE-3478**, **CE-5036** and the `bt-doors` third of **CE-2451** look closed |
| `bt-window-duel` | ✅ PASS 3/3 | ⇒ **CE-3479** looks closed |
| `bc-room-clear` | ✅ PASS 5/5 (incl. *both insurgents are down*) | ⇒ **CE-3477** looks closed; ⚠ **CE-2341** is *1 run in 4* — one pass is NOT proof, it needs repeats |
| `bc-house-defended` | ✅ PASS 4/4 | the `bc-*` half of **CE-2451** |
| `bt-mortar-roof` | ✅ PASS 6/6, golden different | **CE-3449** |
| `df-civilian-ordered` | ✅ PASS 6/6, golden different | **CE-3449** |
| `c8-open-100` | ❌ **FAIL 11/18** — *Blue down 3 … Blue down 9* | the `c8-open-*` third of **CE-2451** is **STILL VALID** |

⚠ **The goldens that differ are NOT the t = 0 layout difference CE-3449 describes.** `bc-room-clear`'s first differing snapshot is **t = 10 s** with real behaviour values (`health: golden 50 run 100`, `WeaponPosture.Kind: golden AtEase run Ready`, positions, a different first shooter) ⇒ behaviour moved since the capture, which is expected after the CE-2564…CE-2567 and CE-2563 fixes. Re-capture is still CE-3449's lean, but the *reason* in the row is stale — re-described when the wave is in.

## 2d. ⛔⛔ A METHOD FINDING THAT CHANGES HOW A FLAKY ROW IS JUDGED *(drone, `2026-12-23`)*

🔴 **Repeating the EDITOR-tier regression CANNOT measure a flaky row — six runs are six copies of ONE run.**

📐 Measured: `bc-room-clear` run **6× in fresh processes** (`artifacts/scenario-regression/drone-rep/bcrc-1…6`), every run **PASS 5 / 5** and **bit-identical to the millisecond** — `Rifleman 1 stacks=2.25 · the room is fought for=6.7667 · both insurgents down=60 · the squad bangs out=28.75` in all six.
⭐ That is BY DESIGN, not luck: [`DESIGN_Scenario_Regression`](../../DESIGN_Scenario_Regression.md) §"a scenario that does not repeat yet" — *"a golden of a run that differs from itself is noise. Proven per scenario: two fresh-process runs must give the same golden"*, enforced by `DirectorIdentityRails` (3 scenarios × 3 runs, a gate).

| ⇒ the consequence for this sweep | |
|---|---|
| ⛔ **CE-2341** (*loses all four entry men in about 1 run of 4*) and **CE-13105** (*red 3 / 8*) **cannot be closed OR confirmed by the editor tier at all** | a green there is one sample, however many times it is repeated. ⚠ I nearly closed CE-2341 on *"green twice"* — that would have been a false close |
| ⭐ the variance those rows describe must come from the **CLUSTER tier** (`TIER=cluster`: `--mode all`, real threads and replication, no golden) — the only tier that is not bit-deterministic | running both there 4× now |
| ⚠ **a second reading is possible and is NOT ruled out**: the rows were written when the editor tier still varied, and the determinism work since (CE-4043 the per-process string hash, CE-3294 the fresh process per scenario) may have REMOVED the variance — in which case the rows are closable as *no longer reproducible*, but the evidence for that is the cluster tier, not a repeated editor run | ⛔ I will not pick between these two readings without the cluster measurement |

## 2c. Wave A — ALL 31 IN (evidence at `276235fccd`, the PRE-merge tree; wave B re-runs the passes on the merged tree before anything closes)

**14 PASS** · bc-house-clear 5/5 · bc-house-defended 4/4 · bc-room-clear 5/5 · bl-river-crossing 8/8 · bt-doors 5/5 (golden same) · bt-grenade-posture 4/4 · bt-mortar-roof 6/6 · bt-window-duel 3/3 · cc-battalion 5/5 · df-civilian-ordered 6/6 · farm-under-fire 9/9 · pc-defend-house 13/13 · ua-civ-surrender 5/5 · uc-urban-battle 20/20

**17 FAIL** · ac-sam-dodge-route 4/7 · archer-ambush 2/4 · bulldozer-armour 4/5 · c8-open-100 11/18 · c8-open-200 11/18 · c8-open-275 8/18 · dv-rifle-window 5/8 *(windowed, xvfb — in `shard-0/windowed/`)* · ia-area-defend 4/6 · pc-ambush-bypass 6/7 · pc-corridor-fight 19/20 · pc-urban-ambush 3/6 · tr-episode-death-continue 1/6 · ts-house-defenders 3/5 · ua-squad-danger-crossing-hold 1/3 · ua-universal-soldier 2/4 · uf-corner-fight 13/14 · village-street-fight 22/25

| row | wave-A verdict | what it means for the row |
|---|---|---|
| **CE-2564 / 2565 / 2567** | pc-defend-house **13/13** | the three FIXED rows verified end to end ⇒ close |
| **CE-2560** | pc-defend-house row *no Blue round hits a Blue man* **green** | the row's exact claim (a Blue round at 41.8 s) ⇒ close; ⚠ ONE deterministic run — an outcome claim wants several seeds |
| **CE-3477** | bc-room-clear **5/5** incl. *both insurgents are down* | ⇒ close |
| **CE-2341** | same run green | ⛔ **NOT closable on one run** — the row is *1 in 4*; repeats queued |
| **CE-3478 / CE-5036** | bt-doors **5/5, golden same** | ⇒ close both |
| **CE-3479** | bt-window-duel **3/3** | ⇒ close |
| **CE-2436** | cc-battalion **5/5** | ⇒ close |
| **CE-2533** | farm-under-fire **9/9** | ⇒ close |
| **CE-9023** | uc-urban-battle **20/20** incl. the moves-on row | ⇒ close |
| **CE-13105** | bl-river-crossing **8/8** | ⚠ the row says *red 3 / 8 runs* ⇒ repeats queued, not closable on one |
| **CE-2160** | ua-universal-soldier RAN to completion (checks red, no native crash) | the GPF does not reproduce ⇒ close as NOT REPRODUCED with the command |
| **CE-3449** | its four all PASS, goldens **different** | ⚠ the row's stated reason (*t = 0, fields the old golden never held*) is **STALE**: bc-room-clear's first difference is **t = 10 s** with real behaviour values ⇒ re-describe, then re-capture |
| **CE-2451** | archer-ambush ❌ · c8-open-100/200/275 ❌ · bc-house-defended ✅ · bc-room-clear ✅ · bt-doors ✅ | **narrows from 7 scenarios to 4** |
| **CE-2464** | ua-squad-danger-crossing-hold ❌ · pc-urban-ambush ❌ · pc-ambush-bypass ❌ | all three still red, but **ua-squad-danger-crossing-hold fails DIFFERENT rows** (*the squad holds at the crossing*, not *the Leader stays on the near side*) ⇒ re-describe |
| **CE-2497** | uf-corner-fight **13/14**, L3 red | still valid; ⚠ the break is now **85.75 s**, the row says 112.25 s ⇒ re-describe |
| **CE-3514** | dv-rifle-window **5/8** | still valid, exactly as described |
| **CE-3552** | tr-episode-death-continue **1/6** | still valid |
| **CE-3554** | bulldozer-armour **4/5**, *the squad hits the rifle dozer (20 rounds)* red | still valid, exactly as described |
| **CE-3555** | ia-area-defend ❌ (the Blue East / Blue South rows, as described) · ua-universal-soldier ❌ · **ua-civ-surrender ✅** | narrows from 3 to 2 |
| **CE-8342** | ac-sam-dodge-route, *the route resumes: it reaches its last waypoint* red | still valid, exactly as described |
| **CE-2543** | ts-house-defenders, *(2) the Waverer gives up* red | still valid, exactly as described |
| **CE-2553 / CE-2558** | village-street-fight **22/25**, three REALISM *stands wholly in the open* rows red | still valid — ⭐ REALISM rows, so strict (R-3130) |
| **CE-4665** | pc-corridor-fight **19/20** · uc-urban-battle **20/20** | the row is a movement-count measurement, not these rows — needs its own probe |

## 2b. The gate for the CE-8334 fix *(CLAUDE.md rule 8; the weapon phase is cross-cutting, so row 8 binds)*

| # | command (verbatim) | `--no-build` | result | delta vs base |
|---|---|---|---|---|
| 1 | `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1 dotnet test …Fdp.Toolkits.Tests --no-build --filter FullyQualifiedName~CE2166_ThroughTheDispatcher_A10` | ✅ | **1 passed / 0 failed** | **red → green** (the fix's own red-proof: before it, `InvalidOperationException: ParallelReadCheck: a read of SimTransform on entity 0 while processing 1`) |
| 2 | `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1 dotnet test …Fdp.Toolkits.Tests --no-build --filter "FullyQualifiedName~Fdp.Toolkit.Combat.Tests\|FullyQualifiedName~Fdp.Toolkit.Behavior.Tests"` | ✅ | **1263 passed / 0 failed / 0 skipped** (22 s) | 0 |
| 3 | `dotnet test …Fdp.Toolkits.Tests --no-build` (whole suite) | ✅ | 6433 passed / **40 failed** / 2 skipped (15 m 48 s) | ⚠ see row 4 — a re-run of the SAME binary gave **25**, not 40 |
| 4 | the 8 failing CLASSES run in ISOLATION at HEAD | ✅ | `EngagementFigureSystemTests` (14, incl. every `AllocatesNothing`), `LaserSpotSystemTests`, `QueryTimingsTests`, `ContentLayoutTests` **all pass**; only the Replication `S0*` convention rails stay red | ⇒ the rest were suite-interaction / CPU-contention artefacts of a 6 475-test run sharing 4 cores with 3 scenario shards |
| 5 | **A/B on the survivors** — the one-line declaration REVERTED (`de42a8021f~1`), rebuilt, `--filter S0IdTypesRailTests\|S0WalkerTests\|S0ComponentTypesRailTests\|S0AuthoredTypesRailTests`; then restored and rebuilt | ✅ both arms | **base: 12 failed / 27 passed · HEAD: 12 failed / 27 passed — IDENTICAL** | **0 ⇒ PRE-EXISTING, confirmed, not assumed** |

⚠ **Why the A/B was necessary and not ceremony**: the declaration is NOT inert outside the read-check. `ParallelReadCheck.OtherUnmanagedRO`'s third branch (`:201`) is **not** gated on `Compiled`, so declaring a type changes a cross-entity read from LIVE to the LAST-TICK row in any fixture where the brain phase never declared it. That is a real mechanism for flipping a test, so "it is only a declaration" would have been a guess.
⚠ Working tree clean after every run (`git status --short` empty); the base arm `touch`es the file on each checkout — a restore with an old mtime is the fourth stale-binary trap.
📌 The pre-existing Replication reds are NOT mine to fix and are NOT in my queue — recorded here so the next lane does not re-measure them.

## 3. Ids allocated

none yet (next free `CE-15002`).
