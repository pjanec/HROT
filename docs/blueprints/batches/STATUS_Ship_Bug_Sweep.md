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
| 1 | CE-088 | ✏ RE-DESCRIBE | discovery is NOT partial any more: the full `Fdp.Presentation.Tests` run discovered **867** tests (864 passed / 2 failed / 1 skipped) — the row's observed range was 9…396, and its two named deterministic reds `SC_GZ012_1_EntityLocal_Line_TranslatesPosition` / `SC_GZ012_2_…DeadEntity_Skipped` are **green**. Two different reds remain: `EntityInspectorPanelMultiSelectTests.CE11060_AThreadedInspectorWrite_…` and `…CE4351_AFixedBufferOfStructs_…`. ⚠ one run does not disprove a varying count — a second run is queued |
| 2 | CE-394 | TODO | |
| 3 | CE-2061 | ✅ CLOSED? | `dotnet test Fdp.Core.Tests --filter ~EventBusTests` **26 passed / 0 failed / 2 skipped** at `150bef8ea8`. ⚠ the row is a RACE seen once under load — a loop run is queued before closing |
| 4 | CE-4005 | ✅ CLOSED | the suite NO LONGER EXISTS: `find . -name "Hrot.ExCon.Tests.csproj"` → nothing. ExCon was retired whole by `Architect_Question_109_Retire_ExCon.md` (**build-state: BUILT `2026-10-30`**, X1–X5). A crashing ExCon test host cannot crash |
| 5 | CE-4006 | TODO | |
| 6 | CE-1392 | ✅ CLOSED (provisional) | `AiBehaviorsRebuildTests` is NOT among the 16 reds of a full `Hrot.Editor.Tests` run (1263 tests, 14 m 22 s, 1196 passed / 16 failed / 51 skipped). The row is a once-seen full-run flake; one clean full run is evidence, not proof |
| 7 | CE-3355 | ✅ CLOSED | `--filter ~EveryEcsHostComposes` **18 passed / 0 failed**. Both source-text rails were re-pointed; they are no longer stale |
| 8 | CE-4103 | ✅ CLOSED | the row itself records ③ VERIFIED, ② REFUTED and ① REFUTED (backend `456ecf3ff`), with the remainder moved to CE-3344 / CE-3345. Both named rails exist and pass: `dotnet test Hrot.Orchestrator.Tests --no-build --filter ~CE4103` → **2 passed / 0 failed** (`CE4103_TheDefaultConfigurationFollowsTheStagingRootOfEachRead` at `ClusterMasterPrefetchTests.cs:605`, `CE4103_A_failed_prepare_fails_the_whole_transition…` at `ClusterMasterBootstrapTests.cs:558`). Nothing is left on THIS row |
| 9 | CE-4106 | 🔧 FIXED `28581f3f52` | `"entities": []` → `{}`; new rail `TheShippedScenarioSeedCarriesBothNamesTests.EveryShippedRecipeDeserializesThroughTheProductionSerializer` loads EVERY `recipes/scenarios/*/scenario.json` whole. Red-proved: with `[]` it failed naming that one file, and the other 9 recipes loaded. Gate `--filter "~TheShippedScenarioSeedCarriesBothNames|~ScenarioNewAssetTests"` → **15 passed / 0 failed** |
| 10 | CE-1956 | ✅ filtered green | `--filter ~MinefieldOpsTests` **7 passed / 0 failed**. The row is a once-seen full-run flake — the full `Hrot.Presentation.Tests` run is queued |
| 11 | CE-1046 | TODO | |
| 12 | CE-1980 | TODO | |
| 13 | CE-3476 | TODO | |
| 14 | CE-3481 | 🔧 FIXED `ae8e7c0296` + `8e48d0c591` — ✏ RE-DESCRIBE: it was TWO defects, one of them in the RAIL | **the bows were the RAIL's fault, not the code's.** `DESIGN_Bows_And_Crossbows.md` BW-9 is a verbatim user ruling (`2026-11-17`): a bow/crossbow shot is *"so silent that we do not need an AI to hear anything at all"* — no `SoundFamily`, no hearing range — and §243 records it as R-3100, *silence is a property of the MUNITION* (`Munitions.IsSilent`), which production honours (`SoundEmissionSystem.cs:102`). The rail now filters silent munitions out of its mounts, red-proved by disabling the filter. ⚠ **the worker corrected me on the hatchet**: it is NOT flagged silent — its warhead is `Kinetic`, so the "bursts unheard" arm now skips a kinetic round (nothing to burst, CE-3247), keyed on the WARHEAD so a future kinetic throwable inherits it. ⛔ `Silent = true` was deliberately NOT set on it: that would also kill its muzzle flash and street panic. **The jets were a real data gap**: `NedTkbCatalog.cs:2124` registered `Heard(JetRange, Rotor)` with no `report` at all ⇒ a 20 mm cannon and a missile launch were inaudible. New `AircraftGunReport` — 3000 m, `HeavyWeapon`, `Family = HeavyMg`, `Burst: 3000f` — marked a starter value against `MgReport` 2000 m and `TankGunReport` 12000 m, with the burst added **on the merits** (the rail's "bursts unheard" arm only looks at Grenade/Bomb/Unknown mounts, so it cannot see an AAM's proximity warhead). Designs updated: BW-9's as-built row, and `DESIGN_Thermal_And_Acoustic_Sensing.md` §8.6. Gate `--filter ~NedTkbBuilderCombatTests` → **73 passed / 0 failed** |
| 15 | CE-3482 | 🔧 FIXED `ee0eb6aad2` (stale test) | the rail now expects **3** seats and asserts seat 2 IS the pannier (Station · Cargo · Stowed · Concealed · not Exposed); `DESIGN_Motorcycle.md` MC-1 records it, prior wording superseded (obligation ⑤). Gate `--filter ~NedTkbBuilderCombatTests` → 72 passed / 1 failed, the one being CE-3481 |
| 16 | CE-3485 | ✅ CLOSED | `--filter ~PersonHandsTests` **8 passed / 0 failed**. The throw rail is green on the merged tree — fixed by someone between 2026-11-19 and now |
| 17 | CE-3489 | TODO | |
| 18 | CE-3509 | ⏭ SKIPPED — needs decision | **still valid, and the row names its own blocker.** Re-measured: `FdpRecordingHarness.cs:11-29` is still on 296–299 and `GlobalComponentIds.cs:1082/1085/1088/1090` now gives those to production `DeviceParams`/`DeviceInputBinding`/`CabinOf`/`CabinPosition`. ⛔ It cannot just be moved: the ids in use in `Fdp.Toolkits.Tests` are `8 200 210 213 220 221 230 239-249 292 294-299 457 481-483 492 494-511` — the whole 500–511 test-only range (R-44) is FULL and the mask is 512 bits. Three options and a lean in `DECISIONS_Ship.md`. ⚠ the five ReplayBrowser **Federation** reds in that project are a DIFFERENT fault (deterministic run alone) ⇒ filed as **CE-16010** |
| 19 | CE-4762 | 🔧 FIXED `54f0c460ff` | all 13 names declared in `EnvVars.Declarations.cs`; the 5 production reads go through `EnvVars.Read` / `Int`. `ReliefSource` keeps its `CultureInfo.InvariantCulture` float parse; `FrameCache` moves from a current-culture `int.TryParse` to `EnvVars.Int` (invariant — the language-neutral rule). Gate `--filter ~EveryEnvReadIsRegisteredTests` → **5 passed / 0 failed**, `--filter ~EnvVars` 1/0, and `Hrot.Presentation` + `Fdp.Toolkits` both build 0 errors. ⚠ two judgment calls flagged: `HROT_AUDIO_ASSETS` declared `Test` (its own comment says only tests set it) and `HROT_MAP_SUPERSAMPLE` / `HROT_RELIEF_CELL` carry an empty design field — no owning design found |
| 20 | CE-4772 | TODO | |
| 21 | CE-4790 | ✅ CLOSED | `--filter ~EpisodeLoadClusterOpHandlerTests` **5 passed / 0 failed**. Fixed in place: `EpisodeLoadClusterOpHandlerTests.cs:190` now reads `[ComponentId(508)]` with a comment naming the 497/RadarEmission collision (`2026-11-30`) |
| 22 | CE-4793 | ✏ RE-DESCRIBE | **the OOM is gone.** The row says a `TheTrainingFlowTests` class run in ONE process hits `OutOfMemoryException` (`NativeChunkTable`) after ~17 editor instances; the full `Hrot.Editor.Tests` run COMPLETED, 1263 tests in 14 m 22 s, with no OOM. One functional red remains in that class: `Flow_Death_Continue_OneAttemptTwoLives_VerdictFromTheLast` |
| 23 | CE-6509 | ✅ filtered green | `--filter ~OneWindowPerProcessTests` **1 passed / 0 failed** under `xvfb-run -a`. Row says RED IN THE FULL RUN — full run queued |
| 24 | CE-3523 | 🔧 FIXED `6d4a75d22d` — ✏ RE-DESCRIBED | five of the six reds were already gone (full `Hrot.Network.NED.Tests` run: **1 failed / 210 passed**). The one left was a DOCUMENT gap, not a code defect: `Hrot.NED.Descriptors.EntityAboard` — which moving building a body stands in and where (`SimDescriptors.cs:1189-1204`, keyed by the body's own `EntityId`) — was on the wire with no row in `docs/reference/NED_DDS_Protocol.md`, which `TheEntityKeyedWireTypesAreReadableByReflectionTests` parses (`:38-47`). Its inventory row and ordinal (`dtAboard = 275`) added; no doc name is orphaned the other way. Gate: **211 passed / 0 failed**. ⚠ the worker then found `scripts/protocol-doc-check.py` still FAILS with 4 more gaps ⇒ filed as **CE-16011** |
| 25 | CE-11012 | 🔧 FIXED `b6995b6d95` (stale test) — ⚠ MY MEASUREMENT WAS INCOMPLETE | the census list was **five** entries short, not one: the rail stops at the FIRST mismatch, so the vehicle smoke grenade hid the Mk-77 firebomb, flamethrower fuel, flame tank fuel and dragon fire. Every one has a designed explicit `WarheadDto` (CE-4670 VA-S5/VA-9 · CE-3487 FL-3 · CE-4635 FL-1 · CE-3486 FL-2 · CE-4634 D-1 — Mk-77 verified at `MunitionTkbCatalog.cs:196-198`), each mounted on a built-in suite. No smoke munition is now missing. Gate `xvfb-run -a … --filter ~EffectTests` → **65 passed / 0 failed** |
| 26 | CE-11062 | ✅ CLOSED | `EditorCapabilitiesTests.ResolvedSet_ProducesTheSameSystemSequencesAsTheHandWrittenBlock` is NOT among that run's 16 reds |
| 27 | CE-6544 | ⚠ PARTLY VALID | same run: of the four the row named, `CE4865_ASmokeObscurant…` is still red; `ADeadJet_FallsWithFire…` is not. Two reds the row never named are also there: `CE4388_TheCachedWireSphere…`, `CE4582_TheCardsHideBehindTheRidge…` ⇒ RE-DESCRIBE |
| 28 | CE-6550 | TODO | |
| 29 | CE-11118 | TODO | |
| 30 | CE-518 | TODO | |
| 31 | CE-3570 | 🔧 FIXED `b2cf76c1ec` | `FeatureElements.cs` `BoundaryLine`'s `"wall"` arm now passes `WallThicknessOf(TerrainMaterialLibrary.DefaultMaterial)` instead of `0f`, so a block's concrete wall is 0.4 m like the same wall as a feature; fence and hedge unchanged. New rail `FeatureKindsTests.CE3570_ABlockElementsWall_IsAsThickAsTheSameWallFeature`, red-proved (expected 0.4, actual 0). Measured by the worker: a block CANNOT author any other wall material, so nothing bigger was hiding. Gates: `~FeatureKinds` 29/0 · `~ContactBreach` 6/0 · `~BuildingBreach` 38/0 · `~BlockRecipe` 6/0 · `~BlockOperationsTests` under `xvfb-run -a` **8/0** (the row's own rail). As-built folded into `DESIGN_Breachable_Obstacle_Walls.md` beside CE-11069 |
| 32 | CE-5020 | TODO | |
| 33 | CE-5021 | ⚠ NOT REPRODUCIBLE here | full `Hrot.Terrain.Import.Tests` run **110 passed / 0 failed**. The row's own condition is "RED WHEREVER SUMO IS INSTALLED" — `which netconvert` finds nothing on this VM, so the run does not test the claim. Same shape as CE-5055 |
| 34 | CE-5037 | ✅ CLOSED | the FULL `Fdp.Toolkits.Tests` run (6475 tests, 17 m 32 s, 23 failed) does **not** include `DangerAreaSensorSystemTests` — and filtered it is 17/0. The row was "red in the FULL run"; it is not, any more |
| 35 | CE-5038 | ❌ STILL VALID — RE-DESCRIBED with its message | full `Hrot.Terrain.Random.Tests` run **6 failed / 13 passed / 1 skipped**, and the row's own rail is among them. The disagreement, measured: `UniqueBuildingsTests.cs:123` — the COMPILER emits one part the LIVE OVERLAY does not, `"corridor/1"`, after a shared prefix of 23 (`…009/e3`, `/e4`, `/e5`, `/e6` then `corridor/1`). A second rail in the same class is red too and the row never named it: `WithNoImplementation_TheGridFallsBackToTheShippedTemplates` — `Assert.Equal` expected 0, actual 2 at `:146`. ⚠ the other four reds are `TownPlanRails` and at least one is SUMO-named (`…AndTheSumoNetHasTheirEdges`), so they may be this VM's missing SUMO rather than a defect. ⭐ Same SHAPE as CE-3570: two producers of one artefact disagreeing — terrain lane's code, not root-caused here |
| 36 | CE-5055 | ⚠ NOT REPRODUCIBLE here | `--filter ~UtmEverywhereTests` → **6 passed / 0 failed**. The row's own condition is "RED WHEREVER A REAL TERRAIN HAS BEEN IMPORTED" — this VM has no imported terrain and no SUMO (`which netconvert` → nothing), so the run does not test the row's claim either way. Needs a host with an import |
| 37 | CE-5049 | TODO | |
| 38 | CE-4018 | TODO | |
| 39 | CE-3298 | ⏭ SKIPPED — blocked | the row names its own dependency: *"Lean: CE-3297 first — components rewind with the world; then a restore signal only for class A/B fields"*, and records that the obvious fix (advancing the epoch at Stop) is wrong because `CycloneNetworkCleanupSystem.cs:52` would delete every owned entity on the wire. Not ours to unblock |
| 40 | CE-3308 | ❌ STILL VALID — ROOT-CAUSED (the TEST is wrong), fix in flight | **the code is right.** `.dev/_DONE/anim-ctrl/DD-3_EventCatalog_AnimationNotify_v1_3.md:451-468` makes `FootstepEvent` *"the only Muscle-local-only event in the family"* — **No (Muscle-local only)**, *"Cosmetic … Brain has no use case"*, *"Shipping it would be wasted bandwidth"*, excluded from the Brain-side catalog and enforced by `BP2017`; `:498` *"(No topic for FootstepEvent — local-only.)"*. The code agrees (`BuiltInEngineEventCatalog.cs:90-101`, `PropagatesAcrossNodes: false`), and `NotifyEventEmitterSystem.cs:61-67` publishes only a `FootstepEvent` for a Footstep marker, never the `AnimNotifyEvent` the test reads. ⇒ `Networked_Locomotion_BrainSeesFootstepEvents` asserts what the design forbids. ⚠ genuine rot found: the canonical mini-design §5 (`:352-358`), whose status block says §5 *"remains current"*, still states every notify event has an egress/ingress pair — DD-3 made footsteps the one exception and nobody qualified the sentence |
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

## 4a. Ids allocated
- **`CE-16011`** — `scripts/protocol-doc-check.py` fails with 4 problems: the NED protocol document is behind the wire (`EngagementFigureRowWire`, two ordinals, and a stale `dtGesture` row that needs a RETIRED banner, not deletion).
- **`CE-16010`** — five `Fdp.Toolkits.Tests` ReplayBrowser Federation rails red run alone (`TransientMasterBuilderTests` ×4, `BinaryMergerTests.Oracle_…`); the merge yields no entity. Found by the CE-3509 sweep, not its cause.
- **`CE-16009`** — a block element's unknown wall material silently becomes a hedge (`FeatureElements.cs:234-238`'s `_ => hedge` arm; latent, no shipped recipe hits it). Found by the worker while fixing CE-3570.

## 5. Gates (rule 8)
- pending
