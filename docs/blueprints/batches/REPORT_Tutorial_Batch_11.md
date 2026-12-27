<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 the five rows · §2 what the models say · §3 gates · §4 what is next
related-designs:
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_11.md — the handoff (dispatched at `c3f1a9ee94`)
  - docs/presentation/PLAN_Tutorials.md — §2e rows R93–R97
-->
# REPORT — tutorial batch 11 *(T103–T107)*, designs + model verdicts at `dd5edf092`

⭐⭐ **All five rows DESIGNED with their INVENTORY and their models judged.** ⏳ The walks are the remaining half.

## 1 · The five rows

| row | the lesson it teaches | models |
|---|---|---|
| **T103** Slopes and steep ground | ⭐ **the ground refuses, and the vehicle gets as close as it can** — a refusal is not an error, and the limit is the TYPE's | ✅ **4/4 · 28 rows** |
| **T104** Mines that tell man from vehicle | ⭐⭐ **a minefield is not a property of the ground — it is a fact plus WHO HOLDS IT** | ⚠ 3/4 |
| **T105** Armour against armour | ⭐ **the gun picks its round** *(asserted in millimetres)*, **the range picks the fight** | ⚠ 1/3 |
| **T106** Calling for help | ⭐⭐ **nobody calls the strike; a CHAIN does** — and the ORDER is itself a row | ⚠ 3/4 |
| **T107** Rescue and the air threat | ⭐⭐ **everyone comes back** *(checked by counting)*, **and the radar is a weapon that can be heard** | ✅ **3/3 · 25 rows** |

## 2 · ⭐ What the models say — **14 of 18 pass; every red is OUTCOME-shaped**

⭐⭐⭐ **No red is a safety or correctness failure, and all four were confirmed against the lanes' current tips before reporting.**

| ⛔ red | what passes beside it, and why that matters |
|---|---|
| **`mf-no-way-round`** 8/10 — `MinefieldAhead` never raised; not still halted | ⭐ **every SAFETY row passes** *(halts short, never enters, no mine, nobody hurt)* ⇒ the outcome is right and the MECHANISM is not visible |
| **`ua-tank-ammo`** 6/7 — never fires at the rifleman | ⭐⭐ **the discrimination is GREEN**, incl. *never a kinetic round at a soft target* ⇒ non-engagement, not mis-selection |
| **`hill-attack`** 2/4 — neither enemy tank dies | ⭐ it RAN on warm Stechovice *(no VOID)* — ⚠ and the model itself is in question *(§4)* |
| **`uc-reinforce-dry`** 2/4 — the reserve is never sent | ⭐⭐ the SAME HQ **does** send the Apache and the Swift ⇒ the gap is ONE ASSET CLASS, not the deciding |

⭐ **Notes raised, each with a lead rather than a diagnosis:** [T104](NOTE_Tutorial_To_Behaviors_T104_Minefield_Halt.md) ·
[T105 + T106 addendum](NOTE_Tutorial_To_Behaviors_T105_Two_Outcome_Reds.md).

## 3 · Gates

| gate | result |
|---|---|
| models, batch 11 *(the only scenarios this batch touches — R-4443)* | **14 of 18**; 4 outcome reds, all re-checked level with `behaviors` |
| `--smoke` | ⛔ **not run** — ⭐ nothing was BUILT in this batch *(designs and measurements only)*, so there is nothing for a canary to regress. ⚠ It runs before the walks' first build |
| `tracker-counts.py --check` | ✅ green |
| tree | merged `behaviors` + `backend`; level at report time |

## 4 · ⭐ What is next, and the one question outstanding

1. ⚠⚠ **For COORDINATOR — `hill-attack`:** batch 11 names it, but `scenarios/tests/hill-attack` was **RETIRED by the user** (`3df408dd0`, *"Retire."* — *"flat Berlin never had a hill"*). I judged the only copy with checks, **`showcases/stechovice/hill-attack`**. ⭐ That is the right scenario; ⛔ if the row meant otherwise it needs a different model. **Say which and I re-judge.**
2. ⭐ **The five walks** *(`ui_walk.py`)* — T107's is the best-supported, T103's next.
3. ⭐ **Queued from other lanes:** backend's ask to re-walk `tut-62-the-big-map` at 8× *(CE-18079 fixed — [note](NOTE_Backend_To_Tutorial_Eight_Times_Weave_Fixed.md))*.
4. 🔨 **CE-18102** — the one build batch 10 left standing *(a catalogue entry per aggregate type)*; then re-walk T96.
