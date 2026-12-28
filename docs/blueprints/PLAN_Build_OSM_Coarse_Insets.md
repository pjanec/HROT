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

## 2. The steps *(☐ open · ◐ in progress · ☑ done — with the commit)*

| # | step | tracker | gate | state |
|---|---|---|---|---|
| 0 | this plan; the small test area's OSM saved (§4) | — | the file is committed, `InputSetChecks` reads a dense set from it | ☐ |
| 1 | `CheckLayout` tests an inset's RING inside the outer | CE-5519 | red-proved rail in `InputSetTests`; `Hrot.Terrain.InputSet.Tests` + `SparseTerrainFixtureTests` green | ☐ |
| 2 | the contract: `OsmArea` / `OsmInsetBox` (`IsDense`), `OsmAreaRules` (hard vs recommendation, reading `InputSetChecks`' constants), `AreaFrame`'s 6 km → a recommendation; `IOsmTerrainPipeline` takes an `OsmArea` (a dense area = today's call) | CE-5515 | new `OsmAreaRulesTests` (each §15.4 row, red-proved); `Hrot.Terrain.Osm.Tests` + `CliTests` unchanged except the 6 km rows, which become "amber, allowed" | ☐ |
| 3 | `ImportEstimate` (§15.5 formulas) | CE-5518 (part 1) | `ImportEstimateTests`: the two mockup states give the mockup's numbers (±1 in the shown digit) | ☐ |
| 4 | `OsmLayoutWriter`: the coarse fetch (R-5083 filter) + DEM at the coarse cell; one pipeline run per inset (its box ⊕ ring); features merged once, roads merged → one netconvert; ONE layout set | CE-5516 | a rail on §4's area: two insets → `InputSetChecks` green → imports (sparse path) → buildings only in the insets, roads across; timed | ☐ |
| 5 | `ArchipelagoSynth` onto `OsmLayoutWriter`'s shared pieces (the per-inset run + feature move + roads merge) | CE-5516 (part 2) | the three island sets + `archipelago` regenerate with the same sha256 per file | ☐ |
| 6 | the wizard model: `OsmArea`, the two tools, findings, Merge, the estimate; Preview / Import over an area | CE-5517 (part 1) | `OsmWizardModelTests` rows (⭐ one box alone ⇒ dense 1 m, today's result; draw coarse, add inset, too close → red + Next greyed, Merge, outside → red, oversize → amber + Next allowed) | ☐ |
| 7 | the wizard view: the Area step as the mockup (map tools, multiple boxes with chips, the insets list, the estimate panel) | CE-5517 (part 2) | the mockup-fidelity frame rail (`TheOsmWizardMatchesItsMockupTests` style) under `xvfb-run -a`; side-by-side frame vs mockup in the report | ☐ |
| 8 | the CLI: `hrot-terrain-osm --inset NAME:S,W,N,E` (repeatable), `--coarse-cell` | CE-5517 (part 3) | `CliTests` rows | ☐ |
| 9 | ⭐ THE WALK — the editor in a hidden window, driven like a tutorial (§3 ③) on §4's area: open the wizard from its menu, drag the coarse area, Add inset ×2, provoke and fix a too-close red, Next → Options → Preview → Import; the new terrain opens in a New Scenario | all | the walk script exits 0; frames captured at each step (scratchpad, ⛔ not git); the imported set passes `InputSetChecks` | ☐ |
| 10 | the feature scenario `osm-two-insets-drive` on the walked terrain (a vehicle from one inset to the other along an outer road) + the calibration rail (CE-5518 part 2, three small sizes) | CE-5516, CE-5518 | `scripts/scenario-regression.sh osm-two-insets-drive`; calibration within ±30 % | ☐ |
| 11 | fold the as-built into §15; tick the tracker rows; `--smoke` once | all | SMOKE row (R-4443) | ☐ |

## 3. How it is tested — three layers

| layer | what | machinery |
|---|---|---|
| ① rails | rules, estimate, writer, model — offline, seconds | xUnit, the existing OSM fixtures (`Fx`, `FuncDem`, `TestRoads`) + §4's saved file |
| ② frames | the Area step drawn as the mockup | the UI frame rail harness (`UiFrameHarness`), `xvfb-run -a` |
| ③ ⭐ the walk | a person's clicks on the REAL editor | the tutorials' machinery: `POST /ui/input` (drag / click / keys, DESIGN_Simulated_User_Input §9, `drag` §12) and `POST /ui/imgui/activate|type` (§7.2), read back by `GET` routes and frame captures; a script `scripts/walk-osm-coarse-insets.py` keeps it repeatable |

⚠ Overpass is unreachable from the cloud VM (measured `2026-12-28`: the proxy closes the tunnel; `TheWizardRunsLiveTests` records the same). ⇒ the walk's
editor reads §4's OSM from a FILE (`FileOsmSource`, which already exists) through an editor setting for tests; the DEM (Copernicus S3) and netconvert are live.

## 4. The small test area

A real place, a few km, two villages ~2 km apart with a road between them — downloaded ONCE from the OSM main API (`/api/0.6/map`, which IS reachable) and
committed beside the plan's fixtures (≤ 2 MB). The coarse area ~4 × 4 km at 20 m; each inset ~0.6 × 0.6 km at 1 m ⇒ the import in about a minute
(§15.5: 2 × 0.64 km² ⇒ ~20 s fine bake). The exact box goes here when step 0 picks it.

## 5. Log *(newest first — one line per landed step)*

- `2026-12-28` plan written.
