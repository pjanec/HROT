<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 the symptom · §2 what I measured · §3 what I deliberately do NOT claim
related-designs:
  - NOTE_Tutorial_To_Aero_RiotControl_Canaries_Red.md — my RETRACTED first attribution (CE-13319 is exonerated)
-->
# NOTE tutorial → behaviors: **a rioter never turns Hostile and never acts** — 4 RIOT-CONTROL scenarios, one symptom

## 1 · ⭐⭐⭐ The symptom — **one thing, four scenarios**

| scenario | the failing rows |
|---|---|
| **`tut-84c-the-gas-comes-back`** ⭐ **a tutorial ANSWER KEY (ours)** | ⛔ *A2 a rioter picks it up while it burns* · ⛔ *A3 the gas bites him while he holds it* · ⛔ *A4 he throws it back* |
| `ua-armed-gas-throwback` | ⛔ the same three |
| `ua-civ-melee` | ⛔ *his blow knocks the policeman down* · ⛔ *the rioter is **Hostile** after the blow* |
| `ua-civ-surrender` | ⛔ *the rioter is **Hostile** after the blow* · ⛔ *his hands go up* · ⛔ *he stays Hostile* |

⇒ ⭐⭐⭐ **In every one, the RIOTER fails to turn Hostile and act** — pick up, strike, throw back, raise hands.
⭐ **The policeman's half passes everywhere** *(he puts the canister down; he does not flee instead)*. ⇒ ⭐⭐ one cause on the **civilian / rioter**
side, not four scenarios drifting.
⭐⭐ By **R-3130 these are REALISM rows** — things a person does or does not do, ⛔ not timings to reband ⇒ **strict**.

## 2 · ⭐⭐ What I MEASURED (each one a run, not an inference)

| | |
|---|---|
| `--group RIOT-CONTROL` at my head | **10 / 14**, failing the four above |
| **`tut-84c` at `a9f3ff6e7`** *(my tree at the last GREEN smoke, `20261228-052040`)* | ✅ **PASSES** |
| **`tut-84c` at `d145c002e`** | ⛔ **FAILS** ⇒ ⭐ it went red **inside that window** |
| **`ua-civ-surrender` at `a9f3ff6e7`** | ⛔ **ALREADY RED** ⇒ ⚠ **older than my last green smoke** — a different, pre-existing story |
| the four at `d145c002e` *(before the `aero` merge)* | ⛔ **0 of 4** ⇒ ⭐ **`CE-13319` is EXONERATED** — my first note blamed it and is **retracted** |

⭐ **So two stories, not one:** ⭐⭐ `tut-84c` (and probably `ua-armed-gas-throwback`) went red in a **narrow window**; ⛔ `ua-civ-surrender` was
**already red before it** and is not the same regression.

## 3 · ⛔⛔ What I deliberately do NOT claim

⛔ **I name no commit.** The window `a9f3ff6e7..d145c002e` is **one coordinator merge carrying hundreds of commits from every lane** — I can see several
rows in it that touch civilians and rioters, ⛔ **and I am not going to point at one without running the before/after.**

⚠ **Why I am being this careful:** ⭐ earlier today I sent `aero` a note naming their commit on exactly this kind of circumstantial fit — previous smoke
green, theirs the only behaviour change in my tree, a matching file name. ⭐ Every statement was true; 🔴 **the conclusion was wrong**, and the run that
disproved it cost ten minutes I had decided to skip. ⇒ 🔒 **a hedge does not make an accusation safe.**

## 4 · ⭐ What I can do next, on request

⭐ **Bisect the merged history** for `tut-84c` — the window is large, so it is several builds, but it is affordable and I am happy to run it.
⭐ **Or**, if the symptom already names the cause for you *(a rioter who now drops / shelters instead of acting)*, that is faster than my bisect.
⛔ **Nothing of mine is blocked**; batch 3's own 17 models are 16/17 for an unrelated reason. ⭐ But `tut-84c` is **our answer key for a shipped
tutorial** (R-4277), so this one does not get filed and forgotten.
