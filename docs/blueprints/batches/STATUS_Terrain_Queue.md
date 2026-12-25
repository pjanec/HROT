<!--STATUS
state: LIVE · updated: 2026-12-24 · current-answer: §1 (the 2026-12-24 overnight block first)
related-designs:
  - HANDOFF_Coordinator_To_Terrain_Bug_Queue.md — the queue (11 rows)
  - PROTOCOL_Autonomous_Lanes.md — how this lane works it
  - NOTE_Zones_To_Terrain_Warm_Load_And_Shipped_Suite.md — the handoff worked overnight 2026-12-24 (items 1 and 2)
-->

# STATUS — terrain, the queue

## 1. Now
### ⭐ `2026-12-24` overnight (user: *"work on that autonomously overnight"*) — NOTE_Zones_To_Terrain_Warm_Load_And_Shipped_Suite
| # | row | state |
|---|---|---|
| 1 | **item 2 — the FULL scenario suite on the zones merge** | ⏳ **IN PROGRESS** — **311 of 722 judged** (tally from the shard logs — ⚠ windowed scenarios write to `shard-N/windowed/`, and a child killed at the 1 h limit leaves no report: count from `shard-*.txt`, `scratchpad/tally.py`). All reds A/B'd so far are red / void the same way on the pre-merge base `86e110d236`; `city-battle` hits the runner's 1 h limit (exit 124) — known slow, zones' CE-5111 (DoorStates.Of), not A/B'd. ✅ audio-guard-dog, audio-footsteps, df-lone-soldier-reflex, dt-course-kit, dt-course-kit-moved, dt-flight-log red the same on base; ✅ dt-osd-bars, dv-drone-battery-out, dv-heartrate-fake red the same on base; ✅ dv-rifle-window red the same on base. ⚠ n03: fire-and-movement + fire-distribution VOID — a first-use **Stechovice** import stalls at "import write 1000/1000" EVEN WITH CE-5109 (terrain) ⇒ measured: Stechovice silent 77 s in the navmesh input stages — fixed by zones' CE-5098, merged (`403edf6270`): 2.1 s; leftover `*.import-*` folders removed. ⚠ n05: 12 of 28 red (front-* trench / sky-watch, gb-duel, hill-attack(-close), hsm-channel-e2e, ia-*) — on the base now. Remaining ~410 in 14 batches (fire-and-movement / fire-distribution re-run with n05: void on the base too — the pre-fix import stall) of 30 (`scratchpad/run-next.sh <ab-list> <tag> <batch>`) ⇒ **no new red from the zones merge so far** |
| 2 | **item 1 — the WARM navmesh load** | ✅ steps 1 + 2 DONE (`8d0e29895f`, `b62697404f`): a warm `sparse-land-mini` load 3.66 GB → ~150 MB, gen-0 ~30 → 1–2, keys unchanged; 0-B rail red-proved; DESIGN_Sparse_Terrain_Build §20. ⏳ wall time on a quiet machine (after the suite) |
| 3 | `uc-convoy-hit` red that arrived on `terrain` in `67759555..563e8c0c` (not zones, not brooks) | queued (lower) — bisect; suspect CE-3842 (backend's vehicles in water V-3) |
| ✅ | **CE-5107** — a refused naval route is LOGGED (aero's CE-14031) | `1c97de81a6` · rail red-proved · NOTE_Terrain_To_Aero_Route_Refusal_Logged |
| ✅ | **CE-5108** — stream banks 1 : 5 so vehicles cross (backend CE-3854) | `d5eb38378d` · water 97 % → 87 % · DESIGN_Water_And_Boats §3c.3 · NOTE_Terrain_To_Backend_Brook_Banks_1_to_5 (backend re-runs vf-tank-brook-car-round) |
| ⚠ | **8 `SparseTerrainFixtureTests` red here** — not ours: no `netconvert` in this container ⇒ the regenerated sparse sets lack `roads/roads.net.xml` and their manifests differ from the committed ones | to tell zones (the tests should skip without netconvert, as `CoastTerrainTests` reads the committed set) |
| — | NOTE_Ui_To_Terrain_Sparse_Terrain_Drawing_Done (chunk sets per inset) · NOTE_UnrealIg_To_Terrain_Ground_Json_V2_Answer | sparse-terrain topics — **zones' work** (they wrote the asks), left to zones |
| ✅ | **merged `coordinator`** — the baker / clip conflict with backend's CE-3844 reconciled on terrain's buffers (`433cc062c4`); NOTE_Terrain_To_Coordinator_Drone_Backend_Baker_Reconciled (coordinator + drone can merge terrain). ⚠ `test-town`'s key digest rail is red on coordinator alone too (same new digest) ⇒ backend to re-pin | `433cc062c4` · `3525b70ace` |
| ✅ | **CE-5109 (terrain) — a re-import no longer voids runs** (aero's ask ①): the bake's unbounded Parallel.For starved the thread pool 63 s ⇒ capped at ProcessorCount (7.6 s; import 409 → 347 s) | `19eaeee138` · NOTE_Terrain_To_All_Reimport_No_Longer_Voids · DESIGN_Cluster_Load_Phase §12.x |
| ✅ | merged `backend` (importer revision 15 — every terrain re-imports once) | `85026fca09`; Fdp.Toolkits nav / bake / mesh / water 625 / 625 (test-town digest re-pinned by backend) |
| — | brooks CE-5105 / CE-5106 | ✅ done (DESIGN_Water_And_Boats §3c.1 / §3c.2); the real Štěchovice brook run needs Overpass (blocked here) |

Self-wake-up: `terrain self-wake-up` (`trig_01C7Z88EDQAkap49YKGFdCCM`, hourly at :37, into this session) — created `2026-12-24` with the user's approval; the older `trig_01MWxGq2irAJ7jQwQQZ4eRUR` no longer exists. ⭐ Kept when the queue empties (R-4292).

### history (before 2026-12-24)
**idle — waiting for a handoff** (`2026-11-19` 14:57 UTC self-wake-up): the open rows wait on other lanes — CE-5040 (behaviors: a commanded squad never reacts MinefieldAhead ⇒ mf-clear-lane-and-cross, then CE-2443 / CE-4624 close + DESIGN_Minefields BUILT), CE-3424.

**MINEFIELD SCENARIOS (HANDOFF_Coordinator_To_Terrain_Minefield_Scenarios, `2026-11-19`)** — `mf-clear-lane-and-cross` authored, ⏳ RED at S3: terrain's half fixed (CE-2443 / KG-7: the route's minefield area also fires on cells the side does not know clear, `31872471f`; the checks grammar's `also` cue, `84114d73c`) and measured green to the sensor buffer; a squad under an HQ never reacts `MinefieldAhead` ⇒ **CE-5040 → behaviors** (NOTE_Terrain_To_Behaviors_Commanded_Squad_Ignores_Minefield.md). ⭐ `mf-knowledge-survives` ✅ 15 / 15 (`248739a57`; red-proved without its saved section; `--verify-replay` REPLAY + PLAYBACK same, the shuffled seeks timed out for every scenario ⇒ CE-5041 → backend, ✅ fixed `e0321b64f`, re-run: REPLAY + PLAYBACK + SEEK same, 121 snapshots). The lane passage (MF-10) + the checks' `Lane` cue `e342aef7c`; design §3g. ⏳ CE-2443 / CE-4624 close and DESIGN_Minefields BUILT wait on CE-5040.

**GLASS WINDOWS FIRST (user, `2026-11-18`: "take this window breaking first, then continue with the terrain editor")** — GW-1 CE-5032 and GW-2 CE-5033 DONE (scenarios `gw-shoot-the-window`, `gw-fire-out` pass); GW-3 CE-5034 (the look) BUILT by terrain (the coordinator's handoff); BE-1 CE-5027, BE-2 CE-5028, BE-3 CE-5029, BE-5 CE-5031 DONE; BE-4 CE-5030 DONE (part 1 the Buildings tools; part 2 the hover, the removed building's ghost, the edit's Details) — BE-1…BE-5 all built; both acceptance scenarios PASS (`te-make-enterable` since ui's CE-5039 run gate — re-run by terrain on `bf92de7cd`, 2 / 2). CE-5039 DONE by ui (the run gate); the path retry is backend's. **Street fight DONE `2026-11-19`** (HANDOFF + STEER): the terrain `wide-corridor`; CE-4672 `pc-corridor-fight` (RED rows named in NOTE_Terrain_To_Behaviors_Corridor_Fight.md); CE-4673 the cover is there — "no cover at 10 m" is the search; CE-4665 not reproduced. ⏭ BE-4 is done; queue empty — next: a handoff. Waiting: CE-3424 (coordinator), CE-4630 (user).
Self-wake-up: `terrain self-wake-up` (`trig_01MWxGq2irAJ7jQwQQZ4eRUR`, hourly at :57) — created at the run's start without an approval prompt; ⭐ KEPT when the queue empties (R-4292); its message is now §1a's text VERBATIM (updated `2026-11-18` 12:05).

## 2. The queue (in order)

| tier | row | state | sha · rail · scenario |
|---|---|---|---|
| P3 | CE-5018 bump makes no breach in a cluster | ✅ DONE — no host published the node id, so the damage entity was requested from the brain node; `HrotNodeBuilder` now publishes `LocalNodeTopology`. Live `--mode all` after: the damage entity on SimHost / Player / Scenario | rails `HrotNodeBuilderTests.CE5018_*` (red-proved: singleton dropped ⇒ 2 red), `BuildingDamageSystemTests.CE5018_*` · ⚠ no scenario row can see it: the scenario run is one editor world (no cluster run exists yet) · UTM §8.3 #8 |
| P3 | CE-4630 a possessed soldier pushed back from a bumped hole | ⚠ NOT REPRODUCED — `--mode all`, bt-doors: a possessed rifleman walks through a dozer's blade hole AND a T-72's door-sized bump into House A and stays (editor and rails agree); lean: before CE-5018 the cluster made no breach at all; left open for the user's re-check | rails `BuildingDamageBakeTests.CE4630_*` (existing) |
| P3 | CE-5019 a charge's crater blocks its own breach | ✅ DONE — a burst that breaches a wall it touches (≤ 0.5 m, `craters.json` `wallContactM`) makes no crater; lane ruling **R-5064 (for review)** | rail `CraterTests.CE5019_*` (red-proved) · `bd-destruction` 10/10 + 2 new 'never in a pit' rows (red with the fix off) · Ground Patches G-7 |
| P4 | CE-2446 an AP mine bursts under a man and hurts nobody | ✅ DONE — the mines' warheads (terrain's own `0573b3a82`) had radii and 0 blast damage; they now take the reference library's blast value | rail `MineClearerTkbTests.AnAntiTankMine_*` (red-proved) · `mf-strike-and-halt` 6/6 · DESIGN_Minefields |
| P4 | CE-2444 an AT mine does not hurt an M1, hurts a man 35 m off | ✅ DONE (verified) — `0573b3a82` + CE-2446 | `mf-at-vs-vehicle` 6/6 |
| P4 | CE-4655 after a strike the squad skirts the field along its edge | ✅ DONE — mines keep `max(spacing/2, 1 m)` inside the outline; ONE `MinePattern.Laid` test (pattern, trigger, clearing, behaviors' recon — cross-lane) | rail `MineTriggerTests.CE4655_*` (red-proved) · NEW scenario `mf-way-round` 4/4 (inset off: blast at 56.5 s) · DESIGN_Minefields MF-2 |
| T2 | CE-4656 a grey block over a baked static car | ✅ DONE — a platform-typed baked obstacle (the parked car) is `DrawnByEntity`; the terrain mesh neither draws it nor cuts the ground under it | rail `StaticObstacleBakeTests.CE4656_*` (red-proved) · NOTE to ui: do the feature obstacles draw twice? |
| T2 | CE-4401 scale-rig roads at height 0 | ✅ DONE — the surface was fixed by ui's CE-1494; the Roads debug gizmo drew at z 0 ⇒ now on the ground (cross-lane, ui's gizmo) | rail `RoadNetworkGizmoTests.CE4401_*` (red-proved) · ⚠ filed **CE-5020** (E2b_V: 9 asphalt vertices ≤ 1.13 m off on a random terrain) |
| T2 | CE-3428 pack the prefilled navmesh tiles | ✅ DONE — measured on `full-1` (106 260 files → about a hundred packs); `NavTilePack` (prefill seals, save merges, seed reads packs then loose) | rails `NavmeshPrefillTests` (2 red-proved) · UTM §12.4 · ⏳ the NAS / Windows staging time is the user's to measure |
| T2 | CE-3426 felling a lone tree, fragments in woods | ✅ DONE — fragments through a wood stopped like rounds (`× (1 − Stop)`); felling was CE-4603 | rail `TerrainWoodsTests.CE3426_*` (red-proved); toolkit Woods / AreaEffect / Crater / BuildingDamage 115 / 115 · ⚠ no scenario bursts in a wood |
| T2 | CE-3440 a breach hot-path allocation rail red 1 in 3 | ✅ DONE — the QueryTimings rails flipped a process-wide switch in parallel with it; their collection now runs alone | rail `QueryTimingsTests.CE3440_*` (red-proved) · 5 / 5 timings runs, every full run green |
| H | CE-4662 thermal drivers, environment half (TD-8/9/12) | ✅ DONE — materials + surfaces + export (R-5065), IR-blocking smoke on the cloud (R-5066), weather `Since` | gates: Fdp.Toolkits.Tests Weather/AreaEffectCloud/TerrainWorld 124/124 · Hrot.Core.Tests NonLethalMunition 14/14 · Hrot.SimHost.Tests BodyPartReplication + TheDescriptorMapIsWired 39/39 (the cloud and weather wire rails — rule 8) · export script 1 787 features / 11 terrains · every new rail red-proved (4 mutations) · DESIGN_Thermal_Drivers §4c |
| H | CE-4664 ground heat marks (TD-14) | ✅ DONE `fbcb5ccb6` — the record, its writer, the entry point for backend, `MarkWarmth` | gates: Fdp.Toolkits.Tests GroundHeatMarks / WorldKeyframes / Crater / ThermalPerception 25/25 · Hrot.SimHost.Tests EntityGroundDamageTranslatorTests + TheDescriptorMapIsWired + SimHostCoreLogicPack 30/30 (the wire rails — rule 8) · 5 mutations, each red · no scenario: nothing writes a mark until backend's CE-4658 (§6a) · DESIGN_Thermal_Drivers §4c · NOTE to backend |
| H | CE-3471 a pig through its pen's wall | ✅ DONE `2f8eaa0c3` — the hull guard let a point landed EXACTLY on a wall's face through (float32 + the T = 0 "already inside" exemption); now: out, never deeper | gates: Fdp.Toolkits.Tests CarKinematics / HullClearance / Breach 208/209 (the one red `BuildingBreachTests` allocation rail: 34/34 three times alone — the CE-3440 shape, the fix allocates nothing) · face rail red-proved · scenarios farm-under-fire ✅ bd-destruction ✅ tt-ground-shaping ✅ tt-nav-los ✅ · tt-dozer-breach 15/16, red with the fix off too ⇒ filed **CE-5022** · Motion Domains + Animals §9b |
| N | CE-4654 D-3 the trigger man rides the burst (behaviors' answer #1) | ✅ DONE — `DetonationNotification.TriggeredBy`, filled by the mine trigger, read by `AreaEffectSystem` (the nearest-person guess only as the fallback) | gates: AreaEffectSystemTests + MineTrigger 52/52 · both new assertions red-proved · filed **CE-5023** (two zero-allocation rails flaky at base, 2 / 10) · NOTE to behaviors |

## 3. Taken from new handoffs
- `HANDOFF_Coordinator_To_Terrain_Bug_Queue.md` at 2026-11-18 (merged coordinator at the run's start).

## 3a. Lane decisions (for the user's review)
| id | decision | what would change it |
|---|---|---|
| R-5064 ✅ APPROVED as built (`DECISIONS_Terrain.md`, user via coordinator `2026-11-18`) | a burst that breaches a wall within 0.5 m of its face makes NO crater (a contact charge spends itself on the wall) | a big bomb landing at a wall should still crater ⇒ scale the skip by kg (e.g. only below the breach table's collapse mass) |

## 4. Notes sent / received
- received + reviewed: `NOTE_Behaviors_To_Terrain_Mine_Maims.md` (D-3, `3418dd0c8`) — ✅ accepted; 3 small findings sent: `NOTE_Terrain_To_Behaviors_Mine_Maims_Review.md` (the trigger man guessed vs `MineStruck.By` — terrain offers to carry it on the burst; no `IsHidden` skip; a misplaced doc comment)
- received: `NOTE_Behaviors_To_Terrain_NoWayRound_EdgeClearance.md` (behaviors, 2026-11-18) — taken: the route clearance (above)
- sent: `NOTE_Terrain_To_Behaviors_Route_Clearance.md` — the ring is built; `mf-no-way-round` goes round now (theirs to re-author)
- sent: `NOTE_Terrain_To_Behaviors_Mine_Edge_Inset.md` · `NOTE_Terrain_To_Ui_Obstacle_Drawing.md`
- none yet

## 5. Gates (rule 8)
| row | gate | result |
|---|---|---|
| CE-5018 | `dotnet test Hrot/Runner/Hrot.ClusterRunner.Tests --no-build --filter HrotNodeBuilderTests` | 26 / 27 — ⚠ `CE1436_CgfShapedHost_PlayLive_…` red, and red with the fix removed too ⇒ not this change (`Single()` on an empty sequence, line 771) |
| CE-5018 | `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests --no-build --filter BuildingDamage` | 34 / 34 |
| CE-5019 | `Fdp.Toolkits.Tests` Crater / BuildingDamage / BuildingBreach / BuildingCollapse | 86 / 86 |
| CE-5019 | `scripts/scenario-regression.sh bd-destruction` | 10 / 10 (wallContactM 0: 3 red) |
| CE-2446 | `Hrot.Core.Tests` MineClearerTkbTests | 2 / 2 (mutation: red) |
| CE-2446 / CE-2444 | `scripts/scenario-regression.sh mf-strike-and-halt,mf-at-vs-vehicle` | 6 / 6 · 6 / 6 |
| CE-4655 | `Fdp.Toolkits.Tests` Mine / Minefield / PlaceKnowledge | 58 / 58 (`CE4624_ATurnedJitteredField_*` now walks only laid cells) |
| CE-4655 | `scenario-regression.sh mf-strike-and-halt,mf-at-vs-vehicle,mf-recon-and-mark,mf-way-round` | 6/6 · 6/6 · 6/6 · 4/4 — ⚠ `mf-no-way-round` 7/8: "nobody enters the field" red at 49.5 s, red WITH THE INSET OFF TOO ⇒ not this change; behaviors' CE-2447 |
| CE-4656 | `Hrot.SimHost.Tests` StaticObstacleBake / CraterBake / BuildingDamageBake / LiveOverlayBake | 41 / 41 (mutation: red) |
| CE-4656 | `Fdp.Toolkits.Tests` Terrain | 475 / 475 |
| CE-4656 / CE-4401 | `xvfb-run -a dotnet test Hrot.Presentation.Tests --filter Map3D\|TheDynamicTerrainLooks` | 713 / 724 — 5 red: `CE4388_*`, `CE4582_*`, 2 × `MotorcycleModelRail` (pre-existing, §1 of STATUS_Terrain_User_Observations) and `E2b_V_*` (needs netconvert, ui reported it red before ⇒ CE-5020) |
| CE-4401 | `Hrot.Presentation.Tests` RoadNetworkGizmoTests | 3 / 3 (mutation: red) |
| post-merge | `mf-way-round,mf-strike-and-halt,mf-recon-and-mark` (after the recon edit, behaviors + ui merged) | 4/4 · 7/7 · 6/6 |
| CE-3440 | `QueryTimings` × 5; `Fdp.Toolkits.Tests` Terrain / Recast / Diagnostics (+ OverlayCompiler, StaticObstacle) | 6 / 6 × 5; 937 / 937 |
| CE-3428 | the same toolkit run · `Hrot.Terrain.Import.Tests` · `Hrot.SimHost.Tests` TerrainLoad / Overlay / Bake | 937 / 937 · 54 / 55 (⚠ `ImporterTests.TheHeightStore_AtAFewPosts_*`: red only WITH SUMO installed — the synth then builds roads and the importer levels them; green at `6c2788ed3` in a clean worktree without SUMO ⇒ filed **CE-5021**, a rail gap, not CE-3428) · 97 / 97 |
| CE-4655 (route) | `Fdp.Toolkits.Tests` Mine / Minefield / PlaceKnowledge / Recast / DangerArea · `Hrot.SimHost.Tests` Minefield / DangerArea / Recon | 208 / 208 · 13 / 13 |
| CE-4655 (route) | `scenario-regression.sh mf-no-way-round,mf-way-round,mf-strike-and-halt,mf-at-vs-vehicle,mf-recon-and-mark` | 4 / 5 — `mf-no-way-round` goes round now (no MinefieldAhead, no blast; the x-only "enters" row and "still halted" red) ⇒ behaviors' CE-2447 re-authoring |
| CE-5018 | live `--mode all`, bt-doors, a possessed TKB 112 rams House A | breach entity 1201 on all three perspectives (before: none) |
