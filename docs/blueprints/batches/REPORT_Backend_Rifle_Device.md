<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file — §1 the slices, §2 the gate table, §3 reds proven pre-existing, §4 ids, §5 findings
stale-below: none
related-designs:
  - docs/designs/devices/DESIGN_Simulated_Devices.md — §3.13g-B1 (R-1 as built), §3.13g-B2 (R-2), §3.13g-B3 (R-3)
  - docs/designs/training/DESIGN_Training_Stations_And_Equipment.md — E-3 (the rifle's TKB id), TST-13 (the magazine read)
-->
# REPORT backend → coordinator: the RIFLE DEVICE, R-1 · R-2 · R-3 (CE-4783 … CE-4785)

Reply to [`HANDOFF_Coordinator_To_Backend_Rifle_Device.md`](HANDOFF_Coordinator_To_Backend_Rifle_Device.md) (dispatched at `d9587f2956`; coordinator merged at
`6add67bd2` and again for the TI-1 note). Lane `backend`.

## 1. The slices

| slice | state | commits | the as-built |
|---|---|---|---|
| **R-1** CE-4783 | ✅ DONE | `ab3b44daf` · `650fb222b` · `0b3060499` · `35dbf14ed` | devices §3.13g-B1 |
| **R-2** CE-4784 | ✅ DONE (G-12: AI rounds unmoved) | `1aa5f4a3a` · `79f125ccb` · `87c7e5f9d` | §3.13g-B2 |
| **R-3** CE-4785 / CE-4738 | ✅ DONE (G-13) | `c091a4745` + the scenario fix | §3.13g-B3 |

## 2. The gate table *(rule 8 — the report substitutes for the run)*

| # | gate (verbatim) | `--no-build` | result | delta vs base |
|---|---|---|---|---|
| G-1 | `scripts/scenario-regression.sh dv-rifle-crosshair` | built first | ✅ PASS 14/14 (incl. R-2's 300 m face) | new |
| G-2 | `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1 scripts/scenario-regression.sh dv-rifle-crosshair` | built first | ✅ PASS (R-1 rows; the first run THREW on two undeclared reads — fixed, §5) | new |
| G-3 | golden at 1 / 4 / 8 threads: `HROT_SIM_THREADS=1 … --verify-capture`, then `HROT_PARALLEL_SIM=1 HROT_SIM_THREADS=4` / `=8 … --verify dv-rifle-crosshair` | yes | ✅ GOLDEN same ×2 | ⚠ **in place of `stepped-hash.py --threads 1,4,8`**: that script needs ≥ 6 networked entities (the scenario has 4) and never applies the possess / press rows, so it would hash an idle rifle |
| G-4 | `scripts/scenario-regression.sh dv-rifle-window` (windowed, the real UI) | yes | ✅ PASS 3/3 after the encoder fix (§5); before it: 1 of 4 | new |
| G-5 | `dotnet test Hrot.SimHost.Tests --filter RifleDeviceTests` (± the parallel env) | yes | ✅ 7/7 both ways | new |
| G-6 | `dotnet test Hrot.Player.Tests --filter RifleHudGizmoTests` | yes | ✅ 7/7 (0 B per frame, cs-CZ) | new |
| G-7 | `xvfb-run -a dotnet test Hrot.Presentation.Tests --filter RifleHudFrameRail\|PossessionStationTests` | yes | ✅ 1/1 + 96/96; the side-by-side with the mockup was sent (title "RIFLE" without the weapon name; the banner is the station's) | new |
| G-8 | `dotnet test Fdp.Toolkits.Tests --filter PointMass\|BallisticsSystemTests\|FireProcessingSystemTests\|DeviceOperatorTests` | yes | ✅ 113/113 | new rails |
| G-9 | `dotnet test Hrot.Editor.Tests --filter ScenarioChecksTests` | yes | ✅ 64/64 (the `ui` `button` row) | +1 kind |
| G-10 | the device suites after the encoder change: SimHost `Device\|Rifle\|Cabin\|Designator\|Drone` · Presentation `Possession\|Device\|HudFrameRail` (xvfb) | yes | ✅ 107/107 · 120/120 | unchanged |
| G-11 | red-proofs, one compiling mutation each | rebuilt per mutant | ✅ every one red: the 8 R-1 rails; the encoder tap; R-2 ×3 (the flight branch, the muscle's flag, the drag term); R-3 (the reload call) | — |
| G-12 | **AI rounds unmoved**: `JOBS=3 scripts/scenario-regression.sh <the 165 scenarios with a shot cue>` at `fb5aeeaa9` (before R-2, its own worktree + build) and at R-2 (the R-2 runner binary), same machine; per scenario: verdict, golden status, golden-diff text, verdict times | yes | ✅ **every outcome equal** — 152 identical at once; ⚠ 7 R-2 FAILs were a startup crash (`IOException` on `assets/terrain/.Stechovice.import.lock` — two shards importing one terrain) and 2 baseline FAILs the same: re-run SERIALLY on both trees ⇒ all equal; `stechovice-battle` differs run to run ON THE BASELINE ALONE (6 verdicts between two base runs) ⇒ noise; `cc-battalion-collapse` (no golden: `"golden": false`) showed "Red fires on Blue" 33.27 s vs 27.58 s twice each ⇒ re-run with goldens switched on: **byte-identical** (46 snapshots, 420 shots, blasts, verdicts, times) ⇒ the CE-4794 run-to-run class, not R-2 | same as base |
| G-13 | `scripts/scenario-regression.sh tr-device-magazine` (live), and under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` | built (restored first) | ✅ 10/10 both ways (⚠ first run: one shot row red — a `shot` cue's `by` resolves NAMES only, not `trainee:<row>`; the row now takes the scenario's only shooter, and its `never` twin is no longer vacuous) | new |
| G-14 | `python3 scripts/tracker-counts.py --check` | — | ✅ OK | — |

**Goldens moved (diff shape):** `dv-rifle-crosshair` (re-captured: + Target 300 and the far shot) · `dv-rifle-window` (new) · the coordinator's four TI-1 goldens
(`dv-sight-procedure`, `dv-steer-in-flight`, `dv-steer-manual`, `dv-steer-view-toggle`: `firedAt` + 1/60 s and 1-ulp positions with their hashes, nothing else —
[NOTE](NOTE_Backend_To_Coordinator_TI1_Four_Goldens_Done.md)). The working tree was clean after every suite run.

## 3. Reds proven PRE-EXISTING at base `6add67bd2` (a clean worktree, same machine)

`EveryFixtureComponentId_IsUnique` (two Fdp.Core fixtures share 501) · `PersonHandsTests.CE3248` · `UrbanCombatCatalogRails.CreateTkb_StillCarriesTheNedCatalogueContent`
(17 vs 27) · `VehicleBodyParityTests.CE3211` (Floating Bridge Engineer: drawn FloatingBridge, sim WheeledUtility) · the ClusterRunner classify rail ·
the 8 editor reds (`CE1446B2`, `E2_ATerrainWithNoSource…`, `NoNewInlineNetworkIdLookupAppears`, `CE1412`, `ResolvedSet_ProducesTheSame…`, `CE1430`,
`TheOneSpawnAdapterConstruction…`, `H5_ARifleman_IsOffered44Tasks…`). ⚠ The three `EpisodeLoadClusterOpHandlerTests` reds were NOT pre-existing in isolation — an
id collision by test order (§5), fixed.

## 4. Ids

Tracker: none new (the handoff's CE-4783 … CE-4785). Component: `WeaponDeviceAim` = **108**. TKB: rifle device **649**. Test fixtures moved: SimHost
`EpisodeTagForTest` 497 → 508, Toolkits `NoSaveVelocity` 293 → 8.

## 5. Findings (each folded into its design)

| finding | fixed / folded |
|---|---|
| ⭐ the ONE device encoder LOST a tap whose down and up fell between two flushes (`dv-rifle-window` 3 of 4) | `DeviceInputEncoder.Hold` counts the down edge; rail `DeviceOperatorTests.SDS7_ATapBetweenTwoFlushes_…`; §3.13g-B1 |
| the read check caught two undeclared brain reads (`PossessedBy` of the device; `TryWorld`'s carrier reads in the steadiness) | `BrainReads` + own-component rotation; §3.13g-B1 |
| three component-id collisions by test order: `WeaponDeviceAim` first at 280 (a SimHost fixture's), `RadarEmission` 497 vs a SimHost fixture, `DriveControl` 293 vs a Toolkits fixture | ids moved (§4) |
| the soldier's rifle is 800 m/s, not the reference ammo's 930: 0.66 m low at 300 m | the scenario judges ring 0 below the face; §3.13g-B2 |
| ⚠ `1aa5f4a3a` was committed while a red-proof held `PointMass.cs` mutated | repaired in `79f125ccb`; mutation targets are kept out of commits while a red-proof runs |
| ⚠ a `shot` / `never shot` cue's `by` resolves unit NAMES only — a `trainee:<row>` reference matches nothing, so a `never` row with it passes VACUOUSLY (grammar gap, ui lane's `ScenarioChecks`; not fixed here) | §3.13g-B3 |
| R-3 leaves W-5's "automatic reload OFF with magazine sensing" and the HUD's MAG chip (needs its mockup first) | §3.13g-B3 B3-4 |
