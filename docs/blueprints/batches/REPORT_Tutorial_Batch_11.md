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
| `--smoke` | ✅ **75 / 75 pass + windowed 2 / 2 · 0 failed · 0 VOID · ~50 min** *(`20261228-052040`)* — ⚠ the earlier row said *not run, nothing was built*, right AT THE TIME; the batch then gained **4 regression scenarios**, so the tier became owed and was run |
| `tracker-counts.py --check` | ✅ green |
| tree | merged `behaviors` + `backend`; level at report time |

## 3b · ⭐⭐⭐ The answer keys became REGRESSION TESTS — **and every check failed first**

⭐ Four keys gained a `checks.json` *(the standard T28 and T8a already set)*; **all four now pass**.
⛔⛔ **Not one passed on the first attempt, and each failure exposed a defect the UI walk had missed:**

| key | | what the check caught |
|---|---|---|
| **T103** `1/1` | 🔴 | the tank was ordered **SOUTH, away from the ditch** — the key never crossed its own obstacle. Re-walked to `(730,245)` |
| **T103** | ⚠ | an invented *"never stands in the ditch"* row **failed** — the 80 m hand-drawn ditch does not demonstrably block *(11.5 s, ~6.5 m/s)*. ⭐ Row **removed**, not weakened; `front-slope-vehicles` owns that claim |
| **T104** `1/1` | 🔴 | *"the man is never hurt"* failed — ⭐ **correctly**: a field drawn from the picker is **`Type: "Mixed"`**, which carries AP mines. ⇒ the lesson needs an AT field, and that `Type` lives on a form that publishes nothing *(**CE-18105**, now with a named consumer)* |
| **T105** `2/2` | 🔴 | *"never hurt below a half"* passed **meaninglessly** — `Health` is ABSOLUTE *(M1 = 3000)*, so `0.5` could not fail. At a real 1500 it **failed**: the T-72 takes the M1 below half while dying ⇒ the row became *survives the duel* |
| **T107** `2/2` | 🔴 | the `Follow route` task had been **added but never applied** — the helicopter had no plan at all |
| **T107** | 🔴 | *"reaches the last waypoint"* passed at **`t = 0 s`** — the helicopter is PLACED on that waypoint. ⇒ the row now names the **far** one, ~120 m off |

⇒ 🔒 **Four keys that looked right after a careful UI walk did not test what they claimed.** ⭐ The two tells worth keeping: **a `t 0 s` stamp**, and
**a threshold whose scale was never measured**.

⭐ Not checked, deliberately: **T106** *(an HQ with a behaviour and no fight — genuinely static)* and **T107b** *(the SAM: its engagement geometry is
unverified)*. ⛔ Inventing rows for those would manufacture exactly the false greens listed above.

## 4 · ⭐ What is next, and the one question outstanding

1. ⚠⚠ **For COORDINATOR — `hill-attack`:** batch 11 names it, but `scenarios/tests/hill-attack` was **RETIRED by the user** (`3df408dd0`, *"Retire."* — *"flat Berlin never had a hill"*). I judged the only copy with checks, **`showcases/stechovice/hill-attack`**. ⭐ That is the right scenario; ⛔ if the row meant otherwise it needs a different model. **Say which and I re-judge.**
2. ⭐ **The five walks** *(`ui_walk.py`)* — T107's is the best-supported, T103's next.
3. ⭐ **Queued from other lanes:** backend's ask to re-walk `tut-62-the-big-map` at 8× *(CE-18079 fixed — [note](NOTE_Backend_To_Tutorial_Eight_Times_Weave_Fixed.md))*.
4. 🔨 **CE-18102** — the one build batch 10 left standing *(a catalogue entry per aggregate type)*; then re-walk T96.
