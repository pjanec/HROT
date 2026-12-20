<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: whole file
related-designs:
  - ../RESUME_Backend_Underground_Stage_B.md — the handoff this reports on
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §3.1 (the tunnel), §6.1 (the side dugout), §6.2 (the underground post), all AS BUILT
  - ../../designs/underground/PLAN_Buried_And_Moving_Buildings.md — stage B's tasks and scenarios
-->
# STATUS — backend, underground stage B (branch `backend-underground`, merged into `backend` at `810cbffb3e`, `2026-12-20`)

**B1 reviewed, B2 and B3 built; B4 (the scenarios) in progress.** Two defects found and fixed on the way: **CE-3703** (a tunnel bend pinched its
passage) and **CE-3704** (the side dugout's route existed only at one ground height — the headroom over a step down must be measured from the step a
man comes from).

| task | rails (feature suite) | red-proofs (compiling mutation) |
|---|---|---|
| CE-3601 B1 — REVIEW | the diff matches design §3.1; ⚠ the row's "7 rails / 7 mutations" were 5 `[Fact]`s; ⚠ no record that `ug-tunnel-under-river` was run red-first (rail ④ red-proves the `-open` ends). Scenario passes (39 s) | — |
| CE-3703 (B1 bend) | `TunnelTests.CE3703_*`: 90° and 30° bends route round the corner, the outer corner is passage; a turn > 90° at one point is refused | mitre off ⇒ both bends red · the turn check off ⇒ the refusal red |
| CE-3602 B2 | `TerrainWorldMergeTests.CE3602_*` (the retargeted CE-3590 rails): the heights, the CE-3704 headroom rule along the chain, the lintel and the ground over it untouched, `log-earth`, the room survey's room + doorway; the route on a ladder of 6 ground heights | headroom from each box's own floor (the WIP build) ⇒ the heights rail red |
| CE-3704 (B2) | as above — the ladder found it: the WIP route existed at 2.0 m and not at 1.45 / 2.05 / 2.1 / 2.15 / 2.3 | — (the WIP itself was the red) |
| CE-3603 B3 | `UndergroundPostTests`: both storeys and the hut are rooms; the route from the hut's door down both storeys on a ladder of 5 ground heights × 2 variants; no sunken ring; the post itself still refused under 0.5 m of earth | waiver off ⇒ every post rail refused · hut roof off ⇒ the rooms rail · hut door 0.4 m ⇒ all 10 routes |

**Measured on the way to CE-3704** (so nobody repeats it): the collision soup was right; a plain 0.35 m step climbs at every height; passage width
(1.0 … 3.0), step length (0.5 … 1.5) and a level first box changed nothing. The navmesh joins two floors only with 1.8 m from the HIGHER floor to the
LOWER roof; the first step (−1.85) under the doorway's roof left 1.85 m nominal, 1.6–1.8 m after voxel rounding.

## Gates

| gate | result |
|---|---|
| `dotnet build FDP/Toolkits/Fdp.Toolkits.Tests --no-restore` | ✅ 0 errors |
| touched classes, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`: `TunnelTests`, `UndergroundPostTests`, `TerrainWorldMergeTests` CE359x / CE3602, `TemplatePlacementTests` (CE-3700 holds the new template to 2.1 m), CE3700 / CE3701 | ✅ 55 / 55 |
| the whole `Fdp.Toolkits.Tests` Terrain namespace | ✅ 804 / 804 before CE-3705; after it the touched classes 106 / 106 (`MineTriggerTests` zero-alloc red once under the parallel scenario load, 16 / 16 alone) |
| CE-3705 red-proof | the old 0.5 m lattice ⇒ 3 of 4 off-origin dugouts red, the origin one green (how the origin rails missed it) |
| editor picks `TerrainAuthoringPickerTests` | ✅ 21 / 21 |
| ⭐ scenarios after every fix, `artifacts/scenario-regression/stageB-3` | ✅ `front-side-dugout` (12 s) · ✅ `ug-dugout-hidden` · ✅ `ug-dugout-doorway-fire` (exposed 0.25 s, hit 1.35 s) · ✅ `ug-fpv-into-dugout` (16.5 s — ⚠ the row proves he is hurt, not that the drone came IN by the doorway) · ✅ `ug-tunnel-under-river` (39 s) · ✅ `ug-earth-rules` · ✅ `front-bunker` · ✅ `front-trench-move` · ❌ `ug-underground-post`: F1 ✅ (the lower room at 11.25 s) but R1 ❌ — Red Observer on the hill "sees" him at 10.25 s, in the lower storey under the earth (the cue is the AI's own `SightNow.Sees`) — under investigation, not loosened |
| scenarios on the WIP tree (before the fixes), `artifacts/scenario-regression/stageB-1` | `ug-tunnel-under-river` ✅ · `ug-earth-rules` ✅ · `front-bunker` ✅ · `front-trench-move` ✅ · `front-side-dugout` ❌ (CE-3704) |

**Ids allocated:** CE-3703 (tunnel bend), CE-3704 (dugout headroom), CE-3705 (thin buried footprints lost their volume), CE-3706 (OPEN: side dugout on a grid-diagonal trench has no route). No rulings.
**Design updated:** §3.1 (bends mitred), §6.1 (the side dugout as built; §6's heights superseded), §6.2 (the underground post, new); PLAN §2 B2 ①.
**Cross-lane edits (ui):** `TerrainPicks.cs` — the Side dugout pick's text; new picks Tunnel, Vehicle tunnel, Underground post (+ zigzag);
`TerrainBirth.cs` — their names; `TerrainAuthoringPickerTests` — the earthworks list.
**Note to unreal-ig:** `NOTE_Backend_To_UnrealIg_Underground_Stage_B.md`.

## `ug-underground-post` R1 — the trace so far (`2026-12-20`)

| run | what changed | result |
|---|---|---|
| stageB-3 | observer under `Order.Attack` | F1 ✅ 11.25 s · R1 ❌ 10.25 s |
| stageB-4/5 | observer no order + a control man in the open | F1 ✅ · control seen 0.25 s · R1 ❌ 10 s · ⭐ the observer LEFT the hill at 5 s (he walks toward the hut) |
| stageB-6 | observer `Order.Defend` the hilltop (3 m) | the same — he still leaves at 5 s |
| stageB-7 | no control man (nothing to provoke him) | ⛔ R1 ❌ at **6.25 s while he is still on the hill** (he leaves at 11.25 s) · F1 ❌ the walker never reaches the room |

📐 **Geometry is NOT the leak:** `UndergroundPostTests.CE3603_FromTheHill_*` (new) — from the hilltop eye, 0 of >500 body points inside the post, shaft
and hut are visible (`SegmentBlocked`), a man in the open is; the same sweep on the real city-battle terrain: 0 seen.
⇒ **Open:** what the live visual sensor sees at 6.25 s and why the walker stops — the rail passes no door states (the post's doors are all OPEN), and
the live eye / body points / the walker's actual position are not observed. Next step: one live run over the debug HTTP API reading both men's
positions and the observer's `ActiveSensorTracks` per second (`docs/RUNBOOK_Cluster_Debugging_Over_Http.md`).

## CE-3708 — the scenario building record unreal-ig asked for (CE-11130) — BUILT `2026-12-20`

| | |
|---|---|
| what | `BuildingRecords` (the one walker: panels in damage rank + material + openings, the building's floors and stairs) · `BuildingPanelDump` writes it · `ScenarioTerrain.BuildingsOf(merged)` · design §8.1 |
| rails | `BuildingPanelDumpTests.CE3708_*` ×4, red-proved: material not written ⇒ the dump rail; tunnel end walls always ⇒ the tunnel rail; the room's door removed ⇒ the dugout rail; the shaft's stair removed ⇒ the post rail; the walkables filter broken ⇒ 3 rails |
| gates | `Fdp.Toolkits.Tests` Terrain namespace ✅ 814 / 814 · `Hrot.Tools.IgExport.Tests` ✅ 10 / 10 (the city-battle `panels.json` golden updated: stripping the two new fields gives the old hash `4c8c0d40…` back — purely additive) |
| note | `NOTE_Backend_To_UiIntegration_Scenario_Buildings_Records.md` |

## `ug-underground-post` — the live trace (`2026-12-20`, CE-3707) — DONE: three causes, none of them the post

Editor headless (`HROT_DEBUG_API_PORT`), `/scenario/load/edit` → `/preview/enter {startPaused}` → `/sim/run-to` every 0.25–0.5 s, reading both men,
the observer's `ActiveSensorTracks`, the walker's brain journal and `GET /perception/los`.

| finding | evidence | row |
|---|---|---|
| the move order drops the target's HEIGHT: from the hut he walks out of the door toward the ground over the room | journal "move action 1 to (628, 60)"; outside at 4.75 s with threading OFF and no contact | **CE-3710** (owner behaviors) |
| ~~with parallel simulation ON, the walker saw the observer through the hut's wall~~ ⛔ REFUTED: the first trace read state while `run-to` was still running; awaited, he is OUT of the door at 1.00 s and is seen / sees from there, rightly | re-trace with `simTime` awaited each step | **CE-3711** (refuted; a snapshot == live rail kept) |
| at (640, 60) a 24 m tile seam cut the shaft's stair | probe gap at the seam, soup clean; a shipped `house-2f` stair fails at 1 of 25 seam offsets | **CE-3709** |
| the `near` cue is 2-D, so F1 passed for a man on the surface | `ScenarioVerification.cs:1169` | **CE-3712** — F1b (end height) added |
| a 1.0 m stair failed at (33.55, 41.2) off any seam; 1.2 m routes | the route rail's position ladder | fixed: `PostStairWidth` 1.2, entrance 2.7 m clear |

⇒ ~~`ug-underground-post` stays RED on purpose until CE-3710 (behaviors) is fixed; the post is now at (630, 60), off the seam.~~ ⭐ SUPERSEDED — green after CE-3710 + CE-3714, below.

## CE-3710 — an order's move keeps its height — FIXED `2026-12-20` (user: "fix it here"; behaviors' code, cross-lane)

| | |
|---|---|
| what | `PersonMove` / `PlatformMove` → `CgfNodes.OrderMoveParams` (x, y, z) → `Action_WriteOrderMoveToChannel`; `CgfNodes.OrderDestination`: a given z ⇒ the surface at (x, y) nearest it (`IWorldQuery.SurfaceZ`), a real 3-D point; z = 0 ⇒ the 2-D flag as before. One shared channel write; the blueprint MoveTo node unchanged |
| why not a real 3-D point as given | 📐 a producer survey (18 producers): nearly every operator pick writes z = 0 for "not given" (→ CE-3713), and the planner snaps only ±4 m vertically — a squad slot carrying the member's own z on a slope could miss; the surface nearest the order's z answers both |
| rails | `OrderMoveHeightTests` ×5 (`Hrot.SimHost.Tests`), red-proved: z dropped in the resolver ⇒ the resolver rail; the old always-2-D rule ⇒ the 3 destination / issue rails |
| gates | `Hrot.SimHost.Tests` order-move + MoveTo road use + embark + vehicle SOP + squad manoeuvres ✅ 515 / 515 (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) · reflection suites and the scenarios: see the commit |
| design | `DESIGN_World_Query_Seam.md` §5c (as built, prior sentence superseded) |

## ⭐ Scenarios after CE-3710 + CE-3714 — `artifacts/scenario-regression/stageB-10` (`2026-12-20`, branch `backend` at `3d2ad96fdb`)

| scenario | verdict |
|---|---|
| `ug-underground-post` | ✅ F1 the lower west room at 7.25 s · ✅ F1b below −2.5 m at the end · ✅ F3 the observer holds the hill · ✅ R1 never exposed |
| `front-side-dugout` | ✅ the room at 12 s · ✅ never on the ground above |
| `ug-tunnel-under-river` | ✅ far exit at 39 s · ✅ never over the top |
| `front-bunker` | ✅ 12 s · ✅ |
| `front-trench-move` | ✅ all five rows |
| `ug-earth-rules` | ✅ F1 · ✅ F2 (1.5 s) |
| `ug-dugout-hidden` | ✅ F1 · ✅ R1 · ✅ R2 |
| `ug-dugout-doorway-fire` | ✅ exposed 0.25 s · ✅ hit 1.35 s |
| `ug-fpv-into-dugout` *(`stageB-11`)* | ✅ hurt at 16.5 s |

⇒ the post's route from the hut down the shaft was CE-3714 (zero-area ground slivers), the walker leaving by the door was CE-3710; with both, the
post scenario passes as written — no row loosened.

## The one Editor red — PRE-EXISTING, not stage B (`2026-12-20`)

`ABehaviourAdvertisesItsRealParametersTests.CE2134_TheFormerContractsAreDeclaredOnTheirBehaviours` — *"not declared: Ambush, ConvoyEscort,
InfantryCombat"* — fails identically at the base `8e09e43f3f` (clean worktree, fresh build, 0 errors: 1 failed / 25 passed). ⇒ not caused by
CE-3710's `CgfNodes` / `ClassOrderBehaviors` change; it belongs to the behaviors lane's CE-2134 (behaviours declaring their former contracts).
