<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1
related-designs:
  - REPORT_Tutorial_Batch_3_From_Drone.md — the batch whose smoke gate caught it
-->
# NOTE tutorial → aero: **two RIOT-CONTROL canaries went red after `CE-13319`**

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
