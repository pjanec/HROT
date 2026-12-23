<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: §1
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Ship_Bug_Sweep.md — the queue this tracks
  - PROTOCOL_Autonomous_Lanes.md — the overnight rules
-->
# STATUS — ship, the old-bug sweep (52 rows)

## 1. Now
**RUNNING.** Merged `coordinator behaviors backend ui terrain aero unreal-ig drone unsafe` into `ship` (one tracker conflict, both sides kept).
All 52 rows claimed `🔨 IN WORK by ship 2026-12-22` and pushed before any code (rule ②).
Self-wake-up: **`ship self-wake-up`, hourly at :41, `trig_016czDqP21uS54fEJBYwN1SJ`**, bound to this session, never deleted (R-4292). Its prompt (widened `2026-12-23` at the user's ask, to match the other lanes' lane check): fetch EVERY lane, read what moved and anything addressed to ship (`*To_Ship_*`, `*To_All*`, `DECISIONS_Ship`), merge, restore, then continue this status' IN PROGRESS row; idle ⇒ one line, no commit; nothing in a firing that needs approval.

## 2. The queue — 52 rows
state: TODO / IN PROGRESS / ✅ CLOSED (still valid? no — evidence) / 🔧 FIXED (sha) / ✏ RE-DESCRIBED / ⏭ SKIPPED (why)

| # | row | state | evidence |
|---|---|---|---|
| 1 | CE-088 | TODO | |
| 2 | CE-394 | TODO | |
| 3 | CE-2061 | ✅ CLOSED? | `dotnet test Fdp.Core.Tests --filter ~EventBusTests` **26 passed / 0 failed / 2 skipped** at `150bef8ea8`. ⚠ the row is a RACE seen once under load — a loop run is queued before closing |
| 4 | CE-4005 | ✅ CLOSED | the suite NO LONGER EXISTS: `find . -name "Hrot.ExCon.Tests.csproj"` → nothing. ExCon was retired whole by `Architect_Question_109_Retire_ExCon.md` (**build-state: BUILT `2026-10-30`**, X1–X5). A crashing ExCon test host cannot crash |
| 5 | CE-4006 | TODO | |
| 6 | CE-1392 | TODO | |
| 7 | CE-3355 | ✅ CLOSED | `--filter ~EveryEcsHostComposes` **18 passed / 0 failed**. Both source-text rails were re-pointed; they are no longer stale |
| 8 | CE-4103 | ✅ CLOSED | the row itself records ③ VERIFIED, ② REFUTED and ① REFUTED (backend `456ecf3ff`), with the remainder moved to CE-3344 / CE-3345. Both named rails exist and pass: `dotnet test Hrot.Orchestrator.Tests --no-build --filter ~CE4103` → **2 passed / 0 failed** (`CE4103_TheDefaultConfigurationFollowsTheStagingRootOfEachRead` at `ClusterMasterPrefetchTests.cs:605`, `CE4103_A_failed_prepare_fails_the_whole_transition…` at `ClusterMasterBootstrapTests.cs:558`). Nothing is left on THIS row |
| 9 | CE-4106 | 🔧 ROOT-CAUSED, fix in flight | `recipes/scenarios/basic-desert/scenario.json` ends `"entities": []` — a JSON ARRAY. `ScenarioSerializer.cs:457` casts that node `as JsonObject` and `:460` throws the row's exact message. It is the ONLY `scenario.json` in the repo with an array there. The seed's own suite never deserializes the DOM, which is why it shipped |
| 10 | CE-1956 | ✅ filtered green | `--filter ~MinefieldOpsTests` **7 passed / 0 failed**. The row is a once-seen full-run flake — the full `Hrot.Presentation.Tests` run is queued |
| 11 | CE-1046 | TODO | |
| 12 | CE-1980 | TODO | |
| 13 | CE-3476 | TODO | |
| 14 | CE-3481 | ❌ STILL VALID | `--filter ~NedTkbBuilderCombatTests` **2 failed / 71 passed**: F-16C (401) Autocannon/6064 + AirToAir/6060,6061 · MiG-29 (409) Autocannon/6065 + AirToAir/6062,6063 · Archer (2013) Bow/6066 · Crossbowman (2014) Bow/6067 · Native American warrior (2016) Bow/6066 + Grenade/6044 all fire (and burst) unheard |
| 15 | CE-3482 | ✏ RE-DESCRIBE + 🔧 stale test | cause measured: the motorcycle has **3** seats, not 2 — `NedTkbCatalog.cs:1192` appends a third `SeatDto` (`Role = Station`, `Accepts = Cargo`, `Stowed`, `Concealed`): the PANNIER, added deliberately by CE-4621 **IM-2** / R-3088 so a `ParkedBomb` charge can ride the bike. `DESIGN_Motorcycle.md:373` records it as as-built; only MC-1 (`:361`) still says two seats. The rail `NedTkbBuilderCombatTests.cs:1124` asserts `Equal(2, seats.Count)` ⇒ **the TEST is stale, the code is right** |
| 16 | CE-3485 | ✅ CLOSED | `--filter ~PersonHandsTests` **8 passed / 0 failed**. The throw rail is green on the merged tree — fixed by someone between 2026-11-19 and now |
| 17 | CE-3489 | TODO | |
| 18 | CE-3509 | ❌ STILL VALID | `FdpRecordingHarness.cs:11-29` still declares ids **296–299**, and `GlobalComponentIds.cs:1082/1085/1088/1090` now gives those to production `DeviceParams` / `DeviceInputBinding` / `CabinOf` / `CabinPosition`. The `~ReplayBrowser` filter run: **6 failed / 266 passed** |
| 19 | CE-4762 | ❌ STILL VALID | `--filter ~EveryEnvReadIsRegisteredTests` **2 failed / 3 passed**: 13 env names used but undeclared in `Fdp.Core.EnvVars`, 5 raw `Environment.GetEnvironmentVariable` reads outside it. Crisp and fixable |
| 20 | CE-4772 | TODO | |
| 21 | CE-4790 | ✅ CLOSED | `--filter ~EpisodeLoadClusterOpHandlerTests` **5 passed / 0 failed**. Fixed in place: `EpisodeLoadClusterOpHandlerTests.cs:190` now reads `[ComponentId(508)]` with a comment naming the 497/RadarEmission collision (`2026-11-30`) |
| 22 | CE-4793 | TODO | |
| 23 | CE-6509 | ✅ filtered green | `--filter ~OneWindowPerProcessTests` **1 passed / 0 failed** under `xvfb-run -a`. Row says RED IN THE FULL RUN — full run queued |
| 24 | CE-3523 | TODO | |
| 25 | CE-11012 | ✏ RE-DESCRIBE + 🔧 stale test | only LR1 of the three rails the row named is red. Cause measured: `MunitionTkbCatalog.cs:314-316` gives the **vehicle smoke grenade** (6068) an explicit `WarheadDto` — deliberate, CE-4670 VA-S5/VA-9, a screening round that blocks thermal — and the M1 Abrams mounts it (`NedTkbCatalog.cs:36-42` `SmokeDischargers`). LR1 is a census: `EffectTests.cs:1149` asserts `(warhead != null) == explosive.Contains(ammo)` and the `explosive` list was never extended. ⇒ **the TEST is one entry short, the code is right** |
| 26 | CE-11062 | TODO | |
| 27 | CE-6544 | ⚠ PARTLY VALID | same run: of the four the row named, `CE4865_ASmokeObscurant…` is still red; `ADeadJet_FallsWithFire…` is not. Two reds the row never named are also there: `CE4388_TheCachedWireSphere…`, `CE4582_TheCardsHideBehindTheRidge…` ⇒ RE-DESCRIBE |
| 28 | CE-6550 | TODO | |
| 29 | CE-11118 | TODO | |
| 30 | CE-518 | TODO | |
| 31 | CE-3570 | ❌ STILL VALID | `--filter ~BlockOperationsTests.T3` red: `Assert.Equal` on the shape string at pos 4276 — a panel's **Thickness** is `0.3` in the block's EXPANSION and `0.4` after the UNPACK (`Shape()` at `BlockOperationsTests.cs:115` formats `P {Material} {A} {B} {Thickness} …`). Suspected seam: `FeatureKinds.WallThicknessOf` (`FeatureKinds.cs:103-108`, CE-11069) returns `ConcreteWallThickness = 0.4f` for `"concrete"` and `0f` (⇒ the parser's 0.3 default) otherwise — the two paths resolve the material differently. ⇒ a REAL unpack round-trip defect |
| 32 | CE-5020 | TODO | |
| 33 | CE-5021 | TODO | |
| 34 | CE-5037 | TODO | |
| 35 | CE-5038 | TODO | |
| 36 | CE-5055 | TODO | |
| 37 | CE-5049 | TODO | |
| 38 | CE-4018 | TODO | |
| 39 | CE-3298 | TODO | |
| 40 | CE-3308 | TODO | |
| 41 | CE-3295 | TODO | |
| 42 | CE-4821 | TODO | |
| 43 | CE-3540 | ⏭ SKIPPED — blocked | the row is explicitly ⛔ BLOCKED on **CE-3547** (the time-protocol decision) and its own measurement already re-describes it (the missile OVER-turns by the re-lived pause time, not under-turns). Not ours to settle, and not reproducible without a split cluster run |
| 44 | CE-3550 | TODO | |
| 45 | CE-3551 | TODO | |
| 46 | CE-6541 | TODO | |
| 47 | CE-6542 | TODO | |
| 48 | CE-5061 | ✏ RE-DESCRIBE | the CRASH is gone, the DEFECT is not — and the code says so itself. `LightweightRoundIdentitySystem.cs:75-85` now retries past an id the map still holds, counts it and logs once instead of throwing; `:70` `Unmap` prunes dead rounds (CE-11050), railed by `LightweightRoundIdentitySystemTests.CE11050_ADeadRound_LeavesTheMap_…`. ⚠ `:77` verbatim: *"⛔ The reissue itself is the open defect (CE-5061), not fixed here."* ⇒ the row should read "the allocator REISSUES a live round id after a preview rewind" — not "the editor crashes". Verifying the remainder needs a live preview-exit/enter editor run |
| 49 | CE-9006 | ⏭ SKIPPED — blocked | the fix is in the terrain ASSET (a gap or gate where the hedge meets the road) + a compile check. ⛔ Regenerating it needs SUMO `netconvert`, not installed on this VM. Noted beside CE-9011 in `DECISIONS_Ship.md` |
| 50 | CE-9011 | ⏭ SKIPPED — needs decision + blocked | mechanism measured exactly (`NetRoadNetwork.cs:71-73` discards lane 0's two END points and substitutes the junction CENTRE). Written up with three options and a lean in `DECISIONS_Ship.md`. ⛔ Also unverifiable here: regenerating `city-battle-ground.roads.json` needs SUMO `netconvert`, not installed on this VM |
| 51 | CE-4853 | TODO | |
| 52 | CE-2427 | ✅ CLOSED | `--filter ~Map3DFrameRail` under `xvfb-run -a`: **53 passed / 3 failed / 1 skipped**, and `CE1227_V_DemoCity_TheTerrainIsARetainedLayer_UnderTheGizmos` is NOT among the three. The row's own rail passes |

## 3. Taken from new handoffs
- `HANDOFF_Coordinator_To_Ship_Bug_Sweep.md` (coordinator, `2026-12-22`) — this queue.

## 4. Notes sent / received
- none yet

## 5. Gates (rule 8)
- pending
