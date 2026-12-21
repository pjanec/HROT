<!--STATUS
state: LIVE
updated: 2026-12-19 (resumed: B1 reviewed, B2 + B3 built, B4 scenarios written)
current-answer: the UPDATE box under the title, then batches/STATUS_Backend_Underground_Stage_B.md; §1 (start here) · §2 (what is on the branch and how far it got) · §3 (what remains, in order) · §5 (gates)
stale-below: nothing
related-designs:
  - ../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the design: §3 + §3.1 AS BUILT (the tunnel), §4 + §4.1 AS BUILT (stage A), §6 (the side dugout — its heights are CORRECTED below, not yet folded)
  - ../designs/underground/PLAN_Buried_And_Moving_Buildings.md — OWNS the tasks (§2 stage B), their success conditions and the six stage-B scenarios (§3)
  - RESUME_Backend_Underground_Stage_A.md — stage A's handoff (DONE); its §4 rules apply here unchanged
  - batches/STATUS_Backend_Underground_Stage_A.md — stage A's report (DONE)
-->
# RESUME — backend: underground stage B (tunnels, the side dugout, the underground post)

> ⭐ **`2026-12-20` — STAGE B DONE and on `backend`; the leftovers MOVED to the terrain lane** (user): CE-3706, CE-3709, CE-3712, CE-3713 → 📄 [RESUME_Terrain_Underground_Followups.md](RESUME_Terrain_Underground_Followups.md). UI leftovers filed as CE-3715 / CE-3716 (→ ui).

> ⭐⭐ **UPDATE `2026-12-19` (the resuming session) — read this first; §2–§5 below are the state it STARTED from.** B1 REVIEWED (sound; CE-3703 a
> bend pinched the passage — FIXED, mitred). B2 CE-3602 BUILT (CE-3704 found by the depth ladder and FIXED: headroom over a step down is measured from
> the step a man comes from; design §6.1). B3 CE-3603 BUILT (design §6.2; template `underground-post`, generated entrance, the cover rule's
> "rising out" waiver). B4 CE-3604: four new scenarios written (`ug-dugout-hidden`, `ug-dugout-doorway-fire`, `ug-fpv-into-dugout`,
> `ug-underground-post`); `ug-dugout-enter` is served by `front-side-dugout` (no duplicate). Gates, red-proofs and the scenario verdicts:
> [`batches/STATUS_Backend_Underground_Stage_B.md`](batches/STATUS_Backend_Underground_Stage_B.md). The "Covered call at 242" lead in §2 was the
> WIP's own `EarthLid` change (`BuildingLayout.cs:245`) — already done, reviewed, kept.

**RELEARN** first (read `docs/blueprints/RULINGS.md`; run `python3 scripts/design-digest.py` and `python3 scripts/rulings-check.py`).

**Written** `2026-12-19` on branch **`backend-underground`** by the session that built stage A. ⚠ **Why a resume:** the worker building stage B was
stopped mid-task by an API safeguard (a false positive is likely — the work is terrain geometry). Its work up to that point is committed here
**UNREVIEWED**. Treat every line of it as a draft to check, not as accepted work.

## 1. Start here

| | |
|---|---|
| what | stage B of the underground plan: the tunnel feature (B1), the side dugout rebuilt as a buried room (B2), an underground post with a surface stair hut (B3), the six stage-B feature scenarios (B4) |
| who chose it | the user, `2026-12-19`: *"Underground stage B"* — the plan's stages B–E were first marked for the other backend session; the user gave B to this branch |
| branch | ⭐ **`backend`** *(user, `2026-12-20`: "merge the changes into the backend branch and do not use the backend-underground anymore" — fast-forwarded `backend` to `810cbffb3e`)*. ⛔ `backend-underground` is RETIRED — no new commits there |
| ids | tasks are allocated: **CE-3601 … CE-3604**. ⭐ New findings: **CE-3703 … CE-3749** (CE-3700 … 3702 are used); rulings **R-3150 … R-3159**. Reserved for this branch so the two backend sessions cannot collide |
| consumers | ⚠ unreal-ig was told to merge this branch for buried rooms. **The last REVIEWED tip is `bbe9ab51be`** (stage A + CE-3700/3701/3702). Say so to anyone merging until stage B is reviewed |

## 2. What is on the branch, and how far it got

| commit | what | state |
|---|---|---|
| `bbe9ab51be` and before | stage A (CE-3593…3600) + CE-3700 (bunker door 2.1 m in a 2.2 m storey, `PassableHeadroom`) + CE-3701 (sound through earth) + CE-3702 (the paused clamp waits for the live overlay) | ✅ reviewed, green, pushed |
| `6f48aba4cf` | **B1 CE-3601 the tunnel** — `UndergroundFeatures.cs` (`FeatureExpander.Tunnel`), templates `tunnel-infantry` / `tunnel-vehicle` (+ `-open`, `-open-a`, `-open-b`), `TunnelTests` (5 facts), scenario `ug-tunnel-under-river`, design §3.1 AS BUILT, tracker row | ⚠ **UNREVIEWED.** Its tests pass (see §5). ⛔ Unknown: whether `ug-tunnel-under-river` was ever run red-first, or passes now — the run was killed by the stop |
| the WIP commit made with this file | **B2 CE-3602, in progress**: `FeatureKinds.cs` (−35 lines — the v1 side-dugout carve being removed), `UndergroundFeatures.cs` (+the side dugout as a buried room), `GroundPatches.cs`, `BuildingLayout.cs` (+13), `TerrainWorldMergeTests.cs` (the CE-3590 rails being retargeted), `front-side-dugout` scenario + checks edited | ⚠ **UNREVIEWED, UNFINISHED.** It builds (0 errors) and 30 tests pass (§5), but nobody has checked it against §3 below |

⚠ **One unverified line from the stopped worker:** its last output was *"Edit the Covered call at 242 to treat the earth lid as a cover."* It did not
say which file. It was produced after the safety check could run, so it is a **lead to measure, not an instruction**. (A plausible reading: the
overhead-cover test `Covered` should count the earth over a buried room as cover — check `OverheadCoverTest` / `EqsTerrainSight` and design §7.12
before touching anything.)

## 3. What remains, in order

| # | task | ⭐ decided (fold into the design as-built) | success conditions — plan §2 |
|---|---|---|---|
| 1 | **Review B1** (`6f48aba4cf`): read the diff against design §3 / §3.1; run `ug-tunnel-under-river` | the authoring form is as §3.1 records (a LINE `Ground` feature, template `tunnel-infantry` 1.2 × **2.1** / `tunnel-vehicle` **4.2** × 3.5 clear, ceiling 1.0 m under the lowest ground on the line, open ends by air or by the `-open*` suffix) | ① walls, floor, open ends ② trench-face end open, buried end closed ③ vehicle preset passes the Vehicle layer |
| 2 | **Finish B2 CE-3602** — the side dugout as a buried room | ⭐⭐ **the heights CORRECT design §6** (CE-3700: every passage needs `PassableHeadroom` 2.1 m, or the navmesh passes it only at lucky heights): **mouth floor natural −2.2** (0.7 m below the boards, two 0.35 m steps; unreal-ig's addendum asked for exactly this, commit `1e9c584f7c`) · **room floor −3.1, ceiling −1.0** (2.1 m headroom, 1.0 m of earth) · lintel stays −0.1 · `log-earth` walls · the editor pick stays "Side dugout" · the v1 carve is removed · the CE-3590 rails RETARGETED, never deleted. ⛔ §6's −1.9 mouth / −3.0 floor are SUPERSEDED — mark them so | ① the exact heights ② the ground over and around it untouched (sampled) ③ the room survey sees a room with a doorway |
| 3 | **B3 CE-3603** — the underground post | two storeys below the ground, inner walls with doors and a window between rooms, a stair hut on the surface (no pad, no sunken ring — D-4), and a zigzag-shaft variant; every storey and walk-through opening ≥ 2.1 m (`TemplatePlacementTests.CE3700_*` holds the shipped templates to it) | ① both storeys and the hut are rooms ② a path from the hut's door down both storeys ③ no sunken ring at the hut |
| 4 | **B4 CE-3604** — the six scenarios (plan §3), in `scenarios/demos/underground/` | `ug-dugout-enter`, `ug-dugout-hidden`, `ug-dugout-doorway-fire`, `ug-fpv-into-dugout`, `ug-tunnel-under-river` (exists), `ug-underground-post`. ⭐ A row that fails only because the brains lack a behaviour (ordering a man into a room or down a stair) is a **named dependency on behaviors** — file it (CE-3703+) and keep the row; ⛔ never bend it | stage B is DONE when all six pass |
| 5 | docs | design §3 / §6 as built; tracker CE-3601…3604; `batches/STATUS_Backend_Underground_Stage_B.md`; a short note to unreal-ig if what they receive changes (the side dugout's parts change shape; tunnels are new `Buried` parts — the part kind itself is unchanged) | |

## 4. Rules that bite here *(CLAUDE.md, the short form)*

- ⭐ **Scenario first**: each task's rows red before its build (R-4402). **Minimal scenarios only** — the user, `2026-12-18`: *"The concept needs to be
  checked on minimalistic scenarios. Do not waste the time."* ⛔ No `of-*` / platoon runs.
- ⭐ **Feature rails first**, into the feature's own suite (`TunnelTests`, `TerrainWorldMergeTests`, `GroundBinsEqualityTests`, `TemplatePlacementTests`, `SoundPathsTests`).
- ⭐ **Red-prove every new rail** with a compiling mutation; restore from a backup, `touch` the file, rebuild the TEST project (the fourth stale-binary trap).
- ⭐ Every build and test in the background; never poll. One build at a time on the machine.
- ⭐ **Headroom**: `TerrainBuildingExpander.PassableHeadroom` (2.1 m = the 1.8 m agent + two 0.15 m voxels) for every passage, door and storey. 📌 CE-3700:
  a 1.9 m door was open at a floor of −3.40 / −3.45 / −3.65 m and shut at −3.50 / −3.55 / −3.60 m — test a ladder of depths, never one.
- ⭐ `TerrainWorld.InEarth` / `InVolume` are the ONE tests (stage A). ⛔ No reader re-derives them.
- Hot path: 0 B per steady query; parallel-safe (read-only over immutable data); behaviour-touching rails under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`.
- Fold the as-built into the design in the same batch; commits by path only; no model names in commits.

## 5. State measured when this was written (`2026-12-19`)

| check | result |
|---|---|
| `dotnet build FDP/Toolkits/Fdp.Toolkits.Tests` on the tree committed with this file | ✅ 0 errors |
| `Fdp.Toolkits.Tests`, filter `TunnelTests \| CE3590 \| SideDugout \| CE359 \| CE3700 \| CE3701`, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` | ✅ 30 passed, 0 failed |
| the last scenario run (`artifacts/scenario-regression/20261219-205010`, BEFORE stage B) | ✅ `front-bunker`, `front-side-dugout`, `ug-earth-rules` — 3 of 3 |
| scenarios on the stage-B tree | ⛔ **not run** — `front-side-dugout`'s scenario and checks are edited in the WIP; run it, `ug-earth-rules`, `front-bunker`, `front-trench-move` first |

## 6. Gates at the end of the stage

| gate | |
|---|---|
| per task | the plan's success conditions, each rail red-proved; the touched test classes green |
| the stage | the six scenarios pass |
| regression | `ug-earth-rules`, `front-side-dugout` (rebased to the new shape), `front-bunker`, `front-trench-move` |
| report | `batches/STATUS_Backend_Underground_Stage_B.md`: per task the rails and red-proofs, the gate table, the ids allocated, the design sections updated, and what the review of B1 found |
