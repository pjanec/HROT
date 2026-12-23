<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the rules, then the queue
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — the overnight rules (self-wake-up, decisions)
  - HANDOFF_Coordinator_To_Drone_Bug_Sweep.md — the OTHER half of the sweep (the claim rule keeps you apart)
-->
# HANDOFF coordinator → ship — the old-bug sweep: 52 long-open engine, test-suite, network, terrain and editor reds

**Dispatched at `6c4cbb7ec9` + the commit that adds this file** (coordinator). An OVERNIGHT batch under [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)
(the hourly self-wake-up after a rate-limit stop, R-4291). Scope frozen at that sha; later documents are FYI (R-106: stop an item, never the batch).

🔒 User, `2026-12-22`: *"if there are old long time unfixed bugs and scenario reds lets distribute them to both lanes for an overnight run - but make sure
the lanes check that the bug is still valid as many things has changed. the lanes also should merge other lanes as they go to avoid collisions and double
work"*.

## The rules — every row

| # | rule |
|---|---|
| ① | ⭐⭐ **MERGE FIRST, EVERY ITEM**: before you start each row, `git fetch origin` and merge `coordinator`, `behaviors`, `backend`, `ui`, `terrain`, `aero`, `unreal-ig` and the OTHER bug lane (`ship` ⇄ `drone`) — then `dotnet restore` the test projects you will run (the third stale-binary trap, CLAUDE.md) |
| ② | ⭐⭐ **CLAIM BEFORE WORK**: mark the tracker row `🔨 IN WORK by <your lane> <date>` and PUSH that one-line change before you touch code; a row already marked by another lane is theirs — skip it. Never start a row another lane claimed after your last merge |
| ③ | ⭐⭐⭐ **IS IT STILL VALID?** — the rows are old (Aug–Dec) and much has changed. First re-run the row's own rail or scenario (T-1: the feature's own suite) on the merged tree. ✅ it passes ⇒ **CLOSE it** with the evidence (the command, the result, the sha; the commit that fixed it if you can name it) — no code. ⚠ it fails differently ⇒ re-describe the row as it is NOW. ❌ same failure ⇒ root-cause it |
| ④ | **fix what is yours to fix**: a defect in the code the row names, cross-lane edits allowed and SAID in the commit; a fix that needs a design decision or the user ⇒ write it up as a `DECISIONS_<lane>.md` entry (PROTOCOL §3) and move on |
| ⑤ | ⛔ **not yours, skip and say so**: a row another lane is working on now (behaviors: the trench work CE-13017 / CE-2599 and the trench-occupy bisect; aero: airfields, canopies, heavy drop; terrain: lifts / CE-3610; unsafe: the drone strikes and swarms) |
| ⑥ | **realism vs outcome** (R-3130): a realism row red is a defect; an outcome / timing row red after a realistic behaviour change ⇒ reword it to the realism it stood for, never bend the behaviour; a flake ⇒ prove it (red in the suite, green alone, at a base before you) and mark it `FlakyFact` with its row open |
| ⑦ | **proof**: a fix is proven by the row's rail or scenario going green, red-proved where cheap (proof proportionate to risk); the slow E2E suite is T3 — background, never a blocker |

**Report**: keep a `STATUS_<Lane>_Bug_Sweep.md` live (one line per row: still valid? · closed (evidence) · fixed (sha) · re-described · blocked (why)), the gate
contract (CLAUDE.md rule 8) for code you change, and the ids you allocated.

## The queue — oldest first *(each row's full text is in the tracker; ⚠ the line here is a pointer, not the row)*

| # | row | since | what (abridged) |
|---|---|---|---|
| 1 | **CE-088** | 2026-08-27 | 🔴 — Fdp.Presentation.Tests DISCOVERY IS PARTIAL, AND IT IS HIDING TWO DETERMINISTIC REDS. ⚠⚠ Worse than CE-084's rotating flake. 📐 Measured 2026-08-27 — the TEST COUNT IT |
| 2 | **CE-394** | 2026-09-27 | ⚠⚠ CROSS-LANE, REPORTED NOT FIXED (R-128 rule ③) — HN-015 IS FIXED AND ITS TRIPWIRE IS FIRING, UNNOTICED. 📄 DESIGN_Hsm_Blueprint_Behaviour_Authoring.md §12.3 ③; the file  |
| 3 | **CE-2061** | 2026-10-03 | 📋 OPEN, FOR backend (Fdp.Core) — EventBusTests.Publish_ConcurrentExpansion_NoDataLoss FAILED ONCE UNDER LOAD: a possible race in concurrent Publish during buffer expansio |
| 4 | **CE-4005** | 2026-10-15 | 📋 OPEN 2026-10-15 (coordinator, found while gating C10) — THE Hrot.ExCon.Tests TEST HOST CRASHES ON AN ImGui ASSERTION, SO THE SUITE NEVER FINISHES. dotnet test Hrot.ExCo |
| 5 | **CE-4006** | 2026-10-15 | 📋 OPEN 2026-10-15 (coordinator, found while gating the P4 world-boundary fix) — THE FULL Hrot.SimHost.Tests RUN FAILS 17–44 TESTS, A DIFFERENT SET EACH RUN, EVERY ONE GRE |
| 6 | **CE-1392** | 2026-10-27 | (ui → backend, test-suite reliability; seen in two ui batches 2026-10-27) — AiBehaviorsRebuildTests.ABuild_IsCopiedIntoTheWatchedDirectory_… FAILS ONCE IN A FULL Hrot.Edi |
| 7 | **CE-3355** | 2026-10-30 | 📋 OPEN 2026-10-30 (backend; found building CE-3354) — TWO SOURCE-TEXT RAILS ARE STALE AND RED: EveryEcsHostComposesOneClusterHandlerSetRails and EveryEcsHostComposesTheLo |
| 8 | **CE-4103** | 2026-10-29 | ⏳ PART BUILT 2026-10-29 (backend, 456ecf3ff): ③ VERIFIED, cause = ClusterConfiguration.Default froze the first staging root of the process (now built per read; rail CE410 |
| 9 | **CE-4106** | 2026-10-30 | 📋 OPEN 2026-10-30 (coordinator, from ui's scripts/repro-mode-switches.sh header; → backend, ⚠ unverified — a comment, not a tracked finding) — recipes/scenarios/basic-des |
| 10 | **CE-1956** | 2026-11-16 | 📋 OPEN 2026-11-16 (ui; minefields CE-4624) — MinefieldOpsTests.TheCounts_AreDerivedFromThePattern… RED ONCE IN A FULL FILTER RUN, NOT REPRODUCED: once before the per-worl |
| 11 | **CE-1046** | 2026-11-18 | 🟡 PARTLY 2026-11-18 (ui): the wall-clock waits are GONE, the flake is NOT — LiveFromReplayTests waits for kernel FRAMES now (Frames(n) over a loop that counts them); 📐 11 |
| 12 | **CE-1980** | 2026-11-18 | 📋 OPEN 2026-11-18 (ui; found gating CE-1038) — NINE Hrot.SimHost.Tests RAILS RED, PRE-EXISTING (red alone, and at 1bc1cc911^ in a clean worktree): NoHost_ReferencesAnothe |
| 13 | **CE-3476** | 2026-11-18 | 📋 OPEN 2026-11-18 (backend; found gating CE-4670's wire appends, row 8) — EntityOrdersAcrossNodesTests.CE2171_AFollowRoute_OnASplitCluster_DrivesTheRoute RED, and red at  |
| 14 | **CE-3481** | 2026-11-19 | 📋 OPEN 2026-11-19 (backend, found gating CE-4670 VA-S5) — NedTkbBuilderCombatTests.CE3281_EveryBuiltInTypeThatMovesOrFires_IsHeard RED at base 1daca1a98: the F-16C (401:  |
| 15 | **CE-3482** | 2026-11-19 | 📋 OPEN 2026-11-19 (backend, found gating CE-4670 VA-S5) — NedTkbBuilderCombatTests.CE4621_TheMotorcycle_IsType115_Dis80_ClassMotorcycle_RiderAndAFiringPillion_… RED at ba |
| 16 | **CE-3485** | 2026-11-19 | 📋 OPEN 2026-11-19 (backend, found gating the CE-4635 flame roar) — PersonHandsTests.CE3248_AThrow_MakesNoShotReport_AndHeatsNoBarrel_ARifleShotDoes is RED at line 270: a  |
| 17 | **CE-3489** | 2026-11-19 | 📋 OPEN 2026-11-19 (backend, found gating CE-5041) — CgfRecordingIntegrationTests.BothNodes_LiveSimulation_BothRecordingFilesCreated fails at line 117 ("SimHost recording  |
| 18 | **CE-3509** | 2026-11-29 | 🐞 OPEN 2026-11-29 (backend; found building CE-4737) — Fdp.Toolkits.Tests' ReplayBrowser harness (FdpRecordingHarness.cs:13-30) declares TEST structs on ids 296 · 297 · 29 |
| 19 | **CE-4762** | 2026-11-30 | TEST 📋 OPEN 2026-11-30 (coordinator; met by CE-4761's gate, ⛔ not caused by it) — Fdp.Core.Tests EveryEnvReadIsRegisteredTests is RED on the base: 9 env names read but ne |
| 20 | **CE-4772** | 2026-11-30 | TEST 📋 OPEN 2026-11-30 (coordinator; met by CE-4761's rule-⑧ gate, ⛔ not caused by it) — Hrot.ClusterRunner.Integration.Tests TheHostCompositionIsFrozenTests (all 4 compo |
| 21 | **CE-4790** | 2026-12-01 | 📋 OPEN 2026-12-01 (coordinator; found gating CE-4746) — EpisodeLoadClusterOpHandlerTests.EpisodeTagForTest declares [ComponentId(497)], which production RadarEmission too |
| 22 | **CE-4793** | 2026-12-01 | 📋 OPEN 2026-12-01 (coordinator; found gating CE-4746) — a TheTrainingFlowTests class run in ONE process hits OutOfMemoryException (NativeChunkTable) after ~17 editor inst |
| 23 | **CE-6509** | 2026-12-02 | test-health ⏳ OPEN 2026-12-02 (ui; found by CE-4814 S-3) — OneWindowPerProcessTests.CE1039_SessionsOnDifferentThreads_ShareOneWindow_AndEachCanDraw IS RED IN THE FULL Hro |
| 24 | **CE-3523** | 2026-12-03 | 🐞 📋 OPEN 2026-12-03 (backend; found gating §25 slice 2, 230901715) — SIX Hrot.Network.NED.Tests REDS PREDATE §25 (red at e015dcd31, clean worktree): two tables never caug |
| 25 | **CE-11012** | 2026-11-20 | 📋 OPEN 2026-11-20 (ui; found gating RR-1…RR-4) — THREE PRESENTATION RAILS RED BEFORE THE LOOK-RULES WORK: EffectTests.LR1_EveryBuiltInMountLoadsAMunitionType_AndNoCombatN |
| 26 | **CE-11062** | 2026-11-25 | 🔴 OPEN 2026-11-25 (ui; found in CE-11060/11061's gates, not caused by them) — EditorCapabilitiesTests.ResolvedSet_ProducesTheSameSystemSequencesAsTheHandWrittenBlock (Hro |
| 27 | **CE-6544** | 2026-12-13 | 📋 OPEN 2026-12-13 (ui; found gating CE-6543) — FOUR DISPLAY RAILS RED AT BASE dd19965f46, unrelated to the shot record: ADeadJet_FallsWithFire…, CE4865_ASmokeObscurant…,  |
| 28 | **CE-6550** | 2026-12-13 | 📋 PRE-EXISTING RED TESTS at base fdef90a3ea (ui, 2026-12-13; proved in a clean worktree build, xvfb-run -a, and identical at ui tip e06fcecbb3+U-6 — NONE caused by U-1…U- |
| 29 | **CE-11118** | 2026-12-14 | 📋 OPEN 2026-12-14 (found by CE-11116) - TheHostCompositionIsFrozenTests (Hrot.ClusterRunner.Integration.Tests) is red on its own: its checked-in goldens (CompositionSnaps |
| 30 | **CE-518** | ? | 🟡 OPEN — only the integration suite's order-dependence (last paragraph) remains. ⭐ MEASURED 2026-10-04/05 (backend) — the rotating reds are mostly OUT-OF-MEMORY, not orde |
| 31 | **CE-3570** | 2026-12-13 | 🐞 OPEN 2026-12-13 (backend; found gating CE-4963 — NOT backend's code, terrain blocks / the terrain lane) — BlockOperationsTests.T3_ABlockOfEveryElementKind_UnpacksToTheS |
| 32 | **CE-5020** | 2026-11-18 | 🐞 · OPEN 2026-11-18 (terrain lane; found closing CE-4401) — ON A RANDOM (IMPORTED) TERRAIN A FEW ROAD-SURFACE VERTICES SIT UP TO 1.1 M OFF THE GROUND: 📐 Map3DFrameRail.E2 |
| 33 | **CE-5021** | 2026-11-18 | 🧪 · OPEN 2026-11-18 (terrain lane; found closing CE-3428) — ImporterTests.TheHeightStore_AtAFewPosts_EqualsTheInputGrid IS RED WHEREVER SUMO IS INSTALLED: 📐 the synthetic |
| 34 | **CE-5037** | 2026-11-18 | 📐 OPEN 2026-11-18 (terrain) — DangerAreaSensorSystemTests.CE4624_ARouteIntoAKnownMinefield_ReportsANoEnterArea_OnlyForTheSideThatKnows is red in the FULL Fdp.Toolkits.Tes |
| 35 | **CE-5038** | 2026-11-19 | 📐 OPEN 2026-11-19 (terrain, found gating CE-5029) — UniqueBuildingsTests.TheLiveOverlayAndTheCompiler_AgreeOnUniqueHouses is RED, and was red BEFORE BE-3 (measured in a c |
| 36 | **CE-5055** | 2026-11-24 | 📐 OPEN 2026-11-24 (terrain, found gating CE-11051; owner: ui / the UTM rail) — UtmEverywhereTests.TheEightCommittedTerrains_… IS RED WHEREVER A REAL TERRAIN HAS BEEN IMPO |
| 37 | **CE-5049** | 2026-11-23 | 📐 OPEN 2026-11-23 (terrain, found tracing the Stechovice tank; owner: backend / motion) — THE "MOVING BUT GETTING NOWHERE" RULE FAILS A VEHICLE THAT IS TURNING ROUND. 📐 A |
| 38 | **CE-4018** | 2026-10-17 | 📋 OPEN 2026-10-17 (coordinator) — THE SUMO BLOB TOPICS ARE FIXED 64 KB ARRAYS: ddsmonitor cannot read them, and every sample ships 64 KB. 🔒 User: "lets make them implicit |
| 39 | **CE-3298** | 2026-10-22 | 🔴 OPEN 2026-10-22 (backend) — THE EDITOR'S STOP REWINDS THE WORLD BUT MOVES NO WorldEpoch, SO THE NEXT PLAY STARTS WITH THE LAST PLAY'S SYSTEM STATE. Play from edit mode  |
| 40 | **CE-3308** | 2026-10-22 | 🔴 OPEN 2026-10-22 (backend) — Networked_Locomotion_BrainSeesFootstepEvents IS RED AT backend@d9e91cbe1: THE BRAIN SEES NO FOOTSTEP NOTIFY. 📐 Measured in a clean worktree  |
| 41 | **CE-3295** | 2026-10-21 | 🔴 OPEN 2026-10-21 (backend) — TWO POLICE TWINS ARE RED AT backend@9e14ead20, PRE-EXISTING. Found while gating CE-4039 (PostureScenarioTests, the CE223x set): CE2239_Escal |
| 42 | **CE-4821** | 2026-12-03 | 🐞 OPEN 2026-12-03 (coordinator; found by the CE-4788 sweep) — A REVIEW STANDS ONE FRAME SHORT OF ITS TIME, INTERMITTENTLY: tr-episode-late-join's H5 review check (§10-3)  |
| 43 | **CE-3540** | 2026-12-04 | 🐞 OPEN 2026-12-04 (backend; ➡ [handoff](batches/HANDOFF_Coordinator_To_Backend_Split_Reds.md) F-3; found proving E-3 on the split, [report](batches/REPORT_Backend_Split_T |
| 44 | **CE-3550** | 2026-12-05 | 🐞 OPEN 2026-12-05 (backend; found closing CE-3544 / F-5, [report](batches/REPORT_Backend_Split_Reds.md); cause NOT found) — UNDER ARTIFICIAL LOAD (one busy loop per core) |
| 45 | **CE-3551** | 2026-12-05 | 🐞 OPEN 2026-12-05 (backend; found proving CE-6512 on the split) — THE LIVE VERIFY DRIVER'S set ROW CANNOT REACH A BODY'S OWNER ON THE SPLIT: python3 scripts/cluster-verif |
| 46 | **CE-6541** | 2026-12-13 | ⏳ OPEN 2026-12-13 (ui; R-4277) — NO SCENARIO CAN PLAY THE CRASH: ContactBreachEvent (Broke / Bumped) is published only for a hull a PLAYER drives (HullBreakGate.MayBreak, |
| 47 | **CE-6542** | 2026-12-13 | ⏳ OPEN 2026-12-13 (ui; found building audio-glass) — THE window CUE'S ROWS FAIL IN A WINDOWED RUN WHILE THE PANE BREAKS: gw-shoot-the-window run "windowed": true passes " |
| 48 | **CE-5061** | 2026-11-26 | 📋 OPEN 2026-11-26 (terrain, found by CE-4694 — stechovice-battle, live; owner: ui, CE-11050) — THE EDITOR CRASHES ON A SECOND PREVIEW: A ROUND'S NETWORK ID REGISTERED TWI |
| 49 | **CE-9006** | ? | convoy → terrain 🐞 city-battle's road net is cut by hedges — 4 road segments cross a wall LineString (📌 a garden hedge eb1b6b9c…/e0 + /e4 encloses x 135–221, y 950–1050 a |
| 50 | **CE-9011** | ? | convoy → terrain 🐞 — the SUMO-imported road graphs (hrot-terrain-import, CE-4368) KINK at every SUMO junction: each edge is chained along its lane 0, but chains meet at t |
| 51 | **CE-4853** | 2026-12-08 | 📋 OPEN 2026-12-08 (coordinator → backend; found by unreal-ig, [NOTE](batches/NOTE_UnrealIg_To_Hrot_Hill_Attack_Verify_Not_Repeatable.md)) — THE SAME SCENARIO FILE GIVES D |
| 52 | **CE-2427** | 2026-11-08 | 🔴 OPEN 2026-11-08 (behaviors; found by P7-A's wide Map3DFrameRail sweep) — Map3DFrameRail.CE1227_V_DemoCity_TheTerrainIsARetainedLayer_UnderTheGizmos is RED AT BASE. Meas |
