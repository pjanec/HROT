<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: §2 the steps and their state (the live checklist — tick as each lands) · §3 how it is tested · §4 the small test area
stale-below: nothing
related-designs:
  - ../DESIGN_Terrain_From_OSM.md — §15 OWNS the design this plan builds (classes, sequence, rules, estimate, wizard); deviations are folded back THERE
  - ../designs/terrain/DESIGN_Sparse_Terrain_Build.md — OWNS the layout format, InputSetChecks and the sparse import this produces
  - ../DESIGN_Simulated_User_Input.md — OWNS /ui/input and /ui/imgui, the routes the walk drives the editor with (the tutorials' machinery)
  - ../presentation/PLAN_Tutorials.md — the walk method this plan's §3 ③ reuses
-->
# PLAN — build the OSM coarse area with 1 m insets *(terrain lane; CE-5515…CE-5519)*

🔒 User, `2026-12-28`: *"The suggestion for the terrain importer is approved. Please start building it. Make sure you test it using the available machinery, like
the user clicking and operating the UI, the same that we are using for tutorials. And make sure you are testing it on a smaller area, so it doesn't take
long. And please have a plan written, so it's not just in your context memory and you can follow it."*

⭐ The design is [DESIGN_Terrain_From_OSM §15](../DESIGN_Terrain_From_OSM.md) (R-5082…R-5084). This file is the ORDER and the STATE; it carries no design.

## 1. Rules for the build

| | |
|---|---|
| one step at a time, each committed and pushed with its gate rows in the commit message | ⛔ no step starts on a red gate of the one before |
| a dense area (no inset) stays EXACTLY today's path — ⭐ one 1 m box alone is a full terrain (user `2026-12-28`: *"we should still support the case where there is no big terrain surrounding some inset, that the high resolution inset is the only terrain"*) | every existing OSM / wizard / importer test unchanged is a gate row of every step; step 6 and the walk (step 9) also do a ONE-box import |
| the hard rules have ONE home (`InputSetChecks`' constants) | the wizard's live check and the import read the same numbers |
| deviations from §15 go into §15 (marked) in the same commit | ⛔ never only here |
| small data only | §4's area; no step imports anything bigger than it |
| ⭐ well-specified build steps go to ONE standing Sonnet worker (CLAUDE.md "Sonnet delegation"; user `2026-12-28`: *"are you aware of warm sonnet based development for well defined tasks described in claude.md? are you using it?"*) | steps 6, 7, 8 → the worker, briefed with the measured seams + checkable gates; Opus designs, reviews the DIFF (does not re-run its tests), and drives step 9's walk |

## 2. The steps *(☐ open · ◐ in progress · ☑ done — with the commit)*

| # | step | tracker | gate | state |
|---|---|---|---|---|
| 0 | this plan; the small test area picked (§4) | — | the area's OSM downloads under the API cap; the insets hold buildings | ☑ `2026-12-28` |
| 1 | `CheckLayout` tests an inset's RING inside the outer | CE-5519 | red-proved rail in `InputSetTests`; `Hrot.Terrain.InputSet.Tests` + `SparseTerrainFixtureTests` green | ☑ `2026-12-28` (35/35; sparse + bigland 18/18; red-proved) |
| 2 | the contract: `OsmArea` / `OsmInsetBox` (`IsDense`), `OsmAreaRules` (hard vs recommendation, reading `InputSetChecks`' constants), `AreaFrame`'s 6 km → a recommendation; `IOsmTerrainPipeline` takes an `OsmArea` (a dense area = today's call) | CE-5515 | new `OsmAreaRulesTests` (each §15.4 row, red-proved); `Hrot.Terrain.Osm.Tests` + `CliTests` unchanged except the 6 km rows, which become "amber, allowed" | ☑ `2026-12-28` `47010fb04b` (Osm.Tests 140/140 + 1 opt-in skip; rules red-proved ×2; wizard tests 15 pass — the wizard still refuses > 6 km until step 6) |
| 3 | `ImportEstimate` (§15.5 formulas) | CE-5518 (part 1) | `ImportEstimateTests`: the two mockup states give the mockup's numbers (±1 in the shown digit) | ☑ `2026-12-28` (3/3, red-proved; the mockup re-generated from the formula's numbers; §15.5's disk formula corrected) |
| 4 | `OsmLayoutWriter`: the coarse fetch (R-5083 filter) + DEM at the coarse cell; one pipeline run per inset (its box ⊕ ring); features merged once, roads merged → one netconvert; ONE layout set | CE-5516 | a rail on §4's area: two insets → `InputSetChecks` green → imports (sparse path) → buildings only in the insets, roads across; timed | ☑ `2026-12-28` (no separate writer class — the pipeline's write path branches, §15.9; `LayoutWriteTests` 3/3 red-proved, `OsmLayoutImportTests` 1/1, Osm.Tests 146/146) |
| 5 | `ArchipelagoSynth` onto `OsmLayoutWriter`'s shared pieces (the per-inset run + feature move + roads merge) | CE-5516 (part 2) | the three island sets + `archipelago` regenerate with the same sha256 per file | ⊘ `2026-12-28` NOT NEEDED — measured: with no separate writer (§15.9) nothing is duplicated: the archipelago writes a DESIGNED ground (sea bed, karst, islands placed by translation) through its own `Ground`, the pipeline one real place's DEM through `HeightBuilder`; the archipelago merges several islands' roads into one netconvert, the pipeline has one place. No code moved, so no regeneration gate |
| 6 | the wizard model: `OsmArea`, the two tools, findings, Merge, the estimate; Preview / Import over an area | CE-5517 (part 1) | `OsmWizardModelTests` rows (⭐ one box alone ⇒ dense 1 m, today's result; draw coarse, add inset, too close → red + Next greyed, Merge, outside → red, oversize → amber + Next allowed) | ☑ `2026-12-28` `9ed8a87ddb` (the Sonnet worker; reviewed: TerrainOsm 22 pass / 7 skip, 8 new rows red-proved; search → inset by the TOOL, §15.9) |
| 7 | the wizard view: the Area step as the mockup (map tools, multiple boxes with chips, the insets list, the estimate panel) | CE-5517 (part 2) | the mockup-fidelity frame rail (`TheOsmWizardMatchesItsMockupTests` style) under `xvfb-run -a`; side-by-side frame vs mockup in the report | ☑ `2026-12-28` `cd0d56df51` (the worker; reviewed: side-by-side checked; TerrainOsm under xvfb 33 pass / 1 opt-in skip; 5 rails red-proved; 0 B a steady frame; deviations in §15.9) |
| 8 | the CLI: `hrot-terrain-osm --inset NAME:S,W,N,E` (repeatable), `--coarse-cell` | CE-5517 (part 3) | `CliTests` rows | ☑ `2026-12-28` `cf3bbee3b2` (the worker; reviewed; Osm.Tests 155 pass; 6 rows red-proved; ⚠ inset names not checked as folder names → fixed next) |
| 9 | ⭐ THE WALK — the editor in a hidden window, driven like a tutorial (§3 ③) on §4's area: open the wizard from its menu, drag the coarse area, Add inset ×2, provoke and fix a too-close red, Next → Options → Preview → Import; the new terrain opens in a New Scenario | all | the walk script exits 0; frames captured at each step (scratchpad, ⛔ not git); the imported set passes `InputSetChecks` | ☑ `2026-12-28` **`scripts/walk-osm-coarse-insets.py WORKDIR` — WALK PASSED, scripted, end to end** (12 frames, scratch only): blank scenario → File ▸ New ▸ Terrain from OpenStreetMap… → search → the place's 6.6 × 5.9 km box AMBER → handles onto §4 → two insets drawn + renamed → a 142 m third RED, Merge offered, Next refused → Merge → name → preview (197 buildings, within budget) → import 20 s → a 20 m outer + two 1 m insets set with its road net (51 km), 8 MB terrain; then ONE box → a dense 1 m set (no layout) as today. Measured on the way: the window is drawn on Xvfb (not hidden); the wizard is not on the Start surface (R-4151) so the walk makes a blank scenario first; pan = right-drag; the cluster must finish booting before the first click; SUMO had to be reinstalled (pip `eclipse-sumo==1.20.0`); ⚠ the ready line says "N km of roads" even when netconvert failed (noted, small) |
| 9a | the walk's two enablers (Opus): ① `HROT_OSM_FILE` — the editor's wizard reads its map data from a file (`OsmPipelines.FromFile`; Overpass is unreachable here; the DEM and netconvert stay live) ✅ written `2026-12-28`, builds with step 6; ② a READ-BACK route `GET /ui/osm-wizard` — the step, the area and insets, the findings, the estimate and the map's geo→screen projection (precedent: `/ui/map/menu` computes a unit's screen point) — after step 7, which owns the map view; ⛔ every ACTION stays `/ui/input` / `/ui/imgui` | — | a route rail (the projection round-trips a point); the walk uses it | ☑ `2026-12-28` `170f049149` + `40012d6637` (GET /ui/osm-wizard, /ui/osm-wizard/screen; documented; editor builds) |
| 10 | the feature scenario `osm-two-insets-drive` on the walked terrain (a vehicle from one inset to the other along an outer road) + the calibration rail (CE-5518 part 2, three small sizes) | CE-5516, CE-5518 | `scripts/scenario-regression.sh osm-two-insets-drive`; calibration within ±30 % | ☑ `2026-12-28` `osm-two-insets-drive` **PASS** (306 s) on the walked set (committed `assets/terrain-input/osm-two-insets`, 6.7 MB); its first start was cut off on every import of the place → CE-5521, start moved to the inset's connected north. Calibration: `scripts/osm-estimate-calibrate.py` measured three imports; `ImportEstimateCalibrationTests` holds all within ±30 % (`75cddc22ca`); §15.5 and the mockup updated (`b2a07825e7`) |
| 11 | fold the as-built into §15; tick the tracker rows; `--smoke` once | all | SMOKE row (R-4443) | ☑ §15.9 folded, CE-5515…5518 closed; SMOKE 77 / 77 pass, 0 VOID, ~68 min (2026-12-28) |

## 3. How it is tested — three layers

| layer | what | machinery |
|---|---|---|
| ① rails | rules, estimate, writer, model — offline, seconds | xUnit, the existing OSM fixtures (`Fx`, `FuncDem`, `TestRoads`) + §4's saved file |
| ② frames | the Area step drawn as the mockup | the UI frame rail harness (`UiFrameHarness`), `xvfb-run -a` |
| ③ ⭐ the walk | a person's clicks on the REAL editor | the tutorials' machinery: `POST /ui/input` (drag / click / keys, DESIGN_Simulated_User_Input §9, `drag` §12) and `POST /ui/imgui/activate|type` (§7.2), read back by `GET` routes and frame captures; a script `scripts/walk-osm-coarse-insets.py` keeps it repeatable |

⚠ Overpass is unreachable from the cloud VM (measured `2026-12-28`: the proxy closes the tunnel; `TheWizardRunsLiveTests` records the same). ⇒ the walk's
editor reads §4's OSM from a FILE (`FileOsmSource`, which already exists) through an editor setting for tests; the DEM (Copernicus S3) and netconvert are live.

## 4. The small test area

⭐ **Štěchovice + Hradištko** (Czechia), two villages ~2 km apart along the road north from Štěchovice — picked `2026-12-28`, shrunk the same day (user:
*"Keep the test area really small. For development you do not need anything large. Whatever is large takes time, takes space."*):

| | box (S, W, N, E) | size | content (OSM, measured) |
|---|---|---|---|
| the area (coarse, 20 m) | 49.846, 14.400, 49.874, 14.416 | ≈ 1.2 × 3.1 km | 25 409 nodes, 2 653 ways, 2 172 buildings (6.7 MB — whole ways crossing the box) |
| inset `stechovice` (1 m) | 49.8497, 14.4034, 49.8523, 14.4076 | 300 × 300 m | 95 buildings |
| inset `hradistko` (1 m) | 49.8676, 14.4070, 49.8702, 14.4112 | 300 × 300 m | 75 buildings |

⇒ 1 m area with rings ≈ 2 × 0.25 km² = 0.5 km² ⇒ the fine bake in seconds (§15.5). ⛔ Nothing bigger in development.
The insets are ~1.7 km apart (far over the 200 m gap). ⚠ The raw OSM is NOT committed (9 MB): the walk downloads it from the OSM main API
(`/api/0.6/map`, under its 50 000-node cap) into the scratchpad; the rails use the existing synthetic fixtures; step 10 commits the WALKED input set (as
`Stechovice` is committed), so the scenario runs offline.

## 5. Log *(newest first — one line per landed step)*

- `2026-12-28` step 7 (CE-5517 part 2) `cd0d56df51`: the Area step drawn as the mockup (the worker; reviewed against the side-by-side). Step 8 dispatched; Opus on 9a (the route) + the walk script.
- `2026-12-28` step 6 (CE-5517 part 1) `9ed8a87ddb`: the wizard model (the worker; reviewed). `HROT_OSM_FILE` committed; 4 test switches of this session declared (the env registry rail had never run here). Step 7 dispatched to the worker.
- `2026-12-28` step 5: not needed (no duplicate exists once the writer is the pipeline's own path) — §15.9.
- `2026-12-28` step 4 (CE-5516): `IOsmTerrainPipeline` takes an `OsmArea`; the layout is a branch of the dense write path (§15.9), not a new class; the coarse fetch filter is CE-5520.
- `2026-12-28` step 3 (CE-5518 part 1): `ImportEstimate` (`Of(OsmArea, buildings?)`, `From(fine, coarse, cell, buildings)`); the mockup shows exactly its numbers; §15.5's disk row was ten times too large for the coarse area — corrected.
- `2026-12-28` step 2 (CE-5515) `47010fb04b`: `OsmArea` / `OsmInsetBox` / `OsmAreaRules`; `AreaFrame.Measure` refuses only what the grid cannot hold (64 M posts); `MaxSideMetres` → `RecommendedSideMetres` by Roslyn. ⚠ The pipeline's `OsmArea` overloads move to step 4 (with the writer) so no stub is reachable.
- `2026-12-28` step 1 (CE-5519): `CheckLayout` refuses an inset whose RING leaves the outer — rail `ABrokenLayout_IsNamed(ring)`, red-proved.
- `2026-12-28` §4 shrunk (user): a 1.2 × 3.1 km strip, two 300 m insets.
- `2026-12-28` step 0: the area is Štěchovice + Hradištko (§4); the raw OSM downloaded by the walk, not committed.
- `2026-12-28` plan written.
