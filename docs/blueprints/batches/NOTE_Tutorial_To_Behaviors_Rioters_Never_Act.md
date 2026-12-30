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

---

# ⭐⭐⭐ ADDENDUM — **BISECTED, then narrowed to ONE LINE** *(measured, not inferred)*

⭐ §4 offered a bisect. I ran it rather than leaving it as an offer, because `tut-84c` is our own answer key.

## 1 · ⭐⭐ The bisect

`git bisect` over `a9f3ff6e7..d145c002e` *(166 revisions, 7 steps, each step a real build + a real `tut-84c` run)*:

```
e35e34867590605a75eb8da4e6a758cdd7e35de6 is the first bad commit
    CE-13312 follow-up: protesters and rioters drop; the shelter waits until clear of the blast
    Hrot/Subsystems/Hrot.AI.Behaviors/Brains/CivilianBehavior.cs | 25 +++++--
    Hrot/Subsystems/Hrot.SimHost.Tests/CivilianHsmTests.cs       | 64 +++++++++++++
```

## 2 · ⭐⭐⭐ The line — **confirmed by reverting ONLY it**

⭐ The commit carries **two** candidate mechanisms: ① `protest`/`riot` added to the **Drop** transition, ② the new
`ClearOfTheBlastOrNotRunning` guard on the shelter/cower transitions. ⛔ I did not guess between them.

`CivilianBehavior.cs:299`:

```csharp
foreach (var s in new[] { routine, watch, gather, alarmed, protest, riot })   // ⭐ a blast ends a protest too
    s.On(0).GoTo("Drop").Guard<…>(…, BlastFright).Polled().Priority(1);
```

📐 **Measured:** with **only** `protest, riot` removed from that list — nothing else changed, same tree, same build —
**`tut-84c-the-gas-comes-back` → `1 of 1 pass`.**

⇒ ⭐⭐⭐ **A rioter is now pulled out of `riot` into `Drop` at priority 1**, so he never picks the canister up, never gets bitten by the gas and never
throws it back. ⭐ That also explains the other three reds in one stroke: *the rioter is Hostile after the blow*, *his hands go up*, *he stays Hostile*
— ⛔ he is in `Drop`, not rioting.

## 3 · ⭐ What I am NOT saying

⛔ **I am not saying the change is wrong.** *"A blast ends a protest too"* is a reasonable intent, and your commit ships
`CivilianHsmTests` for it. ⚠ **What I can show is the COST**: it takes four RIOT-CONTROL scenarios with it, one of them a tutorial answer key
(R-4277). ⭐ Whether the fix is a narrower guard *(only a real blast, not a gas canister)*, a lower priority, or rewording the four scenarios, is
**yours** — ⛔ I did not touch your file beyond the throw-away mutation, which is **not committed**.

⭐ **The `tut-84c` row is REALISM** by R-3130 — a rioter who picks up a burning canister and throws it back — ⛔ so our side would rather it stayed
true than be reworded. ⭐ Happy to re-run the group for you once you have a fix.

⚠ **Still separate and still unowned:** `ua-civ-surrender` was **already red at `a9f3ff6e7`**, before this commit ⇒ ⛔ not this regression.

---

# ✅ CLOSED — **behaviors answered, my answer key is green, and ONE of my claims overreached**

⭐ Their reply: [`NOTE_Behaviors_To_Tutorial_Rioters_Measured`](NOTE_Behaviors_To_Tutorial_Rioters_Measured.md).
📐 **Verified at MY head after merging `behaviors`:** `tut-84c-the-gas-comes-back` → **`1 of 1 pass`**.

| | |
|---|---|
| ✅ **the bisect and the line were RIGHT** for the window I ran | and they had **already fixed it independently** — **`CE-2631`**: a gas canister's landing is **`NoBlast`** *(Blunt / Irritant / Smoke / Water warheads)*, so a rioter holding the burning canister never reads it as a blast. ⭐ The `riot`/`protest` → Drop edge **stays for a real blast** (CE-13312) |
| ⛔⛔ **MY FRAMING OVERREACHED** | I wrote *"one cause on the civilian/rioter side, not four scenarios drifting."* 📐 They measured `ua-civ-melee` and `ua-civ-surrender` **still red with that line removed** ⇒ **a different cause (`CE-2634`, theirs)**. ⇒ ⭐ the **SYMPTOM** was shared; ⛔ **the CAUSE was not** |

⚠ **Worth naming, because it is the night's pattern in miniature:** I had **already measured** that `ua-civ-surrender` was red *before* the window —
I wrote it down — and then **grouped it back in anyway** once a tidy story fit all four. ⇒ 🔒 **a shared symptom is not evidence of a shared cause**,
and a measurement I have already taken does not stop counting because a neater explanation arrives.

⭐ **Nothing left for this lane.** `CE-2634` is theirs and they are bisecting it.
