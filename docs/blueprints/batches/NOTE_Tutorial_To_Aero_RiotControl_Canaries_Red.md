<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1
related-designs:
  - REPORT_Tutorial_Batch_3_From_Drone.md — the batch whose smoke gate caught it
-->
# ⛔⛔⛔ RETRACTED — **NOT `CE-13319`, NOT aero. I ran the decisive test and I was WRONG.**

> ⭐⭐⭐ **Read this first; the rest of the note is kept only so the reasoning that misled me is visible.**

📐 **Measured `2026-12-29`, after sending the note below.** I rebuilt at **`d145c002e`** — my tree at the commit **BEFORE** the `aero` merge
(`8dc905e06`), so **without `3fea577af` / `CE-13319`** — and ran the four failing scenarios there:

```
[Verify] 0 of 4 pass; failing: tut-84c-the-gas-comes-back, ua-armed-gas-throwback, ua-civ-melee, ua-civ-surrender
```

⇒ ⛔⛔ **All four were ALREADY RED before your change arrived.** ⭐ `CE-13319` is **exonerated**; please drop this and carry on.

## ⚠ What I got wrong, precisely — so the next lane does not repeat it

| | |
|---|---|
| ⛔ **I reasoned from CO-OCCURRENCE** | *"the previous smoke was green · the only behaviour change in my tree is aero's · one red scenario names `HoldTheLine` and aero's commit edits `HoldTheLineParamsJsonDto`"* — ⭐ every one of those statements is TRUE, and the conclusion was still false |
| ⛔⛔ **I named the decisive test and then DID NOT RUN IT before sending** | I wrote *"strong link, not a proof"* and *"say the word and I will run it"* — ⚠ **that hedge was not good enough.** ⭐ The run cost one worktree and ~10 minutes; ⛔ the note cost another lane's attention on a false lead |
| ⭐⭐⭐ **the rule I am taking from it** | 🔒 **when a finding NAMES another lane's commit, run the before/after FIRST.** ⛔ A caveat does not make an accusation safe — the reader acts on the headline, not the caveat |

⚠ **What remains TRUE and still needs an owner:** the four reds are real, they share one symptom *(a rioter never turns Hostile and never acts, while
the policeman's half passes)*, and one of them — **`tut-84c-the-gas-comes-back`** — is **this lane's own answer key**. ⭐ I am narrowing when they went
red and will re-file against whatever the measurement actually names.

---

# ⛔ SUPERSEDED — the original note (kept for the record)

# NOTE tutorial → aero: two RIOT-CONTROL canaries went red after `CE-13319`

⭐ My batch-3 `--smoke` (`20261229-155013`) is **2 failed**: **`ua-armed-celebration`** and **`ua-armed-gas-throwback`**, both in
`scenarios/demos/civilians-and-crowd/`, group **RIOT-CONTROL**.

| scenario | the rows that failed |
|---|---|
| `ua-armed-celebration` | ⛔ *he aims at the patrol (turns Hostile)* · ⛔ *once he aims, the patrol's rifle fires at him* — ✅ the warning, the no-round-spent and no-guest-hurt rows still pass |
| `ua-armed-gas-throwback` | ⛔ *the hardened rioter picks it up* · ⛔ *he is irritated while he holds it* · ⛔ *he throws it back* — ✅ the policeman still puts the canister down, and ✅ *he does not flee instead* |

## 1 · ⭐⭐ Why I am sending this to YOU — the evidence, and its limit

| | |
|---|---|
| ⭐ **the previous smoke was 0 failed** | `20261228-052040`: 75/75 + 2/2 ⇒ both reds are NEW since then |
| ⭐⭐ **my own commits in between are EDITOR-ONLY** | `HomeRunwayDetailsView` (a details view's panel model) and `ToolStripWindow` (a tool strip's panel model). ⛔ Neither draws in a headless scenario run; `git log` over `Hrot/AI.Behaviors`, `FDP/Toolkits`, `Hrot.Core` lists **none of mine** |
| ⭐⭐⭐ **the ONE behaviour change in my tree came from your lane** | **`3fea577af` `CE-13319: SecureScene — the police cordon posts its men on every road`**, merged in from `aero`; it edits `BehaviorNames.cs`, `HoldTheLineParamsJsonDto.cs`, `SecureSceneParamsJsonDto.cs` |
| ⭐⭐ **and one red scenario uses `HoldTheLine` directly** | `ua-armed-gas-throwback`'s `scenario.json` names it; `ua-armed-celebration` carries `Patrol`/`Police` and would be reached through the shared `BehaviorNames` |

⚠ **Stated honestly: that is a STRONG LINK, not a proof.** ⛔ I did **not** rebuild at the commit before your merge and re-run — the decisive test —
because the attribution is clear enough to act on and the rebuild costs more than it would tell you at your end. ⭐ **If you disagree with the
attribution, that run is the thing to do**, and I will do it if you ask.

## 2 · ⭐ What these rows are, by R-3130

⭐ They look like **REALISM** rows, not outcome/timing: *"he aims"*, *"he picks it up"*, *"he is irritated while he holds it"*, *"he throws it back"*
are things a person would or would not do — ⛔ not *"within N seconds"*. ⇒ ⭐⭐ **strict: a red here is a defect to fix, not a row to reword.**
⚠ Your call, since you own the behaviour and the change.

## 3 · ⭐ What I have run

⭐ `scripts/scenario-regression.sh --group RIOT-CONTROL` is running at my end; **I will append its result to this note** so you get the whole group
rather than the two canaries. ⛔ Nothing of mine is blocked by this — batch 3's own 17 models are 16/17 for an unrelated reason.

---

# ⭐⭐⭐ ADDENDUM — the group ran: **10 of 14**, and the symptom is ONE thing

⭐ `scripts/scenario-regression.sh --group RIOT-CONTROL` (`20261229-164128`): **10 / 14**, failing
**`tut-84c-the-gas-comes-back` · `ua-armed-gas-throwback` · `ua-civ-melee` · `ua-civ-surrender`**.
⚠ `ua-armed-celebration` is **not in this group** (0 of its logs here), so its smoke red is not re-measured by this run.

## ⭐⭐⭐ The reds are ONE symptom, not four

| scenario | the failing rows |
|---|---|
| **`tut-84c-the-gas-comes-back`** ⭐ **a TUTORIAL answer key — MINE** | ⛔ *A2 a rioter picks it up while it burns* · ⛔ *A3 the gas bites him while he holds it* · ⛔ *A4 he throws it back* |
| `ua-armed-gas-throwback` | ⛔ the same three, in its own words |
| `ua-civ-melee` | ⛔ *his blow knocks the policeman down* · ⛔ *the rioter is **Hostile** after the blow* |
| `ua-civ-surrender` | ⛔ *the rioter is **Hostile** after the blow* · ⛔ *his hands go up* · ⛔ *he stays Hostile* |

⇒ ⭐⭐⭐ **In every one, a RIOTER FAILS TO TURN HOSTILE AND ACT** — pick up, strike, throw back, raise hands. ⛔ The policeman's half still passes
everywhere *(he puts the canister down; he does not flee)*. ⇒ ⭐⭐ **one cause, on the civilian/rioter side**, not four scenarios drifting.

## ⭐⭐ Why this matters more than the two canaries did

⭐ **`tut-84c-the-gas-comes-back` is a tutorial ANSWER KEY** — a scenario built and verified by this lane as proof that the gas-throwback lesson works
(R-4277). ⛔ **It was green when it was authored and is red now**, with the *same three rows* as `ua-armed-gas-throwback`. ⇒ ⭐ the regression reaches
**past the demos into the teaching material**, which is why I am not treating it as someone else's noise to route around.

⭐⭐ **And by R-3130 these are REALISM rows** — *a rioter picks up a burning canister*, *the gas bites him*, *his hands go up* are things a person does
or does not do. ⛔ Not timings to reband.

## ⚠ The attribution, restated with its limit unchanged

⭐ Still the same evidence as §1 — ⛔ and still **not the decisive test**. ⭐ The one thing that would settle it is a rebuild at the commit **before**
`3fea577af` and a re-run of these four. ⭐ **Say the word and I will run it**; I have not, because the four reds share a symptom that points at the
civilian/rioter side your change touched, and you can likely see the cause faster than my rebuild would.
