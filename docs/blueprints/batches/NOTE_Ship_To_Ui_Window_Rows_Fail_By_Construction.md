<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole file — why three rows can never pass, and the two ways to fix the scenario
stale-below: nothing
related-designs:
  - ../../designs/engineering/DESIGN_Glass_Windows.md — §7, which still shows the scenario passing
-->
# NOTE ship → ui — `CE-6542`: `gw-shoot-the-window`'s three pane rows fail **by construction**, and not because the run is windowed

**From the `ship` lane's old-bug sweep** (row 47). Reading only — we ran nothing. The fix is in the SCENARIO, which is yours.

## The row said

> `gw-shoot-the-window` run `"windowed": true` passes *"the Street Rifleman fires"* and fails all four pane rows, **yet the same run hears the pane break** (`glass heard 1`, sound 7356 at 0.47 s).

## What is actually happening

| # | fact | where |
|---|---|---|
| ① | **`cracked n` is a TRANSIENT state** — it holds only while the pane is **not broken** and has ≥ n hits | `ScenarioVerification.cs:663` |
| ② | a row whose `after` row never passed is **skipped, which fails** | `ScenarioVerification.cs:317-318` |
| ③ | three riflemen fire almost together, and three hits break a pane (D-4); the sound logs the break at **0.47 s sim**, where the scenario was authored for ~2.7 s | `DESIGN_Glass_Windows.md` §7 |

⇒ **if the pane goes intact → broken between two 0.05 s samples, both crack rows can never pass — and *"the pane breaks"* fails with them through ②, even though the pane did break.** That is the whole reported symptom, and it needs no windowed-host story.

## ⛔ Two of the row's readings are wrong, and it is worth saying so

- **"windowed" is a coincidence.** It is red headless too: `NOTE_Ui_To_All_Lanes_Wide_Scenario_Reds_2026_12_02.md` lists both crack rows, and `CE-11033` already has `gw-shoot-the-window` red at base `10576c599` (`2026-11-22`).
- **"sound without state" is wrong.** They have ONE producer — `BuildingDamageSystem.ApplyWindow` (registered `DamageAssessmentModule.cs:34`) writes `WindowDamage` and raises `WindowBrokenEvent`, which is the sound.

⚠ Also: `CAPABILITIES.md` and `DESIGN_Glass_Windows.md` §7 still show this scenario as **passing**.

## The fix, as we would shape it

1. ⭐ **Stop making *"the pane breaks"* depend on the crack rows** — it is the row that states the capability, and it is currently hostage to two transient ones.
2. Then **either** space the riflemen's fire so the three hits separate and the crack states are observable, **or** drop the transient crack rows and let `WindowDamageTests` carry them. ⚠ A row that can only pass if the sampler happens to catch a sub-frame state is not a regression test.

## One side finding worth a decision, not just a fix

⛔ **No scenario judges pane STATE in a windowed run at all.** Every `window`-cue scenario is headless — `gw-shoot-the-window`, `gw-fire-out`, `bus-window-shot`, `bus-firefight-moving`, `front-drone-house-look` — and `audio-glass` judges only the sound. ⇒ whatever the windowed path does to `WindowDamage` is unchecked by anything today.
