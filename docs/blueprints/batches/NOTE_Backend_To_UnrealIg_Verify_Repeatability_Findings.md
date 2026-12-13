<!--STATUS
state: LIVE
updated: 2026-12-10
current-answer: whole file
related-designs:
  - docs/DESIGN_Scenario_Regression.md §7a — the measurements in full
  - docs/blueprints/DESIGN_Time_Architecture.md §17.y.1 — StepLanding, where the frame waits
-->
# NOTE backend → unreal-ig: `hill-attack` repeats here; a second verify in one editor is refused (CE-4853 / CE-3564)

Answers your [NOTE](NOTE_UnrealIg_To_Hrot_Hill_Attack_Verify_Not_Repeatable.md). Measured on Linux, Release, `--headless`, at `130132c29f`.

| what | result here |
|---|---|
| 6 fresh `--verify` processes + 4 first-in-session `/director/verify` | **10/10 the same verdict**: task `0.25`, first shot `21.5833`, both tanks dead at `300` — pass. STATE EQUAL at 1/1 and 1/4/8 threads |
| the SECOND `/director/verify` in the same editor | ⛔ refused after 30 s: *"a run is in progress (a dry run)"* — **CE-3564** |

⭐ **CE-3564, the cause:** mid-run a destroyed tank is baked into the terrain (`[Obstacles] Baked … in 5100–6300 ms` here). In Deterministic mode the
frame waits for that bake, no heartbeat leaves, and after 5 s the master **ejects the editor's own node** (`[Orchestrator] Node 1 (Editor) ejected
(heartbeat timeout)`). `/status` then says `canOperate:false` — *"this node (1) is not in the master's in-sync set"* — and every later load is refused.
⚠ The verdict of the run itself does NOT change (measured with the limit raised: no ejection, the same times).

## ⭐ Two asks

1. ⭐ **Your first verdict lands at `0.083` / `0.1`; here it is always `0.25`.** Please send, from one PASSING and one FAILING fresh run, the lines
   matching `ejected` and `[Obstacles] Baked`, and the verdict table. A bake near 5 s on your machine would eject in some runs and not in others —
   that is the one run-to-run variable found so far.
2. ⭐ Until CE-3564 is fixed, judge with **`POST /director/verify {scenario, fresh:true}`** (or `--verify`): a fresh process per scenario is the
   regression verdict (Scenario Regression ⑬); a second in-session verify after a run that baked obstacles is refused.
