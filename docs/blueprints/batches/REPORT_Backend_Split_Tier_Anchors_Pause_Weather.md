<!--STATUS
state: LIVE
updated: 2026-12-04
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Split_Tier_Anchors_Pause_Weather.md — the handoff this answers (dispatched at 3d9d52e763)
  - ../../DESIGN_Scenario_Regression.md — §11.6 (E-2 / E-3 as built, the two clocks, the split measured)
  - ../../DESIGN_Scenario_Rules.md — SR-71 (E-1 as built)
  - ../../designs/weather/DESIGN_Weather_And_Time.md — C-3 (E-1 as built)
  - ../../designs/devices/DESIGN_Simulated_Devices.md — §3.8 / LS-14 (CE-3538: the laser's wire the design assumes)
-->
# REPORT backend → coordinator: the split tier — header weather, pause on a live split, the 48 fixed-time scenarios (E-1, E-2, E-3) — DONE

Scope frozen at `3d9d52e763`. Merged `coordinator@35fecc48c0` + `behaviors@523b8457a2` at the start (`origin/behaviors` is an ancestor at the end too).
Built in `0742b514ef` (E-1 + E-2 code and rails, E-1 design folds), `4190210602` (E-3 anchoring, generator, 48 scenarios, dt-* clean-up),
`fb3190df4c` (43 goldens), `b9793e185c` (§11.6), `fba44e2b4e` (the two clocks: mk-popup pair), tracker `2de396bf9c` / `17db40858e` / `5585c75a25` and this commit.
**Ids allocated: `CE-3538` – `CE-3545`** (backend block; next free `CE-3546`).

| # | item | outcome |
|---|---|---|
| E-1 | CE-3537 header weather with no clock | ✅ **Product fix.** `ScenarioWorldSection.InjectEntity` gives the World Environment the C-3 default clock when `Header.World` has none, so `WeatherField.GlobalOf` reads its weather. Rails `ScenarioWorldSectionTests.CE3537_*` (the injected JSON) and `WeatherRegionsDemoTests.CE3537_*` (the shipped `ua-weather-regions` through the production serializer: the clock is the default and `WindAt` is the authored 6 m/s). The generator's `windy()` workaround is gone; dt-pos-wind and dt-atti-wind pass, goldens *same* |
| E-2 | CE-3536 `do: pause` on a live split | ✅ **The live driver pauses the CLUSTER.** `LiveVerifyDriver` asks the node's one pause path (`DebugApiService.Pause` → `PauseTimeIntent`, as ⏸ and `/sim/pause`) when a pause begins. It counts paused frames only after the brain's sim time has stood 3 frames (the pause lands on the barrier a few frames late; `ScenarioVerification.PauseHeld`), spends them with `HoldStep`, and resumes only a pause it made: a user's pause outlives the run. **dv-drone-paused 9/9 unloaded and 9/9 loaded** (was 6/9). No fallback to editor-only rows was needed |
| E-3 | the 48 fixed-time scenarios | ✅ **Anchored on the possession, in the generator.** `scripts/scenario_anchoring.py` `anchor_on_possession`: the anchor `is operated` (the man's `PossessedBy.Mode != None`), the first row after the possess at `is operated+0.25`, later fixed times kept at their spacing, `runFor` + 1 s. `gen-devices-scenarios.py` applies it at write time to a deep copy (the twins dv-paused-operation / dv-replay-hud and dv-retarget-in-flight / dv-nolink-fixed share one list; anchoring it in place left the second twin with no anchor, which the first editor run caught). ⚠ **The 8 mk-* have no generator:** `gen-marksmanship-scenarios.py` writes other mk-* (mk-measures, mk-grouping-25, mk-kd-100, the courses), not these, so their JSON was transformed once by the same function. ⭐ **Two clocks:** a row that meets the WORLD's own schedule stays on sim time. mk-popup / -review anchor only their set-up rows (`until=3.0`); anchoring their exposure windows moved them off the target's schedule (measured on the loaded split) |
| finding | CE-3538 | 🐞 **A laser device never gets its spot on a split.** The design says `LaserPointing` is replicated (§2c, LS-14); no translator names `LaserPointing` or `LaserSpot`. The rangefinder / designator logic runs on the brain, `LaserSpotSystem` on the muscle. Red at the pre-E-3 checks unloaded (`dv-range-targets` 0/9). 10 scenarios |
| finding | CE-3539 – CE-3543 | 🐞 Five split reds, unloaded, the same rows at the pre-E-3 checks: RWS 600 m range and burst · a steered missile after a cluster pause (testable only since E-2) · a null `figureRange` · an off-face round zoned · a 2.5 mm phase-1 bias |
| finding | CE-3544 | 🐞 Under one busy loop per core, 13 scenarios lose timing-sensitive rows **at the pre-E-3 checks too**: rows that wait on a fixed time or window where they could wait on the state they judge |
| finding | CE-3545 | 🐞 **A live verify run stalls once a review starts on the split.** mk-gizmo-visibility stops at rel 28.5 of 51 unloaded (29.1 loaded), right after its `watch replay` row: the driver's clock is the live sim time, which stands in a review. Not a load limit |
| known | CE-3508 | dv-lock-lost red in the editor at base already (the missile never loses the truck behind cover) — unchanged |

## Gates (rule 8)

| gate | command | `--no-build` | result |
|---|---|---|---|
| E-1 rails | `dotnet test FDP/Toolkits/Fdp.Toolkits.Tests --filter ScenarioWorldSectionTests` · `Hrot.SimHost.Tests --filter FullyQualifiedName~Weather` | after building each TEST project | 15 / 0 / 0 · 3 / 0 / 0. Red-proved: the clock add disabled ⇒ both `CE3537_*` red; restored and touched ⇒ green |
| E-2 rails | `Hrot.Editor.Tests --filter LiveVerifyDriverTests\|ScenarioChecksTests` | same | 97 / 0 / 0. Red-proved: `HoldThePause` skipped ⇒ `ADoPause_PausesTheCluster…` red; restored ⇒ green |
| hot path | `LiveVerifyDriver.Tick` | — | no allocation added per frame (fields and a const; the pause path is called once per pause) |
| editor, the 50 | `scripts/scenario-regression.sh` the 40 dv-* + 8 mk-* + dt-pos-wind + dt-atti-wind + dv-drone-paused (runner built once) | runner built by the script | **49 of 50 pass** + mk-gizmo-visibility windowed pass. dv-lock-lost red identically at its pre-E-3 checks (CE-3508). Twins re-run after the deep-copy fix: pass |
| goldens | `--verify … --verify-capture` | prebuilt runner | 43 of 43 PASS, captured. Shape: 43 files +10556 −1125 — each gains `times."is operated"` 0.75 and 60 steps (one or more whole snapshots appended: the bulk of the insertions); hashes move where a press moved (the anchor lands at 0.75 s, old rows sat at 1.0–1.5 s). mk-popup re-captured after the two-clocks fix (+7 −272: `runFor` back to 17.5). dt-*, dv-drone-paused: *same*. mk-engage-record, the two review twins: no golden |
| generator idempotent | `python3 scripts/gen-devices-scenarios.py` twice | — | the second run changes nothing (checksums equal); after `until=` too |
| split, dv-drone-paused | `cluster-verify-split.py dv-drone-paused` | prebuilt runner | **9/9 unloaded · 9/9 loaded** (one busy loop per core) |
| split, the 48, loaded | `cluster-verify-split.py <each>` under load | same | 20 of 49 runs pass. 29 reds: CE-3538 ×10, CE-3508 ×1, CE-3545 ×1 (mk-gizmo-visibility, unloaded too), and 17 classified below — CE-3544 (13 scenarios) and CE-3539–3543 (five; mk-face-zones is in both) |
| split, the reds classified | each non-laser red: loaded at `4190210602~1` (the pre-E-3 checks) and unloaded anchored; the unloaded reds also unloaded at `4190210602~1` | same | **No red is E-3's.** Every loaded red fails at the pre-E-3 checks too, except dv-retarget-in-flight (7/7 there; anchored 3/7 then 7/7: unstable). Unloaded anchored: all pass except CE-3539–3543, which fail the same rows unloaded at the pre-E-3 checks |
| split, mk-popup pair re-anchored | same | same | 18/18 + 18/18 unloaded; loaded 16/18 + 17/18 (pre-E-3: 15/18, 13/18); left: the struck / `DownReason` rows (CE-3544) |
| tracker | `python3 scripts/tracker-counts.py --check` | — | OK |
| tree | `git status` after every run | — | clean apart from the goldens and the probe swaps (restored by a trap) |

## What E-3 shows about the split

⭐ The anchor cures what it was built for: a press before the possession lands. The split's remaining reds are different: a component the design
assumes is on the wire and is not (CE-3538), five behaviours that differ between one world and two (CE-3539–3543), and, under load, rows that judge
a moment on a fixed clock (CE-3544). ⚠ **"Every one passes" is not met on the loaded split**; each red is named with its tracker row, as the handoff allows.
