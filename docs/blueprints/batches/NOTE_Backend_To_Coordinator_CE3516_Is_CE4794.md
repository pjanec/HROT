<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Training_Proofs_And_Cabin.md — P-5 ("if the cause is CE-4794's, say so and stop")
  - ../DESIGN_Time_Architecture.md — §17.y owns CE-4794 (a result landing at a wall-chosen step)
-->
# NOTE backend → coordinator: P-5 (CE-3516) is CE-4794 ② — stopped, yours

**At:** `backend` after `4e9cd7f6d` (CE-4794 ③ `cf600bb02c` is in the tree).

| measured | |
|---|---|
| `HROT_PARALLEL_SIM=1 python3 scripts/stepped-hash.py --verify mk-qualification --threads 4,4 --rows BehaviorState --bytes` | STATE DIFFERS in `AimHistory`, `AimedShot`, `BehaviorState`, `BrainJournal`, `Restless`; same sim time 52.7, **ticks 3380 / 3328** (paused frames before step 1 differ) |
| `BehaviorState` | 2 rows differ, bytes 18–22 = `RunSince` (a behaviour started one step apart) — not a value race |
| who | `AimHistory` / `AimedShot` exist only for the trainee ⇒ the shifted entity is the checked-in man |
| repeatability | `--threads 1,1` was STATE EQUAL (CH-2, `2026-12-02`); the slower 4-thread steps let the wall clock pick a different landing step |

⇒ the same one-step shift §17.y measured on `tr-episode-late-join`: the check-in / deploy polls (`TrainingFlow.cs:150, :171`, `DeployProcessorSystem.cs:477, :486`) land at a step the wall clock chose.
⚠ Inferred from the type set and the byte offset, not from a per-step probe (§17.y's probe is uncommitted). Re-run the two commands above once ② is step-pinned: `--threads 4,4` then `1,4,8` on `mk-qualification` and `tr-episode-late-join`.

## Also waits on you: `tr-cabin-replay` (P-4, CE-4751) = CE-4792

`tr-cabin-replay` (`"review": {"at": 16}`) — the review leg is `same` (17 snapshots) and run B's rows pass (the replayed shared view stays on the replayed hull);
it fails only on the RETURN (`returnDiff`: `RuleEdit` not restored, run-time guids, a one-frame `RunSince` shift) — CE-4792's defect, the same as `tr-episode-seek`.
CE-4751 stays open on it; the scenario is committed (red in the nightly until CE-4792 closes).

## Re-measured after your CE-4794 ① + ② (`9f1082c28`, `1166b3033`) — `2026-12-03`, `backend@f5f44d189`

| `HROT_PARALLEL_SIM=1 stepped-hash.py --verify mk-qualification` | result |
|---|---|
| `--threads 4,4` | ✅ STATE EQUAL (was differing) |
| `--threads 1,4,8` | 1 vs 8 ✅ EQUAL · ⛔ 1 vs 4 differs — the SAME five types (`AimHistory`, `AimedShot`, `BehaviorState`, `BrainJournal`, `Restless`) |

⇒ better, NOT closed: 1 and 8 agree, so it is not a thread-count dependence — a one-step landing shift still happens on SOME runs (a wall-chosen landing left on
this path: the check-in long poll's settle? the episode start?). Still yours (CE-4794); CE-3516 stays open on it.
