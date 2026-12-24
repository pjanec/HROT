<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §0 the final tally, then §4 what is owed
stale-below: nothing
related-designs:
  - HANDOFF_Coordinator_To_Drone_Bug_Sweep.md — the handoff this answers
  - DECISIONS_Drone.md — the five decisions, all resolved
  - NOTE_Drone_To_Coordinator_Stale_Row_Headers.md — the pattern this sweep measured 5×
  - ../../DESIGN_Scenario_Regression.md — the tier rules folded in
  - ../../DESIGN_Parallel_Simulation.md — §18.2a, the CE-8334 as-built
-->
# STATUS — drone lane — **the old-bug sweep is COMPLETE; now on `CE-6614` (the bank cut), coordinator's handoff**

## IN PROGRESS — `CE-6614` the ground is cut at the water's edge (R-4438), handoff frozen at `10f61ce009`

| | |
|---|---|
| ⭐ **built and pushed** | `848e94b2f9` — water is one more volume CE-3599's clip cuts by, with no floor and no ceiling; water left `_cutPolys` in the same change (ONE rule, ruling 9). The volumes are local to the mesh build, never `world.Buried` |
| ⭐ **gates** | terrain suites **116 / 116**; the new rail `Mesh_ACellTheShorelineCrosses_KeepsExactlyItsDryPart` **red-proved 2 failed / 0 passed** with the cut reverted; `GroundBinsEqualityTests` CE-4363 reworked (its oracle held the old centre rule; its quad pairing drifts at a clipped cell) |
| 🔴 **the handoff's "Done when `tut-13` R1 green" CANNOT be met** | R1 is **bit-for-bit unchanged** (351.5 s, same man). 📐 **basic-desert's grid is `1.00 m`, not the 10 m the handoff states** (its own `.heights` header: 601 × 601 over 600 m) ⇒ the centre rule errs by ≤ 0.5 m, the leader is **1.9 m** in, and his cell is wet-centred so it was dropped **before** this change. 📄 [NOTE to coordinator + ui](NOTE_Drone_To_Coordinator_And_Ui_CE6614_T13_Premise.md) |
| ⚠ **the band no longer meets the bank** | measured, **backend's file, not edited** (R-4436): a crossed cell gives an OVERLAP (wet centre) or a **GAP** (dry centre — no ground, no band water). test-town's pond at its real 2 m cell: 127 crossed cells, ≈ 55 m² each. 📄 [NOTE to backend](NOTE_Drone_To_Backend_Bank_Cut_Band_Mismatch.md) |
| ⭐ **designs folded** | `DESIGN_Terrain_World` §4.5 · `DESIGN_Swimmers_On_The_Navmesh` §1b |
| ✅ **the bridge set is CLEAN — no regression** | `bl-assault-crossing` **6 / 6** · `ug-tunnel-under-river` **2 / 2** (the riverside one) · `bl-floating-bridge` **6 / 7**, which is ⭐ **exactly the state the handoff named before I started** (*"already 6/7 before you — ui's CE-6615 regression, being bisected; do not chase it"*), failing row *Tank 2 is across* · `tut-13-bridging` 4 / 5, R1 unchanged (above) |
| ⏳ **running** | the 41 naval / swimmer scenarios, in the background |
| ⚠ **gate note** | `design-digest.py --check` exits 1, **pre-existing** — proved at `848e94b2f9~1`, and neither of my files is among its 54 complaints |

---

# The old-bug sweep (CLOSED) — **ALL 46 ROWS REACHED**

**Handoff**: [HANDOFF_Coordinator_To_Drone_Bug_Sweep](HANDOFF_Coordinator_To_Drone_Bug_Sweep.md), frozen at `6c4cbb7ec9` + `e76e738e1a`. **Branch** `drone`. **Ids** `CE-15000`–`CE-15999`; next free **`CE-15004`**.
**Self-wake-up** `trig_01M9uuyi8oJ1wSZxQmxzXVv4`, hourly — ⛔ never delete (R-4292).

## 0. The tally

| | n | rows |
|---|---|---|
| ✅ **closed** | **21** | CE-2160 · CE-2360 · CE-2533 · CE-2546 · CE-2560 · CE-2561 · CE-2563 · CE-2564 · CE-2565 · CE-2566 · CE-2567 · CE-3449 · CE-3477 · CE-3478 · CE-3479 · CE-3554 · CE-4630 · CE-4665 · CE-4666 · CE-4668 · CE-5036 · CE-9023 |
| 🔨 **fixed** | **3** | **CE-8334** (the weapon phase declares its target `SimTransform`) · **CE-8340** both verdict reds (`ua-civ-routine-alarm` onto the apron; `ua-civ-contagion` into a building's shadow) · **CE-1133** coverage (a second deselection route, red-proved) |
| 📐 **re-described / root-caused** | **18** | CE-2260 · CE-2341 · CE-2451 · CE-2464 · CE-2497 · CE-2543 · CE-2547 · CE-2553 · CE-2558 · CE-3514 · CE-3552 · CE-3555 · CE-4669 · CE-8332 · CE-8342 · CE-11057 · CE-13105 · CE-8340 (split) |
| ⛔ **out of scope** | 2 | CE-2436 (a designed programme) · CE-8338 (ui's) |
| ⏸ **deferred (user)** | 1 | CE-4854 (showcase terrain) |
| 🆕 **filed** | 2 | **CE-15002** two "fixed, verified live" realism rows are red again · **CE-15003** R-2073's frag branch unreachable from the weapon brain |

## 1. The five decisions — all resolved

| § | outcome |
|---|---|
| **§1** CE-3559 / CE-8340 aborts | user: fix `HasComponent` itself (R-4435) → **ship, CE-13176**. ⛔ my option A not built |
| **§2** CE-3554 | user: the CHECK is wrong → reworded + non-vacuity guard; `bulldozer-armour` **6 / 6** |
| **§3** CE-2451 arrows | user: measure first → **verdict: DO NOT TUNE.** `P = 1` for an unarmoured man, so each applied hit does its full 45; ~4 of 6 recorded hits change no Health ⇒ the loss is in hit RESOLUTION |
| **§4** CE-8340 verdict reds | user: apron, then buildings → **both fixed**; the graded re-scope was not needed |
| **§5** CE-8332 | user: **the brain must not trace sight at all** — EQS / sensor queries; ⛔ my lean (give the brain the hash) explicitly not built |

## 2. What the sweep learned about the HARNESS *(folded into the owning designs)*

| tier | repeats? | judging a flaky row |
|---|---|---|
| editor, **headless** | bit-identical (📐 `bc-room-clear` ×6 identical to the ms) | ⛔ repeats are ONE sample |
| editor, **windowed** (xvfb) | **varies** (📐 `dv-rifle-window` ×5 ⇒ 1 red) | ⭐ repeats carry information |
| **cluster** (`--mode all`, split) | varies (📐 shot counts 29–31 over 12 runs) | ⭐ the tier for stochastic rows |

## 3. Traps recorded so the next lane does not pay for them

- **CE-13105's bisect is unrunnable** — 2 of its 3 shas are *"Not a valid object name"*; and the editor tier is green at both ends.
- **`JOBS=2` on the cluster tier is VOID** — two clusters at once ⇒ *"never reached OperatingLive"*.
- **A golden captured with a BARE scenario name** rewrites its `scenario` identity field.
- **Three FALSE GREENS**: `ua-civ-contagion`'s contagion row · `bulldozer-armour`'s vacuous `never` row · CE-2547's truck row (12 green split runs do NOT close it — the scenario was re-laid to compensate for the lag it reports).
- **A filtered test run can exit 0 having built and tested NOTHING** (`NETSDK1004`, assets file absent after a merge).

## 4. What is OWED, and by whom

| | |
|---|---|
| ⏳ **drone owes ship** | re-run all ten civilian demos under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1` once **CE-13176 lands** — it is that row's acceptance ③. Checked `2026-12-24 03:44Z`: still `IN WORK by ship` |
| ⏳ owner calls, not drone's | **CE-2558** by-design close (recommended) · **CE-2543** chase the 9–10 m stall before the stress model · **CE-15002** / **CE-15003** are behaviors' |

## 5. State

**idle — waiting for a handoff.** No `To_Drone` / `To_All` / `DECISIONS_Drone` work outstanding at the last check (`2026-12-24 03:44Z`); all eight lanes merged; tracker gate green (4781 rows).
