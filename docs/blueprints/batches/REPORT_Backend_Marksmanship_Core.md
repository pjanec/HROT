<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §14 B-1 · §15 B-2 · §16 B-3 · §17 B-4 (each with its AS BUILT)
  - ../../designs/devices/DESIGN_Simulated_Devices.md — §3v-B B-5 (SD-S8) with its AS BUILT
-->
# REPORT backend → coordinator: MARKSMANSHIP, the simulation core (CE-4801 · CE-4798 · CE-4799 · CE-4802 · CE-4786)

Reply to [HANDOFF_Coordinator_To_Backend_Marksmanship_Core.md](HANDOFF_Coordinator_To_Backend_Marksmanship_Core.md) (dispatched at `85ba2f638e`; coordinator merged at
`b6b5d42d4` at the start, then `2598c6854`). Lane `backend`. Designed by the lane, built by the standing Sonnet worker, every diff reviewed.

## 1. The items

| item | state | commit | design (as built) |
|---|---|---|---|
| **B-1** CE-4801 the test aim | ✅ | `42f4b3602` | marksmanship §14 |
| **B-2** CE-4798 the scoring face | ✅ | `6edf766f1` | §15 |
| **B-3** CE-4799 the `AimedShot` record | ✅ — **H-1 sent**: [NOTE](NOTE_Backend_To_Coordinator_And_UI_Marksmanship_H1.md) | `d0a2aa86a` | §16 |
| **B-4** CE-4802 pop-up targets | ✅ — `mk-field-fire` ⏳ waits for H-2 (CE-4803) | `5d7233e05` | §17 |
| **B-5** CE-4786 SD-S8 sight / cockpit view sources | ✅ — unblocks CE-4751 | `c15ad33b7` | devices §3v-B (+ mockup panels 33–37) |
| fix | CE2138 type list (625, 626, 2017 from training §22) | `0b6bdd84b` | — |

## 2. Gates *(rule 8 — every row from the worker's run, reviewed; `--no-build` after building the TEST project)*

| # | gate | result |
|---|---|---|
| G-1 | `scripts/scenario-regression.sh mk-sway` (+ 1/4/8 threads, + `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) | ✅ PASS, GOLDEN same |
| G-2 | `mk-face-zones` (30 rounds, 6 faces) — same three ways | ✅ PASS, GOLDEN same |
| G-3 | `bw-archery-contest` | ✅ GOLDEN same (no arrow's ring moved) |
| G-4 | `mk-shot-record` + `mk-shot-record-review` — same three ways | ✅ PASS; review "return exact" |
| G-5 | `mk-popup` + `mk-popup-review` — same three ways | ✅ PASS |
| G-6 | `dv-rifle-sight-view` · `dv-sight-device-view` · `dv-cockpit-view` — `stepped-hash.py --verify` 1/4/8 under the parallel env | ✅ PASS, STATE EQUAL |
| G-7 | `dv-rifle-crosshair` and the 29 device-HUD scenarios | ✅ unmoved, except `dv-lock-lost` — ⚠ red AT BASE `a71aa6c81` (CE-3508) |
| G-8 | AI sweep: 10 scenarios with AI fire, serial, at `d0a2aa86a` vs after B-4 (`IsHidden` gained a case) | ✅ identical verdicts and golden statuses |
| G-9 | rails: Toolkits (TargetScoring, AimedShotSystem, TargetMechanismSystem, HitResolution, Perception) 346/346 · Editor (ScenarioChecks, CombatReport) 78/78 · Presentation (PossessionStation + FighterHud) 107/107, SightHudProjector 6/6, SightHudFrameRail ✅ · Player Hud 89/89 · HeldItems 10/10 | ✅ |
| G-10 | red-proofs, one compiling mutation each | ✅ B-1 (the right vector) · B-2 (the edge rule) · B-3 (the 3° rule) · B-4 (the hide rule) · B-5 (the source rule) |
| G-11 | `python3 scripts/tracker-counts.py --check` | ✅ |

**Reds proven pre-existing** (at the named base, a clean worktree): `dv-lock-lost` (`a71aa6c81`) · 18 `Hrot.Presentation.Tests` (source-scan, font, golden-menu and frame rails in untouched files) · `S0ComponentTypesRailTests` ×2 (`0b4b01dd1`) · `UrbanCombatCatalogRails.CreateTkb_StillCarriesTheNedCatalogueContent` (its 27 is stale; now 17 vs 33) · `EveryFixtureComponentId_IsUnique` (two fixtures at 501) · `PersonHandsTests.CE3248`. ⚠ Not checked at base: `BlockOperationsTests.T3` (ScenarioEditor, untouched files); `OneWindowPerProcessTests.CE1039` passes alone (order-flaky).

## 3. Ids
Components **9 `AimHistory` · 10 `ScoringTarget` · 11 `AimedShot` · 12 `TargetMechanism`** · TKB **2023–2027** (round 10-ring, full / half silhouette, head, no-shoot) · tracker **CE-3514** (`dv-rifle-window` flaky AT BASE).

## 4. Findings and open points
| | |
|---|---|
| ⏸ **for the user** | `AimHistory` is RECORDED (T-32 said not): without it a review's return differs for a second of traces. Lean: keep (§16) |
| H-2 note | a pop-up's `Rise[i]` counts from the mechanism's FIRST TICK — the course writes its schedule relative to when it writes it (§17) |
| CE-3514 | `dv-rifle-window` (windowed) fails 4 of 6 at base — the windowed path became wall-clock sensitive again since the rifle report |
| B-5 | `FpsZoom.PlatformOf` slot 0 now follows the man's PRIMARY weapon (a §22 trainee sights his carried weapon); the projectors run on every host (R4-4 not possible) |
