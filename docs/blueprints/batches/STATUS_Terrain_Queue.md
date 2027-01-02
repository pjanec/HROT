<!--STATUS
state: LIVE · updated: 2026-12-28 · current-answer: §1 (the 2026-12-28 Living City S1 block first)
related-designs:
  - HANDOFF_Coordinator_To_Terrain_Living_City_S1.md — the batch worked overnight 2026-12-28 (rows CE-13304, CE-13303, CE-13302)
  - HANDOFF_Coordinator_To_Terrain_Bug_Queue.md — the queue (11 rows)
  - PROTOCOL_Autonomous_Lanes.md — how this lane works it
  - NOTE_Zones_To_Terrain_Warm_Load_And_Shipped_Suite.md — the handoff worked overnight 2026-12-24 (items 1 and 2)
-->

# STATUS — terrain, the queue

## 1. Now

**`2027-01-02` 07:05 UTC — 🟡 CE-13468 (people walk believably) BUILDING, three questions with the coordinator ([progress note](NOTE_Terrain_To_Coordinator_CE13468_Progress_Questions.md)).** WB-1…5 + the W2 wait built; W3 W4 green in both showcases, W1 green in city-life; left: W2 in a crush, W1 on a wall, R5 (the flee, the panic brain's). Before: `2027-01-01` 23:40 UTC — 🟡 CE-13468 (people walk believably, [handoff](HANDOFF_Coordinator_To_Terrain_People_Walk_Believably.md), scope frozen at `4cc204022a`) BUILDING.
### ⭐ `2026-12-31` — HANDOFF_Coordinator_To_Terrain_S6_The_Crowd_At_A_Gate (CE-13376, dispatched `49c07b1cd7`)
| # | step | state |
|---|---|---|
| 1 | risk 2 measured | ✅ `2a78c05783` — a queue forms, but 4.6 p/(m·s) through a 3 m gate (real ~1.3–1.9): bodies overlap; S6 §5.2; NOTE_Terrain_To_Coordinator_S6_Crowd_Risk2 |
| 2 | the contact rule (civilian avoidance) | ✅ `807f5ee811` — coordinator GO (civilians only); 100 through a 3 m gap: closest 0.46 m (was 0.00), 1.79 p/(m·s); rail red-proved; S6 §5.3 |
| 3 | `s6-crowd-panic` on `walled-square` | ✅ `ee2e95ea54` 4/4; stepped hash 1/4/8 threads STATE EQUAL through 25 s (the blast + the jam); read-check 4/4, no undeclared read |
| 4 | CE-13383 the quantifier on a cue that cannot count | ✅ counted near / task / side / health / embark / gesture + refused elsewhere; rails red-proved, ScenarioChecksTests 172/0; 4 scenarios truly red → NOTE_Terrain_To_Coordinator_S6_Crowd_Done_And_CE13383 |
| ⭐ | `--smoke` on `accfd4aad9` (after CE-13376 + CE-13383) | ✅ **76 / 78 PASS**, ~73 min · `bc-room-clear` red = backend's CE-13388 (red since the coordinator merge, not from here; re-run red again) · `af-ground` VOID ×2 (the airfield load makes no progress in 30 s — aero's CE-14034 shape) |
| 5 | CE-13386 a walker's way round a burning room | ⛔ not started — duplicates tutorial's CE-18126 (built, `42f4d74dd6`); NOTE_Terrain_To_Coordinator_CE13386_Is_CE18126 |
| 6 | CE-13392 the four true reds (HANDOFF_Coordinator_To_Terrain_Four_True_Reds, dispatched `0a0c404a4a`) | ✅ one reworded (`97b80d8157`), one = CE-18128, two need a row (bow-ramp jam) — NOTE_Terrain_To_Coordinator_CE13392_Four_Reds |
| 7 | CE-13397 the nice city's road graph (HANDOFF_Coordinator_To_Terrain_Nice_City_Road_Graph, dispatched `18e036064b`) | ✅ `9e40e4c590` + ir-patrol-green 4/4 (A/B: without the graph both cars sit) + ir-dispatch-green 10/10 — NOTE_Terrain_To_Coordinator_CE13397_Nice_City_Roads |
| 8 | CE-13408 personal space by mode, civilians only (HANDOFF_Coordinator_To_Terrain_Personal_Space_By_Mode, `cd8632a5fa`; STEER …_Incident_And_Stability_First: CE-13397 → CE-13408 → CE-13404) | ✅ built `d3d73dfadd` (one done-when not met: s6-crowd-panic makes no crush — note) |
| 9 | CE-13404 `lc-showcase-crowd-panic` on demo-city-green (HANDOFF_Coordinator_To_Terrain_S6_Showcase_Nice_City, `1fd836ea5f`) | ✅ 4/4 + preview; the panic fix `530797173b`; note NOTE_Terrain_To_Coordinator_CE13404_Showcase_Crowd_Panic |
| 8a | CE-13408 follow-up — two people talking | ✅ a man keeps no personal space from his own `Partner` (rail red-proved; 353/0) — ui may set `Conversation.SpacingM` to 1.0–1.3 m |
| 9 | CE-13420 — the player's use key boards by the door he stands at | ✅ BUILT (rails + scenario red-proved, stepped-hash 1/4/8 equal, smoke 76/76) — [note](NOTE_Terrain_To_Coordinator_CE13420_Player_Boards_By_His_Door.md) |
| 10 | CE-3938 — one data-breakpoint composition for the editor and the CGF node | ✅ BUILT (rails red-proved, parallel checks, stepped-hash equal, smoke 78/78) — [note](NOTE_Terrain_To_Coordinator_CE3938_One_Breakpoint_Composition.md) |
| 11 | CE-13431 — breakpoints over HTTP on a cluster node (G9) | ✅ BUILT (rail red-proved, parallel checks, smoke 78/78) — [note](NOTE_Terrain_To_Coordinator_CE13431_G9_Cluster_Breakpoints.md) |
| 12 | CE-13432 — CD-0: the HQ closes an incident and answers several at once ([handoff](HANDOFF_Coordinator_To_Terrain_CD0_Several_Incidents.md)) | ✅ DONE — S1 `e4972f39ca` · S2 `a0c96dd8ac` · S3 `729b37e47a` (an incident closes when its units are done; the slot is reused) · goldens `5b8eae8b17` · smoke 76 / 76 · [S3 note](NOTE_Terrain_To_Coordinator_CE13432_S3_Done.md) · CE-13451 / CE-13452 DONE · CE-13457 handed back |

### ⭐ `2026-12-29` — STEER_Coordinator_To_Terrain_After_R5085 (own open rows; started after merging coordinator)
| # | row | state |
|---|---|---|
| 1 | CE-5523 vehicles cannot take Štěchovice old town's south main road | ✅ `a1f7d1010f` + `ea3923d644` — flat junction plates squeezed an 11° road into 21°; G-21b / R-5086 (user: "Agreed") a junction is a tilted plane, capped 8°; Revision 17; rails CE5523 ×3 (red-proved); `osm-old-town-drive` 6/6 (new) · `osm-two-insets-drive` PASS |
| 2 | CE-5038 / CE-5037 | ✅ ticked — both already closed by ship's bug sweep (`636fb9c313`), rows never ticked |
| 3 | CE-5059 an authored bridge on a base building gives no warning | ✅ `7f42c6fe55` — warns, naming the house and the Remove base edit; rails ×3 |
| 4 | CE-5023 the mine trigger's zero-allocation rails flake | ✅ the runtime's per-thread counter books rare one-offs (fixed sizes, any section, no work, no GC) — `SteadyAllocation` (FDP/TestShared): warm once, smallest of 3 windows; class 0 / 30 red (was 2 / 20); red-proved. ⭐ Other zero-allocation rails can adopt it |
| 5 | CE-5074 leaving a moving building for a world goal | ✅ R-5087 (user approved lean B) — the solver's exit step; `mb-train-leave` 4/4 neighbours PASS; §7.6c |
| ⭐ | `--smoke` (R-4443) on `44e9edabd2` (after CE-5023 and CE-5074) | ✅ **78 / 78 PASS**, 0 VOID, ~78 min (20:53 → 22:12) |
| 6 | remaining own rows | ⏸ CE-5002 (a once-per-session ~21 ms cold path: a profiler first) · the sparse-terrain programme rows · rows owned by other lanes — **idle — waiting for a handoff** |
| ⭐ | `--smoke` (R-4443) on `e09360e7d8` (Revision 17: every imported terrain re-imports) | ✅ **78 / 78 PASS**, 0 VOID, ~98 min (17:26 → 19:04, resumable runner) |

### ✅ CLOSED `2026-12-29` — HANDOFF_Coordinator_To_Terrain_Living_City_S5_Night (CE-13326 / CE-13327, dispatched `cc86b933b8`) — WITHDRAWN
⛔ Not built — user: *"Yes, Unreal can render it itself, HROT doesn't need to."* Nothing in the sim reads a local light ⇒ visual only ⇒ Unreal's (R-5085,
DECISIONS_Terrain, NOTE_Terrain_To_UnrealIg_Night_Lights_Are_Yours). The draft design is parked on `terrain-wip-night-lights`.

### ✅ DONE `2026-12-29` — HANDOFF_Coordinator_To_Terrain_Living_Town_Sumo_Net (CE-13307, dispatched `2d0c04fa94`; started after merging coordinator)
| # | step | state |
|---|---|---|
| 1–2 | the net from the generator, committed, referenced | ✅ `7ae24889c6` — netconvert on the same road graph, `sumoNet { file, anchor 1000,1000 }`; world / roads byte-identical; preview unchanged |
| 3 | every bay and apron within SUMO's snap radius, a rail | ✅ `1b53a8e01a` (worker): `CE13307_EveryBayAndApronOfLivingTown_IsWithinSumosSnapRadius`, red-proved. Was: 🔨 worker (`TrafficRoadPoint.Near` on the committed net); measured: doors 9.8 m, aprons 1.8 m |
| 4 | the nine `lc-*` scenarios; `lc-beacon` on SUMO | ⚠ 9 / 9 PASS on the netted town — but `lc-beacon` is NOT handed to SUMO (no take / refuse logged, the 8 s hold, GOLDEN same) ⇒ CE-5524 → backend, NOTE_Terrain_To_Backend_Lc_Beacon_Never_Handed_To_Sumo (`751ef1a53f`) |
| ⭐ | **`--smoke` (R-4443)** on `7d502c4b2e` | ✅ **77 / 77 PASS** (76 + 2 second-try), 0 VOID, ~73 min (06:35 → 07:48) |

### ✅ DONE `2026-12-29` — HANDOFF_Coordinator_To_Terrain_Own_Reds_After_S1 (dispatched `c4304237d9`; started `2c1e104dd4`, merged coordinator)
| # | row | state |
|---|---|---|
| 1 | **CE-5522** prefill rail | ✅ `dff8fc7f17` — the RAIL's claim moved (bisect: `ef23e8b475` CE-5120 counts a stamped load as Reused); both routes pinned, red-proved; UTM §14.5. Was: IN PROGRESS — red at line 102: the first-use import writes NO `navtiles` folder (the prefill never writes). Bisecting in a worktree (scratchpad/bisect5522, script bisect5522.sh) from `6dbda709fa` (2026-12-24) to `4fea83ea33` |
| 2 | **CE-5513** height-store rail vs levelled roads | ✅ `c439003053` (worker; reviewed) — worker: skip posts on a road corridor (the row's own fix) |
| 3 | **CE-5133** a synth terrain without its road net, silently | ✅ `268479da16` (worker; reviewed) — the importer warns (report, terrain.json `warnings`, log) — lean: the IMPORTER (the one place every source passes) detects road plain files without `roads.net.xml` ⇒ an ImportReport WARNING, a `terrain.json` `warnings` entry, a logged warning |
| 4 | **CE-5521** Štěchovice's old town cut off | ✅ merged from `terrain-wip-ce5521`: the deck at a chain's end starts on the bank road; scenario PASS; importer revision 16; CE-5523 filed (vehicles on the south road). Was: 🔍 Opus measuring (no builds while the worker builds): deck `osm-bridge/26476508` spans y 706–829, its south end one corner 1.0 m over the ground | |
| 5 | **CE-5520** the filtered coarse fetch | ✅ `5d4f494eaf` (worker; reviewed) + `place` in both queries; Osm.Tests 170 / 1 skip. SMOKE 77 / 77, 0 VOID, 80 min (03:34 → 04:54) on `618ffecf18`. Was: 🔨 next — worker; + the Overpass query gains amenity / shop / public_transport (CE-13304's POIs never asked for) |

### ✅ DONE `2026-12-28` overnight — HANDOFF_Coordinator_To_Terrain_Living_City_S1 (R-4453; user: *"take the living city handoff. work autonomously overnight. use warm sonnet"*)
started at `4fea83ea33` (merged coordinator@e9006dd662+). Self-wake-up `trig_01C7Z88EDQAkap49YKGFdCCM` RE-ENABLED (hourly at :37). Warm worker `a6bd27dece358ddfb`.
| # | row | state |
|---|---|---|
| 1 | **CE-13304** OSM POIs + garages | ✅ `0bfb0acd1d` (worker; reviewed) — Osm 166/1 skip · InputSet 36 · Import 162 / 2 red PRE-EXISTING at 4fea83ea33 (TheHeightStore_AtAFewPosts, AFirstUseImport_Prefills) · Toolkits Terrain 1035 / 1 red = my gabled roof, fixed. Was: — design `DESIGN_Terrain_From_OSM.md` §16 READY-TO-BUILD (`4fea83ea33`); worker building PoiRules → pois.geojson → world `poi` → TerrainWorldParser; garage Garage door |
| 2 | **CE-13303** the templates | ✅ `e0ecfbe5e6` (worker; reviewed): 7 templates expand with D-6 Garage doors · a vehicle drives up the car park's vehicleRamps · every bay floor on the vehicle mesh · the `underground-garage` ground feature, a vehicle drives down it · 15 rails, one red-proof per part · NOTE_Terrain_To_Ui_Underground_Garage_In_The_Picker (`3786ea3008`). Was: IN PROGRESS (worker, from `110bb719d4`): templates as data done (`c3c92def76`, roof fix, vehicleRamps on since merging behaviors); worker writes the bake / vehicle-reach rails + `UndergroundGarage` feature. Was: design `docs/designs/city-life/DESIGN_Living_Town.md` §1–§2 READY-TO-BUILD; next for the worker after row 1. Backend's doorKind/vehicleRamps parser NOT yet pushed (origin/backend a8a0ca0cba = design only) ⇒ ramps as width-5 stairs first (D-12) |
| 3 | **CE-13302** living-town | ✅ `b1f3075725`: loads in 0.07 s (1.45 s with every navmesh layer); a vehicle routes square → every station's apron; preview.jpg. ⏳ behaviors' `lc-*` scenarios on it when they exist. Was: generator `scripts/gen-living-town.py` committed (`35ed71ebf3`); the terrain files wait for row 1's `poi` parse (+ a `.gitignore` whitelist line) |
| ✅ | **STEER_Coordinator_To_Terrain_Living_City_Format_Is_Backends** taken: merged `origin/coordinator` (`bf291c6432`) — NO conflicts; `terrain` now differs from `coordinator` only by this lane's own files (backend's doorKind / vehicleRamps is the one implementation). rails after the merge: Toolkits (LivingCityTemplates, Tunnel, CE4662, RecastNavmeshFactoryTests, CE13292) 79 / 79 on a fresh build (`45a50428fc` re-pointed the template rails at backend's `DoorKind`) · Osm 166 / 1 skip · InputSet 36 · Import 162 / 2 red PRE-EXISTING (CE-5513, CE-5522) |
| ⚠ | **`--smoke` (R-4443)** on `277c762871`: **72 / 77** (75 + 2), 0 VOID, ~68 min (00:45 → 01:53); the 5 reds are ALL ships / decks (gb-man-overboard, gw-gangway-boards, mb-c130-board, nv-carrier-heli-ride, nv-ship-smoke) = exactly CE-2621's (`d4821a1066`, coordinator: CE-3425's empty-frame fast path blinded worlds to their ships) — not this lane's. `terrain` fast-forwarded to coordinator `a1d8213400`; the five re-run there: **5 / 5 PASS** ⇒ SMOKE 77 / 77 with CE-2621 |
| ✅ | NOTE_Ui_To_Terrain_Underground_Garage_In_The_Picker — ui put `underground-garage` in Add Entity ▸ Earthworks, Details and the birth name |
| ✅ | merged `behaviors` (`110bb719d4`) — — the S1 format (doorKind, vehicleRamps) is on BEHAVIORS, not backend (NOTE_Behaviors_To_Terrain_UnrealIg_Living_City_Format_On_Behaviors) | after the worker commits row 1; then the car park writes `--vehicle-ramps` |

### ⭐ `2026-12-24` overnight (user: *"work on that autonomously overnight"*) — NOTE_Zones_To_Terrain_Warm_Load_And_Shipped_Suite
| # | row | state |
|---|---|---|
| 1 | **item 2 — the FULL scenario suite on the zones merge** | ⏸ **PAUSED by the user `2026-12-25` 10:44** (the hourly self-wake-up disabled, not deleted). **311 of 722 judged**; every red A/B'd on `86e110d236` is red the same way there **except `gb-duel`** (F2 Blue breaks off below 40 %: SKIP on the base, FAIL on the merge — NOTE_Terrain_To_Zones_Suite_Gb_Duel_Differs; lead zones' CE-5100 `37c6d04476`). Undecided (void on the base, which lacks the import fixes): front-still-vs-recon, hill-attack, ifv-standoff. To resume: `scratchpad/run-next.sh` with the next `batch-NN` (lists in the scratchpad; `tally.py` counts from the shard logs). |
| 2 | **item 1 — the WARM navmesh load** | ✅ steps 1 + 2 DONE (`8d0e29895f`, `b62697404f`): a warm `sparse-land-mini` load 3.66 GB → ~150 MB, gen-0 ~30 → 1–2, keys unchanged; 0-B rail red-proved; DESIGN_Sparse_Terrain_Build §20. ⏳ wall time on a quiet machine (after the suite) |
| 3 | `uc-convoy-hit` red that arrived on `terrain` in `67759555..563e8c0c` (not zones, not brooks) | queued (lower) — bisect; suspect CE-3842 (backend's vehicles in water V-3) |
| ✅ | **CE-5107** — a refused naval route is LOGGED (aero's CE-14031) | `1c97de81a6` · rail red-proved · NOTE_Terrain_To_Aero_Route_Refusal_Logged |
| ✅ | **CE-5108** — stream banks 1 : 5 so vehicles cross (backend CE-3854) | `d5eb38378d` · water 97 % → 87 % · DESIGN_Water_And_Boats §3c.3 · NOTE_Terrain_To_Backend_Brook_Banks_1_to_5 (backend re-runs vf-tank-brook-car-round) |
| ⚠ | **8 `SparseTerrainFixtureTests` red here** — not ours: no `netconvert` in this container ⇒ the regenerated sparse sets lack `roads/roads.net.xml` and their manifests differ from the committed ones | to tell zones (the tests should skip without netconvert, as `CoastTerrainTests` reads the committed set) |
| — | NOTE_Ui_To_Terrain_Sparse_Terrain_Drawing_Done (chunk sets per inset) · NOTE_UnrealIg_To_Terrain_Ground_Json_V2_Answer | sparse-terrain topics — **zones' work** (they wrote the asks), left to zones |
| ✅ | **merged `coordinator`** — the baker / clip conflict with backend's CE-3844 reconciled on terrain's buffers (`433cc062c4`); NOTE_Terrain_To_Coordinator_Drone_Backend_Baker_Reconciled (coordinator + drone can merge terrain). ⚠ `test-town`'s key digest rail is red on coordinator alone too (same new digest) ⇒ backend to re-pin | `433cc062c4` · `3525b70ace` |
| ✅ | **CE-5109 (terrain) — a re-import no longer voids runs** (aero's ask ①): the bake's unbounded Parallel.For starved the thread pool 63 s ⇒ capped at ProcessorCount (7.6 s; import 409 → 347 s) | `19eaeee138` · NOTE_Terrain_To_All_Reimport_No_Longer_Voids · DESIGN_Cluster_Load_Phase §12.x |
| ✅ | merged `backend` (importer revision 15 — every terrain re-imports once) | `85026fca09`; Fdp.Toolkits nav / bake / mesh / water 625 / 625 (test-town digest re-pinned by backend) |
| ✅ | **CE-5500 — the `bigland` preset** (HANDOFF_Zones_To_Terrain_Big_Land_Preset): squares westford (−6000, 0) · midtown (0, 0) · eastvale (5000, 3500); import 190 s / 1 078 MB / 44 394 tiles with the SUMO net and the bridge | `6c5e21b41d` · `d66f4c45c5` · NOTE_Terrain_To_Zones_Big_Land_Preset_Built |
| ✅ | **SUMO 1.20.0 installed on this VM** (user: *"install the sumo whatever you need"*; `scripts/install-sumo.sh` → `.local/sumo/1.20.0`, gitignored; ⚠ per VM — re-run on a fresh one) ⇒ `SparseTerrainFixtureTests` 16 / 16 | — |
| ✅ | **CE-5507 — the invented band only round a small terrain's land edge** (RESUME_Terrain_Apron_Scope, ruling R-5081) | ✅ built `ebced61800` + rail fix `3f3bb57d58`: no band past a coarse outer (drawn, queried, exported `"beyond": "edge-held"`); a sea edge KEEPS its apron (measured: empty sky without it); CE-5508 → ui (the sea apron drawn as grass). Gates: Fdp.Toolkits Terrain 1021/1021 (parallel + read check) · sparse export 4/4 · IgExport 9/10 (the known pre-existing red) · Map3D frame rails: 0 new reds (CE4388 red at base; CE4865 / CE4582 order-only; E2b_V = CE-5020, shows now SUMO is installed) · scenarios ar-loads, sp-two-insets-stand, ar-speedboat-between-towers PASS · **SMOKE 77 / 77 (75 + 2 windowed), 0 void, 49 min** |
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
